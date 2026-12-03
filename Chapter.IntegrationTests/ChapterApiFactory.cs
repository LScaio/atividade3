using Chapter.WebApi;
using Chapter.WebApi.Contexts;
using Chapter.WebApi.Models;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Chapter.IntegrationTests;

/// <summary>
/// Sobe a API Chapter inteira em memória (TestServer), com o pipeline real:
/// rotas, controllers, autenticação JWT, injeção de dependência e Entity Framework.
///
/// A única troca é o banco: no lugar do SQL Server da máquina do autor, usa um
/// banco SQLite em memória, criado do zero para cada teste. Assim os testes rodam
/// em qualquer computador e um teste não interfere no outro.
/// </summary>
public class ChapterApiFactory : WebApplicationFactory<Program>
{
    public const string EmailUsuario = "admin@chapter.com";
    public const string SenhaUsuario = "123456";

    // O banco SQLite em memória existe enquanto a conexão estiver aberta.
    private readonly SqliteConnection _conexao = new("DataSource=:memory:");

    public ChapterApiFactory()
    {
        _conexao.Open();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");

        // ConfigureTestServices roda DEPOIS do Startup.ConfigureServices da API,
        // então consegue substituir o ChapterContext que a API registrou.
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<ChapterContext>();
            services.RemoveAll<DbContextOptions<ChapterContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<ChapterContext>>();

            services.AddDbContext<ChapterContext>(options => options.UseSqlite(_conexao));
        });
    }

    /// <summary>Cria as tabelas e insere os dados iniciais usados nos testes.</summary>
    public void PrepararBanco()
    {
        using var scope = Services.CreateScope();
        var contexto = scope.ServiceProvider.GetRequiredService<ChapterContext>();

        contexto.Database.EnsureCreated();

        contexto.Livros.AddRange(
            new Livro { Id = 1, Titulo = "Dom Casmurro", QuantidadePaginas = 256, Disponivel = true },
            new Livro { Id = 2, Titulo = "O Cortiço", QuantidadePaginas = 312, Disponivel = true },
            new Livro { Id = 3, Titulo = "Memórias Póstumas de Brás Cubas", QuantidadePaginas = 208, Disponivel = false });

        contexto.Usuarios.Add(new Usuario { Id = 1, Email = EmailUsuario, Senha = SenhaUsuario });

        contexto.SaveChanges();
    }

    /// <summary>Executa uma consulta direto no banco, por fora da API, para conferir o que foi gravado.</summary>
    public T ConsultarBanco<T>(Func<ChapterContext, T> consulta)
    {
        using var scope = Services.CreateScope();
        var contexto = scope.ServiceProvider.GetRequiredService<ChapterContext>();
        return consulta(contexto);
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
            _conexao.Dispose();
    }
}
