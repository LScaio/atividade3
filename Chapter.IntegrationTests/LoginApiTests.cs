using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Chapter.IntegrationTests;

/// <summary>Testes de integração do endpoint POST /api/login (autenticação JWT).</summary>
public class LoginApiTests : ApiTestBase
{
    [Fact(DisplayName = "POST /api/login com e-mail e senha corretos retorna 200 e um token JWT")]
    public async Task Login_CredenciaisValidas_Retorna200ComToken()
    {
        var resposta = await Client.PostAsJsonAsync("/api/login", new
        {
            email = ChapterApiFactory.EmailUsuario,
            senha = ChapterApiFactory.SenhaUsuario
        });

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);

        using var json = JsonDocument.Parse(await resposta.Content.ReadAsStringAsync());
        string? token = json.RootElement.GetProperty("token").GetString();
        Assert.False(string.IsNullOrWhiteSpace(token));

        // O token deve ser um JWT válido, com o e-mail do usuário e emitido pela API.
        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(token);
        Assert.Equal("chapter.webapi", jwt.Issuer);
        Assert.Contains(jwt.Claims, c => c.Type == JwtRegisteredClaimNames.Email && c.Value == ChapterApiFactory.EmailUsuario);
        Assert.True(jwt.ValidTo > DateTime.UtcNow);
    }

    [Fact(DisplayName = "POST /api/login com senha errada retorna 404 com mensagem")]
    public async Task Login_SenhaIncorreta_Retorna404()
    {
        var resposta = await Client.PostAsJsonAsync("/api/login", new
        {
            email = ChapterApiFactory.EmailUsuario,
            senha = "senha-errada"
        });

        Assert.Equal(HttpStatusCode.NotFound, resposta.StatusCode);
        Assert.Contains("E-mail ou senha inválidos!", await resposta.Content.ReadAsStringAsync());
    }

    [Fact(DisplayName = "POST /api/login com e-mail não cadastrado retorna 404")]
    public async Task Login_EmailNaoCadastrado_Retorna404()
    {
        var resposta = await Client.PostAsJsonAsync("/api/login", new
        {
            email = "ninguem@chapter.com",
            senha = ChapterApiFactory.SenhaUsuario
        });

        Assert.Equal(HttpStatusCode.NotFound, resposta.StatusCode);
    }
}
