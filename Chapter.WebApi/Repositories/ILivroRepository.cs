using Chapter.WebApi.Models;
using System.Collections.Generic;

namespace Chapter.WebApi.Repositories
{
    /// <summary>
    /// Contrato do repositório de livros. O controller depende desta interface,
    /// e não da classe concreta, para que possa ser testado com um Mock.
    /// </summary>
    public interface ILivroRepository
    {
        List<Livro> Listar();
        void Cadastrar(Livro livro);
        Livro BuscarPorId(int id);
        void Atualizar(int id, Livro livro);
        void Deletar(int id);
    }
}
