# 000 — Fundação: plano

## Estrutura final

```text
um-por-vez-api/
  UmPorVez.slnx
  global.json                 fixa o SDK 10.0.x
  Directory.Build.props       net10.0, Nullable, ImplicitUsings, warnings como erro
  Directory.Packages.props    versões dos pacotes num lugar só
  src/
    UmPorVez.Domain/
    UmPorVez.Application/     DependencyInjection.cs → AddApplication()
    UmPorVez.Infrastructure/  DependencyInjection.cs → AddInfrastructure()
    UmPorVez.Api/             Program.cs, Endpoints/HealthEndpoints.cs, Properties/launchSettings.json
  tests/
    UmPorVez.UnitTests/
    UmPorVez.IntegrationTests/  ApiFactory.cs, HealthTests.cs, DocumentationTests.cs, ErrorTests.cs
  docs/  specs/
```

O projeto atual da raiz (`UmPorVez.Api.csproj`, `Program.cs`, `appsettings*.json`, `Properties/`) vai para `src/UmPorVez.Api/`.

## Referências

| Projeto | Referencia |
|---|---|
| Application | Domain |
| Infrastructure | Application |
| Api | Application, Infrastructure |
| UnitTests | Domain, Application |
| IntegrationTests | Api |

## Pacotes

| Pacote | Onde | Pra quê |
|---|---|---|
| `Microsoft.AspNetCore.OpenApi` | Api | Gera `/openapi/v1.json` (já existe) |
| `Scalar.AspNetCore` | Api | Página `/scalar` |
| `Microsoft.Extensions.DependencyInjection.Abstractions` | Application | `IServiceCollection` nos `AddXxx()` |
| `Microsoft.AspNetCore.Mvc.Testing` | IntegrationTests | Sobe a API em memória nos testes |
| xUnit (template `dotnet new xunit`) | testes | — |

Versões resolvidas na hora de instalar e fixadas no `Directory.Packages.props`.

## Api

`Program.cs`:

```text
AddProblemDetails, AddOpenApi, AddApplication, AddInfrastructure
UseExceptionHandler           → 500 em problem+json
UseStatusCodePages            → 404/405 sem corpo viram problem+json
if Development: MapOpenApi, MapScalarApiReference
MapHealthEndpoints            → GET /health (fora do /v1: é infraestrutura, não contrato)
MapGroup("/v1")               → vazio por enquanto; specs seguintes penduram rotas aqui
```

- `Program` já é público no .NET 10, então o `WebApplicationFactory` enxerga sem ajuste.
- Sem `UseHttpsRedirection`: em dev é só HTTP (celular na rede); em produção o TLS fica no proxy/hospedagem.
- `launchSettings.json`: um perfil `http` em `http://0.0.0.0:5025`.

## Testes

- `ApiFactory : WebApplicationFactory<Program>` com ambiente configurável.
- Critério 3 (erro 500): o teste injeta um `IStartupFilter` com um middleware que lança exceção em `/__throw`. Nada disso existe na API real.
- Critério 5: factory com ambiente `Production`.
- Critério 6: as referências são garantidas pelo compilador; revisão no `.csproj`.
- Critério 8: verificação manual com o celular.

## Decisões

| Decisão | Motivo |
|---|---|
| `.slnx` em vez de `.sln` | Formato novo, XML legível, padrão do SDK 10. |
| `/health` fora do `/v1` | Monitoramento não muda com versão do contrato. |
| Gestão central de pacotes | Uma versão por pacote em toda a solution (como o `catalog` do pnpm). |
| Sem HTTPS redirect | Evita aviso de porta HTTPS em dev e quebra de chamadas do celular. |
