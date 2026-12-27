"""Local HTTP server and REST API for Java21 Visual Tutor desktop application."""
from __future__ import annotations

import argparse
import ctypes
import json
import mimetypes
import os
import re
import subprocess
import sys
import tempfile
import threading
import time
from http import HTTPStatus
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
from pathlib import Path
from typing import Any
from urllib.parse import parse_qs, urlparse

if __package__ in (None, ""):
    sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
    from app.config import APP_NAME, APP_VERSION, DEFAULT_HOST, DEFAULT_PORT, UI_DIR, detect_local_jdk
    from app.java21_analyzer import analyze_java21_code
    from app.java21_samples import CURATED_SAMPLES, JAVA21_CONCEPTS
    from app.learning_db import LearningDatabase
else:
    from .config import APP_NAME, APP_VERSION, DEFAULT_HOST, DEFAULT_PORT, UI_DIR, detect_local_jdk
    from .java21_analyzer import analyze_java21_code
    from .java21_samples import CURATED_SAMPLES, JAVA21_CONCEPTS
    from .learning_db import LearningDatabase


class _FastThreadingServer(ThreadingHTTPServer):
    """ThreadingHTTPServer that exits immediately without hanging keep-alive threads."""

    daemon_threads = True
    allow_reuse_address = True

    def __init__(self, server_address: tuple[str, int], handler_cls: type[BaseHTTPRequestHandler], db: LearningDatabase) -> None:
        super().__init__(server_address, handler_cls)
        self.db = db
        self.jdk_info = detect_local_jdk()


def _decode_process_bytes(raw: bytes | None) -> str:
    """Decode subprocess bytes cleanly on Traditional Chinese Windows (UTF-8 first, then CP950/MBCS fallback)."""
    if not raw:
        return ""
    try:
        return raw.decode("utf-8")
    except UnicodeDecodeError:
        for enc in ("cp950", "mbcs", "cp936"):
            try:
                return raw.decode(enc)
            except UnicodeDecodeError:
                continue
        return raw.decode("utf-8", errors="replace")


def _run_code_with_local_jdk(code: str, jdk_info: dict[str, Any]) -> dict[str, Any]:
    """Optionally compile & run Java SE 21 code with local javac/java if installed (100% UTF-8 safe on Windows)."""
    if not jdk_info.get("available"):
        return {
            "ok": False,
            "available": False,
            "message": "本機未偵測到完整的 JDK (javac + java)，但離線視覺化詳解、流程圖與 Stack/Heap 模擬仍可 100% 正常使用。",
        }

    pkg_match = re.search(r"^\s*package\s+([\w.]+)\s*;", code, re.MULTILINE)
    pkg_name = pkg_match.group(1) if pkg_match else ""

    pub_match = re.search(r"\bpublic\s+class\s+(\w+)", code)
    any_match = re.search(r"\bclass\s+(\w+)", code)
    class_name = pub_match.group(1) if pub_match else (any_match.group(1) if any_match else "Main")
    fqcn = f"{pkg_name}.{class_name}" if pkg_name else class_name

    src = code
    if not any_match:
        src = f"public class {class_name} {{\n    public static void main(String[] args) {{\n{code}\n    }}\n}}\n"

    t0 = time.perf_counter()
    with tempfile.TemporaryDirectory(prefix="java21_run_") as tmpdir:
        java_file = Path(tmpdir) / f"{class_name}.java"
        java_file.write_text(src, encoding="utf-8")

        try:
            comp = subprocess.run(
                [
                    str(jdk_info["javac"]),
                    "-encoding", "UTF-8",
                    "-J-Dfile.encoding=UTF-8",
                    "-J-Dstdout.encoding=UTF-8",
                    "-J-Dstderr.encoding=UTF-8",
                    "-d", tmpdir,
                    str(java_file),
                ],
                cwd=tmpdir,
                capture_output=True,
                timeout=12,
            )
        except subprocess.TimeoutExpired:
            return {"ok": False, "available": True, "stage": "compile", "stderr": "編譯逾時（超過 12 秒）"}

        comp_stdout = _decode_process_bytes(comp.stdout)
        comp_stderr = _decode_process_bytes(comp.stderr)

        if comp.returncode != 0:
            return {
                "ok": False,
                "available": True,
                "stage": "compile",
                "exit_code": comp.returncode,
                "stdout": comp_stdout,
                "stderr": comp_stderr,
                "duration_ms": int((time.perf_counter() - t0) * 1000),
            }

        try:
            # Java 18+/21 (JEP 400): System.out/System.err follow stdout.encoding/stderr.encoding
            # instead of file.encoding on Windows (MS950). Force all UTF-8 properties!
            run_res = subprocess.run(
                [
                    str(jdk_info["java"]),
                    "-Dfile.encoding=UTF-8",
                    "-Dstdout.encoding=UTF-8",
                    "-Dstderr.encoding=UTF-8",
                    "-Dsun.stdout.encoding=UTF-8",
                    "-Dsun.stderr.encoding=UTF-8",
                    "-cp", tmpdir,
                    fqcn,
                ],
                cwd=tmpdir,
                capture_output=True,
                timeout=6,
            )
        except subprocess.TimeoutExpired:
            return {"ok": False, "available": True, "stage": "run", "stderr": "執行逾時（超過 6 秒，請檢查是否有無窮迴圈）"}

        return {
            "ok": run_res.returncode == 0,
            "available": True,
            "stage": "run",
            "class_name": fqcn,
            "exit_code": run_res.returncode,
            "stdout": _decode_process_bytes(run_res.stdout),
            "stderr": _decode_process_bytes(run_res.stderr),
            "duration_ms": int((time.perf_counter() - t0) * 1000),
        }


class TutorRequestHandler(BaseHTTPRequestHandler):
    protocol_version = "HTTP/1.1"

    def log_message(self, fmt: str, *args: Any) -> None:
        # Keep stdout clean for native desktop host
        pass

    def _send_json(self, payload: dict[str, Any], status: int = HTTPStatus.OK) -> None:
        body = json.dumps(payload, ensure_ascii=False).encode("utf-8")
        self.send_response(status)
        self.send_header("Content-Type", "application/json; charset=utf-8")
        self.send_header("Content-Length", str(len(body)))
        self.send_header("Cache-Control", "no-store")
        self.send_header("Connection", "close")
        self.end_headers()
        self.wfile.write(body)

    def _send_bytes(self, body: bytes, content_type: str, status: int = HTTPStatus.OK, extra_headers: dict[str, str] | None = None) -> None:
        self.send_response(status)
        self.send_header("Content-Type", content_type)
        self.send_header("Content-Length", str(len(body)))
        self.send_header("Cache-Control", "no-store")
        self.send_header("Connection", "close")
        if extra_headers:
            for k, v in extra_headers.items():
                self.send_header(k, v)
        self.end_headers()
        self.wfile.write(body)

    def _read_json_body(self) -> dict[str, Any]:
        length = int(self.headers.get("Content-Length", "0") or "0")
        if length <= 0:
            return {}
        raw = self.rfile.read(min(length, 2_000_000))
        try:
            data = json.loads(raw.decode("utf-8"))
            return data if isinstance(data, dict) else {}
        except json.JSONDecodeError:
            return {}

    def _serve_static(self, rel_path: str) -> None:
        clean = rel_path.lstrip("/") or "index.html"
        target = (UI_DIR / clean).resolve()
        if not str(target).startswith(str(UI_DIR.resolve())) or not target.is_file():
            self._send_json({"ok": False, "error": "Not found"}, HTTPStatus.NOT_FOUND)
            return
        mime, _ = mimetypes.guess_type(str(target))
        content_type = mime or "application/octet-stream"
        if content_type.startswith("text/") or content_type in ("application/javascript", "application/json"):
            content_type += "; charset=utf-8"
        self._send_bytes(target.read_bytes(), content_type)

    def do_GET(self) -> None:
        parsed = urlparse(self.path)
        path = parsed.path
        qs = parse_qs(parsed.query)
        srv: _FastThreadingServer = self.server  # type: ignore[assignment]

        if path == "/api/health":
            self._send_json({
                "ok": True,
                "app": APP_NAME,
                "version": APP_VERSION,
                "db_path": str(srv.db.db_path),
                "jdk": srv.jdk_info,
            })
            return

        if path == "/api/samples":
            self._send_json({
                "ok": True,
                "samples": CURATED_SAMPLES,
                "concepts": JAVA21_CONCEPTS,
            })
            return

        if path == "/api/dashboard":
            self._send_json({
                "ok": True,
                "dashboard": srv.db.get_dashboard(),
            })
            return

        m_practice = re.match(r"^/api/concepts/([a-z0-9_]+)/practice$", path)
        if m_practice:
            pack = srv.db.get_concept_practice_pack(m_practice.group(1))
            if not pack:
                self._send_json({"ok": False, "error": "Concept not found"}, HTTPStatus.NOT_FOUND)
                return
            self._send_json({"ok": True, **pack})
            return

        if path == "/api/snippets":
            q = (qs.get("q") or [""])[0]
            fav = (qs.get("fav") or ["0"])[0] in ("1", "true", "yes")
            self._send_json({
                "ok": True,
                "snippets": srv.db.list_snippets(q=q, fav_only=fav),
            })
            return

        m_snip = re.match(r"^/api/snippets/(\d+)$", path)
        if m_snip:
            item = srv.db.get_snippet(int(m_snip.group(1)))
            if not item:
                self._send_json({"ok": False, "error": "Snippet not found"}, HTTPStatus.NOT_FOUND)
                return
            self._send_json({"ok": True, "snippet": item})
            return

        if path == "/api/export/report.md":
            md = srv.db.export_learning_report_md().encode("utf-8")
            self._send_bytes(
                md,
                "text/markdown; charset=utf-8",
                extra_headers={"Content-Disposition": 'attachment; filename="Java21_Learning_Report.md"'},
            )
            return

        if path in ("/", "/index.html", "/styles.css", "/app.js", "/favicon.ico"):
            if path == "/favicon.ico":
                self.send_response(HTTPStatus.NO_CONTENT)
                self.send_header("Connection", "close")
                self.end_headers()
                return
            self._serve_static("index.html" if path == "/" else path)
            return

        self._send_json({"ok": False, "error": f"Unknown endpoint: {path}"}, HTTPStatus.NOT_FOUND)

    def do_POST(self) -> None:
        parsed = urlparse(self.path)
        path = parsed.path
        body = self._read_json_body()
        srv: _FastThreadingServer = self.server  # type: ignore[assignment]

        if path == "/api/analyze":
            code = str(body.get("code", ""))
            title = str(body.get("title", ""))
            should_save = bool(body.get("save", True))
            focus_cid = str(body.get("focus_concept_id", "")).strip() or None
            try:
                analysis = analyze_java21_code(code, title_hint=title)
            except ValueError as exc:
                self._send_json({"ok": False, "error": str(exc)}, HTTPStatus.BAD_REQUEST)
                return

            # Pull strictly topic-aligned, non-repeating questions from SQLite question_bank!
            detected_cids = [c["id"] for c in analysis.get("concepts", [])]
            db_questions = srv.db.get_questions_for_concepts(
                detected_cids,
                focus_concept_id=focus_cid,
                limit=3,
            )
            if db_questions:
                analysis["quiz"] = db_questions
            if focus_cid:
                pack = srv.db.get_concept_practice_pack(focus_cid)
                if pack:
                    analysis["focus_concept"] = {
                        "id": focus_cid,
                        "name": pack["concept"]["name"],
                        "focus_points": pack["exercise"]["focus_points"],
                    }

            record = srv.db.record_analysis(code, analysis, custom_title=title) if should_save else None
            self._send_json({
                "ok": True,
                "analysis": analysis,
                "record": record,
                "dashboard": srv.db.get_dashboard(),
            })
            return

        if path == "/api/run-local-jdk":
            code = str(body.get("code", ""))
            if not code.strip():
                self._send_json({"ok": False, "error": "請先輸入 Java 程式碼"}, HTTPStatus.BAD_REQUEST)
                return
            result = _run_code_with_local_jdk(code, srv.jdk_info)
            self._send_json(result)
            return

        if path == "/api/quiz/submit":
            snippet_id = body.get("snippet_id")
            if snippet_id is not None:
                try:
                    snippet_id = int(snippet_id)
                except (ValueError, TypeError):
                    snippet_id = None
            concept_id = str(body.get("concept_id", "variables_types"))
            question = str(body.get("question", ""))
            selected_index = int(body.get("selected_index", -1))
            correct_index = int(body.get("correct_index", 0))
            question_id = body.get("question_id")
            if question_id is not None:
                try:
                    question_id = int(question_id)
                except (ValueError, TypeError):
                    question_id = None
            res = srv.db.record_quiz_answer(
                snippet_id=snippet_id,
                concept_id=concept_id,
                question=question,
                selected_index=selected_index,
                correct_index=correct_index,
                question_id=question_id,
            )
            self._send_json({
                "ok": True,
                "result": res,
                "dashboard": srv.db.get_dashboard(),
            })
            return

        m_fav = re.match(r"^/api/snippets/(\d+)/favorite$", path)
        if m_fav:
            updated = srv.db.toggle_favorite(int(m_fav.group(1)))
            if not updated:
                self._send_json({"ok": False, "error": "Snippet not found"}, HTTPStatus.NOT_FOUND)
                return
            self._send_json({"ok": True, "snippet": updated, "dashboard": srv.db.get_dashboard()})
            return

        m_note = re.match(r"^/api/snippets/(\d+)/note$", path)
        if m_note:
            note = str(body.get("note", ""))
            updated = srv.db.update_note(int(m_note.group(1)), note)
            if not updated:
                self._send_json({"ok": False, "error": "Snippet not found"}, HTTPStatus.NOT_FOUND)
                return
            self._send_json({"ok": True, "snippet": updated})
            return

        if path == "/api/shutdown":
            self._send_json({"ok": True, "shutting_down": True})
            threading.Thread(target=self.server.shutdown, daemon=True).start()
            return

        self._send_json({"ok": False, "error": f"Unknown endpoint: {path}"}, HTTPStatus.NOT_FOUND)

    def do_DELETE(self) -> None:
        parsed = urlparse(self.path)
        path = parsed.path
        srv: _FastThreadingServer = self.server  # type: ignore[assignment]

        m_snip = re.match(r"^/api/snippets/(\d+)$", path)
        if m_snip:
            deleted = srv.db.delete_snippet(int(m_snip.group(1)))
            if not deleted:
                self._send_json({"ok": False, "error": "Snippet not found"}, HTTPStatus.NOT_FOUND)
                return
            self._send_json({"ok": True, "deleted": True, "dashboard": srv.db.get_dashboard()})
            return

        self._send_json({"ok": False, "error": f"Unknown endpoint: {path}"}, HTTPStatus.NOT_FOUND)


def create_server(host: str = DEFAULT_HOST, port: int = DEFAULT_PORT, db_path: Path | str | None = None) -> _FastThreadingServer:
    db = LearningDatabase(db_path=db_path)
    return _FastThreadingServer((host, port), TutorRequestHandler, db)


def _start_parent_watchdog(parent_pid: int, server: _FastThreadingServer) -> None:
    """Exit cleanly the instant parent launcher (Java21VisualTutor.exe) terminates, preventing orphan python.exe."""
    if parent_pid <= 0:
        return

    def _watch() -> None:
        if sys.platform == "win32":
            SYNCHRONIZE = 0x00100000
            INFINITE = 0xFFFFFFFF
            kernel32 = ctypes.windll.kernel32
            handle = kernel32.OpenProcess(SYNCHRONIZE, False, int(parent_pid))
            if not handle:
                err = kernel32.GetLastError()
                # ERROR_INVALID_PARAMETER (87) means parent PID is already dead
                if err == 87:
                    try:
                        server.shutdown()
                    except Exception:
                        pass
                    os._exit(0)
                return
            try:
                kernel32.WaitForSingleObject(handle, INFINITE)
            finally:
                kernel32.CloseHandle(handle)
        else:
            while True:
                try:
                    os.kill(parent_pid, 0)
                except OSError:
                    break
                time.sleep(0.5)

        try:
            server.shutdown()
        except Exception:
            pass
        time.sleep(0.35)
        os._exit(0)

    threading.Thread(target=_watch, name="parent-pid-watchdog", daemon=True).start()


def main(argv: list[str] | None = None) -> int:
    parser = argparse.ArgumentParser(description="Java21 Visual Tutor local desktop backend")
    parser.add_argument("--host", default=DEFAULT_HOST)
    parser.add_argument("--port", type=int, default=DEFAULT_PORT)
    parser.add_argument("--db-path", default=None)
    parser.add_argument("--parent-pid", type=int, default=0)
    args = parser.parse_args(argv)

    server = create_server(host=args.host, port=args.port, db_path=args.db_path)
    if args.parent_pid > 0:
        _start_parent_watchdog(args.parent_pid, server)
    try:
        server.serve_forever(poll_interval=0.25)
    except KeyboardInterrupt:
        pass
    finally:
        server.server_close()
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
