// =============================================================================
// room-plan-load.util.test.mjs — hàm THUẦN nạp mượt (dev góp ý #16): giữ tham chiếu khi dữ liệu bằng nhau, chỉ thay phần đổi, phòng đầu của đợt «Xem thêm».
//   Chạy: `node --test scripts/tests/room-plan-load.util.test.mjs`. Hàm nằm ở `features/main/room-plan/parts/`.
// =============================================================================

import test, { after } from 'node:test';
import assert from 'node:assert/strict';
import { join } from 'node:path';
import { APP, loadTs } from './_ts-loader.mjs';

const HERE = join(APP, 'features', 'main', 'room-plan', 'parts');
const { mod, cleanup } = await loadTs(join(HERE, 'room-plan-load.util.ts'));
after(cleanup);

const room = (id, displayStatus = 2) => ({ id, code: String(id), displayStatus, bars: [], blockSpans: [], outOfSetReason: null });
const group = (rooms, total = rooms.length) => ({ key: 'f1', floorId: 1, outOfSet: false, open: true, rooms, total, pageIndex: 1, loading: false, error: '' });

test('keepEqual: bằng nội dung ⇒ giữ CHÍNH giá trị cũ (không vẽ lại); khác / chưa có ⇒ lấy mới', () => {
  const a = { x: [1, 2] };
  assert.equal(mod.keepEqual(a, { x: [1, 2] }), a);
  const b = { x: [1, 3] };
  assert.equal(mod.keepEqual(a, b), b);
  assert.equal(mod.keepEqual(null, b), b);
  assert.equal(mod.keepEqual(undefined, b), b);
});

test('stableGroup: nhóm bằng nhau ⇒ nhóm cũ; một phòng đổi ⇒ chỉ phòng đó là đối tượng mới', () => {
  const prev = group([room(1), room(2), room(3)]);
  assert.equal(mod.stableGroup(prev, group([room(1), room(2), room(3)])), prev);
  const next = mod.stableGroup(prev, group([room(1), room(2, 6), room(3)]));
  assert.notEqual(next, prev);
  assert.equal(next.rooms[0], prev.rooms[0]);
  assert.notEqual(next.rooms[1], prev.rooms[1]);
  assert.equal(next.rooms[2], prev.rooms[2]);
});

test('stableGroups: mọi nhóm bằng nhau ⇒ CHÍNH tập cũ; thêm / bớt nhóm ⇒ tập mới, nhóm bằng nhau giữ tham chiếu', () => {
  const prev = { a: group([room(1)]), b: group([room(2)]) };
  assert.equal(mod.stableGroups(prev, { a: group([room(1)]), b: group([room(2)]) }), prev);
  const fewer = mod.stableGroups(prev, { a: group([room(1)]) });
  assert.notEqual(fewer, prev);
  assert.equal(fewer.a, prev.a);
  const changed = mod.stableGroups(prev, { a: group([room(1)]), b: group([room(2, 5)]) });
  assert.notEqual(changed, prev);
  assert.equal(changed.a, prev.a);
  assert.notEqual(changed.b, prev.b);
});

test('firstNewRoomId: phòng đầu đợt nạp thêm; không có phòng mới ⇒ null', () => {
  assert.equal(mod.firstNewRoomId(2, [{ id: 10 }, { id: 11 }, { id: 12 }, { id: 13 }]), 12);
  assert.equal(mod.firstNewRoomId(2, [{ id: 10 }, { id: 11 }]), null);
  assert.equal(mod.firstNewRoomId(0, []), null);
});
