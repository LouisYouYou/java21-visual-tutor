# Java21 Visual Tutor v2.2.0 — 完整安裝與使用教學

本系統同時提供 **Windows 正式 `.msix` 安裝版** 與 **C# Portable 綠色免安裝版**，兩者功能完全一致（零 Python / 零瀏覽器依賴，內建 Windows SQLite 學習記憶庫），請依您的使用情境選擇最適合的版本。

---

## 版本選擇比較

| 項目 | 方案 A：Windows 正式 `.msix` 安裝版 | 方案 B：C# Portable 綠色免安裝版 |
| :--- | :--- | :--- |
| **主要檔案** | `Java21VisualTutorWpf_2.2.0.0_x64.msix` | `Java21VisualTutorWpf_2.2.0_Portable_x64.zip`（內含 `Java21VisualTutorWpf.exe`） |
| **適合對象** | 固定電腦使用、希望整合「開始功能表」、終端機命令列與系統設定移除 | 隨身碟攜帶、學校／公司無系統管理員權限電腦、免安裝即開即用 |
| **開始功能表與別名** | ✅ 自動加入開始功能表，並支援終端機輸入 `java21-tutor` 啟動 | ❌ 直接雙擊 `.exe` 執行 |
| **系統管理員權限** | 首次匯入自簽憑證需確認 1 次 UAC（之後升級免再匯入） | ❌ 完全不需要系統管理員權限 |
| **學習資料庫位置** | `%LOCALAPPDATA%\Java21VisualTutorWpf\data\java21_learning.db` | 程式同層 `data\java21_learning.db`（若目錄唯讀則自動退回 `%LOCALAPPDATA%`） |
| **乾淨移除** | Windows「設定 → 應用程式」或執行 `Uninstall_MSIX.bat`，零殘留 | 直接刪除資料夾即可 |

---

## 系統需求

- **作業系統**：Windows 10（版本 1809 / Build 17763 以上，64 位元）或 Windows 11（64 位元）
- **執行環境**：Windows 內建 `.NET Framework 4.8` 與 `winsqlite3.dll`（無須額外下載任何套件）
- **選配（本機 JDK 實測功能）**：若電腦已安裝 JDK 21（如 Oracle JDK 21 / Eclipse Temurin 21），系統會自動偵測並啟用 `▶ 本機執行 (F5)`；未安裝 JDK 時，所有離線圖視化詳解、流程圖、Stack/Heap 動畫、UML 2.5 與 SQLite 測驗仍可 **100% 正常使用**。

---

## 方案 A：Windows 正式 `.msix` 安裝教學（推薦）

### 方法 1：全自動一鍵安裝（最簡單）
1. 開啟 `dist\` 資料夾，確認內有以下檔案：
   - `Java21VisualTutorWpf_2.2.0.0_x64.msix`
   - `Java21VisualTutorWpf.cer`
   - `Install_MSIX.bat`
   - `Install_MSIX.ps1`
2. 直接雙擊 **`Install_MSIX.bat`**。
3. 若該電腦首次安裝，系統會跳出一次 Windows UAC 權限視窗，請點選 **「是」**（程式只會將公開憑證 `Java21VisualTutorWpf.cer` 匯入本機電腦信任區，安裝本體仍會在您目前登入的使用者帳號下執行）。
4. 看到 **`✅ Java21 Visual Tutor MSIX 安裝完成！`** 後即可關閉視窗。
5. **啟動方式**：
   - 點擊 Windows **「開始功能表」→ 搜尋 `Java21 Visual Tutor`**，或
   - 開啟 PowerShell / CMD / `Win+R`，直接輸入 **`java21-tutor`** 按 Enter 啟動。

### 方法 2：先信任憑證，再雙擊 `.msix` 透過 Windows 圖形安裝介面安裝
若您習慣直接雙擊 `.msix` 檔案看到 Windows 原生「應用程式安裝程式 (App Installer)」視窗：
1. 首次在該電腦安裝前，請先雙擊 **`Trust_MSIX_Certificate.bat`**，並在 UAC 視窗點選 **「是」**（將 `Java21VisualTutorWpf.cer` 匯入「本機電腦 → 受信任的人員」與「受信任的根憑證授權單位」）。
   > ⚠️ **為何需要先執行此步驟？**
   > 因為本測試發行版採用本機自簽憑證簽署；若尚未將 `.cer` 匯入本機電腦信任區就直接雙擊 `.msix`，Windows App Installer 會顯示 **`0x800B010A`**（無法驗證發行者憑證鏈）並停用安裝按鈕。執行完 `Trust_MSIX_Certificate.bat` 後，數位簽章狀態即為 `Valid`，往後所有更新版本（同憑證簽署）皆可直接雙擊 `.msix` 安裝或就地升級！
2. 雙擊 **`Java21VisualTutorWpf_2.2.0.0_x64.msix`**。
3. 在 Windows App Installer 視窗點擊 **「安裝 (Install)」**（若已安裝舊版 `2.0.0.0` / `2.1.0.0`，按鈕會自動顯示 **「更新 (Update)」**，學習紀錄與已收錄範例完整保留）。

### 解除安裝 `.msix` 版本
- **方式一**：雙擊 `dist\Uninstall_MSIX.bat`。
- **方式二**：開啟 Windows **「設定 → 應用程式 → 已安裝的應用程式」**，找到 **Java21 Visual Tutor** → 點擊「解除安裝」。

---

## 方案 B：C# Portable 綠色免安裝版教學

適合沒有管理員權限的電腦教室、辦公室或隨身碟使用：
1. 取得 **`dist\Java21VisualTutorWpf_2.2.0_Portable_x64.zip`**（或直接複製 `dist\Java21VisualTutorWpf.exe`）。
2. 將 `.zip` 解壓縮至任意可寫入資料夾（例如 `D:\Tools\Java21VisualTutor\`）。
3. 直接雙擊 **`Java21VisualTutorWpf.exe`** 即可立即啟動！
4. 您的學習進度、SM-2 記憶曲線、收藏程式碼與筆記會自動儲存在同目錄下的 `data\java21_learning.db`（複製整個資料夾即可將所有學習紀錄一起帶走）。

---

## 快速上手與快捷鍵速查表

| 快捷鍵 / 操作 | 功能說明 |
| :--- | :--- |
| **`Ctrl + Enter`** | 立即進行圖視化解析（深度詳解、流程圖、Stack/Heap 動畫、UML 2.5、隨堂測驗） |
| **`F5`** | 使用本機 JDK 實際編譯並執行程式碼 |
| **`Ctrl + 1` ~ `Ctrl + 5`** | 快速切換 5 大視覺學習分頁（詳解／流程圖／記憶體動畫／UML 2.5／隨堂測驗） |
| **`Ctrl + B`** | 切換 **專注模式**（一鍵收合左側程式碼編輯區，讓大張 UML 與流程圖全寬呈現） |
| **`Ctrl + D`** | 快速切換「視覺化解析室」與「智慧學習儀表板」 |
| **`Ctrl + O`** | 開啟本機 `.java` 原始碼檔案 |
| **`F1`** 或右上角 **`?`** | 開啟內建快捷鍵與操作指引視窗 |
| **`A-` / `A+`** | 即時縮放程式碼編輯器與行號字體大小（11px–20px） |
| **貼上自訂程式 → `⚡ 立即解析`** | 自動依語法與架構歸類為 6 大主題，永久收錄進上方「範例下拉選單」與儀表板知識庫 |
| **`🎲 重新隨機出題`** | 依據目前程式碼結構、變數數值與核心觀念，即時隨機智慧生成全新測驗（非寫死題庫） |
| **點擊編輯區行號或詳解卡片** | 雙向同步追蹤高亮程式碼與逐行說明 |

### 系統匣常駐操作方式
- 按下視窗右上角 **縮小 (`─`)**、**關閉 (`✕`)** 或 `Alt+F4` 時，系統會隱藏視窗並常駐於 **Windows 右下角系統匣（通知區）**，讓您隨時一秒喚回繼續練習。
- **喚回視窗**：單擊或雙擊右下角系統匣咖啡杯圖示（或再次執行程式）。
- **完全結束程式**：在右下角系統匣圖示上按 **滑鼠右鍵 → 選擇「❌ 完全結束程式」**。

---

## 常見問題排解 (FAQ)

1. **雙擊 `.msix` 出現錯誤 `0x800B010A` 怎麼辦？**
   - 請先執行同目錄下的 `Trust_MSIX_Certificate.bat`（或直接執行 `Install_MSIX.bat`），在 UAC 確認視窗點「是」將 `Java21VisualTutorWpf.cer` 匯入本機電腦信任區後，再雙擊 `.msix` 即可正常安裝。
2. **沒有安裝 JDK 可以使用嗎？**
   - 可以！所有核心教學功能（Java 21 深度解析、流程圖、Stack/Heap 動畫、UML 2.5 匯出 SVG、54 題 SQLite 智慧題庫與 SM-2 儀表板）皆為 100% 離線內建引擎，不依賴本機 JDK。
3. **如何改用公司正式 EV / 企業憑證重新簽署 `.msix`？**
   - 在專案根目錄執行：
     ```powershell
     powershell -NoProfile -ExecutionPolicy Bypass -File .\Package_MSIX.ps1 -RebuildApp -PfxPath "C:\path\to\enterprise.pfx" -PfxPassword "your-password" -Publisher "CN=YourOrganization"
     ```
