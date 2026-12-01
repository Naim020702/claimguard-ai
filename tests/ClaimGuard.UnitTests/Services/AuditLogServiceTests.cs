using ClaimGuard.Application.DTOs;
using ClaimGuard.Application.Services;
using ClaimGuard.Domain.Entities;
using ClaimGuard.Domain.Interfaces;
using ClaimGuard.UnitTests.Common;
using Moq;

namespace ClaimGuard.UnitTests.Services;

public sealed class AuditLogServiceTests
{
    private static readonly Guid ExpectedClaimId = Guid.Parse("22222222-2222-2222-2222-222222222202");
    private static readonly DateTimeOffset FixedUtcOffset = new DateTimeOffset(2026, 11, 28, 15, 30, 0, TimeSpan.Zero);
    private static readonly DateTime ExpectedTimestampUtc = new DateTime(2026, 11, 28, 15, 30, 0, DateTimeKind.Utc);

    private const string ExpectedAction = "MANUAL_DIAGNOSTIC_NOTE";
    private const string ExpectedOperator = "specialist.l3@claimguard.local";
    private const string ExpectedDetails = "Verified IMEI discrepancy against carrier GSMA registry.";
    private const string ExpectedClaimIdParamName = "claimId";

    [Fact]
    public async Task RecordAsync_WhenRequestIsValid_PersistsExactAuditLogAndReturnsDto()
    {
        // Arrange
        Mock<IAuditLogRepository> repositoryMock = new Mock<IAuditLogRepository>(MockBehavior.Strict);
        FixedTimeProvider timeProvider = new FixedTimeProvider(FixedUtcOffset);

        CreateAuditLogRequestDto request = new CreateAuditLogRequestDto(
            ExpectedClaimId,
            ExpectedAction,
            ExpectedOperator,
            ExpectedDetails);

        repositoryMock
            .Setup(repository => repository.AddAsync(
                It.Is<AuditLog>(log =>
                    log.Id != Guid.Empty &&
                    log.ClaimId == ExpectedClaimId &&
                    log.Action == ExpectedAction &&
                    log.PerformedBy == ExpectedOperator &&
                    log.Details == ExpectedDetails &&
                    log.TimestampUtc == ExpectedTimestampUtc),
                CancellationToken.None))
            .Returns(Task.CompletedTask);

        AuditLogService sut = new AuditLogService(repositoryMock.Object, timeProvider);

        // Act
        AuditLogDto actualDto = await sut.RecordAsync(request, CancellationToken.None);

        // Assert
        Assert.NotEqual(Guid.Empty, actualDto.Id);
        Assert.Equal(ExpectedClaimId, actualDto.ClaimId);
        Assert.Equal(ExpectedAction, actualDto.Action);
        Assert.Equal(ExpectedOperator, actualDto.PerformedBy);
        Assert.Equal(ExpectedDetails, actualDto.Details);
        Assert.Equal(ExpectedTimestampUtc, actualDto.TimestampUtc);

        repositoryMock.Verify(
            repository => repository.AddAsync(
                It.Is<AuditLog>(log =>
                    log.Id == actualDto.Id &&
                    log.ClaimId == ExpectedClaimId &&
                    log.Action == ExpectedAction &&
                    log.PerformedBy == ExpectedOperator &&
                    log.Details == ExpectedDetails &&
                    log.TimestampUtc == ExpectedTimestampUtc),
                CancellationToken.None),
            Times.Once());
    }

    [Fact]
    public async Task GetByClaimIdAsync_WhenClaimIdIsEmpty_ThrowsArgumentException()
    {
        // Arrange
        Mock<IAuditLogRepository> repositoryMock = new Mock<IAuditLogRepository>(MockBehavior.Strict);
        FixedTimeProvider timeProvider = new FixedTimeProvider(FixedUtcOffset);
        AuditLogService sut = new AuditLogService(repositoryMock.Object, timeProvider);

        // Act & Assert
        ArgumentException exception = await Assert.ThrowsAsync<ArgumentException>(() =>
            sut.GetByClaimIdAsync(Guid.Empty, CancellationToken.None));

        Assert.Equal(ExpectedClaimIdParamName, exception.ParamName);
    }
}
