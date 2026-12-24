using var cancellation = new CancellationTokenSource();
SystemConsole.CancelKeyPress += OnCancel;
var startupComplete = false;
try
{
    var catalog = PlannedCatalog.Load();
    var documentation = new PatternDocumentation(catalog, AppContext.BaseDirectory);
    var registry = new PatternRegistry(catalog, ApplicationScenarios.All);
    using var liveProviders = new LiveProviderFactory(Environment.GetEnvironmentVariable);
    var execution = new PatternExecutionEngine(registry, profile => profile.Provider == ProviderKind.Mock
        ? ApplicationScenarios.Mock(profile) : liveProviders.Create(profile), TimeProvider.System);
    var interactive = args.Length == 0 && !SystemConsole.IsInputRedirected && !SystemConsole.IsOutputRedirected
        ? AnsiConsole.Console
        : null;
    var application = new ConsoleApplication(catalog, documentation, execution, SystemConsole.Out, SystemConsole.Error, interactive);

    startupComplete = true;
    return await application.RunAsync(args, cancellation.Token);
}
catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
{
    SystemConsole.Error.WriteLine("Cancelled.");
    return (int)ExitCode.Cancelled;
}
catch (Exception error) when (error is JsonException or InvalidDataException or IOException or UnauthorizedAccessException or ArgumentException)
{
    SystemConsole.Error.WriteLine(startupComplete
        ? "error: The requested application command could not complete."
        : "error: The packaged catalog or pattern registration could not be initialized.");
    return (int)ExitCode.Failed;
}
finally
{
    SystemConsole.CancelKeyPress -= OnCancel;
}

void OnCancel(object? sender, ConsoleCancelEventArgs eventArgs)
{
    eventArgs.Cancel = true;
    cancellation.Cancel();
}
