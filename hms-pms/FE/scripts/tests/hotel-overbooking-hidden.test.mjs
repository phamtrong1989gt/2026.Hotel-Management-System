// A-238 / K6-13: ô «Giới hạn đặt vượt tồn» bị ẩn ở hộp Thêm / Sửa khách sạn VÀ ở trang hồ sơ; giá trị đang lưu phải đi nguyên vẹn qua Lưu.
// Ô của hộp nằm ở `parts/hotel-form-tabs`, danh sách ô theo nhóm ở `parts/hotel-groups.ts` (ui-design.md §11); soi MỌI tệp của khối để dời ô sang tệp khác vẫn bắt được.
import test from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync, readdirSync } from 'node:fs';
import { join } from 'node:path';
import { APP, loadTs } from './_ts-loader.mjs';

const read = (name) => readFileSync(join(APP, 'features', 'main', 'hotel', ...name.split('/')), 'utf8');
const edit = read('edit/hotel-edit.component.ts');
const { mod: util, cleanup } = await loadTs(join(APP, 'features', 'main', 'hotel', 'hotel-payload.util.ts'));
test.after(cleanup);

test('hộp Thêm / Sửa và trang hồ sơ không vẽ ô, không còn hậu tố đơn vị', () => {
  assert.match(read('parts/hotel-form-tabs.component.html'), /maxRoomsPerReservation/, 'phải đang soi đúng tệp dựng ô của hộp');
  const parts = readdirSync(join(APP, 'features', 'main', 'hotel', 'parts')).map((name) => `parts/${name}`);
  for (const name of ['edit/hotel-edit.component.html', 'hotel.component.html', ...parts]) assert.doesNotMatch(read(name), /overbookingLimit/, name);
  assert.doesNotMatch(edit, /overbookingLimit: 'hotel\.unit/);
});

test('control còn nguyên và KHÔNG kiểm lỗi (giá trị cũ ngoài khoảng không chặn Lưu một ô không thấy)', () => {
  assert.match(edit, /^\s*overbookingLimit: \[null\],/m);
  assert.equal([...edit.matchAll(/'overbookingLimit'/g)].length, 0, 'không còn nằm trong danh sách ô của thẻ / số tham số khác mặc định');
});

test('lệnh Sửa gửi nguyên giá trị đang lưu', () => {
  for (const stored of [0, 5, 12000]) assert.equal(util.buildEditPayload({ overbookingLimit: stored }, 1, false, false).overbookingLimit, stored);
  assert.strictEqual(util.buildEditPayload({ overbookingLimit: null }, 1, false, false).overbookingLimit, null);
});
