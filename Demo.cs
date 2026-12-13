namespace ResidenceAdvice;

internal static class Demo
{
    private const string Preparation = "Определите основание обращения. Подготовьте подтверждения дохода и места проживания, медицинские и языковые документы.";
    private const string Application = "Подайте заявление и комплект документов в подразделение МВД. После положительного решения получите ВНЖ.";
    private const string Confirmation = "Направьте уведомление о подтверждении проживания с актуальными сведениями об адресе и доходе.";
    private const string ChangedAction = "Учебная правка: подготовьте подтверждения дохода и места проживания, медицинские и языковые документы.";

    internal static int Run(TextWriter output)
    {
        var directory = Directory.CreateTempSubdirectory("residence-advice-");
        try
        {
            return Demonstrate(Path.Combine(directory.FullName, "rules.json"), output);
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    private static int Demonstrate(string path, TextWriter output)
    {
        int passed = 0;
        int total = 0;

        void Check(string title, string transcript, params string[] expected)
        {
            total++;
            bool success = expected.All(value => transcript.Contains(value, StringComparison.Ordinal));
            if (success)
                passed++;
            output.WriteLine($"{total}. {(success ? "OK" : "Ошибка")} - {title}");
            if (!success)
                output.WriteLine(transcript);
        }

        output.WriteLine("Демонстрация UC1-UC4. Используется временный файл правил.");
        foreach (string menu in new[] { "1", "2", "3" })
        {
            Check($"UC{menu}: запрошенное правило ещё отсутствует", RunSession(path, menu, "0"),
                $"Правило пункта 11.{menu} не настроено");
        }

        string initial = RunSession(path, [
            "4",
            "нет", "да", "", "30", "1", "1",
            "нет", "да", Application, "10", "2", "2",
            "да", Confirmation, "60", "1", "3",
            "", "", Preparation, .. IgnoredFields(14), "0"]);
        Check("UC4: первоначальный ввод с пропуском, исправление и сохранение", initial,
            "Первоначальный ввод правил", "Заполните обязательные поля", "11.1.Действие", "Правила сохранены");

        Check("UC1: подготовка основания и документов", RunSession(path, "1", "нет", "да", "0"),
            Preparation, "В течение 30 календарных дней со дня возникновения основания");
        Check("UC1, 3а: у гражданина уже есть ВНЖ", RunSession(path, "1", "да", "да", "0"),
            "Рекомендации пункта 11.1 не подходят");
        Check("UC1, 3а: проживание более трёх лет не планируется", RunSession(path, "1", "нет", "нет", "0"),
            "Рекомендации пункта 11.1 не подходят");
        Check("UC1, 3б: пропуск заполнен при повторной передаче", RunSession(path, "1", "", "да", "нет", "0"),
            "Заполните пропущенные ответы", "Наличие ВНЖ", Preparation);

        Check("UC2: подача заявления при готовом комплекте", RunSession(path, "2", "нет", "да", "да", "0"),
            Application, "В течение 10 рабочих дней со дня подготовки комплекта документов");
        Check("UC2, 3а: неготовый комплект, отсылка к 11.1", RunSession(path, "2", "нет", "да", "нет", "0"),
            "Подготовьте документы по пункту 11.1");
        Check("UC2, 3б: у гражданина уже есть ВНЖ", RunSession(path, "2", "да", "да", "нет", "0"),
            "Рекомендации пункта 11.2 не подходят");
        Check("UC2, 3б: проживание более трёх лет не планируется",
            RunSession(path, "2", "нет", "нет", "да", "0"), "Рекомендации пункта 11.2 не подходят");

        Check("UC3: ежегодное подтверждение при наличии ВНЖ", RunSession(path, "3", "да", "0"),
            Confirmation, "В течение 60 календарных дней после каждой годовщины выдачи ВНЖ");
        Check("UC3, 3а: у гражданина нет ВНЖ", RunSession(path, "3", "нет", "0"),
            "Ежегодное подтверждение по пункту 11.3 предназначено для граждан, имеющих ВНЖ");

        var previous = File.ReadAllBytes(path);
        string incompleteEdit = RunSession(path, ["4", "", "", "-", .. IgnoredFields(14)]);
        Check("UC4, 3а: неполная правка оставляет сохранённый набор прежним",
            incompleteEdit + (previous.SequenceEqual(File.ReadAllBytes(path)) ? "Байты совпадают" : ""),
            "Сохранённые правила", "Заполните обязательные поля", "11.1.Действие", "Байты совпадают");

        string changed = RunSession(path, [
            "4", "", "нет", ChangedAction, "45", .. IgnoredFields(13), "1", "нет", "нет", "0"]);
        Check("UC4: изменение условия, действия и срока действует в том же сеансе", changed,
            "Сохранённые правила", "Правила сохранены", ChangedAction, "В течение 45 календарных дней");
        Check("UC1: бывшая подходящая анкета отклоняется после изменения и повторного чтения",
            RunSession(path, "1", "нет", "да", "0"), "Рекомендации пункта 11.1 не подходят");
        Check("UC1: обновлённые действие и срок доступны в новом экземпляре программы",
            RunSession(path, "1", "нет", "нет", "0"), ChangedAction, "В течение 45 календарных дней");

        output.WriteLine($"Проверки пройдены: {passed} из {total}.");
        output.WriteLine($"Пример рекомендации UC2: {Application}");
        output.WriteLine("Срок UC2: в течение 10 рабочих дней со дня подготовки комплекта документов.");
        return passed == total ? 0 : 1;
    }

    private static string[] IgnoredFields(int count) => Enumerable.Repeat("", count).ToArray();

    private static string RunSession(string path, params string[] lines)
    {
        var controller = new ResidenceController(new RuleStore(path));
        using var input = new StringReader(string.Join('\n', lines) + '\n');
        using var output = new StringWriter();
        new ConsoleSession(controller, input, output).Run();
        return output.ToString();
    }
}
