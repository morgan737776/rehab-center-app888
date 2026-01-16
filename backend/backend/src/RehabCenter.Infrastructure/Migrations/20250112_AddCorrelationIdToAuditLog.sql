-- Миграция: Добавление CorrelationId в AuditLogs
-- Дата: 12 января 2025
-- Описание: Добавляет поле CorrelationId для связи логов frontend и backend

-- Добавляем колонку CorrelationId
ALTER TABLE "AuditLogs" 
ADD COLUMN "CorrelationId" VARCHAR(255) NULL;

-- Создаем индекс для быстрого поиска по Correlation ID
CREATE INDEX "IX_AuditLogs_CorrelationId" 
ON "AuditLogs" ("CorrelationId") 
WHERE "CorrelationId" IS NOT NULL;

-- Комментарий к колонке
COMMENT ON COLUMN "AuditLogs"."CorrelationId" IS 'Correlation ID для связи с логами frontend/backend. Позволяет отслеживать запрос от начала до конца.';

