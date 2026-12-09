// =============================================================================
// partner-receipt-util.test.mjs — canh HÀM THUẦN của module Thu công nợ đối tác (src/app/features/main/partner-receipt/partner-receipt.util.ts, #32):
//   (1) số tiền / số phân bổ khớp máy chủ (PartnerReceiptRules: nguyên đồng 1..9,999,999,999,999; phân bổ 0..phần còn nợ); độ dài tính trên chữ đã cắt;
//   (2) Tự phân bổ CŨ NHẤT TRƯỚC, tối đa phần còn nợ, trần 200 dòng (R-08-11-23 / 27 — cùng PartnerDebtMath.SuggestOldestFirst);
//   (3) tóm tắt A / B · C, cờ vượt, quá 200 dòng, dòng sai (R-08-11-24…28); (4) điều kiện nút Thu công nợ / Xác nhận / Đảo phiếu (R-08-11-36, 41);
//   (5) thân lệnh LUÔN đủ trường, dòng 0 bỏ (lessons #13, R-08-11-26); dấu nội dung bỏ requestId + cờ xác nhận trùng mã (lessons #22);
//   (6) kết cục lệnh ghi (ERR-STATE / ERR-DAY / ERR-BUSY / WARN_DUP_PAYMENTREF); (7) RequestIntent THẬT: mất phản hồi giữ mã · ERR-STATE mã mới; (8) dừng sau await (lessons #25).
//   Giới hạn nói thẳng: KHÔNG dựng component / gọi BE / xem trình duyệt. Đột biến thử trên BẢN SAO: đặt `PR_FE_DIR` (thư mục module).
//   Chạy: `node --test scripts/tests/partner-receipt-util.test.mjs` hoặc `npm run check:unit`.
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { join } from 'node:path';
import { APP, loadTs } from './_ts-loader.mjs';

const DIR = process.env.PR_FE_DIR || join(APP, 'features', 'main', 'partner-receipt');
let u;
let m;
let intentMod;
const cleanups = [];

before(async () => {
  const util = await loadTs(join(DIR, 'partner-receipt.util.ts'));
  const model = await loadTs(join(DIR, 'partner-receipt.model.ts'));
  const intent = await loadTs(join(APP, 'features', 'shared', 'request-intent.util.ts'));
  u = util.mod;
  m = model.mod;
  intentMod = intent.mod;
  cleanups.push(util.cleanup, model.cleanup, intent.cleanup);
});

after(() => cleanups.forEach((c) => c && c()));

const line = (id, date, outstanding) => ({ transactionId: id, reservationId: 1, bookingReference: `BK-${id}`, dateSystem: date, ageDays: 0, amount: outstanding, reversedAmount: 0, allocatedAmount: 0, outstanding });

// ── (1) ô nhập ──
test('số tiền: nguyên đồng 1..9,999,999,999,999; 0 / âm / lẻ / quá trần / không phải số bị từ chối', () => {
  for (const ok of [1, 150_000_000, 9_999_999_999_999]) assert.equal(u.isValidAmount(ok), true, String(ok));
  for (const bad of [0, -1, 1.5, 10_000_000_000_000, NaN, null, undefined, '100']) assert.equal(u.isValidAmount(bad), false, String(bad));
});

test('số phân bổ một dòng: trống / 0 hợp lệ (bỏ dòng); âm, lẻ, vượt phần còn nợ thì sai', () => {
  for (const ok of [null, undefined, '', 0, 1, 100]) assert.equal(u.allocationValid(ok, 100), true, String(ok));
  for (const bad of [-1, 10.5, 101]) assert.equal(u.allocationValid(bad, 100), false, String(bad));
});

test('độ dài đếm trên chữ đã cắt hai đầu (máy chủ cắt rồi đếm)', () => {
  assert.equal(u.trimmedMaxLength('  ' + 'a'.repeat(50) + '  ', 50), null);
  assert.deepEqual(u.trimmedMaxLength('a'.repeat(51), 50), { maxlength: { requiredLength: 50, actualLength: 51 } });
});

// ── (2) Tự phân bổ ──
test('Tự phân bổ: cũ nhất trước (ngày rồi mã giao dịch), mỗi dòng tối đa phần còn nợ, bỏ dòng hết nợ', () => {
  const lines = [line(9, '2026-10-05', 50), line(3, '2026-09-01', 100), line(5, '2026-09-01', 30), line(7, '2026-08-01', 0)];
  assert.deepEqual(u.autoAllocate(lines, 150), { 3: 100, 5: 30, 9: 20 });
  assert.deepEqual(u.autoAllocate(lines, 0), {});
  assert.deepEqual(u.autoAllocate(lines, 10.5), {}, 'số tiền sai ⇒ không đề xuất');
});

test('Tự phân bổ: trần 200 dòng (R-08-11-27)', () => {
  const lines = Array.from({ length: 250 }, (_, i) => line(i + 1, `2026-01-${String((i % 28) + 1).padStart(2, '0')}`, 10));
  const result = u.autoAllocate(lines, 1_000_000);
  assert.equal(Object.keys(result).length, m.PR_MAX_ALLOCATIONS);
});

// ── (3) tóm tắt ──
test('tóm tắt: A = tổng dòng hợp lệ > 0, C = B − A, vượt khi A > B; dòng sai gắn cờ, không cộng', () => {
  const lines = [line(1, '2026-01-01', 100), line(2, '2026-01-02', 50)];
  assert.deepEqual(u.allocationSummary({ 1: 100, 2: 20 }, lines, 150), { total: 120, left: 30, over: false, count: 2, tooMany: false, invalid: false });
  assert.equal(u.allocationSummary({ 1: 100, 2: 50 }, lines, 120).over, true);
  const bad = u.allocationSummary({ 1: 101, 2: 10 }, lines, 150);
  assert.equal(bad.invalid, true);
  assert.equal(bad.total, 10);
});

test('lỗi NHÓM của form (nút Xác nhận khoá): vượt số tiền / quá 200 dòng / dòng sai; hợp lệ ⇒ null', () => {
  const ok = { total: 10, left: 0, over: false, count: 1, tooMany: false, invalid: false };
  assert.equal(u.allocationGroupError(ok), null);
  assert.deepEqual(u.allocationGroupError({ ...ok, over: true }), { allocation: { over: true, tooMany: false, invalid: false } });
  assert.ok(u.allocationGroupError({ ...ok, tooMany: true }));
  assert.ok(u.allocationGroupError({ ...ok, invalid: true }));
});

// ── (4) nút ──
test('nút Thu công nợ: khoá khi Khách lẻ / công nợ 0 / chưa có ngày hệ thống', () => {
  assert.equal(u.canReceive({ isDefault: false, debt: 1, systemDate: '2026-11-21' }), true);
  for (const s of [{ isDefault: true, debt: 5, systemDate: '2026-11-21' }, { isDefault: false, debt: 0, systemDate: '2026-11-21' }, { isDefault: false, debt: 5, systemDate: null }, null]) assert.equal(u.canReceive(s), false);
});

test('nút Đảo phiếu: chỉ phiếu thu chưa đảo', () => {
  assert.equal(u.canReverse({ kind: 0, isReversed: false }), true);
  assert.equal(u.canReverse({ kind: 0, isReversed: true }), false);
  assert.equal(u.canReverse({ kind: 1, isReversed: false }), false);
});

test('Xác nhận thực hiện khoá theo R-08-11-41: số tiền sai, vượt công nợ, thiếu mã khi bắt buộc, phân bổ vượt / sai / quá 200', () => {
  const ok = { total: 0, left: 0, over: false, count: 0, tooMany: false, invalid: false };
  assert.equal(u.isBlocked(u.createBlock({ amount: 100, debt: 100, requireRef: true, paymentRef: 'FT1', summary: ok })), false, 'bằng công nợ được ghi');
  assert.equal(u.createBlock({ amount: 101, debt: 100, requireRef: false, paymentRef: null, summary: ok }).overDebt, true);
  assert.equal(u.createBlock({ amount: 10, debt: 100, requireRef: true, paymentRef: '   ', summary: ok }).refMissing, true);
  assert.equal(u.createBlock({ amount: 0, debt: 100, requireRef: false, paymentRef: null, summary: ok }).amountInvalid, true);
  assert.equal(u.isBlocked(u.createBlock({ amount: 10, debt: 100, requireRef: false, paymentRef: null, summary: { ...ok, over: true } })), true);
  assert.equal(u.isBlocked(u.createBlock({ amount: 10, debt: 100, requireRef: false, paymentRef: null, summary: { ...ok, tooMany: true } })), true);
});

// ── (5) thân lệnh ──
test('thân lập phiếu: đủ trường, cắt chữ, chỉ dòng > 0 sắp theo giao dịch, ExpectedDate giữ nguyên', () => {
  const payload = u.buildCreatePayload(12, { serviceId: 3, amount: 120, paymentRef: ' FT9 ', note: '  ' }, { 7: 20, 2: 100, 5: 0, 9: null }, '2026-11-21T00:00:00', false, 'rq');
  assert.deepEqual(payload, {
    partnerId: 12, serviceId: 3, amount: 120, paymentRef: 'FT9', note: null, allocations: [{ transactionId: 2, amount: 100 }, { transactionId: 7, amount: 20 }],
    confirmDuplicateRef: false, expectedDate: '2026-11-21T00:00:00', requestId: 'rq',
  });
  assert.deepEqual(Object.keys(u.buildReversePayload(4, ' sai ', '2026-11-21', 'r')).sort(), ['expectedDate', 'reason', 'receiptId', 'requestId']);
});

test('dấu nội dung: bỏ requestId và cờ xác nhận trùng mã (cùng ý định); đổi số phân bổ ⇒ dấu khác', () => {
  const a = u.buildCreatePayload(1, { serviceId: 3, amount: 50 }, { 2: 50 }, 'd', false, 'x');
  const b = u.buildCreatePayload(1, { serviceId: 3, amount: 50 }, { 2: 50 }, 'd', true, 'y');
  const c = u.buildCreatePayload(1, { serviceId: 3, amount: 50 }, { 2: 40 }, 'd', false, 'x');
  assert.equal(u.fingerprintOf(a), u.fingerprintOf(b));
  assert.notEqual(u.fingerprintOf(a), u.fingerprintOf(c));
});

// ── (6) kết cục ──
test('kết cục: OK · ERR-DUP · ERR-STATE · ERR-BUSY · ERR-DAY · cảnh báo trùng mã · lỗi ô · chặn', () => {
  assert.equal(u.outcomeKind(true, 'OK', ''), 'ok');
  assert.equal(u.outcomeKind(true, 'ERR-DUP', ''), 'dup');
  assert.equal(u.outcomeKind(false, 'ERR-STATE', ''), 'state');
  assert.equal(u.outcomeKind(false, 'ERR-BUSY', ''), 'busy');
  assert.equal(u.outcomeKind(false, 'ERR-DAY', ''), 'day');
  assert.equal(u.outcomeKind(false, 'WARN_DUP_PAYMENTREF', 'PaymentRef'), 'dupRef');
  assert.equal(u.outcomeKind(false, '', 'Amount'), 'field');
  assert.equal(u.outcomeKind(false, 'NO_DEBT', ''), 'blocked');
  assert.equal(u.formFieldOf('PaymentRef'), 'paymentRef');
});

// ── (7) RequestIntent THẬT ──
test('mã ý định: mất phản hồi ⇒ bấm lại CÙNG mã; ERR-STATE (đã lưu) ⇒ mã mới', () => {
  const store = new Map();
  const storage = { getItem: (k) => store.get(k) ?? null, setItem: (k, v) => store.set(k, v), removeItem: (k) => store.delete(k) };
  const intent = new intentMod.RequestIntent(storage, intentMod.pendingKey('partner-receipt', 1, 11, 'create:12'));
  const first = intent.next('f1');
  assert.equal(intent.next('f1').requestId, first.requestId, 'mất phản hồi: giữ mã');
  intent.settle(first.requestId);
  assert.notEqual(intent.next('f1').requestId, first.requestId, 'sau kết quả đã lưu: mã mới');
  const other = intent.next('f2');
  assert.ok(other.requestId.length > 0 && other.requestId.length <= intentMod.REQUEST_ID_MAX);
});

// ── (8) dừng sau await ──
test('dừng sau await: hộp đóng, đổi khách sạn, hộp bỏ thay đổi đang mở', () => {
  assert.equal(u.mustStop(false, 11, 11, false), false);
  assert.equal(u.mustStop(true, 11, 11, false), true);
  assert.equal(u.mustStop(false, 11, 22, false), true);
  assert.equal(u.mustStop(false, 11, 11, true), true);
  assert.equal(u.sameHotelTurn(11, 22), false);
});
