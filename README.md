# Java21 Visual Tutor (v1.4.2)

專為 **Java SE 21** 學習者打造的 **Windows 原生封裝桌面應用程式**：貼上一段 Java 程式碼，立即產出新手白話逐行詳解、生活比喻、互動式執行流程圖、Stack/Heap 記憶體步進動畫、類別與 Record 結構圖、隨堂測驗，並由本地 **SQLite 智慧學習資料庫（SM-2 記憶曲線演算法）** 追蹤你的 18 大核心觀念熟練度與學習弱點。

---

## 核心特色

1. **貼上程式碼即時白話詳解 + 新手地雷偵測**
   - 自動辨識 **Java SE 21 現代語法特性**：`record`、`sealed` + `permits`、Pattern Matching `switch` + `when` 守衛條件、Sequenced Collections (`getFirst`/`getLast`/`reversed`)、Virtual Threads (`Thread.ofVirtual`)、Text Blocks、`var`、`Stream`/Lambda。
   - 逐行轉成新手易懂的白話說明與生活比喻，並主動揪出常見地雷（如字串誤用 `==`、對 `List.of()` 呼叫 `.add()`、整數相除截斷等）。
2. **五大直覺視覺理解視圖（100% 離線純 SVG，不需連網）**
   - **逐行白話詳解**：點擊任一卡片即對照左側行號高亮。
   - **互動執行流程圖**：純 SVG 流程節點（開始／條件菱形／迴圈回跳／輸出／結束），點擊節點即連動程式碼與解說。
   - **Stack / Heap 記憶體步進動畫**：支援上一步／自動播放／時間軸拖曳，即時看見 Stack 區域變數如何指向 Heap 物件位址 (`0x1010`) 與模擬主控台輸出。
   - **🏛️ UML 2.5 統一建模語言解析室（四大標準圖表＋向量 SVG 匯出）**：
     - **類別圖 (Class Diagram)**：完整解析 `+`/`-`/`#`/`~` 可見性、`{static}`/`{readOnly}`、外部 JDK/Swing 關聯類別，以及標準繼承（`──▷`）、實作（`- -▷`）、組合（`◆──`）、聚合（`◇──`）、依賴（`- - ->`）與 Java 21 `«permits»`。
     - **使用案例圖 (Use Case Diagram)**：自動識別主要與系統參與者（Actor）、系統邊界、使用案例、`«include»`/`«extend»` 與結構化使用案例規格表。
     - **循序圖 (Sequence Diagram)**：還原時間軸生命線（Lifelines）、活化條、同步／非同步（EDT／Virtual Threads）／`«create»`／回傳訊息與 `loop`/`alt`/`opt` 組合片段。
     - **活動圖 (Activity Diagram)**：3 欄泳道分工（Swimlanes）、起點／終點、`[Guard]` 決策菱形、迴圈與 Fork/Join 併發同步條。
   - **程式碼動態隨堂測驗**：依當下貼上的程式碼即時出題，作答即更新熟練度與經驗值。
3. **後端 SQLite 智慧學習資料庫 (`data/java21_learning.db`)**
   - 追蹤 **18 大 Java SE 21 核心技能點**，採用 **SM-2 間隔重複演算法（Spaced Repetition）** 自動計算最佳複習日。
   - 計算等級、XP 經驗值、連續學習天數、弱點補強推薦，支援個人程式碼收藏、學習筆記與 **一鍵匯出 Markdown 學習成長報告**。
   - 若本機已安裝 JDK (`javac` + `java`)，亦提供「▶ JDK 實測」按鈕直接進行真實編譯執行。
4. **標準 Windows 64-bit 安裝封裝**
   - `dist\Java21VisualTutor-Setup-Win64.exe`：單檔 GUI 安裝精靈（內建免安裝 Python 3.10 執行環境、桌面與開始功能表捷徑、登錄 Windows「應用程式與功能」解除安裝介面）。
   - `dist\Java21VisualTutor-Portable-Win64.zip`：免安裝隨身版。

---

## 安裝與執行

- **一般使用者（標準安裝）**：雙擊 `dist\Java21VisualTutor-Setup-Win64.exe`，依精靈安裝至 `%LOCALAPPDATA%\Java21VisualTutor`（免系統管理員權限）。
- **開發者重新封裝**：執行 `Build_Windows_Package.bat` 或 `powershell -NoProfile -ExecutionPolicy Bypass -File packaging\build_windows_package.ps1`。

---

## 未來系統功能開發建議藍圖 (LLM 規劃建議)

### Phase 1（高優先・教學深度升級）
1. **真實 JVM / JDWP 除錯器掛鉤（Hybrid Execution Engine）**：偵測本機 JDK 21 時，透過 Java Debug Interface (`jdi` / `jshell`) 擷取真實的 Stack Frame、物件欄位與多執行緒狀態，讓任意複雜程式（遞迴、多層方法呼叫、泛型與 Lambda）都能精準驅動 Stack/Heap 動畫。
2. **「舊 Java vs. Java 21 現代寫法」左右對照重構器**：一鍵把傳統 POJO、`instanceof` 強制轉型或傳統 `Thread` 轉換成 Java 21 `record` + `sealed` + Pattern Matching `switch` + Virtual Threads，並高亮展示減少了幾行樣板碼。
3. **錯誤診斷白話翻譯官（Compiler Error Translator）**：把 `javac` 艱澀的英文編譯錯誤（如 `cannot find symbol`、`incompatible types`、`NullPointerException`）自動轉譯成新手圖示與修正步驟。

### Phase 2（AI 與智慧化學習強化）
4. **可插拔地端／雲端 LLM 雙模家教（Ollama + Gemini / OpenAI API）**：保留目前 100% 離線快速規則引擎作為預設底座，並增加設定頁讓使用者選填地端 Ollama（如 Qwen2.5-Coder / Gemma）或雲端 API Key，啟用「蘇格拉底式互動追問（不直接給答案，而是引導思考）」與「自訂題目自動批改」。
5. **概念依賴知識圖譜（Knowledge Graph Prerequisite Map）**：將 18 大觀念升級為視覺化技能樹（例如必須先精熟「介面多型」與「Record」才解鎖「Sealed + Pattern Switch」），自動標示「前置觀念缺口」。
6. **智慧錯題本 & 變形題生成（Error-Driven Micro-Drills）**：針對答錯率高的觀念自動生成「填空改錯題（Parsons Problem 積木排程題／找碴題）」，讓新手透過修 Bug 真正吸收觀念。

### Phase 3（進階視覺化與生態整合）
7. **Virtual Threads 併發時間軸視覺化（Loom Concurrency Timeline）**：視覺化呈現「傳統 Platform Thread 阻塞 vs. Java 21 Virtual Thread 自動 Mount/Unmount Carrier Thread」的排程動畫，這正是 Java 21 最具代表性的殺手級教學視覺。
8. **專案級多檔案解析 & IntelliJ / VS Code 外掛連動**：支援匯入整個 Maven/Gradle 小專案或透過本地 HTTP API 直接從 VS Code 右鍵「傳送到 Java21 Visual Tutor 視覺化解析」。
9. **雲端同步與題庫匯入匯出（Anki `.apkg` / JSON 課程包）**：支援將 SM-2 學習卡片匯出至 Anki，並允許老師打包班級專屬 Java 21 範例與隨堂測驗題庫。
