// =============================================================================
// partner.wiring.test.mjs — canh phần KHÔNG chạy được trong node thuần của màn Đối tác: (1) NỐI DÂY giữa component / mẫu HTML và hàm thuần; (2) quyết định dev đã chốt 2026-11-26
//   (chỉ đọc khoá cả XUẤT; không tra cứu mã số thuế; hàng loạt; M1–M4); (3) HỢP ĐỒNG với BE (đường dẫn endpoint của service ↔ PartnerController; khoá payload ↔ lệnh C#; tham số lọc ↔ lệnh tìm);
//   (4) route `partner` và i18n (mọi khoá `partner.*` mà mã dùng có ở vi.json; vi / en cùng bộ khoá).
//   Giới hạn nói thẳng: kiểm CHUỖI mã nguồn, KHÔNG dựng component / hộp / gọi BE; hình dạng trên trình duyệt: CHƯA kiểm.
//   Đột biến thử trên BẢN SAO (không sửa mã thật): đặt `PARTNER_WIRING_DIR` (thư mục module) và `PARTNER_WIRING_ROUTES` (main.routes.ts) trỏ tới bản sao đã bị phá.
//   Chạy: `npm run check:unit` (thuộc chuỗi `npm run check`) hoặc `node --test scripts/tests/partner.wiring.test.mjs`.
// =============================================================================

import test from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync, readdirSync, statSync } from 'node:fs';
import { join } from 'node:path';
import { APP, ROOT } from './_ts-loader.mjs';

const DIR = process.env.PARTNER_WIRING_DIR || join(APP, 'features', 'main', 'partner');
const ROUTES_FILE = process.env.PARTNER_WIRING_ROUTES || join(APP, 'features', 'main', 'main.routes.ts');
const BE = join(ROOT, '..', 'BE', 'Modules', 'App.Modules.PMS');
const readRaw = (...p) => readFileSync(join(DIR, ...p), 'utf8');
// Bỏ chú thích khối, chú thích dòng và `<!-- -->` để chỉ soi MÃ.
const code = (text) => text.replace(/<!--[\s\S]*?-->/g, '').replace(/\/\*[\s\S]*?\*\//g, '').replace(/^\s*\/\/.*$/gm, '').replace(/\s\/\/.*$/gm, '');
const read = (...p) => code(readRaw(...p));
const be = (...p) => code(readFileSync(join(BE, ...p), 'utf8'));

const list = read('partner.component.ts');
const listHtml = read('partner.component.html');
const edit = read('edit', 'partner-edit.component.ts');
const editHtml = read('edit', 'partner-edit.component.html');
const dup = read('duplicate', 'partner-duplicate.component.ts');
const dupHtml = read('duplicate', 'partner-duplicate.component.html');
const service = read('partner.service.ts');
const model = read('partner.model.ts');
const util = read('partner.util.ts');

const leaves = (obj, prefix = '') => Object.entries(obj).flatMap(([k, v]) => (v !== null && typeof v === 'object' ? leaves(v, `${prefix}${k}.`) : [`${prefix}${k}`])).sort();
const i18n = (lang) => JSON.parse(readFileSync(join(DIR, 'i18n', `${lang}.json`), 'utf8'));
/** Thân hàm / getter từ `signature` tới dòng đóng `}` thụt lề `indent` đầu tiên. */
const bodyOf = (text, signature, indent) => new RegExp(`${signature}[\\s\\S]*?\\n${indent}\\}`).exec(text)?.[0] ?? '';
const camel = (s) => s[0].toLowerCase() + s.slice(1);
/** Tên thuộc tính public (camelCase) của một lớp lệnh C#. */
const csProps = (text) => [...text.matchAll(/public\s+(?!class\b)[\w?<>]+\s+(\w+)\s*(?:\{|\r?\n\s*\{)/g)].map((m) => camel(m[1])).sort();

test('Cột theo screens.yaml: ô chọn → STT → Khách sạn → Nhóm → Mã/MST → Tên → Điện thoại → Email → Trạng thái; Địa chỉ, Ngày tạo, Ngày sửa ẩn; cỡ trang 50', () => {
  const order = ['colSelect()', 'colStt()', "col('hotelName'", "col('partnerGroupName'", "col('code'", "col('name'", "col('phone'", "col('email'", "col('status'", "col('address'", "col('createdDate'", "col('updatedDate'", 'colAction()'].map((x) => list.indexOf(x));
  assert.ok(order.every((v, i) => v >= 0 && (i === 0 || v > order[i - 1])), order.join(','));
  for (const hidden of ['address', 'createdDate', 'updatedDate']) assert.match(list, new RegExp(`col\\('${hidden}', \\{[^}]*hidden: true`));
  assert.doesNotMatch(/col\('partnerGroupName'[^\n]*/.exec(list)[0], /find:/, 'cột Nhóm KHÔNG có ô lọc (R-03-02-31)');
  assert.match(list, /col\('hotelName', \{[^}]*sortable: false[^}]*find: findSelectApi\(PARTNER_HOTEL_FILTER_API, \{ param: PARTNER_HOTEL_PARAM \}\)/);
  assert.match(list, /suffixText: \{ field: 'defaultTag', color: 'muted' \}/);
  assert.match(list, /protected override get defaultPageSize\(\): number \{ return PARTNER_PAGE_SIZE; \}/);
  assert.match(model, /export const PARTNER_PAGE_SIZE = 50;/);
  assert.match(list, /initStatusChips\(\{ param: 'status', boolParam: true, multi: false \}/);
});

test('Ô «Mã / MST» hai dòng: [content] nối đúng, nhánh so khoá cột `code` (ô lưới — KHÔNG hậu tố _find), ô khác vẫn vẽ g-cell', () => {
  assert.match(listHtml, /\[content\]="cellTpl"/);
  assert.match(listHtml, /<g-cell \[col\]="col" \[value\]="element\[col\.field \?\? col\.key\]"/);
  assert.match(listHtml, /@if \(col\.key === 'code' && element\.taxCode\) \{[\s\S]*?\{\{ element\.taxCode \}\}/);
  assert.match(list, /col\('code', \{ label: 'partner\.codeTaxColumn'/);
});

test('CHẾ ĐỘ CHỈ ĐỌC khoá Thêm · XUẤT · Nhập · Sửa · mọi mục hàng loạt; từng đường ghi / xuất có chốt readOnly', () => {
  assert.match(list, /get readOnly\(\): boolean \{\s*return this\.readOnlyReason !== null;/);
  assert.match(list, /return readOnlyReasonOf\(this\.checkingRoleHotel, this\.loadedHotelId, this\.filterHotelId, this\.currentHotelId\);/);
  const pageActions = bodyOf(list, 'get pageActions\\(\\) \\{', '  ');
  assert.match(pageActions, /const reason = this\.readOnlyReason;[\s\S]*this\.translate\.instant\(readOnlyHintKey\(reason\)\)/, 'tooltip theo đúng lý do');
  assert.equal([...pageActions.matchAll(/tooltip: why/g)].length, 3);
  for (const item of ['addBtn(', 'exportBtn(', 'importBtn(']) {
    const line = pageActions.split('\n').find((l) => l.includes(item)) ?? '';
    assert.match(line, /disabled: readOnly/, `${item} phải khoá khi chỉ đọc`);
  }
  assert.match(bodyOf(list, 'get rowActions\\(\\) \\{', '  '), /show: \(\) => !this\.readOnly/);
  const bulk = bodyOf(list, 'get bulkActions\\(\\) \\{', '  ');
  for (const item of ['exportSelectedBulk(', "bulkBtn('toggle_on'", "bulkBtn('toggle_off'", 'deleteBulk(']) {
    const line = bulk.split('\n').find((l) => l.includes(item)) ?? '';
    assert.match(line, /disabled \}/, `${item} phải mang disabled`);
  }
  for (const sig of ['openEditDialogLocal\\(data: PartnerDTO \\| null\\)', 'exportList\\(\\)', 'openImport\\(\\)', 'exportChecked\\(\\)', 'bulkActivate\\(\\)', 'bulkDeactivate\\(\\)', 'async bulkDeleteChecked\\(\\)']) {
    assert.match(bodyOf(list, `  ${sig} \\{`, '  '), /this\.readOnly/, sig);
  }
  assert.ok(!/this\.(exportExcel|openImportDialog|exportSelected)\(\), this\.roleKey/.test(list), 'nút không được gọi thẳng hàm lõi bỏ qua chốt chỉ đọc');
  assert.match(listHtml, /@if \(viewingOtherHotel\) \{[\s\S]*?partner\.readOnlyBanner' \| translate: \{ name: viewedHotelName \}/);
});

test('Chỉ đọc theo LƯỢT TẢI: ghi khách sạn lúc gửi, chốt khi dữ liệu về, dải nhãn / hộp / dải mặc định theo khách sạn đã tải', () => {
  assert.match(bodyOf(list, 'override searchPageApi\\(\\): Observable<any> \\{', '  '), /this\.requestedHotelId = this\.filterHotelId;\s*return super\.searchPageApi\(\);/);
  const after = bodyOf(list, 'override afterLoadData\\(\\): void \\{', '  ');
  assert.match(after, /^[^\n]*\n\s*this\.loadedHotelId = this\.requestedHotelId;[\s\S]*this\.loadDefaultStatus\(\)/, 'chốt khách sạn TRƯỚC khi hỏi trạng thái mặc định');
  assert.equal([...list.matchAll(/this\.loadedHotelId = /g)].length, 2, 'chỉ hai nơi đổi: chốt khi tải xong, xoá khi khách sạn của vai trò đổi');
  assert.match(list, /private loadedHotelId: LoadedHotel = undefined;/);
  assert.match(bodyOf(list, 'get viewedHotelId\\(\\): number \\| null \\{', '  '), /return this\.loadedHotelId \?\? null;/);
  assert.match(bodyOf(list, 'get filterHotelId\\(\\): number \\| null \\{', '  '), /hotelIdFromFilter\(this\.params\[PARTNER_HOTEL_PARAM\]\)/);
  assert.match(list, /return isOtherHotelOnScreen\(this\.loadedHotelId, this\.currentHotelId\);/);
  assert.match(list, /return this\.loadedHotelId !== undefined && isDefaultWarningVisible\(this\.defaultStatus, this\.viewedHotelId\);/);
});

test('Ngữ cảnh đổi: khoá trong lúc hỏi lại khách sạn của vai trò, KHÔNG suy từ loại sự kiện, chỉ tải lại lưới khi khách sạn đổi; lượt hỏi cũ bị huỷ', () => {
  assert.match(bodyOf(list, 'protected override onContextChanged\\(\\): void \\{', '  '), /this\.checkingRoleHotel = true;\s*this\.loadHotels\(true\);/);
  assert.ok(!/change\.kind|\bContextChange\b/.test(list));
  const load = bodyOf(list, 'private loadHotels\\(recheck = false\\): void \\{', '  ');
  assert.match(load, /this\.hotelsSub\?\.unsubscribe\(\);\s*this\.hotelsSub = this\.service\.searchHotels\(\)/);
  assert.match(load, /this\.applyRoleHotel\(currentHotelIdOf\(payload\), recheck\);/);
  assert.match(load, /error: \(\) => \{ this\.hotelOptions = null; this\.applyRoleHotel\(null, recheck\); \}/);
  const apply = bodyOf(list, 'private applyRoleHotel\\(hotelId: number \\| null, recheck: boolean\\): void \\{', '  ');
  assert.match(apply, /const reload = recheck && needsGridReload\(this\.knownRoleHotelId, hotelId\);\s*this\.currentHotelId = hotelId;\s*this\.knownRoleHotelId = hotelId;\s*this\.checkingRoleHotel = false;/);
  assert.match(apply, /if \(reload\) \{\s*this\.loadedHotelId = undefined;\s*this\.defaultStatus = null;\s*this\.search\(\);\s*\}/);
  assert.equal([...list.matchAll(/this\.search\(\)/g)].length, 1);
});

test('Dải thiếu đối tác mặc định: hỏi lại sau mỗi lượt tải, hiện qua showDefaultWarning, liên kết tạo ẩn khi chỉ đọc / không có quyền', () => {
  const after = bodyOf(list, 'override afterLoadData\\(\\): void \\{', '  ');
  assert.match(after, /withDefaultTag\(this\.listData/);
  assert.match(after, /this\.loadDefaultStatus\(\)/);
  assert.match(list, /this\.service\.getDefaultStatus\(requested\)/);
  assert.match(listHtml, /@if \(showDefaultWarning\) \{[\s\S]*?partner\.defaultMissing[\s\S]*?@if \(!readOnly && hasRole\(roleKey\.Edit\)\) \{[\s\S]*?openEditDialogLocal\(null\)/);
});

test('Lưu hai bước: saveApi → saveWithDuplicateGate với payload đủ trường; M4 không đóng bằng Esc / nền; nút đúng theo Thêm / Sửa', () => {
  assert.match(edit, /buildWritePayload\(this\.form\.getRawValue\(\), this\.data\?\.viewedHotelId \?\? null, isEdit\)/);
  assert.match(edit, /saveWithDuplicateGate\(\{/);
  assert.match(edit, /const command = \{ \.\.\.payload, confirmWarnings \};/);
  assert.match(edit, /isEdit \? this\.service\.edit\(command\) : this\.service\.create\(command\)/);
  assert.match(edit, /this\.service\.findDuplicates\(buildDuplicateQuery\(payload\)\)/);
  assert.match(edit, /if \(outcome\.kind === 'use-existing'\) this\.close\(\);/);
  assert.match(edit, /disableClose: true/);
  assert.ok(!/confirmWarnings:\s*true/.test(edit), 'không đường nào tự gắn xác nhận');
  assert.match(dupHtml, /@if \(data\.isEdit\) \{[\s\S]*?choose\('back'\)[\s\S]*?choose\('confirm'\)[\s\S]*?\} @else \{[\s\S]*?choose\('use-existing'\)[\s\S]*?choose\('confirm'\)/);
  assert.match(dup, /readonly back = \(\): void => this\.choose\('back'\);/);
  for (const flag of ['matchName', 'matchTaxCode', 'matchPhone']) assert.match(dupHtml, new RegExp(`\\[class\\.g-text--strong\\]="row\\.${flag}"`));
});

test('Hộp: Nhóm là ô ĐẦU TIÊN; email có validator; đối tác mặc định khoá Trạng thái + ẩn Xoá; xoá đếm trước; cảnh báo dưới ô nối đúng', () => {
  const fields = ['ct-select-for-api', 'controlOptions.code', 'controlOptions.name', 'controlOptions.taxCode', 'controlOptions.phone', 'controlOptions.email', 'controlOptions.address', 'controlOptions.status'].map((x) => editHtml.indexOf(x));
  assert.ok(fields.every((v, i) => v >= 0 && (i === 0 || v > fields[i - 1])), fields.join(','));
  assert.match(edit, /this\.emailShape\(c\)/);
  assert.match(edit, /emailRuleBroken\(control\.value, this\.data\?\.dto\?\.email, isValidEmail\)/);
  assert.match(edit, /status: \[true\]/);
  assert.match(bodyOf(edit, 'private applyDefaultLock\\(\\): void \\{', '  '), /this\.isDefaultRecord\) this\.form\.get\('status'\)\?\.disable/);
  assert.match(editHtml, /\[roleDelete\]="isDefaultRecord \? '' : data\.roleKey\.Delete"/);
  assert.match(editHtml, /\[beforeDelete\]="checkDelete"/);
  assert.match(edit, /this\.refConfirm\.deleteGate\(\{ countApi: \(\) => this\.service\.countReferences\(id\), blockedKey: 'partner\.deleteBlocked' \}\)/);
  assert.match(editHtml, /\[note\]="softWarnings\.taxCode" noteMode="warn"/);
  assert.match(editHtml, /\[note\]="softWarnings\.address" noteMode="warn"/);
  assert.match(editHtml, /\[note\]="emailNote" noteMode="warn"/);
  assert.match(editHtml, /\[errorText\]="groupError"/);
  assert.match(editHtml, /\[selectedLabel\]="selectedGroupLabel"/);
  assert.match(editHtml, /@if \(showNoGroupNote\)/);
});

test('Xoá hàng loạt đếm trước; đối tác không có đường tra cứu mã số thuế (R-03-02-36)', () => {
  assert.match(list, /countApi: \(rows\) => this\.service\.countReferencesBatch\(rows\)/);
  assert.match(list, /i18nPrefix: 'partner\.confirm\.deleteBulk'/);
  assert.match(list, /proceed: \(\) => this\.bulkDelete\(\)/);
  assert.ok(!/deleteBulk\(\(\) => this\.bulkDelete\(\)/.test(list));
  assert.ok(!/lookup|taxLookup|suffixIcon="search"/i.test(service + edit + editHtml + util), 'không nút / lời gọi tra cứu mã số thuế');
});

test('HỢP ĐỒNG endpoint: mọi đường dẫn service gọi riêng có ở PartnerController với đúng động từ', () => {
  const controller = be('Controllers', 'PartnerController.cs');
  const routes = new Map([...controller.matchAll(/\[Http(Get|Post|Put|Delete)\("(\w+)[^"]*"\)\]/g)].map((m) => [m[2], m[1].toLowerCase()]));
  assert.equal(routes.size, 18);
  const expected = { Count: 'get', SearchHotels: 'get', GetDefaultStatus: 'get', SearchGroups: 'get', FindDuplicates: 'post', CountReferences: 'get', CountReferencesBatch: 'post', BatchActivate: 'post', BatchDeactivate: 'post' };
  for (const [name, verb] of Object.entries(expected)) {
    assert.equal(routes.get(name), verb, name);
    assert.match(service, new RegExp(`/${name}\\b`), `service phải gọi ${name}`);
  }
  assert.match(service, /serverAPI \+ '\/api\/main\/Partner'/);
  assert.match(controller, /\[Route\("api\/main\/\[controller\]"\)\]/);
  assert.match(model, /PARTNER_HOTEL_FILTER_API = 'api\/main\/Partner\/SearchHotels';/);
});

test('HỢP ĐỒNG dữ liệu: khoá payload ghi = thuộc tính EditPartnerCommand; tham số lọc cột có ở PartnerSearchPagedCommand; khoá cảnh báo + độ dài khớp', () => {
  const editProps = csProps(be('Application', 'Command', 'EditPartnerCommand.cs'));
  const iface = /export interface PartnerWritePayload \{([\s\S]*?)\n\}/.exec(util)[1];
  assert.deepEqual([...iface.matchAll(/^\s*(\w+)\??:/gm)].map((m) => m[1]).sort(), editProps);
  const search = csProps(be('Application', 'Command', 'PartnerSearchPagedCommand.cs'));
  for (const p of ['hotelId', 'code', 'name', 'phone', 'email', 'address', 'status']) assert.ok(search.includes(p), `thiếu tham số lọc ${p}`);
  assert.match(be('Application', 'PartnerService.cs'), /nameof\(CreatePartnerCommand\.ConfirmWarnings\)/);
  const create = be('Application', 'Command', 'CreatePartnerCommand.cs');
  for (const [field, max] of Object.entries({ Code: 50, Name: 200, TaxCode: 20, Phone: 20, Email: 100, Address: 200 })) {
    assert.match(create, new RegExp(`MaxLength\\(${max},[^\\n]*\\]\\s*public string\\??\\s+${field}\\b`), field);
    assert.match(model, new RegExp(`\\b${camel(field)}: ${max}\\b`), field);
  }
  assert.match(be('Application', 'PartnerRules.cs'), /DefaultCode = "KHACH_LE";/);
  assert.match(model, /PARTNER_DEFAULT_CODE = 'KHACH_LE';/);
});

test('Route `partner` nối đúng component', () => {
  const routes = code(readFileSync(ROUTES_FILE, 'utf8'));
  assert.match(routes, /path: 'partner',\s*loadComponent: \(\) => import\('\.\/partner\/partner\.component'\)\.then\(c => c\.PartnerComponent\)/);
});

test('i18n: vi / en cùng bộ khoá; mọi khoá `partner.*` mã dùng đều có; khoá cột / ô / hộp đếm-trước / hộp lõi đủ', () => {
  const vi = leaves(i18n('vi'));
  assert.deepEqual(leaves(i18n('en')), vi);
  const has = new Set(vi);
  const files = [];
  const walk = (dir) => readdirSync(dir).forEach((n) => { const p = join(dir, n); if (statSync(p).isDirectory()) walk(p); else if (/\.(ts|html)$/.test(n)) files.push(code(readFileSync(p, 'utf8'))); });
  walk(DIR);
  const used = new Set(files.flatMap((t) => [...t.matchAll(/['"](partner\.[\w.-]+)['"]/g)].map((m) => m[1])));
  assert.ok(used.size > 25, `quét được quá ít khoá: ${used.size}`);
  for (const key of used) {
    if (key === 'partner.confirm.deleteBulk') continue;   // tiền tố của hộp đếm-trước
    assert.ok(has.has(key), `thiếu khoá ${key}`);
  }
  const required = ['hotelName', 'partnerGroupName', 'partnerGroupId', 'code', 'name', 'taxCode', 'phone', 'email', 'address', 'status', 'createdDate', 'updatedDate', 'title', 'title-l', 'modal-create', 'modal-edit',
    'bulkDeleteTitle', 'bulkDeleteMessage', 'helpTitle', 'helpBody', 'confirm.deleteBulk.title', 'confirm.deleteBulk.summary', 'confirm.deleteBulk.line', 'confirm.deleteBulk.ok', 'confirm.deleteBulk.cancel'];
  for (const k of required) assert.ok(has.has(`partner.${k}`), `thiếu partner.${k}`);
});
