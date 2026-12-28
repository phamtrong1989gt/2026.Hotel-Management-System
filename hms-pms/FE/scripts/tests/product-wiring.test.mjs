// =============================================================================
// product-wiring.test.mjs — canh phần KHÔNG chạy được trong node thuần của màn Sản phẩm: (1) NỐI DÂY giữa component / mẫu HTML / service và hàm thuần (đọc mã nguồn bằng chuỗi);
//   (2) NỐI DÂY với BE (đọc ProductController.cs · lệnh · ProductReferenceCounts.cs: route, quyền, tên tham số lọc, đủ trường của lệnh ghi, tên bảng tham chiếu) — test chỉ grep chuỗi FE sẽ vẫn xanh khi lệch hợp đồng
//   (bài học lessons #3: mỗi test nối dây phải có đột biến chứng minh bắt được); (3) DEV CHỐT dễ phá khi sửa vô ý: quyền riêng EditPricing, hộp xác nhận trước khi ghi và từ chối thì DỪNG, KHÔNG nút xoá ở dòng;
//   (4) i18n vi · en CÙNG bộ khoá, đủ khoá hai hộp đếm tham chiếu theo `countConfirmI18nKeys` của lõi; (5) lessons #1: #cellTpl so khoá cột LƯỚI, module không tự viết #findTpl.
//   Giới hạn nói thẳng: kiểm CHUỖI mã nguồn, KHÔNG dựng component / hộp / gọi BE thật; hình dạng thật trên trình duyệt: CHƯA KIỂM.
//   Đột biến thử trên BẢN SAO (không sửa mã thật): đặt `PRODUCT_WIRING_DIR` (thư mục module), `PRODUCT_WIRING_ROUTES` (main.routes.ts), `PRODUCT_WIRING_BE` (thư mục App.Modules.PMS).
//   Chạy: `npm run check:unit` (thuộc chuỗi `npm run check`) hoặc `node --test scripts/tests/product-wiring.test.mjs`.
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { existsSync, readFileSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';
import { APP, ROOT, loadTs } from './_ts-loader.mjs';

const HERE = dirname(fileURLToPath(import.meta.url));
const DIR = process.env.PRODUCT_WIRING_DIR || join(APP, 'features', 'main', 'product');
const ROUTES_FILE = process.env.PRODUCT_WIRING_ROUTES || join(APP, 'features', 'main', 'main.routes.ts');
const BE_ROOT = process.env.PRODUCT_WIRING_BE || join(ROOT, '..', 'BE', 'Modules', 'App.Modules.PMS');
const CORE_UI = join(HERE, '..', '..', '..', '..', '..', '0.Core', 'src', 'Core', 'FE', 'platform', 'ui');
const readRaw = (...p) => readFileSync(join(DIR, ...p), 'utf8').replace(/\r\n/g, '\n');
// Bỏ chú thích khối, chú thích dòng `//` và `<!-- -->` để chỉ soi MÃ (chú thích được phép nhắc tên hàm / nút đã bỏ).
const code = (text) => text.replace(/<!--[\s\S]*?-->/g, '').replace(/\/\*[\s\S]*?\*\//g, '').replace(/^\s*\/\/.*$/gm, '').replace(/\s\/\/.*$/gm, '');
const read = (...p) => code(readRaw(...p));
/** Đọc tệp BE; không có ⇒ null (test BE tự skip khi repo không kèm BE). */
const readBe = (...p) => { const f = join(BE_ROOT, ...p); return existsSync(f) ? readFileSync(f, 'utf8').replace(/\r\n/g, '\n') : null; };

const list = read('product.component.ts');
const listHtml = read('product.component.html');
const edit = read('edit', 'product-edit.component.ts');
const editHtml = read('edit', 'product-edit.component.html');
const pricing = read('pricing', 'product-pricing.component.ts');
const pricingHtml = read('pricing', 'product-pricing.component.html');
const service = read('product.service.ts');
const model = read('product.model.ts');

/** Danh sách khoá lá của một đối tượng i18n lồng nhau (đường dẫn chấm), đã sắp. */
const leaves = (obj, prefix = '') => Object.entries(obj).flatMap(([k, v]) => (v !== null && typeof v === 'object' ? leaves(v, `${prefix}${k}.`) : [`${prefix}${k}`])).sort();
const leafMap = (obj, prefix = '') => Object.fromEntries(Object.entries(obj).flatMap(([k, v]) => (v !== null && typeof v === 'object' ? Object.entries(leafMap(v, `${prefix}${k}.`)) : [[`${prefix}${k}`, v]])));
const params = (s) => [...new Set([...String(s).matchAll(/\{\{\s*(\w+)\s*\}\}/g)].map((m) => m[1]))].sort();
const i18n = (lang) => JSON.parse(readFileSync(join(DIR, 'i18n', `${lang}.json`), 'utf8'));
/** Thân hàm từ `signature` tới dòng đóng `}` thụt lề `indent` đầu tiên. */
const bodyOf = (text, signature, indent) => new RegExp(`${signature}[\\s\\S]*?\\n${indent}\\}`).exec(text)?.[0] ?? '';
/** Các câu lệnh `col('khoá', …)` của khối `columnConfigs` → { khoá: thân }. */
function columnsOf(text) {
  const block = /override columnConfigs: TableColumnConfig\[\] = \[[\s\S]*?\n  \];/.exec(text)?.[0] ?? '';
  const marks = [...block.matchAll(/\bcol\('(\w+)'/g)];
  return Object.fromEntries(marks.map((m, i) => [m[1], block.slice(m.index, i + 1 < marks.length ? marks[i + 1].index : block.length)]));
}
/** Tên thuộc tính public của một lệnh C# (camelCase hoá chữ đầu). */
const csProps = (text) => [...text.matchAll(/^\s*public\s+(?!class)[\w<>?, ]+\s+(\w+)\s*(?:\{|\n\s*\{)/gm)].map((m) => m[1][0].toLowerCase() + m[1].slice(1)).sort();
/** Khoá của một thân gửi đi trong hàm dựng thân (đọc từ mã util). */
function payloadKeys(fn) {
  const body = bodyOf(read('product-payload.util.ts'), `export function ${fn}\\(`, '');
  const obj = /return \{([\s\S]*?)\};/.exec(body)?.[1] ?? /return \{([\s\S]*?)\}/.exec(body)?.[1] ?? '';
  return obj.split(/,(?![^(]*\))/).map((s) => /^\s*(\w+)\s*(?::|$)/.exec(s)?.[1]).filter(Boolean).sort();
}

let countConfirm;
let cleanup;
before(async () => {
  const c = await loadTs(join(CORE_UI, 'dialogs', 'count-confirm', 'count-confirm.ts'));
  countConfirm = c.mod;
  cleanup = c.cleanup;
});
after(() => cleanup?.());

test('Cột lưới đúng screens.yaml: bảy cột hiện mặc định theo thứ tự, cột ẩn đúng, chỉ cột BE cho sắp mới sắp được', () => {
  const cols = columnsOf(list);
  const keys = Object.keys(cols);
  assert.deepEqual(keys, ['code', 'name', 'status', 'serviceNames', 'unitId', 'price', 'useWarehouse', 'importPrice', 'minimumInventory', 'maximumInventory', 'createdDate', 'updatedDate']);
  assert.deepEqual(keys.filter((k) => /hidden: true/.test(cols[k])), ['serviceNames', 'useWarehouse', 'importPrice', 'minimumInventory', 'maximumInventory', 'createdDate', 'updatedDate']);
  const be = readBe('Application', 'ProductService.cs');
  if (be === null) return;
  const sortable = [...(/_sortableFields[\s\S]*?\{([\s\S]*?)\}/.exec(be)?.[1] ?? '').matchAll(/"(\w+)"/g)].map((m) => m[1].toLowerCase());
  assert.ok(sortable.length > 5, 'đọc được danh sách cột BE cho sắp');
  for (const key of keys) {
    if (sortable.includes(key.toLowerCase())) assert.doesNotMatch(cols[key], /sortable: false/, `${key} BE cho sắp`);
    else assert.match(cols[key], /sortable: false/, `${key} BE KHÔNG cho sắp`);
  }
});

test('Lọc tiêu đề cột: Mã / Tên chữ, Đơn vị chọn nhiều gửi `unitIds` = tên thuộc tính BE (ô lọc tự dựng — danh mục theo khách sạn, A-97), Trạng thái bool', () => {
  const cols = columnsOf(list);
  assert.match(cols.code, /find: findText\(\)/);
  assert.match(cols.name, /find: findText\(\)/);
  assert.match(cols.unitId, /field: 'unitName'[\s\S]*cell: cellText\(\), find: \{ \.\.\.findNumber\(\), param: PRODUCT_UNIT_FILTER_PARAM \}/);
  assert.match(cols.status, /cell: cellBoolPillPreset\('inUse', 'success', 'muted'\), find: findBool\(\)/, 'pill «Sử dụng / Ngừng sử dụng» của lõi (dev 2026-12-24)');
  assert.match(model, /export const PRODUCT_UNIT_FILTER_PARAM = 'unitIds';/);
  assert.match(list, /initStatusChips\(\{ param: 'status', boolParam: true, multi: false \}, \(\) => this\.flagOptions\(\), \(p\) => this\.service\.count\(p\)\)/);
  assert.deepEqual([...listHtml.matchAll(/col\.key === '(\w+)'/g)].map((m) => m[1]), ['unitId_find'], 'lessons #1: ô lọc tự dựng so khoá hàng lọc `<cột>_find`');
  const cmd = readBe('Application', 'Command', 'ProductSearchPagedCommand.cs');
  if (cmd !== null) { assert.match(cmd, /List<int> UnitIds/); assert.match(cmd, /bool\? Status/); }
});

test('#cellTpl vẽ pill «Chưa gắn dịch vụ» từ hasNoService và hai ngưỡng tồn theo khoá cột LƯỚI (không hậu tố `_find`); mọi cột khác giữ <g-cell> mặc định', () => {
  assert.match(listHtml, /\[content\]="cellTpl"/);
  assert.match(listHtml, /@switch \(col\.key\)/);
  const cases = [...listHtml.matchAll(/@case \('(\w+)'\)/g)].map((m) => m[1]);
  assert.deepEqual(cases, ['serviceNames', 'minimumInventory', 'maximumInventory']);
  for (const key of cases) assert.ok(columnsOf(list)[key], `case ${key} phải là khoá cột thật`);
  assert.match(listHtml, /@if \(element\.hasNoService\)[\s\S]*?g-status g-status--warn[\s\S]*?product\.noService/);
  assert.match(listHtml, /@default \{\s*<g-cell /);
  // Lõi chỉ thêm hậu tố cho hàng LỌC — nếu lõi đổi cách dựng khoá thì test này báo để soát lại.
  const core = readFileSync(join(CORE_UI, 'base', 'base-main-module.component.ts'), 'utf8');
  assert.match(core, /_find/);
});

test('Route `product` trỏ đúng component; «Danh mục kho» đi tới route `warehouse` CÓ THẬT, nút fail-closed theo Warehouse/Index', () => {
  const routes = readFileSync(ROUTES_FILE, 'utf8');
  assert.match(routes, /path: 'product',[^\n]*\n\s*loadComponent: \(\) => import\('\.\/product\/product\.component'\)\.then\(c => c\.ProductComponent\)/);
  assert.match(routes, /path: 'warehouse',/);
  assert.match(list, /pageBtn\('warehouse'[\s\S]*?role: roleKeyOf\(this\.roleContext, 'Warehouse', 'Index'\) \?\? '__no-role-Index__'/);
  assert.match(list, /router\.navigate\(\['\/manage', this\.roleContext\.currentRoleCodePath, 'warehouse'\]\)/);
});

test('Quyền của màn khớp [AuthorizePermission] của ProductController; EditPricing là quyền RIÊNG ở nút dòng và ở footer hộp đổi giá (R-02-11-28)', () => {
  assert.match(list, /for \(const a of \['Index', 'Edit', 'Delete', 'Export', 'EditPricing'\]\) this\.roleKey\[a\] \?\?= `__no-role-\$\{a\}__`/);
  assert.match(list, /rowBtn\('payments', \(el: ProductDTO\) => this\.openPricingDialogLocal\(el\), \{[\s\S]*?role: this\.roleKey\.EditPricing/);
  assert.match(pricingHtml, /\[roleEdit\]="data\.roleKey\.EditPricing"/);
  assert.match(editHtml, /\[roleEdit\]="data\.roleKey\.Edit"/);
  assert.match(editHtml, /\[roleDelete\]="data\.roleKey\.Delete"/);
  const ctl = readBe('Controllers', 'ProductController.cs');
  if (ctl === null) return;
  const perms = [...new Set([...ctl.matchAll(/\[AuthorizePermission\("(\w+)"\)\]/g)].map((m) => m[1]))].sort();
  assert.deepEqual(perms, ['Delete', 'Edit', 'EditPricing', 'Export', 'Index']);
  assert.match(ctl, /\[AuthorizePermission\("EditPricing"\)\]\s*\[HttpPut\("EditPricing"\)\]/);
});

test('Mỗi endpoint service gọi đúng route + phương thức của ProductController', () => {
  const calls = [['get', 'Count'], ['get', 'CountReferences'], ['post', 'CountReferencesBatch'], ['put', 'EditPricing'], ['get', 'SearchServices'], ['get', 'SearchUnits']];
  for (const [verb, route] of calls) assert.match(service, new RegExp(`http\\.${verb}<[^(]*\\([\`]?[^;]*/${route}`), `service ${verb} ${route}`);
  assert.match(service, /batchAction\('\/BatchActivate'/);
  assert.match(service, /batchAction\('\/BatchDeactivate'/);
  assert.match(service, /serverAPI \+ '\/api\/main\/Product'/);
  assert.doesNotMatch(service, /hotelId/i, 'A-83: không gửi HotelId');
  const ctl = readBe('Controllers', 'ProductController.cs');
  if (ctl === null) return;
  const attr = { get: 'HttpGet', post: 'HttpPost', put: 'HttpPut' };
  for (const [verb, route] of calls) assert.match(ctl, new RegExp(`\\[${attr[verb]}\\("${route}(/\\{id\\})?"\\)\\]`), `controller ${verb} ${route}`);
  for (const route of ['BatchActivate', 'BatchDeactivate', 'BatchDelete', 'Import', 'Export']) assert.match(ctl, new RegExp(`\\[HttpPost\\("${route}"\\)\\]`));
});

test('Thân gửi đi mang ĐÚNG và ĐỦ thuộc tính của lệnh BE (bài học #13: thiếu `status` / `serviceIds` là lỗi âm thầm)', () => {
  const pairs = [['buildCreatePayload', 'CreateProductCommand'], ['buildEditPayload', 'EditProductCommand'], ['buildPricingPayload', 'EditProductPricingCommand']];
  for (const [fn, name] of pairs) {
    const cmd = readBe('Application', 'Command', `${name}.cs`);
    if (cmd === null) return;
    // A-142: `expectedUpdatedDate` KHÔNG do hàm dựng thân gắn — hộp gắn LÚC GỬI bằng withEditStamp(payload, data.dto) (mốc đọc lúc gửi, xem test A-142 bên dưới).
    const be = csProps(cmd).filter((p) => p !== 'expectedUpdatedDate');
    if (fn !== 'buildCreatePayload') assert.ok(csProps(cmd).includes('expectedUpdatedDate'), `${name} thiếu ExpectedUpdatedDate (A-142)`);
    assert.ok(be.length >= 4, `đọc được thuộc tính của ${name}`);
    assert.deepEqual(payloadKeys(fn), be, `${fn} ↔ ${name}`);
  }
});

test('Nút dòng KHÔNG xoá; menu hàng loạt: Xuất · Đặt Sử dụng · Đặt Ngừng sử dụng · Xoá (CUỐI); ngừng sử dụng đếm trước rồi xác nhận', () => {
  assert.doesNotMatch(list, /deleteRow/);
  const bulk = bodyOf(list, 'get bulkActions\\(\\)', '  ');
  const order = ['exportSelectedBulk', "bulkBtn('toggle_on'", "bulkBtn('toggle_off'", 'deleteBulk('].map((s) => bulk.indexOf(s));
  assert.ok(order.every((n) => n >= 0), 'đủ bốn mục');
  assert.deepEqual([...order].sort((a, b) => a - b), order, 'mục phá huỷ đặt cuối');
  const deactivate = bodyOf(list, 'async bulkDeactivate\\(\\)', '  ');
  assert.match(list, /private readonly deactivate = createGuardedBulkConfirm\(\);/);
  assert.match(deactivate, /countApi: \(rows\) => this\.service\.countReferencesBatch\(rows\)\.pipe\(takeWhile\(\(\) => turn === this\.hotelTurn\)\),\s*i18nPrefix: 'product\.confirm\.deactivateBulk',\s*lineParams: \(row\) => \(\{ code: row\.code, name: row\.name, n: row\.count, open: openNote\([^\n]+'product\.confirm\.openNote', row\) \}\),\s*proceed: \(track\) => \{\s*if \(turn !== this\.hotelTurn\) return;\s*this\.runBulk\(label, ids, \(rows\) => this\.sameTurn\(turn, \(\) => track\(this\.service\.batchDeactivate\(rows\)\)\)\)/);
  assert.equal([...deactivate.matchAll(/batchDeactivate/g)].length, 1, 'chỉ ghi qua proceed của helper');
  const pageActions = bodyOf(list, 'get pageActions\\(\\)', '  ');
  for (const s of ['addBtn(', 'exportBtn(', 'importBtn(', 'historyPageAction']) assert.ok(pageActions.includes(s), s);
});

test('Hộp Sửa: Giá / Giá nhập / cờ kho khoá khi sửa, cờ kho KHÔNG điền sẵn; Lưu bấm được khi form lỗi (jumpToInvalid) để thấy lỗi', () => {
  for (const name of ['price', 'importPrice', 'useWarehouse']) assert.match(edit, new RegExp(`${name}: \\[\\{ value: null, disabled: editing \\}, \\[Validators\\.required`), name);
  assert.match(edit, /unitId: \[\{ value: null, disabled: editing \}, \[Validators\.required\]\]/);
  assert.match(edit, /status: \[true\]/);
  assert.match(edit, /serviceIds: \[\[\], \[Validators\.required, this\.serviceAvailableValidator\]\]/);
  assert.match(edit, /maximumInventory: \[null, \[inventoryValidator\('maximumInventory'\), maxNotBelowMinValidator\]\]/);
  // Dev 2026-12-09 (đợt «dễ nhập»): cờ kho = nút chọn tròn Có / Không (không nhóm nút liền khối), KHÔNG chọn sẵn; câu nhắc bắt buộc do `requiredWithMessage`; MỘT dòng giải thích cố định dưới ô.
  // Ghi chú cố định = `[note]` của chính ct-field (lõi tự ẩn khi nhóm radio đang hiện lỗi) — KHÔNG còn khối `div.g-field` + `<p class="g-field__note">` làm tay (dev 2026-12-09, review độc lập).
  assert.match(editHtml, /<ct-field type="radio" class="g-col-full" \[options\]="controlOptions\.useWarehouse" \[dataSource\]="yesNoOptions" \[note\]="'product\.note\.useWarehouse'" \/>/);
  assert.doesNotMatch(editHtml, /g-field__note/, 'không còn ghi chú làm tay');
  assert.doesNotMatch(editHtml, /<div class="g-field[^"]*">\s*<ct-field type="radio"/, 'không bọc radio bằng div.g-field tay');
  assert.match(edit, /useWarehouse: \[\{ value: null, disabled: editing \}, \[Validators\.required, requiredWithMessage\('product\.useWarehouseRequired'\)\]\]/);
  assert.doesNotMatch(edit, /useWarehousePending/);
  assert.doesNotMatch(editHtml, /ct-field type="choice"/);
  assert.match(editHtml, /<g-dialog-footer [^>]*\[saveApi\]="saveApi" \[jumpToInvalid\]="true"/);   // Lưu không khoá theo lỗi (chuẩn lõi, như Dịch vụ): bấm Lưu ⇒ hiện lỗi + nhảy tới ô lỗi đầu
  assert.match(editHtml, /@if \(!isCreate\) \{[\s\S]*?product\.note\.pricingReadonly/);
  assert.match(editHtml, /type="multi-select" \[options\]="controlOptions\.serviceIds" \[dataSource\]="serviceOptions" valueField="id" nameField="displayName"/);
});

test('Bố cục «dễ nhập» (dev 2026-12-09): ô hay gõ đứng đầu đúng thứ tự Tab, ô ít dùng ở «Tuỳ chọn khác»; Mã khoá khi Sửa; «Lưu và thêm mới» nhớ Đơn vị + Dịch vụ', () => {
  const at = (needle) => { const i = editHtml.indexOf(needle); assert.ok(i >= 0, needle); return i; };
  const order = ['controlOptions.code', 'controlOptions.name', 'controlOptions.unitId', 'controlOptions.price', 'controlOptions.importPrice', 'controlOptions.useWarehouse', 'controlOptions.serviceKey', 'controlOptions.serviceIds', 'controlOptions.minimumInventory', 'controlOptions.maximumInventory', 'controlOptions.status'].map(at);
  assert.deepEqual([...order].sort((a, b) => a - b), order, 'thứ tự Tab = thứ tự gõ');
  const sections = [...editHtml.matchAll(/'product\.(section\w+)' \| translate/g)].map((m) => m[1]);
  assert.deepEqual(sections, ['sectionMain', 'sectionServices', 'sectionOther']);
  assert.ok(at('sectionOther') < at('controlOptions.minimumInventory') && at('controlOptions.status') > at('sectionOther'), 'Tồn tối thiểu / tối đa và Trạng thái nằm dưới «Tuỳ chọn khác»');
  assert.ok(at('controlOptions.price') < at('sectionServices') && at('controlOptions.useWarehouse') < at('sectionServices'), 'Giá · Giá nhập · cờ kho thuộc nhóm Thông tin chính');
  assert.match(editHtml, /<ct-textbox \[options\]="controlOptions\.code" \[prefixIcon\]="isCreate \? 'tag' : 'lock'" \/>/);
  assert.match(edit, /if \(!this\.isCreate\) this\.form\.get\('code'\)\?\.disable\(\{ emitEvent: false \}\);/);
  // Ghi chú ô Đơn vị: câu KHOÁ ngắn chạy `float` (một dòng, không đẩy cao hàng — hộp Sửa không đổi chiều cao sau khi mở); hai câu LỖI dài chạy `warn` (không bị cắt) — chọn theo `unitNoteMode`
  // (HÀNH VI của getter: product-add-next.test.mjs).
  assert.match(editHtml, /controlOptions\.unitId" \[dataSource\]="unitOptions" \[note\]="unitNote" \[noteMode\]="unitNoteMode"/);
  assert.doesNotMatch(editHtml, /noteMode="float"/, 'không còn ép float cho cả hai câu lỗi dài');
  assert.match(bodyOf(edit, 'get unitNoteMode\\(\\)', '  '), /return this\.unitLoadFailed \|\| this\.unitLock === 'unknown' \? 'warn' : 'float';/);
  // «Lưu và thêm mới»: nhớ ĐÚNG hai thứ (Đơn vị · Dịch vụ liên kết) ở lần Lưu hợp lệ; Mã · Tên · Giá · Giá nhập · cờ kho để trống (cờ kho bắt buộc chọn, KHÔNG điền sẵn).
  assert.match(bodyOf(edit, 'override saveApi = \\(', '  '), /if \(!this\.form\?\.valid\) return this\.errorResult\([^\n]*\n\s*this\.keptForNext = \{ unitId: numOrNull\(this\.form\.get\('unitId'\)\?\.value\), serviceIds: serviceIdsOf\(this\.form\.get\('serviceIds'\)\?\.value\) \};/);
  const next = bodyOf(edit, 'afterResetForNext\\(\\): void \\{', '  ');
  assert.match(next, /this\.isCreate && unitId !== null && unitInOptions\(this\.units, unitId\)\) this\.setQuietly\('unitId', unitId\)/);
  assert.match(next, /this\.isCreate && serviceIds\.length > 0\) this\.setQuietly\('serviceIds', serviceIds\)/);
  for (const forbidden of ['code', 'name', 'price', 'importPrice', 'useWarehouse']) assert.doesNotMatch(next, new RegExp(`setQuietly\\('${forbidden}'`), `${forbidden} KHÔNG được nhớ`);
  assert.match(bodyOf(edit, 'private setQuietly\\(', '  '), /setValue\(value, \{ emitEvent: false \}\)/);
  // Hộp «Đổi giá, giá nhập và cờ kho»: cờ kho là công tắc (đã điền sẵn giá trị đang lưu), không còn ô chọn.
  assert.match(pricingHtml, /<div class="ct-toggle-field"><ct-field type="toggle" \[options\]="controlOptions\.useWarehouse" \/><\/div>/);
  assert.doesNotMatch(pricing, /yesNoOptions/);
  for (const lang of ['vi', 'en']) {
    const p = i18n(lang).product;
    assert.ok(p.sectionOther, `${lang}: sectionOther`);
    assert.equal(p.sectionPricing, undefined, `${lang}: sectionPricing đã bỏ`);
    assert.equal(p.yesNoPlaceholder, undefined, `${lang}: yesNoPlaceholder đã bỏ`);
  }
});

test('Ô «Dịch vụ liên kết» tìm PHÍA MÁY CHỦ: ô tìm gọi SearchServices theo từ khoá, lựa chọn gộp mục đang chọn + liên kết đã lưu, trần khớp BE', () => {
  assert.match(edit, /serviceKey: \[''\],/);
  assert.match(edit, /this\.form\.get\('serviceKey'\)\?\.valueChanges\.pipe\(map\(\(v\) => trimmed\(v\)\), debounceTime\(PRODUCT_SERVICE_SEARCH_DEBOUNCE_MS\), distinctUntilChanged\(\), takeUntilDestroyed\(this\.destroyRef\)\)\s*\.subscribe\(\(key\) => this\.picker\.search\(key\)\);/);
  assert.match(edit, /this\.picker\.search\(''\);/);
  assert.match(edit, /\(key, done\) => this\.service\.searchServices\(key\)\.pipe\(/);
  assert.match(edit, /this\.serviceOptions = this\.picker\.options\(serviceIdsOf\(this\.form\.get\('serviceIds'\)\?\.value\), this\.data\?\.dto\?\.services,/);
  assert.match(edit, /get noServiceAvailable\(\): boolean \{\s*return this\.picker\.catalogEmpty;/);
  assert.doesNotMatch(edit, /serviceIds'\)\?\.(setValue|patchValue|reset)\(/, 'đổi danh sách KHÔNG được tự đổi mục đang chọn');
  // UL6 (lõi 2026-11-30): ô TÌM của danh sách con trong hộp cỡ sm (form vẫn md).
  assert.match(editHtml, /<ct-field type="text" size="sm" \[options\]="controlOptions\.serviceKey"/);
  // UL22: «Lưu và thêm mới» làm trống Dịch vụ liên kết ⇒ móc dựng lại lựa chọn theo form mới (không còn gộp mục của lượt trước).
  assert.match(bodyOf(edit, 'afterResetForNext\\(\\): void \\{', '  '), /this\.refreshServiceOptions\(\);/);
  assert.doesNotMatch(editHtml, /hideSaveNew/);
  assert.match(editHtml, /\(click\)="picker\.retry\(\)"/);
  assert.match(service, /searchServices\(key = ''\)[\s\S]*?\/SearchServices`, this\.appCommon\.getHeaders\(\{ key \}\)/);
  const cmd = readBe('Application', 'Command', 'ProductServiceLookupCommand.cs');
  const be = readBe('Application', 'ProductService.cs');
  if (cmd === null || be === null) return;
  assert.match(cmd, /public string\? Key \{ get; set; \}/);
  const cap = /const int MaxLookupItems = (\d+);/.exec(be)?.[1];
  assert.equal(/PRODUCT_SERVICE_LOOKUP_LIMIT = (\d+);/.exec(model)?.[1], cap);
  for (const lang of ['vi', 'en']) assert.ok(i18n(lang).product.note.servicesTruncated.includes(cap), `${lang}: câu nhắc nêu đúng trần`);
});

test('Chữ người dùng KHÔNG mang mã nội bộ «MOD-…»; câu nhắc tồn đầu kỳ và ghi chú ô cờ kho đúng chữ F-02-11; câu trần ngưỡng tồn khớp BE', () => {
  const vi = i18n('vi').product;
  for (const lang of ['vi', 'en']) for (const [k, v] of Object.entries(leafMap(i18n(lang)))) assert.doesNotMatch(String(v), /MOD-\d/, `${lang} ${k}`);
  const feature = join(ROOT, '..', '_contracts', '_architecture', 'features', 'F-02-11-san-pham-va-lien-ket-voi-dich-vu.md');
  if (existsSync(feature)) {
    const text = readFileSync(feature, 'utf8');
    assert.ok(text.includes(`"${vi.confirm.openingStock.message.replace(/\.$/, '')}"`), 'câu nhắc tồn đầu kỳ');
    assert.ok(text.includes(`"${vi.note.useWarehouse}"`), 'ghi chú ô Theo dõi tồn kho');
  }
  const rules = readBe('Application', 'ProductRules.cs');
  if (rules !== null) assert.match(rules, /\$"\{label\} không được vượt quá \{MaxInventory/);
  assert.equal(vi.minimumInventoryMax, 'Tồn tối thiểu không được vượt quá 99.999.999,99');
  assert.equal(vi.maximumInventoryMax, 'Tồn tối đa không được vượt quá 99.999.999,99');
});

test('Khoá đơn vị theo tham chiếu: đếm khi Sửa, > 0 hoặc không đếm được thì GIỮ khoá; máy chủ từ chối đơn vị thì chép lại giá trị gốc', () => {
  assert.match(edit, /if \(!this\.isCreate\) this\.loadReferenceLock\(\);/);
  const lock = bodyOf(edit, 'private loadReferenceLock\\(', '  ');
  assert.match(lock, /if \(!read\.ok\) \{ this\.setUnitLock\('unknown'\); return; \}/);
  assert.match(lock, /this\.setUnitLock\(read\.total > 0 \? 'locked' : 'none'\)/);
  assert.match(lock, /if \(restoreOnLock && read\.total > 0\) this\.form\.get\('unitId'\)\?\.setValue\(this\.data\?\.dto\?\.unitId/);
  assert.match(lock, /error: \(\) => this\.setUnitLock\('unknown'\)/);
  assert.match(edit, /if \(isUnitRejection\(mutation\)\) \{\s*this\.loadReferenceLock\(true\);/);
});

test('Lưu hộp Sửa: bật → tắt thì đếm + xác nhận TRƯỚC khi ghi; từ chối / không đếm được ⇒ không gọi Edit', () => {
  const save = bodyOf(edit, 'private async saveProduct\\(', '  ');
  const gate = save.indexOf('refConfirm.inDialog');
  const write = save.indexOf('this.service.edit(');
  assert.ok(gate >= 0 && write > gate, 'đếm trước khi ghi');
  assert.match(save, /if \(isDeactivating\(this\.data\?\.dto\?\.status, payload\.status\)\)/);
  assert.match(save, /if \(gate\.outcome === 'failed'\) return this\.errorResult\(gate\.message\);\s*if \(gate\.outcome === 'cancelled'\) return null;/);
  assert.match(edit, /refConfirm\.deleteGate\(\{ countApi: \(\) => this\.service\.countReferences\(id\)\.pipe\(tap\(\(res\) => \{ counted = res; \}\)\), blockedKey: 'product\.deleteBlocked' \}\)/);
  assert.match(edit, /translate\.instant\('product\.deleteBlockedBy', \{ list \}\)/, 'câu chặn nêu LOẠI (dev 2026-12-24)');
  assert.match(editHtml, /\[beforeDelete\]="checkDelete"/);
});

test('Đổi giá: xác nhận «cũ → mới» TRƯỚC khi ghi, Huỷ ⇒ dừng; nhắc tồn đầu kỳ chỉ khi ghi thành công và cờ Không → Có', () => {
  const save = bodyOf(pricing, 'private async savePricing\\(', '  ');
  const confirm = save.indexOf('this.confirmPricing(');
  const write = save.indexOf('this.service.editPricing(');
  assert.ok(confirm >= 0 && write > confirm, 'xác nhận trước khi ghi');
  assert.match(save, /if \(!\(await this\.confirmPricing\(dto\.name, lines\)\)\) return null;/);
  assert.match(save, /if \(changes\.length === 0\) return this\.errorResult/);
  assert.match(save, /if \(this\.responseAdapter\.mutation\(res\)\.ok && needsOpeningStockNotice\(this\.responseAdapter\.payload<unknown>\(res\)\)\) this\.openOpeningStockNotice\(\);/);
  assert.match(pricing, /return result === true;/);
  assert.match(pricing, /hideCancel: true/);
  assert.match(pricing, /validators: \[this\.unchangedValidator\]/);
  assert.match(pricing, /return pricingChanges\(dto, buildPricingPayload\(raw, dto\.id\)\)\.length === 0 \? \{ unchanged: true \} : null;/);
});

test('i18n: vi và en cùng bộ khoá + cùng tham số; đủ khoá hai hộp đếm của lõi và nhãn bốn bảng tham chiếu khớp BE; mọi khoá `product.*` trong mã đều có', () => {
  const vi = i18n('vi');
  const en = i18n('en');
  assert.deepEqual(leaves(vi), leaves(en));
  const viMap = leafMap(vi);
  const enMap = leafMap(en);
  for (const k of Object.keys(viMap)) assert.deepEqual(params(viMap[k]), params(enMap[k]), `tham số của ${k}`);
  for (const prefix of ['product.confirm.deactivate', 'product.confirm.deactivateBulk']) {
    for (const key of countConfirm.countConfirmI18nKeys(prefix)) assert.ok(viMap[key], `thiếu ${key}`);
  }
  const counts = readBe('Application', 'ProductReferenceCounts.cs');
  if (counts !== null) {
    const tables = [...counts.matchAll(/const string Table\w+ = "(\w+)";/g)].map((m) => m[1]).sort();
    assert.equal(tables.length, 4);
    assert.deepEqual(Object.keys(vi.product.refTable).sort(), tables);
  }
  const used = new Set();
  for (const text of [list, listHtml, edit, editHtml, pricing, pricingHtml]) {
    for (const m of text.matchAll(/'(product\.[\w.-]+)'|(?:title|actionLabel|description|errorTitle|errorDescription|groupLabelKey|ariaKey)="(product\.[\w.-]+)"/g)) used.add(m[1] ?? m[2]);
  }
  assert.ok(used.size > 25, 'đọc được các khoá dùng trong mã');
  for (const key of used) {
    if (key.endsWith('.')) continue;
    const found = Object.keys(viMap).some((k) => k === key || k.startsWith(`${key}.`));
    assert.ok(found, `khoá ${key} chưa khai ở i18n`);
  }
  for (const col of Object.keys(columnsOf(list))) assert.ok(viMap[`product.${col}`], `nhãn cột ${col}`);
});


test('R-02-11-8: ô ngưỡng tồn khai đúng 2 chữ số lẻ ⇒ chế độ từ chối của ô tiền lõi từ chối «80,000» (khai 4 lẻ thì lặng lẽ thành 80); không ô nào của hai hộp khai từ 3 chữ số lẻ', async () => {
  const declared = (field) => Number(new RegExp('controlOptions\\.' + field + '" \\[maxDecimals\\]="(\\d+)"').exec(editHtml)?.[1]);
  const { mod: money, cleanup: done } = await loadTs(join(CORE_UI, '..', 'core', 'utils', 'money.util.ts'));
  try {
    for (const field of ['minimumInventory', 'maximumInventory']) {
      const options = { maxDecimals: declared(field), rejectExcessDecimals: true };
      const parsed = money.parseMoneyInput('80,000', options);
      assert.deepEqual([parsed.ok, parsed.reason], [false, 'precision'], field + ' khai ' + options.maxDecimals + ' chữ số lẻ');
      assert.equal(options.maxDecimals, 2, field);
      assert.equal(money.parseMoneyInput('1,25', options).value, 1.25);
      assert.equal(money.parseMoneyInput('80.000', options).value, 80000, 'dấu chấm nghìn đọc đúng');
    }
    const all = [...(editHtml + pricingHtml).matchAll(/\[maxDecimals\]="(\d+)"/g)].map((m) => Number(m[1]));
    assert.equal(all.length, 6);
    assert.ok(all.every((n) => n <= 2), all.join(','));
  } finally { done(); }
});

test('A-142 (review danh mục đợt 2, 2026-12-03): lưới đổi khách sạn ⇒ tăng hotelTurn, bỏ dòng + lựa chọn; mọi lệnh ghi hàng loạt đi qua sameTurn (báo product.hotelChanged rồi EMPTY); hộp xác nhận lô của lớp nền cũng qua sameTurn', () => {
  const ctx = bodyOf(list, 'protected override onContextChanged\\(change: ContextChange\\): void \\{', '  ');
  assert.match(ctx, /if \(department !== this\.loadedDepartment\) \{\s*this\.loadedDepartment = department;\s*this\.hotelTurn\+\+;\s*this\.listData = \[\];\s*this\.selection\.clear\(\);/);
  assert.match(list, /private sameTurn<R>\(turn: number, call: \(\) => Observable<R>\): Observable<R> \{\s*if \(turn === this\.hotelTurn\) return call\(\);\s*this\.gSnack\.warn\(\{ title: this\.translate\.instant\('product\.hotelChanged'\) \}\);\s*return EMPTY;/);
  assert.match(list, /protected override confirmBulk\([\s\S]*?\): void \{\s*const turn = this\.hotelTurn;\s*super\.confirmBulk\(label, dialogData, \(ids, note\) => this\.sameTurn\(turn, \(\) => apiCall\(ids, note\)\)\);/);
  assert.match(list, /this\.sameTurn\(turn, \(\) => this\.service\.batchActivate\(rows\)\)/);
  const writes = list.split('\n').filter((line) => /this\.service\.batch\w+\(/.test(line));
  assert.ok(writes.length >= 2, 'không thấy lệnh ghi hàng loạt');
  for (const line of writes) assert.match(line, /this\.sameTurn\(turn, \(\) => /, `lệnh ghi hàng loạt không qua sameTurn: ${line.trim()}`);
});

test('A-142: hộp Sửa + hộp Đổi giá — hotelChanged chặn Lưu / Xoá (sameHotel), lệnh ghi mang mốc withEditStamp, ERR-STATE (isStaleReply) ⇒ nạp lại bản ghi, không đóng hộp', () => {
  for (const [name, text] of [['edit', edit], ['pricing', pricing]]) {
    assert.match(text, /import \{ isStaleReply, sameHotel, withEditStamp \} from '\.\.\/\.\.\/\.\.\/shared\/catalog-edit-stamp\.util';/, name);
    assert.match(text, /if \(change\.kind === 'account' && !sameHotel\(this\.openedDepartment, this\.roleContext\.currentDepartment\)\) this\.hotelChanged = true;/, name);
    assert.match(text, /override saveApi = \([^)]*\): any => \{\s*if \(this\.hotelChanged\) return this\.hotelChangedResult\(\);/, name);
    assert.match(text, /this\.translate\.instant\('product\.hotelChanged'\)/, name);
    assert.match(text, /private async reloadAfterStale\(res: unknown\): Promise<null> \{[\s\S]*?await this\.reloadDetailAfterCreate\(\);/, name);
  }
  assert.match(edit, /withEditStamp\(payload, this\.data\?\.dto\)/, 'lệnh Sửa mang mốc');
  assert.match(edit, /override deleteApi = \(done: \(res: any\) => void\): void => \{\s*if \(this\.hotelChanged\)/);
  assert.match(edit, /checkDelete = async \(\): Promise<DeleteGateResult> => \{[\s\S]*?if \(this\.hotelChanged\) return \{ ok: false/);
  assert.match(pricing, /withEditStamp\(payload, (this\.data\?\.)?dto\)/, 'lệnh Đổi giá (tiền) mang mốc');
});
