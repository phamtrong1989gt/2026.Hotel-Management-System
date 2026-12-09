// =============================================================================
// room-plan-status-filter.util.test.mjs — hàm THUẦN lọc phòng theo TRẠNG THÁI HIỂN THỊ trên dữ liệu đã nạp (bản mẫu, dev góp ý #12): một / nhiều / rỗng / không khớp trạng thái,
//   đọc – ghi chuỗi «2,5» của `?statuses=` và của ô lọc lõi, đếm phòng theo trạng thái, và logic ẨN / HIỆN tầng + «khớp / đã nạp» của dòng phân tầng (`statusMatch`).
//   Chạy: `node --test scripts/tests/room-plan-status-filter.util.test.mjs`.
//   Hàm nằm ở `features/main/room-plan/parts/` (chuyển từ bản mẫu 2026-12-06; `check:unit` quét tệp này).
// =============================================================================

import test, { after } from 'node:test';
import assert from 'node:assert/strict';
import { join } from 'node:path';
import { APP, loadTs } from './_ts-loader.mjs';

const HERE = join(APP, 'features', 'main', 'room-plan', 'parts');
const { mod, cleanup } = await loadTs(join(HERE, 'room-plan-status-filter.util.ts'));
after(cleanup);

// Calendar util kéo thêm selection / hours util + @ui (kiểu) — chỉ cần `statusMatch`, nên nạp riêng và nhận lỗi nếu import không tương đối thiếu stub.
const { mod: cal, cleanup: cleanCal } = await loadTs(join(HERE, 'room-plan-calendar.util.ts'));
after(cleanCal);

const room = (id, displayStatus) => ({ id, code: String(id), displayStatus, bars: [], blockSpans: [], outOfSetReason: null });
const ROOMS = [room(1, 2), room(2, 2), room(3, 3), room(4, 6), room(5, 0), room(6, 6), room(7, 8)];
const ids = (list) => list.map((r) => r.id);

test('Chín trạng thái hiển thị 0 … 8 (đúng bộ icon cột Phòng)', () => {
  assert.deepEqual([...mod.DISPLAY_STATUSES], [0, 1, 2, 3, 4, 5, 6, 7, 8]);
});

test('Lọc MỘT trạng thái: chỉ giữ phòng có displayStatus đó, giữ thứ tự', () => {
  assert.deepEqual(ids(mod.filterRoomsByStatus(ROOMS, [2])), [1, 2]);
  assert.deepEqual(ids(mod.filterRoomsByStatus(ROOMS, [6])), [4, 6]);
  assert.deepEqual(ids(mod.filterRoomsByStatus(ROOMS, [0])), [5]);   // mã 0 (Hỏng tạm thời) là trạng thái hợp lệ, không bị coi là «trống»
});

test('Lọc NHIỀU trạng thái: hợp của các trạng thái, vẫn theo thứ tự phòng', () => {
  assert.deepEqual(ids(mod.filterRoomsByStatus(ROOMS, [8, 2, 0])), [1, 2, 5, 7]);
});

test('Tập RỖNG = không lọc: trả CHÍNH mảng vào (giữ tham chiếu, bảng không vẽ lại thừa)', () => {
  assert.equal(mod.filterRoomsByStatus(ROOMS, []), ROOMS);
});

test('Không khớp phòng nào ⇒ mảng rỗng', () => {
  assert.deepEqual(mod.filterRoomsByStatus(ROOMS, [4, 5, 7]), []);
  assert.deepEqual(mod.filterRoomsByStatus([], [2]), []);
});

test('parseStatuses / statusesText: «2,5» ⇄ [2, 5]; bỏ mã lạ, trùng, khoảng trắng; sắp tăng', () => {
  assert.deepEqual(mod.parseStatuses('5,2'), [2, 5]);
  assert.deepEqual(mod.parseStatuses(' 2 , 2 ,9, x, ,-1, 0'), [0, 2]);
  assert.deepEqual(mod.parseStatuses([8, '3']), [3, 8]);
  assert.deepEqual(mod.parseStatuses(''), []);
  assert.deepEqual(mod.parseStatuses(null), []);
  assert.deepEqual(mod.parseStatuses(undefined), []);
  assert.deepEqual(mod.parseStatuses(6), [6]);
  assert.equal(mod.statusesText([5, 2]), '2,5');
  assert.equal(mod.statusesText([]), '');
  assert.equal(mod.statusesText([7, 7, 99]), '7');
});

test('statusCounts: đủ chín khoá (0 phòng vẫn có), đếm đúng theo trạng thái', () => {
  const c = mod.statusCounts(ROOMS);
  assert.deepEqual(Object.keys(c).map(Number), [0, 1, 2, 3, 4, 5, 6, 7, 8]);
  assert.equal(c[2], 2);
  assert.equal(c[6], 2);
  assert.equal(c[0], 1);
  assert.equal(c[1], 0);
  assert.equal(c[4], 0);
});

test('Tầng: còn phòng khớp ⇒ hiện «khớp / đã nạp»; không còn và đã nạp HẾT ⇒ ẩn', () => {
  const g = (rooms, total = rooms.length) => ({ key: 'f1', floorId: 1, outOfSet: false, open: true, rooms, total, pageIndex: 1, loading: false, error: '' });
  assert.deepEqual(cal.statusMatch(g(ROOMS), [2]), { hidden: false, shown: 2, loaded: 7 });
  assert.deepEqual(cal.statusMatch(g(ROOMS), [4]), { hidden: true, shown: 0, loaded: 7 });
});

test('Tầng còn phòng CHƯA nạp («Xem thêm») không bị ẩn dù chưa có phòng khớp — nút nạp tiếp phải còn', () => {
  const g = { key: 'f1', floorId: 1, outOfSet: false, open: true, rooms: ROOMS, total: 63, pageIndex: 1, loading: false, error: '' };
  assert.deepEqual(cal.statusMatch(g, [4]), { hidden: false, shown: 0, loaded: 7 });
});

test('Không lọc / nhóm chưa có phòng (khung xương, lỗi, chưa nạp) ⇒ không ẩn, shown null', () => {
  const g = { key: 'f1', floorId: 1, outOfSet: false, open: true, rooms: [], total: 6, pageIndex: 1, loading: true, error: '' };
  assert.deepEqual(cal.statusMatch(g, [2]), { hidden: false, shown: null, loaded: 0 });
  assert.deepEqual(cal.statusMatch(undefined, [2]), { hidden: false, shown: null, loaded: 0 });
  assert.deepEqual(cal.statusMatch({ ...g, rooms: ROOMS, loading: false }, []), { hidden: false, shown: null, loaded: 7 });
});
