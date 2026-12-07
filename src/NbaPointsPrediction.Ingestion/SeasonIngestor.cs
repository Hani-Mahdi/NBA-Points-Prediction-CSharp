using System.Globalization;

namespace NbaPointsPrediction.Ingestion;

public static class SeasonIngestor
{
    public static async Task RunAsync(string rawDataDirectory, IEnumerable<int> seasonEndYears)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(rawDataDirectory);
        ArgumentNullException.ThrowIfNull(seasonEndYears);

        Directory.CreateDirectory(rawDataDirectory);

        using var client = new NbaStatsClient();
        foreach (int year in seasonEndYears)
        {
            string season = ToSeasonString(year);

            LeagueGameLogTable teamTable = await client.FetchLeagueGameLogAsync(season, "T").ConfigureAwait(false);
            CleanedGameLog teamLogs = GameLogCleaner.Clean(teamTable, isPlayer: false);
            CsvWriter.Write(Path.Combine(rawDataDirectory, $"game_logs_{year}.csv"), teamLogs.Headers, teamLogs.Rows);

            LeagueGameLogTable playerTable = await client.FetchLeagueGameLogAsync(season, "P").ConfigureAwait(false);
            CleanedGameLog playerLogs = GameLogCleaner.Clean(playerTable, isPlayer: true);
            CsvWriter.Write(Path.Combine(rawDataDirectory, $"player_logs_{year}.csv"), playerLogs.Headers, playerLogs.Rows);
        }
    }

    public static string ToSeasonString(int seasonEndYear)
    {
        int x = seasonEndYear - 1;
        return string.Create(CultureInfo.InvariantCulture, $"{x}-{(x % 100) + 1:00}");
    }
}
