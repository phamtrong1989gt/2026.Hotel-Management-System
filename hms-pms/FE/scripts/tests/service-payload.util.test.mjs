// =============================================================================
// service-payload.util.test.mjs — canh các HÀM THUẦN của màn Dịch vụ (src/app/features/main/service/service-payload.util.ts).
//   Vì sao: luật theo Bản chất của loại (R-02-10-7), bool bắt buộc KHÔNG điền sẵn (R-02-10-24, bài học falsy), Thêm ≠ Sửa (Sửa KHÔNG mang loại · giá · thuế · phí · IsNET — R-02-10-5/15), miền Thuế / Phí 0–100 ≤ 2 chữ số
//   thập phân (A-87), cảnh báo mềm M7 / M8 và «Đổi thuế suất / phí hàng loạt» (Payment bị bỏ qua) đều là luật FE tự làm (khung SLS chưa có khoá — GAP G1 / G5) — sai ở đây là gửi lên máy chủ thân sai luật HOẶC lặng lẽ mặc định
//   `false` cho ô «Vào tiền mặt» (máy chủ coi như người dùng đã chọn Không).
//   Nguồn kiểm: service-payload.util.ts nạp bằng `typescript.transpileModule` (scripts/tests/_ts-loader.mjs; KHÔNG thêm gói npm, KHÔNG cần Angular / DOM).
//   Chạy: `npm run check:unit` (thuộc chuỗi `npm run check`) hoặc `node --test scripts/tests/service-payload.util.test.mjs`.
//   Đột biến thử trên BẢN SAO (không sửa mã thật): đặt `SERVICE_UTIL_DIR` (thư mục module) trỏ tới bản sao đã bị phá.
//   Giới hạn nói thẳng: chỉ kiểm hàm thuần — KHÔNG dựng component / gọi BE thật (luồng hộp xác nhận lần lượt, khoá ô theo cờ là hành vi lúc chạy; phần NỐI DÂY kiểm ở service-wiring.test.mjs).
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { existsSync, readFileSync } from '../../../../../0.Core/src/Core/FE/tools/fe-overlay-fs.mjs';
import { join } from 'node:path';
import { APP, ROOT, loadTs } from './_ts-loader.mjs';

let util;
let cleanup;

before(async () => {
  const u = await loadTs(join(process.env.SERVICE_UTIL_DIR || join(APP, 'features', 'main', 'service'), 'service-payload.util.ts'));
  util = u.mod;
  cleanup = u.cleanup;
});

after(() => cleanup?.());

const lowerFirst = (s) => s.charAt(0).toLowerCase() + s.slice(1);
const wireKeys = (obj) => Object.keys(JSON.parse(JSON.stringify(obj))).sort();
const CREATE_KEYS = ['serviceTypeId', 'code', 'name', 'unitId', 'price', 'taxRate', 'serviceCharge', 'isNET', 'billType', 'isAllowEditPrice', 'isDiscountTrans', 'isCash', 'requirePaymentRef', 'warehouseId', 'validFrom', 'validTo', 'status'].sort();
const EDIT_KEYS = ['id', 'code', 'name', 'unitId', 'billType', 'isAllowEditPrice', 'isDiscountTrans', 'isCash', 'requirePaymentRef', 'warehouseId', 'validFrom', 'validTo', 'status'].sort();
const PRICING_KEYS = ['id', 'price', 'taxRate', 'serviceCharge', 'isNET'].sort();

const REVENUE = 0;
const PAYMENT = 1;
const KIND = { Payment: 0, Deposit: 1, Refund: 2, Receivable: 3 };

test('Đổi VAI TRÒ (account) bỏ ô lọc «Loại dịch vụ» của khách sạn cũ (đúng tham số mà cột khai); ngữ cảnh khác giữ nguyên bộ lọc', () => {
  const component = readFileSync(join(process.env.SERVICE_UTIL_DIR || join(APP, 'features', 'main', 'service'), 'service.component.ts'), 'utf8');
  const param = /col\('serviceTypeName',[^\n]*param: '(\w+)'/.exec(component)?.[1];
  assert.ok(param, 'không đọc được tham số lọc của cột Loại dịch vụ');
  for (const change of [{ kind: 'catalog', manual: true }, { kind: 'catalog' }, { kind: 'department' }]) {
    const params = { [param]: 7, code: 'A' };
    util.dropServiceTypeFilter(change, params);
    assert.deepEqual(params, { [param]: 7, code: 'A' }, JSON.stringify(change));
  }
  const params = { [param]: 7, code: 'A', pageIndex: 2 };
  util.dropServiceTypeFilter({ kind: 'account' }, params);
  assert.deepEqual(params, { code: 'A', pageIndex: 2 });
});

test('hợp đồng không trôi: danh sách khoá của ba lệnh khớp api.yaml (dòng `fields: [...]` của CreateServiceCommand / EditServiceCommand / ChangeServicePricingCommand, khi có tệp hợp đồng)', (t) => {
  const yaml = join(ROOT, '..', '_contracts', 'modules', 'Service', 'api.yaml');
  if (!existsSync(yaml)) return t.skip('repo không kèm hợp đồng');
  const text = readFileSync(yaml, 'utf8');
  const fieldsOf = (name) => {
    const m = new RegExp(`${name}:\\s*\\n(?:[^\\n]*\\n)*?\\s*fields:\\s*\\[([^\\]]*)\\]`).exec(text);
    return m ? m[1].split(',').map((s) => lowerFirst(s.trim())).filter(Boolean).sort() : null;
  };
  const create = fieldsOf('CreateServiceCommand');
  const edit = fieldsOf('EditServiceCommand');
  const pricing = fieldsOf('ChangeServicePricingCommand');
  if (!create || !edit || !pricing) return t.skip('api.yaml không còn khối `fields:` của lệnh — cập nhật test cùng lúc');
  assert.deepEqual(create, CREATE_KEYS.filter((k) => k !== 'id'), 'CreateServiceCommand ≠ khoá của test — cập nhật service-payload.util.ts + test cùng lúc');
  // A-142: `expectedUpdatedDate` có trong lệnh Sửa / Đổi giá nhưng KHÔNG do hàm dựng thân gắn — hộp gắn LÚC GỬI bằng withEditStamp(payload, data.dto) (service-wiring test A-142).
  for (const [name, keys] of [['EditServiceCommand', edit], ['ChangeServicePricingCommand', pricing]]) assert.ok(keys.includes('expectedUpdatedDate'), `${name} thiếu ExpectedUpdatedDate (A-142)`);
  assert.deepEqual(edit.filter((k) => k !== 'expectedUpdatedDate'), EDIT_KEYS, 'EditServiceCommand ≠ khoá của test');
  assert.deepEqual(pricing.filter((k) => k !== 'expectedUpdatedDate'), PRICING_KEYS, 'ChangeServicePricingCommand ≠ khoá của test');
  assert.ok(!create.includes('expectedUpdatedDate'), 'lệnh Thêm không mang mốc');
});

// ── Thêm / Sửa: khoá, Bản chất, bool bắt buộc ───────────────────────────────────────────────────────────────────

const REVENUE_RAW = { serviceTypeId: '7', code: '  SVC1 ', name: ' Giặt là  ', unitId: 3, price: 150000, taxRate: 10.5, serviceCharge: 5, isNET: true, billType: 0, isAllowEditPrice: false, isDiscountTrans: false, warehouseId: 9, validFrom: new Date(2026, 10, 1), validTo: new Date(2026, 10, 30), isCash: false, requirePaymentRef: true, status: true };

test('Thêm Doanh thu: MỌI khoá có mặt; Mã / Tên cắt khoảng trắng; kho + ngày hiệu lực bị bỏ khi không «Theo từng sản phẩm» / không Discount; KHÔNG `hotelId`', () => {
  const p = util.buildCreatePayload(REVENUE_RAW, REVENUE, null);
  assert.deepEqual(wireKeys(p), CREATE_KEYS, 'phải đủ khoá (null tường minh — JSON.stringify bỏ khoá undefined)');
  assert.equal(p.code, 'SVC1');
  assert.equal(p.name, 'Giặt là');
  assert.equal(p.serviceTypeId, 7, 'Id từ ô chọn có thể là chuỗi ⇒ ép số');
  assert.equal(p.taxRate, 10.5);
  assert.equal(p.warehouseId, null, 'Cách ghi bill = Mặc định ⇒ Kho xuất về trống (R-02-10-30)');
  assert.equal(p.validFrom, null);
  assert.equal(p.validTo, null);
  assert.equal(p.isCash, null, 'Doanh thu không có «Vào tiền mặt» — KHÔNG gửi giá trị thừa');
  assert.equal(p.requirePaymentRef, null);
  assert.ok(!('hotelId' in p), 'HotelId do máy chủ suy từ vai trò (A-83)');
});

test('Thêm Doanh thu «Theo từng sản phẩm» giữ kho xuất; Giao dịch Discount ép Cách ghi bill = 0, bỏ kho, GIỮ hai ngày (yyyy-MM-dd theo ngày địa phương)', () => {
  const items = util.buildCreatePayload({ ...REVENUE_RAW, billType: 1 }, REVENUE, null);
  assert.equal(items.billType, 1);
  assert.equal(items.warehouseId, 9);
  const discount = util.buildCreatePayload({ ...REVENUE_RAW, billType: 1, isDiscountTrans: true }, REVENUE, null);
  assert.equal(discount.isDiscountTrans, true);
  assert.equal(discount.billType, 0, 'Discount ⇒ Cách ghi bill PHẢI là 0 (R-02-10-22)');
  assert.equal(discount.warehouseId, null);
  assert.equal(discount.validFrom, '2026-11-01');
  assert.equal(discount.validTo, '2026-11-30');
});

test('Thêm Thanh toán: các ô Doanh thu về null / false (R-02-10-7); «Vào tiền mặt» CHỈ true / false thật — chưa chọn ⇒ null, KHÔNG mặc định false (bẫy falsy)', () => {
  const none = util.buildCreatePayload({ code: 'TM', name: 'Tiền mặt', status: true, isCash: null, price: 999, taxRate: 10, unitId: 3, isDiscountTrans: true, warehouseId: 4 }, PAYMENT, KIND.Payment);
  assert.equal(none.isCash, null, 'chưa chọn Có / Không ⇒ null ⇒ máy chủ báo «Chọn Có hoặc Không…»');
  for (const k of ['price', 'taxRate', 'serviceCharge', 'isNET', 'unitId', 'warehouseId', 'validFrom', 'validTo']) assert.equal(none[k], null, `${k} phải null ở Payment`);
  assert.equal(none.isDiscountTrans, false);
  assert.equal(none.isAllowEditPrice, false);
  assert.equal(none.billType, 0);
  assert.equal(util.buildCreatePayload({ code: 'a', name: 'b', isCash: false }, PAYMENT, KIND.Payment).isCash, false);
  assert.equal(util.buildCreatePayload({ code: 'a', name: 'b', isCash: true }, PAYMENT, KIND.Payment).isCash, true);
  assert.equal(util.buildCreatePayload({ code: 'a', name: 'b', isCash: 'false' }, PAYMENT, KIND.Payment).isCash, null, 'chuỗi lạ KHÔNG phải bool thật');
});

test('Thanh toán loại Ghi công nợ (3): ô «Vào tiền mặt» ẩn ⇒ gửi false (R-02-10-25) và mã tham chiếu hiện ngay; loại 0 · 1 · 2 chỉ gửi mã tham chiếu khi «Vào tiền mặt» = Không (R-02-10-28)', () => {
  const recv = util.buildCreatePayload({ code: 'a', name: 'b', isCash: null, requirePaymentRef: true }, PAYMENT, KIND.Receivable);
  assert.equal(recv.isCash, false);
  assert.equal(recv.requirePaymentRef, true);
  const cashYes = util.buildCreatePayload({ code: 'a', name: 'b', isCash: true, requirePaymentRef: true }, PAYMENT, KIND.Payment);
  assert.equal(cashYes.requirePaymentRef, null, 'Có tiền mặt ⇒ ô mã tham chiếu ẩn ⇒ không gửi (máy chủ lưu false)');
  const cashNo = util.buildCreatePayload({ code: 'a', name: 'b', isCash: false, requirePaymentRef: false }, PAYMENT, KIND.Deposit);
  assert.equal(cashNo.requirePaymentRef, false, 'người dùng bỏ tick ⇒ gửi false thật');
});

test('Sửa: KHÔNG serviceTypeId / price / taxRate / serviceCharge / isNET (R-02-10-5/15); isCash / requirePaymentRef null ⇒ máy chủ GIỮ giá trị đang lưu; mọi khoá luôn có mặt', () => {
  const e = util.buildEditPayload(REVENUE_RAW, 12, REVENUE, null);
  assert.deepEqual(wireKeys(e), EDIT_KEYS);
  for (const k of ['serviceTypeId', 'price', 'taxRate', 'serviceCharge', 'isNET', 'hotelId']) assert.ok(!(k in e), `lệnh Sửa không được mang ${k}`);
  assert.equal(e.id, 12);
  assert.equal(e.isCash, null);
  const pay = util.buildEditPayload({ code: 'a', name: 'b', isCash: false, requirePaymentRef: true, status: false }, 5, PAYMENT, KIND.Refund);
  assert.equal(pay.isCash, false);
  assert.equal(pay.requirePaymentRef, true);
  assert.equal(pay.status, false);
  const recv = util.buildEditPayload({ code: 'a', name: 'b', isCash: false, requirePaymentRef: true }, 6, PAYMENT, KIND.Receivable);
  assert.equal(recv.isCash, null, 'Ghi công nợ không có ô Vào tiền mặt ⇒ không gửi');
});

// ── Miền Thuế / Phí / Giá ───────────────────────────────────────────────────────────────────────────────────────

test('Thuế suất / Phí: nhận 0 · 5,4 · 10,5 · 100; từ chối âm · > 100 · 3 chữ số thập phân · trống · chuỗi lạ (A-87, R-02-10-10/11)', () => {
  for (const ok of [0, 5.4, 10.5, 100, '8', 33.33]) assert.equal(util.isValidRate(ok), true, `${ok} phải hợp lệ`);
  for (const bad of [-0.01, 100.01, 10.123, null, '', 'abc', NaN, undefined]) assert.equal(util.isValidRate(bad), false, `${String(bad)} phải bị từ chối`);
  assert.equal(util.decimalPlaces(10.5), 1);
  assert.equal(util.decimalPlaces(7), 0);
  assert.equal(util.decimalPlaces(1e-7), 7, 'dạng khoa học vẫn đếm đúng');
});

test('Giá niêm yết: số NGUYÊN đồng 0…9.999.999.999.999 (R-02-10-9) — số lẻ / âm / vượt trần / trống bị từ chối', () => {
  for (const ok of [0, 1500000, 9999999999999]) assert.equal(util.isValidPrice(ok), true);
  for (const bad of [1.5, -1, 10000000000000, null, '']) assert.equal(util.isValidPrice(bad), false);
});

test('parseRateValue (hộp nhập MỘT giá trị): hợp lệ ⇒ số; sai miền / sai chữ số thập phân ⇒ null (nút Tiếp tục khoá)', () => {
  assert.equal(util.parseRateValue('10.5'), 10.5);
  assert.equal(util.parseRateValue(0), 0);
  assert.equal(util.parseRateValue(101), null);
  assert.equal(util.parseRateValue(1.234), null);
  assert.equal(util.parseRateValue(null), null);
});

// ── Cảnh báo mềm M7 / M8 / M6 ───────────────────────────────────────────────────────────────────────────────────

test('M7: thuế suất hợp lệ NHƯNG không trùng mức nào của danh mục ⇒ hỏi; trùng ⇒ không hỏi; danh mục CHƯA nạp (null) ⇒ không hỏi; danh mục RỖNG ⇒ mọi thuế đều hỏi (R-02-10-13)', () => {
  const levels = util.rateLevelOptions([{ percentage: 8, displayName: 'VAT 8%' }, { percentage: 10, displayName: 'VAT 10%' }, { percentage: 0, displayName: '' }]);
  assert.deepEqual(levels.map((l) => l.id), [0, 8, 10], 'sắp tăng dần, giá trị % làm id');
  assert.equal(levels[0].name, '0%', 'displayName rỗng ⇒ «N%»');
  assert.equal(util.needsTaxConfirm(10.5, levels), true);
  assert.equal(util.needsTaxConfirm(8, levels), false);
  assert.equal(util.needsTaxConfirm('10', levels), false, 'chuỗi số vẫn so đúng');
  assert.equal(util.needsTaxConfirm(10.5, null), false, 'chưa nạp được danh mục ⇒ không chặn lưu');
  assert.equal(util.needsTaxConfirm(10.5, []), true);
  assert.equal(util.needsTaxConfirm(150, levels), false, 'giá trị không hợp lệ do kiểm miền lo, không phải cảnh báo mềm');
  assert.equal(util.needsTaxConfirm(null, levels), false);
});

test('rateLevelOptions bỏ phần tử lạ (không phải đối tượng / percentage ngoài 0–100 / trùng); phản hồi không phải mảng ⇒ rỗng', () => {
  assert.deepEqual(util.rateLevelOptions(null), []);
  assert.deepEqual(util.rateLevelOptions({ percentage: 5 }), []);
  const out = util.rateLevelOptions([null, 'x', { percentage: -1 }, { percentage: 101 }, { percentage: 5, displayName: 'A' }, { percentage: 5, displayName: 'B' }, { percentage: 'x' }]);
  assert.deepEqual(out, [{ id: 5, name: 'A' }]);
});

test('M8: Đặt cọc / Hoàn tiền KHÔNG tiền mặt ⇒ hỏi khi THÊM với Không và khi SỬA đổi Có → Không; sửa trường khác khi đã là Không ⇒ KHÔNG hỏi lại; loại Thanh toán thường (0) · Ghi công nợ (3) · Doanh thu không hỏi (R-02-10-27)', () => {
  assert.equal(util.needsCashConfirm(PAYMENT, KIND.Deposit, false, null), true, 'thêm Đặt cọc Không');
  assert.equal(util.needsCashConfirm(PAYMENT, KIND.Refund, false, true), true, 'sửa Hoàn tiền Có → Không');
  assert.equal(util.needsCashConfirm(PAYMENT, KIND.Refund, false, false), false, 'đã là Không từ trước');
  assert.equal(util.needsCashConfirm(PAYMENT, KIND.Deposit, true, null), false);
  assert.equal(util.needsCashConfirm(PAYMENT, KIND.Payment, false, null), false);
  assert.equal(util.needsCashConfirm(PAYMENT, KIND.Receivable, false, null), false);
  assert.equal(util.needsCashConfirm(REVENUE, null, false, null), false);
  assert.equal(util.needsCashConfirm(PAYMENT, KIND.Deposit, null, null), false, 'chưa chọn thì form đã chặn (required), không phải cảnh báo');
});

test('M6: chỉ hỏi khi Trạng thái bật → tắt (isDeactivating); tắt → tắt / bật / thiếu dữ liệu ⇒ không', () => {
  assert.equal(util.isDeactivating(true, false), true);
  assert.equal(util.isDeactivating(false, false), false);
  assert.equal(util.isDeactivating(false, true), false);
  assert.equal(util.isDeactivating(undefined, false), false);
  assert.equal(util.isDeactivating(true, undefined), false);
});

// ── Luật phụ thuộc giữa các ô (recipe §B25) ─────────────────────────────────────────────────────────────────────

const BLANK = { taxRate: null, serviceCharge: null, isNET: null, isCash: null, requirePaymentRef: null, taxAutoFilled: false, chargeAutoFilled: false, refAutoFilled: false };
const DEFAULTS = { defaultTaxRate: 10, defaultServiceCharge: 5 };

test('Chọn loại Doanh thu: Thuế / Phí điền sẵn mặc định khách sạn (ghi nhớ là máy điền), IsNET bật sẵn; mặc định trống ⇒ ô để trống (R-02-10-12)', () => {
  const n = util.applyTypeChange(REVENUE, null, BLANK, DEFAULTS);
  assert.deepEqual(n, { taxRate: 10, serviceCharge: 5, isNET: true, isCash: null, requirePaymentRef: null, taxAutoFilled: true, chargeAutoFilled: true, refAutoFilled: false });
  const empty = util.applyTypeChange(REVENUE, null, BLANK, { defaultTaxRate: null, defaultServiceCharge: null });
  assert.equal(empty.taxRate, null);
  assert.equal(empty.taxAutoFilled, false, 'không có gì để điền ⇒ không đánh dấu máy điền');
  assert.equal(util.applyTypeChange(REVENUE, null, BLANK, null).taxRate, null, 'mặc định chưa nạp ⇒ trống');
});

test('Đổi loại KHÔNG ghi đè giá trị người dùng đã gõ; giá trị máy điền thì thay theo mặc định; Doanh thu → Thanh toán xoá CHỈ giá trị máy điền', () => {
  const typed = { ...BLANK, taxRate: 7.5, serviceCharge: 3, isNET: false };
  const keep = util.applyTypeChange(REVENUE, null, typed, DEFAULTS);
  assert.equal(keep.taxRate, 7.5);
  assert.equal(keep.serviceCharge, 3);
  assert.equal(keep.isNET, false, 'IsNET người dùng đã chọn Không ⇒ GIỮ');
  assert.equal(keep.taxAutoFilled, false);
  const auto = { ...BLANK, taxRate: 10, taxAutoFilled: true, serviceCharge: 5, chargeAutoFilled: true };
  const toPay = util.applyTypeChange(PAYMENT, KIND.Payment, auto, DEFAULTS);
  assert.equal(toPay.taxRate, null);
  assert.equal(toPay.serviceCharge, null);
  const toPayTyped = util.applyTypeChange(PAYMENT, KIND.Payment, typed, DEFAULTS);
  assert.equal(toPayTyped.taxRate, 7.5, 'người dùng gõ ⇒ giữ (ô ẩn, không gửi — buildCreatePayload bỏ)');
  const backToRevenue = util.applyTypeChange(REVENUE, null, toPay, { defaultTaxRate: 8, defaultServiceCharge: 0 });
  assert.equal(backToRevenue.taxRate, 8, 'quay lại Doanh thu ⇒ điền lại mặc định');
});

test('Chọn loại Thanh toán: «Vào tiền mặt» về CHƯA CHỌN (null, KHÔNG false); Ghi công nợ ⇒ mã tham chiếu tick sẵn true; loại khác ⇒ chưa có', () => {
  const pay = util.applyTypeChange(PAYMENT, KIND.Deposit, { ...BLANK, isCash: true }, DEFAULTS);
  assert.equal(pay.isCash, null);
  assert.equal(pay.requirePaymentRef, null);
  const recv = util.applyTypeChange(PAYMENT, KIND.Receivable, BLANK, DEFAULTS);
  assert.equal(recv.requirePaymentRef, true);
  assert.equal(recv.refAutoFilled, true);
  assert.deepEqual(util.applyTypeChange(null, null, { ...BLANK, taxRate: 3 }, DEFAULTS), { ...BLANK, taxRate: 3 }, 'Bản chất chưa biết ⇒ giữ nguyên');
});

test('Đổi «Vào tiền mặt»: Không ⇒ mã tham chiếu hiện + tick sẵn (giữ nếu người dùng đã chọn); Có ⇒ ẩn (null); Ghi công nợ luôn hiện', () => {
  const none = { requirePaymentRef: null, refAutoFilled: false };
  assert.deepEqual(util.applyCashChange(PAYMENT, KIND.Payment, false, none), { requirePaymentRef: false, refAutoFilled: true });
  assert.deepEqual(util.applyCashChange(PAYMENT, KIND.Payment, false, { requirePaymentRef: false, refAutoFilled: false }), { requirePaymentRef: false, refAutoFilled: false }, 'người dùng đã bỏ tick ⇒ GIỮ');
  assert.deepEqual(util.applyCashChange(PAYMENT, KIND.Payment, true, { requirePaymentRef: true, refAutoFilled: true }), { requirePaymentRef: null, refAutoFilled: false });
  assert.equal(util.paymentRefVisible(PAYMENT, KIND.Receivable, null), true);
  assert.equal(util.paymentRefVisible(PAYMENT, KIND.Payment, null), false, 'chưa chọn Có / Không ⇒ chưa hiện');
  assert.equal(util.paymentRefVisible(REVENUE, null, false), false);
});

test('Bật Giao dịch Discount: Cách ghi bill về 0, Giá về 0 CHỈ khi Thêm (Sửa giữ giá), giữ hai ngày; tắt ⇒ hai ngày về trống, các ô khác giữ', () => {
  const prev = { billType: 1, price: 5000, validFrom: new Date(2026, 0, 1), validTo: new Date(2026, 0, 2) };
  assert.deepEqual(util.applyDiscountChange(true, prev, true), { billType: 0, price: 0, validFrom: prev.validFrom, validTo: prev.validTo });
  assert.equal(util.applyDiscountChange(true, prev, false).price, 5000, 'Sửa: Giá chỉ đọc, KHÔNG đổi');
  const off = util.applyDiscountChange(false, { ...prev, billType: 0, price: 0 }, true);
  assert.equal(off.validFrom, null);
  assert.equal(off.validTo, null);
  assert.equal(off.billType, 0);
  assert.equal(off.price, 0);
});

test('Kho xuất: giữ khi «Theo từng sản phẩm» (1); về Mặc định (0) ⇒ trống; ngày hiệu lực: To không trước From', () => {
  assert.equal(util.warehouseAfterBillType(1, '4'), 4);
  assert.equal(util.warehouseAfterBillType(0, 4), null);
  assert.equal(util.warehouseAfterBillType(null, 4), null);
  assert.equal(util.validRangeOk('2026-11-10', '2026-11-09'), false);
  assert.equal(util.validRangeOk('2026-11-10', '2026-11-10'), true);
  assert.equal(util.validRangeOk(null, '2026-01-01'), true);
  assert.equal(util.validRangeOk('2026-01-01', null), true);
  assert.equal(util.toDateOnlyString('2026-11-22T00:00:00'), '2026-11-22');
  assert.equal(util.toDateOnlyString(new Date(2026, 10, 22, 23, 59)), '2026-11-22', 'ngày địa phương, không lệch UTC');
  assert.equal(util.toDateOnlyString('abc'), null);
  const d = util.dateOnlyToDate('2026-02-30');
  assert.equal(d, null, 'ngày không tồn tại ⇒ null');
  assert.equal(util.dateOnlyToDate('2026-11-22').getDate(), 22);
});

// ── Đổi giá, thuế, phí ──────────────────────────────────────────────────────────────────────────────────────────

const DTO = { price: 100000, taxRate: 8, serviceCharge: 5, isNET: true };

test('Đổi giá: thân luôn đủ bốn ô (trống ⇒ null, không mặc định); pricingChanges liệt kê CHỈ trường đổi theo thứ tự Giá → Thuế → Phí → IsNET; không đổi gì ⇒ rỗng (nút Lưu thay đổi khoá)', () => {
  const same = util.buildPricingPayload({ price: 100000, taxRate: 8, serviceCharge: 5, isNET: true }, 3);
  assert.deepEqual(wireKeys(same), PRICING_KEYS);
  assert.deepEqual(util.pricingChanges(DTO, same), []);
  const changed = util.buildPricingPayload({ price: 120000, taxRate: 10, serviceCharge: 5, isNET: false }, 3);
  assert.deepEqual(util.pricingChanges(DTO, changed).map((c) => `${c.field}:${c.from}>${c.to}`), ['price:100000>120000', 'taxRate:8>10', 'isNET:true>false']);
  const blank = util.buildPricingPayload({ price: '', taxRate: null }, 3);
  assert.equal(blank.price, null);
  assert.equal(blank.isNET, null, 'IsNET chưa chọn ⇒ null, không mặc định false');
  assert.equal(util.pricingChanges(DTO, util.buildPricingPayload({ price: 100000.001, taxRate: 8, serviceCharge: 5, isNET: true }, 3)).length, 0, 'lệch dưới 2 chữ số thập phân không tính là đổi');
});

test('formatPricingValue: Giá có đ + dấu chấm nghìn; Thuế / Phí có %; IsNET Có / Không; trống ⇒ —', () => {
  assert.equal(util.formatPricingValue('price', 1500000, 'Có', 'Không'), '1.500.000 đ');
  assert.equal(util.formatPricingValue('taxRate', 10.5, 'Có', 'Không'), '10,5%');
  assert.equal(util.formatPricingValue('isNET', true, 'Có', 'Không'), 'Có');
  assert.equal(util.formatPricingValue('isNET', false, 'Có', 'Không'), 'Không');
  assert.equal(util.formatPricingValue('price', null, 'Có', 'Không'), '—');
});

// ── Đổi thuế suất / phí hàng loạt ───────────────────────────────────────────────────────────────────────────────

test('rateBulkSummary: dòng Payment bỏ qua (kèm lý do ở bảng kết quả), dòng đã đúng giá trị ⇒ không đổi, còn lại đổi thật + liệt kê giá trị cũ khác nhau (tăng dần)', () => {
  const rows = [
    { nature: REVENUE, taxRate: 8 }, { nature: REVENUE, taxRate: 10 }, { nature: REVENUE, taxRate: 10 },
    { nature: REVENUE, taxRate: 5.5 }, { nature: PAYMENT, taxRate: 0 }, { nature: PAYMENT, taxRate: 0 },
  ];
  assert.deepEqual(util.rateBulkSummary(rows, 'taxRate', 10), { total: 6, applicable: 2, unchanged: 2, skippedPayment: 2, oldValues: [5.5, 8] });
  assert.deepEqual(util.rateBulkSummary(rows, 'serviceCharge', 5).applicable, 4, 'cột khác: dòng không có serviceCharge coi là cần đổi');
});

test('rateBulkSummary cạnh biên: danh sách RỖNG ⇒ mọi số 0; CHỈ Payment ⇒ applicable 0 nhưng vẫn đếm bị bỏ qua; dòng thiếu nature coi là Doanh thu', () => {
  assert.deepEqual(util.rateBulkSummary([], 'taxRate', 10), { total: 0, applicable: 0, unchanged: 0, skippedPayment: 0, oldValues: [] });
  const onlyPay = util.rateBulkSummary([{ nature: PAYMENT }, { nature: PAYMENT }], 'taxRate', 10);
  assert.equal(onlyPay.applicable, 0);
  assert.equal(onlyPay.skippedPayment, 2);
  assert.equal(util.rateBulkSummary([{ taxRate: 3 }], 'taxRate', 10).applicable, 1);
});

// ── Nhãn trên dòng lưới ────────────────────────────────────────────────────────────────────────────────────────

test('Nhãn cảnh báo cạnh Tên: nối « · » theo thứ tự Chưa hiệu lực → Hết hiệu lực → Chưa gắn sản phẩm; không cờ ⇒ rỗng; withRowLabels gắn cả chữ Cách ghi bill', () => {
  const texts = { notYetValid: 'A', expired: 'B', noProduct: 'C' };
  assert.equal(util.warnLabelOf({ isNotYetValid: true, isExpired: false, noProduct: true }, texts), 'A · C');
  assert.equal(util.warnLabelOf({ isNotYetValid: false, isExpired: false, noProduct: false }, texts), '');
  const rows = [{ billType: 0, isNotYetValid: false, isExpired: true, noProduct: false }, { billType: 1, isNotYetValid: false, isExpired: false, noProduct: true }];
  util.withRowLabels(rows, texts, ['Mặc định', 'Theo SP']);
  assert.deepEqual(rows.map((r) => [r.warnLabel, r.billTypeText]), [['B', 'Mặc định'], ['C', 'Theo SP']]);
});

test('Định dạng Việt Nam (fe-review §3): 10.5 → «10,5», 1500000 → «1.500.000», phần trăm «10,5%»; trống / lạ ⇒ rỗng (lưới) hoặc «—» (hộp); tối đa 2 chữ số lẻ', () => {
  assert.equal(util.formatVnNumber(10.5), '10,5');
  assert.equal(util.formatVnNumber('8'), '8');
  assert.equal(util.formatVnNumber(0), '0');
  assert.equal(util.formatVnNumber(1500000), '1.500.000');
  assert.equal(util.formatVnNumber(10.456), '10,46', 'làm tròn ở 2 chữ số lẻ (decimal(5,2))');
  for (const bad of [null, undefined, '', 'abc']) assert.equal(util.formatVnNumber(bad), '');
  assert.equal(util.formatPercent(10.5), '10,5%');
  assert.equal(util.formatPercent(0), '0%');
  assert.equal(util.formatPercent(null), '—');
  assert.ok(!util.formatPercent(10.5).includes('.'), 'KHÔNG dấu chấm thập phân kiểu Anh');
});

test('Lưới: withRowLabels gắn Thuế / Phí theo định dạng Việt Nam vào taxRateText / serviceChargeText (số thô giữ nguyên ở taxRate / serviceCharge cho hàng loạt); thiếu ⇒ rỗng', () => {
  const rows = [{ billType: 0, taxRate: 10.5, serviceCharge: 5, isNotYetValid: false, isExpired: false, noProduct: false }, { billType: 0, taxRate: null, isNotYetValid: false, isExpired: false, noProduct: false }];
  util.withRowLabels(rows, { notYetValid: 'A', expired: 'B', noProduct: 'C' }, ['x', 'y']);
  assert.deepEqual([rows[0].taxRateText, rows[0].serviceChargeText], ['10,5', '5']);
  assert.deepEqual([rows[1].taxRateText, rows[1].serviceChargeText], ['', '']);
  assert.equal(rows[0].taxRate, 10.5, 'KHÔNG ghi đè số thô — rateBulkSummary / hộp Sửa cần số');
});

test('Sửa LUÔN gửi đủ BillType · IsAllowEditPrice · IsDiscountTrans · Status với kiểu THẬT (số / bool / bool / bool), KHÔNG undefined / null — BE đổi EditServiceCommand sang nullable + [Required]; đúng cả khi form trống, Payment mọi loại, Doanh thu', () => {
  const inputs = [
    ['form trống · bản chất chưa biết', {}, null, null],
    ['Doanh thu, ô bool null', { billType: null, isAllowEditPrice: null, isDiscountTrans: null, status: null }, REVENUE, null],
    ['Doanh thu, ô chuỗi', { billType: '1', isAllowEditPrice: true, isDiscountTrans: false, status: true }, REVENUE, null],
    ...Object.values(KIND).map((k) => ['Thanh toán loại ' + k, { isCash: false }, PAYMENT, k]),
  ];
  for (const [name, raw, nature, kind] of inputs) {
    const wire = JSON.parse(JSON.stringify(util.buildEditPayload(raw, 9, nature, kind)));
    assert.equal(typeof wire.billType, 'number', name + ': billType phải là số trên dây');
    for (const k of ['isAllowEditPrice', 'isDiscountTrans', 'status']) assert.equal(typeof wire[k], 'boolean', name + ': ' + k + ' phải là bool trên dây (không null / thiếu khoá)');
  }
  assert.equal(util.buildEditPayload({ billType: '1', isAllowEditPrice: true }, 1, REVENUE, null).billType, 1, 'chuỗi từ ô chọn ⇒ ép số');
  assert.equal(util.buildEditPayload({ isAllowEditPrice: true }, 1, PAYMENT, KIND.Payment).isAllowEditPrice, false, 'Payment ép false (R-02-10-7) nhưng VẪN gửi');
  const c = JSON.parse(JSON.stringify(util.buildCreatePayload({}, null, null)));
  assert.equal(typeof c.billType, 'number');
  for (const k of ['isAllowEditPrice', 'isDiscountTrans', 'status']) assert.equal(typeof c[k], 'boolean', 'Thêm: ' + k);
});

test('Bản chất / loại thanh toán nhận số HOẶC chuỗi số; giá trị lạ ⇒ chưa biết (các nhóm ẩn)', () => {
  assert.equal(util.natureOf('1'), 1);
  assert.equal(util.natureOf(0), 0);
  assert.equal(util.natureOf(2), null);
  assert.equal(util.natureOf(null), null);
  assert.equal(util.isRevenue('0'), true);
  assert.equal(util.isPayment(undefined), false);
  assert.equal(util.paymentKindOf(3), 3);
  assert.equal(util.paymentKindOf(4), null);
  assert.equal(util.cashRequired(PAYMENT, 0), true);
  assert.equal(util.cashRequired(PAYMENT, 3), false);
  assert.equal(util.cashRequired(REVENUE, 0), false);
});


test('đổi loại: ô Thuế / Phí đang giữ chuỗi bị từ chối (moneyInput, mô hình null) KHÔNG phải ô trống ⇒ máy không ghi đè (Doanh thu); ô ẩn (Thanh toán) thì dọn', () => {
  const rejected = { moneyInput: { messageKey: 'validate.moneyPrecision' } };
  assert.deepEqual(util.rejectedRateFields(REVENUE, { taxRate: rejected, serviceCharge: { required: true } }), ['taxRate']);
  assert.deepEqual(util.rejectedRateFields(REVENUE, { taxRate: null, serviceCharge: rejected }), ['serviceCharge']);
  assert.deepEqual(util.rejectedRateFields(REVENUE, { taxRate: null, serviceCharge: undefined }), []);
  assert.deepEqual(util.rejectedRateFields(PAYMENT, { taxRate: rejected, serviceCharge: rejected }), [], 'ô ẩn không được giữ lỗi vô hình');
  assert.deepEqual(util.rejectedRateFields(null, { taxRate: rejected, serviceCharge: rejected }), ['taxRate', 'serviceCharge'], 'chưa biết bản chất: giữ nguyên');
});
