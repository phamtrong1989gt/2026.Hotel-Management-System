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
import { readFileSync } from 'node:fs';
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

test('Pill trạng thái map ĐỦ 5 giá trị (icon + chữ + tông); hộp chi tiết dùng CÙNG bảng; ô chọn Trạng thái ở cột theo thứ tự Đã đặt · Đang ở · Đã trả · Huỷ · Không đến', () => {
  const pill = u.RESERVATION_STATUS_PILL;
  assert.deepEqual(Object.keys(pill).map(Number).sort(), [0, 1, 2, 3, 4]);
  assert.deepEqual(pill[BOOKED], { icon: 'event_available', text: 'Đã đặt', textKey: 'reservation.chip.booked', color: 'info' });
  assert.deepEqual(pill[CHECKIN], { icon: 'hotel', text: 'Đang ở', textKey: 'reservation.chip.checkin', color: 'success' });
  assert.deepEqual(pill[CHECKOUT], { icon: 'logout', text: 'Đã trả', textKey: 'reservation.chip.checkout', color: '' });
  assert.deepEqual(pill[CANCEL], { icon: 'cancel', text: 'Huỷ', textKey: 'reservation.chip.cancel', color: 'error' });
  assert.deepEqual(pill[NOSHOW], { icon: 'person_off', text: 'Không đến', textKey: 'reservation.chip.noShow', color: 'error' });
  for (const entry of Object.values(pill)) assert.equal(tVi(entry.textKey), entry.text, `${entry.textKey}: chữ mặc định = bản dịch vi`);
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
  assert.deepEqual(u.shortcutOptions(tVi).map((o) => o.name), ['Đến hôm nay', 'Đi hôm nay', 'Đang ở', 'Tạm giữ quá hạn', 'Còn nợ', 'Chưa xếp hôm nay']);
  for (const s of u.RESERVATION_SHORTCUTS) assert.ok(lookup(en, `reservation.list.shortcut.${s.key}`)?.trim(), `en shortcut.${s.key}`);
  assert.equal(u.rowPrimary({ isArrivalToday: true, folioBalance: 500 }, { checkIn: true, folio: true }), 'checkIn', 'đến hôm nay ⇒ Check-in trước');
  assert.equal(u.rowPrimary({ isArrivalToday: true, folioBalance: 500 }, { checkIn: false, folio: true }), 'collect', 'không quyền Check-in ⇒ còn nợ thì Thu tiền');
  assert.equal(u.rowPrimary({ isArrivalToday: false, folioBalance: 0 }, { checkIn: true, folio: true }), 'view');
  assert.equal(u.rowPrimary({ isArrivalToday: false, folioBalance: -100 }, { checkIn: true, folio: true }), 'view', 'khách đang dư không phải thu');
  assert.equal(u.rowPrimary({ isArrivalToday: false, folioBalance: 100 }, { checkIn: true, folio: false }), 'view', 'thiếu quyền Folio ⇒ Xem');
});

test('Khối tiền theo Transaction: Tổng tiền dịch vụ (tooltip tiền phòng đã ghi) · Tổng tiền đã thu GIỮ DẤU «−» (tooltip cọc · công nợ) · Tổng (đậm, > 0 warn / < 0 success / 0 muted) — số MÁY CHỦ; dải đầu hộp chi tiết cùng hàm', () => {
  assert.equal(u.signedMoneyText(-1_000_000), '−1.000.000');
  assert.equal(u.signedMoneyText(250_000), '250.000');
  assert.equal(u.signedMoneyText(null), '—');
  assert.deepEqual(u.totalView(350_000), { text: '350.000', cls: 'g-text--warn', tipKey: 'reservation.list.remainingOwe' });
  assert.deepEqual(u.totalView(-1_000_000), { text: '−1.000.000', cls: 'g-text--success', tipKey: 'reservation.list.balanceCredit' });
  assert.deepEqual(u.totalView(0), { text: '0', cls: 'g-text--muted', tipKey: null });
  const h = html();
  assert.match(h, /@case \('serviceAmount'\) \{[\s\S]*?'reservation\.list\.serviceTip' \| translate: \{ room: signedMoneyText\(element\.roomPostedAmount\) \}[\s\S]*?\{\{ signedMoneyText\(element\.serviceAmount\) \}\}/);
  assert.match(h, /@case \('paidAmount'\) \{[\s\S]*?'reservation\.list\.paidTip' \| translate: \{ deposit: signedMoneyText\(element\.depositAmount \?\? 0\), receivable: signedMoneyText\(element\.receivableAmount \?\? 0\) \}[\s\S]*?\{\{ signedMoneyText\(element\.paidAmount\) \}\}/);
  assert.match(h, /@case \('totalAmount'\) \{\s*@let total = listTotalView\(element\.totalAmount\);\s*<span class="g-stack">\s*<span class="g-num g-text--strong" \[ngClass\]="total\.cls" \[matTooltip\]="total\.tipKey \? \(total\.tipKey \| translate\) : ''">\{\{ total\.text \}\}<\/span>/);
  assert.doesNotMatch(h, /element\.(serviceAmount|paidAmount|totalAmount) *[+-]/, 'FE không tự cộng trừ tiền');
  assert.doesNotMatch(h, /roomAmount|remainingAmount/, 'tiền phòng dự kiến / Còn lại đã bỏ');
  assert.match(code(raw(DIR, 'detail', 'reservation-detail.component.ts')), /get balanceShown\(\) \{ return totalView\(this\.moneyFailed \? null : this\.moneySummary\?\.balance \?\? 0\); \}/, 'dải đầu hộp chi tiết = cột Tổng');
  // Dev 2026-12-04: tiêu đề ngắt dòng có chủ ý «Tổng tiền / dịch vụ» — khoảng trắng KHÔNG ngắt (U+00A0) trong từng cụm.
  for (const [k, v] of [['colService', 'Tổng tiền dịch vụ'], ['colPaid', 'Tổng tiền đã thu'], ['colTotal', 'Tổng']]) assert.equal(tVi(`reservation.list.${k}`), v);
  assert.equal(u.ordererLine({ ordererFullName: 'A', bookingName: 'Đoàn B', ordererPhone: '0987' }), '0987 · Đoàn B');
});

test('«Lưu trú»: thuê ngày «01/12 → 31/12 · 30 đêm» (đêm = chênh phần ngày); thuê giờ «01/12 13:00 · 3 giờ» (làm tròn lên); thiếu ngày ⇒ null', () => {
  const day = u.stayParams({ arrival: '2026-12-01T14:00:00', departure: '2026-12-31T12:00:00', rentalType: 0 });
  assert.deepEqual(day, { key: 'reservation.list.stayDay', params: { from: '01/12', to: '31/12', n: 30 } });
  assert.equal(tVi(day.key).replace('{{from}}', '01/12').replace('{{to}}', '31/12').replace('{{n}}', '30'), '01/12 → 31/12 · 30 đêm');
  assert.deepEqual(u.stayParams({ arrival: '2026-12-01T13:00:00', departure: '2026-12-01T15:30:00', rentalType: 1 }), { key: 'reservation.list.stayHour', params: { from: '01/12 13:00', n: 3 } });
  assert.equal(u.stayParams({ arrival: null, departure: '2026-12-02T12:00:00', rentalType: 0 }), null);
});

test('Cột gộp chỉ hiện dòng phụ khi KHÁC tên; «Phòng · Khách»; tiền theo bộ định dạng LÕI (vi, dấu chấm); tham số Count chuẩn hoá như lượt tìm', () => {
  assert.equal(u.bookingNameLine({ ordererFullName: 'Nguyễn Văn A', bookingName: ' nguyễn  văn a ' }), null);
  assert.equal(u.bookingNameLine({ ordererFullName: 'Nguyễn Văn A', bookingName: 'Đoàn ABC' }), 'Đoàn ABC');
  assert.equal(u.partnerGroupLine({ partnerName: 'Khách lẻ', partnerGroupName: 'Khách lẻ' }), null);
  assert.equal(u.partnerGroupLine({ partnerName: 'Agoda', partnerGroupName: ' OTA ' }), 'OTA');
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
  assert.match(colOf('isVisitors'), /find: findBool\(\{ trueLabel: 'reservation\.list\.visitorsTrue', falseLabel: 'reservation\.list\.visitorsFalse' \}\)/);
  assert.match(colOf('partnerGroupName'), /findSelectApi\('api\/main\/Reservation\/SearchPartnerGroups', \{ value: 'id', label: 'name', param: 'partnerGroupId', multi: true \}\)/, 'Nhóm đối tác: cột riêng, chọn nhiều');
  assert.match(colOf('partnerName'), /findSelectApi\('api\/main\/Reservation\/SearchPartners', \{ value: 'id', label: 'name', param: 'partnerId', multi: true \}\)/, 'Đối tác chọn nhiều');
  for (const key of ['isVisitors', 'partnerGroupName']) assert.match(colOf(key), /hidden: true/, `${key}: ẩn nhưng giữ ô lọc cho «Tra cứu nâng cao»`);
  assert.match(colOf('arrival'), /label: 'reservation\.list\.colStay', width: '168px'[^\n]*find: findDateRange\(\{ compact: true \}\)/);
  assert.match(t, /this\.initStatusChips\(\{ param: 'shortcut', multi: true, highlightMulti: true, order: RESERVATION_SHORTCUTS\.map\(\(s\) => s\.id\) \},\s*\(\) => shortcutOptions\(\(key\) => this\.translate\.instant\(key\)\),\s*\(p\) => this\.service\.count\(this\.convertArrayParamsToString\(countQuery\(p\) as any\)\)\);/);
  assert.doesNotMatch(html(), /role="search"|onKeywordInput|applyKeyword/);
  assert.match(html(), /partnerGroupLine\(element\); as group/, 'dòng phụ «nhóm» ở cột Đối tác (#119)');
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
  for (const key of ['bookingStatusName', 'rentalType', 'ordererPhone']) assert.match(colOf(key), /hidden: true/, `${key}: cột ẩn có ô lọc cho trường nâng cao`);
  assert.match(colOf('bookingStatusName'), /param: 'bookingStatusId'/);
  assert.match(raw(BE, 'Application', 'ReservationService.Read.cs'), /predicate = SearchBuilder\.BuildPredicate<Reservation, ReservationSearchPagedCommand>\(command\);/);
  const cmd = raw(BE, 'Application', 'Command', 'ReservationSearchPagedCommand.cs');
  for (const prop of ['Keyword', 'RoomCode', 'GuestName', 'ArrivalFrom', 'DepartureTo', 'Shortcut']) assert.match(cmd, new RegExp(`\\[SearchIgnore\\]\\s*(?:\\[[^\\n]+\\]\\s*)*public [^\\n]* ${prop} \\{`), `${prop} trải bảng con ⇒ SearchIgnore`);
});

test('Bộ cột GỌN (decisions #119, thay bộ cột 2026-12-04): 6 cột hiện, cột đã gộp ẩn mặc định, bảng ≤ 1072 px vừa khổ 1366 (độ rộng THẬT bằng hàm lõi)', () => {
  const t = ts();
  const shown = [...t.matchAll(/col\('(\w+)', \{([\s\S]*?)\}\),\n/g)].filter((m) => !/hidden: true/.test(m[2])).map((m) => m[1]);
  assert.deepEqual(shown, ['bookingReference', 'status', 'ordererFullName', 'partnerName', 'arrival', 'totalAmount'], 'thứ tự cột hiện');
  assert.match(colOf('createdDate'), /label: 'reservation\.list\.colCreated', width: '105px', cell: cellCreatedDate\(\)/);
  assert.match(colOf('isArrivalToday'), /find: \{ type: 'select', items: \(\) => this\.todayOptions, isNumber: true, param: 'todayKind' \}/);
  for (const key of ['createdDate', 'isVisitors', 'partnerGroupName', 'isArrivalToday', 'serviceAmount', 'paidAmount', 'ordererPhone', 'bookingStatusName', 'rentalType', 'createdUser', 'note', 'updatedDate']) assert.match(colOf(key), /hidden: true/, `${key} ẩn mặc định`);
  assert.match(colOf('totalAmount'), /label: 'reservation\.grid\.colFolio', width: '216px', sortable: false, align: 'right'/);
  for (const gone of ['roomAmount', 'remainingAmount', 'roomCount', 'folioBalance']) assert.equal(colOf(gone), '', `${gone} đã bỏ`);
  let total = 50;
  for (const key of shown.filter((k) => k !== 'bookingReference')) total += Number(colOf(key).match(/width: '(\d+)px'/)[1]);
  total += parseInt(codeCol.codeColumnWidth({ width: '148px', codeLength: 13, cell: { type: 'text' } }), 10);
  total += parseInt(widths.actionColumnWidth({ key: 'action', width: widths.ACTION_COL_WIDTH, autoWidth: true }, { actions: [{ out: true }], label: '', headerButtons: 1 }), 10);
  assert.ok(total <= 1072, `tổng cột hiện ${total} px ≤ 1072 px (khung nội dung ở 1366 có menu trái)`);
  assert.equal([...t.matchAll(/out: true/g)].length, 1, 'MỘT nút ngoài trên dòng, không ⋮');
});

test('Dòng phụ của bộ cột gọn (#119): ngày đặt · Đến / Đi hôm nay · icon đoàn · nhóm đối tác · «DV · Đã thu» (Đã thu hiện số DƯƠNG); chữ hướng dẫn (?) ở reservation.helpBody', () => {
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
  assert.match(cellOf('bookingReference'), /'reservation\.list\.bookedAt' \| translate: \{ at: \(element\.createdDate \| date: 'dd\/MM HH:mm'\) \}/);
  const status = cellOf('status');
  assert.match(status, /<g-cell [^\n]*\(quickFilter\)="quickFilterByCol\(col, \$event\)"><\/g-cell>/);
  assert.match(status, /@if \(element\.isArrivalToday\) \{[^\n]*'reservation\.list\.badgeArrival'/);
  assert.match(status, /@if \(element\.isDepartureToday\) \{[^\n]*'reservation\.list\.badgeDeparture'/);
  assert.match(cellOf('ordererFullName'), /@if \(element\.isVisitors\) \{\s*<mat-icon [^>]*title=""[^>]*'reservation\.list\.visitorsTip'[^>]*>groups<\/mat-icon>/);
  assert.match(cellOf('partnerName'), /@if \(partnerGroupLine\(element\); as group\)/);
  const money = cellOf('totalAmount');
  assert.match(money, /'reservation\.list\.serviceTip' \| translate: \{ room: signedMoneyText\(element\.roomPostedAmount\) \}/);
  assert.match(money, /'reservation\.list\.paidTip' \| translate: \{ deposit: collectedText\(element\.depositAmount \?\? 0\), receivable: collectedText\(element\.receivableAmount \?\? 0\) \}/);
  assert.match(money, /'reservation\.list\.moneySubService' \| translate: \{ v: signedMoneyText\(element\.serviceAmount\) \}/);
  assert.match(money, /'reservation\.list\.moneySubPaid' \| translate: \{ v: collectedText\(element\.paidAmount\) \}/);
  for (const dict of [vi, en]) {
    for (const key of ['helpTitle', 'helpBody', 'grid.colFolio', 'list.bookedAt', 'list.moneySubService', 'list.moneySubPaid']) assert.ok(lookup(dict, `reservation.${key}`)?.trim(), key);
  }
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
  assert.deepEqual(config.Columns.filter((c) => ['ServiceAmount', 'PaidAmount', 'TotalAmount'].includes(c.PropertyName)).map((c) => c.Header), ['Tổng tiền dịch vụ', 'Tổng tiền đã thu', 'Tổng']);
});

test('i18n vi / en đủ khoá mới; DTO danh sách BE ↔ model FE', () => {
  const keys = ['colCreated', 'colVisitors', 'colStay', 'visitorsTip', 'visitorsTrue', 'visitorsFalse', 'stayDay', 'stayHour', 'roomsGuests', 'hourlyTip', 'balanceOwing', 'balanceCredit', 'badgeArrival', 'badgeDeparture',
    'primary.checkIn', 'primary.collect', 'primary.view', 'folio', 'export', 'keyword', 'keywordHint', 'keywordMin', 'roomCode', 'guestName', 'departure', 'tag.keyword', 'tag.roomCode', 'tag.guestName', 'tag.departure'];
  for (const dict of [vi, en]) for (const key of keys) assert.ok(lookup(dict, `reservation.list.${key}`)?.trim(), `list.${key}`);
  const dto = raw(BE, 'Application', 'DTO', 'ReservationDTO.cs');
  for (const [cs, fe] of [['bool IsArrivalToday', 'isArrivalToday'], ['bool IsDepartureToday', 'isDepartureToday'], ['string\\? StatusName', 'statusName'], ['decimal FolioBalance', 'folioBalance'], ['int RoomCount', 'roomCount']]) {
    assert.match(dto, new RegExp(`public ${cs} \\{ get; set; \\}`), cs);
    assert.match(raw(DIR, 'reservation.model.ts'), new RegExp(`${fe}\\?: `), fe);
  }
  assert.match(html(), /@if \(element\.isArrivalToday\) \{ <span class="g-badge g-badge--info">\{\{ 'reservation\.list\.badgeArrival' \| translate \}\}<\/span> \}/, 'nhãn «Đến hôm nay» dưới mã');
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
