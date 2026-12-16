namespace AIEngineeringPatterns.Console.Presentation;

internal static class GuideText
{
    public static string Format(PatternGuide guide, bool plain)
    {
        var titlePrefix = plain ? string.Empty : "# ";
        var sectionPrefix = plain ? string.Empty : "## ";
        var text = new StringBuilder();
        text.Append(titlePrefix).AppendLine(guide.Pattern.Name);
        text.AppendLine().Append("Status: ").AppendLine(guide.Pattern.Status.ToString());
        text.Append("Pattern ID: ").AppendLine(guide.Pattern.Id);
        text.AppendLine(guide.Pattern.Status == PatternStatus.Planned
            ? "See the catalog notes below for this planned pattern."
            : "This pattern has a runnable offline demonstration.");
        if (guide.LessonMarkdown is { } lesson)
        {
            text.AppendLine();
            text.AppendLine(plain ? RemoveHeadingMarkers(lesson) : lesson);
        }

        foreach (var section in guide.Sections)
        {
            text.AppendLine().Append(sectionPrefix).AppendLine(section.Category.Name);
            text.AppendLine().AppendLine(section.Markdown);
        }

        return text.ToString().TrimEnd();
    }

    private static string RemoveHeadingMarkers(string lesson)
    {
        var lines = lesson.Split('\n');
        var inFence = false;
        for (var index = 0; index < lines.Length; index++)
        {
            var line = lines[index];
            if (line.StartsWith("```", StringComparison.Ordinal))
            {
                inFence = !inFence;
            }
            else if (!inFence && line.StartsWith("## ", StringComparison.Ordinal))
            {
                lines[index] = line[3..];
            }
        }

        return string.Join('\n', lines);
    }
}
