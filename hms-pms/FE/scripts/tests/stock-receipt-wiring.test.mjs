// =============================================================================
// stock-receipt-wiring.test.mjs — canh phần KHÔNG chạy được trong node thuần của module Phiếu nhập kho #28: NỐI DÂY giữa component / mẫu HTML / service / route / i18n và hàm thuần, đối chiếu MÃ BE thật:
//   (1) service ↔ api.yaml (khối `extraControllers`) + StockReceiptController: đủ 7 endpoint, đúng hai lệnh ghi (Create · Cancel) qua mutation pipe, KHÔNG Edit / Delete / Export;
//   (2) quyền: Index · Detail · Create · Cancel = STOCK_RECEIPT_ROLE_ACTIONS = script sso-128; route `stock-receipt` = RouterLink; tab «Phiếu nhập» sau «Tồn kho»;
//   (3) danh sách: cột + ô lọc `param` ⊂ lệnh tìm của BE (lessons #23), chip đếm qua Count, KHÔNG cột / ô Khách sạn, KHÔNG Excel / Lịch sử / chọn dòng, vừa màn 1366 không cuộn ngang;
//   (4) hộp lập phiếu: RequestIntent dùng chung (ghi lần chờ TRƯỚC khi gửi, khép khi settled, bỏ khi rejected), ERR-DUP chỉ «đúng lần» khi cùng mã + cùng nội dung, nạp ngữ cảnh MỘT lần, thân lệnh ĐỦ trường = CreateStockReceiptCommand (#13),
//       Validate = lõi (UL30 / UL31 / UL34: không focus lúc mở, không «lỗi đầu tiên», không cờ attempted), bảng dòng có trackBy theo sản phẩm; (5) hộp xem + huỷ qua `openConfirmWithNote` (đòi lý do, cảnh báo âm kho);
//   (6) DTO / enum FE = BE; (7) i18n vi/en cùng khoá, đủ khoá mã dùng, câu lỗi KHỚP máy chủ, nhãn trạng thái đúng; (8) hộp cũ «Nhập kho một sản phẩm» và bản mẫu đã GỠ, không ai ngoài features/sample import từ sample (UL35).
//   Vì sao đọc chuỗi: cách rẻ nhất để nối «hàm thuần đúng» với «màn có gọi hàm đó». Giới hạn: KHÔNG dựng component / gọi BE / xem trình duyệt.
//   Đột biến thử trên BẢN SAO ngoài cây git: đặt `STOCK_RECEIPT_WIRING_DIR` (thư mục module FE), `STOCK_RECEIPT_WIRING_ROUTES` (main.routes.ts).
//   Chạy: `node --test scripts/tests/stock-receipt-wiring.test.mjs` hoặc `npm run check:unit`.
// =============================================================================

import test from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync, existsSync, readdirSync, statSync } from 'node:fs';
import { join, relative } from 'node:path';
import { APP, ROOT } from './_ts-loader.mjs';

const DIR = process.env.STOCK_RECEIPT_WIRING_DIR || join(APP, 'features', 'main', 'stock-receipt');
const MAIN = join(APP, 'features', 'main');
const ROUTES_FILE = process.env.STOCK_RECEIPT_WIRING_ROUTES || join(MAIN, 'main.routes.ts');
const REPO = join(ROOT, '..');
const BE = join(REPO, 'BE', 'Modules', 'App.Modules.PMS');
const SPEC = join(REPO, '_contracts', 'modules', 'Stock');
// Bỏ chú thích khối, chú thích dòng `//` và `<!-- -->` để chỉ soi MÃ.
const code = (text) => text.replace(/<!--[\s\S]*?-->/g, '').replace(/\/\*[\s\S]*?\*\//g, '').replace(/^\s*\/\/.*$/gm, '').replace(/\s\/\/.*$/gm, '');
const raw = (...p) => readFileSync(join(...p), 'utf8');
const read = (...p) => code(raw(...p));

const service = read(DIR, 'stock-receipt.service.ts');
const model = read(DIR, 'stock-receipt.model.ts');
const util = read(DIR, 'stock-receipt.util.ts');
const list = read(DIR, 'stock-receipt.component.ts');
const listHtml = read(DIR, 'stock-receipt.component.html');
const form = read(DIR, 'form', 'stock-receipt-form.component.ts');
const formHtml = read(DIR, 'form', 'stock-receipt-form.component.html');
const formHtmlRaw = raw(DIR, 'form', 'stock-receipt-form.component.html');
const entry = read(DIR, 'form', 'stock-receipt-entry.ts');
const detail = read(DIR, 'detail', 'stock-receipt-detail.component.ts');
const detailHtml = read(DIR, 'detail', 'stock-receipt-detail.component.html');
const lines = read(DIR, 'parts', 'stock-receipt-lines.component.ts');
const routes = read(ROUTES_FILE);
const vi = JSON.parse(raw(DIR, 'i18n', 'vi.json'))['stock-receipt'];
const en = JSON.parse(raw(DIR, 'i18n', 'en.json'))['stock-receipt'];
const controller = raw(BE, 'Controllers', 'StockReceiptController.cs');

const leaves = (node, prefix = '') => Object.entries(node).flatMap(([k, v]) => (typeof v === 'object' ? leaves(v, `${prefix}${k}.`) : [`${prefix}${k}`]));
/** Thuộc tính public của một lớp C# (camelCase). */
const csProps = (file) => [...raw(file).matchAll(/public\s+(?!class\b|enum\b|interface\b|static\b|async\b|override\b|const\b)[\w<>?,[\]]+\s+(\w+)\s*(?:\{|\r?\n\s*\{)/g)].map((x) => x[1].charAt(0).toLowerCase() + x[1].slice(1));
/** Trường của một interface TS trong stock-receipt.model.ts. */
const tsFields = (name) => {
  const body = new RegExp(`export interface ${name}(?: extends (\\w+))? \\{([\\s\\S]*?)\\n\\}`).exec(model);
  assert.ok(body, `thiếu interface ${name}`);
  const own = [...body[2].matchAll(/^\s+(\w+)\??:/gm)].map((x) => x[1]);
  return body[1] ? [...tsFields(body[1]), ...own] : own;
};
/** Giá trị số của enum C# theo tên thành viên. */
const csEnum = (file, name) => {
  const block = new RegExp(`enum ${name}[^{]*\\{([\\s\\S]*?)\\}`).exec(raw(file));
  assert.ok(block, `thiếu enum ${name}`);
  return Object.fromEntries([...block[1].matchAll(/(\w+)\s*=\s*(\d+)/g)].map((x) => [x[1], Number(x[2])]));
};
/** Nhãn `[Display(Name)]` của enum C# theo giá trị. */
const csEnumDisplay = (file) => Object.fromEntries([...raw(file).matchAll(/\[Display\(Name = "([^"]+)"\)\]\s*\w+ = (\d+)/g)].map((x) => [x[2], x[1]]));
/** Các khoá i18n `stock-receipt.xxx` viết NGUYÊN VĂN trong mã (bỏ khoá ghép bằng `${`). */
const usedKeys = (...texts) => [...new Set(texts.flatMap((t) => [...t.matchAll(/['"`](stock-receipt\.[A-Za-z0-9.-]+)['"`]/g)].map((x) => x[1])))].filter((k) => !k.endsWith('.'));
const tsFiles = (dir) => readdirSync(dir).flatMap((n) => {
  const p = join(dir, n);
  return statSync(p).isDirectory() ? tsFiles(p) : n.endsWith('.ts') || n.endsWith('.html') ? [p] : [];
});

test('service: baseUrl + đủ endpoint của api.yaml (extraControllers) ↔ StockReceiptController; chỉ Create / Cancel ghi qua mutation pipe; không Edit / Delete / Export', () => {
  assert.match(service, /serverAPI \+ '\/api\/main\/StockReceipt'/);
  const apiYaml = raw(SPEC, 'api.yaml');
  // Chỉ khối `- name: StockReceipt` của `extraControllers` (A-200: StockMovement · StockReconciliation · StockIntegrity nằm cùng danh sách — canh ở stock-wiring.test.mjs).
  const receiptFrom = apiYaml.indexOf('\n  - name: StockReceipt\n');
  const receiptNext = apiYaml.indexOf('\n  - name: ', receiptFrom + 5);
  const receiptPart = apiYaml.slice(receiptFrom, receiptNext > 0 ? receiptNext : apiYaml.indexOf('\ncommandVariants:'));
  const routesYaml = [...receiptPart.matchAll(/^\s+route: ([\w/{}]+)/gm)].map((x) => x[1].replace('/{id}', ''));
  assert.equal(routesYaml.length, 7, 'api.yaml khai 7 endpoint của StockReceipt');
  const httpRoutes = [...controller.matchAll(/\[Http(?:Get|Post)\("([\w/{}]+)"\)/g)].map((x) => x[1].replace('/{id}', ''));
  assert.deepEqual([...httpRoutes].sort(), [...routesYaml].sort(), 'controller = api.yaml');
  for (const a of routesYaml.filter((x) => x !== 'SearchPaged')) assert.ok(service.includes(`/${a}`), `service thiếu /${a}`);   // SearchPaged lấy từ BaseCrudService
  assert.match(service, /extends BaseCrudService</);
  assert.match(service, /applyMutationPipe\(this\.http\.post<[^;]+?\+ '\/Create', payload\)\)/);
  assert.match(service, /applyMutationPipe\(this\.http\.post<[^;]+?\+ '\/Cancel', payload\)\)/);
  assert.equal((service.match(/applyMutationPipe/g) ?? []).length, 2, 'đúng hai lệnh ghi');
  assert.doesNotMatch(service, /\/(Edit|Delete|Export|BatchDelete|Import|Receive)\b/);
});

test('quyền: controller = Index · Detail · Create · Cancel = STOCK_RECEIPT_ROLE_ACTIONS = script sso-128; route `stock-receipt` = RouterLink; tab «Phiếu nhập» ngay sau «Tồn kho»', () => {
  const perms = [...new Set([...controller.matchAll(/AuthorizePermission\("(\w+)"\)/g)].map((x) => x[1]))].sort();
  assert.deepEqual(perms, ['Cancel', 'Create', 'Detail', 'Index']);
  assert.match(model, /STOCK_RECEIPT_ROLE_ACTIONS = \['Index', 'Detail', 'Create', 'Cancel'\] as const/);
  const sso = raw(REPO, 'scripts', 'sql', '2026-12-15_sso-128_stock-receipt.sql');
  for (const a of perms) assert.match(sso, new RegExp(`\\(N'StockReceipt', N'${a}'`), `script thiếu ${a}`);
  assert.match(sso, /stock-receipt/, 'RouterLink = stock-receipt');
  assert.match(routes, /path: 'stock-receipt',[\s\S]*?import\('\.\/stock-receipt\/stock-receipt\.component'\)\.then\(c => c\.StockReceiptComponent\)/);
  for (const c of [list, form, detail]) assert.match(c, /moduleName = 'StockReceipt'/);
  for (const c of [list, form, detail]) assert.match(c, /modulePrefix = 'stock-receipt'/);
  // A-200 (dev 2026-12-15): không còn hàng tab chung của module Kho — «Phiếu nhập kho» là mục menu phẳng; đầu trang = tiêu đề + biểu tượng của mục menu.
  assert.equal(existsSync(join(MAIN, 'stock', 'parts', 'stock-tabs.component.ts')), false, 'stock-tabs.component.ts đã xoá');
  assert.doesNotMatch(listHtml, /app-stock-tabs|g-tabs/);
  assert.doesNotMatch(list, /StockTabsComponent|stock-tabs/);
  assert.match(listHtml, /<g-header \[host\]="this" \[icon\]="'post_add'" \/>/);
});

test('danh sách: cột theo thứ tự spec; `param` của ô lọc ⊂ lệnh tìm của BE (lessons #23); chip đếm qua Count; KHÔNG Khách sạn / Excel / Lịch sử / chọn dòng', () => {
  const keys = [...list.matchAll(/\bcol\('([A-Za-z]+)'/g)].map((x) => x[1]);
  assert.deepEqual(keys, ['id', 'date', 'warehouseId', 'supplierName', 'productId', 'lineCount', 'createdUser', 'status']);
  const cmd = csProps(join(BE, 'Application', 'Command', 'StockReceiptSearchPagedCommand.cs'));
  const params = [...new Set([...list.matchAll(/find: [^\n]*?param: '(\w+)'/g)].map((x) => x[1]))];
  for (const p of params) assert.ok(cmd.includes(p), `param ${p} không có ở lệnh BE`);
  assert.deepEqual(params.sort(), ['createdUser', 'id', 'productId', 'status', 'supplierName', 'warehouseId']);
  assert.match(list, /col\('date', \{[^\n]*findDateRange\(\{ compact: true \}\)/);
  for (const p of ['dateFrom', 'dateTo']) assert.ok(cmd.includes(p), `lệnh BE thiếu ${p}`);
  assert.match(list, /initStatusChips\(\{ param: 'status', order: STATUS_ORDER, multi: false \}, \(\) => this\.statusOptions, \(p\) => this\.service\.count\(p\)\)/);
  assert.doesNotMatch(list + listHtml, /hotel|colSelect|exportBtn|importBtn|exportExcel|historyPageAction|historyRowAction|bulkActions|select-api|findSelectApi/i);
  assert.match(listHtml, /<g-header \[host\]="this"/);
  assert.match(listHtml, /<g-table-template \[host\]="this"/);
  assert.match(list, /searchPage\(\): void \{\s*this\.rangeInvalid = dateRangeInvalid\([^)]*\);\s*if \(this\.rangeInvalid\) \{[\s\S]*?return;\s*\}\s*super\.searchPage\(\);/);
  assert.match(list, /pageBtn\('add_box', this\.translate\.instant\('stock-receipt\.receive'\), \(\) => this\.openForm\(\), \{ role: this\.roleKey\.Create, primary: true, out: true \}\)/);
  assert.match(list, /rowBtn\('block'[\s\S]*?role: this\.roleKey\.Cancel[\s\S]*?STOCK_RECEIPT_STATUS\.Posted/, '«Huỷ phiếu» ở dòng: quyền Cancel + phiếu Đã nhập');
  assert.match(list, /openDetail\(el, true\)/);
  assert.match(listHtml, /@case \('warehouseId'\)[\s\S]*?warehouseText\(element\)/);
  assert.match(list, /warehouseLabel\(el\.warehouseName, el\.warehouseActive, this\.stoppedSuffix\)/, 'kho đã ngừng kèm «(đã ngừng)»');
});

test('danh sách: vừa màn 1366 không cuộn ngang — tổng bề rộng cột hiện mặc định + STT + cột tác vụ ≤ khung ~1055px; cột Trạng thái / tác vụ không khai bề rộng', () => {
  const columns = [...list.matchAll(/\bcol\('([A-Za-z]+)', \{([^\n]*)/g)].map((x) => [x[1], x[2]]);
  const hiddenAt1366 = (opts) => opts.includes('hidden: true') || /window\.innerWidth < 1700/.test(opts);
  const shown = columns.filter((x) => !hiddenAt1366(x[1]));
  assert.deepEqual(shown.map((x) => x[0]), ['id', 'date', 'warehouseId', 'supplierName', 'productId', 'status']);
  const widths = shown.filter((x) => x[0] !== 'status').map((x) => Number(/width: '(\d+)px'/.exec(x[1])?.[1] ?? Number.NaN));
  assert.ok(widths.every((w) => w > 0), 'mọi cột hiện mặc định (trừ Trạng thái) khai bề rộng');
  assert.ok(widths.reduce((a, b) => a + b, 0) + 50 + 150 + 82 <= 1055, `tổng bề rộng ${widths.reduce((a, b) => a + b, 0) + 282}`);
  assert.doesNotMatch(columns.find((x) => x[0] === 'status')[1], /width:/, 'cột Trạng thái để lõi tự tính (UL27)');
  assert.match(list, /col\('lineCount', \{[^}]*hidden: true/, '«Số dòng» ẩn mặc định');
  assert.match(list, /col\('createdUser', \{[^}]*hidden: typeof window !== 'undefined' && window\.innerWidth < 1700/);
  assert.match(list, /col\('lineCount', \{[^}]*align: 'right'/);
  assert.equal(vi.action, 'Hành động', 'cột nút ghi «Hành động»');
});

test('hộp lập phiếu: RequestIntent dùng chung — lấy mã TRƯỚC khi gọi API, khép khi settled, bỏ khi rejected; ERR-DUP chỉ «đúng lần» khi cùng mã VÀ cùng nội dung; dừng khi hộp «bỏ thay đổi» mở', () => {
  assert.match(form, /from '\.\.\/\.\.\/\.\.\/shared\/request-intent\.util'/);
  assert.match(form, /new RequestIntent\(appSessionStorage, pendingKey\(STOCK_RECEIPT_PENDING_PREFIX, this\.roleContext\.accountInfo\?\.id, this\.roleContext\.currentDepartment, 'create'\)\)/);
  const send = /private async send\(\)[\s\S]*?\n  \}/.exec(form)?.[0] ?? '';
  const iCheck = send.indexOf('this.intent.needsCheck(content)');
  const iNext = send.indexOf('this.intent.next(content)');
  const iCall = send.indexOf('this.service.createReceipt(payload)');
  assert.ok(iCheck > 0 && iNext > iCheck && iCall > iNext, 'kiểm lần chờ → lấy mã TRƯỚC → mới gọi API');
  assert.match(send, /const content = receiptFingerprint\(draft\);/);
  assert.match(send, /buildReceiptPayload\(\s*this\.form\.getRawValue\(\),/);
  assert.match(send, /if \(outcome\.settled\) this\.intent\.settle\(requestId\);\s*else if \(outcome\.rejected\) this\.intent\.reject\(requestId\);/);
  assert.match(send, /if \(outcome\.duplicate\) return this\.showDuplicate\(res, payload, ownRepeat && sameContent\);/);
  assert.match(send, /catch \(error\) \{[\s\S]*?resultUnknown[\s\S]*?throw error;/, 'mất phản hồi: báo «chưa nhận được kết quả», GIỮ lần chờ, ném tiếp để footer không đóng');
  assert.match(send, /noLinesError/);
  assert.match(form, /duplicateView\(receipt, sent, ownRepeat\)/);
  assert.match(form, /if \(change\.kind === 'account' && !sameHotel\(this\.openedHotel, this\.roleContext\.currentDepartment\)\) this\.close\(\);/);
  assert.match(form, /takeReady\(this\.data, \(\) => this\.service\.formContext\(\)\)/, 'ngữ cảnh nạp MỘT lần (hộp mở từ `data.ready`), chỉ «Thử lại» mới gọi lại');
  assert.equal((form.match(/this\.service\.formContext\(\)/g) ?? []).length, 1);
  assert.match(entry, /openWhenReady\(this\.service\.formContext\(\)/);
  assert.match(entry, /modulePrefix: 'stock-receipt', moduleName: 'StockReceipt'/);
});

test('hộp lập phiếu: thân lệnh ĐỦ trường = CreateStockReceiptCommand của BE (lessons #13); không HotelId / ngày phiếu; RequestId đủ ngắn', () => {
  const cmd = csProps(join(BE, 'Application', 'Command', 'CreateStockReceiptCommand.cs')).sort();
  assert.deepEqual(tsFields('CreateStockReceiptPayload').sort(), cmd);
  const lineCmd = csProps(join(BE, 'Application', 'Command', 'StockReceiptLineItem.cs')).sort();
  assert.deepEqual(tsFields('CreateStockReceiptLine').sort(), lineCmd);
  const build = /export function buildReceiptPayload[\s\S]*?\n\}/.exec(util)?.[0] ?? '';
  for (const f of cmd) assert.match(build, new RegExp(`\\b${f}\\b`), `buildReceiptPayload thiếu ${f}`);
  assert.doesNotMatch(build, /hotelId|\bdate\b/i);
  const cancel = csProps(join(BE, 'Application', 'Command', 'CancelStockReceiptCommand.cs')).sort();
  assert.deepEqual(tsFields('CancelStockReceiptPayload').sort(), cancel);
});

test('hộp lập phiếu: Validate = lõi (UL30 / UL31 / UL34) — bộ kiểm trên ô, nút chính [jumpToInvalid], không focus lúc mở, không «lỗi đầu tiên», không cờ attempted', () => {
  assert.match(formHtml, /<g-dialog-footer [^>]*\[jumpToInvalid\]="true"/);
  assert.match(formHtml, /\[roleEdit\]="data\.roleKey\.Create"/);
  assert.match(formHtml, /\[hideSaveNew\]="true"/);
  assert.match(formHtml, /\[saveApi\]="saveApi"/);
  assert.equal([...formHtml.matchAll(/<section class="g-fg">/g)].length, 3);
  assert.doesNotMatch(form, /\b(attempted|submitted|firstError)\b/);
  assert.doesNotMatch(formHtml, /g-note--error[^>]*\*ngIf|firstError|attempted/);
  // Mọi `g-note--error` ở hộp là lỗi KHÔNG thuộc ô nào và khai lý do.
  for (const m of formHtmlRaw.matchAll(/g-note--error/g)) {
    const before = formHtmlRaw.slice(0, m.index);
    assert.match(before.slice(before.lastIndexOf('<!--')), /^<!-- NOFIELD-OK:/, 'g-note--error cần chú thích NOFIELD-OK');
  }
  // UL31: không `.focus(` trong constructor / ngOnInit / AfterViewInit; chỉ xử lý sự kiện mới đưa con trỏ vào ô.
  for (const hook of ['constructor', 'ngOnInit', 'ngAfterViewInit']) {
    const body = new RegExp(`\\n  ${hook}\\([\\s\\S]*?\\n  \\}`).exec(form)?.[0] ?? '';
    assert.doesNotMatch(body, /focus\(|setTimeout/, `${hook} không đặt focus`);
  }
  assert.match(form, /quantity: \[|lineQuantityRule/, 'ô SL nhập từng dòng có bộ kiểm');
  assert.match(form, /\(c: AbstractControl\) => this\.pickRule\('pickId', c\)/);
  assert.match(form, /quantityMessageOfRejection\(/);
  assert.match(form, /warehouseId: \[null, \[Validators\.required\]\]/);
  assert.match(form, /Validators\.maxLength\(STOCK_RECEIPT_SUPPLIER_MAX\)/);
  assert.match(form, /Validators\.maxLength\(STOCK_RECEIPT_NOTE_MAX\)/);
});

test('hộp lập phiếu: ô tìm lọc cục bộ + Enter chọn dòng đầu + «Thêm dòng»; bảng dòng truyền trackBy theo sản phẩm; chỉ ô nhập có cột Tồn / Sau nhập; footer nêu «N sản phẩm»', () => {
  assert.match(formHtml, /\(keydown\.enter\)="pickFirst\(\$event\)"/);
  assert.match(formHtml, /\(keydown\.enter\)="addFromEnter\(\$event\)"/);
  assert.match(formHtml, /\(click\)="addLine\(\)"/);
  assert.match(formHtml, /<app-stock-receipt-lines/);
  assert.match(form, /suggestProducts\(/);
  assert.match(form, /mergeLines|mergeInto|merged/);
  assert.match(lines, /\[trackBy\]="trackBy"/);
  assert.match(lines, /readonly trackBy = \(_: number, row: ReceiptLineRow\): number => row\.productId;/);
  assert.match(lines, /<ct-money[^>]*\[allowNegative\]="true"|\[maxDecimals\]="3"/);
  assert.match(formHtml, /<span ng-left[^>]*>\{\{ summary \}\}<\/span>/);
});

test('hộp xem + huỷ: nút «Huỷ phiếu» chỉ khi Đã nhập và có Cancel; hộp xác nhận của lõi đòi lý do, nêu «Sẽ âm kho», RequestId theo ý định; xong ⇒ đóng báo đã đổi', () => {
  assert.match(detail, /get canCancel\(\): boolean \{ return isPosted\(this\.receipt\) && this\.hasRole\(this\.data\.roleKey\?\.Cancel\); \}/);
  assert.match(detail, /openConfirmWithNote\(this\.dialog, \{/);
  assert.match(detail, /confirmColor: 'warn'/);
  assert.match(detail, /noteRequired: true|noteRequired/);
  assert.match(detail, /negativeOnCancel\(receipt\.lines\)/);
  assert.match(detail, /this\.service\.cancelReceipt\(\{ requestId, id: receipt\.id, reason \}\)/);
  assert.match(detail, /new RequestIntent\(appSessionStorage, pendingKey\(STOCK_RECEIPT_PENDING_PREFIX, [^)]*`cancel:\$\{[^}]+\}`\)\)|pendingKey\(STOCK_RECEIPT_PENDING_PREFIX,[^)]*cancel:/);
  assert.match(detail, /closeDialog = \(\): void => this\.close\(this\.changed \? true : null\);/);
  assert.match(detail, /takeReady\(this\.data, \(\) => this\.service\.detail\(this\.data\.dto\.id\)\)/);
  assert.match(detail, /if \(change\.kind === 'account' && !sameHotel\(this\.openedHotel, this\.roleContext\.currentDepartment\)\) this\.close\(\);/);
  assert.match(detailHtml, /g-skeleton/);
  assert.doesNotMatch(detail + detailHtml, /saveApi|g-dialog-footer/, 'hộp xem không có nút Lưu');
});

test('DTO FE = DTO BE (đủ trường); enum trạng thái FE = BE; mã kết quả FE có ở BE', () => {
  const dto = (f) => join(BE, 'Application', 'DTO', `${f}.cs`);
  for (const [fe, be] of [['StockReceiptDTO', 'StockReceiptDTO'], ['StockReceiptLineDTO', 'StockReceiptLineDTO'], ['StockReceiptCountDTO', 'StockReceiptCountDTO'], ['StockReceiptFormContextDTO', 'StockReceiptFormContextDTO'], ['StockReceiptStockDTO', 'StockReceiptStockDTO'], ['StockReceiptNegativeDTO', 'StockReceiptNegativeProductDTO'], ['StockReceiptSaveResultDTO', 'StockReceiptSaveResultDTO']]) {
    const have = tsFields(fe);
    for (const p of csProps(dto(be))) assert.ok(have.includes(p), `${fe} thiếu ${p}`);
  }
  const detailFields = tsFields('StockReceiptDetailDTO');
  for (const p of [...csProps(dto('StockReceiptDTO')), ...csProps(dto('StockReceiptDetailDTO'))]) assert.ok(detailFields.includes(p), `StockReceiptDetailDTO thiếu ${p}`);
  for (const [fe, be] of [['StockReceiptWarehouseDTO', 'StockReceiptWarehouseOptionDTO'], ['StockReceiptProductDTO', 'StockReceiptProductOptionDTO']]) {
    const have = tsFields(fe);
    for (const p of csProps(dto(be))) assert.ok(have.includes(p), `${fe} thiếu ${p}`);
  }
  const filterFields = tsFields('StockReceiptFilterOptionDTO');
  for (const be of ['StockReceiptFilterWarehouseDTO', 'StockReceiptFilterProductDTO', 'StockReceiptFilterUserDTO']) for (const p of csProps(dto(be))) assert.ok(filterFields.includes(p), `StockReceiptFilterOptionDTO thiếu ${p} (${be})`);
  const status = csEnum(join(BE, 'Domain', 'EStockReceiptStatus.cs'), 'EStockReceiptStatus');
  assert.match(model, new RegExp(`STOCK_RECEIPT_STATUS = \\{ Posted: ${status.Posted}, Cancelled: ${status.Cancelled} \\}`));
  const rules = raw(BE, 'Application', 'StockTransferRules.cs');
  for (const c of ['CodeErrInput', 'CodeErrDay', 'CodeErrBusy', 'CodeNoSystemDate']) assert.ok(model.includes(`'${new RegExp(`${c} = "([^"]+)"`).exec(rules)[1]}'`), `mã ${c}`);
  assert.ok(raw(BE, 'Application', 'StockReceiptRules.cs').includes('FieldLines'), 'BE gắn lỗi dòng vào field Lines');
});

test('i18n: vi / en cùng khoá; đủ khoá mã dùng; nhãn trạng thái khớp BE; câu lỗi số lượng / ngày hệ thống KHỚP câu máy chủ; không mã kỹ thuật trên màn', () => {
  assert.deepEqual(leaves(en).sort(), leaves(vi).sort());
  const viKeys = new Set(leaves(vi).map((k) => `stock-receipt.${k}`));
  for (const k of usedKeys(service, util, list, listHtml, form, formHtml, detail, detailHtml, lines, entry)) assert.ok(viKeys.has(k), `thiếu khoá ${k}`);
  for (const k of ['duplicate.same', 'duplicate.check', 'duplicate.changed', 'duplicate.unknown', 'err.pickRequired', 'err.quantityPositive', 'err.quantityTooLarge', 'err.quantityScale', 'statuses.1', 'statuses.2']) assert.ok(viKeys.has(`stock-receipt.${k}`), `khoá ghép ${k}`);
  assert.deepEqual(vi.statuses, csEnumDisplay(join(BE, 'Domain', 'EStockReceiptStatus.cs')), 'nhãn trạng thái = BE');
  assert.deepEqual(vi.statuses, { 1: 'Đã nhập', 2: 'Đã huỷ' });
  const rules = raw(BE, 'Application', 'StockRules.cs');
  const tr = raw(BE, 'Application', 'StockTransferRules.cs');
  const msg = (src, name) => new RegExp(`${name} = "([^"]+)"`).exec(src)[1];
  assert.equal(vi.err.quantityPositive, msg(rules, 'MsgQuantityNotPositive'));
  assert.equal(vi.err.quantityTooLarge, msg(rules, 'MsgQuantityTooLarge'));
  assert.equal(vi.err.quantityScale, msg(rules, 'MsgQuantityScale'));
  assert.equal(vi.noSystemDate, msg(tr, 'MsgNoSystemDate'));
  for (const text of [...Object.values(vi), ...Object.values(en)].filter((t) => typeof t === 'string')) assert.doesNotMatch(text, /NA-\d|ERR-[A-Z]+|MOD-\d|\bR-\d{2}-/, 'không mã kỹ thuật trên màn');
  assert.equal(vi.empty.includes('{{'), false);
  for (const text of [vi.saved, vi.cancelled, vi.willBeNegative, vi.negativeAfter]) assert.equal(typeof text, 'string');
  assert.match(vi.saved, /\{\{no\}\}.*\{\{n\}\}.*\{\{warehouse\}\}/, 'câu thành công nêu số phiếu, số sản phẩm, kho');
});

test('số trong câu báo và ô lưới kiểu Việt Nam: câu dùng `sentenceNumber`, ô dùng `formatMoneyVi` (không `toFixed` / `toLocaleString` lẻ)', () => {
  for (const c of [util, form, detail, list, lines]) assert.doesNotMatch(c, /\.toFixed\(|\.toLocaleString\(/);
  assert.match(form, /sentenceNumber\(receipt\.lineCount\)/);
  assert.match(detail, /sentenceNumber|negativeText\(/);
});

test('hộp cũ «Nhập kho một sản phẩm» và bản mẫu đã GỠ; không tệp nào ngoài features/sample import từ sample (UL35)', () => {
  assert.equal(existsSync(join(MAIN, 'stock', 'receive')), false, 'thư mục stock/receive còn');
  assert.equal(existsSync(join(APP, 'features', 'sample', 'stock-receipt')), false, 'bản mẫu stock-receipt còn');
  const sampleRoutes = raw(APP, 'features', 'sample', 'sample.routes.ts');
  assert.doesNotMatch(sampleRoutes, /stock-receipt|StockReceiptSample/);
  for (const file of tsFiles(join(APP, 'features', 'main'))) {
    const text = readFileSync(file, 'utf8');
    assert.doesNotMatch(text, /StockReceiveFormComponent|stock-receive-form|receiveStock\(|ReceiveStockPayload|StockReceiveStockDTO/, relative(APP, file));
  }
  for (const file of tsFiles(DIR)) assert.doesNotMatch(readFileSync(file, 'utf8'), /features\/sample|\.\.\/sample\/|sample\.component/, `${relative(APP, file)} import từ sample`);
});

test('tệp mẫu HTML không còn chỗ giữ chỗ khuôn (`{{` lạc, `${`); khoá i18n không còn `{{` dang dở', () => {
  for (const html of [listHtml, formHtml, detailHtml]) {
    assert.doesNotMatch(html, /\$\{/);
    assert.equal((html.match(/\{\{/g) ?? []).length, (html.match(/\}\}/g) ?? []).length);
  }
  for (const text of leaves(vi).map((k) => k.split('.').reduce((n, p) => n[p], vi))) {
    assert.equal((String(text).match(/\{\{/g) ?? []).length, (String(text).match(/\}\}/g) ?? []).length, text);
    assert.doesNotMatch(String(text), /\$\{|scriptssql/);
  }
});

// ───────────── Review UX độc lập 2026-12-24 (dev chốt): D5 phiếu nhập kho giữ «không có Lưu và thêm mới» và nói rõ lý do ─────────────
test('D5: footer Phiếu nhập kho giữ hideSaveNew kèm chú thích SAVENEW-NA có lý do (phiếu nhiều dòng, R-12-03-24 / OQ-M12-007)', () => {
  const html = readFileSync(join(DIR, 'form', 'stock-receipt-form.component.html'), 'utf8');
  const note = html.match(/<!-- SAVENEW-NA: ([^>]*?) -->\s*\n<g-dialog-footer/);
  assert.ok(note, 'thiếu <!-- SAVENEW-NA: lý do --> ngay trước <g-dialog-footer>');
  assert.match(note[1], /nhiều dòng/i);
  assert.match(note[1], /R-12-03-24/);
  assert.match(html, /<g-dialog-footer [^>]*\[hideSaveNew\]="true"/);
});
