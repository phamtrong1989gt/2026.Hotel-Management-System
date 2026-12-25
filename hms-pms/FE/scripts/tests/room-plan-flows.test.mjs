// =============================================================================
// room-plan-flows.test.mjs — TEST HÀNH VI của «Sơ đồ phòng» (review lần 2, RP2-01…09): chạy LỚP THẬT (store · loader · picker · housekeeping · hộp buồng phòng) trên máy chủ giả,
//   và chạy nhánh `@if` / `@for` thật của mẫu HTML (xem `_rp-harness.mjs`). Các đường ở đây là đường bản mẫu KHÔNG có: nạp lỗi, đổi lọc, làm mới ngầm, người khác sửa cùng lúc.
//   Chạy: `npm run check:unit` hoặc `node --test scripts/tests/room-plan-flows.test.mjs`.
// =============================================================================

import test from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import { DIR, board, calendar, fire, mountHkDialog, openHkDialog, renderSource, renderTemplate, renders, room, rp, rxjs, world } from './_rp-harness.mjs';

const OLD_NOTE = 'Khách để quên sạc';
const NEW_NOTE = 'Đã gửi lễ tân giữ sạc';
const DIRTY = 0; const CLEANING = 1; const CLEAN = 2; const INSPECTED = 3; const DND = 4;

const shownIds = (w) => w.st.allRooms().map((r) => r.id);
const pickedIds = (w) => w.st.pickedRooms().map((r) => r.id);
const hasSnack = (w, key) => w.snacks.some((s) => s.title.startsWith(key));
/** Bấm một trạng thái ở thanh «n phòng» rồi xác nhận. */
const runBatch = (w, value) => { w.hk.onBatchTarget(value); w.dialogs.at(-1)?.closed.next({ confirmed: true }); };

// ── RP2-01 · hộp buồng phòng: không được làm mất ghi chú ─────────────────────

const dialogWorld = () => world({ rooms: [room(101)], notes: { 101: OLD_NOTE } }).start();
/** Người kia ghi NGAY SAU lần đọc lại của mình, trước lúc lệnh của mình tới máy chủ (RP3-01: bấm Lưu đọc lại trước khi gửi) ⇒ ERR-STATE. */
const othersWriteOnSend = (w, after = () => undefined) => {
  const update = w.server.housekeeping.update;
  w.server.housekeeping.update = (b) => {
    w.server.byId(101).housekeepingStatus = CLEANING;
    w.server.notes.set(101, NEW_NOTE);
    after();
    w.server.housekeeping.update = update;
    return update(b);
  };
};

test('RP2-01a GetRoomDetail lỗi ⇒ Lưu khoá; bấm cũng không gửi Update; ghi chú đang lưu còn nguyên', () => {
  const w = dialogWorld();
  w.server.fail.detail = true;
  const d = openHkDialog(w, 101);
  d.set({ housekeepingStatus: CLEAN });
  assert.equal(d.comp.saveDisabled, true, 'nút Lưu phải khoá khi chưa nạp được chi tiết');
  d.comp.save();
  assert.equal(w.server.log.update.length, 0, 'không được gửi Update');
  assert.equal(w.server.notes.get(101), OLD_NOTE);
  w.dispose();
});

test('RP2-01b «Thử lại» sau lỗi nạp ⇒ có ghi chú, Lưu được', () => {
  const w = dialogWorld();
  w.server.fail.detail = true;
  const d = openHkDialog(w, 101);
  w.server.fail.detail = false;
  d.comp.reload();
  assert.equal(d.comp.saveDisabled, false);
  assert.equal(d.note(), OLD_NOTE);
  d.set({ housekeepingStatus: CLEAN });
  d.comp.save();
  assert.equal(w.server.byId(101).housekeepingStatus, CLEAN);
  assert.equal(w.server.notes.get(101), OLD_NOTE);
  w.dispose();
});

test('RP2-01c ERR-STATE, CHƯA sửa ghi chú ⇒ lấy ghi chú mới của máy chủ; lần Lưu sau không đè', () => {
  const w = dialogWorld();
  const d = openHkDialog(w, 101);
  w.server.byId(101).housekeepingStatus = CLEANING;
  w.server.notes.set(101, NEW_NOTE);
  d.set({ housekeepingStatus: CLEAN });
  d.comp.save();
  assert.equal(d.comp.blockError?.kind, 'errState');
  assert.equal(d.note(), NEW_NOTE, 'ô ghi chú phải mang ghi chú người khác vừa lưu');
  d.set({ housekeepingStatus: CLEAN });
  d.comp.save();
  assert.equal(w.server.byId(101).housekeepingStatus, CLEAN);
  assert.equal(w.server.notes.get(101), NEW_NOTE);
  w.dispose();
});

test('RP2-01d ERR-STATE, ĐÃ sửa ghi chú ⇒ giữ chữ người dùng gõ', () => {
  const w = dialogWorld();
  const d = openHkDialog(w, 101);
  othersWriteOnSend(w);
  d.set({ housekeepingStatus: CLEAN, housekeepingNote: 'tôi đang gõ' });
  d.comp.save();
  assert.equal(d.comp.blockError?.kind, 'errState');
  assert.equal(d.note(), 'tôi đang gõ');
  assert.equal(d.comp.dirty, true);
  w.dispose();
});

test('RP2-01e ERR-STATE rồi nạp lại LỖI ⇒ Lưu khoá, không gửi thêm Update', () => {
  const w = dialogWorld();
  const d = openHkDialog(w, 101);
  othersWriteOnSend(w, () => { w.server.fail.detail = true; });
  d.set({ housekeepingStatus: CLEAN, housekeepingNote: 'tôi đang gõ' });
  d.comp.save();
  assert.equal(d.comp.saveDisabled, true);
  d.comp.save();
  assert.equal(w.server.log.update.length, 1);
  assert.equal(w.server.notes.get(101), NEW_NOTE);
  w.dispose();
});

test('RP2-01f chỉ đổi trạng thái, người khác vừa đổi GHI CHÚ (trạng thái không đổi) ⇒ không đè ghi chú của họ (lessons #19)', () => {
  const w = dialogWorld();
  const d = openHkDialog(w, 101);
  w.server.notes.set(101, NEW_NOTE);
  d.set({ housekeepingStatus: CLEAN });
  d.comp.save();
  assert.equal(w.server.byId(101).housekeepingStatus, CLEAN);
  assert.equal(w.server.notes.get(101), NEW_NOTE);
  w.dispose();
});

// ── RP2-02 · «Hoàn tác» (R-05-03-40) + giá trị mong đợi của lô (R-05-03-8) ───

test('RP2-02a chip «Bẩn» đang bật: phòng vừa đổi rời lưới, «Hoàn tác» vẫn gửi lệnh đảo chiều', () => {
  const w = world({ rooms: [room(101)], tiles: { dirty: true } }).start();
  w.hk.onPick({ room: w.st.roomById(101), value: CLEAN });
  assert.equal(w.st.roomById(101), null, 'điều kiện của ca: phòng đã rời lưới lọc');
  w.actions[0].next();
  assert.deepEqual(w.server.log.quick[1], { roomId: 101, housekeepingStatus: DIRTY, expectedHousekeepingStatus: CLEAN });
  assert.equal(w.server.byId(101).housekeepingStatus, DIRTY);
  w.dispose();
});

test('RP2-02b người khác đổi tiếp rồi làm mới ngầm ⇒ «Hoàn tác» KHÔNG ghi đè họ (expected = giá trị vừa đặt)', () => {
  const w = world({ rooms: [room(101)] }).start();
  w.hk.onPick({ room: w.st.roomById(101), value: CLEAN });
  w.server.byId(101).housekeepingStatus = INSPECTED;
  w.loader.refreshSilently();
  w.actions[0].next();
  assert.equal(w.server.log.quick[1].expectedHousekeepingStatus, CLEAN);
  assert.equal(w.server.byId(101).housekeepingStatus, INSPECTED);
  assert.ok(hasSnack(w, 'room-plan.hk.err.state'), 'phải báo trạng thái đã bị đổi');
  assert.equal(w.st.roomById(101).housekeepingStatus, INSPECTED);
  w.dispose();
});

test('RP2-02c đổi khách sạn sau khi đổi ⇒ «Hoàn tác» không gửi lệnh', () => {
  const w = world({ rooms: [room(101)] }).start();
  w.hk.onPick({ room: w.st.roomById(101), value: CLEAN });
  w.host.roleContext.currentDepartment = 8;
  w.actions[0].next();
  assert.equal(w.server.log.quick.length, 1);
  w.dispose();
});

test('RP2-02d rời màn sau khi đổi ⇒ «Hoàn tác» không gửi lệnh', () => {
  const w = world({ rooms: [room(101)] }).start();
  w.hk.onPick({ room: w.st.roomById(101), value: CLEAN });
  w.host.destroyed = true;
  w.actions[0].next();
  assert.equal(w.server.log.quick.length, 1);
  w.dispose();
});

test('RP2-02e hai lần đổi liên tiếp rồi bấm «Hoàn tác» của lần ĐẦU ⇒ máy chủ trả ERR-STATE, giá trị lần hai còn nguyên', () => {
  const w = world({ rooms: [room(101)] }).start();
  w.hk.onPick({ room: w.st.roomById(101), value: CLEAN });
  w.hk.onPick({ room: w.st.roomById(101), value: INSPECTED });
  w.actions[0].next();
  assert.equal(w.server.byId(101).housekeepingStatus, INSPECTED);
  assert.equal(w.st.roomById(101).housekeepingStatus, INSPECTED);
  w.dispose();
});

test('RP2-02f lô: làm mới ngầm KHÔNG được thay giá trị mong đợi lúc chọn ⇒ không ghi đè người khác', () => {
  const w = world({ rooms: [room(101)] }).start();
  w.picker.onSelectToggle(w.st.roomById(101));
  w.server.byId(101).housekeepingStatus = DND;
  w.loader.refreshSilently();
  runBatch(w, CLEAN);
  assert.equal(w.server.log.batch[0].items[0].expectedHousekeepingStatus, DIRTY);
  assert.equal(w.server.byId(101).housekeepingStatus, DND);
  w.dispose();
});

test('RP2-02g lô: chính mình đổi nhanh sau khi tích ⇒ giá trị mong đợi theo lần ghi của mình (không ERR-STATE oan)', () => {
  const w = world({ rooms: [room(101)] }).start();
  w.picker.onSelectToggle(w.st.roomById(101));
  w.hk.onPick({ room: w.st.roomById(101), value: CLEANING });
  runBatch(w, CLEAN);
  assert.equal(w.server.log.batch[0].items[0].expectedHousekeepingStatus, CLEANING);
  assert.equal(w.server.byId(101).housekeepingStatus, CLEAN);
  w.dispose();
});

// ── RP2-03 · chọn ngày ở Lịch: tạo đơn đúng ngày đã tích ─────────────────────

const calendarWorld = (rooms = [room(101)]) => world({ rooms, view: 'calendar' }).start();
const tick = (w, id, day) => w.picker.onCellClick({ room: w.st.roomById(id), day, shift: false });

/** Bất biến: kế hoạch tạo đơn chỉ được mang ĐÚNG ngày người dùng đã tích; không thì phải bỏ chọn kèm câu báo. */
function assertTickedDayKept(w, ticked) {
  const plan = w.picker.createPlan();
  if (plan) { assert.equal(plan.firstDay, ticked, 'tạo đơn sai ngày'); return; }
  assert.equal(w.st.selection, null);
  assert.notEqual(w.st.selectionNote, '', 'bỏ chọn phải kèm câu báo');
}

test('RP2-03a đổi ngày đầu bị lỗi, tích trên lưới cũ rồi «Thử lại» ⇒ không tạo đơn sai ngày', () => {
  const w = calendarWorld();
  w.host.form.patchValue({ fromDate: new Date(2026, 2, 20) });
  w.server.fail.summary = true;
  w.loader.onDateChanged();
  const ticked = w.st.days[0];
  assert.equal(ticked, '2026-03-10', 'điều kiện của ca: lưới cũ còn hiện');
  tick(w, 101, 0);
  w.server.fail.summary = false;
  w.loader.retryLoad();
  assertTickedDayKept(w, ticked);
  w.dispose();
});

test('RP2-03b tích trên lưới cũ còn mờ trong lúc nạp khoảng mới ⇒ không tạo đơn sai ngày', () => {
  const w = calendarWorld();
  const gate = new rxjs.Subject();
  w.server.hold = gate;
  w.host.form.patchValue({ fromDate: new Date(2026, 2, 20) });
  w.loader.onDateChanged();
  const ticked = w.st.days[0];
  tick(w, 101, 0);
  gate.next(1); gate.complete();
  assertTickedDayKept(w, ticked);
  w.dispose();
});

test('RP2-03c làm mới ngầm cùng bộ ngày ⇒ giữ nguyên ngày đã tích', () => {
  const w = calendarWorld();
  tick(w, 101, 1);
  w.loader.refreshSilently();
  assert.equal(w.picker.createPlan()?.firstDay, '2026-03-11');
  w.dispose();
});

test('RP2-03d một phòng đã tích biến khỏi lưới khi làm mới ⇒ không lặng lẽ tạo đơn thiếu phòng', () => {
  const w = calendarWorld([room(101), room(102)]);
  w.host.form.patchValue({ roomTypeIds: [1] });
  w.loader.reload(true);
  tick(w, 101, 0);
  tick(w, 102, 0);
  w.server.byId(102).roomTypeId = 9;
  w.loader.refreshSilently();
  const plan = w.picker.createPlan();
  assert.equal(plan?.rooms.length ?? 0, w.st.selection?.picks.length ?? 0, 'dải chọn và kế hoạch phải cùng số phòng');
  assert.deepEqual(w.st.selection?.picks.map((p) => p.roomId), [101]);
  assert.notEqual(w.st.selectionNote, '');
  w.dispose();
});

// ── RP2-04 · chế độ gọn phải có «Xem thêm» (R-05-02-31) ──────────────────────

const rooms = (n, from = 100, over = {}) => Array.from({ length: n }, (_, i) => room(from + i, over));

function boardScope(compact, over = {}) {
  const list = rooms(50);
  const tile = (r) => ({ room: r, lock: '', lockText: '', tone: '', flags: [], icon: '', status: '', hkLabel: '', line: '', lineNote: false, aria: '', tip: '', out: false });
  const row = {
    key: 'f1', name: 'Tầng 1', title: '', zone: '', count: 60, aria: '', outOfSet: false, bookingMatch: null, cols: [], pickable: [],
    group: { key: 'f1', rooms: list, total: 60, loading: false, error: '' }, tiles: list.map(tile),
  };
  return {
    loading: false, compact, rows: [row], skeletonRows: [], skeletonTiles: [], emptyKey: '', batchBusy: false, selected: new Set(), highlightRoomId: null,
    hkAllowed: true, hkPendingIds: new Set(), pickState: () => 'none', compactLockText: () => '', compactStatus: () => ({}), compactHk: () => '', compactNote: () => '',
    isOut: () => false, trackRoom: () => 0, ...over,
  };
}

const moreButtons = (els) => els.filter((e) => e.name === 'g-button' && /loadMore\.emit/.test(e.outputs.click ?? ''));

for (const compact of [false, true]) {
  test(`RP2-04 tầng 60 phòng, ${compact ? 'chế độ GỌN' : 'chế độ thẻ'} ⇒ có đúng MỘT nút «Xem thêm»`, () => {
    assert.equal(moreButtons(renderTemplate('parts/room-plan-board.component.html', boardScope(compact))).length, 1);
  });
}

// ── RP2-05 · lô chỉ gồm phòng ĐANG HIỂN THỊ ──────────────────────────────────

const twoTypes = () => world({ rooms: [room(101), room(202, { roomTypeId: 9 })] }).start();
const toggle = (w, id) => w.picker.onSelectToggle(w.st.roomById(id));

test('RP2-05a đổi bộ lọc làm phòng đã tích bị ẩn ⇒ bỏ chọn kèm câu báo; lô không ghi phòng ẩn', () => {
  const w = twoTypes();
  toggle(w, 101);
  w.host.form.patchValue({ roomTypeIds: [9] });
  w.loader.reload(true);
  assert.deepEqual(shownIds(w), [202]);
  assert.deepEqual(pickedIds(w), []);
  assert.ok(hasSnack(w, 'room-plan.hk.cleared'), 'phải có câu báo đã bỏ chọn');
  runBatch(w, CLEAN);
  assert.equal(w.server.log.batch.length, 0);
  w.dispose();
});

test('RP2-05b bật chip làm phòng đã tích bị ẩn ⇒ bỏ chọn', () => {
  const w = world({ rooms: [room(101, { housekeepingStatus: CLEAN }), room(102)] }).start();
  toggle(w, 101);
  w.loader.onChip({ key: 'dirty' });
  assert.deepEqual(shownIds(w), [102]);
  assert.deepEqual(pickedIds(w), []);
  w.dispose();
});

test('RP2-05c đổi lọc BỊ LỖI, tích trên lưới cũ rồi «Thử lại» ⇒ lô không giữ phòng bị ẩn', () => {
  const w = twoTypes();
  w.server.fail.summary = true;
  w.host.form.patchValue({ roomTypeIds: [9] });
  w.loader.reload(true);
  toggle(w, 101);
  w.server.fail.summary = false;
  w.loader.retryLoad();
  assert.deepEqual(shownIds(w), [202]);
  assert.deepEqual(pickedIds(w), []);
  w.dispose();
});

test('RP2-05d làm mới ngầm: phòng đã tích không còn trong tập hiển thị ⇒ bị loại, phòng còn lại giữ', () => {
  const w = world({ rooms: [room(101), room(102)] }).start();
  w.host.form.patchValue({ roomTypeIds: [1] });
  w.loader.reload(true);
  toggle(w, 101);
  toggle(w, 102);
  w.server.byId(102).roomTypeId = 9;
  w.loader.refreshSilently();
  assert.deepEqual(pickedIds(w), [101]);
  w.dispose();
});

test('RP2-05e «Chọn tất cả»: trang chưa nạp vẫn được giữ khi làm mới ngầm; đổi lọc thì bỏ hết', () => {
  const w = world({ rooms: [...rooms(60), room(900, { roomTypeId: 9 })] }).start();
  w.picker.selectAllByFilter();
  assert.equal(pickedIds(w).length, 61);
  w.loader.refreshSilently();
  assert.equal(pickedIds(w).length, 61, 'phòng ở trang chưa nạp vẫn thuộc tập hiển thị theo bộ lọc');
  w.host.form.patchValue({ roomTypeIds: [9] });
  w.loader.reload(true);
  assert.deepEqual(pickedIds(w), []);
  w.dispose();
});

test('RP2-05f đổi nhanh làm phòng đã tích rời chip lọc ⇒ bị loại khỏi lựa chọn', () => {
  const w = world({ rooms: [room(101), room(102)], tiles: { dirty: true } }).start();
  toggle(w, 101);
  toggle(w, 102);
  w.hk.onPick({ room: w.st.roomById(101), value: CLEAN });
  assert.deepEqual(pickedIds(w), [102]);
  w.dispose();
});

test('RP2-05g lưới chưa khớp bộ lọc mới (lượt nạp lỗi) ⇒ «Chọn tất cả» không gom', () => {
  const w = twoTypes();
  w.server.fail.summary = true;
  w.host.form.patchValue({ roomTypeIds: [9] });
  w.loader.reload(true);
  w.picker.selectAllByFilter();
  assert.deepEqual(pickedIds(w), []);
  assert.ok(hasSnack(w, 'room-plan.load.failStale'));
  w.dispose();
});

test('RP2-05h ô lọc trạng thái của Lịch ẩn phòng đã tích ⇒ bỏ ngày của phòng đó kèm câu báo', () => {
  const w = calendarWorld([room(101), room(102, { housekeepingStatus: CLEAN, displayStatus: 6 })]);
  tick(w, 101, 0);
  tick(w, 102, 0);
  w.picker.onStatusesChanged([4]);
  assert.deepEqual(w.st.selection?.picks.map((p) => p.roomId), [101]);
  assert.equal(w.picker.createPlan()?.rooms.length, 1);
  assert.notEqual(w.st.selectionNote, '');
  w.dispose();
});

test('RP2-05i đổi lọc trong lúc lô đang chạy rồi lô lỗi ⇒ không giữ phòng bị ẩn để gửi lại', () => {
  const w = twoTypes();
  toggle(w, 101);
  w.server.holdBatch = new rxjs.Subject();
  runBatch(w, CLEAN);
  w.host.form.patchValue({ roomTypeIds: [9] });
  w.loader.reload(true);
  w.server.holdBatch.error(new Error('net'));
  assert.deepEqual(pickedIds(w), []);
  w.dispose();
});

// ── RP2-13 · «k/n» theo chip · Esc huỷ kéo ──────────────────────────────────

test('RP2-13a chip thu hẹp lưới ⇒ «hiện / tổng» đếm trên phòng đang nạp, không theo bảng số cả tập', () => {
  const { shownOfTotal } = rp('parts/room-plan-status-filter.util');
  const shown = [{ displayStatus: 4 }, { displayStatus: 4 }];
  const totals = { 0: 0, 1: 0, 2: 0, 3: 0, 4: 2, 5: 0, 6: 7, 7: 0, 8: 0 };
  assert.deepEqual(shownOfTotal(shown, [4], totals, true), { shown: 2, total: 2 });
  assert.deepEqual(shownOfTotal(shown, [4], totals, false), { shown: 2, total: 9 });
  assert.deepEqual(shownOfTotal(shown, [], null, false), { shown: 2, total: 2 });
});

test('RP2-13b Esc giữa lúc kéo ⇒ huỷ lượt kéo; nhả chuột sau đó không chọn ô nào', () => {
  const { comp, emitted } = calendar();
  comp.days = ['2026-03-10', '2026-03-11'];
  comp.systemDate = '2026-03-10';
  const row = { room: room(101), marks: [] };
  comp.onFreeDown(row, 0, { button: 0, pointerType: 'mouse', shiftKey: false });
  assert.equal(comp.cancelDrag(), true);
  comp.onPointerUp();
  comp.onFree(row, 0, { shiftKey: false });
  assert.deepEqual(emitted, []);
  assert.equal(comp.cancelDrag(), false, 'không còn lượt kéo ⇒ Esc đi tiếp (bỏ chọn)');
});

// ── RP2-06 · «Xem thêm» không trộn hai bộ lọc ───────────────────────────────

test('RP2-06 đổi lọc bị lỗi (còn lưới cũ) rồi «Xem thêm» ⇒ không nối trang của bộ lọc mới vào phòng bộ lọc cũ', () => {
  const w = world({ rooms: [...rooms(60), ...rooms(60, 900, { roomTypeId: 9 })] }).start();
  w.server.fail.summary = true;
  w.host.form.patchValue({ roomTypeIds: [9] });
  w.loader.reload(true);
  w.server.fail.summary = false;
  w.loader.onLoadMore('f1');
  assert.equal(new Set(w.st.groupByKey('f1').rooms.map((r) => r.roomTypeId)).size, 1);
  w.dispose();
});

// ── RP2-08 · bảng kết quả lô ────────────────────────────────────────────────

const resultButtons = (error, pending) => renderTemplate('parts/room-plan-hk-result.component.html', {
  counts: { error, pending }, data: { resume: () => undefined }, busy: '', asking: false,
}).filter((e) => e.name === 'g-button').map((e) => e.outputs.click);

test('RP2-08 lô dừng giữa chừng (còn phòng chưa xử lý) ⇒ chỉ «Tiếp tục», không «Thử lại»', () => {
  assert.deepEqual(resultButtons(1, 2), ['copy()', 'close()', 'resume()']);
  assert.deepEqual(resultButtons(1, 0), ['copy()', 'close()', 'retry()']);
  assert.deepEqual(resultButtons(0, 0), ['close()']);
});

// ── RP2-09 · phòng không đổi được không có ô chọn ────────────────────────────

const checkboxes = (els) => els.filter((e) => e.name === 'input' && e.attrs.type === 'checkbox');

for (const compact of [false, true]) {
  test(`RP2-09a phòng bị khoá (${compact ? 'chế độ gọn' : 'thẻ'}) không vẽ ô chọn`, () => {
    const scope = boardScope(compact, { compactLockText: () => 'Phòng hỏng' });
    for (const t of scope.rows[0].tiles) { t.lock = 'outOfOrder'; t.lockText = 'Phòng hỏng'; }
    assert.equal(checkboxes(renderTemplate('parts/room-plan-board.component.html', scope)).length, 0);
  });
}

test('RP2-09b «Chọn tất cả» nói số phòng bị bỏ', () => {
  const w = world({ rooms: [room(101), room(102, { status: 3, displayStatus: 0 })] }).start();
  w.picker.selectAllByFilter();
  assert.deepEqual(pickedIds(w), [101]);
  assert.ok(w.snacks.some((s) => s.title.includes('"n":"1"') && s.title.includes('"m":"1"')), JSON.stringify(w.snacks));   // số trong câu qua sentenceNumber (chuỗi «1», «1.000») — dev 2026-12-24 S2
  w.dispose();
});

// ── RP3-01 · người khác đổi GHI CHÚ trong lúc mình đang gõ: cảnh báo, bấm Lưu lần nữa mới ghi ─

const MINE = 'Máy lạnh kêu to, đã báo kỹ thuật';

test('RP3-01a đã sửa ghi chú, người khác vừa đổi ghi chú ⇒ KHÔNG gửi, cho thấy ghi chú của họ, giữ chữ đang gõ; Lưu lần nữa mới ghi', () => {
  const w = dialogWorld();
  const d = openHkDialog(w, 101);
  w.server.notes.set(101, NEW_NOTE);
  d.set({ housekeepingNote: MINE });
  d.comp.save();
  assert.equal(w.server.log.update.length, 0, 'lần bấm đầu không được gửi Update');
  assert.equal(w.server.notes.get(101), NEW_NOTE);
  assert.equal(d.comp.blockError?.theirNote, NEW_NOTE, 'phải cho người dùng thấy ghi chú của người kia');
  assert.equal(d.note(), MINE, 'giữ chữ đang gõ');
  assert.equal(d.closed.length, 0);
  assert.equal(d.comp.saveDisabled, false);
  d.comp.save();
  assert.equal(w.server.notes.get(101), MINE);
  assert.equal(d.closed.length, 1);
  w.dispose();
});

test('RP3-01b người khác vừa XOÁ ghi chú ⇒ vẫn cảnh báo (ghi chú của họ = rỗng), chưa gửi', () => {
  const w = dialogWorld();
  const d = openHkDialog(w, 101);
  w.server.notes.set(101, '');
  d.set({ housekeepingNote: MINE });
  d.comp.save();
  assert.equal(w.server.log.update.length, 0);
  assert.equal(d.comp.blockError?.theirNote, '');
  w.dispose();
});

test('RP3-01c ERR-STATE kèm ghi chú đã đổi ⇒ câu báo cho thấy ghi chú của người kia', () => {
  const w = dialogWorld();
  const d = openHkDialog(w, 101);
  d.set({ housekeepingStatus: CLEAN, housekeepingNote: MINE });
  othersWriteOnSend(w);
  d.comp.save();
  assert.equal(d.comp.blockError?.kind, 'errState');
  assert.equal(d.comp.blockError?.theirNote, NEW_NOTE);
  assert.equal(d.note(), MINE);
  w.dispose();
});

test('RP3-01d đọc lại lỗi lúc Lưu ⇒ không ghi mù; «Thử lại» xong cho thấy ghi chú người kia rồi mới ghi được', () => {
  const w = dialogWorld();
  const d = openHkDialog(w, 101);
  w.server.notes.set(101, NEW_NOTE);
  d.set({ housekeepingNote: MINE });
  w.server.fail.detail = true;
  d.comp.save();
  assert.equal(w.server.log.update.length, 0);
  assert.equal(d.comp.saveDisabled, true);
  w.server.fail.detail = false;
  d.comp.reload();
  assert.equal(d.comp.blockError?.theirNote, NEW_NOTE);
  assert.equal(d.note(), MINE);
  d.comp.save();
  assert.equal(w.server.notes.get(101), MINE);
  w.dispose();
});

test('RP3-01e không ai đổi ghi chú ⇒ MỘT lần Lưu là ghi, không cảnh báo', () => {
  const w = dialogWorld();
  const d = openHkDialog(w, 101);
  d.set({ housekeepingNote: MINE });
  d.comp.save();
  assert.equal(w.server.notes.get(101), MINE);
  assert.equal(d.closed.length, 1);
  w.dispose();
});

test('RP3-01f người khác đổi cả trạng thái lẫn ghi chú ⇒ lần Lưu thứ hai KHÔNG lặng lẽ đè trạng thái của họ', () => {
  const w = dialogWorld();
  const d = openHkDialog(w, 101);
  w.server.byId(101).housekeepingStatus = CLEANING;
  w.server.notes.set(101, NEW_NOTE);
  d.set({ housekeepingStatus: CLEAN, housekeepingNote: MINE });
  d.comp.save();
  assert.equal(w.server.log.update.length, 0);
  d.comp.save();
  assert.equal(w.server.byId(101).housekeepingStatus, CLEANING);
  assert.equal(d.comp.blockError?.kind, 'errState');
  w.dispose();
});

test('RP3-01g mẫu hộp: ghi chú người kia nằm trong khung cuộn có trần của lõi, rê chuột thấy đủ', () => {
  const long = Array.from({ length: 40 }, (_, i) => `Dòng ${i}`).join('\n');
  const els = renderTemplate('parts/room-plan-hk-dialog.component.html', {
    blockError: { kind: 'noteConflict', text: 'x', theirNote: long }, lock: { ok: true }, data: { room: { code: '101' } }, loading: false, hasDetail: true, skeleton: false,
    advancedNotes: [], saving: false, saveDisabled: false,
  });
  const box = els.find((e) => e.cls.includes('rp-hkd__theirs'));
  assert.ok(box, 'phải vẽ khung ghi chú của người kia');
  assert.ok(box.cls.includes('g-scroll-frame') && box.cls.includes('g-scroll-frame--max'));
  assert.equal(box.inputs.title, long);
});

// ── RP3-02 / 03 · thao tác KHÔNG đổi gì thì không bỏ chọn, không đặt lại phân trang ─

test('RP3-02a «Hôm nay» khi đang ở đúng ngày mặc định ⇒ giữ ngày đã tích', () => {
  const w = calendarWorld();
  tick(w, 101, 0);
  w.loader.today();
  assert.equal(w.st.selection?.picks.length, 1);
  assert.equal(w.st.selectionNote, '');
  w.dispose();
});

test('RP3-02b «Hôm nay» khi đang ở ngày khác ⇒ vẫn bỏ chọn kèm câu báo', () => {
  const w = calendarWorld();
  w.host.form.patchValue({ fromDate: new Date(2026, 2, 20) });
  w.loader.onDateChanged();
  tick(w, 101, 0);
  assert.ok(w.st.selection, 'điều kiện của ca: đã tích một ngày');
  w.loader.today();
  assert.equal(w.st.selection, null);
  assert.notEqual(w.st.selectionNote, '');
  w.dispose();
});

test('RP3-03a «Xoá lọc» khi không có gì để xoá ⇒ giữ số trang đã «Xem thêm» và phòng đã tích', () => {
  const w = world({ rooms: rooms(60) }).start();
  w.loader.onLoadMore('f1');
  toggle(w, 155);
  w.loader.clearFilters();
  assert.equal(shownIds(w).length, 60);
  assert.deepEqual(pickedIds(w), [155]);
  w.dispose();
});

test('RP3-03b «Xoá lọc» khi không có gì để xoá ⇒ giữ ngày đã tích ở Lịch', () => {
  const w = calendarWorld();
  tick(w, 101, 0);
  w.loader.clearFilters();
  assert.equal(w.st.selection?.picks.length, 1);
  w.dispose();
});

// ── RP3-04 · «Cả tầng» khi còn phòng chưa nạp ───────────────────────────────

/** Vẽ ô chọn tầng của bảng gọn từ component THẬT + mẫu thật. */
function floorBox(w) {
  const { comp, emitted } = board({ zones: w.st.zones, groups: w.st.groups, outGroup: null, outOfSetCount: 0, hkAllowed: true, compact: true, selected: w.st.selected });
  const els = renderTemplate('parts/room-plan-board.component.html', comp);
  const box = els.find((e) => e.name === 'input' && /selectMany|toggleFloor/.test(e.outputs.change ?? ''));
  assert.ok(box, 'phải có ô chọn của tầng');
  return { comp, emitted, box, label: els.find((e) => e.cls.includes('rp-pickfloor')) };
}

/** Trình duyệt lật ô rồi mới phát `change`: chạy đúng mã xử lý của mẫu, trả trạng thái DOM sau đó. */
function clickBox(box) {
  const dom = { checked: !box.inputs.checked, indeterminate: false };
  new Function('__s', '$event', '$any', `with (__s) { ${box.outputs.change}; }`)(box.scope, { target: dom }, (x) => x);
  return dom;
}

/** Một lần bấm ô tầng trọn vòng: bấm → trang đổi lựa chọn → vẽ lại. */
function pressFloor(w) {
  const before = floorBox(w);
  const dom = clickBox(before.box);
  w.picker.onSelectMany(before.emitted[0]);
  return { before, dom, after: floorBox(w) };
}

test('RP3-04a còn 10 phòng chưa nạp ⇒ chọn hết phòng đang hiện vẫn là MỘT PHẦN, nhãn nói «phòng đang hiện»', () => {
  const w = world({ rooms: rooms(60) }).start();
  const { after } = pressFloor(w);
  assert.equal(pickedIds(w).length, 50);
  assert.equal(after.box.inputs.checked, false);
  assert.equal(after.box.inputs.indeterminate, true);
  assert.match(String(after.label.inputs.title), /^room-plan\.hk\.pickShown .*"n":10/);
  assert.match(String(after.box.inputs['aria-label']), /^room-plan\.hk\.pickShown /);
  w.dispose();
});

test('RP3-04b bấm lần nữa ⇒ bỏ chọn được; ô trên màn không lệch với trạng thái đã vẽ', () => {
  const w = world({ rooms: rooms(60) }).start();
  pressFloor(w);
  const { before, dom } = pressFloor(w);
  assert.equal(before.emitted[0].on, false);
  assert.equal(pickedIds(w).length, 0);
  // Angular chỉ ghi DOM khi giá trị ràng buộc ĐỔI ⇒ bộ xử lý phải trả ô về đúng giá trị đã vẽ trước khi trang cập nhật.
  assert.deepEqual(dom, { checked: before.box.inputs.checked, indeterminate: before.box.inputs.indeterminate });
  w.dispose();
});

test('RP3-04c tầng đã nạp đủ ⇒ chọn hết là ĐỦ (không một phần), bấm lại bỏ chọn', () => {
  const w = world({ rooms: rooms(30) }).start();
  const first = pressFloor(w);
  assert.equal(first.after.box.inputs.checked, true);
  assert.equal(first.after.box.inputs.indeterminate, false);
  pressFloor(w);
  assert.equal(pickedIds(w).length, 0);
  w.dispose();
});

// ── RP3-05 · đổi nhanh LỖI thì phòng đã tích trở lại lựa chọn ───────────────

const chipWorld = () => world({ rooms: [room(101), room(102)], tiles: { dirty: true } }).start();
const quick = (w, id, value) => w.hk.onPick({ room: w.st.roomById(id), value });

for (const [kind, name] of [['net', 'lỗi mạng'], ['busy', 'ERR-BUSY']]) {
  test(`RP3-05 ${name} khi chip đang lọc ⇒ phòng trở lại lưới thì trở lại lựa chọn với giá trị mong đợi lúc tích`, () => {
    const w = chipWorld();
    toggle(w, 101);
    w.server.fail.quick = kind;
    quick(w, 101, CLEAN);
    assert.ok(shownIds(w).includes(101), 'điều kiện của ca: phòng đã trở lại lưới');
    assert.deepEqual(pickedIds(w), [101]);
    assert.equal(w.st.pickedRooms()[0].housekeepingStatus, DIRTY);
    w.dispose();
  });
}

test('RP3-05c làm mới ngầm trong lúc đang ghi rồi LỖI ⇒ vẫn trở lại lựa chọn', () => {
  const w = chipWorld();
  toggle(w, 101);
  w.server.holdQuick = new rxjs.Subject();
  quick(w, 101, CLEAN);
  w.loader.refreshSilently();
  assert.ok(!shownIds(w).includes(101), 'đang ghi: giá trị đang chờ được phủ lên lượt làm mới');
  assert.deepEqual(pickedIds(w), [], 'đang ghi: chưa tích lại');
  w.server.holdQuick.error(new Error('net'));
  assert.deepEqual(pickedIds(w), [101]);
  w.dispose();
});

test('RP3-05d ghi THÀNH CÔNG ⇒ phòng rời tập hiển thị vẫn bỏ chọn, không báo đè «Hoàn tác»', () => {
  const w = chipWorld();
  toggle(w, 101);
  w.server.holdQuick = new rxjs.Subject();
  quick(w, 101, CLEAN);
  w.loader.refreshSilently();
  w.server.holdQuick.next();
  assert.deepEqual(pickedIds(w), []);
  assert.equal(w.snacks.at(-1).action, 'room-plan.hk.undo');
  w.dispose();
});

test('RP3-05e đổi bộ lọc trong lúc đang ghi rồi LỖI ⇒ KHÔNG tích lại (lựa chọn cũ đã bỏ)', () => {
  const w = chipWorld();
  toggle(w, 101);
  w.server.holdQuick = new rxjs.Subject();
  quick(w, 101, CLEAN);
  w.host.form.patchValue({ roomTypeIds: [1] });
  w.loader.reload(true);
  w.server.holdQuick.error(new Error('net'));
  assert.ok(shownIds(w).includes(101));
  assert.deepEqual(pickedIds(w), []);
  w.dispose();
});

// ── RP4 · tìm phòng + hộp buồng phòng đang lưu ──────────────────────────────

const find = (w, keyword) => { w.host.form.patchValue({ keyword }); w.finder.findRoom(); };
const source = (file) => readFileSync(join(DIR, ...file.split('/')), 'utf8');

for (const [way, clear] of [
  ['«Xoá lọc»', (w) => w.loader.clearFilters()],
  ['xoá ô rồi Enter', (w) => find(w, '')],
  ['đổi chế độ xem', (w) => { w.host.form.patchValue({ view: 'calendar' }); w.loader.onViewChanged(); }],
]) {
  test(`RP4-01 tìm đang chờ rồi ${way} ⇒ câu trả lời cũ bị bỏ`, () => {
    const w = world({ rooms: [room(101), room(102)] }).start();
    w.server.holdSearch = new rxjs.Subject();
    find(w, '101');
    clear(w);
    w.server.holdSearch.next();
    assert.equal(w.st.highlightRoomId, null);
    assert.equal(w.st.hits, null);
    w.dispose();
  });
}

test('RP4-01b xoá chữ trong ô (không bấm Enter) cũng đi đường bỏ tìm chung', () => {
  assert.match(source('room-plan.component.ts'), /ctl\('keyword'\)[\s\S]{0,160}clearSearch\(\)/);
});

test('RP4-01c đang nạp nối tới trang của phòng rồi «Xoá lọc» ⇒ không tô sáng lại', () => {
  const w = world({ rooms: [room(101), room(102), room(103)], pageSize: 2 }).start();
  w.server.holdRooms = new rxjs.Subject();
  find(w, '103');
  const pending = w.server.holdRooms;
  w.server.holdRooms = null;
  w.st.clearSearch();
  pending.next();
  assert.equal(w.st.highlightRoomId, null);
  w.dispose();
});

test('RP4-02a tìm khi lần nạp đầu chưa về ⇒ không báo «không khớp»; lưới về thì tới phòng', () => {
  const w = world({ rooms: [room(101)] });
  w.server.hold = new rxjs.Subject();
  w.st.firstLoading = true;
  w.start();
  find(w, '101');
  assert.equal(w.st.keywordNote, null);
  w.server.hold.next();
  w.server.hold.complete();
  assert.equal(w.st.highlightRoomId, 101);
  w.dispose();
});

test('RP4-02b tìm lúc chế độ vừa đổi chưa có dữ liệu ⇒ chờ lưới, không báo «không khớp»', () => {
  const w = world({ rooms: [room(101)] }).start();
  w.server.hold = new rxjs.Subject();
  w.host.form.patchValue({ view: 'calendar' });
  w.loader.onViewChanged();
  find(w, '101');
  assert.equal(w.st.keywordNote, null);
  w.server.hold.next();
  w.server.hold.complete();
  assert.equal(w.st.highlightRoomId, 101);
  w.dispose();
});

test('RP4-02c lưới đã có dữ liệu mà không phòng nào khớp ⇒ vẫn báo «không khớp»', () => {
  const w = world({ rooms: [room(101)] }).start();
  find(w, '999');
  assert.equal(w.st.keywordNote, 'room-plan.noMatch');
  w.dispose();
});

test('RP4-03a đang lưu ⇒ ghi chú chỉ đọc + ô trạng thái khoá; lưu xong ghi đúng', () => {
  const w = dialogWorld();
  const d = openHkDialog(w, 101);
  d.set({ housekeepingNote: NEW_NOTE });
  w.server.holdDetail = new rxjs.Subject();
  d.comp.save();
  assert.equal(d.comp.noteOptions.readonly, true);
  assert.equal(d.comp.form.get('housekeepingStatus').disabled, true);
  w.server.holdDetail.next();
  assert.equal(w.server.notes.get(101), NEW_NOTE);
  w.dispose();
});

test('RP4-03b lượt lưu hỏng ⇒ hai ô mở lại, chữ đã gõ còn nguyên', () => {
  const w = dialogWorld();
  const d = openHkDialog(w, 101);
  d.set({ housekeepingNote: NEW_NOTE });
  w.server.holdDetail = new rxjs.Subject();
  d.comp.save();
  w.server.holdDetail.error(new Error('net'));
  assert.equal(d.comp.noteOptions.readonly, false);
  assert.equal(d.comp.form.get('housekeepingStatus').disabled, false);
  assert.equal(d.note(), NEW_NOTE);
  w.dispose();
});

test('RP4-04a tìm lại ĐÚNG phòng đó ⇒ thân cuộn tới lần nữa (Bảng phòng + Lịch)', () => {
  const w = world({ rooms: [room(101)] }).start();
  find(w, '101');
  const first = w.st.highlightTick;
  find(w, '101');
  assert.ok(w.st.highlightTick > first);
  const { comp } = board({ zones: [], groups: {}, highlightRoomId: 101 });
  for (const part of [comp, calendar().comp]) {
    part.highlightRoomId = 101;
    renders.length = 0;
    part.ngOnChanges({ highlightTick: {} });
    assert.equal(renders.filter((f) => String(f).includes('data-rp-room')).length, 1);
  }
  assert.equal(source('room-plan.component.html').split('[highlightTick]="st.highlightTick"').length - 1, 2);
  w.dispose();
});

test('RP4-04b Chế độ gọn tô cả dòng của phòng tìm thấy', () => {
  const { comp } = board({ zones: [], groups: {}, compact: true, highlightRoomId: 101 });
  assert.equal(comp.compactRowTone({ id: 101 }, 0), 'primary');
  assert.equal(comp.compactRowTone({ id: 102 }, 1), null);
  assert.match(source('parts/room-plan-board.component.html'), /<g-simple-table[^>]*\[rowTone\]="compactRowTone"/);
});

// ── RP5 · thang Giờ: quét chọn giờ để tạo đơn (R-05-01-53) ──────────────────

/** Lịch thang Giờ giả: khung 2 ngày rộng 480px (10px một giờ), một dòng phòng khoá 'r'. */
const hourCalendar = (over = {}) => {
  const { comp, emitted } = calendar();
  Object.assign(comp, { days: ['2026-12-01', '2026-12-02'], systemDate: '2026-12-01', scale: 'hour', canSelect: true }, over.inputs);
  comp.hourSelect = { emit: (e) => emitted.push(e) };
  const layer = { dataset: { rpHour: 'r' }, getBoundingClientRect: () => ({ left: 0, width: 480 }) };
  const doc = { move: null, addEventListener: (_n, f) => { doc.move = f; }, removeEventListener: () => { doc.move = null; } };
  Object.assign(comp.host.nativeElement, { querySelector: () => layer, ownerDocument: doc });
  const shown = over.room ?? room(101, { bars: [], blockSpans: [] });
  const target = (onBar) => ({ closest: (sel) => (sel.includes('rp-hbar') ? (onBar ? {} : null) : sel === '.rp-hour' ? layer : null) });
  const down = (hour, onBar = false) => {
    comp.rowByKey = new Map([['r', { key: 'r', room: shown }]]);   // mỗi lượt kéo dựng lại dòng từ dữ liệu (ở đây trống) ⇒ đặt lại dòng giả
    comp.onGridDown({ target: target(onBar), button: 0, buttons: 1, clientX: hour * 10 + 5, pointerType: 'mouse', preventDefault: () => undefined });
  };
  const move = (hour) => doc.move?.({ buttons: 1, clientX: hour * 10 + 5 });
  return { comp, emitted, down, move, doc };
};
const picked = (e) => [e.checkIn, e.checkOut, e.stoppedAt];

test('RP5-01 kéo từ 14 tới 17 giờ ⇒ chọn 14:00 → 18:00; thôi nghe chuột sau khi thả', () => {
  const c = hourCalendar();
  c.down(14);
  c.move(17);
  c.comp.onPointerUp();
  assert.deepEqual(picked(c.emitted[0]), ['2026-12-01T14:00', '2026-12-01T18:00', null]);
  assert.equal(c.doc.move, null);
});

test('RP5-02 bấm một lần ⇒ đúng 1 giờ', () => {
  const c = hourCalendar();
  c.down(9);
  c.comp.onPointerUp();
  assert.deepEqual(picked(c.emitted[0]), ['2026-12-01T09:00', '2026-12-01T10:00', null]);
});

test('RP5-03 kéo qua giờ đã có đơn ⇒ dừng trước đơn; bấm đúng giờ đã bị giữ ⇒ chỉ báo bận', () => {
  const bars = [{ reservationRoomId: 1, status: 1, rentalType: 0, checkInTime: '2026-12-01T13:00:00', checkOutTime: '2026-12-02T12:00:00' }];
  const c = hourCalendar({ room: room(101, { bars, blockSpans: [] }) });
  c.down(9);
  c.move(20);
  c.comp.onPointerUp();
  assert.deepEqual(picked(c.emitted[0]), ['2026-12-01T09:00', '2026-12-01T13:00', '2026-12-01T13:00']);
  c.down(15);
  c.comp.onPointerUp();
  assert.deepEqual(picked(c.emitted[1]), [null, null, null]);
});

for (const [way, run] of [
  ['bấm vào thanh đơn', (c) => c.down(9, true)],
  ['Esc giữa lúc kéo', (c) => { c.down(9); assert.equal(c.comp.cancelDrag(), true); }],
  ['hệ thống huỷ thao tác chuột', (c) => { c.down(9); c.comp.onPointerCancel(); }],
]) {
  test(`RP5-04 ${way} ⇒ không chọn gì`, () => {
    const c = hourCalendar();
    run(c);
    c.comp.onPointerUp();
    assert.equal(c.emitted.length, 0);
    assert.equal(c.doc.move, null);
  });
}

for (const [why, over] of [
  ['không có quyền tạo đơn', { inputs: { canSelect: false } }],
  ['giờ của ngày trước ngày hệ thống', { inputs: { systemDate: '2026-12-02' } }],
  ['phòng ngoài tập cho thuê', { room: room(101, { bars: [], blockSpans: [], outOfSetReason: 1 }) }],
]) {
  test(`RP5-05 ${why} ⇒ không bắt đầu chọn`, () => {
    const c = hourCalendar(over);
    c.down(9);
    c.comp.onPointerUp();
    assert.equal(c.emitted.length, 0);
  });
}

const hourWorld = () => {
  const w = world({ rooms: [room(101), room(102)] }).start();
  w.host.form.patchValue({ scale: 'hour' });
  return w;
};
const pickHours = (w, checkIn, checkOut, over = {}) => w.picker.onHourSelect({ room: w.st.roomById(101), checkIn, checkOut, stoppedAt: null, ...over });

test('RP5-06 chọn 4 giờ ⇒ dải chọn có tóm tắt; Tạo đơn mang đúng giờ, loại Theo giờ', () => {
  const w = hourWorld();
  pickHours(w, '2026-03-10T14:00', '2026-03-10T18:00');
  assert.match(w.st.hourSummary, /room-plan\.hour\.summary .*"room":"101".*"hours":4/);
  const plan = w.picker.createPlan();
  assert.deepEqual(plan.rooms.map((r) => r.id), [101]);
  assert.equal(plan.firstDay, '2026-03-10');
  assert.deepEqual(plan.stay, { checkIn: '2026-03-10T14:00', checkOut: '2026-03-10T18:00', rentalType: 1 });
  w.dispose();
});

test('RP5-07 kéo sang ngày khác ⇒ loại Theo ngày; thang Ngày không lấy đoạn giờ', () => {
  const w = hourWorld();
  pickHours(w, '2026-03-10T22:00', '2026-03-11T08:00');
  assert.equal(w.picker.createPlan().stay.rentalType, 0);
  w.host.form.patchValue({ scale: 'day' });
  assert.equal(w.picker.createPlan(), null);
  w.dispose();
});

test('RP5-08 giờ đã bị giữ ⇒ báo, giữ nguyên đoạn đang chọn', () => {
  const w = hourWorld();
  pickHours(w, '2026-03-10T14:00', '2026-03-10T18:00');
  pickHours(w, null, null);
  assert.match(w.st.selectionNote, /room-plan\.err\.hourBusy/);
  assert.equal(w.st.hourPick.checkIn, '2026-03-10T14:00');
  w.dispose();
});

for (const [way, change] of [
  ['«Bỏ chọn»', (w) => w.picker.clearSelection()],
  ['đổi bộ lọc', (w) => { w.host.form.patchValue({ roomTypeIds: [1] }); w.loader.reload(true); }],
  ['đổi chế độ xem', (w) => { w.host.form.patchValue({ view: 'calendar' }); w.loader.onViewChanged(); }],
  ['lọc trạng thái ẩn phòng', (w) => w.picker.onStatusesChanged([9])],
]) {
  test(`RP5-09 ${way} ⇒ bỏ đoạn giờ đang chọn`, () => {
    const w = hourWorld();
    pickHours(w, '2026-03-10T14:00', '2026-03-10T18:00');
    change(w);
    assert.equal(w.st.hourPick, null);
    assert.equal(w.picker.createPlan(), null);
    w.dispose();
  });
}

test('RP5-10 màn nối đủ dây: lưới nhận / phát đoạn giờ, hộp tạo đơn nhận giờ đã quét, hết câu «chỉ để xem»', () => {
  const html = source('room-plan.component.html');
  assert.match(html, /\[hourPick\]="st\.hourPick"/);
  assert.match(html, /\(hourSelect\)="picker\.onHourSelect\(\$event\)"/);
  assert.doesNotMatch(html + source('i18n/vi.json'), /viewOnly/);
  assert.match(source('room-plan.component.ts'), /stay: plan\.stay/);
  assert.match(source('room-plan.component.ts'), /this\.st\.hourPick/);
  const create = source('create/room-plan-create.component.ts');
  assert.match(create, /rentalType: \[data\.stay\?\.rentalType \?\? RENTAL\.Day\]/);
  assert.match(create, /stayFits\(picked, rentalType\)/);
  assert.match(source('room-plan.component.scss'), /\.rp-updated \{[^}]*order: -1;/);
});

// ── RP6 · theo review chọn giờ (2026-12-08) ─────────────────────────────────

test('RP6-01 thuê Theo ngày: mốc 00:00 đổi sang giờ chuẩn (đúng giờ máy chủ sẽ lưu); Theo giờ giữ nguyên', () => {
  const { storedStay } = rp('room-plan.util');
  const run = (checkIn, checkOut, rental, stdIn = '15:00', stdOut = '11:00') => storedStay({ checkIn, checkOut }, rental, stdIn, stdOut);
  assert.deepEqual(run('2026-03-11T00:00', '2026-03-12T10:00', 0), { checkIn: '2026-03-11T15:00', checkOut: '2026-03-12T10:00', changed: true });
  assert.deepEqual(run('2026-03-10T14:00', '2026-03-12T00:00', 0), { checkIn: '2026-03-10T14:00', checkOut: '2026-03-12T11:00', changed: true });
  assert.deepEqual(run('2026-03-10T00:00', '2026-03-11T00:00', 0, null, ''), { checkIn: '2026-03-10T14:00', checkOut: '2026-03-11T12:00', changed: true });
  assert.deepEqual(run('2026-03-10T22:00', '2026-03-11T00:00', 1), { checkIn: '2026-03-10T22:00', checkOut: '2026-03-11T00:00', changed: false });
});

/** Gọi `applyStay` THẬT của hộp tạo đơn trên một hộp giả (chỉ các trường nó đọc). */
const applyStay = (stay, rentalType) => {
  const { RoomPlanCreateComponent } = rp('create/room-plan-create.component');
  const box = {
    data: { stay, firstDay: stay.checkIn.slice(0, 10), lastDay: stay.checkIn.slice(0, 10), systemDate: '2026-03-10' },
    context: { checkInTimeStandard: '14:00', checkOutTimeStandard: '12:00' },
    translate: { instant: (k) => k }, stayNote: 'cu', sent: null,
    form: { patchValue: (v) => { box.sent = v; } },
    revalidate: () => undefined, refreshCheckOutMin: () => undefined,
  };
  RoomPlanCreateComponent.prototype.applyStay.call(box, rentalType);
  const { toStamp } = rp('room-plan.util');
  const stamp = (day, time) => `${toStamp(day).slice(0, 10)}T${time}`;   // ô ngày + ô giờ của form
  return [stamp(box.sent.stayFrom, box.sent.timeIn), stamp(box.sent.stayTo, box.sent.timeOut), box.stayNote];
};

test('RP6-02 hộp tạo đơn: đoạn quét chạm 00:00, loại Theo ngày ⇒ ô giờ hiện giờ chuẩn kèm câu báo', () => {
  assert.deepEqual(applyStay({ checkIn: '2026-03-10T14:00', checkOut: '2026-03-12T00:00', rentalType: 0 }, 0),
    ['2026-03-10T14:00', '2026-03-12T12:00', 'room-plan.create.stdTime']);
});

test('RP6-03 hộp tạo đơn: Theo giờ giữ đúng đoạn quét, không câu báo', () => {
  assert.deepEqual(applyStay({ checkIn: '2026-03-10T14:00', checkOut: '2026-03-10T18:00', rentalType: 1 }, 1),
    ['2026-03-10T14:00', '2026-03-10T18:00', '']);
});

// ── RP7 · hộp «Tạo đơn» kiểu «Thêm mới» (2026-12-08) — gọi PHƯƠNG THỨC THẬT trên hộp giả ───────────

/** Một dòng phòng giả (chỉ các trường các phương thức dưới đây đọc). */
const createRow = (id, guests, manual = null) => {
  const control = { value: guests, setValue(v) { this.value = v; } };
  return { id, manual, manualError: null, error: null, capacity: null, roomTypeId: null, roomTypeName: '', form: { invalid: false, get: () => control } };
};
const createProto = () => rp('create/room-plan-create.component').RoomPlanCreateComponent.prototype;

test('RP7-01 hộp tạo đơn: thiếu quyền ⇒ bản nháp không mang giá tay / tiền cọc; có quyền ⇒ giá trị đi theo đúng phòng', () => {
  const draftOf = (allowed) => createProto().draft.call({
    form: { getRawValue: () => ({ ordererFullName: 'A', bookingName: '', holdUntil: null, depositAmount: 500, depositServiceId: 7, depositPaymentRef: 'x' }) },
    stay: () => ({ checkIn: '2026-03-10T14:00', checkOut: '2026-03-11T12:00' }),
    canDeposit: allowed, canManualPrice: allowed, depositRead: () => ({ kind: 'ok', value: 500 }),
    rows: [createRow(9, 2, { price: 1, reason: 'r' }), createRow(3, 1)],
  });
  const no = draftOf(false);
  assert.deepEqual([no.values.depositAmount, no.values.depositServiceId, no.values.depositPaymentRef], [null, null, null]);
  assert.deepEqual(no.rooms.map((r) => r.manual), [null, null]);
  assert.equal(no.values.bookingName, 'A', 'Tên đặt phòng trống ⇒ tên người đặt');
  const yes = draftOf(true);
  assert.deepEqual([yes.values.depositAmount, yes.values.depositServiceId, yes.values.checkInTime], [500, 7, '2026-03-10T14:00']);
  assert.deepEqual(yes.rooms, [{ roomId: 9, guests: 2, manual: { price: 1, reason: 'r' } }, { roomId: 3, guests: 1, manual: null }]);
});

test('RP7-02 hộp tạo đơn: kiểm phòng điền Số người = sức chứa khi còn trống, giữ số đã sửa; câu «không đặt được» nằm ở ĐÚNG phòng', () => {
  const box = { rows: [createRow(9, null), createRow(3, 1)] };
  createProto().applyChecks.call(box, [
    { roomId: 3, guestNumber: 2, bookable: false, message: 'Phòng 103 đã đặt', roomTypeId: 5, roomTypeName: 'Deluxe' },
    { roomId: 9, guestNumber: 4, bookable: true, roomTypeId: 6, roomTypeName: 'Suite' },
  ]);
  assert.deepEqual(box.rows.map((r) => [r.id, r.form.get('guests').value, r.error, r.capacity, r.roomTypeId]), [[9, 4, null, 4, 6], [3, 1, 'Phòng 103 đã đặt', 2, 5]]);
});

test('RP7-03 hộp tạo đơn: lỗi «Rooms[j].ManualPriceReason» lên đúng phòng theo thứ tự ĐÃ GỬI (Id tăng dần), không theo thứ tự dòng trên màn', async () => {
  const sent = [];
  const box = {
    blockKey: null, busy: false, saving: null, topNote: null, destroyed: false, isHour: false,
    data: { roleKey: { CreateReservation: 'x' }, onRoomConflict() {}, onCreated() {} },
    hasRole: () => true, form: { invalid: false }, standardize: () => false,   // giờ không đổi ⇒ không có vòng kiểm lại trước khi gửi (hành vi thật: room-plan-create.test.mjs RPC-41…46)
    rows: [createRow(9, 2), createRow(3, 1)],
    roleContext: { currentDepartment: 1 }, dialog: { getDialogById: () => undefined }, cdr: { markForCheck() {} },
    intent: { next: () => ({ requestId: 'r' }), settle() {}, reject() {} },
    draft: () => ({ values: { rentalType: 0, ordererFullName: 'A' }, rooms: [{ roomId: 9, guests: 2, manual: null }, { roomId: 3, guests: 1, manual: null }] }),
    service: { createReservation: (body) => { sent.push(body); return rxjs.of({ status: false, message: 'Nhập lý do', field: 'Rooms[0].ManualPriceReason', data: {} }); } },
    responseAdapter: { payload: () => null },
  };
  await createProto().save.call(box, false);
  assert.deepEqual(sent[0].roomIds, [3, 9]);
  assert.deepEqual(box.rows.map((r) => [r.id, r.manualError]), [[9, null], [3, 'Nhập lý do']]);
  assert.equal(box.topNote, null);
  assert.equal(box.busy, false);
  assert.equal(box.saving, null);
});

/** Hai phòng khác trạng thái hiển thị: tích một ngày của 102 ở thang Ngày rồi sang thang Giờ chọn giờ của 101. */
const bothScales = () => {
  const w = world({ rooms: [room(101), room(102, { displayStatus: 5 })] }).start();
  w.picker.setSelection({ picks: [{ roomId: 102, days: [1] }] }, '');
  w.host.form.patchValue({ scale: 'hour' });
  w.picker.onScaleChanged();
  pickHours(w, '2026-03-10T14:00', '2026-03-10T18:00');
  return w;
};

test('RP6-04 lọc ẩn phòng của ngày đã tích (thang kia) ⇒ đoạn giờ của phòng đang hiện còn nguyên', () => {
  const w = bothScales();
  w.picker.onStatusesChanged([4]);
  assert.equal(w.st.selection, null);
  assert.equal(w.st.hourPick?.roomId, 101);
  assert.deepEqual(w.picker.createPlan().rooms.map((r) => r.id), [101]);
  w.dispose();
});

test('RP6-05 «Bỏ chọn» ở thang Giờ chỉ bỏ đoạn giờ; ngày đã tích của thang Ngày còn nguyên', () => {
  const w = bothScales();
  w.picker.clearSelection();
  assert.equal(w.st.hourPick, null);
  assert.deepEqual(w.st.selection.picks.map((p) => p.roomId), [102]);
  w.dispose();
});

test('RP6-06 đổi sang thang Ngày ⇒ bỏ đoạn giờ, giữ ngày đã tích; không còn câu «đã bỏ chọn» cho đoạn đã ẩn', () => {
  const w = bothScales();
  w.host.form.patchValue({ scale: 'day' });
  w.picker.onScaleChanged();
  assert.equal(w.st.hourPick, null);
  assert.deepEqual(w.st.selection.picks.map((p) => p.roomId), [102]);
  assert.match(source('room-plan.component.ts'), /ctl\('scale'\)\.subscribe\(\(\) => \{ this\.picker\.onScaleChanged\(\)/);
  w.dispose();
});

const taken = { reservationRoomId: 9, status: 1, rentalType: 1, checkInTime: '2026-03-10T15:00:00', checkOutTime: '2026-03-10T17:00:00' };

/** Thang Giờ chỉ có ở Lịch (trục ngày lấy từ khoảng xem). */
const hourOnCalendar = () => {
  const w = calendarWorld();
  w.host.form.patchValue({ scale: 'hour' });
  return w;
};

test('RP6-07 làm mới ngầm mang về đơn đè lên đoạn đang chọn ⇒ bỏ đoạn kèm câu báo', () => {
  const w = hourOnCalendar();
  pickHours(w, '2026-03-10T14:00', '2026-03-10T18:00');
  w.server.byId(101).bars = [taken];
  w.loader.refreshSilently();
  assert.equal(w.st.hourPick, null);
  assert.match(w.st.selectionNote, /room-plan\.err\.hourBusy/);
  w.dispose();
});

test('RP6-08 thả chuột sau khi lưới đã đổi (giờ vừa bị giữ / phòng vừa bị ẩn) ⇒ không nhận đoạn', () => {
  const w = hourOnCalendar();
  w.server.byId(101).bars = [taken];
  w.loader.refreshSilently();
  pickHours(w, '2026-03-10T14:00', '2026-03-10T18:00');
  assert.equal(w.st.hourPick, null);
  const room101 = w.st.roomById(101);
  w.picker.onStatusesChanged([9]);
  w.picker.onHourSelect({ room: room101, checkIn: '2026-03-10T08:00', checkOut: '2026-03-10T09:00', stoppedAt: null });
  assert.equal(w.st.hourPick, null);
  assert.match(w.st.selectionNote, /room-plan\.selection\.dropped/);
  w.dispose();
});

for (const [way, run] of [
  ['đóng màn giữa lúc kéo', (c) => c.comp.ngOnDestroy()],
  ['đổi thang giữa lúc kéo', (c) => { c.comp.rebuild = () => undefined; c.comp.observeCorner = () => undefined; c.comp.ngOnChanges({ scale: {} }); }],
]) {
  test(`RP6-09 ${way} ⇒ thôi nghe chuột`, () => {
    const c = hourCalendar();
    c.down(9);
    assert.notEqual(c.doc.move, null);
    run(c);
    assert.equal(c.doc.move, null);
  });
}

test('RP6-10 ở thang Giờ, lọc ẩn phòng của ngày đã tích ⇒ không hiện câu «đã bỏ chọn» cạnh đoạn giờ còn nguyên', () => {
  const w = bothScales();
  w.picker.onStatusesChanged([4]);
  assert.equal(w.st.selectionNote, '');
  w.dispose();
});

test('RP6-11 tạo đơn xong ⇒ bỏ cả đoạn giờ lẫn ngày đã tích đang ẩn', () => {
  const w = bothScales();
  w.picker.dropPicks(false);
  assert.equal(w.st.hourPick, null);
  assert.equal(w.st.selection, null);
  assert.match(source('room-plan.component.ts'), /onCreated[\s\S]{0,400}this\.picker\.dropPicks\(false\)/);
  w.dispose();
});

// ── RPHK · hộp «Cập nhật buồng phòng»: phòng ngừng sử dụng / không còn (ui-design.md §12.1) ─

const INACTIVE_TEXT = 'Phòng đã ngừng sử dụng, không cập nhật được';
const GONE_TEXT = 'Dữ liệu không tồn tại';
/** Máy chủ từ chối lệnh Update bằng mã `code` (kèm câu) — không ghi gì. */
const refuseUpdate = (w, code, message) => {
  w.server.housekeeping.update = (b) => {
    w.server.log.update.push({ ...b });
    return rxjs.of({ status: false, message, data: { roomId: b.roomId, resultCode: code, housekeepingStatus: DIRTY } });
  };
};

test('RPHK-01 Lưu mà phòng đã ngừng sử dụng ⇒ câu riêng, GIỮ hộp và chữ đã gõ; KHÔNG báo «Không có thay đổi»', () => {
  const w = dialogWorld();
  const d = openHkDialog(w, 101);
  refuseUpdate(w, 'ROOM_INACTIVE', INACTIVE_TEXT);
  d.set({ housekeepingStatus: CLEAN, housekeepingNote: 'tôi đang gõ' });
  d.comp.save();
  assert.equal(d.closed.length, 0, 'không được đóng hộp');
  assert.ok(!hasSnack(w, 'room-plan.hk.noChange'), 'không được báo «Không có thay đổi»');
  assert.equal(d.comp.blockError?.text, INACTIVE_TEXT);
  assert.equal(d.note(), 'tôi đang gõ');
  assert.equal(d.comp.saving, false);
  w.dispose();
});

test('RPHK-02 Lưu mà phòng không còn ⇒ «Dữ liệu không tồn tại», GIỮ hộp; KHÔNG báo «đang bận»', () => {
  const w = dialogWorld();
  const d = openHkDialog(w, 101);
  refuseUpdate(w, 'NOT_FOUND', GONE_TEXT);
  d.set({ housekeepingStatus: CLEAN });
  d.comp.save();
  assert.equal(d.closed.length, 0);
  assert.notEqual(d.comp.blockError?.kind, 'errBusy', 'không phải phòng bận');
  assert.equal(d.comp.blockError?.text, GONE_TEXT);
  assert.equal(d.comp.saving, false);
  w.dispose();
});

test('RPHK-03 MỞ hộp mà phòng không còn ⇒ báo «Dữ liệu không tồn tại» rồi đóng, không gửi lệnh ghi', () => {
  const w = dialogWorld();
  w.server.rooms = [];
  const d = openHkDialog(w, 101);
  assert.equal(d.closed.length, 1, 'hộp phải đóng');
  assert.ok(w.snacks.some((s) => s.title === GONE_TEXT), 'phải báo câu của máy chủ');
  assert.equal(w.server.log.update.length, 0);
  w.dispose();
});

test('RPHK-04 phòng bận (đang đóng ngày) ⇒ hiện CHỮ MÁY CHỦ, không có thì câu dự phòng; giữ hộp, nút Lưu mở lại', () => {
  for (const [message, shown] of [['Câu riêng của máy chủ', 'Câu riêng của máy chủ'], ['', 'room-plan.hk.err.busy {"room":"101"}']]) {
    const w = dialogWorld();
    const d = openHkDialog(w, 101);
    refuseUpdate(w, 'ERR-BUSY', message);
    d.set({ housekeepingStatus: CLEAN });
    d.comp.save();
    assert.deepEqual([d.comp.blockError?.kind, d.comp.blockError?.text, d.closed.length, d.comp.saveDisabled], ['errBusy', shown, 0, false]);
    w.dispose();
  }
});

test('RPHK-05 đọc lại ngay trước khi ghi báo phòng không còn ⇒ KHÔNG gửi Update, giữ chữ đã gõ; «Tải lại» thất bại thì Lưu khoá', () => {
  const w = dialogWorld();
  const d = openHkDialog(w, 101);
  d.set({ housekeepingNote: 'đang gõ' });
  w.server.rooms = [];
  d.comp.save();
  assert.equal(w.server.log.update.length, 0);
  assert.deepEqual([d.comp.blockError?.kind, d.comp.blockError?.text, d.closed.length, d.note()], ['notFound', GONE_TEXT, 0, 'đang gõ']);
  assert.equal(d.comp.saving, false);
  d.comp.reload();
  assert.deepEqual([d.comp.blockError?.kind, d.comp.saveDisabled, d.closed.length], ['notFound', true, 0]);
  w.dispose();
});

test('RPHK-06 câu «không còn» của FE trùng đúng câu máy chủ (GetRoomDetail từ chối không kèm mã); máy chủ từ chối vì lý do KHÁC ⇒ không đóng hộp, có «Thử lại»', () => {
  const rules = readFileSync(join(DIR, '..', '..', '..', '..', '..', '..', 'BE', 'Modules', 'App.Modules.PMS', 'Application', 'RoomPlanRules.cs'), 'utf8');
  const { ROOM_PLAN_NOT_FOUND_MESSAGE } = rp('room-plan-hk-api.util');
  assert.equal(/MsgNotFound = "([^"]+)"/.exec(rules)?.[1], ROOM_PLAN_NOT_FOUND_MESSAGE);
  const w = dialogWorld();
  w.server.service.getRoomDetail = () => rxjs.of({ status: false, message: 'Khách sạn chưa có ngày hệ thống' });
  const d = openHkDialog(w, 101);
  assert.deepEqual([d.closed.length, d.comp.blockError?.kind, d.comp.saveDisabled], [0, 'loadFailed', true]);
  w.dispose();
});

const HK_HTML = 'parts/room-plan-hk-dialog.component.html';
const buttonsOf = (els) => els.filter((e) => e.name === 'g-button').flatMap((e) => e.text);

test('RPHK-07 mẫu hộp: nạp lỗi LẦN ĐẦU ⇒ lỗi phủ vùng ghi chú (không hộp báo); lỗi nạp LẠI ⇒ hộp báo + «Thử lại», giữ nội dung', () => {
  const w = dialogWorld();
  w.server.fail.detail = true;
  const d = openHkDialog(w, 101);
  let els = renderTemplate(HK_HTML, d.comp);
  assert.equal(els.find((e) => e.name === 'app-rh-body').inputs.loadError, 'room-plan.hk.dialog.loadFailed');
  assert.equal(els.some((e) => e.cls.includes('g-note--error')), false);
  w.server.fail.detail = false;
  d.comp.reload();
  w.server.fail.detail = true;
  d.comp.reload();
  els = renderTemplate(HK_HTML, d.comp);
  assert.equal(els.find((e) => e.name === 'app-rh-body').inputs.loadError, null);
  assert.ok(els.some((e) => e.cls.includes('g-note--error')));
  assert.ok(buttonsOf(els).some((t) => t.includes('room-plan.load.retry')));
  w.dispose();
});

test('RPHK-08 mẫu hộp: tiêu đề kèm mã, chân «Đóng · Lưu»; năm ô nhận giá trị đang chọn + đang lưu; chạm ô đổi giá trị; đang lưu thì khoá ô', () => {
  const w = dialogWorld();
  const d = openHkDialog(w, 101);
  const draw = () => renderTemplate(HK_HTML, d.comp);
  let els = draw();
  assert.equal(els.find((e) => e.name === 'g-dialog-header').inputs.title, 'room-plan.hk.dialog.title · room-plan.hk.dialog.roomTitle {"code":"101"}');
  assert.deepEqual(buttonsOf(els), ['room-plan.close', 'room-plan.hk.dialog.save']);
  d.comp.pickStatus(INSPECTED);
  let body = draw().find((e) => e.name === 'app-rh-body').inputs;
  assert.deepEqual([body.status, body.storedStatus, body.statusDisabled], [INSPECTED, DIRTY, false]);
  w.server.holdDetail = new rxjs.Subject();
  d.comp.save();
  body = draw().find((e) => e.name === 'app-rh-body').inputs;
  assert.equal(body.statusDisabled, true);
  d.comp.pickStatus(DND);
  assert.equal(d.status(), INSPECTED, 'đang lưu ⇒ chạm ô không đổi lệnh');
  w.dispose();
});

test('RPHK-09 lối từ sơ đồ GIỮ khoá phòng Hỏng và ngoài tập: chỉ xem, lý do ở dải, không nút «Lưu»', () => {
  for (const [over, reason] of [[{ status: 3, displayStatus: 0 }, 'outOfOrder'], [{ outOfSetReason: 1 }, 'outOfSet']]) {
    const w = world({ rooms: [room(101)] }).start();
    w.hk.openDialog({ ...room(999, over), code: '999' });
    w.server.rooms.push(room(999, over));
    const d = mountHkDialog(w.host, w.dialogs.at(-1));
    const els = renderTemplate(HK_HTML, d.comp);
    assert.deepEqual(buttonsOf(els), ['room-plan.close']);
    assert.ok(els.find((e) => e.cls.includes('rp-hkd__lock')).text.includes(`room-plan.hk.lock.${reason}`), reason);
    w.dispose();
  }
});

test('RPHK-10 pill ở dải: lúc chờ theo ô phòng, đọc xong theo bản mới nhất của máy chủ', () => {
  const w = world({ rooms: [room(101, { arrivalToday: false })] }).start();
  const held = new rxjs.Subject();
  w.server.holdDetail = held;
  const d = openHkDialog(w, 101);
  assert.deepEqual([d.comp.headRoom.displayStatus, d.comp.headRoom.arrivalToday], [4, false]);
  Object.assign(w.server.byId(101), { displayStatus: 3, arrivalToday: true });
  w.server.holdDetail = null;
  d.comp.reload();
  assert.deepEqual([d.comp.headRoom.displayStatus, d.comp.headRoom.arrivalToday], [3, true]);
  w.dispose();
});

test('RPHK-11 năm ô trạng thái: đúng thứ tự, ô chọn có aria-pressed + dấu tích, ô đang lưu ghi «đang hiện»', () => {
  const { RhStatusTilesComponent } = rp('parts/rh-status-tiles.component');
  const source = /template: `([\s\S]*?)`,/.exec(readFileSync(join(DIR, 'parts', 'rh-status-tiles.component.ts'), 'utf8'))[1];
  const tiles = new RhStatusTilesComponent();
  Object.assign(tiles, { value: () => CLEAN, current: () => DIRTY, disabled: () => false });
  const els = renderSource(source, 'rh-status-tiles.html', tiles);
  const buttons = els.filter((e) => e.name === 'button');
  assert.deepEqual(buttons.map((b) => b.inputs.class.split(' ').at(-1).startsWith('rp-tone--')), [true, true, true, true, true]);
  assert.deepEqual(buttons.map((b) => b.inputs['aria-pressed']), [false, false, true, false, false]);
  const names = els.filter((e) => e.cls.includes('rh-tile__name')).flatMap((e) => e.text);
  assert.deepEqual(names, ['dirty', 'cleaning', 'clean', 'inspected', 'doNotDisturb'].map((k) => `room-plan.tile.${k}`));
  assert.deepEqual(els.filter((e) => e.cls.includes('rh-tile__now')).map((e) => e.text.some((t) => t.includes('room-plan.hk.current'))), [true, false, false, false, false]);
  assert.equal(els.filter((e) => e.cls.includes('rh-tile__tick')).length, 1);
});

test('RPHK-12 chữ của hộp đúng câu SRS (trùng màn Buồng phòng) ở vi + en', () => {
  for (const lang of ['vi', 'en']) {
    const mine = JSON.parse(readFileSync(join(DIR, 'i18n', `${lang}.json`), 'utf8'))['room-plan'].hk;
    const theirs = JSON.parse(readFileSync(join(DIR, '..', 'housekeeping', 'i18n', `${lang}.json`), 'utf8')).housekeeping;
    assert.deepEqual([mine.err.busy, mine.err.inactive, mine.err.notFound, mine.dialog.noteKeep], [theirs.quick.busy, theirs.quick.inactive, theirs.quick.notFound, theirs.note.keep], lang);
  }
});

// ── RPHK-13… · rà độc lập 2026-12-09: đóng hộp, đổi ngầm của người khác, khoá theo bản đọc mới nhất ─

const settle = () => new Promise((resolve) => setImmediate(resolve));
const els = (d) => renderTemplate(HK_HTML, d.comp);
const part = (d, name) => els(d).find((e) => e.name === name);
const footerButton = (d, key) => els(d).find((e) => e.name === 'g-button' && e.text.includes(key));
/** Hai đường người dùng đóng hộp: × đầu hộp (lõi hỏi `[canClose]` rồi mới gọi `[close]`) và «Đóng» ở chân. */
const closeVia = async (d, via) => {
  if (via === 'Đóng') { await fire(footerButton(d, 'room-plan.close'), 'click'); return; }
  const header = part(d, 'g-dialog-header');
  if (await header.inputs.canClose()) header.inputs.close();
};

test('RPHK-13 đang lưu ⇒ không đường nào đóng được hộp (×, «Đóng», «Lịch sử» không có hộp xem) — lệnh ghi đang bay không bị huỷ', async () => {
  const w = dialogWorld();
  const d = openHkDialog(w, 101);
  d.comp.pickStatus(CLEAN);
  const held = new rxjs.Subject();
  w.server.holdDetail = held;
  d.comp.save();
  assert.equal(d.comp.saving, true);
  assert.equal(typeof part(d, 'g-dialog-header').inputs.canClose, 'function', 'nút × phải đi qua [canClose] của lõi');
  await closeVia(d, '×');
  await closeVia(d, 'Đóng');
  d.comp.headerActions[0].click();
  await settle();
  assert.deepEqual([d.closed.length, d.discard.asked], [0, 0], 'đang lưu: giữ hộp, không hỏi');
  w.server.holdDetail = null;
  held.next();
  assert.equal(w.server.byId(101).housekeepingStatus, CLEAN);
  assert.equal(d.closed.length, 1);
  w.dispose();
});

for (const via of ['×', 'Đóng']) {
  test(`RPHK-14 ${via}: đã gõ / đổi mà chưa lưu ⇒ hỏi bỏ thay đổi; «Ở lại» giữ hộp; chưa đổi gì thì đóng thẳng`, async () => {
    for (const change of [(d) => d.set({ housekeepingNote: 'đang gõ' }), (d) => d.comp.pickStatus(CLEAN)]) {
      const w = dialogWorld();
      const d = openHkDialog(w, 101);
      change(d);
      d.discard.answer = false;
      await closeVia(d, via);
      assert.deepEqual([d.discard.asked, d.closed.length], [1, 0], 'ở lại');
      d.discard.answer = true;
      await closeVia(d, via);
      assert.deepEqual([d.discard.asked, d.closed.length, w.server.log.update.length], [2, 1, 0]);
      w.dispose();
    }
    const w = dialogWorld();
    const d = openHkDialog(w, 101);
    await closeVia(d, via);
    assert.deepEqual([d.discard.asked, d.closed.length], [0, 1]);
    w.dispose();
  });
}

test('RPHK-14b đóng TỰ ĐỘNG do đổi khách sạn không hỏi; «Lịch sử» (không có hộp xem) khi còn sửa dở thì hỏi trước', async () => {
  const w = dialogWorld();
  const d = openHkDialog(w, 101);
  d.set({ housekeepingNote: 'đang gõ' });
  d.discard.answer = false;
  d.comp.headerActions[0].click();
  await settle();
  assert.deepEqual([d.discard.asked, d.closed.length], [1, 0]);
  w.host.roleContext.currentDepartment = 8;
  w.host.roleContext.changed$.next({ kind: 'account' });
  assert.deepEqual([d.discard.asked, d.closed.length], [1, 1]);
  w.dispose();
});

for (const when of ['đang tải', 'trước «Thử lại»']) {
  test(`RPHK-15 chọn ô ${when} mà người khác đã đổi trạng thái ⇒ báo «vừa được người khác đổi, chọn lại», không lặng lẽ bỏ lựa chọn`, () => {
    const w = dialogWorld();
    w.server.byId(101).housekeepingStatus = CLEANING;   // ô phòng trên lưới còn «Bẩn»
    const held = new rxjs.Subject();
    if (when === 'đang tải') w.server.holdDetail = held; else w.server.fail.detail = true;
    const d = openHkDialog(w, 101);
    d.comp.pickStatus(CLEAN);
    if (when === 'đang tải') { w.server.holdDetail = null; held.next(); } else { w.server.fail.detail = false; d.comp.reload(); }
    assert.equal(d.comp.blockError?.text, 'room-plan.hk.err.stateDialog {"room":"101"}');
    assert.deepEqual([d.status(), d.closed.length], [CLEANING, 0]);
    d.comp.pickStatus(CLEAN);
    d.comp.save();
    assert.equal(w.server.byId(101).housekeepingStatus, CLEAN);
    w.dispose();
  });
}

test('RPHK-15b không có gì bị bỏ (máy chủ không đổi · mình không chọn · người khác đặt đúng giá trị mình chọn) ⇒ không báo', () => {
  for (const [server, pick, shown] of [[DIRTY, CLEAN, CLEAN], [CLEANING, null, CLEANING], [CLEAN, CLEAN, CLEAN]]) {
    const w = dialogWorld();
    w.server.byId(101).housekeepingStatus = server;
    const held = new rxjs.Subject();
    w.server.holdDetail = held;
    const d = openHkDialog(w, 101);
    if (pick !== null) d.comp.pickStatus(pick);
    held.next();
    assert.deepEqual([d.comp.blockError, d.status()], [null, shown], `${server}/${pick}`);
    w.dispose();
  }
});

// Khoá theo bản đọc MỚI NHẤT (lối từ sơ đồ): ô phòng của lưới có thể đã cũ.
const BROKEN = { status: 3, displayStatus: 0 };
const FINE = { status: 0, displayStatus: 4, outOfSetReason: null };
/** Mở từ sơ đồ với ô phòng `cell`, máy chủ đang giữ phòng ở trạng thái `server`. */
const openStale = (cell, server) => {
  const w = world({ rooms: [room(101)] }).start();
  w.hk.openDialog(room(999, cell));
  w.server.rooms.push(room(999, server));
  return { w, d: mountHkDialog(w.host, w.dialogs.at(-1)) };
};
const viewOnly = (d) => [
  buttonsOf(els(d)).join(), part(d, 'app-rh-body').inputs.statusDisabled, d.comp.form.get('housekeepingStatus').disabled, d.comp.form.get('housekeepingNote').disabled,
];
const VIEW_ONLY = ['room-plan.close', true, true, true];
const EDITABLE = ['room-plan.close,room-plan.hk.dialog.save', false, false, false];

test('RPHK-16 lối từ sơ đồ: khoá tính lại theo bản đọc mới nhất — cả hai chiều (Hỏng và ngoài tập)', () => {
  for (const [cell, server, expected, reason] of [
    [BROKEN, FINE, EDITABLE, ''], [{ outOfSetReason: 1 }, FINE, EDITABLE, ''],
    [FINE, BROKEN, VIEW_ONLY, 'outOfOrder'], [FINE, { outOfSetReason: 1 }, VIEW_ONLY, 'outOfSet'],
  ]) {
    const { w, d } = openStale(cell, server);
    assert.deepEqual(viewOnly(d), expected, JSON.stringify([cell, server]));
    assert.equal(d.comp.lockText, reason && `room-plan.hk.lock.${reason}`);
    w.dispose();
  }
});

test('RPHK-16b chọn ô lúc đang tải mà đọc xong thì bị khoá ⇒ ô trở về giá trị đang lưu', () => {
  const w = dialogWorld();
  Object.assign(w.server.byId(101), BROKEN);
  const held = new rxjs.Subject();
  w.server.holdDetail = held;
  const d = openHkDialog(w, 101);
  d.comp.pickStatus(CLEAN);
  held.next();
  assert.deepEqual([d.status(), d.comp.dirty], [DIRTY, false]);
  w.dispose();
});

test('RPHK-16c phòng thành Hỏng giữa lúc mở và lúc Lưu ⇒ KHÔNG gửi, báo lý do, chuyển chỉ xem, chữ đã gõ còn', () => {
  const w = dialogWorld();
  const d = openHkDialog(w, 101);
  d.comp.pickStatus(CLEAN);
  d.set({ housekeepingNote: 'đang gõ' });
  Object.assign(w.server.byId(101), BROKEN);
  d.comp.save();
  assert.deepEqual([w.server.log.update.length, d.closed.length, d.comp.saving, d.note()], [0, 0, false, 'đang gõ']);
  assert.deepEqual(viewOnly(d), VIEW_ONLY);
  assert.ok(w.snacks.some((s) => s.title === 'room-plan.hk.lock.outOfOrder'));
  w.dispose();
});

/** Hộp đang ở cảnh «người khác đổi cả trạng thái lẫn ghi chú» ngay sau lần Lưu đầu. */
const bothChanged = () => {
  const w = dialogWorld();
  const d = openHkDialog(w, 101);
  w.server.byId(101).housekeepingStatus = CLEANING;
  w.server.notes.set(101, NEW_NOTE);
  d.set({ housekeepingStatus: CLEAN, housekeepingNote: MINE });
  d.comp.save();
  return { w, d };
};

test('RPHK-17 người khác đổi cả trạng thái lẫn ghi chú ⇒ ghi chú của họ Ở LẠI trong hộp báo qua ERR-STATE, «Tải lại», tới khi ghi xong', () => {
  const { w, d } = bothChanged();
  assert.equal(d.comp.blockError?.theirNote, NEW_NOTE);
  d.comp.save();
  assert.deepEqual([d.comp.blockError?.kind, d.comp.blockError?.theirNote], ['errState', NEW_NOTE]);
  d.comp.reload();
  assert.deepEqual([d.comp.blockError?.theirNote, d.note()], [NEW_NOTE, MINE], '«Tải lại» không được làm mất');
  const held = new rxjs.Subject();
  w.server.holdDetail = held;
  d.comp.pickStatus(CLEAN);
  d.comp.save();
  assert.equal(d.comp.blockError?.theirNote, NEW_NOTE, 'đang ghi vẫn còn');
  w.server.holdDetail = null;
  held.next();
  assert.deepEqual([w.server.notes.get(101), d.closed.length], [MINE, 1]);
  w.dispose();
});

test('RPHK-17b lệnh ghi bị từ chối sau cảnh báo ghi chú ⇒ hộp báo lỗi vẫn kèm ghi chú của họ; ghi chú của họ đổi tiếp thì hiện bản mới', () => {
  const { w, d } = bothChanged();
  w.server.byId(101).housekeepingStatus = DIRTY;
  const update = w.server.housekeeping.update;
  refuseUpdate(w, 'ERR-BUSY', '');
  d.comp.save();
  assert.deepEqual([d.comp.blockError?.kind, d.comp.blockError?.theirNote], ['errBusy', NEW_NOTE]);
  w.server.housekeeping.update = update;
  w.server.notes.set(101, 'bản thứ ba');
  d.comp.save();
  assert.deepEqual([d.comp.blockError?.kind, d.comp.blockError?.theirNote, d.closed.length], ['noteConflict', 'bản thứ ba', 0]);
  w.server.notes.set(101, MINE);
  d.comp.reload();
  assert.equal(d.comp.blockError, null, 'ghi chú đang lưu đã trùng chữ mình gõ ⇒ không còn gì để mất');
  w.dispose();
});

test('RPHK-18 «đang đóng ngày»: hộp và bảng kết quả lô cùng câu SRS; đổi nhanh và «Hoàn tác» nói rõ MÃ PHÒNG', () => {
  for (const lang of ['vi', 'en']) {
    const hk = JSON.parse(readFileSync(join(DIR, 'i18n', `${lang}.json`), 'utf8'))['room-plan'].hk;
    assert.equal(hk.result.err['ERR-BUSY'], hk.err.busy, lang);
    assert.ok(hk.err.busyRoom?.includes('{{room}}'), `${lang}: thiếu mã phòng`);
    assert.ok(hk.err.busyRoom.toLowerCase().includes(hk.err.busy.toLowerCase()), `${lang}: cùng một câu`);
  }
  const w = dialogWorld();
  w.server.fail.quick = 'busy';
  w.hk.onPick({ room: w.st.roomById(101), value: CLEAN });
  assert.equal(w.snacks.at(-1).title, 'room-plan.hk.err.busyRoom {"room":"101"}');
  w.server.fail.quick = null;
  w.hk.onPick({ room: w.st.roomById(101), value: CLEAN });
  w.server.fail.quick = 'busy';
  w.actions.at(-1).next();
  assert.equal(w.snacks.at(-1).title, 'room-plan.hk.err.busyRoom {"room":"101"}');
  w.dispose();
});

// Nối mẫu và nối lưới — mỗi ca chặn một chỗ bỏ nối mà các ca trên không thấy.

test('RPHK-19 năm ô trạng thái: chạm ô nào phát đúng giá trị ô đó', () => {
  const { RhStatusTilesComponent } = rp('parts/rh-status-tiles.component');
  const source = /template: `([\s\S]*?)`,/.exec(readFileSync(join(DIR, 'parts', 'rh-status-tiles.component.ts'), 'utf8'))[1];
  const tiles = new RhStatusTilesComponent();
  const picked = [];
  Object.assign(tiles, { value: () => DIRTY, current: () => DIRTY, disabled: () => false, pick: { emit: (v) => picked.push(v) } });
  const buttons = renderSource(source, 'rh-status-tiles.html', tiles).filter((e) => e.name === 'button');
  for (const button of buttons) fire(button, 'click');
  assert.deepEqual(picked, [DIRTY, CLEANING, CLEAN, INSPECTED, DND]);
});

test('RPHK-20 mẫu hộp: chọn ô, «Thử lại» của thân, «Tải lại» của hộp báo và «Lưu» đều nối tới việc thật', () => {
  const w = dialogWorld();
  const d = openHkDialog(w, 101);
  fire(part(d, 'app-rh-body'), 'statusPick', INSPECTED);
  assert.equal(d.status(), INSPECTED);
  const reads = w.server.log.detail;
  fire(part(d, 'app-rh-body'), 'retry');
  assert.equal(w.server.log.detail, reads + 1);
  othersWriteOnSend(w);
  fire(footerButton(d, 'room-plan.hk.dialog.save'), 'click');
  assert.equal(d.comp.blockError?.kind, 'errState');
  const again = w.server.log.detail;
  fire(footerButton(d, 'room-plan.hk.dialog.reload'), 'click');
  assert.equal(w.server.log.detail, again + 1);
  w.dispose();
});

/** Vẽ mẫu thân hộp với các input cho trước. */
const body = (over = {}) => {
  const got = { picked: [], retried: 0 };
  const values = { status: CLEAN, storedStatus: DIRTY, statusDisabled: true, updatedAt: '2026-12-09T07:50:00', hasDetail: true, skeleton: false, noteOptions: {}, noteCount: 3, noteMax: 500, advancedNotes: [], loadError: null, ...over };
  const scope = Object.fromEntries(Object.entries(values).map(([k, v]) => [k, () => v]));
  scope.statusPick = { emit: (v) => got.picked.push(v) };
  scope.retry = { emit: () => { got.retried += 1; } };
  return { nodes: renderTemplate('parts/rh-body.component.html', scope), got };
};

test('RPHK-21 thân hộp: ô «đang hiện» theo giá trị ĐANG LƯU (không theo ô đang chọn), khoá theo đầu vào, chạm ô chuyển lên hộp', () => {
  const { nodes, got } = body();
  const tiles = nodes.find((e) => e.name === 'app-rh-status-tiles');
  assert.deepEqual([tiles.inputs.value, tiles.inputs.current, tiles.inputs.disabled], [CLEAN, DIRTY, true]);
  fire(tiles, 'pick', DND);
  assert.deepEqual(got.picked, [DND]);
});

test('RPHK-22 thân hộp: có dòng giờ cập nhật cuối khi đã đọc được; nạp lỗi lần đầu thì lỗi phủ vùng ghi chú + nhãn và «Thử lại» chạy', () => {
  const shows = (nodes) => nodes.some((e) => e.text.some((t) => t.includes('room-plan.hk.dialog.lastUpdated')));
  assert.equal(shows(body().nodes), true);
  assert.equal(shows(body({ hasDetail: false }).nodes), false);
  assert.equal(body().nodes.some((e) => e.name === 'g-error-state'), false);
  const { nodes, got } = body({ loadError: 'Không nạp được', hasDetail: false });
  const cover = nodes.find((e) => e.name === 'g-error-state');
  assert.equal(cover?.inputs.title, 'Không nạp được');
  assert.equal(nodes.find((e) => e.cls.includes('rh-body__fields')).inputs['is-covered'], true);
  fire(cover, 'retry');
  assert.equal(got.retried, 1);
});

test('RPHK-23 chỉ xem: ghi chú và ô trạng thái KHÔNG bật sau khi đọc xong', () => {
  const w = dialogWorld();
  w.host.hkAllowed = false;
  const d = openHkDialog(w, 101);
  assert.deepEqual(viewOnly(d), VIEW_ONLY);
  assert.equal(d.note(), OLD_NOTE);
  w.dispose();
});

test('RPHK-24 chân hộp: đang đọc thì «Lưu» khoá, «Đóng» mở; đang lưu thì cả hai khoá và «Lưu» quay', () => {
  const w = dialogWorld();
  const held = new rxjs.Subject();
  w.server.holdDetail = held;
  const d = openHkDialog(w, 101);
  const state = () => [footerButton(d, 'room-plan.close').inputs.disabled, footerButton(d, 'room-plan.hk.dialog.save').inputs.disabled, footerButton(d, 'room-plan.hk.dialog.save').inputs.loading];
  assert.deepEqual(state(), [false, true, false]);
  held.next();
  assert.deepEqual(state(), [false, false, false]);
  d.comp.pickStatus(CLEAN);
  w.server.holdDetail = new rxjs.Subject();
  d.comp.save();
  assert.deepEqual(state(), [true, true, true]);
  w.dispose();
});

test('RPHK-25 lưu từ hộp mở ở sơ đồ: ô đổi NGAY (không chờ làm mới) và giá trị mong đợi của phòng đã tích theo lần ghi này', () => {
  const w = world({ rooms: [room(101), room(102)] }).start();
  w.picker.onSelectToggle(w.st.roomById(101));
  const d = openHkDialog(w, 101);
  w.server.fail.summary = true;   // làm mới ngầm sau khi đóng hỏng — không được che việc ô đổi
  d.comp.pickStatus(CLEAN);
  d.comp.save();
  assert.equal(w.st.roomById(101).housekeepingStatus, CLEAN);
  runBatch(w, INSPECTED);
  assert.deepEqual(w.server.log.batch[0].items.map((i) => [i.roomId, i.expectedHousekeepingStatus]), [[101, CLEAN]]);
  w.dispose();
});

test('RPHK-26 ERR-STATE ở hộp mở từ sơ đồ: ô lấy ngay giá trị người khác vừa đặt dù hộp còn mở', () => {
  const w = dialogWorld();
  const d = openHkDialog(w, 101);
  d.comp.pickStatus(CLEAN);
  othersWriteOnSend(w);
  d.comp.save();
  assert.deepEqual([d.closed.length, w.st.roomById(101).housekeepingStatus], [0, CLEANING]);
  w.dispose();
});

test('RPHK-28 dòng lô ERR-ROW: câu «lỗi khi xử lý, thử lại được» (đúng ý màn Buồng phòng), không phải «đang đóng ngày»; vẫn nằm trong «Thử lại dòng lỗi»', () => {
  for (const lang of ['vi', 'en']) {
    const hk = JSON.parse(readFileSync(join(DIR, 'i18n', `${lang}.json`), 'utf8'))['room-plan'].hk;
    const theirs = JSON.parse(readFileSync(join(DIR, '..', 'housekeeping', 'i18n', `${lang}.json`), 'utf8')).housekeeping;
    const sentence = JSON.stringify(theirs).match(/"ERR-ROW":"(?:ERR-ROW — )?([^"]+)"/)?.[1];
    assert.equal(hk.result.err['ERR-ROW']?.toLowerCase(), sentence?.toLowerCase(), lang);
    assert.notEqual(hk.result.err['ERR-ROW'], hk.result.err['ERR-BUSY']);
  }
  const { rowOfBatchItem } = rp('room-plan-hk-api.util');
  const { errorRoomIds } = rp('parts/room-plan-hk.util');
  const row = rowOfBatchItem({ roomId: 101, roomCode: '101', batchId: 1, itemNo: 1, result: 3, resultCode: 'ERR-ROW', currentStatus: DIRTY }, CLEAN, () => DIRTY);
  assert.deepEqual(errorRoomIds([row]), [101]);
});

/** Ghi chú người khác trong hộp báo của một hộp đã chuyển chỉ xem: còn ghi chú đang lưu, KHÔNG còn lời mời bấm Lưu. */
const onlyTheirNote = (d, note) => {
  assert.deepEqual([d.comp.blockError?.theirNote, d.comp.blockError?.text, d.comp.lock.ok], [note, '', false]);
  assert.equal(els(d).some((e) => e.text.some((t) => t.includes('noteConflict'))), false);
  assert.equal(footerButton(d, 'room-plan.hk.dialog.save'), undefined);
};

test('RPHK-29 chuyển chỉ xem khi đang giữ chữ đã gõ mà người khác đã sửa ghi chú ⇒ chỉ còn phần «ghi chú đang lưu», không bảo «Bấm Lưu lần nữa»', () => {
  const cases = {
    'ngay lần Lưu đầu': (w, d) => { w.server.notes.set(101, NEW_NOTE); Object.assign(w.server.byId(101), BROKEN); d.comp.save(); },
    'ở lần Lưu sau cảnh báo ghi chú': (w, d) => { w.server.notes.set(101, NEW_NOTE); d.comp.save(); Object.assign(w.server.byId(101), BROKEN); d.comp.save(); },
    'khi đọc lại': (w, d) => { w.server.notes.set(101, NEW_NOTE); d.comp.save(); Object.assign(w.server.byId(101), BROKEN); d.comp.reload(); },
  };
  for (const [name, run] of Object.entries(cases)) {
    const w = dialogWorld();
    const d = openHkDialog(w, 101);
    d.set({ housekeepingNote: MINE });
    run(w, d);
    onlyTheirNote(d, NEW_NOTE);
    assert.deepEqual([d.note(), w.server.log.update.length], [MINE, 0], name);
    w.dispose();
  }
});

test('RPHK-30 chưa sửa ghi chú mà chuyển chỉ xem ngay trước khi ghi ⇒ ghi chú và nhãn đổ lại từ bản vừa đọc', () => {
  const w = dialogWorld();
  const d = openHkDialog(w, 101);
  d.comp.pickStatus(CLEAN);
  w.server.notes.set(101, NEW_NOTE);
  Object.assign(w.server.byId(101), BROKEN, { advancedNoteNames: ['Giường phụ'] });
  d.comp.save();
  assert.deepEqual([d.note(), d.comp.advancedNotes, d.status()], [NEW_NOTE, ['Giường phụ'], DIRTY]);
  assert.deepEqual([d.comp.blockError, d.comp.dirty, w.server.log.update.length], [null, false, 0]);
  w.dispose();
});

// ── Ghi chú ≤ 500 ký tự SAU khi cắt đầu cuối (R-05-03-7; rà độc lập 2026-12-09) ───────────────────

const NOTE_500 = 'x'.repeat(500);
const NOTE_501 = 'x'.repeat(501);

test('RPHK-31 ghi chú đúng 500 ký tự + dấu cách / xuống dòng ở đầu cuối ⇒ ô KHÔNG đỏ, bộ đếm 500, Lưu gửi ĐÚNG chữ đã cắt (R-05-03-7)', () => {
  for (const padded of [`${NOTE_500} `, `${NOTE_500}\n`, `  ${NOTE_500}\n\n`]) {
    const w = dialogWorld();
    const d = openHkDialog(w, 101);
    d.set({ housekeepingNote: padded });
    assert.equal(d.comp.form.get('housekeepingNote').errors, null, 'ô ghi chú không được đỏ');
    assert.equal(d.comp.noteCount, 500);
    d.comp.save();
    assert.equal(d.comp.form.invalid, false);
    assert.equal(w.server.log.update.length, 1, 'Lưu không được bị chặn');
    assert.equal(w.server.log.update[0].housekeepingNote, NOTE_500, 'lệnh mang chữ đã cắt đầu cuối');
    assert.equal(w.server.notes.get(101), NOTE_500);
    assert.equal(d.closed.length, 1, 'ghi xong thì đóng hộp');
    w.dispose();
  }
});

test('RPHK-32 ghi chú 501 ký tự SAU khi cắt ⇒ lỗi `maxlength` trên CHÍNH ô (500 / 501), Lưu không gửi gì, nút không khoá', () => {
  for (const text of [NOTE_501, `${NOTE_501} `, ` \n${NOTE_501}\n`]) {
    const w = dialogWorld();
    const d = openHkDialog(w, 101);
    d.set({ housekeepingNote: text });
    const error = d.comp.form.get('housekeepingNote').errors?.maxlength;
    assert.deepEqual([error?.requiredLength, error?.actualLength, d.comp.noteCount], [500, 501, 501]);
    assert.equal(d.comp.saveDisabled, false, 'Lưu không khoá theo lỗi — bấm thì lõi hiện lỗi dưới ô');
    d.comp.save();
    assert.deepEqual([w.server.log.update.length, d.closed.length, d.comp.form.invalid], [0, 0, true]);
    assert.equal(w.server.notes.get(101), OLD_NOTE, 'ghi chú đang lưu không bị đụng');
    w.dispose();
  }
});

test('RPHK-33 ô ghi chú KHÔNG mang `maxlength` native: trình duyệt sẽ cắt IM LẶNG chữ dán dài quá 500 ký tự dù thừa chỉ là khoảng trắng đầu cuối; luật chỉ ở validator (sau khi cắt)', () => {
  const w = dialogWorld();
  const d = openHkDialog(w, 101);
  assert.equal(d.comp.noteOptions.maxLength, undefined);
  w.dispose();
});

test('0b #26 chế độ gọn, ô «Tầng» = «Tất cả» (chưa chọn gì) ⇒ vẫn «Chọn tất cả theo bộ lọc» được, không đòi chọn tầng', () => {
  const w = world({ view: 'board' }).start();
  w.host.form.patchValue({ compact: true });
  w.picker.selectAllByFilter();
  assert.equal(w.st.selected.size, w.st.allRooms().length);
  assert.ok(w.st.selected.size > 0);
  assert.ok(!w.snacks.some((s) => s.title.includes('pickFloor')));
  assert.doesNotMatch(source('parts/room-plan-board.component.html'), /needFloor|compact\.pickFloor/);
  w.dispose();
});
