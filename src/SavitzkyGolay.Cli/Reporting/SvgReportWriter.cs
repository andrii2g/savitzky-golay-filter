using System.Xml.Linq;
using SavitzkyGolay.Core.Analysis;

namespace SavitzkyGolay.Cli.Reporting;

public sealed record PlotSeries(string Name, IReadOnlyList<double> X, IReadOnlyList<double> Y, string Color, string Dash = "");

public static class SvgReportWriter
{
    private static readonly XNamespace Svg = "http://www.w3.org/2000/svg";
    private const double Width = 1200;
    private const double Height = 700;
    private const double Left = 140;
    private const double Right = 70;
    private const double Top = 85;
    private const double Bottom = 100;

    public static void WriteLinePlot(
        string path,
        string title,
        string description,
        string xLabel,
        string yLabel,
        IReadOnlyList<PlotSeries> series)
    {
        if (series.Count == 0 || series.Any(item => item.X.Count != item.Y.Count || item.X.Count == 0))
        {
            throw new ArgumentException("plot series must be non-empty and aligned.", nameof(series));
        }

        var allX = series.SelectMany(item => item.X).ToArray();
        var allY = series.SelectMany(item => item.Y).ToArray();
        EnsureFinite(allX);
        EnsureFinite(allY);
        var (xMin, xMax) = Range(allX);
        var (yMin, yMax) = Range(allY);
        var plotWidth = Width - Left - Right;
        var plotHeight = Height - Top - Bottom;
        var root = Root(title, description);
        root.Add(new XElement(Svg + "rect",
            new XAttribute("x", 0), new XAttribute("y", 0),
            new XAttribute("width", Width), new XAttribute("height", Height),
            new XAttribute("fill", "white")));
        root.Add(new XElement(Svg + "text",
            new XAttribute("x", Width / 2), new XAttribute("y", 35),
            new XAttribute("text-anchor", "middle"), new XAttribute("font-size", 24), title));
        AddAxes(root, xMin, xMax, yMin, yMax, xLabel, yLabel, plotWidth, plotHeight);

        for (var seriesIndex = 0; seriesIndex < series.Count; seriesIndex++)
        {
            var item = series[seriesIndex];
            var points = Downsample(item.X, item.Y, 1000)
                .Select(point => $"{InvariantText.PlotNumber(Map(point.X, xMin, xMax, Left, Left + plotWidth))},{InvariantText.PlotNumber(Map(point.Y, yMin, yMax, Top + plotHeight, Top))}");
            var polyline = new XElement(Svg + "polyline",
                new XAttribute("fill", "none"),
                new XAttribute("stroke", item.Color),
                new XAttribute("stroke-width", seriesIndex == 0 ? 2.5 : 2),
                new XAttribute("points", string.Join(' ', points)));
            if (!string.IsNullOrEmpty(item.Dash))
            {
                polyline.Add(new XAttribute("stroke-dasharray", item.Dash));
            }

            root.Add(polyline);
            var legendY = 60 + (seriesIndex * 22);
            root.Add(new XElement(Svg + "line",
                new XAttribute("x1", Width - 230), new XAttribute("x2", Width - 190),
                new XAttribute("y1", legendY), new XAttribute("y2", legendY),
                new XAttribute("stroke", item.Color), new XAttribute("stroke-width", 3),
                string.IsNullOrEmpty(item.Dash) ? null : new XAttribute("stroke-dasharray", item.Dash)));
            root.Add(new XElement(Svg + "text",
                new XAttribute("x", Width - 180), new XAttribute("y", legendY + 5),
                new XAttribute("font-size", 14), item.Name));
        }

        Save(path, root);
    }

    public static void WriteCoefficientPlot(string path, string title, IReadOnlyList<double> coefficients)
    {
        EnsureFinite(coefficients);
        var x = Enumerable.Range(0, coefficients.Count).Select(index => (double)index - (coefficients.Count / 2)).ToArray();
        var (yMin, yMax) = Range(coefficients.Append(0).ToArray());
        var plotWidth = Width - Left - Right;
        var plotHeight = Height - Top - Bottom;
        var root = Root(title, "Stem plot of convolution coefficients; negative weights are shown below zero.");
        root.Add(new XElement(Svg + "rect", new XAttribute("width", Width), new XAttribute("height", Height), new XAttribute("fill", "white")));
        root.Add(new XElement(Svg + "text", new XAttribute("x", Width / 2), new XAttribute("y", 35), new XAttribute("text-anchor", "middle"), new XAttribute("font-size", 24), title));
        AddAxes(root, x.Min(), x.Max(), yMin, yMax, "sample offset", "coefficient", plotWidth, plotHeight);
        var zero = Map(0, yMin, yMax, Top + plotHeight, Top);
        for (var index = 0; index < coefficients.Count; index++)
        {
            var px = Map(x[index], x.Min(), x.Max(), Left, Left + plotWidth);
            var py = Map(coefficients[index], yMin, yMax, Top + plotHeight, Top);
            root.Add(new XElement(Svg + "line",
                new XAttribute("x1", InvariantText.PlotNumber(px)), new XAttribute("x2", InvariantText.PlotNumber(px)),
                new XAttribute("y1", InvariantText.PlotNumber(zero)), new XAttribute("y2", InvariantText.PlotNumber(py)),
                new XAttribute("stroke", "#7b2cbf"), new XAttribute("stroke-width", 3)));
            root.Add(new XElement(Svg + "circle",
                new XAttribute("cx", InvariantText.PlotNumber(px)), new XAttribute("cy", InvariantText.PlotNumber(py)),
                new XAttribute("r", 4), new XAttribute("fill", "#7b2cbf")));
        }

        Save(path, root);
    }

    public static void WriteSweep(string path, SweepResult sweep)
    {
        var peakAvailable = sweep.Experiments.Any(result => result.SavitzkyGolay.Metrics.PeakHeightAbsoluteError is not null);
        var x = sweep.Experiments.Select(result => result.SavitzkyGolay.Metrics.FilteredRmse).ToArray();
        var y = sweep.Experiments.Select(result => peakAvailable
            ? Math.Abs(result.SavitzkyGolay.Metrics.PeakHeightAbsoluteError ?? 0)
            : result.SavitzkyGolay.Timing.FilteringMicroseconds).ToArray();
        EnsureFinite(x);
        EnsureFinite(y);
        var (xMin, xMax) = Range(x);
        var (yMin, yMax) = Range(y);
        var plotWidth = Width - Left - 300;
        var plotHeight = Height - Top - Bottom;
        var root = Root("Sweep trade-off", peakAvailable
            ? "Filtered RMSE versus absolute peak-height distortion."
            : "Filtered RMSE versus indicative filtering runtime; peak metrics are unavailable.");
        root.Add(new XElement(Svg + "rect", new XAttribute("width", Width), new XAttribute("height", Height), new XAttribute("fill", "white")));
        root.Add(new XElement(Svg + "text", new XAttribute("x", Width / 2), new XAttribute("y", 35), new XAttribute("text-anchor", "middle"), new XAttribute("font-size", 24), "Sweep trade-off"));
        AddAxes(root, xMin, xMax, yMin, yMax, "filtered RMSE", peakAvailable ? "absolute peak distortion" : "filtering microseconds", plotWidth, plotHeight);
        root.Add(new XElement(Svg + "text", new XAttribute("x", Left + plotWidth + 30), new XAttribute("y", Top), new XAttribute("font-size", 14), new XAttribute("font-weight", "bold"), "Configurations"));
        for (var index = 0; index < x.Length; index++)
        {
            var px = Map(x[index], xMin, xMax, Left, Left + plotWidth);
            var py = Map(y[index], yMin, yMax, Top + plotHeight, Top);
            var result = sweep.Experiments[index];
            var label = $"W{result.Options.Filter.WindowLength}/P{result.Options.Filter.PolynomialDegree}";
            var labelX = Left + plotWidth + 30;
            var labelY = Top + 28 + (index * 34);
            root.Add(new XElement(Svg + "circle", new XAttribute("cx", InvariantText.PlotNumber(px)), new XAttribute("cy", InvariantText.PlotNumber(py)), new XAttribute("r", 5), new XAttribute("fill", "#0077b6")));
            root.Add(new XElement(Svg + "line", new XAttribute("x1", px), new XAttribute("y1", py), new XAttribute("x2", labelX), new XAttribute("y2", labelY), new XAttribute("stroke", "#888"), new XAttribute("stroke-width", 0.8)));
            root.Add(new XElement(Svg + "text", new XAttribute("x", InvariantText.PlotNumber(labelX + 3)), new XAttribute("y", InvariantText.PlotNumber(labelY)), new XAttribute("font-size", 12), label));
        }

        Save(path, root);
    }

    private static XElement Root(string title, string description) => new(Svg + "svg",
        new XAttribute("version", "1.1"),
        new XAttribute("width", Width),
        new XAttribute("height", Height),
        new XAttribute("viewBox", $"0 0 {Width} {Height}"),
        new XElement(Svg + "title", title),
        new XElement(Svg + "desc", description));

    private static void AddAxes(
        XElement root,
        double xMin,
        double xMax,
        double yMin,
        double yMax,
        string xLabel,
        string yLabel,
        double plotWidth,
        double plotHeight)
    {
        root.Add(new XElement(Svg + "line", new XAttribute("x1", Left), new XAttribute("x2", Left + plotWidth), new XAttribute("y1", Top + plotHeight), new XAttribute("y2", Top + plotHeight), new XAttribute("stroke", "black")));
        root.Add(new XElement(Svg + "line", new XAttribute("x1", Left), new XAttribute("x2", Left), new XAttribute("y1", Top), new XAttribute("y2", Top + plotHeight), new XAttribute("stroke", "black")));
        for (var tick = 0; tick <= 5; tick++)
        {
            var fraction = tick / 5.0;
            var x = Left + (fraction * plotWidth);
            var y = Top + plotHeight - (fraction * plotHeight);
            var xValue = xMin + (fraction * (xMax - xMin));
            var yValue = yMin + (fraction * (yMax - yMin));
            root.Add(new XElement(Svg + "line", new XAttribute("x1", x), new XAttribute("x2", x), new XAttribute("y1", Top + plotHeight), new XAttribute("y2", Top + plotHeight + 6), new XAttribute("stroke", "black")));
            root.Add(new XElement(Svg + "text", new XAttribute("x", x), new XAttribute("y", Top + plotHeight + 24), new XAttribute("text-anchor", "middle"), new XAttribute("font-size", 12), InvariantText.AxisNumber(xValue)));
            root.Add(new XElement(Svg + "line", new XAttribute("x1", Left - 6), new XAttribute("x2", Left), new XAttribute("y1", y), new XAttribute("y2", y), new XAttribute("stroke", "black")));
            root.Add(new XElement(Svg + "text", new XAttribute("x", Left - 10), new XAttribute("y", y + 4), new XAttribute("text-anchor", "end"), new XAttribute("font-size", 12), InvariantText.AxisNumber(yValue)));
        }

        root.Add(new XElement(Svg + "text", new XAttribute("x", Left + (plotWidth / 2)), new XAttribute("y", Height - 25), new XAttribute("text-anchor", "middle"), new XAttribute("font-size", 15), xLabel));
        root.Add(new XElement(Svg + "text", new XAttribute("x", 20), new XAttribute("y", Top + (plotHeight / 2)), new XAttribute("transform", $"rotate(-90 20 {InvariantText.PlotNumber(Top + (plotHeight / 2))})"), new XAttribute("text-anchor", "middle"), new XAttribute("font-size", 15), yLabel));
    }

    private static IReadOnlyList<(double X, double Y)> Downsample(IReadOnlyList<double> x, IReadOnlyList<double> y, int maximumPoints)
    {
        if (x.Count <= maximumPoints)
        {
            return x.Select((value, index) => (value, y[index])).ToArray();
        }

        var result = new List<(int Index, double X, double Y)>(maximumPoints * 2);
        var bucketSize = (double)x.Count / maximumPoints;
        for (var bucket = 0; bucket < maximumPoints; bucket++)
        {
            var start = (int)Math.Floor(bucket * bucketSize);
            var end = Math.Min(x.Count, (int)Math.Floor((bucket + 1) * bucketSize));
            var minimum = start;
            var maximum = start;
            for (var index = start + 1; index < end; index++)
            {
                if (y[index] < y[minimum]) minimum = index;
                if (y[index] > y[maximum]) maximum = index;
            }

            result.Add((minimum, x[minimum], y[minimum]));
            if (maximum != minimum) result.Add((maximum, x[maximum], y[maximum]));
        }

        return result.OrderBy(point => point.Index).Select(point => (point.X, point.Y)).ToArray();
    }

    private static (double Minimum, double Maximum) Range(IReadOnlyList<double> values)
    {
        var minimum = values.Min();
        var maximum = values.Max();
        if (minimum == maximum)
        {
            var padding = minimum == 0 ? 1 : Math.Abs(minimum) * 0.05;
            return (minimum - padding, maximum + padding);
        }

        var margin = (maximum - minimum) * 0.05;
        return (minimum - margin, maximum + margin);
    }

    private static double Map(double value, double minimum, double maximum, double outputMinimum, double outputMaximum) =>
        outputMinimum + (((value - minimum) / (maximum - minimum)) * (outputMaximum - outputMinimum));

    private static void EnsureFinite(IEnumerable<double> values)
    {
        if (values.Any(value => !double.IsFinite(value)))
        {
            throw new ArgumentException("plot data contains a non-finite value.");
        }
    }

    private static void Save(string path, XElement root)
    {
        var document = new XDocument(new XDeclaration("1.0", "utf-8", null), root);
        using var writer = new StreamWriter(path, false, new UTF8Encoding(false));
        document.Save(writer, SaveOptions.DisableFormatting);
    }
}
