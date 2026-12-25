// =============================================================================
// room-plan-util.test.mjs — hàm THUẦN của Sơ đồ phòng (#29, F-05-01 / 02 / 04): dải ngày + nút ‹ ›, ô đếm ⇒ tham số GetRooms, trạng thái ô Lịch (thanh đơn / khoá / quá khứ / trống),
//   (chọn ngày: `room-plan-selection.util.test.mjs`), khung giờ hộp M5, kiểm form + lệnh K02 ĐỦ trường, dấu nội dung không chứa dữ liệu cá nhân, phân loại phản hồi.
//   Chạy: `node --test scripts/tests/room-plan-util.test.mjs`. Đột biến trên BẢN SAO: đặt `ROOM_PLAN_DIR` (thư mục module).
// =============================================================================

import test, { after } from 'node:test';
import assert from 'node:assert/strict';
import { cpSync, mkdtempSync, readFileSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { APP, loadTs } from './_ts-loader.mjs';

const DIR = process.env.ROOM_PLAN_DIR || join(APP, 'features', 'main', 'room-plan');
const { mod, cleanup } = await loadTs(join(DIR, 'room-plan.util.ts'));
after(cleanup);

const bar = (over = {}) => ({
  reservationRoomId: 1, reservationId: 10, status: 1, rentalType: 0, checkInTime: '2026-12-03T14:00:00', checkOutTime: '2026-12-05T12:00:00', bookingReference: 'BK-1',
  onlineCode: null, bookingName: null, ordererFullName: 'A', ordererPhone: '090', partnerName: 'Khách lẻ', colorVisitors: null, needsReassign: false, ...over,
});
const room = (over = {}) => ({ id: 1, code: '101', bars: [], blockSpans: [], outOfSetReason: null, ...over });
/** Bản nháp của hộp: giá trị ô (tên ô của «Thêm mới») + từng phòng; hai phòng đưa vào KHÔNG theo thứ tự Id. */
const draft = (values = {}, rooms = null) => ({
  values: {
    rentalType: 0, checkInTime: '2026-12-03T14:00', checkOutTime: '2026-12-05T12:00', partnerGroupId: 4, partnerId: 5, paymentId: 3, bookingStatusId: null, onlineCode: '', isBreakfast: false,
    isVisitors: false, bookingName: ' Đoàn A ', isHold: false, holdUntil: null, note: '', ordererCustomerId: null, ordererFullName: ' Nguyễn A ', ordererPhone: '0901', ordererEmail: '',
    depositAmount: null, depositServiceId: 7, depositPaymentRef: 'CK-1', ...values,
  },
  rooms: rooms ?? [{ roomId: 9, guests: 4, manual: null }, { roomId: 3, guests: 1, manual: { price: 700000, reason: ' Khách quen ' } }],
});

test('Dải ngày 7 / 15 / 31 từ ngày đầu, qua tháng / năm; nút ‹ › lùi tiến MỘT khoảng xem rồi kẹp D ± 366 (R-05-01-18)', () => {
  assert.deepEqual(mod.dayRange('2026-12-30', 3), ['2026-12-30', '2026-12-31', '2027-01-01']);
  assert.equal(mod.dayRange('2026-12-01', 31).length, 31);
  assert.deepEqual(mod.dayRange('2026-12-01', 0), []);
  const ctx = { minFromDate: '2025-12-01T00:00:00', maxFromDate: '2027-12-02T00:00:00' };
  assert.equal(mod.shiftFrom('2026-12-01', 7, 1, ctx), '2026-12-08');
  assert.equal(mod.shiftFrom('2026-12-01', 31, -1, ctx), '2026-10-31');
  assert.equal(mod.shiftFrom('2025-12-05', 31, -1, ctx), '2025-12-01', 'kẹp cận dưới');
  assert.equal(mod.shiftFrom('2027-12-01', 31, 1, ctx), '2027-12-02', 'kẹp cận trên');
  assert.equal(mod.isAllowedDays(15), true);
  assert.equal(mod.isAllowedDays(14), false);
  assert.equal(mod.isWeekend('2026-12-05'), true, 'Thứ Bảy');
  assert.equal(mod.isWeekend('2026-12-07'), false);
});

test('Ô đếm ⇒ tham số GetRooms: nền HỢP (đủ năm ⇒ vắng), buồng phòng HỢP, Cần dọn gấp GIAO; Lịch chỉ ô Bẩn; không ô nền ⇒ không gọi (R-05-01-26, R-05-02-18)', () => {
  const t = mod.defaultTiles();
  assert.deepEqual(mod.tileParams(t, false), { baseStatuses: null, housekeepingStatuses: [], urgentOnly: false });
  assert.deepEqual(mod.tileParams({ ...t, occupied: false, dueOut: false }, false).baseStatuses, [0, 2, 3]);
  const board = { ...t, dirty: true, inspected: true, urgentClean: true };
  assert.deepEqual(mod.tileParams(board, false), { baseStatuses: null, housekeepingStatuses: [0, 3], urgentOnly: true });
  assert.deepEqual(mod.tileParams(board, true), { baseStatuses: null, housekeepingStatuses: [0], urgentOnly: false }, 'Lịch: chỉ Bẩn, không Cần dọn gấp');
  const none = { ...t, vacant: false, occupied: false, reserved: false, outOfOrder: false, dueOut: false };
  assert.equal(mod.tileParams(none, false), null);
  assert.equal(mod.buildRoomsQuery(mod.filterQuery({}, false), none, { floorId: 1, outOfSet: false }, 1, 50, null), null);
  const na35 = mod.outOfOrderOnlyTiles();
  assert.deepEqual(mod.tileParams(na35, false).baseStatuses, [3], 'mở từ NA-35: chỉ Hỏng');
  assert.equal(mod.toggleTile(t, 'dirty').dirty, true);
  assert.equal(t.dirty, false, 'toggle trả bản MỚI');
  assert.equal(mod.tileCount({ vacant: 4, total: 9 }, 'total'), 9);
  assert.equal(mod.tileCount(null, 'vacant'), 0);
});

test('Truy vấn GetRooms: nhóm tầng / ngoài tập, trang kẹp ≤ 50, Lịch gửi FromDate + Days; bộ lọc Lịch bỏ khu / tầng / mã đặt phòng', () => {
  const filter = mod.filterQuery({ roomTypeIds: [1, '2', 0, null], zoneIds: [3], floorIds: [4], bookingReference: ' BK ' }, false);
  assert.deepEqual(filter, { roomTypeIds: [1, 2], zoneIds: [3], floorIds: [4], bookingReference: 'BK' });
  assert.deepEqual(mod.filterQuery({ zoneIds: [3], bookingReference: 'BK' }, true), { roomTypeIds: [], zoneIds: [], floorIds: [], bookingReference: null });
  const q = mod.buildRoomsQuery(filter, mod.defaultTiles(), { floorId: 7, outOfSet: false }, 0, 500, { fromDate: '2026-12-01', days: 15 });
  assert.equal(q.floorId, 7);
  assert.equal(q.outOfSet, false);
  assert.equal(q.pageIndex, 1);
  assert.equal(q.pageSize, 50);
  assert.equal(q.fromDate, '2026-12-01');
  assert.equal(q.days, 15);
  const out = mod.buildRoomsQuery(filter, mod.defaultTiles(), { floorId: 7, outOfSet: true }, 2, 50, null);
  assert.equal(out.floorId, null);
  assert.equal(out.outOfSet, true);
  assert.equal(out.fromDate, null);
  assert.deepEqual(mod.toHttpParams({ a: [1, 2], b: [], c: null, d: '', e: 0, f: false }), { a: [1, 2], e: 0, f: false });
  assert.equal(mod.bookingRefError(''), null);
  assert.equal(mod.bookingRefError('B'), 'bookingRefShort');
  assert.equal(mod.bookingRefError('x'.repeat(21)), 'bookingRefLong');
  assert.equal(mod.bookingRefError('BK-20'), null);
});

test('Ô Lịch: thanh thuê ngày phủ các ĐÊM [nhận, trả), thuê giờ phủ ngày nhận; Checkin thắng Booked; khoá nửa mở; trước D / ngoài tập không chọn được', () => {
  const r = room({ bars: [bar()] });
  assert.equal(mod.cellOf(r, '2026-12-02', '2026-12-01').kind, 'free');
  assert.equal(mod.cellOf(r, '2026-12-03', '2026-12-01').kind, 'bar');
  assert.equal(mod.cellOf(r, '2026-12-03', '2026-12-01').barStart, true);
  assert.equal(mod.cellOf(r, '2026-12-04', '2026-12-01').barStart, false);
  assert.equal(mod.cellOf(r, '2026-12-05', '2026-12-01').kind, 'free', 'ngày trả không phải đêm ở');
  const hour = room({ bars: [bar({ rentalType: 1, checkInTime: '2026-12-03T09:00', checkOutTime: '2026-12-03T12:00' })] });
  assert.equal(mod.cellOf(hour, '2026-12-03', '2026-12-01').kind, 'bar');
  assert.equal(mod.cellOf(hour, '2026-12-04', '2026-12-01').kind, 'free');
  const both = room({ bars: [bar({ status: 1, bookingReference: 'B' }), bar({ status: 3, bookingReference: 'C' })] });
  assert.equal(mod.cellOf(both, '2026-12-03', '2026-12-01').bar.bookingReference, 'C', 'Checkin thắng Booked');
  const blocked = room({ blockSpans: [{ blockId: 1, type: 0, reason: 'x', startDate: '2026-12-02', effectiveFrom: '2026-12-02T00:00:00', effectiveTo: '2026-12-04T00:00:00', isOverdue: false }] });
  assert.equal(mod.cellOf(blocked, '2026-12-02', '2026-12-01').kind, 'block');
  assert.equal(mod.cellOf(blocked, '2026-12-03', '2026-12-01').kind, 'block');
  assert.equal(mod.cellOf(blocked, '2026-12-04', '2026-12-01').kind, 'free', 'nửa mở: ngày EffectiveTo đã hết khoá');
  const open = room({ blockSpans: [{ blockId: 1, type: 1, reason: 'x', startDate: '2026-12-02', effectiveFrom: '2026-12-02', effectiveTo: null, isOverdue: true }] });
  assert.equal(mod.cellOf(open, '2027-06-01', '2026-12-01').kind, 'block', 'EffectiveTo trống = chưa kết thúc');
  assert.equal(mod.cellOf(room(), '2026-11-30', '2026-12-01').kind, 'past');
  assert.equal(mod.cellOf(room(), '2026-12-01', '2026-12-01').bookable, true, 'ngày nhận = D đặt được');
  assert.equal(mod.cellOf(room({ outOfSetReason: 0 }), '2026-12-02', '2026-12-01').bookable, false, 'ngoài tập cho thuê (R-05-04-36)');
  assert.equal(mod.cellOf(room(), '2026-12-02', null).kind, 'past', 'chưa có D ⇒ không ô nào chọn được');
});

test('Khung giờ hộp M5: theo ngày = ngày ô đầu + giờ chuẩn nhận → ngày SAU ô cuối + giờ chuẩn trả; theo giờ = giờ hiện tại (ô đầu = D) hoặc giờ chuẩn, + 1 giờ (OQ-M05-038)', () => {
  const days = ['2026-12-01', '2026-12-02', '2026-12-03'];
  const now = new Date(2026, 11, 1, 23, 37, 42);
  assert.deepEqual(mod.stayOf(days, { start: 0, end: 1 }, 0, '2026-12-01', '13:00:00', '11:30', now), { checkIn: '2026-12-01T13:00', checkOut: '2026-12-03T11:30' });
  assert.deepEqual(mod.stayOf(days, { start: 2, end: 2 }, 0, '2026-12-01', null, null, now), { checkIn: '2026-12-03T14:00', checkOut: '2026-12-04T12:00' });
  assert.deepEqual(mod.stayOf(days, { start: 0, end: 0 }, 1, '2026-12-01', '14:00', '12:00', now), { checkIn: '2026-12-01T23:37', checkOut: '2026-12-02T00:37' }, 'qua nửa đêm');
  assert.deepEqual(mod.stayOf(days, { start: 1, end: 2 }, 1, '2026-12-01', '14:00', '12:00', now), { checkIn: '2026-12-02T14:00', checkOut: '2026-12-02T15:00' });
  assert.equal(mod.stayOf(days, { start: 5, end: 6 }, 0, '2026-12-01', null, null, now), null);
  assert.equal(mod.toStamp(new Date(2026, 0, 2, 3, 4)), '2026-01-02T03:04');
  assert.equal(mod.toStamp('2026-01-02 03:04:05'), '2026-01-02T03:04');
  // Mốc đã tính ⇒ giá trị các ô của form (ngày là Date, giờ là «HH:mm», số giờ làm tròn LÊN, tối thiểu 1)
  assert.deepEqual(mod.stayParts({ checkIn: '2026-12-01T14:00', checkOut: '2026-12-03T12:00' }), { stayFrom: new Date(2026, 11, 1), timeIn: '14:00', stayTo: new Date(2026, 11, 3), timeOut: '12:00', stayHours: 46 });
  assert.equal(mod.stayParts({ checkIn: '2026-12-01T22:00', checkOut: '2026-12-02T00:00' }).stayHours, 2, 'đoạn giờ kết thúc 00:00 hôm sau');
  assert.equal(mod.stayParts({ checkIn: '2026-12-01T09:15', checkOut: '2026-12-01T11:45' }).stayHours, 3, 'lẻ phút ⇒ làm tròn lên');
  assert.equal(mod.stayParts({ checkIn: '2026-12-01T09:00', checkOut: '2026-12-01T09:00' }).stayHours, 1);
});

test('Vướng KHÔNG thuộc ô của hộp M5 (khoá nút lưu): chưa có ngày hệ thống · chưa chọn phòng · vượt CF-10', () => {
  assert.equal(mod.createBlockKey([1, 2], 10, '2026-12-01'), null);
  assert.equal(mod.createBlockKey([1], 10, null), 'noSystemDate');
  assert.equal(mod.createBlockKey([], 10, '2026-12-01'), 'noRooms');
  assert.equal(mod.createBlockKey([1, 2], 1, '2026-12-01'), 'roomLimit', 'CF-10 = 1 mà chọn 2 phòng');
});

/** Lệnh K02: trả danh sách điều sai (rỗng = đúng) — dùng cho cả bản thật lẫn bản đột biến. */
function commandProblems(m) {
  const bad = [];
  const eq = (label, got, want) => { try { assert.deepEqual(got, want); } catch { bad.push(`${label}: ${JSON.stringify(got)} ≠ ${JSON.stringify(want)}`); } };
  const cmd = m.buildCreateCommand(draft(), 'rq-1');
  eq('ĐỦ trường (lessons #13)', Object.keys(cmd).sort(), [
    'bookingName', 'bookingStatusId', 'checkInTime', 'checkOutTime', 'depositAmount', 'depositPaymentRef', 'depositServiceId', 'holdUntil', 'isBreakfast', 'isHold', 'isVisitors', 'note', 'onlineCode',
    'ordererCustomerId', 'ordererEmail', 'ordererFullName', 'ordererPhone', 'partnerGroupId', 'partnerId', 'paymentId', 'rentalType', 'requestId', 'roomIds', 'rooms',
  ]);
  eq('cắt khoảng trắng', [cmd.ordererFullName, cmd.bookingName, cmd.ordererEmail, cmd.bookingStatusId, cmd.requestId], ['Nguyễn A', 'Đoàn A', null, null, 'rq-1']);
  eq('phòng theo Id tăng dần', cmd.roomIds, [3, 9]);
  eq('số khách + giá tay đi theo ĐÚNG phòng', cmd.rooms, [
    { roomId: 3, adults: 1, useManualPrice: true, manualPrice: 700000, manualPriceReason: 'Khách quen' },
    { roomId: 9, adults: 4, useManualPrice: false, manualPrice: null, manualPriceReason: null },
  ]);
  eq('số khách trống ⇒ null, 0 giữ 0', m.buildCreateCommand(draft({}, [{ roomId: 1, guests: '', manual: null }, { roomId: 2, guests: 0, manual: null }]), 'x').rooms.map((r) => r.adults), [null, 0]);
  eq('không nhập tiền cọc ⇒ không phương thức / mã', [cmd.depositAmount, cmd.depositServiceId, cmd.depositPaymentRef], [null, null, null]);
  const deposit = m.buildCreateCommand(draft({ depositAmount: 500000 }), 'x');
  eq('có tiền cọc ⇒ đủ ba trường', [deposit.depositAmount, deposit.depositServiceId, deposit.depositPaymentRef], [500000, 7, 'CK-1']);
  eq('không tạm giữ ⇒ không hạn', m.buildCreateCommand(draft({ isHold: false, holdUntil: '2026-12-02T10:00' }), 'x').holdUntil, null);
  const hold = m.buildCreateCommand(draft({ isHold: true, holdUntil: '2026-12-02T10:00', ordererCustomerId: 12, isVisitors: true }), 'x');
  eq('tạm giữ + gắn hồ sơ + khách đoàn', [hold.isHold, hold.holdUntil, hold.ordererCustomerId, hold.isVisitors, hold.partnerGroupId], [true, '2026-12-02T10:00', 12, true, 4]);
  const hour = m.buildCreateCommand(draft({ rentalType: 1 }), 'x');
  eq('thuê giờ không gửi giá tay', hour.rooms.map((r) => [r.useManualPrice, r.manualPrice, r.manualPriceReason]), [[false, null, null], [false, null, null]]);
  const sent = [{ roomId: 3 }, { roomId: 9 }];
  eq('lỗi số khách về đúng phòng', m.roomErrorTarget('Rooms[1].Adults', sent), { roomId: 9, control: 'guests' });
  eq('lỗi giá tay về đúng phòng', m.roomErrorTarget('Rooms[0].ManualPriceReason', sent), { roomId: 3, control: 'manualPrice' });
  eq('chỉ số ngoài lệnh / thuộc tính khác / trường chung ⇒ chân hộp', ['Rooms[5].Adults', 'Rooms[0].CheckInTime', 'Rooms', 'PartnerId', null].map((f) => m.roomErrorTarget(f, sent)), [null, null, null, null, null]);
  return bad;
}

test('Lệnh K02 + đích lỗi theo phòng: ĐỦ trường, giá trị riêng đi theo đúng phòng — kèm ca phá', async () => {
  assert.deepEqual(commandProblems(mod), []);
  const src = readFileSync(join(DIR, 'room-plan.util.ts'), 'utf8');
  const mutants = [
    ['bỏ sắp phòng theo Id', '[...d.rooms].sort((a, b) => a.roomId - b.roomId)', '[...d.rooms]'],
    ['thuê giờ vẫn gửi giá tay', 'const manual = hour ? null : r.manual;', 'const manual = r.manual;'],
    ['lỗi luôn về phòng đầu', 'sent[Number(m[1])]', 'sent[0]'],
    ['mọi thuộc tính khác Adults coi là giá tay', '(Adults|UseManualPrice|ManualPrice|ManualPrices|ManualPriceReason)', '(\\w+)'],
  ];
  // Đột biến trên BẢN SAO giữ đúng cây thư mục (util nhập `../reservation/…` và `../../shared/…`) — không đụng mã nguồn.
  for (const [label, from, to] of mutants) {
    assert.equal(src.split(from).length - 1, 1, `mẫu «${label}» phải có đúng một lần — cập nhật test`);
    const dir = mkdtempSync(join(tmpdir(), 'room-plan-mutant-'));
    try {
      const features = join(DIR, '..', '..');
      for (const part of [join('main', 'reservation'), 'shared']) cpSync(join(features, part), join(dir, part), { recursive: true });
      cpSync(DIR, join(dir, 'main', 'room-plan'), { recursive: true });
      writeFileSync(join(dir, 'main', 'room-plan', 'room-plan.util.ts'), src.replace(from, () => to), 'utf8');
      const m = await loadTs(join(dir, 'main', 'room-plan', 'room-plan.util.ts'));
      try { assert.notDeepEqual(commandProblems(m.mod), [], `đột biến «${label}» phải bị bắt`); } finally { m.cleanup(); }
    } finally {
      rmSync(dir, { recursive: true, force: true });
    }
  }
});

test('Lỗi MANUAL_PRICE_FORBIDDEN (quyền giá tay bị thu giữa chừng) ⇒ loại riêng `manualForbidden`, không lẫn vào lỗi chung / lỗi ô', () => {
  assert.equal(mod.MANUAL_PRICE_FORBIDDEN, 'MANUAL_PRICE_FORBIDDEN', 'cùng mã ReservationRules.CodeManualPriceForbidden');
  assert.equal(mod.outcomeKind(false, 'MANUAL_PRICE_FORBIDDEN', ''), 'manualForbidden');
  assert.equal(mod.outcomeKind(false, 'MANUAL_PRICE_FORBIDDEN', 'UseManualPrice'), 'manualForbidden');
  assert.equal(mod.outcomeKind(true, 'OK', ''), 'ok');
  assert.equal(mod.outcomeKind(false, 'ERR-LIMIT', ''), 'blocked');
});

test('Dấu nội dung: bỏ requestId, đổi khi nội dung đổi, KHÔNG chứa nguyên văn họ tên / điện thoại (A-109)', () => {
  const a = mod.buildCreateCommand(draft(), 'r1');
  const b = mod.buildCreateCommand(draft(), 'r2');
  assert.equal(mod.fingerprintOf(a), mod.fingerprintOf(b), 'khác requestId, cùng nội dung ⇒ cùng dấu');
  assert.notEqual(mod.fingerprintOf(a), mod.fingerprintOf(mod.buildCreateCommand(draft({}, [{ roomId: 3, guests: 2, manual: null }, { roomId: 9, guests: 4, manual: null }]), 'r1')));
  const fp = mod.fingerprintOf(a);
  assert.match(fp, /^fp:[0-9a-z]+$/);
  assert.doesNotMatch(fp, /Nguy|0901/);
});

test('Phân loại phản hồi K02: ERR-ROOM / ROOM_OUT_OF_SET ⇒ room (Lịch nạp lại), ERR-BUSY ⇒ busy, ERR-DUP ⇒ dup, lỗi gắn ô ⇒ field; dừng khi khách sạn đổi', () => {
  assert.equal(mod.outcomeKind(true, 'OK', ''), 'ok');
  assert.equal(mod.outcomeKind(true, 'ERR-DUP', ''), 'dup');
  assert.equal(mod.outcomeKind(false, 'ERR-ROOM', ''), 'room');
  assert.equal(mod.outcomeKind(false, 'ROOM_OUT_OF_SET', 'RoomIds'), 'room');
  assert.equal(mod.outcomeKind(false, 'ERR-BUSY', ''), 'busy');
  assert.equal(mod.outcomeKind(false, '', 'OnlineCode'), 'field');
  assert.equal(mod.outcomeKind(false, 'ERR-LIMIT', ''), 'blocked');
  assert.equal(mod.outcomeKind(false, '', ''), 'other');
  assert.equal(mod.mustStop(false, 5, 5, false), false);
  assert.equal(mod.mustStop(false, 5, 6, false), true, 'khách sạn đổi giữa chừng');
  assert.equal(mod.mustStop(false, 5, 5, true), true, 'hộp bỏ thay đổi đang mở');
  assert.equal(mod.mustStop(true, 5, 5, false), true);
  assert.equal(mod.staleRead(false, 3, 4, 1, 1), true, 'lượt cũ');
  assert.equal(mod.staleRead(false, 4, 4, 1, 2), true, 'khách sạn đổi');
  assert.equal(mod.staleRead(false, 4, 4, 1, 1), false);
});

test('Hiển thị: Chưa gán «n + mg», trang phân trang, nhóm khu, nhãn thanh đơn (tooltip tám mục: `room-plan-bar-tip.util.test.mjs`)', () => {
  assert.equal(mod.unassignedText(2, 1), '2 + 1g');
  assert.equal(mod.unassignedText(0, 3), '3g');
  assert.equal(mod.unassignedText(0, 0), '');
  assert.deepEqual(mod.readPage({ data: [{ id: 1 }], totalRecord: 120 }), { items: [{ id: 1 }], total: 120 });
  assert.deepEqual(mod.readPage(null), { items: [], total: 0 });
  const groups = [
    { zoneId: 1, zoneCode: 'A', zoneName: 'Toà A', floorId: 11, floorName: 'T1', floorOrder: 1, roomCount: 10 },
    { zoneId: 1, zoneCode: 'A', zoneName: 'Toà A', floorId: 12, floorName: 'T2', floorOrder: 2, roomCount: 5 },
    { zoneId: 2, zoneCode: 'B', zoneName: 'Toà B', floorId: 21, floorName: 'T1', floorOrder: 1, roomCount: 3 },
  ];
  const zones = mod.zonesOf(groups);
  assert.equal(zones.length, 2);
  assert.equal(zones[0].roomCount, 15);
  assert.equal(mod.barLabel(bar({ bookingName: 'Đoàn VN' }), 'group'), 'Đoàn VN');
  // dev 2026-12-24 chốt review UX D6a: Theo đoàn = tên đặt phòng → tên người đặt → tên đối tác → mã đặt phòng.
  assert.equal(mod.barLabel(bar(), 'group'), 'A');
  assert.equal(mod.barLabel(bar({ ordererFullName: '  ' }), 'group'), 'Khách lẻ');
  assert.equal(mod.barLabel(bar({ ordererFullName: null, partnerName: null }), 'group'), 'BK-1');
  assert.equal(mod.barLabel(bar({ bookingName: 'Đoàn VN' }), 'status'), 'BK-1');
  assert.equal(new Set([0, 1, 2, 3, 4, 5, 6, 7, 8].map((v) => `${mod.displayTone(v).tone}/${mod.displayTone(v).icon}`)).size, 9, 'chín trạng thái phân biệt được (không chỉ bằng màu)');
});

test('CheckRooms: chỉ ROOM_LIMIT ⇒ KHÔNG nạp lại Lịch; phòng bị giữ / khoá / ngoài tập ⇒ nạp lại (review #29)', () => {
  const row = (over) => ({ roomId: 1, code: '101', roomTypeId: 1, guestNumber: 2, bookable: true, reasonCode: null, message: null, ...over });
  assert.equal(mod.needsCalendarReload([row(), row({ bookable: false, reasonCode: 'ROOM_LIMIT' })]), false);
  assert.equal(mod.needsCalendarReload([row({ bookable: false, reasonCode: 'CELL_NOT_BOOKABLE' })]), true);
  assert.equal(mod.needsCalendarReload([row({ bookable: false, reasonCode: 'ROOM_OUT_OF_SET' }), row({ bookable: false, reasonCode: 'ROOM_LIMIT' })]), true);
  assert.equal(mod.needsCalendarReload([row()]), false);
  assert.equal(mod.needsCalendarReload(null), false);
});
