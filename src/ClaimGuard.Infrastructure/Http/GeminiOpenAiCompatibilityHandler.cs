using System.Collections.Concurrent;
using System.Text;
using System.Text.Json.Nodes;

namespace ClaimGuard.Infrastructure.Http;

public sealed class GeminiOpenAiCompatibilityHandler : DelegatingHandler
{
    private const int MaxCachedSignatures = 500;

    private readonly ConcurrentDictionary<string, string> _thoughtSignaturesByToolCallId =
        new ConcurrentDictionary<string, string>(StringComparer.Ordinal);

    public GeminiOpenAiCompatibilityHandler()
        : base(new HttpClientHandler())
    {
    }

    public GeminiOpenAiCompatibilityHandler(HttpMessageHandler innerHandler)
        : base(innerHandler)
    {
    }

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        if (request.Content is not null)
        {
            string requestBody = await request.Content.ReadAsStringAsync(cancellationToken);
            string patchedRequestBody = InjectCachedThoughtSignatures(requestBody);

            if (!string.Equals(requestBody, patchedRequestBody, StringComparison.Ordinal))
            {
                request.Content = new StringContent(patchedRequestBody, Encoding.UTF8, "application/json");
            }
        }

        HttpResponseMessage response = await base.SendAsync(request, cancellationToken);

        if (response.IsSuccessStatusCode && response.Content is not null)
        {
            string responseBody = await response.Content.ReadAsStringAsync(cancellationToken);
            CaptureThoughtSignatures(responseBody);
            response.Content = new StringContent(responseBody, Encoding.UTF8, "application/json");
        }

        return response;
    }

    public string InjectCachedThoughtSignatures(string requestJson)
    {
        if (string.IsNullOrWhiteSpace(requestJson) || _thoughtSignaturesByToolCallId.IsEmpty)
        {
            return requestJson;
        }

        JsonNode? rootNode = JsonNode.Parse(requestJson);
        if (rootNode is not JsonObject rootObject)
        {
            return requestJson;
        }

        JsonNode? messagesNode = rootObject["messages"];
        if (messagesNode is not JsonArray messagesArray)
        {
            return requestJson;
        }

        bool modified = false;

        foreach (JsonNode? messageNode in messagesArray)
        {
            if (messageNode is not JsonObject messageObject)
            {
                continue;
            }

            JsonNode? toolCallsNode = messageObject["tool_calls"];
            if (toolCallsNode is not JsonArray toolCallsArray)
            {
                continue;
            }

            foreach (JsonNode? toolCallNode in toolCallsArray)
            {
                if (toolCallNode is not JsonObject toolCallObject)
                {
                    continue;
                }

                string? toolCallId = toolCallObject["id"]?.GetValue<string>();
                if (string.IsNullOrWhiteSpace(toolCallId))
                {
                    continue;
                }

                if (toolCallObject.ContainsKey("extra_content"))
                {
                    continue;
                }

                if (_thoughtSignaturesByToolCallId.TryGetValue(toolCallId, out string? extraContentJson))
                {
                    JsonNode? extraContentNode = JsonNode.Parse(extraContentJson);
                    if (extraContentNode is not null)
                    {
                        toolCallObject["extra_content"] = extraContentNode;
                        modified = true;
                    }
                }
            }
        }

        return modified ? rootObject.ToJsonString() : requestJson;
    }

    public void CaptureThoughtSignatures(string responseJson)
    {
        if (string.IsNullOrWhiteSpace(responseJson))
        {
            return;
        }

        JsonNode? rootNode = JsonNode.Parse(responseJson);
        if (rootNode is not JsonObject rootObject)
        {
            return;
        }

        JsonNode? choicesNode = rootObject["choices"];
        if (choicesNode is not JsonArray choicesArray)
        {
            return;
        }

        if (_thoughtSignaturesByToolCallId.Count >= MaxCachedSignatures)
        {
            _thoughtSignaturesByToolCallId.Clear();
        }

        foreach (JsonNode? choiceNode in choicesArray)
        {
            if (choiceNode is not JsonObject choiceObject)
            {
                continue;
            }

            JsonObject? messageObject = choiceObject["message"] as JsonObject;
            JsonArray? toolCallsArray = messageObject?["tool_calls"] as JsonArray;
            if (toolCallsArray is null)
            {
                continue;
            }

            foreach (JsonNode? toolCallNode in toolCallsArray)
            {
                if (toolCallNode is not JsonObject toolCallObject)
                {
                    continue;
                }

                string? toolCallId = toolCallObject["id"]?.GetValue<string>();
                JsonNode? extraContentNode = toolCallObject["extra_content"];

                if (!string.IsNullOrWhiteSpace(toolCallId) && extraContentNode is not null)
                {
                    _thoughtSignaturesByToolCallId[toolCallId] = extraContentNode.ToJsonString();
                }
            }
        }
    }
}
