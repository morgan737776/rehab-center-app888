-- Добавляем колонку CommitteeAppointmentId в таблицу Documents
ALTER TABLE "Documents" 
ADD COLUMN IF NOT EXISTS "CommitteeAppointmentId" uuid NULL;

-- Добавляем внешний ключ
DO $$
BEGIN
    IF NOT EXISTS (
        SELECT 1 FROM pg_constraint 
        WHERE conname = 'FK_Documents_CommitteeAppointments_CommitteeAppointmentId'
    ) THEN
        ALTER TABLE "Documents"
        ADD CONSTRAINT "FK_Documents_CommitteeAppointments_CommitteeAppointmentId"
        FOREIGN KEY ("CommitteeAppointmentId")
        REFERENCES "CommitteeAppointments"("Id")
        ON DELETE SET NULL;
    END IF;
END $$;

-- Добавляем индекс
CREATE INDEX IF NOT EXISTS "IX_Documents_CommitteeAppointmentId" 
ON "Documents"("CommitteeAppointmentId");
