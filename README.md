# Chapter API: testes de integração

API Web de livros feita com ASP.NET e Entity Framework Core, com login por JWT. Este repositório tem os **testes de integração** da API e as correções aplicadas a partir dos resultados.

## Estrutura

```
Chapter.WebApi/            API (controllers, repositórios, Entity Framework)
Chapter.IntegrationTests/  22 testes de integração (xUnit + WebApplicationFactory + SQLite em memória)
Chapter.Tests/             2 testes de unidade originais (MSTest + Moq)
docs/                      saída dos testes antes e depois das correções
RELATORIO_TESTES.md        relatório de resumo dos testes
```

## Como executar os testes

Requer o [.NET SDK 10](https://dotnet.microsoft.com/download). **Não precisa de SQL Server**: os testes usam um banco SQLite em memória.

```powershell
dotnet test
```

No Visual Studio: abra `Chapter.sln` e use **Teste > Gerenciador de Testes > Executar Todos**.

## Como executar a API

A API usa SQL Server. Ajuste a string de conexão `ConnectionStrings:Chapter` em `Chapter.WebApi/appsettings.json` e rode:

```powershell
dotnet run --project Chapter.WebApi
```

A documentação Swagger fica em `/swagger`.

## Resultado

| Execução | Integração | Unidade |
|---|---|---|
| 1ª (API original) | 16 aprovados, 6 falhas | 1 aprovado, 1 falha |
| 2ª (após correções) | 22 aprovados | 2 aprovados |

Os defeitos encontrados e as correções estão em [RELATORIO_TESTES.md](RELATORIO_TESTES.md).
