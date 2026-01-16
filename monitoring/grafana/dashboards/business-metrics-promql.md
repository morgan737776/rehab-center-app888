# PromQL запросы для панели управления Grafana: Бизнес-метрики RehabCenter

## Описание
Данный документ содержит PromQL запросы для визуализации бизнес-метрик системы RehabCenter в Grafana.

## Метрики

### 1. Количество активных курсов реабилитации
**Метрика:** `rehab_active_courses_count`
**Тип:** Gauge
**Описание:** Количество RehabilitationCourse со статусом «Активный»

**PromQL запросы:**

```promql
# Текущее значение
rehab_active_courses_count

# Среднее значение за последний час
avg_over_time(rehab_active_courses_count[1h])

# Изменение за последний час
rehab_active_courses_count - rehab_active_courses_count offset 1h

# Максимальное значение за последние 24 часа
max_over_time(rehab_active_courses_count[24h])

# Минимальное значение за последние 24 часа
min_over_time(rehab_active_courses_count[24h])
```

### 2. Занятость коек (процент)
**Метрика:** `rehab_bed_occupancy_percentage`
**Тип:** Gauge
**Описание:** (Занятые койки / Общее количество коек) * 100

**PromQL запросы:**

```promql
# Текущий процент занятости
rehab_bed_occupancy_percentage

# Средний процент занятости за последние 24 часа
avg_over_time(rehab_bed_occupancy_percentage[24h])

# Максимальный процент занятости за последние 7 дней
max_over_time(rehab_bed_occupancy_percentage[7d])

# Изменение процента занятости за последний час
rehab_bed_occupancy_percentage - rehab_bed_occupancy_percentage offset 1h

# Тренд (линейная регрессия за последние 6 часов)
deriv(rehab_bed_occupancy_percentage[6h])
```

### 3. Процент невыполненных назначений
**Метрика:** `rehab_unexecuted_orders_ratio`
**Тип:** Gauge
**Описание:** (Количество OrderExecutions со статусом «Невыполненный» или «Просроченный» / Общее количество заказов на сегодня) * 100

**PromQL запросы:**

```promql
# Текущий процент невыполненных назначений
rehab_unexecuted_orders_ratio

# Средний процент невыполненных назначений за последние 24 часа
avg_over_time(rehab_unexecuted_orders_ratio[24h])

# Максимальный процент невыполненных назначений за последние 7 дней
max_over_time(rehab_unexecuted_orders_ratio[7d])

# Изменение процента невыполненных назначений за последний час
rehab_unexecuted_orders_ratio - rehab_unexecuted_orders_ratio offset 1h

# Тренд (линейная регрессия за последние 6 часов)
deriv(rehab_unexecuted_orders_ratio[6h])
```

### 4. Дополнительные метрики (опциональные)

**Общее количество активных пациентов:**
```promql
rehab_total_patients_count
avg_over_time(rehab_total_patients_count[1h])
```

**Количество назначений на сегодня:**
```promql
rehab_today_appointments_count
avg_over_time(rehab_today_appointments_count[1h])
```

**Количество запланированных назначений на сегодня:**
```promql
rehab_pending_appointments_count
avg_over_time(rehab_pending_appointments_count[1h])
```

**Количество активного персонала:**
```promql
rehab_active_staff_count
avg_over_time(rehab_active_staff_count[1h])
```

**Количество критических назначений:**
```promql
rehab_critical_orders_count
avg_over_time(rehab_critical_orders_count[1h])
```

**Количество доступных коек:**
```promql
rehab_available_beds_count
avg_over_time(rehab_available_beds_count[1h])
```

## Примеры панелей Grafana

### Панель 1: Обзор занятости коек
**Заголовок:** Занятость коек
**Визуализация:** Стат (Stat)
**Запрос:**
```promql
rehab_bed_occupancy_percentage
```
**Единицы:** Процент (0-100)
**Пороги:**
- Зеленый: < 80%
- Желтый: 80-95%
- Красный: >= 95%

### Панель 2: График занятости коек за 24 часа
**Заголовок:** Динамика занятости коек
**Визуализация:** График (Graph)
**Запрос:**
```promql
rehab_bed_occupancy_percentage
```
**Легенда:** `{{ __name__ }}`

### Панель 3: Процент невыполненных назначений
**Заголовок:** Невыполненные назначения
**Визуализация:** Стат (Stat)
**Запрос:**
```promql
rehab_unexecuted_orders_ratio
```
**Единицы:** Процент (0-100)
**Пороги:**
- Зеленый: < 10%
- Желтый: 10-15%
- Красный: > 15%

### Панель 4: График невыполненных назначений
**Заголовок:** Динамика невыполненных назначений
**Визуализация:** График (Graph)
**Запрос:**
```promql
rehab_unexecuted_orders_ratio
```

### Панель 5: Активные курсы реабилитации
**Заголовок:** Активные курсы
**Визуализация:** Стат (Stat)
**Запрос:**
```promql
rehab_active_courses_count
```
**Единицы:** Короткие

### Панель 6: Сводная панель
**Заголовок:** Ключевые показатели
**Визуализация:** Таблица (Table) или несколько Стат (Stat)
**Запросы:**
```promql
# Запрос 1: Активные курсы
rehab_active_courses_count

# Запрос 2: Занятость коек
rehab_bed_occupancy_percentage

# Запрос 3: Невыполненные назначения
rehab_unexecuted_orders_ratio

# Запрос 4: Активные пациенты
rehab_total_patients_count

# Запрос 5: Активный персонал
rehab_active_staff_count
```

## Рекомендации по настройке панели

1. **Обновление:** Рекомендуется обновлять панель каждые 60 секунд (соответствует интервалу сбора метрик)
2. **Временной диапазон:** По умолчанию использовать последние 24 часа для графиков
3. **Пороги:** Настроить визуальные пороги для критических значений
4. **Аннотации:** Добавить аннотации при срабатывании алертов
5. **Экспорт:** Настроить экспорт дашборда в PDF для еженедельных отчетов


