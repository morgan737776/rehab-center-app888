# RehabCenter Monitoring Stack

Comprehensive monitoring solution for the RehabCenter application using Prometheus and Grafana.

## Overview

The monitoring stack consists of:
- **Prometheus**: Metrics collection and alerting
- **Grafana**: Metrics visualization and dashboards
- **Alertmanager**: Alert routing and notification management

## Quick Start

### Start Monitoring Stack

```bash
# Start all services including monitoring
docker-compose up -d

# Access Grafana
open http://localhost:3000
# Default credentials: admin / (from .env GF_SECURITY_ADMIN_PASSWORD)

# Access Prometheus
open http://localhost:9090

# Access Alertmanager
open http://localhost:9093
```

## Architecture

```
┌─────────────┐     ┌──────────────┐     ┌─────────────┐
│ Application │────▶│  Prometheus  │────▶│   Grafana   │
│   Metrics   │     │   (Scraper)  │     │ (Dashboard) │
└─────────────┘     └──────────────┘     └─────────────┘
                           │
                           ▼
                    ┌──────────────┐
                    │ Alertmanager │
                    │  (Alerting)  │
                    └──────────────┘
```

## Metrics Collected

### Application Metrics (API)
- **Request Rate**: `http_requests_total`
- **Response Time**: `http_request_duration_seconds`
- **Error Rate**: `http_requests_total{status=~"5.."}`
- **Memory Usage**: `process_resident_memory_bytes`
- **CPU Usage**: `process_cpu_seconds_total`

### Database Metrics (PostgreSQL)
- **Active Connections**: `pg_stat_database_numbackends`
- **Max Connections**: `pg_settings_max_connections`
- **Query Performance**: `pg_stat_database_tup_returned`
- **Database Size**: `pg_database_size_bytes`

### Cache Metrics (Redis)
- **Memory Usage**: `redis_memory_used_bytes`
- **Hit Rate**: `redis_keyspace_hits_total`
- **Evicted Keys**: `redis_evicted_keys_total`

### Message Broker Metrics (RabbitMQ)
- **Queue Size**: `rabbitmq_queue_messages`
- **Consumer Count**: `rabbitmq_queue_consumers`
- **Message Rate**: `rabbitmq_queue_messages_published_total`

## Dashboards

### Application Overview Dashboard
**File**: `grafana/dashboards/application-overview.json`

**Panels**:
1. **API Request Rate**: Real-time request throughput
2. **API Error Rate**: 4xx and 5xx error rates
3. **API Response Time**: p50 and p95 latency
4. **Database Connections**: Active vs max connections
5. **Memory Usage**: API and Redis memory consumption
6. **CPU Usage**: API CPU utilization
7. **RabbitMQ Queue Size**: Message queue depths
8. **Service Health Status**: Up/down status of all services

**Access**: http://localhost:3000/d/rehabcenter-overview

## Alerting Rules

**File**: `prometheus/alerts/rehabcenter-alerts.yml`

### Critical Alerts
- **APIDown**: API is unreachable for >1 minute
- **DatabaseDown**: Database is unreachable for >1 minute
- **HealthCheckFailing**: Health check endpoint failing for >2 minutes

### Warning Alerts
- **APIHighErrorRate**: 5xx error rate >5% for 5 minutes
- **APIHighLatency**: p95 latency >2s for 5 minutes
- **DatabaseHighConnections**: Connection usage >80% for 5 minutes
- **RedisHighMemoryUsage**: Memory usage >90% for 5 minutes
- **RabbitMQHighQueueSize**: Queue size >1000 messages for 10 minutes
- **HighCPUUsage**: CPU usage >80% for 10 minutes
- **HighMemoryUsage**: Memory usage >90% for 5 minutes

## Alert Configuration

### Alertmanager Configuration

**File**: `alertmanager/alertmanager.yml`

Configure notification channels:

```yaml
route:
  receiver: 'default'
  group_by: ['alertname', 'severity']
  group_wait: 10s
  group_interval: 10s
  repeat_interval: 12h

receivers:
  - name: 'default'
    slack_configs:
      - api_url: 'YOUR_SLACK_WEBHOOK_URL'
        channel: '#alerts'
        title: '{{ .GroupLabels.alertname }}'
        text: '{{ range .Alerts }}{{ .Annotations.description }}{{ end }}'
```

### Supported Notification Channels
- Slack
- Email
- PagerDuty
- Webhook
- Microsoft Teams

## Prometheus Configuration

**File**: `prometheus.yml`

### Scrape Targets
- **rehabcenter-api**: Backend API metrics (10s interval)
- **rehabcenter-health**: Health check endpoint (30s interval)
- **postgres**: Database metrics via postgres_exporter
- **redis**: Cache metrics via redis_exporter
- **rabbitmq**: Message broker metrics via management API
- **grafana**: Grafana self-monitoring

## Troubleshooting

### Prometheus Not Scraping Metrics

```bash
# Check Prometheus targets
curl http://localhost:9090/api/v1/targets

# Check if API is exposing metrics
curl http://localhost:5000/metrics

# View Prometheus logs
docker-compose logs prometheus
```

### Grafana Dashboard Not Loading

```bash
# Check Grafana logs
docker-compose logs grafana

# Verify datasource connection
curl http://localhost:3000/api/datasources

# Restart Grafana
docker-compose restart grafana
```

### Alerts Not Firing

```bash
# Check alert rules
curl http://localhost:9090/api/v1/rules

# Check Alertmanager
curl http://localhost:9093/api/v2/alerts

# View Alertmanager logs
docker-compose logs alertmanager
```

## Adding Custom Metrics

### Backend (.NET)

```csharp
using Prometheus;

// Counter
private static readonly Counter RequestCounter = Metrics
    .CreateCounter("myapp_requests_total", "Total requests");

// Histogram
private static readonly Histogram RequestDuration = Metrics
    .CreateHistogram("myapp_request_duration_seconds", "Request duration");

// Usage
RequestCounter.Inc();
using (RequestDuration.NewTimer())
{
    // Your code here
}
```

### Custom Dashboard

1. Create dashboard in Grafana UI
2. Export JSON: Settings → JSON Model
3. Save to `grafana/dashboards/my-dashboard.json`
4. Restart Grafana to load: `docker-compose restart grafana`

## Performance Tuning

### Prometheus Storage

```yaml
# In docker-compose.yml
prometheus:
  command:
    - '--storage.tsdb.retention.time=30d'  # Keep data for 30 days
    - '--storage.tsdb.retention.size=10GB' # Max 10GB storage
```

### Scrape Interval Optimization

- **High-frequency** (10s): Critical metrics (API, health checks)
- **Medium-frequency** (30s): Database, cache metrics
- **Low-frequency** (1m): Infrastructure metrics

## Security

### Grafana Authentication

Configure in `.env`:
```bash
GF_SECURITY_ADMIN_USER=admin
GF_SECURITY_ADMIN_PASSWORD=your_secure_password
GF_USERS_ALLOW_SIGN_UP=false
```

### Prometheus Access Control

Add basic auth in `prometheus.yml`:
```yaml
basic_auth:
  username: 'prometheus'
  password: 'your_password'
```

## Backup & Restore

### Backup Grafana Dashboards

```bash
# Export all dashboards
docker-compose exec grafana grafana-cli admin export-dashboard

# Backup Grafana database
docker-compose exec grafana tar czf /tmp/grafana-backup.tar.gz /var/lib/grafana
docker cp rehabcenter-grafana:/tmp/grafana-backup.tar.gz ./backups/
```

### Backup Prometheus Data

```bash
# Prometheus data is in Docker volume
docker run --rm -v rehabcenter_prometheus_data:/data -v $(pwd)/backups:/backup \
  alpine tar czf /backup/prometheus-backup.tar.gz /data
```

## Resources

- [Prometheus Documentation](https://prometheus.io/docs/)
- [Grafana Documentation](https://grafana.com/docs/)
- [Prometheus Best Practices](https://prometheus.io/docs/practices/)
- [Grafana Dashboard Examples](https://grafana.com/grafana/dashboards/)

## Support

For monitoring issues:
1. Check service logs: `docker-compose logs <service>`
2. Verify configuration files
3. Review [DEPLOYMENT.md](../docs/DEPLOYMENT.md)
4. Open GitHub issue with logs and configuration
