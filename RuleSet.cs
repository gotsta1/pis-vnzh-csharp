namespace ResidenceAdvice;

public sealed record RuleSet(IReadOnlyList<Rule> Rules)
{
    public IReadOnlyList<string> FindMissingFields()
    {
        if (Rules is null || Rules.Any(rule => rule is null || !Enum.IsDefined(rule.Point)))
            return ["Набор правил"];

        var missing = new List<string>();
        foreach (var point in Enum.GetValues<RoadmapPoint>())
        {
            var rules = Rules.Where(rule => rule.Point == point).ToArray();
            if (rules.Length == 1)
                missing.AddRange(FindMissingFields(rules[0]));
            else
                missing.Add($"{RoadmapLabels.Code(point)}.Правило");
        }

        return missing;
    }

    internal static IReadOnlyList<string> FindMissingFields(Rule rule)
    {
        string code = RoadmapLabels.Code(rule.Point);
        var missing = new List<string>();
        var fields = rule.GetApplicabilityFields().ToArray();
        if (rule.Conditions is null || rule.Conditions.Any(condition => condition is null || !fields.Contains(condition.Field)))
        {
            missing.Add($"{code}.Условия");
        }
        else
        {
            foreach (var field in fields)
            {
                if (rule.Conditions.Count(condition => condition.Field == field) != 1)
                    missing.Add($"{code}.Условия.{RoadmapLabels.FieldName(field)}");
            }
        }

        var kinds = rule.GetVariantKinds();
        if (rule.Variants is null || rule.Variants.Any(variant => variant is null || !kinds.Contains(variant.Kind)))
        {
            missing.Add($"{code}.Варианты");
            return missing;
        }
        foreach (var kind in kinds)
        {
            var variants = rule.Variants.Where(variant => variant.Kind == kind).ToArray();
            if (variants.Length != 1)
                missing.Add($"{code}.Варианты.{kind}");
            else
                CheckVariant(variants[0], code, missing);
        }
        return missing;
    }

    private static void CheckVariant(RecommendationVariant variant, string code, List<string> missing)
    {
        if (variant.Kind == AdviceKind.Recommended)
        {
            if (string.IsNullOrWhiteSpace(variant.Action))
                missing.Add($"{code}.Действие");
            if (variant.Deadline is null || variant.Deadline.Days <= 0 ||
                !Enum.IsDefined(variant.Deadline.DayType) || !Enum.IsDefined(variant.Deadline.StartEvent))
                missing.Add($"{code}.Срок");
        }
        else if (variant.Kind == AdviceKind.PrepareDocuments && variant.TargetPoint != RoadmapPoint.Preparation)
        {
            missing.Add($"{code}.ПунктПодготовки");
        }
    }
}
