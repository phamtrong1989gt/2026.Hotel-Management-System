// =============================================================================
// operations-report-dashboard-detail.test.mjs — canh HỘP CHI TIẾT của Dashboard (R-15-10-47, dev 2026-12-27, decisions OperationsReport #46):
//   (1) mỗi ô đọc đúng báo cáo gốc, đúng kỳ (Ngày xem · từ đầu tháng · tại thời điểm xem) nên số lớn trong hộp bằng số trên ô;
//   (2) ngày chưa ghi tiền phòng: ADR / RevPAR là «—», bảng dừng ở ngày liền trước (R-15-10-11) — không bao giờ là 0;
//   (3) cột lấy từ báo cáo gốc (báo cáo đổi tên cột ⇒ test đỏ), hàng Tổng, số dòng;
//   (4) nối dây: ô nào mở hộp, ô nào vẫn chuyển màn; không có quyền ⇒ không bấm được; hộp chỉ xem.
//   Giới hạn: hàm thuần chạy thật; phần nối dây đọc chuỗi mã (KHÔNG dựng component). Đột biến thử trên BẢN SAO: `OPERATIONS_REPORT_FE_DIR` (đặt cạnh `guest-report`, `revenue-report`).
//   Chạy: `node --test scripts/tests/operations-report-dashboard-detail.test.mjs` hoặc `npm run check:unit`.
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { join } from 'node:path';
import { readFileSync } from './_component-source.mjs';
import { APP, loadTs } from './_ts-loader.mjs';

const DIR = process.env.OPERATIONS_REPORT_FE_DIR || join(APP, 'features', 'main', 'operations-report');
const src = (rel) => readFileSync(join(DIR, rel), 'utf8').replace(/<!--[\s\S]*?-->/g, '').replace(/\/\*[\s\S]*?\*\//g, '').replace(/^\s*\/\/.*$/gm, '').replace(/\s\/\/.*$/gm, '');
const lang = (l) => JSON.parse(readFileSync(join(DIR, 'i18n', `${l}.json`), 'utf8'))['operations-report'];
const at = (tree, key) => key.replace(/^operations-report\./, '').split('.').reduce((o, k) => o?.[k], tree);

const IDS = ['occupancy', 'adr', 'revpar', 'revenue', 'payments', 'guestLedger', 'cityLedger', 'control', 'arrivals', 'departures', 'stock'];
const CELL_MODEL = '@ui/table/g-cell/cell.model';

let d;
let money;
let links;
let ops;
let revenue;
const cleanups = [];
before(async () => {
  // Các tệp cột chỉ kéo theo hàm dựng ô của lõi (`cellPill`, `cellDate`…): ở đây chỉ soi khoá / nhãn cột nên thay bằng hàm trả đúng đối số; tên hàm lấy từ chính câu import của các tệp cột.
  const names = new Set([join(DIR, 'parts', 'operations-report-columns.ts'), join(DIR, '..', 'revenue-report', 'parts', 'revenue-report-columns.ts'), join(DIR, '..', 'guest-report', 'parts', 'guest-report-columns.ts')]
    .flatMap((p) => [...readFileSync(p, 'utf8').matchAll(/import \{([^}]*)\} from '@ui\/table\/g-cell\/cell\.model'/g)].flatMap((m) => m[1].split(',').map((x) => x.trim()).filter((x) => /^\w+$/.test(x)))));
  const stubs = { [CELL_MODEL]: [...names].map((n) => `export const ${n} = (...a: unknown[]) => ({ kind: '${n}', a });`).join('\n') };
  const a = await loadTs(join(DIR, 'parts', 'ops-dash-detail.util.ts'), { stubs });
  const b = await loadTs(join(DIR, 'parts', 'ops-dash-money.util.ts'));
  const c = await loadTs(join(DIR, 'parts', 'operations-dashboard.util.ts'));
  const e = await loadTs(join(DIR, 'operations-report.util.ts'));
  const g = await loadTs(join(DIR, '..', 'revenue-report', 'revenue-report.util.ts'));
  d = a.mod;
  ops = e.mod;
  revenue = g.mod;
  money = b.mod;
  links = c.mod;
  cleanups.push(a.cleanup, b.cleanup, c.cleanup, e.cleanup, g.cleanup);
});
after(() => cleanups.forEach((c) => c && c()));

const fmt = {
  lang: 'vi',
  num: (v, n = 0) => (typeof v === 'number' && Number.isFinite(v) ? v.toFixed(n) : '—'),
  signed: (v) => String(v),
  dm: (day) => `${day.slice(8, 10)}/${day.slice(5, 7)}`,
  dmy: (day) => `${day.slice(8, 10)}/${day.slice(5, 7)}/${day.slice(0, 4)}`,
};
const closed = { day: '2026-12-24', systemDate: '2026-12-26', uncharged: false, notConfigured: false };
const today = { day: '2026-12-26', systemDate: '2026-12-26', uncharged: true, notConfigured: false };
const state = (over = {}) => ({ drawnDay: '2026-12-24', liveDay: '2026-12-24', systemDate: '2026-12-26', uncharged: false, notConfigured: false, showMoney: true, ...over });
const may = (yes = true) => Object.fromEntries(['revenue', 'declaration', 'nightAudit', 'shift', 'reservation', 'complaint', 'roomPlan', 'stock', 'folio'].map((k) => [k, yes]));
const range = (q) => [q.fromDate, q.toDate].map((x) => String(x).slice(0, 10));
const night = (day, over = {}) => ({ period: `${day}T00:00:00`, label: day, roomRevenue: 2700000, soldNights: 2, availableNights: 20, adr: 1350000, revpar: 135000, provisional: false, ...over });

// ── Kỳ đọc ─────────────────────────────────────────────────────────────────────────────────────────────────────────────────
test('kỳ đọc: Công suất và Tổng doanh thu đúng MỘT ngày; ADR và RevPAR từ đầu tháng tới Ngày xem', () => {
  assert.deepEqual(range(d.detailQuery('occupancy', closed)), ['2026-12-24', '2026-12-24']);
  assert.equal(d.detailQuery('occupancy', closed).viewMode, 1, 'bảng chia theo loại phòng');
  assert.deepEqual(range(d.detailQuery('revenue', closed)), ['2026-12-24', '2026-12-24']);
  for (const id of ['adr', 'revpar']) assert.deepEqual(range(d.detailQuery(id, closed)), ['2026-12-01', '2026-12-24'], id);
});

test('ngày chưa ghi tiền phòng: ADR / RevPAR đọc tới ngày liền trước; ngày 1 của tháng thì vẫn đọc chính ngày đó', () => {
  for (const id of ['adr', 'revpar']) {
    assert.deepEqual(range(d.detailQuery(id, today)), ['2026-12-01', '2026-12-25'], id);
    assert.deepEqual(range(d.detailQuery(id, { day: '2027-01-01', systemDate: '2027-01-01', uncharged: true })), ['2027-01-01', '2027-01-01'], `${id}: không đảo Từ / Đến`);
  }
});

test('tháng khách sạn bắt đầu hoạt động (R-15-10-48): bảng, hàng Tổng và báo cáo đầy đủ của ADR / RevPAR đi từ ngày đó như số lũy kế trên ô', () => {
  const opened = { ...closed, monthFrom: '2026-12-22' };
  const all = links.buildDashLinks('quan-ly', '2026-12-24', may(), '2026-12-24');
  for (const id of ['adr', 'revpar']) {
    assert.deepEqual(range(d.detailQuery(id, opened)), ['2026-12-22', '2026-12-24'], id);
    assert.deepEqual(range(d.detailQuery(id, { ...today, monthFrom: '2026-12-22' })), ['2026-12-22', '2026-12-25'], `${id}: chưa ghi tiền phòng`);
    assert.deepEqual(range(d.detailQuery(id, { ...today, monthFrom: '2026-12-26' })), ['2026-12-26', '2026-12-26'], `${id}: chính ngày đầu tiên, không đảo Từ / Đến`);
    assert.deepEqual(range(d.detailQuery(id, { ...closed, monthFrom: '2026-12-25' })), ['2026-12-24', '2026-12-24'], `${id}: Ngày xem trước ngày bắt đầu`);
    for (const monthFrom of ['2026-12-01', '2026-11-20', null, undefined]) assert.deepEqual(range(d.detailQuery(id, { ...closed, monthFrom })), ['2026-12-01', '2026-12-24'], `${id}: ${monthFrom}`);
    const x = d.buildDetail(id, all, state({ monthFrom: '2026-12-22' }));
    assert.deepEqual([range(x.query), x.link.query], [['2026-12-22', '2026-12-24'], { from: '2026-12-22', date: '2026-12-24' }], id);
    const row = night('2026-12-24');
    assert.equal(d.detailFigure(id, { rows: [row], total: row }, opened, fmt).params.from, '22/12', 'dòng cách tính nói bảng bắt đầu từ ngày nào');
    assert.ok(lang('vi').dashboard.detail[id].includes('{{from}}') && lang('en').dashboard.detail[id].includes('{{from}}'), id);
  }
  for (const id of ['occupancy', 'revenue']) assert.deepEqual(range(d.detailQuery(id, opened)), ['2026-12-24', '2026-12-24'], `${id}: vẫn đúng một ngày`);
  assert.match(src('dashboard/operations-report-dashboard.component.ts'), /buildDetail\(id, this\.links, \{[\s\S]*?monthFrom: d\?\.monthFrom \?\? null,/);
});

test('ô tiền: cùng tham số với lượt đọc của ô nên hai số không lệch; sổ khách đang ở chỉ lấy bill còn nợ', () => {
  assert.deepEqual(d.detailQuery('payments', closed), money.paymentsQuery('2026-12-24'));
  assert.deepEqual(d.detailQuery('cityLedger', closed), money.cityLedgerQuery('2026-12-24'));
  assert.deepEqual(d.detailQuery('control', closed), money.controlQuery('2026-12-24'));
  assert.deepEqual(d.detailQuery('guestLedger', closed), { ...money.openLedgerQuery('guest'), balanceKind: 1 });
});

test('Khách đến và Khách đi đọc hai thẻ khác nhau của cùng báo cáo, đúng Ngày xem; tồn kho đọc ở ngày hệ thống và chỉ lấy sản phẩm cảnh báo', () => {
  const [a, b] = ['arrivals', 'departures'].map((id) => d.detailQuery(id, closed));
  assert.deepEqual([a, b].map((q) => String(q.date).slice(0, 10)), ['2026-12-24', '2026-12-24']);
  assert.deepEqual([a.tab, b.tab], [0, 1]);
  const s = d.detailQuery('stock', closed);
  assert.deepEqual(range(s), ['2026-12-26', '2026-12-26'], 'tại thời điểm xem, không theo Ngày xem');
  assert.equal(s.onlyWarning, true);
});

// ── Mở hộp: đúng ô, đúng ngày, đúng liên kết ───────────────────────────────────────────────────────────────────────────────
test('dữ liệu mở hộp: ô chỉ số theo ngày của số ĐANG VẼ, các ô còn lại theo Ngày xem đang áp (vừa đổi ngày, hai ngày khác nhau)', () => {
  const all = links.buildDashLinks('quan-ly', '2026-12-20', may(), '2026-12-24');
  const day = (id) => d.buildDetail(id, all, state({ drawnDay: '2026-12-20' })).period.day;
  for (const id of ['occupancy', 'adr', 'revpar', 'revenue']) assert.equal(day(id), '2026-12-20', id);
  for (const id of ['payments', 'guestLedger', 'cityLedger', 'control', 'arrivals', 'departures', 'stock']) assert.equal(day(id), '2026-12-24', id);
  const x = d.buildDetail('adr', all, state({ uncharged: true, notConfigured: true }));
  assert.deepEqual([x.id, x.period.uncharged, x.period.notConfigured, x.period.systemDate, x.showMoney], ['adr', true, true, '2026-12-26', true]);
  assert.deepEqual(x.query, d.detailQuery('adr', x.period), 'tham số đọc đi cùng kỳ');
});

test('«Mở báo cáo đầy đủ»: mỗi ô đúng một báo cáo, không ô nào trỏ nhầm', () => {
  const all = links.buildDashLinks('quan-ly', '2026-12-24', may(), '2026-12-24');
  const url = (id) => { const l = d.buildDetail(id, all, state()).link; return [l.commands.slice(2).join('/'), new URLSearchParams(l.query ?? {}).toString()].filter(Boolean).join('?'); };
  assert.deepEqual(Object.fromEntries(IDS.map((id) => [id, url(id)])), {
    occupancy: 'revenue-report?date=2026-12-24', adr: 'revenue-report/adr?from=2026-12-01&date=2026-12-24', revpar: 'revenue-report/revpar?from=2026-12-01&date=2026-12-24', revenue: 'revenue-report/service-revenue?date=2026-12-24',
    payments: 'guest-report/payments?date=2026-12-24', guestLedger: 'operations-report/ledger?book=guest&date=2026-12-24', cityLedger: 'operations-report/ledger?book=city&date=2026-12-24', control: 'operations-report/internal-control?date=2026-12-24',
    arrivals: 'operations-report/arrival-departure?date=2026-12-24', departures: 'operations-report/arrival-departure?date=2026-12-24&tab=1', stock: 'operations-report/stock',
  });
  assert.deepEqual(d.buildDetail('adr', all, state({ drawnDay: '2026-12-26', uncharged: true })).link.query, { from: '2026-12-01', date: '2026-12-25' }, 'ngày chưa ghi tiền phòng: báo cáo mở đúng khoảng ngày của bảng');
});

test('báo cáo đích áp đúng: «Khách đi» mở thẻ Khách đi với trạng thái mặc định của thẻ; ADR / RevPAR từ ngày đầu của bảng', () => {
  const get = (q) => (k) => q[k] ?? null;
  const drill = ops.readDrill(get({ date: '2026-12-24', tab: '1' }));
  const kinds = [0, 1, 2, 3, 4, 5, 6, 7, 8].map((k) => ops.applyDrill(k, ops.emptyFilter(), drill)).filter((x) => x?.tab === 1);
  assert.equal(kinds.length, 1, 'chỉ báo cáo Khách đến và đi nhận thẻ');
  assert.deepEqual([kinds[0].date, kinds[0].statuses], ['2026-12-24', ops.defaultStatuses(1)]);
  assert.deepEqual(ops.readDrill(get({ date: '2026-12-24' })), { date: '2026-12-24' }, 'không có thẻ ⇒ như cũ');
  assert.deepEqual(ops.readDrill(get({ date: '2026-12-24', tab: '7' })), { date: '2026-12-24' }, 'thẻ lạ ⇒ bỏ');
  assert.equal(ops.readDrill(get({ tab: '1' })), null, 'không có ngày ⇒ không tự Xem');

  assert.deepEqual(revenue.readDrill(get({ date: '2026-12-24', from: '2026-12-01' })), { date: '2026-12-24', from: '2026-12-01' });
  for (const from of ['2026-12-25', 'abc', '']) assert.deepEqual(revenue.readDrill(get({ date: '2026-12-24', from })), { date: '2026-12-24' }, `from=${from} ⇒ bỏ`);
  const ranges = [0, 1, 2, 3, 4, 5, 6, 7].map((k) => revenue.applyDrill(k, { ...revenue.emptyFilter() }, { date: '2026-12-24', from: '2026-12-01' }, '2026-12-26')).filter((x) => x?.fromDate);
  assert.ok(ranges.length >= 4 && ranges.every((x) => x.fromDate === '2026-12-01' && x.toDate === '2026-12-24'));
});

test('vai trò không được xem tiền: «Khách đi» không có cột Số dư Folio; có quyền thì có (R-15-10-29)', () => {
  const keys = (showMoney) => d.detailColumns('departures', showMoney).map((c) => c.key);
  assert.ok(keys(true).includes('folioBalance'));
  assert.ok(!keys(false).includes('folioBalance'));
  assert.deepEqual(keys(false), keys(true).filter((k) => k !== 'folioBalance'), 'các cột khác giữ nguyên');
  assert.match(src('dashboard-detail/operations-report-dashboard-detail.component.ts'), /this\.columns = detailColumns\(this\.id, data\.dto\.showMoney\);/);
  assert.match(src('dashboard/operations-report-dashboard.component.ts'), /showMoney: !!d\?\.revenueAllowed/, 'theo trả lời của máy chủ, chưa có số thì coi như không có quyền');
});

// ── Cột ────────────────────────────────────────────────────────────────────────────────────────────────────────────────────
test('mọi ô có đủ cột lấy từ báo cáo gốc; cột không còn trong báo cáo gốc ⇒ lỗi rõ ràng, không lặng lẽ mất cột', () => {
  assert.deepEqual(Object.keys(d.DASH_DETAILS), IDS);
  for (const id of IDS) {
    const columns = d.detailColumns(id);
    assert.ok(columns.length >= 4 && columns.length <= 8, `${id}: ${columns.length} cột`);
    assert.equal(new Set(columns.map((c) => c.key)).size, columns.length, `${id}: không trùng cột`);
    for (const c of columns) assert.ok(c.key === 'stt' || c.label, `${id}.${c.key}: có nhãn`);
  }
  assert.throws(() => d.pickColumns([{ key: 'a' }], ['a', 'b']), /Không có cột b/);
  assert.deepEqual(d.pickColumns([{ key: 'a' }, { key: 'b' }], ['b', 'a']).map((c) => c.key), ['b', 'a'], 'theo thứ tự của hộp');
});

test('cột mang đúng số của ô: cột trả lời câu «số này từ đâu ra» luôn có mặt', () => {
  const need = { occupancy: 'occupancyPercent', adr: 'adr', revpar: 'revpar', revenue: 'total', payments: 'netReceived', guestLedger: 'debit', cityLedger: 'debt', control: 'deduction', arrivals: 'statusLabel', departures: 'statusLabel', stock: 'levelLabel' };
  for (const [id, key] of Object.entries(need)) assert.ok(d.detailColumns(id).some((c) => c.key === key), `${id} thiếu ${key}`);
  for (const id of ['adr', 'revpar']) assert.equal(d.detailColumns(id)[0].label, 'revenue-report.col.day', `${id}: cột đầu là Ngày`);
});

// ── Dòng, hàng Tổng, số lớn ────────────────────────────────────────────────────────────────────────────────────────────────
test('ADR / RevPAR: ngày mới nhất lên đầu; số lớn là của NGÀY XEM, hàng Tổng là lũy kế tháng; không sửa phản hồi', () => {
  const page = { rows: [night('2026-12-23', { roomRevenue: 2800000, adr: 1400000, revpar: 140000 }), night('2026-12-24')], total: { roomRevenue: 5500000, soldNights: 4, availableNights: 40, adr: 1375000, revpar: 137500 }, totalRows: 2 };
  const before = structuredClone(page);
  assert.deepEqual(d.detailRows('adr', page).map((r) => r.label), ['2026-12-24', '2026-12-23']);
  assert.deepEqual(d.detailFigure('adr', page, closed, fmt), { value: '1350000', unitKey: 'operations-report.dashboard.unit.money', noteKey: 'operations-report.dashboard.detail.adr', params: { revenue: '2700000', rooms: '2', from: '01/12' } });
  assert.deepEqual(d.detailFigure('revpar', page, closed, fmt).params, { revenue: '2700000', rooms: '20', from: '01/12' });
  assert.equal(d.detailFigure('revpar', page, closed, fmt).value, '135000');
  assert.equal(d.detailTotal('adr', page).adr, 1375000);
  assert.deepEqual(page, before);
});

test('ngày chưa ghi tiền phòng: số lớn «—» kèm lý do, dòng và hàng Tổng của ngày đó cũng «—», không bao giờ là 0', () => {
  const raw = night('2026-12-26', { roomRevenue: 0, adr: 0, revpar: 0, provisional: true });
  const page = { rows: [raw], total: { ...raw }, totalRows: 1 };
  for (const id of ['adr', 'revpar']) {
    const fig = d.detailFigure(id, page, today, fmt);
    assert.deepEqual([fig.value, fig.unitKey, fig.noteKey, fig.params.day], ['—', '', 'operations-report.dashboard.detail.uncharged', '26/12/2026'], id);
    assert.deepEqual([d.detailRows(id, page)[0][id], d.detailTotal(id, page)[id]], [null, null], id);
  }
  assert.equal(raw.adr, 0, 'không sửa phản hồi');
});

test('ngày tạm tính ĐÃ có tiền phòng, hoặc không bán phòng nào ⇒ giữ nguyên số máy chủ', () => {
  const charged = night('2026-12-26', { provisional: true });
  const none = night('2026-12-25', { provisional: true, roomRevenue: 0, soldNights: 0, adr: null, revpar: 0 });
  const rows = d.detailRows('revpar', { rows: [none, charged] });
  assert.deepEqual(rows.map((r) => r.revpar), [135000, 0]);
  assert.equal(d.detailFigure('adr', { rows: [charged] }, { ...today, uncharged: false }, fmt).value, '1350000');
});

test('không tính được số ⇒ «—» không đơn vị, kèm ĐÚNG lý do: chưa cấu hình tiền phòng · không bán phòng nào · không có phòng khả dụng', () => {
  const say = (id, row) => { const g = d.detailFigure(id, { rows: row ? [row] : [] }, closed, fmt); return [g.value, g.unitKey, g.noteKey.split('.').at(-1), g.params.day]; };
  assert.deepEqual(say('adr', null), ['—', '', 'noRoomRevenue', '24/12/2026']);
  assert.deepEqual(say('adr', night('2026-12-24', { roomRevenue: null, adr: null })), ['—', '', 'noRoomRevenue', '24/12/2026']);
  assert.deepEqual(say('adr', night('2026-12-24', { roomRevenue: 0, soldNights: 0, adr: null })), ['—', '', 'adrNone', '24/12/2026']);
  assert.deepEqual(say('revpar', night('2026-12-24', { roomRevenue: 0, availableNights: 0, revpar: null })), ['—', '', 'revparNone', '24/12/2026']);
  const off = d.detailFigure('adr', { rows: [night('2026-12-24', { roomRevenue: 0, adr: 0 })] }, { ...closed, notConfigured: true, uncharged: true }, fmt);
  assert.deepEqual([off.value, off.noteKey.split('.').at(-1)], ['—', 'noRoomRevenue'], 'Dashboard nói chưa cấu hình ⇒ hộp cũng «—», không phải 0');
  assert.deepEqual(say('revpar', night('2026-12-24', { roomRevenue: 0, soldNights: 0, revpar: 0 })).slice(0, 1), ['0'], 'không bán phòng nào thì RevPAR vẫn là 0, có số');
  const occ = d.detailFigure('occupancy', { rows: [{}], total: { occupancyPercent: null, sold: 0, available: 0 } }, closed, fmt);
  assert.deepEqual([occ.value, occ.unitKey], ['—', '']);
});

test('Thực thu: bảng theo hình thức thanh toán, đếm theo hình thức (không theo giao dịch), số lớn = hàng Tổng', () => {
  const page = { rows: [{}, {}, {}, {}, {}], totalRows: 37, methods: [{ serviceName: 'QR', netReceived: 1850000 }, { serviceName: 'Tiền mặt', netReceived: 1420000 }], methodTotal: { netReceived: 3270000 } };
  assert.deepEqual(d.detailRows('payments', page).map((r) => r.serviceName), ['QR', 'Tiền mặt']);
  assert.equal(d.detailCount('payments', page), 2);
  assert.equal(d.detailTotal('payments', page).netReceived, 3270000);
  assert.equal(d.detailFigure('payments', page, closed, fmt).value, '3270000');
  assert.equal(d.detailFigure('payments', { methods: [] }, closed, fmt).value, '0', 'không có giao dịch ⇒ 0');
});

test('bốn ô còn lại về tiền và Công suất: số lớn lấy đúng trường của hàng Tổng', () => {
  const figure = (id, total, extra = {}) => d.detailFigure(id, { rows: [{}], total, ...extra }, closed, fmt);
  assert.deepEqual([figure('occupancy', { occupancyPercent: 10, sold: 2, available: 20 }).value, figure('occupancy', { occupancyPercent: 10, sold: 2, available: 20 }).params], ['10.0', { sold: '2', available: '20' }]);
  assert.equal(figure('revenue', { total: 2700000, netAmount: 2500000 }).value, '2700000', 'gồm thuế và phí');
  assert.deepEqual([figure('guestLedger', { debit: 500, credit: 90 }, { totalRows: 3 }).value, figure('guestLedger', { debit: 500 }, { totalRows: 3 }).params.n], ['500', '3']);
  assert.equal(figure('cityLedger', { debt: 700, ageOver90: 5 }).value, '700');
  assert.equal(figure('control', { deduction: 800, compensationTotal: 300 }).value, '800');
  for (const id of ['revenue', 'guestLedger', 'cityLedger', 'control']) assert.equal(d.detailFigure(id, { rows: [] }, closed, fmt).value, '0', `${id}: chưa phát sinh ⇒ 0`);
});

test('Khách đến / đi: «đã xong / dự kiến» như trên ô; tồn kho: số lớn = số dòng của cả kết quả, không phải của trang', () => {
  const page = { rows: [{}], summary: { expected: 7, done: 4, pending: 2, noShow: 1 }, totalRows: 7 };
  assert.deepEqual(d.detailFigure('arrivals', page, closed, fmt), { value: '4 / 7', unitKey: 'operations-report.dashboard.unit.rooms', noteKey: 'operations-report.dashboard.detail.arrivals', params: { pending: '2', noShow: '1' } });
  assert.equal(d.detailFigure('departures', page, closed, fmt).noteKey, 'operations-report.dashboard.detail.departures');
  assert.equal(d.detailFigure('stock', { rows: [{}, {}], totalRows: 61 }, closed, fmt).value, '61');
  assert.equal(d.detailCount('stock', { rows: [{}, {}], totalRows: 61 }), 61);
  assert.equal(d.detailFigure('stock', { rows: [{}, {}], totalRows: 61 }, closed, fmt).noteKey, 'operations-report.dashboard.detail.stockNote', 'nhiều trang: không đếm được từng nhóm');
  const level = (n, k) => Array.from({ length: n }, () => ({ level: k }));
  const few = d.detailFigure('stock', { rows: [...level(2, 1), ...level(3, 2), ...level(5, 3)], totalRows: 10 }, closed, fmt);
  assert.deepEqual([few.value, few.noteKey.split('.').at(-1), few.params], ['10', 'stockLevels', { negative: '2', below: '3', above: '5' }], 'dòng «Cần chú ý» ghi 2 tồn âm: hộp nói rõ 2 đó ở đâu trong 10');
});

test('không có dòng nào ⇒ không vẽ hàng Tổng toàn số 0', () => {
  for (const id of IDS) assert.equal(d.detailTotal(id, { rows: [], methods: [], total: { debt: 0 }, methodTotal: { netReceived: 0 } }), null, id);
});

// ── Chữ ────────────────────────────────────────────────────────────────────────────────────────────────────────────────────
test('mọi khoá chữ hộp dùng có đủ ở hai ngôn ngữ, tham số trong câu khớp tham số truyền vào', () => {
  const page = { rows: [night('2026-12-24')], total: { sold: 1, available: 2, occupancyPercent: 50 }, summary: { expected: 1, done: 1, pending: 0, noShow: 0 }, totalRows: 1, methods: [], methodTotal: {} };
  const none = { rows: [night('2026-12-24', { roomRevenue: 0, adr: null, revpar: null })] };
  const figures = [...IDS.map((id) => d.detailFigure(id, page, closed, fmt)), d.detailFigure('adr', page, today, fmt), d.detailFigure('adr', { rows: [] }, closed, fmt), d.detailFigure('adr', none, closed, fmt), d.detailFigure('revpar', none, closed, fmt), d.detailFigure('stock', { rows: [], totalRows: 9 }, closed, fmt)];
  assert.equal(new Set(figures.map((x) => x.noteKey)).size, IDS.length + 5, 'mỗi ô và mỗi lý do một câu riêng');
  for (const l of ['vi', 'en']) {
    const tree = lang(l);
    for (const id of IDS) assert.equal(typeof at(tree, d.DASH_DETAILS[id].titleKey), 'string', `${l}: ${d.DASH_DETAILS[id].titleKey}`);
    for (const f of figures) {
      if (f.unitKey) assert.equal(typeof at(tree, f.unitKey), 'string', `${l}: ${f.unitKey}`);
      const text = at(tree, f.noteKey);
      assert.equal(typeof text, 'string', `${l}: ${f.noteKey}`);
      for (const [, name] of text.matchAll(/\{\{\s*(\w+)\s*\}\}/g)) assert.ok(name in f.params, `${l}: ${f.noteKey} cần {{${name}}}`);
    }
    for (const k of ['openReport', 'empty']) assert.equal(typeof at(tree, `operations-report.dashboard.detail.${k}`), 'string', `${l}: ${k}`);
  }
});

// ── Nối dây ────────────────────────────────────────────────────────────────────────────────────────────────────────────────
test('ô nào mở hộp: bốn ô chỉ số, bốn ô tiền, Khách đến, Khách đi, dòng tồn kho; Đóng ngày và Ca làm việc vẫn chuyển màn', () => {
  const page = src('dashboard/operations-report-dashboard.component.html');
  for (const tag of ['ops-dash-kpi-tiles', 'ops-dash-money-tiles', 'ops-dash-today-tiles', 'ops-dash-attention-list']) assert.match(page, new RegExp(`<${tag}\\b[^>]*\\(detail\\)="openDetail\\(\\$event\\)"`), tag);
  assert.match(src('parts/ops-dash-money-tiles.component.ts'), /\[link\]="t\.link" \[popup\]="true"[^>]*\(detail\)="detail\.emit\(t\.id\)"/);
  assert.match(src('parts/ops-dash-today-tiles.component.ts'), /\[popup\]="t\.id === 'arrivals' \|\| t\.id === 'departures'"/);
  assert.match(src('parts/ops-dash-today-tiles.component.ts'), /if \(id === 'arrivals' \|\| id === 'departures'\) this\.detail\.emit\(id\)/);
  assert.match(src('parts/ops-dash-kpi-tiles.component.ts'), /@if \(t\.link\) \{\s*<button type="button"[^>]*aria-haspopup="dialog"[^>]*\(click\)="detail\.emit\(t\.cell\.id\)"/);
  const attention = src('parts/ops-dash-attention-list.component.ts');
  assert.equal((attention.match(/aria-haspopup="dialog"/g) ?? []).length, 1, '«Cần chú ý»: chỉ một loại dòng mở hộp');
  assert.match(attention, /r\.link && r\.item\.goto === 'stock'\) \{\s*<button type="button"[^>]*aria-haspopup="dialog"[^>]*\(click\)="detail\.emit\('stock'\)"/);
});

test('không có quyền mở báo cáo gốc ⇒ không có liên kết ⇒ ô không bấm được và không mở hộp', () => {
  assert.match(src('parts/ops-dash-tile.component.ts'), /@if \(link\(\) && popup\(\)\) \{\s*<button/);
  assert.match(src('dashboard/operations-report-dashboard.component.ts'), /const detail = buildDetail\(id, this\.links, \{[\s\S]*?drawnDay: this\.drillDay, liveDay: this\.applied\?\.date \?\? this\.systemDate,[\s\S]*?if \(detail\) this\.openEditDialogAny\(OperationsReportDashboardDetailComponent, detail, DASH_DETAILS\[id\]\.size/);
  const none = links.buildDashLinks('quan-ly', '2026-12-24', may(false), '2026-12-24');
  for (const id of ['occupancy', 'adr', 'revpar', 'revenue', 'stock']) assert.equal(d.buildDetail(id, none, state()), null, `${id}: không quyền`);
  const all = links.buildDashLinks('quan-ly', '2026-12-24', may(), '2026-12-24');
  assert.equal(d.buildDetail('adr', all, state({ drawnDay: null })), null, 'chưa có ngày');
  assert.equal(d.buildDetail('payments', all, state({ liveDay: null })), null, 'chưa có ngày');
});

test('hộp chỉ xem: không lệnh ghi, không xuất / in, không ô nhập; mỗi ô gọi đúng MỘT lệnh đọc; chân hộp chỉ «Mở báo cáo đầy đủ» và «Đóng»', () => {
  const ts = src('dashboard-detail/operations-report-dashboard-detail.component.ts');
  const html = src('dashboard-detail/operations-report-dashboard-detail.component.html');
  assert.doesNotMatch(ts + html, /exportReport|printReport|printPdf|\.(create|edit|update[A-Z]\w*)\(|http\.(post|put|patch|delete)|<(input|textarea|select|ct-[a-z-]+|mat-select|mat-checkbox|mat-slide-toggle)\b/);
  const calls = { occupancy: 'revenue.occupancy', adr: 'revenue.adr', revpar: 'revenue.revpar', revenue: 'revenue.serviceRevenue', payments: 'guests.guestPayments', guestLedger: 'service.guestLedger', cityLedger: 'service.cityLedger', control: 'service.internalControl', departures: 'service.arrivalDeparture', stock: 'service.stock' };
  for (const [id, call] of Object.entries(calls)) assert.ok(ts.includes(`case '${id}': return this.${call}(params);`), `${id} ⇒ ${call}`);
  assert.match(ts, /case 'arrivals':\s*case 'departures':/);
  const foot = /<mat-dialog-actions[\s\S]*<\/mat-dialog-actions>/.exec(html)[0];
  assert.equal((foot.match(/<(a|g-button|button)\b/g) ?? []).length, 2);
  assert.match(foot, /<a class="[^>]*\[routerLink\]="data\.dto\.link\.commands" \[queryParams\]="data\.dto\.link\.query \?\? null" \(click\)="close\(\)"[\s\S]*<\/a>\s*<span class="g-flex-1"><\/span>\s*<g-button/, 'liên kết ở bên trái; bấm thì đóng hộp (hộp không tự đóng khi chuyển màn)');
});

test('bảng dài cuộn trong khung của nó: tiêu đề cột và hàng Tổng luôn thấy; phân trang chỉ khi quá một trang và không đẩy bảng khi đang nạp; bảng nhiều cột dùng hộp rộng', () => {
  const html = src('dashboard-detail/operations-report-dashboard-detail.component.html');
  assert.match(html, /<g-simple-table class="g-scroll-frame--max" \[style\.--g-frame-h\]="showPaginator \? '\d+vh' : null" dense stickyHeader stickyFooter /);
  assert.match(html, /@if \(showPaginator\) \{ <mat-progress-bar mode="indeterminate" \[class\.is-invisible\]="state !== 'loading'" \/> \}/, 'thanh đang nạp luôn giữ chỗ, không đẩy bảng');
  assert.match(src('dashboard-detail/operations-report-dashboard-detail.component.ts'), /get showPaginator\(\): boolean \{ return this\.total > OPERATIONS_REPORT_PAGE_SIZE; \}/, 'bảng theo ngày (≤ 31 dòng) không có thanh phân trang');
  for (const id of ['payments', 'guestLedger', 'cityLedger', 'control', 'arrivals', 'departures', 'stock']) assert.equal(d.DASH_DETAILS[id].size, 'dialog-xl', id);
});

test('ô là nút đứng cùng hàng với ô là liên kết: nút thừa hưởng độ cao dòng, ba dòng chữ ngang nhau', () => {
  for (const f of ['ops-dash-tile', 'ops-dash-kpi-tiles', 'ops-dash-attention-list']) assert.match(src(`parts/${f}.component.scss`), /line-height: inherit;/, f);
});
