// =============================================================================
// room-block-request-id-20261231.test.mjs — R-02-06-10 (dev chốt 2026-12-31, decisions #42): mã lệnh (RequestId) của hộp Khoá phòng (M2) và hộp Gia hạn (M3) đi theo NỘI DUNG gửi.
//   Bấm lại đúng nội dung ⇒ giữ mã, không ghi hai khoá; nội dung khác ⇒ mã khác, tức lệnh mới (trước đây máy chủ phát lại kết quả cũ, màn báo đã lưu mà giá trị mới mất).
//   Chạy MÃ THẬT của hai component + lớp nền + hàm thuần (nạp bằng _ts-loader); chỉ giả: Angular, lớp nền của lõi, form (giữ giá trị), và MÁY CHỦ GIẢ theo đúng thứ tự K78 / K79
//   (tra mã → khoá cùng loại đang mở / khoá cũ đã đóng ⇒ ERR-STATE lưu theo mã → cổng chặn không lưu → ghi). Không dựng trình duyệt.
//   Đột biến thử trên BẢN SAO: đặt `ROOM_BLOCK_FE_DIR` trỏ tới bản sao thư mục module.
//   Chạy: `npm run check:unit` hoặc `node --test scripts/tests/room-block-request-id-20261231.test.mjs`.
// =============================================================================
import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import * as rxjs from 'rxjs';
import { APP, loadTs } from './_ts-loader.mjs';

const DIR = process.env.ROOM_BLOCK_FE_DIR || join(APP, 'features', 'main', 'room-block');
const RXJS = import.meta.resolve('rxjs');
const HINT = 'T(room-block.earlierSendMaybeSaved)';

/** Lớp nền của lõi rút gọn: đúng những gì hai hộp dùng khi lưu; form chỉ giữ giá trị (luật của ô đã có test riêng ở room-block.util.test.mjs). */
const BASE = `
export class BaseDialogModuleComponent {
  fb = { group: (cfg) => { const v = Object.fromEntries(Object.entries(cfg).map(([k, x]) => [k, x[0]])); return { valid: true, values: v, getRawValue: () => ({ ...v }), get: () => null }; } };
  translate = { instant: (k) => 'T(' + k + ')' };
  cdr = { marks: 0, markForCheck() { this.marks++; } };
  errorResult(message) { return { status: false, message, local: true }; }
}`;
const DECO = 'const d = () => () => undefined;';
const STUBS = {
  '@angular/core': `${DECO} export const Component = d; export const Inject = d; export const ChangeDetectionStrategy = {}; export class Injector {} export class DestroyRef {} export const inject = () => ({});`,
  '@angular/core/rxjs-interop': 'export const takeUntilDestroyed = () => (x) => x;',
  '@angular/material/dialog': 'export class MatDialogRef {} export const MAT_DIALOG_DATA = {};',
  '@angular/forms': 'export const Validators = { required: null, maxLength: () => null };',
  rxjs: `export * from ${JSON.stringify(RXJS)};`,
  '@core/utils/field-validators.util': 'export const notBlank = null;',
  '@ui/shared.module': 'export class SharedModule {}',
  '@ui/base/base-dialog-module.component': BASE,
  '../room-block.service': 'export class RoomBlockService {}',
};

let util; let Form; let Extend; const cleanups = [];
before(async () => {
  const load = async (...p) => { const x = await loadTs(join(DIR, ...p), { stubs: STUBS }); cleanups.push(x.cleanup); return x.mod; };
  util = await load('room-block.util.ts');
  Form = (await load('form', 'room-block-form.component.ts')).RoomBlockFormComponent;
  Extend = (await load('extend', 'room-block-extend.component.ts')).RoomBlockExtendComponent;
});
after(() => cleanups.forEach((fn) => fn()));

/** Máy chủ giả: `lose` = phản hồi của lần gửi kế bị mất ('sau' khi ghi · 'trước' khi ghi); `gate` = câu chặn của cổng. */
function makeServer(blocks = []) {
  const s = { blocks, stored: new Map(), sent: [], lose: '', gate: '' };
  const reply = (id, run) => {
    const lose = s.lose; s.lose = '';
    if (lose === 'trước') return rxjs.throwError(() => new Error('mất mạng'));
    const old = s.stored.get(id);
    let res;
    if (old) res = old.status ? { status: true, data: { ...old.data, isDuplicate: true, resultCode: 'ERR-DUP' } } : old;
    else {
      res = run();
      if (res.status || res.data?.resultCode === 'ERR-STATE') s.stored.set(id, res);
    }
    return lose === 'sau' ? rxjs.throwError(() => new Error('mất phản hồi')) : rxjs.of(res);
  };
  const state = (message) => ({ status: false, message, data: { resultCode: 'ERR-STATE' } });
  const ok = (block) => { s.blocks.push(block); return { status: true, data: { block, warnings: [], resultCode: 'OK' } }; };
  s.service = {
    createRoomBlock: (p) => { s.sent.push(p); return reply(p.requestId, () => {
      if (s.blocks.some((b) => b.open && b.type === p.type)) return state('Phòng đã có khoá loại này đang hiệu lực');
      if (s.gate) return { status: false, message: s.gate };
      return ok({ open: true, type: p.type, reason: p.reason, end: p.plannedEndDate });
    }); },
    extendRoomBlock: (p) => { s.sent.push(p); return reply(p.requestId, () => {
      const old = s.blocks.find((b) => b.id === p.id);
      if (!old.open) return state('Khoá này đã được đóng.');
      old.open = false;
      return ok({ open: true, type: old.type, reason: p.reason, end: p.newPlannedEndDate });
    }); },
  };
  return s;
}

/** Mở một hộp (mã thật) nối với máy chủ giả; `press(giá trị đổi)` = sửa ô rồi bấm nút lưu; mất mạng ⇒ 'lỗi mạng'. */
function open(Box, server, dto, values) {
  const seen = { conflicts: 0 };
  const data = { dto, room: { id: 12, code: '101' }, roleKey: {}, onConflict: () => { seen.conflicts += 1; } };
  const box = new Box({}, data, {});
  Object.assign(box, { data, service: server.service, dateState: 'ready', systemDate: '2026-12-31' });
  Object.assign(box.form.values, values);
  const press = async (change = {}) => {
    Object.assign(box.form.values, change);
    try { return await box.saveApi(false); } catch { return 'lỗi mạng'; }
  };
  return { box, press, seen };
}
const D = (day) => new Date(2027, 0, day);
const lock = (server) => open(Form, server, null, { type: 0, reason: 'Hỏng điều hoà', startDate: D(1), plannedEndDate: D(3) });
const ids = (server) => server.sent.map((p) => p.requestId);

test('M2: mất phản hồi rồi bấm lại ĐÚNG nội dung ⇒ cùng mã, máy chủ trả kết quả cũ, chỉ MỘT khoá', async () => {
  const s = makeServer(); s.lose = 'sau';
  const { box, press, seen } = lock(s);
  assert.equal(await press(), 'lỗi mạng');
  const res = await press({ reason: '  Hỏng điều hoà ' });   // chỉ thêm khoảng trắng: thân lệnh như cũ
  assert.deepEqual([res.status, res.data.isDuplicate, s.blocks.length], [true, true, 1]);
  assert.equal(ids(s)[0], ids(s)[1]);
  assert.ok(ids(s)[0].length > 0 && ids(s)[0].length <= 64);
  assert.deepEqual([box.blockError, seen.conflicts], ['', 0]);
});

test('M2: mất phản hồi, đổi ngày hoặc lý do rồi bấm lại ⇒ mã KHÁC; lần trước đã ghi thì báo rõ, KHÔNG coi là đã lưu, danh sách nạp lại', async () => {
  for (const change of [{ plannedEndDate: D(9) }, { reason: 'Sơn lại phòng' }, { startDate: D(2) }]) {
    const s = makeServer(); s.lose = 'sau';
    const { box, press, seen } = lock(s);
    await press();
    assert.equal(await press(change), null, 'không được trả phong bì thành công');
    assert.notEqual(ids(s)[0], ids(s)[1]);
    assert.equal(box.blockError, `Phòng đã có khoá loại này đang hiệu lực. ${HINT}`);
    assert.deepEqual([s.blocks.length, s.blocks[0].reason, s.blocks[0].end, seen.conflicts], [1, 'Hỏng điều hoà', '2027-01-03', 1]);
    assert.ok(box.cdr.marks > 0);
  }
});

test('M2: đổi rồi trả ô về nội dung ban đầu ⇒ dùng lại mã ban đầu, nhận đúng kết quả đã ghi', async () => {
  const s = makeServer(); s.lose = 'sau';
  const { box, press } = lock(s);
  await press();
  await press({ plannedEndDate: D(9) });
  const res = await press({ plannedEndDate: D(3) });
  assert.deepEqual([res.status, res.data.block.end, box.blockError, s.blocks.length], [true, '2027-01-03', '', 1]);
  assert.equal(ids(s)[2], ids(s)[0]);
});

test('M2: lần trước CHƯA ghi mà mất mạng, đổi ngày rồi bấm lại ⇒ ghi đúng giá trị MỚI', async () => {
  const s = makeServer(); s.lose = 'trước';
  const { press } = lock(s);
  await press();
  const res = await press({ plannedEndDate: D(9) });
  assert.deepEqual([res.status, res.data.isDuplicate, s.blocks.map((b) => b.end)], [true, undefined, ['2027-01-09']]);
});

test('M2: cổng chặn ⇒ giữ câu của máy chủ nguyên văn, giữ mã của nội dung đó, không nạp lại danh sách, không nhắc «lần bấm trước»', async () => {
  const s = makeServer(); s.gate = 'Phòng đang có khách (In-house)';
  const { box, press, seen } = lock(s);
  assert.equal(await press(), null);
  assert.deepEqual([box.blockError, seen.conflicts], ['Phòng đang có khách (In-house)', 0]);
  s.gate = '';
  assert.equal((await press()).status, true);
  assert.equal(ids(s)[0], ids(s)[1]);
});

test('M2: ERR-STATE khi mọi lần trước đều có phản hồi ⇒ câu nguyên văn (không nhắc), nạp lại danh sách, bấm lại cùng nội dung là mã MỚI', async () => {
  const other = { open: true, type: 0, reason: 'người khác khoá', end: null };
  const s = makeServer([other]);
  const { box, press, seen } = lock(s);
  await press();
  assert.deepEqual([box.blockError, seen.conflicts], ['Phòng đã có khoá loại này đang hiệu lực', 1]);
  other.open = false;   // người kia vừa mở khoá
  assert.equal((await press()).status, true);
  assert.notEqual(ids(s)[0], ids(s)[1]);
});

test('M2: lần 1 đã ghi mà mất phản hồi, lần 2 cùng nội dung gặp lỗi chung, lần 3 đổi ngày ⇒ VẪN nhắc «lần bấm trước» (lỗi chung không chứng minh lần 1 chưa ghi)', async () => {
  const s = makeServer(); s.lose = 'sau';
  const { box, press } = lock(s);
  await press();
  const real = s.service.createRoomBlock;
  s.service.createRoomBlock = () => rxjs.of({ status: false, message: 'Có lỗi xảy ra' });
  assert.equal(await press(), null);
  assert.equal(box.blockError, 'Có lỗi xảy ra');
  s.service.createRoomBlock = real;
  await press({ plannedEndDate: D(9) });
  assert.equal(box.blockError, `Phòng đã có khoá loại này đang hiệu lực. ${HINT}`);
});

test('M2: mất phản hồi rồi đổi LOẠI ⇒ lệnh mới được ghi thật, phòng có hai khoá khác loại (R-02-06-9), không nhận kết quả cũ', async () => {
  const s = makeServer(); s.lose = 'sau';
  const { press } = lock(s);
  await press();
  const res = await press({ type: 1, plannedEndDate: null });
  assert.notEqual(ids(s)[0], ids(s)[1]);
  assert.deepEqual([res.status, res.data.isDuplicate, res.data.block.type, s.blocks.map((b) => b.type)], [true, undefined, 1, [0, 1]]);
});

test('M2: hai nội dung cùng mất phản hồi, một cái đã rõ ⇒ cái kia vẫn còn được nhắc', async () => {
  const s = makeServer(); s.lose = 'sau';
  const { box, press } = lock(s);
  await press();                                   // A: đã ghi, mất phản hồi
  s.lose = 'sau'; await press({ reason: 'B' });    // B: máy chủ trả ERR-STATE nhưng cũng mất
  await press();                                   // B lần nữa: rõ là ERR-STATE
  assert.equal(box.blockError, `Phòng đã có khoá loại này đang hiệu lực. ${HINT}`);
});

test('M3: mất phản hồi rồi đổi ngày ⇒ mã khác, báo «đã được đóng» kèm nhắc; bấm lại đúng nội dung ⇒ kết quả cũ, không gia hạn hai lần', async () => {
  const old = { id: 7, open: true, type: 0, reason: 'Hỏng', end: '2027-01-03' };
  const s = makeServer([old]); s.lose = 'sau';
  const { box, press, seen } = open(Extend, s, { id: 7, type: 0, reason: 'Hỏng', plannedEndDate: '2027-01-03' }, { newPlannedEndDate: D(5) });
  assert.equal(await press(), 'lỗi mạng');
  assert.equal(await press({ newPlannedEndDate: D(8) }), null);
  assert.notEqual(ids(s)[0], ids(s)[1]);
  assert.deepEqual([box.blockError, seen.conflicts], [`Khoá này đã được đóng. ${HINT}`, 1]);
  const res = await press({ newPlannedEndDate: D(5) });
  assert.deepEqual([res.status, res.data.isDuplicate, s.blocks.length, s.blocks[1].end], [true, true, 2, '2027-01-05']);
});

test('chưa có ngày hệ thống / form sai ⇒ KHÔNG gửi, không tốn mã', async () => {
  const s = makeServer();
  const { box, press } = lock(s);
  box.dateState = 'failed';
  assert.equal((await press()).local, true);
  box.dateState = 'ready'; box.form.valid = false;
  assert.equal((await press()).local, true);
  assert.equal(s.sent.length, 0);
});

test('BlockRequestIds: mỗi nội dung một mã; mã trong thân lệnh đầu vào bị bỏ qua; đã rõ kết quả chỉ bỏ đúng mã đó', () => {
  let n = 0;
  const r = new util.BlockRequestIds(() => `m${(n += 1)}`);
  const a = { id: 1, reason: 'a', requestId: '' };
  assert.equal(r.hasUnanswered, false);
  assert.deepEqual(r.stamp(a), { id: 1, reason: 'a', requestId: 'm1' });
  assert.equal(a.requestId, '', 'không sửa thân lệnh của nơi gọi');
  assert.equal(r.stamp({ ...a, requestId: 'rác' }).requestId, 'm1');
  assert.equal(r.stamp({ ...a, reason: 'b' }).requestId, 'm2');
  r.answered('m2', true);
  assert.equal(r.hasUnanswered, true, 'm1 vẫn chưa rõ');
  assert.equal(r.stamp(a).requestId, 'm1');
  assert.equal(r.stamp({ ...a, reason: 'b' }).requestId, 'm3');
  r.answered('m3', false);
  assert.equal(r.stamp({ ...a, reason: 'b' }).requestId, 'm3', 'từ chối không lưu ⇒ giữ mã');
  r.answered('m3', false);
  for (const left of [true, true, false]) { r.answered('m1', false); assert.equal(r.hasUnanswered, left, 'm1 gửi ba lần: trừ từng lần một'); }
  r.answered('m1', false);
  assert.equal(r.hasUnanswered, false, 'phản hồi thừa không làm sai số đếm');
  r.stamp(a); r.stamp(a); r.answered('m1', true);
  assert.equal(r.hasUnanswered, false, 'đã rõ kết quả thì mọi lần gửi của mã đó đều rõ');
});

test('BlockRequestIds: MỌI trường của thân lệnh Khoá / Gia hạn đều tính vào nội dung (đổi một trường ⇒ mã khác)', () => {
  const drafts = [
    util.buildCreatePayload({ type: 0, reason: 'a', startDate: D(1), plannedEndDate: D(3) }, 12, ''),
    util.buildExtendPayload({ reason: 'a', newPlannedEndDate: D(5) }, 7, ''),
  ];
  for (const draft of drafts) {
    const r = new util.BlockRequestIds();
    const first = r.stamp(draft).requestId;
    for (const field of Object.keys(draft).filter((k) => k !== 'requestId')) assert.notEqual(r.stamp({ ...draft, [field]: 'khác' }).requestId, first, field);
    assert.equal(r.stamp({ ...draft }).requestId, first);
  }
});

test('nối dây: danh sách truyền hàm nạp lại cho cả hai hộp; câu nhắc có đủ vi / en', () => {
  const list = readFileSync(join(DIR, 'room-block.component.ts'), 'utf8');
  for (const box of ['RoomBlockFormComponent, null', 'RoomBlockExtendComponent, row']) {
    assert.ok(list.includes(`this.openEditDialogAny(${box}, 'dialog-md', (res: unknown) => this.afterWrite(res), { room: this.data.room, onConflict: () => this.searchPage() });`), box);
  }
  for (const lang of ['vi', 'en']) assert.ok(JSON.parse(readFileSync(join(DIR, 'i18n', `${lang}.json`), 'utf8'))['room-block'].earlierSendMaybeSaved, lang);
});
