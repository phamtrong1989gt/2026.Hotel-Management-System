// =============================================================================
// shift-cash-movement-util.test.mjs — canh HÀM THUẦN của module Nộp két và chi tiền mặt (src/app/features/main/shift-cash-movement/shift-cash-movement.util.ts, #27):
//   (1) số tiền / lý do / người nhận khớp câu máy chủ (ShiftCashMovementRules: số nguyên từ 1, 13 chữ số; lý do 1–500 sau khi cắt; người nhận chỉ Nộp két, ≤ 200);
//   (2) nút ghi theo ca (R-10-08-2) · nút Huỷ (R-10-08-12 / 14) · nút Xác nhận / Từ chối (R-10-08-15);
//   (3) thân lệnh LUÔN đủ trường (lessons #13), khoản Chi KHÔNG mang người nhận; dấu nội dung bỏ requestId (lessons #22);
//   (4) kết cục lệnh ghi; (5) lần chờ RequestId với RequestIntent THẬT: mất phản hồi · ERR-STATE · đổi nội dung (lessons #22); (6) dừng sau await / so khách sạn (lessons #25); (7) giờ, quyền; (8) gợi ý tiền trong két của hộp ghi (A-181).
//   Giới hạn nói thẳng: KHÔNG dựng component / gọi BE / xem trình duyệt. Đột biến thử trên BẢN SAO: đặt `SCM_FE_DIR` (thư mục module).
//   Chạy: `node --test scripts/tests/shift-cash-movement-util.test.mjs` hoặc `npm run check:unit`.
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { join } from 'node:path';
import { APP, loadTs } from './_ts-loader.mjs';

const DIR = process.env.SCM_FE_DIR || join(APP, 'features', 'main', 'shift-cash-movement');
let u;
let m;
let intentMod;
const cleanups = [];

before(async () => {
  const util = await loadTs(join(DIR, 'shift-cash-movement.util.ts'));
  const model = await loadTs(join(DIR, 'shift-cash-movement.model.ts'));
  const intent = await loadTs(join(APP, 'features', 'shared', 'request-intent.util.ts'));
  u = util.mod;
  m = model.mod;
  intentMod = intent.mod;
  cleanups.push(util.cleanup, model.cleanup, intent.cleanup);
});

after(() => cleanups.forEach((c) => c && c()));

const ctx = (over = {}) => ({ hasShift: true, shiftId: 7, shiftStatus: 0, openedAt: '2026-12-01T08:00:00', firstCountedAt: null, pendingCount: 0, ...over });
const row = (over = {}) => ({ isVoided: false, approvalStatus: null, shiftStatus: 0, isMine: false, type: 1, ...over });

// ── (1) ô nhập ──
test('số tiền: nguyên từ 1 tới 13 chữ số; 0 / âm / thập phân / quá 13 chữ số / không phải số bị từ chối', () => {
  for (const ok of [1, 200_000, 9_999_999_999_999]) assert.equal(u.isValidAmount(ok), true, String(ok));
  for (const bad of [0, -1, 1.5, 0.4, 10_000_000_000_000, NaN, Infinity, null, undefined, '100']) assert.equal(u.isValidAmount(bad), false, String(bad));
  assert.equal(m.SCM_MONEY_MAX, 9_999_999_999_999);
});

test('lý do / ghi chú: bắt buộc sau khi cắt, tối đa 500', () => {
  assert.equal(u.noteIssue(null), 'required');
  assert.equal(u.noteIssue('   '), 'required');
  assert.equal(u.noteIssue('a'.repeat(500)), null);
  assert.equal(u.noteIssue('  ' + 'a'.repeat(500) + '  '), null, 'đếm SAU khi cắt');
  assert.equal(u.noteIssue('a'.repeat(501)), 'tooLong');
});

test('người nhận: chỉ Nộp két, ≤ 200 sau khi cắt; khoản Chi có người nhận ⇒ notAllowed; trống ⇒ không lỗi', () => {
  assert.equal(u.recipientIssue(0, null), null);
  assert.equal(u.recipientIssue(0, '   '), null);
  assert.equal(u.recipientIssue(0, 'b'.repeat(200)), null);
  assert.equal(u.recipientIssue(0, 'b'.repeat(201)), 'tooLong');
  assert.equal(u.recipientIssue(1, 'Kế toán'), 'notAllowed');
  assert.equal(u.recipientIssue(1, '  '), null);
});

test('độ dài đếm theo giá trị ĐÃ CẮT (Q2): 500 + khoảng trắng hai đầu hợp lệ; 501 sau khi cắt ⇒ maxlength', () => {
  assert.equal(u.trimmedMaxLength('   ' + 'a'.repeat(500) + '   ', 500), null);
  assert.deepEqual(u.trimmedMaxLength('a'.repeat(501), 500), { maxlength: { requiredLength: 500, actualLength: 501 } });
  assert.equal(u.trimmedMaxLength(' ' + 'b'.repeat(200) + ' ', 200), null);
  assert.equal(u.trimmedMaxLength(null, 200), null);
  assert.equal(u.trimmedMaxLength('    ', 1), null);
});

// ── (2) nút ──
test('nút ghi: chưa nạp / chưa có ca / ca chờ duyệt đóng ⇒ khoá kèm lý do; ca Open ⇒ bật', () => {
  assert.deepEqual(u.addState(ctx()), { enabled: true, reasonKey: null });
  assert.equal(u.addState(null).enabled, false);
  assert.deepEqual(u.addState(ctx({ hasShift: false, shiftId: null, shiftStatus: null })), { enabled: false, reasonKey: 'shift-cash-movement.err.noShift' });
  assert.deepEqual(u.addState(ctx({ shiftStatus: 2 })), { enabled: false, reasonKey: 'shift-cash-movement.err.pendingClose' });
  assert.equal(u.addState(ctx({ shiftStatus: 1 })).enabled, false);
});

test('nút Huỷ: chưa huỷ, không Bị từ chối, ca Open; Chờ / Đã xác nhận vẫn huỷ được', () => {
  assert.equal(u.canVoid(row()), true);
  assert.equal(u.canVoid(row({ approvalStatus: 0 })), true);
  assert.equal(u.canVoid(row({ approvalStatus: 1 })), true);
  assert.equal(u.canVoid(row({ approvalStatus: 2 })), false, 'Bị từ chối là trạng thái cuối');
  assert.equal(u.canVoid(row({ isVoided: true })), false);
  assert.equal(u.canVoid(row({ shiftStatus: 2 })), false, 'ca chờ duyệt đóng khoá huỷ');
});

test('nút Xác nhận / Từ chối: khoản Chi Chờ xác nhận chưa huỷ của NGƯỜI KHÁC', () => {
  assert.equal(u.canDecide(row({ approvalStatus: 0 })), true);
  assert.equal(u.canDecide(row({ approvalStatus: 0, isMine: true })), false, 'người xác nhận phải khác người chi');
  assert.equal(u.canDecide(row({ approvalStatus: 0, isVoided: true })), false);
  assert.equal(u.canDecide(row({ approvalStatus: 1 })), false);
  assert.equal(u.canDecide(row({ approvalStatus: null })), false);
  assert.equal(u.canDecide(row({ approvalStatus: 0, type: 0 })), false);
});

// ── (3) thân lệnh ──
test('thân Ghi khoản: đủ năm trường; loại theo nút; khoản Chi KHÔNG mang người nhận; lý do cắt; số tiền không phải số ⇒ null', () => {
  const drop = u.buildAddPayload(0, { amount: 200000, reason: '  Nộp  ', recipient: '  Kế toán ' }, 'r1');
  assert.deepEqual(drop, { type: 0, amount: 200000, reason: 'Nộp', recipient: 'Kế toán', requestId: 'r1' });
  const payout = u.buildAddPayload(1, { amount: 5, reason: 'Chi', recipient: 'Ai đó' }, 'r2');
  assert.equal(payout.recipient, null, 'khoản Chi không gửi người nhận (máy chủ từ chối)');
  assert.deepEqual(Object.keys(payout).sort(), ['amount', 'reason', 'recipient', 'requestId', 'type']);
  assert.equal(u.buildAddPayload(0, { amount: null, reason: null }, '').amount, null, 'ô tiền mang moneyInput trả null khi chuỗi xấu (lessons #18)');
  assert.equal(u.buildAddPayload(0, { amount: 'abc' }, '').amount, null);
});

test('thân Huỷ / Quyết định đủ trường; dấu nội dung bỏ requestId và đổi khi nội dung đổi', () => {
  assert.deepEqual(u.buildVoidPayload(3, '  sai  ', 'x'), { movementId: 3, voidReason: 'sai', requestId: 'x' });
  assert.deepEqual(u.buildDecidePayload(3, ' ok ', 'x'), { movementId: 3, decisionNote: 'ok', requestId: 'x' });
  const a = u.fingerprintOf(u.buildAddPayload(0, { amount: 1, reason: 'a' }, 'id-1'));
  const b = u.fingerprintOf(u.buildAddPayload(0, { amount: 1, reason: 'a' }, 'id-2'));
  const c = u.fingerprintOf(u.buildAddPayload(0, { amount: 2, reason: 'a' }, 'id-1'));
  assert.equal(a, b);
  assert.notEqual(a, c);
});

// ── (4) kết cục ──
test('kết cục: OK · ERR-DUP · ERR-STATE · ERR-BUSY · lỗi ô · mã chặn · lỗi chung', () => {
  assert.equal(u.outcomeKind(true, 'OK', ''), 'ok');
  assert.equal(u.outcomeKind(true, 'ERR-DUP', ''), 'dup');
  assert.equal(u.outcomeKind(false, 'ERR-STATE', ''), 'state');
  assert.equal(u.outcomeKind(false, 'ERR-BUSY', ''), 'busy');
  assert.equal(u.outcomeKind(false, '', 'Amount'), 'field');
  assert.equal(u.outcomeKind(false, 'CA_CHUA_MO', ''), 'blocked');
  assert.equal(u.outcomeKind(false, '', ''), 'other');
  assert.equal(u.formFieldOf('Amount'), 'amount');
  assert.equal(u.formFieldOf('Recipient'), 'recipient');
});

// ── (5) RequestIntent thật ──
function memoryStorage() {
  const map = new Map();
  return { getItem: (k) => (map.has(k) ? map.get(k) : null), setItem: (k, v) => map.set(k, v), removeItem: (k) => map.delete(k) };
}

test('RequestId: mất phản hồi ⇒ bấm lại dùng ĐÚNG mã cũ; ERR-STATE ⇒ mã mới; từ chối rõ ⇒ giữ mã của hộp', () => {
  const storage = memoryStorage();
  let n = 0;
  const intent = new intentMod.RequestIntent(storage, 'k', new Map(), () => `id-${++n}`);
  const fp = u.fingerprintOf(u.buildAddPayload(1, { amount: 5, reason: 'Chi' }, ''));
  const first = intent.next(fp);
  const retry = intent.next(fp);   // mất phản hồi: không settle / reject
  assert.equal(retry.requestId, first.requestId);
  intent.settle(retry.requestId);   // ERR-STATE / OK ⇒ khép
  assert.notEqual(intent.next(fp).requestId, first.requestId, 'sau ERR-STATE phải là ý định MỚI');
});

test('RequestId: đổi nội dung khi lần gửi trước còn chờ ⇒ GIỮ mã (máy chủ trả kết quả cũ, không ghi hai khoản)', () => {
  let n = 0;
  const intent = new intentMod.RequestIntent(memoryStorage(), 'k2', new Map(), () => `id-${++n}`);
  const a = intent.next(u.fingerprintOf(u.buildAddPayload(1, { amount: 5, reason: 'Chi' }, '')));
  const b = intent.next(u.fingerprintOf(u.buildAddPayload(1, { amount: 6, reason: 'Chi' }, '')));
  assert.equal(b.requestId, a.requestId);
  assert.equal(b.sameContent, false, 'ERR-DUP với nội dung khác KHÔNG được báo «đã ghi»');
});

// ── (6) dừng sau await ──
test('mustStop / sameHotelTurn: hộp đóng, đổi khách sạn, hộp «bỏ thay đổi» đang mở ⇒ dừng', () => {
  assert.equal(u.mustStop(false, 1, 1, false), false);
  assert.equal(u.mustStop(true, 1, 1, false), true);
  assert.equal(u.mustStop(false, 1, 2, false), true);
  assert.equal(u.mustStop(false, 1, 1, true), true);
  assert.equal(u.sameHotelTurn(5, 5), true);
  assert.equal(u.sameHotelTurn(5, 6), false);
});

// ── (7) giờ / quyền ──
test('giờ dd/MM/yyyy HH:mm; quyền fail-closed', () => {
  assert.equal(u.formatDateTime('2026-12-01T08:05:00'), '01/12/2026 08:05');
  assert.equal(u.formatDateTime(null), '—');
  const keys = u.failClosedRoleKeys({ Index: 'a' }, true, m.SCM_ROLE_ACTIONS);
  assert.equal(keys.Confirm, '__no-role-Confirm__');
  assert.deepEqual([...m.SCM_ROLE_ACTIONS], ['Index', 'Detail', 'Add', 'Void', 'Confirm', 'Reject']);
});

test('nhãn: loại / trạng thái xác nhận (trống ⇒ null để hiện «—»)', () => {
  assert.equal(u.typeKey(0), 'drop');
  assert.equal(u.typeKey(1), 'payout');
  assert.equal(u.approvalKey(null), null);
  assert.equal(u.approvalKey(0), 'pending');
  assert.equal(u.approvalKey(2), 'rejected');
});

// ── (8) hộp ghi: tiền trong két, hạn mức, phần vượt đầu ca, quyền dùng từ màn Ca ──
test('còn lại trong két / vượt két: chỉ khi số tiền hợp lệ và đọc được số trong két; bằng đúng số trong két thì không vượt', () => {
  assert.deepEqual(u.drawerHint(1, 200_000, 500_000, null), { remaining: 300_000, overDrawer: false, overLimit: false });
  assert.deepEqual(u.drawerHint(0, 500_000, 500_000, null), { remaining: 0, overDrawer: false, overLimit: false });
  assert.deepEqual(u.drawerHint(0, 500_001, 500_000, null), { remaining: -1, overDrawer: true, overLimit: false });
  assert.deepEqual(u.drawerHint(1, 200_000, null, null), { remaining: null, overDrawer: false, overLimit: false });
  assert.deepEqual(u.drawerHint(1, null, 500_000, 1), { remaining: null, overDrawer: false, overLimit: false });
  assert.deepEqual(u.drawerHint(1, 1.5, 500_000, 1), { remaining: null, overDrawer: false, overLimit: false });
});

test('vượt hạn mức: CHỈ khoản Chi và LỚN HƠN hạn mức (cùng luật ShiftCashMovementRules.NeedsApproval); không đặt hạn mức ⇒ không báo', () => {
  assert.equal(u.drawerHint(1, 100, null, 100).overLimit, false);
  assert.equal(u.drawerHint(1, 101, null, 100).overLimit, true);
  assert.equal(u.drawerHint(0, 101, null, 100).overLimit, false, 'khoản Nộp không áp hạn mức');
  assert.equal(u.drawerHint(1, 101, null, null).overLimit, false);
  assert.equal(u.drawerHint(1, 101, null, undefined).overLimit, false);
});

test('phần vượt tiền đầu ca để nộp: dương thì đưa ra, còn lại 0', () => {
  assert.equal(u.surplusOverOpening(1_500_000, 1_000_000), 500_000);
  assert.equal(u.surplusOverOpening(1_000_000, 1_000_000), 0);
  assert.equal(u.surplusOverOpening(900_000, 1_000_000), 0);
  assert.equal(u.surplusOverOpening(null, 1_000_000), 0);
  assert.equal(u.surplusOverOpening(1_000_000, null), 0);
});

test('cashRoleKeys: khoá của controller ShiftCashMovement; hành động chưa đăng ký ⇒ khoá giả; không có controller ⇒ rỗng', () => {
  const keys = u.cashRoleKeys([{ id: 'Shift', roleActions: [{ actionName: 'Add', hashRole: 'x' }] }, { id: 'ShiftCashMovement', roleActions: [{ actionName: 'Index', hashRole: 'a' }, { actionName: 'Add' }] }]);
  assert.equal(keys.Index, 'a');
  assert.equal(keys.Add, '__no-role-Add__');
  assert.equal(keys.Confirm, '__no-role-Confirm__');
  assert.deepEqual(u.cashRoleKeys([{ id: 'Shift' }]), {});
});
