# 001 — Banco

## Por quê

Login e tarefas precisam guardar dados. Esta etapa liga a API a um banco e cria as duas primeiras
tabelas, usuário e sessão. Ainda sem rotas: quem usa isso é a etapa de login.

## Histórias

- Como dev, quero subir o banco com um comando, sem instalar nada além do Docker.
- Como dev, quero criar e atualizar as tabelas com um comando, com o histórico das mudanças no repositório.
- Como usuário, quero que meu e-mail identifique só a minha conta.
- Como usuário, quero ficar logado em mais de um aparelho ao mesmo tempo.

## Critérios de aceite

1. **Dado** o Docker aberto, **quando** subo o banco, **então** ele aceita conexões só do próprio computador.
2. **Dado** um banco vazio, **quando** aplico as migrations, **então** as tabelas de usuário e sessão são criadas.
3. **Dado** o banco parado e ligado de novo, **quando** consulto, **então** os dados continuam lá.
4. **Dado** um usuário salvo, **quando** busco pelo id, **então** recebo os mesmos dados.
5. **Dado** um e-mail já cadastrado, **quando** tento salvar outro usuário com ele, mesmo com maiúsculas diferentes, **então** o banco recusa.
6. **Dado** um usuário, **quando** salvo duas sessões para ele, **então** as duas existem.
7. **Dado** um usuário com sessões, **quando** ele é apagado, **então** as sessões dele somem junto.
8. **Dado** o ambiente de produção sem endereço de banco configurado, **quando** a API sobe, **então** ela para com uma mensagem clara.
9. **Dado** a solution, **quando** rodo `dotnet test`, **então** os testes usam um banco próprio, descartável, sem tocar no de desenvolvimento.

## Fora do escopo

- Cadastro, login, tokens e a regra dos 30 dias (002).
- API rodando em container: entra depois, no mesmo `compose.yaml`.
- Tabelas de tarefa, rotina e dias.
- Filtro global por usuário: entra com a primeira tabela que precisa dele.
- Tarefa atual do usuário e push token: entram com as funcionalidades que usam.
