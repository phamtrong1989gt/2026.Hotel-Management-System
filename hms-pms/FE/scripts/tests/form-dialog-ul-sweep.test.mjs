// =============================================================================
// form-dialog-ul-sweep.test.mjs — canh lượt quét `fe-layout-lint` 2026-12-01 (luật lõi UL22 / UL23 / UL24 / UL25 / UL6, coder 2026-11-30) ở các module CŨ của PMS.
//   (1) UL22: hộp thêm / sửa KHÔNG ẩn nút phụ (`hideSaveNew`) ⇒ «Lưu và thêm mới» (Thêm) / «Lưu» giữ hộp (Sửa) chạy thật. Nút này chỉ đúng khi trạng thái NGOÀI form
//       (giá trị máy điền SAU lúc mở, cờ «máy điền», luật bắt buộc / khoá theo ô khác) được dọn ở móc `afterResetForNext()` mà lõi gọi sau khi trả form về ảnh chụp lúc mở
//       (`ui/dialogs/dialog-save-flow` → `resetForNext`). Mỗi móc dưới đây là một chỗ nút từng có nguy cơ «chết» (ô Thứ tự trống không điền lại, ô Mức còn mở khi Loại trống…).
//   (2) UL23 công tắc + khoá nhãn `-label` ở vi / en; (3) UL24 tiêu đề nhóm có icon; (4) UL25 nhãn trạng thái có icon cho MỌI giá trị enum.
//   Giới hạn nói thẳng: kiểm CHUỖI mã nguồn, KHÔNG dựng hộp; bấm thật «Lưu và thêm mới» trên trình duyệt: CHƯA KIỂM.
//   Đột biến: đặt biến môi trường FORM_DIALOG_SWEEP_DIR trỏ tới BẢN SAO `features/main` ngoài cây git.
// =============================================================================

import test from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync, readdirSync } from 'node:fs';
import { join } from 'node:path';
import { APP } from './_ts-loader.mjs';

const MAIN = process.env.FORM_DIALOG_SWEEP_DIR || join(APP, 'features', 'main');
const raw = (...p) => readFileSync(join(MAIN, ...p), 'utf8').replace(/\r\n/g, '\n');
// Bỏ chú thích để chỉ soi MÃ (chú thích được phép nhắc `hideSaveNew` / quyết định cũ).
const code = (text) => text.replace(/<!--[\s\S]*?-->/g, '').replace(/\/\*[\s\S]*?\*\//g, '').replace(/^\s*\/\/.*$/gm, '').replace(/\s\/\/.*$/gm, '');
const read = (...p) => code(raw(...p));
const bodyOf = (text, signature) => new RegExp(`${signature}[\\s\\S]*?\\n  \\}`).exec(text)?.[0] ?? '';
const footerOf = (html) => /<g-dialog-footer\b(?:"[^"]*"|'[^']*'|[^'">])*>/.exec(html)?.[0] ?? '';

/** Hộp thêm / sửa của các module cũ đã gỡ `hideSaveNew` (đường dẫn trong `features/main`). */
const EDIT_DIALOGS = [
  'booking-status/edit/booking-status-edit', 'complaint-category/edit/complaint-category-edit', 'customer/edit/customer-edit',
  'einvoice-tax-rate-map/edit/einvoice-tax-rate-map-edit', 'floor/edit/floor-edit', 'guest-class/edit/guest-class-edit', 'hotel/edit/hotel-edit',
  'measure-unit/edit/measure-unit-edit',   // hotel-service-binding-edit: MIỄN TRỪ UL22 có chủ đích (A-143) — xem test riêng bên dưới 'notification-rule/edit/notification-rule-edit',
  'notification-template/edit/notification-template-edit', 'partner/edit/partner-edit', 'partner-group/edit/partner-group-edit',
  'payment-method/edit/payment-method-edit', 'product/edit/product-edit', 'room/edit/room-edit', 'room-type/edit/room-type-edit',
  'service/edit/service-edit', 'service-type/edit/service-type-edit', 'shift-definition/edit/shift-definition-edit',
  'tax-and-service-charge/edit/tax-and-service-charge-edit', 'ticket-price-early-late/edit/ticket-price-early-late-edit',
  'ticket-price-early-late/item-edit/ticket-price-early-late-item-edit', 'ticket-price-for-hour/edit/ticket-price-for-hour-edit',
  'ticket-price-for-hour/item-edit/ticket-price-for-hour-item-edit', 'warehouse/edit/warehouse-edit', 'zone/edit/zone-edit',
];

test('UL22: mọi hộp thêm / sửa cũ có g-dialog-footer với saveApi và KHÔNG ẩn nút phụ', () => {
  for (const f of EDIT_DIALOGS) {
    const footer = footerOf(read(`${f}.component.html`));
    assert.ok(footer, `${f}: thiếu g-dialog-footer`);
    assert.match(footer, /\[saveApi\]="saveApi"/, `${f}: footer phải gọi saveApi`);
    assert.doesNotMatch(footer, /hideSaveNew/, `${f}: UL22 — không ẩn «Lưu và thêm mới» / «Lưu»`);
  }
});

test('UL22 MIỄN TRỪ (A-143, HotelServiceBinding decisions #9): hộp Gán / Đổi (bảng 6 dòng cố định, lệnh không có Id) ẩn nút phụ bằng LITERAL true + ghi nợ ở sổ của dự án', () => {
  assert.match(footerOf(read('hotel-service-binding/edit/hotel-service-binding-edit.component.html')), /\[hideSaveNew\]="true"/,'không ẩn ⇒ «Lưu và thêm mới» chạy với data.dto cũ ⇒ Lưu lần 2 ERR-STATE');
});

test('UL22: nhãn nút chính tự đặt «Lưu» (đóng hộp) bị bỏ — nút phụ «Lưu» của lõi đã giữ hộp, hai nút cùng chữ «Lưu» là trùng nghĩa', () => {
  for (const f of ['customer/edit/customer-edit', 'partner/edit/partner-edit', 'einvoice-tax-rate-map/edit/einvoice-tax-rate-map-edit', 'shift-definition/edit/shift-definition-edit',
    'ticket-price-early-late/item-edit/ticket-price-early-late-item-edit', 'ticket-price-for-hour/item-edit/ticket-price-for-hour-item-edit']) {
    assert.doesNotMatch(footerOf(read(`${f}.component.html`)), /saveLabel/, f);
  }
});

test('«Lưu và thêm mới»: ô do MÁY điền sau lúc mở (Thứ tự, Khu vực / Loại phòng theo bộ lọc) được điền lại qua afterResetForNext', () => {
  const roomType = read('room-type/edit/room-type-edit.component.ts');
  assert.match(bodyOf(roomType, 'afterResetForNext\\(\\): void \\{'), /if \(!this\.data\?\.dto\) this\.prefillOrder\(\);/);
  const floor = read('floor/edit/floor-edit.component.ts');
  assert.match(bodyOf(floor, 'afterResetForNext\\(\\): void \\{'), /this\.zoneOptions\$\.pipe\(take\(1\)\)\.subscribe\(\(list\) => this\.applyPrefillZone\(list\)\)/);
  assert.match(floor, /import \{[^}]*\btake\b[^}]*\} from 'rxjs';/);
  const room = read('room/edit/room-edit.component.ts');
  // dev 2026-12-09 (đợt «dễ nhập»): chọn lại Khu vực · Tầng · Loại phòng vừa dùng (hoặc Loại phòng theo bộ lọc của lưới) và tính lại Thứ tự kế tiếp của tầng.
  assert.match(bodyOf(room, 'afterResetForNext\\(\\): void \\{'), /prefillRoomTypeId[\s\S]*this\.zoneId\$\.next\(zoneKept\);\s*if \(floorKept !== null\) this\.nextOrderRequest\$\.next\(floorKept\);/);
  const shift = read('shift-definition/edit/shift-definition-edit.component.ts');
  assert.match(bodyOf(shift, 'afterResetForNext\\(\\): void \\{'), /this\.blockError = '';\s*if \(!this\.isEdit\) this\.loadNextOrder\(\);/);
});

test('«Lưu và thêm mới»: luật / khoá theo ô khác và cờ «máy điền» về trạng thái lúc mở', () => {
  const tax = read('tax-and-service-charge/edit/tax-and-service-charge-edit.component.ts');
  assert.match(bodyOf(tax, 'afterResetForNext\\(\\): void \\{'), /this\.syncPercentageAvailability\(\);/, 'Loại trống ⇒ ô Mức phải khoá lại');
  const st = read('service-type/edit/service-type-edit.component.ts');
  assert.match(bodyOf(st, 'afterResetForNext\\(\\): void \\{'), /this\.requireRoomAutoFilled = false;\s*this\.syncPaymentKindRule\(\);/);
  const svc = read('service/edit/service-edit.component.ts');
  assert.match(bodyOf(svc, 'afterResetForNext\\(\\): void \\{'), /this\.taxAutoFilled = false;\s*this\.chargeAutoFilled = false;\s*this\.refAutoFilled = false;\s*this\.useType\(null\);/);
  const product = read('product/edit/product-edit.component.ts');
  assert.match(bodyOf(product, 'afterResetForNext\\(\\): void \\{'), /this\.refreshServiceOptions\(\);/);
  const hotel = read('hotel/edit/hotel-edit.component.ts');
  assert.match(bodyOf(hotel, 'afterResetForNext\\(\\): void \\{'), /this\.statusBlockedMsg = '';/);
});

test('«Lưu» khi Sửa giữ hộp: trạng thái suy từ bản đã lưu được đồng bộ lại (không hỏi nhầm «Bỏ thay đổi», không khoá Lưu sai)', () => {
  const hotel = read('hotel/edit/hotel-edit.component.ts');
  assert.match(hotel, /if \(m\.ok && isEdit\) this\.syncAfterKeptOpen\(\);\s*if \(m\.ok \|\| !m\.field\) return last;/);
  assert.match(bodyOf(hotel, 'private syncAfterKeptOpen\\(\\): void \\{'), /getState\(\) !== MatDialogState\.OPEN[\s\S]*this\.applyDto\(\);/, '«Lưu & đóng» (hộp đang đóng) không đổ lại form');
  const shift = read('shift-definition/edit/shift-definition-edit.component.ts');
  // A-140 BLOCKER: phản hồi Edit của ca là `{ item, resultCode }` KHÔNG có `id` ở gốc `data` ⇒ footer lõi KHÔNG thay `data.dto` (dialog-save-flow.ts: chỉ nhận payload có `id`)
  // ⇒ hộp tự gán `data.dto` = ca máy chủ trả (mốc MỚI, hàm thuần applySaveResult) rồi kiểm lại luật «chưa đổi gì» NGAY; bản cũ chờ footer bằng setTimeout ⇒ «Lưu» lần hai gửi mốc cũ ⇒ ERR-STATE.
  const finish = bodyOf(shift, 'private finish\\(res: unknown, raw: ShiftFormValues\\)');
  assert.match(finish, /if \(outcome\.ok\) \{\s*if \(this\.isEdit && step\.dto\) \{\s*this\.data\.dto = step\.dto;[\s\S]*?this\.form\.updateValueAndValidity\(\);/);
  assert.doesNotMatch(finish, /setTimeout/, 'không chờ footer thay dto — footer không thay khi phản hồi không có id');
  const zone = read('zone/edit/zone-edit.component.ts');
  assert.match(bodyOf(zone, 'private warnOtherTypeAfterClose\\(\\): void \\{'), /if \(this\.otherWarnScheduled\) return;\s*this\.otherWarnScheduled = true;/, 'lưu nhiều lần khi hộp còn mở ⇒ chỉ MỘT toast «Loại khác» lúc đóng');
});

test('UL23: đúng / sai trong form nhập là công tắc, có khoá nhãn -label ở vi + en', () => {
  for (const [f, mod, field] of [['partner-group/edit/partner-group-edit', 'partner-group', 'isOta'], ['customer/edit/customer-edit', 'customer', 'allowNotification']]) {
    const html = read(`${f}.component.html`);
    assert.doesNotMatch(html, /type="checkbox"|<ct-checkbox/, f);
    assert.match(html, new RegExp(`<ct-field type="toggle" \\[options\\]="controlOptions\\.${field}" />`), f);
    for (const lang of ['vi', 'en']) {
      const dict = JSON.parse(raw(mod, 'i18n', `${lang}.json`))[mod];
      assert.ok(typeof dict[`${field}-label`] === 'string' && dict[`${field}-label`].trim(), `${mod}.${field}-label (${lang})`);
    }
  }
});

test('UL24: tiêu đề nhóm trong hộp có icon NẰM TRONG tiêu đề (h3.g-cluster) — icon đứng ngoài thì rớt xuống dòng riêng', () => {
  for (const f of ['guest-class/edit/guest-class-edit', 'service-type/edit/service-type-edit', 'notification-rule/edit/notification-rule-edit', 'notification-template/edit/notification-template-edit']) {
    const html = read(`${f}.component.html`);
    const heads = [...html.matchAll(/<h3 class="g-h6 g-m-0(?: g-cluster)?">/g)].length;
    assert.ok(heads >= 2, `${f}: còn đủ nhóm`);
    const icons = [...html.matchAll(/<h3 class="g-h6 g-m-0 g-cluster"><mat-icon class="g-icon-baseline">[a-z_]+<\/mat-icon><span>/g)].length;
    assert.equal(icons, heads, `${f}: mọi tiêu đề nhóm có icon cùng dòng`);
  }
});

test('Tiêu đề nhóm: KHÔNG mẫu nào đặt mat-icon làm con trực tiếp của .g-fg__head (khung xếp DỌC, chỉ dành cho tiêu đề + mô tả)', () => {
  // Lỗi dev bắt 2026-12-13: <div class="g-fg__head"><mat-icon>…</mat-icon><h3> ⇒ icon một dòng, tên một dòng. Cổng UL24 của lõi vẫn chấp nhận khuôn đó nên canh ở đây.
  const bad = readdirSync(MAIN, { recursive: true })
    .map((f) => String(f).replace(/\\/g, '/'))
    .filter((f) => f.endsWith('.html') && /class="g-fg__head[^"]*">\s*<mat-icon/.test(read(...f.split('/'))));
  assert.deepEqual(bad, []);
});

test('UL25: cellCategory dạng pill có icon cho MỌI giá trị enum của BE', () => {
  const cases = [
    ['advanced-note/advanced-note.model.ts', 'ADVANCED_NOTE_TYPE_ICONS', [0, 1]],            // EAdvancedNoteType
    ['customer/customer.model.ts', 'CUSTOMER_ID_TYPE_ICONS', [0, 1, 2, 3, 9]],              // EIdentificationType
    ['room/room.model.ts', 'ROOM_HOUSEKEEPING_ICONS', [0, 1, 2, 3, 4]],                      // EHousekeepingStatus
    ['service-type/service-type.model.ts', 'SERVICE_TYPE_NATURE_ICONS', [0, 1]],            // EServiceTypeNature
    ['service-type/service-type.model.ts', 'SERVICE_TYPE_PAYMENT_KIND_ICONS', [0, 1, 2, 3]], // EServiceTypePaymentKind
  ];
  for (const [file, name, values] of cases) {
    const m = new RegExp(`export const ${name}[^=]*=\\s*\\{([^}]*)\\}`).exec(read(...file.split('/')));
    assert.ok(m, `${file}: thiếu ${name}`);
    const keys = [...m[1].matchAll(/(\d+):\s*'[a-z_]+'/g)].map((x) => Number(x[1]));
    assert.deepEqual(keys, values, `${name}: mỗi giá trị enum một icon`);
  }
  for (const [file, name] of [['advanced-note/advanced-note.component.ts', 'ADVANCED_NOTE_TYPE_ICONS'], ['customer/customer.component.ts', 'CUSTOMER_ID_TYPE_ICONS'],
    ['room/room.component.ts', 'ROOM_HOUSEKEEPING_ICONS'], ['service-type/service-type.component.ts', 'SERVICE_TYPE_NATURE_ICONS'], ['service-type/service-type.component.ts', 'SERVICE_TYPE_PAYMENT_KIND_ICONS']]) {
    assert.match(read(...file.split('/')), new RegExp(`cellCategory\\([^)]*\\{ pill: true, icons: ${name} \\}\\)`), `${file}: pill dùng ${name}`);
  }
  for (const f of ['customer/customer.component.html', 'customer/duplicate/customer-duplicate.component.html', 'product/product.component.html']) {
    const html = read(...f.split('/'));
    for (const m of html.matchAll(/<span class="g-status[^"]*"[^>]*>([\s\S]*?)<\/span>/g)) assert.match(m[1], /^<mat-icon>/, `${f}: nhãn .g-status thiếu icon`);
  }
});

test('UL6: ô tìm / lọc cỡ sm (ô tìm danh sách con trong hộp Sản phẩm; ô lọc Đơn vị của lưới Sản phẩm / Dịch vụ)', () => {
  assert.match(read('product', 'edit', 'product-edit.component.html'), /<ct-field type="text" size="sm" \[options\]="controlOptions\.serviceKey"/);
  for (const f of ['product/product.component.html', 'service/service.component.html']) {
    assert.match(read(...f.split('/')), /<ct-select-for-storage class="input-sm mb-0" [^>]*\[dataSource\]="unitFilterOptions"/, f);
  }
});
