namespace AIEngineeringPatterns.Patterns.Retrieval;

internal static class DocumentIngestion
{
    internal const int DefaultChunkCharacters = 160;
    internal const int MinimumChunkCharacters = 108;
    internal const string Revision = "markdown-lines-v1";
    private const int MaxSources = 24;
    private const int MaxDocumentCharacters = 4096;
    private const int MaxLineCharacters = MinimumChunkCharacters;
    private const int MaxIdCharacters = 48;
    private static readonly Regex OrderedListMarker = new("^[0-9]{1,9}[.)]\\s", RegexOptions.CultureInvariant | RegexOptions.NonBacktracking);

    internal static RagCorpus Ingest(IReadOnlyList<RagSource> sources, RagScope scope, int chunkCharacters, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (sources.Count > MaxSources || chunkCharacters is < MinimumChunkCharacters or > MaxDocumentCharacters)
        {
            throw new ArgumentOutOfRangeException(nameof(chunkCharacters), "The synthetic corpus or chunk limit is outside the supported bounds.");
        }

        var documents = new List<RagDocument>();
        var chunks = new List<RagChunk>();
        var issues = new List<RagDocumentIssue>();
        var visible = sources.Where(scope.Allows).OrderBy(source => source.Id, StringComparer.Ordinal).ToArray();
        foreach (var group in visible.GroupBy(source => source.Id, StringComparer.Ordinal))
        {
            cancellationToken.ThrowIfCancellationRequested();
            var source = group.First();
            var issue = ValidateDescriptor(source);
            if (issue is not null || group.Skip(1).Any())
            {
                issues.Add(issue ?? new RagDocumentIssue(source.Id, RagDocumentError.DuplicateDocument));
                continue;
            }

            var parsed = Parse(source);
            if (parsed is null)
            {
                issues.Add(new RagDocumentIssue(source.Id, RagDocumentError.InvalidMarkdown));
                continue;
            }

            if (parsed.Error is { } error)
            {
                issues.Add(new RagDocumentIssue(source.Id, error));
                continue;
            }

            documents.Add(parsed.Document);
            Chunk(parsed, chunkCharacters, chunks, cancellationToken);
        }

        var fingerprintInput = JsonSerializer.SerializeToUtf8Bytes(new CorpusManifest(Revision, chunkCharacters, documents, chunks, issues));
        var fingerprint = Convert.ToHexStringLower(SHA256.HashData(fingerprintInput));
        return new RagCorpus(fingerprint, documents.AsReadOnly(), chunks.AsReadOnly(), issues.AsReadOnly(), chunkCharacters, scope);
    }

    private static RagDocumentIssue? ValidateDescriptor(RagSource source)
    {
        if (string.IsNullOrEmpty(source.Id) || source.Id.Length > MaxIdCharacters ||
            source.Id.Any(character => !char.IsAsciiLetterLower(character) && !char.IsAsciiDigit(character) && character != '-'))
        {
            return new RagDocumentIssue("(invalid ID)", RagDocumentError.InvalidDescriptor);
        }

        return !Enum.IsDefined(source.Topic) || !Enum.IsDefined(source.Subject) || !Enum.IsDefined(source.Publication)
            ? new RagDocumentIssue(source.Id, RagDocumentError.InvalidDescriptor) : null;
    }

    private static ParsedDocument? Parse(RagSource source)
    {
        if (string.IsNullOrWhiteSpace(source.Markdown) || source.Markdown.Length > MaxDocumentCharacters ||
            source.Markdown.Any(character => char.IsControl(character) && character is not ('\t' or '\n' or '\r')))
        {
            return null;
        }

        var markdown = source.Markdown.ReplaceLineEndings("\n").TrimEnd();
        var lines = markdown.Split('\n');
        if (!IsHeading(lines[0], "# ") || lines[0].Length > MaxLineCharacters)
        {
            return null;
        }

        var document = new RagDocument(source.Id, lines[0][2..].Trim(), source.Topic, source.Subject, markdown);
        var sections = new List<Section>();
        Section? section = null;
        for (var index = 1; index < lines.Length; index++)
        {
            var rawLine = lines[index];
            var line = rawLine.Trim();
            if (line.Length == 0)
            {
                continue;
            }

            // This subset permits top-level ATX headings and plain paragraphs. Unsupported
            // Markdown blocks cannot turn an example, quotation or code line into a fact.
            if (line.Length > MaxLineCharacters || char.IsWhiteSpace(rawLine[0]) ||
                line[0] is '>' or '<' or '`' or '~' or '-' or '*' or '+' or '=' or '_' or '[' || OrderedListMarker.IsMatch(line))
            {
                return null;
            }

            if (IsHeading(line, "## "))
            {
                section = new Section(line[3..].Trim(), []);
                sections.Add(section);
                continue;
            }

            if (section is null || line.StartsWith('#'))
            {
                return null;
            }

            var definition = source.Publication == RagPublication.Evidence
                ? RagFieldDefinition.All.FirstOrDefault(field => line.StartsWith(field.Label + ":", StringComparison.Ordinal))
                : null;
            RagFact? fact = null;
            if (definition is not null)
            {
                var value = line.AsSpan(definition.Label.Length + 1).Trim();
                if (!int.TryParse(value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var number) ||
                    number < definition.Minimum || number > definition.Maximum)
                {
                    return new ParsedDocument(document, [], RagDocumentError.InvalidFact);
                }

                fact = new RagFact(definition.Field, number, index + 1);
            }

            section.Lines.Add(new SourceLine(index + 1, line, fact));
        }

        return sections.Count > 0 && sections.All(part => part.Lines.Count > 0)
            ? new ParsedDocument(document, sections) : null;
    }

    private static void Chunk(ParsedDocument parsed, int limit, List<RagChunk> output, CancellationToken cancellationToken)
    {
        var number = 0;
        var document = parsed.Document;
        foreach (var section in parsed.Sections)
        {
            var start = 0;
            while (start < section.Lines.Count)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var text = new StringBuilder(section.Lines[start].Text);
                var end = start + 1;
                while (end < section.Lines.Count && text.Length + 1 + section.Lines[end].Text.Length <= limit)
                {
                    text.Append('\n').Append(section.Lines[end].Text);
                    end++;
                }

                var facts = new List<RagFact>();
                for (var index = start; index < end; index++)
                {
                    if (section.Lines[index].Fact is { } fact)
                    {
                        facts.Add(fact);
                    }
                }

                number++;
                output.Add(new RagChunk($"{document.Id}:{number.ToString(CultureInfo.InvariantCulture)}", document.Id,
                    section.Heading, section.Lines[start].Number, section.Lines[end - 1].Number, text.ToString(), document.Topic,
                    document.Subject, facts.AsReadOnly()));
                start = end;
            }
        }
    }

    private static bool IsHeading(string line, string marker) =>
        line.StartsWith(marker, StringComparison.Ordinal) && !string.IsNullOrWhiteSpace(line[marker.Length..]);

    private sealed record SourceLine(int Number, string Text, RagFact? Fact);

    private sealed record Section(string Heading, List<SourceLine> Lines);

    private sealed record ParsedDocument(RagDocument Document, IReadOnlyList<Section> Sections, RagDocumentError? Error = null);

    private sealed record CorpusManifest(string Revision, int ChunkCharacters, IReadOnlyList<RagDocument> Documents,
        IReadOnlyList<RagChunk> Chunks, IReadOnlyList<RagDocumentIssue> Issues);
}
