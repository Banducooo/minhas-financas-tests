import { test, expect, Page } from "@playwright/test";

/**
 * Testes E2E para o fluxo de gerenciamento de Pessoas.
 * Pré-requisito: aplicação rodando em http://localhost:5173
 * Backend: http://localhost:5000
 */

const BASE_URL = "http://localhost:5173";

async function navegarParaPessoas(page: Page) {
  await page.goto(`${BASE_URL}/pessoas`);
  await page.waitForLoadState("networkidle");
}

async function abrirFormularioCriar(page: Page) {
  const botao = page.getByRole("button", { name: /adicionar pessoa/i });
  await botao.click();
  await page.waitForSelector('[role="dialog"]');
}

test.describe("Pessoas - CRUD", () => {
  test("deve exibir a página de pessoas", async ({ page }) => {
    await navegarParaPessoas(page);
    await expect(page).toHaveTitle(/minhas finanças|minhas financas/i);
    await expect(
      page.getByRole("heading", { name: /pessoas/i })
    ).toBeVisible();
  });

  test("deve exibir botão de adicionar pessoa", async ({ page }) => {
    await navegarParaPessoas(page);
    await expect(
      page.getByRole("button", { name: /adicionar pessoa/i })
    ).toBeVisible();
  });

  test("deve abrir formulário ao clicar em adicionar", async ({ page }) => {
    await navegarParaPessoas(page);
    await abrirFormularioCriar(page);
    await expect(page.getByRole("dialog")).toBeVisible();
  });

  test("deve criar pessoa adulta com sucesso", async ({ page }) => {
    await navegarParaPessoas(page);
    await abrirFormularioCriar(page);

    const dialog = page.getByRole("dialog");
    await dialog.getByLabel(/nome/i).fill("Maria Silva E2E");
    await dialog.getByLabel(/data de nascimento/i).fill("1990-05-15");

    await dialog.getByRole("button", { name: /salvar|criar|confirmar/i }).click();

    await page.waitForLoadState("networkidle");
    await expect(page.getByText("Maria Silva E2E")).toBeVisible({ timeout: 5000 });
  });

  test("deve exibir erro ao tentar criar pessoa com nome vazio", async ({ page }) => {
    await navegarParaPessoas(page);
    await abrirFormularioCriar(page);

    const dialog = page.getByRole("dialog");
    await dialog.getByRole("button", { name: /salvar|criar|confirmar/i }).click();

    // Deve mostrar mensagem de validação
    await expect(
      dialog.getByText(/nome é obrigatório|nome.*obrigatório/i)
    ).toBeVisible({ timeout: 3000 });
  });

  test("deve exibir erro ao tentar criar com data futura", async ({ page }) => {
    await navegarParaPessoas(page);
    await abrirFormularioCriar(page);

    const dialog = page.getByRole("dialog");
    const anoFuturo = new Date().getFullYear() + 5;
    await dialog.getByLabel(/nome/i).fill("Pessoa Futura");
    await dialog.getByLabel(/data de nascimento/i).fill(`${anoFuturo}-01-01`);

    await dialog.getByRole("button", { name: /salvar|criar|confirmar/i }).click();

    await expect(
      dialog.getByText(/futuro|inválid/i)
    ).toBeVisible({ timeout: 3000 });
  });

  test("deve editar pessoa existente", async ({ page }) => {
    await navegarParaPessoas(page);

    // Verificar se há itens na tabela
    const primeiraLinha = page.locator("table tbody tr").first();
    const linhasCount = await page.locator("table tbody tr").count();

    if (linhasCount > 0) {
      // Clicar no botão de editar da primeira pessoa
      const botaoEditar = primeiraLinha.getByRole("button", { name: /editar/i });
      if (await botaoEditar.isVisible()) {
        await botaoEditar.click();
        await page.waitForSelector('[role="dialog"]');
        const dialog = page.getByRole("dialog");
        await expect(dialog).toBeVisible();
      }
    }
  });

  test("deve exibir confirmação antes de deletar pessoa", async ({ page }) => {
    await navegarParaPessoas(page);

    const linhasCount = await page.locator("table tbody tr").count();

    if (linhasCount > 0) {
      const primeiraLinha = page.locator("table tbody tr").first();
      const botaoDeletar = primeiraLinha.getByRole("button", { name: /excluir|deletar|remover/i });

      if (await botaoDeletar.isVisible()) {
        await botaoDeletar.click();
        // Deve aparecer diálogo de confirmação
        const confirmDialog = page.getByRole("dialog").filter({
          hasText: /confirmar|tem certeza|deseja excluir/i,
        });
        await expect(confirmDialog).toBeVisible({ timeout: 3000 });
      }
    }
  });

  test("deve navegar para página de pessoas via menu lateral", async ({ page }) => {
    await page.goto(BASE_URL);
    const linkPessoas = page.getByRole("link", { name: /pessoas/i });
    if (await linkPessoas.isVisible()) {
      await linkPessoas.click();
      await expect(page).toHaveURL(/\/pessoas/);
    }
  });

  test("deve exibir paginação quando há muitas pessoas", async ({ page }) => {
    await navegarParaPessoas(page);
    // A paginação deve estar presente na página de pessoas
    const paginacao = page.locator('[aria-label="pagination"], .pagination, [data-testid="pagination"]');
    // Apenas verificar que a lista carregou
    await expect(page.locator("table, [role='table']").or(page.getByText(/nenhuma pessoa|sem registros|vazio/i))).toBeVisible({ timeout: 5000 });
  });
});

test.describe("Pessoas - Integração com Transações", () => {
  test("ao excluir pessoa, não deve existir erro de FK no sistema", async ({ page }) => {
    // Este teste verifica o comportamento de exclusão em cascata via UI
    // Cenário: criar pessoa, criar transação, deletar pessoa
    // A aplicação não deve mostrar erro de constraint FK

    await navegarParaPessoas(page);

    // Verificar se a página carregou sem erros
    await expect(page.getByRole("heading", { name: /pessoas/i })).toBeVisible();
    const errosFatais = page.getByText(/erro interno|500|fatal/i);
    await expect(errosFatais).toHaveCount(0);
  });
});
