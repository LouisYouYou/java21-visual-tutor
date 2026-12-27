using System.Collections.Generic;
using Java21VisualTutorWpf.Models;

namespace Java21VisualTutorWpf.Data
{
    public static class Java21Samples
    {
        public static readonly List<ConceptMeta> Concepts;
        public static readonly Dictionary<string, ConceptMeta> ConceptMap;
        public static readonly List<CuratedSample> CuratedSamples;

        static Java21Samples()
        {
            Concepts = new List<ConceptMeta>
            {
                new ConceptMeta { Id = "variables_types", Name = "變數與基本型別", Category = "基礎語法", Level = 1, IsJava21 = false,
                    Summary = "宣告 int、double、boolean、String 等變數來儲存程式資料，區分基本型別（存於 Stack）與參考型別（物件存於 Heap）。" },
                new ConceptMeta { Id = "var_inference", Name = "var 區域型別推斷", Category = "現代語法", Level = 2, IsJava21 = false,
                    Summary = "讓編譯器依右側值自動推斷區域變數型別，減少冗長宣告，同時保有靜態強型別安全。" },
                new ConceptMeta { Id = "control_flow", Name = "條件判斷 (if / else)", Category = "流程控制", Level = 1, IsJava21 = false,
                    Summary = "依據布林條件決定程式要走哪一條分支，如同十字路口的紅綠燈決策。" },
                new ConceptMeta { Id = "loops", Name = "迴圈反覆執行 (for / while)", Category = "流程控制", Level = 1, IsJava21 = false,
                    Summary = "重複執行一段邏輯直到條件不成立，適合批次計算與走訪清單元素。" },
                new ConceptMeta { Id = "methods", Name = "方法封裝與呼叫", Category = "模組化", Level = 1, IsJava21 = false,
                    Summary = "將重複或具獨立意義的步驟打包成方法（函式），每次呼叫會在 Stack 堆疊建立獨立的方法幀。" },
                new ConceptMeta { Id = "oop_classes", Name = "類別與物件 (OOP)", Category = "物件導向", Level = 2, IsJava21 = false,
                    Summary = "class 是設計藍圖，new 會在 Heap 記憶體建立真正的物件實體，透過欄位與方法封裝狀態與行為。" },
                new ConceptMeta { Id = "oop_inheritance", Name = "繼承與介面多型", Category = "物件導向", Level = 2, IsJava21 = false,
                    Summary = "透過 extends 繼承與 implements 實作介面，讓不同類別以統一介面展現各自行為（多型）。" },
                new ConceptMeta { Id = "collections", Name = "集合框架 (List / Map / Set)", Category = "資料結構", Level = 2, IsJava21 = false,
                    Summary = "動態管理多筆資料的標準容器，如 ArrayList 有序清單、HashMap 鍵值對查詢。" },
                new ConceptMeta { Id = "exceptions", Name = "例外處理 (try / catch)", Category = "健壯性", Level = 2, IsJava21 = false,
                    Summary = "預先攔截執行期錯誤（如除以零、檔案不存在），避免程式直接崩潰並安全釋放資源。" },
                new ConceptMeta { Id = "generics", Name = "泛型型別安全 (<T>)", Category = "進階語法", Level = 3, IsJava21 = false,
                    Summary = "在編譯期就鎖定容器或類別所能存放的型別，消除轉型錯誤與 ClassCastException。" },
                new ConceptMeta { Id = "lambda_stream", Name = "Lambda 與 Stream 管線", Category = "函式式編程", Level = 3, IsJava21 = false,
                    Summary = "以宣告式流水線（filter → map → collect）優雅處理集合資料，大幅提升可讀性。" },
                new ConceptMeta { Id = "optional_null", Name = "Optional 防空指標", Category = "健壯性", Level = 3, IsJava21 = false,
                    Summary = "明確表達「值可能不存在」，迫使呼叫端安全處理空值，遠離 NullPointerException。" },
                new ConceptMeta { Id = "text_blocks", Name = "Text Blocks 多行文字區塊", Category = "現代語法", Level = 2, IsJava21 = false,
                    Summary = "使用三引號 \"\"\" 撰寫多行 JSON、SQL 或 HTML，無需繁雜的 \\n 與加號串接。" },
                new ConceptMeta { Id = "java21_record", Name = "Java 21 Record 資料載體", Category = "Java 21 新特性", Level = 2, IsJava21 = true,
                    Summary = "一行宣告不可變資料物件，自動產生建構子、getter、equals、hashCode 與 toString。" },
                new ConceptMeta { Id = "java21_sealed", Name = "Java 21 Sealed 密封型別", Category = "Java 21 新特性", Level = 3, IsJava21 = true,
                    Summary = "使用 sealed + permits 精確限定允許繼承的子類別集合，讓編譯器能在 switch 中驗證窮舉性。" },
                new ConceptMeta { Id = "java21_pattern_switch", Name = "Java 21 Pattern Matching Switch", Category = "Java 21 新特性", Level = 3, IsJava21 = true,
                    Summary = "switch 可直接比對型別、解構 Record 欄位並搭配 when 守衛條件，取代層層 if-else 與 instanceof。" },
                new ConceptMeta { Id = "java21_sequenced", Name = "Java 21 Sequenced Collections", Category = "Java 21 新特性", Level = 2, IsJava21 = true,
                    Summary = "Java 21 統一提供 getFirst()、getLast()、addFirst()、reversed()，直覺操作集合頭尾元素。" },
                new ConceptMeta { Id = "java21_virtual_threads", Name = "Java 21 Virtual Threads 虛擬執行緒", Category = "Java 21 新特性", Level = 4, IsJava21 = true,
                    Summary = "Project Loom 超輕量級執行緒（Thread.ofVirtual()），可用極低記憶體同時處理數十萬併發 I/O 任務。" }
            };

            ConceptMap = new Dictionary<string, ConceptMeta>();
            foreach (var c in Concepts)
            {
                ConceptMap[c.Id] = c;
            }

            CuratedSamples = new List<CuratedSample>
            {
                new CuratedSample
                {
                    Id = "sample_basics_loop",
                    Title = "Lv.1 新手入門：變數、條件判斷與迴圈總和",
                    Level = 1,
                    Concepts = new List<string> { "variables_types", "control_flow", "loops" },
                    Code =
@"public class ScoreCalculator {
    public static void main(String[] args) {
        String student = ""小明"";
        int total = 0;
        for (int i = 1; i <= 5; i++) {
            total = total + i * 20;
            System.out.println(""第 "" + i + "" 題累積分數: "" + total);
        }
        if (total >= 250) {
            System.out.println(student + "" 表現優異，順利及格！"");
        } else {
            System.out.println(student + "" 再接再厲！"");
        }
    }
}"
                },
                new CuratedSample
                {
                    Id = "sample_oop_heap",
                    Title = "Lv.2 物件導向與記憶體：Stack 參考與 Heap 物件",
                    Level = 2,
                    Concepts = new List<string> { "oop_classes", "methods", "variables_types" },
                    Code =
@"public class BankAccount {
    String owner;
    int balance;

    public BankAccount(String owner, int balance) {
        this.owner = owner;
        this.balance = balance;
    }

    public static void main(String[] args) {
        BankAccount acc = new BankAccount(""王小美"", 1000);
        int deposit = 500;
        acc.balance = acc.balance + deposit;
        System.out.println(acc.owner + "" 目前餘額: "" + acc.balance);
    }
}"
                },
                new CuratedSample
                {
                    Id = "sample_java21_record_switch",
                    Title = "Lv.3 Java 21 核心：Record + Sealed + Pattern Switch",
                    Level = 3,
                    Concepts = new List<string> { "java21_record", "java21_sealed", "java21_pattern_switch" },
                    Code =
@"sealed interface Shape permits Circle, Rectangle {}
record Circle(double radius) implements Shape {}
record Rectangle(double width, double height) implements Shape {}

public class ShapeDemo {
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
}"
                },
                new CuratedSample
                {
                    Id = "sample_java21_sequenced",
                    Title = "Lv.2 Java 21 序列集合：Sequenced Collections 頭尾操作",
                    Level = 2,
                    Concepts = new List<string> { "java21_sequenced", "collections", "var_inference" },
                    Code =
@"import java.util.ArrayList;
import java.util.List;

public class SequencedDemo {
    public static void main(String[] args) {
        var tasks = new ArrayList<String>();
        tasks.add(""需求分析"");
        tasks.add(""程式開發"");
        tasks.add(""測試上線"");
        String first = tasks.getFirst();
        String last = tasks.getLast();
        var reversed = tasks.reversed();
        System.out.println(""第一項: "" + first + "" | 最後一項: "" + last);
        System.out.println(""反轉順序: "" + reversed);
    }
}"
                },
                new CuratedSample
                {
                    Id = "sample_stream_lambda",
                    Title = "Lv.3 函式式編程：Stream 流水線與 Lambda 過濾",
                    Level = 3,
                    Concepts = new List<string> { "lambda_stream", "collections", "var_inference" },
                    Code =
@"import java.util.List;

public class StreamPipeline {
    public static void main(String[] args) {
        var prices = List.of(120, 450, 80, 990, 320);
        var highPrices = prices.stream()
            .filter(p -> p >= 300)
            .map(p -> p * 0.9)
            .toList();
        System.out.println(""滿 300 打九折結果: "" + highPrices);
    }
}"
                },
                new CuratedSample
                {
                    Id = "sample_java21_virtual_threads",
                    Title = "Lv.4 Java 21 併發新星：Virtual Threads 虛擬執行緒",
                    Level = 4,
                    Concepts = new List<string> { "java21_virtual_threads", "exceptions", "loops" },
                    Code =
@"import java.util.concurrent.Executors;

public class VirtualThreadDemo {
    public static void main(String[] args) {
        try (var executor = Executors.newVirtualThreadPerTaskExecutor()) {
            for (int i = 1; i <= 3; i++) {
                int taskId = i;
                executor.submit(() -> {
                    System.out.println(""虛擬執行緒處理任務 #"" + taskId);
                });
            }
        }
        System.out.println(""所有虛擬執行緒任務已完成！"");
    }
}"
                },
                new CuratedSample
                {
                    Id = "sample_swing_jframe",
                    Title = "Lv.2 桌面視窗 Swing：JFrame + JPanel contentPane 結構解析",
                    Level = 2,
                    Concepts = new List<string> { "oop_classes", "oop_inheritance", "exceptions", "methods" },
                    Code =
@"import java.awt.EventQueue;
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
        setTitle(""Java SE 21 桌面視窗範例"");
        setDefaultCloseOperation(JFrame.EXIT_ON_CLOSE);
        setBounds(100, 100, 450, 300);
        contentPane = new JPanel();
        contentPane.setBorder(new EmptyBorder(5, 5, 5, 5));
        setContentPane(contentPane);
        contentPane.setLayout(null);

        JButton btnHello = new JButton(""點我打招呼"");
        btnHello.setBounds(150, 110, 140, 36);
        btnHello.addActionListener(e -> JOptionPane.showMessageDialog(this, ""歡迎使用 Java SE 21！""));
        contentPane.add(btnHello);
    }
}"
                },
                new CuratedSample
                {
                    Id = "sample_domain_meeting_quote",
                    Title = "Lv.3 實戰領域類別 UML：MeetingQuote 會議室租借報價單（Allman 括號風格）",
                    Level = 3,
                    Concepts = new List<string> { "oop_classes", "methods", "control_flow", "loops" },
                    Code =
@"package com;

public class MeetingQuote
{
	private String company;
	private int room;
	private int people;
	private int hours;
	private int period;
	private int equipment;
	private int rate;
	private int capacity;
	private String roomName;
	private int rent;
	private int discount;
	private int surcharge;
	private int equipmentFee;

	public MeetingQuote(String company,int room,int people,int hours,int period)
	{
		this(company,room,people,hours,period,0);
	}

	public MeetingQuote(String company,int room,int people,int hours,int period,int equipment)
	{
		this.company=company;
		this.room=room;
		this.people=people;
		this.hours=hours;
		this.period=period;
		this.equipment=equipment;
		calculate();
	}

	public String getCompany()
	{
		return company;
	}

	public void setCompany(String company)
	{
		if(company!=null && company.trim().length()>=1 && company.trim().length()<=30)
		{
			this.company=company.trim();
		}
	}

	public int getRoom()
	{
		return room;
	}

	public void setRoom(int room)
	{
		if((room==1 && people<=10) || (room==2 && people<=20) || (room==3 && people<=40))
		{
			this.room=room;
			calculate();
		}
	}

	public int getPeople()
	{
		return people;
	}

	public void setPeople(int people)
	{
		if(people>=1 && people<=capacity)
		{
			this.people=people;
		}
	}

	public int getHours()
	{
		return hours;
	}

	public void setHours(int hours)
	{
		if(hours>=1 && hours<=12)
		{
			this.hours=hours;
			calculate();
		}
	}

	public int getPeriod()
	{
		return period;
	}

	public void setPeriod(int period)
	{
		if(period==1 || period==2)
		{
			this.period=period;
			calculate();
		}
	}

	public int getEquipment()
	{
		return equipment;
	}

	public void setEquipment(int equipment)
	{
		if(equipment>=0 && equipment<=3)
		{
			this.equipment=equipment;
			calculate();
		}
	}

	public int getRate()
	{
		return rate;
	}

	public int getCapacity()
	{
		return capacity;
	}

	public String getRoomName()
	{
		return roomName;
	}

	public int getRent()
	{
		return rent;
	}

	public int getDiscount()
	{
		return discount;
	}

	public int getSurcharge()
	{
		return surcharge;
	}

	public int getEquipmentFee()
	{
		return equipmentFee;
	}

	public int getTotal()
	{
		return total();
	}

	public void calculate()
	{
		switch(room)
		{
			case 1:
				roomName=""小型會議室"";
				rate=600;
				capacity=10;
				break;
			case 2:
				roomName=""中型會議室"";
				rate=1000;
				capacity=20;
				break;
			default:
				roomName=""大型會議室"";
				rate=1800;
				capacity=40;
		}

		rent=roomFee(rate);
		calculateAdjustment(rent);
		equipmentFee=equipment*200;
	}

	public int roomFee(int hourlyRate)
	{
		int sum=0;
		for(int i=1;i<=hours;i++)
		{
			if(i<=4)
			{
				sum+=hourlyRate;
			}
			else
			{
				sum+=hourlyRate*80/100;
			}
		}
		return sum;
	}

	private void calculateAdjustment(int amount)
	{
		discount=0;
		surcharge=0;
		if(period==1 && hours>=4)
		{
			discount=amount*10/100;
		}
		else if(period==2)
		{
			surcharge=amount*20/100;
		}
	}

	public int total()
	{
		return rent-discount+surcharge+equipmentFee;
	}

	public String show()
	{
		return ""===== 會議室租借報價 =====""
			+""\n公司：""+company
			+""\n會議室：""+roomName
			+""\n人數：""+people+""/""+capacity
			+""\n租借時數：""+hours
			+""\n時段(1平日/2假日)：""+period
			+""\n加購設備組數：""+equipment
			+""\n基本租金：""+rent
			+""\n平日折扣：""+discount
			+""\n假日加價：""+surcharge
			+""\n設備費：""+equipmentFee
			+""\n應付金額：""+total();
	}
}"
                }
            };
        }
    }
}
