"""Deep Java SE 21 Code Analyzer, Line-by-Line Novice Explainer, Flowchart Generator,
Stack/Heap Memory Step Simulator, Class/Record Diagram Extractor & Dynamic Quiz Builder.
"""
from __future__ import annotations

import math
import re
from typing import Any, Callable

from .java21_deep_explainer import (
    RE_CLASS as DEEP_RE_CLASS,
    RE_CTOR as DEEP_RE_CTOR,
    RE_METHOD as DEEP_RE_METHOD,
    build_code_sections,
    explain_line_deep,
    line_opens_block,
)
from .java21_samples import CONCEPT_MAP
from .java21_uml_engine import build_full_uml_suite

PRIMITIVE_TYPES = {"byte", "short", "int", "long", "float", "double", "boolean", "char"}

# Regex helpers for Java SE 21 syntax
RE_IMPORT = re.compile(r"^\s*import\s+(static\s+)?([\w.*]+)\s*;")
RE_PACKAGE = re.compile(r"^\s*package\s+([\w.]+)\s*;")
RE_RECORD = re.compile(r"^\s*(?:public\s+|private\s+|protected\s+|static\s+|final\s+)*record\s+(\w+)\s*\(([^)]*)\)(?:\s+implements\s+([^{]+))?")
RE_CLASS = re.compile(r"^\s*(?:public\s+|private\s+|protected\s+|abstract\s+|final\s+|static\s+|sealed\s+|non-sealed\s+)*(class|interface|enum)\s+(\w+)(?:<[^>]+>)?(?:\s+extends\s+([\w.<>,\s]+?))?(?:\s+implements\s+([\w.<>,\s]+?))?(?:\s+permits\s+([\w.<>,\s]+?))?\s*\{")
RE_METHOD = re.compile(r"^\s*(?:public|private|protected|static|final|synchronized|abstract|default|\s)*([\w<>\[\]?]+)\s+(\w+)\s*\(([^)]*)\)\s*(?:throws\s+[\w,\s]+)?\s*\{")
RE_FOR = re.compile(r"^\s*for\s*\(([^;]*);([^;]*);([^)]*)\)")
RE_FOREACH = re.compile(r"^\s*for\s*\(\s*([\w<>\[\]]+)\s+(\w+)\s*:\s*([^)]+)\)")
RE_WHILE = re.compile(r"^\s*while\s*\((.+)\)")
RE_IF = re.compile(r"^\s*(?:else\s+)?if\s*\((.+)\)")
RE_ELSE = re.compile(r"^\s*\}?\s*else\s*\{")
RE_SWITCH = re.compile(r"^\s*(?:return\s+)?(?:[\w<>]+\s+\w+\s*=\s*)?switch\s*\((.+)\)")
RE_CASE = re.compile(r"^\s*case\s+(.+?)(?:->|:)")
RE_TRY = re.compile(r"^\s*try\s*(\([^)]*\))?\s*\{")
RE_CATCH = re.compile(r"^\s*\}?\s*catch\s*\(([^)]+)\)")
RE_RETURN = re.compile(r"^\s*return\b(.*);")
RE_PRINT = re.compile(r"System\.out\.(println|print|printf)\s*\((.*)\)\s*;")
RE_VAR_DECL = re.compile(r"^\s*(?:final\s+)?(var|String|int|long|double|float|boolean|char|byte|short|[A-Z][\w<>\[\], ?]*)\s+(\w+)\s*=\s*(.+);$")
RE_ASSIGN = re.compile(r"^\s*([\w.]+)\s*(=|\+=|-=|\*=|/=)\s*(.+);$")
RE_LIST_CALL = re.compile(r"^\s*(\w+)\.(add|addFirst|addLast|remove|put)\s*\((.*)\)\s*;")


def _strip_inline_comment(line: str) -> str:
    in_str = False
    out = []
    i = 0
    while i < len(line):
        ch = line[i]
        if ch == '"' and (i == 0 or line[i - 1] != "\\"):
            in_str = not in_str
        if not in_str and ch == "/" and i + 1 < len(line) and line[i + 1] == "/":
            break
        out.append(ch)
        i += 1
    return "".join(out).strip()


def _detect_concepts_and_pitfalls(code: str) -> tuple[list[dict[str, Any]], list[dict[str, str]], list[dict[str, str]]]:
    """Identify Java SE 21 concepts, modern Java 21 highlights, and beginner pitfalls."""
    found_ids: list[str] = []

    def add(cid: str) -> None:
        if cid not in found_ids and cid in CONCEPT_MAP:
            found_ids.append(cid)

    if re.search(r"\b(?:int|double|float|long|boolean|char|String)\s+\w+", code):
        add("variables_types")
    if re.search(r"\bvar\s+\w+\s*=", code):
        add("var_inference")
    if re.search(r"\bif\s*\(", code):
        add("control_flow")
    if re.search(r"\b(?:for|while)\s*\(", code):
        add("loops")
    if re.search(r"\b(?:void|int|double|String|boolean|List|Map|[A-Z]\w*)\s+\w+\s*\([^)]*\)\s*\{", code):
        add("methods")
    if re.search(r"\bclass\s+\w+", code) or re.search(r"\bnew\s+[A-Z]\w*\s*\(", code):
        add("oop_classes")
    if re.search(r"\b(?:extends|implements|interface)\b", code):
        add("oop_inheritance")
    if re.search(r"\b(?:List|ArrayList|Map|HashMap|Set|HashSet|Collections)\b", code):
        add("collections")
    if re.search(r"\b(?:try|catch|finally|throw|throws)\b", code):
        add("exceptions")
    if re.search(r"<[A-Z]\w*(?:,\s*[A-Z]\w*)*>", code):
        add("generics")
    if "->" in code and (".stream()" in code or "filter(" in code or "map(" in code or "forEach(" in code):
        add("lambda_stream")
    if re.search(r"\bOptional\b", code):
        add("optional_null")
    if '"""' in code:
        add("text_blocks")
    if re.search(r"\brecord\s+\w+\s*\(", code):
        add("java21_record")
    if re.search(r"\bsealed\s+(?:class|interface)\b", code) or re.search(r"\bpermits\b", code):
        add("java21_sealed")
    if re.search(r"\bswitch\s*\([^)]+\)\s*\{", code) and ("->" in code or re.search(r"\bcase\s+[A-Z]\w*", code)):
        add("java21_pattern_switch")
    if re.search(r"\.(?:getFirst|getLast|addFirst|addLast|removeFirst|removeLast|reversed)\s*\(", code):
        add("java21_sequenced")
    if re.search(r"(?:Thread\.ofVirtual|newVirtualThreadPerTaskExecutor|startVirtualThread)", code):
        add("java21_virtual_threads")

    if not found_ids:
        add("variables_types")

    concepts = [dict(CONCEPT_MAP[cid]) for cid in found_ids]

    # Java 21 Modern Highlights
    highlights: list[dict[str, str]] = []
    if "java21_record" in found_ids:
        highlights.append({
            "badge": "Java 21 Record",
            "title": "不可變資料載體（零樣板程式碼）",
            "detail": "record 自動生成建構子、存取器、equals/hashCode/toString，所有欄位皆為 final 不可修改，非常適合 DTO 與領域值物件。",
        })
    if "java21_sealed" in found_ids:
        highlights.append({
            "badge": "Java 21 Sealed",
            "title": "密封型別階層（編譯期窮舉安全）",
            "detail": "sealed + permits 鎖定只允許指定子型別實作，搭配 switch 時編譯器會幫你檢查是否漏掉任何一種情況！",
        })
    if "java21_pattern_switch" in found_ids:
        highlights.append({
            "badge": "Java 21 Pattern Switch",
            "title": "模式比對與 Record 解構",
            "detail": "switch 可直接依物件真實型別分流、解構 Record 內部欄位（如 case Circle(double r)），並用 when 加上精準守衛條件。",
        })
    if "java21_sequenced" in found_ids:
        highlights.append({
            "badge": "Java 21 Sequenced Collections",
            "title": "統一頭尾操作 API",
            "detail": "Java 21 新增 getFirst() / getLast() / reversed()，告別過去容易寫錯的 list.get(list.size() - 1)！",
        })
    if "java21_virtual_threads" in found_ids:
        highlights.append({
            "badge": "Java 21 Virtual Threads",
            "title": "Project Loom 虛擬執行緒",
            "detail": "由 JVM 排程的超輕量執行緒，寫起來像傳統同步程式碼一樣簡單，卻能輕鬆撐起高併發網路與 I/O 任務。",
        })
    if "text_blocks" in found_ids:
        highlights.append({
            "badge": "Modern Java",
            "title": "Text Blocks 三引號多行字串",
            "detail": "保留自然排版與換行，大幅提升 JSON、SQL 與報表模板可讀性。",
        })

    # Beginner Pitfall Detector
    pitfalls: list[dict[str, str]] = []
    if re.search(r'==\s*"[^"]*"|"[^"]*"\s*==', code):
        pitfalls.append({
            "severity": "warn",
            "title": "字串比較注意：避免使用 ==，建議改用 .equals()",
            "detail": "在 Java 中，== 比較的是 Stack 裡的記憶體參考位址而非文字內容；比較 String 內容應使用 Objects.equals(a, b) 或 \"常數\".equals(變數)。",
        })
    if re.search(r"List\.of\([^)]*\)", code) and re.search(r"\.add\s*\(", code):
        pitfalls.append({
            "severity": "warn",
            "title": "List.of(...) 建立的是不可變集合",
            "detail": "對 List.of(...) 回傳的清單呼叫 .add() 或 .remove() 會拋出 UnsupportedOperationException；若需修改請改用 new ArrayList<>(List.of(...))。",
        })
    if re.search(r"catch\s*\([^)]+\)\s*\{\s*\}", code):
        pitfalls.append({
            "severity": "warn",
            "title": "偵測到空白的 catch 區塊",
            "detail": "吞掉例外會讓錯誤消失無蹤難以除錯，建議至少記錄日誌或重新拋出明確例外。",
        })
    if re.search(r"\b\d+\s*/\s*\d+\b", code) and "double" in code:
        pitfalls.append({
            "severity": "tip",
            "title": "整數除法小叮嚀",
            "detail": "Java 中兩個整數相除（如 5 / 2）會無條件捨去小數得 2；若要保留小數請寫成 5.0 / 2。",
        })
    if "java21_record" in found_ids:
        pitfalls.append({
            "severity": "tip",
            "title": "Record 存取器沒有 get 前綴",
            "detail": "Java record 的欄位讀取方法是 p.radius() 而非 p.getRadius()，且無法事後修改欄位值。",
        })

    return concepts, highlights, pitfalls


def _extract_class_diagram(lines: list[str]) -> dict[str, Any]:
    """Extract classes, records, interfaces, enums, fields, methods, and UML relationships (K&R + Allman braces)."""
    entities: list[dict[str, Any]] = []
    relations: list[dict[str, str]] = []
    current_entity: dict[str, Any] | None = None
    pending_entity: dict[str, Any] | None = None
    brace_depth = 0
    entity_depth = 0

    for idx, raw in enumerate(lines, start=1):
        clean = _strip_inline_comment(raw)
        if not clean:
            continue

        # Handle Allman-style opening '{' on its own line
        if pending_entity is not None and clean.startswith("{"):
            brace_depth += clean.count("{") - clean.count("}")
            current_entity = pending_entity
            entity_depth = brace_depth
            pending_entity = None
            continue

        # Record declaration (often single-line)
        mr = RE_RECORD.match(clean)
        if mr:
            rname = mr.group(1)
            params = [p.strip() for p in mr.group(2).split(",") if p.strip()]
            impls = [x.strip() for x in (mr.group(3) or "").split(",") if x.strip()]
            ent = {
                "name": rname,
                "kind": "record",
                "line_no": idx,
                "fields": params,
                "methods": [p.split()[-1] + "()" for p in params if len(p.split()) >= 2],
                "modifiers": ["record", "final"],
            }
            entities.append(ent)
            for imp in impls:
                clean_imp = re.sub(r"<.*>", "", imp).strip()
                if clean_imp:
                    relations.append({"from": rname, "to": clean_imp, "kind": "implements"})
            if "{" in clean and "}" not in clean:
                current_entity = ent
                entity_depth = brace_depth + 1
            brace_depth += clean.count("{") - clean.count("}")
            continue

        mc = DEEP_RE_CLASS.match(clean)
        if mc:
            ckind = mc.group(2)
            cname = mc.group(3)
            ext = (mc.group(4) or "").strip()
            impl = (mc.group(5) or "").strip()
            permits = (mc.group(6) or "").strip()
            mods = mc.group(1).split()
            mods.append(ckind)

            ent = {
                "name": cname,
                "kind": "sealed " + ckind if "sealed" in mods else ckind,
                "line_no": idx,
                "fields": [],
                "methods": [],
                "modifiers": mods,
            }
            entities.append(ent)

            if ext:
                for p in ext.split(","):
                    pn = re.sub(r"<.*>", "", p).strip()
                    if pn:
                        relations.append({"from": cname, "to": pn, "kind": "extends"})
            if impl:
                for p in impl.split(","):
                    pn = re.sub(r"<.*>", "", p).strip()
                    if pn:
                        relations.append({"from": cname, "to": pn, "kind": "implements"})
            if permits:
                for p in permits.split(","):
                    pn = re.sub(r"<.*>", "", p).strip()
                    if pn:
                        relations.append({"from": cname, "to": pn, "kind": "permits"})

            if "{" in clean:
                brace_depth += clean.count("{") - clean.count("}")
                current_entity = ent
                entity_depth = brace_depth
                if brace_depth < entity_depth:
                    current_entity = None
            elif line_opens_block(clean, idx, lines):
                pending_entity = ent
            continue

        # Inside a class/interface body (depth == entity_depth)
        if current_entity is not None and brace_depth == entity_depth:
            ctor_m = DEEP_RE_CTOR.match(clean)
            if ctor_m and ctor_m.group(2) == current_entity["name"] and line_opens_block(clean, idx, lines):
                current_entity["methods"].append(f"«建構子» {ctor_m.group(2)}({ctor_m.group(3).strip()})")
            else:
                mm = DEEP_RE_METHOD.match(clean)
                if mm and mm.group(3) not in ("if", "for", "while", "switch", "catch", "try", "synchronized") and line_opens_block(clean, idx, lines):
                    sig = f"{mm.group(3)}({mm.group(4).strip()}) : {mm.group(2).strip()}"
                    current_entity["methods"].append(sig)
                else:
                    fld_m = re.match(r"^\s*(?:public|private|protected|static|final|\s)*([\w<>\[\]]+)\s+(\w+)\s*(?:=[^;]+)?;", clean)
                    if fld_m and fld_m.group(1) not in ("return", "package", "import", "throw"):
                        current_entity["fields"].append(f"{fld_m.group(1)} {fld_m.group(2)}")

        brace_depth += clean.count("{") - clean.count("}")
        if current_entity is not None and brace_depth < entity_depth:
            current_entity = None

    return {"entities": entities, "relations": relations}


def _explain_lines_and_build_flowchart(lines: list[str]) -> tuple[list[dict[str, Any]], dict[str, Any]]:
    """Produce deep line-by-line novice explanations (with syntax breakdown & JVM mechanics) AND SVG flowchart."""
    explanations: list[dict[str, Any]] = []
    fc_nodes: list[dict[str, Any]] = [{"id": "n_start", "line_no": 1, "kind": "start", "label": "程式開始", "sublabel": "JVM 啟動進入點"}]
    fc_edges: list[dict[str, str]] = []
    last_node_id = "n_start"
    node_seq = 1

    def add_fc_node(line_no: int, kind: str, label: str, sublabel: str = "", edge_label: str = "") -> str:
        nonlocal node_seq, last_node_id
        nid = f"n_{node_seq}"
        node_seq += 1
        fc_nodes.append({
            "id": nid,
            "line_no": line_no,
            "kind": kind,
            "label": label[:34],
            "sublabel": sublabel[:46],
        })
        fc_edges.append({"from": last_node_id, "to": nid, "label": edge_label, "kind": "normal"})
        last_node_id = nid
        return nid

    brace_depth = 0
    class_stack: list[tuple[str, int]] = []  # (class_name, body_depth)
    pending_class_name: str | None = None
    in_main_or_method = False

    for line_no, raw in enumerate(lines, start=1):
        clean = _strip_inline_comment(raw)
        if not clean or clean in ("{", "}", "};", ");", "});"):
            brace_depth += clean.count("{") - clean.count("}")
            if pending_class_name is not None and "{" in clean:
                class_stack.append((pending_class_name, brace_depth))
                pending_class_name = None
            while class_stack and brace_depth < class_stack[-1][1]:
                class_stack.pop()
            continue

        enclosing_class = class_stack[-1][0] if class_stack else None
        in_member_scope = bool(class_stack and brace_depth == class_stack[-1][1])

        detail = explain_line_deep(
            line_no,
            raw,
            clean,
            enclosing_class=enclosing_class,
            in_member_scope=in_member_scope,
            all_lines=lines,
        )
        fc_spec = detail.pop("_fc_spec", None)

        if detail["category"] in ("method", "constructor"):
            in_main_or_method = True

        # Update class scope stack (supports both K&R '{' and Allman next-line '{')
        if detail["category"] == "class":
            mc = DEEP_RE_CLASS.match(clean)
            if mc:
                if "{" in clean:
                    new_depth = brace_depth + clean.count("{") - clean.count("}")
                    class_stack.append((mc.group(3), new_depth))
                elif line_opens_block(clean, line_no, lines):
                    pending_class_name = mc.group(3)
        brace_depth += clean.count("{") - clean.count("}")
        while class_stack and brace_depth < class_stack[-1][1]:
            class_stack.pop()

        if fc_spec and (in_main_or_method or fc_spec.get("kind") in ("type", "method")) and len(fc_nodes) < 26:
            nid = add_fc_node(
                line_no,
                str(fc_spec.get("kind", "process")),
                str(fc_spec.get("label", clean[:32])),
                str(fc_spec.get("sublabel", "")),
                str(fc_spec.get("edge_label", "")),
            )
            if fc_spec.get("is_loop"):
                fc_edges.append({"from": nid, "to": nid, "label": "重複下一圈", "kind": "loop"})

        explanations.append(detail)

    # Add End node
    fc_nodes.append({"id": "n_end", "line_no": len(lines), "kind": "end", "label": "程式結束", "sublabel": "釋放 Stack 記憶體"})
    fc_edges.append({"from": last_node_id, "to": "n_end", "label": "", "kind": "normal"})

    for idx, nd in enumerate(fc_nodes):
        nd["x"] = 220
        nd["y"] = 44 + idx * 82

    return explanations, {"nodes": fc_nodes, "edges": fc_edges, "height": max(260, 100 + len(fc_nodes) * 82)}


def _eval_simple_expr(expr: str, env: dict[str, Any], heap: dict[str, dict[str, Any]]) -> Any:
    """Safely evaluate basic Java expressions for realistic beginner step-by-step Stack/Heap simulation."""
    s = expr.strip()
    if not s:
        return ""
    if s == "true":
        return True
    if s == "false":
        return False
    if s == "null":
        return None
    if re.match(r'^"[^"]*"$', s):
        return s[1:-1]
    if re.match(r"^-?\d+$", s):
        return int(s)
    if re.match(r"^-?\d+\.\d+$", s):
        return float(s)

    # Object field lookup e.g. acc.balance / acc.owner
    if re.match(r"^\w+\.\w+$", s):
        obj_name, fld = s.split(".", 1)
        val = env.get(obj_name)
        if isinstance(val, dict) and val.get("__ref__") in heap:
            return heap[val["__ref__"]]["fields"].get(fld, f"{obj_name}.{fld}")

    # Sequenced collection helpers: list.getFirst(), list.getLast(), list.reversed()
    m_seq = re.match(r"^(\w+)\.(getFirst|getLast|reversed)\(\)$", s)
    if m_seq:
        v = env.get(m_seq.group(1))
        if isinstance(v, dict) and v.get("__ref__") in heap:
            items = heap[v["__ref__"]].get("items", [])
            op = m_seq.group(2)
            if op == "getFirst":
                return items[0] if items else "null"
            if op == "getLast":
                return items[-1] if items else "null"
            if op == "reversed":
                return list(reversed(items))

    # String concatenation / arithmetic with '+'
    if "+" in s and not s.startswith("new "):
        parts = []
        cur = []
        in_q = False
        depth = 0
        for ch in s:
            if ch == '"':
                in_q = not in_q
            elif not in_q:
                if ch in "([":
                    depth += 1
                elif ch in ")]":
                    depth -= 1
                elif ch == "+" and depth == 0:
                    parts.append("".join(cur).strip())
                    cur = []
                    continue
            cur.append(ch)
        if cur:
            parts.append("".join(cur).strip())
        if len(parts) > 1:
            evaled = [_eval_simple_expr(p, env, heap) for p in parts]
            if any(isinstance(x, str) for x in evaled):
                return "".join(str(x) for x in evaled)
            try:
                return sum(evaled)
            except Exception:
                return "".join(str(x) for x in evaled)

    # Simple arithmetic (*, /, -)
    for op_sym, fn in (("*", lambda a, b: a * b), ("/", lambda a, b: a / b if b else 0), ("-", lambda a, b: a - b)):
        if op_sym in s and '"' not in s and not s.startswith("new "):
            pieces = s.split(op_sym, 1)
            lhs = _eval_simple_expr(pieces[0], env, heap)
            rhs = _eval_simple_expr(pieces[1], env, heap)
            if isinstance(lhs, (int, float)) and isinstance(rhs, (int, float)):
                return round(fn(lhs, rhs), 2)

    # Variable lookup
    if s in env:
        val = env[s]
        if isinstance(val, dict) and val.get("__ref__") in heap:
            hobj = heap[val["__ref__"]]
            return hobj.get("items") if "items" in hobj else hobj.get("summary", s)
        return val

    # Simple method call describe(s1) -> readable simulated preview
    m_call = re.match(r"^(\w+)\(([^)]*)\)$", s)
    if m_call:
        arg_raw = m_call.group(2).strip()
        arg_val = _eval_simple_expr(arg_raw, env, heap) if arg_raw else ""
        return f"{m_call.group(1)}({arg_val})"

    return s


def _simulate_memory_trace(lines: list[str], class_diagram: dict[str, Any]) -> list[dict[str, Any]]:
    """Simulate step-by-step execution capturing live Stack variables, Heap objects, and Console output."""
    # Locate main() body if present; otherwise trace entire snippet
    start_idx = 0
    for i, ln in enumerate(lines):
        if re.search(r"\bmain\s*\(", ln):
            start_idx = i + 1
            break

    record_fields_map: dict[str, list[str]] = {}
    for ent in class_diagram.get("entities", []):
        fnames = [f.split()[-1] for f in ent.get("fields", []) if f.split()]
        record_fields_map[ent["name"]] = fnames

    env: dict[str, Any] = {}
    var_types: dict[str, str] = {}
    heap: dict[str, dict[str, Any]] = {}
    console_out: list[str] = []
    trace: list[dict[str, Any]] = []
    heap_seq = 1

    def alloc_heap(type_name: str, summary: str, fields: dict[str, Any] | None = None, items: list[Any] | None = None) -> str:
        nonlocal heap_seq
        hid = f"0x{1000 + heap_seq * 16:04X}"
        heap_seq += 1
        obj: dict[str, Any] = {"id": hid, "type_name": type_name, "summary": summary, "fields": fields or {}}
        if items is not None:
            obj["items"] = items
        heap[hid] = obj
        return hid

    def snapshot(line_no: int, code_line: str, action: str, highlight_heap_id: str | None = None) -> None:
        if len(trace) >= 36:
            return
        stack_vars = []
        for k, v in env.items():
            if isinstance(v, dict) and "__ref__" in v:
                stack_vars.append({
                    "name": k,
                    "type": var_types.get(k, "Object"),
                    "value": f"→ {v['__ref__']}",
                    "is_ref": True,
                    "heap_id": v["__ref__"],
                })
            else:
                stack_vars.append({
                    "name": k,
                    "type": var_types.get(k, type(v).__name__),
                    "value": repr(v) if isinstance(v, str) else str(v),
                    "is_ref": False,
                    "heap_id": None,
                })

        heap_list = []
        for hid, hobj in heap.items():
            copy_obj = {
                "id": hid,
                "type_name": hobj["type_name"],
                "summary": hobj["summary"],
                "fields": dict(hobj.get("fields") or {}),
                "items": list(hobj["items"]) if "items" in hobj else None,
                "highlight": hid == highlight_heap_id,
            }
            heap_list.append(copy_obj)

        trace.append({
            "step": len(trace) + 1,
            "line_no": line_no,
            "code": code_line.strip(),
            "action": action,
            "stack_frames": [{"name": "main(String[] args)", "vars": stack_vars}],
            "heap_objects": heap_list,
            "console_output": list(console_out),
        })

    # Walk lines in main()
    i = start_idx
    while i < len(lines) and len(trace) < 34:
        raw = lines[i]
        clean = _strip_inline_comment(raw)
        line_no = i + 1
        i += 1
        if not clean or clean in ("{", "}", "};"):
            continue

        # Handle simple counted for-loop unrolling (up to 5 iterations for visual clarity!)
        mf = RE_FOR.match(clean)
        if mf:
            init_s, cond_s, step_s = mf.group(1).strip(), mf.group(2).strip(), mf.group(3).strip()
            # Collect body block lines
            body_lines: list[tuple[int, str]] = []
            depth = clean.count("{") - clean.count("}")
            while i < len(lines) and depth > 0:
                bl = _strip_inline_comment(lines[i])
                depth += bl.count("{") - bl.count("}")
                if depth > 0 and bl and bl not in ("{", "}"):
                    body_lines.append((i + 1, bl))
                i += 1

            m_init = re.match(r"(?:int|var)\s+(\w+)\s*=\s*(\d+)", init_s)
            m_cond = re.match(r"(\w+)\s*(<=|<)\s*(\d+)", cond_s)
            if m_init and m_cond and m_init.group(1) == m_cond.group(1):
                loop_var = m_init.group(1)
                start_v = int(m_init.group(2))
                end_v = int(m_cond.group(3))
                inclusive = m_cond.group(2) == "<="
                limit = end_v if inclusive else end_v - 1
                var_types[loop_var] = "int"
                for iter_val in range(start_v, min(limit + 1, start_v + 5)):
                    env[loop_var] = iter_val
                    snapshot(line_no, clean, f"進入迴圈第 {iter_val} 圈：{loop_var} = {iter_val}")
                    for bl_no, bl_code in body_lines:
                        _exec_single_statement(bl_no, bl_code, env, var_types, heap, console_out, record_fields_map, alloc_heap, snapshot)
            else:
                snapshot(line_no, clean, f"執行迴圈 ({cond_s})")
            continue

        # Handle simple if/else condition evaluation
        mi = RE_IF.match(clean)
        if mi:
            cond_txt = mi.group(1).strip()
            cond_result = _eval_condition(cond_txt, env, heap)
            snapshot(line_no, clean, f"判斷條件 ({cond_txt}) → {'成立 (true)' if cond_result else '不成立 (false)'}")
            # Collect if-block and optional else-block
            if_body: list[tuple[int, str]] = []
            else_body: list[tuple[int, str]] = []
            depth = clean.count("{") - clean.count("}")
            while i < len(lines) and depth > 0:
                bl = _strip_inline_comment(lines[i])
                if depth == 1 and RE_ELSE.match(bl):
                    i += 1
                    edepth = 1
                    while i < len(lines) and edepth > 0:
                        ebl = _strip_inline_comment(lines[i])
                        edepth += ebl.count("{") - ebl.count("}")
                        if edepth > 0 and ebl and ebl not in ("{", "}"):
                            else_body.append((i + 1, ebl))
                        i += 1
                    break
                depth += bl.count("{") - bl.count("}")
                if depth > 0 and bl and bl not in ("{", "}"):
                    if_body.append((i + 1, bl))
                i += 1
            chosen = if_body if cond_result else else_body
            for bl_no, bl_code in chosen:
                _exec_single_statement(bl_no, bl_code, env, var_types, heap, console_out, record_fields_map, alloc_heap, snapshot)
            continue

        _exec_single_statement(line_no, clean, env, var_types, heap, console_out, record_fields_map, alloc_heap, snapshot)

    if not trace:
        snapshot(1, lines[0] if lines else "", "載入類別結構完成（請貼上含 main 方法的程式碼以檢視逐行記憶體變化）")
    return trace


def _eval_condition(cond_txt: str, env: dict[str, Any], heap: dict[str, dict[str, Any]]) -> bool:
    for op, fn in ((">=", lambda a, b: a >= b), ("<=", lambda a, b: a <= b), ("==", lambda a, b: a == b), ("!=", lambda a, b: a != b), (">", lambda a, b: a > b), ("<", lambda a, b: a < b)):
        if op in cond_txt:
            lhs_s, rhs_s = cond_txt.split(op, 1)
            lhs = _eval_simple_expr(lhs_s, env, heap)
            rhs = _eval_simple_expr(rhs_s, env, heap)
            try:
                return bool(fn(lhs, rhs))
            except Exception:
                return True
    return True


def _exec_single_statement(
    line_no: int,
    clean: str,
    env: dict[str, Any],
    var_types: dict[str, str],
    heap: dict[str, dict[str, Any]],
    console_out: list[str],
    record_fields_map: dict[str, list[str]],
    alloc_heap: Callable[..., str],
    snapshot: Callable[..., None],
) -> None:
    # Print statement
    mp = RE_PRINT.search(clean)
    if mp:
        out_val = _eval_simple_expr(mp.group(2).strip(), env, heap)
        console_out.append(str(out_val))
        snapshot(line_no, clean, f"主控台輸出：{out_val}")
        return

    # Collection mutation: tasks.add("...")
    ml = RE_LIST_CALL.match(clean)
    if ml:
        cname, op, arg = ml.group(1), ml.group(2), ml.group(3).strip()
        ref = env.get(cname)
        if isinstance(ref, dict) and ref.get("__ref__") in heap:
            hid = ref["__ref__"]
            val = _eval_simple_expr(arg, env, heap)
            items = heap[hid].setdefault("items", [])
            if op == "addFirst":
                items.insert(0, val)
            else:
                items.append(val)
            heap[hid]["summary"] = f"{heap[hid]['type_name']} ({len(items)} 筆元素)"
            snapshot(line_no, clean, f"更新 Heap 集合 {cname}：加入 {val}", highlight_heap_id=hid)
        return

    # Variable declaration
    mv = RE_VAR_DECL.match(clean)
    if mv:
        vtype, vname, vexpr = mv.group(1), mv.group(2), mv.group(3).strip()
        # List.of(...)
        m_listof = re.match(r"^List\.of\(([^)]*)\)$", vexpr)
        if m_listof:
            elems = [_eval_simple_expr(x.strip(), env, heap) for x in m_listof.group(1).split(",") if x.strip()]
            hid = alloc_heap("ImmutableList", f"List.of ({len(elems)} 筆)", items=elems)
            env[vname] = {"__ref__": hid}
            var_types[vname] = "List" if vtype == "var" else vtype
            snapshot(line_no, clean, f"在 Heap 建立不可變清單並指派給 Stack 變數 {vname}", highlight_heap_id=hid)
            return

        # new ArrayList<>() / new ClassName(args)
        m_new = re.match(r"^new\s+([\w<>]+)\s*\(([^)]*)\)$", vexpr)
        if m_new:
            cls_name = re.sub(r"<.*>", "", m_new.group(1))
            raw_args = [a.strip() for a in m_new.group(2).split(",") if a.strip()]
            eval_args = [_eval_simple_expr(a, env, heap) for a in raw_args]
            if "List" in cls_name or "Set" in cls_name:
                hid = alloc_heap(cls_name, f"{cls_name} (0 筆元素)", items=[])
            else:
                fnames = record_fields_map.get(cls_name) or [f"arg{idx + 1}" for idx in range(len(eval_args))]
                fdict = {fnames[idx] if idx < len(fnames) else f"field{idx + 1}": eval_args[idx] for idx in range(len(eval_args))}
                hid = alloc_heap(cls_name, f"{cls_name} 物件實體", fields=fdict)
            env[vname] = {"__ref__": hid}
            var_types[vname] = cls_name if vtype == "var" else vtype
            snapshot(line_no, clean, f"在 Heap 建立 {cls_name} 實體 ({hid})，Stack 變數 {vname} 指向它", highlight_heap_id=hid)
            return

        # String literal or evaluated expression
        val = _eval_simple_expr(vexpr, env, heap)
        if isinstance(val, list):
            hid = alloc_heap("List", f"List ({len(val)} 筆)", items=val)
            env[vname] = {"__ref__": hid}
            var_types[vname] = "List"
            snapshot(line_no, clean, f"建立清單結果並存入 {vname}", highlight_heap_id=hid)
        elif vtype == "String" or isinstance(val, str):
            hid = alloc_heap("String", f'"{val}"', fields={"value": str(val), "length": len(str(val))})
            env[vname] = {"__ref__": hid}
            var_types[vname] = "String"
            snapshot(line_no, clean, f'在 Heap 字串池建立 "{val}" 並由 {vname} 參考', highlight_heap_id=hid)
        else:
            env[vname] = val
            inferred = "double" if isinstance(val, float) else ("boolean" if isinstance(val, bool) else "int")
            var_types[vname] = inferred if vtype == "var" else vtype
            snapshot(line_no, clean, f"在 Stack 建立基本型別變數 {vname} = {val}")
        return

    # Field or variable assignment: acc.balance = acc.balance + deposit;
    ma = RE_ASSIGN.match(clean)
    if ma:
        lhs, op, rhs = ma.group(1), ma.group(2), ma.group(3).strip()
        rval = _eval_simple_expr(rhs, env, heap)
        if "." in lhs:
            obj_name, fld = lhs.split(".", 1)
            ref = env.get(obj_name)
            if isinstance(ref, dict) and ref.get("__ref__") in heap:
                hid = ref["__ref__"]
                heap[hid]["fields"][fld] = rval
                snapshot(line_no, clean, f"修改 Heap 物件 {obj_name}.{fld} = {rval}", highlight_heap_id=hid)
                return
        else:
            cur_v = env.get(lhs, 0)
            if op == "+=" and isinstance(cur_v, (int, float)) and isinstance(rval, (int, float)):
                rval = cur_v + rval
            env[lhs] = rval
            snapshot(line_no, clean, f"更新 Stack 變數 {lhs} = {rval}")


def _generate_tailored_quiz(code: str, concepts: list[dict[str, Any]], trace: list[dict[str, Any]]) -> list[dict[str, Any]]:
    """Dynamically generate 2–3 targeted comprehension quiz questions for the pasted Java 21 code."""
    concept_ids = {c["id"] for c in concepts}
    questions: list[dict[str, Any]] = []

    if "java21_record" in concept_ids:
        questions.append({
            "concept_id": "java21_record",
            "question": "在您剛貼上的 Java 21 `record` 宣告中，下列敘述何者正確？",
            "options": [
                "record 欄位預設為 final（不可變），並自動產生建構子、equals、hashCode 與 toString",
                "record 可以隨時使用 setter 方法修改內部欄位值",
                "record 必須手動撰寫 getXxx() 方法才能讀取欄位",
                "record 無法實作任何 interface",
            ],
            "answer_index": 0,
            "explanation": "Java record 專為不可變資料載體設計，自動產生與欄位同名的存取器（如 radius()），並可直接 implements sealed interface！",
        })
    if "java21_pattern_switch" in concept_ids:
        questions.append({
            "concept_id": "java21_pattern_switch",
            "question": "Java 21 的 Pattern Matching `switch` 搭配 `when` 關鍵字的主要作用是什麼？",
            "options": [
                "當型別比對成功後，加上額外的布林守衛條件（Guard）進行細部過濾",
                "用來取代 try-catch 例外處理",
                "強制建立新的虛擬執行緒來執行分支",
                "讓 switch 可以自動執行迴圈",
            ],
            "answer_index": 0,
            "explanation": "`case Circle(double r) when r > 10 -> ...` 先比對型別並解構欄位 r，再以 when 檢查 r > 10 是否成立。",
        })
    if "java21_virtual_threads" in concept_ids:
        questions.append({
            "concept_id": "java21_virtual_threads",
            "question": "Java 21 Virtual Threads（虛擬執行緒）最適合應用於哪一種情境？",
            "options": [
                "大量高併發 I/O 等待任務（如呼叫 API、查詢資料庫、讀取網路）",
                "取代所有單純的 if-else 條件判斷",
                "將硬碟資料自動壓縮成 ZIP 檔案",
                "讓單一 CPU 核心的純數學運算速度變快 100 倍",
            ],
            "answer_index": 0,
            "explanation": "虛擬執行緒在遇到 I/O 阻塞時會自動卸載（unmount）釋放作業系統載體執行緒，因此能極低成本支撐數十萬併發連線。",
        })
    if "java21_sequenced" in concept_ids:
        questions.append({
            "concept_id": "java21_sequenced",
            "question": "使用 Java 21 Sequenced Collections 的 `getLast()` 與 `reversed()` 有什麼好處？",
            "options": [
                "以統一語意直覺存取頭尾與反轉檢視，避免手動計算 `size() - 1` 導致索引越界",
                "會把整個清單永久刪除只留最後一筆",
                "只能用在 int 陣列，不能用在 ArrayList",
                "會自動把字串全部轉成大寫",
            ],
            "answer_index": 0,
            "explanation": "Java 21 在 SequencedCollection 介面統一了 getFirst()、getLast()、addFirst()、reversed()，大幅減少 off-by-one 錯誤。",
        })
    if "oop_classes" in concept_ids and len(questions) < 3:
        questions.append({
            "concept_id": "oop_classes",
            "question": "當程式執行 `new` 建立物件並存入區域變數時，Java 記憶體中發生了什麼事？",
            "options": [
                "物件實體配置在 Heap 堆積區，而 Stack 堆疊區變數存放指向該物件的參考位址",
                "整個物件與所有欄位都只存在 CPU 快取中，不佔用記憶體",
                "物件實體存在 Stack，而變數名稱存在 Heap",
                "new 不會配置記憶體，直到呼叫 System.out.println 才建立",
            ],
            "answer_index": 0,
            "explanation": "理解 Stack（存區域變數與參考門牌）與 Heap（存真實物件實體）的分離，是搞懂 Java 參考傳遞與 GC 垃圾回收的核心！",
        })
    if "loops" in concept_ids and len(questions) < 3:
        questions.append({
            "concept_id": "loops",
            "question": "在 `for (int i = 1; i <= 5; i++)` 迴圈中，迴圈主體總共會執行幾次？",
            "options": ["5 次（i 依序為 1, 2, 3, 4, 5）", "4 次（只到 4 就停）", "6 次（包含 0 到 5）", "無限次"],
            "answer_index": 0,
            "explanation": "起點為 1、條件為 <= 5、每次遞增 1，因此會執行 1, 2, 3, 4, 5 共 5 次。",
        })
    if "lambda_stream" in concept_ids and len(questions) < 3:
        questions.append({
            "concept_id": "lambda_stream",
            "question": "在 Stream 管線（如 `.stream().filter(...).map(...).toList()`）執行後，原本的集合會被修改嗎？",
            "options": [
                "不會，Stream 會產生新的轉換結果清單，原始集合維持不變",
                "會，原本清單內不符合條件的元素會被永久刪除",
                "會把原本的 List 轉成 int",
                "Stream 每次呼叫都會清空 JVM 記憶體",
            ],
            "answer_index": 0,
            "explanation": "Stream 強調無副作用（non-interference），透過 filter/map 建立新結果，讓程式更安全易讀。",
        })

    # Always guarantee at least 2 questions
    if len(questions) < 2:
        last_console = trace[-1]["console_output"] if trace else []
        if last_console:
            expected = last_console[-1]
            questions.append({
                "concept_id": concepts[0]["id"] if concepts else "variables_types",
                "question": "依照視覺化步進模擬，這段程式最後一行主控台輸出最接近下列何者？",
                "options": [expected, "編譯失敗（SyntaxError）", "null", "沒有任何輸出"],
                "answer_index": 0,
                "explanation": f"從右側「Stack / Heap 步進模擬器」可逐步追蹤到最後輸出結果為：{expected}。",
            })
        else:
            questions.append({
                "concept_id": "variables_types",
                "question": "Java SE 21 是強靜態型別語言，這對新手寫程式帶來什麼主要優點？",
                "options": [
                    "在執行前的編譯階段就能提早揪出型別拼錯與不相容錯誤",
                    "不需要定義任何類別與方法就能執行",
                    "所有變數都會自動變成字串",
                    "程式執行前不會做任何檢查",
                ],
                "answer_index": 0,
                "explanation": "靜態型別檢查能在程式上線前就抓出大多數資料型別錯誤，配合 Java 21 的 var 與 record 更兼具簡潔與安全。",
            })

    return questions[:3]


def analyze_java21_code(code: str, title_hint: str = "") -> dict[str, Any]:
    """Full Java SE 21 pedagogical analysis + flowchart + Stack/Heap step trace + UML + quiz."""
    cleaned_code = (code or "").strip("\r\n")
    if not cleaned_code.strip():
        raise ValueError("請貼上一段 Java SE 21 程式碼再開始圖視化解析！")

    lines = cleaned_code.splitlines()
    concepts, highlights, pitfalls = _detect_concepts_and_pitfalls(cleaned_code)
    class_diagram = _extract_class_diagram(lines)
    line_explanations, flowchart = _explain_lines_and_build_flowchart(lines)
    code_sections = build_code_sections(lines, line_explanations, class_diagram)
    uml_suite = build_full_uml_suite(lines, cleaned_code, line_explanations)
    execution_trace = _simulate_memory_trace(lines, class_diagram)
    quiz = _generate_tailored_quiz(cleaned_code, concepts, execution_trace)

    # Infer title
    inferred_title = title_hint.strip()
    if not inferred_title:
        if class_diagram["entities"]:
            inferred_title = class_diagram["entities"][-1]["name"]
        else:
            inferred_title = "Java SE 21 練習片段"

    max_lvl = max((c["level"] for c in concepts), default=1)
    level_labels = {1: "入門 Lv.1", 2: "基礎 Lv.2", 3: "中階 Lv.3", 4: "Java 21 進階 Lv.4"}
    concept_names = "、".join(c["name"] for c in concepts[:4])
    java21_cnt = sum(1 for c in concepts if c.get("is_java21"))

    overview = (
        f"這段 Java SE 21 程式碼（共 {len(lines)} 行）主要運用了「{concept_names}」等 {len(concepts)} 個核心觀念"
        + (f"，並包含 {java21_cnt} 項 Java 21 現代語法特性。" if java21_cnt else "。")
        + f" 系統已自動切分為 {len(code_sections)} 大邏輯段落深度解析、{len(line_explanations)} 條逐行語法與記憶體拆解、"
        + f"{len(flowchart['nodes'])} 個執行流程圖節點與 {len(execution_trace)} 步 Stack/Heap 動畫。"
    )

    return {
        "title": inferred_title,
        "line_count": len(lines),
        "difficulty_level": max_lvl,
        "difficulty_label": level_labels.get(max_lvl, "基礎 Lv.2"),
        "plain_overview": overview,
        "concepts": concepts,
        "java21_highlights": highlights,
        "pitfalls": pitfalls,
        "code_sections": code_sections,
        "line_explanations": line_explanations,
        "flowchart": flowchart,
        "class_diagram": class_diagram,
        "uml": uml_suite,
        "execution_trace": execution_trace,
        "quiz": quiz,
    }
