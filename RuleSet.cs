namespace ResidenceAdvice;

public sealed record RuleSet(IReadOnlyList<Rule> Rules)
{
    public IReadOnlyList<string> FindMissingFields()
    {
        var missing = new List<string>();
        foreach (var point in Enum.GetValues<RoadmapPoint>())
        {
            string code = RoadmapLabels.Code(point);
            var rules = Rules.Where(rule => rule.Point == point).ToArray();
            if (rules.Length != 1)
            {
                missing.Add($"{code}.Правило");
                continue;
            }

            var rule = rules[0];
            foreach (var field in rule.GetApplicabilityFields())
            {
                if (rule.Conditions.Count(condition => condition.Field == field) != 1)
                    missing.Add($"{code}.Условия.{RoadmapLabels.FieldName(field)}");
            }

            foreach (var kind in rule.GetVariantKinds())
            {
                var variants = rule.Variants.Where(variant => variant.Kind == kind).ToArray();
                if (variants.Length != 1)
                {
                    missing.Add($"{code}.Варианты.{kind}");
                    continue;
                }

                var variant = variants[0];
                if (kind == AdviceKind.Recommended)
                {
                    if (string.IsNullOrWhiteSpace(variant.Action))
                        missing.Add($"{code}.Действие");
                    if (variant.Deadline is null || variant.Deadline.Days <= 0 ||
                        !Enum.IsDefined(variant.Deadline.DayType) || !Enum.IsDefined(variant.Deadline.StartEvent))
                        missing.Add($"{code}.Срок");
                }
                else if (kind == AdviceKind.PrepareDocuments && variant.TargetPoint != RoadmapPoint.Preparation)
                {
                    missing.Add($"{code}.ПунктПодготовки");
                }
            }
        }

        return missing;
    }
}
