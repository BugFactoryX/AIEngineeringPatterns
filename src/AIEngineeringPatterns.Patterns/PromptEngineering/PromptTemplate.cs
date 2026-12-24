namespace AIEngineeringPatterns.Patterns.PromptEngineering;

public sealed class PromptTemplate(string source)
{
    private static readonly Regex Placeholder = new(@"\{\{([a-z][a-z0-9_]*)\}\}|\{\{|\}\}",
        RegexOptions.CultureInvariant | RegexOptions.NonBacktracking);

    public string Render(IReadOnlyDictionary<string, string> variables)
    {
        ArgumentNullException.ThrowIfNull(variables);
        var used = new HashSet<string>(StringComparer.Ordinal);
        var text = Placeholder.Replace(source, slot =>
        {
            var name = slot.Groups[1].Value;
            if (name.Length == 0)
            {
                throw new FormatException("Use double braces around a lowercase prompt variable name.");
            }

            if (!variables.TryGetValue(name, out var value) || value is null)
            {
                throw new ArgumentException($"Missing or null prompt variable '{name}'.", nameof(variables));
            }

            used.Add(name);
            return value;
        });

        if (variables.Keys.Any(name => !used.Contains(name)))
        {
            throw new ArgumentException("Remove variables the prompt template does not use.", nameof(variables));
        }

        return text;
    }
}
