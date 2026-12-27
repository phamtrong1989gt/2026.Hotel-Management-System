// =============================================================================
// revenue-report-util.test.mjs — canh HÀM THUẦN của module Báo cáo doanh thu #46 (src/app/features/main/revenue-report/revenue-report.util.ts):
//   (1) ngày `yyyy-MM-dd` ↔ Date, «dd/MM/yyyy», số ngày của khoảng (cả hai đầu); (2) bộ lọc mặc định theo báo cáo (R-15-01-9, R-15-02-9, R-15-08-6);
//   (3) lỗi bộ lọc ĐÚNG thứ tự máy chủ (trống → thứ tự → quá D → quá 366 ngày) + biên 366 / 367; (4) khoá Xem / Xuất / In (rỗng KHÔNG khoá);
//   (5) tham số GET đúng tên thuộc tính Query của BE, mảng nối phẩy, rỗng không gửi; thân lệnh Xuất / In ĐỦ 12 trường (lessons #13) + «Chưa xếp nhóm» ⇒ IncludeUngrouped;
//   (6) điều kiện mở M2 / M6 (Theo ngày, Phòng bán > 0; Giảm giá toàn đơn khác Tất cả ⇒ khoá — R-15-04-29); (7) chỉ số null ⇒ «—», số 0 vẫn là «0» (không «0%» giả);
//   (8) câu vượt trần của máy chủ ⇒ dải g-note; (9) chú thích Tạm tính; (10) đổi khách sạn giữa chừng ⇒ dừng (lessons #25); quyền FAIL-CLOSED; nhãn ô lọc.
//   Giới hạn nói thẳng: KHÔNG dựng component / gọi BE / xem trình duyệt. Đột biến thử trên BẢN SAO: đặt `REVENUE_REPORT_FE_DIR` (thư mục module FE bản sao).
//   Chạy: `node --test scripts/tests/revenue-report-util.test.mjs` hoặc `npm run check:unit`.
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import { APP, ROOT, loadTs } from './_ts-loader.mjs';

const DIR = process.env.REVENUE_REPORT_FE_DIR || join(APP, 'features', 'main', 'revenue-report');
const BE = join(ROOT, '..', 'BE', 'Modules', 'App.Modules.PMS');
let u;
let m;
const cleanups = [];

before(async () => {
  const util = await loadTs(join(DIR, 'revenue-report.util.ts'));
  const model = await loadTs(join(DIR, 'revenue-report.model.ts'));
  u = util.mod;
  m = model.mod;
  cleanups.push(util.cleanup, model.cleanup);
});

after(() => cleanups.forEach((c) => c && c()));

const ctx = (over = {}) => ({
  hotelId: 1, hotelName: 'KS', hotelActive: true, systemDate: '2026-11-14T00:00:00', occupancyFrom: '2026-11-08T00:00:00', monthStart: '2026-11-01T00:00:00',
  latestClosedDay: '2026-11-13T00:00:00', roomDayConfigured: true, pageSizes: [20, 50, 100], defaultPageSize: 50, maxDays: 366, exportLimit: 50000, printLimit: 2000,
  roomTypes: [], serviceTypes: [], partnerGroups: [], ...over,
});
const filter = (over = {}) => ({ ...u.emptyFilter(), ...over });
const K = () => m.REVENUE_REPORT_KIND;

test('ngày: Date / ISO ⇒ yyyy-MM-dd (ngày địa phương); sai ⇒ null; dd/MM/yyyy; số ngày cả hai đầu', () => {
  assert.equal(u.toDateOnly(new Date(2026, 0, 5, 23, 59)), '2026-01-05');
  assert.equal(u.toDateOnly('2026-11-14T00:00:00'), '2026-11-14');
  assert.equal(u.toDateOnly(new Date('x')), null);
  assert.equal(u.toDateOnly('14/11/2026'), null);
  assert.equal(u.toDateOnly(null), null);
  assert.equal(u.formatDmy('2026-11-04'), '04/11/2026');
  assert.equal(u.formatDmy(null), '');
  assert.equal(u.dateOnlyToDate('2026-02-28').getDate(), 28);
  assert.equal(u.rangeDays('2026-11-12', '2026-11-14'), 3);
  assert.equal(u.rangeDays('2026-11-14', '2026-11-14'), 1);
  assert.equal(u.rangeDays('2024-01-01', '2024-12-31'), 366);   // năm nhuận
  assert.equal(u.rangeDays(null, '2026-11-14'), 0);
});

test('bộ lọc mặc định: Công suất D − 6 … D · ADR / RevPAR / nhóm dịch vụ / nguồn khách đầu tháng … D · Night Audit ngày Close mới nhất', () => {
  assert.deepEqual([u.defaultFilter(K().Occupancy, ctx()).fromDate, u.defaultFilter(K().Occupancy, ctx()).toDate], ['2026-11-08', '2026-11-14']);
  for (const kind of [K().Adr, K().Revpar, K().ServiceRevenue, K().RevenueBySource]) {
    const f = u.defaultFilter(kind, ctx());
    assert.deepEqual([f.fromDate, f.toDate, f.date], ['2026-11-01', '2026-11-14', null], `kind ${kind}`);
  }
  const na = u.defaultFilter(K().NightAudit, ctx());
  assert.deepEqual([na.fromDate, na.toDate, na.date], [null, null, '2026-11-13']);
  assert.equal(u.defaultFilter(K().Occupancy, ctx({ occupancyFrom: null })).fromDate, '2026-11-14');
  const none = u.defaultFilter(K().Adr, null);
  assert.deepEqual([none.fromDate, none.toDate], [null, null]);
  const f = u.defaultFilter(K().Occupancy, ctx());
  assert.deepEqual([f.viewMode, f.roomTypeIds, f.discountFilter, f.groupByDate, f.partnerGroupIds, f.partnerIds], [0, [], 0, false, [], []]);
});

test('lỗi bộ lọc: ĐÚNG thứ tự máy chủ (trống → thứ tự → quá D → quá 366 ngày); biên 366 qua, 367 chặn; Night Audit chỉ cần Ngày', () => {
  const D = '2026-11-14';
  assert.equal(u.filterError(K().Adr, filter({ fromDate: null, toDate: D }), D, 366), 'DATE_REQUIRED');
  assert.equal(u.filterError(K().Adr, filter({ fromDate: D, toDate: null }), D, 366), 'DATE_REQUIRED');
  assert.equal(u.filterError(K().Adr, filter({ fromDate: '2026-11-20', toDate: '2026-11-15' }), D, 366), 'DATE_ORDER');   // thứ tự trước quá D
  assert.equal(u.filterError(K().Occupancy, filter({ fromDate: '2026-11-10', toDate: '2026-11-15' }), D, 366), 'DATE_AFTER_SYSTEM');
  assert.equal(u.filterError(K().Adr, filter({ fromDate: '2025-11-13', toDate: D }), D, 366), 'RANGE_TOO_LONG');      // 367 ngày
  assert.equal(u.filterError(K().Adr, filter({ fromDate: '2025-11-14', toDate: D }), D, 366), null);                  // đúng 366 ngày (BE: (to − from).Days + 1 > 366)
  assert.equal(u.filterError(K().Adr, filter({ fromDate: '2024-01-01', toDate: '2024-12-31' }), '2025-01-01', 366), null); // đúng 366 ngày
  assert.equal(u.filterError(K().Adr, filter({ fromDate: '2023-12-31', toDate: '2024-12-31' }), '2025-01-01', 366), 'RANGE_TOO_LONG'); // 367
  assert.equal(u.filterError(K().Adr, filter({ fromDate: '2023-12-31', toDate: '2024-12-31' }), '2025-01-01', 0), 'RANGE_TOO_LONG');   // trần 0 ⇒ 366
  assert.equal(u.filterError(K().Adr, filter({ fromDate: D, toDate: D }), null, 366), null);                         // chưa biết D ⇒ không chặn ở đây
  assert.equal(u.filterError(K().NightAudit, filter({ date: null }), D, 366), 'DATE_REQUIRED');
  assert.equal(u.filterError(K().NightAudit, filter({ date: '2026-11-13' }), D, 366), null);
});

test('khoá Xem: thứ tự lý do; Night Audit chưa đóng ngày nào ⇒ noClosedDay (báo cáo khác không xét)', () => {
  const base = { hasIndex: true, contextState: 'ready', ctx: ctx(), closedDayCount: 3, filterError: null, running: false };
  assert.equal(u.viewBlock(K().Adr, base), null);
  assert.equal(u.viewBlock(K().Adr, { ...base, hasIndex: false }), 'noRole');
  assert.equal(u.viewBlock(K().Adr, { ...base, contextState: 'loading' }), 'loadingContext');
  assert.equal(u.viewBlock(K().Adr, { ...base, contextState: 'failed' }), 'noContext');
  assert.equal(u.viewBlock(K().Adr, { ...base, ctx: ctx({ systemDate: null }) }), 'noSystemDate');
  assert.equal(u.viewBlock(K().NightAudit, { ...base, closedDayCount: 0 }), 'noClosedDay');
  assert.equal(u.viewBlock(K().Adr, { ...base, closedDayCount: 0 }), null);
  assert.equal(u.viewBlock(K().Adr, { ...base, filterError: 'DATE_ORDER' }), 'filter');
  assert.equal(u.viewBlock(K().Adr, { ...base, running: true }), 'running');
});

test('khoá Xuất / In: chưa chạy · lỗi · đang xử lý; kết quả RỖNG không khoá (rỗng không phải lỗi)', () => {
  assert.equal(u.outputBlock(false, false, false), 'notViewed');
  assert.equal(u.outputBlock(true, true, false), 'failed');
  assert.equal(u.outputBlock(true, false, true), 'running');
  assert.equal(u.outputBlock(true, false, false), null);
});

test('tham số GET: đúng tên thuộc tính Query của BE; mảng nối phẩy; rỗng KHÔNG gửi; Night Audit chỉ `date`', () => {
  const f = filter({ fromDate: '2026-11-01', toDate: '2026-11-14', viewMode: 1, roomTypeIds: [3, 1], serviceTypeIds: [7], discountFilter: 2, groupByDate: true,
    partnerGroupIds: [4, m.REVENUE_REPORT_UNGROUPED_ID], partnerIds: [9, 8], date: '2026-11-13' });
  assert.deepEqual(u.buildQuery(K().Occupancy, f, 2, 20), { fromDate: '2026-11-01', toDate: '2026-11-14', viewMode: 1, pageIndex: 2, pageSize: 20, roomTypeIds: '3,1' });
  assert.deepEqual(u.buildQuery(K().Adr, f, 1, 50), { fromDate: '2026-11-01', toDate: '2026-11-14', viewMode: 1, pageIndex: 1, pageSize: 50 });
  assert.deepEqual(u.buildQuery(K().ServiceRevenue, f, 1, 50), { fromDate: '2026-11-01', toDate: '2026-11-14', viewMode: 1, pageIndex: 1, pageSize: 50, serviceTypeIds: '7', discountFilter: 2, groupByDate: true });
  assert.deepEqual(u.buildQuery(K().RevenueBySource, f, 1, 100), { fromDate: '2026-11-01', toDate: '2026-11-14', viewMode: 1, pageIndex: 1, pageSize: 100, partnerGroupIds: '4', includeUngrouped: true, partnerIds: '9,8' });
  assert.deepEqual(u.buildQuery(K().NightAudit, f, 1, 50), { date: '2026-11-13' });
  const empty = u.buildQuery(K().Occupancy, filter({ fromDate: '2026-11-01', toDate: '2026-11-14' }), 1, 50);
  assert.equal('roomTypeIds' in empty, false);
  assert.deepEqual(u.buildQuery(K().RevenueBySource, filter({ partnerGroupIds: [m.REVENUE_REPORT_UNGROUPED_ID] }), 1, 50).includeUngrouped, true);
  assert.equal('partnerGroupIds' in u.buildQuery(K().RevenueBySource, filter({ partnerGroupIds: [m.REVENUE_REPORT_UNGROUPED_ID] }), 1, 50), false);
  // tên khoá ⊂ thuộc tính các lớp Query của BE (lessons #23)
  const props = (f) => [...readFileSync(join(BE, 'Application', 'Command', `${f}.cs`), 'utf8').matchAll(/public\s+(?!class\b)[\w<>?]+\s+(\w+)\s*\{/g)].map((x) => x[1].toLowerCase());
  const paged = props('RevenueReportPagedQuery');
  const range = [...paged, ...props('RevenueReportRangeQuery')];
  const allowed = {
    [K().Occupancy]: [...range, ...props('RevenueReportOccupancyQuery')], [K().Adr]: range, [K().Revpar]: range,
    [K().ServiceRevenue]: [...range, ...props('RevenueReportServiceQuery')], [K().RevenueBySource]: [...range, ...props('RevenueReportSourceQuery')], [K().NightAudit]: props('RevenueReportNightAuditQuery'),
  };
  for (const [kind, keys] of Object.entries(allowed)) for (const k of Object.keys(u.buildQuery(Number(kind), f, 1, 50))) assert.ok(keys.includes(k.toLowerCase()), `kind ${kind}: ${k} không có ở Query BE`);
  for (const k of Object.keys(u.nightAuditTransactionQuery('2026-11-13', 77, 1, 50))) assert.ok([...paged, ...props('RevenueReportNightAuditTransactionQuery')].includes(k.toLowerCase()), k);
  assert.deepEqual(u.nightAuditTransactionQuery('2026-11-13', 77, 2, 20), { date: '2026-11-13', pageIndex: 2, pageSize: 20, readMark: 77 });
  assert.equal('readMark' in u.nightAuditTransactionQuery('2026-11-13', null, 1, 50), false);
});

test('thân Xuất / In: ĐỦ 12 trường = RevenueReportOutputCommand của BE (lessons #13); trường báo cáo khác về trung tính; «Chưa xếp nhóm» ⇒ includeUngrouped', () => {
  const be = [...readFileSync(join(BE, 'Application', 'Command', 'RevenueReportOutputCommand.cs'), 'utf8').matchAll(/public\s+(?!class\b)[\w<>?]+\s+(\w+)\s*\{/g)].map((x) => x[1].charAt(0).toLowerCase() + x[1].slice(1));
  const f = filter({ fromDate: '2026-11-01', toDate: '2026-11-14', viewMode: 1, roomTypeIds: [3], serviceTypeIds: [7], discountFilter: 1, groupByDate: true,
    partnerGroupIds: [4, m.REVENUE_REPORT_UNGROUPED_ID], partnerIds: [9], date: '2026-11-13' });
  for (const kind of Object.values(K())) assert.deepEqual(Object.keys(u.buildOutputCommand(kind, f)).sort(), [...be].sort(), `kind ${kind}`);
  assert.deepEqual(u.buildOutputCommand(K().Occupancy, f), {
    report: 0, fromDate: '2026-11-01', toDate: '2026-11-14', viewMode: 1, roomTypeIds: [3], serviceTypeIds: [], discountFilter: 0, groupByDate: false,
    partnerGroupIds: [], includeUngrouped: false, partnerIds: [], date: null,
  });
  const svc = u.buildOutputCommand(K().ServiceRevenue, f);
  assert.deepEqual([svc.report, svc.serviceTypeIds, svc.discountFilter, svc.groupByDate, svc.roomTypeIds], [3, [7], 1, true, []]);
  const src = u.buildOutputCommand(K().RevenueBySource, f);
  assert.deepEqual([src.report, src.partnerGroupIds, src.includeUngrouped, src.partnerIds], [5, [4], true, [9]]);
  const na = u.buildOutputCommand(K().NightAudit, f);
  assert.deepEqual([na.report, na.date, na.fromDate, na.toDate], [4, '2026-11-13', null, null]);
  // bản sao — sửa thân lệnh không đổi bộ lọc đã chụp
  u.buildOutputCommand(K().Occupancy, f).roomTypeIds.push(99);
  assert.deepEqual(f.roomTypeIds, [3]);
});

test('M2: chỉ Theo ngày, dòng có ngày, Phòng bán > 0; tham số mang Loại phòng của lần Xem', () => {
  const row = { label: '12/11/2026', date: '2026-11-12T00:00:00', available: 8, sold: 5, unsold: 3, provisional: false, reopened: false };
  assert.equal(u.canOpenOccupancyDetail(0, row), true);
  assert.equal(u.canOpenOccupancyDetail(1, row), false);
  assert.equal(u.canOpenOccupancyDetail(0, { ...row, sold: 0 }), false);
  assert.equal(u.canOpenOccupancyDetail(0, { ...row, date: null }), false);
  assert.equal(u.canOpenOccupancyDetail(0, null), false);
  assert.deepEqual(u.occupancyDetailQuery(filter({ viewMode: 0, roomTypeIds: [2, 5] }), row, 1, 50), { date: '2026-11-12', pageIndex: 1, pageSize: 50, roomTypeIds: '2,5' });
  assert.equal(u.occupancyDetailQuery(filter({ viewMode: 1 }), row, 1, 50), null);
});

test('M6: khoá khi Giảm giá toàn đơn khác Tất cả (R-15-04-29); dòng dịch vụ ⇒ serviceId, dòng loại ⇒ serviceTypeId; ngày chỉ khi chia theo ngày; hàng Tổng không mở', () => {
  const typeRow = { label: 'Ăn uống', level: 0, serviceTypeId: 3, serviceId: null, date: '2026-11-05T00:00:00', netAmount: 1, serviceCharge: 0, tax: 0, total: 1, mismatch: 0, transactionCount: 1 };
  const svcRow = { ...typeRow, level: 1, serviceId: 11 };
  const a = filter({ fromDate: '2026-11-01', toDate: '2026-11-14', discountFilter: 0, groupByDate: false });
  assert.equal(u.canOpenServiceDetail(a, typeRow), true);
  assert.equal(u.canOpenServiceDetail({ ...a, discountFilter: 1 }, typeRow), false);
  assert.equal(u.canOpenServiceDetail({ ...a, discountFilter: 2 }, svcRow), false);
  assert.equal(u.canOpenServiceDetail(a, { ...typeRow, serviceTypeId: null }), false);
  assert.equal(u.canOpenServiceDetail(a, { ...svcRow, serviceId: null }), false);
  assert.equal(u.canOpenServiceDetail(null, typeRow), false);
  assert.deepEqual(u.serviceDetailQuery(a, typeRow, 1, 50), { fromDate: '2026-11-01', toDate: '2026-11-14', pageIndex: 1, pageSize: 50, serviceTypeId: 3 });
  assert.deepEqual(u.serviceDetailQuery(a, svcRow, 1, 50), { fromDate: '2026-11-01', toDate: '2026-11-14', pageIndex: 1, pageSize: 50, serviceId: 11 });
  assert.deepEqual(u.serviceDetailQuery({ ...a, groupByDate: true }, svcRow, 1, 50).date, '2026-11-05');
  assert.equal(u.serviceDetailQuery({ ...a, discountFilter: 1 }, svcRow, 1, 50), null);
  // review #46 minor: dòng KHÔNG giao dịch và Tổng cộng 0 ⇒ khoá; có giao dịch dù tổng 0 (cặp huỷ) ⇒ mở; mốc đọc của lần Xem đi kèm
  assert.equal(u.canOpenServiceDetail(a, { ...typeRow, transactionCount: 0, total: 0 }), false);
  assert.equal(u.canOpenServiceDetail(a, { ...typeRow, transactionCount: 2, total: 0 }), true);
  assert.equal(u.serviceDetailQuery(a, typeRow, 1, 50, 987).readMark, 987);
  assert.equal('readMark' in u.serviceDetailQuery(a, typeRow, 1, 50, null), false);
  assert.equal(u.mismatchUser({ createdUser: 0 }, 'Hệ thống'), 'Hệ thống');
  assert.equal(u.mismatchUser({ createdUser: 7, createdUserObject: { displayName: 'Lan' } }, 'Hệ thống'), 'Lan');
  assert.equal(u.mismatchUser({ createdUser: 7 }, 'Hệ thống'), '7');
});

test('chỉ số: null / NaN / vô cực ⇒ «—» (mẫu 0 — R-15-01-23); số 0 THẬT vẫn qua định dạng; âm giữ dấu', () => {
  const fmt = (n) => `#${n}`;
  assert.equal(u.metricText(null, fmt), '—');
  assert.equal(u.metricText(undefined, fmt), '—');
  assert.equal(u.metricText(Number.NaN, fmt), '—');
  assert.equal(u.metricText(Number.POSITIVE_INFINITY, fmt), '—');
  assert.equal(u.metricText(0, fmt), '#0');
  assert.equal(u.metricText(-1250, fmt), '#-1250');
  assert.equal(u.metricText(62.5, fmt), '#62.5');
});

test('câu vượt trần của máy chủ (MsgLimit) ⇒ dải g-note; câu khác (LOG_FAILED…) ⇒ toast', () => {
  const rules = readFileSync(join(BE, 'Application', 'RevenueReportRules.cs'), 'utf8');
  const tpl = /MsgLimit\(int limit\) => \$"(.+)";/.exec(rules)[1];
  for (const n of ['50,000', '2,000']) assert.equal(u.isLimitMessage(tpl.replace(/\{limit[^}]*\}/, n)), true, n);
  assert.equal(u.isLimitMessage(/MsgLogFailed = "([^"]+)"/.exec(rules)[1]), false);
  assert.equal(u.isLimitMessage(/MsgReportFailed = "([^"]+)"/.exec(rules)[1]), false);
  assert.equal(u.isLimitMessage(null), false);
});

test('Tạm tính: title theo ngày D / ngày mở lại; chú thích dưới bảng theo cờ của trang + đổi loại phòng (chỉ Công suất theo loại phòng)', () => {
  assert.equal(u.provisionalTitleKey({ provisional: false, reopened: true }), null);
  assert.equal(u.provisionalTitleKey({ provisional: true, reopened: false }), 'revenue-report.note.systemDay');
  assert.equal(u.provisionalTitleKey({ provisional: true, reopened: true }), 'revenue-report.note.reopened');
  const page = { hasSystemDay: true, hasReopenedDay: true, header: { systemDate: '2026-11-14T00:00:00' } };
  assert.deepEqual(u.pageNotes(K().Occupancy, 1, page).map((n) => n.key), ['revenue-report.note.includesSystemDay', 'revenue-report.note.reopened', 'revenue-report.note.roomTypeMoved']);
  assert.deepEqual(u.pageNotes(K().Occupancy, 1, page)[0].params, { day: '14/11/2026' });
  assert.deepEqual(u.pageNotes(K().Adr, 1, { ...page, hasReopenedDay: false }).map((n) => n.key), ['revenue-report.note.includesSystemDay']);
  assert.deepEqual(u.pageNotes(K().Occupancy, 0, { ...page, hasSystemDay: false, hasReopenedDay: false }), []);
  assert.deepEqual(u.pageNotes(K().Adr, 0, null), []);
});

test('phong bì danh sách cho lõi + số thứ tự đầu trang', () => {
  assert.deepEqual(u.toListEnvelope({ rows: [{ a: 1 }], totalRows: 51, pageIndex: 2 }, 1), { status: true, data: [{ a: 1 }], totalRecord: 51, page: 2 });
  assert.deepEqual(u.toListEnvelope(null, 3), { status: true, data: [], totalRecord: 0, page: 3 });
  assert.equal(u.sttOffset(1, 50), 0);
  assert.equal(u.sttOffset(3, 20), 40);
  assert.equal(u.sttOffset(undefined, undefined), 0);
});

test('đổi khách sạn / lượt mới / huỷ màn ⇒ dừng (lessons #25); quyền FAIL-CLOSED', () => {
  assert.equal(u.mustStop(false, 5, 5, 2, 2), false);
  assert.equal(u.mustStop(true, 5, 5, 2, 2), true);
  assert.equal(u.mustStop(false, 5, 6, 2, 2), true);
  assert.equal(u.mustStop(false, 5, 5, 2, 3), true);
  const keys = u.failClosedRoleKeys({ Index: 'h1' }, true, m.REVENUE_REPORT_ROLE_ACTIONS);
  assert.equal(keys.Index, 'h1');
  assert.equal(keys.Export, '__no-role-Export__');
  assert.equal(keys.Print, '__no-role-Print__');
  assert.deepEqual(u.failClosedRoleKeys({}, false, m.REVENUE_REPORT_ROLE_ACTIONS), {});
});

test('nhãn ô lọc: «Mã · Tên» + Ngừng sử dụng; «Chưa xếp nhóm» CUỐI; ngày đã đóng «dd/MM/yyyy (đã mở lại)», giữ thứ tự máy chủ', () => {
  assert.equal(u.optionLabel({ code: 'STD', name: 'Standard', status: true }, 'Ngừng sử dụng'), 'STD · Standard');
  assert.equal(u.optionLabel({ code: 'OLD', name: 'Old', status: false }, 'Ngừng sử dụng'), 'OLD · Old (Ngừng sử dụng)');
  assert.equal(u.optionLabel({ code: 'X', name: 'X', status: true }, 'NS'), 'X');
  const g = u.partnerGroupChoices([{ id: 2, code: 'OTA', name: 'OTA', status: true }], 'NS', 'Chưa xếp nhóm');
  assert.deepEqual(g.at(-1), { id: m.REVENUE_REPORT_UNGROUPED_ID, name: 'Chưa xếp nhóm' });
  assert.equal(g.length, 2);
  assert.deepEqual(u.closedDayChoices([{ date: '2026-11-13T00:00:00', reopened: true }, { date: '2026-11-12T00:00:00', reopened: false }, { date: 'x', reopened: false }], 'đã mở lại'),
    [{ id: '2026-11-13', name: '13/11/2026 (đã mở lại)' }, { id: '2026-11-12', name: '12/11/2026' }]);
  assert.deepEqual(u.splitPartnerGroups([m.REVENUE_REPORT_UNGROUPED_ID]), { partnerGroupIds: [], includeUngrouped: true });
  assert.deepEqual(u.splitPartnerGroups([1, 2]), { partnerGroupIds: [1, 2], includeUngrouped: false });
});

test('đối chiếu (F-15-11): kết quả ⇒ trang của bảng bill; dải lệch chỉ nêu nhóm lệch (≤ 20); kỳ không số liệu; bộ lọc mặc định đầu tháng … D và lỗi quá D', () => {
  const zero = { ledgerBeforeTax: 0, ledgerTax: 0, ledgerTotal: 0, invoiceTotal: null, mismatch: 0 };
  const dto = {
    header: { systemDate: '2026-11-14' }, rows: [{ ...zero, label: '0%' }, { ...zero, label: '10%', ledgerTotal: 11, mismatch: 1 }], total: zero, hasInvoices: false,
    bills: [{ reservationId: 1 }], billCount: 61, billRevenueTotal: 500, pageIndex: 2, pageSize: 50,
  };
  const page = u.toReconciliationPage(dto);
  assert.deepEqual([page.rows, page.totalRows, page.pageIndex, page.pageSize, page.total, page.source], [dto.bills, 61, 2, 50, null, dto]);
  assert.deepEqual(u.mismatchedGroups(dto).map((r) => r.label), ['10%']);
  assert.equal(u.mismatchedGroups({ rows: Array.from({ length: 25 }, () => ({ mismatch: 1 })) }).length, 20);
  assert.deepEqual(u.mismatchedGroups(null), []);
  assert.equal(u.isEmptyReconciliation(dto), false);
  assert.equal(u.isEmptyReconciliation({ rows: [{ ...zero }] }), true);
  assert.equal(u.isEmptyReconciliation({ rows: [{ ...zero, invoiceTotal: 9 }] }), false);
  assert.equal(u.isEmptyReconciliation(null), false);
  const kind = m.REVENUE_REPORT_RECONCILIATION;
  const f = u.defaultFilter(kind, ctx());
  assert.deepEqual([f.fromDate, f.toDate], ['2026-11-01', '2026-11-14']);
  assert.equal(u.filterError(kind, { ...f, toDate: '2026-11-15' }, '2026-11-14'), 'DATE_AFTER_SYSTEM');
  assert.equal(u.filterError(kind, f, '2026-11-14'), null);
});

test('Doanh thu không lưu trú (A-238): bằng 0 ở mọi dòng và dòng Tổng ⇒ ẩn cột; một dòng hoặc dòng Tổng khác 0 ⇒ hiện, ngay sau Doanh thu phòng', async () => {
  assert.equal(u.hasNonLodgingRevenue(null), false);
  assert.equal(u.hasNonLodgingRevenue({ rows: [{ nonLodgingRevenue: 0 }], total: { nonLodgingRevenue: 0 } }), false);
  assert.equal(u.hasNonLodgingRevenue({ rows: [{ nonLodgingRevenue: 0 }, { nonLodgingRevenue: 5 }], total: { nonLodgingRevenue: 0 } }), true, 'một dòng');
  assert.equal(u.hasNonLodgingRevenue({ rows: [], total: { nonLodgingRevenue: -5 } }), true, 'dòng Tổng');
  const cols = await loadTs(join(DIR, 'parts', 'revenue-report-columns.ts'), {
    stubs: { '@ui/table/g-cell/cell.model': 'export const cellDate = () => null; export const cellDateTime = () => null; export const cellPill = () => null;' },
  });
  cleanups.push(cols.cleanup);
  for (const fn of ['adrColumns', 'revparColumns']) {
    const keys = (show) => cols.mod[fn](false, { provisional: '' }, show).map((c) => c.key);
    assert.equal(keys(false).includes('nonLodgingRevenue'), false, `${fn}: ẩn`);
    assert.equal(keys(true)[keys(true).indexOf('roomRevenue') + 1], 'nonLodgingRevenue', `${fn}: hiện`);
  }
});
