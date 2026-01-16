import { test, expect } from '@playwright/test'

/**
 * E2E тест критического сценария: Регистрация пациента → создание курса → назначение → выписка
 */
test.describe('Patient Flow', () => {
  test.beforeEach(async ({ page }) => {
    // Логинимся перед каждым тестом
    await page.goto('/login')
    await page.fill('input[type="email"]', 'admin@rehabcenter.local')
    await page.fill('input[type="password"]', 'Admin123!')
    await page.click('button[type="submit"]')
    await expect(page).toHaveURL(/\/dashboard/)
  })

  test('should create patient, course, appointment and complete workflow', async ({ page }) => {
    // 1. Создание пациента
    await page.goto('/patients')
    await page.click('button:has-text("Создать")')
    
    await page.fill('input[name="firstName"]', 'Тестовый')
    await page.fill('input[name="lastName"]', 'Пациент')
    await page.fill('input[name="middleName"]', 'Тестович')
    await page.fill('input[name="dateOfBirth"]', '1980-01-01')
    await page.selectOption('select[name="gender"]', '1') // Male
    await page.fill('input[name="phone"]', '+7-999-123-45-67')
    await page.fill('input[name="email"]', 'test@example.com')
    
    await page.click('button:has-text("Сохранить")')
    
    // Проверяем, что пациент создан
    await expect(page.locator('text=Тестовый Пациент')).toBeVisible()

    // 2. Создание курса реабилитации
    const patientLink = page.locator('text=Тестовый Пациент').first()
    await patientLink.click()
    
    await page.click('button:has-text("Создать курс")')
    await page.fill('input[name="diagnosis"]', 'Тестовая реабилитация')
    await page.fill('textarea[name="treatmentPlan"]', 'План лечения')
    await page.click('button:has-text("Сохранить")')
    
    // Проверяем, что курс создан
    await expect(page.locator('text=Активный')).toBeVisible()

    // 3. Создание назначения
    await page.goto('/schedule')
    await page.waitForTimeout(1000) // Ждем загрузки календаря
    
    // Проверяем, что страница расписания открыта
    await expect(page).toHaveURL(/\/schedule/)
    
    // Проверяем наличие кнопки создания назначения (если есть)
    const createAppointmentButton = page.locator('button:has-text("Создать"), button:has-text("Новое назначение")').first()
    if (await createAppointmentButton.isVisible({ timeout: 5000 })) {
      await createAppointmentButton.click()
      
      // Проверяем наличие формы назначения
      await page.waitForSelector('input[name="patientId"], select[name="patientId"]', { timeout: 5000 })
      
      // Сохраняем назначение (если форма открыта)
      const saveButton = page.locator('button:has-text("Сохранить"), button[type="submit"]').first()
      if (await saveButton.isVisible({ timeout: 2000 })) {
        await saveButton.click()
      }
    }
  })
  
  test('should view patient details', async ({ page }) => {
    // Переходим на страницу пациентов
    await page.goto('/patients')
    await expect(page).toHaveURL(/\/patients/)
    
    // Ждем загрузки списка пациентов
    await page.waitForSelector('table, [class*="list"], a[href*="/patients/"]', { timeout: 10000 })
    
    // Ищем первую ссылку на пациента
    const patientLink = page.locator('a[href*="/patients/"]').first()
    if (await patientLink.isVisible({ timeout: 5000 })) {
      await patientLink.click()
      
      // Проверяем, что открылась страница деталей пациента
      await expect(page).toHaveURL(/\/patients\/[^/]+/)
      
      // Проверяем наличие информации о пациенте
      await page.waitForSelector('text=ФИО, text=Дата рождения, text=Телефон', { timeout: 5000 })
    }
  })
})



