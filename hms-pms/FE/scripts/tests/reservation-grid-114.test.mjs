// =============================================================================
// reservation-grid-114.test.mjs — đợt #114 Reservation (dev CHỐT 2026-12-05 — decisions #114; ui-design-detail.md «v2.16 — #114»; ui-design-guest.md mục 14):
//   (1) HÀNH VI hàm thuần `reservation.detail.util.ts`: số cột dính PHẢI theo khung (gridStickyEnd — 4 khi còn ≥ 2 đêm trọn, ngược lại chỉ «Tổng»), bề rộng nhóm dính
//       (stickyEndWidth), thứ tự nhóm cuối (gridEndKeys / arrangeGridEnd — «Tổng» CUỐI khi chỉ nó dính), số đêm thấy được 1366 / 1920; lọc trong cột (gridFindStep /
//       gridFindParams / gridFindActive — cùng luật CheckKeyword của máy chủ), danh mục ô lọc «Loại phòng» (roomTypeFindItems).
//   (2) NỐI DÂY lưới: cột Phòng / Khách / Loại phòng mang `find` của lõi đúng tham số, tham số = thuộc tính ReservationRoomSearchCommand BE (lessons #23); KHÔNG còn ô tìm
//       ở hàng công cụ; `[stickyEnd]="gridStickyEnd"` đo trong fitGrid (KHÔNG ResizeObserver thứ hai); đổi ô lọc ⇒ trang 1 qua loadRooms (gridGate giữ lưới cũ).
//   (3) NỐI DÂY hộp khách: validate CHỈ lõi — không errorKey / attempted / revealError / focusFirst, không tự đặt con trỏ khi mở; nút chính còn lỗi ⇒ markAllAsTouched +
//       focusFirstInvalid của lõi; lỗi ô Khách theo `touched`; luật máy của LÕI fe-layout-lint UL31 (Validate = CHỈ lõi) + UL32 (khung chuẩn g-errors-inline) sạch KHÔNG cần nợ;
//       chuỗi `npm run check` gọi lint của lõi (điều phối 2026-12-05: dùng lõi, bỏ cổng tạm tự dựng).
//   Đột biến trên BẢN SAO: đặt `RESERVATION_FE_DIR` (thư mục module bản sao; giữ `../../shared` cạnh nó). Chạy: `node --test scripts/tests/reservation-grid-114.test.mjs` (ở FE/).
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { spawnSync } from 'node:child_process';
import { join } from 'node:path';
import { APP, ROOT, loadTs } from './_ts-loader.mjs';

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
const cleanups = [];
before(async () => {
  const loaded = await loadTs(join(DIR, 'reservation.detail.util.ts'));
  u = loaded.mod;
  cleanups.push(loaded.cleanup);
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

// ───────────── (2) NỐI DÂY LƯỚI ─────────────

test('7 → #114b: cột Phòng / Loại phòng mang `find` của lõi ĐÚNG tham số (Khách: không — ô tìm hàng công cụ); Trạng thái giữ chip (không find); tham số = thuộc tính BE ReservationRoomSearchCommand (lessons #23)', () => {
  const t = ts();
  const cols = body(t, 'this.gridColumns = arrangeGridEnd([', '], this.gridStickyEnd);');
  // 2026-12-06 (_pending g-cell-find): ô chữ khai trần = luật từ khoá máy chủ (100) ⇒ không gõ được quá trần; gridFindStep `tooLong` chỉ còn là chốt dự phòng.
  assert.match(cols, /\{ key: 'room', [^\n]*find: \{ \.\.\.findText\(\{ placeholder: 'reservation\.grid\.findRoom', maxLength: RESERVATION_KEYWORD_MAX \}\), param: 'roomCode' \} \}/);
  assert.match(cols, /\{ key: 'guests', label: 'reservation\.grid\.colGuests', width: `\$\{GRID_LEFT_COLS\[4\]\.width\}px`, align: 'end' \},/, '#114b: cột Khách hiện SỐ ⇒ không ô lọc');
  assert.ok(!/\{ key: 'guests', [^\n]*find:/.test(cols), '#114b: cột Khách không find');
  assert.match(cols, /\{ key: 'type', [^\n]*find: this\.typeFind \}/);
  assert.match(t, /private readonly typeFind: FindDef = \{ type: 'select', items: \(\) => this\.roomTypeItems, value: 'id', label: 'name', param: 'roomTypeId' \};/, '#114b: không placeholder ⇒ chữ chuẩn «Tất cả» của lõi');
  assert.ok(!/\{ key: 'status', [^\n]*find:/.test(cols), 'Trạng thái lọc bằng chip');
  const params = [...cols.matchAll(/param: '(\w+)'/g)].map((m) => m[1]).concat([...t.matchAll(/param: '(\w+)' \};/g)].map((m) => m[1]));
  assert.deepEqual(params.sort(), [...u.TABLE_FIND_PARAMS].sort(), '#114b: ô lọc trong bảng ⇔ TABLE_FIND_PARAMS (roomCode · roomTypeId)');
  assert.deepEqual([...u.GRID_FIND_PARAMS].filter((p) => !u.TABLE_FIND_PARAMS.includes(p)), ['guestName'], '#114b: guestName = ô tìm hàng công cụ');
  const be = readFileSync(BE_CMD, 'utf8');
  for (const p of u.GRID_FIND_PARAMS) {
    const prop = p[0].toUpperCase() + p.slice(1);
    assert.match(be, new RegExp(`public (string|int)\\? ${prop} \\{ get; set; \\}`), `BE thiếu ${prop}`);
  }
});

test('6 · 7: mẫu — [stickyEnd]="gridStickyEnd" + hàng lọc lõi ([(findValue)] / (findChange) / findDebounce 400); hàng công cụ chỉ ô tìm tên khách của lõi (#114b); 0 dòng khi đang lọc cột vẫn vẽ bảng', () => {
  const h = html();
  assert.match(h, /<g-simple-table #rvGrid [^>]*\[stickyEnd\]="gridStickyEnd"[^>]*\[\(findValue\)\]="gridFind" \(findChange\)="onFind\(\$event\)" findDebounce="400" emptyText="reservation\.grid\.noMatch"/);
  const bar = body(h, '<g-list-toolbar', '</g-list-toolbar>');
  assert.ok(!/<ct-textbox/.test(bar), 'không ô tự dựng ở hàng công cụ');
  assert.equal((bar.match(/[[(]?search\w*[\])]?="/g) ?? []).length, 6, '#114b: đúng 6 thuộc tính ô tìm lõi (searchLabel · searchPlaceholder · searchMaxlength · searchDebounce · search · searchChange)');
  assert.match(h, /@if \(rowViews\.length === 0 && !gridFindOn\)/, 'đang lọc cột ⇒ không thay bảng bằng g-empty-state (giữ hàng lọc)');
  assert.match(bar, /@if \(gridFindOn && rowViews\.length === 0\) \{[^}]*\(click\)="clearFilter\(\)"/);
});

test('6: đo trong fitGrid — CÙNG ResizeObserver (một), đổi ngưỡng ⇒ dựng lại cột trong vùng Angular; tự cuộn theo nhóm dính ĐANG áp', () => {
  const t = ts();
  assert.equal((t.match(/new ResizeObserver\(/g) ?? []).length, 1, 'không thêm ResizeObserver');
  const fit = body(t, 'private fitGrid(): void {', '\n  }');
  assert.match(fit, /const end = gridStickyEnd\(frame\.clientWidth, this\.timesWidth\);\s*if \(end !== this\.gridStickyEnd\) this\.zone\.run\(\(\) => \{ this\.gridStickyEnd = end; this\.buildGridColumns\(\); this\.cdr\.markForCheck\(\); \}\);/);
  assert.match(t, /todayScrollLeft\([^;]*stickyEndWidth\(this\.gridStickyEnd\), this\.timesWidth\);/);
});

test('7: onFind — đang Sửa giá / khách sạn đổi ⇒ trả ô lọc về bộ đang áp; quá dài ⇒ không lọc (giữ bộ đang áp — 2026-12-05 UL34: bỏ chữ lỗi ở hàng công cụ); chỉ `search` mới nạp TRANG 1 (loadRooms → gridGate giữ lưới cũ); tham số trang gồm ô lọc', () => {
  const t = ts();
  const on = body(t, 'onFind(value: SimpleTableFindValue): void {', 'clearFilter(): void {');
  assert.match(on, /if \(this\.hotelChanged \|\| this\.editing\) \{ this\.gridFind = tableFindValue\(this\.appliedFind\); return; \}/, '#114b: túi ô lọc bảng KHÔNG chứa guestName');
  assert.match(on, /const step = gridFindStep\(value, this\.appliedFind\);/);
  assert.ok(!/findError/.test(t), '2026-12-05 (UL34): không còn câu lỗi ô lọc ở hàng công cụ');
  const stop = on.indexOf("if (step.kind !== 'search') return;");
  assert.ok(stop > 0 && stop < on.indexOf('this.appliedFind = step.find;') && stop < on.indexOf('this.loadRooms('));
  assert.match(on, /this\.loadRooms\(this\.roleContext\.currentDepartment, 1, 'filter'\);/);
  const load = body(t, 'private loadRooms(', 'get gridView()');
  assert.ok(load.includes('this.gridGate.start();'), 'nạp lại qua gridGate (giữ lưới cũ — #113 D12)');
  assert.match(t, /\.\.\.roomListFilter\(this\.roomFilter, this\.appliedFind\) \};/);
  assert.match(t, /this\.roomTypeItems = roomTypeFindItems\(roomTypeFindSource\(this\.counts\?\.roomTypes, this\.knownRooms\.values\(\)\), this\.roomTypeItems, \(id\) => this\.translate\.instant\('reservation\.label\.roomTypeRef', \{ id \}\)\);/, '#114b: MỌI loại của đơn (GetRoomCounts); #116: tên dự phòng qua i18n');
  const clear = body(t, 'clearFilter(): void {', '\n  }');
  assert.match(clear, /this\.appliedFind = NO_GRID_FIND;\s*this\.gridFind = \{\};\s*this\.guestSearch = '';/, '#114b: Xoá lọc xoá cả ô tìm tên khách');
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

// ───────────── (3) NỐI DÂY HỘP KHÁCH — validate CHỈ lõi ─────────────

test('1–3: hộp khách — không errorKey / attempted / revealError / focusFirst; KHÔNG tự đặt con trỏ khi mở; lint lõi UL31 + UL32 sạch (không nợ)', () => {
  const rawTs = raw(DIR, 'guest', 'reservation-guest-form.component.ts');
  const rawHtml = raw(DIR, 'guest', 'reservation-guest-form.component.html');
  const g = code(rawTs);
  assert.ok(!/\bget errorKey\b|\battempted\b|\brevealError\(|\bfocusFirst\(|\.focus\(\)/.test(g), 'không luồng lỗi tự viết');
  const init = body(g, 'ngOnInit(): void {', '\n  }');
  assert.ok(init.length > 0 && !/focus|setTimeout|afterNextRender/.test(init), 'mở hộp: không đặt con trỏ');
  assert.match(init, /this\.form\.markAsUntouched\(\);/, 'mở hộp: không ô đỏ');
  const lint = coreLint(join(DIR, 'guest', 'reservation-guest-form.component.ts'), join(DIR, 'guest', 'reservation-guest-form.component.html'));
  assert.ok(!/UL3[12]/.test(lint.stdout), lint.stdout);
  assert.equal(lint.status, 0, lint.stdout + lint.stderr);
  assert.ok(rawHtml.includes('g-errors-inline'));
  const detail = ts();
  assert.match(detail, /this\.dialog\.open\(ReservationGuestFormComponent, \{[\s\S]*?autoFocus: false/, 'hộp lõi autoFocus: false');
});

test('1–3: hộp khách — nút chính còn lỗi ⇒ markAllAsTouched + focusFirstInvalid của LÕI; lỗi ô Khách theo touched; lỗi máy chủ có field ⇒ cùng đường; g-errors-inline', () => {
  const g = code(raw(DIR, 'guest', 'reservation-guest-form.component.ts'));
  assert.match(g, /import \{ focusFirstInvalid \} from '@ui\/dialogs\/dialog-save-flow\/focus-first-invalid';/);
  const reveal = body(g, 'private async revealErrors(): Promise<void> {', '\n  }');
  assert.ok(reveal.indexOf('this.form.markAllAsTouched();') > 0 && reveal.indexOf('this.form.markAllAsTouched();') < reveal.indexOf('this.cdr.detectChanges();')
    && reveal.indexOf('this.cdr.detectChanges();') < reveal.indexOf('await focusFirstInvalid(this.host.nativeElement);'), 'chạm mọi ô ⇒ vẽ lỗi ⇒ lõi tìm ô lỗi đầu theo DOM');
  const save = body(g, 'async save(force = false): Promise<void> {', 'this.busy = true;');
  assert.match(save, /if \(!force && this\.modeInvalid\(\)\) \{ await this\.revealErrors\(\); return; \}/);
  assert.match(g, /if \(!c \|\| c\.valid \|\| !c\.touched\) return null;/, 'lỗi ô Khách (ct-select-for-api) theo touched');
  assert.match(g, /placeServerFieldError\(this\.form, sent\.outcome\.field, message\)\) \{\s*this\.busy = false;\s*await this\.revealErrors\(\);/);
  assert.match(g, /if \(!customerId\) \{ await this\.revealErrors\(\); return; \}/, 'bước hồ sơ trùng: lỗi dưới ô hồ sơ (validator required)');
  assert.match(g, /this\.form\.get\('candidateId'\)!\.setValidators\(Validators\.required\);/);
  assert.match(raw(DIR, 'guest', 'reservation-guest-form.component.html'), /class="body-modal g-w-100 g-errors-inline"/);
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
