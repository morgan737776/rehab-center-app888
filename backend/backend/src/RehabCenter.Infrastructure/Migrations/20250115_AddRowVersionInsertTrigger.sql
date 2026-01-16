-- Миграция: Триггер для автоматической генерации RowVersion при INSERT
-- Дата: 2025-01-15
-- Описание: Добавляет триггер BEFORE INSERT для автоматической генерации RowVersion
--           если он не установлен при создании записи

-- Включаем расширение pgcrypto для gen_random_bytes
CREATE EXTENSION IF NOT EXISTS pgcrypto;

-- Создание функции для автоматической генерации RowVersion при INSERT
CREATE OR REPLACE FUNCTION generate_appointments_rowversion_on_insert()
RETURNS TRIGGER AS $$
BEGIN
    -- Если RowVersion не установлен, генерируем его
    IF NEW."RowVersion" IS NULL OR length(NEW."RowVersion") = 0 THEN
        NEW."RowVersion" = gen_random_bytes(8);
    END IF;
    
    -- Устанавливаем CreatedAt, если не установлен
    IF NEW."CreatedAt" IS NULL THEN
        NEW."CreatedAt" = CURRENT_TIMESTAMP;
    END IF;
    
    RETURN NEW;
END;
$$ LANGUAGE plpgsql;

-- Удаляем триггер, если существует
DROP TRIGGER IF EXISTS trigger_generate_appointments_rowversion_on_insert ON "Appointments";

-- Создаем триггер BEFORE INSERT
CREATE TRIGGER trigger_generate_appointments_rowversion_on_insert
    BEFORE INSERT ON "Appointments"
    FOR EACH ROW
    EXECUTE FUNCTION generate_appointments_rowversion_on_insert();

-- Комментарий
COMMENT ON FUNCTION generate_appointments_rowversion_on_insert() IS 'Автоматически генерирует RowVersion при создании записи Appointment, если он не установлен';

