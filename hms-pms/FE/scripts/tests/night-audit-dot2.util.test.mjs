// =============================================================================
// night-audit-dot2.util.test.mjs — hàm THUẦN của MOD-11 ĐỢT 2 (A-114): màn Đóng ngày (F-11-02 M1–M3), Mở lại ngày (F-11-03 M1–M3), Nhật ký đóng ngày (F-11-04 M1–M2).
//   Ca: độ dài lý do / ghi chú SAU khi bỏ khoảng trắng (biên 9 / 10 / 500 / 501), dải trạng thái, lý do khoá nút, ô lý do theo mã kiểm (bỏ trùng, giữ thứ tự, mã vướng REASON),
//   lệnh gửi (lý do theo control, ghi chú null), kết cục lệnh (mọi mã M3), hạn 60 phút của bản lưu tạm, lối sửa (route có thật / chưa có màn / NA-08 chờ duyệt / tham số lạ), hạn mở lại (CF-30 = 0),
//   chip Loại, lọc ngày từ–đến, ô «—», ngày dd/MM/yyyy KHÔNG qua múi giờ, fail-closed quyền.
//   Chạy: `npm run check:unit` hoặc `node --test scripts/tests/night-audit-dot2.util.test.mjs`. Đột biến thử trên BẢN SAO: đặt `NIGHT_AUDIT_DIR` trỏ tới bản sao thư mục module.
// =============================================================================

import test, { after } from 'node:test';
import assert from 'node:assert/strict';
import { join } from 'node:path';
import { APP, loadTs } from './_ts-loader.mjs';

const DIR = process.env.NIGHT_AUDIT_DIR || join(APP, 'features', 'main', 'night-audit');
const { mod, cleanup } = await loadTs(join(DIR, 'night-audit.util.ts'));
after(cleanup);

const closePreview = (over = {}) => ({
  previewRunId: 'run-1', hotelId: 1, hotelCode: 'KS01', hotelName: 'Hải Đăng', hasBusinessDate: true, businessDate: '2026-11-14T00:00:00', clockDate: '2026-11-15T00:00:00', nextDate: '2026-11-15T00:00:00',
  reopenDayWithinHours: 0, checkCount: 12, blockCount: 0, highWarningCount: 0, reasonWarningCount: 0, warningCount: 0, totalIssueCount: 0, durationMs: 340, canClose: true, message: null,
  reasonCheckCodes: [], checks: [], issues: [], issueTotal: 0, ...over,
});
const reopenPreview = (over = {}) => ({
  previewRunId: 'run-2', hotelId: 1, hotelCode: 'KS01', hotelName: 'Hải Đăng', hasBusinessDate: true, businessDate: '2026-11-15T00:00:00', reopenDate: '2026-11-14T00:00:00', expectedLogId: 77,
  latestIsClose: true, closedAt: '2026-11-15T00:30:00', reopenDayWithinHours: 24, deadline: '2026-11-16T00:30:00', deadlineState: 'OPEN', totalIssueCount: 0, durationMs: 120, canReopen: true, message: null,
  checks: [], issues: [], issueTotal: 0, ...over,
});
const issue = (over = {}) => ({
  checkCode: 'NA-37', module: 'MOD-11', issueCode: 'NGAY_HE_THONG_TRE', level: 'REASON', message: 'Trễ 2 ngày', groupKey: null, actorUser: null, actorName: null, actedAt: null,
  fixLink: null, needsSupport: false, checkTotal: 1, checkDetailCount: 1, ...over,
});

test('lý do mã kiểm: 10–500 ký tự SAU khi bỏ khoảng trắng (biên 9 / 10 / 500 / 501; khoảng trắng hai đầu không tính)', () => {
  assert.equal(mod.isValidReason('a'.repeat(9)), false);
  assert.equal(mod.isValidReason('a'.repeat(10)), true);
  assert.equal(mod.isValidReason(`   ${'a'.repeat(9)}   `), false, 'khoảng trắng hai đầu không được tính đủ 10');
  assert.equal(mod.isValidReason('a'.repeat(500)), true);
  assert.equal(mod.isValidReason(`  ${'a'.repeat(500)}  `), true, '500 ký tự + khoảng trắng vẫn hợp lệ (BE cắt trước khi đếm)');
  assert.equal(mod.isValidReason('a'.repeat(501)), false);
  assert.equal(mod.isValidReason(null), false);
});

test('ghi chú ≤ 500 sau khi bỏ khoảng trắng (trống được); lý do mở lại 1–500 bắt buộc', () => {
  assert.equal(mod.isValidNote(null), true);
  assert.equal(mod.isValidNote(''), true);
  assert.equal(mod.isValidNote(`${'b'.repeat(500)}     `), true);
  assert.equal(mod.isValidNote('b'.repeat(501)), false);
  assert.equal(mod.isValidReopenReason('   '), false, 'chỉ khoảng trắng = trống (REASON_REQUIRED)');
  assert.equal(mod.isValidReopenReason('x'), true);
  assert.equal(mod.isValidReopenReason('x'.repeat(501)), false);
  assert.equal(mod.cleanLength('  ab  '), 2);
});

test('ngày dd/MM/yyyy và giờ dd/MM/yyyy HH:mm cắt từ chuỗi (KHÔNG qua múi giờ); rỗng ⇒ chuỗi rỗng', () => {
  assert.equal(mod.dayText('2026-11-14T00:00:00'), '14/11/2026');
  assert.equal(mod.timeText('2026-11-15T23:30:59'), '15/11/2026 23:30');
  assert.equal(mod.dayText(null), '');
  assert.equal(mod.timeText('2026-11-15'), '15/11/2026');
});

test('dải trạng thái màn Đóng ngày: đỏ còn Chặn · vàng chỉ còn cảnh báo (cộng ba mức) · xanh sạch · chưa có ngày hệ thống ⇒ null', () => {
  assert.equal(mod.closeBand(closePreview({ hasBusinessDate: false })), null);
  const red = mod.closeBand(closePreview({ blockCount: 2, canClose: false }));
  assert.deepEqual([red.tone, red.text.key, red.text.params], ['error', 'night-audit.closeDay.bandBlocked', { date: '14/11/2026', n: 2 }]);
  const warn = mod.closeBand(closePreview({ highWarningCount: 1, reasonWarningCount: 1, warningCount: 3 }));
  assert.deepEqual([warn.tone, warn.text.params.n], ['warn', 5]);
  assert.equal(mod.closeBand(closePreview()).tone, 'ok');
  assert.equal(mod.closeBand(closePreview({ canClose: false })).tone, 'error', 'máy chủ nói không đóng được ⇒ đỏ dù đếm 0');
});

test('nút Đóng ngày khoá: đang chạy · chưa có dữ liệu · chưa có ngày hệ thống · còn Chặn; sạch ⇒ mở (null)', () => {
  assert.equal(mod.closeLockReason(closePreview(), true), 'night-audit.closeDay.lockBusy');
  assert.equal(mod.closeLockReason(null, false), 'night-audit.closeDay.lockNoData');
  assert.equal(mod.closeLockReason(closePreview({ hasBusinessDate: false }), false), 'night-audit.noDate');
  assert.equal(mod.closeLockReason(closePreview({ blockCount: 1 }), false), 'night-audit.closeDay.lockBlocked');
  assert.equal(mod.closeLockReason(closePreview({ warningCount: 4 }), false), null, 'cảnh báo KHÔNG khoá nút');
});

test('nút Mở lại ngày khoá khi máy chủ nói không được, thiếu ExpectedLogId hoặc ngày được mở lại; đủ ⇒ mở', () => {
  assert.equal(mod.reopenLockReason(reopenPreview(), false), null);
  assert.equal(mod.reopenLockReason(reopenPreview({ canReopen: false }), false), 'night-audit.reopen.lockBlocked');
  assert.equal(mod.reopenLockReason(reopenPreview({ expectedLogId: null }), false), 'night-audit.reopen.lockBlocked');
  assert.equal(mod.reopenLockReason(reopenPreview({ reopenDate: null }), false), 'night-audit.reopen.lockBlocked');
  assert.equal(mod.reopenLockReason(reopenPreview(), true), 'night-audit.closeDay.lockBusy');
});

test('hạn mở lại: CF-30 = 0 ⇒ «Không cho mở lại» + cách bật; còn hạn xanh, quá hạn đỏ (kèm giờ); không giới hạn; NONE ⇒ trống; ẩn thẻ Vướng đúng ba ca', () => {
  const notAllowed = mod.deadlineView('NOT_ALLOWED', null);
  assert.deepEqual([notAllowed.text.key, notAllowed.tone, notAllowed.hint], ['night-audit.reopen.deadlineNotAllowed', 'error', 'night-audit.reopen.deadlineHowTo']);
  assert.deepEqual(mod.deadlineView('OPEN', '2026-11-16T00:30:00'), { text: { key: 'night-audit.reopen.deadlineOpen', params: { time: '16/11/2026 00:30' } }, tone: 'success', hint: null });
  assert.equal(mod.deadlineView('EXPIRED', '2026-11-16T00:30:00').tone, 'error');
  assert.equal(mod.deadlineView('UNLIMITED', null).text.key, 'night-audit.reopen.deadlineUnlimited');
  assert.deepEqual(mod.deadlineView('NONE', null), { text: null, tone: null, hint: null });
  assert.equal(mod.reopenHidesIssues(reopenPreview()), false);
  for (const over of [{ latestIsClose: false }, { deadlineState: 'NOT_ALLOWED' }, { deadlineState: 'EXPIRED' }]) assert.equal(mod.reopenHidesIssues(reopenPreview(over)), true, JSON.stringify(over));
});

test('ô Lý do: MỘT ô cho MỖI mã kiểm cần lý do (bỏ trùng, giữ thứ tự máy chủ), nhãn lấy mã vướng mức REASON của đúng mã đó; control an toàn', () => {
  const issues = [issue({ checkCode: 'NA-12', issueCode: 'GIAO_DICH_GAN_CA_SAI', level: 'WARN' }), issue({ checkCode: 'NA-12', issueCode: 'GIAO_DICH_GAN_CA_SAI_R' }), issue()];
  const slots = mod.reasonSlots(['NA-37', 'NA-12', 'NA-37', ' '], issues);
  assert.deepEqual(slots, [
    { checkCode: 'NA-37', issueCode: 'NGAY_HE_THONG_TRE', control: 'reason_NA_37' },
    { checkCode: 'NA-12', issueCode: 'GIAO_DICH_GAN_CA_SAI_R', control: 'reason_NA_12' },
  ]);
  assert.equal(mod.reasonSlots(['NA-99'], [])[0].issueCode, '', 'mã kiểm không có dòng vướng trên trang ⇒ nhãn chỉ mã kiểm');
});

test('bảng «Cảnh báo sẽ được ghi lại»: bỏ Chặn, nặng trước (Cao → Cần lý do → Cảnh báo), rồi module, mã kiểm', () => {
  const rows = mod.warningRows([issue({ level: 'WARN', checkCode: 'NA-04' }), issue({ level: 'BLOCK', checkCode: 'NA-06' }), issue({ level: 'HIGH', checkCode: 'NA-34' }), issue({ level: 'REASON', checkCode: 'NA-37' })]);
  assert.deepEqual(rows.map((r) => r.level), ['HIGH', 'REASON', 'WARN']);
});

test('lệnh Đóng ngày: ExpectedDate = D, lý do đã bỏ khoảng trắng theo đúng control của từng ô, ghi chú trống ⇒ null; KHÔNG requestId / hotelId', () => {
  const slots = mod.reasonSlots(['NA-37'], [issue()]);
  const cmd = mod.buildCloseCommand('2026-11-14T00:00:00', slots, { reason_NA_37: '  Ca đêm quên đóng  ', reason_NA_12: 'không thuộc ô nào' }, '   ');
  assert.deepEqual(cmd, { expectedDate: '2026-11-14T00:00:00', note: null, checkReasons: [{ checkCode: 'NA-37', reason: 'Ca đêm quên đóng' }] });
  assert.ok(!('requestId' in cmd) && !('hotelId' in cmd));
});

test('lệnh Mở lại ngày: ExpectedDate = ngày hệ thống, ExpectedLogId của lượt xem trước, Note = lý do đã bỏ khoảng trắng', () => {
  assert.deepEqual(mod.buildReopenCommand(reopenPreview(), '  Đóng nhầm  '), { expectedDate: '2026-11-15T00:00:00', expectedLogId: 77, note: 'Đóng nhầm' });
});

test('dấu nội dung không phụ thuộc thứ tự khoá; đổi nội dung ⇒ đổi dấu', () => {
  assert.equal(mod.fingerprintOf({ b: 1, a: [{ y: 2, x: 1 }] }), mod.fingerprintOf({ a: [{ x: 1, y: 2 }], b: 1 }));
  assert.notEqual(mod.fingerprintOf({ note: 'a' }), mod.fingerprintOf({ note: 'b' }));
});

test('kết cục lệnh (M3): OK · ERR-DUP · ERR-DAY · ERR-STATE · ERR-BUSY · GATE_BLOCKED · WRITE_FAILED; mã khác / không mã ⇒ rejected', () => {
  const k = (ok, code, duplicate = false) => mod.outcomeKind({ ok, code, duplicate });
  assert.equal(k(true, 'OK'), 'ok');
  assert.equal(k(true, 'ERR-DUP', true), 'dup');
  assert.equal(k(false, 'ERR-DAY'), 'day');
  assert.equal(k(false, 'ERR-STATE'), 'state');
  assert.equal(k(false, 'ERR-BUSY'), 'busy');
  assert.equal(k(false, 'GATE_BLOCKED'), 'blocked');
  assert.equal(k(false, 'WRITE_FAILED'), 'failed');
  for (const code of ['ERR-INPUT', 'NOTE_TOO_LONG', 'CHECK_REASON_INVALID', 'REASON_REQUIRED', 'EXPECTED_LOG_INVALID', 'NO_SYSTEM_DATE', '']) assert.equal(k(false, code), 'rejected', code);
});

test('bản lưu tạm 60 phút: chưa đọc ⇒ hết hạn; 59:59 còn; đúng 60:00 hết', () => {
  const t0 = 1_000_000;
  assert.equal(mod.previewExpired(null, t0), true);
  assert.equal(mod.previewExpired(t0, t0 + 60 * 60 * 1000 - 1), false);
  assert.equal(mod.previewExpired(t0, t0 + 60 * 60 * 1000), true);
});

test('lối sửa: chỉ route FE có thật; NA-08 ca chờ duyệt ⇒ «Yêu cầu đóng ca» lọc shiftId; màn chưa có / ra ngoài / tham số lạ ⇒ không liên kết', () => {
  assert.deepEqual(mod.resolveFixLink('/main/reservation?reservationId=12'), { path: ['reservation'], queryParams: { reservationId: '12' } });
  assert.deepEqual(mod.resolveFixLink('/main/folio?reservationId=5'), { path: ['folio'], queryParams: { reservationId: '5' } });
  assert.deepEqual(mod.resolveFixLink('/main/shift?shiftId=3'), { path: ['shift'], queryParams: { shiftId: '3' } });
  assert.deepEqual(mod.resolveFixLink('/main/shift?closeRequestShiftId=9'), { path: ['shift', 'close-requests'], queryParams: { shiftId: '9' } });
  assert.equal(mod.resolveFixLink('/main/folio/room-charge'), null, 'màn tính tiền phòng chưa có ⇒ không gắn liên kết');
  for (const bad of [null, '', 'https://evil.example/main/folio', '//evil/main/folio', '/main/folio?x=<script>', '/main/../folio', '/admin/folio']) assert.equal(mod.resolveFixLink(bad), null, String(bad));
});

test('câu «Hiện n trong N vướng» chỉ khi tổng của kiểm lớn hơn số dòng đã trả; ô lọc Module bỏ trùng, giữ thứ tự', () => {
  assert.equal(mod.moreText(issue({ checkTotal: 200, checkDetailCount: 200 })), null);
  assert.deepEqual(mod.moreText(issue({ checkTotal: 250, checkDetailCount: 200 })), { key: 'night-audit.issue.more', params: { n: 200, total: 250, code: 'NA-37' } });
  assert.deepEqual(mod.moduleOptions([{ module: 'MOD-08' }, { module: 'MOD-10' }, { module: 'MOD-08' }]).map((x) => x.id), ['MOD-08', 'MOD-10']);
});

test('nhật ký: chip Loại đủ bốn nhóm (Tất cả = status null); Từ ngày > Đến ngày chặn, thiếu một đầu hợp lệ; ô số «—» khi không có dữ liệu kiểm; Loại 0 / 1 / 2', () => {
  assert.deepEqual(mod.actionCountRows({ all: 12, close: 9, reopen: 2, setDate: 1 }), [{ status: null, count: 12 }, { status: 0, count: 9 }, { status: 1, count: 2 }, { status: 2, count: 1 }]);
  assert.equal(mod.actionCountRows(null), null, 'phong bì không dữ liệu ⇒ chip về dấu chờ');
  assert.equal(mod.logRangeInvalid('2026-11-15', '2026-11-14'), true);
  assert.equal(mod.logRangeInvalid('2026-11-14', '2026-11-14'), false);
  assert.equal(mod.logRangeInvalid('2026-11-15', null), false);
  assert.equal(mod.logCountText({ hasCheckData: false }, 5), '—');
  assert.equal(mod.logCountText({ hasCheckData: true }, 0), '0', 'đếm 0 vẫn hiện 0');
  assert.deepEqual([0, 1, 2].map((a) => mod.logActionView(a).key), ['night-audit.log.actionClose', 'night-audit.log.actionReopen', 'night-audit.log.actionSetDate']);
});

test('tóm tắt kiểm theo người: «Tên: n»; người không tên ⇒ khoá gốc; phần còn lại «Khác»; rỗng ⇒ «—»', () => {
  const line = { checkCode: 'NA-04', level: 'W', issueCount: 5, byUser: [{ key: 'u7', userId: 7, userName: 'Lê Văn C', count: 3 }, { key: 'u9', userId: 9, userName: null, count: 1 }, { key: 'khac', userId: null, userName: null, count: 1 }], reason: null, raw: '', parsed: true };
  assert.equal(mod.summaryUsersText(line, 'Khác'), 'Lê Văn C: 3, u9: 1, Khác: 1');
  assert.equal(mod.summaryUsersText({ ...line, byUser: [] }, 'Khác'), '—');
});

test('fail-closed quyền: controller đã khai mà thiếu RoleAction ⇒ khoá giả cho đủ bốn hành động; quyền có sẵn giữ nguyên; chưa khai ⇒ không đụng', () => {
  const rk = { Index: 'h-index' };
  mod.failClosedRoleKeys(rk, true);
  assert.deepEqual(rk, { Index: 'h-index', Detail: '__no-role-Detail__', CloseDay: '__no-role-CloseDay__', ReopenDay: '__no-role-ReopenDay__', SetDate: '__no-role-SetDate__', ScanIndex: '__no-role-ScanIndex__', ScanRun: '__no-role-ScanRun__', ScanExport: '__no-role-ScanExport__' });
  const untouched = {};
  mod.failClosedRoleKeys(untouched, false);
  assert.deepEqual(untouched, {});
});

test('lượt cũ / khách sạn đổi / nơi đã đóng ⇒ bỏ kết quả (lessons #25)', () => {
  assert.equal(mod.staleTurn(false, 5, 5), false);
  assert.equal(mod.staleTurn(false, 5, 6), true);
  assert.equal(mod.staleTurn(true, 5, 5), true);
});

test('needsSupport: không có lối sửa mở được (trống / màn chưa có) mà có đối tượng ⇒ «Cần hỗ trợ kỹ thuật»; có lối sửa ⇒ không (R-11-02-16, review #24 m7)', () => {
  assert.equal(mod.needsSupport(issue({ fixLink: null, groupKey: 'Đơn 5', needsSupport: true })), true, 'NA-06: máy chủ bỏ FixLink, đặt NeedsSupport');
  assert.equal(mod.needsSupport(issue({ fixLink: '/main/folio/room-charge', groupKey: 'Đơn 5', needsSupport: false })), true, 'liên kết tới màn chưa có ⇒ vẫn báo hỗ trợ');
  assert.equal(mod.needsSupport(issue({ fixLink: '/main/reservation?reservationId=12', groupKey: 'Đơn BK-1', needsSupport: false })), false);
  assert.equal(mod.needsSupport(issue({ fixLink: null, groupKey: null, needsSupport: false })), false, 'vướng không có đối tượng (NA-37) ⇒ không hiện');
});
