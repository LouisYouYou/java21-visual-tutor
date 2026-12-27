"""Curated Java SE 21 concept taxonomy and beginner-to-modern example library."""
from __future__ import annotations

from typing import Any

# 18 Core Java SE 21 Concepts tracked in the intelligent adaptive learning database
JAVA21_CONCEPTS: list[dict[str, Any]] = [
    {"id": "variables_types", "name": "變數與基本型別", "category": "基礎語法", "level": 1, "is_java21": False,
     "summary": "宣告 int、double、boolean、String 等變數來儲存程式資料，區分基本型別（存於 Stack）與參考型別（物件存於 Heap）。"},
    {"id": "var_inference", "name": "var 區域型別推斷", "category": "現代語法", "level": 2, "is_java21": False,
     "summary": "讓編譯器依右側值自動推斷區域變數型別，減少冗長宣告，同時保有靜態強型別安全。"},
    {"id": "control_flow", "name": "條件判斷 (if / else)", "category": "流程控制", "level": 1, "is_java21": False,
     "summary": "依據布林條件決定程式要走哪一條分支，如同十字路口的紅綠燈決策。"},
    {"id": "loops", "name": "迴圈反覆執行 (for / while)", "category": "流程控制", "level": 1, "is_java21": False,
     "summary": "重複執行一段邏輯直到條件不成立，適合批次計算與走訪清單元素。"},
    {"id": "methods", "name": "方法封裝與呼叫", "category": "模組化", "level": 1, "is_java21": False,
     "summary": "將重複或具獨立意義的步驟打包成方法（函式），每次呼叫會在 Stack 堆疊建立獨立的方法幀。"},
    {"id": "oop_classes", "name": "類別與物件 (OOP)", "category": "物件導向", "level": 2, "is_java21": False,
     "summary": "class 是設計藍圖，new 會在 Heap 記憶體建立真正的物件實體，透過欄位與方法封裝狀態與行為。"},
    {"id": "oop_inheritance", "name": "繼承與介面多型", "category": "物件導向", "level": 2, "is_java21": False,
     "summary": "透過 extends 繼承與 implements 實作介面，讓不同類別以統一介面展現各自行為（多型）。"},
    {"id": "collections", "name": "集合框架 (List / Map / Set)", "category": "資料結構", "level": 2, "is_java21": False,
     "summary": "動態管理多筆資料的標準容器，如 ArrayList 有序清單、HashMap 鍵值對查詢。"},
    {"id": "exceptions", "name": "例外處理 (try / catch)", "category": "健壯性", "level": 2, "is_java21": False,
     "summary": "預先攔截執行期錯誤（如除以零、檔案不存在），避免程式直接崩潰並安全釋放資源。"},
    {"id": "generics", "name": "泛型型別安全 (<T>)", "category": "進階語法", "level": 3, "is_java21": False,
     "summary": "在編譯期就鎖定容器或類別所能存放的型別，消除轉型錯誤與 ClassCastException。"},
    {"id": "lambda_stream", "name": "Lambda 與 Stream 管線", "category": "函式式編程", "level": 3, "is_java21": False,
     "summary": "以宣告式流水線（filter → map → collect）優雅處理集合資料，大幅提升可讀性。"},
    {"id": "optional_null", "name": "Optional 防空指標", "category": "健壯性", "level": 3, "is_java21": False,
     "summary": "明確表達「值可能不存在」，迫使呼叫端安全處理空值，遠離 NullPointerException。"},
    {"id": "text_blocks", "name": "Text Blocks 多行文字區塊", "category": "現代語法", "level": 2, "is_java21": False,
     "summary": "使用三引號 \"\"\" 撰寫多行 JSON、SQL 或 HTML，無需繁雜的 \\n 與加號串接。"},
    {"id": "java21_record", "name": "Java 21 Record 資料載體", "category": "Java 21 新特性", "level": 2, "is_java21": True,
     "summary": "一行宣告不可變資料物件，自動產生建構子、getter、equals、hashCode 與 toString。"},
    {"id": "java21_sealed", "name": "Java 21 Sealed 密封型別", "category": "Java 21 新特性", "level": 3, "is_java21": True,
     "summary": "使用 sealed + permits 精確限定允許繼承的子類別集合，讓編譯器能在 switch 中驗證窮舉性。"},
    {"id": "java21_pattern_switch", "name": "Java 21 Pattern Matching Switch", "category": "Java 21 新特性", "level": 3, "is_java21": True,
     "summary": "switch 可直接比對型別、解構 Record 欄位並搭配 when 守衛條件，取代層層 if-else 與 instanceof。"},
    {"id": "java21_sequenced", "name": "Java 21 Sequenced Collections", "category": "Java 21 新特性", "level": 2, "is_java21": True,
     "summary": "Java 21 統一提供 getFirst()、getLast()、addFirst()、reversed()，直覺操作集合頭尾元素。"},
    {"id": "java21_virtual_threads", "name": "Java 21 Virtual Threads 虛擬執行緒", "category": "Java 21 新特性", "level": 4, "is_java21": True,
     "summary": "Project Loom 超輕量級執行緒（Thread.ofVirtual()），可用極低記憶體同時處理數十萬併發 I/O 任務。"},
]

CONCEPT_MAP: dict[str, dict[str, Any]] = {c["id"]: c for c in JAVA21_CONCEPTS}

CURATED_SAMPLES: list[dict[str, Any]] = [
    {
        "id": "sample_basics_loop",
        "title": "Lv.1 新手入門：變數、條件判斷與迴圈總和",
        "level": 1,
        "concepts": ["variables_types", "control_flow", "loops"],
        "code": """public class ScoreCalculator {
    public static void main(String[] args) {
        String student = "小明";
        int total = 0;
        for (int i = 1; i <= 5; i++) {
            total = total + i * 20;
            System.out.println("第 " + i + " 題累積分數: " + total);
        }
        if (total >= 250) {
            System.out.println(student + " 表現優異，順利及格！");
        } else {
            System.out.println(student + " 再接再厲！");
        }
    }
}""",
    },
    {
        "id": "sample_oop_heap",
        "title": "Lv.2 物件導向與記憶體：Stack 參考與 Heap 物件",
        "level": 2,
        "concepts": ["oop_classes", "methods", "variables_types"],
        "code": """public class BankAccount {
    String owner;
    int balance;

    public BankAccount(String owner, int balance) {
        this.owner = owner;
        this.balance = balance;
    }

    public static void main(String[] args) {
        BankAccount acc = new BankAccount("王小美", 1000);
        int deposit = 500;
        acc.balance = acc.balance + deposit;
        System.out.println(acc.owner + " 目前餘額: " + acc.balance);
    }
}""",
    },
    {
        "id": "sample_java21_record_switch",
        "title": "Lv.3 Java 21 核心：Record + Sealed + Pattern Switch",
        "level": 3,
        "concepts": ["java21_record", "java21_sealed", "java21_pattern_switch"],
        "code": """sealed interface Shape permits Circle, Rectangle {}
record Circle(double radius) implements Shape {}
record Rectangle(double width, double height) implements Shape {}

public class ShapeDemo {
    static String describe(Shape shape) {
        return switch (shape) {
            case Circle(double r) when r > 10 -> "大型圓形，半徑=" + r;
            case Circle(double r) -> "一般圓形，半徑=" + r;
            case Rectangle(double w, double h) -> "矩形面積=" + (w * h);
        };
    }

    public static void main(String[] args) {
        Shape s1 = new Circle(12.5);
        Shape s2 = new Rectangle(4.0, 5.0);
        System.out.println(describe(s1));
        System.out.println(describe(s2));
    }
}""",
    },
    {
        "id": "sample_java21_sequenced",
        "title": "Lv.2 Java 21 序列集合：Sequenced Collections 頭尾操作",
        "level": 2,
        "concepts": ["java21_sequenced", "collections", "var_inference"],
        "code": """import java.util.ArrayList;
import java.util.List;

public class SequencedDemo {
    public static void main(String[] args) {
        var tasks = new ArrayList<String>();
        tasks.add("需求分析");
        tasks.add("程式開發");
        tasks.add("測試上線");
        String first = tasks.getFirst();
        String last = tasks.getLast();
        var reversed = tasks.reversed();
        System.out.println("第一項: " + first + " | 最後一項: " + last);
        System.out.println("反轉順序: " + reversed);
    }
}""",
    },
    {
        "id": "sample_stream_lambda",
        "title": "Lv.3 函式式編程：Stream 流水線與 Lambda 過濾",
        "level": 3,
        "concepts": ["lambda_stream", "collections", "var_inference"],
        "code": """import java.util.List;

public class StreamPipeline {
    public static void main(String[] args) {
        var prices = List.of(120, 450, 80, 990, 320);
        var highPrices = prices.stream()
            .filter(p -> p >= 300)
            .map(p -> p * 0.9)
            .toList();
        System.out.println("滿 300 打九折結果: " + highPrices);
    }
}""",
    },
    {
        "id": "sample_java21_virtual_threads",
        "title": "Lv.4 Java 21 併發新星：Virtual Threads 虛擬執行緒",
        "level": 4,
        "concepts": ["java21_virtual_threads", "exceptions", "loops"],
        "code": """import java.util.concurrent.Executors;

public class VirtualThreadDemo {
    public static void main(String[] args) {
        try (var executor = Executors.newVirtualThreadPerTaskExecutor()) {
            for (int i = 1; i <= 3; i++) {
                int taskId = i;
                executor.submit(() -> {
                    System.out.println("虛擬執行緒處理任務 #" + taskId);
                });
            }
        }
        System.out.println("所有虛擬執行緒任務已完成！");
    }
}""",
    },
    {
        "id": "sample_swing_jframe",
        "title": "Lv.2 桌面視窗 Swing：JFrame + JPanel contentPane 結構解析",
        "level": 2,
        "concepts": ["oop_classes", "oop_inheritance", "exceptions", "methods"],
        "code": """import java.awt.EventQueue;
import javax.swing.JButton;
import javax.swing.JFrame;
import javax.swing.JOptionPane;
import javax.swing.JPanel;
import javax.swing.border.EmptyBorder;

public class HelloWindow extends JFrame {
    private static final long serialVersionUID = 1L;
    private JPanel contentPane;

    public static void main(String[] args) {
        EventQueue.invokeLater(new Runnable() {
            public void run() {
                try {
                    HelloWindow frame = new HelloWindow();
                    frame.setVisible(true);
                } catch (Exception e) {
                    e.printStackTrace();
                }
            }
        });
    }

    public HelloWindow() {
        setTitle("Java SE 21 桌面視窗範例");
        setDefaultCloseOperation(JFrame.EXIT_ON_CLOSE);
        setBounds(100, 100, 450, 300);
        contentPane = new JPanel();
        contentPane.setBorder(new EmptyBorder(5, 5, 5, 5));
        setContentPane(contentPane);
        contentPane.setLayout(null);

        JButton btnHello = new JButton("點我打招呼");
        btnHello.setBounds(150, 110, 140, 36);
        btnHello.addActionListener(e -> JOptionPane.showMessageDialog(this, "歡迎使用 Java SE 21！"));
        contentPane.add(btnHello);
    }
}""",
    },
    {
        "id": "sample_domain_meeting_quote",
        "title": "Lv.3 實戰領域類別 UML：MeetingQuote 會議室租借報價單（Allman 括號風格）",
        "level": 3,
        "concepts": ["oop_classes", "methods", "control_flow", "loops"],
        "code": """package com;

public class MeetingQuote
{
\tprivate String company;
\tprivate int room;
\tprivate int people;
\tprivate int hours;
\tprivate int period;
\tprivate int equipment;
\tprivate int rate;
\tprivate int capacity;
\tprivate String roomName;
\tprivate int rent;
\tprivate int discount;
\tprivate int surcharge;
\tprivate int equipmentFee;

\tpublic MeetingQuote(String company,int room,int people,int hours,int period)
\t{
\t\tthis(company,room,people,hours,period,0);
\t}

\tpublic MeetingQuote(String company,int room,int people,int hours,int period,int equipment)
\t{
\t\tthis.company=company;
\t\tthis.room=room;
\t\tthis.people=people;
\t\tthis.hours=hours;
\t\tthis.period=period;
\t\tthis.equipment=equipment;
\t\tcalculate();
\t}

\tpublic String getCompany()
\t{
\t\treturn company;
\t}

\tpublic void setCompany(String company)
\t{
\t\tif(company!=null && company.trim().length()>=1 && company.trim().length()<=30)
\t\t{
\t\t\tthis.company=company.trim();
\t\t}
\t}

\tpublic int getRoom()
\t{
\t\treturn room;
\t}

\tpublic void setRoom(int room)
\t{
\t\tif((room==1 && people<=10) || (room==2 && people<=20) || (room==3 && people<=40))
\t\t{
\t\t\tthis.room=room;
\t\t\tcalculate();
\t\t}
\t}

\tpublic int getPeople()
\t{
\t\treturn people;
\t}

\tpublic void setPeople(int people)
\t{
\t\tif(people>=1 && people<=capacity)
\t\t{
\t\t\tthis.people=people;
\t\t}
\t}

\tpublic int getHours()
\t{
\t\treturn hours;
\t}

\tpublic void setHours(int hours)
\t{
\t\tif(hours>=1 && hours<=12)
\t\t{
\t\t\tthis.hours=hours;
\t\t\tcalculate();
\t\t}
\t}

\tpublic int getPeriod()
\t{
\t\treturn period;
\t}

\tpublic void setPeriod(int period)
\t{
\t\tif(period==1 || period==2)
\t\t{
\t\t\tthis.period=period;
\t\t\tcalculate();
\t\t}
\t}

\tpublic int getEquipment()
\t{
\t\treturn equipment;
\t}

\tpublic void setEquipment(int equipment)
\t{
\t\tif(equipment>=0 && equipment<=3)
\t\t{
\t\t\tthis.equipment=equipment;
\t\t\tcalculate();
\t\t}
\t}

\tpublic int getRate()
\t{
\t\treturn rate;
\t}

\tpublic int getCapacity()
\t{
\t\treturn capacity;
\t}

\tpublic String getRoomName()
\t{
\t\treturn roomName;
\t}

\tpublic int getRent()
\t{
\t\treturn rent;
\t}

\tpublic int getDiscount()
\t{
\t\treturn discount;
\t}

\tpublic int getSurcharge()
\t{
\t\treturn surcharge;
\t}

\tpublic int getEquipmentFee()
\t{
\t\treturn equipmentFee;
\t}

\tpublic int getTotal()
\t{
\t\treturn total();
\t}

\tpublic void calculate()
\t{
\t\tswitch(room)
\t\t{
\t\t\tcase 1:
\t\t\t\troomName="小型會議室";
\t\t\t\trate=600;
\t\t\t\tcapacity=10;
\t\t\t\tbreak;
\t\t\tcase 2:
\t\t\t\troomName="中型會議室";
\t\t\t\trate=1000;
\t\t\t\tcapacity=20;
\t\t\t\tbreak;
\t\t\tdefault:
\t\t\t\troomName="大型會議室";
\t\t\t\trate=1800;
\t\t\t\tcapacity=40;
\t\t}

\t\trent=roomFee(rate);
\t\tcalculateAdjustment(rent);
\t\tequipmentFee=equipment*200;
\t}

\tpublic int roomFee(int hourlyRate)
\t{
\t\tint sum=0;
\t\tfor(int i=1;i<=hours;i++)
\t\t{
\t\t\tif(i<=4)
\t\t\t{
\t\t\t\tsum+=hourlyRate;
\t\t\t}
\t\t\telse
\t\t\t{
\t\t\t\tsum+=hourlyRate*80/100;
\t\t\t}
\t\t}
\t\treturn sum;
\t}

\tprivate void calculateAdjustment(int amount)
\t{
\t\tdiscount=0;
\t\tsurcharge=0;
\t\tif(period==1 && hours>=4)
\t\t{
\t\t\tdiscount=amount*10/100;
\t\t}
\t\telse if(period==2)
\t\t{
\t\t\tsurcharge=amount*20/100;
\t\t}
\t}

\tpublic int total()
\t{
\t\treturn rent-discount+surcharge+equipmentFee;
\t}

\tpublic String show()
\t{
\t\treturn "===== 會議室租借報價 ====="
\t\t\t+"\\n公司："+company
\t\t\t+"\\n會議室："+roomName
\t\t\t+"\\n人數："+people+"/"+capacity
\t\t\t+"\\n租借時數："+hours
\t\t\t+"\\n時段(1平日/2假日)："+period
\t\t\t+"\\n加購設備組數："+equipment
\t\t\t+"\\n基本租金："+rent
\t\t\t+"\\n平日折扣："+discount
\t\t\t+"\\n假日加價："+surcharge
\t\t\t+"\\n設備費："+equipmentFee
\t\t\t+"\\n應付金額："+total();
\t}
}""",
    },
]
