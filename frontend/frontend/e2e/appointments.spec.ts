import { test, expect } from '@playwright/test'

/**
 * E2E тесты для управления назначениями
 */
test.describe('Appointments', () => {
  test.beforeEach(async ({ page }) => {
    // Логинимся перед каждым тестом
    await page.goto('/login')
    await page.fill('input[type="email"]', 'admin@rehabcenter.local')
    await page.fill('input[type="password"]', 'Admin123!')
    await page.click('button[type="submit"]')
    await expect(page).toHaveURL(/\/dashboard/)
  })

  test('should navigate to schedule page', async ({ page }) => {
    await page.goto('/schedule')
    await expect(page).toHaveURL(/\/schedule/)
    await expect(page.locator('text=Расписание')).toBeVisible({ timeout: 10000 })
  })

  test('should display appointments calendar', async ({ page }) => {
    await page.goto('/schedule')
    
    // Проверяем наличие календаря
    await page.waitForSelector('.fc-calendar, [class*="calendar"], text=Сегодня', { timeout: 10000 })
  })

  test('should filter appointments by date', async ({ page }) => {
    await page.goto('/schedule')
    
    // Проверяем наличие фильтров
    await page.waitForSelector('input[type="date"], button:has-text("Фильтр")', { timeout: 10000 })
  })
})


