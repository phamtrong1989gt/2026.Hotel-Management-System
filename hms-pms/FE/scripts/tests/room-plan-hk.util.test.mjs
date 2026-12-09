// =============================================================================
// room-plan-hk.util.test.mjs — hàm THUẦN «đổi trạng thái buồng phòng ngay trên sơ đồ» (dev góp ý #15; F-05-03): phòng trống / đang ở / hỏng, trùng giá trị, ngoài tập cho thuê, thiếu quyền, lô lẫn lộn.
//   Chạy: `node --test scripts/tests/room-plan-hk.util.test.mjs`. Hàm nằm ở `features/main/room-plan/parts/`.
// =============================================================================

import test, { after } from 'node:test';
import assert from 'node:assert/strict';
import { join } from 'node:path';
import { APP, loadTs } from './_ts-loader.mjs';

const HERE = join(APP, 'features', 'main', 'room-plan', 'parts');
const { mod, cleanup } = await loadTs(join(HERE, 'room-plan-hk.util.ts'));
after(cleanup);

/** Phòng giả: trống (hiển thị 4 + hk), đang ở (2), hỏng (0), sắp trả (1). */
const room = (id, over = {}) => ({
  id, code: `R${id}`, status: 0, displayStatus: 4, housekeepingStatus: 0, arrivalToday: false, urgentClean: false, outOfSetReason: null, ...over,
});
const vacant = (id, hk) => room(id, { status: 0, displayStatus: 4 + hk, housekeepingStatus: hk });
const occupied = (id, hk = 0) => room(id, { status: 1, displayStatus: 2, housekeepingStatus: hk });
const broken = (id, hk = 0) => room(id, { status: 3, displayStatus: 0, housekeepingStatus: hk });
const dueOut = (id, hk = 0, extra = {}) => room(id, { status: 4, displayStatus: 1, housekeepingStatus: hk, ...extra });
const outOfSet = (id) => room(id, { status: 0, displayStatus: 4, housekeepingStatus: 0, outOfSetReason: 1 });

test('displayAfterHousekeeping: phòng trống đi theo buồng phòng (Bẩn 4 · Đang dọn 5 · Sạch 6 · Đã kiểm 7 · Không làm phiền 8)', () => {
  const r = vacant(1, 0);
  assert.deepEqual([0, 1, 2, 3, 4].map((t) => mod.displayAfterHousekeeping(r, t)), [4, 5, 6, 7, 8]);
});

test('displayAfterHousekeeping: Đang ở / Đã đặt / Hỏng / Sắp trả GIỮ trạng thái hiển thị', () => {
  assert.equal(mod.displayAfterHousekeeping(occupied(1), 2), 2);
  assert.equal(mod.displayAfterHousekeeping(room(2, { status: 2, displayStatus: 3 }), 4), 3);
  assert.equal(mod.displayAfterHousekeeping(broken(3), 3), 0);
  assert.equal(mod.displayAfterHousekeeping(dueOut(4), 2), 1);
});

test('roomAfterHousekeeping: phòng MỚI (không sửa gốc); cùng giá trị ⇒ CHÍNH phòng cũ (không vẽ lại)', () => {
  const r = vacant(1, 0);
  const next = mod.roomAfterHousekeeping(r, 1);
  assert.notEqual(next, r);
  assert.equal(r.housekeepingStatus, 0);
  assert.equal(next.housekeepingStatus, 1);
  assert.equal(next.displayStatus, 5);
  assert.equal(mod.roomAfterHousekeeping(r, 0), r);
});

test('urgentAfterHousekeeping: suy ra, không sửa tay — Bẩn + nhận hôm nay ⇒ gấp; sạch ⇒ hết gấp; Sắp trả vẫn gấp; Hỏng không gấp', () => {
  const arriving = room(1, { status: 0, displayStatus: 6, housekeepingStatus: 2, arrivalToday: true, urgentClean: false });
  assert.equal(mod.roomAfterHousekeeping(arriving, 0).urgentClean, true);
  const urgent = room(2, { status: 0, displayStatus: 4, housekeepingStatus: 0, arrivalToday: true, urgentClean: true });
  assert.equal(mod.roomAfterHousekeeping(urgent, 2).urgentClean, false);
  assert.equal(mod.roomAfterHousekeeping(dueOut(3, 0, { arrivalToday: true, urgentClean: true }), 2).urgentClean, true);
  assert.equal(mod.roomAfterHousekeeping(room(4, { status: 3, displayStatus: 0, housekeepingStatus: 2, arrivalToday: true }), 0).urgentClean, false);
  assert.equal(mod.roomAfterHousekeeping(room(5, { urgentClean: true, housekeepingStatus: 0 }), 0).urgentClean, true, 'không đổi giá trị ⇒ không tính lại');
});

test('canEditHousekeeping: có quyền + trong tập ⇒ ok; thiếu quyền ⇒ noPermission (xét trước); ngoài tập ⇒ outOfSet; đang ở vẫn sửa được; phòng Hỏng ⇒ outOfOrder (ẩn nút buồng phòng, đổi ở hộp chi tiết — dev mặc định chờ chốt Q1, lượt 5)', () => {
  assert.deepEqual({ ...mod.canEditHousekeeping(vacant(1, 0), true) }, { ok: true, reason: '' });
  assert.deepEqual({ ...mod.canEditHousekeeping(occupied(2), true) }, { ok: true, reason: '' });
  assert.deepEqual({ ...mod.canEditHousekeeping(broken(3), true) }, { ok: false, reason: 'outOfOrder' });
  assert.deepEqual({ ...mod.canEditHousekeeping(broken(3), false) }, { ok: false, reason: 'noPermission' });
  assert.deepEqual({ ...mod.canEditHousekeeping(vacant(1, 0), false) }, { ok: false, reason: 'noPermission' });
  assert.deepEqual({ ...mod.canEditHousekeeping(outOfSet(9), true) }, { ok: false, reason: 'outOfSet' });
  assert.deepEqual({ ...mod.canEditHousekeeping(outOfSet(9), false) }, { ok: false, reason: 'noPermission' });
});

test('applyHousekeeping: lô lẫn lộn ⇒ done / skipped(noChange) / skipped(outOfSet) / error; chỉ phòng done bị thay, thứ tự kết quả theo ids', () => {
  const rooms = [vacant(1, 0), vacant(2, 1), occupied(3, 0), broken(4, 0), outOfSet(9), vacant(5, 0)];
  const out = mod.applyHousekeeping(rooms, [1, 2, 3, 9, 4, 5], 1, { 5: 'ERR-BUSY' });
  assert.deepEqual(out.results.map((r) => [r.roomId, r.outcome, r.skipReason, r.errorCode]), [
    [1, 'done', '', ''], [2, 'skipped', 'noChange', ''], [3, 'done', '', ''], [9, 'skipped', 'outOfSet', ''], [4, 'done', '', ''], [5, 'error', '', 'ERR-BUSY'],
  ]);
  assert.deepEqual({ ...mod.summarizeHousekeeping(out.results) }, { total: 6, done: 3, skipped: 2, error: 1 });
  const byId = new Map(out.rooms.map((r) => [r.id, r]));
  assert.equal(byId.get(1).housekeepingStatus, 1);
  assert.equal(byId.get(1).displayStatus, 5);
  assert.equal(byId.get(3).housekeepingStatus, 1);
  assert.equal(byId.get(3).displayStatus, 2, 'đang ở giữ trạng thái hiển thị');
  assert.equal(byId.get(4).displayStatus, 0, 'hỏng giữ trạng thái hiển thị');
  assert.equal(byId.get(5).housekeepingStatus, 0, 'phòng lỗi KHÔNG đổi');
  assert.equal(byId.get(2), rooms[1], 'phòng bỏ qua giữ tham chiếu');
  assert.equal(rooms[0].housekeepingStatus, 0, 'mảng gốc không bị sửa');
});

test('applyHousekeeping: MỘT phòng; cùng giá trị ⇒ «Không có thay đổi», mảng phòng không thay phòng nào; id lạ ⇒ lỗi NOT_FOUND', () => {
  const rooms = [vacant(1, 2)];
  const same = mod.applyHousekeeping(rooms, [1], 2);
  assert.equal(same.results[0].skipReason, 'noChange');
  assert.equal(same.rooms[0], rooms[0]);
  const lost = mod.applyHousekeeping(rooms, [77], 2);
  assert.deepEqual([lost.results[0].outcome, lost.results[0].errorCode], ['error', 'NOT_FOUND']);
});

test('errorRoomIds + mergeHousekeepingResults: thử lại chỉ dòng lỗi; thay đúng chỗ, giữ thứ tự', () => {
  const rooms = [vacant(1, 0), vacant(2, 0), vacant(3, 0)];
  const first = mod.applyHousekeeping(rooms, [1, 2, 3], 1, { 2: 'ERR-BUSY', 3: 'ERR-STATE' });
  assert.deepEqual(mod.errorRoomIds(first.results), [2, 3]);
  const retry = mod.applyHousekeeping(first.rooms, mod.errorRoomIds(first.results), 1);
  const merged = mod.mergeHousekeepingResults(first.results, retry.results);
  assert.deepEqual(merged.map((r) => [r.roomId, r.outcome]), [[1, 'done'], [2, 'done'], [3, 'done']]);
  assert.deepEqual({ ...mod.summarizeHousekeeping(merged) }, { total: 3, done: 3, skipped: 0, error: 0 });
});

const counts = { vacant: 5, occupied: 1, reserved: 0, outOfOrder: 0, dueOut: 0, total: 6, dirty: 3, cleaning: 1, clean: 1, inspected: 1, doNotDisturb: 0, urgentClean: 1 };

test('countsAfterHousekeeping: giảm ô cũ, tăng ô mới, cộng / trừ «Cần dọn gấp»; không đổi ⇒ cùng tham chiếu; ô nền + Tổng không đổi', () => {
  const before = room(1, { status: 0, displayStatus: 4, housekeepingStatus: 0, arrivalToday: true, urgentClean: true });
  const after = mod.roomAfterHousekeeping(before, 2);
  const next = mod.countsAfterHousekeeping(counts, before, after);
  assert.deepEqual([next.dirty, next.clean, next.urgentClean, next.total, next.vacant], [2, 2, 0, 6, 5]);
  assert.equal(mod.countsAfterHousekeeping(counts, before, before), counts);
  assert.equal(counts.dirty, 3, 'số đếm gốc không bị sửa');
});

test('isHousekeepingValue: chỉ 0–4', () => {
  assert.deepEqual([-1, 0, 4, 5].map(mod.isHousekeepingValue), [false, true, true, false]);
});

// ── ERR-DAY (ui-review R-19, lượt 5): lô dừng giữa chừng ⇒ phần còn lại «chưa xử lý», «Tiếp tục» chỉ gửi các dòng đó ──
test('pendingRows: dòng chưa xử lý giữ buồng phòng cũ, mã lỗi ERR-DAY, thứ tự theo ids; phòng lạ ⇒ mã = id', () => {
  const rows = mod.pendingRows([vacant(1, 0), vacant(2, 3)], [2, 1, 77]);
  assert.deepEqual(rows.map((r) => [r.roomId, r.outcome, r.errorCode, r.from, r.to]), [[2, 'pending', 'ERR-DAY', 3, 3], [1, 'pending', 'ERR-DAY', 0, 0], [77, 'pending', 'ERR-DAY', 0, 0]]);
  assert.equal(rows[2].code, '77');
});

test('pendingRoomIds + mergeHousekeepingResults: «Tiếp tục» thay đúng các dòng chưa xử lý; tổng không đếm chưa xử lý vào đã xử lý / bỏ qua / lỗi', () => {
  const before = [
    { roomId: 1, code: '1', outcome: 'done', skipReason: '', errorCode: '', from: 0, to: 1 },
    ...mod.pendingRows([vacant(2, 0), vacant(3, 0)], [2, 3]),
  ];
  assert.deepEqual(mod.pendingRoomIds(before), [2, 3]);
  assert.deepEqual({ ...mod.summarizeHousekeeping(before) }, { total: 3, done: 1, skipped: 0, error: 0 });
  const after = mod.mergeHousekeepingResults(before, [{ roomId: 2, code: '2', outcome: 'done', skipReason: '', errorCode: '', from: 0, to: 1 }, { roomId: 3, code: '3', outcome: 'done', skipReason: '', errorCode: '', from: 0, to: 1 }]);
  assert.deepEqual(mod.pendingRoomIds(after), []);
  assert.deepEqual({ ...mod.summarizeHousekeeping(after) }, { total: 3, done: 3, skipped: 0, error: 0 });
});
