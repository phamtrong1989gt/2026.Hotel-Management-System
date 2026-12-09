// =============================================================================
// _rsv-create-harness.mjs — dựng hộp «Tạo đơn» THẬT của Đặt phòng trong `node --test`: FormGroup / Validators THẬT của Angular, RxJS thật, hàm thật của module;
//   chỉ lớp nền của hộp, dịch vụ máy chủ, hộp thoại là giả (khuôn `_rp-create-harness.mjs`). Máy chủ giả trả NGAY (đồng bộ) trừ khi test cấp Subject (`w.stock` / `w.contextAnswer`).
//   Tên tệp bắt đầu bằng `_` nên `node --test` không coi là tệp test. `RESERVATION_FE_DIR` = thư mục module khác (thử đột biến trên bản sao).
// =============================================================================

import { createRequire } from 'node:module';
import { existsSync, readFileSync } from 'node:fs';
import { dirname, join, relative, resolve } from 'node:path';
import { APP, ROOT } from './_ts-loader.mjs';

const REAL_DIR = join(APP, 'features', 'main', 'reservation');
const DIR = process.env.RESERVATION_FE_DIR || REAL_DIR;
const CORE = join(ROOT, '..', '..', '..', '0.Core', 'src', 'Core', 'FE', 'platform', 'core');

const require = createRequire(join(ROOT, 'package.json'));
const ts = require('typescript');
export const rxjs = require('rxjs');
await import('@angular/compiler');
const forms = await import('@angular/forms');

const decorator = () => () => undefined;
const token = (diName) => ({ diName });

class FakeBaseDialog {
  constructor(injector, _service, dialogRef) {
    const w = injector.world;
    this.fb = new forms.FormBuilder();
    this.appCommon = { getAllControlOptions: (form) => Object.fromEntries(Object.keys(form.controls).map((key) => [key, { key, form }])) };
    this.translate = w.translate;
    this.dialog = w.dialog;
    this.roleContext = w.roleContext;
    this.responseAdapter = { mutation: (res) => ({ ok: res?.status === true, message: res?.message ?? '' }), payload: (res) => res?.data ?? null };
    this.service = w.service;
    this.cdr = { markForCheck: () => undefined, detectChanges: () => undefined };
    this.dialogRef = dialogRef;
  }

  initFormWithDto() { this.controlOptions = this.appCommon.getAllControlOptions(this.form); }

  hasRole(key) { return this.roleContext.roles.has(key); }
}

const storage = new Map();
const STUBS = {
  '@angular/core': { Component: decorator, Inject: decorator, ChangeDetectionStrategy: { Eager: 0, OnPush: 1 }, ElementRef: token('ElementRef'), Injector: token('Injector') },
  '@angular/material/dialog': { MAT_DIALOG_DATA: 'DATA', MatDialogRef: token('MatDialogRef') },
  '@ui/base/base-dialog-module.component': { BaseDialogModuleComponent: FakeBaseDialog },
  '@ui/dialogs/unsaved-changes/unsaved-changes.guard': { UNSAVED_CHANGES_DIALOG_ID: 'g-unsaved-changes' },
  '@core/storage/ns-storage': { appSessionStorage: { getItem: (k) => storage.get(k) ?? null, setItem: (k, v) => storage.set(k, v), removeItem: (k) => storage.delete(k) } },
  '../reservation.service': { ReservationService: token('ReservationService') },
  '../reservation.write-base': { revealInvalidFields: async () => undefined },
  './reservation-manual-price-dialog.component': { ReservationManualPriceDialogComponent: token('Manual') },
};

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

const modules = new Map();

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
    if (spec === '@angular/forms') return forms;
    if (spec === 'rxjs' || spec.startsWith('rxjs/')) return require(spec);
    if (spec === '@core/utils/server-field-error.util') return load(join(CORE, 'utils', 'server-field-error.util.ts'));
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

export const ok = (data) => rxjs.of({ status: true, data });
let accounts = 500;

export const STOCKS = [
  { roomTypeId: 5, roomTypeName: 'Deluxe', guestNumber: 2, total: 4, available: 3, nights: [] },
  { roomTypeId: 6, roomTypeName: 'Suite', guestNumber: 4, total: 2, available: 2, nights: [] },
];

export const CONTEXT = {
  systemDate: '2026-12-30T00:00:00', checkInTimeStandard: '14:00', checkOutTimeStandard: '12:00', maxRoomsPerReservation: 3, hasRoomDayBinding: true, hasRoomHourBinding: true,
  payments: [{ id: 1, name: 'Tiền mặt', code: 'TIEN_MAT' }], bookingStatuses: [], depositServices: [], defaultDepositServiceId: null,
  defaultPartner: { id: 3, name: 'Khách lẻ', partnerGroupId: 2, partnerGroupName: 'Lẻ' },
};

/**
 * Mở hộp THẬT.
 * @param setup chỉnh `world` TRƯỚC khi hộp mở: `w.contextAnswer` (Observable), `w.stock` (hàm trả Observable cho mỗi lượt tải tồn), `w.ready` (kết quả nạp trước của danh sách).
 * @returns { comp, w, focused } — `focused` = mỗi lần hộp xin cuộn / đặt con trỏ [selector, focus].
 */
export function openReservationCreate(setup = () => undefined) {
  const w = { contextAnswer: null, stock: null, ready: undefined, stockCalls: 0 };
  w.translate = { instant: (k) => k, currentLang: 'vi' };
  w.dialog = { getDialogById: () => undefined, open: () => ({ afterClosed: () => rxjs.of(undefined) }) };
  w.roleContext = { currentDepartment: 5, accountInfo: { id: ++accounts }, categoryData: {}, roles: new Set(['create']) };
  w.service = {
    partnerSearchUrl: 'p', partnerGroupSearchUrl: 'g',
    formContext: () => w.contextAnswer ?? ok({ ...CONTEXT }),
    partnerGroups: () => ok([{ id: 2, name: 'Lẻ' }]),
    partners: () => ok([]),
    searchCustomers: () => ok([]),
    availability: () => { w.stockCalls += 1; return w.stock ? w.stock() : ok(STOCKS); },
    priceQuote: () => ok({ nights: [{ date: '2026-12-30', price: 500000, isNET: true }] }),
  };
  setup(w);
  const { ReservationCreateFormComponent } = load(join(DIR, 'create', 'reservation-create-form.component.ts'));
  const data = { modulePrefix: 'reservation', moduleName: 'Reservation', roleKey: { Create: 'create', SetManualPrice: 'manual' }, ready: w.ready };
  const injector = { world: w, get: () => ({ nativeElement: { querySelector: () => null } }) };
  const comp = new ReservationCreateFormComponent({ close: () => undefined }, data, injector);
  const focused = [];
  comp.focusAt = (selector, focus) => focused.push([selector, focus]);
  comp.ngOnInit();
  return { comp, w, focused };
}
