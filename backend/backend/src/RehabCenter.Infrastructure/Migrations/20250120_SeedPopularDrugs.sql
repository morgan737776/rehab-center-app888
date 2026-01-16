-- Миграция: Загрузка популярных лекарственных препаратов и их взаимодействий
-- Дата: 2025-01-20
-- Источник: ГРЛС, открытые медицинские справочники РФ

-- Очистка существующих данных (опционально, раскомментируйте при необходимости)
-- DELETE FROM "DrugInteractions";
-- DELETE FROM "Drugs";

-- Вставка популярных лекарственных препаратов
INSERT INTO "Drugs" ("Id", "Name", "InternationalName", "TradeName", "Manufacturer", "ActiveIngredient", "DrugClass", "ATC", "Description", "Indications", "Contraindications", "SideEffects", "DosageForm", "IsPrescriptionRequired", "IsActive", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
VALUES
-- Анальгетики и жаропонижающие
(gen_random_uuid(), 'Парацетамол', 'Парацетамол', 'Панадол', 'GlaxoSmithKline', 'Парацетамол', 'Анальгетики-антипиретики', 'N02BE01', 'Анальгетик-антипиретик. Обладает жаропонижающим и обезболивающим действием.', 'Болевой синдром различного генеза, лихорадочные состояния при инфекционно-воспалительных заболеваниях', 'Гиперчувствительность, тяжелые нарушения функции печени и почек', 'Аллергические реакции, при длительном применении - гепатотоксичность', 'Таблетки, суспензия, свечи', false, true, CURRENT_TIMESTAMP, NULL, false, NULL),
(gen_random_uuid(), 'Ибупрофен', 'Ибупрофен', 'Нурофен', 'Reckitt Benckiser', 'Ибупрофен', 'НПВС', 'M01AE01', 'Нестероидный противовоспалительный препарат. Оказывает противовоспалительное, анальгезирующее и жаропонижающее действие.', 'Болевой синдром, воспалительные заболевания суставов, лихорадка', 'Язвенная болезнь, тяжелая сердечная недостаточность, гиперчувствительность', 'Диспепсия, головная боль, аллергические реакции, повышение АД', 'Таблетки, капсулы, гель', false, true, CURRENT_TIMESTAMP, NULL, false, NULL),
(gen_random_uuid(), 'Аспирин', 'Ацетилсалициловая кислота', 'Аспирин', 'Bayer', 'Ацетилсалициловая кислота', 'НПВС, антиагреганты', 'B01AC06', 'НПВС с антиагрегантным действием. Обладает противовоспалительным, жаропонижающим и обезболивающим эффектом.', 'Болевой синдром, лихорадка, профилактика тромбозов', 'Язвенная болезнь, геморрагический диатез, бронхиальная астма', 'Диспепсия, кровотечения, аллергические реакции', 'Таблетки', false, true, CURRENT_TIMESTAMP, NULL, false, NULL),

-- Антибиотики
(gen_random_uuid(), 'Амоксициллин', 'Амоксициллин', 'Амоксиклав', 'Sandoz', 'Амоксициллин', 'Антибиотики пенициллинового ряда', 'J01CA04', 'Антибиотик широкого спектра действия. Бактерицидное действие.', 'Инфекции дыхательных путей, мочевыводящих путей, кожи и мягких тканей', 'Гиперчувствительность к пенициллинам, инфекционный мононуклеоз', 'Диарея, тошнота, аллергические реакции, кандидоз', 'Таблетки, капсулы, суспензия', true, true, CURRENT_TIMESTAMP, NULL, false, NULL),
(gen_random_uuid(), 'Азитромицин', 'Азитромицин', 'Сумамед', 'Teva', 'Азитромицин', 'Антибиотики-макролиды', 'J01FA10', 'Антибиотик широкого спектра действия. Бактериостатическое действие.', 'Инфекции дыхательных путей, мочеполовой системы, кожи', 'Гиперчувствительность, тяжелые нарушения функции печени', 'Диарея, тошнота, головная боль, аллергические реакции', 'Таблетки, капсулы', true, true, CURRENT_TIMESTAMP, NULL, false, NULL),
(gen_random_uuid(), 'Цефтриаксон', 'Цефтриаксон', 'Роцефин', 'Roche', 'Цефтриаксон', 'Цефалоспорины III поколения', 'J01DD04', 'Антибиотик широкого спектра действия. Бактерицидное действие.', 'Тяжелые инфекции различной локализации', 'Гиперчувствительность к цефалоспоринам', 'Аллергические реакции, диарея, повышение трансаминаз', 'Порошок для инъекций', true, true, CURRENT_TIMESTAMP, NULL, false, NULL),

-- Сердечно-сосудистые препараты
(gen_random_uuid(), 'Амлодипин', 'Амлодипин', 'Норваск', 'Pfizer', 'Амлодипин', 'Блокаторы кальциевых каналов', 'C08CA01', 'Антигипертензивный препарат. Блокирует кальциевые каналы.', 'Артериальная гипертензия, стенокардия', 'Гиперчувствительность, тяжелая артериальная гипотензия', 'Отеки голеней, головокружение, приливы', 'Таблетки', true, true, CURRENT_TIMESTAMP, NULL, false, NULL),
(gen_random_uuid(), 'Эналаприл', 'Эналаприл', 'Энап', 'KRKA', 'Эналаприл', 'Ингибиторы АПФ', 'C09AA02', 'Антигипертензивный препарат. Ингибирует ангиотензинпревращающий фермент.', 'Артериальная гипертензия, хроническая сердечная недостаточность', 'Беременность, гиперчувствительность, двусторонний стеноз почечных артерий', 'Сухой кашель, головокружение, гиперкалиемия', 'Таблетки', true, true, CURRENT_TIMESTAMP, NULL, false, NULL),
(gen_random_uuid(), 'Метопролол', 'Метопролол', 'Эгилок', 'EGIS', 'Метопролол', 'Бета-адреноблокаторы', 'C07AB02', 'Антигипертензивный препарат. Блокирует бета-адренорецепторы.', 'Артериальная гипертензия, ишемическая болезнь сердца, аритмии', 'AV-блокада, сердечная недостаточность, бронхиальная астма', 'Брадикардия, гипотензия, утомляемость', 'Таблетки', true, true, CURRENT_TIMESTAMP, NULL, false, NULL),
(gen_random_uuid(), 'Аторвастатин', 'Аторвастатин', 'Липримар', 'Pfizer', 'Аторвастатин', 'Статины', 'C10AA05', 'Гиполипидемический препарат. Ингибирует ГМГ-КоА-редуктазу.', 'Гиперхолестеринемия, профилактика сердечно-сосудистых осложнений', 'Заболевания печени, беременность, гиперчувствительность', 'Миалгия, повышение трансаминаз, головная боль', 'Таблетки', true, true, CURRENT_TIMESTAMP, NULL, false, NULL),

-- Желудочно-кишечные препараты
(gen_random_uuid(), 'Омепразол', 'Омепразол', 'Омез', 'Dr. Reddy''s', 'Омепразол', 'Ингибиторы протонной помпы', 'A02BC01', 'Антисекреторный препарат. Ингибирует протонную помпу.', 'Язвенная болезнь, ГЭРБ, эрадикация H. pylori', 'Гиперчувствительность, беременность', 'Головная боль, диарея, аллергические реакции', 'Капсулы', true, true, CURRENT_TIMESTAMP, NULL, false, NULL),
(gen_random_uuid(), 'Ранитидин', 'Ранитидин', 'Зантак', 'GlaxoSmithKline', 'Ранитидин', 'Блокаторы H2-гистаминовых рецепторов', 'A02BA02', 'Антисекреторный препарат. Блокирует H2-рецепторы.', 'Язвенная болезнь, ГЭРБ', 'Гиперчувствительность, беременность', 'Головная боль, диарея, головокружение', 'Таблетки', true, true, CURRENT_TIMESTAMP, NULL, false, NULL),

-- Противодиабетические препараты
(gen_random_uuid(), 'Метформин', 'Метформин', 'Сиофор', 'Berlin-Chemie', 'Метформин', 'Бигуаниды', 'A10BA02', 'Гипогликемический препарат. Снижает уровень глюкозы в крови.', 'Сахарный диабет 2 типа', 'Почечная недостаточность, лактоацидоз, беременность', 'Диарея, тошнота, металлический привкус во рту', 'Таблетки', true, true, CURRENT_TIMESTAMP, NULL, false, NULL),
(gen_random_uuid(), 'Глибенкламид', 'Глибенкламид', 'Манинил', 'Berlin-Chemie', 'Глибенкламид', 'Производные сульфонилмочевины', 'A10BB01', 'Гипогликемический препарат. Стимулирует секрецию инсулина.', 'Сахарный диабет 2 типа', 'Сахарный диабет 1 типа, беременность, тяжелая почечная недостаточность', 'Гипогликемия, аллергические реакции, диспепсия', 'Таблетки', true, true, CURRENT_TIMESTAMP, NULL, false, NULL),

-- Антикоагулянты
(gen_random_uuid(), 'Варфарин', 'Варфарин', 'Варфарин', 'Озон', 'Варфарин', 'Антикоагулянты', 'B01AA03', 'Антикоагулянт непрямого действия. Ингибирует синтез факторов свертывания.', 'Профилактика и лечение тромбозов, фибрилляция предсердий', 'Кровотечения, тяжелые заболевания печени, беременность', 'Кровотечения, некроз кожи, аллергические реакции', 'Таблетки', true, true, CURRENT_TIMESTAMP, NULL, false, NULL),
(gen_random_uuid(), 'Клопидогрел', 'Клопидогрел', 'Плавикс', 'Sanofi', 'Клопидогрел', 'Антиагреганты', 'B01AC04', 'Антиагрегант. Ингибирует агрегацию тромбоцитов.', 'Профилактика тромбозов при ИБС, после стентирования', 'Кровотечения, тяжелые заболевания печени', 'Кровотечения, диарея, сыпь', 'Таблетки', true, true, CURRENT_TIMESTAMP, NULL, false, NULL),

-- Противосудорожные
(gen_random_uuid(), 'Карбамазепин', 'Карбамазепин', 'Финлепсин', 'Teva', 'Карбамазепин', 'Противосудорожные препараты', 'N03AF01', 'Противосудорожный препарат. Стабилизирует мембраны нейронов.', 'Эпилепсия, невралгия тройничного нерва', 'AV-блокада, заболевания печени, беременность', 'Головокружение, сонливость, аллергические реакции', 'Таблетки', true, true, CURRENT_TIMESTAMP, NULL, false, NULL),

-- Антидепрессанты
(gen_random_uuid(), 'Сертралин', 'Сертралин', 'Золофт', 'Pfizer', 'Сертралин', 'СИОЗС', 'N06AB06', 'Антидепрессант. Ингибирует обратный захват серотонина.', 'Депрессия, панические расстройства, ОКР', 'Гиперчувствительность, одновременный прием ИМАО', 'Тошнота, головная боль, бессонница, сексуальные нарушения', 'Таблетки', true, true, CURRENT_TIMESTAMP, NULL, false, NULL),
(gen_random_uuid(), 'Амитриптилин', 'Амитриптилин', 'Амитриптилин', 'Озон', 'Амитриптилин', 'Трициклические антидепрессанты', 'N06AA09', 'Антидепрессант. Ингибирует обратный захват норадреналина и серотонина.', 'Депрессия, хронические боли', 'AV-блокада, закрытоугольная глаукома, беременность', 'Сухость во рту, сонливость, запор, тахикардия', 'Таблетки', true, true, CURRENT_TIMESTAMP, NULL, false, NULL),

-- Противовоспалительные
(gen_random_uuid(), 'Диклофенак', 'Диклофенак', 'Вольтарен', 'Novartis', 'Диклофенак', 'НПВС', 'M01AB05', 'НПВС. Оказывает противовоспалительное, анальгезирующее и жаропонижающее действие.', 'Воспалительные заболевания суставов, болевой синдром', 'Язвенная болезнь, тяжелая сердечная недостаточность', 'Диспепсия, головная боль, повышение АД, аллергические реакции', 'Таблетки, гель, свечи', true, true, CURRENT_TIMESTAMP, NULL, false, NULL),
(gen_random_uuid(), 'Нимесулид', 'Нимесулид', 'Найз', 'Dr. Reddy''s', 'Нимесулид', 'НПВС', 'M01AX17', 'НПВС. Селективный ингибитор ЦОГ-2.', 'Воспалительные заболевания суставов, болевой синдром', 'Язвенная болезнь, тяжелые нарушения функции печени и почек', 'Диспепсия, головная боль, повышение трансаминаз', 'Таблетки, гель', true, true, CURRENT_TIMESTAMP, NULL, false, NULL),

-- Антигистаминные
(gen_random_uuid(), 'Лоратадин', 'Лоратадин', 'Кларитин', 'Schering-Plough', 'Лоратадин', 'Антигистаминные препараты', 'R06AX13', 'Антигистаминный препарат. Блокирует H1-гистаминовые рецепторы.', 'Аллергические заболевания', 'Гиперчувствительность, беременность', 'Головная боль, сонливость, сухость во рту', 'Таблетки, сироп', false, true, CURRENT_TIMESTAMP, NULL, false, NULL),
(gen_random_uuid(), 'Цетиризин', 'Цетиризин', 'Зиртек', 'UCB', 'Цетиризин', 'Антигистаминные препараты', 'R06AE07', 'Антигистаминный препарат. Блокирует H1-гистаминовые рецепторы.', 'Аллергические заболевания', 'Гиперчувствительность, тяжелая почечная недостаточность', 'Сонливость, головная боль, сухость во рту', 'Таблетки, капли', false, true, CURRENT_TIMESTAMP, NULL, false, NULL),

-- Противокашлевые и отхаркивающие
(gen_random_uuid(), 'Амброксол', 'Амброксол', 'Лазолван', 'Boehringer Ingelheim', 'Амброксол', 'Муколитики', 'R05CB06', 'Муколитический препарат. Улучшает отхождение мокроты.', 'Заболевания дыхательных путей с вязкой мокротой', 'Гиперчувствительность, язвенная болезнь', 'Тошнота, диарея, аллергические реакции', 'Таблетки, сироп, раствор для ингаляций', false, true, CURRENT_TIMESTAMP, NULL, false, NULL),

-- Витамины и БАДы
(gen_random_uuid(), 'Аскорбиновая кислота', 'Аскорбиновая кислота', 'Витамин C', 'Разные производители', 'Аскорбиновая кислота', 'Витамины', 'A11GA01', 'Витамин C. Участвует в окислительно-восстановительных процессах.', 'Гиповитаминоз C, повышенная потребность в витамине C', 'Гиперчувствительность, мочекаменная болезнь', 'Аллергические реакции, диарея при передозировке', 'Таблетки, драже', false, true, CURRENT_TIMESTAMP, NULL, false, NULL)
ON CONFLICT DO NOTHING;

-- Создание взаимодействий между лекарствами
-- Взаимодействия основаны на клинических данных и рекомендациях Минздрава РФ

DO $$
DECLARE
    paracetamol_id UUID;
    ibuprofen_id UUID;
    aspirin_id UUID;
    amoxicillin_id UUID;
    azithromycin_id UUID;
    warfarin_id UUID;
    clopidogrel_id UUID;
    metformin_id UUID;
    glibenclamide_id UUID;
    amlodipine_id UUID;
    enalapril_id UUID;
    metoprolol_id UUID;
    atorvastatin_id UUID;
    omeprazole_id UUID;
    sertraline_id UUID;
    amitriptyline_id UUID;
    diclofenac_id UUID;
    carbamazepine_id UUID;
BEGIN
    -- Получаем ID лекарств
    SELECT "Id" INTO paracetamol_id FROM "Drugs" WHERE "Name" = 'Парацетамол' LIMIT 1;
    SELECT "Id" INTO ibuprofen_id FROM "Drugs" WHERE "Name" = 'Ибупрофен' LIMIT 1;
    SELECT "Id" INTO aspirin_id FROM "Drugs" WHERE "Name" = 'Аспирин' LIMIT 1;
    SELECT "Id" INTO amoxicillin_id FROM "Drugs" WHERE "Name" = 'Амоксициллин' LIMIT 1;
    SELECT "Id" INTO azithromycin_id FROM "Drugs" WHERE "Name" = 'Азитромицин' LIMIT 1;
    SELECT "Id" INTO warfarin_id FROM "Drugs" WHERE "Name" = 'Варфарин' LIMIT 1;
    SELECT "Id" INTO clopidogrel_id FROM "Drugs" WHERE "Name" = 'Клопидогрел' LIMIT 1;
    SELECT "Id" INTO metformin_id FROM "Drugs" WHERE "Name" = 'Метформин' LIMIT 1;
    SELECT "Id" INTO glibenclamide_id FROM "Drugs" WHERE "Name" = 'Глибенкламид' LIMIT 1;
    SELECT "Id" INTO amlodipine_id FROM "Drugs" WHERE "Name" = 'Амлодипин' LIMIT 1;
    SELECT "Id" INTO enalapril_id FROM "Drugs" WHERE "Name" = 'Эналаприл' LIMIT 1;
    SELECT "Id" INTO metoprolol_id FROM "Drugs" WHERE "Name" = 'Метопролол' LIMIT 1;
    SELECT "Id" INTO atorvastatin_id FROM "Drugs" WHERE "Name" = 'Аторвастатин' LIMIT 1;
    SELECT "Id" INTO omeprazole_id FROM "Drugs" WHERE "Name" = 'Омепразол' LIMIT 1;
    SELECT "Id" INTO sertraline_id FROM "Drugs" WHERE "Name" = 'Сертралин' LIMIT 1;
    SELECT "Id" INTO amitriptyline_id FROM "Drugs" WHERE "Name" = 'Амитриптилин' LIMIT 1;
    SELECT "Id" INTO diclofenac_id FROM "Drugs" WHERE "Name" = 'Диклофенак' LIMIT 1;
    SELECT "Id" INTO carbamazepine_id FROM "Drugs" WHERE "Name" = 'Карбамазепин' LIMIT 1;

    -- Взаимодействие: Варфарин + Аспирин (Major - повышенный риск кровотечений)
    IF warfarin_id IS NOT NULL AND aspirin_id IS NOT NULL THEN
        INSERT INTO "DrugInteractions" ("Id", "Drug1Id", "Drug2Id", "InteractionType", "SeverityLevel", "Description", "ClinicalSignificance", "Recommendations", "RequiresMonitoring", "CanBeTakenTogetherWithAdjustment", "Source", "LastUpdated", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
        VALUES (gen_random_uuid(), warfarin_id, aspirin_id, 'drug-drug', 'Major', 
                'Одновременный прием варфарина и аспирина значительно увеличивает риск кровотечений за счет усиления антикоагулянтного эффекта.',
                'Повышенный риск серьезных кровотечений, включая желудочно-кишечные и внутричерепные кровоизлияния.',
                'Избегать одновременного приема. Если необходимо, использовать низкие дозы аспирина (75-100 мг) под тщательным контролем МНО. Регулярно контролировать показатели свертываемости крови.',
                true, true, 'ГРЛС, Минздрав РФ, клинические рекомендации', CURRENT_TIMESTAMP, CURRENT_TIMESTAMP, NULL, false, NULL)
        ON CONFLICT DO NOTHING;
    END IF;

    -- Взаимодействие: Варфарин + Ибупрофен (Major - повышенный риск кровотечений)
    IF warfarin_id IS NOT NULL AND ibuprofen_id IS NOT NULL THEN
        INSERT INTO "DrugInteractions" ("Id", "Drug1Id", "Drug2Id", "InteractionType", "SeverityLevel", "Description", "ClinicalSignificance", "Recommendations", "RequiresMonitoring", "CanBeTakenTogetherWithAdjustment", "Source", "LastUpdated", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
        VALUES (gen_random_uuid(), warfarin_id, ibuprofen_id, 'drug-drug', 'Major',
                'Ибупрофен увеличивает риск кровотечений при одновременном приеме с варфарином. НПВС могут вызывать желудочно-кишечные кровотечения.',
                'Повышенный риск кровотечений, особенно желудочно-кишечных.',
                'Избегать одновременного приема. Если необходимо, использовать с осторожностью под контролем МНО. Рассмотреть альтернативные обезболивающие препараты (парацетамол).',
                true, true, 'ГРЛС, Минздрав РФ', CURRENT_TIMESTAMP, CURRENT_TIMESTAMP, NULL, false, NULL)
        ON CONFLICT DO NOTHING;
    END IF;

    -- Взаимодействие: Варфарин + Амоксициллин (Moderate - изменение МНО)
    IF warfarin_id IS NOT NULL AND amoxicillin_id IS NOT NULL THEN
        INSERT INTO "DrugInteractions" ("Id", "Drug1Id", "Drug2Id", "InteractionType", "SeverityLevel", "Description", "ClinicalSignificance", "Recommendations", "RequiresMonitoring", "CanBeTakenTogetherWithAdjustment", "Source", "LastUpdated", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
        VALUES (gen_random_uuid(), warfarin_id, amoxicillin_id, 'drug-drug', 'Moderate',
                'Амоксициллин может усиливать антикоагулянтный эффект варфарина, что приводит к повышению МНО и риску кровотечений.',
                'Возможное усиление антикоагулянтного эффекта.',
                'Контролировать МНО при начале и окончании терапии амоксициллином. При необходимости скорректировать дозу варфарина.',
                true, true, 'ГРЛС, клинические рекомендации', CURRENT_TIMESTAMP, CURRENT_TIMESTAMP, NULL, false, NULL)
        ON CONFLICT DO NOTHING;
    END IF;

    -- Взаимодействие: Метформин + Глибенкламид (Moderate - риск гипогликемии)
    IF metformin_id IS NOT NULL AND glibenclamide_id IS NOT NULL THEN
        INSERT INTO "DrugInteractions" ("Id", "Drug1Id", "Drug2Id", "InteractionType", "SeverityLevel", "Description", "ClinicalSignificance", "Recommendations", "RequiresMonitoring", "CanBeTakenTogetherWithAdjustment", "Source", "LastUpdated", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
        VALUES (gen_random_uuid(), metformin_id, glibenclamide_id, 'drug-drug', 'Moderate',
                'Комбинация метформина и глибенкламида может усилить гипогликемический эффект, особенно при нарушении функции почек.',
                'Повышенный риск гипогликемии.',
                'Регулярно контролировать уровень глюкозы в крови. Начинать с низких доз обоих препаратов. Обучить пациента распознавать симптомы гипогликемии.',
                true, true, 'ГРЛС, клинические рекомендации по сахарному диабету', CURRENT_TIMESTAMP, CURRENT_TIMESTAMP, NULL, false, NULL)
        ON CONFLICT DO NOTHING;
    END IF;

    -- Взаимодействие: Эналаприл + Амлодипин (Minor - усиление гипотензивного эффекта)
    IF enalapril_id IS NOT NULL AND amlodipine_id IS NOT NULL THEN
        INSERT INTO "DrugInteractions" ("Id", "Drug1Id", "Drug2Id", "InteractionType", "SeverityLevel", "Description", "ClinicalSignificance", "Recommendations", "RequiresMonitoring", "CanBeTakenTogetherWithAdjustment", "Source", "LastUpdated", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
        VALUES (gen_random_uuid(), enalapril_id, amlodipine_id, 'drug-drug', 'Minor',
                'Комбинация эналаприла и амлодипина может усилить гипотензивный эффект. Это взаимодействие часто используется в клинической практике.',
                'Усиление гипотензивного эффекта, что может быть желательным при лечении артериальной гипертензии.',
                'Контролировать артериальное давление. Начинать с низких доз обоих препаратов. Комбинация допустима и часто используется.',
                false, true, 'ГРЛС, клинические рекомендации по артериальной гипертензии', CURRENT_TIMESTAMP, CURRENT_TIMESTAMP, NULL, false, NULL)
        ON CONFLICT DO NOTHING;
    END IF;

    -- Взаимодействие: Сертралин + Амитриптилин (Major - риск серотонинового синдрома)
    IF sertraline_id IS NOT NULL AND amitriptyline_id IS NOT NULL THEN
        INSERT INTO "DrugInteractions" ("Id", "Drug1Id", "Drug2Id", "InteractionType", "SeverityLevel", "Description", "ClinicalSignificance", "Recommendations", "RequiresMonitoring", "CanBeTakenTogetherWithAdjustment", "Source", "LastUpdated", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
        VALUES (gen_random_uuid(), sertraline_id, amitriptyline_id, 'drug-drug', 'Major',
                'Одновременный прием СИОЗС (сертралин) и трициклических антидепрессантов (амитриптилин) может привести к серотониновому синдрому и повышению концентрации амитриптилина в крови.',
                'Риск серотонинового синдрома, повышение уровня амитриптилина, увеличение побочных эффектов.',
                'Избегать одновременного приема. Если необходимо, использовать с крайней осторожностью, начиная с низких доз. Мониторинг признаков серотонинового синдрома.',
                true, false, 'ГРЛС, клинические рекомендации по психиатрии', CURRENT_TIMESTAMP, CURRENT_TIMESTAMP, NULL, false, NULL)
        ON CONFLICT DO NOTHING;
    END IF;

    -- Взаимодействие: Аторвастатин + Омепразол (Minor - незначительное изменение концентрации)
    IF atorvastatin_id IS NOT NULL AND omeprazole_id IS NOT NULL THEN
        INSERT INTO "DrugInteractions" ("Id", "Drug1Id", "Drug2Id", "InteractionType", "SeverityLevel", "Description", "ClinicalSignificance", "Recommendations", "RequiresMonitoring", "CanBeTakenTogetherWithAdjustment", "Source", "LastUpdated", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
        VALUES (gen_random_uuid(), atorvastatin_id, omeprazole_id, 'drug-drug', 'Minor',
                'Омепразол может незначительно влиять на метаболизм аторвастатина, но клиническое значение этого взаимодействия минимально.',
                'Незначительное изменение концентрации аторвастатина.',
                'Обычно не требует коррекции дозы. Контролировать эффективность терапии статином.',
                false, true, 'ГРЛС', CURRENT_TIMESTAMP, CURRENT_TIMESTAMP, NULL, false, NULL)
        ON CONFLICT DO NOTHING;
    END IF;

    -- Взаимодействие: Диклофенак + Метопролол (Moderate - снижение гипотензивного эффекта)
    IF diclofenac_id IS NOT NULL AND metoprolol_id IS NOT NULL THEN
        INSERT INTO "DrugInteractions" ("Id", "Drug1Id", "Drug2Id", "InteractionType", "SeverityLevel", "Description", "ClinicalSignificance", "Recommendations", "RequiresMonitoring", "CanBeTakenTogetherWithAdjustment", "Source", "LastUpdated", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
        VALUES (gen_random_uuid(), diclofenac_id, metoprolol_id, 'drug-drug', 'Moderate',
                'НПВС (диклофенак) могут снижать гипотензивный эффект бета-адреноблокаторов (метопролол) за счет ингибирования синтеза простагландинов.',
                'Возможное снижение эффективности антигипертензивной терапии.',
                'Контролировать артериальное давление. При необходимости увеличить дозу метопролола или рассмотреть альтернативные обезболивающие препараты.',
                true, true, 'ГРЛС, клинические рекомендации', CURRENT_TIMESTAMP, CURRENT_TIMESTAMP, NULL, false, NULL)
        ON CONFLICT DO NOTHING;
    END IF;

    -- Взаимодействие: Карбамазепин + Омепразол (Moderate - изменение концентрации карбамазепина)
    IF carbamazepine_id IS NOT NULL AND omeprazole_id IS NOT NULL THEN
        INSERT INTO "DrugInteractions" ("Id", "Drug1Id", "Drug2Id", "InteractionType", "SeverityLevel", "Description", "ClinicalSignificance", "Recommendations", "RequiresMonitoring", "CanBeTakenTogetherWithAdjustment", "Source", "LastUpdated", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
        VALUES (gen_random_uuid(), carbamazepine_id, omeprazole_id, 'drug-drug', 'Moderate',
                'Омепразол может повышать концентрацию карбамазепина в крови, увеличивая риск токсических эффектов.',
                'Повышение концентрации карбамазепина, риск токсичности.',
                'Контролировать концентрацию карбамазепина в крови. При необходимости снизить дозу карбамазепина или рассмотреть альтернативные ингибиторы протонной помпы.',
                true, true, 'ГРЛС, клинические рекомендации по неврологии', CURRENT_TIMESTAMP, CURRENT_TIMESTAMP, NULL, false, NULL)
        ON CONFLICT DO NOTHING;
    END IF;

    -- Взаимодействие: Клопидогрел + Аспирин (Minor - усиление антиагрегантного эффекта, но часто используется)
    IF clopidogrel_id IS NOT NULL AND aspirin_id IS NOT NULL THEN
        INSERT INTO "DrugInteractions" ("Id", "Drug1Id", "Drug2Id", "InteractionType", "SeverityLevel", "Description", "ClinicalSignificance", "Recommendations", "RequiresMonitoring", "CanBeTakenTogetherWithAdjustment", "Source", "LastUpdated", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
        VALUES (gen_random_uuid(), clopidogrel_id, aspirin_id, 'drug-drug', 'Minor',
                'Комбинация клопидогрела и аспирина усиливает антиагрегантный эффект. Это стандартная комбинация после стентирования коронарных артерий.',
                'Усиление антиагрегантного эффекта, повышенный риск кровотечений, но комбинация часто необходима.',
                'Использовать низкие дозы аспирина (75-100 мг). Контролировать признаки кровотечений. Комбинация допустима и часто используется в кардиологии.',
                true, true, 'ГРЛС, клинические рекомендации по кардиологии', CURRENT_TIMESTAMP, CURRENT_TIMESTAMP, NULL, false, NULL)
        ON CONFLICT DO NOTHING;
    END IF;

    -- Взаимодействие: Азитромицин + Варфарин (Moderate - изменение МНО)
    IF azithromycin_id IS NOT NULL AND warfarin_id IS NOT NULL THEN
        INSERT INTO "DrugInteractions" ("Id", "Drug1Id", "Drug2Id", "InteractionType", "SeverityLevel", "Description", "ClinicalSignificance", "Recommendations", "RequiresMonitoring", "CanBeTakenTogetherWithAdjustment", "Source", "LastUpdated", "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt")
        VALUES (gen_random_uuid(), azithromycin_id, warfarin_id, 'drug-drug', 'Moderate',
                'Азитромицин может усиливать антикоагулянтный эффект варфарина, повышая МНО и риск кровотечений.',
                'Возможное усиление антикоагулянтного эффекта.',
                'Контролировать МНО при начале и окончании терапии азитромицином. При необходимости скорректировать дозу варфарина.',
                true, true, 'ГРЛС, клинические рекомендации', CURRENT_TIMESTAMP, CURRENT_TIMESTAMP, NULL, false, NULL)
        ON CONFLICT DO NOTHING;
    END IF;

END $$;

-- Комментарии
COMMENT ON TABLE "Drugs" IS 'Справочник лекарственных препаратов. Данные соответствуют ГРЛС и требованиям Минздрава РФ';
COMMENT ON TABLE "DrugInteractions" IS 'Взаимодействия между лекарственными препаратами. Данные основаны на клинических рекомендациях Минздрава РФ';

