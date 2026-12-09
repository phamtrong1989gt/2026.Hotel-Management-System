// =============================================================================
// reservation-create-simplify.test.mjs — DEV CHỐT 2026-12-04 (decisions #105) «rút gọn form Tạo đơn — dùng cái sẵn có, người dùng cuối càng đơn giản càng tốt»:
//   S1 Thanh toán chọn sẵn mục mã TIEN_MAT (không có mã ⇒ trống) · S2 «Mã đặt phòng trực tuyến» — ĐỔI 2026-12-04 theo dev (decisions #107 mục 8): LUÔN hiện, đổi nhóm
//   không xoá (thay «chỉ khi nhóm OTA»; đột biến M2 / M6 / M11 cũ hết đối tượng — đột biến mới của #107 ghi ở báo cáo agent) · S3 «Tên đặt phòng» chỉ khi Khách đoàn
//   (ẩn ⇒ xoá; lưu vẫn bookingNameOf) · S4 bỏ công tắc «Tự động chuyển qua FOLIO Main» khỏi form TẠO (gửi false) · L1 nhóm có ĐÚNG MỘT đối tác đang dùng ⇒ chọn sẵn.
//   Hành vi = hàm thuần (reservation.create.util.ts / reservation.ui.util.ts / reservation.form.util.ts); nối dây = đọc chuỗi mã (KHÔNG dựng component, KHÔNG gọi BE).
//   Đột biến chạy trên BẢN SAO ngoài git qua RESERVATION_FE_DIR (báo cáo agent): M1 defaultPaymentId bỏ kiểm ô đã có giá trị · M2 otaGroupOf luôn true ·
//   M3 mustClearHidden đảo điều kiện hiện · M4 solePartnerPick nhận cả ≥ 2 đối tác · M5 solePartnerPick bỏ kiểm nhóm cũ · M6 partnerGroupChoices bỏ cờ isOta ·
//   M7 form tạo còn control autoMoveToMain · M8 bookingName về lại khối Người đặt · M9 không gọi pickSolePartner · M10 không áp mặc định TIEN_MAT ·
//   M11 đổi nhóm không đồng bộ ô ẩn · M12 bật / tắt Khách đoàn không đồng bộ ô ẩn — kết quả 2026-12-04: bản sao chưa sửa 5 / 5 xanh; M3 2 ca đỏ, mỗi đột biến còn lại 1 ca đỏ (12 / 12 bắt được).
//   Chạy: `node --test scripts/tests/reservation-create-simplify.test.mjs`.
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { join } from 'node:path';
import { readFileSync } from 'node:fs';
import { APP, ROOT, loadTs } from './_ts-loader.mjs';

const DIR = process.env.RESERVATION_FE_DIR || join(APP, 'features', 'main', 'reservation');
const BE = join(ROOT, '..', 'BE', 'Modules', 'App.Modules.PMS', 'Application');
const code = (text) => text.replace(/<!--[\s\S]*?-->/g, '').replace(/\/\*[\s\S]*?\*\//g, '').replace(/^\s*\/\/.*$/gm, '').replace(/\s\/\/.*$/gm, '');
const raw = (...p) => readFileSync(join(...p), 'utf8');
const lower = (s) => s.charAt(0).toLowerCase() + s.slice(1);
const props = (cs) => [...cs.matchAll(/public [\w<>?\[\], ]+ (\w+) \{ get; set; \}/g)].map((m) => lower(m[1]));
let u;
let ui;
let f;
const cleanups = [];

before(async () => {
  const create = await loadTs(join(DIR, 'reservation.create.util.ts'));
  const uiUtil = await loadTs(join(DIR, 'reservation.ui.util.ts'));
  const form = await loadTs(join(DIR, 'reservation.form.util.ts'));
  u = create.mod;
  ui = uiUtil.mod;
  f = form.mod;
  cleanups.push(create.cleanup, uiUtil.cleanup, form.cleanup);
});
after(() => cleanups.forEach((c) => c?.()));

const PAYMENTS = [{ id: 3, code: 'CHUYEN_KHOAN', name: 'Chuyển khoản' }, { id: 7, code: 'TIEN_MAT', name: 'Tiền mặt' }, { id: 9, code: 'THE', name: 'Thẻ' }];

test('S1: Thanh toán chọn sẵn mục mã TIEN_MAT khi ô trống; danh mục không có mã ⇒ trống như cũ; ô đã chọn ⇒ không đè', () => {
  assert.equal(u.DEFAULT_PAYMENT_CODE, 'TIEN_MAT');
  assert.equal(u.defaultPaymentId(PAYMENTS, null), 7, 'có mã TIEN_MAT ⇒ chọn sẵn đúng mục (không phải mục đầu)');
  assert.equal(u.defaultPaymentId(PAYMENTS, ''), 7, 'ô rỗng chuỗi = trống');
  assert.equal(u.defaultPaymentId(PAYMENTS.filter((p) => p.code !== 'TIEN_MAT'), null), null, 'khách sạn khác không có mã TIEN_MAT ⇒ để trống (ô vẫn bắt buộc)');
  assert.equal(u.defaultPaymentId([], null), null);
  assert.equal(u.defaultPaymentId(null, null), null, 'ngữ cảnh lỗi ⇒ không chọn');
  assert.equal(u.defaultPaymentId(PAYMENTS, 3), null, 'người dùng đã chọn Chuyển khoản ⇒ không đè (null = giữ nguyên)');
  assert.equal(u.defaultPaymentId([{ id: 4, code: 'tien_mat' }, { id: 0, code: 'TIEN_MAT' }], null), null, 'so đúng mã TIEN_MAT (dev chốt `code === \'TIEN_MAT\'`), bỏ Id hỏng');
  // nối dây: nạp ngữ cảnh ⇒ áp mặc định KHÔNG phát valueChanges; ô vẫn bắt buộc (validator cũ giữ nguyên)
  const ts = code(raw(DIR, 'create', 'reservation-create-form.component.ts'));
  assert.match(ts, /const payment = defaultPaymentId\(this\.context\?\.payments, this\.form\.get\('paymentId'\)\?\.value\);\s*if \(payment !== null\) this\.form\.patchValue\(\{ paymentId: payment \}, \{ emitEvent: false \}\);/);
  assert.ok(ts.indexOf('defaultPaymentId(this.context') < ts.indexOf('this.resetInteraction();'), 'mặc định đặt TRƯỚC khi bỏ cờ đã chạm / đã sửa (mở hộp không bẩn)');
  assert.match(ts, /paymentId: \[null, \[Validators\.required,/, 'ô Thanh toán vẫn bắt buộc');
  // hợp đồng: GetFormContext.payments đã trả Code (BE ReservationOptionDTO) — không cần sửa BE cho S1
  assert.ok(props(raw(BE, 'DTO', 'ReservationOptionDTO.cs')).includes('code'), 'ReservationOptionDTO có Code');
  assert.match(raw(BE, 'ReservationService.Lookup.cs'), /Payments = payments\.OrderBy\(x => x\.Name\)\.Select\(x => new ReservationOptionDTO \{ Id = x\.Id, Code = x\.Code, Name = x\.Name \}\)/);
});

test('S2 → ĐỔI 2026-12-04 theo dev (#107 mục 8): Mã đặt phòng trực tuyến LUÔN hiện cùng hàng Nguồn đặt phòng; đổi nhóm đối tác KHÔNG xoá mã; gỡ cờ isOta', () => {
  // hàm thuần: ô chọn nhóm không còn cờ OTA; không còn hàm đoán nhóm OTA
  const rows = [{ id: 1, code: 'KHACH_LE', name: 'Khách lẻ', status: true, isOta: false }, { id: 2, code: 'OTA', name: 'Booking', status: true, isOta: true }, { id: 3, code: 'NG', name: 'Ngừng', status: false }];
  assert.deepEqual(ui.partnerGroupChoices(rows, 'name'), [{ id: 1, name: 'Khách lẻ' }, { id: 2, name: 'Booking' }], 'mục { id, name } — không mang isOta dù API cũ còn trả; nhóm Ngừng bỏ');
  assert.equal(u.otaGroupOf, undefined, 'bỏ otaGroupOf (#105 S2)');
  // nối dây: ô onlineCode KHÔNG trong @if, ngay sau Nguồn đặt phòng ở hàng source
  const ts = code(raw(DIR, 'create', 'reservation-create-form.component.ts'));
  const html = code(raw(DIR, 'create', 'reservation-create-form.component.html'));
  // #120 (2026-12-09, bản mẫu dev chốt): hàng «source» = MỘT hàng bốn ô của thẻ «Đối tác và nguồn đặt»
  assert.match(html, /<div class="g-form-row g-form-row--4 pms-grid-quad" data-row="source">\s*<ct-select-for-api data-field="partnerGroupId"[^>]*\/>\s*<ct-select-for-api data-field="partnerId"[^>]*\/>\s*<ct-field data-field="bookingStatusId"[^>]*\/>\s*<ct-field data-field="onlineCode"[^>]*\/>\s*<\/div>/, 'Mã OTA luôn hiện, cùng hàng Nguồn đặt phòng');
  assert.equal((html.match(/data-field="onlineCode"/g) ?? []).length, 1, 'Mã OTA xuất hiện MỘT lần');
  assert.ok(!/onlineCodeShown|groupIsOta|otaGroupOf|isOta/.test(html + ts), 'không còn điều kiện ẩn theo nhóm OTA');
  // đổi nhóm: chỉ xử lý ô Đối tác — không đồng bộ ô ẩn, không đụng onlineCode
  const changed = ts.match(/private onGroupChanged\(\): void \{[\s\S]*?\n  \}/)?.[0] ?? '';
  assert.ok(changed.length > 0, 'có onGroupChanged');
  assert.ok(!/syncHiddenFields|onlineCode/.test(changed), 'đổi nhóm đối tác KHÔNG xoá Mã đặt phòng trực tuyến');
  const picked = ts.match(/onGroupPicked\(value: unknown[\s\S]*?\n  \}/)?.[0] ?? '';
  assert.ok(picked.length > 0 && !/onlineCode/.test(picked), 'chọn nhóm không đụng Mã OTA');
  assert.ok(!/'onlineCode'/.test(ts.match(/private syncHiddenFields\(\): void \{[\s\S]*?\n  \}/)?.[0] ?? 'x'), 'syncHiddenFields chỉ còn ô Tên đặt phòng (S3)');
  // hợp đồng BE: cờ OTA chỉ thêm cho #105 S2 ⇒ gỡ khỏi DTO đọc của Tạo đơn (PartnerGroup.IsOta của danh mục giữ nguyên)
  assert.ok(!props(raw(BE, 'DTO', 'ReservationPartnerGroupOptionDTO.cs')).includes('isOta'), 'ReservationPartnerGroupOptionDTO bỏ IsOta');
  assert.ok(!props(raw(BE, 'DTO', 'ReservationDefaultPartnerDTO.cs')).includes('partnerGroupIsOta'), 'ReservationDefaultPartnerDTO bỏ PartnerGroupIsOta');
  assert.match(raw(BE, 'ReservationService.Lookup.cs'), /new ReservationPartnerGroupOptionDTO \{ Id = x\.Id, Code = x\.Code, Name = x\.Name, Status = x\.Status \}/);
  assert.ok(!/PartnerGroupIsOta|IsOta = /.test(code(raw(BE, 'ReservationService.Lookup.cs'))), 'Lookup không trả cờ OTA');
  assert.ok(!/isOta/.test(code(raw(DIR, 'reservation.ui.util.ts'))) && !/partnerGroupIsOta/.test(code(raw(DIR, 'reservation.command.model.ts'))), 'mô hình FE bỏ cờ');
  // mustClearHidden vẫn dùng cho S3 (không đổi)
  assert.equal(u.mustClearHidden(false, 'Đoàn ABC'), true);
  assert.equal(u.mustClearHidden(true, 'Đoàn ABC'), false);
});

test('S3: Tên đặt phòng chỉ khi bật Khách đoàn — tắt ⇒ ẩn + xoá; lưu vẫn bookingNameOf (trống ⇒ họ tên người đặt)', () => {
  assert.equal(u.mustClearHidden(false, 'Đoàn ABC'), true, 'tắt Khách đoàn ⇒ xoá tên đoàn đã gõ');
  assert.equal(u.mustClearHidden(true, 'Đoàn ABC'), false, 'đang Khách đoàn ⇒ giữ');
  assert.equal(u.bookingNameOf('', 'Trần B'), 'Trần B', 'ô bị xoá ⇒ gửi họ tên người đặt');
  assert.equal(u.bookingNameOf('Đoàn ABC', 'Trần B'), 'Đoàn ABC');
  const ts = code(raw(DIR, 'create', 'reservation-create-form.component.ts'));
  const html = code(raw(DIR, 'create', 'reservation-create-form.component.html'));
  assert.match(ts, /watchControls\(this\.form, \{ isHold: \(\) => this\.onHoldChanged\(\), isVisitors: \(\) => this\.syncHiddenFields\(\) \}\)/, 'bật / tắt Khách đoàn ⇒ đồng bộ ô ẩn');
  assert.match(ts, /get bookingNameShown\(\): boolean \{ return this\.form\.get\('isVisitors'\)\?\.value === true; \}/);
  assert.match(ts, /for \(const \[name, shown\] of \[\['bookingName', this\.bookingNameShown\]\] as const\) \{\s*const control = this\.form\.get\(name\);\s*if \(!control \|\| !mustClearHidden\(shown, control\.value\)\) continue;\s*control\.setValue\('', \{ emitEvent: false \}\);/, 'MỘT chỗ xoá ô ẩn — chỉ còn S3 (Mã OTA luôn hiện, #107 mục 8)');
  assert.match(ts, /bookingName: bookingNameOf\(raw\.bookingName, raw\.ordererFullName\)/, 'lưu: trống ⇒ theo người đặt (như cũ)');
  assert.equal((html.match(/data-field="bookingName"/g) ?? []).length, 1, 'Tên đặt phòng xuất hiện MỘT lần');
  const ordererStart = html.indexOf('data-section="orderer"');
  assert.ok(!/data-field="bookingName"/.test(html.slice(ordererStart, html.indexOf('</section>', ordererStart))), 'không còn ở khối Người đặt');
  const roomsStart = html.indexOf('data-section="rooms"');
  assert.match(html.slice(roomsStart, html.indexOf('</section>', roomsStart)), /<ct-field type="toggle" \[options\]="controlOptions\.isVisitors" \/><\/div>\s*@if \(bookingNameShown\) \{\s*<ct-field data-field="bookingName" /, '#120: ở khối Chọn phòng, NGAY DƯỚI công tắc Khách đoàn, CHỈ khi Khách đoàn');
});

test('S4: form TẠO không còn công tắc «Tự động chuyển qua FOLIO Main» — lệnh gửi autoMoveToMain = false; hộp Chi tiết / Sửa đơn vẫn sửa được', () => {
  const ts = code(raw(DIR, 'create', 'reservation-create-form.component.ts'));
  const html = code(raw(DIR, 'create', 'reservation-create-form.component.html'));
  assert.ok(!/autoMoveToMain/.test(html), 'mẫu form tạo không có công tắc FOLIO Main');
  assert.ok(!/autoMoveToMain/.test(ts), 'form tạo không còn control autoMoveToMain');
  const p = f.buildCreatePayload({ partnerId: 1, paymentId: 7, rentalType: 0, ordererFullName: 'A', isHold: false }, [], 'r');
  assert.ok(Object.keys(p).includes('autoMoveToMain'), 'lệnh vẫn gửi đủ trường (lessons #13)');
  assert.equal(p.autoMoveToMain, false, 'không có control ⇒ false = mặc định cũ');
  const edit = raw(DIR, 'edit', 'reservation-edit-form.component.ts') + raw(DIR, 'edit', 'reservation-edit-form.component.html');
  assert.match(edit, /autoMoveToMain/, 'hộp Sửa đơn (Chi tiết) vẫn có ô — không đụng');
});

test('L1: nhóm có ĐÚNG MỘT đối tác đang dùng ⇒ chọn sẵn; ≥ 2 / 0 / nhóm cũ / ô đã có đối tác ⇒ không đụng', () => {
  const one = [{ id: 41, name: 'Booking.com', partnerGroupId: 5, partnerGroupName: 'OTA' }];
  const two = [...one, { id: 42, name: 'Agoda', partnerGroupId: 5 }];
  assert.deepEqual(u.solePartnerPick(one, 5, 5, null), one[0], 'một đối tác ⇒ chọn sẵn');
  assert.equal(u.solePartnerPick(two, 5, 5, null), null, 'hai đối tác ⇒ để trống như cũ');
  assert.equal(u.solePartnerPick([], 5, 5, null), null, 'nhóm rỗng ⇒ không chọn');
  assert.equal(u.solePartnerPick(null, 5, 5, null), null);
  assert.equal(u.solePartnerPick(one, 5, 6, null), null, 'danh sách của nhóm CŨ về muộn (đã đổi sang nhóm 6) ⇒ không chọn');
  assert.equal(u.solePartnerPick(one, 5, null, null), null, 'đã bỏ chọn nhóm ⇒ không chọn');
  assert.equal(u.solePartnerPick(one, 5, 5, 41), null, 'ô đã có đối tác (đối tác mặc định / người dùng) ⇒ giữ nguyên');
  assert.equal(u.solePartnerPick(one, 5, 5, 99), null);
  assert.deepEqual(u.solePartnerPick(one, 5, 5, ''), one[0], 'ô trống chuỗi = trống');
  assert.equal(u.solePartnerPick([{ id: 0 }], 5, 5, null), null, 'Id hỏng ⇒ không chọn');
  // một đối tác mà Ngừng: danh sách ban đầu qua partnerChoices bỏ Ngừng (máy chủ đã activeOnly) ⇒ còn 0 ⇒ không chọn
  assert.equal(u.solePartnerPick(ui.partnerChoices([{ id: 41, status: false }]), 5, 5, null), null);
  const ts = code(raw(DIR, 'create', 'reservation-create-form.component.ts'));
  assert.match(ts, /tap\(\(list\) => \{ this\.emptyPartnerGroupId = list\.length === 0 \? id : null; this\.pickSolePartner\(id, list\); this\.cdr\.markForCheck\(\); \}\),/, 'dùng danh sách ban đầu ĐÃ CÓ (SearchPartners theo nhóm, activeOnly) — không thêm endpoint');
  assert.match(ts, /private pickSolePartner\(groupId: number, list: readonly ReservationPartnerOption\[\]\): void \{\s*if \(this\.destroyed\) return;\s*const sole = solePartnerPick\(list, groupId, this\.form\.get\('partnerGroupId'\)\?\.value, this\.form\.get\('partnerId'\)\?\.value\);\s*if \(!sole\) return;\s*this\.form\.get\('partnerId'\)\?\.setValue\(sole\.id\);/);
  assert.match(ts, /this\.partnerLabel = sole\.name \?\? null;/, 'ô Đối tác hiện đúng tên');
});
