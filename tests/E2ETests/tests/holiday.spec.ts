import { test, expect, type Page } from '@playwright/test';

const API = 'http://localhost:5252';

// nafs el owner elli bil e2e profile bi launchSettings.json
const OWNER_EMAIL = 'owner@businessesbjerg.com';
const OWNER_PASSWORD = 'Secret123';

// lal nas elli el test byidifhom
const PASSWORD = 'Password1';

async function logIn(page: Page, email: string, password: string) {
  await page.goto('/');
  await page.getByLabel('Email').fill(email);
  await page.getByLabel('Password').fill(password);
  await page.getByRole('button', { name: 'Log in' }).click();
}

async function addUser(page: Page, email: string, name: string, role: string) {
  await page.getByRole('button', { name: 'Add a user' }).click();
  await page.getByLabel('Email').fill(email);
  await page.getByLabel('Name').fill(name);
  await page.getByLabel('Password').fill(PASSWORD);
  await page.getByLabel('Role').selectOption(role);
  await page.getByLabel('First day').fill('2026-01-01');
  await page.getByRole('button', { name: 'Save' }).click();
  // el window bisakkir bas lamma el server yiqbal el user
  await expect(page.getByRole('dialog')).toBeHidden();
}

test('The API, the database and the client are up', async ({ page, request }) => {
  const swagger = await request.get(`${API}/swagger/v1/swagger.json`);
  expect(swagger.status()).toBe(200);

  // el login byiqra min el database, fa iza hiye waqfe byirsob hon
  const login = await request.post(`${API}/Auth/Login`, { data: { email: OWNER_EMAIL, password: OWNER_PASSWORD } });
  expect(login.status()).toBe(200);

  await page.goto('/');
  await expect(page.getByRole('button', { name: 'Log in' })).toBeVisible();
});

test('A wrong password shows an error', async ({ page }) => {
  await logIn(page, OWNER_EMAIL, 'wrong-password');

  await expect(page.getByText('Wrong email or password')).toBeVisible();
});

test('An employee asks for holiday, the accountant approves it and it shows in the calendar', async ({ page, browserName }) => {
  test.skip(browserName !== 'chromium', 'It adds the accountant, and only one is allowed');

  // awwal thulatha bil shahr el jay: ma fi ijaza rasmiya yom thulatha, w bil calendar Next marra wahde
  const today = new Date();
  const tuesday = new Date(today.getFullYear(), today.getMonth() + 1, 1);
  while (tuesday.getDay() !== 2) tuesday.setDate(tuesday.getDate() + 1);
  const month = String(tuesday.getMonth() + 1).padStart(2, '0');
  const day = String(tuesday.getDate()).padStart(2, '0');
  const date = `${tuesday.getFullYear()}-${month}-${day}`;
  // el safha btiktub el tarikh yom/shahr/sana
  const shown = `${day}/${month}/${tuesday.getFullYear()}`;

  // el system owner byidif el muhasib w el mowazzaf
  await logIn(page, OWNER_EMAIL, OWNER_PASSWORD);
  await page.getByRole('button', { name: 'Users' }).click();
  await addUser(page, 'accountant@businessesbjerg.com', 'Accountant', 'accountant');
  await addUser(page, 'anna@businessesbjerg.com', 'Anna', 'employee');
  await page.getByRole('button', { name: 'Log out' }).click();

  // el mowazzaf bitlub yom wahad
  await logIn(page, 'anna@businessesbjerg.com', PASSWORD);
  await page.getByRole('button', { name: 'Ask for holiday' }).click();
  await page.getByLabel('First day').fill(date);
  await page.getByLabel('Last day').fill(date);
  await page.getByRole('button', { name: 'Ask', exact: true }).click();
  const request = page.getByRole('row').filter({ hasText: `${shown} to ${shown}` });
  await expect(request).toContainText('Waiting');
  await page.getByRole('button', { name: 'Log out' }).click();

  // el muhasib bishuf el talab maa el tahzir, w biwafeq
  await logIn(page, 'accountant@businessesbjerg.com', PASSWORD);
  await page.getByRole('button', { name: 'Requests' }).click();
  await expect(request).toContainText('Less than 5 days in a row');
  await request.getByRole('button', { name: 'Approve' }).click();
  await expect(request).toBeHidden();

  // awwal khana el esm, fa el khana raqam 5 hiye yom 5
  await page.getByRole('button', { name: 'Calendar' }).click();
  await page.getByRole('button', { name: 'Next' }).click();
  const annasDay = page.getByRole('row').filter({ hasText: 'Anna' }).getByRole('cell').nth(tuesday.getDate());
  await expect(annasDay).toHaveText('x');
});
