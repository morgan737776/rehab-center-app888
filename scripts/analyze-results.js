// analyze-results.js
const fs = require('fs');
const path = require('path');

// Чтение файла результатов
const resultsFile = process.argv[2] || 'load-test-results/summary.json';

if (!fs.existsSync(resultsFile)) {
  console.error(`Results file not found: ${resultsFile}`);
  process.exit(1);
}

const results = JSON.parse(fs.readFileSync(resultsFile, 'utf8'));

console.log('=== Load Test Results Analysis ===\n');

// Основные метрики
const httpReqs = results.metrics.http_reqs || { values: { count: 0 } };
const httpFailed = results.metrics.http_req_failed || { values: { rate: 0 } };
const httpDuration = results.metrics.http_req_duration || { 
  values: { 
    avg: 0, 
    'p(50)': 0,
    'p(75)': 0,
    'p(90)': 0,
    'p(95)': 0, 
    'p(99)': 0,
    min: 0,
    max: 0
  } 
};

const checks = results.metrics.checks || { values: { passes: 0, fails: 0 } };
const vus = results.metrics.vus || { values: { value: 0, max: 0 } };

console.log('📊 Request Metrics:');
console.log(`  Total Requests: ${httpReqs.values.count.toLocaleString()}`);
console.log(`  Failed Requests: ${(httpReqs.values.count * httpFailed.values.rate).toFixed(0)}`);
console.log(`  Success Rate: ${((1 - httpFailed.values.rate) * 100).toFixed(2)}%`);

console.log('\n⏱️  Response Time Metrics:');
console.log(`  Average: ${httpDuration.values.avg.toFixed(2)}ms`);
console.log(`  Median (P50): ${httpDuration.values['p(50)'] ? httpDuration.values['p(50)'].toFixed(2) : 'N/A'}ms`);
console.log(`  P75: ${httpDuration.values['p(75)'] ? httpDuration.values['p(75)'].toFixed(2) : 'N/A'}ms`);
console.log(`  P90: ${httpDuration.values['p(90)'] ? httpDuration.values['p(90)'].toFixed(2) : 'N/A'}ms`);
console.log(`  P95: ${httpDuration.values['p(95)'].toFixed(2)}ms`);
console.log(`  P99: ${httpDuration.values['p(99)'] ? httpDuration.values['p(99)'].toFixed(2) : 'N/A'}ms`);
console.log(`  Min: ${httpDuration.values.min ? httpDuration.values.min.toFixed(2) : 'N/A'}ms`);
console.log(`  Max: ${httpDuration.values.max ? httpDuration.values.max.toFixed(2) : 'N/A'}ms`);

console.log('\n✅ Check Results:');
console.log(`  Passed: ${checks.values.passes || 0}`);
console.log(`  Failed: ${checks.values.fails || 0}`);
if (checks.values.passes + checks.values.fails > 0) {
  const checkPassRate = (checks.values.passes / (checks.values.passes + checks.values.fails) * 100).toFixed(2);
  console.log(`  Pass Rate: ${checkPassRate}%`);
}

console.log('\n👥 Virtual Users:');
console.log(`  Peak VUs: ${vus.values.max || 0}`);
console.log(`  Final VUs: ${vus.values.value || 0}`);

console.log('\n⏱️  Test Duration:');
console.log(`  Total: ${(results.state.testRunDurationMs / 1000).toFixed(2)} seconds`);
console.log(`  ${(results.state.testRunDurationMs / 60000).toFixed(2)} minutes`);

// Проверка SLA
console.log('\n📋 SLA Compliance:');
const slaViolations = [];

if (httpDuration.values['p(95)'] > 500) {
  slaViolations.push(`❌ P95 response time (${httpDuration.values['p(95)'].toFixed(2)}ms) exceeds 500ms`);
} else {
  console.log(`  ✅ P95 response time: ${httpDuration.values['p(95)'].toFixed(2)}ms < 500ms`);
}

if (httpFailed.values.rate > 0.01) {
  slaViolations.push(`❌ Error rate (${(httpFailed.values.rate * 100).toFixed(2)}%) exceeds 1%`);
} else {
  console.log(`  ✅ Error rate: ${(httpFailed.values.rate * 100).toFixed(2)}% < 1%`);
}

if (slaViolations.length > 0) {
  console.log('\n⚠️  SLA Violations:');
  slaViolations.forEach(v => console.log(`  ${v}`));
} else {
  console.log('\n✅ All SLA requirements met!');
}

// Рекомендации
console.log('\n💡 Recommendations:');
if (httpDuration.values['p(95)'] > 500) {
  console.log('  - Consider optimizing slow endpoints');
  console.log('  - Review database query performance');
  console.log('  - Check for missing indexes');
}

if (httpFailed.values.rate > 0.05) {
  console.log('  - Investigate failed requests');
  console.log('  - Check server error logs');
  console.log('  - Verify API endpoints are working correctly');
}

if (httpDuration.values.max > 5000) {
  console.log('  - Some requests are taking very long (>5s)');
  console.log('  - Consider implementing request timeouts');
  console.log('  - Review slow query logs');
}

console.log('');

