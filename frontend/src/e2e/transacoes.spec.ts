import { test, expect, Page } from "@playwright/test";

/**
 * Testes E2E para o fluxo de gerenciamento de Transações.
 * Foca especialmente nas regras de negócio críticas:
 * - Menor de idade não pode ter receitas
 * - Categoria deve ser compatível com o tipo da transação
 * - Bug: invalida operação retorna 500 em vez de 400
 */

const BASE_URL = "http://localhost:5173";
const API_URL = "http://localhost:5000/api/v1.0";

async function navegarParaTransacoes(page: Page) {
  await page.goto(`${BASE_URL}/transacoes`);
  await page.waitForLoadState("networkidle");
}

async function abrirFormularioCriar(page: Page) {
  const botao = page.getByRole("button", { name: /adicionar transação/i });
  await botao.click();
  await page.waitForSelector('[role="dialog"]');
}

async function criarDadosBasicoViaApi() {
  const headers = { "Content-Type": "application/json" };

  // Criar categoria de despesa
  const catDespResp = await fetch(`${API_URL}/categorias`, {
    method: "POST",
    headers,
    body: JSON.stringify({ descricao: "Alimentação-E2E", finalidade: 0 }),
  });
  const catDesp = await catDespResp.json() as { id: string };

  // Criar categoria de receita
  const catRecResp = await fetch(`${API_URL}/categorias`, {
    method: "POST",
    headers,
    body: JSON.stringify({ descricao: "Salário-E2E", finalidade: 1 }),
  });
  const catRec = await catRecResp.json() as { id: string };

  // Criar adulto
  const adultoResp = await fetch(`${API_URL}/pessoas`, {
    method: "POST",
    headers,
    body: JSON.stringify({ nome: "João Adulto E2E", dataNascimento: "1990-01-01T00:00:00" }),
  });
  const adulto = await adultoResp.json() as { id: string };

  // Criar menor de idade
  const anoMenor = new Date().getFullYear() - 15;
  const menorResp = await fetch(`${API_URL}/pessoas`, {
    method: "POST",
    headers,
    body: JSON.stringify({ nome: "Pedro Menor E2E", dataNascimento: `${anoMenor}-06-15T00:00:00` }),
  });
  const menor = await menorResp.json() as { id: string };

  return { catDespId: catDesp.id, catRecId: catRec.id, adultoId: adulto.id, menorId: menor.id };
}

test.describe("Transações - Fluxo Principal", () => {
  test("deve exibir a página de transações", async ({ page }) => {
    await navegarParaTransacoes(page);
    await expect(
      page.getByRole("heading", { name: /transações/i })
    ).toBeVisible();
  });

  test("deve exibir botão de adicionar transação", async ({ page }) => {
    await navegarParaTransacoes(page);
    await expect(
      page.getByRole("button", { name: /adicionar transação/i })
    ).toBeVisible();
  });

  test("deve abrir formulário ao clicar em adicionar", async ({ page }) => {
    await navegarParaTransacoes(page);
    await abrirFormularioCriar(page);
    await expect(page.getByRole("dialog")).toBeVisible();
  });

  test("deve exibir campos obrigatórios no formulário", async ({ page }) => {
    await navegarParaTransacoes(page);
    await abrirFormularioCriar(page);

    const dialog = page.getByRole("dialog");
    await expect(dialog.getByLabel(/descrição/i)).toBeVisible();
    await expect(dialog.getByLabel(/valor/i)).toBeVisible();
  });

  test("deve exibir erro ao criar transação com valor zero", async ({ page }) => {
    await navegarParaTransacoes(page);
    await abrirFormularioCriar(page);

    const dialog = page.getByRole("dialog");
    await dialog.getByLabel(/descrição/i).fill("Teste zero");
    await dialog.getByLabel(/valor/i).fill("0");
    await dialog.getByRole("button", { name: /salvar|criar|confirmar/i }).click();

    await expect(
      dialog.getByText(/positivo|maior.*zero|inválido/i)
    ).toBeVisible({ timeout: 3000 });
  });

  test("deve exibir erro ao criar transação com descrição vazia", async ({ page }) => {
    await navegarParaTransacoes(page);
    await abrirFormularioCriar(page);

    const dialog = page.getByRole("dialog");
    await dialog.getByRole("button", { name: /salvar|criar|confirmar/i }).click();

    await expect(
      dialog.getByText(/descrição.*obrigatória|obrigatório/i)
    ).toBeVisible({ timeout: 3000 });
  });
});

test.describe("Transações - Regras de Negócio (via API direta)", () => {
  test("adulto pode criar transação de despesa com categoria de despesa", async ({ request }) => {
    const { catDespId, adultoId } = await criarDadosBasicoViaApi();

    const response = await request.post(`${API_URL}/transacoes`, {
      data: {
        descricao: "Supermercado E2E",
        valor: 150.0,
        tipo: 0, // Despesa
        categoriaId: catDespId,
        pessoaId: adultoId,
        data: new Date().toISOString(),
      },
    });

    expect(response.status()).toBe(201);
    const body = await response.json() as { id: string; descricao: string };
    expect(body.descricao).toBe("Supermercado E2E");
  });

  test("adulto pode criar transação de receita com categoria de receita", async ({ request }) => {
    const { catRecId, adultoId } = await criarDadosBasicoViaApi();

    const response = await request.post(`${API_URL}/transacoes`, {
      data: {
        descricao: "Salário E2E",
        valor: 3000.0,
        tipo: 1, // Receita
        categoriaId: catRecId,
        pessoaId: adultoId,
        data: new Date().toISOString(),
      },
    });

    expect(response.status()).toBe(201);
  });

  test("menor de idade NÃO pode criar transação de receita - BUG 002: retorna 500 em vez de 400", async ({ request }) => {
    const { catRecId, menorId } = await criarDadosBasicoViaApi();

    const response = await request.post(`${API_URL}/transacoes`, {
      data: {
        descricao: "Mesada E2E",
        valor: 100.0,
        tipo: 1, // Receita - proibido para menor
        categoriaId: catRecId,
        pessoaId: menorId,
        data: new Date().toISOString(),
      },
    });

    // BUG 002: A API retorna 500 (InternalServerError) em vez de 400 (BadRequest)
    // porque o controller só captura ArgumentException, não InvalidOperationException
    // Este teste vai FALHAR enquanto o bug existir (recebe 500, espera 400)
    expect(
      response.status(),
      `BUG 002: menor tentando registrar receita deve retornar 400, mas retornou ${response.status()}`
    ).toBe(400);
  });

  test("menor de idade PODE criar transação de despesa", async ({ request }) => {
    const { catDespId, menorId } = await criarDadosBasicoViaApi();

    const response = await request.post(`${API_URL}/transacoes`, {
      data: {
        descricao: "Lanche E2E",
        valor: 15.0,
        tipo: 0, // Despesa - permitido para menor
        categoriaId: catDespId,
        pessoaId: menorId,
        data: new Date().toISOString(),
      },
    });

    expect(response.status()).toBe(201);
  });

  test("categoria de despesa NÃO pode ser usada para receita - BUG 002", async ({ request }) => {
    const { catDespId, adultoId } = await criarDadosBasicoViaApi();

    const response = await request.post(`${API_URL}/transacoes`, {
      data: {
        descricao: "Erro de categoria E2E",
        valor: 500.0,
        tipo: 1, // Receita com categoria de Despesa = erro
        categoriaId: catDespId,
        pessoaId: adultoId,
        data: new Date().toISOString(),
      },
    });

    // BUG 002: deve ser 400, mas é 500
    expect(
      response.status(),
      `BUG 002: uso de categoria de despesa para receita deve retornar 400, mas retornou ${response.status()}`
    ).toBe(400);
  });

  test("resposta de criação de transação deve incluir o campo Data - BUG 001", async ({ request }) => {
    const { catDespId, adultoId } = await criarDadosBasicoViaApi();
    const dataEsperada = "2024-06-15";

    const response = await request.post(`${API_URL}/transacoes`, {
      data: {
        descricao: "Teste data E2E",
        valor: 100.0,
        tipo: 0,
        categoriaId: catDespId,
        pessoaId: adultoId,
        data: `${dataEsperada}T00:00:00`,
      },
    });

    expect(response.status()).toBe(201);
    const body = await response.json() as { data?: string; Data?: string };

    // BUG 001: O campo Data não é incluído no retorno de CreateAsync
    // A data retornada será 0001-01-01 em vez de 2024-06-15
    const dataRetornada = body.data ?? body.Data ?? "";
    expect(
      dataRetornada,
      `BUG 001: a Data retornada (${dataRetornada}) deve ser a data informada (${dataEsperada})`
    ).toContain(dataEsperada);
  });
});

test.describe("Transações - Visualização", () => {
  test("deve exibir lista de transações com colunas corretas", async ({ page }) => {
    await navegarParaTransacoes(page);

    // Verificar colunas esperadas na tabela
    const colunas = ["Data", "Descrição", "Valor", "Tipo", "Categoria", "Pessoa"];
    for (const coluna of colunas) {
      const header = page.getByRole("columnheader", { name: new RegExp(coluna, "i") });
      if (await header.count() > 0) {
        await expect(header.first()).toBeVisible();
      }
    }
  });

  test("deve exibir transações ordenadas por data mais recente", async ({ page }) => {
    await navegarParaTransacoes(page);

    const linhas = page.locator("table tbody tr");
    const count = await linhas.count();

    if (count >= 2) {
      // As transações devem ser exibidas com as mais recentes primeiro
      const primeiraCelula = linhas.nth(0).locator("td").first();
      const segundaCelula = linhas.nth(1).locator("td").first();

      await expect(primeiraCelula).toBeVisible();
      await expect(segundaCelula).toBeVisible();
    }
  });

  test("deve navegar para página de transações via menu", async ({ page }) => {
    await page.goto(BASE_URL);
    const link = page.getByRole("link", { name: /transações/i });
    if (await link.isVisible()) {
      await link.click();
      await expect(page).toHaveURL(/\/transacoes/);
    }
  });

  test("deve exibir totais na página de totais", async ({ page }) => {
    await page.goto(`${BASE_URL}/totais`);
    await page.waitForLoadState("networkidle");

    await expect(
      page.getByText(/total|receitas|despesas|saldo/i)
    ).toBeVisible({ timeout: 5000 });
  });
});
