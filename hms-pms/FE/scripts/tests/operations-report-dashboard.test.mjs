// =============================================================================
// operations-report-dashboard.test.mjs — canh «Dashboard quản lý khách sạn» (OperationsReport M9, Gói A + B — ui-design.md, decisions #21–#28):
//   (1) chuẩn hoá phản hồi: ngày ISO → yyyy-MM-dd; TIỀN theo `revenueAllowed` của máy chủ (R-15-10-29); phần GetOverview: thiếu thuộc tính = không quyền, KHÔNG đổi thành null (R-15-10-41);
//   (2) bản đã lưu («hiện ngay rồi cập nhật»): không ghi số tiền xuống trình duyệt, không lọt tiền sang phiên không có quyền, khoá đủ tài khoản + khách sạn + vai trò + ngày; bản lưu GetOverview qua quyền mở màn;
//   (3) ô chỉ số: 4 ô / 2 ô theo quyền tiền; mũi tên so ngày trước CHỈ khi hai ngày đều «Đã chốt» (D2);
//   (4) «Cần chú ý»: chưa có bộ đếm GetOverview thì KHÔNG tích xanh, KHÔNG kể nhóm chưa kiểm; GetOverview lỗi ⇒ một dòng + thử lại;
//   (5) hai lệnh đọc song song với pha nạp / lỗi riêng, bản mẫu đã dọn; (6) nối dây trang; (7) một trang không dải tab, liên kết theo quyền (vòng 7, decisions #39). Ô tiền: operations-report-money.test.mjs.
//   Giới hạn: hàm thuần chạy thật; phần nối dây đọc chuỗi (KHÔNG dựng component / xem trình duyệt). Đột biến thử trên BẢN SAO: `OPERATIONS_REPORT_FE_DIR` (thư mục module FE bản sao).
//   Chạy: `node --test scripts/tests/operations-report-dashboard.test.mjs` hoặc `npm run check:unit`.
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { existsSync, readdirSync, statSync } from 'node:fs';
import { readFileSync } from './_component-source.mjs';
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
let ops;
const cleanups = [];

before(async () => {
  const a = await loadTs(join(DIR, 'parts', 'operations-dashboard-data.util.ts'));
  const b = await loadTs(join(DIR, 'parts', 'operations-dashboard.util.ts'));
  const c = await loadTs(join(APP, 'features', 'shared', 'screen-snapshot.util.ts'));
  const d = await loadTs(join(DIR, 'operations-report.util.ts'));
  data = a.mod;
  util = b.mod;
  snap = c.mod;
  ops = d.mod;
  cleanups.push(a.cleanup, b.cleanup, c.cleanup, d.cleanup);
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

test('«Cần chú ý» khi CHƯA có bộ đếm GetOverview: sạch ⇒ KHÔNG tích xanh «đã kiểm hết», chỉ kể ba nguồn GetDashboard; nguồn Gói B không xuất hiện', () => {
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
  assert.deepEqual(busy.items.map((i) => [i.key, i.goto]), [['tomorrow', 'overbooked'], ['roomCharge', null], ['declaration', 'declaration']]);
  assert.deepEqual(util.ATTENTION_ROUTES.declaration, ['declaration', 'overdue']);
  // Câu sạch và dòng lỗi có đủ chữ vi / en.
  for (const l of ['vi', 'en']) {
    const a = lang(l).attention;
    assert.ok(a.clear.includes('{{list}}'), l);
    assert.equal(typeof a.restFailed, 'string', `${l} restFailed`);
    for (const k of ['tomorrow', 'declaration', 'roomCharge', 'unassigned', 'overdueStay', 'urgentClean', 'nightAudit', 'shift', 'hold', 'stock', 'complaint']) {
      assert.equal(typeof a.group[k], 'string', `${l} group.${k}`);
    }
  }
});

/** Bộ đếm GetOverview của một khách sạn không có việc gì (đủ mọi quyền). */
const quiet = (over = {}) => ({
  unassignedArrivals: 0, overdueStays: 0, urgentCleanRooms: 0, nightAuditLagDays: 1, openShifts: 0, pendingCloseRequests: 0, overdueHolds: 0,
  openComplaints: 0, highComplaints: 0, stockBelowMinimum: 0, stockNegative: 0, ...over,
});

test('«Cần chú ý» khi đủ nguồn: sạch ⇒ tích xanh; thiếu THUỘC TÍNH (không quyền) ⇒ nhóm đó không thành hàng việc cũng không được kể là đã kiểm', () => {
  const all = attention({}, { attention: quiet(), can: { roomPlan: true } });
  assert.deepEqual(all.items, []);
  assert.equal(all.clear.length, 11, all.clear.join(','));
  assert.deepEqual(util.attentionSummary(all, true, true), { allClear: true, noData: false, partial: false });
  assert.deepEqual(util.attentionSummary(all, true, false), { allClear: false, noData: true, partial: false }, 'khách sạn chưa có số liệu: không tích xanh');
  // Phản hồi của vai trò không có quyền nguồn nào ngoài Báo cáo vận hành.
  const bare = attention({}, { attention: { unassignedArrivals: 0, overdueStays: 0, stockBelowMinimum: 0, stockNegative: 0 } });
  assert.deepEqual(bare.items, []);
  assert.deepEqual([...bare.clear].sort(), ['declaration', 'overdueStay', 'roomCharge', 'stock', 'tomorrow', 'unassigned']);
});

test('«Cần chú ý» từ bộ đếm: đúng hàng, đúng đích; đóng ngày chậm từ 2 ngày; ca đang mở chỉ là thông tin', () => {
  const can = { roomPlan: true, nightAudit: true, shift: true, reservation: true, complaint: true, stock: true, declaration: true, folio: true };
  const busy = attention({}, { can, attention: quiet({ unassignedArrivals: 2, overdueStays: 1, urgentCleanRooms: 3, nightAuditLagDays: 3, openShifts: 2, overdueHolds: 4, openComplaints: 5, highComplaints: 1, stockNegative: 1, stockBelowMinimum: 2 }) });
  assert.deepEqual(busy.items.map((i) => [i.key, i.goto]), [
    ['unassigned', 'arrivalUnassigned'], ['overdueStay', 'overdueStay'], ['urgentClean', 'roomPlan'], ['nightAudit', 'nightAudit'], ['hold', 'hold'], ['stock', 'stock'], ['complaint', 'complaintHigh'], ['shift', null],
  ]);
  assert.equal(busy.items.find((i) => i.key === 'shift').infoOnly, true);
  assert.equal(busy.items.find((i) => i.key === 'nightAudit').detailKey, 'operations-report.dashboard.attention.nightAuditLateOpen');
  // Trễ 1 ngày là bình thường (0h → giờ đóng ngày); không quyền màn đích ⇒ không «Đi tới».
  assert.equal(attention({}, { can, attention: quiet() }).items.length, 0);
  assert.deepEqual(attention({}, { can: {}, attention: quiet({ nightAuditLagDays: 2, unassignedArrivals: 1 }) }).items.map((i) => [i.key, i.goto]), [['unassigned', null], ['nightAudit', null]]);
});

test('GetOverview: ngày về yyyy-MM-dd; thiếu thuộc tính giữ NGUYÊN là thiếu (không thành null); bản đã lưu qua quyền mở màn đang có', () => {
  const overview = {
    dataAt: '2026-12-16T10:00:00', systemDate: '2026-12-16T00:00:00', date: '2026-12-10T00:00:00',
    movement: { dueIn: { expected: 3, done: 1, pending: 2, noShow: 0 }, dueOut: { expected: 2, done: 0, pending: 2, noShow: 0 } },
    roomMix: { total: 10, occupied: 4, dueOut: 1, reserved: 2, vacant: 3, outOfOrder: 0, dirty: 1, cleaning: 0 },
    attention: quiet({ urgentCleanRooms: 2, openShifts: 1, openComplaints: 1 }),
  };
  const out = data.normalizeOverview(overview);
  assert.deepEqual([out.date, out.systemDate], ['2026-12-10', '2026-12-16']);
  assert.equal(overview.date, '2026-12-10T00:00:00', 'đầu vào giữ nguyên');
  assert.equal(data.normalizeOverview(null), null);
  // Phản hồi thiếu nguồn (đường mã hoá của lõi bỏ trường null) ⇒ không thuộc tính nào được «bù».
  const bare = data.normalizeOverview({ ...overview, roomMix: undefined, attention: { unassignedArrivals: 1, overdueStays: 0, stockBelowMinimum: 0, stockNegative: 0 } });
  assert.deepEqual(Object.keys(bare.attention).sort(), ['overdueStays', 'stockBelowMinimum', 'stockNegative', 'unassignedArrivals']);
  assert.equal(bare.roomMix ?? null, null);
  // Bản đã lưu đọc lại cho vai trò không còn quyền: nguồn đó bị bỏ hẳn, bản lưu gốc không đổi.
  const none = { revenue: false, declaration: false, nightAudit: false, shift: false, reservation: false, complaint: false, roomPlan: false, stock: false, folio: false };
  const cut = data.normalizeOverview(out, none);
  assert.equal('roomMix' in cut, false);
  assert.deepEqual(Object.keys(cut.attention).sort(), ['overdueStays', 'stockBelowMinimum', 'stockNegative', 'unassignedArrivals']);
  assert.ok(out.roomMix && out.attention.openShifts === 1, 'không sửa đầu vào');
  const kept = data.normalizeOverview(out, { ...none, roomPlan: true, nightAudit: true, shift: true, reservation: true, complaint: true });
  assert.deepEqual(kept.attention, out.attention);
  assert.deepEqual(kept.roomMix, out.roomMix);
});

/** Trích NGUYÊN VĂN một phương thức / getter của component theo tên (đếm ngoặc nhọn). */
function memberSource(source, name) {
  const found = new RegExp(`^  (?:(?:private|protected|override) )*(?:get )?${name}\\([^)]*\\)(?::[^{\\n]+)? \\{`, 'm').exec(source);
  assert.ok(found, `không thấy ${name}`);
  let depth = 1;
  let end = found.index + found[0].length;
  for (; depth; end++) depth += source[end] === '{' ? 1 : source[end] === '}' ? -1 : 0;
  return source.slice(found.index, end);
}

/** Cờ khung xương giả: `visible` do test bật / tắt (đã hiện thì `stop` chưa tắt ngay — giữ đủ thời gian tối thiểu như LoadGate thật). */
const fakeGate = () => ({ busy: false, visible: false, get pending() { return this.busy || this.visible; }, get shown() { return this.visible; }, start() { this.busy = true; }, stop() { this.busy = false; } });

const EVERY = { revenue: true, declaration: true, nightAudit: true, shift: true, reservation: true, complaint: true, roomPlan: true, stock: true, folio: true };

/** Kho bản lưu (MỘT bản gần nhất — như dịch vụ gốc của app): hai trang dùng chung một kho = rời màn rồi mở lại. */
function overviewSnapshot() {
  const store = new Map();
  return new snap.ScreenSnapshot('o', { getItem: (k) => store.get(k) ?? null, setItem: (k, v) => store.set(k, v) });
}

/** Trang giả chạy ĐÚNG mã phần GetOverview của component (không dựng Angular). */
function overviewPage(snapshot = overviewSnapshot()) {
  const source = readFileSync(join(DIR, 'dashboard', 'operations-report-dashboard.component.ts'), 'utf8');
  const members = ['loadOverview', 'retryOverview', 'finishOverview', 'resetOnContext', 'cacheOwner', 'overviewData', 'overviewPhase', 'movementData', 'movementPhase', 'attentionFresh', 'showRoomMix'];
  const js = ts.transpileModule(`function make(mustStop: any, normalizeOverview: any, buildQuery: any, dashboardCacheOwner: any, NO_PERMISSIONS: any) { return class { ${members.map((n) => memberSource(source, n)).join('\n')} }; }`,
    { compilerOptions: { target: ts.ScriptTarget.ES2022 } }).outputText;
  const Page = new Function(`${js}; return make;`)()(ops.mustStop, data.normalizeOverview, ops.buildQuery, data.dashboardCacheOwner, {});
  const calls = [];
  const page = Object.assign(new Page(), {
    destroyed: false, turn: 1, generation: 1, systemDate: '2026-12-16', applied: { date: '2026-12-16' }, reportLoading: false, defaultPageSize: 20, can: EVERY,
    overview: null, overviewFailed: false, overviewFresh: false, overviewFor: null, overviewPainted: false, overviewGate: fakeGate(), gate: fakeGate(), cdr: { markForCheck() {} },
    permissions: () => EVERY, roleContext: { accountInfo: { id: 7 }, currentDepartment: 3, currentRoleCodePath: 'quan-ly' },
    service: { overview: () => ({ subscribe: (observer) => { const call = { observer, cancelled: false }; calls.push(call); return { unsubscribe: () => { call.cancelled = true; } }; } }) },
    responseAdapter: { mutation: (r) => ({ ok: r.status, message: r.message }), payload: (r) => r.data },
    overviewStore: snapshot, overviewLoading: true, moneyLoads: 0, loadMoney() { this.moneyLoads += 1; }, moneyLoader: { clear() {} },
  });
  const load = () => { page.loadOverview(page.applied); return calls.at(-1); };
  const saved = () => page.overviewStore.read(page.cacheOwner(page.applied.date, page.systemDate));
  return { page, calls, load, saved };
}

/** Phản hồi GetOverview thành công của Ngày xem `date`. */
const answer = (date = '2026-12-16', over = {}) => ({
  status: true,
  data: {
    dataAt: '2026-12-16T10:00:00', systemDate: '2026-12-16T00:00:00', date: `${date}T00:00:00`,
    movement: { dueIn: { expected: 3, done: 1, pending: 2, noShow: 0 }, dueOut: { expected: 2, done: 0, pending: 2, noShow: 0 } },
    roomMix: { total: 10, occupied: 4, dueOut: 1, reserved: 2, vacant: 3, outOfOrder: 0, dirty: 1, cleaning: 0 }, attention: quiet(), ...over,
  },
});

test('GetOverview lỗi (máy chủ trả không thành công HOẶC lỗi mạng): pha error, không số cũ, bản lưu bị bỏ, không tính là «đã về»', () => {
  for (const [name, fail] of [['status=false', (c) => c.observer.next({ status: false, message: 'x' })], ['lỗi mạng', (c) => c.observer.error(new Error('net'))]]) {
    const { page, load, saved } = overviewPage();
    load().observer.next(answer());
    assert.deepEqual([page.overviewPhase, page.movementPhase, page.attentionFresh, saved()?.date], ['ready', 'ready', true, '2026-12-16'], `${name}: trước khi lỗi`);
    fail(load());
    assert.deepEqual([page.overviewPhase, page.movementPhase, page.overviewData, page.movementData, page.attentionFresh, saved()], ['error', 'error', null, null, false, null], name);
  }
});

test('nạp lại trên số cũ (Làm mới, mở lại màn từ bản lưu): số cũ VẪN vẽ nhưng chưa «đã về» tới khi lượt này trả lời', () => {
  const shared = overviewSnapshot();
  const { page, load } = overviewPage(shared);
  load().observer.next(answer());
  const again = load();
  assert.deepEqual([page.overviewPhase, page.movementPhase, !!page.overviewData.attention, page.attentionFresh], ['ready', 'ready', true, false], 'Làm mới');
  again.observer.next(answer());
  assert.equal(page.attentionFresh, true);
  const reopened = overviewPage(shared);
  const call = reopened.load();
  assert.deepEqual([reopened.page.overviewPhase, reopened.page.movementData?.date, reopened.page.attentionFresh], ['ready', '2026-12-16', false], 'mở lại: vẽ bản lưu');
  call.observer.next(answer());
  assert.equal(reopened.page.attentionFresh, true);
  // GetDashboard của lượt đang áp còn đang đọc ⇒ hàng của nó còn cũ ⇒ cũng chưa khẳng định sạch.
  reopened.page.reportLoading = true;
  assert.equal(reopened.page.attentionFresh, false);
});

test('đổi Ngày xem: «Khách đến và đi» không giữ số của ngày khác (chờ, hoặc bản lưu đúng ngày); tình trạng phòng và bộ đếm giữ số cũ', () => {
  const shared = overviewSnapshot();
  const { page, load } = overviewPage(shared);
  load().observer.next(answer());
  page.applied = { date: '2026-12-13' };
  const call = load();
  assert.deepEqual([page.movementData, page.movementPhase, page.overviewPhase, page.attentionFresh], [null, 'pending', 'ready', false]);
  page.overviewGate.visible = true;
  assert.equal(page.movementPhase, 'loading');
  page.overviewGate.visible = false;
  call.observer.next(answer('2026-12-13'));
  assert.deepEqual([page.movementData.date, page.movementPhase], ['2026-12-13', 'ready']);
  // Kho đang giữ bản của ngày sắp xem (số trong bộ nhớ là ngày khác) ⇒ vẽ ngay số của ĐÚNG ngày đó.
  shared.save(page.cacheOwner('2026-12-16', page.systemDate), data.normalizeOverview(answer().data));
  page.applied = { date: '2026-12-16' };
  load();
  assert.deepEqual([page.movementData?.date, page.movementPhase, page.attentionFresh], ['2026-12-16', 'ready', false]);
  // Ô ngày để trống = ngày hệ thống: đang giữ ngày khác ⇒ chờ; phản hồi về ⇒ vẽ.
  page.applied = { date: '2026-12-13' };
  load().observer.next(answer('2026-12-13'));
  page.applied = { date: null };
  const blank = load();
  assert.deepEqual([page.movementData, page.movementPhase], [null, 'pending']);
  blank.observer.next(answer());
  assert.deepEqual([page.movementData.date, page.movementPhase], ['2026-12-16', 'ready']);
});

test('lượt đầu: khung xương đã hiện thì giữ đủ thời gian tối thiểu (chưa vẽ số, chưa «đã về»); «Thử lại» xoá cờ lỗi và chỉ gọi khi đã có bộ lọc áp', () => {
  const { page, calls, load } = overviewPage();
  const first = load();
  assert.equal(page.overviewPhase, 'pending');
  page.overviewGate.visible = true;
  assert.equal(page.overviewPhase, 'loading');
  first.observer.next(answer());
  assert.deepEqual([page.overviewData, page.overviewPhase, page.movementPhase, page.attentionFresh], [null, 'loading', 'loading', false]);
  page.overviewGate.visible = false;
  assert.deepEqual([page.overviewPhase, page.movementPhase, page.attentionFresh], ['ready', 'ready', true]);

  load().observer.error(new Error('net'));
  page.retryOverview();
  assert.equal(calls.length, 3);
  assert.deepEqual([page.overviewPhase, page.movementPhase], ['pending', 'pending'], 'cờ lỗi đã xoá');
  calls.at(-1).observer.next(answer('2026-12-16', { roomMix: undefined }));
  assert.deepEqual([page.overviewPhase, page.showRoomMix], ['ready', false], 'máy chủ không gửi roomMix = không quyền');
  page.applied = null;
  page.retryOverview();
  assert.equal(calls.length, 3);
});

test('lượt cũ bị huỷ / bỏ; đổi khách sạn xoá sạch phần GetOverview', () => {
  const { page, load } = overviewPage();
  const first = load();
  const second = load();
  assert.equal(first.cancelled, true);
  page.generation++;
  second.observer.next(answer());
  assert.deepEqual([page.overview, page.overviewFresh], [null, false], 'phản hồi của lượt cũ bị bỏ');
  load().observer.next(answer());
  page.resetOnContext();
  assert.deepEqual([page.overview, page.overviewData, page.movementData, page.overviewFresh, page.attentionFresh], [null, null, null, false, false]);
});

/** Khối «Cần chú ý» chạy ĐÚNG thân lớp của component: `input` / `computed` / `inject` giả, giá trị input do test gán. */
function attentionBlock(inputs) {
  const source = readFileSync(join(DIR, 'parts', 'ops-dash-attention-list.component.ts'), 'utf8');
  const body = source.slice(source.indexOf('export class OpsDashAttentionListComponent')).replace('export class', 'return class');
  const js = ts.transpileModule(`function make(input: any, output: any, computed: any, inject: any, TranslateService: any, injectDashFmt: any, buildAttention: any, attentionSummary: any, A: any) { ${body} }`,
    { compilerOptions: { target: ts.ScriptTarget.ES2022 } }).outputText;
  const input = (fallback) => () => fallback;
  input.required = () => () => undefined;
  const translate = { instant: (key, params) => (params ? `${key}|${params.list}` : key) };
  const Block = new Function(`${js}; return make;`)()(input, () => ({ emit() {} }), (fn) => fn, () => translate, class {}, () => () => fmt, util.buildAttention, util.attentionSummary, 'operations-report.dashboard.attention');
  return Object.assign(new Block(), Object.fromEntries(Object.entries(inputs).map(([k, v]) => [k, () => v])));
}

test('khối «Cần chú ý»: bộ đếm đủ và bằng 0 nhưng lượt đang áp CHƯA về ⇒ không tích xanh, không «Không có việc ở»; hàng cũ vẫn giữ', () => {
  const base = () => ({ dashboard: data.normalizeDashboard(dto()), attention: quiet(), can: EVERY, phase: 'ready', hasData: true, showMoney: true, systemDate: '2026-12-16' });
  const stale = attentionBlock({ ...base(), fresh: false });
  assert.deepEqual([stale.summary().allClear, stale.summary().noData, stale.summary().partial, stale.clearText()], [false, false, true, '']);
  const unset = attentionBlock(base());
  assert.equal(unset.summary().partial, true, 'không được nói gì khi trang không truyền fresh');
  const done = attentionBlock({ ...base(), fresh: true });
  assert.equal(done.summary().allClear, true);
  assert.match(done.clearText(), /attention\.clear\|.*group\.unassigned/);
  const rows = attentionBlock({ ...base(), attention: quiet({ overdueStays: 2 }), fresh: false });
  assert.deepEqual([rows.result().items.map((i) => i.key), rows.clearText()], [['overdueStay'], '']);
  assert.equal(attentionBlock({ ...base(), attention: null, fresh: true }).summary().partial, true, 'chưa có bộ đếm');
});

test('«Cần chú ý» trên màn: tích xanh chỉ theo allClear; chưa có bộ đếm ⇒ không câu sạch nào; GetOverview đang nạp = khung chờ, lỗi = MỘT dòng + thử lại', () => {
  const block = src('parts/ops-dash-attention-list.component.ts');
  assert.match(block, /@if \(phase\(\) === 'ready' && summary\(\)\.allClear\)/);
  assert.equal([...block.matchAll(/attention\.none'/g)].length, 1, 'một chỗ duy nhất');
  assert.match(block, /if \(this\.summary\(\)\.partial\) return '';/);
  assert.match(block, /@if \(phase\(\) === 'ready' && \(rows\(\)\.length \|\| overviewPhase\(\) === 'error'\)\)/);
  assert.match(block, /@if \(overviewPhase\(\) === 'error'\) \{[\s\S]*?\(click\)="retryOverview\.emit\(\)"[\s\S]*?attention\.restFailed/);
  assert.equal([...block.matchAll(/attention\.restFailed/g)].length, 1, 'một dòng, không lỗi từng nguồn');
  assert.match(block, /@if \(phase\(\) === 'ready' && overviewPhase\(\) === 'loading'\) \{ <g-skeleton \[rows\]="2" \/> \}/);
  const html = src('dashboard/operations-report-dashboard.component.html');
  assert.match(html, /<ops-dash-attention-list [^>]*\[dashboard\]="dashboardData" \[dashboardFailed\]="failed" \[attention\]="overviewData\?\.attention \?\? null" \[overviewPhase\]="overviewPhase"/);
  assert.match(html, /\(retry\)="retry\(\)" \(retryOverview\)="retryOverview\(\)"/);
  assert.match(html, /<ops-dash-attention-list [^>]*\[fresh\]="attentionFresh"/);
  assert.match(html, /\[lagDays\]="overviewData\?\.attention\?\.nightAuditLagDays \?\? null"/);
});

test('Gói B: GetOverview nạp song song với GetDashboard, pha / lỗi riêng, bản lưu riêng; hai khối đến-đi và tình trạng phòng được vẽ; bản mẫu đã dọn', () => {
  for (const file of files()) assert.doesNotMatch(code(readFileSync(file, 'utf8')), /features\/sample|\.\.\/sample\//, file);
  assert.match(src('operations-report.service.ts'), /overview\([^)]*\)[^{]*\{[\s\S]*?\/GetOverview/);
  const page = src('dashboard/operations-report-dashboard.component.ts');
  assert.match(page, /onView\(\): void \{[\s\S]*?this\.loadDashboard\(applied\);\s*this\.loadOverview\(applied\);/);
  assert.match(page, /private loadOverview\(applied: OperationsReportFilter\): void \{\s*this\.overviewSub\?\.unsubscribe\(\);/);
  assert.match(page, /normalizeOverview\(this\.overviewStore\.read\(this\.cacheOwner\(applied\.date, this\.systemDate\)\), this\.permissions\(\)\)/);
  assert.match(page, /retryOverview\(\): void \{\s*if \(this\.applied\) this\.loadOverview\(this\.applied\);/);
  assert.match(page, /override retry\(\): void \{[\s\S]*?this\.loadDashboard\(this\.applied\);/);
  assert.doesNotMatch(/override retry\(\): void \{[\s\S]*?\n  \}/.exec(page)[0], /loadOverview/, '«Thử lại» của khối Dashboard chỉ đọc lại GetDashboard');
  // GetOverview lỗi: bỏ số và bản lưu, KHÔNG đụng lỗi của GetDashboard.
  const load = /private loadOverview\([\s\S]*?\n  \}/.exec(page)[0];
  assert.match(load, /error: \(\) => \{[\s\S]*?this\.overview = null;\s*this\.overviewFailed = true;\s*this\.overviewStore\.save\([^;]*, null\);/);
  assert.doesNotMatch(load, /failedMessage|this\.report\b/);
  assert.match(page, /resetOnContext\(\): void \{[\s\S]*?this\.overviewSub\?\.unsubscribe\(\);\s*this\.overview = null;/);
  assert.match(src('dashboard/operations-report-overview.snapshot.ts'), /super\('snapshot\.operations-report-overview', appSessionStorage\)/);
  const html = src('dashboard/operations-report-dashboard.component.html');
  assert.match(html, /<ops-dash-today-tiles \[movement\]="movementData\?\.movement \?\? null"[^>]*\[movementPhase\]="movementPhase" \[phase\]="overviewPhase"[^>]*\(retry\)="retryOverview\(\)"/);
  assert.match(html, /@if \(showRoomMix\) \{\s*<ops-dash-room-tiles [^>]*\[link\]="links\.attention\.roomPlan \?\? null"[^>]*\(retry\)="retryOverview\(\)"/);
  assert.match(html, /\[class\.opsc__cards--tall\]="!showMoney \|\| !showRoomMix"/, 'thiếu một thẻ ⇒ «Cần chú ý» lấp chỗ');
  assert.match(page, /get showRoomMix\(\): boolean \{ return this\.overviewData \? !!this\.overviewData\.roomMix : this\.can\.roomPlan; \}/);
  const sample = join(APP, 'features', 'sample');
  assert.equal(existsSync(join(sample, 'operations-dashboard')), false, 'thư mục bản mẫu');
  assert.equal(existsSync(join(sample, 'operations-dashboard-compact')), false, 'thư mục bản mẫu vòng 7');
  assert.doesNotMatch(code(readFileSync(join(sample, 'sample.routes.ts'), 'utf8')), /operations-dashboard/, 'route bản mẫu');
  for (const l of ['vi', 'en']) assert.equal(lang(l).sample, undefined, `khoá sample ${l}`);
});

test('trang: tự ẩn khối tiền theo revenueAllowed của máy chủ; bản lưu qua quyền Doanh thu; bỏ kết quả lượt cũ; lỗi bỏ bản lưu', () => {
  const page = src('dashboard/operations-report-dashboard.component.ts');
  const html = src('dashboard/operations-report-dashboard.component.html');
  assert.match(page, /get showMoney\(\): boolean \{ return this\.dashboardData \? this\.dashboardData\.revenueAllowed : this\.canOpenRevenue; \}/);
  assert.match(page, /normalizeDashboard\(this\.savedStore\.read\(this\.cacheOwner\(applied\.date, this\.systemDate\)\), this\.canOpenRevenue\)/);
  assert.match(page, /dashboardCacheOwner\(this\.roleContext\.accountInfo\?\.id, this\.roleContext\.currentDepartment, this\.roleContext\.currentRoleCodePath, date, systemDate\)/);
  assert.equal([...page.matchAll(/if \(mustStop\(this\.destroyed, turn, this\.turn, gen, this\.generation\)\) return;/g)].length, 4, 'cả next lẫn error của HAI lệnh đọc');
  assert.match(page, /error: \(\) => \{[\s\S]*?this\.report = null;[\s\S]*?this\.savedStore\.save\(this\.cacheOwner\([^)]*\), null\)/);
  assert.match(page, /resetOnContext\(\): void \{[\s\S]*?this\.reportSub\?\.unsubscribe\(\);[\s\S]*?this\.report = null;/);
  const snapshot = src('dashboard/operations-report-dashboard.snapshot.ts');
  assert.match(snapshot, /appSessionStorage, DASHBOARD_MONEY_FIELDS\)/);
  // Khối tiền.
  assert.match(html, /@if \(showMoney\) \{\s*<ops-dash-top-services /);
  assert.match(html, /@if \(showMoney\) \{\s*<ops-dash-money-tiles /);
  assert.match(html, /<ops-dash-trend [^>]*\[showMoney\]="showMoney"/);
  assert.match(html, /<ops-dash-tomorrow-list [^>]*\[showFree\]="showMoney"/);
  for (const tag of ['ops-dash-status-band', 'ops-dash-kpi-tiles', 'ops-dash-attention-list']) assert.match(html, new RegExp(`<${tag}\\b[\\s\\S]*?\\[showMoney\\]="showMoney"`), tag);
  assert.match(html, /<ops-dash-top-services [^>]*\[phase\]="topServicesPhase"/);
  // GetDashboard lỗi: KHÔNG lỗi cả trang — khối lấy số của nó báo lỗi (không số nào), khối GetOverview vẫn vẽ; chỉ lỗi ngữ cảnh mới lỗi cả trang (R-15-10-20, 42).
  assert.doesNotMatch(html, /@else if \(failed\)/);
  assert.equal([...html.matchAll(/<g-error-state\b/g)].length, 1, 'chỉ còn lỗi ngữ cảnh');
  assert.match(page, /get blockPhase\(\): DashPhase \{ return this\.failed \? 'error' :/);
  assert.match(html, /<ops-dash-kpi-tiles [^>]*\[dashboardFailed\]="failed"/);
  assert.match(html, /<ops-dash-forward [^>]*\[phase\]="blockPhase" \(retry\)="retry\(\)"/);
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

test('tháng khách sạn bắt đầu hoạt động (R-15-10-48): ba ô tỷ lệ ghi «Lũy kế từ <ngày>», Tổng doanh thu vẫn «Lũy kế tháng»; các tháng khác không đổi chữ', () => {
  const month = (over) => cells({ dto: over }).map((c) => c.lines.filter((l) => /\.month/.test(l.key)).map((l) => [l.key.split('.').pop(), l.params.from ?? '', l.params.to ?? '', l.params.value]));
  const old = { date: '2026-12-15T00:00:00', monthFrom: '2026-12-10T00:00:00' };
  assert.deepEqual(month(old).map((r) => r[0].slice(0, 2)), [['monthFromLine', '10/12'], ['monthFromLine', '10/12'], ['monthFromLine', '10/12'], ['monthLine', '']]);
  assert.deepEqual(month(old).map((r) => r[0][3]).slice(0, 2), ['50.0%', '800000 đ'], 'số vẫn là số máy chủ trả');
  assert.deepEqual(month({ monthFrom: '2026-12-10T00:00:00', monthUntilPrevious: true }).map((r) => r[0].slice(0, 3)),
    [['monthFromLineProvisional', '10/12', '15/12'], ['monthRangeLineProvisional', '10/12', '15/12'], ['monthRangeLineProvisional', '10/12', '15/12'], ['monthLineProvisional', '', '']]);
  // Từ ngày 1, hoặc máy chủ / bản lưu chưa có trường ⇒ chữ cũ.
  for (const monthFrom of ['2026-12-01T00:00:00', undefined, null]) assert.deepEqual(month({ date: '2026-12-15T00:00:00', monthFrom }).map((r) => r[0][0]), ['monthLine', 'monthLine', 'monthLine', 'monthLine'], String(monthFrom));
  // Ngày xem trước ngày bắt đầu: máy chủ không trả lũy kế ⇒ không có dòng lũy kế ở ba ô.
  assert.deepEqual(month({ date: '2026-12-05T00:00:00', monthFrom: '2026-12-10T00:00:00', monthOccupancyPercent: null, monthAdr: null, monthRevpar: null }).map((r) => r.length), [0, 0, 0, 1]);
  for (const l of ['vi', 'en']) for (const [k, need] of Object.entries({ monthFromLine: ['from'], monthFromLineProvisional: ['from'], monthRangeLine: ['from', 'to'], monthRangeLineProvisional: ['from', 'to'] })) {
    for (const p of [...need, 'value']) assert.ok(lang(l)[k].includes(`{{${p}}}`), `${l} ${k} ${p}`);
    assert.match(lang(l)[k], /: \{\{value\}\}$/, 'ngày và số không dính nhau');
  }
});

const NONE = Object.fromEntries(Object.keys(EVERY).map((k) => [k, false]));
const url = (link) => link && [link.commands.join('/'), link.query ? new URLSearchParams(link.query).toString() : ''].join('?');

test('liên kết: mỗi ô mở đúng màn, báo cáo nhận Ngày xem; «Cần chú ý» không mang ngày; không có quyền ⇒ không có liên kết', () => {
  const l = util.buildDashLinks('quan-ly', '2026-12-16', EVERY);
  assert.deepEqual(Object.fromEntries(Object.entries(l.kpi).map(([k, v]) => [k, url(v)])), {
    occupancy: '/manage/quan-ly/revenue-report?date=2026-12-16', adr: '/manage/quan-ly/revenue-report/adr?date=2026-12-16',
    revpar: '/manage/quan-ly/revenue-report/revpar?date=2026-12-16', revenue: '/manage/quan-ly/revenue-report/service-revenue?date=2026-12-16',
  });
  assert.deepEqual(Object.fromEntries(Object.entries(l.money).map(([k, v]) => [k, url(v)])), {
    payments: '/manage/quan-ly/guest-report/payments?date=2026-12-16', guestLedger: '/manage/quan-ly/operations-report/ledger?book=guest&date=2026-12-16',
    cityLedger: '/manage/quan-ly/operations-report/ledger?book=city&date=2026-12-16', control: '/manage/quan-ly/operations-report/internal-control?date=2026-12-16',
  });
  assert.equal(url(l.arrival), '/manage/quan-ly/operations-report/arrival-departure?date=2026-12-16');
  assert.deepEqual(Object.keys(l.attention).sort(), Object.keys(util.ATTENTION_ROUTES).sort());
  assert.equal(url(l.attention.complaintHigh), '/manage/quan-ly/complaint?severity=2');
  // A-238 / K4-16: mỗi đích mang đúng bộ lọc của dòng việc
  assert.equal(url(l.attention.hold), '/manage/quan-ly/reservation?shortcut=4');
  assert.equal(url(l.attention.arrivalUnassigned), '/manage/quan-ly/reservation?shortcut=6');
  assert.equal(url(l.attention.roomCharge), '/manage/quan-ly/folio?shortcut=3');
  assert.equal(url(l.attention.overbooked), '/manage/quan-ly/room-plan?view=calendar');
  assert.equal(url(l.attention.overdueStay), '/manage/quan-ly/room-plan?view=calendar&statuses=1');
  assert.equal(l.reports.length, 5);
  assert.ok(l.reports.every((r) => url(r.link).startsWith('/manage/quan-ly/operations-report/')), 'menu không có chính Dashboard');
  const none = util.buildDashLinks('le-tan', '2026-12-16', NONE);
  assert.deepEqual([none.kpi, none.attention], [{}, {}]);
  // Từng quyền chỉ mở đúng việc của nó.
  const only = (k) => Object.keys(util.buildDashLinks('x', null, { ...NONE, [k]: true }).attention).sort();
  assert.deepEqual([only('roomPlan'), only('reservation'), only('folio'), only('complaint'), only('stock')], [['overbooked', 'overdueStay', 'roomPlan'], ['arrivalUnassigned', 'hold'], ['roomCharge'], ['complaint', 'complaintHigh'], ['stock']]);
});

test('một trang, không dải tab: năm báo cáo mở từ nút «Báo cáo chi tiết» và quay về bằng liên kết «Dashboard»', () => {
  assert.equal(existsSync(join(DIR, 'parts', 'operations-report-tabs.component.ts')), false);
  for (const file of files()) assert.doesNotMatch(code(readFileSync(file, 'utf8')), /app-operations-report-tabs|ops-dash-(kpi-row|movement|room-mix|attention>|tomorrow>)/, file);
  const html = src('dashboard/operations-report-dashboard.component.html');
  assert.match(html, /@for \(r of links\.reports; track r\.id\) \{\s*<a mat-menu-item \[routerLink\]="r\.link\.commands">/);
  for (const f of ['ledger', 'arrival', 'daily-flash', 'stock', 'internal-control']) {
    assert.match(src(`${f}/operations-report-${f}.component.html`), /<app-operations-report-back \/>\s*<g-header /, f);
  }
  assert.match(src('parts/operations-report-back.component.ts'), /\[routerLink\]="\['\/manage', roleContext\.currentRoleCodePath, 'operations-report'\]"/);
  assert.match(html, /\[exclude\]="statusTileGroups"/);
  assert.match(src('dashboard/operations-report-dashboard.component.ts'), /STATUS_TILE_GROUPS: readonly AttentionKey\[\] = \['nightAudit', 'shift'\]/, 'Đóng ngày / Ca có ô riêng: không nói hai lần');
});

test('trục tiền biểu đồ 7 ngày: doanh thu nhỏ ⇒ nhãn không trùng («0,5 · 1 · 1,5 triệu»), doanh thu lớn ⇒ không số lẻ thừa', () => {
  assert.deepEqual([0, 500000, 1000000, 1500000, 3000000, 250000, -500000, 25000].map(util.millionDecimals), [0, 1, 0, 1, 0, 2, 1, 3]);
  for (const step of [20000, 50000, 200000, 500000, 1000000, 20000000]) {
    const labels = [0, 1, 2, 3, 4, 5].map((n) => (n * step / 1e6).toFixed(util.millionDecimals(n * step)));
    assert.equal(new Set(labels).size, labels.length, `bước ${step}: ${labels}`);
  }
  assert.match(src('parts/ops-dash-trend.component.ts'), /f\.num\(v \/ 1_000_000, millionDecimals\(v\)\)/);
});

// ── Dashboard CHỈ ĐỂ XEM (R-15-10-45, dev 2026-12-26 «dashboard chủ yếu view không edit»; R-15-10-47, dev 2026-12-27: được mở ĐÚNG MỘT hộp, hộp chi tiết chỉ xem) ──────
test('Dashboard chỉ để xem: không lệnh ghi, không ô nhập ngoài Ngày xem; hộp duy nhất là hộp chi tiết chỉ xem, mở từ một chỗ', () => {
  const read = (...p) => readFileSync(join(DIR, ...p), 'utf8').replace(/<!--[\s\S]*?-->|\/\*[\s\S]*?\*\/|(^|\s)\/\/.*$/gm, '');
  const files = [
    ['dashboard', 'operations-report-dashboard.component.ts'], ['dashboard', 'operations-report-dashboard.component.html'],
    ...readdirSync(join(DIR, 'parts')).filter((f) => f.startsWith('ops-dash-') && f.endsWith('.ts')).map((f) => ['parts', f]),
  ];
  assert.ok(files.length > 10, 'đọc đủ các khối của Dashboard');
  for (const p of files) {
    const text = read(...p);
    assert.doesNotMatch(text, /MatDialog|DialogService|\.open\(|exportReport|printReport|printPdf|\.(create|edit|update[A-Z]\w*)\(|http\.(post|put|patch|delete)/, `${p.join('/')}: Dashboard không ghi, không tự mở hộp`);
    if (!p[1].startsWith('ops-dash-filter')) assert.doesNotMatch(text, /<(input|textarea|select|ct-(?!date\b)[a-z-]+|mat-select|mat-checkbox|mat-slide-toggle)\b/, `${p.join('/')}: không ô nhập`);
  }
  const page = read('dashboard', 'operations-report-dashboard.component.ts');
  assert.deepEqual([...page.matchAll(/\bopen\w*Dialog\w*\(\s*(\w+)/g)].map((m) => m[1]), ['OperationsReportDashboardDetailComponent'], 'một lệnh mở hộp, mở đúng hộp chi tiết (test riêng: operations-report-dashboard-detail.test.mjs)');
  for (const [dir, name] of files.filter(([dir]) => dir === 'parts')) assert.doesNotMatch(read(dir, name), /Dialog\w*\(/, `${name}: khối chỉ báo sự kiện, trang mới mở hộp`);
});

test('«Cần chú ý»: đóng ngày chậm / ca chờ duyệt nằm ở ô riêng nhưng KHÔNG được báo «Không có việc cần xử lý»', () => {
  const base = (over) => ({ dashboard: data.normalizeDashboard(dto()), attention: quiet(over), can: EVERY, phase: 'ready', hasData: true, showMoney: true, systemDate: '2026-12-16', fresh: true, exclude: ['nightAudit', 'shift'] });
  const view = (over) => { const b = attentionBlock(base(over)); return { rows: b.result().items.filter((i) => !i.infoOnly).length, allClear: b.summary().allClear, rest: b.restClear() }; };
  assert.deepEqual(view(), { rows: 0, allClear: true, rest: false }, 'sạch thật');
  assert.deepEqual(view({ nightAuditLagDays: 3 }), { rows: 0, allClear: false, rest: true }, 'đóng ngày chậm');
  assert.deepEqual(view({ pendingCloseRequests: 1 }), { rows: 0, allClear: false, rest: true }, 'ca chờ duyệt');
  assert.deepEqual(view({ nightAuditLagDays: 3, overdueStays: 2 }), { rows: 1, allClear: false, rest: false }, 'còn việc khác');
});

test('liên kết khi vừa đổi ngày: ô tiền và Khách đến / đi mang ngày đang áp, ô chỉ số mang ngày của số đang vẽ', () => {
  const l = util.buildDashLinks('quan-ly', '2026-12-20', EVERY, '2026-12-19');
  assert.match(url(l.arrival), /date=2026-12-19$/);
  for (const v of Object.values(l.money)) assert.match(url(v), /date=2026-12-19$/);
  for (const v of Object.values(l.kpi)) assert.match(url(v), /date=2026-12-20$/);
});

// Đo thật 2026-12-26: ngx-echarts vẽ trong vùng theo dõi của Angular ⇒ mỗi khung hình của hiệu ứng bắt cả ứng dụng kiểm vẽ lại.
test('biểu đồ vẽ ngoài vùng theo dõi của Angular; lần đầu có hiệu ứng, nạp lại thì thay số tại chỗ', () => {
  let inside = true;
  const calls = [];
  const chart = { id: 7, setOption(option, ...rest) { calls.push({ id: this.id, inside, option, rest }); } };
  util.drawQuietly(chart, (draw) => { inside = false; draw(); inside = true; });
  const option = { series: [1] };
  chart.setOption(option, true);
  chart.setOption(option, true);
  assert.deepEqual(calls, [{ id: 7, inside: false, option: { series: [1] }, rest: [true] }, { id: 7, inside: false, option: { series: [1], animation: false }, rest: [true] }]);
  assert.deepEqual(option, { series: [1] }, 'không sửa đầu vào');
  assert.match(src('parts/ops-dash-chart.base.ts'), /onChartInit\(chart: echarts\.ECharts\): void \{ drawQuietly\(chart, \(draw\) => this\.zone\.runOutsideAngular\(draw\)\); \}/);
  for (const part of ['trend', 'forward']) assert.match(src(`parts/ops-dash-${part}.component.ts`), /<div echarts \[options\]="o" \(chartInit\)="onChartInit\(\$event\)"/, part);
});

// Khung cuộn của trang phải là điểm neo: chữ ẩn (tên bảng) đặt vị trí tuyệt đối lọt ra ngoài khung thì ứng dụng mọc thêm thanh cuộn thứ hai.
test('khung cuộn của Dashboard là điểm neo của phần tử đặt vị trí tuyệt đối', () => {
  const css = readFileSync(join(DIR, 'dashboard', 'operations-report-dashboard.component.scss'), 'utf8').replace(/\/\/.*$/gm, '');
  assert.match(css, /\.opsc__stack \{[^}]*position: relative;[^}]*overflow-y: auto;[^}]*\}/);
});

// Đo thật 2026-12-26 ở màn 1366: tiêu đề thẻ xuống hai dòng làm biểu đồ cao cứng tràn khỏi thẻ, đè lên tiêu đề thẻ bên dưới.
test('thẻ biểu đồ: vùng vẽ lấp phần còn lại dưới tiêu đề, không cao cứng; tiêu đề các thẻ cao bằng nhau; chữ biểu đồ theo phông của trang', () => {
  const rule = (file, selector) => {
    const text = readFileSync(join(DIR, 'parts', file), 'utf8').replace(/\/\/.*$/gm, '');
    const found = new RegExp(`(?:^|\\n)\\${selector} \\{([^}]*)\\}`).exec(text);
    assert.ok(found, `${file}: không thấy ${selector}`);
    return found[1];
  };
  const chart = rule('ops-dash-chart.shared.scss', '.opsd-chart');
  assert.match(chart, /flex: 1 1 0;/);
  assert.match(chart, /min-block-size: 0;/);
  assert.doesNotMatch(chart, /(?:^|[\s;])(?:block-size|height):/, 'không chiều cao cứng');
  assert.doesNotMatch(rule('ops-dash-card.component.scss', '.opsd-card__body--chart'), /block-size|height/, 'thân thẻ không ép chiều cao');
  const header = rule('ops-dash-card.component.scss', '.opsd-card__header');
  assert.match(header, /flex-wrap: wrap;/, 'hết chỗ ngang thì chú giải xuống dòng, tên thẻ giữ một dòng');
  assert.match(header, /box-sizing: border-box;[\s\S]*min-block-size: var\(--g-space-8\);/, 'vạch chân các thẻ cùng hàng thẳng nhau');
  assert.match(src('parts/ops-dash-card.component.ts'), /class="g-card__header opsd-card__header"/);
  assert.match(src('parts/ops-dash-chart.base.ts'), /font: getComputedStyle\(host\)\.fontFamily/);
  for (const part of ['trend', 'forward']) assert.match(src(`parts/ops-dash-${part}.component.ts`), /textStyle: \{ fontFamily: p\.font \}/, part);
});

test('xem màn thật 2026-12-26: dấu tròn «Chưa có số chốt» có nét ngắn riêng; chữ nhỏ cạnh số lớn không bị ép; thẻ cuộn không giữ chỗ thanh cuộn', () => {
  const trend = src('parts/ops-dash-trend.component.ts');
  const marker = /const lineData = list\.map\([\s\S]*?\n {4}\}\)\);/.exec(trend)?.[0] ?? '';
  assert.match(marker, /d\.dataState === 2 \? \{[^}]*borderType: \[2, 1\.5\]/, 'nét đứt mặc định dài hơn một phần ba vòng 8px ⇒ hai mảnh cung');
  assert.doesNotMatch(marker, /'dashed'/);
  assert.match(src('parts/ops-dash-kpi-tiles.component.scss'), /\.opsc-kpi__value > \.g-text--sm \{ letter-spacing: normal; \}/);
  assert.doesNotMatch(src('parts/ops-dash-card.component.scss'), /scrollbar-gutter:/, 'giữ chỗ ⇒ bảng hẹp hơn vạch tiêu đề 10px');
});

test('xem màn thật 2026-12-26: hai khối đứng liền nhau có khoảng cách; cột Khách khai bề rộng', () => {
  // Thẻ (g-card) và hàng ô tổng (g-stat-tiles) của lõi không có lề ngoài: màn không bọc g-stack thì khối trên cần g-mb-3 hoặc khối dưới cần g-mt-3, thiếu là hai viền chạm nhau.
  const guest = (rel) => code(readFileSync(join(APP, 'features', 'main', 'guest-report', rel), 'utf8'));
  for (const [name, html] of [
    ['Khách đến và đi', src('arrival/operations-report-arrival.component.html')], ['Kiểm soát nội bộ', src('internal-control/operations-report-internal-control.component.html')],
    ['Thanh toán của khách', guest('payments/guest-report-payments.component.html')], ['Khách theo quốc tịch', guest('guests/guest-report-guests.component.html')],
  ]) {
    const blocks = [...html.matchAll(/<(?:section|div) class="((?:g-card g-card--titled|g-stat-tiles)[^"]*)"/g)].map((m) => m[1]);
    assert.ok(blocks.length > 1, name);
    blocks.slice(1).forEach((cls, i) => assert.ok(/g-mb-3/.test(blocks[i]) || /g-mt-3/.test(cls), `${name}: khối ${i + 1} và ${i + 2}`));
  }
  const guests = src('parts/operations-report-columns.ts').match(/\{ key: 'guests',[^}]*\}[^}]*\}/g) ?? [];
  assert.equal(guests.length, 2, 'Sổ khách đang ở và Khách đến / đi');
  for (const col of guests) assert.match(col, /width: GUESTS_WIDTH, ellipsis: true/, 'cắt chữ mà thiếu bề rộng thì cột chỉ rộng bằng tiêu đề');
});

test('A-238: số lối tắt trong «Đi tới» khớp danh mục thật của Đặt phòng / Folio; Sơ đồ phòng hiểu `statuses=1` là «Sắp trả»', () => {
  const read = (...p) => readFileSync(join(APP, 'features', 'main', ...p), 'utf8');
  const idOf = (key) => Number(new RegExp(`\\{ id: (\\d+), key: '${key}' \\}`).exec(read('reservation', 'reservation.list.util.ts'))?.[1]);
  assert.equal(util.ATTENTION_QUERIES.hold.shortcut, String(idOf('overdueHold')));
  assert.equal(util.ATTENTION_QUERIES.arrivalUnassigned.shortcut, String(idOf('unassigned')));
  assert.equal(util.ATTENTION_QUERIES.roomCharge.shortcut, String(idOf('inHouse')));
  assert.match(read('folio', 'folio.util.ts'), /PICKER_SHORTCUT_IDS: readonly number\[\] = \[3,/);
  assert.match(read('room-plan', 'room-plan.model.ts'), /ROOM_PLAN_DISPLAY = \{ OutOfOrder: 0, DueOut: 1,/);
});

test('A-238: đơn chưa xếp phòng — vai trò không mở được Đặt phòng thì vẫn «Đi tới» Sơ đồ phòng', () => {
  const only = attention({}, { can: { roomPlan: true }, attention: quiet({ unassignedArrivals: 2 }) });
  assert.deepEqual(only.items.map((i) => [i.key, i.goto]), [['unassigned', 'roomPlan']]);
});
