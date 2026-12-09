// =============================================================================
// room-plan-counts.util.test.mjs — MỘT hàm đếm dùng chung (ui-review R-02 / R-10 / R-12 / R-20 / R-23): Tổng KHÔNG gồm Hỏng; chip buồng phòng + Cần dọn gấp KHÔNG gồm Hỏng;
//   phòng ngoài tập cho thuê không vào số nào; Trống = Tổng − Đang ở − Đã đặt − Sắp trả; số đếm theo trạng thái hiển thị khớp số chip.
//   Chạy: `node --test scripts/tests/room-plan-counts.util.test.mjs`.
// =============================================================================

import test, { after } from 'node:test';
import assert from 'node:assert/strict';
import { join } from 'node:path';
import { APP, loadTs } from './_ts-loader.mjs';

const HERE = join(APP, 'features', 'main', 'room-plan', 'parts');
const { mod, cleanup } = await loadTs(join(HERE, 'room-plan-counts.util.ts'));
after(cleanup);

// status: 0 Trống · 1 Đang ở · 2 Đã đặt · 3 Hỏng · 4 Sắp trả; hk: 0 Bẩn · 1 Đang dọn · 2 Sạch · 3 Đã kiểm · 4 KLP; displayStatus: 0 Hỏng · 1 Sắp trả · 2 Đang ở · 3 Đã đặt · 4…8 trống+hk.
const R = (status, hk, extra = {}) => ({ status, housekeepingStatus: hk, displayStatus: { 3: 0, 4: 1, 1: 2, 2: 3 }[status] ?? 4 + hk, urgentClean: false, outOfSetReason: null, ...extra });
// Bộ mô phỏng ca «Thường» của bản mẫu: 17 trống + 5 đang ở + 4 đã đặt + 2 sắp trả + 2 Hỏng (hk Bẩn) ⇒ 30 phòng; Bẩn của phòng KHÔNG hỏng = 3.
const SET = [
  ...Array.from({ length: 14 }, () => R(0, 2)), R(0, 0), R(0, 0), R(0, 0),
  ...Array.from({ length: 5 }, () => R(1, 3)),
  ...Array.from({ length: 4 }, () => R(2, 2)),
  R(4, 3), R(4, 3),
  R(3, 0), R(3, 0),
];

test('Ca Thường: Tổng 28 (không gồm Hỏng), Trống 17, Đang ở 5, Đã đặt 4, Sắp trả 2, Hỏng 2', () => {
  const c = mod.countRooms(SET);
  assert.equal(c.total, 28);
  assert.equal(c.vacant, 17); assert.equal(c.occupied, 5); assert.equal(c.reserved, 4); assert.equal(c.dueOut, 2); assert.equal(c.outOfOrder, 2);
});

test('Chip Bẩn = 3: hai phòng Hỏng (hk Bẩn) KHÔNG vào chip buồng phòng', () => {
  assert.equal(mod.countRooms(SET).dirty, 3);
});

test('Trống = Tổng − Đang ở − Đã đặt − Sắp trả (17 + 5 + 4 + 2 = 28)', () => {
  const c = mod.countRooms(SET);
  assert.equal(c.vacant + c.occupied + c.reserved + c.dueOut, c.total);
  assert.ok(mod.countsConsistent(c));
});

test('Phòng ngoài tập cho thuê không vào số nào (Tổng, Bẩn, Hỏng, Cần dọn gấp)', () => {
  const out = R(0, 0, { outOfSetReason: 1, urgentClean: true });
  const c = mod.countRooms([...SET, out]);
  assert.equal(c.total, 28); assert.equal(c.dirty, 3); assert.equal(c.urgentClean, 0);
  assert.equal(mod.displayStatusTotals([...SET, out])[4], mod.displayStatusTotals(SET)[4]);
});

test('Cần dọn gấp: chỉ phòng KHÔNG hỏng', () => {
  const rooms = [R(0, 0, { urgentClean: true }), R(3, 0, { urgentClean: true }), R(1, 2, { urgentClean: true })];
  assert.equal(mod.countRooms(rooms).urgentClean, 2);
});

test('Số theo trạng thái hiển thị: đủ chín khoá, khớp số chip (Bẩn 3 = trống + Bẩn)', () => {
  const t = mod.displayStatusTotals(SET);
  assert.deepEqual(Object.keys(t).map(Number), [0, 1, 2, 3, 4, 5, 6, 7, 8]);
  assert.equal(t[0], 2); assert.equal(t[1], 2); assert.equal(t[2], 5); assert.equal(t[3], 4);
  assert.equal(t[4], mod.countRooms(SET).dirty); // trống + Bẩn (display 4) = chip Bẩn khi không có phòng đang ở / đã đặt bẩn
  assert.equal(Object.values(t).reduce((a, b) => a + b, 0), 30);
});

test('Rỗng: mọi số 0, vẫn nhất quán', () => {
  const c = mod.countRooms([]);
  assert.equal(c.total, 0); assert.ok(mod.countsConsistent(c));
});

test('isOutOfOrder nhận cả status 3 lẫn displayStatus 0', () => {
  assert.ok(mod.isOutOfOrder({ status: 3, displayStatus: 5 }));
  assert.ok(mod.isOutOfOrder({ status: 0, displayStatus: 0 }));
  assert.ok(!mod.isOutOfOrder({ status: 0, displayStatus: 4 }));
});
