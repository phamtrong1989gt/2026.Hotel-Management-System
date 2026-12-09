// =============================================================================
// reservation-edit-util.test.mjs — canh HÀM THUẦN ĐỢT 2 của module Đặt phòng (src/app/features/main/reservation/reservation.edit.util.ts, #28 đợt 2, A-113):
//   (1) nút theo trạng thái (Sửa / Cập nhật / Đổi loại phòng / Đổi phòng / Check-out / Huỷ / NoShow / Xác nhận đặt phòng); (2) lý do ≤ 500, số khách 0…100, ghi chú;
//   (3) thân lệnh LUÔN đủ trường (lessons #13) + ExpectedUpdatedDate NGUYÊN VĂN + ExpectedDate = phần ngày của ngày hệ thống; (4) rút ngày trả Checkin cần ShortenStay + lý do;
//   (5) Check-out: giờ rời thực + lý do CHỈ gửi khi người dùng đổi giờ, lý do rời sớm chỉ khi rời sớm / 0 đêm; (6) Huỷ / NoShow: lý do bắt buộc, đơn tạm giữ của người khác, phí huỷ
//   (ô tiền bị từ chối KHÔNG là trống — lessons #18; Folio chung gửi null); (7) bill khác 0; (8) nạp lại: ô đã sửa giữ, ô chưa chạm lấy bản đọc lại (lessons #20).
//   Giới hạn nói thẳng: KHÔNG dựng component / gọi BE. Đột biến thử trên BẢN SAO: đặt `RESERVATION_FE_DIR` (thư mục module).
//   Chạy: `node --test scripts/tests/reservation-edit-util.test.mjs`.
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { join } from 'node:path';
import { loadTs, APP } from './_ts-loader.mjs';

const DIR = process.env.RESERVATION_FE_DIR || join(APP, 'features', 'main', 'reservation');
let u;
const cleanups = [];

before(async () => {
  const util = await loadTs(join(DIR, 'reservation.edit.util.ts'));
  u = util.mod;
  cleanups.push(util.cleanup);
});
after(() => cleanups.forEach((c) => c?.()));

const BOOKED = 1;
const CHECKIN = 3;
const dto = { id: 7, status: BOOKED, updatedDate: '2026-12-01T10:20:30.123', isHold: false, holdUntil: null };

test('Nút theo trạng thái: Booked / Checkin, hộp chỉ đọc ẩn mọi nút ghi', () => {
  assert.equal(u.canEditRoom({ status: BOOKED }, false), true);
  assert.equal(u.canEditRoom({ status: CHECKIN }, false), true);
  assert.equal(u.canEditRoom({ status: 4 }, false), false);
  assert.equal(u.canEditRoom({ status: BOOKED }, true), false);
  assert.equal(u.canChangeRoomType({ status: BOOKED }, false), true);
  assert.equal(u.canChangeRoomType({ status: CHECKIN }, false), false);
  assert.equal(u.canChangeRoom({ status: CHECKIN, roomId: 5 }, false), true);
  assert.equal(u.canChangeRoom({ status: CHECKIN, roomId: null }, false), false);
  assert.equal(u.canChangeRoom({ status: BOOKED, roomId: 5 }, false), false);
  assert.equal(u.canCheckOut({ status: CHECKIN }, false), true);
  assert.equal(u.canCheckOut({ status: BOOKED }, false), false);
  assert.equal(u.canCloseRoom({ status: BOOKED }, false), true);
  assert.equal(u.canCloseRoom({ status: CHECKIN }, false), false);
  assert.equal(u.canCloseRoom({ status: BOOKED }, true), false);
  assert.equal(u.canConfirmHold({ isHold: true }, false), true);
  assert.equal(u.canConfirmHold({ isHold: false }, false), false);
  assert.equal(u.canConfirmHold({ isHold: true }, true), false);
  assert.equal(u.canEditReservation(true), false);
});

test('Lý do: cắt khoảng trắng, bắt buộc / tối đa 500; số khách 0…100; ghi chú', () => {
  assert.equal(u.reasonIssue('   ', true), 'required');
  assert.equal(u.reasonIssue('   ', false), null);
  assert.equal(u.reasonIssue('x'.repeat(500), true), null);
  assert.equal(u.reasonIssue(' ' + 'x'.repeat(500) + ' ', true), null);
  assert.equal(u.reasonIssue('x'.repeat(501), false), 'tooLong');
  assert.equal(u.guestCountIssue(0, true), false);
  assert.equal(u.guestCountIssue(100, true), false);
  assert.equal(u.guestCountIssue(101, false), true);
  assert.equal(u.guestCountIssue(-1, false), true);
  assert.equal(u.guestCountIssue(1.5, false), true);
  assert.equal(u.guestCountIssue(null, true), true);
  assert.equal(u.guestCountIssue(null, false), false);
  assert.equal(u.tooLong('x'.repeat(1000), 1000), false);
  assert.equal(u.tooLong('x'.repeat(1001), 1000), true);
  assert.equal(u.dayOf('2026-12-01T00:00:00'), '2026-12-01');
  assert.equal(u.dayOf(null), null);
});

test('Sửa đơn: đủ trường, bool luôn có, ExpectedUpdatedDate nguyên văn, HoldUntil chỉ đổi khi tạm giữ', () => {
  const v = { ordererFullName: '  An  ', ordererPhone: '', ordererEmail: 'a@b.vn', ordererCustomerId: null, paymentId: 2, bookingStatusId: '', onlineCode: ' ', isVisitors: false, bookingName: '', colorVisitors: '', isBreakfast: true, autoMoveToMain: false, note: '' };
  const p = u.buildUpdate(dto, v, '2026-12-05T12:00', 'r1');
  assert.deepEqual(Object.keys(p).sort(), ['autoMoveToMain', 'bookingName', 'bookingStatusId', 'colorVisitors', 'expectedStatus', 'expectedUpdatedDate', 'holdUntil', 'isBreakfast', 'isVisitors', 'note', 'onlineCode', 'ordererCustomerId', 'ordererEmail', 'ordererFullName', 'ordererPhone', 'paymentId', 'requestId', 'reservationId'].sort());
  assert.equal(p.expectedUpdatedDate, '2026-12-01T10:20:30.123');
  assert.equal(p.expectedStatus, BOOKED);
  assert.equal(p.ordererFullName, 'An');
  assert.equal(p.ordererPhone, null);
  assert.equal(p.onlineCode, null);
  assert.equal(p.bookingStatusId, null);
  assert.equal(p.isVisitors, false);
  assert.equal(p.isBreakfast, true);
  assert.equal(p.autoMoveToMain, false);
  assert.equal(p.holdUntil, null, 'đơn không tạm giữ ⇒ giữ giá trị đang lưu');
  assert.equal(u.buildUpdate({ ...dto, isHold: true }, v, '2026-12-05T12:00', 'r').holdUntil, '2026-12-05T12:00');
  assert.deepEqual(u.buildConfirmHold(dto, 'r'), { reservationId: 7, expectedStatus: BOOKED, expectedUpdatedDate: '2026-12-01T10:20:30.123', requestId: 'r' });
});

test('Thêm phòng: giá theo bảng giá (useManualPrice false), phòng xếp sau, ExpectedDate = ngày hệ thống', () => {
  const p = u.buildAddRoom(dto, { roomTypeId: '3', adults: 2, childrens: 0, babies: '', isBreakfast: false, note: ' ' }, '2026-12-02T14:00', '2026-12-03T12:00', '2026-12-01', 'r');
  assert.equal(p.useManualPrice, false);
  assert.equal(p.manualPrice, null);
  assert.equal(p.roomId, null);
  assert.equal(p.roomTypeId, 3);
  assert.equal(p.babies, null);
  assert.equal(p.childrens, 0);
  assert.equal(p.expectedDate, '2026-12-01');
  assert.equal(p.expectedUpdatedDate, dto.updatedDate);
  assert.equal(p.isBreakfast, false);
  assert.equal(p.note, null);
});

test('Cập nhật phòng-đơn: rút ngày trả chỉ ở Checkin, lý do chỉ gửi khi đang rút; phòng giữ nguyên', () => {
  const room = { id: 9, status: CHECKIN, updatedDate: '2026-12-01T09:00:00', roomId: 12, checkOutTime: '2026-12-05T12:00:00' };
  assert.equal(u.isShortening(room, '2026-12-04T12:00'), true);
  assert.equal(u.isShortening(room, '2026-12-05T08:00'), false, 'cùng ngày trả không phải rút');
  assert.equal(u.isShortening(room, '2026-12-06T12:00'), false);
  assert.equal(u.isShortening({ ...room, status: BOOKED }, '2026-12-04T12:00'), false);
  const v = { adults: 1, childrens: 0, babies: 0, isBreakfast: true, note: 'n', shortenStayReason: ' khách về sớm ' };
  const short = u.buildEditRoom(room, v, '2026-12-01T14:00', '2026-12-04T12:00', '2026-12-02', 'r');
  assert.equal(short.shortenStayReason, 'khách về sớm');
  assert.equal(short.roomId, 12);
  assert.equal(short.expectedUpdatedDate, '2026-12-01T09:00:00');
  assert.equal(short.expectedStatus, CHECKIN);
  assert.equal(u.buildEditRoom(room, v, '2026-12-01T14:00', '2026-12-06T12:00', '2026-12-02', 'r').shortenStayReason, null);
});

test('Nhạy cảm: nhóm / đối tác / loại phòng đủ trường; priceMode luôn 0 / 1', () => {
  assert.deepEqual(u.buildPriceGroup(dto, '4', ' lý do ', '2026-12-01', 'r'), { reservationId: 7, partnerGroupId: 4, reason: 'lý do', expectedStatus: BOOKED, expectedUpdatedDate: dto.updatedDate, expectedDate: '2026-12-01', requestId: 'r' });
  // dev 2026-12-04 (decisions #100): hộp Đổi đối tác GỘP — gửi kèm nhóm đã chọn ở ô 1 (trống ⇒ null)
  assert.deepEqual(u.buildPartner(dto, 5, 3, 'x', '2026-12-01', 'r'), { reservationId: 7, partnerId: 5, partnerGroupId: 3, reason: 'x', expectedStatus: BOOKED, expectedUpdatedDate: dto.updatedDate, expectedDate: '2026-12-01', requestId: 'r' });
  assert.equal(u.buildPartner(dto, 5, null, 'x', '2026-12-01', 'r').partnerGroupId, null);
  const room = { id: 9, status: BOOKED, updatedDate: null };
  assert.equal(u.buildRoomType(room, 2, 1, 'x', '2026-12-01', 'r').priceMode, 1);
  assert.equal(u.buildRoomType(room, 2, null, 'x', '2026-12-01', 'r').priceMode, 0);
  assert.equal(u.buildRoomType(room, 2, '7', 'x', '2026-12-01', 'r').priceMode, 0);
});

test('Đổi phòng: ExpectedStatus Checkin + ExpectedRoomId phòng đang ở; thuê giờ ⇒ priceMode 0', () => {
  const p = u.buildChangeRoom({ id: 9, roomId: 12, rentalType: 0 }, 15, 1, ' hỏng ', 'r');
  assert.deepEqual(p, { reservationRoomId: 9, roomId: 15, expectedStatus: CHECKIN, expectedRoomId: 12, priceMode: 1, reason: 'hỏng', requestId: 'r' });
  assert.equal(u.buildChangeRoom({ id: 9, roomId: 12, rentalType: 1 }, 15, 1, 'x', 'r').priceMode, 0);
});

test('Check-out: giờ rời + lý do CHỈ khi đổi giờ; lý do rời sớm chỉ khi rời sớm / 0 đêm; đủ trường', () => {
  const pre = { reservationRoomId: 9, expectedRoomId: 12, systemDate: '2026-12-03T00:00:00', isEarlyDeparture: false };
  const same = u.buildCheckOut(pre, { actual: '2026-12-03T10:15', defaultActual: '2026-12-03T10:15:42', actualReason: 'x', sameDay: false, earlyReason: 'y' }, 'r');
  assert.equal(same.actualCheckOutTime, null, 'không đổi giờ ⇒ máy chủ dùng giờ của nó');
  assert.equal(same.actualCheckOutChangeReason, null);
  assert.equal(same.earlyDepartureReason, null);
  assert.equal(same.sameDayCheckout, false);
  assert.equal(same.expectedDate, '2026-12-03');
  assert.equal(same.expectedStatus, CHECKIN);
  assert.equal(same.expectedRoomId, 12);
  assert.deepEqual(Object.keys(same).sort(), ['actualCheckOutChangeReason', 'actualCheckOutTime', 'earlyDepartureReason', 'expectedDate', 'expectedRoomId', 'expectedStatus', 'requestId', 'reservationRoomId', 'sameDayCheckout']);
  const edited = u.buildCheckOut(pre, { actual: '2026-12-03T09:00', defaultActual: '2026-12-03T10:15', actualReason: ' quên bấm ', sameDay: false, earlyReason: '' }, 'r');
  assert.equal(edited.actualCheckOutTime, '2026-12-03T09:00');
  assert.equal(edited.actualCheckOutChangeReason, 'quên bấm');
  const early = u.buildCheckOut({ ...pre, isEarlyDeparture: true }, { actual: null, defaultActual: '2026-12-03T10:15', actualReason: '', sameDay: false, earlyReason: ' về sớm ' }, 'r');
  assert.equal(early.earlyDepartureReason, 'về sớm');
  assert.equal(u.buildCheckOut(pre, { actual: null, defaultActual: null, actualReason: '', sameDay: true, earlyReason: 'z' }, 'r').earlyDepartureReason, 'z');
  assert.equal(u.needsEarlyReason({ isEarlyDeparture: false }, false), false);
  assert.equal(u.needsEarlyReason({ isEarlyDeparture: false }, true), true);
  assert.equal(u.stampChanged('2026-12-03T10:15', '2026-12-03T10:15:59'), false);
  assert.equal(u.stampChanged('2026-12-03T10:16', '2026-12-03T10:15'), true);
});

test('Huỷ / NoShow: lý do bắt buộc khi từng hoàn tác Check-in hoặc huỷ đơn tạm giữ của người khác; khoá khi thiếu CancelHoldAny', () => {
  const pre = { reasonRequired: false, isHold: true, isCreator: false };
  assert.equal(u.cancelReasonRequired(pre, 'cancel'), true);
  assert.equal(u.cancelReasonRequired(pre, 'noShow'), false, 'NoShow không áp giới hạn người tạo (R-06-08-29)');
  assert.equal(u.cancelReasonRequired({ ...pre, isCreator: true }, 'cancel'), false);
  assert.equal(u.cancelReasonRequired({ reasonRequired: true, isHold: false, isCreator: true }, 'noShow'), true);
  assert.equal(u.cancelHoldBlocked(pre, 'cancel', false), true);
  assert.equal(u.cancelHoldBlocked(pre, 'cancel', true), false);
  assert.equal(u.cancelHoldBlocked(pre, 'noShow', false), false);
  assert.equal(u.cancelHoldBlocked({ ...pre, isCreator: true }, 'cancel', false), false);
  assert.deepEqual(u.buildCancel({ reservationRoomId: 9, systemDate: '2026-12-03T00:00:00' }, '  ', 'r'), { reservationRoomId: 9, expectedStatus: BOOKED, expectedDate: '2026-12-03', reason: null, requestId: 'r' });
});

test('Phí huỷ: ô tiền bị từ chối KHÔNG là trống (lessons #18); số nguyên dương ≤ trần; Folio chung gửi null; chỉ khi gán CANCEL_FEE và không tạm giữ', () => {
  assert.deepEqual(u.readMoney(null, { moneyInput: true }), { kind: 'bad' });
  assert.deepEqual(u.readMoney(null, null), { kind: 'blank' });
  assert.deepEqual(u.readMoney(1000, null), { kind: 'ok', value: 1000 });
  assert.equal(u.feeIssue(u.readMoney(null, { moneyInput: true })), 'bad');
  assert.equal(u.feeIssue(u.readMoney('', null)), 'required');
  assert.equal(u.feeIssue(u.readMoney(0, null)), 'amount');
  assert.equal(u.feeIssue(u.readMoney(10.5, null)), 'amount');
  assert.equal(u.feeIssue(u.readMoney(9_999_999_999_999, null)), null);
  assert.equal(u.feeIssue(u.readMoney(10_000_000_000_000, null)), 'amount');
  assert.equal(u.feeAllowed({ hasCancelFeeBinding: true, isHold: false }), true);
  assert.equal(u.feeAllowed({ hasCancelFeeBinding: false, isHold: false }), false);
  assert.equal(u.feeAllowed({ hasCancelFeeBinding: true, isHold: true }), false);
  const pre = { reservationRoomId: 9, systemDate: '2026-12-03T00:00:00' };
  assert.deepEqual(u.buildChargeFee(pre, 500000, 0, '2', 'r'), { reservationRoomId: 9, feeAmount: 500000, folioReservationRoomId: null, page: 2, expectedDate: '2026-12-03T00:00:00', requestId: 'r' });
  assert.equal(u.buildChargeFee(pre, 1, 9, 1, 'r').folioReservationRoomId, 9);
});

test('Bill: chỉ dòng khác 0; đích phí: mỗi Folio một lựa chọn + đích mặc định', () => {
  const bills = [{ folioReservationRoomId: 9, folioName: 'Phòng 201', page: 1, balance: 0 }, { folioReservationRoomId: 9, folioName: 'Phòng 201', page: 2, balance: -3000 }, { folioReservationRoomId: null, folioName: 'Chung', page: 1, balance: 50 }];
  assert.deepEqual(u.nonZeroBills(bills).map((b) => b.page), [2, 1]);
  assert.deepEqual(u.nonZeroBills(null), []);
  assert.deepEqual(u.feeTargets({ bills, defaultFolioReservationRoomId: 9 }, 'X'), [{ id: 9, name: 'Phòng 201' }, { id: 0, name: 'Chung' }]);
  assert.deepEqual(u.feeTargets({ bills: [], defaultFolioReservationRoomId: 4 }, 'X'), [{ id: 4, name: 'X' }]);
});

test('Huỷ MỘT phòng-đơn (blocker review #28 đợt 2): chỉ bill khác 0 của Folio CHÍNH phòng-đơn chặn; cọc cấp đơn ở sổ quỹ chung / bill phòng khác KHÔNG chặn (R-06-08-8, DC-16 do GATE-04)', () => {
  const bills = [
    { folioReservationRoomId: null, folioName: 'Folio chung', page: 1, balance: -2_000_000, hasDeposit: true },   // cọc cấp đơn
    { folioReservationRoomId: 11, folioName: 'Phòng 202', page: 1, balance: 350_000, hasDeposit: false },         // phòng khác của đơn
    { folioReservationRoomId: 9, folioName: 'Phòng 201', page: 1, balance: 0, hasDeposit: false },
  ];
  assert.deepEqual(u.blockingBills(bills, 9), [], 'đơn nhiều phòng có cọc cấp đơn ⇒ nút Huỷ phòng 201 MỞ');
  const own = [...bills, { folioReservationRoomId: 9, folioName: 'Phòng 201', page: 2, balance: -100, hasDeposit: false }];
  assert.deepEqual(u.blockingBills(own, 9).map((b) => b.page), [2], 'bill khác 0 của chính Folio phòng-đơn ⇒ khoá');
  assert.deepEqual(u.blockingBills(null, 9), []);
});

test('Nạp lại (lessons #20): ô đã sửa giữ giá trị gõ, ô chưa chạm lấy bản ĐỌC LẠI (kể cả cờ bật / tắt)', () => {
  const current = { isBreakfast: true, note: 'đang gõ', isVisitors: false };
  const reloaded = { isBreakfast: false, note: 'cũ', isVisitors: true };
  assert.deepEqual(u.mergeReloaded(current, reloaded, new Set(['note'])), { isBreakfast: false, note: 'đang gõ', isVisitors: true });
  assert.deepEqual(u.mergeReloaded(current, reloaded, new Set()), reloaded);
});
