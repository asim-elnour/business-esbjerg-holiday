import { defineConfig, devices } from '@playwright/test';

export default defineConfig({
  testDir: './tests',
  fullyParallel: true,
  // iza nsina test.only, el CI byirsob
  forbidOnly: !!process.env.CI,
  // bil CI bas: marra marra el browser bikun bati
  retries: process.env.CI ? 2 : 0,
  workers: process.env.CI ? 1 : undefined,
  reporter: 'html',

  use: {
    // page.goto('/') byiftah el client
    baseURL: 'http://localhost:3000',
    trace: 'on-first-retry',
  },

  // kol test bi 3 browsers
  projects: [
    {
      name: 'chromium',
      use: { ...devices['Desktop Chrome'] },
    },
    {
      name: 'firefox',
      use: { ...devices['Desktop Firefox'] },
    },
    {
      name: 'webkit',
      use: { ...devices['Desktop Safari'] },
    },
  ],

  // Playwright byshaghil el client, w el API bnshaghlo ihna qabl (el profile e2e)
  webServer: {
    command: 'cd ../../client && bun run dev',
    url: 'http://localhost:3000',
    reuseExistingServer: !process.env.CI,
    // bnistanna el client lahad daqiqtein, iza el jihaz bati
    timeout: 120 * 1000,
  },
});
