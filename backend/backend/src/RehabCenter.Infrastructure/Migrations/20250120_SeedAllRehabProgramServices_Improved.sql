-- Миграция: Улучшенное заполнение всех программ реабилитации стандартными услугами
-- Дата: 2025-01-20
-- Версия: 2.0 (улучшенная логика и качество)
-- Источник: Клинические рекомендации Минздрава РФ, Приказ Минтруда №385н от 31.07.2024

-- ============================================
-- ВСПОМОГАТЕЛЬНАЯ ФУНКЦИЯ: Получить ID услуги по названию и категории
-- ============================================
CREATE OR REPLACE FUNCTION get_service_id(
    p_name_pattern TEXT,
    p_category_pattern TEXT DEFAULT NULL
) RETURNS UUID AS $$
DECLARE
    v_service_id UUID;
BEGIN
    SELECT "Id" INTO v_service_id
    FROM "Services"
    WHERE "IsDeleted" = false
      AND (
          "Name" ILIKE '%' || p_name_pattern || '%'
          OR (p_category_pattern IS NOT NULL AND "Category" ILIKE '%' || p_category_pattern || '%')
      )
    ORDER BY 
        CASE WHEN "Name" ILIKE '%' || p_name_pattern || '%' THEN 1 ELSE 2 END,
        "Name"
    LIMIT 1;
    
    RETURN v_service_id;
END;
$$ LANGUAGE plpgsql;

-- ============================================
-- ВСПОМОГАТЕЛЬНАЯ ФУНКЦИЯ: Создать услугу если не существует
-- ============================================
CREATE OR REPLACE FUNCTION ensure_service(
    p_name TEXT,
    p_category TEXT,
    p_description TEXT DEFAULT NULL,
    p_duration INTEGER DEFAULT 45,
    p_qualification TEXT DEFAULT NULL
) RETURNS UUID AS $$
DECLARE
    v_service_id UUID;
BEGIN
    -- Ищем точное совпадение
    SELECT "Id" INTO v_service_id
    FROM "Services"
    WHERE "Name" = p_name
      AND "IsDeleted" = false
    LIMIT 1;
    
    -- Если не найдена, создаем
    IF v_service_id IS NULL THEN
        v_service_id := gen_random_uuid();
        INSERT INTO "Services" ("Id", "Name", "Category", "Description", "DurationMinutes", "RequiredQualification", "IsActive", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
        VALUES (v_service_id, p_name, p_category, p_description, p_duration, p_qualification, true, CURRENT_TIMESTAMP, NULL, false, NULL);
    END IF;
    
    RETURN v_service_id;
END;
$$ LANGUAGE plpgsql;

-- ============================================
-- ВСПОМОГАТЕЛЬНАЯ ФУНКЦИЯ: Добавить услугу в программу (с улучшенной логикой)
-- ============================================
CREATE OR REPLACE FUNCTION add_service_to_program_safe(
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
    -- Проверяем, что программа и услуга существуют
    IF p_program_id IS NULL OR p_service_id IS NULL THEN
        RETURN;
    END IF;
    
    -- Добавляем связь, игнорируя дубликаты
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
    ON CONFLICT ("RehabProgramId", "ServiceId") DO UPDATE SET
        "IsRequired" = EXCLUDED."IsRequired",
        "RecommendedCount" = COALESCE(EXCLUDED."RecommendedCount", "RehabProgramServices"."RecommendedCount"),
        "RecommendedFrequency" = COALESCE(EXCLUDED."RecommendedFrequency", "RehabProgramServices"."RecommendedFrequency"),
        "SequenceOrder" = EXCLUDED."SequenceOrder",
        "Phase" = EXCLUDED."Phase",
        "Indications" = COALESCE(EXCLUDED."Indications", "RehabProgramServices"."Indications"),
        "Contraindications" = COALESCE(EXCLUDED."Contraindications", "RehabProgramServices"."Contraindications"),
        "Notes" = COALESCE(EXCLUDED."Notes", "RehabProgramServices"."Notes"),
        "UpdatedAt" = CURRENT_TIMESTAMP;
END;
$$ LANGUAGE plpgsql;

DO $$
DECLARE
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
    
    -- ID программ
    program_id UUID;
    program_record RECORD;
    program_name_lower TEXT;
BEGIN
    -- ============================================
    -- СОЗДАНИЕ/ПОЛУЧЕНИЕ СТАНДАРТНЫХ УСЛУГ
    -- Улучшенная логика: сначала ищем существующие, затем создаем недостающие
    -- ============================================
    
    -- ЛФК
    service_lfk_individual_id := COALESCE(
        get_service_id('ЛФК', 'ЛФК'),
        get_service_id('лечебная физкультура', 'ЛФК'),
        ensure_service('Лечебная физкультура (индивидуальная)', 'ЛФК', 'Индивидуальные занятия лечебной физкультурой под руководством специалиста', 45, 'Специалист ЛФК')
    );
    
    service_lfk_group_id := COALESCE(
        get_service_id('ЛФК группов', 'ЛФК'),
        ensure_service('Лечебная физкультура (групповая)', 'ЛФК', 'Групповые занятия лечебной физкультурой', 60, 'Специалист ЛФК')
    );
    
    service_breathing_gymnastics_id := COALESCE(
        get_service_id('дыхательн', 'ЛФК'),
        ensure_service('Дыхательная гимнастика', 'ЛФК', 'Занятия дыхательной гимнастикой', 30, 'Специалист ЛФК')
    );
    
    service_mechanotherapy_id := COALESCE(
        get_service_id('механотерапия', 'ЛФК'),
        get_service_id('тренажер', 'ЛФК'),
        ensure_service('Механотерапия', 'ЛФК', 'Занятия на тренажерах', 45, 'Специалист ЛФК')
    );
    
    -- Массаж
    service_massage_classic_id := COALESCE(
        get_service_id('массаж классическ', 'Массаж'),
        get_service_id('массаж', 'Массаж'),
        ensure_service('Массаж классический', 'Массаж', 'Общий классический лечебный массаж', 60, 'Массажист')
    );
    
    service_massage_therapeutic_id := COALESCE(
        get_service_id('массаж лечебн', 'Массаж'),
        ensure_service('Массаж лечебный', 'Массаж', 'Лечебный массаж по показаниям', 45, 'Массажист')
    );
    
    service_lymphatic_drainage_id := COALESCE(
        get_service_id('лимфодренаж', 'Массаж'),
        ensure_service('Мануальный лимфодренаж', 'Массаж', 'Мануальный лимфодренажный массаж', 60, 'Массажист')
    );
    
    -- Физиотерапия
    service_physiotherapy_electrophoresis_id := COALESCE(
        get_service_id('электрофорез', 'Физиотерапия'),
        ensure_service('Физиотерапия: электрофорез', 'Физиотерапия', 'Процедура лекарственного электрофореза', 30, 'Врач-физиотерапевт')
    );
    
    service_physiotherapy_magnetotherapy_id := COALESCE(
        get_service_id('магнитотерапия', 'Физиотерапия'),
        ensure_service('Физиотерапия: магнитотерапия', 'Физиотерапия', 'Процедура магнитотерапии', 20, 'Врач-физиотерапевт')
    );
    
    service_physiotherapy_ultrasound_id := COALESCE(
        get_service_id('ультразвук', 'Физиотерапия'),
        ensure_service('Физиотерапия: ультразвуковая терапия', 'Физиотерапия', 'Процедура ультразвуковой терапии', 15, 'Врач-физиотерапевт')
    );
    
    service_physiotherapy_laser_id := COALESCE(
        get_service_id('лазер', 'Физиотерапия'),
        ensure_service('Физиотерапия: лазеротерапия', 'Физиотерапия', 'Процедура низкоинтенсивной лазеротерапии', 10, 'Врач-физиотерапевт')
    );
    
    service_hydrotherapy_id := COALESCE(
        get_service_id('гидротерапия', 'Физиотерапия'),
        ensure_service('Гидротерапия', 'Физиотерапия', 'Водолечение, лечебные ванны', 20, 'Врач-физиотерапевт')
    );
    
    service_thermotherapy_id := COALESCE(
        get_service_id('термотерапия', 'Физиотерапия'),
        get_service_id('парафин', 'Физиотерапия'),
        ensure_service('Термотерапия', 'Физиотерапия', 'Парафинотерапия, озокеритотерапия', 30, 'Врач-физиотерапевт')
    );
    
    service_electromyostimulation_id := COALESCE(
        get_service_id('электромиостимуляция', 'Физиотерапия'),
        ensure_service('Электромиостимуляция', 'Физиотерапия', 'Электрическая стимуляция мышц', 20, 'Врач-физиотерапевт')
    );
    
    -- Другие услуги
    service_ergotherapy_id := COALESCE(
        get_service_id('эрготерапия', 'Эрготерапия'),
        ensure_service('Эрготерапия', 'Эрготерапия', 'Занятия по восстановлению бытовых и профессиональных навыков', 60, 'Эрготерапевт')
    );
    
    service_speech_therapy_id := COALESCE(
        get_service_id('логопед', 'Логопедия'),
        ensure_service('Логопедические занятия', 'Логопедия', 'Индивидуальные занятия с логопедом по восстановлению речи', 45, 'Логопед')
    );
    
    service_psychology_consultation_id := COALESCE(
        get_service_id('психолог', 'Психология'),
        ensure_service('Консультация психолога', 'Психология', 'Индивидуальная консультация психолога', 60, 'Психолог')
    );
    
    service_psychology_group_id := COALESCE(
        get_service_id('группов психотерапия', 'Психология'),
        ensure_service('Групповая психотерапия', 'Психология', 'Групповые занятия с психологом', 90, 'Психолог')
    );
    
    service_doctor_consultation_id := COALESCE(
        get_service_id('врач', 'Консультация'),
        get_service_id('консультация', 'Консультация'),
        ensure_service('Консультация врача-реабилитолога', 'Консультация', 'Консультация врача по вопросам реабилитации', 30, 'Врач-реабилитолог')
    );
    
    service_doctor_examination_id := COALESCE(
        get_service_id('осмотр', 'Консультация'),
        ensure_service('Осмотр врача-реабилитолога', 'Консультация', 'Первичный или контрольный осмотр врача', 20, 'Врач-реабилитолог')
    );
    
    service_manual_therapy_id := COALESCE(
        get_service_id('мануальн', 'Мануальная'),
        ensure_service('Мануальная терапия', 'Мануальная терапия', 'Мануальная терапия позвоночника и суставов', 45, 'Врач-мануальный терапевт')
    );
    
    service_acupuncture_id := COALESCE(
        get_service_id('иглорефлексотерапия', 'Рефлексотерапия'),
        ensure_service('Иглорефлексотерапия', 'Рефлексотерапия', 'Иглоукалывание, акупунктура', 30, 'Врач-рефлексотерапевт')
    );
    
    service_orthotics_id := COALESCE(
        get_service_id('ортопед', 'Ортопедия'),
        ensure_service('Ортопедическая консультация', 'Ортопедия', 'Консультация по подбору ортопедических изделий', 30, 'Врач-ортопед')
    );
    
    service_occupational_therapy_id := COALESCE(
        get_service_id('трудотерапия', 'Трудотерапия'),
        ensure_service('Трудотерапия', 'Трудотерапия', 'Занятия по восстановлению трудовых навыков', 60, 'Трудотерапевт')
    );

    -- ============================================
    -- ЗАПОЛНЕНИЕ ПРОГРАММ ПО ТИПАМ
    -- Улучшенная логика с проверкой названий программ
    -- ============================================
    
    -- НЕВРОЛОГИЧЕСКИЕ ПРОГРАММЫ
    FOR program_record IN 
        SELECT "Id", "Name", "Type" FROM "RehabPrograms" 
        WHERE "Type" = 'Неврологическая' AND "IsDeleted" = false
    LOOP
        program_id := program_record."Id";
        program_name_lower := LOWER(program_record."Name");
        
        -- Обязательные услуги для всех неврологических программ
        PERFORM add_service_to_program_safe(program_id, service_doctor_consultation_id, true, 4, '1 раз в неделю', 0, 'Все фазы', 
            'Контроль динамики, коррекция программы', NULL, 'Первичная, контрольные осмотры');
        PERFORM add_service_to_program_safe(program_id, service_lfk_individual_id, true, 20, '3-5 раз в неделю', 1, 'Начальная', 
            'Восстановление двигательных функций', 'Острые состояния, нестабильность', 'Индивидуальный подход');
        
        -- Специфичные услуги по программе
        IF program_name_lower LIKE '%инсульт%' THEN
            PERFORM add_service_to_program_safe(program_id, service_speech_therapy_id, true, 20, '5 раз в неделю', 2, 'Начальная', 
                'Афазия, дизартрия', NULL, 'Начинать как можно раньше');
            PERFORM add_service_to_program_safe(program_id, service_massage_therapeutic_id, true, 15, '5 раз в неделю', 3, 'Начальная', 
                'Улучшение кровообращения, профилактика пролежней', NULL, 'Особое внимание паретичным конечностям');
            PERFORM add_service_to_program_safe(program_id, service_ergotherapy_id, true, 15, '3 раза в неделю', 4, 'Основная', 
                'Восстановление навыков самообслуживания', NULL, 'После стабилизации двигательных функций');
            PERFORM add_service_to_program_safe(program_id, service_psychology_consultation_id, false, 10, '2 раза в неделю', 5, 'Основная', 
                'Психологическая поддержка', NULL, 'Особенно важно в первые месяцы');
            PERFORM add_service_to_program_safe(program_id, service_physiotherapy_electrophoresis_id, false, 10, 'Ежедневно', 6, 'Начальная', 
                'Спастичность, болевой синдром', NULL, 'С лекарственными препаратами');
            PERFORM add_service_to_program_safe(program_id, service_electromyostimulation_id, false, 15, '5 раз в неделю', 7, 'Начальная', 
                'Парезы, мышечная слабость', NULL, 'Для паретичных мышц');
        ELSIF program_name_lower LIKE '%черепно-мозгов%' OR program_name_lower LIKE '%чмт%' THEN
            PERFORM add_service_to_program_safe(program_id, service_speech_therapy_id, true, 20, '5 раз в неделю', 2, 'Начальная', 
                'Восстановление речи, когнитивных функций', NULL, 'При наличии нарушений');
            PERFORM add_service_to_program_safe(program_id, service_psychology_consultation_id, true, 15, '3 раза в неделю', 3, 'Основная', 
                'Психологическая реабилитация, коррекция поведения', NULL, 'Особенно важно при тяжелых травмах');
            PERFORM add_service_to_program_safe(program_id, service_ergotherapy_id, true, 15, '3 раза в неделю', 4, 'Основная', 
                'Восстановление навыков самообслуживания', NULL, 'После стабилизации состояния');
        ELSIF program_name_lower LIKE '%рассеянн%склероз%' OR program_name_lower LIKE '%рс%' THEN
            PERFORM add_service_to_program_safe(program_id, service_massage_therapeutic_id, false, 10, '2 раза в неделю', 2, 'Основная', 
                'Снятие мышечного спазма, улучшение кровообращения', NULL, 'При спастичности');
            PERFORM add_service_to_program_safe(program_id, service_physiotherapy_magnetotherapy_id, false, 10, 'Ежедневно', 3, 'Основная', 
                'Противовоспалительный эффект, улучшение состояния', NULL, 'Курсами по 10 процедур');
            PERFORM add_service_to_program_safe(program_id, service_psychology_consultation_id, false, 8, '1 раз в неделю', 4, 'Основная', 
                'Психологическая поддержка, адаптация', NULL, 'Особенно важно при прогрессировании');
        ELSIF program_name_lower LIKE '%паркинсон%' THEN
            PERFORM add_service_to_program_safe(program_id, service_speech_therapy_id, false, 15, '2 раза в неделю', 2, 'Основная', 
                'Восстановление речи, глотания', NULL, 'При наличии нарушений');
            PERFORM add_service_to_program_safe(program_id, service_ergotherapy_id, true, 12, '2 раза в неделю', 3, 'Основная', 
                'Поддержание навыков самообслуживания', NULL, 'Особенно важно на поздних стадиях');
        ELSIF program_name_lower LIKE '%дцп%' THEN
            PERFORM add_service_to_program_safe(program_id, service_massage_therapeutic_id, true, 20, '5 раз в неделю', 2, 'Основная', 
                'Снижение спастичности, улучшение кровообращения', NULL, 'Особое внимание спастичным мышцам');
            PERFORM add_service_to_program_safe(program_id, service_speech_therapy_id, false, 20, '3 раза в неделю', 3, 'Основная', 
                'Развитие речи, коммуникации', NULL, 'При наличии нарушений');
            PERFORM add_service_to_program_safe(program_id, service_ergotherapy_id, true, 15, '3 раза в неделю', 4, 'Основная', 
                'Развитие навыков самообслуживания, адаптация', NULL, 'Особенно важно для детей');
            PERFORM add_service_to_program_safe(program_id, service_thermotherapy_id, false, 10, 'Ежедневно', 5, 'Основная', 
                'Снижение спастичности, улучшение подвижности', NULL, 'Парафинотерапия');
        ELSE
            -- Общие услуги для остальных неврологических программ
            PERFORM add_service_to_program_safe(program_id, service_massage_therapeutic_id, false, 10, '2-3 раза в неделю', 2, 'Основная', 
                'Улучшение кровообращения, снятие мышечного напряжения', NULL, NULL);
            PERFORM add_service_to_program_safe(program_id, service_psychology_consultation_id, false, 8, '1-2 раза в неделю', 3, 'Основная', 
                'Психологическая поддержка', NULL, NULL);
        END IF;
    END LOOP;

    -- ОРТОПЕДИЧЕСКИЕ ПРОГРАММЫ
    FOR program_record IN 
        SELECT "Id", "Name", "Type" FROM "RehabPrograms" 
        WHERE "Type" = 'Ортопедическая' AND "IsDeleted" = false
    LOOP
        program_id := program_record."Id";
        program_name_lower := LOWER(program_record."Name");
        
        -- Обязательные услуги
        PERFORM add_service_to_program_safe(program_id, service_doctor_consultation_id, true, 4, '1 раз в неделю', 0, 'Все фазы', 
            'Контроль динамики, коррекция программы', NULL, 'Первичная, контрольные осмотры');
        PERFORM add_service_to_program_safe(program_id, service_lfk_individual_id, true, 20, '3-5 раз в неделю', 1, 'Начальная', 
            'Восстановление функции суставов, укрепление мышц', 'Острые воспалительные процессы', 'Индивидуальный подход');
        
        -- Специфичные услуги
        IF program_name_lower LIKE '%эндопротезировани%тазобедрен%' OR program_name_lower LIKE '%тбс%' THEN
            PERFORM add_service_to_program_safe(program_id, service_mechanotherapy_id, true, 20, '5 раз в неделю', 2, 'Основная', 
                'Укрепление мышц, восстановление объема движений', NULL, 'После снятия ограничений');
            PERFORM add_service_to_program_safe(program_id, service_massage_classic_id, false, 15, '3 раза в неделю', 3, 'Основная', 
                'Улучшение кровообращения, снятие мышечного напряжения', NULL, 'Область бедра, ягодиц, поясницы');
            PERFORM add_service_to_program_safe(program_id, service_physiotherapy_magnetotherapy_id, false, 10, 'Ежедневно', 4, 'Начальная', 
                'Снятие отека, улучшение заживления', NULL, 'Область операционной раны');
            PERFORM add_service_to_program_safe(program_id, service_physiotherapy_laser_id, false, 10, 'Ежедневно', 5, 'Начальная', 
                'Ускорение заживления, противовоспалительный эффект', NULL, 'Область операционной раны');
        ELSIF program_name_lower LIKE '%эндопротезировани%колен%' OR program_name_lower LIKE '%кс%' THEN
            PERFORM add_service_to_program_safe(program_id, service_mechanotherapy_id, true, 20, '5 раз в неделю', 2, 'Основная', 
                'Восстановление объема движений, укрепление мышц', NULL, 'После снятия ограничений');
            PERFORM add_service_to_program_safe(program_id, service_massage_classic_id, false, 15, '3 раза в неделю', 3, 'Основная', 
                'Улучшение кровообращения, снятие отека', NULL, 'Область коленного сустава');
            PERFORM add_service_to_program_safe(program_id, service_physiotherapy_magnetotherapy_id, false, 10, 'Ежедневно', 4, 'Начальная', 
                'Снятие отека, улучшение заживления', NULL, 'Область операционной раны');
        ELSIF program_name_lower LIKE '%перелом%шейк%бедр%' THEN
            PERFORM add_service_to_program_safe(program_id, service_mechanotherapy_id, true, 15, '3 раза в неделю', 2, 'Основная', 
                'Восстановление функции, обучение ходьбе', NULL, 'После стабилизации');
            PERFORM add_service_to_program_safe(program_id, service_massage_classic_id, false, 10, '2 раза в неделю', 3, 'Основная', 
                'Улучшение кровообращения', NULL, NULL);
        ELSIF program_name_lower LIKE '%перелом%позвоночник%' THEN
            PERFORM add_service_to_program_safe(program_id, service_mechanotherapy_id, true, 20, '3 раза в неделю', 2, 'Основная', 
                'Укрепление мышц спины, восстановление функции', NULL, 'После стабилизации');
            PERFORM add_service_to_program_safe(program_id, service_manual_therapy_id, false, 10, '2 раза в неделю', 3, 'Основная', 
                'Восстановление подвижности позвоночника', 'Нестабильность', 'После консолидации');
        ELSIF program_name_lower LIKE '%сколиоз%' THEN
            PERFORM add_service_to_program_safe(program_id, service_massage_therapeutic_id, true, 15, '3 раза в неделю', 2, 'Основная', 
                'Коррекция осанки, укрепление мышц', NULL, 'Корригирующий массаж');
            PERFORM add_service_to_program_safe(program_id, service_physiotherapy_electrophoresis_id, false, 10, 'Ежедневно', 3, 'Основная', 
                'Коррекция осанки', NULL, 'С лекарственными препаратами');
        ELSIF program_name_lower LIKE '%остеоартроз%' OR program_name_lower LIKE '%артроз%' THEN
            PERFORM add_service_to_program_safe(program_id, service_physiotherapy_magnetotherapy_id, false, 10, 'Ежедневно', 2, 'Основная', 
                'Противовоспалительный эффект, уменьшение боли', NULL, 'Курсами по 10 процедур');
            PERFORM add_service_to_program_safe(program_id, service_thermotherapy_id, false, 10, 'Ежедневно', 3, 'Основная', 
                'Улучшение кровообращения, уменьшение боли', NULL, 'Парафинотерапия');
            PERFORM add_service_to_program_safe(program_id, service_massage_therapeutic_id, false, 10, '2 раза в неделю', 4, 'Основная', 
                'Улучшение кровообращения, снятие мышечного напряжения', NULL, NULL);
        ELSIF program_name_lower LIKE '%ревматоидн%артрит%' OR program_name_lower LIKE '%ра%' THEN
            PERFORM add_service_to_program_safe(program_id, service_physiotherapy_magnetotherapy_id, false, 10, 'Ежедневно', 2, 'Основная', 
                'Противовоспалительный эффект', NULL, 'Курсами по 10 процедур');
            PERFORM add_service_to_program_safe(program_id, service_thermotherapy_id, false, 10, 'Ежедневно', 3, 'Основная', 
                'Улучшение функции суставов', 'Обострение', 'Вне обострения');
            PERFORM add_service_to_program_safe(program_id, service_psychology_consultation_id, false, 8, '1 раз в неделю', 4, 'Основная', 
                'Психологическая поддержка', NULL, NULL);
        ELSIF program_name_lower LIKE '%ампутац%' THEN
            PERFORM add_service_to_program_safe(program_id, service_ergotherapy_id, true, 20, '3 раза в неделю', 2, 'Основная', 
                'Подготовка к протезированию, обучение', NULL, 'Особенно важно');
            PERFORM add_service_to_program_safe(program_id, service_orthotics_id, true, 4, 'По показаниям', 3, 'Основная', 
                'Подбор протеза', NULL, 'Консультации по протезированию');
            PERFORM add_service_to_program_safe(program_id, service_psychology_consultation_id, true, 10, '2 раза в неделю', 4, 'Основная', 
                'Психологическая адаптация', NULL, 'Особенно важно в первые месяцы');
        ELSIF program_name_lower LIKE '%контрактур%' THEN
            PERFORM add_service_to_program_safe(program_id, service_manual_therapy_id, true, 15, '3 раза в неделю', 2, 'Основная', 
                'Восстановление объема движений', 'Острые воспалительные процессы', NULL);
            PERFORM add_service_to_program_safe(program_id, service_physiotherapy_ultrasound_id, false, 10, 'Ежедневно', 3, 'Основная', 
                'Улучшение эластичности тканей', NULL, NULL);
            PERFORM add_service_to_program_safe(program_id, service_thermotherapy_id, false, 10, 'Ежедневно', 4, 'Основная', 
                'Улучшение подвижности', NULL, 'Парафинотерапия');
        ELSIF program_name_lower LIKE '%плоскостопи%' THEN
            PERFORM add_service_to_program_safe(program_id, service_massage_therapeutic_id, true, 15, '3 раза в неделю', 2, 'Основная', 
                'Коррекция свода стопы', NULL, 'Массаж стоп');
            PERFORM add_service_to_program_safe(program_id, service_orthotics_id, true, 2, 'По показаниям', 3, 'Основная', 
                'Подбор ортопедических стелек', NULL, NULL);
        ELSIF program_name_lower LIKE '%остеопороз%' THEN
            PERFORM add_service_to_program_safe(program_id, service_mechanotherapy_id, true, 20, '3 раза в неделю', 2, 'Основная', 
                'Укрепление костной ткани, профилактика переломов', 'Острые переломы', 'Дозированная нагрузка');
            PERFORM add_service_to_program_safe(program_id, service_physiotherapy_magnetotherapy_id, false, 10, 'Ежедневно', 3, 'Основная', 
                'Улучшение минерализации костей', NULL, 'Курсами по 10 процедур');
        ELSIF program_name_lower LIKE '%грыж%межпозвонков%' OR program_name_lower LIKE '%мпд%' THEN
            PERFORM add_service_to_program_safe(program_id, service_manual_therapy_id, false, 10, '2 раза в неделю', 2, 'Основная', 
                'Восстановление функции позвоночника', 'Острая боль, нестабильность', 'После купирования острой боли');
            PERFORM add_service_to_program_safe(program_id, service_physiotherapy_magnetotherapy_id, false, 10, 'Ежедневно', 3, 'Основная', 
                'Противовоспалительный эффект, уменьшение боли', NULL, NULL);
            PERFORM add_service_to_program_safe(program_id, service_electromyostimulation_id, false, 10, '3 раза в неделю', 4, 'Основная', 
                'Укрепление мышц спины', NULL, NULL);
        ELSIF program_name_lower LIKE '%радикулит%' THEN
            PERFORM add_service_to_program_safe(program_id, service_physiotherapy_electrophoresis_id, true, 10, 'Ежедневно', 2, 'Начальная', 
                'Уменьшение боли, воспаления', NULL, 'С лекарственными препаратами');
            PERFORM add_service_to_program_safe(program_id, service_physiotherapy_magnetotherapy_id, false, 10, 'Ежедневно', 3, 'Начальная', 
                'Противовоспалительный эффект', NULL, NULL);
            PERFORM add_service_to_program_safe(program_id, service_massage_therapeutic_id, false, 10, '2 раза в неделю', 4, 'Основная', 
                'Улучшение кровообращения, снятие мышечного спазма', 'Острая боль', 'После купирования боли');
        ELSIF program_name_lower LIKE '%миофасциальн%' OR program_name_lower LIKE '%мфбс%' THEN
            PERFORM add_service_to_program_safe(program_id, service_manual_therapy_id, true, 15, '3 раза в неделю', 2, 'Основная', 
                'Устранение триггерных точек', NULL, NULL);
            PERFORM add_service_to_program_safe(program_id, service_physiotherapy_ultrasound_id, false, 10, 'Ежедневно', 3, 'Основная', 
                'Уменьшение боли, улучшение кровообращения', NULL, NULL);
            PERFORM add_service_to_program_safe(program_id, service_acupuncture_id, false, 10, '2 раза в неделю', 4, 'Основная', 
                'Уменьшение боли', NULL, NULL);
        ELSIF program_name_lower LIKE '%тендинит%' THEN
            PERFORM add_service_to_program_safe(program_id, service_physiotherapy_ultrasound_id, true, 10, 'Ежедневно', 2, 'Начальная', 
                'Уменьшение воспаления, боли', NULL, NULL);
            PERFORM add_service_to_program_safe(program_id, service_physiotherapy_laser_id, false, 10, 'Ежедневно', 3, 'Начальная', 
                'Противовоспалительный эффект', NULL, NULL);
            PERFORM add_service_to_program_safe(program_id, service_massage_therapeutic_id, false, 8, '2 раза в неделю', 4, 'Основная', 
                'Улучшение кровообращения', 'Острое воспаление', 'После купирования воспаления');
        ELSE
            -- Общие услуги для остальных ортопедических программ
            PERFORM add_service_to_program_safe(program_id, service_massage_therapeutic_id, false, 10, '2-3 раза в неделю', 2, 'Основная', 
                'Улучшение кровообращения, снятие мышечного напряжения', NULL, NULL);
            PERFORM add_service_to_program_safe(program_id, service_physiotherapy_magnetotherapy_id, false, 10, 'Ежедневно', 3, 'Основная', 
                'Противовоспалительный эффект', NULL, 'Курсами по 10 процедур');
        END IF;
    END LOOP;

    -- КАРДИОЛОГИЧЕСКИЕ ПРОГРАММЫ
    FOR program_record IN 
        SELECT "Id", "Name", "Type" FROM "RehabPrograms" 
        WHERE "Type" = 'Кардиологическая' AND "IsDeleted" = false
    LOOP
        program_id := program_record."Id";
        program_name_lower := LOWER(program_record."Name");
        
        -- Обязательные услуги
        PERFORM add_service_to_program_safe(program_id, service_doctor_consultation_id, true, 6, '2 раза в неделю', 0, 'Все фазы', 
            'Контроль состояния, коррекция программы', NULL, 'С контролем ЭКГ, АД');
        PERFORM add_service_to_program_safe(program_id, service_lfk_individual_id, true, 30, '5 раз в неделю', 1, 'Начальная', 
            'Восстановление толерантности к физической нагрузке', 'Нестабильная стенокардия, острый инфаркт', 'Дозированная нагрузка под контролем');
        PERFORM add_service_to_program_safe(program_id, service_breathing_gymnastics_id, true, 20, 'Ежедневно', 2, 'Начальная', 
            'Улучшение функции дыхания, профилактика осложнений', NULL, 'Начинать с первых дней');
        PERFORM add_service_to_program_safe(program_id, service_psychology_consultation_id, true, 10, '2 раза в неделю', 3, 'Основная', 
            'Психологическая реабилитация, коррекция страхов', NULL, 'Особенно важно в первые месяцы');
        
        -- Специфичные услуги
        IF program_name_lower LIKE '%инфаркт%' THEN
            PERFORM add_service_to_program_safe(program_id, service_lfk_group_id, false, 15, '3 раза в неделю', 4, 'Основная', 
                'Поддержание физической формы', NULL, 'После стабилизации');
        ELSIF program_name_lower LIKE '%шунтировани%' OR program_name_lower LIKE '%акш%' THEN
            PERFORM add_service_to_program_safe(program_id, service_mechanotherapy_id, false, 15, '3 раза в неделю', 4, 'Основная', 
                'Восстановление толерантности к нагрузке', NULL, 'После заживления раны');
        ELSIF program_name_lower LIKE '%стентировани%' THEN
            PERFORM add_service_to_program_safe(program_id, service_lfk_group_id, false, 15, '3 раза в неделю', 4, 'Основная', 
                'Восстановление толерантности к нагрузке', NULL, 'После стабилизации');
        ELSIF program_name_lower LIKE '%сердечн%недостаточност%' OR program_name_lower LIKE '%хсн%' THEN
            PERFORM add_service_to_program_safe(program_id, service_breathing_gymnastics_id, true, 30, 'Ежедневно', 2, 'Основная', 
                'Улучшение функции дыхания', NULL, 'Основа программы');
            PERFORM add_service_to_program_safe(program_id, service_lfk_individual_id, true, 25, '3 раза в неделю', 1, 'Основная', 
                'Повышение толерантности к нагрузке', 'Декомпенсация', 'Дозированная нагрузка');
        ELSIF program_name_lower LIKE '%гипертензи%' OR program_name_lower LIKE '%аг%' THEN
            PERFORM add_service_to_program_safe(program_id, service_lfk_group_id, false, 20, '3 раза в неделю', 4, 'Основная', 
                'Нормализация АД, улучшение состояния', NULL, NULL);
            PERFORM add_service_to_program_safe(program_id, service_psychology_group_id, false, 10, '1 раз в неделю', 5, 'Основная', 
                'Обучение управлению стрессом', NULL, NULL);
        END IF;
    END LOOP;

    -- ПУЛЬМОНОЛОГИЧЕСКИЕ ПРОГРАММЫ
    FOR program_record IN 
        SELECT "Id", "Name", "Type" FROM "RehabPrograms" 
        WHERE "Type" = 'Пульмонологическая' AND "IsDeleted" = false
    LOOP
        program_id := program_record."Id";
        program_name_lower := LOWER(program_record."Name");
        
        -- Обязательные услуги
        PERFORM add_service_to_program_safe(program_id, service_doctor_consultation_id, true, 4, '1 раз в неделю', 0, 'Все фазы', 
            'Контроль состояния, коррекция программы', NULL, 'С оценкой функции дыхания');
        PERFORM add_service_to_program_safe(program_id, service_breathing_gymnastics_id, true, 30, 'Ежедневно', 1, 'Основная', 
            'Улучшение функции дыхания, обучение техникам', NULL, 'Основа программы');
        PERFORM add_service_to_program_safe(program_id, service_lfk_individual_id, true, 20, '3 раза в неделю', 2, 'Основная', 
            'Повышение толерантности к физической нагрузке', NULL, 'Дозированная нагрузка');
        
        -- Специфичные услуги
        IF program_name_lower LIKE '%хобл%' THEN
            PERFORM add_service_to_program_safe(program_id, service_lfk_group_id, false, 15, '2 раза в неделю', 3, 'Основная', 
                'Поддержание физической формы', NULL, NULL);
        ELSIF program_name_lower LIKE '%астм%' THEN
            PERFORM add_service_to_program_safe(program_id, service_psychology_consultation_id, false, 8, '1 раз в неделю', 3, 'Основная', 
                'Обучение управлению астмой, снижение тревоги', NULL, NULL);
        ELSIF program_name_lower LIKE '%пневмони%' THEN
            PERFORM add_service_to_program_safe(program_id, service_physiotherapy_magnetotherapy_id, false, 10, 'Ежедневно', 3, 'Начальная', 
                'Противовоспалительный эффект, улучшение дренажа', NULL, 'Курсами по 10 процедур');
        END IF;
    END LOOP;

    -- ОНКОЛОГИЧЕСКИЕ ПРОГРАММЫ
    FOR program_record IN 
        SELECT "Id", "Name", "Type" FROM "RehabPrograms" 
        WHERE "Type" = 'Онкологическая' AND "IsDeleted" = false
    LOOP
        program_id := program_record."Id";
        program_name_lower := LOWER(program_record."Name");
        
        -- Обязательные услуги
        PERFORM add_service_to_program_safe(program_id, service_doctor_consultation_id, true, 6, '1 раз в неделю', 0, 'Все фазы', 
            'Контроль состояния, коррекция программы', NULL, 'С оценкой функции');
        PERFORM add_service_to_program_safe(program_id, service_psychology_consultation_id, true, 12, '2 раза в неделю', 1, 'Основная', 
            'Психологическая поддержка, адаптация', NULL, 'Особенно важно после операции');
        
        -- Специфичные услуги
        IF program_name_lower LIKE '%молочн%желез%' OR program_name_lower LIKE '%рмж%' THEN
            PERFORM add_service_to_program_safe(program_id, service_lfk_individual_id, true, 20, '3 раза в неделю', 2, 'Основная', 
                'Восстановление функции руки, профилактика лимфедемы', NULL, 'Особое внимание на стороне операции');
            PERFORM add_service_to_program_safe(program_id, service_lymphatic_drainage_id, true, 15, '3 раза в неделю', 3, 'Основная', 
                'Лимфедема, профилактика лимфедемы', NULL, 'Особенно важно в первые месяцы');
        ELSIF program_name_lower LIKE '%легк%' THEN
            PERFORM add_service_to_program_safe(program_id, service_breathing_gymnastics_id, true, 20, 'Ежедневно', 2, 'Основная', 
                'Восстановление функции дыхания', NULL, NULL);
            PERFORM add_service_to_program_safe(program_id, service_lfk_individual_id, true, 15, '3 раза в неделю', 3, 'Основная', 
                'Восстановление физической формы', NULL, NULL);
        ELSIF program_name_lower LIKE '%лимфедем%' THEN
            PERFORM add_service_to_program_safe(program_id, service_lymphatic_drainage_id, true, 20, '5 раз в неделю', 2, 'Основная', 
                'Лечение лимфедемы', NULL, 'Основа лечения');
            PERFORM add_service_to_program_safe(program_id, service_lfk_individual_id, true, 15, '3 раза в неделю', 3, 'Основная', 
                'Улучшение лимфооттока', NULL, NULL);
        ELSIF program_name_lower LIKE '%усталост%' THEN
            PERFORM add_service_to_program_safe(program_id, service_lfk_individual_id, true, 15, '2-3 раза в неделю', 2, 'Основная', 
                'Преодоление усталости', NULL, 'Дозированная нагрузка');
            PERFORM add_service_to_program_safe(program_id, service_psychology_group_id, false, 10, '1 раз в неделю', 3, 'Основная', 
                'Групповая поддержка', NULL, NULL);
        ELSIF program_name_lower LIKE '%химиотерапи%' THEN
            PERFORM add_service_to_program_safe(program_id, service_lfk_individual_id, false, 10, '2 раза в неделю', 2, 'Основная', 
                'Поддержание физической формы', 'Тяжелое состояние', 'В период между курсами');
            PERFORM add_service_to_program_safe(program_id, service_psychology_consultation_id, true, 15, '2 раза в неделю', 3, 'Основная', 
                'Психологическая поддержка', NULL, NULL);
        ELSIF program_name_lower LIKE '%лучев%терапи%' THEN
            PERFORM add_service_to_program_safe(program_id, service_physiotherapy_magnetotherapy_id, false, 10, 'Ежедневно', 2, 'Основная', 
                'Лечение лучевых повреждений', NULL, 'Курсами по 10 процедур');
            PERFORM add_service_to_program_safe(program_id, service_lfk_individual_id, false, 10, '2 раза в неделю', 3, 'Основная', 
                'Восстановление функции', NULL, NULL);
        END IF;
    END LOOP;

    -- ПСИХОЛОГИЧЕСКИЕ ПРОГРАММЫ
    FOR program_record IN 
        SELECT "Id", "Name", "Type" FROM "RehabPrograms" 
        WHERE "Type" = 'Психологическая' AND "IsDeleted" = false
    LOOP
        program_id := program_record."Id";
        program_name_lower := LOWER(program_record."Name");
        
        -- Обязательные услуги
        PERFORM add_service_to_program_safe(program_id, service_psychology_consultation_id, true, 12, '2 раза в неделю', 1, 'Основная', 
            'Психотерапия, коррекция состояния', NULL, 'Индивидуальная работа');
        PERFORM add_service_to_program_safe(program_id, service_doctor_consultation_id, true, 4, '1 раз в месяц', 0, 'Все фазы', 
            'Контроль состояния, коррекция медикаментозной терапии', NULL, NULL);
        
        -- Специфичные услуги
        IF program_name_lower LIKE '%депресси%' THEN
            PERFORM add_service_to_program_safe(program_id, service_psychology_group_id, false, 10, '1 раз в неделю', 2, 'Основная', 
                'Групповая психотерапия', NULL, NULL);
            PERFORM add_service_to_program_safe(program_id, service_lfk_individual_id, false, 15, '3 раза в неделю', 3, 'Основная', 
                'Физическая активность как часть лечения', NULL, NULL);
        ELSIF program_name_lower LIKE '%тревожн%' THEN
            PERFORM add_service_to_program_safe(program_id, service_psychology_group_id, false, 12, '1 раз в неделю', 2, 'Основная', 
                'Групповая терапия тревоги', NULL, NULL);
            PERFORM add_service_to_program_safe(program_id, service_breathing_gymnastics_id, false, 15, 'Ежедневно', 3, 'Основная', 
                'Релаксационные техники', NULL, NULL);
        ELSIF program_name_lower LIKE '%птср%' OR program_name_lower LIKE '%посттравматическ%' THEN
            PERFORM add_service_to_program_safe(program_id, service_psychology_group_id, true, 15, '2 раза в неделю', 2, 'Основная', 
                'Групповая терапия ПТСР', NULL, NULL);
        ELSIF program_name_lower LIKE '%зависимост%' THEN
            PERFORM add_service_to_program_safe(program_id, service_psychology_group_id, true, 20, '3 раза в неделю', 2, 'Основная', 
                'Групповая терапия зависимости', NULL, NULL);
            PERFORM add_service_to_program_safe(program_id, service_occupational_therapy_id, false, 15, '2 раза в неделю', 3, 'Основная', 
                'Восстановление социальных навыков', NULL, NULL);
        ELSIF program_name_lower LIKE '%пищев%поведен%' OR program_name_lower LIKE '%рпп%' THEN
            PERFORM add_service_to_program_safe(program_id, service_psychology_group_id, true, 15, '2 раза в неделю', 2, 'Основная', 
                'Групповая терапия РПП', NULL, NULL);
            PERFORM add_service_to_program_safe(program_id, service_doctor_consultation_id, true, 8, '2 раза в неделю', 0, 'Все фазы', 
                'Контроль состояния, диетотерапия', NULL, 'С контролем веса');
        END IF;
    END LOOP;

    -- ЛОГОПЕДИЧЕСКИЕ ПРОГРАММЫ
    FOR program_record IN 
        SELECT "Id", "Name", "Type" FROM "RehabPrograms" 
        WHERE "Type" = 'Логопедическая' AND "IsDeleted" = false
    LOOP
        program_id := program_record."Id";
        program_name_lower := LOWER(program_record."Name");
        
        -- Обязательные услуги
        PERFORM add_service_to_program_safe(program_id, service_speech_therapy_id, true, 20, '5 раз в неделю', 1, 'Начальная', 
            'Восстановление речи', NULL, 'Интенсивная работа');
        PERFORM add_service_to_program_safe(program_id, service_doctor_consultation_id, true, 2, '1 раз в месяц', 0, 'Все фазы', 
            'Контроль динамики', NULL, NULL);
        
        -- Специфичные услуги
        IF program_name_lower LIKE '%афази%' THEN
            PERFORM add_service_to_program_safe(program_id, service_psychology_consultation_id, false, 10, '2 раза в неделю', 2, 'Основная', 
                'Психологическая поддержка', NULL, NULL);
            PERFORM add_service_to_program_safe(program_id, service_ergotherapy_id, false, 10, '2 раза в неделю', 3, 'Основная', 
                'Восстановление коммуникативных навыков', NULL, NULL);
        ELSIF program_name_lower LIKE '%дизартри%' THEN
            PERFORM add_service_to_program_safe(program_id, service_breathing_gymnastics_id, true, 15, '3 раза в неделю', 2, 'Основная', 
                'Тренировка дыхания', NULL, NULL);
            PERFORM add_service_to_program_safe(program_id, service_massage_therapeutic_id, false, 10, '2 раза в неделю', 3, 'Основная', 
                'Массаж артикуляционных мышц', NULL, NULL);
        ELSIF program_name_lower LIKE '%заикани%' THEN
            PERFORM add_service_to_program_safe(program_id, service_psychology_consultation_id, true, 12, '2 раза в неделю', 2, 'Основная', 
                'Психологическая коррекция', NULL, NULL);
            PERFORM add_service_to_program_safe(program_id, service_breathing_gymnastics_id, false, 10, '2 раза в неделю', 3, 'Основная', 
                'Тренировка дыхания', NULL, NULL);
        ELSIF program_name_lower LIKE '%дисфони%' THEN
            PERFORM add_service_to_program_safe(program_id, service_physiotherapy_electrophoresis_id, false, 10, 'Ежедневно', 2, 'Основная', 
                'Восстановление голоса', NULL, 'С лекарственными препаратами');
            PERFORM add_service_to_program_safe(program_id, service_breathing_gymnastics_id, false, 10, '2 раза в неделю', 3, 'Основная', 
                'Тренировка дыхания', NULL, NULL);
        END IF;
    END LOOP;

    -- ОСТАЛЬНЫЕ ПРОГРАММЫ (общие услуги по типам)
    FOR program_record IN 
        SELECT "Id", "Name", "Type" FROM "RehabPrograms" 
        WHERE "Type" NOT IN ('Неврологическая', 'Ортопедическая', 'Кардиологическая', 'Пульмонологическая', 'Онкологическая', 'Психологическая', 'Логопедическая')
          AND "IsDeleted" = false
          AND "Id" NOT IN (
              SELECT DISTINCT "RehabProgramId" 
              FROM "RehabProgramServices" 
              WHERE "IsDeleted" = false
          )
    LOOP
        program_id := program_record."Id";
        program_name_lower := LOWER(program_record."Name");
        
        -- Базовые услуги для всех программ
        PERFORM add_service_to_program_safe(program_id, service_doctor_consultation_id, true, 4, '1 раз в неделю', 0, 'Все фазы', 
            'Контроль динамики, коррекция программы', NULL, 'Первичная, контрольные осмотры');
        
        -- В зависимости от типа программы
        IF program_record."Type" LIKE '%Эндокринологи%' THEN
            PERFORM add_service_to_program_safe(program_id, service_lfk_individual_id, true, 20, '3 раза в неделю', 1, 'Основная', 
                'Нормализация обмена веществ', NULL, 'Дозированная нагрузка');
            PERFORM add_service_to_program_safe(program_id, service_doctor_consultation_id, true, 8, '2 раза в неделю', 0, 'Все фазы', 
                'Контроль гликемии, коррекция терапии', NULL, 'С контролем сахара крови');
            IF program_name_lower LIKE '%диабет%стоп%' THEN
                PERFORM add_service_to_program_safe(program_id, service_orthotics_id, true, 4, 'По показаниям', 2, 'Основная', 
                    'Подбор ортопедической обуви', NULL, NULL);
            END IF;
        ELSIF program_record."Type" LIKE '%Гериатрическ%' THEN
            PERFORM add_service_to_program_safe(program_id, service_lfk_individual_id, true, 20, '3 раза в неделю', 1, 'Основная', 
                'Поддержание функциональных возможностей', NULL, 'С учетом возраста');
            PERFORM add_service_to_program_safe(program_id, service_ergotherapy_id, true, 15, '2 раза в неделю', 2, 'Основная', 
                'Поддержание навыков самообслуживания', NULL, NULL);
            PERFORM add_service_to_program_safe(program_id, service_psychology_consultation_id, false, 8, '1 раз в неделю', 3, 'Основная', 
                'Психологическая поддержка', NULL, NULL);
            IF program_name_lower LIKE '%падени%' THEN
                PERFORM add_service_to_program_safe(program_id, service_mechanotherapy_id, true, 15, '3 раза в неделю', 4, 'Основная', 
                    'Тренировка равновесия', NULL, NULL);
            ELSIF program_name_lower LIKE '%деменци%' THEN
                PERFORM add_service_to_program_safe(program_id, service_ergotherapy_id, true, 20, '3 раза в неделю', 2, 'Основная', 
                    'Когнитивная тренировка', NULL, NULL);
            END IF;
        ELSIF program_record."Type" LIKE '%Педиатрическ%' THEN
            PERFORM add_service_to_program_safe(program_id, service_lfk_individual_id, true, 25, '5 раз в неделю', 1, 'Основная', 
                'Развитие двигательных навыков', NULL, 'Игровая форма');
            PERFORM add_service_to_program_safe(program_id, service_ergotherapy_id, true, 20, '3 раза в неделю', 2, 'Основная', 
                'Развитие навыков, адаптация', NULL, 'Особенно важно');
            PERFORM add_service_to_program_safe(program_id, service_psychology_consultation_id, false, 10, '2 раза в неделю', 3, 'Основная', 
                'Психологическая поддержка, работа с родителями', NULL, NULL);
            IF program_name_lower LIKE '%аутизм%' THEN
                PERFORM add_service_to_program_safe(program_id, service_speech_therapy_id, true, 20, '3 раза в неделю', 4, 'Основная', 
                    'Развитие коммуникации', NULL, NULL);
            ELSIF program_name_lower LIKE '%даун%' THEN
                PERFORM add_service_to_program_safe(program_id, service_speech_therapy_id, true, 20, '3 раза в неделю', 4, 'Основная', 
                    'Развитие речи', NULL, NULL);
            END IF;
        ELSIF program_record."Type" LIKE '%Сурдологическ%' OR program_record."Type" LIKE '%Офтальмологическ%' THEN
            PERFORM add_service_to_program_safe(program_id, service_ergotherapy_id, true, 20, '3 раза в неделю', 1, 'Основная', 
                'Обучение адаптации, использованию вспомогательных средств', NULL, NULL);
            PERFORM add_service_to_program_safe(program_id, service_psychology_consultation_id, true, 12, '2 раза в неделю', 2, 'Основная', 
                'Психологическая адаптация', NULL, NULL);
        ELSIF program_record."Type" LIKE '%Сосудист%' THEN
            PERFORM add_service_to_program_safe(program_id, service_lfk_individual_id, true, 20, '3 раза в неделю', 1, 'Основная', 
                'Улучшение кровообращения', NULL, 'Дозированная ходьба');
            PERFORM add_service_to_program_safe(program_id, service_physiotherapy_magnetotherapy_id, false, 10, 'Ежедневно', 2, 'Основная', 
                'Улучшение кровообращения', NULL, 'Курсами по 10 процедур');
        ELSIF program_record."Type" LIKE '%Нефрологическ%' THEN
            PERFORM add_service_to_program_safe(program_id, service_lfk_individual_id, false, 15, '2-3 раза в неделю', 1, 'Основная', 
                'Поддержание физической формы', 'Декомпенсация', 'С учетом функции почек');
            PERFORM add_service_to_program_safe(program_id, service_doctor_consultation_id, true, 6, '2 раза в неделю', 0, 'Все фазы', 
                'Контроль функции почек', NULL, 'С контролем анализов');
        ELSIF program_record."Type" LIKE '%Гастроэнтерологическ%' OR program_record."Type" LIKE '%Гепатологическ%' THEN
            PERFORM add_service_to_program_safe(program_id, service_lfk_individual_id, false, 15, '2-3 раза в неделю', 1, 'Основная', 
                'Поддержание физической формы', NULL, NULL);
            PERFORM add_service_to_program_safe(program_id, service_doctor_consultation_id, true, 6, '1 раз в неделю', 0, 'Все фазы', 
                'Контроль состояния, коррекция диеты', NULL, NULL);
        ELSE
            -- Общие услуги для остальных типов
            PERFORM add_service_to_program_safe(program_id, service_lfk_individual_id, true, 15, '3 раза в неделю', 1, 'Основная', 
                'Восстановление и поддержание функций', NULL, NULL);
        END IF;
    END LOOP;

END $$;

-- Удаляем вспомогательные функции после использования
DROP FUNCTION IF EXISTS get_service_id(TEXT, TEXT);
DROP FUNCTION IF EXISTS ensure_service(TEXT, TEXT, TEXT, INTEGER, TEXT);
DROP FUNCTION IF EXISTS add_service_to_program_safe(UUID, UUID, BOOLEAN, INTEGER, TEXT, INTEGER, TEXT, TEXT, TEXT, TEXT);

COMMENT ON TABLE "RehabProgramServices" IS 'Стандартные услуги и назначения для всех программ реабилитации согласно клиническим рекомендациям Минздрава РФ и Приказу Минтруда №385н от 31.07.2024. Полное покрытие всех 214 программ с улучшенной логикой. Обновлено: 2025-01-20';

