# Um por Vez API — mapeamento completo

Tudo que o app (`um-por-vez`) faz hoje, traduzido em regra de negócio, modelo e endpoint. Serve de
roteiro pra implementar a API em .NET 10 / C#. A implementação segue spec-driven development: regras em
`specs/constitution.md` e uma pasta por fatia em `specs/NNN-nome/` (spec → plan → tasks). O lado visual (botão por botão) está em
`um-por-vez/docs/PLANO-IMPLEMENTACAO.md`; aqui fica o lado do servidor.

Hoje o app roda 100% local (`src/store.tsx`, `useReducer` em memória). Cada ação do reducer vira uma
chamada da API — a tabela da seção 4 é o "de/para".

**Objetivo do projeto:** praticar .NET/C# com estrutura de sistema grande em escala pequena —
bem dividido, com limites reais (rate limit, sessão, isolamento por usuário), pra sentir como é
evoluir um sistema assim. Fora do escopo: Google Agenda.

**Notificações pelo servidor (portfólio):** o lembrete sai da API por um serviço de notificações
próprio — outbox, fila, worker separado, retry, dead letter, idempotência (seção 7). Pra um usuário é
overengineering assumido: o objetivo é praticar o desenho que vagas .NET pedem. É a última etapa.

**Multiusuário desde o início:** cada perfil tem seus próprios dados (tarefas, rotinas, dias). Nada
é compartilhado entre contas. Sessão dura 30 dias **sem uso**; quem usa normalmente não é deslogado
(seção 2.1).

---

## 1. Funcionalidades existentes (inventário)

| # | Funcionalidade | Onde no app | Ação do store hoje |
|---|---|---|---|
| F1 | Listar tarefas de hoje (com horário / quando der) | Hoje, Tarefas | `state.tasks` filtrado por `when === 'hoje'` |
| F2 | Listar próximas (Amanhã / Essa semana / Algum dia) | Tarefas → calendário | filtro por `when` |
| F3 | Filtrar por área (Estudo / Trabalho / Pessoal) | Tarefas | filtro local |
| F4 | Criar tarefa (título, área, quando, rotina, atividades, horário, lembrete, estimativa, notas) | Nova tarefa | `add-task` |
| F5 | Concluir / reabrir tarefa (checkbox ou segurar → modal) | Hoje, Tarefas | `toggle-task` |
| F6 | Excluir tarefa (segurar → modal) | Hoje, Tarefas | `delete-task` |
| F7 | Tarefa "AGORA" (a atual) + escolher outra tocando na linha | Hoje, Tarefas | `focus` + `currentTask()` |
| F8 | "Depois": manda pro fim da fila | Hoje, Foco | `defer` |
| F9 | Modo foco: "Concluí uma" (+1 atividade) | Foco | `step` |
| F10 | Modo foco: "Finalizar" (conclui tudo) | Foco | `finish` |
| F11 | Feitas ficam no fim da lista com check (histórico do dia) | Hoje, Tarefas | ordenação local |
| F12 | Faixa da semana: ✓ / `3/4` / `–` por dia | Hoje | `state.history` (dado de exemplo) |
| F13 | Ver um dia passado (só leitura) ou planejado (amanhã) | Hoje → tocar no dia | `state.history[dia]` / `when === 'amanha'` |
| F14 | Listar rotinas, expandir itens | Rotinas | `state.routines` |
| F15 | Ativar / pausar rotina | Rotinas | `toggle-routine` |
| F16 | Criar rotina (nome, repetição, itens) | Nova rotina | `add-routine` |
| F17 | Perfil: nome, "feitas hoje", "rotinas ativas" | Eu, saudação da Hoje | `state.userName` fixo |
| F18 | Limpar concluídas | Eu | `clear-completed` |
| F19 | Restaurar exemplo | Eu | `reset` — vira "dados de exemplo" só em dev |
| F20 | ~~Google Agenda~~ | Eu | **removido do escopo** (linha some do app) |
| F21 | Lembrete antes do horário (salva, não notifica) | Nova tarefa | campo `reminder` — push pelo servidor (seção 7) |

### Novas (multiusuário)

| # | Funcionalidade | Onde no app | Estado |
|---|---|---|---|
| F22 | Criar conta (nome, e-mail, senha) | Tela nova: Cadastro | não existe |
| F23 | Entrar (e-mail, senha) | Tela nova: Entrar | não existe |
| F24 | Continuar logado (sessão de 30 dias renovada pelo uso) | Automático ao abrir o app | não existe |
| F25 | Sair (encerra a sessão deste aparelho) | Eu → Sair | não existe |
| F26 | Dados separados por perfil | Todas as telas | hoje há um único estado local |
| F27 | Receber lembrete por push (mesmo com o app fechado) | Sistema do celular | não existe |

### Só cliente (não vão pra API)

Tab bar com gota e swipe, animações, modal de horário/notas (rascunho local até salvar), saudação
por horário, marca d'água, filtros visuais. Nada disso precisa de endpoint.

---

## 2. Regras de negócio (como o app se comporta hoje)

Essas regras estão no reducer e **precisam morar no servidor** — o app passa a só refletir.

### 2.1 Usuários e sessão

**Isolamento por perfil**

- Toda entidade do usuário (`TaskItem`, `Routine`, `DayLog`, `Session`) tem `UserId`.
- O `UserId` **nunca vem do cliente**: sai do token. Nenhum endpoint aceita `userId` no corpo ou na rota.
- Consulta sempre filtrada pelo usuário logado (filtro global do EF Core, seção 5) — esquecer um `Where` não vaza dado.
- Recurso de outro usuário responde **404**, não 403 (não confirma que o id existe).
- Excluir conta apaga tudo do usuário (cascade).

**Sessão de 30 dias por inatividade (sliding)**

```text
login ──► access token (15 min) + refresh token (sessão)
            │
            ├─ access vence ─► app chama /auth/refresh com o refresh token
            │                    ├─ sessão ativa (último uso < 30 dias):
            │                    │    gira o refresh token, ExpiresAt = agora + 30 dias
            │                    └─ sessão vencida / revogada: 401 ─► app desloga
            │
            └─ 30 dias sem nenhum refresh ─► sessão expira sozinha ─► próximo uso cai no login
```

| Regra | Valor |
|---|---|
| Access token (JWT) | 15 min. Curto porque não dá pra revogar um JWT antes de vencer. |
| Refresh token | Opaco, aleatório (32 bytes), guardado **só o hash** (SHA-256) no banco. |
| Expiração da sessão | `LastUsedAt + 30 dias`, renovada a cada refresh. Sem teto absoluto: uso normal = logado pra sempre. |
| Rotação | Todo refresh troca o token. O antigo vira inválido na hora. |
| Reuso de token antigo | Sinal de roubo: revoga **a sessão inteira** (todas as rotações dela). |
| Várias sessões | Uma por aparelho (celular, simulador…). Sair encerra só a do aparelho. |
| Trocar senha | Revoga todas as sessões menos a atual. |
| Limpeza | Job apaga sessões vencidas/revogadas há mais de 30 dias. |

"Uso normal" = abrir o app. O access token vence em 15 min, então qualquer abertura depois disso
faz um refresh e empurra a expiração pra frente.

**Cadastro e login**

- E-mail único (normalizado em minúsculas), senha ≥ 8 caracteres, nome 1–60.
- Hash de senha pelo `PasswordHasher` do Identity (PBKDF2), nunca senha em texto.
- Erro de login genérico ("e-mail ou senha inválidos") — não revela se o e-mail existe.
- Login com rate limit apertado (seção 5) contra força bruta.
- Fora do escopo por enquanto: confirmação de e-mail, esqueci a senha, login social. Ficam anotados (seção 8).

### 2.2 Tarefa

- **Título** obrigatório, `trim()`. Sugestão de limite: 1–200 caracteres.
- **Atividades (`total`)**: opcional, 1–20. Sem `total` = tarefa sem contagem.
- **`done`**: atividades feitas, `0 ≤ done ≤ total`.
- **Horário (`time`)**: opcional, `HH:mm`, passos de 15 min na UI (servidor aceita qualquer minuto).
- **Lembrete (`reminder`)**: minutos antes do horário — `0, 5, 15, 30, 60`. **Só existe com `time`**; sem horário, o servidor zera.
- **Estimativa (`estimate`)**: minutos, `15, 30, 45, 60, 90` na UI. Só informativo, sem timer.
- **Notas**: texto livre opcional. Sugestão: até 2000 caracteres.
- **Área**: `estudo | trabalho | pessoal`.

### 2.3 Ações sobre a tarefa

| Ação | Regra atual |
|---|---|
| Concluir (toggle on) | `completed = true`; se tem `total`, `done = total`. |
| Reabrir (toggle off) | `completed = false`; **`done` fica como estava** (ver pendência P1). |
| Step ("Concluí uma") | `done = min(done + 1, total ?? 1)`; conclui quando `done >= (total ?? 1)`. Sem `total`, um step já conclui. |
| Finish | `completed = true`, `done = total ?? done`. |
| Defer ("Depois") | Vai pro **fim da fila** (`order = max + 1`); se era a atual, deixa de ser. |
| Focus (tocar na linha) | Vira a tarefa atual (`currentTaskId`). |
| Delete | Remove; se era a atual, limpa `currentTaskId`. |

### 2.4 Tarefa "AGORA"

```text
pendentes de hoje (ordem da fila)
→ a escolhida pelo usuário (currentTaskId), se ainda pendente
→ senão a 1ª pendente sem horário
→ senão a 1ª pendente
```

Recomendação: o servidor guarda `currentTaskId` e **calcula** o "agora" no `GET /today`, pra
app e futuras notificações usarem a mesma regra.

### 2.5 Ordem das listas

- **Fila de hoje**: campo `order` (inteiro). Defer = vai pro fim. Nova tarefa = fim.
- **Com horário**: ordenado por `time`.
- **Feitas sempre no fim** da seção (ordenação estável: o resto mantém a ordem).

### 2.6 Dias e histórico

- Dia = data local do usuário (`YYYY-MM-DD`), **no fuso dele** (guardar `timeZone` no usuário, ex.: `America/Sao_Paulo`).
- **Passado é só leitura** (comentário do store: "o passado não se edita").
- Faixa da semana precisa, por dia: `done`, `total`.
- Hoje o histórico é gerado de exemplo (`seedHistory`) — some com a API.

### 2.7 "Quando?" (`when`)

Hoje é rótulo (`hoje | amanha | semana | algum-dia`) e **não anda com o calendário**: uma tarefa
"Amanhã" continua "Amanhã" pra sempre. Com a API vira data real (seção 3).

### 2.8 Rotinas

- Nome obrigatório + **pelo menos 1 item**.
- Rotina é do usuário: cada perfil monta as suas (cadastro novo começa sem nenhuma).
- Repetição: `todos-os-dias | semanal | fim-de-semana`. `days` hoje é **texto livre** ("Seg, Qua e Sex").
- Ícone escolhido automático: fim de semana → `house`, resto → `sun`.
- Nova rotina nasce **ativa**. Pausada aparece esmaecida.
- Texto da tela promete: "O app coloca as tarefas na sua lista sozinho" — **ainda não acontece** (job da seção 6).

### 2.9 Tarefa com "Rotina" (recorrência)

A tarefa tem `recurrence: nao | semanal | fim-de-semana`. Hoje só salva o rótulo; não repete.
Sobrepõe o conceito de Rotina (ver pendência P4).

---

## 3. Modelo de domínio (proposta em C#)

```csharp
public enum Area { Estudo, Trabalho, Pessoal }
public enum Horizon { Dia, Semana, AlgumDia }        // substitui o "Quando?"
public enum RoutineSchedule { TodosOsDias, Semanal, FimDeSemana }

public class User
{
    public Guid Id { get; set; }
    public string Name { get; set; } = "";
    public string Email { get; set; } = "";            // normalizado (minúsculas), único
    public string PasswordHash { get; set; } = "";     // PasswordHasher<User> do Identity
    public string TimeZone { get; set; } = "America/Sao_Paulo";
    public Guid? CurrentTaskId { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}

// Uma por aparelho logado. É ela que implementa os 30 dias por inatividade.
public class Session
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string RefreshTokenHash { get; set; } = ""; // SHA-256 do token atual
    public string? PreviousTokenHash { get; set; }     // detecta reuso de token já girado
    public string? Device { get; set; }                // "iPhone 17 Pro", "SM-S936B"…
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset LastUsedAt { get; set; }
    public DateTimeOffset ExpiresAt { get; set; }      // LastUsedAt + 30 dias
    public DateTimeOffset? RevokedAt { get; set; }
    public string? PushToken { get; set; }             // ExpoPushToken deste aparelho; sessão revogada = sem push
}

public class TaskItem                                  // "Task" colide com System.Threading.Tasks.Task
{
    public Guid Id { get; set; }                       // aceito do cliente (idempotência, seção 5)
    public Guid UserId { get; set; }
    public string Title { get; set; } = "";
    public Area Area { get; set; }
    public Horizon Horizon { get; set; }
    public DateOnly? DueDate { get; set; }             // Dia: o dia; Semana: domingo da semana; AlgumDia: null
    public TimeOnly? Time { get; set; }
    public int? ReminderMinutes { get; set; }          // só com Time
    public int? EstimateMinutes { get; set; }
    public string? Notes { get; set; }
    public int? Total { get; set; }
    public int Done { get; set; }
    public bool Completed { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }   // define em que dia a tarefa conta como feita
    public int Order { get; set; }
    public Guid? RoutineId { get; set; }               // gerada por rotina
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }     // soft delete (seção 5)
}

public class Routine
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string Name { get; set; } = "";
    public string Icon { get; set; } = "sun";
    public RoutineSchedule Schedule { get; set; }
    public DayOfWeek[] Days { get; set; } = [];        // troca o texto livre "Seg, Qua e Sex"
    public List<string> Items { get; set; } = [];
    public bool Active { get; set; } = true;
}

// Foto do dia, gravada no fechamento (seção 6). Garante que o passado não muda.
public class DayLog
{
    public Guid UserId { get; set; }
    public DateOnly Date { get; set; }
    public int Total { get; set; }
    public int Done { get; set; }
    public List<DayLogItem> Items { get; set; } = [];  // título, área, concluída — cópia, não FK
}
```

### De/para do "Quando?"

| App hoje | `Horizon` | `DueDate` |
|---|---|---|
| Hoje | `Dia` | hoje (fuso do usuário) |
| Amanhã | `Dia` | hoje + 1 |
| Essa semana | `Semana` | domingo da semana atual |
| Algum dia | `AlgumDia` | `null` |

O app continua mostrando os mesmos rótulos, mas calculados da data: no dia seguinte, a "Amanhã"
aparece sozinha em "Hoje".

### Banco

PostgreSQL + EF Core (migrations). `Items` da rotina e do `DayLog` podem ser coluna `jsonb`.
Índices: `users (email)` único, `sessions (refresh_token_hash)` único, `sessions (user_id)`,
`tasks (user_id, due_date)`, `tasks (user_id, completed_at)`, `routines (user_id)`,
`day_logs (user_id, date)` como chave. Toda tabela de dado do usuário começa o índice por `user_id`.
Notificações (seção 7): `outbox_messages (processed_at, available_at)` parcial onde `processed_at is null`;
no banco do worker, `processed_notifications (notification_id)` único.

---

## 4. Endpoints

Todas as rotas exigem usuário autenticado (exceto `/auth/register`, `/auth/login`,
`/auth/refresh` e `/health`). Respostas de erro em `ProblemDetails` (`application/problem+json`).
Versão no prefixo: `/v1/...` (omitido nas tabelas) — mudar contrato vira `/v2` sem quebrar app antigo.

### Autenticação

| Tela / momento | Método | Rota | Corpo → resposta |
|---|---|---|---|
| Cadastro → Criar conta | POST | `/auth/register` | `{ name, email, password, device, timeZone }` → 201 + `Tokens` (já entra logado) |
| Entrar | POST | `/auth/login` | `{ email, password, device }` → `Tokens` · 401 genérico |
| Abrir o app / access vencido | POST | `/auth/refresh` | `{ refreshToken }` → `Tokens` novos · 401 = deslogar |
| Eu → Sair | POST | `/auth/logout` | `{ refreshToken }` → 204 (revoga a sessão deste aparelho) |
| Login / abrir o app (com permissão de notificação) | PUT | `/me/push-token` | `{ token }` → 204 (grava na sessão atual) |
| Pessoa negou permissão / token mudou | DELETE | `/me/push-token` | 204 |
| (futuro) Eu → Aparelhos conectados | GET / DELETE | `/auth/sessions` · `/auth/sessions/{id}` | lista / encerra outra sessão |
| (futuro) Eu → Trocar senha | POST | `/auth/password` | `{ current, new }` → revoga as outras sessões |
| (futuro) Eu → Excluir conta | DELETE | `/me` | apaga usuário e todos os dados |

```jsonc
// Tokens
{ "accessToken": "eyJ…", "expiresIn": 900, "refreshToken": "q3Zx…", "user": { "id": "…", "name": "Pedro" } }
```

### Tela por tela

| Tela / botão | Método | Rota | Corpo / resposta |
|---|---|---|---|
| Hoje (abrir) | GET | `/today` | `{ date, current: Task?, tasks: Task[], pending, done }` — **uma chamada só** pra tela inteira |
| Hoje → faixa da semana | GET | `/days?from=2026-12-07&to=2026-12-13` | `[{ date, total, done }]` |
| Hoje → tocar num dia | GET | `/days/{date}` | `{ date, kind: past\|today\|future, tasks }` (passado vem do `DayLog`) |
| Hoje/Tarefas → tocar na linha | PUT | `/me/current-task` | `{ taskId }` |
| Hoje/Foco → Depois | POST | `/tasks/{id}/defer` | Task atualizada + novo `current` |
| Checkbox / Marcar como feita/pendente | PATCH | `/tasks/{id}` | `{ completed }` |
| Segurar → Excluir | DELETE | `/tasks/{id}` | 204 |
| Tarefas (lista hoje) | GET | `/tasks?view=today&area=estudo` | `Task[]` |
| Tarefas → calendário (Próximas) | GET | `/tasks?view=upcoming&area=` | `{ amanha: [], semana: [], algumDia: [] }` |
| Nova tarefa → Adicionar | POST | `/tasks` | `NewTask` → 201 + `Task` |
| Foco (abrir) | GET | `/tasks/{id}` | `Task` (404 → tela "Tarefa não encontrada") |
| Foco → Concluí uma | POST | `/tasks/{id}/step` | Task atualizada |
| Foco → Finalizar | POST | `/tasks/{id}/finish` | Task atualizada |
| Rotinas (abrir) | GET | `/routines` | `Routine[]` |
| Rotinas → toggle | PATCH | `/routines/{id}` | `{ active }` |
| Nova rotina → Criar | POST | `/routines` | `NewRoutine` → 201 |
| Eu (abrir) | GET | `/me` | `{ name, timeZone, stats: { doneToday, totalToday, activeRoutines }}` |
| Eu → Limpar concluídas | POST | `/tasks/clear-completed` | 204 (ver pendência P2) |
| Eu → Restaurar exemplo | POST | `/dev/seed` | **só em Development**, popula o usuário logado; em produção some do app |

### Ainda sem tela (já previstos, entram quando a UI existir)

| Rota | Pra quê |
|---|---|
| `PATCH /me` `{ name, timeZone }` | Editar nome (hoje fixo "Pedro") |
| `PATCH /tasks/{id}` (demais campos) | Tela de editar tarefa — não existe ainda |
| `PATCH /routines/{id}` (nome, itens, dias) · `DELETE /routines/{id}` | Editar/excluir rotina — não existe ainda |
| `GET /health` | Monitoramento / deploy |
| `POST /dev/notify-me` | **Só em Development**: manda um push de teste pro aparelho logado, passando pela fila toda |

### Contratos

```jsonc
// NewTask (POST /tasks)
{
  "id": "5b0c…",                // opcional, gerado no app (idempotência)
  "title": "Estudar pra prova",
  "area": "estudo",
  "when": "amanha",             // app manda o rótulo; servidor converte em Horizon + DueDate
  "recurrence": "nao",
  "time": "14:00",              // opcional
  "reminder": 15,               // opcional, ignorado sem time
  "estimate": 30,               // opcional
  "notes": "Páginas 80 a 95",   // opcional
  "total": 3                    // opcional
}

// Task (resposta)
{
  "id": "…", "title": "…", "area": "estudo",
  "when": "hoje",               // derivado de Horizon + DueDate, pra UI não mudar
  "dueDate": "2026-12-12", "time": "14:00",
  "reminder": 15, "estimate": 30, "notes": "…",
  "total": 3, "done": 1, "completed": false,
  "recurrence": "nao", "order": 4
}

// NewRoutine (POST /routines)
{ "name": "Manhã que funciona", "schedule": "semanal", "days": ["mon","wed","fri"], "items": ["Remédio","Café"] }
```

### Validação (400)

| Campo | Regra |
|---|---|
| `email` | formato válido, ≤ 254, único (409 se já existe no register) |
| `password` | ≥ 8 caracteres, ≤ 128 |
| nome do usuário | 1–60 |
| `timeZone` | fuso do aparelho, enviado pelo app sem perguntar (ex.: `America/Sao_Paulo`); fuso desconhecido = 400 |
| `title` / `name` | 1–200, sem só espaço |
| `total` | 1–20 ou ausente |
| `time` | `HH:mm` válido |
| `reminder` | 0–1440; descartado sem `time` |
| `estimate` | 1–600 |
| `notes` | ≤ 2000 |
| rotina `items` | 1–30 itens, cada um 1–100 |
| `step` em tarefa concluída | 409 |
| `PATCH`/ações em dia passado | 409 (passado é só leitura) |

.NET 10 tem validação nativa pra minimal API (`builder.Services.AddValidation()` + DataAnnotations
nos records) — dá conta disso sem FluentValidation.

---

## 5. Decisões técnicas (recomendação)

| Tema | Escolha | Por quê |
|---|---|---|
| Estilo | **Minimal API** com `MapGroup` por feature (`/tasks`, `/routines`…) e `TypedResults` | Já é o template; menos cerimônia que controllers, bom pra aprender o pipeline. |
| Estrutura | Por feature: `Features/Auth`, `Features/Tasks`, `Features/Routines`, `Features/Days`, mais `Infrastructure/` (EF, tokens, relógio) e `Jobs/` | Mexer numa funcionalidade = mexer numa pasta. Decidir na fase 0 se vira solução com vários projetos (Api / Domain / Infrastructure) pra praticar fronteiras. |
| Banco | PostgreSQL (Docker no dev) + EF Core + Npgsql | Migrations, `jsonb`, `DateOnly`/`TimeOnly` nativos. |
| Auth | **JWT** (`Microsoft.AspNetCore.Authentication.JwtBearer`) de 15 min + **sessão própria** com refresh token girado (tabela `Session`) + `PasswordHasher<User>` do Identity | O `MapIdentityApi` pronto não dá sessão por aparelho, revogação nem a regra de 30 dias por inatividade do jeito que queremos; escrever isso é justamente a parte instrutiva. |
| Usuário atual | `ICurrentUser` (lê o `sub` do token) injetado no `DbContext` | Base do filtro global por usuário. |
| Isolamento | Query filter global no EF: `e.UserId == currentUser.Id && e.DeletedAt == null` | Esquecer um `Where` não vaza dado de outro perfil. |
| Relógio | `TimeProvider` injetado (nativo do .NET 8+) | Testar "30 dias depois" e "virou o dia" sem esperar. |
| Segredos | Chave do JWT em User Secrets (dev) / variável de ambiente (prod), nunca no `appsettings.json` | Chave vazada = qualquer um gera token válido. |
| Docs | `AddOpenApi()` (já no template) + Scalar UI em dev | Testar endpoints pelo navegador. |
| Erros | `AddProblemDetails()` + `UseExceptionHandler()` | Formato padrão que o app trata num lugar só. |
| Rate limit | `AddRateLimiter` com políticas nomeadas → 429 com `Retry-After` | Middleware nativo. Políticas: **`auth`** 5 req/min por IP+e-mail (login/register, contra força bruta); **`refresh`** 10/min por IP; **`api`** token bucket 120/min por usuário (protege de loop do app). |
| Ids | `Guid` gerado pelo **app** no `POST` | Retry de rede não duplica tarefa (idempotente). |
| Exclusão | Soft delete (`DeletedAt`) + query filter global no EF | Fila offline não "ressuscita" tarefa apagada; dá pra desfazer exclusão no futuro. |
| Datas | `DateOnly` pra dia, `TimeOnly` pra horário, `DateTimeOffset` pra carimbos, fuso do usuário em `User.TimeZone` | "Hoje" depende do fuso, não do servidor (UTC). |
| Testes | xUnit + `WebApplicationFactory` — 1 teste de integração por grupo de endpoint | Cobre rota + validação + banco de uma vez. |
| Mensageria | **RabbitMQ** (Docker no dev) + **MassTransit**; alternativa: Azure Service Bus (MassTransit troca o transporte por configuração) | Retry, dead letter e consumidor prontos; é o que mais aparece em vaga .NET. Ver licença na seção 7. |
| Entrega garantida | **Outbox** na API: notificação gravada na mesma transação da tarefa, job publica depois | Nunca grava a tarefa e perde o aviso (ou avisa de tarefa que deu rollback). |

### Riscos de endpoint e rate limit (lado do app)

- **Tokens no aparelho**: `expo-secure-store` (Keychain/Keystore), nunca AsyncStorage.
- **Refresh concorrente**: várias chamadas recebendo 401 juntas não podem disparar vários refresh — com rotação, o 2º usaria token já girado e **derrubaria a sessão** (reuso). Um único refresh em andamento; as outras chamadas esperam por ele.
- **401 depois do refresh falhar** = sessão morta: limpar tokens e cache do usuário e ir pro login. Nunca ficar em loop refresh → 401 → refresh.
- **Base URL** em `EXPO_PUBLIC_API_URL` (dev ≠ prod), nunca hardcoded. Celular físico não enxerga `localhost` do Mac: em dev usar o IP da rede (`http://192.168.x.x:5025`) e a API ouvindo em `0.0.0.0` (`launchSettings.json` hoje só escuta `localhost`).
- **HTTP em dev**: iOS bloqueia HTTP sem exceção do ATS; Android exige `usesCleartextTraffic` em dev. Em prod, só HTTPS.
- **Sem refetch a cada toque**: checkbox, "Concluí uma", "Depois" fazem update otimista + 1 chamada. A tela Hoje usa só `GET /today` + `GET /days`.
- **Retry**: GET com backoff exponencial; mutações com fila e reenvio (ids do cliente tornam isso seguro). Respeitar `Retry-After` no 429.
- **Toques repetidos rápidos** ("Concluí uma" 3× seguidas): mandar em sequência, não em paralelo, ou o `step` pode chegar fora de ordem.

---

## 6. Jobs em segundo plano

Um `BackgroundService` com `PeriodicTimer` (a cada 5 min) resolve tudo, olhando o fuso de cada usuário:

1. **Fechamento do dia** (passou da meia-noite no fuso do usuário):
   - grava o `DayLog` de ontem (total, feitas, cópia dos itens);
   - tarefas `Dia` pendentes de ontem **rolam pra hoje** (`DueDate = hoje`) — nada some, nada vira culpa;
   - `Semana` que passou do domingo rola pra semana nova.
2. **Rotinas**: pra cada rotina ativa cujo dia bate (`Schedule` + `Days`), cria as tarefas do dia a partir dos `Items` com `RoutineId`. Idempotente por `(routineId, dueDate, item)`.
3. **Sessões**: apaga sessões vencidas ou revogadas há mais de 30 dias (a expiração em si não precisa de job — é checada no refresh).
4. **Outbox** (a cada ~15 s, separado do de 5 min): publica as notificações vencidas na fila (seção 7).

Se ficar pesado: Quartz.NET ou Hangfire. Pra um usuário, `BackgroundService` sobra.

---

## 7. Notificações (serviço próprio, com fila)

Lembrete de tarefa (`time - reminder`) e, quando rotina tiver horário, o início dela, chegam por
**push enviado pelo servidor**. Exagero pra uso pessoal, de propósito: é a peça de portfólio.

### Fluxo

```text
App ──PATCH /tasks──▶ API ──(mesma transação)──▶ tasks + outbox_messages
                                                        │
                                job Outbox (a cada ~15 s, AvailableAt <= agora)
                                                        ▼
                                            RabbitMQ: SendPushNotification
                                                        ▼
                              UmPorVez.Notifications.Worker (consumidor)
                                     │ idempotência · retry · dead letter
                                     ▼
                              Expo Push API ──▶ APNs / FCM ──▶ celular
```

### Peças

- **Outbox (API)**: tabela `OutboxMessage { Id, Type, Payload (jsonb), AvailableAt, ProcessedAt?, Attempts, Error? }`.
  Criar/editar tarefa com horário e lembrete grava a linha com `AvailableAt = início - reminder`
  (no fuso do usuário) **na mesma transação**. Editar, concluir ou excluir a tarefa cancela a linha
  ainda não publicada. O `Id` da linha vira o `NotificationId` da mensagem.
- **Job Outbox**: lê lotes com `FOR UPDATE SKIP LOCKED` (duas instâncias não publicam a mesma), publica
  e marca `ProcessedAt`. Se o RabbitMQ estiver fora, a linha fica e sai na próxima volta.
  O MassTransit tem outbox próprio pro EF Core, mas ele publica na hora; aqui precisa de "publicar
  às 14h45", por isso a tabela é nossa e o MassTransit só faz o envio.
- **Fila**: RabbitMQ com MassTransit. Mensagem `SendPushNotification { NotificationId, UserId, PushToken, Title, Body, Data }`.
  Token vai na mensagem pra o worker não precisar do banco da API.
- **Worker** (`UmPorVez.Notifications.Worker`, processo separado, Worker Service do .NET): consome e chama o Expo.
  - **Idempotência**: tabela `processed_notifications` no banco do worker; `NotificationId` já visto = ignora. Fila entrega "pelo menos uma vez".
  - **Retry**: falha transitória (timeout, 5xx, 429) → retry com backoff exponencial do MassTransit (ex.: 3 imediatas + redelivery em 1, 5, 15 min).
  - **429**: respeita `Retry-After` se vier; Expo limita por projeto (hoje ~600 notificações/s), longe do nosso uso, mas o tratamento entra igual.
  - **Dead letter**: esgotou o retry ou erro permanente → vai pra `_error` com o motivo. Nada some calado.
  - **Lote**: Expo aceita até 100 mensagens por chamada; com um usuário quase sempre é 1, mas o cliente já agrupa.
- **Recibos do Expo**: o envio devolve um *ticket*; o resultado real vem depois em `/push/getReceipts`
  (consultar ~15 min depois). Job no worker consulta os tickets pendentes. Recibo `DeviceNotRegistered`
  = token morto → publica `PushTokenInvalidated` → a API limpa `Session.PushToken`. Outros erros de recibo vão pro log.
- **Token do aparelho**: guardado na `Session` (um por aparelho). Logout revoga a sessão e o push some junto.
  Push token não é segredo, mas o **access token do Expo** (envio com segurança reforçada) é: User Secrets / variável de ambiente.
- **Observabilidade**: `NotificationId` como correlation id em todo log, da API ao recibo.

### Riscos de endpoint e rate limit

- Base URL do Expo (`https://exp.host/--/api/v2/push/send`) em configuração, não espalhada no código.
- Sem envio em loop: um aviso por tarefa; editar o horário cancela o anterior antes de gravar o novo.
- Retry só pra erro transitório. `DeviceNotRegistered` e payload inválido não repetem (iriam pra dead letter à toa).
- Health check do worker e do RabbitMQ no `/health`.

### Decisão a confirmar: lembrete local como fallback

Proposta: o app **também** agenda o lembrete local (`expo-notifications`) só quando a pessoa está
offline ou sem permissão de push, e cancela o local quando a API confirma o agendamento. Mais simples:
só push, sem fallback. Decidir antes da fatia de notificações.

### Licença do MassTransit

A v9 do MassTransit é comercial; a v8 continua open source (Apache 2.0). Pra projeto pessoal, usar a
v8 fixada em `Directory.Packages.props`. Se virar problema: Wolverine ou `RabbitMQ.Client` direto
(mais código, mais aprendizado). Decidir na fatia.

### Arquitetura e specs

- Novo projeto `src/UmPorVez.Notifications.Worker` (referencia Application e Infrastructure ou só um
  contrato de mensagens compartilhado). **Muda a tabela da constituição** — atualizar quando a fatia for escrita.
- Testes: MassTransit Test Harness pro consumidor; Testcontainers com RabbitMQ na integração; Expo
  simulado com `HttpMessageHandler` falso (nunca chamar o Expo de verdade no teste).
- Ordem: **última etapa (007)**, com tarefas e app já conectados. Primeiro a infra com
  `POST /dev/notify-me` (fila, worker, retry, dead letter, recibos); depois os lembretes de tarefa.

---

## 8. Pendências e inconsistências encontradas

| # | O quê | Proposta |
|---|---|---|
| P1 | Reabrir tarefa com atividades mantém `done = total` → aparece "3 de 3 feitas" mas pendente (dá pra ver no card AGORA). | Ao reabrir: `done = total - 1` (ou 0). Decidir antes de portar a regra. |
| P2 | "Limpar concluídas" apaga de verdade, mas agora as feitas ficam na lista como histórico do dia. | Virar "arquivar": some das listas, continua no `DayLog`/dias. Ou remover o botão depois do fechamento diário existir. |
| P3 | `Routine.days` é texto livre. | `DayOfWeek[]` + seletor de dias na Nova rotina. |
| P4 | Tarefa tem "Rotina" (recorrência) e existe a aba Rotinas — dois jeitos de repetir. | Recorrência da tarefa vira regra (`schedule` + `days`) processada pelo mesmo job das rotinas; ou tirar o campo da Nova tarefa. |
| P5 | "Toda semana" na tarefa não diz qual dia. | Usar o dia da criação/`DueDate` como dia da semana. |
| P6 | Não existe tela de editar tarefa, editar/excluir rotina, nem editar nome. | Endpoints já previstos; UI entra depois. |
| P7 | "Restaurar exemplo" não faz sentido com dados reais. | `/dev/seed` só em Development; esconder no app em produção. |
| P10 | Linha "Google Agenda" no Eu e origem "Google Agenda" nas tarefas de exemplo. | Remover do app (fora do escopo). |
| P11 | Sem "esqueci a senha" nem confirmação de e-mail. | Fora por enquanto; exige envio de e-mail (SMTP/serviço). |
| P12 | Cadastro novo começa vazio. | Tela Hoje já tem estado vazio; avaliar criar 1 tarefa de boas-vindas no register. |
| P13 | Lembrete local como fallback do push? | Ver seção 7. Recomendação: fallback só offline/sem permissão. |
| P14 | MassTransit v9 é comercial. | v8 open source fixada; alternativa Wolverine ou `RabbitMQ.Client`. |
| P8 | Histórico é fake (`seedHistory`). | Sai quando `GET /days` existir. |
| P9 | `currentTaskId` vive no app. | Servidor guarda e calcula o "agora" em `GET /today`. |

---

## 9. Fases de implementação

Um detalhe de cada vez: cada fase termina com a API rodando, testada e documentada no OpenAPI.

| Fase | Entrega | Aprende de .NET |
|---|---|---|
| 0 | Limpar template (`weatherforecast`), estrutura de pastas/projetos, `/health`, Scalar, ProblemDetails, versionamento `/v1` | Pipeline, middleware, `Program.cs`, DI |
| 1 | EF Core + Postgres (docker compose), `User` + `Session`, primeira migration | DbContext, migrations, configuração de entidade |
| 2 | **Auth**: register, login, refresh com rotação e janela de 30 dias, logout, `ICurrentUser`, rate limit de auth | JwtBearer, `PasswordHasher`, `TimeProvider`, rate limiter |
| 3 | Tarefas por usuário: `GET /today`, CRUD, `step/finish/defer`, `current-task`, filtro global por usuário, validação | `MapGroup`, `TypedResults`, query filters, validação nativa |
| 4 | App: telas Entrar/Cadastro, `expo-secure-store`, cliente HTTP com refresh único, React Query, Sair no Eu | — (lado app) |
| 5 | Dias: `GET /days`, `GET /days/{date}`, job de fechamento + `DayLog` | `BackgroundService`, fuso horário |
| 6 | Rotinas: CRUD por usuário + job que gera tarefas | `jsonb`, idempotência |
| 7 | **Notificações**. API: RabbitMQ no docker compose, worker separado, outbox, `PUT/DELETE /me/push-token`, `POST /dev/notify-me`, retry + backoff, dead letter, idempotência, recibos do Expo, lembrete grava/cancela na outbox. App: registrar push token, tocar na notificação abre a tarefa, fallback local (se confirmado) | Worker Service, MassTransit, outbox, `SKIP LOCKED`, `HttpClient` resiliente |
| — | Rate limit `api`, testes de integração (inclusive "usuário A não vê dado do B" e "sessão expira após 30 dias ociosa") | Vão junto de cada fase, não no fim |
