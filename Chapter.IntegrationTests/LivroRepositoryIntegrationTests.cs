using Chapter.WebApi.Contexts;
using Chapter.WebApi.Models;
using Chapter.WebApi.Repositories;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Chapter.IntegrationTests;

/// <summary>
/// Testes de integração entre LivroRepository, o Entity Framework (ChapterContext)
/// e um banco de dados real (SQLite em memória), sem passar pelo HTTP.
/// Diferente de um teste de unidade com Mock, aqui o SQL é gerado e executado de verdade.
/// </summary>
public class LivroRepositoryIntegrationTests : IDisposable
{
    private readonly SqliteConnection _conexao;
    private readonly DbContextOptions<ChapterContext> _opcoes;

    public LivroRepositoryIntegrationTests()
    {
        _conexao = new SqliteConnection("DataSource=:memory:");
        _conexao.Open();
        _opcoes = new DbContextOptionsBuilder<ChapterContext>().UseSqlite(_conexao).Options;

        using var contexto = new ChapterContext(_opcoes);
        contexto.Database.EnsureCreated();
        contexto.Livros.AddRange(
            new Livro { Id = 1, Titulo = "Dom Casmurro", QuantidadePaginas = 256, Disponivel = true },
            new Livro { Id = 2, Titulo = "O Cortiço", QuantidadePaginas = 312, Disponivel = true });
        contexto.SaveChanges();
    }

    // Cada operação usa um contexto novo, como acontece em cada requisição da API.
    private ChapterContext NovoContexto() => new(_opcoes);

    [Fact(DisplayName = "Repositório: Listar retorna os livros gravados no banco")]
    public void Listar_RetornaLivrosDoBanco()
    {
        using var contexto = NovoContexto();

        var livros = new LivroRepository(contexto).Listar();

        Assert.Equal(2, livros.Count);
    }

    [Fact(DisplayName = "Repositório: Cadastrar grava o livro e o banco gera o Id")]
    public void Cadastrar_GravaNoBanco()
    {
        var livro = new Livro { Titulo = "Vidas Secas", QuantidadePaginas = 176, Disponivel = true };

        using (var contexto = NovoContexto())
            new LivroRepository(contexto).Cadastrar(livro);

        Assert.True(livro.Id > 0);
        using var conferencia = NovoContexto();
        Assert.Equal("Vidas Secas", conferencia.Livros.Find(livro.Id)?.Titulo);
    }

    [Fact(DisplayName = "Repositório: BuscarPorId inexistente retorna null")]
    public void BuscarPorId_Inexistente_RetornaNull()
    {
        using var contexto = NovoContexto();

        Assert.Null(new LivroRepository(contexto).BuscarPorId(999));
    }

    [Fact(DisplayName = "Repositório: Atualizar altera os dados no banco")]
    public void Atualizar_Existente_AlteraNoBanco()
    {
        using (var contexto = NovoContexto())
            new LivroRepository(contexto).Atualizar(1, new Livro { Titulo = "Dom Casmurro (2ª ed.)", QuantidadePaginas = 260, Disponivel = false });

        using var conferencia = NovoContexto();
        var livro = conferencia.Livros.Find(1)!;
        Assert.Equal("Dom Casmurro (2ª ed.)", livro.Titulo);
        Assert.Equal(260, livro.QuantidadePaginas);
        Assert.False(livro.Disponivel);
    }

    [Fact(DisplayName = "Repositório: Atualizar id inexistente não lança exceção nem altera o banco")]
    public void Atualizar_Inexistente_NaoLancaExcecao()
    {
        using var contexto = NovoContexto();

        var erro = Record.Exception(() =>
            new LivroRepository(contexto).Atualizar(999, new Livro { Titulo = "X", QuantidadePaginas = 1 }));

        Assert.Null(erro);
        using var conferencia = NovoContexto();
        Assert.Equal(2, conferencia.Livros.Count());
    }

    [Fact(DisplayName = "Repositório: Deletar remove o livro do banco")]
    public void Deletar_Existente_RemoveDoBanco()
    {
        using (var contexto = NovoContexto())
            new LivroRepository(contexto).Deletar(2);

        using var conferencia = NovoContexto();
        Assert.Null(conferencia.Livros.Find(2));
        Assert.Equal(1, conferencia.Livros.Count());
    }

    [Fact(DisplayName = "Repositório: Deletar id inexistente não lança exceção")]
    public void Deletar_Inexistente_NaoLancaExcecao()
    {
        using var contexto = NovoContexto();

        var erro = Record.Exception(() => new LivroRepository(contexto).Deletar(999));

        Assert.Null(erro);
    }

    public void Dispose()
    {
        _conexao.Dispose();
        GC.SuppressFinalize(this);
    }
}
