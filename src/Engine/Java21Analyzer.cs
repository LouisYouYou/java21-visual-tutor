using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Java21VisualTutorWpf.Data;
using Java21VisualTutorWpf.Models;

namespace Java21VisualTutorWpf.Engine
{
    /// <summary>
    /// Core Java SE 21 Pedagogical Analyzer:
    /// Concept detection (18 skills), Java 21 highlights, Beginner pitfall detector,
    /// Flowchart builder, Stack/Heap step-by-step memory simulator, UML 2.5 suite orchestration &amp; Quiz generation.
    /// </summary>
    public static class Java21Analyzer
    {
        private static readonly Regex ReRecord = new Regex(@"^\s*(?:public\s+|private\s+|protected\s+|static\s+|final\s+)*record\s+(\w+)\s*\(([^)]*)\)(?:\s+implements\s+([^{]+))?", RegexOptions.Compiled);
        private static readonly Regex ReFor = new Regex(@"^\s*for\s*\(([^;]*);([^;]*);([^)]*)\)", RegexOptions.Compiled);
        private static readonly Regex ReIf = new Regex(@"^\s*(?:else\s+)?if\s*\((.+)\)", RegexOptions.Compiled);
        private static readonly Regex ReElse = new Regex(@"^\s*\}?\s*else\s*\{", RegexOptions.Compiled);
        private static readonly Regex RePrint = new Regex(@"System\.out\.(println|print|printf)\s*\((.*)\)\s*;", RegexOptions.Compiled);
        private static readonly Regex ReVarDecl = new Regex(@"^\s*(?:final\s+)?(var|String|int|long|double|float|boolean|char|byte|short|[A-Z][\w<>\[\], ?]*)\s+(\w+)\s*=\s*(.+);$", RegexOptions.Compiled);
        private static readonly Regex ReAssign = new Regex(@"^\s*([\w.]+)\s*(=|\+=|-=|\*=|/=)\s*(.+);$", RegexOptions.Compiled);
        private static readonly Regex ReListCall = new Regex(@"^\s*(\w+)\.(add|addFirst|addLast|remove|put)\s*\((.*)\)\s*;", RegexOptions.Compiled);

        private sealed class HeapRef
        {
            public string Id;
        }

        private sealed class SimHeapObj
        {
            public string Id;
            public string TypeName;
            public string Summary;
            public Dictionary<string, object> Fields;
            public List<object> Items;
        }

        private static Tuple<List<ConceptMeta>, List<HighlightItem>, List<PitfallItem>> DetectConceptsAndPitfalls(string code)
        {
            var foundIds = new List<string>();
            Action<string> add = cid =>
            {
                if (!foundIds.Contains(cid) && Java21Samples.ConceptMap.ContainsKey(cid))
                {
                    foundIds.Add(cid);
                }
            };

            if (Regex.IsMatch(code, @"\b(?:int|double|float|long|boolean|char|String)\s+\w+")) add("variables_types");
            if (Regex.IsMatch(code, @"\bvar\s+\w+\s*=")) add("var_inference");
            if (Regex.IsMatch(code, @"\bif\s*\(")) add("control_flow");
            if (Regex.IsMatch(code, @"\b(?:for|while)\s*\(")) add("loops");
            if (Regex.IsMatch(code, @"\b(?:void|int|double|String|boolean|List|Map|[A-Z]\w*)\s+\w+\s*\([^)]*\)\s*\{")) add("methods");
            if (Regex.IsMatch(code, @"\bclass\s+\w+") || Regex.IsMatch(code, @"\bnew\s+[A-Z]\w*\s*\(")) add("oop_classes");
            if (Regex.IsMatch(code, @"\b(?:extends|implements|interface)\b")) add("oop_inheritance");
            if (Regex.IsMatch(code, @"\b(?:List|ArrayList|Map|HashMap|Set|HashSet|Collections)\b")) add("collections");
            if (Regex.IsMatch(code, @"\b(?:try|catch|finally|throw|throws)\b")) add("exceptions");
            if (Regex.IsMatch(code, @"<[A-Z]\w*(?:,\s*[A-Z]\w*)*>")) add("generics");
            if (code.Contains("->") && (code.Contains(".stream()") || code.Contains("filter(") || code.Contains("map(") || code.Contains("forEach("))) add("lambda_stream");
            if (Regex.IsMatch(code, @"\bOptional\b")) add("optional_null");
            if (code.Contains("\"\"\"")) add("text_blocks");
            if (Regex.IsMatch(code, @"\brecord\s+\w+\s*\(")) add("java21_record");
            if (Regex.IsMatch(code, @"\bsealed\s+(?:class|interface)\b") || Regex.IsMatch(code, @"\bpermits\b")) add("java21_sealed");
            if (Regex.IsMatch(code, @"\bswitch\s*\([^)]+\)\s*\{") && (code.Contains("->") || Regex.IsMatch(code, @"\bcase\s+[A-Z]\w*"))) add("java21_pattern_switch");
            if (Regex.IsMatch(code, @"\.(?:getFirst|getLast|addFirst|addLast|removeFirst|removeLast|reversed)\s*\(")) add("java21_sequenced");
            if (Regex.IsMatch(code, @"(?:Thread\.ofVirtual|newVirtualThreadPerTaskExecutor|startVirtualThread)")) add("java21_virtual_threads");

            if (foundIds.Count == 0) add("variables_types");

            var concepts = foundIds.Select(id => Java21Samples.ConceptMap[id]).ToList();

            var highlights = new List<HighlightItem>();
            if (foundIds.Contains("java21_record"))
                highlights.Add(new HighlightItem { Badge = "Java 21 Record", Title = "不可變資料載體（零樣板程式碼）", Detail = "record 自動生成建構子、存取器、equals/hashCode/toString，所有欄位皆為 final 不可修改，非常適合 DTO 與領域值物件。" });
            if (foundIds.Contains("java21_sealed"))
                highlights.Add(new HighlightItem { Badge = "Java 21 Sealed", Title = "密封型別階層（編譯期窮舉安全）", Detail = "sealed + permits 鎖定只允許指定子型別實作，搭配 switch 時編譯器會幫你檢查是否漏掉任何一種情況！" });
            if (foundIds.Contains("java21_pattern_switch"))
                highlights.Add(new HighlightItem { Badge = "Java 21 Pattern Switch", Title = "模式比對與 Record 解構", Detail = "switch 可直接依物件真實型別分流、解構 Record 內部欄位（如 case Circle(double r)），並用 when 加上精準守衛條件。" });
            if (foundIds.Contains("java21_sequenced"))
                highlights.Add(new HighlightItem { Badge = "Java 21 Sequenced Collections", Title = "統一頭尾操作 API", Detail = "Java 21 新增 getFirst() / getLast() / reversed()，告別過去容易寫錯的 list.get(list.size() - 1)！" });
            if (foundIds.Contains("java21_virtual_threads"))
                highlights.Add(new HighlightItem { Badge = "Java 21 Virtual Threads", Title = "Project Loom 虛擬執行緒", Detail = "由 JVM 排程的超輕量執行緒，寫起來像傳統同步程式碼一樣簡單，卻能輕鬆撐起高併發網路與 I/O 任務。" });
            if (foundIds.Contains("text_blocks"))
                highlights.Add(new HighlightItem { Badge = "Modern Java", Title = "Text Blocks 三引號多行字串", Detail = "保留自然排版與換行，大幅提升 JSON、SQL 與報表模板可讀性。" });

            var pitfalls = new List<PitfallItem>();
            if (Regex.IsMatch(code, @"==\s*""[^""]*""|""[^""]*""\s*=="))
                pitfalls.Add(new PitfallItem { Severity = "warn", Title = "字串比較注意：避免使用 ==，建議改用 .equals()", Detail = "在 Java 中，== 比較的是 Stack 裡的記憶體參考位址而非文字內容；比較 String 內容應使用 Objects.equals(a, b) 或 \"常數\".equals(變數)。" });
            if (Regex.IsMatch(code, @"List\.of\([^)]*\)") && Regex.IsMatch(code, @"\.add\s*\("))
                pitfalls.Add(new PitfallItem { Severity = "warn", Title = "List.of(...) 建立的是不可變集合", Detail = "對 List.of(...) 回傳的清單呼叫 .add() 或 .remove() 會拋出 UnsupportedOperationException；若需修改請改用 new ArrayList<>(List.of(...))。" });
            if (Regex.IsMatch(code, @"catch\s*\([^)]+\)\s*\{\s*\}"))
                pitfalls.Add(new PitfallItem { Severity = "warn", Title = "偵測到空白的 catch 區塊", Detail = "吞掉例外會讓錯誤消失無蹤難以除錯，建議至少記錄日誌或重新拋出明確例外。" });
            if (Regex.IsMatch(code, @"\b\d+\s*/\s*\d+\b") && code.Contains("double"))
                pitfalls.Add(new PitfallItem { Severity = "tip", Title = "整數除法小叮嚀", Detail = "Java 中兩個整數相除（如 5 / 2）會無條件捨去小數得 2；若要保留小數請寫成 5.0 / 2。" });
            if (foundIds.Contains("java21_record"))
                pitfalls.Add(new PitfallItem { Severity = "tip", Title = "Record 存取器沒有 get 前綴", Detail = "Java record 的欄位讀取方法是 p.radius() 而非 p.getRadius()，且無法事後修改欄位值。" });

            return Tuple.Create(concepts, highlights, pitfalls);
        }

        private static SimpleClassDiagram ExtractClassDiagram(List<string> lines)
        {
            var diagram = new SimpleClassDiagram();
            SimpleClassEntity currentEntity = null;
            SimpleClassEntity pendingEntity = null;
            int braceDepth = 0;
            int entityDepth = 0;

            for (int i = 0; i < lines.Count; i++)
            {
                int idx = i + 1;
                string clean = Java21DeepExplainer.StripInlineComment(lines[i]);
                if (string.IsNullOrEmpty(clean)) continue;

                if (pendingEntity != null && clean.StartsWith("{"))
                {
                    braceDepth += Java21DeepExplainer.CountChar(clean, '{') - Java21DeepExplainer.CountChar(clean, '}');
                    currentEntity = pendingEntity;
                    entityDepth = braceDepth;
                    pendingEntity = null;
                    continue;
                }

                Match mr = ReRecord.Match(clean);
                if (mr.Success)
                {
                    string rname = mr.Groups[1].Value;
                    var rparams = mr.Groups[2].Value.Split(',').Select(p => p.Trim()).Where(p => p.Length > 0).ToList();
                    var impls = mr.Groups[3].Value.Split(',').Select(p => p.Trim()).Where(p => p.Length > 0).ToList();
                    var ent = new SimpleClassEntity
                    {
                        Name = rname,
                        Kind = "record",
                        LineNo = idx,
                        Fields = rparams,
                        Methods = rparams.Select(p => Java21DeepExplainer.SplitWords(p)).Where(w => w.Length >= 2).Select(w => w[w.Length - 1] + "()").ToList(),
                        Modifiers = new List<string> { "record", "final" }
                    };
                    diagram.Entities.Add(ent);
                    foreach (string imp in impls)
                    {
                        string cleanImp = Regex.Replace(imp, @"<.*>", "").Trim();
                        if (!string.IsNullOrEmpty(cleanImp))
                            diagram.Relations.Add(new SimpleClassRelation { From = rname, To = cleanImp, Kind = "implements" });
                    }
                    if (clean.Contains("{") && !clean.Contains("}"))
                    {
                        currentEntity = ent;
                        entityDepth = braceDepth + 1;
                    }
                    braceDepth += Java21DeepExplainer.CountChar(clean, '{') - Java21DeepExplainer.CountChar(clean, '}');
                    continue;
                }

                Match mc = Java21DeepExplainer.ReClass.Match(clean);
                if (mc.Success)
                {
                    string ckind = mc.Groups[2].Value;
                    string cname = mc.Groups[3].Value;
                    string ext = mc.Groups[4].Value.Trim();
                    string impl = mc.Groups[5].Value.Trim();
                    string permits = mc.Groups[6].Value.Trim();
                    var mods = Java21DeepExplainer.SplitWords(mc.Groups[1].Value).ToList();
                    mods.Add(ckind);

                    var ent = new SimpleClassEntity
                    {
                        Name = cname,
                        Kind = mods.Contains("sealed") ? ("sealed " + ckind) : ckind,
                        LineNo = idx,
                        Modifiers = mods
                    };
                    diagram.Entities.Add(ent);

                    if (!string.IsNullOrEmpty(ext))
                        foreach (string p in ext.Split(',')) { string pn = Regex.Replace(p, @"<.*>", "").Trim(); if (pn.Length > 0) diagram.Relations.Add(new SimpleClassRelation { From = cname, To = pn, Kind = "extends" }); }
                    if (!string.IsNullOrEmpty(impl))
                        foreach (string p in impl.Split(',')) { string pn = Regex.Replace(p, @"<.*>", "").Trim(); if (pn.Length > 0) diagram.Relations.Add(new SimpleClassRelation { From = cname, To = pn, Kind = "implements" }); }
                    if (!string.IsNullOrEmpty(permits))
                        foreach (string p in permits.Split(',')) { string pn = Regex.Replace(p, @"<.*>", "").Trim(); if (pn.Length > 0) diagram.Relations.Add(new SimpleClassRelation { From = cname, To = pn, Kind = "permits" }); }

                    if (clean.Contains("{"))
                    {
                        braceDepth += Java21DeepExplainer.CountChar(clean, '{') - Java21DeepExplainer.CountChar(clean, '}');
                        currentEntity = ent;
                        entityDepth = braceDepth;
                        if (braceDepth < entityDepth) currentEntity = null;
                    }
                    else if (Java21DeepExplainer.LineOpensBlock(clean, idx, lines))
                    {
                        pendingEntity = ent;
                    }
                    continue;
                }

                if (currentEntity != null && braceDepth == entityDepth)
                {
                    Match ctorM = Java21DeepExplainer.ReCtor.Match(clean);
                    if (ctorM.Success && ctorM.Groups[2].Value == currentEntity.Name && Java21DeepExplainer.LineOpensBlock(clean, idx, lines))
                    {
                        currentEntity.Methods.Add("«建構子» " + ctorM.Groups[2].Value + "(" + ctorM.Groups[3].Value.Trim() + ")");
                    }
                    else
                    {
                        Match mm = Java21DeepExplainer.ReMethod.Match(clean);
                        if (mm.Success && mm.Groups[3].Value != "if" && mm.Groups[3].Value != "for" && mm.Groups[3].Value != "while" && mm.Groups[3].Value != "switch" && mm.Groups[3].Value != "catch" && mm.Groups[3].Value != "try" && mm.Groups[3].Value != "synchronized" && Java21DeepExplainer.LineOpensBlock(clean, idx, lines))
                        {
                            currentEntity.Methods.Add(mm.Groups[3].Value + "(" + mm.Groups[4].Value.Trim() + ") : " + mm.Groups[2].Value.Trim());
                        }
                        else
                        {
                            Match fldM = Regex.Match(clean, @"^\s*(?:public|private|protected|static|final|\s)*([\w<>\[\]]+)\s+(\w+)\s*(?:=[^;]+)?;");
                            if (fldM.Success && fldM.Groups[1].Value != "return" && fldM.Groups[1].Value != "package" && fldM.Groups[1].Value != "import" && fldM.Groups[1].Value != "throw")
                            {
                                currentEntity.Fields.Add(fldM.Groups[1].Value + " " + fldM.Groups[2].Value);
                            }
                        }
                    }
                }

                braceDepth += Java21DeepExplainer.CountChar(clean, '{') - Java21DeepExplainer.CountChar(clean, '}');
                if (currentEntity != null && braceDepth < entityDepth) currentEntity = null;
            }

            return diagram;
        }

        private static Tuple<List<LineExplanation>, FlowchartData> ExplainLinesAndBuildFlowchart(List<string> lines)
        {
            var explanations = new List<LineExplanation>();
            var fc = new FlowchartData();
            fc.Nodes.Add(new FlowchartNode { Id = "n_start", LineNo = 1, Kind = "start", Label = "程式開始", Sublabel = "JVM 啟動進入點" });
            string lastNodeId = "n_start";
            int nodeSeq = 1;

            Func<int, string, string, string, string, string> addFcNode = (lineNo, kind, label, sublabel, edgeLabel) =>
            {
                string nid = "n_" + (nodeSeq++);
                fc.Nodes.Add(new FlowchartNode
                {
                    Id = nid,
                    LineNo = lineNo,
                    Kind = kind,
                    Label = Java21DeepExplainer.Trunc(label, 34),
                    Sublabel = Java21DeepExplainer.Trunc(sublabel, 46)
                });
                fc.Edges.Add(new FlowchartEdge { From = lastNodeId, To = nid, Label = edgeLabel ?? "", Kind = "normal" });
                lastNodeId = nid;
                return nid;
            };

            int braceDepth = 0;
            var classStack = new List<Tuple<string, int>>();
            string pendingClassName = null;
            bool inMainOrMethod = false;

            for (int i = 0; i < lines.Count; i++)
            {
                int lineNo = i + 1;
                string raw = lines[i];
                string clean = Java21DeepExplainer.StripInlineComment(raw);

                if (string.IsNullOrEmpty(clean) || clean == "{" || clean == "}" || clean == "};" || clean == ");" || clean == "});")
                {
                    braceDepth += Java21DeepExplainer.CountChar(clean, '{') - Java21DeepExplainer.CountChar(clean, '}');
                    if (pendingClassName != null && clean.Contains("{"))
                    {
                        classStack.Add(Tuple.Create(pendingClassName, braceDepth));
                        pendingClassName = null;
                    }
                    while (classStack.Count > 0 && braceDepth < classStack[classStack.Count - 1].Item2)
                        classStack.RemoveAt(classStack.Count - 1);
                    continue;
                }

                string enclosingClass = classStack.Count > 0 ? classStack[classStack.Count - 1].Item1 : null;
                bool inMemberScope = classStack.Count > 0 && braceDepth == classStack[classStack.Count - 1].Item2;

                var detail = Java21DeepExplainer.ExplainLineDeep(lineNo, raw, clean, enclosingClass, inMemberScope, lines);
                FlowchartSpec fcSpec = detail.InternalFlowchartSpec;
                detail.InternalFlowchartSpec = null;

                if (detail.Category == "method" || detail.Category == "constructor")
                {
                    inMainOrMethod = true;
                }

                if (detail.Category == "class")
                {
                    Match mc = Java21DeepExplainer.ReClass.Match(clean);
                    if (mc.Success)
                    {
                        if (clean.Contains("{"))
                        {
                            int newDepth = braceDepth + Java21DeepExplainer.CountChar(clean, '{') - Java21DeepExplainer.CountChar(clean, '}');
                            classStack.Add(Tuple.Create(mc.Groups[3].Value, newDepth));
                        }
                        else if (Java21DeepExplainer.LineOpensBlock(clean, lineNo, lines))
                        {
                            pendingClassName = mc.Groups[3].Value;
                        }
                    }
                }

                braceDepth += Java21DeepExplainer.CountChar(clean, '{') - Java21DeepExplainer.CountChar(clean, '}');
                while (classStack.Count > 0 && braceDepth < classStack[classStack.Count - 1].Item2)
                    classStack.RemoveAt(classStack.Count - 1);

                if (fcSpec != null && (inMainOrMethod || fcSpec.Kind == "type" || fcSpec.Kind == "method") && fc.Nodes.Count < 26)
                {
                    string nid = addFcNode(
                        lineNo,
                        string.IsNullOrEmpty(fcSpec.Kind) ? "process" : fcSpec.Kind,
                        string.IsNullOrEmpty(fcSpec.Label) ? Java21DeepExplainer.Trunc(clean, 32) : fcSpec.Label,
                        fcSpec.Sublabel ?? "",
                        fcSpec.EdgeLabel ?? "");
                    if (fcSpec.IsLoop)
                    {
                        fc.Edges.Add(new FlowchartEdge { From = nid, To = nid, Label = "重複下一圈", Kind = "loop" });
                    }
                }

                explanations.Add(detail);
            }

            fc.Nodes.Add(new FlowchartNode { Id = "n_end", LineNo = lines.Count, Kind = "end", Label = "程式結束", Sublabel = "釋放 Stack 記憶體" });
            fc.Edges.Add(new FlowchartEdge { From = lastNodeId, To = "n_end", Label = "", Kind = "normal" });

            for (int idx = 0; idx < fc.Nodes.Count; idx++)
            {
                fc.Nodes[idx].X = 245;
                fc.Nodes[idx].Y = 46 + idx * 84;
            }
            fc.Height = Math.Max(260, 100 + fc.Nodes.Count * 84);

            return Tuple.Create(explanations, fc);
        }

        private static string FormatSimValue(object val)
        {
            if (val == null) return "null";
            if (val is bool) return ((bool)val) ? "true" : "false";
            if (val is List<object>)
            {
                var list = (List<object>)val;
                return "[" + string.Join(", ", list.Select(x => FormatSimValue(x)).ToArray()) + "]";
            }
            if (val is double)
            {
                return ((double)val).ToString("0.##", CultureInfo.InvariantCulture);
            }
            return Convert.ToString(val, CultureInfo.InvariantCulture);
        }

        private static bool TryToDouble(object v, out double d)
        {
            if (v is int) { d = (int)v; return true; }
            if (v is long) { d = (long)v; return true; }
            if (v is double) { d = (double)v; return true; }
            if (v is float) { d = (float)v; return true; }
            d = 0;
            return false;
        }

        private static object EvalSimpleExpr(string expr, Dictionary<string, object> env, Dictionary<string, SimHeapObj> heap)
        {
            string s = (expr ?? "").Trim();
            if (string.IsNullOrEmpty(s)) return "";
            if (s == "true") return true;
            if (s == "false") return false;
            if (s == "null") return null;
            if (Regex.IsMatch(s, @"^""[^""]*""$")) return s.Substring(1, s.Length - 2);
            int iv;
            if (Regex.IsMatch(s, @"^-?\d+$") && int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out iv)) return iv;
            double dv;
            if (Regex.IsMatch(s, @"^-?\d+\.\d+$") && double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out dv)) return dv;

            // Object field lookup e.g. acc.balance
            if (Regex.IsMatch(s, @"^\w+\.\w+$"))
            {
                var parts = s.Split('.');
                object val;
                if (env.TryGetValue(parts[0], out val) && val is HeapRef)
                {
                    SimHeapObj hobj;
                    if (heap.TryGetValue(((HeapRef)val).Id, out hobj))
                    {
                        object fval;
                        if (hobj.Fields.TryGetValue(parts[1], out fval)) return fval;
                    }
                }
                return s;
            }

            // Sequenced collections: list.getFirst(), getLast(), reversed()
            Match mSeq = Regex.Match(s, @"^(\w+)\.(getFirst|getLast|reversed)\(\)$");
            if (mSeq.Success)
            {
                object v;
                if (env.TryGetValue(mSeq.Groups[1].Value, out v) && v is HeapRef)
                {
                    SimHeapObj hobj;
                    if (heap.TryGetValue(((HeapRef)v).Id, out hobj) && hobj.Items != null)
                    {
                        string op = mSeq.Groups[2].Value;
                        if (op == "getFirst") return hobj.Items.Count > 0 ? hobj.Items[0] : (object)"null";
                        if (op == "getLast") return hobj.Items.Count > 0 ? hobj.Items[hobj.Items.Count - 1] : (object)"null";
                        if (op == "reversed")
                        {
                            var rev = new List<object>(hobj.Items);
                            rev.Reverse();
                            return rev;
                        }
                    }
                }
            }

            // '+' String concat or arithmetic
            if (s.Contains("+") && !s.StartsWith("new "))
            {
                var parts = new List<string>();
                var cur = new StringBuilder();
                bool inQ = false;
                int depth = 0;
                for (int i = 0; i < s.Length; i++)
                {
                    char ch = s[i];
                    if (ch == '"') inQ = !inQ;
                    else if (!inQ)
                    {
                        if (ch == '(' || ch == '[') depth++;
                        else if (ch == ')' || ch == ']') depth--;
                        else if (ch == '+' && depth == 0)
                        {
                            parts.Add(cur.ToString().Trim());
                            cur.Clear();
                            continue;
                        }
                    }
                    cur.Append(ch);
                }
                if (cur.Length > 0) parts.Add(cur.ToString().Trim());
                if (parts.Count > 1)
                {
                    var evaled = parts.Select(p => EvalSimpleExpr(p, env, heap)).ToList();
                    if (evaled.Any(x => x is string || x is List<object>))
                    {
                        return string.Concat(evaled.Select(FormatSimValue).ToArray());
                    }
                    bool allInt = evaled.All(x => x is int);
                    if (allInt) return evaled.Sum(x => (int)x);
                    double sumD = 0;
                    bool allNum = true;
                    foreach (var x in evaled)
                    {
                        double dx;
                        if (TryToDouble(x, out dx)) sumD += dx;
                        else { allNum = false; break; }
                    }
                    if (allNum) return Math.Round(sumD, 2);
                    return string.Concat(evaled.Select(FormatSimValue).ToArray());
                }
            }

            // *, /, -
            if (!s.Contains("\"") && !s.StartsWith("new "))
            {
                char[] ops = new[] { '*', '/', '-' };
                foreach (char opSym in ops)
                {
                    int idx = s.IndexOf(opSym);
                    if (idx > 0)
                    {
                        object lhs = EvalSimpleExpr(s.Substring(0, idx), env, heap);
                        object rhs = EvalSimpleExpr(s.Substring(idx + 1), env, heap);
                        double dl, dr;
                        if (TryToDouble(lhs, out dl) && TryToDouble(rhs, out dr))
                        {
                            bool bothInt = (lhs is int) && (rhs is int);
                            if (opSym == '*') return bothInt ? (object)((int)lhs * (int)rhs) : Math.Round(dl * dr, 2);
                            if (opSym == '/') return dr == 0 ? (object)0 : (bothInt ? (object)((int)lhs / (int)rhs) : Math.Round(dl / dr, 2));
                            if (opSym == '-') return bothInt ? (object)((int)lhs - (int)rhs) : Math.Round(dl - dr, 2);
                        }
                    }
                }
            }

            // Variable lookup
            object envVal;
            if (env.TryGetValue(s, out envVal))
            {
                if (envVal is HeapRef)
                {
                    SimHeapObj hobj;
                    if (heap.TryGetValue(((HeapRef)envVal).Id, out hobj))
                    {
                        if (hobj.Items != null) return hobj.Items;
                        return hobj.Summary;
                    }
                }
                return envVal;
            }

            // Simple method call preview: describe(s1)
            Match mCall = Regex.Match(s, @"^(\w+)\(([^)]*)\)$");
            if (mCall.Success)
            {
                string argRaw = mCall.Groups[2].Value.Trim();
                object argVal = !string.IsNullOrEmpty(argRaw) ? EvalSimpleExpr(argRaw, env, heap) : "";
                return mCall.Groups[1].Value + "(" + FormatSimValue(argVal) + ")";
            }

            return s;
        }

        private static bool EvalCondition(string condTxt, Dictionary<string, object> env, Dictionary<string, SimHeapObj> heap)
        {
            string[] ops = new[] { ">=", "<=", "==", "!=", ">", "<" };
            foreach (string op in ops)
            {
                int idx = condTxt.IndexOf(op, StringComparison.Ordinal);
                if (idx >= 0)
                {
                    object lhs = EvalSimpleExpr(condTxt.Substring(0, idx), env, heap);
                    object rhs = EvalSimpleExpr(condTxt.Substring(idx + op.Length), env, heap);
                    double dl, dr;
                    if (TryToDouble(lhs, out dl) && TryToDouble(rhs, out dr))
                    {
                        if (op == ">=") return dl >= dr;
                        if (op == "<=") return dl <= dr;
                        if (op == "==") return Math.Abs(dl - dr) < 1e-9;
                        if (op == "!=") return Math.Abs(dl - dr) >= 1e-9;
                        if (op == ">") return dl > dr;
                        if (op == "<") return dl < dr;
                    }
                    string sl = FormatSimValue(lhs);
                    string sr = FormatSimValue(rhs);
                    if (op == "==") return sl == sr;
                    if (op == "!=") return sl != sr;
                    return true;
                }
            }
            return true;
        }

        private static List<ExecutionTraceStep> SimulateMemoryTrace(List<string> lines, SimpleClassDiagram classDiagram)
        {
            int startIdx = 0;
            for (int k = 0; k < lines.Count; k++)
            {
                if (Regex.IsMatch(lines[k], @"\bmain\s*\("))
                {
                    startIdx = k + 1;
                    break;
                }
            }

            var recordFieldsMap = new Dictionary<string, List<string>>();
            if (classDiagram != null)
            {
                foreach (var ent in classDiagram.Entities)
                {
                    var fnames = ent.Fields
                        .Select(f => Java21DeepExplainer.SplitWords(f))
                        .Where(w => w.Length > 0)
                        .Select(w => w[w.Length - 1])
                        .ToList();
                    recordFieldsMap[ent.Name] = fnames;
                }
            }

            var env = new Dictionary<string, object>();
            var envOrder = new List<string>();
            var varTypes = new Dictionary<string, string>();
            var heap = new Dictionary<string, SimHeapObj>();
            var heapOrder = new List<string>();
            var consoleOut = new List<string>();
            var trace = new List<ExecutionTraceStep>();
            int heapSeq = 1;

            Action<string, object> setEnv = (k, v) =>
            {
                if (!env.ContainsKey(k)) envOrder.Add(k);
                env[k] = v;
            };

            Func<string, string, Dictionary<string, object>, List<object>, string> allocHeap = (typeName, summary, fields, items) =>
            {
                string hid = string.Format(CultureInfo.InvariantCulture, "0x{0:X4}", 0x1000 + (heapSeq++) * 16);
                heap[hid] = new SimHeapObj
                {
                    Id = hid,
                    TypeName = typeName,
                    Summary = summary,
                    Fields = fields ?? new Dictionary<string, object>(),
                    Items = items
                };
                heapOrder.Add(hid);
                return hid;
            };

            Action<int, string, string, string> snapshot = (lineNo, codeLine, action, highlightHeapId) =>
            {
                if (trace.Count >= 36) return;
                var stackVars = new List<StackVariable>();
                foreach (string k in envOrder)
                {
                    object v = env[k];
                    string vt;
                    if (!varTypes.TryGetValue(k, out vt)) vt = v != null ? v.GetType().Name : "Object";
                    if (v is HeapRef)
                    {
                        string hid = ((HeapRef)v).Id;
                        stackVars.Add(new StackVariable { Name = k, Type = vt, Value = "→ " + hid, IsRef = true, HeapId = hid });
                    }
                    else
                    {
                        string disp = (v is string) ? ("\"" + v + "\"") : FormatSimValue(v);
                        stackVars.Add(new StackVariable { Name = k, Type = vt, Value = disp, IsRef = false, HeapId = null });
                    }
                }

                var heapList = new List<HeapObjectSnapshot>();
                foreach (string hid in heapOrder)
                {
                    var hobj = heap[hid];
                    var fcopy = new Dictionary<string, string>();
                    foreach (var kv in hobj.Fields) fcopy[kv.Key] = FormatSimValue(kv.Value);
                    heapList.Add(new HeapObjectSnapshot
                    {
                        Id = hid,
                        TypeName = hobj.TypeName,
                        Summary = hobj.Summary,
                        Fields = fcopy,
                        Items = hobj.Items != null ? hobj.Items.Select(FormatSimValue).ToList() : null,
                        Highlight = hid == highlightHeapId
                    });
                }

                trace.Add(new ExecutionTraceStep
                {
                    Step = trace.Count + 1,
                    LineNo = lineNo,
                    Code = codeLine.Trim(),
                    Action = action,
                    StackFrames = new List<StackFrameInfo> { new StackFrameInfo { Name = "main(String[] args)", Vars = stackVars } },
                    HeapObjects = heapList,
                    ConsoleOutput = new List<string>(consoleOut)
                });
            };

            Action<int, string> execSingle = (lineNo, clean) =>
            {
                Match mp = RePrint.Match(clean);
                if (mp.Success)
                {
                    object outVal = EvalSimpleExpr(mp.Groups[2].Value.Trim(), env, heap);
                    string sOut = FormatSimValue(outVal);
                    consoleOut.Add(sOut);
                    snapshot(lineNo, clean, "主控台輸出：" + sOut, null);
                    return;
                }

                Match ml = ReListCall.Match(clean);
                if (ml.Success)
                {
                    string cname = ml.Groups[1].Value;
                    string op = ml.Groups[2].Value;
                    string arg = ml.Groups[3].Value.Trim();
                    object rObj;
                    if (env.TryGetValue(cname, out rObj) && rObj is HeapRef)
                    {
                        string hid = ((HeapRef)rObj).Id;
                        SimHeapObj hobj;
                        if (heap.TryGetValue(hid, out hobj))
                        {
                            object val = EvalSimpleExpr(arg, env, heap);
                            if (hobj.Items == null) hobj.Items = new List<object>();
                            if (op == "addFirst") hobj.Items.Insert(0, val);
                            else hobj.Items.Add(val);
                            hobj.Summary = hobj.TypeName + " (" + hobj.Items.Count + " 筆元素)";
                            snapshot(lineNo, clean, "更新 Heap 集合 " + cname + "：加入 " + FormatSimValue(val), hid);
                        }
                    }
                    return;
                }

                Match mv = ReVarDecl.Match(clean);
                if (mv.Success)
                {
                    string vtype = mv.Groups[1].Value;
                    string vname = mv.Groups[2].Value;
                    string vexpr = mv.Groups[3].Value.Trim();

                    Match mListOf = Regex.Match(vexpr, @"^List\.of\(([^)]*)\)$");
                    if (mListOf.Success)
                    {
                        var elems = mListOf.Groups[1].Value.Split(',').Select(x => x.Trim()).Where(x => x.Length > 0).Select(x => EvalSimpleExpr(x, env, heap)).ToList();
                        string hid = allocHeap("ImmutableList", "List.of (" + elems.Count + " 筆)", null, elems);
                        setEnv(vname, new HeapRef { Id = hid });
                        varTypes[vname] = vtype == "var" ? "List" : vtype;
                        snapshot(lineNo, clean, "在 Heap 建立不可變清單並指派給 Stack 變數 " + vname, hid);
                        return;
                    }

                    Match mNew = Regex.Match(vexpr, @"^new\s+([\w<>]+)\s*\(([^)]*)\)$");
                    if (mNew.Success)
                    {
                        string clsName = Regex.Replace(mNew.Groups[1].Value, @"<.*>", "");
                        var rawArgs = mNew.Groups[2].Value.Split(',').Select(a => a.Trim()).Where(a => a.Length > 0).ToList();
                        var evalArgs = rawArgs.Select(a => EvalSimpleExpr(a, env, heap)).ToList();
                        string hid;
                        if (clsName.Contains("List") || clsName.Contains("Set"))
                        {
                            hid = allocHeap(clsName, clsName + " (0 筆元素)", null, new List<object>());
                        }
                        else
                        {
                            List<string> fnames;
                            if (!recordFieldsMap.TryGetValue(clsName, out fnames) || fnames.Count == 0)
                            {
                                fnames = Enumerable.Range(1, evalArgs.Count).Select(n => "arg" + n).ToList();
                            }
                            var fdict = new Dictionary<string, object>();
                            for (int idx = 0; idx < evalArgs.Count; idx++)
                            {
                                string fn = idx < fnames.Count ? fnames[idx] : ("field" + (idx + 1));
                                fdict[fn] = evalArgs[idx];
                            }
                            hid = allocHeap(clsName, clsName + " 物件實體", fdict, null);
                        }
                        setEnv(vname, new HeapRef { Id = hid });
                        varTypes[vname] = vtype == "var" ? clsName : vtype;
                        snapshot(lineNo, clean, "在 Heap 建立 " + clsName + " 實體 (" + hid + ")，Stack 變數 " + vname + " 指向它", hid);
                        return;
                    }

                    object val = EvalSimpleExpr(vexpr, env, heap);
                    if (val is List<object>)
                    {
                        var lst = (List<object>)val;
                        string hid = allocHeap("List", "List (" + lst.Count + " 筆)", null, lst);
                        setEnv(vname, new HeapRef { Id = hid });
                        varTypes[vname] = "List";
                        snapshot(lineNo, clean, "建立清單結果並存入 " + vname, hid);
                    }
                    else if (vtype == "String" || val is string)
                    {
                        string sval = FormatSimValue(val);
                        var fields = new Dictionary<string, object> { { "value", sval }, { "length", sval.Length } };
                        string hid = allocHeap("String", "\"" + sval + "\"", fields, null);
                        setEnv(vname, new HeapRef { Id = hid });
                        varTypes[vname] = "String";
                        snapshot(lineNo, clean, "在 Heap 字串池建立 \"" + sval + "\" 並由 " + vname + " 參考", hid);
                    }
                    else
                    {
                        setEnv(vname, val);
                        string inferred = (val is double) ? "double" : ((val is bool) ? "boolean" : "int");
                        varTypes[vname] = vtype == "var" ? inferred : vtype;
                        snapshot(lineNo, clean, "在 Stack 建立基本型別變數 " + vname + " = " + FormatSimValue(val), null);
                    }
                    return;
                }

                Match ma = ReAssign.Match(clean);
                if (ma.Success)
                {
                    string lhs = ma.Groups[1].Value;
                    string op = ma.Groups[2].Value;
                    string rhs = ma.Groups[3].Value.Trim();
                    object rval = EvalSimpleExpr(rhs, env, heap);
                    if (lhs.Contains("."))
                    {
                        var parts = lhs.Split(new[] { '.' }, 2);
                        object refObj;
                        if (env.TryGetValue(parts[0], out refObj) && refObj is HeapRef)
                        {
                            string hid = ((HeapRef)refObj).Id;
                            SimHeapObj hobj;
                            if (heap.TryGetValue(hid, out hobj))
                            {
                                hobj.Fields[parts[1]] = rval;
                                snapshot(lineNo, clean, "修改 Heap 物件 " + parts[0] + "." + parts[1] + " = " + FormatSimValue(rval), hid);
                                return;
                            }
                        }
                    }
                    else
                    {
                        object curV;
                        if (!env.TryGetValue(lhs, out curV)) curV = 0;
                        double d1, d2;
                        if (op == "+=" && TryToDouble(curV, out d1) && TryToDouble(rval, out d2))
                        {
                            rval = (curV is int && rval is int) ? (object)((int)curV + (int)rval) : Math.Round(d1 + d2, 2);
                        }
                        setEnv(lhs, rval);
                        snapshot(lineNo, clean, "更新 Stack 變數 " + lhs + " = " + FormatSimValue(rval), null);
                    }
                }
            };

            int i = startIdx;
            while (i < lines.Count && trace.Count < 34)
            {
                string raw = lines[i];
                string clean = Java21DeepExplainer.StripInlineComment(raw);
                int lineNo = i + 1;
                i++;
                if (string.IsNullOrEmpty(clean) || clean == "{" || clean == "}" || clean == "};") continue;

                Match mf = ReFor.Match(clean);
                if (mf.Success)
                {
                    string initS = mf.Groups[1].Value.Trim();
                    string condS = mf.Groups[2].Value.Trim();
                    var bodyLines = new List<Tuple<int, string>>();
                    int depth = Java21DeepExplainer.CountChar(clean, '{') - Java21DeepExplainer.CountChar(clean, '}');
                    while (i < lines.Count && depth > 0)
                    {
                        string bl = Java21DeepExplainer.StripInlineComment(lines[i]);
                        depth += Java21DeepExplainer.CountChar(bl, '{') - Java21DeepExplainer.CountChar(bl, '}');
                        if (depth > 0 && !string.IsNullOrEmpty(bl) && bl != "{" && bl != "}")
                        {
                            bodyLines.Add(Tuple.Create(i + 1, bl));
                        }
                        i++;
                    }

                    Match mInit = Regex.Match(initS, @"(?:int|var)\s+(\w+)\s*=\s*(\d+)");
                    Match mCond = Regex.Match(condS, @"(\w+)\s*(<=|<)\s*(\d+)");
                    if (mInit.Success && mCond.Success && mInit.Groups[1].Value == mCond.Groups[1].Value)
                    {
                        string loopVar = mInit.Groups[1].Value;
                        int startV = int.Parse(mInit.Groups[2].Value, CultureInfo.InvariantCulture);
                        int endV = int.Parse(mCond.Groups[3].Value, CultureInfo.InvariantCulture);
                        int limit = mCond.Groups[2].Value == "<=" ? endV : endV - 1;
                        varTypes[loopVar] = "int";
                        int maxIter = Math.Min(limit + 1, startV + 5);
                        for (int iterVal = startV; iterVal < maxIter; iterVal++)
                        {
                            setEnv(loopVar, iterVal);
                            snapshot(lineNo, clean, "進入迴圈第 " + iterVal + " 圈：" + loopVar + " = " + iterVal, null);
                            foreach (var bl in bodyLines) execSingle(bl.Item1, bl.Item2);
                        }
                    }
                    else
                    {
                        snapshot(lineNo, clean, "執行迴圈 (" + condS + ")", null);
                    }
                    continue;
                }

                Match mi = ReIf.Match(clean);
                if (mi.Success)
                {
                    string condTxt = mi.Groups[1].Value.Trim();
                    bool condResult = EvalCondition(condTxt, env, heap);
                    snapshot(lineNo, clean, "判斷條件 (" + condTxt + ") → " + (condResult ? "成立 (true)" : "不成立 (false)"), null);
                    var ifBody = new List<Tuple<int, string>>();
                    var elseBody = new List<Tuple<int, string>>();
                    int depth = Java21DeepExplainer.CountChar(clean, '{') - Java21DeepExplainer.CountChar(clean, '}');
                    while (i < lines.Count && depth > 0)
                    {
                        string bl = Java21DeepExplainer.StripInlineComment(lines[i]);
                        if (depth == 1 && ReElse.IsMatch(bl))
                        {
                            i++;
                            int edepth = 1;
                            while (i < lines.Count && edepth > 0)
                            {
                                string ebl = Java21DeepExplainer.StripInlineComment(lines[i]);
                                edepth += Java21DeepExplainer.CountChar(ebl, '{') - Java21DeepExplainer.CountChar(ebl, '}');
                                if (edepth > 0 && !string.IsNullOrEmpty(ebl) && ebl != "{" && ebl != "}")
                                {
                                    elseBody.Add(Tuple.Create(i + 1, ebl));
                                }
                                i++;
                            }
                            break;
                        }
                        depth += Java21DeepExplainer.CountChar(bl, '{') - Java21DeepExplainer.CountChar(bl, '}');
                        if (depth > 0 && !string.IsNullOrEmpty(bl) && bl != "{" && bl != "}")
                        {
                            ifBody.Add(Tuple.Create(i + 1, bl));
                        }
                        i++;
                    }
                    var chosen = condResult ? ifBody : elseBody;
                    foreach (var bl in chosen) execSingle(bl.Item1, bl.Item2);
                    continue;
                }

                execSingle(lineNo, clean);
            }

            if (trace.Count == 0)
            {
                snapshot(1, lines.Count > 0 ? lines[0] : "", "載入類別結構完成（請貼上含 main 方法的程式碼以檢視逐行記憶體變化）", null);
            }

            return trace;
        }

        private static List<QuizQuestion> GenerateTailoredQuiz(string code, List<ConceptMeta> concepts, List<ExecutionTraceStep> trace)
        {
            var cids = new HashSet<string>(concepts.Select(c => c.Id));
            var questions = new List<QuizQuestion>();

            Action<string, string, string[], int, string> addQ = (cid, q, opts, ans, exp) =>
            {
                ConceptMeta meta;
                Java21Samples.ConceptMap.TryGetValue(cid, out meta);
                questions.Add(new QuizQuestion
                {
                    ConceptId = cid,
                    ConceptName = meta != null ? meta.Name : cid,
                    Difficulty = meta != null ? meta.Level : 2,
                    Question = q,
                    Options = new List<string>(opts),
                    AnswerIndex = ans,
                    Explanation = exp,
                    Source = "dynamic"
                });
            };

            if (cids.Contains("java21_record"))
                addQ("java21_record", "在您剛貼上的 Java 21 `record` 宣告中，下列敘述何者正確？",
                    new[] { "record 欄位預設為 final（不可變），並自動產生建構子、equals、hashCode 與 toString", "record 可以隨時使用 setter 方法修改內部欄位值", "record 必須手動撰寫 getXxx() 方法才能讀取欄位", "record 無法實作任何 interface" }, 0,
                    "Java record 專為不可變資料載體設計，自動產生與欄位同名的存取器（如 radius()），並可直接 implements sealed interface！");

            if (cids.Contains("java21_pattern_switch"))
                addQ("java21_pattern_switch", "Java 21 的 Pattern Matching `switch` 搭配 `when` 關鍵字的主要作用是什麼？",
                    new[] { "當型別比對成功後，加上額外的布林守衛條件（Guard）進行細部過濾", "用來取代 try-catch 例外處理", "強制建立新的虛擬執行緒來執行分支", "讓 switch 可以自動執行迴圈" }, 0,
                    "`case Circle(double r) when r > 10 -> ...` 先比對型別並解構欄位 r，再以 when 檢查 r > 10 是否成立。");

            if (cids.Contains("java21_virtual_threads"))
                addQ("java21_virtual_threads", "Java 21 Virtual Threads（虛擬執行緒）最適合應用於哪一種情境？",
                    new[] { "大量高併發 I/O 等待任務（如呼叫 API、查詢資料庫、讀取網路）", "取代所有單純的 if-else 條件判斷", "將硬碟資料自動壓縮成 ZIP 檔案", "讓單一 CPU 核心的純數學運算速度變快 100 倍" }, 0,
                    "虛擬執行緒在遇到 I/O 阻塞時會自動卸載（unmount）釋放作業系統載體執行緒，因此能極低成本支撐數十萬併發連線。");

            if (cids.Contains("java21_sequenced"))
                addQ("java21_sequenced", "使用 Java 21 Sequenced Collections 的 `getLast()` 與 `reversed()` 有什麼好處？",
                    new[] { "以統一語意直覺存取頭尾與反轉檢視，避免手動計算 `size() - 1` 導致索引越界", "會把整個清單永久刪除只留最後一筆", "只能用在 int 陣列，不能用在 ArrayList", "會自動把字串全部轉成大寫" }, 0,
                    "Java 21 在 SequencedCollection 介面統一了 getFirst()、getLast()、addFirst()、reversed()，大幅減少 off-by-one 錯誤。");

            if (cids.Contains("oop_classes") && questions.Count < 3)
                addQ("oop_classes", "當程式執行 `new` 建立物件並存入區域變數時，Java 記憶體中發生了什麼事？",
                    new[] { "物件實體配置在 Heap 堆積區，而 Stack 堆疊區變數存放指向該物件的參考位址", "整個物件與所有欄位都只存在 CPU 快取中，不佔用記憶體", "物件實體存在 Stack，而變數名稱存在 Heap", "new 不會配置記憶體，直到呼叫 System.out.println 才建立" }, 0,
                    "理解 Stack（存區域變數與參考門牌）與 Heap（存真實物件實體）的分離，是搞懂 Java 參考傳遞與 GC 垃圾回收的核心！");

            if (cids.Contains("loops") && questions.Count < 3)
                addQ("loops", "在 `for (int i = 1; i <= 5; i++)` 迴圈中，迴圈主體總共會執行幾次？",
                    new[] { "5 次（i 依序為 1, 2, 3, 4, 5）", "4 次（只到 4 就停）", "6 次（包含 0 到 5）", "無限次" }, 0,
                    "起點為 1、條件為 <= 5、每次遞增 1，因此會執行 1, 2, 3, 4, 5 共 5 次。");

            if (cids.Contains("lambda_stream") && questions.Count < 3)
                addQ("lambda_stream", "在 Stream 管線（如 `.stream().filter(...).map(...).toList()`）執行後，原本的集合會被修改嗎？",
                    new[] { "不會，Stream 會產生新的轉換結果清單，原始集合維持不變", "會，原本清單內不符合條件的元素會被永久刪除", "會把原本的 List 轉成 int", "Stream 每次呼叫都會清空 JVM 記憶體" }, 0,
                    "Stream 強調無副作用（non-interference），透過 filter/map 建立新結果，讓程式更安全易讀。");

            if (questions.Count < 2)
            {
                var lastConsole = (trace != null && trace.Count > 0) ? trace[trace.Count - 1].ConsoleOutput : new List<string>();
                if (lastConsole.Count > 0)
                {
                    string expected = lastConsole[lastConsole.Count - 1];
                    addQ(concepts.Count > 0 ? concepts[0].Id : "variables_types",
                        "依照視覺化步進模擬，這段程式最後一行主控台輸出最接近下列何者？",
                        new[] { expected, "編譯失敗（SyntaxError）", "null", "沒有任何輸出" }, 0,
                        "從右側「Stack / Heap 步進模擬器」可逐步追蹤到最後輸出結果為：" + expected + "。");
                }
                else
                {
                    addQ("variables_types",
                        "Java SE 21 是強靜態型別語言，這對新手寫程式帶來什麼主要優點？",
                        new[] { "在執行前的編譯階段就能提早揪出型別拼錯與不相容錯誤", "不需要定義任何類別與方法就能執行", "所有變數都會自動變成字串", "程式執行前不會做任何檢查" }, 0,
                        "靜態型別檢查能在程式上線前就抓出大多數資料型別錯誤，配合 Java 21 的 var 與 record 更兼具簡潔與安全。");
                }
            }

            return questions.Take(3).ToList();
        }

        public static readonly string[] AutoCategories = new[]
        {
            "Java 21 現代特性",
            "Swing 桌面視窗 GUI",
            "例外處理與防禦設計",
            "資料結構與 Stream 管線",
            "物件導向與領域模型",
            "基礎語法與流程控制"
        };

        /// <summary>
        /// Automatically classifies any pasted Java source code into a clean pedagogical category
        /// so custom examples are automatically organized inside the Example Library &amp; Dashboard.
        /// </summary>
        public static string ClassifyCodeCategory(string code, List<ConceptMeta> concepts, SimpleClassDiagram classDiagram)
        {
            var cids = new HashSet<string>(concepts != null ? concepts.Select(c => c.Id) : new string[0]);
            string src = code ?? "";

            // 1. Java 21 flagship modern language features
            if (cids.Contains("java21_record") || cids.Contains("java21_sealed") ||
                cids.Contains("java21_pattern_switch") || cids.Contains("java21_sequenced") ||
                cids.Contains("java21_virtual_threads") || cids.Contains("text_blocks"))
            {
                return "Java 21 現代特性";
            }

            // 2. Swing / AWT Desktop GUI
            if (Regex.IsMatch(src, @"\b(?:JFrame|JPanel|JButton|JLabel|JOptionPane|SwingUtilities|javax\.swing)\b"))
            {
                return "Swing 桌面視窗 GUI";
            }

            // 3. Exception Handling & Defensive Optional Design
            if (cids.Contains("exceptions") || cids.Contains("optional_null"))
            {
                return "例外處理與防禦設計";
            }

            // 4. Collections, Generics & Stream/Lambda Pipelines
            if (cids.Contains("lambda_stream") || cids.Contains("collections") || cids.Contains("generics"))
            {
                return "資料結構與 Stream 管線";
            }

            // 5. Object-Oriented & Domain Class Modeling
            bool hasRichDomainClass = classDiagram != null && classDiagram.Entities != null &&
                classDiagram.Entities.Any(e => e.Fields.Count >= 1 || e.Methods.Count >= 2 || e.Kind == "interface");
            if (cids.Contains("oop_inheritance") || hasRichDomainClass)
            {
                return "物件導向與領域模型";
            }

            // 6. Core Basics & Control Flow
            return "基礎語法與流程控制";
        }

        public static AnalysisResult Analyze(string code, string titleHint = "")
        {
            string cleanedCode = (code ?? "").Trim('\r', '\n');
            if (string.IsNullOrWhiteSpace(cleanedCode))
            {
                throw new ArgumentException("請貼上一段 Java SE 21 程式碼再開始圖視化解析！");
            }

            var lines = cleanedCode.Replace("\r\n", "\n").Replace("\r", "\n").Split('\n').ToList();
            var cp = DetectConceptsAndPitfalls(cleanedCode);
            var concepts = cp.Item1;
            var highlights = cp.Item2;
            var pitfalls = cp.Item3;

            var classDiagram = ExtractClassDiagram(lines);
            var lineFc = ExplainLinesAndBuildFlowchart(lines);
            var lineExplanations = lineFc.Item1;
            var flowchart = lineFc.Item2;

            var codeSections = Java21DeepExplainer.BuildCodeSections(lines, lineExplanations, classDiagram);
            var umlSuite = Java21UmlEngine.BuildFullUmlSuite(lines, cleanedCode, lineExplanations);
            var executionTrace = SimulateMemoryTrace(lines, classDiagram);
            string autoCategory = ClassifyCodeCategory(cleanedCode, concepts, classDiagram);

            string inferredTitle = (titleHint ?? "").Trim();
            if (string.IsNullOrEmpty(inferredTitle))
            {
                inferredTitle = classDiagram.Entities.Count > 0
                    ? classDiagram.Entities[classDiagram.Entities.Count - 1].Name
                    : "Java 21 練習片段";
            }

            int maxLvl = concepts.Count > 0 ? concepts.Max(c => c.Level) : 1;
            string diffLabel = maxLvl == 1 ? "入門 Lv.1" : (maxLvl == 2 ? "基礎 Lv.2" : (maxLvl == 3 ? "中階 Lv.3" : "Java 21 進階 Lv.4"));
            string conceptNames = string.Join("、", concepts.Take(4).Select(c => c.Name).ToArray());
            int java21Cnt = concepts.Count(c => c.IsJava21);

            string overview =
                "這段 Java SE 21 程式碼（共 " + lines.Count + " 行，自動歸類為「" + autoCategory + "」）主要運用了「" + conceptNames + "」等 " + concepts.Count + " 個核心觀念"
                + (java21Cnt > 0 ? "，並包含 " + java21Cnt + " 項 Java 21 現代語法特性。" : "。")
                + " 系統已自動切分為 " + codeSections.Count + " 大邏輯段落深度解析、" + lineExplanations.Count + " 條逐行語法與記憶體拆解、"
                + flowchart.Nodes.Count + " 個執行流程圖節點與 " + executionTrace.Count + " 步 Stack/Heap 動畫。";

            var result = new AnalysisResult
            {
                Title = inferredTitle,
                LineCount = lines.Count,
                DifficultyLevel = maxLvl,
                DifficultyLabel = diffLabel,
                AutoCategory = autoCategory,
                PlainOverview = overview,
                Concepts = concepts,
                Java21Highlights = highlights,
                Pitfalls = pitfalls,
                CodeSections = codeSections,
                LineExplanations = lineExplanations,
                Flowchart = flowchart,
                ClassDiagram = classDiagram,
                Uml = umlSuite,
                ExecutionTrace = executionTrace
            };

            result.Quiz = Java21SmartQuizGenerator.GenerateSmartQuiz(cleanedCode, result, null, 3);
            return result;
        }
    }
}
