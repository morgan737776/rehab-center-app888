-- Миграция: Обновление справочника МКФ с иерархией и демо-данными
-- Дата: 2025-01-27
-- Smart Rehab Core v4.0
-- 
-- Цель: 
-- 1. Обновить существующие записи МКФ, заполнив поля Category, ParentCode, Level
-- 2. Добавить демо-данные для тестирования функционала планирования реабилитации
--
-- Примечание: Эта миграция обновляет существующие записи и добавляет новые демо-данные

-- ============================================
-- ЧАСТЬ 1: ОБНОВЛЕНИЕ СУЩЕСТВУЮЩИХ ЗАПИСЕЙ
-- ============================================

-- Функция для извлечения категории из кода МКФ
DO $$
DECLARE
    rec RECORD;
    category_char CHAR(1);
    parent_code VARCHAR(50);
    level_num INTEGER;
BEGIN
    -- Обновляем все существующие записи
    FOR rec IN SELECT "Id", "Code" FROM "ICFCodes" WHERE "IsDeleted" = false LOOP
        -- Извлекаем категорию (первый символ кода)
        category_char := SUBSTRING(rec."Code" FROM 1 FOR 1);
        
        -- Определяем уровень иерархии
        IF LENGTH(rec."Code") <= 2 THEN
            level_num := 1;
            parent_code := NULL;
        ELSIF LENGTH(rec."Code") = 3 THEN
            level_num := 2;
            parent_code := SUBSTRING(rec."Code" FROM 1 FOR 2);
        ELSIF LENGTH(rec."Code") = 4 THEN
            level_num := 3;
            parent_code := SUBSTRING(rec."Code" FROM 1 FOR 3);
        ELSIF LENGTH(rec."Code") = 5 THEN
            level_num := 4;
            parent_code := SUBSTRING(rec."Code" FROM 1 FOR 4);
        ELSE
            level_num := 5;
            parent_code := SUBSTRING(rec."Code" FROM 1 FOR 5);
        END IF;
        
        -- Обновляем запись
        UPDATE "ICFCodes"
        SET 
            "Category" = category_char,
            "ParentCode" = CASE WHEN parent_code IS NOT NULL AND parent_code != rec."Code" THEN parent_code ELSE NULL END,
            "Level" = level_num,
            "IsActive" = true,
            "UpdatedAt" = CURRENT_TIMESTAMP
        WHERE "Id" = rec."Id";
    END LOOP;
END $$;

-- ============================================
-- ЧАСТЬ 2: ДОБАВЛЕНИЕ ДЕМО-ДАННЫХ
-- ============================================

-- Добавляем популярные коды МКФ для реабилитации (если их еще нет)
-- Эти коды часто используются в реабилитационной практике

-- b1: Психические функции (дополнительные детали)
INSERT INTO "ICFCodes" ("Id", "Code", "Description", "Category", "ParentCode", "Level", "IsActive", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
VALUES 
    (gen_random_uuid(), 'b1100', 'Функции сознания, уточненные', 'b', 'b110', 3, true, CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'b1101', 'Ясность сознания', 'b', 'b110', 3, true, CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'b1102', 'Непрерывность сознания', 'b', 'b110', 3, true, CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'b1140', 'Ориентация во времени', 'b', 'b114', 3, true, CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'b1141', 'Ориентация в месте', 'b', 'b114', 3, true, CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'b1142', 'Ориентация в отношении себя', 'b', 'b114', 3, true, CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'b1143', 'Ориентация в отношении других лиц', 'b', 'b114', 3, true, CURRENT_TIMESTAMP, NULL, false, NULL)
ON CONFLICT ("Code") DO UPDATE SET
    "Category" = EXCLUDED."Category",
    "ParentCode" = EXCLUDED."ParentCode",
    "Level" = EXCLUDED."Level",
    "IsActive" = EXCLUDED."IsActive",
    "UpdatedAt" = CURRENT_TIMESTAMP,
    "IsDeleted" = false,
    "DeletedAt" = NULL;

-- b2: Сенсорные функции (дополнительные детали)
INSERT INTO "ICFCodes" ("Id", "Code", "Description", "Category", "ParentCode", "Level", "IsActive", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
VALUES 
    (gen_random_uuid(), 'b2100', 'Острота зрения бинокулярная', 'b', 'b210', 3, true, CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'b2101', 'Острота зрения монокулярная', 'b', 'b210', 3, true, CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'b2102', 'Поле зрения', 'b', 'b210', 3, true, CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'b2300', 'Распознавание звуков', 'b', 'b230', 3, true, CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'b2301', 'Локализация источника звука', 'b', 'b230', 3, true, CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'b2800', 'Боль в теле', 'b', 'b280', 3, true, CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'b2801', 'Боль в одной части тела', 'b', 'b280', 3, true, CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'b2802', 'Боль в нескольких частях тела', 'b', 'b280', 3, true, CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'b2803', 'Боль во всем теле', 'b', 'b280', 3, true, CURRENT_TIMESTAMP, NULL, false, NULL)
ON CONFLICT ("Code") DO UPDATE SET
    "Category" = EXCLUDED."Category",
    "ParentCode" = EXCLUDED."ParentCode",
    "Level" = EXCLUDED."Level",
    "IsActive" = EXCLUDED."IsActive",
    "UpdatedAt" = CURRENT_TIMESTAMP,
    "IsDeleted" = false,
    "DeletedAt" = NULL;

-- b7: Нейромышечные функции (критично для реабилитации)
INSERT INTO "ICFCodes" ("Id", "Code", "Description", "Category", "ParentCode", "Level", "IsActive", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
VALUES 
    (gen_random_uuid(), 'b7100', 'Подвижность одного сустава', 'b', 'b710', 3, true, CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'b7101', 'Подвижность нескольких суставов', 'b', 'b710', 3, true, CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'b7102', 'Подвижность суставов во всем теле', 'b', 'b710', 3, true, CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'b7300', 'Сила мышц одной конечности', 'b', 'b730', 3, true, CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'b7301', 'Сила мышц одной стороны тела', 'b', 'b730', 3, true, CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'b7302', 'Сила мышц нижней половины тела', 'b', 'b730', 3, true, CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'b7303', 'Сила мышц всех конечностей', 'b', 'b730', 3, true, CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'b7304', 'Сила мышц туловища', 'b', 'b730', 3, true, CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'b7700', 'Функции походки', 'b', 'b770', 3, true, CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'b7701', 'Паттерн походки', 'b', 'b770', 3, true, CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'b7702', 'Функции, связанные с походкой', 'b', 'b770', 3, true, CURRENT_TIMESTAMP, NULL, false, NULL)
ON CONFLICT ("Code") DO UPDATE SET
    "Category" = EXCLUDED."Category",
    "ParentCode" = EXCLUDED."ParentCode",
    "Level" = EXCLUDED."Level",
    "IsActive" = EXCLUDED."IsActive",
    "UpdatedAt" = CURRENT_TIMESTAMP,
    "IsDeleted" = false,
    "DeletedAt" = NULL;

-- d4: Мобильность (критично для реабилитации)
INSERT INTO "ICFCodes" ("Id", "Code", "Description", "Category", "ParentCode", "Level", "IsActive", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
VALUES 
    (gen_random_uuid(), 'd4100', 'Лежание', 'd', 'd410', 3, true, CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'd4101', 'Сидение', 'd', 'd410', 3, true, CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'd4102', 'Стояние', 'd', 'd410', 3, true, CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'd4103', 'Сгибание', 'd', 'd410', 3, true, CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'd4104', 'Приседание', 'd', 'd410', 3, true, CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'd4105', 'На коленях', 'd', 'd410', 3, true, CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'd4106', 'Перемещение из одного положения в другое', 'd', 'd410', 3, true, CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'd4500', 'Ходьба на короткие расстояния', 'd', 'd450', 3, true, CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'd4501', 'Ходьба на дальние расстояния', 'd', 'd450', 3, true, CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'd4502', 'Ходьба по различным поверхностям', 'd', 'd450', 3, true, CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'd4503', 'Ходьба вокруг препятствий', 'd', 'd450', 3, true, CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'd4550', 'Ползание', 'd', 'd455', 3, true, CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'd4551', 'Качание', 'd', 'd455', 3, true, CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'd4552', 'Бег', 'd', 'd455', 3, true, CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'd4553', 'Прыжки', 'd', 'd455', 3, true, CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'd4554', 'Плавание', 'd', 'd455', 3, true, CURRENT_TIMESTAMP, NULL, false, NULL)
ON CONFLICT ("Code") DO UPDATE SET
    "Category" = EXCLUDED."Category",
    "ParentCode" = EXCLUDED."ParentCode",
    "Level" = EXCLUDED."Level",
    "IsActive" = EXCLUDED."IsActive",
    "UpdatedAt" = CURRENT_TIMESTAMP,
    "IsDeleted" = false,
    "DeletedAt" = NULL;

-- d5: Самообслуживание (критично для реабилитации)
INSERT INTO "ICFCodes" ("Id", "Code", "Description", "Category", "ParentCode", "Level", "IsActive", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
VALUES 
    (gen_random_uuid(), 'd5100', 'Мытье частей тела', 'd', 'd510', 3, true, CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'd5101', 'Мытье всего тела', 'd', 'd510', 3, true, CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'd5102', 'Сушение', 'd', 'd510', 3, true, CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'd5400', 'Надевание одежды', 'd', 'd540', 3, true, CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'd5401', 'Снятие одежды', 'd', 'd540', 3, true, CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'd5402', 'Надевание или снятие нижнего белья', 'd', 'd540', 3, true, CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'd5403', 'Надевание или снятие верхней одежды', 'd', 'd540', 3, true, CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'd5404', 'Надевание или снятие обуви', 'd', 'd540', 3, true, CURRENT_TIMESTAMP, NULL, false, NULL)
ON CONFLICT ("Code") DO UPDATE SET
    "Category" = EXCLUDED."Category",
    "ParentCode" = EXCLUDED."ParentCode",
    "Level" = EXCLUDED."Level",
    "IsActive" = EXCLUDED."IsActive",
    "UpdatedAt" = CURRENT_TIMESTAMP,
    "IsDeleted" = false,
    "DeletedAt" = NULL;

-- e1: Продукты и технологии (для социальной реабилитации)
INSERT INTO "ICFCodes" ("Id", "Code", "Description", "Category", "ParentCode", "Level", "IsActive", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
VALUES 
    (gen_random_uuid(), 'e1150', 'Общие продукты и технологии для личного использования', 'e', 'e115', 3, true, CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'e1151', 'Продукты и технологии для личной гигиены', 'e', 'e115', 3, true, CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'e1152', 'Продукты и технологии для одевания', 'e', 'e115', 3, true, CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'e1200', 'Общие продукты и технологии для личной мобильности', 'e', 'e120', 3, true, CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'e1201', 'Продукты и технологии для передвижения внутри помещений', 'e', 'e120', 3, true, CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'e1202', 'Продукты и технологии для передвижения вне помещений', 'e', 'e120', 3, true, CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'e1203', 'Продукты и технологии для передвижения в помещении и вне его', 'e', 'e120', 3, true, CURRENT_TIMESTAMP, NULL, false, NULL)
ON CONFLICT ("Code") DO UPDATE SET
    "Category" = EXCLUDED."Category",
    "ParentCode" = EXCLUDED."ParentCode",
    "Level" = EXCLUDED."Level",
    "IsActive" = EXCLUDED."IsActive",
    "UpdatedAt" = CURRENT_TIMESTAMP,
    "IsDeleted" = false,
    "DeletedAt" = NULL;

-- e3: Поддержка и взаимосвязи (для социальной реабилитации)
INSERT INTO "ICFCodes" ("Id", "Code", "Description", "Category", "ParentCode", "Level", "IsActive", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
VALUES 
    (gen_random_uuid(), 'e3400', 'Персонал, оказывающий персональную помощь', 'e', 'e340', 3, true, CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'e3401', 'Помощники', 'e', 'e340', 3, true, CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'e3450', 'Врачи', 'e', 'e345', 3, true, CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'e3451', 'Медсестры', 'e', 'e345', 3, true, CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'e3452', 'Физиотерапевты', 'e', 'e345', 3, true, CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'e3453', 'Эрготерапевты', 'e', 'e345', 3, true, CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'e3454', 'Логопеды', 'e', 'e345', 3, true, CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'e3455', 'Психологи', 'e', 'e345', 3, true, CURRENT_TIMESTAMP, NULL, false, NULL),
    (gen_random_uuid(), 'e3456', 'Социальные работники', 'e', 'e345', 3, true, CURRENT_TIMESTAMP, NULL, false, NULL)
ON CONFLICT ("Code") DO UPDATE SET
    "Category" = EXCLUDED."Category",
    "ParentCode" = EXCLUDED."ParentCode",
    "Level" = EXCLUDED."Level",
    "IsActive" = EXCLUDED."IsActive",
    "UpdatedAt" = CURRENT_TIMESTAMP,
    "IsDeleted" = false,
    "DeletedAt" = NULL;

-- ============================================
-- ЧАСТЬ 3: СОЗДАНИЕ ИНДЕКСОВ (если еще не созданы)
-- ============================================

-- Уникальный индекс на Code (если еще не создан)
DO $$
BEGIN
    IF NOT EXISTS (
        SELECT 1 FROM pg_indexes 
        WHERE indexname = 'IX_ICFCodes_Code' 
        AND tablename = 'ICFCodes'
    ) THEN
        CREATE UNIQUE INDEX "IX_ICFCodes_Code" ON "ICFCodes"("Code") WHERE "IsDeleted" = false;
    END IF;
END $$;

-- Индекс на Category
DO $$
BEGIN
    IF NOT EXISTS (
        SELECT 1 FROM pg_indexes 
        WHERE indexname = 'IX_ICFCodes_Category' 
        AND tablename = 'ICFCodes'
    ) THEN
        CREATE INDEX "IX_ICFCodes_Category" ON "ICFCodes"("Category");
    END IF;
END $$;

-- Индекс на ParentCode
DO $$
BEGIN
    IF NOT EXISTS (
        SELECT 1 FROM pg_indexes 
        WHERE indexname = 'IX_ICFCodes_ParentCode' 
        AND tablename = 'ICFCodes'
    ) THEN
        CREATE INDEX "IX_ICFCodes_ParentCode" ON "ICFCodes"("ParentCode") WHERE "ParentCode" IS NOT NULL;
    END IF;
END $$;

-- Составной индекс на Category и IsActive
DO $$
BEGIN
    IF NOT EXISTS (
        SELECT 1 FROM pg_indexes 
        WHERE indexname = 'IX_ICFCodes_Category_IsActive' 
        AND tablename = 'ICFCodes'
    ) THEN
        CREATE INDEX "IX_ICFCodes_Category_IsActive" ON "ICFCodes"("Category", "IsActive");
    END IF;
END $$;

-- ============================================
-- ЧАСТЬ 4: СТАТИСТИКА
-- ============================================

-- Обновляем статистику таблицы для оптимизации запросов
ANALYZE "ICFCodes";

-- ============================================
-- РЕЗУЛЬТАТ
-- ============================================

-- Выводим статистику обновления
DO $$
DECLARE
    total_count INTEGER;
    updated_count INTEGER;
    demo_count INTEGER;
BEGIN
    SELECT COUNT(*) INTO total_count FROM "ICFCodes" WHERE "IsDeleted" = false;
    SELECT COUNT(*) INTO updated_count FROM "ICFCodes" WHERE "Category" != '' AND "IsDeleted" = false;
    SELECT COUNT(*) INTO demo_count FROM "ICFCodes" WHERE "Level" >= 3 AND "IsDeleted" = false;
    
    RAISE NOTICE 'МКФ справочник обновлен:';
    RAISE NOTICE '  Всего записей: %', total_count;
    RAISE NOTICE '  Обновлено с категориями: %', updated_count;
    RAISE NOTICE '  Детализированных кодов (уровень 3+): %', demo_count;
END $$;

COMMENT ON TABLE "ICFCodes" IS 'Международная классификация функционирования, ограничений жизнедеятельности и здоровья (МКФ). Обновлено с иерархией и демо-данными: 2025-01-27';

