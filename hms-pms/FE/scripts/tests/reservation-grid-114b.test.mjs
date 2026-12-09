// =============================================================================
// reservation-grid-114b.test.mjs — đợt #114b Reservation (dev CHỐT 2026-12-06 — decisions #114b; ui-design-detail.md «v2.17 — #114b»):
//   (1) cột Phòng 84 → 132 (ô lọc cột đọc TRỌN «Số phòng» + mã) — khối trái 500, ngưỡng dính 4 = 1154 px, «Loại phòng» vẫn nhận phần dư.
//   (2) cột Khách hiện SỐ khách ⇒ KHÔNG ô lọc; ô «Tìm tên khách» của LÕI ở HÀNG CÔNG CỤ (g-list-toolbar: searchLabel / placeholder / ≤ 100 / ngừng gõ 400 ms)
//       — guestSearchStep (1 ký tự chờ, cùng luật CheckKeyword máy chủ), tham số `guestName` (= ReservationRoomSearchCommand.GuestName — lessons #23), đổi ⇒ trang 1 qua loadRooms.
//   (3) ô lọc «Loại phòng» KHÔNG placeholder riêng ⇒ chữ chuẩn «Tất cả» của lõi; danh mục = MỌI loại của đơn (GetRoomCounts.roomTypes ↔ ReservationRoomCountsDTO.RoomTypes BE).
//   (4) khung hẹp: Tiền DV → Đã TT → Số dư Folio → Tổng (Tổng dính mép phải).
//   Đột biến trên BẢN SAO: đặt `RESERVATION_FE_DIR` (thư mục module bản sao). Chạy: `node --test scripts/tests/reservation-grid-114b.test.mjs` (ở FE/).
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import { APP, ROOT, loadTs } from './_ts-loader.mjs';

const DIR = process.env.RESERVATION_FE_DIR || join(APP, 'features', 'main', 'reservation');
const BE_APP = join(ROOT, '..', 'BE', 'Modules', 'App.Modules.PMS', 'Application');
const raw = (...p) => readFileSync(join(...p), 'utf8');
const code = (text) => text.replace(/<!--[\s\S]*?-->/g, '').replace(/\/\*[\s\S]*?\*\//g, '').replace(/^\s*\/\/.*$/gm, '').replace(/\s\/\/.*$/gm, '');
const i18n = (lang) => JSON.parse(raw(DIR, 'i18n', `${lang}.json`)).reservation;
const html = () => code(raw(DIR, 'detail', 'reservation-detail.component.html'));
const ts = () => code(raw(DIR, 'detail', 'reservation-detail.component.ts'));
const body = (src, start, end) => src.slice(src.indexOf(start), src.indexOf(end, src.indexOf(start) + start.length));

let u;
const cleanups = [];
before(async () => {
  const loaded = await loadTs(join(DIR, 'reservation.detail.util.ts'));
  u = loaded.mod;
  cleanups.push(loaded.cleanup);
});
after(() => cleanups.forEach((c) => c?.()));

// ───────────── (1) cột Phòng 132 ─────────────

test('1: cột Phòng 132 px (ô lọc đọc trọn) ⇒ khối trái 500; ngưỡng dính 4 = 1270 (#121); 1366 (khung ~926) dính «Tổng» và thấy 2 đêm trọn sau khi cuộn qua «Nhận / Trả»; Loại phòng nhận phần dư', () => {
  assert.equal(u.GRID_LEFT_COLS.find((c) => c.key === 'room').width, 132);
  assert.equal(u.GRID_ROOM_WIDTH, 500);
  assert.equal(u.gridStickyEnd(1270), 4);
  assert.equal(u.gridStickyEnd(1269), 1);
  const nights = (w) => u.visibleNights(w, u.stickyEndWidth(u.gridStickyEnd(w)));
  assert.equal(nights(926), 1, '#121: chưa cuộn còn cột «Nhận / Trả»');
  assert.ok(Math.floor((926 - u.GRID_ROOM_WIDTH - u.stickyEndWidth(1)) / u.GRID_NIGHT_WIDTH) >= 2, 'dev #114: 1366 «2–3 đêm trở lên» — sau khi cuộn qua «Nhận / Trả»');
  assert.equal(u.typeColumnWidth(1920, 4), 116 + (1920 - u.gridWidth(4)), 'khung rộng ⇒ Loại phòng nhận phần dư');
  assert.equal(u.typeColumnWidth(800, 4), 116, 'khung hẹp ⇒ Loại phòng giữ tối thiểu');
});

// ───────────── (2) ô «Tìm tên khách» ở hàng công cụ ─────────────

test('2: guestSearchStep — cùng luật CheckKeyword máy chủ: rỗng khi chưa lọc ⇒ same · rỗng khi đang lọc ⇒ bỏ lọc · 1 ký tự ⇒ chờ · cắt trắng · cùng tên ⇒ same · > 100 ⇒ tooLong (giữ bộ đang áp)', () => {
  const none = u.NO_GRID_FIND;
  const applied = { roomCode: '10', guestName: 'Hùng', roomTypeId: 2 };
  assert.deepEqual(u.guestSearchStep('', none), { kind: 'same', find: none });
  assert.deepEqual(u.guestSearchStep(null, none), { kind: 'same', find: none });
  assert.deepEqual(u.guestSearchStep('   ', applied), { kind: 'search', find: { ...applied, guestName: null } }, 'xoá ⇒ bỏ lọc tên, GIỮ ô lọc cột');
  assert.deepEqual(u.guestSearchStep('a', applied), { kind: 'wait', find: applied }, '1 ký tự ⇒ chờ, không gọi API');
  assert.deepEqual(u.guestSearchStep(' Lan ', applied), { kind: 'search', find: { roomCode: '10', guestName: 'Lan', roomTypeId: 2 } });
  assert.deepEqual(u.guestSearchStep(' Hùng ', applied), { kind: 'same', find: applied });
  assert.equal(u.guestSearchStep('x'.repeat(100), none).kind, 'search', '100 ký tự hợp lệ');
  assert.deepEqual(u.guestSearchStep('x'.repeat(101), applied), { kind: 'tooLong', find: applied });
});

test('2: tableFindValue chỉ đưa roomCode · roomTypeId vào túi ô lọc bảng (không guestName); gridFindStep GIỮ guestName đang áp', () => {
  assert.deepEqual([...u.TABLE_FIND_PARAMS], ['roomCode', 'roomTypeId']);
  assert.deepEqual(u.tableFindValue({ roomCode: '10', guestName: 'Hùng', roomTypeId: 3 }), { roomCode: '10', roomTypeId: 3 });
  assert.deepEqual(u.tableFindValue(u.NO_GRID_FIND), {});
  const applied = { roomCode: null, guestName: 'Hùng', roomTypeId: null };
  assert.deepEqual(u.gridFindStep({ roomTypeId: 3, guestName: 'khác' }, applied), { kind: 'search', find: { roomCode: null, guestName: 'Hùng', roomTypeId: 3 }, field: null });
  assert.deepEqual(u.gridFindParams({ roomCode: null, guestName: 'Hùng', roomTypeId: 3 }), { guestName: 'Hùng', roomTypeId: 3 }, 'tham số gửi máy chủ vẫn gồm guestName');
});

test('2: nối dây — ô tìm LÕI của g-list-toolbar (nhãn · gợi ý · ≤ 100 · 400 ms · [search] · (searchChange)); cột Khách không find; onGuestSearch nạp TRANG 1 chỉ khi `search`', () => {
  const h = html();
  const bar = body(h, '<g-list-toolbar', '</g-list-toolbar>');
  assert.match(bar, /\[searchLabel\]="roomToolbar\.search \? 'reservation\.grid\.searchGuest' : undefined" searchPlaceholder="reservation\.grid\.searchGuestHint" \[searchMaxlength\]="100" \[searchDebounce\]="400"\s+\[search\]="guestSearch" \(searchChange\)="onGuestSearch\(\$event\)"/);
  const t = ts();
  assert.ok(!/\{ key: 'guests', [^\n]*find:/.test(t), 'cột Khách hiện số ⇒ không ô lọc');
  const on = body(t, 'onGuestSearch(value: string): void {', '\n  }');
  assert.match(on, /if \(this\.hotelChanged \|\| this\.editing\) \{ this\.guestSearch = this\.appliedFind\.guestName \?\? ''; return; \}/, 'đang Sửa giá / khách sạn đổi ⇒ trả chữ về tên đang áp');
  assert.match(on, /const step = guestSearchStep\(value, this\.appliedFind\);/);
  const stop = on.indexOf("if (step.kind !== 'search') return;");
  assert.ok(stop > 0 && stop < on.indexOf('this.appliedFind = step.find;') && stop < on.indexOf('this.loadRooms('), 'chờ / same / tooLong ⇒ không nạp');
  assert.match(on, /this\.loadRooms\(this\.roleContext\.currentDepartment, 1, 'filter'\);/, 'đổi ⇒ trang 1 (gridGate giữ lưới cũ)');
  assert.match(body(t, 'clearFilter(): void {', '\n  }'), /this\.guestSearch = '';/);
  assert.match(t, /get roomToolbar\(\): \{ chips: boolean; search: boolean; row: boolean \}/);
  const cmd = raw(BE_APP, 'Command', 'ReservationRoomSearchCommand.cs');
  assert.match(cmd, /public string\? GuestName \{ get; set; \}/, 'lessons #23: guestName ↔ BE GuestName');
});

// ───────────── (3) ô lọc Loại phòng ─────────────

test('3: roomTypeFindSource — mảng GetRoomCounts.roomTypes thắng (kể cả rỗng); máy chủ cũ (undefined / null) ⇒ phòng-đơn đã nạp', () => {
  const known = [{ roomTypeId: 1, roomTypeName: 'Deluxe' }];
  assert.deepEqual(u.roomTypeFindSource([{ id: 2, code: 'VIP', name: 'VIP' }, { id: 1, name: 'Deluxe' }], known), [{ roomTypeId: 2, roomTypeName: 'VIP' }, { roomTypeId: 1, roomTypeName: 'Deluxe' }]);
  assert.deepEqual(u.roomTypeFindSource([], known), []);
  assert.deepEqual(u.roomTypeFindSource(undefined, known), known);
  assert.deepEqual(u.roomTypeFindSource(null, new Set(known).values()), known);
  const items = u.roomTypeFindItems(u.roomTypeFindSource([{ id: 2, name: 'VIP' }, { id: 1, name: 'Deluxe' }], known), [], (id) => `#${id}`);
  assert.deepEqual(items.map((x) => x.id), [1, 2], 'sắp theo tên');
});

test('3: nối dây — typeFind KHÔNG placeholder (chữ «Tất cả» của lõi); danh mục từ counts.roomTypes; khoá roomTypes FE ↔ RoomTypes BE (lessons #23); i18n', () => {
  const t = ts();
  assert.match(t, /private readonly typeFind: FindDef = \{ type: 'select', items: \(\) => this\.roomTypeItems, value: 'id', label: 'name', param: 'roomTypeId' \};/);
  assert.match(t, /roomTypeFindItems\(roomTypeFindSource\(this\.counts\?\.roomTypes, this\.knownRooms\.values\(\)\), this\.roomTypeItems, /);
  const model = raw(DIR, 'reservation.model.ts');
  assert.match(model, /export interface ReservationRoomCountsDTO \{ roomTypes\?: \{ id: number; code\?: string \| null; name: string \}\[\] \| null;/);
  const dto = raw(BE_APP, 'DTO', 'ReservationRoomCountsDTO.cs');
  assert.match(dto, /public List<ReservationOptionDTO> RoomTypes \{ get; set; \} = \[\];/);
  const opt = raw(BE_APP, 'DTO', 'ReservationOptionDTO.cs');
  for (const p of ['Id', 'Code', 'Name']) assert.match(opt, new RegExp(`public (int|string) ${p} \\{ get; set; \\}`), `ReservationOptionDTO.${p} ↔ FE ${p.toLowerCase()}`);
  for (const [lang, r] of [['vi', i18n('vi')], ['en', i18n('en')]]) {
    assert.ok(r.grid.searchGuest?.trim() && r.grid.searchGuestHint?.trim(), `${lang}: searchGuest / searchGuestHint`);
    assert.equal(r.grid.findTypeAll, undefined, `${lang}: bỏ findTypeAll (dùng «Tất cả» của lõi)`);
    assert.equal(r.grid.findGuest, undefined, `${lang}: bỏ findGuest`);
  }
  assert.equal(i18n('vi').grid.searchGuest, 'Tìm tên khách');
});

// ───────────── (4) thứ tự khung hẹp ─────────────

test('4: khung hẹp — Tiền DV → Đã TT → Số dư Folio → Tổng (Tổng CUỐI ⇒ dính mép phải); khung rộng giữ Tổng → Tiền DV → Đã TT → Số dư Folio', () => {
  assert.deepEqual(u.gridEndKeys(1), ['service', 'paid', 'folio', 'total']);
  assert.deepEqual(u.gridEndKeys(4), ['total', 'service', 'paid', 'folio']);
  const cols = ['sel', 'room', 'n0', 'total', 'service', 'paid', 'folio'].map((key) => ({ key }));
  assert.deepEqual(u.arrangeGridEnd(cols, u.gridStickyEnd(926)).map((c) => c.key), ['sel', 'room', 'n0', 'service', 'paid', 'folio', 'total']);
});
