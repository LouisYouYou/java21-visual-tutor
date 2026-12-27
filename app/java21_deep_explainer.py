"""Deep Pedagogical Java SE 21 Line-by-Line & Segment-Level Explanation Engine.

Eliminates shallow generic fallbacks by performing rich syntactic & domain-aware
decomposition (modifiers, types, fields, constructors, methods, Swing/AWT/JDK APIs,
JVM Stack/Heap lifecycle, and block-level architectural narrative analysis).
"""
from __future__ import annotations

import re
from typing import Any

# ---------------------------------------------------------------------------
# 1. Domain Knowledge Dictionaries (Java SE 21 + Core JDK + Swing/AWT GUI)
# ---------------------------------------------------------------------------

MODIFIER_EXPLAIN: dict[str, tuple[str, str]] = {
    "public": ("公開存取權限", "任何套件與類別都可以存取或呼叫"),
    "private": ("私有封裝權限", "僅限目前這個類別內部讀取或修改，落實物件導向「封裝保護」原則"),
    "protected": ("受保護權限", "允許同套件類別與繼承的子類別存取"),
    "static": ("靜態類別成員", "屬於類別本身而非單一物件實體，不需 new 即可透過類別名稱直接使用，且全體共用同一份"),
    "final": ("不可變／最終限定", "套用於變數代表指派後不可重新指向其他值；套用於類別／方法代表不可被繼承或覆寫"),
    "abstract": ("抽象宣告", "只定義規格骨架而未提供完整實作，必須交由子類別補齊"),
    "sealed": ("Java 21 密封修飾詞", "嚴格限定只允許 permits 列出的子型別繼承，讓編譯期模式比對更安全"),
    "non-sealed": ("Java 21 解除密封", "允許此子類別重新開放給其他類別自由繼承"),
    "synchronized": ("執行緒同步鎖", "同一時間僅允許一個執行緒進入執行，避免多執行緒競態條件（Race Condition）"),
    "volatile": ("記憶體可見性保證", "確保多執行緒讀取此欄位時直接同步主記憶體最新值"),
    "transient": ("序列化略過標記", "物件進行序列化保存時不寫入此敏感或暫存欄位"),
    "default": ("介面預設方法", "允許介面提供預設實作內容，實作類別可直接沿用或覆寫"),
}

TYPE_KNOWLEDGE: dict[str, tuple[str, str]] = {
    # Primitives
    "int": ("32 位元整數基本型別", "直接存放整數數值於記憶體（範圍約 ±21 億），預設值為 0"),
    "long": ("64 位元長整數基本型別", "存放超大整數（如時間戳記、流水號、serialVersionUID），預設值為 0L"),
    "double": ("64 位元倍精度浮點數", "存放帶小數點的數值（如金額率、半徑、面積），預設值為 0.0"),
    "float": ("32 位元單精度浮點數", "存放較省記憶體的小數數值，字面常數需加 f 後綴"),
    "boolean": ("布林真假基本型別", "僅能存放 true 或 false，用來控制條件分支與狀態開關，預設值為 false"),
    "char": ("16 位元單一字元型別", "存放單一個 Unicode 字元（以單引號表示），預設值為 '\\u0000'"),
    "byte": ("8 位元位元組整數", "常於檔案 I/O、網路串流或影像位元組陣列使用（-128 ~ 127）"),
    "short": ("16 位元短整數", "較少見的省記憶體整數型別（-32768 ~ 32767）"),
    "var": ("區域變數型別推斷", "由編譯器依右側初值自動推斷強靜態型別，減少重複書寫冗長型別名稱"),
    "void": ("無回傳值宣告", "表示此方法執行完動作後不需要回傳任何資料給呼叫端"),
    # Core JDK types
    "String": ("不可變字串物件", "存放文字資料的參考型別；每次串接都會產生新字串物件，比較內容應使用 .equals()"),
    "StringBuilder": ("可變字串緩衝器", "適合在迴圈內高效率拼接大量文字，避免產生過多暫時性 String 物件"),
    "Object": ("Java 所有類別的頂層父類", "任何參考型別都直接或間接繼承自 Object"),
    "List": ("有序集合介面", "可存放多筆依序排列且允許重複的元素，在 Java 21 亦實作 SequencedCollection"),
    "ArrayList": ("動態陣列清單", "底層以可擴容陣列實作的有序集合，查詢速度快、尾端新增效率高"),
    "LinkedList": ("雙向鏈結串列", "適合頻繁於頭尾插入與刪除元素的有序集合"),
    "Map": ("鍵值對映射介面", "透過唯一 Key 快速查表取得對應 Value"),
    "HashMap": ("雜湊鍵值對容器", "平均 O(1) 常數時間完成新增與查詢的常用字典結構"),
    "Set": ("不重複集合介面", "自動剔除重複元素的數學集合容器"),
    "HashSet": ("雜湊不重複集合", "高效率檢查元素是否已存在的不重複集合"),
    "Optional": ("防空指標容器", "明確表達「值可能不存在」，迫使呼叫端安全處理空值以避開 NullPointerException"),
    "Stream": ("宣告式資料處理管線", "透過 filter / map / collect 串聯資料轉換，不修改原始集合"),
    "Scanner": ("輸入串流解析器", "常用於讀取鍵盤（System.in）或文字檔的使用者輸入"),
    "Thread": ("執行緒控制物件", "代表一條可平行執行的程式軌跡；Java 21 支援輕量級 Virtual Thread"),
    "ExecutorService": ("執行緒池排程管理器", "統一管理非同步任務派發與關閉，搭配 try-with-resources 可自動回收資源"),
    "Runnable": ("無回傳值任務介面", "僅含一個 run() 方法的函式式介面，用來封裝要交給執行緒執行的工作內容"),
    "Exception": ("受檢例外父類別", "代表程式執行期間可能發生且應妥善處理的異常狀況"),
    "IOException": ("輸入輸出例外", "讀寫檔案或網路傳輸失敗時拋出的例外類型"),
    "Path": ("現代檔案路徑物件", "Java NIO.2 表示系統檔案或資料夾路徑的不可變物件"),
    "LocalDate": ("不可變日期物件", "表示不含時區的年-月-日日期，執行緒安全且易於加減運算"),
    # Swing / AWT Desktop GUI types
    "JFrame": ("Swing 頂層桌面視窗", "具備標題列、最小化／最大化／關閉按鈕與內容區域的標準視窗框架"),
    "JPanel": ("Swing 輕量級面板容器", "桌面視窗內用來承載與排版按鈕、標籤、輸入框等 UI 元件的畫布容器"),
    "JDialog": ("Swing 對話框視窗", "附屬於主視窗的彈出式互動對話方塊"),
    "JButton": ("Swing 可點擊按鈕元件", "供使用者點擊觸發 ActionListener 事件的互動按鈕"),
    "JLabel": ("Swing 靜態文字／圖片標籤", "在畫面上顯示說明文字、標題或圖示的不可編輯元件"),
    "JTextField": ("Swing 單行文字輸入框", "讓使用者輸入帳號、姓名、數值等單行文字的表單欄位"),
    "JPasswordField": ("Swing 密碼遮罩輸入框", "輸入時自動以星號或圓點遮蔽字元的密碼欄位"),
    "JTextArea": ("Swing 多行文字區域", "供顯示或輸入多行長文本的編輯區，常搭配 JScrollPane 加上捲軸"),
    "JScrollPane": ("Swing 捲動視窗容器", "為過大的表格或文字區自動提供垂直與水平捲軸"),
    "JTable": ("Swing 二維資料表格元件", "以列與欄呈現結構化清單資料的介面元件"),
    "JComboBox": ("Swing 下拉式選單元件", "讓使用者從多個預設選項中挑選一項"),
    "JCheckBox": ("Swing 核取方塊元件", "提供勾選／取消勾選的布林多選開關"),
    "JRadioButton": ("Swing 單選圓鈕元件", "搭配 ButtonGroup 實現多選一互斥選項"),
    "JMenuBar": ("Swing 頂部選單列", "擺放於視窗最上方的下拉功能表主列（如檔案、編輯、說明）"),
    "JMenu": ("Swing 下拉功能表群組", "選單列中可展開顯示多個 JMenuItem 的分類項目"),
    "JMenuItem": ("Swing 選單動作項目", "下拉選單內點擊後可觸發指令的單一選項"),
    "JOptionPane": ("Swing 標準彈跳訊息工具", "快速顯示提示視窗、確認對話框或輸入對話框的工具類別"),
    "EmptyBorder": ("空白內邊距邊框", "為面板四周留出上下左右透明留白空間（單位為像素），讓畫面不緊貼視窗邊緣"),
    "BorderLayout": ("東西南北中五區版面配置", "將容器分為 NORTH / SOUTH / EAST / WEST / CENTER 五大區域自動延展"),
    "FlowLayout": ("流動式水平排列配置", "將元件像文字一樣由左至右依序排開，空間不足時自動換行"),
    "GridLayout": ("等分格狀版面配置", "將容器切割成固定列數與欄數的等大格子（常見於計算機按鍵）"),
    "Color": ("AWT 色彩物件", "定義元件的背景色、文字前景色或繪圖顏色"),
    "Font": ("AWT 字型樣式物件", "控制介面文字的字體名稱、粗細樣式與字級大小"),
    "EventQueue": ("AWT/Swing 事件派發佇列", "負責管理所有桌面滑鼠、鍵盤與畫面重繪事件，確保 UI 操作在單一 EDT 執行緒安全執行"),
    "ActionListener": ("動作事件監聽介面", "當按鈕被點擊或文字框按下 Enter 時，系統會回呼其 actionPerformed() 方法"),
    "ActionEvent": ("動作事件封包物件", "封裝觸發事件的來源元件、時間戳記與指令名稱"),
}

# Known standard & Swing methods: name -> (summary, under_the_hood, analogy)
API_METHOD_KNOWLEDGE: dict[str, tuple[str, str, str]] = {
    "setDefaultCloseOperation": (
        "設定使用者按下視窗右上角「✕ 關閉按鈕」時的行為（例如 `JFrame.EXIT_ON_CLOSE` 代表直接結束整個 Java 程式，避免視窗關了但背景程序仍在佔用記憶體）。",
        "預設情況下 `JFrame` 按關閉只會隱藏視窗（`HIDE_ON_CLOSE`）而不會終止 JVM，因此桌面主視窗通常必須明確呼叫此設定。",
        "就像設定店面打烊鎖門時要同步關閉總電源，而不是只拉下鐵門卻讓機器空轉。",
    ),
    "setBounds": (
        "一次設定視窗或 UI 元件在螢幕／父容器中的「位置與尺寸」：4 個數字參數依序代表 `(x 左距, y 上距, width 寬度, height 高度)`（單位：像素 px）。",
        "直接指定絕對座標與寬高；對頂層 `JFrame` 而言 `(x, y)` 是相對電腦螢幕左上角的座標，對子元件則是相對父容器面板的座標。",
        "就像拿尺在畫紙上量好起點座標 (x, y)，再框出寬度與高度的矩形範圍。",
    ),
    "setSize": (
        "設定視窗或元件的寬度與高度（單位：像素）。",
        "只改變尺寸而不更動位置，常與 `setLocationRelativeTo(null)` 搭配讓視窗置中顯示。",
        "就像決定相框要買幾吋大小。",
    ),
    "setLocationRelativeTo": (
        "設定視窗出現時的相對定位點；傳入 `null` 代表自動顯示在電腦螢幕正中央。",
        "Swing 會自動讀取目前螢幕解析度並計算置中座標，比寫死固定 (x, y) 更適應不同大小螢幕。",
        "就像把掛畫精準對齊整面牆壁的正中間。",
    ),
    "setTitle": (
        "設定視窗最上方標題列顯示的文字名稱。",
        "更新原生作業系統視窗外框的標題字串。",
        "就像幫商店掛上醒目的招牌文字。",
    ),
    "setBorder": (
        "為這個 Swing 面板加上邊框或內邊距留白（例如 `new EmptyBorder(5, 5, 5, 5)` 代表上、左、下、右各留 5 像素的呼吸空間）。",
        "邊框物件會參與元件的 Insets（內縮距離）計算與重繪流程，讓內部元件不會緊貼邊緣。",
        "就像幫海報加上一圈留白畫框，讓內容看起來更俐落舒爽。",
    ),
    "setContentPane": (
        "將自訂建立好的面板容器指定為 `JFrame` 視窗的「主要內容畫布」，之後所有按鈕與文字框都會擺放在這層畫布上。",
        "`JFrame` 內部採分層架構（RootPane → LayeredPane → ContentPane），替換 ContentPane 後視窗重繪就會以這個新面板為根節點。",
        "就像把準備好的標準白板正式裝進會議室的牆面框架裡。",
    ),
    "setLayout": (
        "設定容器的「版面配置管理員（LayoutManager）」：決定放入的元件要自動排版（如 `BorderLayout`、`FlowLayout`）或傳入 `null` 採用絕對座標自由擺放。",
        "傳入 `null`（Absolute Layout）時，每個放進來的子元件都必須自己呼叫 `setBounds(...)` 指定位置與大小，否則尺寸為 0 會看不見！",
        "就像決定房間要照固定格子擺家具，還是拿尺自由決定每張桌椅的精確座標。",
    ),
    "setVisible": (
        "控制視窗或元件是否顯示在螢幕上（`true` 為立刻顯示並繪製，`false` 為隱藏）。",
        "對 `JFrame` 首次呼叫 `setVisible(true)` 時，AWT 會向作業系統申請原生視窗句柄並啟動畫面繪製與事件派發迴圈。",
        "就像拉開舞台布幕，讓剛佈置好的畫面正式呈現在使用者眼前。",
    ),
    "setText": (
        "動態更新 UI 元件（如標籤 `JLabel`、輸入框 `JTextField` 或按鈕 `JButton`）上顯示的文字內容。",
        "呼叫後 Swing 會標記該元件為 dirty 並排程於 EDT 重繪該區域畫面。",
        "就像把告示牌上的舊字擦掉，換上最新訊息。",
    ),
    "getText": (
        "讀取使用者目前在輸入框或標籤中顯示的字串內容。",
        "回傳 `String` 物件；若需要參與數學運算，通常需再透過 `Integer.parseInt(...)` 或 `Double.parseDouble(...)` 轉型。",
        "就像把顧客填好的表單欄位文字抄寫下來處理。",
    ),
    "setFont": (
        "套用新的字型樣式（字體名稱、粗體/斜體、字級大小）到這個 UI 元件上。",
        "傳入 `new Font(字體, 樣式, 大小)` 後會觸發版面重算與重繪。",
        "就像幫標題換上更醒目的粗體大字。",
    ),
    "setBackground": (
        "設定元件的背景填充色彩。",
        "若為 `JLabel` 等預設透明元件，通常還需搭配 `setOpaque(true)` 才會顯示背景色。",
        "就像幫卡片漆上底色。",
    ),
    "setForeground": (
        "設定元件的前景文字或線條顏色。",
        "只影響文字與前景繪製，不改變背景填色。",
        "就像挑選要在白板上書寫的麥克筆顏色。",
    ),
    "addActionListener": (
        "幫按鈕或選單「綁定點擊事件監聽器」：每當使用者點擊這個元件時，就會自動觸發括號內的程式邏輯。",
        "採用物件導向「觀察者模式（Observer Pattern）」，將監聽器註冊到元件內部清單中，點擊時由 EDT 執行緒回呼 `actionPerformed()`。",
        "就像幫門鈴接上響鈴線路：平常待機不做事，有人按下按鈕就立刻觸發對應動作。",
    ),
    "invokeLater": (
        "將建立或更新視窗畫面的工作排入 Swing 的 **事件派發執行緒（EDT, Event Dispatch Thread）** 佇列中依序安全執行。",
        "Swing 並非執行緒安全（Not Thread-Safe）！在 `main()` 裡直接操作 UI 可能造成畫面凍結或競態當機，因此官方標準規定要用 `EventQueue.invokeLater(...)` 交給 EDT 執行。",
        "就像把顧客的點菜單統一放進廚房出餐排隊架，由專職主廚（EDT）按順序處理，避免多位廚師同時搶同一口鍋子。",
    ),
    "printStackTrace": (
        "將捕捉到的例外錯誤名稱、原因訊息與完整的「方法呼叫堆疊追蹤（含出錯檔名與行號）」印出至錯誤輸出視窗，方便除錯定位。",
        "會走訪 JVM 紀錄的 StackTraceElement 陣列輸出至 `System.err`，開發期非常實用；正式上線系統通常會改用 Logger 記錄。",
        "就像事故發生後把飛機黑盒子的完整飛行紀錄印出來查明原因。",
    ),
    "showMessageDialog": (
        "彈出一個標準 Windows 提示訊息視窗告知使用者訊息，使用者按下「確定」後才會繼續。",
        "`JOptionPane.showMessageDialog` 是模態（Modal）對話框，顯示期間會暫停原視窗互動等待確認。",
        "就像跳出一張醒目的便利貼通知你最新狀態。",
    ),
    "pack": (
        "依據內部元件的最佳尺寸與版面配置，自動收縮並調整視窗到剛剛好合身的大小。",
        "會觸發所有子元件計算 `getPreferredSize()` 並重新排版，比寫死固定像素更能適應不同系統字體縮放。",
        "就像依照禮物大小自動挑選最合身的包裝盒。",
    ),
    "dispose": (
        "關閉此視窗並釋放它佔用的作業系統原生圖形資源。",
        "若所有視窗皆已 dispose 且無其他非背景執行緒，JVM 也會隨之正常結束。",
        "就像歸還租借的會議室並清空桌面資源。",
    ),
}

IMPORT_PACKAGE_DESCRIPTIONS: list[tuple[str, str]] = [
    ("javax.swing.border", "Swing 邊框樣式工具（如 EmptyBorder 留白邊框、LineBorder 外框線）"),
    ("javax.swing", "Java Swing 桌面視窗 GUI 元件庫（提供 JFrame、JPanel、JButton、JLabel、JTextField 等視覺元件）"),
    ("java.awt.event", "AWT/Swing 事件監聽套件（處理按鈕點擊 ActionListener、滑鼠與鍵盤互動事件）"),
    ("java.awt", "Java 抽象視窗工具包（提供 EventQueue 事件排程、版面配置 Layout、Color 色彩與 Font 字型）"),
    ("java.util.concurrent", "Java 併發與多執行緒工具庫（提供 ExecutorService、Future、Java 21 虛擬執行緒排程）"),
    ("java.util.stream", "Java Stream 串流收集器與函式式管線工具"),
    ("java.util", "Java 核心工具與集合框架（提供 List、ArrayList、Map、HashMap、Optional、Scanner 等）"),
    ("java.nio", "Java 現代非阻塞檔案與路徑處理庫（Path、Files）"),
    ("java.io", "Java 基礎輸入輸出串流與檔案讀寫庫"),
    ("java.time", "Java 現代日期與時間 API（LocalDate、LocalDateTime、Duration）"),
    ("java.sql", "Java JDBC 關聯式資料庫連線與查詢介面"),
]


def _describe_type(raw_type: str) -> tuple[str, str]:
    """Return (short_role, detail) for any Java type including generics and arrays."""
    clean_t = raw_type.strip()
    is_array = clean_t.endswith("[]")
    base = re.sub(r"<.*>", "", clean_t).replace("[]", "").strip()
    if "." in base:
        base = base.split(".")[-1]

    if base in TYPE_KNOWLEDGE:
        role, desc = TYPE_KNOWLEDGE[base]
        if is_array:
            return (f"{role}陣列", f"存放多個 `{base}` 元素的固定長度陣列容器；每個元素為{role}。")
        if "<" in clean_t:
            inner = clean_t[clean_t.find("<") + 1 : clean_t.rfind(">")]
            return (f"泛型{role}", f"{desc}；角括號 `<{inner}>` 在編譯期鎖定內部只能存放 `{inner}` 型別資料以確保型別安全。")
        return (role, desc)

    if is_array:
        return (f"自訂 `{base}` 物件陣列", f"可存放多筆 `{base}` 物件參考的固定長度陣列，配置於 Heap 堆積記憶體。")
    return (f"自訂類別／參考型別 `{base}`", f"指向 `{base}` 類別（或介面／Record）物件實體的參考型別變數，實際物件本體將存放在 Heap 堆積記憶體。")


def _describe_modifiers(mods: list[str]) -> list[dict[str, str]]:
    items: list[dict[str, str]] = []
    for m in mods:
        if m in MODIFIER_EXPLAIN:
            role, desc = MODIFIER_EXPLAIN[m]
            items.append({"token": m, "role": role, "detail": desc})
    return items


def _describe_import_target(imp: str) -> str:
    for prefix, desc in IMPORT_PACKAGE_DESCRIPTIONS:
        if imp.startswith(prefix):
            cls = imp.split(".")[-1]
            if cls == "*":
                return f"匯入 `{prefix}` 套件底下全部公開類別——{desc}。"
            if cls in TYPE_KNOWLEDGE:
                role, detail = TYPE_KNOWLEDGE[cls]
                return f"匯入 `{imp}`（**{cls}** = {role}）：{detail}（隸屬{desc}）。"
            return f"匯入 `{imp}`（來自{desc}），讓下方程式碼可直接用短名稱 `{cls}` 而不用每次寫完整套件路徑。"
    cls = imp.split(".")[-1]
    return f"匯入外部類別 `{imp}`，讓目前檔案可以直接呼叫 `{cls}` 提供的功能，無須重複書寫完整套件前綴。"


def _infer_camel_verb_hint(method_name: str, receiver: str, args: str) -> tuple[str, str]:
    """Generate an insightful explanation for any unknown method name based on Java naming conventions."""
    target_desc = f"物件 `{receiver}`" if receiver else "目前物件自身（`this`）"
    arg_desc = f"並傳入參數 `{args}`" if args else "（無須傳入參數）"

    if method_name.startswith("set") and len(method_name) > 3:
        prop = method_name[3:]
        return (
            f"呼叫{target_desc}的設定器（Setter）`{method_name}({args})`：將 `{prop}` 屬性更新為 `{args or '指定值'}`。",
            "Java 遵循 JavaBeans 封裝規範，透過 `setXxx(...)` 方法控制屬性寫入，而非直接暴露內部欄位。",
        )
    if method_name.startswith("get") and len(method_name) > 3:
        prop = method_name[3:]
        return (
            f"呼叫{target_desc}的讀取器（Getter）`{method_name}({args})`：取出其內部保存的 `{prop}` 屬性資料。",
            "透過 `getXxx()` 安全讀取封裝欄位內容，不破壞物件內部狀態。",
        )
    if method_name.startswith(("is", "has", "can")) and len(method_name) > 3:
        return (
            f"呼叫{target_desc}的布林狀態檢查方法 `{method_name}({args})`：判斷特定條件是否成立並回傳 `true` 或 `false`。",
            "這類命名慣例專用於條件查詢，讓 `if` 判斷讀起來像英文自然語句。",
        )
    if method_name.startswith(("add", "put", "append", "insert", "register")):
        return (
            f"呼叫{target_desc}的新增方法 `{method_name}({args})`：將 `{args or '新項目'}` 加入容器、清單或元件階層中。",
            "會直接更新 Heap 中該容器／面板的內部集合結構。",
        )
    if method_name.startswith(("remove", "delete", "clear", "reset")):
        return (
            f"呼叫{target_desc}的移除／重設方法 `{method_name}({args})`：清除或移除指定項目，更新物件內部狀態。",
            "執行後目標容器內的對應元素參考將被移出，若不再被其他變數引用，JVM 垃圾回收器（GC）會自動回收其記憶體。",
        )
    if method_name.startswith(("init", "setup", "create", "build", "make", "load")):
        return (
            f"呼叫{target_desc}的初始化／建構輔助方法 `{method_name}({args})`：集中準備所需物件、資料或介面設定。",
            "把初始化邏輯抽成獨立方法能讓建構子與主流程更整潔易讀。",
        )
    if method_name.startswith(("save", "write", "store", "export", "send", "post")):
        return (
            f"呼叫{target_desc}的寫入／輸出方法 `{method_name}({args})`：將資料持久化保存或送出至外部目標。",
            "I/O 與保存動作通常建議放在例外處理保護區內以確保資料完整。",
        )
    if method_name.startswith(("on", "handle", "process")):
        return (
            f"呼叫事件／流程處理方法 `{method_name}({args})`：回應使用者操作或特定業務邏輯事件。",
            "事件驅動程式將動作切分為獨立處理函式，便於維護與重用。",
        )
    return (
        f"對{target_desc}呼叫方法 `{method_name}({args})`{arg_desc}，委派該方法執行封裝好的專屬任務。",
        "呼叫方法時 JVM 會在 Stack 堆疊頂端建立新的方法幀（Stack Frame）執行內容，結束後自動彈出回到下一行。",
    )


def _describe_expression(expr: str) -> str:
    """Explain the right-hand side expression of an assignment or variable initialization."""
    s = expr.strip()
    m_new = re.match(r"^new\s+([\w.<>]+)\s*\((.*)\)$", s)
    if m_new:
        cls = re.sub(r"<.*>", "", m_new.group(1)).split(".")[-1]
        args = m_new.group(2).strip()
        role, detail = _describe_type(cls)
        arg_note = f"，並傳入建構參數 `({args})`" if args else "（呼叫無參數預設建構子）"
        return f"透過 `new {cls}(...)` 在 Heap 堆積區打造一個全新的 **{cls}**（{role}）實體{arg_note}。"
    if s == "null":
        return "指定為 `null`（空參考），表示目前尚未指向任何 Heap 物件實體。"
    if s in ("true", "false"):
        return f"指定布林常數 `{s}`（{'真／開啟' if s == 'true' else '假／關閉'}）。"
    if re.match(r'^"[^"]*"$', s):
        return f"指定字串字面常數 `{s}`（存放於 JVM 字串常數池 String Pool）。"
    if re.match(r"^-?\d+[lL]?$", s):
        return f"指定整數常數 `{s}`。"
    if re.match(r"^-?\d+\.\d+[fFdD]?$", s):
        return f"指定浮點小數常數 `{s}`。"
    if ".stream()" in s:
        return f"透過 `{s}` 建立 Java Stream 串流管線對集合資料進行宣告式過濾與轉換。"
    if re.match(r"^List\.of\(", s):
        return f"透過 Java 現代工廠方法 `{s}` 建立一個內容固定、不可修改的清單物件。"
    return f"計算表達式 `{s}` 的執行結果並指派給左側目標。"


# Regex patterns for deep statement parsing
RE_PACKAGE = re.compile(r"^\s*package\s+([\w.]+)\s*;")
RE_IMPORT = re.compile(r"^\s*import\s+(static\s+)?([\w.*]+)\s*;")
RE_ANNOTATION = re.compile(r"^\s*@(\w+)(?:\((.*)\))?\s*$")
RE_RECORD = re.compile(
    r"^\s*((?:(?:public|private|protected|static|final)\s+)*)record\s+(\w+)\s*\(([^)]*)\)(?:\s+implements\s+([^{]+))?"
)
RE_CLASS = re.compile(
    r"^\s*((?:(?:public|private|protected|abstract|final|static|sealed|non-sealed)\s+)*)(class|interface|enum)\s+(\w+)(?:<[^>]+>)?(?:\s+extends\s+([\w.<>,\s]+?))?(?:\s+implements\s+([\w.<>,\s]+?))?(?:\s+permits\s+([\w.<>,\s]+?))?\s*(?:\{.*)?$"
)
RE_CTOR = re.compile(
    r"^\s*((?:(?:public|private|protected)\s+)*)(\w+)\s*\(([^)]*)\)\s*(?:throws\s+([\w,\s]+))?\s*\{?\s*$"
)
RE_METHOD = re.compile(
    r"^\s*((?:(?:public|private|protected|static|final|synchronized|abstract|default)\s+)*)([\w<>\[\]?.,]+)\s+(\w+)\s*\(([^)]*)\)\s*(?:throws\s+([\w,\s]+))?\s*\{?\s*$"
)
RE_FIELD_OR_LOCAL_NO_INIT = re.compile(
    r"^\s*((?:(?:public|private|protected|static|final|volatile|transient)\s+)*)([\w<>\[\]., ?]+?)\s+(\w+)\s*;$"
)
RE_FIELD_OR_LOCAL_INIT = re.compile(
    r"^\s*((?:(?:public|private|protected|static|final|volatile|transient)\s+)*)(var|[\w<>\[\]., ?]+?)\s+(\w+)\s*=\s*(.+);$"
)
RE_FOR = re.compile(r"^\s*for\s*\(([^;]*);([^;]*);([^)]*)\)")
RE_FOREACH = re.compile(r"^\s*for\s*\(\s*([\w<>\[\]?]+)\s+(\w+)\s*:\s*([^)]+)\)")
RE_WHILE = re.compile(r"^\s*while\s*\((.+)\)")
RE_IF = re.compile(r"^\s*(else\s+)?if\s*\((.+)\)")
RE_ELSE = re.compile(r"^\s*\}?\s*else\s*\{?\s*$")
RE_SWITCH = re.compile(r"^\s*(?:return\s+)?(?:[\w<>]+\s+\w+\s*=\s*)?switch\s*\((.+)\)")
RE_CASE = re.compile(r"^\s*(case\s+.+?|default)\s*(->|:)(.*)$")
RE_TRY = re.compile(r"^\s*try\s*(\([^)]*\))?\s*\{?\s*$")
RE_CATCH = re.compile(r"^\s*\}?\s*catch\s*\(([^)]+)\)")
RE_FINALLY = re.compile(r"^\s*\}?\s*finally\s*\{?\s*$")
RE_RETURN = re.compile(r"^\s*return\b(.*?);?\s*$")
RE_CONCAT_CONT = re.compile(r"^\s*\+\s*(.+?);?\s*$")
RE_THROW = re.compile(r"^\s*throw\s+(.+);")
RE_PRINT = re.compile(r"System\.out\.(println|print|printf)\s*\((.*)\)\s*;")
RE_SUPER_THIS = re.compile(r"^\s*(super|this)\s*\((.*)\)\s*;")
RE_ASSIGN = re.compile(r"^\s*([\w.\[\]]+)\s*(=|\+=|-=|\*=|/=)\s*(.+);$")
RE_INC_DEC = re.compile(r"^\s*(\w+)\s*(\+\+|--)\s*;$")
RE_ANON_CALL = re.compile(r"^\s*(?:([\w.]+)\.)?(\w+)\s*\(\s*new\s+(\w+)\s*\(([^)]*)\)\s*\{")
RE_LAMBDA_CALL = re.compile(r"^\s*(?:([\w.]+)\.)?(\w+)\s*\(\s*([^)]*?->)\s*\{")
RE_METHOD_CALL = re.compile(r"^\s*(?:([\w.()]+)\.)?(\w+)\s*\((.*)\)\s*;$")
RE_STREAM_STAGE = re.compile(r"^\s*\.(filter|map|flatMap|sorted|distinct|limit|forEach|toList|collect|reduce|count)\s*\((.*)\)\s*;?$")

JAVA_KEYWORDS_NOT_TYPES = {
    "return", "throw", "package", "import", "else", "try", "catch", "finally",
    "case", "default", "break", "continue", "do", "new", "assert", "yield",
}


def line_opens_block(clean: str, line_no: int, all_lines: list[str]) -> bool:
    """Return True if line has '{' OR follows Allman style with '{' on the next non-empty line."""
    if clean.rstrip().endswith(";"):
        return False
    if "{" in clean:
        return True
    for nxt in all_lines[line_no:]:
        s = re.sub(r"//.*", "", nxt).strip()
        if not s:
            continue
        return s.startswith("{")
    return False


def explain_line_deep(
    line_no: int,
    raw: str,
    clean: str,
    *,
    enclosing_class: str | None,
    in_member_scope: bool,
    all_lines: list[str],
) -> dict[str, Any]:
    """Produce a deep, multi-layered pedagogical explanation for ANY Java SE 21 line."""
    cat = "statement"
    cid = "variables_types"
    explain = ""
    under_the_hood = ""
    analogy = ""
    syntax_breakdown: list[dict[str, str]] = []
    fc_spec: dict[str, Any] | None = None

    # 1. package
    m_pkg = RE_PACKAGE.match(clean)
    if m_pkg:
        pkg = m_pkg.group(1)
        cat, cid = "package", "oop_classes"
        explain = f"宣告這個 Java 原始檔隸屬於套件（命名空間資料夾）`{pkg}`。所有同套件下的類別彼此可以直接存取預設與 `protected` 成員，也能防止與其他專案的同名類別發生衝突。"
        under_the_hood = "編譯器會將 `.class` 位元組碼對應放置於與套件同名的目錄結構下，JVM 的 ClassLoader 會以完整類別名稱（FQCN）載入。"
        analogy = "就像幫檔案歸檔進專屬編號的資料夾，不同資料夾裡就算檔名相同也不會搞混。"
        syntax_breakdown = [
            {"token": "package", "role": "套件關鍵字", "detail": "宣告檔案所屬的命名空間，必須放在檔案有效程式碼第一行"},
            {"token": pkg, "role": "套件路徑名稱", "detail": "以小數點分隔的階層式名稱，對應實際資料夾層級"},
        ]

    # 2. import
    elif RE_IMPORT.match(clean):
        mi = RE_IMPORT.match(clean)
        assert mi is not None
        is_static = bool(mi.group(1))
        imp = mi.group(2)
        cat = "import"
        cid = "oop_classes" if ("swing" in imp or "awt" in imp) else "collections"
        explain = _describe_import_target(imp)
        if is_static:
            explain = f"靜態匯入 `{imp}`，讓你不需寫類別前綴就能直接使用其中的靜態方法或常數。"
        under_the_hood = "`import` 只影響編譯期的名稱解析，不會增加程式啟動記憶體負擔，也不會把整個函式庫複製進你的程式。"
        analogy = "就像開工前先把工具箱裡會用到的專業工具清單列出來，待會一叫名字就能直接拿到手。"
        syntax_breakdown = [
            {"token": "import" + (" static" if is_static else ""), "role": "匯入指令", "detail": "告訴編譯器去哪個套件尋找類別名稱"},
            {"token": imp, "role": "目標類別／套件", "detail": "結尾為 `*` 代表匯入整個套件下的公開類別，否則匯入單一指定類別"},
        ]

    # 3. Annotation (@Override etc.)
    elif RE_ANNOTATION.match(clean):
        ma = RE_ANNOTATION.match(clean)
        assert ma is not None
        ann = ma.group(1)
        cat, cid = "annotation", "oop_inheritance"
        if ann == "Override":
            explain = "【覆寫標註 `@Override`】向編譯器宣告：「緊接在下方的方法是要覆寫父類別或介面的同名方法」。如果不小心把方法名稱或參數拼錯，編譯器會立刻報錯提醒你！"
            under_the_hood = "屬於編譯期安全檢查標註（RetentionPolicy.SOURCE），不會拖慢執行期效能，但能大幅預防難以察覺的多型覆寫失誤。"
            analogy = "就像在改寫合約條款前貼上「修訂既有條文」標籤，法務（編譯器）會幫你核對編號有沒有對錯。"
        elif ann == "SuppressWarnings":
            explain = f"【抑制警告標註 `@SuppressWarnings({ma.group(2) or ''})`】告知編譯器開發者已確認下方程式碼安全，暫時隱藏指定的編譯警告訊息。"
            under_the_hood = "僅影響編譯器警告輸出，不改變執行期行為。"
            analogy = "就像按下儀表板上的「我知道了，暫時靜音此提醒」按鈕。"
        else:
            explain = f"【Java 標註 `@{ann}`】為下方程式元素附加結構化中繼資料（Metadata），供編譯器、框架或工具讀取並自動啟用特定檢查或功能。"
            under_the_hood = "標註可在編譯期或執行期（透過反射 Reflection）被框架解讀。"
            analogy = "就像貼在包裹上的條碼貼紙，掃描後系統就知道要怎麼特別處理它。"
        syntax_breakdown = [{"token": f"@{ann}", "role": "Java Annotation 標註", "detail": "修飾緊接在後的類別、欄位或方法"}]

    # 4. Java 21 record
    elif RE_RECORD.match(clean):
        mr = RE_RECORD.match(clean)
        assert mr is not None
        mods = mr.group(1).split()
        rname, fields, impls = mr.group(2), mr.group(3).strip(), (mr.group(4) or "").strip()
        cat, cid = "record", "java21_record"
        explain = (
            f"【Java 21 Record 不可變資料載體】一行宣告資料類別 `{rname}`，內部包含欄位 `({fields})`"
            + (f"，並實作介面 `{impls}`" if impls else "")
            + "。編譯器會自動幫你生成私有 final 欄位、全參數建構子、無 `get` 前綴的存取方法、`equals()`、`hashCode()` 與 `toString()`！"
        )
        under_the_hood = "Record 類別隱含為 `final` 且繼承自 `java.lang.Record`，所有欄位不可事後修改，天生具備執行緒安全特性，並支援 Java 21 Record Pattern 解構。"
        analogy = "就像一張印好固定欄位的正式證件：簽發後資料內容不可塗改，需要改資料就重新印製一張新證件。"
        syntax_breakdown = _describe_modifiers(mods) + [
            {"token": "record", "role": "Java 21 關鍵字", "detail": "宣告精簡的不可變資料載體類別"},
            {"token": rname, "role": "Record 名稱", "detail": "此資料型別的名稱"},
            {"token": f"({fields})", "role": "狀態元件清單", "detail": "編譯器將據此自動產生欄位與存取方法"},
        ]
        fc_spec = {"kind": "type", "label": f"定義 Record {rname}", "sublabel": fields}

    # 5. class / interface / enum
    elif RE_CLASS.match(clean):
        mc = RE_CLASS.match(clean)
        assert mc is not None
        mods = mc.group(1).split()
        ckind, cname = mc.group(2), mc.group(3)
        ext = (mc.group(4) or "").strip()
        impl = (mc.group(5) or "").strip()
        permits = (mc.group(6) or "").strip()
        is_sealed = "sealed" in mods
        cat = "class"
        cid = "java21_sealed" if is_sealed else ("oop_inheritance" if (ext or impl) else "oop_classes")

        parts = [f"宣告名為 `{cname}` 的 {ckind} 藍圖"]
        if is_sealed:
            parts = [f"【Java 21 Sealed 密封型別】宣告密封 {ckind} `{cname}`"]
        if ext:
            ext_role, _ = _describe_type(ext.split(",")[0])
            parts.append(f"，透過 `extends {ext}` 繼承自 `{ext}`（{ext_role}），自動獲得父類別所有公開與受保護的欄位與視窗／功能方法")
        if impl:
            parts.append(f"，透過 `implements {impl}` 承諾實作介面 `{impl}` 規定的所有方法契約")
        if permits:
            parts.append(f"，並透過 `permits {permits}` 嚴格鎖定只允許這些子類別繼承")
        explain = "".join(parts) + "。"

        under_the_hood = (
            "類別宣告本身是「設計藍圖」，存放於 JVM 的方法區／Metaspace；每當程式執行 `new " + cname + "()` 時，才會依藍圖在 Heap 堆積區配置獨立的物件實體。"
            + (" 因為有 `sealed + permits`，搭配 Java 21 `switch` 時編譯器能驗證是否已窮舉所有子型別。" if is_sealed else "")
        )
        analogy = (
            f"就像在 `{ext}` 既有的標準機型藍圖上進行升級客製化，打造出專屬的 `{cname}`。"
            if ext else f"就像一棟建築物的設計藍圖，定義了未來每一個 `{cname}` 物件要具備哪些資料欄位與功能。"
        )
        syntax_breakdown = _describe_modifiers(mods) + [
            {"token": ckind, "role": "型別種類關鍵字", "detail": "class 為物件藍圖、interface 為行為契約介面、enum 為固定列舉常數"},
            {"token": cname, "role": "型別名稱", "detail": "public 類別名稱必須與 .java 檔名完全一致"},
        ]
        if ext:
            syntax_breakdown.append({"token": f"extends {ext}", "role": "類別繼承關係", "detail": f"繼承 `{ext}` 的所有能力與屬性並加以擴充"})
        if impl:
            syntax_breakdown.append({"token": f"implements {impl}", "role": "介面實作契約", "detail": f"實作 `{impl}` 所要求的方法"})
        if permits:
            syntax_breakdown.append({"token": f"permits {permits}", "role": "Java 21 允許子類清單", "detail": "明確封閉型別階層範圍"})

    # 6. Constructor (matches enclosing class name, no return type; supports both K&R and Allman '{' style)
    elif enclosing_class and line_opens_block(clean, line_no, all_lines) and RE_CTOR.match(clean) and RE_CTOR.match(clean).group(2) == enclosing_class:
        mc = RE_CTOR.match(clean)
        assert mc is not None
        mods, cname, params = mc.group(1).split(), mc.group(2), mc.group(3).strip()
        cat, cid = "constructor", "oop_classes"
        p_note = f"接收初始參數 `({params})`" if params else "不需傳入外部參數（無參數建構子）"
        explain = f"【建構子（Constructor）`{cname}({params})`】這是與類別同名的特殊初始化方法，沒有回傳型別。每當外部程式呼叫 `new {cname}(...)` 建立新物件時，JVM 會立刻自動執行這段區塊來完成欄位初始化、視窗外觀設定與元件組裝（{p_note}）。"
        under_the_hood = "建構子執行前，JVM 會先在 Heap 配置物件記憶體、把所有成員欄位清為預設值（0/false/null），並隱含呼叫父類別建構子 `super()`，接著才執行大括號內你寫的初始化程式碼。"
        analogy = "就像新車出廠前的「組裝與出廠調校產線」：只要下單 `new` 一台新車，就會自動跑完這套初始化步驟才能交車上路。"
        syntax_breakdown = _describe_modifiers(mods) + [
            {"token": cname, "role": "建構子名稱", "detail": "必須與所屬類別名稱完全相同，且不可寫 void 或任何回傳型別"},
            {"token": f"({params})", "role": "建構參數清單", "detail": params or "無參數，代表建立物件時直接採用預設初始化流程"},
        ]
        fc_spec = {"kind": "method", "label": f"建構子 {cname}()", "sublabel": "初始化物件與元件"}

    # 7. Method declaration (supports both K&R and Allman '{' style; must NOT match control keywords)
    elif (
        line_opens_block(clean, line_no, all_lines)
        and RE_METHOD.match(clean)
        and RE_METHOD.match(clean).group(3) not in ("if", "for", "while", "switch", "catch", "try", "synchronized")
        and RE_METHOD.match(clean).group(2).strip() not in JAVA_KEYWORDS_NOT_TYPES
    ):
        mm = RE_METHOD.match(clean)
        assert mm is not None
        mods = mm.group(1).split()
        ret_t = mm.group(2).strip()
        mname = mm.group(3)
        mparams = mm.group(4).strip()
        throws_s = (mm.group(5) or "").strip()
        cat, cid = "method", "methods"
        ret_role, _ = _describe_type(ret_t)

        if mname == "main":
            explain = "【程式主進入點 `public static void main(String[] args)`】當你啟動這個 Java 程式時，Java 虛擬機（JVM）會從這裡開始由上往下執行。`static` 讓 JVM 不必先 `new` 物件就能直接呼叫它，`String[] args` 則用來接收命令列傳入的啟動參數。"
            under_the_hood = "JVM 啟動時會建立主執行緒（Main Thread）並在 Stack 堆疊推入 `main()` 方法幀作為整個程式的起點。"
            analogy = "就像整場電影開拍時導演喊出的「Action！」起跑槍響，所有後續流程都從這裡點火啟動。"
        elif mname == "run":
            explain = "【執行緒工作入口 `public void run()`】實作 `Runnable` 介面規定的任務主體；當執行緒或 Swing `EventQueue.invokeLater` 排程輪到此任務時，系統會自動執行大括號裡的所有指令。"
            under_the_hood = "如果是交由 `EventQueue.invokeLater` 觸發，這個 `run()` 方法會在 Swing 專屬的 EDT（Event Dispatch Thread）執行緒中安全執行，避免畫面卡頓或繪製錯亂。"
            analogy = "就像寫在工作派工單上的「待辦作業步驟」，等專責人員（執行緒）拿到這張單子就會照表施工。"
        elif mname == "actionPerformed":
            explain = f"【UI 事件回呼方法 `actionPerformed({mparams})`】實作 `ActionListener` 介面；每當使用者點擊對應按鈕或觸發動作時，Swing 會自動把事件資訊包成 `ActionEvent` 傳進來並執行此區塊邏輯。"
            under_the_hood = "由 Swing EDT 事件派發迴圈自動呼叫；切記不要在此方法中執行長時間阻塞運算（如大檔案下載），否則視窗畫面會短暫無回應。"
            analogy = "就像門鈴響起時自動啟動的「開門接待流程」。"
        else:
            explain = (
                f"定義方法 `{mname}({mparams})`："
                + (f"接收參數 `({mparams})`，" if mparams else "不需傳入參數，")
                + (f"執行完成後不回傳資料（`void`）。" if ret_t == "void" else f"運算完成後會回傳一個 `{ret_t}`（{ret_role}）結果給呼叫端。")
                + (f" 並宣告可能向外拋出 `{throws_s}` 例外交由呼叫端處理。" if throws_s else "")
            )
            under_the_hood = "每次呼叫此方法時，JVM 會在當前執行緒的 Stack 堆疊建立獨立的方法幀存放參數與區域變數，方法結束回傳後該幀即自動釋放。"
            analogy = "就像把一段常用步驟打包成一台專屬小機器：投入指定原料（參數），跑完流程後產出對應成品（回傳值）。"

        syntax_breakdown = _describe_modifiers(mods) + [
            {"token": ret_t, "role": "回傳型別", "detail": ret_role},
            {"token": mname, "role": "方法名稱", "detail": "呼叫這段功能時使用的識別名稱"},
            {"token": f"({mparams})", "role": "輸入參數列表", "detail": mparams or "無輸入參數"},
        ]
        if mname != "main":
            fc_spec = {"kind": "method", "label": f"方法 {mname}()", "sublabel": f"回傳 {ret_t}"}

    # 8. Anonymous inner class call (e.g., EventQueue.invokeLater(new Runnable() { , btn.addActionListener(new ActionListener() { )
    elif RE_ANON_CALL.match(clean):
        ma = RE_ANON_CALL.match(clean)
        assert ma is not None
        recv, mname, iface, ctor_args = ma.group(1) or "", ma.group(2), ma.group(3), ma.group(4).strip()
        cat, cid = "method", "oop_inheritance"
        iface_role, iface_detail = _describe_type(iface)
        if mname in API_METHOD_KNOWLEDGE:
            m_sum, m_hood, m_ana = API_METHOD_KNOWLEDGE[mname]
            explain = f"呼叫 `{recv + '.' if recv else ''}{mname}(...)` 並即時建立一個「匿名內部類別（Anonymous Inner Class）」實作 `{iface}`（{iface_role}）。{m_sum}"
            under_the_hood = f"{m_hood} 編譯器會在背後自動幫這段匿名實作產生一個隱藏類別檔（如 `OuterClass$1.class`）；在 Java 8+ / Java 21 中若是單一抽象方法介面，也能精簡改寫為 Lambda 語法 `() -> {{ ... }}`。"
            analogy = m_ana
        else:
            explain = f"呼叫 `{recv + '.' if recv else ''}{mname}(...)`，同時在括號內現場建立一個實作 `{iface}`（{iface_role}）的匿名內部類別物件作為回呼處理器。"
            under_the_hood = f"{iface_detail} 這種寫法省去單獨開一個 `.java` 類別檔的麻煩，適合一次性使用的事件或任務處理。"
            analogy = "就像臨時找一位現場特約幫手，把要他執行的動作直接寫在紙條上交給他。"
        syntax_breakdown = [
            {"token": f"{recv + '.' if recv else ''}{mname}(...)", "role": "外層註冊／排程呼叫", "detail": "將匿名物件交給系統或元件執行"},
            {"token": f"new {iface}({ctor_args}) {{ ... }}", "role": "匿名內部類別", "detail": f"現場實作 `{iface}` 介面或繼承抽象類別並直接寫出覆寫方法"},
        ]
        fc_spec = {"kind": "method", "label": f"{mname}(new {iface})", "sublabel": "註冊任務 / 監聽器"}

    # 8b. Multi-line Lambda callback call (e.g., EventQueue.invokeLater(() -> { / btn.addActionListener(e -> { )
    elif RE_LAMBDA_CALL.match(clean):
        ml = RE_LAMBDA_CALL.match(clean)
        assert ml is not None
        recv, mname, lam_head = ml.group(1) or "", ml.group(2), ml.group(3).strip()
        cat, cid = "method", "lambda_stream"
        if mname in API_METHOD_KNOWLEDGE:
            m_sum, m_hood, m_ana = API_METHOD_KNOWLEDGE[mname]
            explain = f"【現代 Lambda 回呼 `{recv + '.' if recv else ''}{mname}({lam_head} {{ ... }})`】{m_sum} 這裡使用精簡 Lambda 語法取代冗長的匿名內部類別寫法。"
            under_the_hood = f"{m_hood} JVM 透過 `invokedynamic` 綁定此 Lambda，不需額外產生匿名 `.class` 檔案，啟動更快且更省記憶體。"
            analogy = m_ana
        else:
            m_sum, m_hood = _infer_camel_verb_hint(mname, recv, lam_head + " { ... }")
            explain = f"【Lambda 區塊傳遞】{m_sum} 以 `{lam_head}` 箭頭語法直接將一段可執行邏輯作為參數交給該方法。"
            under_the_hood = f"{m_hood} Lambda 適用於只含一個抽象方法的函式式介面（Functional Interface）。"
            analogy = "就像把一張寫好動作步驟的便條紙直接遞給對方照表執行。"
        syntax_breakdown = [
            {"token": f"{recv + '.' if recv else ''}{mname}(...)", "role": "外層註冊／排程方法", "detail": "接收下方 Lambda 邏輯並於適當時機觸發"},
            {"token": lam_head, "role": "Lambda 參數與箭頭", "detail": "左側為傳入的事件或資料參數，右側大括號為觸發時執行的程式內容"},
        ]
        fc_spec = {"kind": "method", "label": f"{mname}({lam_head})", "sublabel": "Lambda 回呼區塊"}

    # 9. try / try-with-resources
    elif RE_TRY.match(clean):
        mt = RE_TRY.match(clean)
        assert mt is not None
        res_expr = (mt.group(1) or "").strip()
        cat, cid = "exception", "exceptions"
        if res_expr:
            explain = f"【try-with-resources 自動資源管理】開啟受管資源 `{res_expr}` 並進入保護區塊；不論程式正常結束或中途拋出例外，離開大括號時 Java 都會自動呼叫 `.close()` 安全釋放資源，徹底杜絕記憶體或檔案句柄洩漏！"
            if "VirtualThread" in clean:
                cid = "java21_virtual_threads"
                explain += " 本行同時啟用了 Java 21 Virtual Threads 虛擬執行緒池，能以極低記憶體同時併發大量任務。"
            under_the_hood = "括號內物件必須實作 `AutoCloseable` 介面；編譯器會自動幫你生成隱藏的 `finally` 關閉程式碼。"
            fc_spec = {"kind": "process", "label": "啟動受管資源 (try)", "sublabel": res_expr[:36]}
        else:
            explain = "進入 `try` 例外保護區：開始嘗試執行可能發生錯誤（如視窗初始化失敗、檔案不存在、除以零）的程式區塊；一旦發生異常會立刻跳轉至對應的 `catch` 區塊處理，不會讓程式失控閃退。"
            under_the_hood = "JVM 會在方法的例外對照表（Exception Table）紀錄此區塊範圍；無錯誤時幾乎零額外效能損耗。"
            fc_spec = {"kind": "decision", "label": "進入 try 保護區", "sublabel": "監控執行例外"}
        analogy = "就像在高空走鋼索下方架好安全保護網，出意外時會安全接住並妥善收尾。"
        syntax_breakdown = [{"token": "try", "role": "例外保護關鍵字", "detail": "劃定需要監控例外錯誤的程式碼區間"}]

    # 10. catch
    elif RE_CATCH.match(clean):
        mc = RE_CATCH.match(clean)
        assert mc is not None
        ex_param = mc.group(1).strip()
        cat, cid = "exception", "exceptions"
        explain = f"【例外攔截區塊 `catch ({ex_param})`】當上方 `try` 區塊發生符合 `{ex_param}` 型別的例外時，程式控制權會立即跳入這裡，將錯誤資訊物件接住進行紀錄、提示或補救處理。"
        under_the_hood = "如果 `try` 區塊全程順利沒有出錯，整個 `catch` 區塊會被完全略過不執行。"
        analogy = "就像電路箱裡的漏電斷路器：正常運作時不干擾，一發生短路就立刻接手防止災情擴大。"
        syntax_breakdown = [
            {"token": "catch", "role": "例外捕獲關鍵字", "detail": "接住 try 區塊拋出的例外物件"},
            {"token": ex_param, "role": "例外型別與變數名", "detail": "宣告要攔截的錯誤種類與用來查詢錯誤詳情的變數"},
        ]
        fc_spec = {"kind": "process", "label": "catch 攔截例外", "sublabel": ex_param[:36]}

    # 11. finally
    elif RE_FINALLY.match(clean):
        cat, cid = "exception", "exceptions"
        explain = "【必經收尾區塊 `finally`】無論上方 `try` 是否成功或有無進入 `catch`，離開前「一定」會執行這裡的清理動作（如關閉連線、復原游標狀態）。"
        under_the_hood = "即使 `try` 內提前執行 `return`，JVM 仍會保證先跑完 `finally` 才真正離開方法。"
        analogy = "就像離開實驗室前不論實驗成功或失敗，都一定要記得關瓦斯、鎖門。"
        syntax_breakdown = [{"token": "finally", "role": "強制清理關鍵字", "detail": "保證最終一定會被執行的收尾區段"}]

    # 12. for loop
    elif RE_FOR.match(clean):
        mf = RE_FOR.match(clean)
        assert mf is not None
        init_s, cond_s, step_s = mf.group(1).strip(), mf.group(2).strip(), mf.group(3).strip()
        cat, cid = "loop", "loops"
        explain = f"【計數型 `for` 迴圈】依三階段控制重複執行：① 初始設定 `{init_s}`（僅在開始前執行一次）→ ② 每圈先檢查條件 `{cond_s}`（成立才進入大括號）→ ③ 每圈結束執行步進 `{step_s}` 後再回到步驟 ②。"
        under_the_hood = "在 `for (...)` 括號內宣告的計數變數（如 `int i`）作用域僅限此迴圈內部，迴圈結束後就會從 Stack 消失避免汙染外部變數。"
        analogy = "就像在操場跑圈：設定起跑圈數、只要還沒達標就繼續跑、每跑完一圈計數器加一。"
        syntax_breakdown = [
            {"token": init_s or "(空)", "role": "① 初始化", "detail": "迴圈開始前設定計數器起點"},
            {"token": cond_s or "true", "role": "② 繼續條件", "detail": "每圈進入前檢查，為 false 時立即結束迴圈"},
            {"token": step_s or "(空)", "role": "③ 步進更新", "detail": "每圈主體跑完後自動更新計數器"},
        ]
        fc_spec = {"kind": "decision", "label": f"迴圈條件：{cond_s}", "sublabel": f"初值 {init_s} | 步進 {step_s}", "is_loop": True}

    # 13. for-each loop
    elif RE_FOREACH.match(clean):
        mfe = RE_FOREACH.match(clean)
        assert mfe is not None
        etype, ename, col_s = mfe.group(1), mfe.group(2), mfe.group(3).strip()
        cat, cid = "loop", "loops"
        explain = f"【增強型 `for-each` 迴圈】自動從集合或陣列 `{col_s}` 由頭到尾依序取出每一個 `{etype}` 元素，暫存到區域變數 `{ename}` 供大括號內處理，完全免去手動維護索引值 `i` 與越界風險！"
        under_the_hood = "編譯器在底層會將集合的 `for-each` 轉譯為標準 `Iterator` 走訪迴圈；因此走訪過程中不可直接呼叫 `list.remove()` 修改集合結構（會拋出 `ConcurrentModificationException`）。"
        analogy = "就像從購物籃裡一件一件把商品拿出來掃描結帳，直到籃子空為止。"
        syntax_breakdown = [
            {"token": f"{etype} {ename}", "role": "當前元素變數", "detail": "每一圈自動承接下一筆取出的資料"},
            {"token": col_s, "role": "資料來源集合／陣列", "detail": "必須是陣列或實作 Iterable 介面的集合"},
        ]
        fc_spec = {"kind": "decision", "label": f"走訪 {col_s}", "sublabel": f"目前元素: {ename}", "is_loop": True}

    # 14. while loop
    elif RE_WHILE.match(clean):
        mw = RE_WHILE.match(clean)
        assert mw is not None
        cond = mw.group(1).strip()
        cat, cid = "loop", "loops"
        explain = f"【條件型 `while` 迴圈】每次執行前先檢查 `{cond}` 是否為 `true`；只要條件持續成立就不斷重複大括號內容，直到條件變為 `false` 才跳出。"
        under_the_hood = "適合事前無法確定精確執行次數的情境（如讀取檔案直到結尾）；請務必確保迴圈內有改變條件的語句，避免無窮迴圈。"
        analogy = "就像「只要水壺還沒裝滿，就繼續倒水」。"
        syntax_breakdown = [{"token": cond, "role": "重複條件表達式", "detail": "運算結果必須是 boolean (true/false)"}]
        fc_spec = {"kind": "decision", "label": f"while ({cond})", "sublabel": "條件成立則重複", "is_loop": True}

    # 15. if / else if
    elif RE_IF.match(clean):
        mi = RE_IF.match(clean)
        assert mi is not None
        is_elif = bool(mi.group(1))
        cond = mi.group(2).strip()
        cat, cid = "decision", "control_flow"
        prefix = "【否則如果 `else if` 分支】當前面的 `if` 條件不成立時，接著檢查次條件" if is_elif else "【條件判斷 `if`】檢查條件"
        explain = f"{prefix} `{cond}` 是否為 `true`；若成立即進入緊接的大括號執行對應邏輯，若為 `false` 則略過此區塊。"
        under_the_hood = "Java 條件式支援短路求值（`&&` 左邊為 false 或 `||` 左邊為 true 時會直接跳過右側運算），常用於先檢查 `obj != null && obj.method()` 預防空指標。"
        analogy = "就像路口的指標牌：符合這項條件就轉彎進這條路，不符合就繼續往下找。"
        syntax_breakdown = [{"token": cond, "role": "布林判斷條件", "detail": "決定是否進入此分支的真假條件"}]
        fc_spec = {"kind": "decision", "label": f"判斷：{cond}", "sublabel": "True 進入 / False 跳過"}

    # 16. else
    elif RE_ELSE.match(clean):
        cat, cid = "decision", "control_flow"
        explain = "【否則備案分支 `else`】當上方所有 `if` / `else if` 條件皆不成立（全部為 `false`）時，改執行這個保底區塊。"
        under_the_hood = "`if-else` 保證兩條分支恰好只會執行其中一條，絕不會同時執行。"
        analogy = "就像旅遊雨天備案：如果晴天方案條件不符，就改走這條室內備案路線。"
        syntax_breakdown = [{"token": "else", "role": "保底分支關鍵字", "detail": "承接前面條件皆為 false 的剩餘情況"}]
        fc_spec = {"kind": "process", "label": "否則 (else 分支)", "sublabel": "前條件為 False 時執行"}

    # 17. switch
    elif RE_SWITCH.match(clean):
        ms = RE_SWITCH.match(clean)
        assert ms is not None
        target = ms.group(1).strip()
        is_modern = "->" in "\n".join(all_lines[max(0, line_no - 1) : line_no + 7])
        cat = "decision"
        cid = "java21_pattern_switch" if is_modern else "control_flow"
        if is_modern:
            explain = f"【Java 21 現代模式比對 `switch ({target})`】依據 `{target}` 的實際物件型別、Record 結構或數值進行多路分流比對，使用箭頭 `->` 直接回傳結果，不會發生傳統 `switch` 忘寫 `break` 的貫穿（Fall-through）錯誤！"
            under_the_hood = "Java 21 Pattern Matching Switch 會由編譯器檢查窮舉性（Exhaustiveness），搭配 `sealed` 介面時若少寫某個子類別分支會直接在編譯期報錯。"
        else:
            explain = f"【多路分支 `switch ({target})`】比對 `{target}` 的值與下方哪一個 `case` 相符並跳轉執行。"
            under_the_hood = "傳統冒號 `case:` 語法需記得在分支尾端加上 `break;`，否則會繼續貫穿執行下一個分支。"
        analogy = "就像物流中心的自動分揀機，掃描包裹形狀與標籤後自動送往專屬輸送帶。"
        syntax_breakdown = [{"token": target, "role": "比對目標表達式", "detail": "將依其型別或數值與各 case 分支逐一比對"}]
        fc_spec = {"kind": "decision", "label": f"switch ({target})", "sublabel": "模式比對多路分支"}

    # 18. case / default
    elif RE_CASE.match(clean):
        mc = RE_CASE.match(clean)
        assert mc is not None
        head, arrow, body = mc.group(1).strip(), mc.group(2), mc.group(3).strip()
        cat, cid = "decision", "java21_pattern_switch" if arrow == "->" else "control_flow"
        has_when = " when " in head
        explain = (
            f"【比對分支 `{head}`】當目標符合此樣式"
            + ("且額外滿足 `when` 守衛條件" if has_when else "")
            + f"時，執行右側結果 `{body or '區塊邏輯'}`。"
            + ("（採用 Java 21 箭頭語法，執行完自動結束 switch，不需寫 `break`。）" if arrow == "->" else "")
        )
        under_the_hood = "若樣式如 `Circle(double r)`，JVM 會在比對型別成功的同時自動呼叫 Record 存取器將欄位值解構綁定到區域變數 `r`。"
        analogy = "就像符合特定規格的包裹專屬處理窗口。"
        syntax_breakdown = [
            {"token": head, "role": "比對條件／模式", "detail": "可為常數、型別樣式、Record 解構或 default 保底"},
            {"token": body or "(區塊)", "role": "命中時執行結果", "detail": "此分支匹配成功後的回傳值或動作"},
        ]
        fc_spec = {"kind": "process", "label": f"分支 {head[:24]}", "sublabel": body[:38] or "執行分支", "edge_label": "符合"}

    # 19. System.out.println / print / printf
    elif RE_PRINT.search(clean):
        mp = RE_PRINT.search(clean)
        assert mp is not None
        pm, arg = mp.group(1), mp.group(2).strip()
        cat, cid = "io", "variables_types"
        explain = f"【標準主控台輸出 `System.out.{pm}`】先計算括號內 `{arg}` 的值（若含 `+` 與字串會自動將數字或物件轉文字串接），再印出到螢幕主控台" + ("並自動換行。" if pm == "println" else "。")
        under_the_hood = "`System.out` 是標準輸出串流 `PrintStream`；若傳入物件參考，JVM 會自動呼叫該物件的 `.toString()` 方法轉成可讀文字。"
        analogy = "就像把目前計算結果透過印表機列印在螢幕上讓你即時檢查。"
        syntax_breakdown = [
            {"token": f"System.out.{pm}", "role": "標準輸出方法", "detail": "將文字資料寫入主控台視窗"},
            {"token": arg or "(空白行)", "role": "輸出內容表達式", "detail": "運算後轉成字串顯示於畫面"},
        ]
        fc_spec = {"kind": "io", "label": "輸出到主控台", "sublabel": arg[:42]}

    # 20. super(...) / this(...)
    elif RE_SUPER_THIS.match(clean):
        ms = RE_SUPER_THIS.match(clean)
        assert ms is not None
        kw, args = ms.group(1), ms.group(2).strip()
        cat, cid = "constructor", "oop_inheritance"
        if kw == "super":
            explain = f"呼叫父類別的建構子 `super({args})`：優先完成父類別那半邊的內部狀態初始化（例如設定 `JFrame` 視窗標題），必須寫在建構子第一行。"
            under_the_hood = "子類別物件內部包著父類別的欄位資料，因此 Java 規定必須先由父到子依序初始化完成。"
            analogy = "就像蓋二樓前必須先把一樓地基打穩。"
        else:
            explain = f"轉呼叫同類別的另一個重載建構子 `this({args})`，重複利用既有的初始化流程，避免複製貼上相同程式碼。"
            under_the_hood = "必須寫在建構子第一行，且不可與 `super(...)` 同時出現。"
            analogy = "就像快速點餐套餐直接委派給標準出餐流程處理。"
        syntax_breakdown = [{"token": f"{kw}({args})", "role": "建構子委派呼叫", "detail": "初始化父類別或同類別其他建構子"}]

    # 21. return / throw / multi-line string concatenation continuation
    elif RE_RETURN.match(clean):
        mr = RE_RETURN.match(clean)
        assert mr is not None
        val = mr.group(1).strip()
        is_multiline = not clean.rstrip().endswith(";")
        cat, cid = "return", "methods"
        if val:
            explain = (
                f"【方法回傳 `return`】"
                + ("開始組合多行字串並準備回傳給呼叫端，首段內容為 `" + val + "`。" if is_multiline else f"立即結束目前方法執行，並將結果 `{val}` 交回給當初呼叫此方法的上層程式。")
            )
        else:
            explain = "【提早結束方法 `return;`】立即結束這個 `void` 方法，不回傳任何資料，控制權返回呼叫端。"
        under_the_hood = "執行 `return` 後目前方法在 Stack 堆疊中的方法幀與所有區域變數都會立刻被銷毀釋放。"
        analogy = "就像完成交付任務後，把成品雙手奉還給派工的主管並收工。"
        syntax_breakdown = [{"token": "return", "role": "結束回傳指令", "detail": "終止方法並帶回運算結果"}] + (
            [{"token": val, "role": "回傳值表達式", "detail": "型別必須與方法宣告的回傳型別相容"}] if val else []
        )
        fc_spec = {"kind": "io", "label": "回傳結果 return", "sublabel": val[:36] or "(無回傳值)"}

    elif RE_CONCAT_CONT.match(clean):
        mc = RE_CONCAT_CONT.match(clean)
        assert mc is not None
        part = mc.group(1).strip()
        cat, cid = "io", "variables_types"
        explain = f"【多行字串串接段落】將 `{part}` 透過 `+` 運算子接續拼接至上一行的報表／輸出字串尾端，自動將數值或方法結果轉成文字格式。"
        under_the_hood = "Java 編譯器在 Java 9+ / Java 21 會透過 `StringConcatFactory` (`invokedynamic`) 高效串接整段多行字串，不需手動建立 `StringBuilder`。"
        analogy = "就像在報表清單中繼續往下印出下一列明細欄位。"
        syntax_breakdown = [
            {"token": "+", "role": "字串串接運算子", "detail": "將右側文字或數值附加到前段字串後方"},
            {"token": part, "role": "串接項目", "detail": "此列要顯示的標籤與欄位／方法值"},
        ]

    elif RE_THROW.match(clean):
        mt = RE_THROW.match(clean)
        assert mt is not None
        ex_expr = mt.group(1).strip()
        cat, cid = "exception", "exceptions"
        explain = f"【主動拋出例外 `throw`】當程式偵測到不合法狀態或錯誤輸入時，主動建立並拋出例外物件 `{ex_expr}`，中斷目前流程交由外層 `catch` 處理。"
        under_the_hood = "JVM 會立刻沿著 Stack 呼叫堆疊向上回溯尋找能接住此型別例外的 `catch` 處理器。"
        analogy = "就像品管員發現瑕疵品立刻拉下緊急停止警報，交由主管處理。"
        syntax_breakdown = [{"token": "throw", "role": "拋出例外關鍵字", "detail": "觸發例外流程中斷"}, {"token": ex_expr, "role": "例外物件實體", "detail": "通常攜帶錯誤說明訊息"}]
        fc_spec = {"kind": "io", "label": "拋出例外 throw", "sublabel": ex_expr[:36]}

    # 22. Member Field OR Local Variable Declaration WITH initializer (e.g., private static final long serialVersionUID = 1L; / int total = 0; / var x = ...)
    elif RE_FIELD_OR_LOCAL_INIT.match(clean) and RE_FIELD_OR_LOCAL_INIT.match(clean).group(2).strip().split()[0] not in JAVA_KEYWORDS_NOT_TYPES:
        mv = RE_FIELD_OR_LOCAL_INIT.match(clean)
        assert mv is not None
        mods = mv.group(1).split()
        vtype, vname, vexpr = mv.group(2).strip(), mv.group(3), mv.group(4).strip()
        is_field = in_member_scope or bool(mods and any(m in ("public", "private", "protected", "static", "volatile", "transient") for m in mods))
        type_role, type_desc = _describe_type(vtype)
        rhs_desc = _describe_expression(vexpr)

        cat = "field" if is_field else "variable"
        if vname == "serialVersionUID":
            cid = "oop_classes"
            explain = f"【序列化版本識別碼 `serialVersionUID = {vexpr}`】為這個可序列化類別（如繼承自 `JFrame`）指定固定版本編號，讓 Java 在將物件存檔或跨網路傳送再讀回時，能確認類別結構版本是否相容。"
            under_the_hood = "`JFrame` 間接實作了 `Serializable` 介面，Eclipse / WindowBuilder 習慣自動產生這行 `private static final long serialVersionUID = 1L;` 以消除編譯器警告。"
            analogy = "就像幫軟體設定檔印上「檔案格式版本 v1」的流水號，日後升級時系統才看得懂舊存檔。"
        elif is_field:
            cid = "oop_classes"
            mod_txt = "、".join(MODIFIER_EXPLAIN[m][0] for m in mods if m in MODIFIER_EXPLAIN)
            explain = f"【類別成員欄位宣告與初始化】在類別中定義一個{'（' + mod_txt + '）' if mod_txt else ''}成員欄位 `{vname}`（型別為 `{vtype}`：{type_role}），並設定初始值：{rhs_desc}"
            under_the_hood = (
                "因為標記了 `static`，此欄位存放於類別層級記憶體區，全體物件共用唯一一份。"
                if "static" in mods
                else "作為物件成員欄位，它會隨每個物件實體一起存放在 **Heap 堆積記憶體**，類別中所有方法都能讀寫它。"
            )
            analogy = f"就像在物件出廠規格書中固定配置一個名為「{vname}」的專屬儲物格，並預先放好初始內容。"
        else:
            if vtype == "var":
                cid = "var_inference"
                explain = f"【Java `var` 區域型別推斷】宣告區域變數 `{vname}`，編譯器會自動依據右側 `{vexpr}` 推斷出它的精確靜態型別；{rhs_desc}"
            elif "new " in vexpr:
                cid = "oop_classes"
                explain = f"【建立物件與變數指派】宣告型別為 `{vtype}`（{type_role}）的區域變數 `{vname}`，並{rhs_desc}"
            elif any(k in vexpr for k in (".getFirst()", ".getLast()", ".reversed()")):
                cid = "java21_sequenced"
                explain = f"【Java 21 Sequenced Collections】宣告 `{vtype}` 變數 `{vname}`，並直接透過現代序列集合 API `{vexpr}` 取得頭／尾或反轉檢視結果。"
            elif ".stream()" in vexpr:
                cid = "lambda_stream"
                explain = f"【Stream 串流管線初始化】宣告 `{vtype}` 變數 `{vname}` 承接 `{vexpr}` 的宣告式資料轉換結果。"
            else:
                cid = "variables_types"
                explain = f"【區域變數宣告與指派】在目前方法內宣告型別為 `{vtype}`（{type_role}）的變數 `{vname}`，並{rhs_desc}"

            if vtype in TYPE_KNOWLEDGE and vtype in ("byte", "short", "int", "long", "float", "double", "boolean", "char"):
                under_the_hood = f"`{vtype}` 是基本型別，數值直接存放在目前方法的 **Stack 堆疊幀**中，存取速度極快，方法結束後自動回收。"
                analogy = f"就像在工作桌上放一個貼著「{vname}」標籤的小盒子，直接裝進數值 `{vexpr}`。"
            else:
                under_the_hood = f"`{vtype}` 屬於參考型別：區域變數 `{vname}` 存放在 **Stack 堆疊**中記錄物件門牌位址，而真正的物件實體本體存放在 **Heap 堆積記憶體**。"
                analogy = f"就像在倉庫（Heap）準備好實體物品，再把倉庫門牌號碼抄寫在手上名為「{vname}」的便條紙（Stack）上。"

        syntax_breakdown = _describe_modifiers(mods) + [
            {"token": vtype, "role": type_role, "detail": type_desc},
            {"token": vname, "role": "成員欄位名稱" if is_field else "區域變數名稱", "detail": "後續程式用來讀寫此資料或操作物件的識別名稱"},
            {"token": f"= {vexpr}", "role": "初始指派值", "detail": rhs_desc},
        ]
        if not is_field:
            fc_spec = {"kind": "process", "label": f"{vname} = {vexpr[:24]}", "sublabel": f"型別: {vtype}"}

    # 23. Member Field OR Local Variable Declaration WITHOUT initializer (e.g., private JPanel contentPane; !!)
    elif RE_FIELD_OR_LOCAL_NO_INIT.match(clean) and RE_FIELD_OR_LOCAL_NO_INIT.match(clean).group(2).strip().split()[0] not in JAVA_KEYWORDS_NOT_TYPES:
        mv = RE_FIELD_OR_LOCAL_NO_INIT.match(clean)
        assert mv is not None
        mods = mv.group(1).split()
        vtype, vname = mv.group(2).strip(), mv.group(3)
        is_field = in_member_scope or bool(mods)
        type_role, type_desc = _describe_type(vtype)
        is_prim = vtype in ("byte", "short", "int", "long", "float", "double", "boolean", "char")
        default_val = "0 / false" if is_prim else "null（空參考）"

        cat = "field" if is_field else "variable"
        cid = "oop_classes" if is_field else "variables_types"

        if is_field:
            mod_txt = "、".join(MODIFIER_EXPLAIN[m][0] for m in mods if m in MODIFIER_EXPLAIN)
            extra_role = ""
            if vname == "contentPane" or vtype == "JPanel":
                extra_role = "之所以宣告成「類別成員欄位」而不是建構子內的區域變數，是為了讓整個視窗類別裡的其他事件方法日後也能隨時存取、新增元件或更新這塊面板。"
            else:
                extra_role = "宣告在類別層級（而非方法內部）代表這項資料是整個物件的核心狀態，可供同類別內的建構子與所有方法共用存取。"
            explain = (
                f"【類別成員欄位宣告】在類別中宣告一個{'具備「' + mod_txt + '」的' if mod_txt else ''}成員欄位 `{vname}`，其型別為 `{vtype}`（{type_role}）。"
                f"這一行僅先在藍圖中「預留欄位名稱與型別」（尚未透過 `new` 建立實際物件，物件剛生成時預設值為 `{default_val}`），通常會在下方的建構子或初始化方法中賦值。{extra_role}"
            )
            under_the_hood = (
                f"成員欄位跟方法內的區域變數有本質差異：每當用 `new` 建立類別物件時，`{vname}` 會跟著物件配置在 **Heap 堆積記憶體**，並由 JVM 自動賦予預設值 `{default_val}`。"
                + ("" if is_prim else f" 若在還沒執行 `{vname} = new {vtype}(...)` 前就直接呼叫 `{vname}.xxx()`，就會觸發經典的 `NullPointerException`！")
            )
            analogy = (
                f"就像在視窗房子的設計圖上先劃定「{vname}（{type_role}）」這個私人專屬畫布掛位：剛交屋時掛鉤上還是空的（`null`），等進入建構子佈置階段才會掛上真正的 `{vtype}` 面板。"
                if not is_prim
                else f"就像在設計圖上先預留一個「{vname}」計數錶格，物件一誕生自動歸零等待後續更新。"
            )
        else:
            explain = f"【宣告未初始化的區域變數】先在目前方法內預告變數 `{vname}` 的型別為 `{vtype}`（{type_role}），預計在稍後的分支或計算中再給它指派數值。"
            under_the_hood = "注意！方法內的「區域變數」不會像類別成員欄位一樣獲得 JVM 自動預設值，因此在首次讀取使用前必須確保所有程式路徑都已經幫它賦值，否則編譯器會報錯。"
            analogy = f"就像先在桌上貼好一張「{vname}」標籤，等一下拿到資料再放上去。"

        syntax_breakdown = _describe_modifiers(mods) + [
            {"token": vtype, "role": f"資料型別（{type_role}）", "detail": type_desc},
            {"token": vname, "role": "成員欄位識別字" if is_field else "區域變數識別字", "detail": f"變數名稱；此行尚未賦值，{'物件建立時預設為 ' + default_val if is_field else '使用前必須先賦值'}"},
            {"token": ";", "role": "敘述結束符號", "detail": "代表這條宣告語句完整結束"},
        ]

    # 24. Stream pipeline continuation stage (.filter(...) / .map(...) / .toList())
    elif RE_STREAM_STAGE.match(clean):
        ms = RE_STREAM_STAGE.match(clean)
        assert ms is not None
        op, arg = ms.group(1), ms.group(2).strip()
        cat, cid = "stream", "lambda_stream"
        stage_map = {
            "filter": f"【Stream 過濾站 `.filter({arg})`】逐一檢查流水線中的每個元素，只保留讓條件 `{arg}` 為 `true` 的資料，其餘篩掉。",
            "map": f"【Stream 轉換站 `.map({arg})`】將流水線中的每個元素依照公式 `{arg}` 一對一轉換成新值或新型別。",
            "toList": "【Java 16+/21 終端收集 `.toList()`】啟動整個 Stream 管線執行，並將最終通過所有關卡的元素打包成不可變 `List` 回傳。",
            "collect": f"【Stream 終端收集 `.collect({arg})`】啟動管線並依收集器 `{arg}` 彙整成清單、集合或 Map。",
            "forEach": f"【Stream 終端走訪 `.forEach({arg})`】對管線流出的每個元素逐一執行 `{arg}` 動作。",
            "sorted": f"【Stream 排序站 `.sorted({arg})`】將串流元素依自然順序或比較器重新排列。",
        }
        explain = stage_map.get(op, f"【Stream 管線階段 `.{op}({arg})`】對資料串流套用宣告式轉換操作，且完全不會改動原始集合內容。")
        under_the_hood = "Stream 採用「惰性求值（Lazy Evaluation）」：中間操作（filter/map）只會先記下加工規則，直到遇見終端操作（toList/collect/forEach）才一口氣單趟跑完所有元素。"
        analogy = "就像工廠輸送帶上的一道自動品檢或加工機台，材料經過後直接產出新批次而不破壞原料倉。"
        syntax_breakdown = [
            {"token": f".{op}", "role": "Stream 管線操作", "detail": "串接在前一步串流結果上的加工站"},
            {"token": arg or "(無參數)", "role": "Lambda 規則／收集器", "detail": "定義每個元素要套用的邏輯"},
        ]
        fc_spec = {"kind": "process", "label": f"Stream .{op}()", "sublabel": arg[:38]}

    # 25. Assignment statement (e.g., contentPane = new JPanel(); / this.owner = owner; / total = total + ...)
    elif RE_ASSIGN.match(clean):
        ma = RE_ASSIGN.match(clean)
        assert ma is not None
        lhs, op, rhs = ma.group(1), ma.group(2), ma.group(3).strip()
        cat = "variable"
        rhs_desc = _describe_expression(rhs)
        if "new " in rhs:
            cid = "oop_classes"
            explain = f"【物件實體化與欄位賦值】{rhs_desc}並將這個新物件在 Heap 的記憶體位址正式存進 `{lhs}`，從此刻起 `{lhs}` 不再是 `null`，可以開始呼叫它的方法與加入子元件！"
            under_the_hood = f"`new` 運算子會在 Heap 配置空間並執行建構子，再把參考位址寫回 `{lhs}`。"
            analogy = f"就像真的把新打造好的實體放進倉庫，並把門牌號碼寫進「{lhs}」的紀錄格裡。"
        elif lhs.startswith("this."):
            cid = "oop_classes"
            fld = lhs.split(".", 1)[1]
            explain = f"【設定物件自身欄位 `{lhs} = {rhs}`】使用 `this.{fld}` 明確指向「這個物件自己的成員欄位」，把傳進來的參數 `{rhs}` 儲存起來，解決參數與欄位撞名的歧義。"
            under_the_hood = "`this` 是指向目前物件在 Heap 中位址的隱藏參考；沒有寫 `this.` 時同名區域參數會遮蔽成員欄位。"
            analogy = f"就像寫清楚「把收到的 `{rhs}` 放進『我自己的』`{fld}` 抽屜裡」。"
        else:
            cid = "variables_types"
            op_map = {"=": "直接覆寫為", "+=": "加上並存回", "-=": "減去並存回", "*=": "乘上並存回", "/=": "除以並存回"}
            explain = f"【更新變數／欄位 `{lhs}`】先計算右側 `{rhs}`，再將結果透過 `{op}`（{op_map.get(op, '更新')}）寫回 `{lhs}`。"
            under_the_hood = "等號 `=` 在程式中代表「由右向左的指派動作」，而不是數學上的相等判斷（相等判斷是 `==`）。"
            analogy = f"就像擦掉「{lhs}」白板上的舊值，重新寫上最新結果。"
        syntax_breakdown = [
            {"token": lhs, "role": "寫入目標", "detail": "接收新值的變數或物件欄位"},
            {"token": op, "role": "指派運算子", "detail": "將右側計算結果寫入左側"},
            {"token": rhs, "role": "右側來源表達式", "detail": rhs_desc},
        ]
        fc_spec = {"kind": "process", "label": f"{lhs} {op} {rhs[:20]}", "sublabel": "更新變數 / 欄位狀態"}

    # 26. Increment / Decrement (i++; / count--;)
    elif RE_INC_DEC.match(clean):
        mi = RE_INC_DEC.match(clean)
        assert mi is not None
        var, op = mi.group(1), mi.group(2)
        cat, cid = "variable", "variables_types"
        explain = f"將變數 `{var}` 的數值快速{'加 1' if op == '++' else '減 1'}（等同於 `{var} = {var} {'+' if op == '++' else '-'} 1;`）。"
        under_the_hood = "遞增／遞減運算子常用於計數器與索引移動。"
        analogy = "就像按一下手上的計數器按鈕。"
        syntax_breakdown = [{"token": var, "role": "目標計數變數", "detail": "數值型別變數"}, {"token": op, "role": "遞增／遞減運算子", "detail": "數值 +1 或 -1"}]

    # 27. Method Call Statement (e.g., setDefaultCloseOperation(...); setBounds(...); contentPane.setBorder(...); frame.setVisible(true);)
    elif RE_METHOD_CALL.match(clean):
        mc = RE_METHOD_CALL.match(clean)
        assert mc is not None
        recv, mname, args = (mc.group(1) or "").strip(), mc.group(2), mc.group(3).strip()
        cat = "ui_config" if mname in API_METHOD_KNOWLEDGE else "method_call"
        if "ofVirtual" in clean or mname == "submit":
            cid = "java21_virtual_threads"
        elif mname in ("add", "addFirst", "addLast", "remove", "put"):
            cid = "collections"
        else:
            cid = "oop_classes" if recv else "methods"

        if mname in API_METHOD_KNOWLEDGE:
            m_sum, m_hood, m_ana = API_METHOD_KNOWLEDGE[mname]
            target_prefix = f"對物件 `{recv}` " if recv else "對目前視窗／物件自身（隱含 `this.`）"
            explain = f"【呼叫 `{recv + '.' if recv else ''}{mname}({args})`】{target_prefix}執行設定或動作：{m_sum}"
            if mname == "setBounds" and len([x for x in args.split(",") if x.strip()]) == 4:
                nums = [x.strip() for x in args.split(",")]
                explain += f" 本行具體數值為：左距 X=`{nums[0]}`px、上距 Y=`{nums[1]}`px、寬度=`{nums[2]}`px、高度=`{nums[3]}`px。"
            under_the_hood = m_hood
            analogy = m_ana
        elif mname == "add" and recv:
            explain = f"【加入元素／元件 `{recv}.add({args})`】把 `{args}` 加進容器 `{recv}` 中；若是 Swing 面板（如 `JPanel`），這代表把按鈕／標籤等元件正式擺到畫面上；若是 `List` 集合，則代表把資料附加到清單尾端。"
            under_the_hood = "此呼叫會修改 Heap 中 `{recv}` 內部的子元件清單或元素陣列；Swing 面板只有在呼叫 `.add(...)` 之後，該元件才會被繪製出來。"
            analogy = f"就像把一張貼紙或零件正式貼到 `{recv}` 看板上。"
        else:
            m_sum, m_hood = _infer_camel_verb_hint(mname, recv, args)
            explain = f"【方法呼叫】{m_sum}"
            under_the_hood = m_hood
            analogy = f"就像按下 `{recv or '這個物件'}` 身上標示「{mname}」的功能鍵來執行指定任務。"

        syntax_breakdown = []
        if recv:
            syntax_breakdown.append({"token": recv, "role": "呼叫對象（接收者）", "detail": f"要操作哪一個物件實體或類別（此處為 `{recv}`）"})
        else:
            syntax_breakdown.append({"token": "(隱含 this)", "role": "呼叫對象", "detail": "省略物件前綴時，代表呼叫目前這個類別自身（或繼承自父類別如 JFrame）的方法"})
        syntax_breakdown.append({"token": f"{mname}(...)", "role": "方法名稱", "detail": "實際觸發執行的行為指令"})
        if args:
            syntax_breakdown.append({"token": args, "role": "傳入參數", "detail": _describe_expression(args) if "," not in args else f"依序傳入 {len(args.split(','))} 個參數設定：`{args}`"})

        fc_spec = {
            "kind": "process",
            "label": f"{(recv + '.') if recv else ''}{mname}()",
            "sublabel": args[:38] if args else "執行方法",
        }

    # 28. break / continue
    elif clean in ("break;", "continue;"):
        cat, cid = "loop", "loops"
        if clean == "break;":
            explain = "【跳出控制 `break;`】立即中止目前所在的最內層迴圈或 `switch` 區塊，直接往下執行區塊之後的程式碼。"
            under_the_hood = "只會跳出一層迴圈；若有多層巢狀迴圈，外層仍會繼續執行。"
            analogy = "就像已經找到要找的鑰匙，立刻停止翻箱倒櫃直接出門。"
        else:
            explain = "【跳過本輪 `continue;`】略過本次迴圈剩下的敘述，直接跳回迴圈頂端開始下一輪檢查與執行。"
            under_the_hood = "在 `for` 迴圈中執行 `continue;` 前仍會先執行步進更新（例如 `i++`）。"
            analogy = "就像批改考卷遇到缺考空白卷，直接跳過改下一張。"
        syntax_breakdown = [{"token": clean, "role": "流程跳轉關鍵字", "detail": "改變迴圈或分支的執行流向"}]

    # 29. Smart Structural Fallback (NEVER output a bare "執行程式敘述 ...")
    else:
        cat, cid = "statement", "methods"
        tokens_hint: list[dict[str, str]] = []
        if "->" in clean:
            cid = "lambda_stream"
            explain = f"【Lambda 表達式敘述】使用箭頭語法 `->` 定義一段精簡的匿名函式邏輯（`{clean}`），將左側輸入參數直接對應到右側執行內容。"
            under_the_hood = "JVM 會透過 `invokedynamic` 動態綁定函式式介面，比傳統匿名內部類別更省記憶體與啟動時間。"
            analogy = "就像把一張完整函式說明書濃縮成「輸入 → 輸出」的一行捷徑指令。"
            tokens_hint.append({"token": "->", "role": "Lambda 箭頭", "detail": "左側為參數、右側為實作邏輯"})
        elif "new " in clean:
            cid = "oop_classes"
            explain = f"【建立新物件敘述】在敘述 `{clean}` 中透過 `new` 關鍵字於 Heap 堆積記憶體建立新物件實體並立即使用。"
            under_the_hood = "執行 `new` 時 JVM 會配置 Heap 空間並呼叫對應建構子初始化物件。"
            analogy = "就像現場新組裝一個工具實體立刻投入運作。"
            tokens_hint.append({"token": "new", "role": "物件配置關鍵字", "detail": "在 Heap 建立新實體"})
        else:
            explain = f"【程式敘述解析】此行 `{clean}` 屬於區塊內的執行步驟（承接上一行敘述或傳遞參數給外層呼叫），JVM 會依目前作用域內的變數狀態由左至右求值執行。"
            under_the_hood = "Java 編譯器會將多行串聯或區塊內的敘述統一編譯成依序執行的 JVM 位元組碼指令。"
            analogy = "就像食譜中一個承上啟下的細部操作步驟。"
        syntax_breakdown = tokens_hint or [{"token": clean[:48], "role": "敘述片段", "detail": "屬於目前區塊邏輯的一部分"}]
        fc_spec = {"kind": "process", "label": clean[:32], "sublabel": "區塊敘述執行"}

    return {
        "line_no": line_no,
        "code": raw.rstrip(),
        "category": cat,
        "concept_id": cid,
        "beginner_explain": explain,
        "syntax_breakdown": syntax_breakdown,
        "under_the_hood": under_the_hood,
        "analogy": analogy,
        "_fc_spec": fc_spec,
    }


# ---------------------------------------------------------------------------
# 2. Segment / Block-Level Deep Narrative Builder ("每段程式碼都要有深入詳細的敘述分析解釋")
# ---------------------------------------------------------------------------

def build_code_sections(
    lines: list[str],
    line_explanations: list[dict[str, Any]],
    class_diagram: dict[str, Any],
) -> list[dict[str, Any]]:
    """Group the entire Java file into meaningful logical code sections, each with deep narrative analysis."""
    if not line_explanations:
        return []

    sections: list[dict[str, Any]] = []
    sec_seq = 1

    def add_section(
        badge: str,
        title: str,
        items: list[dict[str, Any]],
        purpose: str,
        deep_analysis: str,
        design_why: str,
    ) -> None:
        nonlocal sec_seq
        if not items:
            return
        sections.append({
            "id": f"sec_{sec_seq}",
            "badge": badge,
            "title": title,
            "start_line": items[0]["line_no"],
            "end_line": items[-1]["line_no"],
            "line_nos": [it["line_no"] for it in items],
            "purpose": purpose,
            "deep_analysis": deep_analysis,
            "design_why": design_why,
        })
        sec_seq += 1

    # Section A: package + imports
    pkg_imp = [it for it in line_explanations if it["category"] in ("package", "import")]
    if pkg_imp:
        joined = "\n".join(it["code"] for it in pkg_imp)
        libs = []
        if "javax.swing" in joined:
            libs.append("Swing 視窗元件庫（JFrame / JPanel / 邊框與控制項）")
        if "java.awt" in joined:
            libs.append("AWT 繪圖與事件佇列（EventQueue / Layout）")
        if "java.util.concurrent" in joined:
            libs.append("併發執行緒排程工具（ExecutorService / Virtual Threads）")
        elif "java.util" in joined:
            libs.append("Java 集合與常用工具（List / ArrayList / Map）")
        if "java.io" in joined or "java.nio" in joined:
            libs.append("檔案與 I/O 處理工具")
        lib_str = "、".join(libs) if libs else "外部標準函式庫與自訂套件"
        add_section(
            "套件與外部依賴",
            f"套件宣告與函式庫匯入區（共 {len(pkg_imp)} 行）",
            pkg_imp,
            f"在檔案最上方宣告所屬命名空間並引入 {lib_str}，為下方程式碼備妥所有需要使用的現成類別。",
            f"這一段負責建立編譯期的「類別名稱索引」：匯入後你在下方可直接寫短名稱（例如 `JPanel`、`EventQueue`、`List`），不必每次寫完整路徑（如 `javax.swing.JPanel`）。本段共宣告／匯入了 {len(pkg_imp)} 個項目，決定了這個程式所仰賴的核心工具生態。",
            "新手常誤以為 `import` 越多程式越慢——其實 `import` 只在編譯時期幫編譯器找類別，完全不會把未使用的套件塞進執行期記憶體。",
        )

    # Section B: Top-level Records / Sealed Interfaces (Java 21 data models)
    top_models = [it for it in line_explanations if it["category"] == "record" or (it["category"] == "class" and "sealed" in it["code"])]
    if top_models:
        names = [e["name"] for e in class_diagram.get("entities", []) if e["kind"] in ("record", "sealed interface", "sealed class")]
        add_section(
            "Java 21 資料模型",
            f"現代不可變資料與密封階層定義（{'、'.join(names) or 'Record / Sealed'}）",
            top_models,
            "以 Java SE 21 現代語法精簡定義領域資料模型與合法的子型別集合，取代過去動輒上百行的傳統 POJO 樣板碼。",
            "這一段結合了 `sealed` 密封邊界與 `record` 不可變載體：每一種資料形態的欄位結構在誕生那一刻就鎖定不可竄改，且編譯器精確掌握所有合法的子類別清單，使後續的模式比對 `switch` 能享受編譯期窮舉防呆檢查。",
            "在現代 Java SE 21 開發中，優先用 `record` 表達純資料（Data Carrier），並用 `sealed` 限定有限狀態集合，是最能大幅減少 Bug 的最佳實踐。",
        )

    # Partition remaining lines by class header/fields vs each constructor/method block
    used_lines = {it["line_no"] for it in pkg_imp} | {it["line_no"] for it in top_models}
    remaining = [it for it in line_explanations if it["line_no"] not in used_lines]

    # Walk remaining lines in order, tracking class header/fields and method/constructor blocks by brace depth
    class_and_fields: list[dict[str, Any]] = []
    block_groups: list[tuple[str, str, list[dict[str, Any]]]] = []  # (kind, header_code, items)

    # Map line_no -> brace delta from source
    brace_depth = 0
    in_block_kind: str | None = None
    in_block_header = ""
    in_block_start_depth = 0
    in_block_opened = False
    current_block_items: list[dict[str, Any]] = []

    exp_by_line = {it["line_no"]: it for it in remaining}
    for ln_no, raw in enumerate(lines, start=1):
        clean = re.sub(r"//.*", "", raw).strip()
        it = exp_by_line.get(ln_no)

        if it is not None:
            if in_block_kind is None:
                if it["category"] in ("constructor", "method"):
                    in_block_kind = it["category"]
                    in_block_header = it["code"].strip()
                    in_block_start_depth = brace_depth
                    in_block_opened = "{" in clean
                    current_block_items = [it]
                elif it["category"] in ("class", "field", "annotation"):
                    class_and_fields.append(it)
                else:
                    current_block_items.append(it)
            else:
                current_block_items.append(it)

        if in_block_kind is not None and not in_block_opened and "{" in clean:
            in_block_opened = True

        brace_depth += clean.count("{") - clean.count("}")

        if in_block_kind is not None and in_block_opened and brace_depth <= in_block_start_depth:
            block_groups.append((in_block_kind, in_block_header, current_block_items))
            in_block_kind = None
            in_block_header = ""
            in_block_opened = False
            current_block_items = []

    if in_block_kind is not None and current_block_items:
        block_groups.append((in_block_kind, in_block_header, current_block_items))
    elif current_block_items:
        block_groups.append(("snippet", "主程式片段", current_block_items))

    # Section C: Class blueprint & Member Fields
    if class_and_fields:
        cls_item = next((x for x in class_and_fields if x["category"] == "class"), None)
        fld_items = [x for x in class_and_fields if x["category"] == "field"]
        cls_code = cls_item["code"].strip() if cls_item else ""
        is_jframe = "extends JFrame" in cls_code or any("JPanel" in x["code"] or "JFrame" in x["code"] for x in fld_items)
        fld_names = [re.findall(r"\b(\w+)\s*(?:=|;)", x["code"])[-1] for x in fld_items if re.findall(r"\b(\w+)\s*(?:=|;)", x["code"])]

        if is_jframe:
            purpose = "定義桌面視窗主類別藍圖（繼承自 Swing `JFrame`）並宣告整個視窗存活期間要共用的成員欄位（例如主面板 `contentPane` 與元件參考）。"
            deep_analysis = (
                f"這一段建立了視窗類別的「骨架與內部狀態欄位」"
                + (f"（包含欄位：`{'`、`'.join(fld_names)}`）" if fld_names else "")
                + "。透過繼承 `JFrame`，這個類別天生就擁有作業系統標題列、邊框縮放、關閉按鈕與畫面繪製能力；"
                "而宣告在類別層級的 `private` 成員欄位會跟隨視窗物件一起存在於 Heap 記憶體，作為建構子與日後按鈕事件之間溝通的橋樑。"
            )
            design_why = "為什麼 `private JPanel contentPane;` 要寫在類別開頭而不是寫在建構子裡？因為寫在建構子裡的區域變數在建構子跑完就會被 Stack 銷毀；寫成類別成員欄位，整個視窗的任何事件方法之後才能繼續操作或動態更新這塊面板！"
        else:
            purpose = "定義類別設計藍圖與物件核心成員欄位，決定每個物件實體要封裝保存哪些狀態資料。"
            deep_analysis = (
                f"類別開頭負責宣告物件的「資料結構藍圖」"
                + (f"，共定義了 {len(fld_items)} 個成員欄位（`{'`、`'.join(fld_names)}`）" if fld_items else "")
                + "。每當外部程式使用 `new` 建立物件實體時，JVM 會為這些欄位在 Heap 堆積區配置專屬空間並賦予預設值，隨後交由建構子與方法操作。"
            )
            design_why = "物件導向強調「資料封裝（Encapsulation）」：欄位優先標示為 `private`，只透過公開方法對外互動，才能確保物件狀態永遠合法可控。"

        add_section(
            "類別藍圖與狀態欄位",
            "類別宣告與成員欄位定義區",
            class_and_fields,
            purpose,
            deep_analysis,
            design_why,
        )

    # Section D+: Each Constructor or Method Block gets its own dedicated deep narrative analysis!
    for bkind, bheader, bitems in block_groups:
        body_code = "\n".join(x["code"] for x in bitems)
        if "main(" in bheader:
            if "invokeLater" in body_code:
                add_section(
                    "程式啟動入口",
                    "主程式入口 main()：安全啟動 Swing 桌面視窗（EDT 排程）",
                    bitems,
                    "作為整個程式的起跑點，將建立並顯示主視窗的動作安全交棒給 Swing 專屬的事件派發執行緒（EDT）。",
                    "執行流程共分三步：① JVM 啟動後進入 `main()` → ② 呼叫 `EventQueue.invokeLater(...)` 將一段 `Runnable` 工作放進 Swing UI 事件佇列 → ③ 等 EDT 執行緒接手後，在 `try-catch` 保護區內透過 `new` 建立視窗實體並呼叫 `frame.setVisible(true)` 顯示於螢幕；若啟動期間發生異常則由 `catch` 印出堆疊追蹤便於除錯。",
                    "Swing 規定所有畫面建立與元件更新都應放在 EDT 單一執行緒中執行，這就是為什麼 WindowBuilder 與標準 Swing 範本一律在 `main()` 使用 `EventQueue.invokeLater`！",
                )
            else:
                has_loop = any(x["category"] == "loop" for x in bitems)
                has_if = any(x["category"] == "decision" for x in bitems)
                has_new = "new " in body_code
                has_vt = "VirtualThread" in body_code or "ofVirtual" in body_code
                steps_desc = []
                if has_new:
                    steps_desc.append("透過 `new` 在 Heap 建立物件或集合實體並由 Stack 變數指向它")
                if has_vt:
                    steps_desc.append("以 Java 21 虛擬執行緒池併發派發輕量任務並由 try-with-resources 自動回收")
                if has_loop:
                    steps_desc.append("透過迴圈反覆走訪或累積計算結果")
                if has_if:
                    steps_desc.append("依據條件／模式比對分流決定執行路徑")
                if "System.out" in body_code:
                    steps_desc.append("將運算成果印出至主控台驗證結果")
                narrative = "這段 `main()` 串起了整個程式的實際執行劇本：" + ("，接著".join(steps_desc) if steps_desc else "依序初始化變數並呼叫輔助方法完成任務") + "。你可以直接切換到「🧠 Stack/Heap 動畫」與「🔀 執行流程圖」分頁，一步一步目視觀察這段主流程如何改動記憶體！"
                add_section(
                    "程式啟動入口",
                    "主程式進入點 main() 執行流程分析",
                    bitems,
                    "驅動整個 Java 程式由上往下執行的主控台流程，負責準備資料、呼叫核心邏輯並呈現執行結果。",
                    narrative,
                    "建議保持 `main()` 簡潔易讀，把複雜運算拆成獨立方法或類別，讓主流程像故事大綱一樣一目了然。",
                )
        elif bkind == "constructor":
            ctor_name = re.search(r"(\w+)\s*\(", bheader)
            cname = ctor_name.group(1) if ctor_name else "建構子"
            is_swing_init = any(k in body_code for k in ("setBounds", "setContentPane", "JPanel", "setDefaultCloseOperation", "setLayout"))
            if is_swing_init:
                steps = []
                if "setDefaultCloseOperation" in body_code:
                    steps.append("設定關閉視窗時自動終止程式（`EXIT_ON_CLOSE`）")
                if "setBounds" in body_code or "setSize" in body_code:
                    steps.append("設定視窗出現在螢幕上的座標位置與寬高尺寸")
                if "new JPanel" in body_code:
                    steps.append("在 Heap 建立主畫布 `contentPane = new JPanel()`")
                if "setBorder" in body_code:
                    steps.append("加上四周留白內邊距（`EmptyBorder`）讓排版美觀")
                if "setContentPane" in body_code:
                    steps.append("把這塊面板掛載為視窗的主要內容畫布")
                if "setLayout" in body_code:
                    steps.append("指定版面配置管理員決定內部元件如何擺放")
                if ".add(" in body_code:
                    steps.append("將按鈕、標籤或輸入框元件逐一組裝進面板")
                add_section(
                    "視窗建構初始化",
                    f"建構子 {cname}()：視窗外觀、主面板與元件組裝流程",
                    bitems,
                    f"每當外部執行 `new {cname}()` 時，自動依序完成整個視窗框架的外觀規格、畫布建立與 UI 元件擺設。",
                    "本建構子採取標準 Swing 視窗組裝順序：" + " → ".join(steps or ["初始化視窗屬性與內部元件"]) + "。每一行彼此有明確先後依賴——必須先 `new JPanel()` 建立實體，才能對 `contentPane` 呼叫 `setBorder()`、`setLayout()` 並透過 `setContentPane(contentPane)` 掛回視窗。",
                    "切記不要在 `contentPane = new JPanel();` 之前操作 `contentPane`，否則它仍是 `null` 會立刻拋出 `NullPointerException`！",
                )
            else:
                add_section(
                    "物件建構初始化",
                    f"建構子 {cname}()：新物件出生初始化流程",
                    bitems,
                    f"在 `new {cname}(...)` 建立新物件的瞬間自動執行，負責把外部傳入的初始參數安全寫入物件欄位。",
                    f"這段建構子確保每個誕生在 Heap 的 `{cname}` 物件一開始就處於完整、合法的初始狀態（共包含 {len(bitems)} 行初始化動作），避免產生欄位殘缺的半成品物件。",
                    "建構子沒有回傳型別且名稱必須與類別完全相同；透過 `this.欄位 = 參數` 可清楚區分物件欄位與傳入參數。",
                )
        elif bkind == "method":
            mm = RE_METHOD.match(bheader)
            mname = mm.group(3) if mm else "自訂方法"
            ret_t = mm.group(2).strip() if mm else "結果"
            has_switch = "switch" in body_code
            add_section(
                "核心方法邏輯",
                f"方法 {mname}() 深度邏輯分析（回傳 {ret_t}）",
                bitems,
                f"將一段具獨立意義的任務封裝成可重複呼叫的 `{mname}()` 方法，輸入參數後計算並回傳 `{ret_t}`。",
                (
                    f"方法 `{mname}()` 運用了 Java 21 Pattern Matching `switch`，依傳入物件的實際型別與 `when` 守衛條件精準分流回傳對應描述，取代層層巢狀 `if-else` 與危險的手動強制轉型。"
                    if has_switch
                    else f"這段方法包含 {len(bitems)} 個步驟：接收呼叫端傳入的參數後，依序執行內部運算、條件判斷或資料處理，最後透過 `return` 將結果回傳（或直接更新物件狀態）。"
                ),
                "把單一職責的邏輯獨立成方法，不只大幅減少重複程式碼，也方便單獨測試與日後修改維護。",
            )
        else:
            add_section(
                "核心程式邏輯",
                f"程式碼執行段落分析（第 {bitems[0]['line_no']} ~ {bitems[-1]['line_no']} 行）",
                bitems,
                "依序執行資料宣告、邏輯運算與結果輸出。",
                f"這段程式碼共 {len(bitems)} 個有效執行步驟，從初始化資料狀態開始，依序套用運算與控制流程產生最終輸出結果。",
                "建議搭配下方逐行語法拆解與右側 Stack/Heap 記憶體動畫對照閱讀，能最快建立程式執行時的畫面感。",
            )

    return sections
