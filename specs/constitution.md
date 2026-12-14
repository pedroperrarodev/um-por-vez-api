# Constituição

Regras que valem para toda spec. Mudar uma regra daqui é uma decisão explícita, não um detalhe de implementação.

## Processo

1. **spec.md** — o quê e por quê: histórias, critérios de aceite, fora do escopo. Sem tecnologia.
2. **plan.md** — como: camadas, entidades, endpoints, tabelas, pacotes, decisões.
3. **tasks.md** — passos pequenos, em ordem, cada um verificável.
4. **Implementar** — um task por vez; marca `[x]` ao terminar.

Nenhum código antes de spec e plan revisados. Se a implementação mostrar que a spec está errada, corrige a spec primeiro.

Fonte das regras de negócio: `docs/MAPEAMENTO.md`. As specs recortam dali, uma fatia por vez.

## Stack

- .NET 10, C#, ASP.NET Core Minimal API.
- PostgreSQL + EF Core (migrations versionadas no repo).
- JWT + sessão própria com refresh token.
- xUnit; integração com `WebApplicationFactory` + Testcontainers (Postgres real em container).

## Arquitetura

```text
src/
  UmPorVez.Domain          entidades e regras puras
  UmPorVez.Application     casos de uso e contratos (interfaces)
  UmPorVez.Infrastructure  EF Core, Postgres, JWT, hash de senha, relógio
  UmPorVez.Api             endpoints, middleware, composição
tests/
  UmPorVez.UnitTests
  UmPorVez.IntegrationTests
```

| Projeto | Pode referenciar |
|---|---|
| Domain | nada |
| Application | Domain |
| Infrastructure | Application |
| Api | Application, Infrastructure (só para registrar dependências) |

- Regra de negócio mora no Domain. Endpoint não decide nada: recebe, chama o caso de uso, devolve.
- Um caso de uso = uma classe com um método `Handle`. Sem MediatR.
- Falha esperada (não encontrado, conflito, validação) volta como `Result`; exceção só para o inesperado.
- Cada projeto expõe um `AddXxx(this IServiceCollection)` para registrar o que é dele.

## Código

- Identificadores em inglês. Docs, specs e mensagens de erro para o usuário em português.
- Valores do contrato JSON seguem o app (`"estudo"`, `"amanha"`).
- Comentário só quando o porquê não é óbvio. Nome bom no lugar de comentário.
- `record` para DTOs e comandos; `sealed` por padrão; `Nullable` ligado; warnings viram erro.
- Datas: `DateOnly` (dia), `TimeOnly` (horário), `DateTimeOffset` (instantes), `TimeProvider` injetado (nunca `DateTime.Now`).
- Pacotes com versão central (`Directory.Packages.props`).

## Segurança e limites

- `UserId` sai sempre do token, nunca do corpo ou da rota.
- Toda consulta de dado do usuário passa pelo filtro global por usuário.
- Recurso de outro usuário responde 404.
- Segredos fora do repo (User Secrets em dev, variável de ambiente em prod).
- Rate limit em toda rota; políticas definidas na spec que cria a rota.

## API

- Prefixo `/v1`. Quebrar contrato = `/v2`.
- Erros em `application/problem+json`.
- Documentação OpenAPI + Scalar só em Development.

## Pronto quando

- Critérios de aceite da spec cobertos por teste.
- `dotnet build` sem warning e `dotnet test` verde.
- Endpoint novo aparece no Scalar.
- `docs/MAPEAMENTO.md` atualizado se a regra mudou.
