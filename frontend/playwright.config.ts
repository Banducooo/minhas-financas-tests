import { defineConfig, devices } from "@playwright/test";

/**
 * Configuração do Playwright para testes E2E.
 * Assume que a aplicação já está rodando em localhost:5173 (frontend) e localhost:5000 (API).
 * Para subir o ambiente: docker-compose up (na raiz do projeto de aplicação)
 */
export default defineConfig({
  testDir: "./src/e2e",
  timeout: 30_000,
  retries: process.env.CI ? 2 : 0,
  workers: process.env.CI ? 1 : undefined,

  reporter: [
    ["list"],
    ["html", { outputFolder: "playwright-report", open: "never" }],
  ],

  use: {
    baseURL: "http://localhost:5173",
    trace: "on-first-retry",
    screenshot: "only-on-failure",
    video: "retain-on-failure",
    locale: "pt-BR",
  },

  projects: [
    {
      name: "chromium",
      use: { ...devices["Desktop Chrome"] },
    },
    {
      name: "firefox",
      use: { ...devices["Desktop Firefox"] },
    },
  ],

  // Descomente para iniciar o servidor automaticamente em CI
  // webServer: {
  //   command: "docker-compose up",
  //   url: "http://localhost:5173",
  //   reuseExistingServer: !process.env.CI,
  //   timeout: 120_000,
  // },
});
