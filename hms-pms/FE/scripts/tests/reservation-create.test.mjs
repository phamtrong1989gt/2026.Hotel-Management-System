// =============================================================================
// reservation-create.test.mjs — canh HÀNH VI các hàm thuần của hộp «Tạo đơn đặt phòng» thiết kế lại (2026-12-03, decisions #73; src/app/features/main/reservation/reservation.create.util.ts):
//   (1) kiểu thuê: «Theo giờ» khoá khi khách sạn chưa gán Tiền phòng theo giờ; số giờ ⇒ giờ trả (qua nửa đêm / cuối tháng); số đêm; tham số tải lại tồn / giá;
//   (2) bảng loại phòng: giữ số lượng theo RoomTypeId khi tải lại, loại đang chọn mà biến mất vẫn giữ; người mặc định = số phòng × sức chứa (sửa tay thì giữ);
//       trần số phòng (CF-10 / CF-16), bộ tăng / giảm, vượt giới hạn đặt vượt; giá hiển thị (một giá / «từ x» / thiếu giá / theo giờ); tổng ước tính (giá tay);
//   (3) gộp bảng ⇒ dòng lệnh K01: bỏ dòng 0, chia người theo phòng (dư ⇒ hai dòng, tổng người giữ nguyên), giá tay chỉ khi mở; «chọn ít nhất một phòng», giá tay cần lý do
//       (đi qua firstCreateError THẬT); (4) phần chứa ô lỗi (Thanh toán ⇒ «Thông tin thêm» tự mở); điền người đặt từ khách có hồ sơ (ẩn danh không điền);
//   (5) NGUỒN KHÁCH quyết định sơ đồ giá (bổ sung dev 2026-12-03): chưa chọn ⇒ không tra giá, chọn đối tác ⇒ nhóm mặc định của đối tác, lệnh mang PartnerGroupId.
//   Giới hạn nói thẳng: KHÔNG dựng component / gọi BE. Đột biến thử trên BẢN SAO: đặt `RESERVATION_FE_DIR` (thư mục module).
//   Chạy: `node --test scripts/tests/reservation-create.test.mjs`.
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import { APP, loadTs } from './_ts-loader.mjs';

const DIR = process.env.RESERVATION_FE_DIR || join(APP, 'features', 'main', 'reservation');
const NOW = '2026-11-20T10:00';
let u;
let f;
const cleanups = [];

before(async () => {
  const create = await loadTs(join(DIR, 'reservation.create.util.ts'));
  const form = await loadTs(join(DIR, 'reservation.form.util.ts'));
  u = create.mod;
  f = form.mod;
  cleanups.push(create.cleanup, form.cleanup);
});
after(() => cleanups.forEach((c) => c?.()));

const row = (o = {}) => ({ roomTypeId: 5, count: 0, guests: 0, manualOpen: false, manualPrice: null, manualPriceReason: '', ...o });
const draft = (lines, o = {}) => ({
  partnerId: 1, paymentId: 2, rentalType: 0, ordererFullName: 'A', ordererPhone: '0901234567', ordererEmail: '', checkInTime: '2026-11-21T14:00', checkOutTime: '2026-11-23T12:00',
  isHold: false, holdUntil: null, lines, ...o,
});

test('Kiểu thuê: «Theo giờ» chỉ khi khách sạn đã gán Tiền phòng theo giờ; giá trị lạ ⇒ Theo ngày', () => {
  assert.equal(u.allowedRental(1, true), 1);
  assert.equal(u.allowedRental(1, false), 0, 'chưa gán ⇒ trả về Theo ngày (nút «Theo giờ» khoá)');
  assert.equal(u.allowedRental(0, false), 0);
  assert.equal(u.allowedRental('1', true), 0, 'chuỗi không phải giá trị enum');
  assert.equal(u.allowedRental(null, true), 0);
});

test('Số giờ ⇒ giờ trả: cộng theo lịch (qua nửa đêm, cuối tháng / năm); số giờ sai ⇒ không tính', () => {
  assert.equal(u.addHours('2026-12-03T14:00', 3), '2026-12-03T17:00');
  assert.equal(u.addHours('2026-12-03T22:30', 3), '2026-12-04T01:30', 'qua nửa đêm');
  assert.equal(u.addHours('2026-12-31T23:00', '2'), '2027-01-01T01:00', 'qua năm, số giờ dạng chuỗi');
  assert.equal(u.addHours('2026-12-03T14:00', 0), null);
  assert.equal(u.addHours('2026-12-03T14:00', 1.5), null);
  assert.equal(u.addHours('2026-12-03T14:00', ''), null);
  assert.equal(u.addHours('2026-12-03T14:00', 1000), null, 'trần kỹ thuật 999');
  assert.equal(u.addHours(null, 3), null);
  assert.equal(u.validHours(999), true);
  assert.deepEqual(u.effectiveStay(1, '2026-12-03T14:00', '2026-12-04T12:00', 3), { checkIn: '2026-12-03T14:00', checkOut: '2026-12-03T17:00' }, 'theo giờ bỏ ô Ngày giờ trả');
  assert.deepEqual(u.effectiveStay(0, '2026-12-03T14:00', '2026-12-04T12:00', 3), { checkIn: '2026-12-03T14:00', checkOut: '2026-12-04T12:00' }, 'theo ngày giữ ô Ngày giờ trả');
});

test('Độ dài lưu trú: số đêm theo phần ngày (thuê ngày), số giờ (thuê giờ)', () => {
  assert.deepEqual(u.stayLength(0, '2026-12-03T14:00', '2026-12-05T12:00', null), { unit: 'night', n: 2 });
  assert.deepEqual(u.stayLength(0, '2026-12-03T23:00', '2026-12-04T01:00', null), { unit: 'night', n: 1 }, 'qua nửa đêm = 1 đêm');
  assert.deepEqual(u.stayLength(1, '2026-12-03T14:00', null, 4), { unit: 'hour', n: 4 });
  assert.equal(u.stayLength(1, '2026-12-03T14:00', null, 0), null);
  assert.equal(u.stayLength(0, null, '2026-12-05T12:00', null), null);
});

test('Tham số tải lại: tồn theo ngày nhận / trả; giá theo NGUỒN KHÁCH (PartnerGroupId) — chưa chọn nguồn khách ⇒ KHÔNG tra giá; đảo ngày ⇒ không gọi', () => {
  assert.deepEqual(u.stockQuery(0, '2026-12-03T14:00', '2026-12-05T12:00', 7), {
    availability: { from: '2026-12-03T14:00', to: '2026-12-05T12:00' }, quote: { partnerGroupId: 7, rentalType: 0, from: '2026-12-03', to: '2026-12-05' },
  }, 'ĐỔI 2026-12-04 (#104): Tồn theo KHOẢNG THỜI GIAN ⇒ gửi ngày + giờ; báo giá theo ngày');
  assert.deepEqual(u.stockQuery(0, '2026-12-03T10:00', '2026-12-05T15:00', null).availability, { from: '2026-12-03T10:00', to: '2026-12-05T15:00' }, 'nhận sớm / trả muộn đổi Tồn');
  assert.deepEqual(u.stockQuery(1, '2026-12-03T14:00', '2026-12-03T17:00', 7).quote, { partnerGroupId: 7, rentalType: 1, from: '2026-12-03', to: '2026-12-03' }, 'thuê giờ cùng ngày');
  assert.equal(u.stockQuery(0, '2026-12-03T14:00', '2026-12-05T12:00', null).quote, null, 'chưa chọn nguồn khách ⇒ chỉ tồn');
  assert.equal(u.stockQuery(0, '2026-12-03T14:00', '2026-12-05T12:00', 0).quote, null);
  assert.equal(u.stockQuery(0, '2026-12-03T14:00', '2026-12-05T12:00', '7').quote, null, 'Id dạng chuỗi không hợp lệ');
  assert.equal(u.stockQuery(0, '2026-12-05T14:00', '2026-12-03T12:00', 7), null);
  assert.equal(u.stockQuery(0, '2026-12-05T14:00', null, 7), null);
});

test('Tải lại tồn GIỮ số lượng theo RoomTypeId: loại CÒN phòng trước, hết phòng xuống cuối (giữ thứ tự máy chủ trong mỗi nhóm); loại đang chọn mà biến mất vẫn giữ (stock null), loại 0 phòng biến mất thì bỏ', () => {
  const sorted = u.planStockRows([{ roomTypeId: 1, available: 0 }, { roomTypeId: 2, available: 3 }, { roomTypeId: 3, available: -1 }, { roomTypeId: 4, available: 1 }], [{ roomTypeId: 7, count: 1 }]);
  assert.deepEqual(sorted.map((p) => p.roomTypeId), [2, 4, 1, 3, 7], 'còn phòng (2, 4) → hết phòng (1, 3) → loại không còn trong tồn (7)');
  const stocks = [{ roomTypeId: 3, available: 2 }, { roomTypeId: 1, available: 0 }, { roomTypeId: 3, available: 9 }];
  const plan = u.planStockRows(stocks, [{ roomTypeId: 1, count: 2 }, { roomTypeId: 8, count: 1 }, { roomTypeId: 9, count: 0 }]);
  assert.deepEqual(plan.map((p) => [p.roomTypeId, p.stock?.available ?? null]), [[3, 2], [1, 0], [8, null]]);
  assert.deepEqual(u.planStockRows(null, []), []);
});

test('Người mặc định = số phòng × sức chứa; đã sửa tay ⇒ giữ; số phòng về 0 ⇒ 0 và bỏ cờ sửa tay', () => {
  assert.deepEqual(u.guestsAfterCount(3, 2, 0, false), { guests: 6, edited: false });
  assert.deepEqual(u.guestsAfterCount(4, 2, 5, true), { guests: 5, edited: true });
  assert.deepEqual(u.guestsAfterCount(0, 2, 5, true), { guests: 0, edited: false });
  assert.deepEqual(u.guestsAfterCount('', 2, 5, false), { guests: 0, edited: false });
  assert.deepEqual(u.guestsAfterCount(2, null, 0, false), { guests: 0, edited: false }, 'sức chứa trống ⇒ 0');
});

test('Trần số phòng (thuộc tính max của ô số — ↑/↓ dừng ở trần): CF-10 trừ các dòng khác; CF-16 (giới hạn đặt vượt) khi khách sạn đặt; vượt giới hạn đặt vượt', () => {
  // Dev chốt 2026-12-04 «phòng nào không đủ thì KHÔNG THỂ tạo đơn»: trần = còn trống THẬT ∧ CF-10 trừ dòng khác (bỏ đường đặt vượt CF-16 ở FE).
  assert.equal(u.rowRoomMax(5, 10, 3), 5, 'còn trống thật chặt hơn CF-10');
  assert.equal(u.rowRoomMax(5, 2, 1), 1, 'CF-10 chặt hơn');
  assert.equal(u.rowRoomMax(-1, 10, 0), 0, 'đã vượt sẵn ⇒ không đặt thêm');
  assert.equal(u.rowRoomMax(0, 10, 0), 0, 'hết phòng');
  assert.equal(u.rowRoomMax(null, 10, 4), 0, 'loại không còn trong tồn ⇒ không đặt được');
  assert.equal(u.rowRoomMax(3, 10, 12), 0, 'dòng khác đã quá CF-10');
  assert.equal(u.overbookLimitExceeded, undefined, 'không còn luật «vượt trong giới hạn CF-16»');
  assert.equal(u.rowMaxCount, undefined);
});

test('Ô Giá: chưa chọn nguồn khách · một giá · «từ x» khi đêm khác giá · thiếu giá · theo giờ · chưa báo giá; tooltip từng đêm', () => {
  const n = (date, price) => ({ date, price });
  assert.deepEqual(u.priceView(0, [n('2026-12-03', 500)], false, false), { kind: 'noGroup' }, 'chưa chọn nguồn khách ⇒ «Chọn nguồn khách để xem giá» (kể cả báo giá cũ còn trong dòng)');
  assert.deepEqual(u.priceView(1, [], true, false), { kind: 'noGroup' });
  assert.deepEqual(u.priceView(0, [n('2026-12-03', 500), n('2026-12-04', 500)], false, true), { kind: 'flat', price: 500 });
  assert.deepEqual(u.priceView(0, [n('2026-12-03', 700), n('2026-12-04', 500)], false, true), { kind: 'from', price: 500 });
  assert.deepEqual(u.priceView(0, [n('2026-12-03', 700), n('2026-12-04', null)], false, true), { kind: 'missing' });
  assert.deepEqual(u.priceView(0, [], true, true), { kind: 'missing' });
  assert.deepEqual(u.priceView(0, [], false, true), { kind: 'none' });
  assert.deepEqual(u.priceView(1, [], false, true), { kind: 'hour' });
  assert.deepEqual(u.priceView(1, [], true, true), { kind: 'missing' });
  assert.equal(u.nightsTip([n('2026-12-03T00:00:00', 700), n('2026-12-04', null)], (x) => `${x}đ`, 'thiếu'), '03/12/2026: 700đ · 04/12/2026: thiếu');
});

test('Tổng ước tính: Σ giá đêm × số phòng; giá tay = giá × số đêm × số phòng; thiếu giá / theo giờ ⇒ chưa tính; chân hộp cộng phòng / người', () => {
  const nights = [{ date: 'a', price: 500 }, { date: 'b', price: 700 }];
  assert.equal(u.rowEstimate(0, nights, 2, 2, { open: false, price: null }), 2400);
  assert.equal(u.rowEstimate(0, nights, 2, 2, { open: true, price: 300 }), 1200, 'giá tay thay bảng giá');
  assert.equal(u.rowEstimate(0, nights, 2, 2, { open: true, price: '' }), null, 'giá tay trống ⇒ chưa tính');
  assert.equal(u.rowEstimate(0, [{ date: 'a', price: null }], 1, 1, { open: false, price: null }), null);
  assert.equal(u.rowEstimate(1, [], 0, 1, { open: false, price: null }), null, 'theo giờ: máy chủ tính khi lưu');
  assert.equal(u.rowEstimate(0, [], 2, 0, { open: false, price: null }), 0, 'dòng không chọn không chặn tổng');
  assert.deepEqual(u.createSummary([{ count: 2, guests: 4, estimate: 2400 }, { count: 0, guests: 0, estimate: null }, { count: 1, guests: 'x', estimate: 100 }]), { rooms: 3, guests: 4, total: 2500 });
  assert.deepEqual(u.createSummary([{ count: 2, guests: 4, estimate: 2400 }, { count: 1, guests: 2, estimate: null }]), { rooms: 3, guests: 6, total: null });
});

test('Gộp bảng ⇒ dòng lệnh K01: bỏ dòng 0, người chia theo phòng (dư ⇒ hai dòng, tổng người giữ nguyên), giá tay chỉ khi mở', () => {
  assert.deepEqual(u.rowsToDraftLines([row({ count: 0 }), row({ roomTypeId: 6, count: '' })]), []);
  const even = u.rowsToDraftLines([row({ count: 2, guests: 4 })]);
  assert.deepEqual(even.map((l) => [l.roomTypeId, l.count, l.adults]), [[5, 2, 2]]);
  const odd = u.rowsToDraftLines([row({ count: 3, guests: 7 })]);
  assert.deepEqual(odd.map((l) => [l.count, l.adults]), [[1, 3], [2, 2]], '7 người / 3 phòng = 3 + 2 + 2');
  assert.equal(odd.reduce((s, l) => s + l.count * l.adults, 0), 7);
  const few = u.rowsToDraftLines([row({ count: 3, guests: 1 })]);
  assert.deepEqual(few.map((l) => [l.count, l.adults]), [[1, 1], [2, 0]]);
  const manual = u.rowsToDraftLines([row({ count: 1, guests: 2, manualOpen: true, manualPrice: 900, manualPriceReason: 'Khách quen' }), row({ roomTypeId: 6, count: 1, guests: 2, manualPrice: 1, manualPriceReason: 'x' })]);
  assert.deepEqual(manual.map((l) => [l.useManualPrice, l.manualPrice, l.manualPriceReason]), [[true, 900, 'Khách quen'], [false, null, null]]);
  assert.ok(manual.every((l) => l.checkInTime === null && l.checkOutTime === null), 'ngày theo đơn');
  assert.deepEqual(u.rowsToDraftLines([row({ count: -1, guests: 2 })]).map((l) => [l.count, l.adults]), [[-1, 2]], 'số phòng sai giữ nguyên để báo lỗi');
  assert.deepEqual(u.rowsToDraftLines([row({ count: 2, guests: -3 })]).map((l) => [l.count, l.adults]), [[2, -3]]);
});

test('Kiểm khi Lưu (qua firstCreateError THẬT): bảng không chọn phòng ⇒ «Chọn ít nhất một phòng»; giá tay cần lý do; người > 100 / phòng; giá tay theo giờ bị chặn', () => {
  const lines = (rows) => u.rowsToDraftLines(rows);
  assert.equal(f.firstCreateError(draft(lines([row({ count: 0 })])), 100, NOW), 'lines');
  assert.equal(f.firstCreateError(draft(lines([row({ count: 2, guests: 4 })])), 100, NOW), null);
  assert.equal(f.firstCreateError(draft(lines([row({ count: 1, guests: 2, manualOpen: true, manualPrice: 500, manualPriceReason: '  ' })])), 100, NOW), 'manualReason');
  assert.equal(f.firstCreateError(draft(lines([row({ count: 1, guests: 2, manualOpen: true, manualPrice: 500, manualPriceReason: 'Khách quen' })])), 100, NOW), null);
  assert.equal(f.firstCreateError(draft(lines([row({ count: 1, guests: 2, manualOpen: false, manualPrice: null, manualPriceReason: '' })])), 100, NOW), null, 'đóng giá tay ⇒ không cần lý do');
  assert.equal(f.firstCreateError(draft(lines([row({ count: 2, guests: 201 })])), 100, NOW), 'adults', '201 người / 2 phòng ⇒ có phòng 101 người');
  assert.equal(f.firstCreateError(draft(lines([row({ count: 2, guests: 200 })])), 100, NOW), null);
  assert.equal(f.firstCreateError(draft(lines([row({ count: 60 }), row({ roomTypeId: 6, count: 41 })])), 100, NOW), 'limit', 'CF-10 tính trên tổng các dòng (kể cả dòng tách)');
  assert.equal(f.firstCreateError(draft(lines([row({ count: 1, guests: 1, manualOpen: true, manualPrice: 5, manualPriceReason: 'x' })]), { rentalType: 1, checkOutTime: '2026-11-21T17:00' }), 100, NOW), 'manualHour');
});

test('Khối chứa ô lỗi (#120 — bản mẫu dev chốt 2026-12-09): ngày / số giờ ⇒ Thời gian lưu trú; nhóm / đối tác / mã ⇒ Đối tác và nguồn đặt; dòng + hạn giữ ⇒ Chọn phòng; người đặt + Thanh toán ⇒ Người đặt', () => {
  assert.equal(u.errorSection('holdPast'), 'rooms');
  for (const k of ['rental', 'dates', 'stayOrder', 'hours', 'checkInPast']) assert.equal(u.errorSection(k), 'stay', k);
  for (const k of ['partnerGroup', 'partner', 'onlineCode']) assert.equal(u.errorSection(k), 'source', k);
  for (const k of ['lines', 'count', 'adults', 'limit', 'manualReason', 'manualPrice', 'manualHour', 'overbookLimit']) assert.equal(u.errorSection(k), 'rooms', k);
  for (const k of ['name', 'contact', 'phone', 'email', 'payment']) assert.equal(u.errorSection(k), 'orderer', k);
  // #121 (A3): thẻ Ghi chú (tùy chọn) trong MẪU chỉ chứa ô ghi chú ⇒ không ô bắt buộc nào nằm ở đó (trước đây so `errorSection(k) !== 'note'` — hàm không bao giờ trả 'note' nên luôn đúng).
  const view = readFileSync(join(DIR, 'create', 'reservation-create-form.component.html'), 'utf8').replace(/<!--[\s\S]*?-->/g, '');
  const start = view.indexOf('data-section="note"');
  assert.ok(start > 0, 'có thẻ Ghi chú');
  const noteFields = [...view.slice(start, view.indexOf('</section>', start)).matchAll(/data-field="(\w+)"/g)].map((m) => m[1]);
  assert.deepEqual(noteFields, ['note'], 'thẻ Ghi chú chỉ có ô ghi chú');
  for (const k of ['partnerGroup', 'partner', 'name', 'payment', 'lines', 'hours', 'dates']) {
    const { field } = u.errorFocus(k, u.RENTAL.Day);
    assert.ok(field && !noteFields.includes(field), `${k}: ô bắt buộc (${field}) có đích cuộn, không ở thẻ tùy chọn`);
  }
  assert.equal(u.errorSection('noSystemDate'), null);
  assert.equal(u.errorSection(null), null);
});

test('Điền người đặt từ khách có hồ sơ: lấy tên / điện thoại / email của mục chọn; trường trống giữ chữ đang nhập; hồ sơ ẩn danh / không thấy ⇒ không điền', () => {
  const items = [{ id: 4, fullName: ' Trần B ', phone: '0909', email: null }, { id: 5, fullName: 'ĐÃ ẨN DANH', phone: null, email: null }];
  const current = { ordererFullName: 'cũ', ordererPhone: '', ordererEmail: 'a@b.vn' };
  assert.deepEqual(u.customerFill(4, items, current), { ordererFullName: 'Trần B', ordererPhone: '0909', ordererEmail: 'a@b.vn' });
  assert.deepEqual(u.customerFill('4', items, current)?.ordererFullName, 'Trần B', 'id dạng chuỗi từ ô chọn');
  assert.equal(u.customerFill(5, items, current), null, 'ẩn danh không điền (ordererPrefillAllowed)');
  assert.equal(u.customerFill(9, items, current), null);
  assert.equal(u.customerFill('', items, current), null, 'bỏ chọn');
});

test('Nhóm của đối tác đang chọn (nhớ để xử lý khi đổi nhóm — dev chốt 2026-12-03); đối tác không có nhóm / bỏ chọn / không thấy ⇒ null', () => {
  const partners = [{ id: 3, partnerGroupId: 9, partnerGroupName: ' Khách lẻ ' }, { id: 4, partnerGroupId: 0, partnerGroupName: 'x' }, { id: 5, partnerGroupId: null }];
  assert.deepEqual(u.groupOfPartner(3, partners), { id: 9, name: 'Khách lẻ' });
  assert.deepEqual(u.groupOfPartner('3', partners), { id: 9, name: 'Khách lẻ' }, 'id dạng chuỗi từ ô chọn');
  assert.equal(u.groupOfPartner(4, partners), null);
  assert.equal(u.groupOfPartner(5, partners), null);
  assert.equal(u.groupOfPartner(8, partners), null);
  assert.equal(u.groupOfPartner(null, partners), null);
  assert.equal(u.positiveId(9), true);
  assert.equal(u.positiveId('9'), false, 'chuỗi số không phải Id đã chọn');
  assert.equal(u.positiveId(0), false);
});

test('Lệnh tạo đơn mang PartnerGroupId = nguồn khách đã chọn (trống ⇒ null — máy chủ lấy nhóm của đối tác)', () => {
  assert.equal(f.buildCreatePayload({ partnerId: 1, partnerGroupId: 9 }, [], 'r').partnerGroupId, 9);
  assert.equal(f.buildCreatePayload({ partnerId: 1, partnerGroupId: null }, [], 'r').partnerGroupId, null);
  assert.equal(f.buildCreatePayload({ partnerId: 1 }, [], 'r').partnerGroupId, null);
});

test('Thứ tự Tab = thứ tự mắt đọc (#120): cột trái từ trên xuống (Thời gian lưu trú → Đối tác và nguồn đặt → Chọn phòng: công tắc + ô phụ thuộc → bảng → Ghi chú) rồi cột phải (Người đặt → Đặt cọc)', () => {
  assert.deepEqual([...u.CREATE_FIELD_ORDER], ['rentalHour', 'stayFrom', 'timeIn', 'stayTo', 'timeOut', 'stayHours', 'partnerGroupId', 'partnerId', 'bookingStatusId', 'onlineCode', 'bookingName', 'holdUntil', 'count', 'note', 'ordererFullName', 'ordererPhone', 'ordererEmail', 'paymentId', 'depositAmount', 'depositServiceId', 'depositPaymentRef']);   // #120: «Tên đặt phòng» / «Giữ phòng đến» ở đầu khối Chọn phòng (trước bảng); vòng 7: Đặt cọc cuối cột phải
  const at = (f) => u.CREATE_FIELD_ORDER.indexOf(f);
  assert.ok(at('rentalHour') === 0, 'nhập đầu tiên: công tắc «Thuê theo giờ» (D10, dev 2026-12-24)');
  assert.ok(at('partnerGroupId') < at('holdUntil') && at('holdUntil') < at('count') && at('count') < at('note') && at('note') < at('ordererFullName'), 'Đối tác → Chọn phòng → Ghi chú (cột trái) → Người đặt (cột phải)');
  assert.equal(u.CREATE_FIRST_FIELD, 'rentalHour', 'UI-06-02-12');
  assert.deepEqual(u.errorFocus('payment', 0), { section: 'orderer', field: 'paymentId' });
  assert.deepEqual(u.errorFocus('partnerGroup', 0), { section: 'source', field: 'partnerGroupId' });
  assert.deepEqual(u.errorFocus('lines', 0), { section: 'rooms', field: 'count' }, 'chưa chọn phòng ⇒ ô Số phòng đầu bảng');
  assert.deepEqual(u.errorFocus('stayOrder', 0).field, 'stayTo', 'thuê ngày: ngày trả ≤ ngày nhận ⇒ lỗi dưới ô Ngày trả (máy chủ so phần ngày)');
  assert.deepEqual(u.errorFocus('dates', 0, { from: '2026-12-01', timeIn: '14:00', to: '2026-12-02', timeOut: '' }).field, 'timeOut', 'thiếu giờ trả ⇒ ô Giờ trả');
  assert.deepEqual(u.errorFocus('dates', 1).field, 'stayFrom', 'thuê giờ: ô Ngày nhận');
  assert.deepEqual(u.errorFocus('stayOrder', 1).field, 'stayHours', 'thuê giờ: sửa ở ô Số giờ');
  assert.deepEqual(u.errorFocus('name', 0), { section: 'orderer', field: 'ordererFullName' });
  assert.deepEqual(u.errorFocus('holdPast', 0), { section: 'rooms', field: 'holdUntil' });
  assert.deepEqual(u.errorFocus('noSystemDate', 0), { section: null, field: null });
  assert.deepEqual(u.errorFocus(null, 0), { section: null, field: null });
});

test('Enter ⇒ «Đặt phòng» chỉ ở ô CHỮ một dòng (Họ tên · Điện thoại · Email · ghi chú ngắn…) VÀ khi hợp lệ; KHÔNG ở ô số / bước tăng giảm, ô ngày, ô tìm (D3, dev 2026-12-24)', () => {
  for (const field of ['ordererFullName', 'ordererPhone', 'ordererEmail', 'note', 'bookingName', 'onlineCode', 'depositPaymentRef']) {
    assert.equal(u.enterSaves('INPUT', true, field), true, `${field}: ô chữ một dòng ⇒ Enter lưu`);
    assert.equal(u.enterSaves('input', true, field), true, `${field}: chữ thường cũng được`);
    assert.equal(u.enterSaves('INPUT', false, field), false, `${field}: còn lỗi ⇒ không gửi`);
  }
  for (const field of ['count', 'guests', 'stayHours', 'depositAmount', 'stayFrom', 'stayTo', 'timeIn', 'timeOut', 'holdUntil', 'partnerGroupId', 'partnerId', 'rentalHour', 'paymentId']) {
    assert.equal(u.enterSaves('INPUT', true, field), false, `${field}: ô số / ngày / giờ / tìm / chọn ⇒ Enter KHÔNG lưu`);
  }
  assert.equal(u.enterSaves('INPUT', true), false, 'không biết ô nào ⇒ không lưu');
  assert.equal(u.enterSaves('INPUT', true, null), false);
  assert.equal(u.enterSaves('TEXTAREA', true, 'note'), false);
  assert.equal(u.enterSaves('BUTTON', true, 'ordererFullName'), false);
  assert.equal(u.enterSaves('MAT-SELECT', true, 'note'), false);
  assert.equal(u.enterSaves(undefined, true, 'note'), false);
  assert.deepEqual([...u.ENTER_SAVE_FIELDS].sort(), ['bookingName', 'depositPaymentRef', 'note', 'onlineCode', 'ordererEmail', 'ordererFullName', 'ordererPhone'].sort(), 'đúng bảy ô chữ — không ô số / ngày / tìm');
});

test('Một ô tìm người đặt theo tên HOẶC điện thoại: SĐT ≥ 4 chữ số ưu tiên; tên ≥ 2 ký tự; đã gắn hồ sơ ⇒ thôi tìm; không đủ ⇒ không gọi (chữ đã gõ giữ làm người đặt mới)', () => {
  assert.equal(u.customerKey('', '0909 123', null), '0909 123', 'gõ SĐT trước cũng tìm được');
  assert.equal(u.customerKey('Trần B', '09', null), 'Trần B', 'SĐT chưa đủ 4 chữ số ⇒ tìm theo tên');
  assert.equal(u.customerKey(' T ', '', null), null, 'tên 1 ký tự: luật máy chủ không liệt kê (A-109)');
  assert.equal(u.customerKey('Trần B', '0909123', 4), null, 'đã gắn hồ sơ');
  assert.equal(u.customerKey(null, null, null), null);
  assert.equal(u.customerKey('x'.repeat(150), '', null).length, 100, 'cắt theo trần từ khoá máy chủ');
});

test('Ghi chú dưới ô (ui-design 2.7): không còn ghi chú khác nhóm; câu R-06-02-20 khi chỉ có điện thoại; người / phòng vượt sức chứa', () => {
  const pg = { id: 9, name: 'Khách lẻ' };
  assert.equal(typeof u.groupNote, 'undefined', 'bỏ trạng thái «Khác nhóm của đối tác» (đối tác lọc theo nhóm — không còn xảy ra)');
  void pg;
  assert.equal(u.overCapacity(2, 5, 2), true, '5 người / 2 phòng sức chứa 2');
  assert.equal(u.overCapacity(2, 4, 2), false);
  assert.equal(u.overCapacity(0, 5, 2), false);
  assert.equal(u.overCapacity(1, 3, 0), false, 'sức chứa chưa khai ⇒ không cảnh báo');
});

test('Lỗi máy chủ ⇒ ĐÚNG ô (review 2026-12-04 #5 / #6, createServerTarget): mã trùng OnlineCode ⇒ ô Mã; CheckInTime / CheckOutTime ⇒ cặp ngày (thuê giờ: Số giờ); Lines[i].* ⇒ ô của dòng có loại phòng của DÒNG LỆNH i; thiếu giá khi thuê ngày ⇒ nối hướng dẫn giá tay', () => {
  const lines = [{ roomTypeId: 5 }, { roomTypeId: 5 }, { roomTypeId: 9 }];   // một dòng bảng (loại 5) thành HAI dòng lệnh khi chia người không đều
  assert.deepEqual(u.createServerTarget('ONLINE_CODE_DUPLICATE', null, 0, lines), { kind: 'form', field: 'onlineCode' });
  assert.deepEqual(u.createServerTarget('ONLINE_CODE_DUPLICATE', 'PartnerId', 0, lines), { kind: 'form', field: 'onlineCode' });
  assert.deepEqual(u.createServerTarget('ERR', 'PartnerGroupId', 0, lines), { kind: 'form', field: 'partnerGroupId' });
  assert.deepEqual(u.createServerTarget('ERR', 'CheckInTime', 0, lines), { kind: 'form', field: 'stayFrom' }, 'ngày nhận trước ngày hệ thống ⇒ ô Ngày nhận');
  assert.deepEqual(u.createServerTarget('ERR', 'CheckOutTime', 0, lines), { kind: 'form', field: 'stayTo' }, 'quá 366 ngày ⇒ ô Ngày trả');
  assert.deepEqual(u.createServerTarget('ERR', 'CheckOutTime', 1, lines), { kind: 'form', field: 'stayHours' }, 'thuê giờ ⇒ ô Số giờ');
  assert.deepEqual(u.createServerTarget('THIEU_GIA', 'Lines[2].Count', 0, lines), { kind: 'row', roomTypeId: 9, control: 'count' }, 'THIEU_GIA dòng lệnh 2 ⇒ ô Số phòng của loại 9');
  assert.deepEqual(u.createServerTarget('THIEU_GIA', 'Lines[1].Count', 0, lines), { kind: 'row', roomTypeId: 5, control: 'count' }, 'dòng lệnh 1 (phần chia) ⇒ VẪN dòng bảng loại 5');
  assert.deepEqual(u.createServerTarget('ERR', 'Lines[0].Adults', 0, lines), { kind: 'row', roomTypeId: 5, control: 'guests' });
  assert.deepEqual(u.createServerTarget('ERR', 'Lines[2].RoomTypeId', 0, lines), { kind: 'row', roomTypeId: 9, control: 'count' });
  for (const p of ['ManualPrice', 'ManualPriceReason', 'UseManualPrice', 'ManualPrices']) {
    assert.deepEqual(u.createServerTarget('ERR', 'Lines[0].' + p, 0, lines), { kind: 'row', roomTypeId: 5, control: 'manualPrice' }, p + ' ⇒ giá tay của dòng');
  }
  assert.deepEqual(u.createServerTarget('ERR', 'Lines[7].Count', 0, lines), { kind: 'lines' }, 'chỉ số ngoài mảng ⇒ «chọn phòng» (không đoán dòng)');
  assert.deepEqual(u.createServerTarget('ERR', 'Lines', 0, lines), { kind: 'lines' });
  assert.equal(u.createServerTarget('ERR', '', 0, lines), null);
  assert.equal(u.createServerTarget(null, null, 0, lines), null);
  assert.equal(u.missingPriceHint('THIEU_GIA', 0), true);
  assert.equal(u.missingPriceHint('THIEU_GIA', 1), false, 'thuê giờ không có giá tay');
  assert.equal(u.missingPriceHint('THIEU_MOC_GIO', 0), false);
});

test('Thuê giờ: giá tay đã nhập (khối ẩn) coi là TẮT — không gửi, không vướng manualHour; quay lại thuê ngày thì gửi', () => {
  const r = [row({ count: 1, guests: 2, manualOpen: true, manualPrice: 900, manualPriceReason: 'x' })];
  assert.deepEqual(u.rowsToDraftLines(r, 1).map((l) => [l.useManualPrice, l.manualPrice, l.manualPriceReason]), [[false, null, null]]);
  assert.deepEqual(u.rowsToDraftLines(r, 0).map((l) => [l.useManualPrice, l.manualPrice]), [[true, 900]]);
  assert.equal(f.firstCreateError(draft(u.rowsToDraftLines(r, 1), { rentalType: 1, checkOutTime: '2026-11-21T17:00' }), 100, NOW), null);
});

test('Bề rộng cột bảng chọn phòng: bỏ cột Sức chứa (dòng phụ dưới tên); Còn trống / Giá / Số phòng / Số người (ct-stepper sm) cố định, chừa ≥ 200 px cho Loại phòng trong cột trái ≈ 780 px của dialog-2xl (không cuộn ngang)', () => {
  const w = u.CREATE_COLUMN_WIDTHS;
  assert.deepEqual(Object.keys(w), ['available', 'price', 'count', 'guests']);
  assert.ok(!('name' in w) && !('capacity' in w), 'Loại phòng lấy phần còn lại; không còn cột Sức chứa');
  const fixed = u.fixedColumnsPx(w);
  assert.equal(fixed, 576, 'Số phòng 11.5rem: stepper + câu lỗi NGẮN cùng hàng (review #8)');
  assert.ok(780 - fixed >= 200, `còn ${780 - fixed} px cho Loại phòng`);
  assert.ok(parseFloat(w.count) * 16 >= 170 && parseFloat(w.guests) * 16 >= 150, 'ct-stepper sm vừa ô; Số người đủ chỗ stepper + icon vượt sức chứa trên MỘT hàng (không xuống dòng ⇒ thẳng trục dọc)');
  assert.equal(u.fixedColumnsPx({ a: '100px', b: '1rem' }), 116);
});

test('Bản 2 — đầu khối 2, dải thiếu giá MỘT lần, tóm tắt đơn, tên đặt phòng mặc định theo người đặt', () => {
  assert.equal(u.availableTotal([{ available: 5 }, { available: 0 }, { available: -2 }, { available: null }, { available: 3 }]), 8);
  assert.equal(u.shortRange('2026-12-01T13:00', '2026-12-02T12:00'), '01/12 – 02/12');
  assert.equal(u.shortRange('2026-12-01T13:00', '2026-12-02T12:00', ' → '), '01/12 → 02/12');
  assert.equal(u.shortRange(null, '2026-12-02T12:00'), '');
  const miss = { kind: 'missing' };
  assert.deepEqual(u.missingPriceBanner([miss, { kind: 'flat', price: 1 }, miss]), { count: 2 });
  assert.deepEqual(u.missingPriceBanner([miss]), { count: 1 });
  assert.equal(u.missingPriceBanner([{ kind: 'flat', price: 1 }, { kind: 'noGroup' }]), null, 'không thiếu giá ⇒ không dải');
  assert.equal(u.bookingNameOf('  ', ' Trần B '), 'Trần B', 'trống ⇒ theo người đặt');
  assert.equal(u.bookingNameOf('Đoàn ABC', 'Trần B'), 'Đoàn ABC');
  assert.equal(u.bookingNameOf('', ''), null);
});

test('Ngày + giờ là MỘT cặp (dòng 17): ghép khoảng ngày + giờ nhận / trả thành checkInTime / checkOutTime; thuê giờ = ngày nhận + giờ nhận + số giờ; thiếu phần ⇒ null', () => {
  const p = { from: new Date(2026, 11, 1), to: new Date(2026, 11, 3), timeIn: '14:00', timeOut: '12:00', hours: 3 };
  assert.deepEqual(u.composeStay(0, p), { checkIn: '2026-12-01T14:00', checkOut: '2026-12-03T12:00' });
  assert.deepEqual(u.composeStay(1, p), { checkIn: '2026-12-01T14:00', checkOut: '2026-12-01T17:00' }, 'thuê giờ bỏ ngày trả / giờ trả');
  assert.deepEqual(u.composeStay(0, { ...p, from: '2026-12-01', to: '2026-12-02T00:00:00' }), { checkIn: '2026-12-01T14:00', checkOut: '2026-12-02T12:00' }, 'nhận cả chuỗi ngày');
  assert.deepEqual(u.composeStay(0, { ...p, timeOut: '' }), { checkIn: '2026-12-01T14:00', checkOut: null });
  assert.deepEqual(u.composeStay(0, { ...p, from: null }), { checkIn: null, checkOut: '2026-12-03T12:00' });
  assert.deepEqual(u.composeStay(1, { ...p, hours: 0 }).checkOut, null);
  assert.equal(u.timeKey('9:05'), '09:05');
  assert.equal(u.timeKey('24:00'), null);
  assert.equal(u.timeKey('12:00:00'), '12:00');
  assert.equal(u.dateKey(new Date(2026, 0, 9)), '2026-01-09');
  assert.equal(u.dateKey('x'), null);
  assert.deepEqual(u.defaultStayParts('2026-12-01T00:00:00', '13:00', '11:30'), { from: '2026-12-01', to: '2026-12-02', timeIn: '13:00', timeOut: '11:30' });
  assert.deepEqual(u.defaultStayParts('2026-12-31', null, null), { from: '2026-12-31', to: '2027-01-01', timeIn: '14:00', timeOut: '12:00' });
});

test('Cặp ngày + giờ: số đêm theo khoảng ngày; trả ≤ nhận ⇒ lỗi «stayOrder» dưới ô Khoảng ngày; đổi kiểu thuê GIỮ ngày nhận + giờ nhận', () => {
  const p = { from: '2026-12-01', to: '2026-12-04', timeIn: '14:00', timeOut: '12:00', hours: 2 };
  const s = u.composeStay(0, p);
  assert.deepEqual(u.stayLength(0, s.checkIn, s.checkOut, null), { unit: 'night', n: 3 });
  const bad = u.composeStay(0, { ...p, to: '2026-12-01' });
  assert.equal(f.firstCreateError(draft([{ roomTypeId: 5, count: 1, adults: 2, checkInTime: null, checkOutTime: null, useManualPrice: false, manualPrice: null, manualPriceReason: null }], { checkInTime: bad.checkIn, checkOutTime: bad.checkOut }), 100, NOW), 'stayOrder');
  assert.equal(u.errorFocus('stayOrder', 0).field, 'stayTo');
  const day = u.composeStay(0, p);
  const hour = u.composeStay(1, p);
  assert.equal(day.checkIn, hour.checkIn, 'đổi Ngày ⇄ Giờ: cùng ngày nhận + giờ nhận');
  assert.equal(hour.checkOut, '2026-12-01T16:00');
});

test('Thời gian lưu trú MỘT hàng (dòng 17): ô nhận lỗi «thiếu ngày giờ» = ô ĐẦU TIÊN còn trống (Ngày nhận → Giờ nhận → Ngày trả → Giờ trả); «trả ≤ nhận» ⇒ Ngày trả (thuê giờ: Số giờ)', () => {
  const full = { from: '2026-12-01', timeIn: '14:00', to: '2026-12-02', timeOut: '12:00', hours: 3 };
  assert.equal(u.stayErrorField('dates', 0, { ...full, from: null }), 'stayFrom');
  assert.equal(u.stayErrorField('dates', 0, { ...full, timeIn: '' }), 'timeIn');
  assert.equal(u.stayErrorField('dates', 0, { ...full, to: undefined }), 'stayTo');
  assert.equal(u.stayErrorField('dates', 0, { ...full, timeOut: '25:00' }), 'timeOut');
  assert.equal(u.stayErrorField('dates', 1, { ...full, to: null, timeOut: null }), null, 'thuê giờ không cần ngày / giờ trả');
  assert.equal(u.stayErrorField('dates', 1, { ...full, timeIn: null }), 'timeIn');
  assert.equal(u.stayErrorField('stayOrder', 0, full), 'stayTo');
  assert.equal(u.stayErrorField('stayOrder', 1, full), 'stayHours');
  assert.equal(u.stayErrorField('name', 0, full), null);
  assert.deepEqual(u.errorFocus('dates', 1, { ...full, from: null }), { section: 'stay', field: 'stayFrom' });
  const s = u.composeStay(0, { ...full, to: '2026-12-01' });
  assert.equal(f.firstCreateError(draft([{ roomTypeId: 5, count: 1, adults: 2, checkInTime: null, checkOutTime: null, useManualPrice: false, manualPrice: null, manualPriceReason: null }], { checkInTime: s.checkIn, checkOutTime: s.checkOut }), 100, NOW), 'stayOrder', 'cùng ngày ⇒ trả ≤ nhận');
});

test('Dòng 21 — không nhảy bố cục: mọi ô Số phòng / Số người dùng CÙNG trần cột (cùng số chữ số ⇒ cùng bề rộng ct-stepper); trần RIÊNG của dòng kẹp bằng mã', () => {
  assert.equal(u.countColumnMax(500), 500);
  assert.equal(u.countColumnMax(0), 1);
  assert.equal(u.countColumnMax(null), 1);
  // Review #2: trần ↑ ô Người là của DÒNG (số phòng × 100 — ≤ 100 người MỖI PHÒNG), số chữ số CHUNG theo 100 × CF-10 (mọi dòng cùng bề rộng)
  assert.equal(u.guestsRowMax(26), 2600, '26 phòng ⇒ tối đa 2600 người');
  assert.equal(u.guestsRowMax(0), 100, 'số phòng 0 (ô khoá) ⇒ 100');
  assert.equal(u.guestsRowMax('x'), 100);
  assert.equal(u.guestsColumnDigits(10), 3, '100 × 10 = 1000 ⇒ trần bề rộng 3 chữ số (4 chữ số làm icon xuống dòng ở 9.5rem — ảnh 1920)');
  assert.equal(u.guestsColumnDigits(null), 3, 'CF-10 thiếu ⇒ 100 × 1');
  assert.equal(u.clampRowCount(7, 5), 5, 'vượt trần riêng (tồn + CF-16 / CF-10 còn lại) ⇒ kẹp');
  assert.equal(u.clampRowCount(5, 5), null);
  assert.equal(u.clampRowCount(3, 5), null);
  assert.equal(u.clampRowCount(2, -1), 0, 'trần âm ⇒ 0');
  assert.equal(u.clampRowCount('x', 5), null);
  // Cùng trần cột ⇒ số chữ số bề rộng như nhau dù giá trị 0 / 3 / 12 (lõi tính bề rộng theo số chữ số của max).
  const digits = (max) => Math.max(2, String(max).length);
  assert.equal(new Set([0, 3, 12].map(() => digits(u.countColumnMax(100)))).size, 1);
});

test('Dòng 22 — thanh % còn trống: Available / Total × 100 (kẹp 0…100, tổng 0 ⇒ 0, hết phòng ⇒ 0); ≤ 20% ⇒ tông warn', () => {
  assert.equal(u.availablePercent(5, 20), 25);
  assert.equal(u.availablePercent(20, 20), 100);
  assert.equal(u.availablePercent(1, 3), 33);
  assert.equal(u.availablePercent(0, 10), 0);
  assert.equal(u.availablePercent(-2, 10), 0, 'đã vượt ⇒ thanh rỗng');
  assert.equal(u.availablePercent(3, 0), 0, 'không chia 0');
  assert.equal(u.availablePercent(30, 20), 100);
  assert.equal(u.availablePercent(null, null), 0);
  assert.equal(u.availableTone(20), 'warn');
  assert.equal(u.availableTone(0), 'warn');
  assert.equal(u.availableTone(21), 'primary');
});

test('Dòng 23 — giá tay trong hộp popup: kiểm NGAY trong hộp (cùng luật lệnh); Áp dụng / Bỏ / Huỷ đổi trạng thái giá tay của dòng', () => {
  assert.equal(u.manualPriceError(500000, 'Khách quen'), null);
  assert.equal(u.manualPriceError(0, 'Miễn phí'), null, 'giá 0 kèm lý do vẫn được (luật hiện có)');
  assert.equal(u.manualPriceError('', 'x'), 'manualPrice');
  assert.equal(u.manualPriceError(-1, 'x'), 'manualPrice');
  assert.equal(u.manualPriceError(1.5, 'x'), 'manualPrice');
  assert.equal(u.manualPriceError(10_000_000_000_000, 'x'), 'manualPrice');
  assert.equal(u.manualPriceError(500, '   '), 'manualReason');
  const cur = { manualOpen: false, manualPrice: null, manualPriceReason: '' };
  assert.deepEqual(u.applyManualResult(cur, { action: 'apply', price: 900, reason: ' Khách quen ' }), { manualOpen: true, manualPrice: 900, manualPriceReason: 'Khách quen' });
  const on = { manualOpen: true, manualPrice: 900, manualPriceReason: 'x' };
  assert.deepEqual(u.applyManualResult(on, { action: 'remove' }), { manualOpen: false, manualPrice: null, manualPriceReason: '' });
  assert.equal(u.applyManualResult(on, null), on, 'Huỷ ⇒ giữ nguyên');
  // Áp dụng ⇒ lệnh mang giá tay của dòng (thuê ngày).
  const r = u.applyManualResult(cur, { action: 'apply', price: 900, reason: 'Khách quen' });
  const lines = u.rowsToDraftLines([{ roomTypeId: 5, count: 1, guests: 2, ...r }], 0);
  assert.deepEqual(lines.map((l) => [l.useManualPrice, l.manualPrice, l.manualPriceReason]), [[true, 900, 'Khách quen']]);
});

test('Dòng 25 — «Từ ngày hệ thống» chỉ khi có vấn đề: ngày nhận TRƯỚC ngày hệ thống ⇒ cảnh báo; cùng ngày / sau / thiếu ⇒ không', () => {
  assert.equal(u.beforeSystemDate('2026-11-30', '2026-12-01T00:00:00'), true);
  assert.equal(u.beforeSystemDate(new Date(2026, 10, 30), '2026-12-01'), true);
  assert.equal(u.beforeSystemDate('2026-12-01', '2026-12-01T00:00:00'), false, 'đúng ngày hệ thống được');
  assert.equal(u.beforeSystemDate('2026-12-05', '2026-12-01'), false);
  assert.equal(u.beforeSystemDate(null, '2026-12-01'), false);
  assert.equal(u.beforeSystemDate('2026-11-30', null), false);
});

test('Dòng 26 — ngày theo NGÀY HỆ THỐNG (R-06-02-6): Ngày trả tự đẩy = Ngày nhận + 1 khi trống / ≤ Ngày nhận (tối thiểu 1 đêm); minDate Ngày trả = Nhận + 1; Ngày trả ≤ Nhận (thuê ngày) ⇒ lỗi trên ô', () => {
  assert.equal(u.addDays('2026-12-31', 1), '2027-01-01');
  assert.equal(u.addDays('2026-03-01', -1), '2026-02-28');
  assert.equal(u.addDays('x', 1), null);
  assert.equal(u.pushCheckOut('2026-12-05', '2026-12-03'), '2026-12-06', 'trả trước nhận ⇒ đẩy');
  assert.equal(u.pushCheckOut('2026-12-05', '2026-12-05'), '2026-12-06', 'trả = nhận ⇒ đẩy (tối thiểu 1 đêm)');
  assert.equal(u.pushCheckOut('2026-12-05', null), '2026-12-06', 'trả trống ⇒ đẩy');
  assert.equal(u.pushCheckOut('2026-12-05', '2026-12-08'), null, 'trả sau nhận ⇒ giữ');
  assert.equal(u.pushCheckOut(new Date(2026, 11, 5), new Date(2026, 11, 5)), '2026-12-06');
  assert.equal(u.pushCheckOut(null, '2026-12-08'), null);
  assert.equal(u.checkOutMinDay('2026-12-05'), '2026-12-06');
  assert.equal(u.checkOutMinDay(null), null);
  assert.equal(u.checkOutNotAfter(0, '2026-12-05', '2026-12-05'), true);
  assert.equal(u.checkOutNotAfter(0, '2026-12-05', '2026-12-04'), true);
  assert.equal(u.checkOutNotAfter(0, '2026-12-05', '2026-12-06'), false);
  assert.equal(u.checkOutNotAfter(1, '2026-12-05', '2026-12-04'), false, 'thuê giờ không dùng ngày trả');
  assert.equal(u.errorSection('checkInPast'), 'stay');
  assert.deepEqual(u.errorFocus('checkInPast', 0), { section: 'stay', field: 'stayFrom' }, 'lỗi đỏ trên ô Ngày nhận');
});

test('Nhóm đối tác chọn TRƯỚC, đối tác lọc theo nhóm (dev chốt 2026-12-03, thay R-06-02-5): tham số tìm · đổi nhóm giữ / xoá đối tác · mặc định Khách lẻ', () => {
  assert.deepEqual(u.partnerQueryOf(7), { partnerGroupId: '7', activeOnly: 'true' }, 'gửi kèm mỗi lời tìm của ô Đối tác: nhóm + chỉ đang Sử dụng');
  assert.equal(u.partnerQueryOf(null), null, 'chưa có nhóm ⇒ ô khoá, không tìm');
  assert.equal(u.partnerQueryOf(0), null);
  assert.equal(u.partnerQueryOf('7'), null, 'chuỗi không phải Id đã chọn');
  assert.equal(u.partnerAfterGroupChange(3, 7, 7), 3, 'đối tác thuộc nhóm mới ⇒ giữ');
  assert.equal(u.partnerAfterGroupChange(3, 9, 7), null, 'không thuộc nhóm mới ⇒ xoá');
  assert.equal(u.partnerAfterGroupChange(3, null, 7), null, 'không rõ nhóm của đối tác ⇒ xoá (an toàn — máy chủ cũng chặn)');
  assert.equal(u.partnerAfterGroupChange(3, 7, null), null, 'bỏ nhóm ⇒ xoá đối tác');
  assert.equal(u.partnerAfterGroupChange(null, 7, 7), null, 'chưa chọn đối tác');
  assert.deepEqual(u.defaultPartnerFill({ id: 1, name: ' Khách lẻ ', partnerGroupId: 5 }), { partnerGroupId: 5, partnerId: 1, name: 'Khách lẻ' });
  assert.equal(u.defaultPartnerFill(null), null, 'khách sạn không có đối tác mặc định ⇒ để trống');
  assert.equal(u.defaultPartnerFill({ id: 0, name: 'x', partnerGroupId: 5 }), null);
  assert.equal(u.defaultPartnerFill({ id: 1, name: 'x', partnerGroupId: 0 }), null);
});

test('Ô Đối tác theo nhóm (dev thử «chọn nhóm không thấy đối tác»): đổi nhóm ⇒ GỌI LẠI danh sách ban đầu với partnerGroupId mới + tham số tìm mới; chưa có nhóm ⇒ không gọi', () => {
  const calls = [];
  const fetch = (id) => { calls.push(id); return `list-of-${id}`; };
  const empty = () => 'empty';
  const a = u.partnerSourceOf(7, fetch, empty);
  assert.deepEqual(a, { query: { partnerGroupId: '7', activeOnly: 'true' }, initial: 'list-of-7' }, 'chọn nhóm 7 ⇒ danh sách ban đầu của nhóm 7');
  const b = u.partnerSourceOf(9, fetch, empty);
  assert.deepEqual(b, { query: { partnerGroupId: '9', activeOnly: 'true' }, initial: 'list-of-9' }, 'đổi sang nhóm 9 ⇒ gọi lại với nhóm 9');
  assert.notDeepEqual(a.query, b.query, 'tham số đổi NỘI DUNG ⇒ lõi bỏ danh sách cũ, tìm lại');
  assert.deepEqual(u.partnerSourceOf(null, fetch, empty), { query: null, initial: 'empty' }, 'bỏ nhóm ⇒ ô khoá, danh sách rỗng');
  assert.deepEqual(u.partnerSourceOf('9', fetch, empty), { query: null, initial: 'empty' });
  assert.deepEqual(calls, [7, 9], 'chỉ gọi khi có nhóm hợp lệ, đúng Id nhóm');
});

test('Nhóm chưa có đối tác đang Sử dụng ⇒ câu rõ ràng (không để tưởng lỗi): chỉ khi danh sách của CHÍNH nhóm đang chọn về rỗng', () => {
  assert.equal(u.partnerGroupEmpty(7, 7), true);
  assert.equal(u.partnerGroupEmpty(9, 7), false, 'kết quả rỗng của nhóm cũ không áp cho nhóm mới');
  assert.equal(u.partnerGroupEmpty(7, null), false, 'chưa biết / có đối tác / lỗi tra cứu ⇒ không câu');
  assert.equal(u.partnerGroupEmpty(null, null), false);
});
