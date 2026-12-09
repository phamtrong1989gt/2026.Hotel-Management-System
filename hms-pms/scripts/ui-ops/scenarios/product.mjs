// scripts/ui-ops/scenarios/product.mjs — kiểm HOẠT ĐỘNG hộp Thêm / Sửa Sản phẩm trên màn thật: nút «Lưu và thêm mới» · «Lưu & đóng» · «Lưu», thân lệnh gửi đi, trạng thái hộp sau mỗi nút, dòng nhắc ô Dịch vụ (decisions #31).
// DỮ LIỆU GIẢ ở trình duyệt (bảng Sản phẩm thật có thể trống): danh sách, chi tiết, đơn vị, dịch vụ — chỉ phản hồi ĐỌC; lệnh ghi đã bị chốt chặn (guard.mjs), không gì tới máy chủ.
import { envelope, NO_PAGING } from '../guard-policy.mjs';
import { sleep } from '../browser.mjs';

const UNITS = [{ id: 3, code: 'CHAI', name: 'Chai', status: true }, { id: 4, code: 'LON', name: 'Lon', status: true }];
const SERVICES = [
  { id: 7, code: 'MINIBAR', name: 'Minibar', displayName: 'MINIBAR - Minibar', billType: 1, status: true },
  { id: 9, code: 'NHAHANG', name: 'Nhà hàng', displayName: 'NHAHANG - Nhà hàng', billType: 1, status: true },
];
const BASE_DTO = { id: 9001, code: 'NUOC-SUOI', name: 'Nước suối 500ml', unitId: 3, unitName: 'Chai', price: 15000, importPrice: 9000, useWarehouse: true, status: true, minimumInventory: 10, maximumInventory: 200, createdDate: '2026-12-01T08:00:00', createdUser: 1, updatedDate: '2026-12-05T09:30:00' };
/** Sản phẩm còn hai dịch vụ liên kết. */
const WITH_SERVICES = { ...BASE_DTO, serviceIds: [7, 9], services: SERVICES, serviceNames: 'Minibar, Nhà hàng', hasNoService: false };
/** Sản phẩm đã mất hết dịch vụ liên kết (R-02-11-21). */
const LOST_SERVICES = { ...BASE_DTO, id: 9002, code: 'BIA-LON', name: 'Bia lon 330ml', unitId: 4, unitName: 'Lon', serviceIds: [], services: [], serviceNames: 'Chưa gắn dịch vụ', hasNoService: true };

let currentList = [WITH_SERVICES];

/** Dữ liệu giả — xuất để test đối chiếu với `ProductDTO` ở product.model.ts (mọi trường bắt buộc phải có mặt, không thừa trường lạ). */
export const MOCK_DTOS = { WITH_SERVICES, LOST_SERVICES };
export const MOCK_SERVICE_OPTION = SERVICES[0];

export default {
  name: 'product',
  entry: ['/product', 'app-product'],   // màn mở đầu: [đường dẫn sau tiền tố, bộ chọn chờ] — dùng để vào ứng dụng và tiền kiểm chốt chặn
  allowWrites: ['product/create', 'product/edit'],

  /**
   * Thay phản hồi ĐỌC bằng dữ liệu giả; CHỈ cho API `/api/main/product/` (cùng khoá ở API khác không bị thay); khoá lạ ⇒ null (đi tiếp tới máy chủ thật).
   * `countreferences/<id>` trả mảng rỗng (không tham chiếu) vì id giả không có ở máy chủ thật.
   */
  readMock(key, url) {
    if (!/\/api\/main\/product\//i.test(url?.pathname ?? '')) return null;
    if (key === 'product/searchpaged') return envelope(currentList);
    if (key === 'getbyid/9001') return envelope(WITH_SERVICES, NO_PAGING);
    if (key === 'getbyid/9002') return envelope(LOST_SERVICES, NO_PAGING);
    if (key === 'countreferences/9001' || key === 'countreferences/9002') return envelope([]);
    if (key === 'product/searchunits') return envelope(UNITS);
    if (key === 'product/searchservices') return envelope(SERVICES);
    return null;
  },

  async run({ c, h, go, route, check, log, state }) {
    const fill = (code) => h.comp('app-product-edit', `(comp) => { comp.form.patchValue({ code: '${code}', name: 'Sản phẩm thử ${code}', unitId: 3, price: 12000, importPrice: 8000, serviceIds: [7, 9], useWarehouse: true, minimumInventory: 5, maximumInventory: 50 }); comp.form.markAsDirty(); return { valid: comp.form.valid, invalid: Object.keys(comp.form.controls).filter((k) => comp.form.get(k).invalid) }; }`);
    const rows = 'app-product mat-row, app-product tbody tr';

    // ── Thêm ──
    log('Sản phẩm — hộp Thêm');
    currentList = [WITH_SERVICES];
    await go(route('/product'), 'app-product', 3000);
    await c.click('app-product button', 'Thêm mới', 0, 3500);
    check('Thêm: bấm «Thêm mới» mở ĐÚNG một hộp', (await h.dialogCount()) === 1);
    await h.capture('app-product-edit');
    const filled = await fill('SP-A');
    check('Thêm: điền giá trị hợp lệ', filled.valid === true, JSON.stringify(filled));
    await sleep(600);
    const w0 = state.writes.length;
    await h.clickExact('Lưu và thêm mới', 3000);
    const w1 = state.writes.slice(w0);
    check('Thêm: «Lưu và thêm mới» gửi ĐÚNG 1 lệnh create', w1.length === 1 && w1[0].key === 'product/create', JSON.stringify(w1.map((w) => `${w.method} ${w.path}`)));
    const cap1 = await h.takeCaptured();
    check('Thêm: service.create được gọi đúng 1 lần', cap1.length === 1 && cap1[0].m === 'create', `số lần = ${cap1.length}`);
    const b1 = cap1.find((x) => x.m === 'create')?.p ?? {};
    check('Thêm: thân lệnh đủ & đúng kiểu (mã, tên, đơn vị 3, giá, giá nhập, cờ kho = true bool, dịch vụ [7,9], status true)',
      b1.code === 'SP-A' && b1.name === 'Sản phẩm thử SP-A' && b1.unitId === 3 && b1.price === 12000 && b1.importPrice === 8000 && b1.useWarehouse === true && JSON.stringify(b1.serviceIds) === '[7,9]' && b1.status === true, JSON.stringify(b1));
    check('Thêm: thân lệnh KHÔNG mang ô tìm dịch vụ (serviceKey)', cap1.length === 1 && !('serviceKey' in b1), `số lần bắt = ${cap1.length}`);
    const s1 = await h.comp('app-product-edit', `(comp) => { const v = (n) => comp.form.get(n).value; return { unitId: v('unitId'), serviceIds: v('serviceIds'), code: v('code'), name: v('name'), price: v('price'), importPrice: v('importPrice'), useWarehouse: v('useWarehouse') }; }`);
    check('Thêm: sau «Lưu và thêm mới» hộp còn mở, nhớ Đơn vị 3 + Dịch vụ [7,9]', (await h.dialogCount()) === 1 && s1.unitId === 3 && JSON.stringify(s1.serviceIds) === '[7,9]', JSON.stringify(s1));
    check('Thêm: Mã · Tên · Giá · Giá nhập để trống, cờ kho CHƯA chọn (null)', !s1.code && !s1.name && s1.price == null && s1.importPrice == null && s1.useWarehouse === null);
    check('Thêm: ngay sau reset KHÔNG ô nào đỏ (không nháy lỗi)', (await h.invalidCount()) === 0);
    await h.shot('san-pham-them-sau-luu-va-them-moi');
    await fill('SP-B');
    await sleep(600);
    const w2 = state.writes.length;
    await h.clickExact('Lưu & đóng', 3000);
    const w3 = state.writes.slice(w2);
    check('Thêm: «Lưu & đóng» gửi 1 lệnh create và ĐÓNG hộp', w3.length === 1 && w3[0].key === 'product/create' && (await h.dialogCount()) === 0, `lệnh = ${w3.length}, hộp = ${await h.dialogCount()}`);
    await h.closeAll();

    // ── Sửa: sản phẩm còn dịch vụ ──
    log('Sản phẩm — hộp Sửa (còn dịch vụ)');
    await go(route('/product'), 'app-product', 3000);
    check('Sửa: mở được hộp của sản phẩm 9001', await h.openRow(rows, 'NUOC-SUOI'));
    await h.capture('app-product-edit');
    await h.comp('app-product-edit', `(comp) => { comp.form.get('name').setValue('Nước suối 500ml (đổi tên)'); comp.form.markAsDirty(); return true; }`);
    await sleep(500);
    const w4 = state.writes.length;
    await h.clickExact('Lưu', 3000);
    const w5 = state.writes.slice(w4);
    check('Sửa: «Lưu» gửi ĐÚNG 1 lệnh PUT edit', w5.length === 1 && w5[0].key === 'product/edit' && w5[0].method === 'PUT', JSON.stringify(w5.map((w) => `${w.method} ${w.path}`)));
    const cap3 = await h.takeCaptured();
    check('Sửa: service.edit được gọi đúng 1 lần', cap3.length === 1 && cap3[0].m === 'edit', `số lần = ${cap3.length}`);
    const b3 = cap3.find((x) => x.m === 'edit')?.p ?? {};
    check('Sửa: mang id 9001 + Mã (khoá nhưng vẫn gửi) + tên mới + đơn vị + dịch vụ + mốc khoá lạc quan = updatedDate của bản ghi (A-142)',
      b3.id === 9001 && b3.code === 'NUOC-SUOI' && /đổi tên/.test(b3.name ?? '') && b3.unitId === 3 && JSON.stringify(b3.serviceIds) === '[7,9]' && b3.expectedUpdatedDate === WITH_SERVICES.updatedDate, JSON.stringify(b3));
    check('Sửa: KHÔNG mang Giá · Giá nhập · cờ kho (đổi bằng nút Đổi giá)', cap3.length === 1 && !('price' in b3) && !('importPrice' in b3) && !('useWarehouse' in b3), `số lần bắt = ${cap3.length}`);
    await h.shot('san-pham-sua-sau-luu');
    await h.closeAll();

    // ── Sửa: sản phẩm đã mất hết dịch vụ ──
    log('Sản phẩm — hộp Sửa (đã mất hết dịch vụ)');
    currentList = [LOST_SERVICES];
    await go(route('/product'), 'app-product', 3000);
    check('Sửa: mở được hộp của sản phẩm 9002', await h.openRow(rows, 'BIA-LON'));
    const notes = await c.fn(() => (([...document.querySelectorAll('mat-dialog-container')].pop()?.innerText || '').match(/Chọn ít nhất một dịch vụ cho sản phẩm/g) || []).length);
    check('Sửa (mất hết dịch vụ): dòng nhắc cam có mặt lúc mở, đúng 1 lần', notes === 1, `số lần = ${notes}`);
    const w6 = state.writes.length;
    const clicked = await h.clickExact('Lưu & đóng', 2500);
    const w7 = state.writes.slice(w6);
    check('Sửa (mất hết dịch vụ): «Lưu & đóng» ĐÃ được bấm, KHÔNG gửi lệnh, hộp còn mở, có ô đỏ, con trỏ ở «Dịch vụ liên kết»',
      clicked !== null && w7.length === 0 && (await h.dialogCount()) === 1 && (await h.invalidCount()) >= 1 && (await h.focusLabel()).startsWith('Dịch vụ liên kết'),
      `lệnh = ${w7.length}, hộp = ${await h.dialogCount()}, ô đỏ = ${await h.invalidCount()}, con trỏ = «${await h.focusLabel()}»`);
    await h.shot('san-pham-sua-mat-het-dich-vu-bam-luu');
    await h.closeAll();
  },
};
