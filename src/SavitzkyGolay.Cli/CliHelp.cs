namespace SavitzkyGolay.Cli;

public static class CliHelp
{
    public static string Text(string? command) => command switch
    {
        "run" => "Usage: sglab run --signal <name> [--window 11] [--degree 3] [--derivative] [shared options]",
        "suite" => "Usage: sglab suite [--samples N] [--dt D] [--noise S] [shared options]",
        "sweep" => "Usage: sglab sweep --signal <name> [--windows 5,9,15,21] [--degrees 2,3,4] [shared options]",
        "coefficients" => "Usage: sglab coefficients --window W --degree P [--derivative-order 0|1] [--format text|json]",
        _ => "Usage: sglab <run|suite|sweep|coefficients> [options]\nRun 'sglab <command> --help' for command help.",
    };
}
