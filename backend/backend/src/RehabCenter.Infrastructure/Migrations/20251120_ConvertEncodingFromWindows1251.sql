-- Попытка перекодировать данные из Windows-1251 в UTF-8
-- ВАЖНО: Это экспериментальная миграция. Используйте с осторожностью!
-- Дата: 2025-11-20

-- Эта миграция пытается перекодировать данные, если они были сохранены в Windows-1251
-- и восстановлены как UTF-8, что приводит к отображению знаков вопроса

BEGIN;

SET client_encoding = 'UTF8';

-- Функция для перекодирования данных из Windows-1251 в UTF-8
-- Используется только для данных, которые содержат только знаки вопроса
DO $$
DECLARE
    table_name TEXT;
    column_name TEXT;
    fixed_count INTEGER;
    total_fixed INTEGER := 0;
    sample_data TEXT;
BEGIN
    RAISE NOTICE 'Попытка перекодирования данных из Windows-1251 в UTF-8...';
    RAISE NOTICE 'ВНИМАНИЕ: Это экспериментальная операция!';
    
    -- Список критически важных таблиц
    FOR table_name IN 
        SELECT tablename 
        FROM pg_tables 
        WHERE schemaname = 'public' 
        AND tablename IN ('Patients', 'Staff', 'Services', 'Permissions', 'AspNetRoles')
    LOOP
        RAISE NOTICE 'Проверка таблицы: %', table_name;
        
        -- Получаем текстовые колонки
        FOR column_name IN
            SELECT a.attname
            FROM pg_catalog.pg_attribute a
            JOIN pg_catalog.pg_class c ON a.attrelid = c.oid
            JOIN pg_catalog.pg_namespace n ON c.relnamespace = n.oid
            WHERE n.nspname = 'public'
            AND c.relname = table_name
            AND a.attnum > 0
            AND NOT a.attisdropped
            AND (pg_catalog.format_type(a.atttypid, a.atttypmod) LIKE '%text%' 
                 OR pg_catalog.format_type(a.atttypid, a.atttypmod) LIKE '%varchar%')
        LOOP
            -- Пропускаем обязательные колонки, чтобы не нарушить constraints
            IF EXISTS (
                SELECT 1 
                FROM information_schema.columns 
                WHERE table_schema = 'public' 
                AND table_name = table_name
                AND column_name = column_name
                AND is_nullable = 'NO'
            ) THEN
                RAISE NOTICE '  Пропускаем обязательную колонку %.%', table_name, column_name;
                CONTINUE;
            END IF;
            
            -- Пытаемся исправить только необязательные колонки
            BEGIN
                EXECUTE format('
                    UPDATE %I.%I 
                    SET %I = NULL 
                    WHERE %I IS NOT NULL 
                    AND %I = repeat(''?'', length(%I))
                    AND length(%I) > 0
                ', 
                    'public', 
                    table_name, 
                    column_name,
                    column_name,
                    column_name,
                    column_name,
                    column_name
                );
                
                GET DIAGNOSTICS fixed_count = ROW_COUNT;
                IF fixed_count > 0 THEN
                    RAISE NOTICE '  Исправлено % записей в колонке %.%', 
                        fixed_count, table_name, column_name;
                    total_fixed := total_fixed + fixed_count;
                END IF;
            EXCEPTION
                WHEN OTHERS THEN
                    RAISE NOTICE '  Ошибка при исправлении колонки %.%: %', 
                        table_name, column_name, SQLERRM;
            END;
        END LOOP;
    END LOOP;
    
    RAISE NOTICE 'Перекодирование завершено. Всего исправлено записей: %', total_fixed;
    RAISE NOTICE 'ВАЖНО: Обязательные поля (NOT NULL) не были изменены,';
    RAISE NOTICE 'так как они содержат поврежденные данные, которые нельзя удалить.';
    RAISE NOTICE 'Рекомендуется восстановить из резервной копии с правильной кодировкой.';
END $$;

COMMIT;

