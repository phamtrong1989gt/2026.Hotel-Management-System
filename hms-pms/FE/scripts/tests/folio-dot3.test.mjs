// =============================================================================
// folio-dot3.test.mjs — canh HÀM THUẦN của module Folio ĐỢT 3 (src/app/features/main/folio/folio.dot3.util.ts, #31, A-136):
//   (1) tập chọn tiền phòng (M17): chỉ dòng chọn được, đảo chọn, «chọn tất cả theo bộ lọc», tổng tạm tính + số lô, trần lô phạm vi đơn, thân lệnh (đủ trường, thứ tự phòng-đơn);
//   (2) kết quả lô (M19 / M7): đếm, Thử lại / Tiếp tục, dòng «Cần xác nhận lại» = lô mới với số tiền MỚI; mã lô ≤ 48 không «#»;
//   (3) M7: xác nhận chỉ khi đã xem trước ĐÚNG bảng đang nhập và không còn dòng Chặn; (4) F-08-08: dòng từ giao dịch đã chọn, dòng cân gợi ý, xác nhận khi mọi bill về 0 + có lý do;
//   (5) M5 «Lưu và thêm mới» GIỮ dịch vụ / phòng / Folio / trang (BR-M08-047). Biên hai phía (lessons #29) để đột biến làm test ĐỎ.
//   Giới hạn nói thẳng: KHÔNG dựng component / gọi BE. Đột biến trên BẢN SAO: đặt `FOLIO_FE_DIR`.
//   Chạy: `node --test scripts/tests/folio-dot3.test.mjs`.
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { join } from 'node:path';
import { APP, loadTs } from './_ts-loader.mjs';

const DIR = process.env.FOLIO_FE_DIR || join(APP, 'features', 'main', 'folio');
let d;
const cleanups = [];

before(async () => {
  const loaded = await loadTs(join(DIR, 'folio.dot3.util.ts'));
  d = loaded.mod;
  if (loaded.cleanup) cleanups.push(loaded.cleanup);
});
after(() => { for (const c of cleanups) c(); });

const row = (id, over = {}) => ({ reservationRoomId: id, reservationId: 1, bookingReference: 'BK-' + id, roomCode: 'P' + id, rentalType: 0, inTime: '2026-11-21T14:00:00', isNET: false, totalTax: 0, totalService: 0, total: 1000 * id, priceBasis: null, selectable: true, ...over });

// ── (1) Tập chọn ──
test('Chỉ dòng selectable có số tiền mới chọn được; dòng trùng / chỉ xem / lỗi bị bỏ qua', () => {
  assert.equal(d.canPickRoomCharge(row(1)), true);
  assert.equal(d.canPickRoomCharge(row(1, { selectable: false })), false);
  assert.equal(d.canPickRoomCharge(row(1, { total: null })), false);
  assert.equal(d.canPickRoomCharge(null), false);
  let picks = d.togglePick(new Map(), row(2, { selectable: false, rowCode: 'TRUNG' }));
  assert.equal(picks.size, 0);
  picks = d.togglePick(picks, row(3));
  assert.equal(picks.size, 1);
  const again = d.togglePick(picks, row(3));
  assert.equal(again.size, 0, 'bấm lần hai = bỏ chọn');
  assert.equal(picks.size, 1, 'không sửa map cũ');
});

test('«Chọn tất cả theo bộ lọc» thay tập chọn bằng TẬP CHỌN máy chủ (bỏ dòng không chọn được)', () => {
  const picks = d.picksFromSelection([row(1), row(2, { selectable: false }), row(3)]);
  assert.deepEqual([...picks.keys()], [1, 3]);
});

test('Tóm tắt: số dòng, tổng tạm tính, số lô CF-10 (biên chia hết / dư một)', () => {
  const picks = d.picksFromSelection([row(1), row(2), row(3)]);
  assert.deepEqual(d.pickSummary(picks, 3), { count: 3, total: 6000, batches: 1 });
  assert.deepEqual(d.pickSummary(picks, 2), { count: 3, total: 6000, batches: 2 });
  assert.equal(d.pickSummary(new Map(), 100).batches, 0);
});

test('Trần lô: phạm vi đơn vượt CF-10 ⇒ chặn; bằng CF-10 thì được; phạm vi khách sạn chỉ chặn trên 1000', () => {
  assert.equal(d.pickOverLimit(100, 100, true), false);
  assert.equal(d.pickOverLimit(101, 100, true), true);
  assert.equal(d.pickOverLimit(101, 100, false), false);
  assert.equal(d.pickOverLimit(1000, 100, false), false);
  assert.equal(d.pickOverLimit(1001, 100, false), true);
});

test('Thân lệnh Commit: dòng theo phòng-đơn tăng dần, mang số tiền + cơ sở giá đang hiện, đủ trường; giờ ra chỉ khi MỘT dòng', () => {
  let picks = d.togglePick(new Map(), row(9, { priceBasis: 'Hour' }));
  picks = d.togglePick(picks, row(4));
  const lines = d.pickLines(picks);
  assert.deepEqual(lines, [{ reservationRoomId: 4, expectedTotal: 4000, expectedPriceBasis: null }, { reservationRoomId: 9, expectedTotal: 9000, expectedPriceBasis: 'Hour' }]);
  const p = d.buildRoomChargePayload('ROOM_DAY', lines, 1, '  ', '2026-11-21', 5, '2026-11-21T10:00:00', null, 'req-1');
  assert.deepEqual(Object.keys(p).sort(), ['bindingCode', 'checkoutTime', 'expectedDate', 'lines', 'note', 'page', 'requestId', 'reservationId', 'retryOfRequestId'].sort());
  assert.equal(p.note, null, 'ghi chú rỗng ⇒ null');
  assert.equal(p.checkoutTime, null, 'nhiều dòng ⇒ không gửi giờ ra');
  const one = d.buildRoomChargePayload('ROOM_HOUR', [lines[0]], 1, 'x', '2026-11-21', null, '2026-11-21T10:00:00', 'root-1', 'req-2');
  assert.equal(one.checkoutTime, '2026-11-21T10:00:00');
  assert.equal(one.retryOfRequestId, 'root-1');
});

test('Mã lô: ≤ 48 ký tự, không «#», không rỗng', () => {
  assert.equal(d.batchRequestIdOk('a'.repeat(48)), true);
  assert.equal(d.batchRequestIdOk('a'.repeat(49)), false);
  assert.equal(d.batchRequestIdOk('ab#1'), false);
  assert.equal(d.batchRequestIdOk(''), false);
  assert.equal(d.batchRequestIdOk(crypto.randomUUID()), true, 'mã RequestIntent (UUID 36) hợp lệ');
});

// ── (2) Kết quả lô ──
const result = (rows, over = {}) => ({ isDuplicate: false, resultCode: 'OK', batchRequestId: 'root', status: 3, batchCount: 1, rows, countProcessed: 0, countSkipped: 0, countError: 0, countNotProcessed: 0, total: 0, ...over });
const r = (result, code, total = 100, id = 1) => ({ batchNo: 1, itemNo: id, inputIndex: id - 1, reservationRoomId: id, result, resultCode: code, total });

test('Bảng kết quả: đếm, Thử lại khi còn Lỗi / Chưa xử lý, «Cần xác nhận lại» mang số tiền MỚI', () => {
  const v = d.batchView(result([r(1, 'OK'), r(2, 'CAN_XAC_NHAN_LAI', 555, 2), r(2, 'TRUNG', 1, 3), r(3, 'ERR-BUSY', 1, 4)]));
  assert.deepEqual([v.processed, v.skipped, v.errors, v.notProcessed], [1, 2, 1, 0]);
  assert.equal(v.canRetry, true);
  assert.deepEqual(v.reconfirm, [{ reservationRoomId: 2, expectedTotal: 555, expectedPriceBasis: null }], 'chỉ dòng CAN_XAC_NHAN_LAI, không lấy dòng TRUNG');
  const clean = d.batchView(result([r(1, 'OK')], { status: 2 }));
  assert.equal(clean.canRetry, false, 'không còn dòng lỗi ⇒ không Thử lại');
});

test('ERR-DAY: lô dừng ⇒ Tiếp tục được; lô đang chạy ⇒ không Thử lại; thiếu mã lô ⇒ không Thử lại', () => {
  const stopped = d.batchView(result([r(0, 'ERR-DAY'), r(0, 'ERR-DAY', 1, 2)], { status: 4, resultCode: 'ERR-DAY' }));
  assert.equal(stopped.dayStopped, true);
  assert.equal(stopped.notProcessed, 2);
  assert.equal(stopped.canRetry, true);
  assert.equal(d.batchView(result([r(3, 'ERR-BUSY')], { status: 1 })).canRetry, false);
  assert.equal(d.batchView(result([r(3, 'ERR-BUSY')], { batchRequestId: null })).canRetry, false);
  assert.equal(d.batchView(null).canRetry, false);
});

test('Tô màu dòng kết quả', () => {
  assert.deepEqual([0, 1, 2, 3].map(d.batchRowTone), ['info', 'success', 'warn', 'error']);
});

// ── (3) M7 ──
test('M7: thân lệnh xem trước không mang mã chống lặp; ghi mang mã + mã lô gốc khi Thử lại; dòng dùng phòng-đơn', () => {
  const rows = [{ reservationRoomId: 7, serviceId: 3, productId: null, quantity: 2, page: null }];
  const pv = d.buildServiceByRoomPayload(rows, 1, 1, '2026-11-21', true, 'x', 'root');
  assert.equal(pv.requestId, null);
  assert.equal(pv.retryOfRequestId, null);
  assert.deepEqual(pv.lines[0], { roomId: null, reservationRoomId: 7, serviceId: 3, productId: null, quantity: 2, page: null });
  const w = d.buildServiceByRoomPayload(rows, 1, 1, '2026-11-21', false, 'req', 'root');
  assert.equal(w.requestId, 'req');
  assert.equal(w.retryOfRequestId, 'root');
});

test('M7: «Xác nhận và ghi» chỉ khi xem trước ĐÚNG bảng đang nhập, ≥ 1 dòng và KHÔNG còn dòng Chặn', () => {
  const rows = [{ reservationRoomId: 7, serviceId: 3, productId: null, quantity: 2, page: null }];
  const sig = d.rowsSignature(rows, 1);
  const ok = result([r(1, 'HOP_LE')]);
  assert.equal(d.serviceByRoomCanConfirm(ok, sig, sig), true);
  assert.equal(d.serviceByRoomCanConfirm(ok, sig, d.rowsSignature([{ ...rows[0], quantity: 3 }], 1)), false, 'đổi số lượng sau xem trước ⇒ phải xem trước lại');
  assert.equal(d.serviceByRoomCanConfirm(ok, sig, d.rowsSignature(rows, 2)), false, 'đổi trang ⇒ phải xem trước lại');
  assert.equal(d.serviceByRoomCanConfirm(result([r(1, 'HOP_LE'), r(3, 'PHONG_KHONG_CON_CHECKIN', 0, 2)]), sig, sig), false);
  assert.equal(d.serviceByRoomCanConfirm(result([]), sig, sig), false);
  assert.equal(d.serviceByRoomCanConfirm(null, sig, sig), false);
  assert.deepEqual(d.newServiceByRoomRow(), { reservationRoomId: null, serviceId: null, productId: null, quantity: 1, page: null });
});

// ── (4) F-08-08 ──
const tx = (id, over = {}) => ({ id, nature: 0, page: 1, isCancelled: false, referentType: null, postMode: 0, ...over });

test('F-08-08: doanh thu ⇒ dòng điều chỉnh theo số tiền; thanh toán ⇒ đảo dấu; bỏ dòng đã huỷ / trang 100 / dòng điều chỉnh / PostMode 1', () => {
  const lines = d.adjustLinesFromRows([tx(1), tx(2, { nature: 1 }), tx(3, { isCancelled: true }), tx(4, { page: 100 }), tx(5, { referentType: 2 }), tx(6, { postMode: 1 }), tx(7, { referentType: 3 })], 2);
  assert.deepEqual(lines.map((l) => [l.rootId, l.kind, l.mode]), [[1, 'edit', 'amount'], [2, 'reverse', null], [7, 'edit', 'amount']]);
  assert.equal(lines[1].hasRealCash, true, 'mặc định «Có» tiền mặt thật (R-08-08-14)');
  assert.ok(lines.every((l) => l.page === 2));
});

test('F-08-08: dòng cân gợi ý theo dấu S; S = 0 không có dòng cân', () => {
  const preview = { bills: [{ page: 1, sum: -30000, suggestedKind: 2 }, { page: 2, sum: 5000, suggestedKind: 0 }, { page: 3, sum: 0, suggestedKind: null }] };
  assert.deepEqual(d.suggestBalances(preview, { 0: 11, 2: 22, 3: null }), [
    { page: 1, kind: 2, serviceId: 22, amount: 30000, paymentRef: null },
    { page: 2, kind: 0, serviceId: 11, amount: 5000, paymentRef: null },
  ]);
  assert.deepEqual(d.suggestBalances(null, {}), []);
});

test('F-08-08: xác nhận chỉ khi thoả điều kiện, có dòng, MỌI bill về đúng 0, xem trước khớp nội dung, có lý do', () => {
  const sig = d.adjustSignature(1, [], []);
  const good = { eligible: true, lines: [{}], bills: [{ balanceAfter: 0 }, { balanceAfter: 0 }] };
  assert.equal(d.adjustCanConfirm(good, sig, sig, 'Khách phản ánh'), true);
  assert.equal(d.adjustCanConfirm({ ...good, bills: [{ balanceAfter: 0 }, { balanceAfter: 1 }] }, sig, sig, 'x'), false, 'một bill khác 0 ⇒ khoá');
  assert.equal(d.adjustCanConfirm({ ...good, bills: [{ balanceAfter: -1 }] }, sig, sig, 'x'), false);
  assert.equal(d.adjustCanConfirm(good, sig, sig, '   '), false, 'lý do trống ⇒ khoá');
  assert.equal(d.adjustCanConfirm(good, sig, d.adjustSignature(2, [], []), 'x'), false, 'đổi bill sau xem trước ⇒ khoá');
  assert.equal(d.adjustCanConfirm({ ...good, eligible: false }, sig, sig, 'x'), false);
  assert.equal(d.adjustCanConfirm({ ...good, lines: [] }, sig, sig, 'x'), false);
  const payload = d.buildAdjustPayload(5, 1, [], [], '  lý do ', '2026-11-21', true, 'req');
  assert.equal(payload.requestId, null, 'xem trước không mang mã');
  assert.equal(payload.reason, 'lý do');
  assert.equal(d.buildAdjustPayload(5, 1, [], [], null, '2026-11-21', false, 'req').requestId, 'req');
});

// ── (5) M5 «Lưu và thêm mới» ──
test('M5 «Lưu và thêm mới» GIỮ dịch vụ / phòng / Folio / trang, đặt lại số lượng 1, giá niêm yết, chiết khấu / ghi chú / lý do trống (BR-M08-047)', () => {
  const v = d.resetForNextValues({ serviceId: 9, useReservationRoomId: 7, folioReservationRoomId: 0, page: 3 }, { price: 25000 });
  assert.deepEqual(v, { serviceId: 9, useReservationRoomId: 7, folioReservationRoomId: 0, page: 3, quantity: 1, price: 25000, discountRate: null, discountPrice: null, note: null });
  assert.equal(d.resetForNextValues({ serviceId: null, useReservationRoomId: null, folioReservationRoomId: null, page: null }, null).price, null);
});
