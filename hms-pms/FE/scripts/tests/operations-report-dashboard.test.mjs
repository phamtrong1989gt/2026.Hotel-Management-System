// =============================================================================
// operations-report-dashboard.test.mjs — canh «Dashboard quản lý khách sạn» (OperationsReport M9, GÓI A — ui-design.md, decisions #21–#23):
//   (1) chuẩn hoá phản hồi: ngày ISO → yyyy-MM-dd; TIỀN theo `revenueAllowed` của máy chủ (R-15-10-29);
//   (2) bản đã lưu («hiện ngay rồi cập nhật»): không ghi số tiền xuống trình duyệt, không lọt tiền sang phiên không có quyền, khoá đủ tài khoản + khách sạn + vai trò + ngày;
//   (3) ô chỉ số: 4 ô / 2 ô theo quyền tiền; mũi tên so ngày trước CHỈ khi hai ngày đều «Đã chốt» (D2);
//   (4) «Cần chú ý» Gói A: KHÔNG tích xanh «đã kiểm hết», KHÔNG kể nhóm chưa kiểm;
//   (5) không gọi API Gói B, khối Gói B chưa ai import, bản mẫu đã dọn; (6) nối dây trang.
//   Giới hạn: hàm thuần chạy thật; phần nối dây đọc chuỗi (KHÔNG dựng component / xem trình duyệt). Đột biến thử trên BẢN SAO: `OPERATIONS_REPORT_FE_DIR` (thư mục module FE bản sao).
//   Chạy: `node --test scripts/tests/operations-report-dashboard.test.mjs` hoặc `npm run check:unit`.
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { existsSync, readFileSync, readdirSync, statSync } from 'node:fs';
import { join } from 'node:path';
import ts from 'typescript';
import { APP, loadTs } from './_ts-loader.mjs';

const DIR = process.env.OPERATIONS_REPORT_FE_DIR || join(APP, 'features', 'main', 'operations-report');
// Bỏ chú thích để chỉ soi MÃ.
const code = (text) => text.replace(/<!--[\s\S]*?-->/g, '').replace(/\/\*[\s\S]*?\*\//g, '').replace(/^\s*\/\/.*$/gm, '').replace(/\s\/\/.*$/gm, '');
const src = (rel) => code(readFileSync(join(DIR, rel), 'utf8'));
const lang = (l) => JSON.parse(readFileSync(join(DIR, 'i18n', `${l}.json`), 'utf8'))['operations-report'].dashboard;
function files(dir = DIR, out = []) {
  for (const f of readdirSync(dir)) {
    const p = join(dir, f);
    if (statSync(p).isDirectory()) files(p, out);
    else if (/\.(ts|html)$/.test(f)) out.push(p);
  }
  return out;
}

let data;
let util;
let snap;
const cleanups = [];

before(async () => {
  const a = await loadTs(join(DIR, 'parts', 'operations-dashboard-data.util.ts'));
  const b = await loadTs(join(DIR, 'parts', 'operations-dashboard.util.ts'));
  const c = await loadTs(join(APP, 'features', 'shared', 'screen-snapshot.util.ts'));
  data = a.mod;
  util = b.mod;
  snap = c.mod;
  cleanups.push(a.cleanup, b.cleanup, c.cleanup);
});

after(() => cleanups.forEach((c) => c && c()));

/** Phản hồi GetDashboard mẫu (ngày ISO như máy chủ gửi). Số tiền là số bịa. */
const dto = (over = {}) => ({
  dataAt: '2026-12-16T10:00:00', systemDate: '2026-12-16T00:00:00', date: '2026-12-16T00:00:00', dataState: 1, available: 100, sold: 40, occupancyPercent: 40, monthOccupancyPercent: 50,
  adr: 900000, monthAdr: 800000, revpar: 360000, monthRevpar: 400000, roomRevenueMissing: false, monthUntilPrevious: false, roomDayNotConfigured: false,
  tomorrow: '2026-12-17T00:00:00', tomorrowFree: 12, tomorrowRows: [], overdueTotal: 0, overdueVietnam: 0, overdueForeign: 0, overdueNoGuest: 0,
  revenueAllowed: true, revenue: { day: 36000000, monthToDate: 500000000 },
  previous: { date: '2026-12-15T00:00:00', dataState: 0, occupancyPercent: 30, adr: 1000000, revpar: 300000, revenue: 30000000 },
  trend: [{ date: '2026-12-15T00:00:00', occupancyPercent: 30, revenue: 30000000, dataState: 0 }],
  forward: [{ date: '2026-12-17T00:00:00', totalRooms: 100, heldRooms: 88, freeRooms: 12, overbooked: 0 }],
  topServices: [{ serviceId: 1, code: 'A', name: 'Giặt ủi', total: 700000 }],
  ...over,
});

/** Mọi số tiền (chữ số) có trong `dto()` — chuỗi nào chứa một trong các số này là lọt tiền. */
const MONEY = ['900000', '800000', '360000', '400000', '36000000', '500000000', '1000000', '300000', '30000000', '700000'];
const leaked = (text) => MONEY.filter((n) => new RegExp(`(?<![0-9])${n}(?![0-9])`).test(text));

const fmt = {
  lang: 'vi',
  num: (v, d = 0) => (typeof v === 'number' && Number.isFinite(v) ? v.toFixed(d) : '—'),
  signed: (v) => String(v),
  dm: (day) => (day ? `${day.slice(8, 10)}/${day.slice(5, 7)}` : ''),
  dmy: (day) => (day ? `${day.slice(8, 10)}/${day.slice(5, 7)}/${day.slice(0, 4)}` : ''),
};

test('chuẩn hoá: ngày về yyyy-MM-dd; dãy vắng ⇒ rỗng; không sửa đầu vào', () => {
  const input = dto();
  const out = data.normalizeDashboard(input);
  assert.deepEqual([out.date, out.systemDate, out.tomorrow, out.previous.date, out.trend[0].date, out.forward[0].date],
    ['2026-12-16', '2026-12-16', '2026-12-17', '2026-12-15', '2026-12-15', '2026-12-17']);
  assert.equal(input.date, '2026-12-16T00:00:00', 'đầu vào giữ nguyên');
  assert.equal(out.revenue.day, 36000000, 'có quyền ⇒ giữ tiền');
  const bare = data.normalizeDashboard({ ...dto(), tomorrowRows: undefined, trend: undefined, forward: undefined });
  assert.deepEqual([bare.tomorrowRows, bare.trend, bare.forward], [[], [], []]);
  assert.equal(data.normalizeDashboard(null), null);
});

test('tiền: máy chủ nói revenueAllowed=false (hoặc vắng) ⇒ bỏ MỌI số tiền và cờ suy từ tiền, dù dữ liệu lỡ có', () => {
  for (const flag of [false, undefined]) {
    const out = data.normalizeDashboard(dto({ revenueAllowed: flag, roomRevenueMissing: true, roomDayNotConfigured: true, monthUntilPrevious: true }));
    assert.deepEqual(leaked(JSON.stringify(out)), [], `revenueAllowed=${flag}`);
    assert.equal(out.revenueAllowed, false);
    assert.deepEqual([out.roomRevenueMissing, out.roomDayNotConfigured, out.monthUntilPrevious], [false, false, false]);
    assert.equal(out.occupancyPercent, 40, 'công suất không phải tiền');
    assert.equal(out.previous.occupancyPercent, 30);
    assert.equal(out.trend[0].occupancyPercent, 30);
    assert.equal(out.forward[0].heldRooms, 88);
  }
});

test('bản đã lưu: KHÔNG ghi số tiền xuống trình duyệt; đọc lại cho vai trò không quyền Doanh thu ⇒ không số tiền nào; chủ khác không đọc được', () => {
  const store = new Map();
  const area = { getItem: (k) => store.get(k) ?? null, setItem: (k, v) => store.set(k, v) };
  const owner = data.dashboardCacheOwner(7, 3, 'le-tan', '2026-12-16', '2026-12-16T00:00:00');
  const saved = data.normalizeDashboard(dto());
  const first = new snap.ScreenSnapshot('k', area, data.DASHBOARD_MONEY_FIELDS);
  first.save(owner, saved);
  assert.deepEqual(leaked(store.get('k')), [], 'sessionStorage không có số tiền');
  // Cùng phiên (bộ nhớ còn đủ tiền): vai trò không có quyền vẫn không thấy.
  assert.deepEqual(leaked(JSON.stringify(data.normalizeDashboard(first.read(owner), false))), []);
  assert.equal(data.normalizeDashboard(first.read(owner), false).revenueAllowed, false);
  assert.ok(leaked(JSON.stringify(data.normalizeDashboard(first.read(owner), true))).length > 0, 'có quyền ⇒ hiện ngay từ bộ nhớ');
  // Sau F5 (chỉ còn sessionStorage): không số tiền.
  const reloaded = new snap.ScreenSnapshot('k', area, data.DASHBOARD_MONEY_FIELDS);
  assert.deepEqual(leaked(JSON.stringify(reloaded.read(owner))), []);
  // Khoá đủ năm thành phần: đổi bất kỳ thành phần nào ⇒ chủ khác.
  const others = [[8, 3, 'le-tan', '2026-12-16', '2026-12-16'], [7, 4, 'le-tan', '2026-12-16', '2026-12-16'], [7, 3, 'quan-ly', '2026-12-16', '2026-12-16'],
    [7, 3, 'le-tan', '2026-12-15', '2026-12-16'], [7, 3, 'le-tan', '2026-12-16', '2026-12-17']];
  for (const args of others) {
    const other = data.dashboardCacheOwner(...args);
    assert.notEqual(other, owner, args.join(','));
    assert.equal(first.read(other), null);
  }
});

const kpiInput = (over = {}) => {
  const d = over.dashboard === undefined ? data.normalizeDashboard(dto(over.dto)) : over.dashboard;
  return {
    dashboard: d, dashboardFailed: false, previous: d?.previous ?? null, revenue: d?.revenue ?? null, revenueFailed: false, loading: false,
    systemDate: d?.systemDate ?? null, showMoney: true, hasData: true, moneyUnit: 'đ', ...over.input,
  };
};
const cells = (over) => util.buildKpis(kpiInput(over), fmt);

test('ô chỉ số: có quyền tiền ⇒ Công suất · ADR · RevPAR · Tổng doanh thu; thiếu quyền ⇒ Công suất · Phòng trống đêm mai (không ô tiền nào)', () => {
  assert.deepEqual(cells().map((c) => c.id), ['occupancy', 'adr', 'revpar', 'revenue']);
  const denied = cells({ dto: { revenueAllowed: false }, input: { showMoney: false } });
  assert.deepEqual(denied.map((c) => c.id), ['occupancy', 'tomorrow']);
  assert.equal(denied[1].value, '12');
  assert.deepEqual(leaked(JSON.stringify(denied)), []);
  // ADR / RevPAR null khi được xem tiền ⇒ «—» (không tính được), ô vẫn có.
  const none = cells({ dto: { adr: null, revpar: null } });
  assert.deepEqual([none[1].value, none[2].value], ['—', '—']);
  // Đang nạp: đủ ô, mọi giá trị «—».
  assert.deepEqual(cells({ input: { loading: true } }).map((c) => c.value), ['—', '—', '—', '—']);
});

test('D2: mũi tên CHỈ khi Ngày xem VÀ ngày trước đều «Đã chốt»; chưa chốt ⇒ dòng «đã chốt: …»; trước ≤ 0 ⇒ «không so được»', () => {
  // Ngày xem tạm tính (mặc định), ngày trước đã chốt ⇒ không mũi tên, có dòng tham chiếu «Hôm qua».
  for (const c of cells()) {
    assert.equal(c.delta, null, c.id);
    assert.equal(c.prevRef?.key, 'operations-report.dashboard.kpi.prevRefYesterday', c.id);
  }
  // Ngày trước không phải liền trước ngày hệ thống ⇒ «Ngày liền trước dd/MM».
  assert.equal(cells({ input: { systemDate: '2026-12-20' } })[0].prevRef.key, 'operations-report.dashboard.kpi.prevRefDay');
  // Cả hai đã chốt ⇒ mũi tên: công suất theo ĐIỂM, tiền theo %.
  const closed = cells({ dto: { dataState: 0 } });
  assert.deepEqual(closed.map((c) => c.delta?.key.split('.').pop()), ['deltaUpPoints', 'deltaDownPercent', 'deltaUpPercent', 'deltaUpPercent']);
  assert.deepEqual(closed.map((c) => c.delta.params.value), ['10.0', '10.0', '20.0', '20.0']);
  assert.ok(closed.every((c) => c.prevRef === null));
  // Ngày trước CHƯA chốt ⇒ không mũi tên, không dòng tham chiếu.
  for (const c of cells({ dto: { dataState: 0, previous: { ...dto().previous, dataState: 1 } } })) {
    assert.equal(c.delta, null, c.id);
    assert.equal(c.prevRef, null, c.id);
  }
  // Số trước bằng 0 ⇒ «không so được» (tiền); khách sạn chưa có số ⇒ không so gì.
  assert.equal(cells({ dto: { dataState: 0, previous: { ...dto().previous, adr: 0 } } })[1].delta.dir, 'na');
  assert.ok(cells({ dto: { dataState: 0 }, input: { hasData: false } }).every((c) => c.delta === null && c.prevRef === null));
});

const attention = (over = {}, extra = {}) => util.buildAttention({
  dashboard: data.normalizeDashboard(dto(over)), dashboardFailed: false, attention: null, can: {}, fmt, systemDate: '2026-12-16', showMoney: true, ...extra,
});

test('«Cần chú ý» Gói A: sạch ⇒ KHÔNG tích xanh «đã kiểm hết», chỉ kể ba nguồn đã kiểm; nguồn Gói B không xuất hiện', () => {
  const clean = attention();
  assert.deepEqual(clean.items, []);
  assert.deepEqual([...clean.clear].sort(), ['declaration', 'roomCharge', 'tomorrow']);
  for (const hasData of [true, false]) {
    assert.deepEqual(util.attentionSummary(clean, false, hasData), { allClear: false, noData: false, partial: true }, `hasData=${hasData}`);
  }
  // Thiếu quyền tiền ⇒ hàng tiền phòng không được kể là đã kiểm.
  assert.deepEqual([...attention({ revenueAllowed: false }, { showMoney: false }).clear].sort(), ['declaration', 'tomorrow']);
  // Có việc ⇒ đúng hàng, đúng đích.
  const busy = attention({ overdueTotal: 5, overdueVietnam: 4, overdueForeign: 1, roomRevenueMissing: true, tomorrowRows: [{ roomTypeId: 1, roomTypeName: 'DLX', totalRooms: 5, heldRooms: 7, freeRooms: 0, overbooked: 2 }] },
    { can: { declaration: true, roomPlan: true, folio: false } });
  assert.deepEqual(busy.items.map((i) => [i.key, i.goto]), [['tomorrow', 'roomPlan'], ['roomCharge', null], ['declaration', 'declaration']]);
  assert.deepEqual(util.ATTENTION_ROUTES.declaration, ['declaration', 'overdue']);
  // Câu phạm vi có đủ chữ vi / en.
  for (const l of ['vi', 'en']) {
    const a = lang(l).attention;
    assert.ok(a.scopeClear.includes('{{list}}'), l);
    for (const k of clean.clear) assert.equal(typeof a.scope[k], 'string', `${l} scope.${k}`);
  }
});

test('«Cần chú ý» trên màn: tích xanh chỉ theo allClear; đủ nguồn = có bộ đếm Gói B (trang Gói A không truyền)', () => {
  const block = src('parts/ops-dash-attention.component.ts');
  assert.match(block, /@if \(phase\(\) === 'ready' && summary\(\)\.allClear\)/);
  assert.equal([...block.matchAll(/attention\.none'/g)].length, 1, 'một chỗ duy nhất');
  assert.match(block, /attentionSummary\(this\.result\(\), this\.attention\(\) !== null, this\.hasData\(\)\)/);
  assert.match(block, /summary\(\)\.partial \? 'info' : 'check_circle'/);
  assert.match(block, /attention\.\$\{partial \? 'scope' : 'group'\}/);
  assert.doesNotMatch(src('dashboard/operations-report-dashboard.component.html'), /\[attention\]=|lagDays/, 'Gói A không có bộ đếm / số ngày đóng chậm');
});

test('Gói B chưa có: không gọi GetOverview, khối đi-đến / tình trạng phòng chưa ai import; bản mẫu đã dọn', () => {
  for (const file of files()) {
    const t = code(readFileSync(file, 'utf8'));
    assert.doesNotMatch(t, /GetOverview|\boverview\s*\(/, file);
    assert.doesNotMatch(t, /from '[^']*ops-dash-(movement|room-mix)\.component'|<ops-dash-(movement|room-mix)\b(?![^>]*selector)/, file);
    assert.doesNotMatch(t, /features\/sample|\.\.\/sample\//, file);
  }
  const sample = join(APP, 'features', 'sample');
  assert.equal(existsSync(join(sample, 'operations-dashboard')), false, 'thư mục bản mẫu');
  assert.doesNotMatch(code(readFileSync(join(sample, 'sample.routes.ts'), 'utf8')), /operations-dashboard/, 'route bản mẫu');
  for (const l of ['vi', 'en']) assert.equal(lang(l).sample, undefined, `khoá sample ${l}`);
});

test('trang: tự ẩn khối tiền theo revenueAllowed của máy chủ; bản lưu qua quyền Doanh thu; bỏ kết quả lượt cũ; lỗi bỏ bản lưu', () => {
  const page = src('dashboard/operations-report-dashboard.component.ts');
  const html = src('dashboard/operations-report-dashboard.component.html');
  assert.match(page, /get showMoney\(\): boolean \{ return this\.dashboardData \? this\.dashboardData\.revenueAllowed : this\.canOpenRevenue; \}/);
  assert.match(page, /normalizeDashboard\(this\.savedStore\.read\(this\.cacheOwner\(applied\.date, this\.systemDate\)\), this\.canOpenRevenue\)/);
  assert.match(page, /dashboardCacheOwner\(this\.roleContext\.accountInfo\?\.id, this\.roleContext\.currentDepartment, this\.roleContext\.currentRoleCodePath, date, systemDate\)/);
  assert.equal([...page.matchAll(/if \(mustStop\(this\.destroyed, turn, this\.turn, gen, this\.generation\)\) return;/g)].length, 2, 'cả next lẫn error');
  assert.match(page, /error: \(\) => \{[\s\S]*?this\.report = null;[\s\S]*?this\.savedStore\.save\(this\.cacheOwner\([^)]*\), null\)/);
  assert.match(page, /resetOnContext\(\): void \{[\s\S]*?this\.reportSub\?\.unsubscribe\(\);[\s\S]*?this\.report = null;/);
  const snapshot = src('dashboard/operations-report-dashboard.snapshot.ts');
  assert.match(snapshot, /appSessionStorage, DASHBOARD_MONEY_FIELDS\)/);
  // Khối tiền.
  assert.match(html, /@if \(showMoney\) \{\s*<ops-dash-top-services /);
  assert.match(html, /<div \[class\.g-grid-2\]="showMoney">/);
  assert.match(html, /<ops-dash-trend [^>]*\[showMoney\]="showMoney"/);
  assert.match(html, /<ops-dash-tomorrow [^>]*\[showFree\]="showMoney"/);
  for (const tag of ['ops-dash-status-band', 'ops-dash-kpi-row', 'ops-dash-attention']) assert.match(html, new RegExp(`<${tag}\\b[\\s\\S]*?\\[showMoney\\]="showMoney"`), tag);
  assert.match(html, /\[canDetail\]="showMoney && canOpenRevenue"/);
  assert.match(html, /<ops-dash-top-services [^>]*\[phase\]="topServicesPhase"/);
  // Lỗi cả trang: không khối số nào.
  assert.match(html, /@else if \(failed\) \{\s*<g-error-state [^>]*\(retry\)="retry\(\)" \/>\s*\} @else \{/);
  assert.match(html, /<h1 class="g-sr-only">/);
  assert.doesNotMatch(html, /<g-header/);
});

test('14 đêm: trống / vượt theo TỪNG LOẠI do máy chủ gửi — A 10 phòng giữ 12 + B 10 phòng giữ 5 ⇒ còn 5 VÀ vượt 2, không bù thành «còn 3»', () => {
  const night = { date: '2026-12-17', totalRooms: 20, heldRooms: 17, freeRooms: 5, overbooked: 2 };
  assert.deepEqual(util.forwardStack([night]), { held: [15], free: [5], over: [2] });
  const chart = src('parts/ops-dash-forward.component.ts');
  assert.match(chart, /const stack = forwardStack\(list\);/);
  for (const part of ['held', 'free', 'over']) assert.match(chart, new RegExp(`data: stack\\.${part} \\}`), part);
  assert.doesNotMatch(chart, /totalRooms - n\.heldRooms|n\.heldRooms - n\.totalRooms|Math\.min\(n\.heldRooms/, 'không tính lại từ tổng');
});

/** Chạy ĐÚNG mã bốn hàm đổi ngày của trang trên một đối tượng giả (không dựng Angular). */
function pageFake(state) {
  const page = readFileSync(join(DIR, 'dashboard', 'operations-report-dashboard.component.ts'), 'utf8');
  const method = (name) => {
    const found = new RegExp(`^  (?:private )?${name}\\([^)]*\\): void \\{`, 'm').exec(page);
    assert.ok(found, `không thấy hàm ${name}`);
    let depth = 1;
    let end = found.index + found[0].length;
    for (; depth; end++) depth += page[end] === '{' ? 1 : page[end] === '}' ? -1 : 0;
    return page.slice(found.index, end);
  };
  const source = `return class { ${['changeDay', 'clearDay', 'resetDay', 'reload'].map(method).join('\n')} }`;
  const js = ts.transpileModule(`function make(shouldReloadDay: any) { ${source} }`, { compilerOptions: { target: ts.ScriptTarget.ES2022 } }).outputText;
  const Page = new Function(`${js}; return make;`)()(data.shouldReloadDay);
  const log = [];
  const fake = Object.assign(new Page(), {
    systemDate: '2026-12-16', filter: { date: '2026-12-16' }, applied: { date: '2026-12-16' }, viewBlockKey: null, reportLoading: false,
    reportSub: { unsubscribe: () => log.push('cancel') },
    setDay(_which, value) { this.filter = { date: value ? String(value).slice(0, 10) : null }; },
    resetFilter() { this.filter = { date: this.systemDate }; },
    view() { log.push(`view ${this.filter.date} loading=${this.reportLoading}`); this.applied = { ...this.filter }; },
    ...state,
  });
  return { fake, log };
}

test('đổi Ngày xem / Đặt lại ⇒ TỰ nạp lại, huỷ lượt đang bay; ngày không đổi / chưa thành ngày / bộ lọc sai ⇒ không nạp (R-15-10-6)', () => {
  const busy = 'operations-report.viewBlock.running';
  let { fake, log } = pageFake({ reportLoading: true, viewBlockKey: busy });
  fake.changeDay('2026-12-10 00:00:00');
  assert.deepEqual(log, ['cancel', 'view 2026-12-10 loading=false'], 'đang đọc ngày khác vẫn nạp');
  log.length = 0;
  fake.changeDay('2026-12-10 00:00:00');
  assert.deepEqual(log, [], 'ngày không đổi');
  fake.changeDay(null);
  assert.deepEqual(log, [], 'đang gõ dở / sai dạng');
  fake.resetDay();
  assert.deepEqual(log, ['cancel', 'view 2026-12-16 loading=false'], 'Đặt lại về ngày hệ thống');
  log.length = 0;
  fake.resetDay();
  fake.clearDay();
  assert.deepEqual(log, [], 'đang xem ngày hệ thống: đặt lại / để trống không nạp');

  ({ fake, log } = pageFake({ applied: { date: '2026-12-10' }, filter: { date: '2026-12-10' } }));
  fake.clearDay();
  assert.deepEqual(log, ['cancel', 'view null loading=false'], 'ô để trống = ngày hệ thống');

  for (const block of ['operations-report.viewBlock.filter', 'operations-report.viewBlock.loadingContext', 'operations-report.viewBlock.noSystemDate']) {
    ({ fake, log } = pageFake({ viewBlockKey: block }));
    fake.changeDay('2026-12-20 00:00:00');
    assert.deepEqual(log, [], `${block}: không nạp, không huỷ lượt đang bay`);
  }

  const html = src('dashboard/operations-report-dashboard.component.html');
  assert.match(html, /\(dateChange\)="changeDay\(\$event\)" \(cleared\)="clearDay\(\)" \(refresh\)="view\(\)" \(reset\)="resetDay\(\)"/);
  const filter = src('parts/ops-dash-filter.component.ts');
  assert.match(filter, /\(change\)="onCommit\(\$event\)"/);
  assert.match(filter, /value\?\.trim\(\) === ''\) this\.cleared\.emit\(\)/);
});

test('«Cần chú ý»: tiền phòng CHỈ được kiểm khi Ngày xem = ngày hệ thống và đã cấu hình ROOM_DAY', () => {
  const roomCharge = (over) => {
    const r = attention(over);
    return [r.items.some((i) => i.key === 'roomCharge'), r.clear.includes('roomCharge')];
  };
  assert.deepEqual(roomCharge({}), [false, true]);
  assert.deepEqual(roomCharge({ roomRevenueMissing: true }), [true, false]);
  assert.deepEqual(roomCharge({ date: '2026-12-10T00:00:00' }), [false, false], 'ngày cũ: không kể «Không có: thiếu tiền phòng»');
  assert.deepEqual(roomCharge({ date: '2026-12-10T00:00:00', roomRevenueMissing: true }), [false, false]);
  assert.deepEqual(roomCharge({ roomDayNotConfigured: true }), [false, false]);
});

test('dải trạng thái: chưa có số liệu KHÔNG giấu lý do và nhãn «Đã chốt»; chỉ thay «Tạm tính» của ngày hệ thống', () => {
  const view = (over, o = {}) => util.statusBandView(data.normalizeDashboard(dto(over)), { hasData: false, showMoney: true, lagDays: null, ...o }, fmt);
  assert.deepEqual(view({}), { noData: true, level: null, reasons: [] });
  const notBound = view({ roomDayNotConfigured: true });
  assert.deepEqual([notBound.noData, notBound.level, notBound.reasons.map((r) => r.key)], [true, 'warn', ['operations-report.roomDayNotConfigured']]);
  assert.deepEqual(view({ roomDayNotConfigured: true }, { showMoney: false }).reasons, []);
  assert.deepEqual(view({ dataState: 0, date: '2026-12-10T00:00:00' }), { noData: false, level: 'ok', reasons: [] });
  assert.deepEqual(view({ dataState: 2, date: '2026-12-10T00:00:00' }), { noData: false, level: 'warn', reasons: [] });
  assert.equal(view({ date: '2026-12-10T00:00:00' }).noData, false, 'ngày đã mở lại giữ «Tạm tính»');
  assert.equal(view({}, { hasData: true }).noData, false);
  // Ngày hệ thống chưa ghi tiền phòng: nêu lý do nhưng KHÔNG tô cam; ngày khác thì tô cam.
  const usual = view({ roomRevenueMissing: true });
  assert.deepEqual([usual.level, usual.reasons.length], [null, 1]);
  assert.equal(view({ roomRevenueMissing: true, date: '2026-12-10T00:00:00' }).level, 'warn');
  const band = src('parts/ops-dash-status-band.component.ts');
  assert.match(band, /this\.noData\(\) \? 'operations-report\.dashboard\.band\.noData' : this\.state\(\)\.key/);
  assert.match(band, /\.\.\.this\.reasons\(\)\.map\(/, 'lý do phải có trong chú giải của nhãn');
  assert.doesNotMatch(band, /g-status-band/, 'không còn dải chiếm cả hàng');
  assert.match(band, /statusBandView\(d, \{ hasData: this\.hasData\(\), showMoney: this\.showMoney\(\), lagDays: this\.lagDays\(\) \}, this\.fmt\(\)\)/);
  assert.doesNotMatch(band, /!this\.hasData\(\)/, 'không chặn lý do / mức màu theo hasData');
  // Câu «chưa có số liệu» không khẳng định nguồn Gói A không kiểm.
  assert.doesNotMatch(lang('vi').band.noDataNote, /khách đến|đến đi/);
  assert.doesNotMatch(lang('en').band.noDataNote, /arrival|departure/i);
});

test('bản đã lưu sau F5 (không tiền): hai khối vẽ tiền giữ pha chờ, biểu đồ 7 ngày không vẽ cột 0', () => {
  const store = new Map();
  const area = { getItem: (k) => store.get(k) ?? null, setItem: (k, v) => store.set(k, v) };
  new snap.ScreenSnapshot('k', area, data.DASHBOARD_MONEY_FIELDS).save('o', data.normalizeDashboard(dto()));
  const saved = data.normalizeDashboard(new snap.ScreenSnapshot('k', area, data.DASHBOARD_MONEY_FIELDS).read('o'), true);
  const full = data.normalizeDashboard(dto());
  for (const block of ['trend', 'topServices']) {
    assert.equal(data.moneyAwaited(saved, true, block), true, block);
    assert.equal(data.moneyAwaited(saved, false, block), false, `${block}: hết đang đọc`);
    assert.equal(data.moneyAwaited(full, true, block), false, `${block}: còn tiền trong bộ nhớ`);
    assert.equal(data.moneyAwaited(data.normalizeDashboard(dto({ revenueAllowed: false })), true, block), false, `${block}: không quyền`);
  }
  assert.match(src('dashboard/operations-report-dashboard.component.ts'), /get trendPhase\(\): DashPhase \{ return this\.moneyPhase\('trend'\); \}/);
  assert.match(src('dashboard/operations-report-dashboard.component.html'), /<ops-dash-trend [^>]*\[phase\]="trendPhase"/);
  assert.match(src('parts/ops-dash-trend.component.ts'), /value: d\.revenue \?\? null,/);
});

test('lũy kế của Ngày xem = ngày hệ thống ghi «tạm tính»; ngày cũ giữ câu thường', () => {
  const monthKeys = (over) => cells({ dto: over }).flatMap((c) => c.lines.map((l) => l.key.split('.').pop())).filter((k) => k.startsWith('month'));
  assert.deepEqual(monthKeys({}), ['monthLineProvisional', 'monthLineProvisional', 'monthLineProvisional', 'monthLineProvisional']);
  assert.deepEqual(monthKeys({ monthUntilPrevious: true }), ['monthLineProvisional', 'monthUntilPreviousLineProvisional', 'monthUntilPreviousLineProvisional', 'monthLineProvisional']);
  assert.deepEqual(monthKeys({ date: '2026-12-10T00:00:00' }), ['monthLine', 'monthLine', 'monthLine', 'monthLine']);
  for (const l of ['vi', 'en']) for (const k of ['monthLineProvisional', 'monthUntilPreviousLineProvisional']) assert.ok(lang(l)[k].includes('{{value}}'), `${l} ${k}`);
});

test('tab báo cáo: kiểu gạch chân (không viên thuốc) cho cả sáu báo cáo; hai màn có ô «Sổ» cách một nhịp', () => {
  const tabs = src('parts/operations-report-tabs.component.ts');
  assert.doesNotMatch(tabs, /variant=|g-mb-2/);
  assert.match(tabs, /<g-tabs headerOnly /);
  for (const f of ['ledger/operations-report-ledger', 'arrival/operations-report-arrival']) {
    assert.match(src(`${f}.component.html`), /<app-operations-report-tabs class="g-mb-3" \[page\]="page" \/>/, f);
  }
});
