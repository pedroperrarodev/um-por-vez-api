# 001 — Banco: plano

## Peças

```text
compose.yaml                         Postgres de desenvolvimento
.config/dotnet-tools.json            dotnet-ef 10, fixado no repo
src/UmPorVez.Domain/
  Users/User.cs
  Users/Session.cs
src/UmPorVez.Infrastructure/
  DependencyInjection.cs             registra o AppDbContext
  Persistence/AppDbContext.cs
  Persistence/UserConfiguration.cs   tamanhos, índices, relações
  Persistence/SessionConfiguration.cs
  Persistence/Migrations/
tests/UmPorVez.UnitTests/UserTests.cs
tests/UmPorVez.IntegrationTests/
  PostgresFixture.cs                 sobe um Postgres descartável
  PersistenceTests.cs
```

## Tabelas

`users`

| Coluna | Tipo | Regra |
|---|---|---|
| `id` | uuid | chave |
| `name` | varchar(60) | obrigatório |
| `email` | varchar(254) | obrigatório, único, sempre em minúsculas |
| `password_hash` | text | obrigatório |
| `time_zone` | varchar(64) | padrão `America/Sao_Paulo` |
| `created_at` | timestamptz | obrigatório |

`sessions`

| Coluna | Tipo | Regra |
|---|---|---|
| `id` | uuid | chave |
| `user_id` | uuid | referencia `users`, apaga em cascata, com índice |
| `refresh_token_hash` | text | obrigatório, único |
| `previous_token_hash` | text | opcional |
| `device` | varchar(100) | opcional |
| `created_at`, `last_used_at`, `expires_at` | timestamptz | obrigatórios |
| `revoked_at` | timestamptz | opcional |

## Pacotes

| Pacote | Onde | Pra quê |
|---|---|---|
| `Npgsql.EntityFrameworkCore.PostgreSQL` | Infrastructure | EF Core falando com Postgres |
| `EFCore.NamingConventions` | Infrastructure | Colunas em `snake_case` |
| `Microsoft.EntityFrameworkCore.Design` | Api | Exigido pelo `dotnet ef` |
| `Testcontainers.PostgreSql` | IntegrationTests | Postgres descartável nos testes |

Os do EF Core ficam na versão 10, igual ao .NET do projeto. A 11 já saiu, mas é de outro .NET.

## Decisões

| Decisão | Motivo |
|---|---|
| Postgres em `127.0.0.1:5434` | Só este computador alcança o banco. A 5434 evita conflito com outros Postgres na 5432. |
| Só o banco no `compose.yaml` por enquanto | A API entra depois como outro serviço do mesmo arquivo; lá dentro ela usa `db:5432`. |
| Senha de desenvolvimento no repo (`compose.yaml` e `appsettings.Development.json`) | O banco só existe no computador do dev. Em produção, o endereço vem da variável `ConnectionStrings__Database`. |
| Migrations aplicadas por comando, não ao subir a API | Mudança no banco é um ato consciente; com várias instâncias, evita duas migrando juntas. |
| Domain sem atributo de EF | O mapeamento fica na Infrastructure; a regra não conhece o banco. |
| `User` normaliza o e-mail ao ser criado | Impossível esquecer; o índice único garante o resto. |
| Testes com Postgres real | Banco em memória não valida índice único nem cascata. |
| `dotnet-ef` fixado no repo | A versão global da máquina pode ser de outro .NET. |

## Comandos

```bash
docker compose up -d
dotnet tool restore
dotnet ef database update --project src/UmPorVez.Infrastructure --startup-project src/UmPorVez.Api
```
