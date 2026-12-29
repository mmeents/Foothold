using Foothold.Core.Constants;
using Foothold.Core.Entities;
using Foothold.Core.Enums;
using Foothold.Core.Extensions;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace Foothold.Core.Service {

  /// <summary>
  /// LM Studio's own REST API, at the gateway's UrlBase. It runs the tools itself, so footholdmcp has to be in its
  /// mcp.json.
  /// </summary>
  public sealed class LmStudioGateway(ICryptoService crypto) : IGatewayService {
    private const double Temperature = 0.76;
    private static readonly TimeSpan ListLimit = TimeSpan.FromSeconds(15);
    private static readonly HttpClient Http = new() { Timeout = Timeout.InfiniteTimeSpan };     // a chat takes as long as it takes

    public AItemType GatewayType => AItemType.PresenceLmStudioGatewayModel;
    public bool IsLive => true;

    public async Task<List<GatewayModel>> GetModelsAsync(Item gateway, CancellationToken cancellationToken) =>
      ParseModels(await Send(gateway, HttpMethod.Get, "models", null, ListLimit, cancellationToken));

    public async Task<string> ChatAsync(Item gateway, Item model, string prompt, CancellationToken cancellationToken) =>
      ParseAnswer(await Send(gateway, HttpMethod.Post, "chat",
        ChatBody(model.Prop(Cx.ItModelKey), model.PropInt(Cx.ItContextLength), prompt), null, cancellationToken));

    private async Task<string> Send(Item gateway, HttpMethod method, string path, string? json, TimeSpan? limit, CancellationToken cancellationToken) {
      var url = gateway.Prop(Cx.ItUrlBase).Trim();
      if (!url.IsValidBrowserUrl())
        throw new InvalidOperationException($"Set the gateway's {Cx.ItUrlBase} first, for example http://localhost:1234.");

      using var request = new HttpRequestMessage(method, $"{url.TrimEnd('/')}/api/v1/{path}");
      if (json != null) request.Content = new StringContent(json, Encoding.UTF8, "application/json");
      var token = gateway.Prop(Cx.ItApiToken);                  // LM Studio only asks for one when that is turned on
      if (token.Length > 0) request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", crypto.Decrypt(token));

      using var timer = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
      if (limit is { } time) timer.CancelAfter(time);
      try {
        using var response = await Http.SendAsync(request, timer.Token);
        var body = await response.Content.ReadAsStringAsync(timer.Token);
        if (!response.IsSuccessStatusCode)
          throw new InvalidOperationException($"LM Studio at {url} answered {(int)response.StatusCode} {response.ReasonPhrase}. {body.Clip(500)}".Trim());
        return body;
      } catch (HttpRequestException ex) {
        throw new InvalidOperationException($"LM Studio at {url} can't be reached: {ex.Message}", ex);
      } catch (OperationCanceledException ex) when (!cancellationToken.IsCancellationRequested) {
        throw new InvalidOperationException($"LM Studio at {url} didn't answer in time.", ex);
      }
    }

    /// <param name="contextLength">0 leaves it to LM Studio.</param>
    public static string ChatBody(string modelKey, int contextLength, string prompt) {
      var body = new Dictionary<string, object> {
        ["model"] = modelKey,
        ["input"] = prompt,
        ["temperature"] = Temperature,
        ["integrations"] = Cx.availableToolsList.Select(id => new { type = "plugin", id }).ToArray()
      };
      if (contextLength > 0) body["context_length"] = contextLength;
      return JsonSerializer.Serialize(body);
    }

    /// <summary>What the model said, without its reasoning and tool calls.</summary>
    public static string ParseAnswer(string json) {
      using var answer = JsonDocument.Parse(json);
      var messages = answer.RootElement.GetProperty("output").EnumerateArray()
        .Where(o => Text(o, "type") == "message").Select(o => Text(o, "content") ?? "");
      return string.Join(Environment.NewLine, messages).Trim();
    }

    /// <summary>The language models in an answer. It lists embedding models as well.</summary>
    public static List<GatewayModel> ParseModels(string json) {
      using var answer = JsonDocument.Parse(json);
      var models = new List<GatewayModel>();
      foreach (var model in answer.RootElement.GetProperty("models").EnumerateArray()) {
        if (Text(model, "type") != "llm" || Text(model, "key") is not { Length: > 0 } key) continue;
        var name = Text(model, "display_name");
        models.Add(new GatewayModel(key, string.IsNullOrWhiteSpace(name) ? key : name, JsonFormatExts.ToPretty(model.GetRawText())));
      }
      return models;
    }

    private static string? Text(JsonElement item, string name) =>
      item.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;
  }
}
