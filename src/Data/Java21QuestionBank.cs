using System.Collections.Generic;
using Java21VisualTutorWpf.Models;

namespace Java21VisualTutorWpf.Data
{
    public static class Java21QuestionBank
    {
        public static readonly Dictionary<string, ConceptExercise> ConceptExercises;
        public static readonly List<QuizQuestion> QuestionBankSeed;

        static Java21QuestionBank()
        {
            ConceptExercises = new Dictionary<string, ConceptExercise>();
            AddExercise("variables_types",
                "【專題練習】變數與基本型別 vs. 參考型別記憶體差異",
                "區分 int / double / boolean 基本型別（存值於 Stack）與 String 參考型別（存物件於 Heap），並注意整數相除與字串 .equals() 比較。",
@"public class PrimitiveVsRefDemo {
    public static void main(String[] args) {
        int score = 95;
        double average = 95.0 / 2;
        boolean passed = score >= 60;
        String name = ""林小華"";
        if (passed && ""林小華"".equals(name)) {
            System.out.println(name + "" 及格！平均分數="" + average);
        }
    }
}");
            AddExercise("var_inference",
                "【專題練習】var 區域型別推斷與靜態強型別規則",
                "掌握 var 僅能用於具初始值的區域變數，編譯期會鎖定實際靜態型別，不會變成弱型別動態變數。",
@"import java.util.List;

public class VarInferenceDemo {
    public static void main(String[] args) {
        var course = ""Java SE 21 視覺化實戰"";
        var hours = 18;
        var topics = List.of(""var"", ""record"", ""switch"");
        System.out.println(course + "" 共 "" + hours + "" 小時，主題="" + topics);
    }
}");
            AddExercise("control_flow",
                "【專題練習】條件判斷 if / else if / else 與短路邏輯",
                "掌握互斥分支順序、&& / || 短路求值（Short-circuit）與避免條件重疊造成的邏輯死碼。",
@"public class GradeDecisionDemo {
    public static void main(String[] args) {
        int score = 84;
        String grade;
        if (score >= 90) {
            grade = ""A 優等"";
        } else if (score >= 80) {
            grade = ""B 良好"";
        } else if (score >= 60) {
            grade = ""C 及格"";
        } else {
            grade = ""D 需補強"";
        }
        System.out.println(""分數 "" + score + "" 評等："" + grade);
    }
}");
            AddExercise("loops",
                "【專題練習】迴圈控制 for / for-each / break 與 continue",
                "掌握計數型 for 的三要素（初值、條件、步進）、迴圈邊界 off-by-one 防錯以及 break/continue 差異。",
@"public class LoopAccumulatorDemo {
    public static void main(String[] args) {
        int sum = 0;
        for (int i = 1; i <= 5; i++) {
            if (i == 3) {
                continue;
            }
            sum += i * 10;
            System.out.println(""累加第 "" + i + "" 輪，sum="" + sum);
        }
        System.out.println(""跳過第 3 輪後的總和="" + sum);
    }
}");
            AddExercise("methods",
                "【專題練習】方法封裝、參數傳遞、重載與回傳值",
                "理解方法簽章（名稱＋參數列）、Stack 方法幀建立與回收、方法重載（Overloading）以及 return 回傳機制。",
@"public class PriceMethodDemo {
    static int calcPrice(int unitPrice, int qty) {
        return calcPrice(unitPrice, qty, 0);
    }

    static int calcPrice(int unitPrice, int qty, int discount) {
        return unitPrice * qty - discount;
    }

    public static void main(String[] args) {
        int total = calcPrice(250, 3, 50);
        System.out.println(""折扣後應付金額="" + total);
    }
}");
            AddExercise("oop_classes",
                "【專題練習】類別藍圖、private 封裝、建構子與 Heap 物件",
                "搞懂 class 藍圖與 new 實體的差別、private 欄位封裝、this 關鍵字，以及 Stack 參考指向 Heap 物件。",
@"public class BankAccount {
    private String owner;
    private int balance;

    public BankAccount(String owner, int balance) {
        this.owner = owner;
        this.balance = balance;
    }

    public void deposit(int amount) {
        if (amount > 0) {
            this.balance += amount;
        }
    }

    public static void main(String[] args) {
        BankAccount acc = new BankAccount(""王小美"", 1000);
        acc.deposit(500);
        System.out.println(acc.owner + "" 目前餘額="" + acc.balance);
    }
}");
            AddExercise("oop_inheritance",
                "【專題練習】繼承 extends、介面 implements 與 @Override 多型",
                "理解介面行為契約、子類別覆寫（@Override）以及父型別參考指向子類別實體時的執行期動態綁定（多型）。",
@"interface Notifier {
    String send(String msg);
}

class EmailNotifier implements Notifier {
    @Override
    public String send(String msg) {
        return ""[Email] "" + msg;
    }
}

public class PolymorphismDemo {
    public static void main(String[] args) {
        Notifier n = new EmailNotifier();
        System.out.println(n.send(""訂單已成立""));
    }
}");
            AddExercise("collections",
                "【專題練習】集合框架 List / Map / Set 實務選型與操作",
                "區分 ArrayList（有序可重複）、HashSet（不重複去重）與 HashMap（鍵值對 O(1) 快速查表）及不可變集合限制。",
@"import java.util.ArrayList;
import java.util.HashMap;

public class CollectionCatalogDemo {
    public static void main(String[] args) {
        var cart = new ArrayList<String>();
        cart.add(""Java 21 實戰書"");
        cart.add(""機械鍵盤"");
        var stock = new HashMap<String, Integer>();
        stock.put(""Java 21 實戰書"", 12);
        System.out.println(""購物車="" + cart + "" | 庫存="" + stock.get(""Java 21 實戰書""));
    }
}");
            AddExercise("exceptions",
                "【專題練習】例外處理 try / catch / finally 與主動防呆 throw",
                "掌握 try 保護區、catch 精準攔截順序、finally 必經清理，以及透過 throw 提早拒絕非法參數。",
@"public class SafeDivideDemo {
    static int divide(int a, int b) {
        if (b == 0) {
            throw new IllegalArgumentException(""除數不可為 0"");
        }
        return a / b;
    }

    public static void main(String[] args) {
        try {
            int ans = divide(100, 0);
            System.out.println(""結果="" + ans);
        } catch (IllegalArgumentException e) {
            System.out.println(""攔截錯誤："" + e.getMessage());
        } finally {
            System.out.println(""finally 資源收尾完成"");
        }
    }
}");
            AddExercise("generics",
                "【專題練習】泛型型別安全 <T>：編譯期防呆告別轉型失敗",
                "理解泛型類別 Box<T> 如何把型別檢查提前到編譯階段，消除手動強制轉型與執行期 ClassCastException。",
@"class Box<T> {
    private final T value;

    public Box(T value) {
        this.value = value;
    }

    public T getValue() {
        return value;
    }
}

public class GenericBoxDemo {
    public static void main(String[] args) {
        Box<String> titleBox = new Box<>(""Java SE 21 泛型"");
        Box<Integer> countBox = new Box<>(42);
        System.out.println(titleBox.getValue() + "" / 數量="" + countBox.getValue());
    }
}");
            AddExercise("lambda_stream",
                "【專題練習】Lambda 表達式與 Stream 宣告式資料流水線",
                "掌握 Stream 的惰性求值（Lazy Evaluation）、無副作用特性（不修改原集合）與 filter → map → toList 串接。",
@"import java.util.List;

public class StreamPipelineDemo {
    public static void main(String[] args) {
        var prices = List.of(120, 450, 80, 990, 320);
        var discounted = prices.stream()
            .filter(p -> p >= 300)
            .map(p -> p * 0.9)
            .toList();
        System.out.println(""滿 300 打九折結果="" + discounted);
    }
}");
            AddExercise("optional_null",
                "【專題練習】Optional<T> 優雅處理可能為空的查詢結果",
                "學會以 Optional.ofNullable / map / orElse 取代層層 if (x != null) 巢狀判斷，安全杜絕 NullPointerException。",
@"import java.util.Optional;

public class OptionalLookupDemo {
    static Optional<String> findNickname(String userId) {
        if (""U001"".equals(userId)) {
            return Optional.of(""Java大師"");
        }
        return Optional.empty();
    }

    public static void main(String[] args) {
        String display = findNickname(""U999"")
            .map(name -> ""VIP-"" + name)
            .orElse(""訪客使用者"");
        System.out.println(""顯示名稱="" + display);
    }
}");
            AddExercise("text_blocks",
                "【專題練習】Text Blocks 三引號多行文字區塊與 .formatted()",
                "掌握 \"\"\" 開頭必須換行、結尾三引號控制共同縮排（Incidental Whitespace）以及搭配 .formatted() 產生乾淨 JSON/SQL。",
@"public class TextBlockJsonDemo {
    public static void main(String[] args) {
        String payload = """"""
                {
                  ""course"": ""%s"",
                  ""version"": %d,
                  ""lts"": true
                }
                """""".formatted(""Java SE 21"", 21);
        System.out.println(payload);
    }
}");
            AddExercise("java21_record",
                "【專題練習】Java 21 Record 不可變資料載體與 Compact Constructor",
                "掌握 record 自動產生 final 欄位、無 get 前綴存取器、值語意 equals/hashCode 以及緊湊建構子參數驗證。",
@"record OrderItem(String product, int qty, double price) {
    public OrderItem {
        if (qty <= 0) {
            throw new IllegalArgumentException(""數量必須大於 0"");
        }
    }

    double subtotal() {
        return qty * price;
    }
}

public class RecordOrderDemo {
    public static void main(String[] args) {
        var item = new OrderItem(""藍牙耳機"", 2, 1290.0);
        System.out.println(item.product() + "" 小計="" + item.subtotal());
    }
}");
            AddExercise("java21_sealed",
                "【專題練習】Java 21 Sealed 密封型別階層（sealed + permits）",
                "理解 sealed + permits 如何精確鎖定合法子類別名單，子類別必須明確宣告為 final、sealed 或 non-sealed。",
@"sealed interface Payment permits CreditCard, CashPayment {}
record CreditCard(String last4, int amount) implements Payment {}
final class CashPayment implements Payment {
    final int amount;
    CashPayment(int amount) { this.amount = amount; }
}

public class SealedPaymentDemo {
    public static void main(String[] args) {
        Payment p = new CreditCard(""8899"", 1500);
        System.out.println(""已建立受密封保護之付款方式："" + p);
    }
}");
            AddExercise("java21_pattern_switch",
                "【專題練習】Java 21 Pattern Matching Switch + Record 解構 + when 守衛",
                "掌握 Java 21 switch 直接依型別與 Record 內部欄位解構分流、when 守衛條件以及搭配 sealed 免寫 default 的窮舉檢查。",
@"sealed interface Shape permits Circle, Rectangle {}
record Circle(double radius) implements Shape {}
record Rectangle(double width, double height) implements Shape {}

public class ShapePatternSwitchDemo {
    static String describe(Shape shape) {
        return switch (shape) {
            case Circle(double r) when r > 10 -> ""大型圓形，半徑="" + r;
            case Circle(double r) -> ""一般圓形，半徑="" + r;
            case Rectangle(double w, double h) -> ""矩形面積="" + (w * h);
        };
    }

    public static void main(String[] args) {
        Shape s1 = new Circle(12.5);
        Shape s2 = new Rectangle(4.0, 5.0);
        System.out.println(describe(s1));
        System.out.println(describe(s2));
    }
}");
            AddExercise("java21_sequenced",
                "【專題練習】Java 21 Sequenced Collections 統一頭尾操作與反轉檢視",
                "掌握 Java 21 新增的 getFirst() / getLast() / addFirst() / reversed()，理解 reversed() 回傳的是同步檢視（View）而非獨立拷貝。",
@"import java.util.ArrayList;

public class SequencedCollectionsDemo {
    public static void main(String[] args) {
        var stages = new ArrayList<String>();
        stages.add(""需求訪談"");
        stages.add(""系統開發"");
        stages.add(""上線部署"");
        stages.addFirst(""專案啟動"");
        String first = stages.getFirst();
        String last = stages.getLast();
        var rev = stages.reversed();
        System.out.println(""頭="" + first + "" | 尾="" + last);
        System.out.println(""反轉檢視="" + rev);
    }
}");
            AddExercise("java21_virtual_threads",
                "【專題練習】Java 21 Virtual Threads 虛擬執行緒與 Loom 高併發",
                "理解虛擬執行緒在遇到 I/O 阻塞時會自動卸載（Unmount）釋放載體 OS 執行緒，適合高併發 I/O 且不應放進傳統固定執行緒池重複使用。",
@"import java.util.concurrent.Executors;

public class VirtualThreadsDemo {
    public static void main(String[] args) {
        try (var executor = Executors.newVirtualThreadPerTaskExecutor()) {
            for (int i = 1; i <= 3; i++) {
                int taskId = i;
                executor.submit(() -> {
                    System.out.println(""虛擬執行緒執行 I/O 任務 #"" + taskId);
                });
            }
        }
        System.out.println(""所有虛擬執行緒任務皆已完成並自動關閉！"");
    }
}");

            // 54 Strictly Topic-Locked Questions (3 per concept x 18 concepts)
            QuestionBankSeed = new List<QuizQuestion>();

            // 1. variables_types
            AddQ("variables_types_1", "variables_types", 1,
                "在 Java 中比較兩個 `String` 變數的文字內容是否相同，為什麼應使用 `.equals()` 而非 `==`？",
                new[] {
                    "`==` 不能用在 String 上，編譯會直接報錯",
                    "`==` 比較的是 Stack 中的物件參考位址，而非 Heap 內的文字內容",
                    "`.equals()` 的執行速度永遠比 `==` 快 100 倍",
                    "`==` 只會比較字串的第一個字元"
                }, 1,
                "String 是參考型別，`==` 比較兩變數是否指向同一個 Heap 記憶體位址；比較文字內容必須使用 `.equals()` 或 `Objects.equals()`。");
            AddQ("variables_types_2", "variables_types", 1,
                "執行 `double avg = 95 / 2;` 與 `double avg2 = 95.0 / 2;` 的結果分別為何？",
                new[] {
                    "兩者皆為 47.5",
                    "avg 為 47.5，avg2 為 47.0",
                    "avg 為 47.0（先做整數除法截斷小數），avg2 為 47.5",
                    "兩者都會編譯失敗"
                }, 2,
                "Java 中兩個 `int` 相除（`95 / 2`）會先得到整數 `47`，之後才轉成 `double` 的 `47.0`；至少一邊是小數（`95.0 / 2`）才會保留 `47.5`。");
            AddQ("variables_types_3", "variables_types", 1,
                "關於 Java 基本型別（如 `int`, `boolean`）與參考型別（如 `String`, `ArrayList`）在記憶體中的儲存方式，何者正確？",
                new[] {
                    "區域基本型別變數直接將數值存在 Stack；參考型別則在 Stack 存位址、物件實體存在 Heap",
                    "基本型別與參考型別全部只存在硬碟中",
                    "基本型別預設值永遠是 `null`",
                    "基本型別可以使用 `new int()` 在 Heap 建立"
                }, 0,
                "區域基本型別變數直接存放真實數值在 Stack 方法幀中；參考型別變數在 Stack 存放門牌指標，指向 Heap 內的實際物件實體。");

            // 2. var_inference
            AddQ("var_inference_1", "var_inference", 2,
                "使用 `var hours = 18;` 宣告區域變數後，如果下一行接著寫 `hours = \"十八\";`，會發生什麼事？",
                new[] {
                    "成功將 `hours` 動態轉成 String 型別",
                    "編譯失敗！因為 `var` 是編譯期型別推斷，此時 `hours` 已鎖定為強型別 `int`",
                    "編譯成功，但執行期拋出 NullPointerException",
                    "`hours` 會自動變成 `Object`"
                }, 1,
                "Java 的 `var` 並非 JavaScript 的動態弱型別；編譯器依初值 `18` 推斷出 `int` 後，該變數就永久具備 `int` 的靜態型別安全。");
            AddQ("var_inference_2", "var_inference", 2,
                "下列哪一種 `var` 寫法在 Java SE 21 中是「不合法」且無法編譯的？",
                new[] {
                    "`var list = new ArrayList<String>();`（方法內區域變數）",
                    "`for (var item : list)`（for-each 迴圈變數）",
                    "`var name = null;` 或將 `var` 用作類別成員欄位／方法參數型別",
                    "`try (var ex = Executors.newVirtualThreadPerTaskExecutor())`"
                }, 2,
                "`var` 只能用於具明確非 `null` 初始值的區域變數（包含迴圈變數與 try-with-resources），不可用於成員欄位、方法參數、回傳型別或 `var x = null;`。");
            AddQ("var_inference_3", "var_inference", 2,
                "宣告 `var topics = List.of(\"var\", \"record\");` 在執行期會降低 Java 程式效能嗎？",
                new[] {
                    "不會，型別推斷完全發生在編譯階段，產生的位元組碼與手寫完整型別完全相同",
                    "會，因為 JVM 每執行一行都要重新猜測一次型別",
                    "會多佔用 2 倍 Heap 記憶體",
                    "只有在 JDK 21 以前會變慢"
                }, 0,
                "`var` 屬於純編譯期語法糖，編譯完成後的 `.class` 檔案與明確寫出 `List<String>` 一模一樣，零執行期負擔。");

            // 3. control_flow
            AddQ("control_flow_1", "control_flow", 1,
                "在 `if (user != null && user.isActive())` 判斷式中，若 `user` 為 `null` 時為何不會拋出 `NullPointerException`？",
                new[] {
                    "因為 Java 會自動忽略所有 NullPointerException",
                    "因為 `&&` 具備短路求值（Short-circuit）特性，左側為 `false` 時會直接跳過不執行右側",
                    "因為 `!=` 運算子會把 `null` 變成空物件",
                    "因為 `isActive()` 永遠回傳 `false`"
                }, 1,
                "`&&` 左側 `user != null` 為 `false` 時整個條件必然為假，JVM 會立刻短路不再求值右側 `user.isActive()`，是極重要的防呆寫法。");
            AddQ("control_flow_2", "control_flow", 1,
                "在 `if (score >= 60) ... else if (score >= 90) ...` 的錯誤順序下，當 `score = 95` 時會進入哪一個分支？",
                new[] {
                    "會同時進入兩個分支",
                    "會直接跳到 `else`",
                    "只會進入第一個 `score >= 60` 分支，導致 `score >= 90` 永遠無法被執行",
                    "編譯器會自動幫你對調順序"
                }, 2,
                "`if / else if` 由上而下依序比對且只命中第一個成立的分支，因此條件較嚴格的區間（`>= 90`）必須放在較寬鬆區間（`>= 60`）之前。");
            AddQ("control_flow_3", "control_flow", 1,
                "相較於多組各自獨立的 `if (...)` 敘述，`if / else if / else` 結構的主要語意保證為何？",
                new[] {
                    "保證整組條件中「恰好只會執行其中一條分支」，避免重複觸發並提升可讀性",
                    "保證每條分支都會依序執行一次",
                    "不需要布林條件即可執行",
                    "只能在迴圈內部使用"
                }, 0,
                "`if / else if / else` 表達互斥決策樹，一旦某條條件命中就立即跳過剩餘分支；`else` 則作為保底分支確保覆蓋所有剩餘情況。");

            // 4. loops
            AddQ("loops_1", "loops", 1,
                "在 `for (int i = 1; i <= 5; i++)` 中，若於 `i == 3` 時執行 `continue;`，與執行 `break;` 的差別為何？",
                new[] {
                    "`continue` 結束整個迴圈；`break` 只跳過第 3 輪",
                    "`continue` 只跳過第 3 輪剩餘敘述並繼續跑 4、5；`break` 則立刻中止整個迴圈不再跑 4、5",
                    "兩者效果完全相同",
                    "`continue` 會讓整個 Java 程式立刻結束"
                }, 1,
                "`continue` 是「跳過本輪、進入下一輪」；`break` 則是「直接跳出整個最內層迴圈」。");
            AddQ("loops_2", "loops", 1,
                "在 `for (int i = 1; i <= 5; i++)` 正常結束離開迴圈後，最後促使條件變為 `false` 的 `i` 值是多少？",
                new[] {
                    "4",
                    "5",
                    "6（i 遞增到 6 時檢查 6 <= 5 為 false 才結束）",
                    "0"
                }, 2,
                "第 5 輪（`i = 5`）跑完後會先執行步進 `i++` 變成 `6`，接著檢查 `6 <= 5` 不成立才正式結束迴圈。");
            AddQ("loops_3", "loops", 2,
                "使用增強型 `for (String s : list)` 走訪 `ArrayList` 時，若在迴圈內直接呼叫 `list.remove(s)` 通常會發生什麼問題？",
                new[] {
                    "執行期拋出 `ConcurrentModificationException`（走訪期間結構被修改）",
                    "會自動跳過所有偶數元素",
                    "完全沒有任何風險",
                    "會把清單反轉排序"
                }, 0,
                "`for-each` 底層使用 `Iterator`，走訪期間直接修改集合大小會觸發快速失敗（fail-fast）；安全刪除應使用 `list.removeIf(...)` 或 `Iterator.remove()`。");

            // 5. methods
            AddQ("methods_1", "methods", 1,
                "在同一個類別定義 `calcPrice(int unit, int qty)` 與 `calcPrice(int unit, int qty, int discount)` 稱為方法重載（Overloading），判斷合法重載的依據為何？",
                new[] {
                    "只要回傳型別不同即可，參數列可完全相同",
                    "方法名稱相同，但參數的「數量、型別或順序」必須不同",
                    "必須一個是 public、一個是 private",
                    "方法名稱必須加上編號如 calcPrice1、calcPrice2"
                }, 1,
                "方法重載（Overloading）的辨識依據是方法簽章（方法名＋參數清單的個數／型別／順序），僅改變回傳型別無法構成重載。");
            AddQ("methods_2", "methods", 1,
                "每次呼叫一個 Java 方法時，JVM 在記憶體中會進行什麼操作？",
                new[] {
                    "在硬碟建立一個暫存文字檔",
                    "把整個類別重新編譯一次",
                    "在執行緒的 Stack 堆疊頂端推入一個獨立的方法幀（Stack Frame）存放參數與區域變數，結束時自動彈出釋放",
                    "把所有區域變數永久寫入 Heap 不再釋放"
                }, 2,
                "方法呼叫採後進先出（LIFO）的 Stack 幀管理，因此不同方法內的同名區域變數彼此完全隔離、互不干擾。");
            AddQ("methods_3", "methods", 2,
                "Java 的方法參數傳遞機制（不論傳基本型別還是物件參考）本質上是哪一種？",
                new[] {
                    "一律為 Pass-by-Value（傳值：基本型別複製數值、物件參考複製門牌位址）",
                    "一律為 Pass-by-Reference（傳參考）",
                    "字串傳參考、整數傳值",
                    "依變數是否為 final 決定"
                }, 0,
                "Java 永遠是 Pass-by-Value：傳遞物件時是複製「指向 Heap 物件的參考位址值」，因此方法內可修改該物件欄位，但重新指派參數本身不會影響外部變數。");

            // 6. oop_classes
            AddQ("oop_classes_1", "oop_classes", 2,
                "為何類別的成員欄位（如 `balance`、`contentPane`）通常建議宣告為 `private`，並搭配公開方法存取？",
                new[] {
                    "因為 Java 規定不寫 `private` 就不能編譯",
                    "落實「封裝（Encapsulation）」，防止外部隨意寫入不合法數值（如負數存款），可在方法內統一驗證保護狀態",
                    "加上 `private` 會讓物件記憶體減少一半",
                    "加上 `private` 才能用 `new` 建立物件"
                }, 1,
                "封裝隱藏內部狀態細節並強制透過驗證方法（如 `deposit(amount)` 或驗證 Setter）修改欄位，是維持物件資料一致性的核心原則。");
            AddQ("oop_classes_2", "oop_classes", 2,
                "在建構子 `public BankAccount(String owner, int balance)` 中，寫 `this.owner = owner;` 的主要用意是什麼？",
                new[] {
                    "建立一個名為 `this` 的新字串物件",
                    "呼叫父類別的 `owner()` 方法",
                    "明確區分「目前物件的成員欄位 `this.owner`」與「同名的建構子區域參數 `owner`」",
                    "把 `owner` 變成靜態常數"
                }, 2,
                "當參數名稱與成員欄位同名時，直接寫 `owner` 會指向參數本身（遮蔽效應）；加上 `this.` 才明確指涉 Heap 上該物件的成員欄位。");
            AddQ("oop_classes_3", "oop_classes", 2,
                "執行 `BankAccount acc = new BankAccount(\"王小美\", 1000);` 時，Stack 與 Heap 記憶體發生了什麼事？",
                new[] {
                    "物件實體與欄位配置在 Heap 堆積區，而 Stack 變數 `acc` 存放指向該 Heap 實體的參考位址",
                    "整個物件與欄位都放在 Stack，Heap 保持空白",
                    "`new` 不會配置記憶體，直到呼叫 `println` 才建立",
                    "`acc` 直接儲存字串 \"王小美\" 的位元組"
                }, 0,
                "理解 Stack（存區域變數與門牌參考）與 Heap（存 `new` 出的真實物件與欄位）分離，是掌握 OOP 參考與 GC 垃圾回收的基礎。");

            // 7. oop_inheritance
            AddQ("oop_inheritance_1", "oop_inheritance", 2,
                "寫成 `Notifier n = new EmailNotifier();`（父介面型別宣告，指向子類別實作物件），這展現了物件導向的哪項核心特性？",
                new[] {
                    "重載（Overloading）",
                    "多型（Polymorphism）：呼叫 `n.send(...)` 時會在執行期動態綁定到 `EmailNotifier` 的實作，方便未來抽換成 SMS 或 Line 通知",
                    "強制向下轉型",
                    "多重類別繼承"
                }, 1,
                "面向介面編程（Program to an interface）搭配執行期多型，讓呼叫端不需修改程式碼就能替換不同通知實作類別。");
            AddQ("oop_inheritance_2", "oop_inheritance", 2,
                "在子類別覆寫的方法上方加上 `@Override` 標註有什麼實際好處？",
                new[] {
                    "讓方法執行速度加快 2 倍",
                    "允許同時繼承兩個父類別",
                    "請編譯器檢查方法名稱與參數簽章是否確實與父類／介面一致，拼錯字時立刻在編譯期報錯",
                    "自動把 `private` 方法變成 `public`"
                }, 2,
                "`@Override` 是極佳的防呆安全網：若不小心拼錯方法名或寫錯參數型別，編譯器會立即提醒，避免悄悄寫成不相關的新方法。");
            AddQ("oop_inheritance_3", "oop_inheritance", 2,
                "在 Java 中，`class` 對於 `extends`（繼承類別）與 `implements`（實作介面）的數量限制為何？",
                new[] {
                    "一個類別最多只能 `extends` 1 個父類別（單一繼承），但可以 `implements` 多個介面",
                    "可以同時 `extends` 多個父類別，但只能 `implements` 1 個介面",
                    "兩者皆不限數量",
                    "Java 21 已移除 `implements` 關鍵字"
                }, 0,
                "Java 類別採單一繼承避免菱形繼承衝突，但透過實作多個介面（`implements A, B`）可彈性組合多種行為能力。");

            // 8. collections
            AddQ("collections_1", "collections", 2,
                "若需求是「透過商品名稱（Key）快速查詢庫存數量（Value）且不允許重複 Key」，最適合選用哪一種集合？",
                new[] {
                    "`ArrayList<String>`",
                    "`HashMap<String, Integer>`（鍵值對映射，平均 O(1) 快速查表）",
                    "`int[]` 固定陣列",
                    "`HashSet<Integer>`"
                }, 1,
                "`HashMap<K, V>` 專為鍵值對查詢設計；`ArrayList` 適合依索引順序存放，`HashSet` 適合不重複集合存在性檢查。");
            AddQ("collections_2", "collections", 2,
                "對 `List<String> items = List.of(\"A\", \"B\");` 執行 `items.add(\"C\");` 會發生什麼結果？",
                new[] {
                    "成功把 \"C\" 加入清單尾端",
                    "靜默忽略不加入也不報錯",
                    "執行期拋出 `UnsupportedOperationException`，因為 `List.of(...)` 回傳的是不可變清單",
                    "會自動轉型成 `ArrayList`"
                }, 2,
                "`List.of()`、`Set.of()`、`Map.of()` 建立的皆為不可變集合（Immutable）；若需後續增刪元素，請使用 `new ArrayList<>(List.of(...))`。");
            AddQ("collections_3", "collections", 2,
                "將同一筆字串 `\"Java\"` 連續加入 `ArrayList` 與 `HashSet` 各兩次後，兩者的 `.size()` 分別是多少？",
                new[] {
                    "`ArrayList` 為 2（允許重複）、`HashSet` 為 1（自動去重）",
                    "兩者皆為 2",
                    "兩者皆為 1",
                    "`HashSet` 會拋出例外"
                }, 0,
                "`List` 保留插入順序且允許重複元素；`Set` 依 `equals()` 與 `hashCode()` 確保每個元素唯一不重複。");

            // 9. exceptions
            AddQ("exceptions_1", "exceptions", 2,
                "在 `try { ... } catch (...) { ... } finally { ... }` 結構中，什麼時候會執行 `finally` 區塊？",
                new[] {
                    "只有在 `try` 發生例外時才會執行",
                    "無論 `try` 是否發生例外或有無進入 `catch`，離開前幾乎一定會執行（適合清理資源）",
                    "只有在 `try` 沒有例外時才會執行",
                    "只有在程式手動呼叫 `finally()` 時執行"
                }, 1,
                "`finally` 保證收尾清理邏輯（如關閉連線、復原狀態）不論成功或失敗都會執行；針對 `AutoCloseable` 資源更推薦使用 `try-with-resources`。");
            AddQ("exceptions_2", "exceptions", 2,
                "當一個 `try` 搭配多個 `catch` 區塊（例如同時攔截 `IllegalArgumentException` 與 `Exception`）時，正確的排列順序為何？",
                new[] {
                    "順序完全沒差",
                    "`Exception` 必須寫在最前面",
                    "較具體的子類別例外（`IllegalArgumentException`）必須寫在較廣泛的父類別（`Exception`）之前，否則無法編譯",
                    "每個 `try` 最多只能寫一個 `catch`"
                }, 2,
                "JVM 由上而下比對 `catch` 型別，若把最廣泛的父類 `Exception` 放最上面，下方子類 `catch` 永遠不會被執行，編譯器會直接報錯。");
            AddQ("exceptions_3", "exceptions", 2,
                "方法內主動寫 `throw new IllegalArgumentException(\"除數不可為 0\");` 與方法簽章上的 `throws` 有何差異？",
                new[] {
                    "`throw` 是在程式碼內實際「拋出一個例外物件實體」；`throws` 是在方法簽章「宣告可能向外傳遞的例外型別」",
                    "兩者只是拼法不同，可以互換使用",
                    "`throw` 只能用在 `main()` 方法",
                    "`throws` 會直接修復錯誤不拋出例外"
                }, 0,
                "`throw` 是執行敘述（後接例外物件）；`throws` 寫在方法參數括號後方（後接例外類別名），用於告知呼叫端需要處理受檢例外。");

            // 10. generics
            AddQ("generics_1", "generics", 3,
                "使用泛型類別 `Box<String>` 取代傳統 `Box`（內部存 `Object`）的最大好處是什麼？",
                new[] {
                    "能把多個不同型別混裝進同一個 `Box<String>` 裡",
                    "在編譯期就鎖定型別安全（誤放數字會立刻報錯），且取出資料時不需手動強制轉型，杜絕執行期 `ClassCastException`",
                    "讓 JVM 不再需要垃圾回收器（GC）",
                    "可讓 `Box<int>` 直接存放基本型別而不必使用 `Integer`"
                }, 1,
                "泛型把潛在的執行期轉型爆炸（`ClassCastException`）提前到編譯期揪出，並省去繁瑣的強制轉型碼。");
            AddQ("generics_2", "generics", 3,
                "為什麼在 Java SE 21 中可以寫 `Box<Integer>`，但不能直接寫 `Box<int>`？",
                new[] {
                    "因為 Java 沒有 `int` 型別",
                    "因為 `Box` 這個名稱被保留了",
                    "因為 Java 泛型的型別參數 `<T>` 只能接受參考型別（物件），基本型別須使用包裝類別如 `Integer` / `Double`",
                    "因為 `int` 只能用在陣列裡"
                }, 2,
                "Java 泛型採型別擦除（Type Erasure）實作，底層以 `Object` 處理，因此泛型參數目前須為參考型別（搭配自動裝箱 Auto-boxing）。");
            AddQ("generics_3", "generics", 3,
                "寫成 `Box<String> b = new Box<>(\"Hello\");` 右側的 `<>`（鑽石運算子 Diamond Operator）代表什麼意思？",
                new[] {
                    "請編譯器依左側宣告的 `Box<String>` 自動推斷右側泛型型別，避免重複書寫",
                    "代表這個 Box 沒有任何型別限制",
                    "代表宣告一個空的二維陣列",
                    "代表這個變數不能被讀取"
                }, 0,
                "鑽石運算子 `<>` 讓你在 `new` 建構子右側省去重複的泛型參數，既簡潔又維持完整的編譯期型別檢查。");

            // 11. lambda_stream
            AddQ("lambda_stream_1", "lambda_stream", 3,
                "執行 `var discounted = prices.stream().filter(p -> p >= 300).map(p -> p * 0.9).toList();` 後，原本的 `prices` 清單內容會改變嗎？",
                new[] {
                    "會，未滿 300 的價格會從 `prices` 中被永久刪除",
                    "不會，Stream 強調無副作用，會產出全新結果清單並保持原始 `prices` 完好不變",
                    "會把 `prices` 轉成 `double[]`",
                    "原清單會被清空變成空集合"
                }, 1,
                "Stream 管線不會修改來源資料結構，而是建立一條轉換流水線輸出新結果，大幅降低共用資料被意外竄改的風險。");
            AddQ("lambda_stream_2", "lambda_stream", 3,
                "關於 Stream 的「惰性求值（Lazy Evaluation）」，如果只寫 `prices.stream().filter(p -> p >= 300).map(p -> p * 0.9);` 卻沒呼叫 `.toList()` 或 `.forEach()`，會發生什麼事？",
                new[] {
                    "會立刻處理所有元素並把結果存回 `prices`",
                    "會導致無窮迴圈",
                    "中間操作（`filter`/`map`）實際上都不會執行，直到接上終端操作（如 `.toList()`）才會啟動管線",
                    "會直接編譯失敗"
                }, 2,
                "Stream 區分中間操作（Intermediate）與終端操作（Terminal）；沒有終端操作觸發時，中間操作僅記錄處理步驟而不會真正走訪元素。");
            AddQ("lambda_stream_3", "lambda_stream", 3,
                "Lambda 表達式（例如 `p -> p >= 300`）只能用來簡化實作哪一類型的介面？",
                new[] {
                    "函式式介面（Functional Interface：只包含單一個抽象方法的介面，如 `Predicate`、`Function`、`Runnable`）",
                    "任何包含 5 個以上抽象方法的介面",
                    "只能用在 `abstract class`",
                    "只能用在回傳 `void` 的方法"
                }, 0,
                "Lambda 透過對應唯一抽象方法的參數與回傳型別完成推斷，因此目標型別必須是函式式介面（常標註 `@FunctionalInterface`）。");

            // 12. optional_null
            AddQ("optional_null_1", "optional_null", 3,
                "在查詢方法回傳 `Optional<String>` 並搭配 `.map(...).orElse(\"訪客使用者\")` 的主要設計價值為何？",
                new[] {
                    "把 `null` 變成空字串自動寫進資料庫",
                    "在方法回傳型別明確表達「查無資料是正常可能」，強迫呼叫端以流暢鏈式語法安全處理缺值，遠離 `NullPointerException`",
                    "讓字串佔用更少記憶體",
                    "取代所有的 `try-catch` 語法"
                }, 1,
                "`Optional<T>` 透過型別系統明確提醒呼叫端處理「值不存在」的情境，比直接回傳 `null` 更安全、語意更清晰。");
            AddQ("optional_null_2", "optional_null", 3,
                "當傳入的變數 `rawName` 有可能是 `null` 時，應該用哪個工廠方法安全包裝成 `Optional`？",
                new[] {
                    "`Optional.of(rawName)`（若為 null 會自動轉成 empty）",
                    "`new Optional<>(rawName)`",
                    "`Optional.ofNullable(rawName)`（若為 null 會安全回傳 `Optional.empty()`；`Optional.of(null)` 會直接噴 NPE！）",
                    "`Optional.empty(rawName)`"
                }, 2,
                "重要區別：`Optional.of(val)` 要求值不可為 `null`（傳 null 會立刻拋出 NPE）；不確定是否為空時務必使用 `Optional.ofNullable(val)`。");
            AddQ("optional_null_3", "optional_null", 3,
                "如果直接對一個空的 `Optional.empty()` 呼叫 `.get()`（未先檢查或改用 `orElse`），會發生什麼事？",
                new[] {
                    "拋出 `NoSuchElementException`，因此實務應優先使用 `orElse()`、`orElseGet()` 或 `orElseThrow()`",
                    "安全回傳 `null`",
                    "安全回傳空字串 `\"\"`",
                    "程式會暫停等待使用者輸入"
                }, 0,
                "無條件呼叫 `opt.get()` 跟直接使用可能為 `null` 的物件一樣危險；應善用 `orElse` / `orElseGet` / `ifPresent`。");

            // 13. text_blocks
            AddQ("text_blocks_1", "text_blocks", 2,
                "撰寫 Java Text Blocks（三引號 `\"\"\"`）時，關於開頭三引號的語法規則何者正確？",
                new[] {
                    "內容必須緊貼寫在開頭 `\"\"\"` 的同一行後面",
                    "開頭的 `\"\"\"` 後面必須直接換行，真正文字內容要從下一行開始寫，否則編譯失敗",
                    "Text Blocks 內不能包含雙引號 `\"`（JSON 鍵值仍須全部加反斜線）",
                    "Text Blocks 只能寫 SQL，不能寫 JSON"
                }, 1,
                "Java 規定開頭 `\"\"\"` 後只允許空白並立即換行；好處是內容中可直接書寫一般雙引號 `\"`（如 JSON）完全不必加 `\\` 跳脫！");
            AddQ("text_blocks_2", "text_blocks", 2,
                "在多行 Text Block 中，Java 編譯器是依據哪個位置來自動剝除多餘的左側排版縮排空白？",
                new[] {
                    "一律全部清除成 0 空白",
                    "依據整支 `.java` 檔案的第一行縮排",
                    "依據所有非空白行與結尾三引號 `\"\"\"` 中「最靠左的縮排基準線」自動裁齊",
                    "不會剝除任何空白，必須全部貼齊螢幕最左邊"
                }, 2,
                "移動結尾 `\"\"\"` 的縮排位置即可直覺控制要保留多少相對縮排，讓多行文字在程式碼中依然能漂亮對齊。");
            AddQ("text_blocks_3", "text_blocks", 2,
                "在 `\"\"\"...\"\"\".formatted(\"Java SE 21\", 21)` 中，`.formatted(...)` 的作用是什麼？",
                new[] {
                    "依序把參數填入文字區塊中的 `%s`、`%d` 等佔位符，取代繁雜的 `+` 串接與 `String.format(...)`",
                    "自動將字串壓縮成 ZIP 格式",
                    "檢查字串是否為合法 JSON 語法",
                    "將所有換行符號刪除"
                }, 0,
                "`.formatted(...)` 是現代 Java `String` 的實例方法，搭配 Text Blocks 撰寫動態報表、JSON 與 SQL 模板特別俐落。");

            // 14. java21_record
            AddQ("java21_record_1", "java21_record", 2,
                "宣告 `record OrderItem(String product, int qty, double price)` 後，如何讀取商品名稱？能否修改 `qty`？",
                new[] {
                    "用 `item.getProduct()` 讀取，且可用 `item.setQty(5)` 修改",
                    "用 `item.product()`（無 get 前綴）讀取，且所有欄位皆為 `final` 不可事後修改",
                    "直接用 `item.product` 公開欄位讀寫",
                    "必須手動寫完 getter 與 equals 才能讀取"
                }, 1,
                "Java Record 專為不可變資料載體（Immutable Data Carrier）設計：存取器與欄位同名（`item.product()`），沒有 Setter。");
            AddQ("java21_record_2", "java21_record", 2,
                "比較兩個內容完全相同的 Record：`new OrderItem(\"耳機\", 2, 1290).equals(new OrderItem(\"耳機\", 2, 1290))` 結果為何？",
                new[] {
                    "`false`，因為是兩個不同 `new` 出的物件位址",
                    "編譯錯誤，Record 沒有 `equals()` 方法",
                    "`true`，因為編譯器已為 Record 自動實作「依全部欄位值比較」的 `equals()` 與 `hashCode()`",
                    "執行期拋出例外"
                }, 2,
                "傳統 `class` 預設繼承 `Object.equals` 只比位址；`record` 則自動生成值語意 `equals`、`hashCode` 與可讀的 `toString`。");
            AddQ("java21_record_3", "java21_record", 2,
                "在 `record OrderItem(...)` 中撰寫 `public OrderItem { if (qty <= 0) throw ...; }`（省略參數列的 Compact Constructor）有什麼用途？",
                new[] {
                    "在欄位自動賦值前執行參數驗證或正規化，不需重複寫 `this.qty = qty;`",
                    "用來讓 Record 可以被其他子類別 `extends` 繼承",
                    "用來把 Record 變成可變物件",
                    "建立一個無參數的預設建構子"
                }, 0,
                "Compact Constructor（緊湊建構子）是 Record 專屬語法，專門用來做防呆檢核與資料清理，區塊結束後編譯器會自動幫你完成欄位指派。");

            // 15. java21_sealed
            AddQ("java21_sealed_1", "java21_sealed", 3,
                "在 Java SE 21 中，使用 `sealed interface Payment permits CreditCard, CashPayment` 的核心目的為何？",
                new[] {
                    "禁止任何類別實作 `Payment` 介面",
                    "精確限定只允許 `permits` 列出的合法子型別實作，讓領域模型邊界明確且支援 `switch` 編譯期窮舉檢查",
                    "將 `Payment` 加密防止反組譯",
                    "讓介面可以直接宣告可變成員欄位"
                }, 1,
                "`sealed` + `permits` 介於「完全開放繼承」與「完全 `final` 禁止繼承」之間，精準控制型別階層範圍。");
            AddQ("java21_sealed_2", "java21_sealed", 3,
                "繼承或實作一個 `sealed` 密封父型別的每個子類別，必須明確加上哪三種修飾詞之一（Record 隱含為 `final`）？",
                new[] {
                    "`public`、`private` 或 `protected`",
                    "`static`、`abstract` 或 `default`",
                    "`final`（不可再被繼承）、`sealed`（繼續限定子類）或 `non-sealed`（重新開放繼承）",
                    "不需要任何修飾詞"
                }, 2,
                "Java 規定密封型別的直屬子類別必須明確表態是否封口（`final`）、繼續控管（`sealed`）或重新開放（`non-sealed`），避免階層失控。");
            AddQ("java21_sealed_3", "java21_sealed", 3,
                "如果日後新增一種 `LinePay implements Payment` 卻忘記加入 `permits` 清單，會發生什麼事？",
                new[] {
                    "編譯期立即報錯拒絕通過，確保不會有未授權的子型別破壞系統模型",
                    "執行期才會隨機出錯",
                    "編譯器會默默自動幫你改寫 `Payment`",
                    "只有在使用 `record` 時才會檢查"
                }, 0,
                "`sealed` 保護在編譯期就生效，任何未列在 `permits` 的類別試圖繼承或實作都會立即被編譯器擋下。");

            // 16. java21_pattern_switch
            AddQ("java21_pattern_switch_1", "java21_pattern_switch", 3,
                "在 Java 21 `switch (shape)` 中，寫成 `case Circle(double r) when r > 10 -> ...` 一次完成了哪三件事？",
                new[] {
                    "建立新物件、修改 `radius`、跳出迴圈",
                    "型別比對（是否為 Circle）＋ Record 解構取出 `r` ＋ 套用 `when` 守衛條件篩選",
                    "將 Circle 強制轉型成 Rectangle",
                    "開啟一條虛擬執行緒並序列化物件"
                }, 1,
                "Java 21 正式整合 Pattern Matching for switch 與 Record Patterns，用一行宣告式語法取代過去層層 `instanceof` 與手動強制轉型。");
            AddQ("java21_pattern_switch_2", "java21_pattern_switch", 3,
                "為什麼在 `case Circle(double r) when r > 10 ->` 與 `case Circle(double r) ->` 兩分支並存時，含 `when` 條件的分支必須放在前面？",
                new[] {
                    "只是排版習慣，放前面或後面完全一樣",
                    "因為 `when` 一定要寫在 `switch` 第一行",
                    "因為無條件的 `case Circle(double r)` 涵蓋範圍更廣，若放前面會支配（Dominate）下方含 `when` 分支而導致編譯錯誤",
                    "因為放後面會觸發 `NullPointerException`"
                }, 2,
                "Java 21 編譯器嚴格檢查模式支配性（Pattern Dominance）：較特化的守衛分支（`when r > 10`）必須置於一般分支之前。");
            AddQ("java21_pattern_switch_3", "java21_pattern_switch", 3,
                "當 `switch` 表達式比對的是 `sealed interface Shape permits Circle, Rectangle` 且已列出兩個分支時，為何可以不寫 `default`？",
                new[] {
                    "因為編譯器透過 `sealed` 已知所有合法子型別皆已窮舉覆蓋；未來若新增 `Triangle` 還會自動報錯提醒補上分支！",
                    "因為 Java 21 的 `switch` 永遠不需要 `default`",
                    "因為 `switch` 會自動忽略沒比對到的型別",
                    "因為 `record` 不需要 `default`"
                }, 0,
                "`sealed` ＋ Pattern Switch 的最大威力就是編譯期窮舉驗證（Exhaustiveness），免寫多餘 `default` 還能防範未來擴充漏處理。");

            // 17. java21_sequenced
            AddQ("java21_sequenced_1", "java21_sequenced", 2,
                "Java 21 引入 `SequencedCollection` 介面（提供 `getFirst()`、`getLast()`、`addFirst()`、`reversed()`）主要解決什麼痛點？",
                new[] {
                    "把所有 `HashMap` 自動改成排序樹",
                    "統一 List、Deque、LinkedHashSet 存取首尾與反轉的直覺 API，告別過去手寫 `list.get(list.size() - 1)` 的冗長與越界風險",
                    "讓陣列可以無限動態增長",
                    "自動移除集合內所有 `null` 元素"
                }, 1,
                "在 Java 21 之前不同有序集合存取頭尾寫法各異（`get(size-1)`、`peekLast()`、`last()`），Sequenced Collections 將其完全統一。");
            AddQ("java21_sequenced_2", "java21_sequenced", 2,
                "呼叫 `var rev = stages.reversed();` 後，若對原本的 `stages` 新增一筆元素，會影響 `rev` 嗎？",
                new[] {
                    "完全不會，因為 `reversed()` 會深拷貝一份獨立新清單",
                    "`stages` 會變成唯讀不可新增",
                    "會同步反映！因為 `reversed()` 回傳的是指向同一底層集合的反轉檢視（View），不額外複製所有元素",
                    "會拋出 `ConcurrentModificationException`"
                }, 2,
                "`reversed()` 回傳的是輕量反轉檢視（Reversed View），時間與空間成本極低，且與原集合雙向同步反映異動。");
            AddQ("java21_sequenced_3", "java21_sequenced", 2,
                "對一個「空清單」`new ArrayList<String>()` 直接呼叫 `.getFirst()` 或 `.getLast()` 會得到什麼結果？",
                new[] {
                    "拋出 `NoSuchElementException`，因此在不確定是否為空時應先檢查 `!list.isEmpty()`",
                    "安全回傳 `null`",
                    "安全回傳空字串 `\"\"`",
                    "自動新增一個預設元素"
                }, 0,
                "空集合呼叫 `getFirst()`/`getLast()`/`removeFirst()` 會依規範拋出 `NoSuchElementException`，操作前先檢查 `isEmpty()` 是好習慣。");

            // 18. java21_virtual_threads
            AddQ("java21_virtual_threads_1", "java21_virtual_threads", 4,
                "Java 21 Virtual Threads（虛擬執行緒）之所以能輕鬆同時承載數十萬個網路／資料庫連線任務，關鍵底層機制為何？",
                new[] {
                    "把每個請求交給 GPU 顯示卡加速運算",
                    "當虛擬執行緒遇到阻塞式 I/O 時，JVM 會自動將其從作業系統載體執行緒卸載（Unmount），釋放載體去服務其他任務",
                    "虛擬執行緒完全不佔用任何 RAM 記憶體",
                    "虛擬執行緒會自動把多執行緒改成單執行緒排隊"
                }, 1,
                "Project Loom 的核心是 M:N 輕量排程：少量 OS Carrier Threads 即可高效輪轉執行大量等待 I/O 的 Virtual Threads。");
            AddQ("java21_virtual_threads_2", "java21_virtual_threads", 4,
                "關於 Java 21 虛擬執行緒的正確使用觀念，下列敘述何者「正確」？",
                new[] {
                    "應該把虛擬執行緒放進固定大小為 10 的執行緒池重複利用以節省成本",
                    "虛擬執行緒能讓單顆 CPU 核心的純數學迴圈算得比傳統執行緒快 50 倍",
                    "虛擬執行緒建立成本極低、用完即丟，應為每個併發 I/O 任務開一條新虛擬執行緒（如 `newVirtualThreadPerTaskExecutor()`），切勿池化重複利用",
                    "虛擬執行緒永遠是 Non-Daemon（非守護執行緒）會卡住 JVM 退出"
                }, 2,
                "虛擬執行緒天生是輕量 Daemon 執行緒且專攻「高併發 I/O 吞吐量」而非加速純 CPU 算力；官方明確建議「每個任務一條、不要池化（Never pool virtual threads）」。");
            AddQ("java21_virtual_threads_3", "java21_virtual_threads", 4,
                "使用 `try (var executor = Executors.newVirtualThreadPerTaskExecutor()) { ... }` 搭配 `try-with-resources` 的好處是什麼？",
                new[] {
                    "離開 `try` 區塊時自動呼叫 `executor.close()`，會等待所有已提交的虛擬執行緒任務執行完畢後才繼續往下走並安全釋放資源",
                    "離開 `try` 區塊時立即強制中斷殺死所有尚未跑完的任務",
                    "讓內部提交的任務完全不會拋出任何例外",
                    "限制同時最多只能跑 1 條虛擬執行緒"
                }, 0,
                "Java 19+/21 讓 `ExecutorService` 實作 `AutoCloseable`，離開 `try-with-resources` 時會自動等待已提交任務完成並優雅關閉，讓併發程式結構更清晰安全。");
        }

        private static void AddExercise(string cid, string title, string focus, string code)
        {
            ConceptExercises[cid] = new ConceptExercise
            {
                ConceptId = cid,
                Title = title,
                FocusPoints = focus,
                Code = code
            };
        }

        private static void AddQ(string key, string cid, int diff, string q, string[] opts, int ansIdx, string exp)
        {
            QuestionBankSeed.Add(new QuizQuestion
            {
                QKey = key,
                ConceptId = cid,
                Difficulty = diff,
                Question = q,
                Options = new List<string>(opts),
                AnswerIndex = ansIdx,
                Explanation = exp,
                Source = "sqlite_question_bank"
            });
        }
    }
}
