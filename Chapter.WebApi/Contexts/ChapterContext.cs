using Chapter.WebApi.Models;
using Microsoft.EntityFrameworkCore;

namespace Chapter.WebApi.Contexts
{
    // dbcontext é a ponte entre o modelo de classe e o banco de dados
    public class ChapterContext : DbContext
    {
        public ChapterContext()
        {
        }
        public ChapterContext(DbContextOptions<ChapterContext> options)
          : base(options)
        {
        }
        // O banco de dados é configurado no Startup (AddDbContext), com a string de conexão
        // "Chapter" do appsettings.json. Antes ficava fixa aqui, apontando para
        // DESKTOP-KHGJH1M\SQLEXPRESS, e a API só funcionava no computador do autor.
        // dbset representa as entidades que serão utilizadas nas operações de leitura, criação, atualização e deleção
        // virtual é adicionado para o método ser sobreescrito
        public virtual DbSet<Livro> Livros { get; set; }
        public virtual DbSet<Usuario> Usuarios { get; set; }
    }
}
