// =============================================================================
// product-payload.util.test.mjs — hàm THUẦN của màn Sản phẩm (nạp bằng _ts-loader, không Angular): thân Create / Edit / EditPricing ĐỦ trường (bài học #13), validator giá và ngưỡng tồn
// (R-02-11-7 / 8), thay đổi giá (R-02-11-17), gộp lựa chọn «Dịch vụ liên kết» (R-02-11-12 / 21), nhắc tồn đầu kỳ (R-02-11-18), khoá lại đơn vị (R-02-11-6).
// Mỗi nhóm có ca thuận VÀ ca phá / cạnh biên (đếm 0, trống, giá trị lạ).
//   Chạy: `node --test scripts/tests/product-payload.util.test.mjs` (hoặc `npm run check:unit`).
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { join } from 'node:path';
import { APP, loadTs } from './_ts-loader.mjs';

const FILE = process.env.PRODUCT_UTIL_FILE || join(APP, 'features', 'main', 'product', 'product-payload.util.ts');

let u;
let cleanup;
before(async () => {
  const loaded = await loadTs(FILE);
  u = loaded.mod;
  cleanup = loaded.cleanup;
});
after(() => cleanup?.());

const raw = (over = {}) => ({
  id: 5, code: '  BIA33 ', name: ' Bia lon ', unitId: 3, price: 25000, importPrice: 18000, minimumInventory: 10, maximumInventory: 200,
  useWarehouse: false, serviceIds: [7, 9], status: true, ...over,
});

test('Thân Create mang ĐỦ mười trường của CreateProductCommand, cắt khoảng trắng Mã / Tên; cờ kho false giữ là false', () => {
  const body = u.buildCreatePayload(raw());
  assert.deepEqual(Object.keys(body).sort(), ['code', 'importPrice', 'maximumInventory', 'minimumInventory', 'name', 'price', 'serviceIds', 'status', 'unitId', 'useWarehouse']);
  assert.equal(body.code, 'BIA33');
  assert.equal(body.name, 'Bia lon');
  assert.equal(body.useWarehouse, false);
  assert.equal(body.price, 25000);
});

test('Cờ kho CHƯA chọn gửi null (KHÔNG mặc định false — R-02-11-9); giá trống gửi null (không thành 0); giá 0 giữ là 0 (hàng tặng)', () => {
  const body = u.buildCreatePayload(raw({ useWarehouse: null, price: '', importPrice: 0 }));
  assert.equal(body.useWarehouse, null);
  assert.equal(body.price, null);
  assert.equal(body.importPrice, 0);
  assert.equal(u.buildCreatePayload(raw({ useWarehouse: '' })).useWarehouse, null);
  assert.equal(u.buildCreatePayload(raw({ useWarehouse: 'false' })).useWarehouse, null);
});

test('Thân Edit KHÔNG mang giá / giá nhập / cờ kho (R-02-11-16) và LUÔN mang status, serviceIds, hai ngưỡng (bài học #13)', () => {
  const body = u.buildEditPayload(raw({ status: false, minimumInventory: null, maximumInventory: '' }), 5);
  assert.deepEqual(Object.keys(body).sort(), ['code', 'id', 'maximumInventory', 'minimumInventory', 'name', 'serviceIds', 'status', 'unitId']);
  assert.equal(body.status, false);
  assert.equal(body.minimumInventory, null);
  assert.equal(body.maximumInventory, null);
  assert.deepEqual(body.serviceIds, [7, 9]);
  assert.equal(body.id, 5);
});

test('serviceIdsOf: bỏ chuỗi rỗng của mục «Chọn», số âm / lẻ / trùng; không phải mảng ⇒ rỗng', () => {
  assert.deepEqual(u.serviceIdsOf([7, '', null, 7, '9', -1, 1.5, 0]), [7, 9]);
  assert.deepEqual(u.serviceIdsOf(null), []);
  assert.deepEqual(u.serviceIdsOf('7'), []);
});

test('Giá: số nguyên đồng 0…9,999,999,999,999; số lẻ, âm, quá trần ⇒ lỗi priceRange; trống ⇒ để `required` lo', () => {
  for (const ok of [0, 1, 25000, 9999999999999, null, '']) assert.equal(u.priceValidator({ value: ok }), null, `giá ${ok}`);
  for (const bad of [25.5, 0.01, -1, 10000000000000]) assert.deepEqual(u.priceValidator({ value: bad }), { priceRange: { messageKey: 'product.priceRange' } }, `giá ${bad}`);
});

test('Ngưỡng tồn: ≥ 0, ≤ 2 chữ số thập phân, ≤ 99,999,999.99; câu lỗi theo TÊN ô', () => {
  const min = u.inventoryValidator('minimumInventory');
  for (const ok of [0, 10, 10.5, 10.25, 1.15, 99999999.99, null, '']) assert.equal(min({ value: ok }), null, `tồn ${ok}`);
  for (const bad of [-1, 10.125, 0.001]) assert.deepEqual(min({ value: bad }), { inventoryRange: { messageKey: 'product.minimumInventoryRange' } }, `tồn ${bad}`);
  assert.deepEqual(u.inventoryValidator('maximumInventory')({ value: 100000000 }), { inventoryMax: { messageKey: 'product.maximumInventoryMax' } });
});

test('Tồn tối đa < tối thiểu ⇒ lỗi chỉ khi có CẢ HAI; bằng nhau hợp lệ; số 0 là giá trị thật', () => {
  assert.equal(u.inventoryRangeOk(10, 10), true);
  assert.equal(u.inventoryRangeOk(10, 9.99), false);
  assert.equal(u.inventoryRangeOk(1, 0), false);
  assert.equal(u.inventoryRangeOk(0, 0), true);
  assert.equal(u.inventoryRangeOk(null, 0), true);
  assert.equal(u.inventoryRangeOk(10, ''), true);
  const parent = (min) => ({ get: (name) => (name === 'minimumInventory' ? { value: min } : null) });
  assert.deepEqual(u.maxNotBelowMinValidator({ value: 5, parent: parent(6) }), { maxLessThanMin: { messageKey: 'product.maxLessThanMin' } });
  assert.equal(u.maxNotBelowMinValidator({ value: 6, parent: parent(6) }), null);
  assert.equal(u.maxNotBelowMinValidator({ value: 1 }), null, 'chưa có form cha (lúc dựng control) thì không báo lỗi');
});

test('Thay đổi giá: chỉ liệt kê trường THỰC đổi theo thứ tự Giá bán · Giá nhập · Cờ kho; không đổi gì ⇒ rỗng (nút Lưu khoá)', () => {
  const dto = { price: 25000, importPrice: 18000, useWarehouse: false };
  const same = u.buildPricingPayload({ price: 25000, importPrice: 18000, useWarehouse: false }, 5);
  assert.deepEqual(u.pricingChanges(dto, same), []);
  const all = u.buildPricingPayload({ price: 26000, importPrice: 0, useWarehouse: true }, 5);
  assert.deepEqual(u.pricingChanges(dto, all).map((c) => [c.field, c.from, c.to]), [['price', 25000, 26000], ['importPrice', 18000, 0], ['useWarehouse', false, true]]);
  assert.deepEqual(Object.keys(all).sort(), ['id', 'importPrice', 'price', 'useWarehouse']);
  assert.equal(u.buildPricingPayload({ price: 1, importPrice: 1, useWarehouse: null }, 5).useWarehouse, null);
});

test('Định dạng kiểu Việt Nam: nghìn «.», thập phân «,», bỏ số 0 thừa; trống ⇒ rỗng; dòng «cũ → mới» có «đ» và Có / Không', () => {
  assert.equal(u.formatVnNumber(1234567), '1.234.567');
  assert.equal(u.formatVnNumber(0), '0');
  assert.equal(u.formatInventory(1000.5), '1.000,5');
  assert.equal(u.formatInventory(10), '10');
  assert.equal(u.formatInventory(0.25), '0,25');
  assert.equal(u.formatInventory(null), '');
  assert.equal(u.formatPricingValue('price', 25000, 'Có', 'Không'), '25.000 đ');
  assert.equal(u.formatPricingValue('price', null, 'Có', 'Không'), '—');
  assert.equal(u.formatPricingValue('useWarehouse', false, 'Có', 'Không'), 'Không');
  assert.equal(u.formatPricingValue('useWarehouse', true, 'Có', 'Không'), 'Có');
});

test('Gộp ô «Dịch vụ liên kết»: dịch vụ đã ngừng đang liên kết VẪN hiện (gắn hậu tố) để bỏ chọn; không trùng; sắp theo Mã; không đổi đầu vào', () => {
  const opt = (id, code, status = true) => ({ id, code, name: code, displayName: `${code} - ${code}`, billType: 1, status });
  const lookup = [opt(2, 'BAR'), opt(1, 'MINIBAR')];
  const linked = [opt(1, 'MINIBAR'), opt(3, 'AAA', false)];
  const merged = u.mergeServiceOptions(lookup, linked, '(ngừng)');
  assert.deepEqual(merged.map((x) => x.id), [3, 2, 1]);
  assert.equal(merged[0].displayName, 'AAA - AAA (ngừng)');
  assert.equal(merged[2].displayName, 'MINIBAR - MINIBAR');
  assert.equal(linked[1].displayName, 'AAA - AAA', 'đầu vào giữ nguyên');
  // Dịch vụ đang Sử dụng nằm ngoài trần 50 mục của SearchServices: giữ, KHÔNG gắn hậu tố.
  assert.equal(u.mergeServiceOptions([], [opt(9, 'Z')], '(ngừng)')[0].displayName, 'Z - Z');
  assert.deepEqual(u.mergeServiceOptions(null, undefined, 'x'), []);
});

test('Chỉ cờ bật → tắt mới là ngừng sử dụng; nhắc tồn đầu kỳ CHỈ khi needsOpeningStock === true', () => {
  assert.equal(u.isDeactivating(true, false), true);
  assert.equal(u.isDeactivating(false, false), false);
  assert.equal(u.isDeactivating(true, true), false);
  assert.equal(u.isDeactivating(undefined, false), false);
  assert.equal(u.needsOpeningStockNotice({ needsOpeningStock: true }), true);
  assert.equal(u.needsOpeningStockNotice({ needsOpeningStock: false }), false);
  assert.equal(u.needsOpeningStockNotice({ needsOpeningStock: 'true' }), false);
  assert.equal(u.needsOpeningStockNotice(null), false);
});

test('Khoá lại đơn vị: chỉ phong bì LỖI gắn field UnitId (không phân biệt hoa thường)', () => {
  assert.equal(u.isUnitRejection({ ok: false, field: 'UnitId' }), true);
  assert.equal(u.isUnitRejection({ ok: false, field: 'unitId' }), true);
  assert.equal(u.isUnitRejection({ ok: true, field: 'UnitId' }), false);
  assert.equal(u.isUnitRejection({ ok: false, field: 'Code' }), false);
  assert.equal(u.isUnitRejection({ ok: false }), false);
  assert.equal(u.isUnitRejection(null), false);
});
