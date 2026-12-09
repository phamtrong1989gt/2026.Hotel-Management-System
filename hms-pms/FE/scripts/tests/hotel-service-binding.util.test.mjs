// =============================================================================
// hotel-service-binding.util.test.mjs — canh các HÀM THUẦN của màn «Gán dịch vụ cấu hình» (src/app/features/main/hotel-service-binding/hotel-service-binding.util.ts).
//   Vì sao: (1) `hotelId` chỉ là LỰA CHỌN (A-88) — thân SaveBinding không được tự mặc định Id / dịch vụ (thiếu ⇒ máy chủ báo REQUIRED, KHÔNG gán nhầm); (2) phản hồi SearchHotels / SearchEligibleServices là DỮ LIỆU ngoài — phần tử lạ
//   phải bị bỏ chứ không làm hộp vỡ (fail-closed); (3) khách sạn CHỌN SẴN ở ô lọc phải là khách sạn của vai trò (`isCurrent`), không phải mục đầu tiên bất kỳ; (4) dòng CHƯA gán mới có nhãn «Chưa gán» + hậu quả, riêng ROOM_DAY thêm nhãn «Bắt buộc…».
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

test('hotelOptionsOf: bỏ phần tử lạ (không đối tượng · id không dương · trùng id); displayName thiếu ⇒ «Mã - Tên»; phản hồi không phải mảng ⇒ rỗng', () => {
  assert.deepEqual(util.hotelOptionsOf(null), []);
  assert.deepEqual(util.hotelOptionsOf({ id: 1 }), []);
  const out = util.hotelOptionsOf([
    null, 'x', { id: 0 }, { id: -3 }, { id: 'abc' },
    { id: 2, code: 'HN', name: 'Hà Nội', displayName: 'HN - Hà Nội', isCurrent: true },
    { id: 2, code: 'DUP', name: 'dup' },
    { id: 5, code: 'SG', name: 'Sài Gòn' },
  ]);
  assert.deepEqual(out.map((h) => h.id), [2, 5]);
  assert.equal(out[0].isCurrent, true);
  assert.equal(out[1].displayName, 'SG - Sài Gòn');
  assert.equal(out[1].isCurrent, false);
});

test('initialHotelId: chọn sẵn khách sạn `isCurrent` của vai trò (KHÔNG phải mục đầu); không có mà chỉ MỘT mục ⇒ mục đó; nhiều mục không đánh dấu ⇒ null (để máy chủ dùng khách sạn của vai trò); danh sách rỗng ⇒ null', () => {
  const hotels = [{ id: 1, isCurrent: false }, { id: 7, isCurrent: true }, { id: 9, isCurrent: false }];
  assert.equal(util.initialHotelId(hotels), 7);
  assert.equal(util.initialHotelId([{ id: 4, isCurrent: false }]), 4);
  assert.equal(util.initialHotelId([{ id: 4, isCurrent: false }, { id: 5, isCurrent: false }]), null);
  assert.equal(util.initialHotelId([]), null);
});

test('hotelIdOrNull: Id số dương ⇒ số; mục «tất cả» (chuỗi rỗng) · 0 · âm · chuỗi lạ ⇒ null', () => {
  assert.equal(util.hotelIdOrNull('12'), 12);
  assert.equal(util.hotelIdOrNull(3), 3);
  for (const bad of ['', 0, -1, 'x', null, undefined]) assert.equal(util.hotelIdOrNull(bad), null);
});

test('buildSavePayload: ĐỦ bốn khoá (null tường minh); hotelId chỉ là lựa chọn; serviceId trống / 0 / lạ ⇒ null (máy chủ báo REQUIRED, KHÔNG mặc định); bindingCode cắt khoảng trắng; expectedServiceId = dịch vụ đang thấy (A-142)', () => {
  const p = util.buildSavePayload(' 4', ' ROOM_DAY ', '15', 9);
  assert.deepEqual(Object.keys(JSON.parse(JSON.stringify(p))).sort(), ['bindingCode', 'expectedServiceId', 'hotelId', 'serviceId']);
  assert.deepEqual(p, { hotelId: 4, bindingCode: 'ROOM_DAY', serviceId: 15, expectedServiceId: 9 });
  const none = util.buildSavePayload(null, 'EAL_IN', '');
  assert.deepEqual(none, { hotelId: null, bindingCode: 'EAL_IN', serviceId: null, expectedServiceId: null }, 'Gán dòng «Chưa gán» ⇒ expectedServiceId null TƯỜNG MINH (máy chủ so «đang trống»)');
  assert.equal(util.buildSavePayload(1, 'EAL_IN', 0).serviceId, null);
  assert.equal(util.buildSavePayload(1, undefined, 3).bindingCode, '');
  assert.equal(util.buildSavePayload(1, 'EAL_IN', 3, 0).expectedServiceId, null, 'Id 0 / âm không phải dịch vụ đang gán');
});

test('expectedServiceIdOf (A-142): dòng ĐÃ gán ⇒ Id dịch vụ; dòng «Chưa gán» ⇒ null kể cả khi còn sót serviceId; dữ liệu lạ ⇒ null', () => {
  assert.equal(util.expectedServiceIdOf({ isAssigned: true, serviceId: 12 }), 12);
  assert.equal(util.expectedServiceIdOf({ isAssigned: false, serviceId: 12 }), null);
  assert.equal(util.expectedServiceIdOf({ isAssigned: true, serviceId: null }), null);
  assert.equal(util.expectedServiceIdOf({ isAssigned: true, serviceId: 'x' }), null);
  assert.equal(util.expectedServiceIdOf(null), null);
  assert.equal(util.expectedServiceIdOf(undefined), null);
});

test('deleteParamsOf: query Bỏ gán chỉ mang khoá CÓ giá trị (không gửi chữ «null»); hotelId + expectedServiceId số dương', () => {
  assert.deepEqual(util.deleteParamsOf(3, 12), { hotelId: 3, expectedServiceId: 12 });
  assert.deepEqual(util.deleteParamsOf(null, 12), { expectedServiceId: 12 }, 'hotelId null = khách sạn của vai trò (máy chủ tự suy)');
  assert.deepEqual(util.deleteParamsOf(' 3', null), { hotelId: 3 }, 'thiếu dịch vụ đang thấy ⇒ không gửi (máy chủ từ chối — [Required])');
  assert.deepEqual(util.deleteParamsOf(0, -1), {});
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

test('contextChangeAction (khuôn Floor, lessons #25): chỉ sự kiện account; cùng đơn vị ⇒ reload (giữ khách sạn đang chọn); đơn vị khác ⇒ reset (bỏ hotelId cũ — Id cũ ⇒ 403)', () => {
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

test('acceptHotels: danh sách về muộn sau khi ĐỔI khách sạn ⇒ bỏ (không chọn sẵn Id khách sạn cũ); đúng lượt ⇒ giữ lựa chọn của người dùng, chưa chọn ⇒ khách sạn của vai trò; SearchHotels lỗi (rỗng) ⇒ hotelId giữ nguyên', () => {
  const list = [{ id: 7, code: 'B', name: 'B', displayName: 'B', isCurrent: false }, { id: 5, code: 'A', name: 'A', displayName: 'A', isCurrent: true }];
  assert.equal(util.acceptHotels(0, 1, null, list), null, 'lượt cũ ⇒ bỏ');
  assert.deepEqual(util.acceptHotels(1, 1, null, list), { hotels: list, hotelId: 5 });
  assert.equal(util.acceptHotels(1, 1, 7, list).hotelId, 7, 'giữ khách sạn người dùng đã chọn');
  assert.deepEqual(util.acceptHotels(2, 2, null, []), { hotels: [], hotelId: null }, 'SearchHotels lỗi ⇒ null = khách sạn của vai trò, KHÔNG Id cũ');
  const accepted = util.acceptHotels(1, 1, null, list);
  assert.notEqual(accepted.hotels, list, 'bản sao — không giữ tham chiếu mảng của lượt trước');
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

test('previewOf: tra Giá · Thuế · Phí của dịch vụ đang chọn từ danh sách đủ điều kiện; không có ⇒ dùng CHÍNH dòng đang Đổi nếu cùng Id; còn lại null (khối xem trước ẩn)', () => {
  const options = [{ id: 1, price: 100, taxRate: 8, serviceCharge: 5, isNET: true }];
  assert.deepEqual(util.previewOf('1', options, null), { price: 100, taxRate: 8, serviceCharge: 5, isNET: true });
  const current = { serviceId: 9, price: 300, taxRate: 10, serviceCharge: 0, isNET: true };
  assert.deepEqual(util.previewOf(9, options, current), { price: 300, taxRate: 10, serviceCharge: 0, isNET: true });
  assert.equal(util.previewOf(9, options, null), null, 'Gán mới mà danh sách không có ⇒ không bịa số');
  assert.equal(util.previewOf(null, options, current), null);
  assert.equal(util.previewOf(2, options, current), null, 'Id khác dòng đang Đổi ⇒ không dùng nhầm');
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
