// =============================================================================
// reservation-grid-113.test.mjs — LƯỚI «Phòng & giá» của hộp chi tiết đơn, đợt #113 (dev CHỐT 2026-12-05 — Reservation decisions #113; ui-design-detail.md «v2.15»):
//   (1) HÀNH VI hàm thuần của `reservation.detail.util.ts`: nhóm dính PHẢI Tổng → Tiền DV → Đã TT → Số dư Folio (GRID_END_COLS), khối trái 5 cột, số đêm thấy được
//       (visibleNights — 1366 / 1920), ô «Tiền DV» / «Đã TT» (roomMoneyColumns: chữ, tông, số 0 mờ, không số ⇒ «—», tooltip x / y), một lần chốt ô tìm (keywordStep:
//       1 ký tự chờ — không gọi API, > 100 ký tự báo lỗi, không đổi ⇒ không gọi lại).
//   (2) NỐI DÂY (đọc chuỗi mã nguồn — không TestBed): thứ tự cột + [stickyStart]=5 [stickyEnd]=4, tiêu đề ngắn + headerTooltip, hàng «Tổng theo đêm» ô tiền TRỐNG,
//       ô tiền chỉ đọc (không bấm, không nhánh Sửa giá), ô tìm của lõi luôn hiện (không nút / ô nổi), onSearch chỉ gọi API khi `search`, nạp lại mượt (LoadGate + is-loading),
//       DTO FE ⇔ BE (FolioCharges / FolioPaid / FolioRoomPosted), i18n vi / en.
//   Đột biến trên BẢN SAO: đặt `RESERVATION_FE_DIR` (thư mục module bản sao; giữ `../../shared` cạnh nó). Chạy: `node --test scripts/tests/reservation-grid-113.test.mjs`.
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import { APP, ROOT, loadTs } from './_ts-loader.mjs';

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
const cleanups = [];
before(async () => {
  const loaded = await loadTs(join(DIR, 'reservation.detail.util.ts'));
  u = loaded.mod;
  cleanups.push(loaded.cleanup);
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

// ───────────── (2) NỐI DÂY ─────────────

test('B4: cột theo thứ tự sel · room · status · type · guests · times (#121) · đêm · total · service · paid · folio; [stickyStart]="5" [stickyEnd]="4"; tiêu đề ngắn + headerTooltip', () => {
  const t = ts();
  const cols = t.slice(t.indexOf('this.gridColumns = arrangeGridEnd(['), t.indexOf('], this.gridStickyEnd);', t.indexOf('this.gridColumns = arrangeGridEnd([')));   // #114: literal giữ thứ tự khung RỘNG, arrangeGridEnd đảo khi hẹp
  assert.deepEqual([...cols.matchAll(/\{ key: '(\w+)'/g)].map((m) => m[1]), ['sel', 'room', 'status', 'type', 'guests', 'times', 'total', 'service', 'paid', 'folio']);
  assert.ok(cols.indexOf('...this.shownCols.map') > cols.indexOf("key: 'times'") && cols.indexOf('...this.shownCols.map') < cols.indexOf("key: 'total'"), 'đêm nằm giữa hai nhóm');
  assert.match(cols, /\{ key: 'total', label: 'reservation\.grid\.total', type: 'number', decimals: 0, width: `\$\{GRID_TOTAL_WIDTH\}px`, headerTooltip: 'reservation\.grid\.totalTip', value: \(row\) => row\.total \}/);
  assert.match(cols, /\{ key: 'service', label: 'reservation\.grid\.colService', width: `\$\{GRID_END_COLS\[1\]\.width\}px`, align: 'end', headerTooltip: 'reservation\.grid\.colServiceTip' \}/);
  assert.match(cols, /\{ key: 'paid', label: 'reservation\.grid\.colPaid', width: `\$\{GRID_END_COLS\[2\]\.width\}px`, align: 'end', headerTooltip: 'reservation\.grid\.colPaidTip' \}/);
  assert.match(cols, /\{ key: 'folio', label: 'reservation\.grid\.colFolio', width: `\$\{GRID_END_COLS\[3\]\.width\}px`, align: 'end', headerTooltip: 'reservation\.grid\.colFolioTip' \}/);
  const h = html();
  assert.match(h, /<g-simple-table #rvGrid [^>]*\[stickyStart\]="5" \[stickyEnd\]="gridStickyEnd" stickyHeader stickyFooter/, '#114: 4 khi khung rộng, 1 («Tổng») khi hẹp');
  assert.ok(h.indexOf('gSimpleCell="total"') < h.indexOf('gSimpleCell="service"') && h.indexOf('gSimpleCell="service"') < h.indexOf('gSimpleCell="paid"') && h.indexOf('gSimpleCell="paid"') < h.indexOf('gSimpleCell="folio"'));
});

test('B3 · B5 · B6: ô Tiền DV / Đã TT chỉ đọc (không bấm, không nhánh Sửa giá), tooltip CHỈ ở Tiền DV; hàng «Tổng theo đêm» ô tiền TRỐNG; hàng đệm vẽ rỗng', () => {
  const h = html();
  const tpl = (k) => h.slice(h.indexOf(`<ng-template gSimpleCell="${k}"`), h.indexOf('</ng-template>', h.indexOf(`<ng-template gSimpleCell="${k}"`)));
  assert.match(tpl('service'), /@if \(!row\.filler\) \{ <span class="g-num" \[ngClass\]="row\.serviceClass" \[matTooltip\]="row\.serviceTip">\{\{ row\.serviceText \}\}<\/span> \}/);
  assert.match(tpl('paid'), /@if \(!row\.filler\) \{ <span class="g-num" \[ngClass\]="row\.paidClass">\{\{ row\.paidText \}\}<\/span> \}/);
  for (const k of ['service', 'paid', 'folio']) assert.ok(!/\(click\)|\(keydown|<button|<a |editing|ct-money|routerLink/.test(tpl(k)), `${k}: chỉ đọc — bấm số không làm gì, Sửa giá không đổi ô`);
  assert.ok(!/matTooltip/.test(tpl('paid')), 'Đã TT không tooltip');
  const t = ts();
  assert.match(t, /const footer: Record<string, number \| null> = \{ total: foot\.total \};\s*for \(const n of this\.shownCols\) footer\[n\.key\] = foot\.byDay\[n\.day\] \?\? 0;/, 'hàng tổng không có khoá service / paid / folio ⇒ ô trống (lõi)');
  assert.ok(!/footer\[\s*'(service|paid|folio)'\s*\]|footer\.(service|paid|folio)/.test(t));
  assert.match(t, /serviceText: '', serviceClass: '', serviceTip: '', paidText: '', paidClass: '',/, 'hàng đệm (FILLER_ROW) rỗng');
  assert.match(t, /const money = roomMoneyColumns\(row, room, \{ money: \(v\) => this\.money\(v\), t: \(key, params\) => this\.translate\.instant\(key, params\) \}\);/, 'MỘT hàm thuần, nguồn lưới trước / phòng-đơn sau');
  assert.match(t, /serviceText: money\.service\.text, serviceClass: money\.service\.cls, serviceTip: money\.service\.tip, paidText: money\.paid\.text, paidClass: money\.paid\.cls,/);
  assert.match(t, /money\(value: number \| null \| undefined\): string \{ return value === null \|\| value === undefined \? '—' :/, 'null ⇒ «—»');
  assert.match(t, /onRowClick\(row: PriceRowView\): void \{\s*if \(this\.editing \|\| row\.filler \|\| this\.roomsLoading\) return;/, 'Sửa giá: bấm dòng không làm gì');
});

test('A1 → #114 → #114b: hàng công cụ chỉ có ô «Tìm tên khách» của LÕI (không ô tìm chung); không nút «Tìm» / ô nổi / ô tự dựng; không onSearch / keyword', () => {
  const h = html();
  const bar = h.slice(h.indexOf('<g-list-toolbar'), h.indexOf('</g-list-toolbar>'));
  assert.match(bar, /\[searchLabel\]="roomToolbar\.search \? 'reservation\.grid\.searchGuest' : undefined"/, '#114b: ô tìm của hàng công cụ = tên khách');
  assert.ok(!/'reservation\.grid\.search'|searchHint"/.test(bar), '#114: không còn ô tìm CHUNG (Phòng / Loại phòng lọc trong cột)');
  assert.ok(!/gPopover|rvSearchPop|searchButtonText|icon="search"/.test(h), 'không nút «Tìm», không ô nổi');
  assert.ok(!/<ct-textbox/.test(bar), 'không ô tự dựng');
  const t = ts();
  assert.ok(!/searchButtonText|\bsearch\(\): void|onSearch\(|\bkeywordError\b|\bthis\.keyword\b/.test(t), '#114: bỏ onSearch / keyword / keywordError');
  // 2026-12-05 (UL34 — Validate = CHỈ lõi): chữ ở ô lọc / hàng công cụ không phải lỗi form ⇒ BỎ câu «quá 100 ký tự» (ô lọc quá dài ⇒ không lọc, giữ bộ lọc đang áp)
  assert.ok(!/findError|g-text--error/.test(bar), 'hàng công cụ không còn chữ lỗi tự vẽ của ô lọc');
});

test('D12: nạp lại lưới MƯỢT — LoadGate riêng của lưới, giữ lưới cũ (mờ is-loading của lõi + dấu chờ nhỏ khi quá 250 ms), không xoá trắng', () => {
  const t = ts();
  assert.match(t, /readonly gridGate = new LoadGate\(\(\) => this\.cdr\.markForCheck\(\)\);/);
  assert.match(t, /get gridView\(\): ReloadView \{ return reloadView\(this\.gridGate\.pending, this\.gridGate\.shown, !!this\.grid\); \}/);
  assert.match(t, /this\.gridGate\.dispose\(\);/);
  const load = t.slice(t.indexOf('private loadRooms('), t.indexOf('get gridView()'));
  assert.ok(load.indexOf('this.gridGate.start();') >= 0 && load.indexOf('this.gridGate.stop();') > load.indexOf('this.gridGate.start();'), 'loadRooms: start ⇒ stop');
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
