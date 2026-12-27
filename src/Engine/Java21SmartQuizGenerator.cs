using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using Java21VisualTutorWpf.Data;
using Java21VisualTutorWpf.Models;

namespace Java21VisualTutorWpf.Engine
{
    /// <summary>
    /// Truly Dynamic, Code-Aware &amp; Parametric Randomized Smart Quiz Generator (Zero Static DB Hardcoding!).
    /// Synthesizes fresh, varied, technically accurate comprehension quizzes on every run by combining:
    ///   1. Live Code-Fact Extraction from the user's exact pasted Java code (records, sealed permits,
    ///      pattern switch guards, classes/fields/derived UML attributes/overloaded constructors/methods,
    ///      real for-loop bounds, Heap allocations, Swing EDT, Streams, Optional, Pitfalls, Console outputs).
    ///   2. Parametric Randomized Concept Generators across all 18 Java SE 21 core concepts (randomized
    ///      numbers, variable names, strings, and exact computed answers).
    ///   3. Fisher-Yates shuffling of BOTH candidate questions AND option order A/B/C/D, with session
    ///      non-repetition tracking so every click of "重新隨機出題" feels fresh!
    /// </summary>
    public static class Java21SmartQuizGenerator
    {
        private static int _entropyCounter;

        private static readonly Regex ReForCount = new Regex(
            @"for\s*\(\s*int\s+(\w+)\s*=\s*(-?\d+)\s*;\s*\1\s*(<=|<)\s*(-?\d+)\s*;\s*\1\s*(\+\+|\+=\s*\d+)\s*\)",
            RegexOptions.Compiled);
        private static readonly Regex ReSealedPermits = new Regex(
            @"sealed\s+(?:interface|class)\s+(\w+)\s+permits\s+([^{;]+)",
            RegexOptions.Compiled);
        private static readonly Regex ReWhenGuard = new Regex(
            @"case\s+([A-Z]\w*\s*\([^)]*\)|\w+\s+\w+)\s+when\s+([^->\n]+)->",
            RegexOptions.Compiled);
        private static readonly Regex ReNewObj = new Regex(
            @"(?:final\s+)?([A-Z][\w<>]*|var)\s+(\w+)\s*=\s*new\s+([A-Z][\w<>]*)\s*\(",
            RegexOptions.Compiled);
        private static readonly Regex ReOptionalCall = new Regex(
            @"Optional\.(ofNullable|of|empty)\s*\([^)]*\)",
            RegexOptions.Compiled);
        private static readonly Regex ReSequencedCall = new Regex(
            @"(\w+)\.(getFirst|getLast|addFirst|addLast|removeFirst|removeLast|reversed)\s*\(",
            RegexOptions.Compiled);

        private sealed class CandidateQuestion
        {
            public string Fingerprint;
            public string ConceptId;
            public string QuizTag;
            public int Difficulty;
            public string Question;
            public string CorrectOption;
            public string[] Distractors;
            public string Explanation;
            public int Priority; // Higher priority for concrete user-code facts
        }

        private static Random CreateFreshRandom(int? seed)
        {
            if (seed.HasValue) return new Random(seed.Value);
            int seq = System.Threading.Interlocked.Increment(ref _entropyCounter);
            int mixed = Guid.NewGuid().GetHashCode() ^ Environment.TickCount ^ (seq * 7919);
            return new Random(mixed);
        }

        private static void Shuffle<T>(IList<T> list, Random rng)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                T tmp = list[i];
                list[i] = list[j];
                list[j] = tmp;
            }
        }

        private static QuizQuestion Materialize(CandidateQuestion cq, Random rng)
        {
            // Deduplicate and guarantee exactly 4 distinct options, then Fisher-Yates shuffle A/B/C/D
            var uniqueDistractors = new List<string>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            string ans = (cq.CorrectOption ?? "").Trim();
            seen.Add(ans);

            if (cq.Distractors != null)
            {
                foreach (string d in cq.Distractors)
                {
                    string td = (d ?? "").Trim();
                    if (!string.IsNullOrEmpty(td) && seen.Add(td))
                    {
                        uniqueDistractors.Add(td);
                    }
                    if (uniqueDistractors.Count == 3) break;
                }
            }

            string[] fallbacks = new[]
            {
                "編譯階段一定會直接報錯無法執行",
                "JVM 會在執行時自動略過此段程式碼",
                "僅適用於 Java 8，Java 21 已移除此寫法"
            };
            for (int i = 0; uniqueDistractors.Count < 3 && i < fallbacks.Length; i++)
            {
                if (seen.Add(fallbacks[i])) uniqueDistractors.Add(fallbacks[i]);
            }

            var options = new List<string> { ans };
            options.AddRange(uniqueDistractors.Take(3));
            Shuffle(options, rng);
            int ansIndex = options.IndexOf(ans);

            ConceptMeta meta;
            Java21Samples.ConceptMap.TryGetValue(cq.ConceptId ?? "variables_types", out meta);

            return new QuizQuestion
            {
                QuestionId = null,
                QKey = "smart_" + cq.Fingerprint + "_" + rng.Next(1000, 9999),
                ConceptId = meta != null ? meta.Id : "variables_types",
                ConceptName = meta != null ? meta.Name : "Java SE 21 核心觀念",
                Difficulty = cq.Difficulty > 0 ? cq.Difficulty : (meta != null ? meta.Level : 2),
                Question = cq.Question,
                Options = options,
                AnswerIndex = ansIndex,
                Explanation = cq.Explanation,
                Source = "smart_ai_generated",
                QuizTag = string.IsNullOrEmpty(cq.QuizTag) ? "隨機智慧生成" : cq.QuizTag
            };
        }

        public static List<QuizQuestion> GenerateSmartQuiz(
            string code,
            AnalysisResult analysis,
            string focusConceptId = null,
            int count = 3,
            HashSet<string> recentlyAsked = null,
            int? seed = null)
        {
            Random rng = CreateFreshRandom(seed);
            string cleanCode = (code ?? "").Replace("\r\n", "\n");
            var concepts = (analysis != null && analysis.Concepts != null && analysis.Concepts.Count > 0)
                ? analysis.Concepts
                : new List<ConceptMeta> { Java21Samples.ConceptMap["variables_types"] };

            var candidates = new List<CandidateQuestion>();

            // Stage 1: Extract concrete, code-grounded questions from THIS EXACT Java source code!
            CollectCodeGroundedQuestions(cleanCode, analysis, candidates, rng);

            // Stage 2: Synthesize dynamic, parameterized concept questions (randomized numbers/names/variants)
            if (!string.IsNullOrEmpty(focusConceptId) && Java21Samples.ConceptMap.ContainsKey(focusConceptId))
            {
                // Topic-locked mode: keep only code-grounded questions matching focusConceptId + generate multiple fresh dynamic variants
                candidates = candidates.Where(c => c.ConceptId == focusConceptId).ToList();
                CollectParametricConceptQuestions(focusConceptId, candidates, rng, 6);
            }
            else
            {
                var targetConcepts = concepts.Select(c => c.Id).Distinct().ToList();
                Shuffle(targetConcepts, rng);
                foreach (string cid in targetConcepts.Take(5))
                {
                    CollectParametricConceptQuestions(cid, candidates, rng, 2);
                }
            }

            // Fallback safety if code was minimal
            if (candidates.Count < count)
            {
                string fallbackCid = !string.IsNullOrEmpty(focusConceptId) && Java21Samples.ConceptMap.ContainsKey(focusConceptId)
                    ? focusConceptId
                    : concepts[0].Id;
                CollectParametricConceptQuestions(fallbackCid, candidates, rng, count + 2);
            }

            // Deduplicate by Fingerprint (keeping randomized pick order)
            Shuffle(candidates, rng);
            var byFp = new Dictionary<string, CandidateQuestion>(StringComparer.OrdinalIgnoreCase);
            foreach (var c in candidates)
            {
                if (!byFp.ContainsKey(c.Fingerprint)) byFp[c.Fingerprint] = c;
            }
            var pool = byFp.Values.ToList();

            // Prefer unseen questions (not in recentlyAsked), prioritizing concrete code-grounded items with randomized jitter
            var ordered = pool
                .OrderBy(c => (recentlyAsked != null && recentlyAsked.Contains(c.Question)) ? 1 : 0)
                .ThenByDescending(c => c.Priority + rng.Next(0, 3))
                .ToList();

            var selected = new List<QuizQuestion>();
            var usedConcepts = new HashSet<string>();

            // First pass: maximize concept & angle variety (unless focusConceptId locks a single topic)
            foreach (var cq in ordered)
            {
                if (selected.Count >= count) break;
                if (string.IsNullOrEmpty(focusConceptId) && usedConcepts.Contains(cq.ConceptId) && ordered.Count > count + 1)
                {
                    continue;
                }
                usedConcepts.Add(cq.ConceptId);
                selected.Add(Materialize(cq, rng));
            }

            // Second pass: fill up to requested count
            foreach (var cq in ordered)
            {
                if (selected.Count >= count) break;
                if (selected.Any(q => q.Question == cq.Question)) continue;
                selected.Add(Materialize(cq, rng));
            }

            return selected;
        }

        // =========================================================================
        // STAGE 1: CODE-GROUNDED QUESTION SYNTHESIS FROM ACTUAL USER CODE
        // =========================================================================

        private static void CollectCodeGroundedQuestions(string code, AnalysisResult analysis, List<CandidateQuestion> dst, Random rng)
        {
            var diagram = analysis != null ? analysis.ClassDiagram : null;
            var uml = analysis != null ? analysis.Uml : null;
            var trace = analysis != null ? analysis.ExecutionTrace : null;
            var pitfalls = analysis != null ? analysis.Pitfalls : null;

            // 1. Concrete Java 21 Record component & accessor questions
            if (diagram != null && diagram.Entities != null)
            {
                var records = diagram.Entities.Where(e => e.Kind == "record" && e.Fields.Count > 0).ToList();
                if (records.Count > 0)
                {
                    var rec = records[rng.Next(records.Count)];
                    string rawComp = rec.Fields[rng.Next(rec.Fields.Count)];
                    string[] parts = Java21DeepExplainer.SplitWords(rawComp);
                    string compType = parts.Length >= 2 ? parts[0] : "Object";
                    string compName = parts.Length >= 2 ? parts[parts.Length - 1] : rawComp;
                    string capName = compName.Length > 0 ? char.ToUpperInvariant(compName[0]) + compName.Substring(1) : compName;

                    if (rng.Next(2) == 0)
                    {
                        dst.Add(new CandidateQuestion
                        {
                            Fingerprint = "code_rec_accessor_" + rec.Name + "_" + compName,
                            ConceptId = "java21_record",
                            QuizTag = "程式碼實例題",
                            Difficulty = 3,
                            Priority = 9,
                            Question = string.Format("在您目前解析的 `record {0}` 中，若要讀取 `{1}` 欄位的值，正確呼叫語法為何？", rec.Name, compName),
                            CorrectOption = string.Format("obj.{0}()（Java record 自動產生與欄位同名的無前綴存取器）", compName),
                            Distractors = new[]
                            {
                                string.Format("obj.get{0}()（record 會強制加上 JavaBean get 前綴）", capName),
                                string.Format("obj.set{0}({1})（先呼叫 setter 才能讀取）", capName, compType == "double" ? "1.0" : "0"),
                                string.Format("{0}.{1}（必須透過類別名稱直接以靜態欄位讀取）", rec.Name, compName)
                            },
                            Explanation = string.Format("Java 21 `record {0}({1})` 會自動產生名為 `{2}()` 的公開存取器，沒有 `get` 前綴，且所有欄位皆為 `private final` 不可修改。", rec.Name, string.Join(", ", rec.Fields.ToArray()), compName)
                        });
                    }
                    else
                    {
                        dst.Add(new CandidateQuestion
                        {
                            Fingerprint = "code_rec_immut_" + rec.Name,
                            ConceptId = "java21_record",
                            QuizTag = "程式碼實例題",
                            Difficulty = 3,
                            Priority = 9,
                            Question = string.Format("若在程式中試圖修改已建立的 `{0}` record 實體內部的 `{1}` 欄位，會發生什麼事？", rec.Name, compName),
                            CorrectOption = "編譯失敗，因為 record 內所有元件欄位皆為 final 不可變（Immutable），且不提供 setter",
                            Distractors = new[]
                            {
                                string.Format("可以透過 set{0}(...) 直接覆寫 Heap 中的舊值", capName),
                                "只有在呼叫 System.gc() 之後才能修改欄位值",
                                "會在執行時期自動把 record 轉型成 HashMap 並更新內容"
                            },
                            Explanation = string.Format("`record {0}` 專為不可變值物件（Value Object）設計；若需要新狀態，應建立新的 `new {0}(...)` 實體，而非修改原物件。", rec.Name)
                        });
                    }
                }
            }

            // 2. Concrete Sealed + Permits exhaustiveness question
            Match sm = ReSealedPermits.Match(code);
            if (sm.Success)
            {
                string sealedName = sm.Groups[1].Value.Trim();
                var permitted = sm.Groups[2].Value.Split(',').Select(s => s.Trim()).Where(s => s.Length > 0).ToList();
                if (permitted.Count > 0)
                {
                    string permList = string.Join("、", permitted.ToArray());
                    dst.Add(new CandidateQuestion
                    {
                        Fingerprint = "code_sealed_" + sealedName,
                        ConceptId = "java21_sealed",
                        QuizTag = "程式碼實例題",
                        Difficulty = 3,
                        Priority = 9,
                        Question = string.Format("在這段程式碼中，`sealed` 型別 `{0}` 使用 `permits {1}` 宣告，這項設計帶來什麼關鍵保障？", sealedName, string.Join(", ", permitted.ToArray())),
                        CorrectOption = string.Format("編譯期鎖定只有 {0} 可繼承或實作 `{1}`，搭配 switch 模式比對時可自動檢查窮舉完整性", permList, sealedName),
                        Distractors = new[]
                        {
                            string.Format("禁止 {0} 實作 `{1}`，只允許其他未列出的類別繼承", permList, sealedName),
                            string.Format("讓 `{0}` 可以在執行時期動態新增任意未知的子類別而不必重新編譯", sealedName),
                            string.Format("將 `{0}` 的所有方法強制轉為 static 靜態方法", sealedName)
                        },
                        Explanation = string.Format("`sealed` + `permits` 明確封閉 `{0}` 的合法子型別清單（僅限 {1}），因此搭配 Java 21 `switch` 表達式時若漏處理任一子型別，編譯器會立即提醒！", sealedName, permList)
                    });
                }
            }

            // 3. Concrete Pattern Matching Switch + when guard question
            Match wm = ReWhenGuard.Match(code);
            if (wm.Success)
            {
                string pat = wm.Groups[1].Value.Trim();
                string guard = wm.Groups[2].Value.Trim();
                dst.Add(new CandidateQuestion
                {
                    Fingerprint = "code_when_" + pat,
                    ConceptId = "java21_pattern_switch",
                    QuizTag = "程式碼實例題",
                    Difficulty = 4,
                    Priority = 10,
                    Question = string.Format("請觀察您程式碼中的分支 `case {0} when {1} -> ...`，這裡的 `when {1}` 扮演什麼角色？", pat, guard),
                    CorrectOption = string.Format("守衛條件（Guard）：先完成 `{0}` 型別比對與變數解構，再進一步驗證 `{1}` 為 true 才進入此分支", pat, guard),
                    Distractors = new[]
                    {
                        string.Format("當 `{1}` 為 false 時會拋出 NullPointerException 並中止整個程式", guard),
                        "用來宣告一個新的迴圈，會重複執行該分支直到條件變成 false",
                        "只是給編譯器看的註解，執行時期完全不會判斷條件真假"
                    },
                    Explanation = string.Format("Java 21 的 `when` 守衛條件讓 `switch` 能在解構 `{0}` 後，直接以 `{1}` 精準區分更細微的業務條件，取代過去巢狀 `if` 寫法。", pat, guard)
                });
            }

            // 4. Concrete UML Class / Encapsulation / Derived Property / Overloaded Constructor questions
            if (uml != null && uml.ClassDiagram != null && uml.ClassDiagram.Classes != null)
            {
                var domainClasses = uml.ClassDiagram.Classes.Where(c => !c.IsExternal && c.Kind != "record" && c.Kind != "interface").ToList();
                if (domainClasses.Count > 0)
                {
                    var cls = domainClasses[rng.Next(domainClasses.Count)];
                    var derivedAttrs = cls.AttributeItems.Where(a => a.IsDerived).ToList();
                    var ctors = cls.OperationItems.Where(o => o.Kind == "constructor").ToList();
                    var privAttrs = cls.AttributeItems.Where(a => a.Vis == "-").ToList();

                    if (derivedAttrs.Count > 0)
                    {
                        var da = derivedAttrs[rng.Next(derivedAttrs.Count)];
                        dst.Add(new CandidateQuestion
                        {
                            Fingerprint = "code_uml_derived_" + cls.Name + "_" + da.Name,
                            ConceptId = "oop_classes",
                            QuizTag = "UML 結構題",
                            Difficulty = 3,
                            Priority = 9,
                            Question = string.Format("在 `{0}` 類別的 UML 2.5 類別圖中，屬性 `/{1} : {2}` 前方標註了斜線 `/`，這代表什麼意義？", cls.Name, da.Name, da.Type),
                            CorrectOption = string.Format("推導屬性（Derived Property）：`{0}` 不是靠建構子直接傳入，而是由類別內部邏輯計算推導出的衍生值", da.Name),
                            Distractors = new[]
                            {
                                string.Format("代表 `{0}` 已被註解停用，JVM 不會為它配置記憶體", da.Name),
                                string.Format("代表 `{0}` 只能存放除法運算的結果，不能存其他數值", da.Name),
                                string.Format("代表 `{0}` 是 public static final 全域常數", da.Name)
                            },
                            Explanation = string.Format("在 UML 2.5 標準中，屬性名稱前的 `/` 代表 Derived（推導值），表示 `{0}.{1}` 係由其他核心欄位經計算邏輯得出。", cls.Name, da.Name)
                        });
                    }

                    if (ctors.Count >= 2)
                    {
                        dst.Add(new CandidateQuestion
                        {
                            Fingerprint = "code_overloaded_ctor_" + cls.Name,
                            ConceptId = "methods",
                            QuizTag = "程式碼實例題",
                            Difficulty = 2,
                            Priority = 8,
                            Question = string.Format("類別 `{0}` 定義了 {1} 個同名但參數清單不同的建構子（Constructor），這種物件導向技巧稱為什麼？", cls.Name, ctors.Count),
                            CorrectOption = "建構子多載（Constructor Overloading），方便呼叫端依不同情境傳入預設或完整參數來建立物件",
                            Distractors = new[]
                            {
                                "方法覆寫（Method Overriding），用來強制改寫 Object.toString()",
                                "多重繼承（Multiple Inheritance），讓類別同時繼承多個父類別",
                                "垃圾回收（Garbage Collection），用來加速釋放 Heap 物件"
                            },
                            Explanation = string.Format("`{0}` 提供 {1} 個不同參數簽章的建構子（常以 `this(...)` 委派共用初始化邏輯），屬於標準的 Overloading（多載）。", cls.Name, ctors.Count)
                        });
                    }
                    else if (privAttrs.Count >= 2)
                    {
                        var pa = privAttrs[rng.Next(privAttrs.Count)];
                        dst.Add(new CandidateQuestion
                        {
                            Fingerprint = "code_encap_" + cls.Name + "_" + pa.Name,
                            ConceptId = "oop_classes",
                            QuizTag = "UML 結構題",
                            Difficulty = 2,
                            Priority = 8,
                            Question = string.Format("類別 `{0}` 將 `{1}` 等 {2} 個欄位宣告為 `private`（UML 標記為 `-`），這體現了物件導向的哪項核心原則？", cls.Name, pa.Name, privAttrs.Count),
                            CorrectOption = "封裝（Encapsulation）：隱藏內部狀態並透過公開方法控管存取與驗證規則，防止外部任意破壞資料一致性",
                            Distractors = new[]
                            {
                                "多型（Polymorphism）：讓相同欄位同時具備 int 與 String 兩種型別",
                                "序列化（Serialization）：自動把欄位存入本機硬碟檔案",
                                "並行處理（Concurrency）：讓每個欄位自動分配一條獨立執行緒"
                            },
                            Explanation = string.Format("將 `{0}.{1}` 設為 `private` 可防止外部程式碼直接塞入非法值，所有讀取與變更都應透過類別公開方法受控執行。", cls.Name, pa.Name)
                        });
                    }
                }
            }

            // 5. Concrete For-Loop iteration count calculation directly from user code!
            Match fm = ReForCount.Match(code);
            if (fm.Success)
            {
                string varName = fm.Groups[1].Value;
                int startVal, endVal;
                string op = fm.Groups[3].Value;
                string stepTxt = fm.Groups[5].Value.Replace(" ", "");
                int stepVal = 1;
                if (stepTxt.StartsWith("+=")) int.TryParse(stepTxt.Substring(2), out stepVal);
                if (stepVal <= 0) stepVal = 1;

                if (int.TryParse(fm.Groups[2].Value, out startVal) && int.TryParse(fm.Groups[4].Value, out endVal) && endVal >= startVal && (endVal - startVal) <= 500)
                {
                    int actualCount = 0;
                    for (int k = startVal; op == "<=" ? (k <= endVal) : (k < endVal); k += stepVal) actualCount++;
                    string loopHeader = fm.Value;
                    int d1 = Math.Max(0, actualCount - 1);
                    int d2 = actualCount + 1;
                    int d3 = Math.Max(1, actualCount * 2);

                    dst.Add(new CandidateQuestion
                    {
                        Fingerprint = "code_loop_count_" + startVal + "_" + endVal + "_" + op,
                        ConceptId = "loops",
                        QuizTag = "執行預測題",
                        Difficulty = 1,
                        Priority = 9,
                        Question = string.Format("請追蹤您程式碼中的迴圈 `{0}`，迴圈主體總共會執行幾次？", loopHeader),
                        CorrectOption = string.Format("共 {0} 次（`{1}` 從 {2} 開始，每次 +{3}，直到條件 `{1} {4} {5}` 不再成立）", actualCount, varName, startVal, stepVal, op, endVal),
                        Distractors = new[]
                        {
                            string.Format("共 {0} 次（會提早一輪結束）", d1),
                            string.Format("共 {0} 次（結束邊界還會多跑一輪）", d2),
                            string.Format("共 {0} 次（每次會跳動兩倍步長）", d3)
                        },
                        Explanation = string.Format("`{0}` 起始值 `{1} = {2}`，條件 `{1} {3} {4}`、每次遞增 {5}，逐輪計算共執行 **{6} 次**。", loopHeader, varName, startVal, op, endVal, stepVal, actualCount)
                    });
                }
            }

            // 6. Concrete Stack / Heap allocation question referencing user's real variable & class!
            Match nm = ReNewObj.Match(code);
            if (nm.Success)
            {
                string varName = nm.Groups[2].Value;
                string ctorType = nm.Groups[3].Value;
                dst.Add(new CandidateQuestion
                {
                    Fingerprint = "code_heap_ref_" + varName + "_" + ctorType,
                    ConceptId = "oop_classes",
                    QuizTag = "記憶體機制題",
                    Difficulty = 2,
                    Priority = 8,
                    Question = string.Format("當程式碼執行 `{0} = new {1}(...)` 時，JVM 的 Stack（堆疊區）與 Heap（堆積區）分別存放什麼？", varName, ctorType),
                    CorrectOption = string.Format("`new {0}(...)` 產生的物件實體配置在 Heap；區域變數 `{1}` 則放在 Stack 中保存指向該物件的參考位址", ctorType, varName),
                    Distractors = new[]
                    {
                        string.Format("`{0}` 物件實體存在 Stack，而變數名稱 `{1}` 存在 Heap", ctorType, varName),
                        string.Format("`{0}` 與 `{1}` 都只儲存在硬碟暫存檔，不佔用 JVM 記憶體", ctorType, varName),
                        string.Format("執行 `new {0}(...)` 時不會配置任何空間，直到呼叫 getter 才建立物件", ctorType)
                    },
                    Explanation = string.Format("Java 所有物件實例（`new {0}`）皆配置於 Heap，Stack 中的區域變數 `{1}` 僅存放指向該 Heap 區塊的參考門牌（如 `0x1010`）。", ctorType, varName)
                });
            }

            // 7. Concrete Simulated Console Output prediction directly from ExecutionTrace!
            if (trace != null && trace.Count > 0)
            {
                var finalOut = trace[trace.Count - 1].ConsoleOutput;
                if (finalOut != null && finalOut.Count > 0)
                {
                    string lastLine = finalOut[finalOut.Count - 1];
                    if (!string.IsNullOrWhiteSpace(lastLine) && lastLine.Length <= 80)
                    {
                        string mutated1 = MutateOutputDistractor(lastLine, 1);
                        string mutated2 = MutateOutputDistractor(lastLine, -1);
                        string cid = (analysis != null && analysis.Concepts.Count > 0) ? analysis.Concepts[0].Id : "variables_types";
                        dst.Add(new CandidateQuestion
                        {
                            Fingerprint = "code_console_out_" + lastLine.GetHashCode(),
                            ConceptId = cid,
                            QuizTag = "執行預測題",
                            Difficulty = 2,
                            Priority = 8,
                            Question = "根據這段程式碼的邏輯與 Stack/Heap 步進追蹤，最後一行主控台輸出最接近下列哪一項？",
                            CorrectOption = lastLine,
                            Distractors = new[]
                            {
                                mutated1,
                                mutated2,
                                "（程式不會印出任何主控台內容）"
                            },
                            Explanation = "切換至「🧠 記憶體動畫」分頁逐步執行，即可在底部「模擬主控台輸出」親眼驗證最後輸出為 `" + lastLine + "`。"
                        });
                    }
                }
            }

            // 8. Concrete Optional / Sequenced Collections / Virtual Threads / Swing / Stream / Pitfall code facts
            Match optM = ReOptionalCall.Match(code);
            if (optM.Success)
            {
                string optExpr = optM.Value;
                dst.Add(new CandidateQuestion
                {
                    Fingerprint = "code_optional_" + optM.Groups[1].Value,
                    ConceptId = "optional_null",
                    QuizTag = "程式碼實例題",
                    Difficulty = 3,
                    Priority = 9,
                    Question = string.Format("您程式碼中使用了 `{0}` 與 `Optional` 鏈式操作，相較直接回傳 `null` 最大的工程優勢為何？", optExpr),
                    CorrectOption = "在方法型別層級明確表達「可能查無資料」，強迫呼叫端以 `orElse` / `map` 安全處理缺值，避免隱性 NullPointerException",
                    Distractors = new[]
                    {
                        "讓原本為 null 的變數自動變成數字 0 並寫入資料庫",
                        "完全取代 try-catch 例外處理，讓所有 IOException 自動消失",
                        "使字串佔用的記憶體容量自動縮減為原本的一半"
                    },
                    Explanation = "`Optional<T>` 透過型別系統明確提醒呼叫端處理缺值情境，搭配 `.map(...).orElse(...)` 寫法既簡潔又能有效遠離 `NullPointerException`。"
                });
            }

            Match seqM = ReSequencedCall.Match(code);
            if (seqM.Success)
            {
                string seqVar = seqM.Groups[1].Value;
                string seqOp = seqM.Groups[2].Value;
                dst.Add(new CandidateQuestion
                {
                    Fingerprint = "code_seq_" + seqVar + "_" + seqOp,
                    ConceptId = "java21_sequenced",
                    QuizTag = "程式碼實例題",
                    Difficulty = 3,
                    Priority = 9,
                    Question = string.Format("程式碼中的 `{0}.{1}()` 屬於 Java 21 Sequenced Collections API，下列敘述何者正確？", seqVar, seqOp),
                    CorrectOption = "Java 21 在 SequencedCollection 介面統一了頭尾存取與反轉檢視語意，告別易出錯的 `list.get(list.size() - 1)` 寫法",
                    Distractors = new[]
                    {
                        string.Format("呼叫 `{0}.{1}()` 會把原集合所有元素清空只留下一筆", seqVar, seqOp),
                        "只能套用在原始陣列 `int[]` 上，無法用在 `ArrayList` 或 `LinkedHashSet`",
                        "會自動開啟背景執行緒將集合排序成英文字母順序"
                    },
                    Explanation = string.Format("Java 21 導入 `SequencedCollection` / `SequencedMap`，讓 `{0}.{1}()` 具備一致、可讀且不易產生 off-by-one 越界錯誤的頭尾操作能力。", seqVar, seqOp)
                });
            }

            if (code.Contains("SwingUtilities.invokeLater") || code.Contains("JFrame"))
            {
                dst.Add(new CandidateQuestion
                {
                    Fingerprint = "code_swing_edt",
                    ConceptId = "oop_classes",
                    QuizTag = "程式碼實例題",
                    Difficulty = 2,
                    Priority = 9,
                    Question = "在您貼上的 Swing 桌面視窗程式中，為何建議透過 `SwingUtilities.invokeLater(...)` 建立並顯示 `JFrame`？",
                    CorrectOption = "確保所有 Swing UI 元件的建立與更新都在單一的事件分派執行緒（EDT）上執行，避免多執行緒畫面競態與當機",
                    Distractors = new[]
                    {
                        "讓視窗延遲 10 秒後才顯示在畫面上",
                        "自動把 Swing 視窗轉換成網頁 HTML 檔案",
                        "避免 JVM 建立任何 Heap 物件"
                    },
                    Explanation = "Swing 元件並非執行緒安全（Not Thread-Safe），透過 `SwingUtilities.invokeLater` 將 UI 初始化排入 EDT（Event Dispatch Thread）是標準最佳實務。"
                });
            }

            if (pitfalls != null && pitfalls.Count > 0)
            {
                var pit = pitfalls[rng.Next(pitfalls.Count)];
                if (pit.Title.Contains("=="))
                {
                    dst.Add(new CandidateQuestion
                    {
                        Fingerprint = "code_pitfall_str_eq",
                        ConceptId = "variables_types",
                        QuizTag = "除錯地雷題",
                        Difficulty = 2,
                        Priority = 10,
                        Question = "系統在這段程式碼中偵測到使用 `==` 比對字串的風險，為何比較兩個 `String` 內容應改用 `.equals()`？",
                        CorrectOption = "因為 `==` 比較的是兩個參考位址是否指向同一個 Heap 物件，而 `.equals()` 才是逐字比對字串實際內容",
                        Distractors = new[]
                        {
                            "因為 `==` 只能用來比較 `boolean`，連 `int` 都不能用 `==`",
                            "因為 `.equals()` 會把兩個字串合併成一個新字串",
                            "因為 Java 21 已經禁止使用 `==` 運算子"
                        },
                        Explanation = pit.Detail
                    });
                }
                else if (pit.Title.Contains("List.of"))
                {
                    dst.Add(new CandidateQuestion
                    {
                        Fingerprint = "code_pitfall_listof",
                        ConceptId = "collections",
                        QuizTag = "除錯地雷題",
                        Difficulty = 2,
                        Priority = 10,
                        Question = "對 `List.of(...)` 建立出來的集合直接呼叫 `.add(...)` 或 `.remove(...)` 會發生什麼結果？",
                        CorrectOption = "執行時期拋出 `UnsupportedOperationException`，因為 `List.of(...)` 回傳的是不可變集合（Unmodifiable List）",
                        Distractors = new[]
                        {
                            "會自動擴充陣列容量並成功加入新元素",
                            "會默默忽略這次新增而不拋出任何例外",
                            "會把集合轉換成 `HashMap`"
                        },
                        Explanation = pit.Detail
                    });
                }
            }
        }

        private static string MutateOutputDistractor(string original, int delta)
        {
            Match numM = Regex.Match(original, @"-?\d+(\.\d+)?");
            if (numM.Success)
            {
                double v;
                if (double.TryParse(numM.Value, NumberStyles.Any, CultureInfo.InvariantCulture, out v))
                {
                    double tweaked = v + (delta > 0 ? (Math.Abs(v) >= 100 ? 50 : 1) : (Math.Abs(v) >= 100 ? -50 : -1));
                    string rep = numM.Value.Contains(".")
                        ? tweaked.ToString("0.0", CultureInfo.InvariantCulture)
                        : ((long)Math.Round(tweaked)).ToString(CultureInfo.InvariantCulture);
                    return original.Substring(0, numM.Index) + rep + original.Substring(numM.Index + numM.Length);
                }
            }
            return delta > 0 ? ("null（變數尚未初始化）") : ("編譯錯誤（型別不相容）");
        }

        // =========================================================================
        // STAGE 2: DYNAMIC PARAMETRIC CONCEPT GENERATORS (ALL 18 JAVA 21 CONCEPTS)
        // Fresh numbers, variable names, strings, and computed answers every time!
        // =========================================================================

        private static void CollectParametricConceptQuestions(string cid, List<CandidateQuestion> dst, Random rng, int desired)
        {
            string[] varNames = new[] { "score", "price", "count", "total", "amount", "limit", "bonus" };
            string[] itemNames = new[] { "Coffee", "Laptop", "Ticket", "Book", "Order", "Course", "Member" };
            string vName = varNames[rng.Next(varNames.Length)];
            string item = itemNames[rng.Next(itemNames.Length)];

            var builders = new List<Action>();

            switch (cid)
            {
                case "variables_types":
                    builders.Add(() =>
                    {
                        int a = rng.Next(5, 19);
                        int b = rng.Next(2, 5);
                        if (a % b == 0) a++;
                        int intDiv = a / b;
                        double dblDiv = Math.Round((double)a / b, 2);
                        dst.Add(new CandidateQuestion
                        {
                            Fingerprint = "param_intdiv_" + a + "_" + b,
                            ConceptId = cid,
                            QuizTag = "動態演算題",
                            Difficulty = 1,
                            Priority = 6,
                            Question = string.Format("執行 `double {0} = {1} / {2};` 後，`{0}` 變數中儲存的值會是多少？", vName, a, b),
                            CorrectOption = string.Format("{0}.0（整數相除先無條件捨去小數得 {0}，再轉成 double）", intDiv),
                            Distractors = new[]
                            {
                                string.Format("{0}（因為左側是 double，所以自動進行浮點數除法）", dblDiv.ToString("0.##", CultureInfo.InvariantCulture)),
                                string.Format("{0}.0（會自動四捨五入進位）", intDiv + 1),
                                "編譯失敗（int 不能指派給 double）"
                            },
                            Explanation = string.Format("Java 先計算右側 `{0} / {1}`（兩者皆為 `int`，整數除法捨去小數得 `{2}`），接著才放進 `double` 變成 `{2}.0`；若要保留小數應寫 `{0}.0 / {1}`。", a, b, intDiv)
                        });
                    });
                    builders.Add(() =>
                    {
                        int x = rng.Next(10, 40);
                        int y = rng.Next(5, 25);
                        dst.Add(new CandidateQuestion
                        {
                            Fingerprint = "param_prim_copy_" + x + "_" + y,
                            ConceptId = cid,
                            QuizTag = "動態演算題",
                            Difficulty = 1,
                            Priority = 5,
                            Question = string.Format("執行 `int a = {0}; int b = a; b = {1};` 後，請問 `a` 的值是多少？", x, y),
                            CorrectOption = string.Format("{0}（基本型別傳值複製，修改 b 不影響 a）", x),
                            Distractors = new[]
                            {
                                string.Format("{0}（a 與 b 共用同一個記憶體位址）", y),
                                string.Format("{0}（兩者會自動相加）", x + y),
                                "0（原變數會被清空）"
                            },
                            Explanation = "Java 基本型別（`int`, `double`, `boolean` 等）直接把數值存在 Stack 中，`b = a` 只是複製一份獨立數值，之後改 `b` 不會影響 `a`。"
                        });
                    });
                    builders.Add(() =>
                    {
                        dst.Add(new CandidateQuestion
                        {
                            Fingerprint = "param_str_equals_" + item,
                            ConceptId = cid,
                            QuizTag = "觀念活用題",
                            Difficulty = 1,
                            Priority = 5,
                            Question = string.Format("若 `String s1 = new String(\"{0}\"); String s2 = new String(\"{0}\");`，請問 `s1 == s2` 與 `s1.equals(s2)` 的結果分別為何？", item),
                            CorrectOption = "`s1 == s2` 為 `false`（不同 Heap 物件位址），`s1.equals(s2)` 為 `true`（文字內容相同）",
                            Distractors = new[]
                            {
                                "兩者皆為 `true`",
                                "兩者皆為 `false`",
                                "`s1 == s2` 為 `true`，`s1.equals(s2)` 為 `false`"
                            },
                            Explanation = "`new String(...)` 會在 Heap 配置兩個獨立物件，因此 `==` 比對位址為 `false`；比較文字內容務必使用 `.equals()`。"
                        });
                    });
                    break;

                case "var_inference":
                    builders.Add(() =>
                    {
                        int n = rng.Next(10, 99);
                        dst.Add(new CandidateQuestion
                        {
                            Fingerprint = "param_var_static_" + n,
                            ConceptId = cid,
                            QuizTag = "動態演算題",
                            Difficulty = 2,
                            Priority = 6,
                            Question = string.Format("寫下 `var {0} = {1};` 之後，接著寫 `{0} = \"{2}\";`，Java 21 編譯器會如何處理？", vName, n, item),
                            CorrectOption = "編譯失敗：`var` 在編譯期已鎖定型別為 `int`，無法事後再指派 `String`",
                            Distractors = new[]
                            {
                                "正常通過，因為 `var` 像 JavaScript 一樣是動態弱型別",
                                "自動將數字轉成字串後合併",
                                "編譯通過但執行時期拋出 ClassCastException"
                            },
                            Explanation = "Java 的 `var` 仍是**靜態強型別**區域變數推斷，只是省去重複寫型別名稱，編譯期就會依右值 `" + n + "` 永久鎖定為 `int`。"
                        });
                    });
                    builders.Add(() =>
                    {
                        dst.Add(new CandidateQuestion
                        {
                            Fingerprint = "param_var_null",
                            ConceptId = cid,
                            QuizTag = "觀念活用題",
                            Difficulty = 2,
                            Priority = 5,
                            Question = "下列哪一個 Java 21 `var` 宣告寫法**無法**通過編譯？",
                            CorrectOption = "`var x = null;`（編譯器無法從單純的 `null` 推斷出具體型別）",
                            Distractors = new[]
                            {
                                string.Format("`var list = new ArrayList<String>();`"),
                                string.Format("`var msg = \"{0}\";`", item),
                                "`for (var i = 0; i < 5; i++) {}`"
                            },
                            Explanation = "`var` 必須在宣告時有明確的初始值讓編譯器推導型別，因此 `var x = null;` 或未初始化的 `var x;` 都會編譯錯誤。"
                        });
                    });
                    builders.Add(() =>
                    {
                        dst.Add(new CandidateQuestion
                        {
                            Fingerprint = "param_var_scope",
                            ConceptId = cid,
                            QuizTag = "觀念活用題",
                            Difficulty = 2,
                            Priority = 5,
                            Question = "在 Java 21 中，`var` 關鍵字合法的使用範圍是哪裡？",
                            CorrectOption = "僅限方法內的區域變數、for/try-with-resources 變數與 Lambda 參數，不可作為類別欄位或方法回傳型別",
                            Distractors = new[]
                            {
                                "可以取代任何類別欄位、方法參數與回傳型別",
                                "只能用來宣告 `String` 與 `int`",
                                "只能在 `static` 區塊中使用"
                            },
                            Explanation = "為了保持類別 API 介面清晰可讀，Java 刻意將 `var` 限制於區域變數範圍，類別成員與方法簽章仍須明確宣告型別。"
                        });
                    });
                    break;

                case "control_flow":
                    builders.Add(() =>
                    {
                        int thresh = rng.Next(60, 85);
                        int val = thresh + rng.Next(1, 15);
                        dst.Add(new CandidateQuestion
                        {
                            Fingerprint = "param_if_shortcircuit_" + thresh + "_" + val,
                            ConceptId = cid,
                            QuizTag = "動態演算題",
                            Difficulty = 1,
                            Priority = 6,
                            Question = string.Format("若 `String name = null;`，執行 `if (name != null && name.length() > 3)` 時會發生什麼事？", thresh, val),
                            CorrectOption = "條件直接判定為 `false` 且不會拋出 NullPointerException（`&&` 短路求值跳過右側）",
                            Distractors = new[]
                            {
                                "一定會拋出 NullPointerException，因為仍會執行 `name.length()`",
                                "條件判定為 `true`",
                                "編譯失敗，null 不能與 `!=` 搭配使用"
                            },
                            Explanation = "邏輯運算子 `&&` 具備**短路求值（Short-circuit）**：只要左側 `name != null` 為 `false`，右側 `name.length()` 根本不會被執行！"
                        });
                    });
                    builders.Add(() =>
                    {
                        int score = rng.Next(72, 88);
                        dst.Add(new CandidateQuestion
                        {
                            Fingerprint = "param_elseif_order_" + score,
                            ConceptId = cid,
                            QuizTag = "動態演算題",
                            Difficulty = 1,
                            Priority = 5,
                            Question = string.Format("當 `{0} = {1}` 時，依序判斷 `if ({0} >= 90) A; else if ({0} >= 70) B; else if ({0} >= 60) C; else D;`，最終會進入哪個分支？", vName, score),
                            CorrectOption = "只會進入 B 分支（第一個成立的 `else if` 執行完畢即離開整個結構）",
                            Distractors = new[]
                            {
                                "會同時進入 B 與 C 兩個分支",
                                "會進入 A 分支",
                                "會一路穿透執行 B、C、D"
                            },
                            Explanation = string.Format("`if / else if / else` 結構具有互斥性，當 `{0} = {1}` 滿足 `>= 70` 進入 B 後，後續的 `else if` 與 `else` 都不會再評估。", vName, score)
                        });
                    });
                    builders.Add(() =>
                    {
                        int a = rng.Next(10, 30);
                        int b = a + rng.Next(5, 20);
                        dst.Add(new CandidateQuestion
                        {
                            Fingerprint = "param_ternary_" + a + "_" + b,
                            ConceptId = cid,
                            QuizTag = "動態演算題",
                            Difficulty = 1,
                            Priority = 5,
                            Question = string.Format("三元運算子 `String tag = ({0} > {1}) ? \"高\" : \"低\";` 執行後，`tag` 的內容是什麼？", a, b),
                            CorrectOption = "\"低\"（因為條件成立取 `?` 後者，不成立取 `:` 後者）",
                            Distractors = new[]
                            {
                                "\"高\"",
                                "\"true\"",
                                "null"
                            },
                            Explanation = string.Format("條件 `{0} > {1}` 為 `false`，因此三元運算子回傳冒號右側的 `\"低\"`。", a, b)
                        });
                    });
                    break;

                case "loops":
                    builders.Add(() =>
                    {
                        int start = rng.Next(1, 4);
                        int end = start + rng.Next(3, 6);
                        int sum = 0;
                        for (int k = start; k <= end; k++) sum += k;
                        dst.Add(new CandidateQuestion
                        {
                            Fingerprint = "param_loop_sum_" + start + "_" + end,
                            ConceptId = cid,
                            QuizTag = "動態演算題",
                            Difficulty = 1,
                            Priority = 6,
                            Question = string.Format("執行 `int sum = 0; for (int i = {0}; i <= {1}; i++) sum += i;` 後，`sum` 的結果為多少？", start, end),
                            CorrectOption = string.Format("{0}（依序累加 {1} 到 {2}）", sum, start, end),
                            Distractors = new[]
                            {
                                string.Format("{0}（少加了最後一輪 {1}）", sum - end, end),
                                string.Format("{0}（多加了一輪 {1}）", sum + end + 1, end + 1),
                                string.Format("{0}（只執行了最後一輪）", end)
                            },
                            Explanation = string.Format("迴圈依序將 i = {0}..{1} 加總，總和為 **{2}**。", start, end, sum)
                        });
                    });
                    builders.Add(() =>
                    {
                        int stop = rng.Next(3, 6);
                        dst.Add(new CandidateQuestion
                        {
                            Fingerprint = "param_break_continue_" + stop,
                            ConceptId = cid,
                            QuizTag = "動態演算題",
                            Difficulty = 1,
                            Priority = 5,
                            Question = string.Format("在 `for (int i = 1; i <= 8; i++)` 中，若於 `if (i == {0}) continue;` 寫下 `continue`，會發生什麼效果？", stop),
                            CorrectOption = string.Format("僅跳過 i = {0} 這一輪剩餘敘述，迴圈會繼續執行 i = {1} ~ 8", stop, stop + 1),
                            Distractors = new[]
                            {
                                string.Format("直接終止整個迴圈，i = {0} 之後都不再執行", stop),
                                "讓程式從 main() 第一行重新執行",
                                "使 i 永遠停留在 " + stop + " 造成無窮迴圈"
                            },
                            Explanation = "`continue` 只跳過「當下這一輪」剩下的程式碼並進入下一輪更新（`i++`）；若要完全離開整個迴圈才使用 `break`。"
                        });
                    });
                    builders.Add(() =>
                    {
                        dst.Add(new CandidateQuestion
                        {
                            Fingerprint = "param_foreach_vs_for",
                            ConceptId = cid,
                            QuizTag = "觀念活用題",
                            Difficulty = 1,
                            Priority = 5,
                            Question = "當你需要逐一讀取 `List<String>` 每個元素且不需要索引編號時，enhanced `for (String s : list)` 的優點為何？",
                            CorrectOption = "語法簡潔且不會發生 `IndexOutOfBoundsException` 索引越界錯誤",
                            Distractors = new[]
                            {
                                "執行速度比一般 for 迴圈快 50 倍",
                                "可以在迴圈中隨時呼叫 `list.remove(s)` 而不會發生任何例外",
                                "自動將所有元素逆序排列"
                            },
                            Explanation = "Enhanced for-each 省去手動管理索引 `i` 的負擔，可避免 off-by-one 越界錯誤（但注意不可在 for-each 內直接 `list.remove`，以免觸發 `ConcurrentModificationException`）。"
                        });
                    });
                    break;

                case "methods":
                    builders.Add(() =>
                    {
                        int p1 = rng.Next(3, 12);
                        int p2 = rng.Next(2, 9);
                        dst.Add(new CandidateQuestion
                        {
                            Fingerprint = "param_method_call_" + p1 + "_" + p2,
                            ConceptId = cid,
                            QuizTag = "動態演算題",
                            Difficulty = 1,
                            Priority = 6,
                            Question = string.Format("若有方法 `static int calc(int a, int b) {{ return a * b + 1; }}`，呼叫 `calc({0}, {1})` 的回傳值為何？", p1, p2),
                            CorrectOption = string.Format("{0}（先計算 {1} * {2} = {3}，再加 1）", p1 * p2 + 1, p1, p2, p1 * p2),
                            Distractors = new[]
                            {
                                string.Format("{0}", p1 * (p2 + 1)),
                                string.Format("{0}", p1 + p2 + 1),
                                string.Format("{0}", p1 * p2)
                            },
                            Explanation = string.Format("呼叫 `calc({0}, {1})` 會建立新的 Stack 方法幀，運算 `{0} * {1} + 1 = {2}` 後回傳並釋放該方法幀。", p1, p2, p1 * p2 + 1)
                        });
                    });
                    builders.Add(() =>
                    {
                        dst.Add(new CandidateQuestion
                        {
                            Fingerprint = "param_static_vs_inst",
                            ConceptId = cid,
                            QuizTag = "觀念活用題",
                            Difficulty = 2,
                            Priority = 5,
                            Question = "在 Java 類別中，`static` 靜態方法與一般實例方法（Instance Method）最核心的差異為何？",
                            CorrectOption = "`static` 方法屬於類別本身，無須 `new` 物件即可用「類別名.方法()」呼叫，但不能直接存取 `this` 或非靜態欄位",
                            Distractors = new[]
                            {
                                "`static` 方法完全不能接收參數或回傳值",
                                "一般實例方法只能被呼叫一次，呼叫第二次就會失效",
                                "`static` 方法一定要宣告為 `private`"
                            },
                            Explanation = "靜態成員在類別載入時即存在而不隸屬特定物件實例，因此無法直接存取依賴物件實例存在的 `this` 與實例欄位。"
                        });
                    });
                    builders.Add(() =>
                    {
                        dst.Add(new CandidateQuestion
                        {
                            Fingerprint = "param_overload_rule",
                            ConceptId = cid,
                            QuizTag = "觀念活用題",
                            Difficulty = 2,
                            Priority = 5,
                            Question = "在同一個類別中實作方法多載（Method Overloading）時，編譯器依據什麼區分同名方法？",
                            CorrectOption = "參數清單的個數、型別或順序不同（僅改回傳型別不足以構成多載）",
                            Distractors = new[]
                            {
                                "只要回傳型別不同（如 int 與 double）即可同名同參數",
                                "只要把參數名稱從 a 改成 b 即可",
                                "只要一個加 public、一個加 private 即可"
                            },
                            Explanation = "Java 編譯器是以「方法名稱 + 參數型別清單」作為方法簽章，僅改變回傳型別或參數變數名稱會造成重複宣告編譯錯誤。"
                        });
                    });
                    break;

                case "oop_classes":
                    builders.Add(() =>
                    {
                        int initVal = rng.Next(100, 900);
                        int addVal = rng.Next(50, 300);
                        dst.Add(new CandidateQuestion
                        {
                            Fingerprint = "param_ref_alias_" + initVal + "_" + addVal,
                            ConceptId = cid,
                            QuizTag = "動態演算題",
                            Difficulty = 2,
                            Priority = 6,
                            Question = string.Format("若 `{0} a = new {0}({1}); {0} b = a; b.add({2});`，請問 `a` 的數值會跟著增加 {2} 嗎？", item, initVal, addVal),
                            CorrectOption = string.Format("會變成 {0}！因為 `b = a` 只複製了參考位址，兩者指向 Heap 中同一個 `{1}` 實體", initVal + addVal, item),
                            Distractors = new[]
                            {
                                string.Format("不會，仍維持 {0}，因為 Java 會自動深拷貝整個物件", initVal),
                                "會拋出 NullPointerException",
                                "a 會自動變成 null"
                            },
                            Explanation = "參考型別的指派（`b = a`）只複製 Stack 中的物件位址，不會複製 Heap 中的物件本體，因此透過 `b` 修改欄位時 `a` 也會看到相同變化。"
                        });
                    });
                    builders.Add(() =>
                    {
                        dst.Add(new CandidateQuestion
                        {
                            Fingerprint = "param_this_keyword",
                            ConceptId = cid,
                            QuizTag = "觀念活用題",
                            Difficulty = 2,
                            Priority = 5,
                            Question = string.Format("在 `{0}` 建構子中寫 `this.{1} = {1};`，加上 `this.` 前綴的目的是什麼？", item, vName),
                            CorrectOption = "明確區分「目前物件的實例欄位」與「同名的方法參數」，避免參數遮蔽欄位造成未賦值",
                            Distractors = new[]
                            {
                                "強制把該欄位變成全域靜態變數",
                                "讓 JVM 跳過建構子直接執行 main",
                                "用來刪除舊的 Heap 物件"
                            },
                            Explanation = "當參數名稱與類別欄位同名時，直接寫 `" + vName + " = " + vName + "` 只會把參數指派給自己；加上 `this.` 才能正確寫入物件欄位。"
                        });
                    });
                    builders.Add(() =>
                    {
                        dst.Add(new CandidateQuestion
                        {
                            Fingerprint = "param_ctor_default",
                            ConceptId = cid,
                            QuizTag = "觀念活用題",
                            Difficulty = 2,
                            Priority = 5,
                            Question = string.Format("若你在 `{0}` 類別中手動寫了一個帶參數的建構子 `{0}(int x)`，編譯器還會自動補送無參數建構子 `{0}()` 嗎？", item),
                            CorrectOption = "不會！一旦手動定義任何建構子，編譯器就不再自動產生無參數預設建構子",
                            Distractors = new[]
                            {
                                "會，無論寫幾個建構子編譯器都會永遠自動補上無參數建構子",
                                "只有在類別加上 `final` 時才會自動補上",
                                "會自動產生 3 個預設建構子"
                            },
                            Explanation = "Java 僅在類別完全沒有宣告任何建構子時，才會提供預設無參數建構子；若自訂了有參建構子又想支援 `new " + item + "()`，需自行補寫。"
                        });
                    });
                    break;

                case "oop_inheritance":
                    builders.Add(() =>
                    {
                        dst.Add(new CandidateQuestion
                        {
                            Fingerprint = "param_poly_dispatch_" + item,
                            ConceptId = cid,
                            QuizTag = "觀念活用題",
                            Difficulty = 2,
                            Priority = 6,
                            Question = "當父介面型別變數 `Payment p = new CreditCardPayment();` 呼叫覆寫方法 `p.pay()` 時，JVM 實際執行哪個版本？",
                            CorrectOption = "執行子類別 `CreditCardPayment` 覆寫後的 `pay()`（執行期動態分派 / 多型）",
                            Distractors = new[]
                            {
                                "永遠執行父介面的空白實作",
                                "編譯失敗，父型別變數不能指向子類別物件",
                                "隨機挑選父類別或子類別其中一個執行"
                            },
                            Explanation = "Java 實例方法採動態繫結（Dynamic Dispatch）：編譯期檢查左側參考型別 `Payment` 是否有 `pay()`，執行期依右側真實 Heap 物件型別 `CreditCardPayment` 分派！"
                        });
                    });
                    builders.Add(() =>
                    {
                        dst.Add(new CandidateQuestion
                        {
                            Fingerprint = "param_interface_multi",
                            ConceptId = cid,
                            QuizTag = "觀念活用題",
                            Difficulty = 2,
                            Priority = 5,
                            Question = "關於 Java 類別的 `extends` 與 `implements`，下列哪一項敘述完全正確？",
                            CorrectOption = "單一類別最多只能 `extends` 一個父類別，但可以同時 `implements` 多個介面",
                            Distractors = new[]
                            {
                                "類別可以同時 `extends` 多個父類別，但只能 `implements` 一個介面",
                                "介面不能包含 `default` 預設方法",
                                "`@Override` 註解只能在 `abstract` 類別使用，不能用於實作介面方法"
                            },
                            Explanation = "Java 為了避免鑽石繼承歧義，類別採單一繼承（Single Inheritance），並透過多重介面實作（Multiple Interface Implementation）實現高度彈性。"
                        });
                    });
                    builders.Add(() =>
                    {
                        dst.Add(new CandidateQuestion
                        {
                            Fingerprint = "param_override_anno",
                            ConceptId = cid,
                            QuizTag = "觀念活用題",
                            Difficulty = 2,
                            Priority = 5,
                            Question = "在子類別覆寫父類別方法時，加上 `@Override` 註解最重要的實務價值是什麼？",
                            CorrectOption = "讓編譯器檢查方法名稱與參數簽章是否確實對應父類別，拼錯字時立刻報錯而非默默變成新方法",
                            Distractors = new[]
                            {
                                "讓方法執行速度提升 2 倍",
                                "自動將 private 方法公開給外部呼叫",
                                "讓子類別不需呼叫父類別建構子"
                            },
                            Explanation = "`@Override` 是極佳的編譯期防呆護欄，可防止因為手誤拼錯方法名或參數型別導致多型失效。"
                        });
                    });
                    break;

                case "collections":
                    builders.Add(() =>
                    {
                        int n1 = rng.Next(1, 5);
                        dst.Add(new CandidateQuestion
                        {
                            Fingerprint = "param_coll_choice_" + n1,
                            ConceptId = cid,
                            QuizTag = "觀念活用題",
                            Difficulty = 2,
                            Priority = 6,
                            Question = "若需要依唯一學號（Key）以 O(1) 平均時間快速查詢學生姓名（Value），應優先選擇哪種 Java 集合？",
                            CorrectOption = "`HashMap<String, String>`（鍵值對雜湊表，平均查詢複雜度 O(1)）",
                            Distractors = new[]
                            {
                                "`ArrayList<String>`（每次需從頭線性掃描 O(n)）",
                                "`LinkedList<String>`（僅適合頭尾節點插入）",
                                "`HashSet<String>`（僅存單一不重複元素，無法對應 Value）"
                            },
                            Explanation = "`Map` 專為 Key → Value 映射查詢設計，其中 `HashMap` 透過雜湊桶達到平均 O(1) 查找效能。"
                        });
                    });
                    builders.Add(() =>
                    {
                        dst.Add(new CandidateQuestion
                        {
                            Fingerprint = "param_set_dedup_" + item,
                            ConceptId = cid,
                            QuizTag = "動態演算題",
                            Difficulty = 2,
                            Priority = 5,
                            Question = string.Format("依序把 `\"{0}\"`, `\"Java\"`, `\"{0}\"` 加入同一個 `HashSet<String>` 後，呼叫 `set.size()` 會回傳多少？", item),
                            CorrectOption = "2（`Set` 自動去除重複元素）",
                            Distractors = new[] { "3（保留所有加入的元素）", "1（只保留最後加入的一筆）", "0（HashSet 不能存字串）" },
                            Explanation = "`Set` 集合的核心特性就是元素唯一性，重複加入相同字串（依 `equals`/`hashCode` 判定）時會被自動忽略，故 size 為 2。"
                        });
                    });
                    builders.Add(() =>
                    {
                        dst.Add(new CandidateQuestion
                        {
                            Fingerprint = "param_list_of_immut",
                            ConceptId = cid,
                            QuizTag = "觀念活用題",
                            Difficulty = 2,
                            Priority = 5,
                            Question = "若想把 `List.of(\"A\", \"B\")` 轉為可後續 `.add(\"C\")` 的可變清單，正確寫法為何？",
                            CorrectOption = "`new ArrayList<>(List.of(\"A\", \"B\"))`",
                            Distractors = new[]
                            {
                                "`List.of(\"A\", \"B\").add(\"C\")`",
                                "`(ArrayList<String>) List.of(\"A\", \"B\")`",
                                "`List.of(\"A\", \"B\").set(2, \"C\")`"
                            },
                            Explanation = "`List.of(...)` 建立的是不可變清單；將其傳入 `new ArrayList<>(...)` 複製一份即可安心進行增刪修改。"
                        });
                    });
                    break;

                case "exceptions":
                    builders.Add(() =>
                    {
                        dst.Add(new CandidateQuestion
                        {
                            Fingerprint = "param_try_resources",
                            ConceptId = cid,
                            QuizTag = "觀念活用題",
                            Difficulty = 2,
                            Priority = 6,
                            Question = "Java 的 `try-with-resources`（如 `try (var br = new BufferedReader(...))`）最核心的好處是什麼？",
                            CorrectOption = "無論程式正常結束或中途拋出例外，JVM 都會自動呼叫 `AutoCloseable.close()` 釋放檔案／連線資源，避免資源洩漏",
                            Distractors = new[]
                            {
                                "自動忽略所有發生的例外，程式絕對不會出錯",
                                "讓讀取檔案的速度變快 100 倍",
                                "免除宣告 `catch` 或 `throws` 的任何需要"
                            },
                            Explanation = "`try-with-resources` 取代繁瑣且容易漏關的 `finally { close(); }` 樣板碼，確保 I/O 與資料庫連線安全關閉。"
                        });
                    });
                    builders.Add(() =>
                    {
                        dst.Add(new CandidateQuestion
                        {
                            Fingerprint = "param_finally_exec",
                            ConceptId = cid,
                            QuizTag = "觀念活用題",
                            Difficulty = 2,
                            Priority = 5,
                            Question = "在 `try { ... } catch (Exception e) { ... } finally { ... }` 結構中，`finally` 區塊何時會執行？",
                            CorrectOption = "無論 `try` 是否拋出例外（甚至區塊內有 `return`），離開結構前幾乎都會執行 `finally`",
                            Distractors = new[]
                            {
                                "只有在發生例外時才會執行",
                                "只有在完全沒有發生例外時才會執行",
                                "只有在 catch 失敗時才會執行"
                            },
                            Explanation = "`finally` 專為清理收尾邏輯設計，不論正常執行或進入 `catch` 都會觸發（除非呼叫 `System.exit()` 強行終止 JVM）。"
                        });
                    });
                    builders.Add(() =>
                    {
                        dst.Add(new CandidateQuestion
                        {
                            Fingerprint = "param_checked_unchecked",
                            ConceptId = cid,
                            QuizTag = "觀念活用題",
                            Difficulty = 2,
                            Priority = 5,
                            Question = "在 Java 例外階層中，`NullPointerException` 與 `IllegalArgumentException` 屬於哪一類例外？",
                            CorrectOption = "Unchecked Exception（繼承 `RuntimeException`，多為程式邏輯錯誤，編譯器不強制寫 `throws`）",
                            Distractors = new[]
                            {
                                "Checked Exception（編譯器強制每行都寫 try-catch）",
                                "硬體層級 `Error`（等同於 OutOfMemoryError）",
                                "Java 21 新增的編譯期語法警告"
                            },
                            Explanation = "`RuntimeException` 及其子類屬於 Unchecked Exception，通常應透過前置參數驗證或 `Optional` 從源頭預防。"
                        });
                    });
                    break;

                case "generics":
                    builders.Add(() =>
                    {
                        dst.Add(new CandidateQuestion
                        {
                            Fingerprint = "param_gen_safety_" + item,
                            ConceptId = cid,
                            QuizTag = "觀念活用題",
                            Difficulty = 2,
                            Priority = 6,
                            Question = string.Format("宣告 `List<{0}>` 而非原始型別 `List` 的最大好處是什麼？", item),
                            CorrectOption = string.Format("在編譯期就攔截放錯型別的錯誤，且取出 `{0}` 元素時免去手動強制轉型與 `ClassCastException` 風險", item),
                            Distractors = new[]
                            {
                                "允許同一個清單混放 `int`、`String` 與任何物件而不需檢查",
                                "讓元素直接存成基本型別而完全不建立物件",
                                "會自動把清單內容備份至雲端"
                            },
                            Explanation = "泛型（Generics）將型別檢查提前至編譯時期，大幅提升大型專案的型別安全與程式碼可讀性。"
                        });
                    });
                    builders.Add(() =>
                    {
                        dst.Add(new CandidateQuestion
                        {
                            Fingerprint = "param_gen_prim",
                            ConceptId = cid,
                            QuizTag = "觀念活用題",
                            Difficulty = 2,
                            Priority = 5,
                            Question = "在 Java 21 中，下列哪一個泛型集合宣告是**合法**的？",
                            CorrectOption = "`List<Integer> nums = new ArrayList<>();`（泛型型別參數必須為參考型別，使用包裝類別 `Integer`）",
                            Distractors = new[]
                            {
                                "`List<int> nums = new ArrayList<>();`",
                                "`Map<double, boolean> m = new HashMap<>();`",
                                "`Set<char> s = new HashSet<>();`"
                            },
                            Explanation = "Java 泛型基於型別抹除（Type Erasure），目前型別引數必須是參考型別（如 `Integer`、`Double`），不可直接使用 `int` 等基本型別。"
                        });
                    });
                    builders.Add(() =>
                    {
                        dst.Add(new CandidateQuestion
                        {
                            Fingerprint = "param_gen_bound",
                            ConceptId = cid,
                            QuizTag = "觀念活用題",
                            Difficulty = 3,
                            Priority = 5,
                            Question = "泛型上界宣告 `<T extends Number>` 代表型別參數 `T` 必須符合什麼條件？",
                            CorrectOption = "`T` 必須是 `Number` 本身或其子類別（如 `Integer`、`Double`），因此方法內可直接呼叫 `Number` 的方法",
                            Distractors = new[]
                            {
                                "`T` 不能是 `Integer` 或 `Double`",
                                "`T` 只能是 `String`",
                                "`T` 可以是任何沒有關係的類別，包含 `Object`"
                            },
                            Explanation = "有界型別參數 `<T extends Number>` 同時約束了可傳入的型別範圍，也讓編譯器允許在泛型方法內安全呼叫 `doubleValue()` 等方法。"
                        });
                    });
                    break;

                case "lambda_stream":
                    builders.Add(() =>
                    {
                        int n1 = rng.Next(2, 6);
                        int n2 = rng.Next(7, 12);
                        int n3 = rng.Next(13, 20);
                        int cut = 10;
                        int expectedCnt = (n1 > cut ? 1 : 0) + (n2 > cut ? 1 : 0) + (n3 > cut ? 1 : 0);
                        dst.Add(new CandidateQuestion
                        {
                            Fingerprint = "param_stream_cnt_" + n1 + "_" + n2 + "_" + n3,
                            ConceptId = cid,
                            QuizTag = "動態演算題",
                            Difficulty = 3,
                            Priority = 6,
                            Question = string.Format("執行 `List.of({0}, {1}, {2}).stream().filter(x -> x > 10).count()` 後，回傳結果為何？", n1, n2, n3),
                            CorrectOption = string.Format("{0}（僅保留嚴格大於 10 的元素並計數，原集合不變）", expectedCnt),
                            Distractors = new[]
                            {
                                string.Format("{0}", 3 - expectedCnt),
                                "3（filter 不會過濾元素）",
                                string.Format("{0}", n1 + n2 + n3)
                            },
                            Explanation = string.Format("清單 `[{0}, {1}, {2}]` 中嚴格大於 10 的元素共有 **{3}** 個，且 Stream 不會修改原始集合。", n1, n2, n3, expectedCnt)
                        });
                    });
                    builders.Add(() =>
                    {
                        dst.Add(new CandidateQuestion
                        {
                            Fingerprint = "param_stream_lazy",
                            ConceptId = cid,
                            QuizTag = "觀念活用題",
                            Difficulty = 3,
                            Priority = 5,
                            Question = "若只呼叫 `list.stream().filter(x -> x > 0).map(x -> x * 2)` 但沒有接上 `.toList()` 或 `.forEach(...)` 等終端操作，會發生什麼事？",
                            CorrectOption = "什麼都不會實際計算！Stream 中間操作（filter / map）採惰性求值（Lazy Evaluation），必須有終端操作才會啟動管線",
                            Distractors = new[]
                            {
                                "會立即把原清單每個元素乘以 2",
                                "會拋出 IllegalStateException",
                                "會自動把結果印在主控台"
                            },
                            Explanation = "Stream 分為中間操作（回傳新 Stream，惰性排程）與終端操作（如 `toList()`、`count()`、`reduce()`），直到遇見終端操作才真正遍歷資料。"
                        });
                    });
                    builders.Add(() =>
                    {
                        dst.Add(new CandidateQuestion
                        {
                            Fingerprint = "param_lambda_func_iface",
                            ConceptId = cid,
                            QuizTag = "觀念活用題",
                            Difficulty = 3,
                            Priority = 5,
                            Question = "Lambda 表達式（例如 `x -> x * 2`）可以指派給哪一種目標型別？",
                            CorrectOption = "函數式介面（Functional Interface，僅包含唯一一個抽象方法的介面，如 `Function`、`Predicate`、`Runnable`）",
                            Distractors = new[]
                            {
                                "任何帶有 5 個以上抽象方法的介面",
                                "任何 `final` 類別",
                                "僅限 `int` 與 `double` 基本型別"
                            },
                            Explanation = "Lambda 語法本質上是函數式介面的精簡實作，編譯器會依據介面唯一抽象方法的簽章自動推斷參數與回傳型別。"
                        });
                    });
                    break;

                case "optional_null":
                    builders.Add(() =>
                    {
                        dst.Add(new CandidateQuestion
                        {
                            Fingerprint = "param_opt_orelse_" + item,
                            ConceptId = cid,
                            QuizTag = "動態演算題",
                            Difficulty = 3,
                            Priority = 6,
                            Question = string.Format("執行 `Optional.<String>empty().map(String::toUpperCase).orElse(\"{0}\")` 的結果為何？", item),
                            CorrectOption = string.Format("\"{0}\"（空 Optional 會安全略過 map，最終由 orElse 提供預設值）", item),
                            Distractors = new[]
                            {
                                "拋出 NullPointerException",
                                "回傳 \"\"（空字串）",
                                "回傳 null"
                            },
                            Explanation = "當 `Optional` 為空時，`.map(...)` 會直接回傳 `Optional.empty()` 而不會呼叫方法參考，接著由 `.orElse(\"" + item + "\")` 安全傳回備援值。"
                        });
                    });
                    builders.Add(() =>
                    {
                        dst.Add(new CandidateQuestion
                        {
                            Fingerprint = "param_opt_of_vs_nullable",
                            ConceptId = cid,
                            QuizTag = "觀念活用題",
                            Difficulty = 3,
                            Priority = 5,
                            Question = "當變數 `raw` 有可能是 `null` 時，`Optional.of(raw)` 與 `Optional.ofNullable(raw)` 有何關鍵差異？",
                            CorrectOption = "`Optional.of(null)` 會立刻拋出 `NullPointerException`；不確定是否為 null 時應使用 `Optional.ofNullable(raw)`",
                            Distractors = new[]
                            {
                                "兩者行為 100% 相同，完全可以互換",
                                "`Optional.ofNullable(null)` 會拋出例外，而 `Optional.of(null)` 回傳空 Optional",
                                "`Optional.ofNullable` 會自動把 null 轉成空字串 \"\""
                            },
                            Explanation = "`Optional.of(...)` 斷言值絕對非空（適合提早抓錯）；面對外部輸入或資料庫查詢可能回傳 `null` 的情境，請務必使用 `Optional.ofNullable(...)`。"
                        });
                    });
                    builders.Add(() =>
                    {
                        dst.Add(new CandidateQuestion
                        {
                            Fingerprint = "param_opt_orelseget",
                            ConceptId = cid,
                            QuizTag = "觀念活用題",
                            Difficulty = 3,
                            Priority = 5,
                            Question = "若備援預設值需要耗時計算（例如查詢資料庫 `fetchDefault()`），應選擇 `.orElse(fetchDefault())` 還是 `.orElseGet(() -> fetchDefault())`？",
                            CorrectOption = "應選 `.orElseGet(...)`：只有在 Optional 為空時才會延遲執行 Supplier，避免有值時白白浪費昂貴運算",
                            Distractors = new[]
                            {
                                "應選 `.orElse(...)`，因為它不會先評估括號內的引數",
                                "兩者都不會呼叫 `fetchDefault()`",
                                "`.orElseGet` 只能回傳整數，不能回傳物件"
                            },
                            Explanation = "Java 呼叫方法前會先計算引數，因此 `.orElse(fetchDefault())` 即使 Optional 有值仍會先執行 `fetchDefault()`；改用 `.orElseGet(...)` 才能惰性求值。"
                        });
                    });
                    break;

                case "text_blocks":
                    builders.Add(() =>
                    {
                        dst.Add(new CandidateQuestion
                        {
                            Fingerprint = "param_tb_indent",
                            ConceptId = cid,
                            QuizTag = "觀念活用題",
                            Difficulty = 2,
                            Priority = 6,
                            Question = "在 Java Text Blocks（三引號 `\"\"\"`）中，編譯器如何決定要剝除多少左側共用的縮排空白？",
                            CorrectOption = "依據內容行與結尾 `\"\"\"` 之中最靠左的非空白位置自動剝除共同縮排，保留相對排版",
                            Distractors = new[]
                            {
                                "強制把每一行所有的空白字元全部刪光",
                                "完全保留程式碼中的所有縮排，導致每行前面都多出 12 個空白",
                                "結尾的 `\"\"\"` 必須貼齊第 1 欄否則無法編譯"
                            },
                            Explanation = "Text Blocks 具備智慧縮排剝除（Incidental White Space Stripping），調整結尾 `\"\"\"` 的水平位置即可精準控制整段文字的左邊界。"
                        });
                    });
                    builders.Add(() =>
                    {
                        dst.Add(new CandidateQuestion
                        {
                            Fingerprint = "param_tb_open_newline",
                            ConceptId = cid,
                            QuizTag = "觀念活用題",
                            Difficulty = 2,
                            Priority = 5,
                            Question = "關於 Text Blocks 開頭三引號 `\"\"\"` 的語法規則，何者正確？",
                            CorrectOption = "開頭 `\"\"\"` 後方必須立刻換行才能開始內容，不可把文字直接緊接在同一行",
                            Distractors = new[]
                            {
                                "可以寫成 `String s = \"\"\"Hello\"\"\";` 單行版本",
                                "Text Blocks 裡面不能包含任何雙引號 `\"`",
                                "Text Blocks 產生的型別是 `StringBuilder` 而非 `String`"
                            },
                            Explanation = "Text Blocks 規範開頭 `\"\"\"` 後需接換行字元，內部可直接自由使用雙引號 `\"`（極適合 JSON/SQL），且最終編譯結果就是標準 `java.lang.String`。"
                        });
                    });
                    builders.Add(() =>
                    {
                        dst.Add(new CandidateQuestion
                        {
                            Fingerprint = "param_tb_formatted",
                            ConceptId = cid,
                            QuizTag = "觀念活用題",
                            Difficulty = 2,
                            Priority = 5,
                            Question = "要在多行 Text Blocks 中安全填入動態變數（如 `\"name\": \"%s\"`），Java 15+/21 最推薦搭配哪個字串方法？",
                            CorrectOption = "在三引號結尾後直接串接 `.formatted(arg1, arg2)`",
                            Distractors = new[]
                            {
                                "使用 `String.concatAll()`",
                                "必須全部拆回 `+ \"\\n\" +` 串接",
                                "只能使用 `System.out.println` 才能代入參數"
                            },
                            Explanation = "Text Blocks 搭配 `.formatted(...)` 寫法乾淨直覺，免去手動轉義引號與反斜線換行符號。"
                        });
                    });
                    break;

                case "java21_record":
                    builders.Add(() =>
                    {
                        dst.Add(new CandidateQuestion
                        {
                            Fingerprint = "param_rec_auto_" + item,
                            ConceptId = cid,
                            QuizTag = "動態觀念題",
                            Difficulty = 3,
                            Priority = 6,
                            Question = string.Format("宣告一行 `record {0}(String id, int qty) {{}}` 後，Java 21 編譯器不會自動生成哪一項？", item),
                            CorrectOption = "修改欄位用的 `setId(...)` / `setQty(...)` 方法（record 天生不可變，沒有 setter）",
                            Distractors = new[]
                            {
                                "全參數標準建構子（Canonical Constructor）",
                                "依所有欄位值比較相等性的 `equals()` 與 `hashCode()`",
                                "可讀性良好的 `toString()` 與存取器 `id()` / `qty()`"
                            },
                            Explanation = "Java `record` 專為不可變資料載體設計，自動產生建構子、存取器、`equals`/`hashCode`/`toString`，但絕不產生 setter。"
                        });
                    });
                    builders.Add(() =>
                    {
                        dst.Add(new CandidateQuestion
                        {
                            Fingerprint = "param_rec_compact_" + item,
                            ConceptId = cid,
                            QuizTag = "動態觀念題",
                            Difficulty = 3,
                            Priority = 5,
                            Question = string.Format("想在 `record {0}(int qty)` 建立時驗證 `qty > 0`，Java 21 最精簡的寫法為何？", item),
                            CorrectOption = string.Format("使用精簡建構子（Compact Constructor）：`public {0} {{ if (qty <= 0) throw new IllegalArgumentException(); }}`", item),
                            Distractors = new[]
                            {
                                "record 不能進行任何參數驗證",
                                "必須把 record 改回一般 class 才能寫建構子",
                                "只能把驗證寫在 `toString()` 裡面"
                            },
                            Explanation = "精簡建構子省略重複的參數列表與 `this.qty = qty;`，讓驗證邏輯極致乾淨且編譯器會自動補齊欄位賦值。"
                        });
                    });
                    builders.Add(() =>
                    {
                        dst.Add(new CandidateQuestion
                        {
                            Fingerprint = "param_rec_inherit",
                            ConceptId = cid,
                            QuizTag = "觀念活用題",
                            Difficulty = 3,
                            Priority = 5,
                            Question = "關於 Java 21 `record` 的繼承與介面能力，下列何者正確？",
                            CorrectOption = "`record` 隱含為 `final`（不可被繼承，也不可 `extends` 其他類別），但可以 `implements` 一個或多個介面（含 `sealed interface`）",
                            Distractors = new[]
                            {
                                "`record` 可以自由 `extends` 任意抽象類別",
                                "`record` 既不能 `extends` 也不能 `implements` 任何介面",
                                "其他類別可以 `extends` 某個 `record` 並新增額外可變欄位"
                            },
                            Explanation = "所有 `record` 皆隱式繼承 `java.lang.Record` 且為 `final`，但非常適合 `implements sealed interface` 來打造代數資料型別（ADT）！"
                        });
                    });
                    break;

                case "java21_sealed":
                    builders.Add(() =>
                    {
                        dst.Add(new CandidateQuestion
                        {
                            Fingerprint = "param_sealed_submod",
                            ConceptId = cid,
                            QuizTag = "觀念活用題",
                            Difficulty = 3,
                            Priority = 6,
                            Question = "在 Java 21 中，任何直接繼承或實作 `sealed` 類別／介面的子類別，必須明確加上哪三種修飾詞之一？",
                            CorrectOption = "`final`、`sealed` 或 `non-sealed`（`record` 隱含 `final` 故自動符合）",
                            Distractors = new[]
                            {
                                "`static`、`volatile` 或 `transient`",
                                "`public`、`protected` 或 `private`",
                                "完全不需要任何修飾詞"
                            },
                            Explanation = "Java 規定每個 `permits` 子類別都必須明確表態是否繼續封閉（`final`/`sealed`）或重新開放繼承（`non-sealed`），確保繼承階層意圖清晰。"
                        });
                    });
                    builders.Add(() =>
                    {
                        dst.Add(new CandidateQuestion
                        {
                            Fingerprint = "param_sealed_switch_exhaustive",
                            ConceptId = cid,
                            QuizTag = "觀念活用題",
                            Difficulty = 3,
                            Priority = 5,
                            Question = "將 `sealed interface` 與 Java 21 `switch` 表達式搭配使用時，為何往往不需要寫 `default` 分支？",
                            CorrectOption = "只要所有 `permits` 子型別都已完整涵蓋，編譯器能證明窮舉完畢；未來若新增子型別，編譯器反而會主動提醒補上處理！",
                            Distractors = new[]
                            {
                                "因為 Java 21 已經廢除 `default` 關鍵字",
                                "因為漏掉的子型別會在執行期自動轉成 null",
                                "因為 `sealed` 只允許有一個子型別"
                            },
                            Explanation = "不依賴萬能 `default` 而讓編譯器驗證窮舉性，是 Java 21 領域建模（Data-Oriented Programming）極具價值的安全防線。"
                        });
                    });
                    builders.Add(() =>
                    {
                        dst.Add(new CandidateQuestion
                        {
                            Fingerprint = "param_sealed_vs_final",
                            ConceptId = cid,
                            QuizTag = "觀念活用題",
                            Difficulty = 3,
                            Priority = 5,
                            Question = "`final class` 與 `sealed class ... permits A, B` 的設計差異為何？",
                            CorrectOption = "`final` 完全禁止任何子類別；`sealed` 則提供「有限度開放」，僅允許白名單中的指定子類別繼承",
                            Distractors = new[]
                            {
                                "兩者完全相同，只是關鍵字拼法不同",
                                "`sealed` 允許全世界的任何 jar 檔自由繼承",
                                "`final` 只能用在介面，`sealed` 只能用在變數"
                            },
                            Explanation = "`sealed` 填補了「完全禁止繼承（`final`）」與「毫無限制繼承（一般 class）」之間的設計空白。"
                        });
                    });
                    break;

                case "java21_pattern_switch":
                    builders.Add(() =>
                    {
                        dst.Add(new CandidateQuestion
                        {
                            Fingerprint = "param_pswitch_null",
                            ConceptId = cid,
                            QuizTag = "觀念活用題",
                            Difficulty = 4,
                            Priority = 6,
                            Question = "在 Java 21 的 Pattern Matching `switch` 中，如何優雅處理傳入值為 `null` 的情境？",
                            CorrectOption = "直接撰寫 `case null -> ...`（甚至可合併寫成 `case null, default -> ...`），不再需要額外在外面包 `if (x == null)`",
                            Distractors = new[]
                            {
                                "Java 21 `switch` 遇到 `null` 會自動進入第一個 `case`",
                                "`case null` 在 Java 21 仍是語法錯誤",
                                "必須使用 `try-catch` 才能處理 `null`"
                            },
                            Explanation = "Java 21 正式支援 `case null`，讓空值處理與其他型別分流統一收斂在同一個 `switch` 表達式中。"
                        });
                    });
                    builders.Add(() =>
                    {
                        dst.Add(new CandidateQuestion
                        {
                            Fingerprint = "param_pswitch_dominance",
                            ConceptId = cid,
                            QuizTag = "觀念活用題",
                            Difficulty = 4,
                            Priority = 5,
                            Question = "在同一個 Java 21 `switch` 中，若把無條件的 `case Circle c -> ...` 寫在有守衛的 `case Circle c when c.radius() > 10 -> ...` **前面**，會發生什麼事？",
                            CorrectOption = "編譯錯誤（Pattern Dominance）：較寬鬆的分支會完全支配遮蔽後方的細部守衛分支，必須把更具體的 `when` 分支放在前面",
                            Distractors = new[]
                            {
                                "編譯器會自動幫你把兩個分支對調順序",
                                "兩個分支都會依序執行一次",
                                "只有當 radius <= 10 時才會執行第二個分支"
                            },
                            Explanation = "Java 21 編譯器具備模式支配檢查（Dominance Check），會防止永遠無法到達的死碼分支，請務必將帶 `when` 的細部條件置於通用型別之前。"
                        });
                    });
                    builders.Add(() =>
                    {
                        dst.Add(new CandidateQuestion
                        {
                            Fingerprint = "param_pswitch_deconstruct",
                            ConceptId = cid,
                            QuizTag = "觀念活用題",
                            Difficulty = 4,
                            Priority = 5,
                            Question = "Java 21 的 Record Patterns 寫法 `case Point(int x, int y) -> x + y;` 完成了哪兩件事？",
                            CorrectOption = "同時檢查物件是否為 `Point` 型別，並直接將內部元件解構綁定為區域變數 `x` 與 `y`",
                            Distractors = new[]
                            {
                                "建立一個全新的 `Point` 物件並覆寫原變數",
                                "將 `Point` 的所有欄位清空為 0",
                                "把 `x` 與 `y` 宣告為全域靜態欄位"
                            },
                            Explanation = "Record Patterns（JEP 440）與 Pattern Switch（JEP 441）結合後，連巢狀 Record 都能一行解構取值，程式碼簡潔無比。"
                        });
                    });
                    break;

                case "java21_sequenced":
                    builders.Add(() =>
                    {
                        dst.Add(new CandidateQuestion
                        {
                            Fingerprint = "param_seq_reversed_view",
                            ConceptId = cid,
                            QuizTag = "觀念活用題",
                            Difficulty = 3,
                            Priority = 6,
                            Question = "在 Java 21 中，呼叫 `var rev = list.reversed();` 回傳的反轉物件具有什麼特性？",
                            CorrectOption = "它是原集合的反轉檢視（Reverse-ordered View），不需整份拷貝記憶體，且對原集合或檢視的修改會即時互通",
                            Distractors = new[]
                            {
                                "會立刻把原 `list` 的內部元素永久原地反轉",
                                "會強制複製一份新的唯讀陣列，與原集合完全無關",
                                "只回傳最後一個元素而非集合"
                            },
                            Explanation = "`reversed()` 回傳的是輕量級 View（檢視），時間與空間成本皆為 O(1)，非常適合反向走訪或串接 Stream。"
                        });
                    });
                    builders.Add(() =>
                    {
                        dst.Add(new CandidateQuestion
                        {
                            Fingerprint = "param_seq_empty_ex",
                            ConceptId = cid,
                            QuizTag = "觀念活用題",
                            Difficulty = 3,
                            Priority = 5,
                            Question = "對一個**空集合** `new ArrayList<String>()` 呼叫 Java 21 的 `getFirst()` 或 `getLast()` 時，會發生什麼事？",
                            CorrectOption = "拋出 `NoSuchElementException`（建議搭配 `!list.isEmpty()` 檢查）",
                            Distractors = new[]
                            {
                                "靜靜回傳 `null`",
                                "回傳空字串 `\"\"`",
                                "自動新增一筆預設元素後回傳"
                            },
                            Explanation = "`SequencedCollection` 規範空集合呼叫 `getFirst()` / `getLast()` / `removeFirst()` / `removeLast()` 一致拋出 `NoSuchElementException`。"
                        });
                    });
                    builders.Add(() =>
                    {
                        dst.Add(new CandidateQuestion
                        {
                            Fingerprint = "param_seq_map",
                            ConceptId = cid,
                            QuizTag = "觀念活用題",
                            Difficulty = 3,
                            Priority = 5,
                            Question = "在 Java 21 中，哪一種 `Map` 實作支援 `SequencedMap` 的 `firstEntry()`、`lastEntry()` 與 `putFirst(...)`？",
                            CorrectOption = "`LinkedHashMap`（具明確插入／存取順序）",
                            Distractors = new[]
                            {
                                "`HashMap`（無固定迭代順序）",
                                "`WeakHashMap`",
                                "所有物件（包含 `String`）皆實作 `SequencedMap`"
                            },
                            Explanation = "`HashMap` 沒有定義元素順序因此不是 `SequencedMap`；具有明確順序的 `LinkedHashMap` 與 `TreeMap` 則支援 Java 21 `SequencedMap` API。"
                        });
                    });
                    break;

                case "java21_virtual_threads":
                    builders.Add(() =>
                    {
                        int tasks = rng.Next(2, 10) * 1000;
                        dst.Add(new CandidateQuestion
                        {
                            Fingerprint = "param_vt_io_" + tasks,
                            ConceptId = cid,
                            QuizTag = "動態情境題",
                            Difficulty = 4,
                            Priority = 6,
                            Question = string.Format("系統需同時發起 {0} 個等待外部 REST API 回應的 I/O 任務，為何 Java 21 Virtual Threads 表現遠勝傳統 Platform Threads？", tasks),
                            CorrectOption = "虛擬執行緒由 JVM 輕量排程，遇到 I/O 阻塞會自動卸載（unmount）釋放作業系統載體執行緒，佔用記憶體極小",
                            Distractors = new[]
                            {
                                "虛擬執行緒會把作業系統 CPU 核心數虛擬擴增成 10,000 顆",
                                "虛擬執行緒完全不使用任何記憶體",
                                "虛擬執行緒能自動跳過網路傳輸直接猜測 API 回應"
                            },
                            Explanation = "傳統作業系統執行緒每條約耗費 1MB Stack 且上限有限；Java 21 虛擬執行緒（JEP 444）專為大量阻塞型 I/O 併發打造，可輕鬆同時運行數萬甚至數十萬任務。"
                        });
                    });
                    builders.Add(() =>
                    {
                        dst.Add(new CandidateQuestion
                        {
                            Fingerprint = "param_vt_nopool",
                            ConceptId = cid,
                            QuizTag = "觀念活用題",
                            Difficulty = 4,
                            Priority = 5,
                            Question = "使用 Java 21 `Executors.newVirtualThreadPerTaskExecutor()` 時，為何官方建議「不要」對虛擬執行緒做執行緒池重用（Pooling）？",
                            CorrectOption = "虛擬執行緒建立與銷毀成本極低，最佳實務是「每個任務開一條新虛擬執行緒（Thread-per-task）」，用完即釋放",
                            Distractors = new[]
                            {
                                "因為虛擬執行緒最多只能執行 10 個任務就會鎖死",
                                "因為 `newVirtualThreadPerTaskExecutor()` 不支援 `try-with-resources`",
                                "因為虛擬執行緒不能執行 `Runnable` 或 `Callable`"
                            },
                            Explanation = "執行緒池是為了攤平昂貴 OS 執行緒的建立成本；虛擬執行緒廉價且輕量，應直接為每筆請求建立一條新虛擬執行緒，若要限流則改用 `Semaphore`。"
                        });
                    });
                    builders.Add(() =>
                    {
                        dst.Add(new CandidateQuestion
                        {
                            Fingerprint = "param_vt_cpu_bound",
                            ConceptId = cid,
                            QuizTag = "觀念活用題",
                            Difficulty = 4,
                            Priority = 5,
                            Question = "哪一種工作負載**不會**因為換成 Java 21 Virtual Threads 而獲得明顯加速？",
                            CorrectOption = "純粹吃滿 CPU 運算、幾乎沒有 I/O 等待的密集數學演算法（CPU-bound）",
                            Distractors = new[]
                            {
                                "同時呼叫數千個微服務 HTTP API",
                                "大量並發資料庫查詢等待回應",
                                "高併發聊天室／WebSocket 連線處理"
                            },
                            Explanation = "Virtual Threads 提升的是高併發 I/O 等待時的「吞吐量（Throughput）」，並不能突破實體 CPU 核心的純運算速度上限。"
                        });
                    });
                    break;

                default:
                    builders.Add(() =>
                    {
                        dst.Add(new CandidateQuestion
                        {
                            Fingerprint = "param_default_static_type",
                            ConceptId = cid,
                            QuizTag = "觀念活用題",
                            Difficulty = 1,
                            Priority = 4,
                            Question = "Java SE 21 作為強靜態型別語言，在大型軟體開發中帶來的最主要優勢為何？",
                            CorrectOption = "在編譯階段即提早攔截型別不符與拼寫錯誤，配合 IDE 重構與 Java 21 現代語法兼具安全與簡潔",
                            Distractors = new[]
                            {
                                "完全不需要宣告任何類別與方法即可執行",
                                "所有變數在執行期都能任意切換成不同型別",
                                "完全不會消耗任何 Heap 記憶體"
                            },
                            Explanation = "靜態強型別檢查能在上線前揪出大量低級型別錯誤，搭配 Java 21 `record` / `var` / `sealed` 更能兼顧開發效率與系統穩定度。"
                        });
                    });
                    break;
            }

            Shuffle(builders, rng);
            int take = Math.Min(desired, builders.Count);
            for (int i = 0; i < take; i++)
            {
                builders[i]();
            }
        }
    }
}
