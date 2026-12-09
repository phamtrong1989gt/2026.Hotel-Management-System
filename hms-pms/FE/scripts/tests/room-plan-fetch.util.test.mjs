// =============================================================================
// room-plan-fetch.util.test.mjs — nạp phòng NHIỀU tầng của Sơ đồ phòng (decisions #24): tối đa 4 lời gọi GetRooms CÙNG LÚC, kết quả theo thứ tự tầng, một tầng lỗi không làm hỏng tầng khác,
//   chip nền trống ⇒ không gọi, «Xem thêm» nối trang, «Chọn tất cả theo bộ lọc» gom mọi trang. Chạy: `node --test scripts/tests/room-plan-fetch.util.test.mjs`.
// =============================================================================

import test, { after } from 'node:test';
import assert from 'node:assert/strict';
import { createRequire } from 'node:module';
import { join } from 'node:path';
import { APP, ROOT, loadTs } from './_ts-loader.mjs';

const rx = createRequire(join(ROOT, 'package.json'))('rxjs');
const DIR = process.env.ROOM_PLAN_DIR || join(APP, 'features', 'main', 'room-plan');
const { mod, cleanup } = await loadTs(join(DIR, 'room-plan-fetch.util.ts'), {
  stubs: {
    rxjs: `import { createRequire } from 'node:module';
      const rx = createRequire(${JSON.stringify(join(ROOT, 'package.json'))})('rxjs');
      export const Observable = rx.Observable; export const catchError = rx.catchError; export const from = rx.from; export const map = rx.map; export const mergeMap = rx.mergeMap;
      export const of = rx.of; export const toArray = rx.toArray;`,
  },
});
after(cleanup);

const room = (id) => ({ id, code: String(100 + id) });
const seed = (n, over = {}) => ({ key: `f${n}`, floorId: n, outOfSet: false, total: 3, pages: 1, ...over });
const queryOf = (s, page) => ({ floorId: s.floorId, outOfSet: s.outOfSet, pageIndex: page, pageSize: 2 });
const done = (obs) => new Promise((resolve, reject) => { let last; obs.subscribe({ next: (v) => { last = v; }, error: reject, complete: () => resolve(last) }); });

/** Lời gọi giả có độ trễ; đếm số lời gọi ĐANG BAY lớn nhất. */
function fake(log, { fail = new Set(), pages = {} } = {}) {
  const state = { inFlight: 0, max: 0, calls: [] };
  const fetchPage = (q) => new rx.Observable((sub) => {
    state.inFlight++; state.max = Math.max(state.max, state.inFlight); state.calls.push(`${q.floorId}:${q.pageIndex}`);
    const t = setTimeout(() => {
      state.inFlight--;
      if (fail.has(q.floorId)) { sub.error(new Error('boom')); return; }
      const all = pages[q.floorId] ?? [room(q.floorId * 10 + 1), room(q.floorId * 10 + 2)];
      const items = all.slice((q.pageIndex - 1) * q.pageSize, q.pageIndex * q.pageSize);
      sub.next({ items, total: all.length }); sub.complete();
    }, 5);
    return () => clearTimeout(t);
  });
  log.state = state;
  return fetchPage;
}

test('tối đa 4 lời gọi GetRooms cùng lúc khi nạp 10 tầng; kết quả theo ĐÚNG thứ tự tầng', async () => {
  const log = {};
  const seeds = Array.from({ length: 10 }, (_, i) => seed(i + 1, { total: 2 }));
  const groups = await done(mod.fetchGroups(seeds, queryOf, fake(log), 'lỗi'));
  assert.equal(log.state.calls.length, 10);
  assert.equal(log.state.max, 4, 'đúng trần song song 4');
  assert.deepEqual(groups.map((g) => g.key), seeds.map((s) => s.key));
  assert.ok(groups.every((g) => g.open && g.rooms.length === 2 && g.error === '' && !g.loading));
});

test('trần song song là tham số: 1 ⇒ tuần tự; mặc định lấy ROOM_PLAN_LOAD_CONCURRENCY = 4', async () => {
  const log = {};
  await done(mod.fetchGroups(Array.from({ length: 5 }, (_, i) => seed(i + 1, { total: 2 })), queryOf, fake(log), '', 1));
  assert.equal(log.state.max, 1);
});

test('MỘT tầng lỗi chỉ làm tầng đó mang câu lỗi (rooms rỗng); tầng khác vẫn có phòng', async () => {
  const log = {};
  const groups = await done(mod.fetchGroups([seed(1, { total: 2 }), seed(2, { total: 2 }), seed(3, { total: 2 })], queryOf, fake(log, { fail: new Set([2]) }), 'Không tải được'));
  assert.equal(groups[1].error, 'boom', 'câu lỗi của lời gọi');
  assert.deepEqual(groups[1].rooms, []);
  assert.equal(groups[0].error, '');
  assert.equal(groups[2].rooms.length, 2);
  const noText = await done(mod.fetchGroups([seed(1)], queryOf, () => rx.throwError(() => ({})), 'Không tải được'));
  assert.equal(noText[0].error, 'Không tải được', 'lỗi không có câu ⇒ dùng câu đã dịch');
});

test('chip nền trống (không có câu truy vấn) ⇒ nhóm rỗng, KHÔNG gọi máy chủ', async () => {
  const log = {};
  const groups = await done(mod.fetchGroups([seed(1), seed(2)], () => null, fake(log), ''));
  assert.equal(log.state.calls.length, 0);
  assert.deepEqual(groups.map((g) => [g.total, g.rooms.length, g.pageIndex]), [[0, 0, 1], [0, 0, 1]]);
});

test('«Xem thêm»: nạp trang 1 … pages NỐI liền, dừng khi đủ phòng; pageIndex = số trang đã nạp', async () => {
  const log = {};
  const pages = { 1: [room(1), room(2), room(3), room(4), room(5)] };
  const g = (await done(mod.fetchGroups([seed(1, { total: 5, pages: 2 })], queryOf, fake(log, { pages }), '')))[0];
  assert.deepEqual(log.state.calls, ['1:1', '1:2']);
  assert.deepEqual(g.rooms.map((r) => r.id), [1, 2, 3, 4]);
  assert.equal(g.total, 5);
  assert.equal(g.pageIndex, 2);
  const log2 = {};
  const all = (await done(mod.fetchGroups([seed(1, { total: 2, pages: 5 })], queryOf, fake(log2), '')))[0];
  assert.deepEqual(log2.state.calls, ['1:1'], 'đủ phòng ở trang 1 ⇒ không gọi trang 2');
  assert.equal(all.pageIndex, 1);
});

test('gatherRooms («Chọn tất cả theo bộ lọc»): đọc HẾT các trang của mọi tầng, ≤ 4 cùng lúc; tầng lỗi ⇒ cờ failed', async () => {
  const log = {};
  const pages = { 1: [room(1), room(2), room(3)], 2: [room(4)], 3: [room(5)] };
  const seeds = [seed(1, { total: 3, pages: 2 }), seed(2, { total: 1 }), seed(3, { total: 1 })];
  const got = await done(mod.gatherRooms(seeds, queryOf, fake(log, { pages })));
  assert.deepEqual(got.rooms.map((r) => r.id), [1, 2, 3, 4, 5]);
  assert.equal(got.failed, false);
  assert.ok(log.state.max <= 4);
  const bad = await done(mod.gatherRooms(seeds, queryOf, fake({}, { pages, fail: new Set([2]) })));
  assert.equal(bad.failed, true);
  assert.deepEqual(bad.rooms.map((r) => r.id), [1, 2, 3, 5], 'tầng lỗi bị bỏ, phần còn lại giữ');
});

test('không có nhóm nào ⇒ phát [] ngay', async () => {
  assert.deepEqual(await done(mod.fetchGroups([], queryOf, fake({}), '')), []);
});

test('RP-01: lượt ĐẦU lỗi (tầng chưa từng có phòng) ⇒ tầng rỗng mang câu lỗi + KHÔNG cờ stale (dòng lỗi + «Thử lại»)', async () => {
  const [g] = await done(mod.fetchGroups([seed(1, { total: 2 })], queryOf, fake({}, { fail: new Set([1]) }), 'lỗi', undefined, () => null));
  assert.equal(g.error, 'boom');
  assert.deepEqual(g.rooms, []);
  assert.ok(!g.stale);
  const [g2] = await done(mod.fetchGroups([seed(1, { total: 2 })], queryOf, fake({}, { fail: new Set([1]) }), 'lỗi', undefined, () => ({ key: 'f1', rooms: [] })));
  assert.equal(g2.error, 'boom', 'nhóm cũ không có phòng ⇒ coi như chưa từng nạp');
});

test('RP-01: lượt SAU lỗi khi tầng đã có phòng ⇒ GIỮ phòng cũ, error rỗng, stale = true; tầng khác không ảnh hưởng', async () => {
  const old = { key: 'f2', floorId: 2, outOfSet: false, open: false, rooms: [room(21), room(22)], total: 2, pageIndex: 1, loading: true, error: '' };
  const groups = await done(mod.fetchGroups([seed(1, { total: 2 }), seed(2, { total: 2 })], queryOf, fake({}, { fail: new Set([2]) }), 'lỗi', undefined, (k) => (k === 'f2' ? old : null)));
  assert.deepEqual(groups[1].rooms.map((r) => r.id), [21, 22], 'phòng cũ còn nguyên');
  assert.equal(groups[1].error, '');
  assert.equal(groups[1].stale, true);
  assert.equal(groups[1].loading, false, 'không kẹt khung xương');
  assert.equal(groups[1].open, true);
  assert.equal(groups[0].stale, undefined);
  assert.equal(groups[0].rooms.length, 2);
});

test('RP-01: lượt sau THÀNH CÔNG ⇒ phòng mới, cờ stale / error được xoá (kể cả khi nhóm cũ đang stale)', async () => {
  const old = { key: 'f1', floorId: 1, outOfSet: false, open: true, rooms: [room(99)], total: 1, pageIndex: 1, loading: false, error: '', stale: true };
  const [g] = await done(mod.fetchGroups([seed(1, { total: 2 })], queryOf, fake({}), 'lỗi', undefined, () => old));
  assert.deepEqual(g.rooms.map((r) => r.id), [11, 12]);
  assert.ok(!g.stale);
  assert.equal(g.error, '');
});

test('RP-01: gatherRooms KHÔNG dùng nhóm cũ — tầng lỗi vẫn là failed (không gom phòng cũ làm phòng đã chọn)', async () => {
  const got = await done(mod.gatherRooms([seed(1, { total: 2 })], queryOf, fake({}, { fail: new Set([1]) })));
  assert.equal(got.failed, true);
  assert.deepEqual(got.rooms, []);
});
