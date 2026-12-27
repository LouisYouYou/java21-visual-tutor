using System;
using System.IO;
using System.Threading;
using System.Windows;
using Java21VisualTutorWpf.Config;
using Java21VisualTutorWpf.Data;
using Java21VisualTutorWpf.UI;

namespace Java21VisualTutorWpf
{
    public static class Program
    {
        private const string SingleInstanceMutexName = "Local\\Java21VisualTutorWpf_SingleInstance_Mutex";
        private const string SingleInstanceWakeEventName = "Local\\Java21VisualTutorWpf_WakeWindow_Event";

        [STAThread]
        public static int Main(string[] args)
        {
            // Headless health check flag
            if (args != null && args.Length > 0 && args[0] == "--check-health")
            {
                try
                {
                    string ver = SqliteConnectionHandle.GetLibraryVersion();
                    string tmpDb = Path.Combine(Path.GetTempPath(), "j21_wpf_health_" + Guid.NewGuid().ToString("N").Substring(0, 8) + ".db");
                    try
                    {
                        var db = new LearningDatabase(tmpDb);
                        var dash = db.GetDashboard();
                        if (dash.Concepts.Count != 18) throw new Exception("Expected 18 concepts");
                        Console.WriteLine("HEALTH_OK|SQLite=" + ver + "|Concepts=" + dash.Concepts.Count + "|App=" + AppConfig.AppVersion);
                    }
                    finally
                    {
                        try { if (File.Exists(tmpDb)) File.Delete(tmpDb); } catch { }
                        try { if (File.Exists(tmpDb + "-wal")) File.Delete(tmpDb + "-wal"); } catch { }
                        try { if (File.Exists(tmpDb + "-shm")) File.Delete(tmpDb + "-shm"); } catch { }
                    }
                    Environment.Exit(0);
                    return 0;
                }
                catch (Exception ex)
                {
                    Console.Error.WriteLine("HEALTH_FAIL: " + ex);
                    Environment.Exit(1);
                    return 1;
                }
            }

            // Automated WPF Visual Snapshot Renderer: --render-snapshots <outputDir>
            if (args != null && args.Length >= 2 && args[0] == "--render-snapshots")
            {
                string outDir = args[1];
                Directory.CreateDirectory(outDir);
                string tmpDb = Path.Combine(outDir, "_snapshot_verify.db");
                try { if (File.Exists(tmpDb)) File.Delete(tmpDb); } catch { }

                var db = new LearningDatabase(tmpDb);
                var win = new MainWindow(db, enableTrayIcon: false);

                // 1. Studio - Java 21 Record/Switch Deep Explanations (shows new integrated ─ / □ / ✕ titlebar & dark ComboBox & ScrollBars)
                win.SwitchMainView("studio");
                win.LoadSampleById("sample_java21_record_switch", true);
                win.SwitchVisualTab("explain");
                win.HideToast();
                win.CaptureContentToPng(Path.Combine(outDir, "01_studio_explain_java21.png"));

                // 2. Flowchart (Basics Loop)
                win.LoadSampleById("sample_basics_loop", true);
                win.SwitchVisualTab("flowchart");
                win.HideToast();
                win.CaptureContentToPng(Path.Combine(outDir, "02_flowchart_loop.png"));

                // 3. Stack/Heap Memory Animator (BankAccount OOP)
                win.LoadSampleById("sample_oop_heap", true);
                win.SelectMemoryStep(99);
                win.HideToast();
                win.CaptureContentToPng(Path.Combine(outDir, "03_memory_stack_heap.png"));

                // 4. UML 2.5 Class Diagram (MeetingQuote)
                win.LoadSampleById("sample_domain_meeting_quote", true);
                win.SwitchUmlMode("class");
                win.HideToast();
                win.CaptureContentToPng(Path.Combine(outDir, "04_uml_class_meeting_quote.png"));

                // 5. UML 2.5 Use Case Diagram (Swing HelloWindow)
                win.LoadSampleById("sample_swing_jframe", true);
                win.SwitchUmlMode("usecase");
                win.HideToast();
                win.CaptureContentToPng(Path.Combine(outDir, "05_uml_usecase_swing.png"));

                // 6. UML 2.5 Sequence Diagram (MeetingQuote)
                win.LoadSampleById("sample_domain_meeting_quote", true);
                win.SwitchUmlMode("sequence");
                win.HideToast();
                win.CaptureContentToPng(Path.Combine(outDir, "06_uml_sequence_meeting_quote.png"));

                // 7. UML 2.5 Activity Diagram (Virtual Threads Fork/Join)
                win.LoadSampleById("sample_java21_virtual_threads", true);
                win.SwitchUmlMode("activity");
                win.HideToast();
                win.CaptureContentToPng(Path.Combine(outDir, "07_uml_activity_virtual_threads.png"));

                // 8. Quiz Tab (Topic-Locked Concept Practice)
                win.LoadConceptPractice("optional_null", true);
                win.HideToast();
                win.CaptureContentToPng(Path.Combine(outDir, "08_quiz_topic_locked.png"));

                // 9. Intelligent Learning Dashboard
                win.SwitchMainView("dashboard");
                win.HideToast();
                win.CaptureContentToPng(Path.Combine(outDir, "09_dashboard_sm2.png"));

                // 10. Focus Mode (Full-Width UML Class Diagram)
                win.SwitchMainView("studio");
                win.LoadSampleById("sample_domain_meeting_quote", true);
                win.SwitchUmlMode("class");
                win.ToggleFocusMode();
                win.HideToast();
                win.CaptureContentToPng(Path.Combine(outDir, "10_focus_mode_uml.png"));
                win.ToggleFocusMode();

                // 11. Inline Keyboard Shortcuts & Quick-Start Guide Overlay
                win.LoadSampleById("sample_java21_record_switch", true);
                win.SwitchVisualTab("explain");
                win.ToggleShortcutsOverlay();
                win.HideToast();
                win.CaptureContentToPng(Path.Combine(outDir, "11_shortcuts_guide.png"));
                win.ToggleShortcutsOverlay();

                Console.WriteLine("SNAPSHOTS_RENDERED_OK: " + outDir);
                Environment.Exit(0);
                return 0;
            }

            // Standard Interactive WPF Application with Single-Instance Tray Wake-Up
            bool createdNew;
            using (var mutex = new Mutex(true, SingleInstanceMutexName, out createdNew))
            {
                if (!createdNew)
                {
                    // Another resident instance is running (possibly in system tray) -> wake it up!
                    try
                    {
                        using (var wakeEv = EventWaitHandle.OpenExisting(SingleInstanceWakeEventName))
                        {
                            wakeEv.Set();
                        }
                    }
                    catch { }
                    return 0;
                }

                using (var wakeEvent = new EventWaitHandle(false, EventResetMode.AutoReset, SingleInstanceWakeEventName))
                {
                    var app = new Application();
                    app.ShutdownMode = ShutdownMode.OnExplicitShutdown;

                    var mainWin = new MainWindow(null, enableTrayIcon: true);

                    app.SessionEnding += (s, e) =>
                    {
                        mainWin.ForceExitApplication();
                    };

                    // Background listener to restore resident window if user launches exe again
                    var wakeThread = new Thread(() =>
                    {
                        while (true)
                        {
                            try
                            {
                                wakeEvent.WaitOne();
                                if (app.Dispatcher != null && !app.Dispatcher.HasShutdownStarted)
                                {
                                    app.Dispatcher.BeginInvoke(new Action(() => mainWin.RestoreFromTray(null)));
                                }
                            }
                            catch
                            {
                                break;
                            }
                        }
                    })
                    {
                        IsBackground = true,
                        Name = "TraySingleInstanceWakeListener"
                    };
                    wakeThread.Start();

                    mainWin.Show();
                    app.Run();
                    mainWin.TrayManager.Dispose();
                    return 0;
                }
            }
        }
    }
}
