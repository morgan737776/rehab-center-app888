-- Миграция: Создание схемы dictionaries и таблицы DrugInteractions для интеграции с ФРМР (ЕГИСЗ)
-- Дата: 2025-01-22

-- Создание схемы dictionaries для справочников
CREATE SCHEMA IF NOT EXISTS dictionaries;

-- Комментарий к схеме
COMMENT ON SCHEMA dictionaries IS 'Схема для справочников системы (МКБ-10, МКБ-11, ICF, лекарства, взаимодействия и т.д.)';

-- Создание таблицы Drugs в схеме dictionaries (если не существует)
CREATE TABLE IF NOT EXISTS dictionaries."Drugs" (
    "Id" UUID NOT NULL PRIMARY KEY DEFAULT gen_random_uuid(),
    "Name" TEXT NOT NULL,
    "InternationalName" TEXT,
    "TradeName" TEXT,
    "Manufacturer" TEXT,
    "ActiveIngredient" TEXT,
    "DrugClass" TEXT,
    "ATC" TEXT,
    "Description" TEXT,
    "Indications" TEXT,
    "Contraindications" TEXT,
    "SideEffects" TEXT,
    "DosageForm" TEXT,
    "IsPrescriptionRequired" BOOLEAN NOT NULL DEFAULT false,
    "IsActive" BOOLEAN NOT NULL DEFAULT true,
    "CreatedAt" TIMESTAMP WITH TIME ZONE NOT NULL DEFAULT CURRENT_TIMESTAMP,
    "UpdatedAt" TIMESTAMP WITH TIME ZONE,
    "IsDeleted" BOOLEAN NOT NULL DEFAULT false,
    "DeletedAt" TIMESTAMP WITH TIME ZONE
);

-- Индексы для таблицы Drugs
CREATE INDEX IF NOT EXISTS "IX_Drugs_Name" ON dictionaries."Drugs" ("Name");
CREATE INDEX IF NOT EXISTS "IX_Drugs_InternationalName" ON dictionaries."Drugs" ("InternationalName");
CREATE INDEX IF NOT EXISTS "IX_Drugs_ATC" ON dictionaries."Drugs" ("ATC");
CREATE INDEX IF NOT EXISTS "IX_Drugs_IsActive" ON dictionaries."Drugs" ("IsActive");
CREATE INDEX IF NOT EXISTS "IX_Drugs_DrugClass" ON dictionaries."Drugs" ("DrugClass") WHERE "DrugClass" IS NOT NULL;

-- Комментарии к таблице Drugs
COMMENT ON TABLE dictionaries."Drugs" IS 'Справочник лекарственных препаратов для проверки взаимодействий';

-- Создание таблицы DrugInteractions в схеме dictionaries
CREATE TABLE IF NOT EXISTS dictionaries."DrugInteractions" (
    "Id" UUID NOT NULL PRIMARY KEY DEFAULT gen_random_uuid(),
    "Drug1Id" UUID NOT NULL,
    "Drug2Id" UUID NOT NULL,
    "InteractionType" TEXT NOT NULL DEFAULT 'drug-drug',
    "SeverityLevel" TEXT NOT NULL DEFAULT 'Moderate',
    "Description" TEXT NOT NULL,
    "ClinicalSignificance" TEXT,
    "Recommendations" TEXT,
    "RequiresMonitoring" BOOLEAN NOT NULL DEFAULT false,
    "CanBeTakenTogetherWithAdjustment" BOOLEAN NOT NULL DEFAULT false,
    "Source" TEXT,
    "LastUpdated" TIMESTAMP WITH TIME ZONE NOT NULL DEFAULT CURRENT_TIMESTAMP,
    "CreatedAt" TIMESTAMP WITH TIME ZONE NOT NULL DEFAULT CURRENT_TIMESTAMP,
    "UpdatedAt" TIMESTAMP WITH TIME ZONE,
    "IsDeleted" BOOLEAN NOT NULL DEFAULT false,
    "DeletedAt" TIMESTAMP WITH TIME ZONE,
    
    CONSTRAINT "FK_DrugInteractions_Drugs_Drug1Id" FOREIGN KEY ("Drug1Id") REFERENCES dictionaries."Drugs" ("Id") ON DELETE CASCADE,
    CONSTRAINT "FK_DrugInteractions_Drugs_Drug2Id" FOREIGN KEY ("Drug2Id") REFERENCES dictionaries."Drugs" ("Id") ON DELETE CASCADE,
    
    -- Уникальное ограничение: одна запись взаимодействия для пары лекарств
    CONSTRAINT "UQ_DrugInteractions_Drug1_Drug2" UNIQUE ("Drug1Id", "Drug2Id")
);

-- Индексы для таблицы DrugInteractions
CREATE INDEX IF NOT EXISTS "IX_DrugInteractions_Drug1Id_Drug2Id" ON dictionaries."DrugInteractions" ("Drug1Id", "Drug2Id");
CREATE INDEX IF NOT EXISTS "IX_DrugInteractions_SeverityLevel" ON dictionaries."DrugInteractions" ("SeverityLevel");
CREATE INDEX IF NOT EXISTS "IX_DrugInteractions_Drug1Id" ON dictionaries."DrugInteractions" ("Drug1Id");
CREATE INDEX IF NOT EXISTS "IX_DrugInteractions_Drug2Id" ON dictionaries."DrugInteractions" ("Drug2Id");
CREATE INDEX IF NOT EXISTS "IX_DrugInteractions_InteractionType" ON dictionaries."DrugInteractions" ("InteractionType");

-- Комментарии к таблице DrugInteractions
COMMENT ON TABLE dictionaries."DrugInteractions" IS 'Взаимодействия между лекарственными препаратами для проверки совместимости';
COMMENT ON COLUMN dictionaries."DrugInteractions"."SeverityLevel" IS 'Уровень опасности: Critical (критический), Major (серьезный), Moderate (умеренный), Minor (незначительный)';
COMMENT ON COLUMN dictionaries."DrugInteractions"."InteractionType" IS 'Тип взаимодействия: drug-drug, drug-food, drug-disease, drug-allergy';

-- Импорт базовых данных: создание основных лекарств и их взаимодействий
DO $$
DECLARE
    ibuprofen_id UUID;
    paracetamol_id UUID;
    enalapril_id UUID;
    warfarin_id UUID;
    aspirin_id UUID;
    diclofenac_id UUID;
    metformin_id UUID;
BEGIN
    -- Создаем основные лекарства, если их нет
    -- Ибупрофен (НПВС)
    INSERT INTO dictionaries."Drugs" ("Id", "Name", "InternationalName", "TradeName", "DrugClass", "ATC", "Description", "IsActive")
    SELECT gen_random_uuid(), 'Ибупрофен', 'Ibuprofen', 'Нурофен', 'НПВС', 'M01AE01', 'Нестероидный противовоспалительный препарат', true
    WHERE NOT EXISTS (SELECT 1 FROM dictionaries."Drugs" WHERE "Name" = 'Ибупрофен' AND "IsDeleted" = false)
    RETURNING "Id" INTO ibuprofen_id;
    
    -- Парацетамол
    INSERT INTO dictionaries."Drugs" ("Id", "Name", "InternationalName", "TradeName", "DrugClass", "ATC", "Description", "IsActive")
    SELECT gen_random_uuid(), 'Парацетамол', 'Paracetamol', 'Панадол', 'Анальгетик', 'N02BE01', 'Анальгетик и жаропонижающее', true
    WHERE NOT EXISTS (SELECT 1 FROM dictionaries."Drugs" WHERE "Name" = 'Парацетамол' AND "IsDeleted" = false)
    RETURNING "Id" INTO paracetamol_id;
    
    -- Эналаприл (ингибитор АПФ)
    INSERT INTO dictionaries."Drugs" ("Id", "Name", "InternationalName", "TradeName", "DrugClass", "ATC", "Description", "IsActive")
    SELECT gen_random_uuid(), 'Эналаприл', 'Enalapril', 'Энап', 'Ингибитор АПФ', 'C09AA02', 'Антигипертензивный препарат', true
    WHERE NOT EXISTS (SELECT 1 FROM dictionaries."Drugs" WHERE "Name" = 'Эналаприл' AND "IsDeleted" = false)
    RETURNING "Id" INTO enalapril_id;
    
    -- Варфарин (антикоагулянт)
    INSERT INTO dictionaries."Drugs" ("Id", "Name", "InternationalName", "TradeName", "DrugClass", "ATC", "Description", "IsActive")
    SELECT gen_random_uuid(), 'Варфарин', 'Warfarin', 'Варфарин', 'Антикоагулянт', 'B01AA03', 'Антикоагулянт непрямого действия', true
    WHERE NOT EXISTS (SELECT 1 FROM dictionaries."Drugs" WHERE "Name" = 'Варфарин' AND "IsDeleted" = false)
    RETURNING "Id" INTO warfarin_id;
    
    -- Аспирин (антиагрегант)
    INSERT INTO dictionaries."Drugs" ("Id", "Name", "InternationalName", "TradeName", "DrugClass", "ATC", "Description", "IsActive")
    SELECT gen_random_uuid(), 'Аспирин', 'Aspirin', 'Ацетилсалициловая кислота', 'Антиагрегант', 'B01AC06', 'Антиагрегант и жаропонижающее', true
    WHERE NOT EXISTS (SELECT 1 FROM dictionaries."Drugs" WHERE "Name" = 'Аспирин' AND "IsDeleted" = false)
    RETURNING "Id" INTO aspirin_id;
    
    -- Диклофенак (НПВС)
    INSERT INTO dictionaries."Drugs" ("Id", "Name", "InternationalName", "TradeName", "DrugClass", "ATC", "Description", "IsActive")
    SELECT gen_random_uuid(), 'Диклофенак', 'Diclofenac', 'Вольтарен', 'НПВС', 'M01AB05', 'Нестероидный противовоспалительный препарат', true
    WHERE NOT EXISTS (SELECT 1 FROM dictionaries."Drugs" WHERE "Name" = 'Диклофенак' AND "IsDeleted" = false)
    RETURNING "Id" INTO diclofenac_id;
    
    -- Метформин (гипогликемический)
    INSERT INTO dictionaries."Drugs" ("Id", "Name", "InternationalName", "TradeName", "DrugClass", "ATC", "Description", "IsActive")
    SELECT gen_random_uuid(), 'Метформин', 'Metformin', 'Сиофор', 'Бигуанид', 'A10BA02', 'Гипогликемический препарат', true
    WHERE NOT EXISTS (SELECT 1 FROM dictionaries."Drugs" WHERE "Name" = 'Метформин' AND "IsDeleted" = false)
    RETURNING "Id" INTO metformin_id;
    
    -- Получаем ID, если лекарства уже существуют
    IF ibuprofen_id IS NULL THEN SELECT "Id" INTO ibuprofen_id FROM dictionaries."Drugs" WHERE "Name" = 'Ибупрофен' AND "IsDeleted" = false LIMIT 1; END IF;
    IF paracetamol_id IS NULL THEN SELECT "Id" INTO paracetamol_id FROM dictionaries."Drugs" WHERE "Name" = 'Парацетамол' AND "IsDeleted" = false LIMIT 1; END IF;
    IF enalapril_id IS NULL THEN SELECT "Id" INTO enalapril_id FROM dictionaries."Drugs" WHERE "Name" = 'Эналаприл' AND "IsDeleted" = false LIMIT 1; END IF;
    IF warfarin_id IS NULL THEN SELECT "Id" INTO warfarin_id FROM dictionaries."Drugs" WHERE "Name" = 'Варфарин' AND "IsDeleted" = false LIMIT 1; END IF;
    IF aspirin_id IS NULL THEN SELECT "Id" INTO aspirin_id FROM dictionaries."Drugs" WHERE "Name" = 'Аспирин' AND "IsDeleted" = false LIMIT 1; END IF;
    IF diclofenac_id IS NULL THEN SELECT "Id" INTO diclofenac_id FROM dictionaries."Drugs" WHERE "Name" = 'Диклофенак' AND "IsDeleted" = false LIMIT 1; END IF;
    IF metformin_id IS NULL THEN SELECT "Id" INTO metformin_id FROM dictionaries."Drugs" WHERE "Name" = 'Метформин' AND "IsDeleted" = false LIMIT 1; END IF;
    
    -- Взаимодействие: Варфарин + Аспирин (критическое) - повышенный риск кровотечений
    IF warfarin_id IS NOT NULL AND aspirin_id IS NOT NULL THEN
        INSERT INTO dictionaries."DrugInteractions" ("Id", "Drug1Id", "Drug2Id", "InteractionType", "SeverityLevel", "Description", "ClinicalSignificance", "Recommendations", "RequiresMonitoring", "CanBeTakenTogetherWithAdjustment", "Source")
        SELECT
            gen_random_uuid(),
            warfarin_id,
            aspirin_id,
            'drug-drug',
            'Critical',
            'Повышенный риск кровотечений при одновременном приеме варфарина и аспирина',
            'Значительно повышает риск серьезных кровотечений, включая желудочно-кишечные и внутричерепные',
            'Избегать одновременного приема. Если необходим, требуется тщательный мониторинг МНО и признаков кровотечения',
            true,
            false,
            'FDA, Micromedex, РЛС'
        WHERE NOT EXISTS (
            SELECT 1 FROM dictionaries."DrugInteractions" 
            WHERE ("Drug1Id" = warfarin_id AND "Drug2Id" = aspirin_id) 
               OR ("Drug1Id" = aspirin_id AND "Drug2Id" = warfarin_id)
            AND "IsDeleted" = false
        );
    END IF;
    
    -- Взаимодействие: Варфарин + Ибупрофен (серьезное) - усиление антикоагулянтного эффекта
    IF warfarin_id IS NOT NULL AND ibuprofen_id IS NOT NULL THEN
        INSERT INTO dictionaries."DrugInteractions" ("Id", "Drug1Id", "Drug2Id", "InteractionType", "SeverityLevel", "Description", "ClinicalSignificance", "Recommendations", "RequiresMonitoring", "CanBeTakenTogetherWithAdjustment", "Source")
        SELECT
            gen_random_uuid(),
            warfarin_id,
            ibuprofen_id,
            'drug-drug',
            'Major',
            'Ибупрофен может усилить антикоагулянтный эффект варфарина',
            'Повышает риск кровотечений за счет ингибирования агрегации тромбоцитов и потенцирования эффекта варфарина',
            'Избегать одновременного приема или использовать с осторожностью с частым мониторингом МНО',
            true,
            true,
            'FDA, Micromedex'
        WHERE NOT EXISTS (
            SELECT 1 FROM dictionaries."DrugInteractions" 
            WHERE ("Drug1Id" = warfarin_id AND "Drug2Id" = ibuprofen_id) 
               OR ("Drug1Id" = ibuprofen_id AND "Drug2Id" = warfarin_id)
            AND "IsDeleted" = false
        );
    END IF;
    
    -- Взаимодействие: Эналаприл + Ибупрофен (умеренное) - снижение антигипертензивного эффекта
    IF enalapril_id IS NOT NULL AND ibuprofen_id IS NOT NULL THEN
        INSERT INTO dictionaries."DrugInteractions" ("Id", "Drug1Id", "Drug2Id", "InteractionType", "SeverityLevel", "Description", "ClinicalSignificance", "Recommendations", "RequiresMonitoring", "CanBeTakenTogetherWithAdjustment", "Source")
        SELECT
            gen_random_uuid(),
            enalapril_id,
            ibuprofen_id,
            'drug-drug',
            'Moderate',
            'Ибупрофен может снизить антигипертензивный эффект эналаприла',
            'Может снизить эффективность лечения артериальной гипертензии из-за ингибирования синтеза простагландинов',
            'Мониторить артериальное давление. Возможно потребуется корректировка дозировки',
            true,
            true,
            'FDA'
        WHERE NOT EXISTS (
            SELECT 1 FROM dictionaries."DrugInteractions" 
            WHERE ("Drug1Id" = enalapril_id AND "Drug2Id" = ibuprofen_id) 
               OR ("Drug1Id" = ibuprofen_id AND "Drug2Id" = enalapril_id)
            AND "IsDeleted" = false
        );
    END IF;
    
    -- Взаимодействие: Ибупрофен + Парацетамол (безопасное) - можно принимать вместе
    IF ibuprofen_id IS NOT NULL AND paracetamol_id IS NOT NULL THEN
        INSERT INTO dictionaries."DrugInteractions" ("Id", "Drug1Id", "Drug2Id", "InteractionType", "SeverityLevel", "Description", "ClinicalSignificance", "Recommendations", "RequiresMonitoring", "CanBeTakenTogetherWithAdjustment", "Source")
        SELECT
            gen_random_uuid(),
            ibuprofen_id,
            paracetamol_id,
            'drug-drug',
            'Minor',
            'Можно принимать вместе для усиления обезболивающего эффекта',
            'Клинически значимого взаимодействия не обнаружено. Комбинация безопасна и эффективна',
            'Можно принимать вместе',
            false,
            true,
            'FDA, Cochrane Review'
        WHERE NOT EXISTS (
            SELECT 1 FROM dictionaries."DrugInteractions" 
            WHERE ("Drug1Id" = ibuprofen_id AND "Drug2Id" = paracetamol_id) 
               OR ("Drug1Id" = paracetamol_id AND "Drug2Id" = ibuprofen_id)
            AND "IsDeleted" = false
        );
    END IF;
    
    -- Взаимодействие: Ибупрофен + Диклофенак (дублирование терапии - два НПВС одновременно)
    IF ibuprofen_id IS NOT NULL AND diclofenac_id IS NOT NULL THEN
        INSERT INTO dictionaries."DrugInteractions" ("Id", "Drug1Id", "Drug2Id", "InteractionType", "SeverityLevel", "Description", "ClinicalSignificance", "Recommendations", "RequiresMonitoring", "CanBeTakenTogetherWithAdjustment", "Source")
        SELECT
            gen_random_uuid(),
            ibuprofen_id,
            diclofenac_id,
            'drug-drug',
            'Major',
            'Дублирование терапии: одновременный прием двух НПВС увеличивает риск побочных эффектов',
            'Повышенный риск желудочно-кишечных кровотечений, нефротоксичности и кардиоваскулярных осложнений',
            'Избегать одновременного приема двух НПВС. Выбрать один препарат',
            true,
            false,
            'FDA, РЛС'
        WHERE NOT EXISTS (
            SELECT 1 FROM dictionaries."DrugInteractions" 
            WHERE ("Drug1Id" = ibuprofen_id AND "Drug2Id" = diclofenac_id) 
               OR ("Drug1Id" = diclofenac_id AND "Drug2Id" = ibuprofen_id)
            AND "IsDeleted" = false
        );
    END IF;
    
    -- Взаимодействие: Метформин + Эналаприл (умеренное) - риск гипогликемии
    IF metformin_id IS NOT NULL AND enalapril_id IS NOT NULL THEN
        INSERT INTO dictionaries."DrugInteractions" ("Id", "Drug1Id", "Drug2Id", "InteractionType", "SeverityLevel", "Description", "ClinicalSignificance", "Recommendations", "RequiresMonitoring", "CanBeTakenTogetherWithAdjustment", "Source")
        SELECT
            gen_random_uuid(),
            metformin_id,
            enalapril_id,
            'drug-drug',
            'Moderate',
            'Эналаприл может усилить гипогликемический эффект метформина',
            'Повышенный риск развития гипогликемии, особенно у пожилых пациентов',
            'Мониторить уровень глюкозы крови. Возможно потребуется корректировка дозировки метформина',
            true,
            true,
            'FDA'
        WHERE NOT EXISTS (
            SELECT 1 FROM dictionaries."DrugInteractions" 
            WHERE ("Drug1Id" = metformin_id AND "Drug2Id" = enalapril_id) 
               OR ("Drug1Id" = enalapril_id AND "Drug2Id" = metformin_id)
            AND "IsDeleted" = false
        );
    END IF;
END $$;

-- Статистика импорта
SELECT 
    'Лекарств в справочнике: ' || COUNT(*) as stats
FROM dictionaries."Drugs" 
WHERE "IsDeleted" = false
UNION ALL
SELECT 
    'Взаимодействий в справочнике: ' || COUNT(*) 
FROM dictionaries."DrugInteractions" 
WHERE "IsDeleted" = false;

