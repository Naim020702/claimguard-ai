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
    private static readonly DateTimeOffset FixedUtcOffset = new DateTimeOffset(2026, 12, 1, 15, 45, 0, TimeSpan.Zero);
    private static readonly DateTime ExpectedTimestampUtc = new DateTime(2026, 12, 1, 15, 45, 0, DateTimeKind.Utc);

    private const string InputQuestionWithPadding = "  ¿Por qué falló el reclamo CLM-2026-0002?  ";
    private const string ExpectedNormalizedQuestion = "¿Por qué falló el reclamo CLM-2026-0002?";
    private const string ExpectedModelAnswer = "El reclamo CLM-2026-0002 se encuentra en estado ErrorValidation por el código ERR_IMEI_MISMATCH: el IMEI reportado (358901234567999) no coincide con el registrado en la póliza POL-2026-1002 (358901234567891).";
    private const string WhitespaceQuestion = "    ";
    private const string ExpectedRequestParamName = "request";
    private const int ExpectedMessageCount = 2;
    private const int ExpectedToolCount = 2;

    [Fact]
    public async Task DiagnoseAsync_WhenQuestionIsValid_BuildsExactConversationAndToolsAndDelegatesToChatClient()
    {
        // Arrange
        Mock<IChatClient> chatClientMock = new Mock<IChatClient>(MockBehavior.Strict);
        Mock<IClaimQueryService> queryServiceMock = new Mock<IClaimQueryService>(MockBehavior.Strict);
        ClaimDiagnosticTools diagnosticTools = new ClaimDiagnosticTools(queryServiceMock.Object);
        FixedTimeProvider timeProvider = new FixedTimeProvider(FixedUtcOffset);

        ChatMessage assistantMessage = new ChatMessage(ChatRole.Assistant, ExpectedModelAnswer);
        ChatResponse expectedChatResponse = new ChatResponse(assistantMessage);

        chatClientMock
            .Setup(client => client.GetResponseAsync(
                It.Is<IEnumerable<ChatMessage>>(messages => MatchesExpectedMessages(messages)),
                It.Is<ChatOptions?>(options => MatchesExpectedChatOptions(options)),
                CancellationToken.None))
            .ReturnsAsync(expectedChatResponse);

        ClaimAssistantService sut = new ClaimAssistantService(
            chatClientMock.Object,
            diagnosticTools,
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
    }

    [Fact]
    public async Task DiagnoseAsync_WhenQuestionIsWhitespace_ThrowsArgumentException()
    {
        // Arrange
        Mock<IChatClient> chatClientMock = new Mock<IChatClient>(MockBehavior.Strict);
        Mock<IClaimQueryService> queryServiceMock = new Mock<IClaimQueryService>(MockBehavior.Strict);
        ClaimDiagnosticTools diagnosticTools = new ClaimDiagnosticTools(queryServiceMock.Object);
        FixedTimeProvider timeProvider = new FixedTimeProvider(FixedUtcOffset);

        ClaimAssistantService sut = new ClaimAssistantService(
            chatClientMock.Object,
            diagnosticTools,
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

        return firstTool is AIFunction firstFunction &&
               secondTool is AIFunction secondFunction &&
               firstFunction.Name == ClaimAssistantService.GetClaimByNumberToolName &&
               secondFunction.Name == ClaimAssistantService.GetRecentFailedClaimsToolName;
    }
}
