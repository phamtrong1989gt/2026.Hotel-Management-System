// =============================================================================
// room-plan-snapshot.test.mjs — test HÀNH VI «vào lại Sơ đồ phòng thấy ngay bản lần trước rồi mới cập nhật» (dev 2026-12-10), chạy LỚP THẬT trên máy chủ giả:
//   vẽ ngay khi máy chủ chưa trả · dữ liệu mới thay vào · người / khách sạn khác không thấy · sang ngày hệ thống khác thì bỏ · quá 15 phút thì bỏ ·
//   tên / điện thoại khách KHÔNG xuống sessionStorage · lưới đang lọc không đè bản chụp.
//   Chạy: `node --test scripts/tests/room-plan-snapshot.test.mjs`.
// =============================================================================

import test from 'node:test';
import assert from 'node:assert/strict';
import { browserStore, room, rp, rxjs, world } from './_rp-harness.mjs';

const BAR = {
  reservationRoomId: 1, reservationId: 1, status: 1, rentalType: 0, checkInTime: '2026-03-10T14:00:00', checkOutTime: '2026-03-11T12:00:00',
  bookingReference: 'BK001', bookingName: 'Đoàn ông An', ordererFullName: 'Nguyễn Văn An', ordererPhone: '0900000000', partnerName: 'Công ty X', needsReassign: false,
};
const rooms = () => [room(101, { bars: [BAR], decidingOrdererName: 'Nguyễn Văn An' }), room(102)];

/** Trang đầu: nạp xong rồi rời đi. */
function visited(opts = {}) {
  const first = world({ rooms: rooms(), ...opts }).start();
  assert.equal(first.st.allRooms().length, 2);
  first.dispose();
  return first;
}

/** Máy chủ trả lời lượt đang treo. */
function answer(page) {
  const gate = page.server.hold;
  page.server.hold = null;
  gate.next();
  gate.complete();
}

/** Trang vào lại, máy chủ còn đang treo GetSummary. */
function again(first, opts = {}) {
  const next = world({ rooms: rooms(), saved: first.saved, ...opts });
  next.st.context = null;
  next.server.hold = new rxjs.Subject();
  return next;
}

test('vào lại trang: phòng hiện NGAY khi máy chủ chưa trả, rồi dữ liệu mới thay vào', (t) => {
  const first = visited();
  const next = again(first);
  t.after(() => next.dispose());
  next.server.rooms[1].status = 1;
  next.loader.loadContext();
  assert.equal(next.st.pageState, 'ready');
  assert.equal(next.st.firstLoading, false, 'không khung xương');
  assert.equal(next.st.allRooms().length, 2);
  assert.equal(next.st.roomById(102).status, 0, 'đang là bản cũ');
  assert.match(next.st.updatedText, /^\d\d:\d\d:\d\d$/, 'có giờ của bản đang xem');
  answer(next);
  assert.equal(next.st.roomById(102).status, 1, 'đã thay bằng dữ liệu mới');
});

test('người khác / khách sạn khác ⇒ không thấy bản chụp', (t) => {
  const first = visited();
  const other = again(first);
  t.after(() => other.dispose());
  other.host.roleContext.currentDepartment = 8;
  other.loader.loadContext();
  assert.equal(other.st.allRooms().length, 0);
  assert.equal(other.st.firstLoading, true);

  const user = again(first);

  t.after(() => user.dispose());
  user.host.roleContext.accountInfo = { id: 2 };
  user.loader.loadContext();
  assert.equal(user.st.allRooms().length, 0);
});

test('sang ngày hệ thống khác ⇒ bỏ bản chụp, dựng lại theo ngày mới', (t) => {
  const first = visited();
  const next = again(first);
  t.after(() => next.dispose());
  next.server.systemDate = '2026-03-11';
  next.loader.loadContext();
  assert.equal(next.st.systemDate, '2026-03-11');
  assert.equal(next.st.allRooms().length, 0, 'không giữ lưới của ngày cũ');
  answer(next);
  assert.equal(next.st.allRooms().length, 2);
});

test('bản chụp quá 15 phút ⇒ không vẽ', (t) => {
  const first = visited();
  const real = Date.now;
  t.after(() => { Date.now = real; });
  Date.now = () => real() + 16 * 60_000;
  const next = again(first);
  t.after(() => next.dispose());
  next.loader.loadContext();
  assert.equal(next.st.allRooms().length, 0);
});

test('tên và điện thoại khách không ghi xuống trình duyệt; sau F5 vẫn vẽ được phòng', (t) => {
  visited();
  const text = [...browserStore.texts.values()].join('');
  assert.match(text, /BK001/);
  for (const secret of ['Đoàn ông An', 'Nguyễn Văn An', '0900000000']) assert.ok(!text.includes(secret), secret);
  // F5 = bản chụp MỚI trong bộ nhớ, chỉ còn bản dưới trình duyệt.
  const { RoomPlanSnapshot } = rp('room-plan.snapshot');
  const next = again({ saved: new RoomPlanSnapshot() });
  t.after(() => next.dispose());
  next.loader.loadContext();
  assert.equal(next.st.allRooms().length, 2);
  assert.equal(next.st.roomById(101).bars[0].ordererFullName, null);
  assert.equal(next.st.roomById(101).bars[0].partnerName, 'Công ty X');
  answer(next);
  assert.equal(next.st.roomById(101).bars[0].ordererFullName, 'Nguyễn Văn An', 'dữ liệu mới bù tên');
});

test('lưới đang lọc không đè bản chụp mặc định', (t) => {
  const first = world({ rooms: rooms() }).start();
  t.after(() => first.dispose());
  first.host.form.patchValue({ roomTypeIds: [99] });
  first.loader.reload(true);
  assert.equal(first.st.allRooms().length, 0);
  first.dispose();
  const next = again(first);
  t.after(() => next.dispose());
  next.loader.loadContext();
  assert.equal(next.st.allRooms().length, 2);
});

test('GetContext bị từ chối sau khi vẽ bản chụp ⇒ màn lỗi, không để dữ liệu cũ', (t) => {
  const first = visited();
  const next = again(first);
  t.after(() => next.dispose());
  next.server.service.getContext = () => rxjs.of({ status: false, message: 'không có quyền' });
  next.loader.loadContext();
  assert.equal(next.st.pageState, 'error');
  assert.equal(next.st.allRooms().length, 0);
});
