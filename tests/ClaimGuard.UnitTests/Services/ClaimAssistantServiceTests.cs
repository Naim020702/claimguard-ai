using ClaimGuard.Application.DTOs;
using ClaimGuard.Application.Interfaces;
using ClaimGuard.Application.Services;
using ClaimGuard.Application.Tools;
using ClaimGuard.UnitTests.Common;
using Microsoft.Extensions.AI;
using Moq;

namespace ClaimGuard.UnitTests.Services;

public sealed class ClaimAssistantServiceTests
{
    private static readonly Guid ExpectedAuditLogId = Guid.Parse("33333333-3333-3333-3333-333333333388");
    private static readonly DateTimeOffset FixedUtcOffset = new DateTimeOffset(2026, 12, 1, 15, 45, 0, TimeSpan.Zero);
    private static readonly DateTime ExpectedTimestampUtc = new DateTime(2026, 12, 1, 15, 45, 0, DateTimeKind.Utc);

    private const string InputQuestionWithPadding = "  ¿Por qué falló el reclamo CLM-2026-0002?  ";
    private const string ExpectedNormalizedQuestion = "¿Por qué falló el reclamo CLM-2026-0002?";
    private const string ExpectedModelAnswer = "**Estado en Base de Datos**: ErrorValidation. **Causa Raíz**: ERR_IMEI_MISMATCH. **Pasos de Remediación**: Verificar factura de 15 dígitos según runbook-imei-validation.md. **Nivel de Escalamiento**: Nivel 3 si difiere TAC.";
    private const string ExpectedCallIdOne = "call_001";
    private const string ExpectedCallIdTwo = "call_002";
    private const string WhitespaceQuestion = "    ";
    private const string ExpectedRequestParamName = "request";
    private const int ExpectedMessageCount = 2;
    private const int ExpectedToolCount = 3;

    [Fact]
    public async Task DiagnoseAsync_WhenQuestionIsValid_DelegatesWithThreeToolsAndPersistsExactAuditLog()
    {
        // Arrange
        Mock<IChatClient> chatClientMock = new Mock<IChatClient>(MockBehavior.Strict);
        Mock<IClaimQueryService> queryServiceMock = new Mock<IClaimQueryService>(MockBehavior.Strict);
        Mock<IRunbookSearchService> runbookSearchMock = new Mock<IRunbookSearchService>(MockBehavior.Strict);
        Mock<IAuditLogService> auditLogServiceMock = new Mock<IAuditLogService>(MockBehavior.Strict);

        ClaimDiagnosticTools diagnosticTools = new ClaimDiagnosticTools(
            queryServiceMock.Object,
            runbookSearchMock.Object);

        FixedTimeProvider timeProvider = new FixedTimeProvider(FixedUtcOffset);

        List<AIContent> toolCallContents = new List<AIContent>
        {
            new FunctionCallContent(ExpectedCallIdOne, ClaimAssistantService.GetClaimByNumberToolName),
            new FunctionCallContent(ExpectedCallIdTwo, ClaimAssistantService.SearchRunbooksToolName)
        };

        List<ChatMessage> responseMessages = new List<ChatMessage>
        {
            new ChatMessage(ChatRole.Assistant, toolCallContents),
            new ChatMessage(ChatRole.Assistant, ExpectedModelAnswer)
        };

        ChatResponse expectedChatResponse = new ChatResponse(responseMessages);

        string expectedAuditDetails =
            $"Question: {ExpectedNormalizedQuestion} | Tools: get_claim_by_number, search_runbooks | Answer: {ExpectedModelAnswer}";

        CreateAuditLogRequestDto expectedAuditRequest = new CreateAuditLogRequestDto(
            null,
            ClaimAssistantService.AssistantDiagnosisAuditAction,
            ClaimAssistantService.AssistantAuditOperator,
            expectedAuditDetails);

        AuditLogDto expectedAuditDto = new AuditLogDto(
            ExpectedAuditLogId,
            null,
            ClaimAssistantService.AssistantDiagnosisAuditAction,
            ClaimAssistantService.AssistantAuditOperator,
            expectedAuditDetails,
            ExpectedTimestampUtc);

        chatClientMock
            .Setup(client => client.GetResponseAsync(
                It.Is<IEnumerable<ChatMessage>>(messages => MatchesExpectedMessages(messages)),
                It.Is<ChatOptions?>(options => MatchesExpectedChatOptions(options)),
                CancellationToken.None))
            .ReturnsAsync(expectedChatResponse);

        auditLogServiceMock
            .Setup(service => service.RecordAsync(expectedAuditRequest, CancellationToken.None))
            .ReturnsAsync(expectedAuditDto);

        ClaimAssistantService sut = new ClaimAssistantService(
            chatClientMock.Object,
            diagnosticTools,
            auditLogServiceMock.Object,
            timeProvider);

        DiagnoseClaimRequestDto request = new DiagnoseClaimRequestDto(InputQuestionWithPadding);

        // Act
        DiagnoseClaimResponseDto actualResponse = await sut.DiagnoseAsync(request, CancellationToken.None);

        // Assert
        Assert.Equal(ExpectedModelAnswer, actualResponse.Answer);
        Assert.Equal(ExpectedTimestampUtc, actualResponse.TimestampUtc);

        chatClientMock.Verify(
            client => client.GetResponseAsync(
                It.Is<IEnumerable<ChatMessage>>(messages => MatchesExpectedMessages(messages)),
                It.Is<ChatOptions?>(options => MatchesExpectedChatOptions(options)),
                CancellationToken.None),
            Times.Once());

        auditLogServiceMock.Verify(
            service => service.RecordAsync(expectedAuditRequest, CancellationToken.None),
            Times.Once());
    }

    [Fact]
    public async Task DiagnoseAsync_WhenQuestionIsWhitespace_ThrowsArgumentExceptionWithoutPersistingAuditLog()
    {
        // Arrange
        Mock<IChatClient> chatClientMock = new Mock<IChatClient>(MockBehavior.Strict);
        Mock<IClaimQueryService> queryServiceMock = new Mock<IClaimQueryService>(MockBehavior.Strict);
        Mock<IRunbookSearchService> runbookSearchMock = new Mock<IRunbookSearchService>(MockBehavior.Strict);
        Mock<IAuditLogService> auditLogServiceMock = new Mock<IAuditLogService>(MockBehavior.Strict);

        ClaimDiagnosticTools diagnosticTools = new ClaimDiagnosticTools(
            queryServiceMock.Object,
            runbookSearchMock.Object);

        FixedTimeProvider timeProvider = new FixedTimeProvider(FixedUtcOffset);

        ClaimAssistantService sut = new ClaimAssistantService(
            chatClientMock.Object,
            diagnosticTools,
            auditLogServiceMock.Object,
            timeProvider);

        DiagnoseClaimRequestDto invalidRequest = new DiagnoseClaimRequestDto(WhitespaceQuestion);

        // Act & Assert
        ArgumentException exception = await Assert.ThrowsAsync<ArgumentException>(() =>
            sut.DiagnoseAsync(invalidRequest, CancellationToken.None));

        Assert.Equal(ExpectedRequestParamName, exception.ParamName);
    }

    private static bool MatchesExpectedMessages(IEnumerable<ChatMessage> messages)
    {
        List<ChatMessage> messageList = messages.ToList();
        if (messageList.Count != ExpectedMessageCount)
        {
            return false;
        }

        ChatMessage systemMessage = messageList[0];
        ChatMessage userMessage = messageList[1];

        return systemMessage.Role == ChatRole.System &&
               systemMessage.Text == ClaimAssistantService.SystemPrompt &&
               userMessage.Role == ChatRole.User &&
               userMessage.Text == ExpectedNormalizedQuestion;
    }

    private static bool MatchesExpectedChatOptions(ChatOptions? options)
    {
        if (options is null || options.Tools is null)
        {
            return false;
        }

        if (options.Temperature != ClaimAssistantService.DefaultTemperature ||
            options.Tools.Count != ExpectedToolCount)
        {
            return false;
        }

        AITool firstTool = options.Tools[0];
        AITool secondTool = options.Tools[1];
        AITool thirdTool = options.Tools[2];

        return firstTool is AIFunction firstFunction &&
               secondTool is AIFunction secondFunction &&
               thirdTool is AIFunction thirdFunction &&
               firstFunction.Name == ClaimAssistantService.GetClaimByNumberToolName &&
               secondFunction.Name == ClaimAssistantService.GetRecentFailedClaimsToolName &&
               thirdFunction.Name == ClaimAssistantService.SearchRunbooksToolName;
    }
}
