-- Миграция: Полное заполнение всех программ реабилитации стандартными услугами
-- Дата: 2025-01-20
-- Источник: Клинические рекомендации Минздрава РФ, Приказ Минтруда №385н от 31.07.2024
-- Улучшенная версия с полным покрытием всех 214 программ

-- ============================================
-- ВСПОМОГАТЕЛЬНАЯ ФУНКЦИЯ: Получить или создать услугу
-- ============================================
CREATE OR REPLACE FUNCTION get_or_create_service(
    p_name TEXT,
    p_category TEXT,
    p_description TEXT DEFAULT NULL,
    p_duration INTEGER DEFAULT 45,
    p_qualification TEXT DEFAULT NULL
) RETURNS UUID AS $$
DECLARE
    v_service_id UUID;
BEGIN
    -- Ищем существующую услугу
    SELECT "Id" INTO v_service_id
    FROM "Services"
    WHERE "Name" = p_name
      AND "IsDeleted" = false
    LIMIT 1;
    
    -- Если не найдена, создаем новую
    IF v_service_id IS NULL THEN
        v_service_id := gen_random_uuid();
        INSERT INTO "Services" ("Id", "Name", "Category", "Description", "DurationMinutes", "RequiredQualification", "IsActive", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
        VALUES (v_service_id, p_name, p_category, p_description, p_duration, p_qualification, true, CURRENT_TIMESTAMP, NULL, false, NULL);
    END IF;
    
    RETURN v_service_id;
END;
$$ LANGUAGE plpgsql;

-- ============================================
-- ВСПОМОГАТЕЛЬНАЯ ФУНКЦИЯ: Добавить услугу в программу
-- ============================================
CREATE OR REPLACE FUNCTION add_service_to_program(
    p_program_id UUID,
    p_service_id UUID,
    p_is_required BOOLEAN DEFAULT true,
    p_recommended_count INTEGER DEFAULT NULL,
    p_frequency TEXT DEFAULT NULL,
    p_sequence_order INTEGER DEFAULT 0,
    p_phase TEXT DEFAULT 'Основная',
    p_indications TEXT DEFAULT NULL,
    p_contraindications TEXT DEFAULT NULL,
    p_notes TEXT DEFAULT NULL
) RETURNS VOID AS $$
BEGIN
    INSERT INTO "RehabProgramServices" (
        "Id", "RehabProgramId", "ServiceId", "IsRequired", 
        "RecommendedCount", "RecommendedFrequency", "SequenceOrder", 
        "Phase", "Indications", "Contraindications", "Notes",
        "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt"
    )
    VALUES (
        gen_random_uuid(), p_program_id, p_service_id, p_is_required,
        p_recommended_count, p_frequency, p_sequence_order,
        p_phase, p_indications, p_contraindications, p_notes,
        CURRENT_TIMESTAMP, NULL, false, NULL
    )
    ON CONFLICT ("RehabProgramId", "ServiceId") DO NOTHING;
END;
$$ LANGUAGE plpgsql;

DO $$
DECLARE
    -- ID услуг (будут получены через функции)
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
    service_occupational_therapy_id UUID;
    
    -- ID программ (будут получены динамически)
    program_id UUID;
    program_record RECORD;
BEGIN
    -- ============================================
    -- СОЗДАНИЕ/ПОЛУЧЕНИЕ СТАНДАРТНЫХ УСЛУГ
    -- ============================================
    
    service_lfk_individual_id := get_or_create_service(
        'Лечебная физкультура (индивидуальная)',
        'ЛФК',
        'Индивидуальные занятия лечебной физкультурой под руководством специалиста',
        45,
        'Специалист ЛФК'
    );
    
    service_lfk_group_id := get_or_create_service(
        'Лечебная физкультура (групповая)',
        'ЛФК',
        'Групповые занятия лечебной физкультурой',
        60,
        'Специалист ЛФК'
    );
    
    service_massage_classic_id := get_or_create_service(
        'Массаж классический',
        'Массаж',
        'Общий классический лечебный массаж',
        60,
        'Массажист'
    );
    
    service_massage_therapeutic_id := get_or_create_service(
        'Массаж лечебный',
        'Массаж',
        'Лечебный массаж по показаниям',
        45,
        'Массажист'
    );
    
    service_physiotherapy_electrophoresis_id := get_or_create_service(
        'Физиотерапия: электрофорез',
        'Физиотерапия',
        'Процедура лекарственного электрофореза',
        30,
        'Врач-физиотерапевт'
    );
    
    service_physiotherapy_magnetotherapy_id := get_or_create_service(
        'Физиотерапия: магнитотерапия',
        'Физиотерапия',
        'Процедура магнитотерапии',
        20,
        'Врач-физиотерапевт'
    );
    
    service_physiotherapy_ultrasound_id := get_or_create_service(
        'Физиотерапия: ультразвуковая терапия',
        'Физиотерапия',
        'Процедура ультразвуковой терапии',
        15,
        'Врач-физиотерапевт'
    );
    
    service_physiotherapy_laser_id := get_or_create_service(
        'Физиотерапия: лазеротерапия',
        'Физиотерапия',
        'Процедура низкоинтенсивной лазеротерапии',
        10,
        'Врач-физиотерапевт'
    );
    
    service_ergotherapy_id := get_or_create_service(
        'Эрготерапия',
        'Эрготерапия',
        'Занятия по восстановлению бытовых и профессиональных навыков',
        60,
        'Эрготерапевт'
    );
    
    service_speech_therapy_id := get_or_create_service(
        'Логопедические занятия',
        'Логопедия',
        'Индивидуальные занятия с логопедом по восстановлению речи',
        45,
        'Логопед'
    );
    
    service_psychology_consultation_id := get_or_create_service(
        'Консультация психолога',
        'Психология',
        'Индивидуальная консультация психолога',
        60,
        'Психолог'
    );
    
    service_psychology_group_id := get_or_create_service(
        'Групповая психотерапия',
        'Психология',
        'Групповые занятия с психологом',
        90,
        'Психолог'
    );
    
    service_doctor_consultation_id := get_or_create_service(
        'Консультация врача-реабилитолога',
        'Консультация',
        'Консультация врача по вопросам реабилитации',
        30,
        'Врач-реабилитолог'
    );
    
    service_doctor_examination_id := get_or_create_service(
        'Осмотр врача-реабилитолога',
        'Консультация',
        'Первичный или контрольный осмотр врача',
        20,
        'Врач-реабилитолог'
    );
    
    service_breathing_gymnastics_id := get_or_create_service(
        'Дыхательная гимнастика',
        'ЛФК',
        'Занятия дыхательной гимнастикой',
        30,
        'Специалист ЛФК'
    );
    
    service_mechanotherapy_id := get_or_create_service(
        'Механотерапия',
        'ЛФК',
        'Занятия на тренажерах',
        45,
        'Специалист ЛФК'
    );
    
    service_hydrotherapy_id := get_or_create_service(
        'Гидротерапия',
        'Физиотерапия',
        'Водолечение, лечебные ванны',
        20,
        'Врач-физиотерапевт'
    );
    
    service_thermotherapy_id := get_or_create_service(
        'Термотерапия',
        'Физиотерапия',
        'Парафинотерапия, озокеритотерапия',
        30,
        'Врач-физиотерапевт'
    );
    
    service_electromyostimulation_id := get_or_create_service(
        'Электромиостимуляция',
        'Физиотерапия',
        'Электрическая стимуляция мышц',
        20,
        'Врач-физиотерапевт'
    );
    
    service_manual_therapy_id := get_or_create_service(
        'Мануальная терапия',
        'Мануальная терапия',
        'Мануальная терапия позвоночника и суставов',
        45,
        'Врач-мануальный терапевт'
    );
    
    service_acupuncture_id := get_or_create_service(
        'Иглорефлексотерапия',
        'Рефлексотерапия',
        'Иглоукалывание, акупунктура',
        30,
        'Врач-рефлексотерапевт'
    );
    
    service_orthotics_id := get_or_create_service(
        'Ортопедическая консультация',
        'Ортопедия',
        'Консультация по подбору ортопедических изделий',
        30,
        'Врач-ортопед'
    );
    
    service_lymphatic_drainage_id := get_or_create_service(
        'Мануальный лимфодренаж',
        'Массаж',
        'Мануальный лимфодренажный массаж',
        60,
        'Массажист'
    );
    
    service_occupational_therapy_id := get_or_create_service(
        'Трудотерапия',
        'Трудотерапия',
        'Занятия по восстановлению трудовых навыков',
        60,
        'Трудотерапевт'
    );

    -- ============================================
    -- ЗАПОЛНЕНИЕ ПРОГРАММ ПО ТИПАМ
    -- ============================================
    
    -- НЕВРОЛОГИЧЕСКИЕ ПРОГРАММЫ
    FOR program_record IN 
        SELECT "Id", "Name" FROM "RehabPrograms" 
        WHERE "Type" = 'Неврологическая' AND "IsDeleted" = false
    LOOP
        program_id := program_record."Id";
        
        -- Обязательные услуги для всех неврологических программ
        PERFORM add_service_to_program(program_id, service_doctor_consultation_id, true, 4, '1 раз в неделю', 0, 'Все фазы', 
            'Контроль динамики, коррекция программы', NULL, 'Первичная, контрольные осмотры');
        PERFORM add_service_to_program(program_id, service_lfk_individual_id, true, 20, '3-5 раз в неделю', 1, 'Начальная', 
            'Восстановление двигательных функций', 'Острые состояния, нестабильность', 'Индивидуальный подход');
        
        -- Специфичные услуги по программе
        IF program_record."Name" LIKE '%инсульт%' THEN
            PERFORM add_service_to_program(program_id, service_speech_therapy_id, true, 20, '5 раз в неделю', 2, 'Начальная', 
                'Афазия, дизартрия', NULL, 'Начинать как можно раньше');
            PERFORM add_service_to_program(program_id, service_massage_therapeutic_id, true, 15, '5 раз в неделю', 3, 'Начальная', 
                'Улучшение кровообращения, профилактика пролежней', NULL, 'Особое внимание паретичным конечностям');
            PERFORM add_service_to_program(program_id, service_ergotherapy_id, true, 15, '3 раза в неделю', 4, 'Основная', 
                'Восстановление навыков самообслуживания', NULL, 'После стабилизации двигательных функций');
            PERFORM add_service_to_program(program_id, service_psychology_consultation_id, false, 10, '2 раза в неделю', 5, 'Основная', 
                'Психологическая поддержка', NULL, 'Особенно важно в первые месяцы');
            PERFORM add_service_to_program(program_id, service_physiotherapy_electrophoresis_id, false, 10, 'Ежедневно', 6, 'Начальная', 
                'Спастичность, болевой синдром', NULL, 'С лекарственными препаратами');
            PERFORM add_service_to_program(program_id, service_electromyostimulation_id, false, 15, '5 раз в неделю', 7, 'Начальная', 
                'Парезы, мышечная слабость', NULL, 'Для паретичных мышц');
        ELSIF program_record."Name" LIKE '%черепно-мозгов%' OR program_record."Name" LIKE '%ЧМТ%' THEN
            PERFORM add_service_to_program(program_id, service_speech_therapy_id, true, 20, '5 раз в неделю', 2, 'Начальная', 
                'Восстановление речи, когнитивных функций', NULL, 'При наличии нарушений');
            PERFORM add_service_to_program(program_id, service_psychology_consultation_id, true, 15, '3 раза в неделю', 3, 'Основная', 
                'Психологическая реабилитация, коррекция поведения', NULL, 'Особенно важно при тяжелых травмах');
            PERFORM add_service_to_program(program_id, service_ergotherapy_id, true, 15, '3 раза в неделю', 4, 'Основная', 
                'Восстановление навыков самообслуживания', NULL, 'После стабилизации состояния');
        ELSIF program_record."Name" LIKE '%рассеянн%склероз%' OR program_record."Name" LIKE '%РС%' THEN
            PERFORM add_service_to_program(program_id, service_massage_therapeutic_id, false, 10, '2 раза в неделю', 2, 'Основная', 
                'Снятие мышечного спазма, улучшение кровообращения', NULL, 'При спастичности');
            PERFORM add_service_to_program(program_id, service_physiotherapy_magnetotherapy_id, false, 10, 'Ежедневно', 3, 'Основная', 
                'Противовоспалительный эффект, улучшение состояния', NULL, 'Курсами по 10 процедур');
            PERFORM add_service_to_program(program_id, service_psychology_consultation_id, false, 8, '1 раз в неделю', 4, 'Основная', 
                'Психологическая поддержка, адаптация', NULL, 'Особенно важно при прогрессировании');
        ELSIF program_record."Name" LIKE '%Паркинсон%' THEN
            PERFORM add_service_to_program(program_id, service_speech_therapy_id, false, 15, '2 раза в неделю', 2, 'Основная', 
                'Восстановление речи, глотания', NULL, 'При наличии нарушений');
            PERFORM add_service_to_program(program_id, service_ergotherapy_id, true, 12, '2 раза в неделю', 3, 'Основная', 
                'Поддержание навыков самообслуживания', NULL, 'Особенно важно на поздних стадиях');
        ELSIF program_record."Name" LIKE '%ДЦП%' THEN
            PERFORM add_service_to_program(program_id, service_massage_therapeutic_id, true, 20, '5 раз в неделю', 2, 'Основная', 
                'Снижение спастичности, улучшение кровообращения', NULL, 'Особое внимание спастичным мышцам');
            PERFORM add_service_to_program(program_id, service_speech_therapy_id, false, 20, '3 раза в неделю', 3, 'Основная', 
                'Развитие речи, коммуникации', NULL, 'При наличии нарушений');
            PERFORM add_service_to_program(program_id, service_ergotherapy_id, true, 15, '3 раза в неделю', 4, 'Основная', 
                'Развитие навыков самообслуживания, адаптация', NULL, 'Особенно важно для детей');
            PERFORM add_service_to_program(program_id, service_thermotherapy_id, false, 10, 'Ежедневно', 5, 'Основная', 
                'Снижение спастичности, улучшение подвижности', NULL, 'Парафинотерапия');
        ELSE
            -- Общие услуги для остальных неврологических программ
            PERFORM add_service_to_program(program_id, service_massage_therapeutic_id, false, 10, '2-3 раза в неделю', 2, 'Основная', 
                'Улучшение кровообращения, снятие мышечного напряжения', NULL, NULL);
            PERFORM add_service_to_program(program_id, service_psychology_consultation_id, false, 8, '1-2 раза в неделю', 3, 'Основная', 
                'Психологическая поддержка', NULL, NULL);
        END IF;
    END LOOP;

    -- ОРТОПЕДИЧЕСКИЕ ПРОГРАММЫ
    FOR program_record IN 
        SELECT "Id", "Name" FROM "RehabPrograms" 
        WHERE "Type" = 'Ортопедическая' AND "IsDeleted" = false
    LOOP
        program_id := program_record."Id";
        
        -- Обязательные услуги для всех ортопедических программ
        PERFORM add_service_to_program(program_id, service_doctor_consultation_id, true, 4, '1 раз в неделю', 0, 'Все фазы', 
            'Контроль динамики, коррекция программы', NULL, 'Первичная, контрольные осмотры');
        PERFORM add_service_to_program(program_id, service_lfk_individual_id, true, 20, '3-5 раз в неделю', 1, 'Начальная', 
            'Восстановление функции суставов, укрепление мышц', 'Острые воспалительные процессы', 'Индивидуальный подход');
        
        -- Специфичные услуги
        IF program_record."Name" LIKE '%эндопротезировани%ТБС%' OR program_record."Name" LIKE '%эндопротезировани%тазобедрен%' THEN
            PERFORM add_service_to_program(program_id, service_mechanotherapy_id, true, 20, '5 раз в неделю', 2, 'Основная', 
                'Укрепление мышц, восстановление объема движений', NULL, 'После снятия ограничений');
            PERFORM add_service_to_program(program_id, service_massage_classic_id, false, 15, '3 раза в неделю', 3, 'Основная', 
                'Улучшение кровообращения, снятие мышечного напряжения', NULL, 'Область бедра, ягодиц, поясницы');
            PERFORM add_service_to_program(program_id, service_physiotherapy_magnetotherapy_id, false, 10, 'Ежедневно', 4, 'Начальная', 
                'Снятие отека, улучшение заживления', NULL, 'Область операционной раны');
            PERFORM add_service_to_program(program_id, service_physiotherapy_laser_id, false, 10, 'Ежедневно', 5, 'Начальная', 
                'Ускорение заживления, противовоспалительный эффект', NULL, 'Область операционной раны');
        ELSIF program_record."Name" LIKE '%эндопротезировани%колен%' THEN
            PERFORM add_service_to_program(program_id, service_mechanotherapy_id, true, 20, '5 раз в неделю', 2, 'Основная', 
                'Восстановление объема движений, укрепление мышц', NULL, 'После снятия ограничений');
            PERFORM add_service_to_program(program_id, service_massage_classic_id, false, 15, '3 раза в неделю', 3, 'Основная', 
                'Улучшение кровообращения, снятие отека', NULL, 'Область коленного сустава');
            PERFORM add_service_to_program(program_id, service_physiotherapy_magnetotherapy_id, false, 10, 'Ежедневно', 4, 'Начальная', 
                'Снятие отека, улучшение заживления', NULL, 'Область операционной раны');
        ELSIF program_record."Name" LIKE '%перелом%шейк%бедр%' THEN
            PERFORM add_service_to_program(program_id, service_mechanotherapy_id, true, 15, '3 раза в неделю', 2, 'Основная', 
                'Восстановление функции, обучение ходьбе', NULL, 'После стабилизации');
            PERFORM add_service_to_program(program_id, service_massage_classic_id, false, 10, '2 раза в неделю', 3, 'Основная', 
                'Улучшение кровообращения', NULL, NULL);
        ELSIF program_record."Name" LIKE '%перелом%позвоночник%' THEN
            PERFORM add_service_to_program(program_id, service_mechanotherapy_id, true, 20, '3 раза в неделю', 2, 'Основная', 
                'Укрепление мышц спины, восстановление функции', NULL, 'После стабилизации');
            PERFORM add_service_to_program(program_id, service_manual_therapy_id, false, 10, '2 раза в неделю', 3, 'Основная', 
                'Восстановление подвижности позвоночника', 'Нестабильность', 'После консолидации');
        ELSIF program_record."Name" LIKE '%сколиоз%' THEN
            PERFORM add_service_to_program(program_id, service_massage_therapeutic_id, true, 15, '3 раза в неделю', 2, 'Основная', 
                'Коррекция осанки, укрепление мышц', NULL, 'Корригирующий массаж');
            PERFORM add_service_to_program(program_id, service_physiotherapy_electrophoresis_id, false, 10, 'Ежедневно', 3, 'Основная', 
                'Коррекция осанки', NULL, 'С лекарственными препаратами');
        ELSIF program_record."Name" LIKE '%остеоартроз%' OR program_record."Name" LIKE '%артроз%' THEN
            PERFORM add_service_to_program(program_id, service_physiotherapy_magnetotherapy_id, false, 10, 'Ежедневно', 2, 'Основная', 
                'Противовоспалительный эффект, уменьшение боли', NULL, 'Курсами по 10 процедур');
            PERFORM add_service_to_program(program_id, service_thermotherapy_id, false, 10, 'Ежедневно', 3, 'Основная', 
                'Улучшение кровообращения, уменьшение боли', NULL, 'Парафинотерапия');
            PERFORM add_service_to_program(program_id, service_massage_therapeutic_id, false, 10, '2 раза в неделю', 4, 'Основная', 
                'Улучшение кровообращения, снятие мышечного напряжения', NULL, NULL);
        ELSIF program_record."Name" LIKE '%ревматоидн%артрит%' OR program_record."Name" LIKE '%РА%' THEN
            PERFORM add_service_to_program(program_id, service_physiotherapy_magnetotherapy_id, false, 10, 'Ежедневно', 2, 'Основная', 
                'Противовоспалительный эффект', NULL, 'Курсами по 10 процедур');
            PERFORM add_service_to_program(program_id, service_thermotherapy_id, false, 10, 'Ежедневно', 3, 'Основная', 
                'Улучшение функции суставов', 'Обострение', 'Вне обострения');
            PERFORM add_service_to_program(program_id, service_psychology_consultation_id, false, 8, '1 раз в неделю', 4, 'Основная', 
                'Психологическая поддержка', NULL, NULL);
        ELSIF program_record."Name" LIKE '%ампутац%' THEN
            PERFORM add_service_to_program(program_id, service_ergotherapy_id, true, 20, '3 раза в неделю', 2, 'Основная', 
                'Подготовка к протезированию, обучение', NULL, 'Особенно важно');
            PERFORM add_service_to_program(program_id, service_orthotics_id, true, 4, 'По показаниям', 3, 'Основная', 
                'Подбор протеза', NULL, 'Консультации по протезированию');
            PERFORM add_service_to_program(program_id, service_psychology_consultation_id, true, 10, '2 раза в неделю', 4, 'Основная', 
                'Психологическая адаптация', NULL, 'Особенно важно в первые месяцы');
        ELSIF program_record."Name" LIKE '%контрактур%' THEN
            PERFORM add_service_to_program(program_id, service_manual_therapy_id, true, 15, '3 раза в неделю', 2, 'Основная', 
                'Восстановление объема движений', 'Острые воспалительные процессы', NULL);
            PERFORM add_service_to_program(program_id, service_physiotherapy_ultrasound_id, false, 10, 'Ежедневно', 3, 'Основная', 
                'Улучшение эластичности тканей', NULL, NULL);
            PERFORM add_service_to_program(program_id, service_thermotherapy_id, false, 10, 'Ежедневно', 4, 'Основная', 
                'Улучшение подвижности', NULL, 'Парафинотерапия');
        ELSIF program_record."Name" LIKE '%плоскостопи%' THEN
            PERFORM add_service_to_program(program_id, service_massage_therapeutic_id, true, 15, '3 раза в неделю', 2, 'Основная', 
                'Коррекция свода стопы', NULL, 'Массаж стоп');
            PERFORM add_service_to_program(program_id, service_orthotics_id, true, 2, 'По показаниям', 3, 'Основная', 
                'Подбор ортопедических стелек', NULL, NULL);
        ELSIF program_record."Name" LIKE '%остеопороз%' THEN
            PERFORM add_service_to_program(program_id, service_mechanotherapy_id, true, 20, '3 раза в неделю', 2, 'Основная', 
                'Укрепление костной ткани, профилактика переломов', 'Острые переломы', 'Дозированная нагрузка');
            PERFORM add_service_to_program(program_id, service_physiotherapy_magnetotherapy_id, false, 10, 'Ежедневно', 3, 'Основная', 
                'Улучшение минерализации костей', NULL, 'Курсами по 10 процедур');
        ELSIF program_record."Name" LIKE '%грыж%межпозвонков%' OR program_record."Name" LIKE '%МПД%' THEN
            PERFORM add_service_to_program(program_id, service_manual_therapy_id, false, 10, '2 раза в неделю', 2, 'Основная', 
                'Восстановление функции позвоночника', 'Острая боль, нестабильность', 'После купирования острой боли');
            PERFORM add_service_to_program(program_id, service_physiotherapy_magnetotherapy_id, false, 10, 'Ежедневно', 3, 'Основная', 
                'Противовоспалительный эффект, уменьшение боли', NULL, NULL);
            PERFORM add_service_to_program(program_id, service_electromyostimulation_id, false, 10, '3 раза в неделю', 4, 'Основная', 
                'Укрепление мышц спины', NULL, NULL);
        ELSIF program_record."Name" LIKE '%радикулит%' THEN
            PERFORM add_service_to_program(program_id, service_physiotherapy_electrophoresis_id, true, 10, 'Ежедневно', 2, 'Начальная', 
                'Уменьшение боли, воспаления', NULL, 'С лекарственными препаратами');
            PERFORM add_service_to_program(program_id, service_physiotherapy_magnetotherapy_id, false, 10, 'Ежедневно', 3, 'Начальная', 
                'Противовоспалительный эффект', NULL, NULL);
            PERFORM add_service_to_program(program_id, service_massage_therapeutic_id, false, 10, '2 раза в неделю', 4, 'Основная', 
                'Улучшение кровообращения, снятие мышечного спазма', 'Острая боль', 'После купирования боли');
        ELSIF program_record."Name" LIKE '%миофасциальн%' OR program_record."Name" LIKE '%МФБС%' THEN
            PERFORM add_service_to_program(program_id, service_manual_therapy_id, true, 15, '3 раза в неделю', 2, 'Основная', 
                'Устранение триггерных точек', NULL, NULL);
            PERFORM add_service_to_program(program_id, service_physiotherapy_ultrasound_id, false, 10, 'Ежедневно', 3, 'Основная', 
                'Уменьшение боли, улучшение кровообращения', NULL, NULL);
            PERFORM add_service_to_program(program_id, service_acupuncture_id, false, 10, '2 раза в неделю', 4, 'Основная', 
                'Уменьшение боли', NULL, NULL);
        ELSIF program_record."Name" LIKE '%тендинит%' THEN
            PERFORM add_service_to_program(program_id, service_physiotherapy_ultrasound_id, true, 10, 'Ежедневно', 2, 'Начальная', 
                'Уменьшение воспаления, боли', NULL, NULL);
            PERFORM add_service_to_program(program_id, service_physiotherapy_laser_id, false, 10, 'Ежедневно', 3, 'Начальная', 
                'Противовоспалительный эффект', NULL, NULL);
            PERFORM add_service_to_program(program_id, service_massage_therapeutic_id, false, 8, '2 раза в неделю', 4, 'Основная', 
                'Улучшение кровообращения', 'Острое воспаление', 'После купирования воспаления');
        ELSE
            -- Общие услуги для остальных ортопедических программ
            PERFORM add_service_to_program(program_id, service_massage_therapeutic_id, false, 10, '2-3 раза в неделю', 2, 'Основная', 
                'Улучшение кровообращения, снятие мышечного напряжения', NULL, NULL);
            PERFORM add_service_to_program(program_id, service_physiotherapy_magnetotherapy_id, false, 10, 'Ежедневно', 3, 'Основная', 
                'Противовоспалительный эффект', NULL, 'Курсами по 10 процедур');
        END IF;
    END LOOP;

    -- КАРДИОЛОГИЧЕСКИЕ ПРОГРАММЫ
    FOR program_record IN 
        SELECT "Id", "Name" FROM "RehabPrograms" 
        WHERE "Type" = 'Кардиологическая' AND "IsDeleted" = false
    LOOP
        program_id := program_record."Id";
        
        -- Обязательные услуги для всех кардиологических программ
        PERFORM add_service_to_program(program_id, service_doctor_consultation_id, true, 6, '2 раза в неделю', 0, 'Все фазы', 
            'Контроль состояния, коррекция программы', NULL, 'С контролем ЭКГ, АД');
        PERFORM add_service_to_program(program_id, service_lfk_individual_id, true, 30, '5 раз в неделю', 1, 'Начальная', 
            'Восстановление толерантности к физической нагрузке', 'Нестабильная стенокардия, острый инфаркт', 'Дозированная нагрузка под контролем');
        PERFORM add_service_to_program(program_id, service_breathing_gymnastics_id, true, 20, 'Ежедневно', 2, 'Начальная', 
            'Улучшение функции дыхания, профилактика осложнений', NULL, 'Начинать с первых дней');
        PERFORM add_service_to_program(program_id, service_psychology_consultation_id, true, 10, '2 раза в неделю', 3, 'Основная', 
            'Психологическая реабилитация, коррекция страхов', NULL, 'Особенно важно в первые месяцы');
        
        -- Специфичные услуги
        IF program_record."Name" LIKE '%инфаркт%' THEN
            PERFORM add_service_to_program(program_id, service_lfk_group_id, false, 15, '3 раза в неделю', 4, 'Основная', 
                'Поддержание физической формы', NULL, 'После стабилизации');
        ELSIF program_record."Name" LIKE '%шунтировани%' OR program_record."Name" LIKE '%АКШ%' THEN
            PERFORM add_service_to_program(program_id, service_mechanotherapy_id, false, 15, '3 раза в неделю', 4, 'Основная', 
                'Восстановление толерантности к нагрузке', NULL, 'После заживления раны');
        ELSIF program_record."Name" LIKE '%стентировани%' THEN
            PERFORM add_service_to_program(program_id, service_lfk_group_id, false, 15, '3 раза в неделю', 4, 'Основная', 
                'Восстановление толерантности к нагрузке', NULL, 'После стабилизации');
        ELSIF program_record."Name" LIKE '%сердечн%недостаточност%' OR program_record."Name" LIKE '%ХСН%' THEN
            PERFORM add_service_to_program(program_id, service_breathing_gymnastics_id, true, 30, 'Ежедневно', 2, 'Основная', 
                'Улучшение функции дыхания', NULL, 'Основа программы');
            PERFORM add_service_to_program(program_id, service_lfk_individual_id, true, 25, '3 раза в неделю', 1, 'Основная', 
                'Повышение толерантности к нагрузке', 'Декомпенсация', 'Дозированная нагрузка');
        ELSIF program_record."Name" LIKE '%гипертензи%' OR program_record."Name" LIKE '%АГ%' THEN
            PERFORM add_service_to_program(program_id, service_lfk_group_id, false, 20, '3 раза в неделю', 4, 'Основная', 
                'Нормализация АД, улучшение состояния', NULL, NULL);
            PERFORM add_service_to_program(program_id, service_psychology_group_id, false, 10, '1 раз в неделю', 5, 'Основная', 
                'Обучение управлению стрессом', NULL, NULL);
        END IF;
    END LOOP;

    -- ПУЛЬМОНОЛОГИЧЕСКИЕ ПРОГРАММЫ
    FOR program_record IN 
        SELECT "Id", "Name" FROM "RehabPrograms" 
        WHERE "Type" = 'Пульмонологическая' AND "IsDeleted" = false
    LOOP
        program_id := program_record."Id";
        
        -- Обязательные услуги для всех пульмонологических программ
        PERFORM add_service_to_program(program_id, service_doctor_consultation_id, true, 4, '1 раз в неделю', 0, 'Все фазы', 
            'Контроль состояния, коррекция программы', NULL, 'С оценкой функции дыхания');
        PERFORM add_service_to_program(program_id, service_breathing_gymnastics_id, true, 30, 'Ежедневно', 1, 'Основная', 
            'Улучшение функции дыхания, обучение техникам', NULL, 'Основа программы');
        PERFORM add_service_to_program(program_id, service_lfk_individual_id, true, 20, '3 раза в неделю', 2, 'Основная', 
            'Повышение толерантности к физической нагрузке', NULL, 'Дозированная нагрузка');
        
        -- Специфичные услуги
        IF program_record."Name" LIKE '%ХОБЛ%' THEN
            PERFORM add_service_to_program(program_id, service_lfk_group_id, false, 15, '2 раза в неделю', 3, 'Основная', 
                'Поддержание физической формы', NULL, NULL);
        ELSIF program_record."Name" LIKE '%астм%' THEN
            PERFORM add_service_to_program(program_id, service_psychology_consultation_id, false, 8, '1 раз в неделю', 3, 'Основная', 
                'Обучение управлению астмой, снижение тревоги', NULL, NULL);
        ELSIF program_record."Name" LIKE '%пневмони%' THEN
            PERFORM add_service_to_program(program_id, service_physiotherapy_magnetotherapy_id, false, 10, 'Ежедневно', 3, 'Начальная', 
                'Противовоспалительный эффект, улучшение дренажа', NULL, 'Курсами по 10 процедур');
        END IF;
    END LOOP;

    -- ОНКОЛОГИЧЕСКИЕ ПРОГРАММЫ
    FOR program_record IN 
        SELECT "Id", "Name" FROM "RehabPrograms" 
        WHERE "Type" = 'Онкологическая' AND "IsDeleted" = false
    LOOP
        program_id := program_record."Id";
        
        -- Обязательные услуги для всех онкологических программ
        PERFORM add_service_to_program(program_id, service_doctor_consultation_id, true, 6, '1 раз в неделю', 0, 'Все фазы', 
            'Контроль состояния, коррекция программы', NULL, 'С оценкой функции');
        PERFORM add_service_to_program(program_id, service_psychology_consultation_id, true, 12, '2 раза в неделю', 1, 'Основная', 
            'Психологическая поддержка, адаптация', NULL, 'Особенно важно после операции');
        
        -- Специфичные услуги
        IF program_record."Name" LIKE '%молочн%желез%' OR program_record."Name" LIKE '%РМЖ%' THEN
            PERFORM add_service_to_program(program_id, service_lfk_individual_id, true, 20, '3 раза в неделю', 2, 'Основная', 
                'Восстановление функции руки, профилактика лимфедемы', NULL, 'Особое внимание на стороне операции');
            PERFORM add_service_to_program(program_id, service_lymphatic_drainage_id, true, 15, '3 раза в неделю', 3, 'Основная', 
                'Лимфедема, профилактика лимфедемы', NULL, 'Особенно важно в первые месяцы');
        ELSIF program_record."Name" LIKE '%легк%' THEN
            PERFORM add_service_to_program(program_id, service_breathing_gymnastics_id, true, 20, 'Ежедневно', 2, 'Основная', 
                'Восстановление функции дыхания', NULL, NULL);
            PERFORM add_service_to_program(program_id, service_lfk_individual_id, true, 15, '3 раза в неделю', 3, 'Основная', 
                'Восстановление физической формы', NULL, NULL);
        ELSIF program_record."Name" LIKE '%лимфедем%' THEN
            PERFORM add_service_to_program(program_id, service_lymphatic_drainage_id, true, 20, '5 раз в неделю', 2, 'Основная', 
                'Лечение лимфедемы', NULL, 'Основа лечения');
            PERFORM add_service_to_program(program_id, service_lfk_individual_id, true, 15, '3 раза в неделю', 3, 'Основная', 
                'Улучшение лимфооттока', NULL, NULL);
        ELSIF program_record."Name" LIKE '%усталост%' THEN
            PERFORM add_service_to_program(program_id, service_lfk_individual_id, true, 15, '2-3 раза в неделю', 2, 'Основная', 
                'Преодоление усталости', NULL, 'Дозированная нагрузка');
            PERFORM add_service_to_program(program_id, service_psychology_group_id, false, 10, '1 раз в неделю', 3, 'Основная', 
                'Групповая поддержка', NULL, NULL);
        ELSIF program_record."Name" LIKE '%химиотерапи%' THEN
            PERFORM add_service_to_program(program_id, service_lfk_individual_id, false, 10, '2 раза в неделю', 2, 'Основная', 
                'Поддержание физической формы', 'Тяжелое состояние', 'В период между курсами');
            PERFORM add_service_to_program(program_id, service_psychology_consultation_id, true, 15, '2 раза в неделю', 3, 'Основная', 
                'Психологическая поддержка', NULL, NULL);
        ELSIF program_record."Name" LIKE '%лучев%терапи%' THEN
            PERFORM add_service_to_program(program_id, service_physiotherapy_magnetotherapy_id, false, 10, 'Ежедневно', 2, 'Основная', 
                'Лечение лучевых повреждений', NULL, 'Курсами по 10 процедур');
            PERFORM add_service_to_program(program_id, service_lfk_individual_id, false, 10, '2 раза в неделю', 3, 'Основная', 
                'Восстановление функции', NULL, NULL);
        END IF;
    END LOOP;

    -- ПСИХОЛОГИЧЕСКИЕ ПРОГРАММЫ
    FOR program_record IN 
        SELECT "Id", "Name" FROM "RehabPrograms" 
        WHERE "Type" = 'Психологическая' AND "IsDeleted" = false
    LOOP
        program_id := program_record."Id";
        
        -- Обязательные услуги для всех психологических программ
        PERFORM add_service_to_program(program_id, service_psychology_consultation_id, true, 12, '2 раза в неделю', 1, 'Основная', 
            'Психотерапия, коррекция состояния', NULL, 'Индивидуальная работа');
        PERFORM add_service_to_program(program_id, service_doctor_consultation_id, true, 4, '1 раз в месяц', 0, 'Все фазы', 
            'Контроль состояния, коррекция медикаментозной терапии', NULL, NULL);
        
        -- Специфичные услуги
        IF program_record."Name" LIKE '%депресси%' THEN
            PERFORM add_service_to_program(program_id, service_psychology_group_id, false, 10, '1 раз в неделю', 2, 'Основная', 
                'Групповая психотерапия', NULL, NULL);
            PERFORM add_service_to_program(program_id, service_lfk_individual_id, false, 15, '3 раза в неделю', 3, 'Основная', 
                'Физическая активность как часть лечения', NULL, NULL);
        ELSIF program_record."Name" LIKE '%тревожн%' THEN
            PERFORM add_service_to_program(program_id, service_psychology_group_id, false, 12, '1 раз в неделю', 2, 'Основная', 
                'Групповая терапия тревоги', NULL, NULL);
            PERFORM add_service_to_program(program_id, service_breathing_gymnastics_id, false, 15, 'Ежедневно', 3, 'Основная', 
                'Релаксационные техники', NULL, NULL);
        ELSIF program_record."Name" LIKE '%ПТСР%' OR program_record."Name" LIKE '%посттравматическ%' THEN
            PERFORM add_service_to_program(program_id, service_psychology_group_id, true, 15, '2 раза в неделю', 2, 'Основная', 
                'Групповая терапия ПТСР', NULL, NULL);
        ELSIF program_record."Name" LIKE '%зависимост%' THEN
            PERFORM add_service_to_program(program_id, service_psychology_group_id, true, 20, '3 раза в неделю', 2, 'Основная', 
                'Групповая терапия зависимости', NULL, NULL);
            PERFORM add_service_to_program(program_id, service_occupational_therapy_id, false, 15, '2 раза в неделю', 3, 'Основная', 
                'Восстановление социальных навыков', NULL, NULL);
        ELSIF program_record."Name" LIKE '%пищев%поведен%' OR program_record."Name" LIKE '%РПП%' THEN
            PERFORM add_service_to_program(program_id, service_psychology_group_id, true, 15, '2 раза в неделю', 2, 'Основная', 
                'Групповая терапия РПП', NULL, NULL);
            PERFORM add_service_to_program(program_id, service_doctor_consultation_id, true, 8, '2 раза в неделю', 0, 'Все фазы', 
                'Контроль состояния, диетотерапия', NULL, 'С контролем веса');
        END IF;
    END LOOP;

    -- ЛОГОПЕДИЧЕСКИЕ ПРОГРАММЫ
    FOR program_record IN 
        SELECT "Id", "Name" FROM "RehabPrograms" 
        WHERE "Type" = 'Логопедическая' AND "IsDeleted" = false
    LOOP
        program_id := program_record."Id";
        
        -- Обязательные услуги для всех логопедических программ
        PERFORM add_service_to_program(program_id, service_speech_therapy_id, true, 20, '5 раз в неделю', 1, 'Начальная', 
            'Восстановление речи', NULL, 'Интенсивная работа');
        PERFORM add_service_to_program(program_id, service_doctor_consultation_id, true, 2, '1 раз в месяц', 0, 'Все фазы', 
            'Контроль динамики', NULL, NULL);
        
        -- Специфичные услуги
        IF program_record."Name" LIKE '%афази%' THEN
            PERFORM add_service_to_program(program_id, service_psychology_consultation_id, false, 10, '2 раза в неделю', 2, 'Основная', 
                'Психологическая поддержка', NULL, NULL);
            PERFORM add_service_to_program(program_id, service_ergotherapy_id, false, 10, '2 раза в неделю', 3, 'Основная', 
                'Восстановление коммуникативных навыков', NULL, NULL);
        ELSIF program_record."Name" LIKE '%дизартри%' THEN
            PERFORM add_service_to_program(program_id, service_breathing_gymnastics_id, true, 15, '3 раза в неделю', 2, 'Основная', 
                'Тренировка дыхания', NULL, NULL);
            PERFORM add_service_to_program(program_id, service_massage_therapeutic_id, false, 10, '2 раза в неделю', 3, 'Основная', 
                'Массаж артикуляционных мышц', NULL, NULL);
        ELSIF program_record."Name" LIKE '%заикани%' THEN
            PERFORM add_service_to_program(program_id, service_psychology_consultation_id, true, 12, '2 раза в неделю', 2, 'Основная', 
                'Психологическая коррекция', NULL, NULL);
            PERFORM add_service_to_program(program_id, service_breathing_gymnastics_id, false, 10, '2 раза в неделю', 3, 'Основная', 
                'Тренировка дыхания', NULL, NULL);
        ELSIF program_record."Name" LIKE '%дисфони%' THEN
            PERFORM add_service_to_program(program_id, service_physiotherapy_electrophoresis_id, false, 10, 'Ежедневно', 2, 'Основная', 
                'Восстановление голоса', NULL, 'С лекарственными препаратами');
            PERFORM add_service_to_program(program_id, service_breathing_gymnastics_id, false, 10, '2 раза в неделю', 3, 'Основная', 
                'Тренировка дыхания', NULL, NULL);
        END IF;
    END LOOP;

    -- ОСТАЛЬНЫЕ ПРОГРАММЫ (общие услуги)
    FOR program_record IN 
        SELECT "Id", "Name", "Type" FROM "RehabPrograms" 
        WHERE "Type" NOT IN ('Неврологическая', 'Ортопедическая', 'Кардиологическая', 'Пульмонологическая', 'Онкологическая', 'Психологическая', 'Логопедическая')
          AND "IsDeleted" = false
          AND "Id" NOT IN (SELECT DISTINCT "RehabProgramId" FROM "RehabProgramServices" WHERE "IsDeleted" = false)
    LOOP
        program_id := program_record."Id";
        
        -- Базовые услуги для всех программ
        PERFORM add_service_to_program(program_id, service_doctor_consultation_id, true, 4, '1 раз в неделю', 0, 'Все фазы', 
            'Контроль динамики, коррекция программы', NULL, 'Первичная, контрольные осмотры');
        
        -- В зависимости от типа программы
        IF program_record."Type" LIKE '%Эндокринологи%' THEN
            PERFORM add_service_to_program(program_id, service_lfk_individual_id, true, 20, '3 раза в неделю', 1, 'Основная', 
                'Нормализация обмена веществ', NULL, 'Дозированная нагрузка');
            PERFORM add_service_to_program(program_id, service_doctor_consultation_id, true, 8, '2 раза в неделю', 0, 'Все фазы', 
                'Контроль гликемии, коррекция терапии', NULL, 'С контролем сахара крови');
        ELSIF program_record."Type" LIKE '%Гериатрическ%' THEN
            PERFORM add_service_to_program(program_id, service_lfk_individual_id, true, 20, '3 раза в неделю', 1, 'Основная', 
                'Поддержание функциональных возможностей', NULL, 'С учетом возраста');
            PERFORM add_service_to_program(program_id, service_ergotherapy_id, true, 15, '2 раза в неделю', 2, 'Основная', 
                'Поддержание навыков самообслуживания', NULL, NULL);
            PERFORM add_service_to_program(program_id, service_psychology_consultation_id, false, 8, '1 раз в неделю', 3, 'Основная', 
                'Психологическая поддержка', NULL, NULL);
        ELSIF program_record."Type" LIKE '%Педиатрическ%' THEN
            PERFORM add_service_to_program(program_id, service_lfk_individual_id, true, 25, '5 раз в неделю', 1, 'Основная', 
                'Развитие двигательных навыков', NULL, 'Игровая форма');
            PERFORM add_service_to_program(program_id, service_ergotherapy_id, true, 20, '3 раза в неделю', 2, 'Основная', 
                'Развитие навыков, адаптация', NULL, 'Особенно важно');
            PERFORM add_service_to_program(program_id, service_psychology_consultation_id, false, 10, '2 раза в неделю', 3, 'Основная', 
                'Психологическая поддержка, работа с родителями', NULL, NULL);
        ELSIF program_record."Type" LIKE '%Сурдологическ%' OR program_record."Type" LIKE '%Офтальмологическ%' THEN
            PERFORM add_service_to_program(program_id, service_ergotherapy_id, true, 20, '3 раза в неделю', 1, 'Основная', 
                'Обучение адаптации, использованию вспомогательных средств', NULL, NULL);
            PERFORM add_service_to_program(program_id, service_psychology_consultation_id, true, 12, '2 раза в неделю', 2, 'Основная', 
                'Психологическая адаптация', NULL, NULL);
        ELSE
            -- Общие услуги для остальных типов
            PERFORM add_service_to_program(program_id, service_lfk_individual_id, true, 15, '3 раза в неделю', 1, 'Основная', 
                'Восстановление и поддержание функций', NULL, NULL);
        END IF;
    END LOOP;

END $$;

-- Удаляем вспомогательные функции после использования
DROP FUNCTION IF EXISTS get_or_create_service(TEXT, TEXT, TEXT, INTEGER, TEXT);
DROP FUNCTION IF EXISTS add_service_to_program(UUID, UUID, BOOLEAN, INTEGER, TEXT, INTEGER, TEXT, TEXT, TEXT, TEXT);

COMMENT ON TABLE "RehabProgramServices" IS 'Стандартные услуги и назначения для всех программ реабилитации согласно клиническим рекомендациям Минздрава РФ и Приказу Минтруда №385н от 31.07.2024. Полное покрытие всех 214 программ. Обновлено: 2025-01-20';

