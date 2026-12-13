namespace ResidenceAdvice;

public sealed record Rule(
    RoadmapPoint Point,
    IReadOnlyList<RuleCondition> Conditions,
    IReadOnlyList<RecommendationVariant> Variants)
{
    public IReadOnlyList<AnswerField> GetQuestions() => Point switch
    {
        RoadmapPoint.Preparation => [AnswerField.HasPermit, AnswerField.PlansOverThreeYears],
        RoadmapPoint.Application => [AnswerField.HasPermit, AnswerField.PlansOverThreeYears, AnswerField.DocumentsReady],
        RoadmapPoint.Confirmation => [AnswerField.HasPermit],
        _ => throw new ArgumentOutOfRangeException(nameof(Point))
    };

    public IReadOnlyList<AnswerField> FindMissingAnswers(Answers answers) =>
        GetQuestions().Where(field => answers.Get(field) is null).ToArray();

    public AdviceResult Evaluate(Answers answers)
    {
        AdviceKind kind;
        if (!Conditions.All(condition => answers.Get(condition.Field) == condition.Expected))
        {
            kind = Point == RoadmapPoint.Confirmation ? AdviceKind.PermitRequired : AdviceKind.NotApplicable;
        }
        else if (Point == RoadmapPoint.Application && answers.DocumentsReady == false)
        {
            kind = AdviceKind.PrepareDocuments;
        }
        else
        {
            kind = AdviceKind.Recommended;
        }

        return new AdviceResult(kind, Point, Variants.Single(variant => variant.Kind == kind), []);
    }

    internal IEnumerable<AnswerField> GetApplicabilityFields() =>
        GetQuestions().Where(field => field != AnswerField.DocumentsReady);

    internal IReadOnlyList<AdviceKind> GetVariantKinds() => Point switch
    {
        RoadmapPoint.Application => [AdviceKind.Recommended, AdviceKind.NotApplicable, AdviceKind.PrepareDocuments],
        RoadmapPoint.Confirmation => [AdviceKind.Recommended, AdviceKind.PermitRequired],
        _ => [AdviceKind.Recommended, AdviceKind.NotApplicable]
    };
}
