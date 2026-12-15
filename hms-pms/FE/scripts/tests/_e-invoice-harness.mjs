// =============================================================================
// _e-invoice-harness.mjs — chạy ĐÚNG màn chi tiết một trang (EInvoiceFormComponent) và hộp điều chỉnh trong `node --test`, KHÔNG dựng Angular.
//   Mã THẬT: lớp hộp + lớp nền của module, `ct-select-for-api` của LÕI, `initOptions()` của ct-* (lõi), `getAllControlOptions` (lõi), FormGroup / validator (@angular/forms), RxJS, mẫu HTML (parse bằng @angular/compiler).
//   GIẢ: lớp nền hộp (BaseDialogModuleComponent), DI, dịch, HTTP, dịch vụ hoá đơn, hộp xác nhận, thông báo.
//   Tên tệp bắt đầu bằng `_` nên `node --test` không coi là tệp test. `EINVOICE_FE_DIR` = bản sao thư mục module (thử đột biến).
// =============================================================================

import { createRequire } from 'node:module';
import { dirname, join, relative, resolve } from 'node:path';
import { existsSync, readFileSync } from '../../../../../0.Core/src/Core/FE/tools/fe-overlay-fs.mjs';
import { APP, ROOT } from './_ts-loader.mjs';
import { fire, renderSource } from './_rp-harness.mjs';

export { fire };

const REAL_DIR = join(APP, 'features', 'main', 'e-invoice');
export const DIR = process.env.EINVOICE_FE_DIR || REAL_DIR;
const PLATFORM = join(ROOT, JSON.parse(readFileSync(join(ROOT, 'fe-app.json'), 'utf8')).kit, 'platform');

const require = createRequire(join(ROOT, 'package.json'));
const ts = require('typescript');
export const rxjs = require('rxjs');
await import('@angular/compiler');
const forms = await import('@angular/forms');

// ── Giả lập @angular/core và các token DI ────────────────────────────────────
const token = (name) => ({ [name]: class {} })[name];
const noop = () => () => undefined;
const injected = new Map();

class Emitter {
  constructor() { this.subs = []; }
  subscribe(fn) { this.subs.push(fn); return { unsubscribe() {} }; }
  emit(value) { for (const fn of this.subs) fn(value); }
}
const signalOf = (init) => { const s = () => s.value; s.value = init; return s; };
const refOf = () => signalOf(undefined);

const angularCore = {
  Component: noop, Directive: noop, Inject: noop, Injectable: noop, Input: noop, Output: noop, ViewChild: noop,
  ChangeDetectionStrategy: { Eager: 0, OnPush: 1 },
  ChangeDetectorRef: token('ChangeDetectorRef'), DestroyRef: token('DestroyRef'), Injector: token('Injector'), ElementRef: token('ElementRef'),
  InjectionToken: class { constructor(desc) { this.desc = desc; } },
  EventEmitter: Emitter,
  booleanAttribute: (v) => !!v && v !== 'false',
  isDevMode: () => false,
  effect: () => ({ destroy() {} }),
  signal: (init) => { const s = (() => s.value); s.value = init; s.set = (v) => { s.value = v; }; s.update = (fn) => { s.value = fn(s.value); }; return s; },
  computed: (fn) => () => fn(),
  inject: (t) => injected.get(t) ?? {},
  input: Object.assign((init) => signalOf(init), { required: () => signalOf(undefined) }),
  output: () => new Emitter(),
  viewChild: Object.assign(() => refOf(), { required: () => refOf() }),
};

const TranslateService = token('TranslateService');
const RESPONSE_ADAPTER = token('RESPONSE_ADAPTER');
const AppClientSettings = token('AppClientSettings');
const session = new Map();

/** Lớp nền hộp giả — mọi thứ lấy từ `injector.world`. */
class FakeBaseDialog {
  constructor(injector, _service, dialogRef) {
    const w = injector.world;
    Object.assign(this, {
      fb: new forms.FormBuilder(), appCommon: { getAllControlOptions }, translate: w.translate, dialog: w.dialog, gSnack: w.gSnack, roleContext: w.roleContext,
      responseAdapter: w.adapter, service: w.service, router: {}, dialogRef, dialogHeaderActions: [],
      cdr: { markForCheck() {}, detectChanges() {} },
    });
  }

  hasRole() { return true; }

  close(value) { this.dialogRef.close(value); }

  onContextChanged() {}
}

const STUBS = {
  '@angular/core': angularCore,
  '@angular/core/rxjs-interop': { takeUntilDestroyed: () => (source) => source },
  '@angular/material/dialog': { MAT_DIALOG_DATA: 'DATA', MatDialogRef: token('MatDialogRef'), MatDialog: token('MatDialog') },
  '@angular/common/http': { HttpErrorResponse: class HttpErrorResponse {}, HttpClient: token('HttpClient') },
  '@angular/forms': forms,
  '@ngx-translate/core': { TranslateService, TranslatePipe: token('TranslatePipe'), TranslateModule: token('TranslateModule') },
  '@core/base/response-adapter': { RESPONSE_ADAPTER },
  '@core/services/settings.service': { AppClientSettings },
  '@core/storage/ns-storage': { appSessionStorage: { getItem: (k) => session.get(k) ?? null, setItem: (k, v) => session.set(k, String(v)), removeItem: (k) => session.delete(k) } },
  '@ui/base/base-dialog-module.component': { BaseDialogModuleComponent: FakeBaseDialog },
  '@ui/dialogs/dialog-save-flow/dialog-save-flow.factory': { createDialogSaveFlow: () => ({}) },
};

/** Import chạy mã thật của lõi. */
const REAL_CORE = [
  /^@core\/models\//, /^@core\/utils\//, /^@core\/services\/app\.common\.service$/, /^@ui\/forms\/ct-select-for-api\/ct-select-for-api\.component$/, /^@ui\/forms\/ct-form-control-base$/,
];

/** Stub «gì cũng được» cho import giao diện không dùng trong logic. */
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

const modules = new Map();

/** Biên dịch + nạp một tệp .ts theo CommonJS (decorator tham số được). */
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
    if (STUBS[spec]) return STUBS[spec];
    if (spec === 'rxjs' || spec.startsWith('rxjs/')) return require(spec);
    if (REAL_CORE.some((re) => re.test(spec))) return load(join(PLATFORM, spec.replace(/^@core\//, 'core/').replace(/^@ui\//, 'ui/') + '.ts'));
    if (spec.startsWith('.')) {
      let target = resolve(dirname(file), `${spec}.ts`);
      if (!existsSync(target)) target = resolve(REAL_DIR, relative(DIR, target));
      return load(target);
    }
    return anything();
  };
  new Function('require', 'module', 'exports', out)(localRequire, m, m.exports);
  return m.exports;
}

const part = (path) => load(join(DIR, ...`${path}.ts`.split('/')));
const AppCommonService = load(join(PLATFORM, 'core', 'services', 'app.common.service.ts')).AppCommonService;
const getAllControlOptions = (form, prefix) => AppCommonService.prototype.getAllControlOptions.call(Object.create(AppCommonService.prototype), form, prefix);

export const model = () => part('e-invoice.model');

// ── Thế giới giả ─────────────────────────────────────────────────────────────
const ok = (data) => rxjs.of({ status: true, data });

/**
 * @param service bảng hàm giả của EInvoiceService (mỗi lời gọi được ghi vào `world.log`).
 * `world.confirm` = câu trả lời của hộp xác nhận (mặc định true); `world.asked` = tiêu đề các hộp đã mở.
 */
export function createWorld(service = {}) {
  const world = {
    log: [], asked: [], toasts: [], closed: [], confirm: true, httpCalls: [], buyerResults: [],
    translate: { instant: (key) => key },
    roleContext: { currentDepartment: 5, accountInfo: { id: 1 } },
    adapter: { mutation: (r) => ({ ok: r?.status === true, message: r?.message ?? '' }), payload: (r) => r?.data },
  };
  world.gSnack = { success: (x) => world.toasts.push(['success', x.title]), warn: (x) => world.toasts.push(['warn', x.title]), error: (x) => world.toasts.push(['error', x.title]) };
  world.dialog = { open: (_cmp, config) => { world.asked.push(config.data.title); return { afterClosed: () => rxjs.of(world.confirm) }; } };
  const base = {
    searchBuyersUrl: 'api/main/EInvoice/SearchBuyers',
    prepareDraft: () => ok(preview()),
    createDraft: () => ok({ invoiceIds: [1] }),
    editDraft: () => ok({ invoiceIds: [1] }),
    editAdjustment: () => ok({ invoiceIds: [1] }),
    validate: () => ok({ issues: [] }),
    detail: () => ok(detail()),
    lookupTaxCode: () => ok({ found: false }),
    loadIdCard: () => ok(null),
    ...service,
  };
  world.service = Object.fromEntries(Object.entries(base).map(([name, value]) => [name, typeof value === 'function' ? (...args) => { world.log.push([name, ...args]); return value(...args); } : value]));
  injected.set(TranslateService, world.translate);
  injected.set(RESPONSE_ADAPTER, world.adapter);
  injected.set(AppClientSettings, { settings: { serverAPI: 'http://api.test' } });
  injected.set(angularCore.DestroyRef, { onDestroy() {} });
  injected.set(angularCore.ChangeDetectorRef, { markForCheck() {} });
  return world;
}

/** Dựng thử (PrepareDraft) tối thiểu. */
export function preview(over = {}) {
  return {
    lines: [], taxSummaries: [], bills: [], totalAmountBeforeTax: 0, totalTaxAmount: 0, totalAmount: 0, amountInWords: '', orderCount: 1, overLimit: false, groupCount: 1,
    buyer: { sourceType: 0, name: 'Khách A' }, paymentMethod: 0, issues: [], ...over,
  };
}

export const line = (lineNo, over = {}) => ({
  lineNo, description: `Phòng ${lineNo}`, itemCode: '', unit: 'đêm', quantity: 1, unitPrice: 100, amountBeforeTax: 100, taxRateType: 1, taxAmount: 10, isDiscountLine: false, sourceCount: 0, ...over,
});

export const bill = (reservationId, over = {}) => ({ reservationId, folioReservationRoomId: null, page: 1, bookingReference: `DP${reservationId}`, folioName: 'A', revenueCount: 1, isEligible: true, issues: [], ...over });

/** Chi tiết nháp (GetById). */
export function detail(over = {}) {
  return {
    id: 12, displayNumber: 'HD12', status: model().EINVOICE_STATUS.Draft, invoiceType: 0, hasTaxAuthorityCode: true, invoiceDate: '2026-12-10', paymentMethod: 0, linesMerged: false, stamp: 's1',
    buyer: { sourceType: 0, name: 'Khách A', address: 'HN' }, buyerPersonalDataCleared: false, needsRecheck: false, bills: [bill(1), bill(2)], items: [line(1), line(2)], taxSummaries: [],
    totalAmountBeforeTax: 200, totalTaxAmount: 20, totalAmount: 220, amountInWords: '', warnings: [], relations: [], relatedInvoiceId: null, relationType: null, ...over,
  };
}

export const blockIssue = { level: 0, code: 'BILL_CHANGED', message: 'bill đã thay đổi' };
export const settle = (ms = 0) => new Promise((r) => setTimeout(r, ms));

const injectorOf = (world) => ({ world, get: () => ({ onDestroy() {} }) });
const dialogRefOf = (world) => ({ close: (v) => world.closed.push(v) });
const ROLES = { CreateDraft: 'create', DeleteDraft: 'delete' };

/** Mở màn chi tiết: `dto.id` vắng = lập mới từ `dto.bills`; có id = nạp GetById. `roles` thay bộ quyền (mặc định có quyền lập + xoá nháp). */
export async function openForm(world, dto = {}, roles = ROLES) {
  const { EInvoiceFormComponent } = part('form/e-invoice-form.component');
  const base = dto.id ? { id: dto.id, supportsPreviewDraft: true } : { bills: [{ reservationId: 1, folioReservationRoomId: null, page: 1 }], context: { maxLinesPerInvoice: 100, maxOrdersPerInvoice: 10 } };
  const dialog = new EInvoiceFormComponent(dialogRefOf(world), { dto: { ...base, ...dto }, roleKey: roles }, injectorOf(world));
  dialog.ngOnInit();
  await settle(10);
  return dialog;
}

export async function openAdjustment(world) {
  const { EInvoiceAdjustmentComponent } = part('adjustment/e-invoice-adjustment.component');
  const dialog = new EInvoiceAdjustmentComponent(dialogRefOf(world), { dto: { id: 20 }, roleKey: ROLES }, injectorOf(world));
  dialog.ngOnInit();
  await settle(5);
  return dialog;
}

// ── Mẫu HTML ─────────────────────────────────────────────────────────────────

/** Vẽ một mẫu của module với `scope`; thân các tab (`ng-template gTab`) được vẽ như phần tử thường. */
export function render(file, scope) {
  const source = readFileSync(join(DIR, ...file.split('/')), 'utf8');
  const flat = file.includes('edit/') ? source.replace(/<ng-template gTab="[^"]*">/g, '<div>').replace(/<\/ng-template>/g, '</div>') : source;
  return renderSource(flat, file, scope);
}

const { CtFormControlBase } = load(join(PLATFORM, 'ui', 'forms', 'ct-form-control-base.ts'));

/** Đúng việc ct-* của lõi làm khi được vẽ / đổi nhãn: `initOptions()` THẬT bật / khoá control theo bộ ô được gắn. */
export function coreInit(options, label = '') {
  if (!options?.form) return;
  CtFormControlBase.prototype.initOptions.call({ options, label, inputName: '' });
}
