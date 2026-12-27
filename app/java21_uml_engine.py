"""Comprehensive UML 2.5 (Unified Modeling Language) Deep Modeling Engine for Java SE 21.

Supports BOTH K&R (`{` same line) and Allman (`{` next line) brace styles, as well as
Entry-point programs (`main()` / Swing / Virtual Threads) AND Pure Domain Entity classes
(like `com.MeetingQuote` with constructors, getters/setters, validation & pricing methods).

Class Diagram follows the standard UML 2.5 knowledge backbone:
  - 3-compartment class box: Name (bold; italic if abstract), Attributes ([vis][/] name : type),
    Operations ([vis] name(params) : returnType; static underlined; abstract italic).
  - Visibility: `+` public, `-` private, `#` protected, `~` package.
  - Special notation: `/` derived attribute (computed from other fields), underline = static.
  - 6 Standard Relationships: Generalization (Inheritance), Realization (Implementation),
    Composition, Aggregation, Association, Dependency (+ Java 21 `permits`).
"""
from __future__ import annotations

import re
from typing import Any

from .java21_deep_explainer import (
    API_METHOD_KNOWLEDGE,
    JAVA_KEYWORDS_NOT_TYPES,
    RE_CASE,
    RE_CLASS,
    RE_CTOR,
    RE_ELSE,
    RE_FIELD_OR_LOCAL_INIT,
    RE_FIELD_OR_LOCAL_NO_INIT,
    RE_FOR,
    RE_FOREACH,
    RE_IF,
    RE_METHOD,
    RE_METHOD_CALL,
    RE_PACKAGE,
    RE_PRINT,
    RE_RECORD,
    RE_RETURN,
    RE_SUPER_THIS,
    RE_SWITCH,
    RE_TRY,
    RE_WHILE,
    TYPE_KNOWLEDGE,
    line_opens_block,
)

PRIMITIVES_AND_IGNORED = {
    "byte", "short", "int", "long", "float", "double", "boolean", "char",
    "void", "var", "String", "Object", "Integer", "Double", "Boolean", "Long",
    "Exception", "RuntimeException", "Override", "System",
}


def _strip_comment(line: str) -> str:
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


def _vis_symbol(mods: list[str]) -> str:
    if "public" in mods:
        return "+"
    if "private" in mods:
        return "-"
    if "protected" in mods:
        return "#"
    return "~"


def _base_type(raw_t: str) -> str:
    t = re.sub(r"<.*>", "", raw_t).replace("[]", "").strip()
    if "." in t:
        t = t.split(".")[-1]
    return t


def _format_params_uml(params_str: str) -> str:
    if not params_str.strip():
        return ""
    parts = []
    for p in params_str.split(","):
        toks = p.strip().split()
        if len(toks) >= 2:
            pname = toks[-1]
            ptype = " ".join(toks[:-1])
            parts.append(f"{pname}: {ptype}")
        elif toks:
            parts.append(toks[0])
    return ", ".join(parts)


def _extract_param_names(params_str: str) -> list[str]:
    names = []
    for p in params_str.split(","):
        toks = p.strip().split()
        if len(toks) >= 2:
            names.append(toks[-1])
    return names


def _extract_method_blocks(lines: list[str], target_class: str) -> list[dict[str, Any]]:
    """Extract every constructor and method body with exact line ranges (K&R + Allman safe)."""
    blocks: list[dict[str, Any]] = []
    brace_depth = 0
    class_depth: int | None = None
    pending_class = False
    active: dict[str, Any] | None = None

    for line_no, raw in enumerate(lines, start=1):
        clean = _strip_comment(raw)
        if not clean:
            continue

        if pending_class and clean.startswith("{"):
            brace_depth += clean.count("{") - clean.count("}")
            class_depth = brace_depth
            pending_class = False
            continue

        mc = RE_CLASS.match(clean)
        if mc and mc.group(3) == target_class:
            if "{" in clean:
                brace_depth += clean.count("{") - clean.count("}")
                class_depth = brace_depth
            elif line_opens_block(clean, line_no, lines):
                pending_class = True
            continue

        if active is not None:
            active["body_lines"].append((line_no, clean))
            if not active["opened"] and "{" in clean:
                active["opened"] = True
            brace_depth += clean.count("{") - clean.count("}")
            if active["opened"] and brace_depth <= active["start_depth"]:
                active["end_line"] = line_no
                blocks.append(active)
                active = None
            continue

        if class_depth is not None and brace_depth == class_depth:
            m_ct = RE_CTOR.match(clean)
            if m_ct and m_ct.group(2) == target_class and line_opens_block(clean, line_no, lines):
                mods = m_ct.group(1).split()
                active = {
                    "kind": "constructor",
                    "name": target_class,
                    "vis": _vis_symbol(mods),
                    "modifiers": mods,
                    "params_raw": m_ct.group(3).strip(),
                    "param_names": _extract_param_names(m_ct.group(3)),
                    "return_type": "",
                    "start_line": line_no,
                    "end_line": line_no,
                    "start_depth": brace_depth,
                    "opened": "{" in clean,
                    "body_lines": [(line_no, clean)],
                }
                brace_depth += clean.count("{") - clean.count("}")
                if active["opened"] and brace_depth <= active["start_depth"]:
                    blocks.append(active)
                    active = None
                continue

            m_mt = RE_METHOD.match(clean)
            if (
                m_mt
                and m_mt.group(3) not in ("if", "for", "while", "switch", "catch", "try", "synchronized")
                and m_mt.group(2).strip() not in JAVA_KEYWORDS_NOT_TYPES
                and line_opens_block(clean, line_no, lines)
            ):
                mods = m_mt.group(1).split()
                active = {
                    "kind": "method",
                    "name": m_mt.group(3),
                    "vis": _vis_symbol(mods),
                    "modifiers": mods,
                    "params_raw": m_mt.group(4).strip(),
                    "param_names": _extract_param_names(m_mt.group(4)),
                    "return_type": m_mt.group(2).strip(),
                    "start_line": line_no,
                    "end_line": line_no,
                    "start_depth": brace_depth,
                    "opened": "{" in clean,
                    "body_lines": [(line_no, clean)],
                }
                brace_depth += clean.count("{") - clean.count("}")
                if active["opened"] and brace_depth <= active["start_depth"]:
                    blocks.append(active)
                    active = None
                continue

        brace_depth += clean.count("{") - clean.count("}")
        if class_depth is not None and brace_depth < class_depth:
            class_depth = None

    if active is not None:
        active["end_line"] = len(lines)
        blocks.append(active)
    return blocks


def _classify_method_role(m: dict[str, Any]) -> str:
    """Classify method into constructor | main | getter | setter | display | business."""
    if m["kind"] == "constructor":
        return "constructor"
    name = m["name"]
    if name == "main":
        return "main"
    body_non_brace = [c for _, c in m["body_lines"][1:] if c not in ("{", "}")]
    if name.startswith("get") and len(name) > 3 and not m["param_names"] and len(body_non_brace) <= 2:
        return "getter"
    if name.startswith("is") and len(name) > 2 and m["return_type"] == "boolean" and not m["param_names"] and len(body_non_brace) <= 2:
        return "getter"
    if name.startswith("set") and len(name) > 3 and len(m["param_names"]) == 1:
        return "setter"
    if name in ("show", "toString", "print", "display", "format", "summary") or (
        m["return_type"] == "String" and any("+" in c for _, c in m["body_lines"])
    ):
        return "display"
    return "business"


# ---------------------------------------------------------------------------
# 1. UML 2.5 Class Diagram (類別圖 — Sunny Cheng Medium Knowledge Backbone)
# ---------------------------------------------------------------------------

def build_uml_class_diagram(lines: list[str], code: str) -> dict[str, Any]:
    """Deeply parse classes, records, interfaces, visibility, Derived `/`, static underline,
    constructors, methods & the 6 standard UML Class Diagram relationships (Allman + K&R safe).
    """
    pkg_name = ""
    for raw in lines[:12]:
        mp = RE_PACKAGE.match(_strip_comment(raw))
        if mp:
            pkg_name = mp.group(1)
            break

    classes: list[dict[str, Any]] = []
    class_by_name: dict[str, dict[str, Any]] = {}
    relations: list[dict[str, Any]] = []
    rel_keys: set[tuple[str, str, str]] = set()

    def add_rel(src: str, dst: str, kind: str, label: str = "", mult_src: str = "", mult_dst: str = "") -> None:
        if not src or not dst or src == dst:
            return
        k = (src, dst, kind)
        if k in rel_keys:
            return
        rel_keys.add(k)
        relations.append({
            "from": src,
            "to": dst,
            "kind": kind,  # generalization | realization | permits | composition | aggregation | association | dependency
            "label": label,
            "mult_from": mult_src,
            "mult_to": mult_dst,
        })

    def ensure_external_class(name: str, stereotype_hint: str = "external / JDK") -> None:
        if name in class_by_name or name in PRIMITIVES_AND_IGNORED or not re.match(r"^[A-Z]\w*$", name):
            return
        role = TYPE_KNOWLEDGE[name][0] if name in TYPE_KNOWLEDGE else "外部類別 / 元件"
        ext_obj = {
            "name": name,
            "package": "",
            "stereotype": stereotype_hint,
            "kind": "external",
            "is_external": True,
            "is_abstract": False,
            "line_no": 1,
            "attributes": [],
            "operations": [],
            "summary": role,
            "instantiated_types": set(),
            "ctor_param_names": set(),
            "assigned_in_methods": set(),
        }
        classes.append(ext_obj)
        class_by_name[name] = ext_obj

    brace_depth = 0
    class_stack: list[tuple[dict[str, Any], int]] = []
    pending_class: dict[str, Any] | None = None

    for line_no, raw in enumerate(lines, start=1):
        clean = _strip_comment(raw)
        if not clean:
            continue

        # Allman-style `{` right after class declaration
        if pending_class is not None and clean.startswith("{"):
            brace_depth += clean.count("{") - clean.count("}")
            class_stack.append((pending_class, brace_depth))
            pending_class = None
            continue

        # Record
        mr = RE_RECORD.match(clean)
        if mr:
            mods = mr.group(1).split()
            rname = mr.group(2)
            raw_params = [p.strip() for p in mr.group(3).split(",") if p.strip()]
            impls = [x.strip() for x in (mr.group(4) or "").split(",") if x.strip()]
            attrs = []
            ops = [{
                "kind": "constructor",
                "vis": "+",
                "name": rname,
                "static": False,
                "abstract": False,
                "line_no": line_no,
                "display": f"+ «constructor» {rname}({_format_params_uml(mr.group(3))})",
            }]
            for p in raw_params:
                toks = p.split()
                if len(toks) >= 2:
                    ptype, pname = " ".join(toks[:-1]), toks[-1]
                    attrs.append({
                        "vis": "-",
                        "name": pname,
                        "type": ptype,
                        "base_type": _base_type(ptype),
                        "static": False,
                        "readonly": True,
                        "derived": False,
                        "line_no": line_no,
                        "display": f"- {pname} : {ptype} {{readOnly}}",
                    })
                    ops.append({
                        "kind": "getter",
                        "vis": "+",
                        "name": pname,
                        "static": False,
                        "abstract": False,
                        "line_no": line_no,
                        "display": f"+ {pname}() : {ptype}",
                    })
            ops.append({
                "kind": "business",
                "vis": "+",
                "name": "equals/hashCode/toString",
                "static": False,
                "abstract": False,
                "line_no": line_no,
                "display": "+ equals/hashCode/toString() {auto}",
            })
            cls_obj = {
                "name": rname,
                "package": pkg_name,
                "stereotype": "record",
                "kind": "record",
                "is_external": False,
                "is_abstract": False,
                "line_no": line_no,
                "attributes": attrs,
                "operations": ops,
                "summary": "Java 21 不可變資料載體（自動生成建構子與存取器）",
                "instantiated_types": set(),
                "ctor_param_names": set(),
                "assigned_in_methods": set(),
                "_modifiers": mods,
                "_extends": [],
                "_implements": [_base_type(x) for x in impls],
                "_permits": [],
            }
            classes.append(cls_obj)
            class_by_name[rname] = cls_obj
            if "{" in clean and "}" not in clean:
                new_d = brace_depth + clean.count("{") - clean.count("}")
                class_stack.append((cls_obj, new_d))
            elif line_opens_block(clean, line_no, lines) and "{" not in clean:
                pending_class = cls_obj
            brace_depth += clean.count("{") - clean.count("}")
            continue

        # Class / Interface / Enum
        mc = RE_CLASS.match(clean)
        if mc:
            mods = mc.group(1).split()
            ckind, cname = mc.group(2), mc.group(3)
            ext = (mc.group(4) or "").strip()
            impl = (mc.group(5) or "").strip()
            permits = (mc.group(6) or "").strip()

            is_abs = ("abstract" in mods) or (ckind == "interface")
            stereo = ckind
            if "sealed" in mods:
                stereo = f"sealed {ckind}"
            elif "abstract" in mods:
                stereo = f"abstract {ckind}"

            cls_obj = {
                "name": cname,
                "package": pkg_name,
                "stereotype": stereo,
                "kind": stereo,
                "is_external": False,
                "is_abstract": is_abs,
                "line_no": line_no,
                "attributes": [],
                "operations": [],
                "summary": f"繼承自 {ext}" if ext else ("密封型別階層根節點" if "sealed" in mods else f"位於套件 {pkg_name} 的 {ckind} 藍圖" if pkg_name else f"自訂 {ckind} 藍圖"),
                "instantiated_types": set(),
                "ctor_param_names": set(),
                "assigned_in_methods": set(),
                "_modifiers": mods,
                "_extends": [_base_type(x) for x in ext.split(",") if x.strip()],
                "_implements": [_base_type(x) for x in impl.split(",") if x.strip()],
                "_permits": [_base_type(x) for x in permits.split(",") if x.strip()],
            }
            classes.append(cls_obj)
            class_by_name[cname] = cls_obj

            if "{" in clean:
                new_d = brace_depth + clean.count("{") - clean.count("}")
                class_stack.append((cls_obj, new_d))
                brace_depth = new_d
            elif line_opens_block(clean, line_no, lines):
                pending_class = cls_obj
            continue

        cur_cls = class_stack[-1][0] if class_stack else None
        in_member_scope = bool(class_stack and brace_depth == class_stack[-1][1])

        if cur_cls is not None:
            for m_new in re.finditer(r"\bnew\s+([A-Z]\w*)", clean):
                cur_cls["instantiated_types"].add(m_new.group(1))

            if not in_member_scope:
                # Track direct assignments inside methods to identify Derived (`/`) computed fields
                ma = re.match(r"^\s*(?:this\.)?(\w+)\s*=\s*(.+);$", clean)
                if ma:
                    cur_cls["assigned_in_methods"].add(ma.group(1))

            if in_member_scope:
                m_ct = RE_CTOR.match(clean)
                if m_ct and m_ct.group(2) == cur_cls["name"] and line_opens_block(clean, line_no, lines):
                    mods = m_ct.group(1).split()
                    vis = _vis_symbol(mods)
                    p_raw = m_ct.group(3).strip()
                    for pn in _extract_param_names(p_raw):
                        cur_cls["ctor_param_names"].add(pn)
                    cur_cls["operations"].append({
                        "kind": "constructor",
                        "vis": vis,
                        "name": cur_cls["name"],
                        "static": False,
                        "abstract": False,
                        "line_no": line_no,
                        "display": f"{vis} «constructor» {cur_cls['name']}({_format_params_uml(p_raw)})",
                    })
                else:
                    m_mt = RE_METHOD.match(clean)
                    if (
                        m_mt
                        and m_mt.group(3) not in ("if", "for", "while", "switch", "catch", "try", "synchronized")
                        and m_mt.group(2).strip() not in JAVA_KEYWORDS_NOT_TYPES
                        and (line_opens_block(clean, line_no, lines) or clean.endswith(";"))
                    ):
                        mods = m_mt.group(1).split()
                        vis = _vis_symbol(mods)
                        ret_t = m_mt.group(2).strip()
                        mname = m_mt.group(3)
                        p_fmt = _format_params_uml(m_mt.group(4))
                        is_st = "static" in mods
                        is_ab = "abstract" in mods
                        role_k = "getter" if (mname.startswith("get") and not p_fmt) else ("setter" if mname.startswith("set") else ("main" if mname == "main" else "business"))
                        cur_cls["operations"].append({
                            "kind": role_k,
                            "vis": vis,
                            "name": mname,
                            "static": is_st,
                            "abstract": is_ab,
                            "line_no": line_no,
                            "display": f"{vis} {mname}({p_fmt}) : {ret_t}",
                        })
                    else:
                        mf_init = RE_FIELD_OR_LOCAL_INIT.match(clean)
                        mf_no = RE_FIELD_OR_LOCAL_NO_INIT.match(clean)
                        mf = mf_init or mf_no
                        if mf:
                            mods = mf.group(1).split()
                            ftype = mf.group(2).strip()
                            fname = mf.group(3)
                            if ftype.split()[0] not in JAVA_KEYWORDS_NOT_TYPES:
                                vis = _vis_symbol(mods)
                                is_st = "static" in mods
                                is_ro = "final" in mods
                                cur_cls["attributes"].append({
                                    "vis": vis,
                                    "name": fname,
                                    "type": ftype,
                                    "base_type": _base_type(ftype),
                                    "static": is_st,
                                    "readonly": is_ro,
                                    "has_inline_init": mf_init is not None,
                                    "derived": False,
                                    "line_no": line_no,
                                    "display": "",
                                })

        brace_depth += clean.count("{") - clean.count("}")
        while class_stack and brace_depth < class_stack[-1][1]:
            class_stack.pop()

    # Post-pass: Detect UML Derived Attributes (`/`) & finalize formatted display strings
    declared_classes = [c for c in classes if not c["is_external"]]
    for c in declared_classes:
        has_ctor_params = len(c["ctor_param_names"]) >= 2
        for a in c["attributes"]:
            if not a["display"]:
                # UML Derived `/` rule (per Sunny Cheng UML Class Diagram guide):
                # Computed internal field not directly supplied by constructor & not a static/final constant
                is_derived = (
                    has_ctor_params
                    and not a["static"]
                    and not a["readonly"]
                    and not a.get("has_inline_init", False)
                    and a["name"] not in c["ctor_param_names"]
                    and a["name"] in c["assigned_in_methods"]
                )
                a["derived"] = is_derived
                slash = "/" if is_derived else ""
                ro_tag = " {readOnly}" if a["readonly"] else ""
                a["display"] = f"{a['vis']} {slash}{a['name']} : {a['type']}{ro_tag}"

    # Wire the 6 standard UML Class Diagram relationships
    for c in declared_classes:
        cname = c["name"]
        for p in c.get("_extends", []):
            ensure_external_class(p, "JDK / 外部父類別")
            add_rel(cname, p, "generalization", "extends (繼承)")
        for p in c.get("_implements", []):
            ensure_external_class(p, "JDK / 外部介面")
            add_rel(cname, p, "realization", "implements (實作)")
        for p in c.get("_permits", []):
            add_rel(cname, p, "permits", "«permits»")

        owned_targets: set[str] = set()
        for attr in c["attributes"]:
            bt = attr.get("base_type") or _base_type(attr["type"])
            if bt and bt not in PRIMITIVES_AND_IGNORED and re.match(r"^[A-Z]\w*$", bt) and bt != cname:
                ensure_external_class(bt, "Swing / JDK 元件" if bt.startswith("J") else "外部關聯類別")
                owned_targets.add(bt)
                if bt in c["instantiated_types"]:
                    add_rel(cname, bt, "composition", attr["name"], "1", "1")
                elif attr["name"] in c["ctor_param_names"]:
                    add_rel(cname, bt, "aggregation", attr["name"], "1", "0..1")
                else:
                    add_rel(cname, bt, "association", attr["name"], "1", "0..1")

        dep_count = 0
        for inst_t in sorted(c["instantiated_types"]):
            if inst_t == cname or inst_t in owned_targets or inst_t in PRIMITIVES_AND_IGNORED:
                continue
            if inst_t in c.get("_extends", []) or inst_t in c.get("_implements", []):
                continue
            if dep_count >= 3 and inst_t not in class_by_name:
                continue
            ensure_external_class(inst_t, "Swing / JDK 元件" if inst_t.startswith("J") else "外部工具類別")
            add_rel(cname, inst_t, "dependency", "«create»")
            dep_count += 1

        for util_name in ("EventQueue", "SwingUtilities", "JOptionPane", "Executors"):
            if re.search(rf"\b{util_name}\.", code) and util_name != cname and len(classes) < 8:
                ensure_external_class(util_name, "JDK 工具類別")
                add_rel(cname, util_name, "dependency", "«use»")

    # Build clean serialized classes with rich member metadata
    total_attrs = sum(len(c["attributes"]) for c in declared_classes)
    priv_attrs = sum(1 for c in declared_classes for a in c["attributes"] if a["vis"] == "-")
    derived_attrs = sum(1 for c in declared_classes for a in c["attributes"] if a.get("derived"))
    total_ctors = sum(1 for c in declared_classes for o in c["operations"] if o["kind"] == "constructor")
    total_methods = sum(1 for c in declared_classes for o in c["operations"] if o["kind"] != "constructor")
    priv_methods = sum(1 for c in declared_classes for o in c["operations"] if o["kind"] != "constructor" and o["vis"] == "-")
    encap_ratio = round((priv_attrs / total_attrs) * 100) if total_attrs else 100

    clean_classes = []
    for c in classes:
        clean_classes.append({
            "name": c["name"],
            "package": c.get("package", ""),
            "stereotype": c["stereotype"],
            "kind": c["kind"],
            "is_external": c["is_external"],
            "is_abstract": c.get("is_abstract", False),
            "line_no": c["line_no"],
            "attributes": [a["display"] for a in c["attributes"]],
            "attribute_items": [
                {
                    "display": a["display"],
                    "vis": a["vis"],
                    "name": a["name"],
                    "type": a["type"],
                    "static": a["static"],
                    "derived": a.get("derived", False),
                    "readonly": a["readonly"],
                    "line_no": a["line_no"],
                }
                for a in c["attributes"]
            ],
            "operations": [o["display"] for o in c["operations"]],
            "operation_items": [
                {
                    "display": o["display"],
                    "vis": o["vis"],
                    "kind": o["kind"],
                    "name": o["name"],
                    "static": o["static"],
                    "abstract": o["abstract"],
                    "line_no": o["line_no"],
                }
                for o in c["operations"]
            ],
            "summary": c["summary"],
        })

    rel_counts: dict[str, int] = {}
    for r in relations:
        rel_counts[r["kind"]] = rel_counts.get(r["kind"], 0) + 1

    insights: list[dict[str, str]] = [
        {
            "title": "三段式類別結構統計（名稱｜屬性｜方法）",
            "detail": (
                f"共完整解析 **{len(declared_classes)} 個自訂類別**（套件：`{pkg_name or '預設套件'}`）、"
                f"**{total_attrs} 個屬性欄位**（私有封裝率 **{encap_ratio}%**"
                + (f"，含 **{derived_attrs} 個 `/` 推導計算屬性**" if derived_attrs else "")
                + f"）、**{total_ctors} 個建構子** 與 **{total_methods} 個方法**"
                + (f"（含 {priv_methods} 個 `-` private 內部輔助方法）" if priv_methods else "")
                + "。"
            ),
        },
        {
            "title": "UML 類別圖知識骨幹：封裝層級與特殊標記",
            "detail": (
                "依循標準 UML 類別圖規範：**`+` Public（公有）**、**`-` Private（私有）**、**`#` Protected（保護）**、**`~` Package（同套件）**；"
                "屬性前加 **`/`** 代表由其他欄位推導計算而來的 **Derived 衍生屬性**；**底線**代表 `static` 靜態成員；**斜體**代表 `abstract` 抽象成員。"
            ),
        },
    ]

    if derived_attrs > 0:
        d_names = [a["name"] for c in declared_classes for a in c["attributes"] if a.get("derived")]
        insights.append({
            "title": f"偵測到 {derived_attrs} 個 `/` Derived 推導屬性（核心封裝設計）",
            "detail": f"欄位 `{'`、`'.join(d_names)}` 並非直接由建構子傳入，而是由內部計價／運算方法自動推導計算產生，故以 UML 標準 `/` 符號標註，並僅提供 Getter 唯讀查詢（不開 Setter 避免破壞一致性）！",
        })

    if rel_counts:
        rel_desc = []
        if rel_counts.get("generalization"):
            rel_desc.append(f"繼承/泛化 ──▷（{rel_counts['generalization']}）")
        if rel_counts.get("realization"):
            rel_desc.append(f"介面實作 - -▷（{rel_counts['realization']}）")
        if rel_counts.get("composition"):
            rel_desc.append(f"組合 ◆── 強擁有共存亡（{rel_counts['composition']}）")
        if rel_counts.get("aggregation"):
            rel_desc.append(f"聚合 ◇── 弱擁有獨立生命週期（{rel_counts['aggregation']}）")
        if rel_counts.get("association"):
            rel_desc.append(f"關聯 ──> 長期結構參考（{rel_counts['association']}）")
        if rel_counts.get("dependency"):
            rel_desc.append(f"依賴 - - -> 短暫使用（{rel_counts['dependency']}）")
        insights.append({
            "title": "六大關係解析（類別間繼承/實作 vs. 實體間組合/聚合/關聯/依賴）",
            "detail": "本類別圖共識別出：" + "、".join(rel_desc) + "。",
        })
    else:
        insights.append({
            "title": "高內聚獨立領域類別（Standalone Domain Entity）",
            "detail": "此類別未繼承外部框架亦無對外部自訂物件的強耦合（僅使用基本型別與 `String`），呈現「高內聚、零外部依賴」的純粹業務領域模型，非常容易進行單元測試與跨系統重用。",
        })

    return {
        "package": pkg_name,
        "classes": clean_classes,
        "relations": relations,
        "insights": insights,
    }


# ---------------------------------------------------------------------------
# 2. UML 2.5 Use Case Diagram (使用案例圖)
# ---------------------------------------------------------------------------

def build_uml_use_case_diagram(
    lines: list[str],
    code: str,
    class_uml: dict[str, Any],
    line_explanations: list[dict[str, Any]],
) -> dict[str, Any]:
    """Infer Actors, System Boundary, Use Cases, <<include>> / <<extend>> links & Specs."""
    declared = [c for c in class_uml["classes"] if not c["is_external"]]
    primary_cls = declared[-1] if declared else None
    sys_name = primary_cls["name"] if primary_cls else "Java SE 21 系統"
    pkg_prefix = f"{class_uml['package']}." if class_uml.get("package") else ""

    has_main = bool(re.search(r"\bstatic\s+void\s+main\s*\(", code))
    is_swing = any(k in code for k in ("JFrame", "JPanel", "JButton", "EventQueue", "JOptionPane"))
    has_console = "System.out." in code
    has_try = bool(re.search(r"\btry\b", code))
    has_vt = any(k in code for k in ("VirtualThread", "ofVirtual"))
    has_stream = ".stream()" in code
    has_switch = bool(re.search(r"\bswitch\s*\(", code))
    has_loop = bool(re.search(r"\b(?:for|while)\s*\(", code))
    has_edt = "invokeLater" in code

    actors: list[dict[str, Any]] = []
    use_cases: list[dict[str, Any]] = []
    links: list[dict[str, Any]] = []
    specs: list[dict[str, Any]] = []

    def add_uc(uid: str, name: str, line_no: int, actor_label: str, precond: str, main_flow: str, ext_flow: str) -> None:
        use_cases.append({"id": uid, "name": name, "line_no": line_no})
        specs.append({
            "id": uid,
            "name": name,
            "actor": actor_label,
            "line_no": line_no,
            "precondition": precond,
            "main_flow": main_flow,
            "exception_flow": ext_flow,
        })

    # Case A: Pure Domain / Business Entity class (no main(), e.g., MeetingQuote!)
    if not has_main and not is_swing and primary_cls is not None:
        blocks = _extract_method_blocks(lines, sys_name)
        ctors = [b for b in blocks if _classify_method_role(b) == "constructor"]
        setters = [b for b in blocks if _classify_method_role(b) == "setter"]
        getters = [b for b in blocks if _classify_method_role(b) == "getter"]
        biz_methods = [b for b in blocks if _classify_method_role(b) == "business"]
        disp_methods = [b for b in blocks if _classify_method_role(b) == "display"]

        actors.append({"id": "act_client", "name": "呼叫端系統\n(Client / UI)", "side": "left", "role": f"主要參與者：建立 {sys_name} 物件、修改條件、查詢明細與列印報表"})
        actors.append({"id": "act_engine", "name": "內部規則引擎\n(Domain Logic)", "side": "right", "role": "內部運算職責：執行費率計算、條件驗證與衍生欄位重算"})

        # Build call map between methods to discover real <<include>> relationships!
        all_method_names = {b["name"] for b in blocks if b["kind"] == "method"}
        calls_by_block: dict[str, set[str]] = {}
        for b in blocks:
            key = f"{b['kind']}:{b['name']}:{b['start_line']}"
            called = set()
            body_txt = "\n".join(c for _, c in b["body_lines"][1:])
            for mn in all_method_names:
                if mn != b["name"] and re.search(rf"\b{re.escape(mn)}\s*\(", body_txt):
                    called.add(mn)
            calls_by_block[key] = called

        # UC 1: Construct instance
        if ctors:
            c0 = ctors[0]
            ctor_sigs = " / ".join(f"{c['name']}({len(c['param_names'])}參數)" for c in ctors)
            add_uc(
                "uc_create",
                f"建立 {sys_name} 實例（{len(ctors)} 組建構子）",
                c0["start_line"],
                "呼叫端系統",
                "呼叫端備妥初始建構參數",
                f"支援重載建構子（{ctor_sigs}），設定核心欄位並自動觸發內部初始化與費用試算。",
                "若採簡化版建構子則透過 this(...) 自動帶入預設參數後執行完整初始化。",
            )
            links.append({"from": "act_client", "to": "uc_create", "kind": "association", "label": ""})

        # UC 2: Validated Setters
        if setters:
            s_names = "、".join(s["name"] for s in setters)
            add_uc(
                "uc_setters",
                f"修改與驗證欄位條件（{len(setters)} 個 Setter）",
                setters[0]["start_line"],
                "呼叫端系統",
                f"{sys_name} 物件已建立完成",
                f"透過 {s_names} 更新輸入條件；每個 Setter 均內建防呆範圍檢核（if 條件通過才寫入並視需要自動重算衍生欄位）。",
                "若傳入數值超出合法範圍（例如人數超過容量、時數非 1~12），系統安全忽略不修改以維持資料不變式。",
            )
            links.append({"from": "act_client", "to": "uc_setters", "kind": "association", "label": ""})

        # UC 3+: Core Business Methods (e.g., calculate, roomFee, calculateAdjustment, total)
        biz_uc_ids: dict[str, str] = {}
        for bm in biz_methods[:4]:
            uid = f"uc_biz_{bm['name']}"
            biz_uc_ids[bm["name"]] = uid
            body_txt = "\n".join(c for _, c in bm["body_lines"][1:])
            logic_hints = []
            if "switch" in body_txt:
                logic_hints.append("switch 多路規格分流")
            if "for(" in body_txt or "for (" in body_txt:
                logic_hints.append("for 迴圈分段累加")
            if "if(" in body_txt or "if (" in body_txt:
                logic_hints.append("if/else 折扣與規則判定")
            hint_str = "（含 " + "、".join(logic_hints) + "）" if logic_hints else ""
            vis_lbl = "私有內部運算" if bm["vis"] == "-" else "公開核心計算"
            add_uc(
                uid,
                f"{vis_lbl}：{bm['name']}()",
                bm["start_line"],
                "內部規則引擎" if bm["vis"] == "-" else "呼叫端 / 內部引擎",
                f"物件必要狀態欄位已設定完成",
                f"執行 `{bm['name']}({_format_params_uml(bm['params_raw'])}) : {bm['return_type']}`{hint_str}，負責核心領域規則運算並更新衍生欄位或回傳結果。",
                "無（純記憶體決定性計算）。",
            )
            if bm["vis"] == "+":
                links.append({"from": uid, "to": "act_engine", "kind": "association", "label": "規則運算"})

        # Wire authentic <<include>> arrows from constructors, setters, and business methods!
        for c in ctors:
            for called_mn in calls_by_block.get(f"constructor:{c['name']}:{c['start_line']}", set()):
                if called_mn in biz_uc_ids:
                    links.append({"from": "uc_create", "to": biz_uc_ids[called_mn], "kind": "include", "label": "«include»"})
        for s in setters:
            for called_mn in calls_by_block.get(f"method:{s['name']}:{s['start_line']}", set()):
                if called_mn in biz_uc_ids and not any(l["from"] == "uc_setters" and l["to"] == biz_uc_ids[called_mn] for l in links):
                    links.append({"from": "uc_setters", "to": biz_uc_ids[called_mn], "kind": "include", "label": "«include»"})
        for bm in biz_methods[:4]:
            src_uid = biz_uc_ids[bm["name"]]
            for called_mn in calls_by_block.get(f"method:{bm['name']}:{bm['start_line']}", set()):
                if called_mn in biz_uc_ids:
                    links.append({"from": src_uid, "to": biz_uc_ids[called_mn], "kind": "include", "label": "«include»"})

        # UC: Query Getters
        if getters:
            g_preview = "、".join(g["name"] for g in getters[:5]) + ("..." if len(getters) > 5 else "")
            add_uc(
                "uc_getters",
                f"查詢明細與衍生欄位（{len(getters)} 個 Getter）",
                getters[0]["start_line"],
                "呼叫端系統",
                f"{sys_name} 已完成計算",
                f"提供唯讀讀取介面（{g_preview}），安全取得封裝欄位與計算後的租金、折扣、加價、設備費及總額。",
                "無。",
            )
            links.append({"from": "act_client", "to": "uc_getters", "kind": "association", "label": ""})

        # UC: Formatted Report / Display
        if disp_methods:
            dm = disp_methods[0]
            add_uc(
                "uc_show",
                f"產出格式化明細報表：{dm['name']}()",
                dm["start_line"],
                "呼叫端系統",
                f"{sys_name} 已完成各項費用試算",
                f"呼叫 `{dm['name']}()` 組合多行人類可讀報價／明細字串回傳給前端介面或主控台列印。",
                "無。",
            )
            links.append({"from": "act_client", "to": "uc_show", "kind": "association", "label": ""})
            for called_mn in calls_by_block.get(f"method:{dm['name']}:{dm['start_line']}", set()):
                if called_mn in biz_uc_ids:
                    links.append({"from": "uc_show", "to": biz_uc_ids[called_mn], "kind": "include", "label": "«include»"})

        insights = [
            {
                "title": f"純領域模型（Domain Entity）使用案例切分：{pkg_prefix}{sys_name}",
                "detail": f"系統辨識本類別為「無 `main()` 的核心業務實體類別」，自動從 **{len(ctors)} 個建構子、{len(setters)} 個驗證 Setter、{len(biz_methods)} 個核心運算方法、{len(getters)} 個查詢 Getter 與 {len(disp_methods)} 個報表方法** 萃取出 {len(use_cases)} 個高階使用案例。",
            },
            {
                "title": "真實呼叫鏈轉換為 «include» 依賴",
                "detail": "凡是程式碼中 A 方法必定呼叫 B 方法（例如建構子與驗證 Setter 呼叫 `calculate()`、`calculate()` 呼叫 `roomFee()` 與 `calculateAdjustment()`、`show()` 呼叫 `total()`），皆自動繪製為標準 UML 2.5 虛線 `«include»` 箭頭。",
            },
        ]
        return {
            "system_name": f"{pkg_prefix}{sys_name} 系統邊界",
            "actors": actors,
            "use_cases": use_cases,
            "links": links,
            "specifications": specs,
            "insights": insights,
        }

    # Case B: Entry-point / Swing GUI / Concurrent Application
    if is_swing:
        actors.append({"id": "act_user", "name": "終端使用者\n(User)", "side": "left", "role": "主要參與者：操作視窗介面與點擊元件"})
    else:
        actors.append({"id": "act_user", "name": "程式啟動者\n(User / CLI)", "side": "left", "role": "主要參與者：啟動 Java SE 21 程式並檢視執行結果"})

    if has_edt:
        actors.append({"id": "act_sys", "name": "Swing EDT\n事件執行緒", "side": "right", "role": "次要系統參與者：負責單執行緒安全繪製畫面與派發 UI 事件"})
    elif has_vt:
        actors.append({"id": "act_sys", "name": "JVM Loom\n虛擬執行緒排程", "side": "right", "role": "次要系統參與者：高併發調度輕量級 Virtual Threads"})
    elif has_console:
        actors.append({"id": "act_sys", "name": "標準主控台\n(System.out)", "side": "right", "role": "次要系統參與者：接收並呈現運算輸出結果"})

    main_ln = next((x["line_no"] for x in line_explanations if "main(" in x["code"]), 1)
    ctor_ln = next((x["line_no"] for x in line_explanations if x["category"] == "constructor"), main_ln)
    catch_ln = next((x["line_no"] for x in line_explanations if "catch" in x["code"]), main_ln)

    if is_swing:
        add_uc(
            "uc_launch",
            f"啟動 {sys_name} 桌面視窗",
            main_ln,
            "終端使用者",
            "本機已安裝 Java 執行環境（JRE/JDK 21）",
            "透過 main() 呼叫 EventQueue.invokeLater() 將建立視窗任務派發至 EDT 執行緒，實體化主視窗並設為可見。",
            "若初始化過程發生例外，由例外處理使用案例攔截並印出堆疊追蹤。",
        )
        links.append({"from": "act_user", "to": "uc_launch", "kind": "association", "label": ""})
        if has_edt:
            links.append({"from": "uc_launch", "to": "act_sys", "kind": "association", "label": "排程執行"})

        add_uc(
            "uc_init_ui",
            "組裝主畫布 (contentPane) 與版面元件",
            ctor_ln,
            "Swing EDT 事件執行緒",
            "觸發主視窗建構子 new " + sys_name + "()",
            "設定視窗標題、關閉行為與座標尺寸，建立 JPanel 主面板與 EmptyBorder 邊距，掛載內容畫布並擺放子元件。",
            "若 contentPane 未先 new 即呼叫方法將引發 NullPointerException。",
        )
        links.append({"from": "uc_launch", "to": "uc_init_ui", "kind": "include", "label": "«include»"})

        btn_matches = re.findall(r'new\s+JButton\s*\(\s*"([^"]+)"', code)
        if btn_matches or "addActionListener" in code:
            btn_lbl = btn_matches[0] if btn_matches else "互動按鈕"
            btn_ln = next((x["line_no"] for x in line_explanations if "addActionListener" in x["code"] or "JButton" in x["code"]), ctor_ln)
            add_uc(
                "uc_interact",
                f"點擊「{btn_lbl}」觸發互動回應",
                btn_ln,
                "終端使用者",
                "主視窗已開啟並呈現在螢幕上",
                f"使用者點擊按鈕「{btn_lbl}」，Swing EDT 觸發 ActionListener 回呼並執行互動動作。",
                "若事件內含耗時阻塞運算可能造成 UI 短暫凍結。",
            )
            links.append({"from": "act_user", "to": "uc_interact", "kind": "association", "label": ""})
            if has_edt:
                links.append({"from": "uc_interact", "to": "act_sys", "kind": "association", "label": "派發事件"})

        if "EXIT_ON_CLOSE" in code or "setDefaultCloseOperation" in code:
            close_ln = next((x["line_no"] for x in line_explanations if "setDefaultCloseOperation" in x["code"]), ctor_ln)
            add_uc(
                "uc_close",
                "關閉視窗並安全終止程式",
                close_ln,
                "終端使用者",
                "應用程式視窗正在執行中",
                "使用者按下視窗右上角關閉鈕，系統依 EXIT_ON_CLOSE 規則釋放視窗資源並結束 JVM。",
                "無。",
            )
            links.append({"from": "act_user", "to": "uc_close", "kind": "association", "label": ""})
    else:
        add_uc(
            "uc_run",
            f"執行 {sys_name} 主流程",
            main_ln,
            "程式啟動者",
            "JVM 啟動並進入 main(String[] args)",
            "依序初始化所需物件與資料結構，驅動核心運算邏輯並產出執行結果。",
            "遇到未預期錯誤時觸發例外處理或中止回報。",
        )
        links.append({"from": "act_user", "to": "uc_run", "kind": "association", "label": ""})

        helper_methods = [x for x in line_explanations if x["category"] == "method" and "main(" not in x["code"] and "run(" not in x["code"]]
        for idx, hm in enumerate(helper_methods[:2], start=1):
            m_name = re.search(r"\b(\w+)\s*\(", hm["code"])
            mn = m_name.group(1) if m_name else f"method{idx}"
            add_uc(
                f"uc_m_{idx}",
                f"執行模式比對分流：{mn}()" if has_switch else f"執行封裝業務邏輯：{mn}()",
                hm["line_no"],
                "系統內部呼叫",
                f"主流程傳入有效參數呼叫 {mn}()",
                "依據輸入物件型別或數值條件進行計算／模式比對，並將結果回傳給主流程。",
                "若參數型別不符或為 null，可能拋出對應執行期例外。",
            )
            links.append({"from": "uc_run", "to": f"uc_m_{idx}", "kind": "include", "label": "«include»"})

        if has_vt:
            vt_ln = next((x["line_no"] for x in line_explanations if "VirtualThread" in x["code"] or "submit" in x["code"]), main_ln)
            add_uc("uc_vt", "併發派發 Java 21 虛擬執行緒任務", vt_ln, "JVM Loom 排程器", "try-with-resources 開啟虛擬執行緒池", "將多筆任務並行提交至 Virtual Threads 執行並自動關閉資源。", "任務中斷時自動釋放資源。")
            links.append({"from": "uc_run", "to": "uc_vt", "kind": "include", "label": "«include»"})
            links.append({"from": "uc_vt", "to": "act_sys", "kind": "association", "label": "輕量調度"})
        elif has_stream:
            st_ln = next((x["line_no"] for x in line_explanations if ".stream()" in x["code"]), main_ln)
            add_uc("uc_stream", "Stream 流水線篩選與轉換資料", st_ln, "系統內部引擎", "原始資料集合已建立完成", "透過 filter → map → toList 宣告式管線產出全新結果清單。", "空集合安全回傳空清單。")
            links.append({"from": "uc_run", "to": "uc_stream", "kind": "include", "label": "«include»"})
        elif has_loop:
            lp_ln = next((x["line_no"] for x in line_explanations if x["category"] == "loop"), main_ln)
            add_uc("uc_loop", "批次迴圈反覆演算與累積結果", lp_ln, "系統內部引擎", "初始變數與迴圈邊界設定完成", "依迴圈條件逐輪重複執行運算與累加直到終止。", "避免無窮迴圈。")
            links.append({"from": "uc_run", "to": "uc_loop", "kind": "include", "label": "«include»"})

        if has_console:
            pr_ln = next((x["line_no"] for x in line_explanations if "System.out" in x["code"]), main_ln)
            add_uc("uc_out", "輸出執行結果至主控台", pr_ln, "標準主控台", "核心計算已完成", "呼叫 System.out.println() 印出最終結果。", "無。")
            links.append({"from": "uc_run", "to": "uc_out", "kind": "include", "label": "«include»"})
            if any(a["id"] == "act_sys" for a in actors):
                links.append({"from": "uc_out", "to": "act_sys", "kind": "association", "label": "輸出"})

    if has_try:
        target_base = use_cases[0]["id"] if use_cases else "uc_run"
        add_uc("uc_err", "攔截例外並進行錯誤保護／紀錄", catch_ln, "系統錯誤處理器", "主流程執行期間拋出異常", "由 try-catch 或 try-with-resources 攔截異常並紀錄或釋放資源。", "條件觸發之擴充流程。")
        links.append({"from": "uc_err", "to": target_base, "kind": "extend", "label": "«extend»"})

    insights = [
        {
            "title": "系統邊界與參與者（Actor）分工",
            "detail": f"使用案例圖以 **{pkg_prefix}{sys_name}** 劃定系統邊界：左側為主動發起需求的**主要參與者**，右側為協助排程或輸出的**次要系統參與者**，共識別出 **{len(use_cases)} 個核心使用案例**。",
        },
        {
            "title": "«include»（必要包含）與 «extend»（例外擴充）差異",
            "detail": "箭頭標示 `«include»` 代表每次執行主案例「必定會呼叫」的子功能；標示 `«extend»` 則代表只在特定條件（如發生例外進入 `catch`）時才插入的擴充流程。",
        },
    ]

    return {
        "system_name": f"{pkg_prefix}{sys_name} 系統邊界",
        "actors": actors,
        "use_cases": use_cases,
        "links": links,
        "specifications": specs,
        "insights": insights,
    }


# ---------------------------------------------------------------------------
# 3. UML 2.5 Sequence Diagram (循序圖)
# ---------------------------------------------------------------------------

def _build_domain_entity_sequence(lines: list[str], cls_name: str) -> dict[str, Any]:
    """Build authentic Client -> Domain Entity Lifecycle & Internal Call-Graph Sequence Diagram."""
    blocks = _extract_method_blocks(lines, cls_name)
    ctors = sorted([b for b in blocks if b["kind"] == "constructor"], key=lambda x: len(x["param_names"]))
    methods_by_name = {b["name"]: b for b in blocks if b["kind"] == "method"}
    setters = [b for b in blocks if _classify_method_role(b) == "setter"]
    disp_methods = [b for b in blocks if _classify_method_role(b) == "display"]

    lifelines = [
        {"id": "ll_client", "label": "Client / 呼叫端", "stereotype": "«actor»"},
        {"id": "ll_obj", "label": f"quote : {cls_name}", "stereotype": "«entity instance»"},
        {"id": "ll_calc", "label": "內部計價 / 規則引擎", "stereotype": "«self operations»"},
    ]
    messages: list[dict[str, Any]] = []
    fragments: list[dict[str, Any]] = []

    def add_msg(src: str, dst: str, label: str, kind: str, line_no: int, detail: str) -> int:
        idx = len(messages)
        messages.append({
            "seq": idx + 1,
            "from": src,
            "to": dst,
            "label": label[:48],
            "kind": kind,
            "line_no": line_no,
            "detail": detail,
        })
        return idx

    def trace_method_calls(block: dict[str, Any], visited: set[str]) -> None:
        """Trace switch/loop/if fragments and internal method invocations inside a business method."""
        if block["name"] in visited or len(messages) >= 22:
            return
        visited.add(block["name"])
        body_lines = block["body_lines"][1:]

        # Check high-level control structures inside this method
        has_switch = any(RE_SWITCH.match(c) for _, c in body_lines)
        has_for = any(RE_FOR.match(c) for _, c in body_lines)
        if_lines = [(ln, c) for ln, c in body_lines if RE_IF.match(c)]

        if has_switch:
            sw_ln, sw_c = next((ln, c) for ln, c in body_lines if RE_SWITCH.match(c))
            msw = RE_SWITCH.match(sw_c)
            sw_expr = msw.group(1).strip() if msw else "條件"
            cases = [RE_CASE.match(c).group(1).strip() for _, c in body_lines if RE_CASE.match(c)]
            s_idx = add_msg("ll_calc", "ll_calc", f"switch({sw_expr}) 規格分流", "self", sw_ln, f"依 `{sw_expr}` 比對分支（{' / '.join(cases[:4])}），設定對應費率與容量欄位。")
            fragments.append({"kind": "alt", "guard": f"switch ({sw_expr}): {' | '.join(cases[:3])}", "start_idx": s_idx, "end_idx": s_idx})

        if has_for:
            fln, fc = next((ln, c) for ln, c in body_lines if RE_FOR.match(c))
            mf = RE_FOR.match(fc)
            loop_guard = f"{mf.group(1).strip()}; {mf.group(2).strip()}" if mf else "迴圈區間"
            s_idx = add_msg("ll_calc", "ll_calc", f"逐輪累積計算 ({loop_guard})", "self", fln, f"執行迴圈 `{fc}`，並於迴圈內依條件分段套用原價或折扣費率累加總和。")
            fragments.append({"kind": "loop", "guard": loop_guard, "start_idx": s_idx, "end_idx": s_idx})
        elif if_lines and not has_switch:
            guards = [RE_IF.match(c).group(2).strip() for _, c in if_lines[:2]]
            s_idx = add_msg("ll_calc", "ll_calc", f"套用規則條件計算", "self", if_lines[0][0], f"依條件分支 `{ ' / '.join(guards) }` 計算折扣或加價等衍生欄位。")
            fragments.append({"kind": "alt", "guard": " | ".join(guards), "start_idx": s_idx, "end_idx": s_idx})

        # Trace calls to other methods in the same class
        for ln, c in body_lines:
            for mn, target_b in methods_by_name.items():
                if mn == block["name"]:
                    continue
                if re.search(rf"\b{re.escape(mn)}\s*\(", c) and not c.startswith("return "):
                    m_arg = re.search(rf"\b{re.escape(mn)}\s*\(([^)]*)\)", c)
                    arg_s = m_arg.group(1).strip() if m_arg else ""
                    add_msg("ll_obj", "ll_calc", f"{mn}({arg_s})", "sync", ln, f"呼叫同類別方法 `{mn}({arg_s})`（{ 'private 內部方法' if target_b['vis'] == '-' else 'public 運算方法' }）。")
                    trace_method_calls(target_b, visited)
                    if target_b["return_type"] and target_b["return_type"] != "void":
                        add_msg("ll_calc", "ll_obj", f"return {target_b['return_type']} 計算結果", "reply", target_b["end_line"], f"`{mn}()` 運算結束並回傳 `{target_b['return_type']}` 結果寫入欄位。")

    # 1. Constructor creation & `this(...)` delegation
    if ctors:
        first_c = ctors[0]
        p_preview = ", ".join(first_c["param_names"][:3]) + (", ..." if len(first_c["param_names"]) > 3 else "")
        add_msg("ll_client", "ll_obj", f"«create» new {cls_name}({p_preview})", "create", first_c["start_line"], f"呼叫端建立 `{cls_name}` 物件實體（先進入 {len(first_c['param_names'])} 參數建構子）。")
        # Check if first constructor delegates via `this(...)` to full constructor
        has_delegation = any(RE_SUPER_THIS.match(c) and c.startswith("this(") for _, c in first_c["body_lines"][1:])
        full_c = ctors[-1]
        if has_delegation and len(ctors) > 1:
            del_ln = next(ln for ln, c in first_c["body_lines"][1:] if c.startswith("this("))
            add_msg("ll_obj", "ll_obj", f"this(..., default) 轉呼叫完整建構子", "self", del_ln, f"重載建構子透過 `this(...)` 委派給 {len(full_c['param_names'])} 參數完整建構子，避免初始化邏輯重複。")

        # Trace methods called from full constructor (e.g., calculate())
        for ln, c in full_c["body_lines"][1:]:
            for mn, target_b in methods_by_name.items():
                if re.search(rf"\b{re.escape(mn)}\s*\(", c):
                    add_msg("ll_obj", "ll_calc", f"{mn}() 初始化試算", "sync", ln, f"建構子設定完初始欄位後自動呼叫 `{mn}()` 計算所有 `/` 衍生屬性。")
                    trace_method_calls(target_b, set())
        add_msg("ll_obj", "ll_client", f"return {cls_name} 實例 (已完成試算)", "reply", full_c["end_line"], f"`{cls_name}` 建構與初次運算完成，回傳可用物件參考。")

    # 2. Representative Validated Setter update
    recalc_setters = [s for s in setters if any(re.search(rf"\b{re.escape(mn)}\s*\(", "\n".join(c for _, c in s["body_lines"][1:])) for mn in methods_by_name)]
    rep_setter = recalc_setters[0] if recalc_setters else (setters[0] if setters else None)
    if rep_setter:
        s_if = next((RE_IF.match(c).group(2).strip() for _, c in rep_setter["body_lines"][1:] if RE_IF.match(c)), "參數合法")
        s_idx = add_msg("ll_client", "ll_obj", f"{rep_setter['name']}({', '.join(rep_setter['param_names'])})", "sync", rep_setter["start_line"], f"呼叫端變更條件，由 Setter 執行驗證規則（共 {len(setters)} 個驗證 Setter）。")
        called_recalc = next((mn for mn in methods_by_name if re.search(rf"\b{re.escape(mn)}\s*\(", "\n".join(c for _, c in rep_setter["body_lines"][1:]))), None)
        e_idx = s_idx
        if called_recalc:
            e_idx = add_msg("ll_obj", "ll_calc", f"{called_recalc}() 條件變更自動重算", "sync", rep_setter["end_line"] - 1, f"驗證通過並更新欄位後立即重呼叫 `{called_recalc}()` 確保所有費用同步一致。")
        fragments.append({"kind": "opt", "guard": f"驗證通過 [{s_if[:32]}{'...' if len(s_if) > 32 else ''}]", "start_idx": s_idx, "end_idx": e_idx})

    # 3. Display / Report method (e.g., show() -> total())
    if disp_methods:
        dm = disp_methods[0]
        add_msg("ll_client", "ll_obj", f"{dm['name']}() 取得明細報表", "sync", dm["start_line"], f"呼叫端請求格式化報表輸出 `{dm['name']}()`。")
        dm_body = "\n".join(c for _, c in dm["body_lines"][1:])
        for mn, tb in methods_by_name.items():
            if mn != dm["name"] and re.search(rf"\b{re.escape(mn)}\s*\(", dm_body):
                add_msg("ll_obj", "ll_calc", f"{mn}() 彙總最終金額", "sync", dm["end_line"] - 1, f"組裝報表時呼叫 `{mn}()` 彙總應付金額。")
                add_msg("ll_calc", "ll_obj", f"return {tb['return_type']} 總額", "reply", tb["end_line"], f"回傳最終彙總數值。")
        add_msg("ll_obj", "ll_client", "return 格式化報表字串", "reply", dm["end_line"], "將完整報價單文字回傳給呼叫端顯示。")

    insights = [
        {
            "title": f"領域物件完整生命週期循序圖（Client → {cls_name} → 內部計價引擎）",
            "detail": f"因 `{cls_name}` 為無 `main()` 的業務實體類別，本循序圖自動追蹤真實物件生命週期：**建立實例 (`«create»`) → 建構子 `this(...)` 委派 → 內部核心方法呼叫鏈 (`switch`/`loop`/`alt`) → Setter 條件驗證重算 (`opt`) → 產出報表並回傳**。",
        },
        {
            "title": "組合片段（Combined Fragments）精準對照程式邏輯",
            "detail": "圖中自動標出 `alt`（`switch`/`if-else` 多路分支）、`loop`（`for` 分段計費迴圈）與 `opt`（Setter 條件通過才執行重算），點擊任意訊息即可對照左側確切行號。",
        },
    ]

    return {
        "lifelines": lifelines,
        "messages": messages,
        "fragments": fragments,
        "insights": insights,
    }


def build_uml_sequence_diagram(
    lines: list[str],
    code: str,
    class_uml: dict[str, Any],
    line_explanations: list[dict[str, Any]],
) -> dict[str, Any]:
    """Build chronological UML 2.5 Sequence Diagram (supports both `main()` apps and Domain Entities)."""
    declared = [c for c in class_uml["classes"] if not c["is_external"]]
    main_cls = declared[-1]["name"] if declared else "MainApp"
    has_main = bool(re.search(r"\bstatic\s+void\s+main\s*\(", code))

    if not has_main and declared:
        return _build_domain_entity_sequence(lines, main_cls)

    lifelines: list[dict[str, str]] = []
    ll_ids: set[str] = set()

    def ensure_ll(lid: str, label: str, stereotype: str = "") -> str:
        if lid not in ll_ids:
            ll_ids.add(lid)
            lifelines.append({"id": lid, "label": label, "stereotype": stereotype})
        return lid

    messages: list[dict[str, Any]] = []
    fragments: list[dict[str, Any]] = []

    def add_msg(src: str, dst: str, label: str, kind: str, line_no: int, detail: str) -> int:
        idx = len(messages)
        messages.append({
            "seq": idx + 1,
            "from": src,
            "to": dst,
            "label": label[:46],
            "kind": kind,
            "line_no": line_no,
            "detail": detail,
        })
        return idx

    ensure_ll("ll_jvm", "User / JVM", "«actor»")
    ensure_ll("ll_main", main_cls, "«main class»")

    main_ln = next((x["line_no"] for x in line_explanations if "main(" in x["code"]), 1)
    add_msg("ll_jvm", "ll_main", "main(args)", "sync", main_ln, "JVM 啟動程式進入點，於 Stack 建立 main() 方法幀。")

    var_to_ll: dict[str, str] = {}
    current_caller = "ll_main"
    in_ctor_ll: str | None = None
    in_edt = False
    frag_stack: list[dict[str, Any]] = []
    brace_depth = 0

    for line_no, raw in enumerate(lines, start=1):
        clean = _strip_comment(raw)
        if not clean:
            continue

        # Handle Allman `{` opening for pending fragments
        if clean == "{":
            brace_depth += 1
            for f in frag_stack:
                if not f["opened"]:
                    f["opened"] = True
            continue

        if clean.startswith("}"):
            brace_depth += clean.count("{") - clean.count("}")
            while frag_stack and frag_stack[-1]["opened"] and brace_depth <= frag_stack[-1]["depth"]:
                f = frag_stack.pop()
                if len(messages) - 1 >= f["start_idx"]:
                    fragments.append({
                        "kind": f["kind"],
                        "guard": f["guard"],
                        "start_idx": f["start_idx"],
                        "end_idx": len(messages) - 1,
                    })
            if in_ctor_ll and brace_depth <= 1:
                in_ctor_ll = None
                current_caller = "ll_main"
            if in_edt and brace_depth <= 2:
                in_edt = False
                current_caller = "ll_main"
            continue

        if len(messages) >= 24:
            brace_depth += clean.count("{") - clean.count("}")
            continue

        m_ct = RE_CTOR.match(clean)
        if m_ct and m_ct.group(2) == main_cls and line_opens_block(clean, line_no, lines):
            inst_ll = ensure_ll("ll_frame", f"this : {main_cls}", "«instance»")
            in_ctor_ll = inst_ll
            current_caller = inst_ll
            brace_depth += clean.count("{") - clean.count("}")
            continue

        if "invokeLater" in clean:
            edt_ll = ensure_ll("ll_edt", "EventQueue", "«Swing EDT»")
            add_msg(current_caller, edt_ll, "invokeLater(Runnable)", "async", line_no, "以非同步訊息將建立視窗的 Runnable 任務排入 Swing EDT 事件佇列。")
            in_edt = True
            current_caller = edt_ll
            brace_depth += clean.count("{") - clean.count("}")
            continue

        if "newVirtualThreadPerTaskExecutor" in clean:
            vt_ll = ensure_ll("ll_vt", "executor : Loom", "«Java 21 VT»")
            add_msg(current_caller, vt_ll, "«create» newVirtualThreadPerTaskExecutor()", "create", line_no, "開啟 Java 21 虛擬執行緒池資源（離開 try 區塊後自動 close）。")
            var_to_ll["executor"] = vt_ll
            frag_stack.append({"kind": "opt", "guard": "try-with-resources (自動關閉)", "start_idx": len(messages), "depth": brace_depth, "opened": "{" in clean})
            brace_depth += clean.count("{") - clean.count("}")
            continue

        if RE_FOR.match(clean):
            mf = RE_FOR.match(clean)
            assert mf is not None
            frag_stack.append({"kind": "loop", "guard": f"{mf.group(1).strip()}; {mf.group(2).strip()}", "start_idx": len(messages), "depth": brace_depth, "opened": "{" in clean})
            brace_depth += clean.count("{") - clean.count("}")
            continue
        if RE_FOREACH.match(clean):
            mfe = RE_FOREACH.match(clean)
            assert mfe is not None
            frag_stack.append({"kind": "loop", "guard": f"for each {mfe.group(2)} in {mfe.group(3).strip()}", "start_idx": len(messages), "depth": brace_depth, "opened": "{" in clean})
            brace_depth += clean.count("{") - clean.count("}")
            continue
        if RE_WHILE.match(clean):
            mw = RE_WHILE.match(clean)
            assert mw is not None
            frag_stack.append({"kind": "loop", "guard": mw.group(1).strip(), "start_idx": len(messages), "depth": brace_depth, "opened": "{" in clean})
            brace_depth += clean.count("{") - clean.count("}")
            continue
        if RE_IF.match(clean):
            mi = RE_IF.match(clean)
            assert mi is not None
            frag_stack.append({"kind": "alt", "guard": mi.group(2).strip(), "start_idx": len(messages), "depth": brace_depth, "opened": "{" in clean})
            brace_depth += clean.count("{") - clean.count("}")
            continue
        if RE_SWITCH.match(clean):
            ms = RE_SWITCH.match(clean)
            assert ms is not None
            frag_stack.append({"kind": "alt", "guard": f"switch ({ms.group(1).strip()})", "start_idx": len(messages), "depth": brace_depth, "opened": "{" in clean})
            brace_depth += clean.count("{") - clean.count("}")
            continue
        if RE_TRY.match(clean):
            frag_stack.append({"kind": "opt", "guard": "try / catch 例外保護區", "start_idx": len(messages), "depth": brace_depth, "opened": "{" in clean})
            brace_depth += clean.count("{") - clean.count("}")
            continue

        m_var_new = re.match(r"^\s*(?:[\w<>\[\]]+\s+)?(\w+)\s*=\s*new\s+([\w<>]+)\s*\(([^)]*)\)\s*;", clean)
        if m_var_new:
            vname, cls_raw, args = m_var_new.group(1), m_var_new.group(2), m_var_new.group(3).strip()
            cls_clean = _base_type(cls_raw)
            if cls_clean == main_cls:
                dst = ensure_ll("ll_frame", f"this : {main_cls}", "«instance»")
            else:
                dst = ensure_ll(f"ll_{vname}", f"{vname} : {cls_clean}", "«object»") if len(lifelines) < 6 else lifelines[-1]["id"]
            var_to_ll[vname] = dst
            add_msg(current_caller, dst, f"«create» new {cls_clean}({args[:18]})", "create", line_no, f"在 Heap 配置並初始化 `{cls_clean}` 實體，回傳參考給 `{vname}`。")
            if cls_clean != main_cls:
                add_msg(dst, current_caller, f"return {vname} ref", "reply", line_no, f"建構完成，將 `{vname}` 記憶體位址交回呼叫端。")
            brace_depth += clean.count("{") - clean.count("}")
            continue

        mp = RE_PRINT.search(clean)
        if mp:
            out_ll = ensure_ll("ll_out", "System.out", "«console»")
            arg = mp.group(2).strip()
            m_inner = re.match(r"^(\w+)\(([^)]*)\)$", arg)
            if m_inner and m_inner.group(1) not in ("String", "Math"):
                add_msg(current_caller, current_caller, f"{m_inner.group(1)}({m_inner.group(2)})", "self", line_no, f"呼叫內部輔助方法 `{m_inner.group(1)}()` 進行計算或模式比對。")
            add_msg(current_caller, out_ll, f"println({arg[:26]})", "sync", line_no, f"將 `{arg}` 結果同步輸出至主控台。")
            brace_depth += clean.count("{") - clean.count("}")
            continue

        if ".submit(" in clean:
            vt_ll = var_to_ll.get("executor") or ensure_ll("ll_vt", "executor : Loom", "«Java 21 VT»")
            add_msg(current_caller, vt_ll, "submit(() -> task)", "async", line_no, "非同步提交任務給 Java 21 虛擬執行緒並行執行。")
            brace_depth += clean.count("{") - clean.count("}")
            continue

        m_call = RE_METHOD_CALL.match(clean)
        if m_call:
            recv, mname, args = (m_call.group(1) or "").strip(), m_call.group(2), m_call.group(3).strip()
            if recv and recv in var_to_ll:
                dst = var_to_ll[recv]
                kind = "self" if dst == current_caller else "sync"
                add_msg(current_caller, dst, f"{mname}({args[:22]})", kind, line_no, f"向物件 `{recv}` 發送同步訊息呼叫 `.{mname}()`。")
            elif recv == "JOptionPane":
                dst = ensure_ll("ll_dlg", "JOptionPane", "«dialog»")
                add_msg(current_caller, dst, f"{mname}({args[:20]})", "sync", line_no, "彈出標準訊息對話框通知使用者。")
            elif not recv and mname in API_METHOD_KNOWLEDGE:
                add_msg(current_caller, current_caller, f"{mname}({args[:22]})", "self", line_no, f"呼叫自身繼承自父類別的方法 `{mname}()` 完成設定。")
            brace_depth += clean.count("{") - clean.count("}")
            continue

        mr = RE_RETURN.match(clean)
        if mr and current_caller != "ll_main":
            add_msg(current_caller, "ll_main", f"return {mr.group(1).strip()[:24]}", "reply", line_no, "方法執行完畢並回傳計算結果。")

        brace_depth += clean.count("{") - clean.count("}")

    while frag_stack:
        f = frag_stack.pop()
        if len(messages) - 1 >= f["start_idx"]:
            fragments.append({
                "kind": f["kind"],
                "guard": f["guard"],
                "start_idx": f["start_idx"],
                "end_idx": len(messages) - 1,
            })

    if messages and messages[-1]["kind"] != "reply":
        add_msg("ll_main", "ll_jvm", "流程啟動／執行完成", "reply", len(lines), "主進入點呼叫結束，將控制權交還 JVM（若為 GUI 則由 EDT 持續傾聽事件）。")

    insights = [
        {
            "title": "時間軸由上而下：看懂物件之間的呼叫順序",
            "detail": f"本循序圖共建立 **{len(lifelines)} 條生命線（Lifelines）** 與 **{len(messages)} 筆互動訊息**，忠實還原執行期各物件「何時誕生（`«create»`）、誰呼叫誰、何時回傳（虛線回覆）」的精確先後次序。",
        },
        {
            "title": "同步呼叫 vs. 非同步排程與組合片段（Combined Fragments）",
            "detail": "實心實線箭頭代表「同步等待回傳」；開放箭頭代表「非同步派發（如 `EventQueue.invokeLater` 或 Java 21 `Virtual Thread submit`）」；外框標示 `loop` / `alt` / `opt` 的區塊則對應迴圈、條件分流與例外保護範圍。",
        },
    ]

    return {
        "lifelines": lifelines,
        "messages": messages,
        "fragments": fragments,
        "insights": insights,
    }


# ---------------------------------------------------------------------------
# 4. UML 2.5 Activity Diagram (活動圖 — Swimlanes, Guards, Decisions, Fork/Join)
# ---------------------------------------------------------------------------

def _build_domain_entity_activity(lines: list[str], cls_name: str) -> dict[str, Any]:
    """Build focused 3-swimlane UML Activity Diagram for Domain Entity classes (skipping trivial getters)."""
    blocks = _extract_method_blocks(lines, cls_name)
    ctors = [b for b in blocks if _classify_method_role(b) == "constructor"]
    setters = [b for b in blocks if _classify_method_role(b) == "setter"]
    biz = [b for b in blocks if _classify_method_role(b) == "business"]
    disp = [b for b in blocks if _classify_method_role(b) == "display"]

    swimlanes = [
        {"id": "lane_0", "title": "建構初始化 & 條件驗證"},
        {"id": "lane_1", "title": "核心運算 & 分支決策"},
        {"id": "lane_2", "title": "總額彙整 & 報表輸出"},
    ]
    nodes: list[dict[str, Any]] = []
    edges: list[dict[str, Any]] = []
    seq = 0

    def add_node(kind: str, lane_idx: int, label: str, sublabel: str, line_no: int, guard_hint: str = "") -> str:
        nonlocal seq
        seq += 1
        nid = f"act_{seq}"
        nodes.append({
            "id": nid,
            "kind": kind,
            "lane": lane_idx,
            "label": label[:30],
            "sublabel": sublabel[:44],
            "line_no": line_no,
            "guard_hint": guard_hint,
        })
        return nid

    def connect(src: str, dst: str, guard: str = "", kind: str = "normal") -> None:
        edges.append({"from": src, "to": dst, "guard": guard, "kind": kind})

    prev_id = add_node("initial", 0, "起始點", f"建立 {cls_name}", ctors[0]["start_line"] if ctors else 1)

    if ctors:
        c_full = ctors[-1]
        if len(ctors) > 1:
            n_del = add_node("action", 0, f"建構子重載委派 this(...)", f"由 {len(ctors[0]['param_names'])} 參數版補預設值轉呼叫", ctors[0]["start_line"])
            connect(prev_id, n_del, "[使用簡化建構子]")
            prev_id = n_del
        n_init = add_node("action", 0, f"初始化核心欄位 ({len(c_full['param_names'])}項)", ", ".join(c_full["param_names"][:5]), c_full["start_line"])
        connect(prev_id, n_init)
        prev_id = n_init

    if setters:
        n_set = add_node("decision", 0, f"Setter 防呆驗證 ({len(setters)}組)", "檢查數值／人數／時數範圍", setters[0]["start_line"])
        connect(prev_id, n_set, "[條件修改時]")
        prev_id = n_set

    # Trace core business methods in order (calculate, roomFee, calculateAdjustment, total...)
    for bm in biz:
        body = bm["body_lines"][1:]
        is_total = bm["name"] in ("total", "getTotal", "sum") or (len(body) <= 3 and any("return" in c for _, c in body))
        lane = 2 if is_total else 1

        if is_total:
            ret_c = next((c for _, c in body if c.startswith("return")), bm["name"])
            n_tot = add_node("action", 2, f"彙整總計 {bm['name']}()", ret_c.replace("return", "").strip()[:36], bm["start_line"])
            connect(prev_id, n_tot)
            prev_id = n_tot
            continue

        n_enter = add_node("action", lane, f"進入 {bm['name']}()", f"{'private 內部計算' if bm['vis'] == '-' else 'public 核心計算'}", bm["start_line"])
        connect(prev_id, n_enter)
        prev_id = n_enter

        for ln, c in body:
            if len(nodes) >= 18:
                break
            if RE_SWITCH.match(c):
                ms = RE_SWITCH.match(c)
                assert ms is not None
                cases = [RE_CASE.match(bc).group(1).strip() for _, bc in body if RE_CASE.match(bc)]
                nd = add_node("decision", lane, f"switch({ms.group(1).strip()})", " / ".join(cases[:3]), ln)
                connect(prev_id, nd)
                prev_id = nd
            elif RE_FOR.match(c):
                mf = RE_FOR.match(c)
                assert mf is not None
                g = f"{mf.group(1).strip()}; {mf.group(2).strip()}"
                nd = add_node("decision", lane, "迴圈分段累計", g, ln, f"[{g}]")
                connect(prev_id, nd)
                connect(nd, nd, "[繼續下一小時/輪]", kind="loop")
                prev_id = nd
            elif RE_IF.match(c):
                mi = RE_IF.match(c)
                assert mi is not None
                g = mi.group(2).strip()[:28]
                nd = add_node("decision", lane, "規則條件決策", g, ln, f"[{g}]")
                connect(prev_id, nd, "[else if]" if mi.group(1) else "")
                prev_id = nd
            elif RE_ELSE.match(c):
                nd = add_node("action", lane, "套用 else 備案費率", "條件不成立時執行", ln)
                connect(prev_id, nd, "[else]")
                prev_id = nd
            elif re.match(r"^\s*\w+\s*=\s*\w+\s*\*\s*\d+", c):
                nd = add_node("action", lane, c.rstrip(";")[:28], "計算附加項目費用", ln)
                connect(prev_id, nd)
                prev_id = nd

    if disp:
        dm = disp[0]
        n_disp = add_node("action", 2, f"格式化輸出報表 {dm['name']}()", "組合多行明細與應付金額字串", dm["start_line"])
        connect(prev_id, n_disp)
        prev_id = n_disp

    end_id = add_node("final", 2, "報價流程完成", "回傳結果給呼叫端", len(lines))
    connect(prev_id, end_id)

    insights = [
        {
            "title": f"領域運算活動圖（自動略過 {len([b for b in blocks if _classify_method_role(b) == 'getter'])} 個單行 Getter 雜訊）",
            "detail": f"本活動圖聚焦 `{cls_name}` 的真實商業運算主幹線：從左側「建構與防呆驗證泳道」進入中間「`switch` 房型分流 → `for` 分段計費 → `if/else if` 平日折扣／假日加價泳道」，最後交由右側「總額彙整與報表輸出泳道」收尾。",
        },
        {
            "title": "決策菱形 ◇ 與守衛條件 [Guard] 一目了然",
            "detail": "每個菱形均對應原始碼中的 `switch`、`for` 或 `if/else` 業務規則判定，點擊任意節點可立即高亮對照左側程式碼行號。",
        },
    ]

    return {
        "swimlanes": swimlanes,
        "nodes": nodes,
        "edges": edges,
        "insights": insights,
    }


def build_uml_activity_diagram(
    lines: list[str],
    code: str,
    class_uml: dict[str, Any],
    line_explanations: list[dict[str, Any]],
) -> dict[str, Any]:
    """Build authentic UML 2.5 Activity Diagram with Swimlanes, Decision Diamonds, Guards & Fork/Join."""
    declared = [c for c in class_uml["classes"] if not c["is_external"]]
    has_main = bool(re.search(r"\bstatic\s+void\s+main\s*\(", code))
    is_swing = any(k in code for k in ("JFrame", "JPanel", "EventQueue"))
    has_vt = any(k in code for k in ("VirtualThread", "ofVirtual"))

    if not has_main and not is_swing and declared:
        return _build_domain_entity_activity(lines, declared[-1]["name"])

    if is_swing:
        swimlanes = [
            {"id": "lane_0", "title": "Main 主啟動緒"},
            {"id": "lane_1", "title": "Swing EDT 視窗排程"},
            {"id": "lane_2", "title": "建構子與 UI 元件組裝"},
        ]
    elif has_vt:
        swimlanes = [
            {"id": "lane_0", "title": "Main 控制主執行緒"},
            {"id": "lane_1", "title": "Java 21 Virtual Threads 併發池"},
            {"id": "lane_2", "title": "主控台輸出 / 收尾"},
        ]
    else:
        swimlanes = [
            {"id": "lane_0", "title": "主流程控制 (main)"},
            {"id": "lane_1", "title": "運算 / 條件 / 物件方法"},
            {"id": "lane_2", "title": "輸出入 I/O 與結果"},
        ]

    nodes: list[dict[str, Any]] = []
    edges: list[dict[str, Any]] = []
    seq = 0

    def add_node(kind: str, lane_idx: int, label: str, sublabel: str, line_no: int, guard_hint: str = "") -> str:
        nonlocal seq
        seq += 1
        nid = f"act_{seq}"
        nodes.append({
            "id": nid,
            "kind": kind,
            "lane": lane_idx,
            "label": label[:30],
            "sublabel": sublabel[:42],
            "line_no": line_no,
            "guard_hint": guard_hint,
        })
        return nid

    def connect(src: str, dst: str, guard: str = "", kind: str = "normal") -> None:
        edges.append({"from": src, "to": dst, "guard": guard, "kind": kind})

    prev_id = add_node("initial", 0, "起始點", "程式啟動", 1)
    in_ctor = False
    in_edt = False
    fork_id: str | None = None

    for item in line_explanations:
        if len(nodes) >= 20:
            break
        cat = item["category"]
        ln = item["line_no"]
        c_txt = item["code"].strip()

        if cat in ("package", "import", "annotation", "field", "class"):
            continue

        if cat == "constructor":
            in_ctor = True
            nid = add_node("action", 2 if is_swing else 1, "進入建構子初始化", c_txt.split("{")[0].strip()[:36], ln)
            connect(prev_id, nid, "[建立視窗]" if is_swing else "[new 建立實例]")
            prev_id = nid
            continue

        if "invokeLater" in c_txt:
            in_edt = True
            f_id = add_node("fork", 1, "分岔派發至 EDT", "非同步排程至 Swing UI 執行緒", ln)
            connect(prev_id, f_id, "[排入事件佇列]")
            prev_id = f_id
            continue

        if "newVirtualThreadPerTaskExecutor" in c_txt:
            f_id = add_node("fork", 1, "Fork：啟動虛擬執行緒池", "Java 21 Loom 併發分流", ln)
            fork_id = f_id
            connect(prev_id, f_id, "[開啟資源]")
            prev_id = f_id
            continue

        if cat == "loop":
            cond = re.search(r"\((.+)\)", c_txt)
            gtxt = cond.group(1).strip()[:28] if cond else "迴圈條件"
            lane = 1 if has_vt else 0
            nid = add_node("decision", lane, "迴圈檢查", gtxt, ln, f"[{gtxt}]")
            connect(prev_id, nid)
            connect(nid, nid, "[條件成立：重複下一輪]", kind="loop")
            prev_id = nid
            continue

        if cat == "decision":
            if RE_IF.match(c_txt):
                mi = RE_IF.match(c_txt)
                assert mi is not None
                gtxt = mi.group(2).strip()[:28]
                nid = add_node("decision", 1, "條件決策", gtxt, ln, f"[{gtxt}]")
                connect(prev_id, nid)
                prev_id = nid
            elif RE_ELSE.match(c_txt):
                nid = add_node("action", 1, "執行 else 備案分支", "前條件為 false 時執行", ln)
                connect(prev_id, nid, "[else / false]")
                prev_id = nid
            elif RE_SWITCH.match(c_txt):
                ms = RE_SWITCH.match(c_txt)
                assert ms is not None
                nid = add_node("decision", 1, "模式比對 switch", ms.group(1).strip()[:28], ln)
                connect(prev_id, nid)
                prev_id = nid
            elif RE_CASE.match(c_txt):
                mc = RE_CASE.match(c_txt)
                assert mc is not None
                nid = add_node("action", 1, "處理分支", mc.group(1).strip()[:34], ln)
                connect(prev_id, nid, f"[{mc.group(1).strip()[:18]}]")
                prev_id = nid
            continue

        if cat == "exception":
            if "catch" in c_txt:
                nid = add_node("action", 1, "例外攔截處理 (catch)", c_txt[:36], ln)
                connect(prev_id, nid, "[發生異常]", kind="exception")
                prev_id = nid
            continue

        if cat == "io":
            nid = add_node("action", 2, "輸出結果 / 主控台印出", c_txt[:36], ln)
            connect(prev_id, nid)
            prev_id = nid
            continue

        if cat == "return":
            nid = add_node("action", 1, "回傳結果 return", c_txt[:36], ln)
            connect(prev_id, nid)
            prev_id = nid
            continue

        if cat in ("ui_config", "method_call", "variable", "collection", "stream", "thread"):
            if is_swing:
                lane = 2 if in_ctor else (1 if in_edt else 0)
            elif has_vt:
                lane = 1 if ("submit" in c_txt or "task" in c_txt) else 0
            else:
                lane = 1 if ("new " in c_txt or "." in c_txt) else 0
            short_lbl = c_txt.rstrip(";").strip()[:30]
            nid = add_node("action", lane, short_lbl, item["beginner_explain"][:40], ln)
            connect(prev_id, nid)
            prev_id = nid

    if fork_id:
        j_id = add_node("join", 1, "Join：等待所有虛擬執行緒完成", "try-with-resources 自動同步匯合", len(lines))
        connect(prev_id, j_id, "[全部任務結束]")
        prev_id = j_id

    end_id = add_node("final", 0, "活動終止", "釋放堆疊並結束流程", len(lines))
    connect(prev_id, end_id)

    insights = [
        {
            "title": "泳道（Swimlanes）職責切分",
            "detail": f"本活動圖依執行責任劃分為 **{len(swimlanes)} 條泳道**（{' ｜ '.join(s['title'] for s in swimlanes)}），讓你一眼看出哪一個步驟由哪一條執行緒或元件負責。",
        },
        {
            "title": "UML 2.5 標準節點語意（決策菱形 / 同步分岔匯合）",
            "detail": "實心圓 `●` 代表活動起點、雙環圓 `◉` 代表終止；菱形 `◇` 代表條件決策或迴圈守衛 `[guard]`；粗橫條則代表非同步／併發分岔（Fork）與同步匯合（Join）。",
        },
    ]

    return {
        "swimlanes": swimlanes,
        "nodes": nodes,
        "edges": edges,
        "insights": insights,
    }


# ---------------------------------------------------------------------------
# Public Unified Entry Point
# ---------------------------------------------------------------------------

def build_full_uml_suite(
    lines: list[str],
    code: str,
    line_explanations: list[dict[str, Any]],
) -> dict[str, Any]:
    """Generate all 4 deeply parsed UML 2.5 diagrams in a single structured payload."""
    cls_uml = build_uml_class_diagram(lines, code)
    uc_uml = build_uml_use_case_diagram(lines, code, cls_uml, line_explanations)
    seq_uml = build_uml_sequence_diagram(lines, code, cls_uml, line_explanations)
    act_uml = build_uml_activity_diagram(lines, code, cls_uml, line_explanations)

    return {
        "class_diagram": cls_uml,
        "use_case_diagram": uc_uml,
        "sequence_diagram": seq_uml,
        "activity_diagram": act_uml,
    }
