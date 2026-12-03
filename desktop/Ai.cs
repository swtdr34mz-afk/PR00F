using System.Net.Http.Headers;
using System.Text;
using System.Text.Json.Nodes;

namespace Pr00f;

public static class Ai
{
    static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(60) };

    const string SystemPrompt = "Du bist ein strenger, aber fairer Prüfer in einer Sperr-App. " +
        "Jemand muss eine Aufgabe erledigen, bevor er seinen PC benutzen darf, und schickt dazu ein frisch mit dem Handy aufgenommenes Beweisfoto. " +
        "Prüfe, ob das Foto glaubhaft zeigt, dass die Aufgabe vollständig erledigt ist. " +
        "Lehne ab: Fotos von Bildschirmen oder ausgedruckten Bildern, unscharfe oder unpassende Fotos und Fotos, die nur zeigen, dass die Aufgabe angefangen wurde. " +
        "Antworte nur als JSON: {\"erledigt\": true oder false, \"grund\": \"ein kurzer, freundlicher Satz auf Deutsch\"}";

    public static async Task<(bool ok, string reason)> Check(string key, string model, string task, byte[] jpeg)
    {
        var body = new JsonObject
        {
            ["model"] = model,
            ["response_format"] = new JsonObject { ["type"] = "json_object" },
            ["messages"] = new JsonArray(
                new JsonObject { ["role"] = "system", ["content"] = SystemPrompt },
                new JsonObject
                {
                    ["role"] = "user",
                    ["content"] = new JsonArray(
                        new JsonObject { ["type"] = "text", ["text"] = "Aufgabe: " + task },
                        new JsonObject
                        {
                            ["type"] = "image_url",
                            ["image_url"] = new JsonObject { ["url"] = "data:image/jpeg;base64," + Convert.ToBase64String(jpeg) }
                        })
                })
        };
        using var req = new HttpRequestMessage(HttpMethod.Post, "https://api.openai.com/v1/chat/completions")
        {
            Content = new StringContent(body.ToJsonString(), Encoding.UTF8, "application/json")
        };
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", key);
        using var res = await Http.SendAsync(req);
        var txt = await res.Content.ReadAsStringAsync();
        if (!res.IsSuccessStatusCode)
        {
            string msg;
            try { msg = JsonNode.Parse(txt)?["error"]?["message"]?.ToString() ?? txt; } catch { msg = txt; }
            return (false, $"KI-Fehler ({(int)res.StatusCode}): {msg}");
        }
        var content = JsonNode.Parse(txt)?["choices"]?[0]?["message"]?["content"]?.ToString() ?? "{}";
        var r = JsonNode.Parse(content);
        bool ok = r?["erledigt"]?.ToString().Trim().ToLowerInvariant() == "true";
        return (ok, r?["grund"]?.ToString() ?? "");
    }
}
