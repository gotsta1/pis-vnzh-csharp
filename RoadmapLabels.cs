namespace ResidenceAdvice;

internal static class RoadmapLabels
{
    internal static string Code(RoadmapPoint point) => point switch
    {
        RoadmapPoint.Preparation => "11.1",
        RoadmapPoint.Application => "11.2",
        RoadmapPoint.Confirmation => "11.3",
        _ => throw new ArgumentOutOfRangeException(nameof(point))
    };

    internal static string Title(RoadmapPoint point) => point switch
    {
        RoadmapPoint.Preparation => "Подготовка основания и документов для ВНЖ",
        RoadmapPoint.Application => "Получение ВНЖ",
        RoadmapPoint.Confirmation => "Ежегодное подтверждение проживания",
        _ => throw new ArgumentOutOfRangeException(nameof(point))
    };

    internal static string Question(AnswerField field) => field switch
    {
        AnswerField.HasPermit => "У вас есть ВНЖ?",
        AnswerField.PlansOverThreeYears => "Вы планируете жить в РФ более трёх лет?",
        AnswerField.DocumentsReady => "Комплект документов готов?",
        _ => throw new ArgumentOutOfRangeException(nameof(field))
    };

    internal static string FieldName(AnswerField field) => field switch
    {
        AnswerField.HasPermit => "Наличие ВНЖ",
        AnswerField.PlansOverThreeYears => "Проживание в РФ более трёх лет",
        AnswerField.DocumentsReady => "Готовность комплекта документов",
        _ => throw new ArgumentOutOfRangeException(nameof(field))
    };

    internal static string EventName(StartEvent startEvent) => startEvent switch
    {
        StartEvent.GroundsArise => "возникновение основания для обращения",
        StartEvent.DocumentsPrepared => "подготовка комплекта документов",
        StartEvent.PermitAnniversary => "каждая годовщина выдачи ВНЖ",
        _ => throw new ArgumentOutOfRangeException(nameof(startEvent))
    };

    internal static string FormatDeadline(RelativeDeadline deadline)
    {
        string start = deadline.StartEvent switch
        {
            StartEvent.GroundsArise => "со дня возникновения основания для обращения, указанного в анкете",
            StartEvent.DocumentsPrepared => "со дня подготовки комплекта документов",
            StartEvent.PermitAnniversary => "после каждой годовщины выдачи ВНЖ",
            _ => throw new ArgumentOutOfRangeException(nameof(deadline))
        };
        bool singular = deadline.Days % 10 == 1 && deadline.Days % 100 != 11;
        string days = (deadline.DayType, singular) switch
        {
            (DayType.Working, true) => "рабочего дня",
            (DayType.Working, false) => "рабочих дней",
            (DayType.Calendar, true) => "календарного дня",
            _ => "календарных дней"
        };
        return $"В течение {deadline.Days} {days} {start}.";
    }
}
