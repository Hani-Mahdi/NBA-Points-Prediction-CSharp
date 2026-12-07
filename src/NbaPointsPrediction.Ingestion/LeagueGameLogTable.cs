using System.Globalization;
using System.Text.Json;

namespace NbaPointsPrediction.Ingestion;

public sealed class LeagueGameLogTable
{
    public LeagueGameLogTable(IReadOnlyList<string> headers, IReadOnlyList<IReadOnlyList<string?>> rows)
    {
        Headers = headers;
        Rows = rows;
    }

    public IReadOnlyList<string> Headers { get; }

    public IReadOnlyList<IReadOnlyList<string?>> Rows { get; }

    public static LeagueGameLogTable Parse(string json)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(json);

        using JsonDocument document = JsonDocument.Parse(json);
        JsonElement root = document.RootElement;

        if (!root.TryGetProperty("resultSets", out JsonElement resultSets)
            || resultSets.ValueKind != JsonValueKind.Array
            || resultSets.GetArrayLength() == 0)
        {
            throw new InvalidOperationException("NBA stats response is missing resultSets[0].");
        }

        JsonElement table = resultSets[0];
        if (!table.TryGetProperty("headers", out JsonElement headersElement)
            || headersElement.ValueKind != JsonValueKind.Array)
        {
            throw new InvalidOperationException("NBA stats response is missing resultSets[0].headers.");
        }

        if (!table.TryGetProperty("rowSet", out JsonElement rowsElement)
            || rowsElement.ValueKind != JsonValueKind.Array)
        {
            throw new InvalidOperationException("NBA stats response is missing resultSets[0].rowSet.");
        }

        var headers = new List<string>(headersElement.GetArrayLength());
        foreach (JsonElement header in headersElement.EnumerateArray())
        {
            headers.Add(header.GetString() ?? string.Empty);
        }

        var rows = new List<IReadOnlyList<string?>>(rowsElement.GetArrayLength());
        foreach (JsonElement row in rowsElement.EnumerateArray())
        {
            var cells = new List<string?>(headers.Count);
            foreach (JsonElement cell in row.EnumerateArray())
            {
                cells.Add(FormatCell(cell));
            }

            rows.Add(cells);
        }

        return new LeagueGameLogTable(headers, rows);
    }

    private static string? FormatCell(JsonElement cell)
    {
        switch (cell.ValueKind)
        {
            case JsonValueKind.Null:
            case JsonValueKind.Undefined:
                return null;
            case JsonValueKind.String:
                return cell.GetString();
            case JsonValueKind.True:
                return "True";
            case JsonValueKind.False:
                return "False";
            case JsonValueKind.Number:
                if (cell.TryGetInt64(out long integer))
                {
                    return integer.ToString(CultureInfo.InvariantCulture);
                }

                if (cell.TryGetDecimal(out decimal number))
                {
                    return number.ToString(CultureInfo.InvariantCulture);
                }

                return cell.GetRawText();
            default:
                return cell.GetRawText();
        }
    }
}
