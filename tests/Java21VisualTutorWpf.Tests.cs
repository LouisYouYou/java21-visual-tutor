using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Java21VisualTutorWpf.Config;
using Java21VisualTutorWpf.Data;
using Java21VisualTutorWpf.Engine;
using Java21VisualTutorWpf.Models;
using Java21VisualTutorWpf.UI;

namespace Java21VisualTutorWpf.Tests
{
    public static class TestSuite
    {
        private static void Assert(bool cond, string message)
        {
            if (!cond) throw new Exception("ASSERTION FAILED: " + message);
        }

        private static string CreateTempDir(string prefix)
        {
            string dir = Path.Combine(Path.GetTempPath(), prefix + Guid.NewGuid().ToString("N").Substring(0, 8));
            Directory.CreateDirectory(dir);
            return dir;
        }

        private static void SafeDeleteDir(string dir)
        {
            try { if (Directory.Exists(dir)) Directory.Delete(dir, true); } catch { }
        }

        private static void TestAllCuratedSamplesAnalysis()
        {
            Assert(Java21Samples.Concepts.Count == 18, "Expected 18 concepts, got " + Java21Samples.Concepts.Count);
            Assert(Java21Samples.CuratedSamples.Count == 8, "Expected 8 curated Java SE 21 samples, got " + Java21Samples.CuratedSamples.Count);

            foreach (var sample in Java21Samples.CuratedSamples)
            {
                var res = Java21Analyzer.Analyze(sample.Code, sample.Title);
                Assert(res.Title == sample.Title, "Title mismatch for " + sample.Id);
                Assert(res.LineCount > 3, "LineCount too small for " + sample.Id);
                Assert(res.Concepts.Count >= 1, "No concepts detected for " + sample.Id);
                Assert(res.CodeSections.Count >= 2, "Expected >=2 logical code sections for " + sample.Id + ", got " + res.CodeSections.Count);
                Assert(res.LineExplanations.Count >= 3, "Too few line explanations for " + sample.Id);

                foreach (var le in res.LineExplanations)
                {
                    Assert(!le.BeginnerExplain.Contains("執行程式敘述"), "Lazy generic fallback found on " + sample.Id + " line " + le.LineNo);
                    Assert(le.BeginnerExplain.Length >= 25, "Explanation too short on " + sample.Id + " line " + le.LineNo + ": " + le.BeginnerExplain);
                    Assert(le.SyntaxBreakdown.Count >= 1, "Missing syntax_breakdown on " + sample.Id + " line " + le.LineNo);
                    Assert(!string.IsNullOrEmpty(le.UnderTheHood) && le.UnderTheHood.Length >= 15, "Missing under_the_hood on " + sample.Id + " line " + le.LineNo);
                }

                Assert(res.Flowchart.Nodes.Count >= 3, "Too few flowchart nodes for " + sample.Id);
                Assert(res.Flowchart.Edges.Count >= 2, "Too few flowchart edges for " + sample.Id);
                Assert(res.ExecutionTrace.Count >= 1, "Empty memory trace for " + sample.Id);
                Assert(res.Quiz.Count >= 2, "Too few quiz items for " + sample.Id);
            }

            // Flagship Java 21 features
            var j21Sample = Java21Samples.CuratedSamples.First(s => s.Id == "sample_java21_record_switch");
            var j21Res = Java21Analyzer.Analyze(j21Sample.Code);
            var cids = new HashSet<string>(j21Res.Concepts.Select(c => c.Id));
            Assert(cids.Contains("java21_record") && cids.Contains("java21_sealed") && cids.Contains("java21_pattern_switch"), "Missing Java 21 concepts");
            Assert(j21Res.Java21Highlights.Count >= 3, "Expected >=3 Java 21 highlights");
            Assert(j21Res.ClassDiagram.Entities.Count >= 3, "Expected >=3 class diagram entities");
            Assert(j21Res.ClassDiagram.Relations.Count >= 2, "Expected >=2 class diagram relations");

            // OOP Stack/Heap BankAccount simulation
            var oopSample = Java21Samples.CuratedSamples.First(s => s.Id == "sample_oop_heap");
            var oopRes = Java21Analyzer.Analyze(oopSample.Code);
            var lastStep = oopRes.ExecutionTrace[oopRes.ExecutionTrace.Count - 1];
            Assert(lastStep.HeapObjects.Count >= 1, "Expected Heap object allocation for new BankAccount");
            Assert(lastStep.ConsoleOutput.Any(ln => ln.Contains("1500")), "Expected 1500 in console output, got: " + string.Join(" | ", lastStep.ConsoleOutput.ToArray()));

            Console.WriteLine("[PASS] TestAllCuratedSamplesAnalysis");
        }

        private static void TestSwingDeepLineAndSectionExplanations()
        {
            var swingSample = Java21Samples.CuratedSamples.First(s => s.Id == "sample_swing_jframe");
            var res = Java21Analyzer.Analyze(swingSample.Code);

            Assert(res.CodeSections.Count >= 4, "Expected >=4 Swing code sections, got " + res.CodeSections.Count);
            foreach (var sec in res.CodeSections)
            {
                Assert(sec.Purpose.Length >= 20, "Short purpose in section " + sec.Title);
                Assert(sec.DeepAnalysis.Length >= 45, "Short deep_analysis in section " + sec.Title);
                Assert(sec.DesignWhy.Length >= 20, "Short design_why in section " + sec.Title);
            }

            var cpLine = res.LineExplanations.FirstOrDefault(x => x.Code.Contains("private JPanel contentPane;"));
            Assert(cpLine != null, "Missing line explanation for private JPanel contentPane;");
            Assert(cpLine.Category == "field", "Expected category=field, got " + cpLine.Category);
            Assert(cpLine.BeginnerExplain.Contains("JPanel") && cpLine.BeginnerExplain.Contains("contentPane"), "Missing JPanel/contentPane detail");
            Assert(cpLine.UnderTheHood.Contains("Heap") && cpLine.UnderTheHood.Contains("null"), "Missing Heap/null under_the_hood");
            var tokens = cpLine.SyntaxBreakdown.Select(b => b.Token).ToList();
            Assert(tokens.Contains("private") && tokens.Contains("JPanel") && tokens.Contains("contentPane"), "Missing expected syntax tokens");

            var ctorLine = res.LineExplanations.FirstOrDefault(x => x.Code.Contains("public HelloWindow()"));
            Assert(ctorLine != null && ctorLine.Category == "constructor", "Constructor not properly identified");

            var boundsLine = res.LineExplanations.FirstOrDefault(x => x.Code.Contains("setBounds(100, 100, 450, 300)"));
            Assert(boundsLine != null && boundsLine.BeginnerExplain.Contains("450") && boundsLine.BeginnerExplain.Contains("300"), "setBounds numbers missing");

            var edtLine = res.LineExplanations.FirstOrDefault(x => x.Code.Contains("EventQueue.invokeLater"));
            Assert(edtLine != null && edtLine.BeginnerExplain.Contains("EDT"), "EventQueue.invokeLater EDT detail missing");

            Console.WriteLine("[PASS] TestSwingDeepLineAndSectionExplanations");
        }

        private static void TestFullUml25FourDiagrams()
        {
            foreach (var sample in Java21Samples.CuratedSamples)
            {
                var res = Java21Analyzer.Analyze(sample.Code);
                Assert(res.Uml != null, "Missing UML payload for " + sample.Id);
                Assert(res.Uml.ClassDiagram.Classes.Count >= 1, "Empty UML class diagram for " + sample.Id);
                Assert(res.Uml.ClassDiagram.Insights.Count >= 1, "Missing class insights");
                Assert(res.Uml.UseCaseDiagram.Actors.Count >= 1, "Missing UML actors for " + sample.Id);
                Assert(res.Uml.UseCaseDiagram.UseCases.Count >= 2, "Too few UML use cases for " + sample.Id);
                Assert(res.Uml.UseCaseDiagram.Specifications.Count == res.Uml.UseCaseDiagram.UseCases.Count, "UC spec count mismatch");
                Assert(res.Uml.SequenceDiagram.Lifelines.Count >= 2, "Too few UML lifelines for " + sample.Id);
                Assert(res.Uml.SequenceDiagram.Messages.Count >= 2, "Too few UML sequence messages for " + sample.Id);
                Assert(res.Uml.ActivityDiagram.Swimlanes.Count == 3, "Expected 3 swimlanes for " + sample.Id);
                Assert(res.Uml.ActivityDiagram.Nodes.Count >= 3, "Too few UML activity nodes for " + sample.Id);
                Assert(res.Uml.ActivityDiagram.Nodes[0].Kind == "initial", "Activity diagram must start with initial node");
                Assert(res.Uml.ActivityDiagram.Nodes[res.Uml.ActivityDiagram.Nodes.Count - 1].Kind == "final", "Activity diagram must end with final node");
            }

            var swingRes = Java21Analyzer.Analyze(Java21Samples.CuratedSamples.First(s => s.Id == "sample_swing_jframe").Code);
            var sRels = swingRes.Uml.ClassDiagram.Relations;
            Assert(sRels.Any(r => r.From == "HelloWindow" && r.To == "JFrame" && r.Kind == "generalization"), "Missing JFrame generalization");
            Assert(sRels.Any(r => r.From == "HelloWindow" && r.To == "JPanel" && r.Kind == "composition"), "Missing JPanel composition");

            var ucKinds = new HashSet<string>(swingRes.Uml.UseCaseDiagram.Links.Select(l => l.Kind));
            Assert(ucKinds.Contains("include") && ucKinds.Contains("extend"), "Expected include+extend in Swing Use Case");

            var sqMsgs = swingRes.Uml.SequenceDiagram.Messages;
            Assert(sqMsgs.Any(m => m.Kind == "async"), "Expected async EDT message in Swing Sequence Diagram");
            Assert(sqMsgs.Any(m => m.Kind == "create"), "Expected create message in Swing Sequence Diagram");

            var vtRes = Java21Analyzer.Analyze(Java21Samples.CuratedSamples.First(s => s.Id == "sample_java21_virtual_threads").Code);
            var actKinds = new HashSet<string>(vtRes.Uml.ActivityDiagram.Nodes.Select(n => n.Kind));
            Assert(actKinds.Contains("fork") && actKinds.Contains("join"), "Expected Fork & Join in Virtual Threads Activity Diagram");
            Assert(vtRes.Uml.SequenceDiagram.Fragments.Any(f => f.Kind == "loop"), "Expected loop combined fragment");

            Console.WriteLine("[PASS] TestFullUml25FourDiagrams");
        }

        private static void TestMeetingQuoteAbsoluteUmlVerification()
        {
            var mqSample = Java21Samples.CuratedSamples.First(s => s.Id == "sample_domain_meeting_quote");
            var res = Java21Analyzer.Analyze(mqSample.Code);

            var cd = res.Uml.ClassDiagram;
            Assert(cd.Package == "com", "Expected package 'com', got " + cd.Package);
            var mqCls = cd.Classes.FirstOrDefault(c => c.Name == "MeetingQuote");
            Assert(mqCls != null, "MeetingQuote class missing");

            string[] expectedFields = new[]
            {
                "company", "room", "people", "hours", "period", "equipment",
                "rate", "capacity", "roomName", "rent", "discount", "surcharge", "equipmentFee"
            };
            var actualFields = mqCls.AttributeItems.Select(a => a.Name).ToArray();
            Assert(actualFields.SequenceEqual(expectedFields), "Field mismatch: " + string.Join(", ", actualFields));
            Assert(mqCls.AttributeItems.All(a => a.Vis == "-"), "All 13 fields must be private '-'");

            var expectedDerived = new HashSet<string> { "rate", "capacity", "roomName", "rent", "discount", "surcharge", "equipmentFee" };
            var actualDerived = new HashSet<string>(mqCls.AttributeItems.Where(a => a.IsDerived).Select(a => a.Name));
            Assert(expectedDerived.SetEquals(actualDerived), "Derived '/' mismatch: " + string.Join(", ", actualDerived.ToArray()));
            foreach (var a in mqCls.AttributeItems)
            {
                if (expectedDerived.Contains(a.Name))
                    Assert(a.Display.StartsWith("- /"), "Derived attribute missing '/' notation: " + a.Display);
            }

            var ctors = mqCls.OperationItems.Where(o => o.Kind == "constructor").ToList();
            var methods = mqCls.OperationItems.Where(o => o.Kind != "constructor").ToList();
            Assert(ctors.Count == 2, "Expected 2 overloaded constructors, got " + ctors.Count);

            string[] expectedMethods = new[]
            {
                "getCompany", "setCompany", "getRoom", "setRoom", "getPeople", "setPeople",
                "getHours", "setHours", "getPeriod", "setPeriod", "getEquipment", "setEquipment",
                "getRate", "getCapacity", "getRoomName", "getRent", "getDiscount",
                "getSurcharge", "getEquipmentFee", "getTotal",
                "calculate", "roomFee", "calculateAdjustment", "total", "show"
            };
            var actualMethods = methods.Select(m => m.Name).ToArray();
            Assert(actualMethods.SequenceEqual(expectedMethods), "Method mismatch (" + actualMethods.Length + "): " + string.Join(", ", actualMethods));

            var calcAdj = methods.First(m => m.Name == "calculateAdjustment");
            Assert(calcAdj.Vis == "-", "calculateAdjustment must be private '-', got " + calcAdj.Vis);

            var uc = res.Uml.UseCaseDiagram;
            Assert(uc.SystemName.Contains("com.MeetingQuote"), "UC system name mismatch");
            Assert(uc.UseCases.Count >= 6, "Expected >=6 use cases, got " + uc.UseCases.Count);
            Assert(uc.Links.Count(l => l.Kind == "include") >= 4, "Expected >=4 <<include>> links");

            var sq = res.Uml.SequenceDiagram;
            Assert(sq.Lifelines.Count == 3, "Expected 3 lifelines");
            Assert(sq.Messages.Count >= 10, "Expected >=10 sequence messages");
            var msgKinds = new HashSet<string>(sq.Messages.Select(m => m.Kind));
            Assert(msgKinds.Contains("create") && msgKinds.Contains("sync") && msgKinds.Contains("self") && msgKinds.Contains("reply"), "Missing sequence msg kinds");
            var fragKinds = new HashSet<string>(sq.Fragments.Select(f => f.Kind));
            Assert(fragKinds.Contains("loop") && fragKinds.Contains("alt") && fragKinds.Contains("opt"), "Expected loop+alt+opt fragments");

            var ac = res.Uml.ActivityDiagram;
            Assert(ac.Swimlanes.Count == 3, "Expected 3 swimlanes");
            string actLabels = string.Join(" ", ac.Nodes.Select(n => n.Label).ToArray());
            Assert(actLabels.Contains("calculate") && actLabels.Contains("roomFee") && actLabels.Contains("calculateAdjustment") && actLabels.Contains("show"), "Missing domain activities: " + actLabels);
            Assert(ac.Edges.Any(e => e.Kind == "loop"), "Expected loop edge in activity diagram");

            Console.WriteLine(string.Format("[PASS] TestMeetingQuoteAbsoluteUmlVerification (13 fields [7 derived '/'], 2 ctors, 25 methods, {0} UCs, {1} seq msgs, {2} act nodes)",
                uc.UseCases.Count, sq.Messages.Count, ac.Nodes.Count));
        }

        private static void TestPitfallDetection()
        {
            string buggy = @"
public class PitfallTest {
    public static void main(String[] args) {
        String a = ""hello"";
        if (a == ""hello"") {
            System.out.println(""equal"");
        }
        var items = List.of(""A"", ""B"");
        items.add(""C"");
    }
}";
            var res = Java21Analyzer.Analyze(buggy);
            string titles = string.Join(" ", res.Pitfalls.Select(p => p.Title).ToArray());
            Assert(titles.Contains("==") || titles.Contains("equals"), "Expected String == pitfall");
            Assert(titles.Contains("List.of"), "Expected List.of mutation pitfall");
            Console.WriteLine("[PASS] TestPitfallDetection");
        }

        private static void TestLearningDatabaseAndSm2()
        {
            string td = CreateTempDir("j21_wpf_db_");
            try
            {
                var db = new LearningDatabase(Path.Combine(td, "test.db"));
                var dash0 = db.GetDashboard();
                Assert(dash0.Summary.TotalXp == 0, "Initial XP should be 0");
                Assert(dash0.Concepts.Count == 18, "Expected 18 concepts");
                Assert(dash0.Recommendations.Count >= 1, "Expected >=1 recommendation");

                var sample = Java21Samples.CuratedSamples[2];
                var analysis = Java21Analyzer.Analyze(sample.Code, sample.Title);
                var rec1 = db.RecordAnalysis(sample.Code, analysis, sample.Title);
                Assert(rec1.IsNewSnippet && rec1.XpGained == 15, "New snippet should grant 15 XP");
                int sid = rec1.SnippetId;

                var rec2 = db.RecordAnalysis(sample.Code, analysis);
                Assert(!rec2.IsNewSnippet && rec2.SnippetId == sid, "Duplicate snippet should reuse ID");
                var sn = db.GetSnippet(sid);
                Assert(sn != null && sn.ViewCount == 2, "ViewCount should be 2");

                var fav = db.ToggleFavorite(sid);
                Assert(fav != null && fav.IsFavorite, "ToggleFavorite failed");
                var note = db.UpdateNote(sid, "sealed + record + switch 超好用！");
                Assert(note != null && note.PersonalNote.Contains("sealed"), "UpdateNote failed");
                var favList = db.ListSnippets("超好用", true);
                Assert(favList.Count == 1, "UTF-8 Chinese snippet search failed");

                var q1 = db.RecordQuizAnswer(sid, "java21_record", "Q1", 0, 0);
                Assert(q1.IsCorrect && Math.Abs(q1.Sm2IntervalDays - 1.0) < 1e-6, "SM-2 first correct should be 1.0 day");
                var q2 = db.RecordQuizAnswer(sid, "java21_record", "Q2", 0, 0);
                Assert(Math.Abs(q2.Sm2IntervalDays - 6.0) < 1e-6 && q2.MasteryScore > q1.MasteryScore, "SM-2 second correct should be 6.0 days");
                var q3 = db.RecordQuizAnswer(sid, "java21_sealed", "Q3", 1, 0);
                Assert(!q3.IsCorrect && Math.Abs(q3.Sm2IntervalDays - 0.25) < 1e-6, "SM-2 wrong should reset to 0.25 day");

                var dash1 = db.GetDashboard();
                Assert(dash1.Summary.TotalXp > 60, "Expected TotalXp > 60, got " + dash1.Summary.TotalXp);
                Assert(dash1.Summary.TotalQuizzes == 3, "Expected 3 quizzes");
                Assert(dash1.Summary.FavoriteSnippets == 1, "Expected 1 favorite");

                string md = db.ExportLearningReportMd();
                Assert(md.Contains("# Java SE 21 智慧視覺學習成長報告"), "Missing Markdown report heading");
                Assert(md.Contains("sealed + record + switch 超好用！"), "Missing personal note in Markdown report");

                Assert(db.DeleteSnippet(sid), "DeleteSnippet returned false");
                Assert(db.GetSnippet(sid) == null, "Deleted snippet still exists");
            }
            finally
            {
                SafeDeleteDir(td);
            }
            Console.WriteLine("[PASS] TestLearningDatabaseAndSm2");
        }

        private static void Test18ConceptUniqueExercisesAndSqliteQuizBank()
        {
            string td = CreateTempDir("j21_wpf_qb_");
            try
            {
                var db = new LearningDatabase(Path.Combine(td, "qbank.db"));
                var seenCodes = new HashSet<string>();
                var seenTitles = new HashSet<string>();
                var seenQTexts = new HashSet<string>();
                var answerIndices = new HashSet<int>();

                foreach (var meta in Java21Samples.Concepts)
                {
                    var pack = db.GetConceptPracticePack(meta.Id);
                    Assert(pack != null, "Missing practice pack for " + meta.Id);
                    string normCode = pack.Exercise.Code.Trim();
                    Assert(!seenCodes.Contains(normCode), "Duplicate exercise code for " + meta.Id);
                    Assert(!seenTitles.Contains(pack.Exercise.Title), "Duplicate exercise title for " + meta.Id);
                    seenCodes.Add(normCode);
                    seenTitles.Add(pack.Exercise.Title);

                    var analysis = Java21Analyzer.Analyze(pack.Exercise.Code, pack.Exercise.Title);
                    var detected = new HashSet<string>(analysis.Concepts.Select(c => c.Id));
                    Assert(detected.Contains(meta.Id), "Exercise for " + meta.Id + " did not detect target concept!");

                    Assert(pack.Questions.Count == 3, "Expected 3 questions for " + meta.Id);
                    foreach (var q in pack.Questions)
                    {
                        Assert(q.ConceptId == meta.Id, "Topic mismatch for " + meta.Id);
                        Assert(q.Source == "sqlite_question_bank", "Expected sqlite_question_bank source");
                        Assert(!seenQTexts.Contains(q.Question), "Duplicate question text: " + q.Question);
                        Assert(q.Options.Count == 4, "Expected 4 options");
                        Assert(q.AnswerIndex >= 0 && q.AnswerIndex < 4, "Invalid answer index");
                        seenQTexts.Add(q.Question);
                        answerIndices.Add(q.AnswerIndex);
                    }
                }

                Assert(seenCodes.Count == 18 && seenQTexts.Count == 54 && answerIndices.Count >= 3, "Count/variety check failed");

                var before = db.GetConceptPracticePack("optional_null");
                var firstQ = before.Questions[0];
                db.RecordQuizAnswer(null, "optional_null", firstQ.Question, firstQ.AnswerIndex, firstQ.AnswerIndex, firstQ.QuestionId);
                var after = db.GetConceptPracticePack("optional_null");
                Assert(after.Questions[0].QuestionId != firstQ.QuestionId, "Answered question should rotate after unanswered ones");
            }
            finally
            {
                SafeDeleteDir(td);
            }
            Console.WriteLine("[PASS] Test18ConceptUniqueExercisesAndSqliteQuizBank (18 unique exercises + 54 topic-locked SQLite questions)");
        }

        private static void TestUmlSvgExportAll4Modes()
        {
            var mq = Java21Analyzer.Analyze(Java21Samples.CuratedSamples.First(s => s.Id == "sample_domain_meeting_quote").Code);
            foreach (string mode in new[] { "class", "usecase", "sequence", "activity" })
            {
                string svg = UmlSvgExporter.ExportSvg(mq.Uml, mode);
                Assert(svg.StartsWith("<svg ") && svg.TrimEnd().EndsWith("</svg>"), "Invalid SVG envelope for " + mode);
                Assert(svg.Length > 800, "SVG output unexpectedly short for " + mode);
            }
            Console.WriteLine("[PASS] TestUmlSvgExportAll4Modes");
        }

        private static void TestJdkUtf8AndCp950Decoding()
        {
            string sampleZh = "小明 表現優異，順利及格！大型圓形，半徑=12.5";
            Assert(LocalJdkRunner.DecodeProcessBytes(Encoding.UTF8.GetBytes(sampleZh)) == sampleZh, "UTF-8 decode failed");
            Assert(LocalJdkRunner.DecodeProcessBytes(Encoding.GetEncoding(950).GetBytes(sampleZh)) == sampleZh, "CP950 decode failed");
            Assert(LocalJdkRunner.DecodeProcessBytes(new byte[0]) == "", "Empty bytes decode failed");
            Assert(LocalJdkRunner.RequiredUtf8Flags.Length == 7, "Expected 7 UTF-8 flags");

            var jdk = AppConfig.DetectLocalJdk();
            Console.WriteLine("       Detected JDK: Available=" + jdk.Available + " Path=" + (jdk.JavacPath ?? "(none)"));
            if (jdk.Available)
            {
                string helloJava = Java21Samples.CuratedSamples.First(s => s.Id == "sample_java21_record_switch").Code;
                var runRes = LocalJdkRunner.RunCode(helloJava, jdk);
                Assert(runRes.Ok, "Real JDK 21 compile/run failed: " + runRes.Stderr);
                Assert(runRes.Stdout.Contains("大型圓形") && runRes.Stdout.Contains("矩形面積=20.0"), "Unexpected JDK stdout: " + runRes.Stdout);
                Console.WriteLine("       Real JDK 21 compile & run verified (" + runRes.DurationMs + " ms): " + runRes.Stdout.Trim().Replace("\n", " | "));
            }
            Console.WriteLine("[PASS] TestJdkUtf8AndCp950Decoding");
        }

        private static void TestWpfMainWindowAndHeadlessVisualRender()
        {
            string td = CreateTempDir("j21_wpf_ui_");
            try
            {
                var db = new LearningDatabase(Path.Combine(td, "ui.db"));
                var win = new MainWindow(db, enableTrayIcon: false);

                // Verify WorkArea-safe sizing & integrated WindowChrome vector caption buttons
                Assert(win.MinimizeButton != null && (win.MinimizeButton.Tag as string) == "minimize" && win.MinimizeButton.Content is System.Windows.FrameworkElement, "Missing Minimize vector caption button");
                Assert(win.MaximizeButton != null && (win.MaximizeButton.Tag as string) == "maximize" && win.MaximizeButton.Content is System.Windows.FrameworkElement, "Missing Maximize vector caption button");
                Assert(win.CloseButton != null && (win.CloseButton.Tag as string) == "close" && win.CloseButton.Content is System.Windows.FrameworkElement, "Missing Close vector caption button");
                Assert(System.Windows.Shell.WindowChrome.GetIsHitTestVisibleInChrome(win.MinimizeButton), "MinimizeButton must be hit-test visible in WindowChrome");
                Assert(System.Windows.Shell.WindowChrome.GetIsHitTestVisibleInChrome(win.MaximizeButton), "MaximizeButton must be hit-test visible in WindowChrome");
                Assert(System.Windows.Shell.WindowChrome.GetIsHitTestVisibleInChrome(win.CloseButton), "CloseButton must be hit-test visible in WindowChrome");

                // Verify Maximize / Restore toggle swaps vector icon cleanly
                win.ToggleMaximizeRestore();
                Assert(win.WindowState == System.Windows.WindowState.Maximized && (win.MaximizeButton.Tag as string) == "restore", "Maximize toggle failed");
                win.ToggleMaximizeRestore();
                Assert(win.WindowState == System.Windows.WindowState.Normal && (win.MaximizeButton.Tag as string) == "maximize", "Restore toggle failed");

                string p1 = Path.Combine(td, "studio.png");
                win.SwitchMainView("studio");
                win.LoadSampleById("sample_domain_meeting_quote", true);
                win.SwitchUmlMode("class");
                win.HideToast();
                win.CaptureContentToPng(p1, 1360, 840);
                Assert(File.Exists(p1) && new FileInfo(p1).Length > 25000, "Rendered WPF UML PNG too small or missing");

                string p2 = Path.Combine(td, "dash.png");
                win.SwitchMainView("dashboard");
                win.HideToast();
                win.CaptureContentToPng(p2, 1360, 840);
                Assert(File.Exists(p2) && new FileInfo(p2).Length > 25000, "Rendered WPF Dashboard PNG too small or missing");

                win.SwitchMainView("studio");
                win.LoadSampleById("sample_oop_heap", true);
                win.SelectMemoryStep(3);
                win.SwitchUmlMode("usecase");
                win.SwitchUmlMode("sequence");
                win.SwitchUmlMode("activity");
                win.LoadConceptPractice("java21_pattern_switch", true);
            }
            finally
            {
                SafeDeleteDir(td);
            }
            Console.WriteLine("[PASS] TestWpfMainWindowAndHeadlessVisualRender");
        }

        private static void TestSystemTrayResidentLifecycle()
        {
            string td = CreateTempDir("j21_wpf_tray_");
            try
            {
                var db = new LearningDatabase(Path.Combine(td, "tray.db"));
                var win = new MainWindow(db, enableTrayIcon: true);
                try
                {
                    Assert(win.TrayManager != null && win.TrayManager.IsInitialized, "SystemTrayManager not initialized");
                    Assert(win.TrayManager.IsVisible, "Tray icon should be visible");
                    Assert(win.TrayManager.ContextMenuItemCount == 4, "Expected 4 tray context menu items (Studio, Dashboard, Separator, Exit)");

                    // 1. Minimize -> hides to system tray (ShowInTaskbar = false, IsHiddenInTray = true)
                    win.HideToSystemTray("Test minimize");
                    Assert(win.IsHiddenInTray && !win.ShowInTaskbar && win.TrayManager.IsVisible, "Minimize to tray state invalid");

                    // 2. Restore from tray -> restores taskbar + view
                    win.RestoreFromTray("dashboard");
                    Assert(!win.IsHiddenInTray && win.ShowInTaskbar, "Restore from tray failed");

                    // 3. Window Closing without ForceExit -> MUST cancel and stay resident in system tray!
                    var closingArgs = new System.ComponentModel.CancelEventArgs(false);
                    var method = typeof(MainWindow).GetMethod("OnWindowClosing", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                    Assert(method != null, "OnWindowClosing handler not found");
                    method.Invoke(win, new object[] { win, closingArgs });
                    Assert(closingArgs.Cancel, "Closing window MUST cancel close and minimize to system tray!");
                    Assert(win.IsHiddenInTray && !win.ShowInTaskbar && win.TrayManager.IsVisible, "Close-to-tray did not hide window into tray!");

                    // 4. Explicit Exit from tray -> cleanly disposes NotifyIcon!
                    win.ForceExitApplication();
                    Assert(!win.TrayManager.IsVisible, "Tray icon must be disposed and hidden after ForceExitApplication");
                }
                finally
                {
                    if (win.TrayManager != null) win.TrayManager.Dispose();
                }
            }
            finally
            {
                SafeDeleteDir(td);
            }
            Console.WriteLine("[PASS] TestSystemTrayResidentLifecycle");
        }

        private static void TestRefactoredUiUxInteractionsAndCleanTitle()
        {
            string td = CreateTempDir("j21_wpf_ux_");
            try
            {
                var db = new LearningDatabase(Path.Combine(td, "ux.db"));
                var win = new MainWindow(db, enableTrayIcon: false);

                // 1. Clean Window Title & Top Bar: MUST NOT contain "SE 21 · Pure C# WPF" / "SE21-Pure C# WPF" / "Pure C# WPF"
                string barText = win.CollectTitleBarVisibleText();
                Assert(!win.Title.Contains("Pure C# WPF") && !win.Title.Contains("SE21") && !win.Title.Contains("SE 21"),
                    "Window.Title should not contain SE21/Pure C# WPF technical tag: " + win.Title);
                Assert(!barText.Contains("Pure C# WPF") && !barText.Contains("SE 21") && !barText.Contains("SE21"),
                    "Top title bar MUST NOT contain SE21 / Pure C# WPF badge: " + barText);
                Assert(barText.Contains("Java21 Visual Tutor") && barText.Contains("視覺化解析室") && barText.Contains("智慧學習儀表板"),
                    "Unified top app bar missing essential brand/navigation text: " + barText);

                // 2. Focus Mode toggle (full-width visualization stage)
                Assert(!win.IsFocusMode, "FocusMode should default to false");
                win.ToggleFocusMode();
                Assert(win.IsFocusMode, "ToggleFocusMode should enable FocusMode");
                string focusPng = Path.Combine(td, "focus_uml.png");
                win.LoadSampleById("sample_domain_meeting_quote", true);
                win.SwitchUmlMode("class");
                win.HideToast();
                win.CaptureContentToPng(focusPng, 1360, 840);
                Assert(File.Exists(focusPng) && new FileInfo(focusPng).Length > 20000, "Focus Mode PNG render failed");
                win.ToggleFocusMode();
                Assert(!win.IsFocusMode, "ToggleFocusMode should restore editor pane");

                // 3. Collapsible Overview Banner
                Assert(win.IsOverviewExpanded, "Overview banner should default expanded");
                win.ToggleOverviewBanner();
                Assert(!win.IsOverviewExpanded, "Overview banner should collapse");
                win.ToggleOverviewBanner();
                Assert(win.IsOverviewExpanded, "Overview banner should re-expand");

                // 4. Live Editor Font Zoom & Status Bar readout
                double initFont = win.EditorFontSize;
                win.AdjustEditorFontSize(2.0);
                Assert(Math.Abs(win.EditorFontSize - (initFont + 2.0)) < 0.01, "EditorFontSize increase failed");
                Assert(win.StatusCursorText.Contains("字級 15px"), "Status bar should reflect updated font size: " + win.StatusCursorText);
                win.AdjustEditorFontSize(-2.0);
                Assert(Math.Abs(win.EditorFontSize - initFont) < 0.01, "EditorFontSize reset failed");

                // 5. ExplanationsView Quick Filter & Keyword Search
                win.LoadSampleById("sample_java21_record_switch", true);
                win.SwitchVisualTab("explain");
                int allCount = win.ExplanationsPanel.VisibleCardCount;
                Assert(allCount >= 10, "Expected >= 10 explanation cards on flagship sample, got " + allCount);
                win.ExplanationsPanel.SetViewFilter("lines", "record");
                int filteredCount = win.ExplanationsPanel.VisibleCardCount;
                Assert(filteredCount > 0 && filteredCount < allCount, "Keyword filter 'record' should narrow cards cleanly");
                win.ExplanationsPanel.SetViewFilter("all", "");
                Assert(win.ExplanationsPanel.VisibleCardCount == allCount, "Clearing filter should restore all cards");

                // 6. Inline Shortcuts & Quick-Start Guide Overlay
                Assert(!win.IsShortcutsOverlayVisible, "Shortcuts overlay should start collapsed");
                win.ToggleShortcutsOverlay();
                Assert(win.IsShortcutsOverlayVisible, "Shortcuts overlay should open");
                string helpPng = Path.Combine(td, "shortcuts.png");
                win.HideToast();
                win.CaptureContentToPng(helpPng, 1360, 840);
                Assert(File.Exists(helpPng) && new FileInfo(helpPng).Length > 20000, "Shortcuts overlay PNG render failed");
                win.ToggleShortcutsOverlay();
                Assert(!win.IsShortcutsOverlayVisible, "Shortcuts overlay should close cleanly");
            }
            finally
            {
                SafeDeleteDir(td);
            }
            Console.WriteLine("[PASS] TestRefactoredUiUxInteractionsAndCleanTitle");
        }

        private static void TestAutoSaveCustomCodeAndAutoCategorizeIntoSampleLibrary()
        {
            string td = CreateTempDir("j21_wpf_autocat_");
            try
            {
                var db = new LearningDatabase(Path.Combine(td, "autocat.db"));
                var win = new MainWindow(db, enableTrayIcon: false);

                // 1. Paste custom Java 21 Record code -> auto-categorized as "Java 21 現代特性" & saved to example dropdown!
                string customRecordCode = @"
public class CoffeeOrderDemo {
    record CoffeeOrder(String drink, int cups) {}
    public static void main(String[] args) {
        CoffeeOrder order = new CoffeeOrder(""Latte"", 2);
        System.out.println(order.drink() + "" x "" + order.cups());
    }
}";
                win.SetEditorCodeAndAnalyze(customRecordCode, "自訂咖啡訂單 Record");
                Assert(win.CurrentAnalysis != null && win.CurrentAnalysis.AutoCategory == "Java 21 現代特性",
                    "Expected AutoCategory 'Java 21 現代特性', got: " + (win.CurrentAnalysis != null ? win.CurrentAnalysis.AutoCategory : "null"));

                // 2. Paste custom Swing code -> auto-categorized as "Swing 桌面視窗 GUI"
                string customSwingCode = @"
import javax.swing.*;
public class QuickNoteFrame {
    public static void main(String[] args) {
        SwingUtilities.invokeLater(() -> {
            JFrame f = new JFrame(""Quick Note"");
            f.setSize(400, 300);
            f.setVisible(true);
        });
    }
}";
                win.SetEditorCodeAndAnalyze(customSwingCode, "自訂便條紙視窗");
                Assert(win.CurrentAnalysis != null && win.CurrentAnalysis.AutoCategory == "Swing 桌面視窗 GUI",
                    "Expected AutoCategory 'Swing 桌面視窗 GUI', got: " + (win.CurrentAnalysis != null ? win.CurrentAnalysis.AutoCategory : "null"));

                // 3. Paste custom OOP Domain class -> auto-categorized as "物件導向與領域模型"
                string customOopCode = @"
public class InvoiceItem {
    private String sku;
    private int unitPrice;
    private int qty;
    public InvoiceItem(String sku, int unitPrice, int qty) {
        this.sku = sku;
        this.unitPrice = unitPrice;
        this.qty = qty;
    }
    public int subtotal() { return unitPrice * qty; }
}";
                win.SetEditorCodeAndAnalyze(customOopCode, "發票明細領域類別");
                Assert(win.CurrentAnalysis != null && win.CurrentAnalysis.AutoCategory == "物件導向與領域模型",
                    "Expected AutoCategory '物件導向與領域模型', got: " + (win.CurrentAnalysis != null ? win.CurrentAnalysis.AutoCategory : "null"));

                // Verify all 3 custom examples are persisted in SQLite with IsCustomExample = true & correct AutoCategory
                var savedCustom = db.ListCustomExamples();
                Assert(savedCustom.Count == 3, "Expected 3 custom examples saved to SQLite, got " + savedCustom.Count);
                Assert(savedCustom.Any(x => x.Title == "自訂咖啡訂單 Record" && x.AutoCategory == "Java 21 現代特性"), "Missing custom Java 21 example");
                Assert(savedCustom.Any(x => x.Title == "自訂便條紙視窗" && x.AutoCategory == "Swing 桌面視窗 GUI"), "Missing custom Swing example");
                Assert(savedCustom.Any(x => x.Title == "發票明細領域類別" && x.AutoCategory == "物件導向與領域模型"), "Missing custom OOP example");

                // Verify category filter in Dashboard ListSnippets works accurately
                var onlySwing = db.ListSnippets("", false, 80, "Swing 桌面視窗 GUI");
                Assert(onlySwing.Count == 1 && onlySwing[0].Title == "自訂便條紙視窗", "Category filter query mismatch");

                // Verify Studio Sample Dropdown immediately shows grouped category headers & all 3 user examples!
                var labels = win.GetSampleComboLabels();
                Assert(labels.Any(l => l.Contains("我的範例：Java 21 現代特性")), "Missing auto-category group header for Java 21 in sample dropdown");
                Assert(labels.Any(l => l.Contains("我的範例：Swing 桌面視窗 GUI")), "Missing auto-category group header for Swing in sample dropdown");
                Assert(labels.Any(l => l.Contains("我的範例：物件導向與領域模型")), "Missing auto-category group header for OOP in sample dropdown");
                Assert(labels.Any(l => l.Contains("自訂咖啡訂單 Record")), "Missing custom example item in sample dropdown");
            }
            finally
            {
                SafeDeleteDir(td);
            }
            Console.WriteLine("[PASS] TestAutoSaveCustomCodeAndAutoCategorizeIntoSampleLibrary");
        }

        private static void TestRandomizedSmartQuizGenerationNotHardcoded()
        {
            string td = CreateTempDir("j21_wpf_smartquiz_");
            try
            {
                var db = new LearningDatabase(Path.Combine(td, "sq.db"));
                var win = new MainWindow(db, enableTrayIcon: false);

                // 1. Custom pasted code -> verifies code-grounded dynamic generation (references user's actual Record/Loop names!)
                string userCode = @"
public class TeaShopDemo {
    record TeaTicket(String flavor, int sugarLevel) {}
    public static void main(String[] args) {
        int total = 0;
        for (int cup = 1; cup <= 6; cup++) {
            total += cup * 10;
        }
        TeaTicket t = new TeaTicket(""Oolong"", 3);
        System.out.println(t.flavor() + ""="" + total);
    }
}";
                win.SetEditorCodeAndAnalyze(userCode, "手搖飲點單測試");
                var qSet1 = win.CurrentAnalysis.Quiz;
                Assert(qSet1 != null && qSet1.Count == 3, "Expected 3 dynamically generated smart questions");
                foreach (var q in qSet1)
                {
                    Assert(q.Source == "smart_ai_generated", "Quiz must be smart_ai_generated, not hardcoded DB: " + q.Source);
                    Assert(q.Options.Count == 4 && q.Options.Distinct().Count() == 4, "Each question must have 4 unique options");
                    Assert(q.AnswerIndex >= 0 && q.AnswerIndex < 4, "Invalid AnswerIndex");
                }

                // 2. Call RegenerateSmartQuiz multiple times -> MUST yield genuine variety of question texts AND shuffled A/B/C/D answer indices!
                var seenTexts = new HashSet<string>();
                var seenAnswerIndices = new HashSet<int>();
                bool sawCodeGrounded = false;
                for (int round = 0; round < 8; round++)
                {
                    foreach (var q in win.CurrentAnalysis.Quiz)
                    {
                        seenTexts.Add(q.Question);
                        seenAnswerIndices.Add(q.AnswerIndex);
                        if (q.Question.Contains("TeaTicket") || q.Question.Contains("cup = 1") || q.Question.Contains("flavor") || q.Question.Contains("sugarLevel"))
                        {
                            sawCodeGrounded = true;
                        }
                    }
                    win.RegenerateSmartQuiz();
                }

                Assert(sawCodeGrounded, "Smart quiz generator should synthesize code-grounded questions referencing user's actual TeaTicket/loop!");
                Assert(seenTexts.Count >= 5, "Repeated regeneration should yield diverse non-static questions, saw only " + seenTexts.Count);
                Assert(seenAnswerIndices.Count >= 3, "Fisher-Yates option shuffle should distribute answers across A/B/C/D, saw only " + seenAnswerIndices.Count);

                // 3. Verify topic-locked dynamic generation across ALL 18 Java SE 21 concepts!
                foreach (var meta in Java21Samples.Concepts)
                {
                    var ex = Java21QuestionBank.ConceptExercises[meta.Id];
                    var analysis = Java21Analyzer.Analyze(ex.Code, ex.Title);
                    var qs = Java21SmartQuizGenerator.GenerateSmartQuiz(ex.Code, analysis, meta.Id, 3);
                    Assert(qs.Count == 3, "Expected 3 smart questions for concept " + meta.Id);
                    foreach (var q in qs)
                    {
                        Assert(q.ConceptId == meta.Id, "Focused smart quiz drifted concept for " + meta.Id + " -> " + q.ConceptId);
                        Assert(q.Source == "smart_ai_generated", "Expected smart_ai_generated source for " + meta.Id);
                        Assert(q.Options.Count == 4 && q.Options.Distinct().Count() == 4, "Expected 4 unique options for " + meta.Id);
                    }
                }

                // 4. Answering a dynamically generated question (QuestionId == null) still updates SM-2 mastery & XP in SQLite!
                var sampleQ = win.CurrentAnalysis.Quiz[0];
                Assert(!sampleQ.QuestionId.HasValue, "Dynamic smart quiz should not bind to hardcoded DB question_id");
                var subRes = db.RecordQuizAnswer(null, sampleQ.ConceptId, sampleQ.Question, sampleQ.AnswerIndex, sampleQ.AnswerIndex, sampleQ.QuestionId);
                Assert(subRes.IsCorrect && subRes.XpGained == 25 && subRes.MasteryScore > 0, "SM-2 update failed for dynamically generated quiz");
            }
            finally
            {
                SafeDeleteDir(td);
            }
            Console.WriteLine("[PASS] TestRandomizedSmartQuizGenerationNotHardcoded (code-grounded + randomized across all 18 concepts)");
        }

        [STAThread]
        public static int Main()
        {
            Console.OutputEncoding = Encoding.UTF8;
            Console.WriteLine("=================================================================");
            Console.WriteLine("  Java21 Visual Tutor (v2.2.0) — Automated E2E & UI/UX Test Suite");
            Console.WriteLine("  SQLite Engine: winsqlite3 " + SqliteConnectionHandle.GetLibraryVersion());
            Console.WriteLine("=================================================================");

            TestAllCuratedSamplesAnalysis();
            TestSwingDeepLineAndSectionExplanations();
            TestFullUml25FourDiagrams();
            TestMeetingQuoteAbsoluteUmlVerification();
            TestPitfallDetection();
            TestLearningDatabaseAndSm2();
            Test18ConceptUniqueExercisesAndSqliteQuizBank();
            TestUmlSvgExportAll4Modes();
            TestJdkUtf8AndCp950Decoding();
            TestWpfMainWindowAndHeadlessVisualRender();
            TestSystemTrayResidentLifecycle();
            TestRefactoredUiUxInteractionsAndCleanTitle();
            TestAutoSaveCustomCodeAndAutoCategorizeIntoSampleLibrary();
            TestRandomizedSmartQuizGenerationNotHardcoded();

            Console.WriteLine("ALL_JAVA21_VISUAL_TUTOR_WPF_TESTS_PASSED");
            Environment.Exit(0);
            return 0;
        }
    }
}
