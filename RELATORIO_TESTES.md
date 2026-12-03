# Relatório de Testes de Integração — API Web Chapter (ASP.NET + Entity Framework)

| | |
|---|---|
| **Atividade** | Testar uma API Web desenvolvida com Entity Framework — SA2, Desafio 2 (avaliativa, individual) |
| **Aluno(a)** | _preencher_ |
| **Turma** | _preencher_ |
| **Data** | 02/12/2026 |
| **Repositório** | _(https://github.com/LScaio/atividade3)_ |

---

## 1. Objetivo

Criar e executar **testes de integração** na API Web **Chapter** (projeto `Chapter.zip`), que gerencia livros e faz login com JWT, usando ASP.NET e Entity Framework Core. Com base nos resultados, identificar falhas e corrigir o sistema até que todos os testes passem.

## 2. Sistema sob teste

| Componente | Função |
|---|---|
| `LivrosController` | `GET /api/livros`, `GET /api/livros/{id}`, `POST /api/livros`, `PUT /api/livros/{id}`, `DELETE /api/livros/{id}` (exige token) |
| `LoginController` | `POST /api/login`: valida e-mail e senha e devolve um token JWT |
| `LivroRepository` / `UsuarioRepository` | Acesso a dados com Entity Framework |
| `ChapterContext` | `DbContext` do Entity Framework (tabelas `Livros` e `Usuarios`) |

## 3. Organização do ambiente de testes

O projeto original era **.NET 5**, que não tem mais suporte e não roda nos SDKs atuais. O primeiro passo foi atualizar o ambiente:

| Item | Original | Usado nos testes |
|---|---|---|
| Plataforma | .NET 5 | **.NET 10** (SDK 10.0.401) |
| Entity Framework Core | 5.0.6 (SQL Server) | 10.0.15 (SQL Server na API; **SQLite em memória** nos testes) |
| JwtBearer | 5.0.6 | 10.0.15 |
| Framework de teste | xUnit 2.4.1 / MSTest 2.1.1 | **xUnit 2.9.3** / MSTest 3.10.4 |
| Servidor de teste | `TestServer` (sem uso) | **`WebApplicationFactory`** (Microsoft.AspNetCore.Mvc.Testing 10.0.15) |
| Cobertura | — | coverlet.collector 6.0.4 |

**Estrutura da solução**

```
Chapter/
├── Chapter.sln
├── Chapter.WebApi/            → API (sistema sob teste)
├── Chapter.Tests/             → testes de unidade originais (MSTest + Moq)
├── Chapter.IntegrationTests/  → projeto de TESTES DE INTEGRAÇÃO criado nesta atividade
│   ├── ChapterApiFactory.cs                 → sobe a API em memória com banco SQLite
│   ├── ApiTestBase.cs                       → cliente HTTP + login (token JWT)
│   ├── LivrosApiTests.cs                    → endpoints /api/livros
│   ├── LoginApiTests.cs                     → endpoint /api/login
│   ├── LivroRepositoryIntegrationTests.cs   → repositório + EF + banco real
│   └── ConfiguracaoApiTests.cs              → Swagger e rotas
└── docs/                      → saída das execuções dos testes
```

O projeto `Chapter.WebApi.Tests` que veio no zip tinha só testes vazios (`Assert.Equal(1, 1)` e código comentado) e não fazia parte da solução. Ele foi substituído por `Chapter.IntegrationTests`.

**Como o teste de integração funciona**

A `ChapterApiFactory` sobe **a API inteira** em memória, com rotas, controllers, injeção de dependência, autenticação JWT e Entity Framework. Os testes fazem **requisições HTTP reais** a ela. A única peça trocada é o banco: no lugar do SQL Server, cada teste recebe um banco **SQLite em memória** novo, já com 3 livros e 1 usuário. Por isso os testes:

- rodam em qualquer computador, sem instalar o SQL Server;
- executam SQL de verdade, gerado pelo Entity Framework (o que um Mock não faz);
- são isolados, porque um teste não enxerga os dados do outro.

**Instalação e execução**

```powershell
dotnet new xunit -n Chapter.IntegrationTests
dotnet add Chapter.IntegrationTests package Microsoft.AspNetCore.Mvc.Testing --version 10.0.15
dotnet add Chapter.IntegrationTests package Microsoft.EntityFrameworkCore.Sqlite --version 10.0.15
dotnet add Chapter.IntegrationTests reference Chapter.WebApi
dotnet sln add Chapter.IntegrationTests
dotnet test
```

## 4. Práticas de teste estático: review, passeio e inspeção

Antes de executar os testes, o código foi inspecionado com um checklist. O "passeio" (walkthrough) consistiu em seguir no papel o caminho de uma requisição, por exemplo `PUT /api/livros/999` → controller → repositório → Entity Framework, e anotar o que acontece em cada linha.

| # | Item do checklist | Situação encontrada | Confirmado pelos testes? |
|---|---|---|---|
| 1 | Configurações (banco, chaves) ficam fora do código? | Não: string de conexão fixa em `DESKTOP-KHGJH1M\SQLEXPRESS` e chave JWT fixa em dois arquivos | Indiretamente (D1) |
| 2 | Valores de retorno `null` são tratados? | Não: `Atualizar` e `Deletar` usam o livro buscado sem verificar se existe | Sim (D2, D3) |
| 3 | Os códigos HTTP estão corretos para "não encontrado"? | Só no `GET /{id}`; `PUT` e `DELETE` não tratam | Sim (D2) |
| 4 | A chave de assinatura do JWT atende ao tamanho mínimo do algoritmo? | Não: 26 caracteres (208 bits) para HS256, que exige 256 | Sim (D4) |
| 5 | As dependências permitem testes com Mock? | Não: controller depende da classe concreta, com métodos não virtuais | Sim (D5) |
| 6 | Os testes existentes testam algo de fato? | Não: um não compilava e os outros eram vazios | Sim (D5) |
| 7 | Os arquivos usam a mesma codificação? | Não: `Startup.cs` em Windows-1252, com acentos corrompidos | Inspeção |

**Observações que não foram corrigidas** (fora do escopo, ficam como recomendação):

- `POST` e `PUT` de livros não exigem login, mas o `DELETE` exige (`[AllowAnonymous]` no `PUT`).
- Senhas gravadas em texto puro na tabela `Usuarios`.
- `ClockSkew` de 30 minutos aceita tokens até 30 min depois de expirados. O comentário no código diz "valida o tempo de expiração", o que não corresponde ao comportamento.
- Login inválido retorna `404 Not Found`; o mais adequado seria `401 Unauthorized`.

## 5. Casos de teste de integração

| # | Teste | Requisição / operação | Resultado esperado |
|---|---|---|---|
| 1 | `Listar_Retorna200ComOsLivrosDoBanco` | `GET /api/livros` | 200, JSON com os 3 livros do banco |
| 2 | `BuscarPorId_Existente_Retorna200ComOLivro` | `GET /api/livros/1` | 200, "Dom Casmurro", 256 págs. |
| 3 | `BuscarPorId_Inexistente_Retorna404` | `GET /api/livros/999` | 404 |
| 4 | `Cadastrar_Retorna201EGravaNoBanco` | `POST /api/livros` | 201 e o livro gravado no banco |
| 5 | `Atualizar_Existente_Retorna204EAlteraNoBanco` | `PUT /api/livros/2` | 204 e os dados alterados no banco |
| 6 | `Atualizar_Inexistente_Retorna404` | `PUT /api/livros/999` | 404 e banco inalterado |
| 7 | `Deletar_SemToken_Retorna401` | `DELETE /api/livros/1` sem token | 401 e livro não apagado |
| 8 | `Deletar_ComTokenInvalido_Retorna401` | `DELETE` com token falso | 401 e livro não apagado |
| 9 | `Deletar_ComToken_Retorna204ERemoveDoBanco` | login + `DELETE /api/livros/1` | 204, livro removido, `GET` passa a dar 404 |
| 10 | `Deletar_Inexistente_ComToken_Retorna404` | login + `DELETE /api/livros/999` | 404 |
| 11 | `Login_CredenciaisValidas_Retorna200ComToken` | `POST /api/login` correto | 200, JWT válido com e-mail e emissor `chapter.webapi` |
| 12 | `Login_SenhaIncorreta_Retorna404` | `POST /api/login` senha errada | 404 "E-mail ou senha inválidos!" |
| 13 | `Login_EmailNaoCadastrado_Retorna404` | `POST /api/login` e-mail inexistente | 404 |
| 14–20 | `LivroRepositoryIntegrationTests` (7 testes) | `Listar`, `Cadastrar`, `BuscarPorId`, `Atualizar` e `Deletar` direto no repositório com EF + SQLite | dados lidos e gravados corretamente; id inexistente não gera exceção |
| 21 | `Swagger_DocumentoGeradoComEndpoints` | `GET /swagger/v1/swagger.json` | 200 com `/api/Livros` e `/api/Login` |
| 22 | `RotaInexistente_Retorna404` | `GET /api/nao-existe` | 404 |

Também foram executados os **2 testes de unidade originais** do projeto `Chapter.Tests` (MSTest + Moq).

## 6. Resultado da 1ª execução (API original)

| Projeto | Total | Aprovados | Falhas |
|---|---|---|---|
| Chapter.IntegrationTests | 22 | 16 | **6** |
| Chapter.Tests (unidade) | 2 | 1 | **1** |

Saída completa: [`docs/execucao-1-antes-da-correcao.txt`](docs/execucao-1-antes-da-correcao.txt).

**Defeitos identificados**

| ID | Onde | Defeito | Sintoma nos testes | Testes que falharam |
|---|---|---|---|---|
| D2 | `LivrosController.Atualizar` | Não verifica se o livro existe | `PUT /api/livros/999` → **500** em vez de 404 | 6 |
| D3 | `LivroRepository.Atualizar` e `Deletar` | Chamam `Update(null)` / `Remove(null)` quando o id não existe | `NullReferenceException` e `ArgumentNullException`; `DELETE` de id inexistente também daria **500** | 18, 20 |
| D4 | `LoginController` + `Startup` | Chave JWT `"chapter-chave-autenticacao"` com 208 bits; o HS256 exige no mínimo 256 | **Login com usuário e senha corretos → 500** (erro `IDX10720`). Sem login, ninguém consegue apagar livros | 9, 10, 11 |
| D5 | `Chapter.Tests/LivroControllerTest` | Teste não compilava (`Assert.AreEqual(200, okResult)` compara número com objeto). Depois de compilar, o Moq não conseguia simular `LivroRepository.Listar()`, que não é virtual | `NotSupportedException: Non-overridable members...` | teste de unidade |

O **D1** (string de conexão fixa no código, apontando para o computador do autor) foi encontrado na inspeção. Os testes não falham por ele porque trocam o banco pelo SQLite, mas, sem a correção, a API não roda em nenhum outro computador.

**Destaque:** o D4 só aparece com a versão atual das bibliotecas de segurança. A chave curta funcionava no .NET 5, mas as versões atuais recusam chaves fracas. É um bom exemplo de por que testes de integração devem rodar sempre que as dependências são atualizadas.

## 7. Correções aplicadas

**D1: configurações fora do código** (`appsettings.json` + `Startup.cs`)
```csharp
// antes (ChapterContext.OnConfiguring)
optionsBuilder.UseSqlServer("Data Source=DESKTOP-KHGJH1M\\SQLEXPRESS; initial catalog=Chapter; ...");
// depois (Startup.ConfigureServices)
services.AddDbContext<ChapterContext>(options =>
    options.UseSqlServer(Configuration.GetConnectionString("Chapter")));
```
A string de conexão foi para o `appsettings.json` e recebeu `TrustServerCertificate=true`, exigido pelo SqlClient atual para o SQL Express local.

**D2: 404 para livro inexistente no PUT e no DELETE** (`LivrosController`)
```csharp
if (_livroRepository.BuscarPorId(id) == null)
{
    return NotFound();
}
```

**D3: repositório não quebra com id inexistente** (`LivroRepository`)
```csharp
Livro livroBuscado = _context.Livros.Find(id);
if (livroBuscado == null)
{
    return;
}
```
Em `Atualizar`, a chamada `_context.Livros.Update(...)` também saiu. O livro buscado com `Find` já é rastreado pelo Entity Framework, então basta chamar `SaveChanges()`.

**D4: chave JWT com tamanho adequado** (`appsettings.json`, `Startup.cs`, `LoginController.cs`)
```json
"Jwt": { "Key": "chapter-chave-autenticacao-com-no-minimo-32-caracteres" }
```
```csharp
var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_configuration["Jwt:Key"]));
```
A chave fica em um único lugar, lida tanto na geração do token (login) quanto na validação (Startup).

**D5: testabilidade** (`ILivroRepository`)
```csharp
public interface ILivroRepository { List<Livro> Listar(); ... }
public class LivroRepository : ILivroRepository { ... }
public LivrosController(ILivroRepository livroRepository) { ... }
// no teste de unidade
var repository = new Mock<ILivroRepository>();
```

O `Startup.cs` também foi convertido para UTF-8, o que corrigiu os acentos corrompidos nos comentários.

## 8. Resultado da 2ª execução (após as correções)

| Projeto | Total | Aprovados | Falhas |
|---|---|---|---|
| Chapter.IntegrationTests | 22 | **22** | 0 |
| Chapter.Tests (unidade) | 2 | **2** | 0 |

Saída completa: [`docs/execucao-2-apos-correcao.txt`](docs/execucao-2-apos-correcao.txt).

**Cobertura de código da API** (coverlet, só com os testes de integração): **96,9% das linhas** e **100% dos desvios (branches)**. Controllers, repositórios e `Startup` ficaram com 100% de linhas. As únicas linhas não executadas são o `Program.Main`, que é substituído pelo servidor de teste, e o construtor sem parâmetros do `ChapterContext`.

**Histórico no Git:**
1. `Projeto original (Chapter.zip)`: código como foi recebido.
2. `Ambiente de testes: .NET 10 e projeto de testes de integracao`: 1ª execução, com 6 + 1 falhas.
3. `Corrige a API conforme resultados dos testes`: 2ª execução, com tudo aprovado.

## 9. Conclusão

Os testes de integração exercitaram a API de ponta a ponta: requisição HTTP, controller, repositório, Entity Framework e banco de dados. Eles revelaram **4 defeitos de funcionamento**: erro 500 no `PUT` e no `DELETE` de livro inexistente, exceções no repositório e, o mais grave, **login impossível**, já que a chave JWT ficou fraca demais para as bibliotecas atuais. A inspeção do código encontrou ainda a configuração fixa do banco, que impedia a API de rodar fora do computador do autor. Depois das correções, os **24 testes passaram** (22 de integração + 2 de unidade), com 96,9% de cobertura de linhas da API.

Os testes de integração pegaram problemas que testes de unidade com Mock não pegariam. O erro do JWT, por exemplo, só aparece quando o token é gerado de verdade pela biblioteca, dentro da API em execução.
