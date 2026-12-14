# 000 — Fundação

## Por quê

Antes de qualquer funcionalidade, a API precisa de um esqueleto organizado em camadas, que rode,
se documente e responda erros num formato único. Tudo que vier depois encaixa aqui.

## Histórias

- Como dev, quero subir a API com um comando e saber se ela está viva.
- Como dev, quero navegar pelos endpoints numa página de documentação enquanto desenvolvo.
- Como app, quero receber qualquer erro sempre no mesmo formato.
- Como dev, quero acessar a API do celular físico na mesma rede.

## Critérios de aceite

1. **Dado** a API rodando, **quando** chamo `GET /health`, **então** recebo `200` com `{ "status": "ok" }`.
2. **Dado** uma rota que não existe, **quando** chamo, **então** recebo `404` em `application/problem+json`.
3. **Dado** um erro inesperado, **quando** acontece, **então** recebo `500` em `application/problem+json`, sem stack trace fora de Development.
4. **Dado** o ambiente Development, **quando** abro `/scalar`, **então** vejo a documentação; o OpenAPI fica em `/openapi/v1.json`.
5. **Dado** o ambiente Production, **quando** abro `/scalar` ou `/openapi/v1.json`, **então** recebo `404`.
6. **Dado** a solution, **quando** rodo `dotnet build`, **então** compila sem warnings e as referências entre projetos seguem a tabela da constituição.
7. **Dado** a solution, **quando** rodo `dotnet test`, **então** os testes passam.
8. **Dado** Development, **quando** chamo `http://<ip-do-mac>:5025/health` do celular, **então** recebo `200`.

## Fora do escopo

Banco, login, rate limit, qualquer rota de negócio.
