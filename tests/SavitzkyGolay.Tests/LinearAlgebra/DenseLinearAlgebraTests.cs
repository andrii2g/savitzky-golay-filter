using SavitzkyGolay.Core.LinearAlgebra;

namespace SavitzkyGolay.Tests.LinearAlgebra;

public sealed class DenseLinearAlgebraTests
{
    [Fact]
    public void MatrixConstructionRejectsMismatchedDataLength()
    {
        Assert.Throws<ArgumentException>(() => new DenseMatrix(2, 2, [1, 2, 3]));
    }

    [Fact]
    public void TransposeAndMultiplyMatchHandCalculatedExample()
    {
        var matrix = new DenseMatrix(2, 3, [1, 2, 3, 4, 5, 6]);
        var product = matrix.Multiply(matrix.Transpose());

        Assert.Equal([14, 32, 32, 77], product.ToArray());
    }

    [Fact]
    public void SolverReturnsKnownSolutionWithoutMutatingInputs()
    {
        var matrix = new DenseMatrix(2, 2, [3, 2, 1, 2]);
        var rhs = new DenseMatrix(2, 1, [5, 5]);
        var original = matrix.ToArray();

        var solution = DenseLinearSolver.Solve(matrix, rhs);

        Assert.Equal([0, 2.5], solution.ToArray());
        Assert.Equal(original, matrix.ToArray());
        Assert.Equal([5, 5], rhs.ToArray());
    }

    [Fact]
    public void SolverPerformsRequiredPivotSwap()
    {
        var matrix = new DenseMatrix(2, 2, [0, 2, 1, 1]);
        var rhs = new DenseMatrix(2, 1, [4, 3]);

        var solution = DenseLinearSolver.Solve(matrix, rhs);

        Assert.Equal([1, 2], solution.ToArray());
    }

    [Fact]
    public void SolverSupportsMultipleRightHandSides()
    {
        var identity = new DenseMatrix(2, 2, [1, 0, 0, 1]);
        var rhs = new DenseMatrix(2, 2, [1, 2, 3, 4]);

        Assert.Equal(rhs.ToArray(), DenseLinearSolver.Solve(identity, rhs).ToArray());
    }

    [Fact]
    public void SolverRejectsSingularSystem()
    {
        var matrix = new DenseMatrix(2, 2, [1, 2, 2, 4]);
        var rhs = new DenseMatrix(2, 1, [1, 2]);

        Assert.Throws<InvalidOperationException>(() => DenseLinearSolver.Solve(matrix, rhs));
    }

    [Fact]
    public void SolverRejectsNonFiniteInput()
    {
        var matrix = new DenseMatrix(2, 2, [1, double.NaN, 0, 1]);
        var rhs = new DenseMatrix(2, 1, [1, 2]);

        Assert.Throws<ArgumentException>(() => DenseLinearSolver.Solve(matrix, rhs));
    }
}
