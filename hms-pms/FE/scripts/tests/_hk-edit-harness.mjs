// =============================================================================
// _hk-edit-harness.mjs — chạy hộp sửa MỘT phòng của màn Buồng phòng (M1) bằng MÃ THẬT trong `node --test`: lớp hộp + mẫu .html của module, lớp nền hộp / chân hộp / luồng lưu / adapter / service nền của LÕI,
// form thật của Angular. Chỉ giả: DI, HTTP và MÁY CHỦ. Máy chủ giả làm như BE:
//   · GetById: không còn / ngừng sử dụng ⇒ `status: false` «Dữ liệu không tồn tại»;
//   · Update (`HousekeepingService.Update` + `HousekeepingRules.Decide`): thiếu phòng / trạng thái / giá trị mong đợi ⇒ 400; ghi chú cắt đầu cuối, rỗng = null; KHÔNG ĐỔI trước; ERR-STATE CHỈ khi lệnh ĐỔI trạng thái
//     mà trạng thái đang lưu khác mong đợi — ghi chú KHÔNG được so với gì cả.
// `openDialog` mở hộp đúng như `BaseMainModuleComponent.openEditDialog` (`command: null`); `press(nhãn)` bấm nút được vẽ ở chân hộp của lõi.
// Tên tệp bắt đầu bằng `_` nên `node --test` không coi là tệp test. `HOUSEKEEPING_FE_DIR` = thư mục module khác (thử đột biến trên bản sao).
// =============================================================================

import { createRequire } from 'node:module';
import { existsSync, readFileSync } from 'node:fs';
import { dirname, join, relative, resolve } from 'node:path';
import { pathToFileURL } from 'node:url';
import { APP, ROOT } from './_ts-loader.mjs';
import { fire, renderSource } from './_rp-harness.mjs';

const REAL_DIR = join(APP, 'features', 'main', 'housekeeping');
export const DIR = process.env.HOUSEKEEPING_FE_DIR || REAL_DIR;
const PLATFORM = join(ROOT, '..', '..', '..', '0.Core', 'src', 'Core', 'FE', 'platform');

const require = createRequire(join(ROOT, 'package.json'));
const ts = require('typescript');
const rxjs = require('rxjs');
await import(pathToFileURL(require.resolve('@angular/compiler')).href);
const forms = await import(pathToFileURL(require.resolve('@angular/forms')).href);

export const DIRTY = 0;
export const CLEANING = 1;
export const CLEAN = 2;
export const INSPECTED = 3;
export const ROOM = 101;

// ── Nạp mã thật ──────────────────────────────────────────────────────────────

const decorator = () => () => undefined;
/** Token DI giả (lớp rỗng có tên). */
const token = (name) => ({ [name]: class {} })[name];

export const T = Object.fromEntries(['Router', 'SettingsService', 'AppCommonService', 'RoleContextService', 'AppStorageService', 'MatDialog', 'MatDialogRef', 'MatSnackBar', 'GSnackbarService',
  'ChangeDetectorRef', 'ElementRef', 'DestroyRef', 'TranslateService', 'SyncService', 'SurfacedHttpErrors'].map((n) => [n, token(n)]));

let injections = new Map();
class InjectionToken { constructor(name) { this.name = name; } }

class FakeHttpContext {
  values = new Map();
  set(key, value) { this.values.set(key, value); return this; }
  get(key) { return this.values.get(key) ?? false; }
}

/** `import` của mã nguồn → tệp THẬT của lõi (còn lại giả hoặc «gì cũng được»). */
const REAL_CORE = {
  '@ui/base/base-dialog-module.component': 'ui/base/base-dialog-module.component.ts',
  '@ui/dialogs/dialog-footer/dialog-footer.component': 'ui/dialogs/dialog-footer/dialog-footer.component.ts',
  '@ui/dialogs/dialog-save-flow/dialog-save-flow': 'ui/dialogs/dialog-save-flow/dialog-save-flow.ts',
  '@ui/dialogs/dialog-save-flow/dialog-save-flow.factory': 'ui/dialogs/dialog-save-flow/dialog-save-flow.factory.ts',
  '@core/utils/server-field-error.util': 'core/utils/server-field-error.util.ts',
  '@core/base/response-adapter': 'core/base/response-adapter.ts',
  '@core/base/base-crud.service': 'core/base/base-crud.service.ts',
};

const STUBS = {
  '@angular/core': {
    Component: decorator, Injectable: decorator, Inject: decorator, Input: decorator, Injector: class {}, InjectionToken,
    ChangeDetectionStrategy: { Eager: 1, OnPush: 0 }, ChangeDetectorRef: T.ChangeDetectorRef, ElementRef: T.ElementRef, DestroyRef: T.DestroyRef,
    inject: (key) => injections.get(key) ?? null,
    signal: (value) => () => value,
  },
  '@angular/core/rxjs-interop': { takeUntilDestroyed: () => (source) => source },
  '@angular/forms': forms,
  '@angular/common/http': { HttpClient: class {}, HttpContext: FakeHttpContext },
  '@angular/material/dialog': { MatDialog: T.MatDialog, MatDialogRef: T.MatDialogRef, MAT_DIALOG_DATA: 'DATA', MatDialogState: { OPEN: 0 } },
  '@angular/material/snack-bar': { MatSnackBar: T.MatSnackBar },
  '@angular/router': { Router: T.Router },
  '@ngx-translate/core': { TranslateService: T.TranslateService },
  '@core/services/settings.service': { SettingsService: T.SettingsService, AppClientSettings: class {} },
  '@core/services/app.common.service': { AppCommonService: T.AppCommonService },
  '@core/services/role-context.service': { RoleContextService: T.RoleContextService },
  '@core/services/app.storage.service': { AppStorageService: T.AppStorageService },
  '@core/services/sync.service': { SyncService: T.SyncService },
  '@core/services/app.check-role': { CheckRolesDirective: { allowed: (role, allowed) => !role || (allowed ?? []).includes(role) } },
  '@core/services/token-refresh.service': { sessionErrorCode: () => '' },
  '@core/http/error.interceptor': { RAW_ERROR: 'RAW_ERROR', INLINE_FORBIDDEN_CODES: 'INLINE_FORBIDDEN_CODES' },
  '@core/http/error-notifier': { SurfacedHttpErrors: T.SurfacedHttpErrors },
  '@ui/feedback/g-snackbar/g-snackbar.service': { GSnackbarService: T.GSnackbarService },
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
    if (REAL_CORE[spec]) return load(join(PLATFORM, REAL_CORE[spec]));
    if (spec.startsWith('.')) {
      let target = resolve(dirname(file), `${spec}.ts`);
      if (!existsSync(target)) target = resolve(REAL_DIR, relative(DIR, target));   // bản sao thử đột biến: import ra ngoài module lấy tệp thật
      return load(target);
    }
    if (spec === 'rxjs' || spec.startsWith('rxjs/')) return require(spec);
    return anything();
  };
  new Function('require', 'module', 'exports', out)(localRequire, m, m.exports);
  return m.exports;
}

// ── Máy chủ giả + HTTP giả ───────────────────────────────────────────────────

const trimmed = (text) => (typeof text === 'string' && text.trim() !== '' ? text.trim() : null);

function fakeServer(initial) {
  const server = {
    room: { id: ROOM, code: '101', status: true, housekeepingStatus: DIRTY, housekeepingNote: null, ...initial },
    gets: 0,
    writes: [],        // thân mọi lệnh Update đã tới máy chủ
    failGet: false,    // GetById mất mạng
    holdGet: false,    // giữ GetById tới khi `releaseGet()`
    held: [],
    /** Nhả lượt đọc thứ `index` đang chờ (mặc định lượt cũ nhất; số khác = phản hồi về sai thứ tự). */
    releaseGet(index = 0) { const [run] = server.held.splice(index, 1); if (!run) throw new Error('không có lượt đọc nào đang chờ'); run(); },
    /** Người khác (hoặc hệ thống) đổi phòng. */
    other(change) { Object.assign(server.room, change); },
    get stored() { return [server.room.housekeepingStatus, server.room.housekeepingNote]; },
  };

  server.getById = () => new rxjs.Observable((sub) => {
    const run = () => {
      server.gets += 1;
      if (server.failGet) { sub.error({ status: 0 }); return; }
      const r = server.room;
      sub.next(r.status
        ? { status: true, data: { id: r.id, code: r.code, status: r.status, housekeepingStatus: r.housekeepingStatus, housekeepingNote: r.housekeepingNote, advancedNoteNames: [] } }
        : { status: false, message: 'Dữ liệu không tồn tại' });
      sub.complete();
    };
    if (server.holdGet) server.held.push(run); else run();
  });

  server.update = (body) => new rxjs.Observable((sub) => {
    server.writes.push({ ...body });
    const { roomId, housekeepingStatus: target, expectedHousekeepingStatus: expected } = body;
    if (roomId == null || target == null || expected == null) { sub.error({ status: 400 }); return; }
    const room = server.room;
    const note = trimmed(body.housekeepingNote);
    const snapshot = (resultCode) => ({ roomId: room.id, resultCode, housekeepingStatus: room.housekeepingStatus, housekeepingNote: room.housekeepingNote });
    const reply = (status, resultCode, message) => { sub.next({ status, message, data: snapshot(resultCode) }); sub.complete(); };
    if (!room.status) return reply(false, 'ROOM_INACTIVE', 'Phòng đã ngừng sử dụng, không cập nhật được');
    const statusChanges = target !== room.housekeepingStatus;
    if (!statusChanges && trimmed(room.housekeepingNote) === note) return reply(true, 'NO_CHANGE', 'Không có thay đổi');
    if (statusChanges && room.housekeepingStatus !== expected) return reply(false, 'ERR-STATE', 'ERR-STATE');
    room.housekeepingStatus = target;
    room.housekeepingNote = note;
    return reply(true, 'OK', '');
  });

  return server;
}

/** HTTP giả: lỗi đi qua như chuỗi interceptor của lõi (đã báo toast, ném CHUỖI). */
function fakeHttp(server, toasts, surfaced) {
  const through = (call$) => call$.pipe(rxjs.catchError(() => rxjs.throwError(() => {
    toasts.push(['http', 'core.toast']);
    surfaced.last = 'http-error';
    return 'http-error';
  })));
  return {
    get: () => through(server.getById()),
    post: (_url, body) => through(server.update(body)),
  };
}

// ── Mở hộp ───────────────────────────────────────────────────────────────────

const HTML = () => readFileSync(join(DIR, 'edit', 'housekeeping-edit.component.html'), 'utf8');
const FOOTER_HTML = readFileSync(join(PLATFORM, 'ui', 'dialogs', 'dialog-footer', 'dialog-footer.component.html'), 'utf8');

/** Chờ mọi việc bất đồng bộ đang xếp hàng. */
export const settle = () => new Promise((done) => setTimeout(done, 0));

/**
 * Mở M1 từ một dòng lưới. `room` = phòng ở máy chủ; `row` = dòng lưới đang hiện (mặc định = máy chủ); `before(server)` chạy trước khi hộp đọc chi tiết.
 */
export async function openDialog({ room = {}, row = {}, before = () => undefined } = {}) {
  const server = fakeServer(room);
  before(server);
  const toasts = [];
  const surfaced = { last: null, consume(err) { const hit = err === this.last; this.last = null; return hit; } };
  const changed$ = new rxjs.Subject();
  const roleContext = { currentDepartment: 1, accountInfo: { id: 7 }, categoryData: { housekeepingStatuses: [] }, allowActions: ['index', 'update'], changed$ };
  const translate = { instant: (key) => key, get: () => rxjs.of({ base: { 'msg-not-data': 'base.msg-not-data' } }) };
  const gSnack = Object.fromEntries(['success', 'info', 'warn', 'error'].map((k) => [k, (c) => toasts.push([k, c.title])]));
  gSnack.open = (c) => toasts.push([c.status, c.title]);
  const appCommon = { getAllControlOptions: () => ({}), getControlOptionsByName: () => ({}), getHeaders: (params) => ({ params }) };
  const ref = {
    closed: [], componentInstance: null,
    getState() { return this.closed.length ? 2 : 0; },
    // Như Material: `close()` chỉ bắt đầu hiệu ứng đóng, component bị huỷ SAU đó một nhịp.
    close(value) { if (this.closed.length) return; this.closed.push(value ?? null); setTimeout(() => this.componentInstance?.ngOnDestroy(), 30); },
    addPanelClass() {}, removePanelClass() {},
  };

  const adapterModule = load(join(PLATFORM, 'core', 'base', 'response-adapter.ts'));
  const adapter = adapterModule.gradusResponseAdapter;
  injections = new Map([
    [T.Router, {}], [T.SettingsService, { settings: {} }], [T.AppCommonService, appCommon], [T.RoleContextService, roleContext], [T.AppStorageService, {}],
    [T.MatDialog, {}], [T.MatSnackBar, {}], [T.GSnackbarService, gSnack], [T.ChangeDetectorRef, { markForCheck() {}, detectChanges() {} }], [T.DestroyRef, {}],
    [T.TranslateService, translate], [forms.FormBuilder, new forms.FormBuilder()], [T.SyncService, { ensureFresh() {} }], [T.SurfacedHttpErrors, surfaced],
    [T.MatDialogRef, ref], [adapterModule.RESPONSE_ADAPTER, adapter],
  ]);

  const { HousekeepingService } = load(join(DIR, 'housekeeping.service.ts'));
  const service = new HousekeepingService(fakeHttp(server, toasts, surfaced), { settings: { serverAPI: '' } }, appCommon, translate);
  injections.set(HousekeepingService, service);

  const { HousekeepingEditComponent } = load(join(DIR, 'edit', 'housekeeping-edit.component.ts'));
  const data = {
    dto: { id: ROOM, code: server.room.code, status: true, housekeepingStatus: server.room.housekeepingStatus, housekeepingNote: server.room.housekeepingNote, ...row },
    roleKey: { Index: 'index', Update: 'update' }, modulePrefix: 'housekeeping', moduleName: 'Housekeeping', command: null, tableColumnSettingKey: 'Housekeeping',
  };
  const dialog = new HousekeepingEditComponent(ref, data, { get: (key) => injections.get(key) ?? null });
  ref.componentInstance = dialog;
  dialog.ngOnInit();

  // Chân hộp của lõi, nối đúng như mẫu của hộp khai.
  const { GDialogFooterComponent } = load(join(PLATFORM, 'ui', 'dialogs', 'dialog-footer', 'dialog-footer.component.ts'));
  const footer = new GDialogFooterComponent({}, appCommon, adapter);
  const declared = renderSource(HTML(), 'edit.html', dialog).find((e) => e.name === 'g-dialog-footer');
  footer.form = dialog.form;
  footer.data = dialog.data;
  footer.roleEdit = declared.inputs.roleEdit;
  footer.saveApi = dialog.saveApi;
  footer.closeAction = dialog.close.bind(dialog);
  for (const flag of ['jumpToInvalid', 'hideSaveNew', 'readonly']) if (flag in declared.inputs) footer[flag] = declared.inputs[flag];
  footer.ngOnChanges({ form: {} });
  await settle();

  const elements = () => renderSource(HTML(), 'edit.html', dialog);
  const buttons = () => {
    footer.loading = !!elements().find((e) => e.name === 'g-dialog-footer').inputs.loading;   // đầu vào đổi theo lúc: vẽ lại như change detection
    return renderSource(FOOTER_HTML, 'footer.html', footer).filter((e) => e.name === 'g-button')
      .map((e) => ({ element: e, label: e.text.join(' ').trim(), disabled: !!e.inputs.disabled }));
  };
  const { GDialogHeaderComponent } = load(join(PLATFORM, 'ui', 'dialogs', 'dialog-header', 'dialog-header.component.ts'));

  return {
    server, dialog, footer, ref, toasts, roleContext,
    buttons,
    /** Nút của chân hộp theo nhãn đang vẽ. */
    button(label) { return buttons().find((b) => b.label === label); },
    /** Bấm nút chân hộp; nút không có hoặc đang khoá ⇒ lỗi. Trả về lời hứa của lượt lưu. */
    press(label) {
      const found = this.button(label);
      if (!found) throw new Error(`chân hộp không có nút «${label}» — đang có: ${buttons().map((b) => b.label).join(' | ')}`);
      if (found.disabled) throw new Error(`nút «${label}» đang khoá`);
      return fire(found.element, 'click');
    },
    /** Người dùng gõ vào ô ghi chú / chọn trạng thái. */
    type(note) { const c = dialog.form.get('housekeepingNote'); c.markAsDirty(); c.setValue(note); },
    pick(status) { const c = dialog.form.get('housekeepingStatus'); c.markAsDirty(); c.setValue(status); },
    get note() { return dialog.form.get('housekeepingNote').value ?? null; },
    get status() { return dialog.form.get('housekeepingStatus').value; },
    /** Chữ trong hộp báo đầu thân ('' = không có hộp báo). */
    notice() {
      const all = elements();
      if (!all.some((e) => e.cls.includes('g-note--error'))) return '';
      return all.filter((e) => e.name === 'span' && !e.cls.includes('g-badge')).map((e) => [...e.text, e.inputs.innerText ?? ''].join(' ')).join(' ').trim();
    },
    /** Bấm «Tải lại» trong hộp báo. */
    async reload() {
      const button = elements().find((e) => e.name === 'g-button' && e.outputs.click?.startsWith('reload'));
      if (!button) throw new Error('hộp báo không có nút «Tải lại»');
      await fire(button, 'click');
      await settle();
    },
    /** Bấm ✕ ở đầu hộp như `g-dialog-header` của lõi: có `[canClose]` ⇒ hỏi trước; không ⇒ `mat-dialog-close` đóng ngay rồi gọi `[close]`. */
    async pressX() {
      const declaredHeader = elements().find((e) => e.name === 'g-dialog-header');
      const header = new GDialogHeaderComponent();
      header.close = dialog.close.bind(dialog);
      header.canClose = declaredHeader.inputs.canClose;
      if (header.canClose) { await header.requestClose(); return; }
      ref.close();
      header.onCloseClick();
    },
    /** Ngữ cảnh đổi (đồng bộ lại quyền / danh mục, đổi khách sạn…). */
    context(kind, department = roleContext.currentDepartment) { roleContext.currentDepartment = department; changed$.next({ kind }); },
  };
}
