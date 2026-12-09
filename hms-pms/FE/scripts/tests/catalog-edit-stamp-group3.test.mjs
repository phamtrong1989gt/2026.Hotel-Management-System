// =============================================================================
// catalog-edit-stamp-group3.test.mjs — HÀNH VI hộp Sửa của Khu vực (#8) · Tầng (#9) · Loại phòng (#10) · Loại dịch vụ (#13) sau A-140 (nhóm 3) và review (N2 / N5 / N6):
//   C2 khoá lạc quan — lệnh Sửa mang `expectedUpdatedDate` = mốc NGUYÊN CHUỖI của bản ghi HIỆN TẠI (`data.dto`); «Lưu» giữ hộp (footer thay `data.dto` bằng phản hồi có `id`) ⇒ lần sau gửi mốc MỚI;
//      ERR-STATE (`field: 'ExpectedUpdatedDate'`) ⇒ `reloadAfterStale`: toast câu của máy chủ + nạp lại chi tiết (`reloadDetailAfterCreate`) + trả null (footer không toast «đã lưu», không đóng).
//   N2 đổi khách sạn khi hộp đang mở — đơn vị khác lúc mở ⇒ Lưu / kiểm Xoá / Xoá bị chặn, KHÔNG gửi lệnh nào; làm mới tài khoản cùng đơn vị ⇒ không chặn.
//   N5 hộp dùng `withEditStamp` / `isStaleReply` / `sameHotel` của features/shared/catalog-edit-stamp.util.ts (không chép).
// Chạy ĐÚNG lớp hộp (transpileModule) trên BẢN SAO tạm chỉ bỏ decorator tham số `@Inject(MAT_DIALOG_DATA)`, với lớp nền / service GIẢ. Giới hạn: KHÔNG dựng Angular / g-dialog-footer thật
// (dialog-save-flow.ts chỉ thay dto khi payload có `id` — ca «Lưu hai lần» mô phỏng đúng bước đó). Tệp riêng của nhóm 3 (owner fixg3).
// Đột biến thử trên BẢN SAO: đặt `CATALOG_G3_FEATURES` trỏ tới bản sao thư mục `features` đã bị phá.
// =============================================================================

import test, { after } from 'node:test';
import assert from 'node:assert/strict';
import { cpSync, mkdtempSync, readFileSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { createRequire } from 'node:module';
import { APP, ROOT, loadTs } from './_ts-loader.mjs';

const FEATURES = process.env.CATALOG_G3_FEATURES || join(APP, 'features');
const rx = createRequire(join(ROOT, 'package.json'))('rxjs');

const TMP = mkdtempSync(join(tmpdir(), 'catalog-stamp-g3-'));
cpSync(join(FEATURES, 'shared'), join(TMP, 'shared'), { recursive: true });
const MODULES = [
  { dir: 'zone', edit: 'zone-edit.component.ts', editClass: 'ZoneEditComponent', service: 'ZoneService', prefix: 'zone',
    formValue: { id: 5, code: 'KV01', name: 'Khu A', type: 0, status: true } },
  { dir: 'floor', edit: 'floor-edit.component.ts', editClass: 'FloorEditComponent', service: 'FloorService', prefix: 'floor',
    formValue: { id: 5, zoneId: 1, zoneName: 'Khu A', code: 'T01', name: 'Tang 1', order: 1, status: true } },
  { dir: 'room-type', edit: 'room-type-edit.component.ts', editClass: 'RoomTypeEditComponent', service: 'RoomTypeService', prefix: 'room-type',
    formValue: { id: 5, code: 'STD', name: 'Standard', guestNumber: 2, order: 1, status: true } },
  { dir: 'service-type', edit: 'service-type-edit.component.ts', editClass: 'ServiceTypeEditComponent', service: 'ServiceTypeService', prefix: 'service-type',
    formValue: { id: 5, code: 'DT01', name: 'Doanh thu', nature: 0, requireRoom: true, paymentKind: null, status: true } },
];
for (const m of MODULES) {
  cpSync(join(FEATURES, 'main', m.dir), join(TMP, 'main', m.dir), { recursive: true });
  const file = join(TMP, 'main', m.dir, 'edit', m.edit);
  writeFileSync(file, readFileSync(file, 'utf8').replace(/@Inject\(MAT_DIALOG_DATA\)\s*/g, ''));
}

const world = { calls: [] };
globalThis.__catalogStampG3World = world;

const stubs = (m) => ({
  '@angular/core': 'export const Component = () => (target: any) => target; export const Inject = () => () => {}; export class Injector {} export class DestroyRef {} export const inject = (_t: any) => ({}); export const ChangeDetectionStrategy = { Eager: 0 };',
  '@angular/core/rxjs-interop': 'export const takeUntilDestroyed = (_d?: any) => (s: any) => s;',
  '@angular/material/dialog': 'export class MatDialogRef {} export const MAT_DIALOG_DATA = "MAT_DIALOG_DATA";',
  '@angular/forms': 'export const Validators = { required: () => null, maxLength: () => () => null, min: () => () => null, max: () => () => null };',
  rxjs: `import { createRequire } from 'node:module';
    const rx = createRequire(${JSON.stringify(join(ROOT, 'package.json'))})('rxjs');
    export const firstValueFrom = rx.firstValueFrom; export const map = rx.map; export const tap = rx.tap; export const take = rx.take; export const of = rx.of; export const Subject = rx.Subject;
    export const Observable = rx.Observable; export const catchError = rx.catchError; export const shareReplay = rx.shareReplay; export const switchMap = rx.switchMap;`,
  '@core/utils/field-validators.util': 'export const notBlank = () => null; export const patternWithMessage = () => () => null; export const rangeWithMessage = () => () => null;',
  '@core/utils/server-field-error.util': 'export const serverErrorText = () => "";',
  '@ui/shared.module': 'export class SharedModule {}',
  '@ui/forms/ct-select-for-api/ct-select-for-api.component': 'export class CtSelectForApiComponent {}',
  '@ui/dialogs/confirmation/confirmation.component': 'export class ConfirmationDialogComponent {}',
  '@ui/dialogs/dialog-footer/dialog-footer.component': 'export {};',
  '@ui/dialogs/count-confirm/count-confirm.factory': `export const createCountConfirm = () => ({
      inDialog: async () => ({ outcome: 'proceed' }),
      deleteGate: async () => { (globalThis as any).__catalogStampG3World.calls.push(['countReferences']); return { ok: true }; },
    });`,
  '@ui/dialogs/count-confirm/count-confirm': 'export const activeCountOf = () => 0; export const buildCountConfirmData = () => ({}); export const COUNT_UNAVAILABLE_KEY = "x"; export const countConfirmDialogConfig = () => ({}); export const readCountResponse = () => ({ ok: true, items: [] });',
  '@ui/base/base-dialog-module.component': `export class BaseDialogModuleComponent {
      constructor(_i: any, _s: any, _r: any) {
        const w = (globalThis as any).__catalogStampG3World; const s = this as any;
        s.roleContext = w.roleContext; s.service = w.service; s.dialog = w.dialog;
        s.translate = { instant: (k: string) => k };
        const control = (n: string) => ({ value: w.formValue[n], valueChanges: { pipe: () => ({ subscribe: () => ({}) }) }, setValue() {}, disable() {}, enable() {}, setValidators() {}, updateValueAndValidity() {}, markAsDirty() {}, markAsTouched() {}, errors: null });
        s.fb = { group: () => ({ valid: true, getRawValue: () => ({ ...w.formValue }), get: (n: string) => control(n), updateValueAndValidity() {} }) };
        s.responseAdapter = { mutation: (r: any) => ({ ok: r?.status === true, field: r?.field, message: r?.message }), payload: (r: any) => r?.data };
        s.gSnack = { warn: (x: any) => w.calls.push(['toast', x.title]) };
        s.cdr = { markForCheck() {}, detectChanges() {} };
      }
      errorResult(message: string) { return { status: false, message }; }
      initFormWithDto(..._a: any[]) {}
      reloadDetailAfterCreate() { (globalThis as any).__catalogStampG3World.calls.push(['reload']); return Promise.resolve('loaded'); }
      onContextChanged(_c: any) {}
      updateControlOptionsValueByName(..._a: any[]) {}
    }`,
  [`../${m.dir}.service`]: `export class ${m.service} {}`,
});

const loaded = [];
for (const m of MODULES) {
  m.editMod = await loadTs(join(TMP, 'main', m.dir, 'edit', m.edit), { stubs: stubs(m) });
  loaded.push(m.editMod);
}
after(() => { for (const x of loaded) x.cleanup(); rmSync(TMP, { recursive: true, force: true }); });

const DTO = { id: 5, status: true, nature: 0, requireRoom: true, paymentKind: null, createdDate: '2026-11-01T08:00:00.1234567', updatedDate: '2026-12-01T09:00:01.7654321' };
const NEXT = '2026-12-01T10:00:02.2222222';

/** Dựng hộp Sửa của module `m` ở đơn vị 11; phản hồi Edit do ca điều khiển. */
function dialog(m, { dto = DTO, editReply } = {}) {
  world.calls = [];
  world.formValue = { ...m.formValue };
  world.roleContext = { currentDepartment: 11 };
  const sent = [];
  world.service = {
    activeZoneSearchUrl: '/api/zones',
    edit: (p) => { sent.push(['edit', p]); return rx.of(editReply ?? { status: true, data: { ...dto, updatedDate: NEXT } }); },
    create: (p) => { sent.push(['create', p]); return rx.of({ status: true, data: { id: 9 } }); },
    delete: (id) => { sent.push(['delete', id]); return rx.of({ status: true }); },
    countReferences: () => { sent.push(['countReferences']); return rx.of({ status: true, data: [] }); },
  };
  world.dialog = { open: () => ({ afterClosed: () => rx.of(true) }) };
  const Edit = m.editMod.mod[m.editClass];
  const data = { dto: { ...dto }, command: { id: dto.id }, roleKey: {} };
  const c = new Edit({}, data, {});
  return { c, data, sent };
}

for (const m of MODULES) {
  test(`${m.dir}: Lưu gửi mốc NGUYÊN CHUỖI của data.dto; «Lưu» giữ hộp (footer thay dto bằng phản hồi có id) ⇒ lần hai gửi mốc MỚI`, async () => {
    const { c, data, sent } = dialog(m);
    const first = await c.saveApi(true);
    assert.equal(first.status, true);
    assert.equal(sent[0][0], 'edit');
    assert.equal(sent[0][1].expectedUpdatedDate, DTO.updatedDate);
    if (first.data?.id != null) data.dto = first.data;   // bước của dialog-save-flow.ts (chỉ khi payload có id)
    await c.saveApi(true);
    assert.equal(sent[1][1].expectedUpdatedDate, NEXT);
  });

  test(`${m.dir}: bản ghi chưa sửa lần nào ⇒ mốc = createdDate`, async () => {
    const { c, sent } = dialog(m, { dto: { ...DTO, updatedDate: null } });
    await c.saveApi(true);
    assert.equal(sent[0][1].expectedUpdatedDate, DTO.createdDate);
  });

  test(`${m.dir}: ERR-STATE ⇒ toast câu của máy chủ + nạp lại chi tiết + trả null (không đóng, không «đã lưu»)`, async () => {
    const reply = { status: false, field: 'ExpectedUpdatedDate', message: 'Dữ liệu đã được người khác thay đổi — hãy tải lại rồi làm lại' };
    const { c } = dialog(m, { editReply: reply });
    const out = await c.saveApi(true);
    assert.equal(out, null);
    assert.deepEqual(world.calls.filter(([k]) => k === 'toast' || k === 'reload'), [['toast', reply.message], ['reload']]);
  });

  test(`${m.dir}: lỗi theo ô khác (vd trùng Mã) KHÔNG nạp lại — trả nguyên phong bì cho footer`, async () => {
    const reply = { status: false, field: 'Code', message: 'Mã đã tồn tại' };
    const { c } = dialog(m, { editReply: reply });
    assert.deepEqual(await c.saveApi(true), reply);
    assert.deepEqual(world.calls.filter(([k]) => k === 'reload'), []);
  });

  test(`${m.dir}: đổi khách sạn khi hộp đang mở ⇒ Lưu / kiểm Xoá / Xoá bị chặn, không gửi lệnh nào; làm mới cùng đơn vị ⇒ không chặn`, async () => {
    const same = dialog(m);
    same.c.onContextChanged({ kind: 'account' });
    assert.equal(same.c.hotelChanged, false);

    const { c, sent } = dialog(m);
    world.roleContext.currentDepartment = 22;
    c.onContextChanged({ kind: 'account' });
    assert.equal(c.hotelChanged, true);
    assert.deepEqual(await c.saveApi(true), { status: false, message: `${m.prefix}.hotelChanged` });
    assert.deepEqual(await c.checkDelete(), { ok: false, message: `${m.prefix}.hotelChanged` });
    let done;
    c.deleteApi((r) => { done = r; });
    assert.equal(done, null);
    assert.deepEqual(sent, [], 'không Edit / CountReferences / Delete nào của khách sạn cũ');
    assert.ok(world.calls.some(([k, t]) => k === 'toast' && t === `${m.prefix}.hotelChanged`));
  });

  test(`${m.dir}: i18n vi / en có khoá hotelChanged`, () => {
    for (const lang of ['vi', 'en']) {
      const j = JSON.parse(readFileSync(join(FEATURES, 'main', m.dir, 'i18n', `${lang}.json`), 'utf8'));
      assert.equal(typeof j[m.prefix].hotelChanged, 'string');
    }
  });
}

test('N5: bốn hộp dùng hàm của features/shared/catalog-edit-stamp.util.ts, không còn bản chép ở util của module', () => {
  for (const m of MODULES) {
    const src = readFileSync(join(FEATURES, 'main', m.dir, 'edit', m.edit), 'utf8');
    assert.match(src, /import \{ isStaleReply, sameHotel, withEditStamp \} from '\.\.\/\.\.\/\.\.\/shared\/catalog-edit-stamp\.util';/);
  }
  for (const u of [['zone', 'zone-references.util.ts'], ['floor', 'floor.util.ts'], ['room-type', 'room-type.util.ts'], ['service-type', 'service-type-payload.util.ts']]) {
    assert.doesNotMatch(readFileSync(join(FEATURES, 'main', ...u), 'utf8'), /export function (editStampOf|isStaleEdit)\b/);
  }
});
