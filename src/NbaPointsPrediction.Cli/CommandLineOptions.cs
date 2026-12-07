using System.Globalization;

namespace NbaPointsPrediction.Cli;

public sealed class CommandLineOptions
{
    private readonly Dictionary<string, string> values;

    private CommandLineOptions(string command, Dictionary<string, string> values)
    {
        Command = command;
        this.values = values;
    }

    public string Command { get; }

    public string DataDirectory => Get("data-dir", "data");

    public string ModelsDirectory => Get("models-dir", "models");

    public IReadOnlyList<int> TrainingSeasons => ParseSeasonRange(Get("seasons", "2018-2023"));

    public int PredictionSeason => int.Parse(Get("season", "2025"), CultureInfo.InvariantCulture);

    public double ErrorThreshold => double.Parse(Get("threshold", "0.2"), CultureInfo.InvariantCulture);

    public bool SkipIngest => values.ContainsKey("skip-ingest");

    public static CommandLineOptions Parse(string[] arguments)
    {
        if (arguments.Length == 0)
        {
            return new CommandLineOptions("help", new Dictionary<string, string>());
        }

        var parsed = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        for (var index = 1; index < arguments.Length; index++)
        {
            var argument = arguments[index];
            if (!argument.StartsWith("--", StringComparison.Ordinal))
            {
                throw new ArgumentException($"Unexpected argument '{argument}'.");
            }

            var name = argument[2..];
            var hasValue = index + 1 < arguments.Length && !arguments[index + 1].StartsWith("--", StringComparison.Ordinal);
            parsed[name] = hasValue ? arguments[++index] : "true";
        }

        return new CommandLineOptions(arguments[0].ToLowerInvariant(), parsed);
    }

    public static IReadOnlyList<int> ParseSeasonRange(string range)
    {
        var parts = range.Split('-', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        var first = int.Parse(parts[0], CultureInfo.InvariantCulture);
        var last = parts.Length > 1 ? int.Parse(parts[1], CultureInfo.InvariantCulture) : first;
        if (last < first)
        {
            throw new ArgumentException($"Season range '{range}' is reversed.");
        }

        return Enumerable.Range(first, last - first + 1).ToList();
    }

    private string Get(string name, string fallback) => values.TryGetValue(name, out var value) ? value : fallback;
}
