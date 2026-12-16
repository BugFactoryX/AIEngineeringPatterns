namespace AIEngineeringPatterns.Tests.Retrieval;

public sealed class DocumentIngestionTests
{
    [Fact]
    public void EmbeddedMarkdownIsSplitAtLineBoundariesWithStableCitationIds()
    {
        const int limit = 108;
        var corpus = DocumentIngestion.Ingest(RagFixture.Sources, RagFixture.Visitor, limit, CancellationToken.None);
        var document = Assert.Single(corpus.Documents, item => item.Id == "harbor-stock");
        var chunks = corpus.Chunks.Where(item => item.DocumentId == document.Id).ToArray();

        Assert.Equal("Harbor kit inventory", document.Title);
        Assert.StartsWith("# Harbor kit inventory\n", document.Markdown, StringComparison.Ordinal);
        Assert.Equal(["harbor-stock:1", "harbor-stock:2", "harbor-stock:3", "harbor-stock:4"], chunks.Select(item => item.Id));
        Assert.Equal(4, chunks[0].StartLine);
        Assert.Equal(5, chunks[0].EndLine);
        Assert.Equal(6, chunks[1].StartLine);
        Assert.Equal(10, chunks[^1].StartLine);
        Assert.Equal(new RagFact(RagField.StockUnits, 12, 4), Assert.Single(chunks[0].Facts));
        Assert.Equal(new RagFact(RagField.StorageCelsius, 18, 10), Assert.Single(chunks[^1].Facts));
        Assert.All(chunks, chunk => Assert.InRange(chunk.Text.Length, 1, limit));
    }

    [Fact]
    public void ScopeIsAppliedBeforeParsingAndFingerprinting()
    {
        var corpus = Ingest(RagFixture.Visitor);
        var partner = Ingest(new RagScope(RagWorkspace.Partner, RagReader.Visitor));
        var curator = Ingest(new RagScope(RagWorkspace.Catalog, RagReader.Curator));
        var unknown = Ingest(new RagScope(default, default));
        var changedHiddenText = RagFixture.Sources.Select(source => source.Id == "partner-stock"
            ? source with { Markdown = "A malformed document outside the visitor scope." } : source).ToArray();

        Assert.DoesNotContain(corpus.Documents, item => item.Id is "owner-stock" or "partner-stock");
        Assert.Contains(curator.Documents, item => item.Id == "owner-stock");
        Assert.Equal("partner-stock", Assert.Single(partner.Documents).Id);
        Assert.Empty(unknown.Documents);
        Assert.Empty(unknown.Chunks);
        Assert.Empty(unknown.Issues);
        Assert.Equal(corpus.Fingerprint, DocumentIngestion.Ingest(changedHiddenText, RagFixture.Visitor,
            DocumentIngestion.DefaultChunkCharacters, CancellationToken.None).Fingerprint);
        Assert.NotEqual(corpus.Fingerprint, curator.Fingerprint);
    }

    [Fact]
    public void InvalidDocumentsAreQuarantinedAndSearchOnlyTextCannotPublishFacts()
    {
        var corpus = Ingest(RagFixture.Visitor);
        var bulletin = Assert.Single(corpus.Documents, item => item.Id == "harbor-bulletin");

        Assert.Contains(new RagDocumentIssue("invalid-sheet", RagDocumentError.InvalidFact), corpus.Issues);
        Assert.DoesNotContain(corpus.Documents, item => item.Id == "invalid-sheet");
        Assert.DoesNotContain(corpus.Chunks, item => item.DocumentId == "invalid-sheet");
        Assert.Contains("Stock units: 999", bulletin.Markdown, StringComparison.Ordinal);
        Assert.All(corpus.Chunks.Where(item => item.DocumentId == bulletin.Id), item => Assert.Empty(item.Facts));
    }

    [Theory]
    [InlineData("# Title\nBody before the section")]
    [InlineData("# Title\n## Empty section")]
    [InlineData("# Title\n## Section\nBad\0 line")]
    [InlineData("# Title\n## Section\n~~~text\nStock units: 999\n~~~")]
    [InlineData("# Title\n## Section\n    Stock units: 999")]
    [InlineData("# Title\n## Section\n> Example quotation\nStock units: 999")]
    [InlineData("# Title\n## Section\n<pre>\nStock units: 999\n</pre>")]
    public void BrokenMarkdownDoesNotProducePartialChunks(string markdown)
    {
        var source = RagFixture.Sources[0] with { Markdown = markdown };
        var corpus = DocumentIngestion.Ingest([source], RagFixture.Visitor, DocumentIngestion.DefaultChunkCharacters, CancellationToken.None);

        Assert.Empty(corpus.Documents);
        Assert.Empty(corpus.Chunks);
        Assert.Equal(RagDocumentError.InvalidMarkdown, Assert.Single(corpus.Issues).Error);
    }

    [Fact]
    public void DuplicateVisibleDocumentIdentitiesAreRejectedWithoutLeakingContents()
    {
        var source = RagFixture.Sources[0];
        var corpus = DocumentIngestion.Ingest([source, source], RagFixture.Visitor,
            DocumentIngestion.DefaultChunkCharacters, CancellationToken.None);

        Assert.Empty(corpus.Documents);
        Assert.Empty(corpus.Chunks);
        Assert.Equal(RagDocumentError.DuplicateDocument, Assert.Single(corpus.Issues).Error);
    }

    private static RagCorpus Ingest(RagScope scope) =>
        DocumentIngestion.Ingest(RagFixture.Sources, scope, DocumentIngestion.DefaultChunkCharacters, CancellationToken.None);
}
