# Um por Vez — sumário de implementação

Passo a passo curto, na ordem de fazer. Cada item aponta pro código que já existe nos planos:

- `T1`…`T12`: tasks da spec [000-fundacao](../specs/000-fundacao/tasks.md)
- `Fase N`: fases da seção 9 do [MAPEAMENTO](MAPEAMENTO.md)
- `F1`…`F27`: funcionalidades (MAPEAMENTO §1) · `P1`…`P14`: pendências (MAPEAMENTO §8)
- `MAP §x`: seção do [MAPEAMENTO](MAPEAMENTO.md) · `APP §x`: seção do [PLANO-IMPLEMENTACAO](../../um-por-vez/docs/PLANO-IMPLEMENTACAO.md)

Regra: nada é gratuito "até certo ponto" sem estar anotado na seção 13.

---

## 1. Fundação da API — `Fase 0` · spec 000

- Fixar SDK, props e pacotes centrais — `T1`
- Mover a API pra `src/`, limpar o template — `T2`
- Criar Domain, Application, Infrastructure e os projetos de teste, com a solution — `T3`, `T4`
- Registrar `AddApplication()` / `AddInfrastructure()` vazios — `T5`
- Erros num formato só (ProblemDetails, 404/500) — `T6`
- OpenAPI + Scalar só em Development — `T7`
- `GET /health` e grupo `/v1` — `T8`
- API ouvindo em `0.0.0.0:5025` pro celular — `T9`
- Testes de integração e build sem warning — `T10`, `T11`
- Teste manual no navegador e no celular — `T12`

## 2. Banco — `Fase 1`

- Postgres no docker compose; EF Core + Npgsql — MAP §5 (Banco)
- Entidades `User` e `Session`, primeira migration — MAP §3
- Índices de usuário e sessão — MAP §3 (Banco)

## 3. Funcionamento de acesso: geração de token e verificação — `Fase 2` · `F22`–`F25`

- Cadastro: e-mail único em minúsculas, senha ≥ 8, nome 1–60, hash com `PasswordHasher` — MAP §2.1 (Cadastro e login), MAP §4 (Validação)
- Login: erro genérico, nunca diz se o e-mail existe — MAP §2.1
- Gerar access token JWT de 15 min com `sub` = id do usuário; chave em User Secrets — MAP §5 (Auth, Segredos)
- Gerar refresh token opaco de 32 bytes, guardar só o SHA-256 na `Session` — MAP §2.1 (tabela de regras)
- Verificar o access token em toda rota protegida (`JwtBearer`) — MAP §5 (Auth)
- Refresh: valida o hash, gira o token, empurra `ExpiresAt` pra +30 dias — MAP §2.1 (diagrama)
- Reuso de token já girado revoga a sessão inteira — MAP §2.1
- Logout revoga só a sessão do aparelho — MAP §4 (Autenticação)
- `ICurrentUser` lendo o `sub` — MAP §5 (Usuário atual)
- Rate limit `auth` (5/min) e `refresh` (10/min) com 429 + `Retry-After` — MAP §5 (Rate limit)
- Testes: sessão expira após 30 dias ociosa (com `TimeProvider`) — MAP §9 (linha "—")

## 4. Isolamento por perfil — `Fase 2`/`Fase 3` · `F26`

- `UserId` sempre do token, nunca do corpo — MAP §2.1, constituição (Segurança)
- Query filter global por usuário + soft delete — MAP §5 (Isolamento, Exclusão)
- Recurso de outro usuário = 404 — MAP §2.1
- Teste "usuário A não vê dado do B" — MAP §9 (linha "—")

## 5. Serviço de notificações (infra) — `Fase 2.5` · `P13`, `P14`

- RabbitMQ no docker compose; MassTransit **v8** — MAP §7 (Peças, Licença)
- Push token na `Session`: `PUT/DELETE /me/push-token` — MAP §4 (Autenticação), MAP §7
- Tabela outbox + job que publica com `SKIP LOCKED` — MAP §7 (Peças), MAP §6 item 4
- Worker separado: idempotência, retry com backoff, 429, dead letter — MAP §7 (Peças)
- Recibos do Expo; `DeviceNotRegistered` limpa o token — MAP §7 (Peças)
- `POST /dev/notify-me` pra testar a fila inteira — MAP §4 (Ainda sem tela)
- Testes com Test Harness, Testcontainers e Expo falso — MAP §7 (Arquitetura e specs)
- Decidir fallback local (`P13`) e licença (`P14`) antes de começar — MAP §8

## 6. Tarefas por usuário — `Fase 3` · `F1`–`F11`

- CRUD com id gerado pelo app (idempotente) — MAP §4 (Tela por tela), MAP §5 (Ids)
- `GET /today` numa chamada só, com o "agora" calculado — MAP §2.4, `P9`
- `step`, `finish`, `defer`, `current-task` — MAP §2.3
- Ordem da fila e feitas no fim — MAP §2.5
- "Quando?" vira data real — MAP §2.7, MAP §3 (De/para)
- Validação nativa (400) e 409 em dia passado — MAP §4 (Validação)
- Lembrete grava/cancela na outbox — MAP §7, `F21`
- Decidir reabrir tarefa (`P1`) e "toda semana" (`P5`) — MAP §8

## 7. Gerenciamento de acesso do router para as telas (app) — `Fase 4`

- Telas `entrar` e `cadastro` fora das abas — APP §1 (Navegação)
- `Stack.Protected`: logado vê abas, deslogado só Entrar/Cadastro — APP §4
- Abrir o app: tem refresh salvo → refresh → abas; 401 → Entrar; sem rede → cache — APP §4
- Voltar do Android em Entrar fecha o app — APP §4
- Botão Sair no Eu — APP §2.7, `F25`

## 8. Cliente HTTP e sessão (app) — `Fase 4`

- Tokens no `expo-secure-store` — APP §4, MAP §5 (Riscos)
- Base URL em `EXPO_PUBLIC_API_URL` (IP do Mac em dev) — APP §3 (Riscos)
- Um único refresh em andamento; as outras chamadas esperam — APP §3 (Riscos)
- Refresh falhou → desloga e limpa cache, sem loop — MAP §5 (Riscos)
- Retry só em GET com backoff; mutações em fila sequencial; respeitar 429 — APP §3 (Riscos)
- Tela Entrar trata 429 do login — APP §3 (Riscos)
- Cache por `userId`, apagado no Sair — APP §4

## 9. Telas falando com a API (app) — `Fase 4`

- Trocar `useReducer` por `src/api.ts` + React Query — APP §3 (Ordem sugerida)
- Coluna "Com a API" de cada tela — APP §2.1 a §2.7
- Eu: nome do perfil (`F17`), limpar concluídas (`F18`, `P2`), seed só em dev (`F19`, `P7`), remover Google Agenda (`P10`)

## 10. Dias e histórico — `Fase 5` · `F12`, `F13`

- `GET /days` e `GET /days/{date}` — MAP §4 (Tela por tela)
- Job de fechamento do dia no fuso do usuário, grava `DayLog` — MAP §2.6, MAP §6 item 1
- Some o `seedHistory` do app — `P8`

## 11. Rotinas — `Fase 6` · `F14`–`F16`

- CRUD por usuário — MAP §4
- Dias da semana como lista, não texto — `P3`, APP §6
- Job que gera as tarefas do dia, idempotente — MAP §2.8, MAP §6 item 2
- Decidir recorrência da tarefa vs rotina — `P4`, MAP §2.9

## 12. Notificações no app — `Fase 7` · `F21`, `F27`

- Permissão só no primeiro lembrete — APP §5
- Pegar o Expo push token e mandar pra API — APP §5
- Canal Android "Lembretes"; tocar abre o foco — APP §5
- Fallback local, se `P13` for aprovado — APP §5
- Checklist de notificações — APP §7

## 13. Custos (tudo gratuito)

- Gratuito: .NET, Postgres e RabbitMQ em Docker local, EF Core, Scalar, xUnit, Testcontainers, MassTransit **v8**, Expo Push, Firebase (FCM) e build local (`npx expo run:android`).
- **Mudar nos planos**: Azure Service Bus aparece como alternativa (MAP §5, Mensageria) e é pago. Tirar ou marcar como "não usar".
- **Atenção**: push no iOS exige APNs, que precisa da conta Apple Developer paga. No gratuito, push só no Android (S25+); no iOS o fallback local (`P13`) cobre.
- **Atenção**: MassTransit v9 é comercial (`P14`). Fixar v8.
- **Atenção**: EAS Build tem cota grátis limitada por mês; build local não tem limite.
- Fora dos planos hoje: hospedar a API em produção. Rodar tudo local (Mac + celular na rede) é grátis.

## 14. Fechamento de cada fase

- Critérios da spec com teste, build sem warning, endpoint no Scalar, MAPEAMENTO atualizado — constituição (Pronto quando)
- Checklist por botão no iOS e no Android — APP §7
- Pendências visuais quando sobrar tempo — APP §6
