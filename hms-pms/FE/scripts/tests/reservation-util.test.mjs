// =============================================================================
// reservation-util.test.mjs — canh HÀM THUẦN của module Đặt phòng (src/app/features/main/reservation/reservation.util.ts, #28 đợt 1):
//   (1) ô Tìm kiếm ≥ 2 ký tự, khoảng ngày đủ hai đầu / không đảo / ≤ 366 ngày (R-06-01-5, -7); (2) nút Xếp phòng / Check-in / Khách theo trạng thái + hộp chỉ đọc (R-06-03-3, R-06-05-3, R-06-09-4);
//   (3) lệnh gán phòng / Check-in LUÔN đủ trường (lessons #13) + dấu nội dung bỏ requestId; (4) kết cục lệnh ghi; (5) lần chờ RequestId mô phỏng cùng RequestIntent THẬT: mất phản hồi → bấm lại
//   giữ mã, đổi nội dung → mã mới, sau OK → mã mới (lessons #22); (6) dừng sau await khi huỷ trang / hộp lõi mở / khách sạn đổi (lessons #25); (7) khung ngày mặc định, số đêm, vượt tồn, CF-10.
//   Giới hạn nói thẳng: KHÔNG dựng component / gọi BE. Đột biến thử trên BẢN SAO: đặt `RESERVATION_FE_DIR` (thư mục module).
//   Chạy: `node --test scripts/tests/reservation-util.test.mjs`.
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { join } from 'node:path';
import { APP, loadTs } from './_ts-loader.mjs';

const DIR = process.env.RESERVATION_FE_DIR || join(APP, 'features', 'main', 'reservation');
let u;
let intentMod;
const cleanups = [];

before(async () => {
  const util = await loadTs(join(DIR, 'reservation.util.ts'));
  const model = await loadTs(join(DIR, 'reservation.model.ts'));
  const intent = await loadTs(join(APP, 'features', 'shared', 'request-intent.util.ts'));
  u = util.mod;
  intentMod = intent.mod;
  cleanups.push(util.cleanup, model.cleanup, intent.cleanup);
});
after(() => cleanups.forEach((c) => c?.()));

test('Từ khoá: 1 ký tự chưa tìm, 2 ký tự mới tìm, quá 100 là lỗi', () => {
  assert.deepEqual(u.checkKeyword(' a '), { keyword: null, error: null });
  assert.deepEqual(u.checkKeyword(' ha '), { keyword: 'ha', error: null });
  assert.equal(u.checkKeyword('x'.repeat(101)).error, 'tooLong');
  assert.equal(u.checkKeyword(null).keyword, null);
});

test('Khoảng ngày: đủ hai đầu, không đảo, tối đa 366 ngày tính cả hai đầu', () => {
  assert.equal(u.checkRange(null, null), null);
  assert.equal(u.checkRange('2026-01-01', null), 'incomplete');
  assert.equal(u.checkRange(null, '2026-01-01'), 'incomplete');
  assert.equal(u.checkRange('2026-01-02', '2026-01-01'), 'reversed');
  assert.equal(u.checkRange('2026-01-01', '2027-01-01'), null, '366 ngày tính cả hai đầu');
  assert.equal(u.checkRange('2026-01-01', '2027-01-02'), 'tooLong');
});

test('Nút theo trạng thái: Xếp phòng / Check-in chỉ trên Booked; khách trên Booked hoặc Checkin; hộp chỉ đọc khoá hết', () => {
  const booked = { status: 1 }; const checkin = { status: 3 }; const checkout = { status: 4 };
  assert.equal(u.canAssign(booked, false), true);
  assert.equal(u.canAssign(checkin, false), false, 'Checkin dùng Đổi phòng (đợt sau), không xếp phòng');
  assert.equal(u.canCheckIn(booked, false), true);
  assert.equal(u.canCheckIn(checkin, false), false);
  assert.equal(u.canManageGuests(booked, false), true);
  assert.equal(u.canManageGuests(checkin, false), true);
  assert.equal(u.canManageGuests(checkout, false), false);
  assert.equal(u.canAssign(booked, true), false, 'đơn chỉ đọc khoá mọi nút ghi');
  assert.equal(u.isReadOnlyStatus(1), false);
  assert.equal(u.isReadOnlyStatus(3), false);
  assert.equal(u.isReadOnlyStatus(4), true);
  assert.equal(u.isReadOnlyStatus(2), true);
});

test('Lệnh gán phòng LUÔN đủ trường: ExpectedStatus Booked, ExpectedRoomId trống khi gán lần đầu', () => {
  const first = u.buildAssignPayload({ id: 7, roomId: null }, 12, 'r1');
  assert.deepEqual(Object.keys(first).sort(), ['expectedRoomId', 'expectedStatus', 'requestId', 'reservationRoomId', 'roomId']);
  assert.equal(first.expectedStatus, 1);
  assert.equal(first.expectedRoomId, null, 'null — KHÔNG bỏ trường');
  assert.equal(u.buildAssignPayload({ id: 7, roomId: 201 }, 12, 'r1').expectedRoomId, 201);
});

test('Lệnh Check-in LUÔN đủ trường kể cả bool; danh sách đồng ý khử trùng', () => {
  const p = u.buildCheckInPayload({ id: 7, roomId: 201 }, '2026-11-21', false, [5, 5, 6], 'r1');
  assert.deepEqual(Object.keys(p).sort(), ['acknowledgedWarnings', 'actualCheckInTime', 'consentCustomerIds', 'expectedDate', 'expectedRoomId', 'expectedStatus', 'requestId', 'reservationRoomId']);
  assert.equal(p.acknowledgedWarnings, false);
  assert.deepEqual(p.consentCustomerIds, [5, 6]);
  assert.equal(p.expectedDate, '2026-11-21');
});

test('Dấu nội dung bỏ requestId và không phụ thuộc thứ tự khoá', () => {
  assert.equal(u.fingerprintOf({ a: 1, b: 2, requestId: 'x' }), u.fingerprintOf({ b: 2, a: 1, requestId: 'y' }));
  assert.notEqual(u.fingerprintOf({ roomId: 1 }), u.fingerprintOf({ roomId: 2 }));
});

test('Kết cục lệnh ghi: ERR-DUP là thành công, ERR-STATE / ERR-DAY nạp lại, ERR-ROOM chọn phòng khác', () => {
  assert.equal(u.outcomeKind(true, '', ''), 'ok');
  assert.equal(u.outcomeKind(true, 'ERR-DUP', ''), 'dup');
  assert.equal(u.outcomeKind(false, 'ERR-STATE', ''), 'state');
  assert.equal(u.outcomeKind(false, 'ERR-BUSY', ''), 'busy');
  assert.equal(u.outcomeKind(false, 'ERR-DAY', ''), 'day');
  assert.equal(u.outcomeKind(false, 'ERR-ROOM', ''), 'room');
  assert.equal(u.outcomeKind(false, '', 'RoomId'), 'field');
  assert.equal(u.outcomeKind(false, 'THIEU_KHACH', ''), 'blocked');
  assert.equal(u.outcomeKind(false, '', ''), 'other');
});

test('Dừng sau await: màn huỷ / hộp «bỏ thay đổi» mở / khách sạn đổi', () => {
  assert.equal(u.mustStop(false, 1, 1, false), false);
  assert.equal(u.mustStop(true, 1, 1, false), true);
  assert.equal(u.mustStop(false, 1, 1, true), true);
  assert.equal(u.mustStop(false, 1, 2, false), true);
});

test('RequestIntent THẬT: mất phản hồi giữ mã; đổi nội dung ở hộp đang mở KHÔNG sinh mã mới; sau OK mã mới (lessons #22)', () => {
  const store = new Map();
  const storage = { getItem: (k) => store.get(k) ?? null, setItem: (k, v) => store.set(k, v), removeItem: (k) => store.delete(k) };
  const key = intentMod.pendingKey('reservation', 1, 2, 'assign:7');
  const intent = new intentMod.RequestIntent(storage, key);
  const fp = u.fingerprintOf(u.buildAssignPayload({ id: 7, roomId: null }, 12, ''));
  const first = intent.next(fp);
  const again = intent.next(fp);   // bấm lại / tải lại sau khi mất phản hồi
  assert.equal(again.requestId, first.requestId, 'giữ mã khi chưa có kết quả');
  const other = intent.next(u.fingerprintOf(u.buildAssignPayload({ id: 7, roomId: null }, 13, '')));   // cùng hộp, đổi phòng
  assert.equal(other.requestId, first.requestId, 'hộp đang mở giữ mã dù đổi nội dung (không ghi hai phiếu — lessons #22)');
  intent.settle(other.requestId);
  assert.notEqual(intent.next(fp).requestId, other.requestId, 'sau OK ⇒ mã mới');
});

test('Khung ngày mặc định, số đêm, vượt tồn, CF-10', () => {
  assert.deepEqual(u.defaultStay('2026-11-21', '14:00', '12:00'), { checkIn: '2026-11-21T14:00', checkOut: '2026-11-22T12:00' });
  assert.equal(u.nightsBetween(0, '2026-11-21T14:00', '2026-11-23T12:00'), 2);
  assert.equal(u.nightsBetween(1, '2026-11-21T09:00', '2026-11-21T11:00'), 0, 'thuê giờ = 0 đêm');
  assert.equal(u.overbookCount(3, 2), 1);
  assert.equal(u.overbookCount(2, 2), null);
  assert.equal(u.overbookCount(2, -1), 3, 'Tồn có thể âm');
  assert.equal(u.exceedsRoomLimit(100, 100), false, 'đúng CF-10 vẫn tạo được');
  assert.equal(u.exceedsRoomLimit(101, 100), true);
  assert.equal(u.statusKey(3), 'checkin');
  assert.equal(u.statusKey(null), 'unknown');
});

test('Dấu lệnh KHÔNG chứa dữ liệu cá nhân (họ tên, số giấy tờ, điện thoại, email, địa chỉ, ngày sinh) — chỉ băm (A-109)', () => {
  const payload = {
    fullName: 'Nguyễn Văn An', identificationCard: '079123456789', phone: '0903111222', email: 'an@example.vn', address: '12 Lê Lợi', birthday: '1990-01-02', ordererPhone: '0903111222', requestId: 'x',
  };
  const stamp = u.fingerprintOf(payload);
  for (const secret of ['Nguyễn', '079123456789', '0903111222', 'an@example.vn', 'Lê Lợi', '1990-01-02']) assert.ok(!stamp.includes(secret), `dấu không chứa ${secret}`);
  assert.match(stamp, /^fp:[0-9a-f]{14}$/);
  assert.equal(stamp, u.fingerprintOf({ ...payload, requestId: 'y' }), 'cùng nội dung ⇒ cùng dấu');
  assert.notEqual(stamp, u.fingerprintOf({ ...payload, phone: '0903111223' }), 'đổi một ký tự ⇒ dấu khác (đổi nội dung vẫn nhận ra)');
});

test('ERR-DUP chỉ là «đúng lần đang làm» khi cùng nội dung + bản ghi trả khớp; đổi phòng sau mất phản hồi ⇒ KHÔNG coi là thành công (isSameDuplicate)', () => {
  const store = new Map();
  const storage = { getItem: (k) => store.get(k) ?? null, setItem: (k, v) => store.set(k, v), removeItem: (k) => store.delete(k) };
  const make = (scope) => new intentMod.RequestIntent(storage, intentMod.pendingKey('reservation', 1, 2, scope));   // mỗi ca một khoá: RequestIntent giữ bộ nhớ phiên theo khoá
  const fpA = u.fingerprintOf(u.buildAssignPayload({ id: 7, roomId: null }, 12, ''));
  const fpB = u.fingerprintOf(u.buildAssignPayload({ id: 7, roomId: null }, 13, ''));

  const same = make('dup-same');
  same.next(fpA);                       // lần 1 mất phản hồi
  const retry = same.next(fpA);         // bấm lại cùng nội dung
  assert.equal(u.dupAccepted(retry, true), true, 'cùng hộp, cùng nội dung, bản ghi khớp ⇒ thành công');
  assert.equal(u.dupAccepted(retry, false), false, 'bản ghi trả KHÔNG khớp phòng đã chọn ⇒ không báo thành công');

  const changed = make('dup-changed');
  changed.next(fpA);                    // gửi phòng 12, mất phản hồi
  const afterChange = changed.next(fpB);// người dùng đổi sang phòng 13 rồi bấm lại — vẫn mã cũ
  assert.equal(afterChange.sameContent, false);
  assert.equal(u.dupAccepted(afterChange, true), false, 'đổi phòng sau mất phản hồi: ERR-DUP KHÔNG được báo «đã lưu» cho phòng 13');

  const reloaded = new intentMod.RequestIntent(storage, intentMod.pendingKey('reservation', 9, 9, 'dup-reload'));
  assert.equal(u.dupAccepted(reloaded.next(fpA), true), false, 'lần đầu của hộp mới (chưa tự gửi trước đó) ⇒ không tự coi là đúng lần đang làm');
});
