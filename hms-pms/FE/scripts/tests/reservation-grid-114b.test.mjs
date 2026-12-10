// =============================================================================
// reservation-grid-114b.test.mjs — đợt #114b Reservation (dev CHỐT 2026-12-06 — decisions #114b; ui-design-detail.md «v2.17 — #114b»); SIẾT 2026-12-09 (decisions #129):
//   (1) cột Phòng 84 → 132 (ô lọc cột đọc TRỌN «Số phòng» + mã) — khối trái 500, ngưỡng dính 4, «Loại phòng» vẫn nhận phần dư.
//   (2) cột Khách hiện SỐ khách ⇒ KHÔNG ô lọc; ô «Tìm tên khách» của LÕI ở HÀNG CÔNG CỤ — guestSearchStep (hàm thuần) + onGuestSearch / clearFilter / roomToolbar chạy MÃ THẬT của component (`_grid-box.mjs`).
//   (3) ô lọc «Loại phòng» KHÔNG placeholder riêng ⇒ chữ chuẩn «Tất cả» của lõi; danh mục = MỌI loại của đơn (GetRoomCounts.roomTypes) — roomTypeFindSource / applyRoomsPage chạy mã thật.
//   (4) khung hẹp: Tiền DV → Đã TT → Số dư Folio → Tổng (Tổng dính mép phải).
//   Nối dây còn lại chỉ ở chỗ regex là công cụ đúng (thuộc tính MẪU của g-list-toolbar lõi; hình DTO FE ⇔ BE hai ngôn ngữ).
//   Đột biến trên BẢN SAO: đặt `RESERVATION_FE_DIR` (thư mục module bản sao). Chạy: `node --test scripts/tests/reservation-grid-114b.test.mjs` (ở FE/).
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import { APP, ROOT, loadTs } from './_ts-loader.mjs';
import { columnsBox, detailBox, gridMods } from './_grid-box.mjs';

const DIR = process.env.RESERVATION_FE_DIR || join(APP, 'features', 'main', 'reservation');
const BE_APP = join(ROOT, '..', 'BE', 'Modules', 'App.Modules.PMS', 'Application');
const raw = (...p) => readFileSync(join(...p), 'utf8');
const code = (text) => text.replace(/<!--[\s\S]*?-->/g, '').replace(/\/\*[\s\S]*?\*\//g, '').replace(/^\s*\/\/.*$/gm, '').replace(/\s\/\/.*$/gm, '');
const i18n = (lang) => JSON.parse(raw(DIR, 'i18n', `${lang}.json`)).reservation;
const html = () => code(raw(DIR, 'detail', 'reservation-detail.component.html'));
const ts = () => code(raw(DIR, 'detail', 'reservation-detail.component.ts'));
const body = (src, start, end) => src.slice(src.indexOf(start), src.indexOf(end, src.indexOf(start) + start.length));

let u;
let mods;
const cleanups = [];
before(async () => {
  const loaded = await loadTs(join(DIR, 'reservation.detail.util.ts'));
  u = loaded.mod;
  cleanups.push(loaded.cleanup);
  mods = await gridMods(cleanups);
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

/** onGuestSearch / clearFilter / roomToolbar THẬT; `loadRooms` giả ghi (turn, trang, nguyên nhân). */
function guestSearchBox(over = {}) {
  const loads = [];
  const calls = { chips: 0 };
  const x = detailBox(mods, ['onGuestSearch(', 'clearFilter(', 'get roomToolbar('], {
    hotelChanged: false, editing: false, appliedFind: mods.NO_GRID_FIND, gridFind: {}, guestSearch: '', roomFilter: 'all', roleContext: { currentDepartment: 3 }, buildRoomChips() { calls.chips++; },
    loadRooms: (turn, page, cause) => loads.push([turn, page, cause]), counts: { total: 6 }, roomsTotal: 0, filtered: false, priceEditVisible: false, nightsToggle: { canToggle: false }, ...over,
  });
  return { x, loads, calls };
}

test('2 (hành vi): onGuestSearch — chỉ `search` mới nạp TRANG 1 («filter») và giữ ô lọc cột; 1 ký tự / cùng tên / quá dài ⇒ không nạp; xoá ⇒ bỏ lọc tên; đang Sửa giá / khách sạn đổi ⇒ trả chữ về tên đang áp', () => {
  const applied = { roomCode: '10', guestName: null, roomTypeId: 2 };
  const m = guestSearchBox({ appliedFind: applied });
  m.x.onGuestSearch('a');
  assert.deepEqual([m.x.guestSearch, m.loads.length, m.x.appliedFind], ['a', 0, applied], '1 ký tự ⇒ chữ vẫn hiện trong ô, KHÔNG gọi API, bộ lọc cũ giữ');
  m.x.onGuestSearch(' Lan ');
  assert.deepEqual(m.x.appliedFind, { roomCode: '10', guestName: 'Lan', roomTypeId: 2 }, 'cắt trắng; ô lọc cột GIỮ');
  assert.deepEqual(m.loads, [[3, 1, 'filter']], 'đổi ⇒ nạp TRANG 1 (gridGate giữ lưới cũ), tự cuộn tới hôm nay');
  m.x.onGuestSearch(' Lan ');
  assert.equal(m.loads.length, 1, 'cùng tên đang áp ⇒ không gọi lại');
  m.x.onGuestSearch('x'.repeat(101));
  assert.equal(m.loads.length, 1, 'quá 100 ký tự ⇒ không nạp (chốt dự phòng — ô lõi đã chặn gõ)');
  assert.equal(m.x.appliedFind.guestName, 'Lan', 'quá dài ⇒ GIỮ tên đang áp');
  m.x.onGuestSearch('   ');
  assert.deepEqual([m.x.appliedFind, m.loads.length], [{ roomCode: '10', guestName: null, roomTypeId: 2 }, 2], 'xoá ⇒ bỏ lọc tên, GIỮ ô lọc cột, nạp lại');
  for (const [name, over] of [['khách sạn đổi', { hotelChanged: true }], ['đang Sửa giá', { editing: true }]]) {
    const n = guestSearchBox({ ...over, appliedFind: { roomCode: null, guestName: 'Hùng', roomTypeId: null }, guestSearch: 'Hù' });
    n.x.onGuestSearch('Lan');
    assert.deepEqual([n.x.guestSearch, n.loads.length, n.x.appliedFind.guestName], ['Hùng', 0, 'Hùng'], `${name}: trả chữ về tên đang áp, không nạp`);
  }
});

test('2 (hành vi): clearFilter — xoá MỌI bộ lọc (chip về Tất cả · ô lọc cột · bộ lọc đang áp · ô tìm tên khách), dựng lại chip, nạp TRANG 1; đang Sửa giá / khách sạn đổi ⇒ không làm gì', () => {
  const dirty = { appliedFind: { roomCode: '10', guestName: 'Hùng', roomTypeId: 2 }, gridFind: { roomCode: '10', roomTypeId: 2 }, guestSearch: 'Hùng', roomFilter: 'vacant' };
  const clear = guestSearchBox(dirty);
  clear.x.clearFilter();
  assert.deepEqual([clear.x.roomFilter, clear.x.appliedFind, clear.x.gridFind, clear.x.guestSearch], ['all', mods.NO_GRID_FIND, {}, ''], 'Xoá lọc xoá cả chip, bộ lọc đang áp, ô lọc cột và ô tìm tên khách');
  assert.deepEqual([clear.calls.chips, clear.loads], [1, [[3, 1, 'filter']]], 'dựng lại chip một lần; nạp TRANG 1 (nguyên nhân «filter»)');
  for (const over of [{ hotelChanged: true }, { editing: true }]) {
    const idle = guestSearchBox({ ...dirty, ...over });
    idle.x.clearFilter();
    assert.deepEqual([idle.x.roomFilter, idle.x.guestSearch, idle.x.appliedFind, idle.loads.length], ['vacant', 'Hùng', dirty.appliedFind, 0], 'khách sạn đổi / đang Sửa giá ⇒ giữ nguyên, không nạp');
  }
});

test('2 (hành vi): roomToolbar — kế hoạch hàng công cụ theo tổng phòng (GetRoomCounts hoặc trang), bộ lọc đang bật, và có hàng thao tác (Sửa giá / Xem tất cả đêm)', () => {
  const plan = (over) => guestSearchBox(over).x.roomToolbar;
  assert.deepEqual(plan({}), u.roomToolbarPlan(6, false, false));
  assert.deepEqual(plan({ counts: null, roomsTotal: 5 }), u.roomToolbarPlan(5, false, false), 'chưa có số đếm ⇒ lấy tổng của trang (5 phòng ⇒ có hàng lọc)');
  assert.equal(plan({ counts: null, roomsTotal: 5 }).search, true, 'tổng của trang 5 > 1 ⇒ có ô tìm (không rơi về 0)');
  assert.deepEqual(plan({ counts: { total: 1 } }), { chips: false, search: false, row: false }, 'một phòng, không lọc, không thao tác ⇒ KHÔNG hàng công cụ');
  assert.deepEqual(plan({ filtered: true, counts: { total: 1 } }), u.roomToolbarPlan(1, true, false), 'đang lọc ⇒ vẫn giữ hàng công cụ để người dùng sửa bộ lọc');
  assert.deepEqual(plan({ priceEditVisible: true, counts: { total: 1 } }), u.roomToolbarPlan(1, false, true), 'có nút Sửa giá ⇒ có hàng thao tác');
  assert.deepEqual(plan({ nightsToggle: { canToggle: true }, counts: { total: 1 } }), u.roomToolbarPlan(1, false, true), 'có công tắc «Xem tất cả lược đồ giá» ⇒ có hàng thao tác');
  const variants = [plan({}), plan({ counts: { total: 1 } }), plan({ counts: { total: 1 }, filtered: true }), plan({ counts: { total: 1 }, priceEditVisible: true })].map((p) => JSON.stringify(p));
  assert.ok(new Set(variants).size > 1, 'các ca thật sự cho kế hoạch KHÁC nhau (nếu không, ca này không bắt được nối dây sai)');
});

test('2 mẫu (nối dây — thuộc tính ô tìm của g-list-toolbar lõi; regex là công cụ đúng): nhãn · gợi ý · ≤ 100 · 400 ms · [search] · (searchChange); cột Khách không find; hợp đồng BE GuestName (lessons #23)', () => {
  const h = html();
  const bar = body(h, '<g-list-toolbar', '</g-list-toolbar>');
  assert.match(bar, /\[searchLabel\]="roomToolbar\.search \? 'reservation\.grid\.searchGuest' : undefined" searchPlaceholder="reservation\.grid\.searchGuestHint" \[searchMaxlength\]="100" \[searchDebounce\]="400"\s+\[search\]="guestSearch" \(searchChange\)="onGuestSearch\(\$event\)"/);
  assert.equal(columnsBox(mods).gridColumns.find((c) => c.key === 'guests').find, undefined, 'cột Khách hiện số ⇒ không ô lọc (hành vi — buildGridColumns thật)');
  const cmd = raw(BE_APP, 'Command', 'ReservationRoomSearchCommand.cs');
  assert.match(cmd, /public string\? GuestName \{ get; set; \}/, 'lessons #23: guestName ↔ BE GuestName (hai ngôn ngữ — regex là công cụ đúng)');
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

/** applyRoomsPage THẬT: phản hồi giả; `calls` ghi phòng được chọn / số lần dựng cột / tab. */
function pageBox(over = {}) {
  const calls = { cols: 0, tabs: 0, resync: 0, selected: undefined };
  const x = detailBox(mods, ['private applyRoomsPage('], {
    roomsLoading: true, roomsFailed: false, rooms: [], roomsPage: 1, knownRooms: new Map(), historyRoomOptions: [], roomLabelOf: (r) => `L${r.id}`, roomTypeItems: [], counts: null, grid: null, roomsTotal: 0, systemDate: null,
    editing: false, resyncEdit() { calls.resync++; }, buildGridColumns() { calls.cols++; }, scrollPending: false, gridFrame: null, selected: null, select(room) { calls.selected = room; }, buildTabs() { calls.tabs++; },
    responseAdapter: { mutation: (res) => ({ ok: res !== 'bad' }), paged: (res) => ({ rows: res.rows }), payload: (res) => res }, ...over,
  });
  return { x, calls };
}
const ROOMS = { rows: [{ id: 1, roomTypeId: 1, roomTypeName: 'Superior' }, { id: 2, roomTypeId: 2, roomTypeName: 'Deluxe' }] };
const GRID = { total: 40, systemDate: '2026-12-02', rows: [], nights: [] };

test('3 (hành vi): applyRoomsPage — danh mục ô lọc «Loại phòng» = MỌI loại của đơn (GetRoomCounts.roomTypes, kể cả loại không có ở trang này), máy chủ cũ ⇒ loại của phòng-đơn đã nạp; CÙNG mảng khi không đổi', () => {
  const counts = { total: 3, roomTypes: [{ id: 2, name: 'Deluxe' }, { id: 1, name: 'Superior' }, { id: 9, name: 'Suite' }] };
  const m = pageBox({ counts });
  m.x.applyRoomsPage(1, ROOMS, GRID, false);
  assert.deepEqual(m.x.roomTypeItems, [{ id: 2, name: 'Deluxe' }, { id: 9, name: 'Suite' }, { id: 1, name: 'Superior' }], 'sắp theo tên; có cả loại 9 (Suite) KHÔNG nằm ở trang này');
  const first = m.x.roomTypeItems;
  m.x.applyRoomsPage(1, ROOMS, GRID, false);
  assert.equal(m.x.roomTypeItems, first, 'không đổi ⇒ cùng mảng (ô chọn của lõi không dựng lại)');
  m.x.counts = { total: 3, roomTypes: [{ id: 7, name: 'Family' }] };
  m.x.applyRoomsPage(1, ROOMS, GRID, false);
  assert.deepEqual(m.x.roomTypeItems, [{ id: 7, name: 'Family' }], 'số đếm đổi ⇒ danh mục đổi theo (không chỉ lần nạp đầu)');
  const earlier = new Map([[3, { id: 3, roomTypeId: 3, roomTypeName: 'Suite' }]]);
  const old = pageBox({ counts: null, knownRooms: earlier });
  old.x.applyRoomsPage(1, ROOMS, GRID, false);
  assert.deepEqual(old.x.roomTypeItems.map((x) => x.id).sort(), [1, 2, 3], 'máy chủ cũ (không có roomTypes) ⇒ loại của MỌI phòng-đơn đã nạp (kể cả trang trước), không chỉ trang này');
  const named = pageBox({ counts: { total: 1, roomTypes: [{ id: 5, name: '  ' }] } });
  named.x.applyRoomsPage(1, ROOMS, GRID, false);
  assert.equal(named.x.roomTypeItems[0].name, 'reservation.label.roomTypeRef:{"id":5}', 'loại không tên ⇒ tên dự phòng qua i18n (#116)');
});

test('3 (hành vi): applyRoomsPage — phản hồi lỗi ⇒ cờ «Thử lại», KHÔNG đổi lưới / chọn phòng; thành công ⇒ áp trang, dựng cột, chọn dòng đầu (hoặc giữ phòng đang chọn), dựng tab', () => {
  const bad = pageBox();
  bad.x.applyRoomsPage(2, 'bad', GRID, true);
  assert.deepEqual([bad.x.roomsFailed, bad.x.roomsLoading, bad.x.grid, bad.calls.selected, bad.calls.cols], [true, false, null, undefined, 0], 'lỗi ⇒ giữ nguyên, báo Thử lại');
  const missing = pageBox();
  missing.x.applyRoomsPage(1, ROOMS, null, false);
  assert.equal(missing.x.roomsFailed, true, 'thiếu lưới giá ⇒ cũng Thử lại (không nửa vời)');
  const ok = pageBox();
  ok.x.applyRoomsPage(3, ROOMS, GRID, true);
  assert.deepEqual([ok.x.roomsFailed, ok.x.roomsPage, ok.x.rooms.length, ok.x.grid, ok.x.roomsTotal, ok.x.systemDate, ok.x.scrollPending, ok.calls.cols, ok.calls.tabs], [false, 3, 2, GRID, 40, '2026-12-02', true, 1, 1], 'tổng phòng = tổng của lưới giá (40), KHÔNG phải số dòng trang (2)');
  const noTotal = pageBox();
  noTotal.x.applyRoomsPage(1, ROOMS, { ...GRID, total: undefined }, false);
  assert.equal(noTotal.x.roomsTotal, 2, 'lưới không trả total ⇒ lấy số dòng của trang');
  const editing = pageBox({ editing: true });
  editing.x.applyRoomsPage(1, ROOMS, GRID, false);
  assert.equal(editing.calls.resync, 1, 'đang Sửa giá ⇒ đồng bộ lại ô sửa theo trang mới');
  assert.equal(ok.calls.resync, 0, 'không Sửa giá ⇒ không đồng bộ');
  assert.equal(ok.calls.selected.id, 1, 'chưa chọn phòng ⇒ chọn dòng đầu');
  const keep = pageBox({ selected: { id: 2 } });
  keep.x.applyRoomsPage(1, ROOMS, GRID, false);
  assert.equal(keep.calls.selected.id, 2, 'đang chọn phòng còn trong trang ⇒ giữ');
  assert.equal(keep.x.scrollPending, false, 'nạp lại sau thao tác ghi ⇒ KHÔNG tự cuộn tới hôm nay');
});

test('3 (nối dây — hình DTO FE ⇔ BE; hai ngôn ngữ, regex là công cụ đúng): khoá roomTypes FE ↔ RoomTypes BE (lessons #23); i18n', () => {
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
