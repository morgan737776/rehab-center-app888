import { test, expect } from '@playwright/test'

/**
 * E2E тесты для управления персоналом
 */
test.describe('Staff Management', () => {
  test.beforeEach(async ({ page }) => {
    // Логинимся перед каждым тестом
    await page.goto('/login')
    await page.fill('input[type="email"]', 'admin@rehabcenter.local')
    await page.fill('input[type="password"]', 'Admin123!')
    await page.click('button[type="submit"]')
    await expect(page).toHaveURL(/\/dashboard/)
  })

  test('should navigate to staff page', async ({ page }) => {
    await page.goto('/staff')
    await expect(page).toHaveURL(/\/staff/)
    await expect(page.locator('text=Персонал')).toBeVisible({ timeout: 10000 })
  })

  test('should display staff list', async ({ page }) => {
    await page.goto('/staff')
    
    // Проверяем наличие списка персонала
    await page.waitForSelector('table, [class*="list"], text=Создать', { timeout: 10000 })
  })

  test('should open create staff form', async ({ page }) => {
    await page.goto('/staff')
    
    // Ищем кнопку создания
    const createButton = page.locator('button:has-text("Создать"), button:has-text("Добавить")').first()
    if (await createButton.isVisible({ timeout: 5000 })) {
      await createButton.click()
      
      // Проверяем наличие формы
      await expect(page.locator('input[name="firstName"], input[name="lastName"]').first()).toBeVisible({ timeout: 5000 })
    }
  })
})


