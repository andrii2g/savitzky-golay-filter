using SavitzkyGolay.Cli.Parsing;
using SavitzkyGolay.Cli.Reporting;

namespace SavitzkyGolay.Cli;

public static class CommandExecution
{
    public static int Execute(CliCommand command)
    {
        var coordinator = new ReportCoordinator();
        switch (command)
        {
            case RunCommand run:
                coordinator.Run(run);
                break;
            case SuiteCommand suite:
                coordinator.Suite(suite);
                break;
            case SweepCommand sweep:
                coordinator.Sweep(sweep);
                break;
            case CoefficientsCommand coefficients:
                coordinator.Coefficients(coefficients);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(command));
        }

        return 0;
    }
}
