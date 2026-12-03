using System.Net;

namespace Chapter.IntegrationTests;

/// <summary>Testes da configuração geral da API (inicialização e documentação Swagger).</summary>
public class ConfiguracaoApiTests : ApiTestBase
{
    [Fact(DisplayName = "Swagger: /swagger/v1/swagger.json é gerado com os endpoints da API")]
    public async Task Swagger_DocumentoGeradoComEndpoints()
    {
        var resposta = await Client.GetAsync("/swagger/v1/swagger.json");

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        string documento = await resposta.Content.ReadAsStringAsync();
        Assert.Contains("/api/Livros", documento);
        Assert.Contains("/api/Login", documento);
    }

    [Fact(DisplayName = "Rota inexistente retorna 404")]
    public async Task RotaInexistente_Retorna404()
    {
        var resposta = await Client.GetAsync("/api/nao-existe");

        Assert.Equal(HttpStatusCode.NotFound, resposta.StatusCode);
    }
}
