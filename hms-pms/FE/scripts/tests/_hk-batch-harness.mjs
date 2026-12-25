// =============================================================================
// _hk-batch-harness.mjs — nạp LỚP THẬT của hộp đặt buồng phòng hàng loạt (màn Buồng phòng) vào `node --test` với Angular giả và một MÁY CHỦ GIẢ làm như `HousekeepingService.Batch`:
//   · TRA `requestId` trước khi ghi: mã đã Thành công ⇒ PHÁT LẠI bảng cũ (ERR-DUP), không ghi gì; mã đã có lô (dừng) ⇒ dùng lại lô cũ. Như BE sau «làm 4 điểm backlog» 2026-12-09: cùng mã mà ĐÍCH hoặc TẬP PHÒNG khác lô đã lưu (lệnh Lô), hoặc mã Thử lại / Tiếp tục
//     đã lưu cho lô gốc KHÁC ⇒ REQUEST_ID_CONFLICT, không ghi gì (KHÔNG so ngày và giá trị mong đợi — Tiếp tục đổi ngày của lô);
//   · mỗi dòng so `expectedHousekeepingStatus` như R-05-03-17; ngày lệch ⇒ «Chưa xử lý (ERR-DAY)»; cột «hiện tại» của bảng đọc trạng thái ĐANG LƯU lúc đọc;
//   · `lose` (CHỈ lệnh ghi; đọc lại bảng hỏng riêng bằng `failGetBatch`) = 'after' (máy chủ làm xong, mất phản hồi) · 'before' (lệnh không tới máy chủ); `pauseAfter` = lô còn chạy sau n dòng (lệnh khác nhận BATCH_RUNNING) tới khi gọi `finishRun()`.
//   Thao tác đi qua MẪU THẬT của hộp: `press(khoá)` tìm nút được vẽ và bắn đúng sự kiện (click) khai trong tệp .html.
//   Hộp chạy trên LỚP SERVICE THẬT; HTTP giả chỉ mô phỏng MỘT phần interceptor của lõi: không RAW_ERROR ⇒ lỗi thành chuỗi + toast chung cho các mã trong `TOASTED`; có ⇒ nguyên lỗi kèm status.
//   KHÔNG mô phỏng: 500 ⇒ trang /error (nhánh 500 của lõi không xét RAW_ERROR), nhánh 401 / 403 phiên · quyền, và `retry(1)` của `applyDefaultPipe` thật (`FakeCrudService` chỉ chuyển lỗi tiếp) — lượt đọc hỏng ở đây chỉ được gọi MỘT lần.
//   `stale` = tiến trình chạy lô đã CHẾT: Thử lại / Tiếp tục gỡ lô «Đang chạy» như `RecoverStaleAsync` (dòng chưa chạy ⇒ Lỗi ERR-ROW) rồi chạy tiếp; không đặt `stale` mà lô còn `running` ⇒ BATCH_RUNNING (còn chạy THẬT, không đụng gì).
//   Hộp M4 giả đếm số lần mở (`dialog.opened`) và giữ mở tới `dialog.close(true | false)` khi `dialog.hold`; `holdContext` giữ lượt đọc ngày hệ thống; `systemDate: null` = khách sạn chưa có ngày; `rejectGetBatch` = máy chủ từ chối lượt đọc lại bảng.
//   Tên tệp bắt đầu bằng `_` nên `node --test` không coi là tệp test. `HOUSEKEEPING_FE_DIR` = thư mục module khác (thử đột biến trên bản sao).
// =============================================================================

import assert from 'node:assert/strict';
import { createRequire } from 'node:module';
import { existsSync, readFileSync } from 'node:fs';
import { dirname, join, relative, resolve } from 'node:path';
import { APP, ROOT } from './_ts-loader.mjs';
import { fire, renderSource } from './_rp-harness.mjs';

export { fire };

const REAL_DIR = join(APP, 'features', 'main', 'housekeeping');
export const DIR = process.env.HOUSEKEEPING_FE_DIR || REAL_DIR;

const require = createRequire(join(ROOT, 'package.json'));
const ts = require('typescript');
const rxjs = require('rxjs');

export const DIRTY = 0;
export const CLEANING = 1;
export const CLEAN = 2;
export const INSPECTED = 3;
const STATUS_NAMES = ['Bẩn', 'Đang dọn', 'Sạch', 'Đã kiểm', 'Không làm phiền'];

// ── Nạp mã thật ──────────────────────────────────────────────────────────────

const decorator = () => () => undefined;

/** Lớp nền hộp GIẢ: chỉ những gì hộp lô dùng tới. `env` đi vào ở chỗ của Injector. */
class FakeDialogBase {
  constructor(env, _serviceToken, dialogRef) {
    this.dialogRef = dialogRef;
    this.service = env.service;
    this.translate = env.translate;
    this.gSnack = env.gSnack;
    this.dialog = env.dialog;
    this.roleContext = env.roleContext;
    this.categoryData = { housekeepingStatuses: STATUS_NAMES.map((name, id) => ({ id, name })) };
    this.responseAdapter = { payload: (r) => r?.data };
    this.cdr = { markForCheck: () => undefined };
    this.fb = {
      group(spec) {
        const controls = Object.fromEntries(Object.entries(spec).map(([name, [initial]]) => [name, { value: initial, setValue(v) { this.value = v; } }]));
        return { get: (name) => controls[name], get valid() { return Object.values(controls).every((c) => c.value !== null && c.value !== undefined); } };
      },
    };
  }

  /** Như LÕI: dto không có `id` thì bản mặc định NÉM — hộp không có bản ghi để nạp phải ghi đè trả `EMPTY`. */
  detailApi() {
    if (this.data?.dto?.id != null) return rxjs.EMPTY;
    throw new Error('detailApi: getById not implemented or id missing');
  }

  /** Như LÕI: có dto thì gọi `detailApi()` ngay trong `ngOnInit` (lỗi ném ra chặn mọi lệnh đứng sau). */
  initFormWithDto() { if (this.data?.dto) this.detailApi()?.subscribe(); }
  onContextChanged() { /* không dùng */ }
  copyWithToast() { return Promise.resolve(true); }
  close(input) { this.dialogRef.close(input); }
}

/** Lớp nền service GIẢ: hai pipe như lõi (chỉ chuyển lỗi tiếp). */
class FakeCrudService {
  constructor(http, appCommon, url) { Object.assign(this, { http, appCommon, url }); }
  applyDefaultPipe(source) { return source.pipe(rxjs.catchError((error) => Promise.reject(error))); }
  applyMutationPipe(source) { return source.pipe(rxjs.catchError((error) => Promise.reject(error))); }
}

class FakeHttpContext {
  values = new Map();
  set(token, value) { this.values.set(token, value); return this; }
  get(token) { return this.values.get(token) ?? false; }
}

/** Bảng câu 403 theo phạm vi của LÕI — nạp tệp thật (thuần, không import). */
const INLINE_FILE = join(ROOT, '..', '..', '..', '0.Core', 'src', 'Core', 'FE', 'platform', 'core', 'http', 'inline-forbidden.ts');

const STUBS = {
  get '@core/http/inline-forbidden'() { return load(INLINE_FILE); },
  '@core/services/token-refresh.service': {
    sessionErrorCode: (err) => err.headers?.get('X-Error-Code') || (typeof err.error?.errorCode === 'string' ? err.error.errorCode : ''),
  },
  '@angular/common/http': { HttpClient: class {}, HttpContext: FakeHttpContext },
  '@core/base/base-crud.service': { BaseCrudService: FakeCrudService },
  '@core/http/error.interceptor': { RAW_ERROR: 'RAW_ERROR', INLINE_FORBIDDEN_CODES: 'INLINE_FORBIDDEN_CODES' },
  '@core/http/http-error-text': {
    httpErrorTranslator: () => null,
    badRequestText: (err) => {
      const line = Object.values(err.error?.errors ?? {}).flat()[0] ?? err.error?.message;
      return line ? { title: line, text: line } : null;
    },
  },
  '@angular/core': { inject: () => load(INLINE_FILE).DEFAULT_INLINE_FORBIDDEN, Component: decorator, Injectable: decorator, Inject: decorator, Injector: class {}, ChangeDetectionStrategy: { Eager: 1, OnPush: 0 } },
  '@angular/material/dialog': { MatDialogRef: class {}, MAT_DIALOG_DATA: 'DATA' },
  '@angular/forms': { Validators: { required: 'required' } },
  '@ui/base/base-dialog-module.component': { BaseDialogModuleComponent: FakeDialogBase },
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

// ── HTTP giả + service thật ──────────────────────────────────────────────────

const TOASTED = [400, 404, 0, 413, 429, 503];

/** `api` = { getContext, getBatch, batchUpdate, batchRetry, batchResume } trả Observable; lỗi là `{ status, error }`. `toast` = thông báo chung của interceptor lõi. */
function fakeHttp(api, toast) {
  const through = (call$, options) => call$.pipe(rxjs.catchError((error) => rxjs.throwError(() => {
    if (options?.context?.get('RAW_ERROR')) return error;
    if (TOASTED.includes(error.status)) toast({ title: `core.toast.${error.status}` });
    return error.error?.message || 'Yêu cầu không thực hiện được';
  })));
  const name = (url) => { const tail = url.split('/').pop(); return tail[0].toLowerCase() + tail.slice(1); };
  return {
    post: (url, body, options) => through(api[name(url)](body), options),
    get: (url, options) => through(api[name(url)](options?.params?.requestId), options),
  };
}

/** Lớp `HousekeepingService` THẬT trên HTTP giả. */
export function realService(api, toast, translate) {
  const { HousekeepingService } = load(join(DIR, 'housekeeping.service.ts'));
  return new HousekeepingService(fakeHttp(api, toast), { settings: { serverAPI: '' } }, { getHeaders: (params) => ({ params }) }, translate);
}

// ── Máy chủ giả ──────────────────────────────────────────────────────────────

const lost = () => ({ status: 0, error: null });

function fakeServer(roomIds) {
  const server = {
    rooms: new Map(roomIds.map((id) => [id, { id, code: String(id), housekeepingStatus: DIRTY }])),
    systemDate: '2026-03-10',
    saved: new Map(),     // CommandRequest: requestId → mã ý định gốc
    batches: new Map(),   // mã ý định gốc → lô
    lose: null,           // 'after' | 'before'
    stopAfter: null,      // lô dừng vì đổi ngày sau n dòng
    stale: false,         // tiến trình chạy lô đã chết (lô còn «Đang chạy» mà không ai chạy tiếp): Thử lại / Tiếp tục gỡ được
    pauseAfter: null,     // lô còn chạy sau n dòng
    busyRows: new Set(),  // phòng đang bị khoá ⇒ dòng Lỗi ERR-BUSY
    failContext: false,
    holdContext: false,   // giữ lượt đọc ngữ cảnh (ngày hệ thống) tới khi gọi `releaseContext()`
    heldContext: [],
    releaseContext() { const run = server.heldContext.shift(); if (!run) throw new Error('không có lượt đọc ngữ cảnh nào đang chờ'); run(); },
    failGetBatch: false,
    rejectGetBatch: null, // lỗi HTTP máy chủ TỪ CHỐI lượt đọc lại bảng: { status, error }
    reject: null,         // lỗi HTTP máy chủ trả cho lệnh GHI trước khi chạy: { status, error }
    answer: null,         // phong bì máy chủ trả cho lệnh ghi thay vì chạy
    twin: null,           // `{ status }`: bảng có THÊM lô 2 (một dòng «Chưa xử lý») ở trạng thái `status` (1 = Đang chạy) — bảng nhiều lô để thử nút «Thử lại» / «Tiếp tục» / «Tải lại» cùng lúc
    beforeGetBatch: null, // việc xảy ra (một lần) ngay trước lượt đọc lại bảng — người khác đổi phòng
    holdGetBatch: false,  // giữ lượt đọc lại bảng tới khi gọi `releaseGetBatch()`
    held: [],
    holdWrite: false,     // giữ lệnh GHI trên đường truyền tới khi gọi `releaseWrite()` (lỗi / mất mạng xét lúc nhả)
    heldWrites: [],
    releaseWrite() { const run = server.heldWrites.shift(); if (!run) throw new Error('không có lệnh ghi nào đang chờ'); run(); },
    releaseGetBatch() { const run = server.held.shift(); if (!run) throw new Error('không có lượt đọc nào đang chờ'); run(); },
    paused: null,
    log: { batch: [], retry: [], resume: [], getBatch: [] },
    status: (...ids) => ids.map((id) => server.rooms.get(id).housekeepingStatus),
    set(id, value) { server.rooms.get(id).housekeepingStatus = value; },
    finishRun() { const run = server.paused; if (!run) throw new Error('không có lô nào đang chạy'); server.paused = null; run(); },
  };

  const runRow = (batch, row, expected) => {
    const room = server.rooms.get(row.roomId);
    const [result, code] = server.busyRows.has(row.roomId) ? [3, 'ERR-BUSY']
      : room.housekeepingStatus === batch.target ? [2, 'NO_CHANGE']
        : room.housekeepingStatus !== expected ? [3, 'ERR-STATE']
          : [1, null];
    if (result === 1) room.housekeepingStatus = batch.target;
    row.result = result;
    row.resultCode = code;
  };

  const table = (batch, resultCode, extra = {}) => ({
    status: true,
    data: {
      requestId: batch.root, resultCode, ...extra,
      batches: [
        { batchNo: 1, batchId: batch.batchId, status: batch.running ? 1 : batch.stopped ? 4 : 2, expectedDate: batch.expectedDate, targetStatus: batch.target },
        ...(server.twin ? [{ batchNo: 2, batchId: batch.batchId + 100, status: server.twin.status, expectedDate: batch.expectedDate, targetStatus: batch.target }] : []),
      ],
      items: [
        ...batch.rows.map((r) => ({
          batchNo: 1, batchId: batch.batchId, itemNo: r.itemNo, roomId: r.roomId, roomCode: String(r.roomId), result: r.result, resultCode: r.resultCode,
          currentStatus: server.rooms.get(r.roomId).housekeepingStatus,
        })),
        ...(server.twin ? [{ batchNo: 2, batchId: batch.batchId + 100, itemNo: 1, roomId: 900, roomCode: '900', result: 0, resultCode: null, currentStatus: DIRTY }] : []),
      ],
      processedCount: batch.rows.filter((r) => r.result === 1).length,
      skippedCount: batch.rows.filter((r) => r.result === 2).length,
      errorCount: batch.rows.filter((r) => r.result === 3).length,
      notProcessedCount: batch.rows.filter((r) => r.result === 0).length + (server.twin ? 1 : 0),
    },
  });
  const refusal = (code, message, batch) => ({ status: false, message, data: { ...(batch ? table(batch).data : {}), resultCode: code } });

  /** Chạy các dòng đã chọn của lô; `done` gọi khi lô khép mà không dừng (khi đó mã được lưu). */
  const run = (batch, rows, expectedOf, done) => {
    batch.running = true;
    batch.stopped = false;
    for (const row of rows) { row.result = 0; row.resultCode = null; }
    const one = (row, i) => {
      if (server.stopAfter !== null && i >= server.stopAfter) { batch.stopped = true; row.resultCode = 'ERR-DAY'; return; }
      runRow(batch, row, expectedOf(row));
    };
    const finish = (from) => {
      rows.slice(from).forEach((row, i) => one(row, from + i));
      batch.running = false;
      if (!batch.stopped) done();
    };
    if (server.pauseAfter === null) { finish(0); return; }
    const first = server.pauseAfter;
    server.pauseAfter = null;
    rows.slice(0, first).forEach(one);
    server.paused = () => finish(first);
  };

  const conflict = () => refusal('REQUEST_ID_CONFLICT', 'Mã yêu cầu này đã dùng cho nội dung khác nên chưa ghi gì. Hãy đóng hộp rồi thử lại.');
  /** Phát lại mã đã lưu; mã đã lưu cho ý định gốc KHÁC `root` ⇒ xung đột (mã dùng cho việc khác). */
  const replay = (requestId, root) => {
    if (!server.saved.has(requestId)) return null;
    return server.saved.get(requestId) === root ? table(server.batches.get(root), 'ERR-DUP', { isDuplicate: true }) : conflict();
  };
  const sameRooms = (a, b) => a.length === new Set(b).size && a.every((x) => b.includes(x));

  /** Một lời gọi ghi: mất trước khi tới máy chủ / máy chủ làm rồi mất phản hồi / trả bình thường. */
  const call = (work) => {
    const send = () => rxjs.defer(() => {
    const mode = server.lose;
    if (server.reject) return rxjs.throwError(() => server.reject);
    if (server.answer) return rxjs.of(server.answer);
    if (mode === 'before') return rxjs.throwError(lost);
    const res = work();
    return mode === 'after' ? rxjs.throwError(lost) : rxjs.of(res);
    });
    return rxjs.defer(() => {
      if (!server.holdWrite) return send();
      const go = new rxjs.Subject();
      server.heldWrites.push(() => { go.next(); go.complete(); });
      return go.pipe(rxjs.switchMap(send));
    });
  };

  const follow = (b, resume) => call(() => {
    const old = replay(b.requestId, b.batchRequestId);
    if (old) return old;
    const batch = server.batches.get(b.batchRequestId);
    if (batch.running && server.stale) {   // lô kẹt: gỡ như RecoverStaleAsync — dòng chưa chạy ⇒ Lỗi ERR-ROW, dòng đã có kết quả giữ nguyên
      for (const row of batch.rows) if (row.result === 0 && row.resultCode === null) { row.result = 3; row.resultCode = 'ERR-ROW'; }
      batch.running = false;
      server.paused = null;
      server.stale = false;
    }
    if (batch.running) return refusal('BATCH_RUNNING', 'Lô đang chạy ở yêu cầu khác');
    const rows = batch.rows.filter((r) => (resume ? r.result === 0 && r.resultCode === 'ERR-DAY' : r.result === 3));
    if (resume ? !batch.stopped : batch.stopped || !rows.length) return refusal('BATCH_STATE_INVALID', 'Lô không ở trạng thái cho phép');
    if (resume && b.expectedDate !== server.systemDate) return refusal('ERR-DAY', 'Ngày hệ thống đã đổi');
    const shown = new Map(b.items.map((x) => [x.itemNo, x.expectedHousekeepingStatus]));
    if (rows.some((r) => !shown.has(r.itemNo))) return refusal('ITEMS_INCOMPLETE', 'Thiếu dòng');
    if (resume) batch.expectedDate = b.expectedDate;
    run(batch, rows, (r) => shown.get(r.itemNo), () => server.saved.set(b.requestId, batch.root));
    return table(batch, batch.stopped ? 'ERR-DAY' : 'OK');
  });

  server.api = {
    getContext: () => rxjs.defer(() => {
      const read = () => (server.failContext ? rxjs.throwError(lost) : rxjs.of({ status: true, data: { systemDate: server.systemDate, batchSize: 20, chunkSize: 50 } }));
      if (!server.holdContext) return read();
      const go = new rxjs.Subject();
      server.heldContext.push(() => { go.next(); go.complete(); });
      return go.pipe(rxjs.switchMap(read));
    }),
    batchUpdate(b) {
      server.log.batch.push({ ...b, items: b.items.map((x) => ({ ...x })) });
      return call(() => {
        const stored = server.batches.get(b.requestId);
        if (stored && (stored.target !== b.targetStatus || !sameRooms(stored.rows.map((r) => r.roomId), b.items.map((x) => x.roomId)))) return conflict();   // TRƯỚC phát lại
        const old = replay(b.requestId, b.requestId);
        if (old) return old;
        let batch = server.batches.get(b.requestId);
        if (batch?.running) return refusal('BATCH_RUNNING', 'Lô đang chạy ở yêu cầu khác', batch);
        if (!batch) {
          batch = {
            root: b.requestId, batchId: server.batches.size + 1, target: b.targetStatus, expectedDate: b.expectedDate, stopped: false, running: false,
            rows: b.items.map((x, i) => ({ roomId: x.roomId, itemNo: i + 1, result: 0, resultCode: null })),
          };
          server.batches.set(b.requestId, batch);
          const expected = new Map(b.items.map((x) => [x.roomId, x.expectedHousekeepingStatus]));
          if (b.expectedDate !== server.systemDate) { batch.stopped = true; for (const row of batch.rows) row.resultCode = 'ERR-DAY'; }
          else run(batch, batch.rows, (r) => expected.get(r.roomId), () => server.saved.set(b.requestId, batch.root));
        } else if (!batch.stopped) server.saved.set(b.requestId, batch.root);
        return table(batch, batch.stopped ? 'ERR-DAY' : 'OK');
      });
    },
    batchRetry(b) {
      server.log.retry.push({ ...b, items: b.items.map((x) => ({ ...x })) });
      return follow(b, false);
    },
    batchResume(b) {
      server.log.resume.push({ ...b, items: b.items.map((x) => ({ ...x })) });
      return follow(b, true);
    },
    getBatch: (requestId) => rxjs.defer(() => {
      server.log.getBatch.push(requestId);
      const read = () => {
        const change = server.beforeGetBatch;
        server.beforeGetBatch = null;
        change?.();
        if (server.rejectGetBatch) return rxjs.throwError(() => server.rejectGetBatch);
        return server.failGetBatch ? rxjs.throwError(lost) : rxjs.of(table(server.batches.get(requestId), 'OK'));
      };
      if (!server.holdGetBatch) return read();
      const go = new rxjs.Subject();
      server.held.push(() => { go.next(); go.complete(); });
      return go.pipe(rxjs.switchMap(read));
    }),
  };
  return server;
}

// ── Hộp thật ─────────────────────────────────────────────────────────────────

/** Chờ mọi việc không đồng bộ đang treo (nạp ngữ cảnh, đọc lại bảng) chạy xong. */
export const settle = () => new Promise((done) => setImmediate(done));

/**
 * Mở hộp lô THẬT cho các phòng đang hiện của máy chủ giả.
 * @returns { comp, server, snacks, closed, rejections, view, button, press, choose, cell }
 */
export async function openBatch(roomIds = [101, 103], { systemDate, holdContext = false } = {}) {
  const server = fakeServer(roomIds);
  if (systemDate !== undefined) server.systemDate = systemDate;   // null = khách sạn chưa có ngày hệ thống
  server.holdContext = holdContext;
  const snacks = [];
  const closed = [];
  const rejections = [];
  const snack = (kind) => (c) => { snacks.push({ kind, title: c.title }); };
  const translate = { instant: (key, params) => (params ? `${key} ${JSON.stringify(params)}` : key) };
  const env = {
    service: realService(server.api, snack('error'), translate),
    translate,
    gSnack: { success: snack('success'), info: snack('info'), warn: snack('warn'), error: snack('error') },
    roleContext: { currentDepartment: 7 },
    // Hộp M4: `opened` đếm số hộp đã mở; `hold` giữ hộp mở tới khi người dùng chọn bằng `close(true | false)` (mặc định: tự trả `answer` ngay).
    dialog: {
      answer: true, hold: false, opened: 0, pending: [],
      open: () => {
        env.dialog.opened++;
        const held = env.dialog.hold;
        return { afterClosed: () => (held ? new rxjs.Observable((sub) => { env.dialog.pending.push((value) => { sub.next(value); sub.complete(); }); }) : rxjs.of(env.dialog.answer)) };
      },
      close: (value) => { const done = env.dialog.pending.shift(); if (!done) throw new Error('không có hộp M4 nào đang mở'); done(value); },
    },
  };
  const { HousekeepingBatchComponent } = load(join(DIR, 'batch', 'housekeeping-batch.component.ts'));
  const rooms = [...server.rooms.values()].map((r) => ({ roomId: r.id, code: r.code, housekeepingStatus: r.housekeepingStatus }));
  const comp = new HousekeepingBatchComponent({ close: (r) => { closed.push(r); comp.ngOnDestroy(); }, addPanelClass: () => {}, removePanelClass: () => {} }, { dto: { rooms, roleKey: {} } }, env);
  comp.ngOnInit();
  await settle();

  const file = join(DIR, 'batch', 'housekeeping-batch.component.html');
  // Ô của g-simple-table: lõi vẽ mỗi `ng-template gSimpleCell` một lần cho TỪNG dòng của trang — nói cho bộ vẽ giả biết danh sách dòng.
  const source = readFileSync(file, 'utf8').replace(/<ng-template gSimpleCell="(\w+)" let-row>/g, '<ng-template gSimpleCell="$1" [gSimpleCellRows]="pageRows" let-row>');
  const view = () => renderSource(source, file, comp);
  const button = (key) => view().find((e) => e.name === 'g-button' && e.text.includes(key));
  /** Nút `g-button` không tương tác được khi khoá HOẶC đang quay (`loading`) — như lõi. */
  const inert = (element) => !!(element?.inputs?.disabled || element?.inputs?.loading);
  /** Bấm một nút ĐANG VẼ (và không khoá, không đang quay). Lệnh để lỗi lọt ra ngoài ⇒ gom ở `rejections`. */
  const press = async (key) => {
    const element = button(key);
    assert.ok(element, `không thấy nút ${key}`);
    assert.ok(!inert(element), `nút ${key} đang khoá`);
    try { await fire(element, 'click'); } catch (error) { rejections.push(error); }
    await settle();
  };
  /** Chọn trạng thái đích (việc của ô chọn trong form). */
  const choose = (status) => comp.form.get('targetStatus').setValue(status);
  /** Mọi chữ được vẽ trong hộp. */
  const words = () => view().flatMap((e) => e.text);
  return { comp, server, snacks, closed, rejections, view, button, press, inert, choose, words, dialog: env.dialog, roleContext: env.roleContext };
}
