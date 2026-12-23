using System.Globalization;
using System.Text;

namespace OnlineSrs.Api.Infrastructure.Export;

/// <summary>
/// Writes CSV for spreadsheets (US-22). Text cells that start with = + - @ (or a tab or carriage return) are prefixed
/// with an apostrophe, so a spreadsheet shows them as text and cannot run them as a formula. Cells with a comma, a quote
/// or a line break are quoted, and quotes inside are doubled.
/// </summary>
public static class CsvWriter
{
    public static string Cell(object? value)
    {
        switch (value)
        {
            case null:
                return "";
            case string text:
                return EscapeText(text);
            case IFormattable number:
                // Numbers and dates are written as they are: they are data, not text a user typed.
                return EscapeText(number.ToString(null, CultureInfo.InvariantCulture), neutralise: false);
            default:
                return EscapeText(value.ToString() ?? "");
        }
    }

    private static string EscapeText(string text, bool neutralise = true)
    {
        if (neutralise && text.Length > 0 && text[0] is '=' or '+' or '-' or '@' or '\t' or '\r')
        {
            text = "'" + text;
        }

        return text.IndexOfAny([',', '"', '\r', '\n']) >= 0 ? "\"" + text.Replace("\"", "\"\"") + "\"" : text;
    }

    public static string Write(IEnumerable<IEnumerable<object?>> rows)
    {
        var builder = new StringBuilder();
        foreach (var row in rows)
        {
            builder.Append(string.Join(',', row.Select(Cell))).Append("\r\n");
        }

        return builder.ToString();
    }
}
