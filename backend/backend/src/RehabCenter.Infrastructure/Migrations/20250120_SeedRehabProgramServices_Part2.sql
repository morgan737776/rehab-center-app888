-- Миграция: Заполнение программ реабилитации стандартными услугами (часть 2)
-- Дата: 2025-01-20
-- Продолжение заполнения остальных программ реабилитации

DO $$
DECLARE
    -- ID программ реабилитации
    program_tbi_id UUID;
    program_ms_id UUID;
    program_parkinson_id UUID;
    program_cp_id UUID;
    program_knee_replacement_id UUID;
    program_hip_fracture_id UUID;
    program_scoliosis_id UUID;
    program_osteoarthritis_id UUID;
    program_ra_id UUID;
    program_amputation_id UUID;
    program_osteoporosis_id UUID;
    program_hernia_id UUID;
    program_asthma_id UUID;
    program_pneumonia_id UUID;
    program_lymphedema_id UUID;
    program_diabetes_id UUID;
    program_depression_id UUID;
    program_aphasia_id UUID;
    
    -- ID услуг (используем те же, что в первой части)
    service_lfk_individual_id UUID;
    service_lfk_group_id UUID;
    service_massage_classic_id UUID;
    service_massage_therapeutic_id UUID;
    service_physiotherapy_electrophoresis_id UUID;
    service_physiotherapy_magnetotherapy_id UUID;
    service_physiotherapy_ultrasound_id UUID;
    service_physiotherapy_laser_id UUID;
    service_ergotherapy_id UUID;
    service_speech_therapy_id UUID;
    service_psychology_consultation_id UUID;
    service_psychology_group_id UUID;
    service_doctor_consultation_id UUID;
    service_doctor_examination_id UUID;
    service_breathing_gymnastics_id UUID;
    service_mechanotherapy_id UUID;
    service_hydrotherapy_id UUID;
    service_thermotherapy_id UUID;
    service_electromyostimulation_id UUID;
    service_manual_therapy_id UUID;
    service_acupuncture_id UUID;
    service_orthotics_id UUID;
    service_lymphatic_drainage_id UUID;
BEGIN
    -- Получаем ID услуг (берем первые найденные)
    SELECT "Id" INTO service_lfk_individual_id FROM "Services" WHERE ("Name" LIKE '%ЛФК%' OR "Name" LIKE '%лечебная физкультура%') AND "IsDeleted" = false LIMIT 1;
    SELECT "Id" INTO service_lfk_group_id FROM "Services" WHERE "Name" LIKE '%ЛФК%групп%' AND "IsDeleted" = false LIMIT 1;
    SELECT "Id" INTO service_massage_classic_id FROM "Services" WHERE ("Name" LIKE '%массаж%классический%' OR ("Name" LIKE '%массаж%' AND "Category" = 'Массаж')) AND "IsDeleted" = false LIMIT 1;
    SELECT "Id" INTO service_massage_therapeutic_id FROM "Services" WHERE "Name" LIKE '%массаж%лечебный%' AND "IsDeleted" = false LIMIT 1;
    SELECT "Id" INTO service_physiotherapy_electrophoresis_id FROM "Services" WHERE ("Name" LIKE '%электрофорез%' OR ("Name" LIKE '%физиотерапия%' AND "Description" LIKE '%электрофорез%')) AND "IsDeleted" = false LIMIT 1;
    SELECT "Id" INTO service_physiotherapy_magnetotherapy_id FROM "Services" WHERE "Name" LIKE '%магнитотерапия%' AND "IsDeleted" = false LIMIT 1;
    SELECT "Id" INTO service_physiotherapy_ultrasound_id FROM "Services" WHERE ("Name" LIKE '%ультразвук%' OR "Name" LIKE '%УЗТ%') AND "IsDeleted" = false LIMIT 1;
    SELECT "Id" INTO service_physiotherapy_laser_id FROM "Services" WHERE "Name" LIKE '%лазер%' AND "IsDeleted" = false LIMIT 1;
    SELECT "Id" INTO service_ergotherapy_id FROM "Services" WHERE ("Name" LIKE '%эрготерапия%' OR "Name" LIKE '%трудотерапия%') AND "IsDeleted" = false LIMIT 1;
    SELECT "Id" INTO service_speech_therapy_id FROM "Services" WHERE ("Name" LIKE '%логопед%' OR "Name" LIKE '%речь%') AND "IsDeleted" = false LIMIT 1;
    SELECT "Id" INTO service_psychology_consultation_id FROM "Services" WHERE ("Name" LIKE '%психолог%консультация%' OR ("Name" LIKE '%психолог%' AND "Category" = 'Психология')) AND "IsDeleted" = false LIMIT 1;
    SELECT "Id" INTO service_psychology_group_id FROM "Services" WHERE "Name" LIKE '%психолог%групп%' AND "IsDeleted" = false LIMIT 1;
    SELECT "Id" INTO service_doctor_consultation_id FROM "Services" WHERE ("Name" LIKE '%врач%консультация%' OR ("Name" LIKE '%консультация%' AND "Category" = 'Консультация')) AND "IsDeleted" = false LIMIT 1;
    SELECT "Id" INTO service_doctor_examination_id FROM "Services" WHERE "Name" LIKE '%осмотр%врач%' AND "IsDeleted" = false LIMIT 1;
    SELECT "Id" INTO service_breathing_gymnastics_id FROM "Services" WHERE ("Name" LIKE '%дыхательн%гимнастик%' OR "Name" LIKE '%дыхательн%упражнен%') AND "IsDeleted" = false LIMIT 1;
    SELECT "Id" INTO service_mechanotherapy_id FROM "Services" WHERE ("Name" LIKE '%механотерапия%' OR "Name" LIKE '%тренажер%') AND "IsDeleted" = false LIMIT 1;
    SELECT "Id" INTO service_hydrotherapy_id FROM "Services" WHERE ("Name" LIKE '%гидротерапия%' OR "Name" LIKE '%водолечение%') AND "IsDeleted" = false LIMIT 1;
    SELECT "Id" INTO service_thermotherapy_id FROM "Services" WHERE ("Name" LIKE '%термотерапия%' OR "Name" LIKE '%парафин%') AND "IsDeleted" = false LIMIT 1;
    SELECT "Id" INTO service_electromyostimulation_id FROM "Services" WHERE ("Name" LIKE '%электромиостимуляция%' OR "Name" LIKE '%миостимуляция%') AND "IsDeleted" = false LIMIT 1;
    SELECT "Id" INTO service_manual_therapy_id FROM "Services" WHERE "Name" LIKE '%мануальн%терапия%' AND "IsDeleted" = false LIMIT 1;
    SELECT "Id" INTO service_acupuncture_id FROM "Services" WHERE ("Name" LIKE '%иглорефлексотерапия%' OR "Name" LIKE '%акупунктура%') AND "IsDeleted" = false LIMIT 1;
    SELECT "Id" INTO service_orthotics_id FROM "Services" WHERE ("Name" LIKE '%ортопедия%' OR "Name" LIKE '%протезирование%') AND "IsDeleted" = false LIMIT 1;
    SELECT "Id" INTO service_lymphatic_drainage_id FROM "Services" WHERE "Name" LIKE '%лимфодренаж%' AND "IsDeleted" = false LIMIT 1;
    
    -- Получаем ID программ реабилитации
    SELECT "Id" INTO program_tbi_id FROM "RehabPrograms" WHERE "Name" = 'Реабилитация при черепно-мозговой травме' AND "IsDeleted" = false LIMIT 1;
    SELECT "Id" INTO program_ms_id FROM "RehabPrograms" WHERE "Name" = 'Реабилитация при рассеянном склерозе' AND "IsDeleted" = false LIMIT 1;
    SELECT "Id" INTO program_parkinson_id FROM "RehabPrograms" WHERE "Name" = 'Реабилитация при болезни Паркинсона' AND "IsDeleted" = false LIMIT 1;
    SELECT "Id" INTO program_cp_id FROM "RehabPrograms" WHERE "Name" = 'Реабилитация при ДЦП' AND "IsDeleted" = false LIMIT 1;
    SELECT "Id" INTO program_knee_replacement_id FROM "RehabPrograms" WHERE "Name" = 'Реабилитация после эндопротезирования коленного сустава' AND "IsDeleted" = false LIMIT 1;
    SELECT "Id" INTO program_hip_fracture_id FROM "RehabPrograms" WHERE "Name" = 'Реабилитация после перелома шейки бедра' AND "IsDeleted" = false LIMIT 1;
    SELECT "Id" INTO program_scoliosis_id FROM "RehabPrograms" WHERE "Name" = 'Реабилитация при сколиозе' AND "IsDeleted" = false LIMIT 1;
    SELECT "Id" INTO program_osteoarthritis_id FROM "RehabPrograms" WHERE "Name" = 'Реабилитация при остеоартрозе' AND "IsDeleted" = false LIMIT 1;
    SELECT "Id" INTO program_ra_id FROM "RehabPrograms" WHERE "Name" = 'Реабилитация при ревматоидном артрите' AND "IsDeleted" = false LIMIT 1;
    SELECT "Id" INTO program_amputation_id FROM "RehabPrograms" WHERE "Name" = 'Реабилитация после ампутации конечности' AND "IsDeleted" = false LIMIT 1;
    SELECT "Id" INTO program_osteoporosis_id FROM "RehabPrograms" WHERE "Name" = 'Реабилитация при остеопорозе' AND "IsDeleted" = false LIMIT 1;
    SELECT "Id" INTO program_hernia_id FROM "RehabPrograms" WHERE "Name" = 'Реабилитация при грыже межпозвонкового диска' AND "IsDeleted" = false LIMIT 1;
    SELECT "Id" INTO program_asthma_id FROM "RehabPrograms" WHERE "Name" = 'Реабилитация при бронхиальной астме' AND "IsDeleted" = false LIMIT 1;
    SELECT "Id" INTO program_pneumonia_id FROM "RehabPrograms" WHERE "Name" = 'Реабилитация после пневмонии' AND "IsDeleted" = false LIMIT 1;
    SELECT "Id" INTO program_lymphedema_id FROM "RehabPrograms" WHERE "Name" = 'Реабилитация при лимфедеме' AND "IsDeleted" = false LIMIT 1;
    SELECT "Id" INTO program_diabetes_id FROM "RehabPrograms" WHERE "Name" = 'Реабилитация при сахарном диабете 2 типа' AND "IsDeleted" = false LIMIT 1;
    SELECT "Id" INTO program_depression_id FROM "RehabPrograms" WHERE "Name" = 'Реабилитация при депрессии' AND "IsDeleted" = false LIMIT 1;
    SELECT "Id" INTO program_aphasia_id FROM "RehabPrograms" WHERE "Name" = 'Реабилитация при афазии' AND "IsDeleted" = false LIMIT 1;

    -- ============================================
    -- РЕАБИЛИТАЦИЯ ПРИ ЧЕРЕПНО-МОЗГОВОЙ ТРАВМЕ
    -- ============================================
    IF program_tbi_id IS NOT NULL AND service_lfk_individual_id IS NOT NULL THEN
        INSERT INTO "RehabProgramServices" ("Id", "RehabProgramId", "ServiceId", "IsRequired", "RecommendedCount", "RecommendedFrequency", "SequenceOrder", "Phase", "Indications", "Notes", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
        VALUES (gen_random_uuid(), program_tbi_id, service_lfk_individual_id, true, 25, '5 раз в неделю', 1, 'Начальная', 'Восстановление двигательных функций, когнитивных способностей', 'Начинать с первых дней', CURRENT_TIMESTAMP, NULL, false, NULL)
        ON CONFLICT ("RehabProgramId", "ServiceId") DO NOTHING;
        
        INSERT INTO "RehabProgramServices" ("Id", "RehabProgramId", "ServiceId", "IsRequired", "RecommendedCount", "RecommendedFrequency", "SequenceOrder", "Phase", "Indications", "Notes", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
        VALUES (gen_random_uuid(), program_tbi_id, service_speech_therapy_id, true, 20, '5 раз в неделю', 2, 'Начальная', 'Восстановление речи, когнитивных функций', 'При наличии нарушений', CURRENT_TIMESTAMP, NULL, false, NULL)
        ON CONFLICT ("RehabProgramId", "ServiceId") DO NOTHING;
        
        INSERT INTO "RehabProgramServices" ("Id", "RehabProgramId", "ServiceId", "IsRequired", "RecommendedCount", "RecommendedFrequency", "SequenceOrder", "Phase", "Indications", "Notes", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
        VALUES (gen_random_uuid(), program_tbi_id, service_psychology_consultation_id, true, 15, '3 раза в неделю', 3, 'Основная', 'Психологическая реабилитация, коррекция поведения', 'Особенно важно при тяжелых травмах', CURRENT_TIMESTAMP, NULL, false, NULL)
        ON CONFLICT ("RehabProgramId", "ServiceId") DO NOTHING;
        
        INSERT INTO "RehabProgramServices" ("Id", "RehabProgramId", "ServiceId", "IsRequired", "RecommendedCount", "RecommendedFrequency", "SequenceOrder", "Phase", "Indications", "Notes", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
        VALUES (gen_random_uuid(), program_tbi_id, service_ergotherapy_id, true, 15, '3 раза в неделю', 4, 'Основная', 'Восстановление навыков самообслуживания', 'После стабилизации состояния', CURRENT_TIMESTAMP, NULL, false, NULL)
        ON CONFLICT ("RehabProgramId", "ServiceId") DO NOTHING;
        
        INSERT INTO "RehabProgramServices" ("Id", "RehabProgramId", "ServiceId", "IsRequired", "RecommendedCount", "RecommendedFrequency", "SequenceOrder", "Phase", "Indications", "Notes", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
        VALUES (gen_random_uuid(), program_tbi_id, service_doctor_consultation_id, true, 6, '1 раз в неделю', 0, 'Все фазы', 'Контроль динамики, коррекция программы', 'Первичная, контрольные осмотры', CURRENT_TIMESTAMP, NULL, false, NULL)
        ON CONFLICT ("RehabProgramId", "ServiceId") DO NOTHING;
    END IF;

    -- ============================================
    -- РЕАБИЛИТАЦИЯ ПРИ РАССЕЯННОМ СКЛЕРОЗЕ
    -- ============================================
    IF program_ms_id IS NOT NULL AND service_lfk_individual_id IS NOT NULL THEN
        INSERT INTO "RehabProgramServices" ("Id", "RehabProgramId", "ServiceId", "IsRequired", "RecommendedCount", "RecommendedFrequency", "SequenceOrder", "Phase", "Indications", "Notes", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
        VALUES (gen_random_uuid(), program_ms_id, service_lfk_individual_id, true, 20, '3 раза в неделю', 1, 'Основная', 'Поддержание двигательных функций, профилактика контрактур', 'Постоянная программа', CURRENT_TIMESTAMP, NULL, false, NULL)
        ON CONFLICT ("RehabProgramId", "ServiceId") DO NOTHING;
        
        INSERT INTO "RehabProgramServices" ("Id", "RehabProgramId", "ServiceId", "IsRequired", "RecommendedCount", "RecommendedFrequency", "SequenceOrder", "Phase", "Indications", "Notes", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
        VALUES (gen_random_uuid(), program_ms_id, service_massage_therapeutic_id, false, 10, '2 раза в неделю', 2, 'Основная', 'Снятие мышечного спазма, улучшение кровообращения', 'При спастичности', CURRENT_TIMESTAMP, NULL, false, NULL)
        ON CONFLICT ("RehabProgramId", "ServiceId") DO NOTHING;
        
        INSERT INTO "RehabProgramServices" ("Id", "RehabProgramId", "ServiceId", "IsRequired", "RecommendedCount", "RecommendedFrequency", "SequenceOrder", "Phase", "Indications", "Notes", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
        VALUES (gen_random_uuid(), program_ms_id, service_physiotherapy_magnetotherapy_id, false, 10, 'Ежедневно', 3, 'Основная', 'Противовоспалительный эффект, улучшение состояния', 'Курсами по 10 процедур', CURRENT_TIMESTAMP, NULL, false, NULL)
        ON CONFLICT ("RehabProgramId", "ServiceId") DO NOTHING;
        
        INSERT INTO "RehabProgramServices" ("Id", "RehabProgramId", "ServiceId", "IsRequired", "RecommendedCount", "RecommendedFrequency", "SequenceOrder", "Phase", "Indications", "Notes", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
        VALUES (gen_random_uuid(), program_ms_id, service_psychology_consultation_id, false, 8, '1 раз в неделю', 4, 'Основная', 'Психологическая поддержка, адаптация', 'Особенно важно при прогрессировании', CURRENT_TIMESTAMP, NULL, false, NULL)
        ON CONFLICT ("RehabProgramId", "ServiceId") DO NOTHING;
        
        INSERT INTO "RehabProgramServices" ("Id", "RehabProgramId", "ServiceId", "IsRequired", "RecommendedCount", "RecommendedFrequency", "SequenceOrder", "Phase", "Indications", "Notes", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
        VALUES (gen_random_uuid(), program_ms_id, service_doctor_consultation_id, true, 4, '1 раз в месяц', 0, 'Все фазы', 'Контроль состояния, коррекция программы', 'Регулярные осмотры', CURRENT_TIMESTAMP, NULL, false, NULL)
        ON CONFLICT ("RehabProgramId", "ServiceId") DO NOTHING;
    END IF;

    -- ============================================
    -- РЕАБИЛИТАЦИЯ ПРИ БОЛЕЗНИ ПАРКИНСОНА
    -- ============================================
    IF program_parkinson_id IS NOT NULL AND service_lfk_individual_id IS NOT NULL THEN
        INSERT INTO "RehabProgramServices" ("Id", "RehabProgramId", "ServiceId", "IsRequired", "RecommendedCount", "RecommendedFrequency", "SequenceOrder", "Phase", "Indications", "Notes", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
        VALUES (gen_random_uuid(), program_parkinson_id, service_lfk_individual_id, true, 20, '3 раза в неделю', 1, 'Основная', 'Поддержание двигательных функций, равновесия', 'Специальные упражнения для болезни Паркинсона', CURRENT_TIMESTAMP, NULL, false, NULL)
        ON CONFLICT ("RehabProgramId", "ServiceId") DO NOTHING;
        
        INSERT INTO "RehabProgramServices" ("Id", "RehabProgramId", "ServiceId", "IsRequired", "RecommendedCount", "RecommendedFrequency", "SequenceOrder", "Phase", "Indications", "Notes", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
        VALUES (gen_random_uuid(), program_parkinson_id, service_speech_therapy_id, false, 15, '2 раза в неделю', 2, 'Основная', 'Восстановление речи, глотания', 'При наличии нарушений', CURRENT_TIMESTAMP, NULL, false, NULL)
        ON CONFLICT ("RehabProgramId", "ServiceId") DO NOTHING;
        
        INSERT INTO "RehabProgramServices" ("Id", "RehabProgramId", "ServiceId", "IsRequired", "RecommendedCount", "RecommendedFrequency", "SequenceOrder", "Phase", "Indications", "Notes", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
        VALUES (gen_random_uuid(), program_parkinson_id, service_ergotherapy_id, true, 12, '2 раза в неделю', 3, 'Основная', 'Поддержание навыков самообслуживания', 'Особенно важно на поздних стадиях', CURRENT_TIMESTAMP, NULL, false, NULL)
        ON CONFLICT ("RehabProgramId", "ServiceId") DO NOTHING;
        
        INSERT INTO "RehabProgramServices" ("Id", "RehabProgramId", "ServiceId", "IsRequired", "RecommendedCount", "RecommendedFrequency", "SequenceOrder", "Phase", "Indications", "Notes", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
        VALUES (gen_random_uuid(), program_parkinson_id, service_doctor_consultation_id, true, 4, '1 раз в месяц', 0, 'Все фазы', 'Контроль состояния, коррекция медикаментозной терапии', 'Регулярные осмотры', CURRENT_TIMESTAMP, NULL, false, NULL)
        ON CONFLICT ("RehabProgramId", "ServiceId") DO NOTHING;
    END IF;

    -- ============================================
    -- РЕАБИЛИТАЦИЯ ПРИ ДЦП
    -- ============================================
    IF program_cp_id IS NOT NULL AND service_lfk_individual_id IS NOT NULL THEN
        INSERT INTO "RehabProgramServices" ("Id", "RehabProgramId", "ServiceId", "IsRequired", "RecommendedCount", "RecommendedFrequency", "SequenceOrder", "Phase", "Indications", "Notes", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
        VALUES (gen_random_uuid(), program_cp_id, service_lfk_individual_id, true, 30, '5 раз в неделю', 1, 'Основная', 'Развитие двигательных навыков, коррекция нарушений', 'Индивидуальный подход', CURRENT_TIMESTAMP, NULL, false, NULL)
        ON CONFLICT ("RehabProgramId", "ServiceId") DO NOTHING;
        
        INSERT INTO "RehabProgramServices" ("Id", "RehabProgramId", "ServiceId", "IsRequired", "RecommendedCount", "RecommendedFrequency", "SequenceOrder", "Phase", "Indications", "Notes", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
        VALUES (gen_random_uuid(), program_cp_id, service_massage_therapeutic_id, true, 20, '5 раз в неделю', 2, 'Основная', 'Снижение спастичности, улучшение кровообращения', 'Особое внимание спастичным мышцам', CURRENT_TIMESTAMP, NULL, false, NULL)
        ON CONFLICT ("RehabProgramId", "ServiceId") DO NOTHING;
        
        INSERT INTO "RehabProgramServices" ("Id", "RehabProgramId", "ServiceId", "IsRequired", "RecommendedCount", "RecommendedFrequency", "SequenceOrder", "Phase", "Indications", "Notes", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
        VALUES (gen_random_uuid(), program_cp_id, service_speech_therapy_id, false, 20, '3 раза в неделю', 3, 'Основная', 'Развитие речи, коммуникации', 'При наличии нарушений', CURRENT_TIMESTAMP, NULL, false, NULL)
        ON CONFLICT ("RehabProgramId", "ServiceId") DO NOTHING;
        
        INSERT INTO "RehabProgramServices" ("Id", "RehabProgramId", "ServiceId", "IsRequired", "RecommendedCount", "RecommendedFrequency", "SequenceOrder", "Phase", "Indications", "Notes", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
        VALUES (gen_random_uuid(), program_cp_id, service_ergotherapy_id, true, 15, '3 раза в неделю', 4, 'Основная', 'Развитие навыков самообслуживания, адаптация', 'Особенно важно для детей', CURRENT_TIMESTAMP, NULL, false, NULL)
        ON CONFLICT ("RehabProgramId", "ServiceId") DO NOTHING;
        
        INSERT INTO "RehabProgramServices" ("Id", "RehabProgramId", "ServiceId", "IsRequired", "RecommendedCount", "RecommendedFrequency", "SequenceOrder", "Phase", "Indications", "Notes", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
        VALUES (gen_random_uuid(), program_cp_id, service_thermotherapy_id, false, 10, 'Ежедневно', 5, 'Основная', 'Снижение спастичности, улучшение подвижности', 'Парафинотерапия', CURRENT_TIMESTAMP, NULL, false, NULL)
        ON CONFLICT ("RehabProgramId", "ServiceId") DO NOTHING;
        
        INSERT INTO "RehabProgramServices" ("Id", "RehabProgramId", "ServiceId", "IsRequired", "RecommendedCount", "RecommendedFrequency", "SequenceOrder", "Phase", "Indications", "Notes", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
        VALUES (gen_random_uuid(), program_cp_id, service_doctor_consultation_id, true, 4, '1 раз в месяц', 0, 'Все фазы', 'Контроль динамики, коррекция программы', 'Регулярные осмотры', CURRENT_TIMESTAMP, NULL, false, NULL)
        ON CONFLICT ("RehabProgramId", "ServiceId") DO NOTHING;
    END IF;

    -- ============================================
    -- РЕАБИЛИТАЦИЯ ПОСЛЕ ЭНДОПРОТЕЗИРОВАНИЯ КОЛЕННОГО СУСТАВА
    -- ============================================
    IF program_knee_replacement_id IS NOT NULL AND service_lfk_individual_id IS NOT NULL THEN
        INSERT INTO "RehabProgramServices" ("Id", "RehabProgramId", "ServiceId", "IsRequired", "RecommendedCount", "RecommendedFrequency", "SequenceOrder", "Phase", "Indications", "Notes", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
        VALUES (gen_random_uuid(), program_knee_replacement_id, service_lfk_individual_id, true, 30, 'Ежедневно', 1, 'Начальная', 'Восстановление функции КС, обучение ходьбе', 'Начинать с первых дней', CURRENT_TIMESTAMP, NULL, false, NULL)
        ON CONFLICT ("RehabProgramId", "ServiceId") DO NOTHING;
        
        INSERT INTO "RehabProgramServices" ("Id", "RehabProgramId", "ServiceId", "IsRequired", "RecommendedCount", "RecommendedFrequency", "SequenceOrder", "Phase", "Indications", "Notes", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
        VALUES (gen_random_uuid(), program_knee_replacement_id, service_mechanotherapy_id, true, 20, '5 раз в неделю', 2, 'Основная', 'Восстановление объема движений, укрепление мышц', 'После снятия ограничений', CURRENT_TIMESTAMP, NULL, false, NULL)
        ON CONFLICT ("RehabProgramId", "ServiceId") DO NOTHING;
        
        INSERT INTO "RehabProgramServices" ("Id", "RehabProgramId", "ServiceId", "IsRequired", "RecommendedCount", "RecommendedFrequency", "SequenceOrder", "Phase", "Indications", "Notes", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
        VALUES (gen_random_uuid(), program_knee_replacement_id, service_massage_classic_id, false, 15, '3 раза в неделю', 3, 'Основная', 'Улучшение кровообращения, снятие отека', 'Область коленного сустава', CURRENT_TIMESTAMP, NULL, false, NULL)
        ON CONFLICT ("RehabProgramId", "ServiceId") DO NOTHING;
        
        INSERT INTO "RehabProgramServices" ("Id", "RehabProgramId", "ServiceId", "IsRequired", "RecommendedCount", "RecommendedFrequency", "SequenceOrder", "Phase", "Indications", "Notes", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
        VALUES (gen_random_uuid(), program_knee_replacement_id, service_physiotherapy_magnetotherapy_id, false, 10, 'Ежедневно', 4, 'Начальная', 'Снятие отека, улучшение заживления', 'Область операционной раны', CURRENT_TIMESTAMP, NULL, false, NULL)
        ON CONFLICT ("RehabProgramId", "ServiceId") DO NOTHING;
        
        INSERT INTO "RehabProgramServices" ("Id", "RehabProgramId", "ServiceId", "IsRequired", "RecommendedCount", "RecommendedFrequency", "SequenceOrder", "Phase", "Indications", "Notes", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
        VALUES (gen_random_uuid(), program_knee_replacement_id, service_doctor_consultation_id, true, 6, '2 раза в неделю', 0, 'Все фазы', 'Контроль динамики, коррекция нагрузки', 'Первичная, контрольные осмотры', CURRENT_TIMESTAMP, NULL, false, NULL)
        ON CONFLICT ("RehabProgramId", "ServiceId") DO NOTHING;
    END IF;

    -- Продолжение для остальных программ...
    -- (Ограничение размера ответа, создам отдельный файл для продолжения)

END $$;

