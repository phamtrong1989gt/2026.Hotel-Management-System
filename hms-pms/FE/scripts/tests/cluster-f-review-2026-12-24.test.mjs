// =============================================================================
// cluster-f-review-2026-12-24.test.mjs — HÀNH VI các sửa của «đợt sửa sau review độc lập 24/12» ở cụm F (Kho · Đơn vị tính · Sản phẩm · Buồng phòng), phần HỘP SỬA:
//   (R12-F a) Hộp Sửa Đơn vị tính / Sửa kho gặp ERR-STATE (xung đột khoá lạc quan) nạp lại bản mới bằng `reloadDetailAfterCreate` của lõi — KHÔNG gọi lại `initFormWithDto`
//             (gọi lại bật `dtoPending` ⇒ thân hộp bị ẩn trong lúc chờ chi tiết = nháy); như hộp Sửa sản phẩm. Đơn vị tính: đếm lại khoá ô Tên CHỜ nạp xong để chép Tên gốc từ bản MỚI.
//   (R12-F b) Câu lùi `deleteBlocked` (kho / sản phẩm) không còn ghép {{n}} sát danh sách loại («đang được dùng ở {{n}} dịch vụ, giao dịch …» đọc như n chỉ là số dịch vụ).
//   (Số trong câu) Câu chặn Xoá của ba hộp nêu LOẠI với số kiểu Việt «1.234» qua `formatMoneyVi` (bộ định dạng PMS, `@core/utils/money.util` THẬT) — không `toLocaleString`.
// Cách chạy: lớp hộp THẬT nạp bằng `_catalog-dialog-harness.mjs` (lớp nền / dịch / service / hộp xác nhận giả; FormGroup + validator + money.util + count-confirm.ts là mã thật).
// Giới hạn nói thẳng: KHÔNG dựng Angular, KHÔNG chạy g-dialog-footer thật (nơi toast + đóng hộp), KHÔNG kiểm `dtoPending` thật của lớp nền lõi — chỉ kiểm hộp GỌI ĐÚNG HÀM nạp lại
// (`reloadDetailAfterCreate`, không phải `initFormWithDto`) và thứ tự các lời gọi.
// Đột biến thử 2026-12-24 trên BẢN SAO ngoài git (đặt `CLUSTER_F_FEATURES` / `HOUSEKEEPING_FE_DIR` / `WAREHOUSE_WIRING_DIR` trỏ tới bản sao `features` đã bị phá; bản đối chứng xanh 3/3), 19/19 đỏ: ERR-STATE về `initFormWithDto` (Đơn vị tính, Kho) · bỏ `await` nạp lại ·
// bỏ đếm lại khoá Tên · bỏ chốt `!hotelChanged` · số đếm về `String(n)` / `toLocaleString` (3 hộp) · câu lùi cũ (vi kho, en sản phẩm) · JSDoc cũ · «Sao chép danh sách lỗi» về batchNo/itemNo, STT từ 0, mã trộn vào câu, đổi chỗ cột, bỏ gọt tab, dấu phẩy thay tab.
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { existsSync, readFileSync, readdirSync, statSync } from 'node:fs';
import { join } from 'node:path';
import { APP, ROOT, loadTs } from './_ts-loader.mjs';
import { loadDialogs, ok, rx } from './_catalog-dialog-harness.mjs';

const FEATURES = process.env.CLUSTER_F_FEATURES || join(APP, 'features');
const MAIN = join(FEATURES, 'main');
const PLATFORM = join(ROOT, JSON.parse(readFileSync(join(ROOT, 'fe-app.json'), 'utf8')).kit, 'platform');
const CLUSTER = ['housekeeping', 'stock', 'stock-receipt', 'stock-transfer', 'stock-count', 'warehouse', 'measure-unit', 'product'];

const wait = (ms = 0) => new Promise((resolve) => setTimeout(resolve, ms));
const code = (text) => text.replace(/<!--[\s\S]*?-->/g, '').replace(/\/\*[\s\S]*?\*\//g, '').replace(/^\s*\/\/.*$/gm, '').replace(/\s\/\/.*$/gm, '');

/** Bộ «đếm rồi chặn» giả của lõi cho Xoá: đếm (để `counted` của hộp được giữ lại) rồi chặn bằng câu lùi `{ blockedKey }:core` — như `referenceDeleteGate` khi tổng > 0. */
const GATE = `export const createCountConfirm = () => ({
  inDialog: async () => ({ outcome: 'proceed' }),
  deleteGate: async (o: any) => {
    await new Promise((resolve) => o.countApi().subscribe({ next: resolve, error: () => resolve(null) }));
    return { ok: false, message: o.blockedKey + ':core' };
  },
});`;
/** `formatMoneyVi` THẬT của PMS (nạp ở `before`). */
const MONEY = `export const formatMoneyVi = (globalThis as any).__clusterFMoney.formatMoneyVi;`;

const STALE = { status: false, message: 'Dữ liệu đã được người khác thay đổi — hãy tải lại rồi làm lại', field: 'ExpectedUpdatedDate' };
const LABELS = { Service: 'Dịch vụ', Product: 'Sản phẩm', TransactionItem: 'Giao dịch bán', StockMovement: 'Biến động kho' };

/** Dịch giả: nhãn bảng tham chiếu thật; mọi khoá khác trả `khoá|tham số JSON` để so chính xác. */
const translate = {
  instant: (key, params) => (key.includes('.refTable.') ? (LABELS[key.split('.').pop()] ?? key) : params ? `${key}|${JSON.stringify(params)}` : key),
};

const loaded = {};
let money;
before(async () => {
  money = await loadTs(join(PLATFORM, 'core', 'utils', 'money.util.ts'));
  globalThis.__clusterFMoney = money.mod;
  loaded.unit = await loadDialogs({
    moduleDir: join(MAIN, 'measure-unit'),
    entries: [{ entry: ['edit', 'measure-unit-edit.component.ts'], className: 'MeasureUnitEditComponent' }],
    stubs: { '../measure-unit.service': 'export class MeasureUnitService {}', '@core/utils/money.util': MONEY },
  });
  loaded.warehouse = await loadDialogs({
    moduleDir: join(MAIN, 'warehouse'),
    entries: [{ entry: ['edit', 'warehouse-edit.component.ts'], className: 'WarehouseEditComponent' }],
    stubs: { '../warehouse.service': 'export class WarehouseService {}', '@core/utils/money.util': MONEY, '@ui/dialogs/count-confirm/count-confirm.factory': GATE },
  });
  loaded.product = await loadDialogs({
    moduleDir: join(MAIN, 'product'),
    entries: [{ entry: ['edit', 'product-edit.component.ts'], className: 'ProductEditComponent' }],
    stubs: { '../product.service': 'export class ProductService {}', '@core/utils/money.util': MONEY, '@ui/dialogs/count-confirm/count-confirm.factory': GATE },
  });
});
after(() => {
  for (const l of Object.values(loaded)) l?.cleanup();
  money?.cleanup();
  delete globalThis.__clusterFMoney;
});

/** Chọn thế giới giả của một module (mỗi `loadDialogs` ghi đè biến toàn cục — lớp nền đọc nó lúc DỰNG hộp). Đặt lại dịch / ngữ cảnh / hộp. */
function use(name) {
  const world = loaded[name].world;
  globalThis.__catalogDialogHarness = world;
  world.calls = [];
  world.initCalls = [];
  world.roleContext = { currentDepartment: 11 };
  world.translate = translate;
  world.dialog = { open: () => ({ afterClosed: () => rx.of(true) }) };
  return world;
}

const UNIT_DTO = { id: 5, code: 'LON', name: 'Lon', status: true, createdDate: '2026-11-01T08:00:00.1234567', updatedDate: '2026-12-01T09:00:01.7654321' };
const WAREHOUSE_DTO = { id: 5, code: 'KHO-A', name: 'Kho A', isActive: true, createdDate: '2026-11-01T08:00:00.1234567', updatedDate: '2026-12-01T09:00:01.7654321' };
const PRODUCT_DTO = { id: 7, code: 'SP01', name: 'Nước suối', status: true, unitId: 3, price: 25000, importPrice: 18000, useWarehouse: false, serviceIds: [7] };

/** Mở hộp Sửa đơn vị tính (ngOnInit + đếm khoá ô Tên đầu tiên đã chạy xong). `edit` = phong bì (hoặc hàm) mà Edit trả; `refs` = CountReferences. */
async function openUnit({ edit, refs = [] }) {
  const world = use('unit');
  world.refs = refs;
  world.service = {
    edit: (payload) => { world.calls.push(['edit']); return rx.of(typeof edit === 'function' ? edit(payload) : edit); },
    countReferences: () => { world.calls.push(['count']); return rx.of(ok(world.refs)); },
    delete: () => rx.of(ok(null)),
  };
  const c = new loaded.unit.classes.MeasureUnitEditComponent({}, { dto: { ...UNIT_DTO }, command: { id: 5 }, roleKey: {} }, {});
  c.ngOnInit();
  await wait();
  c.form.patchValue({ id: 5, code: 'LON', name: 'Lon moi', status: true });
  return { c, world };
}

/** Mở hộp Sửa kho (ngOnInit đã chạy). `edit` = phong bì (hoặc hàm) mà Edit trả. */
function openWarehouse({ edit, refs = [] }) {
  const world = use('warehouse');
  world.service = {
    edit: (payload) => { world.calls.push(['edit']); return rx.of(typeof edit === 'function' ? edit(payload) : edit); },
    countReferences: () => { world.calls.push(['count']); return rx.of(ok(refs)); },
    delete: () => rx.of(ok(null)),
  };
  const c = new loaded.warehouse.classes.WarehouseEditComponent({}, { dto: { ...WAREHOUSE_DTO }, command: { id: 5 }, roleKey: {} }, {});
  c.ngOnInit();
  c.form.patchValue({ id: 5, code: 'KHO-A', name: 'Kho A moi', isActive: true });
  return { c, world };
}

// ── R12-F a — ERR-STATE nạp lại bằng reloadDetailAfterCreate ─────────────────────────────────────────────────────────────────────────────────────────

test('Đơn vị tính — ERR-STATE: nạp lại bằng reloadDetailAfterCreate (KHÔNG initFormWithDto ⇒ thân hộp không bị ẩn), rồi đếm lại khoá ô Tên; trả phong bì cho footer toast', async () => {
  const { c, world } = await openUnit({ edit: STALE });
  assert.equal(world.initCalls.length, 1, 'chỉ lần nạp lúc mở hộp');
  const res = await c.saveApi(true);
  await wait();
  assert.deepEqual(res, STALE, 'phong bì ERR-STATE trả nguyên cho footer');
  assert.equal(world.initCalls.length, 1, 'ERR-STATE KHÔNG gọi lại initFormWithDto (nó bật dtoPending ⇒ ẩn thân hộp)');
  assert.deepEqual(world.calls, [['count'], ['edit'], ['reload'], ['count']], 'đếm lúc mở → ghi → nạp lại → đếm lại (bản mới có thể đã được dùng)');
});

test('Đơn vị tính — ERR-STATE rồi đơn vị ĐÃ được dùng: ô Tên chép lại từ bản MỚI (đếm lại CHỜ nạp xong), rồi khoá', async () => {
  const { c, world } = await openUnit({ edit: STALE });
  world.refs = [{ tableName: 'Service', count: 2 }];
  c.reloadDetailAfterCreate = async () => {   // lõi: GetById về MUỘN rồi mới thay data.dto
    world.calls.push(['reload']);
    await wait(5);
    c.data.dto = { ...c.data.dto, name: 'Tên do người khác sửa', updatedDate: '2026-12-02T00:00:00' };
  };
  await c.saveApi(true);
  await wait(25);
  assert.equal(c.nameLock, 'locked');
  assert.equal(c.form.get('name').disabled, true, 'ô Tên khoá');
  assert.equal(c.form.get('name').value, 'Tên do người khác sửa', 'Tên chép từ bản MỚI, không phải bản cũ lúc mở hộp');
});

test('Đơn vị tính — lỗi khác (trùng Mã / thành công) KHÔNG nạp lại; lỗi ở trường Tên chỉ đếm lại khoá, không nạp lại', async () => {
  const dup = await openUnit({ edit: { status: false, message: 'trùng', field: 'Code' } });
  await dup.c.saveApi(true);
  await wait();
  assert.deepEqual(dup.world.calls, [['count'], ['edit']]);

  const good = await openUnit({ edit: ok({ id: 5 }) });
  await good.c.saveApi(true);
  await wait();
  assert.deepEqual(good.world.calls, [['count'], ['edit']]);

  const name = await openUnit({ edit: { status: false, message: 'Tên đã dùng', field: 'Name' } });
  await name.c.saveApi(true);
  await wait();
  assert.deepEqual(name.world.calls, [['count'], ['edit'], ['count']]);
});

test('Kho — ERR-STATE: nạp lại bằng reloadDetailAfterCreate (KHÔNG initFormWithDto); lỗi khác không nạp lại', async () => {
  const stale = openWarehouse({ edit: STALE });
  const res = await stale.c.saveApi(true);
  assert.deepEqual(res, STALE);
  assert.equal(stale.world.initCalls.length, 1, 'chỉ lần nạp lúc mở hộp — ERR-STATE không gọi lại initFormWithDto');
  assert.deepEqual(stale.world.calls, [['edit'], ['reload']]);

  const dup = openWarehouse({ edit: { status: false, message: 'trùng', field: 'Name' } });
  await dup.c.saveApi(true);
  assert.deepEqual(dup.world.calls, [['edit']]);
});

test('Kho — khách sạn đổi NGAY trong lúc lệnh Sửa đang bay rồi ERR-STATE ⇒ KHÔNG nạp lại (không đọc bản của khách sạn mới vào hộp cũ)', async () => {
  let box;
  box = openWarehouse({
    edit: () => {
      box.world.roleContext.currentDepartment = 22;   // CÙNG đối tượng mà hộp đã chụp lúc dựng
      box.c.onContextChanged({ kind: 'account' });
      return STALE;
    },
  });
  await box.c.saveApi(true);
  assert.equal(box.c.hotelChanged, true);
  assert.deepEqual(box.world.calls, [['edit']], 'không reload');
});

// ── Số trong câu chặn Xoá: số kiểu Việt qua formatMoneyVi + câu lùi đọc đúng ────────────────────────────────────────────────────────────────────────

test('Đơn vị tính — câu chặn Xoá nêu LOẠI, số kiểu Việt «1.234.567» (formatMoneyVi), bảng 0 bị bỏ', async () => {
  const world = use('unit');
  world.service = { countReferences: () => rx.of(ok([{ tableName: 'Service', count: 1234567 }, { tableName: 'Product', count: 5 }, { tableName: 'Lạ', count: 0 }])) };
  const c = new loaded.unit.classes.MeasureUnitEditComponent({}, { dto: { ...UNIT_DTO }, command: { id: 5 }, roleKey: {} }, {});
  assert.deepEqual(await c.checkDelete(), { ok: false, message: 'measure-unit.deleteBlockedBy|{"list":"1.234.567 dịch vụ, 5 sản phẩm"}' });
});

test('Kho — câu chặn Xoá nêu LOẠI với số kiểu Việt; không dựng được vế loại ⇒ giữ câu lùi của lõi', async () => {
  const world = use('warehouse');
  world.service = { countReferences: () => rx.of(ok([{ tableName: 'Service', count: 1234567 }, { tableName: 'TransactionItem', count: 5 }])) };
  const c = new loaded.warehouse.classes.WarehouseEditComponent({}, { dto: { ...WAREHOUSE_DTO }, command: { id: 5 }, roleKey: {} }, {});
  assert.deepEqual(await c.checkDelete(), { ok: false, message: 'warehouse.deleteBlockedBy|{"list":"1.234.567 dịch vụ, 5 giao dịch bán"}' });

  world.service = { countReferences: () => rx.of(ok('không phải mảng')) };
  const odd = new loaded.warehouse.classes.WarehouseEditComponent({}, { dto: { ...WAREHOUSE_DTO }, command: { id: 5 }, roleKey: {} }, {});   // service được chụp lúc dựng hộp
  assert.deepEqual(await odd.checkDelete(), { ok: false, message: 'warehouse.deleteBlocked:core' }, 'phản hồi lạ ⇒ câu lùi {n} của lõi');
});

test('Sản phẩm — câu chặn Xoá nêu LOẠI với số kiểu Việt; không dựng được vế loại ⇒ giữ câu lùi của lõi', async () => {
  const world = use('product');
  world.service = { countReferences: () => rx.of(ok([{ tableName: 'TransactionItem', count: 1234567 }, { tableName: 'StockMovement', count: 5 }])) };
  const c = new loaded.product.classes.ProductEditComponent({}, { dto: { ...PRODUCT_DTO }, command: { id: 7 }, roleKey: {} }, {});
  assert.deepEqual(await c.checkDelete(), { ok: false, message: 'product.deleteBlockedBy|{"list":"1.234.567 giao dịch bán, 5 biến động kho"}' });

  world.service = { countReferences: () => rx.of(ok({})) };
  const odd = new loaded.product.classes.ProductEditComponent({}, { dto: { ...PRODUCT_DTO }, command: { id: 7 }, roleKey: {} }, {});
  assert.deepEqual(await odd.checkDelete(), { ok: false, message: 'product.deleteBlocked:core' }, 'phản hồi lạ ⇒ câu lùi {n} của lõi');
});

test('Cả cụm F: không còn .toLocaleString( trong mã (số trong câu qua bộ định dạng PMS); JSDoc không nhận bừa «bộ định dạng của lõi» cho formatCount', () => {
  const offenders = [];
  const walk = (dir) => {
    for (const name of readdirSync(dir)) {
      const path = join(dir, name);
      if (statSync(path).isDirectory()) walk(path);
      else if (name.endsWith('.ts') && /\.toLocaleString\(/.test(code(readFileSync(path, 'utf8')))) offenders.push(path.slice(MAIN.length + 1));
    }
  };
  for (const m of CLUSTER) if (existsSync(join(MAIN, m))) walk(join(MAIN, m));
  assert.deepEqual(offenders, [], 'số trong câu viết qua formatMoneyVi (@core/utils/money.util)');
  for (const [m, file] of [['warehouse', 'warehouse-references.util.ts'], ['measure-unit', 'measure-unit-references.util.ts'], ['product', 'product-references.util.ts']]) {
    assert.doesNotMatch(readFileSync(join(MAIN, m, file), 'utf8'), /bộ định dạng (số )?(của lõi)/, `${file}: formatCount do nơi gọi truyền vào, không phải của lõi`);
  }
  for (const [m, file] of [['warehouse', 'warehouse-edit.component.ts'], ['measure-unit', 'measure-unit-edit.component.ts'], ['product', 'product-edit.component.ts']]) {
    const src = code(readFileSync(join(MAIN, m, 'edit', file), 'utf8'));
    assert.match(src, /import \{ formatMoneyVi \} from '@core\/utils\/money\.util';/, `${file}: dùng bộ định dạng số của PMS`);
    assert.match(src, /\(n\) => formatMoneyVi\(n, \{ maxDecimals: 0 \}\)/, `${file}: số đếm là số nguyên`);
  }
});

test('Câu lùi deleteBlocked (kho / sản phẩm): {{n}} không đứng sát danh sách loại (đọc như «n dịch vụ»), liệt kê đủ loại chặn thật', () => {
  const j = (m, lang) => JSON.parse(readFileSync(join(MAIN, m, 'i18n', `${lang}.json`), 'utf8'))[m].deleteBlocked;
  for (const [m, kinds] of [['warehouse', ['dịch vụ', 'giao dịch', 'biến động kho', 'kiểm kê', 'chuyển kho']], ['product', ['giao dịch', 'biến động kho', 'kiểm kê', 'chuyển kho']]]) {
    const vi = j(m, 'vi');
    const en = j(m, 'en');
    assert.match(vi, /\{\{n\}\}/);
    assert.match(en, /\{\{n\}\}/);
    assert.doesNotMatch(vi, /\{\{n\}\}\s+(dịch vụ|giao dịch|biến động|kiểm kê|chuyển kho)/, `${m}: vi — {{n}} sát danh sách loại`);
    assert.doesNotMatch(en, /\{\{n\}\}\s+(services|transactions|stock movements|stock counts|transfers)/, `${m}: en — {{n}} sát danh sách loại`);
    for (const kind of kinds) assert.ok(vi.includes(kind), `${m}: vi thiếu loại «${kind}»`);
    assert.match(vi, /\(tổng \{\{n\}\} mục\)/, `${m}: số nói rõ là TỔNG của mọi loại`);
  }
});
