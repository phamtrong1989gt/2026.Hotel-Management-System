// =============================================================================
// payment-method-cc-an-edit-stamp.test.mjs — HÀNH VI khoá lạc quan của hộp Sửa (A-140 C2) ở ba danh mục nhóm 2: Ghi chú nâng cao · Loại khiếu nại · Hình thức thanh toán.
// Chạy ĐÚNG lớp hộp Sửa của từng module (bản sao tạm chỉ bỏ decorator THAM SỐ `@Inject(MAT_DIALOG_DATA)` — bộ nạp dùng decorator chuẩn TS 5, không nhận decorator tham số) với lớp nền / service GIẢ,
// và ĐÚNG hàm thật của `features/shared/catalog-edit-stamp.util.ts` + model (+ payload util của Ghi chú nâng cao). Khẳng định:
//   (1) lệnh Sửa mang `expectedUpdatedDate` = `updatedDate ?? createdDate` NGUYÊN CHUỖI của `data.dto` ĐỌC Ở LÚC GỬI — sau «Lưu» giữ hộp (footer thay `data.dto` bằng bản vừa lưu) lần sau gửi mốc MỚI;
//   (2) máy chủ trả ERR-STATE (`field = ExpectedUpdatedDate`) ⇒ hộp NẠP LẠI bản ghi (ngOnInit → initFormWithDto) và trả nguyên phong bì cho footer; lỗi theo ô khác ⇒ KHÔNG nạp lại.
// Giới hạn: không dựng Angular / footer thật (luật «chỉ thay dto khi payload có id» của dialog-save-flow đối chiếu bằng mã nguồn lõi ở ca cuối). Đột biến: đặt `CATALOG_G2_MAIN` trỏ tới bản sao thư mục features/main.
// =============================================================================

import test, { after } from 'node:test';
import assert from 'node:assert/strict';
import { mkdtempSync, readFileSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { APP, ROOT, loadTs } from './_ts-loader.mjs';

const MAIN = process.env.CATALOG_G2_MAIN || join(APP, 'features', 'main');
const SHARED = join(APP, 'features', 'shared');
const CORE_UI = join(ROOT, JSON.parse(readFileSync(join(ROOT, 'fe-app.json'), 'utf8')).kit, 'platform', 'ui');
const TMP = mkdtempSync(join(tmpdir(), 'catalog-g2-'));

const world = {};
globalThis.__catalogG2World = world;

const rxFromApp = `import { createRequire } from 'node:module';
  const rx = createRequire(${JSON.stringify(join(ROOT, 'package.json'))})('rxjs');
  export const firstValueFrom = rx.firstValueFrom; export const tap = rx.tap;`;

const commonStubs = {
  '@angular/core': 'export const Component = () => (target: any) => target; export const Inject = () => () => {}; export class Injector {} export const ChangeDetectionStrategy = { Eager: 0 };',
  '@angular/material/dialog': 'export class MatDialogRef {} export const MAT_DIALOG_DATA = "MAT_DIALOG_DATA";',
  '@angular/forms': 'export const Validators = { required: () => null, maxLength: () => () => null };',
  rxjs: rxFromApp,
  '@core/utils/field-validators.util': 'export const notBlank = () => null; export const patternWithMessage = () => () => null;',
  '@ui/shared.module': 'export class SharedModule {}',
  '@ui/base/base-dialog-module.component': `
    export class BaseDialogModuleComponent {
      [k: string]: any;
      constructor(_injector: unknown, _service: unknown, _ref: unknown) {
        const w = (globalThis as any).__catalogG2World;
        this.service = w.service; this.translate = { instant: (k: string) => k }; this.reloads = 0; this.roleContext = w.roleContext; this.gSnack = { warn: (c: any) => w.toasts.push(c.title) };
        this.responseAdapter = { mutation: (r: any) => ({ ok: r?.status === true, field: r?.field ?? null, message: r?.message }) };
        this.fb = { group: (_cfg: unknown) => ({ valid: true, getRawValue: () => ({ ...w.formValue }), get: (k: string) => ({ value: w.formValue[k], disable() {}, enable() {} }) }) };   // disable() cho ngOnInit khoá ô Mã khi Sửa (dev 2026-12-09)
      }
      initFormWithDto(..._a: unknown[]) { this.reloads++; }
      errorResult(message: string) { return { status: false, message }; }
    }`,
  '@ui/dialogs/count-confirm/count-confirm': 'export const readCountResponse = () => ({ ok: false });',   // câu chặn xoá nêu loại bản ghi (S10 2026-12-24) — hộp này không kiểm phần đó
  '@ui/dialogs/count-confirm/count-confirm.factory': 'export const createCountConfirm = () => ({ inDialog: (o: unknown) => (globalThis as any).__catalogG2World.inDialog(o), deleteGate: async () => ({ ok: true }) });',
};

/** Bản sao tạm của hộp Sửa (bỏ decorator tham số) + stub cho mọi import tương đối bằng NGUYÊN VĂN tệp thật (model, payload util, tiện ích dùng chung) — service là bản giả. */
async function loadEdit(dir, file, service, extraRelative = []) {
  const src = readFileSync(join(MAIN, dir, 'edit', file), 'utf8').replace(/@Inject\(MAT_DIALOG_DATA\)\s*/g, '');
  const copy = join(TMP, file);
  writeFileSync(copy, src);
  const stubs = {
    ...commonStubs,
    [`../${dir}.model`]: readFileSync(join(MAIN, dir, `${dir}.model.ts`), 'utf8'),
    [`../${dir}.service`]: `export class ${service} {}`,
    '../../../shared/catalog-edit-stamp.util': readFileSync(join(SHARED, 'catalog-edit-stamp.util.ts'), 'utf8'),
    '../../../shared/open-usage.util': readFileSync(join(SHARED, 'open-usage.util.ts'), 'utf8'),
  };
  for (const rel of extraRelative) stubs[`../${rel}`] = readFileSync(join(MAIN, dir, `${rel}.ts`), 'utf8');
  return loadTs(copy, { stubs });
}

const modules = [
  { name: 'advanced-note', cls: 'AdvancedNoteEditComponent', loaded: await loadEdit('advanced-note', 'advanced-note-edit.component.ts', 'AdvancedNoteService', ['advanced-note-payload.util']),
    form: { id: 5, code: 'GN01', name: 'Phòng hướng biển', type: '', status: true } },
  { name: 'complaint-category', cls: 'ComplaintCategoryEditComponent', loaded: await loadEdit('complaint-category', 'complaint-category-edit.component.ts', 'ComplaintCategoryService'),
    form: { id: 5, code: 'PHONG', name: 'Phòng', status: true } },
  { name: 'payment-method', cls: 'PaymentMethodEditComponent', loaded: await loadEdit('payment-method', 'payment-method-edit.component.ts', 'PaymentMethodService'),
    form: { id: 5, code: 'TIEN_MAT', name: 'Tiền mặt', status: true } },
];
after(() => { for (const m of modules) m.loaded.cleanup(); rmSync(TMP, { recursive: true, force: true }); });

/** Dựng một hộp Sửa: dto lúc mở có mốc `updatedDate` (hoặc chỉ `createdDate`); service ghi lại thân lệnh Sửa và trả `reply`. */
function dialog(m, dto, reply) {
  const edits = [];
  const deletes = [];
  const creates = [];
  world.toasts = [];
  world.roleContext = { currentDepartment: 11 };
  world.inDialog = async () => ({ outcome: 'proceed' });
  world.formValue = m.form;
  world.service = { edit: (body) => { edits.push(body); return { subscribe: (o) => { o.next(world.reply); o.complete?.(); return { unsubscribe() {} }; } }; }, create: (body) => { creates.push(body); return { subscribe: (o) => { o.next({ status: true, data: { id: 9 } }); o.complete?.(); return { unsubscribe() {} }; } }; }, delete: (id) => { deletes.push(id); return { subscribe: (o) => { o.next({ status: true }); return { unsubscribe() {} }; } }; } };
  world.reply = reply;
  const view = new m.loaded.mod[m.cls]({}, { command: { id: 5 }, dto }, {});
  return { view, edits, deletes, creates };
}

const OPENED = '2026-12-01T10:00:00.1234567+07:00';
const SAVED = '2026-12-01T10:05:00.7654321+07:00';

for (const m of modules) {
  test(`${m.name}: Sửa gửi mốc NGUYÊN CHUỖI của data.dto ở LÚC GỬI — «Lưu» giữ hộp rồi lưu tiếp mang mốc MỚI; bản chưa sửa lần nào dùng createdDate`, async () => {
    const ok = { status: true, data: { id: 5, status: true, updatedDate: SAVED, createdDate: '2026-01-01T00:00:00' } };
    const { view, edits } = dialog(m, { id: 5, status: true, updatedDate: OPENED, createdDate: '2026-01-01T00:00:00' }, ok);
    assert.equal(await view.saveApi(true), ok);
    assert.equal(edits[0].expectedUpdatedDate, OPENED);
    view.data.dto = ok.data;   // điều footer (dialog-save-flow) làm sau khi lưu thành công với payload có id
    await view.saveApi(true);
    assert.equal(edits[1].expectedUpdatedDate, SAVED, 'lần lưu sau phải mang mốc của bản vừa lưu');
    assert.equal(view.reloads, 0);

    const fresh = dialog(m, { id: 5, status: true, updatedDate: null, createdDate: '2026-01-01T00:00:00.5' }, ok);
    await fresh.view.saveApi(true);
    assert.equal(fresh.edits[0].expectedUpdatedDate, '2026-01-01T00:00:00.5');
  });

  test(`${m.name}: ERR-STATE (field ExpectedUpdatedDate) ⇒ nạp lại bản ghi + trả nguyên phong bì; lỗi theo ô khác ⇒ không nạp lại`, async () => {
    const stale = { status: false, field: 'ExpectedUpdatedDate', message: 'Dữ liệu đã được người khác thay đổi — hãy tải lại rồi làm lại' };
    const a = dialog(m, { id: 5, status: true, updatedDate: OPENED }, stale);
    assert.equal(await a.view.saveApi(true), stale, 'footer nhận nguyên phong bì để toast câu của máy chủ, giữ hộp');
    assert.equal(a.view.reloads, 1, 'nạp lại đúng một lần (GetById qua ngOnInit)');

    const dup = { status: false, field: 'Code', message: 'Mã đã tồn tại' };
    const b = dialog(m, { id: 5, status: true, updatedDate: OPENED }, dup);
    await b.view.saveApi(true);
    assert.equal(b.view.reloads, 0);
  });
}

test('Giả định khớp lõi thật: dialog-save-flow chỉ thay data.dto khi lưu THÀNH CÔNG và payload là bản ghi có id (không phải «Lưu và thêm mới»)', () => {
  const flow = readFileSync(join(CORE_UI, 'dialogs', 'dialog-save-flow', 'dialog-save-flow.ts'), 'utf8').replace(/\r/g, '');
  assert.match(flow, /if \(m\.ok && host\.data && !saveAndNew\) \{\n\s*const p = this\.deps\.adapter\.payload\(res\) as any;\n\s*if \(p && typeof p === 'object' && p\.id != null\) host\.data\.dto = p;/);
});

for (const m of modules) {
  test(`${m.name}: đổi khách sạn khi hộp đang mở ⇒ Lưu / Xoá / kiểm-trước-khi-xoá KHÔNG gửi gì, báo câu «khách sạn đã đổi»; làm mới cùng đơn vị ⇒ vẫn lưu được (review A-140 nhóm 2 mục 1 / 2)`, async () => {
    const dto = { id: 5, status: true, updatedDate: OPENED };
    const same = dialog(m, dto, { status: true, data: { id: 5 } });
    same.view.onContextChanged({ kind: 'account' });   // cùng đơn vị 11
    await same.view.saveApi(true);
    assert.equal(same.edits.length, 1);

    const moved = dialog(m, dto, { status: true, data: { id: 5 } });
    world.roleContext.currentDepartment = 22;
    moved.view.onContextChanged({ kind: 'account' });
    const saved = await moved.view.saveApi(true);
    assert.deepEqual(saved, { status: false, message: `${m.name}.hotelChanged` });
    assert.equal(moved.edits.length, 0, 'không gửi Sửa của khách sạn cũ');
    let done = 'chưa gọi';
    moved.view.deleteApi((res) => { done = res; });
    assert.equal(done, null);
    assert.deepEqual(moved.deletes, [], 'không gửi Xoá');
    assert.deepEqual(world.toasts, [`${m.name}.hotelChanged`]);
    assert.equal((await moved.view.checkDelete()).ok, false);
  });

  test(`${m.name}: khách sạn đổi TRONG LÚC đếm tham chiếu / hộp M4 (ngừng sử dụng) ⇒ không gửi Sửa (lessons #25)`, async () => {
    const { view, edits } = dialog(m, { id: 5, status: true, updatedDate: OPENED }, { status: true, data: { id: 5 } });
    world.formValue = { ...m.form, status: false };   // bật → tắt ⇒ đi qua M4
    world.inDialog = async () => { world.roleContext.currentDepartment = 22; view.onContextChanged({ kind: 'account' }); return { outcome: 'proceed' }; };
    const res = await view.saveApi(true);
    assert.deepEqual(res, { status: false, message: `${m.name}.hotelChanged` });
    assert.equal(edits.length, 0);
  });
}

for (const m of modules) {
  test(`${m.name}: hộp THÊM mới mở rồi đổi khách sạn ⇒ không gửi Thêm (bản ghi sẽ rơi vào khách sạn mới ngoài ý người dùng)`, async () => {
    const fresh = dialog(m, null, null);
    await fresh.view.saveApi(false);
    assert.equal(fresh.creates.length, 1, 'cùng khách sạn ⇒ Thêm bình thường');

    const moved = dialog(m, null, null);
    world.roleContext.currentDepartment = 22;
    moved.view.onContextChanged({ kind: 'account' });
    assert.deepEqual(await moved.view.saveApi(false), { status: false, message: `${m.name}.hotelChanged` });
    assert.equal(moved.creates.length, 0);
  });
}
