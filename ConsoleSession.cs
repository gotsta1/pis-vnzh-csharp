using System.Globalization;

namespace ResidenceAdvice;

internal sealed class ConsoleSession(ResidenceController controller, TextReader input, TextWriter output)
{
    internal void Run()
    {
        try
        {
            RunMenu();
        }
        catch (EndOfStreamException)
        {
            // Закрытие ввода завершает работу. Сохранение выполняется только после проверки набора.
        }
    }

    private void RunMenu()
    {
        output.WriteLine("Рекомендации по ВНЖ. Раздел 11");
        while (true)
        {
            output.WriteLine();
            foreach (var point in Enum.GetValues<RoadmapPoint>())
                output.WriteLine($"{(int)point + 1}. UC{(int)point + 1} - {RoadmapLabels.Title(point)}");
            output.WriteLine("4. UC4 - Настроить правила рекомендаций");
            output.WriteLine("0. Выход");

            switch (Read("Выберите пункт меню"))
            {
                case "0":
                    return;
                case "1":
                    ShowAdvice(RoadmapPoint.Preparation);
                    break;
                case "2":
                    ShowAdvice(RoadmapPoint.Application);
                    break;
                case "3":
                    ShowAdvice(RoadmapPoint.Confirmation);
                    break;
                case "4":
                    EditRules();
                    break;
                default:
                    output.WriteLine("Введите номер от 0 до 4.");
                    break;
            }
        }
    }

    private void ShowAdvice(RoadmapPoint point)
    {
        var request = controller.RequestAdvice(point);
        string code = RoadmapLabels.Code(request.Point);
        if (!request.Configured)
        {
            output.WriteLine($"Правило пункта {code} не настроено");
            return;
        }

        var answers = new Answers();
        var fields = request.Fields;
        while (true)
        {
            foreach (var field in fields)
                answers = answers.With(field, ReadAnswer(field, point == RoadmapPoint.Preparation));

            var result = controller.SubmitAnswers(point, answers);
            if (result.Kind != AdviceKind.MissingAnswers)
            {
                PrintAdvice(result);
                return;
            }

            output.WriteLine("Заполните пропущенные ответы");
            output.WriteLine(string.Join(", ", result.MissingFields.Select(RoadmapLabels.FieldName)));
            fields = result.MissingFields;
        }
    }

    private bool? ReadAnswer(AnswerField field, bool allowMissing)
    {
        string prompt = RoadmapLabels.Question(field) + " (да/нет" +
                        (allowMissing ? ", Enter - пропуск)" : ")");
        return ReadBoolean(prompt, null, allowMissing);
    }

    private void PrintAdvice(AdviceResult result)
    {
        string code = RoadmapLabels.Code(result.Point);
        switch (result.Kind)
        {
            case AdviceKind.Recommended when result.Variant is { Action: { } action, Deadline: { } deadline }:
                output.WriteLine(action);
                output.WriteLine(RoadmapLabels.FormatDeadline(deadline));
                break;
            case AdviceKind.PrepareDocuments when result.Variant?.TargetPoint is { } target:
                output.WriteLine($"Подготовьте документы по пункту {RoadmapLabels.Code(target)}");
                break;
            case AdviceKind.NotApplicable:
                output.WriteLine($"Рекомендации пункта {code} не подходят для указанных ответов");
                break;
            case AdviceKind.PermitRequired:
                output.WriteLine(result.Variant?.Action ??
                    "Ежегодное подтверждение по пункту 11.3 предназначено для граждан, имеющих ВНЖ");
                break;
            default:
                throw new InvalidOperationException("Правило не содержит ожидаемого варианта рекомендации.");
        }
    }

    private void EditRules()
    {
        var saved = controller.OpenRules();
        output.WriteLine(saved is null ? "Первоначальный ввод правил" : "Сохранённые правила");
        output.WriteLine("Enter оставляет текущее значение, дефис очищает поле.");
        var drafts = Enum.GetValues<RoadmapPoint>().Select(point =>
            new RuleDraft(point, saved?.Rules.SingleOrDefault(rule => rule.Point == point))).ToArray();

        while (true)
        {
            foreach (var draft in drafts)
                Edit(draft);

            var result = controller.SaveRules(new RuleSet(drafts.Select(draft => draft.ToRule()).ToArray()));
            if (result.Saved)
            {
                output.WriteLine("Правила сохранены");
                return;
            }

            output.WriteLine("Заполните обязательные поля");
            foreach (string field in result.MissingFields)
                output.WriteLine($"- {field}");
        }
    }

    private void Edit(RuleDraft draft)
    {
        output.WriteLine($"{RoadmapLabels.Code(draft.Point)} {RoadmapLabels.Title(draft.Point)}");
        foreach (var field in draft.ApplicabilityFields)
        {
            draft.Conditions[field] = ReadBoolean(
                $"Условие «{RoadmapLabels.FieldName(field)}» (да/нет)",
                draft.Conditions.GetValueOrDefault(field), allowEmpty: true, allowClear: true);
        }
        draft.Action = ReadText("Рекомендуемое действие", draft.Action);
        draft.Days = ReadNumber("Срок в днях", draft.Days);
        draft.DayType = ReadChoice("Вид дней (1 - календарные, 2 - рабочие)", draft.DayType);
        draft.StartEvent = ReadChoice(
            "Событие отсчёта (1 - возникновение основания для обращения, " +
            "2 - подготовка комплекта документов, 3 - каждая годовщина выдачи ВНЖ)", draft.StartEvent);
    }

    private bool? ReadBoolean(string prompt, bool? current, bool allowEmpty, bool allowClear = false)
    {
        string? defaultLabel = current switch { true => "да", false => "нет", _ => null };
        while (true)
        {
            switch (Read(prompt, defaultLabel).ToLowerInvariant())
            {
                case "да" or "д" or "1":
                    return true;
                case "нет" or "н" or "2":
                    return false;
                case "" when allowEmpty:
                    return current;
                case "-" when allowClear:
                    return null;
                default:
                    output.WriteLine("Введите «да» или «нет».");
                    break;
            }
        }
    }

    private string? ReadText(string prompt, string? current) => Read(prompt, current) switch
    {
        "" => current,
        "-" => null,
        var text => text
    };

    private int? ReadNumber(string prompt, int? current)
    {
        while (true)
        {
            string value = Read(prompt, current?.ToString(CultureInfo.InvariantCulture));
            if (value is "")
                return current;
            if (value is "-")
                return null;
            if (int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out int number) && number > 0)
                return number;
            output.WriteLine("Введите целое положительное число.");
        }
    }

    private T? ReadChoice<T>(string prompt, T? current) where T : struct, Enum
    {
        var choices = Enum.GetValues<T>();
        string? defaultLabel = current is { } item ? (Array.IndexOf(choices, item) + 1).ToString() : null;
        while (true)
        {
            string value = Read(prompt, defaultLabel);
            if (value is "")
                return current;
            if (value is "-")
                return null;
            if (int.TryParse(value, out int number) && number >= 1 && number <= choices.Length)
                return choices[number - 1];
            output.WriteLine($"Введите номер от 1 до {choices.Length}.");
        }
    }

    private string Read(string label, string? defaultLabel = null)
    {
        // Отдельная строка для вопроса сохраняет читаемость перенаправленного ввода и вывода.
        output.WriteLine(defaultLabel is null ? label : $"{label} [{defaultLabel}]");
        return input.ReadLine()?.Trim() ?? throw new EndOfStreamException();
    }

    private sealed class RuleDraft
    {
        internal RuleDraft(RoadmapPoint point, Rule? saved)
        {
            Point = point;
            var rule = saved ?? new Rule(point, [], []);
            ApplicabilityFields = rule.GetApplicabilityFields().ToArray();
            Conditions = rule.Conditions.ToDictionary(condition => condition.Field, condition => (bool?)condition.Expected);
            var recommended = rule.Variants.SingleOrDefault(variant => variant.Kind == AdviceKind.Recommended);
            Action = recommended?.Action;
            Days = recommended?.Deadline?.Days;
            DayType = recommended?.Deadline?.DayType;
            StartEvent = recommended?.Deadline?.StartEvent;
        }

        internal RoadmapPoint Point { get; }
        internal IReadOnlyList<AnswerField> ApplicabilityFields { get; }
        internal Dictionary<AnswerField, bool?> Conditions { get; }
        internal string? Action { get; set; }
        internal int? Days { get; set; }
        internal DayType? DayType { get; set; }
        internal StartEvent? StartEvent { get; set; }

        internal Rule ToRule()
        {
            var conditions = Conditions.Where(pair => pair.Value.HasValue)
                .Select(pair => new RuleCondition(pair.Key, pair.Value!.Value)).ToArray();
            var deadline = Days is int days && DayType is { } type && StartEvent is { } start
                ? new RelativeDeadline(days, type, start)
                : null;
            var recommended = new RecommendationVariant(AdviceKind.Recommended, Action, deadline);
            RecommendationVariant[] variants = Point switch
            {
                RoadmapPoint.Application => [recommended, new(AdviceKind.NotApplicable),
                    new(AdviceKind.PrepareDocuments, TargetPoint: RoadmapPoint.Preparation)],
                RoadmapPoint.Confirmation => [recommended, new(AdviceKind.PermitRequired,
                    Action: Conditions.GetValueOrDefault(AnswerField.HasPermit) == false
                        ? "Рекомендации пункта 11.3 не подходят для указанных ответов"
                        : null)],
                _ => [recommended, new(AdviceKind.NotApplicable)]
            };
            return new Rule(Point, conditions, variants);
        }
    }
}
