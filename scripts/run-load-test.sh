#!/bin/bash
# run-load-test.sh

set -e

echo "🚀 Starting RehabCenter Load Test"

# Цвета для вывода
RED='\033[0;31m'
GREEN='\033[0;32m'
YELLOW='\033[1;33m'
NC='\033[0m' # No Color

# Проверка здоровья системы
echo "Checking system health..."
if ! curl -s http://localhost:5000/health > /dev/null 2>&1 && ! curl -s http://localhost:5000/api/dashboard/stats > /dev/null 2>&1; then
    echo -e "${RED}API is not healthy! Please ensure the API is running on http://localhost:5000${NC}"
    exit 1
fi
echo -e "${GREEN}✓ API is healthy${NC}"

# Создание директории для результатов
mkdir -p load-test-results

# Проверка наличия K6
if ! command -v k6 &> /dev/null; then
    echo -e "${YELLOW}K6 is not installed. Installing...${NC}"
    # Попытка установки через менеджер пакетов
    if [[ "$OSTYPE" == "linux-gnu"* ]]; then
        sudo apt-key adv --keyserver hkp://keyserver.ubuntu.com:80 --recv-keys C5AD17C747E3415A3642D57D77C6C491D6AC1D69
        echo "deb https://dl.k6.io/deb stable main" | sudo tee /etc/apt/sources.list.d/k6.list
        sudo apt-get update
        sudo apt-get install k6
    elif [[ "$OSTYPE" == "darwin"* ]]; then
        brew install k6
    else
        echo -e "${RED}Please install K6 manually from https://k6.io/docs/getting-started/installation/${NC}"
        exit 1
    fi
fi

# Запуск мониторинга (опционально)
if [ "$1" == "--with-monitoring" ]; then
    echo "Starting monitoring stack..."
    docker-compose -f docker-compose.monitoring.yml up -d
    
    echo "Waiting for InfluxDB to be ready..."
    sleep 10
    
    # Запуск K6 с выводом в InfluxDB
    echo "Running K6 load test with InfluxDB output..."
    k6 run \
        --out influxdb=http://admin:admin123@localhost:8086/k6 \
        --summary-export=load-test-results/summary.json \
        k6-scripts/rehabcenter-load-test.js
else
    # Запуск K6 локально
    echo "Running K6 load test..."
    k6 run \
        --summary-export=load-test-results/summary.json \
        k6-scripts/rehabcenter-load-test.js
fi

# Генерация отчета
if [ -f "load-test-results/summary.json" ]; then
    echo "Generating report..."
    node scripts/analyze-results.js load-test-results/summary.json > load-test-results/report.txt
    
    echo -e "${GREEN}✅ Load test completed!${NC}"
    echo "Results saved to:"
    echo "  - load-test-results/summary.json"
    echo "  - load-test-results/summary.html"
    echo "  - load-test-results/report.txt"
    
    # Отображение краткого отчета
    if [ -f "load-test-results/report.txt" ]; then
        echo ""
        echo "=== Quick Report ==="
        cat load-test-results/report.txt
    fi
else
    echo -e "${RED}Failed to generate results${NC}"
    exit 1
fi

