"""Comprehensive End-to-End Test Suite for Java21 Visual Tutor."""
from __future__ import annotations

import json
import re
import socket
import subprocess
import sys
import tempfile
import threading
import time
import urllib.error
import urllib.request
from pathlib import Path

PROJECT_ROOT = Path(__file__).resolve().parents[1]
if str(PROJECT_ROOT) not in sys.path:
    sys.path.insert(0, str(PROJECT_ROOT))

from app.java21_analyzer import analyze_java21_code
from app.java21_samples import CURATED_SAMPLES, JAVA21_CONCEPTS
from app.learning_db import LearningDatabase
from app.main import _decode_process_bytes, create_server


def test_all_curated_samples_analysis() -> None:
    assert len(JAVA21_CONCEPTS) == 18, f"Expected 18 concepts, got {len(JAVA21_CONCEPTS)}"
    assert len(CURATED_SAMPLES) >= 6, "Expected at least 6 curated Java SE 21 samples"

    for sample in CURATED_SAMPLES:
        res = analyze_java21_code(sample["code"], title_hint=sample["title"])
        assert res["title"] == sample["title"]
        assert res["line_count"] > 3
        assert len(res["concepts"]) >= 1, f"No concepts detected for {sample['id']}"
        assert len(res["code_sections"]) >= 2, f"Expected >=2 logical code sections for {sample['id']}, got {len(res['code_sections'])}"
        assert len(res["line_explanations"]) >= 3, f"Too few line explanations for {sample['id']}"
        for le in res["line_explanations"]:
            assert "執行程式敘述" not in le["beginner_explain"], f"Lazy generic fallback found on {sample['id']} line {le['line_no']}: {le['beginner_explain']}"
            assert len(le["beginner_explain"]) >= 25, f"Explanation too short on {sample['id']} line {le['line_no']}: {le['beginner_explain']}"
            assert len(le.get("syntax_breakdown", [])) >= 1, f"Missing syntax_breakdown on {sample['id']} line {le['line_no']}"
            assert len(le.get("under_the_hood", "")) >= 15, f"Missing under_the_hood on {sample['id']} line {le['line_no']}"
        assert len(res["flowchart"]["nodes"]) >= 3, f"Too few flowchart nodes for {sample['id']}"
        assert len(res["flowchart"]["edges"]) >= 2, f"Too few flowchart edges for {sample['id']}"
        assert len(res["execution_trace"]) >= 1, f"Empty memory trace for {sample['id']}"
        assert len(res["quiz"]) >= 2, f"Too few quiz items for {sample['id']}"

    # Verify flagship Java 21 features on sample_java21_record_switch
    j21_sample = next(s for s in CURATED_SAMPLES if s["id"] == "sample_java21_record_switch")
    j21_res = analyze_java21_code(j21_sample["code"])
    cids = {c["id"] for c in j21_res["concepts"]}
    assert {"java21_record", "java21_sealed", "java21_pattern_switch"}.issubset(cids), f"Missing Java 21 concepts: {cids}"
    assert len(j21_res["java21_highlights"]) >= 3
    assert len(j21_res["class_diagram"]["entities"]) >= 3
    assert len(j21_res["class_diagram"]["relations"]) >= 2

    # Verify OOP Stack/Heap reference simulation on BankAccount
    oop_sample = next(s for s in CURATED_SAMPLES if s["id"] == "sample_oop_heap")
    oop_res = analyze_java21_code(oop_sample["code"])
    last_step = oop_res["execution_trace"][-1]
    assert len(last_step["heap_objects"]) >= 1, "Expected Heap object allocation for new BankAccount"
    assert any("1500" in line for line in last_step["console_output"]), f"Unexpected console output: {last_step['console_output']}"

    print("[PASS] test_all_curated_samples_analysis")


def test_swing_deep_line_and_section_explanations() -> None:
    """Verify user-reported Swing code (`private JPanel contentPane;` etc.) gets rich deep line & segment analysis."""
    swing_sample = next(s for s in CURATED_SAMPLES if s["id"] == "sample_swing_jframe")
    res = analyze_java21_code(swing_sample["code"])

    # Verify logical sections cover imports, class+fields, main(), and constructor
    assert len(res["code_sections"]) >= 4, f"Expected >=4 Swing code sections, got {[s['title'] for s in res['code_sections']]}"
    for sec in res["code_sections"]:
        assert len(sec["purpose"]) >= 20
        assert len(sec["deep_analysis"]) >= 45
        assert len(sec["design_why"]) >= 20

    # Specifically verify `private JPanel contentPane;`
    cp_line = next((x for x in res["line_explanations"] if "private JPanel contentPane;" in x["code"]), None)
    assert cp_line is not None, "Missing line explanation for `private JPanel contentPane;`"
    assert cp_line["category"] == "field", f"Expected category='field', got {cp_line['category']}"
    assert "執行程式敘述" not in cp_line["beginner_explain"]
    assert "JPanel" in cp_line["beginner_explain"] and "contentPane" in cp_line["beginner_explain"]
    assert "Heap" in cp_line["under_the_hood"] and "null" in cp_line["under_the_hood"]
    tokens = [b["token"] for b in cp_line["syntax_breakdown"]]
    assert "private" in tokens and "JPanel" in tokens and "contentPane" in tokens, f"Unexpected tokens: {tokens}"

    # Verify constructor and Swing layout/border calls are deeply explained
    ctor_line = next((x for x in res["line_explanations"] if "public HelloWindow()" in x["code"]), None)
    assert ctor_line is not None and ctor_line["category"] == "constructor"
    bounds_line = next((x for x in res["line_explanations"] if "setBounds(100, 100, 450, 300)" in x["code"]), None)
    assert bounds_line is not None and "450" in bounds_line["beginner_explain"] and "300" in bounds_line["beginner_explain"]
    edt_line = next((x for x in res["line_explanations"] if "EventQueue.invokeLater" in x["code"]), None)
    assert edt_line is not None and "EDT" in edt_line["beginner_explain"]

    print("[PASS] test_swing_deep_line_and_section_explanations")


def test_full_uml_25_four_diagrams() -> None:
    """Verify UML 2.5 Class, Use Case, Sequence, and Activity diagrams across all samples."""
    for sample in CURATED_SAMPLES:
        res = analyze_java21_code(sample["code"])
        uml = res.get("uml")
        assert uml is not None, f"Missing uml payload for {sample['id']}"

        # 1. Class Diagram
        cd = uml["class_diagram"]
        assert len(cd["classes"]) >= 1, f"Empty UML class diagram for {sample['id']}"
        assert len(cd["insights"]) >= 1

        # 2. Use Case Diagram
        uc = uml["use_case_diagram"]
        assert len(uc["actors"]) >= 1, f"Missing UML actors for {sample['id']}"
        assert len(uc["use_cases"]) >= 2, f"Too few UML use cases for {sample['id']}"
        assert len(uc["specifications"]) == len(uc["use_cases"])

        # 3. Sequence Diagram
        sq = uml["sequence_diagram"]
        assert len(sq["lifelines"]) >= 2, f"Too few UML lifelines for {sample['id']}"
        assert len(sq["messages"]) >= 2, f"Too few UML sequence messages for {sample['id']}"

        # 4. Activity Diagram
        ac = uml["activity_diagram"]
        assert len(ac["swimlanes"]) == 3, f"Expected 3 swimlanes for {sample['id']}"
        assert len(ac["nodes"]) >= 3, f"Too few UML activity nodes for {sample['id']}"
        assert ac["nodes"][0]["kind"] == "initial"
        assert ac["nodes"][-1]["kind"] == "final"

    # Deep assertions on Swing HelloWindow UML (Composition, Generalization, EDT async, Include/Extend, Swimlanes)
    swing_res = analyze_java21_code(next(s for s in CURATED_SAMPLES if s["id"] == "sample_swing_jframe")["code"])
    s_cd = swing_res["uml"]["class_diagram"]
    rel_kinds = {(r["from"], r["to"], r["kind"]) for r in s_cd["relations"]}
    assert ("HelloWindow", "JFrame", "generalization") in rel_kinds, f"Missing JFrame generalization: {rel_kinds}"
    assert ("HelloWindow", "JPanel", "composition") in rel_kinds, f"Missing JPanel composition: {rel_kinds}"

    s_uc = swing_res["uml"]["use_case_diagram"]
    uc_link_kinds = {l["kind"] for l in s_uc["links"]}
    assert "include" in uc_link_kinds and "extend" in uc_link_kinds, f"Expected include+extend in Swing Use Case: {uc_link_kinds}"

    s_sq = swing_res["uml"]["sequence_diagram"]
    assert any(m["kind"] == "async" for m in s_sq["messages"]), "Expected async EDT invokeLater message in Swing Sequence Diagram"
    assert any(m["kind"] == "create" for m in s_sq["messages"]), "Expected <<create>> message in Swing Sequence Diagram"

    # Deep assertions on Virtual Threads Activity Diagram Fork/Join + Loop Fragment
    vt_res = analyze_java21_code(next(s for s in CURATED_SAMPLES if s["id"] == "sample_java21_virtual_threads")["code"])
    vt_act_kinds = {n["kind"] for n in vt_res["uml"]["activity_diagram"]["nodes"]}
    assert "fork" in vt_act_kinds and "join" in vt_act_kinds, f"Expected Fork & Join in Virtual Threads Activity Diagram: {vt_act_kinds}"
    assert any(f["kind"] == "loop" for f in vt_res["uml"]["sequence_diagram"]["fragments"]), "Expected loop combined fragment"

    print("[PASS] test_full_uml_25_four_diagrams")


def test_meeting_quote_absolute_uml_verification() -> None:
    """Absolute verification of `com.MeetingQuote` across ALL 4 UML diagrams:
    all 13 fields (6 input + 7 derived `/`), 2 overloaded constructors, 25 methods (incl. private helper).
    """
    mq_sample = next(s for s in CURATED_SAMPLES if s["id"] == "sample_domain_meeting_quote")
    res = analyze_java21_code(mq_sample["code"])

    # 1. Verify Class Diagram (100% member completeness & Derived `/` detection)
    cd = res["uml"]["class_diagram"]
    assert cd["package"] == "com", f"Expected package 'com', got {cd['package']}"
    mq_cls = next((c for c in cd["classes"] if c["name"] == "MeetingQuote"), None)
    assert mq_cls is not None, "MeetingQuote class missing from UML Class Diagram"

    attrs = mq_cls["attribute_items"]
    expected_fields = [
        "company", "room", "people", "hours", "period", "equipment",
        "rate", "capacity", "roomName", "rent", "discount", "surcharge", "equipmentFee",
    ]
    actual_field_names = [a["name"] for a in attrs]
    assert actual_field_names == expected_fields, f"Field mismatch: {actual_field_names}"
    assert all(a["vis"] == "-" for a in attrs), "All 13 MeetingQuote fields must have private '-' visibility"

    expected_derived = {"rate", "capacity", "roomName", "rent", "discount", "surcharge", "equipmentFee"}
    actual_derived = {a["name"] for a in attrs if a["derived"]}
    assert actual_derived == expected_derived, f"Derived `/` attribute mismatch: {actual_derived}"
    for a in attrs:
        if a["name"] in expected_derived:
            assert a["display"].startswith("- /"), f"Derived attribute missing '/' notation: {a['display']}"

    ops = mq_cls["operation_items"]
    ctors = [o for o in ops if o["kind"] == "constructor"]
    methods = [o for o in ops if o["kind"] != "constructor"]
    assert len(ctors) == 2, f"Expected 2 overloaded constructors, got {len(ctors)}: {[c['display'] for c in ctors]}"
    expected_methods = [
        "getCompany", "setCompany", "getRoom", "setRoom", "getPeople", "setPeople",
        "getHours", "setHours", "getPeriod", "setPeriod", "getEquipment", "setEquipment",
        "getRate", "getCapacity", "getRoomName", "getRent", "getDiscount",
        "getSurcharge", "getEquipmentFee", "getTotal",
        "calculate", "roomFee", "calculateAdjustment", "total", "show",
    ]
    actual_method_names = [m["name"] for m in methods]
    assert actual_method_names == expected_methods, f"Method mismatch ({len(actual_method_names)} vs {len(expected_methods)}): {actual_method_names}"
    calc_adj = next(m for m in methods if m["name"] == "calculateAdjustment")
    assert calc_adj["vis"] == "-", f"calculateAdjustment must be private '-', got {calc_adj['vis']}"

    # 2. Verify Use Case Diagram (Actors + Domain Use Cases + authentic <<include>> links)
    uc = res["uml"]["use_case_diagram"]
    assert "com.MeetingQuote" in uc["system_name"]
    assert len(uc["use_cases"]) >= 6, f"Expected >=6 use cases for MeetingQuote, got {len(uc['use_cases'])}"
    inc_links = [l for l in uc["links"] if l["kind"] == "include"]
    assert len(inc_links) >= 4, f"Expected >=4 <<include>> links for MeetingQuote, got {inc_links}"

    # 3. Verify Sequence Diagram (Client -> quote -> calc engine, create + delegation + loop + alt + opt + reply)
    sq = res["uml"]["sequence_diagram"]
    assert len(sq["lifelines"]) == 3
    assert len(sq["messages"]) >= 10, f"Expected >=10 sequence messages, got {len(sq['messages'])}"
    msg_kinds = {m["kind"] for m in sq["messages"]}
    assert {"create", "sync", "self", "reply"}.issubset(msg_kinds), f"Missing sequence msg kinds: {msg_kinds}"
    frag_kinds = {f["kind"] for f in sq["fragments"]}
    assert {"loop", "alt", "opt"}.issubset(frag_kinds), f"Expected loop+alt+opt fragments in MeetingQuote sequence diagram, got {frag_kinds}"

    # 4. Verify Activity Diagram (3 domain swimlanes + switch + loop + decision + total + show)
    ac = res["uml"]["activity_diagram"]
    assert len(ac["swimlanes"]) == 3
    act_labels = " ".join(n["label"] for n in ac["nodes"])
    assert "calculate" in act_labels and "roomFee" in act_labels and "calculateAdjustment" in act_labels and "show" in act_labels, f"Missing key domain activities: {act_labels}"
    assert any(e["kind"] == "loop" for e in ac["edges"]), "Expected loop edge in MeetingQuote activity diagram"

    print(
        f"[PASS] test_meeting_quote_absolute_uml_verification "
        f"(13 fields [7 derived '/'], 2 ctors, 25 methods, {len(uc['use_cases'])} UCs, "
        f"{len(sq['messages'])} seq msgs / {len(sq['fragments'])} fragments, {len(ac['nodes'])} act nodes)"
    )


def test_pitfall_detection() -> None:
    buggy_code = """
public class PitfallTest {
    public static void main(String[] args) {
        String a = "hello";
        if (a == "hello") {
            System.out.println("equal");
        }
        var items = List.of("A", "B");
        items.add("C");
    }
}
"""
    res = analyze_java21_code(buggy_code)
    titles = " ".join(p["title"] for p in res["pitfalls"])
    assert "==" in titles or "equals" in titles, f"Expected String == pitfall, got: {res['pitfalls']}"
    assert "List.of" in titles, f"Expected List.of mutation pitfall, got: {res['pitfalls']}"
    print("[PASS] test_pitfall_detection")


def test_learning_database_and_sm2() -> None:
    with tempfile.TemporaryDirectory(prefix="j21_db_test_") as td:
        db = LearningDatabase(Path(td) / "test.db")
        dash0 = db.get_dashboard()
        assert dash0["summary"]["total_xp"] == 0
        assert len(dash0["concepts"]) == 18
        assert len(dash0["recommendations"]) >= 1

        sample = CURATED_SAMPLES[2]
        analysis = analyze_java21_code(sample["code"], title_hint=sample["title"])
        rec1 = db.record_analysis(sample["code"], analysis, custom_title=sample["title"])
        assert rec1["is_new_snippet"] is True
        assert rec1["xp_gained"] == 15
        sid = rec1["snippet_id"]

        # Duplicate analysis increments view_count
        rec2 = db.record_analysis(sample["code"], analysis)
        assert rec2["is_new_snippet"] is False
        assert rec2["snippet_id"] == sid
        sn = db.get_snippet(sid)
        assert sn is not None and sn["view_count"] == 2

        # Favorite & Personal Note CRUD
        fav = db.toggle_favorite(sid)
        assert fav is not None and fav["is_favorite"] is True
        note = db.update_note(sid, "sealed + record + switch 超好用！")
        assert note is not None and "sealed" in note["personal_note"]
        fav_list = db.list_snippets(q="超好用", fav_only=True)
        assert len(fav_list) == 1

        # SM-2 progression: 2 correct answers -> interval 1.0 -> 6.0, then wrong -> 0.25
        q1 = db.record_quiz_answer(
            snippet_id=sid,
            concept_id="java21_record",
            question="Q1",
            selected_index=0,
            correct_index=0,
        )
        assert q1["is_correct"] is True and q1["sm2_interval_days"] == 1.0
        q2 = db.record_quiz_answer(
            snippet_id=sid,
            concept_id="java21_record",
            question="Q2",
            selected_index=0,
            correct_index=0,
        )
        assert q2["sm2_interval_days"] == 6.0
        assert q2["mastery_score"] > q1["mastery_score"]

        q3 = db.record_quiz_answer(
            snippet_id=sid,
            concept_id="java21_sealed",
            question="Q3",
            selected_index=1,
            correct_index=0,
        )
        assert q3["is_correct"] is False and q3["sm2_interval_days"] == 0.25

        dash1 = db.get_dashboard()
        assert dash1["summary"]["total_xp"] > 60
        assert dash1["summary"]["total_quizzes"] == 3
        assert dash1["summary"]["favorite_snippets"] == 1

        md = db.export_learning_report_md()
        assert "# Java SE 21 智慧視覺學習成長報告" in md
        assert "sealed + record + switch 超好用！" in md

        assert db.delete_snippet(sid) is True
        assert db.get_snippet(sid) is None

    print("[PASS] test_learning_database_and_sm2")


def test_18_concept_unique_exercises_and_sqlite_quiz_bank() -> None:
    """Verify all 18 concepts have 100% unique DB practice code + strictly topic-locked non-repeating SQLite quizzes."""
    with tempfile.TemporaryDirectory(prefix="j21_qbank_test_") as td:
        db = LearningDatabase(Path(td) / "qbank.db")
        seen_codes: set[str] = set()
        seen_titles: set[str] = set()
        seen_q_texts: set[str] = set()
        answer_indices: set[int] = set()

        for meta in JAVA21_CONCEPTS:
            cid = meta["id"]
            pack = db.get_concept_practice_pack(cid)
            assert pack is not None, f"Missing concept practice pack for {cid}"
            ex = pack["exercise"]
            qs = pack["questions"]

            # 1. Verify 1-to-1 uniqueness across all 18 concept cards (ZERO duplicates!)
            norm_code = ex["code"].strip()
            assert norm_code not in seen_codes, f"Duplicate exercise code detected for {cid}!"
            assert ex["title"] not in seen_titles, f"Duplicate exercise title detected for {cid}!"
            seen_codes.add(norm_code)
            seen_titles.add(ex["title"])

            # 2. Verify exercise code actually detects the target concept when analyzed!
            analysis = analyze_java21_code(ex["code"], title_hint=ex["title"])
            detected_ids = {c["id"] for c in analysis["concepts"]}
            assert cid in detected_ids, f"Exercise for {cid} did not detect {cid}! Detected: {detected_ids}"

            # 3. Verify 3 strictly topic-matched SQLite questions per concept (ZERO unrelated/duplicate questions!)
            assert len(qs) == 3, f"Expected 3 SQLite questions for {cid}, got {len(qs)}"
            for q in qs:
                assert q["concept_id"] == cid, f"Topic mismatch! Concept {cid} got question for {q['concept_id']}"
                assert q["source"] == "sqlite_question_bank"
                assert q["question"] not in seen_q_texts, f"Duplicate question text found: {q['question']}"
                assert len(q["options"]) == 4
                assert 0 <= q["answer_index"] < 4
                seen_q_texts.add(q["question"])
                answer_indices.add(q["answer_index"])

        assert len(seen_codes) == 18
        assert len(seen_q_texts) == 54
        assert len(answer_indices) >= 3, f"Quiz answer indices lack variety: {answer_indices}"

        # 4. Verify adaptive priority: answering Q1 right moves unanswered Q2/Q3 ahead of Q1!
        pack_before = db.get_concept_practice_pack("optional_null")
        assert pack_before is not None
        first_q = pack_before["questions"][0]
        db.record_quiz_answer(
            snippet_id=None,
            concept_id="optional_null",
            question=first_q["question"],
            selected_index=first_q["answer_index"],
            correct_index=first_q["answer_index"],
            question_id=first_q["question_id"],
        )
        pack_after = db.get_concept_practice_pack("optional_null")
        assert pack_after is not None
        assert pack_after["questions"][0]["question_id"] != first_q["question_id"], "Answered question should rotate after unanswered questions!"

    print("[PASS] test_18_concept_unique_exercises_and_sqlite_quiz_bank (18 unique exercises + 54 topic-locked SQLite questions verified)")


def test_ui_ux_layout_no_overlap_audit() -> None:
    """Comprehensive static UI/UX audit: verify Dashboard block scroll prevents flexbox shrink/overlap and UML zoom avoids transform overflow."""
    css = (PROJECT_ROOT / "app" / "ui" / "styles.css").read_text(encoding="utf-8")

    # 1. Dashboard wrapper MUST be block-flow scroll container (NOT flex-column shrinking children)
    m_dw = re.search(r"\.dashboard-wrap\s*\{([^}]+)\}", css)
    assert m_dw is not None
    dw_rules = m_dw.group(1)
    assert "display: block" in dw_rules, f".dashboard-wrap must use display: block to prevent flexbox overlap! Got: {dw_rules}"
    assert "overflow-y: auto" in dw_rules

    # 2. Dashboard sections MUST NOT use overflow: visible or shrink inside container
    m_ds = re.search(r"\.dash-section\s*\{([^}]+)\}", css)
    assert m_ds is not None
    ds_rules = m_ds.group(1)
    assert "overflow: hidden" in ds_rules and "overflow: visible" not in ds_rules, f".dash-section overflow bug: {ds_rules}"
    assert "flex: none" in ds_rules and "min-height: auto" in ds_rules

    # 3. View panes must have min-height: 0 so inner scrollers always compute exact height
    m_vp = re.search(r"\.view-pane\.active\s*\{([^}]+)\}", css)
    assert m_vp is not None and "min-height: 0" in m_vp.group(1)

    # 4. Topbar must wrap gracefully and UML zoom must resize width/height instead of transform overflow
    m_tb = re.search(r"\.topbar\s*\{([^}]+)\}", css)
    assert m_tb is not None and "flex-wrap: wrap" in m_tb.group(1)
    js = (PROJECT_ROOT / "app" / "ui" / "app.js").read_text(encoding="utf-8")
    assert "svg.style.transform = `scale(" not in js, "UML zoom should scale explicit width/height, not CSS transform"

    print("[PASS] test_ui_ux_layout_no_overlap_audit")


def test_jdk_utf8_and_cp950_decoding() -> None:
    """Verify JDK runner forces Java 21 stdout/stderr UTF-8 flags and cleanly decodes both UTF-8 & Windows CP950 bytes."""
    sample_zh = "小明 表現優異，順利及格！大型圓形，半徑=12.5"
    assert _decode_process_bytes(sample_zh.encode("utf-8")) == sample_zh
    assert _decode_process_bytes(sample_zh.encode("cp950")) == sample_zh
    assert _decode_process_bytes(b"") == ""

    main_src = (PROJECT_ROOT / "app" / "main.py").read_text(encoding="utf-8")
    for flag in (
        "-Dfile.encoding=UTF-8",
        "-Dstdout.encoding=UTF-8",
        "-Dstderr.encoding=UTF-8",
        "-Dsun.stdout.encoding=UTF-8",
        "-Dsun.stderr.encoding=UTF-8",
        "-J-Dstdout.encoding=UTF-8",
        "-J-Dstderr.encoding=UTF-8",
    ):
        assert flag in main_src, f"Missing required Java 18+/21 UTF-8 encoding flag in app/main.py: {flag}"

    print("[PASS] test_jdk_utf8_and_cp950_decoding")


def test_parent_pid_watchdog_and_launcher_full_shutdown() -> None:
    """Verify parent-PID watchdog auto-terminates backend when parent dies AND launcher closes isolated browser & backends."""
    # Find an ephemeral free port
    with socket.socket(socket.AF_INET, socket.SOCK_STREAM) as s:
        s.bind(("127.0.0.1", 0))
        port = s.getsockname()[1]

    with tempfile.TemporaryDirectory(prefix="j21_watchdog_") as td:
        dummy_parent = subprocess.Popen([sys.executable, "-c", "import time; time.sleep(30)"])
        backend = subprocess.Popen(
            [
                sys.executable, "-m", "app.main",
                "--host", "127.0.0.1",
                "--port", str(port),
                "--db-path", str(Path(td) / "wd.db"),
                "--parent-pid", str(dummy_parent.pid),
            ],
            cwd=str(PROJECT_ROOT),
            stdout=subprocess.DEVNULL,
            stderr=subprocess.DEVNULL,
        )
        try:
            # Wait for /api/health
            healthy = False
            deadline = time.time() + 8.0
            while time.time() < deadline:
                try:
                    with urllib.request.urlopen(f"http://127.0.0.1:{port}/api/health", timeout=1) as resp:
                        if resp.status == 200:
                            healthy = True
                            break
                except Exception:
                    time.sleep(0.15)
            assert healthy, "Backend with --parent-pid failed to start cleanly"

            # Kill dummy parent -> backend MUST exit cleanly by itself via parent-PID watchdog!
            dummy_parent.terminate()
            dummy_parent.wait(timeout=3)

            exit_code = backend.wait(timeout=5)
            assert exit_code == 0, f"Backend watchdog exited with unexpected code: {exit_code}"
        finally:
            if dummy_parent.poll() is None:
                dummy_parent.kill()
            if backend.poll() is None:
                backend.kill()

    launcher_src = (PROJECT_ROOT / "packaging" / "launcher" / "Java21VisualTutor.cs").read_text(encoding="utf-8")
    for token in ("CloseAllAppBrowserWindows", "KillStaleAppBackends", "--parent-pid", "WM_CLOSE", "WebAppProfile", "Environment.Exit(0)"):
        assert token in launcher_src, f"Missing full-shutdown safeguard `{token}` in Java21VisualTutor.cs"

    print("[PASS] test_parent_pid_watchdog_and_launcher_full_shutdown")


def test_ui_dom_id_parity() -> None:
    html = (PROJECT_ROOT / "app" / "ui" / "index.html").read_text(encoding="utf-8")
    js = (PROJECT_ROOT / "app" / "ui" / "app.js").read_text(encoding="utf-8")
    html_ids = set(re.findall(r'id="([^"]+)"', html))
    js_ids = set(re.findall(r'\$\("([^"]+)"\)', js))
    missing = js_ids - html_ids
    assert not missing, f"JS references missing HTML DOM IDs: {missing}"
    print(f"[PASS] test_ui_dom_id_parity ({len(js_ids)} JS refs verified against {len(html_ids)} HTML IDs)")


def test_live_http_server_e2e() -> None:
    with tempfile.TemporaryDirectory(prefix="j21_srv_test_") as td:
        srv = create_server(host="127.0.0.1", port=0, db_path=Path(td) / "srv.db")
        port = srv.server_address[1]
        base = f"http://127.0.0.1:{port}"
        th = threading.Thread(target=srv.serve_forever, kwargs={"poll_interval": 0.1}, daemon=True)
        th.start()

        def req(method: str, path: str, payload: dict | None = None) -> tuple[int, bytes, str]:
            data = json.dumps(payload).encode("utf-8") if payload is not None else None
            headers = {"Content-Type": "application/json"} if data is not None else {}
            r = urllib.request.Request(base + path, data=data, headers=headers, method=method)
            with urllib.request.urlopen(r, timeout=5) as resp:
                return resp.status, resp.read(), resp.headers.get("Content-Type", "")

        try:
            st, body, _ = req("GET", "/api/health")
            assert st == 200 and json.loads(body)["ok"] is True

            st, body, ctype = req("GET", "/")
            assert st == 200 and "Java21 Visual Tutor" in body.decode("utf-8") and "text/html" in ctype

            st, body, _ = req("GET", "/api/samples")
            samples = json.loads(body)["samples"]
            assert len(samples) >= 6

            # Test dedicated 1-to-1 SQLite concept practice endpoint
            st, body, _ = req("GET", "/api/concepts/optional_null/practice")
            prac = json.loads(body)
            assert st == 200 and prac["ok"] is True
            assert prac["concept"]["id"] == "optional_null"
            assert len(prac["questions"]) == 3
            assert all(q["concept_id"] == "optional_null" for q in prac["questions"])

            st, body, _ = req("POST", "/api/analyze", {
                "code": prac["exercise"]["code"],
                "title": prac["exercise"]["title"],
                "focus_concept_id": "optional_null",
            })
            parsed = json.loads(body)
            assert st == 200 and parsed["ok"] is True
            assert all(q["concept_id"] == "optional_null" for q in parsed["analysis"]["quiz"])
            sid = parsed["record"]["snippet_id"]

            st, body, _ = req("POST", "/api/quiz/submit", {
                "snippet_id": sid,
                "concept_id": "loops",
                "question": "Loop Q",
                "selected_index": 0,
                "correct_index": 0,
            })
            assert st == 200 and json.loads(body)["result"]["is_correct"] is True

            st, body, _ = req("POST", f"/api/snippets/{sid}/favorite")
            assert st == 200 and json.loads(body)["snippet"]["is_favorite"] is True

            st, body, _ = req("POST", f"/api/snippets/{sid}/note", {"note": "HTTP Note"})
            assert st == 200 and json.loads(body)["snippet"]["personal_note"] == "HTTP Note"

            st, body, ctype = req("GET", "/api/export/report.md")
            assert st == 200 and "text/markdown" in ctype and "HTTP Note" in body.decode("utf-8")

            st, body, _ = req("POST", "/api/shutdown")
            assert st == 200 and json.loads(body)["shutting_down"] is True
            th.join(timeout=3.0)
            assert not th.is_alive(), "Server thread did not shut down cleanly"
        finally:
            srv.server_close()

    print("[PASS] test_live_http_server_e2e")


def main() -> int:
    test_all_curated_samples_analysis()
    test_swing_deep_line_and_section_explanations()
    test_full_uml_25_four_diagrams()
    test_meeting_quote_absolute_uml_verification()
    test_pitfall_detection()
    test_learning_database_and_sm2()
    test_18_concept_unique_exercises_and_sqlite_quiz_bank()
    test_ui_ux_layout_no_overlap_audit()
    test_jdk_utf8_and_cp950_decoding()
    test_parent_pid_watchdog_and_launcher_full_shutdown()
    test_ui_dom_id_parity()
    test_live_http_server_e2e()
    print("ALL_JAVA21_TUTOR_E2E_TESTS_PASSED")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
