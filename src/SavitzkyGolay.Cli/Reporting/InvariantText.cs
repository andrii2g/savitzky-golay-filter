using System.Globalization;

namespace SavitzkyGolay.Cli.Reporting;

internal static class InvariantText
{
    public static string Number(double value) => value.ToString("G17", CultureInfo.InvariantCulture);

    public static string PlotNumber(double value) => value.ToString("G12", CultureInfo.InvariantCulture);

    public static string AxisNumber(double value) => value.ToString("G6", CultureInfo.InvariantCulture);

    public static string Csv(string value)
    {
        if (!value.ContainsAny([',', '"', '\r', '\n']))
        {
            return value;
        }

        return $"\"{value.Replace("\"", "\"\"", StringComparison.Ordinal)}\"";
    }
}
