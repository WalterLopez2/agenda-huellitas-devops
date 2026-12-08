const { defineConfig, devices } = require('@playwright/test');

const urlBase = process.env.URL_BASE ?? 'http://localhost:5080';

module.exports = defineConfig({
  testDir: './pruebas',
  timeout: 30_000,
  retries: process.env.CI ? 1 : 0,
  reporter: process.env.CI ? [['list'], ['html', { open: 'never' }]] : 'list',
  use: {
    baseURL: urlBase,
    trace: 'retain-on-failure',
    screenshot: 'only-on-failure'
  },
  projects: [{ name: 'chromium', use: { ...devices['Desktop Chrome'] } }],
  webServer: process.env.URL_BASE
    ? undefined
    : {
        command: 'dotnet run --project ../src/Huellitas.Web.Api',
        url: 'http://localhost:5080/salud/vivo',
        reuseExistingServer: true,
        timeout: 120_000
      }
});
