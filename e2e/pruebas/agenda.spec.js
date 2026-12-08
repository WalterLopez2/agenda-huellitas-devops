const { test, expect } = require('@playwright/test');

function lunesAlAzar() {
  const lunes = new Date(Date.UTC(2030, 0, 7));
  lunes.setUTCDate(lunes.getUTCDate() + 7 * Math.floor(Math.random() * 500));
  return lunes.toISOString().slice(0, 10);
}

async function abrirAgenda(page, fecha) {
  await page.goto('/');
  await page.getByLabel('Fecha').fill(fecha);
}

async function agendar(page, { mascota, hora, servicio = 'Bano' }) {
  await page.getByLabel('Dueño').fill('Ana Reyes');
  await page.getByLabel('Teléfono').fill('9999-0001');
  await page.getByLabel('Mascota').fill(mascota);
  await page.getByLabel('Servicio').selectOption(servicio);
  await page.getByLabel('Hora').fill(hora);
  await page.getByRole('button', { name: 'Agendar' }).click();
}

test('@humo la página carga y muestra la agenda del día', async ({ page }) => {
  await page.goto('/');

  await expect(page.getByRole('heading', { name: 'Agenda Huellitas' })).toBeVisible();
  await expect(page.getByText('Horas libres')).toBeVisible();
});

test('@humo el API reporta que está sano', async ({ request }) => {
  const respuesta = await request.get('/salud');

  expect(respuesta.ok()).toBeTruthy();
  expect((await respuesta.json()).estado).toBe('ok');
});

test('la recepcionista agenda una cita y aparece en la agenda del día', async ({ page }) => {
  const mascota = `Firulais ${Date.now()}`;
  await abrirAgenda(page, lunesAlAzar());

  await agendar(page, { mascota, hora: '09:00' });

  await expect(page.getByRole('status')).toContainText('agendada');
  await expect(page.locator('#citas li').filter({ hasText: mascota })).toContainText('09:00');
  await expect(page.locator('#libres')).not.toContainText('09:00');
});

test('no deja agendar dos citas que se cruzan', async ({ page }) => {
  await abrirAgenda(page, lunesAlAzar());
  await agendar(page, { mascota: 'Michi', hora: '10:00' });
  await expect(page.getByRole('status')).toContainText('agendada');

  await agendar(page, { mascota: 'Rocky', hora: '10:30' });

  await expect(page.getByRole('status')).toHaveText('Ese horario ya está ocupado.');
});

test('rechaza una cita que termina después del cierre', async ({ page }) => {
  await abrirAgenda(page, lunesAlAzar());

  await agendar(page, { mascota: 'Luna', hora: '16:00', servicio: 'BanoYCorte' });

  await expect(page.getByRole('status')).toContainText('Fuera del horario de atención');
});
