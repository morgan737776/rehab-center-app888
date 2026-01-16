# Установка пакета @tanstack/react-virtual в Docker

## ✅ Хорошая новость

**Пакет уже указан в `package.json`!** Dockerfile автоматически установит его при сборке образа.

## 🔧 Что нужно сделать

### Вариант 1: Пересобрать Docker образ (рекомендуется)

Выполните в корневой директории проекта:

```bash
docker-compose build frontend
```

Или для пересборки всех сервисов:

```bash
docker-compose build
```

### Вариант 2: Пересоздать контейнер

```bash
docker-compose up -d --build frontend
```

### Вариант 3: Полная пересборка

```bash
docker-compose down
docker-compose build --no-cache frontend
docker-compose up -d
```

## 📋 Проверка установки

После пересборки проверьте, что пакет установлен:

```bash
docker-compose exec frontend ls node_modules/@tanstack/react-virtual
```

Или зайдите в контейнер:

```bash
docker-compose exec frontend sh
ls node_modules/@tanstack/react-virtual
exit
```

## 🔍 Как это работает

В `Dockerfile` (строка 24) уже есть команда:

```dockerfile
RUN --mount=type=cache,target=/root/.npm \
    npm install --legacy-peer-deps --prefer-offline --no-audit --no-fund
```

Эта команда автоматически установит **все** пакеты из `package.json`, включая `@tanstack/react-virtual`.

## ⚠️ Важно

- **Не нужно** устанавливать пакеты на хосте
- **Не нужно** запускать `npm install` вручную
- **Нужно** только пересобрать Docker образ

## 🚀 Быстрая команда

```bash
cd C:\FULL_INSTALLATION_PACKAGE
docker-compose build frontend && docker-compose up -d frontend
```

## 📝 Примечание

Если вы используете volume mount для `node_modules` (в docker-compose.yml), то нужно:
1. Удалить volume (если есть)
2. Пересобрать образ
3. Запустить контейнер

```bash
docker-compose down -v
docker-compose build frontend
docker-compose up -d
```

