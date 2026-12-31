// =============================================================================
// folio-room-due.test.mjs — canh hộp «Tiền phòng» của một đơn (F-08-06, decisions #104, dev 2026-12-28: một nút, hộp tự liệt kê khoản còn thiếu, tích sẵn khoản ghi được):
//   (1) HÀM THUẦN folio.room-due.util.ts: gộp bốn loại, bỏ khoản đã ghi, tích sẵn, chia lô theo loại / giờ ra, đọc kết quả;
//   (2) LƯỢT NẠP THẬT folio-room-due.load.ts với dịch vụ giả: gọi đủ bốn loại đúng đơn, lấy hết trang, một loại lỗi ⇒ cả lượt lỗi;
//   (3) ĐƯỜNG GHI THẬT của component (cắt từ mã nguồn): mỗi loại một lệnh, dừng khi bị từ chối / đổi ngày / mất phản hồi, còn khoản chưa ghi thì giữ hộp và nạp lại;
//   (4) nối dây thanh ghi: một nút không menu, dịch vụ ghi tay của loại tiền phòng ở «Ghi khác ▾».
//   Giới hạn nói thẳng: không dựng component Angular, không gọi BE. Đột biến trên BẢN SAO: `FOLIO_FE_DIR`.
//   Chạy: `node --test scripts/tests/folio-room-due.test.mjs`.
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from './_component-source.mjs';
import { join } from 'node:path';
import { createRequire } from 'node:module';
import { APP, loadTs } from './_ts-loader.mjs';

const DIR = process.env.FOLIO_FE_DIR || join(APP, 'features', 'main', 'folio');
const typescript = createRequire(import.meta.url)('typescript');
const { of, throwError, firstValueFrom, map, forkJoin, expand, reduce, EMPTY, Subject } = createRequire(import.meta.url)('rxjs');
const raw = (...p) => readFileSync(join(DIR, ...p), 'utf8');
const code = (text) => text.replace(/<!--[\s\S]*?-->/g, '').replace(/\/\*[\s\S]*?\*\//g, '').replace(/^\s*\/\/.*$/gm, '');
const js = (source) => typescript.transpileModule(source, { compilerOptions: { target: typescript.ScriptTarget.ES2022, module: typescript.ModuleKind.ES2022 } }).outputText;
let d;
let base;
const cleanups = [];

before(async () => {
  const due = await loadTs(join(DIR, 'folio.room-due.util.ts'));
  const dot3 = await loadTs(join(DIR, 'folio.dot3.util.ts'));
  d = due.mod;
  base = dot3.mod;
  cleanups.push(due.cleanup, dot3.cleanup);
});
after(() => cleanups.forEach((c) => c?.()));

const line = (id, room, over = {}) => ({ reservationRoomId: id, reservationId: 5, bookingReference: 'BK-5', roomCode: room, rentalType: 0, folioReservationRoomId: id, inTime: '2026-12-26T10:00:00', isNET: false, totalTax: 0, totalService: 0,
  total: 100 * id, priceBasis: 'P' + id, rowCode: null, selectable: true, ...over });
const wait = (id, room, over = {}) => line(id, room, { rowCode: 'CHUA_CO_GIO_RA', selectable: false, ...over });
const view = (bindingCode, rows, over = {}) => ({ bindingCode, systemDate: '2026-12-26T00:00:00', rows, totalCount: rows.length, countAll: rows.length, maxRowsPerBatch: 50, notConfiguredMessage: null, ...over });
const list = (...views) => d.roomDueList(views);
const NONE = new Set();

// ── (1) Hàm thuần ──
test('Gộp bốn loại: xếp theo số phòng (9 trước 10, chưa gán phòng cuối) rồi theo loại; khoản đã ghi không liệt kê, chỉ đếm; loại chưa gán dịch vụ được nêu tên', () => {
  const x = list(view('ROOM_DAY', [line(3, '10'), line(1, '9'), line(2, null), line(4, '11', { rowCode: 'TRUNG', selectable: false })]), view('EAL_IN', [line(1, '9')]),
    view('ROOM_HOUR', [], { notConfiguredMessage: 'Khách sạn chưa cấu hình dịch vụ tiền phòng theo giờ' }), view('EAL_OUT', [line(6, '8', { rowCode: 'THIEU_GIA', selectable: false, total: null })]));
  assert.deepEqual(x.rows.map((r) => r.key), ['EAL_OUT|6', 'ROOM_DAY|1', 'EAL_IN|1', 'ROOM_DAY|3', 'ROOM_DAY|2']);
  assert.equal(x.already, 1);
  assert.deepEqual(x.unconfigured, ['ROOM_HOUR']);
  assert.equal(x.date, '2026-12-26T00:00:00');
  assert.equal(x.perBatch, 50);
  assert.equal(list(view('ROOM_DAY', [], { systemDate: null })).date, null, 'chưa có ngày hệ thống');
});

test('Tích sẵn mọi khoản ghi được; khoản chờ giờ ra / lỗi / không có số tiền không tích và không cộng; bỏ tích thì trừ ra', () => {
  const { rows } = list(view('ROOM_DAY', [line(1, '1'), line(2, '2'), line(3, '3', { rowCode: 'THIEU_GIA', selectable: false, total: null })]), view('ROOM_HOUR', [wait(4, '4')]));
  assert.deepEqual(d.dueSummary(rows, NONE), { count: 2, total: 300 });
  const off = d.toggleDue(NONE, 'ROOM_DAY|2');
  assert.deepEqual(d.dueSummary(rows, off), { count: 1, total: 100 });
  assert.equal(NONE.size, 0, 'trả tập mới');
  assert.equal(d.toggleDue(off, 'ROOM_DAY|2').size, 0, 'bấm lần hai = tích lại');
  assert.equal(d.isDuePicked(rows.find((r) => r.key === 'ROOM_HOUR|4'), NONE), false);
});

test('Công tắc đầu bảng: đang tích hết ⇒ bỏ hết khoản ghi được; còn lại ⇒ tích hết', () => {
  const { rows } = list(view('ROOM_DAY', [line(1, '1'), line(2, '2')]), view('ROOM_HOUR', [wait(4, '4')]));
  const none = d.toggleAllDue(rows, NONE);
  assert.deepEqual([...none].sort(), ['ROOM_DAY|1', 'ROOM_DAY|2']);
  assert.equal(d.toggleAllDue(rows, none).size, 0);
  assert.equal(d.toggleAllDue(rows, new Set(['ROOM_DAY|1'])).size, 0, 'mới tích một phần ⇒ tích hết');
});

test('Giờ ra: máy chủ tính lại một khoản thì chỉ khoản đó đổi; giờ không phát sinh phí ⇒ không ghi được; bỏ giờ ⇒ về như lúc nạp', () => {
  const { rows } = list(view('ROOM_DAY', [line(1, '1')]), view('ROOM_HOUR', [wait(4, '4')]), view('EAL_OUT', [wait(5, '5')]));
  const timed = d.withDueTime(rows, 'ROOM_HOUR|4', { rows: [line(4, '4', { total: 777 })] }, '2026-12-26T15:00');
  const four = timed.find((r) => r.key === 'ROOM_HOUR|4');
  assert.deepEqual([four.row.total, four.time, four.noFee, d.isDuePicked(four, NONE), d.needsDueTime(four)], [777, '2026-12-26T15:00', false, true, true]);
  assert.equal(timed.find((r) => r.key === 'ROOM_DAY|1'), rows.find((r) => r.key === 'ROOM_DAY|1'));
  const free = d.withDueTime(rows, 'EAL_OUT|5', { rows: [] }, '2026-12-26T11:00').find((r) => r.key === 'EAL_OUT|5');
  assert.deepEqual([free.noFee, d.isDuePicked(free, NONE), free.row.total], [true, false, null]);
  const back = d.withoutDueTime(timed, 'ROOM_HOUR|4').find((r) => r.key === 'ROOM_HOUR|4');
  assert.deepEqual([back.time, back.row.rowCode, d.isDuePicked(back, NONE)], [null, 'CHUA_CO_GIO_RA', false]);
  assert.equal(free.row.chargedToTime, '2026-12-26T11:00', 'cột Thời gian nói đúng giờ đã nhập');
  assert.equal(d.needsDueTime(rows.find((r) => r.key === 'ROOM_DAY|1')), false);
});

test('Nhập giờ ra được cả khi tính tới giờ hiện tại bị thiếu bậc giá; không mời nhập ở tiền đêm / Check-in sớm hay khoản đã ghi được', () => {
  const miss = { rowCode: 'THIEU_BAC', selectable: false, total: null };
  const { rows } = list(view('ROOM_DAY', [line(1, '1', miss)]), view('ROOM_HOUR', [line(2, '2', miss), line(3, '3')]), view('EAL_IN', [line(1, '1', miss)]), view('EAL_OUT', [line(4, '4', miss), wait(5, '5')]));
  assert.deepEqual(rows.filter(d.needsDueTime).map((r) => r.key), ['ROOM_HOUR|2', 'EAL_OUT|4', 'EAL_OUT|5']);
});

test('Chia lô: mỗi loại một lô theo thứ tự loại, dòng theo mã phòng-đơn; khoản có giờ ra nhập tay là lô riêng mang giờ đó; quá trần thì tách; khoản bỏ tích không gửi', () => {
  const { rows } = list(view('EAL_IN', [line(2, '2')]), view('ROOM_DAY', [line(3, '1'), line(2, '2'), line(1, '3')]), view('ROOM_HOUR', [wait(8, '8'), wait(9, '9'), line(7, '7')]));
  const timed = d.withDueTime(d.withDueTime(rows, 'ROOM_HOUR|8', { rows: [line(8, '8')] }, 'T8'), 'ROOM_HOUR|9', { rows: [line(9, '9')] }, 'T9');
  const shape = (batches) => batches.map((b) => [b.binding, b.lines.map((l) => l.reservationRoomId), b.checkoutTime]);
  assert.deepEqual(shape(d.dueBatches(timed, NONE, 50)), [['ROOM_DAY', [1, 2, 3], null], ['ROOM_HOUR', [7], null], ['ROOM_HOUR', [8], 'T8'], ['ROOM_HOUR', [9], 'T9'], ['EAL_IN', [2], null]]);
  assert.deepEqual(shape(d.dueBatches(timed, new Set(['ROOM_DAY|2', 'ROOM_HOUR|9', 'EAL_IN|2']), 1)), [['ROOM_DAY', [1], null], ['ROOM_DAY', [3], null], ['ROOM_HOUR', [7], null], ['ROOM_HOUR', [8], 'T8']]);
  assert.deepEqual(d.dueBatches(rows, new Set(['ROOM_DAY|2', 'ROOM_DAY|3']), 50)[0].lines, [{ reservationRoomId: 1, expectedTotal: 100, expectedPriceBasis: 'P1' }], 'gửi đúng số tiền + cơ sở giá đang hiện');
});

const done = (id, over = {}) => ({ batchNo: 1, itemNo: 1, inputIndex: 0, reservationRoomId: id, result: 1, resultCode: 'OK', total: 100 * id, ...over });
test('Đọc kết quả: đã ghi / trùng / chưa ghi kèm lý do; dòng máy chủ không trả ⇒ coi là chưa ghi; ERR-DAY được nhận ra', () => {
  const batch = { binding: 'ROOM_DAY', lines: [1, 2, 3, 4].map((id) => ({ reservationRoomId: id, expectedTotal: 100 * id, expectedPriceBasis: null })), checkoutTime: null };
  const out = d.dueOutcome([{ batch, result: { resultCode: 'OK', rows: [done(1), done(2, { result: 2, resultCode: 'TRUNG' }), done(3, { result: 2, resultCode: 'CAN_XAC_NHAN_LAI', message: 'Giá đổi', total: 350 })] } }]);
  assert.deepEqual([out.posted, out.total, out.duplicate, out.dayStopped], [1, 100, 1, false]);
  assert.deepEqual(out.issues, [{ binding: 'ROOM_DAY', reservationRoomId: 3, code: 'CAN_XAC_NHAN_LAI', message: 'Giá đổi' }, { binding: 'ROOM_DAY', reservationRoomId: 4, code: null, message: null }]);
  assert.equal(d.dueOutcome([{ batch, result: { resultCode: 'ERR-DAY', rows: [] } }]).dayStopped, true);
});

// ── (2) Lượt nạp thật ──
test('Lượt nạp: gọi đủ bốn loại của ĐÚNG đơn, lấy hết trang; một loại bị từ chối / lỗi mạng ⇒ cả lượt lỗi (không nói «đã ghi đủ» khi thiếu một loại)', async () => {
  const body = js(raw('room-charge', 'folio-room-due.load.ts')).replace(/^import .*$/gm, '').replace(/^export /gm, '');
  const { FOLIO_ROOM_CHARGE_BINDINGS } = (await loadTs(join(DIR, 'folio.model.ts'))).mod;
  const { loadRoomDue, RoomDueLoadError } = new Function('EMPTY', 'expand', 'forkJoin', 'map', 'reduce', 'FOLIO_ROOM_CHARGE_BINDINGS', 'roomDueList', `${body}\nreturn { loadRoomDue, RoomDueLoadError };`)(EMPTY, expand, forkJoin, map, reduce, FOLIO_ROOM_CHARGE_BINDINGS, d.roomDueList);
  const calls = [];
  const many = Array.from({ length: 230 }, (_, i) => line(i + 1, String(i + 1)));
  const service = (over = {}) => ({ roomChargePreview: (p) => { calls.push(p); if (over[p.bindingCode]) return over[p.bindingCode]; const all = p.bindingCode === 'ROOM_DAY' ? many : []; return of({ status: true, data: view(p.bindingCode, all.slice((p.pageIndex - 1) * p.pageSize, p.pageIndex * p.pageSize), { totalCount: all.length }) }); } });
  const read = (res) => (res.status ? res.data : null);
  const x = await firstValueFrom(loadRoomDue(service(), 5, read));
  assert.equal(x.rows.length, 230);
  assert.deepEqual(calls.map((p) => `${p.bindingCode}:${p.pageIndex}`).sort(), ['EAL_IN:1', 'EAL_OUT:1', 'ROOM_DAY:1', 'ROOM_DAY:2', 'ROOM_DAY:3', 'ROOM_HOUR:1']);
  assert.ok(calls.every((p) => p.reservationId === 5 && p.pageSize === 100));
  await assert.rejects(firstValueFrom(loadRoomDue(service({ EAL_OUT: of({ status: false, message: 'Không có quyền' }) }), 5, read)), (e) => e instanceof RoomDueLoadError && e.message === 'Không có quyền');
  await assert.rejects(firstValueFrom(loadRoomDue(service({ ROOM_HOUR: throwError(() => new Error('mạng')) }), 5, read)), /mạng/);
});

// ── (3) Đường ghi thật ──
/** Cắt một phương thức của lớp (dòng bắt đầu bằng `head` ở lề 2, tới dấu đóng cùng lề). */
function member(source, head) {
  const at = source.indexOf(`\n  ${head}`);
  assert.ok(at > 0, `có ${head}`);
  return source.slice(at + 1, source.indexOf('\n  }\n', at) + 5);
}
function box(over = {}) {
  const source = code(raw('room-charge', 'folio-room-due-dialog.component.ts'));
  const parts = ['get summary(', 'private async commit(', 'private placeRejected(', 'private async sendAll(', 'private intentOf(', 'private leftText('].map((h) => (h === 'get summary(' ? /\n {2}get summary\(\)[^\n]*\n/.exec(source)[0] : member(source, h)));
  const names = ['dueBatches', 'dueOutcome', 'dueSummary', 'buildRoomChargePayload', 'folioMoney', 'fieldKey', 'fingerprintOf', 'sendWithIntent', 'newFolioIntent', 'placeServerFieldError', 'roomDueKey', 'FOLIO_ROW_CODES'];
  const sent = [];
  const env = {
    ...d, buildRoomChargePayload: base.buildRoomChargePayload, folioMoney: (v) => String(v), fieldKey: (f) => (f ? f[0].toLowerCase() + f.slice(1) : ''), fingerprintOf: (x) => JSON.stringify(x),
    newFolioIntent: (_a, _b, scope) => ({ scope }), placeServerFieldError: (_form, key, message) => { if (!['page', 'checkoutTime'].includes(key) || !message) return false; box.placed = message; return true; }, FOLIO_ROW_CODES: { ErrDay: 'ERR-DAY' },
    sendWithIntent: async (intent, _fp, call) => { const res = await firstValueFrom(call(intent.scope)); return { res, outcome: res.outcome, attempt: {} }; },
  };
  const Box = new Function(...names, js(`class Box {\nintents = new Map();\n${parts.join('\n')}\n}`) + '\nreturn Box;')(...names.map((n) => env[n]));
  const { rows } = list(view('ROOM_DAY', [line(1, '101'), line(2, '102')]), view('EAL_IN', [line(1, '101')]));
  const x = Object.assign(new Box(), {
    list: { perBatch: 50 }, timeKey: over.timeKey ?? null, rows: over.rows ?? rows, off: NONE, reservationId: 5, data: { onChanged: () => { x.changed = (x.changed ?? 0) + 1; } }, roleContext: { accountInfo: { id: 9 }, currentDepartment: 3 }, turn: 3, whereText: 'Folio của từng phòng', topNote: null,
    form: { getRawValue: () => ({ page: 2, note: ' ghi ' }) }, translate: { instant: (k, p) => (p ? `${k}:${JSON.stringify(p)}` : k) }, cdr: { markForCheck() {} }, responseAdapter: { payload: (r) => r.data },
    confirmWrite: async (...a) => { x.asked = a; return over.answer ?? true; }, afterAwaitStopped: () => !!over.stopAfterAsk, readStopped: () => !!over.stopAfterSend, load: () => { x.loads = (x.loads ?? 0) + 1; },
    service: { postRoomCharge: (p) => { sent.push(p); return (over.reply ?? okReply)(p, sent.length); } },
  });
  x.sent = sent;
  return x;
}
const okReply = (p) => of({ status: true, outcome: { ok: true, duplicate: false, message: '' }, data: { resultCode: 'OK', rows: p.lines.map((l) => done(l.reservationRoomId, { total: l.expectedTotal })) } });
const run = async (over) => { const x = box(over); x.back = await x.commit('2026-12-26T00:00:00'); return x; };

test('Ghi hết: hỏi MỘT lần nêu số khoản + tổng, mỗi loại một lệnh đúng đơn / trang / ghi chú / ngày, mỗi lô một mã chống lặp; trả kết quả cho chân hộp đóng', async () => {
  const x = await run();
  assert.deepEqual(x.asked.slice(1), ['folio.roomDue.count:{"n":3}', '400', ['Folio của từng phòng', 'folio.ctx.page:{"n":2}'], 2]);
  assert.deepEqual(x.sent.map((p) => [p.bindingCode, p.reservationId, p.page, p.note, p.expectedDate, p.lines.map((l) => l.reservationRoomId), p.retryOfRequestId]),
    [['ROOM_DAY', 5, 2, 'ghi', '2026-12-26T00:00:00', [1, 2], null], ['EAL_IN', 5, 2, 'ghi', '2026-12-26T00:00:00', [1], null]]);
  assert.equal(new Set(x.sent.map((p) => p.requestId)).size, 2, 'mỗi lô một ý định');
  assert.match(x.back.message, /folio\.roomDue\.posted:\{"n":3,"total":"400"\}/);
  assert.deepEqual([x.loads, x.changed, x.topNote, x.saving], [undefined, 1, null, false]);
});

test('Bấm Quay lại, hộp đã đóng / đổi khách sạn sau khi hỏi ⇒ không gửi lệnh nào', async () => {
  for (const over of [{ answer: false }, { stopAfterAsk: true }]) {
    const x = await run(over);
    assert.deepEqual([x.sent.length, x.back, x.loads], [0, null, undefined]);
  }
});

test('Còn khoản chưa ghi: giữ hộp, nói đã ghi gì + khoản nào còn lại (tên phòng, tên khoản, lý do, không mã), nạp lại danh sách; vẫn gửi loại sau', async () => {
  const x = await run({ reply: (p) => (p.bindingCode === 'ROOM_DAY' ? of({ outcome: { ok: true, message: '' }, data: { resultCode: 'OK', rows: [done(1), done(2, { result: 2, resultCode: 'CAN_XAC_NHAN_LAI', message: 'Số tiền đã đổi.' })] } }) : okReply(p)) });
  assert.equal(x.back, null);
  assert.equal(x.sent.length, 2);
  assert.equal(x.topNote.tone, 'warn');
  assert.match(x.topNote.text, /folio\.roomDue\.posted:\{"n":2,"total":"200"\}/);
  assert.match(x.topNote.text, /folio\.roomDue\.leftLine:\{"room":"102","item":"folio\.roomDue\.kind\.ROOM_DAY","why":"Số tiền đã đổi"\}/);
  assert.deepEqual([x.loads, x.changed], [1, 1]);
});

test('Người khác vừa ghi trước (trùng) hoặc máy chủ trả bảng của lần gửi trước ⇒ không báo «đã ghi hết» mà nạp lại để đối chiếu', async () => {
  const dup = await run({ reply: (p) => of({ outcome: { ok: true, message: '' }, data: { resultCode: 'OK', rows: p.lines.map((l) => done(l.reservationRoomId, { result: 2, resultCode: 'TRUNG' })) } }) });
  assert.deepEqual([dup.back, dup.loads], [null, 1]);
  assert.match(dup.topNote.text, /folio\.roomDue\.postedElsewhere:\{"n":3\}/);
  const replay = await run({ reply: (p) => of({ outcome: { ok: true, duplicate: true, message: '' }, data: { resultCode: 'ERR-DUP', rows: p.lines.map((l) => done(l.reservationRoomId)) } }) });
  assert.deepEqual([replay.back, replay.loads], [null, 1]);
  assert.match(replay.topNote.text, /folio\.roomDue\.replayed/);
});

test('Dừng giữa chừng: đổi ngày hệ thống / bị từ chối / mất phản hồi ⇒ KHÔNG gửi loại sau, nạp lại danh sách', async () => {
  const day = await run({ reply: () => of({ outcome: { ok: true, message: 'Ngày hệ thống đã đổi từ 26 sang 27' }, data: { resultCode: 'ERR-DAY', rows: [] } }) });
  assert.deepEqual([day.sent.length, day.loads, day.back, day.topNote.text], [1, 1, null, 'Ngày hệ thống đã đổi từ 26 sang 27']);
  const refused = await run({ reply: () => of({ outcome: { ok: false, message: 'Folio đã đóng sổ', field: '' }, data: null }) });
  assert.deepEqual([refused.sent.length, refused.loads, refused.back, refused.topNote], [1, 1, null, { tone: 'error', text: 'Folio đã đóng sổ' }]);
  const lost = await run({ reply: (p, n) => (n === 1 ? okReply(p) : throwError(() => new Error('mạng'))) });
  assert.deepEqual([lost.sent.length, lost.loads, lost.back, lost.saving], [2, 1, null, false]);
  assert.match(lost.topNote.text, /folio\.roomDue\.posted:\{"n":2,"total":"300"\}\. folio\.roomDue\.lost/);
});

test('Lỗi của ô Trang khi chưa ghi gì ⇒ đặt lên ô, không nạp lại', async () => {
  const x = await run({ reply: () => of({ outcome: { ok: false, message: 'Trang không hợp lệ', field: 'Page' }, data: null }) });
  assert.deepEqual([x.back, x.loads, x.topNote, box.placed], [null, undefined, null, 'Trang không hợp lệ']);
});

test('Máy chủ từ chối giờ ra: lỗi lên ô chỉ khi ô đang mở cho đúng khoản đó; ô mở cho khoản khác / đã đóng ⇒ nói ở đầu hộp kèm tên phòng', async () => {
  const rows = d.withDueTime(list(view('ROOM_HOUR', [wait(8, '208')])).rows, 'ROOM_HOUR|8', { rows: [line(8, '208')] }, '2026-12-26T11:30');
  const reply = () => of({ outcome: { ok: false, message: 'Giờ ra không được ở tương lai.', field: 'CheckoutTime' }, data: null });
  box.placed = null;
  const same = await run({ rows, reply, timeKey: 'ROOM_HOUR|8' });
  assert.deepEqual([box.placed, same.topNote, same.loads], ['Giờ ra không được ở tương lai.', null, undefined]);
  for (const timeKey of [null, 'ROOM_HOUR|9']) {
    box.placed = null;
    const other = await run({ rows, reply, timeKey });
    assert.deepEqual([box.placed, other.loads, other.topNote.tone], [null, 1, 'error']);
    assert.match(other.topNote.text, /leftLine:\{"room":"208","item":"folio\.roomDue\.kind\.ROOM_HOUR","why":"Giờ ra không được ở tương lai"\}/);
  }
});

test('Mã chống lặp: cùng ngày + cùng loại + cùng phòng ⇒ cùng ý định (bấm lại sau khi mất phản hồi); đổi phòng, đổi loại, sang ngày khác ⇒ ý định khác', () => {
  const x = box();
  const of1 = (binding, ...ids) => x.intentOf({ binding, lines: ids.map((id) => ({ reservationRoomId: id })), checkoutTime: null }, '2026-12-26T00:00:00');
  assert.notEqual(x.intentOf({ binding: 'ROOM_DAY', lines: [{ reservationRoomId: 1 }], checkoutTime: null }, '2026-12-27T00:00:00').scope, of1('ROOM_DAY', 1).scope);
  assert.equal(of1('ROOM_DAY', 1, 2), of1('ROOM_DAY', 1, 2));
  assert.notEqual(of1('ROOM_DAY', 1, 2).scope, of1('ROOM_DAY', 2).scope);
  assert.notEqual(of1('ROOM_DAY', 1).scope, of1('EAL_IN', 1).scope);
  assert.match(of1('ROOM_DAY', 1).scope, /^roomdue:5:/);
});

/** Phần giờ ra + nạp lại chạy bằng mã thật, máy chủ trả lời khi test cho phép. */
function timeBox(rows, over = {}) {
  const source = code(raw('room-charge', 'folio-room-due-dialog.component.ts'));
  const one = (name) => new RegExp(`\\n {2}get ${name}\\(\\)[^\\n]*\\}\\n`).exec(source)[0];
  const parts = [one('busy'), one('timeItem'), ...['load(', 'get emptyKey(', 'enterTime(', 'dropTime(', 'private closeTime(', 'private setTime(', 'private onTimeChanged(', 'private quote(', 'private applyQuote(', 'private quoteFailed('].map((h) => member(source, h))];
  const names = ['takeReady', 'loadRoomDue', 'takeUntilDestroyed', 'toStamp', 'stampToDate', 'receiveMarks', 'withDueTime', 'withoutDueTime', 'toggleDue', 'placeServerFieldError', 'fieldKey', 'RoomDueLoadError'];
  const asked = [], loads = [];
  class RoomDueLoadError extends Error {}
  const env = { ...d, takeReady: (_data, make) => make(), loadRoomDue: () => { const s = new Subject(); loads.push(s); return s; }, takeUntilDestroyed: () => (x) => x, toStamp: (v) => v, stampToDate: (v) => v, receiveMarks: (v) => v,
    placeServerFieldError: () => false, fieldKey: (f) => f, RoomDueLoadError };
  const Box = new Function(...names, js(`class Box {\nloadSeq = 0;\nquoteSeq = 0;\nlistBusy = false;\nquoteBusy = false;\ntimeKey = null;\n${parts.join('\n')}\n}`) + '\nreturn Box;')(...names.map((n) => env[n]));
  const control = { value: null, invalid: false, reset(v) { this.value = v; }, updateValueAndValidity() {} };
  const x = Object.assign(new Box(), { list: over.list === undefined ? { rows, already: 0, unconfigured: [] } : over.list, rows, off: NONE, topNote: null, loadState: 'ready', reservationId: 5, turn: 1, form: { get: () => control }, cdr: { markForCheck() {} }, readStopped: () => false,
    translate: { instant: (k) => k }, responseAdapter: { mutation: (r) => ({ ok: r.status, message: r.message }), payload: (r) => r.data }, service: { roomChargePreview: (p) => { const s = new Subject(); asked.push({ p, s }); return s; } } });
  return Object.assign(x, { asked, loads, control, RoomDueLoadError });
}
const hourRows = () => list(view('ROOM_HOUR', [wait(4, '4')])).rows;

test('Nhập giờ ra: hỏi mốc mặc định rồi tính theo mốc đó; đang tính mà bấm «Bỏ giờ ra» ⇒ nút Ghi mở lại ngay, kết quả về muộn bị bỏ', () => {
  const x = timeBox(hourRows());
  x.enterTime(x.rows[0]);
  assert.deepEqual([x.busy, x.asked[0].p.checkoutTime, x.asked[0].p.reservationRoomId], [true, null, 4]);
  x.asked[0].s.next({ status: true, data: { rows: [], defaultCheckoutTime: '2026-12-26T11:30' } });
  assert.deepEqual([x.busy, x.asked[1].p.checkoutTime, x.control.value], [true, '2026-12-26T11:30', '2026-12-26T11:30']);
  x.dropTime();
  assert.deepEqual([x.busy, x.timeKey], [false, null], 'không kẹt nút Ghi');
  x.asked[1].s.next({ status: true, data: { rows: [line(4, '4')] } });
  assert.deepEqual([x.rows[0].time, d.isDuePicked(x.rows[0], NONE)], [null, false]);
  x.enterTime(x.rows[0]);
  x.asked[2].s.next({ status: true, data: { rows: [], defaultCheckoutTime: '2026-12-26T11:40' } });
  x.asked[3].s.next({ status: true, data: { rows: [line(4, '4')] } });
  assert.deepEqual([x.busy, x.rows[0].time, d.isDuePicked(x.rows[0], NONE)], [false, '2026-12-26T11:40', true]);
  x.control.invalid = true;
  x.onTimeChanged();
  assert.deepEqual([x.busy, x.rows[0].time, d.isDuePicked(x.rows[0], NONE), x.asked.length], [false, null, false, 4], 'ô đang sai ⇒ khoản về chỉ xem, không ghi theo giờ cũ');
});

test('Đang nạp lại danh sách mà sửa ô giờ ra ⇒ nút Ghi vẫn khoá tới khi danh sách mới về; phòng không còn thiếu giờ ra ⇒ nạp lại', () => {
  const x = timeBox(hourRows());
  x.timeKey = 'ROOM_HOUR|4';
  x.load();
  x.control.value = '2026-12-26T12:00';
  x.onTimeChanged();
  x.asked[0].s.next({ status: true, data: { rows: [line(4, '4')] } });
  assert.equal(x.busy, true, 'danh sách cũ chưa được ghi');
  x.loads[0].next({ rows: [], already: 1, unconfigured: [] });
  assert.deepEqual([x.busy, x.rows.length, x.timeKey], [false, 0, null]);
  const y = timeBox(hourRows());
  y.enterTime(y.rows[0]);
  y.asked[0].s.next({ status: true, data: { rows: [], defaultCheckoutTime: null } });
  assert.equal(y.loads.length, 1);
  y.loads[0].next({ rows: [], already: 1, unconfigured: [] });
  assert.equal(y.busy, false);
});

test('Nạp lần đầu bị từ chối ⇒ trạng thái lỗi kèm câu của máy chủ; nạp lại lỗi ⇒ giữ danh sách và câu đang báo; loại chưa gán dịch vụ thì không nói «đã ghi đủ»', () => {
  const x = timeBox([], { list: null });
  x.load();
  x.loads[0].error(new x.RoomDueLoadError('Đơn không thuộc khách sạn này'));
  assert.deepEqual([x.loadState, x.loadMessage, x.busy], ['failed', 'Đơn không thuộc khách sạn này', false]);
  const y = timeBox(hourRows());
  y.topNote = { tone: 'warn', text: 'Đã ghi 2 khoản.' };
  y.load();
  y.loads[0].error(new Error('mạng'));
  assert.deepEqual([y.rows.length, y.topNote.text, y.busy], [1, 'Đã ghi 2 khoản. folio.roomDue.loadError', false]);
  const key = (already, unconfigured) => { y.list = { already, unconfigured }; return y.emptyKey; };
  assert.deepEqual([key(3, []), key(0, []), key(3, ['ROOM_DAY']), key(0, ['ROOM_DAY'])], ['folio.roomDue.allPosted', 'folio.roomDue.none', 'folio.roomDue.noneConfigured', 'folio.roomDue.noneConfigured']);
});

// ── (4) Nối dây ──
test('Hộp: chỉ gọi xem trước theo đơn; giờ ra gửi kèm đúng phòng; bấm Ghi bị khoá khi đang nạp / tính lại; đang ghi thì không đóng được', () => {
  const ts = code(raw('room-charge', 'folio-room-due-dialog.component.ts'));
  const html = code(raw('room-charge', 'folio-room-due-dialog.component.html'));
  assert.match(ts, /roomChargePreview\(\{ bindingCode: item\.binding, reservationId: this\.reservationId, reservationRoomId: item\.row\.reservationRoomId, checkoutTime: time,/);
  assert.match(ts, /takeReady\(this\.data, \(\) => loadRoomDue\(this\.service, this\.reservationId, read\)\)/, 'dùng kết quả nạp trước nếu có');
  assert.match(ts, /if \(this\.asking \|\| this\.saving \|\| this\.busy\) return null;/);
  assert.match(html, /\[canClose\]="confirmClose"/);
  assert.match(html, /\[loading\]="busy"[^>]*\[closeAction\]="footerClose"/);
  assert.match(html, /\[roleEdit\]="data\.roleKey\.PostRoomCharge"[^>]*\[hideSaveNew\]="true" \[readonly\]="loadState !== 'ready' \|\| rows\.length === 0"/, 'không còn khoản nào ⇒ không nút ghi');
  assert.match(html, /\[trackBy\]="trackDue"/);
  assert.match(html, /@if \(!list\?\.date\) \{[\s\S]*?folio\.roomDue\.noDate/);
  assert.match(html, /\{\{ emptyKey \| translate:/);
  assert.match(html, /\[description\]="loadMessage"/);
  assert.doesNotMatch(html, /ct-checkbox/, 'UL23: chọn dòng trong hộp có chân lưu = công tắc');
  assert.match(html, /\[ngModel\]="isPicked\(item\)"[^>]*\[disabled\]="!canPick\(item\)" \(ngModelChange\)="toggle\(item\)"/);
  assert.match(html, /\[ngModel\]="headState\.all"[^>]*\[disabled\]="!headState\.any"[^>]*\(ngModelChange\)="toggleAll\(\)"/);
});

test('Thanh ghi: «Tiền phòng» là MỘT nút theo quyền PostRoomCharge, không menu; nạp xong mới mở hộp; dịch vụ ghi tay của loại tiền phòng nằm ở «Ghi khác ▾»', () => {
  const html = code(raw('main', 'folio-main.component.html'));
  const ts = code(raw('main', 'folio-main.component.ts'));
  assert.match(html, /@if \(roomButtonShown\) \{\s*<span \[matTooltip\]="why\(postState\(data\.roleKey\.PostRoomCharge\)\)"><g-button type="tonal" size="sm" icon="hotel" data-fo="svc-room" \[loading\]="roomOpening" \[disabled\]="!postState\(data\.roleKey\.PostRoomCharge\)\.enabled" \(click\)="openRoomDue\(\)">\{\{ 'folio\.btn\.room' \| translate \}\}<\/g-button><\/span>\s*\}/);
  assert.match(ts, /get roomButtonShown\(\): boolean \{ return this\.hasRole\(this\.data\.roleKey\.PostRoomCharge\); \}/);
  const menu = /<mat-menu #moreWriteMenu="matMenu"[\s\S]*?<\/mat-menu>/.exec(html)[0];
  assert.match(menu, /@if \(canPostService\) \{\s*@for \(s of roomManual; track s\.id\)[\s\S]*?\[disabled\]="!postState\(data\.roleKey\.PostService\)\.enabled" \(click\)="openPostService\(s\.serviceTypeId, s\.id\)"/);
  const open = /openRoomDue\(\): void \{[\s\S]*?\n {2}\}\n/.exec(ts)[0];
  assert.match(open, /if \(!this\.hasRole\(this\.data\.roleKey\.PostRoomCharge\) \|\| this\.cancelOpening \|\| this\.billPending\(\)\) return;/);
  assert.match(open, /openWhenReady\(loadRoomDue\(this\.service, this\.data\.reservationId, read\), \(ready\) => \{/);
  assert.match(open, /mustStop\(this\.destroyed, turn, this\.roleContext\.currentDepartment, false\)\) return;\s*this\.openChild\(FolioRoomDueDialogComponent, \{ \.\.\.this\.writeData\(\), ready \}, 'dialog-xl'\)/);
});

test('Nhãn: mọi khoá folio.roomDue dùng ở hộp có ở vi + en, đủ bốn loại; không khoá thừa', () => {
  const text = raw('room-charge', 'folio-room-due-dialog.component.ts') + raw('room-charge', 'folio-room-due-dialog.component.html');
  const flat = (o, p = '') => Object.entries(o).flatMap(([k, v]) => (v && typeof v === 'object' ? flat(v, `${p}${k}.`) : [`${p}${k}`]));
  const used = new Set([...text.matchAll(/folio\.roomDue\.([A-Za-z.]+)/g)].map((m) => m[1]).filter((k) => !k.endsWith('.')));
  for (const b of ['ROOM_DAY', 'ROOM_HOUR', 'EAL_IN', 'EAL_OUT']) used.add(`kind.${b}`);
  for (const lang of ['vi', 'en']) assert.deepEqual(flat(JSON.parse(raw('i18n', `${lang}.json`)).folio.roomDue).sort(), [...used].sort(), lang);
});
