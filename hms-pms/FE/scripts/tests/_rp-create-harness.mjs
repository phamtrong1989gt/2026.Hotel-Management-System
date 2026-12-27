// =============================================================================
// _rp-create-harness.mjs — dựng hộp «Tạo đơn» THẬT của «Sơ đồ phòng» trong `node --test`: FormGroup / Validators THẬT của Angular, RxJS thật, hàm thật của «Thêm mới»;
//   chỉ lớp nền của hộp, dịch vụ máy chủ, hộp thoại và thông báo là giả. Máy chủ giả trả NGAY (đồng bộ) nên sau `openCreate()` hộp đã nạp, kiểm phòng và tra giá xong.
//   Tên tệp bắt đầu bằng `_` nên `node --test` không coi là tệp test. `ROOM_PLAN_DIR` = thư mục module khác (thử đột biến trên bản sao).
// =============================================================================

import { createRequire } from 'node:module';
import { existsSync, readFileSync } from 'node:fs';
import { dirname, join, relative, resolve } from 'node:path';
import { APP, ROOT } from './_ts-loader.mjs';

const REAL_DIR = join(APP, 'features', 'main', 'room-plan');
const DIR = process.env.ROOM_PLAN_DIR || REAL_DIR;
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
    this.gSnack = w.gSnack;
    this.roleContext = w.roleContext;
    this.responseAdapter = { mutation: (res) => ({ ok: res?.status === true, message: res?.message ?? '' }), payload: (res) => res?.data ?? null };
    this.service = w.planService;
    this.cdr = { markForCheck: () => undefined, detectChanges: () => undefined };
    this.dialogRef = dialogRef;
  }

  hasRole(key) { return this.roleContext.roles.has(key); }

  close(input) { this.dialogRef.close(input); }
}

const storage = new Map();
const STUBS = {
  '@angular/core': { Component: decorator, Inject: decorator, ChangeDetectionStrategy: { Eager: 0, OnPush: 1 }, ElementRef: token('ElementRef'), Injector: token('Injector') },
  '@angular/material/dialog': { MAT_DIALOG_DATA: 'DATA', MatDialogRef: token('MatDialogRef') },
  '@ui/base/base-dialog-module.component': { BaseDialogModuleComponent: FakeBaseDialog },
  '@ui/dialogs/unsaved-changes/unsaved-changes.guard': {
    UNSAVED_CHANGES_DIALOG_ID: 'g-unsaved-changes',
    confirmDiscard: (dialog) => { dialog.asked += 1; return rxjs.of(dialog.discard); },
  },
  '@core/storage/ns-storage': { appSessionStorage: { getItem: (k) => storage.get(k) ?? null, setItem: (k, v) => storage.set(k, v), removeItem: (k) => storage.delete(k) } },
  '../../reservation/reservation.service': { ReservationService: token('ReservationService') },
  '../room-plan.service': { RoomPlanService: token('RoomPlanService') },
  '../room-plan.links': { reservationRoleKey: () => ({ SetManualPrice: 'manual', Create: 'create' }) },
  '../../reservation/reservation.write-base': { revealInvalidFields: async () => undefined },
  '../../reservation/create/reservation-manual-price-dialog.component': { ReservationManualPriceDialogComponent: token('Manual') },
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

const ok = (data) => rxjs.of({ status: true, data });
let accounts = 100;

/**
 * Mở hộp THẬT cho hai phòng (Id 9 = mã 201, Id 3 = mã 202), 2 đêm từ ngày hệ thống 10/03/2026.
 * @param setup chỉnh `world` TRƯỚC khi hộp mở (công tắc lỗi: `fail.context`, `fail.check`).
 * @returns { comp, w, closed } — `closed` = mỗi lần hộp bị đóng (giá trị trả về).
 */
/** Các hộp đã mở mà chưa huỷ — xem `destroyOpened()`. */
const opened = new Set();

/**
 * Huỷ mọi hộp các ca trước để lại. PHẢI gọi trước khi bật đồng hồ giả: nhịp gộp 400 ms của RxJS là một `setInterval` THẬT; nó nổ lúc `clearInterval` đang là bản
 * giả thì lệnh huỷ không tới hẹn giờ thật ⇒ hẹn giờ lặp mãi, tiến trình test không bao giờ thoát (chỉ gặp khi máy bận).
 */
export function destroyOpened() {
  for (const comp of opened) comp.ngOnDestroy();
  opened.clear();
}

export function openCreate(setup = () => undefined) {
  const w = {
    fail: { context: false, check: false },
    taken: new Set(),
    holdQuote: null,
    createAnswer: null,
    checkAnswer: null,
    contextAnswer: null,
    nightPrice: 500000,
    // `check` = số lần gọi CheckRooms; `checks` = từng truy vấn; `calls` = thứ tự CheckRooms / Create ([loại, nội dung]) để thử «kiểm trên đúng khung TRƯỚC khi gửi».
    log: { create: [], check: 0, checks: [], calls: [] },
    conflictWhen: null,   // (truy vấn, id phòng) => true ⇒ phòng đó KHÔNG đặt được ở khung này (đổi theo khung giờ)
    created: [],
    conflicts: 0,
    snacks: [],
  };
  w.translate = { instant: (k, p) => (p && Object.values(p).some((v) => v !== undefined && v !== '') ? `${k} ${JSON.stringify(p)}` : k) };
  w.gSnack = { success: (s) => w.snacks.push(['success', s]), warn: (s) => w.snacks.push(['warn', s]), error: (s) => w.snacks.push(['error', s]) };
  w.dialog = { asked: 0, discard: false, getDialogById: () => undefined, open: () => ({ afterClosed: () => rxjs.of(undefined) }) };
  w.roleContext = { currentDepartment: 5, accountInfo: { id: ++accounts }, categoryData: {}, roles: new Set(['manual', 'create', 'add']) };
  const context = {
    systemDate: '2026-03-10T00:00:00', timeMarks: { systemDate: '2026-03-10T00:00:00', serverNow: '2026-03-10T09:41:00', actualDefault: '2026-03-10T09:41:00', checkInDefault: '2026-03-10T09:41:00', actualMin: '2026-03-10T00:00:00', actualMax: '2026-03-10T09:41:00', businessNow: '2026-03-10T09:41:00', limit: '2026-03-10T23:59:00', clockBehind: false, clockPast: false }, checkInTimeStandard: '14:00', checkOutTimeStandard: '12:00', maxRoomsPerReservation: 10, hasRoomDayBinding: true,
    payments: [{ id: 1, name: 'Tiền mặt', code: 'TIEN_MAT' }], bookingStatuses: [], depositServices: [], defaultDepositServiceId: null,
    defaultPartner: { id: 3, name: 'Khách lẻ', partnerGroupId: 2, partnerGroupName: 'Lẻ' },
  };
  w.reservations = {
    partnerSearchUrl: 'p', partnerGroupSearchUrl: 'g',
    formContext: () => (w.fail.context ? rxjs.throwError(() => new Error('net')) : w.contextAnswer ?? ok(context)),
    partnerGroups: () => ok([{ id: 2, name: 'Lẻ' }, { id: 4, name: 'OTA' }]),
    partners: () => ok([]),
    priceQuote: () => w.holdQuote ?? ok({ nights: [{ date: '2026-03-10', price: w.nightPrice, isNET: true }, { date: '2026-03-11', price: w.nightPrice, isNET: true }] }),
    searchCustomers: () => ok([]),
  };
  w.planService = {
    checkRooms: (q) => {
      w.log.check += 1;
      w.log.checks.push({ ...q });
      w.log.calls.push(['check', { ...q }]);
      if (w.fail.check) return rxjs.throwError(() => new Error('net'));
      if (w.checkAnswer) return w.checkAnswer;
      return ok(q.roomIds.map((id) => ({ roomId: id, code: id === 9 ? '201' : '202', guestNumber: 2, bookable: !w.taken.has(id) && !w.conflictWhen?.(q, id), message: `Phòng ${id} đã có đơn`, reasonCode: 'ERR-ROOM', roomTypeId: 5, roomTypeName: 'Deluxe' })));
    },
    createReservation: (body) => {
      w.log.create.push(body);
      w.log.calls.push(['create', body]);
      return w.createAnswer ? w.createAnswer(body) : ok({ reservationId: 77, bookingReference: 'BK-1', resultCode: 'OK', warnings: [] });
    },
  };
  const data = {
    rooms: [{ id: 9, code: '201', roomTypeName: 'Deluxe' }, { id: 3, code: '202', roomTypeName: 'Deluxe' }],
    firstDay: '2026-03-10', lastDay: '2026-03-11', systemDate: '2026-03-10', modulePrefix: 'room-plan', moduleName: 'RoomPlan', roleKey: { CreateReservation: 'add' },
    onCreated: (...args) => w.created.push(args),
    onRoomConflict: () => { w.conflicts += 1; },
  };
  w.data = data;      // ca test chỉnh được dữ liệu mở hộp (ngữ cảnh của TRANG) và ngữ cảnh của HỘP trước khi hộp dựng
  w.context = context;
  setup(w);
  const closed = [];
  const { RoomPlanCreateComponent } = load(join(DIR, 'create', 'room-plan-create.component.ts'));
  const injector = { world: w, get: (t) => (t?.diName === 'ReservationService' ? w.reservations : { nativeElement: {} }) };
  const comp = new RoomPlanCreateComponent({ close: (r) => closed.push(r ?? null) }, data, injector);
  comp.ngOnInit();
  opened.add(comp);
  return { comp, w, closed };
}

/**
 * Các lần chờ (`RequestIntent`) đang giữ trong kho trình duyệt giả của hộp ĐANG MỞ trong `w` (khoá theo tài khoản + khách sạn của ca test): rỗng = chưa có mã nào đang chờ kết quả.
 * Dùng để khẳng định «mã yêu cầu chỉ sinh khi THẬT SỰ gửi» (lessons #22) bằng SỐ LƯỢNG, không bằng /\S/.
 */
export function pendingOf(w) {
  const raw = storage.get(`room-plan:pending:${w.roleContext.accountInfo.id}:${w.roleContext.currentDepartment}:create`);
  return raw ? JSON.parse(raw) : [];
}

/** Gõ người đặt như lễ tân (ô thành đã sửa) — đủ để lệnh hợp lệ. */
export function typeOrderer(comp, name = 'Nguyễn Văn A') {
  for (const [field, value] of [['ordererFullName', name], ['ordererPhone', '0903111222']]) {
    comp.form.get(field).setValue(value);
    comp.form.get(field).markAsDirty();
  }
}
