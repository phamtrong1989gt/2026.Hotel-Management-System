// =============================================================================
// reservation-detail-116.test.mjs — đợt #116 Reservation (dev CHỐT 2026-12-06 — sửa sau review lần 6; decisions #116; ui-design-detail.md «v2.18 — #116»):
//   W1  Xuất Excel trong hộp Chi tiết đơn theo BỘ LỌC ĐANG ÁP (R-06-01-19): `roomListFilter` (chip + lọc cột + «Tìm tên khách») là MỘT nguồn cho trang lưới VÀ lệnh xuất;
//       `ExportRoomsPayload` + `roomCode` / `guestName` (khoá = ReservationRoomSearchCommand — lessons #23); «Xuất {{n}} dòng» / `exportDisabled` theo `roomsTotal` (đã lọc).
//   N2  tên dự phòng của ô lọc «Loại phòng» qua khoá i18n `reservation.label.roomTypeRef` (không chuỗi cứng `#id`).
//   N4  cột «Tổng» (cột flex dọc) căn GIỮA theo chiều dọc ⇒ cùng đường chân chữ với ô đêm.
//   Đột biến trên BẢN SAO: đặt `RESERVATION_FE_DIR` (thư mục module bản sao). Chạy: `node --test scripts/tests/reservation-detail-116.test.mjs` (ở FE/).
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import { APP, ROOT, loadTs } from './_ts-loader.mjs';

const DIR = process.env.RESERVATION_FE_DIR || join(APP, 'features', 'main', 'reservation');
const BE_CMD = join(ROOT, '..', 'BE', 'Modules', 'App.Modules.PMS', 'Application', 'Command');
const raw = (...p) => readFileSync(join(...p), 'utf8');
const code = (text) => text.replace(/<!--[\s\S]*?-->/g, '').replace(/\/\*[\s\S]*?\*\//g, '').replace(/^\s*\/\/.*$/gm, '').replace(/\s\/\/.*$/gm, '');
const ts = () => code(raw(DIR, 'detail', 'reservation-detail.component.ts'));
const body = (src, start, end) => src.slice(src.indexOf(start), src.indexOf(end, src.indexOf(start) + start.length));

let d;
let f;
const cleanups = [];
before(async () => {
  const a = await loadTs(join(DIR, 'reservation.detail.util.ts'));
  const b = await loadTs(join(DIR, 'reservation.form.util.ts'));
  d = a.mod;
  f = b.mod;
  cleanups.push(a.cleanup, b.cleanup);
});
after(() => cleanups.forEach((c) => c?.()));

// ───────────── W1 — xuất theo bộ lọc đang áp ─────────────

test('W1: roomListFilter = chip trạng thái + lọc cột + tên khách (bỏ ô không lọc); «Tất cả» + không lọc ⇒ rỗng', () => {
  const none = { roomCode: null, guestName: null, roomTypeId: null };
  assert.deepEqual(d.roomListFilter('all', none), {});
  assert.deepEqual(d.roomListFilter('booked', { roomCode: '10', guestName: 'hung', roomTypeId: 3 }), { status: 1, roomCode: '10', guestName: 'hung', roomTypeId: 3 });
  assert.deepEqual(d.roomListFilter('checkin', { roomCode: null, guestName: 'lan', roomTypeId: null }), { status: 3, guestName: 'lan' });
  assert.deepEqual(d.roomListFilter('unassigned', { roomCode: '30', guestName: null, roomTypeId: null }), { unassigned: true, roomCode: '30' });
  assert.deepEqual(d.roomListFilter('noGuest', none), { noGuest: true });
  assert.deepEqual(d.roomListFilter('noShow', none), { status: 0 });
});

test('W1: buildExport mang ĐỦ bộ lọc đang áp (status / roomTypeId / roomCode / guestName / unassigned / noGuest) + lý do cắt; vắng ⇒ null', () => {
  const p = f.buildExport(7, d.roomListFilter('cancel', { roomCode: ' 10 ', guestName: 'Nguyễn', roomTypeId: 4 }), ' kiểm toán ');
  assert.equal(p.reservationId, 7);
  assert.equal(p.status, 2);
  assert.equal(p.roomTypeId, 4);
  assert.equal(p.roomCode, '10', 'cắt khoảng trắng như máy chủ');
  assert.equal(p.guestName, 'Nguyễn');
  assert.equal(p.reason, 'kiểm toán');
  const empty = f.buildExport(7, d.roomListFilter('all', { roomCode: null, guestName: null, roomTypeId: null }), null);
  for (const key of ['status', 'roomTypeId', 'roomCode', 'guestName', 'unassigned', 'noGuest', 'keyword', 'reason']) assert.equal(empty[key], null, `${key} vắng ⇒ null`);
  assert.equal(f.buildExport(7, d.roomListFilter('unassigned', { roomCode: null, guestName: null, roomTypeId: null }), null).unassigned, true);
});

test('W1: khoá ExportRoomsPayload = thuộc tính của ReservationRoomExportCommand / ReservationRoomSearchCommand BE (lessons #23)', () => {
  const model = raw(DIR, 'reservation.command.model.ts');
  const iface = /export interface ExportRoomsPayload \{([^}]*)\}/.exec(model)[1];
  const keys = [...iface.matchAll(/(\w+):/g)].map((m) => m[1]);
  assert.ok(keys.includes('roomCode') && keys.includes('guestName'), '#116: + roomCode / guestName');
  const be = `${raw(BE_CMD, 'ReservationRoomSearchCommand.cs')}\n${raw(BE_CMD, 'ReservationRoomExportCommand.cs')}`;
  const props = new Set([...be.matchAll(/public [\w?<>]+ (\w+) \{ get; set; \}/g)].map((m) => m[1].charAt(0).toLowerCase() + m[1].slice(1)));
  for (const k of keys) assert.ok(props.has(k), `khoá FE «${k}» phải là thuộc tính của lệnh BE`);
});

test('W1: nối dây — trang lưới và Xuất dùng CHUNG roomListFilter(this.roomFilter, this.appliedFind); câu «Xuất n dòng» + khoá nút theo roomsTotal (đã lọc)', () => {
  const t = ts();
  assert.match(t, /\.\.\.roomListFilter\(this\.roomFilter, this\.appliedFind\) \};/, 'trang lưới');
  const exp = body(t, 'exportRooms(): void {', 'private readExport(');
  assert.match(exp, /buildExport\(this\.data\.id, roomListFilter\(this\.roomFilter, this\.appliedFind\), note \?\? null\)/, 'xuất theo bộ lọc ĐANG ÁP');
  assert.doesNotMatch(exp, /buildExport\(this\.data\.id, \{\}/, 'không còn xuất mọi phòng-đơn');
  assert.match(exp, /'reservation\.export\.message', \{ n: this\.roomsTotal \}/);
  assert.match(t, /get exportDisabled\(\): boolean \{ return this\.hotelChanged \|\| exportBlocked\(this\.roomsTotal, this\.exportLimit\)/);
  assert.match(t, /this\.roomsTotal = freshGrid\.total \?\? this\.rooms\.length;/, 'roomsTotal = tổng của lưới ĐÃ lọc');
  assert.doesNotMatch(t, /roomChipParams\(|gridFindParams\(/, 'không nhân bản cách dựng tham số');
});

// ───────────── N2 — tên dự phòng loại phòng ─────────────

test('N2: roomTypeFindItems lấy tên dự phòng từ hàm (màn: i18n reservation.label.roomTypeRef) — không chuỗi cứng; vi / en có khoá', () => {
  const items = d.roomTypeFindItems([{ roomTypeId: 9, roomTypeName: '  ' }, { roomTypeId: 2, roomTypeName: 'VIP' }], [], (id) => `T-${id}`);
  assert.deepEqual(items, [{ id: 9, name: 'T-9' }, { id: 2, name: 'VIP' }]);
  const util = code(raw(DIR, 'reservation.detail.util.ts'));
  assert.doesNotMatch(body(util, 'export function roomTypeFindItems(', '\n}\n'), /`#\$\{/, 'không còn `#${id}` cứng');
  assert.match(ts(), /roomTypeFindItems\([^;]*\(id\) => this\.translate\.instant\('reservation\.label\.roomTypeRef', \{ id \}\)\)/);
  for (const lang of ['vi', 'en']) {
    const label = JSON.parse(raw(DIR, 'i18n', `${lang}.json`)).reservation.label;
    assert.match(label.roomTypeRef, /\{\{id\}\}/, `${lang}: reservation.label.roomTypeRef có {{id}}`);
  }
});

// ───────────── N4 — cột Tổng cùng đường chân chữ ─────────────

test('N4: .rv-cell--stack (cột Tổng) căn GIỮA dọc — không kế thừa justify-content: flex-end (đẩy số xuống đáy ô); không ::ng-deep mới cho ô', () => {
  const t = raw(DIR, 'detail', 'reservation-detail.component.ts');
  assert.match(t, /\.rv-cell--stack \{ flex-direction: column; align-items: flex-end; justify-content: center; gap: 0; \}/);
  assert.doesNotMatch(t, /::ng-deep[^{]*rv-cell/, 'không ::ng-deep cho ô lưới');
});
