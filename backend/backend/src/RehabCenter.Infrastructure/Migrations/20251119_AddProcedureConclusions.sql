-- Создание таблицы для заключений специалистов по процедурам
CREATE TABLE IF NOT EXISTS "ProcedureConclusions" (
    "Id" UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    "AppointmentId" UUID NOT NULL,
    "StaffId" UUID NOT NULL,
    "PatientId" UUID NOT NULL,
    "ConclusionType" VARCHAR(100) NOT NULL,
    "ConclusionText" TEXT NOT NULL,
    "PatientComplaints" TEXT,
    "ObjectiveData" TEXT,
    "Recommendations" TEXT,
    "AdditionalDataJson" TEXT,
    "ConclusionDateTime" TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
    "CreatedAt" TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
    "UpdatedAt" TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
    "IsDeleted" BOOLEAN NOT NULL DEFAULT FALSE,
    CONSTRAINT "FK_ProcedureConclusions_Appointments" FOREIGN KEY ("AppointmentId") 
        REFERENCES "Appointments"("Id") ON DELETE CASCADE,
    CONSTRAINT "FK_ProcedureConclusions_Staff" FOREIGN KEY ("StaffId") 
        REFERENCES "Staff"("Id") ON DELETE RESTRICT,
    CONSTRAINT "FK_ProcedureConclusions_Patients" FOREIGN KEY ("PatientId") 
        REFERENCES "Patients"("Id") ON DELETE CASCADE
);

-- Создание индексов для оптимизации запросов
CREATE INDEX IF NOT EXISTS "IX_ProcedureConclusions_AppointmentId" 
    ON "ProcedureConclusions"("AppointmentId");

CREATE INDEX IF NOT EXISTS "IX_ProcedureConclusions_StaffId" 
    ON "ProcedureConclusions"("StaffId");

CREATE INDEX IF NOT EXISTS "IX_ProcedureConclusions_PatientId" 
    ON "ProcedureConclusions"("PatientId");

CREATE INDEX IF NOT EXISTS "IX_ProcedureConclusions_ConclusionDateTime" 
    ON "ProcedureConclusions"("ConclusionDateTime");

-- Установка кодировки UTF-8
ALTER TABLE "ProcedureConclusions" 
    ALTER COLUMN "ConclusionType" TYPE VARCHAR(100) COLLATE "ucs_basic",
    ALTER COLUMN "ConclusionText" TYPE TEXT COLLATE "ucs_basic",
    ALTER COLUMN "PatientComplaints" TYPE TEXT COLLATE "ucs_basic",
    ALTER COLUMN "ObjectiveData" TYPE TEXT COLLATE "ucs_basic",
    ALTER COLUMN "Recommendations" TYPE TEXT COLLATE "ucs_basic";

-- Добавление комментариев
COMMENT ON TABLE "ProcedureConclusions" IS 'Заключения специалистов по процедурам';
COMMENT ON COLUMN "ProcedureConclusions"."AppointmentId" IS 'Связь с назначением';
COMMENT ON COLUMN "ProcedureConclusions"."StaffId" IS 'Специалист, составивший заключение';
COMMENT ON COLUMN "ProcedureConclusions"."PatientId" IS 'Пациент';
COMMENT ON COLUMN "ProcedureConclusions"."ConclusionType" IS 'Тип заключения (Осмотр врача, Заключение специалиста)';
COMMENT ON COLUMN "ProcedureConclusions"."ConclusionText" IS 'Текст заключения';
COMMENT ON COLUMN "ProcedureConclusions"."PatientComplaints" IS 'Жалобы пациента';
COMMENT ON COLUMN "ProcedureConclusions"."ObjectiveData" IS 'Объективные данные (осмотр)';
COMMENT ON COLUMN "ProcedureConclusions"."Recommendations" IS 'Рекомендации';
COMMENT ON COLUMN "ProcedureConclusions"."ConclusionDateTime" IS 'Дата и время создания заключения';


