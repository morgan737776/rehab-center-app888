-- МОДУЛЬ 3: Создание таблицы DataConflictTickets для разрешения конфликтов данных
-- Дата: 2025-01-27

CREATE TABLE IF NOT EXISTS public."DataConflictTickets" (
    "Id" uuid NOT NULL DEFAULT gen_random_uuid(),
    "PatientId" uuid NOT NULL,
    "ConflictingPatientId" uuid NOT NULL,
    "ConflictType" character varying(50) NOT NULL,
    "ConflictingFields" jsonb NOT NULL,
    "Status" character varying(50) NOT NULL DEFAULT 'Pending',
    "ResolutionStrategy" character varying(50),
    "ResolvedBy" uuid,
    "ResolvedAt" timestamp with time zone,
    "ResolutionNotes" text,
    "CreatedAt" timestamp with time zone NOT NULL DEFAULT now(),
    "UpdatedAt" timestamp with time zone,
    "IsDeleted" boolean NOT NULL DEFAULT false,
    "DeletedAt" timestamp with time zone,
    CONSTRAINT "PK_DataConflictTickets" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_DataConflictTickets_Patient" FOREIGN KEY ("PatientId") 
        REFERENCES public."Patients" ("Id") ON DELETE CASCADE,
    CONSTRAINT "FK_DataConflictTickets_ConflictingPatient" FOREIGN KEY ("ConflictingPatientId") 
        REFERENCES public."Patients" ("Id") ON DELETE CASCADE
);

-- Индексы
CREATE INDEX IF NOT EXISTS "IX_DataConflictTickets_PatientId" 
ON public."DataConflictTickets" ("PatientId") 
WHERE "IsDeleted" = false;

CREATE INDEX IF NOT EXISTS "IX_DataConflictTickets_ConflictingPatientId" 
ON public."DataConflictTickets" ("ConflictingPatientId") 
WHERE "IsDeleted" = false;

CREATE INDEX IF NOT EXISTS "IX_DataConflictTickets_Status" 
ON public."DataConflictTickets" ("Status") 
WHERE "IsDeleted" = false;

CREATE INDEX IF NOT EXISTS "IX_DataConflictTickets_ConflictType" 
ON public."DataConflictTickets" ("ConflictType") 
WHERE "IsDeleted" = false;

-- Комментарии
COMMENT ON TABLE public."DataConflictTickets" IS 'Тикеты для разрешения конфликтов данных пациентов (MDM)';
COMMENT ON COLUMN public."DataConflictTickets"."ConflictType" IS 'Тип конфликта: Duplicate, DataMismatch, etc.';
COMMENT ON COLUMN public."DataConflictTickets"."Status" IS 'Статус: Pending, Resolved, Merged';
COMMENT ON COLUMN public."DataConflictTickets"."ResolutionStrategy" IS 'Стратегия разрешения: ExternalWins, Manual, SmartMerge';







