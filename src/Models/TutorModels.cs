using System;
using System.Collections.Generic;

namespace Java21VisualTutorWpf.Models
{
    public sealed class ConceptMeta
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string Category { get; set; }
        public int Level { get; set; }
        public bool IsJava21 { get; set; }
        public string Summary { get; set; }
    }

    public sealed class CuratedSample
    {
        public string Id { get; set; }
        public string Title { get; set; }
        public int Level { get; set; }
        public List<string> Concepts { get; set; }
        public string Code { get; set; }

        public CuratedSample()
        {
            Concepts = new List<string>();
        }
    }

    public sealed class ConceptExercise
    {
        public string ConceptId { get; set; }
        public string Title { get; set; }
        public string FocusPoints { get; set; }
        public string Code { get; set; }
    }

    public sealed class QuizQuestion
    {
        public int? QuestionId { get; set; }
        public string QKey { get; set; }
        public string ConceptId { get; set; }
        public string ConceptName { get; set; }
        public int Difficulty { get; set; }
        public string Question { get; set; }
        public List<string> Options { get; set; }
        public int AnswerIndex { get; set; }
        public string Explanation { get; set; }
        public int TimesAsked { get; set; }
        public int TimesCorrect { get; set; }
        public string Source { get; set; }
        public string QuizTag { get; set; }

        public QuizQuestion()
        {
            Options = new List<string>();
            Difficulty = 2;
            Source = "smart_ai_generated";
            QuizTag = "智慧生成";
        }
    }

    public sealed class ConceptPracticePack
    {
        public ConceptMeta Concept { get; set; }
        public ConceptExercise Exercise { get; set; }
        public List<QuizQuestion> Questions { get; set; }

        public ConceptPracticePack()
        {
            Questions = new List<QuizQuestion>();
        }
    }

    public sealed class HighlightItem
    {
        public string Badge { get; set; }
        public string Title { get; set; }
        public string Detail { get; set; }
    }

    public sealed class PitfallItem
    {
        public string Severity { get; set; }
        public string Title { get; set; }
        public string Detail { get; set; }
    }

    public sealed class SyntaxTokenInfo
    {
        public string Token { get; set; }
        public string Role { get; set; }
        public string Detail { get; set; }
    }

    public sealed class FlowchartSpec
    {
        public string Kind { get; set; }
        public string Label { get; set; }
        public string Sublabel { get; set; }
        public string EdgeLabel { get; set; }
        public bool IsLoop { get; set; }
    }

    public sealed class LineExplanation
    {
        public int LineNo { get; set; }
        public string Code { get; set; }
        public string Category { get; set; }
        public string ConceptId { get; set; }
        public string BeginnerExplain { get; set; }
        public List<SyntaxTokenInfo> SyntaxBreakdown { get; set; }
        public string UnderTheHood { get; set; }
        public string Analogy { get; set; }
        public FlowchartSpec InternalFlowchartSpec { get; set; }

        public LineExplanation()
        {
            SyntaxBreakdown = new List<SyntaxTokenInfo>();
        }
    }

    public sealed class CodeSection
    {
        public string Id { get; set; }
        public string Badge { get; set; }
        public string Title { get; set; }
        public int StartLine { get; set; }
        public int EndLine { get; set; }
        public List<int> LineNos { get; set; }
        public string Purpose { get; set; }
        public string DeepAnalysis { get; set; }
        public string DesignWhy { get; set; }

        public CodeSection()
        {
            LineNos = new List<int>();
        }
    }

    public sealed class FlowchartNode
    {
        public string Id { get; set; }
        public int LineNo { get; set; }
        public string Kind { get; set; }
        public string Label { get; set; }
        public string Sublabel { get; set; }
        public double X { get; set; }
        public double Y { get; set; }
    }

    public sealed class FlowchartEdge
    {
        public string From { get; set; }
        public string To { get; set; }
        public string Label { get; set; }
        public string Kind { get; set; }
    }

    public sealed class FlowchartData
    {
        public List<FlowchartNode> Nodes { get; set; }
        public List<FlowchartEdge> Edges { get; set; }
        public double Height { get; set; }

        public FlowchartData()
        {
            Nodes = new List<FlowchartNode>();
            Edges = new List<FlowchartEdge>();
            Height = 300;
        }
    }

    public sealed class SimpleClassEntity
    {
        public string Name { get; set; }
        public string Kind { get; set; }
        public int LineNo { get; set; }
        public List<string> Fields { get; set; }
        public List<string> Methods { get; set; }
        public List<string> Modifiers { get; set; }

        public SimpleClassEntity()
        {
            Fields = new List<string>();
            Methods = new List<string>();
            Modifiers = new List<string>();
        }
    }

    public sealed class SimpleClassRelation
    {
        public string From { get; set; }
        public string To { get; set; }
        public string Kind { get; set; }
    }

    public sealed class SimpleClassDiagram
    {
        public List<SimpleClassEntity> Entities { get; set; }
        public List<SimpleClassRelation> Relations { get; set; }

        public SimpleClassDiagram()
        {
            Entities = new List<SimpleClassEntity>();
            Relations = new List<SimpleClassRelation>();
        }
    }

    // ---------------- Stack / Heap Memory Trace Models ----------------

    public sealed class StackVariable
    {
        public string Name { get; set; }
        public string Type { get; set; }
        public string Value { get; set; }
        public bool IsRef { get; set; }
        public string HeapId { get; set; }
    }

    public sealed class StackFrameInfo
    {
        public string Name { get; set; }
        public List<StackVariable> Vars { get; set; }

        public StackFrameInfo()
        {
            Vars = new List<StackVariable>();
        }
    }

    public sealed class HeapObjectSnapshot
    {
        public string Id { get; set; }
        public string TypeName { get; set; }
        public string Summary { get; set; }
        public Dictionary<string, string> Fields { get; set; }
        public List<string> Items { get; set; }
        public bool Highlight { get; set; }

        public HeapObjectSnapshot()
        {
            Fields = new Dictionary<string, string>();
        }
    }

    public sealed class ExecutionTraceStep
    {
        public int Step { get; set; }
        public int LineNo { get; set; }
        public string Code { get; set; }
        public string Action { get; set; }
        public List<StackFrameInfo> StackFrames { get; set; }
        public List<HeapObjectSnapshot> HeapObjects { get; set; }
        public List<string> ConsoleOutput { get; set; }

        public ExecutionTraceStep()
        {
            StackFrames = new List<StackFrameInfo>();
            HeapObjects = new List<HeapObjectSnapshot>();
            ConsoleOutput = new List<string>();
        }
    }

    // ---------------- UML 2.5 Full 4-Diagram Suite Models ----------------

    public sealed class UmlInsight
    {
        public string Title { get; set; }
        public string Detail { get; set; }
    }

    public sealed class UmlAttributeItem
    {
        public string Display { get; set; }
        public string Vis { get; set; }
        public string Name { get; set; }
        public string Type { get; set; }
        public string BaseType { get; set; }
        public bool IsStatic { get; set; }
        public bool IsDerived { get; set; }
        public bool IsReadOnly { get; set; }
        public bool HasInlineInit { get; set; }
        public int LineNo { get; set; }
    }

    public sealed class UmlOperationItem
    {
        public string Display { get; set; }
        public string Vis { get; set; }
        public string Kind { get; set; }
        public string Name { get; set; }
        public bool IsStatic { get; set; }
        public bool IsAbstract { get; set; }
        public int LineNo { get; set; }
    }

    public sealed class UmlClassInfo
    {
        public string Name { get; set; }
        public string Package { get; set; }
        public string Stereotype { get; set; }
        public string Kind { get; set; }
        public bool IsExternal { get; set; }
        public bool IsAbstract { get; set; }
        public int LineNo { get; set; }
        public List<string> Attributes { get; set; }
        public List<UmlAttributeItem> AttributeItems { get; set; }
        public List<string> Operations { get; set; }
        public List<UmlOperationItem> OperationItems { get; set; }
        public string Summary { get; set; }

        public UmlClassInfo()
        {
            Attributes = new List<string>();
            AttributeItems = new List<UmlAttributeItem>();
            Operations = new List<string>();
            OperationItems = new List<UmlOperationItem>();
        }
    }

    public sealed class UmlClassRelation
    {
        public string From { get; set; }
        public string To { get; set; }
        public string Kind { get; set; }
        public string Label { get; set; }
        public string MultFrom { get; set; }
        public string MultTo { get; set; }
    }

    public sealed class UmlClassDiagram
    {
        public string Package { get; set; }
        public List<UmlClassInfo> Classes { get; set; }
        public List<UmlClassRelation> Relations { get; set; }
        public List<UmlInsight> Insights { get; set; }

        public UmlClassDiagram()
        {
            Package = "";
            Classes = new List<UmlClassInfo>();
            Relations = new List<UmlClassRelation>();
            Insights = new List<UmlInsight>();
        }
    }

    public sealed class UmlActor
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string Side { get; set; }
        public string Role { get; set; }
    }

    public sealed class UmlUseCase
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public int LineNo { get; set; }
    }

    public sealed class UmlUseCaseLink
    {
        public string From { get; set; }
        public string To { get; set; }
        public string Kind { get; set; }
        public string Label { get; set; }
    }

    public sealed class UmlUseCaseSpec
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string Actor { get; set; }
        public int LineNo { get; set; }
        public string Precondition { get; set; }
        public string MainFlow { get; set; }
        public string ExceptionFlow { get; set; }
    }

    public sealed class UmlUseCaseDiagram
    {
        public string SystemName { get; set; }
        public List<UmlActor> Actors { get; set; }
        public List<UmlUseCase> UseCases { get; set; }
        public List<UmlUseCaseLink> Links { get; set; }
        public List<UmlUseCaseSpec> Specifications { get; set; }
        public List<UmlInsight> Insights { get; set; }

        public UmlUseCaseDiagram()
        {
            Actors = new List<UmlActor>();
            UseCases = new List<UmlUseCase>();
            Links = new List<UmlUseCaseLink>();
            Specifications = new List<UmlUseCaseSpec>();
            Insights = new List<UmlInsight>();
        }
    }

    public sealed class UmlLifeline
    {
        public string Id { get; set; }
        public string Label { get; set; }
        public string Stereotype { get; set; }
    }

    public sealed class UmlSequenceMessage
    {
        public int Seq { get; set; }
        public string From { get; set; }
        public string To { get; set; }
        public string Label { get; set; }
        public string Kind { get; set; }
        public int LineNo { get; set; }
        public string Detail { get; set; }
    }

    public sealed class UmlSequenceFragment
    {
        public string Kind { get; set; }
        public string Guard { get; set; }
        public int StartIdx { get; set; }
        public int EndIdx { get; set; }
    }

    public sealed class UmlSequenceDiagram
    {
        public List<UmlLifeline> Lifelines { get; set; }
        public List<UmlSequenceMessage> Messages { get; set; }
        public List<UmlSequenceFragment> Fragments { get; set; }
        public List<UmlInsight> Insights { get; set; }

        public UmlSequenceDiagram()
        {
            Lifelines = new List<UmlLifeline>();
            Messages = new List<UmlSequenceMessage>();
            Fragments = new List<UmlSequenceFragment>();
            Insights = new List<UmlInsight>();
        }
    }

    public sealed class UmlSwimlane
    {
        public string Id { get; set; }
        public string Title { get; set; }
    }

    public sealed class UmlActivityNode
    {
        public string Id { get; set; }
        public string Kind { get; set; }
        public int Lane { get; set; }
        public string Label { get; set; }
        public string Sublabel { get; set; }
        public int LineNo { get; set; }
        public string GuardHint { get; set; }
    }

    public sealed class UmlActivityEdge
    {
        public string From { get; set; }
        public string To { get; set; }
        public string Guard { get; set; }
        public string Kind { get; set; }
    }

    public sealed class UmlActivityDiagram
    {
        public List<UmlSwimlane> Swimlanes { get; set; }
        public List<UmlActivityNode> Nodes { get; set; }
        public List<UmlActivityEdge> Edges { get; set; }
        public List<UmlInsight> Insights { get; set; }

        public UmlActivityDiagram()
        {
            Swimlanes = new List<UmlSwimlane>();
            Nodes = new List<UmlActivityNode>();
            Edges = new List<UmlActivityEdge>();
            Insights = new List<UmlInsight>();
        }
    }

    public sealed class UmlSuite
    {
        public UmlClassDiagram ClassDiagram { get; set; }
        public UmlUseCaseDiagram UseCaseDiagram { get; set; }
        public UmlSequenceDiagram SequenceDiagram { get; set; }
        public UmlActivityDiagram ActivityDiagram { get; set; }
    }

    public sealed class FocusConceptBanner
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string FocusPoints { get; set; }
    }

    public sealed class AnalysisResult
    {
        public string Title { get; set; }
        public int LineCount { get; set; }
        public int DifficultyLevel { get; set; }
        public string DifficultyLabel { get; set; }
        public string AutoCategory { get; set; }
        public string PlainOverview { get; set; }
        public List<ConceptMeta> Concepts { get; set; }
        public List<HighlightItem> Java21Highlights { get; set; }
        public List<PitfallItem> Pitfalls { get; set; }
        public List<CodeSection> CodeSections { get; set; }
        public List<LineExplanation> LineExplanations { get; set; }
        public FlowchartData Flowchart { get; set; }
        public SimpleClassDiagram ClassDiagram { get; set; }
        public UmlSuite Uml { get; set; }
        public List<ExecutionTraceStep> ExecutionTrace { get; set; }
        public List<QuizQuestion> Quiz { get; set; }
        public FocusConceptBanner FocusConcept { get; set; }

        public AnalysisResult()
        {
            Concepts = new List<ConceptMeta>();
            Java21Highlights = new List<HighlightItem>();
            Pitfalls = new List<PitfallItem>();
            CodeSections = new List<CodeSection>();
            LineExplanations = new List<LineExplanation>();
            ExecutionTrace = new List<ExecutionTraceStep>();
            Quiz = new List<QuizQuestion>();
        }
    }

    // ---------------- Database / Dashboard / Runner Models ----------------

    public sealed class AnalysisRecordResult
    {
        public int SnippetId { get; set; }
        public bool IsNewSnippet { get; set; }
        public bool IsCustomExample { get; set; }
        public string AutoCategory { get; set; }
        public int XpGained { get; set; }
    }

    public sealed class QuizSubmitResult
    {
        public string ConceptId { get; set; }
        public string ConceptName { get; set; }
        public bool IsCorrect { get; set; }
        public int XpGained { get; set; }
        public double MasteryScore { get; set; }
        public double Sm2IntervalDays { get; set; }
        public string NextReviewAt { get; set; }
    }

    public sealed class DashboardSummary
    {
        public int TotalXp { get; set; }
        public int Level { get; set; }
        public string LevelTitle { get; set; }
        public int XpInLevel { get; set; }
        public int XpNextLevel { get; set; }
        public double LevelProgressPct { get; set; }
        public int StreakDays { get; set; }
        public int TotalAnalyses { get; set; }
        public int TotalSnippets { get; set; }
        public int FavoriteSnippets { get; set; }
        public int TotalQuizzes { get; set; }
        public double QuizAccuracyPct { get; set; }
        public double OverallMasteryPct { get; set; }
        public double Java21MasteryPct { get; set; }
        public int MasteredCount { get; set; }
        public int DueReviewCount { get; set; }
    }

    public sealed class ConceptMasteryItem
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string Category { get; set; }
        public int Level { get; set; }
        public bool IsJava21 { get; set; }
        public string Summary { get; set; }
        public int ExposureCount { get; set; }
        public int QuizTotal { get; set; }
        public int QuizCorrect { get; set; }
        public double? QuizAccuracyPct { get; set; }
        public double MasteryScore { get; set; }
        public int Sm2Repetitions { get; set; }
        public double Sm2IntervalDays { get; set; }
        public string LastPracticedAt { get; set; }
        public string NextReviewAt { get; set; }
        public bool IsDue { get; set; }
        public string Status { get; set; }
        public string StatusLabel { get; set; }
        public string RecommendedSampleId { get; set; }
        public string PracticeTitle { get; set; }
        public int QuestionCount { get; set; }
    }

    public sealed class LearningRecommendation
    {
        public string Badge { get; set; }
        public string Tone { get; set; }
        public string Title { get; set; }
        public string Reason { get; set; }
        public string ConceptId { get; set; }
        public string SampleId { get; set; }
    }

    public sealed class DailyActivityItem
    {
        public string ActivityDate { get; set; }
        public int AnalysesCount { get; set; }
        public int QuizzesCount { get; set; }
        public int QuizzesCorrect { get; set; }
        public int XpEarned { get; set; }
    }

    public sealed class DashboardData
    {
        public DashboardSummary Summary { get; set; }
        public List<ConceptMasteryItem> Concepts { get; set; }
        public List<ConceptMasteryItem> DueReviews { get; set; }
        public List<ConceptMasteryItem> WeakConcepts { get; set; }
        public List<LearningRecommendation> Recommendations { get; set; }
        public List<DailyActivityItem> RecentActivity { get; set; }

        public DashboardData()
        {
            Concepts = new List<ConceptMasteryItem>();
            DueReviews = new List<ConceptMasteryItem>();
            WeakConcepts = new List<ConceptMasteryItem>();
            Recommendations = new List<LearningRecommendation>();
            RecentActivity = new List<DailyActivityItem>();
        }
    }

    public sealed class SnippetItem
    {
        public int Id { get; set; }
        public string CodeHash { get; set; }
        public string Title { get; set; }
        public string Code { get; set; }
        public int DifficultyLevel { get; set; }
        public string DifficultyLabel { get; set; }
        public string AutoCategory { get; set; }
        public bool IsCustomExample { get; set; }
        public List<string> ConceptIds { get; set; }
        public List<string> ConceptNames { get; set; }
        public string AnalysisSummary { get; set; }
        public string PersonalNote { get; set; }
        public bool IsFavorite { get; set; }
        public int ViewCount { get; set; }
        public string CreatedAt { get; set; }
        public string UpdatedAt { get; set; }

        public SnippetItem()
        {
            ConceptIds = new List<string>();
            ConceptNames = new List<string>();
        }
    }

    public sealed class JdkRunResult
    {
        public bool Ok { get; set; }
        public bool Available { get; set; }
        public string Stage { get; set; }
        public string ClassName { get; set; }
        public int ExitCode { get; set; }
        public string Stdout { get; set; }
        public string Stderr { get; set; }
        public string Message { get; set; }
        public long DurationMs { get; set; }
    }
}
