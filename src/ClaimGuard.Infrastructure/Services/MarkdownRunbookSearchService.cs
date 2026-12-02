using System.Numerics.Tensors;
using System.Text;
using ClaimGuard.Application.DTOs;
using ClaimGuard.Application.Interfaces;
using Microsoft.Extensions.AI;

namespace ClaimGuard.Infrastructure.Services;

public sealed class MarkdownRunbookSearchService : IRunbookSearchService, IDisposable
{
    private const string SectionHeaderPrefix = "## ";
    private const string DocumentTitlePrefix = "# ";

    private readonly IEmbeddingGenerator<string, Embedding<float>> _embeddingGenerator;
    private readonly string _runbooksDirectoryPath;
    private readonly SemaphoreSlim _initializationLock = new SemaphoreSlim(1, 1);

    private IReadOnlyList<IndexedRunbookChunk>? _cachedChunks;

    public MarkdownRunbookSearchService(
        IEmbeddingGenerator<string, Embedding<float>> embeddingGenerator,
        string runbooksDirectoryPath)
    {
        ArgumentNullException.ThrowIfNull(embeddingGenerator);
        ArgumentException.ThrowIfNullOrWhiteSpace(runbooksDirectoryPath, nameof(runbooksDirectoryPath));

        _embeddingGenerator = embeddingGenerator;
        _runbooksDirectoryPath = runbooksDirectoryPath;
    }

    public async Task<IReadOnlyList<RunbookChunkDto>> SearchAsync(
        string query,
        int topK = 2,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            throw new ArgumentException("Search query cannot be null or whitespace.", nameof(query));
        }

        if (topK < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(topK), topK, "topK must be greater than or equal to 1.");
        }

        IReadOnlyList<IndexedRunbookChunk> indexedChunks = await EnsureIndexedChunksAsync(cancellationToken);
        if (indexedChunks.Count == 0)
        {
            return Array.Empty<RunbookChunkDto>();
        }

        List<string> queryInput = new List<string> { query.Trim() };
        GeneratedEmbeddings<Embedding<float>> queryEmbeddings = await _embeddingGenerator.GenerateAsync(
            queryInput,
            options: null,
            cancellationToken);

        ReadOnlySpan<float> queryVector = queryEmbeddings[0].Vector.Span;
        List<RunbookChunkDto> scoredChunks = new List<RunbookChunkDto>(indexedChunks.Count);

        foreach (IndexedRunbookChunk chunk in indexedChunks)
        {
            float similarity = TensorPrimitives.CosineSimilarity(queryVector, chunk.Vector.Span);
            scoredChunks.Add(new RunbookChunkDto(
                chunk.SourceFile,
                chunk.SectionTitle,
                chunk.Content,
                similarity));
        }

        List<RunbookChunkDto> rankedResults = scoredChunks
            .OrderByDescending(chunk => chunk.SimilarityScore)
            .ThenBy(chunk => chunk.SourceFile, StringComparer.Ordinal)
            .ThenBy(chunk => chunk.SectionTitle, StringComparer.Ordinal)
            .Take(topK)
            .ToList();

        return rankedResults;
    }

    public void Dispose()
    {
        _initializationLock.Dispose();
    }

    private async Task<IReadOnlyList<IndexedRunbookChunk>> EnsureIndexedChunksAsync(CancellationToken cancellationToken)
    {
        if (_cachedChunks is not null)
        {
            return _cachedChunks;
        }

        await _initializationLock.WaitAsync(cancellationToken);
        try
        {
            if (_cachedChunks is null)
            {
                _cachedChunks = await LoadAndEmbedRunbooksAsync(cancellationToken);
            }

            return _cachedChunks;
        }
        finally
        {
            _initializationLock.Release();
        }
    }

    private async Task<IReadOnlyList<IndexedRunbookChunk>> LoadAndEmbedRunbooksAsync(CancellationToken cancellationToken)
    {
        if (!Directory.Exists(_runbooksDirectoryPath))
        {
            return Array.Empty<IndexedRunbookChunk>();
        }

        string[] markdownFiles = Directory
            .GetFiles(_runbooksDirectoryPath, "*.md", SearchOption.TopDirectoryOnly)
            .OrderBy(filePath => Path.GetFileName(filePath), StringComparer.OrdinalIgnoreCase)
            .ToArray();

        if (markdownFiles.Length == 0)
        {
            return Array.Empty<IndexedRunbookChunk>();
        }

        List<ParsedMarkdownSection> sections = new List<ParsedMarkdownSection>();

        foreach (string filePath in markdownFiles)
        {
            string sourceFile = Path.GetFileName(filePath);
            string markdownText = await File.ReadAllTextAsync(filePath, cancellationToken);
            List<ParsedMarkdownSection> fileSections = SplitMarkdownBySections(sourceFile, markdownText);
            sections.AddRange(fileSections);
        }

        if (sections.Count == 0)
        {
            return Array.Empty<IndexedRunbookChunk>();
        }

        List<string> embeddingInputs = new List<string>(sections.Count);
        foreach (ParsedMarkdownSection section in sections)
        {
            embeddingInputs.Add($"{section.SourceFile} - {section.SectionTitle}\n{section.Content}");
        }

        GeneratedEmbeddings<Embedding<float>> generatedEmbeddings = await _embeddingGenerator.GenerateAsync(
            embeddingInputs,
            options: null,
            cancellationToken);

        List<IndexedRunbookChunk> indexedChunks = new List<IndexedRunbookChunk>(sections.Count);
        for (int index = 0; index < sections.Count; index++)
        {
            ParsedMarkdownSection section = sections[index];
            ReadOnlyMemory<float> vector = generatedEmbeddings[index].Vector;

            indexedChunks.Add(new IndexedRunbookChunk(
                section.SourceFile,
                section.SectionTitle,
                section.Content,
                vector));
        }

        return indexedChunks;
    }

    private static List<ParsedMarkdownSection> SplitMarkdownBySections(string sourceFile, string markdownText)
    {
        List<ParsedMarkdownSection> sections = new List<ParsedMarkdownSection>();
        if (string.IsNullOrWhiteSpace(markdownText))
        {
            return sections;
        }

        string normalizedText = markdownText.Replace("\r\n", "\n", StringComparison.Ordinal);
        string[] lines = normalizedText.Split('\n');

        string documentHeader = string.Empty;
        string? currentSectionTitle = null;
        StringBuilder currentContentBuilder = new StringBuilder();

        foreach (string rawLine in lines)
        {
            string trimmedLine = rawLine.TrimEnd();

            if (trimmedLine.StartsWith(DocumentTitlePrefix, StringComparison.Ordinal) &&
                currentSectionTitle is null &&
                string.IsNullOrEmpty(documentHeader))
            {
                documentHeader = trimmedLine.Substring(DocumentTitlePrefix.Length).Trim();
                continue;
            }

            if (trimmedLine.StartsWith(SectionHeaderPrefix, StringComparison.Ordinal))
            {
                if (currentSectionTitle is not null)
                {
                    string builtContent = currentContentBuilder.ToString().Trim();
                    if (!string.IsNullOrWhiteSpace(builtContent))
                    {
                        sections.Add(new ParsedMarkdownSection(sourceFile, currentSectionTitle, builtContent));
                    }
                }

                currentSectionTitle = trimmedLine.Substring(SectionHeaderPrefix.Length).Trim();
                currentContentBuilder.Clear();
                if (!string.IsNullOrEmpty(documentHeader))
                {
                    currentContentBuilder.AppendLine($"Documento: {documentHeader}");
                }

                currentContentBuilder.AppendLine($"Sección: {currentSectionTitle}");
                continue;
            }

            if (currentSectionTitle is not null)
            {
                currentContentBuilder.AppendLine(trimmedLine);
            }
        }

        if (currentSectionTitle is not null)
        {
            string finalContent = currentContentBuilder.ToString().Trim();
            if (!string.IsNullOrWhiteSpace(finalContent))
            {
                sections.Add(new ParsedMarkdownSection(sourceFile, currentSectionTitle, finalContent));
            }
        }
        else
        {
            string fallbackTitle = string.IsNullOrEmpty(documentHeader) ? sourceFile : documentHeader;
            sections.Add(new ParsedMarkdownSection(sourceFile, fallbackTitle, normalizedText.Trim()));
        }

        return sections;
    }

    private sealed record ParsedMarkdownSection(
        string SourceFile,
        string SectionTitle,
        string Content);

    private sealed record IndexedRunbookChunk(
        string SourceFile,
        string SectionTitle,
        string Content,
        ReadOnlyMemory<float> Vector);
}
