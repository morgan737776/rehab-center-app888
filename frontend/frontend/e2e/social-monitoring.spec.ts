import { test, expect } from '@playwright/test'

/**
 * E2E тесты для социального мониторинга
 */
test.describe('Social Monitoring', () => {
  test.beforeEach(async ({ page }) => {
    // Логинимся перед каждым тестом
    await page.goto('/login')
    await page.fill('input[type="email"]', 'admin@rehabcenter.local')
    await page.fill('input[type="password"]', 'Admin123!')
    await page.click('button[type="submit"]')
    await expect(page).toHaveURL(/\/dashboard/)
  })

  test('should navigate to social monitoring page', async ({ page }) => {
    await page.goto('/social-monitoring')
    await expect(page).toHaveURL(/\/social-monitoring/)
    await expect(page.locator('text=Социальный мониторинг, text=Реестр звонков')).toBeVisible({ timeout: 10000 })
  })

  test('should display call records list', async ({ page }) => {
    await page.goto('/social-monitoring')
    
    // Проверяем наличие списка звонков
    await page.waitForSelector('table, [class*="list"], text=Звонков', { timeout: 10000 })
  })

  test('should display committee appointments', async ({ page }) => {
    await page.goto('/social-monitoring')
    
    // Проверяем наличие комиссий
    await page.waitForSelector('text=Комиссии, text=Отборочная, text=Врачебная', { timeout: 10000 })
  })
})


