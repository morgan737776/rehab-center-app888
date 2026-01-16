-- Добавляем колонку RehabilitationCourseId в таблицу MobileVisits
ALTER TABLE "MobileVisits" 
ADD COLUMN IF NOT EXISTS "RehabilitationCourseId" uuid NULL;

-- Добавляем внешний ключ
DO $$
BEGIN
    IF NOT EXISTS (
        SELECT 1 FROM pg_constraint 
        WHERE conname = 'FK_MobileVisits_RehabilitationCourses_RehabilitationCourseId'
    ) THEN
        ALTER TABLE "MobileVisits"
        ADD CONSTRAINT "FK_MobileVisits_RehabilitationCourses_RehabilitationCourseId"
        FOREIGN KEY ("RehabilitationCourseId")
        REFERENCES "RehabilitationCourses"("Id")
        ON DELETE SET NULL;
    END IF;
END $$;

-- Добавляем индекс
CREATE INDEX IF NOT EXISTS "IX_MobileVisits_RehabilitationCourseId" 
ON "MobileVisits"("RehabilitationCourseId");