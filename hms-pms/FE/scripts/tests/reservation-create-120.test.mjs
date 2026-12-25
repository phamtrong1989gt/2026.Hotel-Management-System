// =============================================================================
// reservation-create-120.test.mjs — canh BỐ CỤC hộp «Tạo đơn» ghép theo bản mẫu dev CHỐT 2026-12-09 «Tạo đơn thì oke rồi» (decisions #120):
//   (1) KHÔNG MẤT gì của màn thật khi đổi bố cục (phần tử / điều kiện / quyền / sự kiện, đếm đúng số lần); (2) sáu thẻ đúng thứ tự hai cột; (3) ba công tắc ở thẻ Chọn phòng,
//   ô phụ thuộc đúng điều kiện và đứng dưới công tắc của nó; (4) thứ tự ô trên màn = CREATE_FIELD_ORDER, đích lỗi trỏ đúng thẻ chứa ô; (5) lớp hình thức `pms-*` ở styles.scss.
//   Giới hạn nói thẳng: đọc chuỗi mã (KHÔNG dựng component, KHÔNG đo điểm ảnh — mép ô thẳng nhau / không cuộn xem bằng ảnh chụp màn thật).
//   Đột biến thử trên BẢN SAO thư mục module (`RESERVATION_FE_DIR`; bản sao đặt ở `<tạm>/features/main/reservation` kèm `<tạm>/features/shared`) — 2026-12-09: bản sao chưa sửa 5 / 5 xanh;
//   đỏ đủ 8 / 8: công tắc rời thẻ Chọn phòng · Tên đặt phòng bỏ điều kiện · CREATE_FIELD_ORDER sai · mất popover khách · lỗi hạn giữ trỏ sai thẻ · Nhóm đối tác thành ô tĩnh · bút giá tay mất quyền · Họ tên nhảy sang cột trái.
//   Chạy: `node --test scripts/tests/reservation-create-120.test.mjs`.
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync, readdirSync } from 'node:fs';
import { join } from 'node:path';
import { APP, ROOT, loadTs } from './_ts-loader.mjs';

const DIR = process.env.RESERVATION_FE_DIR || join(APP, 'features', 'main', 'reservation');
const raw = (...p) => readFileSync(join(...p), 'utf8');
const code = (text) => text.replace(/<!--[\s\S]*?-->/g, '').replace(/\/\*[\s\S]*?\*\//g, '').replace(/^\s*\/\/.*$/gm, '').replace(/\s\/\/.*$/gm, '');
const html = () => code(raw(DIR, 'create', 'reservation-create-form.component.html'));
const times = (text, part) => text.split(part).length - 1;
const sectionOf = (text, name) => {
  const start = text.indexOf(`data-section="${name}"`);
  assert.ok(start > 0, `có thẻ data-section="${name}"`);
  return text.slice(start, text.indexOf('</section>', start));
};
const SECTIONS = ['stay', 'source', 'rooms', 'note', 'orderer', 'deposit'];
let u;
let cleanup;

before(async () => {
  const create = await loadTs(join(DIR, 'reservation.create.util.ts'));
  u = create.mod;
  cleanup = create.cleanup;
});
after(() => cleanup?.());

/** «Không được mất»: [chuỗi trong mẫu, số lần]. */
const KEEP = [
  // đối tác: ô TÌM của lõi, không phải ô chọn tĩnh
  ['<ct-select-for-api data-field="partnerGroupId" #groupPicker [dataSource]="groupApiUrl"', 1],
  ['<ct-select-for-api data-field="partnerId" #partnerPicker [dataSource]="partnerApiUrl"', 1],
  ['(valueChange)="onGroupPicked($event, groupPicker.displayItems)"', 1],
  ['(valueChange)="onPartnerPicked($event, partnerPicker.displayItems)"', 1],
  // khách có hồ sơ + hồ sơ đang gắn + bỏ gắn
  ['[gPopover]="customerHitsPanel"', 1], ['<ng-template #customerHitsPanel let-popover>', 1], ['(click)="useCustomer(c); popover.close()"', 1],
  ["form.get('ordererCustomerId')?.value", 1], ['(click)="unlinkCustomer()"', 1], ["'reservation.create.linkedCustomer' | translate", 2],
  // giá tay + mọi nhánh giá + tooltip giá
  ['rentalType === RENTAL.Day && canManualPrice', 1], ['(click)="openManual(row)"', 1], ["'reservation.create.manualMark' | translate", 2], ['@if (manualError(row); as me)', 1],
  ['@let p = price(row);', 1], ["@case ('flat')", 1], ["@case ('from')", 1], ["@case ('missing')", 1], ["@case ('hour')", 1], ['@default {', 1], ['[matTooltip]="priceTip(row)"', 2],
  // tồn từng đêm, vượt, hết phòng, loại đã gỡ
  ['nightlyTipOf(row)', 3], ["'reservation.create.overbookedTip'", 1], ["'reservation.create.availableOver'", 1], ["'reservation.create.noneLeft'", 1], ["'reservation.create.availableNone'", 1], ["'reservation.create.goneType'", 1],
  // nạp / lỗi / rỗng
  ['@if (stockFailed)', 1], ['@if (stockLoading)', 1], ['[class.is-invisible]="!stockGate.shown"', 1], ['title="reservation.create.needGroup.title"', 1], ['(action)="focusGroup()"', 1], ['title="reservation.create.noTypes"', 1],
  ['[class.is-invisible]="!loadGate.shown"', 1], ['(retry)="loadContext()"', 1], ['(click)="refreshStock()"', 1],
  // cảnh báo
  ['@let sw = stayWarnings;', 1], ['data-warn="stay"', 1], ['[note]="holdWarnText" noteMode="float"', 1], ['[warning]="phoneWarningText"', 1], ["'reservation.create.noSystemDate'", 1],
  ['@if (context && !context.hasRoomDayBinding)', 1], ['@if (roomsLimitKey; as key)', 1], ['@if (topNote)', 1], ['data-note="footer"', 1], ['data-badge="systemDate"', 1],
  // bàn phím, khoá khi lưu, quyền Tạo đơn + đổi khách sạn
  ['(keydown.enter)="onEnter($event)"', 1], ["[attr.inert]=\"busy ? '' : null\"", 1], ['[disabled]="hotelChanged || !canCreate || loading || busy || contextFailed"', 2],
  ["[matTooltip]=\"canCreate ? '' : ('reservation.create.noCreateRole' | translate)\"", 2], ['(click)="save(true)"', 1], ['(click)="save(false)"', 1], ['(click)="closeAsk()"', 1], ['[canClose]="confirmClose"', 1],   // S10 (dev 2026-12-24): đóng hộp đã nhập ⇒ hỏi «Bỏ thông tin đã nhập?»
  // tóm tắt
  ['@if (rentalType === RENTAL.Hour)', 1], ['@else if (totalHidden)', 1], ['summaryNet ?', 1], ["'reservation.create.sum.missing'", 1], ['@if (needRoomAlert)', 1], ["'reservation.create.sum.needRoom'", 2],
];
const FIELDS = ['rentalHour', 'stayFrom', 'timeIn', 'stayTo', 'timeOut', 'stayHours', 'partnerGroupId', 'partnerId', 'bookingStatusId', 'onlineCode', 'bookingName', 'holdUntil', 'count', 'guests', 'manualPrice', 'note',
  'ordererFullName', 'ordererPhone', 'ordererEmail', 'paymentId', 'depositAmount', 'depositServiceId', 'depositPaymentRef'];

test('Không được mất: phần tử / điều kiện / quyền / sự kiện của màn thật còn nguyên số lần sau khi đổi bố cục', () => {
  const view = html();
  const lost = KEEP.filter(([part, n]) => times(view, part) !== n).map(([part, n]) => `${part} (cần ${n}, có ${times(view, part)})`);
  assert.deepEqual(lost, []);
  for (const field of FIELDS) assert.equal(times(view, `data-field="${field}"`), 1, `ô ${field} đúng một lần`);
  assert.ok(!/<ct-field data-field="partner(Group)?Id"/.test(view), 'Nhóm đối tác / Đối tác KHÔNG thành ô chọn tĩnh');
  const ts = code(raw(DIR, 'create', 'reservation-create-form.component.ts'));
  for (const member of ['useCustomer', 'unlinkCustomer', 'openManual', 'manualError', 'priceTip', 'nightlyTipOf', 'focusGroup', 'refreshStock', 'onEnter', 'canManualPrice', 'canCreate', 'hotelChanged', 'stockFailed',
    'stockLoading', 'stayWarnings', 'holdWarnText', 'topNote', 'loadGate', 'totalHidden', 'summaryNet', 'needRoomAlert', 'phoneWarningText', 'roomsLimitKey', 'bookingNameShown', 'holdShown']) {
    assert.match(ts, new RegExp(`\\b${member}\\b`), `thành phần còn khai ${member}`);
  }
});

test('Điều kiện / khoá NGUYÊN VĂN và hộp thông báo đứng ĐÚNG THẺ (rà độc lập đợt #120: đếm chuỗi con để 12 đột biến lọt)', () => {
  const view = html();
  const verbatim = [
    ['nhánh chưa chọn nhóm / đang tải / chưa có loại phòng (chỉ khi CÓ ngày hệ thống) / bảng',
      /@if \(!hasGroup\) \{\s*<g-empty-state [^>]*title="reservation\.create\.needGroup\.title"[^>]*\/>\s*\} @else if \(rows\.length === 0\) \{\s*@if \(stockLoading\) \{\s*<g-skeleton \[class\.is-invisible\]="!stockGate\.shown" \[rows\]="4" height="28px" \/>\s*\} @else if \(context\?\.systemDate\) \{\s*<g-empty-state compact icon="meeting_room" title="reservation\.create\.noTypes" \/>\s*\}\s*\} @else \{\s*<g-simple-table /],
    ['hộp thiếu ngày hệ thống', /@if \(!context\?\.systemDate\) \{\s*<div class="g-note g-note--error" role="alert"><mat-icon>event_busy<\/mat-icon><span class="g-note__body">\{\{ 'reservation\.create\.noSystemDate' \| translate \}\}<\/span><\/div>\s*\}/],
    ['ô Đối tác khoá khi chưa chọn nhóm', /<ct-select-for-api data-field="partnerId" [^>]*\[searchBlocked\]="!hasGroup" \[disabled\]="!hasGroup"/],
    ['Ngày nhận chặn ngày quá khứ', /<ct-field data-field="stayFrom" type="date" \[options\]="controlOptions\.stayFrom" \[minDate\]="minCheckIn \?\? undefined" \/>/],
    ['Ngày trả chặn trước ngày nhận', /<ct-field data-field="stayTo" type="date" \[options\]="controlOptions\.stayTo" \[minDate\]="minCheckOut \?\? undefined" \/>/],
    ['«Còn lại» ẩn khi thuê giờ / thẻ Tóm tắt không hiện tổng', /<strong>\{\{ dv\.remaining !== null && rentalType !== RENTAL\.Hour && !totalHidden \? \('reservation\.create\.sum\.money' \| translate: \{ n: money\(dv\.remaining\) \}\) : '—' \}\}<\/strong>/],
    ['lỗi của Nhóm đối tác', /<ct-select-for-api data-field="partnerGroupId" [^>]*\[errorText\]="groupError"/],
    ['lỗi của Đối tác', /<ct-select-for-api data-field="partnerId" [^>]*\[errorText\]="partnerError"/],
    ['nút «Khách có hồ sơ» ẩn + khoá khi không có', /<g-button class="pms-title-action" data-slot="customer" [^>]*\[class\.is-invisible\]="!customerHits\.length" \[disabled\]="!customerHits\.length"/],
    ['khung xương cả hộp HAI CỘT', /@if \(loading\) \{\s*<div class="g-sidebar pms-create-body" \[class\.is-invisible\]="!loadGate\.shown" aria-hidden="true">\s*<g-skeleton \[rows\]="10" [^>]*\/>\s*<g-skeleton \[rows\]="8" [^>]*\/>\s*<\/div>\s*\} @else if \(contextFailed\) \{/],
    ['nút làm mới tồn quay khi đang tải', /icon="refresh" iconOnly [^>]*\[loading\]="stockLoading" \(click\)="refreshStock\(\)" \/>/],
  ];
  assert.deepEqual(verbatim.filter(([, re]) => !re.test(view)).map(([name]) => name), []);
  for (const [name, part] of [['hộp tải tồn lỗi', "'reservation.create.stockFailed' | translate"], ['hộp vượt trần phòng', '@if (roomsLimitKey; as key) {'], ['hộp chưa có dịch vụ tiền phòng', "<span class=\"g-note__body\">{{ 'reservation.create.noBinding' | translate }}</span>"]]) {
    assert.ok(sectionOf(view, 'rooms').includes(part), `${name} ở thẻ Chọn phòng`);
    assert.equal(times(view, part), 1, `${name} đúng một chỗ`);
  }
});

test('Sáu thẻ đúng thứ tự trong hai cột; huy hiệu đêm / «Trả lúc» cạnh tên; đối tác một hàng + cảnh báo cuối thẻ; bảng .pms-table-m3; tóm tắt gộp «Phòng · khách»', () => {
  const view = html();
  const at = SECTIONS.map((name) => view.indexOf(`data-section="${name}"`));
  assert.ok(at.every((x, i) => x > 0 && (i === 0 || x > at[i - 1])), `thứ tự thẻ ${SECTIONS.join(' → ')}`);
  const aside = view.indexOf('<aside ');
  assert.ok(at[3] < aside && aside < at[4], 'Lưu trú · Đối tác · Chọn phòng · Ghi chú ở cột trái; Người đặt · Đặt cọc ở cột phải');
  assert.equal(times(view, 'data-section="'), SECTIONS.length, 'không thẻ nào khác (bỏ «Tùy chọn thêm»)');

  const stay = sectionOf(view, 'stay');
  assert.match(stay, /<\/h3>\s*<span class="g-badge g-badge--primary" role="status">\{\{ rentalType !== RENTAL\.Hour \? \(lengthText \|\| '—'\) : hourCheckOut \? \('reservation\.create\.checkOutAt' \| translate: [^<]*: '—' \}\}<\/span>\s*<\/span>\s*(?:<!--[\s\S]*?-->\s*)?<div class="ct-toggle-field"><ct-field data-field="rentalHour" type="toggle" \[options\]="controlOptions\.rentalHour"/,
    'huy hiệu ngay cạnh tên thẻ; công tắc «Thuê theo giờ» bên phải (D10, dev 2026-12-24 — thay nhóm nút Theo ngày / Theo giờ)');

  const source = sectionOf(view, 'source');
  assert.match(source, /<mat-icon>handshake<\/mat-icon><\/span><span>\{\{ 'reservation\.create\.step\.source' \| translate \}\}<\/span><\/h3>/);
  assert.ok(source.indexOf('data-warn="stay"') > source.indexOf('data-field="onlineCode"'), 'cảnh báo của đơn ở cuối thẻ Đối tác và nguồn đặt');
  assert.match(source, /<div class="g-form-row g-form-row--2" data-row="source">/, 'hàng đối tác HAI ô một hàng (dev 2026-12-10): tên đơn vị đủ rộng để đọc');
  assert.match(stay, /<div class="g-form-row g-form-row--4 pms-grid-quad">/);

  assert.match(sectionOf(view, 'rooms'), /<g-simple-table [^>]*class="pms-table-m3 pms-table-bordered"[^>]*>/, 'bảng nhập có viền (S4, dev 2026-12-24)');
  assert.match(sectionOf(view, 'orderer'), /data-field="ordererFullName" class="g-col-full"[\s\S]*?data-field="ordererPhone"[^>]*\/>\s*<ct-field data-field="ordererEmail" \[options\]="controlOptions\.ordererEmail" \/>[\s\S]*?data-field="paymentId" class="g-col-full"/,
    'Họ tên một hàng · Điện thoại + Email một hàng · Thanh toán một hàng');
  assert.match(sectionOf(view, 'orderer'), /class="g-status g-status--info g-min-w-0" \[attr\.title\]="'reservation\.create\.linkedCustomer'[\s\S]*?<span class="g-text--truncate">/, 'tên hồ sơ dài ⇒ cắt «…», có title');

  assert.match(view, /'reservation\.create\.sum\.roomsGuests' \| translate \}\}<\/span><strong>\{\{ 'reservation\.create\.summary' \| translate: \{ rooms: s\.rooms, guests: s\.guests \} \}\}/);
  assert.ok(!/reservation\.create\.sum\.(rooms|guests|roomsVal|guestsVal)'/.test(view), 'không còn hai dòng Phòng / Khách riêng');
  assert.equal(times(view, "'reservation.create.sum.money' | translate"), 3, 'Tổng ước tính · Đặt cọc · Còn lại đều có «đ»');
  for (const lang of ['vi', 'en']) {
    const r = JSON.parse(raw(DIR, 'i18n', `${lang}.json`)).reservation.create;
    assert.ok(r.step.source?.trim() && r.sum.roomsGuests?.trim() && r.summary.includes('{{rooms}}') && r.summary.includes('{{guests}}'), `${lang}: khoá của bố cục mới`);
  }
});

test('Ba công tắc nằm TRONG thẻ Chọn phòng (đầu thẻ, không chỗ nào khác) + công tắc «Thuê theo giờ» ở thẻ Thời gian lưu trú; ô phụ thuộc đúng điều kiện, ngay dưới công tắc của nó', () => {
  const view = html();
  const rooms = sectionOf(view, 'rooms');
  assert.equal(times(view, 'type="toggle"'), 4, 'form tạo đúng bốn công tắc: ba của đơn + «Thuê theo giờ» (D10)');
  assert.equal(times(sectionOf(view, 'stay'), 'type="toggle"'), 1, '«Thuê theo giờ» đúng một lần, ở thẻ Thời gian lưu trú');
  assert.equal(times(rooms, 'type="toggle"'), 3, 'ba công tắc của đơn ở thẻ Chọn phòng');
  const toggles = ['isBreakfast', 'isVisitors', 'isHold'].map((name) => rooms.indexOf(`[options]="controlOptions.${name}"`));
  assert.ok(toggles[0] > 0 && toggles[0] < toggles[1] && toggles[1] < toggles[2] && toggles[2] < rooms.indexOf('<g-simple-table'), 'Bữa sáng · Khách đoàn · Tạm giữ, trước bảng');
  assert.match(rooms, /controlOptions\.isVisitors" \/><\/div>\s*@if \(bookingNameShown\) \{\s*<ct-field data-field="bookingName" [^>]*\/>\s*\}\s*<\/div>/, 'Tên đặt phòng CHỈ khi Khách đoàn, cùng cột với công tắc');
  assert.match(rooms, /controlOptions\.isHold" \/><\/div>\s*@if \(holdShown\) \{ <ct-field data-field="holdUntil" [^>]*\/> \}\s*<\/div>/, 'Giữ phòng đến CHỈ khi Tạm giữ, cùng cột với công tắc');
  const ts = code(raw(DIR, 'create', 'reservation-create-form.component.ts'));
  assert.match(ts, /get bookingNameShown\(\): boolean \{ return this\.form\.get\('isVisitors'\)\?\.value === true; \}/);
  assert.match(ts, /get holdShown\(\): boolean \{ return this\.form\.get\('isHold'\)\?\.value === true; \}/);
});

test('Tab = thứ tự mắt đọc: ô trên màn đúng thứ tự CREATE_FIELD_ORDER (cột trái rồi cột phải); đích lỗi trỏ đúng thẻ chứa ô', () => {
  const view = html();
  const order = [...u.CREATE_FIELD_ORDER];
  const onScreen = [...view.matchAll(/data-field="(\w+)"/g)].map((m) => m[1]).filter((x) => order.includes(x));
  assert.deepEqual(onScreen, order, 'DOM = CREATE_FIELD_ORDER');
  const aside = view.indexOf('<aside ');
  const right = order.filter((field) => view.indexOf(`data-field="${field}"`) > aside);
  assert.deepEqual(right, order.slice(order.indexOf('ordererFullName')), 'mọi ô cột phải đứng SAU mọi ô cột trái');
  const keys = ['rental', 'stayOrder', 'hours', 'checkInPast', 'partnerGroup', 'partner', 'onlineCode', 'holdPast', 'lines', 'count', 'adults', 'limit', 'overbookLimit', 'name', 'contact', 'phone', 'email', 'payment',
    'depositAmount', 'depositService', 'depositNoService', 'depositRef'];
  for (const key of keys) {
    for (const rentalType of [u.RENTAL.Day, u.RENTAL.Hour]) {
      const focus = u.errorFocus(key, rentalType);
      assert.ok(focus.section && focus.field, `${key}: có thẻ và ô`);
      assert.ok(sectionOf(view, focus.section).includes(`data-field="${focus.field}"`), `${key}: ô ${focus.field} nằm trong thẻ ${focus.section}`);
    }
  }
});

test('Hình thức = lớp cấp phần mềm pms-* ở styles.scss (chỉ token; không !important / ::ng-deep / mã màu); module không SCSS riêng', () => {
  const view = html();
  const styles = code(readFileSync(join(ROOT, 'src', 'styles.scss'), 'utf8'));
  const used = [...new Set([...view.matchAll(/class="([^"]*)"/g)].flatMap((m) => m[1].split(/\s+/)).filter((c) => c.startsWith('pms-')))].sort();
  assert.deepEqual(used, ['pms-card-dot', 'pms-card-raised', 'pms-card-tint', 'pms-cards-dense', 'pms-cards-dense--side', 'pms-cluster-nowrap', 'pms-create-body', 'pms-grid-quad', 'pms-table-bordered', 'pms-table-m3', 'pms-title-action']);   // S4: bảng nhập Tạo đơn thêm viền (dev 2026-12-24)
  for (const name of used) {
    const rules = styles.match(new RegExp(`\\.${name}(?![\\w-])[^{}\\n]*\\{[^{}]*\\}`, 'g')) ?? [];
    assert.ok(rules.length > 0, `styles.scss có luật cho .${name}`);
    for (const rule of rules) assert.ok(!/!important|::ng-deep|#[0-9a-fA-F]{3,8}\b|\brgba?\(/.test(rule), `.${name}: chỉ token — ${rule.slice(0, 80)}`);
  }
  // #121 (A3): regex theo từng luật `.pms-x … {…}` bỏ lọt `::ng-deep .pms-x` (::ng-deep đứng TRƯỚC tên lớp) ⇒ canh cả tệp.
  assert.ok(!styles.includes('::ng-deep'), 'styles.scss không ::ng-deep (kể cả đứng trước bộ chọn .pms-*)');
  assert.match(styles, /@media \(min-width: 961px\) \{\s*\.pms-grid-quad \{/, 'khuôn cột riêng chỉ ở màn rộng (hẹp: lưới lõi tự xuống hàng)');
  assert.deepEqual(readdirSync(join(DIR, 'create')).filter((f) => f.endsWith('.scss')), [], 'module không SCSS riêng');
});
