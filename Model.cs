namespace ResidenceAdvice;

public enum RoadmapPoint { Preparation, Application, Confirmation }
public enum AnswerField { HasPermit, PlansOverThreeYears, DocumentsReady }
public enum DayType { Calendar, Working }
public enum StartEvent { GroundsArise, DocumentsPrepared, PermitAnniversary }
public enum AdviceKind { Recommended, NotApplicable, PrepareDocuments, PermitRequired, MissingAnswers }

public sealed record Answers(
    bool? HasPermit = null,
    bool? PlansOverThreeYears = null,
    bool? DocumentsReady = null)
{
    public bool? Get(AnswerField field) => field switch
    {
        AnswerField.HasPermit => HasPermit,
        AnswerField.PlansOverThreeYears => PlansOverThreeYears,
        AnswerField.DocumentsReady => DocumentsReady,
        _ => throw new ArgumentOutOfRangeException(nameof(field))
    };

    internal Answers With(AnswerField field, bool? value) => field switch
    {
        AnswerField.HasPermit => this with { HasPermit = value },
        AnswerField.PlansOverThreeYears => this with { PlansOverThreeYears = value },
        AnswerField.DocumentsReady => this with { DocumentsReady = value },
        _ => throw new ArgumentOutOfRangeException(nameof(field))
    };
}

public sealed record RuleCondition(AnswerField Field, bool Expected);
public sealed record RelativeDeadline(int Days, DayType DayType, StartEvent StartEvent);
public sealed record RecommendationVariant(
    AdviceKind Kind,
    string? Action = null,
    RelativeDeadline? Deadline = null,
    RoadmapPoint? TargetPoint = null);

public sealed record QuestionsResult(bool Configured, RoadmapPoint Point, IReadOnlyList<AnswerField> Fields);
public sealed record AdviceResult(
    AdviceKind Kind,
    RoadmapPoint Point,
    RecommendationVariant? Variant,
    IReadOnlyList<AnswerField> MissingFields);
public sealed record SaveRulesResult(bool Saved, IReadOnlyList<string> MissingFields);
