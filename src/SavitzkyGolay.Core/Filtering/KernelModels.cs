using System.Collections.ObjectModel;
using SavitzkyGolay.Core.LinearAlgebra;

namespace SavitzkyGolay.Core.Filtering;

public sealed record KernelRequest(
    IReadOnlyList<double> SampleOffsets,
    int PolynomialDegree,
    int DerivativeOrder,
    double EvaluationOffset,
    double SampleInterval);

public sealed class DerivedKernel
{
    private readonly DenseMatrix designMatrix;
    private readonly DenseMatrix gramMatrix;

    internal DerivedKernel(
        double[] coefficients,
        double[] sampleOffsets,
        int polynomialDegree,
        int derivativeOrder,
        double evaluationOffset,
        double sampleInterval,
        double[] evaluationRow,
        double[] rawSolutionRow,
        DenseMatrix designMatrix,
        DenseMatrix gramMatrix)
    {
        Coefficients = Array.AsReadOnly((double[])coefficients.Clone());
        SampleOffsets = Array.AsReadOnly((double[])sampleOffsets.Clone());
        EvaluationRow = Array.AsReadOnly((double[])evaluationRow.Clone());
        RawSolutionRow = Array.AsReadOnly((double[])rawSolutionRow.Clone());
        PolynomialDegree = polynomialDegree;
        DerivativeOrder = derivativeOrder;
        EvaluationOffset = evaluationOffset;
        SampleInterval = sampleInterval;
        this.designMatrix = designMatrix.Clone();
        this.gramMatrix = gramMatrix.Clone();
    }

    public ReadOnlyCollection<double> Coefficients { get; }

    public ReadOnlyCollection<double> SampleOffsets { get; }

    public ReadOnlyCollection<double> EvaluationRow { get; }

    public ReadOnlyCollection<double> RawSolutionRow { get; }

    public int WindowLength => Coefficients.Count;

    public int PolynomialDegree { get; }

    public int DerivativeOrder { get; }

    public double EvaluationOffset { get; }

    public double SampleInterval { get; }

    public DenseMatrix GetDesignMatrix() => designMatrix.Clone();

    public DenseMatrix GetGramMatrix() => gramMatrix.Clone();
}
