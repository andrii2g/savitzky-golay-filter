using SavitzkyGolay.Cli.Parsing;

namespace SavitzkyGolay.Cli;

public static class CliProgram
{
    public static int Main(string[] args)
    {
        try
        {
            var command = CliParser.Parse(args);
            if (command is HelpCommand help)
            {
                Console.Out.WriteLine(CliHelp.Text(help.Command));
                return 0;
            }

            return CommandExecution.Execute(command);
        }
        catch (CliParseException error)
        {
            Console.Error.WriteLine($"error: {error.Message}");
            Console.Error.WriteLine("hint: run 'sglab --help' for usage.");
            return 2;
        }
        catch (ArgumentException error)
        {
            Console.Error.WriteLine($"error: {error.Message}");
            return 2;
        }
        catch (InvalidOperationException error)
        {
            Console.Error.WriteLine($"error: {error.Message}");
            return 3;
        }
        catch (IOException error)
        {
            Console.Error.WriteLine($"error: {error.Message}");
            return 4;
        }
        catch (Exception error)
        {
            Console.Error.WriteLine($"error: unexpected failure: {error.Message}");
            if (args.Contains("--verbose", StringComparer.Ordinal))
            {
                Console.Error.WriteLine(error);
            }

            return 1;
        }
    }
}
