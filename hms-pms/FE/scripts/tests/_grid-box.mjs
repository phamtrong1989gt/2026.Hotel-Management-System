// =============================================================================
// _grid-box.mjs — đồ dùng CHUNG của các test lưới «Phòng & giá» và hộp khách (reservation-grid-113 / 114 / 114b, reservation-guest-112; decisions #129): dựng «hộp giả» bằng MÃ THẬT của
// component (qua `_box-harness.mjs`) với hàm thuần thật của `reservation.detail.util.ts` / `reservation.ui.util.ts` / `reservation.util.ts` / `reservation.model.ts` / `reservation.batch.util.ts`.
//   - `gridMods(cleanups)`: nạp các tệp thuần (một lần / tệp test), trả về bản đồ tên → hàm.
//   - `detailBox(mods, heads, state)`: `box('detail', heads, deps, state)` với MỌI hàm thuần làm `deps` (tên tự do trong thân thành viên) + phần lõi UI tối thiểu (findText…).
//   - `lineBox(head, deps, state)`: thành viên khai MỘT DÒNG không thân (`readonly gridGate = new LoadGate(...)`, `typeFind = {...}`) mà `member()` của harness không lấy được.
//   - `constLiteral(name)`: giá trị THẬT của hằng module khai bằng chữ đối tượng (vd FILLER_ROW) — đọc nguyên văn từ component rồi chạy, không regex từng trường.
//   - `loadLoadGate(cleanups)`: `LoadGate` thật của features/shared (rxjs thật qua stub, như stable-load.util.test.mjs).
// Giới hạn nói thẳng: không dựng component Angular / DOM (xem `_box-harness.mjs`); `loadAll` / dịch vụ HTTP là bản giả ghi lời gọi.
// Tên tệp bắt đầu bằng `_` và không kết thúc `.test.mjs` nên `node --test` không coi đây là tệp test.
// =============================================================================

import { createRequire } from 'node:module';
import { join } from 'node:path';
import typescript from 'typescript';
import { ROOT, loadTs } from './_ts-loader.mjs';
import { DIR, box, ts } from './_box-harness.mjs';

/** Nạp hàm thuần của module (đường dẫn theo RESERVATION_FE_DIR ⇒ chạy được trên BẢN SAO đã đột biến). */
export async function gridMods(cleanups) {
  const names = ['reservation.detail.util.ts', 'reservation.ui.util.ts', 'reservation.util.ts', 'reservation.model.ts', 'reservation.batch.util.ts'];
  const loaded = await Promise.all(names.map((n) => loadTs(join(DIR, n))));
  loaded.forEach((x) => cleanups.push(x.cleanup));
  return Object.assign({}, ...loaded.map((x) => x.mod));
}

/** `LoadGate` THẬT của `features/shared/stable-load.util.ts` (rxjs thật qua stub); đường dẫn theo RESERVATION_FE_DIR ⇒ chạy được trên bản sao. */
export async function loadLoadGate(cleanups) {
  const names = ['Observable', 'ReplaySubject', 'catchError', 'debounce', 'defaultIfEmpty', 'forkJoin', 'of', 'timer'];
  const pkg = JSON.stringify(join(ROOT, 'package.json'));
  const lines = [`import { createRequire } from 'node:module';`, `const rx = createRequire(${pkg})('rxjs');`, ...names.map((n) => `export const ${n} = rx.${n};`)];
  const loaded = await loadTs(join(DIR, '..', '..', 'shared', 'stable-load.util.ts'), { stubs: { rxjs: lines.join('\n') } });
  cleanups.push(loaded.cleanup);
  return loaded.mod.LoadGate;
}

/** `findText` của lõi: cấu hình ô lọc chữ — giữ nguyên tham số người gọi đưa vào (placeholder, maxLength…). */
export const FIND_TEXT = (opts) => ({ type: 'text', ...opts });

export function detailBox(mods, heads, state = {}, extraDeps = {}) {
  const deps = { ...mods, findText: FIND_TEXT, formatMoneyVi: (v) => `M(${v})`, formatDateTime: (v) => `F[${v}]`, ...extraDeps };
  return box('detail', heads, deps, state);
}

/**
 * Thành viên KHAI MỘT DÒNG không có thân (`readonly gridGate = new LoadGate(...)`, `private readonly typeFind: FindDef = {...}`): `member()` của harness cần thân `{}` nên dòng này lấy từ đầu `head` tới hết dòng.
 * Chạy với `this` giả `state` — giá trị THẬT của khai báo (không regex từng trường).
 */
export function lineBox(head, deps, state = {}, key = 'detail') {
  const source = ts(key);
  const at = source.indexOf('\n  ' + head);
  if (at < 0) throw new Error('không thấy khai báo «' + head + '»');
  const line = source.slice(at + 1, source.indexOf('\n', at + 1));
  const js = typescript.transpileModule('class Box {\n' + line + '\n}', { compilerOptions: { target: typescript.ScriptTarget.ES2022 } }).outputText;
  const Box = new Function(...Object.keys(deps), js + '\nreturn Box;')(...Object.values(deps));
  return Object.assign(new Box(), state);
}

/** Hằng module khai bằng chữ đối tượng (`const NAME ... = { ... };`) — giá trị thật, chạy trực tiếp. */
export function constLiteral(name, key = 'detail') {
  const source = ts(key);
  const at = source.search(new RegExp('\\nconst ' + name + '\\b'));
  if (at < 0) throw new Error('không thấy hằng ' + name);
  const open = source.indexOf('{', source.indexOf('=', at));
  let depth = 0;
  let i = open;
  for (; i < source.length; i++) { if (source[i] === '{') depth++; else if (source[i] === '}' && --depth === 0) break; }
  return new Function('return (' + source.slice(open, i + 1) + ');')();
}

/** Lưới giá mẫu: 3 đêm liên tiếp, ngày hệ thống giữa kỳ, hai dòng (một thuê ngày, một thuê giờ). */
export function gridFixture() {
  const cell = (date, price) => ({ date, price, isManual: false, isPosted: false });
  const row = (id, over = {}) => ({
    reservationRoomId: id, roomId: id, roomCode: `P.${id}`, roomTypeId: 1, roomTypeName: 'Deluxe', status: 1, rentalType: 0, checkInTime: '2026-12-01T14:00:00', checkOutTime: '2026-12-04T12:00:00',
    isDefaultPrice: true, hasManualNights: false, folioBalance: 0, rowLockReason: 'NONE', editable: true, rowTotal: 0, cells: [cell('2026-12-01T00:00:00', 100), cell('2026-12-02T00:00:00', 110), cell('2026-12-03T00:00:00', 120)], ...over,
  });
  return { systemDate: '2026-12-02', nights: ['2026-12-01T00:00:00', '2026-12-02T00:00:00', '2026-12-03T00:00:00'], total: 2, rows: [row(1), row(2, { rentalType: 1, cells: [cell('2026-12-02T00:00:00', 50)] })], dayTotals: [] };
}

/** `buildGridColumns` THẬT chạy trên lưới mẫu (mặc định: xem mọi đêm, chưa Sửa giá, dính phải 4); trả về hộp đã dựng cột (`gridColumns`, `refreshed`). */
export const TYPE_FIND = { type: 'select', marker: 'typeFind' };
export function columnsBox(mods, over = {}) {
  const x = detailBox(mods, ['private buildGridColumns('], {
    grid: gridFixture(), systemDate: null, allNights: true, editing: false, gridStickyEnd: 4, nightWidth: 110, typeFind: TYPE_FIND, refreshed: 0, refreshGrid() { x.refreshed++; }, ...over,
  });
  x.buildGridColumns();
  return x;
}

/** Hàm thuần dùng chung của HỘP KHÁCH (hộp ghi): reservation.util / form.util / create.util / satellite.util / guest.util — đều nạp được; `reservation.intent.ts` kéo rxjs nên `sendWithIntent` là bản giả của test. */
export async function guestMods(cleanups) {
  const names = ['reservation.util.ts', 'reservation.form.util.ts', 'reservation.create.util.ts', 'reservation.satellite.util.ts', join('guest', 'reservation-guest.util.ts')];
  const loaded = await Promise.all(names.map((n) => loadTs(join(DIR, n))));
  loaded.forEach((x) => cleanups.push(x.cleanup));
  return Object.assign({}, ...loaded.map((x) => x.mod));
}

/** Hộp khách giả: mã THẬT của thành viên `heads` của `reservation-guest-form.component.ts`. */
export function guestBox(gm, heads, state = {}, extraDeps = {}) {
  return box('guest', heads, { ...gm, ...extraDeps }, state);
}

/** `@angular/forms` THẬT (cần JIT của @angular/compiler khi chạy ngoài ứng dụng — khuôn reservation-ui.test.mjs). */
export async function angularForms() {
  await import('@angular/compiler');
  return import('@angular/forms');
}

/** Form «Khách mới» dựng như hộp: ô theo GUEST_MODE_FIELDS.new, bắt buộc theo GUEST_REQUIRED.new; Loại giấy tờ KHOÁ khi chưa có Số; điền sẵn họ tên / quốc tịch / SĐT. */
export function newGuestForm(forms, gm, values = {}) {
  const { FormGroup, FormControl, Validators } = forms;
  const controls = {};
  for (const name of gm.GUEST_MODE_FIELDS.new) controls[name] = new FormControl(name === 'identificationType' ? { value: null, disabled: true } : null);
  const form = new FormGroup(controls);
  for (const name of gm.GUEST_REQUIRED.new) form.get(name).setValidators(Validators.required);
  form.patchValue({ fullName: 'fdfsdf', nationalityId: 1, phone: '0987265582', ...values });
  form.updateValueAndValidity();
  for (const c of Object.values(form.controls)) c.updateValueAndValidity();
  return form;
}

/**
 * Hộp khách giả chạy `save` / `useCandidate` / `blocked` / `modeInvalid` THẬT. `reply` = trả lời của `sendWithIntent`; mọi tác dụng phụ được ghi vào `calls`
 * (gửi lệnh, đóng hộp, onChanged, revealFieldErrors kèm `busy` lúc gọi, placeServerFieldError).
 */
export function guestSaveBox(forms, gm, over = {}) {
  const calls = { sent: 0, closed: [], changed: 0, reveals: 0, busyAtReveal: [], placed: [], marks: 0 };
  const form = over.form ?? newGuestForm(forms, gm, over.values);
  const reply = over.reply ?? { outcome: { ok: true, code: '', field: '', message: '' }, res: { data: {} }, attempt: {} };
  const x = guestBox(gm, ['async save(', 'async useCandidate(', 'private modeInvalid(', 'private blocked(', 'get mode('], {
    data: { mode: 'new', room: { id: 5, status: 1 }, roleKey: { ManageGuest: 'MG' }, onChanged() { calls.changed++; }, ...over.data },
    hasRole: () => over.allowed ?? true, hotelChanged: over.hotelChanged ?? false, busy: false, step: over.step ?? 'form', serverNote: null, form, times: { checkIn: null, checkOut: null }, intent: {}, forceIntent: {},
    candidates: [], outcome: null, nameMismatch: false, destroyed: false, roleContext: { currentDepartment: 1, accountInfo: { id: 1 } }, dialog: { getDialogById: () => null }, gSnack: { info() {} },
    cdr: { markForCheck() { calls.marks++; } }, responseAdapter: { payload: (res) => res?.data ?? null }, translate: { instant: (k, p) => (p ? `${k}:${JSON.stringify(p)}` : k) },
    service: { addGuest: () => 'addGuest', addNewGuest: () => 'addNewGuest', updateGuestTime: () => 'updateGuestTime', removeGuest: () => 'removeGuest' },
    revealFieldErrors: async () => { calls.reveals++; calls.busyAtReveal.push(x.busy); }, close: (v) => calls.closed.push(v), ...over.state,
  }, {
    sendWithIntent: async () => { calls.sent++; return reply; }, newReservationIntent: () => ({}), UNSAVED_CHANGES_DIALOG_ID: 'unsaved',
    placeServerFieldError: (...args) => { calls.placed.push(args); return over.placed ?? true; },
    businessNow: () => new Date(0), businessStamp: () => '', toStamp: (v) => v ?? null, ...over.deps,
  });
  return { x, calls, form };
}
