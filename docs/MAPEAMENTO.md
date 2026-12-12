# Um por Vez API — mapeamento completo

Tudo que o app (`um-por-vez`) faz hoje, traduzido em regra de negócio, modelo e endpoint. Serve de
roteiro pra implementar a API em .NET 10 / C#. O lado visual (botão por botão) está em
`um-por-vez/docs/PLANO-IMPLEMENTACAO.md`; aqui fica o lado do servidor.

Hoje o app roda 100% local (`src/store.tsx`, `useReducer` em memória). Cada ação do reducer vira uma
chamada da API — a tabela da seção 4 é o "de/para".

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
| F19 | Restaurar exemplo | Eu | `reset` |
| F20 | Google Agenda (só aviso) | Eu | — |
| F21 | Lembrete antes do horário (salva, não notifica) | Nova tarefa | campo `reminder` |

### Só cliente (não vão pra API)

Tab bar com gota e swipe, animações, modal de horário/notas (rascunho local até salvar), saudação
por horário, marca d'água, filtros visuais. Nada disso precisa de endpoint.

---

## 2. Regras de negócio (como o app se comporta hoje)

Essas regras estão no reducer e **precisam morar no servidor** — o app passa a só refletir.

### Tarefa

- **Título** obrigatório, `trim()`. Sugestão de limite: 1–200 caracteres.
- **Atividades (`total`)**: opcional, 1–20. Sem `total` = tarefa sem contagem.
- **`done`**: atividades feitas, `0 ≤ done ≤ total`.
- **Horário (`time`)**: opcional, `HH:mm`, passos de 15 min na UI (servidor aceita qualquer minuto).
- **Lembrete (`reminder`)**: minutos antes do horário — `0, 5, 15, 30, 60`. **Só existe com `time`**; sem horário, o servidor zera.
- **Estimativa (`estimate`)**: minutos, `15, 30, 45, 60, 90` na UI. Só informativo, sem timer.
- **Notas**: texto livre opcional. Sugestão: até 2000 caracteres.
- **Área**: `estudo | trabalho | pessoal`.
- **Origem (`source`)**: `manual` ou `google` (Google entra em "Com horário", ver seção 7).

### Ações sobre a tarefa

| Ação | Regra atual |
|---|---|
| Concluir (toggle on) | `completed = true`; se tem `total`, `done = total`. |
| Reabrir (toggle off) | `completed = false`; **`done` fica como estava** (ver pendência P1). |
| Step ("Concluí uma") | `done = min(done + 1, total ?? 1)`; conclui quando `done >= (total ?? 1)`. Sem `total`, um step já conclui. |
| Finish | `completed = true`, `done = total ?? done`. |
| Defer ("Depois") | Vai pro **fim da fila** (`order = max + 1`); se era a atual, deixa de ser. |
| Focus (tocar na linha) | Vira a tarefa atual (`currentTaskId`). |
| Delete | Remove; se era a atual, limpa `currentTaskId`. |

### Tarefa "AGORA"

```text
pendentes de hoje (ordem da fila)
→ a escolhida pelo usuário (currentTaskId), se ainda pendente
→ senão a 1ª pendente sem horário
→ senão a 1ª pendente
```

Recomendação: o servidor guarda `currentTaskId` e **calcula** o "agora" no `GET /today`, pra
app e futuras notificações usarem a mesma regra.

### Ordem das listas

- **Fila de hoje**: campo `order` (inteiro). Defer = vai pro fim. Nova tarefa = fim.
- **Com horário**: ordenado por `time`.
- **Feitas sempre no fim** da seção (ordenação estável: o resto mantém a ordem).

### Dias e histórico

- Dia = data local do usuário (`YYYY-MM-DD`), **no fuso dele** (guardar `timeZone` no usuário, ex.: `America/Sao_Paulo`).
- **Passado é só leitura** (comentário do store: "o passado não se edita").
- Faixa da semana precisa, por dia: `done`, `total`.
- Hoje o histórico é gerado de exemplo (`seedHistory`) — some com a API.

### "Quando?" (`when`)

Hoje é rótulo (`hoje | amanha | semana | algum-dia`) e **não anda com o calendário**: uma tarefa
"Amanhã" continua "Amanhã" pra sempre. Com a API vira data real (seção 3).

### Rotinas

- Nome obrigatório + **pelo menos 1 item**.
- Repetição: `todos-os-dias | semanal | fim-de-semana`. `days` hoje é **texto livre** ("Seg, Qua e Sex").
- Ícone escolhido automático: fim de semana → `house`, resto → `sun`.
- Nova rotina nasce **ativa**. Pausada aparece esmaecida.
- Texto da tela promete: "O app coloca as tarefas na sua lista sozinho" — **ainda não acontece** (job da seção 6).

### Tarefa com "Rotina" (recorrência)

A tarefa tem `recurrence: nao | semanal | fim-de-semana`. Hoje só salva o rótulo; não repete.
Sobrepõe o conceito de Rotina (ver pendência P4).

---

## 3. Modelo de domínio (proposta em C#)

```csharp
public enum Area { Estudo, Trabalho, Pessoal }
public enum Horizon { Dia, Semana, AlgumDia }        // substitui o "Quando?"
public enum TaskSource { Manual, Google }
public enum RoutineSchedule { TodosOsDias, Semanal, FimDeSemana }

public class User
{
    public Guid Id { get; set; }
    public string Name { get; set; } = "";
    public string TimeZone { get; set; } = "America/Sao_Paulo";
    public Guid? CurrentTaskId { get; set; }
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
    public TaskSource Source { get; set; }
    public string? ExternalId { get; set; }            // id do evento no Google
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

public class Device                                    // push (fase 7)
{
    public string ExpoPushToken { get; set; } = "";
    public Guid UserId { get; set; }
    public string Platform { get; set; } = "";        // ios | android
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
Índices: `tasks (user_id, due_date)`, `tasks (user_id, completed_at)`, único em
`tasks (user_id, source, external_id)` pro sync do Google ser idempotente.

---

## 4. Endpoints

Todas as rotas exigem usuário autenticado (exceto `/auth/*` e `/health`). Respostas de erro em
`ProblemDetails` (`application/problem+json`).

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
| Eu (abrir) | GET | `/me` | `{ name, timeZone, stats: { doneToday, totalToday, activeRoutines }, google: { connected } }` |
| Eu → Limpar concluídas | POST | `/tasks/clear-completed` | 204 (ver pendência P2) |
| Eu → Restaurar exemplo | POST | `/dev/seed` | **só em Development**; em produção some do app |
| Eu → Google Agenda | GET/POST/DELETE | `/integrations/google` · `/connect` · `/sync` | seção 7 |

### Ainda sem tela (já previstos, entram quando a UI existir)

| Rota | Pra quê |
|---|---|
| `PATCH /me` `{ name, timeZone }` | Editar nome (hoje fixo "Pedro") |
| `PATCH /tasks/{id}` (demais campos) | Tela de editar tarefa — não existe ainda |
| `PATCH /routines/{id}` (nome, itens, dias) · `DELETE /routines/{id}` | Editar/excluir rotina — não existe ainda |
| `POST /devices` · `DELETE /devices/{token}` | Push (fase 7) |
| `GET /health` | Monitoramento / deploy |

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
  "recurrence": "nao", "source": "manual", "order": 4
}

// NewRoutine (POST /routines)
{ "name": "Manhã que funciona", "schedule": "semanal", "days": ["mon","wed","fri"], "items": ["Remédio","Café"] }
```

### Validação (400)

| Campo | Regra |
|---|---|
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
| Estrutura | `Features/Tasks/TaskEndpoints.cs`, `Features/Routines/…`, `Data/AppDbContext.cs`, `Jobs/…` | Uma pasta por feature, sem camadas de repository/service vazias. |
| Banco | PostgreSQL (Docker no dev) + EF Core + Npgsql | Migrations, `jsonb`, `DateOnly`/`TimeOnly` nativos. |
| Auth | ASP.NET Core Identity com `MapIdentityApi<User>()` (bearer token) | Vem pronto no framework: register/login/refresh sem escrever JWT na mão. Login social depois. |
| Docs | `AddOpenApi()` (já no template) + Scalar UI em dev | Testar endpoints pelo navegador. |
| Erros | `AddProblemDetails()` + `UseExceptionHandler()` | Formato padrão que o app trata num lugar só. |
| Rate limit | `AddRateLimiter` (fixed window por usuário, ex.: 120 req/min) → 429 com `Retry-After` | Middleware nativo; protege de loop acidental do app. |
| Ids | `Guid` gerado pelo **app** no `POST` | Retry de rede não duplica tarefa (idempotente). |
| Exclusão | Soft delete (`DeletedAt`) + query filter global no EF | Fila offline e sync do Google não "ressuscitam" tarefa apagada. |
| Datas | `DateOnly` pra dia, `TimeOnly` pra horário, `DateTimeOffset` pra carimbos, fuso do usuário em `User.TimeZone` | "Hoje" depende do fuso, não do servidor (UTC). |
| Testes | xUnit + `WebApplicationFactory` — 1 teste de integração por grupo de endpoint | Cobre rota + validação + banco de uma vez. |

### Riscos de endpoint e rate limit (lado do app)

- **Base URL** em `EXPO_PUBLIC_API_URL` (dev ≠ prod), nunca hardcoded. Celular físico não enxerga `localhost` do Mac: em dev usar o IP da rede (`http://192.168.x.x:5025`) e a API ouvindo em `0.0.0.0` (`launchSettings.json` hoje só escuta `localhost`).
- **HTTP em dev**: iOS bloqueia HTTP sem exceção do ATS; Android exige `usesCleartextTraffic` em dev. Em prod, só HTTPS.
- **Sem refetch a cada toque**: checkbox, "Concluí uma", "Depois" fazem update otimista + 1 chamada. A tela Hoje usa só `GET /today` + `GET /days`.
- **Retry**: GET com backoff exponencial; mutações com fila e reenvio (ids do cliente tornam isso seguro). Respeitar `Retry-After` no 429.
- **Toques repetidos rápidos** ("Concluí uma" 3× seguidas): mandar em sequência, não em paralelo, ou o `step` pode chegar fora de ordem.

---

## 6. Jobs em segundo plano

Um `BackgroundService` com `PeriodicTimer` (a cada 5 min) resolve os três, olhando o fuso de cada usuário:

1. **Fechamento do dia** (passou da meia-noite no fuso do usuário):
   - grava o `DayLog` de ontem (total, feitas, cópia dos itens);
   - tarefas `Dia` pendentes de ontem **rolam pra hoje** (`DueDate = hoje`) — nada some, nada vira culpa;
   - `Semana` que passou do domingo rola pra semana nova.
2. **Rotinas**: pra cada rotina ativa cujo dia bate (`Schedule` + `Days`), cria as tarefas do dia a partir dos `Items` com `RoutineId`. Idempotente por `(routineId, dueDate, item)`.
3. **Push** (fase 7): tarefas com `Time - ReminderMinutes` chegando → Expo Push API em lote (≤ 100 por request), backoff em 429, apagar token com `DeviceNotRegistered`.

Se ficar pesado: Quartz.NET ou Hangfire. Pra um usuário, `BackgroundService` sobra.

---

## 7. Google Agenda

1. App abre OAuth (`expo-auth-session`), API troca o `code` por token e guarda o refresh token (criptografado, **nunca** no app).
2. `POST /integrations/google/sync` (ao abrir o app ou puxar pra atualizar) lista eventos do dia e faz upsert por `(Source = Google, ExternalId)`.
3. Eventos entram como tarefa com `Time`, seção "Com horário". Concluir no app não mexe no evento (somente leitura na v1).
4. Cota da Calendar API: sync sob demanda + `watch` (webhook), nunca polling curto.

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
| P8 | Histórico é fake (`seedHistory`). | Sai quando `GET /days` existir. |
| P9 | `currentTaskId` vive no app. | Servidor guarda e calcula o "agora" em `GET /today`. |

---

## 9. Fases de implementação

| Fase | Entrega | Aprende de .NET |
|---|---|---|
| 0 | Limpar template (`weatherforecast`), `/health`, Scalar, ProblemDetails, estrutura `Features/` | Pipeline, middleware, `Program.cs` |
| 1 | EF Core + Postgres (docker compose), `TaskItem` + `User`, primeira migration | DbContext, migrations, `DateOnly`/`TimeOnly` |
| 2 | Tarefas: `GET /today`, `GET/POST/PATCH/DELETE /tasks`, `step/finish/defer`, `current-task` + validação | `MapGroup`, `TypedResults`, validação nativa |
| 3 | Auth com Identity (`MapIdentityApi`), `UserId` em tudo | Identity, bearer token, `RequireAuthorization` |
| 4 | App consome a API: `src/api.ts`, React Query, `EXPO_PUBLIC_API_URL`, update otimista | — (lado app) |
| 5 | Dias: `GET /days`, `GET /days/{date}`, job de fechamento + `DayLog` | `BackgroundService`, fuso horário |
| 6 | Rotinas: CRUD + job que gera tarefas | `jsonb`, idempotência |
| 7 | Notificações: locais no app primeiro; depois `POST /devices` + push no job | `HttpClientFactory`, retry/backoff |
| 8 | Google Agenda | OAuth, segredos (User Secrets / env) |
| — | Rate limiter, testes de integração | Vão junto de cada fase, não no fim |

Antes da fase 4, o app pode ganhar persistência local (`@react-native-async-storage/async-storage`)
pra não perder dados no reload enquanto a API não está no ar.
