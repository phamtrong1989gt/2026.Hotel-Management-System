// =============================================================================
// reservation-edit-guest-125.test.mjs — đợt sửa sau rà độc lập lần 2 (decisions #125): hộp «Sửa đơn» và hộp «Khách trong phòng». Mọi ca CHẠY mã thật của component với `this` giả
// (`_box-harness.mjs`) và FormGroup THẬT của @angular/forms — form giả có `enable()` / `disable()` rỗng không bắt được lỗi bỏ `form.disable()`.
//   (A) SỬA ĐƠN — nạp mượt: nạp LẠI khi đã có bản đọc giữ thân (không về khung xương, khoá nút bằng cờ riêng, mờ theo `reloadView`); mỗi lượt xoá dải báo cũ (trừ khi khách sạn đổi);
//       khoá ô theo bản đọc CẢ HAI CHIỀU (chỉ xem ⇄ sửa được) cho cả 14 ô — control VÀ options (đổi cờ ⇒ options MỚI để ct-* lõi chạy ngOnChanges; giữ cờ ⇒ cùng đối tượng);
//       nhánh lỗi không chạm cổng khi hộp đã đóng / khách sạn đổi, «Thử lại» không vẽ khi khách sạn đổi.
//   (B) KHÁCH TRONG PHÒNG — hành vi: pickHit · switchToNew · backToForm · onCardChanged (ghi khoá vào options) · forceCreate · timeIssue · các nhánh kết quả của save() / useCandidate().
//   (C) `withDisabled` đã dời sang reservation.ui.util.ts (create.util từng xuất lại cho bản mẫu sample; bản mẫu đã xoá, dòng xuất lại bỏ cùng lúc — decisions #127).
//   Giới hạn nói thẳng: KHÔNG dựng component Angular nên không có ngOnChanges thật của ct-* lõi — canh bằng cờ `options.disabled` + THAM CHIẾU options (điều kiện để lõi chạy lại).
//   Đột biến trên BẢN SAO: đặt `RESERVATION_FE_DIR` (thư mục module; chép kèm `features/shared` cạnh nó). Chạy: `node --test scripts/tests/reservation-edit-guest-125.test.mjs`.
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { join } from 'node:path';
import { loadTs } from './_ts-loader.mjs';
import { DIR, box, html, listConst, raw, ts } from './_box-harness.mjs';

let real;
let forms;
const cleanups = [];

before(async () => {
  const files = ['reservation.band.util.ts', 'reservation.dialog.util.ts', 'reservation.detail.util.ts', 'reservation.edit.util.ts', 'reservation.satellite.util.ts', 'reservation.create.util.ts',
    'reservation.ui.util.ts', 'reservation.form.util.ts', 'reservation.util.ts', 'guest/reservation-guest.util.ts'];
  const loaded = await Promise.all(files.map((name) => loadTs(join(DIR, name))));
  loaded.forEach((x) => cleanups.push(x.cleanup));
  real = Object.assign({}, ...loaded.map((x) => x.mod));
  await import('@angular/compiler');   // FormGroup THẬT (gói Angular biên dịch một phần cần JIT khi chạy ngoài ứng dụng — khuôn reservation-guest-112.test.mjs)
  forms = await import('@angular/forms');
});
after(() => cleanups.forEach((c) => c?.()));

const adapter = { payload: (res) => res?.data ?? res ?? null, mutation: (res) => ({ ok: res?.ok !== false && !!(res?.data ?? res), message: res?.message ?? '' }) };

// ───────────────────────── (A) SỬA ĐƠN ─────────────────────────

const EDIT_FIELDS = () => listConst('edit', 'EDIT_FIELDS');
const BASE_DTO = {
  id: 1, status: 1, rentalType: 0, arrival: '2026-12-01T14:00:00', departure: '2026-12-03T12:00:00', isVisitors: false, isBreakfast: false, autoMoveToMain: false, readOnly: false, isHold: false,
  ordererFullName: 'Người đặt', ordererPhone: '0901234567', ordererEmail: 'a@x.vn', ordererCustomerId: null, paymentId: 1, bookingStatusId: 1, onlineCode: '', bookingName: '', colorVisitors: '', note: 'ghi chú cũ', holdUntil: null,
  partnerGroupId: 7, partnerGroupName: 'Nhóm A', partnerId: 9, partnerName: 'Công ty A',
};

/** Hộp Sửa đơn giả: mã THẬT của load / settle / failLoad / buildBand / valuesOf / bodyView / save / confirmHold; form THẬT; cổng nạp lại và nguồn nạp là bản ghi lệnh gọi. */
function editHarness() {
  const { FormGroup, FormControl, Validators } = forms;
  const fields = EDIT_FIELDS();
  const calls = { observers: [], gateStart: 0, gateStop: 0, reveal: 0, confirm: 0, marks: 0 };
  const form = new FormGroup(Object.fromEntries(fields.map((n) => [n, new FormControl(null)])));
  form.get('ordererFullName').setValidators(Validators.required);
  const partnerForm = new FormGroup({ partnerGroupId: new FormControl({ value: null, disabled: true }), partnerId: new FormControl({ value: null, disabled: true }) });
  const gate = { pending: false, shown: false, start() { calls.gateStart++; this.pending = true; }, stop() { if (!this.pending) return; calls.gateStop++; this.pending = false; this.shown = false; } };   // như LoadGate thật: stop() khi không có lượt nạp là không làm gì
  const options = Object.fromEntries(fields.map((n) => [n, { key: n, disabled: false }]));
  const x = box('edit', ['load(', 'private settle(', 'private failLoad(', 'private buildBand(', 'private valuesOf(', 'get bodyView(', 'async save(', 'async confirmHold('], {
    bandCell: real.bandCell, BAND_FORMAT: { day: (v) => `D(${v})` }, takeReady: () => ({ subscribe: (observer) => { calls.observers.push(observer); } }), ReservationEditFormComponent: { source: () => null },
    withCurrentChoice: real.withCurrentChoice, mergeReloaded: real.mergeReloaded, EDIT_FIELDS: fields, withDisabled: real.withDisabled, reloadView: real.reloadView, toStamp: real.toStamp, stampToDate: real.stampToDate,
    buildUpdate: real.buildUpdate, buildConfirmHold: real.buildConfirmHold, mustStop: real.mustStop, clean: real.clean, receiveMarks: () => null,
  }, {
    hotelChanged: false, destroyed: false, busy: false, dto: null, context: null, topNote: null, reloadable: false, reloading: false, linkedCustomerName: null, data: { id: 1, roleKey: { Edit: 'edit' }, onChanged() {} },
    roleContext: { currentDepartment: 1 }, cdr: { markForCheck() { calls.marks++; } }, service: {}, responseAdapter: adapter, form, partnerForm, controlOptions: options, reloadGate: gate, hasRole: () => true,
    holdConfirmAllowed: true, turn: 1, paymentChoices: [], bookingStatusChoices: [], partnerGroupChoices: [], partnerChoices: [],
    readStopped(turn) { return this.hotelChanged || real.mustStop(this.destroyed, turn, this.roleContext.currentDepartment, false); },
    revealFieldErrors: async () => { calls.reveal++; }, askConfirm: async () => { calls.confirm++; return false; }, afterAwaitStopped: () => false,
  });
  const history = [];
  let current = 'loading';
  Object.defineProperty(x, 'loadState', { get: () => current, set: (value) => { current = value; history.push(value); } });
  const respond = (dto, context = { systemDate: '2026-12-01T00:00:00' }) => calls.observers.at(-1).next([{ data: dto }, { data: context }]);
  /** Trả lời thô (kèm phản hồi LỖI của máy chủ): `detail` / `context` là phong bì đúng như `responseAdapter` đọc. */
  const respondRaw = (detail, context = { data: { systemDate: '2026-12-01T00:00:00' } }) => calls.observers.at(-1).next([detail, context]);
  return { x, calls, form, partnerForm, gate, fields, history, respond, respondRaw, fail: () => calls.observers.at(-1).error(new Error('mạng')) };
}

test('A1 Nạp LẠI khi đã có bản đọc: GIỮ thân (không về khung xương), khoá nút bằng cờ riêng, mờ theo reloadView; lượt đầu vẫn dùng khung xương', () => {
  const h = editHarness();
  h.x.load();
  assert.equal(h.x.loadState, 'loading', 'lượt ĐẦU: khung xương');
  assert.equal(h.x.reloading, false);
  assert.equal(h.calls.gateStart, 0, 'lượt đầu không đụng cổng nạp lại');
  h.respond(BASE_DTO);
  assert.equal(h.x.loadState, 'ready');
  assert.deepEqual(h.history, ['loading', 'ready']);

  h.x.load();   // sau Lưu không đóng / Xác nhận đặt phòng / «Tải lại»
  assert.equal(h.x.loadState, 'ready', 'nạp lại KHÔNG đặt loadState = loading (thân và ô đang sống không bị thay bằng khung xương)');
  assert.deepEqual(h.history, ['loading', 'ready'], 'loadState không bị đổi lần nào trong lượt nạp lại');
  assert.equal(h.x.reloading, true);
  assert.equal(h.calls.gateStart, 1);
  assert.equal(h.x.bodyView.dim, false, 'chờ chưa quá 250 ms ⇒ chưa mờ');
  h.gate.shown = true;
  assert.equal(h.x.bodyView.dim, true, 'chờ quá ngưỡng ⇒ mờ nhẹ (is-loading của lõi)');
  assert.equal(h.x.bodyView.skeleton, false, 'không bao giờ khung xương khi nạp lại');
  h.respond({ ...BASE_DTO, ordererFullName: 'Tên mới' });
  assert.equal(h.x.reloading, false);
  assert.equal(h.calls.gateStop, 1);
  assert.equal(h.x.loadState, 'ready');
  assert.equal(h.form.get('ordererFullName').value, 'Tên mới', 'ô chưa sửa lấy bản đọc lại');
});

test('A1 Đang nạp lại ⇒ Lưu / Xác nhận đặt phòng không chạy (cờ riêng); hết nạp ⇒ chạy lại', async () => {
  const h = editHarness();
  h.x.load();
  h.respond(BASE_DTO);
  h.form.get('ordererFullName').setValue('');   // form sai ⇒ nhánh «hiện lỗi» là dấu hiệu Lưu đã đi qua mọi chốt chặn
  h.x.load();
  await h.x.save(false);
  await h.x.save(true);
  assert.equal(h.calls.reveal, 0, 'đang nạp lại ⇒ Lưu dừng ngay');
  await h.x.confirmHold();
  assert.equal(h.calls.confirm, 0, 'đang nạp lại ⇒ không mở hộp xác nhận');
  h.respond({ ...BASE_DTO, isHold: true });
  h.form.get('ordererFullName').setValue('');
  await h.x.save(false);
  assert.equal(h.calls.reveal, 1, 'nạp xong ⇒ Lưu đi tiếp tới kiểm form');
  await h.x.confirmHold();
  assert.equal(h.calls.confirm, 1, 'nạp xong ⇒ hộp xác nhận mở');
});

test('A1 Nạp lại giữ ô ĐÃ SỬA (mergeReloaded) và ô chưa sửa lấy bản đọc mới', () => {
  const h = editHarness();
  h.x.load();
  h.respond(BASE_DTO);
  h.form.get('note').setValue('ghi chú đang gõ');
  h.form.get('note').markAsDirty();
  h.x.load();
  h.respond({ ...BASE_DTO, note: 'ghi chú từ máy chủ', onlineCode: 'OTA-9' });
  assert.equal(h.form.get('note').value, 'ghi chú đang gõ');
  assert.equal(h.form.get('onlineCode').value, 'OTA-9');
});

test('A3 Khoá ô theo bản đọc CẢ HAI CHIỀU cho cả 14 ô: control VÀ options; đổi cờ ⇒ options MỚI (lõi chạy ngOnChanges), giữ cờ ⇒ cùng đối tượng', () => {
  const h = editHarness();
  assert.equal(h.fields.length, 14);
  const lock = (readOnly, isHold) => (name) => readOnly || (name === 'holdUntil' && !isHold);
  const snapshot = () => Object.fromEntries(h.fields.map((n) => [n, h.x.controlOptions[n]]));
  const expectState = (readOnly, isHold, label) => {
    const locked = lock(readOnly, isHold);
    for (const n of h.fields) {
      assert.equal(h.form.get(n).disabled, locked(n), `${label}: control ${n}`);
      assert.equal(h.x.controlOptions[n].disabled, locked(n), `${label}: options ${n}`);
    }
  };
  const step = (readOnly, isHold, label) => {
    const before = snapshot();
    const wasLocked = Object.fromEntries(h.fields.map((n) => [n, !!before[n].disabled]));
    h.x.load();
    h.respond({ ...BASE_DTO, readOnly, isHold });
    expectState(readOnly, isHold, label);
    for (const n of h.fields) {
      const changed = wasLocked[n] !== lock(readOnly, isHold)(n);
      assert.equal(h.x.controlOptions[n] !== before[n], changed, `${label}: ${n} ${changed ? 'đổi cờ ⇒ options MỚI' : 'giữ cờ ⇒ cùng đối tượng'}`);
    }
  };
  step(true, true, 'lần đầu: chỉ xem');
  step(false, true, 'chỉ xem → sửa được (tạm giữ)');
  step(false, true, 'giữ nguyên');
  step(false, false, 'hết tạm giữ ⇒ chỉ «Giữ phòng đến» khoá');
  step(true, false, 'sửa được → chỉ xem');
  step(true, false, 'giữ nguyên');
  step(false, true, 'chỉ xem → sửa được lần nữa');
});

test('A3 Mọi ô vẽ bằng ct-* của lõi đọc options qua `controlOptions.<ô>` (đổi tham chiếu ⇒ lõi thấy); ô màu chỉ khoá nhờ control', () => {
  const view = html('edit');
  for (const n of EDIT_FIELDS().filter((name) => !['ordererCustomerId', 'colorVisitors'].includes(name))) {
    assert.match(view, new RegExp(`\\[options\\]="controlOptions\\.${n}"`), `ô ${n} đọc options từ controlOptions`);
  }
  assert.match(view, /<g-color-swatches \[control\]="colorControl"/, 'g-color-swatches nhận FormControl (không nhận options) ⇒ chỉ khoá được qua control');
});

test('A2 Mỗi lượt nạp xoá dải báo cũ (không xoá khi khách sạn đổi); nạp lỗi thì đặt dải mới', () => {
  const h = editHarness();
  h.x.load();
  h.respondRaw({ ok: false, message: 'Máy chủ từ chối' });
  assert.equal(h.x.loadState, 'failed');
  assert.equal(h.x.topNote?.tone, 'error');
  assert.equal(h.x.topNote?.text, 'Máy chủ từ chối');
  h.x.load();   // «Thử lại»
  assert.equal(h.x.topNote, null, 'bấm «Thử lại» ⇒ dải đỏ cũ biến ngay');
  h.respond(BASE_DTO);
  assert.equal(h.x.topNote, null, '«Thử lại» thành công ⇒ không còn dải');
  assert.equal(h.x.loadState, 'ready');

  h.x.topNote = { tone: 'warn', text: 'ERR-STATE' };   // ERR-STATE khi lưu: dải vàng + «Tải lại»
  h.x.reloadable = true;
  h.x.load();
  assert.equal(h.x.topNote, null, '«Tải lại» ⇒ dải vàng biến');
  assert.equal(h.x.reloadable, false);
  h.respond(BASE_DTO);
  assert.equal(h.x.topNote, null);

  const locked = { tone: 'error', text: 'reservation.hotelChanged' };
  h.x.topNote = locked;
  h.x.hotelChanged = true;
  const observers = h.calls.observers.length;
  h.x.load();
  assert.equal(h.x.topNote, locked, 'khách sạn đã đổi ⇒ load() thoát sớm, dải «khách sạn đổi» GIỮ');
  assert.equal(h.calls.observers.length, observers, 'và không gọi nạp');
});

test('A1/b Nạp lỗi: chưa có bản đọc ⇒ khối «Thử lại»; ĐÃ có bản đọc ⇒ GIỮ thân + dải kèm «Tải lại» (ô đã sửa không mất)', () => {
  const first = editHarness();
  first.x.load();
  first.fail();
  assert.equal(first.x.loadState, 'failed', 'lỗi mạng lượt đầu ⇒ khối lỗi + «Thử lại»');
  assert.equal(first.x.topNote, null);

  const h = editHarness();
  h.x.load();
  h.respond(BASE_DTO);
  h.x.load();
  h.fail();
  assert.equal(h.x.loadState, 'ready', 'nạp lại lỗi mạng KHÔNG thay thân bằng khối lỗi');
  assert.equal(h.x.reloading, false);
  assert.equal(h.calls.gateStop, 1);
  assert.deepEqual([h.x.topNote?.tone, h.x.topNote?.text, h.x.reloadable], ['error', 'reservation.edit.loadError', true]);
  h.x.load();
  h.respondRaw({ ok: false, message: 'Đơn không còn' });
  assert.equal(h.x.loadState, 'ready');
  assert.deepEqual([h.x.topNote?.text, h.x.reloadable], ['Đơn không còn', true]);
  assert.equal(h.x.dto?.id, 1, 'bản đọc cũ còn nguyên');
});

test('b Nhánh lỗi / kết quả KHÔNG chạm cổng và trạng thái khi hộp đã đóng hoặc khách sạn đã đổi', () => {
  const closed = editHarness();
  closed.x.load();
  closed.respond(BASE_DTO);
  closed.x.load();
  closed.x.destroyed = true;
  closed.fail();
  assert.equal(closed.calls.gateStop, 0, 'hộp đã đóng ⇒ không chạm LoadGate (hẹn giờ đã huỷ)');
  assert.equal(closed.x.topNote, null);

  const moved = editHarness();
  moved.x.load();
  moved.x.hotelChanged = true;   // khách sạn đổi giữa lúc nạp
  moved.fail();
  assert.equal(moved.x.loadState, 'loading', 'lỗi tới sau khi khách sạn đổi ⇒ bỏ (như nhánh thành công)');
  assert.equal(moved.x.topNote, null);
  const view = raw('edit', 'reservation-edit-form.component.html');
  assert.match(view, /@else if \(loadState === 'failed'\) \{\s*(?:<!--[^]*?-->\s*)?@if \(!hotelChanged\) \{ <g-error-state [^>]*\(retry\)="load\(\)" \/> \}/, 'khách sạn đổi ⇒ không vẽ «Thử lại» vô tác dụng');
});

test('Mẫu Sửa đơn: thân giữ khi nạp lại (is-loading theo bodyView), khung xương chỉ ở lượt đầu, nút ghi khoá theo `reloading`, dải báo có NOFIELD-OK', () => {
  const view = html('edit');
  assert.match(view, /@if \(loadState === 'loading' \|\| loadGate\.pending\) \{/, 'khung xương chỉ theo lượt nạp ĐẦU (loadState / loadGate)');
  assert.match(view, /<div class="g-sidebar" \[class\.is-loading\]="bodyView\.dim" \[attr\.aria-busy\]="reloading">/);
  for (const call of ['save(false)', 'save(true)', 'confirmHold()']) {
    assert.match(view, new RegExp(`\\[disabled\\]="[^"]*\\breloading\\b[^"]*" \\(click\\)="${call.replace(/[()]/g, '\\$&')}"`), `nút ${call} khoá khi đang nạp lại`);
  }
  assert.match(raw('edit', 'reservation-edit-form.component.html'), /@if \(topNote\) \{\s*<!-- NOFIELD-OK: [^>]+-->\s*<div class="g-note"/, 'dải báo đầu hộp nói rõ vì sao không thuộc ô nào');
  const source = ts('edit');
  assert.match(source, /ngOnDestroy\(\): void \{[^}]*this\.reloadGate\.dispose\(\);/, 'huỷ hẹn giờ cổng nạp lại khi hộp đóng');
  assert.match(source, /readonly reloadGate = new LoadGate\(/);
});

// ───────────────────────── (C) withDisabled ở reservation.ui.util.ts ─────────────────────────

test('g withDisabled dùng chung: ở reservation.ui.util.ts, MỌI hộp nhập từ đó; create.util KHÔNG còn xuất lại (bản mẫu sample đã xoá, decisions #127)', () => {
  assert.equal(typeof real.withDisabled, 'function');
  const base = { key: 'a', disabled: false };
  assert.equal(real.withDisabled(base, false), base, 'cùng cờ ⇒ cùng đối tượng');
  const locked = real.withDisabled(base, true);
  assert.notEqual(locked, base);
  assert.equal(locked.disabled, true);
  assert.equal(real.withDisabled(locked, true), locked);
  assert.equal(real.withDisabled(null, true), null);
  assert.match(raw('reservation.ui.util.ts'), /export function withDisabled</);
  assert.doesNotMatch(raw('reservation.create.util.ts'), /export function withDisabled/);
  assert.doesNotMatch(raw('reservation.create.util.ts'), /export \{[^}]*\bwithDisabled\b[^}]*\} from/, 'create.util không còn dòng xuất lại (chỉ bản mẫu sample cần, đã xoá)');
  for (const [folder, file] of [['edit', 'reservation-edit-form'], ['check-out', 'reservation-check-out-form'], ['room', 'reservation-room-form'], ['create', 'reservation-create-form']]) {
    const text = raw(folder, `${file}.component.ts`);
    assert.match(text, /import \{[^}]*\bwithDisabled\b[^}]*\} from '\.\.\/reservation\.ui\.util';/, `${file} nhập withDisabled từ ui.util`);
    assert.doesNotMatch(text.match(/import \{[^}]*\} from '\.\.\/reservation\.create\.util';/g)?.join('\n') ?? '', /\bwithDisabled\b/, `${file} không nhập từ create.util`);
  }
});

// ───────────────────────── (B) KHÁCH TRONG PHÒNG ─────────────────────────

const ROOM_IN = { id: 5, status: 3, roomCode: '103', roomTypeName: 'Deluxe', checkInTime: '2026-12-01T14:00:00', checkOutTime: '2026-12-05T12:00:00', actualCheckInTime: '2026-12-01T15:10:00' };
const ROOM_BOOKED = { ...ROOM_IN, status: 1, actualCheckInTime: null };
const GUEST_MEMBERS = ['get mode(', 'pickHit(', 'switchToNew(', 'backToForm(', 'private onCardChanged(', 'async forceCreate(', 'private timeIssue(', 'private get times(', 'private stampOf(',
  'private modeInvalid(', 'private blocked(', 'async save(', 'async useCandidate('];

/** Hộp Khách giả: mã THẬT của các thành viên trên; form THẬT dựng theo đúng danh sách ô của constructor, validator giờ nối như constructor. */
function guestHarness(mode = 'new', over = {}) {
  const { FormGroup, FormControl, Validators } = forms;
  const source = ts('guest');
  const names = [...source.match(/this\.form = this\.fb\.group\(\{([\s\S]*?)\}\);/)[1].matchAll(/(\w+): \[/g)].map((m) => m[1]);
  assert.ok(names.includes('identificationType') && names.length >= 15, 'đọc được danh sách ô của constructor');
  const form = new FormGroup(Object.fromEntries(names.map((n) => [n, new FormControl(n === 'identificationType' ? { value: null, disabled: true } : null)])));
  for (const n of real.GUEST_REQUIRED[mode]) form.get(n).setValidators(Validators.required);
  for (const c of Object.values(form.controls)) c.updateValueAndValidity({ emitEvent: false });   // trong ứng dụng, gắn control vào template tính lại hợp lệ (setValidators một mình không tính)
  const calls = { sent: [], reveal: 0, close: [], changed: 0, snack: [], confirm: 0, used: 0, markChecks: 0, placed: [] };
  const script = [];
  const state = {
    data: { mode, room: ROOM_IN, guest: { id: 9, checkInTime: '2026-12-01T15:10:00' }, allGuests: [{ id: 9, checkOutTime: null }], systemDate: '2026-12-02T00:00:00', marks: { actualMax: '2026-12-02T23:59', limit: '2026-12-02T23:59', receivedAt: 0 }, roleKey: { ManageGuest: 'g' }, onChanged: () => { calls.changed++; }, ...over.data },
    form, busy: false, hotelChanged: false, destroyed: false, step: 'form', candidates: [], outcome: null, nameMismatch: false, serverNote: null, idTypeAuto: false, nationalityOptions: [{ id: 1, code: 'VN', name: 'Việt Nam' }],
    controlOptions: { identificationType: { key: 'identificationType', disabled: true } }, roleContext: { currentDepartment: 1, accountInfo: { id: 1 } }, intent: { tag: 'intent' }, forceIntent: { tag: 'force' },
    cdr: { markForCheck() { calls.markChecks++; } }, dialog: { getDialogById: () => null }, responseAdapter: adapter, gSnack: { info: (m) => calls.snack.push(m) },
    service: { addGuest: (d) => ({ tag: 'addGuest', d }), addNewGuest: (d) => ({ tag: 'addNewGuest', d }), updateGuestTime: (d) => ({ tag: 'updateGuestTime', d }), removeGuest: (d) => ({ tag: 'removeGuest', d }) },
    hasRole: () => true, close: (value) => { calls.close.push(value); }, revealFieldErrors: async () => { calls.reveal++; }, askConfirm: async () => { calls.confirm++; return over.confirm ?? true; },
    ...(over.spyUse ? { useCandidate: async () => { calls.used++; } } : {}),
    ...over.state,
  };
  const x = box('guest', GUEST_MEMBERS, {
    GUEST_OPEN_NEW: /export const GUEST_OPEN_NEW = '([^']+)'/.exec(raw('guest', 'reservation-guest-form.component.ts'))[1],
    cleaned: real.cleaned, autoIdType: real.autoIdType, defaultNationalityId: real.defaultNationalityId, withDisabled: real.withDisabled, dateKey: real.dateKey, timeKey: real.timeKey,
    guestTimeError: real.guestTimeError, isLastGuest: real.isLastGuest, toStamp: real.toStamp, liveActualMax: (m) => m?.actualMax ?? null, mustStop: real.mustStop, outcomeKind: real.outcomeKind,
    dupAccepted: real.dupAccepted, fingerprintOf: real.fingerprintOf, buildAddGuest: real.buildAddGuest, buildAddNewGuest: real.buildAddNewGuest, buildRemove: real.buildRemove, buildUpdateTime: real.buildUpdateTime,
    firstInvalidField: real.firstInvalidField, GUEST_MODE_FIELDS: real.GUEST_MODE_FIELDS, guestSaveBlock: real.guestSaveBlock, newGuestLanded: real.newGuestLanded, UNSAVED_CHANGES_DIALOG_ID: 'unsaved',
    newReservationIntent: () => ({ tag: 'use' }), placeServerFieldError: (f, field, message) => { calls.placed.push([field, message]); f.get(field)?.setErrors({ server: message }); return !!f.get(field); },
    sendWithIntent: async (_intent, _fingerprint, call) => {
      const step = script.shift();
      calls.sent.push(call('rid'));
      if (step instanceof Error) throw step;
      return step;
    },
  }, state);
  x.script = script;
  /** Đặt kịch bản trả lời của máy chủ cho lần gửi kế tiếp. */
  const reply = (res, outcome = {}, attempt = {}) => script.push({ res, outcome: { ok: true, code: '', field: '', message: '', ...outcome }, attempt: { ownRepeat: false, sameContent: false, requestId: 'rid', ...attempt } });
  return { x, form, calls, reply, script };
}

/** Điền mọi ô bắt buộc của chế độ bằng giá trị hợp lệ. */
const fillRequired = (h, mode) => { for (const n of real.GUEST_REQUIRED[mode]) h.form.get(n).setValue(n === 'fullName' ? 'Nguyễn A' : 1); };
const HIT = { id: 41, fullName: 'Khách cũ', identificationCard: '012345678901', identificationType: 1, nationalityId: 1, phone: '0901', email: 'k@x.vn' };

test('f pickHit: chọn hồ sơ gợi ý ⇒ BƯỚC hồ sơ trùng với đúng hồ sơ đó (outcome Hit, candidateId gán sẵn); đang gửi / khách sạn đổi ⇒ bỏ qua', () => {
  const h = guestHarness('new');
  h.x.serverNote = { tone: 'error', text: 'cũ' };
  h.x.nameMismatch = true;
  h.x.pickHit(HIT);
  assert.equal(h.x.step, 'duplicate');
  assert.equal(h.x.outcome, 'Hit');
  assert.deepEqual(h.x.candidates.map((c) => [c.id, c.fullName, c.identificationCard]), [[41, 'Khách cũ', '012345678901']]);
  assert.equal(h.form.get('candidateId').value, 41);
  assert.equal(h.x.nameMismatch, false);
  assert.equal(h.x.serverNote, null);
  for (const flag of ['busy', 'hotelChanged']) {
    const g = guestHarness('new', { state: { [flag]: true } });
    g.x.pickHit(HIT);
    assert.equal(g.x.step, 'form', `${flag} ⇒ không đổi bước`);
    assert.deepEqual(g.x.candidates, []);
  }
});

test('f switchToNew: đóng hộp Khách cũ với GUEST_OPEN_NEW (hộp đơn mở Khách mới); đang gửi ⇒ không đóng', () => {
  const h = guestHarness('pick');
  h.x.switchToNew();
  assert.deepEqual(h.calls.close, ['openNewGuest']);
  const busy = guestHarness('pick', { state: { busy: true } });
  busy.x.switchToNew();
  assert.deepEqual(busy.calls.close, []);
});

test('f backToForm: về bước form, bỏ ứng viên + kết cục + hồ sơ đã chọn, GIỮ mọi ô đã nhập', () => {
  const h = guestHarness('new');
  h.form.get('fullName').setValue('Nguyễn A');
  h.x.pickHit(HIT);
  h.x.backToForm();
  assert.equal(h.x.step, 'form');
  assert.deepEqual(h.x.candidates, []);
  assert.equal(h.x.outcome, null);
  assert.equal(h.form.get('candidateId').value, null);
  assert.equal(h.form.get('fullName').value, 'Nguyễn A');
});

test('e onCardChanged: Số giấy tờ có/không ⇒ mở/khoá + xoá Loại, ghi khoá vào options (đổi ⇒ options MỚI, giữ ⇒ cùng đối tượng), tự điền Loại, người dùng chọn tay không bị đè', () => {
  const h = guestHarness('new');
  const type = h.form.get('identificationType');
  const options0 = h.x.controlOptions.identificationType;
  assert.equal(type.disabled, true);

  h.form.get('nationalityId').setValue(1);
  h.form.get('identificationCard').setValue('012345678901');
  h.x.onCardChanged();
  assert.equal(type.disabled, false, 'có Số ⇒ mở Loại');
  assert.equal(h.x.controlOptions.identificationType.disabled, false, 'options cũng mở — ô dựng lại (về từ bước hồ sơ trùng) không bị khoá nhầm');
  assert.notEqual(h.x.controlOptions.identificationType, options0, 'đổi cờ ⇒ options MỚI');
  assert.equal(type.value, real.GUEST_ID_TYPE?.CitizenId ?? 1, 'Việt Nam + 12 chữ số ⇒ tự điền Căn cước');
  assert.equal(h.x.idTypeAuto, true);

  const options1 = h.x.controlOptions.identificationType;
  h.form.get('identificationCard').setValue('012345678902');
  h.x.onCardChanged();
  assert.equal(h.x.controlOptions.identificationType, options1, 'giữ cờ ⇒ cùng đối tượng (ô đang gõ không bị dựng lại)');

  h.x.idTypeAuto = false;
  type.setValue(3);   // người dùng chọn tay
  h.form.get('identificationCard').setValue('0123456789012');
  h.x.onCardChanged();
  assert.equal(type.value, 3, 'chọn tay ⇒ không đè');

  h.form.get('identificationCard').setValue('  ');
  h.x.onCardChanged();
  assert.equal(type.disabled, true, 'Số trống ⇒ khoá Loại');
  assert.equal(type.value, null, 'và xoá Loại');
  assert.equal(h.x.controlOptions.identificationType.disabled, true, 'options khoá theo');
  assert.equal(h.x.idTypeAuto, false);
});

test('f forceCreate: chỉ khi kết cục là Duplicate và không bận; hỏi xác nhận rồi gửi lại với force; huỷ xác nhận ⇒ không gửi; hộp đóng sau xác nhận ⇒ dừng', async () => {
  const sent = [];
  const make = (over = {}) => {
    const h = guestHarness('new', over);
    h.x.save = async (force) => { sent.push(force); };
    return h;
  };
  for (const state of [{ outcome: 'Existing' }, { outcome: 'Duplicate', busy: true }, { outcome: 'Duplicate', hotelChanged: true }]) {
    const h = make({ state });
    await h.x.forceCreate();
    assert.equal(h.calls.confirm, 0, JSON.stringify(state));
  }
  assert.deepEqual(sent, []);
  const declined = make({ state: { outcome: 'Duplicate' }, confirm: false });
  await declined.x.forceCreate();
  assert.equal(declined.calls.confirm, 1);
  assert.deepEqual(sent, [], 'không đồng ý ⇒ không gửi');
  const closing = make({ state: { outcome: 'Duplicate' } });
  closing.x.askConfirm = async () => { closing.x.destroyed = true; return true; };
  await closing.x.forceCreate();
  assert.deepEqual(sent, [], 'hộp đóng trong lúc hỏi ⇒ không gửi');
  const ok = make({ state: { outcome: 'Duplicate' } });
  await ok.x.forceCreate();
  assert.deepEqual(sent, [true], 'đồng ý ⇒ gửi lại với force = true');
});

test('f timeIssue: lỗi cận giờ đặt ĐÚNG ô (vào ⇒ Giờ vào, rời ⇒ Giờ rời), Giờ rời thiếu khi có ngày, khách cuối của phòng đang ở; chế độ khác không kiểm', () => {
  const day = (stamp) => real.stampToDate(`${stamp}T00:00`);
  const make = (mode, form, extra = {}) => {
    const h = guestHarness(mode, extra);
    for (const [name, value] of Object.entries(form)) h.form.get(name).setValue(value);
    return h;
  };
  const issue = (h, name) => h.x.timeIssue(name, h.form.get(name));
  const key = (e) => (e ? Object.keys(e)[0] : null);

  const early = make('time', { inDate: day('2026-11-30'), inTime: '10:00', outDate: null, outTime: null });
  assert.equal(key(issue(early, 'inTime')), 'inBeforeArrival', 'vào trước ngày nhận ⇒ lỗi ở Giờ vào');
  assert.equal(issue(early, 'inTime').inBeforeArrival.messageKey, 'reservation.guest.err.time.inBeforeArrival');
  assert.equal(issue(early, 'outTime'), null, 'lỗi của vào không bôi đỏ Giờ rời');

  const reversed = make('time', { inDate: day('2026-12-01'), inTime: '16:00', outDate: day('2026-12-01'), outTime: '15:00' });
  assert.equal(key(issue(reversed, 'outTime')), 'outBeforeIn', 'rời trước vào ⇒ lỗi ở Giờ rời');
  assert.equal(issue(reversed, 'inTime'), null);
  assert.equal(issue(reversed, 'outDate'), null, 'ô Ngày rời không mang lỗi giờ');

  const missing = make('time', { inDate: day('2026-12-01'), inTime: '16:00', outDate: day('2026-12-01'), outTime: null });
  assert.deepEqual(issue(missing, 'outTime'), { required: true }, 'có ngày rời mà thiếu giờ ⇒ Giờ rời bắt buộc');

  const lastGuest = make('time', { inDate: day('2026-12-01'), inTime: '16:00', outDate: day('2026-12-01'), outTime: '17:00' });
  assert.equal(key(issue(lastGuest, 'outTime')), 'lastGuest', 'khách cuối của phòng đang ở không thể rời (R-06-09-19)');
  assert.equal(issue(lastGuest, 'outTime').lastGuest.messageKey, 'reservation.guest.err.lastGuest');
  const others = make('time', { inDate: day('2026-12-01'), inTime: '16:00', outDate: day('2026-12-01'), outTime: '17:00' }, { data: { allGuests: [{ id: 9, checkOutTime: null }, { id: 10, checkOutTime: null }] } });
  assert.equal(issue(others, 'outTime'), null, 'còn khách khác đang ở ⇒ được rời');
  const booked = make('time', { inDate: day('2026-12-01'), inTime: '16:00', outDate: day('2026-12-01'), outTime: '17:00' }, { data: { room: ROOM_BOOKED } });
  assert.equal(issue(booked, 'outTime'), null, 'phòng chưa nhận ⇒ không áp luật khách cuối');

  const pick = make('pick', { inDate: day('2026-11-30'), inTime: '10:00' });
  assert.equal(issue(pick, 'inTime'), null, 'chế độ thêm khách không kiểm giờ');
});

/** Một hộp «Khách mới» hợp lệ sẵn sàng bấm nút chính. */
const readyNew = (over = {}) => { const h = guestHarness('new', over); fillRequired(h, 'new'); return h; };
const LANDED = { reservationRoomCustomerId: 77, customerId: 5, outcome: 'Created', messages: [] };

test('f save(): form còn lỗi ⇒ hiện lỗi bằng bộ lõi, không gửi; thiếu quyền ⇒ dải báo; đang ở bước hồ sơ trùng ⇒ useCandidate', async () => {
  const invalid = guestHarness('new');
  await invalid.x.save();
  assert.equal(invalid.calls.reveal, 1);
  assert.equal(invalid.calls.sent.length, 0);
  assert.equal(invalid.x.busy, false);

  const noRight = readyNew({ state: { hasRole: () => false } });
  await noRight.x.save();
  assert.equal(noRight.x.serverNote?.text, 'reservation.guest.noRight');
  assert.equal(noRight.calls.sent.length, 0);

  const duplicate = readyNew({ spyUse: true, state: { step: 'duplicate' } });
  await duplicate.x.save();
  assert.equal(duplicate.calls.used, 1);
  assert.equal(duplicate.calls.sent.length, 0);
});

test('f save(): thành công + đã có dòng khách ⇒ báo (nếu có lời nhắn), nạp lại danh sách, ĐÓNG hộp; «Created» mà không có dòng khách ⇒ GIỮ hộp + báo chưa ghi', async () => {
  const landed = readyNew();
  landed.reply({ ...LANDED, messages: ['Phòng chưa sạch'] });
  await landed.x.save();
  assert.deepEqual(landed.calls.close, [true]);
  assert.equal(landed.calls.changed, 1);
  assert.equal(landed.calls.snack.length, 1);
  assert.equal(landed.calls.sent[0].tag, 'addNewGuest');
  assert.equal(landed.x.busy, false);

  const ghost = readyNew();
  ghost.reply({ ...LANDED, reservationRoomCustomerId: 0 });
  await ghost.x.save();
  assert.deepEqual(ghost.calls.close, [], 'không đóng im lặng như đã lưu');
  assert.deepEqual([ghost.x.serverNote?.tone, ghost.x.serverNote?.text], ['error', 'reservation.guest.failed']);
  assert.equal(ghost.calls.changed, 0);
});

test('f save(): kết cục Existing / Duplicate ⇒ chuyển BƯỚC hồ sơ trùng với tóm tắt ứng viên (không đóng hộp)', async () => {
  const existing = readyNew();
  existing.reply({ outcome: 'Existing', customerId: 7, candidateIds: [], candidates: [], nameMismatch: false });
  await existing.x.save();
  assert.equal(existing.x.step, 'duplicate');
  assert.equal(existing.x.outcome, 'Existing');
  assert.deepEqual(existing.x.candidates.map((c) => c.id), [7], 'máy chủ cũ chỉ có mã ⇒ dòng «Hồ sơ khách số …»');
  assert.equal(existing.form.get('candidateId').value, 7, 'một ứng viên ⇒ chọn sẵn');
  assert.deepEqual(existing.calls.close, []);

  const many = readyNew();
  many.reply({ outcome: 'Duplicate', nameMismatch: true, candidateIds: [1, 2], candidates: [{ id: 1, fullName: 'A' }, { id: 2, fullName: 'B' }] });
  await many.x.save();
  assert.equal(many.x.step, 'duplicate');
  assert.equal(many.x.nameMismatch, true);
  assert.equal(many.form.get('candidateId').value, null, 'nhiều ứng viên ⇒ để người dùng chọn');
  assert.equal(many.form.get('candidateId').touched, false, 'bước mới mở KHÔNG đỏ');
});

test('f save(): ERR-DUP chỉ coi là thành công khi đúng lần đang làm; không thì giữ hộp + cảnh báo', async () => {
  const mine = readyNew();
  mine.reply(LANDED, { code: 'ERR-DUP' }, { ownRepeat: true, sameContent: true });
  await mine.x.save();
  assert.deepEqual(mine.calls.close, [true], 'lần bấm lại của chính mình + đã có dòng khách ⇒ thành công');

  const other = readyNew();
  other.reply(LANDED, { code: 'ERR-DUP' }, { ownRepeat: false });
  await other.x.save();
  assert.deepEqual(other.calls.close, []);
  assert.deepEqual([other.x.serverNote?.tone, other.x.serverNote?.text], ['warn', 'reservation.dupWarn']);
  assert.equal(other.calls.changed, 1, 'nạp lại danh sách để người dùng thấy bản đã ghi');
});

test('f save(): lỗi máy chủ có field ⇒ ĐÚNG ô + con trỏ; không field ⇒ dải cuối thân; ERR-STATE ⇒ cảnh báo + nạp lại; mất phản hồi ⇒ báo, giữ giá trị', async () => {
  const field = readyNew();
  field.reply(null, { ok: false, field: 'phone', message: 'Số điện thoại đã dùng' });
  await field.x.save();
  assert.deepEqual(field.calls.placed, [['phone', 'Số điện thoại đã dùng']]);
  assert.equal(field.calls.reveal, 1, 'đặt lỗi lên ô xong thì lõi nhảy tới ô');
  assert.equal(field.x.serverNote, null);
  assert.equal(field.x.busy, false);
  assert.deepEqual(field.calls.close, []);

  const none = readyNew();
  none.reply(null, { ok: false, message: 'Lỗi hệ thống' });
  await none.x.save();
  assert.deepEqual([none.x.serverNote?.tone, none.x.serverNote?.text], ['error', 'Lỗi hệ thống']);

  const state = readyNew();
  state.reply(null, { ok: false, code: 'ERR-STATE', message: 'Phòng đã đổi trạng thái' });
  await state.x.save();
  assert.deepEqual([state.x.serverNote?.tone, state.x.serverNote?.text, state.calls.changed], ['warn', 'Phòng đã đổi trạng thái', 1]);

  const lost = readyNew();
  lost.script.push(new Error('mạng'));
  await lost.x.save();
  assert.deepEqual([lost.x.serverNote?.tone, lost.x.serverNote?.text], ['warn', 'reservation.lost']);
  assert.equal(lost.x.busy, false);
  assert.equal(lost.form.get('fullName').value, 'Nguyễn A', 'giữ giá trị đã nhập');
});

test('f save(): mỗi chế độ gửi ĐÚNG lệnh (pick ⇒ addGuest, time ⇒ updateGuestTime, remove ⇒ removeGuest) và đóng khi bản ghi trả về khớp', async () => {
  const pick = guestHarness('pick');
  pick.form.get('customerId').setValue(41);
  pick.reply({ customerId: 41, reservationRoomCustomerId: 3 });
  await pick.x.save();
  assert.equal(pick.calls.sent[0].tag, 'addGuest');
  assert.deepEqual(pick.calls.close, [true]);

  const wrong = guestHarness('pick');
  wrong.form.get('customerId').setValue(41);
  wrong.reply({ customerId: 99 }, { code: 'ERR-DUP' }, { ownRepeat: true, sameContent: true });
  await wrong.x.save();
  assert.deepEqual(wrong.calls.close, [], 'ERR-DUP trả về hồ sơ KHÁC ⇒ không coi là thành công');

  const time = guestHarness('time');
  time.form.get('inDate').setValue(real.stampToDate('2026-12-01T00:00'));
  time.form.get('inTime').setValue('16:00');
  time.reply({ reservationRoomCustomerId: 9 });
  await time.x.save();
  assert.equal(time.calls.sent[0].tag, 'updateGuestTime');
  assert.deepEqual(time.calls.close, [true]);

  const remove = guestHarness('remove');
  remove.form.get('outDate').setValue(real.stampToDate('2026-12-01T00:00'));
  remove.form.get('outTime').setValue('16:30');
  remove.reply({ reservationRoomCustomerId: 9 });
  await remove.x.save();
  assert.equal(remove.calls.sent[0].tag, 'removeGuest');
  assert.deepEqual(remove.calls.close, [true]);
});

test('f useCandidate: chưa chọn hồ sơ ⇒ lỗi dưới ô bằng bộ lõi; chọn rồi ⇒ gán qua addGuest và đóng; kết quả khác hồ sơ ⇒ giữ hộp', async () => {
  const none = guestHarness('new', { state: { step: 'duplicate' } });
  await none.x.useCandidate();
  assert.equal(none.calls.reveal, 1);
  assert.equal(none.calls.sent.length, 0);

  const ok = guestHarness('new', { state: { step: 'duplicate' } });
  ok.form.get('candidateId').setValue(41);
  ok.reply({ customerId: 41 });
  await ok.x.useCandidate();
  assert.equal(ok.calls.sent[0].tag, 'addGuest');
  assert.deepEqual(ok.calls.close, [true]);
  assert.equal(ok.calls.changed, 1);

  const refused = guestHarness('new', { state: { step: 'duplicate' } });
  refused.form.get('candidateId').setValue(41);
  refused.reply(null, { ok: false, message: 'Phòng đầy' });
  await refused.x.useCandidate();
  assert.deepEqual(refused.calls.close, []);
  assert.equal(refused.x.serverNote?.text, 'Phòng đầy');
});

test('d/e Hộp Khách: kế thừa lớp nền (revealFieldErrors / askConfirm của lớp nền, không bản sao tay); controlOptions dựng MỘT lần; ngOnInit không gọi initFormWithDto', () => {
  const source = ts('guest');
  assert.match(source, /export class ReservationGuestFormComponent extends ReservationWriteBase /);
  assert.doesNotMatch(source, /private async askConfirm|private async revealErrors|focusFirstInvalid|markAllAsTouched|ConfirmationDialogComponent/);
  assert.equal((source.match(/getAllControlOptions\(/g) ?? []).length, 1);
  assert.doesNotMatch(source, /this\.initFormWithDto\(/);
  assert.doesNotMatch(source, /private (destroyed|asking|openedDepartment)\b|\n  (busy|hotelChanged) = false;/, 'trạng thái dùng chung do lớp nền giữ');
  assert.match(source, /ngOnDestroy\(\): void \{\s*for \(const s of this\.subscriptions\) s\.unsubscribe\(\);\s*this\.hitKey\$\.complete\(\);\s*\}/);
  const base = raw('reservation.write-base.ts');
  assert.match(base, /export async function revealInvalidFields\(/);
  assert.match(base, /class ReservationWriteBase extends WriteDialogBase</);
  assert.match(raw('..', '..', 'shared', 'write-dialog.base.ts'), /protected askConfirm\(data: ConfirmationDialogData, size: string = this\.confirmSize\): Promise<boolean> \{\s*return this\.askOnce\([\s\S]*?protected async askOnce\([^)]*\)[^{]*\{\s*if \(this\.asking\) return false;/);
  assert.match(raw('guest', 'reservation-guest-form.component.html'), /<ct-select-for-api data-field="customerId"[^>]*\[dataSource\]="guestSearchUrl"/, 'h: ô Khách cũ vẫn dùng ct-select-for-api thẳng (G-5)');
  assert.match(raw('guest', 'reservation-guest-form.component.html'), /G-1 \/ G-5: ô TÌM của lõi dùng THẲNG \(tiền lệ ô Đối tác của Tạo đơn\)/, 'h: lý do ghi sẵn trong mẫu');
});
