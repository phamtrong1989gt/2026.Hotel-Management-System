// =============================================================================
// _rp-harness.mjs — nạp LỚP THẬT của «Sơ đồ phòng» (store · loader · picker · housekeeping · hộp buồng phòng) vào `node --test` với Angular + giao diện GIẢ và một MÁY CHỦ GIẢ biết giữ dữ liệu:
//   · QuickUpdate / Update / BatchUpdate so `ExpectedHousekeepingStatus` như R-05-03-8 (khác giá trị đang lưu và khác đích ⇒ ERR-STATE); Update GHI ĐÈ ghi chú (null = xoá — đúng `keepNote=false` của máy chủ);
//   · GetSummary / GetRooms lọc theo loại phòng, tầng, chip, trang; có công tắc làm LỖI (`server.fail`) hoặc TREO (`server.hold`).
//   · `renderTemplate` — chạy các nhánh `@if` / `@for` của tệp mẫu .html bằng bộ phân tích của `@angular/compiler` để biết phần tử nào THẬT SỰ được vẽ (không dò chuỗi).
//   Tên tệp bắt đầu bằng `_` nên `node --test` không coi là tệp test. `ROOM_PLAN_DIR` = thư mục module khác (thử đột biến trên bản sao).
// =============================================================================

import { createRequire } from 'node:module';
import { existsSync, readFileSync } from 'node:fs';
import { dirname, join, relative, resolve } from 'node:path';
import { parseTemplate } from '@angular/compiler';
import { computed, linkedSignal, signal } from '@angular/core';
import { APP, ROOT } from './_ts-loader.mjs';

const REAL_DIR = join(APP, 'features', 'main', 'room-plan');
export const DIR = process.env.ROOM_PLAN_DIR || REAL_DIR;

const require = createRequire(join(ROOT, 'package.json'));
const ts = require('typescript');
export const rxjs = require('rxjs');

// ── DI + stub ────────────────────────────────────────────────────────────────

const di = new Map();
const decorator = () => () => undefined;
const token = (name) => ({ [name]: function () { /* token DI */ } })[name];

/** Các việc hẹn «sau lần vẽ kế tiếp» (cuộn tới phòng …) — chỉ gom lại để đếm, không chạy. */
export const renders = [];

const core = {
  Injectable: decorator, Component: decorator, Inject: decorator, HostListener: decorator, Input: decorator, Output: decorator, ViewChild: decorator,
  inject: (key) => di.get(key), Injector: token('Injector'), afterNextRender: (fn) => { renders.push(fn); }, ChangeDetectorRef: token('ChangeDetectorRef'),
  DestroyRef: token('DestroyRef'), ElementRef: token('ElementRef'), NgZone: token('NgZone'), ChangeDetectionStrategy: { OnPush: 0 }, EventEmitter: token('EventEmitter'),
  // Signal input / output của khối trình bày thuần (rh-*): đọc bằng gọi hàm, ca test tự gán.
  input: Object.assign((initial) => () => initial, { required: () => () => undefined }), output: () => ({ emit: () => undefined }),
  // Signal THẬT của Angular (không cần TestBed) cho khối thân hộp kết quả lô.
  computed, linkedSignal, signal,
};
/** Bộ nhớ tạm giả của lõi: `texts` = những gì đã chép; `ok = false` ⇒ trình duyệt chặn. */
export const clipboard = { texts: [], ok: true };
const dialogMod = { MAT_DIALOG_DATA: 'DATA', MatDialogRef: token('MatDialogRef'), MatDialog: token('MatDialog') };
const translateMod = { TranslateService: token('TranslateService') };
const snackMod = { GSnackbarService: token('GSnackbarService') };
const roleMod = { RoleContextService: token('RoleContextService') };
const routerMod = { Router: token('Router') };
/** Mỗi lần hộp mở «Lịch sử» của lõi: { names, id, opener, label }. */
export const histories = [];
export const historyMod = {
  OBJECT_HISTORY_OPENER: token('OBJECT_HISTORY_OPENER'),
  historyRoleKey: () => 'log.index',
  openObjectHistory: (_router, _roles, names, id, opener, label) => { histories.push({ names, id, opener, label }); return !!opener; },
};

/** `sessionStorage` giả: `texts` = khoá → chuỗi đã ghi (ca test đọc để soi cái gì xuống trình duyệt). */
export const browserStore = {
  texts: new Map(),
  getItem: (key) => browserStore.texts.get(key) ?? null,
  setItem: (key, value) => { browserStore.texts.set(key, value); },
  removeItem: (key) => { browserStore.texts.delete(key); },
};

const STUBS = {
  '@angular/core': core,
  // DestroyRef có luồng `destroyed$` ⇒ huỷ đăng ký THẬT như Angular khi component bị huỷ (đóng hộp); không có ⇒ giữ nguyên luồng.
  '@angular/core/rxjs-interop': {
    takeUntilDestroyed: (ref) => (source) => (ref?.destroyed$ ? source.pipe(rxjs.takeUntil(ref.destroyed$)) : source),
    toSignal: (source, options) => { let value = options?.initialValue; source.subscribe((v) => { value = v; }); return () => value; },
  },
  '@angular/cdk/layout': { BreakpointObserver: token('BreakpointObserver') },
  '@core/utils/clipboard.util': { copyText: async (text) => { clipboard.texts.push(text); return clipboard.ok; } },
  // Validators giữ ĐÚNG nghĩa của Angular (không dựng FormControl): `required` = null / '' là lỗi; `maxLength` đọc `value.length` (chuỗi HOẶC {length} — cách `readValidatorLimits` của lõi dò giới hạn).
  '@angular/forms': {
    Validators: {
      required: (c) => (c.value === null || c.value === undefined || c.value === '' ? { required: true } : null),
      maxLength: (max) => (c) => (typeof c.value?.length === 'number' && c.value.length > max ? { maxlength: { requiredLength: max, actualLength: c.value.length } } : null),
    },
    FormBuilder: token('FormBuilder'),
  },
  '@angular/material/dialog': dialogMod,
  // sessionStorage giả (bản chụp màn — room-plan.snapshot); `world()` xoá giữa các ca.
  '@core/storage/ns-storage': { appSessionStorage: browserStore, appLocalStorage: browserStore },
  // Bộ định dạng số của lõi (Intl thật như bản lõi): số trong câu báo kiểu Việt Nam «1.000» (picker.sentenceNumber).
  '@core/utils/number-format.util': { resolveNumberLocale: () => 'vi-VN', formatNumberText: (n, locale, d) => new Intl.NumberFormat(locale, { minimumFractionDigits: d.min, maximumFractionDigits: d.max }).format(n) },
  '@ngx-translate/core': translateMod,
  '@ui/feedback/g-snackbar/g-snackbar.service': snackMod,
  '@core/services/role-context.service': roleMod,
  '@core/services/app.check-role': { CheckRolesDirective: { allowed: (role, allowed) => !role || (allowed ?? []).includes(role) } },
  '@angular/router': routerMod,
  '@ui/base/object-history': historyMod,
  // «Bỏ thay đổi?» của lõi: MatDialog giả của ca test trả lời (và đếm số lần hỏi).
  '@ui/dialogs/unsaved-changes/unsaved-changes.guard': { confirmDiscard: (dialog) => dialog.askDiscard() },
};

/** Stub «gì cũng được» cho import giao diện không dùng đến trong logic (module, component dùng chung…). */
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

/** Nạp một tệp của module theo đường dẫn tương đối (không có `.ts`). */
export const rp = (path) => load(join(DIR, ...`${path}.ts`.split('/')));

// ── Máy chủ giả ──────────────────────────────────────────────────────────────

const envelope = (data, extra = {}) => ({ status: true, data, ...extra });
const refuse = (data) => ({ status: false, data });

/** Một phòng đủ trường mà logic dùng tới. */
export function room(id, over = {}) {
  return {
    id, code: String(id), floorId: 1, zoneId: 1, roomTypeId: 1, roomTypeName: 'STD', status: 0, displayStatus: 4, housekeepingStatus: 0,
    urgentClean: false, arrivalToday: false, advancedNoteNames: [], bars: [], blockSpans: [], outOfSetReason: null, ...over,
  };
}

function fakeServer(opts) {
  const server = {
    rooms: (opts.rooms ?? [room(101)]).map((r) => ({ ...r })),
    notes: new Map(Object.entries(opts.notes ?? {}).map(([k, v]) => [Number(k), v])),
    fail: { summary: false, detail: false, quick: null },   // quick: 'net' | 'busy'
    hold: null,
    holdQuick: null,
    holdBatch: null,
    holdRooms: null,
    holdDetail: null,
    holdSearch: null,
    // Lô buồng phòng (như HousekeepingService.Batch): ngày hệ thống, phòng ngừng sử dụng / không còn, dừng sau n dòng, giữ / làm mất phản hồi lệnh gửi lại.
    systemDate: opts.systemDate ?? '2026-03-10',
    inactive: new Set(),
    gone: new Set(),
    busy: new Set(),      // phòng đang bị khoá ⇒ dòng Lỗi ERR-BUSY (giá trị không đổi)
    stopAfter: null,
    holdFollow: false,
    waiting: [],
    lose: false,
    refuse: null,
    // REQUEST_ID_CONFLICT (HousekeepingService.BatchUpdate / BatchRetry / BatchResume): `conflictNext` = 'batch' | 'retry' | 'resume' ⇒ lệnh KẾ TIẾP loại đó bị từ chối, máy chủ không ghi gì và mã đó từ đây gắn với nội dung khác
    // (`poisoned`): gửi LẠI đúng mã ấy thì lần nào cũng bị từ chối; chỉ mã MỚI mới chạy. `log.conflict` = số lần từ chối.
    conflictNext: null,
    poisoned: new Set(),
    batches: new Map(),
    saved: new Map(),
    holdContext: null,
    failGetBatch: false,
    planContext: null,
    release() { const run = server.waiting.shift(); if (!run) throw new Error('không có lệnh nào đang chờ'); run(); },
    log: { getRooms: [], quick: [], update: [], batch: [], retry: [], resume: [], getBatch: [], conflict: 0, context: 0, planContext: 0, detail: 0 },
    byId: (id) => server.rooms.find((r) => r.id === id),
    matches(r, q) {
      return (!q.roomTypeIds?.length || q.roomTypeIds.includes(r.roomTypeId)) && (!q.floorIds?.length || q.floorIds.includes(r.floorId));
    },
    /** Ghi MỘT phòng theo R-05-03-8. */
    write(id, status, expected, note) {
      const r = server.byId(id);
      if (!r) return { code: 'NOT_FOUND' };
      const noteSame = note === undefined || (note ?? '') === (server.notes.get(id) ?? '');
      if (r.housekeepingStatus === status && noteSame) return { code: 'NO_CHANGE', status: r.housekeepingStatus };
      if (r.housekeepingStatus !== status && r.housekeepingStatus !== expected) return { code: 'ERR-STATE', status: r.housekeepingStatus };
      r.housekeepingStatus = status;
      if (r.status === 0) r.displayStatus = 4 + status;
      if (note !== undefined) server.notes.set(id, note ?? '');
      return { code: 'OK', status };
    },
  };
  const answer = (id, result) => {
    const data = { roomId: id, housekeepingStatus: result.status, resultCode: result.code };
    return rxjs.of(result.code === 'OK' || result.code === 'NO_CHANGE' ? envelope(data) : refuse(data));
  };
  server.service = {
    getSummary(filter) {
      if (server.fail.summary) return rxjs.throwError(() => new Error('net'));
      const list = server.rooms.filter((r) => server.matches(r, filter) && !r.outOfSetReason);
      const floors = [...new Set(list.map((r) => r.floorId))].sort((a, b) => a - b);
      const res = envelope({
        counts: {}, groups: floors.map((floorId) => ({ floorId, zoneId: 1, roomCount: list.filter((r) => r.floorId === floorId).length, bookingMatchCount: null })),
        outOfSetCount: 0, displayTotals: [], bookingResultCode: null,
      });
      return server.hold ? server.hold.pipe(rxjs.map(() => res)) : rxjs.of(res);
    },
    getCalendar: () => rxjs.of(envelope({ days: [] })),
    getRooms(q) {
      server.log.getRooms.push(q);
      const list = server.rooms.filter((r) => server.matches(r, q) && !r.outOfSetReason && r.floorId === q.floorId
        && (!q.housekeepingStatuses?.length || q.housekeepingStatuses.includes(r.housekeepingStatus))
        && (!q.baseStatuses || q.baseStatuses.includes(r.status)));
      const start = (q.pageIndex - 1) * q.pageSize;
      const res = envelope(list.slice(start, start + q.pageSize).map((r) => ({ ...r })), { totalRecord: list.length });
      return server.holdRooms ? server.holdRooms.pipe(rxjs.map(() => res)) : rxjs.of(res);
    },
    getRoomDetail(id) {
      server.log.detail++;
      if (server.fail.detail) return rxjs.throwError(() => new Error('timeout'));
      const r = server.byId(id);
      // Phòng không còn: máy chủ trả TỪ CHỐI kèm câu, không mã (RoomPlanService.GetRoomDetail).
      const res = !r ? { status: false, message: 'Dữ liệu không tồn tại', data: null } : envelope({
        status: r.status, displayStatus: r.displayStatus, arrivalToday: r.arrivalToday, housekeepingStatus: r.housekeepingStatus,
        housekeepingNote: server.notes.get(id) ?? '', advancedNoteNames: r.advancedNoteNames ?? [], housekeepingUpdatedAt: null, outOfSetReason: r.outOfSetReason ?? null,
      });
      return server.holdDetail ? server.holdDetail.pipe(rxjs.map(() => res)) : rxjs.of(res);
    },
    /** SearchRooms: mã chứa từ khoá; `pageIndex` = trang của phòng trong tầng theo cỡ trang của LƯỚI (`opts.pageSize`). */
    searchRooms(q) {
      const hits = server.rooms.filter((r) => r.code.includes(q.keyword) && !r.outOfSetReason).map((r) => ({
        roomId: r.id, code: r.code, floorId: r.floorId, floorName: 'T', zoneName: 'Z', outOfSet: false,
        pageIndex: Math.floor(server.rooms.filter((x) => x.floorId === r.floorId).indexOf(r) / (opts.pageSize ?? 50)) + 1,
      }));
      const res = envelope(hits);
      return server.holdSearch ? server.holdSearch.pipe(rxjs.map(() => res)) : rxjs.of(res);
    },
  };
  /** Một dòng của lô theo luật máy chủ: không còn / ngừng sử dụng ⇒ Bỏ qua kèm mã; còn lại ghi theo R-05-03-8. */
  const runRow = (batch, row, expected) => {
    if (server.gone.has(row.roomId)) { row.result = 2; row.resultCode = 'NOT_FOUND'; return; }
    if (server.inactive.has(row.roomId)) { row.result = 2; row.resultCode = 'ROOM_INACTIVE'; return; }
    if (server.busy.has(row.roomId)) { row.result = 3; row.resultCode = 'ERR-BUSY'; return; }
    const w = server.write(row.roomId, batch.target, expected, undefined);
    row.result = w.code === 'OK' ? 1 : w.code === 'NO_CHANGE' ? 2 : 3;
    row.resultCode = w.code;
  };
  /** Bảng kết quả gộp: mã phòng + trạng thái ĐANG LƯU lúc đọc (HousekeepingService.Read.BuildBatchResultAsync); phòng không còn ⇒ mã rỗng, không trạng thái. */
  const table = (batch, resultCode, extra = {}) => envelope({
    requestId: batch.root, resultCode, ...extra,
    batches: [{ batchNo: 1, batchId: 1, status: batch.stopped ? 4 : 2, expectedDate: batch.expectedDate, targetStatus: batch.target }],
    items: batch.rows.map((r) => ({
      roomId: r.roomId, roomCode: server.gone.has(r.roomId) ? '' : String(r.roomId), batchNo: 1, batchId: 1, itemNo: r.itemNo, result: r.result, resultCode: r.resultCode,
      currentStatus: server.gone.has(r.roomId) ? null : server.byId(r.roomId)?.housekeepingStatus ?? null,
    })),
  });
  const lost = () => new Error('Http failure response: 0 Unknown Error');
  /** Từ chối theo mã của máy chủ. */
  const refusal = (code, message) => ({ status: false, message, data: { resultCode: code } });
  /** Mã yêu cầu đã dùng cho nội dung khác ⇒ từ chối REQUEST_ID_CONFLICT (câu của máy chủ nói «đóng hộp»); không phải lệnh loại `kind` đang chờ thì null. */
  const conflictOf = (b, kind) => {
    if (!server.poisoned.has(b.requestId)) {
      if (server.conflictNext !== kind) return null;
      server.conflictNext = null;
      server.poisoned.add(b.requestId);
    }
    server.log.conflict++;
    return refusal('REQUEST_ID_CONFLICT', 'Mã yêu cầu này đã dùng cho nội dung khác nên chưa ghi gì. Hãy đóng hộp rồi thử lại.');
  };
  /** Thử lại / Tiếp tục: mã đã lưu ⇒ phát lại bảng của lô ĐÃ LƯU (ERR-DUP); lô sai trạng thái / thiếu dòng / ngày lại đổi ⇒ từ chối theo mã; `refuse` ⇒ từ chối kèm câu; `holdFollow` ⇒ chờ `release()`; `lose` ⇒ máy chủ GHI nhưng mất phản hồi. */
  const followUp = (b, pick, resume) => new rxjs.Observable((subscriber) => {
    const answerRun = () => {
      const conflict = conflictOf(b, resume ? 'resume' : 'retry');
      if (conflict) return conflict;
      if (server.refuse) return refusal(server.refuse.code, server.refuse.message);
      if (server.saved.has(b.requestId)) return table(server.batches.get(server.saved.get(b.requestId)), 'ERR-DUP', { isDuplicate: true });
      const batch = server.batches.get(b.batchRequestId);
      const rows = pick(batch);
      if (resume ? !batch.stopped : batch.stopped || !rows.length) return refusal('BATCH_STATE_INVALID', 'Lô không ở trạng thái cho phép thao tác này.');
      if (resume && b.expectedDate !== server.systemDate) return refusal('ERR-DAY', 'Ngày hệ thống đã đổi.');
      const shown = new Map(b.items.map((x) => [x.itemNo, x.expectedHousekeepingStatus]));
      if (rows.some((r) => !shown.has(r.itemNo))) return refusal('ITEMS_INCOMPLETE', 'Thiếu dòng.');
      batch.stopped = false;
      if (b.expectedDate) batch.expectedDate = b.expectedDate;
      rows.forEach((row, i) => {
        if (server.stopAfter !== null && i >= server.stopAfter) { batch.stopped = true; row.result = 0; row.resultCode = 'ERR-DAY'; return; }
        runRow(batch, row, shown.get(row.itemNo));
      });
      if (!batch.stopped) server.saved.set(b.requestId, batch.root);
      return table(batch, batch.stopped ? 'ERR-DAY' : 'OK');
    };
    const run = () => {
      const res = answerRun();
      if (server.lose) subscriber.error(lost());
      else { subscriber.next(res); subscriber.complete(); }
    };
    if (server.holdFollow) server.waiting.push(run); else run();
  });
  server.housekeeping = {
    quickUpdate(b) {
      server.log.quick.push({ ...b });
      const refused = () => answer(b.roomId, { code: 'ERR-BUSY', status: server.byId(b.roomId).housekeepingStatus });
      if (server.holdQuick) return server.holdQuick.pipe(rxjs.map(() => answer(b.roomId, server.write(b.roomId, b.housekeepingStatus, b.expectedHousekeepingStatus, undefined))), rxjs.mergeAll());
      if (server.fail.quick === 'net') return rxjs.throwError(() => new Error('net'));
      if (server.fail.quick === 'busy') return refused();
      return answer(b.roomId, server.write(b.roomId, b.housekeepingStatus, b.expectedHousekeepingStatus, undefined));
    },
    update(b) {
      server.log.update.push({ ...b });
      return answer(b.roomId, server.write(b.roomId, b.housekeepingStatus, b.expectedHousekeepingStatus, b.housekeepingNote));
    },
    getContext() {
      server.log.context++;
      const res = envelope({ systemDate: server.systemDate, batchSize: 20, chunkSize: 50 });
      return server.holdContext ? server.holdContext.pipe(rxjs.map(() => res)) : rxjs.of(res);
    },
    // Như HousekeepingService.BatchUpdate: mã ĐÃ LƯU ⇒ phát lại (ERR-DUP); mã đã có lô (dừng) ⇒ DÙNG LẠI lô cũ, không chạy gì, KHÔNG so nội dung (từ chối REQUEST_ID_CONFLICT chỉ được mô phỏng bằng `conflictNext` / `poisoned`); ngày lệch ⇒ mọi dòng ERR-DAY.
    batchUpdate(b) {
      server.log.batch.push({ ...b, items: b.items.map((x) => ({ ...x })) });
      const conflict = conflictOf(b, 'batch');
      if (conflict) return rxjs.of(conflict);
      if (server.holdBatch) return server.holdBatch;   // lô đang chạy: ca test tự cho lỗi / kết quả
      const reply = (res) => (server.lose ? rxjs.throwError(lost) : rxjs.of(res));
      if (server.saved.has(b.requestId)) return reply(table(server.batches.get(server.saved.get(b.requestId)), 'ERR-DUP', { isDuplicate: true }));
      let batch = server.batches.get(b.requestId);
      if (!batch) {
        batch = {
          root: b.requestId, target: b.targetStatus, expectedDate: b.expectedDate, stopped: false,
          rows: b.items.map((x, i) => ({ roomId: x.roomId, itemNo: i + 1, result: 0, resultCode: null })),
        };
        server.batches.set(b.requestId, batch);
        batch.rows.forEach((row, i) => {
          if (b.expectedDate !== server.systemDate || (server.stopAfter !== null && i >= server.stopAfter)) { batch.stopped = true; row.resultCode = 'ERR-DAY'; return; }
          runRow(batch, row, b.items[i].expectedHousekeepingStatus);
        });
      }
      if (!batch.stopped) server.saved.set(b.requestId, batch.root);
      return reply(table(batch, batch.stopped ? 'ERR-DAY' : 'OK'));
    },
    batchRetry(b) {
      server.log.retry.push({ ...b, items: b.items.map((x) => ({ ...x })) });
      return followUp(b, (batch) => batch.rows.filter((r) => r.result === 3), false);
    },
    batchResume(b) {
      server.log.resume.push({ ...b, items: b.items.map((x) => ({ ...x })) });
      return followUp(b, (batch) => batch.rows.filter((r) => r.result === 0 && r.resultCode === 'ERR-DAY'), true);
    },
    getBatch(requestId) {
      server.log.getBatch.push(requestId);
      if (server.failGetBatch) return rxjs.throwError(lost);
      const batch = server.batches.get(requestId);
      return rxjs.of(batch ? table(batch, 'OK') : { status: false, message: 'Dữ liệu không tồn tại' });
    },
  };
  server.service.getContext = () => {
    server.log.planContext++;
    return rxjs.of(envelope({ ...server.planContext, systemDate: server.systemDate }));
  };
  return server;
}

// ── Trang giả ────────────────────────────────────────────────────────────────

function fakeFilterForm(initial) {
  let value = { ...initial };
  return {
    get: (name) => ({ get value() { return value[name]; } }),
    getRawValue: () => ({ ...value }),
    get value() { return value; },
    patchValue: (v) => { value = { ...value, ...v }; },
    reset: (v) => { value = { ...v }; },
  };
}

/**
 * Dựng một «trang» thật (store + picker + loader + housekeeping) trên máy chủ giả.
 * @param opts { rooms, notes, view: 'board' | 'calendar', tiles, total, pageSize }
 */
export function world(opts = {}) {
  const { RoomPlanStore } = rp('room-plan.store');
  const { RoomPlanPicker } = rp('room-plan.picker');
  const { RoomPlanLoader } = rp('room-plan.loader');
  const { RoomPlanHousekeeping } = rp('room-plan.housekeeping');
  const { RoomPlanSearch } = rp('room-plan.search');
  const util = rp('room-plan.util');

  const server = fakeServer(opts);
  const snacks = [];
  const actions = [];
  const dialogs = [];
  const snack = (kind) => (c) => {
    const action = new rxjs.Subject();
    snacks.push({ kind, title: c.title, action: c.action ?? '', ...(c.description ? { description: c.description } : {}) });
    if (c.action) actions.push(action);
    return { onAction: () => action };
  };
  const host = {
    form: fakeFilterForm({ view: opts.view ?? 'board', fromDate: new Date(2026, 2, 10), days: 7, scale: 'day', compact: false, colorMode: 'group', roomTypeIds: [], zoneIds: [], floorIds: [], bookingReference: '' }),
    translate: { instant: (key, params) => (params ? `${key} ${JSON.stringify(params)}` : key) },
    roleContext: { currentDepartment: 7, accountInfo: { id: 1 }, allowActions: [], changed$: new rxjs.Subject() },
    adapter: { mutation: (r) => ({ ok: r?.status === true, message: r?.message ?? '' }), payload: (r) => r?.data },
    notify: () => undefined, destroyed: false, canCreate: true, hkAllowed: true,
    gSnack: { success: snack('success'), info: snack('info'), warn: snack('warn'), error: snack('error') },
    service: server.service, housekeeping: server.housekeeping,
    dialog: {
      openDialogs: [],
      open: (component, cfg) => {
        const closed = new rxjs.Subject();
        const closing = new rxjs.Subject();
        // Như MatDialogRef: `close()` phát `beforeClosed` NGAY, `afterClosed` sau hiệu ứng (`holdClose` ⇒ ca test tự gọi `finishClose()`).
        const ref = {
          component, data: cfg.data, closed, holdClose: false, afterClosed: () => closed, beforeClosed: () => closing,
          close(result) {
            closing.next(result);
            if (this.holdClose) { this.finishClose = () => closed.next(result); return; }
            closed.next(result);
          },
        };
        dialogs.push(ref);
        return ref;
      },
    },
  };

  const st = new RoomPlanStore();
  st.bind(host);
  di.set(RoomPlanStore, st);
  const picker = new RoomPlanPicker();
  di.set(RoomPlanPicker, picker);
  // Bản chụp: mặc định mỗi «trang» một bản trống; `opts.saved` = bản của trang trước (vào lại trang).
  const { RoomPlanSnapshot } = rp('room-plan.snapshot');
  if (!opts.saved) browserStore.texts.clear();
  const saved = opts.saved ?? new RoomPlanSnapshot();
  di.set(RoomPlanSnapshot, saved);
  const loader = new RoomPlanLoader();
  di.set(RoomPlanLoader, loader);
  const hk = new RoomPlanHousekeeping();
  const finder = new RoomPlanSearch();
  st.context = { systemDate: '2026-03-10', minFromDate: '2025-03-10', maxFromDate: '2027-03-10', defaultFromDate: '2026-03-10', zones: [], floors: [], pageSize: opts.pageSize ?? 50, maxRoomsPerReservation: 5 };
  if (opts.tiles) st.tiles = { ...util.defaultTiles(), ...opts.tiles };
  server.planContext = { ...st.context };

  return {
    st, picker, loader, hk, finder, host, server, snacks, actions, dialogs, saved,
    start() { loader.load(true, false, false); return this; },
    dispose() { loader.dispose(); hk.dispose(); },
  };
}

// ── Hộp «Cập nhật buồng phòng» ───────────────────────────────────────────────

function fakeFormBuilder() {
  return {
    group(spec) {
      const controls = {};
      for (const [name, [initial, validator]] of Object.entries(spec)) {
        const boxed = initial !== null && typeof initial === 'object';
        controls[name] = {
          value: boxed ? initial.value : initial, disabled: boxed ? !!initial.disabled : false, validator,
          // Như AbstractControl: ô tắt không có lỗi; `errors` = kết quả của validator (hàm) trên giá trị hiện có.
          get errors() { return this.disabled || typeof this.validator !== 'function' ? null : this.validator(this); },
          enable() { this.disabled = false; }, disable() { this.disabled = true; }, setValue(x) { this.value = x; },
        };
      }
      return {
        controls,
        get: (name) => controls[name],
        get invalid() { return Object.values(controls).some((c) => c.errors !== null); },
        patchValue(v) { for (const [k, x] of Object.entries(v)) controls[k].value = x; },
        markAllAsTouched: () => undefined,
      };
    },
  };
}

/**
 * Giới hạn ô mà lõi đọc từ validator để đặt thuộc tính `maxlength` NATIVE của ô nhập: chạy validator trên giá trị `{ length: MAX_SAFE_INTEGER }` rồi lấy `maxlength.requiredLength`
 * (cùng cách `AppCommonService.readValidatorLimits` — core `platform/core/services/app.common.service.ts`; `ct-textarea` đặt `[attr.maxlength]="options.maxLength"` ⇒ trình duyệt CẮT chuỗi dán).
 */
function limitsOf(control) {
  const run = (value) => { try { return control?.validator?.({ value }) ?? {}; } catch { return {}; } };
  return { maxLength: run({ length: Number.MAX_SAFE_INTEGER }).maxlength?.requiredLength };
}

/**
 * Dựng component hộp buồng phòng THẬT cho một lần `dialog.open` đã ghi lại (`ref` = { data, closed }). `env` = { translate, gSnack, roleContext, historyOpener? } của nơi mở.
 * @returns { comp, closed: kết quả đóng, discard: { asked, answer }, status(), note(), set(values) }
 */
export function mountHkDialog(env, ref) {
  const { RoomPlanHkDialogComponent } = rp('parts/room-plan-hk-dialog.component');
  const closed = [];
  const discard = { asked: 0, answer: true };
  di.set(dialogMod.MatDialog, { askDiscard: () => { discard.asked += 1; return rxjs.of(discard.answer); } });
  di.set(dialogMod.MatDialogRef, { close: (r) => { closed.push(r); ref.closed.next(r); } });
  di.set(core.ChangeDetectorRef, { markForCheck: () => undefined, detectChanges: () => undefined });
  di.set(core.DestroyRef, {});
  di.set(core.ElementRef, { nativeElement: {} });
  di.set(translateMod.TranslateService, env.translate);
  di.set(snackMod.GSnackbarService, env.gSnack);
  di.set(roleMod.RoleContextService, env.roleContext);
  di.set(routerMod.Router, {});
  di.set(historyMod.OBJECT_HISTORY_OPENER, env.historyOpener ?? null);
  const comp = new RoomPlanHkDialogComponent(ref.data, fakeFormBuilder(), { getControlOptionsByName: (form, name) => ({ ...limitsOf(form.get(name)) }) });
  comp.ngOnInit();
  return {
    comp, closed, discard,
    status: () => comp.form.get('housekeepingStatus').value,
    note: () => comp.form.get('housekeepingNote').value,
    set(values) { comp.form.patchValue(values); },
  };
}

/**
 * Dựng component hộp KẾT QUẢ LÔ THẬT cho một lần `dialog.open` đã ghi lại. `close()` của hộp ⇒ huỷ component (`destroyed$`) rồi mới `afterClosed`, như Material.
 * @returns { comp, closed: các lần đóng }
 */
export function mountResultDialog(env, ref) {
  const closed = [];
  const destroyed$ = new rxjs.Subject();
  di.set(dialogMod.MatDialogRef, { close: (r) => { closed.push(r); destroyed$.next(); ref.close(r); } });
  di.set(core.ChangeDetectorRef, { markForCheck: () => undefined, detectChanges: () => undefined });
  di.set(core.DestroyRef, { destroyed$ });
  di.set(dialogMod.MAT_DIALOG_DATA, ref.data);
  di.set(translateMod.TranslateService, env.translate);
  di.set(snackMod.GSnackbarService, env.gSnack);
  di.set(roleMod.RoleContextService, env.roleContext);
  const comp = new ref.component(ref.data);
  comp.ngOnInit?.();
  return { comp, closed };
}

/** Dựng khối THÂN hộp kết quả THẬT với đúng giá trị mà mẫu hộp truyền vào `<app-hkr-body>`. */
export function mountResultBody(inputs, env, { narrow = false } = {}) {
  const { HkrBodyComponent } = rp('parts/hkr-body.component');
  di.set(STUBS['@angular/cdk/layout'].BreakpointObserver, { observe: () => rxjs.of({ matches: narrow }) });
  di.set(translateMod.TranslateService, env.translate);
  const comp = new HkrBodyComponent();
  for (const [name, value] of Object.entries(inputs)) comp[name] = signal(value);
  return comp;
}

/** Mở hộp buồng phòng THẬT của một phòng qua `hk.openDialog` (lối từ sơ đồ) rồi dựng component. */
export function openHkDialog(w, roomId) {
  w.hk.openDialog(w.st.roomById(roomId));
  return mountHkDialog(w.host, w.dialogs[w.dialogs.length - 1]);
}

// ── Lịch ─────────────────────────────────────────────────────────────────────

/** Dựng component Lịch THẬT không có DOM (đủ để thử luật kéo / thả); `emitted` gom mọi lần phát chọn ô. */
export function calendar() {
  const { RoomPlanCalendarComponent } = rp('parts/room-plan-calendar.component');
  const noop = () => undefined;
  di.set(core.NgZone, { runOutsideAngular: (f) => f() });
  di.set(core.ElementRef, { nativeElement: { addEventListener: noop, removeEventListener: noop, querySelector: () => null, classList: { add: noop, remove: noop } } });
  di.set(core.ChangeDetectorRef, { markForCheck: noop, detectChanges: noop });
  di.set(core.Injector, {});
  di.set(translateMod.TranslateService, { instant: (k) => k });
  const comp = new RoomPlanCalendarComponent();
  const emitted = [];
  comp.cellClick = { emit: (e) => emitted.push(e) };
  comp.rangeSelect = { emit: (e) => emitted.push(e) };
  return { comp, emitted };
}

// ── Bảng phòng ───────────────────────────────────────────────────────────────

/** Dựng component Bảng phòng THẬT không có DOM; `emitted` gom mọi lần phát `selectMany`. */
export function board(inputs) {
  const { RoomPlanBoardComponent } = rp('parts/room-plan-board.component');
  di.set(translateMod.TranslateService, { instant: (key, params) => (params ? `${key} ${JSON.stringify(params)}` : key) });
  di.set(core.ElementRef, { nativeElement: {} });
  di.set(core.Injector, {});
  const comp = new RoomPlanBoardComponent();
  const emitted = [];
  comp.selectMany = { emit: (e) => emitted.push(e) };
  Object.assign(comp, inputs);
  comp.ngOnChanges(Object.fromEntries(Object.keys(inputs).map((k) => [k, {}])));
  return { comp, emitted };
}

// ── Mẫu HTML ─────────────────────────────────────────────────────────────────

/**
 * Chạy nhánh `@if` / `@for` (+ `@empty`) / `@switch` / `@let` / `ng-template let-` của một mẫu với `scope` (các trường + hàm của component) và trả các PHẦN TỬ được vẽ.
 * @returns [{ name, attrs: {tên: chữ}, inputs: {tên: giá trị}, outputs: {tên: mã xử lý}, cls: [lớp tĩnh], text: [chữ nội suy / chữ tĩnh TRỰC TIẾP trong phần tử — pipe `translate` bỏ, giữ khoá] }]
 */
export function renderTemplate(file, scope) {
  return renderSource(readFileSync(join(DIR, ...file.split('/')), 'utf8'), file, scope);
}

/** Bắn sự kiện `name` của một phần tử đã vẽ: chạy đúng mã xử lý trong mẫu. Mẫu không nối sự kiện ⇒ ném lỗi (ca test đỏ). */
export function fire(element, name, event) {
  const code = element?.outputs?.[name];
  if (!code) throw new Error(`mẫu không nối (${name}) ở <${element?.name ?? '?'}>`);
  return new Function('__s', '$event', `with (__s) { return (${code}); }`)(element.scope, event);
}

/** Như `renderTemplate` cho mẫu đã có sẵn dạng chuỗi (component khai `template:` ngay trong tệp .ts). */
export function renderSource(source, file, scope) {
  const { nodes, errors } = parseTemplate(source, file);
  if (errors?.length) throw new Error(errors.map((e) => e.msg).join('\n'));
  const out = [];
  // Pipe `translate` trong biểu thức (`@if`, đầu vào) bỏ đi, giữ khoá.
  const unpipe = (code) => code.replace(/\|\s*translate\s*:\s*\{(?:[^{}]|\{[^{}]*\})*\}/g, '').replace(/\|\s*translate\b/g, '');
  const evaluate = (source, ctx) => { try { return new Function('__s', `with (__s) { return (${unpipe(source)}); }`)(ctx); } catch { return undefined; } };
  // `'khoá' | translate: { … }` giữ khoá (bỏ cả tham số); `| translate` trơn chỉ bỏ pipe.
  const interpolate = (source, ctx) => source.replace(/\{\{([\s\S]*?)\}\}/g, (_m, e) => String(evaluate(e.replace(/\|\s*translate\s*:[\s\S]*$/, '').replace(/\|\s*translate\b/g, ''), ctx) ?? '')).trim();
  // Phạm vi con (biến của `@if … as`, `@for`, `let-`): đọc thêm biến, GHI vẫn vào component gốc (hàm gọi từ mẫu đổi được trạng thái thật).
  const derive = (base, values) => new Proxy(base, {
    has: (target, key) => Object.hasOwn(values, key) || key in target,
    get: (target, key) => (Object.hasOwn(values, key) ? values[key] : Reflect.get(target, key)),
  });
  const walk = (list, ctx, owner) => {
    let here = ctx;
    for (const n of list) {
      const kind = n.constructor.name;
      if (kind === 'LetDeclaration') { here = derive(here, { [n.name]: evaluate(n.value.source, here) }); continue; }
      if (kind === 'IfBlock') {
        for (const branch of n.branches) {
          const value = branch.expression ? evaluate(branch.expression.source, here) : true;
          if (!value) continue;
          walk(branch.children, branch.expressionAlias ? derive(here, { [branch.expressionAlias.name]: value }) : here, owner);
          break;
        }
        continue;
      }
      if (kind === 'ForLoopBlock') {
        const items = [...(evaluate(n.expression.source, here) ?? [])];
        for (const item of items) walk(n.children, derive(here, { [n.item.name]: item }), owner);
        if (!items.length && n.empty) walk(n.empty.children, here, owner);
        continue;
      }
      if (kind === 'SwitchBlock') {
        const value = evaluate(n.expression.source, here);
        const group = n.groups.find((g) => g.cases.some((c) => c.expression && evaluate(c.expression.source, here) === value))
          ?? n.groups.find((g) => g.cases.some((c) => !c.expression));
        if (group) walk(group.children, here, owner);
        continue;
      }
      if (kind === 'Text' || kind === 'BoundText') {
        const text = kind === 'Text' ? String(n.value).trim() : interpolate(n.value.source, here);
        if (text && owner) owner.text.push(text);
        continue;
      }
      if (kind === 'Template') {
        const rows = n.inputs.find((i) => i.name === 'gSimpleCellRows');
        const items = rows ? evaluate(rows.value.source, here) ?? [] : [];
        for (const item of items) walk(n.children, derive(here, Object.fromEntries(n.variables.map((v) => [v.name, item]))), owner);
        continue;
      }
      if (kind === 'Element') {
        const attrs = Object.fromEntries(n.attributes.map((a) => [a.name, a.value]));
        const element = {
          name: n.name, attrs, cls: String(attrs.class ?? '').split(/\s+/).filter(Boolean), text: [],
          inputs: Object.fromEntries(n.inputs.map((i) => [i.name, evaluate(i.value.source, here)])),
          outputs: Object.fromEntries(n.outputs.map((o) => [o.name, o.handler.source])),
          scope: here,
        };
        out.push(element);
        walk(n.children, here, element);
      }
    }
  };
  walk(nodes, scope);
  return out;
}
