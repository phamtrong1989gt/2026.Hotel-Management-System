// =============================================================================
// room-plan-data.util.test.mjs — nối DỮ LIỆU THẬT của máy chủ vào phần trình bày (decisions #24): `DisplayTotals` ⇒ bảng mã → số (thiếu ⇒ null, KHÔNG tự đếm), `BookingResultCode` null = khớp,
//   tầng hiển thị khi lọc Mã đặt phòng, đổi buồng phòng LẠC QUAN (chỉ chip buồng phòng / bảng trạng thái hiển thị đổi; Tổng + chip nền giữ), phủ lại giá trị đang chờ ghi, «Chọn tất cả» bỏ Hỏng / ngoài tập.
//   Chạy: `node --test scripts/tests/room-plan-data.util.test.mjs`.
// =============================================================================

import test, { after } from 'node:test';
import assert from 'node:assert/strict';
import { join } from 'node:path';
import { APP, loadTs } from './_ts-loader.mjs';

const DIR = process.env.ROOM_PLAN_DIR || join(APP, 'features', 'main', 'room-plan');
const { mod, cleanup } = await loadTs(join(DIR, 'room-plan-data.util.ts'));
const { mod: hk, cleanup: cleanup2 } = await loadTs(join(DIR, 'parts', 'room-plan-hk.util.ts'));
after(() => { cleanup(); cleanup2(); });

const NINE = [0, 1, 2, 3, 4, 5, 6, 7, 8];
const rows = (counts = {}) => NINE.map((d) => ({ displayStatus: d, count: counts[d] ?? d * 2 }));
const room = (id, over = {}) => ({
  id, code: String(100 + id), roomTypeId: 1, zoneId: 1, floorId: 11, status: 0, displayStatus: 6, housekeepingStatus: 2, hasHousekeepingNote: false, arrivalToday: false, urgentClean: false,
  needsReassign: false, blockOverdue: false, outOfSetReason: null, advancedNoteNames: [], bars: [], blockSpans: [], ...over,
});
const counts = (over = {}) => ({ vacant: 5, occupied: 2, reserved: 1, outOfOrder: 1, dueOut: 1, total: 9, dirty: 1, cleaning: 0, clean: 4, inspected: 0, doNotDisturb: 0, urgentClean: 0, ...over });
const group = (key, rooms, over = {}) => ({ key, floorId: 11, outOfSet: false, open: true, rooms, total: rooms.length, pageIndex: 1, loading: false, error: '', ...over });
const view = (rs, over = {}) => ({ summary: { systemDate: '2026-12-06', counts: counts(), groups: [], outOfSetCount: 0 }, displayTotals: Object.fromEntries(NINE.map((d) => [d, 10])), zones: [], groups: { f11: group('f11', rs) }, outGroup: null, days: [], calendar: null, ...over });

test('DisplayTotals: ĐÚNG chín dòng ⇒ bảng mã → số; vắng / thiếu mã / số hỏng ⇒ null (FE hiện «—», không tự đếm lại)', () => {
  assert.deepEqual(mod.displayTotalsOf(rows({ 4: 3, 8: 0 })), { 0: 0, 1: 2, 2: 4, 3: 6, 4: 3, 5: 10, 6: 12, 7: 14, 8: 0 });
  assert.equal(mod.displayTotalsOf(undefined), null, 'API bản cũ không có DisplayTotals');
  assert.equal(mod.displayTotalsOf(null), null);
  assert.equal(mod.displayTotalsOf(rows().slice(0, 8)), null, 'thiếu một mã');
  assert.equal(mod.displayTotalsOf([...rows().slice(0, 8), { displayStatus: 8, count: 'x' }]), null, 'số hỏng');
  assert.equal(mod.displayTotalsOf([...rows(), { displayStatus: 42, count: 1 }])[42], undefined, 'mã lạ bị bỏ');
  assert.equal(mod.displayTotalsOf(rows({ 2: -3 }))[2], 0, 'số âm kẹp 0');
});

test('BookingResultCode: null / vắng / OK = khớp; NO_BOOKING_MATCH = không có đơn khớp; lọc tầng theo BookingMatchCount', () => {
  for (const c of [null, undefined, '', 'OK']) { assert.equal(mod.bookingMatched(c), true, String(c)); assert.equal(mod.bookingNoMatch(c), false); }
  assert.equal(mod.bookingMatched('NO_BOOKING_MATCH'), false);
  assert.equal(mod.bookingNoMatch('NO_BOOKING_MATCH'), true);
  assert.equal(mod.bookingMatched('TOO_MANY_BOOKINGS'), false);
  const g = (floorId, m) => ({ floorId, bookingMatchCount: m, roomCount: 5 });
  assert.deepEqual(mod.visibleGroups({ groups: [g(1, null), g(2, undefined)], bookingResultCode: null }).map((x) => x.floorId), [1, 2], 'không lọc ⇒ mọi tầng');
  assert.deepEqual(mod.visibleGroups({ groups: [g(1, 2), g(2, 0), g(3, 1)], bookingResultCode: null }).map((x) => x.floorId), [1, 3], 'có khớp ⇒ tầng 0 đơn ẩn');
  assert.deepEqual(mod.visibleGroups({ groups: [g(1, 0), g(2, 0)], bookingResultCode: 'NO_BOOKING_MATCH' }), [], 'không khớp ⇒ không nhóm nào');
});

test('đổi buồng phòng lạc quan: chip buồng phòng + bảng trạng thái hiển thị đổi, Tổng và chip nền GIỮ NGUYÊN (số theo máy chủ)', () => {
  const r = room(1, { housekeepingStatus: 0, displayStatus: 4 });
  const d = view([r], { summary: { systemDate: 'x', counts: counts({ dirty: 1, clean: 4 }), groups: [], outOfSetCount: 0 } });
  const next = hk.roomAfterHousekeeping(r, 2);
  const out = mod.mapRoomInView(d, 1, next, true);
  assert.equal(out.groups.f11.rooms[0].housekeepingStatus, 2);
  assert.equal(out.summary.counts.dirty, 0);
  assert.equal(out.summary.counts.clean, 5);
  assert.equal(out.summary.counts.total, 9, 'Tổng giữ');
  assert.equal(out.summary.counts.vacant, 5, 'chip nền giữ');
  assert.equal(out.displayTotals[4], 9);
  assert.equal(out.displayTotals[6], 11);
  assert.equal(d.displayTotals[4], 10, 'không sửa dữ liệu gốc');
  const gone = mod.mapRoomInView(d, 1, next, false);
  assert.deepEqual(gone.groups.f11.rooms, [], 'không còn khớp chip ⇒ rời nhóm');
  assert.equal(gone.groups.f11.total, 0);
  assert.equal(mod.mapRoomInView(d, 99, next, true), d, 'phòng không có ⇒ cùng tham chiếu');
  const noTotals = mod.mapRoomInView(view([r], { displayTotals: null }), 1, next, true);
  assert.equal(noTotals.displayTotals, null, 'API bản cũ: bảng vẫn null');
});

test('phủ lại giá trị ĐANG CHỜ GHI lên dữ liệu vừa nạp (làm mới ngầm trả giá trị cũ); không có gì chờ ⇒ cùng tham chiếu', () => {
  const r = room(1, { housekeepingStatus: 0, displayStatus: 4 });
  const fresh = view([r]);
  const apply = (room0, value) => ({ next: hk.roomAfterHousekeeping(room0, value), keep: true });
  assert.equal(mod.overlayPending(fresh, new Map(), apply), fresh);
  const out = mod.overlayPending(fresh, new Map([[1, 2]]), apply);
  assert.equal(out.groups.f11.rooms[0].housekeepingStatus, 2, 'giá trị đang chờ thắng giá trị cũ của máy chủ');
  const same = mod.overlayPending(fresh, new Map([[1, 0]]), apply);
  assert.equal(same, fresh, 'máy chủ đã khớp giá trị chờ ⇒ không đổi');
  assert.equal(mod.overlayPending(fresh, new Map([[77, 2]]), apply), fresh, 'phòng không còn trong dữ liệu ⇒ bỏ qua');
});

test('keepsRoom: phòng vừa đổi còn khớp ô lọc đang bật không (không khớp ⇒ rời nhóm, «x/y phòng» giảm theo)', () => {
  const filter = { roomTypeIds: [], zoneIds: [], floorIds: [], bookingReference: null };
  const tiles = (over = {}) => ({ vacant: true, occupied: true, reserved: true, outOfOrder: false, dueOut: true, dirty: false, cleaning: false, clean: false, inspected: false, doNotDisturb: false, urgentClean: false, ...over });
  assert.equal(mod.keepsRoom(filter, tiles(), null, 50, room(1)), true, 'không lọc buồng phòng ⇒ giữ');
  assert.equal(mod.keepsRoom(filter, tiles({ dirty: true }), null, 50, room(1, { housekeepingStatus: 2 })), false, 'đang lọc Bẩn mà phòng thành Sạch ⇒ rời');
  assert.equal(mod.keepsRoom(filter, tiles({ dirty: true }), null, 50, room(1, { housekeepingStatus: 0 })), true);
  assert.equal(mod.keepsRoom(filter, tiles({ vacant: false, occupied: false, reserved: false, dueOut: false }), null, 50, room(1)), false, 'không ô nền ⇒ không phòng nào');
});

test('«Chọn tất cả theo bộ lọc»: bỏ trùng, BỎ phòng Hỏng / ngoài tập / khi thiếu quyền; giữ thứ tự gặp + buồng phòng đang lưu', () => {
  const rooms = [room(1, { housekeepingStatus: 0 }), room(2, { status: 3, displayStatus: 0 }), room(3, { outOfSetReason: 0 }), room(1), room(4, { housekeepingStatus: 3 })];
  assert.deepEqual(mod.selectableOf(rooms, true), [{ id: 1, code: '101', housekeepingStatus: 0 }, { id: 4, code: '104', housekeepingStatus: 3 }]);
  assert.deepEqual(mod.selectableOf(rooms, false), [], 'thiếu quyền Housekeeping/Update ⇒ không chọn được phòng nào');
  assert.deepEqual(mod.selectableOf([], true), []);
});

test('localDate: yyyy-MM-dd ⇒ Date giờ máy 00:00; sai / trống ⇒ undefined', () => {
  const d = mod.localDate('2026-12-06T10:30:00');
  assert.equal(d.getFullYear(), 2026); assert.equal(d.getMonth(), 11); assert.equal(d.getDate(), 6); assert.equal(d.getHours(), 0);
  assert.equal(mod.localDate(null), undefined);
  assert.equal(mod.localDate('xyz'), undefined);
});

test('RP-01 hasStaleGroup: có tầng giữ phòng cũ (stale) ở tầng thường hoặc nhóm ngoài tập ⇒ true; không có / stale bị xoá ⇒ false', () => {
  const none = view([room(1)]);
  assert.equal(mod.hasStaleGroup(none), false);
  assert.equal(mod.hasStaleGroup({ groups: { f11: group('f11', [room(1)], { stale: true }) }, outGroup: null }), true);
  assert.equal(mod.hasStaleGroup({ groups: {}, outGroup: group('out', [room(2)], { stale: true, outOfSet: true }) }), true);
  assert.equal(mod.hasStaleGroup({ groups: { f11: group('f11', [room(1)], { stale: false }) }, outGroup: null }), false);
});

test('RP-06 exceedsBatchMax: tổng số phòng theo tầng > trần một lô (1000) ⇒ chặn TRƯỚC khi gom; đúng trần / dưới trần ⇒ cho; số hỏng coi như 0', () => {
  assert.equal(mod.exceedsBatchMax([400, 400, 201], 1000), true, '1001 > 1000');
  assert.equal(mod.exceedsBatchMax([400, 400, 200], 1000), false, 'đúng trần vẫn được');
  assert.equal(mod.exceedsBatchMax([], 1000), false);
  assert.equal(mod.exceedsBatchMax([Number.NaN, -5, 1000], 1000), false, 'NaN / âm ⇒ 0');
  assert.equal(mod.exceedsBatchMax([1500], 1000), true);
});
