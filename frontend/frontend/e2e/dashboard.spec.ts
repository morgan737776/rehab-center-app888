import { test, expect } from '@playwright/test'

/**
 * E2E тесты для Dashboard
 */
test.describe('Dashboard', () => {
  test.beforeEach(async ({ page }) => {
    // Логинимся перед каждым тестом
    await page.goto('/login')
    await page.fill('input[type="email"]', 'admin@rehabcenter.local')
    await page.fill('input[type="password"]', 'Admin123!')
    await page.click('button[type="submit"]')
    await expect(page).toHaveURL(/\/dashboard/)
  })

  test('should display dashboard with widgets', async ({ page }) => {
    // Проверяем наличие основных виджетов
    await expect(page.locator('text=Панель управления')).toBeVisible()
    
    // Проверяем наличие виджетов
    await expect(page.locator('text=Пациенты')).toBeVisible({ timeout: 10000 })
    await expect(page.locator('text=Назначения')).toBeVisible({ timeout: 10000 })
  })

  test('should display today appointments tab', async ({ page }) => {
    // Проверяем наличие вкладки "Назначения на сегодня"
    await expect(page.locator('button:has-text("Назначения на сегодня")')).toBeVisible({ timeout: 10000 })
  })

  test('should display statistics cards', async ({ page }) => {
    // Проверяем наличие статистических карточек
    await page.waitForSelector('[data-testid="stat-card"], text=Пациенты, text=Назначения', { timeout: 10000 })
    
    // Проверяем, что данные загрузились
    const statCards = page.locator('text=/\\d+/').first()
    await expect(statCards).toBeVisible({ timeout: 10000 })
  })
})


