// =============================================================================
// customer.wiring.test.mjs — canh phần KHÔNG chạy được trong node thuần của module Khách hàng: (1) NỐI DÂY giữa component / mẫu HTML và hàm thuần; (2) DEV CHỐT 2026-11-26 (không xoá hàng loạt,
// không chip; Ẩn danh hoá / Sao chép / Gộp có từ đợt 2 A-121 — canh ở customer-ops.test.mjs); (3) dữ liệu cá nhân không lên URL / console / storage; (4) quyền fail-closed + không gọi API khi thiếu Index; (5) HỢP ĐỒNG với BE
// (endpoint + động từ ↔ CustomerController; khoá payload ↔ lệnh C#; tham số lọc ↔ lệnh tìm; khoá danh mục ↔ lõi); (6) route và i18n.
// Giới hạn nói thẳng: kiểm CHUỖI mã nguồn, KHÔNG dựng component / hộp / gọi BE; hình dạng trên trình duyệt: CHƯA kiểm.
// Đột biến thử trên BẢN SAO (không sửa mã thật): đặt `CUSTOMER_WIRING_DIR` (thư mục module) và `CUSTOMER_WIRING_ROUTES` (main.routes.ts) trỏ tới bản sao đã bị phá.
// =============================================================================

import test from 'node:test';
import assert from 'node:assert/strict';
import { readdirSync, statSync } from 'node:fs';
import { readFileSync } from './_component-source.mjs';
import { join } from 'node:path';
import { createRequire } from 'node:module';
import { APP, ROOT } from './_ts-loader.mjs';

const ts = createRequire(join(ROOT, 'package.json'))('typescript');

const DIR = process.env.CUSTOMER_WIRING_DIR || join(APP, 'features', 'main', 'customer');
const ROUTES_FILE = process.env.CUSTOMER_WIRING_ROUTES || join(APP, 'features', 'main', 'main.routes.ts');
const BE = join(ROOT, '..', 'BE', 'Modules', 'App.Modules.PMS');
const KIT = join(ROOT, JSON.parse(readFileSync(join(ROOT, 'fe-app.json'), 'utf8')).kit);
// Bỏ chú thích khối, chú thích dòng và `<!-- -->` để chỉ soi MÃ.
const code = (text) => text.replace(/<!--[\s\S]*?-->/g, '').replace(/\/\*[\s\S]*?\*\//g, '').replace(/^\s*\/\/.*$/gm, '').replace(/\s\/\/.*$/gm, '').replace(/\r/g, '');
const read = (...p) => code(readFileSync(join(DIR, ...p), 'utf8'));
const be = (...p) => code(readFileSync(join(BE, ...p), 'utf8'));
const kit = (...p) => code(readFileSync(join(KIT, ...p), 'utf8'));

const list = read('customer.component.ts');
const listHtml = read('customer.component.html');
const edit = read('edit', 'customer-edit.component.ts');
const editHtml = read('edit', 'customer-edit.component.html');
const dup = read('duplicate', 'customer-duplicate.component.ts');
const dupHtml = read('duplicate', 'customer-duplicate.component.html');
const partner = read('partner', 'customer-partner.component.ts');
const partnerHtml = read('partner', 'customer-partner.component.html');
const partnerDup = read('partner-duplicate', 'customer-partner-duplicate.component.ts');
const partnerDupHtml = read('partner-duplicate', 'customer-partner-duplicate.component.html');
const consent = read('consent', 'customer-consent.component.ts');
const consentHtml = read('consent', 'customer-consent.component.html');
const service = read('customer.service.ts');
const model = read('customer.model.ts');
const util = read('customer.util.ts');

const walk = (dir) => readdirSync(dir).flatMap((n) => { const p = join(dir, n); return statSync(p).isDirectory() ? walk(p) : [p]; });
const leaves = (obj, prefix = '') => Object.entries(obj).flatMap(([k, v]) => (v !== null && typeof v === 'object' ? leaves(v, `${prefix}${k}.`) : [`${prefix}${k}`])).sort();
const i18n = (lang) => JSON.parse(readFileSync(join(DIR, 'i18n', `${lang}.json`), 'utf8'));
/** Thân hàm / getter từ `signature` tới dòng đóng `}` thụt lề `indent` đầu tiên. */
const bodyOf = (text, signature, indent = '  ') => {
  const found = new RegExp(`\\n${indent}${signature}[^\\n]*?(?:\\{[^\\n]*\\}\\n|[\\s\\S]*?\\n${indent}\\};?\\n)`).exec(text)?.[0] ?? '';
  assert.ok(found, `không thấy thân: ${signature}`);
  return found;
};
const camel = (s) => s[0].toLowerCase() + s.slice(1);
/** Tên thuộc tính public (camelCase) của một lớp lệnh / DTO C#. */
const csProps = (text) => [...text.matchAll(/public\s+(?!class\b|abstract\b)[\w?<>]+\s+(\w+)\s*(?:\{|\n\s*\{)/g)].map((m) => camel(m[1])).sort();
/** Khoá của một `export interface` TS. */
const tsKeys = (text, name) => {
  const body = new RegExp(`export interface ${name} \\{([\\s\\S]*?)\\n\\}`).exec(text)?.[1] ?? '';
  return [...body.matchAll(/^\s{2}(\w+)\??:/gm)].map((m) => m[1]).sort();
};

test('Cột theo screens.yaml: thứ tự, cột ẩn, ô lọc; cỡ trang 50; ô chọn dòng', () => {
  const keys = ['fullName', 'identificationCard', 'phone', 'email', 'consentEmail', 'consentSms', 'nationalityId', 'guestClassId', 'identificationType', 'sex', 'birthday', 'careStaffName', 'createdDate', 'updatedDate'];
  const order = ['colSelect()', 'colStt()', ...keys.map((k) => `col('${k}'`), 'colAction()'].map((x) => list.indexOf(x));
  assert.ok(order.every((v, i) => v >= 0 && (i === 0 || v > order[i - 1])), order.join(','));
  for (const k of keys) {
    const line = list.split('\n').find((l) => l.includes(`col('${k}'`));
    assert.equal(/hidden: true/.test(line), ['consentEmail', 'consentSms', 'identificationType', 'sex', 'birthday', 'careStaffName', 'createdDate', 'updatedDate'].includes(k), `ẩn / hiện: ${k}`);
    assert.equal(/find:/.test(line), ['fullName', 'identificationCard', 'phone', 'email', 'nationalityId', 'guestClassId', 'consentEmail', 'consentSms', 'sex', 'careStaffName'].includes(k), `ô lọc: ${k}`);
  }
  // Màn rộng: phần dư chia cho Họ tên và Email; tổng bề rộng gốc phải khớp hằng dùng để tính (lệch ⇒ cột nút giãn).
  const lineOf = (k) => list.split('\n').find((l) => l.includes(`col('${k}'`));
  for (const [k, base] of [['fullName', 185], ['email', 200]]) assert.match(lineOf(k), new RegExp(`width: wideColumnWidth\\(${base}, window\\.innerWidth\\)`));
  const shown = keys.slice(0, 8).filter((k) => !/hidden: true/.test(lineOf(k))).map((k) => Number(/width: (?:'(\d+)px'|wideColumnWidth\((\d+),)/.exec(lineOf(k)).slice(1).find(Boolean)));
  const selectSttAction = 44 + 50 + 82;
  assert.equal(shown.reduce((a, b) => a + b, 0) + selectSttAction + 292, Number(/CUSTOMER_LIST_FIXED_WIDTH = (\d+);/.exec(util)[1]));
  assert.ok(!/col\('hotelName'|CUSTOMER_HOTEL_FILTER_API/.test(list + model), 'một vai trò = một khách sạn: không cột / ô lọc Khách sạn');
  assert.match(list, /col\('nationalityId',[^\n]*findSelect\(CUSTOMER_CATEGORY\.nationality, \{ multi: true \}\)/);
  assert.match(list, /col\('careStaffName',[^\n]*param: 'careStaffId', label: 'displayName'/);
  assert.match(list, /col\('guestClassId',[^\n]*cell: cellText\(\), find: findNumber\(\)/);   // danh mục theo khách sạn (A-97): không cellCategory / findSelect
  assert.match(list, /protected override get defaultPageSize\(\): number \{ return CUSTOMER_PAGE_SIZE; \}/);
  assert.match(model, /CUSTOMER_PAGE_SIZE = 50;/);
});

test('DEV CHỐT: chỉ «Xuất đã chọn» ở hàng loạt; không xoá hàng loạt; Ẩn danh hoá / Sao chép / Gộp CHỈ qua hộp đợt 2 (A-121 — customer-ops.test.mjs)', () => {
  const bulk = bodyOf(list, 'get bulkActions\\(\\)');
  assert.match(bulk, /return \[\{ \.\.\.exportSelectedBulk\(\(\) => this\.exportChecked\(\), this\.roleKey\.Export\), disabled: this\.readOnly \}\];/);
  for (const text of [list, listHtml, edit, editHtml, service]) {
    assert.doesNotMatch(text, /deleteBulk|bulkDelete|batchDelete|deleteRow/i);
  }
  // Đợt 1 (hộp khách, service đợt 1) KHÔNG gọi endpoint đợt 2; màn danh sách chỉ MỞ HỘP (không gọi API ghi đợt 2 trực tiếp).
  for (const text of [listHtml, edit, editHtml, service]) assert.doesNotMatch(text, /\/Anonymize|\/Merge|\/Copy|\/PreviewCopy|\/CheckMerge|\/CheckAnonymize/i);
  assert.doesNotMatch(list, /this\.service\.(anonymize|merge|copy|previewCopy|checkMerge|checkAnonymize|anonymizeBatch)\(/);
});

test('Lesson #1: hàng lọc của lõi dựng khoá `<cột>_find` và `#findTpl` so ĐÚNG khoá đó; ô lưới so khoá không hậu tố; template được gắn', () => {
  assert.match(kit('platform', 'ui', 'base', 'base-main-module.component.ts'), /key: c\.key \+ '_find'/);
  for (const k of ['fullName', 'identificationCard', 'consentEmail']) assert.ok(listHtml.includes(`col.key === '${k}'`), `ô lưới ${k}`);
  assert.ok(listHtml.includes("col.key === 'guestClassId_find'"), 'ô lọc guestClassId');
  assert.match(listHtml, /\[content\]="cellTpl"/);
  assert.match(listHtml, /\[headerFind\]="findTpl"/);
  // MỖI CỘT MỘT Ô (dev 2026-12-10): bốn ô chữ ghi đúng tham số của cột, không còn ô tìm gộp.
  assert.match(listHtml, /@if \(isTextFilter\(findKey\(col\)\)\) \{\s*<ct-textbox autocomplete="off" \[ngModel\]="params\[findKey\(col\)\]" \(ngModelChange\)="onTextSearchInput\(findKey\(col\), \$event\)" \(enter\)="onTextSearchEnter\(\)"/);
  assert.match(model, /CUSTOMER_TEXT_FILTERS: readonly string\[\] = \['nameKeyword', 'cardKeyword', 'phoneKeyword', 'emailKeyword'\];/);
  const search = csProps(be('Application', 'Command', 'CustomerSearchPagedCommand.cs'));
  for (const p of ['nameKeyword', 'cardKeyword', 'phoneKeyword', 'emailKeyword']) assert.ok(search.includes(p), `máy chủ thiếu tham số lọc ${p}`);
  for (const [column, p] of [['fullName', 'nameKeyword'], ['identificationCard', 'cardKeyword'], ['phone', 'phoneKeyword'], ['email', 'emailKeyword']]) {
    assert.ok(list.split('\n').find((l) => l.includes(`col('${column}'`)).includes(`param: '${p}'`), `ô lọc cột ${column} ghi tham số ${p}`);
  }
  // Hàng lọc tự vẽ phải đọc `find.param` (careStaffName ⇒ careStaffId) — `getParamKey` của lớp nền KHÔNG đọc nó.
  assert.match(listHtml, /<g-cell-find \[col\]="col" \[type\]="col\.find_type" \[value\]="params\[findKey\(col\)\]" \(valueChange\)="setFindParam\(findKey\(col\), \$event\)" \[search\]="runSearch"\s*\[params\]="params" \[paramKey\]="findKey\(col\)">/);
  assert.doesNotMatch(listHtml, /getParamKey/);
  assert.match(bodyOf(list, 'findKey\\(col: any\\)'), /return findParamKeyOf\(col\);/);
  assert.match(bodyOf(list, 'setFindParam\\(name: string, value: unknown\\)'), /\(this\.params as any\)\[name\] = value;/);
  assert.match(listHtml, /<g-cell \[col\]="col" \[value\]="element\[col\.field \?\? col\.key\]"/);
  assert.match(listHtml, /\{\{ element\.listName \}\}/);
  assert.match(listHtml, /\{\{ cardOf\(element\) \}\}/);
});

test('Hạng khách theo khách sạn (A-97, R-03-03-16): ô lưới hiện tên máy chủ trả, ô lọc / ô chọn nạp qua API theo khách sạn, không đọc categoryData', () => {
  assert.match(listHtml, /col\.key === 'guestClassId'\) \{\s*<g-cell \[col\]="col" \[value\]="element\.guestClassName"/);
  assert.match(listHtml, /col\.key === 'guestClassId_find'\) \{\s*<ct-select-for-storage class="input-sm mb-0" \[dataSource\]="guestClassOptions" valueField="id" nameField="name" \[ngModel\]="guestClassFilter" \(ngModelChange\)="setFindParam\('guestClassId', \$event\)" \(enter\)="runSearch\(\)"/);
  for (const text of [list, listHtml, edit, editHtml, model]) assert.doesNotMatch(text, /guestClasses'|CUSTOMER_CATEGORY\.guestClass|categoryData[^\n]*guestClass/);
  // Danh sách: nạp theo khách sạn đang chọn ở MỌI lượt tải (một lần mỗi khách sạn — bộ nạp); đổi khách sạn ⇒ bỏ giá trị lọc cũ; làm mới tài khoản / «Tải lại tất cả» ⇒ applyGuestClassContext.
  assert.match(bodyOf(list, 'override searchPageApi\\(\\)'), /return EMPTY;\s*this\.loadGuestClasses\(\);/);
  assert.match(bodyOf(list, 'setFindParam\\(name: string, value: unknown\\)'), /name === CUSTOMER_HOTEL_PARAM && this\.guestClassHotel !== hotelBefore\) \{\s*delete \(this\.params as any\)\['guestClassId'\];\s*this\.loadGuestClasses\(\);/);
  const context = bodyOf(list, 'protected override onContextChanged\\(change: ContextChange\\)');
  assert.match(context, /const reloadGuestClasses = applyGuestClassContext\(change, this\.params as unknown as Record<string, unknown>, this\.guestClassLoader\);\s*if \(reloadGuestClasses\) this\.initGuestClassChips\(\);\s*if \(change\.kind === 'account'\)/);
  assert.match(context, /\} else if \(reloadGuestClasses\) \{\s*this\.loadGuestClasses\(\);/);
  const listLoad = bodyOf(list, 'private loadGuestClasses\\(\\)');
  assert.match(listLoad, /if \(!this\.hasRole\(this\.roleKey\.Index\)\) return;\s*const hotel = this\.guestClassHotel;\s*if \(this\.chipsHotel !== undefined && this\.chipsHotel !== hotel\) this\.initGuestClassChips\(\);[^\n]*\n\s*this\.chipsHotel = hotel;\s*this\.guestClassLoader\.load\(hotel\);/);
  // Cả hai bộ nạp: gọi đúng API, phản hồi lạ / lỗi ⇒ done(null).
  const fetch = /createGuestClassLoader\(\s*\(hotelId, done\) => this\.service\.searchGuestClasses\(hotelId\)\.pipe\([^\n]*\)\.subscribe\(\{\s*next: \(res\) => done\(this\.responseAdapter\.mutation\(res\)\.ok \? guestClassOptionsOf\(this\.responseAdapter\.payload<unknown>\(res\)\) : null\),\s*error: \(\) => done\(null\),/;
  assert.match(list, /\(hotelId, done\) => \{\s*this\.guestClassPending\.next\(this\.guestClassPending\.value \+ 1\);\s*return this\.service\.searchGuestClasses\(hotelId\)\.pipe\(/);
  assert.match(list, /next: \(res\) => done\(this\.responseAdapter\.mutation\(res\)\.ok \? guestClassOptionsOf\(this\.responseAdapter\.payload<unknown>\(res\)\) : null\),\s*error: \(\) => done\(null\),/);
  assert.match(edit, fetch);
  assert.match(list, /\(options\) => \{ this\.guestClassOptions = options; this\.cdr\.markForCheck\(\); \},/);
  assert.match(edit, /\(options, failed\) => \{ this\.guestClasses = options; this\.guestClassLoadFailed = failed; this\.cdr\.markForCheck\(\); \},/);
  // Hộp khách: khách sạn của HỒ SƠ (Thêm = của vai trò); phản ứng ngữ cảnh; không đụng giá trị đang gắn.
  assert.match(kit('platform', 'ui', 'base', 'base-dialog-module.component.ts'), /this\.onContextChanged\(change\);/, 'lõi đổi tên móc ngữ cảnh của hộp ⇒ hộp không còn nạp lại');
  const dialogLoad = bodyOf(edit, 'private loadGuestClasses\\(\\)');
  assert.match(dialogLoad, /this\.guestClassLoader\.load\(this\.isEditing \? positiveIntOrNull\(this\.data\.dto\?\.hotelId\) : null\);/);
  const dialogContext = bodyOf(edit, 'protected override onContextChanged\\(change: ContextChange\\)');
  assert.match(dialogContext, /if \(!reloadsGuestClasses\(change\)\) return;\s*this\.guestClassLoader\.reset\(\);\s*this\.loadGuestClasses\(\);/);
  for (const body of [dialogLoad, dialogContext]) assert.doesNotMatch(body, /setValue|patchValue/);
  assert.match(bodyOf(edit, 'ngOnInit\\(\\)'), /this\.loadGuestClasses\(\);/);
  assert.match(bodyOf(edit, 'retryLoad\\(\\)'), /this\.guestClassLoader\.reset\(\);\s*this\.loadGuestClasses\(\);/);
  assert.match(editHtml, /\[note\]="guestClassLoadFailed \? 'customer\.guestClassLoadFailed' : ''"/);
});

test('Ô lọc chữ chờ 500 ms: gõ ⇒ ghi đúng tham số của cột + push; Enter ⇒ flush; rời màn / xoá lọc ⇒ huỷ', () => {
  assert.match(model, /CUSTOMER_TEXT_SEARCH_DELAY_MS = 500;/);
  assert.match(list, /createDebouncer\(CUSTOMER_TEXT_SEARCH_DELAY_MS, \(\) => this\.search\(\)\)/);
  const input = bodyOf(list, 'onTextSearchInput\\(name: string, value: unknown\\)');
  assert.match(input, /\[name\] = value;[\s\S]*this\.textSearch\.push\(\);/);
  assert.match(bodyOf(list, 'onTextSearchEnter\\(\\)'), /this\.textSearch\.flush\(\)/);
  assert.match(bodyOf(list, 'ngOnDestroy\\(\\)'), /this\.textSearch\.cancel\(\)/);
  assert.match(bodyOf(list, 'override setDefaultFind\\(\\)'), /this\.textSearch\.cancel\(\);\s*super\.setDefaultFind\(\)/);
});

test('Dữ liệu cá nhân: không đưa tham số lên / đọc từ URL; không console, storage, queryParams; FindDuplicates đi bằng POST', () => {
  assert.match(list, /override isChangeUrl = false;/);
  assert.match(list, /override isPathToParrams = false;/);
  const base = kit('platform', 'ui', 'base', 'base-main-module.component.ts');
  assert.match(base, /if \(this\.isChangeUrl\) \{\s*this\.appCommon\.changeUrl/, 'lõi đổi tên cờ ⇒ cờ của màn vô tác dụng');
  assert.match(base, /if \(this\.isPathToParrams\) \{/);
  for (const file of walk(DIR).filter((f) => /\.(ts|html)$/.test(f))) {
    const text = code(readFileSync(file, 'utf8'));
    assert.doesNotMatch(text, /console\.|localStorage|sessionStorage|appLocalStorage|appSessionStorage|queryParams|changeUrl|window\.open|history\.(push|replace)State/, file);
  }
  const navigations = [...[list, edit, partner, consent].join('\n').matchAll(/\.navigate\(([^;]*)\)/g)].map((m) => m[1]);
  assert.deepEqual(navigations, ["['/manage', rolePath, 'partner'])"], 'chỉ một lần chuyển màn, không mang dữ liệu khách');
  assert.match(service, /findDuplicates\(query: CustomerDuplicateQuery\)[\s\S]*?this\.http\.post<[^\n]*FindDuplicates`, query\)/);
});

test('Hàng chip hạng khách (dev 2026-12-11): «Tất cả» + hạng đang dùng, đếm qua Customer/Count sau khi tên hạng về', () => {
  assert.match(bodyOf(list, 'constructor\\(injector: Injector\\)'), /this\.initGuestClassChips\(\);/);
  const chips = bodyOf(list, 'private initGuestClassChips\\(\\)');
  assert.match(chips, /\{ param: 'guestClassId' \},\s*\(\) => this\.guestClassOptions\.filter\(\(x\) => x\.status\),/);
  assert.match(chips, /this\.guestClassPending\.pipe\(filter\(\(pending\) => pending === 0\), take\(1\), switchMap\(\(\) => this\.service\.count\(params\)\)\)/);
  assert.match(listHtml, /@if \(hasRole\(roleKey\.Index\)\) \{\s*<g-status-chips \[chips\]="statusChipList" \[isActive\]="isStatusChipActive"/);
});

test('Bộ lọc nâng cao: hai cờ URL chỉ bật khi lớp nền dựng tra cứu, tắt lại trước mọi lượt tìm (dữ liệu cá nhân không lên địa chỉ trang)', () => {
  assert.match(list, /override isChangeUrl = false;/);
  assert.match(list, /override isPathToParrams = false;/);
  assert.match(bodyOf(list, 'override initSettings\\(\\)'), /super\.initSettings\(\);\s*this\.columnConfigs = this\.columnConfigs\.filter\(\(c\) => c\.key !== 'hotelName'\);\s*this\.isChangeUrl = this\.isPathToParrams = true;/);
  assert.match(list, /override advancedFieldLabels = \{ address: 'customer\.address', note: 'customer\.note' \};/);
  // Cách làm này dựa vào thứ tự của lớp nền: initSettings → initAdvancedSearch, và lớp nền chỉ dựng tra cứu khi hai cờ bật. Lõi đổi ⇒ bài này đỏ.
  const base = kit('platform', 'ui', 'base', 'base-main-module.component.ts');
  assert.match(base, /this\.initSettings\(\);\s*this\.initAdvancedSearch\(\);/);
  assert.match(base, /if \(!this\.isChangeUrl \|\| !this\.isPathToParrams \|\| !this\.isAutoHeightTable \|\| this\.isStaticData\) return;/);
});

test('Quyền fail-closed theo mẫu Zone + KHÔNG tự gọi API khi thiếu Index', () => {
  const keys = bodyOf(list, 'override initGetRoleKey\\(\\)');
  assert.match(keys, /super\.initGetRoleKey\(\);/);
  assert.match(keys, /\['Index', 'Detail', 'Create', 'Edit', 'Delete', 'Export', 'Anonymize', 'Merge', 'Copy'\]\) this\.roleKey\[a\] \?\?= `__no-role-\$\{a\}__`/);   // + quyền đợt 2 (sso-109)
  assert.match(bodyOf(list, 'override initCheckParrams\\(\\)'), /return this\.hasRole\(this\.roleKey\.Index\);/);
  assert.match(bodyOf(list, 'override searchPageApi\\(\\)'), /if \(!this\.hasRole\(this\.roleKey\.Index\)\) return EMPTY;/);
  assert.match(bodyOf(list, 'private loadHotels\\(\\)'), /^\n[^\n]*\n\s*if \(!this\.hasRole\(this\.roleKey\.Index\)\) return;\n\s*this\.service\.searchHotels\(\)/);
  assert.doesNotMatch(bodyOf(list, 'constructor\\(injector: Injector\\)'), /loadHotels|this\.service\./, 'constructor chạy trước khi biết quyền');
  assert.match(bodyOf(list, 'override ngOnInit\\(\\)'), /super\.ngOnInit\(\);\s*this\.isChangeUrl = this\.isPathToParrams = false;\s*this\.loadHotels\(\);/);
  assert.match(list, /roleKeyOf\(this\.roleContext, 'Partner', 'Edit'\) \?\? '__no-role-Partner-Edit__'/);
  assert.match(list, /roleKeyOf\(this\.roleContext, 'Partner', 'Index'\) \?\? '__no-role-Partner-Index__'/);
});

test('Chỉ đọc theo LƯỢT TẢI: nối dây readOnlyReason, chốt khách sạn lúc gửi / lúc về, đổi vai trò ⇒ chưa biết', () => {
  assert.match(bodyOf(list, 'get lockReason\\(\\)'), /return readOnlyReason\(this\.loadedHotelId, this\.filterHotelId, this\.currentHotelId, this\.loadError\);/);
  assert.match(bodyOf(list, 'get readOnly\\(\\)'), /return this\.lockReason !== '';/);
  assert.match(bodyOf(list, 'get lockHint\\(\\)'), /customer\.readOnlyHint\.\$\{reason\}/);
  assert.match(bodyOf(list, 'override searchPageApi\\(\\)'), /this\.requestedHotelId = this\.filterHotelId;\s*return super\.searchPageApi\(\);/);
  assert.match(bodyOf(list, 'override afterLoadData\\(\\)'), /this\.loadedHotelId = this\.requestedHotelId;/);
  const changed = bodyOf(list, 'protected override onContextChanged\\(change: ContextChange\\)');
  assert.match(changed, /this\.currentHotelId = null;/);
  assert.match(changed, /this\.loadedHotelId = undefined;\s*this\.search\(\);/);
  assert.match(list, /private loadedHotelId: LoadedHotel = undefined;/);
  assert.match(listHtml, /@if \(viewingOtherHotel\) \{[\s\S]*?customer\.readOnlyBanner' \| translate: \{ name: viewedHotelName \}/);
});

test('Khách sạn khác: chỉ qua menu ⋮ «Sao chép khách từ khách sạn khác» (quyền Copy, có khách sạn nguồn); chọn xong nạp lại danh sách; dải nhãn có nút quay về', () => {
  assert.match(bodyOf(list, 'get pageActions\\(\\)'), /pageBtn\('domain', this\.translate\.instant\('customer\.pageCopyFromOther'\), \(\) => this\.openCopySource\(\), \{ out: false, role: this\.roleKey\.Copy, show: this\.copySources\.length > 0 \}\)/);
  assert.match(bodyOf(list, 'get copySources\\(\\)'), /return copySourcesOf\(this\.hotelOptions\);/);
  const open = bodyOf(list, 'openCopySource\\(\\)');
  assert.match(open, /if \(!this\.hasRole\(this\.roleKey\.Copy\) \|\| hotels\.length === 0\) return;/);
  assert.match(open, /super\.openEditDialog\(CustomerCopySourceComponent, null, 'dialog-sm'/);
  assert.match(open, /if \(hotelId !== null && !this\.destroyed\) this\.viewHotel\(hotelId\);/);
  assert.match(bodyOf(list, 'viewHotel\\(hotelId: number \\| null\\): void'), /this\.setFindParam\(CUSTOMER_HOTEL_PARAM, hotelId\);\s*this\.search\(\);/);
  assert.match(bodyOf(list, 'private afterOpsClosed\\(result: unknown\\)'), /this\.viewHotel\(null\);/);
  assert.match(listHtml, /\(click\)="viewHotel\(null\)">\{\{ 'customer\.backToMine' \| translate \}\}/);
  assert.match(read('copy-source', 'customer-copy-source.component.ts'), /Validators\.required/);
  assert.match(read('copy-source', 'customer-copy-source.component.html'), /<ct-field type="select" \[options\]="controlOptions\.sourceHotelId" \[dataSource\]="data\.hotels" valueField="id" nameField="displayName"/);
});

test('Nút đầu trang / dòng: đúng quyền, khoá khi chỉ đọc; đường ghi / xuất có chốt', () => {
  const page = bodyOf(list, 'get pageActions\\(\\)');
  assert.match(page, /const disabled = this\.readOnly;\s*const why = this\.lockHint;/);
  for (const [item, role] of [['addBtn(', 'Create'], ['exportBtn(', 'Export']]) {
    const line = page.split('\n').find((l) => l.includes(item)) ?? '';
    assert.match(line, new RegExp(`this\\.roleKey\\.${role}\\), disabled, tooltip: why`), item);
  }
  assert.match(page, /importBtn\([^\n]*this\.roleKey\.Edit\), out: false, disabled, tooltip: why/, 'Nhập Excel nằm trong menu ⋮');
  assert.match(page, /this\.historyPageAction,\s*\.\.\.this\.basePageActions/);
  const rows = bodyOf(list, 'get rowActions\\(\\)');
  assert.match(rows, /editRow\([^\n]*this\.roleKey\.Edit\), show: \(el: CustomerDTO\) => !this\.rowLocked\(el\)/);
  assert.match(rows, /rowBtn\('notifications'[\s\S]*?role: this\.roleKey\.Index, show: \(el: CustomerDTO\) => !this\.rowLocked\(el\)/);
  assert.match(rows, /rowBtn\('handshake'[\s\S]*?role: this\.partnerEditRole, show: \(el: CustomerDTO\) => !this\.rowLocked\(el\) && this\.canOpenProfile && this\.hasRole\(this\.partnerIndexRole\)/);
  assert.match(rows, /this\.historyRowAction/);
  assert.match(bodyOf(list, 'rowLocked\\(row: CustomerDTO\\)'), /return this\.readOnly \|\| isRowLocked\(row\);/);
  for (const sig of ['exportList\\(\\)', 'openImport\\(\\)', 'exportChecked\\(\\)']) assert.match(bodyOf(list, sig), /if \(this\.readOnly\) return;/, sig);
  assert.match(bodyOf(list, 'openConsent\\(row: CustomerDTO\\)'), /if \(this\.rowLocked\(row\)\) return;/);
  assert.match(bodyOf(list, 'openCreatePartner\\(row: CustomerDTO\\)'), /if \(this\.rowLocked\(row\) \|\| !this\.canOpenProfile \|\| !this\.hasRole\(this\.partnerEditRole\) \|\| !this\.hasRole\(this\.partnerIndexRole\)\) return;/);
  const open = bodyOf(list, 'openEditDialogLocal\\(data: CustomerDTO \\| null\\)');
  assert.match(open, /if \(!data && \(this\.readOnly \|\| !this\.hasRole\(this\.roleKey\.Create\)\)\) return;/);
  assert.match(open, /screenLocked: data \? this\.rowLocked\(data\) : false/);
  assert.match(open, /\(result\) => this\.afterEditClosed\(result\)/);
  assert.match(bodyOf(list, 'private afterEditClosed\\(result: unknown\\)'), /paramsForExisting\(this\.params, existing, CUSTOMER_PAGE_SIZE\);\s*this\.search\(\);/);
  assert.match(listHtml, /\(rowDblClick\)="openEditDialogLocal\(\$event\)"/);
  assert.match(listHtml, /hasRole\(roleKey\.Create\) && !readOnly \? 'customer\.emptyAdd' : ''/);
});

test('Hộp khách: nạp theo khách sạn của bản ghi, khoá khi không nạp được, chỉ xem ẩn Lưu + Xoá', () => {
  const detail = bodyOf(edit, 'override detailApi\\(\\)');
  assert.match(detail, /this\.service\.getById\(this\.data\.dto\.id, hotelId === null \? undefined : \{ hotelId \}\)/);
  assert.match(detail, /this\.detailState = this\.responseAdapter\.mutation\(rs\)\.ok \? 'ready' : 'failed'/);
  assert.match(detail, /error: \(\) => \{ this\.detailState = 'failed'; this\.applyViewLock\(\); \}/);
  assert.match(bodyOf(edit, 'get isViewOnly\\(\\)'), /return this\.isEditing && \(this\.lockKey !== '' \|\| this\.detailState !== 'ready'\);/);
  assert.match(bodyOf(edit, 'get lockKey\\(\\)'), /recordLock\(this\.data\.dto, this\.data\.screenLocked === true\)/);
  assert.match(bodyOf(edit, 'private applyViewLock\\(\\)'), /this\.form\.disable\([\s\S]*this\.syncIdType\(\);\s*this\.controlOptions = this\.appCommon\.getAllControlOptions/);
  assert.match(editHtml, /<g-dialog-footer [^>]*\[readonly\]="isFooterReadonly"/);   // dev 2026-12-24 (S6): chân hộp chỉ khoá khi KHÔNG phải đang nạp (đang nạp: vẽ đủ nút, lõi khoá Lưu)
  assert.match(editHtml, /\[roleDelete\]="isFooterReadonly \? '' : data\.roleKey\.Delete"/);
  assert.match(editHtml, /\[roleEdit\]="isEditing \? data\.roleKey\.Edit : data\.roleKey\.Create"/);
  // UL22 (lõi 2026-11-30): chân hộp đủ nút — KHÔNG ẩn nút phụ, nhãn nút chính mặc định của lõi (Sửa «Lưu» + «Lưu & đóng», Thêm «Lưu và thêm mới» + «Lưu & đóng»).
  assert.doesNotMatch(editHtml, /hideSaveNew|saveLabel/);
  assert.match(editHtml, /\[beforeDelete\]="checkDelete" \[confirmMessage\]="deleteConfirmMessage" \[saveApi\]="saveApi"/);
  assert.match(bodyOf(edit, 'checkDelete = async'), /deleteGate\(\{ countApi: \(\) => this\.service\.countReferences\(id\), blockedKey: 'customer\.deleteBlocked' \}\)/);
});

test('Hộp khách: 13 ô bốn nhóm; ô tick chỉ khi Thêm; ô Loại nối với ô Số; cảnh báo mềm nối vào [note]', () => {
  const fields = ['fullName', 'sex', 'nationalityId', 'birthday', 'identificationType', 'identificationCard', 'phone', 'email', 'address', 'guestClassId', 'careStaffId', 'note'];
  for (const f of [...fields, 'allowNotification']) assert.equal([...editHtml.matchAll(new RegExp(`controlOptions\\.${f}"`, 'g'))].length, 1, f);
  // Hai nhóm có tiêu đề, luôn mở: «Thông tin cá nhân» (ô hay gõ, đúng thứ tự Tab) + «Tuỳ chọn khác» (dev 2026-12-11 — không gập).
  assert.equal([...editHtml.matchAll(/<section class="g-fg">/g)].length, 2);
  assert.doesNotMatch(editHtml, /mat-expansion-panel|mat-accordion/);
  // Giới tính = ô chọn (không nhóm nút), điền sẵn «Khác»; Quốc tịch điền sẵn Việt Nam; điền lại sau «Lưu và thêm mới».
  assert.match(editHtml, /<ct-field type="select" \[options\]="controlOptions\.sex"/);
  assert.doesNotMatch(editHtml, /type="(radio|choice)"/);
  assert.match(model, /CUSTOMER_DEFAULT_SEX = 2;/);
  const defaults = bodyOf(edit, 'private applyCreateDefaults\\(\\)');
  assert.match(defaults, /if \(this\.isEditing\) return;/);
  assert.match(defaults, /sex\.setValue\(CUSTOMER_DEFAULT_SEX\)/);
  assert.match(defaults, /defaultNationalityId\(/);
  assert.match(bodyOf(edit, 'afterResetForNext\\(\\)'), /this\.applyCreateDefaults\(\)/);
  // Không gợi ý đầu số dưới ô; cảnh báo mềm nổi (float) để form không nhảy.
  assert.doesNotMatch(edit + editHtml, /prefixHint|phonePrefixHint/);
  for (const note of ['phoneWarning', 'cardNote', 'idTypeNote', 'emailNote']) assert.match(editHtml, new RegExp(`\\[note\\]="${note}" noteMode="float"`), note);
  const at = (needle) => editHtml.indexOf(needle);
  const order = ['fullName', 'phone', 'nationalityId', 'sex', 'identificationCard', 'identificationType', 'email', 'birthday', 'address'].map((f) => at(`controlOptions.${f}"`));
  assert.deepEqual([...order].sort((a, b) => a - b), order, 'thứ tự Tab: tên · điện thoại · quốc tịch · giới tính · số giấy tờ rồi loại (ô Loại mở khi đã có số) · email · ngày sinh · địa chỉ');
  const other = at('customer.sectionOther');
  assert.ok(other > at('controlOptions.address"'), '«Tuỳ chọn khác» đứng sau nhóm chính');
  for (const f of ['guestClassId', 'careStaffId', 'note', 'allowNotification']) assert.ok(at(`controlOptions.${f}"`) > other, `${f} thuộc «Tuỳ chọn khác»`);
  for (const lang of ['vi', 'en']) assert.ok(JSON.parse(readFileSync(join(DIR, 'i18n', `${lang}.json`), 'utf8')).customer.sectionOther, `thiếu customer.sectionOther (${lang})`);
  // UL23: đúng / sai trong form nhập ⇒ công tắc; ghi chú cùng .g-field; nhãn công tắc khoá {prefix}.{field}-label ở vi + en.
  assert.match(editHtml, /@if \(!isEditing\) \{\s*<div class="g-field g-col-full">\s*<div class="ct-toggle-field"><ct-field type="toggle" \[options\]="controlOptions\.allowNotification" \/><\/div>\s*<p class="g-field__note">\{\{ 'customer\.allowNotificationHint' \| translate \}\}<\/p>/);
  assert.doesNotMatch(editHtml, /type="checkbox"/);
  for (const lang of ['vi', 'en']) assert.ok(JSON.parse(readFileSync(join(DIR, 'i18n', `${lang}.json`), 'utf8')).customer['allowNotification-label'], `thiếu customer.allowNotification-label (${lang})`);
  assert.match(edit, /allowNotification: \[false\]/);
  assert.match(edit, /get\('identificationCard'\)!\.valueChanges\.pipe\([^\n]*\)\.subscribe\(\(\) => this\.syncIdType\(\)\)/);
  const sync = bodyOf(edit, 'private syncIdType\\(\\)');
  assert.match(sync, /control\.setValue\(null, \{ emitEvent: false \}\)/);
  assert.match(sync, /addValidators\(Validators\.required\)[\s\S]*removeValidators\(Validators\.required\)[\s\S]*updateControlOptionsValueByName\('identificationType'\)/);
  assert.match(editHtml, /\(focusout\)="onCardBlur\(\)"/);
  assert.match(kit('platform', 'ui', 'base', 'base-dialog-module.component.ts'), /\(this as any\)\.afterSetFormFromDto\(\);/, 'lõi đổi tên móc ⇒ ô ngày mất chuyển đổi');
  assert.match(bodyOf(edit, 'afterSetFormFromDto\\(\\)'), /control\.setValue\(toLocalDate\(control\.value\), \{ emitEvent: false \}\)/);
  for (const [ctrl, note] of [['identificationType', 'idTypeNote'], ['identificationCard', 'cardNote'], ['phone', 'phoneWarning'], ['email', 'emailNote']]) {
    assert.match(editHtml, new RegExp(`controlOptions\\.${ctrl}"[^>]*\\[note\\]="${note}"`), ctrl);
  }
  assert.match(editHtml, /type="select" \[options\]="controlOptions\.sex" \[dataSource\]="categoryData\?\.\[category\.sex\]" \/>/);   // ô chọn Nam / Nữ / Khác (dev 2026-12-10 bỏ nhóm radio)
  assert.doesNotMatch(editHtml, /type="choice"/);
  assert.match(sync, /card\.disabled \|\| this\.lockKey !== ''\) return;/, 'hồ sơ bị khoá giữ nguyên loại giấy tờ đang hiện');
  assert.match(editHtml, /\[dataSource\]="nationalityOptions"/);
  assert.match(editHtml, /\[dataSource\]="guestClassOptions"/);
});

test('Hộp khách: Lưu qua cổng cảnh báo trùng; «Dùng hồ sơ này» đóng hộp; lỗi đồng ý ⇒ hộp chỉ nút Đóng', () => {
  const save = bodyOf(edit, 'private async saveCustomer\\(isEdit: boolean\\)');
  assert.match(save, /buildWritePayload\(this\.form\.getRawValue\(\), \{\s*isEdit, viewedHotelId: this\.data\.viewedHotelId \?\? null, currentHotelId: this\.data\.currentHotelId \?\? null, id: this\.data\.dto\?\.id, stamp: editStamp\(this\.data\.dto\),/);
  assert.match(bodyOf(list, 'openEditDialogLocal\\(data: CustomerDTO \\| null\\)'), /viewedHotelId: this\.viewedHotelId,\s*currentHotelId: this\.currentHotelId,/);
  assert.match(save, /if \(this\.hotelChanged\) return this\.hotelChangedResult\(\);[^\n]*\n\s*const command = \{ \.\.\.payload, confirmWarnings \};\s*return firstValueFrom\(isEdit \? this\.service\.edit\(command\) : this\.service\.create\(command\)\);/);
  assert.match(save, /findDuplicates\(buildDuplicateQuery\(payload\)\)/);
  assert.match(save, /this\.close\(\{ useExisting: existingSearchOf\(outcome\.row\) \}\)/);
  assert.match(save, /if \(isEdit && isStaleReply\(this\.responseAdapter\.mutation\(outcome\.response\)\)\) return this\.reloadAfterStale\(outcome\.response\);\s*return isEdit \? outcome\.response : this\.reportConsentFailure\(outcome\.response\);/);
  assert.match(bodyOf(edit, 'private reportConsentFailure\\(response: any\\)'), /hasFailedConsent\([\s\S]*message: mutation\.message,[\s\S]*hideCancel: true/);
  assert.match(bodyOf(edit, 'private async askDuplicate\\('), /disableClose: true[\s\S]*duplicateChoiceOf<CustomerDuplicate>\(await firstValueFrom\(ref\.afterClosed\(\)\), hasBlockingRow\(rows\)\)/, 'A-142: dòng chặn cả khi Sửa');
  assert.match(edit, /override saveApi = \(isEdit: boolean\): any => \{\s*if \(this\.hotelChanged\) return this\.hotelChangedResult\(\);\s*if \(!this\.form\?\.valid \|\| this\.isViewOnly\) return this\.errorResult/);
});

test('Hộp khách: đổi khách sạn khi đang mở ⇒ hotelChanged chặn Lưu / Xoá / Đồng ý; mốc editStamp; ERR-STATE nạp lại (A-142, lessons #25)', () => {
  assert.match(edit, /import \{ editStamp, isStaleReply, sameHotel \} from '\.\.\/\.\.\/\.\.\/shared\/catalog-edit-stamp\.util';/);
  assert.match(edit, /private readonly openedDepartment = this\.roleContext\.currentDepartment;/);
  assert.match(bodyOf(edit, 'protected override onContextChanged\\(change: ContextChange\\)'), /if \(change\.kind === 'account' && !sameHotel\(this\.openedDepartment, this\.roleContext\.currentDepartment\)\) this\.hotelChanged = true;/);
  assert.match(bodyOf(edit, 'private hotelChangedResult\\(\\)'), /this\.errorResult\(this\.translate\.instant\('customer\.hotelChanged'\)\)/);
  assert.match(bodyOf(edit, 'checkDelete = async'), /if \(this\.hotelChanged\) return \{ ok: false, message: this\.hotelChangedResult\(\)\.message \};\s*return this\.refConfirm\.deleteGate/);
  const del = bodyOf(edit, 'override deleteApi = ');
  assert.match(del, /if \(this\.hotelChanged \|\| id === null\) \{[\s\S]*done\(null\);\s*return;\s*\}\s*this\.service\.delete\(id\)\.subscribe\(\{ next: done, error: \(\) => done\(null\) \}\);/);
  assert.match(bodyOf(edit, 'openConsent\\(\\): void'), /if \(this\.hotelChanged\) \{ this\.gSnack\.warn\(\{ title: this\.hotelChangedResult\(\)\.message \}\); return; \}/);
  assert.match(bodyOf(edit, 'private async reloadAfterStale\\(res: unknown\\)'), /this\.gSnack\.warn[\s\S]*await this\.reloadDetailAfterCreate\(\);[\s\S]*return null;/);
  for (const lang of ['vi', 'en']) assert.ok(i18n(lang).customer.hotelChanged, 'thiếu customer.hotelChanged (' + lang + ')');
});

test('M3: dòng chặn ẩn «Vẫn tạo mới» / «Vẫn lưu» (A-142: Sửa cũng chặn) và hiện câu chặn; mỗi dòng có «Dùng hồ sơ này»', () => {
  assert.match(dup, /readonly blocked = hasBlockingRow\(this\.data\.rows\);/);
  assert.match(dupHtml, /@if \(!blocked\) \{\s*<g-button [^>]*\(click\)="confirm\(\)">\{\{ 'customer\.duplicate\.saveAnyway'/, 'Sửa: dòng chặn ẩn «Vẫn lưu»');
  assert.match(dup, /if \(this\.blocked\) return;\s*this\.dialogRef\.close\(\{ action: 'confirm' \}\);/);
  assert.match(dupHtml, /blocked \? 'customer\.duplicate\.blocking' : 'customer\.duplicate\.summary'/);
  assert.match(dupHtml, /@if \(!blocked\) \{\s*<g-button [^>]*\(click\)="confirm\(\)">\{\{ 'customer\.duplicate\.createAnyway'/);
  assert.match(dupHtml, /\(click\)="useExisting\(row\)"/);
  // dev 2026-12-24 (S4): bảng g-simple-table dense (cột khai ở .ts; ô «Dùng hồ sơ này» qua gSimpleCell), không còn <table> viết tay.
  for (const key of ['fullName', 'identificationCard', 'nationalityName', 'phone', 'matchTypeName']) assert.match(dup, new RegExp(`'${key}'`), key);
  assert.match(dupHtml, /<g-simple-table [^>]*\[trackBy\]="trackId"[^>]*dense/);
});

test('Đồng ý: nạp mới nhất, chỉ đọc không có công tắc, chỉ gửi kênh đã đổi, quyền Edit, lỗi giữ hộp và nạp lại', () => {
  assert.match(bodyOf(consent, 'ngOnInit\\(\\)'), /this\.load\(\);/);
  assert.match(bodyOf(consent, 'load\\(\\)'), /this\.service\.getConsents\(id\)[\s\S]*consentSheetOf\(/);
  assert.match(bodyOf(consent, 'get changes\\(\\)'), /if \(!this\.sheet \|\| this\.sheet\.isReadOnly\) return \[\];[\s\S]*changedConsents\(this\.sheet\.channels/);
  const save = bodyOf(consent, 'save\\(\\)');
  assert.match(save, /!this\.canEdit \|\| channels\.length === 0\) return;/);
  assert.match(save, /saveConsents\(\{ customerId: this\.sheet\.customerId, hotelId: this\.data\.viewedHotelId \?\? null, channels \}\)/);
  assert.match(save, /this\.gSnack\.warn\([^\n]*\n\s*this\.load\(\);/);
  assert.match(consentHtml, /@if \(sheet\.isReadOnly\) \{[\s\S]*?sheet\.readOnlyReason[\s\S]*?\} @else \{[\s\S]*?controlOptions\.emailAllowed[\s\S]*?controlOptions\.smsAllowed/);
  assert.match(consentHtml, /\[disabled\]="saving \|\| changes\.length === 0" \(click\)="save\(\)"/);
  assert.match(consentHtml, /@if \(sheet && !sheet\.isReadOnly && canEdit\)/);
});

test('Tạo đối tác: điền sẵn từ hồ sơ MỚI NHẤT, chặn khi chỉ đọc, cảnh báo trùng, «Mở Đối tác» có quyền Partner/Index', () => {
  const load = bodyOf(partner, 'loadCustomer\\(\\)');
  assert.match(load, /this\.blocked = !fresh \|\| isRowLocked\(fresh\);\s*if \(fresh && !this\.blocked\) \{ this\.form\.patchValue\(partnerPrefill\(fresh\)\);/);
  const create = bodyOf(partner, 'private async createPartner\\(\\)');
  assert.match(create, /buildPartnerPayload\(this\.form\.getRawValue\(\), this\.data\.dto\.id, this\.data\.viewedHotelId \?\? null\)/);
  assert.match(create, /findPartnerDuplicates\(buildPartnerDuplicateQuery\(payload\)\)/);
  assert.match(create, /if \(outcome\.kind === 'use-existing'\) this\.close\(\);/);
  assert.match(bodyOf(partner, 'private reportCreated\\(response: unknown\\)'), /roleKeyOf\(this\.roleContext, 'Partner', 'Index'\) \?\? '__no-role-Partner-Index__'[\s\S]*onAction\(\)/);
  assert.match(partner, /override saveApi = \(\): any => \{\s*if \(!this\.form\?\.valid \|\| this\.blocked \|\| !this\.ready\) return this\.errorResult/);
  assert.match(partnerHtml, /\[readonly\]="blocked \|\| !ready" \[roleEdit\]="data\.partnerEditRole \+ ''"/);
  assert.match(partnerHtml, /\(valueChange\)="onGroupPicked\(\$event\)"/);
  assert.match(partnerDup, /close\(\{ action: 'use-existing', row \}\)/);
  assert.match(partnerDupHtml, /\(click\)="useExisting\(row\)"[\s\S]*\(click\)="confirm\(\)"/);
});

test('HỢP ĐỒNG: mỗi lời gọi của service có đúng route + động từ ở CustomerController / PartnerController', () => {
  const routes = (file) => [...be('Controllers', file).matchAll(/\[Http(Get|Post|Put|Delete)\("(\w+)/g)].map((m) => `${m[1].toLowerCase()} ${m[2].toLowerCase()}`);
  const own = routes('CustomerController.cs');
  const calls = [...service.matchAll(/this\.http\.(get|post|put|delete)<[^\n]*?>\(`\$\{this\.url\}\/(\w+)/g)].map((m) => `${m[1]} ${m[2].toLowerCase()}`);
  assert.equal(calls.length, 12, calls.join('; '));
  for (const call of calls) assert.ok(own.includes(call), `Customer thiếu ${call}`);
  const partnerCalls = [...service.matchAll(/this\.http\.(get|post)<[^\n]*?>\(`\$\{this\.partnerUrl\}\/(\w+)/g)].map((m) => `${m[1]} ${m[2].toLowerCase()}`);
  assert.deepEqual(partnerCalls.sort(), ['get searchgroups', 'post findduplicates']);
  for (const call of partnerCalls) assert.ok(routes('PartnerController.cs').includes(call), `Partner thiếu ${call}`);
  assert.ok(own.includes('get searchcarestaff') && /\$\{this\.url\}\/SearchCareStaff/.test(service));
  assert.match(service, /'\/api\/main\/Customer'/);
  for (const route of ['api/main/Customer/SearchCareStaff']) assert.ok(model.includes(`'${route}'`), route);
  assert.ok(own.includes('post createcustomer'));
});

test('Họ tên / điện thoại / số giấy tờ đang tìm KHÔNG nằm trên địa chỉ: danh sách + hàng chip gửi trong thân POST (A-243)', () => {
  const controller = be('Controllers', 'CustomerController.cs');
  for (const action of ['SearchPaged', 'Count']) {
    assert.ok(controller.includes('[HttpPost("' + action + '")]') && !controller.includes('[HttpGet("' + action + '")]'), action + ': máy chủ chỉ nhận POST');
    assert.ok(controller.includes('[HttpGet("Advanced' + action + '")]'), action + ': đường riêng của bộ lọc nâng cao');
  }
});

test('CHẠY THẬT dịch vụ khách: không bộ lọc nâng cao ⇒ POST; có ⇒ GET đường riêng; có kèm ô mang số giấy tờ ⇒ KHÔNG gọi máy chủ, trả câu từ chối (A-243)', () => {
  const calls = [];
  const http = {
    post: (url, body) => { calls.push(['post', url, body, null]); return 'OK'; },
    get: (url, options) => { calls.push(['get', url, null, options.params]); return 'OK'; },
  };
  const appCommon = {
    cleanOject: (o) => { for (const k of Object.keys(o)) if (o[k] === null || o[k] === undefined) delete o[k]; return o; },
    getHeaders: (params) => ({ params }),
  };
  const helpers = service.slice(service.indexOf('const carriesCard'), service.indexOf('@Injectable'));
  const source = helpers + '\nclass S {\n' + bodyOf(service, 'override searchPaged\\(params').replace('override ', '') + '\n' + bodyOf(service, 'count\\(params') + '\n}';
  const js = ts.transpileModule(source, { compilerOptions: { target: ts.ScriptTarget.ES2022, module: ts.ModuleKind.ESNext } }).outputText;
  const S = new Function('of', js + '; return S;')((value) => ({ refused: value }));
  const s = Object.assign(new S(), { http, appCommon, url: 'U', applyDefaultPipe: (x) => x });
  const FILTER = '{"op":"and","items":[]}';
  for (const [method, action] of [['searchPaged', 'SearchPaged'], ['count', 'Count']]) {
    calls.length = 0;
    assert.equal(s[method]({ cardKeyword: '079', nameKeyword: 'an', filter: null }), 'OK');
    assert.equal(s[method]({ phoneKeyword: '09', filter: '' }), 'OK');
    assert.deepEqual(calls.map((c) => [c[0], c[1], c[3]]), [['post', 'U/' + action, null], ['post', 'U/' + action, null]], method + ': tham số ở thân lệnh');
    assert.deepEqual(calls[0][2], { cardKeyword: '079', nameKeyword: 'an' });
    calls.length = 0;
    assert.equal(s[method]({ filter: FILTER, pageIndex: 1, cardKeyword: '' }), 'OK');
    assert.deepEqual(calls.map((c) => [c[0], c[1]]), [['get', 'U/Advanced' + action]], method + ': lõi chỉ nhận bộ lọc nâng cao ở GET');
    assert.equal(calls[0][3].filter, FILTER);
    calls.length = 0;
    for (const extra of [{ cardKeyword: '079123456789' }, { keyword: '079123456789' }]) {
      const { refused } = s[method]({ filter: FILTER, ...extra });
      assert.deepEqual(refused, { status: false, message: 'customer.advancedWithCard' });
    }
    assert.equal(calls.length, 0, method + ': số giấy tờ không được lên địa chỉ');
  }
  for (const lang of ['vi', 'en']) assert.ok(i18n(lang).customer.advancedWithCard, lang);
  assert.match(list, /protected override showSearchRejection = true;/, 'câu từ chối phải hiện ở vùng rỗng của lưới');
});

test('HỢP ĐỒNG: khoá payload ↔ lệnh C#; tham số lọc ↔ CustomerSearchPagedCommand; DTO ↔ CustomerDTO', () => {
  const cmd = (name) => csProps(be('Application', 'Command', `${name}.cs`));
  const input = cmd('CustomerInputCommand');
  const payload = tsKeys(util, 'CustomerWritePayload');
  assert.deepEqual(payload.filter((k) => !['id', 'expectedUpdatedDate'].includes(k)), [...input, ...cmd('CreateCustomerCommand')].sort(), 'Thêm');
  assert.deepEqual(payload.filter((k) => k !== 'allowNotification'), [...input, ...cmd('EditCustomerCommand')].sort(), 'Sửa');
  assert.deepEqual(tsKeys(util, 'CustomerDuplicateQuery'), cmd('FindCustomerDuplicatesCommand'));
  assert.deepEqual(tsKeys(util, 'CustomerPartnerPayload'), cmd('CreatePartnerFromCustomerCommand'));
  const search = cmd('CustomerSearchPagedCommand');
  for (const p of ['hotelId', 'nameKeyword', 'fullName', 'address', 'nationalityId', 'consentEmail', 'consentSms', 'sex', 'guestClassId', 'careStaffId']) assert.ok(search.includes(p), `tham số lọc ${p}`);
  const dto = csProps(be('Application', 'DTO', 'CustomerDTO.cs'));
  for (const k of tsKeys(model, 'CustomerDTO')) assert.ok(dto.includes(k), `DTO thiếu ${k}`);
  assert.deepEqual(tsKeys(model, 'CustomerGuestClassOption').sort(), csProps(be('Application', 'DTO', 'MinGuestClassDTO.cs')));
  assert.deepEqual(tsKeys(model, 'CustomerDuplicate'), csProps(be('Application', 'DTO', 'CustomerDuplicateDTO.cs')));
  assert.deepEqual(tsKeys(model, 'CustomerConsent'), csProps(be('Application', 'DTO', 'CustomerConsentDTO.cs')));
  assert.deepEqual(tsKeys(model, 'CustomerConsentSheet'), csProps(be('Application', 'DTO', 'CustomerConsentSheetDTO.cs')));
});

test('HỢP ĐỒNG: khoá danh mục theo cách lõi đặt tên enum; giá trị enum khớp BE', () => {
  const discovery = readFileSync(join(KIT, '..', 'Framework', 'PTCore.Application', 'Catalog', 'EnumDiscovery.cs'), 'utf8');
  assert.match(discovery, /if \(stripped\.EndsWith\("s"\)\) return stripped \+ "es";/);
  assert.match(discovery, /return stripped \+ "s";/);
  const domain = be('Domain', 'Customer.cs');
  assert.match(domain, /\[CategoryEnum\]\s*public enum ESex/, 'ESex đặt tên riêng thì khoá FE phải đổi theo');
  assert.match(domain, /\[CategoryEnum\]\s*public enum EIdentificationType/);
  assert.match(model, /sex: 'sexs',\s*identificationType: 'identificationTypes',\s*nationality: 'nationalities',\s*\} as const;/);
  const values = (text, name) => Object.fromEntries([...new RegExp(`enum ${name}[^{]*\\{([\\s\\S]*?)\\n\\}`).exec(text)[1].matchAll(/(\w+) = (\d+),/g)].map((m) => [m[1], Number(m[2])]));
  assert.deepEqual(values(domain, 'EIdentificationType'), { CitizenId: 0, IdentityCard: 1, Passport: 2, DrivingLicense: 3, Other: 9 });
  assert.match(model, /citizenId: 0, identityCard: 1, passport: 2, drivingLicense: 3, other: 9/);
  assert.deepEqual(values(be('Application', 'DTO', 'ECustomerDuplicateType.cs'), 'ECustomerDuplicateType'), { IdAndNationality: 0, IdOtherNationality: 1, Phone: 2, NameBirthdayNationality: 3 });   // 3 = chỉ Xem trước sao chép (F-03-08 R-03-08-10, đợt 2 A-121)
  const channels = values(be('Domain', 'ENotificationChannel.cs'), 'ENotificationChannel');
  assert.deepEqual([channels.Email, channels.Sms], [0, 1]);
});

test('Route `customer` trỏ đúng component; i18n: mọi khoá `customer.*` mã dùng có ở vi.json, vi / en cùng bộ khoá', () => {
  const routes = code(readFileSync(ROUTES_FILE, 'utf8'));
  assert.match(routes, /path: 'customer',\s*loadComponent: \(\) => import\('\.\/customer\/customer\.component'\)\.then\(c => c\.CustomerComponent\)/);
  assert.equal([...routes.matchAll(/path: 'customer',/g)].length, 1);
  const vi = i18n('vi');
  const keys = leaves(vi);
  assert.deepEqual(keys, leaves(i18n('en')));
  const all = walk(DIR).filter((f) => /\.(ts|html)$/.test(f)).map((f) => code(readFileSync(f, 'utf8'))).join('\n');
  const used = [...new Set([...all.matchAll(/'(customer\.[\w.-]*\w)'/g)].map((m) => m[1]))];
  assert.ok(used.length > 40, `quét được ${used.length} khoá`);
  for (const key of used) assert.ok(keys.includes(key) || keys.some((k) => k.startsWith(`${key}.`)), `thiếu khoá ${key}`);
  for (const reason of ['loading', 'loadFailed', 'unknownHotel', 'otherHotel', 'pendingFilter']) assert.ok(keys.includes(`customer.readOnlyHint.${reason}`), reason);
  for (const lock of ['merged', 'anonymized', 'otherHotel', 'screen']) assert.ok(keys.includes(`customer.lock.${lock}`), lock);
  for (const column of [...list.matchAll(/col\('(\w+)'/g)].map((m) => m[1])) if (column !== 'consentEmail') assert.ok(keys.includes(`customer.${column}`), `nhãn cột ${column}`);
});

test('Ô tìm nhanh và ô cá nhân không cho trình duyệt nhớ: autocomplete="off"', () => {
  assert.match(listHtml, /<ct-textbox autocomplete="off" \[ngModel\]="params\[findKey\(col\)\]"/);
});

test('Tạo đối tác: cảnh báo mềm MST / Địa chỉ dùng ĐÚNG hàm của module Đối tác (R-03-02-13), không chặn Lưu', () => {
  assert.match(partner, /import \{ softWarningKeys \} from '\.\.\/\.\.\/partner\/partner\.util';/);
  const getter = bodyOf(partner, 'get softWarnings\\(\\)');
  assert.match(getter, /if \(!this\.ready\) return \{ taxCode: '', address: '' \};/);
  assert.match(getter, /return softWarningKeys\(\{ taxCode: raw\.taxCode, address: raw\.address, isDefault: false \}\);/);
  for (const field of ['taxCode', 'address']) {
    assert.match(partnerHtml, new RegExp('\\[options\\]="controlOptions\\.' + field + '"[^>]*\\[note\\]="softWarnings\\.' + field + '" noteMode="warn"'), field);
  }
  const words = JSON.parse(readFileSync(join(APP, 'features', 'main', 'partner', 'i18n', 'vi.json'), 'utf8')).partner.warn;
  for (const key of ['manualInvoice', 'taxCodeShape']) assert.ok(words[key], 'thiếu khoá partner.warn.' + key);
  assert.doesNotMatch(bodyOf(partner, 'override saveApi = \\(\\): any =>'), /softWarnings/, 'cảnh báo mềm không chặn Lưu');
});

test('A-237 mục 3: mọi đường đọc hồ sơ đầy đủ đòi quyền Customer/Detail (fail-closed)', () => {
  assert.match(bodyOf(list, 'get canOpenProfile\\(\\)'), /return this\.hasRole\(this\.roleKey\.Detail\);/);
  const rows = bodyOf(list, 'get rowActions\\(\\)');
  for (const [name, head] of [['Sửa', 'editRow('], ['Gộp', "rowBtn('call_merge'"], ['Ẩn danh', "rowBtn('person_off'"], ['Tạo đối tác', "rowBtn('handshake'"]]) {
    const chunk = rows.slice(rows.indexOf(head));
    assert.match(chunk.slice(0, chunk.indexOf('this.canOpenProfile') + 1), /show: \(el: CustomerDTO\) => !this\.rowLocked\(el\) && t$/, name);
  }
  assert.match(bodyOf(list, 'openEditDialogLocal\\(data: CustomerDTO \\| null\\)'), /if \(data && !this\.canOpenProfile\) \{/);
  for (const sig of ['openMerge', 'openAnonymize', 'openCreatePartner']) assert.match(bodyOf(list, sig + '\\(row: CustomerDTO\\)'), /!this\.canOpenProfile/, sig);
});

test('nháy đúp dòng khi thiếu Customer/Detail: báo một câu, không mở hộp, không im lặng', () => {
  const run = new Function('data', 'CustomerEditComponent', bodyOf(list, 'openEditDialogLocal\\(data: CustomerDTO \\| null\\)').replaceAll('super.', 'this.base.').replace(/^[^{]*\{/, '').replace(/\}\s*$/, ''));
  const make = (detail) => {
    const seen = { warned: [], opened: 0 };
    const screen = {
      canOpenProfile: detail, readOnly: false, roleKey: { Index: 'i', Create: 'c' }, hasRole: () => true, rowLocked: () => false,
      translate: { instant: (k) => k }, gSnack: { warn: (x) => seen.warned.push(x.title) }, base: { openEditDialog: () => { seen.opened++; } },
    };
    run.call(screen, { id: 1 }, null);
    return seen;
  };
  assert.deepEqual(make(false), { warned: ['customer.noProfileAccess'], opened: 0 });
  assert.deepEqual(make(true), { warned: [], opened: 1 });
  for (const lang of ['vi', 'en']) assert.ok(JSON.parse(readFileSync(join(DIR, 'i18n', `${lang}.json`))).customer.noProfileAccess, lang);
});
