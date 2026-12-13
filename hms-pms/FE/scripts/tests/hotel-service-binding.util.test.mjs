// =============================================================================
// hotel-service-binding.util.test.mjs — canh các HÀM THUẦN của màn «Gán dịch vụ cấu hình» (src/app/features/main/hotel-service-binding/hotel-service-binding.util.ts).
//   Vì sao: (1) thân SaveBinding không mang khách sạn (máy chủ suy từ vai trò) và không tự mặc định dịch vụ (thiếu ⇒ máy chủ báo REQUIRED, KHÔNG gán nhầm); (2) phản hồi SearchEligibleServices là DỮ LIỆU ngoài — phần tử lạ
//   phải bị bỏ chứ không làm hộp vỡ (fail-closed); (3) dòng CHƯA gán mới có nhãn «Chưa gán» + hậu quả, riêng ROOM_DAY thêm nhãn «Bắt buộc…».
//   Nguồn kiểm: hotel-service-binding.util.ts nạp bằng `typescript.transpileModule` (scripts/tests/_ts-loader.mjs; KHÔNG thêm gói npm, KHÔNG cần Angular / DOM).
//   Đột biến thử trên BẢN SAO (không sửa mã thật): đặt `HSB_UTIL_DIR` (thư mục module) trỏ tới bản sao đã bị phá.
//   Chạy: `npm run check:unit` (thuộc chuỗi `npm run check`) hoặc `node --test scripts/tests/hotel-service-binding.util.test.mjs`.
//   Giới hạn nói thẳng: chỉ kiểm hàm thuần — KHÔNG dựng component / gọi BE thật; NỐI DÂY màn ↔ hàm kiểm ở hotel-service-binding-wiring.test.mjs.
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { existsSync, readFileSync } from '../../../../../0.Core/src/Core/FE/tools/fe-overlay-fs.mjs';
import { join } from 'node:path';
import { APP, ROOT, loadTs } from './_ts-loader.mjs';

let util;
let model;
const cleanups = [];

before(async () => {
  const u = await loadTs(join(process.env.HSB_UTIL_DIR || join(APP, 'features', 'main', 'hotel-service-binding'), 'hotel-service-binding.util.ts'));
  util = u.mod;
  cleanups.push(u.cleanup);
  const m = await loadTs(join(APP, 'features', 'main', 'hotel-service-binding', 'hotel-service-binding.model.ts'));
  model = m.mod;
  cleanups.push(m.cleanup);
});

after(() => cleanups.forEach((fn) => fn?.()));

test('bảy mã cấu hình đúng thứ tự danh mục (R-02-12-19; DEPOSIT thêm CUỐI — R-02-12-20) và khớp api.yaml / PRD của hợp đồng (khi có tệp)', (t) => {
  assert.deepEqual([...model.BINDING_CODES], ['ROOM_DAY', 'ROOM_HOUR', 'EAL_IN', 'EAL_OUT', 'CANCEL_FEE', 'COMPENSATION', 'DEPOSIT']);
  assert.deepEqual([...model.BINDING_PAYMENT_CODES], ['DEPOSIT'], 'chỉ DEPOSIT dùng luật dịch vụ đặt cọc; sáu mã cũ giữ Revenue + RequireRoom');
  assert.equal(model.BINDING_REQUIRED_CODE, 'ROOM_DAY', 'ROOM_DAY là mã DUY NHẤT bắt buộc để qua kiểm tra sẵn sàng (R-02-12-11)');
  const api = join(ROOT, '..', '_contracts', 'modules', 'HotelServiceBinding', 'api.yaml');
  if (!existsSync(api)) return t.skip('repo không kèm hợp đồng');
  const text = readFileSync(api, 'utf8');
  const order = model.BINDING_CODES.map((c) => text.indexOf(c));
  assert.ok(order.every((i) => i >= 0), `api.yaml không nhắc đủ sáu mã: ${JSON.stringify(order)}`);
  assert.deepEqual([...order].sort((a, b) => a - b), order, 'thứ tự mã ở api.yaml khác thứ tự của FE');
});

test('isBindingCode: chỉ nhận đúng sáu mã (phân biệt hoa / thường); mã lạ / trống / không phải chuỗi ⇒ false', () => {
  for (const code of model.BINDING_CODES) assert.equal(util.isBindingCode(code), true);
  for (const bad of ['room_day', 'ROOM_DAYS', '', null, undefined, 1]) assert.equal(util.isBindingCode(bad), false);
});

test('positiveIdOrNull: Id số dương ⇒ số; chuỗi rỗng · 0 · âm · chuỗi lạ ⇒ null', () => {
  assert.equal(util.positiveIdOrNull('12'), 12);
  assert.equal(util.positiveIdOrNull(3), 3);
  for (const bad of ['', 0, -1, 'x', null, undefined]) assert.equal(util.positiveIdOrNull(bad), null);
});

test('buildSavePayload: ĐỦ ba khoá (null tường minh), KHÔNG mang khách sạn; serviceId trống / 0 / lạ ⇒ null (máy chủ báo REQUIRED, KHÔNG mặc định); bindingCode cắt khoảng trắng; expectedServiceId = dịch vụ đang thấy (A-142)', () => {
  const p = util.buildSavePayload(' ROOM_DAY ', '15', 9);
  assert.deepEqual(Object.keys(JSON.parse(JSON.stringify(p))).sort(), ['bindingCode', 'expectedServiceId', 'serviceId']);
  assert.deepEqual(p, { bindingCode: 'ROOM_DAY', serviceId: 15, expectedServiceId: 9 });
  const none = util.buildSavePayload('EAL_IN', '');
  assert.deepEqual(none, { bindingCode: 'EAL_IN', serviceId: null, expectedServiceId: null }, 'Gán dòng «Chưa gán» ⇒ expectedServiceId null TƯỜNG MINH (máy chủ so «đang trống»)');
  assert.equal(util.buildSavePayload('EAL_IN', 0).serviceId, null);
  assert.equal(util.buildSavePayload(undefined, 3).bindingCode, '');
  assert.equal(util.buildSavePayload('EAL_IN', 3, 0).expectedServiceId, null, 'Id 0 / âm không phải dịch vụ đang gán');
});

test('expectedServiceIdOf (A-142): dòng ĐÃ gán ⇒ Id dịch vụ; dòng «Chưa gán» ⇒ null kể cả khi còn sót serviceId; dữ liệu lạ ⇒ null', () => {
  assert.equal(util.expectedServiceIdOf({ isAssigned: true, serviceId: 12 }), 12);
  assert.equal(util.expectedServiceIdOf({ isAssigned: false, serviceId: 12 }), null);
  assert.equal(util.expectedServiceIdOf({ isAssigned: true, serviceId: null }), null);
  assert.equal(util.expectedServiceIdOf({ isAssigned: true, serviceId: 'x' }), null);
  assert.equal(util.expectedServiceIdOf(null), null);
  assert.equal(util.expectedServiceIdOf(undefined), null);
});

test('deleteParamsOf: query Bỏ gán chỉ mang dịch vụ đang thấy khi CÓ giá trị (không gửi chữ «null»), không mang khách sạn', () => {
  assert.deepEqual(util.deleteParamsOf(12), { expectedServiceId: 12 });
  assert.deepEqual(util.deleteParamsOf(' 3'), { expectedServiceId: 3 });
  for (const bad of [null, undefined, 0, -1, '']) assert.deepEqual(util.deleteParamsOf(bad), {}, 'thiếu dịch vụ đang thấy ⇒ không gửi (máy chủ từ chối — [Required])');
});

test('isStaleBindingReply: CHỈ phong bì lỗi gắn trường ExpectedServiceId (không phân biệt hoa / thường) là ERR-STATE; lỗi khác / thành công ⇒ false', () => {
  assert.equal(util.STALE_BINDING_FIELD, 'ExpectedServiceId');
  assert.equal(util.isStaleBindingReply({ ok: false, field: 'ExpectedServiceId' }), true);
  assert.equal(util.isStaleBindingReply({ ok: false, field: 'expectedServiceId' }), true);
  assert.equal(util.isStaleBindingReply({ ok: true, field: 'ExpectedServiceId' }), false);
  assert.equal(util.isStaleBindingReply({ ok: false, field: 'ServiceId' }), false, 'lỗi dưới ô Dịch vụ vẫn đặt dưới ô');
  assert.equal(util.isStaleBindingReply({ ok: false }), false);
  assert.equal(util.isStaleBindingReply(null), false);
});

test('contextChangeAction (khuôn Floor, lessons #25): chỉ sự kiện account; cùng đơn vị ⇒ reload; đơn vị khác ⇒ reset (bỏ dòng cũ của khách sạn trước)', () => {
  assert.equal(util.contextChangeAction('account', 21, 21), 'reload');
  assert.equal(util.contextChangeAction('account', 21, 30), 'reset');
  assert.equal(util.contextChangeAction('account', null, 0), 'reload', 'null và 0 cùng nghĩa «chưa có đơn vị»');
  assert.equal(util.contextChangeAction('account', null, 30), 'reset');
  assert.equal(util.contextChangeAction('language', 21, 30), 'ignore');
  assert.equal(util.contextChangeAction(undefined, 21, 30), 'ignore');
});

test('dialogShouldLock (A-145, hộp Gán / Đổi): CHỈ sự kiện account mà khách sạn THẬT SỰ đổi (đơn vị khác lúc mở) và hộp chưa khoá ⇒ khoá; làm mới cùng đơn vị / sự kiện khác / đã khoá ⇒ không', () => {
  assert.equal(util.dialogShouldLock('account', false, 21, 30), true, 'đổi khách sạn ⇒ khoá');
  assert.equal(util.dialogShouldLock('account', false, 21, 21), false, 'làm mới tài khoản cùng đơn vị ⇒ KHÔNG khoá');
  assert.equal(util.dialogShouldLock('account', false, null, 0), false, 'null và 0 cùng nghĩa «chưa có đơn vị» (như sameHotel)');
  assert.equal(util.dialogShouldLock('account', false, undefined, 30), true);
  assert.equal(util.dialogShouldLock('account', true, 21, 30), false, 'đã khoá ⇒ không báo lần hai');
  assert.equal(util.dialogShouldLock('language', false, 21, 30), false, 'sự kiện khác ⇒ bỏ qua');
  assert.equal(util.dialogShouldLock(undefined, false, 21, 30), false);
});

test('eligibleOptionsOf: đọc Giá · Thuế · Phí · IsNET; thiếu ⇒ 0 / false; bỏ phần tử lạ / trùng id; displayName thiếu ⇒ «Mã - Tên»', () => {
  const out = util.eligibleOptionsOf([
    { id: 1, code: 'P1', name: 'Phòng 1', serviceTypeName: 'Phòng', price: 500000, taxRate: 8, serviceCharge: 5, isNET: true },
    { id: 1, code: 'DUP' },
    { id: 2, code: 'P2', name: 'Phòng 2' },
    { id: 'x' }, null,
  ]);
  assert.equal(out.length, 2);
  assert.deepEqual(out[0], { id: 1, code: 'P1', name: 'Phòng 1', displayName: 'P1 - Phòng 1', serviceTypeName: 'Phòng', price: 500000, taxRate: 8, serviceCharge: 5, isNET: true });
  assert.deepEqual([out[1].price, out[1].taxRate, out[1].serviceCharge, out[1].isNET], [0, 0, 0, false]);
  assert.deepEqual(util.eligibleOptionsOf('x'), []);
});

test('choiceRowsOf: dịch vụ đang gán đứng đầu và được đánh dấu; chữ Giá · Thuế · Phí theo định dạng Việt Nam; giữ Giá đã gồm thuế phí (R-02-12-13); không trùng', () => {
  const options = [
    { id: 1, code: 'A1', name: 'A', serviceTypeName: 'Phòng', price: 500000, taxRate: 8, serviceCharge: 5.5, isNET: true },
    { id: 9, code: 'B9', name: 'B', serviceTypeName: 'Khác', price: 300, taxRate: 10, serviceCharge: 0, isNET: false },
  ];
  const current = { isAssigned: true, serviceId: 9, serviceName: 'B cũ', price: 1, taxRate: 1, serviceCharge: 1, isNET: true };
  const rows = util.choiceRowsOf(options, current);
  assert.deepEqual(rows.map((r) => [r.id, r.isCurrent]), [[9, true], [1, false]]);
  assert.deepEqual(rows[0], { id: 9, code: 'B9', name: 'B', typeName: 'Khác', priceText: '300', taxText: '10%', chargeText: '0%', isNET: false, isCurrent: true }, 'số mới từ danh sách, không lấy số cũ của dòng lưới');
  assert.deepEqual([rows[1].priceText, rows[1].chargeText], ['500.000', '5,5%']);
});

test('choiceRowsOf: dịch vụ đang gán không còn trong danh sách vẫn hiện (lấy từ dòng lưới); không trùng; Gán mới không ghim gì', () => {
  const listed = [{ id: 2, code: 'B', name: 'Ăn sáng', serviceTypeName: 'Ăn uống', price: 1, taxRate: 0, serviceCharge: 0, isNET: false }];
  const current = { isAssigned: true, serviceId: 9, serviceName: 'Cũ', price: 1, taxRate: 0, serviceCharge: 0, isNET: false };
  assert.deepEqual(util.choiceRowsOf(listed, current).map((r) => [r.id, r.typeName]), [[9, ''], [2, 'Ăn uống']]);
  assert.equal(util.choiceRowsOf([], current)[0].name, 'Cũ');
  assert.deepEqual(util.choiceRowsOf(listed, null).map((r) => [r.id, r.isCurrent]), [[2, false]]);
  assert.deepEqual(util.choiceRowsOf([], { isAssigned: false, serviceId: 9 }), [], 'dòng chưa gán còn sót serviceId ⇒ không ghim');
});

test('typeItemsOf + filterChoiceRows: loại không trùng, xếp theo tiếng Việt; lọc theo tên HOẶC mã và theo loại, ô trống không lọc', () => {
  const rows = [
    { id: 1, code: 'DV01', name: 'Giặt ủi', typeName: 'Giặt là' },
    { id: 2, code: 'DV02', name: 'Ăn sáng', typeName: 'Ăn uống' },
    { id: 3, code: 'DV03', name: 'Ăn tối', typeName: 'Ăn uống' },
    { id: 4, code: 'DV04', name: 'Cũ', typeName: '' },
  ];
  assert.deepEqual(util.typeItemsOf(rows), [{ id: 'Ăn uống', name: 'Ăn uống' }, { id: 'Giặt là', name: 'Giặt là' }]);
  const fold = (s) => s.normalize('NFD').replace(/[\u0300-\u036f]/g, '').replace(/đ/gi, 'd').toLowerCase();
  const matches = (fields, keyword) => fields.some((f) => fold(f).includes(fold(keyword)));
  const ids = (find) => util.filterChoiceRows(rows, find, matches).map((r) => r.id);
  assert.deepEqual(ids({}), [1, 2, 3, 4]);
  assert.deepEqual(ids({ name: 'an sang' }), [2], 'không cần gõ dấu');
  assert.deepEqual(ids({ name: 'dv01' }), [1], 'khớp mã');
  assert.deepEqual(ids({ typeName: 'Ăn uống' }), [2, 3]);
  assert.deepEqual(ids({ typeName: 'Ăn uống', name: 'toi' }), [3]);
  assert.deepEqual(ids({ name: '  ', typeName: '' }), [1, 2, 3, 4]);
});

test('priceModeOf: mọi dịch vụ giống nhau thì nói một lần ở tiêu đề cột; lẫn lộn, rỗng hoặc danh sách chạm trần ⇒ ghi từng dòng', () => {
  const net = { isNET: true }, gross = { isNET: false };
  assert.equal(util.priceModeOf([net, net], false), 'net');
  assert.equal(util.priceModeOf([gross], false), 'gross');
  assert.equal(util.priceModeOf([net, gross], false), 'mixed');
  assert.equal(util.priceModeOf([], false), 'mixed');
  assert.equal(util.priceModeOf([net, net], true), 'mixed', 'còn dịch vụ chưa thấy ⇒ không nói chung');
});

test('Định dạng Việt Nam: 10.5 → «10,5», phần trăm «10,5%»; trống / lạ ⇒ rỗng (lưới) hoặc «—» (khối xem trước)', () => {
  assert.equal(util.formatVnNumber(10.5), '10,5');
  assert.equal(util.formatVnNumber('8'), '8');
  assert.equal(util.formatVnNumber(null), '');
  assert.equal(util.formatPercent(10.5), '10,5%');
  assert.equal(util.formatPercent(0), '0%');
  assert.equal(util.formatPercent(undefined), '—');
  assert.ok(!util.formatPercent(7.25).includes('.'));
});

test('withBindingTexts gắn Thuế / Phí theo định dạng Việt Nam (taxRateText / serviceChargeText); dòng chưa gán (null) ⇒ rỗng; số thô giữ nguyên', () => {
  const texts = { meaning: (c) => c, consequence: (c) => c, unassigned: 'u', required: 'r' };
  const rows = [{ bindingCode: 'ROOM_DAY', isAssigned: true, taxRate: 10.5, serviceCharge: 5 }, { bindingCode: 'EAL_IN', isAssigned: false, taxRate: null, serviceCharge: null }];
  util.withBindingTexts(rows, texts);
  assert.deepEqual([rows[0].taxRateText, rows[0].serviceChargeText], ['10,5', '5']);
  assert.deepEqual([rows[1].taxRateText, rows[1].serviceChargeText], ['', '']);
  assert.equal(rows[0].taxRate, 10.5);
});

test('withBindingTexts: dòng CHƯA gán có nhãn «Chưa gán» + hậu quả; ROOM_DAY chưa gán thêm nhãn «Bắt buộc…»; dòng ĐÃ gán sạch cả ba; mã lạ không có ý nghĩa / hậu quả', () => {
  const texts = { meaning: (c) => `M:${c}`, consequence: (c) => `C:${c}`, unassigned: 'Chưa gán', required: 'Bắt buộc' };
  const rows = [
    { bindingCode: 'ROOM_DAY', isAssigned: false },
    { bindingCode: 'ROOM_HOUR', isAssigned: false },
    { bindingCode: 'EAL_IN', isAssigned: true },
    { bindingCode: 'LẠ', isAssigned: false },
  ];
  util.withBindingTexts(rows, texts);
  assert.deepEqual([rows[0].meaning, rows[0].unassignedLabel, rows[0].consequence, rows[0].requiredLabel], ['M:ROOM_DAY', 'Chưa gán', 'C:ROOM_DAY', 'Bắt buộc']);
  assert.deepEqual([rows[1].unassignedLabel, rows[1].consequence, rows[1].requiredLabel], ['Chưa gán', 'C:ROOM_HOUR', ''], 'chỉ ROOM_DAY có nhãn «Bắt buộc»');
  assert.deepEqual([rows[2].meaning, rows[2].unassignedLabel, rows[2].consequence, rows[2].requiredLabel], ['M:EAL_IN', '', '', ''], 'đã gán ⇒ không nhãn / hậu quả');
  assert.deepEqual([rows[3].meaning, rows[3].unassignedLabel, rows[3].consequence], ['', '', '']);
});

test('câu «chưa có dịch vụ phù hợp» theo mã: DEPOSIT dùng câu luật đặt cọc (R-02-12-20), sáu mã cũ giữ câu Revenue + RequireRoom', () => {
  assert.equal(util.noEligibleKey('DEPOSIT'), 'hotel-service-binding.note.noEligibleDeposit');
  for (const code of ['ROOM_DAY', 'ROOM_HOUR', 'EAL_IN', 'EAL_OUT', 'CANCEL_FEE', 'COMPENSATION', 'LA', null]) assert.equal(util.noEligibleKey(code), 'hotel-service-binding.note.noEligible', String(code));
});
