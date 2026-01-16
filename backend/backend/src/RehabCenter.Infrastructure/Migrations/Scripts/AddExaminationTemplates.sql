-- ============================================
-- Создание шаблонов осмотров врачей
-- Согласно Приказу Минздрава РФ №1030н и требованиям ЕМИАС
-- ============================================

-- Удаляем существующие шаблоны осмотров (если есть) для пересоздания
DELETE FROM "DocumentTemplates" 
WHERE "Category" = 'Осмотр врача' AND "Name" LIKE '%осмотр%';

-- ============================================
-- ШАБЛОН 1: ТЕРАПЕВТ - ПЕРВИЧНЫЙ ОСМОТР
-- ============================================
INSERT INTO "DocumentTemplates" (
    "Id", "Name", "Category", "TemplateContent", "TemplateType", 
    "Description", "IsActive", "FieldsJson", "AutoGenerate", 
    "CreatedAt", "IsDeleted"
) VALUES (
    gen_random_uuid(),
    'Первичный осмотр терапевта',
    'Осмотр врача',
    '{"template": "examination_therapist_primary"}',
    'JSON',
    'Первичный осмотр терапевта согласно Приказу Минздрава РФ №1030н',
    true,
    '[
        {
            "section": "Subjective",
            "label": "S - Субъективные данные",
            "fields": [
                {"name": "chiefComplaint", "label": "Основная жалоба", "type": "textarea", "required": true},
                {"name": "historyOfPresentIllness", "label": "Анамнез настоящего заболевания", "type": "textarea", "required": true},
                {"name": "pastMedicalHistory", "label": "История болезни (перенесенные заболевания)", "type": "textarea"},
                {"name": "allergies", "label": "Аллергические реакции", "type": "text"},
                {"name": "medications", "label": "Принимаемые лекарства", "type": "textarea"},
                {"name": "socialHistory", "label": "Социальный анамнез (образ жизни, вредные привычки)", "type": "textarea"},
                {"name": "familyHistory", "label": "Семейный анамнез (заболевания родственников)", "type": "textarea"}
            ]
        },
        {
            "section": "Objective",
            "label": "O - Объективные данные",
            "fields": [
                {
                    "subsection": "vitalSigns",
                    "label": "Витальные показатели (обязательно)",
                    "fields": [
                        {"name": "bloodPressureSystolic", "label": "АД систолическое (мм рт.ст.)", "type": "number", "required": true, "min": 60, "max": 250},
                        {"name": "bloodPressureDiastolic", "label": "АД диастолическое (мм рт.ст.)", "type": "number", "required": true, "min": 40, "max": 150},
                        {"name": "heartRate", "label": "Пульс (уд/мин)", "type": "number", "required": true, "min": 30, "max": 220},
                        {"name": "temperature", "label": "Температура тела (°C)", "type": "number", "required": true, "min": 35, "max": 42, "step": 0.1},
                        {"name": "respiratoryRate", "label": "Частота дыхания (в мин)", "type": "number", "min": 10, "max": 50},
                        {"name": "spO2", "label": "SpO2 (%)", "type": "number", "min": 70, "max": 100}
                    ]
                },
                {
                    "subsection": "physicalExamination",
                    "label": "Физикальное обследование",
                    "fields": [
                        {"name": "generalCondition", "label": "Общее состояние", "type": "select", "options": ["удовлетворительное", "средней тяжести", "тяжелое", "крайне тяжелое"], "required": true},
                        {"name": "consciousness", "label": "Сознание", "type": "select", "options": ["ясное", "спутанное", "сопор", "кома"]},
                        {"name": "skin", "label": "Кожные покровы", "type": "textarea"},
                        {"name": "lymphNodes", "label": "Лимфатические узлы", "type": "textarea"},
                        {"name": "respiratorySystem", "label": "Органы дыхания", "type": "textarea", "required": true},
                        {"name": "cardiovascularSystem", "label": "Сердечно-сосудистая система", "type": "textarea", "required": true},
                        {"name": "digestiveSystem", "label": "Органы пищеварения", "type": "textarea"},
                        {"name": "urinarySystem", "label": "Мочевыделительная система", "type": "textarea"},
                        {"name": "musculoskeletalSystem", "label": "Костно-мышечная система", "type": "textarea"},
                        {"name": "neurologicalStatus", "label": "Неврологический статус", "type": "textarea"}
                    ]
                },
                {"name": "laboratoryResults", "label": "Результаты лабораторных исследований", "type": "textarea"},
                {"name": "imagingResults", "label": "Результаты инструментальных исследований", "type": "textarea"}
            ]
        },
        {
            "section": "Assessment",
            "label": "A - Оценка (Диагноз)",
            "fields": [
                {"name": "primaryDiagnosisICD10", "label": "Основной диагноз (МКБ-10)", "type": "icd10", "required": true},
                {"name": "primaryDiagnosisDescription", "label": "Описание основного диагноза", "type": "textarea", "required": true},
                {"name": "differentialDiagnosis", "label": "Дифференциальный диагноз", "type": "textarea"},
                {"name": "complications", "label": "Осложнения", "type": "textarea"},
                {"name": "riskFactors", "label": "Факторы риска", "type": "textarea"}
            ]
        },
        {
            "section": "Plan",
            "label": "P - План лечения",
            "fields": [
                {"name": "treatmentPlan", "label": "План лечения", "type": "textarea", "required": true},
                {"name": "medications", "label": "Назначенные лекарственные препараты", "type": "textarea"},
                {"name": "procedures", "label": "Назначенные процедуры и обследования", "type": "textarea"},
                {"name": "followUp", "label": "План наблюдения (сроки повторного осмотра)", "type": "textarea"},
                {"name": "patientEducation", "label": "Обучение пациента", "type": "textarea"}
            ]
        }
    ]'::jsonb,
    false,
    NOW(),
    false
);

-- ============================================
-- ШАБЛОН 2: ТЕРАПЕВТ - ПОВТОРНЫЙ ОСМОТР
-- ============================================
INSERT INTO "DocumentTemplates" (
    "Id", "Name", "Category", "TemplateContent", "TemplateType", 
    "Description", "IsActive", "FieldsJson", "AutoGenerate", 
    "CreatedAt", "IsDeleted"
) VALUES (
    gen_random_uuid(),
    'Повторный осмотр терапевта',
    'Осмотр врача',
    '{"template": "examination_therapist_followup"}',
    'JSON',
    'Повторный осмотр терапевта (динамическое наблюдение)',
    true,
    '[
        {
            "section": "Subjective",
            "label": "S - Субъективные данные",
            "fields": [
                {"name": "chiefComplaint", "label": "Жалобы на момент осмотра", "type": "textarea", "required": true},
                {"name": "changesSinceLastVisit", "label": "Динамика с предыдущего осмотра", "type": "textarea", "required": true},
                {"name": "medications", "label": "Принимаемые лекарства", "type": "textarea"},
                {"name": "tolerance", "label": "Переносимость лечения", "type": "textarea"}
            ]
        },
        {
            "section": "Objective",
            "label": "O - Объективные данные",
            "fields": [
                {
                    "subsection": "vitalSigns",
                    "label": "Витальные показатели",
                    "fields": [
                        {"name": "bloodPressureSystolic", "label": "АД систолическое", "type": "number", "required": true},
                        {"name": "bloodPressureDiastolic", "label": "АД диастолическое", "type": "number", "required": true},
                        {"name": "heartRate", "label": "Пульс", "type": "number", "required": true},
                        {"name": "temperature", "label": "Температура", "type": "number", "required": true},
                        {"name": "respiratoryRate", "label": "Частота дыхания", "type": "number"},
                        {"name": "spO2", "label": "SpO2", "type": "number"}
                    ]
                },
                {"name": "physicalExamination", "label": "Физикальное обследование", "type": "textarea", "required": true},
                {"name": "laboratoryResults", "label": "Результаты анализов", "type": "textarea"},
                {"name": "comparisonWithPrevious", "label": "Сравнение с предыдущим осмотром", "type": "textarea"}
            ]
        },
        {
            "section": "Assessment",
            "label": "A - Оценка",
            "fields": [
                {"name": "clinicalImpression", "label": "Клиническое впечатление", "type": "textarea", "required": true},
                {"name": "diagnosisUpdate", "label": "Коррекция диагноза (если необходимо)", "type": "textarea"},
                {"name": "progress", "label": "Динамика (улучшение/без изменений/ухудшение)", "type": "select", "options": ["улучшение", "без изменений", "ухудшение"], "required": true}
            ]
        },
        {
            "section": "Plan",
            "label": "P - План",
            "fields": [
                {"name": "treatmentPlan", "label": "Корректировка плана лечения", "type": "textarea", "required": true},
                {"name": "medications", "label": "Изменения в лекарственной терапии", "type": "textarea"},
                {"name": "followUp", "label": "Следующий осмотр", "type": "text"}
            ]
        }
    ]'::jsonb,
    false,
    NOW(),
    false
);

-- ============================================
-- ШАБЛОН 3: НЕВРОЛОГ - ПЕРВИЧНЫЙ ОСМОТР
-- ============================================
INSERT INTO "DocumentTemplates" (
    "Id", "Name", "Category", "TemplateContent", "TemplateType", 
    "Description", "IsActive", "FieldsJson", "AutoGenerate", 
    "CreatedAt", "IsDeleted"
) VALUES (
    gen_random_uuid(),
    'Первичный осмотр невролога',
    'Осмотр врача',
    '{"template": "examination_neurologist_primary"}',
    'JSON',
    'Первичный осмотр невролога с детальной неврологической оценкой',
    true,
    '[
        {
            "section": "Subjective",
            "label": "S - Субъективные данные",
            "fields": [
                {"name": "chiefComplaint", "label": "Основная жалоба", "type": "textarea", "required": true},
                {"name": "neurologicalSymptoms", "label": "Неврологические симптомы", "type": "textarea", "required": true},
                {"name": "historyOfPresentIllness", "label": "Анамнез заболевания", "type": "textarea", "required": true},
                {"name": "pastMedicalHistory", "label": "Перенесенные заболевания ЦНС", "type": "textarea"},
                {"name": "familyNeurologicalHistory", "label": "Семейный неврологический анамнез", "type": "textarea"},
                {"name": "medications", "label": "Принимаемые препараты", "type": "textarea"}
            ]
        },
        {
            "section": "Objective",
            "label": "O - Объективные данные",
            "fields": [
                {
                    "subsection": "vitalSigns",
                    "label": "Витальные показатели",
                    "fields": [
                        {"name": "bloodPressureSystolic", "label": "АД систолическое", "type": "number", "required": true},
                        {"name": "bloodPressureDiastolic", "label": "АД диастолическое", "type": "number", "required": true},
                        {"name": "heartRate", "label": "Пульс", "type": "number", "required": true},
                        {"name": "temperature", "label": "Температура", "type": "number", "required": true}
                    ]
                },
                {
                    "subsection": "neurologicalExamination",
                    "label": "Неврологический осмотр",
                    "fields": [
                        {"name": "consciousness", "label": "Сознание", "type": "select", "options": ["ясное", "оглушение", "сопор", "кома"], "required": true},
                        {"name": "mentalStatus", "label": "Психический статус", "type": "textarea"},
                        {"name": "speech", "label": "Речь", "type": "select", "options": ["сохранена", "дизартрия", "афазия"]},
                        {"name": "cranialNerves", "label": "Черепные нервы (I-XII)", "type": "textarea", "required": true},
                        {"name": "motorFunction", "label": "Двигательная функция", "type": "textarea", "required": true},
                        {"name": "muscleTone", "label": "Мышечный тонус", "type": "textarea", "required": true},
                        {"name": "muscleStrength", "label": "Сила мышц (по шкале 0-5)", "type": "textarea", "required": true},
                        {"name": "reflexes", "label": "Сухожильные рефлексы", "type": "textarea", "required": true},
                        {"name": "sensation", "label": "Чувствительность", "type": "textarea", "required": true},
                        {"name": "coordination", "label": "Координация движений", "type": "textarea", "required": true},
                        {"name": "gait", "label": "Походка", "type": "textarea"},
                        {"name": "balance", "label": "Равновесие", "type": "textarea"},
                        {"name": "meningealSigns", "label": "Менингеальные знаки", "type": "textarea"}
                    ]
                },
                {"name": "imagingResults", "label": "Результаты нейровизуализации (КТ, МРТ)", "type": "textarea"},
                {"name": "neurophysiologicalTests", "label": "Нейрофизиологические исследования (ЭЭГ, ЭМГ)", "type": "textarea"}
            ]
        },
        {
            "section": "Assessment",
            "label": "A - Оценка (Диагноз)",
            "fields": [
                {"name": "primaryDiagnosisICD10", "label": "Основной неврологический диагноз (МКБ-10)", "type": "icd10", "required": true},
                {"name": "primaryDiagnosisDescription", "label": "Описание диагноза", "type": "textarea", "required": true},
                {"name": "syndrome", "label": "Неврологический синдром", "type": "textarea"},
                {"name": "severity", "label": "Степень тяжести", "type": "select", "options": ["легкая", "средняя", "тяжелая"], "required": true}
            ]
        },
        {
            "section": "Plan",
            "label": "P - План лечения",
            "fields": [
                {"name": "treatmentPlan", "label": "План неврологического лечения", "type": "textarea", "required": true},
                {"name": "medications", "label": "Нейротропные препараты", "type": "textarea"},
                {"name": "rehabilitation", "label": "Реабилитационные мероприятия", "type": "textarea"},
                {"name": "followUp", "label": "План наблюдения", "type": "textarea"}
            ]
        }
    ]'::jsonb,
    false,
    NOW(),
    false
);

-- ============================================
-- ШАБЛОН 4: РЕАБИЛИТОЛОГ - ПЕРВИЧНЫЙ ОСМОТР
-- ============================================
INSERT INTO "DocumentTemplates" (
    "Id", "Name", "Category", "TemplateContent", "TemplateType", 
    "Description", "IsActive", "FieldsJson", "AutoGenerate", 
    "CreatedAt", "IsDeleted"
) VALUES (
    gen_random_uuid(),
    'Первичный осмотр реабилитолога',
    'Осмотр врача',
    '{"template": "examination_rehabilitologist_primary"}',
    'JSON',
    'Первичный осмотр реабилитолога для оценки функционального состояния и разработки программы реабилитации',
    true,
    '[
        {
            "section": "Subjective",
            "label": "S - Субъективные данные",
            "fields": [
                {"name": "chiefComplaint", "label": "Основная жалоба", "type": "textarea", "required": true},
                {"name": "functionalLimitations", "label": "Функциональные ограничения", "type": "textarea", "required": true},
                {"name": "dailyActivities", "label": "Способность к самообслуживанию", "type": "textarea", "required": true},
                {"name": "mobility", "label": "Подвижность и передвижение", "type": "textarea", "required": true},
                {"name": "workCapacity", "label": "Трудоспособность", "type": "textarea"},
                {"name": "previousRehabilitation", "label": "Предыдущие курсы реабилитации", "type": "textarea"}
            ]
        },
        {
            "section": "Objective",
            "label": "O - Объективные данные",
            "fields": [
                {
                    "subsection": "functionalAssessment",
                    "label": "Функциональная оценка",
                    "fields": [
                        {"name": "rangeOfMotion", "label": "Объем движений в суставах", "type": "textarea", "required": true},
                        {"name": "muscleStrength", "label": "Сила мышц (по шкале 0-5)", "type": "textarea", "required": true},
                        {"name": "balance", "label": "Баланс и стабильность", "type": "textarea", "required": true},
                        {"name": "coordination", "label": "Координация движений", "type": "textarea", "required": true},
                        {"name": "endurance", "label": "Выносливость", "type": "textarea"},
                        {"name": "painAssessment", "label": "Оценка боли (по ВАШ 0-10)", "type": "number", "min": 0, "max": 10},
                        {"name": "fimScore", "label": "FIM (Functional Independence Measure)", "type": "number", "min": 18, "max": 126}
                    ]
                },
                {
                    "subsection": "specialTests",
                    "label": "Специальные тесты",
                    "fields": [
                        {"name": "barthelIndex", "label": "Индекс Бартела", "type": "number", "min": 0, "max": 100},
                        {"name": "moca", "label": "MoCA (Montreal Cognitive Assessment)", "type": "number", "min": 0, "max": 30},
                        {"name": "miniMentalState", "label": "MMSE (Mini-Mental State Examination)", "type": "number", "min": 0, "max": 30}
                    ]
                },
                {"name": "physicalExamination", "label": "Физикальное обследование", "type": "textarea", "required": true},
                {"name": "contraindications", "label": "Противопоказания к реабилитации", "type": "textarea"}
            ]
        },
        {
            "section": "Assessment",
            "label": "A - Оценка",
            "fields": [
                {"name": "functionalDiagnosis", "label": "Функциональный диагноз", "type": "textarea", "required": true},
                {"name": "rehabilitationPotential", "label": "Реабилитационный потенциал", "type": "select", "options": ["высокий", "средний", "низкий"], "required": true},
                {"name": "rehabilitationGoals", "label": "Цели реабилитации", "type": "textarea", "required": true}
            ]
        },
        {
            "section": "Plan",
            "label": "P - План реабилитации",
            "fields": [
                {"name": "rehabilitationProgram", "label": "Программа реабилитации", "type": "textarea", "required": true},
                {"name": "physicalTherapy", "label": "Физическая реабилитация (ЛФК, массаж)", "type": "textarea"},
                {"name": "occupationalTherapy", "label": "Трудотерапия", "type": "textarea"},
                {"name": "speechTherapy", "label": "Логопедическая коррекция", "type": "textarea"},
                {"name": "psychologicalSupport", "label": "Психологическая поддержка", "type": "textarea"},
                {"name": "duration", "label": "Срок реабилитации", "type": "text"},
                {"name": "followUp", "label": "План наблюдения", "type": "textarea"}
            ]
        }
    ]'::jsonb,
    false,
    NOW(),
    false
);

-- ============================================
-- ШАБЛОН 5: КАРДИОЛОГ - ПЕРВИЧНЫЙ ОСМОТР
-- ============================================
INSERT INTO "DocumentTemplates" (
    "Id", "Name", "Category", "TemplateContent", "TemplateType", 
    "Description", "IsActive", "FieldsJson", "AutoGenerate", 
    "CreatedAt", "IsDeleted"
) VALUES (
    gen_random_uuid(),
    'Первичный осмотр кардиолога',
    'Осмотр врача',
    '{"template": "examination_cardiologist_primary"}',
    'JSON',
    'Первичный осмотр кардиолога с полной оценкой сердечно-сосудистой системы',
    true,
    '[
        {
            "section": "Subjective",
            "label": "S - Субъективные данные",
            "fields": [
                {"name": "chiefComplaint", "label": "Основная жалоба", "type": "textarea", "required": true},
                {"name": "cardiacSymptoms", "label": "Кардиальные симптомы (боль в груди, одышка, сердцебиение, отеки)", "type": "textarea", "required": true},
                {"name": "historyOfPresentIllness", "label": "Анамнез заболевания", "type": "textarea", "required": true},
                {"name": "riskFactors", "label": "Факторы риска сердечно-сосудистых заболеваний", "type": "textarea", "required": true},
                {"name": "familyCardiacHistory", "label": "Семейный кардиологический анамнез", "type": "textarea"},
                {"name": "medications", "label": "Принимаемые кардиологические препараты", "type": "textarea"}
            ]
        },
        {
            "section": "Objective",
            "label": "O - Объективные данные",
            "fields": [
                {
                    "subsection": "vitalSigns",
                    "label": "Витальные показатели",
                    "fields": [
                        {"name": "bloodPressureSystolic", "label": "АД систолическое", "type": "number", "required": true},
                        {"name": "bloodPressureDiastolic", "label": "АД диастолическое", "type": "number", "required": true},
                        {"name": "heartRate", "label": "ЧСС (уд/мин)", "type": "number", "required": true},
                        {"name": "rhythm", "label": "Ритм сердца", "type": "select", "options": ["регулярный", "нерегулярный"], "required": true},
                        {"name": "respiratoryRate", "label": "Частота дыхания", "type": "number", "required": true},
                        {"name": "spO2", "label": "SpO2 (%)", "type": "number", "required": true}
                    ]
                },
                {
                    "subsection": "cardiovascularExamination",
                    "label": "Осмотр сердечно-сосудистой системы",
                    "fields": [
                        {"name": "heartSounds", "label": "Тоны сердца (I, II, III, IV)", "type": "textarea", "required": true},
                        {"name": "murmurs", "label": "Шумы сердца (систолические, диастолические)", "type": "textarea"},
                        {"name": "pulses", "label": "Пульс на периферических артериях", "type": "textarea", "required": true},
                        {"name": "jugularVein", "label": "Яремные вены (набухание, пульсация)", "type": "textarea"},
                        {"name": "heartBorder", "label": "Границы сердца (перкуссия)", "type": "textarea"},
                        {"name": "heartSize", "label": "Размеры сердца (пальпация)", "type": "textarea"},
                        {"name": "peripheralEdema", "label": "Периферические отеки", "type": "textarea"},
                        {"name": "cyanosis", "label": "Цианоз", "type": "select", "options": ["нет", "периферический", "центральный"]}
                    ]
                },
                {"name": "ecgResults", "label": "Результаты ЭКГ", "type": "textarea"},
                {"name": "echocardiography", "label": "Результаты ЭхоКГ", "type": "textarea"},
                {"name": "stressTest", "label": "Результаты нагрузочных тестов", "type": "textarea"},
                {"name": "laboratoryResults", "label": "Лабораторные исследования (липидограмма, тропонины, BNP)", "type": "textarea"}
            ]
        },
        {
            "section": "Assessment",
            "label": "A - Оценка (Диагноз)",
            "fields": [
                {"name": "primaryDiagnosisICD10", "label": "Основной кардиологический диагноз (МКБ-10)", "type": "icd10", "required": true},
                {"name": "primaryDiagnosisDescription", "label": "Описание диагноза", "type": "textarea", "required": true},
                {"name": "functionalClass", "label": "Функциональный класс (NYHA I-IV)", "type": "select", "options": ["NYHA I", "NYHA II", "NYHA III", "NYHA IV"]},
                {"name": "riskStratification", "label": "Стратификация риска", "type": "select", "options": ["низкий", "средний", "высокий", "очень высокий"], "required": true}
            ]
        },
        {
            "section": "Plan",
            "label": "P - План лечения",
            "fields": [
                {"name": "treatmentPlan", "label": "План кардиологического лечения", "type": "textarea", "required": true},
                {"name": "medications", "label": "Кардиологические препараты (антигипертензивные, антиаритмические и др.)", "type": "textarea"},
                {"name": "lifestyleModifications", "label": "Модификация образа жизни", "type": "textarea"},
                {"name": "interventionalProcedures", "label": "Инвазивные процедуры (при необходимости)", "type": "textarea"},
                {"name": "followUp", "label": "План наблюдения", "type": "textarea"}
            ]
        }
    ]'::jsonb,
    false,
    NOW(),
    false
);

-- ============================================
-- ШАБЛОН 6: ОРТОПЕД - ПЕРВИЧНЫЙ ОСМОТР
-- ============================================
INSERT INTO "DocumentTemplates" (
    "Id", "Name", "Category", "TemplateContent", "TemplateType", 
    "Description", "IsActive", "FieldsJson", "AutoGenerate", 
    "CreatedAt", "IsDeleted"
) VALUES (
    gen_random_uuid(),
    'Первичный осмотр ортопеда',
    'Осмотр врача',
    '{"template": "examination_orthopedist_primary"}',
    'JSON',
    'Первичный осмотр ортопеда-травматолога с оценкой опорно-двигательного аппарата',
    true,
    '[
        {
            "section": "Subjective",
            "label": "S - Субъективные данные",
            "fields": [
                {"name": "chiefComplaint", "label": "Основная жалоба", "type": "textarea", "required": true},
                {"name": "painLocation", "label": "Локализация боли", "type": "textarea", "required": true},
                {"name": "painCharacter", "label": "Характер боли", "type": "select", "options": ["острая", "тупая", "ноющая", "жгучая", "стреляющая"], "required": true},
                {"name": "painIntensity", "label": "Интенсивность боли (ВАШ 0-10)", "type": "number", "min": 0, "max": 10, "required": true},
                {"name": "traumaHistory", "label": "История травмы (если есть)", "type": "textarea"},
                {"name": "limitationOfMovements", "label": "Ограничение движений", "type": "textarea", "required": true},
                {"name": "previousSurgeries", "label": "Перенесенные операции на ОДА", "type": "textarea"}
            ]
        },
        {
            "section": "Objective",
            "label": "O - Объективные данные",
            "fields": [
                {
                    "subsection": "orthopedicExamination",
                    "label": "Ортопедический осмотр",
                    "fields": [
                        {"name": "posture", "label": "Осанка", "type": "textarea", "required": true},
                        {"name": "gait", "label": "Походка", "type": "textarea", "required": true},
                        {"name": "limbLength", "label": "Длина конечностей (симметрия)", "type": "textarea"},
                        {"name": "deformities", "label": "Деформации", "type": "textarea"},
                        {"name": "rangeOfMotion", "label": "Объем движений в суставах", "type": "textarea", "required": true},
                        {"name": "muscleStrength", "label": "Сила мышц (по шкале 0-5)", "type": "textarea", "required": true},
                        {"name": "muscleTone", "label": "Мышечный тонус", "type": "textarea"},
                        {"name": "sensation", "label": "Чувствительность", "type": "textarea"},
                        {"name": "reflexes", "label": "Сухожильные рефлексы", "type": "textarea"},
                        {"name": "swelling", "label": "Отечность", "type": "textarea"},
                        {"name": "skinChanges", "label": "Изменения кожных покровов", "type": "textarea"}
                    ]
                },
                {"name": "xrayResults", "label": "Результаты рентгенографии", "type": "textarea"},
                {"name": "ctScanResults", "label": "Результаты КТ", "type": "textarea"},
                {"name": "mriResults", "label": "Результаты МРТ", "type": "textarea"},
                {"name": "ultrasoundResults", "label": "Результаты УЗИ суставов", "type": "textarea"}
            ]
        },
        {
            "section": "Assessment",
            "label": "A - Оценка (Диагноз)",
            "fields": [
                {"name": "primaryDiagnosisICD10", "label": "Основной ортопедический диагноз (МКБ-10)", "type": "icd10", "required": true},
                {"name": "primaryDiagnosisDescription", "label": "Описание диагноза", "type": "textarea", "required": true},
                {"name": "severity", "label": "Степень тяжести", "type": "select", "options": ["легкая", "средняя", "тяжелая"], "required": true},
                {"name": "functionalLimitation", "label": "Функциональные ограничения", "type": "textarea"}
            ]
        },
        {
            "section": "Plan",
            "label": "P - План лечения",
            "fields": [
                {"name": "treatmentPlan", "label": "План ортопедического лечения", "type": "textarea", "required": true},
                {"name": "conservativeTreatment", "label": "Консервативное лечение", "type": "textarea"},
                {"name": "surgicalTreatment", "label": "Хирургическое лечение (при необходимости)", "type": "textarea"},
                {"name": "orthopedicDevices", "label": "Ортопедические изделия (ортезы, корсеты и др.)", "type": "textarea"},
                {"name": "physicalTherapy", "label": "Физическая реабилитация", "type": "textarea"},
                {"name": "followUp", "label": "План наблюдения", "type": "textarea"}
            ]
        }
    ]'::jsonb,
    false,
    NOW(),
    false
);

-- ============================================
-- ШАБЛОН 7: ФИЗИОТЕРАПЕВТ - ПЕРВИЧНЫЙ ОСМОТР
-- ============================================
INSERT INTO "DocumentTemplates" (
    "Id", "Name", "Category", "TemplateContent", "TemplateType", 
    "Description", "IsActive", "FieldsJson", "AutoGenerate", 
    "CreatedAt", "IsDeleted"
) VALUES (
    gen_random_uuid(),
    'Первичный осмотр физиотерапевта',
    'Осмотр врача',
    '{"template": "examination_physiotherapist_primary"}',
    'JSON',
    'Первичный осмотр физиотерапевта для назначения физиотерапевтических процедур',
    true,
    '[
        {
            "section": "Subjective",
            "label": "S - Субъективные данные",
            "fields": [
                {"name": "chiefComplaint", "label": "Основная жалоба", "type": "textarea", "required": true},
                {"name": "indicationsForPhysiotherapy", "label": "Показания к физиотерапии", "type": "textarea", "required": true},
                {"name": "previousPhysiotherapy", "label": "Предыдущие курсы физиотерапии", "type": "textarea"},
                {"name": "tolerance", "label": "Переносимость физиотерапевтических процедур", "type": "textarea"}
            ]
        },
        {
            "section": "Objective",
            "label": "O - Объективные данные",
            "fields": [
                {
                    "subsection": "contraindicationsAssessment",
                    "label": "Оценка противопоказаний",
                    "fields": [
                        {"name": "absoluteContraindications", "label": "Абсолютные противопоказания", "type": "textarea"},
                        {"name": "relativeContraindications", "label": "Относительные противопоказания", "type": "textarea"},
                        {"name": "metalImplants", "label": "Металлические имплантаты", "type": "select", "options": ["нет", "есть"]},
                        {"name": "pregnancy", "label": "Беременность", "type": "select", "options": ["нет", "есть"]},
                        {"name": "pacemaker", "label": "Электрокардиостимулятор", "type": "select", "options": ["нет", "есть"]},
                        {"name": "oncology", "label": "Онкологические заболевания", "type": "select", "options": ["нет", "есть"]},
                        {"name": "bloodClottingDisorders", "label": "Нарушения свертываемости крови", "type": "select", "options": ["нет", "есть"]}
                    ]
                },
                {"name": "functionalStatus", "label": "Функциональное состояние пациента", "type": "textarea", "required": true},
                {"name": "localChanges", "label": "Локальные изменения в области воздействия", "type": "textarea", "required": true}
            ]
        },
        {
            "section": "Assessment",
            "label": "A - Оценка",
            "fields": [
                {"name": "physiotherapyIndications", "label": "Показания к физиотерапии", "type": "textarea", "required": true},
                {"name": "treatmentGoals", "label": "Цели физиотерапевтического лечения", "type": "textarea", "required": true}
            ]
        },
        {
            "section": "Plan",
            "label": "P - План физиотерапии",
            "fields": [
                {"name": "physiotherapyMethods", "label": "Методы физиотерапии", "type": "textarea", "required": true},
                {"name": "procedures", "label": "Назначенные процедуры (электротерапия, магнитотерапия, лазеротерапия и др.)", "type": "textarea", "required": true},
                {"name": "parameters", "label": "Параметры процедур (доза, время, частота)", "type": "textarea", "required": true},
                {"name": "numberOfSessions", "label": "Количество сеансов", "type": "number", "required": true},
                {"name": "frequency", "label": "Частота проведения (ежедневно, через день и др.)", "type": "text", "required": true},
                {"name": "followUp", "label": "План наблюдения и оценки эффективности", "type": "textarea"}
            ]
        }
    ]'::jsonb,
    false,
    NOW(),
    false
);

-- ============================================
-- ШАБЛОН 8: ЛОГОПЕД - ПЕРВИЧНЫЙ ОСМОТР
-- ============================================
INSERT INTO "DocumentTemplates" (
    "Id", "Name", "Category", "TemplateContent", "TemplateType", 
    "Description", "IsActive", "FieldsJson", "AutoGenerate", 
    "CreatedAt", "IsDeleted"
) VALUES (
    gen_random_uuid(),
    'Первичный осмотр логопеда',
    'Осмотр врача',
    '{"template": "examination_speech_therapist_primary"}',
    'JSON',
    'Первичный осмотр логопеда с оценкой речевой функции',
    true,
    '[
        {
            "section": "Subjective",
            "label": "S - Субъективные данные",
            "fields": [
                {"name": "chiefComplaint", "label": "Основная жалоба", "type": "textarea", "required": true},
                {"name": "speechDevelopment", "label": "Развитие речи в детстве (для взрослых - анамнез)", "type": "textarea"},
                {"name": "onsetOfDisorder", "label": "Начало речевого расстройства", "type": "textarea"},
                {"name": "previousLogopedicTreatment", "label": "Предыдущее логопедическое лечение", "type": "textarea"}
            ]
        },
        {
            "section": "Objective",
            "label": "O - Объективные данные",
            "fields": [
                {
                    "subsection": "speechExamination",
                    "label": "Логопедическое обследование",
                    "fields": [
                        {"name": "speechArticulation", "label": "Артикуляция звуков", "type": "textarea", "required": true},
                        {"name": "phonemicHearing", "label": "Фонематический слух", "type": "textarea", "required": true},
                        {"name": "vocabulary", "label": "Словарный запас", "type": "textarea", "required": true},
                        {"name": "grammar", "label": "Грамматический строй речи", "type": "textarea", "required": true},
                        {"name": "sentenceStructure", "label": "Строение предложений", "type": "textarea"},
                        {"name": "reading", "label": "Навыки чтения", "type": "textarea"},
                        {"name": "writing", "label": "Навыки письма", "type": "textarea"},
                        {"name": "speechFluency", "label": "Плавность речи (заикание)", "type": "textarea"},
                        {"name": "voice", "label": "Голос (тембр, сила, высота)", "type": "textarea"},
                        {"name": "respiration", "label": "Речевое дыхание", "type": "textarea"},
                        {"name": "oralMotorSkills", "label": "Орально-моторные навыки", "type": "textarea", "required": true},
                        {"name": "swallowing", "label": "Глотание (дисфагия)", "type": "textarea"}
                    ]
                },
                {"name": "cognitiveFunctions", "label": "Когнитивные функции (память, внимание, мышление)", "type": "textarea"},
                {"name": "hearing", "label": "Состояние слуха", "type": "textarea"}
            ]
        },
        {
            "section": "Assessment",
            "label": "A - Оценка (Диагноз)",
            "fields": [
                {"name": "speechDiagnosis", "label": "Логопедический диагноз", "type": "textarea", "required": true},
                {"name": "severity", "label": "Степень тяжести речевого расстройства", "type": "select", "options": ["легкая", "средняя", "тяжелая"], "required": true},
                {"name": "prognosis", "label": "Прогноз коррекции", "type": "select", "options": ["благоприятный", "относительно благоприятный", "неблагоприятный"], "required": true}
            ]
        },
        {
            "section": "Plan",
            "label": "P - План коррекции",
            "fields": [
                {"name": "correctionPlan", "label": "План логопедической коррекции", "type": "textarea", "required": true},
                {"name": "methods", "label": "Методы коррекции", "type": "textarea", "required": true},
                {"name": "exercises", "label": "Упражнения для самостоятельной работы", "type": "textarea"},
                {"name": "frequencyOfSessions", "label": "Частота занятий", "type": "text", "required": true},
                {"name": "duration", "label": "Срок коррекции", "type": "text"},
                {"name": "parentalInvolvement", "label": "Участие родственников в коррекции (для детей)", "type": "textarea"}
            ]
        }
    ]'::jsonb,
    false,
    NOW(),
    false
);

-- ============================================
-- ШАБЛОН 9: ПСИХОЛОГ - ПЕРВИЧНАЯ КОНСУЛЬТАЦИЯ
-- ============================================
INSERT INTO "DocumentTemplates" (
    "Id", "Name", "Category", "TemplateContent", "TemplateType", 
    "Description", "IsActive", "FieldsJson", "AutoGenerate", 
    "CreatedAt", "IsDeleted"
) VALUES (
    gen_random_uuid(),
    'Первичная консультация психолога',
    'Осмотр врача',
    '{"template": "examination_psychologist_primary"}',
    'JSON',
    'Первичная консультация психолога с психологической оценкой',
    true,
    '[
        {
            "section": "Subjective",
            "label": "S - Субъективные данные",
            "fields": [
                {"name": "chiefComplaint", "label": "Основная жалоба", "type": "textarea", "required": true},
                {"name": "psychologicalSymptoms", "label": "Психологические симптомы (тревога, депрессия, страх и др.)", "type": "textarea", "required": true},
                {"name": "emotionalState", "label": "Эмоциональное состояние", "type": "textarea", "required": true},
                {"name": "sleepDisorders", "label": "Нарушения сна", "type": "textarea"},
                {"name": "appetite", "label": "Аппетит", "type": "textarea"},
                {"name": "socialRelations", "label": "Социальные отношения", "type": "textarea"},
                {"name": "workOrStudy", "label": "Трудовая/учебная деятельность", "type": "textarea"},
                {"name": "stressFactors", "label": "Стрессовые факторы", "type": "textarea"}
            ]
        },
        {
            "section": "Objective",
            "label": "O - Объективные данные",
            "fields": [
                {
                    "subsection": "psychologicalTesting",
                    "label": "Психологическое тестирование",
                    "fields": [
                        {"name": "miniMentalState", "label": "MMSE (Mini-Mental State Examination)", "type": "number", "min": 0, "max": 30},
                        {"name": "moca", "label": "MoCA (Montreal Cognitive Assessment)", "type": "number", "min": 0, "max": 30},
                        {"name": "depressionScale", "label": "Шкала депрессии (PHQ-9, BDI)", "type": "number"},
                        {"name": "anxietyScale", "label": "Шкала тревоги (GAD-7, HADS)", "type": "number"},
                        {"name": "cognitiveFunction", "label": "Когнитивные функции", "type": "textarea", "required": true}
                    ]
                },
                {
                    "subsection": "behavioralObservation",
                    "label": "Поведенческое наблюдение",
                    "fields": [
                        {"name": "appearance", "label": "Внешний вид", "type": "textarea"},
                        {"name": "behavior", "label": "Поведение", "type": "textarea", "required": true},
                        {"name": "speech", "label": "Речь (темп, интонация, содержание)", "type": "textarea"},
                        {"name": "mood", "label": "Настроение", "type": "textarea", "required": true},
                        {"name": "affect", "label": "Аффект", "type": "textarea"},
                        {"name": "thoughtProcess", "label": "Процесс мышления", "type": "textarea"},
                        {"name": "thoughtContent", "label": "Содержание мыслей", "type": "textarea"},
                        {"name": "suicidalIdeation", "label": "Суицидальные мысли", "type": "select", "options": ["нет", "пассивные", "активные"], "required": true}
                    ]
                }
            ]
        },
        {
            "section": "Assessment",
            "label": "A - Оценка",
            "fields": [
                {"name": "psychologicalDiagnosis", "label": "Психологический диагноз/проблема", "type": "textarea", "required": true},
                {"name": "severity", "label": "Степень тяжести", "type": "select", "options": ["легкая", "средняя", "тяжелая"], "required": true},
                {"name": "riskAssessment", "label": "Оценка рисков (суицид, агрессия)", "type": "select", "options": ["низкий", "средний", "высокий"], "required": true},
                {"name": "prognosis", "label": "Прогноз", "type": "select", "options": ["благоприятный", "относительно благоприятный", "осторожный"]}
            ]
        },
        {
            "section": "Plan",
            "label": "P - План психологической помощи",
            "fields": [
                {"name": "psychotherapyPlan", "label": "План психотерапии", "type": "textarea", "required": true},
                {"name": "psychotherapyMethods", "label": "Методы психотерапии (КПТ, гештальт, арт-терапия и др.)", "type": "textarea"},
                {"name": "frequencyOfSessions", "label": "Частота сеансов", "type": "text", "required": true},
                {"name": "duration", "label": "Срок психотерапии", "type": "text"},
                {"name": "referralToPsychiatrist", "label": "Направление к психиатру (при необходимости)", "type": "select", "options": ["не требуется", "требуется"]},
                {"name": "crisisIntervention", "label": "Кризисная интервенция (при необходимости)", "type": "textarea"}
            ]
        }
    ]'::jsonb,
    false,
    NOW(),
    false
);

-- ============================================
-- ШАБЛОН 10: РЕАБИЛИТОЛОГ - ПОВТОРНЫЙ ОСМОТР
-- ============================================
INSERT INTO "DocumentTemplates" (
    "Id", "Name", "Category", "TemplateContent", "TemplateType", 
    "Description", "IsActive", "FieldsJson", "AutoGenerate", 
    "CreatedAt", "IsDeleted"
) VALUES (
    gen_random_uuid(),
    'Повторный осмотр реабилитолога',
    'Осмотр врача',
    '{"template": "examination_rehabilitologist_followup"}',
    'JSON',
    'Повторный осмотр реабилитолога для оценки динамики реабилитации',
    true,
    '[
        {
            "section": "Subjective",
            "label": "S - Субъективные данные",
            "fields": [
                {"name": "chiefComplaint", "label": "Жалобы на момент осмотра", "type": "textarea", "required": true},
                {"name": "changesSinceLastVisit", "label": "Изменения с предыдущего осмотра", "type": "textarea", "required": true},
                {"name": "adherenceToRehabilitation", "label": "Соблюдение программы реабилитации", "type": "textarea", "required": true},
                {"name": "tolerance", "label": "Переносимость реабилитационных мероприятий", "type": "textarea"}
            ]
        },
        {
            "section": "Objective",
            "label": "O - Объективные данные",
            "fields": [
                {
                    "subsection": "functionalReassessment",
                    "label": "Повторная функциональная оценка",
                    "fields": [
                        {"name": "rangeOfMotionComparison", "label": "Объем движений (сравнение с предыдущим осмотром)", "type": "textarea", "required": true},
                        {"name": "muscleStrengthComparison", "label": "Сила мышц (динамика)", "type": "textarea", "required": true},
                        {"name": "balanceComparison", "label": "Баланс (динамика)", "type": "textarea", "required": true},
                        {"name": "painAssessmentCurrent", "label": "Оценка боли (текущая ВАШ 0-10)", "type": "number", "min": 0, "max": 10},
                        {"name": "painAssessmentPrevious", "label": "Оценка боли (предыдущая ВАШ 0-10)", "type": "number", "min": 0, "max": 10},
                        {"name": "fimScoreCurrent", "label": "FIM (текущий)", "type": "number", "min": 18, "max": 126},
                        {"name": "fimScorePrevious", "label": "FIM (предыдущий)", "type": "number", "min": 18, "max": 126}
                    ]
                },
                {"name": "progress", "label": "Достигнутый прогресс", "type": "textarea", "required": true},
                {"name": "complications", "label": "Осложнения или нежелательные явления", "type": "textarea"}
            ]
        },
        {
            "section": "Assessment",
            "label": "A - Оценка",
            "fields": [
                {"name": "rehabilitationEffectiveness", "label": "Эффективность реабилитации", "type": "select", "options": ["эффективна", "частично эффективна", "неэффективна"], "required": true},
                {"name": "functionalImprovement", "label": "Функциональное улучшение", "type": "select", "options": ["значительное", "умеренное", "минимальное", "нет улучшения"], "required": true},
                {"name": "rehabilitationPotential", "label": "Реабилитационный потенциал (текущий)", "type": "select", "options": ["высокий", "средний", "низкий"], "required": true}
            ]
        },
        {
            "section": "Plan",
            "label": "P - Корректировка плана реабилитации",
            "fields": [
                {"name": "adjustedProgram", "label": "Скорректированная программа реабилитации", "type": "textarea", "required": true},
                {"name": "modifiedInterventions", "label": "Изменения в реабилитационных мероприятиях", "type": "textarea"},
                {"name": "newGoals", "label": "Новые цели реабилитации", "type": "textarea"},
                {"name": "durationExtension", "label": "Продление срока реабилитации (при необходимости)", "type": "text"},
                {"name": "followUp", "label": "Следующий осмотр", "type": "text"}
            ]
        }
    ]'::jsonb,
    false,
    NOW(),
    false
);

-- ============================================
-- ШАБЛОН 11: ЛФК СПЕЦИАЛИСТ - ОЦЕНКА
-- ============================================
INSERT INTO "DocumentTemplates" (
    "Id", "Name", "Category", "TemplateContent", "TemplateType", 
    "Description", "IsActive", "FieldsJson", "AutoGenerate", 
    "CreatedAt", "IsDeleted"
) VALUES (
    gen_random_uuid(),
    'Оценка специалиста ЛФК',
    'Осмотр врача',
    '{"template": "examination_lfk_specialist"}',
    'JSON',
    'Первичная оценка специалиста ЛФК для разработки программы лечебной физкультуры',
    true,
    '[
        {
            "section": "Subjective",
            "label": "S - Субъективные данные",
            "fields": [
                {"name": "chiefComplaint", "label": "Основная жалоба", "type": "textarea", "required": true},
                {"name": "functionalLimitations", "label": "Функциональные ограничения", "type": "textarea", "required": true},
                {"name": "painLocation", "label": "Локализация боли (если есть)", "type": "textarea"},
                {"name": "painIntensity", "label": "Интенсивность боли (ВАШ 0-10)", "type": "number", "min": 0, "max": 10},
                {"name": "previousExerciseExperience", "label": "Предыдущий опыт занятий ЛФК", "type": "textarea"}
            ]
        },
        {
            "section": "Objective",
            "label": "O - Объективные данные",
            "fields": [
                {
                    "subsection": "physicalAssessment",
                    "label": "Физическая оценка",
                    "fields": [
                        {"name": "rangeOfMotion", "label": "Объем движений в суставах", "type": "textarea", "required": true},
                        {"name": "muscleStrength", "label": "Сила мышц (по шкале 0-5)", "type": "textarea", "required": true},
                        {"name": "muscleTone", "label": "Мышечный тонус", "type": "textarea", "required": true},
                        {"name": "flexibility", "label": "Гибкость", "type": "textarea"},
                        {"name": "balance", "label": "Баланс и координация", "type": "textarea", "required": true},
                        {"name": "endurance", "label": "Выносливость (6-минутная ходьба и др.)", "type": "textarea"},
                        {"name": "gait", "label": "Походка", "type": "textarea", "required": true},
                        {"name": "posture", "label": "Осанка", "type": "textarea", "required": true}
                    ]
                },
                {"name": "contraindications", "label": "Противопоказания к ЛФК", "type": "textarea", "required": true},
                {"name": "vitalSigns", "label": "Витальные показатели (ЧСС, АД)", "type": "textarea"}
            ]
        },
        {
            "section": "Assessment",
            "label": "A - Оценка",
            "fields": [
                {"name": "functionalAssessment", "label": "Функциональная оценка", "type": "textarea", "required": true},
                {"name": "exerciseCapacity", "label": "Толерантность к физической нагрузке", "type": "select", "options": ["низкая", "средняя", "высокая"], "required": true},
                {"name": "rehabilitationPotential", "label": "Реабилитационный потенциал", "type": "select", "options": ["высокий", "средний", "низкий"], "required": true}
            ]
        },
        {
            "section": "Plan",
            "label": "P - Программа ЛФК",
            "fields": [
                {"name": "exerciseProgram", "label": "Программа упражнений", "type": "textarea", "required": true},
                {"name": "exerciseTypes", "label": "Типы упражнений (активные, пассивные, изометрические и др.)", "type": "textarea", "required": true},
                {"name": "setsAndRepetitions", "label": "Количество подходов и повторений", "type": "textarea", "required": true},
                {"name": "frequency", "label": "Частота занятий", "type": "text", "required": true},
                {"name": "duration", "label": "Длительность занятий", "type": "text", "required": true},
                {"name": "homeExercises", "label": "Упражнения для домашнего выполнения", "type": "textarea"},
                {"name": "precautions", "label": "Меры предосторожности", "type": "textarea", "required": true},
                {"name": "followUp", "label": "План наблюдения", "type": "textarea"}
            ]
        }
    ]'::jsonb,
    false,
    NOW(),
    false
);

-- ============================================
-- ШАБЛОН 12: МАССАЖИСТ - ОЦЕНКА
-- ============================================
INSERT INTO "DocumentTemplates" (
    "Id", "Name", "Category", "TemplateContent", "TemplateType", 
    "Description", "IsActive", "FieldsJson", "AutoGenerate", 
    "CreatedAt", "IsDeleted"
) VALUES (
    gen_random_uuid(),
    'Оценка массажиста',
    'Осмотр врача',
    '{"template": "examination_masseur"}',
    'JSON',
    'Первичная оценка массажиста для назначения массажа',
    true,
    '[
        {
            "section": "Subjective",
            "label": "S - Субъективные данные",
            "fields": [
                {"name": "chiefComplaint", "label": "Основная жалоба", "type": "textarea", "required": true},
                {"name": "painLocation", "label": "Локализация боли/дискомфорта", "type": "textarea", "required": true},
                {"name": "painCharacter", "label": "Характер боли", "type": "select", "options": ["острая", "тупая", "ноющая", "стреляющая"], "required": true},
                {"name": "painIntensity", "label": "Интенсивность боли (ВАШ 0-10)", "type": "number", "min": 0, "max": 10, "required": true},
                {"name": "triggerFactors", "label": "Провоцирующие факторы", "type": "textarea"}
            ]
        },
        {
            "section": "Objective",
            "label": "O - Объективные данные",
            "fields": [
                {
                    "subsection": "palpationExamination",
                    "label": "Пальпаторное обследование",
                    "fields": [
                        {"name": "skinCondition", "label": "Состояние кожных покровов", "type": "textarea", "required": true},
                        {"name": "muscleTone", "label": "Мышечный тонус", "type": "textarea", "required": true},
                        {"name": "triggerPoints", "label": "Триггерные точки", "type": "textarea"},
                        {"name": "muscleSpasms", "label": "Мышечные спазмы", "type": "textarea"},
                        {"name": "swelling", "label": "Отечность", "type": "textarea"},
                        {"name": "temperature", "label": "Температура тканей", "type": "textarea"},
                        {"name": "tissueTexture", "label": "Текстура тканей", "type": "textarea"},
                        {"name": "rangeOfMotion", "label": "Объем движений", "type": "textarea", "required": true}
                    ]
                },
                {"name": "contraindications", "label": "Противопоказания к массажу", "type": "textarea", "required": true},
                {"name": "skinLesions", "label": "Кожные повреждения/заболевания", "type": "textarea"},
                {"name": "recentInjuries", "label": "Недавние травмы", "type": "textarea"}
            ]
        },
        {
            "section": "Assessment",
            "label": "A - Оценка",
            "fields": [
                {"name": "massageIndications", "label": "Показания к массажу", "type": "textarea", "required": true},
                {"name": "treatmentGoals", "label": "Цели массажного лечения", "type": "textarea", "required": true}
            ]
        },
        {
            "section": "Plan",
            "label": "P - План массажа",
            "fields": [
                {"name": "massageTechnique", "label": "Методика массажа (классический, сегментарный, точечный и др.)", "type": "textarea", "required": true},
                {"name": "massageArea", "label": "Зона массажа", "type": "textarea", "required": true},
                {"name": "massageMethods", "label": "Приемы массажа (поглаживание, растирание, разминание, вибрация)", "type": "textarea", "required": true},
                {"name": "duration", "label": "Длительность сеанса", "type": "text", "required": true},
                {"name": "numberOfSessions", "label": "Количество сеансов", "type": "number", "required": true},
                {"name": "frequency", "label": "Частота проведения", "type": "text", "required": true},
                {"name": "followUp", "label": "План наблюдения", "type": "textarea"}
            ]
        }
    ]'::jsonb,
    false,
    NOW(),
    false
);

-- ============================================
-- ШАБЛОН 13: НЕВРОЛОГ - ПОВТОРНЫЙ ОСМОТР
-- ============================================
INSERT INTO "DocumentTemplates" (
    "Id", "Name", "Category", "TemplateContent", "TemplateType", 
    "Description", "IsActive", "FieldsJson", "AutoGenerate", 
    "CreatedAt", "IsDeleted"
) VALUES (
    gen_random_uuid(),
    'Повторный осмотр невролога',
    'Осмотр врача',
    '{"template": "examination_neurologist_followup"}',
    'JSON',
    'Повторный осмотр невролога для оценки динамики неврологического статуса',
    true,
    '[
        {
            "section": "Subjective",
            "label": "S - Субъективные данные",
            "fields": [
                {"name": "chiefComplaint", "label": "Жалобы на момент осмотра", "type": "textarea", "required": true},
                {"name": "changesSinceLastVisit", "label": "Изменения с предыдущего осмотра", "type": "textarea", "required": true},
                {"name": "treatmentTolerance", "label": "Переносимость лечения", "type": "textarea"},
                {"name": "medications", "label": "Принимаемые препараты", "type": "textarea"}
            ]
        },
        {
            "section": "Objective",
            "label": "O - Объективные данные",
            "fields": [
                {
                    "subsection": "neurologicalReassessment",
                    "label": "Повторная неврологическая оценка",
                    "fields": [
                        {"name": "consciousness", "label": "Сознание", "type": "select", "options": ["ясное", "оглушение", "сопор", "кома"], "required": true},
                        {"name": "cranialNervesComparison", "label": "Черепные нервы (сравнение)", "type": "textarea", "required": true},
                        {"name": "motorFunctionComparison", "label": "Двигательная функция (динамика)", "type": "textarea", "required": true},
                        {"name": "muscleStrengthComparison", "label": "Сила мышц (динамика)", "type": "textarea", "required": true},
                        {"name": "reflexesComparison", "label": "Рефлексы (динамика)", "type": "textarea"},
                        {"name": "sensationComparison", "label": "Чувствительность (динамика)", "type": "textarea"},
                        {"name": "coordinationComparison", "label": "Координация (динамика)", "type": "textarea"}
                    ]
                },
                {"name": "newFindings", "label": "Новые находки", "type": "textarea"},
                {"name": "progress", "label": "Динамика (улучшение/стабильность/ухудшение)", "type": "select", "options": ["улучшение", "стабильность", "ухудшение"], "required": true}
            ]
        },
        {
            "section": "Assessment",
            "label": "A - Оценка",
            "fields": [
                {"name": "clinicalImpression", "label": "Клиническое впечатление", "type": "textarea", "required": true},
                {"name": "diagnosisUpdate", "label": "Коррекция диагноза (если необходимо)", "type": "textarea"},
                {"name": "severityChange", "label": "Изменение степени тяжести", "type": "select", "options": ["улучшение", "без изменений", "ухудшение"], "required": true}
            ]
        },
        {
            "section": "Plan",
            "label": "P - План",
            "fields": [
                {"name": "treatmentPlanAdjustment", "label": "Корректировка плана лечения", "type": "textarea", "required": true},
                {"name": "medicationAdjustments", "label": "Изменения в лекарственной терапии", "type": "textarea"},
                {"name": "additionalInvestigations", "label": "Дополнительные исследования (при необходимости)", "type": "textarea"},
                {"name": "followUp", "label": "Следующий осмотр", "type": "text"}
            ]
        }
    ]'::jsonb,
    false,
    NOW(),
    false
);

-- ============================================
-- ШАБЛОН 14: ОБЩИЙ ОСМОТР ПЕРЕД РЕАБИЛИТАЦИЕЙ
-- ============================================
INSERT INTO "DocumentTemplates" (
    "Id", "Name", "Category", "TemplateContent", "TemplateType", 
    "Description", "IsActive", "FieldsJson", "AutoGenerate", 
    "CreatedAt", "IsDeleted"
) VALUES (
    gen_random_uuid(),
    'Общий осмотр перед реабилитацией',
    'Осмотр врача',
    '{"template": "examination_pre_rehabilitation"}',
    'JSON',
    'Комплексный осмотр перед началом реабилитационного курса',
    true,
    '[
        {
            "section": "Subjective",
            "label": "S - Субъективные данные",
            "fields": [
                {"name": "chiefComplaint", "label": "Основная жалоба", "type": "textarea", "required": true},
                {"name": "medicalHistory", "label": "Медицинский анамнез", "type": "textarea", "required": true},
                {"name": "currentMedications", "label": "Текущая медикаментозная терапия", "type": "textarea", "required": true},
                {"name": "allergies", "label": "Аллергии и непереносимости", "type": "textarea", "required": true},
                {"name": "functionalLimitations", "label": "Функциональные ограничения", "type": "textarea", "required": true},
                {"name": "previousRehabilitation", "label": "Предыдущие курсы реабилитации", "type": "textarea"},
                {"name": "socialFactors", "label": "Социальные факторы", "type": "textarea"}
            ]
        },
        {
            "section": "Objective",
            "label": "O - Объективные данные",
            "fields": [
                {
                    "subsection": "vitalSigns",
                    "label": "Витальные показатели (обязательно)",
                    "fields": [
                        {"name": "bloodPressureSystolic", "label": "АД систолическое", "type": "number", "required": true},
                        {"name": "bloodPressureDiastolic", "label": "АД диастолическое", "type": "number", "required": true},
                        {"name": "heartRate", "label": "Пульс", "type": "number", "required": true},
                        {"name": "temperature", "label": "Температура", "type": "number", "required": true},
                        {"name": "respiratoryRate", "label": "Частота дыхания", "type": "number"},
                        {"name": "spO2", "label": "SpO2", "type": "number"}
                    ]
                },
                {
                    "subsection": "generalExamination",
                    "label": "Общий осмотр",
                    "fields": [
                        {"name": "generalCondition", "label": "Общее состояние", "type": "select", "options": ["удовлетворительное", "средней тяжести", "тяжелое"], "required": true},
                        {"name": "consciousness", "label": "Сознание", "type": "select", "options": ["ясное", "спутанное", "сопор", "кома"], "required": true},
                        {"name": "physicalExamination", "label": "Физикальное обследование", "type": "textarea", "required": true}
                    ]
                },
                {
                    "subsection": "functionalAssessment",
                    "label": "Функциональная оценка",
                    "fields": [
                        {"name": "mobility", "label": "Мобильность (самостоятельная/с помощью)", "type": "select", "options": ["самостоятельная", "с тростью", "с ходунками", "в коляске", "постельный режим"], "required": true},
                        {"name": "selfCare", "label": "Самообслуживание", "type": "select", "options": ["полное", "частичное", "требует помощи"], "required": true},
                        {"name": "cognitiveFunction", "label": "Когнитивная функция", "type": "textarea", "required": true},
                        {"name": "communication", "label": "Коммуникация (речь, понимание)", "type": "textarea", "required": true}
                    ]
                },
                {"name": "contraindications", "label": "Противопоказания к реабилитации", "type": "textarea", "required": true},
                {"name": "laboratoryResults", "label": "Результаты лабораторных исследований", "type": "textarea"},
                {"name": "imagingResults", "label": "Результаты инструментальных исследований", "type": "textarea"}
            ]
        },
        {
            "section": "Assessment",
            "label": "A - Оценка",
            "fields": [
                {"name": "primaryDiagnosisICD10", "label": "Основной диагноз (МКБ-10)", "type": "icd10", "required": true},
                {"name": "primaryDiagnosisDescription", "label": "Описание диагноза", "type": "textarea", "required": true},
                {"name": "functionalDiagnosis", "label": "Функциональный диагноз", "type": "textarea", "required": true},
                {"name": "rehabilitationIndications", "label": "Показания к реабилитации", "type": "textarea", "required": true},
                {"name": "rehabilitationPotential", "label": "Реабилитационный потенциал", "type": "select", "options": ["высокий", "средний", "низкий"], "required": true},
                {"name": "riskFactors", "label": "Факторы риска", "type": "textarea"}
            ]
        },
        {
            "section": "Plan",
            "label": "P - План реабилитации",
            "fields": [
                {"name": "rehabilitationProgram", "label": "Программа реабилитации", "type": "textarea", "required": true},
                {"name": "rehabilitationGoals", "label": "Цели реабилитации", "type": "textarea", "required": true},
                {"name": "interventions", "label": "Реабилитационные мероприятия", "type": "textarea", "required": true},
                {"name": "duration", "label": "Срок реабилитации", "type": "text", "required": true},
                {"name": "specialists", "label": "Участвующие специалисты", "type": "textarea"},
                {"name": "followUp", "label": "План наблюдения", "type": "textarea"}
            ]
        }
    ]'::jsonb,
    false,
    NOW(),
    false
);

COMMENT ON TABLE "DocumentTemplates" IS 'Шаблоны медицинских документов согласно Приказу Минздрава РФ №1030н. Содержат структурированные поля для SOAP-протокола и соответствуют требованиям ЕМИАС.';



