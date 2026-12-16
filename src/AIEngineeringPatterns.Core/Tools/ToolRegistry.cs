namespace AIEngineeringPatterns.Core.Tools;

public sealed class ToolRegistry
{
    private readonly Dictionary<string, ITool> _tools;

    public ToolRegistry(IEnumerable<ITool> tools)
    {
        _tools = tools.ToDictionary(tool => tool.Definition.Signature.Name, StringComparer.Ordinal);
    }

    public ITool? Find(string name) => _tools.GetValueOrDefault(name);

    public ToolOffer Discover(ToolPermission scope, bool parallel = false)
    {
        return new ToolOffer(_tools.Values
            .Where(tool => (scope & tool.Definition.Permission) == tool.Definition.Permission)
            .Select(tool => tool.Definition.Signature), parallel);
    }
}
