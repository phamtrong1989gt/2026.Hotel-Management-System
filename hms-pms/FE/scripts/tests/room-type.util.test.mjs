// =============================================================================
// room-type.util.test.mjs — canh các HÀM THUẦN của màn Loại phòng (src/app/features/main/room-type/room-type.util.ts).
//   Vì sao: (1) Thêm / Sửa gửi ĐÚNG khoá của lệnh (Thêm không `id`, Sửa có `id`; Mã / Tên đã cắt khoảng trắng; ô số trống ⇒ null để máy chủ từ chối, KHÔNG âm thầm 0 — decisions #6);
//   (2) Thứ tự ĐIỀN SẴN chỉ khi ô còn trống VÀ chưa bị đụng (xoá trắng thì Lưu khoá và KHÔNG điền lại — R-02-04-9), phản hồi lạ ⇒ không điền;
//   (3) helper lõi «đếm trước rồi xác nhận» (fe-patterns §B24) coi MỌI count > 0 là cần hỏi xác nhận, còn loại phòng còn phòng ĐANG Sử dụng (activeCount > 0) luôn bị máy chủ chặn CHILD_ACTIVE (R-02-04-11) nên KHÔNG được hỏi
//   ở M4 — dữ liệu LẠ được trả NGUYÊN để lõi fail-closed; (4) i18n vi / en cùng bộ khoá lá và đủ năm khoá của hai hộp xác nhận (M4 · M6).
//   Nguồn kiểm: room-type.util.ts nạp bằng `typescript.transpileModule` (scripts/tests/_ts-loader.mjs; KHÔNG thêm gói npm, KHÔNG cần Angular / DOM). Giới hạn nói thẳng: chỉ kiểm hàm thuần + tệp i18n — KHÔNG dựng component / gọi BE.
//   Chạy: `npm run check:unit` (thuộc chuỗi `npm run check`) hoặc `node --test scripts/tests/room-type.util.test.mjs`.
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import { APP, loadTs } from './_ts-loader.mjs';

let util;
let cleanup;

before(async () => {
  const u = await loadTs(join(APP, 'features', 'main', 'room-type', 'room-type.util.ts'));
  util = u.mod;
  cleanup = u.cleanup;
});

after(() => cleanup?.());

/** Giá trị thô GIỐNG `form.getRawValue()` của hộp: đủ ô, kể cả `id: 0` của chế độ Thêm. */
const raw = (over = {}) => ({ id: 0, code: '  STD ', name: ' Standard  ', guestNumber: 2, order: 5, status: true, ...over });

/** Danh sách khoá lá của một đối tượng i18n lồng nhau (đường dẫn chấm), đã sắp. */
const leaves = (obj, prefix = '') => Object.entries(obj).flatMap(([k, v]) => (v !== null && typeof v === 'object' ? leaves(v, `${prefix}${k}.`) : [`${prefix}${k}`])).sort();

test('buildSavePayload: Thêm KHÔNG có id, đúng sáu khoá, Mã / Tên đã cắt khoảng trắng', () => {
  const p = util.buildSavePayload(raw(), false);
  assert.deepEqual(Object.keys(JSON.parse(JSON.stringify(p))).sort(), ['code', 'guestNumber', 'isNonLodging', 'name', 'order', 'status']);
  assert.equal(p.isNonLodging, false);
  assert.equal(util.buildSavePayload(raw({ isNonLodging: true }), false).isNonLodging, true);
  assert.equal(p.code, 'STD');
  assert.equal(p.name, 'Standard');
  assert.equal(p.guestNumber, 2);
  assert.equal(p.order, 5);
});

test('buildSavePayload: thân gửi KHÔNG có hotelId dù form / getRawValue có mang (HotelId do máy chủ suy từ vai trò, A-83 — đột biến «thêm hotelId» phải ĐỎ)', () => {
  for (const isEdit of [false, true]) {
    const wire = JSON.parse(JSON.stringify(util.buildSavePayload(raw({ id: 3, hotelId: 5, HotelId: 5 }), isEdit)));
    assert.ok(!('hotelId' in wire) && !('HotelId' in wire), `thân ${isEdit ? 'Sửa' : 'Thêm'} không được có hotelId`);
    assert.deepEqual(Object.keys(wire).sort(), isEdit ? ['code', 'guestNumber', 'id', 'isNonLodging', 'name', 'order', 'status'] : ['code', 'guestNumber', 'isNonLodging', 'name', 'order', 'status']);
  }
});

test('buildSavePayload: Sửa có id; ô số trống / lạ ⇒ null tường minh (không 0), Trạng thái luôn là bool', () => {
  const p = util.buildSavePayload(raw({ id: 9, order: null, guestNumber: '', status: false }), true);
  assert.equal(p.id, 9);
  assert.equal(p.order, null);
  assert.equal(p.guestNumber, null);
  assert.equal(p.status, false);
  const wire = JSON.parse(JSON.stringify(p));
  assert.ok('order' in wire && wire.order === null, 'khoá order phải nằm trong thân gửi (null), không bị JSON bỏ mất');
  assert.equal(util.buildSavePayload(raw({ status: undefined }), true).status, false);
  assert.equal(util.buildSavePayload(raw({ guestNumber: '7' }), false).guestNumber, 7);
  assert.equal(util.buildSavePayload(raw({ code: null, name: undefined }), false).code, '');
});

test('nextOrderOf: chỉ nhận số NGUYÊN trong 0–9999; phản hồi lạ ⇒ null (không đoán)', () => {
  assert.equal(util.nextOrderOf({ order: 1 }), 1);
  assert.equal(util.nextOrderOf({ order: 0 }), 0);
  assert.equal(util.nextOrderOf({ order: 9999 }), 9999);
  for (const bad of [undefined, null, 'x', 7, [], {}, { order: -1 }, { order: 10000 }, { order: 2.5 }, { order: 'abc' }, { order: null }, { Order: 3 }]) {
    assert.equal(util.nextOrderOf(bad), null, `phải bỏ qua ${JSON.stringify(bad)}`);
  }
});

test('canPrefillOrder: chỉ điền khi ô trống VÀ người dùng chưa đụng — xoá trắng thì KHÔNG điền lại', () => {
  assert.equal(util.canPrefillOrder(null, false), true);
  assert.equal(util.canPrefillOrder('', false), true);
  assert.equal(util.canPrefillOrder(undefined, false), true);
  assert.equal(util.canPrefillOrder(null, true), false, 'đã gõ rồi xoá trắng (dirty) ⇒ không điền lại');
  assert.equal(util.canPrefillOrder(7, false), false, 'người dùng / hộp đã có giá trị ⇒ không đè');
  assert.equal(util.canPrefillOrder(0, false), false, '0 là giá trị hợp lệ, không phải trống');
});

test('M4: còn phòng ĐANG Sử dụng ⇒ [] (không hỏi); chỉ còn tham chiếu khác ⇒ trả nguyên', () => {
  const stopped = [{ tableName: 'Room', count: 3, activeCount: 0 }, { tableName: 'TicketPriceForDay', count: 4, activeCount: 0 }];
  const active = [{ tableName: 'Room', count: 3, activeCount: 2 }, { tableName: 'ReservationRoom', count: 1, activeCount: 0 }];
  assert.equal(util.maskWhenActive(stopped), stopped);
  assert.deepEqual(util.maskWhenActive(active), []);
  assert.deepEqual(util.maskWhenActive([]), []);
});

test('dữ liệu LẠ được trả NGUYÊN để lõi fail-closed (không phải mảng); g-note không bịa số', () => {
  for (const bad of [undefined, null, 'x', 7, { a: 1 }]) {
    assert.equal(util.maskWhenActive(bad), bad);
    assert.equal(util.activeRoomsOf(bad), null);
  }
  const mixed = [{ count: 1, activeCount: 0 }, 'lạ', null];
  assert.equal(util.maskWhenActive(mixed), mixed);   // không có activeCount > 0 ⇒ trả nguyên; phần tử lạ vẫn ở đó để lõi từ chối cả phản hồi
});

test('g-note CHILD_ACTIVE: activeRoomsOf cộng số phòng đang Sử dụng; không có / lạ ⇒ null', () => {
  assert.equal(util.activeRoomsOf([{ tableName: 'Room', count: 9, activeCount: 7 }, { tableName: 'ReservationRoom', count: 4, activeCount: 0 }]), 7);
  assert.equal(util.activeRoomsOf([{ tableName: 'Room', count: 9, activeCount: 0 }]), null);
  assert.equal(util.activeRoomsOf([{ tableName: 'Room', count: 9, activeCount: 'x' }, { tableName: 'Room', count: 1, activeCount: -3 }]), null);
  assert.equal(util.activeRoomsOf([]), null);
});

test('M6: activeRoomCountOf đọc số phòng đang Sử dụng của dòng; vắng / lạ ⇒ 0', () => {
  assert.equal(util.activeRoomCountOf({ id: 1, code: 'A', name: 'A', count: 5, activeRoomCount: 2 }), 2);
  for (const bad of [undefined, null, 'x', {}, { activeRoomCount: 'x' }, { activeRoomCount: -1 }, { activeRoomCount: null }]) assert.equal(util.activeRoomCountOf(bad), 0);
});

test('i18n: vi và en cùng bộ khoá lá; hai hộp xác nhận đủ năm khoá (title · summary · line · ok · cancel)', () => {
  const dir = join(APP, 'features', 'main', 'room-type', 'i18n');
  const vi = JSON.parse(readFileSync(join(dir, 'vi.json'), 'utf8'));
  const en = JSON.parse(readFileSync(join(dir, 'en.json'), 'utf8'));
  assert.deepEqual(Object.keys(vi), ['room-type']);
  assert.deepEqual(Object.keys(en), ['room-type']);
  assert.deepEqual(leaves(vi), leaves(en));
  for (const prefix of ['deactivate', 'deactivateBulk']) {
    for (const suffix of ['title', 'summary', 'line', 'ok', 'cancel']) {
      for (const lang of [vi, en]) assert.ok(typeof lang['room-type'].confirm[prefix][suffix] === 'string' && lang['room-type'].confirm[prefix][suffix].length > 0, `thiếu confirm.${prefix}.${suffix}`);
    }
  }
  for (const lang of [vi, en]) assert.ok(lang['room-type'].confirm.deactivateBulk.blockedNote.includes('{{a}}'), 'blockedNote phải nhận tham số {{a}} (cùng Zone / ServiceType, R-fe.23)');
  assert.equal(vi['room-type'].confirm.deactivateBulk.activeNote, undefined, 'khoá cũ activeNote đã đổi thành blockedNote');
  for (const table of ['Room', 'ReservationRoom', 'RoomMoveHistory', 'TicketPriceForDay', 'TicketPriceForHour', 'TicketPriceEALCheckIn', 'NightAuditAvailability']) {
    assert.ok(vi['room-type'].refTable[table], `thiếu refTable.${table} (vi)`);
  }
});
