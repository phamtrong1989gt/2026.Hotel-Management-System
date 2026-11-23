// =============================================================================
// zone-references.util.test.mjs — canh các HÀM THUẦN xử lý kết quả đếm tham chiếu của khu vực (src/app/features/main/zone/zone-references.util.ts).
//   Vì sao: helper lõi «đếm trước rồi xác nhận» (@ui/dialogs/count-confirm, fe-patterns §B24) coi MỌI count > 0 là cần hỏi xác nhận; khu vực có thêm con ĐANG Sử dụng (activeCount > 0) luôn bị máy chủ chặn CHILD_ACTIVE
//   (R-02-02-11). Hai nơi xử lý KHÁC nhau (điều phối chốt 2026-11-22, thống nhất với RoomType / ServiceType):
//     • M4 (hộp Sửa, một khu vực): còn con đang Sử dụng ⇒ KHÔNG hỏi (che dữ liệu) — `maskWhenActive`; số tầng / phòng cho g-note — `activeBlockOf`;
//     • M6 (hàng loạt): KHÔNG lọc dòng nào — mọi dòng còn tham chiếu vào hộp, dòng còn con đang Sử dụng mang ghi chú «sẽ bị chặn» — `bulkLineParams` (đảo logic: bỏ ghi chú / ghi chú nhầm dòng ⇒ test đỏ).
//   Dữ liệu LẠ được trả NGUYÊN để lõi fail-closed (không bao giờ biến «không đọc được» thành «không còn tham chiếu»).
//   Nguồn kiểm: zone-references.util.ts nạp bằng `typescript.transpileModule` (scripts/tests/_ts-loader.mjs; KHÔNG thêm gói npm, KHÔNG cần Angular / DOM). Giới hạn nói thẳng: chỉ kiểm hàm thuần — KHÔNG dựng component / gọi BE.
//   Chạy: `npm run check:unit` (thuộc chuỗi `npm run check`) hoặc `node --test scripts/tests/zone-references.util.test.mjs`.
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { join } from 'node:path';
import { APP, loadTs } from './_ts-loader.mjs';

let util;
let cleanup;

before(async () => {
  const u = await loadTs(join(APP, 'features', 'main', 'zone', 'zone-references.util.ts'));
  util = u.mod;
  cleanup = u.cleanup;
});

after(() => cleanup?.());

const note = (a) => `[chặn ${a}]`;

test('M6: bulkLineParams ghi chú «sẽ bị chặn» CHỈ ở dòng còn con ĐANG Sử dụng; dòng chỉ còn con đã ngừng không có ghi chú', () => {
  const blocked = util.bulkLineParams({ id: 2, code: 'B', name: 'Bếp', count: 5, activeCount: 2 }, note);
  const stopped = util.bulkLineParams({ id: 1, code: 'A', name: 'Hotel', count: 3, activeCount: 0 }, note);
  assert.deepEqual(blocked, { code: 'B', name: 'Bếp', n: 5, note: '[chặn 2]' });
  assert.deepEqual(stopped, { code: 'A', name: 'Hotel', n: 3, note: '' });
});

test('M6: số đếm KHÔNG bị bớt — dòng bị chặn vẫn mang nguyên `n` (tính vào tổng của hộp), không dòng nào bị loại', () => {
  const rows = [{ code: 'A', name: 'A', count: 3, activeCount: 0 }, { code: 'B', name: 'B', count: 5, activeCount: 2 }, { code: 'C', name: 'C', count: 1, activeCount: 1 }];
  const lines = rows.map((r) => util.bulkLineParams(r, note));
  assert.equal(lines.length, 3);
  assert.deepEqual(lines.map((l) => l.n), [3, 5, 1]);
  assert.deepEqual(lines.map((l) => l.note), ['', '[chặn 2]', '[chặn 1]']);
  assert.equal(util.warnableRows, undefined, 'hàm lọc dòng đã bỏ (M6 không còn loại dòng nào)');
});

test('activeCountOf: vắng / không phải số / âm / null ⇒ 0 (coi như không chặn); phần tử lạ không ném lỗi', () => {
  for (const row of [{ count: 2 }, { activeCount: 'x' }, { activeCount: -1 }, { activeCount: null }, { activeCount: NaN }, null, undefined, 'lạ', 7]) {
    assert.equal(util.activeCountOf(row), 0);
    assert.equal(util.bulkLineParams(row, note).note, '');
  }
  assert.equal(util.activeCountOf({ activeCount: 4 }), 4);
});

test('dữ liệu LẠ được trả NGUYÊN để lõi fail-closed (không phải mảng)', () => {
  for (const bad of [undefined, null, 'x', 7, { a: 1 }]) {
    assert.equal(util.maskWhenActive(bad), bad);
    assert.equal(util.activeBlockOf(bad), null);
  }
});

test('M4: còn con ĐANG Sử dụng ⇒ [] (không hỏi); chỉ còn con đã ngừng ⇒ trả nguyên', () => {
  const stopped = [{ tableName: 'Floor', count: 2, activeCount: 0 }, { tableName: 'Room', count: 4, activeCount: 0 }];
  const active = [{ tableName: 'Floor', count: 2, activeCount: 0 }, { tableName: 'Room', count: 4, activeCount: 1 }];
  assert.equal(util.maskWhenActive(stopped), stopped);
  assert.deepEqual(util.maskWhenActive(active), []);
  assert.deepEqual(util.maskWhenActive([]), []);
});

test('g-note CHILD_ACTIVE: activeBlockOf cộng đúng số tầng / phòng đang Sử dụng; không có ⇒ null', () => {
  assert.deepEqual(util.activeBlockOf([{ tableName: 'Floor', count: 5, activeCount: 2 }, { tableName: 'Room', count: 9, activeCount: 7 }]), { floors: 2, rooms: 7 });
  assert.deepEqual(util.activeBlockOf([{ tableName: 'Room', count: 9, activeCount: 7 }]), { floors: 0, rooms: 7 });
  assert.equal(util.activeBlockOf([{ tableName: 'Floor', count: 5, activeCount: 0 }]), null);
  assert.equal(util.activeBlockOf([]), null);
  assert.equal(util.activeBlockOf([{ tableName: 'Other', count: 5, activeCount: 3 }]), null);   // bảng lạ không tính vào tầng / phòng
});
