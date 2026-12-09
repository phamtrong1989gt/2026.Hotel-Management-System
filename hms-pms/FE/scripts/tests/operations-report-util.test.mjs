// =============================================================================
// operations-report-util.test.mjs — canh HÀM THUẦN của module Báo cáo vận hành #47 (src/app/features/main/operations-report/operations-report.util.ts):
//   (1) ngày `yyyy-MM-dd` ↔ Date, «dd/MM/yyyy», số ngày của khoảng; (2) bộ lọc mặc định theo báo cáo (ngày do GetContext tính — R-15-05-28, R-15-06-6, R-15-07-6, R-15-09-6, R-15-10-6, R-15-12-6);
//   (3) lỗi bộ lọc ĐÚNG thứ tự máy chủ (trống → thứ tự → quá D → quá 366 ngày; từ khoá 2–100; Kho ≤ 100) + biên 366 / 367 / 1 / 2 / 100 / 101 ký tự; City Ledger sau D KHÔNG chặn;
//   (4) khoá Xem / Xuất / In (rỗng KHÔNG khoá); Dashboard không Xuất / In; Kiểm soát nội bộ không In;
//   (5) tham số GET đúng tên thuộc tính Query của BE, danh sách nối DẤU PHẨY «1,2» (A-131 mục 1), rỗng / null không gửi; thân lệnh Xuất / In ĐỦ 15 trường (lessons #13), trường báo cáo khác về trung tính;
//   (6) điều kiện mở M2 / M3 / M5 / M8 + tham số của hộp dùng bộ lọc ĐÃ ÁP (lessons #14); (7) chỉ số null ⇒ «—», 0 vẫn «0» (không «0%»); (8) câu vượt trần ⇒ dải g-note;
//   (9) trạng thái số liệu / tông cảnh báo tồn; (10) đổi khách sạn giữa chừng ⇒ dừng (lessons #25); quyền FAIL-CLOSED; nhãn ô lọc; Folio sổ quỹ chung = 0.
//   Giới hạn nói thẳng: KHÔNG dựng component / gọi BE / xem trình duyệt. Đột biến thử trên BẢN SAO: đặt `OPERATIONS_REPORT_FE_DIR` (thư mục module FE bản sao).
//   Chạy: `node --test scripts/tests/operations-report-util.test.mjs` hoặc `npm run check:unit`.
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { join } from 'node:path';
import { APP, loadTs } from './_ts-loader.mjs';

const DIR = process.env.OPERATIONS_REPORT_FE_DIR || join(APP, 'features', 'main', 'operations-report');
let u;
let m;
const cleanups = [];

before(async () => {
  const util = await loadTs(join(DIR, 'operations-report.util.ts'));
  const model = await loadTs(join(DIR, 'operations-report.model.ts'));
  u = util.mod;
  m = model.mod;
  cleanups.push(util.cleanup, model.cleanup);
});

after(() => cleanups.forEach((c) => c && c()));

const ctx = (over = {}) => ({
  systemDate: '2026-12-01T00:00:00', flashDate: '2026-11-30T00:00:00', monthStart: '2026-12-01T00:00:00', internalControlFrom: '2026-10-01T00:00:00',
  pageSizes: [20, 50, 100], defaultPageSize: 50, exportLimit: 50000, printLimit: 2000, roomTypes: [], warehouses: [], ...over,
});
const K = () => m.OPERATIONS_REPORT_KIND;
const f = (over = {}) => ({ ...u.emptyFilter(), ...over });
const D = '2026-12-01';

test('ngày: Date / ISO ⇒ yyyy-MM-dd; sai ⇒ null; dd/MM/yyyy; số ngày cả hai đầu', () => {
  assert.equal(u.toDateOnly(new Date(2026, 0, 5, 23, 59)), '2026-01-05');
  assert.equal(u.toDateOnly('2026-12-01T00:00:00'), '2026-12-01');
  assert.equal(u.toDateOnly('01/12/2026'), null);
  assert.equal(u.toDateOnly(new Date('x')), null);
  assert.equal(u.formatDmy('2026-12-01'), '01/12/2026');
  assert.equal(u.formatDmy(null), '');
  assert.equal(u.rangeDays('2026-11-29', '2026-12-01'), 3);
  assert.equal(u.rangeDays('2024-01-01', '2024-12-31'), 366);
  assert.equal(u.dateOnlyToDate('2026-02-28').getDate(), 28);
});

test('bộ lọc mặc định theo báo cáo: City Ledger Đến ngày = D · Khách đến D + trạng thái mặc định · Báo cáo nhanh FlashDate · Tồn kho đầu tháng … D · Dashboard D · Kiểm soát nội bộ 3 tháng … D', () => {
  assert.equal(u.defaultFilter(K().CityLedger, ctx()).asOfDate, D);
  const a = u.defaultFilter(K().ArrivalDeparture, ctx());
  assert.equal(a.date, D);
  assert.equal(a.tab, 0);
  assert.deepEqual(a.statuses, [1, 3, 4, 0]);
  assert.equal(u.defaultFilter(K().DailyFlash, ctx()).date, '2026-11-30');
  assert.equal(u.defaultFilter(K().DailyFlash, ctx({ flashDate: null })).date, D, 'FlashDate trống ⇒ D');
  assert.deepEqual([u.defaultFilter(K().Stock, ctx()).fromDate, u.defaultFilter(K().Stock, ctx()).toDate], ['2026-12-01', D]);
  assert.equal(u.defaultFilter('dashboard', ctx()).date, D);
  assert.deepEqual([u.defaultFilter(K().InternalControl, ctx()).fromDate, u.defaultFilter(K().InternalControl, ctx()).toDate], ['2026-10-01', D]);
  const g = u.defaultFilter(K().GuestLedger, ctx());
  assert.deepEqual([g.keyword, g.balanceKind], ['', 0]);
  assert.equal(u.defaultFilter(K().Stock, null).fromDate, null, 'chưa có ngữ cảnh ⇒ ngày trống');
  assert.deepEqual(u.defaultStatuses(1), [3, 4]);
  assert.deepEqual(u.statusDomain(0), [0, 1, 2, 3, 4]);
  assert.deepEqual(u.statusDomain(1), [3, 4]);
});

test('lỗi bộ lọc: khoảng ngày theo thứ tự máy chủ + biên 366 / 367; từ khoá 1 / 2 / 100 / 101; Kho 100 / 101; Ngày sau D (Báo cáo nhanh / Dashboard); City Ledger sau D KHÔNG chặn', () => {
  const S = K().Stock;
  assert.equal(u.filterError(S, f({ fromDate: null, toDate: D }), D), 'DATE_REQUIRED');
  assert.equal(u.filterError(S, f({ fromDate: '2026-12-02', toDate: '2026-12-01' }), '2026-12-05'), 'DATE_ORDER');
  assert.equal(u.filterError(S, f({ fromDate: '2026-12-03', toDate: '2026-12-02' }), D), 'DATE_ORDER', 'sai thứ tự VÀ quá D ⇒ báo thứ tự trước (ValidateRange)');
  assert.equal(u.filterError(S, f({ fromDate: '2026-11-01', toDate: '2026-12-02' }), D), 'DATE_AFTER_SYSTEM');
  assert.equal(u.filterError(S, f({ fromDate: '2025-12-01', toDate: '2026-12-01' }), D), null, '366 ngày (2025-12-01 … 2026-12-01) được');
  assert.equal(u.filterError(S, f({ fromDate: '2025-11-30', toDate: '2026-12-01' }), D), 'RANGE_TOO_LONG', '367 ngày bị chặn');
  assert.equal(u.filterError(S, f({ fromDate: D, toDate: D, keyword: ' a ' }), D), 'KEYWORD_TOO_SHORT');
  assert.equal(u.filterError(S, f({ fromDate: D, toDate: D, warehouseIds: Array.from({ length: 100 }, (_, i) => i + 1) }), D), null);
  assert.equal(u.filterError(S, f({ fromDate: D, toDate: D, warehouseIds: Array.from({ length: 101 }, (_, i) => i + 1) }), D), 'TOO_MANY_WAREHOUSES');
  for (const kind of [K().GuestLedger, K().Deposit, K().ArrivalDeparture]) {
    assert.equal(u.filterError(kind, f({ keyword: 'a' }), D), 'KEYWORD_TOO_SHORT');
    assert.equal(u.filterError(kind, f({ keyword: 'ab' }), D), null);
    assert.equal(u.filterError(kind, f({ keyword: 'x'.repeat(100) }), D), null);
    assert.equal(u.filterError(kind, f({ keyword: 'x'.repeat(101) }), D), 'KEYWORD_TOO_LONG');
    assert.equal(u.filterError(kind, f({ keyword: '   ' }), D), null, 'chỉ khoảng trắng = không lọc');
  }
  assert.equal(u.filterError(K().DailyFlash, f({ date: '2026-12-02' }), D), 'DATE_AFTER_SYSTEM');
  assert.equal(u.filterError(K().DailyFlash, f({ date: D }), D), null);
  assert.equal(u.filterError('dashboard', f({ date: '2026-12-02' }), D), 'DATE_AFTER_SYSTEM');
  assert.equal(u.filterError(K().InternalControl, f({ fromDate: D, toDate: null }), D), 'DATE_REQUIRED');
  assert.equal(u.filterError(K().CityLedger, f({ asOfDate: '2026-12-09' }), D), null, 'R-15-05-31: sau D không chặn');
  assert.equal(u.asOfAfterSystem(K().CityLedger, f({ asOfDate: '2026-12-09' }), D), true);
  assert.equal(u.asOfAfterSystem(K().CityLedger, f({ asOfDate: D }), D), false);
  assert.equal(u.asOfAfterSystem(K().GuestLedger, f({ asOfDate: '2026-12-09' }), D), false);
});

test('khoá Xem / Xuất / In: thứ tự lý do; rỗng KHÔNG khoá; Dashboard không Xuất / In; Kiểm soát nội bộ không In', () => {
  const base = { hasIndex: true, contextState: 'ready', ctx: ctx(), filterError: null, running: false };
  assert.equal(u.viewBlock({ ...base, hasIndex: false }), 'noRole');
  assert.equal(u.viewBlock({ ...base, contextState: 'loading' }), 'loadingContext');
  assert.equal(u.viewBlock({ ...base, contextState: 'failed' }), 'noContext');
  assert.equal(u.viewBlock({ ...base, ctx: ctx({ systemDate: null }) }), 'noSystemDate');
  assert.equal(u.viewBlock({ ...base, filterError: 'DATE_ORDER' }), 'filter');
  assert.equal(u.viewBlock({ ...base, running: true }), 'running');
  assert.equal(u.viewBlock(base), null);
  assert.equal(u.outputBlock(false, false, false), 'notViewed');
  assert.equal(u.outputBlock(true, true, false), 'failed');
  assert.equal(u.outputBlock(true, false, true), 'running');
  assert.equal(u.outputBlock(true, false, false), null);
  assert.equal(u.hasExport('dashboard'), false);
  assert.equal(u.hasPrint('dashboard'), false);
  assert.equal(u.hasPrint(K().InternalControl), false);
  assert.equal(u.hasExport(K().InternalControl), true);
  for (const k of [K().GuestLedger, K().Deposit, K().CityLedger, K().ArrivalDeparture, K().DailyFlash, K().Stock]) assert.equal(u.hasPrint(k) && u.hasExport(k), true);
});

test('tham số GET: tên khớp Query của BE; danh sách nối dấu phẩy; rỗng / null / từ khoá trống KHÔNG gửi; trang', () => {
  const a = u.buildQuery(K().ArrivalDeparture, f({ date: D, tab: 1, statuses: [3, 4], roomTypeIds: [5, 7], keyword: ' ab ', groupByReservation: true }), 2, 20);
  assert.deepEqual(a, { date: D, tab: 1, statuses: '3,4', roomTypeIds: '5,7', keyword: 'ab', groupByReservation: true, pageIndex: 2, pageSize: 20 });
  const a0 = u.buildQuery(K().ArrivalDeparture, f({ date: D }), 1, 50);
  assert.equal('statuses' in a0 || 'roomTypeIds' in a0 || 'keyword' in a0, false);
  assert.deepEqual(u.buildQuery(K().GuestLedger, f({ keyword: 'abc', balanceKind: 2 }), 1, 50), { keyword: 'abc', balanceKind: 2, pageIndex: 1, pageSize: 50 });
  assert.deepEqual(u.buildQuery(K().Deposit, f(), 1, 100), { pageIndex: 1, pageSize: 100 });
  assert.deepEqual(u.buildQuery(K().CityLedger, f({ asOfDate: D, partnerId: 9 }), 1, 50), { asOfDate: D, partnerId: 9, pageIndex: 1, pageSize: 50 });
  assert.deepEqual(u.buildQuery(K().CityLedger, f({ asOfDate: null, partnerId: null }), 1, 50), { pageIndex: 1, pageSize: 50 });
  assert.deepEqual(u.buildQuery(K().DailyFlash, f({ date: D }), 3, 20), { date: D }, 'Báo cáo nhanh không phân trang');
  assert.deepEqual(u.buildQuery('dashboard', f({ date: D }), 1, 50), { date: D });
  assert.deepEqual(u.buildQuery(K().Stock, f({ fromDate: '2026-11-01', toDate: D, warehouseIds: [3, 8], keyword: 'kem', onlyWarning: true }), 1, 50),
    { fromDate: '2026-11-01', toDate: D, warehouseIds: '3,8', keyword: 'kem', onlyWarning: true, pageIndex: 1, pageSize: 50 });
  assert.deepEqual(u.buildQuery(K().InternalControl, f({ fromDate: '2026-10-01', toDate: D, viewMode: 2 }), 2, 20, 3, 100),
    { fromDate: '2026-10-01', toDate: D, viewMode: 2, stockPageIndex: 3, stockPageSize: 100, pageIndex: 2, pageSize: 20 });
});

test('thân Xuất / In: ĐỦ 15 trường (lessons #13), chỉ trường của báo cáo mang giá trị; mảng là bản sao', () => {
  const full = f({ keyword: ' ab ', balanceKind: 2, asOfDate: D, partnerId: 4, date: D, tab: 1, statuses: [3], roomTypeIds: [5], groupByReservation: true, fromDate: '2026-11-01', toDate: D, warehouseIds: [8], onlyWarning: true, viewMode: 2 });
  const keys = ['report', 'keyword', 'balanceKind', 'asOfDate', 'partnerId', 'date', 'tab', 'statuses', 'roomTypeIds', 'groupByReservation', 'fromDate', 'toDate', 'warehouseIds', 'onlyWarning', 'viewMode'];
  for (const kind of Object.values(K())) assert.deepEqual(Object.keys(u.buildOutputCommand(kind, full)).sort(), [...keys].sort(), `đủ trường cho ${kind}`);
  assert.deepEqual(u.buildOutputCommand(K().GuestLedger, full), {
    report: 0, keyword: 'ab', balanceKind: 2, asOfDate: null, partnerId: null, date: null, tab: 0, statuses: [], roomTypeIds: [], groupByReservation: false,
    fromDate: null, toDate: null, warehouseIds: [], onlyWarning: false, viewMode: 0,
  });
  assert.deepEqual(u.buildOutputCommand(K().CityLedger, full), {
    report: 1, keyword: null, balanceKind: 0, asOfDate: D, partnerId: 4, date: null, tab: 0, statuses: [], roomTypeIds: [], groupByReservation: false,
    fromDate: null, toDate: null, warehouseIds: [], onlyWarning: false, viewMode: 0,
  });
  const arr = u.buildOutputCommand(K().ArrivalDeparture, full);
  assert.deepEqual([arr.report, arr.date, arr.tab, arr.statuses, arr.roomTypeIds, arr.groupByReservation, arr.keyword], [3, D, 1, [3], [5], true, 'ab']);
  assert.notEqual(arr.statuses, full.statuses, 'bản sao mảng');
  const st = u.buildOutputCommand(K().Stock, full);
  assert.deepEqual([st.report, st.fromDate, st.toDate, st.warehouseIds, st.onlyWarning, st.keyword, st.date], [5, '2026-11-01', D, [8], true, 'ab', null]);
  const ic = u.buildOutputCommand(K().InternalControl, full);
  assert.deepEqual([ic.report, ic.fromDate, ic.toDate, ic.viewMode, ic.keyword], [6, '2026-11-01', D, 2, null]);
  assert.deepEqual([u.buildOutputCommand(K().DailyFlash, full).date, u.buildOutputCommand(K().Deposit, full).keyword], [D, 'ab']);
  assert.equal(u.buildOutputCommand(K().Deposit, f({ keyword: '  ' })).keyword, null, 'từ khoá trống ⇒ null');
});

test('hộp chi tiết: điều kiện mở + tham số từ bộ lọc ĐÃ ÁP (M2 / M3 / M5 / M8); hàng Tổng không mở', () => {
  assert.equal(u.canOpenDeposit({ reservationId: 3, deposit: 100 }), true);
  assert.equal(u.canOpenDeposit({ reservationId: 3, deposit: 0 }), false);
  assert.equal(u.canOpenDeposit({ reservationId: 0, deposit: 100 }), false, 'hàng Tổng');
  assert.deepEqual(u.depositDetailQuery({ reservationId: 3, deposit: 100 }), { reservationId: 3 });
  assert.equal(u.depositDetailQuery({ reservationId: 3, deposit: 0 }), null);
  const applied = f({ asOfDate: '2026-11-20', date: D, tab: 1, statuses: [3], roomTypeIds: [5], groupByReservation: true, fromDate: '2026-11-01', toDate: D, warehouseIds: [8, 9] });
  assert.deepEqual(u.cityLedgerDetailQuery(applied, { partnerId: 4 }, 1, 50), { partnerId: 4, asOfDate: '2026-11-20', pageIndex: 1, pageSize: 50 });
  assert.equal(u.cityLedgerDetailQuery(applied, { partnerId: 0 }, 1, 50), null);
  assert.deepEqual(u.arrivalRoomsQuery(applied, { reservationId: 7 }, 1, 50), { date: D, tab: 1, statuses: '3', roomTypeIds: '5', groupByReservation: true, pageIndex: 1, pageSize: 50, reservationId: 7 });
  assert.equal(u.arrivalRoomsQuery(applied, { reservationId: 0 }, 1, 50), null);
  assert.deepEqual(u.stockMovementsQuery(applied, { productId: 11, warehouseId: null }, 1, 50), { productId: 11, fromDate: '2026-11-01', toDate: D, warehouseIds: '8,9', pageIndex: 1, pageSize: 50 });
  assert.deepEqual(u.stockMovementsQuery(applied, { productId: 11, warehouseId: 9 }, 2, 20), { productId: 11, fromDate: '2026-11-01', toDate: D, warehouseIds: '9', pageIndex: 2, pageSize: 20 }, 'dòng theo kho ⇒ chỉ kho của dòng');
  assert.equal(u.stockMovementsQuery(applied, { productId: 0 }, 1, 50), null);
});

test('chữ chỉ số: null / NaN ⇒ «—»; 0 vẫn qua bộ định dạng (không «0%»); câu vượt trần; trạng thái số liệu; tông cảnh báo tồn', () => {
  const fmt = (n) => `#${n}`;
  assert.equal(u.metricText(null, fmt), '—');
  assert.equal(u.metricText(undefined, fmt), '—');
  assert.equal(u.metricText(Number.NaN, fmt), '—');
  assert.equal(u.metricText(0, fmt), '#0');
  assert.equal(u.isLimitMessage('Kết quả vượt 50,000 dòng, hãy thu hẹp bộ lọc'), true);
  assert.equal(u.isLimitMessage('Kết quả vượt 2,000 dòng, hãy thu hẹp bộ lọc'), true);
  assert.equal(u.isLimitMessage('Kết quả vượt 50.000 dòng, hãy thu hẹp bộ lọc'), true, 'câu máy chủ dùng dấu chấm vi-VN (review #47 minor 10)');
  assert.equal(u.isLimitMessage('Không ghi được nhật ký thao tác, vui lòng thử lại.'), false);
  assert.equal(u.isLimitMessage(null), false);
  assert.deepEqual(u.dataStateView(0), { key: 'operations-report.dataState.0', tone: 'success' });
  assert.deepEqual(u.dataStateView(1), { key: 'operations-report.dataState.1', tone: 'warn' });
  assert.deepEqual(u.dataStateView(2), { key: 'operations-report.dataState.2', tone: 'warn' });
  assert.deepEqual([0, 1, 2, 3, 4].map((l) => u.stockLevelTone(l)), ['muted', 'error', 'warn', 'info', null]);
});

test('đổi khách sạn giữa chừng ⇒ dừng; quyền FAIL-CLOSED; nhãn ô lọc; người dùng; Folio sổ quỹ chung = 0; phong bì danh sách; STT', () => {
  assert.equal(u.mustStop(false, 'A', 'A', 1, 1), false);
  assert.equal(u.mustStop(true, 'A', 'A', 1, 1), true);
  assert.equal(u.mustStop(false, 'A', 'B', 1, 1), true);
  assert.equal(u.mustStop(false, 'A', 'A', 1, 2), true);
  const rk = { Index: 'k1' };
  u.failClosedRoleKeys(rk, true, ['Index', 'Detail', 'Export', 'Print']);
  assert.deepEqual(rk, { Index: 'k1', Detail: '__no-role-Detail__', Export: '__no-role-Export__', Print: '__no-role-Print__' });
  const rk2 = {};
  u.failClosedRoleKeys(rk2, false, ['Index']);
  assert.deepEqual(rk2, {});
  assert.equal(u.optionLabel({ code: 'K1', name: 'Kho chính', status: false }, 'Ngừng sử dụng'), 'K1 · Kho chính (Ngừng sử dụng)');
  assert.equal(u.optionLabel({ code: 'A', name: 'A', status: true }, 'x'), 'A');
  assert.deepEqual(u.toChoices([{ id: 2, code: 'B', name: 'Bê', status: true }], 'x'), [{ id: 2, name: 'B · Bê' }]);
  assert.deepEqual(u.toIds(['1', 2, 'x']), [1, 2], 'phần tử không phải số bị bỏ');
  assert.deepEqual(u.toIds('1,2'), [], 'không phải mảng ⇒ rỗng');
  assert.equal(u.userText({ displayName: 'An' }, 5), 'An');
  assert.equal(u.userText(null, 5), '5');
  assert.equal(u.userText(null, 0), '');
  assert.equal(u.folioKeyOf({ folioReservationRoomId: null }), 0);
  assert.equal(u.folioKeyOf({ folioReservationRoomId: 12 }), 12);
  assert.deepEqual(u.toListEnvelope({ rows: [1, 2], totalRows: 7, pageIndex: 2 }, 1), { status: true, data: [1, 2], totalRecord: 7, page: 2 });
  assert.deepEqual(u.toListEnvelope({ rows: [1], totalRows: 3, pageIndex: 1 }, 1, [9]), { status: true, data: [9], totalRecord: 3, page: 1 }, 'Gom theo đơn ⇒ mảng groups');
  assert.deepEqual(u.toListEnvelope(null, 3), { status: true, data: [], totalRecord: 0, page: 3 }, 'lỗi ⇒ rỗng, không số một phần');
  assert.equal(u.sttOffset(2, 50), 50);
  assert.equal(u.sttOffset(undefined, 20), 0);
});
