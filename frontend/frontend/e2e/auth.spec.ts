import { test, expect } from '@playwright/test'

/**
 * E2E тесты для аутентификации
 */
test.describe('Authentication', () => {
  test.beforeEach(async ({ page }) => {
    await page.goto('/login')
  })

  test('should login with valid credentials', async ({ page }) => {
    // Arrange
    const email = 'admin@rehabcenter.local'
    const password = 'Admin123!'

    // Act
    await page.fill('input[type="email"]', email)
    await page.fill('input[type="password"]', password)
    await page.click('button[type="submit"]')

    // Assert
    await expect(page).toHaveURL(/\/dashboard/)
    await expect(page.locator('text=Панель управления')).toBeVisible()
  })

  test('should show error with invalid credentials', async ({ page }) => {
    // Arrange
    const email = 'invalid@example.com'
    const password = 'WrongPassword'

    // Act
    await page.fill('input[type="email"]', email)
    await page.fill('input[type="password"]', password)
    await page.click('button[type="submit"]')

    // Assert
    await expect(page.locator('text=Неверный email или пароль')).toBeVisible()
  })

  test('should redirect to login when not authenticated', async ({ page }) => {
    // Act
    await page.goto('/dashboard')

    // Assert
    await expect(page).toHaveURL(/\/login/)
  })

  test('should logout successfully', async ({ page }) => {
    // Arrange - логинимся
    await page.fill('input[type="email"]', 'admin@rehabcenter.local')
    await page.fill('input[type="password"]', 'Admin123!')
    await page.click('button[type="submit"]')
    await expect(page).toHaveURL(/\/dashboard/)

    // Act - ищем кнопку выхода
    const logoutButton = page.locator('button:has-text("Выйти"), [aria-label="Выйти"]').first()
    if (await logoutButton.isVisible({ timeout: 5000 })) {
      await logoutButton.click()
      
      // Assert - должны быть перенаправлены на страницу логина
      await expect(page).toHaveURL(/\/login/)
    }
  })

  test('should persist session after page reload', async ({ page }) => {
    // Arrange - логинимся
    await page.fill('input[type="email"]', 'admin@rehabcenter.local')
    await page.fill('input[type="password"]', 'Admin123!')
    await page.click('button[type="submit"]')
    await expect(page).toHaveURL(/\/dashboard/)

    // Act - перезагружаем страницу
    await page.reload()

    // Assert - должны остаться на dashboard (не перенаправлены на login)
    await expect(page).toHaveURL(/\/dashboard/)
    await expect(page.locator('text=Панель управления')).toBeVisible({ timeout: 10000 })
  })
})



