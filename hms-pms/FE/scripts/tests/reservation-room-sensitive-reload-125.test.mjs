// =============================================================================
// reservation-room-sensitive-reload-125.test.mjs — «Nạp mượt» (#110) cho hai hộp còn lại sau «Sửa đơn»: «Thêm / sửa phòng» và «Đổi đối tác / Đổi loại phòng» (decisions #126; dev 2026-12-09 «sửa luôn hai hộp đó đi»).
// Mọi ca CHẠY mã thật của component với `this` giả (`_box-harness.mjs`) và FormGroup THẬT của @angular/forms (cờ dirty / touched, disable / enable là của Angular, không phải bản giả).
//   (A) CHUNG cho cả hai hộp: khung xương CHỈ ở lượt nạp ĐẦU (chưa có bản đọc); nạp LẠI giữ thân + ô đang sống, khoá nút ghi bằng cờ `reloading`, mờ theo `reloadView`; mỗi lượt xoá dải báo cũ
//       (trừ khi khách sạn đổi); nạp lại LỖI không xoá thân; nhánh kết quả / lỗi đi qua `settle` (hộp đã đóng không chạm cổng); lượt lỗi không để lại bản đọc nửa vời; Lưu dừng khi đang nạp lại.
//   (B) ĐỔI ĐỐI TÁC / LOẠI PHÒNG: nạp lại KHÔNG đặt lại ô người dùng đã chọn (đối tác / nhóm đã đổi / loại phòng / cách tính giá / lý do), không dựng lại nguồn ô; khoá theo quyền và điều kiện chặn CẢ HAI
//       chiều ở control VÀ options (`withDisabled`).
//   (C) THÊM / SỬA PHÒNG: nạp lại («Lưu và thêm mới», Xếp phòng đóng, «Tải lại») giữ ngày giờ / loại phòng / số khách đang nhập (thêm) hoặc ô ĐÃ sửa (sửa); nguồn Tồn không đổi ⇒ giữ mảng cũ.
//   (D) MẪU: thân bọc `is-loading` + `aria-busy`, nút ghi khoá khi nạp lại, lỗi «Thử lại» không vẽ khi khách sạn đổi, dải báo có NOFIELD-OK.
//   Giới hạn nói thẳng: KHÔNG dựng component Angular nên không có ngOnChanges thật của ct-* lõi — canh bằng cờ `options.disabled` + THAM CHIẾU options (điều kiện để lõi chạy lại); không thấy chớp / mờ thật
//   trên trình duyệt (đã chụp màn ở ui-snap, chỉ thấy bố cục tĩnh).
//   Đột biến trên BẢN SAO: đặt `RESERVATION_FE_DIR` (thư mục module; chép kèm `features/shared` cạnh nó). Chạy: `node --test scripts/tests/reservation-room-sensitive-reload-125.test.mjs`.
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { join } from 'node:path';
import { loadTs } from './_ts-loader.mjs';
import { DIR, box, html, listConst, raw } from './_box-harness.mjs';

let real;
let forms;
const cleanups = [];

before(async () => {
  const files = ['reservation.band.util.ts', 'reservation.dialog.util.ts', 'reservation.detail.util.ts', 'reservation.edit.util.ts', 'reservation.satellite.util.ts', 'reservation.create.util.ts',
    'reservation.ui.util.ts', 'reservation.form.util.ts', 'reservation.util.ts'];
  const loaded = await Promise.all(files.map((name) => loadTs(join(DIR, name))));
  loaded.forEach((x) => cleanups.push(x.cleanup));
  real = Object.assign({}, ...loaded.map((x) => x.mod));
  await import('@angular/compiler');   // FormGroup THẬT (gói Angular biên dịch một phần cần JIT khi chạy ngoài ứng dụng — khuôn reservation-guest-112.test.mjs)
  forms = await import('@angular/forms');
});
after(() => cleanups.forEach((c) => c?.()));

/** Phong bì của máy chủ: thất bại ⇒ payload null (khác bản của Sửa đơn — hai hộp này tự kiểm `reservation` / `context` có hay không). */
const adapter = {
  payload: (res) => (res && res.ok !== false ? (res.data ?? null) : null),
  mutation: (res) => ({ ok: !!res && res.ok !== false && !!res.data, message: res?.message ?? '' }),
};
const f = { day: (v) => `D(${v})`, stamp: (v) => `S(${v})`, time: (v) => `T(${v})` };
const makeGate = (calls) => ({
  pending: false, shown: false,
  start() { calls.gateStart++; this.pending = true; },
  stop() { if (!this.pending) return; calls.gateStop++; this.pending = false; this.shown = false; },   // như LoadGate thật: stop() khi không có lượt nạp là không làm gì
});
const newCalls = () => ({ observers: [], gateStart: 0, gateStop: 0, marks: 0, reveal: 0, writes: 0, preview: 0, quote: 0, stock: 0, posted: 0, load: 0, done: 0 });
const watchLoadState = (x) => {
  const history = [];
  let current = 'loading';
  Object.defineProperty(x, 'loadState', { get: () => current, set: (value) => { current = value; history.push(value); } });
  return history;
};
const ROOM_DTO = {
  id: 5, reservationId: 1, status: 1, rentalType: 0, roomCode: '103', roomTypeId: 10, roomTypeName: 'Deluxe', checkInTime: '2026-12-02T14:00:00', checkOutTime: '2026-12-04T12:00:00',
  adults: 2, childrens: 0, babies: 0, isBreakfast: false, note: 'ghi chú cũ', actualCheckInTime: null, nights: 2,
};
const RES = {
  id: 1, partnerId: 9, partnerName: 'Công ty A', partnerGroupId: 7, partnerGroupName: 'Nhóm 7', bookingReference: 'BK-1', arrival: '2026-12-02T14:00:00', departure: '2026-12-04T12:00:00',
  readOnly: false, isBreakfast: true, rentalType: 0,
};
const CONTEXT = { systemDate: '2026-12-01T00:00:00', checkInTimeStandard: '14:00', checkOutTimeStandard: '12:00' };

// ───────────────────────── Hộp Đổi đối tác / Đổi loại phòng (giả) ─────────────────────────

const SENSITIVE_NAMES = ['partnerGroupId', 'target', 'priceMode', 'reason'];
const GROUPS = [{ id: 7, code: 'G7', name: 'Nhóm 7' }, { id: 8, code: 'G8', name: 'Nhóm 8' }];
const STOCKS = [{ roomTypeId: 10, roomTypeName: 'Deluxe', available: 3 }, { roomTypeId: 11, roomTypeName: 'Suite', available: 1 }];

/** Hộp Sensitive giả: mã THẬT của load / settle / failLoad / buildBand / applyOptions / applyLocks / onGroupFilter / bodyView / blockKey / save; form THẬT; nguồn nạp là bản ghi lệnh gọi. */
function sensitiveHarness({ mode = 'partner', granted = ['cpg', 'cp', 'crt'] } = {}) {
  const { FormGroup, FormControl, Validators } = forms;
  const calls = newCalls();
  const form = new FormGroup({ partnerGroupId: new FormControl(null), target: new FormControl(null, Validators.required), priceMode: new FormControl(1), reason: new FormControl('', Validators.required) });
  const gate = makeGate(calls);
  const controlOptions = Object.fromEntries(SENSITIVE_NAMES.map((n) => [n, { key: n, disabled: false }]));
  const room = mode === 'roomType' ? { ...ROOM_DTO, id: 3, roomTypeId: 10 } : undefined;
  const x = box('sensitive', ['load(', 'private settle(', 'private failLoad(', 'private buildBand(', 'private applyOptions(', 'private applyLocks(', 'private onGroupFilter(', 'get bodyView(', 'get mode(',
    'get canChangeGroup(', 'get currentId(', 'get blockKey(', 'private get permitted(', 'async save('], {
    bandCell: real.bandCell, roomBandCell: real.roomBandCell, stayBandCell: real.stayBandCell, BAND_FORMAT: f, takeReady: () => ({ subscribe: (observer) => { calls.observers.push(observer); } }),
    ReservationSensitiveFormComponent: { source: () => null }, partnerGroupChoices: real.partnerGroupChoices, partnerChoices: real.partnerChoices, partnerQueryOf: real.partnerQueryOf, intOrNull: real.intOrNull,
    keepList: real.keepList, withDisabled: real.withDisabled, reloadView: real.reloadView, dayOf: real.dayOf, map: (fn) => fn, catchError: (fn) => fn, of: (v) => ({ of: v }),
  }, {
    hotelChanged: false, destroyed: false, busy: false, reservation: null, room: null, context: null, topNote: null, reloadable: false, reloading: false, preview: null, previewLoading: false,
    partnerQuery: null, partnerInitial$: null, groupOptions: [], options: [], stocks: [], data: { mode, reservationId: 1, room, roleKey: { ChangePriceGroup: 'cpg', ChangePartner: 'cp', ChangeRoomType: 'crt' } },
    roleContext: { currentDepartment: 1 }, cdr: { markForCheck() { calls.marks++; } }, service: { partners: (key, active, groupId) => ({ pipe: () => ({ partnersOfGroup: groupId }) }) },
    responseAdapter: adapter, form, controlOptions, reloadGate: gate, hasRole: (key) => granted.includes(key), preview$: { next() { calls.preview++; } },
    readStopped(turn) { return this.hotelChanged || real.mustStop(this.destroyed, turn, this.roleContext.currentDepartment, false); },
    revealFieldErrors: async () => { calls.reveal++; }, write: async () => { calls.writes++; return { done: false }; },
  });
  const history = watchLoadState(x);
  const envelope = (reservation, context, roomDto, rows) => [{ data: reservation }, { data: context }, roomDto ? { data: roomDto } : null, rows ? { data: rows } : null];
  const rows = mode === 'roomType' ? STOCKS : GROUPS;
  const respond = (reservation = RES, context = CONTEXT, list = rows) => calls.observers.at(-1).next(envelope(reservation, context, room, list));
  return {
    x, calls, form, gate, history, controlOptions, room,
    ok: () => respond(), respond, fail: () => calls.observers.at(-1).error(new Error('mạng')),
    respondRaw: (detail, context = { data: CONTEXT }) => calls.observers.at(-1).next([detail, context, room ? { data: room } : null, { data: rows }]),
    /** Người dùng đã chọn đối tác 55, đổi nhóm sang 8, gõ lý do — như bấm / gõ thật (dirty + touched). */
    userPicks() {
      form.get('partnerGroupId').setValue(8, { emitEvent: false }); form.get('partnerGroupId').markAsDirty(); form.get('partnerGroupId').markAsTouched();
      form.get('target').setValue(55); form.get('target').markAsDirty(); form.get('target').markAsTouched();
      form.get('reason').setValue('khách đổi ý'); form.get('reason').markAsDirty(); form.get('reason').markAsTouched();
    },
    invalidate() {},   // ô Đối tác bắt buộc còn trống ⇒ form đã sai
    submit: async () => { await x.save(); return { reveal: calls.reveal, writes: calls.writes }; },
  };
}

test('Đổi loại phòng: ô chọn chỉ liệt kê loại cùng kiểu lưu trú / «Không lưu trú» với phòng-đơn (R-06-04-34)', () => {
  const rows = [...STOCKS, { roomTypeId: 20, roomTypeName: 'Hội trường', available: 1, isNonLodging: true }, { roomTypeId: 21, roomTypeName: 'Hội trường nhỏ', available: 1, isNonLodging: true }];
  const ids = (h) => h.x.options.map((o) => o.id);

  const lodging = sensitiveHarness({ mode: 'roomType' });
  lodging.x.load();
  lodging.respond(RES, CONTEXT, rows);
  assert.deepEqual(ids(lodging), [10, 11]);

  const hall = sensitiveHarness({ mode: 'roomType' });
  Object.assign(hall.room, { roomTypeId: 20, isNonLodging: true });
  hall.x.load();
  hall.respond(RES, CONTEXT, rows);
  assert.deepEqual(ids(hall), [20, 21]);
  assert.deepEqual(hall.x.stocks.map((s) => s.roomTypeId), [20, 21]);
});

// ───────────────────────── Hộp Thêm / sửa phòng (giả) ─────────────────────────

const ROOM_HEADS = ['load(', 'private settle(', 'private failLoad(', 'private buildBand(', 'private fill(', 'private syncStayLocks(', 'private revalidateStay(', 'private applyStock(', 'get rentalType(', 'get checkedIn(',
  'get bodyView(', 'get mode(', 'async save('];

/** Hộp Phòng giả: mã THẬT của load / settle / failLoad / buildBand / fill / syncStayLocks / revalidateStay / applyStock / bodyView / save; form THẬT (mọi ô của ROOM_FIELDS). */
function roomHarness({ mode = 'add', status = 1 } = {}) {
  const { FormGroup, FormControl, Validators } = forms;
  const fields = listConst('room', 'ROOM_FIELDS');
  const calls = newCalls();
  const form = new FormGroup(Object.fromEntries(fields.map((n) => [n, new FormControl(n === 'isBreakfast' ? false : null)])));
  form.get('stayFrom').setValidators(Validators.required);
  form.get('roomTypeId').setValidators(Validators.required);
  form.get('stayFrom').updateValueAndValidity();
  form.get('roomTypeId').updateValueAndValidity();
  const gate = makeGate(calls);
  const controlOptions = Object.fromEntries(fields.map((n) => [n, { key: n, disabled: false }]));
  const room = mode === 'edit' ? { ...ROOM_DTO, status } : undefined;
  const x = box('room', ROOM_HEADS, {
    bandCell: real.bandCell, roomBandCell: real.roomBandCell, BAND_FORMAT: f, RENTAL: { Day: 0, Hour: 1 }, RESERVATION_STATUS: { Booked: 1, Checkin: 3 }, takeReady: () => ({ subscribe: (observer) => { calls.observers.push(observer); } }),
    ReservationRoomFormComponent: { source: () => null }, dayOf: real.dayOf, defaultStayParts: real.defaultStayParts, stampToDate: real.stampToDate, toStamp: real.toStamp, timeKey: real.timeKey,
    mergeReloaded: real.mergeReloaded, ROOM_FIELDS: fields, stayTimeLocks: real.stayTimeLocks, withDisabled: real.withDisabled, keepList: real.keepList, reloadView: real.reloadView,
    buildAddRoom: () => ({}), mustStop: real.mustStop,
  }, {
    hotelChanged: false, destroyed: false, busy: false, reservation: null, room: null, context: null, topNote: null, reloadable: false, reloading: false, filled: false, stocks: [], typeOptions: [], stockSeq: 0,
    minCheckIn: null, minCheckOut: null, manual: { open: false, price: null, reason: '' }, intent: {}, turn: 1, stay: { checkIn: '2026-12-01T14:00', checkOut: '2026-12-02T12:00' },
    data: { mode, reservationId: 1, room, roleKey: { AddRoom: 'add', EditRoom: 'edit', ShortenStay: 'sh' }, onChanged() {} },
    roleContext: { currentDepartment: 1 }, cdr: { markForCheck() { calls.marks++; } }, service: {}, responseAdapter: adapter, form, controlOptions, reloadGate: gate, hasRole: () => true,
    quote$: { next() { calls.quote++; } }, loadPosted() { calls.posted++; }, refreshStock() { calls.stock++; }, refreshCheckOutMin() {},
    readStopped(turn) { return this.hotelChanged || real.mustStop(this.destroyed, turn, this.roleContext.currentDepartment, false); },
    revealFieldErrors: async () => { calls.reveal++; }, notifyDone() { calls.done++; },
    write: async () => { calls.writes++; return { done: true, kind: 'ok', saved: { reservationId: 1, reservationRoomId: 9, warnings: [] } }; },
  });
  const history = watchLoadState(x);
  const respond = (reservation = RES, context = CONTEXT, roomDto = room) => calls.observers.at(-1).next([{ data: reservation }, { data: context }, roomDto ? { data: roomDto } : null, null]);
  return {
    x, calls, form, gate, history, controlOptions, fields, room,
    ok: () => respond(), respond, fail: () => calls.observers.at(-1).error(new Error('mạng')),
    respondRaw: (detail, context = { data: CONTEXT }) => calls.observers.at(-1).next([detail, context, room ? { data: room } : null, null]),
    /** Làm form sai (Ngày trả bắt buộc mà trống) sau lượt nạp — nạp lại của hộp Sửa đè ô chưa sửa nên phải đặt sau `ok()`. */
    invalidate() { form.get('stayTo').setValidators(Validators.required); form.get('stayTo').setValue(null); form.get('stayTo').updateValueAndValidity(); },
    submit: async () => { await x.save(false); return { reveal: calls.reveal, writes: calls.writes }; },
  };
}

const HARNESSES = [
  ['Đổi đối tác', () => sensitiveHarness({ mode: 'partner' })],
  ['Đổi loại phòng', () => sensitiveHarness({ mode: 'roomType' })],
  ['Thêm phòng', () => roomHarness({ mode: 'add' })],
  ['Sửa phòng', () => roomHarness({ mode: 'edit' })],
];

// ───────────────────────── (A) CHUNG: vòng đời nạp ─────────────────────────

for (const [name, make] of HARNESSES) {
  test(`A1 ${name}: khung xương CHỈ ở lượt đầu; nạp LẠI giữ thân (loadState không đổi), khoá nút bằng cờ riêng, mờ theo reloadView`, () => {
    const h = make();
    h.x.load();
    assert.equal(h.x.loadState, 'loading', 'lượt ĐẦU: khung xương');
    assert.equal(h.x.reloading, false);
    assert.equal(h.calls.gateStart, 0, 'lượt đầu không đụng cổng nạp lại');
    h.ok();
    assert.equal(h.x.loadState, 'ready');
    assert.deepEqual(h.history, ['loading', 'ready']);
    assert.equal(h.calls.gateStop, 0, 'cổng nạp lại chưa từng bật ⇒ settle không làm gì');

    h.x.load();   // «Tải lại» / sau Lưu không đóng / sau Xếp phòng đóng
    assert.equal(h.x.loadState, 'ready', 'nạp lại KHÔNG đặt loadState = loading (thân và ô đang sống không bị thay bằng khung xương)');
    assert.deepEqual(h.history, ['loading', 'ready'], 'loadState không bị đổi lần nào trong lượt nạp lại');
    assert.equal(h.x.reloading, true);
    assert.equal(h.calls.gateStart, 1);
    assert.equal(h.x.bodyView.dim, false, 'chờ chưa quá 250 ms ⇒ chưa mờ');
    h.gate.shown = true;
    assert.equal(h.x.bodyView.dim, true, 'chờ quá ngưỡng ⇒ mờ nhẹ (is-loading của lõi)');
    assert.equal(h.x.bodyView.skeleton, false, 'không bao giờ khung xương khi nạp lại');
    h.ok();
    assert.equal(h.x.reloading, false);
    assert.equal(h.calls.gateStop, 1);
    assert.equal(h.x.loadState, 'ready');
    assert.deepEqual(h.history, ['loading', 'ready', 'ready'], 'chỉ gán lại ready, không qua loading');
  });

  test(`A2 ${name}: mỗi lượt nạp xoá dải báo cũ (không xoá khi khách sạn đổi); nạp lỗi thì đặt dải mới`, () => {
    const h = make();
    h.x.load();
    h.respondRaw({ ok: false, message: 'Máy chủ từ chối' });
    assert.equal(h.x.loadState, 'failed');
    assert.equal(h.x.topNote?.text, 'Máy chủ từ chối');
    h.x.load();   // «Thử lại»
    assert.equal(h.x.topNote, null, 'bấm «Thử lại» ⇒ dải đỏ cũ biến ngay');
    h.ok();
    assert.equal(h.x.topNote, null, '«Thử lại» thành công ⇒ không còn dải');

    h.x.topNote = { tone: 'warn', text: 'ERR-STATE' };   // ERR-STATE khi lưu: dải vàng + «Tải lại»
    h.x.reloadable = true;
    h.x.load();
    assert.equal(h.x.topNote, null, '«Tải lại» ⇒ dải vàng biến');
    assert.equal(h.x.reloadable, false);
    h.ok();
    assert.equal(h.x.topNote, null);

    const locked = { tone: 'error', text: 'reservation.hotelChanged' };
    h.x.topNote = locked;
    h.x.hotelChanged = true;
    const observers = h.calls.observers.length;
    h.x.load();
    assert.equal(h.x.topNote, locked, 'khách sạn đã đổi ⇒ load() thoát sớm, dải «khách sạn đổi» GIỮ');
    assert.equal(h.calls.observers.length, observers, 'và không gọi nạp');
    assert.equal(h.x.reloading, false, 'và không bật cờ nạp lại');
  });

  test(`A3 ${name}: nạp LẠI lỗi (mạng / máy chủ) GIỮ thân + ô đã nhập, chỉ hiện dải kèm «Tải lại»; bản đọc cũ còn nguyên`, () => {
    const h = make();
    h.x.load();
    h.ok();
    const before = h.x.reservation;
    h.x.load();
    h.fail();
    assert.equal(h.x.reservation, before, 'bản đọc cũ còn nguyên');
    assert.equal(h.x.loadState, 'ready', 'thân KHÔNG bị thay bằng khối lỗi vì một lần nạp lại lỗi');
    assert.deepEqual(h.history, ['loading', 'ready']);
    assert.equal(h.x.topNote?.tone, 'error', 'dải báo đỏ');
    assert.equal(h.x.reloadable, true, 'có nút «Tải lại»');
    assert.equal(h.x.reloading, false, 'hết khoá nút');
    assert.equal(h.calls.gateStop, 1);

    h.x.load();   // bấm «Tải lại»
    assert.equal(h.x.topNote, null);
    assert.equal(h.x.reloadable, false);
    h.respondRaw({ ok: false, message: 'ERR-STATE: đơn đã đổi' });
    assert.equal(h.x.loadState, 'ready', 'máy chủ trả lỗi khi nạp lại cũng không xoá thân');
    assert.equal(h.x.topNote?.text, 'ERR-STATE: đơn đã đổi');
    assert.equal(h.x.reloadable, true);
    assert.equal(h.x.reservation, before);
  });

  test(`A4 ${name}: nạp ĐẦU lỗi ⇒ khối lỗi «Thử lại» (mạng: không dải; máy chủ: dải kèm câu); lượt lỗi KHÔNG để lại bản đọc nửa vời nên «Thử lại» vẫn là lượt đầu`, () => {
    const h = make();
    h.x.load();
    h.fail();
    assert.equal(h.x.loadState, 'failed');
    assert.equal(h.x.topNote, null, 'lỗi mạng: chỉ khối lỗi, không dải');
    assert.equal(h.x.reloadable, false);
    assert.equal(h.x.reservation, null);

    h.x.load();   // «Thử lại»
    assert.equal(h.x.loadState, 'loading', 'Thử lại sau lỗi đầu ⇒ khung xương lại');
    assert.equal(h.x.reloading, false);
    assert.equal(h.calls.gateStart, 0);
    h.respond(RES, null);   // đơn đọc được nhưng ngữ cảnh KHÔNG ⇒ lượt hỏng một nửa
    assert.equal(h.x.loadState, 'failed');
    assert.equal(h.x.reservation, null, 'lượt hỏng một nửa không gán bản đọc');
    assert.equal(h.x.context, null);
    h.x.load();
    assert.equal(h.x.loadState, 'loading', 'vẫn là lượt đầu (không tưởng là «nạp lại» rồi bỏ khung xương)');
    h.ok();
    assert.equal(h.x.loadState, 'ready');
    assert.deepEqual(h.history, ['loading', 'failed', 'loading', 'failed', 'loading', 'ready']);
  });

  test(`A5 ${name}: kết quả / lỗi đi qua settle — hộp đã đóng không chạm cổng và bỏ kết quả; khách sạn đổi giữa chừng bỏ kết quả, mở khoá nút`, () => {
    const closed = make();
    closed.x.load();
    closed.ok();
    closed.x.load();
    closed.x.destroyed = true;
    const reservation = closed.x.reservation;
    closed.respond({ ...RES, bookingReference: 'BK-MOI' });
    assert.equal(closed.x.reservation, reservation, 'hộp đã đóng ⇒ bỏ kết quả');
    assert.equal(closed.x.reloading, false);
    assert.equal(closed.calls.gateStop, 0, 'hộp đã đóng ⇒ không chạm cổng (đã dispose)');

    const failing = make();
    failing.x.load();
    failing.ok();
    failing.x.load();
    failing.x.destroyed = true;
    failing.fail();
    assert.equal(failing.x.topNote, null, 'lỗi sau khi đóng hộp không đặt dải');
    assert.equal(failing.x.reloading, false);
    assert.equal(failing.calls.gateStop, 0, 'nhánh LỖI cũng không chạm cổng khi hộp đã đóng');

    const switched = make();
    switched.x.load();
    switched.ok();
    switched.x.load();
    switched.x.hotelChanged = true;
    switched.fail();
    assert.equal(switched.x.reloading, false, 'khách sạn đổi ⇒ vẫn mở khoá nút (settle chạy trước khi bỏ kết quả)');
    assert.equal(switched.calls.gateStop, 1);
    assert.equal(switched.x.topNote, null, 'kết quả của khách sạn cũ bị bỏ');
  });

  test(`A6 ${name}: đang nạp lại ⇒ Lưu không chạy (khoá cả hàm, không chỉ nút); hết nạp ⇒ đi tiếp tới kiểm form`, async () => {
    const h = make();
    h.x.load();
    h.ok();
    h.invalidate();
    h.x.load();
    const during = await h.submit();
    assert.deepEqual(during, { reveal: 0, writes: 0 }, 'đang nạp lại ⇒ Lưu dừng ngay');
    h.ok();
    h.invalidate();
    const after = await h.submit();
    assert.equal(after.reveal + after.writes, 1, 'nạp xong ⇒ Lưu đi tiếp (form chưa đủ ô ⇒ hiện lỗi ở ô)');
  });
}

// ───────────────────────── (B) ĐỔI ĐỐI TÁC / LOẠI PHÒNG ─────────────────────────

test('B1 Đổi đối tác — lượt ĐẦU đặt lại ô: nhóm về nhóm hiện tại, bỏ đối tác, chưa chạm, lọc đối tác theo nhóm', () => {
  const h = sensitiveHarness({ mode: 'partner' });
  h.x.load();
  h.ok();
  assert.equal(h.form.get('partnerGroupId').value, 7, 'nhóm hiện tại của đơn');
  assert.equal(h.form.get('target').value, null);
  assert.equal(h.form.touched, false, 'mở hộp KHÔNG có lỗi đỏ');
  assert.deepEqual(h.x.partnerQuery, { partnerGroupId: '7', activeOnly: 'true' });
  assert.deepEqual(h.x.partnerInitial$, { partnersOfGroup: 7 });
  assert.deepEqual(h.x.groupOptions.map((g) => g.id), [7, 8]);
  assert.equal(h.calls.preview, 1, 'lượt đầu xin xem trước');
});

test('B2 Đổi đối tác — nạp LẠI GIỮ ô người dùng đã chọn: đối tác, nhóm đã đổi, lý do, cờ đã chạm; nguồn ô đối tác không bị dựng lại', () => {
  const h = sensitiveHarness({ mode: 'partner' });
  h.x.load();
  h.ok();
  h.userPicks();
  h.x.partnerQuery = { partnerGroupId: '8', activeOnly: 'true' };   // như onGroupFilter(8) khi người dùng đổi nhóm
  h.x.partnerInitial$ = { partnersOfGroup: 8 };
  const query = h.x.partnerQuery;
  const initial = h.x.partnerInitial$;
  h.x.load();   // «Tải lại»
  h.ok();
  assert.equal(h.form.get('target').value, 55, 'đối tác đã chọn KHÔNG bị bỏ khi nạp lại');
  assert.equal(h.form.get('partnerGroupId').value, 8, 'nhóm người dùng đã đổi KHÔNG bị kéo về nhóm hiện tại');
  assert.equal(h.form.get('reason').value, 'khách đổi ý');
  assert.equal(h.form.get('target').touched, true, 'cờ đã chạm giữ (lỗi đang hiện của ô không biến mất khi nạp lại)');
  assert.equal(h.form.get('target').dirty, true);
  assert.equal(h.x.partnerQuery, query, 'bộ lọc đối tác đứng yên');
  assert.equal(h.x.partnerInitial$, initial, 'danh sách ban đầu của ô đối tác không bị gọi lại / dựng lại');
  assert.equal(h.calls.preview, 2, 'vẫn xin xem trước mới (số liệu có thể đã đổi)');
});

test('B3 Đổi đối tác — nạp lại: nhóm CHƯA đổi mà đơn vừa đổi nhóm (người khác sửa) ⇒ theo bản đọc mới và bỏ đối tác không còn thuộc nhóm; nhóm ĐÃ đổi ⇒ giữ nguyên', () => {
  const h = sensitiveHarness({ mode: 'partner' });
  h.x.load();
  h.ok();
  h.form.get('target').setValue(55);   // chọn đối tác nhưng KHÔNG đổi nhóm
  h.form.get('target').markAsDirty();
  h.x.load();
  h.respond({ ...RES, partnerGroupId: 8, partnerGroupName: 'Nhóm 8' });
  assert.equal(h.form.get('partnerGroupId').value, 8, 'nhóm chưa đổi ⇒ theo đơn mới');
  assert.equal(h.form.get('target').value, null, 'đối tác thuộc bộ lọc cũ ⇒ bỏ (như đổi nhóm bằng tay)');
  assert.deepEqual(h.x.partnerQuery, { partnerGroupId: '8', activeOnly: 'true' });

  const kept = sensitiveHarness({ mode: 'partner' });
  kept.x.load();
  kept.ok();
  kept.userPicks();
  kept.x.load();
  kept.respond({ ...RES, partnerGroupId: 9 });
  assert.equal(kept.form.get('partnerGroupId').value, 8, 'nhóm người dùng đã đổi ⇒ giữ dù đơn đổi nhóm');
  assert.equal(kept.form.get('target').value, 55);
});

test('B4 Đổi đối tác — nguồn ô chọn: nội dung không đổi ⇒ CHÍNH mảng cũ (ô không nhận nguồn mới); đổi ⇒ mảng mới; nhóm hiện tại đã Ngừng vẫn có mục «(Ngừng)»', () => {
  const h = sensitiveHarness({ mode: 'partner' });
  h.x.load();
  h.ok();
  const groups = h.x.groupOptions;
  const options = h.x.options;
  h.x.load();
  h.ok();
  assert.equal(h.x.groupOptions, groups, 'cùng nội dung ⇒ cùng mảng');
  assert.equal(h.x.options, options);
  h.x.load();
  h.respond(RES, CONTEXT, [...GROUPS, { id: 12, code: 'G12', name: 'Nhóm 12' }]);
  assert.notEqual(h.x.groupOptions, groups, 'có nhóm mới ⇒ mảng mới');
  assert.deepEqual(h.x.groupOptions.map((g) => g.id), [7, 8, 12]);

  const stopped = sensitiveHarness({ mode: 'partner' });
  stopped.x.load();
  stopped.respond({ ...RES, partnerGroupId: 99, partnerGroupName: 'Nhóm cũ' });
  assert.equal(stopped.x.groupOptions.at(-1).id, 99);
  assert.equal(stopped.x.groupOptions.at(-1).stopped, true);
  assert.equal(stopped.form.get('partnerGroupId').value, 99, 'ô nhóm không trống');
});

test('B5 Đổi loại phòng — nạp LẠI giữ loại phòng mới, cách tính giá, lý do và cờ đã chạm; nguồn Tồn không đổi ⇒ giữ mảng', () => {
  const h = sensitiveHarness({ mode: 'roomType' });
  h.x.load();
  h.ok();
  assert.deepEqual(h.x.options.map((o) => [o.id, o.current]), [[10, true], [11, false]]);
  h.form.get('target').setValue(11); h.form.get('target').markAsDirty(); h.form.get('target').markAsTouched();
  h.form.get('priceMode').setValue(2); h.form.get('priceMode').markAsDirty();
  h.form.get('reason').setValue('khách đổi ý'); h.form.get('reason').markAsDirty();
  const stocks = h.x.stocks;
  const options = h.x.options;
  h.x.load();
  h.ok();
  assert.equal(h.form.get('target').value, 11);
  assert.equal(h.form.get('priceMode').value, 2);
  assert.equal(h.form.get('reason').value, 'khách đổi ý');
  assert.equal(h.form.get('target').touched, true);
  assert.equal(h.x.stocks, stocks);
  assert.equal(h.x.options, options);
});

test('B6 Khoá theo quyền: thiếu ChangePriceGroup ⇒ ô Nhóm khoá ở control VÀ options (đổi cờ ⇒ options MỚI, giữ cờ ⇒ cùng đối tượng); nạp lại giữ khoá và không dựng lại options', () => {
  const h = sensitiveHarness({ mode: 'partner', granted: ['cp'] });
  const initial = { ...h.controlOptions };
  h.x.load();
  h.ok();
  assert.equal(h.form.get('partnerGroupId').disabled, true, 'control khoá');
  assert.equal(h.controlOptions.partnerGroupId.disabled, true, 'options khoá (ct-* lõi đặt lại control theo options khi dựng / đổi tham chiếu)');
  assert.notEqual(h.controlOptions.partnerGroupId, initial.partnerGroupId, 'đổi cờ ⇒ options MỚI');
  for (const n of ['target', 'priceMode', 'reason']) {
    assert.equal(h.form.get(n).disabled, false, `${n} không khoá`);
    assert.equal(h.controlOptions[n], initial[n], `${n}: giữ cờ ⇒ cùng đối tượng options`);
  }
  const locked = h.controlOptions.partnerGroupId;
  h.x.load();
  h.ok();
  assert.equal(h.form.get('partnerGroupId').disabled, true, 'nạp lại vẫn khoá');
  assert.equal(h.controlOptions.partnerGroupId, locked, 'nạp lại giữ khoá ⇒ KHÔNG đổi tham chiếu (ô đang gõ không bị dựng lại)');

  const granted = sensitiveHarness({ mode: 'partner' });
  granted.x.load();
  granted.ok();
  assert.equal(granted.form.get('partnerGroupId').disabled, false);
  assert.equal(granted.controlOptions.partnerGroupId.disabled, false);
});

test('B7 Khoá do điều kiện chặn (blockCode) CẢ HAI chiều: chặn ⇒ cả bốn ô khoá ở control VÀ options; hết chặn ⇒ mở lại, ô Nhóm vẫn khoá nếu thiếu quyền; nạp lại khi còn chặn giữ khoá', () => {
  const h = sensitiveHarness({ mode: 'partner', granted: ['cp'] });
  h.x.load();
  h.ok();
  h.x.preview = { blockCode: 'CHECKOUT' };
  h.x.applyLocks();
  for (const n of SENSITIVE_NAMES) {
    assert.equal(h.form.get(n).disabled, true, `${n}: control khoá`);
    assert.equal(h.controlOptions[n].disabled, true, `${n}: options khoá`);
  }
  const blocked = { ...h.controlOptions };
  h.x.load();
  h.ok();
  for (const n of SENSITIVE_NAMES) {
    assert.equal(h.form.get(n).disabled, true, `${n}: nạp lại khi còn chặn vẫn khoá`);
    assert.equal(h.controlOptions[n], blocked[n], `${n}: không đổi tham chiếu`);
  }
  h.x.preview = { blockCode: null };
  h.x.applyLocks();
  assert.equal(h.form.get('target').disabled, false, 'hết chặn ⇒ mở lại');
  assert.equal(h.form.get('reason').disabled, false);
  assert.equal(h.controlOptions.target.disabled, false);
  assert.equal(h.controlOptions.reason.disabled, false);
  assert.equal(h.form.get('partnerGroupId').disabled, true, 'thiếu quyền đổi nhóm ⇒ ô Nhóm vẫn khoá');
  assert.equal(h.controlOptions.partnerGroupId.disabled, true);

  const free = sensitiveHarness({ mode: 'partner' });
  free.x.load();
  free.ok();
  free.x.preview = { blockCode: 'X' };
  free.x.applyLocks();
  free.x.preview = null;
  free.x.applyLocks();
  assert.equal(free.form.get('partnerGroupId').disabled, false, 'có quyền đổi nhóm + hết chặn ⇒ ô Nhóm mở');
  assert.equal(free.controlOptions.partnerGroupId.disabled, false);
});

test('B8 Lượt xem trước về trong hộp thật (ngOnInit) khoá / mở qua applyLocks — không còn form.disable() một chiều', () => {
  const { FormGroup, FormControl } = forms;
  const form = new FormGroup({ partnerGroupId: new FormControl(null), target: new FormControl(7), priceMode: new FormControl(1), reason: new FormControl('') });
  let deliver = null;
  const controlOptions = Object.fromEntries(SENSITIVE_NAMES.map((n) => [n, { key: n, disabled: false }]));
  const x = box('sensitive', ['ngOnInit(', 'private buildBand(', 'private applyLocks(', 'get mode(', 'get canChangeGroup('], {
    bandCell: real.bandCell, roomBandCell: real.roomBandCell, stayBandCell: real.stayBandCell, BAND_FORMAT: f, withDisabled: real.withDisabled,
    watchControls: () => ({ unsubscribe() {} }), debounceTime: () => null, switchMap: () => null, intOrNull: real.intOrNull, RESERVATION_PRICE_MODE: { Keep: 1, Recalculate: 2 },
  }, {
    initFormWithDto() {}, controlOptions, priceModes: [{}, {}], subscriptions: [], form, load() {}, destroyed: false, partnerQuery: { partnerGroupId: '7', activeOnly: 'true' }, previewLoading: true, preview: null, stockIssue: null, reservation: null, room: null,
    data: { mode: 'partner', roleKey: { ChangePriceGroup: 'cpg' } }, hasRole: () => false, cdr: { markForCheck() {} },
    preview$: { pipe: () => ({ subscribe: (callback) => { deliver = callback; return { unsubscribe() {} }; } }), next() {} },
  });
  x.ngOnInit();
  deliver({ blockCode: 'CHECKOUT', blockMessage: 'Đã ghi công nợ' });
  assert.equal(form.get('target').disabled, true, 'chặn ⇒ khoá control');
  assert.equal(controlOptions.target.disabled, true, 'và options (dựng lại ô không mở nhầm)');
  assert.equal(x.previewLoading, false);
  deliver({ blockCode: null });
  assert.equal(form.get('target').disabled, false, 'xem trước sau không còn chặn ⇒ mở lại');
  assert.equal(controlOptions.target.disabled, false);
  assert.equal(form.get('partnerGroupId').disabled, true, 'thiếu quyền đổi nhóm ⇒ ô Nhóm khoá');
  x.partnerQuery = null;   // chưa có nhóm ⇒ ô Đối tác khoá tới khi có nhóm (cờ [disabled] của ô không đổi nên control phải khoá tay)
  deliver({ blockCode: 'X' });
  deliver({ blockCode: null });
  assert.equal(form.get('target').disabled, true, 'hết chặn mà chưa có nhóm ⇒ ô Đối tác vẫn khoá');
});

// ───────────────────────── (C) THÊM / SỬA PHÒNG ─────────────────────────

test('C1 Thêm phòng — nạp LẠI sau «Lưu và thêm mới»: giữ ngày giờ / loại phòng người dùng chọn, số khách + ghi chú về mặc định, không về khung xương, vẫn xin Tồn và báo giá mới', async () => {
  const h = roomHarness({ mode: 'add' });
  h.x.load();
  h.ok();
  assert.equal(h.form.get('adults').value, 1, 'lượt đầu điền mặc định');
  assert.equal(h.form.get('isBreakfast').value, true, 'bữa sáng theo đơn');
  assert.equal(h.calls.stock, 1);
  const stayFrom = h.form.get('stayFrom').value;
  h.form.patchValue({ roomTypeId: 11, adults: 3, childrens: 1, note: 'xin tầng cao', timeIn: '15:30' });
  h.form.get('roomTypeId').markAsDirty();

  await h.x.save(true);   // «Lưu và thêm mới»: ghi xong, đặt lại số khách + ghi chú rồi nạp lại
  assert.equal(h.calls.writes, 1);
  assert.equal(h.x.reloading, true, 'đang nạp lại');
  assert.equal(h.x.loadState, 'ready', 'KHÔNG về khung xương');
  assert.deepEqual(h.history, ['loading', 'ready']);
  assert.equal(h.form.get('adults').value, 1, 'số khách về mặc định');
  assert.equal(h.form.get('childrens').value, 0);
  assert.equal(h.form.get('note').value, '');
  assert.equal(h.form.get('roomTypeId').value, 11, 'loại phòng vừa chọn giữ');
  h.ok();
  assert.equal(h.form.get('stayFrom').value, stayFrom, 'ngày nhận người dùng đã đặt KHÔNG bị mặc định đè khi nạp lại');
  assert.equal(h.form.get('timeIn').value, '15:30', 'giờ nhận đã chỉnh giữ');
  assert.equal(h.form.get('roomTypeId').value, 11);
  assert.equal(h.calls.stock, 2, 'nạp lại xin Tồn mới (phòng vừa thêm làm đổi tồn)');
  assert.equal(h.calls.quote, 2, 'và xin báo giá mới');
  assert.equal(h.x.reloading, false);
});

test('C2 Sửa phòng — nạp lại chỉ đè ô CHƯA sửa; ô đã sửa giữ; dải đầu hộp dựng lại theo bản đọc mới', () => {
  const h = roomHarness({ mode: 'edit' });
  h.x.load();
  h.ok();
  assert.equal(h.form.get('adults').value, 2);
  h.form.get('note').setValue('ghi chú đang gõ');
  h.form.get('note').markAsDirty();
  h.form.get('adults').setValue(4);
  h.form.get('adults').markAsDirty();
  h.x.load();
  h.respond(RES, CONTEXT, { ...ROOM_DTO, adults: 2, childrens: 1, note: 'ghi chú từ máy chủ', roomCode: '205' });
  assert.equal(h.form.get('note').value, 'ghi chú đang gõ', 'ô đã sửa giữ');
  assert.equal(h.form.get('adults').value, 4);
  assert.equal(h.form.get('childrens').value, 1, 'ô chưa sửa lấy bản đọc mới');
  assert.equal(h.x.room.roomCode, '205');
  assert.equal(h.x.loadState, 'ready');
  assert.equal(h.calls.posted, 2, 'đêm đã ghi tiền đọc lại');
  assert.equal(h.calls.quote, 2);
});

test('C3 Khoá ngày nhận / giờ nhận theo trạng thái phòng-đơn (qua options): nạp lại giữ cờ ⇒ cùng đối tượng; Booked → Checkin ⇒ options MỚI + khoá', () => {
  const h = roomHarness({ mode: 'edit', status: 1 });
  h.x.load();
  h.ok();
  const first = { stayFrom: h.controlOptions.stayFrom, timeIn: h.controlOptions.timeIn, timeOut: h.controlOptions.timeOut };
  assert.equal(first.stayFrom.disabled, false);
  h.x.load();
  h.ok();
  for (const n of ['stayFrom', 'timeIn', 'timeOut']) assert.equal(h.controlOptions[n], first[n], `${n}: giữ cờ ⇒ cùng đối tượng options (ô đang gõ không dựng lại)`);
  h.x.load();
  h.respond(RES, CONTEXT, { ...ROOM_DTO, status: 3 });
  assert.equal(h.controlOptions.stayFrom.disabled, true, 'đã Check-in ⇒ Ngày nhận khoá');
  assert.equal(h.controlOptions.timeIn.disabled, true);
  assert.equal(h.controlOptions.timeOut.disabled, false);
  assert.notEqual(h.controlOptions.stayFrom, first.stayFrom, 'đổi cờ ⇒ options MỚI để lõi chạy ngOnChanges');
  assert.equal(h.controlOptions.timeOut, first.timeOut);
});

test('C4 Tồn nạp lại (applyStock): nội dung không đổi ⇒ giữ CHÍNH mảng nguồn của ô Loại phòng; đổi ⇒ mảng mới; chưa chọn loại ⇒ chọn sẵn loại còn phòng', () => {
  const h = roomHarness({ mode: 'add' });
  const stocks = [{ roomTypeId: 10, roomTypeName: 'Deluxe', available: 0 }, { roomTypeId: 11, roomTypeName: 'Suite', available: 2 }];
  h.x.applyStock({ data: stocks });
  assert.equal(h.form.get('roomTypeId').value, 11, 'loại còn phòng đầu tiên');
  const [list, types] = [h.x.stocks, h.x.typeOptions];
  h.x.applyStock({ data: stocks.map((s) => ({ ...s })) });
  assert.equal(h.x.stocks, list, 'cùng nội dung ⇒ cùng mảng');
  assert.equal(h.x.typeOptions, types);
  h.x.applyStock({ data: [{ roomTypeId: 10, roomTypeName: 'Deluxe', available: 4 }, stocks[1]] });
  assert.notEqual(h.x.stocks, list, 'tồn đổi ⇒ mảng mới');
  assert.equal(h.x.typeOptions, types, 'tên loại không đổi ⇒ nguồn của ô chọn giữ');
  assert.equal(h.form.get('roomTypeId').value, 11, 'loại đã chọn giữ');
});

// ───────────────────────── (D) MẪU ─────────────────────────

for (const [key, file] of [['sensitive', 'sensitive/reservation-sensitive-form.component.html'], ['room', 'room/reservation-room-form.component.html']]) {
  test(`D1 Mẫu ${key}: thân bọc is-loading + aria-busy; khung xương chỉ theo loadState / loadGate (không theo nạp lại); «Thử lại» không vẽ khi khách sạn đổi; dải báo có NOFIELD-OK`, () => {
    const view = html(key);
    assert.match(view, /<div class="g-stack g-stack--sm pms-cards-dense" \[class\.is-loading\]="bodyView\.dim" \[attr\.aria-busy\]="reloading">/, 'thân mờ nhẹ khi nạp lại + báo trình đọc màn hình');
    assert.match(view, /@if \(loadState === 'loading' \|\| loadGate\.pending\) \{\s*<g-skeleton/, 'khung xương CHỈ theo lượt nạp đầu');
    assert.ok(!/reloadGate|reloading\) \{\s*<g-skeleton/.test(view.slice(0, view.indexOf('<div class="g-stack g-stack--sm pms-cards-dense"'))), 'nạp lại không dựng khung xương');
    assert.match(view, /@else if \(loadState === 'failed'\) \{\s*@if \(!hotelChanged\) \{ <g-error-state [^>]*\(retry\)="load\(\)" \/> \}/, '«Thử lại» không vẽ khi khách sạn đổi');
    assert.match(raw(...file.split('/')), /<!-- NOFIELD-OK: [^>]+ -->\s*<div class="g-note"[^>]*role="alert">/, 'dải báo không gắn ô có lý do');
  });
}

test('D2 Mẫu: MỌI nút ghi khoá khi nạp lại (`reloading`) — Đổi đối tác / loại phòng một nút; Thêm / sửa phòng hai nút', () => {
  const sensitive = html('sensitive');
  const save = /<g-button shape="pill" raised icon="check" \[disabled\]="([^"]*)" \(click\)="save\(\)"/.exec(sensitive);
  assert.ok(save, 'nút Đổi');
  assert.match(save[1], /\breloading\b/);
  const room = html('room');
  const buttons = [...room.matchAll(/<g-button [^>]*\[disabled\]="([^"]*)" \(click\)="save\((true|false)\)"/g)];
  assert.equal(buttons.length, 2, 'Lưu và thêm mới + Lưu');
  for (const b of buttons) assert.match(b[1], /\breloading\b/, `save(${b[2]}) khoá khi nạp lại`);
});

test('D3 keepList: cùng nội dung ⇒ cùng mảng; khác ⇒ mảng mới; rỗng ⇒ giữ mảng cũ', () => {
  const a = [{ id: 1, name: 'A' }];
  assert.equal(real.keepList(a, [{ id: 1, name: 'A' }]), a);
  const next = [{ id: 1, name: 'B' }];
  assert.equal(real.keepList(a, next), next);
  const empty = [];
  assert.equal(real.keepList(empty, []), empty);
});
