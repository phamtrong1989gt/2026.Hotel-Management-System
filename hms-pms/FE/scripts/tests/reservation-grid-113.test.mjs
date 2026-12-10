// =============================================================================
// reservation-grid-113.test.mjs — LƯỚI «Phòng & giá» của hộp chi tiết đơn, đợt #113 (dev CHỐT 2026-12-05 — Reservation decisions #113; ui-design-detail.md «v2.15»); SIẾT 2026-12-09 (decisions #129):
//   (1) HÀNH VI hàm thuần của `reservation.detail.util.ts`: nhóm dính PHẢI Tổng → Tiền DV → Đã TT → Số dư Folio (GRID_END_COLS), khối trái 5 cột, số đêm thấy được (visibleNights — 1366 / 1920),
//       ô «Tiền DV» / «Đã TT» (roomMoneyColumns: chữ, tông, số 0 mờ, không số ⇒ «—», tooltip x / y).
//   (2) HÀNH VI của THÀNH VIÊN component chạy bằng mã THẬT (`_grid-box.mjs` → `_box-harness.mjs`, `this` giả): buildGridColumns (thứ tự + bề rộng + nhãn + tooltip cột), refreshGrid (hàng «Tổng theo đêm» chỉ có
//       «Tổng» + đêm đang vẽ; hàng đệm), FILLER_ROW rỗng, rowView (nguồn ô tiền: lưới trước / phòng-đơn sau), money(), onRowClick, gridView (mờ khi nạp lại), LoadGate nối markForCheck, ngOnDestroy gỡ cổng,
//       loadRooms (start / stop cổng, cùng tham số, bỏ kết quả cũ).
//   (3) NỐI DÂY còn lại — chỉ chỗ regex là công cụ đúng (thuộc tính MẪU HTML của thẻ bảng lõi; mã đã gỡ; hình DTO FE ⇔ BE; i18n).
//   Đột biến trên BẢN SAO: đặt `RESERVATION_FE_DIR` (thư mục module bản sao; giữ `../../shared` cạnh nó). Chạy: `node --test scripts/tests/reservation-grid-113.test.mjs`.
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import { APP, ROOT, loadTs } from './_ts-loader.mjs';
import { constLiteral, detailBox, gridFixture, gridMods, lineBox, loadLoadGate } from './_grid-box.mjs';

const DIR = process.env.RESERVATION_FE_DIR || join(APP, 'features', 'main', 'reservation');
const BE = join(ROOT, '..', 'BE', 'Modules', 'App.Modules.PMS', 'Application', 'DTO');
const raw = (...p) => readFileSync(join(...p), 'utf8');
const code = (text) => text.replace(/<!--[\s\S]*?-->/g, '').replace(/\/\*[\s\S]*?\*\//g, '').replace(/^\s*\/\/.*$/gm, '').replace(/\s\/\/.*$/gm, '');
const i18n = (lang) => JSON.parse(raw(DIR, 'i18n', `${lang}.json`)).reservation;
const html = () => code(raw(DIR, 'detail', 'reservation-detail.component.html'));
const ts = () => code(raw(DIR, 'detail', 'reservation-detail.component.ts'));
/** Định dạng giả: tiền = «M(v)» (null ⇒ «—» như money() của màn), dịch = khoá + tham số. */
const fmt = { money: (v) => (v === null || v === undefined ? '—' : `M(${v})`), t: (key, params) => (params ? `${key}${JSON.stringify(params)}` : key) };

let u;
let mods;
let loadGate;
const cleanups = [];
before(async () => {
  const loaded = await loadTs(join(DIR, 'reservation.detail.util.ts'));
  u = loaded.mod;
  cleanups.push(loaded.cleanup);
  mods = await gridMods(cleanups);
  loadGate = await loadLoadGate(cleanups);
});
after(() => cleanups.forEach((c) => c?.()));

// ───────────── (1) HÀNH VI ─────────────

test('B4: khối trái 5 cột (452 px; #114b cột Phòng 132 ⇒ 500 px) · nhóm dính PHẢI theo thứ tự Tổng 130 → Tiền DV 96 → Đã TT 96 → Số dư Folio 112 (434 px); bề rộng bảng = trái + đêm + phải', () => {
  assert.deepEqual(u.GRID_LEFT_COLS.map((c) => c.key), ['sel', 'room', 'status', 'type', 'guests']);
  assert.equal(u.GRID_ROOM_WIDTH, 500, '#114b: cột Phòng 84 → 132');
  assert.deepEqual(u.GRID_END_COLS.map((c) => [c.key, c.width]), [['total', 130], ['service', 96], ['paid', 96], ['folio', 112]]);
  assert.equal(u.GRID_END_COLS[0].width, u.GRID_TOTAL_WIDTH, 'Tổng giữ 130 px (V2-7)');
  assert.equal(u.GRID_END_WIDTH, 434);
  assert.equal(u.gridWidth(3), 500 + 116 + 3 * 110 + 434, '#121: + cột «Nhận / Trả» 116 px');
  assert.equal(u.typeColumnWidth(1480, 3), 116 + (1480 - u.gridWidth(3)), 'ít đêm ⇒ Loại phòng nhận phần dư, nhóm phải sát mép phải');
});

test('B7: số đêm thấy TRỌN giữa hai nhóm dính (dính 4, chưa cuộn) — #121 (cột «Nhận / Trả»): 1920 (khung ~1480) = 3 đêm; 1366 (khung ~926–950) = 0 đêm; ngưỡng 1 đêm 1160 px · 2 đêm 1270 px', () => {
  assert.equal(u.visibleNights(1480), 3, '1920: trước #113 là 7; #113 = 5; #114b = 4; #121 cột «Nhận / Trả» ⇒ 3');
  assert.equal(u.visibleNights(926), 0, '1366 khi dính 4: 0 đêm — #114 chỉ dính «Tổng» ở khung này (reservation-grid-114.test.mjs)');
  assert.equal(u.visibleNights(950), 0);
  assert.equal(u.visibleNights(1159), 0);
  assert.equal(u.visibleNights(1160), 1);
  assert.equal(u.visibleNights(1270), 2);
  assert.equal(u.visibleNights(300), 0, 'không âm');
  // tự cuộn tới hôm nay vẫn đúng ở khung đủ hai đêm (nhóm phải 434 px được tính — todayVisible)
  assert.ok(u.todayVisible(u.todayScrollLeft(15, 30, 1270), 15, 1270));
  assert.ok(!u.todayVisible(u.todayScrollLeft(15, 30, 950), 15, 950), 'khung 1366: hôm nay bị nhóm phải che một phần — đúng như số đêm 0 ở trên');
});

test('B3: «Tiền DV» = số máy chủ (chữ), tooltip «Tiền phòng đã ghi x · Dịch vụ, phụ thu y» với x = tiền phòng đã ghi, y = DV − x; «Đã TT» số dương không tooltip', () => {
  const r = u.roomMoneyColumns({ folioCharges: 650_000, folioPaid: 360_000, folioRoomPosted: 550_000 }, null, fmt);
  assert.deepEqual(r.service, { text: 'M(650000)', cls: '', tip: 'reservation.grid.serviceTip{"room":"M(550000)","other":"M(100000)"}' });
  assert.deepEqual(r.paid, { text: 'M(360000)', cls: '', tip: '' });
  // không có tiền phòng đã ghi ⇒ x = 0, y = toàn bộ DV; DV âm (giảm giá lớn hơn phí) giữ dấu
  assert.equal(u.roomMoneyColumns({ folioCharges: 70_000, folioPaid: 0 }, null, fmt).service.tip, 'reservation.grid.serviceTip{"room":"M(0)","other":"M(70000)"}');
  assert.equal(u.roomMoneyColumns({ folioCharges: -20_000, folioPaid: 0, folioRoomPosted: 0 }, null, fmt).service.text, 'M(-20000)');
});

test('B3: tông — số 0 MỜ (g-text--muted), khác 0 chữ thường; không số (null / thiếu / NaN) ⇒ «—» mờ, không tooltip', () => {
  const zero = u.roomMoneyColumns({ folioCharges: 0, folioPaid: 0, folioRoomPosted: 0 }, null, fmt);
  assert.deepEqual([zero.service.cls, zero.paid.cls], ['g-text--muted', 'g-text--muted']);
  assert.equal(zero.service.text, 'M(0)', 'số 0 vẫn hiện số (không «—»)');
  assert.equal(zero.service.tip, 'reservation.grid.serviceTip{"room":"M(0)","other":"M(0)"}');
  const pos = u.roomMoneyColumns({ folioCharges: 1, folioPaid: -1, folioRoomPosted: 0 }, null, fmt);
  assert.deepEqual([pos.service.cls, pos.paid.cls], ['', ''], 'khác 0 (cả âm) ⇒ chữ thường');
  for (const src of [null, undefined, {}, { folioCharges: null, folioPaid: null }, { folioCharges: Number.NaN, folioPaid: Number.POSITIVE_INFINITY }]) {
    const r = u.roomMoneyColumns(src, null, fmt);
    assert.deepEqual(r.service, { text: '—', cls: 'g-text--muted', tip: '' }, JSON.stringify(src));
    assert.deepEqual(r.paid, { text: '—', cls: 'g-text--muted', tip: '' }, JSON.stringify(src));
  }
});

test('B3: nguồn — dòng lưới giá TRƯỚC, dòng SearchRooms SAU (như «Số dư Folio» #111); 0 của lưới vẫn thắng', () => {
  const room = { folioCharges: 900, folioPaid: 800, folioRoomPosted: 700 };
  assert.equal(u.roomMoneyColumns({ folioCharges: 100, folioPaid: 50, folioRoomPosted: 10 }, room, fmt).service.text, 'M(100)');
  assert.equal(u.roomMoneyColumns({}, room, fmt).service.text, 'M(900)', 'lưới chưa có ⇒ dòng phòng-đơn');
  assert.equal(u.roomMoneyColumns({}, room, fmt).service.tip, 'reservation.grid.serviceTip{"room":"M(700)","other":"M(200)"}');
  assert.equal(u.roomMoneyColumns({ folioCharges: 0, folioPaid: 0 }, room, fmt).paid.text, 'M(0)', '0 là số ⇒ không rơi xuống nguồn sau');
});

test('A1 → #114: ô tìm chung BỎ (lọc trong cột) ⇒ keywordStep không còn; luật 1 ký tự chờ / > 100 báo lỗi / không đổi không gọi lại sống ở gridFindStep (reservation-grid-114.test.mjs)', () => {
  assert.equal(u.keywordStep, undefined, '#114: bỏ keywordStep');
  assert.equal(typeof u.gridFindStep, 'function');
});

// ───────────── (2) CỘT / Ô / TỔNG / NẠP LẠI CỦA LƯỚI — HÀNH VI (mã thật của component qua `_grid-box.mjs`) ─────────────

const TYPE_FIND = { type: 'select', marker: 'typeFind' };
const colsOf = (over = {}) => {
  const x = detailBox(mods, ['private buildGridColumns('], { grid: gridFixture(), systemDate: null, allNights: true, editing: false, gridStickyEnd: 4, nightWidth: 110, typeFind: TYPE_FIND, refreshed: 0, refreshGrid() { x.refreshed++; }, ...over });
  x.buildGridColumns();
  return x;
};
const NIGHTS = ['n:2026-12-01', 'n:2026-12-02', 'n:2026-12-03'];

test('B4 (hành vi): buildGridColumns — sel · room · status · type · guests · times (#121) · các đêm · total · service · paid · folio; đêm NẰM GIỮA hai nhóm; bề rộng / nhãn / tooltip đúng từng cột', () => {
  const x = colsOf();
  assert.deepEqual(x.gridColumns.map((c) => c.key), ['sel', 'room', 'status', 'type', 'guests', 'times', ...NIGHTS, 'total', 'service', 'paid', 'folio'], 'khối trái → «Nhận / Trả» → đêm → nhóm phải (dính)');
  const col = (k) => x.gridColumns.find((c) => c.key === k);
  const { value, ...total } = col('total');
  assert.deepEqual(total, { key: 'total', label: 'reservation.grid.total', type: 'number', decimals: 0, width: `${u.GRID_TOTAL_WIDTH}px`, headerTooltip: 'reservation.grid.totalTip' }, '«Tổng» số, 130 px, có tooltip giải nghĩa');
  assert.equal(value({ total: 321 }), 321, 'ô «Tổng» đọc row.total');
  for (const [i, key, name] of [[1, 'service', 'colService'], [2, 'paid', 'colPaid'], [3, 'folio', 'colFolio']]) {
    assert.deepEqual(col(key), { key, label: `reservation.grid.${name}`, width: `${u.GRID_END_COLS[i].width}px`, align: 'end', headerTooltip: `reservation.grid.${name}Tip` }, `${key}: tiêu đề ngắn + headerTooltip, căn phải, bề rộng GRID_END_COLS[${i}]`);
  }
  assert.equal(x.refreshed, 1, 'dựng cột xong thì dựng lại dòng (refreshGrid) đúng một lần');
});

test('B4 (hành vi): đang Sửa giá ⇒ ẩn cột «Nhận / Trả» (#121c); khung hẹp (dính 1) ⇒ ba cột tiền TRƯỚC, «Tổng» CUỐI (#114)', () => {
  assert.ok(!colsOf({ editing: true }).gridColumns.some((c) => c.key === 'times'), 'đang Sửa giá: nhường chỗ cho các đêm');
  const narrow = colsOf({ gridStickyEnd: 1 }).gridColumns.map((c) => c.key);
  assert.deepEqual(narrow.slice(-4), ['service', 'paid', 'folio', 'total'], 'khung hẹp: Tổng dính mép phải');
  assert.deepEqual(narrow.slice(0, 6), ['sel', 'room', 'status', 'type', 'guests', 'times'], 'khối trái giữ nguyên');
  const today = colsOf({ allNights: false }).gridColumns.map((c) => c.key);
  assert.deepEqual(today.filter((k) => k.startsWith('n:')), ['n:2026-12-02'], 'mặc định (#118): MỘT cột đêm — đêm của NGÀY HỆ THỐNG; «Xem tất cả lược đồ giá» mới hiện mọi đêm');
  assert.equal(today.indexOf('n:2026-12-02'), 6, 'cột đêm đứng ngay sau «Nhận / Trả», trước nhóm tiền');
});

test('B4 · #113 mẫu (nối dây — thuộc tính thẻ bảng của lõi, regex là công cụ đúng): [stickyStart]="5" · [stickyEnd]="gridStickyEnd" · stickyHeader · stickyFooter; ô tiền theo thứ tự total → service → paid → folio', () => {
  const h = html();
  const tag = h.match(/<g-simple-table #rvGrid[^>]*>/)?.[0] ?? '';
  assert.ok(tag, 'không thấy <g-simple-table #rvGrid>');
  assert.equal((tag.match(/\[stickyStart\]="5"/g) ?? []).length, 1, '5 cột dính TRÁI (khối trái)');
  assert.equal((tag.match(/\[stickyEnd\]="gridStickyEnd"/g) ?? []).length, 1, '#114: dính phải theo khung (4 khi rộng, 1 khi hẹp)');
  assert.ok(/\sstickyHeader(?=[\s/>])/.test(tag) && /\sstickyFooter(?=[\s/>])/.test(tag), 'tiêu đề + hàng tổng dính');
  const at = (k) => h.indexOf(`<ng-template gSimpleCell="${k}"`);
  assert.ok(at('total') > 0 && at('total') < at('service') && at('service') < at('paid') && at('paid') < at('folio'), 'ô tiền vẽ theo thứ tự cột');
});

test('B3 · B5 · B6 mẫu (nối dây): ô Tiền DV / Đã TT chỉ đọc (không bấm, không nhánh Sửa giá), tooltip CHỈ ở Tiền DV; hàng đệm không vẽ', () => {
  const h = html();
  const tpl = (k) => h.slice(h.indexOf(`<ng-template gSimpleCell="${k}"`), h.indexOf('</ng-template>', h.indexOf(`<ng-template gSimpleCell="${k}"`)));
  assert.match(tpl('service'), /@if \(!row\.filler\) \{ <span class="g-num" \[ngClass\]="row\.serviceClass" \[matTooltip\]="row\.serviceTip">\{\{ row\.serviceText \}\}<\/span> \}/);
  assert.match(tpl('paid'), /@if \(!row\.filler\) \{ <span class="g-num" \[ngClass\]="row\.paidClass">\{\{ row\.paidText \}\}<\/span> \}/);
  for (const k of ['service', 'paid', 'folio']) assert.ok(!/\(click\)|\(keydown|<button|<a |editing|ct-money|routerLink/.test(tpl(k)), `${k}: chỉ đọc — bấm số không làm gì, Sửa giá không đổi ô`);
  assert.ok(!/matTooltip/.test(tpl('paid')), 'Đã TT không tooltip');
});

test('B3 · B6 (hành vi): refreshGrid — hàng «Tổng theo đêm» CHỈ có «Tổng» + đêm đang vẽ, KHÔNG service / paid / folio (ô trống); hàng đệm cuối bảng; lưới rỗng ⇒ không hàng tổng', () => {
  const FILLER = { filler: true, id: -1 };
  const make = (grid, shownCols) => detailBox(mods, ['refreshGrid('], {
    grid, systemDate: null, rooms: [], knownRooms: new Map(), drafts: new Map(), shownCols, allNights: false, rowViews: [], gridRows: [], gridFooter: undefined, legend: [], headerCache: 'cũ', stayInfo: null,
    rowView: (row) => ({ id: row.reservationRoomId }), buildStayInfo: () => ['stay'],
  }, { FILLER_ROW: FILLER });
  const x = make(gridFixture(), [{ key: 'n:2026-12-02', day: '2026-12-02' }]);
  x.refreshGrid();
  assert.deepEqual(Object.keys(x.gridFooter).sort(), ['n:2026-12-02', 'total'], 'khoá hàng tổng = total + đêm đang vẽ — không khoá của cột tiền (lõi vẽ ô trống)');
  assert.equal(x.gridFooter['n:2026-12-02'], 160, 'tổng đêm 02/12 = 110 (dòng 1) + 50 (dòng thuê giờ)');
  assert.equal(x.gridFooter.total, 380, 'tổng chung của trang = 330 + 50');
  assert.equal(x.gridRows.at(-1), FILLER, 'hàng đệm đứng CUỐI thân bảng');
  assert.deepEqual(x.gridRows.slice(0, -1).map((r) => r.id), [1, 2]);
  assert.equal(x.headerCache, null, 'dựng lại dòng ⇒ bỏ bộ nhớ đệm tiêu đề');
  const both = make(gridFixture(), [{ key: 'n:2026-12-01', day: '2026-12-01' }, { key: 'n:2026-12-02', day: '2026-12-02' }]);
  both.refreshGrid();
  assert.deepEqual(Object.keys(both.gridFooter).sort(), ['n:2026-12-01', 'n:2026-12-02', 'total'], 'chế độ xem nhiều đêm: mỗi đêm một ô tổng');
  const empty = make({ ...gridFixture(), rows: [] }, [{ key: 'n:2026-12-02', day: '2026-12-02' }]);
  empty.refreshGrid();
  assert.equal(empty.gridFooter, null, 'trang không dòng ⇒ không hàng tổng');
  assert.deepEqual(empty.gridRows, [], 'trang không dòng ⇒ không hàng đệm');
});

test('B6 (hành vi): hàng đệm FILLER_ROW (hằng thật của component) — vẽ RỖNG ở mọi ô, không phải dòng phòng', () => {
  const f = constLiteral('FILLER_ROW');
  assert.equal(f.filler, true);
  assert.equal(f.id, -1, 'không trùng id phòng-đơn thật');
  for (const k of ['serviceText', 'serviceClass', 'serviceTip', 'paidText', 'paidClass', 'folioText', 'folioClass', 'label', 'statusText', 'typeName', 'subText', 'guestsText']) assert.equal(f[k], '', `FILLER_ROW.${k} rỗng`);
  assert.deepEqual([f.timeIn.text, f.timeOut.text], ['', ''], 'ô «Nhận / Trả» rỗng');
  assert.deepEqual(f.cells, {}, 'không ô giá');
});

/** `rowView` THẬT (+ timeCell / roomTexts / money) với dịch giả ghi khoá. */
const rowBox = (over = {}) => detailBox(mods, ['private rowView(', 'private timeCell(', 'private roomTexts(', 'money('], {
  drafts: new Map(), editing: false, picked: new Set(), selected: null, roomCodeText: (c) => `#${c}`, statusText: (s) => `ST${s}`, statusTone: () => 'tone', statusIcon: () => 'icon', ...over,
});
const gridRow = (over = {}) => ({ ...gridFixture().rows[0], ...over });

test('B3 (hành vi): rowView — «Tiền DV» / «Đã TT» lấy nguồn dòng LƯỚI trước, dòng phòng-đơn SAU; số 0 / không số mờ; tooltip chỉ Tiền DV; money(null) = «—»', () => {
  const x = rowBox();
  const v = x.rowView(gridRow({ folioCharges: 650_000, folioPaid: 360_000, folioRoomPosted: 550_000 }), null, '2026-12-02');
  assert.deepEqual([v.serviceText, v.serviceClass, v.paidText, v.paidClass], ['M(650000)', '', 'M(360000)', '']);
  assert.equal(v.serviceTip, 'reservation.grid.serviceTip:{"room":"M(550000)","other":"M(100000)"}', 'tooltip = tiền phòng đã ghi + phần dịch vụ');
  const fromRoom = x.rowView(gridRow(), { id: 1, folioCharges: 900, folioPaid: 800, folioRoomPosted: 700, checkInTime: '2026-12-01T14:00:00', checkOutTime: '2026-12-04T12:00:00' }, '2026-12-02');
  assert.deepEqual([fromRoom.serviceText, fromRoom.paidText], ['M(900)', 'M(800)'], 'lưới chưa có ⇒ dòng phòng-đơn');
  const gridWins = x.rowView(gridRow({ folioCharges: 0, folioPaid: 0 }), { id: 1, folioCharges: 900, folioPaid: 800, checkInTime: '2026-12-01T14:00:00', checkOutTime: '2026-12-04T12:00:00' }, '2026-12-02');
  assert.deepEqual([gridWins.serviceText, gridWins.serviceClass, gridWins.paidText], ['M(0)', 'g-text--muted', 'M(0)'], '0 của lưới vẫn thắng, số 0 mờ');
  const mixed = x.rowView(gridRow({ folioCharges: 100, folioPaid: 0 }), null, '2026-12-02');
  assert.deepEqual([mixed.serviceClass, mixed.paidClass], ['', 'g-text--muted'], 'tông TÁCH theo từng ô: Tiền DV có số ⇒ thường, Đã TT = 0 ⇒ mờ (không dùng chung một tông)');
  const none = x.rowView(gridRow(), null, '2026-12-02');
  assert.deepEqual([none.serviceText, none.serviceClass, none.serviceTip, none.paidText, none.paidClass], ['—', 'g-text--muted', '', '—', 'g-text--muted'], 'không số ⇒ «—» mờ, không tooltip');
  assert.equal(x.money(null), '—');
  assert.equal(x.money(undefined), '—');
  assert.equal(x.money(5), 'M(5)');
  assert.equal(x.money(0), 'M(0)', '0 là SỐ ⇒ vẫn hiện số, không «—»');
});

test('B5 (hành vi): onRowClick — chỉ chọn phòng-đơn khi đang xem, dòng thật, lưới không đang nạp lại, và phòng KHÁC phòng đang chọn', () => {
  const make = (over = {}) => {
    const picked = [];
    const x = detailBox(mods, ['onRowClick('], { editing: false, roomsLoading: false, selected: null, knownRooms: new Map([[9, { id: 9, from: 'known' }]]), select: (r) => picked.push(r.id), ...over });
    return { x, picked };
  };
  const row = (over = {}) => ({ id: 5, filler: false, room: { id: 5 }, ...over });
  let m = make(); m.x.onRowClick(row()); assert.deepEqual(m.picked, [5], 'xem: bấm dòng ⇒ chọn');
  m = make({ editing: true }); m.x.onRowClick(row()); assert.deepEqual(m.picked, [], 'đang Sửa giá: bấm dòng không chọn');
  m = make(); m.x.onRowClick(row({ filler: true })); assert.deepEqual(m.picked, [], 'hàng đệm không bấm được');
  m = make({ roomsLoading: true }); m.x.onRowClick(row()); assert.deepEqual(m.picked, [], 'lưới cũ đang chờ thay ⇒ không chọn');
  m = make({ selected: { id: 5 } }); m.x.onRowClick(row()); assert.deepEqual(m.picked, [], 'đã chọn rồi ⇒ không chọn lại');
  m = make(); m.x.onRowClick(row({ id: 9, room: null })); assert.deepEqual(m.picked, [9], 'dòng chưa có phòng-đơn trong trang ⇒ lấy từ phòng-đơn đã biết');
});

test('A1 → #114 → #114b mẫu (nối dây): hàng công cụ chỉ có ô «Tìm tên khách» của LÕI; không nút «Tìm» / ô nổi / ô tự dựng; mã cũ (onSearch / keyword) đã gỡ', () => {
  const h = html();
  const bar = h.slice(h.indexOf('<g-list-toolbar'), h.indexOf('</g-list-toolbar>'));
  assert.match(bar, /\[searchLabel\]="roomToolbar\.search \? 'reservation\.grid\.searchGuest' : undefined"/, '#114b: ô tìm của hàng công cụ = tên khách');
  assert.ok(!/'reservation\.grid\.search'|searchHint"/.test(bar), '#114: không còn ô tìm CHUNG (Phòng / Loại phòng lọc trong cột)');
  assert.ok(!/gPopover|rvSearchPop|searchButtonText|icon="search"/.test(h), 'không nút «Tìm», không ô nổi');
  assert.ok(!/<ct-textbox/.test(bar), 'không ô tự dựng');
  assert.ok(!/findError|g-text--error/.test(bar), 'hàng công cụ không còn chữ lỗi tự vẽ của ô lọc (2026-12-05, UL34 — Validate = CHỈ lõi)');
  const t = ts();
  assert.ok(!/searchButtonText|\bsearch\(\): void|onSearch\(|\bkeywordError\b|\bthis\.keyword\b/.test(t), '#114: bỏ onSearch / keyword / keywordError (dùng khi gọi)');
  assert.ok(!/^ {2}(?:private |readonly )?(?:keyword|keywordError|searchButtonText)\b/m.test(t), '#114: bỏ cả khai báo thành viên keyword / keywordError / searchButtonText');
});

test('D12 (hành vi): gridView — đã có lưới + đang nạp quá 250 ms ⇒ mờ (dim) + dấu chờ nhỏ (mark), KHÔNG khung xương; chưa quá ngưỡng / không nạp ⇒ không đổi gì; lượt ĐẦU chưa có lưới ⇒ khung xương, không mờ', () => {
  const view = (pending, shown, grid) => {
    const v = detailBox(mods, ['get gridView('], { gridGate: { pending, shown }, grid }).gridView;
    return { skeleton: v.skeleton, dim: v.dim, mark: v.mark };
  };
  assert.deepEqual(view(true, true, { rows: [] }), { skeleton: false, dim: true, mark: true }, 'có lưới cũ + chờ lâu ⇒ GIỮ lưới, mờ + dấu chờ (không xoá trắng)');
  assert.deepEqual(view(true, false, { rows: [] }), { skeleton: false, dim: false, mark: false }, 'chờ chưa tới 250 ms ⇒ chưa đổi gì (không nháy)');
  assert.deepEqual(view(false, false, { rows: [] }), { skeleton: false, dim: false, mark: false }, 'không nạp ⇒ bình thường');
  assert.deepEqual(view(true, true, null), { skeleton: true, dim: false, mark: true }, 'lượt ĐẦU chưa có lưới ⇒ khung xương, KHÔNG «mờ lưới cũ»');
  assert.deepEqual(view(false, false, null), { skeleton: false, dim: false, mark: false });
});

test('D12 (hành vi): LoadGate của lưới nối `markForCheck` (đổi do hẹn giờ vẫn vẽ lại) và ngOnDestroy gỡ mọi cổng / đăng ký', async () => {
  const marks = [];
  const gate = lineBox('readonly gridGate', { LoadGate: loadGate }, { cdr: { markForCheck: () => marks.push(1) } }).gridGate;
  gate.start();
  assert.equal(gate.pending, true);
  await new Promise((resolve) => setTimeout(resolve, 330));
  assert.equal(gate.shown, true, 'quá 250 ms ⇒ khung xương / dấu chờ hiện');
  assert.ok(marks.length >= 1, 'đổi do hẹn giờ ⇒ cdr.markForCheck (không có thì lưới đứng yên, không vẽ dấu chờ)');
  gate.dispose();

  const log = [];
  const spy = (name) => ({ dispose: () => log.push(name), unsubscribe: () => log.push(name) });
  const x = detailBox(mods, ['ngOnDestroy('], {
    destroyed: false, subscriptions: [spy('sub')], priceSubs: spy('priceSubs'), loadGate: spy('loadGate'), gridGate: spy('gridGate'), batchModelSub: spy('batchModelSub'),
    unbindGrid: () => log.push('unbindGrid'), guestsGate: spy('guestsGate'), guestsReloadGate: spy('guestsReloadGate'), cancelOpening: () => log.push('cancelOpening'),
  });
  x.ngOnDestroy();
  assert.equal(x.destroyed, true);
  for (const name of ['sub', 'priceSubs', 'loadGate', 'gridGate', 'batchModelSub', 'unbindGrid', 'guestsGate', 'guestsReloadGate', 'cancelOpening']) assert.ok(log.includes(name), `ngOnDestroy phải gỡ ${name}`);
});

/** `loadRooms` THẬT: `loadAll` giả giữ hàm nhận kết quả để test cho phản hồi theo ý. */
function loadBox(over = {}) {
  const calls = { start: 0, stop: 0, applied: [], priced: [], searched: [] };
  const waiting = [];
  const gate = { pending: false, start() { calls.start++; this.pending = true; }, stop() { calls.stop++; this.pending = false; } };
  const x = detailBox(mods, ['private loadRooms(', 'private roomsParams('], {
    subscriptions: [], destroyed: false, hotelChanged: false, roomsFailed: true, roomsLoading: false, gridGate: gate, data: { id: 77 }, roomsPageSize: 25, roomFilter: 'all', appliedFind: mods.NO_GRID_FIND,
    roleContext: { currentDepartment: 1 }, cdr: { markForCheck() { calls.marked = true; } }, applyRoomsPage: (...a) => calls.applied.push(a),
    service: { rooms: (p) => { calls.searched.push(p); return 'rooms$'; }, priceGrid: (p) => { calls.priced.push(p); return 'grid$'; } }, ...over,
  }, { loadAll: () => ({ subscribe: (cb) => { waiting.push(cb); return { unsubscribe() {} }; } }) });
  return { x, calls, answer: (r) => waiting.at(-1)(r) };
}

test('D12 (hành vi): loadRooms — start cổng TRƯỚC khi chờ, stop khi về (cả khi hộp đóng / khách sạn đổi); cùng tham số cho SearchRooms và GetPriceGrid; kết quả chỉ áp khi còn hợp lệ', () => {
  const m = loadBox();
  m.x.loadRooms(1, 2, 'filter');
  assert.equal(m.calls.start, 1, 'bắt đầu nạp ⇒ cổng start (giữ lưới cũ, mờ nhẹ — không xoá trắng)');
  assert.equal(m.calls.stop, 0, 'chưa về thì chưa stop');
  assert.equal(m.x.roomsLoading, true);
  assert.equal(m.x.roomsFailed, false, 'lượt mới xoá cờ lỗi cũ');
  assert.deepEqual(m.calls.searched[0], m.calls.priced[0], 'R-06-01-13: SearchRooms và GetPriceGrid CÙNG tham số');
  assert.deepEqual(m.calls.searched[0], { reservationId: 77, pageIndex: 2, pageSize: 25 }, 'tham số trang (chip Tất cả + chưa lọc cột ⇒ không tham số lọc)');
  m.answer({ rooms: 'R', grid: 'G' });
  assert.equal(m.calls.stop, 1, 'về ⇒ cổng stop');
  assert.deepEqual(m.calls.applied, [[2, 'R', 'G', true]], 'áp ĐÚNG trang + tự cuộn tới hôm nay khi đổi lọc');
  assert.equal(m.calls.marked, true);
  for (const [name, over] of [['khách sạn đổi', { hotelChanged: true }], ['hộp đã đóng', { destroyed: true }]]) {
    const n = loadBox(over);
    n.x.loadRooms(1, 1, 'reload');
    n.answer({ rooms: 'R', grid: 'G' });
    assert.equal(n.calls.stop, 1, `${name}: vẫn tắt cổng (không kẹt mờ)`);
    assert.deepEqual(n.calls.applied, [], `${name}: không áp kết quả`);
  }
  const stale = loadBox({ roleContext: { currentDepartment: 1 } });
  stale.x.loadRooms(1, 1, 'reload');
  stale.x.roleContext.currentDepartment = 2;
  stale.answer({ rooms: 'R', grid: 'G' });
  assert.deepEqual(stale.calls.applied, [], 'đổi khách sạn giữa chừng ⇒ bỏ kết quả của khách sạn cũ');
});

test('D12 mẫu (nối dây — lớp của lõi, regex là công cụ đúng): thẻ bảng mờ theo gridView.dim; dấu chờ nhỏ theo gridView.mark; vùng bảng aria-busy', () => {
  const h = html();
  assert.match(h, /<g-simple-table #rvGrid [^>]*\[class\.is-loading\]="gridView\.dim"/);
  assert.match(h, /@if \(gridView\.mark\) \{ <mat-spinner class="spinner-xs" \[attr\.aria-label\]="'reservation\.grid\.loading' \| translate" \/> \}/);
  assert.match(h, /<div class="g-table-wrap rv-grid" \[attr\.aria-busy\]="roomsLoading \? 'true' : null">/);
});

test('C8: DTO FE ⇔ BE — FolioCharges / FolioPaid / FolioRoomPosted (decimal? — null khi không đọc số dư) ở ReservationRoomDTO và ReservationPriceGridRowDTO', () => {
  const fe = raw(DIR, 'reservation.model.ts') + raw(DIR, 'reservation.detail.model.ts');
  for (const [iface, cs] of [['ReservationRoomDTO', 'ReservationRoomDTO'], ['ReservationPriceGridRowDTO', 'ReservationPriceGridRowDTO']]) {
    const body = fe.match(new RegExp(`interface ${iface} \\{([^}]*)\\}`))?.[1] ?? '';
    const be = raw(BE, `${cs}.cs`);
    for (const f of ['folioCharges', 'folioPaid', 'folioRoomPosted']) {
      assert.match(body, new RegExp(`\\b${f}\\?: number \\| null;`), `${iface}.${f} (FE)`);
      assert.match(be, new RegExp(`public decimal\\? ${f[0].toUpperCase()}${f.slice(1)} \\{ get; set; \\}`), `${cs}.${f} (BE)`);
    }
  }
});

test('i18n vi / en: #114 ô lọc cột (findRoom; #114b searchGuest · searchGuestHint thay findGuest · findTypeAll; bỏ search / searchHint) · loading · colService «Tiền DV» · colPaid «Đã TT» · tooltip tiêu đề · serviceTip {{room}} {{other}}; bỏ searchShort / searchActive / searchGo', () => {
  const vi = i18n('vi');
  const en = i18n('en');
  assert.equal(vi.grid.findRoom, 'Số phòng');
  assert.equal(vi.grid.searchGuest, 'Tìm tên khách');
  assert.equal(vi.grid.colService, 'Tiền DV');
  assert.equal(vi.grid.colPaid, 'Đã TT');
  assert.equal(vi.grid.colFolio, 'Số dư Folio');
  assert.equal(vi.grid.serviceTip, 'Tiền phòng đã ghi {{room}} · Dịch vụ, phụ thu {{other}}');
  for (const [lang, r] of [['vi', vi], ['en', en]]) {
    for (const k of ['findRoom', 'searchGuest', 'searchGuestHint', 'loading', 'colService', 'colServiceTip', 'colPaid', 'colPaidTip', 'colFolio', 'colFolioTip', 'totalTip']) assert.ok(r.grid[k]?.trim(), `${lang}: grid.${k}`);
    assert.ok(r.grid.serviceTip?.includes('{{room}}') && r.grid.serviceTip.includes('{{other}}'), `${lang}: grid.serviceTip`);
    for (const k of ['searchShort', 'searchActive', 'searchGo', 'search', 'searchHint', 'findGuest', 'findTypeAll']) assert.equal(r.grid[k], undefined, `${lang}: bỏ grid.${k}`);
    assert.ok(r.err.keywordLong?.trim(), `${lang}: err.keywordLong`);
  }
});
