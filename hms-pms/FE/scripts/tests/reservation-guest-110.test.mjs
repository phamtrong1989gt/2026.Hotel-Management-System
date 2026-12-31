// =============================================================================
// reservation-guest-110.test.mjs — đợt #110 (dev CHỐT 2026-12-05; Reservation decisions #110): sửa sau review lần 5 (C1–C4) + hộp «Khách cũ» / «Khách mới» (ui-design-guest.md G-1…G-14).
//   (1) HÀNH VI hàm thuần: tự điền Loại giấy tờ (G-9 — autoIdType / idDocTypeOf), khoá gợi ý hồ sơ (G-10 — guestHitKey), điền sẵn người đặt theo ĐƠN (G-11 — orderHasNoGuests),
//       tab Thông tin đơn ẩn «Tên đặt phòng» khi người đặt đã ẩn danh (C2), nhãn phòng qua i18n (C4);
//   (2) NỐI DÂY (đọc chuỗi mã nguồn — không TestBed): không còn URL `api/…` TƯƠNG ĐỐI cấp cho ô tìm của lõi (A1 — B-1 / B-1b), g-errors-inline + lỗi Giới tính + lỗi máy chủ đúng ô / cuối thân
//       (A2), ô tìm + «Khách mới» + dải «Giờ vào» (A3), hai nhóm + gợi ý g-popover (A4), điền sẵn theo đơn (A5), ô danh sách cắt chữ CÓ tooltip (C1), nit C4, i18n vi / en đủ khoá.
//   Đột biến trên BẢN SAO: đặt `RESERVATION_FE_DIR` / `ROOM_PLAN_DIR`. Chạy: `node --test scripts/tests/reservation-guest-110.test.mjs`.
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { readdirSync, statSync } from 'node:fs';
import { readFileSync } from './_component-source.mjs';
import { join } from 'node:path';
import { APP, loadTs } from './_ts-loader.mjs';

const DIR = process.env.RESERVATION_FE_DIR || join(APP, 'features', 'main', 'reservation');
const RP = process.env.ROOM_PLAN_DIR || join(APP, 'features', 'main', 'room-plan');
const raw = (...p) => readFileSync(join(...p), 'utf8');
const code = (text) => text.replace(/<!--[\s\S]*?-->/g, '').replace(/\/\*[\s\S]*?\*\//g, '').replace(/^\s*\/\/.*$/gm, '').replace(/\s\/\/.*$/gm, '');
const i18n = (lang) => JSON.parse(raw(DIR, 'i18n', `${lang}.json`));
const pick = (obj, key) => key.split('.').reduce((o, k) => (o && typeof o === 'object' ? o[k] : undefined), obj);
const t = (key, params) => (params ? `${key}${JSON.stringify(params)}` : key);
const stamp = (v) => (v ? `S(${v})` : null);
const files = (dir) => readdirSync(dir).flatMap((f) => (statSync(join(dir, f)).isDirectory() ? files(join(dir, f)) : [join(dir, f)]));

let sat;
let det;
const cleanups = [];
before(async () => {
  for (const [name, set] of [['reservation.satellite.util.ts', (m) => { sat = m; }], ['reservation.detail.util.ts', (m) => { det = m; }]]) {
    const loaded = await loadTs(join(DIR, name));
    set(loaded.mod);
    cleanups.push(loaded.cleanup);
  }
});
after(() => cleanups.forEach((c) => c?.()));

// ───────────── (1) HÀNH VI ─────────────

test('G-9: Loại giấy tờ tự điền — VN + 12 số ⇒ CCCD (0), VN + 9 số ⇒ CMND (1), quốc tịch khác ⇒ Hộ chiếu (2), không khớp / thiếu ⇒ null; bỏ khoảng trắng / gạch trước khi đếm', () => {
  const VN = 237;
  assert.equal(sat.autoIdType(VN, VN, '079123456789'), 0);
  assert.equal(sat.autoIdType(String(VN), VN, '079 123-456 789'), 0, 'chuỗi số có cách / gạch như ô idNumber của lõi');
  assert.equal(sat.autoIdType(VN, VN, '123456789'), 1);
  assert.equal(sat.autoIdType(VN, VN, '12345678'), null, '8 số ⇒ để trống (vẫn lỗi «Hãy chọn loại giấy tờ»)');
  assert.equal(sat.autoIdType(VN, VN, 'B1234567'), null, 'VN có chữ ⇒ không đoán');
  assert.equal(sat.autoIdType(12, VN, 'B1234567'), 2, 'nước ngoài ⇒ Hộ chiếu');
  assert.equal(sat.autoIdType(null, VN, '079123456789'), null, 'chưa chọn quốc tịch ⇒ không đoán');
  assert.equal(sat.autoIdType(VN, null, '079123456789'), null, 'không biết Id Việt Nam ⇒ không đoán');
  assert.equal(sat.autoIdType(VN, VN, '   '), null);
  assert.deepEqual([0, 1, 2, 3, 9, '2', null, 7].map((x) => sat.idDocTypeOf(x)), ['CitizenId', 'IdentityCard', 'Passport', 'DrivingLicense', 'Other', 'Passport', null, null]);
});

test('G-10: khoá gợi ý hồ sơ — Số giấy tờ ≥ 4 ▸ SĐT ≥ 4 chữ số ▸ Họ tên ≥ 2; không đủ ⇒ null (không gọi máy chủ)', () => {
  assert.equal(sat.guestHitKey('0791 2345', '0901234567', 'An'), '07912345', 'Số giấy tờ ưu tiên, bỏ khoảng trắng');
  assert.equal(sat.guestHitKey('079', ' 0901 234 ', 'An'), '0901 234', 'Số ngắn ⇒ SĐT');
  assert.equal(sat.guestHitKey('', '090', ' Nguyễn '), 'Nguyễn', 'SĐT < 4 chữ số ⇒ Họ tên');
  assert.equal(sat.guestHitKey(null, null, 'A'), null);
  assert.equal(sat.guestHitKey('x'.repeat(150), null, null).length, 100, 'cắt 100 ký tự (MaxKeywordLength)');
});

test('G-11 (đúng R-06-09-14): điền sẵn người đặt CHỈ khi CẢ ĐƠN chưa có khách — không theo phòng', () => {
  assert.equal(sat.orderHasNoGuests({ total: 4, noGuest: 4 }, [{ guestCount: 0 }], []), true, 'cả đơn 4 phòng chưa khách');
  assert.equal(sat.orderHasNoGuests({ total: 4, noGuest: 3 }, [{ guestCount: 0 }], []), false, 'phòng KHÁC đã có khách ⇒ không điền (trước: điền vì phòng đang chọn trống — B-6)');
  assert.equal(sat.orderHasNoGuests({ total: 4, noGuest: 4 }, [{ guestCount: 0 }, { guestCount: 2 }], []), false, 'dòng đã nạp mới hơn số đếm');
  assert.equal(sat.orderHasNoGuests({ total: 4, noGuest: 4 }, [], [{ id: 1 }]), false, 'phòng đang chọn đã có khách');
  assert.equal(sat.orderHasNoGuests(null, [{ guestCount: 0 }], null), true, 'chưa có số đếm ⇒ theo dòng đã nạp');
});

test('C2: người đặt ĐÃ ẨN DANH + đơn đoàn (Tên đặt phòng = họ tên người đặt) ⇒ tab Thông tin đơn KHÔNG có dòng Tên đặt phòng, không lộ họ tên', () => {
  const dto = {
    bookingReference: 'BK-2026-00009', status: 1, partnerGroupName: 'Khách lẻ', partnerName: 'Khách lẻ', bookingStatusName: null, onlineCode: null, rentalType: 0, paymentName: null,
    arrival: null, departure: null, isBreakfast: false, isVisitors: true, bookingName: 'Nguyễn Văn An', colorVisitors: '#1E88E5', isHold: false, holdUntil: null, isHoldOverdue: false,
    autoMoveToMain: false, ordererFullName: 'Nguyễn Văn An', ordererPhone: '0901234567', ordererEmail: null, ordererAnonymized: true,
    createdDate: null, createdUser: null, createdUserObject: null, updatedDate: null, updatedUser: null, updatedUserObject: null, note: null,
  };
  const lines = det.infoLines(dto, null, { t, stamp });
  assert.ok(!lines.some((l) => l.label === 'reservation.bookingName'), 'ẩn danh ⇒ bỏ dòng Tên đặt phòng');
  assert.ok(lines.some((l) => l.label === 'reservation.info.colorVisitors'), 'Màu đoàn vẫn hiện (không phải dữ liệu cá nhân)');
  assert.ok(!JSON.stringify(lines).includes('Nguyễn Văn An'), 'không lộ họ tên người đặt qua Tên đặt phòng');
  const open = det.infoLines({ ...dto, ordererAnonymized: false }, null, { t, stamp });
  assert.equal(open.find((l) => l.label === 'reservation.bookingName')?.value, 'Nguyễn Văn An', 'chưa ẩn danh ⇒ giữ dòng');
});

// ───────────── (2) NỐI DÂY ─────────────

test('A1 (B-1 / B-1b): KHÔNG còn URL `api/…` TƯƠNG ĐỐI cấp cho ô tìm của lõi (ct-select-for-api / ct-field select-api) ở Reservation + RoomPlan; service trả URL TUYỆT ĐỐI', () => {
  for (const f of [...files(DIR), ...files(RP)].filter((x) => /\.(ts|html)$/.test(x))) {
    const text = code(readFileSync(f, 'utf8'));
    assert.ok(!/apiUrl="api\//.test(text) && !/\[(?:dataSource|apiUrl)\]="'api\//.test(text), `${f}: apiUrl / dataSource chữ cứng tương đối`);
    // chuỗi 'api/main/…' chỉ được nằm trong findSelectApi(…) (ô LỌC lưới — g-cell-find của lõi TỰ nối serverAPI) hoặc ngay sau `serverAPI + ` (gốc URL của service)
    for (const m of text.matchAll(/['"`]\/?api\/main\//g)) {
      assert.match(text.slice(Math.max(0, m.index - 20), m.index), /(findSelectApi\(|serverAPI \+ )$/, `${f}: đường tương đối ngoài findSelectApi / serverAPI ở ${m.index}`);
    }
  }
  const svc = code(raw(DIR, 'reservation.service.ts'));
  for (const [getter, path] of [['partnerSearchUrl', 'SearchPartners'], ['partnerGroupSearchUrl', 'SearchPartnerGroups'], ['guestSearchUrl', 'SearchGuestCustomers']]) {
    assert.match(svc, new RegExp(`get ${getter}\\(\\): string \\{ return \`\\$\\{this\\.url\\}/${path}\`; \\}`), `${getter} = this.url (serverAPI + /api/main/Reservation)`);
  }
  assert.match(svc, /super\(http, appCommon, appClientSettings\.settings\.serverAPI \+ '\/api\/main\/Reservation'\);/);
  const guestHtml = code(raw(DIR, 'guest', 'reservation-guest-form.component.html'));
  assert.match(guestHtml, /<ct-select-for-api data-field="customerId" \[dataSource\]="guestSearchUrl"/);
  assert.match(code(raw(DIR, 'guest', 'reservation-guest-form.component.ts')), /get guestSearchUrl\(\): string \{ return this\.service\.guestSearchUrl; \}/);
  // A-243: từ khoá hai ô tìm khách có thể là số giấy tờ ⇒ chỉ đi trong thân POST; máy chủ không còn đường GET
  assert.match(guestHtml, /\[dataSource\]="guestSearchUrl"[^>]*searchMethod="post"/, 'ô «Khách cũ» tìm bằng POST');
  assert.match(svc, /this\.http\.post<[^(]*\(this\.url \+ '\/SearchCustomers', \{ key \}\)/, 'gợi ý khách ở form tạo đơn gửi thân lệnh');
  const controller = raw(APP, '..', '..', '..', 'BE', 'Modules', 'App.Modules.PMS', 'Controllers', 'ReservationController.cs');
  for (const action of ['SearchCustomers', 'SearchGuestCustomers']) assert.ok(controller.includes('[HttpPost("' + action + '")]') && !controller.includes('[HttpGet("' + action + '")]'), action + ' chỉ nhận POST');
  assert.match(code(raw(DIR, 'create', 'reservation-create-form.component.ts')), /get groupApiUrl\(\): string \{ return this\.service\.partnerGroupSearchUrl; \}/);
  assert.match(code(raw(RP, 'create', 'room-plan-create.component.html')), /\[dataSource\]="partnerApiUrl"/);
});

test('#133: gợi ý hồ sơ của «Khách mới» gửi từ khoá (số giấy tờ) trong thân POST, không lên URL', () => {
  const svc = code(raw(DIR, 'reservation.service.ts'));
  const method = svc.slice(svc.indexOf('searchGuestCustomers(key: string)'));
  const body = method.slice(0, method.indexOf('\n  }'));
  assert.match(body, /this\.http\.post<[^(]*>\(this\.guestSearchUrl, \{ key \}\)/);
  assert.doesNotMatch(body, /http\.get|getHeaders|\?key=/);
});

test('A2 (G-2 · G-3→#112 · G-4): g-errors-inline cả 4 chế độ; Giới tính là Ô CHỌN (lỗi dưới ô do lõi vẽ — #112 thay dòng cảnh báo G-3); lỗi máy chủ có field ⇒ placeServerFieldError đúng ô, không field ⇒ g-note CUỐI thân', () => {
  const html = code(raw(DIR, 'guest', 'reservation-guest-form.component.html'));
  const ts = code(raw(DIR, 'guest', 'reservation-guest-form.component.ts'));
  assert.match(html, /<form \[formGroup\]="form" class="body-modal g-w-100 g-errors-inline"/, 'MỘT form cho cả 4 chế độ mang g-errors-inline');
  // #112 (dev 2026-12-05): nhóm nút ẩn nhãn + dòng cảnh báo tay (G-3) THAY bằng ô chọn bắt buộc — chi tiết ở reservation-guest-112.test.mjs
  assert.match(html, /<ct-field data-field="sex" type="select" \[options\]="controlOptions\.sex" \[dataSource\]="sexOptions"/);
  assert.ok(!/sexError|g-field__note--warn|type="choice"/.test(html + ts), '#112: không còn nhóm nút / dòng cảnh báo tay của Giới tính');
  assert.match(ts, /if \(kind === 'field' && placeServerFieldError\(this\.form, sent\.outcome\.field, message\)\) \{/, 'lỗi có field ⇒ đúng ô');
  assert.ok(!/topNote/.test(ts + html), 'không còn hộp lỗi ĐẦU thân');
  const tail = html.slice(html.lastIndexOf('@if (serverNote)'), html.indexOf('</form>'));
  assert.match(tail, /^@if \(serverNote\) \{\s*<div class="g-note"[^>]*role="alert" data-slot="server-note">/, 'dải lỗi không thuộc ô nằm CUỐI thân (ngay trước </form>)');
  assert.match(raw(DIR, 'guest', 'reservation-guest-form.component.html'), /<!-- NOFIELD-OK: G-4/);
});

test('A3 (G-5 · G-6 · G-7 · G-12): ô tìm ghi đúng tìm theo gì + ô đóng «Chọn khách»; «Khách mới» ở chân ⇒ đóng hộp GUEST_OPEN_NEW, hộp đơn mở Khách mới cùng phòng; dải «Giờ vào», bỏ ⓘ pickTime', () => {
  const html = code(raw(DIR, 'guest', 'reservation-guest-form.component.html'));
  const ts = code(raw(DIR, 'guest', 'reservation-guest-form.component.ts'));
  assert.match(html, /placeholder="reservation\.guest\.choose" placeholderLabel="reservation\.guest\.hint\.searchPanel"/);
  assert.match(html, /\[selectedValue\]="form\.get\('customerId'\)\?\.value" \[errorText\]="customerError" \(valueChange\)="onCustomerPicked\(\$event\)"/);
  assert.ok(!/pickTime/.test(html + ts), 'bỏ ⓘ «giờ vào» treo ở ô Khách (G-7)');
  assert.match(html, /@if \(mode === 'pick'\) \{\s*<g-button type="outlined" shape="pill" icon="person_add" \[disabled\]="busy" \(click\)="switchToNew\(\)">/);
  assert.match(ts, /export const GUEST_OPEN_NEW = 'openNewGuest';/);
  assert.match(ts, /switchToNew\(\): void \{\s*if \(this\.busy\) return;\s*this\.close\(GUEST_OPEN_NEW\);/);
  const detail = code(raw(DIR, 'detail', 'reservation-detail.component.ts'));
  assert.match(detail, /if \(mode === 'pick'\) ref\.afterClosed\(\)\.subscribe\(\(result\) => \{ if \(result === GUEST_OPEN_NEW && this\.selected\?\.id === room\.id\) this\.guestDialog\('new'\); \}\);/);
  // đợt 3 (#124): dải ô ở đầu hộp — hành vi của từng ô chạy thật ở reservation-dot3.test.mjs
  assert.match(ts, /return \[room, bandCell\(t\('reservation\.ctx\.plannedIn'\), checkedIn \? t\('reservation\.ctx\.inOnAdd'\) : BAND_FORMAT\.stamp\(r\.checkInTime\)\)\];/);
  assert.match(ts, /t\(checkedIn \? 'reservation\.ctx\.staying' : 'reservation\.ctx\.guests', \{ n: staying \}\)/, 'Đã đặt ghi «n khách», Đang ở «n khách đang ở»');
  for (const [lang, verb] of [['vi', 'Thêm'], ['en', 'Add']]) {
    const j = i18n(lang);
    assert.equal(pick(j, 'reservation.guest.titleShort.pick'), `${verb} ${pick(j, 'reservation.panel.guestOld').toLowerCase()}`, `${lang}: G-12 tiêu đề theo chữ nút «Khách cũ»`);
  }
});

test('A4 (G-8 · G-9 · G-10 · G-13): hai nhóm «Khách» / «Thông tin thêm» theo thứ tự đọc; Số giấy tờ kind=idNumber; gợi ý «Khách có hồ sơ» bằng g-popover ⇒ bước hồ sơ trùng sẵn có', () => {
  const html = code(raw(DIR, 'guest', 'reservation-guest-form.component.html'));
  const ts = code(raw(DIR, 'guest', 'reservation-guest-form.component.ts'));
  const order = ['data-field="fullName"', 'data-field="sex"', 'data-field="nationalityId"', 'data-field="identificationCard"', 'data-field="identificationType"', 'data-field="birthday"',
    'data-field="phone"', 'data-field="email"', 'data-section="more"', 'data-field="address"', 'data-field="guestClassId"', 'data-field="note"', 'controlOptions.grantConsent'];
  const at = order.map((s) => html.indexOf(s));
  assert.ok(at.every((x, i) => x > 0 && (i === 0 || x > at[i - 1])), `thứ tự đọc G-8: ${at.join(',')}`);
  assert.equal((html.match(/<section class="g-card g-fg pms-card-raised" data-section="(guest|more)">/g) ?? []).length, 2, 'đúng HAI nhóm (thẻ — đợt 3 #124)');
  // #112: bảng ô theo chế độ chuyển sang hàm thuần guest/reservation-guest.util.ts (GUEST_MODE_FIELDS)
  assert.match(code(raw(DIR, 'guest', 'reservation-guest.util.ts')), /new: \['fullName', 'sex', 'nationalityId', 'identificationCard', 'identificationType', 'birthday', 'phone', 'email', 'address', 'guestClassId', 'note'\]/, 'Tab = thứ tự đọc');
  assert.match(html, /<ct-field data-field="identificationCard" \[options\]="controlOptions\.identificationCard" kind="idNumber" \[idType\]="idDocType" \/>/);
  assert.match(ts, /identificationType: \(\) => \{ this\.idTypeAuto = false; \}/, 'G-9: chọn tay ⇒ không đè');
  assert.match(ts, /if \(empty \|\| this\.idTypeAuto\) \{[\s\S]*?autoIdType\(v\.nationalityId, defaultNationalityId\(this\.nationalityOptions\), v\.identificationCard\)/);
  assert.match(html, /\[class\.is-invisible\]="!hits\.length" \[disabled\]="!hits\.length"\s*\[gPopover\]="hitsPanel"/, 'G-10: chỗ LUÔN giữ, bảng nổi g-popover như Tạo đơn');
  assert.match(html, /\(click\)="pickHit\(c\); popover\.close\(\)"/);
  assert.match(ts, /pickHit\(hit: ReservationGuestCustomerOption\): void \{[\s\S]*?this\.outcome = 'Hit';[\s\S]*?this\.form\.get\('candidateId'\)\?\.setValue\(hit\.id, \{ emitEvent: false \}\);\s*this\.step = 'duplicate';/);
  assert.match(ts, /debounceTime\(350\),\s*distinctUntilChanged\(\),\s*switchMap\(\(key\) => \(key \? this\.service\.searchGuestCustomers\(key\)/);
  assert.match(code(raw(DIR, 'context-band', 'reservation-context-band.component.ts')), /host: \{ class: 'g-stack' \}/, 'G-13: host khối ⇒ lề 24 của .body-modal > * có tác dụng');
});

test('A5 (G-11): hộp đơn điền sẵn người đặt theo ĐƠN (orderHasNoGuests), không theo phòng; thẻ «Khách» báo «Điền sẵn từ người đặt»', () => {
  const detail = code(raw(DIR, 'detail', 'reservation-detail.component.ts'));
  assert.match(detail, /const none = orderHasNoGuests\(this\.counts, this\.rooms, this\.guests\?\.guests\) && ordererPrefillAllowed\(this\.reservation\);/);
  assert.ok(!/const none = \(this\.guests\?\.guests\.length \?\? 0\) === 0/.test(detail), 'không còn điều kiện theo phòng (B-6)');
  const guestHtml = code(raw(DIR, 'guest', 'reservation-guest-form.component.html'));
  const newCard = guestHtml.slice(guestHtml.indexOf("@case ('new')"), guestHtml.indexOf('<div class="g-form-row g-form-row--3">', guestHtml.indexOf("@case ('new')")));
  assert.match(newCard, /@if \(data\.prefill\) \{ <span [^>]*data-slot="prefilled">\{\{ 'reservation\.ctx\.prefilled' \| translate \}\}<\/span> \}/, 'câu báo đứng cạnh tiêu đề thẻ «Khách» của chế độ Khách mới');
});

test('C1: lưới danh sách — Nhóm đối tác / Đối tác cắt «…» NGAY trên phần tử mang title (ui-snap §1b: chữ cắt phải có tooltip)', () => {
  const html = code(raw(DIR, 'reservation.component.html'));
  for (const f of ['partnerGroupName', 'partnerName']) {
    assert.match(html, new RegExp(`@case \\('${f}'\\) \\{\\s*<span class="g-stack g-min-w-0">\\s*<span class="g-text--truncate" \\[attr\\.title\\]="element\\.${f}">`), `${f}: khuôn ô Người đặt`);
  }
});

test('C4: hết chuỗi cứng «P.» / «#id»; ⓘ nhiều dòng; Lịch sử đặt lại kindsKnown TRƯỚC load', () => {
  const price = code(raw(DIR, 'detail', 'reservation-price-save.component.ts'));
  const sat2 = code(raw(DIR, 'reservation.satellite.util.ts'));
  for (const [f, text] of [['price-save', price], ['satellite.util', sat2]]) assert.ok(!/`P\.\$\{|`#\$\{|\(P\.\$\{/.test(text), `${f}: không «P.» / «#id» cứng`);
  assert.match(price, /if \(roomCode\) return this\.translate\.instant\('reservation\.label\.room', \{ code: roomCode \}\);[\s\S]*?return unassignedRoomText\(\(k, p\) => this\.translate\.instant\(k, p\), typeName, roomOrdinal\(this\.data\.roomIds \?\? rows\.map\(\(r\) => r\.reservationRoomId\), reservationRoomId\)\);/, 'phòng chưa xếp ⇒ «Chưa xếp · loại · số thứ tự» (S1, dev 2026-12-24)');
  assert.match(code(raw(DIR, 'sensitive', 'reservation-sensitive-form.component.ts')), /keptGroups\(p\.kept, \(code\) => t\('reservation\.label\.room', \{ code \}\)\)/);
  const html = code(raw(DIR, 'detail', 'reservation-detail.component.html'));
  for (const tip of ['rvBalTip', 'rvUnitTip']) assert.match(html, new RegExp(`#${tip}="matTooltip" \\[matTooltip\\]="[^"]+" matTooltipClass="g-tooltip--multiline"`), `${tip}: tooltip nhiều dòng`);
  const hist = code(raw(DIR, 'detail', 'reservation-history-tab.component.ts'));
  assert.ok(hist.indexOf("this.kindsKnown = false; this.buildKinds(); }") < hist.indexOf('this.load(false);', hist.indexOf('ngOnChanges')), 'đặt lại TRƯỚC load(false)');
});

test('i18n vi / en đủ khoá mới #110; khoá thôi dùng đã gỡ', () => {
  const keys = ['guest.titleShort.pick', 'guest.choose', 'guest.switchNew', 'guest.hits', 'guest.hitsTitle', 'guest.hint.searchPanel', 'guest.group.guest', 'guest.group.more',
    'guest.candidates.Hit', 'ctx.plannedIn', 'ctx.inOnAdd', 'ctx.prefilled', 'ctx.guests', 'label.room', 'label.roomRef', 'guest.err.customer'];
  for (const lang of ['vi', 'en']) {
    const j = i18n(lang);
    for (const k of keys) assert.equal(typeof pick(j, `reservation.${k}`), 'string', `${lang}: reservation.${k}`);
    for (const k of ['guest.hint.pickTime', 'guest.group.main', 'guest.group.document', 'guest.group.contact', 'guest.form.sexAria']) assert.equal(pick(j, `reservation.${k}`), undefined, `${lang}: gỡ ${k}`);
  }
});
