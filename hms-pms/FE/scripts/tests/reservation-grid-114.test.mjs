// =============================================================================
// reservation-grid-114.test.mjs — đợt #114 Reservation (dev CHỐT 2026-12-05 — decisions #114; ui-design-detail.md «v2.16 — #114»; ui-design-guest.md mục 14); SIẾT 2026-12-09 (decisions #129):
//   (1) HÀNH VI hàm thuần `reservation.detail.util.ts`: số cột dính PHẢI theo khung (gridStickyEnd), bề rộng nhóm dính (stickyEndWidth), thứ tự nhóm cuối (gridEndKeys / arrangeGridEnd), số đêm thấy được;
//       lọc trong cột (gridFindStep / gridFindParams / gridFindActive — cùng luật CheckKeyword của máy chủ), danh mục ô lọc «Loại phòng» (roomTypeFindItems).
//   (2) HÀNH VI của THÀNH VIÊN component chạy bằng mã THẬT (`_grid-box.mjs`): buildGridColumns (find của cột Phòng / Loại phòng, Khách không find), typeFind, fitGrid (đổi ngưỡng dính ⇒ dựng lại cột trong zone),
//       scrollToToday, onFind / roomsParams / clearFilter (nạp TRANG 1 chỉ khi `search`; tham số trang = chip + ô lọc + tên khách).
//   (3) HÀNH VI hộp khách: save / useCandidate chạy mã thật với form THẬT — còn lỗi ⇒ revealFieldErrors của lớp nền (lõi), lỗi máy chủ có field ⇒ đúng ô rồi reveal sau khi mở nút, lỗi ô Khách theo touched.
//   (4) NỐI DÂY còn lại — chỉ chỗ regex là công cụ đúng (thuộc tính MẪU HTML, mã đã gỡ, số ResizeObserver, hình BE, lớp nền / constructor không chạy được qua hộp giả), mỗi chỗ có chú thích lý do;
//       luật máy của LÕI fe-layout-lint UL31 (Validate = CHỈ lõi) + UL32 (khung chuẩn g-errors-inline) chạy THẬT, sạch KHÔNG cần nợ; chuỗi `npm run check` gọi lint của lõi.
//   Đột biến trên BẢN SAO: đặt `RESERVATION_FE_DIR` (thư mục module bản sao; giữ `../../shared` cạnh nó). Chạy: `node --test scripts/tests/reservation-grid-114.test.mjs` (ở FE/).
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { spawnSync } from 'node:child_process';
import { join } from 'node:path';
import { APP, ROOT, loadTs } from './_ts-loader.mjs';
import { angularForms, columnsBox, detailBox, guestBox, guestMods, guestSaveBox, gridMods, lineBox, newGuestForm, TYPE_FIND } from './_grid-box.mjs';

const DIR = process.env.RESERVATION_FE_DIR || join(APP, 'features', 'main', 'reservation');
const BE_CMD = join(ROOT, '..', 'BE', 'Modules', 'App.Modules.PMS', 'Application', 'Command', 'ReservationRoomSearchCommand.cs');
const raw = (...p) => readFileSync(join(...p), 'utf8');
/** Luật máy của LÕI (KHÔNG chép luật): fe-layout-lint, nợ TẮT (`KNOWN_DEBT=none`) ⇒ tệp phải sạch thật. */
const LINT = join(ROOT, '..', '..', '..', '0.Core', '_bmad', 'tests', 'probes', 'fe-layout-lint.mjs');
const coreLint = (...files) => spawnSync(process.execPath, [LINT, ...files], { cwd: ROOT, encoding: 'utf8', env: { ...process.env, KNOWN_DEBT: 'none' } });
const code = (text) => text.replace(/<!--[\s\S]*?-->/g, '').replace(/\/\*[\s\S]*?\*\//g, '').replace(/^\s*\/\/.*$/gm, '').replace(/\s\/\/.*$/gm, '');
const i18n = (lang) => JSON.parse(raw(DIR, 'i18n', `${lang}.json`)).reservation;
const html = () => code(raw(DIR, 'detail', 'reservation-detail.component.html'));
const ts = () => code(raw(DIR, 'detail', 'reservation-detail.component.ts'));
const body = (src, start, end) => src.slice(src.indexOf(start), src.indexOf(end, src.indexOf(start) + start.length));

let u;
let mods;
let gm;
let forms;
const cleanups = [];
before(async () => {
  const loaded = await loadTs(join(DIR, 'reservation.detail.util.ts'));
  u = loaded.mod;
  cleanups.push(loaded.cleanup);
  mods = await gridMods(cleanups);
  gm = await guestMods(cleanups);
  forms = await angularForms();
});
after(() => cleanups.forEach((c) => c?.()));

// ───────────── (1) HÀNH VI ─────────────

test('6: dính phải theo KHUNG — 1920 (khung ~1480) dính 4; 1366 (khung ~926–950) chỉ «Tổng»; ngưỡng đúng 2 đêm trọn khi dính 4 (#121 cột «Nhận / Trả» ⇒ 1270 px)', () => {
  assert.equal(u.GRID_STICKY_MIN_NIGHTS, 2);
  assert.equal(u.gridStickyEnd(1480), 4);
  assert.equal(u.gridStickyEnd(926), 1);
  assert.equal(u.gridStickyEnd(950), 1);
  assert.equal(u.visibleNights(1270), 2);
  assert.equal(u.gridStickyEnd(1270), 4, 'đúng 2 đêm trọn ⇒ vẫn dính 4');
  assert.equal(u.gridStickyEnd(1269), 1, 'thiếu 1 px ⇒ chỉ «Tổng»');
  assert.equal(u.gridStickyEnd(0), 1, 'chưa đo (0) ⇒ an toàn: chỉ «Tổng»');
  assert.equal(u.stickyEndWidth(4), u.GRID_END_WIDTH);
  assert.equal(u.stickyEndWidth(4), 434);
  assert.equal(u.stickyEndWidth(1), u.GRID_END_COLS[0].width);
  assert.equal(u.stickyEndWidth(1), 130);
});

test('6: số đêm thấy TRỌN khi áp số cột dính của khung — #121: 1366 chưa cuộn 1 đêm (cột «Nhận / Trả» còn trên màn), tự cuộn qua nó ⇒ 2 đêm; 1920 = 3', () => {
  const nights = (w) => u.visibleNights(w, u.stickyEndWidth(u.gridStickyEnd(w)));
  const scrolled = (w) => Math.floor((w - u.GRID_ROOM_WIDTH - u.stickyEndWidth(u.gridStickyEnd(w))) / u.GRID_NIGHT_WIDTH);
  assert.equal(u.visibleNights(926), 0, '#113 (dính 4) ở 1366: 0 đêm — lý do của #114');
  assert.equal(nights(926), 1, '#121: cột «Nhận / Trả» ăn 116 px ở vị trí đầu (như bản mẫu dev đã duyệt)');
  assert.equal(nights(950), 1);
  assert.equal(scrolled(926), 2, 'dev #114 «2–3 đêm trở lên»: đạt sau khi cuộn qua «Nhận / Trả» (hôm nay từ đêm thứ hai ⇒ lưới tự cuộn)');
  assert.equal(scrolled(950), 2);
  assert.equal(nights(1480), 3, '1920: dính 4 như #113');
  const end = u.stickyEndWidth(1);
  assert.ok(u.todayVisible(u.todayScrollLeft(15, 30, 926, undefined, end), 15, 926, undefined, end), '1366 chỉ «Tổng» dính ⇒ tự cuộn hiện HẲN cột hôm nay');
});

test('6: thứ tự nhóm cuối — dính 4: Tổng → Tiền DV → Đã TT → Số dư Folio (#113); dính 1: ba cột tiền đi trước, «Tổng» CUỐI (lõi dính N cột cuối)', () => {
  assert.deepEqual(u.gridEndKeys(4), ['total', 'service', 'paid', 'folio']);
  assert.deepEqual(u.gridEndKeys(1), ['service', 'paid', 'folio', 'total']);
  const cols = ['sel', 'room', 'status', 'type', 'guests', 'n1', 'n2', 'total', 'service', 'paid', 'folio'].map((key) => ({ key }));
  const frozen = Object.freeze([...cols]);
  assert.deepEqual(u.arrangeGridEnd(frozen, 4).map((c) => c.key), ['sel', 'room', 'status', 'type', 'guests', 'n1', 'n2', 'total', 'service', 'paid', 'folio']);
  const narrow = u.arrangeGridEnd(frozen, 1);
  assert.deepEqual(narrow.map((c) => c.key), ['sel', 'room', 'status', 'type', 'guests', 'n1', 'n2', 'service', 'paid', 'folio', 'total']);
  assert.notEqual(narrow, frozen, 'mảng MỚI (không sửa đầu vào)');
  assert.equal(narrow.at(-1), cols[7], 'giữ NGUYÊN đối tượng cột (chỉ đổi chỗ)');
  assert.deepEqual(u.arrangeGridEnd([{ key: 'room' }, { key: 'total' }], 1).map((c) => c.key), ['room', 'total'], 'thiếu cột tiền ⇒ không bịa cột');
});

test('7: gridFindStep — ô chữ cùng luật máy chủ (cắt trắng · < 2 ký tự = không lọc · > 100 lỗi ĐÚNG ô) · ô Loại phòng id dương · không đổi ⇒ không gọi lại · xoá ⇒ bỏ lọc', () => {
  const none = u.NO_GRID_FIND;
  assert.ok(Object.isFrozen(none));
  assert.deepEqual(u.gridFindStep({}, none), { kind: 'same', find: none, field: null });
  assert.deepEqual(u.gridFindStep(null, none), { kind: 'same', find: none, field: null });
  assert.deepEqual(u.gridFindStep({ roomCode: '1' }, none), { kind: 'same', find: none, field: null }, '1 ký tự ⇒ không gọi API, không đỏ');
  assert.deepEqual(u.gridFindStep({ roomCode: ' 10 ' }, none), { kind: 'search', find: { roomCode: '10', guestName: null, roomTypeId: null }, field: null });
  assert.deepEqual(u.gridFindStep({ roomCode: 101 }, none).find.roomCode, '101', 'ô chữ phát số ⇒ vẫn là chữ');
  assert.deepEqual(u.gridFindStep({ guestName: 'Hùng' }, none).find, { roomCode: null, guestName: null, roomTypeId: null }, '#114b: hàng lọc bảng KHÔNG quyết guestName (ô tìm hàng công cụ)');
  assert.equal(u.gridFindStep({ roomCode: '10' }, { roomCode: null, guestName: 'Hùng', roomTypeId: null }).find.guestName, 'Hùng', '#114b: lọc cột GIỮ tên khách đang áp');
  assert.deepEqual(u.gridFindStep({ roomTypeId: 3 }, none).find, { roomCode: null, guestName: null, roomTypeId: 3 });
  assert.equal(u.gridFindStep({ roomTypeId: '7' }, none).find.roomTypeId, 7);
  for (const bad of [0, -1, 1.5, 'x', '']) assert.equal(u.gridFindStep({ roomTypeId: bad }, none).find.roomTypeId, null, `roomTypeId ${JSON.stringify(bad)} ⇒ không lọc`);
  const applied = { roomCode: '10', guestName: null, roomTypeId: 2 };
  assert.equal(u.gridFindStep({ roomCode: '10 ', roomTypeId: 2 }, applied).kind, 'same', 'cùng bộ lọc hiệu lực ⇒ không gọi lại');
  assert.deepEqual(u.gridFindStep({}, applied), { kind: 'search', find: { roomCode: null, guestName: null, roomTypeId: null }, field: null }, 'xoá hết ⇒ bỏ lọc (trang 1)');
  assert.equal(u.gridFindStep({ roomCode: 'x'.repeat(100) }, none).kind, 'search', '100 ký tự hợp lệ');
  assert.deepEqual(u.gridFindStep({ roomCode: 'x'.repeat(101) }, applied), { kind: 'tooLong', find: applied, field: 'roomCode' }, '> 100 ⇒ lỗi, GIỮ bộ lọc đang áp');
  assert.equal(u.gridFindStep({ roomCode: 'x'.repeat(101), guestName: 'y'.repeat(101) }, none).field, 'roomCode', '#114b: guestName của túi bảng bị bỏ qua ⇒ chỉ ô Phòng');
});

test('7: gridFindParams bỏ ô không lọc · gridFindActive · GRID_FIND_PARAMS', () => {
  assert.deepEqual([...u.GRID_FIND_PARAMS], ['roomCode', 'guestName', 'roomTypeId']);
  assert.deepEqual(u.gridFindParams(u.NO_GRID_FIND), {});
  assert.deepEqual(u.gridFindParams({ roomCode: '10', guestName: null, roomTypeId: 2 }), { roomCode: '10', roomTypeId: 2 });
  assert.equal(u.gridFindActive(u.NO_GRID_FIND), false);
  assert.equal(u.gridFindActive({ roomCode: null, guestName: 'an', roomTypeId: null }), true);
});

test('7: roomTypeFindItems — loại CÓ trong đơn, không trùng, sắp theo tên (vi), bỏ id rỗng; CÙNG mảng khi không đổi (ô chọn lõi)', () => {
  const rooms = [
    { roomTypeId: 2, roomTypeName: 'Superior' }, { roomTypeId: 1, roomTypeName: 'Deluxe' }, { roomTypeId: 2, roomTypeName: 'Superior' },
    { roomTypeId: null, roomTypeName: 'X' }, { roomTypeId: 0, roomTypeName: 'Y' }, { roomTypeId: 5, roomTypeName: '  ' },
  ];
  const ref = (id) => `Loại phòng #${id}`;   // #116 (N2): tên dự phòng qua hàm (màn: khoá i18n reservation.label.roomTypeRef)
  const first = u.roomTypeFindItems(rooms, [], ref);
  assert.deepEqual(first, [{ id: 1, name: 'Deluxe' }, { id: 5, name: 'Loại phòng #5' }, { id: 2, name: 'Superior' }]);
  assert.equal(u.roomTypeFindItems(rooms, first, ref), first, 'không đổi ⇒ trả CÙNG mảng');
  const more = u.roomTypeFindItems([...rooms, { roomTypeId: 3, roomTypeName: 'Ánh dương' }], first, ref);
  assert.notEqual(more, first);
  assert.deepEqual(more.map((x) => x.id), [3, 1, 5, 2], 'vi: «Ánh dương» trước «Deluxe» trước «Loại phòng #5»');
});

test('7 → #114b: kế hoạch hàng công cụ = chip + ô «Tìm tên khách» + hàng (không ô tìm CHUNG / keywordStep)', () => {
  assert.deepEqual(Object.keys(u.roomToolbarPlan(4, false, false)).sort(), ['chips', 'row', 'search']);
  assert.equal(u.keywordStep, undefined);
});

// ───────────── (2) LƯỚI — HÀNH VI của thành viên component (mã thật qua `_grid-box.mjs`) ─────────────

test('7 → #114b (hành vi): buildGridColumns — cột Phòng / Loại phòng mang `find` của lõi ĐÚNG tham số; Khách KHÔNG find (hiện số); Trạng thái giữ chip (không find); tham số ⇔ TABLE_FIND_PARAMS ⇔ BE ReservationRoomSearchCommand (lessons #23)', () => {
  const x = columnsBox(mods);
  const col = (k) => x.gridColumns.find((c) => c.key === k);
  // 2026-12-06 (_pending g-cell-find): ô chữ khai trần = luật từ khoá máy chủ (100) ⇒ không gõ được quá trần; gridFindStep `tooLong` chỉ còn là chốt dự phòng.
  assert.deepEqual(col('room').find, { type: 'text', placeholder: 'reservation.grid.findRoom', maxLength: mods.RESERVATION_KEYWORD_MAX, param: 'roomCode' }, 'ô lọc Phòng: chữ, gợi ý «Số phòng», ≤ 100 ký tự, tham số roomCode');
  assert.equal(mods.RESERVATION_KEYWORD_MAX, 100, 'trần ô chữ = luật từ khoá máy chủ');
  const { find: guestFind, ...guests } = col('guests');
  assert.equal(guestFind, undefined, '#114b: cột Khách hiện SỐ ⇒ không ô lọc (tìm tên khách ở hàng công cụ)');
  assert.deepEqual(guests, { key: 'guests', label: 'reservation.grid.colGuests', width: `${u.GRID_LEFT_COLS[4].width}px`, align: 'end' });
  assert.equal(col('type').find, TYPE_FIND, 'cột Loại phòng dùng đúng bộ `typeFind` của component');
  assert.equal(col('status').find, undefined, 'Trạng thái lọc bằng chip, không ô lọc cột');
  assert.equal(col('status').width, `${u.GRID_LEFT_COLS[2].width}px`);
  // `typeFind` THẬT (khai một dòng): ô chọn, KHÔNG placeholder ⇒ chữ chuẩn «Tất cả» của lõi (#114b)
  const typeFind = lineBox('private readonly typeFind', {}, { roomTypeItems: [{ id: 1, name: 'Deluxe' }] }).typeFind;
  assert.deepEqual({ ...typeFind, items: undefined }, { type: 'select', items: undefined, value: 'id', label: 'name', param: 'roomTypeId' }, 'ô chọn Loại phòng: giá trị id, nhãn name, tham số roomTypeId, không placeholder riêng');
  assert.deepEqual(typeFind.items(), [{ id: 1, name: 'Deluxe' }], 'danh mục đọc roomTypeItems LÚC MỞ ô (không chụp sớm)');
  const params = [col('room').find.param, typeFind.param].sort();
  assert.deepEqual(params, [...u.TABLE_FIND_PARAMS].sort(), '#114b: ô lọc trong bảng ⇔ TABLE_FIND_PARAMS (roomCode · roomTypeId)');
  assert.deepEqual([...u.GRID_FIND_PARAMS].filter((p) => !u.TABLE_FIND_PARAMS.includes(p)), ['guestName'], '#114b: guestName = ô tìm hàng công cụ');
  const be = readFileSync(BE_CMD, 'utf8');   // nối dây FE ⇔ BE (hai ngôn ngữ — regex là công cụ đúng; hành vi BE do ReservationRoomFilter114Tests canh)
  for (const p of u.GRID_FIND_PARAMS) {
    const prop = p[0].toUpperCase() + p.slice(1);
    assert.match(be, new RegExp(`public (string|int)\\? ${prop} \\{ get; set; \\}`), `BE thiếu ${prop}`);
  }
});

test('6 · 7 mẫu (nối dây — thuộc tính thẻ bảng + hàng công cụ của lõi, regex là công cụ đúng): [stickyEnd]="gridStickyEnd" + hàng lọc lõi ([(findValue)] / (findChange) / findDebounce 400); hàng công cụ chỉ ô tìm tên khách (#114b); 0 dòng khi đang lọc cột vẫn vẽ bảng', () => {
  const h = html();
  const tag = h.match(/<g-simple-table #rvGrid[^>]*>/)?.[0] ?? '';
  for (const attr of ['[stickyEnd]="gridStickyEnd"', '[(findValue)]="gridFind"', '(findChange)="onFind($event)"', 'findDebounce="400"', 'emptyText="reservation.grid.noMatch"']) assert.ok(tag.includes(attr), `thẻ bảng thiếu ${attr}`);
  const bar = body(h, '<g-list-toolbar', '</g-list-toolbar>');
  assert.ok(!/<ct-textbox/.test(bar), 'không ô tự dựng ở hàng công cụ');
  assert.equal((bar.match(/[[(]?search\w*[\])]?="/g) ?? []).length, 6, '#114b: đúng 6 thuộc tính ô tìm lõi (searchLabel · searchPlaceholder · searchMaxlength · searchDebounce · search · searchChange)');
  assert.match(h, /@if \(rowViews\.length === 0 && !gridFindOn\)/, 'đang lọc cột ⇒ không thay bảng bằng g-empty-state (giữ hàng lọc)');
  assert.match(bar, /@if \(gridFindOn && rowViews\.length === 0\) \{[^}]*\(click\)="clearFilter\(\)"/);
});

/** Khung lưới giả: bề ngang quyết số cột dính; `host.style` ghi biến CSS; `zone.run` chạy ngay. */
function fitBox({ width, sticky = 4, shown = 3, typePx = 0, fillerPx = 0 } = {}) {
  const log = { zone: 0, rebuilt: 0, marks: 0, css: {} };
  const x = detailBox(mods, ['private fitGrid('], {
    gridHost: { clientHeight: 600, style: { setProperty: (k, v) => { log.css[k] = v; } } },
    gridFrame: { clientWidth: width, offsetHeight: 620, clientHeight: 600, querySelector: () => ({ offsetHeight: 400 + x.fillerPx }) },
    timesWidth: u.GRID_TIMES_WIDTH, gridStickyEnd: sticky, shownCols: Array.from({ length: shown }, (_, i) => ({ key: `n${i}` })), nightWidth: u.GRID_NIGHT_WIDTH, typePx, fillerPx,
    zone: { run: (fn) => { log.zone++; fn(); } }, buildGridColumns() { log.rebuilt++; }, cdr: { markForCheck() { log.marks++; } },
  });
  return { x, log };
}

test('6 (hành vi): fitGrid — đổi ngưỡng dính theo bề ngang khung ⇒ dựng lại cột TRONG vùng Angular (zone.run) + markForCheck; không đổi ⇒ không dựng lại (không vòng lặp đo); khung hẹp dính «Tổng»', () => {
  const wide = fitBox({ width: 1480, sticky: 4 });
  wide.x.fitGrid();
  assert.deepEqual([wide.log.zone, wide.log.rebuilt, wide.log.marks, wide.x.gridStickyEnd], [0, 0, 0, 4], '1920: vẫn dính 4 ⇒ không đụng cột');
  const narrow = fitBox({ width: 1000, sticky: 4, shown: 1 });
  narrow.x.fitGrid();
  assert.deepEqual([narrow.log.zone, narrow.log.rebuilt, narrow.log.marks, narrow.x.gridStickyEnd], [1, 1, 1, 1], 'khung hẹp: chỉ «Tổng» dính ⇒ dựng lại cột đúng MỘT lần trong zone');
  narrow.x.fitGrid();
  assert.equal(narrow.log.rebuilt, 1, 'đo lại cùng khung ⇒ không dựng lại thêm');
  const grow = fitBox({ width: 1480, sticky: 1 });
  grow.x.fitGrid();
  assert.deepEqual([grow.x.gridStickyEnd, grow.log.rebuilt], [4, 1], 'khung giãn ra ⇒ trả lại dính 4');
  const type = u.typeColumnWidth(1000, 1, u.GRID_NIGHT_WIDTH, 1, u.GRID_TIMES_WIDTH);
  assert.notEqual(type, u.typeColumnWidth(1000, 1, u.GRID_NIGHT_WIDTH, 4, u.GRID_TIMES_WIDTH), 'ca này phân biệt được nhóm dính 1 với 4 (nếu không, không bắt được đo sai nhóm)');
  assert.equal(narrow.log.css['--rv-type-w'], `${type}px`, 'cột «Loại phòng» đo theo nhóm dính ĐANG áp (end = 1 sau khi đổi)');
  assert.equal(narrow.log.css['--rv-filler-h'], '180px', 'hàng đệm = chiều cao host − thanh cuộn − (bảng − hàng đệm cũ) = 600 − 20 − 400');
  const calm = fitBox({ width: 1000, sticky: 1, shown: 1, typePx: type, fillerPx: 180 });
  calm.x.fitGrid();
  assert.deepEqual(calm.log.css, {}, 'số không đổi ⇒ không ghi biến CSS (không vòng lặp đo)');
  const empty = detailBox(mods, ['private fitGrid('], { gridHost: null, gridFrame: null });
  assert.doesNotThrow(() => empty.fitGrid(), 'chưa có khung ⇒ bỏ qua');
});

test('6 (nối dây): chỉ MỘT ResizeObserver cho lưới (đo trong fitGrid, không thêm bộ theo dõi thứ hai)', () => {
  assert.equal((ts().match(/new ResizeObserver\(/g) ?? []).length, 1, 'không thêm ResizeObserver (đếm trong mã đã bỏ chú thích — regex đúng công cụ: không có hàm để chạy)');
});

test('6 (hành vi): scrollToToday — cuộn theo nhóm dính PHẢI ĐANG áp (stickyEndWidth(gridStickyEnd)) và bề rộng «Nhận / Trả»', () => {
  const cols = Array.from({ length: 12 }, (_, i) => ({ day: `2026-12-${String(i + 1).padStart(2, '0')}` }));
  const scroll = (sticky, width) => {
    const frame = { clientWidth: width, scrollLeft: -1 };
    const x = detailBox(mods, ['private scrollToToday('], { gridFrame: frame, grid: { systemDate: '2026-12-08' }, systemDate: null, shownCols: cols, typePx: 180, gridStickyEnd: sticky, timesWidth: u.GRID_TIMES_WIDTH, scrollPending: true });
    x.scrollToToday();
    return { left: frame.scrollLeft, pending: x.scrollPending };
  };
  const expect = (sticky, width) => u.todayScrollLeft(7, 12, width, u.GRID_ROOM_WIDTH - u.GRID_LEFT_COLS[3].width + 180, u.stickyEndWidth(sticky), u.GRID_TIMES_WIDTH);
  assert.deepEqual(scroll(4, 926), { left: expect(4, 926), pending: false });
  assert.deepEqual(scroll(1, 926), { left: expect(1, 926), pending: false });
  assert.deepEqual(scroll(1, 880), { left: expect(1, 880), pending: false });
  assert.notEqual(expect(1, 880), u.todayScrollLeft(7, 12, 880, u.GRID_ROOM_WIDTH, u.stickyEndWidth(1), u.GRID_TIMES_WIDTH), 'ca 880 px phân biệt khối dính ĐO THẬT (Loại phòng nhận phần dư) với bề rộng tối thiểu');
  assert.notEqual(expect(4, 926), expect(1, 926), 'hai nhóm dính cho hai vị trí cuộn KHÁC nhau (nếu không, ca này không phân biệt được)');
  const none = detailBox(mods, ['private scrollToToday('], { gridFrame: null, scrollPending: true });
  none.scrollToToday();
  assert.equal(none.scrollPending, false, 'chưa có khung ⇒ chỉ tắt cờ chờ cuộn');
});

/** onFind / onGuestSearch / clearFilter THẬT; `loadRooms` giả ghi (turn, trang, nguyên nhân). */
function findBox(over = {}) {
  const loads = [];
  const x = detailBox(mods, ['onFind(', 'onGuestSearch(', 'clearFilter(', 'private roomsParams('], {
    hotelChanged: false, editing: false, appliedFind: mods.NO_GRID_FIND, gridFind: {}, guestSearch: '', roomFilter: 'all', chips: 0, buildRoomChips() { x.chips++; },
    roleContext: { currentDepartment: 3 }, data: { id: 77 }, roomsPageSize: 25, loadRooms: (turn, page, cause) => loads.push([turn, page, cause]), ...over,
  });
  return { x, loads };
}

test('7 (hành vi): onFind — chỉ `search` mới nạp TRANG 1 (lý do «filter»); 1 ký tự / không đổi / quá dài ⇒ không nạp, giữ bộ lọc đang áp; đang Sửa giá / khách sạn đổi ⇒ trả ô lọc về bộ đang áp (không đưa guestName vào túi bảng)', () => {
  const m = findBox();
  m.x.onFind({ roomCode: '1' });
  assert.deepEqual([m.loads.length, m.x.appliedFind], [0, mods.NO_GRID_FIND], '1 ký tự khi chưa lọc ⇒ chờ: không gọi API, không đổi bộ lọc');
  m.x.onFind({ roomCode: ' 10 ', roomTypeId: 2 });
  assert.deepEqual(m.x.appliedFind, { roomCode: '10', guestName: null, roomTypeId: 2 }, 'bộ lọc đang áp cập nhật (cắt trắng)');
  assert.deepEqual(m.loads, [[3, 1, 'filter']], 'nạp TRANG 1 của khách sạn đang mở, nguyên nhân «filter» (tự cuộn tới hôm nay)');
  m.x.onFind({ roomCode: '10 ', roomTypeId: 2 });
  assert.equal(m.loads.length, 1, 'cùng bộ lọc hiệu lực ⇒ không gọi lại');
  m.x.onFind({ roomCode: 'x'.repeat(101), roomTypeId: 2 });
  assert.equal(m.loads.length, 1, 'quá dài ⇒ không lọc (chốt dự phòng)');
  assert.deepEqual(m.x.appliedFind, { roomCode: '10', guestName: null, roomTypeId: 2 }, 'quá dài ⇒ GIỮ bộ lọc đang áp');
  m.x.onFind({});
  assert.deepEqual([m.x.appliedFind, m.loads.length], [{ roomCode: null, guestName: null, roomTypeId: null }, 2], 'xoá hết ô ⇒ bỏ lọc, nạp lại trang 1');
  for (const [name, over] of [['khách sạn đổi', { hotelChanged: true }], ['đang Sửa giá', { editing: true }]]) {
    const applied = { roomCode: '10', guestName: 'Hùng', roomTypeId: 3 };
    const n = findBox({ ...over, appliedFind: applied, gridFind: { roomCode: 'x' } });
    n.x.onFind({ roomCode: 'moi' });
    assert.deepEqual(n.x.gridFind, { roomCode: '10', roomTypeId: 3 }, `${name}: ô lọc về bộ đang áp; guestName KHÔNG nằm trong túi ô lọc của bảng (#114b)`);
    assert.deepEqual([n.loads.length, n.x.appliedFind], [0, applied], `${name}: không nạp, không đổi bộ lọc`);
  }
});

test('7 (hành vi): lọc cột giữ tên khách đang áp (#114b); tham số trang = chip + ô lọc cột + tên khách (CÙNG roomListFilter với Xuất Excel); Xoá lọc xoá cả ô tìm tên khách rồi nạp trang 1', () => {
  const m = findBox({ appliedFind: { roomCode: null, guestName: 'Hùng', roomTypeId: null } });
  m.x.onFind({ roomTypeId: 3 });
  assert.deepEqual(m.x.appliedFind, { roomCode: null, guestName: 'Hùng', roomTypeId: 3 }, 'đổi ô lọc cột GIỮ tên khách (ô tìm ở hàng công cụ)');
  const filtered = findBox({ roomFilter: 'unassigned', appliedFind: { roomCode: '10', guestName: 'An', roomTypeId: 2 } }).x.roomsParams(4);
  assert.deepEqual(filtered, { reservationId: 77, pageIndex: 4, pageSize: 25, ...u.roomListFilter('unassigned', { roomCode: '10', guestName: 'An', roomTypeId: 2 }) }, 'tham số trang gồm ô lọc cột + tên khách + chip');
  assert.deepEqual({ roomCode: filtered.roomCode, guestName: filtered.guestName, roomTypeId: filtered.roomTypeId }, { roomCode: '10', guestName: 'An', roomTypeId: 2 });
  assert.equal(filtered.unassigned, true, 'chip «Chưa xếp phòng» vào tham số');
  const clear = findBox({ roomFilter: 'noGuest', appliedFind: { roomCode: '10', guestName: 'An', roomTypeId: 2 }, gridFind: { roomCode: '10' }, guestSearch: 'An' });
  clear.x.clearFilter();
  assert.deepEqual([clear.x.roomFilter, clear.x.appliedFind, clear.x.gridFind, clear.x.guestSearch, clear.x.chips, clear.loads], ['all', mods.NO_GRID_FIND, {}, '', 1, [[3, 1, 'filter']]], 'chip về Tất cả, bỏ mọi ô lọc + ô tìm tên khách, dựng lại chip, nạp trang 1');
  for (const over of [{ editing: true }, { hotelChanged: true }]) {
    const blocked = findBox({ ...over, roomFilter: 'noGuest', guestSearch: 'An' });
    blocked.x.clearFilter();
    assert.deepEqual([blocked.x.roomFilter, blocked.x.guestSearch, blocked.loads.length], ['noGuest', 'An', 0], 'đang Sửa giá / khách sạn đổi ⇒ Xoá lọc không làm gì');
  }
});

test('7 (nối dây): không còn câu lỗi ô lọc ở hàng công cụ (2026-12-05, UL34 — Validate = CHỈ lõi)', () => {
  assert.ok(!/findError/.test(ts()), 'không còn thành viên / lời gọi findError (mã đã gỡ — regex đúng công cụ)');
});

// ───────────── (3) HỘP KHÁCH — validate CHỈ lõi ─────────────

test('1–3 (nối dây — mã đã gỡ / không đặt con trỏ khi mở; regex là công cụ đúng, hành vi thật do lint LÕI UL31 + UL32 chạy ở đây): không errorKey / attempted / revealError / focusFirst; lint lõi sạch KHÔNG nợ', () => {
  const rawTs = raw(DIR, 'guest', 'reservation-guest-form.component.ts');
  const rawHtml = raw(DIR, 'guest', 'reservation-guest-form.component.html');
  const g = code(rawTs);
  assert.ok(!/\bget errorKey\b|\battempted\b|\brevealError\(|\bfocusFirst\(|\.focus\(\)/.test(g), 'không luồng lỗi tự viết');
  const init = body(g, 'ngOnInit(): void {', '\n  }');
  assert.ok(init.length > 0 && !/focus|setTimeout|afterNextRender/.test(init), 'mở hộp: không đặt con trỏ');
  assert.match(init, /this\.form\.markAsUntouched\(\);/, 'mở hộp: không ô đỏ (ngOnInit dựng subscription rxjs + watchControls của lõi nên không chạy được qua hộp giả)');
  const lint = coreLint(join(DIR, 'guest', 'reservation-guest-form.component.ts'), join(DIR, 'guest', 'reservation-guest-form.component.html'));
  assert.ok(!/UL3[12]/.test(lint.stdout), lint.stdout);
  assert.equal(lint.status, 0, lint.stdout + lint.stderr);
  assert.ok(rawHtml.includes('g-errors-inline'));
  const detail = ts();
  assert.match(detail, /this\.dialog\.open\(ReservationGuestFormComponent, \{[\s\S]*?autoFocus: false/, 'hộp lõi autoFocus: false (lời gọi mở hộp nằm ở nhiều chỗ của hộp đơn — regex đúng công cụ)');
});

test('1–3 (hành vi): nút chính còn lỗi ⇒ revealFieldErrors của LỚP NỀN (bộ lõi) và KHÔNG gửi; form hợp lệ ⇒ gửi; bước hồ sơ trùng chưa chọn hồ sơ ⇒ cùng đường; thiếu quyền ⇒ không gửi, không reveal', async () => {
  const bad = guestSaveBox(forms, gm);   // sex trống ⇒ INVALID
  await bad.x.save();
  assert.deepEqual([bad.calls.reveals, bad.calls.sent, bad.x.busy], [1, 0, false], 'còn lỗi ⇒ reveal (đỏ MỌI ô + con trỏ ô đầu — lõi), không gửi');
  const good = guestSaveBox(forms, gm, { values: { sex: 0 } });
  await good.x.save();
  assert.deepEqual([good.calls.reveals, good.calls.sent], [0, 1], 'form hợp lệ ⇒ gửi, không reveal');
  const noCandidate = guestSaveBox(forms, gm, { step: 'duplicate', values: { sex: 0 } });
  await noCandidate.x.useCandidate();
  assert.deepEqual([noCandidate.calls.reveals, noCandidate.calls.sent], [1, 0], 'bước hồ sơ trùng chưa chọn hồ sơ ⇒ lỗi dưới ô hồ sơ + con trỏ (cùng đường lõi), không gửi');
  const stepForm = newGuestForm(forms, gm, { sex: 0 });
  const viaSave = guestSaveBox(forms, gm, { step: 'duplicate', form: stepForm });
  await viaSave.x.save();
  assert.deepEqual([viaSave.calls.reveals, viaSave.calls.sent], [1, 0], 'ở bước hồ sơ trùng, «Lưu» = «Dùng hồ sơ này»: chưa chọn ⇒ reveal');
  const forbidden = guestSaveBox(forms, gm, { allowed: false });
  await forbidden.x.save();
  assert.deepEqual([forbidden.calls.reveals, forbidden.calls.sent], [0, 0], 'thiếu quyền ⇒ dừng ở blocked() trước cả kiểm lỗi');
});

test('1–3 (hành vi): lỗi máy chủ CÓ field ⇒ đúng ô (placeServerFieldError của lõi) rồi reveal SAU khi mở lại nút (busy = false); field lạ / không field ⇒ dải cuối thân', async () => {
  const reply = { outcome: { ok: false, code: '', field: 'phone', message: 'SĐT sai' }, res: {}, attempt: {} };
  const onField = guestSaveBox(forms, gm, { values: { sex: 0 }, reply });
  await onField.x.save();
  assert.deepEqual(onField.calls.placed.map((a) => [a[1], a[2]]), [['phone', 'SĐT sai']], 'lỗi gắn đúng ô phone với câu của máy chủ');
  assert.deepEqual([onField.calls.reveals, onField.calls.busyAtReveal, onField.x.serverNote], [1, [false], null], 'reveal MỘT lần, lúc nút đã mở lại; không dải báo cuối thân');
  const unknown = guestSaveBox(forms, gm, { values: { sex: 0 }, reply, placed: false });
  await unknown.x.save();
  assert.deepEqual([unknown.calls.reveals, unknown.x.serverNote], [0, { tone: 'error', text: 'SĐT sai' }], 'field lạ (lõi không đặt được) ⇒ dải lỗi cuối thân, không reveal');
  const noField = guestSaveBox(forms, gm, { values: { sex: 0 }, reply: { outcome: { ok: false, code: '', field: '', message: 'Không ghi được' }, res: {}, attempt: {} } });
  await noField.x.save();
  assert.deepEqual([noField.calls.placed.length, noField.calls.reveals, noField.x.serverNote?.text], [0, 0, 'Không ghi được'], 'không field ⇒ dải cuối thân');
});

test('1–3 (hành vi): lỗi ô Khách (ct-select-for-api không phải CVA) chỉ hiện khi ô ĐÃ CHẠM (không cờ riêng); lỗi máy chủ của ô ưu tiên hơn câu «Chọn một khách»', () => {
  const { FormControl, FormGroup, Validators } = forms;
  const make = (touched, errors) => {
    const customerId = new FormControl(null, Validators.required);
    if (errors) customerId.setErrors(errors);
    if (touched) customerId.markAsTouched();
    return guestBox(gm, ['get customerError('], { form: new FormGroup({ customerId }) });
  };
  assert.equal(make(false, null).customerError, null, 'mở hộp / chưa chạm ⇒ không đỏ');
  assert.equal(make(true, null).customerError, 'reservation.guest.err.customer', 'đã chạm + trống ⇒ «Chọn một khách»');
  assert.equal(make(true, { server: 'Khách đã bị xoá' }).customerError, 'Khách đã bị xoá', 'lỗi máy chủ thắng');
  const valid = guestBox(gm, ['get customerError('], { form: new FormGroup({ customerId: new FormControl(5, Validators.required) }) });
  valid.form.get('customerId').markAsTouched();
  assert.equal(valid.customerError, null, 'ô hợp lệ ⇒ không lỗi');
});

test('1–3 (nối dây — lớp nền + mẫu; regex là công cụ đúng): hộp kế thừa lớp nền ghi, không còn bản sao reveal / hộp xác nhận; candidateId bắt buộc; thân hộp g-errors-inline', () => {
  const g = code(raw(DIR, 'guest', 'reservation-guest-form.component.ts'));
  // Đợt sửa sau rà #125: không còn bản sao tay — hộp khách kế thừa lớp nền ghi; bộ lõi (markAllAsTouched ⇒ detectChanges ⇒ focusFirstInvalid) ở MỘT hàm chung `revealInvalidFields` (canh ở reservation-validate-115 #2)
  assert.match(g, /export class ReservationGuestFormComponent extends ReservationWriteBase /);
  assert.doesNotMatch(g, /focusFirstInvalid|markAllAsTouched|revealErrors\(|private async askConfirm/, 'không còn bản sao reveal / hộp xác nhận của lớp nền');
  assert.match(g, /this\.form\.get\('candidateId'\)!\.setValidators\(Validators\.required\);/, 'bước hồ sơ trùng: lỗi dưới ô hồ sơ nhờ validator required (constructor — không chạy được qua hộp giả)');
  assert.match(raw(DIR, 'guest', 'reservation-guest-form.component.html'), /class="body-modal g-w-100 g-errors-inline"/);
});

test('i18n vi / en: findRoom · #114b searchGuest · searchGuestHint · noMatch · clearFilter; bỏ search / searchHint / findGuest / findTypeAll', () => {
  const vi = i18n('vi');
  assert.equal(vi.grid.findRoom, 'Số phòng');
  assert.equal(vi.grid.searchGuest, 'Tìm tên khách');
  for (const [lang, r] of [['vi', vi], ['en', i18n('en')]]) {
    for (const k of ['findRoom', 'searchGuest', 'searchGuestHint', 'noMatch', 'clearFilter']) assert.ok(r.grid[k]?.trim(), `${lang}: grid.${k}`);
    for (const k of ['search', 'searchHint', 'findGuest', 'findTypeAll']) assert.equal(r.grid[k], undefined, `${lang}: bỏ grid.${k}`);
  }
});

test('5: chuỗi `npm run check` gọi lint của LÕI (MỘT bước, phạm vi FE PMS) — không còn cổng tạm tự dựng; nợ UL31 của form cũ ĐÃ TRẢ HẾT (2026-12-05) — sổ nợ DỰ ÁN không còn dòng UL31', () => {
  const chain = JSON.parse(raw(ROOT, 'package.json')).scripts.check.split('&&').map((x) => x.trim());
  assert.equal(chain.filter((c) => c.includes('fe-layout-lint.mjs')).length, 1);
  assert.ok(chain.includes('node ../../../0.Core/_bmad/tests/probes/fe-layout-lint.mjs src/Apps/PMS/FE/src/app'));
  assert.ok(!chain.some((c) => /check-validate-core/.test(c)), 'bỏ cổng tạm');
  const debt = join(ROOT, '..', '..', 'hms', 'scripts', 'ui-known-debt.txt');
  const lines = readFileSync(debt, 'utf8').split('\n').filter((l) => l.startsWith('fe-layout ') && /:(tu-focus-khi-mo|getter-loi-dau|co-attempted)\s/.test(l));
  // Trước 2026-12-05 sổ có nợ UL31 của form cũ (hộp khách trả trước); đợt trả nợ 2026-12-05 sửa hết mã ⇒ thêm lại dòng UL31 = nợ MỚI, phải dev duyệt.
  assert.deepEqual(lines, [], 'nợ UL31 đã trả hết — không còn dòng trong sổ nợ dự án');
});
