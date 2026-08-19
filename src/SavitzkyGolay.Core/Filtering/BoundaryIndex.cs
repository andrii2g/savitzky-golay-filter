using SavitzkyGolay.Core.Configuration;

namespace SavitzkyGolay.Core.Filtering;

public static class BoundaryIndex
{
    public static int Map(int index, int length, BoundaryMode mode)
    {
        if (length <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(length));
        }

        return mode switch
        {
            BoundaryMode.Nearest => Math.Clamp(index, 0, length - 1),
            BoundaryMode.Mirror => Mirror(index, length),
            _ when index >= 0 && index < length => index,
            _ => throw new ArgumentOutOfRangeException(nameof(index), "index is outside the signal for this boundary mode."),
        };
    }

    private static int Mirror(int index, int length)
    {
        if (length < 2)
        {
            throw new ArgumentException("mirror boundary mode requires at least two samples.", nameof(length));
        }

        var period = 2 * (length - 1);
        var wrapped = index % period;
        if (wrapped < 0)
        {
            wrapped += period;
        }

        return wrapped < length ? wrapped : period - wrapped;
    }
}
