# Minhas Finanças — Testes

Repositório com os testes do sistema de controle de gastos residenciais. O código da aplicação não está incluso.

## Estrutura

```
backend/
  MinhasFinancas.Unit.Tests/
    Domain/           - PessoaTests, CategoriaTests
    Application/      - PessoaServiceTests, CategoriaServiceTests, TransacaoServiceTests
    DTOs/             - PessoaValidationTests
  MinhasFinancas.Integration.Tests/
    Fixtures/         - DatabaseFixture, ApiFactory
    Repositories/     - CascadeDeleteTests
    API/              - PessoasApiTests, CategoriasApiTests, TransacoesApiTests

frontend/
  src/unit/           - schemas.test.ts, formatters.test.ts (Vitest)
  src/e2e/            - pessoas.spec.ts, categorias.spec.ts, transacoes.spec.ts (Playwright)

bugs/
  BUG-001-data-ausente-na-criacao-de-transacao.md
  BUG-002-invalid-operation-retorna-500.md
  BUG-003-delete-pessoa-inexistente-retorna-204.md
  BUG-004-dominio-aceita-data-nascimento-futura.md
```

## Como rodar

### Backend (unitários + integração)

```bash
cd backend
dotnet test MinhasFinancas.Tests.sln -v normal
```

Separados:
```bash
dotnet test MinhasFinancas.Unit.Tests/
dotnet test MinhasFinancas.Integration.Tests/
```

> Os testes de integração precisam do código da aplicação em `../api/`.

### Frontend — unitários (Vitest)

```bash
cd frontend
npm install
npm run test:unit
```

### Frontend — E2E (Playwright)

Suba a aplicação primeiro:
```bash
# no repo da aplicação
docker-compose up
```

Depois:
```bash
cd frontend
npm install
npx playwright install
npm run test:e2e
```

Com UI visual: `npm run test:e2e:ui`

## Pirâmide de testes

A base é formada pelos unitários (7 classes), que testam domínio e serviços com mocks — rápidos e sem I/O. No meio ficam os de integração (4 classes), que sobem a API completa com WebApplicationFactory e SQLite in-memory. No topo, os E2E com Playwright cobrindo os fluxos críticos via browser.

O foco está nos unitários e integração por cobrirem as regras de negócio diretamente. Os E2E validam os cenários de bug e fluxo do usuário, mas dependem da aplicação rodando.

## Bugs encontrados

**BUG-001** — `TransacaoService.CreateAsync` não mapeia o campo `Data` no DTO de retorno. A resposta sempre volta com `0001-01-01`.

**BUG-002** — `TransacoesController` captura só `ArgumentException`. O domínio lança `InvalidOperationException` para menor com receita e categoria incompatível, resultando em 500 em vez de 400.

**BUG-003** — `DELETE /pessoas/{id}` com ID inexistente retorna 204. O repositório ignora silenciosamente a tentativa; o serviço nunca lança `KeyNotFoundException`.

**BUG-004** — A entidade `Pessoa` aceita `DataNascimento` futura sem validar. A API rejeita com 400 na camada HTTP, mas o domínio retorna `Idade` negativa sem erro.

Os testes que documentam os bugs são sufixados com `_DocumentandoBugXXX` e falham intencionalmente enquanto o bug existir.

## Tecnologias

- **xUnit + FluentAssertions + Moq** — padrão do ecossistema .NET para testes unitários e de integração
- **SQLite in-memory** — mais fiel que o EF InMemory provider por respeitar constraints de FK
- **WebApplicationFactory** — sobe a API completa sem servidor externo
- **Vitest** — integração nativa com Vite, API compatível com Jest
- **Playwright** — suporte multi-browser com API assíncrona
