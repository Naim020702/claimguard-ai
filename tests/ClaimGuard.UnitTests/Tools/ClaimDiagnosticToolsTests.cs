using ClaimGuard.Application.DTOs;
using ClaimGuard.Application.Interfaces;
using ClaimGuard.Application.Tools;
using ClaimGuard.Domain.Constants;
using ClaimGuard.Domain.Enums;
using Moq;

namespace ClaimGuard.UnitTests.Tools;

public sealed class ClaimDiagnosticToolsTests
{
    private static readonly Guid ExpectedClaimId = Guid.Parse("22222222-2222-2222-2222-222222222202");
    private static readonly Guid RejectedClaimId = Guid.Parse("22222222-2222-2222-2222-222222222208");
    private static readonly Guid ExpectedPolicyId = Guid.Parse("11111111-1111-1111-1111-111111111102");
    private static readonly DateTime FixedCreatedAtUtc = new DateTime(2026, 11, 20, 9, 40, 0, DateTimeKind.Utc);
    private static readonly DateTime RejectedCreatedAtUtc = new DateTime(2026, 11, 26, 10, 0, 0, DateTimeKind.Utc);

    private const string RawInputClaimNumber = "  clm-2026-0002 ";
    private const string NormalizedExistingClaimNumber = "CLM-2026-0002";
    private const string NonExistentClaimNumber = "CLM-2026-9999";
    private const string ExpectedPolicyNumber = "POL-2026-1002";
    private const string ExpectedCustomerName = "Lucía Fernández";
    private const string ExpectedDeviceModel = "Apple iPhone 16 Pro 128GB";
    private const string ExpectedRegisteredImei = "358901234567891";
    private const string ExpectedReportedImei = "358901234567999";
    private const string ExpectedIncidentDescription = "Equipo no enciende tras actualización de firmware.";
    private const string ExpectedErrorDetail = "El IMEI reportado no coincide con el IMEI asegurado.";
    private const string ExpectedFoundMessage = "Reclamo 'CLM-2026-0002' localizado con estado 'ErrorValidation'.";
    private const string ExpectedNotFoundMessage = "No existe ningún reclamo registrado en SQL Server con el número 'CLM-2026-9999'.";
    private const int ExpectedMaxResults = 2;

    [Fact]
    public async Task GetClaimByNumberAsync_WhenClaimExists_InvokesQueryServiceAndReturnsExactFoundLookupDto()
    {
        // Arrange
        Mock<IClaimQueryService> queryServiceMock = new Mock<IClaimQueryService>(MockBehavior.Strict);

        ClaimDto expectedClaimDto = new ClaimDto(
            ExpectedClaimId,
            NormalizedExistingClaimNumber,
            ExpectedPolicyId,
            ExpectedPolicyNumber,
            ExpectedCustomerName,
            ExpectedDeviceModel,
            ExpectedRegisteredImei,
            ExpectedReportedImei,
            ExpectedIncidentDescription,
            nameof(ClaimStatus.ErrorValidation),
            ClaimErrorCodes.ImeiMismatch,
            ExpectedErrorDetail,
            FixedCreatedAtUtc,
            null);

        queryServiceMock
            .Setup(service => service.GetByClaimNumberAsync(
                NormalizedExistingClaimNumber,
                ClaimDiagnosticTools.ToolOperatorId,
                CancellationToken.None))
            .ReturnsAsync(expectedClaimDto);

        ClaimDiagnosticTools sut = new ClaimDiagnosticTools(queryServiceMock.Object);

        // Act
        ClaimDiagnosticLookupDto actualResult = await sut.GetClaimByNumberAsync(
            RawInputClaimNumber,
            CancellationToken.None);

        // Assert
        Assert.True(actualResult.Found);
        Assert.Equal(NormalizedExistingClaimNumber, actualResult.RequestedClaimNumber);
        Assert.Equal(ExpectedFoundMessage, actualResult.DiagnosticMessage);
        Assert.Equal(expectedClaimDto, actualResult.Claim);

        queryServiceMock.Verify(
            service => service.GetByClaimNumberAsync(
                NormalizedExistingClaimNumber,
                ClaimDiagnosticTools.ToolOperatorId,
                CancellationToken.None),
            Times.Once());
    }

    [Fact]
    public async Task GetClaimByNumberAsync_WhenClaimDoesNotExist_InvokesQueryServiceAndReturnsExactNotFoundLookupDto()
    {
        // Arrange
        Mock<IClaimQueryService> queryServiceMock = new Mock<IClaimQueryService>(MockBehavior.Strict);

        queryServiceMock
            .Setup(service => service.GetByClaimNumberAsync(
                NonExistentClaimNumber,
                ClaimDiagnosticTools.ToolOperatorId,
                CancellationToken.None))
            .ReturnsAsync((ClaimDto?)null);

        ClaimDiagnosticTools sut = new ClaimDiagnosticTools(queryServiceMock.Object);

        // Act
        ClaimDiagnosticLookupDto actualResult = await sut.GetClaimByNumberAsync(
            NonExistentClaimNumber,
            CancellationToken.None);

        // Assert
        Assert.False(actualResult.Found);
        Assert.Equal(NonExistentClaimNumber, actualResult.RequestedClaimNumber);
        Assert.Equal(ExpectedNotFoundMessage, actualResult.DiagnosticMessage);
        Assert.Null(actualResult.Claim);

        queryServiceMock.Verify(
            service => service.GetByClaimNumberAsync(
                NonExistentClaimNumber,
                ClaimDiagnosticTools.ToolOperatorId,
                CancellationToken.None),
            Times.Once());
    }

    [Fact]
    public async Task GetRecentFailedClaimsAsync_WhenCalled_InvokesQueryServiceAndReturnsFailedAndRejectedClaims()
    {
        // Arrange
        Mock<IClaimQueryService> queryServiceMock = new Mock<IClaimQueryService>(MockBehavior.Strict);

        ClaimErrorSummaryDto rejectedClaimSummary = new ClaimErrorSummaryDto(
            RejectedClaimId,
            "CLM-2026-0008",
            "POL-2026-1008",
            "Grupo Logístico Austral",
            "Zebra TC58 Enterprise Mobile",
            "356677889900112",
            nameof(ClaimStatus.Rejected),
            ClaimErrorCodes.CoverageExcluded,
            "Rechazado por cláusula 4.2: daños estéticos.",
            RejectedCreatedAtUtc);

        ClaimErrorSummaryDto errorValidationSummary = new ClaimErrorSummaryDto(
            ExpectedClaimId,
            NormalizedExistingClaimNumber,
            ExpectedPolicyNumber,
            ExpectedCustomerName,
            ExpectedDeviceModel,
            ExpectedReportedImei,
            nameof(ClaimStatus.ErrorValidation),
            ClaimErrorCodes.ImeiMismatch,
            ExpectedErrorDetail,
            FixedCreatedAtUtc);

        List<ClaimErrorSummaryDto> expectedSummaries = new List<ClaimErrorSummaryDto>
        {
            rejectedClaimSummary,
            errorValidationSummary
        };

        queryServiceMock
            .Setup(service => service.GetRecentFailedClaimsAsync(ExpectedMaxResults, CancellationToken.None))
            .ReturnsAsync(expectedSummaries);

        ClaimDiagnosticTools sut = new ClaimDiagnosticTools(queryServiceMock.Object);

        // Act
        IReadOnlyList<ClaimErrorSummaryDto> actualSummaries = await sut.GetRecentFailedClaimsAsync(
            ExpectedMaxResults,
            CancellationToken.None);

        // Assert
        Assert.Equal(ExpectedMaxResults, actualSummaries.Count);
        Assert.Equal(rejectedClaimSummary, actualSummaries[0]);
        Assert.Equal(errorValidationSummary, actualSummaries[1]);

        queryServiceMock.Verify(
            service => service.GetRecentFailedClaimsAsync(ExpectedMaxResults, CancellationToken.None),
            Times.Once());
    }
}
