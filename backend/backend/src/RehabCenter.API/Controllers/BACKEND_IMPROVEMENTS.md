# Улучшения бэкенда для новой архитектуры

## ✅ Выполнено

### 1. Создан единый BFF Endpoint

**Endpoint**: `POST /api/clinical/documents/smart-create-full-visit`

**Что делает:**
- Атомарно создает Encounter + Document в одной транзакции
- Автоматически находит активный Encounter или создает новый
- Устраняет race conditions между созданием Encounter и Document
- Ускоряет процесс (1 запрос вместо 2-3)

**Преимущества:**
- ✅ Нет race conditions
- ✅ Гарантированная консистентность данных
- ✅ Быстрее (1 запрос вместо 2-3)
- ✅ Проще логика на фронтенде

### 2. Новый DTO: `CreateFullVisitDto`

```csharp
public class CreateFullVisitDto
{
    public Guid TemplateId { get; set; }
    public Guid PatientId { get; set; }  // Обязательно
    public Guid? EncounterId { get; set; }  // Опционально - найдет или создаст
    public string StructuredData { get; set; } = "{}";
    public List<Guid>? AttachmentIds { get; set; }
}
```

### 3. Логика работы

1. Если `EncounterId` указан → проверяет существование и валидность
2. Если `EncounterId` не указан → ищет активный Encounter для пациента
3. Если активный не найден → создает новый Encounter
4. Создает Document из шаблона
5. Все в одной транзакции → либо все успешно, либо откат

## 📊 Результаты

### До:
- ❌ 2-3 отдельных запроса (поиск/создание Encounter + создание Document)
- ❌ Возможны race conditions
- ❌ Сложная логика на фронтенде

### После:
- ✅ 1 атомарный запрос
- ✅ Нет race conditions
- ✅ Простая логика на фронтенде
- ✅ Гарантированная консистентность

## 🔄 Интеграция с фронтендом

Фронтенд обновлен для использования нового endpoint:
- `smartAssessmentsService.createFullVisit()` - новый метод
- `TemplateUseDialog.tsx` - использует новый endpoint

## 📝 Следующие шаги (опционально)

1. Добавить кэширование активных Encounters для ускорения
2. Добавить поддержку batch создания документов
3. Добавить SignalR для real-time уведомлений о создании документов

