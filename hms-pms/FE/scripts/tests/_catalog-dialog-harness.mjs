// =============================================================================
// _catalog-dialog-harness.mjs — chạy ĐÚNG lớp hộp Thêm / Sửa của một module danh mục (Phòng, Sản phẩm …) trong `node --test`, KHÔNG dựng Angular: lớp hộp + hàm thuần của module + hàm thuần dùng chung (`features/shared`)
// + validator / bộ nhớ lọc của LÕI là mã thật; FormGroup là của `@angular/forms` THẬT (dựng bằng `FormBuilder` thật như hộp ở app). Chỉ giả: lớp nền hộp (`BaseDialogModuleComponent`), DI, service HTTP, hộp xác nhận, dịch.
// Dùng khi một hành vi của hộp là ĐƯỜNG ĐI giữa form thật và hàm thuần (vd «Lưu và thêm mới» chọn lại ô, ô Mã khoá, kiểu giá trị của nhóm radio) — test chuỗi mã nguồn không bắt được lỗi kiểu «đặt nhầm biến».
//
// Cách làm (khuôn catalog-edit-stamp.test.mjs): sao chép thư mục module + `features/shared` vào thư mục tạm GIỮ NGUYÊN đường import tương đối; bỏ tham số `@Inject(MAT_DIALOG_DATA)` của hộp trên BẢN SAO (transpileModule không hỗ trợ
// decorator tham số khi không bật experimentalDecorators); nạp bằng `loadTs` với các import không tương đối khai ở `stubs`.
// Mỗi tệp test chạy ở MỘT tiến trình riêng (`node --test`) nên `globalThis.__catalogDialogHarness` không đụng nhau.
//
// Đột biến thử trên BẢN SAO: tệp test nhận `ROOM_WIRING_DIR` / `PRODUCT_WIRING_DIR` (thư mục module) — trỏ tới bản sao `features/main/<module>` đã bị phá, kèm `features/shared` ở cùng cấp (`<gốc>/features/shared`).
// Tên tệp bắt đầu bằng `_` nên `node --test` không coi là tệp test.
// =============================================================================

import '@angular/compiler';   // FormGroup THẬT (gói Angular biên dịch một phần cần JIT khi chạy ngoài ứng dụng — khuôn catalog-code-lock.test.mjs)
import * as forms from '@angular/forms';
import * as rx from 'rxjs';
import { cpSync, mkdtempSync, readFileSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { ROOT, loadTs } from './_ts-loader.mjs';

export { forms, rx };

/** Thư mục `platform` của lõi (đọc từ fe-app.json như catalog-edit-stamp.test.mjs). */
const PLATFORM = join(ROOT, JSON.parse(readFileSync(join(ROOT, 'fe-app.json'), 'utf8')).kit, 'platform');

/** Tên xuất hợp lệ của một module (loại `default` và khoá lạ) để dựng stub `export const X = world.<nguồn>.X`. */
const exportNames = (mod) => Object.keys(mod).filter((k) => k !== 'default' && /^[A-Za-z_$][\w$]*$/.test(k));
const reexport = (source, mod) => exportNames(mod).map((n) => `export const ${n} = (globalThis as any).__catalogDialogHarness.${source}.${n};`).join('\n');

/**
 * Nạp lớp hộp của một module.
 * @param opts.moduleDir thư mục module (`…/features/main/room`); `features/shared` phải nằm ở `<moduleDir>/../../shared`
 * @param opts.entries các hộp cần nạp: `[{ entry: ['edit', 'room-edit.component.ts'], className: 'RoomEditComponent' }]` (đường dẫn tệp tương đối thư mục module)
 * @param opts.stubs bảng stub THÊM của module (`{ '../room.service': 'export class RoomService {}', … }`)
 * @returns `{ classes, world, cleanup }` — `classes[className]` = lớp hộp; `world` = trạng thái giả dùng chung (đặt `world.service` / `roleContext` / `dialog` TRƯỚC `new Dialog(...)`)
 */
export async function loadDialogs({ moduleDir, entries, stubs = {} }) {
  const features = join(moduleDir, '..', '..');
  const moduleName = moduleDir.replace(/[\\/]+$/, '').split(/[\\/]/).pop();
  const tmp = mkdtempSync(join(tmpdir(), 'catalog-dialog-'));
  cpSync(join(features, 'shared'), join(tmp, 'shared'), { recursive: true });
  cpSync(moduleDir, join(tmp, 'main', moduleName), { recursive: true });
  for (const { entry } of entries) {
    const file = join(tmp, 'main', moduleName, ...entry);
    writeFileSync(file, readFileSync(file, 'utf8').replace(/@Inject\(MAT_DIALOG_DATA\)\s*/g, ''));
  }

  const validators = await loadTs(join(PLATFORM, 'core', 'utils', 'field-validators.util.ts'));
  const serverError = await loadTs(join(PLATFORM, 'core', 'utils', 'server-field-error.util.ts'));
  const memo = await loadTs(join(PLATFORM, 'core', 'utils', 'selectable-options-memo.util.ts'));
  const countConfirm = await loadTs(join(PLATFORM, 'ui', 'dialogs', 'count-confirm', 'count-confirm.ts'));

  const world = {
    rx, forms, calls: [], initCalls: [], service: null, dialog: null, roleContext: { currentDepartment: 11 },
    fb: new forms.FormBuilder(),
    translate: { instant: (key, params) => (params && 'n' in params ? `${key}#${params.n}` : key) },
    adapter: { mutation: (r) => ({ ok: r?.status === true, field: r?.field, message: r?.message }), payload: (r) => r?.data },
    validators: validators.mod, serverError: serverError.mod, memo: memo.mod, countConfirm: countConfirm.mod,
  };
  globalThis.__catalogDialogHarness = world;

  const allStubs = {
    '@angular/common': 'export class AsyncPipe {}',
    '@angular/core': `export const Component = () => (target: any) => target; export const Inject = () => () => {}; export class Injector {} export const ChangeDetectionStrategy = { Eager: 0 };
      export class DestroyRef { onDestroy(_f: unknown) {} } export const inject = (_t: unknown) => new DestroyRef();`,
    '@angular/core/rxjs-interop': 'export const takeUntilDestroyed = (_ref?: unknown) => (source: any) => source;',
    '@angular/material/dialog': 'export class MatDialogRef {} export const MAT_DIALOG_DATA = "MAT_DIALOG_DATA";',
    '@angular/forms': 'export const Validators = (globalThis as any).__catalogDialogHarness.forms.Validators;',
    rxjs: reexport('rx', rx),
    '@core/utils/field-validators.util': reexport('validators', validators.mod),
    '@core/utils/server-field-error.util': reexport('serverError', serverError.mod),
    '@core/utils/selectable-options-memo.util': reexport('memo', memo.mod),
    '@ui/dialogs/count-confirm/count-confirm': reexport('countConfirm', countConfirm.mod),
    '@ui/dialogs/count-confirm/count-confirm.factory': 'export const createCountConfirm = () => ({ inDialog: async () => ({ outcome: "proceed" }), deleteGate: async () => ({ ok: true }) });',
    '@ui/dialogs/dialog-footer/dialog-footer.component': 'export {};',
    '@ui/dialogs/confirmation/confirmation.component': 'export class ConfirmationDialogComponent {}',
    '@ui/shared.module': 'export class SharedModule {}',
    '@ui/forms/ct-select-for-api/ct-select-for-api.component': 'export class CtSelectForApiComponent {}',
    '@ui/base/base-dialog-module.component': `export class BaseDialogModuleComponent {
      constructor(_i: any, _s: any, _r: any) {
        const w = (globalThis as any).__catalogDialogHarness; const s = this as any;
        s.roleContext = w.roleContext; s.service = w.service; s.dialog = w.dialog; s.translate = w.translate; s.fb = w.fb; s.responseAdapter = w.adapter;
        s.cdr = { markForCheck() {}, detectChanges() {} };
        s.gSnack = { warn: (x: any) => w.calls.push(['toast', x.title]) };
      }
      errorResult(message: string) { return { status: false, message }; }
      updateControlOptionsValueByName(_n: string) {}
      initFormWithDto(...args: any[]) { (globalThis as any).__catalogDialogHarness.initCalls.push(args); }
      onContextChanged(_c: any) {}
      hasRole(_k: unknown) { return true; }
      async reloadDetailAfterCreate() { (globalThis as any).__catalogDialogHarness.calls.push(['reload']); }
    }`,
    ...stubs,
  };
  const loadedAll = [];
  const classes = {};
  for (const { entry, className } of entries) {
    const file = join(tmp, 'main', moduleName, ...entry);
    const loaded = await loadTs(file, { stubs: allStubs });
    loadedAll.push(loaded);
    classes[className] = loaded.mod[className];
    if (typeof classes[className] !== 'function') throw new Error(`Không thấy lớp ${className} trong ${file}`);
  }
  const cleanup = () => {
    for (const l of loadedAll) l.cleanup();
    validators.cleanup(); serverError.cleanup(); memo.cleanup(); countConfirm.cleanup();
    rmSync(tmp, { recursive: true, force: true });
    delete globalThis.__catalogDialogHarness;
  };
  return { classes, world, cleanup };
}

/** Phong bì thành công / thất bại của máy chủ giả. */
export const ok = (data) => ({ status: true, data });
export const fail = (message, field) => ({ status: false, message, field });

/**
 * Mô phỏng ĐÚNG bước «Lưu và thêm mới» của lõi (`dialog-save-flow.ts` `resetForNext`, dòng 443-462): form về ảnh chụp giá trị lúc mở (`form.getRawValue()` lúc mở hộp, bản sao) rồi gọi `afterResetForNext()` của hộp.
 * @param dialog hộp đang mở  @param snapshot ảnh chụp giá trị lúc mở
 */
export function resetForNext(dialog, snapshot) {
  const copy = {};
  for (const [k, v] of Object.entries(snapshot)) copy[k] = Array.isArray(v) ? [...v] : v;
  dialog.form.reset(copy);
  dialog.afterResetForNext();
}
