-- Заполнение взаимодействий лекарств
-- Дата: 2025-01-03

DO $$
DECLARE
    ibuprofen_id UUID;
    paracetamol_id UUID;
    enalapril_id UUID;
    warfarin_id UUID;
    aspirin_id UUID;
BEGIN
    -- Получаем ID лекарств
    SELECT "Id" INTO ibuprofen_id FROM "Drugs" WHERE "Name" = 'Ибупрофен' LIMIT 1;
    SELECT "Id" INTO paracetamol_id FROM "Drugs" WHERE "Name" = 'Парацетамол' LIMIT 1;
    SELECT "Id" INTO enalapril_id FROM "Drugs" WHERE "Name" = 'Эналаприл' LIMIT 1;
    SELECT "Id" INTO warfarin_id FROM "Drugs" WHERE "Name" = 'Варфарин' LIMIT 1;
    SELECT "Id" INTO aspirin_id FROM "Drugs" WHERE "Name" = 'Аспирин' LIMIT 1;
    
    -- Взаимодействие: Варфарин + Аспирин (критическое)
    IF warfarin_id IS NOT NULL AND aspirin_id IS NOT NULL THEN
        INSERT INTO "DrugInteractions" ("Id", "Drug1Id", "Drug2Id", "InteractionType", "SeverityLevel", "Description", "ClinicalSignificance", "Recommendations", "RequiresMonitoring", "CanBeTakenTogetherWithAdjustment", "Source", "CreatedAt")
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
            'FDA, Micromedex',
            CURRENT_TIMESTAMP
        WHERE NOT EXISTS (
            SELECT 1 FROM "DrugInteractions" 
            WHERE ("Drug1Id" = warfarin_id AND "Drug2Id" = aspirin_id) 
               OR ("Drug1Id" = aspirin_id AND "Drug2Id" = warfarin_id)
        );
    END IF;
    
    -- Взаимодействие: Варфарин + Ибупрофен (серьезное)
    IF warfarin_id IS NOT NULL AND ibuprofen_id IS NOT NULL THEN
        INSERT INTO "DrugInteractions" ("Id", "Drug1Id", "Drug2Id", "InteractionType", "SeverityLevel", "Description", "ClinicalSignificance", "Recommendations", "RequiresMonitoring", "CanBeTakenTogetherWithAdjustment", "Source", "CreatedAt")
        SELECT
            gen_random_uuid(),
            warfarin_id,
            ibuprofen_id,
            'drug-drug',
            'Major',
            'Ибупрофен может усилить антикоагулянтный эффект варфарина',
            'Повышает риск кровотечений',
            'Избегать одновременного приема или использовать с осторожностью с частым мониторингом МНО',
            true,
            true,
            'FDA, Micromedex',
            CURRENT_TIMESTAMP
        WHERE NOT EXISTS (
            SELECT 1 FROM "DrugInteractions" 
            WHERE ("Drug1Id" = warfarin_id AND "Drug2Id" = ibuprofen_id) 
               OR ("Drug1Id" = ibuprofen_id AND "Drug2Id" = warfarin_id)
        );
    END IF;
    
    -- Взаимодействие: Эналаприл + Ибупрофен (умеренное)
    IF enalapril_id IS NOT NULL AND ibuprofen_id IS NOT NULL THEN
        INSERT INTO "DrugInteractions" ("Id", "Drug1Id", "Drug2Id", "InteractionType", "SeverityLevel", "Description", "ClinicalSignificance", "Recommendations", "RequiresMonitoring", "CanBeTakenTogetherWithAdjustment", "Source", "CreatedAt")
        SELECT
            gen_random_uuid(),
            enalapril_id,
            ibuprofen_id,
            'drug-drug',
            'Moderate',
            'Ибупрофен может снизить антигипертензивный эффект эналаприла',
            'Может снизить эффективность лечения артериальной гипертензии',
            'Мониторить артериальное давление. Возможно потребуется корректировка дозировки',
            true,
            true,
            'FDA',
            CURRENT_TIMESTAMP
        WHERE NOT EXISTS (
            SELECT 1 FROM "DrugInteractions" 
            WHERE ("Drug1Id" = enalapril_id AND "Drug2Id" = ibuprofen_id) 
               OR ("Drug1Id" = ibuprofen_id AND "Drug2Id" = enalapril_id)
        );
    END IF;
    
    -- Взаимодействие: Ибупрофен + Парацетамол (безопасное)
    IF ibuprofen_id IS NOT NULL AND paracetamol_id IS NOT NULL THEN
        INSERT INTO "DrugInteractions" ("Id", "Drug1Id", "Drug2Id", "InteractionType", "SeverityLevel", "Description", "ClinicalSignificance", "Recommendations", "RequiresMonitoring", "CanBeTakenTogetherWithAdjustment", "Source", "CreatedAt")
        SELECT
            gen_random_uuid(),
            ibuprofen_id,
            paracetamol_id,
            'drug-drug',
            'Minor',
            'Можно принимать вместе для усиления обезболивающего эффекта',
            'Клинически значимого взаимодействия не обнаружено',
            'Можно принимать вместе',
            false,
            true,
            'FDA',
            CURRENT_TIMESTAMP
        WHERE NOT EXISTS (
            SELECT 1 FROM "DrugInteractions" 
            WHERE ("Drug1Id" = ibuprofen_id AND "Drug2Id" = paracetamol_id) 
               OR ("Drug1Id" = paracetamol_id AND "Drug2Id" = ibuprofen_id)
        );
    END IF;
END $$;

SELECT 'Взаимодействий добавлено: ' || COUNT(*) FROM "DrugInteractions";





