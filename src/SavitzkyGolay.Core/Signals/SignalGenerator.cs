using SavitzkyGolay.Core.Configuration;

namespace SavitzkyGolay.Core.Signals;

public sealed class SignalGenerator
{
    public SignalTrace Generate(SignalOptions options)
    {
        OptionValidator.Validate(options);
        var time = new double[options.SampleCount];
        var clean = new double[options.SampleCount];
        var derivative = new double[options.SampleCount];
        var noisy = new double[options.SampleCount];
        var duration = (options.SampleCount - 1) * options.SampleInterval;
        var random = new DeterministicGaussianRandom(options.Seed);

        for (var index = 0; index < options.SampleCount; index++)
        {
            var currentTime = index * options.SampleInterval;
            time[index] = currentTime;
            (clean[index], derivative[index]) = Evaluate(options.Kind, currentTime, duration);
            noisy[index] = clean[index] + (options.NoiseStandardDeviation * random.NextGaussian());
        }

        var metadata = Metadata(options.Kind, duration, time, clean);
        return new SignalTrace(
            Name(options.Kind),
            Unit(options.Kind),
            options.SampleInterval,
            time,
            clean,
            noisy,
            derivative,
            metadata);
    }

    private static (double Value, double Derivative) Evaluate(SignalKind kind, double time, double duration) => kind switch
    {
        SignalKind.Sine => EvaluateSine(time),
        SignalKind.Ramp => (0.25 + (0.4 * time), 0.4),
        SignalKind.NarrowPeak => EvaluateNarrowPeak(time, duration),
        SignalKind.Temperature => EvaluateTemperature(time, duration),
        _ => throw new ArgumentOutOfRangeException(nameof(kind)),
    };

    private static (double, double) EvaluateSine(double time)
    {
        const double amplitude = 1;
        const double frequency = 0.7;
        const double phase = 0.2;
        var angle = (2 * Math.PI * frequency * time) + phase;
        return (amplitude * Math.Sin(angle), 2 * Math.PI * frequency * amplitude * Math.Cos(angle));
    }

    private static (double, double) EvaluateNarrowPeak(double time, double duration)
    {
        const double baseline = 0.1;
        const double amplitude = 1;
        var center = 0.5 * duration;
        var width = 0.025 * duration;
        var difference = time - center;
        var exponential = Math.Exp(-(difference * difference) / (2 * width * width));
        return (baseline + (amplitude * exponential), -(difference / (width * width)) * amplitude * exponential);
    }

    private static (double, double) EvaluateTemperature(double time, double duration)
    {
        const double ambient = 22;
        const double target = 82;
        var heatingStart = 0.10 * duration;
        var heatingEnd = 0.48 * duration;
        var coolingStart = 0.68 * duration;
        var heatingTimeConstant = 0.09 * duration;
        var coolingTimeConstant = 0.12 * duration;
        var plateau = ambient + ((target - ambient) * (1 - Math.Exp(-(heatingEnd - heatingStart) / heatingTimeConstant)));

        double thermal;
        double thermalDerivative;
        if (time < heatingStart)
        {
            thermal = ambient;
            thermalDerivative = 0;
        }
        else if (time < heatingEnd)
        {
            var exponential = Math.Exp(-(time - heatingStart) / heatingTimeConstant);
            thermal = ambient + ((target - ambient) * (1 - exponential));
            thermalDerivative = ((target - ambient) / heatingTimeConstant) * exponential;
        }
        else if (time < coolingStart)
        {
            thermal = plateau;
            thermalDerivative = 0;
        }
        else
        {
            var exponential = Math.Exp(-(time - coolingStart) / coolingTimeConstant);
            thermal = ambient + ((plateau - ambient) * exponential);
            thermalDerivative = -((plateau - ambient) / coolingTimeConstant) * exponential;
        }

        var angle = 2 * Math.PI * time / duration;
        return (
            thermal + (0.6 * Math.Sin(angle)),
            thermalDerivative + (0.6 * (2 * Math.PI / duration) * Math.Cos(angle)));
    }

    private static SignalMetadata Metadata(
        SignalKind kind,
        double duration,
        IReadOnlyList<double> time,
        IReadOnlyList<double> clean)
    {
        var parameters = new Dictionary<string, double>(StringComparer.Ordinal);
        string formula;
        double? peakTime = null;
        double? peakValue = null;
        switch (kind)
        {
            case SignalKind.Sine:
                formula = "sin(2*pi*0.7*t+0.2)";
                parameters["amplitude"] = 1;
                parameters["frequencyHz"] = 0.7;
                (peakTime, peakValue) = SampledPeak(time, clean);
                break;
            case SignalKind.Ramp:
                formula = "0.25+0.4*t";
                parameters["intercept"] = 0.25;
                parameters["slope"] = 0.4;
                break;
            case SignalKind.NarrowPeak:
                formula = "0.1+exp(-(t-mu)^2/(2*sigma^2))";
                parameters["baseline"] = 0.1;
                parameters["amplitude"] = 1;
                parameters["center"] = 0.5 * duration;
                parameters["width"] = 0.025 * duration;
                peakTime = 0.5 * duration;
                peakValue = 1.1;
                break;
            case SignalKind.Temperature:
                formula = "piecewise thermal response + 0.6*sin(2*pi*t/T)";
                parameters["ambient"] = 22;
                parameters["target"] = 82;
                (peakTime, peakValue) = SampledPeak(time, clean);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(kind));
        }

        return new SignalMetadata(formula, peakTime, peakValue, parameters);
    }

    private static (double Time, double Value) SampledPeak(IReadOnlyList<double> time, IReadOnlyList<double> values)
    {
        var maximumIndex = 0;
        for (var index = 1; index < values.Count; index++)
        {
            if (values[index] > values[maximumIndex])
            {
                maximumIndex = index;
            }
        }

        return (time[maximumIndex], values[maximumIndex]);
    }

    private static string Name(SignalKind kind) => kind switch
    {
        SignalKind.Sine => "Sine",
        SignalKind.Ramp => "Ramp",
        SignalKind.NarrowPeak => "Narrow peak",
        SignalKind.Temperature => "Temperature",
        _ => throw new ArgumentOutOfRangeException(nameof(kind)),
    };

    private static string Unit(SignalKind kind) => kind == SignalKind.Temperature ? "degC" : "units";
}
