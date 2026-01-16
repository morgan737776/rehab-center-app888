-- ============================================
-- Миграция: Создание таблиц для системы "Умных Осмотров" (Smart Assessments)
-- Дата: 2025-01-03
-- Версия: 4.0
-- ============================================

-- ============================================
-- Таблица DocTemplates (Шаблоны умных осмотров)
-- ============================================
CREATE TABLE IF NOT EXISTS clinical."DocTemplates" (
    "Id" uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    "Code" varchar(100) NOT NULL,
    "Title" varchar(200) NOT NULL,
    "Description" varchar(1000),
    "Specialty" integer NOT NULL,
    "VisitStage" integer NOT NULL,
    "Schema" jsonb NOT NULL DEFAULT '{}',
    "PrintTemplate" text NOT NULL,
    "IsActive" boolean NOT NULL DEFAULT true,
    "DisplayOrder" integer NOT NULL DEFAULT 0,
    "CreatedAt" timestamp with time zone NOT NULL DEFAULT NOW(),
    "UpdatedAt" timestamp with time zone,
    "IsDeleted" boolean NOT NULL DEFAULT false,
    "DeletedAt" timestamp with time zone,
    CONSTRAINT "UQ_DocTemplates_Code" UNIQUE ("Code")
);

-- Уникальный индекс для Code (только для не удаленных)
CREATE UNIQUE INDEX IF NOT EXISTS "IX_DocTemplates_Code_Unique" 
    ON clinical."DocTemplates" ("Code") 
    WHERE "IsDeleted" = false;

-- Индекс для быстрого поиска по специальности и стадии
CREATE INDEX IF NOT EXISTS "IX_DocTemplates_Specialty_VisitStage_IsActive" 
    ON clinical."DocTemplates" ("Specialty", "VisitStage", "IsActive") 
    WHERE "IsDeleted" = false;

-- Индекс для активных шаблонов
CREATE INDEX IF NOT EXISTS "IX_DocTemplates_IsActive" 
    ON clinical."DocTemplates" ("IsActive") 
    WHERE "IsDeleted" = false AND "IsActive" = true;

-- ============================================
-- Таблица DocumentAttachments (Вложения к клиническим документам)
-- ============================================
CREATE TABLE IF NOT EXISTS clinical."DocumentAttachments" (
    "Id" uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    "ClinicalDocumentId" uuid NOT NULL,
    "FileName" varchar(500) NOT NULL,
    "OriginalFileName" varchar(500),
    "FileType" varchar(100) NOT NULL,
    "FileSize" bigint NOT NULL,
    "StoragePath" varchar(1000) NOT NULL,
    "Description" varchar(1000),
    "Category" varchar(100),
    "UploadedByStaffId" uuid NOT NULL,
    "UploadedAt" timestamp with time zone NOT NULL DEFAULT NOW(),
    "CreatedAt" timestamp with time zone NOT NULL DEFAULT NOW(),
    "UpdatedAt" timestamp with time zone,
    "IsDeleted" boolean NOT NULL DEFAULT false,
    "DeletedAt" timestamp with time zone,
    CONSTRAINT "FK_DocumentAttachments_ClinicalDocuments" 
        FOREIGN KEY ("ClinicalDocumentId") 
        REFERENCES clinical."ClinicalDocuments" ("Id") 
        ON DELETE CASCADE,
    CONSTRAINT "FK_DocumentAttachments_Staff" 
        FOREIGN KEY ("UploadedByStaffId") 
        REFERENCES "Staff" ("Id") 
        ON DELETE RESTRICT
);

-- Индексы для DocumentAttachments
CREATE INDEX IF NOT EXISTS "IX_DocumentAttachments_ClinicalDocumentId" 
    ON clinical."DocumentAttachments" ("ClinicalDocumentId") 
    WHERE "IsDeleted" = false;

CREATE INDEX IF NOT EXISTS "IX_DocumentAttachments_ClinicalDocumentId_Category" 
    ON clinical."DocumentAttachments" ("ClinicalDocumentId", "Category") 
    WHERE "IsDeleted" = false;

-- ============================================
-- Добавление колонки DocTemplateId в ClinicalDocuments
-- ============================================
DO $$ 
BEGIN
    IF NOT EXISTS (
        SELECT 1 FROM information_schema.columns 
        WHERE table_schema = 'clinical' 
        AND table_name = 'ClinicalDocuments' 
        AND column_name = 'DocTemplateId'
    ) THEN
        ALTER TABLE clinical."ClinicalDocuments" 
        ADD COLUMN "DocTemplateId" uuid;
        
        -- Внешний ключ
        ALTER TABLE clinical."ClinicalDocuments"
        ADD CONSTRAINT "FK_ClinicalDocuments_DocTemplates"
            FOREIGN KEY ("DocTemplateId")
            REFERENCES clinical."DocTemplates" ("Id")
            ON DELETE SET NULL;
        
        -- Индекс
        CREATE INDEX IF NOT EXISTS "IX_ClinicalDocuments_DocTemplateId"
            ON clinical."ClinicalDocuments" ("DocTemplateId")
            WHERE "DocTemplateId" IS NOT NULL;
    END IF;
END $$;

-- ============================================
-- Комментарии к таблицам
-- ============================================
COMMENT ON TABLE clinical."DocTemplates" IS 'Шаблоны для умных осмотров (Smart Assessments)';
COMMENT ON COLUMN clinical."DocTemplates"."Code" IS 'Уникальный код шаблона (например: LOGO_INITIAL)';
COMMENT ON COLUMN clinical."DocTemplates"."Schema" IS 'JSON Schema для фронтенда (Formly / JSON Schema)';
COMMENT ON COLUMN clinical."DocTemplates"."PrintTemplate" IS 'Шаблон для генерации печатной версии (HTML с плейсхолдерами)';

COMMENT ON TABLE clinical."DocumentAttachments" IS 'Вложения (файлы) к клиническим документам';
COMMENT ON COLUMN clinical."DocumentAttachments"."StoragePath" IS 'Путь к файлу в хранилище (URL или путь на диске)';
COMMENT ON COLUMN clinical."DocumentAttachments"."Category" IS 'Категория файла (Рентген, ЭКГ, Фото, Документ)';

