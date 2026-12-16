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
            foreach (var line in lesson.ReplaceLineEndings("\n").Split('\n'))
            {
                text.AppendLine(plain ? line.TrimStart('#').TrimStart(' ') : line);
            }
        }

        foreach (var section in guide.Sections)
        {
            text.AppendLine().Append(sectionPrefix).AppendLine(section.Category.Name);
            text.AppendLine().AppendLine(section.Markdown);
        }

        return text.ToString().TrimEnd();
    }
}
