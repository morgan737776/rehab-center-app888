import { test, expect } from '@playwright/test'

/**
 * E2E тесты для мобильной реабилитации
 */
test.describe('Mobile Rehabilitation', () => {
  test.beforeEach(async ({ page }) => {
    // Логинимся перед каждым тестом
    await page.goto('/login')
    await page.fill('input[type="email"]', 'admin@rehabcenter.local')
    await page.fill('input[type="password"]', 'Admin123!')
    await page.click('button[type="submit"]')
    await expect(page).toHaveURL(/\/dashboard/)
  })

  test('should navigate to mobile brigades page', async ({ page }) => {
    await page.goto('/mobile-brigades')
    await expect(page).toHaveURL(/\/mobile-brigades/)
    await expect(page.locator('text=Мобильные бригады, text=Бригады')).toBeVisible({ timeout: 10000 })
  })

  test('should display mobile brigades list', async ({ page }) => {
    await page.goto('/mobile-brigades')
    
    // Проверяем наличие списка бригад
    await page.waitForSelector('table, [class*="list"], [class*="grid"]', { timeout: 10000 })
  })

  test('should navigate to mobile visits page', async ({ page }) => {
    await page.goto('/mobile-visits')
    await expect(page).toHaveURL(/\/mobile-visits/)
    await expect(page.locator('text=Визиты, text=Мобильные визиты')).toBeVisible({ timeout: 10000 })
  })
})


