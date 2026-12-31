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
import { readFileSync } from './_component-source.mjs';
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

test('Ô 6: «Tổng tiền dịch vụ» = balance + paidNet (cùng ServiceAmount của danh sách: Tổng = dịch vụ + đã thu có dấu), GỒM tiền phòng — không tách (dev 2026-12-11)', () => {
  // BK-2026-00004 trên danh sách: dịch vụ 0 · đã thu −2.000.000 · Tổng −2.000.000 ⇒ GetMoneySummary: balance −2.000.000, paidNet 2.000.000
  assert.equal(u.serviceTotal({ balance: -2_000_000, paidNet: 2_000_000 }), 0);
  assert.equal(u.serviceTotal({ balance: 500_000, paidNet: 1_000_000, roomPosted: 1_200_000 }), 1_500_000, 'tiền phòng nằm TRONG tổng, không trừ ra');
  assert.equal(u.serviceTotal({ balance: -300_000, paidNet: 0 }), -300_000, 'giảm giá / điều chỉnh âm giữ dấu');
  assert.equal(u.serviceTotal(null), null);
  assert.equal(u.serviceTotal(undefined), null);
});

test('Mục 9: tông cột «Số dư Folio» — CÙNG quy ước số dư (A-237): > 0 error · < 0 warn · 0 success · chưa phát sinh muted · không số ⇒ null', () => {
  assert.equal(u.folioColumnTone(6_550_000), 'error', 'còn phải thu');
  assert.equal(u.folioColumnTone(-2_000_000), 'warn', 'khách dư');
  assert.equal(u.folioColumnTone(0), 'success');
  assert.equal(u.folioColumnTone(0, true), 'muted', 'chưa phát sinh');
  assert.equal(u.folioColumnTone(5, true), 'error');
  for (const v of [null, undefined, Number.NaN, Number.POSITIVE_INFINITY]) assert.equal(u.folioColumnTone(v), null, String(v));
  for (const v of [1, -1, 0]) assert.equal(u.folioColumnTone(v), u.balanceTone(v), 'cùng phân loại balanceTone');
});

test('Mục 9 → #113: «Số dư Folio» RỜI khối trái sang nhóm dính PHẢI (Tiền DV → Tiền thanh toán → Số dư Folio 112 px, #145); khối trái 5 cột; Loại phòng vẫn nhận phần dư; nhiều đêm ⇒ tối thiểu', () => {
  assert.deepEqual(u.GRID_LEFT_COLS.map((c) => c.key), ['sel', 'room', 'status', 'type', 'guests']);
  assert.equal(u.GRID_ROOM_WIDTH, 500, '#114b: cột Phòng 132 (ô lọc cột đọc được) ⇒ khối trái 500');
  assert.deepEqual(u.GRID_END_COLS.map((c) => c.key), ['service', 'paid', 'folio']);
  assert.equal(u.GRID_END_COLS[2].width, 112, 'Số dư Folio giữ 112 px');
  assert.equal(u.gridWidth(4), 500 + u.GRID_TIMES_WIDTH + 4 * 110 + u.GRID_END_WIDTH, '#121: + cột «Nhận / Trả» 116 px (không thuộc khối dính)');
  // khung lưới ở 1920 (bảng điều khiển 340 px bên phải) ≈ 1480 px. #121: cột «Nhận / Trả» ăn 116 px; #145: bỏ cột «Tổng» ⇒ 3 hay 4 đêm đều còn dư cho Loại phòng
  assert.equal(u.typeColumnWidth(1480, 3), 1480 - (u.gridWidth(3) - 116));
  assert.equal(u.gridWidth(3) - 116 + u.typeColumnWidth(1480, 3), 1480, 'Số dư Folio sát mép phải');
  assert.deepEqual([u.typeColumnWidth(1480, 4), u.gridWidth(4)], [196, 1400]);
  assert.equal(u.typeColumnWidth(1480, 30), 116, 'nhiều đêm ⇒ tối thiểu 116, cuộn ngang');
});

// ───────────── (2) NỐI DÂY ─────────────

const rawHtml = () => raw(DIR, 'detail', 'reservation-detail.component.html');
const tsRaw = () => raw(DIR, 'detail', 'reservation-detail.component.ts');
const bandOf = (html) => html.slice(html.indexOf('summary-band'), html.indexOf('} @else if (loadState'));
const cssOf = (ts) => (ts.match(/styles: \[`([\s\S]*?)`\]/) ?? [])[1] ?? '';

test('Dải đầu BA khối (v3.12): trạng thái đếm phòng ở tooltip pill; «Người đặt · Lập …»; đối tác + nhóm; Lưu trú chính / thứ / phụ; ô Tổng tiền dịch vụ có STAT-NA', () => {
  const band = bandOf(code(rawHtml()));
  assert.deepEqual([...band.matchAll(/data-band="(\w+)"/g)].map((m) => m[1]), ['orderer', 'status', 'partner', 'stay', 'service', 'paid', 'balance']);
  assert.match(band, /<span class="g-status g-status--sm" data-band="status" \[ngClass\]="statusTone\(reservation\.status\)" \[attr\.title\]="statusCountText \|\| null">/, 'câu đếm phòng-đơn ở tooltip pill');
  assert.match(band, /<span class="rv-band__sub" \[attr\.title\]="createdSub \|\| null">\{\{ 'reservation\.band\.orderer' \| translate \}\}@if \(createdSub\) \{ · \{\{ createdSub \}\} \}<\/span>/);
  assert.ok(!/statusCountText; as sc/.test(band), 'dòng phụ ô Trạng thái không còn là câu đếm');
  assert.match(band, /data-band="partner" \[attr\.title\]="partnerSub \? reservation\.partnerName \+ ' · ' \+ partnerSub : reservation\.partnerName"/, 'tooltip đủ tên + nhóm (chữ dài cắt «…» vẫn đọc được)');
  assert.match(band, /<span class="rv-band__clip">\{\{ reservation\.partnerName \|\| '—' \}\}@if \(partnerSub\) \{ · \{\{ partnerSub \}\} \}<\/span>/);
  assert.match(band, /@if \(stayDow\) \{ <span class="rv-band__line">\{\{ stayDow \}\}<\/span> \}/);
  assert.match(band, /@let stay = stayCell;/);
  assert.match(band, /<span class="rv-band__value" \[attr\.title\]="stay\.tip \|\| null">\{\{ stay\.main \}\}<\/span>/);
  assert.match(band, /@if \(stay\.sub\) \{ <span class="rv-band__sub" \[attr\.title\]="stay\.tip \|\| stay\.sub">\{\{ stay\.sub \}\}<\/span> \}/);
  const service = band.slice(band.indexOf('data-band="service"'), band.indexOf('data-band="paid"'));
  assert.match(service, /data-money \[attr\.aria-busy\]="moneyLoading \? 'true' : null"/);
  assert.match(service, /'reservation\.band\.service' \| translate/);
  assert.match(service, /@if \(service === null\) \{\s*<span class="rv-band__value g-num">—<\/span>\s*\} @else \{\s*<span class="rv-band__value g-num">\{\{ service \}\}<\/span>\s*\}/);
  assert.ok(!/rv-band__sub/.test(service), 'ô tổng dịch vụ không dòng phụ «gồm tiền phòng»');
  const rawService = rawHtml().slice(rawHtml().indexOf('data-band="service"'), rawHtml().indexOf('data-band="paid"'));
  assert.match(rawService, /<!-- STAT-NA/, 'ô tiền mới lỗi «—» có chú thích STAT-NA');
  // mọi dòng phụ có title (chữ dài cắt «…» vẫn đọc được)
  for (const m of band.matchAll(/<span class="rv-band__sub[^"]*"([^>]*)>/g)) assert.match(m[1], /\[attr\.title\]=/, `dòng phụ có title: ${m[0]}`);
});

test('Nối dây getter: createdBandSub (dd/MM/yyyy HH:mm) · partnerBandSub · stayBand · serviceTotal + signedMoneyText; bỏ «nguồn …» ở mã và i18n', () => {
  const ts = code(tsRaw());
  assert.match(ts, /stamp: \(value\) => \(value \? formatDateTime\(value, 'dd\/MM\/yyyy HH:mm'\) \|\| null : null\)/);
  assert.match(ts, /get createdSub\(\): string \{ return this\.reservation \? createdBandSub\(this\.reservation\.createdDate, this\.bandText\) : ''; \}/);
  assert.match(ts, /get partnerSub\(\): string \{ return this\.reservation \? partnerBandSub\(this\.reservation\.partnerName, this\.reservation\.partnerGroupName\) : ''; \}/);
  assert.match(ts, /if \(this\.moneyFailed\) return null;\s*return signedMoneyText\(serviceTotal\(this\.moneySummary\) \?\? 0\);/);
  assert.ok(!/band\.serviceSub|band\.plannedSub/.test(ts), 'không dòng phụ tách tiền phòng');
  assert.ok(!/reservation\.band\.source|bookingStatusName \}\)/.test(ts), 'ô Đối tác không còn «nguồn …»');
  assert.ok(!/get guestText|dayLabel\(/.test(ts), 'bỏ getter cũ của ô Lưu trú');
});

test('CSS dải (v3.12): BA khối co theo nội dung, tiền = 2 số + ô Số dư nổi theo tông; chữ dài «…»; không ::ng-deep / !important mới', () => {
  const css = cssOf(tsRaw());
  for (const rule of [
    '.rv-band { display: flex; flex-flow: row wrap; align-items: stretch; column-gap: var(--g-space-5); row-gap: var(--g-space-2); }',
    '.rv-band__sums { display: grid; flex: 1 1 520px; grid-template-columns: repeat(2, minmax(0, 1fr)) minmax(max-content, 1.2fr); column-gap: var(--g-space-3); min-width: 0; }',
    '.rv-band__clip { min-width: 0; max-width: 34ch; overflow: hidden; text-overflow: ellipsis; }',
    '.rv-band__sub { display: block; font-size: var(--g-text-xs); color: var(--g-color-on-surface-muted); white-space: nowrap; overflow: hidden; text-overflow: ellipsis; }',
    '.rv-band__bal--warn { background: var(--g-color-warn-bg); }',
    '.rv-band__bal--success { background: var(--g-color-success-bg); }',
  ]) assert.ok(css.includes(rule), 'style có ' + rule);
  assert.match(css, /\.rv-band__value \{ display: block;[^}]*white-space: nowrap; overflow: hidden; text-overflow: ellipsis; \}/);
  assert.ok(!/repeat\(8,|subgrid/.test(css), 'hết dải 8 ô bằng nhau');
  assert.ok(!/\.rv-band__sub \{ display: flex/.test(css), 'dòng phụ không flex (ellipsis không chạy trên flex)');
  assert.equal((code(css).match(/::ng-deep/g) ?? []).length, 3, 'không ::ng-deep mới (giữ 3 dòng cũ của g-tabs)');
  assert.ok(!/!important|nth-child/.test(code(css)));
});

test('Mục 9 → #113 lưới: cột «folio» CUỐI nhóm dính phải (sau total · service · paid), [stickyStart]=5 [stickyEnd]=4; ô chỉ đọc (không nhánh Sửa giá, không click); hàng tổng ô trống; cùng nguồn bảng điều khiển', () => {
  const ts = code(tsRaw());
  const html = code(rawHtml());
  assert.match(ts, /\{ key: 'paid', [^\n]*\n\s*\{ key: 'folio', label: 'reservation\.grid\.colDue', width: `\$\{GRID_END_COLS\[2\]\.width\}px`, align: 'end', headerTooltip: 'reservation\.grid\.colDueTip' \},/);
  assert.match(html, /\[stickyStart\]="\(editing \? 5 : 6\) - \(groupedByType \? 1 : 0\)" \[stickyEnd\]="gridStickyEnd"/, '#114: dính phải theo khung');
  const tpl = html.slice(html.indexOf('<ng-template gSimpleCell="folio"'), html.indexOf('</ng-template>', html.indexOf('<ng-template gSimpleCell="folio"')));
  assert.match(tpl, /@if \(!row\.filler\) \{ <span class="g-num" \[ngClass\]="row\.folioClass">@if \(row\.folioWord\) \{<span class="g-text--xs">\{\{ row\.folioWord \}\}&nbsp;<\/span>\}\{\{ row\.folioText \}\}<\/span> \}/);
  assert.ok(!/\(click\)|editing|ct-money|matTooltip/.test(tpl), 'chỉ đọc: không bấm, không ô nhập khi Sửa giá');
  assert.ok(!html.includes('gSimpleCell="total"'), '#145: bỏ mẫu ô «Tổng»');
  assert.ok(html.indexOf('gSimpleCell="service"') < html.indexOf('gSimpleCell="paid"') && html.indexOf('gSimpleCell="paid"') < html.indexOf('gSimpleCell="folio"'), '#113: mẫu ô theo thứ tự nhóm dính phải');
  assert.match(ts, /const folio = money\.balance;\s*const folioTone = folioColumnTone\(folio, nothingPosted\(/, '#147: cột = DV − đã trả theo phòng, không phải số dư Folio');
  assert.match(ts, /const balance = view\?\.grid\.folioBalance \?\? r\.folioBalance \?\? null;/, 'bảng điều khiển: cùng thứ tự nguồn (lưới trước, phòng-đơn sau)');
  assert.match(ts, /folioText: this\.money\(typeof folio === 'number' \? Math\.abs\(folio\) : folio\), folioWord: \(folio \?\? 0\) < 0 \? this\.translate\.instant\('reservation\.grid\.credit'\) : '', folioClass: folioTone \? `g-text--\$\{folioTone\}` : 'g-text--muted',/);
  assert.match(ts, /const footer: Record<string, number \| null> = \{\};\s*for \(const n of this\.shownCols\) footer\[n\.key\] = foot\.byDay\[n\.day\] \?\? 0;/, 'hàng «Tổng theo đêm» không có khoá folio ⇒ ô trống (lõi)');
  assert.ok(!/footer\['folio'\]|footer\.folio/.test(ts));
  assert.match(ts, /typeName: '', subText: '', roomTip: '', noGuest: false, guestsText: '', folioText: '', folioWord: '', folioClass: '',/, 'hàng đệm vẽ rỗng');
  // W1 (#109) vẫn đúng: bỏ đo đặt lại typePx; khối dính khi cuộn tới hôm nay tính theo GRID_ROOM_WIDTH (#113: không còn cột Folio)
  assert.match(ts, /this\.typePx = GRID_LEFT_COLS\[3\]\.width;/);
  assert.match(ts, /const block = GRID_ROOM_WIDTH - GRID_LEFT_COLS\[3\]\.width \+ this\.typePx;/);
});

test('i18n vi / en: band.created ({{at}}) · band.service (không band.serviceSub / planned) · grid.colFolio; bỏ band.source', () => {
  const vi = i18n('vi');
  const en = i18n('en');
  assert.equal(vi.band.created, 'Lập {{at}}');
  assert.equal(vi.band.service, 'Tiền DV', 'một tên «Tiền DV» (S3, dev 2026-12-24)');
  assert.equal(vi.band.paid, 'Tiền thanh toán', 'một tên «Tiền thanh toán» (S3)');
  assert.equal(vi.list.colService, 'Tiền DV');
  assert.equal(vi.list.colPaid, 'Tiền thanh toán');
  assert.doesNotMatch(vi.list.hourlyTip, /Tiền phòng/, 'tooltip giờ nói «Tiền DV», không «Tiền phòng» (S3)');
  // Dev 2026-12-31: MỘT số dư, MỘT cách gọi — «Còn nợ» ở mọi cột (thay «Còn thiếu» #150 và «Số dư Folio»)
  assert.equal(vi.grid.colDue, 'Còn nợ');
  assert.equal(vi.grid.colFolio, 'Còn nợ');
  for (const [lang, r] of [['vi', vi], ['en', en]]) {
    assert.ok(r.band.created?.includes('{{at}}'), `${lang}: band.created`);
    assert.ok(r.band.service?.trim(), `${lang}: band.service`);
    for (const k of ['planned', 'plannedSub', 'serviceSub']) assert.equal(r.band[k], undefined, `${lang}: bỏ band.${k} (không tách tiền phòng)`);
    assert.ok(r.grid.colFolio?.trim() && r.grid.colDue?.trim(), `${lang}: grid.colFolio / colDue`);
    assert.equal(r.band.source, undefined, `${lang}: bỏ band.source`);
    for (const k of ['checkin', 'booked', 'checkout', 'cancel']) assert.ok(r.band.statusCount[k]?.includes('{{n}}'), `${lang}: giữ band.statusCount.${k} (tooltip pill)`);
  }
});
