// =============================================================================
// _customer-dialog-harness.mjs — chạy MÃ THẬT của các hộp «Khách hàng» trong `node --test` (R9 hộp Gộp khách, R10 hộp Sao chép, R12-B nút chuông hộp Sửa; dev 2026-12-24 chốt review UX).
//   Mã thật: lớp hộp (.ts của module), hàm thuần `customer.util` / `customer-ops.util` / `customer.model`, form + validator của `@angular/forms` THẬT, một số tiện ích thuần của lõi
//   (`field-validators.util`, `contact-rules.util`, `number-format.util`). Chỉ giả: DI, lớp nền hộp (`FakeBaseDialog`), dịch vụ máy chủ, MatDialog, `focusFirstInvalid` (ghi lại lần gọi).
//   Tên tệp bắt đầu bằng `_` nên `node --test` không coi là tệp test. `CUSTOMER_UX_DIR` = thư mục module khác (thử đột biến trên BẢN SAO ngoài cây git).
// =============================================================================

import { createRequire } from 'node:module';
import { existsSync, readFileSync } from 'node:fs';
import { dirname, join, relative, resolve } from 'node:path';
import { pathToFileURL } from 'node:url';
import { APP, ROOT } from './_ts-loader.mjs';

const REAL_DIR = join(APP, 'features', 'main', 'customer');
export const DIR = process.env.CUSTOMER_UX_DIR || REAL_DIR;
const KIT = join(ROOT, JSON.parse(readFileSync(join(ROOT, 'fe-app.json'), 'utf8')).kit);
/** Tiện ích THUẦN của lõi cho phép nạp thật (`@core/utils/<tên>`). */
const REAL_CORE_UTILS = new Set(['field-validators.util', 'contact-rules.util', 'number-format.util']);

const require = createRequire(join(ROOT, 'package.json'));
const ts = require('typescript');
export const rxjs = require('rxjs');
await import(pathToFileURL(require.resolve('@angular/compiler')).href);
export const forms = await import(pathToFileURL(require.resolve('@angular/forms')).href);

const decorator = () => () => undefined;
const token = (name) => ({ [name]: class {} })[name];
const TOKENS = Object.fromEntries(['ElementRef', 'DestroyRef', 'Injector', 'MatDialogRef'].map((n) => [n, token(n)]));

/** Stub «gì cũng được» cho import giao diện không dùng đến trong logic. */
function anything() {
  const cache = {};
  const fn = function () { /* stub */ };
  return new Proxy(fn, {
    get: (_t, p) => {
      if (p === '__esModule') return true;
      if (p === 'prototype') return fn.prototype;
      if (typeof p === 'symbol') return undefined;
      if (!(p in cache)) cache[p] = anything();
      return cache[p];
    },
    apply: () => () => undefined,
  });
}

/** Thế giới giả của lượt chạy hiện tại (lớp nền hộp đọc từ đây). */
let world = null;

/**
 * Lớp nền hộp giả: chỉ những gì hộp dùng. `appCommon.getAllControlOptions` chạy validator trên giá trị null để đọc `required` — cùng cách lõi (`readValidatorLimits`) đặt dấu *.
 */
class FakeBaseDialog {
  constructor(injector, _service, dialogRef) {
    const w = world;
    this.injector = injector;
    this.fb = new forms.FormBuilder();
    this.translate = w.translate;
    this.dialog = w.dialog;
    this.roleContext = w.roleContext;
    this.responseAdapter = { mutation: (res) => ({ ok: res?.status === true, message: res?.message ?? '' }), payload: (res) => res?.data ?? null };
    this.service = w.service;
    this.cdr = { markForCheck: () => { w.marks += 1; }, detectChanges: () => { w.detects += 1; } };
    this.gSnack = w.gSnack;
    this.dialogRef = dialogRef;
    this.categoryData = {};
    this.appCommon = {
      getAllControlOptions: (form) => Object.fromEntries(Object.keys(form.controls).map((key) => {
        const validator = form.get(key).validator;
        return [key, { key, form, required: !!validator?.(new forms.FormControl(null))?.['required'] }];
      })),
    };
  }

  onContextChanged() { /* không dùng */ }

  /** Lịch sử — nút mặc định của lõi (`dialogHeaderActions` cơ sở). */
  get dialogHeaderActions() { return [{ icon: 'history', label: 'Lịch sử' }]; }

  hasRole(key) { return this.roleContext.allowActions.has(key); }

  close(result) { this.dialogRef.close(result); }
}

const STUBS = {
  '@angular/core': {
    Component: decorator, Inject: decorator, ChangeDetectionStrategy: { Eager: 1, OnPush: 0 }, Injector: TOKENS.Injector, ElementRef: TOKENS.ElementRef, DestroyRef: TOKENS.DestroyRef,
    inject: () => null, signal: (v) => () => v,
  },
  '@angular/core/rxjs-interop': { takeUntilDestroyed: () => (source) => source },
  '@angular/common': { formatDate: (v) => String(v) },
  '@angular/forms': forms,
  '@angular/material/dialog': { MAT_DIALOG_DATA: 'DATA', MatDialogRef: TOKENS.MatDialogRef },
  '@ui/base/base-dialog-module.component': { BaseDialogModuleComponent: FakeBaseDialog },
  '@ui/dialogs/dialog-save-flow/focus-first-invalid': { focusFirstInvalid: async (root, options) => { world.focusCalls.push({ root, options, touched: world.touchedNow?.() }); return null; } },
};

const modules = new Map();

/** Biên dịch + nạp một tệp .ts (CommonJS); import tương đối đi theo (thiếu trong DIR thì lấy ở thư mục THẬT, vẫn thiếu thì «gì cũng được»). */
function load(file) {
  const known = modules.get(file);
  if (known) return known.exports;
  const out = ts.transpileModule(readFileSync(file, 'utf8'), {
    compilerOptions: { module: ts.ModuleKind.CommonJS, target: ts.ScriptTarget.ES2022, experimentalDecorators: true, esModuleInterop: true, useDefineForClassFields: false },
    fileName: file,
  }).outputText;
  const m = { exports: {} };
  modules.set(file, m);
  const localRequire = (spec) => {
    if (Object.prototype.hasOwnProperty.call(STUBS, spec)) return STUBS[spec];
    if (spec === 'rxjs' || spec.startsWith('rxjs/')) return require(spec);
    if (spec.startsWith('@core/utils/') && REAL_CORE_UTILS.has(spec.slice('@core/utils/'.length))) return load(join(KIT, 'platform', 'core', 'utils', `${spec.slice('@core/utils/'.length)}.ts`));
    if (spec.startsWith('.') && /\.(service|component)$/.test(spec)) return anything();   // dịch vụ HTTP và hộp anh em: chỉ cần làm «dấu» cho DI / dialog.open
    if (spec.startsWith('.')) {
      let target = resolve(dirname(file), `${spec}.ts`);
      if (!existsSync(target)) target = resolve(REAL_DIR, relative(DIR, dirname(file)), `${spec}.ts`);   // bản sao thiếu tệp (vd ngoài thư mục module) ⇒ lấy ở thư mục THẬT
      return existsSync(target) ? load(target) : anything();
    }
    return anything();
  };
  new Function('require', 'module', 'exports', out)(localRequire, m, m.exports);
  return m.exports;
}

/** Tệp THẬT ở gốc thư mục module (vd `customer-ops.util.ts`). */
export const moduleFile = (name) => load(join(DIR, name));

/** Lớp component THẬT theo đường dẫn trong thư mục module (vd `merge`, `customer-merge.component`). */
export const componentFile = (folder, name) => load(join(DIR, folder, `${name}.ts`));

// ── Thế giới giả ─────────────────────────────────────────────────────────────

/** Một hồ sơ khách của máy chủ (đủ trường cho bảng so sánh). */
export const customer = (over = {}) => ({
  id: 1, fullName: 'Nguyễn Văn A', identificationCard: '001', nationalityName: 'Việt Nam', phone: '0901', updatedDate: '2026-03-01T00:00:00', createdDate: '2026-03-01T00:00:00',
  isReadOnly: false, isAnonymized: false, mergedIntoId: null,
  ...over,
});

const ok = (data) => rxjs.of({ status: true, data });

/**
 * Dựng thế giới giả cho MỘT lượt: dịch (trả khoá), toast ghi lại, MatDialog giả, dịch vụ máy chủ giả (GetById trả hồ sơ theo Id; CheckMerge trả vướng theo `world.gateIssues`).
 * @returns `w` — `w.snacks` mọi toast, `w.focusCalls` mỗi lần gọi `focusFirstInvalid`, `w.checks` số lần CheckMerge, `w.dialogs` hộp con đã mở.
 */
export function makeWorld(over = {}) {
  const w = {
    marks: 0, detects: 0, snacks: [], focusCalls: [], checks: [], merges: [], dialogs: [], closed: [], gateIssues: [], touchedNow: null,
    translate: { instant: (key, params) => (params ? `${key} ${JSON.stringify(params)}` : key) },
    roleContext: { currentDepartment: 5, accountInfo: { id: 7 }, allowActions: new Set(), changed$: new rxjs.Subject() },
    records: new Map([[1, customer({ id: 1 })], [2, customer({ id: 2, fullName: 'Nguyễn Văn B' })]]),
    ...over,
  };
  const snack = (kind) => (c) => { w.snacks.push({ kind, title: c.title }); };
  w.gSnack = { success: snack('success'), info: snack('info'), warn: snack('warn'), error: snack('error') };
  w.dialog = {
    open: (component, config) => {
      const afterClosed = new rxjs.Subject();
      const ref = { component, data: config?.data, afterClosed: () => afterClosed.pipe(rxjs.take(1)), close: (r) => afterClosed.next(r) };
      w.dialogs.push(ref);
      // Hộp xác nhận (M10) trả «chưa xác nhận» ngay để `next()` kết thúc.
      queueMicrotask(() => afterClosed.next(false));
      return ref;
    },
  };
  w.service = {
    getById: (id) => (w.records.has(id) ? ok(w.records.get(id)) : rxjs.of({ status: false, message: 'không có' })),
    checkMerge: (payload) => { w.checks.push(payload); return ok({ operation: 2, issues: w.gateIssues, hasBlocking: w.gateIssues.length > 0, truncatedSources: [] }); },
    merge: (payload) => { w.merges.push(payload); return ok({}); },
    searchMergeCandidates: () => ok({ items: [] }),
  };
  return w;
}

/**
 * Mở hộp Gộp khách THẬT (hồ sơ A = id 1) và nạp xong hồ sơ A.
 * @param w thế giới (`makeWorld()`); @param over chỉnh `data` của hộp.
 * @returns hộp (`comp`) — form thật `comp.form`, `comp.next()`, `comp.pick(row)`.
 */
export async function openMerge(w, over = {}) {
  world = w;
  const { CustomerMergeComponent } = componentFile('merge', 'customer-merge.component');
  const injector = { get: (key) => (key === TOKENS.ElementRef ? { nativeElement: { tag: 'dialog-host' } } : key === TOKENS.DestroyRef ? {} : null) };
  const data = { dto: customer({ id: 1 }), roleKey: {}, currentHotelId: 5, ...over };
  const comp = new CustomerMergeComponent({ close: (r) => w.closed.push(r ?? null) }, data, injector);
  w.touchedNow = () => Object.fromEntries(Object.keys(comp.form.controls).map((k) => [k, comp.form.get(k).touched]));
  comp.ngOnInit();
  await comp.loadA();
  return comp;
}

/** Lớp component THẬT (chưa dựng) — dùng khi chỉ cần `prototype` (getter / hàm không cần DI). */
export function protoOf(folder, name, className) {
  return componentFile(folder, name)[className].prototype;
}

/**
 * Hộp Sửa khách «giả dựng»: object có prototype của lớp THẬT `CustomerEditComponent` + vài trường; dùng để đọc getter `dialogHeaderActions` / `isViewOnly` / `isFooterReadonly`.
 * @param fields trạng thái hộp: `detailState`, `isEditing`, `data`.
 */
export function editShell(fields = {}) {
  world = world ?? makeWorld();
  const proto = protoOf('edit', 'customer-edit.component', 'CustomerEditComponent');
  const shell = Object.create(proto);
  Object.assign(shell, { translate: world.translate, roleContext: world.roleContext, isEditing: true, detailState: 'ready', data: { dto: customer({ id: 9 }), roleKey: { Index: 'cus.index' } } }, fields);
  return shell;
}

/** Hộp Sao chép «giả dựng» (prototype thật) chỉ để chạy `resultDetailOf` / `resultDetailTitle`. */
export function copyShell() {
  world = world ?? makeWorld();
  const shell = Object.create(protoOf('copy', 'customer-copy.component', 'CustomerCopyComponent'));
  shell.translate = { instant: (key) => `T(${key})` };
  return shell;
}

export { TOKENS };
