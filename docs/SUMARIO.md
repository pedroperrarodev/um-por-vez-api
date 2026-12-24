# Um por Vez — o caminho em 8 etapas

Comece por aqui. Este documento junta os planos da API e do app numa ordem só.

**Uma numeração só:** a etapa 3 é a Fase 3 do mapeamento e será a pasta `specs/003-...`.

| Etapa | O que passa a funcionar | Onde mexe | Depende de | Situação |
|---|---|---|---|---|
| **0. Fundação** | A API liga, responde e tem testes | API | nada | Falta o teste no celular |
| **1. Banco** | A API tem onde guardar dados | API | 0 | Spec escrita, aguardando revisão |
| **2. Login** | Criar conta, entrar, sair e continuar logado | API | 1 | A fazer |
| **3. Tarefas** | Criar, concluir, adiar e excluir, cada um vendo só as suas | API | 2 | A fazer |
| **4. App conectado** | O app usa conta e tarefas de verdade | App | 2 e 3 | A fazer |
| **5. Dias** | Histórico real e virada do dia | API e app | 3 e 4 | A fazer |
| **6. Rotinas** | Rotinas criam as tarefas do dia sozinhas | API e app | 3 e 4 | A fazer |
| **7. Notificações** | O lembrete chega com o app fechado | API e app | 3 e 4 | A fazer |

```text
0 Fundação → 1 Banco → 2 Login → 3 Tarefas → 4 App conectado ─┬→ 5 Dias
                                                              ├→ 6 Rotinas
                                                              └→ 7 Notificações
```

Até a 4, cada etapa precisa da anterior. Depois dela, 5, 6 e 7 podem trocar de ordem.

## Cada etapa

### 0. Fundação

- **API:** projeto em camadas, erros num formato só, `/health`, documentação em `/scalar`, testes.
- **Pronto quando:** `/health` abre no navegador do celular.
- **Detalhes:** [spec](../specs/000-fundacao/spec.md) · [tarefas](../specs/000-fundacao/tasks.md)

### 1. Banco

- **API:** Postgres no Docker e as tabelas de usuário e sessão.
- **Pronto quando:** um comando cria as tabelas e os testes gravam e leem nelas.
- **Detalhes:** [spec](../specs/001-banco/spec.md) · [plano](../specs/001-banco/plan.md) · [tarefas](../specs/001-banco/tasks.md)

### 2. Login

- **API:** cadastro, entrar, renovar a sessão e sair. Limite de tentativas contra quem tenta adivinhar senha.
- **Regra principal:** quem usa o app continua logado; 30 dias parado, precisa entrar de novo.
- **Pronto quando:** dá para fazer o ciclo inteiro pelo `/scalar`.
- **Detalhes:** [mapeamento](MAPEAMENTO.md) §2.1 (regras), §4 (rotas), §5 (segurança)

### 3. Tarefas

- **API:** tudo que as telas Hoje, Tarefas, Nova tarefa e Foco fazem hoje, agora no servidor.
- **Regra principal:** um usuário nunca vê a tarefa do outro.
- **Ainda não:** o lembrete é salvo, mas só avisa na etapa 7.
- **Pronto quando:** dá para criar, concluir e adiar pelo `/scalar`, com dois usuários separados.
- **Detalhes:** [mapeamento](MAPEAMENTO.md) §2.2 a §2.5 e §2.7 (regras), §4 (rotas e validação)

### 4. App conectado

- **App:** telas Entrar e Cadastro, botão Sair, e as telas de tarefa usando a API no lugar da memória.
- **Sai do app:** Google Agenda. "Restaurar exemplo" fica só em desenvolvimento.
- **Pronto quando:** fechar e abrir o app mantém o login e as tarefas, no iOS e no Android.
- **Detalhes:** [plano do app](../../um-por-vez/docs/PLANO-IMPLEMENTACAO.md) §2.1 a §2.4 e §2.7 (telas), §3 (riscos), §4 (conta e sessão)

### 5. Dias

- **API:** à meia-noite do usuário, guarda como foi o dia e passa o que ficou pendente para o dia seguinte. Também limpa sessões antigas.
- **App:** a faixa da semana e os dias passados mostram dados reais.
- **Pronto quando:** o dia vira e a pendência de ontem aparece hoje.
- **Detalhes:** [mapeamento](MAPEAMENTO.md) §2.6 e §6 · [plano do app](../../um-por-vez/docs/PLANO-IMPLEMENTACAO.md) §2.1

### 6. Rotinas

- **API:** guarda as rotinas e cria as tarefas do dia a partir delas.
- **App:** telas Rotinas e Nova rotina usando a API, com escolha dos dias da semana.
- **Pronto quando:** uma rotina ativa vira tarefa no dia certo, sem duplicar.
- **Detalhes:** [mapeamento](MAPEAMENTO.md) §2.8 e §6 · [plano do app](../../um-por-vez/docs/PLANO-IMPLEMENTACAO.md) §2.5 e §2.6

### 7. Notificações

- **API:** fila de envio e um programa separado que manda os avisos.
- **App:** pede permissão no primeiro lembrete; tocar no aviso abre a tarefa.
- **Pronto quando:** o lembrete chega com o app fechado.
- **Detalhes:** [mapeamento](MAPEAMENTO.md) §7 · [plano do app](../../um-por-vez/docs/PLANO-IMPLEMENTACAO.md) §5

## Decisões que você precisa tomar

Cada uma só precisa de resposta antes da etapa indicada.

| Antes da etapa | Pergunta | Sugestão | Código |
|---|---|---|---|
| 3 | Reabrir tarefa "3 de 3" mostra quanto? | Voltar para "2 de 3" | P1 |
| 3 | "Limpar concluídas" apaga ou esconde? | Esconder da lista e manter no histórico | P2 |
| 3 | O campo "Rotina" da tarefa continua, se já existe a aba Rotinas? | Tirar da tarefa; repetir fica só na aba Rotinas. Aí a P5 deixa de existir | P4, P5 |
| 3 | Antes da etapa 5, o que acontece com a pendência de ontem? | A tela Hoje já inclui as atrasadas; senão elas somem da lista | novo |
| 4 | O que mostrar em Rotinas e no histórico enquanto 5 e 6 não chegam? | Esconder, para não misturar exemplo com dado real | novo |
| 4 | Conta nova começa vazia? | Sim, a tela Hoje já trata lista vazia | P12 |
| 7 | Avisar pelo próprio celular quando estiver sem internet? | Sim, só nesse caso | P13 |
| 7 | Qual versão do MassTransit (biblioteca da fila)? | A v8, gratuita | P14 |

## Custos

Tudo que está planejado roda de graça no seu Mac e no celular. Quatro cuidados:

- **Aviso no iPhone** pelo servidor exige conta paga da Apple. No Android é gratuito.
- **MassTransit:** a v9 é paga; usar a v8.
- **Azure Service Bus** aparece no mapeamento como alternativa, mas é pago. Não usar.
- **EAS Build** tem limite grátis por mês. Compilar no próprio Mac não tem.

Colocar a API na internet ainda não está planejado.

## Qual documento abrir

| Quero saber... | Abra |
|---|---|
| O que vem agora e em que ordem | este sumário |
| O que falta na etapa atual | `tasks.md` da etapa, em `specs/` |
| Como uma regra funciona, ou qual rota usar | [MAPEAMENTO](MAPEAMENTO.md) |
| O que cada botão do app faz | [PLANO-IMPLEMENTACAO](../../um-por-vez/docs/PLANO-IMPLEMENTACAO.md) |
| As regras de arquitetura e código | [constituição](../specs/constitution.md) |

### Se encontrar um código nos outros documentos

- **T1, T2...** são os passos dentro de uma etapa. Recomeçam em cada uma.
- **P1, P2...** são dúvidas em aberto (mapeamento §8).
- **F1, F2...** são funcionalidades do app (mapeamento §1):

| Etapa | Funcionalidades |
|---|---|
| 2 | F22 a F25 (lado da API) |
| 3 | F1 a F11, F18, F26 |
| 4 | F17, F19, F20, F22 a F26 (lado do app) |
| 5 | F12, F13 |
| 6 | F14 a F16 |
| 7 | F21, F27 |
