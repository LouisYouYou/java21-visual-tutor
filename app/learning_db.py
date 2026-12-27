"""Intelligent Adaptive Learning SQLite Backend (SM-2 Spaced Repetition, Concept Mastery,
Weak-Point Recommendation Engine & Personal Java SE 21 Snippet Knowledge Base).
"""
from __future__ import annotations

import hashlib
import json
import sqlite3
from datetime import datetime, timedelta
from pathlib import Path
from typing import Any

from .config import DB_PATH
from .java21_question_bank import CONCEPT_EXERCISES, QUESTION_BANK_SEED
from .java21_samples import CONCEPT_MAP, CURATED_SAMPLES, JAVA21_CONCEPTS


def _utc_now() -> datetime:
    return datetime.utcnow().replace(microsecond=0)


def _iso(dt: datetime | None) -> str | None:
    return dt.isoformat() + "Z" if dt is not None else None


def _parse_iso(val: str | None) -> datetime | None:
    if not val:
        return None
    try:
        return datetime.fromisoformat(val.replace("Z", ""))
    except ValueError:
        return None


def _today_str() -> str:
    return datetime.now().strftime("%Y-%m-%d")


LEVEL_TITLES = [
    (1, "Java 21 萌芽學徒"),
    (2, "語法探索者"),
    (3, "流程邏輯繪師"),
    (4, "Stack/Heap 記憶體洞察師"),
    (5, "Java 21 現代語法工匠"),
    (7, "JVM 架構領航員"),
    (10, "Java SE 21 視覺宗師"),
]


def _level_title(level: int) -> str:
    title = LEVEL_TITLES[0][1]
    for min_lv, label in LEVEL_TITLES:
        if level >= min_lv:
            title = label
    return title


class LearningDatabase:
    """Thread-safe SQLite intelligent learning store."""

    def __init__(self, db_path: Path | str | None = None) -> None:
        self.db_path = Path(db_path) if db_path is not None else DB_PATH
        self.db_path.parent.mkdir(parents=True, exist_ok=True)
        self._init_schema()

    def _connect(self) -> sqlite3.Connection:
        conn = sqlite3.connect(str(self.db_path), timeout=15.0)
        conn.row_factory = sqlite3.Row
        conn.execute("PRAGMA journal_mode=WAL;")
        conn.execute("PRAGMA foreign_keys=ON;")
        return conn

    def _init_schema(self) -> None:
        with self._connect() as conn:
            conn.executescript(
                """
                CREATE TABLE IF NOT EXISTS snippets (
                    id INTEGER PRIMARY KEY AUTOINCREMENT,
                    code_hash TEXT UNIQUE NOT NULL,
                    title TEXT NOT NULL,
                    code TEXT NOT NULL,
                    difficulty_level INTEGER NOT NULL DEFAULT 1,
                    difficulty_label TEXT NOT NULL DEFAULT '入門 Lv.1',
                    concepts_json TEXT NOT NULL DEFAULT '[]',
                    analysis_summary TEXT NOT NULL DEFAULT '',
                    personal_note TEXT NOT NULL DEFAULT '',
                    is_favorite INTEGER NOT NULL DEFAULT 0,
                    view_count INTEGER NOT NULL DEFAULT 1,
                    created_at TEXT NOT NULL,
                    updated_at TEXT NOT NULL
                );

                CREATE TABLE IF NOT EXISTS concept_mastery (
                    concept_id TEXT PRIMARY KEY,
                    exposure_count INTEGER NOT NULL DEFAULT 0,
                    quiz_total INTEGER NOT NULL DEFAULT 0,
                    quiz_correct INTEGER NOT NULL DEFAULT 0,
                    mastery_score REAL NOT NULL DEFAULT 0.0,
                    sm2_repetitions INTEGER NOT NULL DEFAULT 0,
                    sm2_ease REAL NOT NULL DEFAULT 2.5,
                    sm2_interval_days REAL NOT NULL DEFAULT 1.0,
                    last_practiced_at TEXT,
                    next_review_at TEXT
                );

                CREATE TABLE IF NOT EXISTS quiz_attempts (
                    id INTEGER PRIMARY KEY AUTOINCREMENT,
                    snippet_id INTEGER,
                    concept_id TEXT NOT NULL,
                    question TEXT NOT NULL,
                    selected_index INTEGER NOT NULL,
                    correct_index INTEGER NOT NULL,
                    is_correct INTEGER NOT NULL,
                    created_at TEXT NOT NULL,
                    FOREIGN KEY (snippet_id) REFERENCES snippets(id) ON DELETE SET NULL
                );

                CREATE TABLE IF NOT EXISTS daily_activity (
                    activity_date TEXT PRIMARY KEY,
                    analyses_count INTEGER NOT NULL DEFAULT 0,
                    quizzes_count INTEGER NOT NULL DEFAULT 0,
                    quizzes_correct INTEGER NOT NULL DEFAULT 0,
                    xp_earned INTEGER NOT NULL DEFAULT 0
                );

                CREATE TABLE IF NOT EXISTS concept_exercises (
                    concept_id TEXT PRIMARY KEY,
                    title TEXT NOT NULL,
                    focus_points TEXT NOT NULL,
                    code TEXT NOT NULL
                );

                CREATE TABLE IF NOT EXISTS question_bank (
                    id INTEGER PRIMARY KEY AUTOINCREMENT,
                    q_key TEXT UNIQUE NOT NULL,
                    concept_id TEXT NOT NULL,
                    difficulty INTEGER NOT NULL DEFAULT 1,
                    question TEXT NOT NULL,
                    options_json TEXT NOT NULL,
                    answer_index INTEGER NOT NULL,
                    explanation TEXT NOT NULL,
                    times_asked INTEGER NOT NULL DEFAULT 0,
                    times_correct INTEGER NOT NULL DEFAULT 0,
                    last_asked_at TEXT
                );
                """
            )
            # Pre-seed all 18 Java SE 21 concepts
            for c in JAVA21_CONCEPTS:
                conn.execute(
                    "INSERT OR IGNORE INTO concept_mastery (concept_id) VALUES (?)",
                    (c["id"],),
                )
            # Seed 18 exclusive 1-to-1 concept practice exercises
            for cid, ex in CONCEPT_EXERCISES.items():
                conn.execute(
                    """
                    INSERT OR IGNORE INTO concept_exercises (concept_id, title, focus_points, code)
                    VALUES (?, ?, ?, ?)
                    """,
                    (cid, ex["title"], ex["focus_points"], ex["code"]),
                )
            # Seed 54 topic-locked quiz questions into SQLite question_bank
            for q in QUESTION_BANK_SEED:
                conn.execute(
                    """
                    INSERT OR IGNORE INTO question_bank (
                        q_key, concept_id, difficulty, question, options_json, answer_index, explanation
                    ) VALUES (?, ?, ?, ?, ?, ?, ?)
                    """,
                    (
                        q["q_key"],
                        q["concept_id"],
                        int(q["difficulty"]),
                        q["question"],
                        json.dumps(q["options"], ensure_ascii=False),
                        int(q["answer_index"]),
                        q["explanation"],
                    ),
                )

    def _add_daily_activity(
        self,
        conn: sqlite3.Connection,
        *,
        analyses: int = 0,
        quizzes: int = 0,
        quizzes_correct: int = 0,
        xp: int = 0,
    ) -> None:
        today = _today_str()
        conn.execute(
            """
            INSERT INTO daily_activity (activity_date, analyses_count, quizzes_count, quizzes_correct, xp_earned)
            VALUES (?, ?, ?, ?, ?)
            ON CONFLICT(activity_date) DO UPDATE SET
                analyses_count = analyses_count + excluded.analyses_count,
                quizzes_count = quizzes_count + excluded.quizzes_count,
                quizzes_correct = quizzes_correct + excluded.quizzes_correct,
                xp_earned = xp_earned + excluded.xp_earned
            """,
            (today, analyses, quizzes, quizzes_correct, xp),
        )

    def record_analysis(
        self,
        code: str,
        analysis: dict[str, Any],
        custom_title: str = "",
    ) -> dict[str, Any]:
        """Persist analyzed snippet & update intelligent concept exposure / XP."""
        normalized = code.strip().replace("\r\n", "\n")
        code_hash = hashlib.sha256(normalized.encode("utf-8")).hexdigest()
        now_dt = _utc_now()
        now_iso = _iso(now_dt) or ""
        title = (custom_title or analysis.get("title") or "Java SE 21 練習片段").strip()
        concept_ids = [c["id"] for c in analysis.get("concepts", []) if c.get("id") in CONCEPT_MAP]
        concepts_json = json.dumps(concept_ids, ensure_ascii=False)
        summary = str(analysis.get("plain_overview", ""))
        diff_lvl = int(analysis.get("difficulty_level", 1))
        diff_lbl = str(analysis.get("difficulty_label", "入門 Lv.1"))

        with self._connect() as conn:
            existing = conn.execute(
                "SELECT id, view_count FROM snippets WHERE code_hash = ?",
                (code_hash,),
            ).fetchone()
            if existing:
                snippet_id = int(existing["id"])
                is_new = False
                conn.execute(
                    """
                    UPDATE snippets
                    SET title = CASE WHEN ? != '' THEN ? ELSE title END,
                        difficulty_level = ?,
                        difficulty_label = ?,
                        concepts_json = ?,
                        analysis_summary = ?,
                        view_count = view_count + 1,
                        updated_at = ?
                    WHERE id = ?
                    """,
                    (custom_title.strip(), title, diff_lvl, diff_lbl, concepts_json, summary, now_iso, snippet_id),
                )
                xp_gained = 5
            else:
                is_new = True
                cur = conn.execute(
                    """
                    INSERT INTO snippets (
                        code_hash, title, code, difficulty_level, difficulty_label,
                        concepts_json, analysis_summary, created_at, updated_at
                    ) VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?)
                    """,
                    (code_hash, title, normalized, diff_lvl, diff_lbl, concepts_json, summary, now_iso, now_iso),
                )
                snippet_id = int(cur.lastrowid)
                xp_gained = 15

            # Update exposure & discovery baseline for each detected concept
            initial_review = _iso(now_dt + timedelta(days=1))
            for cid in concept_ids:
                row = conn.execute(
                    "SELECT exposure_count, mastery_score, next_review_at FROM concept_mastery WHERE concept_id = ?",
                    (cid,),
                ).fetchone()
                if not row:
                    continue
                new_exp = int(row["exposure_count"]) + 1
                cur_mastery = float(row["mastery_score"])
                # Passive visual reading raises mastery gradually up to 42%; quizzes push it to 100%
                discovery_boost = 14.0 if new_exp == 1 else 6.0
                new_mastery = min(42.0, cur_mastery + discovery_boost) if cur_mastery < 42.0 else cur_mastery
                next_rev = row["next_review_at"] or initial_review
                conn.execute(
                    """
                    UPDATE concept_mastery
                    SET exposure_count = ?,
                        mastery_score = ?,
                        last_practiced_at = ?,
                        next_review_at = ?
                    WHERE concept_id = ?
                    """,
                    (new_exp, round(new_mastery, 1), now_iso, next_rev, cid),
                )

            self._add_daily_activity(conn, analyses=1, xp=xp_gained)

        return {
            "snippet_id": snippet_id,
            "is_new_snippet": is_new,
            "xp_gained": xp_gained,
        }

    def record_quiz_answer(
        self,
        *,
        snippet_id: int | None,
        concept_id: str,
        question: str,
        selected_index: int,
        correct_index: int,
        question_id: int | None = None,
    ) -> dict[str, Any]:
        """Record a quiz attempt and update SM-2 spaced repetition + concept mastery + question_bank stats."""
        cid = concept_id if concept_id in CONCEPT_MAP else "variables_types"
        is_correct = int(selected_index == correct_index)
        now_dt = _utc_now()
        now_iso = _iso(now_dt) or ""
        xp_gained = 25 if is_correct else 5

        with self._connect() as conn:
            conn.execute(
                """
                INSERT INTO quiz_attempts (
                    snippet_id, concept_id, question, selected_index, correct_index, is_correct, created_at
                ) VALUES (?, ?, ?, ?, ?, ?, ?)
                """,
                (snippet_id, cid, question, selected_index, correct_index, is_correct, now_iso),
            )
            if question_id is not None:
                conn.execute(
                    """
                    UPDATE question_bank
                    SET times_asked = times_asked + 1,
                        times_correct = times_correct + ?,
                        last_asked_at = ?
                    WHERE id = ?
                    """,
                    (is_correct, now_iso, int(question_id)),
                )

            row = conn.execute(
                "SELECT * FROM concept_mastery WHERE concept_id = ?",
                (cid,),
            ).fetchone()
            exp = int(row["exposure_count"])
            q_total = int(row["quiz_total"]) + 1
            q_correct = int(row["quiz_correct"]) + is_correct
            mastery = float(row["mastery_score"])
            reps = int(row["sm2_repetitions"])
            ease = float(row["sm2_ease"])
            interval = float(row["sm2_interval_days"])

            if is_correct:
                q_grade = 5
                reps += 1
                if reps == 1:
                    interval = 1.0
                elif reps == 2:
                    interval = 6.0
                else:
                    interval = round(interval * ease, 1)
                ease = max(1.3, round(ease + (0.1 - (5 - q_grade) * (0.08 + (5 - q_grade) * 0.02)), 2))
                accuracy = q_correct / max(1, q_total)
                mastery = min(100.0, max(mastery + 22.0, 45.0 + accuracy * 45.0 + min(10.0, reps * 3.5)))
            else:
                reps = 0
                interval = 0.25  # Review again in 6 hours!
                ease = max(1.3, round(ease - 0.2, 2))
                mastery = max(12.0, mastery - 14.0)

            next_review_dt = now_dt + timedelta(days=interval)
            next_review_iso = _iso(next_review_dt)

            conn.execute(
                """
                UPDATE concept_mastery
                SET exposure_count = ?,
                    quiz_total = ?,
                    quiz_correct = ?,
                    mastery_score = ?,
                    sm2_repetitions = ?,
                    sm2_ease = ?,
                    sm2_interval_days = ?,
                    last_practiced_at = ?,
                    next_review_at = ?
                WHERE concept_id = ?
                """,
                (
                    max(1, exp),
                    q_total,
                    q_correct,
                    round(mastery, 1),
                    reps,
                    ease,
                    interval,
                    now_iso,
                    next_review_iso,
                    cid,
                ),
            )
            self._add_daily_activity(conn, quizzes=1, quizzes_correct=is_correct, xp=xp_gained)

        return {
            "concept_id": cid,
            "concept_name": CONCEPT_MAP[cid]["name"],
            "is_correct": bool(is_correct),
            "xp_gained": xp_gained,
            "mastery_score": round(mastery, 1),
            "sm2_interval_days": interval,
            "next_review_at": next_review_iso,
        }

    def _compute_streak(self, conn: sqlite3.Connection) -> int:
        rows = conn.execute(
            "SELECT activity_date FROM daily_activity WHERE xp_earned > 0 ORDER BY activity_date DESC"
        ).fetchall()
        if not rows:
            return 0
        dates = {r["activity_date"] for r in rows}
        streak = 0
        cursor = datetime.now().date()
        if cursor.strftime("%Y-%m-%d") not in dates:
            cursor = cursor - timedelta(days=1)
        while cursor.strftime("%Y-%m-%d") in dates:
            streak += 1
            cursor = cursor - timedelta(days=1)
        return streak

    def _row_to_question(self, row: sqlite3.Row) -> dict[str, Any]:
        cid = str(row["concept_id"])
        meta = CONCEPT_MAP.get(cid, {})
        return {
            "question_id": int(row["id"]),
            "q_key": str(row["q_key"]),
            "concept_id": cid,
            "concept_name": meta.get("name", cid),
            "difficulty": int(row["difficulty"]),
            "question": str(row["question"]),
            "options": json.loads(row["options_json"]),
            "answer_index": int(row["answer_index"]),
            "explanation": str(row["explanation"]),
            "times_asked": int(row["times_asked"]),
            "times_correct": int(row["times_correct"]),
            "source": "sqlite_question_bank",
        }

    def get_questions_for_concepts(
        self,
        concept_ids: list[str],
        *,
        focus_concept_id: str | None = None,
        limit: int = 3,
    ) -> list[dict[str, Any]]:
        """Select strictly topic-relevant, non-repeating questions from SQLite question_bank.
        Prioritizes unanswered questions first, then low-accuracy/weak questions, then least recently asked.
        """
        with self._connect() as conn:
            if focus_concept_id and focus_concept_id in CONCEPT_MAP:
                rows = conn.execute(
                    """
                    SELECT * FROM question_bank
                    WHERE concept_id = ?
                    ORDER BY
                        CASE WHEN times_asked = 0 THEN 0 ELSE 1 END ASC,
                        (CAST(times_correct AS REAL) / CASE WHEN times_asked = 0 THEN 1 ELSE times_asked END) ASC,
                        COALESCE(last_asked_at, '') ASC,
                        id ASC
                    LIMIT ?
                    """,
                    (focus_concept_id, limit),
                ).fetchall()
                return [self._row_to_question(r) for r in rows]

            valid_cids = [c for c in concept_ids if c in CONCEPT_MAP]
            if not valid_cids:
                valid_cids = ["variables_types"]

            # Prioritize Java 21 / higher-level concepts first so questions feel sharp & relevant
            valid_cids_sorted = sorted(
                dict.fromkeys(valid_cids),
                key=lambda c: (0 if CONCEPT_MAP[c].get("is_java21") else 1, -int(CONCEPT_MAP[c].get("level", 1))),
            )

            picked: list[dict[str, Any]] = []
            picked_ids: set[int] = set()
            # Round-robin across detected concepts so each concept gets represented without duplicates
            for cid in valid_cids_sorted:
                if len(picked) >= limit:
                    break
                row = conn.execute(
                    """
                    SELECT * FROM question_bank
                    WHERE concept_id = ?
                    ORDER BY
                        CASE WHEN times_asked = 0 THEN 0 ELSE 1 END ASC,
                        (CAST(times_correct AS REAL) / CASE WHEN times_asked = 0 THEN 1 ELSE times_asked END) ASC,
                        COALESCE(last_asked_at, '') ASC,
                        id ASC
                    LIMIT 1
                    """,
                    (cid,),
                ).fetchone()
                if row and int(row["id"]) not in picked_ids:
                    picked_ids.add(int(row["id"]))
                    picked.append(self._row_to_question(row))

            # Fill remaining slots from the same detected concepts (never pulling unrelated concepts!)
            if len(picked) < limit:
                placeholders = ",".join("?" for _ in valid_cids_sorted)
                rows = conn.execute(
                    f"""
                    SELECT * FROM question_bank
                    WHERE concept_id IN ({placeholders})
                    ORDER BY
                        CASE WHEN times_asked = 0 THEN 0 ELSE 1 END ASC,
                        (CAST(times_correct AS REAL) / CASE WHEN times_asked = 0 THEN 1 ELSE times_asked END) ASC,
                        COALESCE(last_asked_at, '') ASC,
                        id ASC
                    """,
                    valid_cids_sorted,
                ).fetchall()
                for r in rows:
                    if len(picked) >= limit:
                        break
                    if int(r["id"]) not in picked_ids:
                        picked_ids.add(int(r["id"]))
                        picked.append(self._row_to_question(r))
            return picked

    def get_concept_practice_pack(self, concept_id: str) -> dict[str, Any] | None:
        """Return the exclusive 1-to-1 Java SE 21 exercise + strictly matched SQLite questions for one concept."""
        if concept_id not in CONCEPT_MAP:
            return None
        with self._connect() as conn:
            ex_row = conn.execute(
                "SELECT * FROM concept_exercises WHERE concept_id = ?",
                (concept_id,),
            ).fetchone()
        if not ex_row:
            return None
        questions = self.get_questions_for_concepts([concept_id], focus_concept_id=concept_id, limit=3)
        return {
            "concept": dict(CONCEPT_MAP[concept_id]),
            "exercise": {
                "concept_id": str(ex_row["concept_id"]),
                "title": str(ex_row["title"]),
                "focus_points": str(ex_row["focus_points"]),
                "code": str(ex_row["code"]),
            },
            "questions": questions,
        }

    def _match_sample_for_concept(self, concept_id: str) -> str:
        # Each of the 18 concepts maps 1-to-1 to its own exclusive concept_exercises entry in SQLite
        return f"concept:{concept_id}"

    def get_dashboard(self) -> dict[str, Any]:
        """Compute full intelligent learning analytics, SM-2 review queue & adaptive recommendations."""
        now_dt = _utc_now()
        with self._connect() as conn:
            xp_row = conn.execute(
                "SELECT COALESCE(SUM(xp_earned), 0) AS xp, COALESCE(SUM(analyses_count), 0) AS analyses FROM daily_activity"
            ).fetchone()
            total_xp = int(xp_row["xp"])
            total_analyses = int(xp_row["analyses"])

            snip_row = conn.execute(
                "SELECT COUNT(*) AS cnt, COALESCE(SUM(is_favorite), 0) AS favs FROM snippets"
            ).fetchone()
            total_snippets = int(snip_row["cnt"])
            favorite_snippets = int(snip_row["favs"])

            quiz_row = conn.execute(
                "SELECT COUNT(*) AS cnt, COALESCE(SUM(is_correct), 0) AS ok FROM quiz_attempts"
            ).fetchone()
            total_quizzes = int(quiz_row["cnt"])
            correct_quizzes = int(quiz_row["ok"])
            accuracy_pct = round((correct_quizzes / total_quizzes) * 100.0, 1) if total_quizzes else 0.0

            streak_days = self._compute_streak(conn)

            mastery_rows = conn.execute("SELECT * FROM concept_mastery").fetchall()
            mastery_by_id = {r["concept_id"]: dict(r) for r in mastery_rows}

            q_counts = {
                r["concept_id"]: int(r["cnt"])
                for r in conn.execute(
                    "SELECT concept_id, COUNT(*) AS cnt FROM question_bank GROUP BY concept_id"
                ).fetchall()
            }
            ex_titles = {
                r["concept_id"]: str(r["title"])
                for r in conn.execute("SELECT concept_id, title FROM concept_exercises").fetchall()
            }

            recent_days = [
                dict(r)
                for r in conn.execute(
                    "SELECT * FROM daily_activity ORDER BY activity_date DESC LIMIT 7"
                ).fetchall()
            ]
            recent_days.reverse()

        concepts_list: list[dict[str, Any]] = []
        due_reviews: list[dict[str, Any]] = []
        practiced_weak: list[dict[str, Any]] = []
        unseen_concepts: list[dict[str, Any]] = []

        for meta in JAVA21_CONCEPTS:
            cid = meta["id"]
            st = mastery_by_id.get(cid, {})
            exp = int(st.get("exposure_count", 0))
            q_tot = int(st.get("quiz_total", 0))
            q_ok = int(st.get("quiz_correct", 0))
            score = round(float(st.get("mastery_score", 0.0)), 1)
            next_rev_str = st.get("next_review_at")
            next_rev_dt = _parse_iso(next_rev_str)
            is_due = bool(next_rev_dt is not None and next_rev_dt <= now_dt)

            if exp == 0 and q_tot == 0:
                status = "unseen"
                status_label = "尚未接觸"
            elif is_due:
                status = "review_due"
                status_label = "建議立即複習"
            elif score >= 80.0:
                status = "mastered"
                status_label = "已精熟"
            else:
                status = "learning"
                status_label = "學習成長中"

            item = {
                **meta,
                "exposure_count": exp,
                "quiz_total": q_tot,
                "quiz_correct": q_ok,
                "quiz_accuracy_pct": round((q_ok / q_tot) * 100.0, 1) if q_tot else None,
                "mastery_score": score,
                "sm2_repetitions": int(st.get("sm2_repetitions", 0)),
                "sm2_interval_days": float(st.get("sm2_interval_days", 1.0)),
                "last_practiced_at": st.get("last_practiced_at"),
                "next_review_at": next_rev_str,
                "is_due": is_due,
                "status": status,
                "status_label": status_label,
                "recommended_sample_id": self._match_sample_for_concept(cid),
                "practice_title": ex_titles.get(cid, meta["name"]),
                "question_count": q_counts.get(cid, 0),
            }
            concepts_list.append(item)

            if is_due:
                due_reviews.append(item)
            if exp > 0 or q_tot > 0:
                if score < 75.0:
                    practiced_weak.append(item)
            else:
                unseen_concepts.append(item)

        practiced_weak.sort(key=lambda x: (x["mastery_score"], x["level"]))
        unseen_concepts.sort(key=lambda x: (x["level"], 0 if not x["is_java21"] else 1))
        due_reviews.sort(key=lambda x: x["mastery_score"])

        overall_mastery = round(
            sum(c["mastery_score"] for c in concepts_list) / max(1, len(concepts_list)), 1
        )
        j21_concepts = [c for c in concepts_list if c["is_java21"]]
        java21_mastery = round(
            sum(c["mastery_score"] for c in j21_concepts) / max(1, len(j21_concepts)), 1
        )

        # XP & Level calculation (120 XP per level)
        level = 1 + (total_xp // 120)
        xp_in_level = total_xp % 120
        level_progress_pct = round((xp_in_level / 120.0) * 100.0, 1)

        # Smart Adaptive Recommendations (up to 3 actionable cards)
        recommendations: list[dict[str, Any]] = []
        used_cids: set[str] = set()

        if due_reviews:
            top_due = due_reviews[0]
            used_cids.add(top_due["id"])
            recommendations.append({
                "badge": "SM-2 記憶曲線到期",
                "tone": "urgent",
                "title": f"複習強化：{top_due['name']}",
                "reason": f"目前熟練度 {top_due['mastery_score']}%，已到達間隔重複最佳複習點，重新練習並答題可鞏固長期記憶。",
                "concept_id": top_due["id"],
                "sample_id": top_due["recommended_sample_id"],
            })

        if practiced_weak:
            for weak in practiced_weak:
                if weak["id"] not in used_cids:
                    used_cids.add(weak["id"])
                    recommendations.append({
                        "badge": "弱點觀念補強",
                        "tone": "warn",
                        "title": f"突破瓶頸：{weak['name']}",
                        "reason": f"你已接觸過此觀念但熟練度僅 {weak['mastery_score']}%，建議透過 Stack/Heap 記憶體動畫與隨堂測驗加深理解。",
                        "concept_id": weak["id"],
                        "sample_id": weak["recommended_sample_id"],
                    })
                    break

        # Recommend next unseen progressive concept
        for nxt in unseen_concepts:
            if nxt["id"] not in used_cids:
                used_cids.add(nxt["id"])
                recommendations.append({
                    "badge": "下一步推薦學習",
                    "tone": "primary",
                    "title": f"解鎖新技能：{nxt['name']}",
                    "reason": nxt["summary"],
                    "concept_id": nxt["id"],
                    "sample_id": nxt["recommended_sample_id"],
                })
                break

        # Always include a Java SE 21 modern feature recommendation if fewer than 3
        if len(recommendations) < 3:
            for j21 in sorted(j21_concepts, key=lambda x: x["mastery_score"]):
                if j21["id"] not in used_cids:
                    used_cids.add(j21["id"])
                    recommendations.append({
                        "badge": "Java 21 現代特訓",
                        "tone": "java21",
                        "title": f"體驗現代寫法：{j21['name']}",
                        "reason": j21["summary"],
                        "concept_id": j21["id"],
                        "sample_id": j21["recommended_sample_id"],
                    })
                    break

        return {
            "summary": {
                "total_xp": total_xp,
                "level": level,
                "level_title": _level_title(level),
                "xp_in_level": xp_in_level,
                "xp_next_level": 120,
                "level_progress_pct": level_progress_pct,
                "streak_days": streak_days,
                "total_analyses": total_analyses,
                "total_snippets": total_snippets,
                "favorite_snippets": favorite_snippets,
                "total_quizzes": total_quizzes,
                "quiz_accuracy_pct": accuracy_pct,
                "overall_mastery_pct": overall_mastery,
                "java21_mastery_pct": java21_mastery,
                "mastered_count": sum(1 for c in concepts_list if c["status"] == "mastered"),
                "due_review_count": len(due_reviews),
            },
            "concepts": concepts_list,
            "due_reviews": due_reviews[:5],
            "weak_concepts": practiced_weak[:5],
            "recommendations": recommendations[:3],
            "recent_activity": recent_days,
        }

    def list_snippets(self, q: str = "", fav_only: bool = False, limit: int = 80) -> list[dict[str, Any]]:
        sql = "SELECT * FROM snippets WHERE 1=1"
        params: list[Any] = []
        if fav_only:
            sql += " AND is_favorite = 1"
        if q.strip():
            like = f"%{q.strip()}%"
            sql += " AND (title LIKE ? OR code LIKE ? OR personal_note LIKE ? OR analysis_summary LIKE ?)"
            params.extend([like, like, like, like])
        sql += " ORDER BY is_favorite DESC, updated_at DESC LIMIT ?"
        params.append(limit)

        with self._connect() as conn:
            rows = conn.execute(sql, params).fetchall()
        result = []
        for r in rows:
            d = dict(r)
            try:
                cids = json.loads(d.get("concepts_json") or "[]")
            except json.JSONDecodeError:
                cids = []
            d["concept_ids"] = cids
            d["concept_names"] = [CONCEPT_MAP[c]["name"] for c in cids if c in CONCEPT_MAP]
            d["is_favorite"] = bool(d["is_favorite"])
            result.append(d)
        return result

    def get_snippet(self, snippet_id: int) -> dict[str, Any] | None:
        with self._connect() as conn:
            r = conn.execute("SELECT * FROM snippets WHERE id = ?", (snippet_id,)).fetchone()
        if not r:
            return None
        d = dict(r)
        try:
            d["concept_ids"] = json.loads(d.get("concepts_json") or "[]")
        except json.JSONDecodeError:
            d["concept_ids"] = []
        d["is_favorite"] = bool(d["is_favorite"])
        return d

    def toggle_favorite(self, snippet_id: int) -> dict[str, Any] | None:
        with self._connect() as conn:
            row = conn.execute("SELECT is_favorite FROM snippets WHERE id = ?", (snippet_id,)).fetchone()
            if not row:
                return None
            new_val = 0 if int(row["is_favorite"]) else 1
            conn.execute(
                "UPDATE snippets SET is_favorite = ?, updated_at = ? WHERE id = ?",
                (new_val, _iso(_utc_now()), snippet_id),
            )
        return {"id": snippet_id, "is_favorite": bool(new_val)}

    def update_note(self, snippet_id: int, note: str) -> dict[str, Any] | None:
        with self._connect() as conn:
            cur = conn.execute(
                "UPDATE snippets SET personal_note = ?, updated_at = ? WHERE id = ?",
                (note, _iso(_utc_now()), snippet_id),
            )
            if cur.rowcount == 0:
                return None
        return {"id": snippet_id, "personal_note": note}

    def delete_snippet(self, snippet_id: int) -> bool:
        with self._connect() as conn:
            cur = conn.execute("DELETE FROM snippets WHERE id = ?", (snippet_id,))
            return cur.rowcount > 0

    def export_learning_report_md(self) -> str:
        """Generate a comprehensive Traditional Chinese Markdown portfolio report."""
        dash = self.get_dashboard()
        s = dash["summary"]
        snippets = self.list_snippets(limit=30)

        lines = [
            "# Java SE 21 智慧視覺學習成長報告",
            "",
            f"- 產生時間：{datetime.now().strftime('%Y-%m-%d %H:%M:%S')}",
            f"- 學習者等級：**Lv.{s['level']} {s['level_title']}**（累計 {s['total_xp']} XP）",
            f"- 連續學習天數：**{s['streak_days']} 天**",
            f"- 總體觀念熟練度：**{s['overall_mastery_pct']}%**｜Java 21 新特性熟練度：**{s['java21_mastery_pct']}%**",
            f"- 程式碼解析次數：{s['total_analyses']} 次｜隨堂測驗答對率：{s['quiz_accuracy_pct']}%（共 {s['total_quizzes']} 題）",
            "",
            "## 1. 智慧複習與下一步建議",
            "",
        ]
        for rec in dash["recommendations"]:
            lines.append(f"- **[{rec['badge']}] {rec['title']}**：{rec['reason']}")

        lines += [
            "",
            "## 2. Java SE 21 18 大核心觀念熟練度矩陣",
            "",
            "| 類別 | 核心觀念 | 狀態 | 熟練度 | 接觸次數 | 測驗答對/總數 | 下次 SM-2 複習 |",
            "|---|---|---|---:|---:|---:|---|",
        ]
        for c in dash["concepts"]:
            next_rev = (c["next_review_at"] or "—")[:10]
            lines.append(
                f"| {c['category']} | {c['name']} | {c['status_label']} | {c['mastery_score']}% | "
                f"{c['exposure_count']} | {c['quiz_correct']}/{c['quiz_total']} | {next_rev} |"
            )

        lines += ["", "## 3. 個人收藏與學習筆記程式碼庫", ""]
        if not snippets:
            lines.append("_目前尚未儲存程式碼片段，貼上第一段 Java 21 程式碼開始累積知識庫！_")
        else:
            for item in snippets:
                star = "★ " if item["is_favorite"] else ""
                tags = "、".join(item["concept_names"]) or "綜合語法"
                lines.append(f"### {star}{item['title']}（{item['difficulty_label']}）")
                lines.append(f"- 涉及觀念：{tags}")
                if item.get("personal_note"):
                    lines.append(f"- 個人筆記：{item['personal_note']}")
                lines.append("")
                lines.append("```java")
                lines.append(item["code"])
                lines.append("```")
                lines.append("")

        return "\n".join(lines)
