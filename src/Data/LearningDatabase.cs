using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Web.Script.Serialization;
using Java21VisualTutorWpf.Config;
using Java21VisualTutorWpf.Models;

namespace Java21VisualTutorWpf.Data
{
    /// <summary>
    /// Thread-safe SQLite Intelligent Adaptive Learning Database:
    /// SM-2 Spaced Repetition, 18-Concept Mastery Matrix, 54-Question Topic-Locked Bank,
    /// 18 Exclusive 1-to-1 Practice Exercises, Personal Snippet Knowledge Base & Markdown Growth Report.
    /// </summary>
    public sealed class LearningDatabase
    {
        private static readonly Tuple<int, string>[] LevelTitles = new[]
        {
            Tuple.Create(1, "Java 21 萌芽學徒"),
            Tuple.Create(2, "語法探索者"),
            Tuple.Create(3, "流程邏輯繪師"),
            Tuple.Create(4, "Stack/Heap 記憶體洞察師"),
            Tuple.Create(5, "Java 21 現代語法工匠"),
            Tuple.Create(7, "JVM 架構領航員"),
            Tuple.Create(10, "Java SE 21 視覺宗師")
        };

        private readonly object _syncLock = new object();
        private readonly JavaScriptSerializer _json = new JavaScriptSerializer { MaxJsonLength = 8 * 1024 * 1024 };

        public string DbPath { get; private set; }

        public LearningDatabase(string dbPath = null)
        {
            DbPath = string.IsNullOrEmpty(dbPath) ? AppConfig.GetDefaultDbPath() : dbPath;
            string parent = Path.GetDirectoryName(DbPath);
            if (!string.IsNullOrEmpty(parent))
            {
                Directory.CreateDirectory(parent);
            }
            InitSchema();
        }

        private SqliteConnectionHandle Connect()
        {
            return new SqliteConnectionHandle(DbPath);
        }

        private static DateTime UtcNowSeconds()
        {
            DateTime now = DateTime.UtcNow;
            return new DateTime(now.Year, now.Month, now.Day, now.Hour, now.Minute, now.Second, DateTimeKind.Utc);
        }

        private static string ToIso(DateTime? dt)
        {
            if (!dt.HasValue) return null;
            return dt.Value.ToString("yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture) + "Z";
        }

        private static DateTime? ParseIso(string val)
        {
            if (string.IsNullOrWhiteSpace(val)) return null;
            DateTime parsed;
            if (DateTime.TryParse(val.Replace("Z", ""), CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out parsed))
            {
                return parsed;
            }
            return null;
        }

        private static string TodayStr()
        {
            return DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        }

        private static string LevelTitle(int level)
        {
            string title = LevelTitles[0].Item2;
            foreach (var pair in LevelTitles)
            {
                if (level >= pair.Item1)
                {
                    title = pair.Item2;
                }
            }
            return title;
        }

        private static string ComputeSha256Hex(string input)
        {
            using (var sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(input ?? ""));
                var sb = new StringBuilder(hash.Length * 2);
                for (int i = 0; i < hash.Length; i++)
                {
                    sb.Append(hash[i].ToString("x2", CultureInfo.InvariantCulture));
                }
                return sb.ToString();
            }
        }

        private void InitSchema()
        {
            lock (_syncLock)
            {
                using (var conn = Connect())
                {
                    conn.ExecuteScript(@"
CREATE TABLE IF NOT EXISTS snippets (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    code_hash TEXT UNIQUE NOT NULL,
    title TEXT NOT NULL,
    code TEXT NOT NULL,
    difficulty_level INTEGER NOT NULL DEFAULT 1,
    difficulty_label TEXT NOT NULL DEFAULT '入門 Lv.1',
    auto_category TEXT NOT NULL DEFAULT '基礎語法與流程控制',
    is_custom_example INTEGER NOT NULL DEFAULT 0,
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
");
                    EnsureSnippetsSchemaUpgraded(conn);
                    conn.ExecuteScript("BEGIN TRANSACTION;");
                    try
                    {
                        foreach (var c in Java21Samples.Concepts)
                        {
                            conn.ExecuteNonQuery("INSERT OR IGNORE INTO concept_mastery (concept_id) VALUES (?);", c.Id);
                        }
                        foreach (var kv in Java21QuestionBank.ConceptExercises)
                        {
                            var ex = kv.Value;
                            conn.ExecuteNonQuery(
                                "INSERT OR IGNORE INTO concept_exercises (concept_id, title, focus_points, code) VALUES (?, ?, ?, ?);",
                                ex.ConceptId, ex.Title, ex.FocusPoints, ex.Code);
                        }
                        foreach (var q in Java21QuestionBank.QuestionBankSeed)
                        {
                            string optsJson = _json.Serialize(q.Options);
                            conn.ExecuteNonQuery(
                                "INSERT OR IGNORE INTO question_bank (q_key, concept_id, difficulty, question, options_json, answer_index, explanation) VALUES (?, ?, ?, ?, ?, ?, ?);",
                                q.QKey, q.ConceptId, q.Difficulty, q.Question, optsJson, q.AnswerIndex, q.Explanation);
                        }
                        conn.ExecuteScript("COMMIT;");
                    }
                    catch
                    {
                        try { conn.ExecuteScript("ROLLBACK;"); } catch { }
                        throw;
                    }
                }
            }
        }

        private static void EnsureSnippetsSchemaUpgraded(SqliteConnectionHandle conn)
        {
            var cols = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var r in conn.Query("PRAGMA table_info(snippets);"))
            {
                cols.Add(r.GetString("name"));
            }
            if (!cols.Contains("auto_category"))
            {
                conn.ExecuteNonQuery("ALTER TABLE snippets ADD COLUMN auto_category TEXT NOT NULL DEFAULT '基礎語法與流程控制';");
            }
            if (!cols.Contains("is_custom_example"))
            {
                conn.ExecuteNonQuery("ALTER TABLE snippets ADD COLUMN is_custom_example INTEGER NOT NULL DEFAULT 0;");
            }
        }

        private static bool IsBuiltInCodeHash(string codeHash)
        {
            foreach (var s in Java21Samples.CuratedSamples)
            {
                string norm = (s.Code ?? "").Trim().Replace("\r\n", "\n");
                if (ComputeSha256Hex(norm) == codeHash) return true;
            }
            foreach (var kv in Java21QuestionBank.ConceptExercises)
            {
                string norm = (kv.Value.Code ?? "").Trim().Replace("\r\n", "\n");
                if (ComputeSha256Hex(norm) == codeHash) return true;
            }
            return false;
        }

        private void AddDailyActivity(SqliteConnectionHandle conn, int analyses, int quizzes, int quizzesCorrect, int xp)
        {
            string today = TodayStr();
            conn.ExecuteNonQuery(
                @"INSERT INTO daily_activity (activity_date, analyses_count, quizzes_count, quizzes_correct, xp_earned)
                  VALUES (?, ?, ?, ?, ?)
                  ON CONFLICT(activity_date) DO UPDATE SET
                    analyses_count = analyses_count + excluded.analyses_count,
                    quizzes_count = quizzes_count + excluded.quizzes_count,
                    quizzes_correct = quizzes_correct + excluded.quizzes_correct,
                    xp_earned = xp_earned + excluded.xp_earned;",
                today, analyses, quizzes, quizzesCorrect, xp);
        }

        public AnalysisRecordResult RecordAnalysis(string code, AnalysisResult analysis, string customTitle = "", bool? forceCustomExample = null)
        {
            string normalized = (code ?? "").Trim().Replace("\r\n", "\n");
            string codeHash = ComputeSha256Hex(normalized);
            DateTime nowDt = UtcNowSeconds();
            string nowIso = ToIso(nowDt);
            string title = (!string.IsNullOrWhiteSpace(customTitle) ? customTitle : (analysis != null && !string.IsNullOrWhiteSpace(analysis.Title) ? analysis.Title : "Java 21 練習片段")).Trim();

            var conceptIds = new List<string>();
            if (analysis != null && analysis.Concepts != null)
            {
                foreach (var c in analysis.Concepts)
                {
                    if (c != null && Java21Samples.ConceptMap.ContainsKey(c.Id) && !conceptIds.Contains(c.Id))
                    {
                        conceptIds.Add(c.Id);
                    }
                }
            }

            string conceptsJson = _json.Serialize(conceptIds);
            string summary = analysis != null ? (analysis.PlainOverview ?? "") : "";
            int diffLvl = analysis != null ? analysis.DifficultyLevel : 1;
            string diffLbl = analysis != null && !string.IsNullOrEmpty(analysis.DifficultyLabel) ? analysis.DifficultyLabel : "入門 Lv.1";
            string autoCat = analysis != null && !string.IsNullOrWhiteSpace(analysis.AutoCategory) ? analysis.AutoCategory.Trim() : "基礎語法與流程控制";
            bool isCustom = forceCustomExample.HasValue ? forceCustomExample.Value : !IsBuiltInCodeHash(codeHash);
            int isCustomInt = isCustom ? 1 : 0;

            int snippetId;
            bool isNew;
            int xpGained;

            lock (_syncLock)
            {
                using (var conn = Connect())
                {
                    conn.ExecuteScript("BEGIN TRANSACTION;");
                    try
                    {
                        var existing = conn.QueryFirstOrDefault("SELECT id, view_count, is_custom_example FROM snippets WHERE code_hash = ?;", codeHash);
                        if (existing != null)
                        {
                            snippetId = existing.GetInt("id");
                            isNew = false;
                            int keepCustom = Math.Max(existing.GetInt("is_custom_example"), isCustomInt);
                            isCustom = keepCustom != 0;
                            string trimCustom = (customTitle ?? "").Trim();
                            conn.ExecuteNonQuery(
                                @"UPDATE snippets
                                  SET title = CASE WHEN ? != '' THEN ? ELSE title END,
                                      difficulty_level = ?,
                                      difficulty_label = ?,
                                      auto_category = ?,
                                      is_custom_example = ?,
                                      concepts_json = ?,
                                      analysis_summary = ?,
                                      view_count = view_count + 1,
                                      updated_at = ?
                                  WHERE id = ?;",
                                trimCustom, title, diffLvl, diffLbl, autoCat, keepCustom, conceptsJson, summary, nowIso, snippetId);
                            xpGained = 5;
                        }
                        else
                        {
                            isNew = true;
                            conn.ExecuteNonQuery(
                                @"INSERT INTO snippets (
                                      code_hash, title, code, difficulty_level, difficulty_label,
                                      auto_category, is_custom_example,
                                      concepts_json, analysis_summary, created_at, updated_at
                                  ) VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?);",
                                codeHash, title, normalized, diffLvl, diffLbl, autoCat, isCustomInt, conceptsJson, summary, nowIso, nowIso);
                            snippetId = (int)conn.LastInsertRowId();
                            xpGained = 15;
                        }

                        string initialReview = ToIso(nowDt.AddDays(1));
                        foreach (string cid in conceptIds)
                        {
                            var row = conn.QueryFirstOrDefault("SELECT exposure_count, mastery_score, next_review_at FROM concept_mastery WHERE concept_id = ?;", cid);
                            if (row == null) continue;
                            int newExp = row.GetInt("exposure_count") + 1;
                            double curMastery = row.GetDouble("mastery_score");
                            double boost = (newExp == 1) ? 14.0 : 6.0;
                            double newMastery = (curMastery < 42.0) ? Math.Min(42.0, curMastery + boost) : curMastery;
                            string nextRev = row.GetNullableString("next_review_at") ?? initialReview;
                            conn.ExecuteNonQuery(
                                @"UPDATE concept_mastery
                                  SET exposure_count = ?, mastery_score = ?, last_practiced_at = ?, next_review_at = ?
                                  WHERE concept_id = ?;",
                                newExp, Math.Round(newMastery, 1), nowIso, nextRev, cid);
                        }

                        AddDailyActivity(conn, 1, 0, 0, xpGained);
                        conn.ExecuteScript("COMMIT;");
                    }
                    catch
                    {
                        try { conn.ExecuteScript("ROLLBACK;"); } catch { }
                        throw;
                    }
                }
            }

            return new AnalysisRecordResult
            {
                SnippetId = snippetId,
                IsNewSnippet = isNew,
                IsCustomExample = isCustom,
                AutoCategory = autoCat,
                XpGained = xpGained
            };
        }

        public QuizSubmitResult RecordQuizAnswer(int? snippetId, string conceptId, string question, int selectedIndex, int correctIndex, int? questionId = null)
        {
            string cid = (!string.IsNullOrEmpty(conceptId) && Java21Samples.ConceptMap.ContainsKey(conceptId)) ? conceptId : "variables_types";
            int isCorrect = (selectedIndex == correctIndex) ? 1 : 0;
            DateTime nowDt = UtcNowSeconds();
            string nowIso = ToIso(nowDt);
            int xpGained = (isCorrect == 1) ? 25 : 5;

            double mastery;
            double interval;
            string nextReviewIso;

            lock (_syncLock)
            {
                using (var conn = Connect())
                {
                    conn.ExecuteScript("BEGIN TRANSACTION;");
                    try
                    {
                        conn.ExecuteNonQuery(
                            @"INSERT INTO quiz_attempts (
                                  snippet_id, concept_id, question, selected_index, correct_index, is_correct, created_at
                              ) VALUES (?, ?, ?, ?, ?, ?, ?);",
                            snippetId.HasValue ? (object)snippetId.Value : null,
                            cid, question ?? "", selectedIndex, correctIndex, isCorrect, nowIso);

                        if (questionId.HasValue)
                        {
                            conn.ExecuteNonQuery(
                                @"UPDATE question_bank
                                  SET times_asked = times_asked + 1,
                                      times_correct = times_correct + ?,
                                      last_asked_at = ?
                                  WHERE id = ?;",
                                isCorrect, nowIso, questionId.Value);
                        }

                        var row = conn.QueryFirstOrDefault("SELECT * FROM concept_mastery WHERE concept_id = ?;", cid);
                        int exp = row.GetInt("exposure_count");
                        int qTotal = row.GetInt("quiz_total") + 1;
                        int qCorrect = row.GetInt("quiz_correct") + isCorrect;
                        mastery = row.GetDouble("mastery_score");
                        int reps = row.GetInt("sm2_repetitions");
                        double ease = row.GetDouble("sm2_ease", 2.5);
                        interval = row.GetDouble("sm2_interval_days", 1.0);

                        if (isCorrect == 1)
                        {
                            int qGrade = 5;
                            reps += 1;
                            if (reps == 1) interval = 1.0;
                            else if (reps == 2) interval = 6.0;
                            else interval = Math.Round(interval * ease, 1);

                            ease = Math.Max(1.3, Math.Round(ease + (0.1 - (5 - qGrade) * (0.08 + (5 - qGrade) * 0.02)), 2));
                            double accuracy = (double)qCorrect / Math.Max(1, qTotal);
                            mastery = Math.Min(100.0, Math.Max(mastery + 22.0, 45.0 + accuracy * 45.0 + Math.Min(10.0, reps * 3.5)));
                        }
                        else
                        {
                            reps = 0;
                            interval = 0.25; // Review again in 6 hours!
                            ease = Math.Max(1.3, Math.Round(ease - 0.2, 2));
                            mastery = Math.Max(12.0, mastery - 14.0);
                        }

                        DateTime nextReviewDt = nowDt.AddDays(interval);
                        nextReviewIso = ToIso(nextReviewDt);

                        conn.ExecuteNonQuery(
                            @"UPDATE concept_mastery
                              SET exposure_count = ?,
                                  quiz_total = ?,
                                  quiz_correct = ?,
                                  mastery_score = ?,
                                  sm2_repetitions = ?,
                                  sm2_ease = ?,
                                  sm2_interval_days = ?,
                                  last_practiced_at = ?,
                                  next_review_at = ?
                              WHERE concept_id = ?;",
                            Math.Max(1, exp), qTotal, qCorrect, Math.Round(mastery, 1), reps, ease, interval, nowIso, nextReviewIso, cid);

                        AddDailyActivity(conn, 0, 1, isCorrect, xpGained);
                        conn.ExecuteScript("COMMIT;");
                    }
                    catch
                    {
                        try { conn.ExecuteScript("ROLLBACK;"); } catch { }
                        throw;
                    }
                }
            }

            return new QuizSubmitResult
            {
                ConceptId = cid,
                ConceptName = Java21Samples.ConceptMap[cid].Name,
                IsCorrect = isCorrect == 1,
                XpGained = xpGained,
                MasteryScore = Math.Round(mastery, 1),
                Sm2IntervalDays = interval,
                NextReviewAt = nextReviewIso
            };
        }

        private int ComputeStreak(SqliteConnectionHandle conn)
        {
            var rows = conn.Query("SELECT activity_date FROM daily_activity WHERE xp_earned > 0 ORDER BY activity_date DESC;");
            if (rows.Count == 0) return 0;
            var dates = new HashSet<string>(rows.Select(r => r.GetString("activity_date")));
            int streak = 0;
            DateTime cursor = DateTime.Now.Date;
            if (!dates.Contains(cursor.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)))
            {
                cursor = cursor.AddDays(-1);
            }
            while (dates.Contains(cursor.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)))
            {
                streak++;
                cursor = cursor.AddDays(-1);
            }
            return streak;
        }

        private QuizQuestion RowToQuestion(SqliteRow row)
        {
            string cid = row.GetString("concept_id");
            ConceptMeta meta;
            Java21Samples.ConceptMap.TryGetValue(cid, out meta);
            List<string> opts;
            try
            {
                opts = _json.Deserialize<List<string>>(row.GetString("options_json", "[]")) ?? new List<string>();
            }
            catch
            {
                opts = new List<string>();
            }

            return new QuizQuestion
            {
                QuestionId = row.GetInt("id"),
                QKey = row.GetString("q_key"),
                ConceptId = cid,
                ConceptName = meta != null ? meta.Name : cid,
                Difficulty = row.GetInt("difficulty", 1),
                Question = row.GetString("question"),
                Options = opts,
                AnswerIndex = row.GetInt("answer_index"),
                Explanation = row.GetString("explanation"),
                TimesAsked = row.GetInt("times_asked"),
                TimesCorrect = row.GetInt("times_correct"),
                Source = "sqlite_question_bank"
            };
        }

        public List<QuizQuestion> GetQuestionsForConcepts(List<string> conceptIds, string focusConceptId = null, int limit = 3)
        {
            lock (_syncLock)
            {
                using (var conn = Connect())
                {
                    if (!string.IsNullOrEmpty(focusConceptId) && Java21Samples.ConceptMap.ContainsKey(focusConceptId))
                    {
                        var rows = conn.Query(
                            @"SELECT * FROM question_bank
                              WHERE concept_id = ?
                              ORDER BY
                                  CASE WHEN times_asked = 0 THEN 0 ELSE 1 END ASC,
                                  (CAST(times_correct AS REAL) / CASE WHEN times_asked = 0 THEN 1 ELSE times_asked END) ASC,
                                  COALESCE(last_asked_at, '') ASC,
                                  id ASC
                              LIMIT ?;",
                            focusConceptId, limit);
                        return rows.Select(RowToQuestion).ToList();
                    }

                    var valid = new List<string>();
                    if (conceptIds != null)
                    {
                        foreach (string c in conceptIds)
                        {
                            if (Java21Samples.ConceptMap.ContainsKey(c) && !valid.Contains(c))
                            {
                                valid.Add(c);
                            }
                        }
                    }
                    if (valid.Count == 0) valid.Add("variables_types");

                    var sorted = valid
                        .OrderBy(c => Java21Samples.ConceptMap[c].IsJava21 ? 0 : 1)
                        .ThenByDescending(c => Java21Samples.ConceptMap[c].Level)
                        .ToList();

                    var picked = new List<QuizQuestion>();
                    var pickedIds = new HashSet<int>();

                    foreach (string cid in sorted)
                    {
                        if (picked.Count >= limit) break;
                        var row = conn.QueryFirstOrDefault(
                            @"SELECT * FROM question_bank
                              WHERE concept_id = ?
                              ORDER BY
                                  CASE WHEN times_asked = 0 THEN 0 ELSE 1 END ASC,
                                  (CAST(times_correct AS REAL) / CASE WHEN times_asked = 0 THEN 1 ELSE times_asked END) ASC,
                                  COALESCE(last_asked_at, '') ASC,
                                  id ASC
                              LIMIT 1;",
                            cid);
                        if (row != null)
                        {
                            int qid = row.GetInt("id");
                            if (!pickedIds.Contains(qid))
                            {
                                pickedIds.Add(qid);
                                picked.Add(RowToQuestion(row));
                            }
                        }
                    }

                    if (picked.Count < limit)
                    {
                        string placeholders = string.Join(",", sorted.Select(_ => "?").ToArray());
                        object[] args = sorted.Cast<object>().ToArray();
                        var rows = conn.Query(
                            "SELECT * FROM question_bank WHERE concept_id IN (" + placeholders + @")
                             ORDER BY
                                 CASE WHEN times_asked = 0 THEN 0 ELSE 1 END ASC,
                                 (CAST(times_correct AS REAL) / CASE WHEN times_asked = 0 THEN 1 ELSE times_asked END) ASC,
                                 COALESCE(last_asked_at, '') ASC,
                                 id ASC;",
                            args);
                        foreach (var r in rows)
                        {
                            if (picked.Count >= limit) break;
                            int qid = r.GetInt("id");
                            if (!pickedIds.Contains(qid))
                            {
                                pickedIds.Add(qid);
                                picked.Add(RowToQuestion(r));
                            }
                        }
                    }

                    return picked;
                }
            }
        }

        public ConceptPracticePack GetConceptPracticePack(string conceptId)
        {
            ConceptMeta meta;
            if (string.IsNullOrEmpty(conceptId) || !Java21Samples.ConceptMap.TryGetValue(conceptId, out meta))
            {
                return null;
            }

            ConceptExercise exercise = null;
            lock (_syncLock)
            {
                using (var conn = Connect())
                {
                    var row = conn.QueryFirstOrDefault("SELECT * FROM concept_exercises WHERE concept_id = ?;", conceptId);
                    if (row != null)
                    {
                        exercise = new ConceptExercise
                        {
                            ConceptId = row.GetString("concept_id"),
                            Title = row.GetString("title"),
                            FocusPoints = row.GetString("focus_points"),
                            Code = row.GetString("code")
                        };
                    }
                }
            }
            if (exercise == null) return null;

            var qs = GetQuestionsForConcepts(new List<string> { conceptId }, conceptId, 3);
            return new ConceptPracticePack
            {
                Concept = meta,
                Exercise = exercise,
                Questions = qs
            };
        }

        public DashboardData GetDashboard()
        {
            DateTime nowDt = UtcNowSeconds();
            int totalXp, totalAnalyses, totalSnippets, favoriteSnippets, totalQuizzes, correctQuizzes, streakDays;
            var masteryById = new Dictionary<string, SqliteRow>();
            var qCounts = new Dictionary<string, int>();
            var exTitles = new Dictionary<string, string>();
            var recentDays = new List<DailyActivityItem>();

            lock (_syncLock)
            {
                using (var conn = Connect())
                {
                    var xpRow = conn.QueryFirstOrDefault("SELECT COALESCE(SUM(xp_earned), 0) AS xp, COALESCE(SUM(analyses_count), 0) AS analyses FROM daily_activity;");
                    totalXp = xpRow != null ? xpRow.GetInt("xp") : 0;
                    totalAnalyses = xpRow != null ? xpRow.GetInt("analyses") : 0;

                    var snipRow = conn.QueryFirstOrDefault("SELECT COUNT(*) AS cnt, COALESCE(SUM(is_favorite), 0) AS favs FROM snippets;");
                    totalSnippets = snipRow != null ? snipRow.GetInt("cnt") : 0;
                    favoriteSnippets = snipRow != null ? snipRow.GetInt("favs") : 0;

                    var quizRow = conn.QueryFirstOrDefault("SELECT COUNT(*) AS cnt, COALESCE(SUM(is_correct), 0) AS ok FROM quiz_attempts;");
                    totalQuizzes = quizRow != null ? quizRow.GetInt("cnt") : 0;
                    correctQuizzes = quizRow != null ? quizRow.GetInt("ok") : 0;

                    streakDays = ComputeStreak(conn);

                    foreach (var r in conn.Query("SELECT * FROM concept_mastery;"))
                    {
                        masteryById[r.GetString("concept_id")] = r;
                    }
                    foreach (var r in conn.Query("SELECT concept_id, COUNT(*) AS cnt FROM question_bank GROUP BY concept_id;"))
                    {
                        qCounts[r.GetString("concept_id")] = r.GetInt("cnt");
                    }
                    foreach (var r in conn.Query("SELECT concept_id, title FROM concept_exercises;"))
                    {
                        exTitles[r.GetString("concept_id")] = r.GetString("title");
                    }
                    foreach (var r in conn.Query("SELECT * FROM daily_activity ORDER BY activity_date DESC LIMIT 7;"))
                    {
                        recentDays.Add(new DailyActivityItem
                        {
                            ActivityDate = r.GetString("activity_date"),
                            AnalysesCount = r.GetInt("analyses_count"),
                            QuizzesCount = r.GetInt("quizzes_count"),
                            QuizzesCorrect = r.GetInt("quizzes_correct"),
                            XpEarned = r.GetInt("xp_earned")
                        });
                    }
                    recentDays.Reverse();
                }
            }

            double accuracyPct = totalQuizzes > 0 ? Math.Round(((double)correctQuizzes / totalQuizzes) * 100.0, 1) : 0.0;

            var conceptsList = new List<ConceptMasteryItem>();
            var dueReviews = new List<ConceptMasteryItem>();
            var practicedWeak = new List<ConceptMasteryItem>();
            var unseenConcepts = new List<ConceptMasteryItem>();

            foreach (var meta in Java21Samples.Concepts)
            {
                SqliteRow st;
                masteryById.TryGetValue(meta.Id, out st);
                int exp = st != null ? st.GetInt("exposure_count") : 0;
                int qTot = st != null ? st.GetInt("quiz_total") : 0;
                int qOk = st != null ? st.GetInt("quiz_correct") : 0;
                double score = st != null ? Math.Round(st.GetDouble("mastery_score"), 1) : 0.0;
                string nextRevStr = st != null ? st.GetNullableString("next_review_at") : null;
                DateTime? nextRevDt = ParseIso(nextRevStr);
                bool isDue = nextRevDt.HasValue && nextRevDt.Value <= nowDt;

                string status, statusLabel;
                if (exp == 0 && qTot == 0)
                {
                    status = "unseen";
                    statusLabel = "尚未接觸";
                }
                else if (isDue)
                {
                    status = "review_due";
                    statusLabel = "建議立即複習";
                }
                else if (score >= 80.0)
                {
                    status = "mastered";
                    statusLabel = "已精熟";
                }
                else
                {
                    status = "learning";
                    statusLabel = "學習成長中";
                }

                string pracTitle;
                if (!exTitles.TryGetValue(meta.Id, out pracTitle)) pracTitle = meta.Name;
                int qCnt;
                qCounts.TryGetValue(meta.Id, out qCnt);

                var item = new ConceptMasteryItem
                {
                    Id = meta.Id,
                    Name = meta.Name,
                    Category = meta.Category,
                    Level = meta.Level,
                    IsJava21 = meta.IsJava21,
                    Summary = meta.Summary,
                    ExposureCount = exp,
                    QuizTotal = qTot,
                    QuizCorrect = qOk,
                    QuizAccuracyPct = qTot > 0 ? (double?)Math.Round(((double)qOk / qTot) * 100.0, 1) : null,
                    MasteryScore = score,
                    Sm2Repetitions = st != null ? st.GetInt("sm2_repetitions") : 0,
                    Sm2IntervalDays = st != null ? st.GetDouble("sm2_interval_days", 1.0) : 1.0,
                    LastPracticedAt = st != null ? st.GetNullableString("last_practiced_at") : null,
                    NextReviewAt = nextRevStr,
                    IsDue = isDue,
                    Status = status,
                    StatusLabel = statusLabel,
                    RecommendedSampleId = "concept:" + meta.Id,
                    PracticeTitle = pracTitle,
                    QuestionCount = qCnt
                };
                conceptsList.Add(item);

                if (isDue) dueReviews.Add(item);
                if (exp > 0 || qTot > 0)
                {
                    if (score < 75.0) practicedWeak.Add(item);
                }
                else
                {
                    unseenConcepts.Add(item);
                }
            }

            practicedWeak = practicedWeak.OrderBy(x => x.MasteryScore).ThenBy(x => x.Level).ToList();
            unseenConcepts = unseenConcepts.OrderBy(x => x.Level).ThenBy(x => x.IsJava21 ? 1 : 0).ToList();
            dueReviews = dueReviews.OrderBy(x => x.MasteryScore).ToList();

            double overallMastery = Math.Round(conceptsList.Sum(c => c.MasteryScore) / Math.Max(1, conceptsList.Count), 1);
            var j21Concepts = conceptsList.Where(c => c.IsJava21).ToList();
            double java21Mastery = Math.Round(j21Concepts.Sum(c => c.MasteryScore) / Math.Max(1, j21Concepts.Count), 1);

            int level = 1 + (totalXp / 120);
            int xpInLevel = totalXp % 120;
            double levelProgressPct = Math.Round((xpInLevel / 120.0) * 100.0, 1);

            var recommendations = new List<LearningRecommendation>();
            var usedCids = new HashSet<string>();

            if (dueReviews.Count > 0)
            {
                var topDue = dueReviews[0];
                usedCids.Add(topDue.Id);
                recommendations.Add(new LearningRecommendation
                {
                    Badge = "SM-2 記憶曲線到期",
                    Tone = "urgent",
                    Title = "複習強化：" + topDue.Name,
                    Reason = string.Format(CultureInfo.InvariantCulture, "目前熟練度 {0}%，已到達間隔重複最佳複習點，重新練習並答題可鞏固長期記憶。", topDue.MasteryScore),
                    ConceptId = topDue.Id,
                    SampleId = topDue.RecommendedSampleId
                });
            }

            foreach (var weak in practicedWeak)
            {
                if (!usedCids.Contains(weak.Id))
                {
                    usedCids.Add(weak.Id);
                    recommendations.Add(new LearningRecommendation
                    {
                        Badge = "弱點觀念補強",
                        Tone = "warn",
                        Title = "突破瓶頸：" + weak.Name,
                        Reason = string.Format(CultureInfo.InvariantCulture, "你已接觸過此觀念但熟練度僅 {0}%，建議透過 Stack/Heap 記憶體動畫與隨堂測驗加深理解。", weak.MasteryScore),
                        ConceptId = weak.Id,
                        SampleId = weak.RecommendedSampleId
                    });
                    break;
                }
            }

            foreach (var nxt in unseenConcepts)
            {
                if (!usedCids.Contains(nxt.Id))
                {
                    usedCids.Add(nxt.Id);
                    recommendations.Add(new LearningRecommendation
                    {
                        Badge = "下一步推薦學習",
                        Tone = "primary",
                        Title = "解鎖新技能：" + nxt.Name,
                        Reason = nxt.Summary,
                        ConceptId = nxt.Id,
                        SampleId = nxt.RecommendedSampleId
                    });
                    break;
                }
            }

            if (recommendations.Count < 3)
            {
                foreach (var j21 in j21Concepts.OrderBy(x => x.MasteryScore))
                {
                    if (!usedCids.Contains(j21.Id))
                    {
                        usedCids.Add(j21.Id);
                        recommendations.Add(new LearningRecommendation
                        {
                            Badge = "Java 21 現代特訓",
                            Tone = "java21",
                            Title = "體驗現代寫法：" + j21.Name,
                            Reason = j21.Summary,
                            ConceptId = j21.Id,
                            SampleId = j21.RecommendedSampleId
                        });
                        break;
                    }
                }
            }

            return new DashboardData
            {
                Summary = new DashboardSummary
                {
                    TotalXp = totalXp,
                    Level = level,
                    LevelTitle = LevelTitle(level),
                    XpInLevel = xpInLevel,
                    XpNextLevel = 120,
                    LevelProgressPct = levelProgressPct,
                    StreakDays = streakDays,
                    TotalAnalyses = totalAnalyses,
                    TotalSnippets = totalSnippets,
                    FavoriteSnippets = favoriteSnippets,
                    TotalQuizzes = totalQuizzes,
                    QuizAccuracyPct = accuracyPct,
                    OverallMasteryPct = overallMastery,
                    Java21MasteryPct = java21Mastery,
                    MasteredCount = conceptsList.Count(c => c.Status == "mastered"),
                    DueReviewCount = dueReviews.Count
                },
                Concepts = conceptsList,
                DueReviews = dueReviews.Take(5).ToList(),
                WeakConcepts = practicedWeak.Take(5).ToList(),
                Recommendations = recommendations.Take(3).ToList(),
                RecentActivity = recentDays
            };
        }

        private SnippetItem RowToSnippet(SqliteRow r)
        {
            List<string> cids;
            try
            {
                cids = _json.Deserialize<List<string>>(r.GetString("concepts_json", "[]")) ?? new List<string>();
            }
            catch
            {
                cids = new List<string>();
            }

            var cnames = new List<string>();
            foreach (string c in cids)
            {
                ConceptMeta meta;
                if (Java21Samples.ConceptMap.TryGetValue(c, out meta))
                {
                    cnames.Add(meta.Name);
                }
            }

            string autoCat = r.GetString("auto_category", "");
            if (string.IsNullOrWhiteSpace(autoCat)) autoCat = "基礎語法與流程控制";

            return new SnippetItem
            {
                Id = r.GetInt("id"),
                CodeHash = r.GetString("code_hash"),
                Title = r.GetString("title"),
                Code = r.GetString("code"),
                DifficultyLevel = r.GetInt("difficulty_level", 1),
                DifficultyLabel = r.GetString("difficulty_label"),
                AutoCategory = autoCat,
                IsCustomExample = r.GetInt("is_custom_example", 0) != 0,
                ConceptIds = cids,
                ConceptNames = cnames,
                AnalysisSummary = r.GetString("analysis_summary"),
                PersonalNote = r.GetString("personal_note"),
                IsFavorite = r.GetInt("is_favorite") != 0,
                ViewCount = r.GetInt("view_count", 1),
                CreatedAt = r.GetString("created_at"),
                UpdatedAt = r.GetString("updated_at")
            };
        }

        public List<SnippetItem> ListCustomExamples(int limit = 80)
        {
            lock (_syncLock)
            {
                using (var conn = Connect())
                {
                    return conn.Query(
                        @"SELECT * FROM snippets
                          WHERE is_custom_example = 1
                          ORDER BY auto_category ASC, is_favorite DESC, updated_at DESC
                          LIMIT ?;",
                        limit).Select(RowToSnippet).ToList();
                }
            }
        }

        public List<SnippetItem> ListSnippets(string q = "", bool favOnly = false, int limit = 80, string categoryFilter = "")
        {
            var sb = new StringBuilder("SELECT * FROM snippets WHERE 1=1");
            var args = new List<object>();
            if (favOnly)
            {
                sb.Append(" AND is_favorite = 1");
            }
            if (!string.IsNullOrWhiteSpace(categoryFilter))
            {
                sb.Append(" AND auto_category = ?");
                args.Add(categoryFilter.Trim());
            }
            if (!string.IsNullOrWhiteSpace(q))
            {
                string like = "%" + q.Trim() + "%";
                sb.Append(" AND (title LIKE ? OR code LIKE ? OR personal_note LIKE ? OR analysis_summary LIKE ? OR auto_category LIKE ?)");
                args.Add(like);
                args.Add(like);
                args.Add(like);
                args.Add(like);
                args.Add(like);
            }
            sb.Append(" ORDER BY is_favorite DESC, updated_at DESC LIMIT ?;");
            args.Add(limit);

            lock (_syncLock)
            {
                using (var conn = Connect())
                {
                    return conn.Query(sb.ToString(), args.ToArray()).Select(RowToSnippet).ToList();
                }
            }
        }

        public SnippetItem GetSnippet(int snippetId)
        {
            lock (_syncLock)
            {
                using (var conn = Connect())
                {
                    var row = conn.QueryFirstOrDefault("SELECT * FROM snippets WHERE id = ?;", snippetId);
                    return row != null ? RowToSnippet(row) : null;
                }
            }
        }

        public SnippetItem ToggleFavorite(int snippetId)
        {
            lock (_syncLock)
            {
                using (var conn = Connect())
                {
                    var row = conn.QueryFirstOrDefault("SELECT is_favorite FROM snippets WHERE id = ?;", snippetId);
                    if (row == null) return null;
                    int newVal = row.GetInt("is_favorite") != 0 ? 0 : 1;
                    conn.ExecuteNonQuery("UPDATE snippets SET is_favorite = ?, updated_at = ? WHERE id = ?;", newVal, ToIso(UtcNowSeconds()), snippetId);
                    var updated = conn.QueryFirstOrDefault("SELECT * FROM snippets WHERE id = ?;", snippetId);
                    return updated != null ? RowToSnippet(updated) : null;
                }
            }
        }

        public SnippetItem UpdateNote(int snippetId, string note)
        {
            lock (_syncLock)
            {
                using (var conn = Connect())
                {
                    int changed = conn.ExecuteNonQuery("UPDATE snippets SET personal_note = ?, updated_at = ? WHERE id = ?;", note ?? "", ToIso(UtcNowSeconds()), snippetId);
                    if (changed == 0) return null;
                    var updated = conn.QueryFirstOrDefault("SELECT * FROM snippets WHERE id = ?;", snippetId);
                    return updated != null ? RowToSnippet(updated) : null;
                }
            }
        }

        public bool DeleteSnippet(int snippetId)
        {
            lock (_syncLock)
            {
                using (var conn = Connect())
                {
                    int changed = conn.ExecuteNonQuery("DELETE FROM snippets WHERE id = ?;", snippetId);
                    return changed > 0;
                }
            }
        }

        public string ExportLearningReportMd()
        {
            var dash = GetDashboard();
            var s = dash.Summary;
            var snippets = ListSnippets("", false, 30);

            var lines = new List<string>
            {
                "# Java SE 21 智慧視覺學習成長報告",
                "",
                "- 產生時間：" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture),
                string.Format(CultureInfo.InvariantCulture, "- 學習者等級：**Lv.{0} {1}**（累計 {2} XP）", s.Level, s.LevelTitle, s.TotalXp),
                string.Format(CultureInfo.InvariantCulture, "- 連續學習天數：**{0} 天**", s.StreakDays),
                string.Format(CultureInfo.InvariantCulture, "- 總體觀念熟練度：**{0}%**｜Java 21 新特性熟練度：**{1}%**", s.OverallMasteryPct, s.Java21MasteryPct),
                string.Format(CultureInfo.InvariantCulture, "- 程式碼解析次數：{0} 次｜隨堂測驗答對率：{1}%（共 {2} 題）", s.TotalAnalyses, s.QuizAccuracyPct, s.TotalQuizzes),
                "",
                "## 1. 智慧複習與下一步建議",
                ""
            };

            foreach (var rec in dash.Recommendations)
            {
                lines.Add(string.Format("- **[{0}] {1}**：{2}", rec.Badge, rec.Title, rec.Reason));
            }

            lines.Add("");
            lines.Add("## 2. Java SE 21 18 大核心觀念熟練度矩陣");
            lines.Add("");
            lines.Add("| 類別 | 核心觀念 | 狀態 | 熟練度 | 接觸次數 | 測驗答對/總數 | 下次 SM-2 複習 |");
            lines.Add("|---|---|---|---:|---:|---:|---|");

            foreach (var c in dash.Concepts)
            {
                string nextRev = !string.IsNullOrEmpty(c.NextReviewAt) && c.NextReviewAt.Length >= 10
                    ? c.NextReviewAt.Substring(0, 10)
                    : "—";
                lines.Add(string.Format(CultureInfo.InvariantCulture,
                    "| {0} | {1} | {2} | {3}% | {4} | {5}/{6} | {7} |",
                    c.Category, c.Name, c.StatusLabel, c.MasteryScore,
                    c.ExposureCount, c.QuizCorrect, c.QuizTotal, nextRev));
            }

            lines.Add("");
            lines.Add("## 3. 個人收藏與學習筆記程式碼庫");
            lines.Add("");

            if (snippets.Count == 0)
            {
                lines.Add("_目前尚未儲存程式碼片段，貼上第一段 Java 21 程式碼開始累積知識庫！_");
            }
            else
            {
                foreach (var item in snippets)
                {
                    string star = item.IsFavorite ? "★ " : "";
                    string tags = item.ConceptNames.Count > 0 ? string.Join("、", item.ConceptNames.ToArray()) : "綜合語法";
                    lines.Add(string.Format("### {0}{1}（{2}）", star, item.Title, item.DifficultyLabel));
                    lines.Add("- 涉及觀念：" + tags);
                    if (!string.IsNullOrWhiteSpace(item.PersonalNote))
                    {
                        lines.Add("- 個人筆記：" + item.PersonalNote);
                    }
                    lines.Add("");
                    lines.Add("```java");
                    lines.Add(item.Code);
                    lines.Add("```");
                    lines.Add("");
                }
            }

            return string.Join("\n", lines.ToArray());
        }
    }
}
