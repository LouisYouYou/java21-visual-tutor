# Java21 Visual Tutor (v2.2.0)

100% 原生 C# WPF 打造的 **Java 21 互動圖視化學習導師**，零 Python、零 Node.js、零瀏覽器或 WebView2 依賴，支援 **C# Portable 綠色免安裝版** 與 **Windows 正式標準 `.msix` 安裝版** 雙發行模式。

## 核心 UI/UX 與教學特色（v2.1.0 重構升級）

1. **精簡一體化單列頂部導覽列與人因工程版面**
   - 整合品牌標題、中央雙主視圖切換（`視覺化解析室` / `智慧學習儀表板`）、個人等級 XP 進度條、`?` 快捷鍵指南與右上角純向量 **縮小 (`─`) / 最大化與還原 (`□/❐`) / 關閉 (`✕`)** 控制鈕於單一 52px 深色頂部列，最大化學習可視空間。
   - **系統匣常駐**：按下縮小／關閉自動最小化至 Windows 右下角系統匣通知區，點擊圖示即時喚回，右鍵可完全結束程式。
2. **更順手的程式碼編輯與閱讀體驗**
   - 編輯區內建 **開檔 (`📂 .java`)**、**一鍵複製 (`📋`)**、**字體縮放 (`A-`/`A+`)**、**可點擊行號雙向追蹤**、**可拖曳發光分隔條 (`GridSplitter`)**、底部即時 **行／欄／字級狀態列**，以及一鍵 **`⛶ 專注模式 (Ctrl+B)`**（收合編輯區全寬檢視大張 UML 與流程圖）與 **`收合摘要`** 切換。
   - 支援完整快捷鍵：`Ctrl+Enter`（立即解析）、`F5`（本機 JDK 實測）、`Ctrl+1~5`（切換 5 大視圖）、`Ctrl+B`（專注模式）、`Ctrl+D`（切換儀表板）、`Ctrl+O`（開檔）、`F1`（快捷鍵指引）。
3. **5 大互動視覺學習視圖 + 智慧學習儀表板**
   - **📖 深度詳解**：新增 **快速檢視篩選（全部／重點與段落／逐行詳解）** 與 **即時關鍵字／行號搜尋框**。
   - **🔀 流程圖**：支援平滑向量縮放（`－` / `100%` / `＋` / `重設`）與節點點擊定位。
   - **🧠 記憶體動畫**：支援 `⏮ / ◀ / ▶ / ▶ / ⏭`、時間軸滑桿與 **播放倍速切換（`0.5x ~ 2.0x`）**。
   - **🏛️ UML 2.5 建模**：單列精簡工具列涵蓋 類別圖 / 使用案例圖 / 循序圖 / 活動圖、可收合圖例與一鍵匯出 `.svg`。
   - **🎯 隨機智慧隨堂測驗（`Java21SmartQuizGenerator.cs`）**：摒棄寫死題庫，直接剖析您貼上的程式碼結構（Record、Sealed、Switch Guard、UML 推導屬性、迴圈次數、Stack/Heap、主控台輸出與地雷）結合 18 觀念動態參數化題型，即時隨機出題與 Fisher-Yates 洗牌選項，並支援一鍵 **`🎲 重新隨機出題`**、即時作答進度條與 SM-2 記憶曲線同步。
   - **📁 貼上程式碼自動收錄與智慧分類範例庫**：貼上任意自訂 Java 程式碼並點擊「立即解析」後，自動辨識歸類為 6 大領域主題（Java 21 現代特性／Swing 桌面視窗 GUI／例外處理與防禦設計／資料結構與 Stream 管線／物件導向與領域模型／基礎語法與流程控制），即時加入編輯區範例下拉選單與儀表板分類篩選。
   - **🧠 智慧學習儀表板**：4 大語意色條 KPI、AI 弱點推薦、自適應 4 欄滿版 18 觀念熟練度矩陣、個人知識庫與 Markdown 報告匯出。

## 建置、UI/UX 驗證與雙版本封裝

```powershell
# 一鍵建置主程式 + 執行全部 14 項自動化 E2E & UI/UX 測試 + 渲染 11 張視覺驗證截圖 + 同步打包 Portable 與 .msix
powershell -NoProfile -ExecutionPolicy Bypass -File .\Build.ps1 -RenderSnapshots -BuildMsix

# 或僅重新同步打包 Portable ZIP + 正式簽章 .msix (v2.2.0.0)
powershell -NoProfile -ExecutionPolicy Bypass -File .\Package_MSIX.ps1 -RebuildApp

# Visual Studio / MSBuild 建置
C:\Windows\Microsoft.NET\Framework64\v4.0.30319\MSBuild.exe Java21VisualTutorWpf.sln /p:Configuration=Release /p:Platform=x64
```

## 介面預覽

| 視覺化逐行詳解與 Java 21 解析 | Stack / Heap 記憶體步進動畫 |
| :---: | :---: |
| ![Java 21 深度詳解](docs/screenshots/01_studio_explain_java21.png) | ![記憶體步進動畫](docs/screenshots/03_memory_stack_heap.png) |

| UML 2.5 統一建模語言解析 | SM-2 智慧學習儀表板 |
| :---: | :---: |
| ![UML 2.5 類別圖](docs/screenshots/04_uml_class_meeting_quote.png) | ![SM-2 智慧儀表板](docs/screenshots/09_dashboard_sm2.png) |

## 詳細安裝與使用教學

完整步驟（含 `.msix` 一鍵安裝、憑證信任防 `0x800B010A` 說明、Portable 綠色免安裝版用法、快捷鍵清單與 FAQ）請參閱：
- [INSTALL_GUIDE.md](INSTALL_GUIDE.md)（同時同步發行於 `dist\安裝與使用教學.md`）
