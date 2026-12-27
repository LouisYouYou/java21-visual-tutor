using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Java21VisualTutorWpf.Models;

namespace Java21VisualTutorWpf.Engine
{
    /// <summary>
    /// Comprehensive UML 2.5 Deep Modeling Engine for Java SE 21.
    /// Supports both K&amp;R and Allman brace styles, Entry-point/Swing/VirtualThread apps,
    /// AND Pure Domain Entity classes (e.g. com.MeetingQuote with derived '/' fields).
    /// Produces all 4 UML 2.5 diagrams: Class, Use Case, Sequence, Activity.
    /// </summary>
    public static class Java21UmlEngine
    {
        private static readonly HashSet<string> PrimitivesAndIgnored = new HashSet<string>
        {
            "byte", "short", "int", "long", "float", "double", "boolean", "char",
            "void", "var", "String", "Object", "Integer", "Double", "Boolean", "Long",
            "Exception", "RuntimeException", "Override", "System"
        };

        private sealed class MethodBlock
        {
            public string Kind;
            public string Name;
            public string Vis;
            public string[] Modifiers;
            public string ParamsRaw;
            public List<string> ParamNames;
            public string ReturnType;
            public int StartLine;
            public int EndLine;
            public int StartDepth;
            public bool Opened;
            public List<Tuple<int, string>> BodyLines;
        }

        private sealed class MutableUmlClass
        {
            public string Name;
            public string Package;
            public string Stereotype;
            public string Kind;
            public bool IsExternal;
            public bool IsAbstract;
            public int LineNo;
            public List<UmlAttributeItem> Attributes = new List<UmlAttributeItem>();
            public List<UmlOperationItem> Operations = new List<UmlOperationItem>();
            public string Summary;
            public HashSet<string> InstantiatedTypes = new HashSet<string>();
            public HashSet<string> CtorParamNames = new HashSet<string>();
            public HashSet<string> AssignedInMethods = new HashSet<string>();
            public List<string> Extends = new List<string>();
            public List<string> Implements = new List<string>();
            public List<string> Permits = new List<string>();
        }

        private sealed class PendingFragment
        {
            public string Kind;
            public string Guard;
            public int StartIdx;
            public int Depth;
            public bool Opened;
        }

        private static string VisSymbol(string[] mods)
        {
            if (mods.Contains("public")) return "+";
            if (mods.Contains("private")) return "-";
            if (mods.Contains("protected")) return "#";
            return "~";
        }

        private static string BaseType(string rawT)
        {
            string t = Regex.Replace(rawT ?? "", @"<.*>", "").Replace("[]", "").Trim();
            int dot = t.LastIndexOf('.');
            if (dot >= 0) t = t.Substring(dot + 1);
            return t;
        }

        private static string FormatParamsUml(string paramsStr)
        {
            if (string.IsNullOrWhiteSpace(paramsStr)) return "";
            var parts = new List<string>();
            foreach (string p in paramsStr.Split(','))
            {
                string[] toks = Java21DeepExplainer.SplitWords(p);
                if (toks.Length >= 2)
                {
                    string pname = toks[toks.Length - 1];
                    string ptype = string.Join(" ", toks.Take(toks.Length - 1).ToArray());
                    parts.Add(pname + ": " + ptype);
                }
                else if (toks.Length == 1)
                {
                    parts.Add(toks[0]);
                }
            }
            return string.Join(", ", parts.ToArray());
        }

        private static List<string> ExtractParamNames(string paramsStr)
        {
            var names = new List<string>();
            if (string.IsNullOrWhiteSpace(paramsStr)) return names;
            foreach (string p in paramsStr.Split(','))
            {
                string[] toks = Java21DeepExplainer.SplitWords(p);
                if (toks.Length >= 2) names.Add(toks[toks.Length - 1]);
            }
            return names;
        }

        private static bool IsControlKw(string s)
        {
            return s == "if" || s == "for" || s == "while" || s == "switch" || s == "catch" || s == "try" || s == "synchronized";
        }

        private static List<MethodBlock> ExtractMethodBlocks(List<string> lines, string targetClass)
        {
            var blocks = new List<MethodBlock>();
            int braceDepth = 0;
            int? classDepth = null;
            bool pendingClass = false;
            MethodBlock active = null;

            for (int i = 0; i < lines.Count; i++)
            {
                int lineNo = i + 1;
                string clean = Java21DeepExplainer.StripInlineComment(lines[i]);
                if (string.IsNullOrEmpty(clean)) continue;

                if (pendingClass && clean.StartsWith("{"))
                {
                    braceDepth += Java21DeepExplainer.CountChar(clean, '{') - Java21DeepExplainer.CountChar(clean, '}');
                    classDepth = braceDepth;
                    pendingClass = false;
                    continue;
                }

                Match mc = Java21DeepExplainer.ReClass.Match(clean);
                if (mc.Success && mc.Groups[3].Value == targetClass)
                {
                    if (clean.Contains("{"))
                    {
                        braceDepth += Java21DeepExplainer.CountChar(clean, '{') - Java21DeepExplainer.CountChar(clean, '}');
                        classDepth = braceDepth;
                    }
                    else if (Java21DeepExplainer.LineOpensBlock(clean, lineNo, lines))
                    {
                        pendingClass = true;
                    }
                    continue;
                }

                if (active != null)
                {
                    active.BodyLines.Add(Tuple.Create(lineNo, clean));
                    if (!active.Opened && clean.Contains("{")) active.Opened = true;
                    braceDepth += Java21DeepExplainer.CountChar(clean, '{') - Java21DeepExplainer.CountChar(clean, '}');
                    if (active.Opened && braceDepth <= active.StartDepth)
                    {
                        active.EndLine = lineNo;
                        blocks.Add(active);
                        active = null;
                    }
                    continue;
                }

                if (classDepth.HasValue && braceDepth == classDepth.Value)
                {
                    Match mCt = Java21DeepExplainer.ReCtor.Match(clean);
                    if (mCt.Success && mCt.Groups[2].Value == targetClass && Java21DeepExplainer.LineOpensBlock(clean, lineNo, lines))
                    {
                        string[] mods = Java21DeepExplainer.SplitWords(mCt.Groups[1].Value);
                        active = new MethodBlock
                        {
                            Kind = "constructor",
                            Name = targetClass,
                            Vis = VisSymbol(mods),
                            Modifiers = mods,
                            ParamsRaw = mCt.Groups[3].Value.Trim(),
                            ParamNames = ExtractParamNames(mCt.Groups[3].Value),
                            ReturnType = "",
                            StartLine = lineNo,
                            EndLine = lineNo,
                            StartDepth = braceDepth,
                            Opened = clean.Contains("{"),
                            BodyLines = new List<Tuple<int, string>> { Tuple.Create(lineNo, clean) }
                        };
                        braceDepth += Java21DeepExplainer.CountChar(clean, '{') - Java21DeepExplainer.CountChar(clean, '}');
                        if (active.Opened && braceDepth <= active.StartDepth)
                        {
                            blocks.Add(active);
                            active = null;
                        }
                        continue;
                    }

                    Match mMt = Java21DeepExplainer.ReMethod.Match(clean);
                    if (mMt.Success && !IsControlKw(mMt.Groups[3].Value) && !Java21DeepExplainer.JavaKeywordsNotTypes.Contains(mMt.Groups[2].Value.Trim()) && Java21DeepExplainer.LineOpensBlock(clean, lineNo, lines))
                    {
                        string[] mods = Java21DeepExplainer.SplitWords(mMt.Groups[1].Value);
                        active = new MethodBlock
                        {
                            Kind = "method",
                            Name = mMt.Groups[3].Value,
                            Vis = VisSymbol(mods),
                            Modifiers = mods,
                            ParamsRaw = mMt.Groups[4].Value.Trim(),
                            ParamNames = ExtractParamNames(mMt.Groups[4].Value),
                            ReturnType = mMt.Groups[2].Value.Trim(),
                            StartLine = lineNo,
                            EndLine = lineNo,
                            StartDepth = braceDepth,
                            Opened = clean.Contains("{"),
                            BodyLines = new List<Tuple<int, string>> { Tuple.Create(lineNo, clean) }
                        };
                        braceDepth += Java21DeepExplainer.CountChar(clean, '{') - Java21DeepExplainer.CountChar(clean, '}');
                        if (active.Opened && braceDepth <= active.StartDepth)
                        {
                            blocks.Add(active);
                            active = null;
                        }
                        continue;
                    }
                }

                braceDepth += Java21DeepExplainer.CountChar(clean, '{') - Java21DeepExplainer.CountChar(clean, '}');
                if (classDepth.HasValue && braceDepth < classDepth.Value) classDepth = null;
            }

            if (active != null)
            {
                active.EndLine = lines.Count;
                blocks.Add(active);
            }
            return blocks;
        }

        private static string ClassifyMethodRole(MethodBlock m)
        {
            if (m.Kind == "constructor") return "constructor";
            string name = m.Name;
            if (name == "main") return "main";
            var bodyNonBrace = m.BodyLines.Skip(1).Select(t => t.Item2).Where(c => c != "{" && c != "}").ToList();
            if (name.StartsWith("get") && name.Length > 3 && m.ParamNames.Count == 0 && bodyNonBrace.Count <= 2) return "getter";
            if (name.StartsWith("is") && name.Length > 2 && m.ReturnType == "boolean" && m.ParamNames.Count == 0 && bodyNonBrace.Count <= 2) return "getter";
            if (name.StartsWith("set") && name.Length > 3 && m.ParamNames.Count == 1) return "setter";
            if (name == "show" || name == "toString" || name == "print" || name == "display" || name == "format" || name == "summary" ||
                (m.ReturnType == "String" && m.BodyLines.Any(t => t.Item2.Contains("+"))))
                return "display";
            return "business";
        }

        // -------------------------------------------------------------------
        // 1. UML 2.5 Class Diagram
        // -------------------------------------------------------------------

        public static UmlClassDiagram BuildUmlClassDiagram(List<string> lines, string code)
        {
            string pkgName = "";
            for (int i = 0; i < Math.Min(12, lines.Count); i++)
            {
                Match mp = Java21DeepExplainer.RePackage.Match(Java21DeepExplainer.StripInlineComment(lines[i]));
                if (mp.Success)
                {
                    pkgName = mp.Groups[1].Value;
                    break;
                }
            }

            var classes = new List<MutableUmlClass>();
            var classByName = new Dictionary<string, MutableUmlClass>();
            var relations = new List<UmlClassRelation>();
            var relKeys = new HashSet<string>();

            Action<string, string, string, string, string, string> addRel = (src, dst, kind, label, multSrc, multDst) =>
            {
                if (string.IsNullOrEmpty(src) || string.IsNullOrEmpty(dst) || src == dst) return;
                string k = src + "|" + dst + "|" + kind;
                if (relKeys.Contains(k)) return;
                relKeys.Add(k);
                relations.Add(new UmlClassRelation { From = src, To = dst, Kind = kind, Label = label ?? "", MultFrom = multSrc ?? "", MultTo = multDst ?? "" });
            };

            Action<string, string> ensureExternal = (name, stereoHint) =>
            {
                if (classByName.ContainsKey(name) || PrimitivesAndIgnored.Contains(name) || !Regex.IsMatch(name, @"^[A-Z]\w*$")) return;
                Tuple<string, string> tk;
                string role = Java21DeepExplainer.TypeKnowledge.TryGetValue(name, out tk) ? tk.Item1 : "外部類別 / 元件";
                var ext = new MutableUmlClass
                {
                    Name = name,
                    Package = "",
                    Stereotype = stereoHint,
                    Kind = "external",
                    IsExternal = true,
                    IsAbstract = false,
                    LineNo = 1,
                    Summary = role
                };
                classes.Add(ext);
                classByName[name] = ext;
            };

            int braceDepth = 0;
            var classStack = new List<Tuple<MutableUmlClass, int>>();
            MutableUmlClass pendingClass = null;

            for (int i = 0; i < lines.Count; i++)
            {
                int lineNo = i + 1;
                string clean = Java21DeepExplainer.StripInlineComment(lines[i]);
                if (string.IsNullOrEmpty(clean)) continue;

                if (pendingClass != null && clean.StartsWith("{"))
                {
                    braceDepth += Java21DeepExplainer.CountChar(clean, '{') - Java21DeepExplainer.CountChar(clean, '}');
                    classStack.Add(Tuple.Create(pendingClass, braceDepth));
                    pendingClass = null;
                    continue;
                }

                Match mr = Java21DeepExplainer.ReRecord.Match(clean);
                if (mr.Success)
                {
                    string rname = mr.Groups[2].Value;
                    var rawParams = mr.Groups[3].Value.Split(',').Select(p => p.Trim()).Where(p => p.Length > 0).ToList();
                    var impls = mr.Groups[4].Value.Split(',').Select(x => x.Trim()).Where(x => x.Length > 0).Select(BaseType).ToList();

                    var cls = new MutableUmlClass
                    {
                        Name = rname,
                        Package = pkgName,
                        Stereotype = "record",
                        Kind = "record",
                        IsExternal = false,
                        IsAbstract = false,
                        LineNo = lineNo,
                        Summary = "Java 21 不可變資料載體（自動生成建構子與存取器）",
                        Implements = impls
                    };
                    cls.Operations.Add(new UmlOperationItem
                    {
                        Kind = "constructor", Vis = "+", Name = rname, LineNo = lineNo,
                        Display = "+ «constructor» " + rname + "(" + FormatParamsUml(mr.Groups[3].Value) + ")"
                    });
                    foreach (string p in rawParams)
                    {
                        string[] toks = Java21DeepExplainer.SplitWords(p);
                        if (toks.Length >= 2)
                        {
                            string ptype = string.Join(" ", toks.Take(toks.Length - 1).ToArray());
                            string pname = toks[toks.Length - 1];
                            cls.Attributes.Add(new UmlAttributeItem
                            {
                                Vis = "-", Name = pname, Type = ptype, BaseType = BaseType(ptype),
                                IsStatic = false, IsReadOnly = true, IsDerived = false, LineNo = lineNo,
                                Display = "- " + pname + " : " + ptype + " {readOnly}"
                            });
                            cls.Operations.Add(new UmlOperationItem
                            {
                                Kind = "getter", Vis = "+", Name = pname, LineNo = lineNo,
                                Display = "+ " + pname + "() : " + ptype
                            });
                        }
                    }
                    cls.Operations.Add(new UmlOperationItem
                    {
                        Kind = "business", Vis = "+", Name = "equals/hashCode/toString", LineNo = lineNo,
                        Display = "+ equals/hashCode/toString() {auto}"
                    });

                    classes.Add(cls);
                    classByName[rname] = cls;
                    if (clean.Contains("{") && !clean.Contains("}"))
                    {
                        int newD = braceDepth + Java21DeepExplainer.CountChar(clean, '{') - Java21DeepExplainer.CountChar(clean, '}');
                        classStack.Add(Tuple.Create(cls, newD));
                    }
                    else if (Java21DeepExplainer.LineOpensBlock(clean, lineNo, lines) && !clean.Contains("{"))
                    {
                        pendingClass = cls;
                    }
                    braceDepth += Java21DeepExplainer.CountChar(clean, '{') - Java21DeepExplainer.CountChar(clean, '}');
                    continue;
                }

                Match mc = Java21DeepExplainer.ReClass.Match(clean);
                if (mc.Success)
                {
                    string[] mods = Java21DeepExplainer.SplitWords(mc.Groups[1].Value);
                    string ckind = mc.Groups[2].Value;
                    string cname = mc.Groups[3].Value;
                    string ext = mc.Groups[4].Value.Trim();
                    string impl = mc.Groups[5].Value.Trim();
                    string permits = mc.Groups[6].Value.Trim();
                    bool isAbs = mods.Contains("abstract") || ckind == "interface";
                    string stereo = mods.Contains("sealed") ? ("sealed " + ckind) : (mods.Contains("abstract") ? ("abstract " + ckind) : ckind);

                    var cls = new MutableUmlClass
                    {
                        Name = cname,
                        Package = pkgName,
                        Stereotype = stereo,
                        Kind = stereo,
                        IsExternal = false,
                        IsAbstract = isAbs,
                        LineNo = lineNo,
                        Summary = !string.IsNullOrEmpty(ext) ? ("繼承自 " + ext)
                            : (mods.Contains("sealed") ? "密封型別階層根節點" : (!string.IsNullOrEmpty(pkgName) ? ("位於套件 " + pkgName + " 的 " + ckind + " 藍圖") : ("自訂 " + ckind + " 藍圖"))),
                        Extends = ext.Split(',').Select(x => x.Trim()).Where(x => x.Length > 0).Select(BaseType).ToList(),
                        Implements = impl.Split(',').Select(x => x.Trim()).Where(x => x.Length > 0).Select(BaseType).ToList(),
                        Permits = permits.Split(',').Select(x => x.Trim()).Where(x => x.Length > 0).Select(BaseType).ToList()
                    };
                    classes.Add(cls);
                    classByName[cname] = cls;

                    if (clean.Contains("{"))
                    {
                        int newD = braceDepth + Java21DeepExplainer.CountChar(clean, '{') - Java21DeepExplainer.CountChar(clean, '}');
                        classStack.Add(Tuple.Create(cls, newD));
                        braceDepth = newD;
                    }
                    else if (Java21DeepExplainer.LineOpensBlock(clean, lineNo, lines))
                    {
                        pendingClass = cls;
                    }
                    continue;
                }

                MutableUmlClass curCls = classStack.Count > 0 ? classStack[classStack.Count - 1].Item1 : null;
                bool inMemberScope = classStack.Count > 0 && braceDepth == classStack[classStack.Count - 1].Item2;

                if (curCls != null)
                {
                    foreach (Match mNew in Regex.Matches(clean, @"\bnew\s+([A-Z]\w*)"))
                    {
                        curCls.InstantiatedTypes.Add(mNew.Groups[1].Value);
                    }

                    if (!inMemberScope)
                    {
                        Match ma = Regex.Match(clean, @"^\s*(?:this\.)?(\w+)\s*=\s*(.+);$");
                        if (ma.Success) curCls.AssignedInMethods.Add(ma.Groups[1].Value);
                    }

                    if (inMemberScope)
                    {
                        Match mCt = Java21DeepExplainer.ReCtor.Match(clean);
                        if (mCt.Success && mCt.Groups[2].Value == curCls.Name && Java21DeepExplainer.LineOpensBlock(clean, lineNo, lines))
                        {
                            string[] mods = Java21DeepExplainer.SplitWords(mCt.Groups[1].Value);
                            string vis = VisSymbol(mods);
                            string pRaw = mCt.Groups[3].Value.Trim();
                            foreach (string pn in ExtractParamNames(pRaw)) curCls.CtorParamNames.Add(pn);
                            curCls.Operations.Add(new UmlOperationItem
                            {
                                Kind = "constructor", Vis = vis, Name = curCls.Name, LineNo = lineNo,
                                Display = vis + " «constructor» " + curCls.Name + "(" + FormatParamsUml(pRaw) + ")"
                            });
                        }
                        else
                        {
                            Match mMt = Java21DeepExplainer.ReMethod.Match(clean);
                            if (mMt.Success && !IsControlKw(mMt.Groups[3].Value) && !Java21DeepExplainer.JavaKeywordsNotTypes.Contains(mMt.Groups[2].Value.Trim()) && (Java21DeepExplainer.LineOpensBlock(clean, lineNo, lines) || clean.EndsWith(";")))
                            {
                                string[] mods = Java21DeepExplainer.SplitWords(mMt.Groups[1].Value);
                                string vis = VisSymbol(mods);
                                string retT = mMt.Groups[2].Value.Trim();
                                string mname = mMt.Groups[3].Value;
                                string pFmt = FormatParamsUml(mMt.Groups[4].Value);
                                string roleK = (mname.StartsWith("get") && string.IsNullOrEmpty(pFmt)) ? "getter" : (mname.StartsWith("set") ? "setter" : (mname == "main" ? "main" : "business"));
                                curCls.Operations.Add(new UmlOperationItem
                                {
                                    Kind = roleK, Vis = vis, Name = mname,
                                    IsStatic = mods.Contains("static"), IsAbstract = mods.Contains("abstract"), LineNo = lineNo,
                                    Display = vis + " " + mname + "(" + pFmt + ") : " + retT
                                });
                            }
                            else
                            {
                                Match mfInit = Java21DeepExplainer.ReFieldOrLocalInit.Match(clean);
                                Match mfNo = Java21DeepExplainer.ReFieldOrLocalNoInit.Match(clean);
                                Match mf = mfInit.Success ? mfInit : (mfNo.Success ? mfNo : null);
                                if (mf != null)
                                {
                                    string[] mods = Java21DeepExplainer.SplitWords(mf.Groups[1].Value);
                                    string ftype = mf.Groups[2].Value.Trim();
                                    string fname = mf.Groups[3].Value;
                                    string[] fWords = Java21DeepExplainer.SplitWords(ftype);
                                    if (fWords.Length > 0 && !Java21DeepExplainer.JavaKeywordsNotTypes.Contains(fWords[0]))
                                    {
                                        curCls.Attributes.Add(new UmlAttributeItem
                                        {
                                            Vis = VisSymbol(mods), Name = fname, Type = ftype, BaseType = BaseType(ftype),
                                            IsStatic = mods.Contains("static"), IsReadOnly = mods.Contains("final"),
                                            HasInlineInit = mfInit.Success, IsDerived = false, LineNo = lineNo, Display = ""
                                        });
                                    }
                                }
                            }
                        }
                    }
                }

                braceDepth += Java21DeepExplainer.CountChar(clean, '{') - Java21DeepExplainer.CountChar(clean, '}');
                while (classStack.Count > 0 && braceDepth < classStack[classStack.Count - 1].Item2)
                    classStack.RemoveAt(classStack.Count - 1);
            }

            // Post-pass: Detect Derived (`/`) attributes
            var declaredClasses = classes.Where(c => !c.IsExternal).ToList();
            foreach (var c in declaredClasses)
            {
                bool hasCtorParams = c.CtorParamNames.Count >= 2;
                foreach (var a in c.Attributes)
                {
                    if (string.IsNullOrEmpty(a.Display))
                    {
                        bool isDerived = hasCtorParams && !a.IsStatic && !a.IsReadOnly && !a.HasInlineInit
                            && !c.CtorParamNames.Contains(a.Name) && c.AssignedInMethods.Contains(a.Name);
                        a.IsDerived = isDerived;
                        string slash = isDerived ? "/" : "";
                        string roTag = a.IsReadOnly ? " {readOnly}" : "";
                        a.Display = a.Vis + " " + slash + a.Name + " : " + a.Type + roTag;
                    }
                }
            }

            // Wire the 6 standard UML Class Diagram relationships
            foreach (var c in declaredClasses)
            {
                string cname = c.Name;
                foreach (string p in c.Extends) { ensureExternal(p, "JDK / 外部父類別"); addRel(cname, p, "generalization", "extends (繼承)", "", ""); }
                foreach (string p in c.Implements) { ensureExternal(p, "JDK / 外部介面"); addRel(cname, p, "realization", "implements (實作)", "", ""); }
                foreach (string p in c.Permits) { addRel(cname, p, "permits", "«permits»", "", ""); }

                var ownedTargets = new HashSet<string>();
                foreach (var attr in c.Attributes)
                {
                    string bt = !string.IsNullOrEmpty(attr.BaseType) ? attr.BaseType : BaseType(attr.Type);
                    if (!string.IsNullOrEmpty(bt) && !PrimitivesAndIgnored.Contains(bt) && Regex.IsMatch(bt, @"^[A-Z]\w*$") && bt != cname)
                    {
                        ensureExternal(bt, bt.StartsWith("J") ? "Swing / JDK 元件" : "外部關聯類別");
                        ownedTargets.Add(bt);
                        if (c.InstantiatedTypes.Contains(bt)) addRel(cname, bt, "composition", attr.Name, "1", "1");
                        else if (c.CtorParamNames.Contains(attr.Name)) addRel(cname, bt, "aggregation", attr.Name, "1", "0..1");
                        else addRel(cname, bt, "association", attr.Name, "1", "0..1");
                    }
                }

                int depCount = 0;
                foreach (string instT in c.InstantiatedTypes.OrderBy(x => x))
                {
                    if (instT == cname || ownedTargets.Contains(instT) || PrimitivesAndIgnored.Contains(instT)) continue;
                    if (c.Extends.Contains(instT) || c.Implements.Contains(instT)) continue;
                    if (depCount >= 3 && !classByName.ContainsKey(instT)) continue;
                    ensureExternal(instT, instT.StartsWith("J") ? "Swing / JDK 元件" : "外部工具類別");
                    addRel(cname, instT, "dependency", "«create»", "", "");
                    depCount++;
                }

                foreach (string utilName in new[] { "EventQueue", "SwingUtilities", "JOptionPane", "Executors" })
                {
                    if (Regex.IsMatch(code, @"\b" + utilName + @"\.") && utilName != cname && classes.Count < 8)
                    {
                        ensureExternal(utilName, "JDK 工具類別");
                        addRel(cname, utilName, "dependency", "«use»", "", "");
                    }
                }
            }

            int totalAttrs = declaredClasses.Sum(c => c.Attributes.Count);
            int privAttrs = declaredClasses.Sum(c => c.Attributes.Count(a => a.Vis == "-"));
            int derivedAttrs = declaredClasses.Sum(c => c.Attributes.Count(a => a.IsDerived));
            int totalCtors = declaredClasses.Sum(c => c.Operations.Count(o => o.Kind == "constructor"));
            int totalMethods = declaredClasses.Sum(c => c.Operations.Count(o => o.Kind != "constructor"));
            int privMethods = declaredClasses.Sum(c => c.Operations.Count(o => o.Kind != "constructor" && o.Vis == "-"));
            int encapRatio = totalAttrs > 0 ? (int)Math.Round(((double)privAttrs / totalAttrs) * 100.0) : 100;

            var cleanClasses = classes.Select(c => new UmlClassInfo
            {
                Name = c.Name,
                Package = c.Package ?? "",
                Stereotype = c.Stereotype,
                Kind = c.Kind,
                IsExternal = c.IsExternal,
                IsAbstract = c.IsAbstract,
                LineNo = c.LineNo,
                Attributes = c.Attributes.Select(a => a.Display).ToList(),
                AttributeItems = c.Attributes,
                Operations = c.Operations.Select(o => o.Display).ToList(),
                OperationItems = c.Operations,
                Summary = c.Summary
            }).ToList();

            var relCounts = new Dictionary<string, int>();
            foreach (var r in relations)
            {
                int cnt;
                relCounts.TryGetValue(r.Kind, out cnt);
                relCounts[r.Kind] = cnt + 1;
            }

            var insights = new List<UmlInsight>
            {
                new UmlInsight
                {
                    Title = "三段式類別結構統計（名稱｜屬性｜方法）",
                    Detail = "共完整解析 **" + declaredClasses.Count + " 個自訂類別**（套件：`" + (!string.IsNullOrEmpty(pkgName) ? pkgName : "預設套件") + "`）、**"
                        + totalAttrs + " 個屬性欄位**（私有封裝率 **" + encapRatio + "%**"
                        + (derivedAttrs > 0 ? "，含 **" + derivedAttrs + " 個 `/` 推導計算屬性**" : "")
                        + "）、**" + totalCtors + " 個建構子** 與 **" + totalMethods + " 個方法**"
                        + (privMethods > 0 ? "（含 " + privMethods + " 個 `-` private 內部輔助方法）" : "") + "。"
                },
                new UmlInsight
                {
                    Title = "UML 類別圖知識骨幹：封裝層級與特殊標記",
                    Detail = "依循標準 UML 類別圖規範：**`+` Public（公有）**、**`-` Private（私有）**、**`#` Protected（保護）**、**`~` Package（同套件）**；屬性前加 **`/`** 代表由其他欄位推導計算而來的 **Derived 衍生屬性**；**底線**代表 `static` 靜態成員；**斜體**代表 `abstract` 抽象成員。"
                }
            };

            if (derivedAttrs > 0)
            {
                var dNames = declaredClasses.SelectMany(c => c.Attributes).Where(a => a.IsDerived).Select(a => a.Name).ToArray();
                insights.Add(new UmlInsight
                {
                    Title = "偵測到 " + derivedAttrs + " 個 `/` Derived 推導屬性（核心封裝設計）",
                    Detail = "欄位 `" + string.Join("`、`", dNames) + "` 並非直接由建構子傳入，而是由內部計價／運算方法自動推導計算產生，故以 UML 標準 `/` 符號標註，並僅提供 Getter 唯讀查詢（不開 Setter 避免破壞一致性）！"
                });
            }

            if (relCounts.Count > 0)
            {
                var relDesc = new List<string>();
                int v;
                if (relCounts.TryGetValue("generalization", out v)) relDesc.Add("繼承/泛化 ──▷（" + v + "）");
                if (relCounts.TryGetValue("realization", out v)) relDesc.Add("介面實作 - -▷（" + v + "）");
                if (relCounts.TryGetValue("composition", out v)) relDesc.Add("組合 ◆── 強擁有共存亡（" + v + "）");
                if (relCounts.TryGetValue("aggregation", out v)) relDesc.Add("聚合 ◇── 弱擁有獨立生命週期（" + v + "）");
                if (relCounts.TryGetValue("association", out v)) relDesc.Add("關聯 ──> 長期結構參考（" + v + "）");
                if (relCounts.TryGetValue("dependency", out v)) relDesc.Add("依賴 - - -> 短暫使用（" + v + "）");
                insights.Add(new UmlInsight
                {
                    Title = "六大關係解析（類別間繼承/實作 vs. 實體間組合/聚合/關聯/依賴）",
                    Detail = "本類別圖共識別出：" + string.Join("、", relDesc.ToArray()) + "。"
                });
            }
            else
            {
                insights.Add(new UmlInsight
                {
                    Title = "高內聚獨立領域類別（Standalone Domain Entity）",
                    Detail = "此類別未繼承外部框架亦無對外部自訂物件的強耦合（僅使用基本型別與 `String`），呈現「高內聚、零外部依賴」的純粹業務領域模型，非常容易進行單元測試與跨系統重用。"
                });
            }

            return new UmlClassDiagram
            {
                Package = pkgName,
                Classes = cleanClasses,
                Relations = relations,
                Insights = insights
            };
        }

        // -------------------------------------------------------------------
        // 2. UML 2.5 Use Case Diagram
        // -------------------------------------------------------------------

        public static UmlUseCaseDiagram BuildUmlUseCaseDiagram(List<string> lines, string code, UmlClassDiagram classUml, List<LineExplanation> lineExplanations)
        {
            var declared = classUml.Classes.Where(c => !c.IsExternal).ToList();
            var primaryCls = declared.Count > 0 ? declared[declared.Count - 1] : null;
            string sysName = primaryCls != null ? primaryCls.Name : "Java SE 21 系統";
            string pkgPrefix = !string.IsNullOrEmpty(classUml.Package) ? (classUml.Package + ".") : "";

            bool hasMain = Regex.IsMatch(code, @"\bstatic\s+void\s+main\s*\(");
            bool isSwing = code.Contains("JFrame") || code.Contains("JPanel") || code.Contains("JButton") || code.Contains("EventQueue") || code.Contains("JOptionPane");
            bool hasConsole = code.Contains("System.out.");
            bool hasTry = Regex.IsMatch(code, @"\btry\b");
            bool hasVt = code.Contains("VirtualThread") || code.Contains("ofVirtual");
            bool hasStream = code.Contains(".stream()");
            bool hasSwitch = Regex.IsMatch(code, @"\bswitch\s*\(");
            bool hasLoop = Regex.IsMatch(code, @"\b(?:for|while)\s*\(");
            bool hasEdt = code.Contains("invokeLater");

            var ucDiagram = new UmlUseCaseDiagram { SystemName = pkgPrefix + sysName + " 系統邊界" };

            Action<string, string, int, string, string, string, string> addUc = (uid, name, lineNo, actorLabel, precond, mainFlow, extFlow) =>
            {
                ucDiagram.UseCases.Add(new UmlUseCase { Id = uid, Name = name, LineNo = lineNo });
                ucDiagram.Specifications.Add(new UmlUseCaseSpec
                {
                    Id = uid, Name = name, Actor = actorLabel, LineNo = lineNo,
                    Precondition = precond, MainFlow = mainFlow, ExceptionFlow = extFlow
                });
            };

            if (!hasMain && !isSwing && primaryCls != null)
            {
                var blocks = ExtractMethodBlocks(lines, sysName);
                var ctors = blocks.Where(b => ClassifyMethodRole(b) == "constructor").ToList();
                var setters = blocks.Where(b => ClassifyMethodRole(b) == "setter").ToList();
                var getters = blocks.Where(b => ClassifyMethodRole(b) == "getter").ToList();
                var bizMethods = blocks.Where(b => ClassifyMethodRole(b) == "business").ToList();
                var dispMethods = blocks.Where(b => ClassifyMethodRole(b) == "display").ToList();

                ucDiagram.Actors.Add(new UmlActor { Id = "act_client", Name = "呼叫端系統\n(Client / UI)", Side = "left", Role = "主要參與者：建立 " + sysName + " 物件、修改條件、查詢明細與列印報表" });
                ucDiagram.Actors.Add(new UmlActor { Id = "act_engine", Name = "內部規則引擎\n(Domain Logic)", Side = "right", Role = "內部運算職責：執行費率計算、條件驗證與衍生欄位重算" });

                var allMethodNames = new HashSet<string>(blocks.Where(b => b.Kind == "method").Select(b => b.Name));
                var callsByBlock = new Dictionary<string, HashSet<string>>();
                foreach (var b in blocks)
                {
                    string key = b.Kind + ":" + b.Name + ":" + b.StartLine;
                    var called = new HashSet<string>();
                    string bodyTxt = string.Join("\n", b.BodyLines.Skip(1).Select(t => t.Item2).ToArray());
                    foreach (string mn in allMethodNames)
                    {
                        if (mn != b.Name && Regex.IsMatch(bodyTxt, @"\b" + Regex.Escape(mn) + @"\s*\("))
                            called.Add(mn);
                    }
                    callsByBlock[key] = called;
                }

                if (ctors.Count > 0)
                {
                    var c0 = ctors[0];
                    string ctorSigs = string.Join(" / ", ctors.Select(c => c.Name + "(" + c.ParamNames.Count + "參數)").ToArray());
                    addUc("uc_create", "建立 " + sysName + " 實例（" + ctors.Count + " 組建構子）", c0.StartLine, "呼叫端系統",
                        "呼叫端備妥初始建構參數",
                        "支援重載建構子（" + ctorSigs + "），設定核心欄位並自動觸發內部初始化與費用試算。",
                        "若採簡化版建構子則透過 this(...) 自動帶入預設參數後執行完整初始化。");
                    ucDiagram.Links.Add(new UmlUseCaseLink { From = "act_client", To = "uc_create", Kind = "association", Label = "" });
                }

                if (setters.Count > 0)
                {
                    string sNames = string.Join("、", setters.Select(s => s.Name).ToArray());
                    addUc("uc_setters", "修改與驗證欄位條件（" + setters.Count + " 個 Setter）", setters[0].StartLine, "呼叫端系統",
                        sysName + " 物件已建立完成",
                        "透過 " + sNames + " 更新輸入條件；每個 Setter 均內建防呆範圍檢核（if 條件通過才寫入並視需要自動重算衍生欄位）。",
                        "若傳入數值超出合法範圍（例如人數超過容量、時數非 1~12），系統安全忽略不修改以維持資料不變式。");
                    ucDiagram.Links.Add(new UmlUseCaseLink { From = "act_client", To = "uc_setters", Kind = "association", Label = "" });
                }

                var bizUcIds = new Dictionary<string, string>();
                foreach (var bm in bizMethods.Take(4))
                {
                    string uid = "uc_biz_" + bm.Name;
                    bizUcIds[bm.Name] = uid;
                    string bodyTxt = string.Join("\n", bm.BodyLines.Skip(1).Select(t => t.Item2).ToArray());
                    var hints = new List<string>();
                    if (bodyTxt.Contains("switch")) hints.Add("switch 多路規格分流");
                    if (bodyTxt.Contains("for(") || bodyTxt.Contains("for (")) hints.Add("for 迴圈分段累加");
                    if (bodyTxt.Contains("if(") || bodyTxt.Contains("if (")) hints.Add("if/else 折扣與規則判定");
                    string hintStr = hints.Count > 0 ? ("（含 " + string.Join("、", hints.ToArray()) + "）") : "";
                    string visLbl = bm.Vis == "-" ? "私有內部運算" : "公開核心計算";
                    addUc(uid, visLbl + "：" + bm.Name + "()", bm.StartLine, bm.Vis == "-" ? "內部規則引擎" : "呼叫端 / 內部引擎",
                        "物件必要狀態欄位已設定完成",
                        "執行 `" + bm.Name + "(" + FormatParamsUml(bm.ParamsRaw) + ") : " + bm.ReturnType + "`" + hintStr + "，負責核心領域規則運算並更新衍生欄位或回傳結果。",
                        "無（純記憶體決定性計算）。");
                    if (bm.Vis == "+")
                        ucDiagram.Links.Add(new UmlUseCaseLink { From = uid, To = "act_engine", Kind = "association", Label = "規則運算" });
                }

                foreach (var c in ctors)
                {
                    HashSet<string> called;
                    if (callsByBlock.TryGetValue("constructor:" + c.Name + ":" + c.StartLine, out called))
                    {
                        foreach (string mn in called)
                            if (bizUcIds.ContainsKey(mn))
                                ucDiagram.Links.Add(new UmlUseCaseLink { From = "uc_create", To = bizUcIds[mn], Kind = "include", Label = "«include»" });
                    }
                }
                foreach (var s in setters)
                {
                    HashSet<string> called;
                    if (callsByBlock.TryGetValue("method:" + s.Name + ":" + s.StartLine, out called))
                    {
                        foreach (string mn in called)
                            if (bizUcIds.ContainsKey(mn) && !ucDiagram.Links.Any(l => l.From == "uc_setters" && l.To == bizUcIds[mn]))
                                ucDiagram.Links.Add(new UmlUseCaseLink { From = "uc_setters", To = bizUcIds[mn], Kind = "include", Label = "«include»" });
                    }
                }
                foreach (var bm in bizMethods.Take(4))
                {
                    string srcUid = bizUcIds[bm.Name];
                    HashSet<string> called;
                    if (callsByBlock.TryGetValue("method:" + bm.Name + ":" + bm.StartLine, out called))
                    {
                        foreach (string mn in called)
                            if (bizUcIds.ContainsKey(mn))
                                ucDiagram.Links.Add(new UmlUseCaseLink { From = srcUid, To = bizUcIds[mn], Kind = "include", Label = "«include»" });
                    }
                }

                if (getters.Count > 0)
                {
                    string gPrev = string.Join("、", getters.Take(5).Select(g => g.Name).ToArray()) + (getters.Count > 5 ? "..." : "");
                    addUc("uc_getters", "查詢明細與衍生欄位（" + getters.Count + " 個 Getter）", getters[0].StartLine, "呼叫端系統",
                        sysName + " 已完成計算",
                        "提供唯讀讀取介面（" + gPrev + "），安全取得封裝欄位與計算後的租金、折扣、加價、設備費及總額。", "無。");
                    ucDiagram.Links.Add(new UmlUseCaseLink { From = "act_client", To = "uc_getters", Kind = "association", Label = "" });
                }

                if (dispMethods.Count > 0)
                {
                    var dm = dispMethods[0];
                    addUc("uc_show", "產出格式化明細報表：" + dm.Name + "()", dm.StartLine, "呼叫端系統",
                        sysName + " 已完成各項費用試算",
                        "呼叫 `" + dm.Name + "()` 組合多行人類可讀報價／明細字串回傳給前端介面或主控台列印。", "無。");
                    ucDiagram.Links.Add(new UmlUseCaseLink { From = "act_client", To = "uc_show", Kind = "association", Label = "" });
                    HashSet<string> called;
                    if (callsByBlock.TryGetValue("method:" + dm.Name + ":" + dm.StartLine, out called))
                    {
                        foreach (string mn in called)
                            if (bizUcIds.ContainsKey(mn))
                                ucDiagram.Links.Add(new UmlUseCaseLink { From = "uc_show", To = bizUcIds[mn], Kind = "include", Label = "«include»" });
                    }
                }

                ucDiagram.Insights.Add(new UmlInsight
                {
                    Title = "純領域模型（Domain Entity）使用案例切分：" + pkgPrefix + sysName,
                    Detail = "系統辨識本類別為「無 `main()` 的核心業務實體類別」，自動從 **" + ctors.Count + " 個建構子、" + setters.Count + " 個驗證 Setter、" + bizMethods.Count + " 個核心運算方法、" + getters.Count + " 個查詢 Getter 與 " + dispMethods.Count + " 個報表方法** 萃取出 " + ucDiagram.UseCases.Count + " 個高階使用案例。"
                });
                ucDiagram.Insights.Add(new UmlInsight
                {
                    Title = "真實呼叫鏈轉換為 «include» 依賴",
                    Detail = "凡是程式碼中 A 方法必定呼叫 B 方法（例如建構子與驗證 Setter 呼叫 `calculate()`、`calculate()` 呼叫 `roomFee()` 與 `calculateAdjustment()`、`show()` 呼叫 `total()`），皆自動繪製為標準 UML 2.5 虛線 `«include»` 箭頭。"
                });
                return ucDiagram;
            }

            // Case B: Entry-point / Swing / Concurrent App
            if (isSwing)
                ucDiagram.Actors.Add(new UmlActor { Id = "act_user", Name = "終端使用者\n(User)", Side = "left", Role = "主要參與者：操作視窗介面與點擊元件" });
            else
                ucDiagram.Actors.Add(new UmlActor { Id = "act_user", Name = "程式啟動者\n(User / CLI)", Side = "left", Role = "主要參與者：啟動 Java SE 21 程式並檢視執行結果" });

            if (hasEdt)
                ucDiagram.Actors.Add(new UmlActor { Id = "act_sys", Name = "Swing EDT\n事件執行緒", Side = "right", Role = "次要系統參與者：負責單執行緒安全繪製畫面與派發 UI 事件" });
            else if (hasVt)
                ucDiagram.Actors.Add(new UmlActor { Id = "act_sys", Name = "JVM Loom\n虛擬執行緒排程", Side = "right", Role = "次要系統參與者：高併發調度輕量級 Virtual Threads" });
            else if (hasConsole)
                ucDiagram.Actors.Add(new UmlActor { Id = "act_sys", Name = "標準主控台\n(System.out)", Side = "right", Role = "次要系統參與者：接收並呈現運算輸出結果" });

            var mainLe = lineExplanations.FirstOrDefault(x => x.Code.Contains("main("));
            int mainLn = mainLe != null ? mainLe.LineNo : 1;
            var ctorLe = lineExplanations.FirstOrDefault(x => x.Category == "constructor");
            int ctorLn = ctorLe != null ? ctorLe.LineNo : mainLn;
            var catchLe = lineExplanations.FirstOrDefault(x => x.Code.Contains("catch"));
            int catchLn = catchLe != null ? catchLe.LineNo : mainLn;

            if (isSwing)
            {
                addUc("uc_launch", "啟動 " + sysName + " 桌面視窗", mainLn, "終端使用者",
                    "本機已安裝 Java 執行環境（JRE/JDK 21）",
                    "透過 main() 呼叫 EventQueue.invokeLater() 將建立視窗任務派發至 EDT 執行緒，實體化主視窗並設為可見。",
                    "若初始化過程發生例外，由例外處理使用案例攔截並印出堆疊追蹤。");
                ucDiagram.Links.Add(new UmlUseCaseLink { From = "act_user", To = "uc_launch", Kind = "association", Label = "" });
                if (hasEdt) ucDiagram.Links.Add(new UmlUseCaseLink { From = "uc_launch", To = "act_sys", Kind = "association", Label = "排程執行" });

                addUc("uc_init_ui", "組裝主畫布 (contentPane) 與版面元件", ctorLn, "Swing EDT 事件執行緒",
                    "觸發主視窗建構子 new " + sysName + "()",
                    "設定視窗標題、關閉行為與座標尺寸，建立 JPanel 主面板與 EmptyBorder 邊距，掛載內容畫布並擺放子元件。",
                    "若 contentPane 未先 new 即呼叫方法將引發 NullPointerException。");
                ucDiagram.Links.Add(new UmlUseCaseLink { From = "uc_launch", To = "uc_init_ui", Kind = "include", Label = "«include»" });

                Match btnM = Regex.Match(code, @"new\s+JButton\s*\(\s*""([^""]+)""");
                if (btnM.Success || code.Contains("addActionListener"))
                {
                    string btnLbl = btnM.Success ? btnM.Groups[1].Value : "互動按鈕";
                    var btnLe = lineExplanations.FirstOrDefault(x => x.Code.Contains("addActionListener") || x.Code.Contains("JButton"));
                    int btnLn = btnLe != null ? btnLe.LineNo : ctorLn;
                    addUc("uc_interact", "點擊「" + btnLbl + "」觸發互動回應", btnLn, "終端使用者",
                        "主視窗已開啟並呈現在螢幕上",
                        "使用者點擊按鈕「" + btnLbl + "」，Swing EDT 觸發 ActionListener 回呼並執行互動動作。",
                        "若事件內含耗時阻塞運算可能造成 UI 短暫凍結。");
                    ucDiagram.Links.Add(new UmlUseCaseLink { From = "act_user", To = "uc_interact", Kind = "association", Label = "" });
                    if (hasEdt) ucDiagram.Links.Add(new UmlUseCaseLink { From = "uc_interact", To = "act_sys", Kind = "association", Label = "派發事件" });
                }

                if (code.Contains("EXIT_ON_CLOSE") || code.Contains("setDefaultCloseOperation"))
                {
                    var closeLe = lineExplanations.FirstOrDefault(x => x.Code.Contains("setDefaultCloseOperation"));
                    int closeLn = closeLe != null ? closeLe.LineNo : ctorLn;
                    addUc("uc_close", "關閉視窗並安全終止程式", closeLn, "終端使用者",
                        "應用程式視窗正在執行中",
                        "使用者按下視窗右上角關閉鈕，系統依 EXIT_ON_CLOSE 規則釋放視窗資源並結束 JVM。", "無。");
                    ucDiagram.Links.Add(new UmlUseCaseLink { From = "act_user", To = "uc_close", Kind = "association", Label = "" });
                }
            }
            else
            {
                addUc("uc_run", "執行 " + sysName + " 主流程", mainLn, "程式啟動者",
                    "JVM 啟動並進入 main(String[] args)",
                    "依序初始化所需物件與資料結構，驅動核心運算邏輯並產出執行結果。",
                    "遇到未預期錯誤時觸發例外處理或中止回報。");
                ucDiagram.Links.Add(new UmlUseCaseLink { From = "act_user", To = "uc_run", Kind = "association", Label = "" });

                var helperMethods = lineExplanations.Where(x => x.Category == "method" && !x.Code.Contains("main(") && !x.Code.Contains("run(")).Take(2).ToList();
                for (int idx = 0; idx < helperMethods.Count; idx++)
                {
                    var hm = helperMethods[idx];
                    Match mnM = Regex.Match(hm.Code, @"\b(\w+)\s*\(");
                    string mn = mnM.Success ? mnM.Groups[1].Value : ("method" + (idx + 1));
                    string uid = "uc_m_" + (idx + 1);
                    addUc(uid, hasSwitch ? ("執行模式比對分流：" + mn + "()") : ("執行封裝業務邏輯：" + mn + "()"), hm.LineNo, "系統內部呼叫",
                        "主流程傳入有效參數呼叫 " + mn + "()",
                        "依據輸入物件型別或數值條件進行計算／模式比對，並將結果回傳給主流程。",
                        "若參數型別不符或為 null，可能拋出對應執行期例外。");
                    ucDiagram.Links.Add(new UmlUseCaseLink { From = "uc_run", To = uid, Kind = "include", Label = "«include»" });
                }

                if (hasVt)
                {
                    var vtLe = lineExplanations.FirstOrDefault(x => x.Code.Contains("VirtualThread") || x.Code.Contains("submit"));
                    addUc("uc_vt", "併發派發 Java 21 虛擬執行緒任務", vtLe != null ? vtLe.LineNo : mainLn, "JVM Loom 排程器",
                        "try-with-resources 開啟虛擬執行緒池", "將多筆任務並行提交至 Virtual Threads 執行並自動關閉資源。", "任務中斷時自動釋放資源。");
                    ucDiagram.Links.Add(new UmlUseCaseLink { From = "uc_run", To = "uc_vt", Kind = "include", Label = "«include»" });
                    ucDiagram.Links.Add(new UmlUseCaseLink { From = "uc_vt", To = "act_sys", Kind = "association", Label = "輕量調度" });
                }
                else if (hasStream)
                {
                    var stLe = lineExplanations.FirstOrDefault(x => x.Code.Contains(".stream()"));
                    addUc("uc_stream", "Stream 流水線篩選與轉換資料", stLe != null ? stLe.LineNo : mainLn, "系統內部引擎",
                        "原始資料集合已建立完成", "透過 filter → map → toList 宣告式管線產出全新結果清單。", "空集合安全回傳空清單。");
                    ucDiagram.Links.Add(new UmlUseCaseLink { From = "uc_run", To = "uc_stream", Kind = "include", Label = "«include»" });
                }
                else if (hasLoop)
                {
                    var lpLe = lineExplanations.FirstOrDefault(x => x.Category == "loop");
                    addUc("uc_loop", "批次迴圈反覆演算與累積結果", lpLe != null ? lpLe.LineNo : mainLn, "系統內部引擎",
                        "初始變數與迴圈邊界設定完成", "依迴圈條件逐輪重複執行運算與累加直到終止。", "避免無窮迴圈。");
                    ucDiagram.Links.Add(new UmlUseCaseLink { From = "uc_run", To = "uc_loop", Kind = "include", Label = "«include»" });
                }

                if (hasConsole)
                {
                    var prLe = lineExplanations.FirstOrDefault(x => x.Code.Contains("System.out"));
                    addUc("uc_out", "輸出執行結果至主控台", prLe != null ? prLe.LineNo : mainLn, "標準主控台",
                        "核心計算已完成", "呼叫 System.out.println() 印出最終結果。", "無。");
                    ucDiagram.Links.Add(new UmlUseCaseLink { From = "uc_run", To = "uc_out", Kind = "include", Label = "«include»" });
                    if (ucDiagram.Actors.Any(a => a.Id == "act_sys"))
                        ucDiagram.Links.Add(new UmlUseCaseLink { From = "uc_out", To = "act_sys", Kind = "association", Label = "輸出" });
                }
            }

            if (hasTry)
            {
                string targetBase = ucDiagram.UseCases.Count > 0 ? ucDiagram.UseCases[0].Id : "uc_run";
                addUc("uc_err", "攔截例外並進行錯誤保護／紀錄", catchLn, "系統錯誤處理器",
                    "主流程執行期間拋出異常", "由 try-catch 或 try-with-resources 攔截異常並紀錄或釋放資源。", "條件觸發之擴充流程。");
                ucDiagram.Links.Add(new UmlUseCaseLink { From = "uc_err", To = targetBase, Kind = "extend", Label = "«extend»" });
            }

            ucDiagram.Insights.Add(new UmlInsight
            {
                Title = "系統邊界與參與者（Actor）分工",
                Detail = "使用案例圖以 **" + pkgPrefix + sysName + "** 劃定系統邊界：左側為主動發起需求的**主要參與者**，右側為協助排程或輸出的**次要系統參與者**，共識別出 **" + ucDiagram.UseCases.Count + " 個核心使用案例**。"
            });
            ucDiagram.Insights.Add(new UmlInsight
            {
                Title = "«include»（必要包含）與 «extend»（例外擴充）差異",
                Detail = "箭頭標示 `«include»` 代表每次執行主案例「必定會呼叫」的子功能；標示 `«extend»` 則代表只在特定條件（如發生例外進入 `catch`）時才插入的擴充流程。"
            });

            return ucDiagram;
        }

        // -------------------------------------------------------------------
        // 3. UML 2.5 Sequence Diagram
        // -------------------------------------------------------------------

        private static UmlSequenceDiagram BuildDomainEntitySequence(List<string> lines, string clsName)
        {
            var blocks = ExtractMethodBlocks(lines, clsName);
            var ctors = blocks.Where(b => b.Kind == "constructor").OrderBy(x => x.ParamNames.Count).ToList();
            var methodsByName = new Dictionary<string, MethodBlock>();
            foreach (var b in blocks.Where(b => b.Kind == "method"))
            {
                if (!methodsByName.ContainsKey(b.Name)) methodsByName[b.Name] = b;
            }
            var setters = blocks.Where(b => ClassifyMethodRole(b) == "setter").ToList();
            var dispMethods = blocks.Where(b => ClassifyMethodRole(b) == "display").ToList();

            var seq = new UmlSequenceDiagram();
            seq.Lifelines.Add(new UmlLifeline { Id = "ll_client", Label = "Client / 呼叫端", Stereotype = "«actor»" });
            seq.Lifelines.Add(new UmlLifeline { Id = "ll_obj", Label = "quote : " + clsName, Stereotype = "«entity instance»" });
            seq.Lifelines.Add(new UmlLifeline { Id = "ll_calc", Label = "內部計價 / 規則引擎", Stereotype = "«self operations»" });

            Func<string, string, string, string, int, string, int> addMsg = (src, dst, label, kind, lineNo, detail) =>
            {
                int idx = seq.Messages.Count;
                seq.Messages.Add(new UmlSequenceMessage
                {
                    Seq = idx + 1, From = src, To = dst,
                    Label = Java21DeepExplainer.Trunc(label, 48),
                    Kind = kind, LineNo = lineNo, Detail = detail
                });
                return idx;
            };

            Action<MethodBlock, HashSet<string>> traceMethodCalls = null;
            traceMethodCalls = (block, visited) =>
            {
                if (visited.Contains(block.Name) || seq.Messages.Count >= 22) return;
                visited.Add(block.Name);
                var bodyLines = block.BodyLines.Skip(1).ToList();

                var swItem = bodyLines.FirstOrDefault(t => Java21DeepExplainer.ReSwitch.IsMatch(t.Item2));
                var forItem = bodyLines.FirstOrDefault(t => Java21DeepExplainer.ReFor.IsMatch(t.Item2));
                var ifLines = bodyLines.Where(t => Java21DeepExplainer.ReIf.IsMatch(t.Item2)).ToList();

                if (swItem != null)
                {
                    Match msw = Java21DeepExplainer.ReSwitch.Match(swItem.Item2);
                    string swExpr = msw.Success ? msw.Groups[1].Value.Trim() : "條件";
                    var cases = bodyLines.Select(t => Java21DeepExplainer.ReCase.Match(t.Item2)).Where(m => m.Success).Select(m => m.Groups[1].Value.Trim()).ToList();
                    int sIdx = addMsg("ll_calc", "ll_calc", "switch(" + swExpr + ") 規格分流", "self", swItem.Item1,
                        "依 `" + swExpr + "` 比對分支（" + string.Join(" / ", cases.Take(4).ToArray()) + "），設定對應費率與容量欄位。");
                    seq.Fragments.Add(new UmlSequenceFragment { Kind = "alt", Guard = "switch (" + swExpr + "): " + string.Join(" | ", cases.Take(3).ToArray()), StartIdx = sIdx, EndIdx = sIdx });
                }

                if (forItem != null)
                {
                    Match mf = Java21DeepExplainer.ReFor.Match(forItem.Item2);
                    string loopGuard = mf.Success ? (mf.Groups[1].Value.Trim() + "; " + mf.Groups[2].Value.Trim()) : "迴圈區間";
                    int sIdx = addMsg("ll_calc", "ll_calc", "逐輪累積計算 (" + loopGuard + ")", "self", forItem.Item1,
                        "執行迴圈 `" + forItem.Item2 + "`，並於迴圈內依條件分段套用原價或折扣費率累加總和。");
                    seq.Fragments.Add(new UmlSequenceFragment { Kind = "loop", Guard = loopGuard, StartIdx = sIdx, EndIdx = sIdx });
                }
                else if (ifLines.Count > 0 && swItem == null)
                {
                    var guards = ifLines.Take(2).Select(t => Java21DeepExplainer.ReIf.Match(t.Item2).Groups[2].Value.Trim()).ToArray();
                    int sIdx = addMsg("ll_calc", "ll_calc", "套用規則條件計算", "self", ifLines[0].Item1,
                        "依條件分支 `" + string.Join(" / ", guards) + "` 計算折扣或加價等衍生欄位。");
                    seq.Fragments.Add(new UmlSequenceFragment { Kind = "alt", Guard = string.Join(" | ", guards), StartIdx = sIdx, EndIdx = sIdx });
                }

                foreach (var pair in bodyLines)
                {
                    int ln = pair.Item1;
                    string c = pair.Item2;
                    foreach (var kv in methodsByName)
                    {
                        string mn = kv.Key;
                        var targetB = kv.Value;
                        if (mn == block.Name) continue;
                        if (Regex.IsMatch(c, @"\b" + Regex.Escape(mn) + @"\s*\(") && !c.StartsWith("return "))
                        {
                            Match mArg = Regex.Match(c, @"\b" + Regex.Escape(mn) + @"\s*\(([^)]*)\)");
                            string argS = mArg.Success ? mArg.Groups[1].Value.Trim() : "";
                            addMsg("ll_obj", "ll_calc", mn + "(" + argS + ")", "sync", ln,
                                "呼叫同類別方法 `" + mn + "(" + argS + ")`（" + (targetB.Vis == "-" ? "private 內部方法" : "public 運算方法") + "）。");
                            traceMethodCalls(targetB, visited);
                            if (!string.IsNullOrEmpty(targetB.ReturnType) && targetB.ReturnType != "void")
                            {
                                addMsg("ll_calc", "ll_obj", "return " + targetB.ReturnType + " 計算結果", "reply", targetB.EndLine,
                                    "`" + mn + "()` 運算結束並回傳 `" + targetB.ReturnType + "` 結果寫入欄位。");
                            }
                        }
                    }
                }
            };

            if (ctors.Count > 0)
            {
                var firstC = ctors[0];
                string pPrev = string.Join(", ", firstC.ParamNames.Take(3).ToArray()) + (firstC.ParamNames.Count > 3 ? ", ..." : "");
                addMsg("ll_client", "ll_obj", "«create» new " + clsName + "(" + pPrev + ")", "create", firstC.StartLine,
                    "呼叫端建立 `" + clsName + "` 物件實體（先進入 " + firstC.ParamNames.Count + " 參數建構子）。");

                var delLine = firstC.BodyLines.Skip(1).FirstOrDefault(t => Java21DeepExplainer.ReSuperThis.IsMatch(t.Item2) && t.Item2.StartsWith("this("));
                var fullC = ctors[ctors.Count - 1];
                if (delLine != null && ctors.Count > 1)
                {
                    addMsg("ll_obj", "ll_obj", "this(..., default) 轉呼叫完整建構子", "self", delLine.Item1,
                        "重載建構子透過 `this(...)` 委派給 " + fullC.ParamNames.Count + " 參數完整建構子，避免初始化邏輯重複。");
                }

                foreach (var pair in fullC.BodyLines.Skip(1))
                {
                    foreach (var kv in methodsByName)
                    {
                        if (Regex.IsMatch(pair.Item2, @"\b" + Regex.Escape(kv.Key) + @"\s*\("))
                        {
                            addMsg("ll_obj", "ll_calc", kv.Key + "() 初始化試算", "sync", pair.Item1,
                                "建構子設定完初始欄位後自動呼叫 `" + kv.Key + "()` 計算所有 `/` 衍生屬性。");
                            traceMethodCalls(kv.Value, new HashSet<string>());
                        }
                    }
                }
                addMsg("ll_obj", "ll_client", "return " + clsName + " 實例 (已完成試算)", "reply", fullC.EndLine,
                    "`" + clsName + "` 建構與初次運算完成，回傳可用物件參考。");
            }

            var recalcSetters = setters.Where(s =>
            {
                string body = string.Join("\n", s.BodyLines.Skip(1).Select(t => t.Item2).ToArray());
                return methodsByName.Keys.Any(mn => Regex.IsMatch(body, @"\b" + Regex.Escape(mn) + @"\s*\("));
            }).ToList();
            var repSetter = recalcSetters.Count > 0 ? recalcSetters[0] : (setters.Count > 0 ? setters[0] : null);
            if (repSetter != null)
            {
                var ifMatch = repSetter.BodyLines.Skip(1).Select(t => Java21DeepExplainer.ReIf.Match(t.Item2)).FirstOrDefault(m => m.Success);
                string sIf = ifMatch != null ? ifMatch.Groups[2].Value.Trim() : "參數合法";
                int sIdx = addMsg("ll_client", "ll_obj", repSetter.Name + "(" + string.Join(", ", repSetter.ParamNames.ToArray()) + ")", "sync", repSetter.StartLine,
                    "呼叫端變更條件，由 Setter 執行驗證規則（共 " + setters.Count + " 個驗證 Setter）。");
                string repBody = string.Join("\n", repSetter.BodyLines.Skip(1).Select(t => t.Item2).ToArray());
                string calledRecalc = methodsByName.Keys.FirstOrDefault(mn => Regex.IsMatch(repBody, @"\b" + Regex.Escape(mn) + @"\s*\("));
                int eIdx = sIdx;
                if (!string.IsNullOrEmpty(calledRecalc))
                {
                    eIdx = addMsg("ll_obj", "ll_calc", calledRecalc + "() 條件變更自動重算", "sync", Math.Max(repSetter.StartLine, repSetter.EndLine - 1),
                        "驗證通過並更新欄位後立即重呼叫 `" + calledRecalc + "()` 確保所有費用同步一致。");
                }
                seq.Fragments.Add(new UmlSequenceFragment
                {
                    Kind = "opt",
                    Guard = "驗證通過 [" + Java21DeepExplainer.Trunc(sIf, 32) + (sIf.Length > 32 ? "..." : "") + "]",
                    StartIdx = sIdx,
                    EndIdx = eIdx
                });
            }

            if (dispMethods.Count > 0)
            {
                var dm = dispMethods[0];
                addMsg("ll_client", "ll_obj", dm.Name + "() 取得明細報表", "sync", dm.StartLine, "呼叫端請求格式化報表輸出 `" + dm.Name + "()`。");
                string dmBody = string.Join("\n", dm.BodyLines.Skip(1).Select(t => t.Item2).ToArray());
                foreach (var kv in methodsByName)
                {
                    if (kv.Key != dm.Name && Regex.IsMatch(dmBody, @"\b" + Regex.Escape(kv.Key) + @"\s*\("))
                    {
                        addMsg("ll_obj", "ll_calc", kv.Key + "() 彙總最終金額", "sync", Math.Max(dm.StartLine, dm.EndLine - 1), "組裝報表時呼叫 `" + kv.Key + "()` 彙總應付金額。");
                        addMsg("ll_calc", "ll_obj", "return " + kv.Value.ReturnType + " 總額", "reply", kv.Value.EndLine, "回傳最終彙總數值。");
                    }
                }
                addMsg("ll_obj", "ll_client", "return 格式化報表字串", "reply", dm.EndLine, "將完整報價單文字回傳給呼叫端顯示。");
            }

            seq.Insights.Add(new UmlInsight
            {
                Title = "領域物件完整生命週期循序圖（Client → " + clsName + " → 內部計價引擎）",
                Detail = "因 `" + clsName + "` 為無 `main()` 的業務實體類別，本循序圖自動追蹤真實物件生命週期：**建立實例 (`«create»`) → 建構子 `this(...)` 委派 → 內部核心方法呼叫鏈 (`switch`/`loop`/`alt`) → Setter 條件驗證重算 (`opt`) → 產出報表並回傳**。"
            });
            seq.Insights.Add(new UmlInsight
            {
                Title = "組合片段（Combined Fragments）精準對照程式邏輯",
                Detail = "圖中自動標出 `alt`（`switch`/`if-else` 多路分支）、`loop`（`for` 分段計費迴圈）與 `opt`（Setter 條件通過才執行重算），點擊任意訊息即可對照左側確切行號。"
            });
            return seq;
        }

        public static UmlSequenceDiagram BuildUmlSequenceDiagram(List<string> lines, string code, UmlClassDiagram classUml, List<LineExplanation> lineExplanations)
        {
            var declared = classUml.Classes.Where(c => !c.IsExternal).ToList();
            string mainCls = declared.Count > 0 ? declared[declared.Count - 1].Name : "MainApp";
            bool hasMain = Regex.IsMatch(code, @"\bstatic\s+void\s+main\s*\(");

            if (!hasMain && declared.Count > 0)
            {
                return BuildDomainEntitySequence(lines, mainCls);
            }

            var seq = new UmlSequenceDiagram();
            var llIds = new HashSet<string>();

            Func<string, string, string, string> ensureLl = (lid, label, stereo) =>
            {
                if (!llIds.Contains(lid))
                {
                    llIds.Add(lid);
                    seq.Lifelines.Add(new UmlLifeline { Id = lid, Label = label, Stereotype = stereo ?? "" });
                }
                return lid;
            };

            Func<string, string, string, string, int, string, int> addMsg = (src, dst, label, kind, lineNo, detail) =>
            {
                int idx = seq.Messages.Count;
                seq.Messages.Add(new UmlSequenceMessage
                {
                    Seq = idx + 1, From = src, To = dst,
                    Label = Java21DeepExplainer.Trunc(label, 46),
                    Kind = kind, LineNo = lineNo, Detail = detail
                });
                return idx;
            };

            ensureLl("ll_jvm", "User / JVM", "«actor»");
            ensureLl("ll_main", mainCls, "«main class»");

            var mainLe = lineExplanations.FirstOrDefault(x => x.Code.Contains("main("));
            addMsg("ll_jvm", "ll_main", "main(args)", "sync", mainLe != null ? mainLe.LineNo : 1, "JVM 啟動程式進入點，於 Stack 建立 main() 方法幀。");

            var varToLl = new Dictionary<string, string>();
            string currentCaller = "ll_main";
            string inCtorLl = null;
            bool inEdt = false;
            var fragStack = new List<PendingFragment>();
            int braceDepth = 0;

            for (int i = 0; i < lines.Count; i++)
            {
                int lineNo = i + 1;
                string clean = Java21DeepExplainer.StripInlineComment(lines[i]);
                if (string.IsNullOrEmpty(clean)) continue;

                if (clean == "{")
                {
                    braceDepth++;
                    foreach (var f in fragStack) if (!f.Opened) f.Opened = true;
                    continue;
                }

                if (clean.StartsWith("}"))
                {
                    braceDepth += Java21DeepExplainer.CountChar(clean, '{') - Java21DeepExplainer.CountChar(clean, '}');
                    while (fragStack.Count > 0 && fragStack[fragStack.Count - 1].Opened && braceDepth <= fragStack[fragStack.Count - 1].Depth)
                    {
                        var f = fragStack[fragStack.Count - 1];
                        fragStack.RemoveAt(fragStack.Count - 1);
                        if (seq.Messages.Count - 1 >= f.StartIdx)
                        {
                            seq.Fragments.Add(new UmlSequenceFragment { Kind = f.Kind, Guard = f.Guard, StartIdx = f.StartIdx, EndIdx = seq.Messages.Count - 1 });
                        }
                    }
                    if (inCtorLl != null && braceDepth <= 1) { inCtorLl = null; currentCaller = "ll_main"; }
                    if (inEdt && braceDepth <= 2) { inEdt = false; currentCaller = "ll_main"; }
                    continue;
                }

                if (seq.Messages.Count >= 24)
                {
                    braceDepth += Java21DeepExplainer.CountChar(clean, '{') - Java21DeepExplainer.CountChar(clean, '}');
                    continue;
                }

                Match mCt = Java21DeepExplainer.ReCtor.Match(clean);
                if (mCt.Success && mCt.Groups[2].Value == mainCls && Java21DeepExplainer.LineOpensBlock(clean, lineNo, lines))
                {
                    string instLl = ensureLl("ll_frame", "this : " + mainCls, "«instance»");
                    inCtorLl = instLl;
                    currentCaller = instLl;
                    braceDepth += Java21DeepExplainer.CountChar(clean, '{') - Java21DeepExplainer.CountChar(clean, '}');
                    continue;
                }

                if (clean.Contains("invokeLater"))
                {
                    string edtLl = ensureLl("ll_edt", "EventQueue", "«Swing EDT»");
                    addMsg(currentCaller, edtLl, "invokeLater(Runnable)", "async", lineNo, "以非同步訊息將建立視窗的 Runnable 任務排入 Swing EDT 事件佇列。");
                    inEdt = true;
                    currentCaller = edtLl;
                    braceDepth += Java21DeepExplainer.CountChar(clean, '{') - Java21DeepExplainer.CountChar(clean, '}');
                    continue;
                }

                if (clean.Contains("newVirtualThreadPerTaskExecutor"))
                {
                    string vtLl = ensureLl("ll_vt", "executor : Loom", "«Java 21 VT»");
                    addMsg(currentCaller, vtLl, "«create» newVirtualThreadPerTaskExecutor()", "create", lineNo, "開啟 Java 21 虛擬執行緒池資源（離開 try 區塊後自動 close）。");
                    varToLl["executor"] = vtLl;
                    fragStack.Add(new PendingFragment { Kind = "opt", Guard = "try-with-resources (自動關閉)", StartIdx = seq.Messages.Count, Depth = braceDepth, Opened = clean.Contains("{") });
                    braceDepth += Java21DeepExplainer.CountChar(clean, '{') - Java21DeepExplainer.CountChar(clean, '}');
                    continue;
                }

                Match mf = Java21DeepExplainer.ReFor.Match(clean);
                if (mf.Success)
                {
                    fragStack.Add(new PendingFragment { Kind = "loop", Guard = mf.Groups[1].Value.Trim() + "; " + mf.Groups[2].Value.Trim(), StartIdx = seq.Messages.Count, Depth = braceDepth, Opened = clean.Contains("{") });
                    braceDepth += Java21DeepExplainer.CountChar(clean, '{') - Java21DeepExplainer.CountChar(clean, '}');
                    continue;
                }
                Match mfe = Java21DeepExplainer.ReForEach.Match(clean);
                if (mfe.Success)
                {
                    fragStack.Add(new PendingFragment { Kind = "loop", Guard = "for each " + mfe.Groups[2].Value + " in " + mfe.Groups[3].Value.Trim(), StartIdx = seq.Messages.Count, Depth = braceDepth, Opened = clean.Contains("{") });
                    braceDepth += Java21DeepExplainer.CountChar(clean, '{') - Java21DeepExplainer.CountChar(clean, '}');
                    continue;
                }
                Match mw = Java21DeepExplainer.ReWhile.Match(clean);
                if (mw.Success)
                {
                    fragStack.Add(new PendingFragment { Kind = "loop", Guard = mw.Groups[1].Value.Trim(), StartIdx = seq.Messages.Count, Depth = braceDepth, Opened = clean.Contains("{") });
                    braceDepth += Java21DeepExplainer.CountChar(clean, '{') - Java21DeepExplainer.CountChar(clean, '}');
                    continue;
                }
                Match mi = Java21DeepExplainer.ReIf.Match(clean);
                if (mi.Success)
                {
                    fragStack.Add(new PendingFragment { Kind = "alt", Guard = mi.Groups[2].Value.Trim(), StartIdx = seq.Messages.Count, Depth = braceDepth, Opened = clean.Contains("{") });
                    braceDepth += Java21DeepExplainer.CountChar(clean, '{') - Java21DeepExplainer.CountChar(clean, '}');
                    continue;
                }
                Match msw = Java21DeepExplainer.ReSwitch.Match(clean);
                if (msw.Success)
                {
                    fragStack.Add(new PendingFragment { Kind = "alt", Guard = "switch (" + msw.Groups[1].Value.Trim() + ")", StartIdx = seq.Messages.Count, Depth = braceDepth, Opened = clean.Contains("{") });
                    braceDepth += Java21DeepExplainer.CountChar(clean, '{') - Java21DeepExplainer.CountChar(clean, '}');
                    continue;
                }
                if (Java21DeepExplainer.ReTry.IsMatch(clean))
                {
                    fragStack.Add(new PendingFragment { Kind = "opt", Guard = "try / catch 例外保護區", StartIdx = seq.Messages.Count, Depth = braceDepth, Opened = clean.Contains("{") });
                    braceDepth += Java21DeepExplainer.CountChar(clean, '{') - Java21DeepExplainer.CountChar(clean, '}');
                    continue;
                }

                Match mVarNew = Regex.Match(clean, @"^\s*(?:[\w<>\[\]]+\s+)?(\w+)\s*=\s*new\s+([\w<>]+)\s*\(([^)]*)\)\s*;");
                if (mVarNew.Success)
                {
                    string vname = mVarNew.Groups[1].Value;
                    string clsClean = BaseType(mVarNew.Groups[2].Value);
                    string args = mVarNew.Groups[3].Value.Trim();
                    string dst = clsClean == mainCls
                        ? ensureLl("ll_frame", "this : " + mainCls, "«instance»")
                        : (seq.Lifelines.Count < 6 ? ensureLl("ll_" + vname, vname + " : " + clsClean, "«object»") : seq.Lifelines[seq.Lifelines.Count - 1].Id);
                    varToLl[vname] = dst;
                    addMsg(currentCaller, dst, "«create» new " + clsClean + "(" + Java21DeepExplainer.Trunc(args, 18) + ")", "create", lineNo,
                        "在 Heap 配置並初始化 `" + clsClean + "` 實體，回傳參考給 `" + vname + "`。");
                    if (clsClean != mainCls)
                        addMsg(dst, currentCaller, "return " + vname + " ref", "reply", lineNo, "建構完成，將 `" + vname + "` 記憶體位址交回呼叫端。");
                    braceDepth += Java21DeepExplainer.CountChar(clean, '{') - Java21DeepExplainer.CountChar(clean, '}');
                    continue;
                }

                Match mp = Java21DeepExplainer.RePrint.Match(clean);
                if (mp.Success)
                {
                    string outLl = ensureLl("ll_out", "System.out", "«console»");
                    string arg = mp.Groups[2].Value.Trim();
                    Match mInner = Regex.Match(arg, @"^(\w+)\(([^)]*)\)$");
                    if (mInner.Success && mInner.Groups[1].Value != "String" && mInner.Groups[1].Value != "Math")
                    {
                        addMsg(currentCaller, currentCaller, mInner.Groups[1].Value + "(" + mInner.Groups[2].Value + ")", "self", lineNo,
                            "呼叫內部輔助方法 `" + mInner.Groups[1].Value + "()` 進行計算或模式比對。");
                    }
                    addMsg(currentCaller, outLl, "println(" + Java21DeepExplainer.Trunc(arg, 26) + ")", "sync", lineNo, "將 `" + arg + "` 結果同步輸出至主控台。");
                    braceDepth += Java21DeepExplainer.CountChar(clean, '{') - Java21DeepExplainer.CountChar(clean, '}');
                    continue;
                }

                if (clean.Contains(".submit("))
                {
                    string vtLl;
                    if (!varToLl.TryGetValue("executor", out vtLl)) vtLl = ensureLl("ll_vt", "executor : Loom", "«Java 21 VT»");
                    addMsg(currentCaller, vtLl, "submit(() -> task)", "async", lineNo, "非同步提交任務給 Java 21 虛擬執行緒並行執行。");
                    braceDepth += Java21DeepExplainer.CountChar(clean, '{') - Java21DeepExplainer.CountChar(clean, '}');
                    continue;
                }

                Match mCall = Java21DeepExplainer.ReMethodCall.Match(clean);
                if (mCall.Success)
                {
                    string recv = mCall.Groups[1].Value.Trim();
                    string mname = mCall.Groups[2].Value;
                    string args = mCall.Groups[3].Value.Trim();
                    string dst;
                    if (!string.IsNullOrEmpty(recv) && varToLl.TryGetValue(recv, out dst))
                    {
                        string kind = dst == currentCaller ? "self" : "sync";
                        addMsg(currentCaller, dst, mname + "(" + Java21DeepExplainer.Trunc(args, 22) + ")", kind, lineNo, "向物件 `" + recv + "` 發送同步訊息呼叫 `." + mname + "()`。");
                    }
                    else if (recv == "JOptionPane")
                    {
                        dst = ensureLl("ll_dlg", "JOptionPane", "«dialog»");
                        addMsg(currentCaller, dst, mname + "(" + Java21DeepExplainer.Trunc(args, 20) + ")", "sync", lineNo, "彈出標準訊息對話框通知使用者。");
                    }
                    else if (string.IsNullOrEmpty(recv) && Java21DeepExplainer.ApiMethodKnowledge.ContainsKey(mname))
                    {
                        addMsg(currentCaller, currentCaller, mname + "(" + Java21DeepExplainer.Trunc(args, 22) + ")", "self", lineNo, "呼叫自身繼承自父類別的方法 `" + mname + "()` 完成設定。");
                    }
                    braceDepth += Java21DeepExplainer.CountChar(clean, '{') - Java21DeepExplainer.CountChar(clean, '}');
                    continue;
                }

                Match mr = Java21DeepExplainer.ReReturn.Match(clean);
                if (mr.Success && currentCaller != "ll_main")
                {
                    addMsg(currentCaller, "ll_main", "return " + Java21DeepExplainer.Trunc(mr.Groups[1].Value.Trim(), 24), "reply", lineNo, "方法執行完畢並回傳計算結果。");
                }

                braceDepth += Java21DeepExplainer.CountChar(clean, '{') - Java21DeepExplainer.CountChar(clean, '}');
            }

            while (fragStack.Count > 0)
            {
                var f = fragStack[fragStack.Count - 1];
                fragStack.RemoveAt(fragStack.Count - 1);
                if (seq.Messages.Count - 1 >= f.StartIdx)
                {
                    seq.Fragments.Add(new UmlSequenceFragment { Kind = f.Kind, Guard = f.Guard, StartIdx = f.StartIdx, EndIdx = seq.Messages.Count - 1 });
                }
            }

            if (seq.Messages.Count > 0 && seq.Messages[seq.Messages.Count - 1].Kind != "reply")
            {
                addMsg("ll_main", "ll_jvm", "流程啟動／執行完成", "reply", lines.Count, "主進入點呼叫結束，將控制權交還 JVM（若為 GUI 則由 EDT 持續傾聽事件）。");
            }

            seq.Insights.Add(new UmlInsight
            {
                Title = "時間軸由上而下：看懂物件之間的呼叫順序",
                Detail = "本循序圖共建立 **" + seq.Lifelines.Count + " 條生命線（Lifelines）** 與 **" + seq.Messages.Count + " 筆互動訊息**，忠實還原執行期各物件「何時誕生（`«create»`）、誰呼叫誰、何時回傳（虛線回覆）」的精確先後次序。"
            });
            seq.Insights.Add(new UmlInsight
            {
                Title = "同步呼叫 vs. 非同步排程與組合片段（Combined Fragments）",
                Detail = "實心實線箭頭代表「同步等待回傳」；開放箭頭代表「非同步派發（如 `EventQueue.invokeLater` 或 Java 21 `Virtual Thread submit`）」；外框標示 `loop` / `alt` / `opt` 的區塊則對應迴圈、條件分流與例外保護範圍。"
            });

            return seq;
        }

        // -------------------------------------------------------------------
        // 4. UML 2.5 Activity Diagram
        // -------------------------------------------------------------------

        private static UmlActivityDiagram BuildDomainEntityActivity(List<string> lines, string clsName)
        {
            var blocks = ExtractMethodBlocks(lines, clsName);
            var ctors = blocks.Where(b => ClassifyMethodRole(b) == "constructor").ToList();
            var setters = blocks.Where(b => ClassifyMethodRole(b) == "setter").ToList();
            var biz = blocks.Where(b => ClassifyMethodRole(b) == "business").ToList();
            var disp = blocks.Where(b => ClassifyMethodRole(b) == "display").ToList();
            int getterCnt = blocks.Count(b => ClassifyMethodRole(b) == "getter");

            var act = new UmlActivityDiagram();
            act.Swimlanes.Add(new UmlSwimlane { Id = "lane_0", Title = "建構初始化 & 條件驗證" });
            act.Swimlanes.Add(new UmlSwimlane { Id = "lane_1", Title = "核心運算 & 分支決策" });
            act.Swimlanes.Add(new UmlSwimlane { Id = "lane_2", Title = "總額彙整 & 報表輸出" });

            int seq = 0;
            Func<string, int, string, string, int, string, string> addNode = (kind, laneIdx, label, sublabel, lineNo, guardHint) =>
            {
                string nid = "act_" + (++seq);
                act.Nodes.Add(new UmlActivityNode
                {
                    Id = nid, Kind = kind, Lane = laneIdx,
                    Label = Java21DeepExplainer.Trunc(label, 30),
                    Sublabel = Java21DeepExplainer.Trunc(sublabel, 44),
                    LineNo = lineNo, GuardHint = guardHint ?? ""
                });
                return nid;
            };

            Action<string, string, string, string> connect = (src, dst, guard, kind) =>
            {
                act.Edges.Add(new UmlActivityEdge { From = src, To = dst, Guard = guard ?? "", Kind = kind ?? "normal" });
            };

            string prevId = addNode("initial", 0, "起始點", "建立 " + clsName, ctors.Count > 0 ? ctors[0].StartLine : 1, "");

            if (ctors.Count > 0)
            {
                var cFull = ctors[ctors.Count - 1];
                if (ctors.Count > 1)
                {
                    string nDel = addNode("action", 0, "建構子重載委派 this(...)", "由 " + ctors[0].ParamNames.Count + " 參數版補預設值轉呼叫", ctors[0].StartLine, "");
                    connect(prevId, nDel, "[使用簡化建構子]", "normal");
                    prevId = nDel;
                }
                string nInit = addNode("action", 0, "初始化核心欄位 (" + cFull.ParamNames.Count + "項)", string.Join(", ", cFull.ParamNames.Take(5).ToArray()), cFull.StartLine, "");
                connect(prevId, nInit, "", "normal");
                prevId = nInit;
            }

            if (setters.Count > 0)
            {
                string nSet = addNode("decision", 0, "Setter 防呆驗證 (" + setters.Count + "組)", "檢查數值／人數／時數範圍", setters[0].StartLine, "");
                connect(prevId, nSet, "[條件修改時]", "normal");
                prevId = nSet;
            }

            foreach (var bm in biz)
            {
                var body = bm.BodyLines.Skip(1).ToList();
                bool isTotal = bm.Name == "total" || bm.Name == "getTotal" || bm.Name == "sum" || (body.Count <= 3 && body.Any(t => t.Item2.Contains("return")));
                int lane = isTotal ? 2 : 1;

                if (isTotal)
                {
                    var retLine = body.FirstOrDefault(t => t.Item2.StartsWith("return"));
                    string retC = retLine != null ? retLine.Item2.Replace("return", "").Trim() : bm.Name;
                    string nTot = addNode("action", 2, "彙整總計 " + bm.Name + "()", Java21DeepExplainer.Trunc(retC, 36), bm.StartLine, "");
                    connect(prevId, nTot, "", "normal");
                    prevId = nTot;
                    continue;
                }

                string nEnter = addNode("action", lane, "進入 " + bm.Name + "()", bm.Vis == "-" ? "private 內部計算" : "public 核心計算", bm.StartLine, "");
                connect(prevId, nEnter, "", "normal");
                prevId = nEnter;

                foreach (var pair in body)
                {
                    if (act.Nodes.Count >= 18) break;
                    int ln = pair.Item1;
                    string c = pair.Item2;
                    Match ms, mf, mi;
                    if ((ms = Java21DeepExplainer.ReSwitch.Match(c)).Success)
                    {
                        var cases = body.Select(t => Java21DeepExplainer.ReCase.Match(t.Item2)).Where(m => m.Success).Select(m => m.Groups[1].Value.Trim()).Take(3).ToArray();
                        string nd = addNode("decision", lane, "switch(" + ms.Groups[1].Value.Trim() + ")", string.Join(" / ", cases), ln, "");
                        connect(prevId, nd, "", "normal");
                        prevId = nd;
                    }
                    else if ((mf = Java21DeepExplainer.ReFor.Match(c)).Success)
                    {
                        string g = mf.Groups[1].Value.Trim() + "; " + mf.Groups[2].Value.Trim();
                        string nd = addNode("decision", lane, "迴圈分段累計", g, ln, "[" + g + "]");
                        connect(prevId, nd, "", "normal");
                        connect(nd, nd, "[繼續下一小時/輪]", "loop");
                        prevId = nd;
                    }
                    else if ((mi = Java21DeepExplainer.ReIf.Match(c)).Success)
                    {
                        string g = Java21DeepExplainer.Trunc(mi.Groups[2].Value.Trim(), 28);
                        string nd = addNode("decision", lane, "規則條件決策", g, ln, "[" + g + "]");
                        connect(prevId, nd, mi.Groups[1].Success ? "[else if]" : "", "normal");
                        prevId = nd;
                    }
                    else if (Java21DeepExplainer.ReElse.IsMatch(c))
                    {
                        string nd = addNode("action", lane, "套用 else 備案費率", "條件不成立時執行", ln, "");
                        connect(prevId, nd, "[else]", "normal");
                        prevId = nd;
                    }
                    else if (Regex.IsMatch(c, @"^\s*\w+\s*=\s*\w+\s*\*\s*\d+"))
                    {
                        string nd = addNode("action", lane, Java21DeepExplainer.Trunc(c.TrimEnd(';'), 28), "計算附加項目費用", ln, "");
                        connect(prevId, nd, "", "normal");
                        prevId = nd;
                    }
                }
            }

            if (disp.Count > 0)
            {
                var dm = disp[0];
                string nDisp = addNode("action", 2, "格式化輸出報表 " + dm.Name + "()", "組合多行明細與應付金額字串", dm.StartLine, "");
                connect(prevId, nDisp, "", "normal");
                prevId = nDisp;
            }

            string endId = addNode("final", 2, "報價流程完成", "回傳結果給呼叫端", lines.Count, "");
            connect(prevId, endId, "", "normal");

            act.Insights.Add(new UmlInsight
            {
                Title = "領域運算活動圖（自動略過 " + getterCnt + " 個單行 Getter 雜訊）",
                Detail = "本活動圖聚焦 `" + clsName + "` 的真實商業運算主幹線：從左側「建構與防呆驗證泳道」進入中間「`switch` 房型分流 → `for` 分段計費 → `if/else if` 平日折扣／假日加價泳道」，最後交由右側「總額彙整與報表輸出泳道」收尾。"
            });
            act.Insights.Add(new UmlInsight
            {
                Title = "決策菱形 ◇ 與守衛條件 [Guard] 一目了然",
                Detail = "每個菱形均對應原始碼中的 `switch`、`for` 或 `if/else` 業務規則判定，點擊任意節點可立即高亮對照左側程式碼行號。"
            });

            return act;
        }

        public static UmlActivityDiagram BuildUmlActivityDiagram(List<string> lines, string code, UmlClassDiagram classUml, List<LineExplanation> lineExplanations)
        {
            var declared = classUml.Classes.Where(c => !c.IsExternal).ToList();
            bool hasMain = Regex.IsMatch(code, @"\bstatic\s+void\s+main\s*\(");
            bool isSwing = code.Contains("JFrame") || code.Contains("JPanel") || code.Contains("EventQueue");
            bool hasVt = code.Contains("VirtualThread") || code.Contains("ofVirtual");

            if (!hasMain && !isSwing && declared.Count > 0)
            {
                return BuildDomainEntityActivity(lines, declared[declared.Count - 1].Name);
            }

            var act = new UmlActivityDiagram();
            if (isSwing)
            {
                act.Swimlanes.Add(new UmlSwimlane { Id = "lane_0", Title = "Main 主啟動緒" });
                act.Swimlanes.Add(new UmlSwimlane { Id = "lane_1", Title = "Swing EDT 視窗排程" });
                act.Swimlanes.Add(new UmlSwimlane { Id = "lane_2", Title = "建構子與 UI 元件組裝" });
            }
            else if (hasVt)
            {
                act.Swimlanes.Add(new UmlSwimlane { Id = "lane_0", Title = "Main 控制主執行緒" });
                act.Swimlanes.Add(new UmlSwimlane { Id = "lane_1", Title = "Java 21 Virtual Threads 併發池" });
                act.Swimlanes.Add(new UmlSwimlane { Id = "lane_2", Title = "主控台輸出 / 收尾" });
            }
            else
            {
                act.Swimlanes.Add(new UmlSwimlane { Id = "lane_0", Title = "主流程控制 (main)" });
                act.Swimlanes.Add(new UmlSwimlane { Id = "lane_1", Title = "運算 / 條件 / 物件方法" });
                act.Swimlanes.Add(new UmlSwimlane { Id = "lane_2", Title = "輸出入 I/O 與結果" });
            }

            int seq = 0;
            Func<string, int, string, string, int, string, string> addNode = (kind, laneIdx, label, sublabel, lineNo, guardHint) =>
            {
                string nid = "act_" + (++seq);
                act.Nodes.Add(new UmlActivityNode
                {
                    Id = nid, Kind = kind, Lane = laneIdx,
                    Label = Java21DeepExplainer.Trunc(label, 30),
                    Sublabel = Java21DeepExplainer.Trunc(sublabel, 42),
                    LineNo = lineNo, GuardHint = guardHint ?? ""
                });
                return nid;
            };

            Action<string, string, string, string> connect = (src, dst, guard, kind) =>
            {
                act.Edges.Add(new UmlActivityEdge { From = src, To = dst, Guard = guard ?? "", Kind = kind ?? "normal" });
            };

            string prevId = addNode("initial", 0, "起始點", "程式啟動", 1, "");
            bool inCtor = false;
            bool inEdt = false;
            string forkId = null;

            foreach (var item in lineExplanations)
            {
                if (act.Nodes.Count >= 20) break;
                string cat = item.Category;
                int ln = item.LineNo;
                string cTxt = item.Code.Trim();

                if (cat == "package" || cat == "import" || cat == "annotation" || cat == "field" || cat == "class") continue;

                if (cat == "constructor")
                {
                    inCtor = true;
                    string nid = addNode("action", isSwing ? 2 : 1, "進入建構子初始化", Java21DeepExplainer.Trunc(cTxt.Split('{')[0].Trim(), 36), ln, "");
                    connect(prevId, nid, isSwing ? "[建立視窗]" : "[new 建立實例]", "normal");
                    prevId = nid;
                    continue;
                }

                if (cTxt.Contains("invokeLater"))
                {
                    inEdt = true;
                    string fId = addNode("fork", 1, "分岔派發至 EDT", "非同步排程至 Swing UI 執行緒", ln, "");
                    connect(prevId, fId, "[排入事件佇列]", "normal");
                    prevId = fId;
                    continue;
                }

                if (cTxt.Contains("newVirtualThreadPerTaskExecutor"))
                {
                    string fId = addNode("fork", 1, "Fork：啟動虛擬執行緒池", "Java 21 Loom 併發分流", ln, "");
                    forkId = fId;
                    connect(prevId, fId, "[開啟資源]", "normal");
                    prevId = fId;
                    continue;
                }

                if (cat == "loop")
                {
                    Match condM = Regex.Match(cTxt, @"\((.+)\)");
                    string gtxt = condM.Success ? Java21DeepExplainer.Trunc(condM.Groups[1].Value.Trim(), 28) : "迴圈條件";
                    int lane = hasVt ? 1 : 0;
                    string nid = addNode("decision", lane, "迴圈檢查", gtxt, ln, "[" + gtxt + "]");
                    connect(prevId, nid, "", "normal");
                    connect(nid, nid, "[條件成立：重複下一輪]", "loop");
                    prevId = nid;
                    continue;
                }

                if (cat == "decision")
                {
                    Match mi, msw, mca;
                    if ((mi = Java21DeepExplainer.ReIf.Match(cTxt)).Success)
                    {
                        string gtxt = Java21DeepExplainer.Trunc(mi.Groups[2].Value.Trim(), 28);
                        string nid = addNode("decision", 1, "條件決策", gtxt, ln, "[" + gtxt + "]");
                        connect(prevId, nid, "", "normal");
                        prevId = nid;
                    }
                    else if (Java21DeepExplainer.ReElse.IsMatch(cTxt))
                    {
                        string nid = addNode("action", 1, "執行 else 備案分支", "前條件為 false 時執行", ln, "");
                        connect(prevId, nid, "[else / false]", "normal");
                        prevId = nid;
                    }
                    else if ((msw = Java21DeepExplainer.ReSwitch.Match(cTxt)).Success)
                    {
                        string nid = addNode("decision", 1, "模式比對 switch", Java21DeepExplainer.Trunc(msw.Groups[1].Value.Trim(), 28), ln, "");
                        connect(prevId, nid, "", "normal");
                        prevId = nid;
                    }
                    else if ((mca = Java21DeepExplainer.ReCase.Match(cTxt)).Success)
                    {
                        string h = mca.Groups[1].Value.Trim();
                        string nid = addNode("action", 1, "處理分支", Java21DeepExplainer.Trunc(h, 34), ln, "");
                        connect(prevId, nid, "[" + Java21DeepExplainer.Trunc(h, 18) + "]", "normal");
                        prevId = nid;
                    }
                    continue;
                }

                if (cat == "exception")
                {
                    if (cTxt.Contains("catch"))
                    {
                        string nid = addNode("action", 1, "例外攔截處理 (catch)", Java21DeepExplainer.Trunc(cTxt, 36), ln, "");
                        connect(prevId, nid, "[發生異常]", "exception");
                        prevId = nid;
                    }
                    continue;
                }

                if (cat == "io")
                {
                    string nid = addNode("action", 2, "輸出結果 / 主控台印出", Java21DeepExplainer.Trunc(cTxt, 36), ln, "");
                    connect(prevId, nid, "", "normal");
                    prevId = nid;
                    continue;
                }

                if (cat == "return")
                {
                    string nid = addNode("action", 1, "回傳結果 return", Java21DeepExplainer.Trunc(cTxt, 36), ln, "");
                    connect(prevId, nid, "", "normal");
                    prevId = nid;
                    continue;
                }

                if (cat == "ui_config" || cat == "method_call" || cat == "variable" || cat == "collection" || cat == "stream" || cat == "thread")
                {
                    int lane = isSwing ? (inCtor ? 2 : (inEdt ? 1 : 0))
                        : (hasVt ? ((cTxt.Contains("submit") || cTxt.Contains("task")) ? 1 : 0)
                        : ((cTxt.Contains("new ") || cTxt.Contains(".")) ? 1 : 0));
                    string shortLbl = Java21DeepExplainer.Trunc(cTxt.TrimEnd(';').Trim(), 30);
                    string nid = addNode("action", lane, shortLbl, Java21DeepExplainer.Trunc(item.BeginnerExplain, 40), ln, "");
                    connect(prevId, nid, "", "normal");
                    prevId = nid;
                }
            }

            if (forkId != null)
            {
                string jId = addNode("join", 1, "Join：等待所有虛擬執行緒完成", "try-with-resources 自動同步匯合", lines.Count, "");
                connect(prevId, jId, "[全部任務結束]", "normal");
                prevId = jId;
            }

            string endId = addNode("final", 0, "活動終止", "釋放堆疊並結束流程", lines.Count, "");
            connect(prevId, endId, "", "normal");

            act.Insights.Add(new UmlInsight
            {
                Title = "泳道（Swimlanes）職責切分",
                Detail = "本活動圖依執行責任劃分為 **" + act.Swimlanes.Count + " 條泳道**（" + string.Join(" ｜ ", act.Swimlanes.Select(s => s.Title).ToArray()) + "），讓你一眼看出哪一個步驟由哪一條執行緒或元件負責。"
            });
            act.Insights.Add(new UmlInsight
            {
                Title = "UML 2.5 標準節點語意（決策菱形 / 同步分岔匯合）",
                Detail = "實心圓 `●` 代表活動起點、雙環圓 `◉` 代表終止；菱形 `◇` 代表條件決策或迴圈守衛 `[guard]`；粗橫條則代表非同步／併發分岔（Fork）與同步匯合（Join）。"
            });

            return act;
        }

        public static UmlSuite BuildFullUmlSuite(List<string> lines, string code, List<LineExplanation> lineExplanations)
        {
            var clsUml = BuildUmlClassDiagram(lines, code);
            var ucUml = BuildUmlUseCaseDiagram(lines, code, clsUml, lineExplanations);
            var seqUml = BuildUmlSequenceDiagram(lines, code, clsUml, lineExplanations);
            var actUml = BuildUmlActivityDiagram(lines, code, clsUml, lineExplanations);
            return new UmlSuite
            {
                ClassDiagram = clsUml,
                UseCaseDiagram = ucUml,
                SequenceDiagram = seqUml,
                ActivityDiagram = actUml
            };
        }
    }
}
