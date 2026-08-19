namespace SavitzkyGolay.Core.LinearAlgebra;

public static class DenseLinearSolver
{
    public const double DefaultRelativeSingularityTolerance = 1e-12;

    public static DenseMatrix Solve(
        DenseMatrix matrix,
        DenseMatrix rightHandSide,
        double relativeSingularityTolerance = DefaultRelativeSingularityTolerance)
    {
        ArgumentNullException.ThrowIfNull(matrix);
        ArgumentNullException.ThrowIfNull(rightHandSide);
        if (matrix.Rows != matrix.Columns)
        {
            throw new ArgumentException("coefficient matrix must be square.", nameof(matrix));
        }

        if (rightHandSide.Rows != matrix.Rows)
        {
            throw new ArgumentException("right-hand side row count must match the coefficient matrix.", nameof(rightHandSide));
        }

        if (!double.IsFinite(relativeSingularityTolerance) || relativeSingularityTolerance <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(relativeSingularityTolerance));
        }

        var coefficients = matrix.Clone();
        var rhs = rightHandSide.Clone();
        var scale = MaximumAbsoluteValue(coefficients);
        if (!double.IsFinite(scale))
        {
            throw new ArgumentException("coefficient matrix contains a non-finite value.", nameof(matrix));
        }

        EnsureFinite(rhs, nameof(rightHandSide));
        var threshold = relativeSingularityTolerance * Math.Max(1.0, scale);
        var size = coefficients.Rows;

        for (var pivotColumn = 0; pivotColumn < size; pivotColumn++)
        {
            var pivotRow = FindPivotRow(coefficients, pivotColumn);
            var pivot = Math.Abs(coefficients[pivotRow, pivotColumn]);
            if (!double.IsFinite(pivot) || pivot <= threshold)
            {
                throw new InvalidOperationException(
                    $"linear system is singular or near-singular at column {pivotColumn}; pivot={pivot:G17}, threshold={threshold:G17}.");
            }

            if (pivotRow != pivotColumn)
            {
                SwapRows(coefficients, pivotRow, pivotColumn);
                SwapRows(rhs, pivotRow, pivotColumn);
            }

            for (var row = pivotColumn + 1; row < size; row++)
            {
                var factor = coefficients[row, pivotColumn] / coefficients[pivotColumn, pivotColumn];
                coefficients[row, pivotColumn] = 0;
                for (var column = pivotColumn + 1; column < size; column++)
                {
                    coefficients[row, column] -= factor * coefficients[pivotColumn, column];
                }

                for (var column = 0; column < rhs.Columns; column++)
                {
                    rhs[row, column] -= factor * rhs[pivotColumn, column];
                }
            }
        }

        var solution = new DenseMatrix(size, rhs.Columns);
        for (var row = size - 1; row >= 0; row--)
        {
            for (var rhsColumn = 0; rhsColumn < rhs.Columns; rhsColumn++)
            {
                var value = rhs[row, rhsColumn];
                for (var column = row + 1; column < size; column++)
                {
                    value -= coefficients[row, column] * solution[column, rhsColumn];
                }

                value /= coefficients[row, row];
                if (!double.IsFinite(value))
                {
                    throw new InvalidOperationException("linear solve produced a non-finite result.");
                }

                solution[row, rhsColumn] = value;
            }
        }

        return solution;
    }

    private static int FindPivotRow(DenseMatrix matrix, int column)
    {
        var pivotRow = column;
        var largest = Math.Abs(matrix[column, column]);
        for (var row = column + 1; row < matrix.Rows; row++)
        {
            var candidate = Math.Abs(matrix[row, column]);
            if (candidate > largest)
            {
                largest = candidate;
                pivotRow = row;
            }
        }

        return pivotRow;
    }

    private static double MaximumAbsoluteValue(DenseMatrix matrix)
    {
        var maximum = 0.0;
        for (var row = 0; row < matrix.Rows; row++)
        {
            for (var column = 0; column < matrix.Columns; column++)
            {
                maximum = Math.Max(maximum, Math.Abs(matrix[row, column]));
            }
        }

        return maximum;
    }

    private static void EnsureFinite(DenseMatrix matrix, string parameterName)
    {
        for (var row = 0; row < matrix.Rows; row++)
        {
            for (var column = 0; column < matrix.Columns; column++)
            {
                if (!double.IsFinite(matrix[row, column]))
                {
                    throw new ArgumentException("matrix contains a non-finite value.", parameterName);
                }
            }
        }
    }

    private static void SwapRows(DenseMatrix matrix, int first, int second)
    {
        for (var column = 0; column < matrix.Columns; column++)
        {
            (matrix[first, column], matrix[second, column]) = (matrix[second, column], matrix[first, column]);
        }
    }
}
