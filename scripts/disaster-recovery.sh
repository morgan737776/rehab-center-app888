#!/bin/bash
# scripts/disaster-recovery.sh
# Disaster Recovery процедура для RehabCenter

set -e

echo "🚨 DISASTER RECOVERY PROCEDURE"
echo "═══════════════════════════════════════════════════"

CONTAINER_DB="rehabcenter-db"
CONTAINER_REDIS="rehabcenter-redis"
CONTAINER_API="rehabcenter-api"
CONTAINER_RABBITMQ="rehabcenter-rabbitmq"
DB_NAME="RehabCenterDb"
DB_USER="postgres"

# 1. Проверка состояния системы
check_system_health() {
    echo ""
    echo "📊 Checking system health..."
    echo "───────────────────────────────────────────────"
    
    local services=("$CONTAINER_API" "$CONTAINER_DB" "$CONTAINER_REDIS" "$CONTAINER_RABBITMQ")
    local all_healthy=true
    
    for service in "${services[@]}"; do
        if docker ps --format "{{.Names}}" | grep -q "^${service}$"; then
            local status=$(docker inspect --format='{{.State.Status}}' "$service" 2>/dev/null || echo "unknown")
            if [ "$status" = "running" ]; then
                echo "✅ $service is running"
            else
                echo "⚠️  $service is $status"
                all_healthy=false
            fi
        else
            echo "❌ $service is DOWN or not found"
            all_healthy=false
        fi
    done
    
    echo "───────────────────────────────────────────────"
    
    if [ "$all_healthy" = true ]; then
        echo "✅ All services are healthy"
        return 0
    else
        echo "❌ Some services are unhealthy"
        return 1
    fi
}

# 2. Восстановление из последнего бэкапа
restore_from_backup() {
    echo ""
    echo "🔄 Starting restoration from backup..."
    echo "───────────────────────────────────────────────"
    
    # Найти последний бэкап
    if [ ! -d "/backups" ] && [ ! -d "./backups" ]; then
        echo "❌ No backups directory found!"
        return 1
    fi
    
    local backup_base="/backups"
    if [ ! -d "$backup_base" ]; then
        backup_base="./backups"
    fi
    
    local latest_backup=$(ls -t "$backup_base" | head -n 1)
    
    if [ -z "$latest_backup" ]; then
        echo "❌ No backup found!"
        return 1
    fi
    
    local backup_path="$backup_base/$latest_backup"
    echo "📁 Found backup: $latest_backup"
    echo "📍 Backup path: $backup_path"
    
    # Проверяем наличие файлов бэкапа
    if [ ! -d "$backup_path" ]; then
        echo "❌ Backup directory not found: $backup_path"
        return 1
    fi
    
    # Восстановить БД
    if [ -f "$backup_path/database.sql.gz" ]; then
        echo "📊 Restoring database from $backup_path/database.sql.gz..."
        gunzip < "$backup_path/database.sql.gz" | docker exec -i "$CONTAINER_DB" psql -U "$DB_USER" "$DB_NAME"
        echo "✅ Database restored"
    elif [ -f "$backup_path/database.sql.zip" ]; then
        echo "📊 Restoring database from $backup_path/database.sql.zip..."
        unzip -p "$backup_path/database.sql.zip" | docker exec -i "$CONTAINER_DB" psql -U "$DB_USER" "$DB_NAME"
        echo "✅ Database restored"
    else
        echo "⚠️  Warning: Database backup file not found"
    fi
    
    # Восстановить файлы
    if [ -f "$backup_path/files.tar.gz" ]; then
        echo "📁 Restoring files from $backup_path/files.tar.gz..."
        mkdir -p /app/uploads
        tar xzf "$backup_path/files.tar.gz" -C /
        echo "✅ Files restored"
    elif [ -f "$backup_path/files.zip" ]; then
        echo "📁 Restoring files from $backup_path/files.zip..."
        unzip -o "$backup_path/files.zip" -d /
        echo "✅ Files restored"
    else
        echo "⚠️  Warning: Files backup not found (skipping)"
    fi
    
    # Восстановить Redis
    if [ -f "$backup_path/redis.rdb" ]; then
        echo "🔴 Restoring Redis from $backup_path/redis.rdb..."
        docker cp "$backup_path/redis.rdb" "$CONTAINER_REDIS:/data/dump.rdb"
        docker restart "$CONTAINER_REDIS" 2>/dev/null || echo "⚠️  Warning: Failed to restart Redis"
        echo "✅ Redis restored"
    else
        echo "⚠️  Warning: Redis backup not found (skipping)"
    fi
    
    echo "───────────────────────────────────────────────"
    echo "✅ Restoration completed from backup: $latest_backup"
    return 0
}

# 3. Перезапуск сервисов
restart_services() {
    echo ""
    echo "🔄 Restarting services..."
    echo "───────────────────────────────────────────────"
    
    local services=("$CONTAINER_DB" "$CONTAINER_REDIS" "$CONTAINER_RABBITMQ" "$CONTAINER_API")
    
    for service in "${services[@]}"; do
        if docker ps -a --format "{{.Names}}" | grep -q "^${service}$"; then
            echo "🔄 Restarting $service..."
            docker restart "$service" 2>/dev/null || echo "⚠️  Warning: Failed to restart $service"
            sleep 2
        fi
    done
    
    echo "✅ Services restarted"
}

# Главная логика
main() {
    if ! check_system_health; then
        echo ""
        echo "⚠️  System unhealthy, starting recovery procedure..."
        echo ""
        
        read -p "Do you want to restore from backup? (yes/no): " restore_confirm
        if [ "$restore_confirm" = "yes" ] || [ "$restore_confirm" = "y" ]; then
            if restore_from_backup; then
                echo ""
                echo "🔄 Restarting services..."
                restart_services
                
                echo ""
                echo "⏳ Waiting for services to be ready (30 seconds)..."
                sleep 30
                
                echo ""
                if check_system_health; then
                    echo ""
                    echo "═══════════════════════════════════════════════════"
                    echo "✅ Disaster recovery completed successfully!"
                    echo "═══════════════════════════════════════════════════"
                    return 0
                else
                    echo ""
                    echo "⚠️  Warning: Some services are still unhealthy after recovery"
                    return 1
                fi
            else
                echo ""
                echo "❌ Recovery failed. Please check logs and try again."
                return 1
            fi
        else
            echo "Recovery cancelled."
            return 1
        fi
    else
        echo ""
        echo "✅ System is healthy. No recovery needed."
        return 0
    fi
}

# Выполняем главную логику
main "$@"

