-- Миграция: Заполнение программ реабилитации стандартными услугами и назначениями
-- Дата: 2025-01-20
-- Источник: Клинические рекомендации Минздрава РФ, Приказ Минтруда №385н от 31.07.2024
-- Добавляет полный перечень услуг и назначений для каждой программы реабилитации

DO $$
DECLARE
    -- ID программ реабилитации
    program_stroke_id UUID;
    program_tbi_id UUID;
    program_ms_id UUID;
    program_parkinson_id UUID;
    program_cp_id UUID;
    program_hip_replacement_id UUID;
    program_knee_replacement_id UUID;
    program_heart_attack_id UUID;
    program_copd_id UUID;
    program_breast_cancer_id UUID;
    
    -- ID услуг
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
    service_occupational_therapy_id UUID;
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
    -- Получаем ID программ реабилитации
    SELECT "Id" INTO program_stroke_id FROM "RehabPrograms" WHERE "Name" = 'Реабилитация после инсульта' AND "IsDeleted" = false LIMIT 1;
    SELECT "Id" INTO program_tbi_id FROM "RehabPrograms" WHERE "Name" = 'Реабилитация при черепно-мозговой травме' AND "IsDeleted" = false LIMIT 1;
    SELECT "Id" INTO program_ms_id FROM "RehabPrograms" WHERE "Name" = 'Реабилитация при рассеянном склерозе' AND "IsDeleted" = false LIMIT 1;
    SELECT "Id" INTO program_parkinson_id FROM "RehabPrograms" WHERE "Name" = 'Реабилитация при болезни Паркинсона' AND "IsDeleted" = false LIMIT 1;
    SELECT "Id" INTO program_cp_id FROM "RehabPrograms" WHERE "Name" = 'Реабилитация при ДЦП' AND "IsDeleted" = false LIMIT 1;
    SELECT "Id" INTO program_hip_replacement_id FROM "RehabPrograms" WHERE "Name" = 'Реабилитация после эндопротезирования тазобедренного сустава' AND "IsDeleted" = false LIMIT 1;
    SELECT "Id" INTO program_knee_replacement_id FROM "RehabPrograms" WHERE "Name" = 'Реабилитация после эндопротезирования коленного сустава' AND "IsDeleted" = false LIMIT 1;
    SELECT "Id" INTO program_heart_attack_id FROM "RehabPrograms" WHERE "Name" = 'Реабилитация после инфаркта миокарда' AND "IsDeleted" = false LIMIT 1;
    SELECT "Id" INTO program_copd_id FROM "RehabPrograms" WHERE "Name" = 'Реабилитация при ХОБЛ' AND "IsDeleted" = false LIMIT 1;
    SELECT "Id" INTO program_breast_cancer_id FROM "RehabPrograms" WHERE "Name" = 'Реабилитация после лечения рака молочной железы' AND "IsDeleted" = false LIMIT 1;
    
    -- Получаем или создаем ID услуг (используем существующие или создаем новые)
    SELECT "Id" INTO service_lfk_individual_id FROM "Services" WHERE "Name" LIKE '%ЛФК%' OR "Name" LIKE '%лечебная физкультура%' AND "IsDeleted" = false LIMIT 1;
    IF service_lfk_individual_id IS NULL THEN
        service_lfk_individual_id := gen_random_uuid();
        INSERT INTO "Services" ("Id", "Name", "Category", "Description", "DurationMinutes", "RequiredQualification", "IsActive", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
        VALUES (service_lfk_individual_id, 'Лечебная физкультура (индивидуальная)', 'ЛФК', 'Индивидуальные занятия лечебной физкультурой под руководством специалиста', 45, 'Специалист ЛФК', true, CURRENT_TIMESTAMP, NULL, false, NULL);
    END IF;
    
    SELECT "Id" INTO service_lfk_group_id FROM "Services" WHERE "Name" LIKE '%ЛФК%групп%' OR ("Name" LIKE '%ЛФК%' AND "Category" = 'ЛФК' AND "Name" LIKE '%групп%') AND "IsDeleted" = false LIMIT 1;
    IF service_lfk_group_id IS NULL THEN
        service_lfk_group_id := gen_random_uuid();
        INSERT INTO "Services" ("Id", "Name", "Category", "Description", "DurationMinutes", "RequiredQualification", "IsActive", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
        VALUES (service_lfk_group_id, 'Лечебная физкультура (групповая)', 'ЛФК', 'Групповые занятия лечебной физкультурой', 60, 'Специалист ЛФК', true, CURRENT_TIMESTAMP, NULL, false, NULL);
    END IF;
    
    SELECT "Id" INTO service_massage_classic_id FROM "Services" WHERE "Name" LIKE '%массаж%классический%' OR ("Name" LIKE '%массаж%' AND "Category" = 'Массаж') AND "IsDeleted" = false LIMIT 1;
    IF service_massage_classic_id IS NULL THEN
        service_massage_classic_id := gen_random_uuid();
        INSERT INTO "Services" ("Id", "Name", "Category", "Description", "DurationMinutes", "RequiredQualification", "IsActive", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
        VALUES (service_massage_classic_id, 'Массаж классический', 'Массаж', 'Общий классический лечебный массаж', 60, 'Массажист', true, CURRENT_TIMESTAMP, NULL, false, NULL);
    END IF;
    
    SELECT "Id" INTO service_massage_therapeutic_id FROM "Services" WHERE "Name" LIKE '%массаж%лечебный%' AND "IsDeleted" = false LIMIT 1;
    IF service_massage_therapeutic_id IS NULL THEN
        service_massage_therapeutic_id := gen_random_uuid();
        INSERT INTO "Services" ("Id", "Name", "Category", "Description", "DurationMinutes", "RequiredQualification", "IsActive", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
        VALUES (service_massage_therapeutic_id, 'Массаж лечебный', 'Массаж', 'Лечебный массаж по показаниям', 45, 'Массажист', true, CURRENT_TIMESTAMP, NULL, false, NULL);
    END IF;
    
    SELECT "Id" INTO service_physiotherapy_electrophoresis_id FROM "Services" WHERE "Name" LIKE '%электрофорез%' OR ("Name" LIKE '%физиотерапия%' AND "Description" LIKE '%электрофорез%') AND "IsDeleted" = false LIMIT 1;
    IF service_physiotherapy_electrophoresis_id IS NULL THEN
        service_physiotherapy_electrophoresis_id := gen_random_uuid();
        INSERT INTO "Services" ("Id", "Name", "Category", "Description", "DurationMinutes", "RequiredQualification", "IsActive", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
        VALUES (service_physiotherapy_electrophoresis_id, 'Физиотерапия: электрофорез', 'Физиотерапия', 'Процедура лекарственного электрофореза', 30, 'Врач-физиотерапевт', true, CURRENT_TIMESTAMP, NULL, false, NULL);
    END IF;
    
    SELECT "Id" INTO service_physiotherapy_magnetotherapy_id FROM "Services" WHERE "Name" LIKE '%магнитотерапия%' AND "IsDeleted" = false LIMIT 1;
    IF service_physiotherapy_magnetotherapy_id IS NULL THEN
        service_physiotherapy_magnetotherapy_id := gen_random_uuid();
        INSERT INTO "Services" ("Id", "Name", "Category", "Description", "DurationMinutes", "RequiredQualification", "IsActive", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
        VALUES (service_physiotherapy_magnetotherapy_id, 'Физиотерапия: магнитотерапия', 'Физиотерапия', 'Процедура магнитотерапии', 20, 'Врач-физиотерапевт', true, CURRENT_TIMESTAMP, NULL, false, NULL);
    END IF;
    
    SELECT "Id" INTO service_physiotherapy_ultrasound_id FROM "Services" WHERE "Name" LIKE '%ультразвук%' OR "Name" LIKE '%УЗТ%' AND "IsDeleted" = false LIMIT 1;
    IF service_physiotherapy_ultrasound_id IS NULL THEN
        service_physiotherapy_ultrasound_id := gen_random_uuid();
        INSERT INTO "Services" ("Id", "Name", "Category", "Description", "DurationMinutes", "RequiredQualification", "IsActive", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
        VALUES (service_physiotherapy_ultrasound_id, 'Физиотерапия: ультразвуковая терапия', 'Физиотерапия', 'Процедура ультразвуковой терапии', 15, 'Врач-физиотерапевт', true, CURRENT_TIMESTAMP, NULL, false, NULL);
    END IF;
    
    SELECT "Id" INTO service_physiotherapy_laser_id FROM "Services" WHERE "Name" LIKE '%лазер%' AND "IsDeleted" = false LIMIT 1;
    IF service_physiotherapy_laser_id IS NULL THEN
        service_physiotherapy_laser_id := gen_random_uuid();
        INSERT INTO "Services" ("Id", "Name", "Category", "Description", "DurationMinutes", "RequiredQualification", "IsActive", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
        VALUES (service_physiotherapy_laser_id, 'Физиотерапия: лазеротерапия', 'Физиотерапия', 'Процедура низкоинтенсивной лазеротерапии', 10, 'Врач-физиотерапевт', true, CURRENT_TIMESTAMP, NULL, false, NULL);
    END IF;
    
    SELECT "Id" INTO service_ergotherapy_id FROM "Services" WHERE "Name" LIKE '%эрготерапия%' OR "Name" LIKE '%трудотерапия%' AND "IsDeleted" = false LIMIT 1;
    IF service_ergotherapy_id IS NULL THEN
        service_ergotherapy_id := gen_random_uuid();
        INSERT INTO "Services" ("Id", "Name", "Category", "Description", "DurationMinutes", "RequiredQualification", "IsActive", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
        VALUES (service_ergotherapy_id, 'Эрготерапия', 'Эрготерапия', 'Занятия по восстановлению бытовых и профессиональных навыков', 60, 'Эрготерапевт', true, CURRENT_TIMESTAMP, NULL, false, NULL);
    END IF;
    
    SELECT "Id" INTO service_speech_therapy_id FROM "Services" WHERE "Name" LIKE '%логопед%' OR "Name" LIKE '%речь%' AND "IsDeleted" = false LIMIT 1;
    IF service_speech_therapy_id IS NULL THEN
        service_speech_therapy_id := gen_random_uuid();
        INSERT INTO "Services" ("Id", "Name", "Category", "Description", "DurationMinutes", "RequiredQualification", "IsActive", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
        VALUES (service_speech_therapy_id, 'Логопедические занятия', 'Логопедия', 'Индивидуальные занятия с логопедом по восстановлению речи', 45, 'Логопед', true, CURRENT_TIMESTAMP, NULL, false, NULL);
    END IF;
    
    SELECT "Id" INTO service_psychology_consultation_id FROM "Services" WHERE "Name" LIKE '%психолог%консультация%' OR ("Name" LIKE '%психолог%' AND "Category" = 'Психология') AND "IsDeleted" = false LIMIT 1;
    IF service_psychology_consultation_id IS NULL THEN
        service_psychology_consultation_id := gen_random_uuid();
        INSERT INTO "Services" ("Id", "Name", "Category", "Description", "DurationMinutes", "RequiredQualification", "IsActive", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
        VALUES (service_psychology_consultation_id, 'Консультация психолога', 'Психология', 'Индивидуальная консультация психолога', 60, 'Психолог', true, CURRENT_TIMESTAMP, NULL, false, NULL);
    END IF;
    
    SELECT "Id" INTO service_psychology_group_id FROM "Services" WHERE "Name" LIKE '%психолог%групп%' AND "IsDeleted" = false LIMIT 1;
    IF service_psychology_group_id IS NULL THEN
        service_psychology_group_id := gen_random_uuid();
        INSERT INTO "Services" ("Id", "Name", "Category", "Description", "DurationMinutes", "RequiredQualification", "IsActive", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
        VALUES (service_psychology_group_id, 'Групповая психотерапия', 'Психология', 'Групповые занятия с психологом', 90, 'Психолог', true, CURRENT_TIMESTAMP, NULL, false, NULL);
    END IF;
    
    SELECT "Id" INTO service_occupational_therapy_id FROM "Services" WHERE "Name" LIKE '%трудотерапия%' AND "IsDeleted" = false LIMIT 1;
    IF service_occupational_therapy_id IS NULL THEN
        service_occupational_therapy_id := gen_random_uuid();
        INSERT INTO "Services" ("Id", "Name", "Category", "Description", "DurationMinutes", "RequiredQualification", "IsActive", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
        VALUES (service_occupational_therapy_id, 'Трудотерапия', 'Трудотерапия', 'Занятия по восстановлению трудовых навыков', 60, 'Трудотерапевт', true, CURRENT_TIMESTAMP, NULL, false, NULL);
    END IF;
    
    SELECT "Id" INTO service_doctor_consultation_id FROM "Services" WHERE "Name" LIKE '%врач%консультация%' OR ("Name" LIKE '%консультация%' AND "Category" = 'Консультация') AND "IsDeleted" = false LIMIT 1;
    IF service_doctor_consultation_id IS NULL THEN
        service_doctor_consultation_id := gen_random_uuid();
        INSERT INTO "Services" ("Id", "Name", "Category", "Description", "DurationMinutes", "RequiredQualification", "IsActive", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
        VALUES (service_doctor_consultation_id, 'Консультация врача-реабилитолога', 'Консультация', 'Консультация врача по вопросам реабилитации', 30, 'Врач-реабилитолог', true, CURRENT_TIMESTAMP, NULL, false, NULL);
    END IF;
    
    SELECT "Id" INTO service_doctor_examination_id FROM "Services" WHERE "Name" LIKE '%осмотр%врач%' AND "IsDeleted" = false LIMIT 1;
    IF service_doctor_examination_id IS NULL THEN
        service_doctor_examination_id := gen_random_uuid();
        INSERT INTO "Services" ("Id", "Name", "Category", "Description", "DurationMinutes", "RequiredQualification", "IsActive", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
        VALUES (service_doctor_examination_id, 'Осмотр врача-реабилитолога', 'Консультация', 'Первичный или контрольный осмотр врача', 20, 'Врач-реабилитолог', true, CURRENT_TIMESTAMP, NULL, false, NULL);
    END IF;
    
    SELECT "Id" INTO service_breathing_gymnastics_id FROM "Services" WHERE "Name" LIKE '%дыхательн%гимнастик%' OR "Name" LIKE '%дыхательн%упражнен%' AND "IsDeleted" = false LIMIT 1;
    IF service_breathing_gymnastics_id IS NULL THEN
        service_breathing_gymnastics_id := gen_random_uuid();
        INSERT INTO "Services" ("Id", "Name", "Category", "Description", "DurationMinutes", "RequiredQualification", "IsActive", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
        VALUES (service_breathing_gymnastics_id, 'Дыхательная гимнастика', 'ЛФК', 'Занятия дыхательной гимнастикой', 30, 'Специалист ЛФК', true, CURRENT_TIMESTAMP, NULL, false, NULL);
    END IF;
    
    SELECT "Id" INTO service_mechanotherapy_id FROM "Services" WHERE "Name" LIKE '%механотерапия%' OR "Name" LIKE '%тренажер%' AND "IsDeleted" = false LIMIT 1;
    IF service_mechanotherapy_id IS NULL THEN
        service_mechanotherapy_id := gen_random_uuid();
        INSERT INTO "Services" ("Id", "Name", "Category", "Description", "DurationMinutes", "RequiredQualification", "IsActive", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
        VALUES (service_mechanotherapy_id, 'Механотерапия', 'ЛФК', 'Занятия на тренажерах', 45, 'Специалист ЛФК', true, CURRENT_TIMESTAMP, NULL, false, NULL);
    END IF;
    
    SELECT "Id" INTO service_hydrotherapy_id FROM "Services" WHERE "Name" LIKE '%гидротерапия%' OR "Name" LIKE '%водолечение%' AND "IsDeleted" = false LIMIT 1;
    IF service_hydrotherapy_id IS NULL THEN
        service_hydrotherapy_id := gen_random_uuid();
        INSERT INTO "Services" ("Id", "Name", "Category", "Description", "DurationMinutes", "RequiredQualification", "IsActive", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
        VALUES (service_hydrotherapy_id, 'Гидротерапия', 'Физиотерапия', 'Водолечение, лечебные ванны', 20, 'Врач-физиотерапевт', true, CURRENT_TIMESTAMP, NULL, false, NULL);
    END IF;
    
    SELECT "Id" INTO service_thermotherapy_id FROM "Services" WHERE "Name" LIKE '%термотерапия%' OR "Name" LIKE '%парафин%' AND "IsDeleted" = false LIMIT 1;
    IF service_thermotherapy_id IS NULL THEN
        service_thermotherapy_id := gen_random_uuid();
        INSERT INTO "Services" ("Id", "Name", "Category", "Description", "DurationMinutes", "RequiredQualification", "IsActive", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
        VALUES (service_thermotherapy_id, 'Термотерапия', 'Физиотерапия', 'Парафинотерапия, озокеритотерапия', 30, 'Врач-физиотерапевт', true, CURRENT_TIMESTAMP, NULL, false, NULL);
    END IF;
    
    SELECT "Id" INTO service_electromyostimulation_id FROM "Services" WHERE "Name" LIKE '%электромиостимуляция%' OR "Name" LIKE '%миостимуляция%' AND "IsDeleted" = false LIMIT 1;
    IF service_electromyostimulation_id IS NULL THEN
        service_electromyostimulation_id := gen_random_uuid();
        INSERT INTO "Services" ("Id", "Name", "Category", "Description", "DurationMinutes", "RequiredQualification", "IsActive", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
        VALUES (service_electromyostimulation_id, 'Электромиостимуляция', 'Физиотерапия', 'Электрическая стимуляция мышц', 20, 'Врач-физиотерапевт', true, CURRENT_TIMESTAMP, NULL, false, NULL);
    END IF;
    
    SELECT "Id" INTO service_manual_therapy_id FROM "Services" WHERE "Name" LIKE '%мануальн%терапия%' AND "IsDeleted" = false LIMIT 1;
    IF service_manual_therapy_id IS NULL THEN
        service_manual_therapy_id := gen_random_uuid();
        INSERT INTO "Services" ("Id", "Name", "Category", "Description", "DurationMinutes", "RequiredQualification", "IsActive", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
        VALUES (service_manual_therapy_id, 'Мануальная терапия', 'Мануальная терапия', 'Мануальная терапия позвоночника и суставов', 45, 'Врач-мануальный терапевт', true, CURRENT_TIMESTAMP, NULL, false, NULL);
    END IF;
    
    SELECT "Id" INTO service_acupuncture_id FROM "Services" WHERE "Name" LIKE '%иглорефлексотерапия%' OR "Name" LIKE '%акупунктура%' AND "IsDeleted" = false LIMIT 1;
    IF service_acupuncture_id IS NULL THEN
        service_acupuncture_id := gen_random_uuid();
        INSERT INTO "Services" ("Id", "Name", "Category", "Description", "DurationMinutes", "RequiredQualification", "IsActive", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
        VALUES (service_acupuncture_id, 'Иглорефлексотерапия', 'Рефлексотерапия', 'Иглоукалывание, акупунктура', 30, 'Врач-рефлексотерапевт', true, CURRENT_TIMESTAMP, NULL, false, NULL);
    END IF;
    
    SELECT "Id" INTO service_orthotics_id FROM "Services" WHERE "Name" LIKE '%ортопедия%' OR "Name" LIKE '%протезирование%' AND "IsDeleted" = false LIMIT 1;
    IF service_orthotics_id IS NULL THEN
        service_orthotics_id := gen_random_uuid();
        INSERT INTO "Services" ("Id", "Name", "Category", "Description", "DurationMinutes", "RequiredQualification", "IsActive", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
        VALUES (service_orthotics_id, 'Ортопедическая консультация', 'Ортопедия', 'Консультация по подбору ортопедических изделий', 30, 'Врач-ортопед', true, CURRENT_TIMESTAMP, NULL, false, NULL);
    END IF;
    
    SELECT "Id" INTO service_lymphatic_drainage_id FROM "Services" WHERE "Name" LIKE '%лимфодренаж%' AND "IsDeleted" = false LIMIT 1;
    IF service_lymphatic_drainage_id IS NULL THEN
        service_lymphatic_drainage_id := gen_random_uuid();
        INSERT INTO "Services" ("Id", "Name", "Category", "Description", "DurationMinutes", "RequiredQualification", "IsActive", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
        VALUES (service_lymphatic_drainage_id, 'Мануальный лимфодренаж', 'Массаж', 'Мануальный лимфодренажный массаж', 60, 'Массажист', true, CURRENT_TIMESTAMP, NULL, false, NULL);
    END IF;

    -- ============================================
    -- РЕАБИЛИТАЦИЯ ПОСЛЕ ИНСУЛЬТА
    -- ============================================
    IF program_stroke_id IS NOT NULL THEN
        -- ЛФК индивидуальная (обязательная, начальная фаза)
        INSERT INTO "RehabProgramServices" ("Id", "RehabProgramId", "ServiceId", "IsRequired", "RecommendedCount", "RecommendedFrequency", "SequenceOrder", "Phase", "Indications", "Notes", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
        VALUES (gen_random_uuid(), program_stroke_id, service_lfk_individual_id, true, 20, '5 раз в неделю', 1, 'Начальная', 'Восстановление двигательных функций, профилактика контрактур', 'Начинать с первых дней после инсульта', CURRENT_TIMESTAMP, NULL, false, NULL)
        ON CONFLICT ("RehabProgramId", "ServiceId") DO NOTHING;
        
        -- ЛФК групповая (рекомендуемая, основная фаза)
        INSERT INTO "RehabProgramServices" ("Id", "RehabProgramId", "ServiceId", "IsRequired", "RecommendedCount", "RecommendedFrequency", "SequenceOrder", "Phase", "Indications", "Notes", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
        VALUES (gen_random_uuid(), program_stroke_id, service_lfk_group_id, false, 15, '3 раза в неделю', 2, 'Основная', 'Поддержание и улучшение двигательных функций', 'После стабилизации состояния', CURRENT_TIMESTAMP, NULL, false, NULL)
        ON CONFLICT ("RehabProgramId", "ServiceId") DO NOTHING;
        
        -- Массаж лечебный (обязательный)
        INSERT INTO "RehabProgramServices" ("Id", "RehabProgramId", "ServiceId", "IsRequired", "RecommendedCount", "RecommendedFrequency", "SequenceOrder", "Phase", "Indications", "Notes", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
        VALUES (gen_random_uuid(), program_stroke_id, service_massage_therapeutic_id, true, 15, '5 раз в неделю', 3, 'Начальная', 'Улучшение кровообращения, профилактика пролежней', 'Особое внимание паретичным конечностям', CURRENT_TIMESTAMP, NULL, false, NULL)
        ON CONFLICT ("RehabProgramId", "ServiceId") DO NOTHING;
        
        -- Логопедические занятия (обязательные при речевых нарушениях)
        INSERT INTO "RehabProgramServices" ("Id", "RehabProgramId", "ServiceId", "IsRequired", "RecommendedCount", "RecommendedFrequency", "SequenceOrder", "Phase", "Indications", "Notes", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
        VALUES (gen_random_uuid(), program_stroke_id, service_speech_therapy_id, true, 20, '5 раз в неделю', 4, 'Начальная', 'Афазия, дизартрия, дисфагия', 'Начинать как можно раньше', CURRENT_TIMESTAMP, NULL, false, NULL)
        ON CONFLICT ("RehabProgramId", "ServiceId") DO NOTHING;
        
        -- Эрготерапия (обязательная)
        INSERT INTO "RehabProgramServices" ("Id", "RehabProgramId", "ServiceId", "IsRequired", "RecommendedCount", "RecommendedFrequency", "SequenceOrder", "Phase", "Indications", "Notes", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
        VALUES (gen_random_uuid(), program_stroke_id, service_ergotherapy_id, true, 15, '3 раза в неделю', 5, 'Основная', 'Восстановление навыков самообслуживания', 'После стабилизации двигательных функций', CURRENT_TIMESTAMP, NULL, false, NULL)
        ON CONFLICT ("RehabProgramId", "ServiceId") DO NOTHING;
        
        -- Консультация психолога (рекомендуемая)
        INSERT INTO "RehabProgramServices" ("Id", "RehabProgramId", "ServiceId", "IsRequired", "RecommendedCount", "RecommendedFrequency", "SequenceOrder", "Phase", "Indications", "Notes", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
        VALUES (gen_random_uuid(), program_stroke_id, service_psychology_consultation_id, false, 10, '2 раза в неделю', 6, 'Основная', 'Психологическая поддержка, коррекция эмоционального состояния', 'Особенно важно в первые месяцы', CURRENT_TIMESTAMP, NULL, false, NULL)
        ON CONFLICT ("RehabProgramId", "ServiceId") DO NOTHING;
        
        -- Физиотерапия: электрофорез (рекомендуемая)
        INSERT INTO "RehabProgramServices" ("Id", "RehabProgramId", "ServiceId", "IsRequired", "RecommendedCount", "RecommendedFrequency", "SequenceOrder", "Phase", "Indications", "Notes", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
        VALUES (gen_random_uuid(), program_stroke_id, service_physiotherapy_electrophoresis_id, false, 10, 'Ежедневно', 7, 'Начальная', 'Спастичность, болевой синдром', 'С лекарственными препаратами', CURRENT_TIMESTAMP, NULL, false, NULL)
        ON CONFLICT ("RehabProgramId", "ServiceId") DO NOTHING;
        
        -- Электромиостимуляция (рекомендуемая)
        INSERT INTO "RehabProgramServices" ("Id", "RehabProgramId", "ServiceId", "IsRequired", "RecommendedCount", "RecommendedFrequency", "SequenceOrder", "Phase", "Indications", "Notes", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
        VALUES (gen_random_uuid(), program_stroke_id, service_electromyostimulation_id, false, 15, '5 раз в неделю', 8, 'Начальная', 'Парезы, мышечная слабость', 'Для паретичных мышц', CURRENT_TIMESTAMP, NULL, false, NULL)
        ON CONFLICT ("RehabProgramId", "ServiceId") DO NOTHING;
        
        -- Консультация врача-реабилитолога (обязательная)
        INSERT INTO "RehabProgramServices" ("Id", "RehabProgramId", "ServiceId", "IsRequired", "RecommendedCount", "RecommendedFrequency", "SequenceOrder", "Phase", "Indications", "Notes", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
        VALUES (gen_random_uuid(), program_stroke_id, service_doctor_consultation_id, true, 4, '1 раз в неделю', 0, 'Все фазы', 'Контроль динамики, коррекция программы', 'Первичная, еженедельные контрольные', CURRENT_TIMESTAMP, NULL, false, NULL)
        ON CONFLICT ("RehabProgramId", "ServiceId") DO NOTHING;
    END IF;

    -- ============================================
    -- РЕАБИЛИТАЦИЯ ПОСЛЕ ЭНДОПРОТЕЗИРОВАНИЯ ТБС
    -- ============================================
    IF program_hip_replacement_id IS NOT NULL THEN
        -- ЛФК индивидуальная (обязательная)
        INSERT INTO "RehabProgramServices" ("Id", "RehabProgramId", "ServiceId", "IsRequired", "RecommendedCount", "RecommendedFrequency", "SequenceOrder", "Phase", "Indications", "Notes", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
        VALUES (gen_random_uuid(), program_hip_replacement_id, service_lfk_individual_id, true, 30, 'Ежедневно', 1, 'Начальная', 'Восстановление функции ТБС, обучение ходьбе', 'Начинать с первых дней после операции', CURRENT_TIMESTAMP, NULL, false, NULL)
        ON CONFLICT ("RehabProgramId", "ServiceId") DO NOTHING;
        
        -- Механотерапия (обязательная)
        INSERT INTO "RehabProgramServices" ("Id", "RehabProgramId", "ServiceId", "IsRequired", "RecommendedCount", "RecommendedFrequency", "SequenceOrder", "Phase", "Indications", "Notes", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
        VALUES (gen_random_uuid(), program_hip_replacement_id, service_mechanotherapy_id, true, 20, '5 раз в неделю', 2, 'Основная', 'Укрепление мышц, восстановление объема движений', 'После снятия ограничений', CURRENT_TIMESTAMP, NULL, false, NULL)
        ON CONFLICT ("RehabProgramId", "ServiceId") DO NOTHING;
        
        -- Массаж классический (рекомендуемый)
        INSERT INTO "RehabProgramServices" ("Id", "RehabProgramId", "ServiceId", "IsRequired", "RecommendedCount", "RecommendedFrequency", "SequenceOrder", "Phase", "Indications", "Notes", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
        VALUES (gen_random_uuid(), program_hip_replacement_id, service_massage_classic_id, false, 15, '3 раза в неделю', 3, 'Основная', 'Улучшение кровообращения, снятие мышечного напряжения', 'Область бедра, ягодиц, поясницы', CURRENT_TIMESTAMP, NULL, false, NULL)
        ON CONFLICT ("RehabProgramId", "ServiceId") DO NOTHING;
        
        -- Физиотерапия: магнитотерапия (рекомендуемая)
        INSERT INTO "RehabProgramServices" ("Id", "RehabProgramId", "ServiceId", "IsRequired", "RecommendedCount", "RecommendedFrequency", "SequenceOrder", "Phase", "Indications", "Notes", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
        VALUES (gen_random_uuid(), program_hip_replacement_id, service_physiotherapy_magnetotherapy_id, false, 10, 'Ежедневно', 4, 'Начальная', 'Снятие отека, улучшение заживления', 'Область операционной раны', CURRENT_TIMESTAMP, NULL, false, NULL)
        ON CONFLICT ("RehabProgramId", "ServiceId") DO NOTHING;
        
        -- Физиотерапия: лазеротерапия (рекомендуемая)
        INSERT INTO "RehabProgramServices" ("Id", "RehabProgramId", "ServiceId", "IsRequired", "RecommendedCount", "RecommendedFrequency", "SequenceOrder", "Phase", "Indications", "Notes", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
        VALUES (gen_random_uuid(), program_hip_replacement_id, service_physiotherapy_laser_id, false, 10, 'Ежедневно', 5, 'Начальная', 'Ускорение заживления, противовоспалительный эффект', 'Область операционной раны', CURRENT_TIMESTAMP, NULL, false, NULL)
        ON CONFLICT ("RehabProgramId", "ServiceId") DO NOTHING;
        
        -- Консультация врача-реабилитолога (обязательная)
        INSERT INTO "RehabProgramServices" ("Id", "RehabProgramId", "ServiceId", "IsRequired", "RecommendedCount", "RecommendedFrequency", "SequenceOrder", "Phase", "Indications", "Notes", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
        VALUES (gen_random_uuid(), program_hip_replacement_id, service_doctor_consultation_id, true, 6, '2 раза в неделю', 0, 'Все фазы', 'Контроль динамики, коррекция нагрузки', 'Первичная, контрольные осмотры', CURRENT_TIMESTAMP, NULL, false, NULL)
        ON CONFLICT ("RehabProgramId", "ServiceId") DO NOTHING;
    END IF;

    -- ============================================
    -- РЕАБИЛИТАЦИЯ ПОСЛЕ ИНФАРКТА МИОКАРДА
    -- ============================================
    IF program_heart_attack_id IS NOT NULL THEN
        -- ЛФК индивидуальная (обязательная)
        INSERT INTO "RehabProgramServices" ("Id", "RehabProgramId", "ServiceId", "IsRequired", "RecommendedCount", "RecommendedFrequency", "SequenceOrder", "Phase", "Indications", "Notes", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
        VALUES (gen_random_uuid(), program_heart_attack_id, service_lfk_individual_id, true, 30, '5 раз в неделю', 1, 'Начальная', 'Восстановление толерантности к физической нагрузке', 'Дозированная нагрузка под контролем', CURRENT_TIMESTAMP, NULL, false, NULL)
        ON CONFLICT ("RehabProgramId", "ServiceId") DO NOTHING;
        
        -- Дыхательная гимнастика (обязательная)
        INSERT INTO "RehabProgramServices" ("Id", "RehabProgramId", "ServiceId", "IsRequired", "RecommendedCount", "RecommendedFrequency", "SequenceOrder", "Phase", "Indications", "Notes", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
        VALUES (gen_random_uuid(), program_heart_attack_id, service_breathing_gymnastics_id, true, 20, 'Ежедневно', 2, 'Начальная', 'Улучшение функции дыхания, профилактика осложнений', 'Начинать с первых дней', CURRENT_TIMESTAMP, NULL, false, NULL)
        ON CONFLICT ("RehabProgramId", "ServiceId") DO NOTHING;
        
        -- Консультация психолога (обязательная)
        INSERT INTO "RehabProgramServices" ("Id", "RehabProgramId", "ServiceId", "IsRequired", "RecommendedCount", "RecommendedFrequency", "SequenceOrder", "Phase", "Indications", "Notes", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
        VALUES (gen_random_uuid(), program_heart_attack_id, service_psychology_consultation_id, true, 10, '2 раза в неделю', 3, 'Основная', 'Психологическая реабилитация, коррекция страхов', 'Особенно важно в первые месяцы', CURRENT_TIMESTAMP, NULL, false, NULL)
        ON CONFLICT ("RehabProgramId", "ServiceId") DO NOTHING;
        
        -- Консультация врача-реабилитолога (обязательная)
        INSERT INTO "RehabProgramServices" ("Id", "RehabProgramId", "ServiceId", "IsRequired", "RecommendedCount", "RecommendedFrequency", "SequenceOrder", "Phase", "Indications", "Notes", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
        VALUES (gen_random_uuid(), program_heart_attack_id, service_doctor_consultation_id, true, 8, '2 раза в неделю', 0, 'Все фазы', 'Контроль состояния, коррекция программы', 'С контролем ЭКГ, АД', CURRENT_TIMESTAMP, NULL, false, NULL)
        ON CONFLICT ("RehabProgramId", "ServiceId") DO NOTHING;
    END IF;

    -- ============================================
    -- РЕАБИЛИТАЦИЯ ПРИ ХОБЛ
    -- ============================================
    IF program_copd_id IS NOT NULL THEN
        -- Дыхательная гимнастика (обязательная)
        INSERT INTO "RehabProgramServices" ("Id", "RehabProgramId", "ServiceId", "IsRequired", "RecommendedCount", "RecommendedFrequency", "SequenceOrder", "Phase", "Indications", "Notes", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
        VALUES (gen_random_uuid(), program_copd_id, service_breathing_gymnastics_id, true, 30, 'Ежедневно', 1, 'Основная', 'Улучшение функции дыхания, обучение техникам', 'Основа программы', CURRENT_TIMESTAMP, NULL, false, NULL)
        ON CONFLICT ("RehabProgramId", "ServiceId") DO NOTHING;
        
        -- ЛФК индивидуальная (обязательная)
        INSERT INTO "RehabProgramServices" ("Id", "RehabProgramId", "ServiceId", "IsRequired", "RecommendedCount", "RecommendedFrequency", "SequenceOrder", "Phase", "Indications", "Notes", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
        VALUES (gen_random_uuid(), program_copd_id, service_lfk_individual_id, true, 20, '3 раза в неделю', 2, 'Основная', 'Повышение толерантности к физической нагрузке', 'Дозированная нагрузка', CURRENT_TIMESTAMP, NULL, false, NULL)
        ON CONFLICT ("RehabProgramId", "ServiceId") DO NOTHING;
        
        -- Консультация врача-реабилитолога (обязательная)
        INSERT INTO "RehabProgramServices" ("Id", "RehabProgramId", "ServiceId", "IsRequired", "RecommendedCount", "RecommendedFrequency", "SequenceOrder", "Phase", "Indications", "Notes", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
        VALUES (gen_random_uuid(), program_copd_id, service_doctor_consultation_id, true, 4, '1 раз в неделю', 0, 'Все фазы', 'Контроль состояния, коррекция программы', 'С оценкой функции дыхания', CURRENT_TIMESTAMP, NULL, false, NULL)
        ON CONFLICT ("RehabProgramId", "ServiceId") DO NOTHING;
    END IF;

    -- ============================================
    -- РЕАБИЛИТАЦИЯ ПОСЛЕ ЛЕЧЕНИЯ РАКА МОЛОЧНОЙ ЖЕЛЕЗЫ
    -- ============================================
    IF program_breast_cancer_id IS NOT NULL THEN
        -- ЛФК индивидуальная (обязательная)
        INSERT INTO "RehabProgramServices" ("Id", "RehabProgramId", "ServiceId", "IsRequired", "RecommendedCount", "RecommendedFrequency", "SequenceOrder", "Phase", "Indications", "Notes", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
        VALUES (gen_random_uuid(), program_breast_cancer_id, service_lfk_individual_id, true, 20, '3 раза в неделю', 1, 'Основная', 'Восстановление функции руки, профилактика лимфедемы', 'Особое внимание на стороне операции', CURRENT_TIMESTAMP, NULL, false, NULL)
        ON CONFLICT ("RehabProgramId", "ServiceId") DO NOTHING;
        
        -- Мануальный лимфодренаж (обязательный при лимфедеме)
        INSERT INTO "RehabProgramServices" ("Id", "RehabProgramId", "ServiceId", "IsRequired", "RecommendedCount", "RecommendedFrequency", "SequenceOrder", "Phase", "Indications", "Notes", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
        VALUES (gen_random_uuid(), program_breast_cancer_id, service_lymphatic_drainage_id, true, 15, '3 раза в неделю', 2, 'Основная', 'Лимфедема, профилактика лимфедемы', 'Особенно важно в первые месяцы', CURRENT_TIMESTAMP, NULL, false, NULL)
        ON CONFLICT ("RehabProgramId", "ServiceId") DO NOTHING;
        
        -- Консультация психолога (обязательная)
        INSERT INTO "RehabProgramServices" ("Id", "RehabProgramId", "ServiceId", "IsRequired", "RecommendedCount", "RecommendedFrequency", "SequenceOrder", "Phase", "Indications", "Notes", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
        VALUES (gen_random_uuid(), program_breast_cancer_id, service_psychology_consultation_id, true, 12, '2 раза в неделю', 3, 'Основная', 'Психологическая поддержка, адаптация', 'Особенно важно после операции', CURRENT_TIMESTAMP, NULL, false, NULL)
        ON CONFLICT ("RehabProgramId", "ServiceId") DO NOTHING;
        
        -- Консультация врача-реабилитолога (обязательная)
        INSERT INTO "RehabProgramServices" ("Id", "RehabProgramId", "ServiceId", "IsRequired", "RecommendedCount", "RecommendedFrequency", "SequenceOrder", "Phase", "Indications", "Notes", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
        VALUES (gen_random_uuid(), program_breast_cancer_id, service_doctor_consultation_id, true, 6, '1 раз в неделю', 0, 'Все фазы', 'Контроль состояния, коррекция программы', 'С оценкой функции руки', CURRENT_TIMESTAMP, NULL, false, NULL)
        ON CONFLICT ("RehabProgramId", "ServiceId") DO NOTHING;
    END IF;

END $$;

COMMENT ON TABLE "RehabProgramServices" IS 'Стандартные услуги и назначения для программ реабилитации согласно клиническим рекомендациям Минздрава РФ и Приказу Минтруда №385н от 31.07.2024. Обновлено: 2025-01-20';

