namespace AIEngineeringPatterns.Core.Catalog;

public sealed record PatternDescriptor(string Id, string Name, IReadOnlyList<string> CategoryIds, PatternStatus Status);
