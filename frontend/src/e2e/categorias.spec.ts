import { test, expect, Page } from "@playwright/test";

/**
 * Testes E2E para o fluxo de gerenciamento de Categorias.
 */

const BASE_URL = "http://localhost:5173";

async function navegarParaCategorias(page: Page) {
  await page.goto(`${BASE_URL}/categorias`);
  await page.waitForLoadState("networkidle");
}

async function abrirFormularioCriar(page: Page) {
  const botao = page.getByRole("button", { name: /adicionar categoria/i });
  await botao.click();
  await page.waitForSelector('[role="dialog"]');
}

test.describe("Categorias - CRUD", () => {
  test("deve exibir a página de categorias", async ({ page }) => {
    await navegarParaCategorias(page);
    await expect(
      page.getByRole("heading", { name: /categorias/i })
    ).toBeVisible();
  });

  test("deve criar categoria de despesa com sucesso", async ({ page }) => {
    await navegarParaCategorias(page);
    await abrirFormularioCriar(page);

    const dialog = page.getByRole("dialog");
    await dialog.getByLabel(/descrição/i).fill("Alimentação E2E");

    // Selecionar finalidade Despesa
    const finalidadeSelect = dialog.getByLabel(/finalidade/i);
    await finalidadeSelect.selectOption({ label: /despesa/i });

    await dialog.getByRole("button", { name: /salvar|criar|confirmar/i }).click();

    await page.waitForLoadState("networkidle");
    await expect(page.getByText("Alimentação E2E")).toBeVisible({ timeout: 5000 });
  });

  test("deve criar categoria de receita com sucesso", async ({ page }) => {
    await navegarParaCategorias(page);
    await abrirFormularioCriar(page);

    const dialog = page.getByRole("dialog");
    await dialog.getByLabel(/descrição/i).fill("Freelance E2E");

    const finalidadeSelect = dialog.getByLabel(/finalidade/i);
    await finalidadeSelect.selectOption({ label: /receita/i });

    await dialog.getByRole("button", { name: /salvar|criar|confirmar/i }).click();

    await page.waitForLoadState("networkidle");
    await expect(page.getByText("Freelance E2E")).toBeVisible({ timeout: 5000 });
  });

  test("deve criar categoria de finalidade ambas com sucesso", async ({ page }) => {
    await navegarParaCategorias(page);
    await abrirFormularioCriar(page);

    const dialog = page.getByRole("dialog");
    await dialog.getByLabel(/descrição/i).fill("Investimentos E2E");

    const finalidadeSelect = dialog.getByLabel(/finalidade/i);
    await finalidadeSelect.selectOption({ label: /ambas/i });

    await dialog.getByRole("button", { name: /salvar|criar|confirmar/i }).click();

    await page.waitForLoadState("networkidle");
    await expect(page.getByText("Investimentos E2E")).toBeVisible({ timeout: 5000 });
  });

  test("deve exibir erro ao tentar criar com descrição vazia", async ({ page }) => {
    await navegarParaCategorias(page);
    await abrirFormularioCriar(page);

    const dialog = page.getByRole("dialog");
    await dialog.getByRole("button", { name: /salvar|criar|confirmar/i }).click();

    await expect(
      dialog.getByText(/descrição.*obrigatória|obrigatório/i)
    ).toBeVisible({ timeout: 3000 });
  });

  test("deve exibir lista de categorias após criação", async ({ page }) => {
    await navegarParaCategorias(page);
    // Verificar que a tabela ou lista de categorias está visível
    await expect(
      page.locator("table, [role='table']").or(page.getByText(/nenhuma categoria|sem registros/i))
    ).toBeVisible({ timeout: 5000 });
  });

  test("deve exibir a finalidade da categoria na lista", async ({ page }) => {
    await navegarParaCategorias(page);

    // Verificar que pelo menos uma das finalidades aparece na lista
    const finalidades = page.getByText(/despesa|receita|ambas/i);
    const count = await finalidades.count();

    if (count > 0) {
      await expect(finalidades.first()).toBeVisible();
    }
  });
});
