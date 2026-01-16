-- Миграция: Добавление поля FrmrOid в таблицу Staff для интеграции с ФРМР (ЕГИСЗ)
-- Дата: 2025-01-22

-- Добавление поля FrmrOid (OID из Федерального регистра медицинских работников)
ALTER TABLE IF EXISTS "Staff"
    ADD COLUMN IF NOT EXISTS "FrmrOid" VARCHAR(100) NULL,
    ADD COLUMN IF NOT EXISTS "FrmrOidSyncDate" TIMESTAMP WITH TIME ZONE NULL;

-- Комментарий к полю
COMMENT ON COLUMN "Staff"."FrmrOid" IS 'OID (Object Identifier) медицинского работника в ФРМР (Федеральный регистр медицинских работников). Используется для интеграции с ЕГИСЗ и генерации CDA R2 документов';
COMMENT ON COLUMN "Staff"."FrmrOidSyncDate" IS 'Дата последней синхронизации OID с ФРМР';

-- Индекс для быстрого поиска по OID
CREATE INDEX IF NOT EXISTS "IX_Staff_FrmrOid" ON "Staff"("FrmrOid") WHERE "FrmrOid" IS NOT NULL;

-- Уникальный индекс для OID (один OID на одного сотрудника)
CREATE UNIQUE INDEX IF NOT EXISTS "IX_Staff_FrmrOid_Unique" 
    ON "Staff"("FrmrOid") 
    WHERE "FrmrOid" IS NOT NULL AND "IsDeleted" = false;

