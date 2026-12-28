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

test('Cột theo screens.yaml: ô chọn → STT → Nhóm → Mã/MST → Tên → Điện thoại → Email → Trạng thái; Địa chỉ, Ngày tạo, Ngày sửa ẩn; cỡ trang 50', () => {
  const order = ['colSelect()', 'colStt()', "col('partnerGroupName'", "col('code'", "col('name'", "col('status'", "col('phone'", "col('email'", "col('address'", "col('createdDate'", "col('updatedDate'", 'colAction()'].map((x) => list.indexOf(x));
  assert.ok(order.every((v, i) => v >= 0 && (i === 0 || v > order[i - 1])), order.join(','));
  for (const hidden of ['address', 'createdDate', 'updatedDate']) assert.match(list, new RegExp(`col\\('${hidden}', \\{[^}]*hidden: true`));
  assert.doesNotMatch(/col\('partnerGroupName'[^\n]*/.exec(list)[0], /find:/, 'cột Nhóm KHÔNG có ô lọc (R-03-02-31)');
  assert.ok(!/col\('hotelName'|findSelectApi|HOTEL_FILTER_API|viewingOtherHotel|viewedHotel|filterHotelId/.test(list + listHtml + model), 'một vai trò = một khách sạn: không cột / ô lọc / đường xem khách sạn khác');
  assert.match(bodyOf(list, 'override initSettings\\(\\)', '  '), /super\.initSettings\(\);\s*delete \(this\.params as unknown as Record<string, unknown>\)\[PARTNER_HOTEL_PARAM\];\s*this\.columnConfigs = this\.columnConfigs\.filter\(\(c\) => c\.key !== 'hotelName'\);/);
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
  assert.match(list, /return readOnlyReasonOf\(this\.checkingRoleHotel, this\.gridLoaded\);/);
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
  for (const sig of ['openEditDialogLocal\\(data: PartnerDTO \\| null\\)', 'exportList\\(\\)', 'openImport\\(\\)', 'exportChecked\\(\\)', 'bulkActivate\\(\\)', 'async bulkDeactivate\\(\\)', 'async bulkDeleteChecked\\(\\)']) {
    assert.match(bodyOf(list, `  ${sig} \\{`, '  '), /this\.readOnly/, sig);
  }
  assert.ok(!/this\.(exportExcel|openImportDialog|exportSelected)\(\), this\.roleKey/.test(list), 'nút không được gọi thẳng hàm lõi bỏ qua chốt chỉ đọc');
});

test('Chốt theo lượt tải: chỉ lượt thành công mới mở khoá, rồi hỏi trạng thái đối tác mặc định', () => {
  const after = bodyOf(list, 'override afterLoadData\\(\\): void \\{', '  ');
  assert.match(after, /^[^\n]*\n\s*this\.gridLoaded = true;[\s\S]*this\.loadDefaultStatus\(\)/);
  assert.equal([...list.matchAll(/this\.gridLoaded = /g)].length, 2, 'chỉ hai nơi đổi: tải xong, khách sạn của vai trò đổi');
  assert.match(list, /private gridLoaded = false;/);
  assert.match(list, /return this\.gridLoaded && isDefaultWarningVisible\(this\.defaultStatus, null\);/);
});

test('Ngữ cảnh đổi: khoá trong lúc hỏi lại khách sạn của vai trò (MỌI sự kiện), chỉ tải lại lưới khi khách sạn đổi; lượt hỏi cũ bị huỷ; đơn vị đổi ⇒ tăng lượt + bỏ chọn (A-140 C7)', () => {
  const ctx = bodyOf(list, 'protected override onContextChanged\\(change\\?: ContextChange\\): void \\{', '  ');
  assert.match(ctx, /this\.checkingRoleHotel = true;\s*this\.loadHotels\(true\);\s*\}$/, 'hỏi lại khách sạn của vai trò cho MỌI sự kiện (không suy từ loại sự kiện)');
  assert.match(ctx, /if \(change\?\.kind === 'account' && department !== this\.loadedDepartment\) \{\s*this\.loadedDepartment = department;\s*this\.hotelTurn\+\+;\s*this\.selection\.clear\(\);\s*\}/);
  const load = bodyOf(list, 'private loadHotels\\(recheck = false\\): void \\{', '  ');
  assert.match(load, /this\.hotelsSub\?\.unsubscribe\(\);\s*this\.hotelsSub = this\.service\.searchHotels\(\)/);
  assert.match(load, /this\.applyRoleHotel\(currentHotelIdOf\(payload\), recheck\);/);
  assert.match(load, /error: \(\) => this\.applyRoleHotel\(null, recheck\)/);
  const apply = bodyOf(list, 'private applyRoleHotel\\(hotelId: number \\| null, recheck: boolean\\): void \\{', '  ');
  assert.match(apply, /const reload = recheck && needsGridReload\(this\.knownRoleHotelId, hotelId\);\s*this\.knownRoleHotelId = hotelId;\s*this\.checkingRoleHotel = false;/);
  assert.match(apply, /if \(reload\) \{\s*this\.gridLoaded = false;\s*this\.defaultStatus = null;\s*this\.search\(\);\s*\}/);
  assert.equal([...list.matchAll(/this\.search\(\)/g)].length, 1);
});

test('Dải thiếu đối tác mặc định: hỏi lại sau mỗi lượt tải, hiện qua showDefaultWarning, liên kết tạo ẩn khi chỉ đọc / không có quyền', () => {
  const after = bodyOf(list, 'override afterLoadData\\(\\): void \\{', '  ');
  assert.match(after, /withDefaultTag\(this\.listData/);
  assert.match(after, /this\.loadDefaultStatus\(\)/);
  assert.match(list, /this\.service\.getDefaultStatus\(null\)/);
  assert.match(listHtml, /@if \(showDefaultWarning\) \{[\s\S]*?partner\.defaultMissing[\s\S]*?@if \(!readOnly && hasRole\(roleKey\.Edit\)\) \{[\s\S]*?openEditDialogLocal\(null\)/);
});

test('Lưu hai bước: saveApi → saveWithDuplicateGate với payload đủ trường; M4 không đóng bằng Esc / nền; nút đúng theo Thêm / Sửa', () => {
  assert.match(edit, /buildWritePayload\(this\.form\.getRawValue\(\), null, isEdit\)/);
  assert.match(edit, /saveWithDuplicateGate<unknown>\(\{/);
  assert.match(edit, /const command = \{ \.\.\.payload, confirmWarnings \};/);
  assert.match(edit, /isEdit \? this\.service\.edit\(withEditStamp\(command, this\.data\?\.dto\)\) : this\.service\.create\(command\)/);   // A-140 C2: Sửa mang mốc đọc LÚC GỬI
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
  assert.match(list, /countApi: \(rows\) => this\.service\.countReferencesBatch\(rows\)\.pipe\(takeWhile\(\(\) => turn === this\.hotelTurn\)\)/);
  assert.match(list, /i18nPrefix: 'partner\.confirm\.deleteBulk'/);
  assert.match(list, /proceed: \(\) => \{ if \(turn === this\.hotelTurn\) this\.bulkDelete\(\); \}/);
  assert.ok(!/deleteBulk\(\(\) => this\.bulkDelete\(\)/.test(list));
  assert.ok(!/lookup|taxLookup|suffixIcon="search"/i.test(service + edit + editHtml + util), 'không nút / lời gọi tra cứu mã số thuế');
});

test('A-140 / A-141 đổi khách sạn: lô ghi đi qua sameTurn (báo partner.hotelChanged, nguồn rỗng); hộp chặn Lưu / Xoá khi hotelChanged; cột Trạng thái không đặt độ rộng tay', () => {
  assert.match(list, /private sameTurn<R>\(turn: number, call: \(\) => Observable<R>\): Observable<R> \{\s*if \(turn === this\.hotelTurn\) return call\(\);\s*this\.gSnack\.warn\(\{ title: this\.translate\.instant\('partner\.hotelChanged'\) \}\);\s*return EMPTY;\s*\}/);
  assert.match(list, /super\.confirmBulk\(label, dialogData, \(ids, note\) => this\.sameTurn\(turn, \(\) => apiCall\(ids, note\)\)\)/);
  assert.match(list, /\(rows\) => this\.sameTurn\(turn, \(\) => this\.service\.batchActivate\(rows\)\)/);
  assert.match(list, /proceed: \(track\) => \{ this\.runBulk\(label, ids, \(rows\) => this\.sameTurn\(turn, \(\) => track\(this\.service\.batchDeactivate\(rows\)\)\)\);/);
  assert.match(list, /col\('status', \{ cell: cellBoolPillPreset\('inUse', 'success', 'muted'\), find: findBool\(\) \}\)/, 'cột Trạng thái dùng độ rộng chuẩn, chữ «Sử dụng / Ngừng sử dụng» (D13 2026-12-24: pill của lõi, cùng bộ chữ với Hotel / các danh mục khác)');
  assert.ok(!/col\('name', \{[^}]*(width|wrap):/.test(list), 'cột Tên không width / wrap (S9 2026-12-24)');
  assert.match(edit, /if \(change\.kind === 'account' && !sameHotel\(this\.openedDepartment, this\.roleContext\.currentDepartment\)\) this\.hotelChanged = true;/);
  assert.match(bodyOf(edit, 'override saveApi = \\(isEdit: boolean\\): any => \\{', '  '), /^[^\n]*\n\s*if \(this\.hotelChanged\) return this\.hotelChangedResult\(\);/);
  assert.match(edit, /send: async \(confirmWarnings\) => \{\s*if \(this\.hotelChanged\) return this\.hotelChangedResult\(\);/, 'đổi khách sạn trong lúc hỏi M4 ⇒ không gửi lần hai');
  assert.match(edit, /override deleteApi = \(done: \(res: any\) => void\): void => \{\s*if \(this\.hotelChanged\) \{ this\.gSnack\.warn/);
  assert.match(bodyOf(edit, 'checkDelete = async \\(\\): Promise<DeleteGateResult> => \\{', '  '), /if \(this\.hotelChanged\) return \{ ok: false, message: this\.hotelChangedResult\(\)\.message \};/);
  assert.match(edit, /this\.translate\.instant\('partner\.hotelChanged'\)/);
});

test('A-140 C2 khoá lạc quan: Sửa gửi mốc, ERR-STATE ⇒ nạp lại không đóng hộp; BE lệnh có [Required] ExpectedUpdatedDate + UpdatedDate là concurrency token', () => {
  assert.match(edit, /if \(outcome\.kind === 'response'\) return isEdit && isStaleReply\(this\.responseAdapter\.mutation\(outcome\.response\)\) \? this\.reloadAfterStale\(outcome\.response\) : outcome\.response;/);
  assert.match(bodyOf(edit, 'private async reloadAfterStale\\(res: unknown\\): Promise<null> \\{', '  '), /this\.gSnack\.warn[\s\S]*?await this\.reloadDetailAfterCreate\(\);[\s\S]*?return null;/);
  assert.match(be('Application', 'Command', 'EditPartnerCommand.cs'), /\[Required\(ErrorMessage = CatalogEditStamp\.ExpectedRequiredMessage\)\]\s*public DateTime\? ExpectedUpdatedDate \{ get; set; \}/);
  assert.match(be('Persistence', 'Configurations', 'PartnerConfiguration.cs'), /builder\.Property\(x => x\.UpdatedDate\)\.IsConcurrencyToken\(\);/);
  assert.ok(!/expectedUpdatedDate/.test(bodyOf(util, 'export function buildWritePayload\\(', '')), 'buildWritePayload KHÔNG chụp mốc (hộp gắn lúc gửi)');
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
    if (['partner.confirm.deleteBulk', 'partner.confirm.deactivate', 'partner.confirm.deactivateBulk'].includes(key)) continue;   // tiền tố của hộp đếm-trước (đủ hậu tố: catalog-open-usage.test.mjs)
    assert.ok(has.has(key), `thiếu khoá ${key}`);
  }
  const required = ['hotelName', 'partnerGroupName', 'partnerGroupId', 'code', 'name', 'taxCode', 'phone', 'email', 'address', 'status', 'createdDate', 'updatedDate', 'title', 'title-l', 'modal-create', 'modal-edit',
    'bulkDeleteTitle', 'bulkDeleteMessage', 'helpTitle', 'helpBody', 'confirm.deleteBulk.title', 'confirm.deleteBulk.summary', 'confirm.deleteBulk.line', 'confirm.deleteBulk.ok', 'confirm.deleteBulk.cancel'];
  for (const k of required) assert.ok(has.has(`partner.${k}`), `thiếu partner.${k}`);
});

test('Ngừng sử dụng hỏi khi còn đơn ĐANG MỞ (R-03-02-38, A-241): hàng loạt đếm phần đang mở, luôn kèm câu xác nhận thường; hộp Sửa chỉ hỏi khi TẮT công tắc của đối tác đang dùng, không đếm được / huỷ ⇒ không ghi', () => {
  const deactivate = bodyOf(list, '  async bulkDeactivate\\(\\) \\{', '  ');
  assert.match(deactivate, /countApi: \(rows\) => this\.service\.countReferencesBatch\(rows\)\.pipe\(takeWhile\(\(\) => turn === this\.hotelTurn\), map\(onlyOpenUsage\)\),\s*i18nPrefix: 'partner\.confirm\.deactivateBulk',\s*extraLines: \[this\.translate\.instant\('partner\.bulkDeactivateConfirm', \{ n: ids\.length \}\)\]/);
  assert.equal([...deactivate.matchAll(/batchDeactivate/g)].length, 1, 'chỉ ghi qua proceed');
  const ask = edit.indexOf('if (isEdit && this.data?.dto?.status === true && payload.status === false) {');
  assert.ok(ask > 0, 'chỉ hỏi khi đối tác ĐANG dùng chuyển sang Ngừng');
  assert.match(edit.slice(ask), /countApi: \(\) => this\.service\.countReferences\(id\)\.pipe\(map\(onlyOpenUsage\)\),\s*i18nPrefix: 'partner\.confirm\.deactivate'[\s\S]{0,260}?if \(gate\.outcome === 'failed'\) return this\.errorResult\(gate\.message\);\s*if \(gate\.outcome === 'cancelled'\) return null;/);
  assert.ok(edit.indexOf('saveWithDuplicateGate<unknown>({') > ask, 'hỏi TRƯỚC khi đi vào bước lưu');
});
