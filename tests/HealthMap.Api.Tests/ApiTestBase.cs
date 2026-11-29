using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace HealthMap.Api.Tests;

/// <summary>
/// Base para os testes de integração: cria uma API isolada com banco SQLite
/// temporário para cada teste e oferece helpers de autenticação.
/// </summary>
public abstract class ApiTestBase : IDisposable
{
    protected readonly TestApiFactory Factory;
    protected readonly HttpClient Client;

    protected ApiTestBase()
    {
        Factory = new TestApiFactory();
        Client = Factory.CreateClient();
    }

    public void Dispose()
    {
        Client.Dispose();
        Factory.Dispose();
    }

    /// <summary>Retorna uma data futura garantidamente em uma segunda-feira (dia com disponibilidade no seed).</summary>
    protected static DateTime ProximaSegunda(int hora)
    {
        var hoje = DateTime.Today;
        var dias = ((int)DayOfWeek.Monday - (int)hoje.DayOfWeek + 7) % 7;
        if (dias == 0) dias = 7;
        return hoje.AddDays(dias).AddHours(hora);
    }

    /// <summary>Faz login e devolve o token Bearer da sessão.</summary>
    protected async Task<string> LoginAsync(string email, string senha)
    {
        var response = await Client.PostAsJsonAsync("/api/auth/login", new { email, senha });
        response.EnsureSuccessStatusCode();
        var json = await ReadJsonAsync(response);
        return json.GetProperty("token").GetString()!;
    }

    protected async Task<HttpResponseMessage> PostJsonAsync(string url, object body, string? token = null)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, url)
        {
            Content = JsonContent.Create(body),
        };
        if (token is not null) request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return await Client.SendAsync(request);
    }

    protected async Task<HttpResponseMessage> PutJsonAsync(string url, object body, string? token = null)
    {
        using var request = new HttpRequestMessage(HttpMethod.Put, url)
        {
            Content = JsonContent.Create(body),
        };
        if (token is not null) request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return await Client.SendAsync(request);
    }

    protected async Task<HttpResponseMessage> GetAsync(string url, string? token = null)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        if (token is not null) request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return await Client.SendAsync(request);
    }

    protected async Task<HttpResponseMessage> PostAsync(string url, string? token = null)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, url);
        if (token is not null) request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return await Client.SendAsync(request);
    }

    protected static async Task<JsonElement> ReadJsonAsync(HttpResponseMessage response)
    {
        var content = await response.Content.ReadAsStringAsync();
        using var document = JsonDocument.Parse(string.IsNullOrWhiteSpace(content) ? "{}" : content);
        return document.RootElement.Clone();
    }

    protected static async Task<string> ReadErrorAsync(HttpResponseMessage response)
    {
        var json = await ReadJsonAsync(response);
        return json.TryGetProperty("error", out var error) ? error.GetString() ?? string.Empty : string.Empty;
    }

    protected static async Task<string> ReadMessageAsync(HttpResponseMessage response)
    {
        var json = await ReadJsonAsync(response);
        return json.TryGetProperty("message", out var message) ? message.GetString() ?? string.Empty : string.Empty;
    }
}
