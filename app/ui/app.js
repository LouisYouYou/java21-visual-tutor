/* Java21 Visual Tutor — Offline Interactive Visual Learning Frontend */
(() => {
  const $ = (id) => document.getElementById(id);

  const state = {
    samples: [],
    currentAnalysis: null,
    currentSnippetId: null,
    currentFavorite: false,
    dashboard: null,
    conceptFilter: "all",
    memStepIndex: 0,
    memTimer: null,
    activeLineNo: null,
    jdkAvailable: false,
    activeUmlMode: "class",
    umlZoom: 1.0,
    focusConceptId: null,
  };

  function escHtml(str) {
    return String(str ?? "")
      .replace(/&/g, "&amp;")
      .replace(/</g, "&lt;")
      .replace(/>/g, "&gt;")
      .replace(/"/g, "&quot;");
  }

  function renderRichText(str) {
    // Safely render inline `code` and **bold** inside escaped explanations
    return escHtml(str)
      .replace(/\*\*([^*]+)\*\*/g, "<strong>$1</strong>")
      .replace(/`([^`]+)`/g, '<code class="inline-code">$1</code>');
  }

  const CATEGORY_LABELS = {
    package: "套件宣告",
    import: "匯入函式庫",
    annotation: "編譯標註",
    record: "Java 21 Record",
    class: "類別藍圖",
    field: "成員欄位",
    constructor: "建構子",
    method: "方法宣告",
    method_call: "方法呼叫",
    ui_config: "視窗 / UI 設定",
    variable: "變數操作",
    collection: "集合操作",
    loop: "迴圈控制",
    decision: "條件／模式分流",
    exception: "例外保護",
    io: "輸出入 I/O",
    return: "方法回傳",
    stream: "Stream 管線",
    thread: "虛擬執行緒",
    statement: "程式敘述",
  };

  let toastTimer = null;
  function showToast(msg) {
    const box = $("toast-box");
    box.textContent = msg;
    box.classList.remove("hidden");
    clearTimeout(toastTimer);
    toastTimer = setTimeout(() => box.classList.add("hidden"), 3000);
  }

  async function apiJson(url, opts = {}) {
    const res = await fetch(url, {
      headers: { "Content-Type": "application/json" },
      ...opts,
    });
    const data = await res.json();
    if (!res.ok && data && data.error) {
      throw new Error(data.error);
    }
    return data;
  }

  /* ---------------- View & Tab Switching ---------------- */
  function switchView(viewName) {
    const isStudio = viewName === "studio";
    $("view-studio").classList.toggle("active", isStudio);
    $("view-dashboard").classList.toggle("active", !isStudio);
    $("nav-studio").classList.toggle("active", isStudio);
    $("nav-dashboard").classList.toggle("active", !isStudio);
    if (!isStudio) {
      refreshDashboardAndSnippets();
    }
  }

  function switchVisualTab(tabName) {
    document.querySelectorAll(".vtab").forEach((b) => {
      b.classList.toggle("active", b.dataset.tab === tabName);
    });
    document.querySelectorAll(".vtab-pane").forEach((p) => {
      p.classList.toggle("active", p.id === `tab-${tabName}`);
    });
    if (tabName !== "memory") {
      stopMemoryAutoPlay();
    }
  }

  /* ---------------- Code Editor Line Numbers & Highlighting ---------------- */
  function renderGutter() {
    const code = $("code-input").value || "";
    const count = Math.max(1, code.split("\n").length);
    let html = "";
    for (let i = 1; i <= count; i++) {
      const cls = state.activeLineNo === i ? "gutter-line active-ln" : "gutter-line";
      html += `<div class="${cls}">${i}</div>`;
    }
    $("code-gutter").innerHTML = html;
    $("code-gutter").scrollTop = $("code-input").scrollTop;
  }

  function highlightSourceLine(lineNo) {
    if (!lineNo || lineNo < 1) return;
    state.activeLineNo = lineNo;
    renderGutter();
    const lines = ($("code-input").value || "").split("\n");
    const targetText = (lines[lineNo - 1] || "").trim();
    $("active-line-num").textContent = `第 ${lineNo} 行`;
    $("active-line-code").textContent = targetText || "(空行)";
    $("active-line-banner").classList.remove("hidden");

    // Scroll textarea roughly to target line
    const lineHeight = 20.8;
    const targetTop = Math.max(0, (lineNo - 4) * lineHeight);
    $("code-input").scrollTop = targetTop;
    $("code-gutter").scrollTop = targetTop;

    document.querySelectorAll(".line-card").forEach((c) => {
      c.classList.toggle("selected", Number(c.dataset.line) === lineNo);
    });
  }

  /* ---------------- Header & Dashboard Rendering ---------------- */
  function updateHeaderFromDashboard(dash) {
    if (!dash || !dash.summary) return;
    state.dashboard = dash;
    const s = dash.summary;
    $("hdr-level").textContent = `Lv.${s.level}`;
    $("hdr-title").textContent = s.level_title;
    $("hdr-streak").textContent = `🔥 ${s.streak_days}天`;
    $("hdr-xp-bar").style.width = `${s.level_progress_pct}%`;
    $("hdr-xp-text").textContent = `${s.total_xp} XP・總熟練度 ${s.overall_mastery_pct}%`;

    const dueBadge = $("nav-due-badge");
    if (s.due_review_count > 0) {
      dueBadge.textContent = String(s.due_review_count);
      dueBadge.classList.remove("hidden");
    } else {
      dueBadge.classList.add("hidden");
    }
  }

  async function refreshDashboardAndSnippets() {
    try {
      const [dRes, sRes] = await Promise.all([
        apiJson("/api/dashboard"),
        fetchSnippets(),
      ]);
      if (dRes.dashboard) {
        updateHeaderFromDashboard(dRes.dashboard);
        renderDashboard(dRes.dashboard);
      }
      renderSnippetsList(sRes);
    } catch (err) {
      showToast(`讀取儀表板失敗：${err.message}`);
    }
  }

  function renderDashboard(dash) {
    const s = dash.summary;
    $("kpi-level").textContent = `Lv.${s.level}`;
    $("kpi-level-sub").textContent = `${s.level_title}・累計 ${s.total_xp} XP`;
    $("kpi-overall-mastery").textContent = `${s.overall_mastery_pct}%`;
    $("kpi-java21-mastery").textContent = `Java 21 新特性熟練度：${s.java21_mastery_pct}%`;
    $("kpi-accuracy").textContent = `${s.quiz_accuracy_pct}%`;
    $("kpi-quizzes-sub").textContent = `累積作答 ${s.total_quizzes} 題・解析 ${s.total_analyses} 次`;
    $("kpi-due-count").textContent = `${s.due_review_count} 項待複習`;
    $("kpi-streak-sub").textContent = `連續學習 ${s.streak_days} 天・已精熟 ${s.mastered_count} / 18 觀念`;

    // Smart Recommendations — bound directly to dedicated 1-to-1 SQLite concept exercises & quizzes!
    const recHtml = (dash.recommendations || []).map((rec) => `
      <div class="rec-card ${escHtml(rec.tone || "primary")}">
        <div>
          <div class="rec-badge">${escHtml(rec.badge)}</div>
          <div class="rec-title">${escHtml(rec.title)}</div>
          <div class="rec-reason">${escHtml(rec.reason)}</div>
        </div>
        <div class="rec-actions">
          <button class="btn btn-primary btn-sm" type="button" data-concept-study="${escHtml(rec.concept_id)}">
            📖 專屬範例解析
          </button>
          <button class="btn btn-secondary btn-sm" type="button" data-concept-quiz="${escHtml(rec.concept_id)}">
            🎯 進入專題測驗
          </button>
        </div>
      </div>
    `).join("");
    $("dash-recommendations").innerHTML = recHtml || `<div class="empty-hint">開始解析程式後將自動產生專屬推薦！</div>`;

    $("dash-recommendations").querySelectorAll("[data-concept-study]").forEach((btn) => {
      btn.addEventListener("click", () => loadConceptPractice(btn.dataset.conceptStudy, false));
    });
    $("dash-recommendations").querySelectorAll("[data-concept-quiz]").forEach((btn) => {
      btn.addEventListener("click", () => loadConceptPractice(btn.dataset.conceptQuiz, true));
    });

    renderConceptMatrix(dash.concepts || []);
  }

  function renderConceptMatrix(concepts) {
    const f = state.conceptFilter;
    const filtered = concepts.filter((c) => {
      if (f === "java21") return c.is_java21;
      if (f === "weak") return c.status === "review_due" || (c.exposure_count > 0 && c.mastery_score < 75);
      if (f === "mastered") return c.status === "mastered";
      return true;
    });

    if (!filtered.length) {
      $("dash-concepts-grid").innerHTML = `<div class="empty-hint">此篩選條件目前沒有對應觀念。</div>`;
      return;
    }

    $("dash-concepts-grid").innerHTML = filtered.map((c) => {
      const nextRev = c.next_review_at ? c.next_review_at.slice(0, 10) : "尚未排程";
      const exTitle = String(c.practice_title || c.name).replace(/^【專題練習】/, "");
      return `
        <div class="concept-card">
          <div class="concept-card-top">
            <span class="concept-cat">${escHtml(c.category)}・Lv.${c.level}</span>
            <span class="concept-status st-${escHtml(c.status)}">${escHtml(c.status_label)}</span>
          </div>
          <div class="concept-name">${escHtml(c.name)}</div>
          <div class="concept-practice-sub">📌 專屬範例：${escHtml(exTitle)}</div>
          <div class="mastery-track">
            <div class="mastery-fill" style="width:${Math.min(100, c.mastery_score)}%"></div>
          </div>
          <div class="concept-foot">
            <span>熟練度 <strong>${c.mastery_score}%</strong>・答對 ${c.quiz_correct}/${c.quiz_total}</span>
            <span>題庫 ${c.question_count || 3} 題</span>
          </div>
          <div class="concept-foot">
            <span>接觸 ${c.exposure_count} 次</span>
            <span>SM-2 複習：${escHtml(nextRev)}</span>
          </div>
          <div class="concept-actions">
            <button class="btn btn-secondary btn-sm" type="button" data-practice-study="${escHtml(c.id)}">📖 範例解析</button>
            <button class="btn btn-primary btn-sm" type="button" data-practice-quiz="${escHtml(c.id)}">🎯 專題測驗</button>
          </div>
        </div>
      `;
    }).join("");

    $("dash-concepts-grid").querySelectorAll("[data-practice-study]").forEach((btn) => {
      btn.addEventListener("click", () => loadConceptPractice(btn.dataset.practiceStudy, false));
    });
    $("dash-concepts-grid").querySelectorAll("[data-practice-quiz]").forEach((btn) => {
      btn.addEventListener("click", () => loadConceptPractice(btn.dataset.practiceQuiz, true));
    });
  }

  async function fetchSnippets() {
    const q = encodeURIComponent($("snippet-search").value.trim());
    const fav = $("snippet-fav-only").checked ? "1" : "0";
    const data = await apiJson(`/api/snippets?q=${q}&fav=${fav}`);
    return data.snippets || [];
  }

  function renderSnippetsList(snippets) {
    $("snippets-count-chip").textContent = `${snippets.length} 筆紀錄`;
    if (!snippets.length) {
      $("dash-snippets-list").innerHTML = `<div class="empty-hint">尚未儲存符合條件的程式碼紀錄，回到解析室貼上 Java 21 程式碼即可自動收錄！</div>`;
      return;
    }
    $("dash-snippets-list").innerHTML = snippets.map((sn) => {
      const tags = (sn.concept_names || []).slice(0, 4).join(" · ") || "Java SE 21";
      return `
        <div class="snippet-row">
          <div class="snippet-row-main">
            <div class="snippet-row-title">
              <span>${sn.is_favorite ? "★" : "☆"}</span>
              <span>${escHtml(sn.title)}</span>
              <span class="diff-pill">${escHtml(sn.difficulty_label)}</span>
            </div>
            <div class="snippet-row-meta">觀念：${escHtml(tags)}｜查看 ${sn.view_count} 次｜更新 ${(sn.updated_at || "").slice(0, 10)}</div>
            ${sn.personal_note ? `<div class="snippet-row-note">📝 筆記：${escHtml(sn.personal_note)}</div>` : ""}
          </div>
          <div class="snippet-row-actions">
            <button class="btn btn-primary btn-sm" type="button" data-open-snippet="${sn.id}">開啟解析</button>
            <button class="btn btn-ghost btn-sm" type="button" data-fav-snippet="${sn.id}">${sn.is_favorite ? "取消收藏" : "收藏"}</button>
            <button class="btn btn-ghost btn-sm" type="button" data-del-snippet="${sn.id}">刪除</button>
          </div>
        </div>
      `;
    }).join("");

    $("dash-snippets-list").querySelectorAll("[data-open-snippet]").forEach((btn) => {
      btn.addEventListener("click", async () => {
        const res = await apiJson(`/api/snippets/${btn.dataset.openSnippet}`);
        if (res.snippet) {
          $("code-input").value = res.snippet.code;
          $("snippet-title").value = res.snippet.title;
          $("current-note-input").value = res.snippet.personal_note || "";
          state.currentFavorite = !!res.snippet.is_favorite;
          state.focusConceptId = null;
          renderGutter();
          switchView("studio");
          await runAnalysis(null);
        }
      });
    });

    $("dash-snippets-list").querySelectorAll("[data-fav-snippet]").forEach((btn) => {
      btn.addEventListener("click", async () => {
        await apiJson(`/api/snippets/${btn.dataset.favSnippet}/favorite`, { method: "POST" });
        refreshDashboardAndSnippets();
      });
    });

    $("dash-snippets-list").querySelectorAll("[data-del-snippet]").forEach((btn) => {
      btn.addEventListener("click", async () => {
        await apiJson(`/api/snippets/${btn.dataset.delSnippet}`, { method: "DELETE" });
        showToast("已刪除程式碼紀錄");
        refreshDashboardAndSnippets();
      });
    });
  }

  /* ---------------- Core Analysis Pipeline ---------------- */
  async function runAnalysis(focusConceptId = null) {
    const code = $("code-input").value;
    if (!code.trim()) {
      showToast("請先在左側貼上 Java SE 21 程式碼！");
      return;
    }
    const title = $("snippet-title").value.trim();
    const effectiveFocus = typeof focusConceptId === "string" ? focusConceptId : state.focusConceptId;
    $("btn-analyze").disabled = true;
    $("btn-analyze").textContent = "解析中...";

    try {
      const data = await apiJson("/api/analyze", {
        method: "POST",
        body: JSON.stringify({ code, title, save: true, focus_concept_id: effectiveFocus || "" }),
      });
      state.currentAnalysis = data.analysis;
      if (data.record) {
        state.currentSnippetId = data.record.snippet_id;
        enableSnippetControls(true);
        // Fetch current favorite & note state for this snippet
        const snRes = await apiJson(`/api/snippets/${state.currentSnippetId}`);
        if (snRes.snippet) {
          state.currentFavorite = !!snRes.snippet.is_favorite;
          $("current-note-input").value = snRes.snippet.personal_note || "";
          updateFavButtonUi();
        }
        showToast(`✅ 解析完成！獲得 +${data.record.xp_gained} XP 並同步至智慧學習資料庫`);
      }
      if (data.dashboard) {
        updateHeaderFromDashboard(data.dashboard);
      }
      renderAllVisualizations(data.analysis);
    } catch (err) {
      showToast(`解析失敗：${err.message}`);
    } finally {
      $("btn-analyze").disabled = false;
      $("btn-analyze").textContent = "⚡ 即時圖視化解析";
    }
  }

  function enableSnippetControls(enabled) {
    $("btn-fav-current").disabled = !enabled;
    $("current-note-input").disabled = !enabled;
    $("btn-save-note").disabled = !enabled;
  }

  function updateFavButtonUi() {
    $("btn-fav-current").textContent = state.currentFavorite ? "★ 已收藏" : "☆ 收藏此程式";
  }

  function renderAllVisualizations(analysis) {
    // Banner
    $("banner-diff").textContent = analysis.difficulty_label || "基礎";
    $("banner-lines").textContent = `${analysis.line_count} 行程式碼`;
    $("banner-overview").textContent = analysis.plain_overview || "";
    $("banner-concepts").innerHTML = (analysis.concepts || []).map((c) =>
      `<span class="c-chip ${c.is_java21 ? "j21" : ""}">${c.is_java21 ? "★ " : ""}${escHtml(c.name)}</span>`
    ).join("");

    renderExplanationsTab(analysis);
    renderFlowchartSvg(analysis.flowchart, analysis.line_explanations);
    initMemoryAnimator(analysis.execution_trace || []);
    renderUmlSuite(analysis.uml);
    renderQuizTab(analysis.quiz || [], analysis.focus_concept || null);
  }

  /* ---------------- TAB 1: Deep Segment + Line-by-Line Explanations ---------------- */
  function renderExplanationsTab(analysis) {
    const hiHtml = (analysis.java21_highlights || []).map((h) => `
      <div class="callout-card highlight">
        <div class="callout-title">✨ Java 21 現代語法亮點：${escHtml(h.title)}</div>
        <div class="callout-body">${renderRichText(h.detail)}</div>
      </div>
    `).join("");
    $("highlights-container").innerHTML = hiHtml;

    const pitHtml = (analysis.pitfalls || []).map((p) => `
      <div class="callout-card pitfall">
        <div class="callout-title">⚠️ 新手常見地雷偵測：${escHtml(p.title)}</div>
        <div class="callout-body">${renderRichText(p.detail)}</div>
      </div>
    `).join("");
    $("pitfalls-container").innerHTML = pitHtml;

    // Logical Code Sections Deep Narrative
    const sections = analysis.code_sections || [];
    const secHtml = sections.map((sec) => `
      <div class="section-card" data-sec-start="${sec.start_line}">
        <div class="section-card-head">
          <span class="section-badge">${escHtml(sec.badge)}</span>
          <span class="section-range">第 ${sec.start_line} ~ ${sec.end_line} 行（共 ${(sec.line_nos || []).length} 條核心敘述）</span>
        </div>
        <div class="section-title">${escHtml(sec.title)}</div>
        <div class="section-row"><strong>🎯 本段目的：</strong>${renderRichText(sec.purpose)}</div>
        <div class="section-row"><strong>🔬 深入運作分析：</strong>${renderRichText(sec.deep_analysis)}</div>
        <div class="section-why">💎 <strong>設計思維與重點 (Why)：</strong>${renderRichText(sec.design_why)}</div>
      </div>
    `).join("");
    $("sections-container").innerHTML = secHtml || `<div class="empty-hint">尚未產生段落解析。</div>`;

    $("sections-container").querySelectorAll(".section-card").forEach((card) => {
      card.addEventListener("click", () => {
        const startLn = Number(card.dataset.secStart);
        highlightSourceLine(startLn);
        const lineCard = $("lines-container").querySelector(`.line-card[data-line="${startLn}"]`);
        if (lineCard) lineCard.scrollIntoView({ behavior: "smooth", block: "center" });
      });
    });

    // Deep Line-by-Line Breakdown (with syntax_breakdown + under_the_hood + analogy)
    const linesHtml = (analysis.line_explanations || []).map((item) => {
      const catLabel = CATEGORY_LABELS[item.category] || "程式敘述";
      const synItems = item.syntax_breakdown || [];
      const synHtml = synItems.length ? `
        <div class="syntax-box">
          <div class="syntax-box-title">🧱 語法積木逐一拆解</div>
          ${synItems.map((s) => `
            <div class="syntax-item">
              <span class="syn-tok">${escHtml(s.token)}</span>
              <span class="syn-role">${escHtml(s.role)}</span>
              <span class="syn-detail">${renderRichText(s.detail)}</span>
            </div>
          `).join("")}
        </div>
      ` : "";

      const hoodHtml = item.under_the_hood
        ? `<div class="ln-hood">⚙️ <strong>JVM / 記憶體底層觀點：</strong>${renderRichText(item.under_the_hood)}</div>`
        : "";

      const analogyHtml = item.analogy
        ? `<div class="ln-analogy">💡 <strong>生活比喻：</strong>${renderRichText(item.analogy)}</div>`
        : "";

      return `
        <div class="line-card" data-line="${item.line_no}">
          <div class="line-card-head">
            <span class="ln-badge">Line ${item.line_no}</span>
            <code class="ln-code">${escHtml(item.code)}</code>
            <span class="ln-cat-pill">${escHtml(catLabel)}</span>
          </div>
          <div class="ln-explain">${renderRichText(item.beginner_explain)}</div>
          ${synHtml}
          ${hoodHtml}
          ${analogyHtml}
        </div>
      `;
    }).join("");
    $("lines-container").innerHTML = linesHtml || `<div class="empty-hint">沒有可拆解的程式碼行。</div>`;

    $("lines-container").querySelectorAll(".line-card").forEach((card) => {
      card.addEventListener("click", () => highlightSourceLine(Number(card.dataset.line)));
    });
  }

  /* ---------------- TAB 2: Pure-SVG Interactive Flowchart ---------------- */
  function renderFlowchartSvg(fc, lineExplanations) {
    const wrap = $("flowchart-svg-wrap");
    $("flowchart-node-detail").classList.add("hidden");
    if (!fc || !fc.nodes || !fc.nodes.length) {
      wrap.innerHTML = `<div class="empty-hint">無法產生流程圖</div>`;
      return;
    }

    const expByLine = new Map((lineExplanations || []).map((e) => [e.line_no, e]));
    const width = 490;
    const height = fc.height || 360;
    const nodeById = new Map(fc.nodes.map((n) => [n.id, n]));

    const palette = {
      start: { fill: "#065f46", stroke: "#34d399" },
      end: { fill: "#312e81", stroke: "#818cf8" },
      decision: { fill: "#78350f", stroke: "#fbbf24" },
      io: { fill: "#164e63", stroke: "#38bdf8" },
      method: { fill: "#4c1d95", stroke: "#a78bfa" },
      type: { fill: "#1e3a8a", stroke: "#60a5fa" },
      process: { fill: "#1e293b", stroke: "#64748b" },
    };

    let edgesSvg = "";
    for (const e of fc.edges || []) {
      const a = nodeById.get(e.from);
      const b = nodeById.get(e.to);
      if (!a || !b) continue;
      if (e.kind === "loop" && a.id === b.id) {
        const rx = a.x + 145;
        edgesSvg += `
          <path d="M ${rx} ${a.y - 12} C ${rx + 58} ${a.y - 26}, ${rx + 58} ${a.y + 26}, ${rx} ${a.y + 12}"
                fill="none" stroke="#fbbf24" stroke-width="2" stroke-dasharray="5,4" marker-end="url(#fcArrowWarn)" />
          <text x="${rx + 48}" y="${a.y + 4}" fill="#fde68a" font-size="11" font-weight="700">${escHtml(e.label || "重複")}</text>
        `;
      } else {
        const y1 = a.y + 27;
        const y2 = b.y - 27;
        edgesSvg += `
          <line x1="${a.x}" y1="${y1}" x2="${b.x}" y2="${y2}" stroke="#64748b" stroke-width="2" marker-end="url(#fcArrow)" />
          ${e.label ? `<text x="${a.x + 10}" y="${(y1 + y2) / 2 + 4}" fill="#94a3b8" font-size="11">${escHtml(e.label)}</text>` : ""}
        `;
      }
    }

    let nodesSvg = "";
    for (const nd of fc.nodes) {
      const st = palette[nd.kind] || palette.process;
      const w = 290;
      const h = 52;
      const x = nd.x - w / 2;
      const y = nd.y - h / 2;
      const rx = nd.kind === "start" || nd.kind === "end" ? 26 : 10;
      const icon = nd.kind === "decision" ? "◆ " : nd.kind === "io" ? "▸ " : nd.kind === "start" ? "● " : nd.kind === "end" ? "■ " : "";

      nodesSvg += `
        <g class="fc-node" data-nid="${escHtml(nd.id)}" data-line="${nd.line_no}">
          <rect x="${x}" y="${y}" width="${w}" height="${h}" rx="${rx}"
                fill="${st.fill}" stroke="${st.stroke}" stroke-width="2" />
          <text x="${nd.x}" y="${nd.y - 4}" text-anchor="middle" fill="#f8fafc" font-size="13" font-weight="700">
            ${escHtml(icon + nd.label)}
          </text>
          <text x="${nd.x}" y="${nd.y + 14}" text-anchor="middle" fill="#cbd5e1" font-size="11">
            ${escHtml(nd.sublabel || `Line ${nd.line_no}`)}
          </text>
        </g>
      `;
    }

    wrap.innerHTML = `
      <svg viewBox="0 0 ${width} ${height}" width="${width}" height="${height}" role="img" aria-label="Java SE 21 執行流程圖">
        <defs>
          <marker id="fcArrow" markerWidth="10" markerHeight="10" refX="8" refY="3" orient="auto">
            <path d="M0,0 L0,6 L9,3 z" fill="#64748b" />
          </marker>
          <marker id="fcArrowWarn" markerWidth="10" markerHeight="10" refX="8" refY="3" orient="auto">
            <path d="M0,0 L0,6 L9,3 z" fill="#fbbf24" />
          </marker>
        </defs>
        ${edgesSvg}
        ${nodesSvg}
      </svg>
    `;

    wrap.querySelectorAll(".fc-node").forEach((g) => {
      g.addEventListener("click", () => {
        const ln = Number(g.dataset.line);
        highlightSourceLine(ln);
        const exp = expByLine.get(ln);
        const det = $("flowchart-node-detail");
        if (exp) {
          det.innerHTML = `<strong>第 ${ln} 行深度說明：</strong>${renderRichText(exp.beginner_explain)}` +
            (exp.under_the_hood ? `<br><span style="color:#bae6fd">⚙️ ${renderRichText(exp.under_the_hood)}</span>` : "") +
            (exp.analogy ? `<br><span style="color:#fde68a">💡 ${renderRichText(exp.analogy)}</span>` : "");
        } else {
          det.innerHTML = `<strong>對應程式碼第 ${ln} 行</strong>`;
        }
        det.classList.remove("hidden");
      });
    });
  }

  /* ---------------- TAB 3: Stack / Heap Memory Step Animator ---------------- */
  function stopMemoryAutoPlay() {
    if (state.memTimer) {
      clearInterval(state.memTimer);
      state.memTimer = null;
      $("btn-mem-play").textContent = "▶ 自動播放";
    }
  }

  function initMemoryAnimator(trace) {
    stopMemoryAutoPlay();
    state.memStepIndex = 0;
    const slider = $("mem-slider");
    slider.min = "0";
    slider.max = String(Math.max(0, trace.length - 1));
    slider.value = "0";
    renderMemoryStep(0);
  }

  function renderMemoryStep(idx) {
    const trace = (state.currentAnalysis && state.currentAnalysis.execution_trace) || [];
    if (!trace.length) {
      $("mem-step-label").textContent = "第 0 / 0 步";
      $("mem-action-banner").textContent = "無可模擬的執行步驟。";
      $("mem-stack-body").innerHTML = `<div class="empty-hint">空</div>`;
      $("mem-heap-body").innerHTML = `<div class="empty-hint">空</div>`;
      $("mem-console-body").textContent = "（尚無輸出）";
      return;
    }

    const clamped = Math.max(0, Math.min(trace.length - 1, idx));
    state.memStepIndex = clamped;
    $("mem-slider").value = String(clamped);
    const st = trace[clamped];

    $("mem-step-label").textContent = `第 ${clamped + 1} / ${trace.length} 步`;
    $("mem-action-banner").innerHTML =
      `<strong>Step ${st.step}（第 ${st.line_no} 行）：</strong>${escHtml(st.action)}` +
      `<div style="margin-top:4px;font-family:var(--mono);font-size:12px;color:#bae6fd">${escHtml(st.code)}</div>`;

    highlightSourceLine(st.line_no);

    // Stack Frames
    const frames = st.stack_frames || [];
    let stackHtml = "";
    for (const fr of frames) {
      stackHtml += `<div class="stack-frame-title">Frame: ${escHtml(fr.name)}</div>`;
      if (!fr.vars || !fr.vars.length) {
        stackHtml += `<div class="empty-hint">此步驟尚未建立區域變數</div>`;
      } else {
        stackHtml += fr.vars.map((v) => `
          <div class="stack-var-row">
            <div><span class="var-type-pill">${escHtml(v.type)}</span><strong>${escHtml(v.name)}</strong></div>
            <span class="var-val-pill ${v.is_ref ? "is-ref" : ""}">${escHtml(v.value)}</span>
          </div>
        `).join("");
      }
    }
    $("mem-stack-body").innerHTML = stackHtml || `<div class="empty-hint">空</div>`;

    // Heap Objects
    const heaps = st.heap_objects || [];
    if (!heaps.length) {
      $("mem-heap-body").innerHTML = `<div class="empty-hint">尚未透過 new / List.of 配置 Heap 物件</div>`;
    } else {
      $("mem-heap-body").innerHTML = heaps.map((h) => {
        const fieldsHtml = Object.entries(h.fields || {}).map(
          ([k, val]) => `<div class="heap-kv">${escHtml(k)} = <strong>${escHtml(String(val))}</strong></div>`
        ).join("");
        const itemsHtml = Array.isArray(h.items)
          ? `<div class="heap-items">${h.items.map((it, i) => `<span class="heap-item-chip">[${i}] ${escHtml(String(it))}</span>`).join("") || `<span class="heap-item-chip">(空集合)</span>`}</div>`
          : "";
        return `
          <div class="heap-card ${h.highlight ? "highlight" : ""}">
            <div class="heap-card-head">
              <span class="heap-addr">${escHtml(h.id)}</span>
              <span class="heap-type">${escHtml(h.type_name)}</span>
            </div>
            <div style="font-size:11.5px;color:#94a3b8;margin-bottom:4px">${escHtml(h.summary)}</div>
            ${fieldsHtml}
            ${itemsHtml}
          </div>
        `;
      }).join("");
    }

    // Simulated Console
    const linesOut = st.console_output || [];
    $("mem-console-body").textContent = linesOut.length ? linesOut.join("\n") : "（此步驟尚未印出內容）";
  }

  /* ---------------- TAB 4: Full UML 2.5 Modeling Suite (4 Diagrams) ---------------- */
  function applyUmlZoom() {
    const svg = $("uml-svg-wrap").querySelector("svg");
    $("uml-zoom-label").textContent = `${Math.round(state.umlZoom * 100)}%`;
    if (svg) {
      if (!svg.dataset.baseW) {
        svg.dataset.baseW = svg.getAttribute("width") || "700";
        svg.dataset.baseH = svg.getAttribute("height") || "400";
      }
      const bw = Number(svg.dataset.baseW) || 700;
      const bh = Number(svg.dataset.baseH) || 400;
      svg.style.width = `${Math.round(bw * state.umlZoom)}px`;
      svg.style.height = `${Math.round(bh * state.umlZoom)}px`;
    }
  }

  function showUmlDetail(lineNo, title, bodyHtml) {
    if (lineNo) highlightSourceLine(lineNo);
    const bar = $("uml-detail-bar");
    bar.innerHTML = `<strong>${escHtml(title)}</strong>${lineNo ? `（對應第 ${lineNo} 行）` : ""}：${bodyHtml}`;
    bar.classList.remove("hidden");
  }

  function renderUmlInsightsBlock(insights) {
    if (!insights || !insights.length) return "";
    return `
      <div class="uml-insight-grid">
        ${insights.map((ins) => `
          <div class="uml-insight-card">
            <div class="uml-insight-title">📘 ${escHtml(ins.title)}</div>
            <div class="uml-insight-body">${renderRichText(ins.detail)}</div>
          </div>
        `).join("")}
      </div>
    `;
  }

  function renderUmlSuite(uml) {
    $("uml-detail-bar").classList.add("hidden");
    const mode = state.activeUmlMode || "class";
    document.querySelectorAll(".uml-subtab").forEach((btn) => {
      btn.classList.toggle("active", btn.dataset.uml === mode);
    });

    if (!uml) {
      $("uml-legend-bar").innerHTML = "";
      $("uml-svg-wrap").innerHTML = `<div class="empty-hint">請先解析一段 Java 程式碼以產生 UML 2.5 四大建模圖表。</div>`;
      $("uml-analysis-report").innerHTML = "";
      return;
    }

    if (mode === "class") renderUmlClassSvg(uml.class_diagram);
    else if (mode === "usecase") renderUmlUseCaseSvg(uml.use_case_diagram);
    else if (mode === "sequence") renderUmlSequenceSvg(uml.sequence_diagram);
    else if (mode === "activity") renderUmlActivitySvg(uml.activity_diagram);

    applyUmlZoom();
  }

  function _boxAnchor(fromPos, toPos) {
    const cx1 = fromPos.x + fromPos.w / 2;
    const cy1 = fromPos.y + fromPos.h / 2;
    const cx2 = toPos.x + toPos.w / 2;
    const cy2 = toPos.y + toPos.h / 2;
    const dx = cx2 - cx1;
    const dy = cy2 - cy1;

    function edgePoint(box, vx, vy) {
      const cx = box.x + box.w / 2;
      const cy = box.y + box.h / 2;
      if (Math.abs(vx) < 0.01 && Math.abs(vy) < 0.01) return { x: cx, y: cy };
      const sx = Math.abs(vx) > 0.01 ? (box.w / 2) / Math.abs(vx) : 1e9;
      const sy = Math.abs(vy) > 0.01 ? (box.h / 2) / Math.abs(vy) : 1e9;
      const t = Math.min(sx, sy);
      return { x: cx + vx * t, y: cy + vy * t };
    }
    const p1 = edgePoint(fromPos, dx, dy);
    const p2 = edgePoint(toPos, -dx, -dy);
    return { x1: p1.x, y1: p1.y, x2: p2.x, y2: p2.y };
  }

  /* 4A. UML 2.5 Class Diagram (Aligned with Standard 3-Compartment & 6-Relationship Knowledge Backbone) */
  function renderUmlClassSvg(data) {
    const wrap = $("uml-svg-wrap");
    const report = $("uml-analysis-report");
    $("uml-legend-bar").innerHTML = `
      <span class="uml-leg-chip"><strong>+</strong> Public</span>
      <span class="uml-leg-chip"><strong>-</strong> Private</span>
      <span class="uml-leg-chip"><strong>#</strong> Protected</span>
      <span class="uml-leg-chip"><strong>~</strong> Package</span>
      <span class="uml-leg-chip"><strong>/</strong> Derived 推導屬性</span>
      <span class="uml-leg-chip"><u style="text-underline-offset:2px">底線</u> Static 靜態</span>
      <span class="uml-leg-chip"><i>斜體</i> Abstract 抽象</span>
      <span class="uml-leg-chip">──▷ 繼承</span>
      <span class="uml-leg-chip">- -▷ 實作</span>
      <span class="uml-leg-chip">◆── 組合</span>
      <span class="uml-leg-chip">◇── 聚合</span>
      <span class="uml-leg-chip">──> 關聯</span>
      <span class="uml-leg-chip">- - -> 依賴</span>
    `;

    const classes = (data && data.classes) || [];
    const relations = (data && data.relations) || [];
    if (!classes.length) {
      wrap.innerHTML = `<div class="empty-hint">此程式碼片段未包含類別／介面／Record 宣告。</div>`;
      report.innerHTML = "";
      return;
    }

    const declared = classes.filter((c) => !c.is_external);
    const external = classes.filter((c) => c.is_external);
    const ordered = [...declared, ...external];

    const isSingleFocus = ordered.length === 1;
    const cols = isSingleFocus ? 1 : Math.min(3, Math.max(2, Math.ceil(Math.sqrt(ordered.length))));
    const gapX = 56;
    const positions = new Map();

    // Compute dynamic width per class so long constructor/method signatures never clip!
    function computeBoxWidth(cls) {
      if (cls.is_external) return 260;
      const linesTxt = [
        cls.name,
        ...(cls.attributes || []),
        ...(cls.operations || []),
      ];
      const maxLen = linesTxt.reduce((mx, s) => Math.max(mx, String(s).length), 24);
      const minW = isSingleFocus ? 520 : 290;
      const maxW = isSingleFocus ? 690 : 420;
      return Math.max(minW, Math.min(maxW, Math.round(maxLen * 6.9 + 36)));
    }

    const rows = [];
    for (let i = 0; i < ordered.length; i += cols) {
      rows.push(ordered.slice(i, i + cols));
    }

    let curY = 26;
    let maxTotalW = 660;
    rows.forEach((rowItems) => {
      let curX = isSingleFocus ? 44 : 30;
      let maxRowH = 120;
      rowItems.forEach((cls) => {
        const w = computeBoxWidth(cls);
        const attrList = cls.attribute_items && cls.attribute_items.length ? cls.attribute_items : (cls.attributes || []).map((d) => ({ display: d }));
        const opList = cls.operation_items && cls.operation_items.length ? cls.operation_items : (cls.operations || []).map((d) => ({ display: d }));
        const attrCnt = Math.max(1, attrList.length);
        const opCnt = Math.max(1, opList.length);
        const h = cls.is_external ? 88 : (62 + 16 + attrCnt * 19 + 22 + opCnt * 19 + 18);
        positions.set(cls.name, { x: curX, y: curY, w, h, cls, attrList, opList });
        curX += w + gapX;
        maxRowH = Math.max(maxRowH, h);
      });
      maxTotalW = Math.max(maxTotalW, curX - gapX + 44);
      curY += maxRowH + 64;
    });

    const totalW = maxTotalW;
    const totalH = Math.max(360, curY + 18);

    let relSvg = "";
    relations.forEach((r, idx) => {
      const a = positions.get(r.from);
      const b = positions.get(r.to);
      if (!a || !b) return;
      const pt = _boxAnchor(a, b);
      const mx = (pt.x1 + pt.x2) / 2;
      const my = (pt.y1 + pt.y2) / 2;
      const offset = ((idx % 3) - 1) * 18;
      const cx = mx + offset;
      const cy = my - 12 + offset * 0.4;

      let stroke = "#38bdf8";
      let dash = "";
      let mStart = "";
      let mEnd = "url(#umlOpenArrow)";
      if (r.kind === "generalization") {
        stroke = "#60a5fa";
        mEnd = "url(#umlTriHollow)";
      } else if (r.kind === "realization") {
        stroke = "#34d399";
        dash = 'stroke-dasharray="6,4"';
        mEnd = "url(#umlTriHollow)";
      } else if (r.kind === "permits") {
        stroke = "#fbbf24";
        dash = 'stroke-dasharray="6,4"';
        mEnd = "url(#umlOpenArrow)";
      } else if (r.kind === "composition") {
        stroke = "#22d3ee";
        mStart = "url(#umlDiamFilled)";
        mEnd = "url(#umlOpenArrow)";
      } else if (r.kind === "aggregation") {
        stroke = "#a78bfa";
        mStart = "url(#umlDiamHollow)";
        mEnd = "url(#umlOpenArrow)";
      } else if (r.kind === "association") {
        stroke = "#38bdf8";
        mEnd = "url(#umlOpenArrow)";
      } else if (r.kind === "dependency") {
        stroke = "#94a3b8";
        dash = 'stroke-dasharray="5,4"';
        mEnd = "url(#umlOpenArrow)";
      }

      const relLabel = r.label || r.kind;
      relSvg += `
        <path d="M ${pt.x1} ${pt.y1} Q ${cx} ${cy} ${pt.x2} ${pt.y2}"
              fill="none" stroke="${stroke}" stroke-width="2" ${dash}
              ${mStart ? `marker-start="${mStart}"` : ""} marker-end="${mEnd}" />
        <rect x="${cx - 48}" y="${cy - 11}" width="96" height="17" rx="4" fill="#0a1020" opacity="0.9" />
        <text x="${cx}" y="${cy + 1}" text-anchor="middle" fill="${stroke}" font-size="10.5" font-weight="700">${escHtml(relLabel)}</text>
        ${r.mult_to ? `<text x="${pt.x2 - 12}" y="${pt.y2 - 8}" fill="#fde68a" font-size="10" font-weight="700">${escHtml(r.mult_to)}</text>` : ""}
      `;
    });

    let boxSvg = "";
    for (const pos of positions.values()) {
      const { x, y, w, h, cls, attrList, opList } = pos;
      const isExt = !!cls.is_external;
      const isRec = cls.kind === "record";
      const isSealed = String(cls.kind).includes("sealed");
      const hdrFill = isExt ? "#1e293b" : (isRec ? "#0e7490" : (isSealed ? "#6d28d9" : "#1d4ed8"));
      const borderCol = isExt ? "#64748b" : (isRec ? "#22d3ee" : (isSealed ? "#c084fc" : "#60a5fa"));
      const dashAttr = isExt ? 'stroke-dasharray="5,4"' : "";
      const nameStyle = cls.is_abstract ? 'font-style="italic"' : "";
      const maxChars = Math.floor((w - 28) / 6.7);

      let innerSvg = "";
      if (isExt) {
        innerSvg = `<text x="${x + w / 2}" y="${y + 70}" text-anchor="middle" fill="#94a3b8" font-size="11">${escHtml((cls.summary || "外部關聯型別").slice(0, 34))}</text>`;
      } else {
        let cy = y + 64;
        innerSvg += `<text x="${x + w - 12}" y="${cy - 3}" text-anchor="end" fill="#64748b" font-size="9.5" font-weight="700">Attributes 屬性 (${attrList.length})</text>`;
        cy += 14;
        if (!attrList.length) {
          innerSvg += `<text x="${x + 14}" y="${cy}" fill="#64748b" font-family="Consolas,monospace" font-size="11">(無成員屬性)</text>`;
          cy += 19;
        } else {
          attrList.forEach((a) => {
            const txt = String(a.display || "").slice(0, maxChars);
            const deco = a.static ? 'text-decoration="underline"' : "";
            const col = a.derived ? "#38bdf8" : "#e2e8f0";
            innerSvg += `<text class="fc-node" data-uml-member-line="${a.line_no || cls.line_no}" x="${x + 14}" y="${cy}" fill="${col}" font-family="Consolas,monospace" font-size="11.5" ${deco}>${escHtml(txt)}</text>`;
            cy += 19;
          });
        }

        const sepY = cy - 6;
        innerSvg += `<line x1="${x + 6}" y1="${sepY}" x2="${x + w - 6}" y2="${sepY}" stroke="#3b5280" stroke-width="1.3" />`;
        cy += 12;
        innerSvg += `<text x="${x + w - 12}" y="${cy - 2}" text-anchor="end" fill="#64748b" font-size="9.5" font-weight="700">Methods 建構子與方法 (${opList.length})</text>`;
        cy += 14;

        if (!opList.length) {
          innerSvg += `<text x="${x + 14}" y="${cy}" fill="#64748b" font-family="Consolas,monospace" font-size="11">(無方法)</text>`;
        } else {
          opList.forEach((o) => {
            const txt = String(o.display || "").slice(0, maxChars);
            const deco = o.static ? 'text-decoration="underline"' : "";
            const fstyle = o.abstract ? 'font-style="italic"' : "";
            const col = o.kind === "constructor" ? "#fde68a" : (o.vis === "-" ? "#fda4af" : "#93c5fd");
            innerSvg += `<text class="fc-node" data-uml-member-line="${o.line_no || cls.line_no}" x="${x + 14}" y="${cy}" fill="${col}" font-family="Consolas,monospace" font-size="11.5" ${deco} ${fstyle}>${escHtml(txt)}</text>`;
            cy += 19;
          });
        }
      }

      const pkgLine = cls.package ? `package ${cls.package} · ` : "";
      boxSvg += `
        <g data-uml-cls="${escHtml(cls.name)}" data-uml-line="${cls.line_no}">
          <rect x="${x}" y="${y}" width="${w}" height="${h}" rx="9" fill="#131c31" stroke="${borderCol}" stroke-width="2" ${dashAttr} />
          <rect class="fc-node" data-uml-cls-hdr="${escHtml(cls.name)}" x="${x}" y="${y}" width="${w}" height="50" rx="9" fill="${hdrFill}" />
          <text x="${x + w / 2}" y="${y + 18}" text-anchor="middle" fill="#e0f2fe" font-size="10.5">${escHtml(pkgLine)}«${escHtml(cls.stereotype)}»</text>
          <text x="${x + w / 2}" y="${y + 39}" text-anchor="middle" fill="#ffffff" font-size="15" font-weight="800" ${nameStyle}>${escHtml(cls.name)}</text>
          ${innerSvg}
        </g>
      `;
    }

    wrap.innerHTML = `
      <svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 ${totalW} ${totalH}" width="${totalW}" height="${totalH}" role="img" aria-label="UML 2.5 類別圖">
        <defs>
          <marker id="umlTriHollow" markerWidth="14" markerHeight="14" refX="12" refY="7" orient="auto">
            <path d="M1,1 L12,7 L1,13 Z" fill="#0a1020" stroke="#60a5fa" stroke-width="1.8" />
          </marker>
          <marker id="umlDiamFilled" markerWidth="14" markerHeight="12" refX="1" refY="6" orient="auto">
            <path d="M1,6 L7,1 L13,6 L7,11 Z" fill="#22d3ee" stroke="#22d3ee" stroke-width="1.2" />
          </marker>
          <marker id="umlDiamHollow" markerWidth="14" markerHeight="12" refX="1" refY="6" orient="auto">
            <path d="M1,6 L7,1 L13,6 L7,11 Z" fill="#0a1020" stroke="#a78bfa" stroke-width="1.6" />
          </marker>
          <marker id="umlOpenArrow" markerWidth="11" markerHeight="11" refX="9" refY="5.5" orient="auto">
            <path d="M1,1 L9,5.5 L1,10" fill="none" stroke="#94a3b8" stroke-width="1.8" />
          </marker>
        </defs>
        <rect width="${totalW}" height="${totalH}" fill="#0a1020" />
        ${relSvg}
        ${boxSvg}
      </svg>
    `;

    wrap.querySelectorAll("[data-uml-cls-hdr]").forEach((hdr) => {
      hdr.addEventListener("click", () => {
        const cObj = classes.find((c) => c.name === hdr.dataset.umlClsHdr);
        if (cObj) {
          showUmlDetail(
            cObj.is_external ? null : cObj.line_no,
            `UML 類別 «${cObj.stereotype}» ${cObj.name}`,
            `${renderRichText(cObj.summary || "")}｜屬性 ${(cObj.attributes || []).length} 個、建構子與方法 ${(cObj.operations || []).length} 個`
          );
        }
      });
    });

    wrap.querySelectorAll("[data-uml-member-line]").forEach((el) => {
      el.addEventListener("click", (ev) => {
        ev.stopPropagation();
        const ln = Number(el.dataset.umlMemberLine);
        showUmlDetail(ln, `UML 成員宣告`, `<code class="inline-code">${escHtml(el.textContent)}</code>`);
      });
    });

    // Structured Member Summary Tables (Fields / Constructors / Methods) + Relations
    const memberTables = declared.map((c) => {
      const attrs = c.attribute_items || [];
      const ops = c.operation_items || [];
      const ctors = ops.filter((o) => o.kind === "constructor");
      const methods = ops.filter((o) => o.kind !== "constructor");
      return `
        <div class="uml-spec-table-wrap">
          <table class="uml-spec-table">
            <thead>
              <tr>
                <th colspan="4">📋 ${escHtml(c.package ? c.package + "." : "")}${escHtml(c.name)} — 欄位 (${attrs.length})・建構子 (${ctors.length})・方法 (${methods.length}) 完整清冊</th>
              </tr>
              <tr><th>分類</th><th>可見性 / 修飾</th><th>UML 標準簽章</th><th>設計角色說明</th></tr>
            </thead>
            <tbody>
              ${attrs.map((a) => `
                <tr data-jump-line="${a.line_no}">
                  <td><span class="ln-badge">欄位</span></td>
                  <td><code class="inline-code">${escHtml(a.vis)}${a.derived ? " / Derived" : ""}${a.static ? " static" : ""}</code></td>
                  <td><code class="inline-code">${escHtml(a.display)}</code></td>
                  <td>${a.derived ? "推導計算屬性（由類別內部運算方法自動計算產生，外部唯讀）" : "核心輸入狀態欄位（封裝於物件內部）"} · Line ${a.line_no}</td>
                </tr>
              `).join("")}
              ${ctors.map((o) => `
                <tr data-jump-line="${o.line_no}">
                  <td><span class="ln-badge" style="color:#fde68a">建構子</span></td>
                  <td><code class="inline-code">${escHtml(o.vis)} «constructor»</code></td>
                  <td><code class="inline-code">${escHtml(o.display)}</code></td>
                  <td>物件實體化入口（初始化核心狀態並啟動計算） · Line ${o.line_no}</td>
                </tr>
              `).join("")}
              ${methods.map((o) => {
                const roleTxt = o.kind === "getter" ? "唯讀取值器 (Getter)" : (o.kind === "setter" ? "條件驗證設值器 (Setter)" : (o.vis === "-" ? "私有內部輔助方法 (Private Helper)" : "公開核心業務／報表方法"));
                return `
                  <tr data-jump-line="${o.line_no}">
                    <td><span class="ln-badge" style="color:${o.vis === "-" ? "#fda4af" : "#93c5fd"}">方法</span></td>
                    <td><code class="inline-code">${escHtml(o.vis)}${o.static ? " static" : ""}</code></td>
                    <td><code class="inline-code">${escHtml(o.display)}</code></td>
                    <td>${roleTxt} · Line ${o.line_no}</td>
                  </tr>
                `;
              }).join("")}
            </tbody>
          </table>
        </div>
      `;
    }).join("");

    const relTable = relations.length ? `
      <div class="uml-spec-table-wrap">
        <table class="uml-spec-table">
          <thead><tr><th>來源類別</th><th>UML 關係種類</th><th>目標類別</th><th>角色 / 多重性</th></tr></thead>
          <tbody>
            ${relations.map((r) => `
              <tr>
                <td><strong>${escHtml(r.from)}</strong></td>
                <td><code class="inline-code">${escHtml(r.kind)}</code></td>
                <td><strong>${escHtml(r.to)}</strong></td>
                <td>${escHtml(r.label || "—")} ${r.mult_to ? `（多重性 ${escHtml(r.mult_to)}）` : ""}</td>
              </tr>
            `).join("")}
          </tbody>
        </table>
      </div>
    ` : "";

    report.innerHTML = renderUmlInsightsBlock(data.insights) + relTable + memberTables;
    report.querySelectorAll("[data-jump-line]").forEach((tr) => {
      tr.addEventListener("click", () => highlightSourceLine(Number(tr.dataset.jumpLine)));
    });
  }

  /* 4B. UML 2.5 Use Case Diagram */
  function renderUmlUseCaseSvg(data) {
    const wrap = $("uml-svg-wrap");
    const report = $("uml-analysis-report");
    $("uml-legend-bar").innerHTML = `
      <span class="uml-leg-chip">🧍 參與者 (Actor)</span>
      <span class="uml-leg-chip">⬜ 系統邊界 (System Boundary)</span>
      <span class="uml-leg-chip">⬭ 使用案例 (Use Case)</span>
      <span class="uml-leg-chip">- - -> «include» 必定包含</span>
      <span class="uml-leg-chip">- - -> «extend» 條件／例外擴充</span>
    `;

    const actors = (data && data.actors) || [];
    const ucs = (data && data.use_cases) || [];
    const links = (data && data.links) || [];
    const specs = (data && data.specifications) || [];
    if (!ucs.length) {
      wrap.innerHTML = `<div class="empty-hint">尚未產生使用案例圖。</div>`;
      report.innerHTML = "";
      return;
    }

    const totalW = 740;
    const boundaryX = 165;
    const boundaryW = 410;
    const ucRowH = 74;
    const totalH = Math.max(340, 96 + ucs.length * ucRowH);

    const posMap = new Map();
    const leftActors = actors.filter((a) => a.side === "left");
    const rightActors = actors.filter((a) => a.side !== "left");

    function drawActor(a, x, y) {
      posMap.set(a.id, { x, y, isActor: true, side: a.side });
      const lines = String(a.name).split("\n");
      return `
        <g class="fc-node" data-uc-actor="${escHtml(a.id)}">
          <circle cx="${x}" cy="${y - 26}" r="11" fill="#0f172a" stroke="#38bdf8" stroke-width="2.2" />
          <line x1="${x}" y1="${y - 15}" x2="${x}" y2="${y + 12}" stroke="#38bdf8" stroke-width="2.2" />
          <line x1="${x - 16}" y1="${y - 4}" x2="${x + 16}" y2="${y - 4}" stroke="#38bdf8" stroke-width="2.2" />
          <line x1="${x}" y1="${y + 12}" x2="${x - 13}" y2="${y + 30}" stroke="#38bdf8" stroke-width="2.2" />
          <line x1="${x}" y1="${y + 12}" x2="${x + 13}" y2="${y + 30}" stroke="#38bdf8" stroke-width="2.2" />
          ${lines.map((ln, idx) => `<text x="${x}" y="${y + 46 + idx * 14}" text-anchor="middle" fill="#e2e8f0" font-size="11.5" font-weight="700">${escHtml(ln)}</text>`).join("")}
        </g>
      `;
    }

    let actorSvg = "";
    leftActors.forEach((a, i) => {
      const y = (totalH / (leftActors.length + 1)) * (i + 1);
      actorSvg += drawActor(a, 74, y);
    });
    rightActors.forEach((a, i) => {
      const y = (totalH / (rightActors.length + 1)) * (i + 1);
      actorSvg += drawActor(a, totalW - 74, y);
    });

    let ucSvg = "";
    ucs.forEach((uc, i) => {
      const cx = boundaryX + boundaryW / 2 - 12;
      const cy = 78 + i * ucRowH;
      const rx = 148;
      const ry = 25;
      posMap.set(uc.id, { x: cx, y: cy, rx, ry, isActor: false });
      ucSvg += `
        <g class="fc-node" data-uc-id="${escHtml(uc.id)}" data-uc-line="${uc.line_no}">
          <ellipse cx="${cx}" cy="${cy}" rx="${rx}" ry="${ry}" fill="#172554" stroke="#60a5fa" stroke-width="2" />
          <text x="${cx}" y="${cy + 4}" text-anchor="middle" fill="#f8fafc" font-size="12" font-weight="700">${escHtml(uc.name.slice(0, 26))}</text>
        </g>
      `;
    });

    let linkSvg = "";
    links.forEach((lk, idx) => {
      const a = posMap.get(lk.from);
      const b = posMap.get(lk.to);
      if (!a || !b) return;
      if (lk.kind === "association") {
        const x1 = a.isActor ? (a.side === "left" ? a.x + 18 : a.x - 18) : (b.side === "right" ? a.x + a.rx : a.x - a.rx);
        const y1 = a.y;
        const x2 = b.isActor ? (b.side === "left" ? b.x + 18 : b.x - 18) : (a.side === "left" ? b.x - b.rx : b.x + b.rx);
        const y2 = b.y;
        linkSvg += `
          <line x1="${x1}" y1="${y1}" x2="${x2}" y2="${y2}" stroke="#94a3b8" stroke-width="1.8" />
          ${lk.label ? `<text x="${(x1 + x2) / 2}" y="${(y1 + y2) / 2 - 6}" text-anchor="middle" fill="#cbd5e1" font-size="10.5">${escHtml(lk.label)}</text>` : ""}
        `;
      } else {
        // <<include>> or <<extend>> curved dashed arrow along right edge of ellipses
        const isExt = lk.kind === "extend";
        const col = isExt ? "#fb7185" : "#34d399";
        const x1 = a.x + a.rx - 14;
        const y1 = a.y;
        const x2 = b.x + b.rx - 14;
        const y2 = b.y;
        const bendX = boundaryX + boundaryW - 14 - (idx % 2) * 14;
        linkSvg += `
          <path d="M ${x1} ${y1} C ${bendX} ${y1}, ${bendX} ${y2}, ${x2} ${y2}"
                fill="none" stroke="${col}" stroke-width="1.8" stroke-dasharray="5,4" marker-end="url(#ucArrow)" />
          <text x="${bendX - 6}" y="${(y1 + y2) / 2 + 4}" text-anchor="end" fill="${col}" font-size="10.5" font-weight="700">${escHtml(lk.label)}</text>
        `;
      }
    });

    wrap.innerHTML = `
      <svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 ${totalW} ${totalH}" width="${totalW}" height="${totalH}" role="img" aria-label="UML 2.5 使用案例圖">
        <defs>
          <marker id="ucArrow" markerWidth="10" markerHeight="10" refX="8" refY="5" orient="auto">
            <path d="M1,1 L8,5 L1,9" fill="none" stroke="#34d399" stroke-width="1.8" />
          </marker>
        </defs>
        <rect width="${totalW}" height="${totalH}" fill="#0a1020" />
        <rect x="${boundaryX}" y="18" width="${boundaryW}" height="${totalH - 36}" rx="14"
              fill="#0f172a" stroke="#3b5280" stroke-width="2" />
        <text x="${boundaryX + boundaryW / 2}" y="40" text-anchor="middle" fill="#38bdf8" font-size="13.5" font-weight="800">${escHtml(data.system_name)}</text>
        ${linkSvg}
        ${actorSvg}
        ${ucSvg}
      </svg>
    `;

    wrap.querySelectorAll("[data-uc-id]").forEach((g) => {
      g.addEventListener("click", () => {
        const sp = specs.find((s) => s.id === g.dataset.ucId);
        if (sp) showUmlDetail(sp.line_no, `使用案例：${sp.name}`, `${renderRichText(sp.main_flow)}`);
      });
    });

    const specTable = `
      <div class="uml-spec-table-wrap">
        <table class="uml-spec-table">
          <thead><tr><th>使用案例</th><th>參與者</th><th>前置條件</th><th>主要執行流程</th><th>例外 / 擴充流程</th></tr></thead>
          <tbody>
            ${specs.map((sp) => `
              <tr data-jump-line="${sp.line_no}">
                <td><strong>${escHtml(sp.name)}</strong><br><span class="ln-badge">Line ${sp.line_no}</span></td>
                <td>${escHtml(sp.actor)}</td>
                <td>${escHtml(sp.precondition)}</td>
                <td>${renderRichText(sp.main_flow)}</td>
                <td>${renderRichText(sp.exception_flow)}</td>
              </tr>
            `).join("")}
          </tbody>
        </table>
      </div>
    `;
    report.innerHTML = renderUmlInsightsBlock(data.insights) + specTable;
    report.querySelectorAll("[data-jump-line]").forEach((tr) => {
      tr.addEventListener("click", () => highlightSourceLine(Number(tr.dataset.jumpLine)));
    });
  }

  /* 4C. UML 2.5 Sequence Diagram */
  function renderUmlSequenceSvg(data) {
    const wrap = $("uml-svg-wrap");
    const report = $("uml-analysis-report");
    $("uml-legend-bar").innerHTML = `
      <span class="uml-leg-chip">──▶ 同步呼叫 (Sync)</span>
      <span class="uml-leg-chip">──> 非同步排程 (Async / EDT / VT)</span>
      <span class="uml-leg-chip">- -▶ «create» 建立物件</span>
      <span class="uml-leg-chip">- -> 回傳回覆 (Reply)</span>
      <span class="uml-leg-chip">▭ loop / alt / opt 組合片段</span>
    `;

    const lifelines = (data && data.lifelines) || [];
    const messages = (data && data.messages) || [];
    const fragments = (data && data.fragments) || [];
    if (!lifelines.length) {
      wrap.innerHTML = `<div class="empty-hint">尚未產生循序圖。</div>`;
      report.innerHTML = "";
      return;
    }

    const colW = 166;
    const totalW = Math.max(660, 44 + lifelines.length * colW);
    const topY = 24;
    const msgStartY = 104;
    const rowH = 44;
    const totalH = Math.max(360, msgStartY + messages.length * rowH + 64);

    const xById = new Map();
    lifelines.forEach((ll, i) => {
      xById.set(ll.id, 30 + i * colW + colW / 2);
    });

    // Combined Fragments (loop / alt / opt) behind messages
    let fragSvg = "";
    fragments.forEach((f) => {
      const y1 = msgStartY + f.start_idx * rowH - 22;
      const y2 = msgStartY + f.end_idx * rowH + 20;
      const col = f.kind === "loop" ? "#fbbf24" : (f.kind === "alt" ? "#a78bfa" : "#34d399");
      fragSvg += `
        <rect x="20" y="${y1}" width="${totalW - 40}" height="${Math.max(38, y2 - y1)}" rx="6"
              fill="${col}" fill-opacity="0.06" stroke="${col}" stroke-width="1.5" stroke-dasharray="5,3" />
        <polygon points="20,${y1} 82,${y1} 92,${y1 + 11} 82,${y1 + 21} 20,${y1 + 21}" fill="${col}" />
        <text x="51" y="${y1 + 14}" text-anchor="middle" fill="#0b1120" font-size="11" font-weight="800">${escHtml(f.kind)}</text>
        <text x="102" y="${y1 + 15}" fill="${col}" font-size="11" font-weight="700">[${escHtml(f.guard)}]</text>
      `;
    });

    // Lifelines + Top Boxes + Activation Bars
    let llSvg = "";
    lifelines.forEach((ll) => {
      const x = xById.get(ll.id);
      const bw = 136;
      const isActor = String(ll.stereotype).includes("actor");
      const fill = isActor ? "#065f46" : "#1e3a8a";
      const stroke = isActor ? "#34d399" : "#60a5fa";
      llSvg += `
        <line x1="${x}" y1="${topY + 46}" x2="${x}" y2="${totalH - 22}" stroke="#475569" stroke-width="1.6" stroke-dasharray="6,5" />
        <rect x="${x - bw / 2}" y="${topY}" width="${bw}" height="46" rx="8" fill="${fill}" stroke="${stroke}" stroke-width="2" />
        <text x="${x}" y="${topY + 16}" text-anchor="middle" fill="#bae6fd" font-size="10">${escHtml(ll.stereotype)}</text>
        <text x="${x}" y="${topY + 34}" text-anchor="middle" fill="#ffffff" font-size="12" font-weight="700">${escHtml(ll.label.slice(0, 18))}</text>
      `;
    });

    // Messages
    let msgSvg = "";
    messages.forEach((m, i) => {
      const y = msgStartY + i * rowH;
      const x1 = xById.get(m.from);
      const x2 = xById.get(m.to);
      if (x1 == null || x2 == null) return;

      const labelTxt = `${m.seq}: ${m.label}`;
      if (m.kind === "self" || m.from === m.to) {
        msgSvg += `
          <g class="fc-node" data-seq-idx="${i}">
            <rect x="${x1 - 5}" y="${y - 6}" width="10" height="24" rx="2" fill="#38bdf8" opacity="0.7" />
            <path d="M ${x1 + 5} ${y} L ${x1 + 48} ${y} L ${x1 + 48} ${y + 18} L ${x1 + 7} ${y + 18}"
                  fill="none" stroke="#c084fc" stroke-width="1.8" marker-end="url(#seqSolid)" />
            <text x="${x1 + 54}" y="${y + 12}" fill="#e9d5ff" font-size="11" font-weight="600">${escHtml(labelTxt.slice(0, 34))}</text>
          </g>
        `;
      } else {
        const isReply = m.kind === "reply";
        const isCreate = m.kind === "create";
        const isAsync = m.kind === "async";
        const col = isReply ? "#94a3b8" : (isCreate ? "#34d399" : (isAsync ? "#fbbf24" : "#38bdf8"));
        const dash = (isReply || isCreate) ? 'stroke-dasharray="5,4"' : "";
        const marker = (isReply || isAsync) ? "url(#seqOpen)" : "url(#seqSolid)";
        const dir = x2 > x1 ? 1 : -1;
        msgSvg += `
          <g class="fc-node" data-seq-idx="${i}">
            <rect x="${x2 - 5}" y="${y - 4}" width="10" height="20" rx="2" fill="${col}" opacity="0.45" />
            <line x1="${x1 + dir * 5}" y1="${y}" x2="${x2 - dir * 7}" y2="${y}" stroke="${col}" stroke-width="2" ${dash} marker-end="${marker}" />
            <text x="${(x1 + x2) / 2}" y="${y - 7}" text-anchor="middle" fill="${col}" font-size="11" font-weight="700">${escHtml(labelTxt)}</text>
          </g>
        `;
      }
    });

    wrap.innerHTML = `
      <svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 ${totalW} ${totalH}" width="${totalW}" height="${totalH}" role="img" aria-label="UML 2.5 循序圖">
        <defs>
          <marker id="seqSolid" markerWidth="10" markerHeight="10" refX="8" refY="5" orient="auto">
            <path d="M1,1 L9,5 L1,9 Z" fill="#38bdf8" />
          </marker>
          <marker id="seqOpen" markerWidth="10" markerHeight="10" refX="8" refY="5" orient="auto">
            <path d="M1,1 L8,5 L1,9" fill="none" stroke="#fbbf24" stroke-width="1.8" />
          </marker>
        </defs>
        <rect width="${totalW}" height="${totalH}" fill="#0a1020" />
        ${fragSvg}
        ${llSvg}
        ${msgSvg}
      </svg>
    `;

    wrap.querySelectorAll("[data-seq-idx]").forEach((g) => {
      g.addEventListener("click", () => {
        const m = messages[Number(g.dataset.seqIdx)];
        if (m) showUmlDetail(m.line_no, `時序步驟 #${m.seq} (${m.kind})`, renderRichText(m.detail));
      });
    });

    const llName = new Map(lifelines.map((l) => [l.id, l.label]));
    const msgTable = `
      <div class="uml-spec-table-wrap">
        <table class="uml-spec-table">
          <thead><tr><th>#</th><th>發送端 → 接收端</th><th>訊息與型態</th><th>深度時序說明</th></tr></thead>
          <tbody>
            ${messages.map((m) => `
              <tr data-jump-line="${m.line_no}">
                <td><strong>${m.seq}</strong></td>
                <td>${escHtml(llName.get(m.from) || m.from)} → <strong>${escHtml(llName.get(m.to) || m.to)}</strong></td>
                <td><code class="inline-code">${escHtml(m.label)}</code><br><small style="color:#94a3b8">${escHtml(m.kind)}・Line ${m.line_no}</small></td>
                <td>${renderRichText(m.detail)}</td>
              </tr>
            `).join("")}
          </tbody>
        </table>
      </div>
    `;
    report.innerHTML = renderUmlInsightsBlock(data.insights) + msgTable;
    report.querySelectorAll("[data-jump-line]").forEach((tr) => {
      tr.addEventListener("click", () => highlightSourceLine(Number(tr.dataset.jumpLine)));
    });
  }

  /* 4D. UML 2.5 Activity Diagram (Swimlanes + Guards + Fork/Join) */
  function renderUmlActivitySvg(data) {
    const wrap = $("uml-svg-wrap");
    const report = $("uml-analysis-report");
    $("uml-legend-bar").innerHTML = `
      <span class="uml-leg-chip">● 活動起點 (Initial)</span>
      <span class="uml-leg-chip">◉ 活動終點 (Final)</span>
      <span class="uml-leg-chip">▭ 動作節點 (Action)</span>
      <span class="uml-leg-chip">◇ 決策與守衛 [Guard]</span>
      <span class="uml-leg-chip">▬ 分岔／匯合 (Fork/Join)</span>
    `;

    const lanes = (data && data.swimlanes) || [];
    const nodes = (data && data.nodes) || [];
    const edges = (data && data.edges) || [];
    if (!nodes.length) {
      wrap.innerHTML = `<div class="empty-hint">尚未產生活動圖。</div>`;
      report.innerHTML = "";
      return;
    }

    const laneW = 240;
    const totalW = Math.max(720, lanes.length * laneW + 20);
    const stepH = 78;
    const totalH = Math.max(380, 90 + nodes.length * stepH);

    // Swimlane Background Partitions
    let laneSvg = "";
    lanes.forEach((ln, idx) => {
      const lx = 10 + idx * laneW;
      const bg = idx % 2 === 0 ? "#0d1528" : "#101a30";
      laneSvg += `
        <rect x="${lx}" y="12" width="${laneW}" height="${totalH - 24}" fill="${bg}" stroke="#26344f" stroke-width="1.5" />
        <rect x="${lx}" y="12" width="${laneW}" height="34" fill="#172544" stroke="#3b5280" stroke-width="1.2" />
        <text x="${lx + laneW / 2}" y="34" text-anchor="middle" fill="#7dd3fc" font-size="12.5" font-weight="800">${escHtml(ln.title)}</text>
      `;
    });

    // Position nodes chronologically down their assigned swimlane
    const nPos = new Map();
    nodes.forEach((nd, idx) => {
      const laneIdx = Math.max(0, Math.min(lanes.length - 1, nd.lane || 0));
      const x = 10 + laneIdx * laneW + laneW / 2;
      const y = 76 + idx * stepH;
      nPos.set(nd.id, { x, y, nd });
    });

    // Edges
    let edgeSvg = "";
    edges.forEach((e) => {
      const a = nPos.get(e.from);
      const b = nPos.get(e.to);
      if (!a || !b) return;
      if (e.kind === "loop" && e.from === e.to) {
        edgeSvg += `
          <path d="M ${a.x + 36} ${a.y - 6} C ${a.x + 104} ${a.y - 26}, ${a.x + 104} ${a.y + 26}, ${a.x + 36} ${a.y + 6}"
                fill="none" stroke="#fbbf24" stroke-width="2" stroke-dasharray="5,3" marker-end="url(#actArrowWarn)" />
          <text x="${a.x + 96}" y="${a.y + 4}" fill="#fde68a" font-size="10.5" font-weight="700">${escHtml(e.guard || "[重複]")}</text>
        `;
      } else {
        const y1 = a.y + (a.nd.kind === "initial" ? 13 : (a.nd.kind === "fork" || a.nd.kind === "join" ? 8 : 24));
        const y2 = b.y - (b.nd.kind === "final" ? 16 : (b.nd.kind === "fork" || b.nd.kind === "join" ? 8 : 24));
        const col = e.kind === "exception" ? "#fb7185" : "#64748b";
        const dash = e.kind === "exception" ? 'stroke-dasharray="5,4"' : "";
        const midY = (y1 + y2) / 2;
        edgeSvg += `
          <path d="M ${a.x} ${y1} C ${a.x} ${midY}, ${b.x} ${midY}, ${b.x} ${y2}"
                fill="none" stroke="${col}" stroke-width="2" ${dash} marker-end="url(#actArrow)" />
          ${e.guard ? `<text x="${(a.x + b.x) / 2 + 8}" y="${midY + 3}" fill="#fde68a" font-size="10.5" font-weight="700">${escHtml(e.guard)}</text>` : ""}
        `;
      }
    });

    // Nodes
    let nodeSvg = "";
    for (const { x, y, nd } of nPos.values()) {
      if (nd.kind === "initial") {
        nodeSvg += `
          <g class="fc-node" data-act-id="${escHtml(nd.id)}">
            <circle cx="${x}" cy="${y}" r="12" fill="#34d399" stroke="#ecfdf5" stroke-width="2" />
            <text x="${x + 20}" y="${y + 4}" fill="#a7f3d0" font-size="11" font-weight="700">${escHtml(nd.label)}</text>
          </g>
        `;
      } else if (nd.kind === "final") {
        nodeSvg += `
          <g class="fc-node" data-act-id="${escHtml(nd.id)}">
            <circle cx="${x}" cy="${y}" r="14" fill="none" stroke="#818cf8" stroke-width="2.5" />
            <circle cx="${x}" cy="${y}" r="8" fill="#818cf8" />
            <text x="${x + 22}" y="${y + 4}" fill="#c7d2fe" font-size="11" font-weight="700">${escHtml(nd.label)}</text>
          </g>
        `;
      } else if (nd.kind === "decision") {
        nodeSvg += `
          <g class="fc-node" data-act-id="${escHtml(nd.id)}">
            <polygon points="${x},${y - 24} ${x + 36},${y} ${x},${y + 24} ${x - 36},${y}"
                     fill="#78350f" stroke="#fbbf24" stroke-width="2" />
            <text x="${x}" y="${y + 4}" text-anchor="middle" fill="#fef3c7" font-size="10.5" font-weight="700">◇ 決策</text>
            <text x="${x - 44}" y="${y + 4}" text-anchor="end" fill="#fde68a" font-size="10.5">${escHtml(nd.sublabel.slice(0, 18))}</text>
          </g>
        `;
      } else if (nd.kind === "fork" || nd.kind === "join") {
        nodeSvg += `
          <g class="fc-node" data-act-id="${escHtml(nd.id)}">
            <rect x="${x - 86}" y="${y - 6}" width="172" height="12" rx="4" fill="#38bdf8" stroke="#e0f2fe" stroke-width="1.5" />
            <text x="${x}" y="${y - 11}" text-anchor="middle" fill="#7dd3fc" font-size="11" font-weight="700">${escHtml(nd.label)}</text>
          </g>
        `;
      } else {
        const w = 208;
        const h = 44;
        nodeSvg += `
          <g class="fc-node" data-act-id="${escHtml(nd.id)}">
            <rect x="${x - w / 2}" y="${y - h / 2}" width="${w}" height="${h}" rx="18"
                  fill="#1e293b" stroke="#60a5fa" stroke-width="1.8" />
            <text x="${x}" y="${y - 3}" text-anchor="middle" fill="#f8fafc" font-size="11.5" font-weight="700">${escHtml(nd.label)}</text>
            <text x="${x}" y="${y + 13}" text-anchor="middle" fill="#94a3b8" font-size="10">${escHtml(nd.sublabel.slice(0, 26))}</text>
          </g>
        `;
      }
    }

    wrap.innerHTML = `
      <svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 ${totalW} ${totalH}" width="${totalW}" height="${totalH}" role="img" aria-label="UML 2.5 活動圖">
        <defs>
          <marker id="actArrow" markerWidth="10" markerHeight="10" refX="8" refY="5" orient="auto">
            <path d="M1,1 L9,5 L1,9 Z" fill="#64748b" />
          </marker>
          <marker id="actArrowWarn" markerWidth="10" markerHeight="10" refX="8" refY="5" orient="auto">
            <path d="M1,1 L9,5 L1,9 Z" fill="#fbbf24" />
          </marker>
        </defs>
        <rect width="${totalW}" height="${totalH}" fill="#0a1020" />
        ${laneSvg}
        ${edgeSvg}
        ${nodeSvg}
      </svg>
    `;

    wrap.querySelectorAll("[data-act-id]").forEach((g) => {
      g.addEventListener("click", () => {
        const nd = nodes.find((n) => n.id === g.dataset.actId);
        if (nd) {
          const lnTitle = (lanes[nd.lane] && lanes[nd.lane].title) || "主泳道";
          showUmlDetail(nd.line_no, `活動節點 [${lnTitle}] ${nd.label}`, renderRichText(nd.sublabel || nd.guard_hint || "執行此活動步驟"));
        }
      });
    });

    const actTable = `
      <div class="uml-spec-table-wrap">
        <table class="uml-spec-table">
          <thead><tr><th>泳道責任區</th><th>節點種類</th><th>活動步驟 / 守衛條件</th><th>對應行號</th></tr></thead>
          <tbody>
            ${nodes.filter((n) => n.kind !== "initial" && n.kind !== "final").map((n) => `
              <tr data-jump-line="${n.line_no}">
                <td><strong>${escHtml((lanes[n.lane] && lanes[n.lane].title) || "")}</strong></td>
                <td><code class="inline-code">${escHtml(n.kind)}</code></td>
                <td><strong>${escHtml(n.label)}</strong><br><span style="color:#94a3b8">${escHtml(n.sublabel)}</span></td>
                <td><span class="ln-badge">Line ${n.line_no}</span></td>
              </tr>
            `).join("")}
          </tbody>
        </table>
      </div>
    `;
    report.innerHTML = renderUmlInsightsBlock(data.insights) + actTable;
    report.querySelectorAll("[data-jump-line]").forEach((tr) => {
      tr.addEventListener("click", () => highlightSourceLine(Number(tr.dataset.jumpLine)));
    });
  }

  function exportCurrentUmlSvg() {
    const svg = $("uml-svg-wrap").querySelector("svg");
    if (!svg) {
      showToast("目前沒有可匯出的 UML 圖檔");
      return;
    }
    const clone = svg.cloneNode(true);
    clone.style.transform = "";
    const xml = new XMLSerializer().serializeToString(clone);
    const blob = new Blob([xml], { type: "image/svg+xml;charset=utf-8" });
    const url = URL.createObjectURL(blob);
    const a = document.createElement("a");
    const title = (state.currentAnalysis && state.currentAnalysis.title ? state.currentAnalysis.title.replace(/[^\w\u4e00-\u9fff-]+/g, "_") : "Java21");
    a.href = url;
    a.download = `${title}_UML_${state.activeUmlMode}.svg`;
    document.body.appendChild(a);
    a.click();
    a.remove();
    URL.revokeObjectURL(url);
    showToast(`✅ 已匯出 UML ${state.activeUmlMode} 向量圖檔 (.svg)`);
  }

  /* ---------------- TAB 5: Adaptive SQLite Topic-Locked Comprehension Quiz ---------------- */
  function renderQuizTab(quizList, focusConcept = null) {
    $("quiz-tab-count").textContent = String(quizList.length);
    const focusBanner = $("quiz-focus-banner");
    if (focusConcept && focusConcept.name) {
      focusBanner.innerHTML =
        `<strong>🎯 專題特訓模式：【${escHtml(focusConcept.name)}】</strong><br>` +
        `<span>📌 學習重點：${renderRichText(focusConcept.focus_points || "")}</span>`;
      focusBanner.classList.remove("hidden");
    } else {
      focusBanner.classList.add("hidden");
    }

    if (!quizList.length) {
      $("quiz-container").innerHTML = `<div class="empty-hint">解析程式碼後將自動從 SQLite 智慧題庫抽取對應考題。</div>`;
      return;
    }

    $("quiz-container").innerHTML = quizList.map((q, qi) => `
      <div class="quiz-card" data-qidx="${qi}">
        <div class="quiz-card-meta">
          <span class="quiz-concept-tag">🏷️ 核心觀念：${escHtml(q.concept_name || q.concept_id)}</span>
          <span class="quiz-db-tag">Lv.${q.difficulty || 2}・SQLite 智慧題庫</span>
        </div>
        <div class="quiz-q">Q${qi + 1}. ${renderRichText(q.question)}</div>
        <div class="quiz-options">
          ${q.options.map((opt, oi) => `
            <button class="quiz-opt-btn" type="button" data-qi="${qi}" data-oi="${oi}">
              ${String.fromCharCode(65 + oi)}. ${renderRichText(opt)}
            </button>
          `).join("")}
        </div>
        <div class="quiz-feedback hidden" id="quiz-fb-${qi}"></div>
      </div>
    `).join("");

    $("quiz-container").querySelectorAll(".quiz-opt-btn").forEach((btn) => {
      btn.addEventListener("click", async () => {
        const qi = Number(btn.dataset.qi);
        const oi = Number(btn.dataset.oi);
        const q = quizList[qi];
        const card = btn.closest(".quiz-card");
        const buttons = card.querySelectorAll(".quiz-opt-btn");
        buttons.forEach((b) => { b.disabled = true; });

        const isCorrect = oi === q.answer_index;
        btn.classList.add(isCorrect ? "correct" : "wrong");
        if (!isCorrect && buttons[q.answer_index]) {
          buttons[q.answer_index].classList.add("correct");
        }

        try {
          const res = await apiJson("/api/quiz/submit", {
            method: "POST",
            body: JSON.stringify({
              snippet_id: state.currentSnippetId,
              concept_id: q.concept_id,
              question_id: q.question_id || null,
              question: q.question,
              selected_index: oi,
              correct_index: q.answer_index,
            }),
          });
          if (res.dashboard) {
            updateHeaderFromDashboard(res.dashboard);
          }
          const r = res.result;
          const fb = $(`quiz-fb-${qi}`);
          fb.innerHTML =
            `<strong style="color:${isCorrect ? "#34d399" : "#fb7185"}">${isCorrect ? "✅ 答對了！" : "❌ 再想一下！"}（+${r.xp_gained} XP）</strong><br>` +
            `${renderRichText(q.explanation)}<br>` +
            `<span style="color:#94a3b8">📊 觀念「${escHtml(r.concept_name)}」熟練度更新為 <strong>${r.mastery_score}%</strong>｜SM-2 下次複習間隔：${r.sm2_interval_days} 天</span>`;
          fb.classList.remove("hidden");
        } catch (err) {
          showToast(`紀錄測驗失敗：${err.message}`);
        }
      });
    });
  }

  /* ---------------- Local JDK Run ---------------- */
  async function runLocalJdk() {
    const code = $("code-input").value;
    if (!code.trim()) {
      showToast("請先輸入程式碼再測試本機 JDK");
      return;
    }
    $("btn-run-jdk").disabled = true;
    $("btn-run-jdk").textContent = "編譯執行中...";
    try {
      const res = await apiJson("/api/run-local-jdk", {
        method: "POST",
        body: JSON.stringify({ code }),
      });
      $("jdk-output-box").classList.remove("hidden");
      if (!res.available) {
        $("jdk-output-title").textContent = "本機 JDK 狀態提醒";
        $("jdk-output-pre").textContent = res.message || "未偵測到 javac";
      } else if (res.ok) {
        $("jdk-output-title").textContent = `✅ 本機 JDK 執行成功（${res.duration_ms} ms）`;
        $("jdk-output-pre").textContent = res.stdout || "（程式執行完畢，無主控台輸出）";
      } else {
        $("jdk-output-title").textContent = `⚠️ 本機 JDK ${res.stage === "compile" ? "編譯錯誤" : "執行錯誤"}`;
        $("jdk-output-pre").textContent = (res.stderr || res.stdout || "執行失敗").trim();
      }
    } catch (err) {
      showToast(`本機 JDK 呼叫失敗：${err.message}`);
    } finally {
      $("btn-run-jdk").disabled = false;
      $("btn-run-jdk").textContent = "▶ JDK 實測";
    }
  }

  /* ---------------- Dedicated 1-to-1 Concept Practice Loader (SQLite Backed) ---------------- */
  async function loadConceptPractice(conceptId, openQuizTab = false) {
    try {
      const pack = await apiJson(`/api/concepts/${encodeURIComponent(conceptId)}/practice`);
      if (!pack || !pack.exercise) {
        showToast("找不到此觀念的專屬練習教材");
        return;
      }
      state.focusConceptId = conceptId;
      $("sample-select").value = "";
      $("code-input").value = pack.exercise.code;
      $("snippet-title").value = pack.exercise.title;
      state.activeLineNo = null;
      renderGutter();
      switchView("studio");
      await runAnalysis(conceptId);
      switchVisualTab(openQuizTab ? "quiz" : "explain");
      showToast(
        openQuizTab
          ? `🎯 已開啟「${pack.concept.name}」專屬題庫測驗（共 ${(pack.questions || []).length} 題）`
          : `📖 已載入「${pack.concept.name}」專屬範例與圖視化詳解`
      );
    } catch (err) {
      showToast(`載入觀念專題練習失敗：${err.message}`);
    }
  }

  /* ---------------- Curated Sample Loader ---------------- */
  async function loadSampleById(sampleId, autoAnalyze = true) {
    if (String(sampleId || "").startsWith("concept:")) {
      return loadConceptPractice(String(sampleId).slice("concept:".length), false);
    }
    const found = state.samples.find((s) => s.id === sampleId);
    if (!found) return;
    state.focusConceptId = null;
    $("sample-select").value = found.id;
    $("code-input").value = found.code;
    $("snippet-title").value = found.title;
    state.activeLineNo = null;
    renderGutter();
    switchView("studio");
    if (autoAnalyze) {
      await runAnalysis(null);
    }
  }

  /* ---------------- Event Bindings & Bootstrap ---------------- */
  function bindEvents() {
    $("nav-studio").addEventListener("click", () => switchView("studio"));
    $("nav-dashboard").addEventListener("click", () => switchView("dashboard"));
    $("header-learner-pill").addEventListener("click", () => switchView("dashboard"));

    document.querySelectorAll(".vtab").forEach((b) => {
      b.addEventListener("click", () => switchVisualTab(b.dataset.tab));
    });

    $("code-input").addEventListener("input", () => {
      state.focusConceptId = null;
      renderGutter();
    });
    $("code-input").addEventListener("scroll", () => {
      $("code-gutter").scrollTop = $("code-input").scrollTop;
    });
    $("code-input").addEventListener("keydown", (e) => {
      if ((e.ctrlKey || e.metaKey) && e.key === "Enter") {
        e.preventDefault();
        runAnalysis();
      }
    });

    $("sample-select").addEventListener("change", (e) => {
      if (e.target.value) loadSampleById(e.target.value, true);
    });

    $("btn-analyze").addEventListener("click", () => runAnalysis());
    $("btn-run-jdk").addEventListener("click", runLocalJdk);
    $("btn-close-jdk").addEventListener("click", () => $("jdk-output-box").classList.add("hidden"));
    $("btn-clear").addEventListener("click", () => {
      state.focusConceptId = null;
      $("code-input").value = "";
      $("snippet-title").value = "";
      $("sample-select").value = "";
      state.activeLineNo = null;
      $("active-line-banner").classList.add("hidden");
      renderGutter();
    });

    $("btn-fav-current").addEventListener("click", async () => {
      if (!state.currentSnippetId) return;
      const res = await apiJson(`/api/snippets/${state.currentSnippetId}/favorite`, { method: "POST" });
      if (res.snippet) {
        state.currentFavorite = !!res.snippet.is_favorite;
        updateFavButtonUi();
        showToast(state.currentFavorite ? "★ 已加入收藏" : "已取消收藏");
      }
      if (res.dashboard) updateHeaderFromDashboard(res.dashboard);
    });

    $("btn-save-note").addEventListener("click", async () => {
      if (!state.currentSnippetId) return;
      const note = $("current-note-input").value.trim();
      await apiJson(`/api/snippets/${state.currentSnippetId}/note`, {
        method: "POST",
        body: JSON.stringify({ note }),
      });
      showToast("💾 學習筆記已儲存至 SQLite 知識庫");
    });

    // Memory animator controls
    $("btn-mem-first").addEventListener("click", () => { stopMemoryAutoPlay(); renderMemoryStep(0); });
    $("btn-mem-prev").addEventListener("click", () => { stopMemoryAutoPlay(); renderMemoryStep(state.memStepIndex - 1); });
    $("btn-mem-next").addEventListener("click", () => { stopMemoryAutoPlay(); renderMemoryStep(state.memStepIndex + 1); });
    $("mem-slider").addEventListener("input", (e) => { stopMemoryAutoPlay(); renderMemoryStep(Number(e.target.value)); });
    $("btn-mem-play").addEventListener("click", () => {
      if (state.memTimer) {
        stopMemoryAutoPlay();
        return;
      }
      const trace = (state.currentAnalysis && state.currentAnalysis.execution_trace) || [];
      if (!trace.length) return;
      if (state.memStepIndex >= trace.length - 1) state.memStepIndex = 0;
      $("btn-mem-play").textContent = "⏸ 暫停";
      renderMemoryStep(state.memStepIndex);
      state.memTimer = setInterval(() => {
        if (state.memStepIndex >= trace.length - 1) {
          stopMemoryAutoPlay();
          return;
        }
        renderMemoryStep(state.memStepIndex + 1);
      }, 1150);
    });

    // UML 2.5 Sub-tab switcher, Zoom & SVG Export
    document.querySelectorAll(".uml-subtab").forEach((btn) => {
      btn.addEventListener("click", () => {
        state.activeUmlMode = btn.dataset.uml;
        state.umlZoom = 1.0;
        if (state.currentAnalysis && state.currentAnalysis.uml) {
          renderUmlSuite(state.currentAnalysis.uml);
        }
      });
    });
    $("btn-uml-zoom-in").addEventListener("click", () => {
      state.umlZoom = Math.min(1.8, Number((state.umlZoom + 0.15).toFixed(2)));
      applyUmlZoom();
    });
    $("btn-uml-zoom-out").addEventListener("click", () => {
      state.umlZoom = Math.max(0.55, Number((state.umlZoom - 0.15).toFixed(2)));
      applyUmlZoom();
    });
    $("btn-uml-export-svg").addEventListener("click", exportCurrentUmlSvg);

    // Dashboard filters
    document.querySelectorAll(".filter-btn").forEach((btn) => {
      btn.addEventListener("click", () => {
        state.conceptFilter = btn.dataset.cfilter;
        document.querySelectorAll(".filter-btn").forEach((b) => b.classList.toggle("active", b === btn));
        if (state.dashboard) renderConceptMatrix(state.dashboard.concepts || []);
      });
    });

    $("snippet-search").addEventListener("input", async () => {
      renderSnippetsList(await fetchSnippets());
    });
    $("snippet-fav-only").addEventListener("change", async () => {
      renderSnippetsList(await fetchSnippets());
    });
  }

  async function bootstrap() {
    bindEvents();
    try {
      const [health, samplesRes, dashRes] = await Promise.all([
        apiJson("/api/health"),
        apiJson("/api/samples"),
        apiJson("/api/dashboard"),
      ]);

      state.jdkAvailable = !!(health.jdk && health.jdk.available);
      const jdkBadge = $("jdk-badge");
      if (state.jdkAvailable) {
        jdkBadge.textContent = "本機 JDK 就緒";
        jdkBadge.className = "status-chip chip-ok";
      } else {
        jdkBadge.textContent = "離線視覺引擎模式（免安裝 JDK）";
        jdkBadge.className = "status-chip chip-info";
      }

      state.samples = samplesRes.samples || [];
      const sel = $("sample-select");
      state.samples.forEach((s) => {
        const opt = document.createElement("option");
        opt.value = s.id;
        opt.textContent = s.title;
        sel.appendChild(opt);
      });

      if (dashRes.dashboard) {
        updateHeaderFromDashboard(dashRes.dashboard);
      }

      // Auto-load Java 21 flagship sample on first launch so user sees instant visual wow!
      const defaultSample = state.samples.find((s) => s.id === "sample_java21_record_switch") || state.samples[0];
      if (defaultSample) {
        await loadSampleById(defaultSample.id, true);
      }
    } catch (err) {
      showToast(`初始化失敗：${err.message}`);
    }
  }

  bootstrap();
})();
