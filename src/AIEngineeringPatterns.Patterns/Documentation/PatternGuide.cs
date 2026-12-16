namespace AIEngineeringPatterns.Patterns.Documentation;

public sealed record PatternGuide(PatternDescriptor Pattern, IReadOnlyList<PatternGuideSection> Sections, string? LessonMarkdown = null);
