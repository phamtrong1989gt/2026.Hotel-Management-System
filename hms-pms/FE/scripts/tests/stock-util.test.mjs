// =============================================================================
// stock-util.test.mjs — canh HÀM THUẦN của module Kho #38 (src/app/features/main/stock/stock.util.ts):
//   (1) thay đổi tồn có dấu (UI-12-02-7); (2) ô chọn kho / ô lọc kho kèm «(đã ngừng)»; đọc ngữ cảnh GetFormContext; (3) bộ lọc: danh sách Id / mã enum có 0, khoảng ngày, ngày tra, ngưỡng;
//   (4) M7: khoá ô ngày NA-27 / NA-28, ngày quá ngày hệ thống, lối sửa chỉ tới màn có thật; (5) tên cột sắp của M1 đổi về chữ BE; (6) quyền FAIL-CLOSED (Stock chỉ còn Index / Detail — A-197);
//   (7) dừng sau `await`; (8) chứng từ của dòng sổ: phiếu chuyển → phiếu nhập → phiếu kiểm kê → giao dịch + quyền mở từng màn đích.
//   Lập phiếu nhập kho (số lượng, tồn sau nhập, thân lệnh, RequestId, ERR-DUP / ERR-DAY) nay thuộc #28 — xem `stock-receipt-util.test.mjs`.
//   Giới hạn nói thẳng: KHÔNG dựng component / gọi BE / xem trình duyệt. Đột biến thử trên BẢN SAO ngoài cây git: đặt `STOCK_FE_DIR` (bản sao phải có `../room-block` và `../../shared` cạnh nó).
//   Chạy: `node --test scripts/tests/stock-util.test.mjs` hoặc `npm run check:unit`.
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { join } from 'node:path';
import { APP, ROOT, extractExportedFunctions, loadTs } from './_ts-loader.mjs';

const DIR = process.env.STOCK_FE_DIR || join(APP, 'features', 'main', 'stock');
let u;
let m;
let routeMod;
const cleanups = [];

before(async () => {
  const util = await loadTs(join(DIR, 'stock.util.ts'));
  const model = await loadTs(join(DIR, 'stock.model.ts'));
  const route = await loadTs(join(DIR, 'stock-route.util.ts'));
  u = util.mod;
  m = model.mod;
  routeMod = route.mod;
  cleanups.push(util.cleanup, model.cleanup, route.cleanup);
});

after(() => cleanups.forEach((c) => c && c()));

const warehouses = [
  { id: 1, code: 'KHO_CHINH', name: 'Kho chính', isActive: true, isMain: true },
  { id: 2, code: 'BAR', name: 'Quầy bar', isActive: true, isMain: false },
  { id: 3, code: 'CU', name: 'Kho cũ', isActive: false, isMain: false },
];

test('thay đổi tồn có dấu rõ «+10» / «−4», 0 không dấu', () => {
  const f = (n) => String(n);
  assert.equal(u.signedChange(10, f), '+10');
  assert.equal(u.signedChange(-4, f), '−4');
  assert.equal(u.signedChange(0, f), '0');
  assert.equal(u.signedChange(null, f), '');
  // «Số lượng» ở hộp xem: cùng dấu trừ «−», số dương không thêm «+».
  assert.equal(u.minusNumber(-2, f), '−2');
  assert.equal(u.minusNumber(5, f), '5');
  assert.equal(u.minusNumber(0, f), '0');
  assert.equal(u.minusNumber(undefined, f), '');
});

test('kho: danh sách chỉ kho đang dùng; ô lọc gồm kho đã ngừng kèm nhãn', () => {
  assert.deepEqual(u.warehouseOptions(warehouses, true, '(đã ngừng)').map((x) => x.id), [1, 2]);
  assert.deepEqual(u.warehouseOptions(warehouses, false, '(đã ngừng)').map((x) => x.name), ['Kho chính', 'Quầy bar', 'Kho cũ (đã ngừng)']);
});

test('đọc ngữ cảnh: ngày hệ thống về yyyy-MM-dd, thiếu ⇒ null; dữ liệu lạ ⇒ null', () => {
  assert.deepEqual(u.formContextOf({ systemDate: '2026-12-01T00:00:00', warehouses }), { systemDate: '2026-12-01', warehouses });
  assert.equal(u.formContextOf({ systemDate: null, warehouses: [] }).systemDate, null);
  assert.equal(u.formContextOf({ systemDate: '2026-12-01' }), null);
  assert.equal(u.formContextOf(null), null);
});

test('bộ lọc: Id dương / mã enum có 0; cờ «true» từ URL; khoảng ngày sai; ngày tra sau ngày hệ thống; chú thích ngưỡng', () => {
  assert.deepEqual(u.idList('3,1,3,x,0'), [3, 1]);
  assert.deepEqual(u.idList([2, '5', null]), [2, 5]);
  assert.deepEqual(u.codeList('2,0,2'), [0, 2]);
  assert.deepEqual(u.codeList([0]), [0]);
  assert.deepEqual(u.codeList('-1,a'), []);
  assert.equal(u.flagOn('true'), true);
  assert.equal(u.flagOn(true), true);
  assert.equal(u.flagOn('false'), false);
  assert.equal(u.dateRangeInvalid({ dateFrom: '2026-12-02', dateTo: '2026-12-01' }), true);
  assert.equal(u.dateRangeInvalid({ dateFrom: '2026-12-01', dateTo: '2026-12-01' }), false);
  assert.equal(u.dateRangeInvalid({ dateFrom: '2026-12-02' }), false, 'một đầu được');
  assert.equal(u.asOfAfterSystemDate('2026-12-05', '2026-12-01'), true);
  assert.equal(u.asOfAfterSystemDate('2026-12-01', '2026-12-01'), false);
  assert.equal(u.asOfAfterSystemDate('2026-12-05', null), false);
  assert.equal(u.thresholdNoteShown({}), false);
  assert.equal(u.thresholdNoteShown({ warehouseId: [2] }), true);
  assert.equal(u.thresholdNoteShown({ byWarehouse: 'true' }), true);
  // Ô chọn ở cột Kho (UI-12-01-7): một mục ⇔ tham số máy chủ, đọc lại được từ địa chỉ trang (chuỗi).
  const pick = (choice, start = { warehouseId: [9], byWarehouse: true, key: 'bia' }) => { u.applyWarehouseChoice(start, choice); return start; };
  assert.deepEqual(pick(u.WAREHOUSE_SPLIT), { key: 'bia', byWarehouse: true });
  assert.deepEqual(pick(2), { key: 'bia', warehouseId: [2] });
  for (const none of ['', null, undefined]) assert.deepEqual(pick(none), { key: 'bia' });
  assert.equal(u.warehouseChoiceOf({}), null);
  assert.equal(u.warehouseChoiceOf({ byWarehouse: 'true' }), u.WAREHOUSE_SPLIT);
  assert.equal(u.warehouseChoiceOf({ warehouseId: '2' }), 2);
  const old = (params) => { u.normalizeWarehouseParams(params); return params; };
  assert.deepEqual(old({ warehouseId: '1,2', byWarehouse: 'true' }), { byWarehouse: 'true' });
  assert.deepEqual(old({ warehouseId: '1,2' }), {});
  assert.deepEqual(old({ warehouseId: '2', byWarehouse: 'true' }), { warehouseId: '2' });
});

test('M1: lối tắt Nhập kho / Chuyển kho chỉ khi theo dõi kho VÀ đang dùng; tên cột sắp đổi về chữ BE', () => {
  assert.equal(u.receiveAllowed({ useWarehouse: true, productActive: true }), true);
  assert.equal(u.receiveAllowed({ useWarehouse: false, productActive: true }), false);
  assert.equal(u.receiveAllowed({ useWarehouse: true, productActive: false }), false);
  assert.equal(u.receiveAllowed(null), false);
  assert.equal(u.inventorySortBy('productName'), 'ProductName');
  assert.equal(u.inventorySortBy('stock'), 'Stock');
  assert.equal(u.inventorySortBy('PRODUCTCODE'), 'ProductCode');
  assert.equal(u.inventorySortBy('unitName'), '');
  assert.equal(u.inventorySortBy(undefined), '');
  assert.equal(u.productLabel('BIA333', 'Bia 333 lon'), 'BIA333 · Bia 333 lon');
});

test('M7: khoá ô ngày khi lọc NA-27 / NA-28; ngày kiểm sau ngày hệ thống ⇒ không gọi', () => {
  assert.equal(u.integrityDateLocked('NA-27'), true);
  assert.equal(u.integrityDateLocked('na-28'), true);
  assert.equal(u.integrityDateLocked('NA-21'), false);
  assert.equal(u.integrityDateLocked(undefined), false);
  assert.equal(u.integrityDateInvalid('2026-12-02', '2026-12-01'), true);
  assert.equal(u.integrityDateInvalid('2026-12-01', '2026-12-01'), false);
  assert.deepEqual([...m.STOCK_CURRENT_STATE_CHECKS], ['NA-27', 'NA-28']);
});

test('M7 lối sửa: chỉ route CÓ THẬT; M1 không lọc theo Id ⇒ đổi sang tìm theo tên; tham số lạ / ra ngoài ⇒ không gắn', () => {
  assert.deepEqual(u.resolveStockFixLink('/main/stock-movement?productId=7&dateFrom=2026-12-01'), { path: ['stock-movement'], queryParams: { productId: '7', dateFrom: '2026-12-01' } });   // A-200: route PHẲNG
  assert.equal(u.resolveStockFixLink('/main/stock/movement?productId=7'), null, 'route con cũ không còn trong danh sách cho phép (FixLink tính lúc chạy, BE chỉ gửi route phẳng)');
  assert.deepEqual(u.resolveStockFixLink('/main/stock?productId=7', 'Bia'), { path: ['stock'], queryParams: { key: 'Bia' } });
  assert.deepEqual(u.resolveStockFixLink('/main/stock?productId=7'), { path: ['stock'], queryParams: {} });
  // NA-28 (review m5): BE gửi productId + warehouseId (Mã có dấu cách / Unicode không đi được qua bộ lọc tham số) ⇒ nút «Mở chỗ sửa» vẫn có, key = tên có dấu cách / Unicode
  assert.deepEqual(u.resolveStockFixLink('/main/stock?productId=7&warehouseId=3', 'Bia Hà Nội 330'), { path: ['stock'], queryParams: { warehouseId: '3', key: 'Bia Hà Nội 330' } });
  assert.equal(u.resolveStockFixLink('/main/stock?key=BIA%20333&warehouseId=3'), null, 'dạng cũ mã hoá % bị từ chối — BE không còn gửi');
  assert.deepEqual(u.resolveStockFixLink('/main/stock-count?id=5'), { path: ['stock-count'], queryParams: { id: '5' } }, '#39 đã có màn');
  assert.deepEqual(u.resolveStockFixLink('/main/stock-count/approve?id=5'), { path: ['stock-count', 'approve'], queryParams: { id: '5' } });
  assert.equal(u.resolveStockFixLink('https://x.example/main/stock'), null);
  assert.equal(u.resolveStockFixLink('/main/stock?productId=<script>'), null);
  assert.equal(u.resolveStockFixLink(null), null);
});

test('A-200: route cũ stock/<màn> → route phẳng stock-<màn>, GIỮ truy vấn và phần đầu đường dẫn; route khác không đổi', () => {
  const r = routeMod;
  assert.deepEqual([...r.STOCK_LEGACY_SCREENS], ['movement', 'reconciliation', 'integrity']);
  assert.equal(r.stockLegacyRouteUrl('/manage/QUAN_TRI/stock/movement?productId=7&dateFrom=2026-12-01'), '/manage/QUAN_TRI/stock-movement?productId=7&dateFrom=2026-12-01');
  assert.equal(r.stockLegacyRouteUrl('/manage/QUAN_TRI/stock/reconciliation'), '/manage/QUAN_TRI/stock-reconciliation');
  assert.equal(r.stockLegacyRouteUrl('/manage/QUAN_TRI/stock/integrity?checkCode=NA-27'), '/manage/QUAN_TRI/stock-integrity?checkCode=NA-27');
  assert.equal(r.stockLegacyRouteUrl('/manage/QUAN_TRI/stock/movement/?productId=7'), '/manage/QUAN_TRI/stock-movement?productId=7', 'gạch chéo cuối bị bỏ');
  assert.equal(r.stockLegacyRouteUrl('/manage/QUAN_TRI/stock/movement'), '/manage/QUAN_TRI/stock-movement');
  for (const same of ['/manage/QUAN_TRI/stock-movement?productId=7', '/manage/QUAN_TRI/stock', '/manage/QUAN_TRI/stock?key=Bia', '/manage/QUAN_TRI/stock-count?id=3', '/manage/QUAN_TRI/operations-report/stock']) {
    assert.equal(r.stockLegacyRouteUrl(same), same);
  }
});

test('quyền FAIL-CLOSED: hành động khai mà DB chưa có ⇒ khoá giả; chưa đăng ký controller ⇒ giữ nguyên', () => {
  const keys = u.failClosedRoleKeys({ Index: 'a' }, true, m.STOCK_ROLE_ACTIONS);
  assert.equal(keys.Index, 'a');
  assert.equal(keys.Detail, '__no-role-Detail__');
  assert.deepEqual(u.failClosedRoleKeys({}, false, m.STOCK_ROLE_ACTIONS), {});
});

test('dừng sau await khi hộp đóng, khách sạn đổi hoặc hộp «bỏ thay đổi» mở (lessons #25)', () => {
  assert.equal(u.mustStop(false, 3, 3, false), false);
  assert.equal(u.mustStop(true, 3, 3, false), true);
  assert.equal(u.mustStop(false, 3, 4, false), true);
  assert.equal(u.mustStop(false, 3, 3, true), true);
});

test('chứng từ của dòng sổ: phiếu chuyển → phiếu nhập → phiếu kiểm kê → giao dịch; nhập tay ⇒ không có (R-12-02-26)', () => {
  assert.deepEqual(u.documentOf({ transferId: 4 }), { kind: 'transfer', id: 4 });
  assert.deepEqual(u.documentOf({ stockReceiptId: 12 }), { kind: 'receipt', id: 12 });
  assert.deepEqual(u.documentOf({ stockCountId: 9 }), { kind: 'count', id: 9 });
  assert.deepEqual(u.documentOf({ transactionId: 120 }), { kind: 'transaction', id: 120 });
  assert.deepEqual(u.documentOf({ transferId: 4, stockReceiptId: 12, stockCountId: 9, transactionId: 120 }), { kind: 'transfer', id: 4 });
  assert.deepEqual(u.documentOf({ stockReceiptId: 12, stockCountId: 9, transactionId: 120 }), { kind: 'receipt', id: 12 });
  assert.equal(u.documentOf({ transferId: null, stockReceiptId: null, stockCountId: null, transactionId: null }), null);
  assert.equal(u.documentOf(null), null);
});

test('quyền mở Chứng từ: đúng controller + action Detail của màn đích; thiếu quyền ⇒ khoá giả, ô chỉ là chữ (R-12-02-26, RD-75)', async () => {
  // Dùng ĐÚNG hàm `roleKeyOf` thật của lõi làm stub ⇒ đổi 'Detail' thành 'Index' trong stock-document.ts là test đỏ.
  const coreBase = join(ROOT, '..', '..', '..', '0.Core', 'src', 'Core', 'FE', 'platform', 'ui', 'base');
  const loaded = await loadTs(join(DIR, 'parts', 'stock-document.ts'), { stubs: { '@ui/base/object-history': extractExportedFunctions(join(coreBase, 'object-history.ts'), ['roleKeyOf']) } });
  cleanups.push(loaded.cleanup);
  const key = loaded.mod.documentRoleKey;
  const controller = (id, actions) => ({ id, roleActions: actions.map((actionName) => ({ actionName, hashRole: `${id}/${actionName}` })) });
  const context = (...roleControllers) => ({ categoryData: { roleControllers } });
  const full = context(controller('StockCount', ['Index', 'Detail']), controller('StockReceipt', ['Index', 'Detail']), controller('Folio', ['Index', 'Detail']));
  assert.equal(key(full, 'count', ''), 'StockCount/Detail');
  assert.equal(key(full, 'receipt', ''), 'StockReceipt/Detail');
  assert.equal(key(full, 'transaction', ''), 'Folio/Detail');
  assert.equal(key(full, 'transfer', 'quyen-chuyen-kho'), 'quyen-chuyen-kho');
  const indexOnly = context(controller('StockCount', ['Index']), controller('StockReceipt', ['Index']), controller('Folio', ['Index']));
  assert.equal(key(indexOnly, 'receipt', ''), '__no-role-StockReceipt-Detail__');
  assert.equal(key(indexOnly, 'count', ''), '__no-role-StockCount-Detail__');
  assert.equal(key(indexOnly, 'transaction', ''), '__no-role-Folio-Detail__');
  assert.equal(key(context(), 'count', ''), '__no-role-StockCount-Detail__');
});

test('tên kiểm đọc được thay mã: bốn kiểm có khoá riêng, mã lạ / trống ⇒ «Kiểm khác» (R-12-05-39)', () => {
  for (const code of m.STOCK_INTEGRITY_CHECKS) assert.equal(u.checkNameKey(code), `stock.checks.${code}`);
  assert.equal(u.checkNameKey('NA-99'), 'stock.checks.other');
  assert.equal(u.checkNameKey(undefined), 'stock.checks.other');
});

test('productTitle: gợi ý ô Sản phẩm một dòng «Tên · Mã»; thiếu mã hoặc tên thì chỉ phần còn lại, cắt khoảng trắng', () => {
  assert.equal(u.productTitle('Bia Heineken', 'BAR_BIA_HEINEKEN'), 'Bia Heineken · BAR_BIA_HEINEKEN');
  assert.equal(u.productTitle('  Mì ly ', ' MB_MI_LY '), 'Mì ly · MB_MI_LY');
  assert.equal(u.productTitle('Mì ly', ''), 'Mì ly');
  assert.equal(u.productTitle(null, 'MB_MI_LY'), 'MB_MI_LY');
  assert.equal(u.productTitle(undefined, undefined), '');
});
