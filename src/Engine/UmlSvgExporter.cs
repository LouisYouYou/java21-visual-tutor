using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Security;
using System.Text;
using Java21VisualTutorWpf.Models;

namespace Java21VisualTutorWpf.Engine
{
    /// <summary>
    /// Pure C# Vector SVG Exporter for all 4 UML 2.5 diagrams (Class, Use Case, Sequence, Activity).
    /// Enables 1-click export of crisp standalone .svg files directly from the WPF desktop application.
    /// </summary>
    public static class UmlSvgExporter
    {
        private static string Esc(string s)
        {
            return SecurityElement.Escape(s ?? "") ?? "";
        }

        private static string F(double v)
        {
            return v.ToString("0.##", CultureInfo.InvariantCulture);
        }

        public static string ExportSvg(UmlSuite suite, string mode)
        {
            if (suite == null) return "<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"400\" height=\"120\"></svg>";
            if (mode == "usecase") return BuildUseCaseSvg(suite.UseCaseDiagram);
            if (mode == "sequence") return BuildSequenceSvg(suite.SequenceDiagram);
            if (mode == "activity") return BuildActivitySvg(suite.ActivityDiagram);
            return BuildClassSvg(suite.ClassDiagram);
        }

        private sealed class BoxPos { public double X, Y, W, H; public UmlClassInfo Cls; }

        private static Tuple<double, double, double, double> BoxAnchor(BoxPos a, BoxPos b)
        {
            double cx1 = a.X + a.W / 2.0, cy1 = a.Y + a.H / 2.0;
            double cx2 = b.X + b.W / 2.0, cy2 = b.Y + b.H / 2.0;
            double dx = cx2 - cx1, dy = cy2 - cy1;

            Func<BoxPos, double, double, Tuple<double, double>> edge = (box, vx, vy) =>
            {
                double cx = box.X + box.W / 2.0, cy = box.Y + box.H / 2.0;
                if (Math.Abs(vx) < 0.01 && Math.Abs(vy) < 0.01) return Tuple.Create(cx, cy);
                double sx = Math.Abs(vx) > 0.01 ? (box.W / 2.0) / Math.Abs(vx) : 1e9;
                double sy = Math.Abs(vy) > 0.01 ? (box.H / 2.0) / Math.Abs(vy) : 1e9;
                double t = Math.Min(sx, sy);
                return Tuple.Create(cx + vx * t, cy + vy * t);
            };
            var p1 = edge(a, dx, dy);
            var p2 = edge(b, -dx, -dy);
            return Tuple.Create(p1.Item1, p1.Item2, p2.Item1, p2.Item2);
        }

        private static string BuildClassSvg(UmlClassDiagram data)
        {
            if (data == null || data.Classes.Count == 0)
                return "<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"600\" height=\"160\"><rect width=\"600\" height=\"160\" fill=\"#0a1020\"/><text x=\"300\" y=\"85\" text-anchor=\"middle\" fill=\"#94a3b8\" font-size=\"14\">無類別宣告</text></svg>";

            var ordered = data.Classes.Where(c => !c.IsExternal).Concat(data.Classes.Where(c => c.IsExternal)).ToList();
            bool single = ordered.Count == 1;
            int cols = single ? 1 : Math.Min(3, Math.Max(2, (int)Math.Ceiling(Math.Sqrt(ordered.Count))));
            double gapX = 56;
            var positions = new Dictionary<string, BoxPos>();

            double curY = 26, maxTotalW = 660;
            for (int rowStart = 0; rowStart < ordered.Count; rowStart += cols)
            {
                var rowItems = ordered.Skip(rowStart).Take(cols).ToList();
                double curX = single ? 44 : 30;
                double maxRowH = 120;
                foreach (var cls in rowItems)
                {
                    double w;
                    if (cls.IsExternal) w = 260;
                    else
                    {
                        int maxLen = Math.Max(24, cls.Name.Length);
                        foreach (var a in cls.Attributes) maxLen = Math.Max(maxLen, a.Length);
                        foreach (var o in cls.Operations) maxLen = Math.Max(maxLen, o.Length);
                        double minW = single ? 520 : 290;
                        double maxW = single ? 690 : 420;
                        w = Math.Max(minW, Math.Min(maxW, Math.Round(maxLen * 6.9 + 36)));
                    }
                    int attrCnt = Math.Max(1, cls.AttributeItems.Count);
                    int opCnt = Math.Max(1, cls.OperationItems.Count);
                    double h = cls.IsExternal ? 88 : (62 + 16 + attrCnt * 19 + 22 + opCnt * 19 + 18);
                    positions[cls.Name] = new BoxPos { X = curX, Y = curY, W = w, H = h, Cls = cls };
                    curX += w + gapX;
                    maxRowH = Math.Max(maxRowH, h);
                }
                maxTotalW = Math.Max(maxTotalW, curX - gapX + 44);
                curY += maxRowH + 64;
            }

            double totalW = maxTotalW;
            double totalH = Math.Max(360, curY + 18);
            var sb = new StringBuilder();
            sb.AppendFormat(CultureInfo.InvariantCulture,
                "<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 {0} {1}\" width=\"{0}\" height=\"{1}\">\n", F(totalW), F(totalH));
            sb.AppendLine("<defs>");
            sb.AppendLine("<marker id=\"umlTriHollow\" markerWidth=\"14\" markerHeight=\"14\" refX=\"12\" refY=\"7\" orient=\"auto\"><path d=\"M1,1 L12,7 L1,13 Z\" fill=\"#0a1020\" stroke=\"#60a5fa\" stroke-width=\"1.8\"/></marker>");
            sb.AppendLine("<marker id=\"umlDiamFilled\" markerWidth=\"14\" markerHeight=\"12\" refX=\"1\" refY=\"6\" orient=\"auto\"><path d=\"M1,6 L7,1 L13,6 L7,11 Z\" fill=\"#22d3ee\" stroke=\"#22d3ee\" stroke-width=\"1.2\"/></marker>");
            sb.AppendLine("<marker id=\"umlDiamHollow\" markerWidth=\"14\" markerHeight=\"12\" refX=\"1\" refY=\"6\" orient=\"auto\"><path d=\"M1,6 L7,1 L13,6 L7,11 Z\" fill=\"#0a1020\" stroke=\"#a78bfa\" stroke-width=\"1.6\"/></marker>");
            sb.AppendLine("<marker id=\"umlOpenArrow\" markerWidth=\"11\" markerHeight=\"11\" refX=\"9\" refY=\"5.5\" orient=\"auto\"><path d=\"M1,1 L9,5.5 L1,10\" fill=\"none\" stroke=\"#94a3b8\" stroke-width=\"1.8\"/></marker>");
            sb.AppendLine("</defs>");
            sb.AppendFormat(CultureInfo.InvariantCulture, "<rect width=\"{0}\" height=\"{1}\" fill=\"#0a1020\"/>\n", F(totalW), F(totalH));

            for (int idx = 0; idx < data.Relations.Count; idx++)
            {
                var r = data.Relations[idx];
                BoxPos a, b;
                if (!positions.TryGetValue(r.From, out a) || !positions.TryGetValue(r.To, out b)) continue;
                var pt = BoxAnchor(a, b);
                double mx = (pt.Item1 + pt.Item3) / 2.0;
                double my = (pt.Item2 + pt.Item4) / 2.0;
                double off = ((idx % 3) - 1) * 18;
                double cx = mx + off, cy = my - 12 + off * 0.4;
                string stroke = "#38bdf8", dash = "", mStart = "", mEnd = "url(#umlOpenArrow)";
                if (r.Kind == "generalization") { stroke = "#60a5fa"; mEnd = "url(#umlTriHollow)"; }
                else if (r.Kind == "realization") { stroke = "#34d399"; dash = " stroke-dasharray=\"6,4\""; mEnd = "url(#umlTriHollow)"; }
                else if (r.Kind == "permits") { stroke = "#fbbf24"; dash = " stroke-dasharray=\"6,4\""; }
                else if (r.Kind == "composition") { stroke = "#22d3ee"; mStart = " marker-start=\"url(#umlDiamFilled)\""; }
                else if (r.Kind == "aggregation") { stroke = "#a78bfa"; mStart = " marker-start=\"url(#umlDiamHollow)\""; }
                else if (r.Kind == "dependency") { stroke = "#94a3b8"; dash = " stroke-dasharray=\"5,4\""; }

                sb.AppendFormat(CultureInfo.InvariantCulture,
                    "<path d=\"M {0} {1} Q {2} {3} {4} {5}\" fill=\"none\" stroke=\"{6}\" stroke-width=\"2\"{7}{8} marker-end=\"{9}\"/>\n",
                    F(pt.Item1), F(pt.Item2), F(cx), F(cy), F(pt.Item3), F(pt.Item4), stroke, dash, mStart, mEnd);
                sb.AppendFormat(CultureInfo.InvariantCulture,
                    "<rect x=\"{0}\" y=\"{1}\" width=\"96\" height=\"17\" rx=\"4\" fill=\"#0a1020\" opacity=\"0.9\"/>\n", F(cx - 48), F(cy - 11));
                sb.AppendFormat(CultureInfo.InvariantCulture,
                    "<text x=\"{0}\" y=\"{1}\" text-anchor=\"middle\" fill=\"{2}\" font-family=\"Segoe UI,sans-serif\" font-size=\"10.5\" font-weight=\"700\">{3}</text>\n",
                    F(cx), F(cy + 1), stroke, Esc(string.IsNullOrEmpty(r.Label) ? r.Kind : r.Label));
            }

            foreach (var pos in positions.Values)
            {
                var cls = pos.Cls;
                bool isExt = cls.IsExternal;
                bool isRec = cls.Kind == "record";
                bool isSealed = cls.Kind.Contains("sealed");
                string hdrFill = isExt ? "#1e293b" : (isRec ? "#0e7490" : (isSealed ? "#6d28d9" : "#1d4ed8"));
                string borderCol = isExt ? "#64748b" : (isRec ? "#22d3ee" : (isSealed ? "#c084fc" : "#60a5fa"));
                string dashAttr = isExt ? " stroke-dasharray=\"5,4\"" : "";
                string pkgLine = !string.IsNullOrEmpty(cls.Package) ? ("package " + cls.Package + " · ") : "";
                int maxChars = Math.Max(20, (int)Math.Floor((pos.W - 28) / 6.7));

                sb.AppendFormat(CultureInfo.InvariantCulture,
                    "<rect x=\"{0}\" y=\"{1}\" width=\"{2}\" height=\"{3}\" rx=\"9\" fill=\"#131c31\" stroke=\"{4}\" stroke-width=\"2\"{5}/>\n",
                    F(pos.X), F(pos.Y), F(pos.W), F(pos.H), borderCol, dashAttr);
                sb.AppendFormat(CultureInfo.InvariantCulture,
                    "<rect x=\"{0}\" y=\"{1}\" width=\"{2}\" height=\"50\" rx=\"9\" fill=\"{3}\"/>\n",
                    F(pos.X), F(pos.Y), F(pos.W), hdrFill);
                sb.AppendFormat(CultureInfo.InvariantCulture,
                    "<text x=\"{0}\" y=\"{1}\" text-anchor=\"middle\" fill=\"#e0f2fe\" font-family=\"Segoe UI,sans-serif\" font-size=\"10.5\">{2}«{3}»</text>\n",
                    F(pos.X + pos.W / 2), F(pos.Y + 18), Esc(pkgLine), Esc(cls.Stereotype));
                sb.AppendFormat(CultureInfo.InvariantCulture,
                    "<text x=\"{0}\" y=\"{1}\" text-anchor=\"middle\" fill=\"#ffffff\" font-family=\"Segoe UI,sans-serif\" font-size=\"15\" font-weight=\"800\"{2}>{3}</text>\n",
                    F(pos.X + pos.W / 2), F(pos.Y + 39), cls.IsAbstract ? " font-style=\"italic\"" : "", Esc(cls.Name));

                if (isExt)
                {
                    sb.AppendFormat(CultureInfo.InvariantCulture,
                        "<text x=\"{0}\" y=\"{1}\" text-anchor=\"middle\" fill=\"#94a3b8\" font-family=\"Segoe UI,sans-serif\" font-size=\"11\">{2}</text>\n",
                        F(pos.X + pos.W / 2), F(pos.Y + 70), Esc(Java21DeepExplainer.Trunc(cls.Summary, 34)));
                }
                else
                {
                    double cy = pos.Y + 64;
                    sb.AppendFormat(CultureInfo.InvariantCulture,
                        "<text x=\"{0}\" y=\"{1}\" text-anchor=\"end\" fill=\"#64748b\" font-family=\"Segoe UI,sans-serif\" font-size=\"9.5\" font-weight=\"700\">Attributes 屬性 ({2})</text>\n",
                        F(pos.X + pos.W - 12), F(cy - 3), cls.AttributeItems.Count);
                    cy += 14;
                    if (cls.AttributeItems.Count == 0)
                    {
                        sb.AppendFormat(CultureInfo.InvariantCulture, "<text x=\"{0}\" y=\"{1}\" fill=\"#64748b\" font-family=\"Consolas,monospace\" font-size=\"11\">(無成員屬性)</text>\n", F(pos.X + 14), F(cy));
                        cy += 19;
                    }
                    else
                    {
                        foreach (var a in cls.AttributeItems)
                        {
                            string col = a.IsDerived ? "#38bdf8" : "#e2e8f0";
                            string deco = a.IsStatic ? " text-decoration=\"underline\"" : "";
                            sb.AppendFormat(CultureInfo.InvariantCulture,
                                "<text x=\"{0}\" y=\"{1}\" fill=\"{2}\" font-family=\"Consolas,monospace\" font-size=\"11.5\"{3}>{4}</text>\n",
                                F(pos.X + 14), F(cy), col, deco, Esc(Java21DeepExplainer.Trunc(a.Display, maxChars)));
                            cy += 19;
                        }
                    }

                    double sepY = cy - 6;
                    sb.AppendFormat(CultureInfo.InvariantCulture, "<line x1=\"{0}\" y1=\"{1}\" x2=\"{2}\" y2=\"{1}\" stroke=\"#3b5280\" stroke-width=\"1.3\"/>\n", F(pos.X + 6), F(sepY), F(pos.X + pos.W - 6));
                    cy += 12;
                    sb.AppendFormat(CultureInfo.InvariantCulture,
                        "<text x=\"{0}\" y=\"{1}\" text-anchor=\"end\" fill=\"#64748b\" font-family=\"Segoe UI,sans-serif\" font-size=\"9.5\" font-weight=\"700\">Methods 建構子與方法 ({2})</text>\n",
                        F(pos.X + pos.W - 12), F(cy - 2), cls.OperationItems.Count);
                    cy += 14;
                    if (cls.OperationItems.Count == 0)
                    {
                        sb.AppendFormat(CultureInfo.InvariantCulture, "<text x=\"{0}\" y=\"{1}\" fill=\"#64748b\" font-family=\"Consolas,monospace\" font-size=\"11\">(無方法)</text>\n", F(pos.X + 14), F(cy));
                    }
                    else
                    {
                        foreach (var o in cls.OperationItems)
                        {
                            string col = o.Kind == "constructor" ? "#fde68a" : (o.Vis == "-" ? "#fda4af" : "#93c5fd");
                            string deco = (o.IsStatic ? " text-decoration=\"underline\"" : "") + (o.IsAbstract ? " font-style=\"italic\"" : "");
                            sb.AppendFormat(CultureInfo.InvariantCulture,
                                "<text x=\"{0}\" y=\"{1}\" fill=\"{2}\" font-family=\"Consolas,monospace\" font-size=\"11.5\"{3}>{4}</text>\n",
                                F(pos.X + 14), F(cy), col, deco, Esc(Java21DeepExplainer.Trunc(o.Display, maxChars)));
                            cy += 19;
                        }
                    }
                }
            }

            sb.AppendLine("</svg>");
            return sb.ToString();
        }

        private static string BuildUseCaseSvg(UmlUseCaseDiagram data)
        {
            if (data == null || data.UseCases.Count == 0) return "<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"600\" height=\"160\"></svg>";
            double totalW = 740, boundaryX = 165, boundaryW = 410, ucRowH = 74;
            double totalH = Math.Max(340, 96 + data.UseCases.Count * ucRowH);
            var sb = new StringBuilder();
            sb.AppendFormat(CultureInfo.InvariantCulture, "<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 {0} {1}\" width=\"{0}\" height=\"{1}\">\n", F(totalW), F(totalH));
            sb.AppendLine("<defs><marker id=\"ucArrow\" markerWidth=\"10\" markerHeight=\"10\" refX=\"8\" refY=\"5\" orient=\"auto\"><path d=\"M1,1 L8,5 L1,9\" fill=\"none\" stroke=\"#34d399\" stroke-width=\"1.8\"/></marker></defs>");
            sb.AppendFormat(CultureInfo.InvariantCulture, "<rect width=\"{0}\" height=\"{1}\" fill=\"#0a1020\"/>\n", F(totalW), F(totalH));
            sb.AppendFormat(CultureInfo.InvariantCulture, "<rect x=\"{0}\" y=\"18\" width=\"{1}\" height=\"{2}\" rx=\"14\" fill=\"#0f172a\" stroke=\"#3b5280\" stroke-width=\"2\"/>\n", F(boundaryX), F(boundaryW), F(totalH - 36));
            sb.AppendFormat(CultureInfo.InvariantCulture, "<text x=\"{0}\" y=\"40\" text-anchor=\"middle\" fill=\"#38bdf8\" font-family=\"Segoe UI,sans-serif\" font-size=\"13.5\" font-weight=\"800\">{1}</text>\n", F(boundaryX + boundaryW / 2), Esc(data.SystemName));

            var posMap = new Dictionary<string, Tuple<double, double, bool, string>>();
            var leftActors = data.Actors.Where(a => a.Side == "left").ToList();
            var rightActors = data.Actors.Where(a => a.Side != "left").ToList();
            for (int i = 0; i < leftActors.Count; i++)
                posMap[leftActors[i].Id] = Tuple.Create(74.0, (totalH / (leftActors.Count + 1)) * (i + 1), true, "left");
            for (int i = 0; i < rightActors.Count; i++)
                posMap[rightActors[i].Id] = Tuple.Create(totalW - 74.0, (totalH / (rightActors.Count + 1)) * (i + 1), true, "right");
            for (int i = 0; i < data.UseCases.Count; i++)
                posMap[data.UseCases[i].Id] = Tuple.Create(boundaryX + boundaryW / 2 - 12, 78.0 + i * ucRowH, false, "");

            for (int idx = 0; idx < data.Links.Count; idx++)
            {
                var lk = data.Links[idx];
                Tuple<double, double, bool, string> a, b;
                if (!posMap.TryGetValue(lk.From, out a) || !posMap.TryGetValue(lk.To, out b)) continue;
                if (lk.Kind == "association")
                {
                    double x1 = a.Item3 ? (a.Item4 == "left" ? a.Item1 + 18 : a.Item1 - 18) : (b.Item4 == "right" ? a.Item1 + 148 : a.Item1 - 148);
                    double x2 = b.Item3 ? (b.Item4 == "left" ? b.Item1 + 18 : b.Item1 - 18) : (a.Item4 == "left" ? b.Item1 - 148 : b.Item1 + 148);
                    sb.AppendFormat(CultureInfo.InvariantCulture, "<line x1=\"{0}\" y1=\"{1}\" x2=\"{2}\" y2=\"{3}\" stroke=\"#94a3b8\" stroke-width=\"1.8\"/>\n", F(x1), F(a.Item2), F(x2), F(b.Item2));
                }
                else
                {
                    string col = lk.Kind == "extend" ? "#fb7185" : "#34d399";
                    double x1 = a.Item1 + 134, x2 = b.Item1 + 134;
                    double bendX = boundaryX + boundaryW - 14 - (idx % 2) * 14;
                    sb.AppendFormat(CultureInfo.InvariantCulture, "<path d=\"M {0} {1} C {2} {1}, {2} {3}, {4} {3}\" fill=\"none\" stroke=\"{5}\" stroke-width=\"1.8\" stroke-dasharray=\"5,4\" marker-end=\"url(#ucArrow)\"/>\n", F(x1), F(a.Item2), F(bendX), F(b.Item2), F(x2), col);
                    sb.AppendFormat(CultureInfo.InvariantCulture, "<text x=\"{0}\" y=\"{1}\" text-anchor=\"end\" fill=\"{2}\" font-size=\"10.5\" font-weight=\"700\">{3}</text>\n", F(bendX - 6), F((a.Item2 + b.Item2) / 2 + 4), col, Esc(lk.Label));
                }
            }

            foreach (var a in data.Actors)
            {
                var p = posMap[a.Id];
                double x = p.Item1, y = p.Item2;
                sb.AppendFormat(CultureInfo.InvariantCulture, "<circle cx=\"{0}\" cy=\"{1}\" r=\"11\" fill=\"#0f172a\" stroke=\"#38bdf8\" stroke-width=\"2.2\"/>\n", F(x), F(y - 26));
                sb.AppendFormat(CultureInfo.InvariantCulture, "<line x1=\"{0}\" y1=\"{1}\" x2=\"{0}\" y2=\"{2}\" stroke=\"#38bdf8\" stroke-width=\"2.2\"/>\n", F(x), F(y - 15), F(y + 12));
                sb.AppendFormat(CultureInfo.InvariantCulture, "<line x1=\"{0}\" y1=\"{1}\" x2=\"{2}\" y2=\"{1}\" stroke=\"#38bdf8\" stroke-width=\"2.2\"/>\n", F(x - 16), F(y - 4), F(x + 16));
                sb.AppendFormat(CultureInfo.InvariantCulture, "<line x1=\"{0}\" y1=\"{1}\" x2=\"{2}\" y2=\"{3}\" stroke=\"#38bdf8\" stroke-width=\"2.2\"/>\n", F(x), F(y + 12), F(x - 13), F(y + 30));
                sb.AppendFormat(CultureInfo.InvariantCulture, "<line x1=\"{0}\" y1=\"{1}\" x2=\"{2}\" y2=\"{3}\" stroke=\"#38bdf8\" stroke-width=\"2.2\"/>\n", F(x), F(y + 12), F(x + 13), F(y + 30));
                var nameLines = (a.Name ?? "").Split('\n');
                for (int li = 0; li < nameLines.Length; li++)
                    sb.AppendFormat(CultureInfo.InvariantCulture, "<text x=\"{0}\" y=\"{1}\" text-anchor=\"middle\" fill=\"#e2e8f0\" font-size=\"11.5\" font-weight=\"700\">{2}</text>\n", F(x), F(y + 46 + li * 14), Esc(nameLines[li]));
            }

            foreach (var uc in data.UseCases)
            {
                var p = posMap[uc.Id];
                sb.AppendFormat(CultureInfo.InvariantCulture, "<ellipse cx=\"{0}\" cy=\"{1}\" rx=\"148\" ry=\"25\" fill=\"#172554\" stroke=\"#60a5fa\" stroke-width=\"2\"/>\n", F(p.Item1), F(p.Item2));
                sb.AppendFormat(CultureInfo.InvariantCulture, "<text x=\"{0}\" y=\"{1}\" text-anchor=\"middle\" fill=\"#f8fafc\" font-size=\"12\" font-weight=\"700\">{2}</text>\n", F(p.Item1), F(p.Item2 + 4), Esc(Java21DeepExplainer.Trunc(uc.Name, 26)));
            }

            sb.AppendLine("</svg>");
            return sb.ToString();
        }

        private static string BuildSequenceSvg(UmlSequenceDiagram data)
        {
            if (data == null || data.Lifelines.Count == 0) return "<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"600\" height=\"160\"></svg>";
            double colW = 166, topY = 24, msgStartY = 104, rowH = 44;
            double totalW = Math.Max(660, 44 + data.Lifelines.Count * colW);
            double totalH = Math.Max(360, msgStartY + data.Messages.Count * rowH + 64);

            var xById = new Dictionary<string, double>();
            for (int i = 0; i < data.Lifelines.Count; i++) xById[data.Lifelines[i].Id] = 30 + i * colW + colW / 2;

            var sb = new StringBuilder();
            sb.AppendFormat(CultureInfo.InvariantCulture, "<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 {0} {1}\" width=\"{0}\" height=\"{1}\">\n", F(totalW), F(totalH));
            sb.AppendLine("<defs><marker id=\"seqSolid\" markerWidth=\"10\" markerHeight=\"10\" refX=\"8\" refY=\"5\" orient=\"auto\"><path d=\"M1,1 L9,5 L1,9 Z\" fill=\"#38bdf8\"/></marker><marker id=\"seqOpen\" markerWidth=\"10\" markerHeight=\"10\" refX=\"8\" refY=\"5\" orient=\"auto\"><path d=\"M1,1 L8,5 L1,9\" fill=\"none\" stroke=\"#fbbf24\" stroke-width=\"1.8\"/></marker></defs>");
            sb.AppendFormat(CultureInfo.InvariantCulture, "<rect width=\"{0}\" height=\"{1}\" fill=\"#0a1020\"/>\n", F(totalW), F(totalH));

            foreach (var f in data.Fragments)
            {
                double y1 = msgStartY + f.StartIdx * rowH - 22;
                double y2 = msgStartY + f.EndIdx * rowH + 20;
                string col = f.Kind == "loop" ? "#fbbf24" : (f.Kind == "alt" ? "#a78bfa" : "#34d399");
                sb.AppendFormat(CultureInfo.InvariantCulture, "<rect x=\"20\" y=\"{0}\" width=\"{1}\" height=\"{2}\" rx=\"6\" fill=\"{3}\" fill-opacity=\"0.06\" stroke=\"{3}\" stroke-width=\"1.5\" stroke-dasharray=\"5,3\"/>\n", F(y1), F(totalW - 40), F(Math.Max(38, y2 - y1)), col);
                sb.AppendFormat(CultureInfo.InvariantCulture, "<polygon points=\"20,{0} 82,{0} 92,{1} 82,{2} 20,{2}\" fill=\"{3}\"/>\n", F(y1), F(y1 + 11), F(y1 + 21), col);
                sb.AppendFormat(CultureInfo.InvariantCulture, "<text x=\"51\" y=\"{0}\" text-anchor=\"middle\" fill=\"#0b1120\" font-size=\"11\" font-weight=\"800\">{1}</text>\n", F(y1 + 14), Esc(f.Kind));
                sb.AppendFormat(CultureInfo.InvariantCulture, "<text x=\"102\" y=\"{0}\" fill=\"{1}\" font-size=\"11\" font-weight=\"700\">[{2}]</text>\n", F(y1 + 15), col, Esc(f.Guard));
            }

            foreach (var ll in data.Lifelines)
            {
                double x = xById[ll.Id];
                bool isActor = ll.Stereotype.Contains("actor");
                sb.AppendFormat(CultureInfo.InvariantCulture, "<line x1=\"{0}\" y1=\"{1}\" x2=\"{0}\" y2=\"{2}\" stroke=\"#475569\" stroke-width=\"1.6\" stroke-dasharray=\"6,5\"/>\n", F(x), F(topY + 46), F(totalH - 22));
                sb.AppendFormat(CultureInfo.InvariantCulture, "<rect x=\"{0}\" y=\"{1}\" width=\"136\" height=\"46\" rx=\"8\" fill=\"{2}\" stroke=\"{3}\" stroke-width=\"2\"/>\n", F(x - 68), F(topY), isActor ? "#065f46" : "#1e3a8a", isActor ? "#34d399" : "#60a5fa");
                sb.AppendFormat(CultureInfo.InvariantCulture, "<text x=\"{0}\" y=\"{1}\" text-anchor=\"middle\" fill=\"#bae6fd\" font-size=\"10\">{2}</text>\n", F(x), F(topY + 16), Esc(ll.Stereotype));
                sb.AppendFormat(CultureInfo.InvariantCulture, "<text x=\"{0}\" y=\"{1}\" text-anchor=\"middle\" fill=\"#ffffff\" font-size=\"12\" font-weight=\"700\">{2}</text>\n", F(x), F(topY + 34), Esc(Java21DeepExplainer.Trunc(ll.Label, 18)));
            }

            for (int i = 0; i < data.Messages.Count; i++)
            {
                var m = data.Messages[i];
                double x1, x2;
                if (!xById.TryGetValue(m.From, out x1) || !xById.TryGetValue(m.To, out x2)) continue;
                double y = msgStartY + i * rowH;
                string labelTxt = m.Seq + ": " + m.Label;
                if (m.Kind == "self" || m.From == m.To)
                {
                    sb.AppendFormat(CultureInfo.InvariantCulture, "<rect x=\"{0}\" y=\"{1}\" width=\"10\" height=\"24\" rx=\"2\" fill=\"#38bdf8\" opacity=\"0.7\"/>\n", F(x1 - 5), F(y - 6));
                    sb.AppendFormat(CultureInfo.InvariantCulture, "<path d=\"M {0} {1} L {2} {1} L {2} {3} L {4} {3}\" fill=\"none\" stroke=\"#c084fc\" stroke-width=\"1.8\" marker-end=\"url(#seqSolid)\"/>\n", F(x1 + 5), F(y), F(x1 + 48), F(y + 18), F(x1 + 7));
                    sb.AppendFormat(CultureInfo.InvariantCulture, "<text x=\"{0}\" y=\"{1}\" fill=\"#e9d5ff\" font-size=\"11\" font-weight=\"600\">{2}</text>\n", F(x1 + 54), F(y + 12), Esc(Java21DeepExplainer.Trunc(labelTxt, 34)));
                }
                else
                {
                    bool isReply = m.Kind == "reply", isCreate = m.Kind == "create", isAsync = m.Kind == "async";
                    string col = isReply ? "#94a3b8" : (isCreate ? "#34d399" : (isAsync ? "#fbbf24" : "#38bdf8"));
                    string dash = (isReply || isCreate) ? " stroke-dasharray=\"5,4\"" : "";
                    string marker = (isReply || isAsync) ? "url(#seqOpen)" : "url(#seqSolid)";
                    double dir = x2 > x1 ? 1 : -1;
                    sb.AppendFormat(CultureInfo.InvariantCulture, "<rect x=\"{0}\" y=\"{1}\" width=\"10\" height=\"20\" rx=\"2\" fill=\"{2}\" opacity=\"0.45\"/>\n", F(x2 - 5), F(y - 4), col);
                    sb.AppendFormat(CultureInfo.InvariantCulture, "<line x1=\"{0}\" y1=\"{1}\" x2=\"{2}\" y2=\"{1}\" stroke=\"{3}\" stroke-width=\"2\"{4} marker-end=\"{5}\"/>\n", F(x1 + dir * 5), F(y), F(x2 - dir * 7), col, dash, marker);
                    sb.AppendFormat(CultureInfo.InvariantCulture, "<text x=\"{0}\" y=\"{1}\" text-anchor=\"middle\" fill=\"{2}\" font-size=\"11\" font-weight=\"700\">{3}</text>\n", F((x1 + x2) / 2), F(y - 7), col, Esc(labelTxt));
                }
            }

            sb.AppendLine("</svg>");
            return sb.ToString();
        }

        private static string BuildActivitySvg(UmlActivityDiagram data)
        {
            if (data == null || data.Nodes.Count == 0) return "<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"600\" height=\"160\"></svg>";
            double laneW = 240, stepH = 78;
            double totalW = Math.Max(720, data.Swimlanes.Count * laneW + 20);
            double totalH = Math.Max(380, 90 + data.Nodes.Count * stepH);

            var sb = new StringBuilder();
            sb.AppendFormat(CultureInfo.InvariantCulture, "<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 {0} {1}\" width=\"{0}\" height=\"{1}\">\n", F(totalW), F(totalH));
            sb.AppendLine("<defs><marker id=\"actArrow\" markerWidth=\"10\" markerHeight=\"10\" refX=\"8\" refY=\"5\" orient=\"auto\"><path d=\"M1,1 L9,5 L1,9 Z\" fill=\"#64748b\"/></marker><marker id=\"actArrowWarn\" markerWidth=\"10\" markerHeight=\"10\" refX=\"8\" refY=\"5\" orient=\"auto\"><path d=\"M1,1 L9,5 L1,9 Z\" fill=\"#fbbf24\"/></marker></defs>");
            sb.AppendFormat(CultureInfo.InvariantCulture, "<rect width=\"{0}\" height=\"{1}\" fill=\"#0a1020\"/>\n", F(totalW), F(totalH));

            for (int idx = 0; idx < data.Swimlanes.Count; idx++)
            {
                double lx = 10 + idx * laneW;
                sb.AppendFormat(CultureInfo.InvariantCulture, "<rect x=\"{0}\" y=\"12\" width=\"{1}\" height=\"{2}\" fill=\"{3}\" stroke=\"#26344f\" stroke-width=\"1.5\"/>\n", F(lx), F(laneW), F(totalH - 24), idx % 2 == 0 ? "#0d1528" : "#101a30");
                sb.AppendFormat(CultureInfo.InvariantCulture, "<rect x=\"{0}\" y=\"12\" width=\"{1}\" height=\"34\" fill=\"#172544\" stroke=\"#3b5280\" stroke-width=\"1.2\"/>\n", F(lx), F(laneW));
                sb.AppendFormat(CultureInfo.InvariantCulture, "<text x=\"{0}\" y=\"34\" text-anchor=\"middle\" fill=\"#7dd3fc\" font-size=\"12.5\" font-weight=\"800\">{1}</text>\n", F(lx + laneW / 2), Esc(data.Swimlanes[idx].Title));
            }

            var nPos = new Dictionary<string, Tuple<double, double, UmlActivityNode>>();
            for (int idx = 0; idx < data.Nodes.Count; idx++)
            {
                var nd = data.Nodes[idx];
                int li = Math.Max(0, Math.Min(data.Swimlanes.Count - 1, nd.Lane));
                nPos[nd.Id] = Tuple.Create(10 + li * laneW + laneW / 2, 76 + idx * stepH, nd);
            }

            foreach (var e in data.Edges)
            {
                Tuple<double, double, UmlActivityNode> a, b;
                if (!nPos.TryGetValue(e.From, out a) || !nPos.TryGetValue(e.To, out b)) continue;
                if (e.Kind == "loop" && e.From == e.To)
                {
                    sb.AppendFormat(CultureInfo.InvariantCulture, "<path d=\"M {0} {1} C {2} {3}, {2} {4}, {0} {5}\" fill=\"none\" stroke=\"#fbbf24\" stroke-width=\"2\" stroke-dasharray=\"5,3\" marker-end=\"url(#actArrowWarn)\"/>\n",
                        F(a.Item1 + 36), F(a.Item2 - 6), F(a.Item1 + 104), F(a.Item2 - 26), F(a.Item2 + 26), F(a.Item2 + 6));
                }
                else
                {
                    double y1 = a.Item2 + (a.Item3.Kind == "initial" ? 13 : ((a.Item3.Kind == "fork" || a.Item3.Kind == "join") ? 8 : 24));
                    double y2 = b.Item2 - (b.Item3.Kind == "final" ? 16 : ((b.Item3.Kind == "fork" || b.Item3.Kind == "join") ? 8 : 24));
                    double midY = (y1 + y2) / 2;
                    string col = e.Kind == "exception" ? "#fb7185" : "#64748b";
                    string dash = e.Kind == "exception" ? " stroke-dasharray=\"5,4\"" : "";
                    sb.AppendFormat(CultureInfo.InvariantCulture, "<path d=\"M {0} {1} C {0} {2}, {3} {2}, {3} {4}\" fill=\"none\" stroke=\"{5}\" stroke-width=\"2\"{6} marker-end=\"url(#actArrow)\"/>\n",
                        F(a.Item1), F(y1), F(midY), F(b.Item1), F(y2), col, dash);
                    if (!string.IsNullOrEmpty(e.Guard))
                        sb.AppendFormat(CultureInfo.InvariantCulture, "<text x=\"{0}\" y=\"{1}\" fill=\"#fde68a\" font-size=\"10.5\" font-weight=\"700\">{2}</text>\n", F((a.Item1 + b.Item1) / 2 + 8), F(midY + 3), Esc(e.Guard));
                }
            }

            foreach (var p in nPos.Values)
            {
                double x = p.Item1, y = p.Item2;
                var nd = p.Item3;
                if (nd.Kind == "initial")
                {
                    sb.AppendFormat(CultureInfo.InvariantCulture, "<circle cx=\"{0}\" cy=\"{1}\" r=\"12\" fill=\"#34d399\" stroke=\"#ecfdf5\" stroke-width=\"2\"/>\n", F(x), F(y));
                    sb.AppendFormat(CultureInfo.InvariantCulture, "<text x=\"{0}\" y=\"{1}\" fill=\"#a7f3d0\" font-size=\"11\" font-weight=\"700\">{2}</text>\n", F(x + 20), F(y + 4), Esc(nd.Label));
                }
                else if (nd.Kind == "final")
                {
                    sb.AppendFormat(CultureInfo.InvariantCulture, "<circle cx=\"{0}\" cy=\"{1}\" r=\"14\" fill=\"none\" stroke=\"#818cf8\" stroke-width=\"2.5\"/><circle cx=\"{0}\" cy=\"{1}\" r=\"8\" fill=\"#818cf8\"/>\n", F(x), F(y));
                    sb.AppendFormat(CultureInfo.InvariantCulture, "<text x=\"{0}\" y=\"{1}\" fill=\"#c7d2fe\" font-size=\"11\" font-weight=\"700\">{2}</text>\n", F(x + 22), F(y + 4), Esc(nd.Label));
                }
                else if (nd.Kind == "decision")
                {
                    sb.AppendFormat(CultureInfo.InvariantCulture, "<polygon points=\"{0},{1} {2},{3} {0},{4} {5},{3}\" fill=\"#78350f\" stroke=\"#fbbf24\" stroke-width=\"2\"/>\n", F(x), F(y - 24), F(x + 36), F(y), F(y + 24), F(x - 36));
                    sb.AppendFormat(CultureInfo.InvariantCulture, "<text x=\"{0}\" y=\"{1}\" text-anchor=\"middle\" fill=\"#fef3c7\" font-size=\"10.5\" font-weight=\"700\">◇ 決策</text>\n", F(x), F(y + 4));
                }
                else if (nd.Kind == "fork" || nd.Kind == "join")
                {
                    sb.AppendFormat(CultureInfo.InvariantCulture, "<rect x=\"{0}\" y=\"{1}\" width=\"172\" height=\"12\" rx=\"4\" fill=\"#38bdf8\" stroke=\"#e0f2fe\" stroke-width=\"1.5\"/>\n", F(x - 86), F(y - 6));
                    sb.AppendFormat(CultureInfo.InvariantCulture, "<text x=\"{0}\" y=\"{1}\" text-anchor=\"middle\" fill=\"#7dd3fc\" font-size=\"11\" font-weight=\"700\">{2}</text>\n", F(x), F(y - 11), Esc(nd.Label));
                }
                else
                {
                    sb.AppendFormat(CultureInfo.InvariantCulture, "<rect x=\"{0}\" y=\"{1}\" width=\"208\" height=\"44\" rx=\"18\" fill=\"#1e293b\" stroke=\"#60a5fa\" stroke-width=\"1.8\"/>\n", F(x - 104), F(y - 22));
                    sb.AppendFormat(CultureInfo.InvariantCulture, "<text x=\"{0}\" y=\"{1}\" text-anchor=\"middle\" fill=\"#f8fafc\" font-size=\"11.5\" font-weight=\"700\">{2}</text>\n", F(x), F(y - 3), Esc(nd.Label));
                    sb.AppendFormat(CultureInfo.InvariantCulture, "<text x=\"{0}\" y=\"{1}\" text-anchor=\"middle\" fill=\"#94a3b8\" font-size=\"10\">{2}</text>\n", F(x), F(y + 13), Esc(Java21DeepExplainer.Trunc(nd.Sublabel, 26)));
                }
            }

            sb.AppendLine("</svg>");
            return sb.ToString();
        }
    }
}
