-- Миграция: Удаление столбца TotalAmount из таблицы Contracts
-- Дата: 2025-01-15
-- Описание: Удаление поля "ИТОГО СУММА руб" из учета договоров

-- Удаление столбца TotalAmount из таблицы Contracts
ALTER TABLE "Contracts" DROP COLUMN IF EXISTS "TotalAmount";

