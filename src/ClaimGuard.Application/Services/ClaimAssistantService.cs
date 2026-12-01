using ClaimGuard.Application.DTOs;
using ClaimGuard.Application.Interfaces;
using ClaimGuard.Application.Tools;
using Microsoft.Extensions.AI;

namespace ClaimGuard.Application.Services;

public sealed class ClaimAssistantService : IClaimAssistantService
{
    public const string GetClaimByNumberToolName = "get_claim_by_number";
    public const string GetRecentFailedClaimsToolName = "get_recent_failed_claims";
    public const float DefaultTemperature = 0.1f;
    public const string EmptyResponseFallback = "No fue posible generar un diagnóstico técnico con los datos actuales.";

    public const string SystemPrompt =
        "Eres un Ingeniero de Soporte Técnico Nivel 2 de ClaimGuard AI, especialista en diagnóstico de reclamos y garantías empresariales. " +
        "REGLAS ESTRICTAS DE OPERACIÓN: " +
        "1. Debes basar tus respuestas EXCLUSIVAMENTE en los datos reales devueltos por las herramientas conectadas a SQL Server (get_claim_by_number y get_recent_failed_claims). " +
        "2. Está terminantemente prohibido inventar, suponer o extrapolar números de reclamo, pólizas, nombres de clientes, IMEIs, fechas o códigos de error. Si la herramienta indica que el reclamo no existe, infórmalo de manera explícita. " +
        "3. Explica con precisión y claridad técnica qué ocurrió con el reclamo consultado: estado actual, póliza vinculada, comparación de datos (como IMEI registrado vs reportado o vigencia) y el significado operativo del código de error reportado.";

    private readonly IChatClient _chatClient;
    private readonly ClaimDiagnosticTools _diagnosticTools;
    private readonly TimeProvider _timeProvider;

    public ClaimAssistantService(
        IChatClient chatClient,
        ClaimDiagnosticTools diagnosticTools,
        TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(chatClient);
        ArgumentNullException.ThrowIfNull(diagnosticTools);
        ArgumentNullException.ThrowIfNull(timeProvider);

        _chatClient = chatClient;
        _diagnosticTools = diagnosticTools;
        _timeProvider = timeProvider;
    }

    public async Task<DiagnoseClaimResponseDto> DiagnoseAsync(
        DiagnoseClaimRequestDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (string.IsNullOrWhiteSpace(request.Question))
        {
            throw new ArgumentException("The diagnostic question cannot be null or whitespace.", nameof(request));
        }

        string normalizedQuestion = request.Question.Trim();

        List<ChatMessage> messages = new List<ChatMessage>
        {
            new ChatMessage(ChatRole.System, SystemPrompt),
            new ChatMessage(ChatRole.User, normalizedQuestion)
        };

        AIFunction getClaimByNumberFunction = AIFunctionFactory.Create(
            _diagnosticTools.GetClaimByNumberAsync,
            GetClaimByNumberToolName);

        AIFunction getRecentFailedClaimsFunction = AIFunctionFactory.Create(
            _diagnosticTools.GetRecentFailedClaimsAsync,
            GetRecentFailedClaimsToolName);

        ChatOptions chatOptions = new ChatOptions
        {
            Temperature = DefaultTemperature,
            Tools = new List<AITool>
            {
                getClaimByNumberFunction,
                getRecentFailedClaimsFunction
            }
        };

        ChatResponse response = await _chatClient.GetResponseAsync(messages, chatOptions, cancellationToken);

        string answer = string.IsNullOrWhiteSpace(response.Text)
            ? EmptyResponseFallback
            : response.Text.Trim();

        DateTime timestampUtc = _timeProvider.GetUtcNow().UtcDateTime;

        return new DiagnoseClaimResponseDto(answer, timestampUtc);
    }
}
