---
description: Architecture, build/test workflow, security guardrails, and cross-device (Windows/macOS) handoff rules for Java21 Visual Tutor.
---

# Java21 Visual Tutor (`java21-visual-tutor`) — Project Rules

## Current State & Repo Layout
- **Repo**: `https://github.com/LouisYouYou/java21-visual-tutor`
- **`main` branch (Active Flagship — v2.2.0)**: 100% Native C# WPF (`.NET Framework 4.8` + `winsqlite3.dll`, zero Python/Node/WebView2 dependencies). Latest release: `v2.2.0` (Portable x64 ZIP + SHA-256 signed `.msix`).
- **`legacy-python-v1` branch (Archived Web Edition — v1.4.2)**: Python + SVG Web UI prototype; runs cross-platform on macOS/Linux/Windows via `python3 -m app.main --host 127.0.0.1 --port 18990`.

## Architecture & Key Files (`main`)
- `src/Engine/`: `Java21Analyzer.cs`, `Java21DeepExplainer.cs`, `Java21UmlEngine.cs`, `Java21SmartQuizGenerator.cs`, `UmlSvgExporter.cs`, `LocalJdkRunner.cs`
- `src/Data/`: `SqliteInterop.cs` (P/Invoke `winsqlite3.dll`), `LearningDatabase.cs` (SM-2 spaced repetition), `Java21Samples.cs`, `Java21QuestionBank.cs`
- `src/UI/`: `MainWindow.cs`, `ExplanationsView.cs`, `FlowchartCanvas.cs`, `MemoryAnimatorView.cs`, `UmlDiagramCanvas.cs`, `QuizView.cs`, `DashboardView.cs`, `SystemTrayManager.cs`, `Theme.cs`
- `tests/Java21VisualTutorWpf.Tests.cs`: 14 automated E2E & UI/UX tests (including real JDK 21 execution & headless WPF visual render)
- `Build.ps1` / `Package_MSIX.ps1` / `packaging/MsixPackager.cs`: Native `csc.exe` build, verification, snapshot rendering, Portable ZIP, and signed `.msix` packager.

## Cross-Device Workflow (Windows vs macOS)
- **On Windows**:
  - Build + run all 14 E2E tests: `powershell -NoProfile -ExecutionPolicy Bypass -File .\Build.ps1`
  - Full release build + snapshots + MSIX: `powershell -NoProfile -ExecutionPolicy Bypass -File .\Build.ps1 -RenderSnapshots -BuildMsix`
- **On macOS (Antigravity CLI handoff)**:
  - Native `.NET Framework 4.8` WPF compilation & `winsqlite3.dll` require Windows; do NOT attempt to compile WPF with `dotnet` on macOS.
  - Edit C# source/tests/docs freely on macOS, commit & push to a branch or `main`, then trigger/watch `.github/workflows/windows-ci.yml` (`gh run watch`) to compile, run all 14 E2E tests, and download compiled Windows build artifacts on `windows-latest`.
  - To run the interactive Web edition locally on macOS, check out `legacy-python-v1` and run `python3 -m app.main --host 127.0.0.1 --port 18990`.

## Security & Release Guardrails
- **NEVER commit** `packaging/certs/*.pfx`, `*.cer`, `dist/`, `build/`, `obj/`, or `*.db`.
- Always update `INSTALL_GUIDE.md` and `README.md` screenshots (`docs/screenshots/`) when changing major UI flows, and verify all 14 tests pass before tagging a new GitHub Release.
