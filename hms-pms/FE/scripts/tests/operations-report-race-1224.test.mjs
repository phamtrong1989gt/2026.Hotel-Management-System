// =============================================================================
// operations-report-race-1224.test.mjs — canh các sửa của review độc lập 2026-12-24 cho Báo cáo vận hành #47 (features/main/operations-report):
//   R12-G a  `?date=` từ Dashboard phải là NGÀY LỊCH THẬT: `2026-02-30` bị loại (không lọt, không cuộn thành `2026-03-02`);
//   R12-G b  đổi thẻ NHANH khi lượt Xem còn đang bay: lượt của thẻ cũ bị bỏ, lượt của thẻ mới thắng — phản hồi (thành công LẪN lỗi) của thẻ cũ về muộn không được hiện dưới thẻ mới.
// Hành vi chạy trên LỚP MÀN THẬT (`OperationsReportArrivalComponent` / `OperationsReportLedgerComponent` + `OperationsReportPageBase`) với lớp nền lõi giả và dịch vụ giả trả `Subject`
// (`_cluster-g-harness.mjs`) — KHÔNG dựng Angular / mẫu .html (nói thẳng); phần nối dây đọc chuỗi mã chỉ là lớp phụ.
// Đột biến thử trên BẢN SAO ngoài cây git: `OPERATIONS_REPORT_DIR` (thư mục module FE).
// Chạy: `node --test scripts/tests/operations-report-race-1224.test.mjs`.
// =============================================================================

import test, { after, before, beforeEach } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import { OPS_DIR, destroy, loadScreen, newWorld, openPage, serverPage } from './_cluster-g-harness.mjs';
import { loadTs } from './_ts-loader.mjs';

const code = (text) => text.replace(/<!--[\s\S]*?-->/g, '').replace(/\/\*[\s\S]*?\*\//g, '').replace(/^\s*\/\/.*$/gm, '').replace(/\s\/\/.*$/gm, '');
const src = (rel) => code(readFileSync(join(OPS_DIR, rel), 'utf8'));

let util, Arrival, Ledger, world;
const cleanups = [];

before(async () => {
  world = newWorld();
  const u = await loadTs(join(OPS_DIR, 'operations-report.util.ts'));
  util = u.mod;
  cleanups.push(u.cleanup);
  const a = await loadScreen(join(OPS_DIR, 'arrival', 'operations-report-arrival.component.ts'), 'OperationsReportArrivalComponent');
  const l = await loadScreen(join(OPS_DIR, 'ledger', 'operations-report-ledger.component.ts'), 'OperationsReportLedgerComponent');
  Arrival = a.Cls;
  Ledger = l.Cls;
  cleanups.push(a.cleanup, l.cleanup);
});

after(() => cleanups.forEach((c) => c && c()));

beforeEach(() => {
  world = newWorld();
});

// ── R12-G a ────────────────────────────────────────────────────────────────
test('R12-G a: readDrill chỉ nhận NGÀY LỊCH THẬT — 30/02, 29/02 năm không nhuận, 31/04, tháng 13, ngày 0 bị bỏ (kể cả khi có giờ phía sau)', () => {
  const drill = (value) => util.readDrill((k) => (k === 'date' ? value : null));
  assert.deepEqual(drill('2026-12-24'), { date: '2026-12-24' });
  assert.deepEqual(drill('2028-02-29'), { date: '2028-02-29' }, 'năm nhuận');
  assert.deepEqual(drill('2026-12-24T00:00:00'), { date: '2026-12-24' });
  for (const bad of ['2026-02-30', '2026-02-29', '2026-04-31', '2026-13-01', '2026-00-10', '2026-12-00', '2026-02-30T00:00:00', '2100-02-29']) {
    assert.equal(drill(bad), null, `${bad} không phải ngày thật ⇒ bỏ`);
  }
});

test('R12-G a: toDateOnly / dateOnlyToDate không đổi ngày không có thật thành ngày khác (30/02 không thành 02/03)', () => {
  assert.equal(util.toDateOnly('2026-02-30'), null);
  assert.equal(util.dateOnlyToDate('2026-02-30'), null, 'không cuộn sang 2026-03-02');
  assert.equal(util.toDateOnly('2026-03-02'), '2026-03-02');
  const d = util.dateOnlyToDate('2026-03-02');
  assert.deepEqual([d.getFullYear(), d.getMonth(), d.getDate()], [2026, 2, 2]);
  assert.equal(util.formatDmy('2026-02-30'), '', 'ngày sai không in thành chữ');
  assert.equal(util.formatDmy('2026-03-02'), '02/03/2026');
});

test('R12-G a: isCalendarDay — tháng 1–12, ngày theo tháng, năm nhuận chia 4 trừ 100 trừ khi chia 400, năm bé không bị đổi thành 19xx', () => {
  const c = util.isCalendarDay;
  assert.equal(c(2026, 1, 31), true);
  assert.equal(c(2026, 2, 28), true);
  assert.equal(c(2026, 2, 29), false);
  assert.equal(c(2024, 2, 29), true);
  assert.equal(c(1900, 2, 29), false);
  assert.equal(c(2000, 2, 29), true);
  assert.equal(c(2026, 6, 31), false);
  assert.equal(c(2026, 0, 1), false);
  assert.equal(c(2026, 13, 1), false);
  assert.equal(c(2026, 5, 0), false);
  assert.equal(c(99, 2, 29), false, 'năm 99 không nhuận (Date.UTC sẽ đổi thành 1999 — sai)');
  assert.equal(c(Number.NaN, 1, 1), false);
});

test('R12-G a nối dây: toDateOnly và dateOnlyToDate đều gọi isCalendarDay (một nơi quyết định ngày thật)', () => {
  const util_ = src('operations-report.util.ts');
  assert.match(/export function toDateOnly[\s\S]*?\n\}/.exec(util_)?.[0] ?? '', /isCalendarDay\(\+m\[1\], \+m\[2\], \+m\[3\]\)/);
  assert.match(/export function dateOnlyToDate[\s\S]*?\n\}/.exec(util_)?.[0] ?? '', /isCalendarDay\(\+m\[1\], \+m\[2\], \+m\[3\]\)/);
});

// ── R12-G b — Khách đến và đi ──────────────────────────────────────────────
const ROWS_ARRIVAL = [{ id: 1, tab: 'đến' }];
const ROWS_DEPARTURE = [{ id: 2, tab: 'đi' }, { id: 3, tab: 'đi' }];
const reply = (req, rows) => { req.subject.next(serverPage(rows)); req.subject.complete(); };

test('R12-G b: đổi sang thẻ Khách đi KHI lượt Xem còn bay ⇒ gửi lượt mới theo thẻ mới; phản hồi MUỘN của thẻ đến không đè thẻ đi', () => {
  const page = openPage(Arrival, world);
  page.view();
  assert.equal(world.requests.length, 1);
  assert.equal(world.requests[0].query.tab, 0, 'lượt đầu: Khách đến');
  assert.equal(page.busy, true, 'đang đọc — nút Xem khoá');

  page.selectSide(1);   // đổi thẻ NHANH, lượt đầu chưa về
  assert.equal(world.requests.length, 2, 'thẻ mới phải được đọc (trước sửa: view() bị khoá «đang đọc» nên KHÔNG có lượt thứ hai)');
  assert.equal(world.requests[1].query.tab, 1);
  assert.equal(page.applied.tab, 1, 'bộ lọc đã áp theo thẻ mới');
  assert.equal(page.filter.tab, 1);

  reply(world.requests[0], ROWS_ARRIVAL);   // phản hồi CŨ về sau
  assert.deepEqual(page.listData, [], 'lưới KHÔNG được ghi dữ liệu của thẻ cũ');
  assert.equal(page.result, null);

  reply(world.requests[1], ROWS_DEPARTURE);
  assert.deepEqual(page.listData, ROWS_DEPARTURE);
  assert.equal(page.isProcess.listDataTable, false);
  assert.equal(page.failedMessage, '');
});

test('R12-G b: phản hồi của thẻ mới về TRƯỚC, thẻ cũ về sau ⇒ vẫn là thẻ mới', () => {
  const page = openPage(Arrival, world);
  page.view();
  page.selectSide(1);
  reply(world.requests[1], ROWS_DEPARTURE);
  reply(world.requests[0], ROWS_ARRIVAL);
  assert.deepEqual(page.listData, ROWS_DEPARTURE);
  assert.equal(page.applied.tab, 1);
});

test('R12-G b: lượt của thẻ cũ LỖI về muộn ⇒ không bật cờ lỗi / câu lỗi của thẻ mới', () => {
  const page = openPage(Arrival, world);
  page.view();
  page.selectSide(1);
  world.requests[0].subject.error(new Error('timeout'));
  assert.equal(page.loadError, false);
  reply(world.requests[1], ROWS_DEPARTURE);
  assert.equal(page.loadError, false);
  assert.deepEqual(page.listData, ROWS_DEPARTURE);
});

test('R12-G b: đổi thẻ hai lần liền (đến → đi → đến) khi chưa có phản hồi nào ⇒ chỉ lượt SAU CÙNG hiện', () => {
  const page = openPage(Arrival, world);
  page.view();
  page.selectSide(1);
  page.selectSide(0);
  assert.deepEqual(world.requests.map((r) => r.query.tab), [0, 1, 0]);
  reply(world.requests[1], ROWS_DEPARTURE);
  reply(world.requests[0], [{ id: 9 }]);
  assert.deepEqual(page.listData, [], 'hai lượt đầu đã bị bỏ');
  reply(world.requests[2], ROWS_ARRIVAL);
  assert.deepEqual(page.listData, ROWS_ARRIVAL);
  assert.equal(page.applied.tab, 0);
});

test('R12-G b: chưa Xem ⇒ đổi thẻ KHÔNG đọc (UI-15-06-3); cùng thẻ ⇒ không đọc lại; «Xem» khi đang đọc vẫn bị khoá', () => {
  const page = openPage(Arrival, world);
  page.selectSide(1);
  assert.equal(world.requests.length, 0, 'chưa Xem ⇒ không chạy');
  assert.equal(page.filter.tab, 1);
  page.selectSide(0);
  page.view();
  assert.equal(world.requests.length, 1);
  page.view();
  assert.equal(world.requests.length, 1, 'Xem lần hai khi lượt trước còn bay bị khoá (nút Xem tắt) — chỉ đổi thẻ mới được đè');
  page.selectSide(0);
  assert.equal(world.requests.length, 1, 'cùng thẻ ⇒ không đọc lại');
});

test('R12-G b: đổi thẻ khi ô lọc lỗi (Tìm kiếm < 2 ký tự) ⇒ vẫn bị chặn như Xem, không gửi lượt nào thêm', () => {
  const page = openPage(Arrival, world);
  page.view();
  page.setField('keyword', 'a');   // ô lọc sai SAU khi Xem
  page.selectSide(1);
  assert.equal(world.requests.length, 1, 'restartView chỉ bỏ cờ «đang đọc», KHÔNG bỏ khoá ô lọc lỗi');
});

// ── R12-G b — Sổ công nợ (ba thẻ con) ─────────────────────────────────────
const GUEST_ROWS = [{ reservationId: 5, bookingReference: 'GL' }];

test('R12-G b: Sổ công nợ — đổi sang thẻ CHƯA Xem khi lượt Guest Ledger còn bay ⇒ phản hồi muộn (thành công hoặc lỗi) không đè thẻ mới', () => {
  for (const mode of ['success', 'error']) {
    world = newWorld();
    const page = openPage(Ledger, world);
    page.view();
    assert.equal(world.requests.length, 1);
    page.selectLedger(2);   // City Ledger — chưa Xem ⇒ không có lượt mới
    assert.equal(page.viewed, false);
    assert.equal(page.isProcess.listDataTable, false);
    if (mode === 'success') reply(world.requests[0], GUEST_ROWS); else world.requests[0].subject.error(new Error('boom'));
    assert.deepEqual(page.listData, [], `${mode}: lưới của thẻ mới không có dòng của thẻ cũ`);
    assert.equal(page.result, null, `${mode}: kết quả không bị ghi`);
    assert.equal(page.loadError, false, `${mode}: thẻ mới không bị bật cờ lỗi do lượt cũ`);
    assert.equal(page.failedMessage, '');
  }
});

test('R12-G b: Sổ công nợ — đi rồi quay lại thẻ đã Xem ⇒ chỉ lượt sau cùng hiện', () => {
  const page = openPage(Ledger, world);
  page.view();
  page.selectLedger(1);
  page.selectLedger(0);
  assert.equal(world.requests.length, 2, 'quay lại thẻ đã Xem ⇒ đọc lại bộ lọc đã áp của nó');
  reply(world.requests[0], [{ reservationId: 1 }]);
  assert.deepEqual(page.listData, [], 'lượt đầu đã bị bỏ');
  reply(world.requests[1], GUEST_ROWS);
  assert.deepEqual(page.listData, GUEST_ROWS);
});

test('R12-G b: đổi khách sạn khi lượt đang bay ⇒ phản hồi muộn bị bỏ (cả lỗi)', () => {
  const page = openPage(Arrival, world);
  page.view();
  world.roleContext.currentDepartment = 12;
  reply(world.requests[0], ROWS_ARRIVAL);
  assert.deepEqual(page.listData, []);
  world.roleContext.currentDepartment = 11;
  const page2 = openPage(Arrival, world);
  page2.view();
  world.roleContext.currentDepartment = 12;
  world.requests[1].subject.error(new Error('x'));
  assert.equal(page2.loadError, false);
  destroy(world);
});

test('R12-G b nối dây: selectSide dùng restartView; restartView giữ khoá quyền / ngữ cảnh / ô lọc nhưng bỏ cờ «đang đọc»; searchPageApi bỏ cả LỖI của lượt cũ', () => {
  const arrival = src('arrival/operations-report-arrival.component.ts');
  assert.match(arrival, /if \(plan\.rerun\) this\.restartView\(\);/);
  const base = src('parts/operations-report-page.base.ts');
  assert.match(base, /protected restartView\(\): void \{\s*if \(this\.blockKeyOf\(false\)\) return;\s*this\.runView\(\);\s*\}/);
  assert.match(base, /view\(\): void \{\s*if \(this\.viewBlockKey\) return;\s*this\.runView\(\);\s*\}/);
  assert.match(base, /get viewBlockKey\(\): string \| null \{ return this\.blockKeyOf\(this\.busy\); \}/);
  assert.match(base, /catchError\(\(err\) => \(mustStop\(this\.destroyed, turn, this\.turn, gen, this\.generation\) \? EMPTY : throwError\(\(\) => err\)\)\)/);
  assert.match(base, /private runView\(\): void \{\s*this\.generation\+\+;/);
});
