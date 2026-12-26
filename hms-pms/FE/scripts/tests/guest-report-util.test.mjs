// =============================================================================
// guest-report-util.test.mjs — canh HÀM THUẦN của module Báo cáo khách #48 (src/app/features/main/guest-report/guest-report.util.ts):
//   (1) ngày `yyyy-MM-dd` ↔ Date, «dd/MM/yyyy», số ngày của khoảng; (2) bộ lọc mặc định đầu tháng chứa D … D (R-15-14-6), Loại thanh toán mặc định cả bốn (R-15-18-9);
//   (3) lỗi bộ lọc ĐÚNG thứ tự máy chủ (trống → thứ tự → quá D → quá 366) rồi ô riêng: Loại ≥ 1, Ca nguyên dương (bỏ qua khi «Chỉ không gắn ca»), ô tìm ≤ 50, Người ghi ≤ 100 — kèm biên;
//   (4) khoá Xem / Xuất / In (bảng rỗng KHÔNG khoá); (5) tham số GET đúng tên thuộc tính Query BE, danh sách nối DẤU PHẨY «1,2» (A-131), rỗng không gửi, mốc đọc chỉ ở F-15-17 / 18; Loại rỗng vẫn gửi
//   (máy chủ báo KIND_REQUIRED, không lặng lẽ «mọi loại»); (6) thân Xuất / In ĐỦ 17 trường (lessons #13), ô của báo cáo khác về trung tính; (7) lật trang F-15-19 cắt đúng mã đơn (≤ 100);
//   (8) mở hộp chi tiết chỉ khi có quyền Detail + đơn có giao dịch; (9) câu vượt trần (dấu chấm vi-VN) ⇒ dải g-note; chỉ số null ⇒ «—»; (10) đổi khách sạn ⇒ dừng; quyền FAIL-CLOSED; ô Dịch vụ theo ô Loại.
//   Giới hạn: KHÔNG dựng component / gọi BE. Đột biến thử trên BẢN SAO: đặt `GUEST_REPORT_FE_DIR` (thư mục module FE bản sao).
//   Chạy: `node --test scripts/tests/guest-report-util.test.mjs` hoặc `npm run check:unit`.
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { join } from 'node:path';
import { APP, loadTs } from './_ts-loader.mjs';

const DIR = process.env.GUEST_REPORT_FE_DIR || join(APP, 'features', 'main', 'guest-report');
let u;
let m;
const cleanups = [];

before(async () => {
  const util = await loadTs(join(DIR, 'guest-report.util.ts'));
  const model = await loadTs(join(DIR, 'guest-report.model.ts'));
  u = util.mod;
  m = model.mod;
  cleanups.push(util.cleanup, model.cleanup);
});

after(() => cleanups.forEach((c) => c && c()));

const ctx = (over = {}) => ({ systemDate: '2026-11-21T00:00:00', monthStart: '2026-11-01T00:00:00', roomTypes: [], serviceTypes: [], revenueServices: [], paymentServices: [], ...over });
const K = () => m.GUEST_REPORT_KIND;
const f = (over = {}) => ({ ...u.emptyFilter(), fromDate: '2026-11-18', toDate: '2026-11-21', ...over });
const D = '2026-11-21';

test('ngày: Date / ISO ⇒ yyyy-MM-dd; sai ⇒ null; dd/MM/yyyy; số ngày cả hai đầu', () => {
  assert.equal(u.toDateOnly(new Date(2026, 0, 5, 23, 59)), '2026-01-05');
  assert.equal(u.toDateOnly('2026-11-21T00:00:00'), '2026-11-21');
  assert.equal(u.toDateOnly('21/11/2026'), null);
  assert.equal(u.toDateOnly(new Date('x')), null);
  assert.equal(u.formatDmy('2026-11-21'), '21/11/2026');
  assert.equal(u.formatDmy(null), '');
  assert.equal(u.rangeDays('2026-11-18', '2026-11-21'), 4);
  assert.equal(u.rangeDays('2024-01-01', '2024-12-31'), 366);
  assert.equal(u.dateOnlyToDate('2026-02-28').getDate(), 28);
});

test('bộ lọc mặc định: đầu tháng chứa D … D; Loại thanh toán cả bốn; MonthStart trống ⇒ tự tính ngày 01; chưa có D ⇒ ngày trống', () => {
  const d = u.defaultFilter(K().Orders, ctx());
  assert.equal(d.fromDate, '2026-11-01');
  assert.equal(d.toDate, D);
  assert.deepEqual(d.paymentKinds, [0, 1, 2, 3]);
  assert.equal(d.basisMode, 0);
  assert.equal(d.orderStatus, 0);
  assert.equal(u.defaultFilter(K().StayLength, ctx({ monthStart: null })).fromDate, '2026-11-01');
  const none = u.defaultFilter(K().StayLength, ctx({ systemDate: null, monthStart: null }));
  assert.equal(none.fromDate, null);
  assert.equal(none.toDate, null);
  // mảng mặc định là BẢN SAO (sửa bộ lọc không làm hỏng hằng)
  d.paymentKinds.push(9);
  assert.deepEqual(m.PAYMENT_KINDS, [0, 1, 2, 3]);
});

test('lỗi khoảng ngày theo đúng thứ tự máy chủ + biên 366 / 367', () => {
  assert.equal(u.filterError(K().GuestsByNationality, f({ fromDate: null }), D), 'DATE_REQUIRED');
  assert.equal(u.filterError(K().GuestsByNationality, f({ fromDate: '2026-11-22', toDate: '2026-11-21' }), D), 'DATE_ORDER');
  assert.equal(u.filterError(K().GuestsByNationality, f({ toDate: '2026-11-22' }), D), 'DATE_AFTER_SYSTEM');
  assert.equal(u.filterError(K().GuestsByNationality, f({ fromDate: '2025-11-20', toDate: D }), D), 'RANGE_TOO_LONG', '367 ngày');
  assert.equal(u.filterError(K().GuestsByNationality, f({ fromDate: '2025-11-21', toDate: D }), D), null, '366 ngày');
  // khoảng ngày được kiểm TRƯỚC ô riêng
  assert.equal(u.filterError(K().GuestPayments, f({ fromDate: null, paymentKinds: [] }), D), 'DATE_REQUIRED');
});

test('ô riêng: Loại ≥ 1 · Ca nguyên dương (bỏ qua khi chỉ không gắn ca) · ô tìm ≤ 50 · Người ghi ≤ 100 · Số phòng ≤ 50', () => {
  assert.equal(u.filterError(K().GuestPayments, f({ paymentKinds: [] }), D), 'KIND_REQUIRED');
  assert.equal(u.filterError(K().GuestPayments, f({ shiftId: 0 }), D), 'SHIFT_INVALID');
  assert.equal(u.filterError(K().GuestPayments, f({ shiftId: -3 }), D), 'SHIFT_INVALID');
  assert.equal(u.filterError(K().GuestPayments, f({ shiftId: 1.5 }), D), 'SHIFT_INVALID');
  assert.equal(u.filterError(K().GuestPayments, f({ shiftId: Number.NaN }), D), 'SHIFT_INVALID');
  assert.equal(u.filterError(K().GuestPayments, f({ shiftId: 2_147_483_648 }), D), 'SHIFT_INVALID');
  assert.equal(u.filterError(K().GuestPayments, f({ shiftId: 2_147_483_647 }), D), null);
  assert.equal(u.filterError(K().GuestPayments, f({ shiftId: 0, unassignedShiftOnly: true }), D), null);
  assert.equal(u.filterError(K().GuestPayments, f({ keyword: 'x'.repeat(51) }), D), 'KEYWORD_TOO_LONG');
  assert.equal(u.filterError(K().GuestPayments, f({ keyword: ` ${'x'.repeat(50)} ` }), D), null, 'cắt khoảng trắng hai đầu');
  assert.equal(u.filterError(K().ServiceUsage, f({ keyword: 'x'.repeat(51) }), D), 'KEYWORD_TOO_LONG');
  assert.equal(u.filterError(K().ServiceUsage, f({ createdUserIds: Array.from({ length: 101 }, (_, i) => i + 1) }), D), 'TOO_MANY_USERS');
  assert.equal(u.filterError(K().ServiceUsage, f({ createdUserIds: Array.from({ length: 100 }, (_, i) => i + 1) }), D), null);
  assert.equal(u.filterError(K().Orders, f({ roomCode: 'x'.repeat(51) }), D), 'KEYWORD_TOO_LONG');
  // ô của báo cáo khác KHÔNG chặn báo cáo này
  assert.equal(u.filterError(K().StayLength, f({ paymentKinds: [], shiftId: 0 }), D), null);
  assert.equal(u.toIntOrNull(''), null);
  assert.equal(u.toIntOrNull(' 12 '), 12);
  assert.ok(Number.isNaN(u.toIntOrNull('abc')));
});

test('khoá Xem / Xuất / In: lý do đầu tiên; bảng rỗng KHÔNG khoá', () => {
  const ok = { hasIndex: true, contextState: 'ready', ctx: ctx(), filterError: null, running: false };
  assert.equal(u.viewBlock({ ...ok, hasIndex: false }), 'noRole');
  assert.equal(u.viewBlock({ ...ok, contextState: 'loading' }), 'loadingContext');
  assert.equal(u.viewBlock({ ...ok, contextState: 'failed' }), 'noContext');
  assert.equal(u.viewBlock({ ...ok, ctx: ctx({ systemDate: null }) }), 'noSystemDate');
  assert.equal(u.viewBlock({ ...ok, filterError: 'DATE_ORDER' }), 'filter');
  assert.equal(u.viewBlock({ ...ok, running: true }), 'running');
  assert.equal(u.viewBlock(ok), null);
  assert.equal(u.outputBlock(false, false, false), 'notViewed');
  assert.equal(u.outputBlock(true, true, false), 'failed');
  assert.equal(u.outputBlock(true, false, true), 'running');
  assert.equal(u.outputBlock(true, false, false), null);
});

test('tham số GET: tên Query BE; danh sách «1,2»; rỗng không gửi; mốc đọc chỉ F-15-17 / 18; Loại rỗng vẫn gửi', () => {
  const q15 = u.buildQuery(K().CancelNoShow, f({ viewMode: 1, basisMode: 1, roomTypeIds: [3, 1] }), 2, 20);
  assert.deepEqual(q15, { pageIndex: 2, pageSize: 20, fromDate: '2026-11-18', toDate: D, viewMode: 1, basisMode: 1, roomTypeIds: '3,1' });
  assert.equal(u.buildQuery(K().StayLength, f(), 1, 50).roomTypeIds, undefined);
  const q17 = u.buildQuery(K().ServiceUsage, f({ serviceTypeIds: [4], serviceIds: [7, 8], createdUserIds: [2], keyword: ' BK-1 ', includeCancelled: true }), 1, 50, 99);
  assert.deepEqual(q17, { pageIndex: 1, pageSize: 50, fromDate: '2026-11-18', toDate: D, serviceTypeIds: '4', serviceIds: '7,8', createdUserIds: '2', keyword: 'BK-1', includeCancelled: true, readMark: 99 });
  assert.equal(u.buildQuery(K().ServiceUsage, f(), 1, 50).readMark, undefined, 'lần gọi đầu KHÔNG mốc');
  assert.equal(u.buildQuery(K().ServiceUsage, f(), 2, 50, 0).readMark, 0, 'mốc 0 (khách sạn chưa có giao dịch) vẫn gửi khi lật trang — review #48 major 1');
  const q18 = u.buildQuery(K().GuestPayments, f({ paymentKinds: [2], shiftId: 7 }), 1, 50, 5);
  assert.equal(q18.paymentKinds, '2');
  assert.equal(q18.shiftId, 7);
  assert.equal(q18.readMark, 5);
  assert.equal(u.buildQuery(K().GuestPayments, f({ paymentKinds: [] }), 1, 50).paymentKinds, '', 'Loại rỗng vẫn gửi ⇒ máy chủ KIND_REQUIRED');
  const q18b = u.buildQuery(K().GuestPayments, f({ shiftId: 7, unassignedShiftOnly: true }), 1, 50);
  assert.equal(q18b.shiftId, undefined);
  assert.equal(q18b.unassignedShiftOnly, true);
  const q19 = u.buildQuery(K().Orders, f({ basisMode: 2, orderStatus: 1, partnerIds: [5, 6], roomCode: ' 103 ' }), 1, 50, 77);
  assert.deepEqual(q19, { pageIndex: 1, pageSize: 50, fromDate: '2026-11-18', toDate: D, basisMode: 2, orderStatus: 1, partnerIds: '5,6', roomCode: '103' });
  assert.equal(u.buildQuery(K().GuestsByNationality, f({ viewMode: 1 }), 1, 50).viewMode, 1);
});

test('thân Xuất / In: ĐỦ 17 trường; ô báo cáo khác về trung tính; mảng là BẢN SAO', () => {
  const applied = f({ viewMode: 1, basisMode: 1, roomTypeIds: [1], serviceTypeIds: [2], serviceIds: [3], createdUserIds: [4], paymentKinds: [2], partnerIds: [5], keyword: ' k ', roomCode: '103', shiftId: 7,
    unassignedShiftOnly: false, includeCancelled: true, orderStatus: 2 });
  const keys = ['report', 'fromDate', 'toDate', 'viewMode', 'basisMode', 'roomTypeIds', 'serviceTypeIds', 'serviceIds', 'createdUserIds', 'paymentKinds', 'partnerIds', 'keyword', 'roomCode', 'shiftId',
    'unassignedShiftOnly', 'includeCancelled', 'orderStatus'];
  for (const kind of Object.values(K())) assert.deepEqual(Object.keys(u.buildOutputCommand(kind, applied)).sort(), [...keys].sort());
  const pay = u.buildOutputCommand(K().GuestPayments, applied);
  assert.deepEqual([pay.report, pay.paymentKinds, pay.shiftId, pay.keyword, pay.includeCancelled, pay.serviceIds, pay.roomTypeIds, pay.orderStatus, pay.viewMode], [4, [2], 7, 'k', true, [3], [], 0, 0]);
  const stay = u.buildOutputCommand(K().StayLength, applied);
  assert.deepEqual([stay.roomTypeIds, stay.paymentKinds, stay.keyword, stay.includeCancelled, stay.basisMode], [[1], [0, 1, 2, 3], null, false, 0]);
  const orders = u.buildOutputCommand(K().Orders, applied);
  assert.deepEqual([orders.basisMode, orders.orderStatus, orders.partnerIds, orders.roomCode, orders.serviceIds], [1, 2, [5], '103', []]);
  assert.equal(u.buildOutputCommand(K().GuestPayments, { ...applied, unassignedShiftOnly: true }).shiftId, null);
  assert.notEqual(pay.paymentKinds, applied.paymentKinds, 'bản sao — đổi ô sau khi Xem không đổi lệnh');
});

test('F-15-19: lật trang cắt đúng mã đơn đã sắp (≤ 100); mở hộp chi tiết chỉ khi có quyền Detail + đơn có giao dịch', () => {
  const ids = Array.from({ length: 250 }, (_, i) => i + 1);
  assert.deepEqual(u.orderPageIds(ids, 1, 50).slice(0, 2), [1, 2]);
  assert.deepEqual(u.orderPageIds(ids, 3, 100).length, 50);
  assert.equal(u.orderPageIds(ids, 3, 100)[0], 201);
  assert.equal(u.orderPageIds(ids, 1, 500).length, 100, 'không quá 100 mã một lần');
  assert.deepEqual(u.orderPageIds(ids, 9, 100), []);
  const row = { reservationId: 5, hasTransactions: true };
  assert.equal(u.canOpenOrder(row, true), true);
  assert.equal(u.canOpenOrder(row, false), false);
  assert.equal(u.canOpenOrder({ ...row, hasTransactions: false }, true), false);
  assert.equal(u.canOpenOrder({ ...row, reservationId: 0 }, true), false, 'hàng Tổng');
});

test('vượt trần ⇒ dải g-note (dấu chấm vi-VN); chỉ số null ⇒ «—»; 0 vẫn «0»', () => {
  assert.equal(u.isLimitMessage('Kết quả vượt 50.000 dòng, hãy thu hẹp bộ lọc'), true);
  assert.equal(u.isLimitMessage('Kết quả vượt 2.000 dòng, hãy thu hẹp bộ lọc'), true);
  assert.equal(u.isLimitMessage('Không ghi được nhật ký thao tác, vui lòng thử lại.'), false);
  assert.equal(u.metricText(null, String), '—');
  assert.equal(u.metricText(0, String), '0');
  assert.equal(u.metricText(Number.NaN, String), '—');
});

test('đổi khách sạn / lượt mới ⇒ dừng; quyền FAIL-CLOSED; ô lọc: nhãn Ngừng sử dụng, ô Dịch vụ theo ô Loại, toIds đọc chuỗi «1,2»', () => {
  assert.equal(u.mustStop(false, 'a', 'a', 1, 1), false);
  assert.equal(u.mustStop(true, 'a', 'a', 1, 1), true);
  assert.equal(u.mustStop(false, 'a', 'b', 1, 1), true);
  assert.equal(u.mustStop(false, 'a', 'a', 1, 2), true);
  const keys = u.failClosedRoleKeys({ Index: 'k1' }, true, m.GUEST_REPORT_ROLE_ACTIONS);
  assert.equal(keys.Index, 'k1');
  assert.match(keys.Detail, /^__no-role-Detail__$/);
  assert.equal(u.failClosedRoleKeys({}, false, ['Index']).Index, undefined, 'chưa khai controller ⇒ để lõi quyết');
  const opts = [{ id: 1, code: 'A', name: 'Ăn', status: true, parentId: 10 }, { id: 2, code: 'B', name: 'B', status: false, parentId: 11 }];
  assert.deepEqual(u.toChoices(opts, 'Ngừng sử dụng'), [{ id: 1, name: 'A · Ăn' }, { id: 2, name: 'B (Ngừng sử dụng)' }]);
  assert.deepEqual(u.toChoices(opts, 'x', [11]).map((o) => o.id), [2]);
  assert.deepEqual(u.keepIds([1, 2, 3], [{ id: 2 }]), [2]);
  assert.deepEqual(u.toIds('7, 12,x'), [7, 12]);
  assert.deepEqual(u.toIds(['3', 4]), [3, 4]);
  assert.deepEqual(u.toIds(null), []);
  assert.equal(u.sttOffset(2, 50), 50);
  assert.deepEqual(u.toListEnvelope(null, 3), { status: true, data: [], totalRecord: 0, page: 3 });
});

test('dayRangeFilter (`?date=` của Dashboard): Từ = Đến = ngày đó, giữ ô lọc khác; trống / sai dạng / ngày không có thật ⇒ null', () => {
  const base = f({ keyword: 'A1' });
  assert.deepEqual(u.dayRangeFilter(base, '2026-11-19'), { ...base, fromDate: '2026-11-19', toDate: '2026-11-19' });
  for (const bad of [null, '', '19/11/2026', '2026-02-30', '2026-13-01']) assert.equal(u.dayRangeFilter(base, bad), null, String(bad));
});
