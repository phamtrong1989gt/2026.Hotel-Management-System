// =============================================================================
// reservation-fix-1224b.test.mjs — ĐỢT SỬA SAU REVIEW ĐỘC LẬP 2026-12-24 (cụm A: Đặt phòng; dev chốt mặc định; CHỈ FE, không đổi nghiệp vụ / lệnh / quyền).
//   R2   «Lưu và thêm mới» ở hộp Thêm phòng: lưu xong hộp quay về «chưa nhập gì» ⇒ bấm «Đóng» ngay sau đó KHÔNG hỏi «Bỏ thông tin đã nhập?» (trước: `form.dirty` còn nguyên
//        vì chỉ `markAsUntouched`). HÀNH VI: chạy `save(true)` THẬT của component với FormGroup THẬT của Angular + `hasUnsavedInput` / `confirmClose` THẬT của ReservationWriteBase
//        (đọc nguyên văn từ `reservation.write-base.ts`); lần lưu LỖI thì vẫn phải hỏi (chưa ghi gì); sửa lại sau khi lưu xong thì hỏi lại.
//   R12-A hộp «Lưu giá»: cột Phòng của bảng thay đổi KHÔNG lặp tên loại — phòng chưa xếp «Chưa xếp · Deluxe · 2» (nhãn đã có loại), phòng đã xếp «P.301 · Deluxe». HÀNH VI: `buildRows` +
//        `roomLabel` THẬT của hộp với hàm thuần THẬT của reservation.detail.util.ts (priceRoomCell / unassignedRoomText / roomOrdinal).
//   Giới hạn nói thẳng: KHÔNG dựng component Angular (không DOM, không ngOnChanges của control lõi); «Đóng» được kiểm ở hàm hỏi (`confirmClose`) chứ không bấm nút thật.
//   Đột biến trên BẢN SAO ngoài git qua RESERVATION_FE_DIR (chép kèm `features/shared` cạnh thư mục module; kết quả ghi ở báo cáo agent).
//   Chạy: `node --test scripts/tests/reservation-fix-1224b.test.mjs`.
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { join } from 'node:path';
import typescript from 'typescript';
import { loadTs } from './_ts-loader.mjs';
import { DIR, box, code, listConst, member, raw, t } from './_box-harness.mjs';

let real;
let forms;
const cleanups = [];

before(async () => {
  const files = ['reservation.band.util.ts', 'reservation.dialog.util.ts', 'reservation.detail.util.ts', 'reservation.edit.util.ts', 'reservation.satellite.util.ts', 'reservation.create.util.ts',
    'reservation.ui.util.ts', 'reservation.form.util.ts', 'reservation.util.ts'];
  const loaded = await Promise.all(files.map((name) => loadTs(join(DIR, name))));
  loaded.forEach((x) => cleanups.push(x.cleanup));
  real = Object.assign({}, ...loaded.map((x) => x.mod));
  await import('@angular/compiler');   // FormGroup THẬT (khuôn reservation-room-sensitive-reload-125.test.mjs)
  forms = await import('@angular/forms');
});
after(() => cleanups.forEach((c) => c?.()));

// ───────────────────────── R2 — «Lưu và thêm mới» rồi «Đóng» ─────────────────────────

const ROOM_HEADS = ['load(', 'private settle(', 'private failLoad(', 'private buildBand(', 'private fill(', 'private syncStayLocks(', 'private revalidateStay(', 'private applyStock(', 'get rentalType(', 'get checkedIn(',
  'get bodyView(', 'get mode(', 'async save('];
const RES = { id: 1, partnerId: 9, partnerName: 'Công ty A', partnerGroupId: 7, partnerGroupName: 'Nhóm 7', bookingReference: 'BK-1', arrival: '2026-12-02T14:00:00', departure: '2026-12-04T12:00:00', readOnly: false, isBreakfast: true, rentalType: 0 };
const CONTEXT = { systemDate: '2026-12-01T00:00:00', checkInTimeStandard: '14:00', checkOutTimeStandard: '12:00' };
const adapter = {
  payload: (res) => (res && res.ok !== false ? (res.data ?? null) : null),
  mutation: (res) => ({ ok: !!res && res.ok !== false && !!res.data, message: res?.message ?? '' }),
};

/**
 * Lớp nền THẬT: `hasUnsavedInput` + `confirmClose` lấy NGUYÊN VĂN từ reservation.write-base.ts; `askDiscardInput` là bản ghi lệnh gọi (trả `answer`).
 * Mọi hộp con của ReservationWriteBase kế thừa đúng hai thành viên này, nên Đóng / dấu × của hộp Thêm phòng đi qua chúng.
 */
function discardGuard(form, answer = true) {
  const base = code(raw('reservation.write-base.ts'));
  const line = /\n {2}(readonly confirmClose = [^\n]*;)/.exec(base);
  assert.ok(line, 'không thấy dòng `readonly confirmClose` của ReservationWriteBase');
  const js = typescript.transpileModule(`class Base {\n${member(base, 'protected hasUnsavedInput(')}\n  ${line[1]}\n}`, { compilerOptions: { target: typescript.ScriptTarget.ES2022 } }).outputText;
  const asked = { n: 0 };
  const Base = new Function('askDiscardInput', `${js}\nreturn Base;`)(async () => { asked.n++; return answer; });
  return { asked, guard: Object.assign(new Base(), { form, dialog: {}, translate: { instant: t } }) };
}

/** Hộp Thêm phòng giả: mã THẬT của load / settle / fill / save …; form THẬT; ghi (`write`) là bản ghi lệnh gọi với kết quả chọn được. */
function roomAddHarness({ writeDone = true } = {}) {
  const { FormGroup, FormControl, Validators } = forms;
  const fields = listConst('room', 'ROOM_FIELDS');
  const calls = { observers: [], writes: 0, closed: 0, done: 0, changed: 0 };
  const form = new FormGroup(Object.fromEntries(fields.map((n) => [n, new FormControl(n === 'isBreakfast' ? false : null)])));
  form.get('stayFrom').setValidators(Validators.required);
  form.get('roomTypeId').setValidators(Validators.required);
  form.get('stayFrom').updateValueAndValidity();
  form.get('roomTypeId').updateValueAndValidity();
  const gate = { pending: false, shown: false, start() { this.pending = true; }, stop() { this.pending = false; this.shown = false; } };
  const controlOptions = Object.fromEntries(fields.map((n) => [n, { key: n, disabled: false }]));
  const x = box('room', ROOM_HEADS, {
    bandCell: real.bandCell, roomBandCell: real.roomBandCell, BAND_FORMAT: { day: (v) => `D(${v})`, stamp: (v) => `S(${v})`, time: (v) => `T(${v})` }, RENTAL: { Day: 0, Hour: 1 },
    RESERVATION_STATUS: { Booked: 1, Checkin: 3 }, takeReady: () => ({ subscribe: (observer) => { calls.observers.push(observer); } }),
    ReservationRoomFormComponent: { source: () => null }, dayOf: real.dayOf, defaultStayParts: real.defaultStayParts, stampToDate: real.stampToDate, toStamp: real.toStamp, timeKey: real.timeKey,
    mergeReloaded: real.mergeReloaded, ROOM_FIELDS: fields, stayTimeLocks: real.stayTimeLocks, withDisabled: real.withDisabled, keepList: real.keepList, reloadView: real.reloadView,
    buildAddRoom: () => ({}), mustStop: real.mustStop,
  }, {
    hotelChanged: false, destroyed: false, busy: false, reservation: null, room: null, context: null, topNote: null, reloadable: false, reloading: false, filled: false, stocks: [], typeOptions: [], stockSeq: 0,
    minCheckIn: null, minCheckOut: null, manual: { open: false, price: null, reason: '' }, intent: {}, turn: 1, stay: { checkIn: '2026-12-01T14:00', checkOut: '2026-12-02T12:00' },
    data: { mode: 'add', reservationId: 1, room: undefined, roleKey: { AddRoom: 'add', EditRoom: 'edit', ShortenStay: 'sh' }, onChanged() { calls.changed++; } },
    roleContext: { currentDepartment: 1 }, cdr: { markForCheck() {} }, service: {}, responseAdapter: adapter, form, controlOptions, reloadGate: gate, hasRole: () => true,
    quote$: { next() {} }, loadPosted() {}, refreshStock() {}, refreshCheckOutMin() {},
    readStopped(turn) { return this.hotelChanged || real.mustStop(this.destroyed, turn, this.roleContext.currentDepartment, false); },
    revealFieldErrors: async () => {}, notifyDone() { calls.done++; }, close() { calls.closed++; },
    write: async () => { calls.writes++; return writeDone ? { done: true, kind: 'ok', saved: { reservationId: 1, reservationRoomId: 9, warnings: [] } } : { done: false, kind: 'error', saved: null }; },
  });
  Object.defineProperty(x, 'loadState', { get() { return this._ls ?? 'loading'; }, set(v) { this._ls = v; } });
  const respond = () => calls.observers.at(-1).next([{ data: RES }, { data: CONTEXT }, null, null]);
  /** Người dùng gõ vào một ô (đúng cách Angular làm: giá trị đổi + cờ dirty của ô). */
  const type = (name, value) => { const c = form.get(name); c.setValue(value); c.markAsDirty(); };
  return { x, calls, form, respond, type };
}

/** Mở hộp, nạp xong, người dùng gõ vài ô: hộp ở trạng thái «đã sửa». */
function openedAndTyped(options) {
  const h = roomAddHarness(options);
  h.x.load();
  h.respond();
  assert.equal(h.x.loadState, 'ready');
  assert.equal(h.form.dirty, false, 'vừa mở: chưa sửa gì');
  h.type('roomTypeId', 11);   // ô bắt buộc — thiếu thì Lưu dừng ở bước hiện lỗi ô
  h.type('adults', 3);
  h.type('note', 'xin tầng cao');
  assert.equal(h.form.dirty, true, 'đã gõ ⇒ dirty');
  return h;
}

test('R2-1: «Lưu và thêm mới» xong ⇒ bấm «Đóng» NGAY KHÔNG hỏi «Bỏ thông tin đã nhập?» (đối chứng: trước khi lưu thì hỏi)', async () => {
  const h = openedAndTyped();
  const { asked, guard } = discardGuard(h.form);
  assert.equal(await guard.confirmClose(), true);
  assert.equal(asked.n, 1, 'đối chứng: hộp đã sửa mà chưa lưu ⇒ HỎI');

  await h.x.save(true);
  assert.equal(h.calls.writes, 1, 'đã ghi MỘT lần');
  assert.equal(h.calls.closed, 0, '«Lưu và thêm mới» giữ hộp');
  assert.equal(h.form.dirty, false, 'lưu xong ⇒ form quay về «chưa nhập gì»');
  assert.equal(h.form.get('adults').value, 1, 'số khách về mặc định (đặt lại như cũ)');
  assert.equal(h.form.get('note').value, '');

  assert.equal(await guard.confirmClose(), true, 'đóng được');
  assert.equal(asked.n, 1, 'KHÔNG hỏi lần nữa (không có gì chưa lưu)');
  h.respond();   // lượt nạp lại sau «Lưu và thêm mới» về
  assert.equal(h.form.dirty, false, 'nạp lại KHÔNG làm form «bẩn» trở lại');
  assert.equal(await guard.confirmClose(), true);
  assert.equal(asked.n, 1, 'vẫn không hỏi sau khi nạp lại xong');
});

test('R2-2: sau «Lưu và thêm mới» người dùng gõ tiếp ⇒ «Đóng» HỎI lại (cờ không bị tắt hẳn)', async () => {
  const h = openedAndTyped();
  const { asked, guard } = discardGuard(h.form, false);
  await h.x.save(true);
  h.respond();
  assert.equal(await guard.confirmClose(), true);
  assert.equal(asked.n, 0);
  h.type('note', 'phòng kế tiếp');
  assert.equal(await guard.confirmClose(), false, 'người dùng chọn «ở lại» ⇒ không đóng');
  assert.equal(asked.n, 1, 'gõ thêm ⇒ hỏi');
});

test('R2-3: lưu KHÔNG thành công ⇒ vẫn là hộp «đã sửa»: «Đóng» vẫn hỏi (chưa ghi gì, không được tắt cảnh báo)', async () => {
  const h = openedAndTyped({ writeDone: false });
  const { asked, guard } = discardGuard(h.form);
  await h.x.save(true);
  assert.equal(h.calls.writes, 1);
  assert.equal(h.form.dirty, true, 'ghi lỗi ⇒ dữ liệu chưa lưu, giữ cờ');
  assert.equal(h.form.get('adults').value, 3, 'giá trị người dùng nhập còn nguyên');
  await guard.confirmClose();
  assert.equal(asked.n, 1, 'phải hỏi');
});

test('R2-4: «Lưu» (đóng hộp) vẫn đóng như cũ — không đi qua nhánh «thêm mới»', async () => {
  const h = openedAndTyped();
  await h.x.save(false);
  assert.equal(h.calls.writes, 1);
  assert.equal(h.calls.closed, 1, 'đóng hộp sau khi lưu');
  assert.equal(h.calls.done, 1);
});

// ───────────────────────── R12-A — cột Phòng của hộp «Lưu giá» ─────────────────────────

/** Nhãn dịch giả: gần câu thật (vi.json) để so CHỮ, không so khoá. */
const viText = (key, p = {}) => {
  if (key === 'reservation.label.roomRef') return `Chưa xếp · ${p.type} · ${p.no}`;
  if (key === 'reservation.label.room') return `P.${p.code}`;
  if (key === 'reservation.price.source.manual') return 'Giá tay';
  if (key === 'reservation.price.source.rate') return 'Bảng giá';
  return key;
};

/** Hộp Lưu giá giả: `roomLabel` + `buildRows` THẬT của reservation-price-save.component.ts; lưới + xem trước là dữ liệu mẫu. */
function priceSaveHarness({ rows, changes, roomIds }) {
  const source = code(raw('detail', 'reservation-price-save.component.ts'));
  const heads = ['private roomLabel(', 'private buildRows('];
  const js = typescript.transpileModule(`class Box {\n${heads.map((h) => member(source, h)).join('\n')}\n}`, { compilerOptions: { target: typescript.ScriptTarget.ES2022 } }).outputText;
  const deps = { priceRoomCell: real.priceRoomCell, cellKey: real.cellKey, dayKey: real.dayKey, dayShort: real.dayShort, roomOrdinal: real.roomOrdinal, unassignedRoomText: real.unassignedRoomText };
  const Box = new Function(...Object.keys(deps), `${js}\nreturn Box;`)(...Object.values(deps));
  return Object.assign(new Box(), {
    translate: { instant: viText }, excludedKeys: new Set(), preview: { changes }, data: { grid: { rows }, roomIds }, footerLabel: null, changeRows: [], changeFooter: null,
  });
}

const change = (id, code, date, oldPrice, newPrice, sourceKind = 'RATE') => ({ reservationRoomId: id, roomCode: code, date, oldPrice, newPrice, source: sourceKind });

test('R12-A: phòng CHƯA xếp ⇒ «Chưa xếp · Deluxe · 2» (loại chỉ MỘT lần); phòng đã xếp ⇒ «P.301 · Deluxe»', () => {
  const x = priceSaveHarness({
    rows: [{ reservationRoomId: 1021, roomTypeName: 'Standard' }, { reservationRoomId: 1022, roomTypeName: 'Deluxe' }, { reservationRoomId: 1023, roomTypeName: 'Suite' }],
    changes: [change(1022, null, '2026-12-25T00:00:00', 1000000, 1100000), change(1023, '301', '2026-12-25T00:00:00', 2000000, 1900000, 'MANUAL')],
    roomIds: [1021, 1022, 1023],
  });
  x.buildRows();
  assert.equal(x.changeRows.length, 2);
  assert.equal(x.changeRows[0].room, 'Chưa xếp · Deluxe · 2', 'chưa xếp: nhãn đã có loại, KHÔNG ghép «· Deluxe» lần nữa');
  assert.equal(x.changeRows[0].room.split('Deluxe').length - 1, 1, 'tên loại đúng một lần');
  assert.equal(x.changeRows[1].room, 'P.301 · Suite', 'đã xếp: mã phòng + loại');
  assert.equal(x.changeRows[1].source, 'Giá tay');
});

test('R12-A: thiếu tên loại ⇒ chưa xếp «Chưa xếp · — · n», đã xếp chỉ «P.301» (không dấu chấm giữa thừa); không bao giờ «#Id»', () => {
  const x = priceSaveHarness({
    rows: [{ reservationRoomId: 7, roomTypeName: null }, { reservationRoomId: 8, roomTypeName: '  ' }],
    changes: [change(7, null, '2026-12-25T00:00:00', 1, 2), change(8, '302', '2026-12-25T00:00:00', 1, 2)],
    roomIds: [7, 8],
  });
  x.buildRows();
  assert.equal(x.changeRows[0].room, 'Chưa xếp · — · 1');
  assert.equal(x.changeRows[1].room, 'P.302');
  for (const row of x.changeRows) assert.ok(!/#\d/.test(row.room), `không lộ Id nội bộ: ${row.room}`);
});

test('R12-A: hàm thuần priceRoomCell — đã xếp có loại ⇒ ghép; chưa xếp ⇒ giữ nguyên nhãn; loại trống ⇒ giữ nguyên', () => {
  assert.equal(real.priceRoomCell('P.301', true, 'Deluxe'), 'P.301 · Deluxe');
  assert.equal(real.priceRoomCell('P.301', true, ' Deluxe '), 'P.301 · Deluxe');
  assert.equal(real.priceRoomCell('P.301', true, ''), 'P.301');
  assert.equal(real.priceRoomCell('P.301', true, null), 'P.301');
  assert.equal(real.priceRoomCell('Chưa xếp · Deluxe · 2', false, 'Deluxe'), 'Chưa xếp · Deluxe · 2');
  assert.equal(real.priceRoomCell('Chưa xếp · — · 2', false, undefined), 'Chưa xếp · — · 2');
});
