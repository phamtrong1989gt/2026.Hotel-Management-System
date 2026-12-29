// =============================================================================
// folio-util.test.mjs — canh HÀM THUẦN của module Folio (src/app/features/main/folio/folio.util.ts, #31 đợt 1):
//   (1) số tiền / lý do khớp câu máy chủ; ô tiền giữ chuỗi bị từ chối KHÔNG phải ô trống (lessons #18); (2) dấu nội dung của lệnh bỏ requestId + expectedDate và KHÔNG chứa dữ liệu khách (A-109);
//   (3) kết cục lệnh ghi + dừng sau await (lessons #25); (4) thẻ Trang, chọn dòng (≤ 200, trang HỦY khoá), giữ lựa chọn khi làm mới; (5) điều kiện nút theo Folio đóng sổ / dòng chọn và kiểu điều chỉnh (D5);
//   (6) số dư trước / sau, trần hoàn tiền / công nợ / đền bù, «Tính số dư về 0»; (7) thân lệnh LUÔN đủ trường, chỉ giá trị của kiểu đang chọn được gửi, cờ tiền mặt thật chỉ cho dòng tiền mặt có ca (lessons #13, #20);
//   (8) thông tin khách + cấu hình: gộp bản đọc lại giữ ô đã chạm (lessons #20); (9) lần chờ RequestId mô phỏng cùng RequestIntent THẬT (lessons #22); (10) chu kỳ làm mới + bộ lọc ngày.
//   Giới hạn nói thẳng: KHÔNG dựng component / gọi BE / xem trình duyệt. Đột biến thử trên BẢN SAO: đặt `FOLIO_FE_DIR` (thư mục module).
//   Chạy: `node --test scripts/tests/folio-util.test.mjs` hoặc `npm run check:unit`.
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from './_component-source.mjs';
import { join } from 'node:path';
import { APP, ROOT, loadTs } from './_ts-loader.mjs';

const DIR = process.env.FOLIO_FE_DIR || join(APP, 'features', 'main', 'folio');
// Helper tiền THẬT của lõi (kho tách: ../../0.Core) làm stub cho import '@core/utils/money.util' của folio.util.ts (vòng 4 R4-4 — folioMoney).
const STUBS = { '@core/utils/money.util': readFileSync(join(ROOT, '..', '..', '..', '0.Core', 'src', 'Core', 'FE', 'platform', 'core', 'utils', 'money.util.ts'), 'utf8') };
let u;
let m;
let intentMod;
const cleanups = [];

before(async () => {
  const util = await loadTs(join(DIR, 'folio.util.ts'), { stubs: STUBS });
  const model = await loadTs(join(DIR, 'folio.model.ts'));
  const intent = await loadTs(join(APP, 'features', 'shared', 'request-intent.util.ts'));
  u = util.mod;
  m = model.mod;
  intentMod = intent.mod;
  cleanups.push(util.cleanup, model.cleanup, intent.cleanup);
});

after(() => cleanups.forEach((fn) => fn()));

const tx = (over = {}) => ({
  id: 1, reservationId: 9, serviceId: 5, serviceName: 'Minibar', serviceTypeId: 1, serviceTypeName: 'F&B', nature: 0, isCash: false, isDiscountTrans: false, billType: 0, page: 1,
  price: 10000, quantity: 2, total: 20000, sourceShiftClosed: false, dateSystem: '2026-11-30', hasRealCash: true, createdDate: '2026-11-30', createdUser: 1, isCancelled: false, canSelect: true, ...over,
});

// ── (1) số tiền · lý do ────────────────────────────────────────────────────
test('Ô tiền: chuỗi bị từ chối (moneyInput) KHÔNG phải ô trống; trống thật là blank (lessons #18)', () => {
  assert.deepEqual(u.readMoney(null, { moneyInput: { messageKey: 'x' } }), { kind: 'bad' });
  assert.deepEqual(u.readMoney(null, null), { kind: 'blank' });
  assert.deepEqual(u.readMoney('', null), { kind: 'blank' });
  assert.deepEqual(u.readMoney(150000, null), { kind: 'ok', value: 150000 });
  assert.deepEqual(u.readMoney(Number.NaN, null), { kind: 'bad' });
});

test('Số tiền nguyên đồng · số lượng ≤ 3 lẻ · trần', () => {
  assert.equal(u.isWholeMoney(0), true);
  assert.equal(u.isWholeMoney(1.5), false);
  assert.equal(u.isWholeMoney(-1), false);
  assert.equal(u.isWholeMoney(m.FOLIO_MONEY_MAX + 1), false);
  assert.equal(u.isPositiveWithin(1.234, 3, 9999.999), true);
  assert.equal(u.isPositiveWithin(1.2345, 3, 9999.999), false);
  assert.equal(u.isPositiveWithin(0, 3, 100), false);
  assert.equal(u.isPositiveWithin(101, 3, 100), false);
  assert.equal(u.scaleOf(2), 0);
  assert.equal(u.scaleOf(0.001), 3);
});

test('Lý do: trống khi bắt buộc · 500 ký tự · kiểu Phần trăm tối đa 450 (R-08-02-44)', () => {
  assert.equal(u.reasonIssue('  ', true), 'required');
  assert.equal(u.reasonIssue('  ', false), null);
  assert.equal(u.reasonIssue('a'.repeat(500), true), null);
  assert.equal(u.reasonIssue('a'.repeat(501), true), 'tooLong');
  assert.equal(u.discountReasonMax(true), 450);
  assert.equal(u.discountReasonMax(false), 500);
  assert.equal(u.reasonIssue('a'.repeat(451), true, u.discountReasonMax(true)), 'tooLong');
});

// ── (2) dấu nội dung ───────────────────────────────────────────────────────
test('Dấu nội dung: bỏ requestId và expectedDate, ổn định theo khoá; đổi nội dung thì đổi dấu', () => {
  const a = { reservationId: 1, amount: 100, expectedDate: '2026-11-30', requestId: 'r1' };
  const b = { requestId: 'r2', amount: 100, expectedDate: '2026-12-01', reservationId: 1 };
  assert.equal(u.fingerprintOf(a), u.fingerprintOf(b));
  assert.notEqual(u.fingerprintOf(a), u.fingerprintOf({ ...a, amount: 200 }));
});

test('Dấu nội dung của thông tin khách chỉ là BĂM — không chứa họ tên / email / điện thoại (A-109)', () => {
  const p = u.buildPageInfoPayload({ receiverName: 'Nguyen Van Bi Mat', receiverEmail: 'bimat@example.com', receiverPhone: '0912345678' }, 9, 101, 1, null, '');
  const fp = u.fingerprintOf(p);
  assert.match(fp, /^fp:[0-9a-f]{14}$/);
  for (const secret of ['Nguyen', 'bimat', '0912345678']) assert.equal(fp.includes(secret), false);
});

// ── (3) kết cục · dừng sau await ───────────────────────────────────────────
test('Kết cục lệnh ghi: OK · ERR-DUP · ERR-STATE · BUSY · DAY · trùng mã tham chiếu · lỗi theo ô · chặn', () => {
  assert.equal(u.outcomeKind(true, 'OK', ''), 'ok');
  assert.equal(u.outcomeKind(true, 'ERR-DUP', ''), 'dup');
  assert.equal(u.outcomeKind(false, 'ERR-STATE', ''), 'state');
  assert.equal(u.outcomeKind(false, 'ERR-BUSY', ''), 'busy');
  assert.equal(u.outcomeKind(false, 'ERR-DAY', ''), 'day');
  assert.equal(u.outcomeKind(false, 'WARN_DUP_PAYMENTREF', ''), 'dupRef');
  assert.equal(u.outcomeKind(false, 'REFUND_CAP', ''), 'blocked');
  assert.equal(u.outcomeKind(false, '', 'Quantity'), 'field');
  assert.equal(u.outcomeKind(false, '', ''), 'other');
  assert.equal(u.fieldKey('Quantity'), 'quantity');
  assert.equal(u.fieldKey(''), '');
});

test('Dừng sau await: huỷ · hộp «bỏ thay đổi» mở · khách sạn đổi (lessons #25)', () => {
  assert.equal(u.mustStop(false, 1, 1, false), false);
  assert.equal(u.mustStop(true, 1, 1, false), true);
  assert.equal(u.mustStop(false, 1, 1, true), true);
  assert.equal(u.mustStop(false, 1, 2, false), true);
});

// ── (4) thẻ Trang · chọn dòng ──────────────────────────────────────────────
test('Thẻ Trang: trang đã dùng + MỘT thẻ CHƯA TẠO + HỦY; trang mặc định = trang có giao dịch đầu tiên', () => {
  const pages = [
    { page: 1, balance: 10, count: 2, hasInfo: false }, { page: 2, balance: 0, count: 0, hasInfo: true }, { page: 3, balance: 0, count: 0, hasInfo: false },
    { page: 4, balance: 0, count: 0, hasInfo: false }, { page: 100, balance: 0, count: 1, hasInfo: false },
  ];
  const tabs = u.buildTabs(pages);
  assert.deepEqual(tabs.map((t) => [t.page, t.kind]), [[1, 'page'], [2, 'page'], [3, 'new'], [100, 'cancelled']]);
  assert.equal(u.defaultPage(pages), 1);
  assert.equal(u.defaultPage([{ page: 1, balance: 0, count: 0, hasInfo: false }]), 1);
  assert.equal(u.defaultPage([{ page: 1, balance: 0, count: 0, hasInfo: false }, { page: 2, balance: 5, count: 1, hasInfo: false }]), 2);
  assert.equal(u.postPageOf(100), 1);
  assert.equal(u.postPageOf(3), 3);
});

test('Chọn dòng: trang HỦY và dòng canSelect=false khoá; tối đa 200; chọn cả trang cắt ở 200', () => {
  assert.equal(u.rowSelectable(tx({ page: 100 })), false);
  assert.equal(u.rowSelectable(tx({ canSelect: false })), false);
  assert.deepEqual(u.toggleSelected([], tx({ id: 7 }), true), { ids: [7], overLimit: false });
  assert.deepEqual(u.toggleSelected([7], tx({ id: 7 }), false), { ids: [], overLimit: false });
  assert.deepEqual(u.toggleSelected([], tx({ id: 7, page: 100 }), true), { ids: [], overLimit: false });
  const full = Array.from({ length: 200 }, (_, i) => i + 1);
  assert.deepEqual(u.toggleSelected(full, tx({ id: 999 }), true), { ids: full, overLimit: true });
  const rows = Array.from({ length: 250 }, (_, i) => tx({ id: i + 1 }));
  const all = u.toggleAllSelected(rows, true);
  assert.equal(all.ids.length, 200);
  assert.equal(all.overLimit, true);
  assert.deepEqual(u.toggleAllSelected(rows, false).ids, []);
});

test('Làm mới giữ lựa chọn: chỉ giữ dòng còn hiện và còn chọn được (lessons #19)', () => {
  const rows = [tx({ id: 1 }), tx({ id: 2, page: 100 }), tx({ id: 3 })];
  assert.deepEqual(u.keepSelection([1, 2, 3, 4], rows), [1, 3]);
  assert.deepEqual(u.selectedRows([3, 4], rows).map((r) => r.id), [3]);
});

// ── (5) điều kiện nút ──────────────────────────────────────────────────────
test('Nút ghi khoá khi Folio đã đóng sổ, chưa chọn Folio hoặc thiếu quyền; mục cần dòng khoá khi chưa chọn / quá 200', () => {
  assert.equal(u.writeAction({ isClosed: false }, true).enabled, true);
  assert.deepEqual(u.writeAction({ isClosed: true }, true), { enabled: false, reasonKey: 'folio.lock.closed' });
  assert.deepEqual(u.writeAction(null, true), { enabled: false, reasonKey: 'folio.lock.noFolio' });
  assert.deepEqual(u.writeAction({ isClosed: false }, false), { enabled: false, reasonKey: 'folio.lock.noRole' });
  assert.equal(u.selectionAction({ isClosed: false }, 0, true).reasonKey, 'folio.lock.noSelection');
  assert.equal(u.selectionAction({ isClosed: false }, 3, true).enabled, true);
  assert.equal(u.selectionAction({ isClosed: false }, 201, true).reasonKey, 'folio.lock.tooMany');
  assert.equal(u.selectionAction({ isClosed: true }, 3, true).reasonKey, 'folio.lock.closed');
});

test('Huỷ giao dịch trên Folio đóng sổ chỉ mở khi MỌI dòng đã chọn được máy chủ đánh dấu huỷ được lúc đóng sổ (phí huỷ — R-08-01-18 b, R-08-04-8)', () => {
  const fee = { canCancelWhenClosed: true };
  const other = { canCancelWhenClosed: false };
  assert.equal(u.cancelAction({ isClosed: true }, [fee], 1, true).enabled, true);
  assert.equal(u.cancelAction({ isClosed: true }, [fee, fee], 2, true).enabled, true);
  assert.deepEqual(u.cancelAction({ isClosed: true }, [fee, other], 2, true), { enabled: false, reasonKey: 'folio.lock.closed' });
  assert.equal(u.cancelAction({ isClosed: true }, [{}], 1, true).reasonKey, 'folio.lock.closed');
  assert.equal(u.cancelAction({ isClosed: true }, [fee], 2, true).reasonKey, 'folio.lock.closed', 'còn dòng đã chọn không nằm trong bảng ⇒ không mở');
  assert.equal(u.cancelAction({ isClosed: true }, [], 0, true).reasonKey, 'folio.lock.closed');
  assert.equal(u.cancelAction({ isClosed: true }, [fee], 1, false).reasonKey, 'folio.lock.noRole');
  assert.equal(u.cancelAction(null, [fee], 1, true).reasonKey, 'folio.lock.noFolio');
  assert.equal(u.cancelAction({ isClosed: false }, [other], 1, true).enabled, true);
  assert.equal(u.cancelAction({ isClosed: false }, [], 0, true).reasonKey, 'folio.lock.noSelection');
});

test('«Điều chỉnh một phần» đã gỡ (dev 2026-12-08, decisions #55): FE không còn hàm chọn kiểu / dựng thân lệnh; kiểu điều chỉnh còn dùng cho «Điều chỉnh sau Check-out»', () => {
  assert.equal(u.adjustableRows, undefined);
  assert.equal(u.adjustModesFor, undefined);
  assert.equal(u.buildAdjustPayload, undefined);
  assert.deepEqual([...m.FOLIO_ADJUST_MODES], ['quantity', 'products', 'percent', 'amount']);
});

test('Tổng huỷ · ô tiền mặt thật CHỈ cho dòng tiền mặt thuộc ca đã chốt (sourceShiftClosed — R-08-04-18)', () => {
  assert.equal(u.cancelTotal([tx({ total: 100 }), tx({ total: -30 })]), 70);
  assert.equal(u.needsRealCashFlag({ isCash: true, sourceShiftClosed: true }), true);
  assert.equal(u.needsRealCashFlag({ isCash: true, sourceShiftClosed: false }), false);   // ca còn mở: có shiftId nhưng KHÔNG hỏi
  assert.equal(u.needsRealCashFlag({ isCash: false, sourceShiftClosed: true }), false);
  assert.equal(u.needsRealCashFlag({ isCash: true }), false);
});

// ── (6) số dư ──────────────────────────────────────────────────────────────
const bills = [
  { folioReservationRoomId: null, folioName: 'MAIN', page: 1, revenueTotal: 0, paymentTotal: 0, balance: -300, refundableMax: 120, count: 1, hasInfo: false },
  { folioReservationRoomId: 101, folioName: '101', page: 1, revenueTotal: 0, paymentTotal: 0, balance: 1250000, refundableMax: 0, count: 2, hasInfo: false },
];

test('Số dư bill: MAIN = null; bill chưa có giao dịch = 0', () => {
  assert.equal(u.billBalance(bills, 101, 1), 1250000);
  assert.equal(u.billBalance(bills, null, 1), -300);
  assert.equal(u.billBalance(bills, 101, 2), 0);
  // Trần hoàn do MÁY CHỦ trả (A-232): lấy đúng số của bill, KHÔNG suy từ số dư (MAIN thừa 300 nhưng trần chỉ 120); bill chưa có giao dịch ⇒ 0.
  assert.equal(u.billRefundableMax(bills, null, 1), 120);
  assert.equal(u.billRefundableMax(bills, 101, 1), 0);
  assert.equal(u.billRefundableMax(bills, 101, 2), 0);
  assert.equal(u.roomIdOf(0), null);
  assert.equal(u.roomIdOf(101), 101);
  assert.equal(u.roomIdOf(null), null);
  assert.equal(u.folioRoomIdOf(0), null);
  assert.equal(u.folioRoomIdOf(101), 101);
});

test('Trần theo bill: hoàn tiền không vượt số thừa (câu 1) và không vượt trần tiền thật của máy chủ (câu 2); công nợ không vượt số nợ; thanh toán · đặt cọc không trần (R-08-03-13, 16)', () => {
  const K = m.FOLIO_PAYMENT_KIND;
  assert.equal(u.signedAmount(K.Refund, 100), 100);
  assert.equal(u.signedAmount(K.Payment, 100), -100);
  // Hoàn tiền (A-232): vượt SỐ THỪA ⇒ câu «đang thừa» (khớp câu máy chủ); không vượt số thừa nhưng vượt `refundableMax` (tiền thật đã thu) ⇒ câu «tiền thật».
  assert.equal(u.paymentCapIssue(K.Refund, -150, 150, 150), null);
  assert.equal(u.paymentCapIssue(K.Refund, -150, 151, 150), 'refundOverSurplus');
  assert.equal(u.paymentCapIssue(K.Refund, 0, 1, 0), 'refundOverSurplus', 'bill không thừa: vượt số thừa 0');
  assert.equal(u.paymentCapIssue(K.Refund, 500, 1, 0), 'refundOverSurplus', 'bill còn nợ: không có số thừa');
  assert.equal(u.paymentCapIssue(K.Refund, -150, 150, 40), 'refundCap', 'thừa 150 nhưng tiền thật chỉ 40, hoàn 150 vượt tiền thật');
  assert.equal(u.paymentCapIssue(K.Refund, -150, 40, 40), null, 'hoàn đúng bằng tiền thật ⇒ được');
  assert.equal(u.paymentCapIssue(K.Refund, -150, 41, 40), 'refundCap', 'số thừa 150 KHÔNG còn là trần (công nợ / giảm giá không phải tiền thật)');
  assert.equal(u.paymentCapIssue(K.Refund, -150, 1, 0), 'refundCap', 'bill thừa do công nợ / giảm giá mà trần 0 ⇒ chặn mọi số');
  assert.equal(u.paymentCapIssue(K.Refund, -150, 151, 40), 'refundOverSurplus', 'vượt cả hai ⇒ báo câu số thừa (như máy chủ)');
  assert.equal(u.paymentCapIssue(K.Receivable, 500, 500, 0), null);
  assert.equal(u.paymentCapIssue(K.Receivable, 500, 501, 0), 'receivableCap');
  assert.equal(u.paymentCapIssue(K.Payment, 0, 999999, 0), null);
  assert.equal(u.paymentCapIssue(K.Deposit, -10, 5, 0), null);
});

test('«Tính số dư về 0»: thanh toán / công nợ lấy số dư dương, hoàn tiền lấy số thừa; sai chiều ⇒ không điền', () => {
  const K = m.FOLIO_PAYMENT_KIND;
  assert.equal(u.zeroBalanceAmount(K.Payment, 1250000, 0), 1250000);
  assert.equal(u.zeroBalanceAmount(K.Payment, -5, 0), null);
  assert.equal(u.zeroBalanceAmount(K.Refund, -150, 150), 150);
  assert.equal(u.zeroBalanceAmount(K.Refund, -150, 40), 40, 'Hoàn tiền điền TRẦN HOÀN của máy chủ, không điền số thừa');
  assert.equal(u.zeroBalanceAmount(K.Refund, -150, 0), null, 'trần 0 ⇒ nút tắt dù bill đang thừa');
  assert.equal(u.zeroBalanceAmount(K.Refund, 150, 0), null);
  assert.equal(u.zeroBalanceAmount(K.Payment, 1250000, 7), 1250000, 'trần hoàn không ảnh hưởng Thanh toán');
  assert.equal(u.zeroBalanceAmount(K.Receivable, 0, 0), null);
});

test('Đền bù ≤ số khách còn nợ; giảm giá vượt nợ chỉ cảnh báo; Phần trăm chỉ cho dịch vụ IsNET', () => {
  assert.equal(u.compensationCap(500), 500);
  assert.equal(u.compensationCap(-20), 0);
  assert.equal(u.discountExceedsDebt(600, 500), true);
  assert.equal(u.discountExceedsDebt(500, 500), false);
  assert.equal(u.discountExceedsDebt(10, -5), false);
  assert.equal(u.discountExceedsDebt(null, 500), false);
  assert.equal(u.percentAllowed({ isNET: true }), true);
  assert.equal(u.percentAllowed({ isNET: false }), false);
  assert.equal(u.percentAllowed(null), false);
});

// ── (7) thân lệnh ──────────────────────────────────────────────────────────
const KEYS = {
  service: ['reservationId', 'serviceId', 'useReservationRoomId', 'folioReservationRoomId', 'page', 'quantity', 'price', 'discountRate', 'discountPrice', 'note', 'products', 'expectedDate', 'requestId'],
  payment: ['reservationId', 'kind', 'serviceId', 'folioReservationRoomId', 'page', 'amount', 'paymentRef', 'note', 'confirmDuplicateRef', 'expectedDate', 'requestId', 'payFor', 'payForRoomId'],
  compensation: ['reservationId', 'useReservationRoomId', 'folioReservationRoomId', 'page', 'amount', 'reason', 'expectedDate', 'requestId'],
  discount: ['reservationId', 'serviceId', 'useReservationRoomId', 'folioReservationRoomId', 'page', 'isPercent', 'amount', 'percent', 'reason', 'expectedDate', 'requestId'],
  cancel: ['reservationId', 'transactionIds', 'reason', 'realCash', 'expectedDate', 'requestId'],
  pageInfo: ['reservationId', 'folioReservationRoomId', 'page', 'receiverName', 'receiverAddress', 'receiverTaxCode', 'receiverPhone', 'receiverEmail', 'note', 'expectedUpdatedDate', 'requestId'],
  setting: ['maxPage', 'maxQuantity', 'allowManualHourPrice', 'expectedUpdatedDate', 'requestId'],
};
const keysOf = (o) => Object.keys(o).sort();

test('Thân lệnh LUÔN đủ trường dù ô trống (lessons #13) — tên khớp từng thuộc tính Command', () => {
  assert.deepEqual(keysOf(u.buildPostServicePayload({}, 9, null, [], null, '')), [...KEYS.service].sort());
  assert.deepEqual(keysOf(u.buildPaymentPayload({}, 9, 0, false, null, '')), [...KEYS.payment].sort());
  assert.deepEqual(keysOf(u.buildCompensationPayload({}, 9, null, '')), [...KEYS.compensation].sort());
  assert.deepEqual(keysOf(u.buildDiscountPayload({}, 9, null, '')), [...KEYS.discount].sort());
  assert.deepEqual(keysOf(u.buildCancelPayload(9, [tx()], {}, null, null, '')), [...KEYS.cancel].sort());
  assert.deepEqual(keysOf(u.buildPageInfoPayload({}, 9, null, 1, null, '')), [...KEYS.pageInfo].sort());
  assert.deepEqual(keysOf(u.buildSettingPayload({ maxPage: 6, maxQuantity: 100, allowManualHourPrice: false }, null, '')), [...KEYS.setting].sort());
  assert.deepEqual(keysOf(u.buildClearPayload(9, 'x')), ['reason', 'reservationId']);
});

test('Giảm giá: chỉ giá trị của KIỂU đang chọn được gửi (R-08-02-43)', () => {
  const pct = u.buildDiscountPayload({ isPercent: true, amount: 999, percent: 10, serviceId: 3, page: 1 }, 9, 'd', 'r');
  assert.equal(pct.percent, 10);
  assert.equal(pct.amount, null);
  const amt = u.buildDiscountPayload({ isPercent: false, amount: 999, percent: 10, serviceId: 3, page: 1 }, 9, 'd', 'r');
  assert.equal(amt.amount, 999);
  assert.equal(amt.percent, null);
  assert.equal(u.buildDiscountPayload({}, 9, 'd', 'r').isPercent, null);
});

test('Huỷ: cờ tiền mặt thật chỉ cho dòng tiền mặt của ca đã chốt, mặc định Có, Không chỉ khi người dùng chọn; không có dòng thuộc diện ⇒ mảng rỗng', () => {
  const rows = [tx({ id: 1 }), tx({ id: 2, isCash: true, shiftId: 5, sourceShiftClosed: true }), tx({ id: 3, isCash: true, shiftId: 6, sourceShiftClosed: true }), tx({ id: 4, isCash: true, shiftId: 7, sourceShiftClosed: false })];
  const p = u.buildCancelPayload(9, rows, { 3: false, 4: false }, '  nhầm  ', '2026-11-30', 'r');
  assert.deepEqual(p.transactionIds, [1, 2, 3, 4]);
  assert.deepEqual(p.realCash, [{ transactionId: 2, hasRealCash: true }, { transactionId: 3, hasRealCash: false }]);
  assert.equal(p.reason, 'nhầm');
  assert.deepEqual(u.buildCancelPayload(9, [tx({ isCash: true, shiftId: 5 })], {}, 'x', 'd', 'r').realCash, []);
});

test('Điều chỉnh theo sản phẩm: dòng trùng ProductId được GỘP trước khi gửi (máy chủ cộng dồn theo ProductId); bảng gốc gộp theo sản phẩm', () => {
  const merged = u.productLines([{ productId: 1, quantity: 1.1, price: 5 }, { productId: 2, quantity: 0, price: 7 }, { productId: 1, quantity: 0.2, price: 9 }, { productId: 3, quantity: 2, price: null }]);
  assert.deepEqual(merged, [{ productId: 1, quantity: 1.3, price: 5 }, { productId: 3, quantity: 2, price: null }]);
  assert.equal(new Set(merged.map((l) => l.productId)).size, merged.length);
  assert.deepEqual(u.mergeItemsByProduct([{ productId: 1, productName: 'A', quantity: 2, price: 5 }, { productId: 1, productName: 'A', quantity: 1.5, price: 5 }, { productId: 2, productName: 'B', quantity: 1, price: 3 }]),
    [{ productId: 1, name: 'A', original: 3.5, price: 5, remaining: 3.5 }, { productId: 2, name: 'B', original: 1, price: 3, remaining: 1 }]);
  // số lượng CÒN LẠI do máy chủ trả (đã trừ lần điều chỉnh trước) thắng số gốc; lấy giá trị của dòng đầu, KHÔNG cộng dồn
  assert.deepEqual(u.mergeItemsByProduct([{ productId: 1, productName: 'A', quantity: 2, price: 5, remainingQuantity: 1.5 }, { productId: 1, productName: 'A', quantity: 1, price: 5, remainingQuantity: 1.5 }]),
    [{ productId: 1, name: 'A', original: 3, price: 5, remaining: 1.5 }]);
  assert.equal(u.mergeItemsByProduct([{ productId: 1, productName: 'A', quantity: 2, price: 5, remainingQuantity: 0 }])[0].remaining, 0);   // còn lại 0 KHÔNG bị coi là «thiếu»
});

test('Mã chặn có câu giải thích riêng (ADJUSTMENT_PAIR, hai mã công nợ khi huỷ); mã khác dùng thông điệp máy chủ', () => {
  // dev 2026-12-24 (S11 · S1c): AMOUNT_ZERO của «Điều chỉnh một phần» đã bỏ; hai mã công nợ đối tác của huỷ Receivable được FE dịch ra câu có TÊN dòng.
  assert.equal(m.FOLIO_CODES.AmountZero, undefined, 'mã AMOUNT_ZERO không còn ở FE');
  assert.equal(u.blockedMessageKey('AMOUNT_ZERO'), null);
  assert.equal(m.FOLIO_CODES.DebtNegativeAfterCancel, 'DEBT_NEGATIVE_AFTER_CANCEL');
  assert.equal(m.FOLIO_CODES.ReceivableAllocated, 'RECEIVABLE_ALLOCATED');
  assert.equal(u.blockedMessageKey('DEBT_NEGATIVE_AFTER_CANCEL'), null, 'công nợ âm: câu máy chủ mang SỐ TIỀN từng dòng — không có câu cố định ở FE (review 2026-12-24, R3a)');
  assert.equal(u.blockedMessageKey('RECEIVABLE_ALLOCATED'), 'folio.code.RECEIVABLE_ALLOCATED');
  assert.equal(u.blockedMessageKey('ADJUST_EXCEEDS'), null);
  assert.equal(m.FOLIO_CODES.AdjustmentPair, 'ADJUSTMENT_PAIR');
  assert.equal(u.blockedMessageKey('ADJUSTMENT_PAIR'), 'folio.code.ADJUSTMENT_PAIR', 'dòng điều chỉnh ở trang khác của bảng: câu giải thích riêng (review đợt 2)');
  assert.equal(u.outcomeKind(false, 'DEBT_NEGATIVE_AFTER_CANCEL', ''), 'blocked');
});

test('Dịch vụ theo sản phẩm: bỏ số lượng / giá, gửi bảng sản phẩm; lý do sửa giá chỉ khi giá khác niêm yết', () => {
  const svc = { id: 1, billType: 1, price: 100 };
  const p = u.buildPostServicePayload({ quantity: 5, price: 100, serviceId: 1 }, 9, svc, [{ productId: 1, quantity: 3, price: null }, { productId: 2, quantity: 0, price: null }], 'd', 'r');
  assert.deepEqual([p.quantity, p.price], [null, null]);
  assert.deepEqual(p.products, [{ productId: 1, quantity: 3, price: null }]);
  const plain = { id: 2, billType: 0, price: 100 };
  const same = u.buildPostServicePayload({ quantity: 1, price: 100 }, 9, plain, [], 'd', 'r');
  assert.equal(same.products, null);
  const changed = u.buildPostServicePayload({ quantity: 1, price: 90 }, 9, plain, [], 'd', 'r');
  assert.equal(changed.price, 90);
  assert.equal('priceReason' in changed, false, 'sửa giá không hỏi lý do');
  assert.equal(u.productsIssue([{ quantity: 0 }, { quantity: null }], 10), 'none');
  assert.equal(u.productsIssue([{ quantity: 1.2345 }], 10), 'scale');
  assert.equal(u.productsIssue([{ quantity: 11 }], 10), 'max');
  assert.equal(u.productsIssue([{ quantity: 1 }], 10), null);
  assert.deepEqual(u.discountLock(5, null), { rateLocked: false, priceLocked: true });
  assert.deepEqual(u.discountLock(null, 100), { rateLocked: true, priceLocked: false });
  assert.deepEqual(u.discountLock(0, 0), { rateLocked: false, priceLocked: false });
});

test('Thanh toán: Folio MAIN (0) gửi null; ô trống gửi null chứ không 0', () => {
  const p = u.buildPaymentPayload({ serviceId: 3, folioReservationRoomId: 0, page: 1, amount: 50000, paymentRef: ' ', note: null }, 9, 2, true, 'd', 'r');
  assert.equal(p.folioReservationRoomId, null);
  assert.equal(p.paymentRef, null);
  assert.equal(p.amount, 50000);
  assert.equal(p.kind, 2);
  assert.equal(p.confirmDuplicateRef, true);
  assert.equal(u.buildPaymentPayload({}, 9, 0, false, null, '').amount, null);
});

// ── (8) thông tin khách · cấu hình ─────────────────────────────────────────
test('Mã số thuế: chỉ cảnh báo mềm khi không đủ 10 / 13 chữ số; trống thì không cảnh báo', () => {
  assert.equal(u.taxCodeWarning(null), false);
  assert.equal(u.taxCodeWarning('0123456789'), false);
  assert.equal(u.taxCodeWarning('0123456789-001'), false);
  assert.equal(u.taxCodeWarning('12345'), true);
  assert.equal(u.taxCodeWarning('01234567890'), true);
});

test('Thông tin khách: sáu ô trống = xoá dòng; ô vượt độ dài; version đi nguyên chuỗi; Folio đóng sổ ⇒ chỉ xem', () => {
  assert.equal(u.pageInfoAllBlank({ receiverName: '  ', note: null }), true);
  assert.equal(u.pageInfoAllBlank({ receiverName: 'A' }), false);
  assert.deepEqual(u.pageInfoTooLong({ receiverName: 'a'.repeat(201), receiverEmail: 'a'.repeat(100) }), ['receiverName']);
  const p = u.buildPageInfoPayload({ receiverName: ' An ' }, 9, 101, 2, '2026-11-30T10:00:00.1234567', 'r');
  assert.equal(p.expectedUpdatedDate, '2026-11-30T10:00:00.1234567');
  assert.equal(p.receiverName, 'An');
  assert.equal(p.folioReservationRoomId, 101);
  assert.equal(u.pageInfoReadOnly({ isReadOnly: true }, true), true);
  assert.equal(u.pageInfoReadOnly({ isReadOnly: false }, false), true);
  assert.equal(u.pageInfoReadOnly(null, true), true);
  assert.equal(u.pageInfoReadOnly({ isReadOnly: false }, true), false);
});

test('Cấu hình: số trang 1–99 nguyên; số lượng 1–9.999,999 ≤ 3 lẻ; y nguyên ⇒ khoá Lưu', () => {
  const ok = { maxPage: 6, maxQuantity: 100, allowManualHourPrice: false };
  assert.deepEqual(u.settingIssues(ok), {});
  assert.ok(u.settingIssues({ ...ok, maxPage: 0 }).maxPage);
  assert.ok(u.settingIssues({ ...ok, maxPage: 100 }).maxPage);
  assert.ok(u.settingIssues({ ...ok, maxPage: 1.5 }).maxPage);
  assert.ok(u.settingIssues({ ...ok, maxPage: null }).maxPage);
  assert.ok(u.settingIssues({ ...ok, maxQuantity: 0.5 }).maxQuantity);
  assert.ok(u.settingIssues({ ...ok, maxQuantity: 10000 }).maxQuantity);
  assert.ok(u.settingIssues({ ...ok, maxQuantity: 5.0001 }).maxQuantity);
  assert.equal(u.settingUnchanged(ok, { ...ok }), true);
  assert.equal(u.settingUnchanged({ ...ok, maxPage: 7 }, ok), false);
});

test('Gộp bản đọc cấu hình lại: ô chưa chạm lấy giá trị mới, ô đã chạm giữ (lessons #20)', () => {
  const current = { maxPage: 10, maxQuantity: 100, allowManualHourPrice: true };
  const fresh = { maxPage: 8, maxQuantity: 200, allowManualHourPrice: false };
  assert.deepEqual(u.mergeSetting(current, fresh, new Set(['maxPage'])), { maxPage: 10, maxQuantity: 200, allowManualHourPrice: false });
  assert.deepEqual(u.mergeSetting(current, fresh, new Set()), fresh);
  assert.deepEqual(u.mergeSetting(current, fresh, new Set(['maxPage', 'maxQuantity', 'allowManualHourPrice'])), current);
});

// ── (9) RequestId với RequestIntent THẬT ───────────────────────────────────
function fakeStorage() {
  const map = new Map();
  return { getItem: (k) => map.get(k) ?? null, setItem: (k, v) => map.set(k, v), removeItem: (k) => map.delete(k) };
}
function counter() { let n = 0; return () => `id-${++n}`; }
const fpOf = (amount) => u.fingerprintOf(u.buildPaymentPayload({ serviceId: 3, page: 1, amount }, 9, 0, false, 'd', ''));

test('RequestId: bấm lại sau khi MẤT phản hồi dùng đúng mã cũ, kể cả khi ngày hệ thống (expectedDate) đổi; sau OK / ERR-STATE là ý định MỚI', () => {
  const intent = new intentMod.RequestIntent(fakeStorage(), 'k', new Map(), counter());
  const a = intent.next(u.fingerprintOf({ ...u.buildPaymentPayload({ amount: 100 }, 9, 0, false, '2026-11-30', '') }));
  const again = intent.next(u.fingerprintOf({ ...u.buildPaymentPayload({ amount: 100 }, 9, 0, false, '2026-12-01', '') }));
  assert.equal(again.requestId, a.requestId);
  assert.equal(again.ownRepeat, true);
  intent.settle(a.requestId);
  assert.notEqual(intent.next(fpOf(100)).requestId, a.requestId);
});

test('RequestId: ĐỔI nội dung ở hộp đang mở KHÔNG sinh mã mới (không ghi hai phiếu), dấu khác nên ERR-DUP không phải «đúng nội dung này»', () => {
  const intent = new intentMod.RequestIntent(fakeStorage(), 'k', new Map(), counter());
  const first = intent.next(fpOf(100));
  const edited = intent.next(fpOf(250));
  assert.equal(edited.requestId, first.requestId);
  assert.equal(edited.sameContent, false);   // ⇒ ERR-DUP không được coi là «đã ghi đúng nội dung này»
});

test('RequestId: ERR-DUP chỉ là «đúng lần đang làm» khi chính hộp gửi lại cùng nội dung; lệnh mang dữ liệu khách KHÔNG BAO GIỜ (A-109)', () => {
  const intent = new intentMod.RequestIntent(fakeStorage(), 'k', new Map(), counter());
  const first = intent.next(fpOf(100));
  assert.equal(intentMod.isSameDuplicate(first, false, true), false);   // lần gửi đầu mà đã ERR-DUP ⇒ mã đến từ nơi khác
  const again = intent.next(fpOf(100));
  assert.equal(intentMod.isSameDuplicate(again, false, true), true);
  assert.equal(intentMod.isSameDuplicate(again, true, true), false);
});

test('RequestId: khoá lần chờ theo (người, khách sạn, việc) — thiếu khách sạn thì không lưu', () => {
  assert.equal(intentMod.pendingKey('folio', 5, 0, 'service:9'), null);
  assert.equal(intentMod.pendingKey('folio', 5, 3, 'service:9'), 'folio:pending:5:3:service:9');
  assert.notEqual(intentMod.pendingKey('folio', 5, 3, 'pay:0:9'), intentMod.pendingKey('folio', 5, 3, 'pay:2:9'));
});

// ── (10) làm mới · bộ lọc ──────────────────────────────────────────────────
test('Chu kỳ làm mới: đơn < 20 phòng-đơn = 5 / 20 giây; ≥ 20 = 30 / 60 giây; danh sách chỉ áp khi đủ chu kỳ (R-08-01-15)', () => {
  assert.deepEqual(u.refreshPlan(19), { listMs: 20000, totalsMs: 5000 });
  assert.deepEqual(u.refreshPlan(20), { listMs: 60000, totalsMs: 30000 });
  assert.equal(u.listDue(25000, 0, 20000), true);
  assert.equal(u.listDue(15000, 0, 20000), false);
});

test('Dải ngày hệ thống trễ ≥ 2 ngày; tông số dư; khoảng ngày lọc đủ hai đầu và không đảo', () => {
  assert.equal(u.delayVisible(1), false);
  assert.equal(u.delayVisible(2), true);
  assert.equal(u.delayVisible(null), false);
  assert.equal(u.balanceTone(10), 'error');
  assert.equal(u.balanceTone(-10), 'warn');
  assert.equal(u.balanceTone(0), 'success');
  assert.equal(u.rangeIssue('2026-11-01', null), 'incomplete');
  assert.equal(u.rangeIssue('2026-11-10', '2026-11-01'), 'reversed');
  assert.equal(u.rangeIssue('2026-11-01', '2026-11-10'), null);
  assert.equal(u.rangeIssue(null, null), null);
  assert.equal(u.toDateParam(new Date(2026, 10, 5)), '2026-11-05');
  assert.equal(u.toDateParam('2026-11-05 00:00:00'), '2026-11-05');
  assert.equal(u.toDateParam('x'), null);
  assert.deepEqual(u.checkKeyword('a'), { keyword: null, error: null });
  assert.deepEqual(u.checkKeyword(' BK-1 '), { keyword: 'BK-1', error: null });
  assert.equal(u.checkKeyword('x'.repeat(101)).error, 'tooLong');
});

// ── Trình bày M1 v2 (ui-design.md v2.2 H5 · v2.3 #2 · #3 · #4 · #7 — 2026-12-06) ─────────────
test('Ngày dd/MM/yyyy đọc thẳng phần ngày (không lệch múi giờ); thời điểm dd/MM/yyyy HH:mm:ss; trống / sai ⇒ «—»', () => {
  assert.equal(u.folioDate('2026-11-30'), '30/11/2026');
  assert.equal(u.folioDate('2026-11-30T00:00:00'), '30/11/2026');
  assert.equal(u.folioDate('2026-01-05T23:59:59Z'), '05/01/2026', 'phần ngày của chuỗi, không đổi theo múi giờ trình duyệt');
  assert.equal(u.folioDate(new Date(2026, 0, 5)), '05/01/2026');
  assert.equal(u.folioDate(null), '—');
  assert.equal(u.folioDate(''), '—');
  assert.equal(u.folioDate('x'), '—');
  assert.equal(u.folioDateTime(new Date(2026, 11, 6, 8, 5, 9)), '06/12/2026 08:05:09');
  assert.equal(u.folioDateTime('2026-12-06T08:05:09'), '06/12/2026 08:05:09');
  assert.equal(u.folioDateTime(undefined), '—');
});

test('Nghĩa chữ số dư cùng dấu với tông màu: > 0 còn nợ · < 0 thừa · = 0 đã cân', () => {
  for (const [v, state, tone] of [[1, 'due', 'error'], [-1, 'credit', 'warn'], [0, 'even', 'success']]) {
    assert.equal(u.balanceState(v), state);
    assert.equal(u.balanceTone(v), tone);
  }
});

test('Chip dư nợ CHỌN MỘT ⇔ ba ô showZero / showNegative / showPositive (giữ tên tham số BE): Tất cả = cả ba; chip khác = chỉ ô đó; đọc ngược đúng chip', () => {
  assert.deepEqual(u.balanceChipFlags('all'), { showZero: true, showNegative: true, showPositive: true });
  assert.deepEqual(u.balanceChipFlags('due'), { showZero: false, showNegative: false, showPositive: true });
  assert.deepEqual(u.balanceChipFlags('credit'), { showZero: false, showNegative: true, showPositive: false });
  assert.deepEqual(u.balanceChipFlags('even'), { showZero: true, showNegative: false, showPositive: false });
  for (const chip of ['all', 'due', 'credit', 'even']) assert.equal(u.balanceChipOf(u.balanceChipFlags(chip)), chip, `khứ hồi ${chip}`);
  assert.equal(u.balanceChipOf({ showZero: true, showNegative: true, showPositive: false }), 'all', 'tổ hợp cũ không ứng chip ⇒ Tất cả');
  assert.equal(u.balanceChipOf({ showZero: null, showNegative: undefined, showPositive: true }), 'all', 'ô trống = bật (như tham số đọc)');
});

test('Tông pill trạng thái phòng-đơn; bảng đang lọc khi một trong bốn ô khác «Tất cả» / trống', () => {
  assert.equal(u.roomStatusTone(1), 'g-status--info');
  assert.equal(u.roomStatusTone(3), 'g-status--success');
  assert.equal(u.roomStatusTone(0), 'g-status--warn');
  assert.equal(u.roomStatusTone(2), 'g-status--error');
  assert.equal(u.roomStatusTone(4), '');
  assert.equal(u.roomStatusTone(null), '');
  const ALL = -1;
  assert.equal(u.txFilterActive({ useReservationRoomId: ALL, serviceId: ALL, dateFrom: null, dateTo: null }, ALL), false);
  assert.equal(u.txFilterActive({ useReservationRoomId: ALL, serviceId: ALL, dateFrom: '', dateTo: undefined }, ALL), false);
  assert.equal(u.txFilterActive({ useReservationRoomId: 101, serviceId: ALL }, ALL), true);
  assert.equal(u.txFilterActive({ serviceId: 0 }, ALL), true, 'id 0 vẫn là một lựa chọn');
  assert.equal(u.txFilterActive({ dateTo: '2026-12-01' }, ALL), true);
});

test('tiêu đề màn Folio: phần nào trống thì bỏ luôn dấu ngăn của phần đó', () => {
  const tr = (key) => ({ 'folio.title': 'Folio' })[key] ?? key;
  assert.equal(u.folioMainTitle({ bookingReference: 'BK-1', bookingName: 'Đoàn Sao Việt' }, tr), 'Folio · BK-1 · Đoàn Sao Việt');
  for (const bookingName of [null, undefined, '', '  ']) assert.equal(u.folioMainTitle({ bookingReference: 'BK-1', bookingName }, tr), 'Folio · BK-1');
  assert.equal(u.folioMainTitle(null, tr), 'Folio', 'đang nạp: chưa có đơn');
});

test('vòng 4 R4-4 / R4-8 / R4-9 / R4-1: helper tiền MỘT chỗ (lõi formatMoneyVi) · nhãn phòng-đơn không chữ cứng · trang đích của hộp ghi · khoá ghi ở bill Đã huỷ', () => {
  assert.equal(u.folioMoney(2000000), '2.000.000');
  assert.equal(u.folioMoney(-2000000), '-2.000.000');
  assert.equal(u.folioMoney(0), '0');
  assert.equal(u.folioMoney(null), '—');
  assert.equal(u.folioMoney(undefined, ''), '');
  assert.equal(u.folioNumber(1.5), '1,5');
  assert.equal(u.folioNumber(12500.125), '12.500,125');
  assert.equal(u.folioRate(8.5), '8,5%');
  assert.equal(u.folioRate(10), '10%');
  assert.equal(u.folioRate(null), '—');
  assert.equal(u.folioRoomName({ code: 'F10', roomCode: '103' }, 'Chưa gán'), 'F10 · 103');
  assert.equal(u.folioRoomName({ code: 'F10', roomCode: null }, 'Chưa gán'), 'F10 · Chưa gán');
  // dev 2026-12-24 (S1b): Folio đích đọc như thẻ Folio — không «MAIN», không «F7 · …» đảo thứ tự.
  const tr = (key, p) => ({ 'folio.card.main': 'Sổ quỹ chung', 'folio.card.room': `P.${p?.room}`, 'folio.card.noRoom': 'Chưa gán phòng', 'folio.main.folio': `Folio ${p?.code}` })[key];
  assert.equal(u.folioTargetName({ folioKey: 0, code: 'MAIN', roomCode: null }, tr), 'Sổ quỹ chung');
  assert.equal(u.folioTargetName({ folioKey: 12, code: '12', roomCode: '105' }, tr), 'P.105 · Folio 12');
  assert.equal(u.folioTargetName({ folioKey: 7, code: '7', roomCode: null }, tr), 'Chưa gán phòng · Folio 7');
  // Cột «Phòng» của giao dịch: chỉ cấp cả đơn mới để trống; phòng chưa gán số vẫn phải hiện là có phòng.
  assert.equal(u.txRoomText({ roomCode: '103', useReservationRoomId: 10 }, 'Chưa gán'), '103');
  assert.equal(u.txRoomText({ roomCode: null, useReservationRoomId: 10 }, 'Chưa gán'), 'Chưa gán');
  assert.equal(u.txRoomText({ roomCode: null, useReservationRoomId: null }, 'Chưa gán'), null);
  // R4-9: trang đích điền sẵn — trang HỦY (100) / trống ⇒ trang 1; giữ đúng hành vi cũ «page && page !== 100 ? page : 1»
  for (const p of [null, undefined, 0, 1, 3, 99, 100]) assert.equal(u.postPageOf(p), p && p !== 100 ? p : 1, `postPageOf(${p})`);
  // R4-1: bill Đã huỷ ⇒ khoá kèm lý do; khoá sẵn (thiếu quyền / đóng sổ) giữ NGUYÊN lý do cũ; trang khác không đổi
  const open = u.writeAction({ isClosed: false }, true);
  assert.deepEqual(u.billWriteAction(open, 100), { enabled: false, reasonKey: 'folio.lock.cancelledPage' });
  assert.deepEqual(u.billWriteAction(open, 1), open);
  assert.deepEqual(u.billWriteAction(u.writeAction({ isClosed: true }, true), 100), { enabled: false, reasonKey: 'folio.lock.closed' });
  assert.deepEqual(u.billWriteAction(u.writeAction(null, true), 100), { enabled: false, reasonKey: 'folio.lock.noFolio' });
});

// ── Bản mẫu chốt (dev 2026-12-08): đích ghi · điền sẵn · tab Folio / Trang · danh sách đơn ──
const card = (over = {}) => ({ folioKey: 10, code: 'F10', roomCode: '103', roomStatus: 3, balance: 500000, isClosed: false, ...over });

test('Đích ghi (R-08-02-9): Folio + trang đang xem; tự chuyển ghi ⇒ sổ quỹ chung, giữ trang; trang HỦY hoặc vượt CF-08 ⇒ trang 1', () => {
  assert.deepEqual(u.writeTargetOf(10, 2, false), { folioKey: 10, page: 2, autoMoved: false });
  assert.deepEqual(u.writeTargetOf(10, 2, true), { folioKey: 0, page: 2, autoMoved: true });
  assert.deepEqual(u.writeTargetOf(0, 3, true), { folioKey: 0, page: 3, autoMoved: false });
  assert.deepEqual(u.writeTargetOf(null, null, false), { folioKey: 0, page: 1, autoMoved: false });
  assert.equal(u.writeTargetOf(10, 100, false).page, 1);
  assert.equal(u.writeTargetOf(10, 6, false, 5).page, 1);
  assert.equal(u.writeTargetOf(10, 5, false, 5).page, 5);
});

test('Đích thu chi: Thanh toán · Hoàn · Công nợ ở lại bill đang xem khi còn số dư dù tự chuyển ghi; bill đã cân và Đặt cọc về sổ quỹ chung', () => {
  const { Payment, Refund, Receivable, Deposit } = m.FOLIO_PAYMENT_KIND;
  const bills = [{ folioReservationRoomId: 10, page: 1, balance: -200000 }, { folioReservationRoomId: 10, page: 2, balance: 500000 }, { folioReservationRoomId: 10, page: 3, balance: 0 }];
  const to = (kind, key, page, auto) => u.paymentTargetOf(kind, key, page, auto, bills, 5);
  for (const kind of [Payment, Refund, Receivable]) {
    assert.deepEqual(to(kind, 10, 2, true), { folioKey: 10, page: 2, autoMoved: false }, `${kind}: còn nợ`);
    assert.deepEqual(to(kind, 10, 1, true), { folioKey: 10, page: 1, autoMoved: false }, `${kind}: đang thừa`);
    assert.deepEqual(to(kind, 10, 3, true), { folioKey: 0, page: 3, autoMoved: true }, `${kind}: đã cân`);
    assert.deepEqual(to(kind, 10, 4, true), { folioKey: 0, page: 4, autoMoved: true }, `${kind}: chưa có bill`);
  }
  assert.deepEqual(to(Deposit, 10, 2, true), { folioKey: 0, page: 2, autoMoved: true });
  assert.deepEqual(to(Deposit, 10, 2, false), { folioKey: 10, page: 2, autoMoved: false });
  assert.deepEqual(to(Payment, 10, 3, false), { folioKey: 10, page: 3, autoMoved: false });
  assert.deepEqual(to(Payment, 0, 2, true), { folioKey: 0, page: 2, autoMoved: false });
  assert.deepEqual(to(Payment, 10, 100, true), { folioKey: 10, page: 1, autoMoved: false }, 'trang HỦY xét số dư Trang 1');
});

test('Phòng phát sinh điền sẵn không đổi theo đích ghi; một phòng mở tự chọn, nhiều phòng bắt chọn; dịch vụ không đòi phòng = cấp cả đơn', () => {
  const rooms = [card(), card({ folioKey: 11, roomStatus: 4 }), card({ folioKey: 0, roomStatus: 3 })];
  const needs = { requireRoom: true };
  assert.equal(u.defaultUseRoom(10, rooms, needs), 10);
  assert.equal(u.defaultUseRoom(11, rooms, needs), null);
  assert.equal(u.defaultUseRoom(0, rooms, needs), 10);
  assert.equal(u.defaultUseRoom(0, [...rooms, card({ folioKey: 12, roomStatus: 1 })], needs), null);
  assert.equal(u.defaultUseRoom(10, rooms, { requireRoom: false }), 0);
});

test('Lưới món: số lượng 0, nút − / + kẹp 0…trần và giữ ≤ 3 chữ số lẻ', () => {
  assert.deepEqual(u.productRowsOf({ products: [{ productId: 1, name: 'Bia', price: 20000 }] }), [{ productId: 1, name: 'Bia', defaultPrice: 20000, quantity: 0, price: 20000, stock: null, unitName: null }]);
  assert.deepEqual(u.productRowsOf(null), []);
  assert.equal(u.stepQuantity(null, -1, 999), 0);
  assert.equal(u.stepQuantity(1.2346, 1, 999), 2.235);
  assert.equal(u.stepQuantity(999, 1, 999), 999);
});

test('Thu chi điền sẵn: Thanh toán = số còn nợ, Hoàn tiền = số đang thừa, Đặt cọc / Công nợ để trống; phương thức gần nhất hoặc duy nhất', () => {
  const kind = m.FOLIO_PAYMENT_KIND;
  assert.equal(u.defaultPaymentAmount(kind.Payment, 500000, 0), 500000);
  assert.equal(u.defaultPaymentAmount(kind.Refund, -200000, 50000), 50000, 'Hoàn tiền = trần hoàn của máy chủ');
  assert.equal(u.defaultPaymentAmount(kind.Refund, -200000, 0), null, 'trần 0 ⇒ để trống');
  for (const [k, v] of Object.entries(kind)) if (k !== 'Payment' && k !== 'Refund') assert.equal(u.defaultPaymentAmount(v, 500000, 0), null, k);
  assert.ok(!u.defaultPaymentAmount(kind.Payment, -1, 0));
  assert.equal(u.defaultMethodId([{ id: 1 }, { id: 2 }], 2), 2);
  assert.equal(u.defaultMethodId([{ id: 1 }, { id: 2 }], 9), null);
  assert.equal(u.defaultMethodId([{ id: 7 }], null), 7);
});

test('«Lưu & thêm mới» của thu chi (R-08-03-20): số tiền, mã tham chiếu, ghi chú đặt null tường minh và không điền sẵn lại', () => {
  const src = readFileSync(join(DIR, 'payment', 'folio-payment-form.component.ts'), 'utf8');
  const body = /afterResetForNext = \(\): void => \{[\s\S]*?\n  \};/.exec(src)?.[0] ?? '';
  assert.match(body, /patchValue\(\{[^}]*amount: null, paymentRef: null, note: null \}/);
  assert.equal(/prefill|defaultPaymentAmount|zeroBalance/.test(body), false);
});

test('Nhớ tạm trong phiên: dịch vụ gần đây tối đa 5, mới nhất trước; phương thức theo loại thu chi; tách theo phạm vi', async () => {
  const session = await loadTs(join(DIR, 'folio.session.ts'));
  cleanups.push(session.cleanup);
  const s = session.mod;
  for (const id of [1, 2, 3, 4, 5, 6, 2]) s.rememberService('a:1', id);
  assert.deepEqual(s.recentServiceIds('a:1'), [2, 6, 5, 4, 3]);
  assert.deepEqual(s.recentServiceIds('a:2'), []);
  s.rememberMethod('a:1', 1, 9);
  assert.equal(s.lastMethodId('a:1', 1), 9);
  assert.equal(s.lastMethodId('a:1', 2), null);
  assert.equal(/localStorage|sessionStorage/.test(readFileSync(join(DIR, 'folio.session.ts'), 'utf8').replace(/\/\/.*$/gm, '')), false);
});

test('Tab Folio: lọc không đổi Folio đang chọn — thẻ ngoài danh sách được ghim, số dư cộng mọi trang kể cả trang 100', () => {
  const pages = [{ page: 1, balance: 300000 }, { page: 100, balance: -100000 }];
  const picked = u.cardOfSelected([card({ folioKey: 11 })], 10, [null, card()], pages);
  assert.equal(picked.balance, 200000);
  assert.equal(u.cardOfSelected([card()], 10, [], pages).balance, 500000);
  assert.equal(u.cardOfSelected([card()], null, [], pages), null);
  const pinned = u.railCards([card({ folioKey: 11 })], picked);
  assert.deepEqual([pinned.cards.map((c) => c.folioKey), pinned.pinnedKey], [[10, 11], 10]);
  assert.equal(u.railCards([card()], card()).pinnedKey, null);
});

test('Hàng tab Trang: một bill vẫn có hàng tab; «+ Trang mới» đứng riêng', () => {
  const tab = (over) => ({ page: 1, kind: 'bill', count: 2, balance: 0, ...over });
  const one = u.billRowOf([tab(), tab({ page: 2, kind: 'new', count: 0 }), tab({ page: 100, kind: 'cancelled', count: 0 })], 1);
  assert.deepEqual([one.newTab.page, one.tabs.map((t) => t.page)], [2, [1, 100]]);
});

test('Hoàn tiền khoá kèm lý do khi bill đích không thừa; tự chuyển ghi từ Folio phòng ĐÃ CÂN thì để hộp kiểm trần', () => {
  const open = { enabled: true };
  assert.deepEqual(u.refundAction(open, 0, false, 10), { enabled: false, reasonKey: 'folio.pay.noCredit' });
  assert.equal(u.refundAction(open, -1, false, 10).enabled, true);
  assert.equal(u.refundAction(open, 0, true, 10).enabled, true);
  assert.equal(u.refundAction(open, 5, true, 10).enabled, false);
  assert.equal(u.refundAction(open, -5, true, 10).enabled, true);
  assert.equal(u.refundAction(open, 0, true, 0).enabled, false);
  const closed = { enabled: false, reasonKey: 'folio.lock.closed' };
  assert.deepEqual(u.refundAction(closed, 5, false, 10), closed);
});

test('Số dư viết bằng chữ không dấu âm · đường dẫn Folio · phím mũi tên trong hàng tab', () => {
  const t = (key) => key.split('.').pop();
  assert.match(u.balanceWords(500000, t), /^due 500\.000$/);
  assert.match(u.balanceWords(-200000, t), /^credit 200\.000$/);
  assert.equal(u.balanceWords(0, t), 'even');
  assert.deepEqual(u.folioSegments(card(), 10, t), ['room', 'folio']);
  assert.deepEqual(u.folioSegments(null, 0, t), ['main']);
  assert.equal(u.tabKeyTarget('ArrowDown', 2, 3, 'y'), 0);
  assert.equal(u.tabKeyTarget('ArrowLeft', 0, 3, 'x'), 2);
  assert.equal(u.tabKeyTarget('ArrowDown', 0, 3, 'x'), null);
  assert.equal(u.tabKeyTarget('End', 0, 3, 'x'), 2);
});

test('Màn chọn đơn: đang tìm CHỮ thì không gửi shortcut; ô chọn / khoảng ngày vẫn kết hợp với chip; ô chưa đủ ký tự không gửi', () => {
  const asked = { keyword: 'an', shortcut: '3,5', pageIndex: 1 };
  assert.deepEqual(u.pickerQuery(asked), { query: { keyword: 'an', pageIndex: 1 }, skipped: true });
  assert.equal(asked.shortcut, '3,5');
  assert.deepEqual(u.pickerQuery({ shortcut: '3' }), { query: { shortcut: '3' }, skipped: false });
  assert.deepEqual(u.pickerQuery({ keyword: 'an' }), { query: { keyword: 'an' }, skipped: false });
  for (const [key, value] of [['roomCode', '10'], ['bookingName', 'An'], ['ordererPhone', '9'], ['bookingReference', 'B']]) {
    assert.deepEqual(u.pickerQuery({ [key]: value, shortcut: '3' }), { query: { [key]: value }, skipped: true }, key);
  }
  const filtered = { status: '3', partnerId: '2', arrivalFrom: '2026-12-01', arrivalTo: '2026-12-09', shortcut: '5' };
  assert.deepEqual(u.pickerQuery(filtered), { query: filtered, skipped: false });
  const short = { keyword: ' a ', roomCode: '1', bookingName: 'x', ordererPhone: '  ', shortcut: '3' };
  assert.deepEqual(u.pickerQuery(short), { query: { shortcut: '3' }, skipped: false });
  assert.equal(short.roomCode, '1', 'chữ đang gõ vẫn nằm trong ô');
});

test('Hộp Thêm dịch vụ: phần nhập mới của một dịch vụ chưa tính là «đã nhập»; sửa giá / số lượng / giảm / ghi chú / chọn món thì tính', () => {
  const plain = { price: 50000, billType: 0, products: [] };
  const draft = u.freshPostDraft(plain);
  assert.deepEqual([draft.price, draft.quantity, draft.discountRate, draft.discountPrice, draft.note, draft.rows.length], [50000, 1, null, null, null, 0]);
  assert.equal(u.isPostDraftTouched(plain, draft), false);
  for (const change of [{ price: 60000 }, { quantity: 2 }, { discountRate: 5 }, { discountPrice: 1000 }, { note: ' ghi ' }]) assert.equal(u.isPostDraftTouched(plain, { ...draft, ...change }), true, JSON.stringify(change));
  assert.equal(u.isPostDraftTouched(plain, { ...draft, note: '   ' }), false);
  const bar = { price: 0, billType: 1, products: [{ productId: 1, name: 'Bia', price: 20000, stock: 4 }] };
  const items = u.freshPostDraft(bar);
  assert.equal(items.rows[0].stock, 4);
  assert.equal(u.isPostDraftTouched(bar, items), false);
  assert.equal(u.isPostDraftTouched(bar, { ...items, rows: [{ ...items.rows[0], quantity: 1 }] }), true);
  assert.equal(u.isPostDraftTouched(null, items), false);
});

test('Danh sách đơn: ô Phòng một dòng «… +n», mã đang tìm đứng đầu; ghép mã phòng / Folio còn nợ đúng dòng, không có phần ghép thì giữ nguyên phản hồi', () => {
  assert.deepEqual(u.briefRooms(['101', '102', '103'], 0), { text: '101, 102, 103', more: 0, unassigned: 0, full: '101, 102, 103' });
  assert.deepEqual(u.briefRooms(['101', '102', '103', '104'], 0), { text: '101, 102', more: 2, unassigned: 0, full: '101, 102, 103, 104' });
  assert.deepEqual(u.briefRooms(['101'], 2), { text: '101', more: 2, unassigned: 2, full: '101' }, 'phòng chưa gán số vẫn được đếm');
  assert.deepEqual(u.briefRooms(['101'], undefined), { text: '101', more: 0, unassigned: 0, full: '101' }, 'hai phòng-đơn cùng phòng 101: không báo chưa gán');
  assert.deepEqual(u.briefRooms(['101', '102', '103', 'A104'], 0, ' a1 ').text, 'A104, 101');
  assert.equal(u.briefRooms([], 2), null);
  assert.equal(u.briefRooms(undefined, undefined), null);
  assert.equal(u.noRoomLabelKey(3), 'folio.orderList.unassignedMore', 'đơn nhiều phòng, chưa gán cái nào: còn thấy số phòng');
  assert.equal(u.noRoomLabelKey(2), 'folio.orderList.unassignedMore');
  for (const one of [1, 0, undefined, null]) assert.equal(u.noRoomLabelKey(one), 'folio.card.noRoom', `một phòng / chưa biết (${one}) ⇒ «Chưa gán phòng»`);
  const res = { status: true, data: [{ id: 1 }, { id: 2 }], count: 2 };
  const out = u.withOrderSummaries(res, [{ reservationId: 2, roomCodes: ['205'], unassignedRooms: 1, hiddenOwingCount: 1, hiddenOwingAmount: 300000 }]);
  assert.deepEqual(out, { status: true, count: 2, data: [{ id: 1 }, { id: 2, roomCodes: ['205'], unassignedRooms: 1, hiddenOwingCount: 1, hiddenOwingAmount: 300000 }] });
  assert.equal(u.withOrderSummaries(res, []), res);
  assert.equal(u.withOrderSummaries(res, null), res);
  const failed = { status: false, data: null };
  assert.equal(u.withOrderSummaries(failed, [{ reservationId: 1, roomCodes: [], hiddenOwingCount: 0, hiddenOwingAmount: 0 }]), failed);
});

// ── v2.8 (dev 2026-12-10): nút theo LOẠI dịch vụ · hộp Thêm dịch vụ hai / ba cột ──────────────────────
const svcOf = (id, serviceTypeId, serviceTypeName) => ({ id, serviceTypeId, serviceTypeName });
const typeList = (n) => Array.from({ length: n }, (_, i) => ({ id: i + 1, name: `L${i + 1}`, count: 2 }));

test('v2.8 loại dịch vụ: gom theo thứ tự xuất hiện, đếm số dịch vụ; không dịch vụ ghi được ⇒ không loại ⇒ không nút', () => {
  const list = [svcOf(1, 7, 'Ăn uống'), svcOf(2, 3, 'Phụ phí'), svcOf(3, 7, 'Ăn uống'), svcOf(4, 7, 'Ăn uống')];
  assert.deepEqual(u.serviceTypesOf(list), [{ id: 7, name: 'Ăn uống', count: 3 }, { id: 3, name: 'Phụ phí', count: 1 }]);
  assert.deepEqual(u.serviceTypesOf([]), [], 'loại không có dịch vụ ghi được thì không có mặt trong danh sách');
  assert.deepEqual(u.splitTypeButtons(u.serviceTypesOf([])), { buttons: [], more: [] });
});

test('v2.8 nút loại: ≤ 5 loại ⇒ tất cả là nút; nhiều hơn ⇒ 4 nút + «Khác (n)» (menu không bao giờ chỉ một mục)', () => {
  assert.equal(u.FOLIO_TYPE_BUTTONS_MAX, 5);
  for (const n of [1, 4, 5]) {
    const split = u.splitTypeButtons(typeList(n));
    assert.deepEqual([split.buttons.length, split.more.length], [n, 0], `${n} loại: không có «Khác»`);
  }
  const six = u.splitTypeButtons(typeList(6));
  assert.deepEqual([six.buttons.map((t) => t.id), six.more.map((t) => t.id)], [[1, 2, 3, 4], [5, 6]], '6 loại: 4 nút + menu 2 mục');
  const nine = u.splitTypeButtons(typeList(9));
  assert.deepEqual([nine.buttons.length, nine.more.length], [4, 5]);
  assert.deepEqual([...nine.buttons, ...nine.more].map((t) => t.id), typeList(9).map((t) => t.id), 'không rơi / không lặp loại nào');
});

test('v2.8 kiểu hộp theo loại: mở từ nút loại ⇒ hai cột (dialog-xl) KỂ CẢ loại một dịch vụ · không loại / loại không còn dịch vụ ⇒ ba cột (dialog-2xl)', () => {
  const types = [{ id: 7, name: 'A', count: 3 }, { id: 3, name: 'B', count: 1 }];
  assert.deepEqual([u.postBoxModeOf(types, 3), u.postBoxModeOf(types, 7), u.postBoxModeOf(types, 9), u.postBoxModeOf(types, undefined), u.postBoxModeOf(types, null)], ['double', 'double', 'triple', 'triple', 'triple']);
  assert.deepEqual(['double', 'triple'].map((mode) => u.postBoxPanelOf(mode)), ['dialog-xl', 'dialog-2xl']);
  assert.deepEqual(u.lockedTypeOf(types, 7), types[0]);
  assert.deepEqual([u.lockedTypeOf(types, 9), u.lockedTypeOf(types, undefined), u.lockedTypeOf([{ id: 1, name: 'x', count: 0 }], 1)], [null, null, null]);
});

test('v2.8 tự chọn dịch vụ: chỉ khi loại có ĐÚNG MỘT dịch vụ ghi được', () => {
  const list = [svcOf(1, 7, 'Ăn uống'), svcOf(2, 3, 'Phụ phí'), svcOf(3, 7, 'Ăn uống')];
  assert.equal(u.singleServiceOfType(list, 3)?.id, 2);
  assert.equal(u.singleServiceOfType(list, 7), null, 'hai dịch vụ ⇒ người ghi chọn');
  assert.equal(u.singleServiceOfType(list, 9), null);
  assert.equal(u.singleServiceOfType(list, undefined), null);
  assert.equal(u.singleServiceOfType(list, null), null);
});

test('dải đầu: «Tiền dịch vụ» gồm tiền phòng, phí huỷ, đền bù và dịch vụ còn lại — không tách tiền phòng (dev 2026-12-11)', () => {
  // đơn BK-2026-00006: tiền phòng 1.200.000 + dịch vụ 100.000 ⇒ 1.300.000, đúng số «Tổng tiền dịch vụ» của đơn đặt phòng
  assert.equal(u.orderCharges({ totalRoom: 1_200_000, totalCancelFee: 0, totalCompensation: 0, totalService: 100_000 }), 1_300_000);
  assert.equal(u.orderCharges({ totalRoom: 500_000, totalCancelFee: 200_000, totalCompensation: 50_000, totalService: -30_000 }), 720_000, 'giảm giá âm giữ dấu');
  const html = readFileSync(join(DIR, 'main', 'folio-main.component.html'), 'utf8');
  assert.deepEqual([...html.matchAll(/data-band="(\w+)"/g)].map((m) => m[1]), ['orderer', 'service', 'paid', 'balance'], 'bốn ô: không «Tiền phòng», «Phí huỷ», «Đền bù»');
  assert.match(html, /\{\{ money\(chargeTotal\) \}\}/);
});

test('tách tiền phòng khỏi nút loại: loại chứa ROOM_DAY / ROOM_HOUR không có nút riêng, dịch vụ ghi tay của nó tách riêng (mục của «Ghi khác ▾»)', () => {
  const list = [svcOf(1, 11, 'Tiền phòng'), svcOf(2, 13, 'Ăn uống')];
  const elsewhere = [{ serviceTypeId: 11, bindingCode: 'ROOM_DAY' }, { serviceTypeId: 12, bindingCode: 'CANCEL_FEE' }];
  const out = u.splitRoomType(list, elsewhere, u.serviceTypesOf(list));
  assert.deepEqual([out.types.map((t) => t.id), out.manual.map((s) => s.id)], [[13], [1]]);
  assert.deepEqual(u.splitRoomType(list, [], u.serviceTypesOf(list)).types.map((t) => t.id), [11, 13], 'chưa gán dịch vụ tiền phòng ⇒ giữ mọi nút loại');
});

test('chân bảng «Tiền DV (n dòng)» chỉ cộng dòng DỊCH VỤ; ô «Phí» / «Thuế» chỉ có phần trăm, dòng thanh toán hiện dấu trống (dev 2026-12-25)', () => {
  // Folio 503 lúc dev chụp: 350.000 + 1.500.000 dịch vụ, đã thu 1.850.000 ⇒ bill cân. Cộng lẫn thì «Tổng» ra 0 đứng cạnh 137.037 thuế.
  const rows = [
    tx({ id: 19, nature: 0, total: 350_000, totalDiscount: 0, totalTax: 25_926, totalService: 0, taxRate: 8, serviceRate: 0 }),
    tx({ id: 28, nature: 1, total: -1_850_000, totalDiscount: 0, totalTax: 0, totalService: 0, taxRate: 0, serviceRate: 0 }),
    tx({ id: 24, nature: 0, total: 1_500_000, totalDiscount: 100_000, totalTax: 111_111, totalService: 0, taxRate: 8, serviceRate: 5 }),
  ];
  assert.deepEqual(u.txServiceFooter(rows), { count: 2, discount: 100_000, total: 1_850_000 }, 'không cộng dòng thanh toán: tổng là tiền dịch vụ, không phải số dư 0');
  assert.deepEqual(Object.keys(u.txServiceFooter(rows)).sort(), ['count', 'discount', 'total'], 'không còn tổng tiền thuế / phí');
  assert.deepEqual(u.txServiceFooter([rows[1]]), { count: 0, discount: 0, total: 0 }, 'chỉ có dòng thanh toán ⇒ 0 dòng dịch vụ');
  assert.deepEqual(u.txServiceFooter([]), { count: 0, discount: 0, total: 0 });
  // giảm giá toàn đơn là dòng dịch vụ mang số âm ⇒ có trong «Tiền DV» (cùng cách tính với dải đầu Folio)
  assert.deepEqual(u.txServiceFooter([rows[0], tx({ id: 30, nature: 0, total: -50_000, totalDiscount: 0, isDiscountTrans: true })]), { count: 2, discount: 0, total: 300_000 });
  assert.equal(u.isServiceTx(rows[0]), true);
  assert.equal(u.isServiceTx(rows[1]), false);
  assert.equal(u.txRate(rows[2], rows[2].serviceRate), 5);
  assert.equal(u.txRate(rows[2], rows[2].taxRate), 8);
  assert.equal(u.txRate(rows[0], rows[0].serviceRate), 0, 'dịch vụ không có phí ⇒ 0 (hiện «0%»), không phải ô trống');
  assert.equal(u.txRate(rows[1], rows[1].taxRate), null, 'dòng thanh toán ⇒ ô trống');
  assert.equal(u.txRate(rows[0], undefined), null);
  assert.equal(u.txRate(rows[0], Number.NaN), null);
  assert.equal(u.txRateText(rows[2], 8.5), '8,5%');
  assert.equal(u.txRateText(rows[2], rows[2].taxRate), '8%');
  assert.equal(u.txRateText(rows[0], rows[0].serviceRate), '0%', 'tỷ lệ 0 hiện «0%», không phải dấu trống');
  assert.equal(u.txRateText(rows[1], rows[1].taxRate), null, 'dòng thanh toán ⇒ null (bảng hiện dấu trống «—»)');
  assert.equal(u.txRateText(rows[0], undefined), null);
  // folioRate còn được tab «Giao dịch» của đơn đặt phòng dùng lại (Reservation #170): thiếu số ⇒ «—», không «NaN%» / «undefined%»
  assert.deepEqual([u.folioRate(8), u.folioRate(8.5), u.folioRate(0), u.folioRate(undefined), u.folioRate(null), u.folioRate(Number.NaN)], ['8%', '8,5%', '0%', '—', '—', '—']);
  // cặp huỷ (giao dịch gốc + giao dịch đảo dấu, cùng là dòng dịch vụ): đếm cả hai, tổng ròng 0
  assert.deepEqual(u.txServiceFooter([tx({ id: 40, nature: 0, total: 130_000, totalDiscount: 0, page: 100, isCancelled: true }), tx({ id: 41, nature: 0, total: -130_000, totalDiscount: 0, page: 100, isCancelled: true })]), { count: 2, discount: 0, total: 0 });
});
