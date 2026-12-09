// =============================================================================
// declaration-setting-flow.test.mjs — CHẠY THẬT luồng Lưu / tải lại của trang «Hạn khai báo và thời hạn lưu» (MOD-07 · F-07-05) khi KHÁCH SẠN ĐỔI / RỜI TRANG giữa chừng
//   (A-145 — review toàn bộ danh mục 2026-12-03, lô 5; khuôn notification-setting-flow.test.mjs, lessons #25):
//   rời trang giữa chừng ⇒ dừng (không PUT, không thông báo); hộp «Bỏ thay đổi?» đang mở ⇒ không PUT; bản đọc lại thuộc khách sạn khác ⇒ không gộp, không PUT, báo + tải lại;
//   đổi ngữ cảnh CHỈ phản ứng khi đơn vị thật sự đổi (sạch ⇒ tải lại; sửa dở ⇒ hỏi; đang Lưu ⇒ tải đúng một lần sau Lưu); lượt nạp mới huỷ lượt đang bay; hộp hỏi là hộp CỦA LÕI.
//   Cách làm: lấy NGUYÊN VĂN thân các hàm `save`, `mergeLatest`, `onContextChanged`, `reload`, `loadSetting`, `watchDestroy`, `askDiscard` từ component, biên dịch bằng TypeScript thành một lớp trần,
//   cấp hàm thuần THẬT của util module + `sameHotel` THẬT của features/shared + rxjs thật; Angular / lõi được thay bằng đồ giả tối thiểu. Giới hạn: không dựng component thật, không có trình duyệt.
//   Đột biến thử trên BẢN SAO (không sửa mã thật): `DECLARATION_SETTING_FLOW_DIR` (thư mục module) ⇒ test PHẢI đỏ (lessons #3).
//   Chạy: `node --test scripts/tests/declaration-setting-flow.test.mjs`.
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import ts from 'typescript';
import { Subject, firstValueFrom, of } from 'rxjs';
import { APP, loadTs } from './_ts-loader.mjs';
import { readFileSync as readCore } from '../../../../../0.Core/src/Core/FE/tools/fe-overlay-fs.mjs';

const DIR = process.env.DECLARATION_SETTING_FLOW_DIR || join(APP, 'features', 'main', 'declaration-setting');
const METHODS = [
  /^ {2}async save\(\)[\s\S]*?\n {2}\}/m,
  /^ {2}private async mergeLatest\([\s\S]*?\n {2}\}/m,
  /^ {2}protected override onContextChanged\([\s\S]*?\n {2}\}/m,
  /^ {2}reload\(\): void \{[\s\S]*?\n {2}\}/m,
  /^ {2}loadSetting\(\): void \{[\s\S]*?\n {2}\}/m,
  /^ {2}private watchDestroy\(\)[\s\S]*?\n {2}\}/m,
  /^ {2}private askDiscard\(\)[\s\S]*?\n {2}\}/m,
];

/** Mã hộp «bỏ thay đổi?» — đọc HẰNG THẬT của lõi, không chép tay. */
const LEAVE_DIALOG_ID = /export const UNSAVED_CHANGES_DIALOG_ID = '([^']+)'/.exec(
  readCore(join(APP, 'platform', 'ui', 'dialogs', 'unsaved-changes', 'unsaved-changes.guard.ts'), 'utf8'))?.[1];

let util;
let Page;
let discardAnswer = () => of(false);
const discardCalls = [];
const cleanups = [];

before(async () => {
  const u = await loadTs(join(DIR, 'declaration-setting.util.ts'));
  const shared = await loadTs(join(APP, 'features', 'shared', 'catalog-edit-stamp.util.ts'));
  cleanups.push(u.cleanup, shared.cleanup);
  util = u.mod;
  const source = readFileSync(join(DIR, 'declaration-setting.component.ts'), 'utf8').replace(/\r\n/g, '\n');
  const bodies = METHODS.map((pattern) => {
    const found = pattern.exec(source)?.[0];
    assert.ok(found, `không lấy được hàm ${pattern}`);
    return found;
  });
  const js = ts.transpileModule(`class Harness {\n${bodies.join('\n\n')}\n}`, { compilerOptions: { target: ts.ScriptTarget.ES2022, module: ts.ModuleKind.ESNext } }).outputText;
  const deps = {
    ...util, sameHotel: shared.mod.sameHotel, firstValueFrom,
    placeServerFieldError: () => false,
    UNSAVED_CHANGES_DIALOG_ID: LEAVE_DIALOG_ID,
    takeUntilDestroyed: () => (source) => source,
    confirmDiscard: (dialog, translate, options) => { discardCalls.push(options); return discardAnswer(); },
  };
  Page = new Function(...Object.keys(deps), `${js}\nreturn Harness;`)(...Object.values(deps));
});

after(() => cleanups.forEach((c) => c?.()));

const server = (hotelId, patch = {}) => ({
  hotelId, hotelName: `KS ${hotelId}`, isDefault: false, updatedDate: '2026-12-01T08:00:00',
  domesticCutoffTime: '23:00', domesticNextDayDeadlineTime: '08:00', foreignDeadlineHours: 12,
  exportFileRetentionHours: 4, recordRetentionYears: 10, noIdAgeThreshold: 12, formatCode: null, ...patch,
});
const read = (dto) => ({ status: true, data: dto });
const saved = (dto) => ({ status: true, data: { resultCode: 'OK', isDuplicate: false, item: dto } });
const tick = () => new Promise((resolve) => setImmediate(resolve));

/** Trang đang hiện khách sạn 1 (đơn vị 11), người dùng vừa đổi «hạn khách nước ngoài» thành 24. `reads` / `writes`: mỗi phần tử là hàm trả phản hồi (được làm việc phụ trước khi trả). */
function makePage({ reads = [], writes = [], dirty = true } = {}) {
  const page = new Page();
  const log = [];
  const destroyers = [];
  const shown = server(1);
  const values = { ...util.formValuesOf(shown), foreignDeadlineHours: 24 };
  const state = { dirty };
  const openIds = new Set();
  Object.assign(page, {
    destroyed: false, contextStale: false, saving: false, canEdit: true, loading: false, settingFailed: false, loadRequest: null,
    dto: shown, saved: util.formValuesOf(shown), loadedDepartment: 11,
    roleContext: { currentDepartment: 11 },
    intent: { next: () => 'rid-1', finish: () => log.push(['finish']) },
    destroyRef: { onDestroy: (callback) => destroyers.push(callback) },
    form: {
      valid: true, getRawValue: () => ({ ...values }), patchValue: (v) => Object.assign(values, v), markAllAsTouched() {},
      get: () => ({ updateValueAndValidity() {} }),
    },
    service: {
      getSetting: () => of(reads.shift()()),
      saveSetting: (payload) => { log.push(['put', payload]); return of(writes.shift()()); },
    },
    responseAdapter: { mutation: (r) => ({ ok: r.status, message: r.message, field: r.field }), payload: (r) => r.data },
    gSnack: { success: () => log.push(['success']), warn: (m) => log.push(['warn', m.title]) },
    dialog: { getDialogById: (id) => (openIds.has(id) ? { id } : undefined) },
    translate: { instant: (k) => k },
    t: (key) => key,
    apply: (dto) => log.push(['apply', dto.hotelId]),
    reloadAll: () => log.push(['load']),
  });
  Object.defineProperty(page, 'canSaveNow', { get: () => !page.saving });
  Object.defineProperty(page, 'hasUnsaved', { get: () => state.dirty });
  page.watchDestroy();
  discardCalls.length = 0;
  discardAnswer = () => of(false);
  const count = (kind) => log.filter((x) => x[0] === kind).length;
  /** Guard rời trang (route `canLeave`) mở / đóng hộp «bỏ thay đổi?» của lõi. */
  const leaveDialog = (open) => (open ? openIds.add(LEAVE_DIALOG_ID) : openIds.delete(LEAVE_DIALOG_ID));
  return { page, log, values, state, count, leaveDialog, destroy: () => destroyers.forEach((d) => d()) };
}

test('đối chứng: cùng khách sạn ⇒ đọc lại, gửi MỘT lần, thành công, nạp lại', async () => {
  const t = makePage({ reads: [() => read(server(1))], writes: [() => saved(server(1, { foreignDeadlineHours: 24 }))] });
  t.page.loadSetting = () => t.log.push(['loadSetting']);
  await t.page.save();
  assert.deepEqual(t.log.map((x) => x[0]), ['put', 'finish', 'success', 'apply', 'loadSetting']);
  assert.equal(t.log[0][1].foreignDeadlineHours, 24);
  assert.equal(t.page.saving, false);
});

test('rời trang trong lúc đọc lại (kể cả bản đọc hỏng / khác khách sạn): không PUT, không thông báo, không tải lại', async () => {
  for (const answer of [read(server(1)), { status: false, message: 'lỗi' }, read(server(2))]) {
    let t;
    t = makePage({ reads: [() => { t.destroy(); return answer; }], writes: [() => saved(server(1))] });
    await t.page.save();
    assert.deepEqual(t.log, []);
    assert.equal(discardCalls.length, 0);
  }
});

test('rời trang trong lúc PUT: không thông báo, không đổ bản ghi, không khép ý định', async () => {
  for (const answer of [saved(server(1)), { status: false, message: 'lỗi' }]) {
    let t;
    t = makePage({ reads: [() => read(server(1))], writes: [() => { t.destroy(); return answer; }] });
    t.page.loadSetting = () => t.log.push(['loadSetting']);
    await t.page.save();
    assert.deepEqual(t.log.map((x) => x[0]), ['put']);
  }
});

test('đang hỏi «Bỏ thay đổi?» (trang chưa huỷ): bản đọc lại về trước cũng KHÔNG PUT; chọn «ở lại» thì Lưu lại được', async () => {
  assert.ok(LEAVE_DIALOG_ID, 'không đọc được hằng của lõi');
  let t;
  t = makePage({ reads: [() => { t.leaveDialog(true); return read(server(1)); }, () => read(server(1))], writes: [() => saved(server(1))] });
  t.page.loadSetting = () => t.log.push(['loadSetting']);
  await t.page.save();
  assert.deepEqual(t.log, []);
  assert.equal(t.page.saving, false);

  t.leaveDialog(false);   // «ở lại»
  await t.page.save();
  assert.deepEqual([t.count('put'), t.count('success')], [1, 1]);
});

test('khách sạn đổi trước khi gửi (bản đọc lại hotelId khác): không PUT, không gộp bản của khách sạn khác, báo rồi hỏi tải lại', async () => {
  const t = makePage({ reads: [() => read(server(2, { recordRetentionYears: 99 }))], writes: [() => saved(server(2))] });
  await t.page.save();
  assert.equal(t.count('put'), 0);
  assert.deepEqual(t.log, [['warn', 'hotelChanged']]);
  assert.equal(t.values.recordRetentionYears, 10, 'ô trên màn không nhận giá trị của khách sạn khác');
  assert.equal(t.page.dto.hotelId, 1);
  assert.equal(discardCalls.length, 1, 'đang sửa dở ⇒ hỏi trước khi tải lại');
  assert.deepEqual([t.page.saving, t.page.contextStale], [false, false]);
});

test('bản đang hiện thiếu hotelId (máy chủ cũ): thà dừng còn hơn ghi sang khách sạn khác', async () => {
  const t = makePage({ reads: [() => read(server(1))], writes: [() => saved(server(1))] });
  t.page.dto = { ...t.page.dto, hotelId: undefined };
  await t.page.save();
  assert.equal(t.count('put'), 0);
});

test('đổi ngữ cảnh: sự kiện khác / làm mới CÙNG đơn vị ⇒ không làm gì; đơn vị khác sạch ⇒ tải lại; sửa dở ⇒ hỏi, chỉ tải khi đồng ý bỏ; trả lời sau khi rời trang ⇒ không nạp', () => {
  const same = makePage({ dirty: false });
  same.page.onContextChanged({ kind: 'catalog' });
  same.page.onContextChanged({ kind: 'account' });
  assert.deepEqual([same.count('load'), discardCalls.length], [0, 0]);

  const clean = makePage({ dirty: false });
  clean.page.roleContext.currentDepartment = 12;
  clean.page.onContextChanged({ kind: 'account' });
  assert.deepEqual([clean.count('load'), discardCalls.length], [1, 0]);
  clean.page.onContextChanged({ kind: 'account' });   // cùng đơn vị MỚI ⇒ không tải lần hai
  assert.equal(clean.count('load'), 1);

  const keep = makePage();
  keep.page.roleContext.currentDepartment = 12;
  keep.page.onContextChanged({ kind: 'account' });
  assert.deepEqual([keep.count('load'), discardCalls.length], [0, 1]);

  const drop = makePage();
  discardAnswer = () => of(true);
  drop.page.roleContext.currentDepartment = 12;
  drop.page.onContextChanged({ kind: 'account' });
  assert.deepEqual([drop.count('load'), discardCalls.length], [1, 1]);

  const gone = makePage();
  const answer = new Subject();
  discardAnswer = () => answer;
  gone.page.roleContext.currentDepartment = 12;
  gone.page.onContextChanged({ kind: 'account' });
  gone.destroy();
  answer.next(true);
  assert.equal(gone.count('load'), 0, 'trả lời khi trang đã huỷ thì không nạp');
});

test('đổi khách sạn TRONG lúc đang Lưu: không chen vào giữa, tải lại đúng một lần sau khi Lưu xong; rời trang thì thôi', async () => {
  let t;
  let during = -1;
  t = makePage({
    dirty: false,
    reads: [() => read(server(1))],
    writes: [() => { t.page.roleContext.currentDepartment = 12; t.page.onContextChanged({ kind: 'account' }); during = t.count('load'); return saved(server(1)); }],
  });
  t.page.loadSetting = () => t.log.push(['loadSetting']);
  await t.page.save();
  assert.deepEqual([during, t.count('load'), t.page.contextStale], [0, 1, false]);

  let left;
  left = makePage({
    dirty: false,
    reads: [() => read(server(1))],
    writes: [() => { left.page.roleContext.currentDepartment = 12; left.page.onContextChanged({ kind: 'account' }); left.destroy(); return saved(server(1)); }],
  });
  await left.page.save();
  assert.equal(left.count('load'), 0);
});

test('lượt nạp mới huỷ lượt đang bay: bản cũ (khách sạn cũ) về muộn không đè bản mới', () => {
  const t = makePage();
  const first = new Subject();
  const second = new Subject();
  const flights = [first, second];
  t.page.service.getSetting = () => flights.shift();
  t.page.loadSetting();
  t.page.loadSetting();
  first.next(read(server(1)));
  assert.equal(t.count('apply'), 0);
  second.next(read(server(2)));
  assert.deepEqual(t.log.filter((x) => x[0] === 'apply').map((x) => x[1]), [2]);
});

test('hộp hỏi «Bỏ thay đổi?» là hộp CỦA LÕI (confirmDiscard — mang UNSAVED_CHANGES_DIALOG_ID) với chữ của trang', async () => {
  const t = makePage();
  discardAnswer = () => of(true);
  assert.equal(await firstValueFrom(t.page.askDiscard()), true);
  assert.deepEqual(discardCalls, [{ title: 'discardTitle', message: 'discardMessage', okLabel: 'discardOk' }]);
  await tick();
});
