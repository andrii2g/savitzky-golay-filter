namespace SavitzkyGolay.Core.LinearAlgebra;

public sealed class DenseMatrix
{
    private readonly double[] data;

    public DenseMatrix(int rows, int columns)
    {
        if (rows <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(rows), "row count must be positive.");
        }

        if (columns <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(columns), "column count must be positive.");
        }

        Rows = rows;
        Columns = columns;
        data = new double[checked(rows * columns)];
    }

    public DenseMatrix(int rows, int columns, IEnumerable<double> values)
        : this(rows, columns)
    {
        ArgumentNullException.ThrowIfNull(values);
        var supplied = values.ToArray();
        if (supplied.Length != data.Length)
        {
            throw new ArgumentException(
                $"matrix data length must be {data.Length}; received {supplied.Length}.",
                nameof(values));
        }

        supplied.CopyTo(data, 0);
    }

    public int Rows { get; }

    public int Columns { get; }

    public double this[int row, int column]
    {
        get => data[GetIndex(row, column)];
        set => data[GetIndex(row, column)] = value;
    }

    public DenseMatrix Clone() => new(Rows, Columns, data);

    public DenseMatrix Transpose()
    {
        var result = new DenseMatrix(Columns, Rows);
        for (var row = 0; row < Rows; row++)
        {
            for (var column = 0; column < Columns; column++)
            {
                result[column, row] = this[row, column];
            }
        }

        return result;
    }

    public DenseMatrix Multiply(DenseMatrix other)
    {
        ArgumentNullException.ThrowIfNull(other);
        if (Columns != other.Rows)
        {
            throw new ArgumentException(
                $"matrix dimensions are incompatible: {Rows}x{Columns} and {other.Rows}x{other.Columns}.",
                nameof(other));
        }

        var result = new DenseMatrix(Rows, other.Columns);
        for (var row = 0; row < Rows; row++)
        {
            for (var inner = 0; inner < Columns; inner++)
            {
                var left = this[row, inner];
                for (var column = 0; column < other.Columns; column++)
                {
                    result[row, column] += left * other[inner, column];
                }
            }
        }

        return result;
    }

    public double[] Multiply(IReadOnlyList<double> vector)
    {
        ArgumentNullException.ThrowIfNull(vector);
        if (vector.Count != Columns)
        {
            throw new ArgumentException($"vector length must be {Columns}; received {vector.Count}.", nameof(vector));
        }

        var result = new double[Rows];
        for (var row = 0; row < Rows; row++)
        {
            var sum = 0.0;
            for (var column = 0; column < Columns; column++)
            {
                sum += this[row, column] * vector[column];
            }

            result[row] = sum;
        }

        return result;
    }

    public double[] GetColumn(int column)
    {
        if ((uint)column >= (uint)Columns)
        {
            throw new ArgumentOutOfRangeException(nameof(column));
        }

        var result = new double[Rows];
        for (var row = 0; row < Rows; row++)
        {
            result[row] = this[row, column];
        }

        return result;
    }

    public double[] ToArray() => (double[])data.Clone();

    private int GetIndex(int row, int column)
    {
        if ((uint)row >= (uint)Rows)
        {
            throw new ArgumentOutOfRangeException(nameof(row));
        }

        if ((uint)column >= (uint)Columns)
        {
            throw new ArgumentOutOfRangeException(nameof(column));
        }

        return (row * Columns) + column;
    }
}
