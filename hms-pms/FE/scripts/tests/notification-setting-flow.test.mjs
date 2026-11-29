// =============================================================================
// notification-setting-flow.test.mjs — CHẠY THẬT luồng Lưu / tải lại của trang «Tham số gửi thông báo» (MOD-14 · F-14-03):
//   rời trang giữa chừng thì dừng (không PUT, không mở hộp, đóng hộp đang mở), đang hỏi «bỏ thay đổi?» thì không PUT, khách sạn đổi giữa chừng thì không ghi, đổi ngữ cảnh tài khoản thì tải lại (sửa dở thì hỏi),
//   lượt nạp mới huỷ lượt đang bay.
//   Cách làm: lấy NGUYÊN VĂN thân các hàm `save`, `mergeLatest`, `onContextChanged`, `reload`, `load`, `watchDestroy`, `askConfirm` từ component, biên dịch bằng TypeScript thành một lớp trần,
//   cấp hàm thuần thật của util + rxjs thật; Angular / lõi được thay bằng đồ giả tối thiểu. Giới hạn: không dựng component thật, không có trình duyệt.
//   Đột biến thử trên BẢN SAO (không sửa mã thật): `NOTIFICATION_SETTING_WIRING_DIR` (thư mục module) ⇒ test PHẢI đỏ (lessons #3).
//   Chạy: `node --test scripts/tests/notification-setting-flow.test.mjs`.
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import ts from 'typescript';
import { Subject, firstValueFrom, map, of } from 'rxjs';
import { APP, loadTs } from './_ts-loader.mjs';
import { readFileSync as readCore } from '../../../../../0.Core/src/Core/FE/tools/fe-overlay-fs.mjs';

const DIR = process.env.NOTIFICATION_SETTING_WIRING_DIR || join(APP, 'features', 'main', 'notification-setting');
const METHODS = [
  /^ {2}async save\(\)[\s\S]*?\n {2}\}/m,
  /^ {2}private async mergeLatest\([\s\S]*?\n {2}\}/m,
  /^ {2}protected override onContextChanged\([\s\S]*?\n {2}\}/m,
  /^ {2}reload\(\): void \{[\s\S]*?\n {2}\}/m,
  /^ {2}load\(\): void \{[\s\S]*?\n {2}\}/m,
  /^ {2}private watchDestroy\(\)[\s\S]*?\n {2}\}/m,
  /^ {2}private askConfirm\([\s\S]*?\n {2}\}/m,
];

/** Mã hộp «bỏ thay đổi?» — đọc HẰNG THẬT của lõi, không chép tay. */
const LEAVE_DIALOG_ID = /export const UNSAVED_CHANGES_DIALOG_ID = '([^']+)'/.exec(
  readCore(join(APP, 'platform', 'ui', 'dialogs', 'unsaved-changes', 'unsaved-changes.guard.ts'), 'utf8'))?.[1];

let util;
let Page;
let discardAnswer = () => of(false);
let discardAsked = 0;
const cleanups = [];

before(async () => {
  const u = await loadTs(join(DIR, 'notification-setting.util.ts'));
  const m = await loadTs(join(DIR, 'notification-setting.model.ts'));
  cleanups.push(u.cleanup, m.cleanup);
  util = u.mod;
  const source = readFileSync(join(DIR, 'notification-setting.component.ts'), 'utf8').replace(/\r\n/g, '\n');
  const bodies = METHODS.map((pattern) => {
    const found = pattern.exec(source)?.[0];
    assert.ok(found, `không lấy được hàm ${pattern}`);
    return found;
  });
  const js = ts.transpileModule(`class Harness {\n${bodies.join('\n\n')}\n}`, { compilerOptions: { target: ts.ScriptTarget.ES2022, module: ts.ModuleKind.ESNext } }).outputText;
  const deps = {
    ...util, ...m.mod, firstValueFrom, map,
    placeServerFieldError: () => false,
    UNSAVED_CHANGES_DIALOG_ID: LEAVE_DIALOG_ID,
    takeUntilDestroyed: () => (source) => source,
    ConfirmationDialogComponent: class {},
    confirmDiscard: () => { discardAsked++; return discardAnswer(); },
  };
  Page = new Function(...Object.keys(deps), `${js}\nreturn Harness;`)(...Object.values(deps));
});

after(() => cleanups.forEach((c) => c?.()));

const server = (hotelId, patch = {}) => ({
  hotelId, hotelName: `KS ${hotelId}`, isDefault: false, updatedDate: '2026-11-29T08:00:00',
  groupThreshold: 5, retryCount: 3, retryIntervalMinutes: 15, retryWindowHours: 24,
  batchWaitRetryCount: 5, batchWaitMinutes: 2, scanIntervalMinutes: 15, addressRetentionDays: 3650, sendChannelOrderNotices: false, ...patch,
});
const read = (dto) => ({ status: true, data: dto });
const saved = (dto) => ({ status: true, data: { resultCode: 'OK', item: dto, warnings: [] } });
const needConfirm = () => ({ status: false, message: 'hỏi', data: { resultCode: 'CONFIRM_REQUIRED', item: null, warnings: [{ code: 'ADDRESS_RETENTION', message: '2 dòng' }] } });
const tick = () => new Promise((resolve) => setImmediate(resolve));

/** Trang đang hiện khách sạn 1, người dùng vừa hạ hạn lưu xuống 90. `reads` / `writes`: mỗi phần tử là hàm trả phản hồi (được làm việc phụ trước khi trả). */
function makePage({ reads = [], writes = [], dirty = true } = {}) {
  const page = new Page();
  const log = [];
  const dialogs = [];
  const destroyers = [];
  const shown = server(1);
  const values = { ...util.formValuesOf(shown), addressRetentionDays: 90 };
  const state = { dirty };
  const openIds = new Set();
  Object.assign(page, {
    destroyed: false, contextStale: false, confirmRef: null, saving: false, serverCrossError: '', canEdit: true,
    dto: shown, saved: util.formValuesOf(shown),
    destroyRef: { onDestroy: (callback) => destroyers.push(callback) },
    form: { valid: true, getRawValue: () => ({ ...values }), patchValue: (v) => Object.assign(values, v), markAllAsTouched() {} },
    service: {
      getSetting: () => of(reads.shift()()),
      saveSetting: (payload) => { log.push(['put', payload]); return of(writes.shift()()); },
    },
    responseAdapter: { mutation: (r) => ({ ok: r.status, message: r.message, field: r.field }), payload: (r) => r.data },
    gSnack: { success: () => log.push(['success']), warn: (m) => log.push(['warn', m.title]) },
    dialog: {
      getDialogById: (id) => (openIds.has(id) ? { id } : undefined),
      open: () => {
        const closed = new Subject();
        const ref = { answers: [], close(v) { this.answers.push(v); closed.next(v); closed.complete(); }, afterClosed: () => closed };
        dialogs.push(ref);
        return ref;
      },
    },
    t: (key) => key,
    apply: (dto) => log.push(['apply', dto.hotelId]),
    load: () => log.push(['load']),
    hasUnsavedChanges: () => state.dirty,
  });
  Object.defineProperty(page, 'canSaveNow', { get: () => !page.saving });
  Object.defineProperty(page, 'crossInvalid', { get: () => false });
  page.watchDestroy();
  discardAsked = 0;
  discardAnswer = () => of(false);
  const count = (kind) => log.filter((x) => x[0] === kind).length;
  /** Guard rời trang của lõi mở / đóng hộp «bỏ thay đổi?». */
  const leaveDialog = (open) => (open ? openIds.add(LEAVE_DIALOG_ID) : openIds.delete(LEAVE_DIALOG_ID));
  return { page, log, dialogs, values, state, count, leaveDialog, destroy: () => destroyers.forEach((d) => d()) };
}

test('đối chứng: cảnh báo ⇒ hỏi, đồng ý ⇒ gửi lại KÈM cờ ⇒ thành công', async () => {
  const t = makePage({ reads: [() => read(server(1)), () => read(server(1))], writes: [needConfirm, () => saved(server(1, { addressRetentionDays: 90 }))] });
  const running = t.page.save();
  await tick();
  assert.equal(t.dialogs.length, 1);
  t.dialogs[0].close(true);
  await running;
  const puts = t.log.filter((x) => x[0] === 'put').map((x) => x[1].confirmAddressRetention);
  assert.deepEqual(puts, [false, true]);
  assert.deepEqual([t.count('success'), t.count('apply'), t.count('load'), t.page.saving], [1, 1, 0, false]);
});

test('rời trang trong lúc đọc lại: không PUT, không thông báo, không tải lại', async () => {
  let t;
  t = makePage({ reads: [() => { t.destroy(); return read(server(1)); }], writes: [() => saved(server(1))] });
  await t.page.save();
  assert.deepEqual(t.log, []);
  assert.equal(t.dialogs.length, 0);
});

test('rời trang trong lúc đọc lại mà bản đọc hỏng / khác khách sạn: cũng im lặng', async () => {
  for (const answer of [{ status: false, message: 'lỗi' }, read(server(2))]) {
    let t;
    t = makePage({ reads: [() => { t.destroy(); return answer; }] });
    await t.page.save();
    assert.deepEqual(t.log, []);
    assert.equal(discardAsked, 0);
  }
});

test('rời trang trong lúc PUT: không mở hộp xác nhận, không thông báo, không đổ bản ghi', async () => {
  for (const answer of [needConfirm(), saved(server(1)), { status: false, message: 'lỗi' }]) {
    let t;
    t = makePage({ reads: [() => read(server(1))], writes: [() => { t.destroy(); return answer; }] });
    await t.page.save();
    assert.deepEqual(t.log.map((x) => x[0]), ['put']);
    assert.equal(t.dialogs.length, 0);
  }
});

test('rời trang khi hộp xác nhận đang mở: hộp bị đóng (từ chối), không gửi lần hai', async () => {
  const t = makePage({ reads: [() => read(server(1)), () => read(server(1))], writes: [needConfirm, () => saved(server(1))] });
  const running = t.page.save();
  await tick();
  t.destroy();
  await tick();
  assert.deepEqual(t.dialogs[0].answers, [false]);
  await running;
  assert.equal(t.count('put'), 1);
});

test('hộp trả «đồng ý» khi trang đã huỷ: vẫn không gửi lần hai', async () => {
  const t = makePage({ reads: [() => read(server(1)), () => read(server(1))], writes: [needConfirm, () => saved(server(1))] });
  const running = t.page.save();
  await tick();
  t.page.destroyed = true;
  t.dialogs[0].close(true);
  await running;
  assert.deepEqual([t.count('put'), t.count('success')], [1, 0]);
});

test('đang hỏi «bỏ thay đổi?» (trang chưa huỷ): bản đọc lại về trước cũng KHÔNG PUT; chọn «ở lại» thì Lưu lại được', async () => {
  assert.ok(LEAVE_DIALOG_ID, 'không đọc được hằng của lõi');
  let t;
  t = makePage({ reads: [() => { t.leaveDialog(true); return read(server(1)); }, () => read(server(1))], writes: [() => saved(server(1))] });
  await t.page.save();
  assert.deepEqual(t.log, []);
  assert.equal(t.page.saving, false);

  t.leaveDialog(false);   // «ở lại»
  await t.page.save();
  assert.deepEqual([t.count('put'), t.count('success')], [1, 1]);
});

test('hộp «bỏ thay đổi?» mở giữa lượt đồng ý cảnh báo và lượt gửi lại: không PUT lần hai', async () => {
  let t;
  t = makePage({
    reads: [() => read(server(1)), () => { t.leaveDialog(true); return read(server(1)); }],
    writes: [needConfirm, () => saved(server(1))],
  });
  const running = t.page.save();
  await tick();
  t.dialogs[0].close(true);
  await running;
  assert.deepEqual([t.count('put'), t.count('success'), t.page.saving], [1, 0, false]);
});

test('lượt nạp mới huỷ lượt đang bay: bản cũ về muộn không đè, không tắt sớm vòng chờ, lỗi cũ không bật «tải lỗi»', () => {
  for (const lateOld of [(s) => s.next(read(server(1))), (s) => s.error(new Error('cũ'))]) {
    const t = makePage();
    delete t.page.load;   // dùng hàm `load` THẬT của component
    const first = new Subject();
    const second = new Subject();
    const flights = [first, second];
    t.page.service.getSetting = () => flights.shift();
    t.page.load();
    t.page.load();
    lateOld(first);
    assert.deepEqual([t.count('apply'), t.page.loading, t.page.loadFailed], [0, true, false]);
    second.next(read(server(2)));
    assert.deepEqual([t.log.filter((x) => x[0] === 'apply').map((x) => x[1]), t.page.loading, t.page.loadFailed], [[2], false, false]);
  }
  const reverse = makePage();
  delete reverse.page.load;
  const a = new Subject();
  const b = new Subject();
  const queue = [a, b];
  reverse.page.service.getSetting = () => queue.shift();
  reverse.page.load();
  reverse.page.load();
  b.next(read(server(2)));
  a.next(read(server(1)));
  assert.deepEqual([reverse.log.filter((x) => x[0] === 'apply').map((x) => x[1]), reverse.page.loading], [[2], false]);
});

test('khách sạn đổi trước khi gửi: không PUT, không gộp bản của khách sạn khác, báo rồi hỏi tải lại', async () => {
  const t = makePage({ reads: [() => read(server(2, { groupThreshold: 99 }))], writes: [() => saved(server(2))] });
  await t.page.save();
  assert.equal(t.count('put'), 0);
  assert.deepEqual(t.log, [['warn', 'hotelChanged']]);
  assert.equal(t.values.groupThreshold, 5, 'ô trên màn không nhận giá trị của khách sạn khác');
  assert.equal(t.page.dto.hotelId, 1);
  assert.equal(discardAsked, 1, 'đang sửa dở ⇒ hỏi trước khi tải lại');
  assert.deepEqual([t.page.saving, t.page.contextStale], [false, false]);
});

test('khách sạn đổi giữa lúc hỏi xác nhận: đồng ý cũng không gửi lần hai', async () => {
  const t = makePage({ reads: [() => read(server(1)), () => read(server(2))], writes: [needConfirm, () => saved(server(2))] });
  const running = t.page.save();
  await tick();
  t.dialogs[0].close(true);
  await running;
  assert.equal(t.count('put'), 1);
  assert.ok(t.log.some((x) => x[0] === 'warn' && x[1] === 'hotelChanged'));
});

test('đổi ngữ cảnh tài khoản: sạch ⇒ tải lại; sửa dở ⇒ hỏi, chỉ tải khi đồng ý bỏ; kiểu khác ⇒ không làm gì', () => {
  const clean = makePage({ dirty: false });
  clean.page.onContextChanged({ kind: 'category' });
  assert.deepEqual([clean.count('load'), discardAsked], [0, 0]);
  clean.page.onContextChanged({ kind: 'account' });
  assert.deepEqual([clean.count('load'), discardAsked], [1, 0]);

  const keep = makePage();
  keep.page.onContextChanged({ kind: 'account' });
  assert.deepEqual([keep.count('load'), discardAsked], [0, 1]);

  const drop = makePage();
  discardAnswer = () => of(true);
  drop.page.onContextChanged({ kind: 'account' });
  assert.deepEqual([drop.count('load'), discardAsked], [1, 1]);

  const gone = makePage();
  const answer = new Subject();
  discardAnswer = () => answer;
  gone.page.onContextChanged({ kind: 'account' });
  gone.destroy();
  answer.next(true);
  assert.equal(gone.count('load'), 0, 'trả lời khi trang đã huỷ thì không nạp');
});

test('đổi ngữ cảnh TRONG lúc đang Lưu: không chen vào giữa, tải lại đúng một lần sau khi Lưu xong; rời trang thì thôi', async () => {
  let t;
  let during = -1;
  t = makePage({
    dirty: false,
    reads: [() => read(server(1))],
    writes: [() => { t.page.onContextChanged({ kind: 'account' }); during = t.count('load'); return saved(server(1)); }],
  });
  await t.page.save();
  assert.deepEqual([during, t.count('load'), t.page.contextStale], [0, 1, false]);

  let left;
  left = makePage({
    dirty: false,
    reads: [() => read(server(1))],
    writes: [() => { left.page.onContextChanged({ kind: 'account' }); left.destroy(); return saved(server(1)); }],
  });
  await left.page.save();
  assert.equal(left.count('load'), 0);
});
