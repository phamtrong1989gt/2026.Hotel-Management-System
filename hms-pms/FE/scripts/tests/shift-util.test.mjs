// =============================================================================
// shift-util.test.mjs — canh HÀM THUẦN của module Ca làm việc (src/app/features/main/shift/shift.util.ts, #26):
//   (1) số tiền / lý do khớp câu máy chủ (ShiftRules.IsWholeMoney, Clean); (2) nút của «Ca của tôi» theo trạng thái (đếm mù: Đóng ca chỉ mở SAU khi đã Xem; PendingClose chỉ còn Rút);
//   (3) thân lệnh LUÔN đủ trường (lessons #13) + dấu nội dung bỏ requestId; (4) kết cục lệnh ghi; (5) lần chờ RequestId mô phỏng cùng RequestIntent THẬT (lessons #22): mất phản hồi đã / chưa ghi × bấm lại ·
//   tải lại · đổi nội dung; (6) gộp bản đọc lại tham số: ô chưa chạm lấy giá trị mới, ô đã chạm giữ (lessons #20); (7) dừng sau await (lessons #25); (8) bộ lọc ngày / trạng thái; (9) quyền FAIL-CLOSED.
//   Giới hạn nói thẳng: KHÔNG dựng component / gọi BE / xem trình duyệt. Đột biến thử trên BẢN SAO: đặt `SHIFT_FE_DIR` (thư mục module).
//   Chạy: `node --test scripts/tests/shift-util.test.mjs` hoặc `npm run check:unit`.
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { join } from 'node:path';
import { APP, loadTs } from './_ts-loader.mjs';

const DIR = process.env.SHIFT_FE_DIR || join(APP, 'features', 'main', 'shift');
let u;
let m;
let intentMod;
const cleanups = [];

before(async () => {
  const util = await loadTs(join(DIR, 'shift.util.ts'));
  const model = await loadTs(join(DIR, 'shift.model.ts'));
  const intent = await loadTs(join(APP, 'features', 'shared', 'request-intent.util.ts'));
  u = util.mod;
  m = model.mod;
  intentMod = intent.mod;
  cleanups.push(util.cleanup, model.cleanup, intent.cleanup);
});

after(() => cleanups.forEach((c) => c && c()));

const current = (over = {}) => ({
  hasShift: true, shiftId: 1, status: 0, openedAt: '2026-11-29T08:00:00', openMinutes: 90, openingCash: 100, shiftDefinitionId: null, shiftDefinitionName: null, isOverdue: false,
  maxShiftHours: 24, recountCount: 0, maxRecountCount: null, hasViewedDifference: false, pendingPayoutCount: 0, closeRequestId: null, requestCountedCash: null,
  requestDifferenceReason: null, requestCloseNote: null, requestCreatedDate: null, ...over,
});

test('lọc Giờ đóng: bỏ khoảng Giờ mở MẶC ĐỊNH, thôi lọc thì đặt lại; khoảng người dùng tự chọn giữ nguyên', () => {
  const applied = { openedAtFrom: '2026-12-07', openedAtTo: '2026-12-13' };
  const params = { ...applied, closedAtFrom: '2026-12-07', closedAtTo: '2026-12-07' };
  assert.equal(u.syncOpenedWindow(params, applied, false), true);
  assert.deepEqual(params, { closedAtFrom: '2026-12-07', closedAtTo: '2026-12-07' }, 'ca mở trước khoảng mặc định không bị cắt');

  // Đang lọc Giờ đóng rồi tự chọn lại đúng khoảng mặc định: giữ, không xoá lần nữa.
  Object.assign(params, applied);
  assert.equal(u.syncOpenedWindow(params, applied, true), true);
  assert.equal(params.openedAtFrom, '2026-12-07');

  const own = { openedAtFrom: '2026-12-01', openedAtTo: '2026-12-13', closedAtFrom: '2026-12-07' };
  assert.equal(u.syncOpenedWindow(own, applied, false), true);
  assert.equal(own.openedAtFrom, '2026-12-01', 'khoảng tự chọn được giữ');

  const cleared = {};
  assert.equal(u.syncOpenedWindow(cleared, applied, true), false);
  assert.deepEqual(cleared, applied, 'thôi lọc Giờ đóng ⇒ về khoảng mặc định');

  const oneShift = { id: 5, closedAtFrom: '2026-12-07' };
  assert.equal(u.syncOpenedWindow(oneShift, null, false), true, 'đang xem một ca: không có khoảng để bỏ');
  assert.deepEqual(oneShift, { id: 5, closedAtFrom: '2026-12-07' });
});

// ── (1) số tiền / lý do ────────────────────────────────────────────────────
test('số tiền: nguyên từ 0 tới 13 chữ số; âm / thập phân / quá 13 chữ số / không phải số bị từ chối', () => {
  for (const ok of [0, 1, 1_000_000, 9_999_999_999_999]) assert.equal(u.isWholeMoney(ok), true, String(ok));
  for (const bad of [-1, 1.5, 10_000_000_000_000, null, undefined, '10', Number.NaN]) assert.equal(u.isWholeMoney(bad), false, String(bad));
});

test('lý do: cắt hai đầu, toàn khoảng trắng coi là trống, > 500 ký tự là quá dài', () => {
  assert.equal(u.cleanText('  abc '), 'abc');
  assert.equal(u.cleanText('   '), null);
  assert.equal(u.reasonIssue('   ', true), 'required');
  assert.equal(u.reasonIssue('   ', false), null);
  assert.equal(u.reasonIssue('x'.repeat(500), true), null);
  assert.equal(u.reasonIssue('x'.repeat(501), true), 'tooLong');
});

test('Mở ca: lý do chỉ bắt khi CÓ số bàn giao và tiền nhập KHÁC số đó', () => {
  assert.equal(u.openingReasonRequired(900, 800), true);
  assert.equal(u.openingReasonRequired(800, 800), false);
  assert.equal(u.openingReasonRequired(900, null), false);
  assert.equal(u.newEqualsOld(500, 500), true);
  assert.equal(u.newEqualsOld(501, 500), false);
});

// ── (2) nút của «Ca của tôi» ───────────────────────────────────────────────
test('mineActions: chưa có ca ⇒ chỉ Mở ca (bị chặn thì khoá); Open ⇒ sửa / đóng; PendingClose ⇒ chỉ Rút', () => {
  assert.equal(u.mineActions(null, false).canOpen, false);
  assert.deepEqual({ ...u.mineActions(current({ hasShift: false }), false) }, { canOpen: true, canEditOpening: false, canClose: false, canWithdraw: false, pendingNote: false });
  assert.equal(u.mineActions(current({ hasShift: false }), true).canOpen, false);
  const open = u.mineActions(current(), false);
  assert.equal(open.canEditOpening && open.canClose, true, 'đóng thẳng, không đòi «Xem chênh lệch» trước');
  const pending = u.mineActions(current({ status: 2 }), false);
  assert.deepEqual([pending.canWithdraw, pending.canEditOpening, pending.canClose], [true, false, false]);
  assert.equal(u.mineActions(current({ pendingPayoutCount: 2 }), false).canClose, false, 'còn khoản chi chờ ⇒ khoá Đóng (R-10-02-15)');
});

test('thời gian đã mở dạng Hh Mm', () => {
  assert.equal(u.openDurationText(90), '1h 30m');
  assert.equal(u.openDurationText(5), '0h 05m');
  assert.equal(u.openDurationText(-3), '0h 00m');
});

// ── (3) thân lệnh LUÔN đủ trường ───────────────────────────────────────────
test('thân lệnh: mọi trường có mặt kể cả null (client bỏ trường không được lặng lẽ đổi cờ — lessons #13)', () => {
  assert.deepEqual(Object.keys(u.buildOpenPayload({}, 'r')).sort(), ['openNote', 'openingCash', 'openingReason', 'requestId', 'shiftDefinitionId']);
  assert.deepEqual(Object.keys(u.buildEditOpeningPayload({}, 'r')).sort(), ['editReason', 'newOpeningCash', 'requestId']);
  assert.deepEqual(Object.keys(u.buildViewPayload(null, null, null, 'r')).sort(), ['countedCash', 'rejectedCloseRequestId', 'requestId', 'shiftId']);
  assert.deepEqual(Object.keys(u.buildClosePayload({}, null, 'r')).sort(), ['closeNote', 'countedCash', 'differenceReason', 'expectedCashSeen', 'requestId']);
  assert.deepEqual(Object.keys(u.buildForcePayload(1, 2, 3, 'x', 'r')).sort(), ['countedCash', 'expectedCashSeen', 'forceReason', 'requestId', 'shiftId']);
  assert.deepEqual(Object.keys(u.buildWithdrawPayload(' x ', 'r')).sort(), ['requestId', 'withdrawReason']);
  assert.deepEqual(u.buildDecidePayload(5, '  ghi chú ', 'r'), { closeRequestId: 5, decisionNote: 'ghi chú', requestId: 'r' });
  const setting = u.buildSettingPayload({ useThreshold: false, differenceThreshold: 9, useLimit: false, payoutApprovalLimit: 9, useRecount: false, maxRecountCount: 9, sharedCashDrawer: false, maxShiftHours: null }, null, 'r');
  assert.deepEqual(Object.keys(setting).sort(), ['differenceThreshold', 'expectedUpdatedDate', 'maxRecountCount', 'maxShiftHours', 'payoutApprovalLimit', 'requestId', 'sharedCashDrawer']);
  assert.deepEqual([setting.differenceThreshold, setting.payoutApprovalLimit, setting.maxRecountCount], [null, null, null], 'công tắc tắt ⇒ giá trị trống (R-10-06-10)');
});

test('thân lệnh Đóng: số đếm đang gõ, số phải có trong két của phiếu, chữ đã cắt khoảng trắng', () => {
  const p = u.buildClosePayload({ countedCash: 1_200_000, differenceReason: ' lẻ ', closeNote: '  ' }, 1_250_000, 'r1');
  assert.deepEqual(p, { countedCash: 1_200_000, expectedCashSeen: 1_250_000, differenceReason: 'lẻ', closeNote: null, requestId: 'r1' });
});

test('dấu nội dung: bỏ requestId, cùng nội dung ⇒ cùng dấu, đổi một trường ⇒ khác dấu', () => {
  const a = u.fingerprintOf(u.buildWithdrawPayload('lý do', 'id-1'));
  assert.equal(a, u.fingerprintOf(u.buildWithdrawPayload('lý do', 'id-2')));
  assert.notEqual(a, u.fingerprintOf(u.buildWithdrawPayload('lý do khác', 'id-1')));
});

// ── (4) kết cục ────────────────────────────────────────────────────────────
test('kết cục: ok / dup / state / busy / field / blocked / other', () => {
  assert.equal(u.outcomeKind(true, 'OK', ''), 'ok');
  assert.equal(u.outcomeKind(true, 'ERR-DUP', ''), 'dup');
  assert.equal(u.outcomeKind(false, 'ERR-STATE', ''), 'state');
  assert.equal(u.outcomeKind(false, 'ERR-BUSY', ''), 'busy');
  assert.equal(u.outcomeKind(false, '', 'OpeningCash'), 'field');
  assert.equal(u.outcomeKind(false, 'ALREADY_OPEN', ''), 'blocked');
  assert.equal(u.outcomeKind(false, '', ''), 'other');
  assert.equal(u.openBlocked('ALREADY_OPEN'), true);
  assert.equal(u.openBlocked('SHARED_DRAWER_BUSY'), true);
  assert.equal(u.openBlocked('ERR-BUSY'), false);
});

// ── (5) lần chờ RequestId với RequestIntent THẬT ───────────────────────────
function fakeStorage() {
  const map = new Map();
  return { getItem: (k) => map.get(k) ?? null, setItem: (k, v) => map.set(k, v), removeItem: (k) => map.delete(k) };
}
function counter() { let n = 0; return () => `id-${++n}`; }

test('RequestId: bấm lại sau khi MẤT phản hồi dùng đúng mã cũ; sau OK / ERR-STATE là ý định MỚI', () => {
  const storage = fakeStorage();
  const intent = new intentMod.RequestIntent(storage, 'k', new Map(), counter());
  const fp = u.fingerprintOf(u.buildWithdrawPayload('x', ''));
  const first = intent.next(fp);
  const again = intent.next(fp);   // mất phản hồi, bấm lại
  assert.equal(again.requestId, first.requestId);
  intent.settle(first.requestId);   // OK / ERR-STATE đã lưu
  assert.notEqual(intent.next(fp).requestId, first.requestId);
});

test('RequestId: tải lại trang giữ mã chờ theo kho; đổi nội dung KHI mã cũ còn chờ vẫn dùng mã đang chờ (không ghi hai phiếu)', () => {
  const storage = fakeStorage();
  const fp1 = u.fingerprintOf(u.buildClosePayload({ countedCash: 10 }, 20, ''));
  const fp2 = u.fingerprintOf(u.buildClosePayload({ countedCash: 11 }, 20, ''));
  const a = new intentMod.RequestIntent(storage, 'k', new Map(), counter());
  const sent = a.next(fp1);
  const reloaded = new intentMod.RequestIntent(storage, 'k', new Map(), counter());
  assert.equal(reloaded.next(fp1).requestId, sent.requestId, 'tải lại: cùng nội dung ⇒ cùng mã');
  const changed = reloaded.next(fp2);
  assert.equal(changed.requestId, sent.requestId, 'mã chờ chưa rõ kết quả ⇒ giữ để máy chủ trả kết quả cũ, không ghi lần hai');
  assert.equal(changed.sameContent, false, 'đã đổi nội dung ⇒ nơi gọi KHÔNG báo «đúng lần đang làm»');
});

test('RequestId: bị từ chối RÕ (mã chặn) thì trừ lần gửi; mã vẫn dùng lại được', () => {
  const intent = new intentMod.RequestIntent(fakeStorage(), 'k', new Map(), counter());
  const fp = u.fingerprintOf(u.buildOpenPayload({ openingCash: 5 }, ''));
  const first = intent.next(fp);
  intent.reject(first.requestId);
  assert.equal(intent.next(fp).requestId, first.requestId, 'mã của nơi gọi giữ cho lần gửi sau (R-10-01-21)');
});

// ── (6) gộp bản đọc lại tham số ────────────────────────────────────────────
const dto = (over = {}) => ({ hasRow: true, differenceThreshold: 100, payoutApprovalLimit: null, maxRecountCount: 2, sharedCashDrawer: false, maxShiftHours: 12, updatedDate: '2026-11-29T10:00:00.1234567', updatedUser: 1, knownUserCount: 3, ...over });

test('tham số: công tắc «Dùng …» suy từ cột không trống; công tắc tắt ⇒ giá trị trống khi gửi', () => {
  const form = u.settingFormOf(dto());
  assert.deepEqual([form.useThreshold, form.useLimit, form.useRecount], [true, false, true]);
  assert.equal(u.settingUnchanged(form, dto()), true);
  assert.equal(u.settingUnchanged({ ...form, differenceThreshold: 200 }, dto()), false);
  assert.equal(u.settingUnchanged({ ...form, useRecount: false }, dto()), false);
  // Chưa có dòng tham số: máy chủ có thể bỏ hẳn cột trống (undefined) — công tắc vẫn TẮT, không bật với ô giá trị trống.
  const bare = u.settingFormOf({ hasRow: false, sharedCashDrawer: true });   // máy chủ trả két chung = bật khi chưa có dòng (decisions #49)
  assert.deepEqual([bare.useThreshold, bare.useLimit, bare.useRecount], [false, false, false]);
  assert.equal(bare.sharedCashDrawer, true, 'form lấy đúng giá trị máy chủ trả');
});

test('tham số: lỗi theo ô chỉ khi công tắc BẬT (câu khoá i18n khớp máy chủ)', () => {
  const base = u.settingFormOf(dto({ differenceThreshold: null, maxRecountCount: null, maxShiftHours: null }));
  assert.deepEqual(u.settingIssues(base), {});
  assert.deepEqual(u.settingIssues({ ...base, useThreshold: true, differenceThreshold: -1 }), { differenceThreshold: 'threshold' });
  assert.deepEqual(u.settingIssues({ ...base, useLimit: true, payoutApprovalLimit: 1.5 }), { payoutApprovalLimit: 'limit' });
  assert.deepEqual(u.settingIssues({ ...base, useRecount: true, maxRecountCount: 100 }), { maxRecountCount: 'recount' });
  assert.deepEqual(u.settingIssues({ ...base, maxShiftHours: 169 }), { maxShiftHours: 'hours' });
  assert.deepEqual(u.settingIssues({ ...base, maxShiftHours: 1 }), {});
});

test('gộp bản đọc lại: ô CHƯA chạm lấy giá trị mới của máy chủ, ô ĐÃ chạm giữ giá trị người dùng (lessons #20)', () => {
  const mine = { ...u.settingFormOf(dto()), differenceThreshold: 555 };
  const fresh = dto({ differenceThreshold: 100, maxRecountCount: 5, sharedCashDrawer: true });   // người khác đổi hạn đếm lại và két chung
  const merged = u.mergeSetting(mine, fresh, new Set(['differenceThreshold']));
  assert.equal(merged.differenceThreshold, 555, 'ô đã chạm giữ');
  assert.equal(merged.maxRecountCount, 5, 'ô chưa chạm lấy giá trị mới');
  assert.equal(merged.sharedCashDrawer, true, 'công tắc chưa chạm lấy giá trị mới');
});

test('cảnh báo «khách sạn ít người»: đặt ngưỡng HOẶC hạn mức mà ≤ 1 người dùng', () => {
  assert.equal(u.fewUsersWarning({ differenceThreshold: 1, payoutApprovalLimit: null }, 1), true);
  assert.equal(u.fewUsersWarning({ differenceThreshold: null, payoutApprovalLimit: 0 }, 0), true);
  assert.equal(u.fewUsersWarning({ differenceThreshold: 1, payoutApprovalLimit: null }, 2), false);
  assert.equal(u.fewUsersWarning({ differenceThreshold: null, payoutApprovalLimit: null }, 1), false);
});

// ── (7) dừng sau await ─────────────────────────────────────────────────────
test('dừng: trang đã huỷ / khách sạn đổi giữa lượt / hộp «bỏ thay đổi» đang mở ⇒ KHÔNG gửi', () => {
  assert.equal(u.mustStop(false, 7, 7, false), false);
  assert.equal(u.mustStop(true, 7, 7, false), true);
  assert.equal(u.mustStop(false, 7, 8, false), true);
  assert.equal(u.mustStop(false, 7, 7, true), true);
});

// ── (8) bộ lọc ─────────────────────────────────────────────────────────────
test('ngày lọc mặc định 6 ngày trước → hôm nay; khoảng ngày sai bị chặn bằng khoá openedAtFrom / openedAtTo', () => {
  assert.deepEqual(u.defaultDateRange(new Date(2026, 10, 29)), { from: '2026-11-23', to: '2026-11-29' });
  assert.deepEqual(u.defaultDateRange(new Date(2026, 0, 3)), { from: '2025-12-28', to: '2026-01-03' });
  assert.equal(u.dateRangeInvalid({ openedAtFrom: '2026-11-29', openedAtTo: '2026-11-28' }), true);
  assert.equal(u.dateRangeInvalid({ openedAtFrom: '2026-11-29', openedAtTo: '2026-11-29' }), false);
  assert.equal(u.dateRangeInvalid({ openedAtFrom: '2026-11-29' }), false);
});

test('liên kết sâu: ?view= hợp lệ thắng; ?shiftId= mở hộp «Tra cứu ca»; còn lại chỉ «Ca của tôi»', () => {
  for (const view of ['mine', 'list', 'requests']) assert.equal(u.shiftViewOf(view, null), view);
  assert.equal(u.shiftViewOf(null, null), 'mine');
  assert.equal(u.shiftViewOf('la', null), 'mine');
  assert.equal(u.shiftViewOf(null, '12'), 'list');
  assert.equal(u.shiftViewOf('requests', '12'), 'requests');
});

test('liên kết ?shiftId= đúng ca CỦA CHÍNH MÌNH ⇒ ở lại «Ca của tôi», không mở «Tra cứu ca» (dev 2026-12-24, D7)', () => {
  assert.equal(u.shiftLinkTarget(null, '12', 12), 'mine', 'ca của mình ⇒ ở trang «Ca của tôi» (có nút Đóng ca)');
  assert.equal(u.shiftLinkTarget(null, '12', 7), 'list', 'ca của người khác ⇒ vẫn mở «Tra cứu ca»');
  assert.equal(u.shiftLinkTarget(null, '12', null), 'list', 'mình không có ca ⇒ mở «Tra cứu ca»');
  assert.equal(u.shiftLinkTarget(null, '12', undefined), 'wait', '«Ca của tôi» chưa nạp xong ⇒ chờ, chưa mở hộp nào');
  assert.equal(u.shiftLinkTarget('list', '12', 12), 'list', '?view=list tường minh thì làm đúng như xin');
  assert.equal(u.shiftLinkTarget('requests', '12', 12), 'requests');
  assert.equal(u.shiftLinkTarget(null, null, undefined), 'mine', 'không có liên kết sâu: không cần chờ');
  assert.equal(u.shiftLinkTarget('payouts', null, undefined), 'payouts');
  assert.equal(u.shiftLinkTarget(null, 'abc', 12), 'list', 'id không phải số ⇒ như cũ (hộp lọc rồi tự bỏ id)');
});

test('tên ca thay mã ca (dev 2026-12-24 S1d): «<tên>, mở <giờ ngày>» theo NGÀY HỆ THỐNG; thiếu tên hoặc giờ ⇒ ok=false để dùng tiêu đề không tên', () => {
  assert.equal(u.dayTimeText('2026-12-24T09:05:00'), '24/12/2026 09:05');
  assert.equal(u.dayTimeText('2026-12-24'), '24/12/2026');
  assert.equal(u.dayTimeText(null), '');
  assert.equal(u.dayTimeText('không phải ngày'), '');
  const shift = { userObject: { displayName: ' Nguyễn Văn A ' }, businessDate: '2026-12-23T00:00:00', openedAt: '2026-12-24T09:05:00' };
  assert.deepEqual(u.shiftWhoWhen(shift), { user: 'Nguyễn Văn A', at: '23/12/2026 09:05', ok: true }, 'ngày hệ thống ghép với giờ thật (decisions #43)');
  assert.deepEqual(u.shiftWhoWhen({ ...shift, businessDate: null }), { user: 'Nguyễn Văn A', at: '24/12/2026 09:05', ok: true }, 'ca cũ chưa có ngày hệ thống ⇒ mốc thật');
  assert.equal(u.shiftWhoWhen({ ...shift, userObject: null }).ok, false);
  assert.equal(u.shiftWhoWhen({ ...shift, userObject: { displayName: '  ' } }).ok, false);
  assert.equal(u.shiftWhoWhen({ ...shift, openedAt: null }).ok, false);
  assert.equal(u.shiftWhoWhen(null).ok, false);
});

test('khoá theo dõi dòng bảng báo cáo (S4): mã dòng nếu có, không thì số thứ tự', () => {
  assert.equal(u.trackReportRow(3, { id: 77 }), 77);
  assert.equal(u.trackReportRow(3, { transactionId: 12 }), 12);
  assert.equal(u.trackReportRow(3, { serviceId: 5 }), 5);
  assert.equal(u.trackReportRow(3, { date: '2026-12-01' }), '2026-12-01');
  assert.equal(u.trackReportRow(3, {}), 3);
  assert.equal(u.trackReportRow(4, null), 4);
});

test('đường dẫn cũ «yêu cầu đóng ca» → hộp «Chờ duyệt», giữ shiftId (Đóng ngày NA-08)', () => {
  assert.equal(u.shiftRequestsUrl('/manage/r/shift/close-requests'), '/manage/r/shift?view=requests');
  assert.equal(u.shiftRequestsUrl('/manage/r/shift/close-requests?shiftId=12'), '/manage/r/shift?view=requests&shiftId=12');
  assert.equal(u.shiftRequestsUrl('/manage/r/shift/close-requests?x=1'), '/manage/r/shift?view=requests');
});

test('vượt ngưỡng chênh lệch (D3): |chênh| > ngưỡng; bằng ngưỡng hoặc không đặt ngưỡng thì không — cùng luật NeedsApproval của máy chủ', () => {
  assert.equal(u.needsApproval(-60000, 50000), true);
  assert.equal(u.needsApproval(60000, 50000), true);
  assert.equal(u.needsApproval(50000, 50000), false);
  assert.equal(u.needsApproval(-1, 0), true);
  assert.equal(u.needsApproval(0, 0), false);
  assert.equal(u.needsApproval(999999, null), false);
  assert.equal(u.needsApproval(999999, undefined), false);
});

test('hành động dòng: Đóng cưỡng bức CHỈ ca Open của người KHÁC; Duyệt / Từ chối CHỈ yêu cầu Pending không phải của mình', () => {
  assert.equal(u.canForceClose({ status: 0, userId: 5 }, 9), true);
  assert.equal(u.canForceClose({ status: 0, userId: 9 }, 9), false);
  assert.equal(u.canForceClose({ status: 2, userId: 5 }, 9), false);
  assert.equal(u.canForceClose({ status: 1, userId: 5 }, 9), false);
  assert.equal(u.canForceClose({ status: 0, userId: 5 }, null), false);
  assert.equal(u.canDecide({ status: 0, isMine: false }), true);
  assert.equal(u.canDecide({ status: 0, isMine: true }), false);
  assert.equal(u.canDecide({ status: 1, isMine: false }), false);
});

// ── (9) quyền FAIL-CLOSED ──────────────────────────────────────────────────
test('quyền fail-closed: hành động khai mà DB chưa có ⇒ khoá giả; có rồi ⇒ giữ nguyên', () => {
  const keys = { Index: 'abc' };
  u.failClosedRoleKeys(keys, true, m.SHIFT_ROLE_ACTIONS);
  assert.equal(keys.Index, 'abc');
  assert.equal(keys.ForceClose, '__no-role-ForceClose__');
  assert.equal(m.SHIFT_ROLE_ACTIONS.length, 9);
  const untouched = {};
  u.failClosedRoleKeys(untouched, false, m.SHIFT_ROLE_ACTIONS);
  assert.deepEqual(untouched, {});
});

// ── (10) khối 5c bị cắt trần (R88) ─────────────────────────────────────────
test('chú thích khối 5c: chỉ khi tổng số lần sửa thật LỚN HƠN số dòng đang hiện', () => {
  assert.deepEqual(u.editsTruncation(205, 200), { shown: 200, total: 205 });
  assert.equal(u.editsTruncation(200, 200), null);
  assert.equal(u.editsTruncation(3, 3), null);
  assert.equal(u.editsTruncation(undefined, 0), null);
});

// ── (11) ngày hệ thống + giờ trong ngày (decisions #43) ─────────────────
test('systemAt: ngày của ngày hệ thống ghép với giờ của mốc thật; thiếu ngày hệ thống ⇒ nguyên mốc thật; thiếu mốc thật ⇒ null', () => {
  assert.equal(u.systemAt('2026-12-01T00:00:00', '2026-12-11T16:23:05.123'), '2026-12-01T16:23:05.123');
  assert.equal(u.systemAt('2026-12-01', '2026-12-11T16:23:05'), '2026-12-01T16:23:05', 'ngày hệ thống kiểu date (không giờ)');
  assert.equal(u.systemAt(null, '2026-12-11T16:23:05'), '2026-12-11T16:23:05', 'ca / khoản cũ chưa có ngày hệ thống');
  assert.equal(u.systemAt(undefined, '2026-12-11T16:23:05'), '2026-12-11T16:23:05');
  assert.equal(u.systemAt('2026-12-01', null), null);
  assert.equal(u.systemAt('2026-12-01', ''), null);
  assert.equal(u.systemAt('2026-12-01', '2026-12-11'), '2026-12-01T00:00:00', 'mốc thật chỉ có ngày ⇒ giờ 00:00');
});

// ── (12) «hôm nay» của khoảng lọc mặc định = Ngày HT (decisions #44) ─────
test('systemDayToDate: «dd/MM/yyyy» của thanh trên cùng → Date 00:00; thiếu / sai dạng / ngày không có thật ⇒ null', () => {
  const d = u.systemDayToDate('01/12/2026');
  assert.equal(d.getFullYear(), 2026);
  assert.equal(d.getMonth(), 11);
  assert.equal(d.getDate(), 1);
  assert.equal(d.getHours(), 0);
  assert.equal(u.systemDayToDate(null), null);
  assert.equal(u.systemDayToDate(undefined), null);
  assert.equal(u.systemDayToDate('2026-12-01'), null, 'sai dạng');
  assert.equal(u.systemDayToDate('31/02/2026'), null, 'ngày không có thật');
  assert.deepEqual(u.defaultDateRange(u.systemDayToDate('01/12/2026')), { from: '2026-11-25', to: '2026-12-01' }, 'khoảng 6 ngày kết thúc ở Ngày HT');
});

// ── (13) hộp «Chi tiết tiền mặt trong ca» (decisions #52) ─────
const sheet = { cashInCount: 3, totalCashIn: 300, cashOutCount: 1, totalCashOut: 50, dropCount: 0, totalDrop: 0, payoutCount: 2, totalPayout: 70 };

test('lời gọi mặc định của một thẻ: mới nhất trước, trang 1, không lọc, 10 dòng', () => {
  assert.deepEqual(u.defaultLineQuery(m.SHIFT_LINE_KIND.Drop), { kind: 2, find: {}, sort: 'time', dir: 'desc', pageIndex: 1, pageSize: 10 });
  assert.equal(u.defaultLineQuery(m.SHIFT_LINE_KIND.Receipt, 50).pageSize, 50);
});

test('tham số GetCashLines: ô trống bỏ hẳn, chữ cắt khoảng trắng, số 0 vẫn gửi; ô «Số tiền» đọc thành số; nộp két / chi không gửi mã tham chiếu', () => {
  const base = u.defaultLineQuery(m.SHIFT_LINE_KIND.Receipt);
  assert.deepEqual(u.lineQueryParams(base), { kind: 0, sortBy: 'time', sortType: 'desc', pageIndex: 1, pageSize: 10 });
  assert.deepEqual(u.lineQueryParams({ ...base, find: { who: '  an ', content: ' ', ref: 'VNP', amount: '0' } }),
    { kind: 0, sortBy: 'time', sortType: 'desc', pageIndex: 1, pageSize: 10, who: 'an', ref: 'VNP', amount: 0 });
  assert.equal('ref' in u.lineQueryParams({ ...u.defaultLineQuery(m.SHIFT_LINE_KIND.Payout), find: { ref: 'x' } }), false);
  assert.equal(u.lineQueryParams({ ...base, find: { amount: '300.000 đ' } }).amount, 300000);
  assert.equal('amount' in u.lineQueryParams({ ...base, find: { amount: 'abc' } }), false);
});

test('ô lọc «Số tiền»: 300000 · 300.000 · 300,000 · có đ / khoảng trắng đều là ba trăm nghìn; nhóm sai thì không đọc được', () => {
  for (const text of ['300000', '300.000', '300,000', '300 000', ' 300.000đ ', '300.000 ₫', '300,000 Đ']) assert.equal(u.parseAmountFind(text), 300000, text);
  assert.equal(u.parseAmountFind('1.234.567'), 1234567);
  assert.equal(u.parseAmountFind('0'), 0);
  for (const text of ['', '   ', null, undefined]) assert.equal(u.parseAmountFind(text), null);
  for (const text of ['abc', '30.00', '300.00', '3.0000', '1,000.000', '12-000', '-5', '1.5', 'đ', '99999999999999']) assert.equal(u.parseAmountFind(text), null, text);
});

test('ô «Số tiền» không đọc được: không dòng nào khớp (không bỏ ô lọc rồi hiện cả khoản); tổng của khoản giữ nguyên', () => {
  const page = { items: [{ id: 1 }], total: 1, amount: 300, allCount: 3, allAmount: 900 };
  assert.equal(u.unreadableAmountFind({ amount: '30.00' }), true);
  assert.equal(u.unreadableAmountFind({ amount: '300.000' }), false);
  assert.equal(u.unreadableAmountFind({ amount: '  ' }), false);
  assert.deepEqual(u.applyUnreadableAmount({ amount: 'abc' }, page), { items: [], total: 0, amount: 0, allCount: 3, allAmount: 900 });
  assert.equal(u.applyUnreadableAmount({ amount: '300' }, page), page);
  assert.equal(u.hasLineFind({ amount: 'abc' }), true, 'còn «Xoá lọc»');
});

test('tick «đã đối chiếu»: nạp lại mà số dòng hoặc tổng của khoản đổi thì bỏ tick của khoản đó', () => {
  assert.equal(u.ticksStale(undefined, { allCount: 3, allAmount: 300 }), false, 'lượt đọc đầu');
  assert.equal(u.ticksStale({ allCount: 3, allAmount: 300 }, { allCount: 3, allAmount: 300 }), false, 'chỉ lọc / sắp / đổi trang');
  assert.equal(u.ticksStale({ allCount: 3, allAmount: 300 }, { allCount: 2, allAmount: 300 }), true);
  assert.equal(u.ticksStale({ allCount: 3, allAmount: 300 }, { allCount: 3, allAmount: 200 }), true);
});

test('mã ca gửi máy chủ: chỉ số nguyên dương trong tầm int', () => {
  assert.equal(u.shiftIdOf(12), 12);
  assert.equal(u.shiftIdOf(' 12 '), 12);
  assert.equal(u.shiftIdOf('2147483647'), 2147483647);
  for (const value of [0, -1, 1.5, '0', '-3', '1e3', '12a', 'abc', '', null, undefined, '2147483648', NaN]) assert.equal(u.shiftIdOf(value), null, String(value));
});

test('có ô lọc / số của một khoản / trang lệch phiếu', () => {
  assert.equal(u.hasLineFind({}), false);
  assert.equal(u.hasLineFind({ who: '  ' }), false);
  assert.equal(u.hasLineFind({ amount: '0' }), true);
  assert.equal(u.isTransactionLineKind(1), true);
  assert.equal(u.isTransactionLineKind(2), false);
  assert.deepEqual(u.lineFigures(sheet, 0), { count: 3, amount: 300 });
  assert.deepEqual(u.lineFigures(sheet, 1), { count: 1, amount: 50 });
  assert.deepEqual(u.lineFigures(sheet, 2), { count: 0, amount: 0 });
  assert.deepEqual(u.lineFigures(sheet, 3), { count: 2, amount: 70 });
  assert.equal(u.lineFigures(null, 0), null);
  assert.equal(u.linesDifferFromSheet(sheet, 0, { allCount: 3, allAmount: 300 }), false);
  assert.equal(u.linesDifferFromSheet(sheet, 0, { allCount: 4, allAmount: 300 }), true);
  assert.equal(u.linesDifferFromSheet(sheet, 0, { allCount: 3, allAmount: 301 }), true);
  assert.equal(u.linesDifferFromSheet(null, 0, { allCount: 9, allAmount: 9 }), false, 'chưa có phiếu thì không coi là lệch');
});

test("lookupFlexWidth: cột nhận phần dư của bảng trong hộp — rộng theo cửa sổ (trần 1440), không hẹp hơn mức sàn", () => {
  assert.equal(u.lookupFlexWidth(130, 1114, 1366), "172px");
  assert.equal(u.lookupFlexWidth(130, 1114, 1920), "246px", "hộp không rộng quá 1440px");
  assert.equal(u.lookupFlexWidth(130, 1114, 1024), "130px", "màn hẹp: giữ mức sàn, bảng cuộn ngang");
  assert.equal(u.lookupFlexWidth(180, 972, 1366), "314px");
});

test("userFilterOptions: chỉ tên; trùng tên mới kèm mã", () => {
  assert.deepEqual(u.userFilterOptions([{ id: 1, displayName: "An" }, { id: 2, displayName: "Bình" }, { id: 3, displayName: "An" }]),
    [{ id: 1, name: "An (#1)" }, { id: 2, name: "Bình" }, { id: 3, name: "An (#3)" }]);
  assert.deepEqual(u.userFilterOptions(null), []);
});
