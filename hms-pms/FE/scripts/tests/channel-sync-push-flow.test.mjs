// channel-sync-push-flow.test.mjs — HÀNH VI của chuỗi đẩy tay (đọc bảng → áp → so → hỏi → đọc lại → gửi): gọi thật với phụ thuộc giả, đếm lệnh gửi.
import test from 'node:test';
import assert from 'node:assert/strict';
import { join } from 'node:path';
import { APP, loadTs } from './_ts-loader.mjs';

const DIR = process.env.CHANNEL_SYNC_DIR || join(APP, 'features', 'main', 'channel-sync');
const { mod, cleanup } = await loadTs(join(DIR, 'channel-sync.push-flow.ts'));
test.after(cleanup);

const KEY = '1:2026-12-16';
const board = (base = 5, over = {}) => ({ mode: 1, notReady: null, rooms: [{ roomTypeId: 1, cells: [{ date: '2026-12-16T00:00:00', base }] }], ...over });

/** `reads`: bản trả cho từng lần đọc (null = đọc hỏng). `at`: việc xảy ra ngay sau một bước, để giả đổi khoảng ngày. */
async function run({ reads = [board(), board()], ok = true, invalidAfter = 0, targets, staleAfter = '' } = {}) {
  const calls = { read: 0, send: [], applied: [], confirm: [], failed: 0, changed: [], invalid: 0 };
  let shown = board();
  let stale = false;
  const mark = (step) => { if (staleAfter === step) stale = true; };
  const target = { key: KEY, roomTypeId: 1, date: '2026-12-16', quantity: 4, base: 5 };
  await mod.runPush({
    shown: () => shown,
    read: async () => { const next = reads[calls.read++]; mark('read' + calls.read); return next; },
    apply: (next) => { shown = next; calls.applied.push(next); },
    targets: () => (targets ? targets(calls) : [target]),
    invalid: () => invalidAfter > 0 && calls.applied.length >= invalidAfter,
    showInvalid: async () => { calls.invalid++; },
    confirm: async (list, seen) => { calls.confirm.push([list, seen]); mark('confirm'); return ok; },
    send: async (list) => { calls.send.push(list); },
    stale: () => stale,
    readFailed: () => { calls.failed++; },
    changed: (what, key) => { calls.changed.push([what, key]); },
  });
  return calls;
}

test('không đổi gì: đọc hai lần, hỏi một lần, gửi đúng một lần', async () => {
  const c = await run();
  assert.deepEqual([c.read, c.confirm.length, c.send.length, c.changed.length], [2, 1, 1, 0]);
  assert.equal(c.send[0][0].quantity, 4);
  assert.equal(c.applied.length, 2);
});

test('số PMS đổi trước khi hỏi: không hỏi, không gửi, chỉ tới ô đổi', async () => {
  const c = await run({ reads: [board(2)] });
  assert.deepEqual([c.confirm.length, c.send.length], [0, 0]);
  assert.deepEqual(c.changed, [['numbers', KEY]]);
});

test('số PMS đổi trong lúc hộp đang mở: không gửi số cũ', async () => {
  const c = await run({ reads: [board(), board(2)] });
  assert.deepEqual([c.confirm.length, c.send.length, c.applied.length], [1, 0, 2]);
  assert.deepEqual(c.changed, [['numbers', KEY]]);
});

test('chế độ đổi hoặc chưa dùng được trong lúc hộp đang mở: không gửi', async () => {
  const mode = await run({ reads: [board(), board(5, { mode: 2 })] });
  assert.deepEqual([mode.send.length, mode.changed], [0, [['mode', '']]]);
  const window = await run({ reads: [board(5, { pushUntil: '2026-12-30' }), board(5, { pushUntil: '2026-12-20' })] });
  assert.deepEqual([window.send.length, window.changed], [0, [['numbers', '']]]);
  const off = await run({ reads: [board(), board(5, { notReady: 'OFF' })] });
  assert.deepEqual([off.send.length, off.changed, off.applied.length], [0, [], 2], 'màn tự hiện tình trạng đang tắt, không nói «số phòng vừa đổi»');
});

test('đọc hỏng ở lần nào cũng không gửi', async () => {
  const first = await run({ reads: [null] });
  assert.deepEqual([first.confirm.length, first.send.length, first.failed], [0, 0, 1]);
  const second = await run({ reads: [board(), null] });
  assert.deepEqual([second.confirm.length, second.send.length, second.failed], [1, 0, 1]);
});

test('chưa dùng được ở lần đọc đầu: chỉ áp bảng', async () => {
  const c = await run({ reads: [board(5, { notReady: 'OFF' })] });
  assert.deepEqual([c.applied.length, c.confirm.length, c.send.length], [1, 0, 0]);
});

test('quỹ phòng co lại dưới số đang gõ (base không đổi): đi đường ô sai, không im lặng', async () => {
  const before = await run({ invalidAfter: 1 });
  assert.deepEqual([before.invalid, before.confirm.length, before.send.length], [1, 0, 0]);
  const during = await run({ invalidAfter: 2 });
  assert.deepEqual([during.invalid, during.confirm.length, during.send.length], [1, 1, 0]);
});

test('không còn ô nào phải gửi, hoặc bấm Huỷ: không gửi', async () => {
  const empty = await run({ targets: () => [] });
  assert.deepEqual([empty.read, empty.send.length], [0, 0]);
  const matched = await run({ targets: (c) => (c.applied.length ? [] : [{ key: KEY }]) });
  assert.deepEqual([matched.confirm.length, matched.send.length, matched.changed], [0, 0, [['numbers', '']]], 'mọi ô định đẩy vừa bị khoá: phải nói ra');
  const cancel = await run({ ok: false });
  assert.deepEqual([cancel.read, cancel.send.length], [1, 0]);
});

test('đổi khoảng ngày / rời màn giữa chừng: dừng im lặng ở mọi chặng', async () => {
  for (const staleAfter of ['read1', 'confirm', 'read2']) {
    const c = await run({ staleAfter });
    assert.deepEqual([staleAfter, c.send.length, c.failed, c.changed.length], [staleAfter, 0, 0, 0]);
  }
  assert.equal((await run({ staleAfter: 'read1' })).applied.length, 0);
  assert.equal((await run({ staleAfter: 'confirm' })).read, 1);
  assert.equal((await run({ staleAfter: 'read2' })).applied.length, 1);
});
