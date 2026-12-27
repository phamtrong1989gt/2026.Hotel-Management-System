// =============================================================================
// operations-report-dashboard-blocks.test.mjs — canh hai khối của Dashboard (dev 2026-12-27, decisions OperationsReport #44):
//   (1) «Phòng trống đêm mai» (R-15-10-12): loại đặt vượt đứng đầu, loại 0 / 0 không hiện (trừ khi mọi loại đều 0 / 0), thứ tự còn lại giữ như máy chủ, không sửa dữ liệu gốc;
//   (2) «Công suất và doanh thu 7 ngày» (R-15-10-26): bảy ngày không doanh thu ⇒ trục tiền cố định 0–1 triệu, các mốc không trùng chữ; có doanh thu (kể cả âm) ⇒ để ECharts tự chia.
//   Trục thử bằng ECharts THẬT (vẽ ra chuỗi SVG, không cần trình duyệt). Phần nối dây đọc chuỗi mã. Đột biến thử trên BẢN SAO: `OPERATIONS_REPORT_FE_DIR`.
//   Chạy: `node --test scripts/tests/operations-report-dashboard-blocks.test.mjs` hoặc `npm run check:unit`.
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { join } from 'node:path';
import * as echarts from 'echarts';
import { readFileSync } from './_component-source.mjs';
import { APP, loadTs } from './_ts-loader.mjs';

const DIR = process.env.OPERATIONS_REPORT_FE_DIR || join(APP, 'features', 'main', 'operations-report');
const src = (rel) => readFileSync(join(DIR, rel), 'utf8').replace(/\/\*[\s\S]*?\*\//g, '').replace(/^\s*\/\/.*$/gm, '');

let data;
let util;
const cleanups = [];
before(async () => {
  const a = await loadTs(join(DIR, 'parts', 'operations-dashboard-data.util.ts'));
  const b = await loadTs(join(DIR, 'parts', 'operations-dashboard.util.ts'));
  data = a.mod;
  util = b.mod;
  cleanups.push(a.cleanup, b.cleanup);
});
after(() => cleanups.forEach((c) => c && c()));

const row = (roomTypeId, totalRooms, heldRooms) => ({ roomTypeId, roomTypeName: `Loại ${roomTypeId}`, totalRooms, heldRooms, freeRooms: Math.max(0, totalRooms - heldRooms), overbooked: Math.max(0, heldRooms - totalRooms) });
const ids = (rows) => rows.map((r) => r.roomTypeId);

test('đêm mai: loại đặt vượt lên đầu (vượt nhiều đứng trước), loại 0 / 0 không hiện, còn lại giữ thứ tự máy chủ', () => {
  const rows = [row(1, 0, 0), row(2, 3, 1), row(3, 2, 3), row(4, 5, 5), row(5, 1, 4), row(6, 0, 0), row(7, 4, 0)];
  const before = structuredClone(rows);
  assert.deepEqual(ids(data.tomorrowTableRows(rows)), [5, 3, 2, 4, 7]);
  assert.deepEqual(rows, before, 'không sửa dữ liệu gốc');
});

test('đêm mai: loại mất hết phòng mà còn khách giữ (0 phòng, giữ 1) vẫn phải hiện là đặt vượt', () => {
  assert.deepEqual(ids(data.tomorrowTableRows([row(1, 3, 0), row(2, 0, 1)])), [2, 1]);
});

test('đêm mai: tổng phòng trống không đổi khi bỏ loại 0 / 0; chưa có dữ liệu ⇒ bảng rỗng', () => {
  const rows = [row(1, 0, 0), row(2, 3, 1), row(3, 2, 3)];
  const free = (list) => list.reduce((s, r) => s + r.freeRooms, 0);
  assert.equal(free(data.tomorrowTableRows(rows)), free(rows));
  assert.deepEqual(data.tomorrowTableRows(null), []);
  assert.deepEqual(data.tomorrowTableRows(undefined), []);
});

test('đêm mai: mọi loại đều 0 / 0 (khách sạn khai loại mà chưa khai phòng) ⇒ hiện đủ, không thành bảng rỗng', () => {
  assert.deepEqual(ids(data.tomorrowTableRows([row(2, 0, 0), row(1, 0, 0)])), [2, 1]);
});

test('đêm mai: thẻ dùng đúng hàm này', () => {
  assert.match(src('parts/ops-dash-tomorrow-list.component.ts'), /rows = computed\(\(\) => tomorrowTableRows\(this\.dashboard\(\)\?\.tomorrowRows\)\)/);
});

/** Nhãn trục tiền mà ECharts thật vẽ ra cho bảy ngày doanh thu; `cap` = trần truyền vào trục. */
function axisLabels(revenues, cap) {
  const chart = echarts.init(null, null, { renderer: 'svg', ssr: true, width: 520, height: 180 });
  const labels = new Set();
  try {
    chart.setOption({
      animation: false,
      xAxis: { type: 'category', data: revenues.map((_, i) => `n${i}`) },
      yAxis: { type: 'value', max: cap, axisLabel: { formatter: (v) => { const t = (v / 1e6).toFixed(util.millionDecimals(v)); labels.add(`${v}|${t}`); return t; } } },
      series: [{ type: 'bar', data: revenues }],
    });
    chart.renderToSVGString();
  } finally {
    chart.dispose();
  }
  return [...labels].map((x) => x.split('|')[1]);
}
const unique = (list) => new Set(list.map(Number)).size === list.length;

test('trục tiền: bảy ngày doanh thu 0 ⇒ mốc «0 · 0,2 … 1 triệu», không lặp «0 triệu»', () => {
  const zero = [0, 0, 0, 0, 0, 0, 0];
  assert.equal(unique(axisLabels(zero, undefined)), false, 'đối chứng: để mặc định thì các mốc trùng chữ');
  const labels = axisLabels(zero, data.moneyAxisMax(zero.map((revenue) => ({ revenue }))));
  assert.ok(labels.length >= 3 && unique(labels), `mốc: ${labels}`);
  assert.equal(Math.max(...labels.map(Number)), 1);
});

test('trục tiền: có doanh thu (nhỏ, lớn, âm) ⇒ không đặt trần; không có số ⇒ như bằng 0', () => {
  for (const revenue of [50_000, 2_100_000, 300_000_000, -500_000]) assert.equal(data.moneyAxisMax([{ revenue: 0 }, { revenue }, { revenue: null }]), undefined, String(revenue));
  assert.equal(data.moneyAxisMax([{ revenue: null }, {}, { revenue: 0 }]), 1_000_000);
  assert.ok(unique(axisLabels([0, 0, 0, 0, 0, 0, 2_100_000], undefined)));
});

test('trục tiền: biểu đồ truyền trần này vào đúng trục «triệu», trục công suất giữ trần riêng', () => {
  const trend = src('parts/ops-dash-trend.component.ts');
  assert.match(trend, /\{ type: 'value', max: moneyAxisMax\(list\), axisLabel: \{ color: p\.muted, formatter: \(v: number \| string\) => million\(Number\(v\)\) \}/);
  assert.equal(trend.match(/max: moneyAxisMax\(/g).length, 1);
  assert.equal(trend.match(/min: 0, max: occMax/g).length, 2);
});
