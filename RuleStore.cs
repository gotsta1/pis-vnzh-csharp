using System.Text.Json;
using System.Text.Json.Serialization;

namespace ResidenceAdvice;

public sealed class RuleStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter(allowIntegerValues: false) }
    };

    private readonly string path;

    public RuleStore(string path) => this.path = Path.GetFullPath(path);

    public Rule? Find(RoadmapPoint point) => Load()?.Rules.SingleOrDefault(rule => rule.Point == point);

    public RuleSet? Load()
    {
        try
        {
            using var file = File.OpenRead(path);
            var set = JsonSerializer.Deserialize<RuleSet>(file, JsonOptions);
            if (set?.Rules is null || set.Rules.Any(InvalidShape) ||
                set.Rules.Select(rule => rule.Point).Distinct().Count() != set.Rules.Count ||
                !set.Rules.All(rule => new RuleSet([rule]).FindMissingFields()
                    .All(field => !field.StartsWith($"{RoadmapLabels.Code(rule.Point)}.", StringComparison.Ordinal))))
            {
                throw new InvalidDataException("Файл правил содержит некорректные данные.");
            }
            return set;
        }
        catch (FileNotFoundException)
        {
            return null;
        }
        catch (DirectoryNotFoundException)
        {
            return null;
        }
        catch (JsonException error)
        {
            throw new InvalidDataException("Файл правил содержит некорректные данные.", error);
        }
    }

    public void Save(RuleSet rules)
    {
        var directory = Path.GetDirectoryName(path)!;
        Directory.CreateDirectory(directory);
        var temporary = Path.Combine(directory, $".rules-{Guid.NewGuid():N}.tmp");
        try
        {
            using (var file = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                JsonSerializer.Serialize(file, rules, JsonOptions);
                file.Flush(flushToDisk: true);
            }
            File.Move(temporary, path, overwrite: true);
        }
        finally
        {
            File.Delete(temporary);
        }
    }

    private static bool InvalidShape(Rule rule) =>
        rule is null || !Enum.IsDefined(rule.Point) || rule.Conditions is null || rule.Variants is null ||
        rule.Conditions.Any(condition => condition is null || !rule.GetApplicabilityFields().Contains(condition.Field)) ||
        rule.Variants.Any(variant => variant is null || !rule.GetVariantKinds().Contains(variant.Kind));
}
