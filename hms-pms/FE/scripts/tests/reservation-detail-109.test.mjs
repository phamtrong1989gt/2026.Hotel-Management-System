// =============================================================================
// reservation-detail-109.test.mjs — HỘP CHI TIẾT ĐƠN, đợt #109 (dev CHỐT 2026-12-05 — sửa sau review lần 4 đợt #108 + tab Thông tin đơn đầy đủ; Reservation decisions #109):
//   (1) HÀNH VI hàm thuần mới của `reservation.detail.util.ts`: dòng phụ Người đặt CHỈ SĐT / ẩn khi ẩn danh (W2), tự cuộn «hôm nay» chỉ khi mở / đổi trang / đổi lọc (mục 6),
//       các dòng tab Thông tin đơn (mục 11: ba nhóm, hàng theo điều kiện, ẩn danh, «Quá hạn», dòng lẻ cuối nhóm trải hàng, tên người dùng không «#id» cứng);
//   (2) NỐI DÂY (đọc chuỗi mã nguồn — không TestBed): W1 đặt lại typePx khi bỏ đo lưới, bindGrid ngắt observer cũ, lý do nạp ở từng lối gọi (mở / trang / lọc / ghi / Tải lại),
//       tab Thông tin đơn qua infoLines + hàng tiêu đề nhóm ct-info + pill trạng thái sẵn có, hết chuỗi cứng «P.» / «#id» / «T», ⓘ dùng được bằng bàn phím, Lịch sử không vẽ nhóm nút
//       trước phản hồi đầu + dòng giải thích có khoảng cách lõi, i18n vi / en đủ khoá.
//   Đột biến trên BẢN SAO: đặt `RESERVATION_FE_DIR` (thư mục module). Chạy: `node --test scripts/tests/reservation-detail-109.test.mjs`.
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from './_component-source.mjs';
import { join } from 'node:path';
import { APP, loadTs } from './_ts-loader.mjs';

const DIR = process.env.RESERVATION_FE_DIR || join(APP, 'features', 'main', 'reservation');
const raw = (...p) => readFileSync(join(...p), 'utf8');
const code = (text) => text.replace(/<!--[\s\S]*?-->/g, '').replace(/\/\*[\s\S]*?\*\//g, '').replace(/^\s*\/\/.*$/gm, '').replace(/\s\/\/.*$/gm, '');
const i18n = (lang) => JSON.parse(raw(DIR, 'i18n', `${lang}.json`));
const pick = (obj, key) => key.split('.').reduce((o, k) => (o && typeof o === 'object' ? o[k] : undefined), obj);
/** Hàm dịch giả: khoá + tham số (để so đúng khoá / tham số máy dùng). */
const t = (key, params) => (params ? `${key}${JSON.stringify(params)}` : key);
const stamp = (v) => (v ? `S(${v})` : null);

let u;
const cleanups = [];
before(async () => {
  const loaded = await loadTs(join(DIR, 'reservation.detail.util.ts'));
  u = loaded.mod;
  cleanups.push(loaded.cleanup);
});
after(() => cleanups.forEach((c) => c?.()));

/** Đơn mẫu: khách lẻ, không đoàn, không tạm giữ, chưa sửa. */
const base = () => ({
  bookingReference: 'BK-2026-00005', status: 1, partnerGroupName: 'Khách lẻ', partnerName: 'Khách lẻ', bookingStatusName: 'Điện thoại', onlineCode: null,
  rentalType: 0, paymentName: 'Tiền mặt', arrival: '2026-12-05T14:00:00', departure: '2026-12-07T12:00:00', isBreakfast: true, isVisitors: false, bookingName: null,
  colorVisitors: null, isHold: false, holdUntil: null, isHoldOverdue: false, autoMoveToMain: false,
  ordererFullName: 'Nguyễn Văn An', ordererPhone: '0901234567', ordererEmail: 'an@example.vn', ordererAnonymized: false,
  createdDate: '2026-12-04T09:00:00', createdUser: 7, createdUserObject: { displayName: 'Lễ tân 1' }, updatedDate: null, updatedUser: null, updatedUserObject: null, note: '  ',
});
const counts = { total: 4, adults: 6, childrens: 1, babies: 1 };
const labels = (lines) => lines.map((l) => l.header ? `#${l.header}` : l.label);
const line = (lines, label) => lines.find((l) => l.label === label);

// ───────────── (1) HÀNH VI ─────────────

test('W2: dòng phụ ô Người đặt CHỈ số điện thoại (bỏ email); đã ẩn danh ⇒ rỗng (không lộ SĐT)', () => {
  assert.equal(u.ordererBandSub(' 0901234567 ', false), '0901234567');
  assert.equal(u.ordererBandSub('0901234567', true), '', 'ẩn danh ⇒ không SĐT');
  assert.equal(u.ordererBandSub(null, false), '');
  assert.equal(u.ordererBandSub(undefined, undefined), '');
});

test('Mục 6: tự cuộn tới «hôm nay» CHỈ khi mở hộp / đổi trang / đổi lọc — nạp lại sau thao tác ghi hoặc «Tải lại» giữ vị trí', () => {
  assert.deepEqual(['open', 'page', 'filter', 'write', 'reload'].map((c) => u.autoScrollToday(c)), [true, true, true, false, false]);
});

test('Mục 11: ba nhóm theo thứ tự dev chốt (Đơn đặt phòng · Người đặt · Theo dõi) + Ghi chú hết hàng CUỐI; lặp dải đầu (11b), KHÔNG nhóm Tiền (11a)', () => {
  const lines = u.infoLines(base(), counts, { t, stamp });
  assert.deepEqual(labels(lines), [
    '#reservation.info.section.order',
    'reservation.bookingReference', 'reservation.status', 'reservation.partnerGroupName', 'reservation.partnerName', 'reservation.bookingStatusName', 'reservation.onlineCode',
    'reservation.rentalType', 'reservation.paymentName', 'reservation.info.arrival', 'reservation.info.departure', 'reservation.info.roomCount', 'reservation.info.guestCount',
    'reservation.info.breakfast', 'reservation.isVisitors', 'reservation.isHold',
    '#reservation.info.section.orderer', 'reservation.fullName', 'reservation.ordererPhone', 'reservation.ordererEmail',
    '#reservation.info.section.audit', 'reservation.createdDate', 'reservation.createdUser', 'reservation.info.updatedDate', 'reservation.info.updatedUser',
    'reservation.note',
  ]);
  assert.ok(!lines.some((l) => /money|planned|paid|balance|folio/i.test(l.label ?? l.header ?? '')), '11a: không nhóm / dòng Tiền');
  assert.equal(line(lines, 'reservation.status').kind, 'status', 'Trạng thái vẽ bằng pill sẵn có');
  assert.equal(line(lines, 'reservation.status').value, 1);
  assert.equal(line(lines, 'reservation.rentalType').value, 'reservation.rental.day', 'nhãn i18n sẵn có của RentalType');
  assert.equal(u.infoLines({ ...base(), rentalType: 1 }, counts, { t, stamp }).find((l) => l.label === 'reservation.rentalType').value, 'reservation.rental.hour');
  assert.equal(line(lines, 'reservation.info.arrival').value, 'S(2026-12-05T14:00:00)', 'dd/MM/yyyy HH:mm do màn định dạng');
  assert.equal(line(lines, 'reservation.info.roomCount').value, 4, 'CÙNG số dải đầu (GetRoomCounts.total)');
  assert.equal(line(lines, 'reservation.info.guestCount').value, 8, 'NL + TE + EB như dải đầu');
  assert.equal(line(lines, 'reservation.info.breakfast').value, 'reservation.yes');
  assert.equal(line(lines, 'reservation.isVisitors').value, 'reservation.no');
  assert.equal(line(lines, 'reservation.onlineCode').value, null, 'ô rỗng ⇒ null («—» của ct-info)');
  assert.ok(!lines.some((l) => 'full' in l), '#121: tab chia thẻ — không còn cờ trải hàng của bảng 2 cột');
  assert.deepEqual(lines.at(-1), { label: 'reservation.note', value: null }, 'Ghi chú cuối danh sách; chỉ khoảng trắng ⇒ «—»');
  const noCounts = u.infoLines(base(), null, { t, stamp });
  assert.equal(line(noCounts, 'reservation.info.roomCount').value, null, 'chưa có số đếm ⇒ «—»');
  assert.equal(line(noCounts, 'reservation.info.guestCount').value, null);
});

test('Mục 11: hàng THEO ĐIỀU KIỆN — đoàn ⇒ Tên đặt phòng + Màu đoàn (mã màu); tạm giữ ⇒ Giữ phòng đến (quá hạn ⇒ «· Quá hạn» warn); FOLIO chính chỉ khi bật', () => {
  const group = u.infoLines({ ...base(), isVisitors: true, bookingName: 'Đoàn A', colorVisitors: '#1E88E5' }, counts, { t, stamp });
  const iv = labels(group).indexOf('reservation.isVisitors');
  assert.deepEqual(labels(group).slice(iv + 1, iv + 3), ['reservation.bookingName', 'reservation.info.colorVisitors'], 'cặp Tên đặt phòng │ Màu đoàn ngay sau Bữa sáng │ Khách đoàn');
  assert.equal(line(group, 'reservation.info.colorVisitors').value, '#1E88E5', 'lõi chưa có ô hiện màu chỉ đọc ⇒ mã màu');
  assert.equal(line(group, 'reservation.info.colorVisitors').valueClass, 'g-text--mono');
  const hold = u.infoLines({ ...base(), isHold: true, holdUntil: '2026-12-05T18:00:00' }, counts, { t, stamp });
  assert.equal(line(hold, 'reservation.holdUntil').value, 'S(2026-12-05T18:00:00)');
  assert.equal(line(hold, 'reservation.holdUntil').valueClass, undefined, 'chưa quá hạn ⇒ không tông warn');
  assert.equal(labels(hold)[labels(hold).indexOf('reservation.isHold') + 1], 'reservation.holdUntil', 'Tạm giữ liền trước Giữ phòng đến');
  const overdue = u.infoLines({ ...base(), isHold: true, holdUntil: '2026-12-05T18:00:00', isHoldOverdue: true }, counts, { t, stamp });
  assert.equal(line(overdue, 'reservation.holdUntil').value, 'reservation.info.holdOverdue{"at":"S(2026-12-05T18:00:00)"}', 'IsHoldOverdue ⇒ nhãn «Quá hạn»');
  assert.equal(line(overdue, 'reservation.holdUntil').valueClass, 'g-text--warn');
  assert.equal(line(u.infoLines(base(), counts, { t, stamp }), 'reservation.holdUntil'), undefined, 'không tạm giữ ⇒ không hàng Giữ phòng đến');
  assert.equal(line(u.infoLines(base(), counts, { t, stamp }), 'reservation.bookingName'), undefined, 'không đoàn ⇒ không Tên đặt phòng');
  const auto = u.infoLines({ ...base(), isHold: true, holdUntil: '2026-12-05T18:00:00', autoMoveToMain: true }, counts, { t, stamp });
  assert.equal(line(auto, 'reservation.info.autoMoveToMain').value, 'reservation.yes');
  assert.equal(labels(auto)[labels(auto).indexOf('reservation.holdUntil') + 1], 'reservation.info.autoMoveToMain', 'dòng cuối nhóm Đơn đặt phòng');
  assert.equal(line(u.infoLines(base(), counts, { t, stamp }), 'reservation.info.autoMoveToMain'), undefined, 'tắt ⇒ không hàng');
});

test('Mục 11: người đặt ĐÃ ẨN DANH ⇒ MỘT dòng «Đã ẩn danh» (nhãn sẵn có band.anonymized), KHÔNG SĐT / email ở bất kỳ dòng nào', () => {
  const lines = u.infoLines({ ...base(), ordererAnonymized: true }, counts, { t, stamp });
  const start = labels(lines).indexOf('#reservation.info.section.orderer');
  assert.deepEqual(labels(lines).slice(start, start + 3), ['#reservation.info.section.orderer', 'reservation.fullName', '#reservation.info.section.audit']);
  assert.deepEqual(line(lines, 'reservation.fullName'), { label: 'reservation.fullName', value: 'reservation.band.anonymized', valueClass: 'g-text--muted' });
  const all = JSON.stringify(lines);
  assert.ok(!all.includes('0901234567') && !all.includes('an@example.vn') && !all.includes('Nguyễn Văn An'), 'không lộ SĐT / email / họ tên cũ');
});

test('Mục 11 + 9: Theo dõi — tên người từ displayName; thiếu tên ⇒ «—» (dev 2026-12-24, S1: không «Người dùng #id»); chưa sửa ⇒ Sửa lần cuối / Người sửa «—»', () => {
  // #110 C4: fixture «rác» THẬT — có updatedUser = 9 + đối tượng có TÊN nhưng updatedDate = null (chưa sửa) ⇒ bỏ gác «edited» thì Người sửa lộ «Thu ngân» (đột biến phải đỏ)
  const fresh = u.infoLines({ ...base(), updatedUser: 9, updatedUserObject: { displayName: 'Thu ngân' }, updatedDate: null }, counts, { t, stamp });
  assert.equal(line(fresh, 'reservation.createdDate').value, 'S(2026-12-04T09:00:00)');
  assert.equal(line(fresh, 'reservation.createdUser').value, 'Lễ tân 1');
  assert.equal(line(fresh, 'reservation.info.updatedDate').value, null);
  assert.equal(line(fresh, 'reservation.info.updatedUser').value, null, 'chưa sửa ⇒ «—» kể cả khi có updatedUser rác');
  const edited = u.infoLines({ ...base(), createdUserObject: null, updatedDate: '2026-12-05T08:00:00', updatedUser: 9, updatedUserObject: { displayName: '  ' } }, counts, { t, stamp });
  assert.equal(line(edited, 'reservation.createdUser').value, null, 'thiếu tên ⇒ «—», KHÔNG lộ Id nội bộ (S1)');
  assert.equal(line(edited, 'reservation.info.updatedDate').value, 'S(2026-12-05T08:00:00)');
  assert.equal(line(edited, 'reservation.info.updatedUser').value, null, 'tên chỉ khoảng trắng ⇒ «—»');
  assert.equal(u.userText(null), null, 'không đối tượng ⇒ «—»');
  assert.equal(u.userText({ displayName: ' Thu ngân ' }), 'Thu ngân');
  assert.equal(u.userText({ displayName: '' }), null);
});

// ───────────── (2) NỐI DÂY ─────────────

test('W1 + nit: bỏ đo lưới đặt lại CẢ typePx lẫn fillerPx (host mới ghi lại --rv-type-w); bindGrid ngắt observer cũ trước khi tạo mới', () => {
  const ts = code(raw(DIR, 'detail', 'reservation-detail.component.ts'));
  const unbind = ts.slice(ts.indexOf('\n  unbindGrid(): void {'), ts.indexOf('\n  }\n', ts.indexOf('\n  unbindGrid(): void {')));
  assert.match(unbind, /this\.fillerPx = 0;/);
  assert.match(unbind, /this\.typePx = GRID_LEFT_COLS\[3\]\.width;/, 'W1: cột Loại phòng không kẹt 116 px khi bảng dựng lại (Xoá lọc / Thử lại)');
  assert.match(ts, /private typePx: number = GRID_LEFT_COLS\[3\]\.width;/, 'cùng giá trị mặc định với khai báo');
  assert.match(ts, /this\.gridObserver\?\.disconnect\(\);\s*this\.gridObserver = new ResizeObserver\(\(\) => this\.fitGrid\(\)\);/, 'ngắt observer cũ trước khi tạo mới');
  assert.match(ts, /if \(host === this\.gridHost\) return;\s*this\.unbindGrid\(\);/, 'đổi host ⇒ bỏ đo host cũ');
});

test('W2: dải đầu dùng ordererBandSub (CHỈ SĐT, rỗng khi ẩn danh) — không còn ghép email', () => {
  const ts = code(raw(DIR, 'detail', 'reservation-detail.component.ts'));
  assert.match(ts, /get ordererSub\(\): string \{ return this\.reservation \? ordererBandSub\(this\.reservation\.ordererPhone, this\.reservation\.ordererAnonymized\) : ''; \}/);
  assert.ok(!/ordererEmail\]\.filter/.test(ts), 'không ghép SĐT · email');
  const html = code(raw(DIR, 'detail', 'reservation-detail.component.html'));
  assert.match(html, /@if \(ordererSub\) \{ <span class="rv-band__item g-num" \[attr\.title\]="ordererSub"><mat-icon class="pms-icon-inline" aria-hidden="true">call<\/mat-icon>\{\{ ordererSub \}\}<\/span> \}/, '#121: số điện thoại chữ thường (dev: không dùng chữ kiểu máy đánh chữ cho SĐT / giấy tờ / mã tham chiếu)');
  assert.ok(!/\bg-mono\b/.test(html), '#110 C4: không còn lớp g-mono');
});

test('Mục 6: lý do nạp ở từng lối gọi — mở hộp / đổi trang / đổi lọc cuộn tới hôm nay; sau thao tác ghi và «Tải lại» giữ vị trí cuộn; DT-14 vẫn chạy khi mở', () => {
  const ts = code(raw(DIR, 'detail', 'reservation-detail.component.ts'));
  assert.match(ts, /ngOnInit\(\): void \{[\s\S]*?this\.reload\('open'\);\s*\}/, 'mở hộp');
  assert.match(ts, /reload\(cause: GridLoadCause = 'reload'\): void \{\s*if \(this\.hotelChanged\) return;\s*const scrollToday = autoScrollToday\(this\.reservation \? cause : 'open'\);/, 'chưa có đơn ⇒ coi như mở hộp');
  assert.match(ts, /this\.applyRoomsPage\(page, r\.rooms, r\.grid, scrollToday\);/);
  assert.match(ts, /private changed\(\): void \{[\s\S]*?this\.reload\('write'\);\s*\}/, 'sau lệnh ghi');
  // #110 C4: bỏ tham số `withCounts` (mã chết — mọi lối gọi truyền false; số đếm của CẢ đơn nạp ở reload)
  assert.match(ts, /private loadRooms\(turn: unknown, page: number, cause: GridLoadCause\): void \{/, 'chữ ký không còn withCounts');
  assert.ok(!/withCounts/.test(ts), 'không còn nhánh / tham số withCounts');
  assert.match(code(raw(DIR, 'detail', 'reservation-price-edit.ts')), /private afterPriceWrite\(\): void \{[\s\S]*?this\.loadRooms\(turn, this\.roomsPage, 'write'\);/, 'sau lệnh giá');
  assert.match(ts, /page === this\.roomsPage\) return;\s*this\.loadRooms\(this\.roleContext\.currentDepartment, page, 'page'\);/, 'đổi trang');
  assert.match(ts, /this\.roomsPageSize = n;\s*this\.loadRooms\(this\.roleContext\.currentDepartment, 1, 'page'\);/, 'đổi cỡ trang');
  assert.equal((ts.match(/this\.loadRooms\(this\.roleContext\.currentDepartment, 1, 'filter'\);/g) ?? []).length, 4, 'chip · lọc trong cột · Tìm tên khách (#114b) · Xoá lọc');
  assert.equal((ts.match(/this\.loadRooms\(/g) ?? []).length, 7, 'đúng 7 lối gọi (trang · cỡ trang · chip · lọc cột · Tìm tên khách · Xoá lọc · sau lệnh giá) — lối mới phải khai lý do');
  assert.match(ts, /this\.applyRoomsPage\(page, r\.rooms, r\.grid, autoScrollToday\(cause\)\);/);
  assert.match(ts, /click: \(\) => this\.reload\(\) \}/, '«Tải lại» đầu hộp ⇒ mặc định reload (giữ vị trí)');
  const apply = ts.slice(ts.indexOf('private applyRoomsPage('), ts.indexOf('select(room: ReservationRoomDTO | null): void {'));
  assert.match(apply, /if \(scrollToday\) \{\s*this\.scrollPending = true;\s*if \(this\.gridFrame\) setTimeout\(\(\) => \{ this\.fitGrid\(\); this\.scrollToToday\(\); \}, 0\);\s*\} else if \(this\.gridFrame\) setTimeout\(\(\) => this\.fitGrid\(\), 0\);/);
  assert.equal((apply.match(/this\.scrollPending = true/g) ?? []).length, 1, 'chỉ đặt cờ cuộn trong nhánh scrollToday');
  assert.match(ts, /if \(host\) \{ this\.scrollPending = true; setTimeout\(\(\) => this\.bindGrid\(\), 0\); \}/, 'DT-14: host MỚI (mở hộp / bảng dựng lại) ⇒ cuộn tới hôm nay');
});

test('Mục 11 → #121: tab Thông tin đơn = infoLines → chia THẺ (infoColumns), mỗi thẻ một ct-info; Trạng thái = cellPill(RESERVATION_STATUS_PILL) sẵn có; số đếm về ⇒ dựng lại', () => {
  const ts = code(raw(DIR, 'detail', 'reservation-detail.component.ts'));
  assert.match(ts, /const INFO_STATUS_CELL = cellPill\(RESERVATION_STATUS_PILL\);/, 'CÙNG builder với cột Trạng thái danh sách');
  assert.match(ts, /import \{ cellPill \} from '@ui\/base\/base-main-module\.component';/);
  const build = ts.slice(ts.indexOf('private buildInfo(): void {'), ts.indexOf('\n  }\n', ts.indexOf('private buildInfo(): void {')));
  assert.match(build, /const lines = infoLines\(dto, this\.counts, \{\s*t: \(key, params\) => this\.translate\.instant\(key, params\),\s*stamp: \(value\) => \(value \? formatDateTime\(value, 'dd\/MM\/yyyy HH:mm'\) \|\| null : null\),\s*\}\);/);
  assert.match(build, /\.\.\.\(l\.kind === 'status' \? \{ cell: INFO_STATUS_CELL \} : \{\}\)/);
  assert.match(build, /\.\.\.\(l\.valueClass \? \{ valueClass: l\.valueClass \} : \{\}\)/);
  // #110 C4: nhánh đếm lại ở loadRooms là mã chết (đã bỏ) — số đếm CHỈ về ở reload, dựng Thông tin đơn SAU khi có số đếm
  assert.equal((ts.match(/this\.counts = this\.responseAdapter\.payload<ReservationRoomCountsDTO>/g) ?? []).length, 1, 'MỘT nơi gán số đếm (reload)');
  assert.match(ts, /this\.buildRoomChips\(\); \}\s*this\.buildInfo\(\);\s*if \(!this\.hotelChanged\) this\.applyRoomsPage/, 'reload: dựng SAU khi có số đếm');
  const html = code(raw(DIR, 'detail', 'reservation-detail.component.html'));
  const tab = html.slice(html.indexOf('<ng-template gTab="info">'), html.indexOf('</ng-template>', html.indexOf('<ng-template gTab="info">')));
  assert.match(tab, /<ct-info \[options\]="box\.options" layout="inline" labelWidth="148px" gap="xs" \/>/);
  assert.match(build, /this\.infoBoxes = infoColumns\(lines\)\.map\(/, 'chia thẻ bằng hàm thuần, nội dung vẫn từ infoLines');
  assert.ok(!/::ng-deep \.ct-info|::ng-deep \.detail-section/.test(ts), 'không ::ng-deep mới cho tiêu đề nhóm');
});

test('Nit #109: hết chuỗi cứng «P.» / «#id» / «T<trang>» ở hộp chi tiết, tab Lịch sử, tab Giao dịch (khoá i18n reservation.label.*)', () => {
  const ts = code(raw(DIR, 'detail', 'reservation-detail.component.ts'));
  const html = code(raw(DIR, 'detail', 'reservation-detail.component.html'));
  const hist = code(raw(DIR, 'detail', 'reservation-history-tab.component.ts'));
  const pay = code(raw(DIR, 'detail', 'reservation-transactions-tab.component.ts'));
  for (const [name, src] of [['detail.ts', ts], ['detail.html', html], ['history-tab.ts', hist], ['transactions-tab.ts', pay]]) {
    assert.ok(!/'P\.' \+|`P\.\$\{|`#\$\{|'#' \+|`T\$\{/.test(src), `${name}: không còn chuỗi cứng`);
  }
  assert.match(ts, /roomCodeText\(code: string\): string \{ return this\.translate\.instant\('reservation\.label\.room', \{ code \}\); \}/);
  assert.match(ts, /if \(code\) return this\.roomCodeText\(code\);[\s\S]*?return unassignedRoomText\(\(k, p\) => this\.translate\.instant\(k, p\), typeName, roomOrdinal\(this\.knownRooms\.keys\(\), rid\)\);/, 'chưa xếp ⇒ «Chưa xếp · loại · số thứ tự» (S1, dev 2026-12-24)');
  assert.match(html, /room\.roomCode \? roomCodeText\(room\.roomCode\) : \('reservation\.grid\.unassigned' \| translate\)/, 'tiêu đề bảng điều khiển');
  assert.match(hist, /value: \(r\) => userText\(r\.createdUserObject\) \?\? '—'/);
  assert.match(pay, /this\.translate\.instant\(page === TX_CANCELLED_PAGE \? 'reservation\.tx\.cancelled' : 'reservation\.tx\.page', \{ n: page \}\)/);
});

test('Nit #109: ⓘ (Số dư Folio, đơn vị giá ở chân lưới) dùng được bằng bàn phím — khuôn lõi doc-v3: tabindex 0 + role button + aria-label + Enter / bấm bật tooltip', () => {
  const html = code(raw(DIR, 'detail', 'reservation-detail.component.html'));
  const all = [...html.matchAll(/<mat-icon[^>]*>info<\/mat-icon>/g)].map((m) => m[0]);
  const icons = all.filter((icon) => !icon.includes('aria-hidden="true"'));   // ⓘ BẤM ĐƯỢC (icon trang trí của câu gợi ý máy chủ — #121 — không tính)
  assert.equal(icons.length, 1, 'một ⓘ (Số dư Folio) — đơn vị giá ở chân lưới nay là NHÃN có tooltip (dev CHỐT 2026-12-11)');
  assert.equal(all.length - icons.length, 1, 'đúng MỘT icon info trang trí (câu gợi ý của máy chủ dưới thẻ khách)');
  assert.match(html, /<li class="g-meta-list__row"><mat-icon aria-hidden="true">info<\/mat-icon>/, 'icon trang trí nằm ở dòng gợi ý, đi kèm chữ');
  const unit = /<span class="g-badge" #\w+="matTooltip"[^>]*>/.exec(html)?.[0] ?? '';
  assert.ok(unit.includes("'reservation.grid.legend.unit' | translate"), 'nhãn đơn vị giá giải nghĩa đầy đủ ở tooltip');
  for (const icon of [...icons, unit]) {
    const ref = /#(\w+)="matTooltip"/.exec(icon)?.[1];
    assert.ok(ref, 'có tham chiếu tooltip');
    assert.match(icon, /tabindex="0" role="button"/);
    assert.match(icon, /\[attr\.aria-label\]="'reservation\.(band\.balanceTip|grid\.legend\.unit)' \| translate"/);
    assert.ok(icon.includes(`(click)="${ref}.toggle()"`) && icon.includes(`(keydown.enter)="${ref}.toggle()"`), 'bấm / Enter bật tooltip');
  }
});

test('Nit #109: tab Lịch sử KHÔNG vẽ nhóm nút loại / dòng giải thích trước phản hồi đầu (hết nháy 5 nút rồi co); dòng giải thích cách bộ lọc bằng lớp khoảng cách lõi', () => {
  const ts = code(raw(DIR, 'detail', 'reservation-history-tab.component.ts'));
  assert.match(ts, /private kindsKnown = false;/);
  assert.match(ts, /const kinds = this\.kindsKnown \? historyKindOptions\(this\.allowedKinds, HISTORY_KINDS\) : \[\];/);
  assert.match(ts, /this\.hiddenByRole = this\.kindsKnown && historyHiddenByRole\(this\.allowedKinds\);/);
  assert.match(ts, /if \(!more \|\| page\.allowedKinds\) \{ if \(page\.allowedKinds\) this\.allowedKinds = page\.allowedKinds; this\.kindsKnown = true; this\.buildKinds\(\); \}/, 'phản hồi đầu ⇒ mới vẽ');
  assert.ok(!/!this\.kindOptions\.length\) this\.buildKinds\(\)/.test(ts), 'ngOnChanges không còn dựng 5 nút mặc định');
  const html = code(raw(DIR, 'detail', 'reservation-history-tab.component.html'));
  assert.match(html, /<span class="g-text--xs g-text--muted g-mt-2 g-mb-2">\{\{ 'reservation\.history\.hiddenByRole' \| translate \}\}<\/span>/, 'lớp lõi --g-space-2, không px tự chế');
});

test('i18n #109: mọi khoá nhãn / tiêu đề của infoLines + reservation.label.* có ở CẢ vi + en; bỏ info.created / info.updated (dòng g-audit-line đã bỏ)', () => {
  const util = raw(DIR, 'reservation.detail.util.ts');
  const body = util.slice(util.indexOf('export function infoLines('));
  const keys = [...new Set([...body.matchAll(/'(reservation\.[\w.]+)'/g)].map((m) => m[1]))];
  assert.ok(keys.length >= 30, `đọc được khoá (${keys.length})`);
  for (const lang of ['vi', 'en']) {
    const root = i18n(lang);
    for (const k of [...keys, 'reservation.label.room', 'reservation.label.roomRef']) assert.ok(String(pick(root, k) ?? '').trim(), `${lang}: ${k}`);
    assert.equal(pick(root, 'reservation.label.user'), undefined, `${lang}: bỏ «Người dùng #id» (S1, dev 2026-12-24)`);
    assert.equal(pick(root, 'reservation.label.roomTypeRef'), undefined, `${lang}: bỏ «Loại phòng #id» (S1)`);
    assert.equal(pick(root, 'reservation.info.created'), undefined, `${lang}: bỏ info.created`);
    assert.equal(pick(root, 'reservation.info.updated'), undefined, `${lang}: bỏ info.updated`);
    assert.match(pick(root, 'reservation.label.roomRef'), /\{\{type\}\}[\s\S]*\{\{no\}\}/, `${lang}: «Chưa xếp · {{type}} · {{no}}» — không Id`);
    assert.doesNotMatch(pick(root, 'reservation.label.roomRef'), /\{\{id\}\}|#/, `${lang}: roomRef không Id`);
    assert.match(pick(root, 'reservation.info.holdOverdue'), /\{\{at\}\}/);
  }
  const vi = i18n('vi').reservation;
  assert.deepEqual(vi.info.section, { order: 'Đơn đặt phòng', orderer: 'Người đặt', audit: 'Theo dõi' });
  assert.equal(vi.label.room, 'P.{{code}}', 'chữ hiện không đổi');
  assert.equal(i18n('vi').reservation.tx.page, 'Trang {{n}}');
  assert.equal(vi.info.holdOverdue, '{{at}} · Quá hạn');
});
