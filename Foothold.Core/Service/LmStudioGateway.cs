using Foothold.Core.Constants;
using Foothold.Core.Entities;
using Foothold.Core.Enums;
using Foothold.Core.Extensions;
using System.Net.Http.Headers;
using System.Text.Json;

namespace Foothold.Core.Service {

  /// <summary>LM Studio's own REST API, at the gateway's UrlBase.</summary>
  public sealed class LmStudioGateway(ICryptoService crypto) : IGatewayService {
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(15) };     // listing only: a chat takes longer

    public AItemType GatewayType => AItemType.PresenceLmStudioGatewayModel;
    public bool IsLive => true;

    public async Task<List<GatewayModel>> GetModelsAsync(Item gateway, CancellationToken cancellationToken) {
      var url = gateway.Prop(Cx.ItUrlBase).Trim();
      if (!url.IsValidBrowserUrl())
        throw new InvalidOperationException($"Set the gateway's {Cx.ItUrlBase} first, for example http://localhost:1234.");

      using var request = new HttpRequestMessage(HttpMethod.Get, url.TrimEnd('/') + "/api/v1/models");
      var token = gateway.Prop(Cx.ItApiToken);                  // LM Studio only asks for one when that is turned on
      if (token.Length > 0) request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", crypto.Decrypt(token));
      try {
        using var response = await Http.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
          throw new InvalidOperationException($"LM Studio at {url} answered {(int)response.StatusCode} {response.ReasonPhrase}.");
        return ParseModels(await response.Content.ReadAsStringAsync(cancellationToken));
      } catch (HttpRequestException ex) {
        throw new InvalidOperationException($"LM Studio at {url} can't be reached: {ex.Message}", ex);
      } catch (TaskCanceledException ex) when (!cancellationToken.IsCancellationRequested) {
        throw new InvalidOperationException($"LM Studio at {url} didn't answer in time.", ex);
      }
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

    private static string? Text(JsonElement model, string name) =>
      model.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;
  }
}
