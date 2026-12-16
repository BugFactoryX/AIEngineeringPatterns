namespace AIEngineeringPatterns.Console.Presentation;

internal sealed class CatalogMenu(PatternCatalog catalog, PatternDocumentation documentation, PatternExecutionEngine execution, IAnsiConsole console)
{
    private const string BackOption = "..";

    public async Task RunAsync(CancellationToken cancellationToken)
    {
        while (true)
        {
            var action = await console.PromptAsync(new SelectionPrompt<MenuAction>()
                .Title("[bold cyan]AIEngineeringPatterns[/]")
                .UseConverter(GetMenuLabel)
                .AddChoices(MenuAction.BrowseCategories, MenuAction.ViewCatalog, MenuAction.ViewStatus, MenuAction.Exit),
                cancellationToken);

            switch (action)
            {
                case MenuAction.BrowseCategories:
                    await BrowseCategoriesAsync(cancellationToken);
                    break;
                case MenuAction.ViewCatalog:
                    await BrowsePatternsAsync(catalog.Patterns, "Pattern catalog", cancellationToken);
                    break;
                case MenuAction.ViewStatus:
                    ShowStatus();
                    break;
                case MenuAction.Exit:
                    return;
            }
        }
    }

    private async Task BrowseCategoriesAsync(CancellationToken cancellationToken)
    {
        while (true)
        {
            var categories = catalog.Categories;
            var id = await console.PromptAsync(new SelectionPrompt<string>()
                .Title("[bold]AI Engineering categories[/]")
                .PageSize(15)
                .UseConverter(choice => choice == BackOption ? "Back" : Markup.Escape(categories.First(category => category.Id == choice).Name))
                .AddChoices(categories.Select(category => category.Id).Append(BackOption)), cancellationToken);
            if (id == BackOption)
            {
                return;
            }

            var category = categories.First(item => item.Id == id);
            await BrowsePatternsAsync(catalog.GetPatterns(category), category.Name, cancellationToken);
        }
    }

    private async Task BrowsePatternsAsync(IReadOnlyList<PatternDescriptor> patterns, string title, CancellationToken cancellationToken)
    {
        while (true)
        {
            var id = await console.PromptAsync(new SelectionPrompt<string>()
                .Title($"[bold]{Markup.Escape(title)}[/] [grey]· select a pattern to read its guide[/]")
                .PageSize(15)
                .UseConverter(choice => choice == BackOption ? "Back" : FormatPattern(patterns.First(pattern => pattern.Id == choice)))
                .AddChoices(patterns.Select(pattern => pattern.Id).Prepend(BackOption)), cancellationToken);
            if (id == BackOption)
            {
                return;
            }

            var pattern = patterns.First(item => item.Id == id);
            try
            {
                var guide = await documentation.ReadAsync(pattern, cancellationToken);
                console.Write(new Text(GuideText.Format(guide, plain: true)));
                console.WriteLine();
            }
            catch (Exception error) when (error is InvalidDataException or IOException or UnauthorizedAccessException)
            {
                console.MarkupLine("[red]The packaged pattern guide could not be read.[/]");
            }

            if (pattern.Status == PatternStatus.Available)
            {
                await new DemoMenu(execution, console).OpenAsync(pattern, cancellationToken);
            }
        }
    }

    private void ShowStatus()
    {
        var table = new Table().AddColumns("Development status", "Patterns");
        foreach (var group in catalog.Patterns.GroupBy(pattern => pattern.Status))
        {
            table.AddRow(group.Key.ToString(), group.Count().ToString(CultureInfo.InvariantCulture));
        }

        console.Write(table);
    }

    private static string FormatPattern(PatternDescriptor pattern)
    {
        return $"{Markup.Escape(pattern.Name)} [grey]· {pattern.Status}[/]";
    }

    private static string GetMenuLabel(MenuAction action) => action switch
    {
        MenuAction.BrowseCategories => "Browse categories",
        MenuAction.ViewCatalog => "View pattern catalog",
        MenuAction.ViewStatus => "Development status",
        MenuAction.Exit => "Exit",
        _ => throw new ArgumentOutOfRangeException(nameof(action))
    };

    private enum MenuAction
    {
        BrowseCategories,
        ViewCatalog,
        ViewStatus,
        Exit
    }
}
