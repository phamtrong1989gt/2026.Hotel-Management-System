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
import { join } from 'node:path';
import { APP, loadTs } from './_ts-loader.mjs';

const DIR = process.env.FOLIO_FE_DIR || join(APP, 'features', 'main', 'folio');
let u;
let m;
let intentMod;
const cleanups = [];

before(async () => {
  const util = await loadTs(join(DIR, 'folio.util.ts'));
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

test('Kiểu điều chỉnh theo dòng chọn (D5): BillType 0 một dòng = Số lượng + %, Số tiền; BillType 1 = Sản phẩm; nhiều dòng = %, Số tiền; lẫn loại / không phải doanh thu = rỗng', () => {
  assert.deepEqual(u.adjustModesFor([tx()]), ['quantity', 'percent', 'amount']);
  assert.deepEqual(u.adjustModesFor([tx({ billType: 1 })]), ['products']);
  assert.deepEqual(u.adjustModesFor([tx({ id: 1 }), tx({ id: 2 })]), ['percent', 'amount']);
  assert.deepEqual(u.adjustModesFor([tx({ id: 1 }), tx({ id: 2, billType: 1 })]), []);
  assert.deepEqual(u.adjustModesFor([tx({ nature: 1 })]), []);
  assert.deepEqual(u.adjustModesFor([tx({ isCancelled: true })]), []);
  assert.deepEqual(u.adjustModesFor([]), []);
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
  { folioReservationRoomId: null, folioName: 'MAIN', page: 1, revenueTotal: 0, paymentTotal: 0, balance: -300, count: 1, hasInfo: false },
  { folioReservationRoomId: 101, folioName: '101', page: 1, revenueTotal: 0, paymentTotal: 0, balance: 1250000, count: 2, hasInfo: false },
];

test('Số dư bill: MAIN = null; bill chưa có giao dịch = 0', () => {
  assert.equal(u.billBalance(bills, 101, 1), 1250000);
  assert.equal(u.billBalance(bills, null, 1), -300);
  assert.equal(u.billBalance(bills, 101, 2), 0);
  assert.equal(u.roomIdOf(0), null);
  assert.equal(u.roomIdOf(101), 101);
  assert.equal(u.roomIdOf(null), null);
  assert.equal(u.folioRoomIdOf(0), null);
  assert.equal(u.folioRoomIdOf(101), 101);
});

test('Trần theo bill: hoàn tiền không vượt số thừa; công nợ không vượt số nợ; thanh toán · đặt cọc không trần (R-08-03-13, 16)', () => {
  const K = m.FOLIO_PAYMENT_KIND;
  assert.equal(u.signedAmount(K.Refund, 100), 100);
  assert.equal(u.signedAmount(K.Payment, 100), -100);
  assert.equal(u.paymentCapIssue(K.Refund, -150, 150), null);
  assert.equal(u.paymentCapIssue(K.Refund, -150, 151), 'refundCap');
  assert.equal(u.paymentCapIssue(K.Refund, 0, 1), 'refundCap');
  assert.equal(u.paymentCapIssue(K.Receivable, 500, 500), null);
  assert.equal(u.paymentCapIssue(K.Receivable, 500, 501), 'receivableCap');
  assert.equal(u.paymentCapIssue(K.Payment, 0, 999999), null);
  assert.equal(u.paymentCapIssue(K.Deposit, -10, 5), null);
});

test('«Tính số dư về 0»: thanh toán / công nợ lấy số dư dương, hoàn tiền lấy số thừa; sai chiều ⇒ không điền', () => {
  const K = m.FOLIO_PAYMENT_KIND;
  assert.equal(u.zeroBalanceAmount(K.Payment, 1250000), 1250000);
  assert.equal(u.zeroBalanceAmount(K.Payment, -5), null);
  assert.equal(u.zeroBalanceAmount(K.Refund, -150), 150);
  assert.equal(u.zeroBalanceAmount(K.Refund, 150), null);
  assert.equal(u.zeroBalanceAmount(K.Receivable, 0), null);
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
  service: ['reservationId', 'serviceId', 'useReservationRoomId', 'folioReservationRoomId', 'page', 'quantity', 'price', 'priceReason', 'discountRate', 'discountPrice', 'note', 'products', 'expectedDate', 'requestId'],
  payment: ['reservationId', 'kind', 'serviceId', 'folioReservationRoomId', 'page', 'amount', 'paymentRef', 'note', 'confirmDuplicateRef', 'expectedDate', 'requestId'],
  compensation: ['reservationId', 'useReservationRoomId', 'folioReservationRoomId', 'page', 'amount', 'reason', 'expectedDate', 'requestId'],
  discount: ['reservationId', 'serviceId', 'useReservationRoomId', 'folioReservationRoomId', 'page', 'isPercent', 'amount', 'percent', 'reason', 'expectedDate', 'requestId'],
  adjust: ['reservationId', 'transactionIds', 'mode', 'quantity', 'percent', 'amount', 'products', 'reason', 'expectedDate', 'requestId'],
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
  assert.deepEqual(keysOf(u.buildAdjustPayload({}, 9, [1], [], null, '')), [...KEYS.adjust].sort());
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

test('Điều chỉnh: chỉ giá trị của KIỂU đang chọn được gửi; kiểu Sản phẩm gửi các dòng > 0 (lessons #20)', () => {
  const lines = [{ productId: 1, quantity: 2, price: 5 }, { productId: 2, quantity: 0, price: 7 }, { productId: 3, quantity: null, price: 7 }];
  const q = u.buildAdjustPayload({ mode: 'quantity', quantity: 1, percent: 10, amount: 500, reason: ' lý do ' }, 9, [4], lines, 'd', 'r');
  assert.deepEqual([q.quantity, q.percent, q.amount, q.products, q.reason], [1, null, null, null, 'lý do']);
  const pr = u.buildAdjustPayload({ mode: 'products', quantity: 1, percent: 10, amount: 500 }, 9, [4], lines, 'd', 'r');
  assert.deepEqual(pr.products, [{ productId: 1, quantity: 2, price: 5 }]);
  assert.deepEqual([pr.quantity, pr.percent, pr.amount], [null, null, null]);
  assert.equal(u.buildAdjustPayload({ mode: 'bogus' }, 9, [4], [], 'd', 'r').mode, null);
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
  const p = u.buildAdjustPayload({ mode: 'products' }, 9, [4], [{ productId: 1, quantity: 1, price: 5 }, { productId: 1, quantity: 1, price: 5 }], 'd', 'r');
  assert.deepEqual(p.products, [{ productId: 1, quantity: 2, price: 5 }]);
  assert.deepEqual(u.mergeItemsByProduct([{ productId: 1, productName: 'A', quantity: 2, price: 5 }, { productId: 1, productName: 'A', quantity: 1.5, price: 5 }, { productId: 2, productName: 'B', quantity: 1, price: 3 }]),
    [{ productId: 1, name: 'A', original: 3.5, price: 5 }, { productId: 2, name: 'B', original: 1, price: 3 }]);
});

test('Mã chặn AMOUNT_ZERO có câu giải thích riêng; mã khác dùng thông điệp máy chủ', () => {
  assert.equal(m.FOLIO_CODES.AmountZero, 'AMOUNT_ZERO');
  assert.equal(u.blockedMessageKey('AMOUNT_ZERO'), 'folio.code.AMOUNT_ZERO');
  assert.equal(u.blockedMessageKey('ADJUST_EXCEEDS'), null);
  assert.equal(u.outcomeKind(false, 'AMOUNT_ZERO', ''), 'blocked');
});

test('Dịch vụ theo sản phẩm: bỏ số lượng / giá, gửi bảng sản phẩm; lý do sửa giá chỉ khi giá khác niêm yết', () => {
  const svc = { id: 1, billType: 1, price: 100 };
  const p = u.buildPostServicePayload({ quantity: 5, price: 100, serviceId: 1 }, 9, svc, [{ productId: 1, quantity: 3, price: null }, { productId: 2, quantity: 0, price: null }], 'd', 'r');
  assert.deepEqual([p.quantity, p.price], [null, null]);
  assert.deepEqual(p.products, [{ productId: 1, quantity: 3, price: null }]);
  const plain = { id: 2, billType: 0, price: 100 };
  const same = u.buildPostServicePayload({ quantity: 1, price: 100, priceReason: 'x' }, 9, plain, [], 'd', 'r');
  assert.equal(same.priceReason, null);
  assert.equal(same.products, null);
  const changed = u.buildPostServicePayload({ quantity: 1, price: 90, priceReason: ' giảm ' }, 9, plain, [], 'd', 'r');
  assert.equal(changed.priceReason, 'giảm');
  assert.equal(u.priceReasonRequired(plain, 90), true);
  assert.equal(u.priceReasonRequired(plain, 100), false);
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
