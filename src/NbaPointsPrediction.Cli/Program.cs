using NbaPointsPrediction.Cli;

try
{
    var options = CommandLineOptions.Parse(args);
    return await new PipelineCommands(options, Console.Out).RunAsync();
}
catch (NotSupportedException exception) when (exception.Message.Contains("MKL", StringComparison.OrdinalIgnoreCase))
{
    Console.Error.WriteLine($"Error: {exception.Message}");
    Console.Error.WriteLine("The OLS trainer needs the Intel OpenMP runtime (libiomp5) on Linux. Install it and add its folder to LD_LIBRARY_PATH.");
    return 1;
}
catch (Exception exception) when (exception is ArgumentException or FileNotFoundException or DirectoryNotFoundException or InvalidDataException or HttpRequestException or TaskCanceledException)
{
    Console.Error.WriteLine($"Error: {exception.Message}");
    return 1;
}
