// =============================================================================
// _rp-detail-harness.mjs — dựng hộp «Chi tiết phòng» THẬT của «Sơ đồ phòng» trong `node --test`: lớp hộp + ba khối hiển thị (`rd-body`, `rd-reservation-card`, `rd-head-chips`) + hộp buồng phòng thật mở từ nút đầu hộp +
//   `room-plan.links` THẬT (quyền fail-closed, mở hộp có sẵn), RxJS thật. Chỉ lớp nền của hộp (kể cả `copyWithToast`), signal của Angular, dịch vụ máy chủ và MatDialog là giả.
//   `view()` vẽ cả cây mẫu (hộp → khối con) và nối output của khối con về cha — bấm được «Mở đơn», «Thử lại» như trên màn.
//   Tên tệp bắt đầu bằng `_` nên `node --test` không coi là tệp test. `ROOM_PLAN_DIR` = thư mục module khác (thử đột biến trên bản sao).
// =============================================================================

import { createRequire } from 'node:module';
import { existsSync, readFileSync } from 'node:fs';
import { dirname, join, relative, resolve } from 'node:path';
import { APP, ROOT } from './_ts-loader.mjs';
import { DIR, mountHkDialog, renderSource, renderTemplate } from './_rp-harness.mjs';

const REAL_DIR = join(APP, 'features', 'main', 'room-plan');
const require = createRequire(join(ROOT, 'package.json'));
const ts = require('typescript');
export const rxjs = require('rxjs');

const di = new Map();
const decorator = () => () => undefined;
const token = (name) => ({ [name]: function () { /* token DI */ } })[name];
const input = (initial) => {
  let value = initial;
  const read = () => value;
  read.set = (next) => { value = next; };
  return read;
};
input.required = () => input(undefined);

const translateMod = { TranslateService: token('TranslateService') };
const ReservationDetailComponent = token('ReservationDetailComponent');
const ComplaintEditComponent = token('ComplaintEditComponent');
const RoomBlockComponent = token('RoomBlockComponent');   // hộp danh sách khoá của RoomBlock (nút «Khoá phòng…» / «Mở khoá…» ở đầu hộp — dev 2026-12-24)
const housekeepingMod = { HousekeepingService: token('HousekeepingService') };
/** Danh mục quyền theo vai trò: «Controller/Action» → khoá quyền. */
const ROLE_KEYS = { 'Housekeeping/Index': 'hk.index', 'Housekeeping/Update': 'hk.update', 'Reservation/Detail': 'rsv.detail' };
/** Quyền RoomBlock của nút «Khoá phòng…» / «Mở khoá…» — KHÔNG có trong ROLE_KEYS mặc định (fail-closed); ca test nào cần thì thêm vào `w.roleContext.catalog` + `allowActions`. */
export const ROOM_BLOCK_KEYS = { 'RoomBlock/Index': 'rb.index', 'RoomBlock/Create': 'rb.create', 'RoomBlock/Close': 'rb.close' };

let world = null;

class FakeBaseDialog {
  constructor(_injector, _service, dialogRef) {
    const w = world;
    this.fb = { group: () => ({}) };
    this.translate = w.translate;
    this.dialog = w.dialog;
    this.roleContext = w.roleContext;
    this.responseAdapter = { mutation: (res) => ({ ok: res?.status === true, message: res?.message ?? '' }), payload: (res) => res?.data ?? null };
    this.service = w.planService;
    this.cdr = { markForCheck: () => { w.marks += 1; } };
    this.gSnack = w.gSnack;
    this.dialogRef = dialogRef;
  }

  hasRole(key) { return this.roleContext.allowActions.has(key); }

  close(result) { this.dialogRef.close(result); }

  copyWithToast(text) { world.copied.push(text); return Promise.resolve(true); }
}

const STUBS = {
  '@angular/core': {
    Component: decorator, Inject: decorator, ChangeDetectionStrategy: { Eager: 0, OnPush: 1 }, Injector: token('Injector'),
    inject: (key) => di.get(key), input, signal: input, computed: (fn) => () => fn(), output: () => ({ emit: () => undefined }),
  },
  '@angular/material/dialog': { MAT_DIALOG_DATA: 'DATA', MatDialogRef: token('MatDialogRef') },
  '@ngx-translate/core': translateMod,
  '@ui/base/base-dialog-module.component': { BaseDialogModuleComponent: FakeBaseDialog },
  '@ui/base/object-history': { roleKeyOf: (roleContext, controller, action) => roleContext.catalog[`${controller}/${action}`] },
  '../room-plan.service': { RoomPlanService: token('RoomPlanService') },
  '../reservation/reservation.model': { RESERVATION_ROLE_ACTIONS: ['Index', 'Detail', 'Create'] },
  '../reservation/detail/reservation-detail.component': { ReservationDetailComponent },
  // lối tắt dùng chung `features/shared/pms-links` (A-238) nạp THẬT; các import của nó trỏ theo thư mục `shared`
  '../main/reservation/reservation.model': { RESERVATION_ROLE_ACTIONS: ['Index', 'Detail', 'Create'] },
  '../main/complaint/complaint.model': { COMPLAINT_ROLE_ACTIONS: ['Create'] },
  '../main/e-invoice/e-invoice.model': { EINVOICE_ROLE_ACTIONS: ['Index', 'CreateDraft'] },
  '../main/folio/folio.model': { FOLIO_ROLE_ACTIONS: ['Index'] },
  '../../reservation/reservation.model': { RESERVATION_STATUS: { NoShow: 0, Booked: 1, Cancel: 2, Checkin: 3, Checkout: 4 } },
  '../reservation/create/reservation-create-form.component': { ReservationCreateFormComponent: token('ReservationCreateFormComponent') },
  '../room-block/room-block.component': { RoomBlockComponent },
  '../../housekeeping/housekeeping.service': housekeepingMod,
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
    if (spec === 'rxjs' || spec.startsWith('rxjs/')) return require(spec);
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

const detailFile = (name) => load(join(DIR, 'detail', `${name}.ts`));

// ── Dữ liệu ──────────────────────────────────────────────────────────────────

/** Một phòng-đơn của GetRoomDetail (mặc định: đang ở, hai khách). */
export function line(over = {}) {
  return {
    reservationRoomId: 11, reservationId: 91, bookingReference: 'BK-1', partnerName: 'Công ty ABC', ordererFullName: 'Nguyễn Văn A', status: 3, rentalType: 0,
    checkInTime: '2026-03-09T14:00:00', checkOutTime: '2026-03-11T12:00:00', guestNames: ['Nguyễn Văn A', 'Trần Thị B'], needsReassign: false, ...over,
  };
}

/** Bản đọc chi tiết phòng 201 (mặc định: trống bẩn, không đơn, không khoá). */
export function detail(over = {}) {
  return {
    id: 201, code: '201', roomTypeName: 'Deluxe', zoneName: 'Khu A', floorName: 'Tầng 2', status: 0, displayStatus: 4, housekeepingStatus: 0, housekeepingNote: 'Thay ga',
    housekeepingUpdatedAt: '2026-03-10T07:50:00', arrivalToday: false, outOfSetReason: null, advancedNoteNames: ['VIP'], reservations: [], block: null, ...over,
  };
}

// ── Vẽ ───────────────────────────────────────────────────────────────────────

const run = (handler, scope, event) => new Function('__s', '$event', `with (__s) { ${handler}; }`)(scope, event);

/** Dựng khối con THẬT từ phần tử của mẫu cha: đổ input, nối output về handler của cha. */
function mount(Type, element) {
  const child = new Type();
  for (const [name, value] of Object.entries(element.inputs)) if (typeof child[name]?.set === 'function') child[name].set(value);
  for (const [name, handler] of Object.entries(element.outputs)) if (child[name]) child[name].emit = (event) => run(handler, element.scope, event);
  return child;
}

/** Vẽ cả hộp như trên màn tại thời điểm gọi. */
function renderDialog(comp) {
  const { RdBodyComponent } = detailFile('rd-body.component');
  const { RdReservationCardComponent } = detailFile('rd-reservation-card.component');
  const { RdHeadChipsComponent } = detailFile('rd-head-chips.component');
  const root = renderTemplate('detail/room-plan-room-detail.component.html', comp);
  const header = root.find((e) => e.name === 'g-dialog-header');
  const chipsEl = root.find((e) => e.name === 'app-rd-head-chips');
  let chips = null;
  let pill = null;
  if (chipsEl) {
    const part = mount(RdHeadChipsComponent, chipsEl);
    const source = /template: `([\s\S]*?)`,/.exec(readFileSync(join(DIR, 'detail', 'rd-head-chips.component.ts'), 'utf8'))[1];
    const elements = renderSource(source, 'rd-head-chips.html', part);
    chips = elements.flatMap((e) => e.text);
    pill = elements.find((e) => String(e.inputs.class).startsWith('rp-chip'))?.inputs.class ?? null;
  }
  const body = mount(RdBodyComponent, root.find((e) => e.name === 'app-rd-body'));
  const nodes = renderTemplate('detail/rd-body.component.html', body);
  const cards = nodes.filter((e) => e.name === 'app-rd-reservation-card').map((element) => {
    const part = mount(RdReservationCardComponent, element);
    const inner = renderTemplate('detail/rd-reservation-card.component.html', part);
    const openButton = inner.find((e) => e.name === 'g-button' && e.cls.includes('rdc__open'));
    const copyButton = inner.find((e) => e.name === 'g-button' && e.attrs.icon === 'content_copy');
    const infoElement = inner.find((e) => e.name === 'ct-info');
    return {
      part, element, text: inner.flatMap((e) => e.text), info: infoElement.inputs.options, infoElement,
      copy: () => run(copyButton.outputs.click, copyButton.scope),
      canOpen: !!openButton, open: () => run(openButton.outputs.click, openButton.scope),
    };
  });
  const error = nodes.find((e) => e.name === 'g-error-state');
  const shown = (header.inputs.actions ?? []).filter((a) => a.show ?? true);
  return {
    root, header, chips, pill, nodes, cards,
    title: header.inputs.title,
    button: shown[0] ?? null,
    actions: shown,
    footerButtons: root.filter((e) => e.name === 'g-button'),
    skeletons: nodes.filter((e) => e.name === 'g-skeleton').length,
    progress: nodes.some((e) => e.name === 'mat-progress-bar'),
    progressBar: nodes.find((e) => e.name === 'mat-progress-bar') ?? null,
    busy: !!nodes.find((e) => e.cls.includes('rd')).inputs['rd--busy'],
    columns: nodes.filter((e) => e.cls.includes('rd__col')),
    lock: nodes.find((e) => e.cls.includes('rd__block')) ?? null,
    outOfSetNote: nodes.find((e) => e.cls.includes('g-note--warn')) ?? null,
    empty: nodes.find((e) => e.name === 'g-empty-state') ?? null,
    error: error ? { title: error.attrs.title, description: error.inputs.description, retryLabel: error.attrs.retryLabel, retry: () => run(error.outputs.retry, error.scope) } : null,
    text: nodes.flatMap((e) => e.text),
    options: nodes.filter((e) => e.name === 'ct-info').flatMap((e) => e.inputs.options ?? []),
  };
}

// ── Mở hộp ───────────────────────────────────────────────────────────────────

const ok = (data) => rxjs.of({ status: true, data });

/**
 * Mở hộp THẬT của phòng 201.
 * @param dto bản đọc máy chủ trả (mặc định `detail()`).
 * @param setup chỉnh `w` TRƯỚC khi hộp mở (`w.answer` = lượt đọc, `w.roleContext.allowActions`, `w.roleContext.catalog`).
 * @returns { comp, w, view } — `w.requests` mọi lượt đọc, `w.closed` mỗi lần hộp tự đóng, `w.dialogs` hộp con đã mở, `w.changed` số lần báo màn cha.
 */
export function openDetail(dto = detail(), setup = () => undefined) {
  const w = {
    dto, marks: 0, requests: [], closed: [], dialogs: [], changed: 0, copied: [], updates: [], written: [], snacks: [],
    translate: { instant: (key, params) => (params ? `${key} ${JSON.stringify(params)}` : key) },
    roleContext: { currentDepartment: 5, accountInfo: { id: 1 }, catalog: { ...ROLE_KEYS }, allowActions: new Set(Object.values(ROLE_KEYS)), changed$: new rxjs.Subject() },
  };
  const snack = (kind) => (c) => { w.snacks.push({ kind, title: c.title }); };
  w.gSnack = { success: snack('success'), info: snack('info'), warn: snack('warn'), error: snack('error') };
  // Update của module Housekeeping: ghi vào bản đọc của hộp Chi tiết để lượt đọc lại thấy giá trị mới.
  w.housekeeping = {
    update: (body) => {
      w.updates.push({ ...body });
      w.dto = { ...w.dto, housekeepingStatus: body.housekeepingStatus, housekeepingNote: body.housekeepingNote };
      return ok({ roomId: body.roomId, resultCode: 'OK', housekeepingStatus: body.housekeepingStatus });
    },
  };
  w.answer = () => ok(w.dto);
  w.planService = { getRoomDetail: (id) => { w.requests.push(id); return w.answer(id); } };
  w.dialog = {
    open: (component, config) => {
      const closed = new rxjs.Subject();
      const ref = { component, data: config.data, closed, afterClosed: () => closed };
      w.dialogs.push(ref);
      return ref;
    },
  };
  setup(w);
  world = w;
  di.set(translateMod.TranslateService, w.translate);
  const { RoomPlanRoomDetailComponent } = detailFile('room-plan-room-detail.component');
  // nạp hộp của module đích đồng bộ (ứng dụng nạp bằng `import()`)
  const { PMS_LOADERS } = load(join(APP, 'features', 'shared', 'pms-links.ts'));
  const now = (component) => () => ({ then: (done) => done(component) });
  PMS_LOADERS.reservation = now(ReservationDetailComponent);
  PMS_LOADERS.complaint = now(ComplaintEditComponent);
  const data = { id: 201, code: '201', modulePrefix: 'room-plan', moduleName: 'RoomPlan', roleKey: {}, onChanged: () => { w.changed += 1; }, onWritten: (row) => { w.written.push(row); } };
  const comp = new RoomPlanRoomDetailComponent({ close: (r) => w.closed.push(r ?? null) }, data, { get: (key) => (key === housekeepingMod.HousekeepingService ? w.housekeeping : undefined) });
  comp.ngOnInit();
  const view = () => { world = w; return renderDialog(comp); };
  return { comp, w, view };
}

/** Lớp hộp buồng phòng THẬT mà hộp Chi tiết mở (cùng bộ nạp với hộp Chi tiết). */
export const hkDialogClass = () => load(join(DIR, 'parts', 'room-plan-hk-dialog.component.ts')).RoomPlanHkDialogComponent;

/** Dựng component hộp buồng phòng cho hộp con đã mở. */
export const mountHk = (w, ref, extra = {}) => mountHkDialog({ translate: w.translate, gSnack: w.gSnack, roleContext: w.roleContext, ...extra }, ref);

export { ComplaintEditComponent, ReservationDetailComponent, RoomBlockComponent };
