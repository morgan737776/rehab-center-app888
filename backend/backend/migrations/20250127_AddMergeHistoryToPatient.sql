-- МОДУЛЬ 3: Добавление поля MergeHistory в Patient для MDM
-- Дата: 2025-01-27

-- Добавляем поле MergeHistory (JSONB) для хранения истории слияний
ALTER TABLE public."Patients" 
ADD COLUMN IF NOT EXISTS "MergeHistory" jsonb;

-- Создаем индекс для быстрого поиска по MergeHistory
CREATE INDEX IF NOT EXISTS "IX_Patients_MergeHistory" 
ON public."Patients" USING gin ("MergeHistory") 
WHERE "MergeHistory" IS NOT NULL;

-- Комментарий
COMMENT ON COLUMN public."Patients"."MergeHistory" IS 'История слияний пациентов для MDM. Структура: {"mergedFrom": [...], "mergedInto": {...}}';







