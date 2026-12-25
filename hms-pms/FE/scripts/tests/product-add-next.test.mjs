// =============================================================================
// product-add-next.test.mjs — HÀNH VI THẬT của hộp Thêm / Sửa Sản phẩm và hộp «Đổi giá, giá nhập và cờ kho» sau đợt «dễ nhập» (dev 2026-12-09) + review độc lập (dev «sửa luôn đi»):
//   (1) «Lưu và thêm mới» nhớ ĐÚNG hai thứ — Đơn vị + Dịch vụ liên kết — và KHÔNG nhớ Giá · Giá nhập · cờ kho (cờ kho KHÔNG chọn sẵn: sau reset là `null`, KHÔNG phải `false`) · Mã · Tên; giá trị máy chọn lại không làm ô dirty.
//   (2) Nhóm radio «Theo dõi tồn kho»: `yesNoOptions` mang bool THẬT `true` / `false` làm Id (không chuỗi 'true' / 'false'); chọn «Không» ⇒ Lưu gửi `useWarehouse: false` (false KHÔNG bị coi là trống); chưa chọn gì ⇒ lỗi
//       `required` của lõi (câu `product.useWarehouseRequired`) chặn Lưu, KHÔNG gọi Create. Hộp Đổi giá: công tắc phát bool ⇒ lệnh EditPricing mang bool THẬT.
//   (3) Ô Mã khoá khi Sửa và VẪN khoá sau khi đếm tham chiếu (0 hoặc > 0); lệnh Sửa vẫn mang Mã, KHÔNG mang Giá / Giá nhập / cờ kho.
//   (4) `unitNoteMode`: câu khoá ngắn chạy `float`; hai câu LỖI dài (không tải được đơn vị · không đếm được tham chiếu) chạy `warn` để không bị cắt một dòng.
//   (5) `servicePending` (dòng nhắc cam dưới ô Dịch vụ, dev 2026-12-09 «sửa đi»): hộp Thêm KHÔNG nhắc sẵn (chỉ lỗi `required` của lõi); hộp Sửa chỉ nhắc khi sản phẩm vốn đã mất hết dịch vụ (R-02-11-21).
// Cách chạy: mã THẬT của hai lớp hộp + form THẬT của @angular/forms + hàm thuần + validator thật của lõi; chỉ giả lớp nền hộp / service / DI (scripts/tests/_catalog-dialog-harness.mjs). Giới hạn nói thẳng: KHÔNG dựng giao diện —
//   nhóm radio thật (`ct-radio-group`) và nút «Lưu và thêm mới» của lõi không chạy ở đây: giá trị ô được đặt như nhóm radio phát (Id của mục), bước reset mô phỏng đúng dialog-save-flow.ts:443-462 (`resetForNext` của harness).
// Đột biến thử trên BẢN SAO (không sửa mã thật): đặt `PRODUCT_WIRING_DIR` trỏ tới `<bản sao>/features/main/product` (kèm `<bản sao>/features/shared`).
// Chạy: `node --test scripts/tests/product-add-next.test.mjs`.
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { join } from 'node:path';
import { APP } from './_ts-loader.mjs';
import { fail, loadDialogs, ok, resetForNext, rx } from './_catalog-dialog-harness.mjs';

const DIR = process.env.PRODUCT_WIRING_DIR || join(APP, 'features', 'main', 'product');

let Edit;
let Pricing;
let world;
let cleanup;
before(async () => {
  const r = await loadDialogs({
    moduleDir: DIR,
    entries: [
      { entry: ['edit', 'product-edit.component.ts'], className: 'ProductEditComponent' },
      { entry: ['pricing', 'product-pricing.component.ts'], className: 'ProductPricingComponent' },
    ],
    stubs: { '../product.service': 'export class ProductService {}', '@core/utils/money.util': 'export const formatMoneyVi = (n: number) => String(n);' },
  });
  Edit = r.classes.ProductEditComponent;
  Pricing = r.classes.ProductPricingComponent;
  world = r.world;
  cleanup = r.cleanup;
});
after(() => cleanup?.());

const UNITS = [{ id: 3, code: 'LON', name: 'Lon', status: true }, { id: 4, code: 'CHAI', name: 'Chai', status: true }];
const SERVICES = [{ id: 7, code: 'DV7', name: 'Nước', displayName: 'DV7 - Nước', billType: 1, status: true }, { id: 9, code: 'DV9', name: 'Bia', displayName: 'DV9 - Bia', billType: 1, status: true }];

/** Service giả: danh sách đơn vị / dịch vụ, đếm tham chiếu, và ghi lại thân Create / Edit / EditPricing. `services` = danh mục dịch vụ chọn được ([] = khách sạn chưa có dịch vụ nào); `searchFails` = lượt tìm dịch vụ báo lỗi. */
function makeService({ refs = [], services = SERVICES, searchFails = false } = {}) {
  const log = [];
  return {
    log,
    searchUnits: () => rx.of(ok(UNITS)),
    searchServices: (key) => { log.push(['searchServices', key]); return rx.of(searchFails ? fail('lỗi tải dịch vụ') : ok(services)); },
    countReferences: (id) => { log.push(['countReferences', id]); return rx.of(ok(refs)); },
    create: (payload) => { log.push(['create', payload]); return rx.of(ok({ id: 55 })); },
    edit: (payload) => { log.push(['edit', payload]); return rx.of(ok({ id: payload.id })); },
    editPricing: (payload) => { log.push(['editPricing', payload]); return rx.of(ok({ id: payload.id })); },
  };
}

function reset(service) {
  world.calls = [];
  world.initCalls = [];
  world.service = service;
  world.roleContext = { currentDepartment: 11 };
  world.dialog = { open: () => ({ afterClosed: () => rx.of(true) }) };
}

/** Mở hộp THÊM: dựng + ngOnInit (nạp đơn vị + dịch vụ ban đầu); `snapshot` = ảnh chụp giá trị lúc mở của lõi. */
function openCreate() {
  const service = makeService();
  reset(service);
  const dialog = new Edit({}, { command: null, dto: null, roleKey: {} }, {});
  dialog.ngOnInit();
  return { dialog, service, snapshot: dialog.form.getRawValue() };
}

/** Id của mục radio có nhãn `base.yes` / `base.no` — đúng giá trị nhóm radio phát khi người dùng bấm mục đó. */
const radioId = (dialog, label) => dialog.yesNoOptions.find((o) => o.name === label).id;

/** Điền hợp lệ một sản phẩm mới (cờ kho theo `choice`: 'base.yes' | 'base.no' | null = chưa chọn). */
function fill(dialog, choice = 'base.yes') {
  dialog.form.patchValue({ code: 'SP01', name: 'Nước suối', unitId: 3, price: 25000, importPrice: 18000, serviceIds: [7, 9] });
  if (choice !== null) dialog.form.get('useWarehouse').setValue(radioId(dialog, choice));
}

const valueOf = (dialog, name) => dialog.form.get(name).value;

test('«Lưu và thêm mới» nhớ ĐÚNG Đơn vị + Dịch vụ liên kết; Mã · Tên · Giá · Giá nhập để trống; cờ kho về null (KHÔNG chọn sẵn, không phải false)', async () => {
  const { dialog, service, snapshot } = openCreate();
  fill(dialog, 'base.yes');
  const saved = await dialog.saveApi(false);
  assert.equal(saved.status, true);
  assert.equal(service.log.filter(([k]) => k === 'create').length, 1);
  resetForNext(dialog, snapshot);
  assert.equal(valueOf(dialog, 'unitId'), 3, 'Đơn vị được nhớ');
  assert.deepEqual(valueOf(dialog, 'serviceIds'), [7, 9], 'Dịch vụ liên kết được nhớ');
  for (const name of ['code', 'name', 'price', 'importPrice']) assert.equal(valueOf(dialog, name), null, `${name} để trống`);
  assert.strictEqual(valueOf(dialog, 'useWarehouse'), null, 'cờ kho chưa chọn = null');
  assert.equal(dialog.form.get('useWarehouse').errors?.required?.messageKey, 'product.useWarehouseRequired', 'chưa chọn cờ kho ⇒ lỗi required của lõi (câu nhắc riêng)');
  assert.equal(dialog.form.valid, false, 'Lưu tiếp bị chặn cho tới khi chọn cờ kho');
});

test('chọn «Không» (false) ở lần Lưu trước ⇒ sau «Lưu và thêm mới» cờ kho vẫn là null — KHÔNG nhớ false', async () => {
  const { dialog, snapshot } = openCreate();
  fill(dialog, 'base.no');
  assert.equal((await dialog.saveApi(false)).status, true);
  resetForNext(dialog, snapshot);
  assert.strictEqual(valueOf(dialog, 'useWarehouse'), null);
  assert.equal(valueOf(dialog, 'price'), null);
  assert.equal(valueOf(dialog, 'importPrice'), null);
});

test('Đơn vị + Dịch vụ chọn lại bằng máy KHÔNG đánh dấu dirty / touched (đóng hộp ngay không bị hỏi bỏ thay đổi)', async () => {
  const { dialog, snapshot } = openCreate();
  fill(dialog);
  await dialog.saveApi(false);
  resetForNext(dialog, snapshot);
  for (const name of ['unitId', 'serviceIds', 'code', 'price', 'useWarehouse']) {
    assert.equal(dialog.form.get(name).dirty, false, `${name}.dirty`);
    assert.equal(dialog.form.get(name).touched, false, `${name}.touched`);
  }
  assert.equal(dialog.form.dirty, false);
  assert.ok(dialog.serviceOptions.length >= 2, 'lựa chọn dịch vụ dựng lại theo form mới (chứa mục đang chọn)');
});

test('Đơn vị không còn trong danh sách vừa nạp (đã đổi khách sạn) ⇒ KHÔNG chọn lại', async () => {
  const { dialog, snapshot } = openCreate();
  fill(dialog);
  await dialog.saveApi(false);
  dialog.units = [{ id: 4, name: 'Chai', status: true }];   // danh sách đơn vị nạp lại sau khi đổi khách sạn — đơn vị 3 không còn
  resetForNext(dialog, snapshot);
  assert.equal(valueOf(dialog, 'unitId'), null);
});

test('nhóm radio «Theo dõi tồn kho»: Id của mục là bool THẬT true / false (không chuỗi), nhãn base.yes / base.no', () => {
  const { dialog } = openCreate();
  assert.deepEqual(dialog.yesNoOptions.map((o) => o.id), [true, false]);
  assert.deepEqual(dialog.yesNoOptions.map((o) => typeof o.id), ['boolean', 'boolean']);
  assert.deepEqual(dialog.yesNoOptions.map((o) => o.name), ['base.yes', 'base.no']);
});

test('Lưu với «Không» gửi useWarehouse: false (false KHÔNG bị coi là trống); «Có» gửi true; chưa chọn ⇒ lỗi required của lõi chặn Lưu, KHÔNG gọi Create', async () => {
  const no = openCreate();
  fill(no.dialog, 'base.no');
  assert.equal(no.dialog.form.get('useWarehouse').errors, null, 'false hợp lệ');
  assert.equal((await no.dialog.saveApi(false)).status, true);
  const sentNo = no.service.log.find(([k]) => k === 'create')[1];
  assert.strictEqual(sentNo.useWarehouse, false);

  const yes = openCreate();
  fill(yes.dialog, 'base.yes');
  await yes.dialog.saveApi(false);
  assert.strictEqual(yes.service.log.find(([k]) => k === 'create')[1].useWarehouse, true);

  const none = openCreate();
  fill(none.dialog, null);
  assert.strictEqual(valueOf(none.dialog, 'useWarehouse'), null);
  assert.equal(none.dialog.form.valid, false);
  assert.equal(none.dialog.form.get('useWarehouse').errors.required.messageKey, 'product.useWarehouseRequired');
  const blocked = await none.dialog.saveApi(false);
  assert.equal(blocked.status, false);
  assert.equal(none.service.log.some(([k]) => k === 'create'), false, 'form lỗi ⇒ không gửi Create');
});

test('hộp Đổi giá: công tắc cờ kho phát bool ⇒ EditPricing mang bool THẬT (true / false) cùng giá; chuỗi «true» KHÔNG thành bool', async () => {
  const dto = { id: 7, code: 'SP07', name: 'Bia lon', price: 100, importPrice: 50, useWarehouse: false, status: true, createdDate: '2026-11-01T08:00:00.1234567', updatedDate: null };
  const open = (patch) => {
    const service = makeService();
    reset(service);
    const dialog = new Pricing({}, { command: { id: 7 }, dto, roleKey: {} }, {});
    dialog.ngOnInit();
    dialog.form.patchValue({ id: 7, price: 100, importPrice: 50, useWarehouse: false, ...patch });
    return { dialog, service };
  };
  const on = open({ useWarehouse: true });
  assert.equal(on.dialog.form.valid, true);
  const res = await on.dialog.saveApi(true);
  assert.equal(res.status, true);
  const sent = on.service.log.find(([k]) => k === 'editPricing')[1];
  assert.strictEqual(sent.useWarehouse, true);
  assert.deepEqual([sent.id, sent.price, sent.importPrice], [7, 100, 50]);

  const dtoOn = { ...dto, useWarehouse: true };
  const service = makeService();
  reset(service);
  const off = new Pricing({}, { command: { id: 7 }, dto: dtoOn, roleKey: {} }, {});
  off.ngOnInit();
  off.form.patchValue({ id: 7, price: 100, importPrice: 50, useWarehouse: false });
  await off.saveApi(true);
  assert.strictEqual(service.log.find(([k]) => k === 'editPricing')[1].useWarehouse, false, 'tắt cờ kho gửi false (không null)');

  const text = open({ useWarehouse: 'true' });
  await text.dialog.saveApi(true);
  assert.notStrictEqual(text.service.log.find(([k]) => k === 'editPricing')?.[1].useWarehouse, 'true', 'chuỗi không được lọt thành giá trị gửi');
});

/** Mở hộp SỬA sản phẩm id 9; `dtoExtra` ghi đè trường của DTO (vd `{ services: [], hasNoService: true }` = sản phẩm đã mất hết dịch vụ), `serviceIds` = ô Dịch vụ lúc mở, `serviceOpts` = tuỳ chọn của service giả (danh mục rỗng / lượt tìm lỗi). */
function openEdit(refs, dtoExtra = {}, serviceIds = [7], serviceOpts = {}) {
  const service = makeService({ refs, ...serviceOpts });
  reset(service);
  const dto = { id: 9, code: 'SP09', name: 'Nước', unitId: 3, price: 25000, importPrice: 18000, useWarehouse: true, status: true, minimumInventory: null, maximumInventory: null, services: [{ id: 7, code: 'DV7', name: 'Nước', displayName: 'DV7 - Nước', billType: 1, status: true }], createdDate: '2026-11-01T08:00:00.1234567', updatedDate: null, ...dtoExtra };
  const dialog = new Edit({}, { command: { id: 9 }, dto, roleKey: {} }, {});
  dialog.ngOnInit();
  dialog.form.patchValue({ id: 9, code: 'SP09', name: 'Nước', unitId: 3, status: true, serviceIds });
  return { dialog, service };
}

test('ô Mã (R-02-11-29): hộp SỬA khoá khi mở và VẪN khoá sau khi đếm tham chiếu — 0 tham chiếu mở Đơn vị nhưng KHÔNG mở Mã; > 0 khoá cả hai; lệnh Sửa mang Mã, không mang Giá / Giá nhập / cờ kho', async () => {
  const zero = openEdit([]);
  assert.equal(zero.dialog.unitLock, 'none');
  assert.equal(zero.dialog.form.get('unitId').enabled, true, '0 tham chiếu ⇒ Đơn vị mở');
  assert.equal(zero.dialog.form.get('code').disabled, true, '0 tham chiếu ⇒ Mã VẪN khoá');
  const res = await zero.dialog.saveApi(true);
  assert.equal(res.status, true);
  const edit = zero.service.log.find(([k]) => k === 'edit')[1];
  assert.equal(edit.code, 'SP09', 'lệnh Sửa dựng từ getRawValue() ⇒ vẫn mang Mã');
  for (const absent of ['price', 'importPrice', 'useWarehouse']) assert.equal(absent in edit, false, `lệnh Sửa không mang ${absent} (đổi bằng Đổi giá)`);

  const used = openEdit([{ tableName: 'ServiceProduct', count: 3 }]);
  assert.equal(used.dialog.unitLock, 'locked');
  assert.equal(used.dialog.form.get('unitId').disabled, true);
  assert.equal(used.dialog.form.get('code').disabled, true);
});

test('unitNoteMode: câu khoá NGẮN ⇒ float (một dòng, không nhảy cao); hai câu LỖI dài (không tải được đơn vị · không đếm được tham chiếu) ⇒ warn (không bị cắt)', () => {
  const { dialog } = openEdit([{ tableName: 'ServiceProduct', count: 3 }]);
  assert.equal(dialog.unitNote, 'product.note.unitLocked#3');
  assert.equal(dialog.unitNoteMode, 'float');
  dialog.unitLoadFailed = true;
  assert.equal(dialog.unitNote, 'product.note.unitsFailed');
  assert.equal(dialog.unitNoteMode, 'warn', 'không tải được danh sách đơn vị ⇒ warn kể cả khi đang khoá');
  dialog.unitLoadFailed = false;
  dialog.unitLock = 'unknown';
  assert.equal(dialog.unitNote, 'product.note.unitUnknown');
  assert.equal(dialog.unitNoteMode, 'warn');
  dialog.unitLock = 'none';
  assert.equal(dialog.unitNote, '', 'mở ⇒ không ghi chú ⇒ không nhảy bố cục');
  assert.equal(dialog.unitNoteMode, 'float');
});

test('dòng nhắc cam «Chọn ít nhất một dịch vụ» (servicePending): hộp THÊM KHÔNG nhắc sẵn — ô trống chỉ hiện lỗi required của lõi; hộp SỬA chỉ nhắc khi sản phẩm vốn đã mất hết dịch vụ (R-02-11-21)', () => {
  // Hộp Thêm: danh sách dịch vụ đã nạp, ô Dịch vụ trống ⇒ KHÔNG nhắc sẵn (như các ô bắt buộc khác); lỗi required của lõi vẫn chặn Lưu.
  const { dialog: create } = openCreate();
  assert.equal(create.picker.loaded, true, 'danh sách dịch vụ đã nạp (không thì test này không chứng minh gì)');
  assert.equal(create.noServiceAvailable, false);
  assert.deepEqual(create.form.get('serviceIds').value, []);
  assert.equal(create.servicePending, false, 'hộp Thêm mở ra KHÔNG hiện dòng nhắc cam');
  assert.ok(create.form.get('serviceIds').errors?.required, 'ô trống vẫn là lỗi required của lõi (hiện đỏ sau khi chạm / bấm Lưu)');

  // Hộp Sửa sản phẩm ĐÃ mất hết dịch vụ: nhắc cho tới khi chọn lại; bỏ chọn lần nữa thì nhắc lại.
  const lost = openEdit([], { services: [], hasNoService: true }, []).dialog;
  assert.equal(lost.picker.loaded, true);
  assert.equal(lost.servicePending, true, 'sản phẩm đã mất hết dịch vụ ⇒ nhắc vì sao Lưu bị từ chối');
  lost.form.get('serviceIds').setValue([7]);
  assert.equal(lost.servicePending, false, 'chọn lại một dịch vụ ⇒ hết nhắc');
  lost.form.get('serviceIds').setValue([]);
  assert.equal(lost.servicePending, true, 'bỏ chọn hết lần nữa ⇒ nhắc lại');

  // Cờ máy chủ `hasNoService` đủ để nhận ra, kể cả khi DTO không mang danh sách services.
  const flagOnly = openEdit([], { services: undefined, hasNoService: true }, []).dialog;
  assert.equal(flagOnly.servicePending, true);

  // Chỉ danh sách `services` rỗng (máy chủ không gửi cờ `hasNoService`) cũng đủ nhận ra.
  const listOnly = openEdit([], { services: [], hasNoService: undefined }, []).dialog;
  assert.equal(listOnly.servicePending, true, 'nhận ra bằng danh sách services rỗng, không cần cờ');

  // Khách sạn CHƯA có dịch vụ nào chọn được: đã có dải hướng dẫn riêng (UI-02-11-2) ⇒ KHÔNG nhắc cam chồng lên.
  const emptyCatalog = openEdit([], { services: [], hasNoService: true }, [], { services: [] }).dialog;
  assert.equal(emptyCatalog.picker.loaded, true, 'lượt tìm đã trả (rỗng)');
  assert.equal(emptyCatalog.noServiceAvailable, true);
  assert.equal(emptyCatalog.servicePending, false, 'danh mục rỗng ⇒ dải hướng dẫn lo, không nhắc cam');

  // Lượt tìm dịch vụ báo lỗi (chưa nạp được danh mục): chưa biết có dịch vụ để chọn hay không ⇒ KHÔNG nhắc cam.
  const notLoaded = openEdit([], { services: [], hasNoService: true }, [], { searchFails: true }).dialog;
  assert.equal(notLoaded.picker.loaded, false, 'chưa có lượt tìm nào trả kết quả');
  assert.equal(notLoaded.servicePending, false, 'chưa nạp được danh mục ⇒ không nhắc cam');

  // Hộp Sửa sản phẩm CÒN dịch vụ: người dùng tự bỏ chọn hết ⇒ KHÔNG nhắc sẵn (lỗi required của lõi lo).
  const linked = openEdit([], {}, [7]).dialog;
  assert.equal(linked.servicePending, false);
  linked.form.get('serviceIds').setValue([]);
  assert.equal(linked.servicePending, false, 'sản phẩm vốn còn dịch vụ: tự bỏ chọn ⇒ không nhắc cam');
  assert.ok(linked.form.get('serviceIds').errors?.required);
});
