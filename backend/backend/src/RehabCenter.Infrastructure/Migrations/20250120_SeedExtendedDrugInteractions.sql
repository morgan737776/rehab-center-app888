-- Миграция: Расширенные взаимодействия между лекарственными препаратами
-- Дата: 2025-01-20
-- Источник: ГРЛС, клинические рекомендации Минздрава РФ
-- Добавляет взаимодействия для всех загруженных препаратов

DO $$
DECLARE
    -- Анальгетики и НПВС
    paracetamol_id UUID;
    ibuprofen_id UUID;
    aspirin_id UUID;
    ketorolac_id UUID;
    naproxen_id UUID;
    meloxicam_id UUID;
    celecoxib_id UUID;
    diclofenac_id UUID;
    nimesulide_id UUID;
    
    -- Антибиотики
    amoxicillin_id UUID;
    ampicillin_id UUID;
    azithromycin_id UUID;
    clarithromycin_id UUID;
    erythromycin_id UUID;
    ceftriaxone_id UUID;
    cefazolin_id UUID;
    cefotaxime_id UUID;
    ciprofloxacin_id UUID;
    levofloxacin_id UUID;
    doxycycline_id UUID;
    gentamicin_id UUID;
    amikacin_id UUID;
    metronidazole_id UUID;
    clindamycin_id UUID;
    vancomycin_id UUID;
    
    -- Сердечно-сосудистые
    amlodipine_id UUID;
    nifedipine_id UUID;
    verapamil_id UUID;
    diltiazem_id UUID;
    enalapril_id UUID;
    lisinopril_id UUID;
    captopril_id UUID;
    ramipril_id UUID;
    perindopril_id UUID;
    losartan_id UUID;
    valsartan_id UUID;
    telmisartan_id UUID;
    metoprolol_id UUID;
    bisoprolol_id UUID;
    atenolol_id UUID;
    propranolol_id UUID;
    atorvastatin_id UUID;
    simvastatin_id UUID;
    rosuvastatin_id UUID;
    pravastatin_id UUID;
    fluvastatin_id UUID;
    nitroglycerin_id UUID;
    isosorbide_mononitrate_id UUID;
    isosorbide_dinitrate_id UUID;
    digoxin_id UUID;
    amiodarone_id UUID;
    propafenone_id UUID;
    flecainide_id UUID;
    sotalol_id UUID;
    warfarin_id UUID;
    clopidogrel_id UUID;
    ticlopidine_id UUID;
    prazosin_id UUID;
    doxazosin_id UUID;
    terazosin_id UUID;
    hydrochlorothiazide_id UUID;
    indapamide_id UUID;
    furosemide_id UUID;
    torasemide_id UUID;
    spironolactone_id UUID;
    eplerenone_id UUID;
    amiloride_id UUID;
    triamterene_id UUID;
    
    -- Противодиабетические
    metformin_id UUID;
    glibenclamide_id UUID;
    
    -- Противосудорожные
    carbamazepine_id UUID;
    
    -- Антидепрессанты
    sertraline_id UUID;
    amitriptyline_id UUID;
    
    -- Желудочно-кишечные
    omeprazole_id UUID;
    ranitidine_id UUID;
    
    -- Антигистаминные
    loratadine_id UUID;
    cetirizine_id UUID;
    
    -- Муколитики
    ambroxol_id UUID;
    
    -- Витамины
    ascorbic_acid_id UUID;
BEGIN
    -- Получаем ID всех препаратов
    SELECT "Id" INTO paracetamol_id FROM "Drugs" WHERE "Name" = 'Парацетамол' LIMIT 1;
    SELECT "Id" INTO ibuprofen_id FROM "Drugs" WHERE "Name" = 'Ибупрофен' LIMIT 1;
    SELECT "Id" INTO aspirin_id FROM "Drugs" WHERE "Name" = 'Аспирин' LIMIT 1;
    SELECT "Id" INTO ketorolac_id FROM "Drugs" WHERE "Name" = 'Кеторолак' LIMIT 1;
    SELECT "Id" INTO naproxen_id FROM "Drugs" WHERE "Name" = 'Напроксен' LIMIT 1;
    SELECT "Id" INTO meloxicam_id FROM "Drugs" WHERE "Name" = 'Мелоксикам' LIMIT 1;
    SELECT "Id" INTO celecoxib_id FROM "Drugs" WHERE "Name" = 'Целекоксиб' LIMIT 1;
    SELECT "Id" INTO diclofenac_id FROM "Drugs" WHERE "Name" = 'Диклофенак' LIMIT 1;
    SELECT "Id" INTO nimesulide_id FROM "Drugs" WHERE "Name" = 'Нимесулид' LIMIT 1;
    
    SELECT "Id" INTO amoxicillin_id FROM "Drugs" WHERE "Name" = 'Амоксициллин' LIMIT 1;
    SELECT "Id" INTO ampicillin_id FROM "Drugs" WHERE "Name" = 'Ампициллин' LIMIT 1;
    SELECT "Id" INTO azithromycin_id FROM "Drugs" WHERE "Name" = 'Азитромицин' LIMIT 1;
    SELECT "Id" INTO clarithromycin_id FROM "Drugs" WHERE "Name" = 'Кларитромицин' LIMIT 1;
    SELECT "Id" INTO erythromycin_id FROM "Drugs" WHERE "Name" = 'Эритромицин' LIMIT 1;
    SELECT "Id" INTO ceftriaxone_id FROM "Drugs" WHERE "Name" = 'Цефтриаксон' LIMIT 1;
    SELECT "Id" INTO cefazolin_id FROM "Drugs" WHERE "Name" = 'Цефазолин' LIMIT 1;
    SELECT "Id" INTO cefotaxime_id FROM "Drugs" WHERE "Name" = 'Цефотаксим' LIMIT 1;
    SELECT "Id" INTO ciprofloxacin_id FROM "Drugs" WHERE "Name" = 'Ципрофлоксацин' LIMIT 1;
    SELECT "Id" INTO levofloxacin_id FROM "Drugs" WHERE "Name" = 'Левофлоксацин' LIMIT 1;
    SELECT "Id" INTO doxycycline_id FROM "Drugs" WHERE "Name" = 'Доксициклин' LIMIT 1;
    SELECT "Id" INTO gentamicin_id FROM "Drugs" WHERE "Name" = 'Гентамицин' LIMIT 1;
    SELECT "Id" INTO amikacin_id FROM "Drugs" WHERE "Name" = 'Амикацин' LIMIT 1;
    SELECT "Id" INTO metronidazole_id FROM "Drugs" WHERE "Name" = 'Метронидазол' LIMIT 1;
    SELECT "Id" INTO clindamycin_id FROM "Drugs" WHERE "Name" = 'Клиндамицин' LIMIT 1;
    SELECT "Id" INTO vancomycin_id FROM "Drugs" WHERE "Name" = 'Ванкомицин' LIMIT 1;
    
    SELECT "Id" INTO amlodipine_id FROM "Drugs" WHERE "Name" = 'Амлодипин' LIMIT 1;
    SELECT "Id" INTO nifedipine_id FROM "Drugs" WHERE "Name" = 'Нифедипин' LIMIT 1;
    SELECT "Id" INTO verapamil_id FROM "Drugs" WHERE "Name" = 'Верапамил' LIMIT 1;
    SELECT "Id" INTO diltiazem_id FROM "Drugs" WHERE "Name" = 'Дилтиазем' LIMIT 1;
    SELECT "Id" INTO enalapril_id FROM "Drugs" WHERE "Name" = 'Эналаприл' LIMIT 1;
    SELECT "Id" INTO lisinopril_id FROM "Drugs" WHERE "Name" = 'Лизиноприл' LIMIT 1;
    SELECT "Id" INTO captopril_id FROM "Drugs" WHERE "Name" = 'Каптоприл' LIMIT 1;
    SELECT "Id" INTO ramipril_id FROM "Drugs" WHERE "Name" = 'Рамиприл' LIMIT 1;
    SELECT "Id" INTO perindopril_id FROM "Drugs" WHERE "Name" = 'Периндоприл' LIMIT 1;
    SELECT "Id" INTO losartan_id FROM "Drugs" WHERE "Name" = 'Лозартан' LIMIT 1;
    SELECT "Id" INTO valsartan_id FROM "Drugs" WHERE "Name" = 'Валсартан' LIMIT 1;
    SELECT "Id" INTO telmisartan_id FROM "Drugs" WHERE "Name" = 'Телмисартан' LIMIT 1;
    SELECT "Id" INTO metoprolol_id FROM "Drugs" WHERE "Name" = 'Метопролол' LIMIT 1;
    SELECT "Id" INTO bisoprolol_id FROM "Drugs" WHERE "Name" = 'Бисопролол' LIMIT 1;
    SELECT "Id" INTO atenolol_id FROM "Drugs" WHERE "Name" = 'Атенолол' LIMIT 1;
    SELECT "Id" INTO propranolol_id FROM "Drugs" WHERE "Name" = 'Пропранолол' LIMIT 1;
    SELECT "Id" INTO atorvastatin_id FROM "Drugs" WHERE "Name" = 'Аторвастатин' LIMIT 1;
    SELECT "Id" INTO simvastatin_id FROM "Drugs" WHERE "Name" = 'Симвастатин' LIMIT 1;
    SELECT "Id" INTO rosuvastatin_id FROM "Drugs" WHERE "Name" = 'Розувастатин' LIMIT 1;
    SELECT "Id" INTO pravastatin_id FROM "Drugs" WHERE "Name" = 'Правастатин' LIMIT 1;
    SELECT "Id" INTO fluvastatin_id FROM "Drugs" WHERE "Name" = 'Флувастатин' LIMIT 1;
    SELECT "Id" INTO nitroglycerin_id FROM "Drugs" WHERE "Name" = 'Нитроглицерин' LIMIT 1;
    SELECT "Id" INTO isosorbide_mononitrate_id FROM "Drugs" WHERE "Name" = 'Изосорбида мононитрат' LIMIT 1;
    SELECT "Id" INTO isosorbide_dinitrate_id FROM "Drugs" WHERE "Name" = 'Изосорбида динитрат' LIMIT 1;
    SELECT "Id" INTO digoxin_id FROM "Drugs" WHERE "Name" = 'Дигоксин' LIMIT 1;
    SELECT "Id" INTO amiodarone_id FROM "Drugs" WHERE "Name" = 'Амиодарон' LIMIT 1;
    SELECT "Id" INTO propafenone_id FROM "Drugs" WHERE "Name" = 'Пропафенон' LIMIT 1;
    SELECT "Id" INTO flecainide_id FROM "Drugs" WHERE "Name" = 'Флекаинид' LIMIT 1;
    SELECT "Id" INTO sotalol_id FROM "Drugs" WHERE "Name" = 'Соталол' LIMIT 1;
    SELECT "Id" INTO warfarin_id FROM "Drugs" WHERE "Name" = 'Варфарин' LIMIT 1;
    SELECT "Id" INTO clopidogrel_id FROM "Drugs" WHERE "Name" = 'Клопидогрел' LIMIT 1;
    SELECT "Id" INTO ticlopidine_id FROM "Drugs" WHERE "Name" = 'Тиклопидин' LIMIT 1;
    SELECT "Id" INTO prazosin_id FROM "Drugs" WHERE "Name" = 'Празозин' LIMIT 1;
    SELECT "Id" INTO doxazosin_id FROM "Drugs" WHERE "Name" = 'Доксазозин' LIMIT 1;
    SELECT "Id" INTO terazosin_id FROM "Drugs" WHERE "Name" = 'Теразозин' LIMIT 1;
    SELECT "Id" INTO hydrochlorothiazide_id FROM "Drugs" WHERE "Name" = 'Гидрохлоротиазид' LIMIT 1;
    SELECT "Id" INTO indapamide_id FROM "Drugs" WHERE "Name" = 'Индапамид' LIMIT 1;
    SELECT "Id" INTO furosemide_id FROM "Drugs" WHERE "Name" = 'Фуросемид' LIMIT 1;
    SELECT "Id" INTO torasemide_id FROM "Drugs" WHERE "Name" = 'Торасемид' LIMIT 1;
    SELECT "Id" INTO spironolactone_id FROM "Drugs" WHERE "Name" = 'Спиронолактон' LIMIT 1;
    SELECT "Id" INTO eplerenone_id FROM "Drugs" WHERE "Name" = 'Эплеренон' LIMIT 1;
    SELECT "Id" INTO amiloride_id FROM "Drugs" WHERE "Name" = 'Амилорид' LIMIT 1;
    SELECT "Id" INTO triamterene_id FROM "Drugs" WHERE "Name" = 'Триамтерен' LIMIT 1;
    
    SELECT "Id" INTO metformin_id FROM "Drugs" WHERE "Name" = 'Метформин' LIMIT 1;
    SELECT "Id" INTO glibenclamide_id FROM "Drugs" WHERE "Name" = 'Глибенкламид' LIMIT 1;
    
    SELECT "Id" INTO carbamazepine_id FROM "Drugs" WHERE "Name" = 'Карбамазепин' LIMIT 1;
    
    SELECT "Id" INTO sertraline_id FROM "Drugs" WHERE "Name" = 'Сертралин' LIMIT 1;
    SELECT "Id" INTO amitriptyline_id FROM "Drugs" WHERE "Name" = 'Амитриптилин' LIMIT 1;
    
    SELECT "Id" INTO omeprazole_id FROM "Drugs" WHERE "Name" = 'Омепразол' LIMIT 1;
    SELECT "Id" INTO ranitidine_id FROM "Drugs" WHERE "Name" = 'Ранитидин' LIMIT 1;
    
    SELECT "Id" INTO loratadine_id FROM "Drugs" WHERE "Name" = 'Лоратадин' LIMIT 1;
    SELECT "Id" INTO cetirizine_id FROM "Drugs" WHERE "Name" = 'Цетиризин' LIMIT 1;
    
    SELECT "Id" INTO ambroxol_id FROM "Drugs" WHERE "Name" = 'Амброксол' LIMIT 1;
    
    SELECT "Id" INTO ascorbic_acid_id FROM "Drugs" WHERE "Name" = 'Аскорбиновая кислота' LIMIT 1;

    -- ============================================
    -- РАСШИРЕННЫЕ ВЗАИМОДЕЙСТВИЯ
    -- ============================================

    -- НПВС + Варфарин (Major - все НПВС увеличивают риск кровотечений)
    IF warfarin_id IS NOT NULL THEN
        IF ibuprofen_id IS NOT NULL THEN
            INSERT INTO "DrugInteractions" ("Id", "Drug1Id", "Drug2Id", "InteractionType", "SeverityLevel", "Description", "ClinicalSignificance", "Recommendations", "RequiresMonitoring", "CanBeTakenTogetherWithAdjustment", "Source", "LastUpdated", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
            VALUES (gen_random_uuid(), warfarin_id, ibuprofen_id, 'drug-drug', 'Major',
                    'Ибупрофен увеличивает риск кровотечений при одновременном приеме с варфарином. НПВС могут вызывать желудочно-кишечные кровотечения.',
                    'Повышенный риск кровотечений, особенно желудочно-кишечных.',
                    'Избегать одновременного приема. Если необходимо, использовать с осторожностью под контролем МНО. Рассмотреть альтернативные обезболивающие препараты (парацетамол).',
                    true, true, 'ГРЛС, Минздрав РФ', CURRENT_TIMESTAMP, CURRENT_TIMESTAMP, NULL, false, NULL)
            ON CONFLICT DO NOTHING;
        END IF;
        
        IF diclofenac_id IS NOT NULL THEN
            INSERT INTO "DrugInteractions" ("Id", "Drug1Id", "Drug2Id", "InteractionType", "SeverityLevel", "Description", "ClinicalSignificance", "Recommendations", "RequiresMonitoring", "CanBeTakenTogetherWithAdjustment", "Source", "LastUpdated", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
            VALUES (gen_random_uuid(), warfarin_id, diclofenac_id, 'drug-drug', 'Major',
                    'Диклофенак увеличивает риск кровотечений при одновременном приеме с варфарином.',
                    'Повышенный риск кровотечений.',
                    'Избегать одновременного приема. Если необходимо, использовать с осторожностью под контролем МНО.',
                    true, true, 'ГРЛС, Минздрав РФ', CURRENT_TIMESTAMP, CURRENT_TIMESTAMP, NULL, false, NULL)
            ON CONFLICT DO NOTHING;
        END IF;
        
        IF naproxen_id IS NOT NULL THEN
            INSERT INTO "DrugInteractions" ("Id", "Drug1Id", "Drug2Id", "InteractionType", "SeverityLevel", "Description", "ClinicalSignificance", "Recommendations", "RequiresMonitoring", "CanBeTakenTogetherWithAdjustment", "Source", "LastUpdated", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
            VALUES (gen_random_uuid(), warfarin_id, naproxen_id, 'drug-drug', 'Major',
                    'Напроксен увеличивает риск кровотечений при одновременном приеме с варфарином.',
                    'Повышенный риск кровотечений.',
                    'Избегать одновременного приема. Если необходимо, использовать с осторожностью под контролем МНО.',
                    true, true, 'ГРЛС, Минздрав РФ', CURRENT_TIMESTAMP, CURRENT_TIMESTAMP, NULL, false, NULL)
            ON CONFLICT DO NOTHING;
        END IF;
        
        IF meloxicam_id IS NOT NULL THEN
            INSERT INTO "DrugInteractions" ("Id", "Drug1Id", "Drug2Id", "InteractionType", "SeverityLevel", "Description", "ClinicalSignificance", "Recommendations", "RequiresMonitoring", "CanBeTakenTogetherWithAdjustment", "Source", "LastUpdated", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
            VALUES (gen_random_uuid(), warfarin_id, meloxicam_id, 'drug-drug', 'Major',
                    'Мелоксикам увеличивает риск кровотечений при одновременном приеме с варфарином.',
                    'Повышенный риск кровотечений.',
                    'Избегать одновременного приема. Если необходимо, использовать с осторожностью под контролем МНО.',
                    true, true, 'ГРЛС, Минздрав РФ', CURRENT_TIMESTAMP, CURRENT_TIMESTAMP, NULL, false, NULL)
            ON CONFLICT DO NOTHING;
        END IF;
        
        IF celecoxib_id IS NOT NULL THEN
            INSERT INTO "DrugInteractions" ("Id", "Drug1Id", "Drug2Id", "InteractionType", "SeverityLevel", "Description", "ClinicalSignificance", "Recommendations", "RequiresMonitoring", "CanBeTakenTogetherWithAdjustment", "Source", "LastUpdated", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
            VALUES (gen_random_uuid(), warfarin_id, celecoxib_id, 'drug-drug', 'Moderate',
                    'Целекоксиб может увеличивать риск кровотечений при одновременном приеме с варфарином.',
                    'Возможное усиление антикоагулянтного эффекта.',
                    'Контролировать МНО при начале терапии целекоксибом. При необходимости скорректировать дозу варфарина.',
                    true, true, 'ГРЛС, Минздрав РФ', CURRENT_TIMESTAMP, CURRENT_TIMESTAMP, NULL, false, NULL)
            ON CONFLICT DO NOTHING;
        END IF;
    END IF;

    -- Антибиотики + Варфарин (Moderate - многие антибиотики влияют на МНО)
    IF warfarin_id IS NOT NULL THEN
        IF clarithromycin_id IS NOT NULL THEN
            INSERT INTO "DrugInteractions" ("Id", "Drug1Id", "Drug2Id", "InteractionType", "SeverityLevel", "Description", "ClinicalSignificance", "Recommendations", "RequiresMonitoring", "CanBeTakenTogetherWithAdjustment", "Source", "LastUpdated", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
            VALUES (gen_random_uuid(), warfarin_id, clarithromycin_id, 'drug-drug', 'Moderate',
                    'Кларитромицин может усиливать антикоагулянтный эффект варфарина, повышая МНО.',
                    'Возможное усиление антикоагулянтного эффекта.',
                    'Контролировать МНО при начале и окончании терапии кларитромицином. При необходимости скорректировать дозу варфарина.',
                    true, true, 'ГРЛС, клинические рекомендации', CURRENT_TIMESTAMP, CURRENT_TIMESTAMP, NULL, false, NULL)
            ON CONFLICT DO NOTHING;
        END IF;
        
        IF erythromycin_id IS NOT NULL THEN
            INSERT INTO "DrugInteractions" ("Id", "Drug1Id", "Drug2Id", "InteractionType", "SeverityLevel", "Description", "ClinicalSignificance", "Recommendations", "RequiresMonitoring", "CanBeTakenTogetherWithAdjustment", "Source", "LastUpdated", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
            VALUES (gen_random_uuid(), warfarin_id, erythromycin_id, 'drug-drug', 'Moderate',
                    'Эритромицин может усиливать антикоагулянтный эффект варфарина, повышая МНО.',
                    'Возможное усиление антикоагулянтного эффекта.',
                    'Контролировать МНО при начале и окончании терапии эритромицином. При необходимости скорректировать дозу варфарина.',
                    true, true, 'ГРЛС, клинические рекомендации', CURRENT_TIMESTAMP, CURRENT_TIMESTAMP, NULL, false, NULL)
            ON CONFLICT DO NOTHING;
        END IF;
        
        IF ciprofloxacin_id IS NOT NULL THEN
            INSERT INTO "DrugInteractions" ("Id", "Drug1Id", "Drug2Id", "InteractionType", "SeverityLevel", "Description", "ClinicalSignificance", "Recommendations", "RequiresMonitoring", "CanBeTakenTogetherWithAdjustment", "Source", "LastUpdated", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
            VALUES (gen_random_uuid(), warfarin_id, ciprofloxacin_id, 'drug-drug', 'Moderate',
                    'Ципрофлоксацин может усиливать антикоагулянтный эффект варфарина, повышая МНО.',
                    'Возможное усиление антикоагулянтного эффекта.',
                    'Контролировать МНО при начале и окончании терапии ципрофлоксацином. При необходимости скорректировать дозу варфарина.',
                    true, true, 'ГРЛС, клинические рекомендации', CURRENT_TIMESTAMP, CURRENT_TIMESTAMP, NULL, false, NULL)
            ON CONFLICT DO NOTHING;
        END IF;
        
        IF levofloxacin_id IS NOT NULL THEN
            INSERT INTO "DrugInteractions" ("Id", "Drug1Id", "Drug2Id", "InteractionType", "SeverityLevel", "Description", "ClinicalSignificance", "Recommendations", "RequiresMonitoring", "CanBeTakenTogetherWithAdjustment", "Source", "LastUpdated", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
            VALUES (gen_random_uuid(), warfarin_id, levofloxacin_id, 'drug-drug', 'Moderate',
                    'Левофлоксацин может усиливать антикоагулянтный эффект варфарина, повышая МНО.',
                    'Возможное усиление антикоагулянтного эффекта.',
                    'Контролировать МНО при начале и окончании терапии левофлоксацином. При необходимости скорректировать дозу варфарина.',
                    true, true, 'ГРЛС, клинические рекомендации', CURRENT_TIMESTAMP, CURRENT_TIMESTAMP, NULL, false, NULL)
            ON CONFLICT DO NOTHING;
        END IF;
        
        IF metronidazole_id IS NOT NULL THEN
            INSERT INTO "DrugInteractions" ("Id", "Drug1Id", "Drug2Id", "InteractionType", "SeverityLevel", "Description", "ClinicalSignificance", "Recommendations", "RequiresMonitoring", "CanBeTakenTogetherWithAdjustment", "Source", "LastUpdated", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
            VALUES (gen_random_uuid(), warfarin_id, metronidazole_id, 'drug-drug', 'Major',
                    'Метронидазол значительно усиливает антикоагулянтный эффект варфарина, повышая МНО и риск кровотечений.',
                    'Значительное усиление антикоагулянтного эффекта.',
                    'Контролировать МНО при начале и окончании терапии метронидазолом. Снизить дозу варфарина при необходимости.',
                    true, true, 'ГРЛС, клинические рекомендации', CURRENT_TIMESTAMP, CURRENT_TIMESTAMP, NULL, false, NULL)
            ON CONFLICT DO NOTHING;
        END IF;
    END IF;

    -- Статины + другие препараты
    IF atorvastatin_id IS NOT NULL AND clarithromycin_id IS NOT NULL THEN
        INSERT INTO "DrugInteractions" ("Id", "Drug1Id", "Drug2Id", "InteractionType", "SeverityLevel", "Description", "ClinicalSignificance", "Recommendations", "RequiresMonitoring", "CanBeTakenTogetherWithAdjustment", "Source", "LastUpdated", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
        VALUES (gen_random_uuid(), atorvastatin_id, clarithromycin_id, 'drug-drug', 'Major',
                'Кларитромицин значительно повышает концентрацию аторвастатина в крови, увеличивая риск миопатии и рабдомиолиза.',
                'Повышенный риск миопатии и рабдомиолиза.',
                'Избегать одновременного приема. Если необходимо, использовать с осторожностью, снизив дозу аторвастатина. Мониторинг КФК и симптомов миопатии.',
                true, false, 'ГРЛС, клинические рекомендации', CURRENT_TIMESTAMP, CURRENT_TIMESTAMP, NULL, false, NULL)
        ON CONFLICT DO NOTHING;
    END IF;

    IF simvastatin_id IS NOT NULL AND clarithromycin_id IS NOT NULL THEN
        INSERT INTO "DrugInteractions" ("Id", "Drug1Id", "Drug2Id", "InteractionType", "SeverityLevel", "Description", "ClinicalSignificance", "Recommendations", "RequiresMonitoring", "CanBeTakenTogetherWithAdjustment", "Source", "LastUpdated", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
        VALUES (gen_random_uuid(), simvastatin_id, clarithromycin_id, 'drug-drug', 'Major',
                'Кларитромицин значительно повышает концентрацию симвастатина в крови, увеличивая риск миопатии и рабдомиолиза.',
                'Повышенный риск миопатии и рабдомиолиза.',
                'Избегать одновременного приема. Если необходимо, использовать с осторожностью, снизив дозу симвастатина. Мониторинг КФК и симптомов миопатии.',
                true, false, 'ГРЛС, клинические рекомендации', CURRENT_TIMESTAMP, CURRENT_TIMESTAMP, NULL, false, NULL)
        ON CONFLICT DO NOTHING;
    END IF;

    -- Дигоксин + другие препараты
    IF digoxin_id IS NOT NULL AND verapamil_id IS NOT NULL THEN
        INSERT INTO "DrugInteractions" ("Id", "Drug1Id", "Drug2Id", "InteractionType", "SeverityLevel", "Description", "ClinicalSignificance", "Recommendations", "RequiresMonitoring", "CanBeTakenTogetherWithAdjustment", "Source", "LastUpdated", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
        VALUES (gen_random_uuid(), digoxin_id, verapamil_id, 'drug-drug', 'Moderate',
                'Верапамил повышает концентрацию дигоксина в крови, увеличивая риск токсичности.',
                'Повышенный риск токсичности дигоксина.',
                'Контролировать концентрацию дигоксина в крови. При необходимости снизить дозу дигоксина.',
                true, true, 'ГРЛС, клинические рекомендации', CURRENT_TIMESTAMP, CURRENT_TIMESTAMP, NULL, false, NULL)
        ON CONFLICT DO NOTHING;
    END IF;

    IF digoxin_id IS NOT NULL AND amiodarone_id IS NOT NULL THEN
        INSERT INTO "DrugInteractions" ("Id", "Drug1Id", "Drug2Id", "InteractionType", "SeverityLevel", "Description", "ClinicalSignificance", "Recommendations", "RequiresMonitoring", "CanBeTakenTogetherWithAdjustment", "Source", "LastUpdated", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
        VALUES (gen_random_uuid(), digoxin_id, amiodarone_id, 'drug-drug', 'Major',
                'Амиодарон значительно повышает концентрацию дигоксина в крови, увеличивая риск токсичности.',
                'Значительное повышение концентрации дигоксина, риск токсичности.',
                'Снизить дозу дигоксина на 50% при начале терапии амиодароном. Регулярно контролировать концентрацию дигоксина в крови.',
                true, true, 'ГРЛС, клинические рекомендации', CURRENT_TIMESTAMP, CURRENT_TIMESTAMP, NULL, false, NULL)
        ON CONFLICT DO NOTHING;
    END IF;

    IF digoxin_id IS NOT NULL AND furosemide_id IS NOT NULL THEN
        INSERT INTO "DrugInteractions" ("Id", "Drug1Id", "Drug2Id", "InteractionType", "SeverityLevel", "Description", "ClinicalSignificance", "Recommendations", "RequiresMonitoring", "CanBeTakenTogetherWithAdjustment", "Source", "LastUpdated", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
        VALUES (gen_random_uuid(), digoxin_id, furosemide_id, 'drug-drug', 'Moderate',
                'Фуросемид вызывает гипокалиемию, что увеличивает риск токсичности дигоксина.',
                'Повышенный риск токсичности дигоксина при гипокалиемии.',
                'Контролировать уровень калия в крови. При необходимости назначить препараты калия.',
                true, true, 'ГРЛС, клинические рекомендации', CURRENT_TIMESTAMP, CURRENT_TIMESTAMP, NULL, false, NULL)
        ON CONFLICT DO NOTHING;
    END IF;

    -- Ингибиторы АПФ + калийсберегающие диуретики
    IF enalapril_id IS NOT NULL AND spironolactone_id IS NOT NULL THEN
        INSERT INTO "DrugInteractions" ("Id", "Drug1Id", "Drug2Id", "InteractionType", "SeverityLevel", "Description", "ClinicalSignificance", "Recommendations", "RequiresMonitoring", "CanBeTakenTogetherWithAdjustment", "Source", "LastUpdated", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
        VALUES (gen_random_uuid(), enalapril_id, spironolactone_id, 'drug-drug', 'Moderate',
                'Комбинация ингибитора АПФ и калийсберегающего диуретика может привести к гиперкалиемии.',
                'Риск гиперкалиемии.',
                'Регулярно контролировать уровень калия в крови. Комбинация допустима при контроле калия.',
                true, true, 'ГРЛС, клинические рекомендации', CURRENT_TIMESTAMP, CURRENT_TIMESTAMP, NULL, false, NULL)
        ON CONFLICT DO NOTHING;
    END IF;

    IF lisinopril_id IS NOT NULL AND spironolactone_id IS NOT NULL THEN
        INSERT INTO "DrugInteractions" ("Id", "Drug1Id", "Drug2Id", "InteractionType", "SeverityLevel", "Description", "ClinicalSignificance", "Recommendations", "RequiresMonitoring", "CanBeTakenTogetherWithAdjustment", "Source", "LastUpdated", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
        VALUES (gen_random_uuid(), lisinopril_id, spironolactone_id, 'drug-drug', 'Moderate',
                'Комбинация ингибитора АПФ и калийсберегающего диуретика может привести к гиперкалиемии.',
                'Риск гиперкалиемии.',
                'Регулярно контролировать уровень калия в крови. Комбинация допустима при контроле калия.',
                true, true, 'ГРЛС, клинические рекомендации', CURRENT_TIMESTAMP, CURRENT_TIMESTAMP, NULL, false, NULL)
        ON CONFLICT DO NOTHING;
    END IF;

    -- Бета-адреноблокаторы + верапамил/дилтиазем
    IF metoprolol_id IS NOT NULL AND verapamil_id IS NOT NULL THEN
        INSERT INTO "DrugInteractions" ("Id", "Drug1Id", "Drug2Id", "InteractionType", "SeverityLevel", "Description", "ClinicalSignificance", "Recommendations", "RequiresMonitoring", "CanBeTakenTogetherWithAdjustment", "Source", "LastUpdated", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
        VALUES (gen_random_uuid(), metoprolol_id, verapamil_id, 'drug-drug', 'Major',
                'Комбинация бета-адреноблокатора и верапамила может привести к выраженной брадикардии, AV-блокаде и сердечной недостаточности.',
                'Риск выраженной брадикардии, AV-блокады, сердечной недостаточности.',
                'Избегать одновременного приема. Если необходимо, использовать с крайней осторожностью, начиная с низких доз. Мониторинг ЭКГ и функции сердца.',
                true, false, 'ГРЛС, клинические рекомендации', CURRENT_TIMESTAMP, CURRENT_TIMESTAMP, NULL, false, NULL)
        ON CONFLICT DO NOTHING;
    END IF;

    IF bisoprolol_id IS NOT NULL AND verapamil_id IS NOT NULL THEN
        INSERT INTO "DrugInteractions" ("Id", "Drug1Id", "Drug2Id", "InteractionType", "SeverityLevel", "Description", "ClinicalSignificance", "Recommendations", "RequiresMonitoring", "CanBeTakenTogetherWithAdjustment", "Source", "LastUpdated", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
        VALUES (gen_random_uuid(), bisoprolol_id, verapamil_id, 'drug-drug', 'Major',
                'Комбинация бета-адреноблокатора и верапамила может привести к выраженной брадикардии, AV-блокаде и сердечной недостаточности.',
                'Риск выраженной брадикардии, AV-блокады, сердечной недостаточности.',
                'Избегать одновременного приема. Если необходимо, использовать с крайней осторожностью, начиная с низких доз. Мониторинг ЭКГ и функции сердца.',
                true, false, 'ГРЛС, клинические рекомендации', CURRENT_TIMESTAMP, CURRENT_TIMESTAMP, NULL, false, NULL)
        ON CONFLICT DO NOTHING;
    END IF;

    -- Метформин + другие препараты
    IF metformin_id IS NOT NULL AND furosemide_id IS NOT NULL THEN
        INSERT INTO "DrugInteractions" ("Id", "Drug1Id", "Drug2Id", "InteractionType", "SeverityLevel", "Description", "ClinicalSignificance", "Recommendations", "RequiresMonitoring", "CanBeTakenTogetherWithAdjustment", "Source", "LastUpdated", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
        VALUES (gen_random_uuid(), metformin_id, furosemide_id, 'drug-drug', 'Moderate',
                'Фуросемид может ухудшать функцию почек, что увеличивает риск лактоацидоза при приеме метформина.',
                'Повышенный риск лактоацидоза.',
                'Контролировать функцию почек. При ухудшении функции почек временно отменить метформин.',
                true, true, 'ГРЛС, клинические рекомендации', CURRENT_TIMESTAMP, CURRENT_TIMESTAMP, NULL, false, NULL)
        ON CONFLICT DO NOTHING;
    END IF;

    -- Карбамазепин + другие препараты
    IF carbamazepine_id IS NOT NULL AND clarithromycin_id IS NOT NULL THEN
        INSERT INTO "DrugInteractions" ("Id", "Drug1Id", "Drug2Id", "InteractionType", "SeverityLevel", "Description", "ClinicalSignificance", "Recommendations", "RequiresMonitoring", "CanBeTakenTogetherWithAdjustment", "Source", "LastUpdated", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
        VALUES (gen_random_uuid(), carbamazepine_id, clarithromycin_id, 'drug-drug', 'Major',
                'Кларитромицин значительно повышает концентрацию карбамазепина в крови, увеличивая риск токсичности.',
                'Значительное повышение концентрации карбамазепина, риск токсичности.',
                'Избегать одновременного приема. Если необходимо, снизить дозу карбамазепина и контролировать его концентрацию в крови.',
                true, false, 'ГРЛС, клинические рекомендации', CURRENT_TIMESTAMP, CURRENT_TIMESTAMP, NULL, false, NULL)
        ON CONFLICT DO NOTHING;
    END IF;

    IF carbamazepine_id IS NOT NULL AND erythromycin_id IS NOT NULL THEN
        INSERT INTO "DrugInteractions" ("Id", "Drug1Id", "Drug2Id", "InteractionType", "SeverityLevel", "Description", "ClinicalSignificance", "Recommendations", "RequiresMonitoring", "CanBeTakenTogetherWithAdjustment", "Source", "LastUpdated", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
        VALUES (gen_random_uuid(), carbamazepine_id, erythromycin_id, 'drug-drug', 'Major',
                'Эритромицин значительно повышает концентрацию карбамазепина в крови, увеличивая риск токсичности.',
                'Значительное повышение концентрации карбамазепина, риск токсичности.',
                'Избегать одновременного приема. Если необходимо, снизить дозу карбамазепина и контролировать его концентрацию в крови.',
                true, false, 'ГРЛС, клинические рекомендации', CURRENT_TIMESTAMP, CURRENT_TIMESTAMP, NULL, false, NULL)
        ON CONFLICT DO NOTHING;
    END IF;

    -- Амиодарон + другие препараты
    IF amiodarone_id IS NOT NULL AND warfarin_id IS NOT NULL THEN
        INSERT INTO "DrugInteractions" ("Id", "Drug1Id", "Drug2Id", "InteractionType", "SeverityLevel", "Description", "ClinicalSignificance", "Recommendations", "RequiresMonitoring", "CanBeTakenTogetherWithAdjustment", "Source", "LastUpdated", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
        VALUES (gen_random_uuid(), amiodarone_id, warfarin_id, 'drug-drug', 'Major',
                'Амиодарон значительно усиливает антикоагулянтный эффект варфарина, повышая МНО и риск кровотечений.',
                'Значительное усиление антикоагулянтного эффекта.',
                'Снизить дозу варфарина на 30-50% при начале терапии амиодароном. Регулярно контролировать МНО.',
                true, true, 'ГРЛС, клинические рекомендации', CURRENT_TIMESTAMP, CURRENT_TIMESTAMP, NULL, false, NULL)
        ON CONFLICT DO NOTHING;
    END IF;

    IF amiodarone_id IS NOT NULL AND digoxin_id IS NOT NULL THEN
        INSERT INTO "DrugInteractions" ("Id", "Drug1Id", "Drug2Id", "InteractionType", "SeverityLevel", "Description", "ClinicalSignificance", "Recommendations", "RequiresMonitoring", "CanBeTakenTogetherWithAdjustment", "Source", "LastUpdated", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
        VALUES (gen_random_uuid(), amiodarone_id, digoxin_id, 'drug-drug', 'Major',
                'Амиодарон значительно повышает концентрацию дигоксина в крови, увеличивая риск токсичности.',
                'Значительное повышение концентрации дигоксина, риск токсичности.',
                'Снизить дозу дигоксина на 50% при начале терапии амиодароном. Регулярно контролировать концентрацию дигоксина в крови.',
                true, true, 'ГРЛС, клинические рекомендации', CURRENT_TIMESTAMP, CURRENT_TIMESTAMP, NULL, false, NULL)
        ON CONFLICT DO NOTHING;
    END IF;

    -- НПВС + ингибиторы АПФ
    IF enalapril_id IS NOT NULL AND diclofenac_id IS NOT NULL THEN
        INSERT INTO "DrugInteractions" ("Id", "Drug1Id", "Drug2Id", "InteractionType", "SeverityLevel", "Description", "ClinicalSignificance", "Recommendations", "RequiresMonitoring", "CanBeTakenTogetherWithAdjustment", "Source", "LastUpdated", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
        VALUES (gen_random_uuid(), enalapril_id, diclofenac_id, 'drug-drug', 'Moderate',
                'НПВС могут снижать гипотензивный эффект ингибиторов АПФ и увеличивать риск нарушения функции почек.',
                'Снижение гипотензивного эффекта, риск нарушения функции почек.',
                'Контролировать артериальное давление и функцию почек. При необходимости увеличить дозу ингибитора АПФ.',
                true, true, 'ГРЛС, клинические рекомендации', CURRENT_TIMESTAMP, CURRENT_TIMESTAMP, NULL, false, NULL)
        ON CONFLICT DO NOTHING;
    END IF;

    IF lisinopril_id IS NOT NULL AND ibuprofen_id IS NOT NULL THEN
        INSERT INTO "DrugInteractions" ("Id", "Drug1Id", "Drug2Id", "InteractionType", "SeverityLevel", "Description", "ClinicalSignificance", "Recommendations", "RequiresMonitoring", "CanBeTakenTogetherWithAdjustment", "Source", "LastUpdated", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
        VALUES (gen_random_uuid(), lisinopril_id, ibuprofen_id, 'drug-drug', 'Moderate',
                'НПВС могут снижать гипотензивный эффект ингибиторов АПФ и увеличивать риск нарушения функции почек.',
                'Снижение гипотензивного эффекта, риск нарушения функции почек.',
                'Контролировать артериальное давление и функцию почек. При необходимости увеличить дозу ингибитора АПФ.',
                true, true, 'ГРЛС, клинические рекомендации', CURRENT_TIMESTAMP, CURRENT_TIMESTAMP, NULL, false, NULL)
        ON CONFLICT DO NOTHING;
    END IF;

    -- НПВС + диуретики
    IF furosemide_id IS NOT NULL AND ibuprofen_id IS NOT NULL THEN
        INSERT INTO "DrugInteractions" ("Id", "Drug1Id", "Drug2Id", "InteractionType", "SeverityLevel", "Description", "ClinicalSignificance", "Recommendations", "RequiresMonitoring", "CanBeTakenTogetherWithAdjustment", "Source", "LastUpdated", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
        VALUES (gen_random_uuid(), furosemide_id, ibuprofen_id, 'drug-drug', 'Moderate',
                'НПВС могут снижать диуретический эффект фуросемида и увеличивать риск нарушения функции почек.',
                'Снижение диуретического эффекта, риск нарушения функции почек.',
                'Контролировать функцию почек и эффективность диуретической терапии. При необходимости увеличить дозу фуросемида.',
                true, true, 'ГРЛС, клинические рекомендации', CURRENT_TIMESTAMP, CURRENT_TIMESTAMP, NULL, false, NULL)
        ON CONFLICT DO NOTHING;
    END IF;

    IF hydrochlorothiazide_id IS NOT NULL AND diclofenac_id IS NOT NULL THEN
        INSERT INTO "DrugInteractions" ("Id", "Drug1Id", "Drug2Id", "InteractionType", "SeverityLevel", "Description", "ClinicalSignificance", "Recommendations", "RequiresMonitoring", "CanBeTakenTogetherWithAdjustment", "Source", "LastUpdated", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
        VALUES (gen_random_uuid(), hydrochlorothiazide_id, diclofenac_id, 'drug-drug', 'Moderate',
                'НПВС могут снижать диуретический эффект тиазидных диуретиков и увеличивать риск нарушения функции почек.',
                'Снижение диуретического эффекта, риск нарушения функции почек.',
                'Контролировать функцию почек и эффективность диуретической терапии.',
                true, true, 'ГРЛС, клинические рекомендации', CURRENT_TIMESTAMP, CURRENT_TIMESTAMP, NULL, false, NULL)
        ON CONFLICT DO NOTHING;
    END IF;

END $$;

COMMENT ON TABLE "DrugInteractions" IS 'Взаимодействия между лекарственными препаратами. Данные основаны на клинических рекомендациях Минздрава РФ. Обновлено: 2025-01-20';

