# Um por Vez — API

API do **Um por Vez**, um app de foco diário para pessoas com TDAH: mostra uma tarefa por vez, em vez de uma lista enorme.

O aplicativo (Expo / React Native) fica em outro repositório: [um-por-vez](https://github.com/pedroperrarodev/um-por-vez).

> **Em construção.** Por enquanto existe só a base do projeto e a rota `/health`. Ainda não há banco nem login. O andamento está em [specs/000-fundacao/tasks.md](specs/000-fundacao/tasks.md).

## O que você precisa

- [.NET SDK 10](https://dotnet.microsoft.com/download/dotnet/10.0), versão 10.0.400 ou mais nova

Para conferir a versão instalada:

```bash
dotnet --version
```

## Como rodar

```bash
git clone https://github.com/pedroperrarodev/um-por-vez-api.git
cd um-por-vez-api
dotnet run --project src/UmPorVez.Api
```

A API sobe em `http://localhost:5025`. Com ela rodando, abra no navegador:

- <http://localhost:5025/health>: responde `{"status":"ok"}` se a API está no ar
- <http://localhost:5025/scalar>: documentação das rotas, com botão para testar cada uma (só em desenvolvimento)

A raiz (`/`) responde 404 porque não existe rota nela.

Para parar, aperte `Ctrl + C`.

### Abrir no celular

O celular precisa estar no mesmo Wi-Fi do computador. No Mac, descubra o IP com:

```bash
ipconfig getifaddr en0
```

No navegador do celular, abra `http://<ip>:5025/health`. Se o macOS perguntar se pode aceitar conexões, permita.

Em desenvolvimento, qualquer aparelho da mesma rede consegue acessar a API. Evite rodar em Wi-Fi público.

## Comandos do dia a dia

Rode na raiz do projeto.

| Comando | O que faz |
|---|---|
| `dotnet build` | Compila tudo. Qualquer aviso vira erro. |
| `dotnet watch --project src/UmPorVez.Api` | Roda e recarrega quando você salva um arquivo |
| `dotnet test` | Roda os testes |

## Como o projeto é dividido

```text
src/
  UmPorVez.Api              recebe a requisição e devolve a resposta
  UmPorVez.Application      executa cada ação (criar tarefa, concluir tarefa...)
  UmPorVez.Domain           regras do negócio, sem depender de mais nada
  UmPorVez.Infrastructure   banco de dados e serviços externos
tests/
  UmPorVez.UnitTests        testam as regras isoladas
  UmPorVez.IntegrationTests testam a API inteira
```

Onde mexer:

- **Mudou uma regra?** `Domain`
- **Nova ação?** `Application`
- **Nova rota?** `Api`
- **Algo do banco?** `Infrastructure`

Arquivos da raiz:

| Arquivo | Para que serve |
|---|---|
| `UmPorVez.slnx` | Lista os projetos da solução |
| `global.json` | Define a versão do SDK |
| `Directory.Build.props` | Configuração comum a todos os projetos |
| `Directory.Packages.props` | Versão de cada pacote, num lugar só |

## Como o desenvolvimento funciona

Cada funcionalidade é escrita antes de ser programada, numa pasta dentro de `specs/`:

1. `spec.md`: o que precisa funcionar e por quê
2. `plan.md`: como será feito
3. `tasks.md`: os passos, marcados conforme ficam prontos

## Documentação

- [Sumário](docs/SUMARIO.md): ordem de tudo que será feito
- [Mapeamento](docs/MAPEAMENTO.md): funcionalidades, regras e endpoints planejados
- [Constituição](specs/constitution.md): regras de arquitetura, código e segurança
