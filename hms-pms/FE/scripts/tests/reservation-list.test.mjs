// =============================================================================
// reservation-list.test.mjs — canh trang DANH SÁCH đơn đặt phòng (F-06-01 M1; dev chốt 2026-12-03 — decisions #94 / #94.1 / #94.2):
//   (1) HÀM THUẦN `reservation.list.util.ts`: pill trạng thái đủ 5 giá trị (MỘT bảng với hộp chi tiết) · lối tắt 6 mã khớp BE (đợt #130 thêm «Chưa xếp hôm nay»; dòng phụ phòng, «Dư» ở số dư: xem reservation-list-130.test.mjs) · số dư màu (>0 warn «Khách còn nợ» · <0 success «−» «Khách đang dư» · 0 muted) ·
//       «Lưu trú» (đêm / giờ) · cột gộp chỉ hiện dòng phụ khi KHÁC tên · tiền theo bộ định dạng LÕI · nút chính của dòng theo tình huống · tham số Count chuẩn hoá như lượt tìm.
//   (2) NỐI DÂY: CHUẨN DANH SÁCH CỦA LÕI — ô lọc ở cột (Mã · Trạng thái · Người đặt · Điện thoại · Đoàn · Đối tác · Lưu trú), «Tra cứu nâng cao» (BE SearchBuilder + nhãn trường không cột),
//       tiêu chí riêng ngăn «Bộ lọc», hàng chip LỐI TẮT (initStatusChips param shortcut), KHÔNG ô tìm tự dựng; bộ cột GỌN (decisions #119): dòng phụ trong ô, cột đã gộp ẩn, bảng vừa khổ 1366 (độ rộng THẬT tính bằng hàm lõi); Xuất Excel theo bộ lọc;
//       i18n vi / en; DTO BE ↔ model FE.
//   Giới hạn nói thẳng: KHÔNG dựng component / gọi BE. Đột biến trên BẢN SAO: đặt `RESERVATION_FE_DIR` (thư mục module).
//   Chạy: `node --test scripts/tests/reservation-list.test.mjs`.
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from './_component-source.mjs';
import { join } from 'node:path';
import { loadTs, APP, ROOT } from './_ts-loader.mjs';

const DIR = process.env.RESERVATION_FE_DIR || join(APP, 'features', 'main', 'reservation');
const BE = join(ROOT, '..', 'BE', 'Modules', 'App.Modules.PMS');
const API = join(ROOT, '..', 'BE', 'App.Api.PMS');
const CORE_UI = join(ROOT, '..', '..', '..', '0.Core', 'src', 'Core', 'FE', 'platform');
const raw = (...p) => readFileSync(join(...p), 'utf8');
const code = (text) => text.replace(/<!--[\s\S]*?-->/g, '').replace(/\/\*[\s\S]*?\*\//g, '').replace(/^\s*\/\/.*$/gm, '').replace(/\s\/\/.*$/gm, '');
const vi = JSON.parse(raw(DIR, 'i18n', 'vi.json'));
const en = JSON.parse(raw(DIR, 'i18n', 'en.json'));
const lookup = (dict, key) => key.split('.').reduce((o, k) => (o && typeof o === 'object' ? o[k] : undefined), dict);
const tVi = (key) => lookup(vi, key) ?? key;

let u;
let widths;
let codeCol;
const cleanups = [];

before(async () => {
  const util = await loadTs(join(DIR, 'reservation.list.util.ts'), { stubs: { '@core/utils/money.util': raw(CORE_UI, 'core', 'utils', 'money.util.ts') } });
  u = util.mod;
  cleanups.push(util.cleanup);
  const auto = await loadTs(join(CORE_UI, 'ui', 'table', 'g-cell', 'column-auto-width.ts'));
  widths = auto.mod;
  cleanups.push(auto.cleanup);
  const codeColumn = await loadTs(join(CORE_UI, 'ui', 'table', 'g-cell', 'code-column.ts'));
  codeCol = codeColumn.mod;
  cleanups.push(codeColumn.cleanup);
});
after(() => cleanups.forEach((c) => c?.()));

const [NOSHOW, BOOKED, CANCEL, CHECKIN, CHECKOUT] = [0, 1, 2, 3, 4];
const ts = () => code(raw(DIR, 'reservation.component.ts'));
const html = () => code(raw(DIR, 'reservation.component.html'));
/** Đoạn khai một cột `col('<key>', { … })` (đến hết dòng có `})` đóng cột, kể cả cột trải hai dòng). */
const colOf = (key) => ts().match(new RegExp(`col\\('${key}', \\{[\\s\\S]*?\\}\\),\\n`))?.[0] ?? '';

// ───────────────────────────── (1) hàm thuần ─────────────────────────────

test('Pill trạng thái map ĐỦ 5 giá trị (icon + chữ + tông); hộp chi tiết dùng CÙNG bảng; ô chọn Trạng thái ở cột theo thứ tự Booked · In-house · Checked out · Cancelled · No-show (tiếng Anh ở mọi ngôn ngữ — dev 2026-12-11)', () => {
  const pill = u.RESERVATION_STATUS_PILL;
  assert.deepEqual(Object.keys(pill).map(Number).sort(), [0, 1, 2, 3, 4]);
  assert.deepEqual(pill[BOOKED], { icon: 'event_available', text: 'Booked', textKey: 'reservation.chip.booked', color: 'info' });
  assert.deepEqual(pill[CHECKIN], { icon: 'hotel', text: 'In-house', textKey: 'reservation.chip.checkin', color: 'success' });
  assert.deepEqual(pill[CHECKOUT], { icon: 'logout', text: 'Checked out', textKey: 'reservation.chip.checkout', color: '' });
  assert.deepEqual(pill[CANCEL], { icon: 'cancel', text: 'Cancelled', textKey: 'reservation.chip.cancel', color: 'error' });
  assert.deepEqual(pill[NOSHOW], { icon: 'person_off', text: 'No-show', textKey: 'reservation.chip.noShow', color: 'error' });
  for (const entry of Object.values(pill)) assert.equal(tVi(entry.textKey), entry.text, `${entry.textKey}: chữ mặc định = bản dịch vi`);
  for (const entry of Object.values(pill)) assert.equal(lookup(en, entry.textKey), entry.text, `${entry.textKey}: vi = en`);
  assert.deepEqual(u.statusOptions(tVi).map((o) => o.id), [BOOKED, CHECKIN, CHECKOUT, CANCEL, NOSHOW]);
  assert.equal(u.statusToneClass(CHECKIN), 'g-status--success');
  assert.equal(u.statusToneClass(CHECKOUT), '');
  const detail = code(raw(DIR, 'detail', 'reservation-detail.component.ts'));
  assert.match(detail, /statusTone\(status: number\): string \{ return statusToneClass\(status\); \}/);
  assert.match(detail, /statusIcon\(status: number\): string \{ return statusIconName\(status\) \|\| 'help'; \}/);
});

test('Lối tắt: 6 mã khớp EReservationShortcut của BE (đợt #130 thêm «Chưa xếp hôm nay» = 6 ở CUỐI), nhãn vi / en; nút chính của dòng theo tình huống', () => {
  assert.deepEqual(u.RESERVATION_SHORTCUTS.map((s) => s.id), [1, 2, 3, 4, 5, 6]);
  const be = raw(BE, 'Application', 'DTO', 'EReservationShortcut.cs');
  for (const [name, id] of [['ArrivalToday', 1], ['DepartureToday', 2], ['InHouse', 3], ['OverdueHold', 4], ['Owing', 5], ['Unassigned', 6]]) assert.match(be, new RegExp(`${name} = ${id},`));
  assert.deepEqual(u.shortcutOptions(tVi).map((o) => o.name), ['Đến hôm nay', 'Đi hôm nay', 'In-house', 'Tạm giữ quá hạn', 'Còn nợ', 'Chưa xếp hôm nay']);
  for (const s of u.RESERVATION_SHORTCUTS) assert.ok(lookup(en, `reservation.list.shortcut.${s.key}`)?.trim(), `en shortcut.${s.key}`);
  assert.equal(u.rowPrimary({ status: BOOKED, isArrivalToday: true, folioBalance: 500 }, { checkIn: true, folio: true }), 'checkIn', 'đến hôm nay ⇒ Check-in trước');
  assert.equal(u.rowPrimary({ status: BOOKED, isArrivalToday: true, folioBalance: 500 }, { checkIn: false, folio: true }), 'collect', 'không quyền Check-in ⇒ còn nợ thì Thu tiền');
  assert.equal(u.rowPrimary({ status: CHECKIN, isArrivalToday: false, folioBalance: 0 }, { checkIn: true, folio: true }), 'view');
  assert.equal(u.rowPrimary({ status: CHECKIN, isArrivalToday: false, folioBalance: -100 }, { checkIn: true, folio: true }), 'view', 'khách đang dư không phải thu');
  assert.equal(u.rowPrimary({ status: CHECKIN, isArrivalToday: false, folioBalance: 100 }, { checkIn: true, folio: false }), 'view', 'thiếu quyền Folio ⇒ Xem');
});

test('Nút «Thu tiền» chỉ có ở đơn còn mở (decisions #187): đơn đã trả / huỷ / No-show hết phòng mà còn nợ thì là «Xem đơn», vì sổ đã đóng không nhận tiền', () => {
  const all = { checkIn: true, folio: true };
  const of = (status) => u.rowPrimary({ status, isArrivalToday: false, folioBalance: 500_000 }, all);
  assert.deepEqual([BOOKED, CHECKIN].map(of), ['collect', 'collect'], 'đơn còn mở: vẫn «Thu tiền»');
  assert.deepEqual([CHECKOUT, CANCEL, NOSHOW].map(of), ['view', 'view', 'view'], 'đơn đã đóng: «Xem đơn»');
  for (const dict of [vi, en]) for (const key of ['checkIn', 'collect', 'view']) assert.ok(lookup(dict, `reservation.list.primary.${key}`)?.trim(), `nhãn primary.${key}`);
  assert.match(ts(), /return rowPrimary\(row, \{/, 'màn đưa cả dòng (có trạng thái) vào hàm chọn nút');
  assert.match(ts(), /if \(this\.primaryOf\(el\) === 'collect'\) this\.openFolio\(el\); else this\.openDetail\(el\);/, 'nút «Xem đơn» mở hộp đơn, không mở Folio');
  assert.match(lookup(vi, 'reservation.helpBody'), /Thu tiền \(còn nợ, đơn chưa trả \/ huỷ hết phòng\)/);
  assert.match(lookup(en, 'reservation.helpBody'), /Collect \(still owing, not every room checked out or cancelled\)/);
});

test('Khối tiền theo Transaction: Tổng tiền dịch vụ (tooltip tiền phòng đã ghi) · Tổng tiền đã thu GIỮ DẤU «−» (tooltip cọc · công nợ) · Tổng (đậm, > 0 error / < 0 warn / 0 success / chưa phát sinh mờ) — số MÁY CHỦ; dải đầu hộp chi tiết cùng hàm', () => {
  assert.equal(u.signedMoneyText(-1_000_000), '−1.000.000');
  assert.equal(u.signedMoneyText(250_000), '250.000');
  assert.equal(u.signedMoneyText(null), '—');
  assert.deepEqual(u.totalView(350_000), { text: '350.000', cls: 'g-text--error', tipKey: 'reservation.list.remainingOwe' });
  assert.deepEqual(u.totalView(-1_000_000), { text: '−1.000.000', cls: 'g-text--warn', tipKey: 'reservation.list.balanceCredit' });
  assert.deepEqual(u.totalView(0), { text: '0', cls: 'g-text--success', tipKey: null });
  assert.deepEqual(u.totalView(0, true), { text: '0', cls: 'g-text--muted', tipKey: null });
  const h = html();
  assert.match(h, /@case \('serviceAmount'\) \{[\s\S]*?'reservation\.list\.serviceTip' \| translate: \{ room: signedMoneyText\(element\.roomPostedAmount\) \}[\s\S]*?\{\{ signedMoneyText\(element\.serviceAmount\) \}\}/);
  assert.match(h, /@case \('paidAmount'\) \{[\s\S]*?'reservation\.list\.paidTip' \| translate: \{ deposit: collectedText\(element\.depositAmount \?\? 0\), receivable: collectedText\(element\.receivableAmount \?\? 0\) \}[\s\S]*?\{\{ collectedText\(element\.paidAmount\) \}\}/, 'Đã thu hiện số dương (#134)');
  assert.match(h, /@case \('totalAmount'\) \{\s*@let total = listTotalView\(element\.totalAmount, !element\.serviceAmount && !element\.paidAmount\);\s*<span class="g-num g-text--strong" \[ngClass\]="total\.cls" \[matTooltip\]="total\.tipKey \? \(total\.tipKey \| translate\) : ''">\{\{ total\.text \}\}<\/span>/);
  assert.doesNotMatch(h, /element\.(serviceAmount|paidAmount|totalAmount) *[+-]/, 'FE không tự cộng trừ tiền');
  assert.doesNotMatch(h, /roomAmount|remainingAmount/, 'tiền phòng dự kiến / Còn lại đã bỏ');
  assert.match(code(raw(DIR, 'detail', 'reservation-detail.component.ts')), /get balanceShown\(\) \{\s*const m = this\.moneySummary;\s*const value = this\.moneyFailed \? null : m\?\.balance \?\? 0;\s*return \{ \.\.\.totalView\(value, nothingPosted\(/, 'dải đầu hộp chi tiết = cột Tổng');
  // Dev 2026-12-24 (S3): MỘT tên — «Tiền DV» · «Tiền thanh toán» (thay «Tổng tiền dịch vụ» / «Tổng tiền đã thu» có U+00A0 ngắt dòng của 2026-12-04).
  for (const [k, v] of [['colService', 'Tiền DV'], ['colPaid', 'Tiền thanh toán'], ['colTotal', 'Tổng']]) assert.equal(tVi(`reservation.list.${k}`), v);
});

test('«Lưu trú»: thuê ngày «01/12/2026 → 31/12/2026 · 30 đêm» (đủ năm — dev 2026-12-10; đêm = chênh phần ngày); thuê giờ «01/12/2026 13:00 · 3 giờ» (làm tròn lên); thiếu ngày ⇒ null', () => {
  const day = u.stayParams({ arrival: '2026-12-01T14:00:00', departure: '2026-12-31T12:00:00', rentalType: 0 });
  assert.deepEqual(day, { key: 'reservation.list.stayDay', params: { from: '01/12/2026', to: '31/12/2026', n: 30 } });
  assert.equal(tVi(day.key).replace('{{from}}', '01/12/2026').replace('{{to}}', '31/12/2026').replace('{{n}}', '30'), '01/12/2026 → 31/12/2026 · 30 đêm');
  assert.deepEqual(u.stayParams({ arrival: '2026-12-01T13:00:00', departure: '2026-12-01T15:30:00', rentalType: 1 }), { key: 'reservation.list.stayHour', params: { from: '01/12/2026 13:00', n: 3 } });
  assert.equal(u.stayParams({ arrival: null, departure: '2026-12-02T12:00:00', rentalType: 0 }), null);
});

test('Tên đặt phòng chỉ hiện khi KHÁC tên người đặt; «Phòng · Khách» (danh sách Folio); tiền theo bộ định dạng LÕI (vi, dấu chấm); tham số Count chuẩn hoá như lượt tìm', () => {
  assert.equal(u.bookingNameLine({ ordererFullName: 'Nguyễn Văn A', bookingName: ' nguyễn  văn a ' }), null);
  assert.equal(u.bookingNameLine({ ordererFullName: 'Nguyễn Văn A', bookingName: 'Đoàn ABC' }), 'Đoàn ABC');
  assert.deepEqual(u.roomsGuestsParams({ roomCount: 2, guestCount: 4 }), { rooms: 2, guests: 4 });
  assert.equal(u.roomsGuestsParams({}), null);
  assert.equal(u.moneyText(31_200_000.4), '31.200.000');
  assert.equal(u.moneyText(undefined), '—');
  assert.deepEqual(u.countQuery({ keyword: '  bk ', partnerId: 5 }), { keyword: 'bk', partnerId: 5 });
  assert.deepEqual(u.countQuery({ keyword: 'a', partnerId: 5 }), { partnerId: 5 });
  assert.deepEqual(u.keywordState(' a '), { state: 'hint', keyword: null });
  assert.deepEqual(u.keywordState(' 09 '), { state: 'ok', keyword: '09' });
});

// ───────────────────────────── (2) nối dây ─────────────────────────────

test('Chuẩn danh sách của lõi: ô lọc ở cột Mã / Trạng thái (chọn nhiều) / Người đặt / Đối tác (chọn nhiều) / Lưu trú; cột đã gộp GIỮ ô lọc (Đoàn · Nhóm đối tác); KHÔNG ô tìm tự dựng; hàng chip = LỐI TẮT', () => {
  const t = ts();
  assert.match(colOf('bookingReference'), /find: findText\(\)/);
  assert.match(colOf('ordererFullName'), /find: findText\(\)/);
  assert.match(colOf('status'), /cell: cellPill\(RESERVATION_STATUS_PILL\), find: \{ type: 'select', items: \(\) => this\.statusFindOptions, isNumber: true, multi: true, param: 'status' \}/, 'Trạng thái chọn NHIỀU (BE List — IN)');
  assert.match(colOf('isVisitors'), /find: \{ type: 'select', items: \(\) => this\.guestTypeOptions, isNumber: false, param: 'isVisitors' \}/);
  assert.match(t, /\{ id: 'true', name: this\.translate\.instant\('reservation\.list\.visitorsTrue'\) \}, \{ id: 'false', name: this\.translate\.instant\('reservation\.list\.visitorsFalse'\) \}/);
  assert.match(colOf('partnerGroupName'), /find: \{ type: 'select', items: \(\) => this\.partnerGroupOptions, isNumber: true, multi: true, param: 'partnerGroupId' \}/, 'Nhóm đối tác: cột riêng, chọn nhiều, NẠP SẴN danh sách (S7, dev 2026-12-24)');
  assert.doesNotMatch(colOf('partnerGroupName'), /findSelectApi/, 'Nhóm đối tác không còn ô tìm qua API (mở ra rỗng)');
  assert.match(colOf('partnerName'), /findSelectApi\('api\/main\/Reservation\/SearchPartners'/, 'Đối tác: GIỮ ô tìm qua API (API trả ≤ 20, chưa đủ danh sách — S7, nhãn `framework`)');
  assert.match(t, /private loadPartnerGroups\(\): void \{[\s\S]*?this\.service\.partnerGroups\('', false\)\.subscribe\(\{[\s\S]*?this\.partnerGroupOptions = \(this\.responseAdapter\.payload<ReservationPartnerGroupOption\[\]>\(res\) \?\? \[\]\)\.map\(\(x\) => \(\{ id: x\.id, name: x\.name \|\| x\.code \|\| '—' \}\)\);/, 'nạp sẵn nhóm đối tác, nhãn CHỈ tên');
  assert.match(t, /override ngOnInit\(\) \{\s*super\.ngOnInit\(\);\s*this\.loadBookingStatuses\(\);\s*this\.loadPartnerGroups\(\);/, 'nạp khi mở màn');
  assert.match(t, /this\.partnerGroupOptions = \[\];\s*this\.setDefaultFind\(\);\s*this\.loadBookingStatuses\(\);\s*this\.loadPartnerGroups\(\);/, 'đổi khách sạn ⇒ bỏ danh sách cũ rồi nạp lại');
  assert.match(colOf('partnerName'), /findSelectApi\('api\/main\/Reservation\/SearchPartners', \{ value: 'id', label: 'name', param: 'partnerId', multi: true \}\)/, 'Đối tác chọn nhiều');
  assert.doesNotMatch(colOf('isVisitors'), /hidden: true/, '«Loại khách» là cột hiện, có ô lọc đoàn / khách lẻ (dev 2026-12-11)');
  assert.match(colOf('arrival'), /label: 'reservation\.list\.colStay', width: '248px'[^\n]*find: findDateRange\(\{ compact: true \}\)/);
  assert.match(t, /this\.initStatusChips\(\{ param: 'shortcut', multi: true, highlightMulti: true, order: RESERVATION_SHORTCUTS\.map\(\(s\) => s\.id\) \},\s*\(\) => shortcutOptions\(\(key\) => this\.translate\.instant\(key\)\),\s*\(p\) => this\.service\.count\(this\.convertArrayParamsToString\(countQuery\(p\) as any\)\)\);/);
  assert.doesNotMatch(html(), /role="search"|onKeywordInput|applyKeyword/);
  assert.match(html(), /\(rowClick\)="onRowClick\(\$event\)"/);
  assert.match(t, /onRowClick\(row: ReservationDTO\): void \{\s*if \(Date\.now\(\) - this\.actionAt < 400\) return;\s*this\.openDetail\(row\);/);
  const cmd = raw(BE, 'Application', 'Command', 'ReservationSearchPagedCommand.cs');
  for (const [type, prop] of [['List<EReservationRoomStatus>\\?', 'Status'], ['List<int>\\?', 'PartnerId'], ['List<int>\\?', 'PartnerGroupId']]) assert.match(cmd, new RegExp(`public ${type} ${prop} \\{ get; set; \\}`), `${prop} nhận danh sách`);
});

test('Tra cứu nâng cao của lõi: lượt tìm mang filterMeta / filter (dựng tham số LÚC GỬI), nhãn trường không cột, tiêu chí riêng ngăn «Bộ lọc»; BE dựng điều kiện bằng SearchBuilder', () => {
  const t = ts();
  assert.match(t, /override searchPageApi\(\): Observable<any> \{\s*const query = listQuery\(this\.params as unknown as Record<string, unknown>\)\.query \?\? \{\};/);
  assert.match(t, /override advancedFieldLabels: Record<string, string> = \{\s*ordererEmail: 'reservation\.ordererEmail', onlineCode: 'reservation\.onlineCode', isHold: 'reservation\.isHold',\s*\};/);
  assert.match(t, /override otherSearchKeys = \['keyword', 'roomCode', 'guestName', 'departureFrom', 'departureTo'\];/);
  assert.match(t, /@ViewChild\('otherSearch', \{ static: true \}\) set otherTpl\(tpl: TemplateRef<unknown>\) \{ this\.otherSearchTemplate = tpl; \}/);
  for (const hook of ['openOtherSearch(): void', 'applyOtherSearch(): void', 'resetOtherSearch(): void', 'otherSearchTags(): { text: string; params: string[] }[]']) assert.ok(t.includes(hook), hook);
  assert.match(colOf('ordererPhone'), /find: findText()/);
  for (const key of ['bookingStatusName', 'rentalType']) assert.match(colOf(key), /hidden: true/, `${key}: cột ẩn có ô lọc cho trường nâng cao`);
  assert.match(colOf('bookingStatusName'), /param: 'bookingStatusId'/);
  assert.match(raw(BE, 'Application', 'ReservationService.Read.cs'), /predicate = SearchBuilder\.BuildPredicate<Reservation, ReservationSearchPagedCommand>\(command\);/);
  const cmd = raw(BE, 'Application', 'Command', 'ReservationSearchPagedCommand.cs');
  for (const prop of ['Keyword', 'RoomCode', 'GuestName', 'ArrivalFrom', 'DepartureTo', 'Shortcut']) assert.match(cmd, new RegExp(`\\[SearchIgnore\\]\\s*(?:\\[[^\\n]+\\]\\s*)*public [^\\n]* ${prop} \\{`), `${prop} trải bảng con ⇒ SearchIgnore`);
});

/** Khai báo cột theo thứ tự trong mã: [khoá, phần tuỳ chọn]. */
const columns = () => [...ts().matchAll(/col\('(\w+)', \{([\s\S]*?)\}\),\n/g)].map((m) => [m[1], m[2]]);

test('Bộ cột MỘT DÒNG (decisions #134, thay bộ gọn #119): đủ cột hiện đúng thứ tự, ghim trái Mã · Người đặt, ghim phải Số dư Folio, cột ẩn đứng trước cột ghim phải', () => {
  const all = columns();
  const shown = all.filter(([, o]) => !/hidden: true/.test(o)).map(([k]) => k);
  assert.deepEqual(shown, ['bookingReference', 'ordererFullName', 'isVisitors', 'status', 'arrival', 'isArrivalToday', 'roomCodes', 'guestCount', 'serviceAmount', 'paidAmount', 'totalAmount']);
  assert.deepEqual(all.filter(([, o]) => /sticky: true/.test(o)).map(([k]) => k), ['bookingReference', 'ordererFullName'], 'ghim trái (STT do colStt ghim sẵn)');
  assert.deepEqual(all.filter(([, o]) => /stickyEnd: true/.test(o)).map(([k]) => k), ['totalAmount']);
  assert.equal(all.at(-1)[0], 'totalAmount', 'bật cột ẩn không chen vào giữa Số dư Folio và nút tác vụ');
  assert.deepEqual(all.filter(([, o]) => /hidden: true/.test(o)).map(([k]) => k), ['ordererPhone', 'partnerName', 'partnerGroupName', 'createdDate', 'bookingStatusName', 'rentalType', 'createdUser', 'note', 'updatedDate']);
  assert.match(colOf('roomCodes'), /find: \{ \.\.\.findText\(\{ placeholder: 'reservation\.list\.roomCode', maxLength: 100 \}\), param: 'roomCode' \}/, 'cột Phòng có ô tìm, gửi cùng tham số roomCode của ngăn «Bộ lọc»');
  assert.match(colOf('createdDate'), /label: 'reservation\.list\.colCreated', width: '112px', cell: cellCreatedDate\(\)/);
  assert.match(colOf('isArrivalToday'), /find: \{ type: 'select', items: \(\) => this\.todayOptions, isNumber: true, param: 'todayKind' \}/);
  assert.match(colOf('totalAmount'), /label: 'reservation\.grid\.colFolio', width: '132px', sortable: false, align: 'right', stickyEnd: true/);
  for (const gone of ['roomAmount', 'remainingAmount', 'roomCount', 'folioBalance']) assert.equal(colOf(gone), '', `${gone} đã bỏ`);
  assert.equal([...ts().matchAll(/out: true/g)].length, 1, 'MỘT nút ngoài trên dòng, không ⋮');
});

test('Phần ghim chừa đủ chỗ cho vùng cuộn ở khổ 1366 (độ rộng THẬT bằng hàm lõi)', () => {
  let pinned = 50;   // STT
  pinned += parseInt(codeCol.codeColumnWidth({ width: '148px', codeLength: 13, cell: { type: 'text' } }), 10);
  for (const key of ['ordererFullName', 'totalAmount']) pinned += Number(colOf(key).match(/width: '(\d+)px'/)[1]);
  pinned += parseInt(widths.actionColumnWidth({ key: 'action', width: widths.ACTION_COL_WIDTH, autoWidth: true }, { actions: [{ out: true }], label: '', headerButtons: 1 }), 10);
  assert.ok(pinned <= 1072 - 400, `phần ghim ${pinned} px phải chừa ≥ 400 px để cuộn (khung nội dung 1072 px ở 1366)`);
});

test('Một đơn MỘT dòng (#134): không ô xếp tầng; Đến / Đi hôm nay ở cột riêng «Hôm nay»; đơn nào cũng có icon khách lẻ / đoàn; chữ hướng dẫn (?)', () => {
  assert.equal(u.collectedText(-2_000_000), '2.000.000');
  assert.equal(u.collectedText(500), '−500', 'hoàn nhiều hơn thu');
  assert.equal(u.collectedText(0), '0');
  assert.equal(u.collectedText(undefined), '—');
  const h = html();
  /** Đoạn mẫu của MỘT ô: từ `@case ('<key>')` tới `@case` kế tiếp — không cho khớp lan sang ô khác. */
  const cellOf = (key) => {
    const start = h.indexOf(`@case ('${key}') {`);
    assert.ok(start >= 0, `có ô ${key}`);
    const next = h.indexOf('@case (', start + 8);
    return h.slice(start, next < 0 ? h.length : next);
  };
  const cells = h.slice(h.indexOf('<ng-template #cellTpl'), h.indexOf('<ng-template #findTpl'));
  assert.doesNotMatch(cells, /g-text--xs g-text--muted|<div|<br/, 'không còn dòng phụ trong ô');
  assert.doesNotMatch(cells, /class="g-stack[^"]*">\s*<span[^>]*>[^<]*<\/span>\s*(@if[^\n]*)?<span/, 'g-stack chỉ bọc MỘT phần tử cắt «…»');
  assert.doesNotMatch(cells, /@case \('status'\)/, 'ô Trạng thái dùng pill mặc định của lõi, không chữ kèm');
  // «Hôm nay» = nhãn pill của lõi như cột Trạng thái (dev 2026-12-10)
  const today = cellOf('isArrivalToday');
  assert.match(today, /@if \(todayPillValue\(element\); as kind\) \{ <g-cell \[col\]="col" \[value\]="kind" \[type\]="col\.cell_type" \[element\]="element"><\/g-cell> \}/);
  assert.match(today, /@else \{ <span class="g-text--muted">—<\/span> \}/, 'không đến / đi hôm nay ⇒ «—»');
  assert.match(colOf('isArrivalToday'), /cell: cellPill\(RESERVATION_TODAY_PILL\)/);
  assert.equal(u.todayPillValue({ isArrivalToday: true, isDepartureToday: false }), 1);
  assert.equal(u.todayPillValue({ isArrivalToday: false, isDepartureToday: true }), 2);
  assert.equal(u.todayPillValue({ isArrivalToday: true, isDepartureToday: true }), 3, 'thuê giờ đến và đi cùng ngày');
  assert.equal(u.todayPillValue({ isArrivalToday: false, isDepartureToday: false }), null);
  for (const pill of Object.values(u.RESERVATION_TODAY_PILL)) {
    assert.ok(pill.icon && pill.color, pill.textKey);
    for (const dict of [vi, en]) assert.ok(pill.textKey.split('.').reduce((o, k) => o?.[k], dict), pill.textKey);
    assert.equal(tVi(pill.textKey), pill.text, 'chữ mặc định khớp bản dịch');
  }
  // Ô chọn tìm-qua-API của lõi chưa có chế độ ô lọc ⇒ hàng lọc ép cỡ sm (lớp lõi g-fields-sm) + nền như các ô lọc khác (pms-find-sm)
  assert.match(h, /<g-cell-find class="g-fields-sm pms-find-sm" \[col\]="col"/);
  const scss = raw(APP, '..', 'styles.scss');
  assert.match(scss, /\.pms-find-sm \.mat-mdc-form-field-subscript-wrapper \{ display: none; \}/);
  const booker = cellOf('ordererFullName');
  assert.doesNotMatch(booker, /mat-icon/, 'loại khách đã ra cột riêng');
  const guestType = cellOf('isVisitors');
  assert.match(guestType, /class="pms-card-dot" \[class\.pms-card-dot--info\]="element\.isVisitors" \[class\.pms-card-dot--neutral\]="!element\.isVisitors"/);
  assert.match(guestType, /<mat-icon>\{\{ element\.isVisitors \? 'groups' : 'person' \}\}<\/mat-icon>/);
  assert.match(guestType, /'reservation\.list\.visitorsTrue' : 'reservation\.list\.visitorsFalse'/);
  assert.match(booker, /\[attr\.title\]="bookingName \? element\.ordererFullName \+ ' · ' \+ bookingName : element\.ordererFullName"/);
  assert.match(cellOf('serviceAmount'), /'reservation\.list\.serviceTip' \| translate: \{ room: signedMoneyText\(element\.roomPostedAmount\) \}/);
  assert.match(cellOf('createdDate'), /element\.createdDate \| date: 'dd\/MM HH:mm'/);
  assert.match(cellOf('guestCount'), /element\.guestCount \?\? '—'/);
  for (const dict of [vi, en]) {
    for (const key of ['helpTitle', 'helpBody', 'grid.colFolio', 'list.colVisitors', 'list.visitorsTrue', 'list.visitorsFalse', 'list.colRooms', 'list.colGuests', 'list.badgeBoth', 'list.roomsOnly']) assert.ok(lookup(dict, `reservation.${key}`)?.trim(), key);
    for (const key of ['bookedAt', 'moneySubService', 'moneySubPaid', 'guestsOnly']) assert.equal(lookup(dict, `reservation.list.${key}`), undefined, `khoá hết dùng: ${key}`);
  }
});

test('«Ngày HT» lên thanh trên cùng (#137): danh sách không còn nhãn riêng, hàng tiêu đề trở về mặc định', () => {
  assert.match(html(), /<g-header \[host\]="this" \[icon\]="'hotel'" \/>/);
  assert.doesNotMatch(html(), /sysDate|systemDay|toolbar-actions/);
  assert.doesNotMatch(ts(), /systemDate|systemDay|loadFormContext/);
});

test('Xuất Excel danh sách: menu ⋮ đầu trang theo quyền Export, POST /Export { search }; tệp xuất CÙNG 3 cột tiền, không điện thoại / email / giấy tờ', () => {
  const t = ts();
  assert.match(t, /\{ \.\.\.exportBtn\(\(\) => this\.exportList\(\), this\.roleKey\.Export\), label: this\.translate\.instant\('reservation\.list\.export'\), out: false \}/);
  assert.match(t, /this\.runExport\(\{ search: this\.convertArrayParamsToString\(search as any\) \}, 'DanhSachDonDatPhong'\);/);
  const controller = raw(BE, 'Controllers', 'ReservationController.cs');
  assert.match(controller, /\[AuthorizePermission\("Export"\)\]\s*\[HttpPost\("Export"\)\]/);
  const config = JSON.parse(raw(API, 'Export', 'ReservationList', 'export.json'));
  const props = config.Columns.map((c) => c.PropertyName);
  for (const banned of ['OrdererPhone', 'OrdererEmail', 'IdentificationCard', 'RoomAmount', 'RemainingAmount']) assert.ok(!props.includes(banned), `không xuất ${banned}`);
  assert.deepEqual(config.Columns.filter((c) => ['ServiceAmount', 'PaidAmount', 'TotalAmount'].includes(c.PropertyName)).map((c) => c.Header), ['Tiền DV', 'Tiền thanh toán', 'Tổng']);
});

test('i18n vi / en đủ khoá mới; DTO danh sách BE ↔ model FE', () => {
  const keys = ['colCreated', 'colVisitors', 'colStay', 'visitorsTrue', 'visitorsFalse', 'stayDay', 'stayHour', 'roomsGuests', 'hourlyTip', 'balanceOwing', 'balanceCredit', 'badgeArrival', 'badgeDeparture',
    'primary.checkIn', 'primary.collect', 'primary.view', 'folio', 'export', 'keyword', 'keywordHint', 'keywordMin', 'roomCode', 'guestName', 'departure', 'tag.keyword', 'tag.guestName', 'tag.departure'];
  for (const dict of [vi, en]) for (const key of keys) assert.ok(lookup(dict, `reservation.list.${key}`)?.trim(), `list.${key}`);
  const dto = raw(BE, 'Application', 'DTO', 'ReservationDTO.cs');
  for (const [cs, fe] of [['bool IsArrivalToday', 'isArrivalToday'], ['bool IsDepartureToday', 'isDepartureToday'], ['string\\? StatusName', 'statusName'], ['decimal FolioBalance', 'folioBalance'], ['int RoomCount', 'roomCount']]) {
    assert.match(dto, new RegExp(`public ${cs} \\{ get; set; \\}`), cs);
    assert.match(raw(DIR, 'reservation.model.ts'), new RegExp(`${fe}\\?: `), fe);
  }
});

test('Gợi ý ô lọc NGẮN vừa ô (Mã đơn · Tên / SĐT) bằng ct-textbox lõi, CÙNG khoá tham số của cột', () => {
  const h = html();
  assert.match(h, /@case \('bookingReference_find'\) \{\s*<ct-textbox \[placeholder\]="'reservation\.list\.findCode' \| translate" \[ngModel\]="params\[findKey\(col\)\]" \(ngModelChange\)="setFindValue\(col, \$event\)" \(enter\)="runSearch\(\)" \/>/);
  assert.match(h, /@case \('ordererFullName_find'\) \{\s*<ct-textbox \[placeholder\]="'reservation\.list\.findOrderer' \| translate" \[ngModel\]="params\[findKey\(col\)\]"/);
  assert.equal(tVi('reservation.list.findCode'), 'Mã đơn');
  assert.equal(tVi('reservation.list.findOrderer'), 'Tên / SĐT');
});

// Hồi quy 2026-12-04 (dev: «Giá trị của trường status không hợp lệ.» khi CHỌN NHIỀU ở ô lọc Trạng thái): lưới lõi NỐI mảng thành «1,3» trước khi gửi
// (SearchPaged và Count) ⇒ mọi tham số chọn nhiều của màn này phải là List<> gắn bộ ghép dấu phẩy của lõi ở command BE, không thì binder enum mặc định
// đọc «2,4» như cờ (6 không tồn tại ⇒ 400; «1,2» ⇒ 3 lọc sai). Bài BE tương ứng: ReservationListBinderTests (mọi tổ hợp 2–3 trạng thái, đúng tập IN).
test('Tham số CHỌN NHIỀU (ô lọc cột + chip lối tắt) ↔ command BE gắn bộ ghép dấu phẩy của lõi', () => {
  const base = raw(CORE_UI, 'ui', 'base', 'base-main-module.component.ts');
  assert.match(base, /processedParams\[key\]\.filter\([^)]*\)\.join\(','\)/, 'lõi nối mảng bằng dấu phẩy (convertArrayParamsToString)');
  assert.match(base, /const processedParams = this\.convertArrayParamsToString\(this\.params\);\s*return this\.service\.searchPaged\(processedParams\);/);
  const multi = [...ts().matchAll(/param: '(\w+)'[^}]*multi: true|multi: true[^}]*param: '(\w+)'|param: '(\w+)', multi: true/g)].map((m) => m[1] ?? m[2] ?? m[3]);
  assert.deepEqual([...new Set(multi)].sort(), ['partnerGroupId', 'partnerId', 'shortcut', 'status']);
  const command = raw(BE, 'Application', 'Command', 'ReservationSearchPagedCommand.cs');
  for (const param of new Set(multi)) {
    const prop = param[0].toUpperCase() + param.slice(1);
    const block = command.match(new RegExp(`((?:\\s*\\[[^\\n]+\\]\\s*\\n)+)\\s*public List<(\\w+)>\\? ${prop} \\{ get; set; \\}`));
    assert.ok(block, `${prop} phải là List<> ở command`);
    const binder = block[2] === 'int' ? 'CommaSeparatedIntListBinder' : `CommaSeparatedEnumListBinder<${block[2]}>`;
    assert.ok(block[1].includes(`[ModelBinder(BinderType = typeof(${binder}))]`), `${prop}: thiếu bộ ghép ${binder} ⇒ 400 khi chọn nhiều`);
    assert.ok(block[1].includes('[JsonConverter(typeof(CommaSeparatedListJsonConverter))]'), `${prop}: thân Export gửi «1,3»`);
  }
});
