// =============================================================================
// night-audit-dot3.util.test.mjs — hàm THUẦN của MOD-11 ĐỢT 3 (A-135): Sửa ngày hệ thống (F-11-05) + Rà soát dữ liệu (F-11-06) + phần còn lại của A-134 (blockCount).
//   Ca: ngày ISO không qua múi giờ, lý do khoá nút Sửa ngày (mọi nhánh, gồm lượt cũ khác N đang chọn), lệnh gửi theo lượt xem trước (ExpectedLogId null hợp lệ), khoảng rà soát
//   (thứ tự lỗi như máy chủ, trần 31 ngày kể cả CF-32 lớn hơn, biên 31 / 32), nhóm kết quả module → ngày, pill UNSUPPORTED KHÔNG phải Đạt, tham số đọc / xuất bỏ ô trống, khoá Xuất.
//   Chạy: `npm run check:unit` hoặc `node --test scripts/tests/night-audit-dot3.util.test.mjs`. Đột biến thử trên BẢN SAO: đặt `NIGHT_AUDIT_DIR` trỏ tới bản sao thư mục module.
// =============================================================================

import test, { after } from 'node:test';
import assert from 'node:assert/strict';
import { join } from 'node:path';
import { APP, loadTs } from './_ts-loader.mjs';

const DIR = process.env.NIGHT_AUDIT_DIR || join(APP, 'features', 'main', 'night-audit');
const { mod: sd, cleanup: c1 } = await loadTs(join(DIR, 'set-date', 'night-audit-set-date.util.ts'));
const { mod: sc, cleanup: c2 } = await loadTs(join(DIR, 'scan', 'night-audit-scan.util.ts'));
const { mod: util, cleanup: c3 } = await loadTs(join(DIR, 'night-audit.util.ts'));
after(() => { c1(); c2(); c3(); });

const setPreview = (over = {}) => ({
  previewRunId: 'run-9', hotelId: 1, hotelCode: 'KS01', hotelName: 'Hải Đăng', hasBusinessDate: true, businessDate: '2026-11-21T00:00:00', clockDate: '2026-11-22T00:00:00', maxDate: '2026-11-23T00:00:00',
  lastClosedDate: null, expectedLogId: null, newDate: '2026-11-22T00:00:00', fromDate: '2026-11-21T00:00:00', dateErrorCode: null, dateErrorMessage: null, checkCount: 4, totalIssueCount: 0, blockCount: 0,
  durationMs: 20, canSetDate: true, message: null, checks: [], issues: [], issueTotal: 0, ...over,
});

test('isoDay: Date của ô chọn ⇒ ngày lịch người dùng thấy (không lùi một ngày khi đổi UTC); chuỗi ISO cắt phần ngày; trống / sai ⇒ null', () => {
  assert.equal(sd.isoDay(new Date(2026, 10, 1, 0, 0, 0)), '2026-11-01');
  assert.equal(sd.isoDay(new Date(2026, 10, 30, 23, 59, 0)), '2026-11-30');
  assert.equal(sd.isoDay('2026-11-21T00:00:00'), '2026-11-21');
  assert.equal(sd.isoDay(''), null);
  assert.equal(sd.isoDay('21/11/2026'), null);
  assert.equal(sd.isoDay(new Date('x')), null);
  assert.equal(sd.isoDay(null), null);
});

test('dayAsDate: yyyy-MM-dd ⇒ Date 00:00 theo ngày lịch địa phương (ô ct-date); trống / sai ⇒ null', () => {
  const d = sd.dayAsDate('2026-11-01T00:00:00');
  assert.deepEqual([d.getFullYear(), d.getMonth(), d.getDate(), d.getHours()], [2026, 10, 1, 0]);
  assert.equal(sd.isoDay(sd.dayAsDate('2026-12-31')), '2026-12-31', 'đi về không lệch ngày');
  assert.equal(sd.dayAsDate(null), null);
  assert.equal(sd.dayAsDate('x'), null);
});

test('khoá nút Sửa ngày (R-11-05-30): đang xử lý · chưa có ngày hệ thống · chưa chọn N · lượt xem trước của N khác · N vi phạm · còn Chặn · mở', () => {
  assert.equal(sd.setDateLockReason(setPreview(), '2026-11-22', true), 'night-audit.setDate.lockBusy');
  assert.equal(sd.setDateLockReason(setPreview({ hasBusinessDate: false }), '2026-11-22', false), 'night-audit.setDate.lockNoDate');
  assert.equal(sd.setDateLockReason(null, '2026-11-22', false), 'night-audit.setDate.lockNoDate');
  assert.equal(sd.setDateLockReason(setPreview(), null, false), 'night-audit.setDate.lockPick');
  assert.equal(sd.setDateLockReason(setPreview(), '2026-11-23', false), 'night-audit.setDate.lockStale', 'lượt xem trước là của N khác ⇒ không cho gửi');
  assert.equal(sd.setDateLockReason(setPreview({ dateErrorCode: 'NEW_DATE_SAME', canSetDate: false }), '2026-11-22', false), 'night-audit.setDate.lockDate');
  assert.equal(sd.setDateLockReason(setPreview({ canSetDate: false, blockCount: 1 }), '2026-11-22', false), 'night-audit.setDate.lockBlocked');
  assert.equal(sd.setDateLockReason(setPreview(), '2026-11-22', false), null);
});

test('lệnh Sửa ngày: N · D · ExpectedLogId CỦA lượt xem trước (null hợp lệ khi chưa có nhật ký), lý do đã cắt; không có requestId (gắn theo ý định)', () => {
  assert.deepEqual(sd.buildSetDateCommand(setPreview(), '  nhập sai ngày bắt đầu  '), { newDate: '2026-11-22', expectedDate: '2026-11-21', expectedLogId: null, note: 'nhập sai ngày bắt đầu' });
  assert.equal(sd.buildSetDateCommand(setPreview({ expectedLogId: 12 }), 'x').expectedLogId, 12);
  assert.equal(sd.buildSetDateCommand(setPreview(), '   ').note, null);
  assert.ok(!('requestId' in sd.buildSetDateCommand(setPreview(), 'x')));
});

test('câu xác nhận + khoảng chọn được: «từ D sang N»; có L ⇒ «Sau L, tới C + 1», chưa có ⇒ «Tới C + 1»', () => {
  assert.deepEqual(sd.setDateConfirmParams(setPreview()), { from: '21/11/2026', to: '22/11/2026' });
  assert.deepEqual(sd.setDateRangeText(setPreview()), { key: 'night-audit.setDate.rangeMax', params: { max: '23/11/2026' } });
  assert.deepEqual(sd.setDateRangeText(setPreview({ lastClosedDate: '2026-11-20T00:00:00' })), { key: 'night-audit.setDate.rangeAfter', params: { last: '20/11/2026', max: '23/11/2026' } });
});

test('khoảng rà soát (R-11-06-6, 29): thiếu ⇒ Từ > Đến ⇒ Đến > ngày hệ thống ⇒ quá trần; trần 31 kể cả khi máy chủ trả maxDays lớn hơn; biên 31 / 32 ngày', () => {
  const D = '2026-11-21T00:00:00';
  assert.equal(sc.scanRangeError(null, '2026-11-21', D, 31).key, 'night-audit.scan.errDate');
  assert.equal(sc.scanRangeError('2026-11-22', '2026-11-21', D, 31).key, 'night-audit.scan.errFromAfterTo');
  assert.deepEqual(sc.scanRangeError('2026-11-20', '2026-11-22', D, 31), { key: 'night-audit.scan.errToAfterSystem', params: { date: '21/11/2026' } });
  assert.equal(sc.scanRangeError('2026-10-22', '2026-11-21', D, 31), null, '31 ngày tính cả hai đầu — hợp lệ');
  assert.deepEqual(sc.scanRangeError('2026-10-21', '2026-11-21', D, 31), { key: 'night-audit.scan.errTooLong', params: { n: 31 } }, '32 ngày');
  assert.deepEqual(sc.scanRangeError('2026-10-21', '2026-11-21', D, 40), { key: 'night-audit.scan.errTooLong', params: { n: 31 } }, 'CF-32 = 40 vẫn trần 31 (A-135)');
  assert.deepEqual(sc.scanRangeError('2026-11-16', '2026-11-21', D, 5), { key: 'night-audit.scan.errTooLong', params: { n: 5 } });
  assert.equal(sc.scanDayCount('2026-10-31', '2026-11-01'), 2, 'qua tháng');
  assert.equal(sc.scanDayCount('2027-03-28', '2027-03-28'), 1);
});

test('lệnh Chạy rà soát: ngày yyyy-MM-dd, bộ lọc trống ⇒ null', () => {
  assert.deepEqual(sc.buildScanCommand({ from: '2026-11-14', to: '2026-11-21', module: '', checkCode: null }), { fromDate: '2026-11-14', toDate: '2026-11-21', module: null, checkCode: null });
  assert.deepEqual(sc.buildScanCommand({ from: '2026-11-14', to: '2026-11-21', module: 'MOD-08', checkCode: 'NA-06' }).checkCode, 'NA-06');
});

test('nhóm kết quả (R-11-06-17): theo module, module có vướng trước; trong nhóm theo ngày tăng dần, dòng không gắn ngày xuống cuối, rồi mã kiểm', () => {
  const row = (module, date, checkCode, issueCount = 0, status = 'PASS') => ({ module, date, checkCode, issueCount, status, kind: 'DAILY', detailCount: 0, durationMs: 1, note: null });
  const groups = sc.groupScanRows([
    row('MOD-08', '2026-11-21T00:00:00', 'NA-07'), row('MOD-08', '2026-11-20T00:00:00', 'NA-07'), row('MOD-08', null, 'NA-15', 0, 'UNSUPPORTED'), row('MOD-08', '2026-11-20T00:00:00', 'NA-06'),
    row('MOD-10', '2026-11-20T00:00:00', 'NA-11', 3, 'BLOCK'), row('MOD-06', null, 'NA-25'),
  ]);
  assert.deepEqual(groups.map((g) => g.module), ['MOD-10', 'MOD-06', 'MOD-08']);
  assert.deepEqual(groups[2].rows.map((r) => `${r.date ?? '-'}|${r.checkCode}`), ['2026-11-20T00:00:00|NA-06', '2026-11-20T00:00:00|NA-07', '2026-11-21T00:00:00|NA-07', '-|NA-15']);
  assert.equal(groups[0].issueCount, 3);
  assert.deepEqual(sc.groupScanRows(null), []);
});

test('pill trạng thái: UNSUPPORTED ⇒ «Chưa hỗ trợ rà soát» tông thông tin — KHÔNG bao giờ trùng pill Đạt (A-135: không giả đạt)', () => {
  const u = sc.scanStatusTone('UNSUPPORTED');
  assert.equal(u.key, 'night-audit.scan.unsupported');
  assert.notEqual(u.tone, 'success');
  assert.notEqual(u.key, util.checkStatusTone('PASS').key);
  assert.deepEqual(sc.scanStatusTone('BLOCK'), util.checkStatusTone('BLOCK'));
});

test('đọc / xuất từ bản tạm: đúng bộ lọc đang hiển thị, bỏ ô trống; ngày về yyyy-MM-dd; khoá Xuất khi chưa có lượt / đang chạy; ngày chưa xong', () => {
  const r = { scanRunId: 'scan-1', days: [{ date: '2026-11-20T00:00:00', done: true }, { date: '2026-11-21T00:00:00', done: false }] };
  assert.deepEqual(sc.scanIssueQuery(r, { date: '', level: null }), { scanRunId: 'scan-1' });
  assert.deepEqual(sc.scanIssueQuery(r, { date: '2026-11-21T00:00:00', level: 'BLOCK' }, 2, 100), { scanRunId: 'scan-1', date: '2026-11-21', level: 'BLOCK', pageIndex: 2, pageSize: 100 });
  assert.equal(sc.scanExportLocked(null, false), true);
  assert.equal(sc.scanExportLocked(r, true), true);
  assert.equal(sc.scanExportLocked(r, false), false);
  assert.deepEqual(sc.unfinishedDays(r).map((d) => d.date), ['2026-11-21T00:00:00']);
});

test('lựa chọn mã kiểm theo module; danh sách quyền fail-closed có đủ bốn hành động đợt 3', () => {
  const info = { checks: [{ checkCode: 'NA-06', module: 'MOD-08', kind: 'DAILY', supported: true }, { checkCode: 'NA-11', module: 'MOD-10', kind: 'DAILY', supported: true }] };
  assert.deepEqual(sc.scanCheckChoices(info, 'MOD-10').map((c) => c.checkCode), ['NA-11']);
  assert.equal(sc.scanCheckChoices(info, null).length, 2);
  for (const a of ['SetDate', 'ScanIndex', 'ScanRun', 'ScanExport']) assert.ok(util.NIGHT_AUDIT_ROLE_ACTIONS.includes(a), a);
  const roleKey = {};
  util.failClosedRoleKeys(roleKey, true);
  assert.equal(roleKey.ScanExport, '__no-role-ScanExport__');
});

test('mã từ chối + NOT_SCANNED (review đợt 3 / A-138): mã đọc từ data.resultCode hoặc field; dòng NOT_SCANNED là «Chưa rà soát» tông cảnh báo, không phải Đạt', () => {
  assert.equal(sc.scanRejectCode({ data: { resultCode: 'SCAN_RUN_EXPIRED' } }), 'SCAN_RUN_EXPIRED');
  assert.equal(sc.scanRejectCode({ data: null, field: 'PAGE_INVALID' }), 'PAGE_INVALID');
  assert.equal(sc.scanRejectCode({ status: true, data: { resultCode: null } }), null);
  assert.equal(sc.scanRejectCode(null), null);
  const t = sc.scanStatusTone('NOT_SCANNED');
  assert.equal(t.key, 'night-audit.scan.notScanned');
  assert.notEqual(t.tone, 'success');
});
