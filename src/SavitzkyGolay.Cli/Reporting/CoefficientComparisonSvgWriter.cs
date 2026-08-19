using System.Xml.Linq;

namespace SavitzkyGolay.Cli.Reporting;

public static class CoefficientComparisonSvgWriter
{
    private static readonly XNamespace Svg = "http://www.w3.org/2000/svg";

    public static void Write(string path, IReadOnlyList<double> movingAverage, IReadOnlyList<double> savitzkyGolay)
    {
        const double width = 1200;
        const double height = 700;
        const double left = 135;
        const double top = 70;
        const double plotWidth = 1025;
        const double plotHeight = 540;
        var all = movingAverage.Concat(savitzkyGolay).Append(0).ToArray();
        if (all.Any(value => !double.IsFinite(value))) throw new ArgumentException("coefficients must be finite.");
        var minimum = all.Min();
        var maximum = all.Max();
        if (minimum == maximum) { minimum -= 1; maximum += 1; }
        var margin = (maximum - minimum) * 0.08;
        minimum -= margin;
        maximum += margin;
        var zeroY = Map(0, minimum, maximum, top + plotHeight, top);
        var root = new XElement(Svg + "svg",
            new XAttribute("version", "1.1"), new XAttribute("width", width), new XAttribute("height", height), new XAttribute("viewBox", $"0 0 {width} {height}"),
            new XElement(Svg + "title", "Moving-average and Savitzky-Golay coefficients"),
            new XElement(Svg + "desc", "Stem comparison of centered convolution kernels. Negative Savitzky-Golay weights extend below zero."),
            new XElement(Svg + "rect", new XAttribute("width", width), new XAttribute("height", height), new XAttribute("fill", "white")),
            new XElement(Svg + "text", new XAttribute("x", width / 2), new XAttribute("y", 35), new XAttribute("text-anchor", "middle"), new XAttribute("font-size", 24), "Centered coefficients"),
            new XElement(Svg + "line", new XAttribute("x1", left), new XAttribute("x2", left + plotWidth), new XAttribute("y1", zeroY), new XAttribute("y2", zeroY), new XAttribute("stroke", "black")));
        for (var tick = 0; tick <= 5; tick++)
        {
            var value = minimum + ((maximum - minimum) * tick / 5.0);
            var y = Map(value, minimum, maximum, top + plotHeight, top);
            root.Add(new XElement(Svg + "text", new XAttribute("x", left - 10), new XAttribute("y", y + 4), new XAttribute("text-anchor", "end"), InvariantText.AxisNumber(value)));
            root.Add(new XElement(Svg + "line", new XAttribute("x1", left - 5), new XAttribute("x2", left + plotWidth), new XAttribute("y1", y), new XAttribute("y2", y), new XAttribute("stroke", "#dddddd")));
        }

        AddStems(root, movingAverage, "#d55e00", -4, left, top, plotWidth, plotHeight, minimum, maximum);
        AddStems(root, savitzkyGolay, "#0072b2", 4, left, top, plotWidth, plotHeight, minimum, maximum);
        root.Add(new XElement(Svg + "text", new XAttribute("x", 970), new XAttribute("y", 52), new XAttribute("fill", "#d55e00"), "moving average"));
        root.Add(new XElement(Svg + "text", new XAttribute("x", 970), new XAttribute("y", 72), new XAttribute("fill", "#0072b2"), "Savitzky-Golay"));
        root.Add(new XElement(Svg + "text", new XAttribute("x", width / 2), new XAttribute("y", 670), new XAttribute("text-anchor", "middle"), "sample offset"));
        root.Add(new XElement(Svg + "text", new XAttribute("x", 25), new XAttribute("y", top + (plotHeight / 2)), new XAttribute("transform", $"rotate(-90 25 {InvariantText.PlotNumber(top + (plotHeight / 2))})"), new XAttribute("text-anchor", "middle"), "coefficient"));
        using var writer = new StreamWriter(path, false, new UTF8Encoding(false));
        new XDocument(new XDeclaration("1.0", "utf-8", null), root).Save(writer, SaveOptions.DisableFormatting);
    }

    private static void AddStems(XElement root, IReadOnlyList<double> values, string color, double shift, double left, double top, double width, double height, double minimum, double maximum)
    {
        var zeroY = Map(0, minimum, maximum, top + height, top);
        for (var index = 0; index < values.Count; index++)
        {
            var x = left + ((index + 0.5) * width / values.Count) + shift;
            var y = Map(values[index], minimum, maximum, top + height, top);
            root.Add(new XElement(Svg + "line", new XAttribute("x1", x), new XAttribute("x2", x), new XAttribute("y1", zeroY), new XAttribute("y2", y), new XAttribute("stroke", color), new XAttribute("stroke-width", 3)));
            root.Add(new XElement(Svg + "circle", new XAttribute("cx", x), new XAttribute("cy", y), new XAttribute("r", 3.5), new XAttribute("fill", color)));
        }
    }

    private static double Map(double value, double minimum, double maximum, double outputMinimum, double outputMaximum) =>
        outputMinimum + (((value - minimum) / (maximum - minimum)) * (outputMaximum - outputMinimum));
}
