// =============================================================================
// room-plan-grid-nav.util.test.mjs — điều hướng bàn phím lưới Lịch (ui-review R-06 / R-09): ← → trong dòng, ↑ ↓ qua dòng không có ô, Home / End, Ctrl+Home / End, PageUp / PageDown, ô gần nhất.
//   Chạy: `node --test scripts/tests/room-plan-grid-nav.util.test.mjs`.
// =============================================================================

import test, { after } from 'node:test';
import assert from 'node:assert/strict';
import { join } from 'node:path';
import { APP, loadTs } from './_ts-loader.mjs';

const HERE = join(APP, 'features', 'main', 'room-plan', 'parts');
const { mod, cleanup } = await loadTs(join(HERE, 'room-plan-grid-nav.util.ts'));
after(cleanup);

// 5 ngày; T = ô trống, . = có thanh / khoá (không có ô).
const G = (rows) => rows.map((r) => [...r].map((c) => c === 'T'));
const grid = G(['TT.TT', '.....', 'T.T..', '..TTT']);

test('firstFree / lastFree: ô trống đầu / cuối của lưới; lưới không có ô ⇒ null', () => {
  assert.deepEqual({ ...mod.firstFree(grid) }, { row: 0, day: 0 });
  assert.deepEqual({ ...mod.lastFree(grid) }, { row: 3, day: 4 });
  assert.equal(mod.firstFree(G(['...', '...'])), null);
  assert.equal(mod.lastFree(G(['...'])), null);
});

test('← →: ô trống kế trong dòng, bỏ ô có thanh; hết dòng ⇒ giữ nguyên', () => {
  assert.deepEqual({ ...mod.moveInGrid(grid, { row: 0, day: 1 }, 'ArrowRight') }, { row: 0, day: 3 });
  assert.deepEqual({ ...mod.moveInGrid(grid, { row: 0, day: 3 }, 'ArrowLeft') }, { row: 0, day: 1 });
  assert.deepEqual({ ...mod.moveInGrid(grid, { row: 0, day: 4 }, 'ArrowRight') }, { row: 0, day: 4 });
  assert.deepEqual({ ...mod.moveInGrid(grid, { row: 0, day: 0 }, 'ArrowLeft') }, { row: 0, day: 0 });
});

test('↓ ↑: bỏ dòng không có ô trống; ngày giữ nguyên nếu có, không thì GẦN NHẤT', () => {
  assert.deepEqual({ ...mod.moveInGrid(grid, { row: 0, day: 1 }, 'ArrowDown') }, { row: 2, day: 0 });   // dòng 1 trống rỗng bị bỏ; ngày 1 không có ⇒ gần nhất (0 trước 2)
  assert.deepEqual({ ...mod.moveInGrid(grid, { row: 2, day: 2 }, 'ArrowDown') }, { row: 3, day: 2 });
  assert.deepEqual({ ...mod.moveInGrid(grid, { row: 3, day: 4 }, 'ArrowUp') }, { row: 2, day: 2 });
  assert.deepEqual({ ...mod.moveInGrid(grid, { row: 3, day: 4 }, 'ArrowDown') }, { row: 3, day: 4 }, 'hết lưới ⇒ giữ nguyên');
  assert.deepEqual({ ...mod.moveInGrid(grid, { row: 0, day: 0 }, 'ArrowUp') }, { row: 0, day: 0 });
});

test('Home / End: đầu / cuối dòng; Ctrl+Home / End: đầu / cuối lưới', () => {
  assert.deepEqual({ ...mod.moveInGrid(grid, { row: 3, day: 3 }, 'Home') }, { row: 3, day: 2 });
  assert.deepEqual({ ...mod.moveInGrid(grid, { row: 0, day: 1 }, 'End') }, { row: 0, day: 4 });
  assert.deepEqual({ ...mod.moveInGrid(grid, { row: 2, day: 2 }, 'Home', true) }, { row: 0, day: 0 });
  assert.deepEqual({ ...mod.moveInGrid(grid, { row: 0, day: 0 }, 'End', true) }, { row: 3, day: 4 });
});

test('PageDown / PageUp: nhảy 10 dòng, kẹp trong lưới, lùi tới dòng có ô', () => {
  const big = Array.from({ length: 25 }, (_, i) => [i % 5 !== 0, true, false]);
  assert.equal(mod.moveInGrid(big, { row: 1, day: 1 }, 'PageDown').row, 11);
  assert.equal(mod.moveInGrid(big, { row: 20, day: 1 }, 'PageDown').row, 24);
  assert.equal(mod.moveInGrid(big, { row: 12, day: 1 }, 'PageUp').row, 2);
  assert.equal(mod.moveInGrid(big, { row: 3, day: 1 }, 'PageUp').row, 0);
  assert.deepEqual({ ...mod.moveInGrid(G(['T..', '...', '...']), { row: 0, day: 0 }, 'PageDown') }, { row: 0, day: 0 }, 'không còn dòng có ô ⇒ giữ nguyên');
});

test('nearestFreeDay: đúng ngày trước, rồi lệch trái trước phải; dòng rỗng ⇒ -1', () => {
  assert.equal(mod.nearestFreeDay([true, false, true], 1), 0);
  assert.equal(mod.nearestFreeDay([false, false, true], 0), 2);
  assert.equal(mod.nearestFreeDay([false, false], 1), -1);
});
