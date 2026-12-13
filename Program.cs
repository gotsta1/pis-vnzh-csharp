using System.Text;
using ResidenceAdvice;

Console.InputEncoding = Encoding.UTF8;
Console.OutputEncoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);

try
{
    switch (args)
    {
        case ["--demo"]:
            return Demo.Run(Console.Out);
        case []:
        case ["--rules", _]:
            string path = args.Length == 0 ? "rules.json" : args[1];
            var controller = new ResidenceController(new RuleStore(path));
            new ConsoleSession(controller, Console.In, Console.Out).Run();
            return 0;
        case ["--help"]:
            ShowUsage(Console.Out);
            return 0;
        default:
            ShowUsage(Console.Error);
            return 2;
    }
}
catch (Exception error) when (error is IOException or UnauthorizedAccessException or InvalidDataException)
{
    Console.Error.WriteLine($"Не удалось обработать файл правил. {error.Message}");
    return 1;
}

static void ShowUsage(TextWriter writer) =>
    writer.WriteLine("Запуск: dotnet run [-- --rules ПУТЬ | -- --demo]");
