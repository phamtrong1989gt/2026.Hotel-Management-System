// channel-sync-util.test.mjs — HÀM THUẦN của màn «Đồng bộ phòng trống» (MOD-16 · F-16-05, F-16-08).
import test from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import { APP, loadTs } from './_ts-loader.mjs';

const DIR = process.env.CHANNEL_SYNC_DIR || join(APP, 'features', 'main', 'channel-sync');
const { mod: u, cleanup } = await loadTs(join(DIR, 'channel-sync.util.ts'));
test.after(cleanup);

const rooms = [{
  roomTypeId: 1, roomTypeName: 'Standard', channelName: 'Std', total: 10, reserve: 1, inactive: false,
  cells: ['2026-12-16', '2026-12-17', '2026-12-18'].map((d) => ({ date: `${d}T00:00:00`, free: 6, base: 5, blocked: 0, held: 4, channelHold: 0 })),
}];
const K = (d) => `1:2026-12-${d}`;

const paint = (over = {}) => u.paintRooms({
  rooms, valueOf: () => 5, invalidOf: () => false, optionsOf: () => ({}), held: new Map(), outcomes: new Map(), noteOf: () => '', ...over,
});

test('đọc kênh: ô máy chủ không trả là CHƯA BIẾT kèm câu của lượt đọc, không phải 0', () => {
  const held = u.heldOf([{ roomTypeId: 1, date: '2026-12-16T00:00:00', channel: 0, error: null }], rooms, 'Hotel Link không trả lời');
  assert.deepEqual(held.get(K(16)), { value: 0, error: null });
  assert.deepEqual(held.get(K(17)), { value: null, error: 'Hotel Link không trả lời' });
  const [room] = paint({ held });
  assert.deepEqual(room.cells.map((c) => c.channel), [0, null, null]);
  assert.equal(room.cells[1].note, 'Hotel Link không trả lời');
  assert.equal(room.drift, 1);
  assert.equal(room.over, 0);
});

test('đẩy: chỉ ô khác số Hotel Link; ô chưa biết số kênh không gửi', () => {
  const held = new Map([[K(16), { value: 7, error: null }], [K(17), { value: 5, error: null }], [K(18), { value: null, error: null }]]);
  const targets = u.pushTargets(paint({ held }));
  assert.deepEqual(u.pushCellsOf(targets), [{ roomTypeId: 1, date: '2026-12-16', quantity: 5 }]);
  assert.equal(paint({ held })[0].over, 1);
});

test('số của ô: không sửa tay thì LUÔN là số mặc định mới nhất; về đúng số mặc định thì thôi là sửa tay', () => {
  const typed = new Map();
  assert.equal(u.cellValue(typed, K(16), 5), 5);
  assert.equal(u.cellValue(typed, K(16), 3), 3);
  u.keepTyped(typed, K(16), 7, 5);
  assert.equal(u.cellValue(typed, K(16), 3), 7);
  u.keepTyped(typed, K(16), 5, 5);
  assert.equal(typed.size, 0);
});

const target = (d, quantity, base = 5) => ({ key: K(d), roomTypeId: 1, date: `2026-12-${d}`, quantity, base });

test('hộp xác nhận: số ô, khoảng ngày, số ô sửa tay + chu kỳ, câu chưa nhận đơn', () => {
  const lines = u.confirmLines([target(18, 2), target(16, 5)], { test: false, autoMinutes: 5, pullStale: true, pullAt: '10:15 16/12' });
  assert.deepEqual(lines, [
    { key: 'confirmPush', params: { n: 2, rooms: 1, from: '16/12', to: '18/12' } },
    { key: 'confirmManual', params: { n: 1, minutes: 5 } },
    { key: 'confirmPullStale', params: { time: '10:15 16/12' } },
  ]);
  assert.deepEqual(u.confirmLines([target(16, 2)], { test: true, autoMinutes: 5, pullStale: false, pullAt: '' }).map((l) => l.key), ['confirmTest']);
  assert.deepEqual(u.confirmLines([target(16, 2)], { test: false, autoMinutes: null, pullStale: true, pullAt: '' }).map((l) => l.key), ['confirmPush', 'confirmManualNoAuto', 'confirmPullNever']);
});

const book = (typed = []) => ({ held: new Map([[K(16), { value: 7, error: null }], [K(17), { value: 7, error: null }], [K(18), { value: 7, error: null }]]), typed: new Map(typed), outcomes: new Map() });
const cell = (d, state, channel, message = null) => ({ roomTypeId: 1, date: `2026-12-${d}T00:00:00`, state, channel, message });
const three = [target(16, 4), target(17, 4), target(18, 3)];
const typedThree = [[K(16), 4], [K(17), 4], [K(18), 3]];

test('đẩy xong: ô đã đẩy / đã khớp bỏ số tay, ô bị từ chối và chưa gửi giữ số đang gõ', () => {
  const b = book(typedThree);
  const out = u.applyPush([cell(16, 'pushed', 4), cell(17, 'rejected', 7, 'Sai mã phòng'), cell(18, 'notSent', null, 'Chưa gửi hết')], three, b);
  assert.deepEqual(out, { pushed: 1, matched: 0, rejected: 1, notSent: 1, tested: 0, partial: true });
  assert.deepEqual([...b.typed], [[K(17), 4], [K(18), 3]]);
  assert.equal(b.held.get(K(16)).value, 4);
  assert.equal(b.held.get(K(18)).value, 7);
  assert.deepEqual(b.outcomes.get(K(18)), { state: 'notSent', message: 'Chưa gửi hết', quantity: 3 });
  const m = book(typedThree);
  u.applyPush([cell(16, 'matched', 4)], three, m);
  assert.equal(m.typed.has(K(16)), false);
});

test('đẩy xong rồi số PMS đổi: ô theo số mới, không còn số cũ để mời đẩy nâng số kênh', () => {
  const b = book();
  u.applyPush([cell(16, 'pushed', 5)], [target(16, 5)], b);
  const fresh = u.cellValue(b.typed, K(16), 2);
  assert.equal(fresh, 2);
});

test('ô gõ lại trong lúc đang đẩy không bị xoá số mới', () => {
  const b = book([[K(16), 6]]);
  u.applyPush([cell(16, 'pushed', 4)], three, b);
  assert.equal(b.typed.get(K(16)), 6);
});

test('chỉ ô bị từ chối, hoặc chỉ ô chưa gửi, cũng là một phần hỏng', () => {
  assert.equal(u.applyPush([cell(16, 'rejected', 7, 'Sai')], three, book()).partial, true);
  assert.equal(u.applyPush([cell(16, 'notSent', null)], three, book()).partial, true);
  assert.equal(u.applyPush([cell(16, 'matched', 4)], three, book()).partial, false);
});

test('chạy thử: máy chủ trả trạng thái tested ⇒ không phải bị từ chối / chưa gửi; giữ số gõ', () => {
  const b = book(typedThree);
  const out = u.applyPush([cell(16, 'tested', 7, 'Chạy thử: không gửi'), cell(17, 'rejected', 7, 'Sai'), cell(18, 'notSent', 7, 'Cấu hình Hotel Link vừa đổi, đã dừng gửi')], three, b);
  assert.deepEqual(out, { pushed: 0, matched: 0, rejected: 1, notSent: 1, tested: 1, partial: true });
  assert.equal(b.outcomes.get(K(16)).state, 'tested');
  assert.equal(b.typed.size, 3);
  assert.equal(b.held.get(K(16)).value, 7);
  assert.equal(u.applyPush([cell(16, 'tested', 7, 'Chạy thử: không gửi')], three, book()).partial, false);
});

test('danh sách ô hỏng gom theo loại phòng và câu; dài thì cắt và đếm số ô còn lại', () => {
  const rows = paint();
  const outcomes = new Map([[K(16), { state: 'rejected', message: 'Sai', quantity: 5 }], [K(17), { state: 'rejected', message: 'Sai', quantity: 5 }],
    [K(18), { state: 'notSent', message: 'Chưa gửi hết', quantity: 5 }]]);
  const all = u.failureLines(rows, outcomes);
  assert.deepEqual(all.lines.map((l) => [l.roomTypeName, l.message, l.dates]), [['Standard', 'Sai', ['2026-12-16', '2026-12-17']], ['Standard', 'Chưa gửi hết', ['2026-12-18']]]);
  assert.equal(all.more, 0);
  assert.equal(u.failureLines(rows, outcomes, 1, 1).more, 2);
  assert.equal(u.failureLines(rows, new Map([[K(16), { state: 'tested', message: 'Chạy thử', quantity: 5 }]])).lines.length, 0);
});

test('số PMS đổi giữa hai bản bảng: trả đúng các ô đổi theo thứ tự hỏi', () => {
  const after = [{ ...rooms[0], cells: rooms[0].cells.map((c, i) => (i === 1 ? { ...c, base: 4 } : c)) }];
  assert.deepEqual(u.changedKeys(rooms, rooms, [K(16), K(17)]), []);
  assert.deepEqual(u.changedKeys(rooms, after, [K(16)]), []);
  assert.deepEqual(u.changedKeys(rooms, after, [K(16), K(17), K(17)]), [K(17)]);
  assert.deepEqual(u.changedKeys(rooms, [], [K(16)]), [K(16)]);
});

test('hộp xác nhận: ô đẩy cao hơn số còn bán được thì nói riêng, kể cả chạy thử; thấp hơn thì không', () => {
  const none = { autoMinutes: 5, pullStale: false, pullAt: '' };
  assert.deepEqual(u.confirmLines([target(16, 4, 2), target(17, 1, 2), target(18, 2, 2)], { test: false, ...none }).at(-1), { key: 'confirmOver', params: { n: 1 } });
  assert.equal(u.confirmLines([target(16, 4, 2)], { test: true, ...none }).some((l) => l.key === 'confirmOver'), true);
  assert.equal(u.confirmLines([target(16, 1, 2)], { test: false, ...none }).some((l) => l.key === 'confirmOver'), false);
});

test('loại phòng bị bỏ ghép: bỏ số tay và kết cục của loại đó, giữ loại còn trong bảng', () => {
  const typed = new Map([[K(16), 3], ['11:2026-12-16', 2]]);
  const outcomes = new Map([['11:2026-12-16', {}], [K(17), {}]]);
  u.dropGoneRooms([typed, outcomes], rooms);
  assert.deepEqual([...typed.keys()], [K(16)]);
  assert.deepEqual([...outcomes.keys()], [K(17)]);
});

test('dòng tổng tính lại theo ô còn hỏng, hết ô hỏng thì ẩn; lượt không hỏng giữ nguyên', () => {
  const summary = { pushed: 5, matched: 0, rejected: 1, notSent: 1, tested: 0, partial: true };
  const both = new Map([[K(16), { state: 'rejected' }], [K(17), { state: 'notSent' }]]);
  assert.equal(u.remainingSummary(summary, both), summary);
  assert.deepEqual(u.remainingSummary(summary, new Map([[K(17), { state: 'notSent' }]])), { ...summary, rejected: 0 });
  assert.deepEqual(u.remainingSummary(summary, new Map([[K(16), { state: 'rejected' }]])), { ...summary, notSent: 0 });
  assert.equal(u.remainingSummary(summary, new Map([[K(16), { state: 'pushed' }]])), null);
  const test = { pushed: 0, matched: 0, rejected: 0, notSent: 0, tested: 6, partial: false };
  assert.equal(u.remainingSummary(test, new Map()), test);
  assert.equal(u.remainingSummary(null, both), null);
});

test('dòng tổng bỏ mục bằng 0', () => {
  assert.deepEqual(u.summaryParts({ pushed: 5, matched: 0, rejected: 1, notSent: 1, tested: 0, partial: true }), [{ key: 'sumPushed', n: 5 }, { key: 'sumRejected', n: 1 }, { key: 'sumNotSent', n: 1 }]);
  assert.deepEqual(u.summaryParts({ pushed: 0, matched: 2, rejected: 0, notSent: 0, tested: 6, partial: false }), [{ key: 'sumTested', n: 6 }, { key: 'sumMatched', n: 2 }]);
});

test('câu từ chối hiện ở ô; chỉ ô bị từ chối tô đỏ', () => {
  const outcomes = new Map([[K(16), { state: 'rejected', message: 'Sai mã', quantity: 5 }], [K(17), { state: 'notSent', message: 'x', quantity: 5 }]]);
  const [room] = paint({ outcomes, noteOf: (key) => (key === K(16) ? 'Sai mã' : '') });
  assert.deepEqual(room.cells.map((c) => c.failed), [true, false, false]);
  assert.equal(room.cells[0].note, 'Sai mã');
});

test('dòng giữ chỗ: ngày dd/MM, tên khách trống khi không có quyền, giữ cờ đơn kênh', () => {
  assert.deepEqual(u.holdRows([{ id: 1, room: '', code: 'A', guest: null, from: '2026-12-16T00:00:00', to: '2026-12-18T00:00:00', status: 1, channelOrder: true }]),
    [{ id: 1, room: '', code: 'A', guest: '', stay: '16/12 – 18/12', status: 1, channelOrder: true }]);
});

test('phép trừ của khung: đơn kênh đếm riêng, không nằm trong Booked', () => {
  const holds = readFileSync(join(DIR, 'parts', 'channel-sync-holds.component.ts'), 'utf8');
  assert.match(holds, /h\.status === status && !h\.channelOrder\)/);
  assert.match(holds, /value: \(hold\) => \(hold\.channelOrder \? HOLD_CHANNEL_ORDER : hold\.status\), cell: cellPill\(HOLD_PILL\)/, 'đơn kênh chưa vào đặt phòng không được ghi Booked');
  for (const field of ['total', 'blocked', 'free', 'reserve']) assert.match(holds, new RegExp(`value: s\\?\\.${field} \\?\\?`));
  assert.match(holds, /s\?\.channelHold \?\? this\.channelOrders\(\)/);
  assert.match(holds, /s \? Math\.max\(0, s\.held - inHouse\)/);
  assert.match(holds, /this\.summary\(\)\?\.base \?\? this\.cell\(\)\.base/);
});

test('tham số nhật ký: bỏ ô lọc trống, giữ người chạy 0 (Tự động)', () => {
  assert.deepEqual(u.logQueryOf({ pageIndex: 1, pageSize: 20, op: '', user: 0, result: null, range: 'AB', orderBy: 'Id' }), { pageIndex: 1, pageSize: 20, user: 0, range: 'AB' });
});

test('dữ liệu gửi nhận: JSON dàn dòng, dạng khác nguyên văn', () => {
  assert.equal(u.prettyPayload('{"a":1}'), '{\n  "a": 1\n}');
  assert.equal(u.prettyPayload('<a/>'), '<a/>');
  assert.equal(u.prettyPayload(null), '');
});

test('số phút đã qua không âm', () => {
  assert.equal(u.minutesSince('2026-12-16T10:00:00', Date.parse('2026-12-16T10:05:30')), 5);
  assert.equal(u.minutesSince('2026-12-16T10:10:00', Date.parse('2026-12-16T10:05:00')), 0);
});


test('ngoài «Số ngày đẩy trước»: ô khoá, không tính lệch, không gửi; đúng mốc thì còn đẩy', () => {
  const held = new Map([[K(16), { value: 7, error: null }], [K(17), { value: 7, error: null }], [K(18), { value: 7, error: null }]]);
  const [room] = paint({ held, pushUntil: '2026-12-17T00:00:00' });
  assert.deepEqual(room.cells.map((c) => c.locked), [false, false, true]);
  assert.equal(room.cells[2].tone, null);
  assert.deepEqual([room.drift, room.over], [2, 2]);
  assert.deepEqual(u.pushTargets([room]).map((t) => t.key), [K(16), K(17)]);
  assert.equal(u.isLocked('2026-12-18', null), false);
  assert.equal(u.isLocked('2026-12-18', undefined), false);
});

test('chưa tăng được vì chưa nhận đủ đơn: danh sách ô hỏng hiện nguyên câu máy chủ', () => {
  const message = 'Chưa nhận đủ đơn từ Hotel Link nên chưa tăng số phòng được, thử lại sau ít phút';
  const { lines } = u.failureLines(paint(), new Map([[K(16), { state: 'notSent', message, quantity: 5 }]]));
  assert.equal(lines[0].message, message);
});

test('dòng nhận đơn: lượt gần nhất lỗi thì nói lỗi, không hiện như đang nhận bình thường', () => {
  const at = '2026-12-16T10:15:00';
  assert.equal(u.pullLineKey({ pullAt: at, pullOk: true }), 'channel-sync.kpiPull');
  assert.equal(u.pullLineKey({ pullAt: at, pullOk: false }), 'channel-sync.kpiPullFailed');
  assert.equal(u.pullLineKey({ pullAt: null, pullOk: false }), 'channel-sync.kpiPullFailedNever');
  assert.equal(u.pullLineKey(null), 'channel-sync.kpiPullNever');
});
