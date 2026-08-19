using System.Globalization;
using SavitzkyGolay.Core.Configuration;

namespace SavitzkyGolay.Cli.Parsing;

public sealed class CliParseException(string message) : Exception(message);

public static class CliParser
{
    private static readonly HashSet<string> Flags = new(StringComparer.Ordinal)
    {
        "help", "overwrite", "verbose", "derivative",
    };

    public static CliCommand Parse(IReadOnlyList<string> arguments)
    {
        ArgumentNullException.ThrowIfNull(arguments);
        if (arguments.Count == 0 || (arguments.Count == 1 && arguments[0] is "--help" or "-h"))
        {
            return new HelpCommand(null);
        }

        var command = arguments[0].ToLowerInvariant();
        if (command == "help")
        {
            if (arguments.Count > 2)
            {
                throw new CliParseException("help accepts at most one command name.");
            }

            return new HelpCommand(arguments.Count == 2 ? arguments[1].ToLowerInvariant() : null);
        }

        if (command is not ("run" or "suite" or "sweep" or "coefficients"))
        {
            throw new CliParseException($"unknown command '{arguments[0]}'.");
        }

        var options = ParseOptions(arguments.Skip(1).ToArray());
        if (options.ContainsKey("help"))
        {
            return new HelpCommand(command);
        }

        ValidateAllowed(command, options.Keys);
        return command switch
        {
            "run" => ParseRun(options),
            "suite" => ParseSuite(options),
            "sweep" => ParseSweep(options),
            "coefficients" => ParseCoefficients(options),
            _ => throw new InvalidOperationException(),
        };
    }

    private static RunCommand ParseRun(IReadOnlyDictionary<string, string?> options)
    {
        var signal = ParseSignal(Required(options, "signal"));
        var samples = Integer(options, "samples", 1001, 3, 1_000_000);
        var dt = FiniteDouble(options, "dt", 0.01, positive: true);
        var noise = FiniteDouble(options, "noise", 0.12, nonnegative: true);
        var window = Integer(options, "window", 11, 3, 101);
        var degree = Integer(options, "degree", 3, 0, 8);
        ValidateWindowDegree(window, degree);
        if (samples < window)
        {
            throw new CliParseException($"--samples must be at least --window; received samples={samples}, window={window}.");
        }

        var derivative = options.ContainsKey("derivative");
        if (derivative && degree == 0)
        {
            throw new CliParseException("--derivative requires --degree of at least 1.");
        }

        return new RunCommand(
            signal,
            samples,
            dt,
            noise,
            Unsigned(options, "seed", 42),
            ParseBoundary(Value(options, "boundary", "shrink")),
            Nonblank(Value(options, "output", "artifacts/run"), "output"),
            options.ContainsKey("overwrite"),
            options.ContainsKey("verbose"),
            window,
            degree,
            derivative,
            Integer(options, "warmups", 1, 0, int.MaxValue),
            Integer(options, "iterations", 15, 1, int.MaxValue));
    }

    private static SuiteCommand ParseSuite(IReadOnlyDictionary<string, string?> options) => new(
        NullableInteger(options, "samples", 3, 1_000_000),
        NullableFiniteDouble(options, "dt", positive: true),
        NullableFiniteDouble(options, "noise", nonnegative: true),
        Unsigned(options, "seed", 42),
        ParseBoundary(Value(options, "boundary", "shrink")),
        Nonblank(Value(options, "output", "artifacts/suite"), "output"),
        options.ContainsKey("overwrite"),
        options.ContainsKey("verbose"));

    private static SweepCommand ParseSweep(IReadOnlyDictionary<string, string?> options)
    {
        var windows = IntegerList(Value(options, "windows", "5,9,15,21"), "windows");
        var degrees = IntegerList(Value(options, "degrees", "2,3,4"), "degrees");
        if (!windows.Any(window => window >= 3 && window <= 101 && window % 2 == 1)
            || !degrees.Any(degree => degree is >= 0 and <= 8))
        {
            throw new CliParseException("sweep contains no potentially valid window/degree combinations.");
        }

        return new SweepCommand(
            ParseSignal(Required(options, "signal")),
            Integer(options, "samples", 1001, 3, 1_000_000),
            FiniteDouble(options, "dt", 0.01, positive: true),
            FiniteDouble(options, "noise", 0.12, nonnegative: true),
            Unsigned(options, "seed", 42),
            ParseBoundary(Value(options, "boundary", "shrink")),
            Nonblank(Value(options, "output", "artifacts/sweep"), "output"),
            options.ContainsKey("overwrite"),
            options.ContainsKey("verbose"),
            windows,
            degrees,
            options.ContainsKey("derivative"));
    }

    private static CoefficientsCommand ParseCoefficients(IReadOnlyDictionary<string, string?> options)
    {
        var window = ParseInteger(Required(options, "window"), "window", 3, 101);
        var degree = ParseInteger(Required(options, "degree"), "degree", 0, 8);
        ValidateWindowDegree(window, degree);
        var derivativeOrder = Integer(options, "derivative-order", 0, 0, 1);
        if (derivativeOrder > degree)
        {
            throw new CliParseException("--derivative-order cannot exceed --degree.");
        }

        var format = Value(options, "format", "text").ToLowerInvariant();
        if (format is not ("text" or "json"))
        {
            throw new CliParseException("--format must be 'text' or 'json'.");
        }

        return new CoefficientsCommand(
            window,
            degree,
            derivativeOrder,
            FiniteDouble(options, "dt", 1, positive: true),
            FiniteDouble(options, "evaluation-offset", 0),
            format,
            options.TryGetValue("output", out var output) ? Nonblank(output!, "output") : null,
            options.ContainsKey("verbose"));
    }

    private static Dictionary<string, string?> ParseOptions(IReadOnlyList<string> arguments)
    {
        var result = new Dictionary<string, string?>(StringComparer.Ordinal);
        for (var index = 0; index < arguments.Count; index++)
        {
            var token = arguments[index];
            if (token == "-h")
            {
                Add(result, "help", null);
                continue;
            }

            if (!token.StartsWith("--", StringComparison.Ordinal) || token.Length == 2)
            {
                throw new CliParseException($"unexpected positional value '{token}'.");
            }

            var option = token[2..];
            string name;
            string? value;
            var equals = option.IndexOf('=');
            if (equals >= 0)
            {
                name = option[..equals];
                value = option[(equals + 1)..];
                if (Flags.Contains(name))
                {
                    throw new CliParseException($"--{name} is a flag and takes no value.");
                }
            }
            else
            {
                name = option;
                if (Flags.Contains(name))
                {
                    value = null;
                }
                else
                {
                    if (++index >= arguments.Count || arguments[index].StartsWith("--", StringComparison.Ordinal))
                    {
                        throw new CliParseException($"missing value for --{name}.");
                    }

                    value = arguments[index];
                }
            }

            Add(result, name, value);
        }

        return result;
    }

    private static void Add(IDictionary<string, string?> options, string name, string? value)
    {
        if (!options.TryAdd(name, value))
        {
            throw new CliParseException($"duplicate option --{name}.");
        }
    }

    private static void ValidateAllowed(string command, IEnumerable<string> names)
    {
        var shared = new HashSet<string>(["samples", "dt", "noise", "seed", "boundary", "output", "overwrite", "verbose", "help"], StringComparer.Ordinal);
        var commandOptions = command switch
        {
            "run" => new[] { "signal", "window", "degree", "derivative", "warmups", "iterations" },
            "suite" => Array.Empty<string>(),
            "sweep" => new[] { "signal", "windows", "degrees", "derivative" },
            "coefficients" => new[] { "window", "degree", "derivative-order", "evaluation-offset", "format" },
            _ => Array.Empty<string>(),
        };
        shared.UnionWith(commandOptions);
        foreach (var name in names)
        {
            if (!shared.Contains(name))
            {
                throw new CliParseException($"unknown option --{name} for command '{command}'.");
            }
        }
    }

    private static string Required(IReadOnlyDictionary<string, string?> options, string name) =>
        options.TryGetValue(name, out var value) && value is not null
            ? value
            : throw new CliParseException($"missing required option --{name}.");

    private static string Value(IReadOnlyDictionary<string, string?> options, string name, string defaultValue) =>
        options.TryGetValue(name, out var value) ? value! : defaultValue;

    private static int Integer(IReadOnlyDictionary<string, string?> options, string name, int defaultValue, int minimum, int maximum) =>
        options.TryGetValue(name, out var value) ? ParseInteger(value!, name, minimum, maximum) : defaultValue;

    private static int? NullableInteger(IReadOnlyDictionary<string, string?> options, string name, int minimum, int maximum) =>
        options.TryGetValue(name, out var value) ? ParseInteger(value!, name, minimum, maximum) : null;

    private static int ParseInteger(string text, string name, int minimum, int maximum)
    {
        if (!int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value) || value < minimum || value > maximum)
        {
            throw new CliParseException($"--{name} must be an integer from {minimum} through {maximum}; received '{text}'.");
        }

        return value;
    }

    private static ulong Unsigned(IReadOnlyDictionary<string, string?> options, string name, ulong defaultValue)
    {
        if (!options.TryGetValue(name, out var text))
        {
            return defaultValue;
        }

        if (!ulong.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value))
        {
            throw new CliParseException($"--{name} must be an unsigned 64-bit integer; received '{text}'.");
        }

        return value;
    }

    private static double FiniteDouble(
        IReadOnlyDictionary<string, string?> options,
        string name,
        double defaultValue,
        bool positive = false,
        bool nonnegative = false) => options.TryGetValue(name, out var text)
            ? ParseFiniteDouble(text!, name, positive, nonnegative)
            : defaultValue;

    private static double? NullableFiniteDouble(
        IReadOnlyDictionary<string, string?> options,
        string name,
        bool positive = false,
        bool nonnegative = false) => options.TryGetValue(name, out var text)
            ? ParseFiniteDouble(text!, name, positive, nonnegative)
            : null;

    private static double ParseFiniteDouble(string text, string name, bool positive, bool nonnegative)
    {
        if (!double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var value)
            || !double.IsFinite(value)
            || (positive && value <= 0)
            || (nonnegative && value < 0))
        {
            throw new CliParseException($"--{name} must be a finite {(positive ? "positive " : nonnegative ? "nonnegative " : string.Empty)}number; received '{text}'.");
        }

        return value;
    }

    private static IReadOnlyList<int> IntegerList(string text, string name)
    {
        var elements = text.Split(',');
        if (elements.Any(element => string.IsNullOrWhiteSpace(element)))
        {
            throw new CliParseException($"--{name} contains an empty list element.");
        }

        var values = elements.Select(element => ParseInteger(element.Trim(), name, 0, 1_000_000)).ToArray();
        if (values.Distinct().Count() != values.Length)
        {
            throw new CliParseException($"--{name} contains duplicate values.");
        }

        Array.Sort(values);
        return values;
    }

    private static SignalKind ParseSignal(string text) => text.ToLowerInvariant() switch
    {
        "sine" => SignalKind.Sine,
        "ramp" => SignalKind.Ramp,
        "narrow-peak" => SignalKind.NarrowPeak,
        "temperature" => SignalKind.Temperature,
        _ => throw new CliParseException($"unknown signal '{text}'."),
    };

    private static BoundaryMode ParseBoundary(string text) => text.ToLowerInvariant() switch
    {
        "shrink" => BoundaryMode.Shrink,
        "mirror" => BoundaryMode.Mirror,
        "nearest" => BoundaryMode.Nearest,
        "valid" => BoundaryMode.Valid,
        _ => throw new CliParseException($"unknown boundary mode '{text}'."),
    };

    private static void ValidateWindowDegree(int window, int degree)
    {
        if (window % 2 == 0)
        {
            throw new CliParseException($"--window must be odd; received {window}.");
        }

        if (degree >= window)
        {
            throw new CliParseException($"--degree must be less than --window; received degree={degree}, window={window}.");
        }
    }

    private static string Nonblank(string value, string name) =>
        string.IsNullOrWhiteSpace(value) ? throw new CliParseException($"--{name} must not be blank.") : value;
}
