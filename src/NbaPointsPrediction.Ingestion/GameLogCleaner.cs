using System.Globalization;

namespace NbaPointsPrediction.Ingestion;

public sealed class CleanedGameLog
{
    public CleanedGameLog(IReadOnlyList<string> headers, IReadOnlyList<IReadOnlyList<string?>> rows)
    {
        Headers = headers;
        Rows = rows;
    }

    public IReadOnlyList<string> Headers { get; }

    public IReadOnlyList<IReadOnlyList<string?>> Rows { get; }
}

public static class GameLogCleaner
{
    public static CleanedGameLog Clean(LeagueGameLogTable table, bool isPlayer)
    {
        ArgumentNullException.ThrowIfNull(table);

        var headers = table.Headers.Select(header => header.ToLowerInvariant()).ToList();
        int matchupIndex = RequireColumn(headers, "matchup");
        int gameDateIndex = RequireColumn(headers, "game_date");
        int teamIdIndex = RequireColumn(headers, "team_id");
        int teamAbbreviationIndex = RequireColumn(headers, "team_abbreviation");

        var rows = table.Rows.Select(row =>
        {
            var copy = new List<string?>(row);
            if (copy.Count < headers.Count)
            {
                while (copy.Count < headers.Count)
                {
                    copy.Add(null);
                }
            }

            copy[gameDateIndex] = FormatGameDate(copy[gameDateIndex]);
            return copy;
        }).ToList();

        var abbreviationToId = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (List<string?> row in rows)
        {
            string? abbreviation = row[teamAbbreviationIndex];
            string? teamId = row[teamIdIndex];
            if (string.IsNullOrEmpty(abbreviation) || string.IsNullOrEmpty(teamId))
            {
                continue;
            }

            if (!abbreviationToId.ContainsKey(abbreviation))
            {
                abbreviationToId[abbreviation] = teamId;
            }
        }

        foreach (List<string?> row in rows)
        {
            string matchup = row[matchupIndex] ?? string.Empty;
            string oppAbr = matchup.Length <= 3 ? matchup : matchup[^3..];
            row.Add(oppAbr);
            row.Add(abbreviationToId.TryGetValue(oppAbr, out string? oppId) ? oppId : null);
            row.Add(matchup.Contains("vs.", StringComparison.Ordinal) ? "True" : "False");
        }

        headers.Add("opp_abr");
        headers.Add("opp_id");
        headers.Add("home");

        IEnumerable<List<string?>> selected = rows;
        if (isPlayer)
        {
            int minIndex = RequireColumn(headers, "min");
            int playerIdIndex = RequireColumn(headers, "player_id");
            selected = rows
                .Where(row => TryParseDouble(row[minIndex], out double minutes) && minutes > 0)
                .OrderBy(row => ParseInt64(row[playerIdIndex]))
                .ThenBy(row => ParseDate(row[gameDateIndex]));
        }
        else
        {
            int teamNameIndex = RequireColumn(headers, "team_name");
            selected = rows
                .OrderBy(row => row[teamNameIndex] ?? string.Empty, StringComparer.Ordinal)
                .ThenBy(row => ParseDate(row[gameDateIndex]));
        }

        var cleanedRows = selected
            .Select(row => (IReadOnlyList<string?>)row)
            .ToList();

        return new CleanedGameLog(headers, cleanedRows);
    }

    private static int RequireColumn(IReadOnlyList<string> headers, string name)
    {
        for (int i = 0; i < headers.Count; i++)
        {
            if (headers[i] == name)
            {
                return i;
            }
        }

        throw new InvalidOperationException($"Missing required column '{name}'.");
    }

    private static string? FormatGameDate(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return value;
        }

        if (DateTime.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out DateTime parsed)
            || DateTime.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.None, out parsed))
        {
            return parsed.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        }

        return value;
    }

    private static DateTime ParseDate(string? value)
    {
        if (DateTime.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime parsed))
        {
            return parsed;
        }

        return DateTime.MaxValue;
    }

    private static long ParseInt64(string? value)
    {
        if (long.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out long parsed))
        {
            return parsed;
        }

        return long.MaxValue;
    }

    private static bool TryParseDouble(string? value, out double parsed)
    {
        return double.TryParse(value, NumberStyles.Float | NumberStyles.AllowThousands, CultureInfo.InvariantCulture, out parsed);
    }
}
