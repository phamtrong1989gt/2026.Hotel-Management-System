// =============================================================================
// catalog-deactivate-behavior.test.mjs — HÀNH VI «Ngừng sử dụng» của Đối tác và Nhóm đối tác khi còn đơn ĐANG MỞ (A-241; R-03-02-38, R-03-01-24).
//   Chạy ĐÚNG hàm thật của lớp màn (`bulkDeactivate`, `savePartner`, `submitEdit`, `sameTurn`) và ĐÚNG luồng «đếm rồi xác nhận» của lõi (count-confirm.ts); giả: máy chủ, hộp hỏi, lớp nền.
//   Khẳng định: còn đơn mở ⇒ hộp nêu số; Đồng ý ⇒ ghi một lần; Huỷ / máy chủ từ chối đếm / máy chủ cũ thiếu `openCount` / đổi khách sạn lúc hộp mở ⇒ KHÔNG ghi; hết đơn mở ⇒ hộp Sửa ghi thẳng, hàng loạt vẫn hỏi một câu thường.
//   Giới hạn nói thẳng: đối tượng dựng bằng Object.create (không qua constructor Angular), không DOM. Đột biến trên BẢN SAO: đặt `CATALOG_DEACTIVATE_MAIN` trỏ tới bản sao `features/main` (nằm cạnh bản sao `features/shared`).
// =============================================================================

import test, { after } from 'node:test';
import assert from 'node:assert/strict';
import { cpSync, mkdtempSync, readFileSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join, resolve } from 'node:path';
import { createRequire } from 'node:module';
import { APP, ROOT, loadTs } from './_ts-loader.mjs';

const MAIN = process.env.CATALOG_DEACTIVATE_MAIN || join(APP, 'features', 'main');
const rx = createRequire(join(ROOT, 'package.json'))('rxjs');
const core = await loadTs(resolve(ROOT, '..', '..', '..', '0.Core', 'src', 'Core', 'FE', 'platform', 'ui', 'dialogs', 'count-confirm', 'count-confirm.ts'));
const w = { core: core.mod };
globalThis.__catalogDeactivateWorld = w;

const TMP = mkdtempSync(join(tmpdir(), 'catalog-deactivate-'));
cpSync(join(MAIN, '..', 'shared'), join(TMP, 'shared'), { recursive: true });
for (const dir of ['partner', 'partner-group']) cpSync(join(MAIN, dir), join(TMP, 'main', dir), { recursive: true });

const RXJS = `import { createRequire } from 'node:module'; const rx = createRequire(${JSON.stringify(join(ROOT, 'package.json'))})('rxjs');
  export const { firstValueFrom, map, of, tap, takeWhile, EMPTY, Observable, Subscription } = rx;`;
const FACTORY = `const w = (globalThis as any).__catalogDeactivateWorld;
  export const createCountConfirm = () => ({ inDialog: (o: any) => w.core.countThenConfirm({ ...o, mode: 'dialog' }, w.deps) });
  export const createGuardedBulkConfirm = () => ({ run: async ({ proceed, ...bulk }: any) => { const r = await w.core.countThenConfirmBulk(bulk, w.deps); if (r === 'proceed') await proceed((s: any) => s); return r; } });`;

/** Nạp một lớp màn: bỏ decorator tham số; mọi import ngoài (và service / component con) thành bản giả rỗng đúng tên; util, model, tệp dùng chung là bản THẬT. */
async function load(dir, file, cls) {
  const path = join(TMP, 'main', dir, ...file.split('/'));
  const src = readFileSync(path, 'utf8').replace(/@Inject\(MAT_DIALOG_DATA\)\s*/g, '');
  writeFileSync(path, src);
  const stubs = { rxjs: RXJS, '@ui/dialogs/count-confirm/count-confirm.factory': FACTORY };
  for (const m of src.matchAll(/^import (type )?\{([\s\S]*?)\} from '([^']+)';/gm)) {
    const [, typeOnly, names, spec] = m;
    if (typeOnly || stubs[spec] || (spec.startsWith('.') && !/service|component/.test(spec))) continue;
    stubs[spec] = names.split(',').map((x) => x.replace(/^\s*type\s+/, '').trim()).filter(Boolean)
      .map((n) => (n === 'Component' ? 'export const Component = () => (t: any) => t;' : n === 'ChangeDetectionStrategy' ? 'export const ChangeDetectionStrategy = {} as any;' : /^[A-Z]/.test(n) ? `export class ${n} {}` : `export const ${n} = (..._a: any[]) => ({}) as any;`)).join('\n');
  }
  const loaded = await loadTs(path, { stubs });
  return { loaded, cls: loaded.mod[cls] };
}

const MODULES = [
  { dir: 'partner', list: await load('partner', 'partner.component.ts', 'PartnerComponent'), edit: await load('partner', 'edit/partner-edit.component.ts', 'PartnerEditComponent') },
  { dir: 'partner-group', list: await load('partner-group', 'partner-group.component.ts', 'PartnerGroupComponent'), edit: await load('partner-group', 'edit/partner-group-edit.component.ts', 'PartnerGroupEditComponent') },
];
after(() => { for (const m of MODULES) { m.list.loaded.cleanup(); m.edit.loaded.cleanup(); } core.cleanup(); rmSync(TMP, { recursive: true, force: true }); });

const adapter = { mutation: (r) => ({ ok: r?.status === true, message: r?.message ?? '', field: r?.field ?? null }), payload: (r) => r?.data };
const translate = { instant: (k, p) => (p ? `${k}|${JSON.stringify(p)}` : k) };

/** Đặt lại thế giới: `answer` = câu trả lời của hộp hỏi (hàm được gọi lúc hộp đang mở). */
function reset(answer) {
  w.asked = []; w.toasts = []; w.writes = [];
  w.deps = {
    adapter, translate, surfaced: { has: () => false, wasSurfaced: () => false, consume: () => false }, notify: { warn: (x) => w.toasts.push(x.title), error: (x) => w.toasts.push(x.title) },
    first: (s) => rx.firstValueFrom(s, { defaultValue: undefined }),
    confirm: async (data) => { w.asked.push(data); return answer(); },
  };
}
const rows = (openCount) => rx.of({ status: true, data: [{ id: 5, code: 'A', name: 'Đại lý A', tableName: 'Reservation', count: 9, openCount }] });
const noOpenField = () => rx.of({ status: true, data: [{ id: 5, code: 'A', name: 'Đại lý A', tableName: 'Reservation', count: 9 }] });

/** Màn danh sách đang chọn 2 dòng, máy chủ đếm trả `count`. */
function listPage(m, count) {
  const c = Object.create(m.list.cls.prototype);
  let stamp = 'KS1';
  Object.assign(c, {
    translate, hotelTurn: 1, gridLoaded: true, checkingRoleHotel: false, gSnack: { warn: (x) => w.toasts.push(x.title) },
    service: { countReferencesBatch: () => count, batchDeactivate: (ids) => { w.writes.push(ids); return rx.of({ status: true }); } },
    selectedIds: () => [5, 6], runBulk: (_l, ids, call) => call(ids).subscribe(),
    writeStamp: () => stamp, refuseWrite: (opened) => { if (opened === stamp) return false; w.toasts.push('base.workplaceChanged'); return true; },
    deactivateGuard: { run: async ({ proceed, ...bulk }) => { const r = await w.core.countThenConfirmBulk(bulk, w.deps); if (r === 'proceed') await proceed((s) => s); return r; } },
  });
  return { c, changeHotel: () => { stamp = 'KS2'; c.hotelTurn++; } };
}

/** Hộp Sửa của bản ghi 5 (đang Sử dụng), người dùng tắt công tắc Trạng thái; `dto` ghi đè bản ghi đang mở. */
function editDialog(m, count, dto = {}, form = {}) {
  const c = Object.create(m.edit.cls.prototype);
  const value = { id: 5, code: 'A', name: 'Đại lý A', partnerGroupId: 1, taxCode: '', phone: '', email: '', address: '', isOta: false, status: false, ...form };
  Object.assign(c, {
    translate, responseAdapter: adapter, hotelChanged: false, form: { valid: true, getRawValue: () => value },
    data: { dto: { id: 5, code: 'A', name: 'Đại lý A', status: true, updatedDate: '2026-12-28T01:02:03', ...dto } },
    errorResult: (message) => ({ status: false, message }), reloadAfterStale: (r) => r, initFormWithDto: () => {}, askDuplicate: async () => 'back', close: () => {},
    service: { countReferences: () => count, edit: (p) => { w.writes.push(p); return rx.of({ status: true }); }, findDuplicates: () => rx.of({ status: true, data: [] }) },
    refConfirm: { inDialog: (o) => w.core.countThenConfirm({ ...o, mode: 'dialog' }, w.deps) },
  });
  Object.defineProperty(c, 'recordId', { value: 5 });
  const save = () => (m.dir === 'partner' ? c.savePartner(true) : c.submitEdit(value));
  return { c, save };
}

for (const m of MODULES) {
  test(`${m.dir} — hàng loạt: còn đơn mở ⇒ MỘT hộp nêu câu thường + tổng + từng dòng theo số ĐANG MỞ; Đồng ý ⇒ ghi một lần cho mọi dòng chọn`, async () => {
    reset(() => true);
    await listPage(m, rows(2)).c.bulkDeactivate();
    assert.equal(w.asked.length, 1);
    const text = JSON.stringify(w.asked[0]);
    assert.ok(text.includes(`${m.dir}.bulkDeactivateConfirm`), text);
    assert.ok(text.includes(`${m.dir}.confirm.deactivateBulk.summary|{\\\\\"n\\\\\":2}`) || text.includes(`${m.dir}.confirm.deactivateBulk.summary|{\\"n\\":2`), text);
    assert.ok(!/:9/.test(text), 'không được nêu tổng mọi đơn');
    assert.deepEqual(w.writes, [[5, 6]]);
  });

  test(`${m.dir} — hàng loạt: hết đơn mở ⇒ vẫn hỏi MỘT câu thường, không nêu số đơn; Huỷ ⇒ không ghi`, async () => {
    reset(() => false);
    await listPage(m, rows(0)).c.bulkDeactivate();
    assert.equal(w.asked.length, 1);
    assert.ok(!JSON.stringify(w.asked[0]).includes('confirm.deactivateBulk.line'));
    assert.deepEqual(w.writes, []);
  });

  test(`${m.dir} — hàng loạt: máy chủ từ chối đếm / máy chủ cũ thiếu openCount ⇒ báo, không hỏi, không ghi`, async () => {
    for (const count of [rx.of({ status: false, message: 'Không có quyền' }), noOpenField()]) {
      reset(() => true);
      await listPage(m, count).c.bulkDeactivate();
      assert.deepEqual([w.asked.length, w.writes.length, w.toasts.length], [0, 0, 1]);
    }
  });

  test(`${m.dir} — hàng loạt: khách sạn đổi lúc hộp đang mở rồi bấm Đồng ý ⇒ BÁO và không ghi`, async () => {
    let page;
    reset(() => { page.changeHotel(); return true; });
    page = listPage(m, rows(2));
    await page.c.bulkDeactivate();
    assert.deepEqual(w.writes, []);
    assert.equal(w.toasts.length, 1);
  });

  test(`${m.dir} — hộp Sửa: tắt Trạng thái khi còn đơn mở ⇒ hỏi, nêu tên + số đang mở; Đồng ý ⇒ ghi một lần; Huỷ ⇒ null, không ghi`, async () => {
    reset(() => true);
    assert.equal((await editDialog(m, rows(2)).save()).status, true);
    const text = JSON.stringify(w.asked);
    assert.ok(w.asked.length === 1 && text.includes('Đại lý A') && /confirm\.deactivate\.line\|\{\\+"n\\+":2\}/.test(text), text);
    assert.equal(w.writes.length, 1);

    reset(() => false);
    assert.equal(await editDialog(m, rows(2)).save(), null);
    assert.deepEqual([w.asked.length, w.writes.length], [1, 0]);
  });

  test(`${m.dir} — hộp Sửa: hết đơn mở / bản ghi đã Ngừng từ trước / không tắt Trạng thái ⇒ ghi thẳng, không hỏi`, async () => {
    for (const [count, dto, form] of [[rows(0), {}, {}], [rows(2), { status: false }, {}], [rows(2), {}, { status: true }]]) {
      reset(() => { throw new Error('không được mở hộp hỏi'); });
      assert.equal((await editDialog(m, count, dto, form).save()).status, true);
      assert.equal(w.writes.length, 1);
    }
  });

  test(`${m.dir} — hộp Sửa: không đếm được ⇒ trả lỗi, không ghi; khách sạn đổi lúc hộp hỏi đang mở ⇒ trả câu hotelChanged, không ghi`, async () => {
    for (const count of [rx.of({ status: false, message: 'Không có quyền' }), noOpenField()]) {
      reset(() => true);
      const res = await editDialog(m, count).save();
      assert.equal(res.status, false);
      assert.ok(res.message);
      assert.deepEqual(w.writes, []);
    }
    let dialog;
    reset(() => { dialog.c.hotelChanged = true; return true; });
    dialog = editDialog(m, rows(2));
    assert.deepEqual(await dialog.save(), { status: false, message: `${m.dir}.hotelChanged` });
    assert.deepEqual(w.writes, []);
  });
}
