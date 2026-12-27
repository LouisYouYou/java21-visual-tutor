"""Configuration, paths, and optional local JDK / LLM environment settings."""
from __future__ import annotations

import os
import shutil
from pathlib import Path

APP_NAME = "Java21 Visual Tutor"
APP_VERSION = "1.4.2"

APP_DIR = Path(__file__).resolve().parent
PROJECT_ROOT = APP_DIR.parent
UI_DIR = APP_DIR / "ui"


def get_data_root() -> Path:
    """Resolve writable data directory (supports portable & standard Windows installation)."""
    env_override = os.environ.get("JAVA21_TUTOR_DATA_DIR")
    if env_override:
        root = Path(env_override)
    else:
        candidate = PROJECT_ROOT / "data"
        try:
            candidate.mkdir(parents=True, exist_ok=True)
            probe = candidate / ".write_test"
            probe.write_text("ok", encoding="utf-8")
            probe.unlink(missing_ok=True)
            return candidate
        except OSError:
            local_app = os.environ.get("LOCALAPPDATA") or str(Path.home())
            root = Path(local_app) / "Java21VisualTutor" / "data"
    root.mkdir(parents=True, exist_ok=True)
    return root


DATA_DIR = get_data_root()
DB_PATH = DATA_DIR / "java21_learning.db"

DEFAULT_HOST = "127.0.0.1"
DEFAULT_PORT = int(os.environ.get("JAVA21_TUTOR_PORT", "18990"))


def detect_local_jdk() -> dict[str, str | bool | None]:
    java_bin = shutil.which("java")
    javac_bin = shutil.which("javac")
    return {
        "available": bool(java_bin and javac_bin),
        "java": java_bin,
        "javac": javac_bin,
    }
