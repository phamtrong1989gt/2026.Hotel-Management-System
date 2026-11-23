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

test('sáu mã cấu hình đúng thứ tự danh mục (R-02-12-19) và khớp api.yaml / PRD của hợp đồng (khi có tệp)', (t) => {
  assert.deepEqual([...model.BINDING_CODES], ['ROOM_DAY', 'ROOM_HOUR', 'EAL_IN', 'EAL_OUT', 'CANCEL_FEE', 'COMPENSATION']);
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

test('buildSavePayload: ĐỦ ba khoá (null tường minh); hotelId chỉ là lựa chọn; serviceId trống / 0 / lạ ⇒ null (máy chủ báo REQUIRED, KHÔNG mặc định); bindingCode cắt khoảng trắng', () => {
  const p = util.buildSavePayload(' 4', ' ROOM_DAY ', '15');
  assert.deepEqual(Object.keys(JSON.parse(JSON.stringify(p))).sort(), ['bindingCode', 'hotelId', 'serviceId']);
  assert.deepEqual(p, { hotelId: 4, bindingCode: 'ROOM_DAY', serviceId: 15 });
  const none = util.buildSavePayload(null, 'EAL_IN', '');
  assert.deepEqual(none, { hotelId: null, bindingCode: 'EAL_IN', serviceId: null });
  assert.equal(util.buildSavePayload(1, 'EAL_IN', 0).serviceId, null);
  assert.equal(util.buildSavePayload(1, undefined, 3).bindingCode, '');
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
