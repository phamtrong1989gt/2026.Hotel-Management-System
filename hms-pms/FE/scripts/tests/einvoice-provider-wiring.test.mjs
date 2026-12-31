// =============================================================================
// einvoice-provider-wiring.test.mjs — canh phần KHÔNG chạy được trong node thuần của module #33 «Cấu hình hoá đơn điện tử»: NỐI DÂY giữa component / mẫu HTML / service / route / i18n và hàm thuần:
//   (1) service: baseUrl, tám đường dẫn, lệnh ghi qua mutation pipe, không xoá / Excel / kiểm tra kết nối; lớp HTTP lõi giữ nguyên null và "";
//   (2) trang: quyền fail-closed khớp script SSO, cột, không sắp / không hàng tìm, thiết lập (đọc lại + gộp, mã theo ý định, rời trang);
//   (3) hộp cấu hình: ô khoá mở trống, không bao giờ đổ giá trị; mã theo ý định (ghi trước, khép khi rõ), ERR-DUP, M3 / M4, mốc đối chiếu, khoá form khi gửi, xoá khoá khi đóng;
//   (4) KHÔNG rò khoá: không console / kho / URL; (5) route + RouterLink; (6) i18n vi / en cùng khoá, đủ khoá dùng.
// Giới hạn: đọc chuỗi — KHÔNG dựng component / gọi BE / xem trình duyệt.
// Đột biến thử trên BẢN SAO: đặt `EINVOICE_PROVIDER_WIRING_DIR` (thư mục module), `EINVOICE_PROVIDER_WIRING_ROUTES`.
// Chạy: `node --test scripts/tests/einvoice-provider-wiring.test.mjs`.
// =============================================================================

import test from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import { APP, ROOT } from './_ts-loader.mjs';

const DIR = process.env.EINVOICE_PROVIDER_WIRING_DIR || join(APP, 'features', 'main', 'einvoice-provider');
const ROUTES_FILE = process.env.EINVOICE_PROVIDER_WIRING_ROUTES || join(APP, 'features', 'main', 'main.routes.ts');
const CORE = join(ROOT, '..', '..', '..', '0.Core', 'src', 'Core', 'FE', 'platform');
const SQL = join(ROOT, '..', 'scripts', 'sql', '2026-11-28_sso-089_einvoice-provider.sql');
// Bỏ chú thích khối, chú thích dòng `//` và `<!-- -->` để chỉ soi MÃ.
const code = (text) => text.replace(/<!--[\s\S]*?-->/g, '').replace(/\/\*[\s\S]*?\*\//g, '').replace(/^\s*\/\/.*$/gm, '').replace(/\s\/\/.*$/gm, '');
const raw = (...p) => readFileSync(join(...p), 'utf8');
const read = (...p) => code(raw(...p));

const model = read(DIR, 'einvoice-provider.model.ts');
const util = read(DIR, 'einvoice-provider.util.ts');
const service = read(DIR, 'einvoice-provider.service.ts');
const page = read(DIR, 'einvoice-provider.component.ts');
const pageHtml = read(DIR, 'einvoice-provider.component.html');
const form = read(DIR, 'form', 'einvoice-provider-form.component.ts');
const formHtml = read(DIR, 'form', 'einvoice-provider-form.component.html');
const credentials = read(DIR, 'form', 'einvoice-provider-credentials.component.ts');
const credentialsHtml = read(DIR, 'form', 'einvoice-provider-credentials.component.html');
const capability = read(DIR, 'capability', 'einvoice-provider-capability.component.ts');
const capabilityHtml = read(DIR, 'capability', 'einvoice-provider-capability.component.html');
const vi = JSON.parse(raw(DIR, 'i18n', 'vi.json'));
const en = JSON.parse(raw(DIR, 'i18n', 'en.json'));

const leaves = (node, prefix = '') => Object.entries(node).flatMap(([k, v]) => (typeof v === 'object' ? leaves(v, `${prefix}${k}.`) : [`${prefix}${k}`]));
/** Thân một phương thức (đếm ngoặc từ dòng khai). */
function body(source, signature) {
  const start = source.indexOf(signature);
  assert.ok(start >= 0, `không thấy ${signature}`);
  const open = source.indexOf('{', start + signature.length - 1);
  let depth = 0;
  for (let i = open; i < source.length; i++) {
    if (source[i] === '{') depth++;
    else if (source[i] === '}' && --depth === 0) return source.slice(open, i + 1);
  }
  throw new Error(`không khớp ngoặc ${signature}`);
}
const before = (text, a, b) => { assert.ok(text.indexOf(a) >= 0, a); assert.ok(text.indexOf(b) >= 0, b); assert.ok(text.indexOf(a) < text.indexOf(b), `${a} phải đứng trước ${b}`); };

test('service: baseUrl, đường dẫn đúng hợp đồng; ba lệnh ghi qua mutation pipe; không xoá / Excel / kiểm tra kết nối', () => {
  assert.match(service, /serverAPI \+ '\/api\/main\/EInvoiceProvider'/);
  for (const path of ['/GetOverview', '/GetById/', '/GetAdapters', '/GetSetting', '/CreateEInvoiceProvider', '/Edit', '/EditSetting']) assert.ok(service.includes(path), path);
  assert.match(service, /applyMutationPipe\(this\.http\.post<[^;]+?\+ '\/CreateEInvoiceProvider', payload\)\)/);
  assert.match(service, /applyMutationPipe\(this\.http\.put<[^;]+?\+ '\/Edit', payload\)\)/);
  assert.match(service, /applyMutationPipe\(this\.http\.put<[^;]+?\+ '\/EditSetting', payload\)\)/);
  assert.doesNotMatch(service, /\/(Delete|Export|Import|BatchDelete|TestConnection)\b/);
  assert.doesNotMatch(service, /HttpParams|params:/, 'không đưa gì lên URL ngoài Id');
});

test('lớp HTTP lõi gửi thân lệnh bằng JSON.stringify không bộ lọc ⇒ null (giữ) và "" (xoá) đến máy chủ nguyên vẹn', () => {
  const crypto = raw(CORE, 'core', 'http', 'crypto.interceptor.ts');
  assert.match(crypto, /data: JSON\.stringify\(req\.body \?\? \{\}\)/);
});

test('không rò khoá: module không ghi console, không ghi kho trình duyệt trực tiếp; kho chỉ đi qua RequestIntent với dấu không chứa giá trị', () => {
  for (const [name, text] of Object.entries({ model, util, service, page, form, capability })) {
    assert.doesNotMatch(text, /console\.|localStorage|sessionStorage\.|\.setItem\(/, name);
  }
  assert.match(form, /this\.intent\.next\(providerFingerprint\(draft, this\.prefilledFrom\)\)/);
  assert.match(form, /this\.prefilledFrom = detail \? null : nowMinute\(new Date\(\)\);/);
  // Ô ngày giờ CHỈ đọc chuỗi ISO có «T»: dạng dấu cách của nowMinute hiện TRỐNG (F-1) ⇒ đổi dạng khi gán; dấu ý định so theo phút nên không đổi.
  assert.match(form, /effectiveFrom: toPickerMoment\(detail\?\.effectiveFrom \?\? this\.prefilledFrom\),/);
  assert.match(form, /effectiveTo: toPickerMoment\(detail\?\.effectiveTo\),/);
  assert.equal([...form.matchAll(/nowMinute\(/g)].length, 1, 'giá trị điền sẵn và mốc so dấu phải là một');
  assert.equal([...form.matchAll(/intent\.next\(/g)].length, 1);
  const print = body(util, 'export function providerFingerprint(');
  assert.match(print, /actionOf\(payload\.apiSecret\)/);
  assert.match(print, /actionOf\(k\.value\)/);
  assert.doesNotMatch(print, /payload\.apiSecret,|k\.value\]/);
});

test('ô khoá luôn mở trống: đổ chi tiết đặt apiSecret = null; không chỗ nào đọc giá trị khoá từ máy chủ; ô mật khẩu, tắt tự điền', () => {
  assert.match(body(form, 'private apply(detail'), /apiSecret: null,/);
  assert.doesNotMatch(form, /detail\??\.apiSecret/);
  assert.doesNotMatch(model.slice(model.indexOf('interface EInvoiceProviderConfigDTO'), model.indexOf('interface EInvoiceProviderAdapterKeyDTO')), /apiSecret|\bvalue\b/);
  // Tên đăng nhập, Khoá và khoá riêng nằm trong MỘT bảng (khối «Tài khoản và khoá»): ô mật khẩu cho `secret`, ô chữ tắt tự điền cho còn lại.
  assert.match(credentialsHtml, /<ct-field class="mb-0 g-w-100" type="password" size="sm" \[options\]="row\.options" autocomplete="off" \/>/);
  assert.match(credentialsHtml, /<ct-field class="mb-0 g-w-100" type="text" size="sm" \[options\]="row\.options" autocomplete="off" \/>/);
  assert.match(formHtml, /<form [^>]*autocomplete="off"/);
  assert.match(formHtml, /<app-einvoice-provider-credentials \[rows\]="rows" \(clear\)="toggleClear\(\$event\)" \/>/);
  // Một dòng chú dưới bảng thay «để trống để giữ» từng ô: chỉ khi Sửa VÀ có dòng đã đặt / đã khoá (không hiện khi thật không có khoá để giữ).
  assert.match(formHtml, /@else if \(isEdit && anyStored\) \{\s*<p[^>]*>\{\{ 'einvoice-provider\.credHint' \| translate \}\}<\/p>/);
  assert.match(form, /get anyStored\(\): boolean \{ return this\.rows\.some\(\(r\) => r\.status === 'set' \|\| r\.status === 'locked'\); \}/);
  const password = raw(CORE, 'ui', 'forms', 'ct-password', 'ct-password.component.ts') + raw(CORE, 'ui', 'forms', 'ct-password', 'ct-password.component.html').toString();
  assert.match(password, /new-password/);
});

test('xoá khoá khỏi bộ nhớ form: sau khi lưu xong, ERR-DUP coi là xong, khi đóng hộp và khi đổi nhà cung cấp', () => {
  const clear = body(form, 'private clearSecrets(): void');
  assert.match(clear, /name === 'apiSecret' \|\| name\.startsWith\(keyControlName\(''\)\)/);
  assert.match(clear, /setValue\(null/);
  assert.match(body(form, 'ngOnDestroy(): void'), /this\.destroyed = true;[\s\S]*this\.clearSecrets\(\)/);
  const sending = body(form, 'private async send(');
  assert.match(sending, /^\{\s*if \(this\.destroyed\) return null;/, 'hộp đã đóng thì không gửi lại sau xác nhận (khoá đã xoá)');
  assert.match(sending, /intent\.reject\(attempt\.requestId\);\s*if \(this\.destroyed\) \{\s*if \(outcome\.ok\) this\.data\.onRecorded\?\.\(\);\s*return null;/);
  assert.match(body(form, 'private async send('), /if \(outcome\.ok\) \{\s*this\.clearSecrets\(\);/);
  assert.match(body(form, 'private showDuplicate('), /this\.clearSecrets\(\);\s*return/);
  assert.match(body(form, 'private onProviderChanged(): void'), /secret\.setValue\(null/);
  const rebuild = body(form, 'private rebuildKeys(): void');
  assert.match(rebuild, /startsWith\(keyControlName\(''\)\) && !wanted\.has\(name\)\) this\.form\.removeControl\(name/, 'chỉ bỏ ô không còn dùng');
  assert.match(rebuild, /if \(kept\) \{\s*kept\.enable\(\{ emitEvent: false \}\);\s*kept\.reset\(prefillOf\(field, counts\), \{ emitEvent: false \}\);/, 'ô trùng tên dùng lại control (thay control thì ô trên màn gắn vào bản cũ) và xoá chữ đã gõ');
});

test('hộp: mã theo ý định của người dùng + khách sạn + việc; khép khi rõ, bỏ khi bị từ chối rõ; ERR-DUP đi đường riêng có truyền carriesSecret', () => {
  assert.match(form, /new RequestIntent\(appSessionStorage, pendingKey\(\s*'einvoice-provider', this\.roleContext\.accountInfo\?\.id, this\.roleContext\.currentDepartment, data\.dto \? `edit:\$\{data\.dto\.id\}` : 'create'\)\)/);
  const send = body(form, 'private async send(');
  before(send, 'this.intent.next(', 'this.service.createConfig(');
  assert.match(send, /requestId: attempt\.requestId/);
  assert.match(send, /if \(outcome\.settled\) this\.intent\.settle\(attempt\.requestId\);\s*else if \(outcome\.rejected\) this\.intent\.reject\(attempt\.requestId\);/);
  before(send, 'if (outcome.duplicate)', 'if (outcome.ok) {');
  const dup = body(form, 'private showDuplicate(');
  assert.match(dup, /isSameDuplicate\(attempt, carriesSecret\(payload\), matchesItem\(result\?\.item, payload\)\)/);
  assert.match(dup, /this\.data\.onRecorded\?\.\(\);/);
  assert.match(dup, /duplicateCheck/);
  assert.match(dup, /return null;/);
  assert.doesNotMatch(form, /intent\.(settle|reject)[^;]*load\(/);
  assert.doesNotMatch(body(form, 'load(): void'), /intent/, 'đọc lại không được đụng lần chờ');
});

test('hộp: Sửa dựng thân lệnh từ bản chi tiết đang mở (mốc đối chiếu); hai xác nhận gửi lại đúng cờ; Huỷ thì không gửi', () => {
  const send = body(form, 'private async send(');
  assert.match(send, /buildEditPayload\(raw, this\.fields, this\.cleared, '', detail!, confirmRemove\)/);
  assert.match(send, /buildCreatePayload\(raw, this\.fields, this\.cleared, '', confirmCloseId\)/);
  assert.match(send, /EINVOICE_PROVIDER_CODES\.ConfirmClose[\s\S]*?\(await this\.askClose\(result\.confirmClose\)\) \? this\.send\(result\.confirmClose\.openConfigId, confirmRemove\) : null/);
  assert.match(send, /EINVOICE_PROVIDER_CODES\.ConfirmRemove[\s\S]*?\(await this\.askRemove\(result\.confirmRemove\)\) \? this\.send\(confirmCloseId, true\) : null/);
  assert.match(body(form, 'private askRemove('), /variant: 'danger'/);
  assert.match(body(form, 'private askClose('), /variant: 'warn'/);
  assert.match(form, /return await this\.send\(null, false\);/, 'lần gửi đầu không mang cờ xác nhận nào');
});

test('hộp: khoá form khi lưu / nạp mà không mất chữ; Lưu chặn khi chưa sẵn sàng; không Xoá, không «Lưu và thêm mới»; đổi vai trò thì đóng', () => {
  assert.match(formHtml, /\[attr\.inert\]="saving \|\| state === 'loading' \? '' : null"/);
  // F-2: vòng quay «đang nạp» chỉ khi ĐANG nạp (nạp hỏng thì khung lỗi + «Thử lại» phải bấm được); nạp hỏng chỉ còn nút Đóng.
  assert.match(formHtml, /\[readonly\]="state === 'failed'" \[loading\]="state === 'loading'"/);
  assert.match(form, /if \(this\.state !== 'ready' \|\| !this\.form\.valid\) return this\.errorResult/);
  assert.match(formHtml, /\[hideSaveNew\]="true"/);
  assert.match(formHtml, /\[roleEdit\]="isEdit \? data\.roleKey\.Edit : data\.roleKey\.Create"/);
  assert.doesNotMatch(formHtml, /deleteApi|roleDelete/);
  assert.match(body(form, 'protected override onContextChanged('), /change\.kind === 'account' && !sameHotel\(this\.openedHotel, this\.roleContext\.currentDepartment\)\) this\.close\(\)/);
  assert.match(formHtml, /\[actions\]="dialogHeaderActions"/);
});

test('hộp: ô của form phẳng; ô chọn môi trường không chọn sẵn; ô «Hiệu lực đến» và công tắc chỉ khi sửa; ô bị khoá theo lockedFields', () => {
  assert.match(form, /environmentLabel: \[null, \[Validators\.required\]\]/);
  // Đợt 5: «Hiệu lực đến» và công tắc «Đang hoạt động» xuống nhóm «Tuỳ chọn khác», nhóm chỉ vẽ khi Sửa.
  assert.match(formHtml, /@if \(isEdit\) \{\s*<section class="g-fg">\s*<h3[^\n]*einvoice-provider\.sectionOther[\s\S]*?<ct-field type="datetime" \[options\]="controlOptions\.effectiveTo"[\s\S]*?<ct-field class="g-col-2" type="toggle" \[options\]="controlOptions\.isActive"/);
  assert.match(body(form, 'private rebuildKeys(): void'), /lockedControls\(this\.detail\?\.lockedFields\)\) this\.form\.get\(name\)\?\.disable/);
  assert.match(body(form, 'private rebuildOptions(): void'), /disabled: this\.form\.get\(name\)!\.disabled/);
});

test('hộp: bảng «Tài khoản và khoá» — dòng theo thứ tự Tên đăng nhập → Khoá → khoá riêng; bảng truyền trackBy; trạng thái cạnh ô, nút «Xoá giá trị» ngay dòng; ô khoá khi đã dùng có biểu tượng khoá', () => {
  const rebuild = body(form, 'private rebuildOptions(): void');
  const rows = rebuild.slice(rebuild.indexOf('this.rows = ['));
  before(rows, "key: 'apiUsername'", "key: 'apiSecret'");
  before(rows, "key: 'apiSecret'", 'this.fields.map(');
  assert.match(rows, /status: credentialStatus\(\{ storedCounts: counts, isSet: secretSet, locked: false, cleared: this\.cleared\.has\('apiSecret'\) \}\)/);
  assert.match(rows, /status: credentialStatus\(\{ storedCounts: counts, isSet: field\.isSet, locked: field\.locked, cleared: this\.cleared\.has\(name\) \}\)/);
  assert.match(rows, /canClear: canClearSecret\(this\.detail, this\.adapter, this\.providerCode\)/);
  assert.match(rows, /canClear: field\.canClear/);
  // Ô trong bảng không nhãn (tên mục ở cột «Mục»); ô ngoài bảng giữ nhãn và dấu *.
  assert.match(rebuild, /label: inTable \? '' : `\$\{this\.modulePrefix\}\.\$\{name\}`, required: !inTable && !!required\[name\]/);
  // Bảng ô nhập phải truyền trackBy theo tên control (mặc định theo số thứ tự ⇒ dựng lại / đổi nhà cung cấp ghi nhầm dòng).
  assert.match(credentialsHtml, /<g-simple-table \[columns\]="columns" \[rows\]="rows\(\)" \[trackBy\]="track" caption="einvoice-provider\.groupCredentials" dense fixed>/);
  assert.match(credentials, /readonly track = \(_index: number, row: CredentialRow\): string => row\.key;/);
  assert.match(credentialsHtml, /\(click\)="clear\.emit\(row\)"/);
  assert.match(body(form, 'toggleClear(row: CredentialRow): void'), /const name = row\.key;/);
  assert.match(formHtml, /\[suffixIcon\]="lockIcon\('templateNo'\)"[^>]*\[suffixTooltip\]="'einvoice-provider\.credLocked' \| translate"/);
  assert.match(formHtml, /\[suffixIcon\]="lockIcon\('seriesSymbol'\)"[^>]*\[suffixTooltip\]="'einvoice-provider\.credLocked' \| translate"/);
  assert.match(form, /lockIcon\(control: string\): string \{ return lockedControls\(this\.detail\?\.lockedFields\)\.includes\(control\) \? 'lock' : ''; \}/);
  // Câu giải thích Môi trường / https đi vào ⓘ cạnh nhãn, không còn dòng chú dưới ô.
  assert.match(formHtml, /\[labelTooltip\]="'einvoice-provider\.environmentNote' \| translate"/);
  assert.match(formHtml, /\[labelTooltip\]="'einvoice-provider\.endpointNote' \| translate"/);
  assert.doesNotMatch(formHtml, /\[note\]=/);
});

test('hộp: bộ giả lập theo Môi trường (decisions #33) — đổi Môi trường dựng lại mục Nhà cung cấp; giả lập + Thật ⇒ xoá chọn, báo dưới ô bằng khoá riêng; ô đang khoá thì giữ; lỗi máy chủ EnvironmentLabel về ô Môi trường', () => {
  assert.match(form, /this\.form\.get\('environmentLabel'\)!\.valueChanges\.pipe\(takeUntilDestroyed\(this\.destroyRef\)\)\.subscribe\(\(\) => this\.onEnvironmentChanged\(\)\)/);
  const env = body(form, 'private onEnvironmentChanged(): void');
  assert.match(env, /this\.providerChoices = providerOptions\(this\.adapters, this\.detail\?\.providerCode, provider\.disabled \? null : environment\)/);
  before(env, 'this.testOnlyCleared = true', 'provider.setValue(null)');
  assert.match(env, /provider\.enabled && !isProviderAllowed\(provider\.value, environment\)/);
  assert.match(env, /provider\.markAsTouched\(\)/);
  assert.match(form, /providerCode: \[null, \[\(c: AbstractControl\) => \(textOf\(c\.value\) === '' \? \{ required: this\.testOnlyCleared \? \{ messageKey: 'einvoice-provider\.simulatorRealCleared' \} : true \} : null\)\]\]/);
  assert.match(body(form, 'private apply(detail: EInvoiceProviderConfigDetailDTO | null): void'), /this\.testOnlyCleared = false;\s*this\.providerChoices = providerOptions\(this\.adapters, detail\?\.providerCode, detail\?\.environmentLabel\)/);
  assert.match(body(form, 'private onProviderChanged(): void'), /if \(this\.providerCode\) this\.testOnlyCleared = false/);
  assert.match(body(form, 'private async send('), /const control = serverFieldControl\(outcome\.field, this\.fields\);\s*if \(control && this\.form\.get\(control\)\?\.enabled\) return \{ \.\.\.\(res as object\), field: control \}/);
  assert.match(util, /'apiSecret', 'environmentLabel'\]\.includes\(name\)/);
  assert.match(model, /EINVOICE_TEST_ONLY_PROVIDERS: readonly string\[\] = \['SIMULATOR'\]/);
  for (const lang of [vi, en]) assert.ok(lang['einvoice-provider'].simulatorRealCleared, 'khoá i18n đủ vi + en');
});

test('trang: quyền khớp script SSO, fail-closed; nút theo đúng quyền; bảng gọn một trang 100 dòng, thứ tự thẻ; không sắp, không hàng tìm, không chọn dòng / Xuất / Nhập / Xoá', () => {
  const sql = raw(SQL);
  const actions = [...sql.matchAll(/\(N'EInvoiceProvider', N'([A-Za-z]+)'/g)].map((x) => x[1]);
  assert.deepEqual(actions, ['Index', 'Create', 'Edit', 'EditSetting']);
  assert.match(model, /EINVOICE_PROVIDER_ROLE_ACTIONS = \['Index', 'Create', 'Edit', 'EditSetting'\]/);
  assert.match(page, /for \(const a of EINVOICE_PROVIDER_ROLE_ACTIONS\) this\.roleKey\[a\] \?\?= `__no-role-\$\{a\}__`/);
  assert.match(page, /moduleName = 'EInvoiceProvider'/);
  assert.match(page, /editRow\(\(el: EInvoiceProviderConfigDTO\) => this\.openConfig\(el\), this\.roleKey\.Edit\)/);
  assert.match(body(page, 'openConfig(row'), /if \(!this\.hasRole\(row \? this\.roleKey\.Edit : this\.roleKey\.Create\)\) return;/);
  assert.match(page, /return \[this\.moduleName, 'EInvoiceSetting'\]; \}/, 'nút Lịch sử của trang gồm cả thiết lập');
  assert.match(page, /override openHistory\(el: any, objectName: string \| string\[\] = this\.moduleName\): void \{ super\.openHistory\(el, objectName\); \}/, 'lịch sử một dòng không lẫn nhật ký thiết lập trùng Id');
  assert.match(page, /this\.historyRowAction,/);
  assert.match(page, /get canEditSetting\(\): boolean \{ return this\.hasRole\(this\.roleKey\.EditSetting\); \}/);
  assert.match(pageHtml, /@if \(canCreate\) \{\s*<g-button size="sm" icon="add"/);
  assert.match(pageHtml, /@if \(canEditSetting\) \{\s*<div class="g-form-actions">/);
  // Bảng gọn (decisions #41): năm cột + thao tác, không ô lọc / sắp, không phân trang / ghim cột, nút dòng hiện thẳng.
  const providerBlock = page.slice(page.indexOf('readonly providerColumns'), page.indexOf('readonly trackConfig'));
  assert.deepEqual([...providerBlock.matchAll(/\{ key: '([A-Za-z]+)'/g)].map((x) => x[1]), ['providerCode', 'series', 'environmentLabel', 'effective', 'state', 'action']);
  assert.doesNotMatch(providerBlock, /sortable|find|hidden|sticky/);
  assert.doesNotMatch(page, /colSelect|find:|exportBtn|importBtn|deleteRow|bulk|colStt|colAction|\bcol\(/);
  assert.match(pageHtml, /<g-simple-table \[columns\]="providerColumns" \[rows\]="listData" \[trackBy\]="trackConfig"[^>]*\bdense\b/);
  assert.doesNotMatch(pageHtml, /g-table-template|g-table-footer|mat-paginator|isShowFindRow/);
  assert.match(pageHtml, /<g-row-actions \[actions\]="rowActions" \[element\]="row" \[roleCheck\]="hasRole\.bind\(this\)" \/>/);
  assert.match(page, /\{ \.\.\.this\.historyRowAction, out: true \}/, 'Lịch sử hiện thẳng, không menu «…» một mục');
  // Một trang cỡ tối đa (100) đủ cho mọi cấu hình; không đọc / ghi địa chỉ trang; vượt thì báo «Hiện n / tổng».
  assert.match(page, /return EINVOICE_PROVIDER_PAGE_SIZE; \}/);
  assert.match(page, /override isChangeUrl = false;/);
  assert.match(page, /override isPathToParrams = false;/);
  assert.match(model, /EINVOICE_PROVIDER_PAGE_SIZE = 100;/);
  assert.match(body(page, 'override searchPageApi()'), /paged<EInvoiceProviderConfigDTO>\(res\)\.total/);
  assert.match(pageHtml, /@if \(listTotal > listData\.length\)/);
  // Không còn g-table-template tự gọi lần nạp đầu ⇒ trang tự gọi trong ngOnInit (không thì thẻ kẹt ở khung chờ).
  assert.match(body(page, 'override ngOnInit()'), /super\.ngOnInit\(\);[\s\S]*this\.searchPage\(\);[\s\S]*this\.loadOverview\(\);/);
  // Thứ tự thẻ: Nhà cung cấp → Thiết lập → Nguồn tra cứu MST → Bộ chuyển đổi (chỉ xem, đứng cuối).
  before(pageHtml, 'einvoice-provider.cardProvider', 'einvoice-provider.cardSetting');
  before(pageHtml, 'einvoice-provider.cardSetting', '<app-e-invoice-tax-lookup-source-card');
  before(pageHtml, '<app-e-invoice-tax-lookup-source-card', 'einvoice-provider.cardAdapters');
  // Hai cột chữ dài của bộ chuyển đổi xuống dòng, không cắt «…».
  const adapterBlock = page.slice(page.indexOf('readonly adapterColumns'), page.indexOf('readonly trackAdapter'));
  assert.doesNotMatch(adapterBlock, /ellipsis/);
  assert.match(adapterBlock, /value: \(a\) => capabilityText\(a, '1'\)/);
  assert.match(adapterBlock, /value: \(a\) => capabilityText\(a, '20'\)/);
});

test('thiết lập: khoá form khi lưu; đọc lại + gộp TRƯỚC khi lấy mã; bản đọc lại không đụng lần chờ; khép / bỏ theo kết cục; ERR-DUP LUÔN cảnh báo + đọc lại, không báo «đã lưu»', () => {
  assert.match(pageHtml, /\[attr\.inert\]="settingSaving \|\| settingLoading \? '' : null"/);
  const save = body(page, 'async saveSetting(): Promise<void>');
  before(save, 'await this.mergeLatestSetting(hotel)', 'intent.next(');
  before(save, 'intent.next(', 'this.service.saveSetting(');
  assert.match(save, /if \(outcome\.settled\) intent\.settle\(attempt\.requestId\);\s*else if \(outcome\.rejected\) intent\.reject\(attempt\.requestId\);/);
  assert.match(save, /if \(outcome\.duplicate\) \{\s*this\.settingNote = this\.t\('duplicateCheck'\);\s*await this\.mergeLatestSetting\(hotel\);\s*return;\s*\}/);
  before(save, 'if (outcome.duplicate)', 'settingSaved');
  assert.doesNotMatch(page, /isSameDuplicate/);
  assert.doesNotMatch(body(page, 'private async mergeLatestSetting(hotel: number | null)'), /intent/i);
  assert.doesNotMatch(body(page, 'private applySetting('), /Intent\b|settingIntent/);
  assert.match(page, /pendingKey\(this\.modulePrefix, this\.roleContext\.accountInfo\?\.id, this\.roleContext\.currentDepartment, 'setting'\)/);
  assert.match(body(page, 'private switchHotel(): void'), /this\.settingIntent = this\.newSettingIntent\(\);/);
  // A-145: chỉ phản ứng khi khách sạn THẬT SỰ đổi; đang Lưu ⇒ để vòng Lưu dừng rồi mới nạp lại (luồng chạy thật: einvoice-provider-setting-flow.test.mjs).
  assert.match(body(page, 'protected override onContextChanged('), /change\.kind !== 'account' \|\| sameHotel\(this\.settingHotel, this\.roleContext\.currentDepartment\)\) return;/);
  assert.match(page, /canLeave\(\): boolean \| Observable<boolean>/);
  assert.match(page, /@HostListener\('window:beforeunload'/);
  assert.match(pageHtml, /\[disabled\]="!canSaveSetting"/);
  assert.match(page, /return this\.canEditSetting && !!this\.setting && !this\.settingLoading && !this\.settingSaving && \(this\.settingChanged \|\| this\.settingUnconfirmed\);/);
  assert.match(body(page, 'private applySetting('), /if \(this\.canEditSetting\) this\.settingForm\.enable[\s\S]*?else this\.settingForm\.disable/);
});

test('trang: dải Thử / chưa cấu hình theo cờ máy chủ; đóng hộp thì nạp lại lưới + đầu trang và cảnh báo mất hiệu lực; bảng khả năng không hiện mức bằng chứng', () => {
  assert.match(pageHtml, /@if \(overview\?\.isTestEnvironment\) \{\s*<div class="g-note g-note--error"/);
  assert.match(pageHtml, /@if \(overview && !overview\.hasEffectiveConfig\)/);
  assert.match(body(page, 'private afterConfigDialog(): void'), /this\.searchPage\(\);\s*this\.loadOverview\(true\);/);
  assert.match(page, /announceLoss && had && !dto\.hasEffectiveConfig\) this\.gSnack\.warn/);
  assert.match(capability, /capabilityOptions\(\s*this\.data\.adapter/);
  assert.doesNotMatch(capability + capabilityHtml, /evidence/);
  assert.doesNotMatch(page + pageHtml + form + formHtml, /evidence|testConnection/i);
});

test('hộp cấu hình: bảng «Tài khoản và khoá» là thành phần trình bày OnPush ⇒ cha chỉ được dựng \`rows\` bằng MẢNG MỚI (không sửa tại chỗ); dải lỗi chặn đầu thân có chú thích NOFIELD-OK kèm lý do', () => {
  assert.match(credentials, /changeDetection: ChangeDetectionStrategy\.OnPush/);
  assert.match(credentials, /readonly rows = input\.required<readonly CredentialRow\[\]>\(\);/);
  // Mọi chỗ gán là phép gán mảng literal; không đẩy / cắt / sắp xếp / đổi trường của dòng tại chỗ (OnPush sẽ không vẽ lại).
  assert.equal((form.match(/this\.rows = \[/g) ?? []).length, (form.match(/this\.rows =/g) ?? []).length, 'mọi phép gán rows là mảng mới');
  assert.doesNotMatch(form, /this\.rows\.(push|splice|pop|shift|unshift|sort|reverse)\(|this\.rows\[[^\]]+\]\.\w+ =[^=]/);
  assert.match(raw(DIR, 'form', 'einvoice-provider-form.component.html'), /<!-- NOFIELD-OK: [^\s-][^>]*-->\s*@if \(topNote\) \{/);
});

test('hộp cấu hình: chữ đã dịch sẵn (tên «Thử» / «Thật», nhãn cột «Mục») dựng lại khi đổi ngôn ngữ lúc hộp mở; huỷ đăng ký khi đóng', () => {
  assert.match(body(form, 'ngOnInit(): void'), /this\.translate\.onLangChange\.pipe\(takeUntilDestroyed\(this\.destroyRef\)\)\.subscribe\(\(\) => this\.onLangChanged\(\)\)/);
  const changed = body(form, 'private onLangChanged(): void');
  assert.match(changed, /this\.environmentChoices = this\.buildEnvironmentChoices\(\);/);
  assert.match(changed, /this\.rebuildOptions\(\);/, 'rows (nhãn cột Mục) dựng lại cùng ô');
  assert.doesNotMatch(changed, /this\.load\(|this\.form\.(reset|patchValue|setValue)|this\.cleared\./, 'đổi ngôn ngữ không nạp lại, không đụng giá trị đang nhập hay dòng chờ xoá');
  assert.match(body(form, 'private buildEnvironmentChoices(): { id: number; name: string }[] {'), /this\.t\('environment\.trial'\)[\s\S]*this\.t\('environment\.real'\)/);
});

test('hộp bảng khả năng (M5/M6): MỘT ct-info bảng viền một cặp mỗi hàng, nhóm theo việc, trạng thái rỗng, chân hộp chỉ «Đóng»; i18n đủ khoá nhóm, không còn khoá của bản mẫu / bảng hai cột', () => {
  assert.match(capabilityHtml, /<ct-info \[options\]="options" layout="table" \[bordered\]="true" \[columns\]="1" \[labelWidth\]="labelWidth" \/>/);
  assert.match(capabilityHtml, /<g-empty-state icon="fact_check" title="einvoice-provider\.capabilityEmpty" \/>/);
  assert.match(capability, /labelWidth = '232px'/);
  // Chữ nhóm + câu «không có» dựng bằng translate.instant ⇒ phải dựng lại khi đổi ngôn ngữ lúc hộp mở (cùng lỗi fe-review của hộp Sửa ánh xạ mức thuế, decisions #44) và huỷ đăng ký khi đóng.
  assert.match(capability, /this\.translate\.onLangChange\.pipe\(takeUntilDestroyed\(this\.destroyRef\)\)\.subscribe\(\(\) => this\.build\(\)\)/);
  assert.doesNotMatch(capabilityHtml, /<table|g-table/, 'không còn bảng hai cột vẽ tay');
  assert.equal((capabilityHtml.match(/<g-button/g) ?? []).length, 1, 'chân hộp chỉ một nút «Đóng»');
  assert.match(capabilityHtml, /<g-button type="text" color="neutral" shape="pill" icon="close" \(click\)="close\(\)">/);
  assert.match(pageHtml + page, /panelClass: 'dialog-xl'/);
  assert.match(util, /export function capabilityOptions\(/);
  assert.doesNotMatch(util, /capabilityRows/);
  const have = new Set(leaves(vi));
  for (const key of ['issue', 'revise', 'content', 'party', 'keys', 'other']) assert.ok(have.has(`einvoice-provider.capGroup.${key}`), key);
  assert.ok(have.has('einvoice-provider.capabilityEmpty'));
  for (const key of ['capabilityName', 'capabilityValue', 'sample.bar']) assert.ok(!have.has(`einvoice-provider.${key}`), `khoá thừa ${key}`);
});

test('route + RouterLink khớp script SSO; trang có canDeactivate', () => {
  const routes = read(ROUTES_FILE);
  assert.match(routes, /path: 'einvoice-provider',\s*loadComponent: \(\) => import\('\.\/einvoice-provider\/einvoice-provider\.component'\)\.then\(c => c\.EInvoiceProviderComponent\),\s*canDeactivate: \[\(page[^\]]*page\.canLeave\(\)\]/);
  assert.match(raw(SQL), /N'einvoice-provider'/);
});

test('i18n: vi / en cùng khoá; mọi khoá mã và mẫu HTML dùng đều có', () => {
  assert.deepEqual(leaves(vi).sort(), leaves(en).sort());
  const have = new Set(leaves(vi));
  const all = [page, pageHtml, form, formHtml, capability, capabilityHtml].join('\n');
  const used = new Set([
    ...[...all.matchAll(/'(einvoice-provider\.[A-Za-z0-9.]+[A-Za-z0-9])'/g)].map((x) => x[1]),
    ...[...(page + form).matchAll(/\bthis\.t\('([A-Za-z0-9.]+[A-Za-z0-9])'/g)].map((x) => `einvoice-provider.${x[1]}`),
  ]);
  for (const key of used) if (key !== 'einvoice-provider.range') assert.ok(have.has(key), key);
  for (const state of ['effective', 'pending', 'closed', 'off']) assert.ok(have.has(`einvoice-provider.stateName.${state}`), state);
  for (const key of ['title', 'helpTitle', 'helpBody', 'providerCode', 'templateNo', 'seriesSymbol', 'environmentLabel', 'effectiveFrom', 'effectiveTo', 'state', 'apiEndpoint', 'apiUsername', 'apiSecret', 'isActive', 'usedCount',
    'maxLinesPerInvoice', 'maxOrdersPerInvoice', 'lateInvoiceWarnDays', 'maxIssueAttempts', 'retentionYears', 'sendBuyerIdToProvider']) assert.ok(have.has(`einvoice-provider.${key}`), key);
  for (const key of ['maxLinesPerInvoice', 'maxOrdersPerInvoice', 'lateInvoiceWarnDays', 'maxIssueAttempts', 'retentionYears']) assert.ok(have.has(`einvoice-provider.range.${key}`), key);
  assert.equal(vi['einvoice-provider'].saved, 'Đã lưu cấu hình nhà cung cấp');
  assert.equal(vi['einvoice-provider'].settingSaved, 'Đã lưu thiết lập hoá đơn điện tử');
});
