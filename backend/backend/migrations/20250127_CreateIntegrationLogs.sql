-- МОДУЛЬ 1: Создание таблицы IntegrationLogs для логирования интеграций
-- Дата: 2025-01-27

CREATE TABLE IF NOT EXISTS public."IntegrationLogs" (
    "Id" uuid NOT NULL DEFAULT gen_random_uuid(),
    "IntegrationType" character varying(50) NOT NULL,
    "Direction" character varying(20) NOT NULL,
    "Operation" character varying(100) NOT NULL,
    "Status" character varying(50) NOT NULL,
    "EntityId" uuid,
    "EntityType" character varying(50),
    "ExternalId" character varying(200),
    "RequestUrl" character varying(500),
    "HttpMethod" character varying(10),
    "RequestBody" jsonb,
    "ResponseBody" jsonb,
    "HttpStatusCode" integer,
    "ErrorMessage" text,
    "ErrorStackTrace" text,
    "RequestTimestamp" timestamp with time zone NOT NULL,
    "ResponseTimestamp" timestamp with time zone,
    "DurationMs" bigint,
    "RetryCount" integer NOT NULL DEFAULT 0,
    "BackgroundJobId" character varying(100),
    "Metadata" jsonb,
    "CreatedAt" timestamp with time zone NOT NULL DEFAULT now(),
    "UpdatedAt" timestamp with time zone,
    "IsDeleted" boolean NOT NULL DEFAULT false,
    "DeletedAt" timestamp with time zone,
    CONSTRAINT "PK_IntegrationLogs" PRIMARY KEY ("Id")
);

-- Индексы для оптимизации запросов
CREATE INDEX IF NOT EXISTS "IX_IntegrationLogs_EntityId_EntityType" 
ON public."IntegrationLogs" ("EntityId", "EntityType") 
WHERE "IsDeleted" = false;

CREATE INDEX IF NOT EXISTS "IX_IntegrationLogs_IntegrationType_Status" 
ON public."IntegrationLogs" ("IntegrationType", "Status") 
WHERE "IsDeleted" = false;

CREATE INDEX IF NOT EXISTS "IX_IntegrationLogs_RequestTimestamp" 
ON public."IntegrationLogs" ("RequestTimestamp" DESC) 
WHERE "IsDeleted" = false;

CREATE INDEX IF NOT EXISTS "IX_IntegrationLogs_ExternalId" 
ON public."IntegrationLogs" ("ExternalId") 
WHERE "IsDeleted" = false AND "ExternalId" IS NOT NULL;

CREATE INDEX IF NOT EXISTS "IX_IntegrationLogs_BackgroundJobId" 
ON public."IntegrationLogs" ("BackgroundJobId") 
WHERE "BackgroundJobId" IS NOT NULL;

-- Комментарии
COMMENT ON TABLE public."IntegrationLogs" IS 'Логи интеграции с внешними системами (ЭМК, ЕГИСЗ, ЕМИАС)';
COMMENT ON COLUMN public."IntegrationLogs"."IntegrationType" IS 'Тип интеграции (EMK, EGISZ, EMIAS)';
COMMENT ON COLUMN public."IntegrationLogs"."Direction" IS 'Направление (Inbound/Outbound)';
COMMENT ON COLUMN public."IntegrationLogs"."Status" IS 'Статус (Success, Failed, Pending, Retrying)';
COMMENT ON COLUMN public."IntegrationLogs"."BackgroundJobId" IS 'ID фоновой задачи Hangfire';







