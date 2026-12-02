using ClaimGuard.Application.DTOs;
using ClaimGuard.Infrastructure.Services;
using Microsoft.Extensions.AI;
using Moq;

namespace ClaimGuard.UnitTests.Services;

public sealed class MarkdownRunbookSearchServiceTests : IDisposable
{
    private const string ImeiRunbookFileName = "01-runbook-imei.md";
    private const string PolicyRunbookFileName = "02-runbook-policy.md";
    private const string ImeiSectionTitle = "Verificación de Factura de 15 Dígitos";
    private const string PolicySectionTitle = "Período de Gracia de 15 Días";
    private const string FraudSectionTitle = "Ventana de Control de 30 Días";
    private const string QueryForPolicyExpired = "ERR_POLICY_EXPIRED período de gracia";
    private const string SecondQueryForImei = "ERR_IMEI_MISMATCH factura compra";
    private const int RequestedTopK = 2;
    private const int ExpectedChunkCount = 3;
    private const float Tolerance = 0.0001f;

    private readonly string _tempDirectoryPath;

    public MarkdownRunbookSearchServiceTests()
    {
        _tempDirectoryPath = Path.Combine(
            Path.GetTempPath(),
            $"ClaimGuardRunbooksTests_{Guid.NewGuid():N}");

        Directory.CreateDirectory(_tempDirectoryPath);

        string imeiMarkdown =
            "# Runbook IMEI\n\n" +
            $"## {ImeiSectionTitle}\n" +
            "Validar factura original y 15 dígitos Luhn.\n";

        string policyAndFraudMarkdown =
            "# Runbook Pólizas y Duplicados\n\n" +
            $"## {PolicySectionTitle}\n" +
            "Validar pagos pendientes dentro de los 15 días.\n\n" +
            $"## {FraudSectionTitle}\n" +
            "Bloquear reclamos repetidos dentro de los 30 días.\n";

        File.WriteAllText(Path.Combine(_tempDirectoryPath, ImeiRunbookFileName), imeiMarkdown);
        File.WriteAllText(Path.Combine(_tempDirectoryPath, PolicyRunbookFileName), policyAndFraudMarkdown);
    }

    [Fact]
    public async Task SearchAsync_WhenMultipleSectionsExist_ReturnsClosestCosineSimilarityChunkFirst()
    {
        // Arrange
        Mock<IEmbeddingGenerator<string, Embedding<float>>> embeddingGeneratorMock =
            new Mock<IEmbeddingGenerator<string, Embedding<float>>>(MockBehavior.Strict);

        GeneratedEmbeddings<Embedding<float>> corpusEmbeddings = new GeneratedEmbeddings<Embedding<float>>
        {
            new Embedding<float>(new float[] { 1.0f, 0.0f, 0.0f }),
            new Embedding<float>(new float[] { 0.0f, 1.0f, 0.0f }),
            new Embedding<float>(new float[] { 0.0f, 0.6f, 0.8f })
        };

        GeneratedEmbeddings<Embedding<float>> queryEmbeddings = new GeneratedEmbeddings<Embedding<float>>
        {
            new Embedding<float>(new float[] { 0.0f, 1.0f, 0.0f })
        };

        embeddingGeneratorMock
            .Setup(generator => generator.GenerateAsync(
                It.Is<IEnumerable<string>>(inputs => inputs.Count() == ExpectedChunkCount),
                null,
                CancellationToken.None))
            .ReturnsAsync(corpusEmbeddings);

        embeddingGeneratorMock
            .Setup(generator => generator.GenerateAsync(
                It.Is<IEnumerable<string>>(inputs => MatchesSingleQuery(inputs, QueryForPolicyExpired)),
                null,
                CancellationToken.None))
            .ReturnsAsync(queryEmbeddings);

        using MarkdownRunbookSearchService sut = new MarkdownRunbookSearchService(
            embeddingGeneratorMock.Object,
            _tempDirectoryPath);

        // Act
        IReadOnlyList<RunbookChunkDto> results = await sut.SearchAsync(
            QueryForPolicyExpired,
            RequestedTopK,
            CancellationToken.None);

        // Assert
        Assert.Equal(RequestedTopK, results.Count);

        RunbookChunkDto bestMatch = results[0];
        Assert.Equal(PolicyRunbookFileName, bestMatch.SourceFile);
        Assert.Equal(PolicySectionTitle, bestMatch.SectionTitle);
        Assert.Equal(1.0f, bestMatch.SimilarityScore, Tolerance);

        RunbookChunkDto secondMatch = results[1];
        Assert.Equal(PolicyRunbookFileName, secondMatch.SourceFile);
        Assert.Equal(FraudSectionTitle, secondMatch.SectionTitle);
        Assert.Equal(0.6f, secondMatch.SimilarityScore, Tolerance);

        embeddingGeneratorMock.Verify(
            generator => generator.GenerateAsync(
                It.Is<IEnumerable<string>>(inputs => inputs.Count() == ExpectedChunkCount),
                null,
                CancellationToken.None),
            Times.Once());

        embeddingGeneratorMock.Verify(
            generator => generator.GenerateAsync(
                It.Is<IEnumerable<string>>(inputs => MatchesSingleQuery(inputs, QueryForPolicyExpired)),
                null,
                CancellationToken.None),
            Times.Once());
    }

    [Fact]
    public async Task SearchAsync_WhenInvokedMultipleTimes_CachesCorpusEmbeddingsInMemoryOnce()
    {
        // Arrange
        Mock<IEmbeddingGenerator<string, Embedding<float>>> embeddingGeneratorMock =
            new Mock<IEmbeddingGenerator<string, Embedding<float>>>(MockBehavior.Strict);

        GeneratedEmbeddings<Embedding<float>> corpusEmbeddings = new GeneratedEmbeddings<Embedding<float>>
        {
            new Embedding<float>(new float[] { 1.0f, 0.0f, 0.0f }),
            new Embedding<float>(new float[] { 0.0f, 1.0f, 0.0f }),
            new Embedding<float>(new float[] { 0.0f, 0.0f, 1.0f })
        };

        GeneratedEmbeddings<Embedding<float>> firstQueryEmbedding = new GeneratedEmbeddings<Embedding<float>>
        {
            new Embedding<float>(new float[] { 0.0f, 1.0f, 0.0f })
        };

        GeneratedEmbeddings<Embedding<float>> secondQueryEmbedding = new GeneratedEmbeddings<Embedding<float>>
        {
            new Embedding<float>(new float[] { 1.0f, 0.0f, 0.0f })
        };

        embeddingGeneratorMock
            .Setup(generator => generator.GenerateAsync(
                It.Is<IEnumerable<string>>(inputs => inputs.Count() == ExpectedChunkCount),
                null,
                CancellationToken.None))
            .ReturnsAsync(corpusEmbeddings);

        embeddingGeneratorMock
            .Setup(generator => generator.GenerateAsync(
                It.Is<IEnumerable<string>>(inputs => MatchesSingleQuery(inputs, QueryForPolicyExpired)),
                null,
                CancellationToken.None))
            .ReturnsAsync(firstQueryEmbedding);

        embeddingGeneratorMock
            .Setup(generator => generator.GenerateAsync(
                It.Is<IEnumerable<string>>(inputs => MatchesSingleQuery(inputs, SecondQueryForImei)),
                null,
                CancellationToken.None))
            .ReturnsAsync(secondQueryEmbedding);

        using MarkdownRunbookSearchService sut = new MarkdownRunbookSearchService(
            embeddingGeneratorMock.Object,
            _tempDirectoryPath);

        // Act
        IReadOnlyList<RunbookChunkDto> firstResults = await sut.SearchAsync(
            QueryForPolicyExpired,
            1,
            CancellationToken.None);

        IReadOnlyList<RunbookChunkDto> secondResults = await sut.SearchAsync(
            SecondQueryForImei,
            1,
            CancellationToken.None);

        // Assert
        Assert.Single(firstResults);
        Assert.Equal(PolicySectionTitle, firstResults[0].SectionTitle);

        Assert.Single(secondResults);
        Assert.Equal(ImeiSectionTitle, secondResults[0].SectionTitle);

        embeddingGeneratorMock.Verify(
            generator => generator.GenerateAsync(
                It.Is<IEnumerable<string>>(inputs => inputs.Count() == ExpectedChunkCount),
                null,
                CancellationToken.None),
            Times.Once());
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDirectoryPath))
        {
            Directory.Delete(_tempDirectoryPath, recursive: true);
        }
    }

    private static bool MatchesSingleQuery(IEnumerable<string> inputs, string expectedQuery)
    {
        List<string> inputList = inputs.ToList();
        return inputList.Count == 1 && inputList[0] == expectedQuery;
    }
}
