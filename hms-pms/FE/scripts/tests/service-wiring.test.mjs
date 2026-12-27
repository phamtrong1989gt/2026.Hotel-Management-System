// =============================================================================
// service-wiring.test.mjs — canh phần KHÔNG chạy được trong node thuần của màn Dịch vụ: (1) NỐI DÂY giữa component / mẫu HTML / service và hàm thuần (đọc mã nguồn bằng chuỗi — component cần Angular nên không dựng được ở đây);
//   (2) NỐI DÂY với BE (đọc ServiceController.cs / ServiceSearchPagedCommand.cs / ServiceBatchRateRequest.cs: tên tham số lọc, route, quyền) — «test mù» chỉ grep chuỗi FE sẽ vẫn xanh khi FE gửi sai tên tham số mà BE bỏ qua LẶNG LẼ
//   (bài học lessons #3: mỗi test nối dây phải có đột biến chứng minh bắt được); (3) quyết định của dev đã chốt mà một lần sửa vô ý dễ phá: loại dịch vụ khoá khi sửa, Sửa KHÔNG mang giá / thuế / phí, «Vào tiền mặt» KHÔNG chọn sẵn,
//   hộp xác nhận hiện LẦN LƯỢT và từ chối thì DỪNG, đổi thuế / phí hàng loạt có hộp nhập + hộp xác nhận + cờ bận, KHÔNG nút xoá ở dòng; (4) i18n: vi · en CÙNG bộ khoá lá và CÙNG bộ tham số, mọi khoá `service.*` mà mã dùng đều có thật,
//   hai hộp đếm tham chiếu đủ khoá theo `countConfirmI18nKeys` của lõi; (5) lessons #1: hàng lọc của lõi dựng khoá `<cột>_find` — mẫu HTML KHÔNG so `col.key ===`.
//   Giới hạn nói thẳng: kiểm CHUỖI mã nguồn, KHÔNG dựng component / hộp / gọi BE thật; hình dạng thật trên trình duyệt: CHƯA KIỂM.
//   Đột biến thử trên BẢN SAO (không sửa mã thật): đặt `SERVICE_WIRING_DIR` (thư mục module), `SERVICE_WIRING_ROUTES` (main.routes.ts), `SERVICE_WIRING_BE` (thư mục Controllers + Application/Command của BE) trỏ tới bản sao đã bị phá.
//   Chạy: `npm run check:unit` (thuộc chuỗi `npm run check`) hoặc `node --test scripts/tests/service-wiring.test.mjs`.
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { existsSync, readFileSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';
import { APP, ROOT, loadTs } from './_ts-loader.mjs';

const HERE = dirname(fileURLToPath(import.meta.url));
const DIR = process.env.SERVICE_WIRING_DIR || join(APP, 'features', 'main', 'service');
const ROUTES_FILE = process.env.SERVICE_WIRING_ROUTES || join(APP, 'features', 'main', 'main.routes.ts');
const BE_ROOT = process.env.SERVICE_WIRING_BE || join(ROOT, '..', 'BE', 'Modules', 'App.Modules.PMS');
const CORE_UI = join(HERE, '..', '..', '..', '..', '..', '0.Core', 'src', 'Core', 'FE', 'platform', 'ui');
const readRaw = (...p) => readFileSync(join(DIR, ...p), 'utf8');
// Bỏ chú thích khối, chú thích dòng `//` và `<!-- -->` để chỉ soi MÃ (chú thích được phép nhắc tên hàm / nút đã bỏ).
const code = (text) => text.replace(/<!--[\s\S]*?-->/g, '').replace(/\/\*[\s\S]*?\*\//g, '').replace(/^\s*\/\/.*$/gm, '').replace(/\s\/\/.*$/gm, '');
const read = (...p) => code(readRaw(...p));
/** Đọc tệp BE; không có ⇒ null (test BE tự skip khi repo không kèm BE). */
const readBe = (...p) => { const f = join(BE_ROOT, ...p); return existsSync(f) ? readFileSync(f, 'utf8') : null; };

const list = read('service.component.ts');
const listHtml = read('service.component.html');
const edit = read('edit', 'service-edit.component.ts');
const editHtml = read('edit', 'service-edit.component.html');
const pricing = read('pricing', 'service-pricing.component.ts');
const pricingHtml = read('pricing', 'service-pricing.component.html');
const rate = read('rate-bulk', 'service-rate-bulk.component.ts');
const rateHtml = read('rate-bulk', 'service-rate-bulk.component.html');
const service = read('service.service.ts');
const model = read('service.model.ts');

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

let countConfirm;
let cleanup;
before(async () => {
  const c = await loadTs(join(CORE_UI, 'dialogs', 'count-confirm', 'count-confirm.ts'));
  countConfirm = c.mod;
  cleanup = c.cleanup;
});
after(() => cleanup?.());

test('Lọc ở tiêu đề cột: «Loại dịch vụ» = select-api CHỌN MỘT gửi `serviceTypeId`, gọi ĐÚNG endpoint SearchServiceTypes mà BE có; «Đơn vị» chọn nhiều gửi `unitIds` = tên thuộc tính `UnitIds` của BE (khác khoá cột `unitId` — gửi sai thì BE bỏ qua LẶNG LẼ)', (t) => {
  // S7 2026-12-24: ô lọc Loại dịch vụ NẠP SẴN khi mở màn (không còn select-api mở ra rỗng); danh sách đầy cỡ trần 50 ⇒ về select-api (gõ để tìm)
  assert.match(list, /col\('serviceTypeName', \{[^}]*sortable: false[^}]*find: \{ type: 'select', items: \(\) => this\.serviceTypeFilterOptions, param: 'serviceTypeId' \}/);
  assert.match(list, /findSelectApi\(SERVICE_TYPE_FILTER_API, \{ param: 'serviceTypeId' \}\)/, 'đầy cỡ trần ⇒ về select-api');
  assert.match(list, /lookupMayBeTruncated\(options\.length, SERVICE_TYPE_LOOKUP_CAP\)/);
  assert.match(list, /this\.service\.searchServiceTypeFilter\(\)/);
  assert.match(bodyOf(list, 'override searchPageApi\\(\\): Observable<any> \\{', '  '), /this\.loadServiceTypes\(\);/);
  assert.match(model, /export const SERVICE_TYPE_FILTER_API = 'api\/main\/Service\/SearchServiceTypes';/);
  assert.match(list, /col\('unitId', \{ field: 'unitName'[^\n]*cell: cellText\(\), find: \{ \.\.\.findNumber\(\), param: SERVICE_UNIT_FILTER_PARAM \}/);
  assert.match(model, /export const SERVICE_UNIT_FILTER_PARAM = 'unitIds';/);
  const cmd = readBe('Application', 'Command', 'ServiceSearchPagedCommand.cs');
  const ctrl = readBe('Controllers', 'ServiceController.cs');
  if (!cmd || !ctrl) return t.skip('repo không kèm BE');
  const prop = (name) => new RegExp(`public [\\w<>?]+ ${name} \\{ get; set; \\}`).test(cmd);
  const lowerFirst = (s) => s.charAt(0).toLowerCase() + s.slice(1);
  const paramFe = /export const SERVICE_UNIT_FILTER_PARAM = '(\w+)'/.exec(model)?.[1] ?? '';
  const bePropNames = [...cmd.matchAll(/public [\w<>?]+ (\w+) \{ get; set; \}/g)].map((m) => lowerFirst(m[1]));
  assert.ok(bePropNames.includes(paramFe), `BE không có thuộc tính lọc «${paramFe}» (có: ${bePropNames.join(', ')})`);
  for (const p of ['ServiceTypeId', 'Code', 'Name', 'Status']) assert.ok(prop(p), `BE thiếu thuộc tính lọc ${p}`);
  assert.match(ctrl, /\[HttpGet\("SearchServiceTypes"\)\]/);
});

test('Đổi ngữ cảnh: bỏ ô lọc theo khách sạn (Loại dịch vụ, Đơn vị) TRƯỚC khi tải lại lưới', () => {
  const body = bodyOf(list.replace(/\r/g, ''), 'protected override onContextChanged\\(change: ContextChange\\): void \\{', '  ');
  const order = ['dropServiceTypeFilter(change, this.params as unknown as Record<string, unknown>);', 'applyUnitListContext(change,', 'this.search();'].map((x) => body.indexOf(x));
  assert.ok(order.every((v, i) => v >= 0 && (i === 0 || v > order[i - 1])), `${order.join(',')} :: ${body}`);
});

test('Lessons #1: hàng lọc của lõi dựng khoá `<cột>_find` — mẫu HTML chỉ so `col.key ===` với khoá có hậu tố đó (ô lọc Đơn vị tự dựng); lõi VẪN dựng hậu tố `_find`', () => {
  assert.deepEqual([...listHtml.matchAll(/col\.key === '(\w+)'/g)].map((m) => m[1]), ['unitId_find']);
  for (const [name, html] of [['hộp sửa', editHtml], ['hộp đổi giá', pricingHtml]]) assert.ok(!/col\.key\s*===/.test(html), `${name}: mẫu HTML so col.key === — hậu tố _find làm phép so luôn sai`);
  const core = readFileSync(join(CORE_UI, 'base', 'base-main-module.component.ts'), 'utf8');
  assert.match(core, /c\.key \+ '_find'/, 'lõi không còn dựng khoá `<cột>_find` — soát lại các màn có ô lọc tự dựng');
});

test('Cột theo spec: ô chọn dòng → STT → Mã → Tên → Loại → Đơn vị → Giá → Thuế → Phí → Trạng thái → cột ẩn → thao tác; ĐÚNG 8 cột dữ liệu HIỆN mặc định, 10 cột còn lại ẨN (hidden: true)', () => {
  const cols = columnsOf(list);
  const keys = Object.keys(cols);
  assert.deepEqual(keys, ['code', 'name', 'status', 'serviceTypeName', 'unitId', 'price', 'taxRateText', 'serviceChargeText', 'isNET', 'billTypeText', 'isAllowEditPrice', 'isDiscountTrans', 'isCash', 'warehouseName', 'validFrom', 'validTo', 'createdDate', 'updatedDate']);
  const hidden = keys.filter((k) => /hidden: true/.test(cols[k]));
  assert.deepEqual(hidden, ['unitId', 'taxRateText', 'serviceChargeText', 'isNET', 'billTypeText', 'isAllowEditPrice', 'isDiscountTrans', 'isCash', 'warehouseName', 'validFrom', 'validTo', 'createdDate', 'updatedDate']);
  assert.equal(keys.length - hidden.length, 5, 'screens.yaml: cột hiện mặc định ≤ 8 (A-238 rút cột phụ)');
  const at = (needle) => list.indexOf(needle);
  const order = ['colSelect()', 'colStt()', "col('code'", "col('updatedDate'", 'colAction()'].map(at);
  assert.ok(order.every((i) => i >= 0) && [...order].sort((a, b) => a - b).join() === order.join(), `thứ tự cột cấu trúc sai: ${JSON.stringify(order)}`);
  assert.match(list, /col\('status', \{ cell: cellBoolPillPreset\('inUse', 'success', 'muted'\), find: findBool\(\) \}\)/, 'trạng thái «Sử dụng / Ngừng sử dụng» (D13 2026-12-24: pill của lõi, cùng bộ chữ với Hotel / các danh mục khác)');
  assert.ok(!list.includes("cellStatus('active')"));
  assert.match(list, /\{ \.\.\.this\.historyRowAction, out: true \}/, '«Lịch sử» là nút thẳng, không menu «⋮» (S9 2026-12-24)');
  assert.match(list, /initStatusChips\(\{ param: 'status', boolParam: true, multi: false \}/);
  assert.match(list, /protected override get defaultPageSize\(\): number \{ return SERVICE_PAGE_SIZE; \}/);
  assert.match(model, /export const SERVICE_PAGE_SIZE = 50;/);
});

test('Cột sắp được CHỈ là cột BE cho sắp (Code · Name · Price · TaxRate · ServiceCharge · Status · CreatedDate · UpdatedDate); cột tên phẳng / không có trong sortableFields tắt nút sắp (bấm sắp sẽ rơi im về mặc định)', () => {
  const cols = columnsOf(list);
  const sortable = Object.keys(cols).filter((k) => !/sortable: false/.test(cols[k]));
  assert.deepEqual(sortable, ['code', 'name', 'status', 'price', 'taxRateText', 'serviceChargeText', 'createdDate', 'updatedDate']);
});

test('Thuế / Phí ở lưới hiện số theo định dạng Việt Nam «10,5» (cột phẳng taxRateText / serviceChargeText do withRowLabels gắn); bấm sắp phải gửi taxRate / serviceCharge — khoá BE cho sắp — KHÔNG gửi khoá cột phẳng', (t) => {
  assert.match(list, /col\('taxRateText', \{[^}]*cell: cellText\(\)/);
  assert.match(list, /col\('serviceChargeText', \{[^}]*cell: cellText\(\)/);
  assert.ok(!/col\('taxRate'|col\('serviceCharge'/.test(list), 'cột số thô taxRate / serviceCharge hiện «10.5» kiểu Anh');
  assert.match(list, /override handleSortData\(e: any\) \{\s*super\.handleSortData\(\{ \.\.\.e, active: SERVICE_SORT_KEY\[e\?\.active as string\] \?\? e\?\.active \}\);/);
  assert.match(model, /export const SERVICE_SORT_KEY: Readonly<Record<string, string>> = \{ taxRateText: 'taxRate', serviceChargeText: 'serviceCharge' \};/);
  assert.match(list, /withRowLabels\(/);
  const yaml = join(ROOT, '..', '_contracts', 'modules', 'Service', 'model.yaml');
  if (!existsSync(yaml)) return t.skip('repo không kèm hợp đồng');
  const sortable = /sortableFields:\s*\[([^\]]*)\]/.exec(readFileSync(yaml, 'utf8'))?.[1].split(',').map((s) => s.trim().toLowerCase()) ?? [];
  for (const be of ['taxRate', 'serviceCharge']) assert.ok(sortable.includes(be.toLowerCase()), 'model.yaml sortableFields thiếu ' + be);
});

test('Mọi số Thuế / Phí đi vào CHỮ (hộp xác nhận đổi hàng loạt, M7 ở hộp Sửa và hộp Đổi giá) đều qua formatVnNumber / formatPercent — không nội suy số thô «10.5»', () => {
  const bulk = bodyOf(list, 'async bulkSetRate\\(field: .taxRate. \\| .serviceCharge.\\) \\{', '  ');
  assert.ok(bulk.length > 800);
  assert.equal((bulk.match(/value: formatVnNumber\(value\)/g) ?? []).length, 3, 'summary · oldNew · unchanged đều nêu giá trị mới đã định dạng');
  assert.match(bulk, /summary\.oldValues\.map\(\(v\) => formatPercent\(v\)\)/);
  assert.ok(!/\$\{v\}%|, value \}\)/.test(bulk), 'còn nội suy số thô');
  assert.match(edit, /confirmBox\('service\.confirm\.taxRate', \{ rate: formatVnNumber\(raw\.taxRate\) \}/);
  assert.match(pricing, /confirmBox\('service\.confirm\.taxRate', \{ rate: formatVnNumber\(payload\.taxRate\) \}/);
  assert.match(pricing, /formatPricingValue\(c\.field, c\.from/, 'dòng cũ → mới của hộp đổi giá đã qua định dạng VN');
  for (const lang of ['vi', 'en']) for (const k of ['taxRateText', 'serviceChargeText']) assert.ok(i18n(lang).service[k], 'thiếu nhãn cột ' + k + ' (' + lang + ')');
});

test('Nút dòng: Sửa + «Đổi giá, thuế, phí» (quyền ChangePricing RIÊNG, CHỈ dịch vụ Revenue) + Lịch sử; KHÔNG deleteRow (batch_gate)', () => {
  assert.match(list, /rowBtn\('payments', \(el: ServiceDTO\) => this\.openPricingDialogLocal\(el\), \{[^}]*role: this\.roleKey\.ChangePricing[^}]*show: \(el: ServiceDTO\) => isRevenue\(el\?\.nature\)/);
  const rows = bodyOf(list, 'get rowActions\\(\\) \\{', '  ');
  const order = ['editRow(', 'rowBtn(', 'this.historyRowAction'].map((n) => rows.indexOf(n));
  assert.ok(order.every((i) => i >= 0) && order[0] < order[1] && order[1] < order[2], `thứ tự nút dòng: ${JSON.stringify(order)}`);
  assert.ok(!list.includes('deleteRow('), 'batch_gate: bulkActions có delete ⇒ không deleteRow');
  assert.match(list, /for \(const a of \['Index', 'Edit', 'Delete', 'Export', 'ChangePricing'\]\)/, 'quyền fail-closed phải gồm ChangePricing');
});

test('Menu hàng loạt theo thứ tự: Xuất đã chọn · Đặt Sử dụng (Edit) · Đặt Ngừng sử dụng (Edit) · Đổi thuế suất (ChangePricing) · Đổi phí dịch vụ (ChangePricing) · Xoá hàng loạt (Delete, CUỐI); nút trang Thêm · Xuất · Nhập (Edit) · Lịch sử', () => {
  const bulk = bodyOf(list, 'get bulkActions\\(\\) \\{', '  ');
  const order = ['exportSelectedBulk(', "service.bulkActivate'", "service.bulkDeactivate'", "service.bulkSetTaxRate'", "service.bulkSetServiceCharge'", 'deleteBulk('].map((n) => bulk.indexOf(n));
  assert.ok(order.every((i) => i >= 0) && [...order].sort((a, b) => a - b).join() === order.join(), `thứ tự menu hàng loạt: ${JSON.stringify(order)}`);
  assert.match(bulk, /bulkSetRate\('taxRate'\), \{ role: this\.roleKey\.ChangePricing \}/);
  assert.match(bulk, /bulkSetRate\('serviceCharge'\), \{ role: this\.roleKey\.ChangePricing \}/);
  assert.match(bulk, /bulkActivate\(\), \{ role: this\.roleKey\.Edit \}/);
  assert.match(bulk, /bulkDeactivate\(\), \{ role: this\.roleKey\.Edit \}/);
  assert.match(list, /addBtn\([\s\S]*exportBtn\([\s\S]*importBtn\(\(\) => this\.openImportDialog\(\), this\.roleKey\.Edit\)[\s\S]*this\.historyPageAction/);
});

test('Ngừng sử dụng hàng loạt (recipe B24): createGuardedBulkConfirm + countReferencesBatch + blockedBy: activeCountOf (BE trả `activeCount`); ghi chỉ qua `proceed` ⇒ từ chối / không đếm được thì KHÔNG ghi', () => {
  assert.match(list, /createGuardedBulkConfirm\(\)/);
  assert.match(list, /countApi: \(rows\) => this\.service\.countReferencesBatch\(rows\)/);
  assert.match(list, /i18nPrefix: 'service\.confirm\.deactivateBulk'/);
  assert.match(list, /blockedBy: activeCountOf,/);
  assert.match(list, /import \{[^}]*\bactiveCountOf\b[^}]*\} from '@ui\/dialogs\/count-confirm\/count-confirm'/);
  assert.match(list, /proceed: \(track\) => \{\s*if \(turn !== this\.hotelTurn\) return;[^\n]*\n\s*this\.runBulk\(label, ids, \(rows\) => this\.sameTurn\(turn, \(\) => track\(this\.service\.batchDeactivate\(rows\)\)\)\)/);
  const dto = readBe('Application', 'DTO', 'ServiceBatchReferenceCountDTO.cs');
  if (dto) assert.match(dto, /public int ActiveCount \{ get; set; \}/, 'BE đổi tên ActiveCount ⇒ blockedBy mặc định (activeCount) sẽ im lặng không còn ghi chú «sẽ bị chặn»');
});

test('Đổi thuế suất / phí hàng loạt: hộp NHẬP → bước kiểm giá trị → hộp XÁC NHẬN (số dòng, cũ → mới, Payment bỏ qua) → runBulk; Đóng / từ chối ⇒ DỪNG, không ghi; cờ bận giữ tới khi ghi xong', () => {
  const body = bodyOf(list, 'async bulkSetRate\\(field: .taxRate. \\| .serviceCharge.\\) \\{', '  ');
  assert.ok(body.length > 800, 'không trích được thân bulkSetRate');
  const order = ['ServiceRateBulkComponent', 'parseRateValue(', 'rateBulkSummary(', 'ConfirmationDialogComponent', 'if (ok !== true) return;', 'this.runBulk('].map((n) => body.indexOf(n));
  assert.ok(order.every((i) => i >= 0), `thiếu bước: ${JSON.stringify(order)}`);
  assert.deepEqual([...order].sort((a, b) => a - b), order, `bước chạy sai thứ tự: ${JSON.stringify(order)}`);
  assert.match(body, /if \(value === null\) return;/, 'Đóng hộp nhập ⇒ không ghi');
  assert.match(body, /this\.rateBusy\.run\(async \(\) => \{/);
  assert.match(body, /trackBusy\(this\.rateBusy, field === 'taxRate' \? this\.service\.batchSetTaxRate\(r, value\) : this\.service\.batchSetServiceCharge\(r, value\)\)/, 'ghi phải qua trackBusy — runBulk không trả Promise');
  assert.match(list, /private readonly rateBusy = createBusyGuard\(\);/);
  assert.match(body, /summary\.skippedPayment > 0/, 'có nêu dòng Payment bị bỏ qua trong hộp xác nhận');
  assert.ok(!/filter\(.*nature/.test(body), 'KHÔNG lọc bỏ dòng Payment ở FE — gửi đủ để máy chủ ghi lý do PAYMENT_SERVICE ở bảng kết quả');
  assert.match(rate, /rateValue: \[null, \[Validators\.required, rangeWithMessage\(SERVICE_RATE_MIN, SERVICE_RATE_MAX, rangeKey\)\]\]/);
  assert.match(rate, /this\.close\(\{ value \}\)/);
  assert.ok(!/g-dialog-footer/.test(rateHtml), 'hộp nhập KHÔNG lưu gì — footer lưu sẽ toast «đã lưu» sai nghĩa');
  // S5b 2026-12-24: «Tiếp tục» KHÔNG xám theo lỗi nhập; bấm khi chưa hợp lệ ⇒ hiện lỗi dưới ô + nhảy tới ô (focusFirstInvalid của lõi)
  assert.ok(!/\[disabled\]/.test(rateHtml), 'nút «Tiếp tục» không bị khoá theo giá trị');
  assert.match(rateHtml, /<g-button [^>]*\(click\)="confirm\(\)"/);
  assert.match(rate, /if \(value === null \|\| this\.form\.invalid\) \{ void this\.revealErrors\(\); return; \}/);
  assert.match(bodyOf(rate, 'private async revealErrors\\(\\): Promise<void> \\{', '  '), /this\.form\.markAllAsTouched\(\);[\s\S]*await focusFirstInvalid\(this\.host\.nativeElement/);
  assert.ok(!/canContinue/.test(rate + rateHtml), 'bỏ getter canContinue (không còn dùng để khoá nút)');
});

test('Service ↔ BE: route + quyền của BatchSetTaxRate / BatchSetServiceCharge / ChangePricing khớp (ChangePricing riêng), thân mang `value` (BE: ServiceBatchRateRequest.Value), ChangePricing là PUT', (t) => {
  assert.match(service, /batchAction\('\/BatchSetTaxRate', body\)/);
  assert.match(service, /batchAction\('\/BatchSetServiceCharge', body\)/);
  assert.match(service, /const body: ServiceBatchRateRequest = \{ selectedIds: ids, value \};/);
  assert.match(model, /export interface ServiceBatchRateRequest extends BatchActionRequest<unknown> \{\s*value: number;/);
  assert.match(service, /this\.http\.put<ApiResponseData<ServiceDTO>>\(this\.url \+ '\/ChangePricing', payload\)/);
  const ctrl = readBe('Controllers', 'ServiceController.cs');
  const req = readBe('Application', 'Command', 'ServiceBatchRateRequest.cs');
  if (!ctrl || !req) return t.skip('repo không kèm BE');
  for (const [route, verb] of [['BatchSetTaxRate', 'HttpPost'], ['BatchSetServiceCharge', 'HttpPost'], ['ChangePricing', 'HttpPut']]) {
    assert.match(ctrl, new RegExp(`\\[AuthorizePermission\\("ChangePricing"\\)\\]\\s*\\[${verb}\\("${route}"\\)\\]`), `BE: ${route} phải là ${verb} + quyền ChangePricing`);
  }
  assert.match(req, /public decimal\? Value \{ get; set; \}/, 'BE đổi tên Value ⇒ FE gửi `value` sẽ bị bỏ qua');
});

test('Service: baseUrl đúng api.yaml baseRoute, đủ endpoint riêng, KHÔNG tham số HotelId, KHÔNG RAW_ERROR (fe-patterns §B26); mọi route FE gọi đều có ở BE', (t) => {
  assert.match(service, /serverAPI \+ '\/api\/main\/Service'/);
  for (const ep of ["'/Count'", '/CountReferences/', '/CountReferencesBatch', "'/BatchActivate'", "'/BatchDeactivate'", "'/BatchSetTaxRate'", "'/BatchSetServiceCharge'", "'/ChangePricing'", "'/SearchServiceTypes'", "'/SearchWarehouses'", "'/SearchUnits'", "'/SearchTaxLevels'", "'/SearchChargeLevels'", "'/GetCreateDefaults'"]) assert.ok(service.includes(ep), `service thiếu ${ep}`);
  assert.ok(!/RAW_ERROR|HttpContext/.test(service));
  for (const [name, text] of [['model', model], ['service', service], ['list', list], ['edit', edit], ['pricing', pricing]]) assert.ok(!/hotelId|HotelId|HOTEL_/.test(text), `${name} nhắc hotelId (HotelId do máy chủ suy từ vai trò)`);
  const ctrl = readBe('Controllers', 'ServiceController.cs');
  if (!ctrl) return t.skip('repo không kèm BE');
  for (const m of service.matchAll(/this\.url \+ '\/(\w+)'|`\$\{this\.url\}\/(\w+)/g)) {
    const route = m[1] ?? m[2];
    assert.ok(new RegExp(`\\[Http\\w+\\("${route}[/"]`, 'i').test(ctrl), `FE gọi /${route} mà BE ServiceController không có`);
  }
});

test('M2: Loại dịch vụ = ct-select-for-api THẲNG với [errorText] khi Thêm; KHOÁ (ô chỉ đọc disabled NGAY khi dựng form) khi Sửa; lệnh Sửa dựng bằng buildEditPayload (KHÔNG serviceTypeId / giá / thuế / phí / IsNET)', () => {
  const select = /<ct-select-for-api\b[^>]*serviceTypeApiUrl[^>]*>/.exec(editHtml)?.[0] ?? '';
  assert.ok(select, 'thiếu ct-select-for-api của Loại dịch vụ');
  for (const binding of ['[errorText]="serviceTypeError"', '[filteredOptions]="typeOptions$"', '[required]="true"', '(valueChange)="onTypePicked($event)"']) assert.ok(select.includes(binding), `ô Loại thiếu ${binding}`);
  assert.match(editHtml, /@if \(isCreate\) \{\s*<ct-select-for-api[\s\S]*\} @else \{\s*<ct-field[^>]*controlOptions\.serviceTypeName[^>]*\[note\]="'service\.note\.typeLocked'"/);
  for (const name of ['serviceTypeId', 'code', 'price', 'taxRate', 'serviceCharge', 'isNET']) assert.match(edit, new RegExp(`${name}: \\[\\{ value: null, disabled: editing \\}`), `${name} phải disabled NGAY khi dựng form khi Sửa (§1f)`);
  assert.match(edit, /serviceTypeName: \[\{ value: null, disabled: true \}\]/);
  assert.match(edit, /const payload = buildEditPayload\(raw, this\.recordId, this\.nature, this\.paymentKind\);/);
  assert.match(edit, /firstValueFrom\(this\.service\.edit\(withEditStamp\(payload, this\.data\?\.dto\) as unknown as ServiceCommand\)\)/);   // A-142: lệnh Sửa mang mốc khoá lạc quan
  assert.match(edit, /firstValueFrom\(this\.service\.create\(buildCreatePayload\(raw, this\.nature, this\.paymentKind\) as unknown as ServiceCommand\)\)/);
  const saveBody = bodyOf(edit, 'private async saveService\\(isEdit: boolean\\): Promise<any> \\{', '  ');
  assert.ok(saveBody.length > 500, 'không trích được thân saveService');
  assert.ok(!/serviceTypeId|hotelId/.test(saveBody), 'saveService không tự ghép loại / khách sạn vào thân');
  assert.ok(!editHtml.includes('<mat-error') && !editHtml.includes('g-field__note--warn'), 'lỗi máy chủ theo trường tự hiện — không `<mat-error>` / `<p>` tay');
});

test('M2: «Vào tiền mặt của ca» = bool BẮT BUỘC chọn KHÔNG điền sẵn — ô khai [null], nút chọn tròn Có / Không bool THẬT (dev 2026-12-09), không toggle / ct-select-for-bool; không có luật ép false', () => {
  assert.match(edit, /isCash: \[null\]/);
  assert.ok(!/isCash: \[(false|true)/.test(edit), 'isCash KHÔNG được có giá trị đầu true / false (bẫy falsy)');
  assert.match(edit, /\{ id: true, name: this\.translate\.instant\('base\.yes'\) \},\s*\{ id: false, name: this\.translate\.instant\('base\.no'\) \}/);
  assert.match(editHtml, /<ct-field type="radio" class="g-col-2" \[options\]="controlOptions\.isCash" \[dataSource\]="yesNoOptions"/);
  assert.ok(!/ct-select-for-bool/.test(editHtml));
  assert.ok(!/ct-field type="toggle"[^>]*controlOptions\.isCash/.test(editHtml));
  assert.match(edit, /this\.setRequired\('isCash', this\.showCash\);/);
  assert.match(edit, /isCash: cashRequired\(this\.nature, this\.paymentKind\) \? boolOrNull\(dto\.isCash\) : null,/, 'nạp từ DTO chỉ khi ô hiện — DTO.isCash của dịch vụ khác luôn false, không được làm ô trông như đã chọn');
});

test('Dễ nhập (dev 2026-12-09): ô hay nhập đứng đầu đúng thứ tự gõ, ô ít dùng ở «Tuỳ chọn khác», không có ô chọn mức; «Lưu và thêm mới» chọn lại Loại + Đơn vị vừa dùng; hộp Sửa và hộp Đổi giá đổ dữ liệu MỘT lần', () => {
  const at = ['code', 'name', 'unitId', 'price', 'taxRate', 'serviceCharge', 'isNET', 'isAllowEditPrice', 'billType', 'isDiscountTrans', 'status'].map((n) => editHtml.indexOf(`controlOptions.${n}"`));
  assert.ok(at.every((i) => i >= 0) && [...at].sort((a, b) => a - b).join() === at.join(), `thứ tự gõ: ${JSON.stringify(at)}`);
  assert.ok(!/LevelPick|pickFromCatalog/.test(editHtml.replace(/<!--[\s\S]*?-->/g, '')), 'hộp Thêm / Sửa không còn ô chọn mức từ danh mục');
  assert.match(edit, /this\.keptForNext = \{ typeId: numOrNull\(this\.form\.get\('serviceTypeId'\)\?\.value\), unitId: numOrNull\(this\.form\.get\('unitId'\)\?\.value\) \};\s*return this\.saveService\(isEdit\);/);
  const reset = bodyOf(edit, 'afterResetForNext\\(\\): void \\{', '  ');
  assert.match(reset, /this\.setValuesQuietly\(\{ serviceTypeId: typeId \}\);\s*this\.useType\(typeId\);/);
  for (const [name, text] of [['hộp Sửa', edit], ['hộp Đổi giá', pricing]]) assert.match(text, /protected override readonly patchDtoOnce = true;/, `${name} đổ dòng lưới rồi đổ lại ⇒ ô nháy`);
  assert.match(edit, /ServiceCommand,\s*\);[^\n]*\n(?:\s*\/\/[^\n]*\n)*\s*if \(this\.dtoPending\) this\.shapeFromRow\(\);/, 'chờ chi tiết mà chưa dựng khối từ dòng lưới ⇒ hộp Sửa nở thêm khi dữ liệu về');
  for (const html of [editHtml, pricingHtml]) assert.ok(!html.includes('type="choice"'), 'dev 2026-12-09: nhóm nút liền khối «không đẹp» — dùng công tắc / nút chọn tròn / ô chọn');
});

test('M2: nhóm hiện theo Bản chất bằng @if (không [hidden]); Kho xuất chỉ khi «Theo từng sản phẩm»; hai ngày chỉ khi Discount; bắt buộc có điều kiện được GỠ khi ẩn (setRequired) rồi dựng lại controlOptions', () => {
  assert.match(editHtml, /@if \(isRevenue\) \{\s*<ct-field type="select" \[options\]="controlOptions\.unitId"/);
  // Luật 8 (2026-12-24): MỘT lưới 4 cột cho mọi hàng — không còn hàng chia 2 / 3 khác nhau
  assert.ok(!/g-form-row--(2|3)\b/.test(editHtml) && !/class="g-form-row"/.test(editHtml), 'mọi hàng của hộp Thêm / Sửa dịch vụ dùng g-form-row--4');
  assert.match(editHtml, /<ct-textbox class="g-col-2" \[options\]="controlOptions\.name"/);
  assert.match(editHtml, /@if \(isPayment\) \{\s*<section class="g-fg">/);
  assert.match(editHtml, /@if \(showWarehouse\)/);
  assert.match(editHtml, /@if \(showValidity\) \{\s*<ct-field type="date" \[options\]="controlOptions\.validFrom"/);
  assert.ok(!/\[hidden\]|display:\s*none/.test(editHtml), 'ô ẩn vẫn kiểm hợp lệ — dùng @if');
  assert.match(edit, /get showWarehouse\(\): boolean \{ return this\.isRevenue && numOrNull\(this\.form\.get\('billType'\)\?\.value\) === SERVICE_BILL_TYPE\.BillItems; \}/);
  assert.match(edit, /get showValidity\(\): boolean \{ return this\.isRevenue && this\.form\.get\('isDiscountTrans'\)\?\.value === true; \}/);
  const setRequired = bodyOf(edit, 'private setRequired\\(name: string, required: boolean\\): void \\{', '  ');
  assert.match(setRequired, /control\.removeValidators\(Validators\.required\)/);
  assert.match(setRequired, /this\.updateControlOptionsValueByName\(name\)/);
  assert.match(edit, /this\.setRequired\('price', this\.isRevenue && this\.isCreate\);/, 'Giá chỉ bắt buộc khi Thêm (Sửa chỉ đọc)');
  assert.match(edit, /this\.setDisabled\('billType', discount\);/);
});

test('M2: các hộp xác nhận hiện LẦN LƯỢT M7 → M8 → M6 và TỪ CHỐI ⇒ DỪNG (return null, không ghi); M7 chỉ khi Thêm; M6 qua refConfirm.inDialog + blockedBy; không đếm được ⇒ errorResult (fail-closed); hộp bị chặn vẫn gọi Edit', () => {
  const body = bodyOf(edit, 'private async saveService\\(isEdit: boolean\\): Promise<any> \\{', '  ');
  const order = ['needsTaxConfirm(', 'needsCashConfirm(', 'isDeactivating(', 'this.service.edit(', 'this.service.create('].map((n) => body.indexOf(n));
  assert.ok(order.every((i) => i >= 0), `thiếu bước: ${JSON.stringify(order)}`);
  assert.ok(order[0] < order[1] && order[1] < order[2] && order[2] < order[3] && order[3] < order[4], `thứ tự hộp xác nhận sai: ${JSON.stringify(order)}`);
  assert.equal((body.match(/if \(!ok\) return null;/g) ?? []).length, 2, 'từ chối M7 / M8 ⇒ return null');
  assert.match(body, /if \(!isEdit && isRevenue\(this\.nature\) && needsTaxConfirm\(raw\.taxRate, this\.taxLevelOptions\)\)/, 'M7 chỉ khi Thêm Doanh thu (Sửa: thuế chỉ đọc)');
  assert.match(body, /const previousCash = isEdit \? boolOrNull\(this\.data\?\.dto\?\.isCash\) : null;/);
  assert.match(body, /blockedBy: activeCountOf,/);
  assert.match(body, /if \(gate\.outcome === 'failed'\) return this\.errorResult\(gate\.message\);/);
  assert.match(body, /if \(gate\.outcome === 'cancelled' && !gate\.blocked\) return null;/);
  assert.match(edit, /import \{ activeCountOf, countConfirmDialogConfig \} from '@ui\/dialogs\/count-confirm\/count-confirm';/);
});

test('M2: chân hộp — nút Xoá qua [beforeDelete]="checkDelete" (đếm tham chiếu trước), không «Lưu và thêm mới», Lưu khi form lỗi nhảy tới ô lỗi (+ beforeFocusInvalid ép vẽ lại)', () => {
  assert.match(editHtml, /<g-dialog-footer\b[^>]*\[beforeDelete\]="checkDelete"[^>]*\[confirmMessage\]="deleteConfirmMessage"[^>]*\[jumpToInvalid\]="true"/);
  // UL22 (lõi 2026-11-30): đủ nút — KHÔNG ẩn nút phụ. «Lưu và thêm mới» ⇒ về «chưa chọn Loại»: bỏ ba cờ máy điền + áp lại luật / khoá theo Bản chất rỗng.
  assert.doesNotMatch(editHtml, /hideSaveNew/);
  assert.match(bodyOf(edit, 'afterResetForNext\\(\\): void \\{', '  '), /if \(!this\.isCreate\) return;\s*this\.taxAutoFilled = false;\s*this\.chargeAutoFilled = false;\s*this\.refAutoFilled = false;\s*this\.useType\(null\);/);
  assert.match(edit, /beforeFocusInvalid\(\): void \{\s*this\.cdr\.detectChanges\(\);\s*\}/);
  assert.match(edit, /refConfirm\.deleteGate\(\{ countApi: \(\) => this\.service\.countReferences\(id\), blockedKey: 'service\.deleteBlocked' \}\)/);
  assert.match(edit, /if \(!id\) return \{ ok: false \};/);
  assert.match(editHtml, /<g-dialog-header\b[^>]*\[actions\]="dialogHeaderActions"/);
});

test('Thuế / Phí: ô tiền (ct-money) hậu tố «%», tối đa 2 chữ số thập phân, miền 0–100 qua rangeWithMessage; «Chọn từ danh mục» là ô của form KHÔNG gửi lên (payload dựng từ trường tường minh); chọn mức ⇒ ghi GIÁ TRỊ (không Id)', () => {
  for (const html of [editHtml, pricingHtml]) {
    assert.match(html, /<ct-field type="money" \[options\]="controlOptions\.taxRate" \[maxDecimals\]="2" currency="%"/);
    assert.match(html, /<ct-field type="money" \[options\]="controlOptions\.serviceCharge" \[maxDecimals\]="2" currency="%"/);
    assert.match(html, /<ct-field type="money" \[options\]="controlOptions\.price" \[maxDecimals\]="0"/);
  }
  assert.match(edit, /taxRate: \[\{ value: null, disabled: editing \}, \[rangeWithMessage\(SERVICE_RATE_MIN, SERVICE_RATE_MAX, 'service\.taxRateRange'\)\]\]/);
  assert.match(edit, /serviceCharge: \[\{ value: null, disabled: editing \}, \[rangeWithMessage\(SERVICE_RATE_MIN, SERVICE_RATE_MAX, 'service\.serviceChargeRange'\)\]\]/);
  assert.match(model, /export const SERVICE_RATE_MAX = 100;/);
  assert.match(model, /export const SERVICE_RATE_MAX_DECIMALS = 2;/);
  assert.match(pricing, /this\.onLevelPicked\('taxRate', 'taxLevelPick', v\)/);
  assert.match(pricing, /if \(n !== null\) \{ this\.form\.get\(target\)\?\.setValue\(n\); this\.form\.get\(target\)\?\.markAsDirty\(\); \}/);
  assert.ok(!/taxLevelPick|serviceChargeLevelPick/.test(model.replace(/\/\/.*$/gm, '')), 'ô chọn mức không thuộc DTO / lệnh');
  assert.match(edit, /rateLevelOptions\(this\.responseAdapter\.payload<unknown>\(res\)\)/);
});

test('Đổi giá, thuế, phí (S3): quyền ChangePricing; nút Lưu thay đổi KHOÁ khi chưa đổi gì (validator cấp form); M7 → M5 lần lượt, từ chối ⇒ null; chỉ hỏi M7 khi Thuế suất ĐỔI; không nút Xóa', () => {
  assert.match(pricing, /\{ validators: \[this\.unchangedValidator\] \}/);
  assert.match(pricing, /pricingChanges\(dto, buildPricingPayload\(raw, dto\.id\)\)\.length === 0 \? \{ unchanged: true \} : null/);
  const body = bodyOf(pricing, 'private async savePricing\\(\\): Promise<any> \\{', '  ');
  const order = ['pricingChanges(', 'needsTaxConfirm(', "confirmBox('service.confirm.pricing'", 'this.service.changePricing(withEditStamp(payload, dto))'].map((n) => body.indexOf(n));
  assert.ok(order.every((i) => i >= 0) && [...order].sort((a, b) => a - b).join() === order.join(), `thứ tự: ${JSON.stringify(order)}`);
  assert.equal((body.match(/if \(!ok\) return null;/g) ?? []).length, 2);
  assert.match(body, /changes\.some\(\(c\) => c\.field === 'taxRate'\) && needsTaxConfirm\(payload\.taxRate, this\.taxLevelOptions\)/);
  assert.match(body, /if \(changes\.length === 0\) return this\.errorResult/);
  assert.match(pricingHtml, /\[roleEdit\]="data\.roleKey\.ChangePricing"/);
  assert.ok(!/\[deleteApi\]|\[roleDelete\]/.test(pricingHtml), 'hộp đổi giá KHÔNG có nút Xóa');
  assert.ok(!/defaultTaxRate|createDefaults|getCreateDefaults/.test(pricing), 'KHÔNG điền sẵn mức mặc định khách sạn ở hộp đổi giá (R-02-10-12)');
  assert.match(list, /openEditDialogLocal\(data: ServiceDTO \| null\) \{\s*super\.openEditDialog\(ServiceEditComponent, data, 'dialog-lg'\);/);
  assert.match(list, /openPricingDialogLocal\(data: ServiceDTO\) \{\s*super\.openEditDialog\(ServicePricingComponent, data, 'dialog-md'\);/);
});

test('Route: main.routes.ts có khối `service` đúng khuôn (path = RouterLink của script sso-072, loadComponent, breadcrumb rỗng) và khối `hotel-service-binding`; path khớp RouterLink trong script SSO', () => {
  const routes = readFileSync(ROUTES_FILE, 'utf8');
  assert.match(routes, /path: 'service',[^\n]*\n\s*loadComponent: \(\) => import\('\.\/service\/service\.component'\)\.then\(c => c\.ServiceComponent\),\n\s*data: \{ breadcrumb: '' \}/);
  assert.match(routes, /path: 'hotel-service-binding',[^\n]*\n\s*loadComponent: \(\) => import\('\.\/hotel-service-binding\/hotel-service-binding\.component'\)\.then\(c => c\.HotelServiceBindingComponent\),\n\s*data: \{ breadcrumb: '' \}/);
  const sso = join(ROOT, '..', 'scripts', 'sql', '2026-11-22_sso-072_service.sql');
  if (existsSync(sso)) {
    const text = readFileSync(sso, 'utf8');
    assert.match(text, /N'Service',[^\n]*N'service', 0\)/);
    assert.match(text, /N'HotelServiceBinding',[^\n]*N'hotel-service-binding', 0\)/);
  }
});

test('i18n: vi và en CÙNG bộ khoá lá và CÙNG bộ tham số {{…}}; một khoá gốc `service`; câu miền nhận {{min}} / {{max}}', () => {
  const vi = i18n('vi');
  const en = i18n('en');
  assert.deepEqual(Object.keys(vi), ['service']);
  assert.deepEqual(Object.keys(en), ['service']);
  assert.deepEqual(leaves(vi), leaves(en));
  const lv = leafMap(vi);
  const le = leafMap(en);
  for (const key of Object.keys(lv)) {
    assert.ok(typeof lv[key] === 'string' && lv[key].trim().length > 0, `vi.${key} rỗng`);
    assert.ok(typeof le[key] === 'string' && le[key].trim().length > 0, `en.${key} rỗng`);
    assert.deepEqual(params(lv[key]), params(le[key]), `tham số của ${key} lệch giữa vi và en`);
  }
  for (const lang of [vi, en]) for (const k of ['taxRateRange', 'serviceChargeRange']) assert.ok(lang.service[k].includes('{{min}}') && lang.service[k].includes('{{max}}'), `service.${k} phải nhận {{min}} và {{max}}`);
});

test('i18n: MỌI khoá `service.*` mà mã module dùng (trong dấu nháy) đều có thật ở vi.json — không khoá mồ côi; hai hộp đếm tham chiếu đủ khoá theo `countConfirmI18nKeys` của lõi (M6 hàng loạt có blockedNote)', () => {
  const vi = i18n('vi').service;
  const en = i18n('en').service;
  const raw = [readRaw('service.component.ts'), readRaw('service.component.html'), readRaw('edit', 'service-edit.component.ts'), readRaw('edit', 'service-edit.component.html'), readRaw('pricing', 'service-pricing.component.ts'),
    readRaw('pricing', 'service-pricing.component.html'), readRaw('rate-bulk', 'service-rate-bulk.component.ts'), readRaw('rate-bulk', 'service-rate-bulk.component.html')].join('\n');
  const used = new Set([...raw.matchAll(/['"`]service\.([A-Za-z0-9_-]+(?:\.[A-Za-z0-9_-]+)*)/g)].map((m) => m[1]));
  assert.ok(used.size >= 40, `quét được quá ít khoá (${used.size}) — regex hỏng?`);
  const get = (lang, path) => path.split('.').reduce((node, key) => (node && typeof node === 'object' ? node[key] : undefined), lang);
  for (const path of used) {
    if (/\$\{|\.\.\./.test(path)) continue;
    // khoá ghép động: `service.confirm.rateBulk.title.${fieldKey}` / `service.refTable.<bảng>` — kiểm đủ các nhánh ở dưới
    assert.ok(get(vi, path) !== undefined, `khoá service.${path} được dùng nhưng KHÔNG có ở vi.json`);
    assert.ok(get(en, path) !== undefined, `khoá service.${path} được dùng nhưng KHÔNG có ở en.json`);
  }
  for (const [prefix, withBlocked] of [['service.confirm.deactivate', false], ['service.confirm.deactivateBulk', true]]) {
    for (const key of countConfirm.countConfirmI18nKeys(prefix, withBlocked)) {
      const path = key.replace(/^service\./, '');
      for (const [name, lang] of [['vi', vi], ['en', en]]) assert.ok(typeof get(lang, path) === 'string' && get(lang, path).length > 0, `thiếu ${name}: ${key}`);
    }
  }
  for (const f of ['taxRate', 'serviceCharge']) for (const lang of [vi, en]) {
    assert.ok(get(lang, `confirm.rateBulk.title.${f}`) && get(lang, `confirm.rateBulk.field.${f}`), `thiếu khoá hộp xác nhận đổi ${f} hàng loạt`);
    assert.ok(get(lang, f), `thiếu nhãn ô ${f}`);
  }
  for (const table of ['Transaction', 'PartnerReceipt', 'HotelServiceBinding']) assert.ok(get(vi, `refTable.${table}`), `thiếu nhãn bảng tham chiếu ${table}`);
  for (const lang of [vi, en]) {
    assert.deepEqual(params(get(lang, 'confirm.deactivate.title')), ['name']);
    assert.deepEqual(params(get(lang, 'confirm.deactivateBulk.blockedNote')), ['n']);
    assert.deepEqual(params(get(lang, 'confirm.rateBulk.summary')), ['field', 'n', 'value']);
    assert.deepEqual(params(get(lang, 'pricing.changeLine')), ['field', 'from', 'to']);
    assert.deepEqual(params(get(lang, 'confirm.taxRate.message')), ['rate']);
  }
});


test('hộp Thêm / Sửa: máy điền theo loại bỏ qua ô Thuế / Phí đang giữ chuỗi bị từ chối và không coi đó là giá trị máy điền', () => {
  const text = readFileSync(join(DIR, 'edit', 'service-edit.component.ts'), 'utf8');
  const body = text.slice(text.indexOf('  private applyTypeDependents(): void {'), text.indexOf('  private syncRules(): void {'));
  assert.ok(body.length > 100);
  assert.match(body, /const kept = rejectedRateFields\(this\.nature, \{ taxRate: this\.form\.get\('taxRate'\)\?\.errors, serviceCharge: this\.form\.get\('serviceCharge'\)\?\.errors \}\);/);
  assert.match(body, /for \(const name of kept\) delete values\[name\];\s*this\.setValuesQuietly\(values\);/);
  assert.match(body, /this\.taxAutoFilled = next\.taxAutoFilled && !kept\.includes\('taxRate'\);/);
  assert.match(body, /this\.chargeAutoFilled = next\.chargeAutoFilled && !kept\.includes\('serviceCharge'\);/);
});

test('A-142 (review danh mục đợt 2, 2026-12-03): lưới đổi khách sạn ⇒ tăng hotelTurn, bỏ dòng + lựa chọn; mọi lệnh ghi hàng loạt đi qua sameTurn (báo service.hotelChanged rồi EMPTY); hộp xác nhận lô của lớp nền cũng qua sameTurn', () => {
  const ctx = bodyOf(list, 'protected override onContextChanged\\(change: ContextChange\\): void \\{', '  ');
  assert.match(ctx, /if \(department !== this\.loadedDepartment\) \{\s*this\.loadedDepartment = department;\s*this\.hotelTurn\+\+;\s*this\.listData = \[\];\s*this\.selection\.clear\(\);/);
  assert.match(list, /private sameTurn<R>\(turn: number, call: \(\) => Observable<R>\): Observable<R> \{\s*if \(turn === this\.hotelTurn\) return call\(\);\s*this\.gSnack\.warn\(\{ title: this\.translate\.instant\('service\.hotelChanged'\) \}\);\s*return EMPTY;/);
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
    assert.match(text, /this\.translate\.instant\('service\.hotelChanged'\)/, name);
    assert.match(text, /private async reloadAfterStale\(res: unknown\): Promise<null> \{[\s\S]*?await this\.reloadDetailAfterCreate\(\);/, name);
  }
  assert.match(edit, /withEditStamp\(payload, this\.data\?\.dto\)/, 'lệnh Sửa mang mốc');
  assert.match(edit, /override deleteApi = \(done: \(res: any\) => void\): void => \{\s*if \(this\.hotelChanged\)/);
  assert.match(edit, /checkDelete = async \(\): Promise<DeleteGateResult> => \{[\s\S]*?if \(this\.hotelChanged\) return \{ ok: false/);
  assert.match(pricing, /withEditStamp\(payload, (this\.data\?\.)?dto\)/, 'lệnh Đổi giá (tiền) mang mốc');
});

test('A-142: Đổi thuế / phí hàng loạt qua HAI lần chờ (hộp nhập, hộp xác nhận) — đổi khách sạn ở giữa ⇒ báo service.hotelChanged rồi dừng; lệnh ghi (cả «thử lại») qua sameTurn', () => {
  const body = bodyOf(list, 'async bulkSetRate\\(field: .taxRate. \\| .serviceCharge.\\) \\{', '  ');
  assert.match(body, /const turn = this\.hotelTurn;/);
  assert.match(body, /if \(turn !== this\.hotelTurn\) \{ this\.gSnack\.warn\(\{ title: this\.translate\.instant\('service\.hotelChanged'\) \}\); return; \}/);
  assert.match(body, /this\.runBulk\(label, ids, \(r\) => this\.sameTurn\(turn, \(\) => trackBusy\(this\.rateBusy,/);
});
