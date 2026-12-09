// =============================================================================
// reservation-detail-111.test.mjs — HỘP CHI TIẾT ĐƠN, đợt #111 (dev CHỐT 2026-12-05 — Reservation decisions #111; ui-design-detail.md «v2.14»):
//   (1) HÀNH VI hàm thuần mới của `reservation.detail.util.ts`: dòng phụ «Lập …» ô Trạng thái, dòng phụ CHỈ nhóm đối tác, ô Lưu trú (dòng chính / phụ / tooltip có thứ),
//       ô «Tổng tiền dịch vụ» (= balance + paidNet — cùng số cột danh sách), tông cột «Số dư Folio» của lưới, bề rộng khối dính 6 cột (Loại phòng vẫn nhận phần dư).
//   (2) NỐI DÂY (đọc chuỗi mã nguồn — không TestBed): dải 8 ô RỘNG BẰNG NHAU (subgrid 3 hàng, 2 × 4 khi hẹp, chữ dài «…» + title), ô mới «Tổng tiền dịch vụ»,
//       cột «Số dư Folio» (#113: chuyển sang nhóm dính PHẢI, [stickyStart]=5 [stickyEnd]=4), hàng tổng ô trống, chỉ đọc khi Sửa giá; i18n vi / en.
//   Đột biến trên BẢN SAO: đặt `RESERVATION_FE_DIR` (thư mục module). Chạy: `node --test scripts/tests/reservation-detail-111.test.mjs`.
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import { APP, loadTs } from './_ts-loader.mjs';

const DIR = process.env.RESERVATION_FE_DIR || join(APP, 'features', 'main', 'reservation');
const raw = (...p) => readFileSync(join(...p), 'utf8');
const code = (text) => text.replace(/<!--[\s\S]*?-->/g, '').replace(/\/\*[\s\S]*?\*\//g, '').replace(/^\s*\/\/.*$/gm, '').replace(/\s\/\/.*$/gm, '');
const i18n = (lang) => JSON.parse(raw(DIR, 'i18n', `${lang}.json`)).reservation;
/** Hàm chữ giả: khoá + tham số (so đúng khoá / tham số máy dùng); giờ = HH:mm của chuỗi ISO; thứ = «D<i>». */
const x = {
  t: (key, params) => (params ? `${key}${JSON.stringify(params)}` : key),
  stamp: (v) => (v ? `S(${v})` : null),
  time: (v) => v.slice(11, 16),
  dow: (i) => `D${i}`,
};

let u;
const cleanups = [];
before(async () => {
  const loaded = await loadTs(join(DIR, 'reservation.detail.util.ts'));
  u = loaded.mod;
  cleanups.push(loaded.cleanup);
});
after(() => cleanups.forEach((c) => c?.()));

// ───────────── (1) HÀNH VI ─────────────

test('Ô 1: dòng phụ «Lập dd/MM/yyyy HH:mm» theo CreatedDate (khoá band.created, tham số at = dấu giờ); không có ngày ⇒ rỗng', () => {
  assert.equal(u.createdBandSub('2026-12-04T09:05:00', x), 'reservation.band.created{"at":"S(2026-12-04T09:05:00)"}');
  assert.equal(u.createdBandSub(null, x), '');
  assert.equal(u.createdBandSub('', x), '');
});

test('Ô 2: dòng phụ CHỈ nhóm đối tác (bỏ «nguồn …»); nhóm trùng tên đối tác / trống ⇒ rỗng', () => {
  assert.equal(u.partnerBandSub('Tập đoàn Phạm Văn Trọng', 'Công ty / Doanh nghiệp'), 'Công ty / Doanh nghiệp');
  assert.equal(u.partnerBandSub('Khách lẻ', 'Khách lẻ'), '', 'Khách lẻ / Khách lẻ ⇒ không lặp chữ');
  assert.equal(u.partnerBandSub('Khách lẻ', ' Khách lẻ '), '', 'so sau khi bỏ khoảng trắng');
  assert.equal(u.partnerBandSub('A', null), '');
  assert.equal(u.partnerBandSub(null, '  '), '');
});

test('Ô 4 thuê NGÀY: chính «01/12 → 05/12/2026» (KHÔNG thứ), phụ «4 đêm · 4 phòng · 16 khách», tooltip có thứ + NL / TE / EB', () => {
  const counts = { total: 4, adults: 14, childrens: 2, babies: 0 };
  const s = u.stayBand({ arrival: '2026-12-01T14:00:00', departure: '2026-12-05T12:00:00', rentalType: 0 }, counts, x);
  assert.equal(s.main, '01/12 → 05/12/2026');
  assert.equal(s.sub, 'reservation.band.nights{"n":4} · reservation.band.roomsGuests{"rooms":4,"guests":16}');
  // 01/12/2026 là thứ Ba (getDay 2), 05/12/2026 là thứ Bảy (6)
  assert.equal(s.tip, 'D2 01/12 → D6 05/12/2026 · reservation.band.nights{"n":4} · reservation.band.roomsGuests{"rooms":4,"guests":16} (reservation.band.part.adults{"n":14}, reservation.band.part.childrens{"n":2})');
  assert.ok(!/D\d/.test(s.main + s.sub), 'thứ trong tuần CHỈ ở tooltip');
  const noKids = u.stayBand({ arrival: '2026-12-01T14:00:00', departure: '2026-12-05T12:00:00', rentalType: 0 }, { total: 4, adults: 16, childrens: 0, babies: 0 }, x);
  assert.ok(!/part\./.test(noKids.tip), 'không TE / EB ⇒ không phần NL / TE / EB');
  const noCounts = u.stayBand({ arrival: '2026-12-01T14:00:00', departure: '2026-12-05T12:00:00', rentalType: 0 }, null, x);
  assert.equal(noCounts.sub, 'reservation.band.nights{"n":4}', 'chưa có số đếm ⇒ chỉ số đêm');
  const cross = u.stayBand({ arrival: '2026-12-30T14:00:00', departure: '2027-01-02T12:00:00', rentalType: 0 }, null, x);
  assert.equal(cross.main, '30/12/2026 → 02/01/2027', 'khác năm ⇒ cả hai có năm');
  assert.equal(cross.sub, 'reservation.band.nights{"n":3}');
});

test('Ô 4 thuê GIỜ: chính «05/12 14:00 → 17:00» (khác ngày ⇒ thêm ngày trả), phụ «3 giờ · …»; thiếu ngày ⇒ «—»', () => {
  const same = u.stayBand({ arrival: '2026-12-05T14:00:00', departure: '2026-12-05T17:00:00', rentalType: 1 }, { total: 1, adults: 2, childrens: 0, babies: 0 }, x);
  assert.equal(same.main, '05/12 14:00 → 17:00');
  assert.equal(same.sub, 'reservation.band.hours{"n":3} · reservation.band.roomsGuests{"rooms":1,"guests":2}');
  assert.equal(same.tip, 'D6 05/12/2026 14:00 → 17:00 · reservation.band.hours{"n":3} · reservation.band.roomsGuests{"rooms":1,"guests":2}');
  const over = u.stayBand({ arrival: '2026-12-05T22:00:00', departure: '2026-12-06T02:00:00', rentalType: 1 }, null, x);
  assert.equal(over.main, '05/12 22:00 → 06/12 02:00');
  assert.equal(over.sub, 'reservation.band.hours{"n":4}');
  assert.deepEqual(u.stayBand({ arrival: null, departure: '2026-12-06T02:00:00', rentalType: 0 }, null, x), { main: '—', sub: '', tip: '' });
  assert.deepEqual(u.stayBand({}, null, x), { main: '—', sub: '', tip: '' });
});

test('Ô 6: «Tổng tiền dịch vụ» = balance + paidNet (cùng ServiceAmount của danh sách: Tổng = dịch vụ + đã thu có dấu); dòng phụ tiền phòng đã ghi khi ≠ 0', () => {
  // BK-2026-00004 trên danh sách: dịch vụ 0 · đã thu −2.000.000 · Tổng −2.000.000 ⇒ GetMoneySummary: balance −2.000.000, paidNet 2.000.000
  assert.deepEqual(u.serviceBand({ balance: -2_000_000, paidNet: 2_000_000, roomPosted: 0 }), { total: 0, roomPosted: null });
  assert.deepEqual(u.serviceBand({ balance: 500_000, paidNet: 1_000_000, roomPosted: 1_200_000 }), { total: 1_500_000, roomPosted: 1_200_000 });
  assert.deepEqual(u.serviceBand({ balance: -300_000, paidNet: 0, roomPosted: 0 }), { total: -300_000, roomPosted: null }, 'giảm giá / điều chỉnh âm giữ dấu');
  assert.deepEqual(u.serviceBand({ balance: 0, paidNet: 0, roomPosted: -100_000 }), { total: 0, roomPosted: -100_000 }, 'tiền phòng đã ghi âm (điều chỉnh) vẫn hiện');
  assert.equal(u.serviceBand(null), null);
  assert.equal(u.serviceBand(undefined), null);
});

test('Mục 9: tông cột «Số dư Folio» — phân loại theo balanceTone (cùng bảng điều khiển): > 0 warn · < 0 info · 0 muted · không số ⇒ null', () => {
  assert.equal(u.folioColumnTone(6_550_000), 'warn', 'còn phải thu');
  assert.equal(u.folioColumnTone(-2_000_000), 'info', 'khách dư');
  assert.equal(u.folioColumnTone(0), 'muted');
  for (const v of [null, undefined, Number.NaN, Number.POSITIVE_INFINITY]) assert.equal(u.folioColumnTone(v), null, String(v));
  for (const v of [1, -1, 0]) assert.equal(u.folioColumnTone(v), { error: 'warn', warn: 'info', success: 'muted' }[u.balanceTone(v)], 'cùng phân loại balanceTone');
});

test('Mục 9 → #113: «Số dư Folio» RỜI khối trái sang nhóm dính PHẢI (Tổng → Tiền DV → Đã TT → Số dư Folio 112 px); khối trái 5 cột; Loại phòng vẫn nhận phần dư; nhiều đêm ⇒ tối thiểu', () => {
  assert.deepEqual(u.GRID_LEFT_COLS.map((c) => c.key), ['sel', 'room', 'status', 'type', 'guests']);
  assert.equal(u.GRID_ROOM_WIDTH, 500, '#114b: cột Phòng 132 (ô lọc cột đọc được) ⇒ khối trái 500');
  assert.deepEqual(u.GRID_END_COLS.map((c) => c.key), ['total', 'service', 'paid', 'folio']);
  assert.equal(u.GRID_END_COLS[3].width, 112, 'Số dư Folio giữ 112 px');
  assert.equal(u.gridWidth(4), 500 + u.GRID_TIMES_WIDTH + 4 * 110 + u.GRID_END_WIDTH, '#121: + cột «Nhận / Trả» 116 px (không thuộc khối dính)');
  // khung lưới ở 1920 (bảng điều khiển 340 px bên phải) ≈ 1480 px. #121: cột «Nhận / Trả» ăn 116 px ⇒ 3 đêm còn dư cho Loại phòng; 4 đêm rộng hơn khung 10 px (cuộn ngang)
  assert.equal(u.typeColumnWidth(1480, 3), 1480 - (u.gridWidth(3) - 116));
  assert.equal(u.gridWidth(3) - 116 + u.typeColumnWidth(1480, 3), 1480, 'Số dư Folio sát mép phải');
  assert.deepEqual([u.typeColumnWidth(1480, 4), u.gridWidth(4)], [116, 1490]);
  assert.equal(u.typeColumnWidth(1480, 30), 116, 'nhiều đêm ⇒ tối thiểu 116, cuộn ngang');
});

// ───────────── (2) NỐI DÂY ─────────────

const rawHtml = () => raw(DIR, 'detail', 'reservation-detail.component.html');
const tsRaw = () => raw(DIR, 'detail', 'reservation-detail.component.ts');
const bandOf = (html) => html.slice(html.indexOf('summary-band'), html.indexOf('} @else if (loadState'));
const cssOf = (ts) => (ts.match(/styles: \[`([\s\S]*?)`\]/) ?? [])[1] ?? '';

test('Dải 8 ô theo thứ tự chốt; ô Trạng thái «Lập …» + đếm vào tooltip pill; Đối tác CHỈ nhóm; Lưu trú chính / phụ / tooltip; ô MỚI Tổng tiền dịch vụ có STAT-NA', () => {
  const band = bandOf(code(rawHtml()));
  assert.deepEqual([...band.matchAll(/data-band="(\w+)"/g)].map((m) => m[1]), ['status', 'partner', 'orderer', 'stay', 'planned', 'service', 'paid', 'balance']);
  assert.match(band, /<span class="g-status" \[ngClass\]="statusTone\(reservation\.status\)" \[attr\.title\]="statusCountText \|\| null">/, 'câu đếm phòng-đơn ở tooltip pill');
  assert.match(band, /@if \(createdSub\) \{ <span class="rv-band__sub" \[attr\.title\]="createdSub">\{\{ createdSub \}\}<\/span> \}/);
  assert.ok(!/statusCountText; as sc/.test(band), 'dòng phụ ô Trạng thái không còn là câu đếm');
  assert.match(band, /@if \(partnerSub\) \{ <span class="rv-band__sub" \[attr\.title\]="partnerSub">\{\{ partnerSub \}\}<\/span> \}/);
  assert.match(band, /@let stay = stayCell;/);
  assert.match(band, /<span class="rv-band__value" \[attr\.title\]="stay\.tip \|\| null">\{\{ stay\.main \}\}<\/span>/);
  assert.match(band, /@if \(stay\.sub\) \{ <span class="rv-band__sub" \[attr\.title\]="stay\.tip \|\| stay\.sub">\{\{ stay\.sub \}\}<\/span> \}/);
  const service = band.slice(band.indexOf('data-band="service"'), band.indexOf('data-band="paid"'));
  assert.match(service, /data-money \[attr\.aria-busy\]="moneyLoading \? 'true' : null"/);
  assert.match(service, /'reservation\.band\.service' \| translate/);
  assert.match(service, /@if \(service\.text === null\) \{\s*<span class="rv-band__value g-num">—<\/span>\s*\} @else \{\s*<span class="rv-band__value g-num">\{\{ service\.text \}\}<\/span>\s*\}/);
  assert.match(service, /@if \(service\.sub\) \{ <span class="rv-band__sub" \[attr\.title\]="service\.sub">/);
  const rawService = rawHtml().slice(rawHtml().indexOf('data-band="service"'), rawHtml().indexOf('data-band="paid"'));
  assert.match(rawService, /<!-- STAT-NA/, 'ô tiền mới lỗi «—» có chú thích STAT-NA');
  // mọi dòng phụ có title (chữ dài cắt «…» vẫn đọc được)
  for (const m of band.matchAll(/<span class="rv-band__sub[^"]*"([^>]*)>/g)) assert.match(m[1], /\[attr\.title\]=/, `dòng phụ có title: ${m[0]}`);
});

test('Nối dây getter: createdBandSub (dd/MM/yyyy HH:mm) · partnerBandSub · stayBand · serviceBand + signedMoneyText; bỏ «nguồn …» ở mã và i18n', () => {
  const ts = code(tsRaw());
  assert.match(ts, /stamp: \(value\) => \(value \? formatDateTime\(value, 'dd\/MM\/yyyy HH:mm'\) \|\| null : null\)/);
  assert.match(ts, /get createdSub\(\): string \{ return this\.reservation \? createdBandSub\(this\.reservation\.createdDate, this\.bandText\) : ''; \}/);
  assert.match(ts, /get partnerSub\(\): string \{ return this\.reservation \? partnerBandSub\(this\.reservation\.partnerName, this\.reservation\.partnerGroupName\) : ''; \}/);
  assert.match(ts, /if \(this\.moneyFailed\) return \{ text: null, sub: '' \};\s*const s = serviceBand\(this\.moneySummary\);/);
  assert.match(ts, /text: signedMoneyText\(s\?\.total \?\? 0\)/);
  assert.match(ts, /this\.translate\.instant\('reservation\.band\.serviceSub', \{ v: signedMoneyText\(s\.roomPosted\) \}\)/);
  assert.ok(!/reservation\.band\.source|bookingStatusName \}\)/.test(ts), 'ô Đối tác không còn «nguồn …»');
  assert.ok(!/get guestText|dayLabel\(/.test(ts), 'bỏ getter cũ của ô Lưu trú');
});

test('CSS dải: 8 × 1fr bằng nhau, subgrid 3 hàng thẳng nhau, chữ «…» (block, không flex), 2 × 4 khi < 1600 px (chọn theo data-band); không ::ng-deep / !important mới', () => {
  const css = cssOf(tsRaw());
  for (const rule of [
    '.rv-band { display: grid; grid-template-columns: repeat(8, minmax(0, 1fr)); grid-auto-rows: auto; column-gap: 0; row-gap: 2px; }',
    '.rv-band__cell { display: grid; grid-row: span 3; grid-template-rows: subgrid; align-items: center; min-width: 0; padding: 0 var(--g-space-4); }',
    '.rv-band__cell + .rv-band__cell { border-inline-start: 1px solid var(--g-color-outline-variant); }',
    '.rv-band__sub { display: block; font-size: var(--g-text-xs); color: var(--g-color-on-surface-muted); white-space: nowrap; overflow: hidden; text-overflow: ellipsis; }',
    '@media (max-width: 1599px) {',
    '.rv-band { grid-template-columns: repeat(4, minmax(0, 1fr)); }',
    '.rv-band__cell + .rv-band__cell[data-band="planned"] { padding-inline-start: 0; border-inline-start: 0; }',
    '.rv-band__cell[data-money] { margin-block-start: var(--g-space-2); }',
  ]) assert.ok(css.includes(rule), `style có ${rule}`);
  assert.match(css, /\.rv-band__value \{ display: block;[^}]*white-space: nowrap; overflow: hidden; text-overflow: ellipsis; \}/);
  assert.ok(!/minmax\(0, 0\.8fr\)|minmax\(0, 1\.5fr\)/.test(css), 'hết tỉ lệ ô khác nhau');
  assert.ok(!/\.rv-band__sub \{ display: flex/.test(css), 'dòng phụ không flex (ellipsis không chạy trên flex)');
  assert.equal((code(css).match(/::ng-deep/g) ?? []).length, 3, 'không ::ng-deep mới (giữ 3 dòng cũ của g-tabs)');
  assert.ok(!/!important|nth-child/.test(code(css)));
});

test('Mục 9 → #113 lưới: cột «folio» CUỐI nhóm dính phải (sau total · service · paid), [stickyStart]=5 [stickyEnd]=4; ô chỉ đọc (không nhánh Sửa giá, không click); hàng tổng ô trống; cùng nguồn bảng điều khiển', () => {
  const ts = code(tsRaw());
  const html = code(rawHtml());
  assert.match(ts, /\{ key: 'paid', [^\n]*\n\s*\{ key: 'folio', label: 'reservation\.grid\.colFolio', width: `\$\{GRID_END_COLS\[3\]\.width\}px`, align: 'end', headerTooltip: 'reservation\.grid\.colFolioTip' \},/);
  assert.match(html, /\[stickyStart\]="5" \[stickyEnd\]="gridStickyEnd"/, '#114: dính phải theo khung');
  const tpl = html.slice(html.indexOf('<ng-template gSimpleCell="folio"'), html.indexOf('</ng-template>', html.indexOf('<ng-template gSimpleCell="folio"')));
  assert.match(tpl, /@if \(!row\.filler\) \{ <span class="g-num" \[ngClass\]="row\.folioClass">\{\{ row\.folioText \}\}<\/span> \}/);
  assert.ok(!/\(click\)|editing|ct-money|matTooltip/.test(tpl), 'chỉ đọc: không bấm, không ô nhập khi Sửa giá');
  assert.ok(html.indexOf('gSimpleCell="total"') < html.indexOf('gSimpleCell="service"') && html.indexOf('gSimpleCell="service"') < html.indexOf('gSimpleCell="paid"') && html.indexOf('gSimpleCell="paid"') < html.indexOf('gSimpleCell="folio"'), '#113: mẫu ô theo thứ tự nhóm dính phải');
  assert.match(ts, /const folio = row\.folioBalance \?\? room\?\.folioBalance \?\? null;\s*const folioTone = folioColumnTone\(folio\);/);
  assert.match(ts, /const balance = view\?\.grid\.folioBalance \?\? r\.folioBalance \?\? null;/, 'bảng điều khiển: cùng thứ tự nguồn (lưới trước, phòng-đơn sau)');
  assert.match(ts, /folioText: this\.money\(folio\), folioClass: folioTone \? `g-text--\$\{folioTone\}` : 'g-text--muted',/);
  assert.match(ts, /const footer: Record<string, number \| null> = \{ total: foot\.total \};\s*for \(const n of this\.shownCols\) footer\[n\.key\] = foot\.byDay\[n\.day\] \?\? 0;/, 'hàng «Tổng theo đêm» không có khoá folio ⇒ ô trống (lõi)');
  assert.ok(!/footer\['folio'\]|footer\.folio/.test(ts));
  assert.match(ts, /typeName: '', subText: '', roomTip: '', noGuest: false, guestsText: '', folioText: '', folioClass: '',/, 'hàng đệm vẽ rỗng');
  // W1 (#109) vẫn đúng: bỏ đo đặt lại typePx; khối dính khi cuộn tới hôm nay tính theo GRID_ROOM_WIDTH (#113: không còn cột Folio)
  assert.match(ts, /this\.typePx = GRID_LEFT_COLS\[3\]\.width;/);
  assert.match(ts, /const block = GRID_ROOM_WIDTH - GRID_LEFT_COLS\[3\]\.width \+ this\.typePx;/);
});

test('i18n vi / en: band.created ({{at}}) · band.service · band.serviceSub ({{v}}) · grid.colFolio; bỏ band.source', () => {
  const vi = i18n('vi');
  const en = i18n('en');
  assert.equal(vi.band.created, 'Lập {{at}}');
  assert.equal(vi.band.service, 'Tổng tiền dịch vụ');
  assert.equal(vi.band.serviceSub, 'gồm tiền phòng đã ghi {{v}}');
  assert.equal(vi.grid.colFolio, 'Số dư Folio');
  for (const [lang, r] of [['vi', vi], ['en', en]]) {
    assert.ok(r.band.created?.includes('{{at}}'), `${lang}: band.created`);
    assert.ok(r.band.service?.trim(), `${lang}: band.service`);
    assert.ok(r.band.serviceSub?.includes('{{v}}'), `${lang}: band.serviceSub`);
    assert.ok(r.grid.colFolio?.trim(), `${lang}: grid.colFolio`);
    assert.equal(r.band.source, undefined, `${lang}: bỏ band.source`);
    for (const k of ['checkin', 'booked', 'checkout', 'cancel']) assert.ok(r.band.statusCount[k]?.includes('{{n}}'), `${lang}: giữ band.statusCount.${k} (tooltip pill)`);
  }
});
