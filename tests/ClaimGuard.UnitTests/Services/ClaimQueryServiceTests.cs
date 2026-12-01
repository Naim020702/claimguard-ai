using ClaimGuard.Application.DTOs;
using ClaimGuard.Application.Interfaces;
using ClaimGuard.Application.Services;
using ClaimGuard.Domain.Constants;
using ClaimGuard.Domain.Entities;
using ClaimGuard.Domain.Enums;
using ClaimGuard.Domain.Interfaces;
using Moq;

namespace ClaimGuard.UnitTests.Services;

public sealed class ClaimQueryServiceTests
{
    private static readonly Guid ExpectedPolicyId = Guid.Parse("11111111-1111-1111-1111-111111111102");
    private static readonly Guid ExpectedClaimId = Guid.Parse("22222222-2222-2222-2222-222222222202");
    private static readonly Guid SecondErrorClaimId = Guid.Parse("22222222-2222-2222-2222-222222222203");
    private static readonly Guid ExpectedAuditLogId = Guid.Parse("33333333-3333-3333-3333-333333333399");
    private static readonly DateTime FixedCreatedAtUtc = new DateTime(2026, 11, 20, 9, 40, 0, DateTimeKind.Utc);
    private static readonly DateTime SecondErrorCreatedAtUtc = new DateTime(2026, 11, 21, 11, 20, 0, DateTimeKind.Utc);
    private static readonly DateTime FixedAuditTimestampUtc = new DateTime(2026, 11, 28, 12, 0, 0, DateTimeKind.Utc);

    private const string ExistingClaimNumber = "CLM-2026-0002";
    private const string LowercaseInputClaimNumber = "  clm-2026-0002  ";
    private const string NonExistentClaimNumber = "CLM-2026-9999";
    private const string ExpectedPolicyNumber = "POL-2026-1002";
    private const string ExpectedCustomerName = "Lucía Fernández";
    private const string ExpectedDeviceModel = "Apple iPhone 16 Pro 128GB";
    private const string ExpectedRegisteredImei = "358901234567891";
    private const string ExpectedReportedImei = "358901234567999";
    private const string ExpectedIncidentDescription = "Equipo no enciende tras actualización de firmware.";
    private const string ExpectedErrorDetail = "El IMEI reportado no coincide con el IMEI asegurado.";
    private const string ExpectedOperator = "support.tier2@claimguard.local";
    private const string WhitespaceClaimNumber = "   ";
    private const string ExpectedClaimNumberParamName = "claimNumber";
    private const string ExpectedMaxResultsParamName = "maxResults";
    private const int RequestedMaxResults = 2;
    private const int InvalidZeroMaxResults = 0;

    [Fact]
    public async Task GetByClaimNumberAsync_WhenClaimExists_NormalizesInputReturnsExactDtoAndLogsAudit()
    {
        // Arrange
        Mock<IClaimRepository> claimRepositoryMock = new Mock<IClaimRepository>(MockBehavior.Strict);
        Mock<IAuditLogService> auditLogServiceMock = new Mock<IAuditLogService>(MockBehavior.Strict);

        Policy policy = new Policy
        {
            Id = ExpectedPolicyId,
            PolicyNumber = ExpectedPolicyNumber,
            CustomerName = ExpectedCustomerName,
            DeviceModel = ExpectedDeviceModel,
            RegisteredImei = ExpectedRegisteredImei,
            StartDateUtc = new DateTime(2026, 2, 1, 0, 0, 0, DateTimeKind.Utc),
            ExpirationDateUtc = new DateTime(2027, 2, 1, 0, 0, 0, DateTimeKind.Utc),
            IsActive = true
        };

        Claim existingClaim = new Claim
        {
            Id = ExpectedClaimId,
            ClaimNumber = ExistingClaimNumber,
            PolicyId = ExpectedPolicyId,
            Policy = policy,
            ReportedImei = ExpectedReportedImei,
            IncidentDescription = ExpectedIncidentDescription,
            Status = ClaimStatus.ErrorValidation,
            ErrorCode = ClaimErrorCodes.ImeiMismatch,
            ErrorDetail = ExpectedErrorDetail,
            CreatedAtUtc = FixedCreatedAtUtc,
            UpdatedAtUtc = null
        };

        const string expectedAuditDetails = "Claim 'CLM-2026-0002' consulted with status 'ErrorValidation'.";

        CreateAuditLogRequestDto expectedAuditRequest = new CreateAuditLogRequestDto(
            ExpectedClaimId,
            ClaimQueryService.ClaimFoundAuditAction,
            ExpectedOperator,
            expectedAuditDetails);

        AuditLogDto expectedAuditResponse = new AuditLogDto(
            ExpectedAuditLogId,
            ExpectedClaimId,
            ClaimQueryService.ClaimFoundAuditAction,
            ExpectedOperator,
            expectedAuditDetails,
            FixedAuditTimestampUtc);

        claimRepositoryMock
            .Setup(repository => repository.GetByClaimNumberAsync(ExistingClaimNumber, CancellationToken.None))
            .ReturnsAsync(existingClaim);

        auditLogServiceMock
            .Setup(service => service.RecordAsync(expectedAuditRequest, CancellationToken.None))
            .ReturnsAsync(expectedAuditResponse);

        ClaimQueryService sut = new ClaimQueryService(claimRepositoryMock.Object, auditLogServiceMock.Object);

        // Act
        ClaimDto? actualDto = await sut.GetByClaimNumberAsync(
            LowercaseInputClaimNumber,
            ExpectedOperator,
            CancellationToken.None);

        // Assert
        Assert.NotNull(actualDto);
        Assert.Equal(ExpectedClaimId, actualDto.Id);
        Assert.Equal(ExistingClaimNumber, actualDto.ClaimNumber);
        Assert.Equal(ExpectedPolicyId, actualDto.PolicyId);
        Assert.Equal(ExpectedPolicyNumber, actualDto.PolicyNumber);
        Assert.Equal(ExpectedCustomerName, actualDto.CustomerName);
        Assert.Equal(ExpectedDeviceModel, actualDto.DeviceModel);
        Assert.Equal(ExpectedRegisteredImei, actualDto.RegisteredImei);
        Assert.Equal(ExpectedReportedImei, actualDto.ReportedImei);
        Assert.Equal(ExpectedIncidentDescription, actualDto.IncidentDescription);
        Assert.Equal(nameof(ClaimStatus.ErrorValidation), actualDto.Status);
        Assert.Equal(ClaimErrorCodes.ImeiMismatch, actualDto.ErrorCode);
        Assert.Equal(ExpectedErrorDetail, actualDto.ErrorDetail);
        Assert.Equal(FixedCreatedAtUtc, actualDto.CreatedAtUtc);
        Assert.Null(actualDto.UpdatedAtUtc);

        claimRepositoryMock.Verify(
            repository => repository.GetByClaimNumberAsync(ExistingClaimNumber, CancellationToken.None),
            Times.Once());
        auditLogServiceMock.Verify(
            service => service.RecordAsync(expectedAuditRequest, CancellationToken.None),
            Times.Once());
    }

    [Fact]
    public async Task GetByClaimNumberAsync_WhenClaimDoesNotExist_ReturnsNullAndLogsNotFoundAudit()
    {
        // Arrange
        Mock<IClaimRepository> claimRepositoryMock = new Mock<IClaimRepository>(MockBehavior.Strict);
        Mock<IAuditLogService> auditLogServiceMock = new Mock<IAuditLogService>(MockBehavior.Strict);

        const string expectedAuditDetails = "Claim 'CLM-2026-9999' was not found.";

        CreateAuditLogRequestDto expectedAuditRequest = new CreateAuditLogRequestDto(
            null,
            ClaimQueryService.ClaimNotFoundAuditAction,
            ExpectedOperator,
            expectedAuditDetails);

        AuditLogDto expectedAuditResponse = new AuditLogDto(
            ExpectedAuditLogId,
            null,
            ClaimQueryService.ClaimNotFoundAuditAction,
            ExpectedOperator,
            expectedAuditDetails,
            FixedAuditTimestampUtc);

        claimRepositoryMock
            .Setup(repository => repository.GetByClaimNumberAsync(NonExistentClaimNumber, CancellationToken.None))
            .ReturnsAsync((Claim?)null);

        auditLogServiceMock
            .Setup(service => service.RecordAsync(expectedAuditRequest, CancellationToken.None))
            .ReturnsAsync(expectedAuditResponse);

        ClaimQueryService sut = new ClaimQueryService(claimRepositoryMock.Object, auditLogServiceMock.Object);

        // Act
        ClaimDto? actualDto = await sut.GetByClaimNumberAsync(
            NonExistentClaimNumber,
            ExpectedOperator,
            CancellationToken.None);

        // Assert
        Assert.Null(actualDto);

        claimRepositoryMock.Verify(
            repository => repository.GetByClaimNumberAsync(NonExistentClaimNumber, CancellationToken.None),
            Times.Once());
        auditLogServiceMock.Verify(
            service => service.RecordAsync(expectedAuditRequest, CancellationToken.None),
            Times.Once());
    }

    [Fact]
    public async Task GetByClaimNumberAsync_WhenClaimNumberIsWhitespace_ThrowsArgumentException()
    {
        // Arrange
        Mock<IClaimRepository> claimRepositoryMock = new Mock<IClaimRepository>(MockBehavior.Strict);
        Mock<IAuditLogService> auditLogServiceMock = new Mock<IAuditLogService>(MockBehavior.Strict);
        ClaimQueryService sut = new ClaimQueryService(claimRepositoryMock.Object, auditLogServiceMock.Object);

        // Act & Assert
        ArgumentException exception = await Assert.ThrowsAsync<ArgumentException>(() =>
            sut.GetByClaimNumberAsync(WhitespaceClaimNumber, ExpectedOperator, CancellationToken.None));

        Assert.Equal(ExpectedClaimNumberParamName, exception.ParamName);
    }

    [Fact]
    public async Task GetRecentErrorsAsync_WhenErrorsExist_ReturnsExactErrorSummaries()
    {
        // Arrange
        Mock<IClaimRepository> claimRepositoryMock = new Mock<IClaimRepository>(MockBehavior.Strict);
        Mock<IAuditLogService> auditLogServiceMock = new Mock<IAuditLogService>(MockBehavior.Strict);

        const string secondClaimNumber = "CLM-2026-0003";
        const string secondPolicyNumber = "POL-2026-1003";
        const string secondCustomerName = "TecnoSur S.A.";
        const string secondDeviceModel = "Motorola Edge 50 Pro";
        const string secondReportedImei = "354412908765432";
        const string secondErrorDetail = "La póliza expiró antes de la apertura del reclamo.";

        List<Claim> seededErrors = new List<Claim>
        {
            new Claim
            {
                Id = SecondErrorClaimId,
                ClaimNumber = secondClaimNumber,
                PolicyId = Guid.Parse("11111111-1111-1111-1111-111111111103"),
                Policy = new Policy
                {
                    Id = Guid.Parse("11111111-1111-1111-1111-111111111103"),
                    PolicyNumber = secondPolicyNumber,
                    CustomerName = secondCustomerName,
                    DeviceModel = secondDeviceModel,
                    RegisteredImei = secondReportedImei
                },
                ReportedImei = secondReportedImei,
                IncidentDescription = "Falla de carga USB-C.",
                Status = ClaimStatus.ErrorValidation,
                ErrorCode = ClaimErrorCodes.PolicyExpired,
                ErrorDetail = secondErrorDetail,
                CreatedAtUtc = SecondErrorCreatedAtUtc
            },
            new Claim
            {
                Id = ExpectedClaimId,
                ClaimNumber = ExistingClaimNumber,
                PolicyId = ExpectedPolicyId,
                Policy = new Policy
                {
                    Id = ExpectedPolicyId,
                    PolicyNumber = ExpectedPolicyNumber,
                    CustomerName = ExpectedCustomerName,
                    DeviceModel = ExpectedDeviceModel,
                    RegisteredImei = ExpectedRegisteredImei
                },
                ReportedImei = ExpectedReportedImei,
                IncidentDescription = ExpectedIncidentDescription,
                Status = ClaimStatus.ErrorValidation,
                ErrorCode = ClaimErrorCodes.ImeiMismatch,
                ErrorDetail = ExpectedErrorDetail,
                CreatedAtUtc = FixedCreatedAtUtc
            }
        };

        claimRepositoryMock
            .Setup(repository => repository.GetRecentErrorsAsync(RequestedMaxResults, CancellationToken.None))
            .ReturnsAsync(seededErrors);

        ClaimQueryService sut = new ClaimQueryService(claimRepositoryMock.Object, auditLogServiceMock.Object);

        // Act
        IReadOnlyList<ClaimErrorSummaryDto> actualSummaries =
            await sut.GetRecentErrorsAsync(RequestedMaxResults, CancellationToken.None);

        // Assert
        Assert.Equal(RequestedMaxResults, actualSummaries.Count);

        ClaimErrorSummaryDto firstSummary = actualSummaries[0];
        Assert.Equal(SecondErrorClaimId, firstSummary.ClaimId);
        Assert.Equal(secondClaimNumber, firstSummary.ClaimNumber);
        Assert.Equal(secondPolicyNumber, firstSummary.PolicyNumber);
        Assert.Equal(secondCustomerName, firstSummary.CustomerName);
        Assert.Equal(secondDeviceModel, firstSummary.DeviceModel);
        Assert.Equal(secondReportedImei, firstSummary.ReportedImei);
        Assert.Equal(nameof(ClaimStatus.ErrorValidation), firstSummary.Status);
        Assert.Equal(ClaimErrorCodes.PolicyExpired, firstSummary.ErrorCode);
        Assert.Equal(secondErrorDetail, firstSummary.ErrorDetail);
        Assert.Equal(SecondErrorCreatedAtUtc, firstSummary.CreatedAtUtc);

        ClaimErrorSummaryDto secondSummary = actualSummaries[1];
        Assert.Equal(ExpectedClaimId, secondSummary.ClaimId);
        Assert.Equal(ExistingClaimNumber, secondSummary.ClaimNumber);
        Assert.Equal(ClaimErrorCodes.ImeiMismatch, secondSummary.ErrorCode);
        Assert.Equal(ExpectedErrorDetail, secondSummary.ErrorDetail);

        claimRepositoryMock.Verify(
            repository => repository.GetRecentErrorsAsync(RequestedMaxResults, CancellationToken.None),
            Times.Once());
    }

    [Fact]
    public async Task GetRecentErrorsAsync_WhenMaxResultsIsZero_ThrowsArgumentOutOfRangeException()
    {
        // Arrange
        Mock<IClaimRepository> claimRepositoryMock = new Mock<IClaimRepository>(MockBehavior.Strict);
        Mock<IAuditLogService> auditLogServiceMock = new Mock<IAuditLogService>(MockBehavior.Strict);
        ClaimQueryService sut = new ClaimQueryService(claimRepositoryMock.Object, auditLogServiceMock.Object);

        // Act & Assert
        ArgumentOutOfRangeException exception = await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
            sut.GetRecentErrorsAsync(InvalidZeroMaxResults, CancellationToken.None));

        Assert.Equal(ExpectedMaxResultsParamName, exception.ParamName);
        Assert.Equal(InvalidZeroMaxResults, exception.ActualValue);
    }
}
