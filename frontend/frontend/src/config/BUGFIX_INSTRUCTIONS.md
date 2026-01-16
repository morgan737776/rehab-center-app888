# Инструкция по исправлению ошибок

## Ошибка 1: `queryKeys is not defined` в ActivityHistoryWidget

**Причина**: Возможно кэш браузера или проблема с hot reload

**Решение**:
1. Перезагрузите страницу с очисткой кэша (Ctrl+Shift+R)
2. Или перезапустите dev сервер: `npm run dev`

**Проверка**: Импорт есть на строке 36:
```typescript
import { queryKeys } from '@/config/queryKeys'
```

## Ошибка 2: 405 Method Not Allowed для `/api/clinical/documents/smart-create-full-visit`

**Причина**: Бэкенд не перезапущен после добавления endpoint

**Решение**:
1. **Перезапустите бэкенд сервер** (dotnet run или через IDE)
2. Проверьте, что endpoint зарегистрирован:
   - Файл: `backend/backend/src/RehabCenter.API/Controllers/SmartAssessmentsController.cs`
   - Метод: `CreateFullVisit` на строке 199
   - Route: `[HttpPost("documents/smart-create-full-visit")]`

**Проверка endpoint**:
```bash
# После перезапуска бэкенда проверьте:
curl -X POST http://localhost:5000/api/clinical/documents/smart-create-full-visit \
  -H "Content-Type: application/json" \
  -H "Authorization: Bearer YOUR_TOKEN" \
  -d '{"templateId":"...","patientId":"...","structuredData":"{}"}'
```

## Временное решение (fallback)

Если endpoint не работает, можно временно использовать старый метод:
- В `TemplateUseDialog.tsx` заменить `createFullVisit` на `createFromTemplate`
- Но это вернет старую логику с 2-3 запросами

## После исправления

1. Перезапустите бэкенд
2. Очистите кэш браузера (Ctrl+Shift+R)
3. Проверьте работу создания документа из шаблона

