namespace ClaimGuard.Application.DTOs;

public sealed record RunbookChunkDto(
    string SourceFile,
    string SectionTitle,
    string Content,
    float SimilarityScore);
