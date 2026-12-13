namespace ResidenceAdvice;

public sealed class ResidenceController(RuleStore ruleStore)
{
    private Rule? activeRule;

    public QuestionsResult RequestAdvice(RoadmapPoint point)
    {
        activeRule = null;
        var rule = ruleStore.Find(point);
        if (rule is null)
            return new QuestionsResult(false, point, []);

        var fields = rule.GetQuestions();
        activeRule = rule;
        return new QuestionsResult(true, point, fields);
    }

    public AdviceResult SubmitAnswers(RoadmapPoint point, Answers answers)
    {
        if (activeRule is not { } rule || rule.Point != point)
            throw new InvalidOperationException("Сначала запросите анкету для выбранного пункта.");

        var missing = rule.FindMissingAnswers(answers);
        if (missing.Count > 0)
            return new AdviceResult(AdviceKind.MissingAnswers, point, null, missing);

        var result = rule.Evaluate(answers);
        activeRule = null;
        return result;
    }

    public RuleSet? OpenRules() => ruleStore.Load();

    public SaveRulesResult SaveRules(RuleSet rules)
    {
        var missing = rules.FindMissingFields();
        if (missing.Count > 0)
            return new SaveRulesResult(false, missing);

        ruleStore.Save(rules);
        return new SaveRulesResult(true, []);
    }
}
