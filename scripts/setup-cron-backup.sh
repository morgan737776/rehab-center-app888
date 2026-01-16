#!/bin/bash
# scripts/setup-cron-backup.sh
# Настройка автоматического резервного копирования через cron (Linux/Mac)

SCRIPT_PATH="$(cd "$(dirname "$0")" && pwd)/backup-automation.sh"
CRON_LOG="/var/log/rehabcenter-backup.log"

echo ""
echo "📅 Setting up automatic daily backups..."
echo "═══════════════════════════════════════════════════"
echo ""

# Проверяем права на выполнение
chmod +x "$SCRIPT_PATH"

# Создаем директорию для логов (если не существует)
sudo mkdir -p "$(dirname "$CRON_LOG")" 2>/dev/null || mkdir -p "$(dirname "$CRON_LOG")"

# Удаляем существующую задачу cron (если есть)
(crontab -l 2>/dev/null | grep -v "backup-automation.sh") | crontab -

# Добавляем новую задачу cron (ежедневно в 2:00)
CRON_JOB="0 2 * * * $SCRIPT_PATH >> $CRON_LOG 2>&1"

(crontab -l 2>/dev/null; echo "$CRON_JOB") | crontab -

if [ $? -eq 0 ]; then
    echo "✅ Scheduled task created successfully!"
    echo ""
    echo "📊 Task Details:"
    echo "  • Schedule: Daily at 2:00 AM"
    echo "  • Script: $SCRIPT_PATH"
    echo "  • Log file: $CRON_LOG"
    echo ""
    echo "💡 To view cron tasks:"
    echo "   crontab -l"
    echo ""
    echo "💡 To remove the task:"
    echo "   crontab -l | grep -v backup-automation.sh | crontab -"
    echo ""
    echo "═══════════════════════════════════════════════════"
    echo ""
else
    echo "❌ Failed to create scheduled task"
    echo ""
    echo "💡 You can run backups manually using:"
    echo "   $SCRIPT_PATH"
    exit 1
fi

