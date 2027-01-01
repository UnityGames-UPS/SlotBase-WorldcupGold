using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

/// <summary>Builds the info page text from the data the server sends at game start.</summary>
internal static class InfoPageText
{
    /// <summary>One line per match count, highest first, e.g. "5x  600".</summary>
    internal static string Payouts(GameConfig config, int symbolId)
    {
        SymbolInfo symbol = Find(config, symbolId);
        if (symbol?.multipliers == null) return null;

        List<(int matches, string pay)> rows = symbol.multipliers
            .Select((pay, index) => (symbol.minMatch + index, pay))
            .Where(row => row.pay > 0)
            .Select(row => (row.Item1, row.pay.ToString("0.###", CultureInfo.InvariantCulture)))
            .Reverse()
            .ToList();
        if (rows.Count == 0) return null;

        // In this font two spaces are as wide as one digit, which lines the numbers up on the right.
        int longest = rows.Max(row => row.pay.Length);
        if (longest < 3) longest = 3;
        return string.Join("\n", rows.Select(row =>
            row.matches + "x" + new string(' ', 2 + 2 * (longest - row.pay.Length)) + row.pay));
    }

    /// <summary>The server descriptions of these symbols, with the live scatter and free spin counts.</summary>
    internal static string Descriptions(GameConfig config, params int[] symbolIds)
    {
        string text = string.Join(" ", symbolIds
            .Select(id => Find(config, id)?.description?.Trim())
            .Where(description => !string.IsNullOrEmpty(description)));

        if (config.scatterTriggerCount > 0)
            text = Regex.Replace(text, @"\b\d+(?=\s+scatters?\b)", config.scatterTriggerCount.ToString(), RegexOptions.IgnoreCase);
        if (config.initialFreeSpins > 0)
            text = Regex.Replace(text, @"\b\d+(?=\s+free spins?\b)", config.initialFreeSpins.ToString(), RegexOptions.IgnoreCase);
        return text;
    }

    private static SymbolInfo Find(GameConfig config, int symbolId)
    {
        return config?.symbols?.Find(symbol => symbol.id == symbolId);
    }
}
