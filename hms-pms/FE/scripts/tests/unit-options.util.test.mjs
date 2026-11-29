// =============================================================================
// unit-options.util.test.mjs — hàm THUẦN của đơn vị tính theo khách sạn (A-97): features/shared/unit-options.util.ts (đọc danh sách, bộ nạp «chỉ nhận lượt mới nhất», phản ứng khi đổi ngữ cảnh).
//   Chạy: `node --test scripts/tests/unit-options.util.test.mjs` (hoặc `npm run check:unit`).
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { join } from 'node:path';
import { APP, loadTs } from './_ts-loader.mjs';

let u;
let cleanup;
before(async () => {
  const loaded = await loadTs(join(APP, 'features', 'shared', 'unit-options.util.ts'));
  u = loaded.mod;
  cleanup = loaded.cleanup;
});
after(() => cleanup?.());

/** Bộ nạp giả: giữ lại các hàm `done` để test quyết định thứ tự phản hồi. */
function rig() {
  const calls = [];
  const applied = [];
  const loader = u.createUnitOptionsLoader((done) => calls.push(done), (options, state) => applied.push([options.map((x) => x.id), state]));
  return { calls, applied, loader };
}

test('unitOptionsOf: chỉ giữ phần tử có id nguyên dương; không phải mảng ⇒ null (không kết luận «chưa có đơn vị»)', () => {
  assert.deepEqual(u.unitOptionsOf([{ id: 1, name: 'Cái' }, null, { id: 0, name: 'x' }, { id: '2', name: 'x' }, { id: 3, name: 'Lon', status: false }]).map((x) => x.id), [1, 3]);
  assert.deepEqual(u.unitOptionsOf([]), []);
  for (const bad of [null, undefined, {}, 'a', 5]) assert.equal(u.unitOptionsOf(bad), null);
});

test('unitInOptions: nhận cả chuỗi số; trống ⇒ false', () => {
  const options = [{ id: 3, name: 'Lon' }];
  assert.equal(u.unitInOptions(options, 3), true);
  assert.equal(u.unitInOptions(options, '3'), true);
  for (const value of [4, null, undefined, '']) assert.equal(u.unitInOptions(options, value), false);
});

test('Bộ nạp: gọi MỘT lần khi đang bay / đã xong; lỗi ⇒ lượt sau gọi lại', () => {
  const { calls, applied, loader } = rig();
  loader.load();
  loader.load();
  assert.equal(calls.length, 1, 'đang bay thì không gọi lần hai');
  calls[0](null);
  assert.deepEqual(applied.at(-1), [[], 'failed']);
  loader.load();
  assert.equal(calls.length, 2, 'lỗi ⇒ nạp lại được');
  calls[1]([{ id: 1, name: 'Cái' }]);
  assert.deepEqual(applied.at(-1), [[1], 'ready']);
  loader.load();
  assert.equal(calls.length, 2, 'đã xong thì không gọi nữa');
});

test('Bộ nạp: reset bỏ danh sách và VÔ HIỆU lượt đang bay (phản hồi muộn của khách sạn cũ bị bỏ)', () => {
  const { calls, applied, loader } = rig();
  loader.load();
  loader.reset();
  loader.load();
  calls[1]([{ id: 2, name: 'mới' }]);
  calls[0]([{ id: 1, name: 'cũ' }]);
  assert.deepEqual(applied.at(-1), [[2], 'ready']);
  assert.ok(!applied.some(([ids]) => ids.includes(1)), 'danh sách cũ không bao giờ được áp');
});

test('Đổi ngữ cảnh: account bỏ đơn vị đang lọc + reset; «Tải lại tất cả» chỉ reset; kiểu khác không làm gì', () => {
  for (const [change, expected, kept] of [
    [{ kind: 'account' }, true, false],
    [{ kind: 'catalog', manual: true }, true, true],
    [{ kind: 'catalog' }, false, true],
    [{ kind: 'department' }, false, true],
  ]) {
    let resets = 0;
    const params = { unitIds: [1, 2], code: 'A' };
    assert.equal(u.applyUnitListContext(change, params, 'unitIds', { reset: () => resets++ }), expected, JSON.stringify(change));
    assert.equal(resets, expected ? 1 : 0, JSON.stringify(change));
    assert.deepEqual(params, kept ? { unitIds: [1, 2], code: 'A' } : { code: 'A' }, JSON.stringify(change));
  }
});
