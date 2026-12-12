// =============================================================================
// folio-dot2.test.mjs — canh HÀM THUẦN của module Folio ĐỢT 2 (src/app/features/main/folio/folio.dot2.util.ts, #31, A-111):
//   (1) dọn nợ đợt 1: khoá mục xoá thông tin khách theo số bill có thông tin khách, dòng vướng GATE-07, số lượng CÒN LẠI; (2) chuyển trang / Folio (M15, M16): kế hoạch kèm dòng điều chỉnh, dòng điều chỉnh lẻ,
//   trần 200, trang đích, thân lệnh; (3) phiếu thanh toán (M20): trang, nút In, chỉ mở hộp in khi đã ghi nhận lần in; (4) điều kiện trả phòng (M24); (5) thanh toán thay khách bỏ đi (M11);
//   (6) thanh toán các bill còn số dư (M12): bill, dấu, trần 200, thân lệnh; (8) RequestId của lệnh mới (lessons #22).
//   Mọi nhánh tiền / cộng dồn / biên có kiểm biên hai phía (lessons #29) để đột biến (đổi > thành >=, bỏ một nhánh) làm test ĐỎ.
//   Giới hạn nói thẳng: KHÔNG dựng component / gọi BE / xem trình duyệt. Đột biến thử trên BẢN SAO: đặt `FOLIO_FE_DIR` (thư mục module).
//   Chạy: `node --test scripts/tests/folio-dot2.test.mjs`.
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import { APP, ROOT, loadTs } from './_ts-loader.mjs';

const DIR = process.env.FOLIO_FE_DIR || join(APP, 'features', 'main', 'folio');
// Helper tiền THẬT của lõi (kho tách: ../../0.Core) làm stub cho import '@core/utils/money.util' của folio.util.ts (vòng 4 R4-4 — folioMoney).
const STUBS = { '@core/utils/money.util': readFileSync(join(ROOT, '..', '..', '..', '0.Core', 'src', 'Core', 'FE', 'platform', 'core', 'utils', 'money.util.ts'), 'utf8') };
let d;
let u;
let m;
let intentMod;
const cleanups = [];

before(async () => {
  const dot2 = await loadTs(join(DIR, 'folio.dot2.util.ts'), { stubs: STUBS });
  const util = await loadTs(join(DIR, 'folio.util.ts'), { stubs: STUBS });
  const model = await loadTs(join(DIR, 'folio.model.ts'));
  const intent = await loadTs(join(APP, 'features', 'shared', 'request-intent.util.ts'));
  d = dot2.mod;
  u = util.mod;
  m = model.mod;
  intentMod = intent.mod;
  cleanups.push(dot2.cleanup, util.cleanup, model.cleanup, intent.cleanup);
});

after(() => cleanups.forEach((fn) => fn()));

const tx = (over = {}) => ({
  id: 1, reservationId: 9, serviceId: 5, serviceName: 'Minibar', serviceTypeId: 1, serviceTypeName: 'F&B', nature: 0, isCash: false, isDiscountTrans: false, billType: 0, page: 1,
  price: 10000, quantity: 2, total: 20000, totalDiscount: 0, sourceShiftClosed: false, dateSystem: '2026-12-01', hasRealCash: true, createdDate: '2026-12-01', createdUser: 1, isCancelled: false, canSelect: true,
  folioReservationRoomId: 101, referentId: null, referentType: null, postMode: null, ...over,
});
const adj = (id, rootId, over = {}) => tx({ id, referentId: rootId, referentType: 2, total: -5000, ...over });
const bill = (over = {}) => ({ folioReservationRoomId: 101, folioName: 'FOLIO 101', page: 1, revenueTotal: 0, paymentTotal: 0, balance: 100, count: 1, hasInfo: false, isFolioClosed: false, hasDeposit: false, ...over });

// ── (1) dọn nợ đợt 1 ───────────────────────────────────────────────────────
test('Mục «Xoá thông tin khách của đơn»: khoá khi đơn KHÔNG có bill nào có thông tin khách; thiếu quyền / Folio đóng vẫn nêu lý do của chính nó', () => {
  const open = { isClosed: false };
  assert.deepEqual(d.clearInfoAction(open, true, 0), { enabled: false, reasonKey: 'folio.lock.noInfo' });
  assert.deepEqual(d.clearInfoAction(open, true, null), { enabled: false, reasonKey: 'folio.lock.noInfo' });
  assert.deepEqual(d.clearInfoAction(open, true, undefined), { enabled: false, reasonKey: 'folio.lock.noInfo' });
  assert.deepEqual(d.clearInfoAction(open, true, 1), { enabled: true, reasonKey: null });
  assert.equal(d.clearInfoAction(open, false, 3).reasonKey, 'folio.lock.noRole');
  assert.equal(d.clearInfoAction({ isClosed: true }, true, 3).reasonKey, 'folio.lock.closed');
  assert.equal(d.clearInfoAction(null, true, 3).reasonKey, 'folio.lock.noFolio');
});

test('Dòng vướng GATE-07: tô đỏ ĐÚNG các mã máy chủ trả (blockedIds), không dòng khác', () => {
  assert.equal(d.isBlockedRow([4, 7], 7), true);
  assert.equal(d.isBlockedRow([4, 7], 5), false);
  assert.equal(d.isBlockedRow([], 4), false);
  assert.equal(d.isBlockedRow(null, 4), false);
  assert.equal(d.isBlockedRow(undefined, 4), false);
});

test('Số lượng CÒN LẠI: thắng số lượng của dòng (kể cả 0), thiếu ⇒ số lượng của dòng, âm ⇒ 0; dòng sản phẩm trả quá số còn lại của CHÍNH nó bị bắt', () => {
  assert.equal(d.adjustMaxQuantity(1.5, 3), 1.5);
  assert.equal(d.adjustMaxQuantity(0, 3), 0);
  assert.equal(d.adjustMaxQuantity(null, 3), 3);
  assert.equal(d.adjustMaxQuantity(undefined, 3), 3);
  assert.equal(d.adjustMaxQuantity(-1, 3), 0);
  assert.equal(d.productsOverRemaining([{ quantity: 1, remaining: 1 }, { quantity: 2, remaining: 2 }]), false);   // bằng còn lại: được
  assert.equal(d.productsOverRemaining([{ quantity: 1, remaining: 1 }, { quantity: 2.001, remaining: 2 }]), true);   // vượt MỘT sản phẩm là đủ
  assert.equal(d.productsOverRemaining([{ quantity: null, remaining: 0 }]), false);
  assert.equal(d.productsOverRemaining([{ quantity: 0.001, remaining: 0 }]), true);
});

// ── (2) chuyển trang / Folio ───────────────────────────────────────────────
test('Kế hoạch chuyển: chọn gốc ⇒ tự kèm dòng điều chỉnh HIỆU LỰC của nó (không kèm dòng đã huỷ / ở trang HỦY / điều chỉnh sau đóng ngày / của gốc khác); cộng tổng có dấu', () => {
  const root = tx({ id: 10, total: 20000 });
  const other = tx({ id: 11, total: 99 });
  const shown = [
    root, other, adj(12, 10), adj(13, 10, { total: -1000 }),
    adj(14, 10, { isCancelled: true }), adj(15, 10, { page: 100 }), adj(16, 10, { postMode: 1 }), adj(17, 11),
  ];
  const plan = d.movePlan([root], shown);
  assert.deepEqual(plan.ids, [10, 12, 13]);
  assert.equal(plan.attached, 2);
  assert.equal(plan.total, 20000 - 5000 - 1000);
  assert.deepEqual(plan.orphanIds, []);
  assert.equal(plan.sameBill, true);
  assert.equal(plan.folioKey, 101);
  assert.equal(plan.page, 1);
  // không chọn gốc ⇒ không kèm gì
  assert.deepEqual(d.movePlan([other], shown).ids, [11, 17]);
});

test('Kế hoạch chuyển: dòng điều chỉnh được chọn LẺ (không có gốc) bị báo; chọn cả gốc lẫn dòng điều chỉnh không bị đếm đôi; MAIN ⇒ khoá Folio 0', () => {
  const root = tx({ id: 10 });
  const shown = [root, adj(12, 10)];
  assert.deepEqual(d.movePlan([shown[1]], shown).orphanIds, [12]);
  const both = d.movePlan([root, shown[1]], shown);
  assert.deepEqual(both.ids, [10, 12]);
  assert.equal(both.attached, 0);
  assert.deepEqual(both.orphanIds, []);
  const main = d.movePlan([tx({ id: 3, folioReservationRoomId: null, page: 2 })], []);
  assert.equal(main.folioKey, 0);
  assert.equal(main.page, 2);
  const none = d.movePlan([], []);
  assert.deepEqual(none.ids, []);
  assert.equal(none.folioKey, null);
  assert.equal(none.page, null);
});

test('Kế hoạch chuyển: khác bill nguồn (Folio HOẶC trang) ⇒ sameBill sai; trần 200 tính CẢ dòng chọn kèm (200 được, 201 không)', () => {
  assert.equal(d.movePlan([tx({ id: 1 }), tx({ id: 2, page: 2 })], []).sameBill, false);
  assert.equal(d.movePlan([tx({ id: 1 }), tx({ id: 2, folioReservationRoomId: 102 })], []).sameBill, false);
  assert.equal(d.movePlan([tx({ id: 1, folioReservationRoomId: null }), tx({ id: 2, folioReservationRoomId: null })], []).sameBill, true);
  const rows = (n) => Array.from({ length: n }, (_, i) => tx({ id: i + 1 }));
  assert.equal(d.movePlan(rows(200), []).tooMany, false);
  assert.equal(d.movePlan(rows(201), []).tooMany, true);
  // 199 gốc + 1 gốc có hai dòng điều chỉnh kèm = 202 ⇒ vượt dù người dùng chỉ chọn 200
  const chosen = rows(200);
  const shown = [...chosen, adj(900, 1), adj(901, 1)];
  const plan = d.movePlan(chosen, shown);
  assert.equal(plan.ids.length, 202);
  assert.equal(plan.tooMany, true);
});

test('Mục menu chuyển: cần quyền · Folio mở sổ · có chọn; khoá khi vượt 200, khác bill, còn dòng điều chỉnh lẻ', () => {
  const ok = { ids: [1], tooMany: false, sameBill: true, orphanIds: [] };
  const open = { isClosed: false };
  assert.deepEqual(d.moveAction(open, ok, true), { enabled: true, reasonKey: null });
  assert.equal(d.moveAction(open, ok, false).reasonKey, 'folio.lock.noRole');
  assert.equal(d.moveAction({ isClosed: true }, ok, true).reasonKey, 'folio.lock.closed');
  assert.equal(d.moveAction(open, { ...ok, ids: [] }, true).reasonKey, 'folio.lock.noSelection');
  assert.equal(d.moveAction(open, { ...ok, tooMany: true }, true).reasonKey, 'folio.lock.tooMany');
  assert.equal(d.moveAction(open, { ...ok, sameBill: false }, true).reasonKey, 'folio.lock.sameBill');
  assert.equal(d.moveAction(open, { ...ok, orphanIds: [4] }, true).reasonKey, 'folio.lock.orphan');
});

test('Folio đích: trừ Folio nguồn và Folio đã đóng sổ; MAIN (0) chọn được khi nguồn là phòng-đơn và ngược lại', () => {
  const rooms = [{ folioKey: 0, code: 'MAIN', balance: 0, isClosed: false }, { folioKey: 101, code: '101', balance: 0, isClosed: false }, { folioKey: 102, code: '102', balance: 0, isClosed: true }, { folioKey: 103, code: '103', balance: 0, isClosed: false }];
  assert.deepEqual(d.moveFolioChoices(rooms, 101).map((r) => r.folioKey), [0, 103]);
  assert.deepEqual(d.moveFolioChoices(rooms, 0).map((r) => r.folioKey), [101, 103]);
  assert.deepEqual(d.moveFolioChoices(rooms, null).map((r) => r.folioKey), [101, 103]);   // thiếu nguồn ⇒ coi là MAIN
});

test('Trang đích: 1..CF-08, KHÔNG 100; chuyển TRANG không trùng trang nguồn, chuyển Folio được trùng (biên hai phía)', () => {
  assert.equal(d.movePageIssue('page', null, 1, 6), 'required');
  assert.equal(d.movePageIssue('page', 0, 1, 6), 'range');
  assert.equal(d.movePageIssue('page', 1.5, 1, 6), 'range');
  assert.equal(d.movePageIssue('page', 2, 1, 6), null);
  assert.equal(d.movePageIssue('page', 6, 1, 6), null);
  assert.equal(d.movePageIssue('page', 7, 1, 6), 'range');
  assert.equal(d.movePageIssue('page', 100, 1, 100), 'range');   // trang HỦY không bao giờ là đích, kể cả khi CF-08 = 100
  assert.equal(d.movePageIssue('page', 1, 1, 6), 'same');
  assert.equal(d.movePageIssue('folio', 1, 1, 6), null);
});

test('Thân lệnh chuyển: LUÔN đủ trường; chuyển TRANG không gửi Folio đích; chuyển Folio gửi cả hai; kèm Folio / trang nguồn lúc mở', () => {
  const plan = { ids: [10, 12], folioKey: 101, page: 1 };
  const page = d.buildMovePayload('page', plan, { targetPage: 3, targetFolioKey: 102, note: '  chia bill  ' }, 9, '2026-12-01', 'rid');
  assert.deepEqual(Object.keys(page).sort(), ['expectedDate', 'expectedFolioKey', 'expectedPage', 'mode', 'note', 'requestId', 'reservationId', 'targetFolioKey', 'targetPage', 'transactionIds'].sort());
  assert.equal(page.targetFolioKey, null);
  assert.equal(page.targetPage, 3);
  assert.equal(page.note, 'chia bill');
  assert.equal(page.expectedFolioKey, 101);
  assert.equal(page.expectedPage, 1);
  assert.deepEqual(page.transactionIds, [10, 12]);
  const folio = d.buildMovePayload('folio', plan, { targetPage: 1, targetFolioKey: 0, note: '' }, 9, 'd', 'rid');
  assert.equal(folio.targetFolioKey, 0);   // MAIN = 0 vẫn được gửi
  assert.equal(folio.note, null);
  assert.equal(d.buildMovePayload('folio', plan, { targetPage: null, targetFolioKey: null }, 9, null, '').targetFolioKey, null);
  // danh sách gửi đi là BẢN SAO (đổi kế hoạch sau không đổi lệnh đã dựng)
  plan.ids.push(99);
  assert.deepEqual(page.transactionIds, [10, 12]);
});

// ── (3) phiếu thanh toán ───────────────────────────────────────────────────
test('Trang của phiếu: «Tất cả trang» (-1 / 0 / không phải số) ⇒ null; trang cụ thể giữ nguyên', () => {
  assert.equal(d.RECEIPT_ALL_PAGES, -1);
  assert.equal(d.receiptPageParam(-1), null);
  assert.equal(d.receiptPageParam(0), null);
  assert.equal(d.receiptPageParam(null), null);
  assert.equal(d.receiptPageParam('3'), null);
  assert.equal(d.receiptPageParam(3), 3);
  assert.deepEqual(d.buildReceiptParams(9, null, -1), { reservationId: 9, folioKey: null, page: null });
  assert.deepEqual(d.buildReceiptParams(9, 101, -1), { reservationId: 9, folioKey: 101, page: null });
  assert.deepEqual(d.buildReceiptParams(9, 101, 2), { reservationId: 9, folioKey: 101, page: 2 });
  assert.deepEqual(d.buildReceiptParams(9, 0, 2), { reservationId: 9, folioKey: 0, page: 2 });   // MAIN (0) là Folio hợp lệ
  assert.deepEqual(d.buildReceiptParams(9, null, 2), { reservationId: 9, folioKey: null, page: null });   // chưa chọn Folio ⇒ không gửi trang
});

test('Nút «In phiếu»: cần quyền · đã chọn Folio · phiếu có giao dịch · không đang bận', () => {
  const body = { isEmpty: false };
  assert.deepEqual(d.receiptPrintAction(body, true, false, true), { enabled: true, reasonKey: null });
  assert.equal(d.receiptPrintAction(body, true, false, false).reasonKey, 'folio.lock.noRole');
  assert.equal(d.receiptPrintAction(body, false, false, true).reasonKey, 'folio.receipt.chooseFolio');
  assert.equal(d.receiptPrintAction(null, true, false, true).reasonKey, 'folio.receipt.empty');
  assert.equal(d.receiptPrintAction({ isEmpty: true }, true, false, true).reasonKey, 'folio.receipt.empty');
  assert.equal(d.receiptPrintAction(body, true, true, true).reasonKey, 'folio.receipt.busy');
});

test('Hộp in của trình duyệt CHỈ mở khi lần in ĐÃ được ghi nhận (R-08-07-14): thiếu một trong hai ⇒ không mở', () => {
  assert.equal(d.mayOpenPrint(true, true), true);
  assert.equal(d.mayOpenPrint(true, false), false);
  assert.equal(d.mayOpenPrint(true, null), false);
  assert.equal(d.mayOpenPrint(true, undefined), false);
  assert.equal(d.mayOpenPrint(false, true), false);
  assert.deepEqual(d.buildReceiptPrintPayload(9, 101, -1), { reservationId: 9, folioKey: 101, page: null });
  assert.deepEqual(d.buildReceiptPrintPayload(9, 0, 2), { reservationId: 9, folioKey: 0, page: 2 });
});

test('Thông tin khách trên phiếu: chỉ dòng CÓ chữ, đúng thứ tự sáu ô; không có dòng nào ⇒ khối ẩn', () => {
  assert.deepEqual(d.receiptInfoLines(null), []);
  assert.deepEqual(d.receiptInfoLines({ receiverName: '  ', receiverAddress: null }), []);
  assert.deepEqual(d.receiptInfoLines({ receiverName: 'A', receiverTaxCode: '0301', note: 'n' }).map((l) => l.key), ['receiverName', 'receiverTaxCode', 'note']);
  assert.equal(d.receiptInfoLines({ receiverName: '  Công ty ABC ' })[0].value, 'Công ty ABC');
});

// ── (4) điều kiện trả phòng ────────────────────────────────────────────────
test('Khối «Điều kiện trả phòng»: chỉ Folio phòng-đơn Booked (1) / Checkin (3), không MAIN, có quyền', () => {
  for (const [status, shown] of [[0, false], [1, true], [2, false], [3, true], [4, false]]) assert.equal(d.conditionVisible({ folioKey: 101, roomStatus: status }, true), shown, `trạng thái ${status}`);
  assert.equal(d.conditionVisible({ folioKey: 0, roomStatus: 3 }, true), false);
  assert.equal(d.conditionVisible({ folioKey: 101, roomStatus: 3 }, false), false);
  assert.equal(d.conditionVisible({ folioKey: 101, roomStatus: null }, true), false);
  assert.equal(d.conditionVisible({ folioKey: 101 }, true), false);
  assert.equal(d.conditionVisible(null, true), false);
  assert.deepEqual([...m.FOLIO_CHECKOUT_STATUSES], [1, 3]);
});

test('Pill tổng: có vướng Chặn ⇒ block (dù có cả Cảnh báo); chỉ Cảnh báo ⇒ warn; không vướng ⇒ ok; mức lạ ⇒ chặn (an toàn)', () => {
  assert.equal(d.conditionPill({ hasBlock: true, issues: [{}, {}] }), 'block');
  assert.equal(d.conditionPill({ hasBlock: false, issues: [{ level: 'Warn' }] }), 'warn');
  assert.equal(d.conditionPill({ hasBlock: false, issues: [] }), 'ok');
  assert.equal(d.issueLevel('Warn'), 'warn');
  assert.equal(d.issueLevel('warn'), 'warn');
  assert.equal(d.issueLevel('Block'), 'block');
  assert.equal(d.issueLevel('???'), 'block');
  assert.equal(d.issueLevel(null), 'block');
  assert.equal(d.billHint(1), 'owed');
  assert.equal(d.billHint(-1), 'surplus');
  assert.equal(d.billHint(0), null);
});

// ── (5) thanh toán thay khách bỏ đi ────────────────────────────────────────
test('M11: chỉ bill số dư DƯƠNG, Folio chưa đóng, không trang HỦY; bill điền sẵn = bill đang xem nếu còn nợ', () => {
  const bills = [bill({ page: 1, balance: 0 }), bill({ page: 2, balance: 50 }), bill({ page: 3, balance: -20 }), bill({ folioReservationRoomId: 102, page: 1, balance: 10, isFolioClosed: true }), bill({ page: 100, balance: 5 }), bill({ folioReservationRoomId: null, page: 1, balance: 70 })];
  assert.deepEqual(d.debtBills(bills).map((b) => [b.folioReservationRoomId, b.page]), [[101, 2], [null, 1]]);
  assert.deepEqual(d.defaultDebtBill(bills, 101, 2), bills[1]);
  assert.deepEqual(d.defaultDebtBill(bills, 0, 1), bills[5]);       // MAIN = 0 khớp bill có Folio null
  assert.deepEqual(d.defaultDebtBill(bills, 101, 3), bills[1]);     // bill đang xem không còn nợ ⇒ bill còn nợ đầu tiên
  assert.equal(d.defaultDebtBill([bill({ balance: 0 })], 101, 1), null);
});

test('M11: số tiền bằng số còn nợ được, hơn 1 đồng thì vượt trần; bill không còn nợ ⇒ noDebt (biên hai phía)', () => {
  assert.equal(d.onBehalfIssue(100, 100), null);
  assert.equal(d.onBehalfIssue(100, 101), 'cap');
  assert.equal(d.onBehalfIssue(100, 1), null);
  assert.equal(d.onBehalfIssue(100, null), null);
  assert.equal(d.onBehalfIssue(0, 1), 'noDebt');
  assert.equal(d.onBehalfIssue(-5, null), 'noDebt');
});

test('Thân lệnh M11: LUÔN đủ trường; lý do cắt khoảng trắng; MAIN (0) ⇒ null', () => {
  const p = d.buildOnBehalfPayload({ serviceId: 3, folioReservationRoomId: 0, page: 1, amount: 500, paymentRef: ' ', reason: '  khách bỏ đi  ' }, 9, false, '2026-12-01', 'rid');
  assert.deepEqual(Object.keys(p).sort(), ['amount', 'confirmDuplicateRef', 'expectedDate', 'folioReservationRoomId', 'page', 'payFor', 'payForRoomId', 'paymentRef', 'reason', 'requestId', 'reservationId', 'serviceId'].sort());
  assert.equal(p.folioReservationRoomId, null);
  assert.equal(p.paymentRef, null);
  assert.equal(p.reason, 'khách bỏ đi');
  assert.equal(p.confirmDuplicateRef, false);
  assert.equal(d.buildOnBehalfPayload({ reason: 'x' }, 9, true, null, '').confirmDuplicateRef, true);
});

// ── (6) thanh toán các bill còn số dư ──────────────────────────────────────
test('M12: bỏ bill số dư 0 / Folio đóng / trang HỦY / bill lặp; dư dương ⇒ Payment, dư âm ⇒ Refund, số tiền = |số dư|; tổng thu và tổng hoàn', () => {
  const bills = [
    bill({ page: 1, balance: 100 }), bill({ page: 2, balance: 0 }), bill({ page: 3, balance: -30 }), bill({ page: 1, balance: 100 }),
    bill({ folioReservationRoomId: 102, page: 1, balance: 9, isFolioClosed: true }), bill({ page: 100, balance: 7 }), bill({ folioReservationRoomId: null, page: 1, balance: 50 }),
  ];
  const plan = d.payAllPlan(bills);
  assert.deepEqual(plan.rows.map((r) => [r.folioReservationRoomId, r.page, r.kind, r.amount]), [[101, 1, 'payment', 100], [101, 3, 'refund', 30], [null, 1, 'payment', 50]]);
  assert.equal(plan.collect, 150);
  assert.equal(plan.refund, 30);
  assert.equal(plan.hasPayment, true);
  assert.equal(plan.hasRefund, true);
  assert.equal(plan.hidden, 0);
  assert.equal(d.payAllPlan([bill({ balance: 10 })]).hasRefund, false);
  assert.equal(d.payAllPlan([bill({ balance: -10 })]).hasPayment, false);
});

test('M12: trần 200 bill — 200 hiện đủ, 201 cắt còn 200 và báo «Còn 1 bill chưa hiện»; tổng máy chủ báo lớn hơn số đã đọc cũng tính vào phần chưa hiện', () => {
  const many = (n) => Array.from({ length: n }, (_, i) => bill({ folioReservationRoomId: 1000 + i, page: 1, balance: 1 }));
  const at200 = d.payAllPlan(many(200));
  assert.equal(at200.rows.length, 200);
  assert.equal(at200.hidden, 0);
  const at201 = d.payAllPlan(many(201));
  assert.equal(at201.rows.length, 200);
  assert.equal(at201.hidden, 1);
  assert.equal(at201.collect, 200);   // tổng thu chỉ tính bill ĐANG HIỆN
  assert.equal(d.payAllPlan(many(200), 230).hidden, 30);
  assert.equal(d.payAllPlan(many(5), 3).hidden, 0);   // tổng báo nhỏ hơn số đọc được không làm âm
  assert.equal(m.FOLIO_MAX_BILLS, 200);
  assert.equal(d.PAY_ALL_PAGE_SIZE, 100);
});

test('Thân lệnh M12: LUÔN đủ trường; dịch vụ của loại bill KHÔNG có mặt không gửi; mỗi bill mang số dư kỳ vọng; mã tham chiếu cắt khoảng trắng', () => {
  const plan = d.payAllPlan([bill({ page: 1, balance: 100 }), bill({ page: 3, balance: -30 })]);
  const p = d.buildPayAllPayload({ paymentServiceId: 4, refundServiceId: 8, paymentRef: ' CK1 ' }, 9, plan, false, '2026-12-01', 'rid');
  assert.deepEqual(Object.keys(p).sort(), ['confirmDuplicateRef', 'expectedBillBalances', 'expectedDate', 'paymentRef', 'paymentServiceId', 'refundServiceId', 'requestId', 'reservationId'].sort());
  assert.deepEqual(p.expectedBillBalances, [{ folioReservationRoomId: 101, page: 1, balance: 100 }, { folioReservationRoomId: 101, page: 3, balance: -30 }]);
  assert.equal(p.paymentRef, 'CK1');
  const onlyPay = d.buildPayAllPayload({ paymentServiceId: 4, refundServiceId: 8 }, 9, d.payAllPlan([bill({ balance: 10 })]), false, 'd', '');
  assert.equal(onlyPay.paymentServiceId, 4);
  assert.equal(onlyPay.refundServiceId, null);   // ô Refund ẩn ⇒ không gửi dù còn giá trị cũ
  const onlyRefund = d.buildPayAllPayload({ paymentServiceId: 4, refundServiceId: 8 }, 9, d.payAllPlan([bill({ balance: -10 })]), true, 'd', '');
  assert.equal(onlyRefund.paymentServiceId, null);
  assert.equal(onlyRefund.refundServiceId, 8);
  assert.equal(onlyRefund.confirmDuplicateRef, true);
});

test('Liên kết «Thanh toán chung các bill còn số dư» ở hộp THANH TOÁN: chỉ từ hai bill còn số dư', () => {
  assert.equal(d.payAllLinkVisible([bill({ page: 1, balance: 5 })]), false);
  assert.equal(d.payAllLinkVisible([bill({ page: 1, balance: 5 }), bill({ page: 2, balance: -5 })]), true);
  assert.equal(d.payAllLinkVisible([bill({ page: 1, balance: 5 }), bill({ page: 2, balance: 0 })]), false);
});

// ── (8) RequestId của lệnh mới (lessons #22) ───────────────────────────────
function fakeStorage() {
  const map = new Map();
  return { getItem: (k) => map.get(k) ?? null, setItem: (k, v) => map.set(k, v), removeItem: (k) => map.delete(k) };
}
function counter() { let n = 0; return () => `id-${++n}`; }
const plan2 = (ids) => ({ ids, folioKey: 101, page: 1 });
const moveFp = (ids, targetPage, date = 'd1') => u.fingerprintOf(d.buildMovePayload('page', plan2(ids), { targetPage }, 9, date, ''));

test('RequestId của lệnh chuyển: bấm lại sau khi MẤT phản hồi dùng đúng mã cũ kể cả khi ngày hệ thống đổi; sau OK là ý định MỚI; đổi tập giao dịch ở hộp đang mở KHÔNG sinh mã mới nhưng dấu khác', () => {
  const intent = new intentMod.RequestIntent(fakeStorage(), 'k', new Map(), counter());
  const first = intent.next(moveFp([1, 2], 3, '2026-12-01'));
  const again = intent.next(moveFp([1, 2], 3, '2026-12-02'));
  assert.equal(again.requestId, first.requestId);
  assert.equal(again.ownRepeat, true);
  const edited = intent.next(moveFp([1, 2, 3], 3));
  assert.equal(edited.requestId, first.requestId);   // không ghi hai lệnh
  assert.equal(edited.sameContent, false);           // ERR-DUP không phải «đúng nội dung này»
  assert.notEqual(moveFp([1, 2], 3), moveFp([1, 2], 4));
  assert.notEqual(moveFp([1, 2], 3), moveFp([1, 2, 3], 3));
  intent.settle(first.requestId);
  assert.notEqual(intent.next(moveFp([1, 2], 3)).requestId, first.requestId);
});

test('Dấu nội dung của lệnh M12: đổi số dư kỳ vọng của MỘT bill ⇒ dấu khác (lệnh khác nội dung); cùng nội dung ⇒ cùng dấu; dấu không chứa chữ nhập tay (mã tham chiếu / lý do)', () => {
  const rows = (b) => d.payAllPlan([bill({ page: 1, balance: b }), bill({ page: 2, balance: -10 })]);
  const fp = (b, ref = 'CK') => u.fingerprintOf(d.buildPayAllPayload({ paymentServiceId: 4, refundServiceId: 8, paymentRef: ref }, 9, rows(b), false, 'd', ''));
  assert.equal(fp(100), fp(100));
  assert.notEqual(fp(100), fp(101));
  assert.match(fp(100, 'BI-MAT-123'), /^fp:[0-9a-f]{14}$/);
  assert.equal(fp(100, 'BI-MAT-123').includes('BI-MAT'), false);
  const onBehalf = u.fingerprintOf(d.buildOnBehalfPayload({ serviceId: 3, page: 1, amount: 5, reason: 'Khách Nguyen bỏ đi' }, 9, false, 'd', ''));
  assert.equal(onBehalf.includes('Nguyen'), false);
});

test('H9 (ui-design v2.3, 2026-12-06): nhãn nút mở khối điều kiện = tiêu đề khối — Đã đặt ⇒ «Điều kiện huỷ phòng», Đang ở (và mặc định) ⇒ «Điều kiện trả phòng»', () => {
  assert.equal(d.conditionTitleKey(1), 'folio.condition.titleCancel');
  assert.equal(d.conditionTitleKey(3), 'folio.condition.title');
  assert.equal(d.conditionTitleKey(null), 'folio.condition.title');
  assert.equal(d.conditionTitleKey(undefined), 'folio.condition.title');
});

test('m3 (vòng 2, 2026-12-06): câu «chỉ để tham khảo» theo LOẠI kiểm — huỷ phòng (Đã đặt / GATE-04) có câu riêng, không nhắc Check-out; cổng thắng trạng thái', () => {
  assert.equal(d.conditionReferenceKey(1), 'folio.condition.referenceCancel');
  assert.equal(d.conditionReferenceKey(3), 'folio.condition.reference');
  assert.equal(d.conditionReferenceKey(null, 'GATE-04'), 'folio.condition.referenceCancel');
  assert.equal(d.conditionReferenceKey(1, 'GATE-05'), 'folio.condition.reference');
  assert.equal(d.conditionTitleKey(3, 'GATE-04'), 'folio.condition.titleCancel');
  assert.equal(d.conditionIsCancel(undefined, null), false);
});

test('r3-3 (vòng 3, 2026-12-06): câu «không có vướng» theo LOẠI kiểm — huỷ phòng ⇒ «có thể huỷ phòng ngay bây giờ», trả phòng ⇒ «có thể Check-out»; cổng thắng trạng thái', () => {
  assert.equal(d.conditionNoIssueKey(1), 'folio.condition.noIssueCancel');
  assert.equal(d.conditionNoIssueKey(3), 'folio.condition.noIssue');
  assert.equal(d.conditionNoIssueKey(null), 'folio.condition.noIssue');
  assert.equal(d.conditionNoIssueKey(undefined, 'GATE-04'), 'folio.condition.noIssueCancel');
  assert.equal(d.conditionNoIssueKey(1, 'GATE-05'), 'folio.condition.noIssue');
});
