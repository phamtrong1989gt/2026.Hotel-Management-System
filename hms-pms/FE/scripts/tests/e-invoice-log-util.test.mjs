// =============================================================================
// e-invoice-log-util.test.mjs — canh HÀM THUẦN + nối dây của «Tra cứu hoá đơn điện tử» (src/app/features/main/e-invoice-log, #35 lượt FE; F-09-06):
//   (1) bộ lọc «Hoá đơn cần xem lại» (R-09-06-10): Không lọc xoá cả bốn khoá, Ngày D chỉ cho loại 1 / 3, hai mốc ký chỉ cho loại 1, mốc đầu sau mốc cuối là lỗi;
//   (2) nút «Xem nội dung» chỉ khi có payload VÀ có quyền (R-09-06-3, 23); Action 7 / 8 chỉ khối Tóm tắt (R-09-06-24);
//   (3) tab Bill: cần ít nhất một mã, mã giao dịch là số nguyên dương (R-09-06-28); (4) đổi khách sạn: chỉ phản ứng khi khách sạn THẬT SỰ đổi (A-145);
//   (5) nối dây: route `e-invoice-log` (= RouterLink sso-119) + ô lọc cột có `param` đúng khoá BE (lessons #23).
//   Giới hạn nói thẳng: KHÔNG dựng component / gọi BE. Đột biến thử trên BẢN SAO: đặt `EINVOICE_LOG_FE_DIR`.
//   Chạy: `node --test scripts/tests/e-invoice-log-util.test.mjs`.
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import { APP, loadTs } from './_ts-loader.mjs';

const DIR = process.env.EINVOICE_LOG_FE_DIR || join(APP, 'features', 'main', 'e-invoice-log');
// Lệnh BE (đối chiếu khoá `param` của FE — sửa vòng 2 mục 7); đột biến: đặt EINVOICE_LOG_BE_CMD_DIR tới bản sao.
const BE_CMD = process.env.EINVOICE_LOG_BE_CMD_DIR || join(APP, '..', '..', '..', 'BE', 'Modules', 'App.Modules.PMS', 'Application', 'Command');
let u;
const cleanups = [];

before(async () => {
  const util = await loadTs(join(DIR, 'e-invoice-log.util.ts'));
  u = util.mod;
  cleanups.push(util.cleanup);
});
after(() => cleanups.forEach((c) => c?.()));

test('«Hoá đơn cần xem lại»: Không lọc ⇒ xoá cả bốn khoá, giữ khoá khác; KHÔNG sửa params vào', () => {
  const params = { pageIndex: 1, nightCheckFilter: 1, nightCheckDate: '2026-12-01', signedFrom: 'a', signedTo: 'b', buyer: 'ABC' };
  const next = u.applyNightCheck(params, { nightCheckFilter: 0, nightCheckDate: '2026-12-02', signedFrom: 'x', signedTo: 'y' });
  assert.deepEqual(next, { pageIndex: 1, buyer: 'ABC' });
  assert.equal(params.nightCheckFilter, 1, 'params gốc không đổi');
});

test('«Hoá đơn cần xem lại»: loại 1 mang ngày D + hai mốc; loại 2 không ngày, không mốc; loại 3 chỉ ngày D', () => {
  const v = { nightCheckDate: '2026-12-01', signedFrom: '2026-12-01T00:00:00', signedTo: '2026-12-02T00:00:00' };
  assert.deepEqual(u.applyNightCheck({}, { nightCheckFilter: 1, ...v }), { nightCheckFilter: 1, ...v });
  assert.deepEqual(u.applyNightCheck({}, { nightCheckFilter: 2, ...v }), { nightCheckFilter: 2 });
  assert.deepEqual(u.applyNightCheck({}, { nightCheckFilter: 3, ...v }), { nightCheckFilter: 3, nightCheckDate: '2026-12-01' });
  assert.equal(u.nightCheckActive({ nightCheckFilter: '2' }), true);
  assert.equal(u.nightCheckActive({ nightCheckFilter: 0 }), false);
  assert.equal(u.nightCheckActive({}), false);
});

test('Mốc ký: đầu sau cuối ⇒ lỗi; bằng nhau / thiếu một đầu ⇒ hợp lệ', () => {
  assert.equal(u.signedRangeInvalid('2026-12-02T00:00:00', '2026-12-01T23:59:59'), true);
  assert.equal(u.signedRangeInvalid('2026-12-01T00:00:00', '2026-12-01T00:00:00'), false);
  assert.equal(u.signedRangeInvalid(null, '2026-12-01T00:00:00'), false);
});

test('Xem nội dung: cần CẢ payload và quyền; Action 7 / 8 chỉ Tóm tắt', () => {
  assert.equal(u.canViewPayload({ hasPayload: true }, true), true);
  assert.equal(u.canViewPayload({ hasPayload: true }, false), false, 'không quyền ⇒ không có nút');
  assert.equal(u.canViewPayload({ hasPayload: false }, true), false, 'không payload ⇒ không có nút');
  assert.equal(u.isSummaryOnly(7), true);
  assert.equal(u.isSummaryOnly(8), true);
  assert.equal(u.isSummaryOnly(1), false);
});

test('Tab Bill: cần ít nhất một mã; mã giao dịch phải là số nguyên dương', () => {
  assert.equal(u.lockLookup('  ', ''), null);
  assert.deepEqual(u.lockLookup(' BK-1 ', ''), { bookingReference: 'BK-1', transactionId: null });
  assert.deepEqual(u.lockLookup('', '123'), { bookingReference: null, transactionId: 123 });
  assert.equal(u.lockLookup('', '12a'), null);
  assert.equal(u.lockLookup('', '-5'), null);
});

test('Đổi ngữ cảnh: chỉ đóng hộp khi khách sạn THẬT SỰ đổi (A-145); dừng sau await khi màn đã đóng', () => {
  assert.equal(u.hotelReallyChanged('account', false, 7, 7), false, 'làm mới cùng khách sạn không đóng');
  assert.equal(u.hotelReallyChanged('account', false, 7, 8), true);
  assert.equal(u.hotelReallyChanged('catalog', false, 7, 8), false);
  assert.equal(u.hotelReallyChanged('account', true, 7, 8), false, 'hộp đã đóng');
  assert.equal(u.mustStop(false, 3, 3), false);
  assert.equal(u.mustStop(true, 3, 3), true);
  assert.equal(u.mustStop(false, 3, 4), true);
});

test('Quyền fail-closed: controller đã khai mà thiếu khoá ⇒ khoá không ai có; chưa khai ⇒ giữ nguyên', () => {
  const rk = u.failClosedRoleKeys({ Index: 11 }, true, ['Index', 'ViewPayload']);
  assert.equal(rk.Index, 11);
  assert.equal(rk.ViewPayload, '__no-role-ViewPayload__');
  assert.deepEqual(u.failClosedRoleKeys({}, false, ['Index']), {});
});

test('Nối dây: route = RouterLink sso-119; ô lọc cột gửi đúng khoá BE (lessons #23)', () => {
  const routes = readFileSync(join(APP, 'features', 'main', 'main.routes.ts'), 'utf8');
  for (const p of ["path: 'e-invoice-log'", "path: 'e-invoice-log/logs'", "path: 'e-invoice-log/locks'"]) assert.ok(routes.includes(p), p);
  const m1 = readFileSync(join(DIR, 'e-invoice-log.component.ts'), 'utf8');
  for (const p of ["param: 'invoiceNumber'", "param: 'buyer'", "param: 'invoiceDate'", "param: 'bookingReference'", "param: 'providerEnvironment'", "param: 'invoiceType'"]) assert.ok(m1.includes(p), p);
  const m3 = readFileSync(join(DIR, 'logs', 'e-invoice-log-logs.component.ts'), 'utf8');
  for (const p of ["param: 'created'", "param: 'invoiceNumber'", "param: 'action'", "param: 'isSuccess'"]) assert.ok(m3.includes(p), p);
  assert.match(m3, /show: \(el: EInvoiceProviderLogListItemDTO\) => canViewPayload\(el, this\.hasRole\(this\.roleKey\['ViewPayload'\]\)\)/, 'nút Xem nội dung theo quyền ViewPayload');
});

test('Ngày D đổi ⇒ hai mốc ký đi theo ngày mới khi còn là mốc mặc định; đã tự sửa ⇒ giữ (R-09-06-10)', () => {
  assert.deepEqual(u.dayBounds('2026-12-03T00:00:00'), { signedFrom: '2026-12-03T00:00:00', signedTo: '2026-12-04T00:00:00' });
  assert.deepEqual(u.dayBounds('2026-12-31'), { signedFrom: '2026-12-31T00:00:00', signedTo: '2027-01-01T00:00:00' }, 'qua năm');
  assert.deepEqual(u.dayBounds(null), { signedFrom: null, signedTo: null });
  const d3 = u.dayBounds('2026-12-03');
  assert.deepEqual(u.followDay(d3, '2026-12-03', '2026-12-05'), { signedFrom: '2026-12-05T00:00:00', signedTo: '2026-12-06T00:00:00' }, 'mốc mặc định đi theo ngày');
  assert.deepEqual(u.followDay({ signedFrom: null, signedTo: null }, null, '2026-12-05'), { signedFrom: '2026-12-05T00:00:00', signedTo: '2026-12-06T00:00:00' }, 'mốc trống ⇒ điền');
  const edited = { signedFrom: '2026-12-03T06:00:00', signedTo: '2026-12-04T00:00:00' };
  assert.deepEqual(u.followDay(edited, '2026-12-03', '2026-12-05'), edited, 'đã tự sửa ⇒ giữ');
  const dialog = readFileSync(join(DIR, 'night-check', 'e-invoice-log-night-check.component.ts'), 'utf8');
  assert.match(dialog, /followDay\(/, 'hộp M7 dùng followDay khi đổi Ngày D');
  assert.match(dialog, /reset\(\): void \{[\s\S]*?this\.previousDay = day;[\s\S]*?\n  \}/, '«Đặt lại» cập nhật ngày trước ⇒ lần đổi Ngày D sau vẫn kéo mốc');
  assert.deepEqual(u.followDay(u.dayBounds('2026-12-01'), '2026-12-01', '2026-12-02'), u.dayBounds('2026-12-02'), 'sau Đặt lại: mốc mặc định của D mới');
});

test('Hàng tab: thiếu quyền LogIndex / Locks ⇒ ẩn tab tương ứng (fail-closed)', () => {
  assert.deepEqual(u.visibleTabPages({ index: true, logs: true, locks: true }), ['invoices', 'logs', 'locks']);
  assert.deepEqual(u.visibleTabPages({ index: true, logs: false, locks: true }), ['invoices', 'locks']);
  assert.deepEqual(u.visibleTabPages({ index: true, logs: true, locks: false }), ['invoices', 'logs']);
  const tabs = readFileSync(join(DIR, 'parts', 'e-invoice-log-tabs.component.ts'), 'utf8');
  assert.match(tabs, /visibleTabPages\(this\.can\)/, 'hàng tab lọc theo quyền');
  assert.match(tabs, /can: \{ index: boolean; logs: boolean; locks: boolean \} = \{ index: false, logs: false, locks: false \}/, 'mặc định fail-closed');
  const pages = { invoices: 'e-invoice-log.component.html', logs: 'logs/e-invoice-log-logs.component.html', locks: 'locks/e-invoice-log-locks.component.html' };
  for (const [p, file] of Object.entries(pages)) assert.ok(readFileSync(join(DIR, file), 'utf8').includes('[can]="tabAccess"'), `tab ${p} truyền quyền`);
});

/** Thuộc tính public của một lệnh BE (chữ thường). */
function commandProps(file) {
  const src = readFileSync(join(BE_CMD, file), 'utf8');
  return new Set([...src.matchAll(/public\s+[\w<>?,\s]+?\s+(\w+)\s*\{\s*get;/g)].map((m) => m[1].toLowerCase()));
}

/** Khoá `param` của ô lọc cột trong một tệp FE: [khoá, là khoảng ngày]. */
function findParams(file) {
  const src = readFileSync(join(DIR, file), 'utf8');
  return [...src.matchAll(/find:\s*\{((?:[^{}]|\{[^{}]*\})*?)param:\s*'(\w+)'/g)].map((m) => [m[2], /findDateRange\(\)/.test(m[1])]);
}

test('Khoá lọc FE ⊆ thuộc tính Command BE (không phân biệt hoa thường; khoảng ngày ⇒ <param>From / To) — lessons #23', () => {
  const cases = [
    ['e-invoice-log.component.ts', 'EInvoiceLogSearchPagedCommand.cs', ['status', 'retentionExpired', 'nightCheckFilter', 'nightCheckDate', 'signedFrom', 'signedTo']],
    ['logs/e-invoice-log-logs.component.ts', 'EInvoiceProviderLogSearchCommand.cs', ['eInvoiceId']],
    ['locks/e-invoice-log-locks.component.ts', 'EInvoiceLockSearchCommand.cs', ['bookingReference', 'transactionId']],
  ];
  for (const [fe, be, extra] of cases) {
    const props = commandProps(be);
    assert.ok(props.size > 0, `${be}: đọc được thuộc tính`);
    const found = findParams(fe);
    if (!fe.startsWith('locks/')) assert.ok(found.length >= 4, `${fe}: có ô lọc cột`);
    for (const [param, range] of found) {
      for (const k of range ? [param + 'From', param + 'To'] : [param]) assert.ok(props.has(k.toLowerCase()), `${fe}: khoá ${k} không có ở ${be}`);
    }
    for (const k of extra) assert.ok(props.has(k.toLowerCase()), `${fe}: khoá ${k} không có ở ${be}`);
  }
});
