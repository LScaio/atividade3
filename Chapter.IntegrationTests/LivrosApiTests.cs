using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Chapter.WebApi.Models;

namespace Chapter.IntegrationTests;

/// <summary>
/// Testes de integração dos endpoints /api/livros.
/// Cada teste faz uma requisição HTTP real à API (TestServer) e confere
/// o status, o corpo da resposta e o que ficou gravado no banco.
/// </summary>
public class LivrosApiTests : ApiTestBase
{
    // ---------------------------------------------------------------- GET

    [Fact(DisplayName = "GET /api/livros retorna 200 e a lista de livros do banco")]
    public async Task Listar_Retorna200ComOsLivrosDoBanco()
    {
        // Act
        var resposta = await Client.GetAsync("/api/livros");

        // Assert
        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        Assert.Equal("application/json", resposta.Content.Headers.ContentType?.MediaType);

        var livros = await resposta.Content.ReadFromJsonAsync<List<Livro>>();
        Assert.NotNull(livros);
        Assert.Equal(3, livros.Count);
        Assert.Contains(livros, l => l.Titulo == "Dom Casmurro");
    }

    [Fact(DisplayName = "GET /api/livros/1 retorna 200 e o livro")]
    public async Task BuscarPorId_Existente_Retorna200ComOLivro()
    {
        var resposta = await Client.GetAsync("/api/livros/1");

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        var livro = await resposta.Content.ReadFromJsonAsync<Livro>();
        Assert.NotNull(livro);
        Assert.Equal("Dom Casmurro", livro.Titulo);
        Assert.Equal(256, livro.QuantidadePaginas);
        Assert.True(livro.Disponivel);
    }

    [Fact(DisplayName = "GET /api/livros/999 (inexistente) retorna 404")]
    public async Task BuscarPorId_Inexistente_Retorna404()
    {
        var resposta = await Client.GetAsync("/api/livros/999");

        Assert.Equal(HttpStatusCode.NotFound, resposta.StatusCode);
    }

    // --------------------------------------------------------------- POST

    [Fact(DisplayName = "POST /api/livros retorna 201 e grava o livro no banco")]
    public async Task Cadastrar_Retorna201EGravaNoBanco()
    {
        var novo = new Livro { Titulo = "A Hora da Estrela", QuantidadePaginas = 88, Disponivel = true };

        var resposta = await Client.PostAsJsonAsync("/api/livros", novo);

        Assert.Equal(HttpStatusCode.Created, resposta.StatusCode);

        var gravado = Factory.ConsultarBanco(db => db.Livros.SingleOrDefault(l => l.Titulo == "A Hora da Estrela"));
        Assert.NotNull(gravado);
        Assert.Equal(88, gravado.QuantidadePaginas);
        Assert.Equal(4, Factory.ConsultarBanco(db => db.Livros.Count()));
    }

    // ---------------------------------------------------------------- PUT

    [Fact(DisplayName = "PUT /api/livros/2 retorna 204 e altera o livro no banco")]
    public async Task Atualizar_Existente_Retorna204EAlteraNoBanco()
    {
        var alterado = new Livro { Titulo = "O Cortiço (edição revisada)", QuantidadePaginas = 320, Disponivel = false };

        var resposta = await Client.PutAsJsonAsync("/api/livros/2", alterado);

        Assert.Equal(HttpStatusCode.NoContent, resposta.StatusCode);

        var noBanco = Factory.ConsultarBanco(db => db.Livros.Find(2));
        Assert.NotNull(noBanco);
        Assert.Equal("O Cortiço (edição revisada)", noBanco.Titulo);
        Assert.Equal(320, noBanco.QuantidadePaginas);
        Assert.False(noBanco.Disponivel);
    }

    [Fact(DisplayName = "PUT /api/livros/999 (inexistente) retorna 404")]
    public async Task Atualizar_Inexistente_Retorna404()
    {
        var livro = new Livro { Titulo = "Não existe", QuantidadePaginas = 10, Disponivel = true };

        var resposta = await Client.PutAsJsonAsync("/api/livros/999", livro);

        Assert.Equal(HttpStatusCode.NotFound, resposta.StatusCode);
        Assert.Equal(3, Factory.ConsultarBanco(db => db.Livros.Count()));
    }

    // ------------------------------------------------------------- DELETE

    [Fact(DisplayName = "DELETE /api/livros/1 sem token retorna 401 e não apaga")]
    public async Task Deletar_SemToken_Retorna401()
    {
        var resposta = await Client.DeleteAsync("/api/livros/1");

        Assert.Equal(HttpStatusCode.Unauthorized, resposta.StatusCode);
        Assert.NotNull(Factory.ConsultarBanco(db => db.Livros.Find(1)));
    }

    [Fact(DisplayName = "DELETE /api/livros/1 com token falso retorna 401 e não apaga")]
    public async Task Deletar_ComTokenInvalido_Retorna401()
    {
        Client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", "token.falso.invalido");

        var resposta = await Client.DeleteAsync("/api/livros/1");

        Assert.Equal(HttpStatusCode.Unauthorized, resposta.StatusCode);
        Assert.NotNull(Factory.ConsultarBanco(db => db.Livros.Find(1)));
    }

    [Fact(DisplayName = "DELETE /api/livros/1 com token válido retorna 204 e apaga do banco")]
    public async Task Deletar_ComToken_Retorna204ERemoveDoBanco()
    {
        await AutenticarAsync();

        var resposta = await Client.DeleteAsync("/api/livros/1");

        Assert.Equal(HttpStatusCode.NoContent, resposta.StatusCode);
        Assert.Null(Factory.ConsultarBanco(db => db.Livros.Find(1)));
        Assert.Equal(HttpStatusCode.NotFound, (await Client.GetAsync("/api/livros/1")).StatusCode);
    }

    [Fact(DisplayName = "DELETE /api/livros/999 (inexistente) com token retorna 404")]
    public async Task Deletar_Inexistente_ComToken_Retorna404()
    {
        await AutenticarAsync();

        var resposta = await Client.DeleteAsync("/api/livros/999");

        Assert.Equal(HttpStatusCode.NotFound, resposta.StatusCode);
        Assert.Equal(3, Factory.ConsultarBanco(db => db.Livros.Count()));
    }
}
