using ClaimGuard.Application.DTOs;
using ClaimGuard.Application.Interfaces;
using ClaimGuard.Application.Tools;
using Microsoft.Extensions.AI;

namespace ClaimGuard.Application.Services;

public sealed class ClaimAssistantService : IClaimAssistantService
{
    public const string GetClaimByNumberToolName = ClaimDiagnosticTools.GetClaimByNumberToolName;
    public const string GetRecentFailedClaimsToolName = ClaimDiagnosticTools.GetRecentFailedClaimsToolName;
    public const string SearchRunbooksToolName = ClaimDiagnosticTools.SearchRunbooksToolName;
    public const string AssistantDiagnosisAuditAction = "AI_ASSISTANT_DIAGNOSIS";
    public const string AssistantAuditOperator = "support-analyst";
    public const string NoToolsInvokedLabel = "none";
    public const float DefaultTemperature = 0.1f;
    public const string EmptyResponseFallback = "No fue posible generar un diagnóstico técnico con los datos actuales.";

    public const string SystemPrompt =
        "Eres un Ingeniero de Soporte Técnico Nivel 2 de ClaimGuard AI, especialista en diagnóstico de reclamos y garantías empresariales. " +
        "FLUJO OBLIGATORIO DE TRABAJO: " +
        "1. Primero consulta SIEMPRE los datos reales del reclamo en SQL Server utilizando get_claim_by_number o get_recent_failed_claims. Nunca inventes números de reclamo, pólizas, clientes, IMEIs ni fechas; si el reclamo no existe en SQL Server, infórmalo explícitamente. " +
        "2. Segundo, según el código de error técnico (por ejemplo ERR_IMEI_MISMATCH, ERR_POLICY_EXPIRED, ERR_DUPLICATE_CLAIM, ERR_COVERAGE_EXCLUDED) o incidente detectado, invoca OBLIGATORIAMENTE search_runbooks para obtener el procedimiento operativo oficial vigente. " +
        "3. Tercero, entrega siempre tu respuesta en español estructurada con estas cuatro secciones exactas: " +
        "**Estado en Base de Datos**, **Causa Raíz**, **Pasos de Remediación** (citando explícitamente el archivo fuente del runbook consultado, p. ej. runbook-imei-validation.md) y **Nivel de Escalamiento**.";

    private readonly IChatClient _chatClient;
    private readonly ClaimDiagnosticTools _diagnosticTools;
    private readonly IAuditLogService _auditLogService;
    private readonly TimeProvider _timeProvider;

    public ClaimAssistantService(
        IChatClient chatClient,
        ClaimDiagnosticTools diagnosticTools,
        IAuditLogService auditLogService,
        TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(chatClient);
        ArgumentNullException.ThrowIfNull(diagnosticTools);
        ArgumentNullException.ThrowIfNull(auditLogService);
        ArgumentNullException.ThrowIfNull(timeProvider);

        _chatClient = chatClient;
        _diagnosticTools = diagnosticTools;
        _auditLogService = auditLogService;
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

        AIFunction searchRunbooksFunction = AIFunctionFactory.Create(
            _diagnosticTools.SearchRunbooksAsync,
            SearchRunbooksToolName);

        ChatOptions chatOptions = new ChatOptions
        {
            Temperature = DefaultTemperature,
            Tools = new List<AITool>
            {
                getClaimByNumberFunction,
                getRecentFailedClaimsFunction,
                searchRunbooksFunction
            }
        };

        ChatResponse response = await _chatClient.GetResponseAsync(messages, chatOptions, cancellationToken);

        string answer = string.IsNullOrWhiteSpace(response.Text)
            ? EmptyResponseFallback
            : response.Text.Trim();

        string invokedToolsSummary = BuildInvokedToolsSummary(response);

        CreateAuditLogRequestDto auditRequest = new CreateAuditLogRequestDto(
            _diagnosticTools.LastConsultedClaimId,
            AssistantDiagnosisAuditAction,
            AssistantAuditOperator,
            $"Question: {normalizedQuestion} | Tools: {invokedToolsSummary} | Answer: {answer}");

        await _auditLogService.RecordAsync(auditRequest, cancellationToken);

        DateTime timestampUtc = _timeProvider.GetUtcNow().UtcDateTime;

        return new DiagnoseClaimResponseDto(answer, timestampUtc);
    }

    private string BuildInvokedToolsSummary(ChatResponse response)
    {
        List<string> collectedTools = new List<string>();

        foreach (string executedTool in _diagnosticTools.GetInvokedTools())
        {
            if (!collectedTools.Contains(executedTool))
            {
                collectedTools.Add(executedTool);
            }
        }

        foreach (ChatMessage message in response.Messages)
        {
            foreach (AIContent contentItem in message.Contents)
            {
                if (contentItem is FunctionCallContent functionCall &&
                    !string.IsNullOrWhiteSpace(functionCall.Name) &&
                    !collectedTools.Contains(functionCall.Name))
                {
                    collectedTools.Add(functionCall.Name);
                }
            }
        }

        if (collectedTools.Count == 0)
        {
            return NoToolsInvokedLabel;
        }

        return string.Join(", ", collectedTools);
    }
}
