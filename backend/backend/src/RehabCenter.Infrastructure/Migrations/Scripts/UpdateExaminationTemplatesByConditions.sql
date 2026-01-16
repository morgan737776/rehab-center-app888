-- ============================================
-- Обновление шаблонов осмотров врачей
-- Согласно Приказам Минздрава РФ №834н, №530н, №406н
-- Разделение по условиям оказания помощи и возрасту пациента
-- ============================================

-- Удаляем старые шаблоны осмотров для пересоздания
DELETE FROM "DocumentTemplates" 
WHERE "Category" = 'Осмотр врача' AND "Name" LIKE '%осмотр%';

-- ============================================
-- РАЗДЕЛ 1: АМБУЛАТОРНЫЙ ПРИЕМ (ПОЛИКЛИНИКА)
-- ============================================

-- ============================================
-- ШАБЛОН 1.1: АМБУЛАТОРНЫЙ ПРИЕМ - ВЗРОСЛЫЙ ПЕРВИЧНЫЙ
-- Приказ Минздрава №834н (Форма 025/у)
-- ============================================
INSERT INTO "DocumentTemplates" (
    "Id", "Name", "Category", "TemplateContent", "TemplateType", 
    "Description", "IsActive", "FieldsJson", "AutoGenerate", 
    "CreatedAt", "IsDeleted"
) VALUES (
    gen_random_uuid(),
    'Амбулаторный прием - Взрослый (Первичный)',
    'Осмотр врача',
    '{"template": "ambulatory_adult_primary", "condition": "ambulatory", "ageGroup": "adult", "visitType": "primary"}',
    'JSON',
    'Первичный амбулаторный осмотр взрослого пациента согласно Приказу Минздрава РФ №834н',
    true,
    '[
        {
            "section": "Context",
            "label": "Паспортная часть",
            "fields": [
                {"name": "examinationDateTime", "label": "Дата и время осмотра", "type": "datetime", "required": true},
                {"name": "visitType", "label": "Вид приема", "type": "select", "options": ["Первичный", "Повторный", "Активный вызов", "Профилактический"], "required": true},
                {"name": "careCondition", "label": "Условия оказания", "type": "text", "default": "Амбулаторно", "readonly": true}
            ]
        },
        {
            "section": "Subjective",
            "label": "S - Субъективные данные (Жалобы и Анамнез)",
            "fields": [
                {"name": "chiefComplaint", "label": "Основная жалоба (повод обращения)", "type": "textarea", "required": true},
                {"name": "activeComplaints", "label": "Активные жалобы (выявленные врачом)", "type": "textarea"},
                {
                    "subsection": "anamnesisMorbi",
                    "label": "Анамнез заболевания (Anamnesis morbi)",
                    "fields": [
                        {"name": "illnessOnset", "label": "Когда началось заболевание", "type": "textarea", "required": true},
                        {"name": "illnessDynamics", "label": "Динамика заболевания", "type": "textarea", "required": true},
                        {"name": "previousTreatment", "label": "Предшествующее лечение (самолечение)", "type": "textarea"},
                        {"name": "treatmentEffectiveness", "label": "Эффективность лечения", "type": "textarea"},
                        {"name": "sickLeaveNeeded", "label": "Листок нетрудоспособности", "type": "select", "options": ["Нужен", "Не нужен", "Открыт ранее"], "required": true}
                    ]
                },
                {
                    "subsection": "anamnesisVitae",
                    "label": "Анамнез жизни (Anamnesis vitae)",
                    "fields": [
                        {"name": "pastIllnesses", "label": "Перенесенные заболевания", "type": "textarea"},
                        {"name": "surgeries", "label": "Операции", "type": "textarea"},
                        {"name": "traumas", "label": "Травмы", "type": "textarea"},
                        {"name": "heredity", "label": "Наследственность", "type": "textarea"},
                        {"name": "gynecologicalHistory", "label": "Гинекологический анамнез (для женщин)", "type": "textarea"},
                        {"name": "badHabits", "label": "Вредные привычки (курение, алкоголь, ПАВ)", "type": "textarea"},
                        {"name": "allergies", "label": "Аллергоанамнез (Лекарства, пищевая, бытовая) - КРИТИЧЕСКОЕ ПОЛЕ", "type": "textarea", "required": true},
                        {"name": "epidHistory", "label": "Эпид. анамнез (контакты с инфекционными больными, выезды за границу за 14 дней)", "type": "textarea"}
                    ]
                }
            ]
        },
        {
            "section": "Objective",
            "label": "O - Объективные данные (Status Praesens)",
            "fields": [
                {
                    "subsection": "generalExamination",
                    "label": "Общий осмотр",
                    "fields": [
                        {"name": "generalCondition", "label": "Состояние", "type": "select", "options": ["удовлетворительное", "средней тяжести", "тяжелое", "крайне тяжелое"], "required": true},
                        {"name": "consciousness", "label": "Сознание", "type": "select", "options": ["ясное", "спутанное", "сопор", "кома"]},
                        {"name": "position", "label": "Положение", "type": "select", "options": ["активное", "пассивное", "вынужденное"]},
                        {"name": "bodyType", "label": "Телосложение", "type": "textarea"},
                        {"name": "skin", "label": "Кожа", "type": "textarea"},
                        {"name": "lymphNodes", "label": "Лимфоузлы", "type": "textarea"},
                        {"name": "edema", "label": "Отеки", "type": "textarea"}
                    ]
                },
                {
                    "subsection": "anthropometry",
                    "label": "Антропометрия",
                    "fields": [
                        {"name": "height", "label": "Рост (см)", "type": "number", "min": 100, "max": 250},
                        {"name": "weight", "label": "Вес (кг)", "type": "number", "min": 20, "max": 300},
                        {"name": "bmi", "label": "ИМТ", "type": "number", "readonly": true},
                        {"name": "waistCircumference", "label": "Окружность талии (см)", "type": "number"}
                    ]
                },
                {
                    "subsection": "respiratorySystem",
                    "label": "Органы дыхания",
                    "fields": [
                        {"name": "respiratoryRate", "label": "ЧДД (в мин)", "type": "number", "min": 10, "max": 50},
                        {"name": "breathingCharacter", "label": "Характер дыхания", "type": "textarea"},
                        {"name": "percussion", "label": "Перкуссия", "type": "textarea"},
                        {"name": "auscultation", "label": "Аускультация (хрипы)", "type": "textarea", "required": true}
                    ]
                },
                {
                    "subsection": "cardiovascularSystem",
                    "label": "Органы кровообращения",
                    "fields": [
                        {"name": "heartRate", "label": "ЧСС (уд/мин)", "type": "number", "required": true, "min": 30, "max": 220},
                        {"name": "pulse", "label": "Пульс (ритмичность, наполнение)", "type": "textarea", "required": true},
                        {"name": "bloodPressureRight", "label": "АД на правой руке (мм рт.ст.)", "type": "text", "required": true},
                        {"name": "bloodPressureLeft", "label": "АД на левой руке (мм рт.ст.)", "type": "text"},
                        {"name": "heartSounds", "label": "Тоны сердца", "type": "textarea", "required": true},
                        {"name": "heartMurmurs", "label": "Шумы сердца", "type": "textarea"}
                    ]
                },
                {
                    "subsection": "digestiveSystem",
                    "label": "Органы пищеварения",
                    "fields": [
                        {"name": "tongue", "label": "Язык", "type": "textarea"},
                        {"name": "abdomen", "label": "Живот (пальпация)", "type": "textarea"},
                        {"name": "liver", "label": "Печень", "type": "textarea"},
                        {"name": "spleen", "label": "Селезенка", "type": "textarea"},
                        {"name": "stool", "label": "Стул", "type": "textarea"}
                    ]
                },
                {
                    "subsection": "urinarySystem",
                    "label": "Мочевыделительная система",
                    "fields": [
                        {"name": "pasternatskySign", "label": "Симптом поколачивания", "type": "select", "options": ["отрицательный", "положительный"]},
                        {"name": "urination", "label": "Мочеиспускание", "type": "textarea"}
                    ]
                },
                {"name": "statusLocalis", "label": "Status Localis (Локальный статус - зависит от специальности)", "type": "textarea"}
            ]
        },
        {
            "section": "Assessment",
            "label": "A - Диагноз",
            "fields": [
                {
                    "subsection": "primaryDiagnosis",
                    "label": "Основной диагноз",
                    "fields": [
                        {"name": "primaryDiagnosisICD10", "label": "Код МКБ-10", "type": "icd10", "required": true},
                        {"name": "primaryDiagnosisDescription", "label": "Развернутый текст", "type": "textarea", "required": true}
                    ]
                },
                {
                    "subsection": "complications",
                    "label": "Осложнения",
                    "fields": [
                        {"name": "complicationsICD10", "label": "Код МКБ-10", "type": "icd10"},
                        {"name": "complicationsDescription", "label": "Текст", "type": "textarea"}
                    ]
                },
                {
                    "subsection": "concomitantDiagnosis",
                    "label": "Сопутствующий диагноз",
                    "fields": [
                        {"name": "concomitantICD10", "label": "Код МКБ-10", "type": "icd10"},
                        {"name": "concomitantDescription", "label": "Текст", "type": "textarea"}
                    ]
                },
                {"name": "diagnosisStatus", "label": "Статус диагноза", "type": "select", "options": ["Предварительный", "Клинический", "Заключительный"], "required": true},
                {"name": "dispensaryRegistration", "label": "Диспансерный учет", "type": "select", "options": ["Взять", "Состоит", "Не подлежит"], "required": true}
            ]
        },
        {
            "section": "Plan",
            "label": "P - План ведения",
            "fields": [
                {
                    "subsection": "examination",
                    "label": "Обследование",
                    "fields": [
                        {"name": "laboratoryTests", "label": "Лабораторные исследования", "type": "textarea"},
                        {"name": "instrumentalTests", "label": "Инструментальные исследования", "type": "textarea"},
                        {"name": "consultations", "label": "Консультации", "type": "textarea"}
                    ]
                },
                {
                    "subsection": "treatment",
                    "label": "Лечение",
                    "fields": [
                        {"name": "medications", "label": "Медикаментозное (Препарат, доза, кратность, длительность)", "type": "textarea"},
                        {"name": "nonMedication", "label": "Немедикаментозное (Режим, диета, ЛФК)", "type": "textarea"}
                    ]
                },
                {"name": "recommendations", "label": "Рекомендации", "type": "textarea"},
                {"name": "nextVisitDate", "label": "Дата следующего визита", "type": "date"}
            ]
        }
    ]'::jsonb,
    false,
    NOW(),
    false
);

-- ============================================
-- ШАБЛОН 1.2: АМБУЛАТОРНЫЙ ПРИЕМ - ВЗРОСЛЫЙ ПОВТОРНЫЙ
-- ============================================
INSERT INTO "DocumentTemplates" (
    "Id", "Name", "Category", "TemplateContent", "TemplateType", 
    "Description", "IsActive", "FieldsJson", "AutoGenerate", 
    "CreatedAt", "IsDeleted"
) VALUES (
    gen_random_uuid(),
    'Амбулаторный прием - Взрослый (Повторный)',
    'Осмотр врача',
    '{"template": "ambulatory_adult_followup", "condition": "ambulatory", "ageGroup": "adult", "visitType": "followup"}',
    'JSON',
    'Повторный амбулаторный осмотр взрослого пациента (динамическое наблюдение)',
    true,
    '[
        {
            "section": "Context",
            "label": "Паспортная часть",
            "fields": [
                {"name": "examinationDateTime", "label": "Дата и время осмотра", "type": "datetime", "required": true},
                {"name": "visitType", "label": "Вид приема", "type": "select", "options": ["Первичный", "Повторный", "Активный вызов", "Профилактический"], "default": "Повторный", "required": true},
                {"name": "careCondition", "label": "Условия оказания", "type": "text", "default": "Амбулаторно", "readonly": true},
                {"name": "previousVisitDate", "label": "Дата предыдущего осмотра", "type": "date"}
            ]
        },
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
                {"name": "progress", "label": "Динамика", "type": "select", "options": ["улучшение", "без изменений", "ухудшение"], "required": true}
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
-- ШАБЛОН 1.3: АМБУЛАТОРНЫЙ ПРИЕМ - РЕБЕНОК (ПЕДИАТР/СПЕЦИАЛИСТ)
-- Приказ Минздрава №834н (Форма 025-1/у), Приказ №112/у (История развития ребенка)
-- ============================================
INSERT INTO "DocumentTemplates" (
    "Id", "Name", "Category", "TemplateContent", "TemplateType", 
    "Description", "IsActive", "FieldsJson", "AutoGenerate", 
    "CreatedAt", "IsDeleted"
) VALUES (
    gen_random_uuid(),
    'Амбулаторный прием - Ребенок (Педиатр/Специалист)',
    'Осмотр врача',
    '{"template": "ambulatory_pediatric", "condition": "ambulatory", "ageGroup": "pediatric", "visitType": "primary"}',
    'JSON',
    'Амбулаторный осмотр ребенка с учетом перинатального анамнеза и вакцинального статуса',
    true,
    '[
        {
            "section": "Context",
            "label": "Паспортная часть",
            "fields": [
                {"name": "examinationDateTime", "label": "Дата и время осмотра", "type": "datetime", "required": true},
                {"name": "visitType", "label": "Вид приема", "type": "select", "options": ["Первичный", "Повторный", "Активный вызов", "Профилактический"], "required": true},
                {"name": "careCondition", "label": "Условия оказания", "type": "text", "default": "Амбулаторно", "readonly": true},
                {
                    "subsection": "legalRepresentative",
                    "label": "Представитель пациента",
                    "fields": [
                        {"name": "representativeFullName", "label": "ФИО родителя/опекуна", "type": "text", "required": true},
                        {"name": "relation", "label": "Степень родства", "type": "select", "options": ["мать", "отец", "опекун", "другое"], "required": true},
                        {"name": "representativeDocument", "label": "Документ", "type": "text"}
                    ]
                }
            ]
        },
        {
            "section": "Subjective",
            "label": "S - Субъективные данные",
            "fields": [
                {"name": "chiefComplaint", "label": "Основная жалоба (со слов родителя)", "type": "textarea", "required": true},
                {"name": "activeComplaints", "label": "Активные жалобы (выявленные врачом)", "type": "textarea"},
                {
                    "subsection": "anamnesisMorbi",
                    "label": "Анамнез заболевания",
                    "fields": [
                        {"name": "illnessOnset", "label": "Когда началось", "type": "textarea", "required": true},
                        {"name": "illnessDynamics", "label": "Динамика", "type": "textarea", "required": true},
                        {"name": "previousTreatment", "label": "Предшествующее лечение", "type": "textarea"}
                    ]
                },
                {
                    "subsection": "anamnesisVitae",
                    "label": "Анамнез жизни",
                    "fields": [
                        {"name": "pastIllnesses", "label": "Перенесенные заболевания", "type": "textarea"},
                        {"name": "surgeries", "label": "Операции", "type": "textarea"},
                        {"name": "allergies", "label": "Аллергоанамнез - КРИТИЧЕСКОЕ ПОЛЕ", "type": "textarea", "required": true},
                        {"name": "epidHistory", "label": "Эпид. анамнез (контакты, выезды)", "type": "textarea"}
                    ]
                },
                {
                    "subsection": "perinatalAnamnesis",
                    "label": "Перинатальный анамнез (для детей до 3 лет)",
                    "fields": [
                        {"name": "pregnancyNumber", "label": "Беременность по счету", "type": "number"},
                        {"name": "pregnancyPathology", "label": "Патологии беременности", "type": "textarea"},
                        {"name": "deliveryTerm", "label": "Срок родов (недели)", "type": "number"},
                        {"name": "birthWeight", "label": "Вес при рождении (г)", "type": "number"},
                        {"name": "birthHeight", "label": "Рост при рождении (см)", "type": "number"},
                        {"name": "apgarScore", "label": "Шкала Апгар", "type": "text"},
                        {"name": "feeding", "label": "Вскармливание", "type": "select", "options": ["грудное", "искусственное", "смешанное"]}
                    ]
                },
                {
                    "subsection": "vaccinationStatus",
                    "label": "Вакцинальный статус",
                    "fields": [
                        {"name": "vaccinationStatus", "label": "Статус прививок", "type": "select", "options": ["Привит по возрасту", "Медотвод", "Отказ родителей"], "required": true},
                        {"name": "mantouxDate", "label": "Дата последней пробы Манту", "type": "date"}
                    ]
                }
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
                        {"name": "temperature", "label": "Температура (°C)", "type": "number", "required": true},
                        {"name": "heartRate", "label": "ЧСС (уд/мин)", "type": "number", "required": true},
                        {"name": "respiratoryRate", "label": "ЧДД (в мин)", "type": "number", "required": true},
                        {"name": "bloodPressure", "label": "АД (мм рт.ст.)", "type": "text"}
                    ]
                },
                {
                    "subsection": "physicalDevelopment",
                    "label": "Физическое развитие",
                    "fields": [
                        {"name": "height", "label": "Рост (см)", "type": "number"},
                        {"name": "weight", "label": "Вес (кг)", "type": "number"},
                        {"name": "centileCorridor", "label": "Оценка по центильным таблицам (Коридоры: 25-75% и т.д.)", "type": "textarea"}
                    ]
                },
                {
                    "subsection": "psychomotorDevelopment",
                    "label": "Психомоторное развитие",
                    "fields": [
                        {"name": "holdsHead", "label": "Держит голову (соответственно возрасту)", "type": "select", "options": ["да", "нет", "не применимо"]},
                        {"name": "sits", "label": "Сидит", "type": "select", "options": ["да", "нет", "не применимо"]},
                        {"name": "walks", "label": "Ходит", "type": "select", "options": ["да", "нет", "не применимо"]},
                        {"name": "speaks", "label": "Говорит", "type": "select", "options": ["да", "нет", "не применимо"]},
                        {"name": "developmentAssessment", "label": "Общая оценка развития", "type": "textarea"}
                    ]
                },
                {
                    "subsection": "generalExamination",
                    "label": "Общий осмотр",
                    "fields": [
                        {"name": "generalCondition", "label": "Общее состояние", "type": "select", "options": ["удовлетворительное", "средней тяжести", "тяжелое"], "required": true},
                        {"name": "skin", "label": "Кожные покровы", "type": "textarea", "required": true},
                        {"name": "throat", "label": "Зев/Ротоглотка (педиатры смотрят всегда)", "type": "textarea", "required": true},
                        {"name": "toothFormula", "label": "Зубная формула (Кол-во зубов)", "type": "text"},
                        {"name": "lymphNodes", "label": "Лимфоузлы", "type": "textarea"},
                        {"name": "respiratorySystem", "label": "Органы дыхания", "type": "textarea", "required": true},
                        {"name": "cardiovascularSystem", "label": "Сердечно-сосудистая система", "type": "textarea", "required": true},
                        {"name": "abdomen", "label": "Живот", "type": "textarea"},
                        {"name": "auscultation", "label": "Аускультация", "type": "textarea", "required": true}
                    ]
                }
            ]
        },
        {
            "section": "Assessment",
            "label": "A - Диагноз",
            "fields": [
                {"name": "primaryDiagnosisICD10", "label": "Основной диагноз (МКБ-10)", "type": "icd10", "required": true},
                {"name": "primaryDiagnosisDescription", "label": "Описание диагноза", "type": "textarea", "required": true},
                {"name": "diagnosisStatus", "label": "Статус диагноза", "type": "select", "options": ["Предварительный", "Клинический", "Заключительный"], "required": true}
            ]
        },
        {
            "section": "Plan",
            "label": "P - План ведения",
            "fields": [
                {"name": "treatmentPlan", "label": "План лечения", "type": "textarea", "required": true},
                {"name": "medications", "label": "Назначенные лекарственные препараты", "type": "textarea"},
                {"name": "procedures", "label": "Назначенные процедуры и обследования", "type": "textarea"},
                {"name": "recommendations", "label": "Рекомендации родителям", "type": "textarea"},
                {"name": "nextVisitDate", "label": "Дата следующего визита", "type": "date"}
            ]
        }
    ]'::jsonb,
    false,
    NOW(),
    false
);

-- ============================================
-- РАЗДЕЛ 2: СТАЦИОНАР (ГОСПИТАЛИЗАЦИЯ)
-- Приказ Минздрава №530н (Форма 003/у)
-- ============================================

-- ============================================
-- ШАБЛОН 2.1: СТАЦИОНАР - ПРИЕМНЫЙ ПОКОЙ И ПЕРВИЧНЫЙ ОСМОТР В ОТДЕЛЕНИИ
-- ============================================
INSERT INTO "DocumentTemplates" (
    "Id", "Name", "Category", "TemplateContent", "TemplateType", 
    "Description", "IsActive", "FieldsJson", "AutoGenerate", 
    "CreatedAt", "IsDeleted"
) VALUES (
    gen_random_uuid(),
    'Стационар - Приемный покой и первичный осмотр',
    'Осмотр врача',
    '{"template": "inpatient_admission", "condition": "inpatient", "ageGroup": "both", "documentType": "admission"}',
    'JSON',
    'Приемный покой и первичный осмотр в отделении стационара согласно Приказу Минздрава РФ №530н',
    true,
    '[
        {
            "section": "Context",
            "label": "Вводная часть",
            "fields": [
                {"name": "admissionDateTime", "label": "Время поступления (до минут)", "type": "datetime", "required": true},
                {"name": "referredBy", "label": "Кем направлен", "type": "select", "options": ["Поликлиника", "Скорая", "Самотек"], "required": true},
                {"name": "referringDiagnosis", "label": "Диагноз направившего учреждения", "type": "textarea", "required": true},
                {"name": "pediculosisCheck", "label": "Осмотр на педикулез/чесотку (обязательное поле СанПиН)", "type": "select", "options": ["отрицательный", "положительный"], "required": true}
            ]
        },
        {
            "section": "Justification",
            "label": "Обоснование госпитализации (Юридически важно для оплаты ОМС)",
            "fields": [
                {"name": "hospitalizationJustification", "label": "Текстовое поле", "type": "textarea", "required": true, "placeholder": "Показана экстренная/плановая госпитализация в связи с угрозой жизни / необходимостью круглосуточного наблюдения / неэффективностью амбулаторного лечения"}
            ]
        },
        {
            "section": "Subjective",
            "label": "S - Субъективные данные",
            "fields": [
                {"name": "chiefComplaint", "label": "Основная жалоба", "type": "textarea", "required": true},
                {"name": "historyOfPresentIllness", "label": "Анамнез настоящего заболевания", "type": "textarea", "required": true},
                {"name": "pastMedicalHistory", "label": "История болезни (перенесенные заболевания)", "type": "textarea"},
                {"name": "allergies", "label": "Аллергические реакции - КРИТИЧЕСКОЕ ПОЛЕ", "type": "textarea", "required": true},
                {"name": "medications", "label": "Принимаемые лекарства", "type": "textarea"},
                {"name": "socialHistory", "label": "Социальный анамнез", "type": "textarea"},
                {"name": "familyHistory", "label": "Семейный анамнез", "type": "textarea"}
            ]
        },
        {
            "section": "Objective",
            "label": "O - Развернутый Клинический статус (максимально подробный SOAP)",
            "fields": [
                {
                    "subsection": "vitalSigns",
                    "label": "Витальные показатели",
                    "fields": [
                        {"name": "bloodPressureSystolic", "label": "АД систолическое", "type": "number", "required": true},
                        {"name": "bloodPressureDiastolic", "label": "АД диастолическое", "type": "number", "required": true},
                        {"name": "heartRate", "label": "ЧСС", "type": "number", "required": true},
                        {"name": "temperature", "label": "Температура", "type": "number", "required": true},
                        {"name": "respiratoryRate", "label": "ЧДД", "type": "number", "required": true},
                        {"name": "spO2", "label": "SpO2", "type": "number"}
                    ]
                },
                {
                    "subsection": "generalExamination",
                    "label": "Общий осмотр",
                    "fields": [
                        {"name": "generalCondition", "label": "Общее состояние", "type": "select", "options": ["удовлетворительное", "средней тяжести", "тяжелое", "крайне тяжелое"], "required": true},
                        {"name": "consciousness", "label": "Сознание", "type": "select", "options": ["ясное", "спутанное", "сопор", "кома"], "required": true},
                        {"name": "position", "label": "Положение", "type": "select", "options": ["активное", "пассивное", "вынужденное"]},
                        {"name": "skin", "label": "Кожа", "type": "textarea", "required": true},
                        {"name": "lymphNodes", "label": "Лимфоузлы", "type": "textarea"},
                        {"name": "edema", "label": "Отеки", "type": "textarea"}
                    ]
                },
                {
                    "subsection": "systemExamination",
                    "label": "Системное обследование",
                    "fields": [
                        {"name": "respiratorySystem", "label": "Органы дыхания", "type": "textarea", "required": true},
                        {"name": "cardiovascularSystem", "label": "Сердечно-сосудистая система", "type": "textarea", "required": true},
                        {"name": "digestiveSystem", "label": "Органы пищеварения", "type": "textarea"},
                        {"name": "urinarySystem", "label": "Мочевыделительная система", "type": "textarea"},
                        {"name": "neurologicalStatus", "label": "Неврологический статус", "type": "textarea"},
                        {"name": "statusLocalis", "label": "Status Localis", "type": "textarea"}
                    ]
                },
                {"name": "laboratoryResults", "label": "Результаты лабораторных исследований", "type": "textarea"},
                {"name": "imagingResults", "label": "Результаты инструментальных исследований", "type": "textarea"}
            ]
        },
        {
            "section": "Assessment",
            "label": "A - Предварительный клинический диагноз",
            "fields": [
                {"name": "preliminaryDiagnosisICD10", "label": "Предварительный диагноз (МКБ-10) - должен быть установлен в течение 2 часов (экстренно) или 24 часов (планово)", "type": "icd10", "required": true},
                {"name": "preliminaryDiagnosisDescription", "label": "Описание предварительного диагноза", "type": "textarea", "required": true},
                {"name": "diagnosisTiming", "label": "Время установления диагноза", "type": "datetime", "required": true}
            ]
        },
        {
            "section": "Plan",
            "label": "P - План ведения",
            "fields": [
                {"name": "treatmentPlan", "label": "План лечения", "type": "textarea", "required": true},
                {"name": "medications", "label": "Назначенные лекарственные препараты", "type": "textarea"},
                {"name": "procedures", "label": "Назначенные процедуры", "type": "textarea"},
                {"name": "examinations", "label": "План обследования", "type": "textarea", "required": true}
            ]
        }
    ]'::jsonb,
    false,
    NOW(),
    false
);

-- ============================================
-- ШАБЛОН 2.2: СТАЦИОНАР - ДНЕВНИКОВАЯ ЗАПИСЬ (ЕЖЕДНЕВНЫЙ ОБХОД)
-- ============================================
INSERT INTO "DocumentTemplates" (
    "Id", "Name", "Category", "TemplateContent", "TemplateType", 
    "Description", "IsActive", "FieldsJson", "AutoGenerate", 
    "CreatedAt", "IsDeleted"
) VALUES (
    gen_random_uuid(),
    'Стационар - Дневниковая запись (Ежедневный обход)',
    'Осмотр врача',
    '{"template": "inpatient_daily_note", "condition": "inpatient", "ageGroup": "both", "documentType": "progress_note"}',
    'JSON',
    'Дневниковая запись ежедневного обхода в стационаре (или раз в 3 дня для легких больных)',
    true,
    '[
        {
            "section": "Context",
            "label": "Контекст",
            "fields": [
                {"name": "noteDateTime", "label": "Дата/Время", "type": "datetime", "required": true},
                {"name": "daysInHospital", "label": "День госпитализации", "type": "number", "required": true}
            ]
        },
        {
            "section": "Subjective",
            "label": "S - Субъективные данные",
            "fields": [
                {"name": "chiefComplaint", "label": "Жалобы на момент осмотра", "type": "textarea", "required": true},
                {"name": "dynamics", "label": "Динамика", "type": "select", "options": ["С положительной динамикой", "Без динамики", "Ухудшение"], "required": true}
            ]
        },
        {
            "section": "Objective",
            "label": "O - Объективно (Кратко)",
            "fields": [
                {"name": "heartRate", "label": "ЧСС", "type": "number"},
                {"name": "bloodPressure", "label": "АД", "type": "text"},
                {"name": "temperature", "label": "t°C", "type": "number"},
                {"name": "abdomen", "label": "Живот", "type": "textarea"},
                {"name": "statusLocalis", "label": "Локальный статус", "type": "textarea", "required": true},
                {"name": "briefExamination", "label": "Краткое описание осмотра", "type": "textarea", "required": true}
            ]
        },
        {
            "section": "Plan",
            "label": "P - Назначения",
            "fields": [
                {"name": "prescriptions", "label": "Продлить текущие / Коррекция: Отменить А, Назначить Б", "type": "textarea", "required": true},
                {"name": "medications", "label": "Изменения в лекарственной терапии", "type": "textarea"},
                {"name": "procedures", "label": "Процедуры", "type": "textarea"}
            ]
        }
    ]'::jsonb,
    false,
    NOW(),
    false
);

-- ============================================
-- ШАБЛОН 2.3: СТАЦИОНАР - ВЫПИСНОЙ ЭПИКРИЗ
-- ============================================
INSERT INTO "DocumentTemplates" (
    "Id", "Name", "Category", "TemplateContent", "TemplateType", 
    "Description", "IsActive", "FieldsJson", "AutoGenerate", 
    "CreatedAt", "IsDeleted"
) VALUES (
    gen_random_uuid(),
    'Стационар - Выписной эпикриз',
    'Осмотр врача',
    '{"template": "inpatient_discharge_summary", "condition": "inpatient", "ageGroup": "both", "documentType": "discharge_summary"}',
    'JSON',
    'Выписной эпикриз - ключевой документ, генерируется автоматически на основе всего периода госпитализации',
    true,
    '[
        {
            "section": "Context",
            "label": "Даты госпитализации",
            "fields": [
                {"name": "admissionDate", "label": "Дата начала госпитализации", "type": "date", "required": true},
                {"name": "dischargeDate", "label": "Дата окончания госпитализации", "type": "date", "required": true},
                {"name": "lengthOfStay", "label": "Длительность госпитализации (дней)", "type": "number", "readonly": true}
            ]
        },
        {
            "section": "Assessment",
            "label": "A - Полный диагноз",
            "fields": [
                {"name": "finalDiagnosisICD10", "label": "Заключительный клинический диагноз (МКБ-10)", "type": "icd10", "required": true},
                {"name": "finalDiagnosisDescription", "label": "Развернутое описание заключительного диагноза", "type": "textarea", "required": true},
                {"name": "complicationsICD10", "label": "Осложнения (МКБ-10)", "type": "icd10"},
                {"name": "complicationsDescription", "label": "Описание осложнений", "type": "textarea"},
                {"name": "concomitantDiagnoses", "label": "Сопутствующие диагнозы", "type": "textarea"}
            ]
        },
        {
            "section": "Objective",
            "label": "O - Проведенное обследование",
            "fields": [
                {"name": "laboratoryTests", "label": "Список анализов с датами и результатами", "type": "textarea", "required": true},
                {"name": "instrumentalTests", "label": "Инструментальные исследования с датами и результатами", "type": "textarea", "required": true},
                {"name": "consultations", "label": "Консультации специалистов", "type": "textarea"}
            ]
        },
        {
            "section": "Treatment",
            "label": "Проведенное лечение",
            "fields": [
                {"name": "medications", "label": "Список препаратов с дозировками и длительностью", "type": "textarea", "required": true},
                {"name": "procedures", "label": "Процедуры", "type": "textarea", "required": true},
                {"name": "surgeries", "label": "Операции (если были)", "type": "textarea"}
            ]
        },
        {
            "section": "Discharge",
            "label": "Состояние при выписке",
            "fields": [
                {"name": "dischargeCondition", "label": "Состояние при выписке", "type": "select", "options": ["Выздоровление", "Улучшение", "Без перемен", "Смерть"], "required": true},
                {"name": "dischargeStatus", "label": "Описание состояния при выписке", "type": "textarea", "required": true},
                {"name": "recommendations", "label": "Рекомендации для поликлиники", "type": "textarea", "required": true},
                {"name": "workCapacity", "label": "Трудоспособность (Больничный лист №...)", "type": "textarea"}
            ]
        }
    ]'::jsonb,
    false,
    NOW(),
    false
);

-- ============================================
-- РАЗДЕЛ 3: ОКАЗАНИЕ ПОМОЩИ НА ДОМУ (ВЫЕЗДНАЯ БРИГАДА)
-- Регламентируется как амбулаторная помощь
-- ============================================

-- ============================================
-- ШАБЛОН 3.1: НА ДОМУ - ВЫЕЗДНАЯ БРИГАДА
-- ============================================
INSERT INTO "DocumentTemplates" (
    "Id", "Name", "Category", "TemplateContent", "TemplateType", 
    "Description", "IsActive", "FieldsJson", "AutoGenerate", 
    "CreatedAt", "IsDeleted"
) VALUES (
    gen_random_uuid(),
    'Оказание помощи на дому (Выездная бригада)',
    'Осмотр врача',
    '{"template": "home_visit", "condition": "home", "ageGroup": "both", "documentType": "home_visit"}',
    'JSON',
    'Осмотр пациента на дому выездной бригадой с оценкой среды и эпидемиологической настороженностью',
    true,
    '[
        {
            "section": "Context",
            "label": "Контекст",
            "fields": [
                {"name": "visitDateTime", "label": "Дата и время вызова", "type": "datetime", "required": true},
                {"name": "visitAddress", "label": "Адрес вызова", "type": "textarea", "required": true},
                {"name": "doorCode", "label": "Домофон/Этаж (для логистики)", "type": "text"},
                {"name": "callReason", "label": "Повод к вызову", "type": "select", "options": ["Температура", "Боль", "Патронаж", "Другое"], "required": true}
            ]
        },
        {
            "section": "Epidemiology",
            "label": "Эпидемиологическая настороженность",
            "fields": [
                {"name": "dangerousInfectionsCheck", "label": "Чек-бокс: Признаки особо опасных инфекций не выявлены", "type": "checkbox", "required": true}
            ]
        },
        {
            "section": "Subjective",
            "label": "S - Субъективные данные",
            "fields": [
                {"name": "chiefComplaint", "label": "Основная жалоба", "type": "textarea", "required": true},
                {"name": "historyOfPresentIllness", "label": "Анамнез заболевания", "type": "textarea"},
                {"name": "allergies", "label": "Аллергоанамнез - КРИТИЧЕСКОЕ ПОЛЕ", "type": "textarea", "required": true}
            ]
        },
        {
            "section": "Objective",
            "label": "O - Данные осмотра (часто сокращенный объем)",
            "fields": [
                {
                    "subsection": "vitalSigns",
                    "label": "Витальные функции (акцент)",
                    "fields": [
                        {"name": "bloodPressure", "label": "АД", "type": "text", "required": true},
                        {"name": "heartRate", "label": "ЧСС", "type": "number", "required": true},
                        {"name": "spO2", "label": "Сатурация", "type": "number"},
                        {"name": "temperature", "label": "Температура", "type": "number", "required": true}
                    ]
                },
                {"name": "briefExamination", "label": "Краткое описание осмотра (без взвешивания, ростомера)", "type": "textarea", "required": true},
                {"name": "localStatus", "label": "Локальный статус", "type": "textarea"}
            ]
        },
        {
            "section": "Assessment",
            "label": "A - Оценка",
            "fields": [
                {"name": "clinicalImpression", "label": "Клиническое впечатление", "type": "textarea", "required": true},
                {"name": "diagnosisICD10", "label": "Диагноз (МКБ-10)", "type": "icd10"},
                {"name": "diagnosisDescription", "label": "Описание диагноза", "type": "textarea"}
            ]
        },
        {
            "section": "Plan",
            "label": "P - Решение (Decision)",
            "fields": [
                {"name": "decision", "label": "Решение", "type": "select", "options": ["Оставлен дома (Лечение назначено)", "Актив в поликлинику (Придет участковый врач завтра)", "Вызвана СМП (Скорая) для госпитализации"], "required": true},
                {"name": "treatment", "label": "Назначенное лечение (если оставлен дома)", "type": "textarea"},
                {"name": "ambulanceCallTime", "label": "Время вызова СМП (если вызвана)", "type": "datetime"},
                {"name": "ambulanceOrderNumber", "label": "№ наряда СМП", "type": "text"},
                {"name": "signalSheet", "label": "Сигнальный лист (короткая выжимка для передачи в поликлинику)", "type": "textarea"}
            ]
        }
    ]'::jsonb,
    false,
    NOW(),
    false
);

COMMENT ON TABLE "DocumentTemplates" IS 'Шаблоны медицинских документов согласно Приказам Минздрава РФ №834н, №530н, №406н. Разделены по условиям оказания помощи (амбулаторно, стационар, на дому) и возрасту пациента (взрослые, дети).';

