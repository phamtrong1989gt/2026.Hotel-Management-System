// =============================================================================
// reservation-guest-112.test.mjs — đợt #112 (dev báo 2026-12-05; Reservation decisions #112; ui-design-guest.md mục 13): hộp «Khách mới» bấm «Thêm vào phòng» KHÔNG lưu.
//   NGUYÊN NHÂN GỐC (tái hiện thật bằng CDP trên https://localhost:4900, đơn BK-2026-00005): form INVALID chỉ vì `sex` = null (Validators.required) ⇒ save() dừng ở
//   errorKey 'sex' TRƯỚC khi gửi (0 yêu cầu AddNewGuest, 0 lỗi Console) — ô Giới tính là nhóm nút ẩn nhãn (không *, không viền đỏ), câu báo duy nhất là dòng cảnh báo
//   CAM nhỏ ⇒ người dùng không biết ô nào sai. Sửa: Giới tính = ct-field type="select" bắt buộc (danh mục `sexs` của lõi), lỗi dưới ô như mọi ô select; nút ghi không
//   thoát im lặng (thiếu quyền ⇒ dải báo).
//   (1) HÀNH VI (FormGroup THẬT của @angular/forms + hàm thuần guest/reservation-guest.util.ts): Giới tính trống ⇒ ô lỗi đầu = 'sex'; Nam (id 0) / Nữ ⇒ hợp lệ;
//       ô khoá bị bỏ qua; lý do chặn nút ghi (thiếu quyền ⇒ 'right').
//   (2) NỐI DÂY: ô chọn cạnh Họ tên (cùng hàng), không còn nhóm nút / dòng cảnh báo tay; bắt buộc đặt TRƯỚC getAllControlOptions (dấu *); mọi ô của MODE_FIELDS có
//       chỗ vẽ trong mẫu; save() / useCandidate() qua blocked(); khớp `[Required]` của BE và hình mục enum của lõi; i18n vi / en.
//   Đột biến trên BẢN SAO: đặt `RESERVATION_FE_DIR`. Chạy: `node --test scripts/tests/reservation-guest-112.test.mjs`.
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { existsSync, readFileSync } from 'node:fs';
import { join } from 'node:path';
import { APP, ROOT, loadTs } from './_ts-loader.mjs';
import { guestBox, guestMods, guestSaveBox } from './_grid-box.mjs';

const DIR = process.env.RESERVATION_FE_DIR || join(APP, 'features', 'main', 'reservation');
const BE = join(ROOT, '..', 'BE', 'Modules', 'App.Modules.PMS', 'Application', 'Command', 'CustomerInputCommand.cs');
const CORE_ENTRY = join(ROOT, '..', '..', '..', '0.Core', 'src', 'Core', 'Framework', 'PTCore.Application', 'Configurations', 'CategoryEntry.cs');
const raw = (...p) => readFileSync(join(...p), 'utf8');
const code = (text) => text.replace(/<!--[\s\S]*?-->/g, '').replace(/\/\*[\s\S]*?\*\//g, '').replace(/^\s*\/\/.*$/gm, '').replace(/\s\/\/.*$/gm, '');
const i18n = (lang) => JSON.parse(raw(DIR, 'i18n', `${lang}.json`));
const pick = (obj, key) => key.split('.').reduce((o, k) => (o && typeof o === 'object' ? o[k] : undefined), obj);

let util;
let gm;
let forms;
const cleanups = [];
before(async () => {
  const r = await loadTs(join(DIR, 'guest', 'reservation-guest.util.ts'));
  util = r.mod;
  cleanups.push(r.cleanup);
  await import('@angular/compiler');   // FormGroup THẬT (gói Angular biên dịch một phần cần JIT khi chạy ngoài ứng dụng — khuôn reservation-ui.test.mjs)
  forms = await import('@angular/forms');
  gm = await guestMods(cleanups);   // hàm thuần dùng chung của hộp khách — save() / useCandidate() / blocked() / modeInvalid() THẬT chạy trên đó (`_grid-box.mjs`)
});
after(() => { for (const c of cleanups) c(); });

/** Form «Khách mới» dựng như hộp: ô theo GUEST_MODE_FIELDS.new, bắt buộc theo GUEST_REQUIRED.new; Loại giấy tờ KHOÁ khi chưa có Số (R-06-09-13); điền sẵn người đặt (G-11) + Quốc tịch VN (Q9). */
function newGuestForm(values = {}) {
  const { FormGroup, FormControl, Validators } = forms;
  const controls = {};
  for (const name of util.GUEST_MODE_FIELDS.new) controls[name] = new FormControl(name === 'identificationType' ? { value: null, disabled: true } : null);
  const form = new FormGroup(controls);
  for (const name of util.GUEST_REQUIRED.new) form.get(name).setValidators(Validators.required);
  form.patchValue({ fullName: 'fdfsdf', nationalityId: 1, phone: '0987265582', ...values });
  form.updateValueAndValidity();
  for (const c of Object.values(form.controls)) c.updateValueAndValidity();
  return form;
}
const firstError = (form) => util.firstInvalidField(util.GUEST_MODE_FIELDS.new, (n) => form.get(n));

test('NGUYÊN NHÂN GỐC (hành vi): Giới tính trống ⇒ nút ghi dừng ở ô «sex» (không gửi); chọn Nam (id 0 của enum lõi) / Nữ ⇒ không còn ô lỗi', () => {
  assert.equal(firstError(newGuestForm()), 'sex', 'đúng trạng thái tái hiện: form INVALID chỉ vì sex = null');
  assert.equal(firstError(newGuestForm({ sex: 0 })), null, 'Nam = id 0 là giá trị HỢP LỆ (Validators.required không coi 0 là trống)');
  assert.equal(firstError(newGuestForm({ sex: 1 })), null);
  assert.equal(firstError(newGuestForm({ sex: 0, fullName: '' })), 'fullName', 'thứ tự Tab: Họ tên trước Giới tính');
  assert.equal(firstError(newGuestForm({ sex: 0, nationalityId: null })), 'nationalityId');
});

test('ô lỗi đầu bỏ qua ô KHOÁ và ô không có trong form; chỉ ô đang mở mới chặn', () => {
  const { Validators } = forms;
  const form = newGuestForm({ sex: 2 });
  const type = form.get('identificationType');
  type.setValidators(Validators.required);
  type.updateValueAndValidity();
  assert.equal(firstError(form), null, 'Loại giấy tờ khoá (chưa có Số) không chặn');
  type.enable();
  assert.equal(firstError(form), 'identificationType', 'mở khoá + trống ⇒ chặn đúng ô');
  assert.equal(util.firstInvalidField(['khongCo', 'sex'], (n) => form.get(n)), null);
});

/** Kết quả máy chủ «thành công» (đã giải mã); `data` = phần `payload` của ReservationGuestSaveResultDTO. */
const okReply = (data, outcome = {}) => ({ outcome: { ok: true, code: '', field: '', message: '', ...outcome }, res: { data }, attempt: {} });
/** Hộp khách giả chạy save() / useCandidate() / blocked() / modeInvalid() THẬT; `methods` = lệnh ReservationService mà lần gửi gọi (addGuest / addNewGuest / updateGuestTime / removeGuest). */
function rig(over = {}) {
  const methods = [];
  const reply = over.reply ?? okReply({});
  const r = guestSaveBox(forms, gm, { ...over, deps: { sendWithIntent: async (_intent, _fingerprint, call) => { methods.push(call('req-1')); return reply; }, ...over.deps } });
  return { ...r, methods };
}
/** Đáp ứng thật khi tái hiện trên CSDL dev: «Created» mà KHÔNG có dòng khách (trường null bị máy chủ bỏ khỏi JSON). */
const REAL_CREATED = { reservationRoomId: 12, outcome: 'Created', nameMismatch: false, candidateIds: [], candidates: [], messages: [], isDuplicate: false, resultCode: 'OK' };
const SEX = { values: { sex: 0 } };
const LANDED = okReply({ customerId: 900, reservationRoomCustomerId: 31 });
const withCandidate = (over, value = 900) => { const r = rig({ ...SEX, step: 'duplicate', ...over }); r.form.addControl('candidateId', new forms.FormControl(value)); return r; };

test('nút ghi KHÔNG thoát im lặng (hành vi): guestSaveBlock + blocked() THẬT — thiếu quyền ⇒ dải báo «noRight» và KHÔNG gửi; khách sạn đổi / đang gửi ⇒ dừng; save() và useCandidate() đều đi qua blocked()', async () => {
  assert.equal(util.guestSaveBlock({ hotelChanged: false, busy: false, allowed: true }), null);
  assert.equal(util.guestSaveBlock({ hotelChanged: false, busy: false, allowed: false }), 'right');
  assert.equal(util.guestSaveBlock({ hotelChanged: true, busy: false, allowed: false }), 'hotel');
  assert.equal(util.guestSaveBlock({ hotelChanged: false, busy: true, allowed: true }), 'busy');
  const free = rig({ ...SEX, reply: LANDED });
  await free.x.save();
  assert.deepEqual([free.methods, free.calls.closed, free.x.serverNote], [['addNewGuest'], [true], null], 'có quyền, hộp rảnh, form hợp lệ ⇒ gửi lệnh «Thêm khách mới» (đối chứng của các ca chặn bên dưới)');
  const right = rig({ ...SEX, allowed: false });
  await right.x.save();
  assert.deepEqual([right.methods, right.x.serverNote, right.calls.reveals, right.calls.marks], [[], { tone: 'error', text: 'reservation.guest.noRight' }, 0, 1], 'thiếu quyền ManageGuest ⇒ dải lỗi ở cuối thân, KHÔNG gửi, không lộ lỗi ô; vẽ lại một lần');
  for (const [name, over] of [['khách sạn đã đổi', { hotelChanged: true }], ['đang gửi lệnh trước', { state: { busy: true } }]]) {
    const m = rig({ ...SEX, ...over });
    await m.x.save();
    assert.deepEqual([m.methods, m.calls.closed, m.x.serverNote], [[], [], null], `${name}: dừng (nút đã khoá + dải báo riêng), KHÔNG gửi lần hai`);
  }
  const candRight = withCandidate({ allowed: false });
  await candRight.x.useCandidate();
  assert.deepEqual([candRight.methods, candRight.x.serverNote], [[], { tone: 'error', text: 'reservation.guest.noRight' }], 'useCandidate() cũng đi qua blocked(): thiếu quyền ⇒ báo, KHÔNG gán hồ sơ');
  for (const [name, over] of [['khách sạn đã đổi', { hotelChanged: true }], ['đang gửi', { state: { busy: true } }]]) {
    const m = withCandidate(over);
    await m.x.useCandidate();
    assert.deepEqual([m.methods, m.x.serverNote], [[], null], `useCandidate: ${name} ⇒ dừng, không gán`);
  }
});

test('NGUYÊN NHÂN GỐC 2 (hành vi): máy chủ trả «Created» KHÔNG có dòng khách ⇒ hộp KHÔNG đóng như đã lưu, giữ giá trị + báo «chưa ghi»; hồ sơ trùng được xét TRƯỚC; chỉ chế độ «new» bị kiểm', async () => {
  assert.equal(util.newGuestLanded(REAL_CREATED), false);
  assert.equal(util.newGuestLanded({ ...REAL_CREATED, reservationRoomCustomerId: 0 }), false);
  assert.equal(util.newGuestLanded(null), false);
  assert.equal(util.newGuestLanded({ ...REAL_CREATED, customerId: 900, reservationRoomCustomerId: 31 }), true);
  const lost = rig({ ...SEX, reply: okReply(REAL_CREATED) });
  await lost.x.save();
  assert.deepEqual([lost.methods, lost.calls.closed, lost.calls.changed, lost.x.serverNote, lost.x.busy, lost.x.step, lost.x.form.getRawValue().fullName],
    [['addNewGuest'], [], 0, { tone: 'error', text: 'reservation.guest.failed' }, false, 'form', 'fdfsdf'], 'đúng đáp ứng thật ⇒ KHÔNG đóng, KHÔNG onChanged, báo chưa ghi, giữ giá trị đã nhập, mở nút ghi lại');
  const landed = rig({ ...SEX, reply: okReply({ ...REAL_CREATED, customerId: 900, reservationRoomCustomerId: 31 }) });
  await landed.x.save();
  assert.deepEqual([landed.calls.closed, landed.calls.changed, landed.x.serverNote], [[true], 1, null], 'có dòng khách ⇒ đóng hộp báo «đã đổi» cho màn chi tiết');
  const existing = rig({ ...SEX, reply: okReply({ ...REAL_CREATED, outcome: 'Existing', customerId: 900, candidateIds: [] }) });
  existing.form.addControl('candidateId', new forms.FormControl(null));
  await existing.x.save();
  assert.deepEqual([existing.x.step, existing.x.outcome, existing.x.candidates.map((c) => c.id), existing.form.get('candidateId').value, existing.calls.closed, existing.x.serverNote],
    ['duplicate', 'Existing', [900], 900, [], null], 'hồ sơ có sẵn (không có dòng khách) ⇒ sang bước hồ sơ trùng, KHÔNG bị báo «chưa ghi» — nhánh này kiểm TRƯỚC');
  const remove = rig({ ...SEX, data: { mode: 'remove', guest: { id: 7 } }, reply: okReply({}) });
  await remove.x.save();
  assert.deepEqual([remove.methods, remove.calls.closed, remove.x.serverNote], [['removeGuest'], [true], null], 'chế độ KHÁC «new» không cần «dòng khách mới» ⇒ vẫn đóng khi thành công');
});

test('NGUYÊN NHÂN GỐC 2 (BE nối dây): AddNewGuest gọi CMD-04 chế độ Apply; «Created» không mã ⇒ lỗi (test hành vi: ReservationGuest112Tests.cs)', (t) => {
  const svc = join(ROOT, '..', 'BE', 'Modules', 'App.Modules.PMS', 'Application', 'ReservationService.Guests.cs');
  if (!existsSync(svc)) return t.skip('không thấy ReservationService.Guests.cs');
  const cs = readFileSync(svc, 'utf8');
  assert.match(cs, /FindOrCreateAsync\(new FindOrCreateCustomerCommand\s*\{\s*Mode = ECustomerCommandMode\.Apply,/);
  // #116 (N1): mọi kết quả NGOÀI Created / Existing / Duplicate (gồm None) CŨNG ⇒ MsgGuestNotCreated; «Created» không mã vẫn ⇒ lỗi
  assert.match(cs, /if \(outcome\.Outcome is not \(ECustomerCommandOutcome\.Created or ECustomerCommandOutcome\.Existing or ECustomerCommandOutcome\.Duplicate\)\s*\|\|\s*\(outcome\.Outcome == ECustomerCommandOutcome\.Created && outcome\.CustomerId is null\)\)\s*return APIResponseWith<ReservationGuestSaveResultDTO>\.WithMessage\(false, ReservationRules\.MsgGuestNotCreated\);/);
});

test('Giới tính trống chặn gửi (hành vi): modeInvalid() thật — «new» thiếu Giới tính ⇒ KHÔNG gửi, lộ lỗi ô; chọn Nam (id 0) ⇒ gửi; ô của chế độ KHÁC không chặn; «ép tạo» (force) bỏ qua kiểm ô', async () => {
  const blockedNew = rig();
  await blockedNew.x.save();
  assert.deepEqual([blockedNew.methods, blockedNew.calls.reveals, blockedNew.calls.busyAtReveal, blockedNew.x.busy, blockedNew.x.serverNote], [[], 1, [false], false, null],
    'form «new» INVALID chỉ vì sex = null ⇒ không gửi; lộ lỗi dưới ô khi hộp chưa bận (con trỏ vào ô); không dải báo mơ hồ');
  const male = rig({ ...SEX, reply: LANDED });
  await male.x.save();
  assert.deepEqual([male.methods, male.calls.reveals], [['addNewGuest'], 0], 'Nam = id 0 là giá trị hợp lệ ⇒ gửi');
  const time = rig({ data: { mode: 'time', guest: { id: 7 } } });
  await time.x.save();
  assert.deepEqual([time.methods, time.calls.reveals], [['updateGuestTime'], 0], 'chế độ «time»: ô của chế độ «new» (Giới tính trống) KHÔNG chặn — chỉ ô trong GUEST_MODE_FIELDS[mode]');
  const forced = rig({ step: 'duplicate', values: {} });
  await forced.x.save(true);
  assert.deepEqual([forced.methods, forced.calls.reveals], [['addNewGuest'], 0], 'save(true) («Vẫn tạo hồ sơ mới») gửi KHÔNG kiểm ô và KHÔNG rơi vào nhánh «Dùng hồ sơ này»');
  const dup = withCandidate({}, 900);
  await dup.x.save();
  assert.deepEqual([dup.methods, dup.calls.closed], [['addGuest'], [true]], 'bước hồ sơ trùng + save() ⇒ đi đường «Dùng hồ sơ này» (gán khách có sẵn), không tạo hồ sơ mới');
  const none = withCandidate({}, null);
  await none.x.useCandidate();
  assert.deepEqual([none.methods, none.calls.reveals], [[], 1], 'chưa chọn hồ sơ ⇒ lộ lỗi «bắt buộc» dưới ô hồ sơ, không gán');
});

test('Giới tính = Ô CHỌN: sexOptions lấy danh mục `sexs` của lõi (trống khi chưa nạp)', () => {
  const sex = (categoryData) => guestBox(gm, ['get sexOptions('], { categoryData }).sexOptions;
  const items = [{ id: 0, name: 'Nam' }, { id: 1, name: 'Nữ' }];
  assert.deepEqual(sex({ sexs: items, nations: [{ id: 9 }] }), items, 'danh mục `sexs` của lõi (khuôn customer.model.ts CUSTOMER_CATEGORY.sex), không lấy danh mục khác');
  assert.deepEqual(sex({}), [], 'chưa có `sexs` ⇒ mảng rỗng (ô chọn không vỡ)');
  assert.deepEqual(sex(null), [], 'chưa nạp danh mục ⇒ mảng rỗng');
});

test('Giới tính = Ô CHỌN bắt buộc cạnh Họ tên (nối dây MẪU — thuộc tính của ct-field lõi; regex là công cụ đúng): cùng hàng, có nhãn, bỏ nhóm nút ẩn nhãn + dòng cảnh báo tay; bắt buộc đặt TRƯỚC getAllControlOptions', () => {
  const html = code(raw(DIR, 'guest', 'reservation-guest-form.component.html'));
  const ts = code(raw(DIR, 'guest', 'reservation-guest-form.component.ts'));
  assert.match(html, /<div class="g-form-row g-form-row--3">\s*<div class="g-col-2" data-field="fullName"><ct-field \[options\]="controlOptions\.fullName" prefixIcon="person" \/><\/div>\s*<ct-field data-field="sex" type="select" \[options\]="controlOptions\.sex" \[dataSource\]="sexOptions" valueField="id" nameField="name" \/>\s*<\/div>/,
    'Họ tên (2 cột) + Giới tính (1 cột) cùng MỘT hàng');
  const sexTag = html.match(/<ct-field data-field="sex"[^>]*\/>/)?.[0] ?? '';
  assert.ok(!/hideLabel|ariaLabel|\[label\]/.test(sexTag), 'ô có nhãn «Giới tính» + dấu * của lõi (không ẩn nhãn)');
  assert.ok(!/sexError|g-field__note--warn|type="choice"|sexAria/.test(html + ts), 'không còn nhóm nút / dòng cảnh báo tay / nhãn ẩn');
  // bắt buộc đặt trong constructor TRƯỚC initFormWithDto / getAllControlOptions ⇒ controlOptions.sex.required = true ⇒ dấu * + không có mục rỗng + lỗi dưới ô
  const ctor = ts.indexOf('for (const name of GUEST_REQUIRED[data.mode]) this.form.get(name)!.setValidators(Validators.required);');
  assert.ok(ctor > 0 && ctor < ts.indexOf("getAllControlOptions(this.form, 'reservation.guest.form')"), 'bắt buộc đặt trước khi dựng controlOptions');
  assert.equal(ts.match(/getAllControlOptions\(/g).length, 1, 'MỘT lần dựng controlOptions (không gọi initFormWithDto — hộp không có data.dto, nó chỉ dựng bộ options thứ hai rồi bị ghi đè)');
  assert.doesNotMatch(ts, /this\.initFormWithDto\(/);
  assert.ok(util.GUEST_REQUIRED.new.includes('sex'));
});

test('mọi ô của MODE_FIELDS đều có chỗ vẽ trong mẫu (ô chặn gửi luôn THẤY được — focusFirstInvalid #114 tìm theo DOM); ô bắt buộc của «new» vẽ bằng ct-field của lõi', () => {
  const html = code(raw(DIR, 'guest', 'reservation-guest-form.component.html'));
  for (const [mode, fields] of Object.entries(util.GUEST_MODE_FIELDS)) {
    for (const f of fields) assert.ok(html.includes(`data-field="${f}"`), `${mode}: thiếu data-field="${f}"`);
  }
  for (const f of util.GUEST_REQUIRED.new) assert.ok(html.includes(`[options]="controlOptions.${f}"`), `ô bắt buộc ${f} vẽ bằng ct-field (dấu * + lỗi dưới ô)`);
});

test('khớp BE + lõi: Sex là [Required] ở CustomerInputCommand; mục enum của lõi có Id / Name (valueField / nameField)', (t) => {
  if (!existsSync(BE)) return t.skip('không thấy CustomerInputCommand.cs');
  assert.match(readFileSync(BE, 'utf8'), /\[Required\(ErrorMessage = CustomerRules\.RequiredMessage\)\]\s*public ESex\? Sex \{ get; set; \}/);
  if (!existsSync(CORE_ENTRY)) return t.skip('không thấy CategoryEntry.cs của lõi');
  const core = readFileSync(CORE_ENTRY, 'utf8');
  assert.match(core, /Id\s*=\s*\(TId\)Convert\.ChangeType\(e, typeof\(TId\)\)/);
  assert.match(core, /Name\s*=\s*e\.ToDisplayName\(\)/);
});

test('i18n vi / en: khoá báo thiếu quyền + nhãn Giới tính; khoá nhãn ẩn đã gỡ', () => {
  for (const lang of ['vi', 'en']) {
    const j = i18n(lang);
    for (const k of ['guest.noRight', 'guest.form.sex']) assert.equal(typeof pick(j, `reservation.${k}`), 'string', `${lang}: reservation.${k}`);
    assert.equal(pick(j, 'reservation.guest.form.sexAria'), undefined, `${lang}: gỡ guest.form.sexAria`);
  }
});
