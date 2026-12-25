// =============================================================================
// current-unit.test.mjs — tên khách sạn đang làm việc trên thanh trên cùng (dev 2026-12-11; `features/shared/current-unit.util.ts`):
//   (1) lấy đúng tên đơn vị của vai trò đang chọn, đổi vai trò thì đổi theo; (2) chưa có dữ liệu ⇒ rỗng (không vẽ); (3) khung trang có vẽ.
//   Chạy: `node --test scripts/tests/current-unit.test.mjs`.
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import { APP, loadTs } from './_ts-loader.mjs';

const read = (...p) => readFileSync(join(APP, 'features', ...p), 'utf8');

let currentUnitName;
let loaded;
before(async () => { loaded = await loadTs(join(APP, 'features', 'shared', 'current-unit.util.ts')); currentUnitName = loaded.mod.currentUnitName; });
after(() => loaded.cleanup());

/** Ngữ cảnh vai trò giả: gói tài khoản + danh mục đơn vị. */
const context = (currentDepartment, bundle, catalog = []) => ({ currentDepartment, accountInfo: bundle && { departments: bundle }, list: () => catalog });

test('tên theo đơn vị của vai trò đang chọn, đổi vai trò thì đổi theo', () => {
  const ctx = context(2, [{ id: 1, name: 'Khách sạn A' }, { id: 2, name: ' Khách sạn B ' }]);
  assert.equal(currentUnitName(ctx), 'Khách sạn B');
  ctx.currentDepartment = 1;
  assert.equal(currentUnitName(ctx), 'Khách sạn A');
});

test('gói tài khoản thiếu tên ⇒ danh mục đơn vị; không có ⇒ rỗng', () => {
  assert.equal(currentUnitName(context(3, [{ id: 3 }], [{ id: 3, name: 'Khách sạn C' }])), 'Khách sạn C');
  assert.equal(currentUnitName(context(3, null, [{ id: 3, name: 'Khách sạn C' }])), 'Khách sạn C');
  assert.equal(currentUnitName(context(0, [{ id: 3, name: 'Khách sạn C' }])), '');
});

test('khung trang vẽ tên khách sạn trên thanh trên cùng', () => {
  assert.match(read('pages.component.html'), /@if \(hotelName; as hotel\)[\s\S]*?toolbar-hotel__name">\{\{ hotel \}\}/);
  assert.match(read('pages.component.ts'), /get hotelName\(\): string \{ return currentUnitName\(this\.roleContext\); \}/);
});
