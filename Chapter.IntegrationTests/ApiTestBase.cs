using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace Chapter.IntegrationTests;

/// <summary>
/// Base dos testes que chamam a API por HTTP.
/// O xUnit cria uma instância nova da classe de teste para CADA teste,
/// então cada teste recebe uma API e um banco novos (isolamento).
/// </summary>
public abstract class ApiTestBase : IDisposable
{
    protected readonly ChapterApiFactory Factory;
    protected readonly HttpClient Client;

    protected ApiTestBase()
    {
        Factory = new ChapterApiFactory();
        Factory.PrepararBanco();
        Client = Factory.CreateClient();
    }

    /// <summary>Faz login na API e devolve o token JWT.</summary>
    protected async Task<string> ObterTokenAsync()
    {
        var resposta = await Client.PostAsJsonAsync("/api/login", new
        {
            email = ChapterApiFactory.EmailUsuario,
            senha = ChapterApiFactory.SenhaUsuario
        });

        Assert.True(resposta.IsSuccessStatusCode,
            $"O login deveria funcionar, mas a API respondeu {(int)resposta.StatusCode} ({resposta.StatusCode}).");

        using var json = JsonDocument.Parse(await resposta.Content.ReadAsStringAsync());
        return json.RootElement.GetProperty("token").GetString()!;
    }

    /// <summary>Envia o token no cabeçalho Authorization: Bearer.</summary>
    protected async Task AutenticarAsync()
    {
        Client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", await ObterTokenAsync());
    }

    public void Dispose()
    {
        Client.Dispose();
        Factory.Dispose();
        GC.SuppressFinalize(this);
    }
}
