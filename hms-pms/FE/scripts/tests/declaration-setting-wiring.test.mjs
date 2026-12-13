// =============================================================================
// declaration-setting-wiring.test.mjs — canh NỐI DÂY của trang «Hạn khai báo và thời hạn lưu» (MOD-07 · F-07-05) bằng cách đọc mã nguồn (component Angular không dựng được trong node thuần):
//   (1) service: baseUrl `/api/main/DeclarationSetting`, hai lệnh đọc + PUT /Edit qua applyMutationPipe; không xoá / Excel (A-100);
//   (2) component: quyền fail-closed + khoá ô khi thiếu Edit (R-07-05-22); bảy control đúng khoá util; cặp giờ kiểm lại khi đổi ô trên (R-07-05-9);
//       Lưu = đọc lại → gộp ô chưa chạm (lessons #20) → SaveIntent.next(nội dung đang cầm, nội dung gửi, mốc) → PUT; khép ý định CHỈ sau Thành công; so mốc CHỈ lúc nạp; ERR-DUP không đổ kết quả cũ; form `inert` khi đang lưu / nạp lại; lỗi máy chủ đặt dưới đúng ô;
//   (3) mẫu: bảy ô đúng loại, MỘT nút Lưu, ba ô số luôn vẽ đủ + «Thử lại», ẩn nút khi thiếu quyền; (4) route + canDeactivate; (5) i18n vi + en đủ khoá.
//   Giới hạn nói thẳng: kiểm CHUỖI mã nguồn, KHÔNG dựng component / gọi BE; hình dạng thật trên trình duyệt: CHƯA KIỂM.
//   Đột biến thử trên BẢN SAO (không sửa mã thật): `DECLARATION_SETTING_WIRING_DIR` (thư mục module), `DECLARATION_SETTING_WIRING_ROUTES` (main.routes.ts) ⇒ test tương ứng PHẢI đỏ (lessons #3).
//   Chạy: `node --test scripts/tests/declaration-setting-wiring.test.mjs`.
// =============================================================================

import test from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import { APP } from './_ts-loader.mjs';

const DIR = process.env.DECLARATION_SETTING_WIRING_DIR || join(APP, 'features', 'main', 'declaration-setting');
const ROUTES_FILE = process.env.DECLARATION_SETTING_WIRING_ROUTES || join(APP, 'features', 'main', 'main.routes.ts');
// Bỏ chú thích khối, chú thích dòng `//` và `<!-- -->` để chỉ soi MÃ.
const code = (text) => text.replace(/<!--[\s\S]*?-->/g, '').replace(/\/\*[\s\S]*?\*\//g, '').replace(/^\s*\/\/.*$/gm, '').replace(/\s\/\/.*$/gm, '');
const read = (...p) => code(readFileSync(join(DIR, ...p), 'utf8'));

const service = read('declaration-setting.service.ts');
const component = read('declaration-setting.component.ts');
const html = read('declaration-setting.component.html');
const util = read('declaration-setting.util.ts');
const routes = code(readFileSync(ROUTES_FILE, 'utf8'));
const i18n = (lang) => JSON.parse(readFileSync(join(DIR, 'i18n', `${lang}.json`), 'utf8'));
const leaves = (obj, prefix = '') => Object.entries(obj).flatMap(([k, v]) => (v !== null && typeof v === 'object' ? leaves(v, `${prefix}${k}.`) : [`${prefix}${k}`])).sort();
/** Thân hàm từ `signature` tới dòng `}` thụt hai dấu cách đầu tiên. */
const bodyOf = (signature) => new RegExp(`${signature}[\\s\\S]*?\\n  \\}`).exec(component)?.[0] ?? '';

const KEYS = ['domesticCutoffTime', 'domesticNextDayDeadlineTime', 'foreignDeadlineHours', 'exportFileRetentionHours', 'recordRetentionYears', 'noIdAgeThreshold', 'formatCode'];

test('service: baseUrl /api/main/DeclarationSetting; đọc qua applyDefaultPipe; PUT /Edit qua applyMutationPipe (KHÔNG retry); không xoá / Excel / danh sách', () => {
  assert.match(service, /serverAPI \+ '\/api\/main\/DeclarationSetting'/);
  assert.match(service, /applyDefaultPipe\(this\.http\.get<.+>\(this\.url \+ '\/GetSetting'\)\)/);
  assert.match(service, /applyDefaultPipe\(this\.http\.get<.+>\(this\.url \+ '\/GetGuestKindCounts'\)\)/);
  assert.match(service, /applyMutationPipe\(this\.http\.put<.+>\(this\.url \+ '\/Edit', payload\)\)/);
  assert.doesNotMatch(service, /delete|batch|export\(|Import|searchPaged/);
});

test('component: moduleName = controller; quyền fail-closed Index / Edit; thiếu Edit ⇒ khoá ô và «đang sửa dở» không tính', () => {
  assert.match(component, /moduleName = 'DeclarationSetting'/);
  assert.match(component, /for \(const a of \['Index', 'Edit'\]\) this\.roleKey\[a\] \?\?= `__no-role-\$\{a\}__`/);
  assert.match(component, /get canEdit\(\): boolean \{ return this\.hasRole\(this\.roleKey\.Edit\); \}/);
  assert.match(component, /if \(this\.canEdit\) this\.form\.enable\(\{ emitEvent: false \}\);\s*else this\.form\.disable\(\{ emitEvent: false \}\);/);
  assert.match(component, /get hasUnsaved\(\): boolean \{ return this\.canEdit && this\.changed; \}/);
});

test('form: đúng bảy control khớp DECLARATION_SETTING_KEYS; ô giờ có định dạng + cặp giờ; bốn ô số bắt buộc + miền; đổi giờ trong ngày ⇒ kiểm lại giờ hôm sau', () => {
  const group = /this\.fb\.group\(\{[\s\S]*?\n  \}\);/.exec(component)?.[0] ?? '';
  assert.deepEqual([...group.matchAll(/^\s{4}(\w+): \[/gm)].map((m) => m[1]), KEYS);
  for (const key of KEYS) assert.match(util, new RegExp(`'${key}'`), key);
  assert.match(group, /domesticCutoffTime: \[null, \[Validators\.required, patternWithMessage\(TIME_PATTERN/);
  assert.match(group, /domesticNextDayDeadlineTime: \[null, \[Validators\.required, patternWithMessage\(TIME_PATTERN[^\]]*nextDayBeforeCutoff\]\]/);
  for (const key of KEYS.slice(2, 6)) assert.match(group, new RegExp(`${key}: \\[null, integerRange\\('${key}'`), key);
  assert.match(component, /return \[Validators\.required, rangeWithMessage\(min, max, messageKey\)/);
  assert.match(component, /get\('domesticCutoffTime'\)!\.valueChanges[\s\S]{0,200}get\('domesticNextDayDeadlineTime'\)!\.updateValueAndValidity\(\)/);
});

test('Lưu: đọc lại + gộp ô chưa chạm TRƯỚC khi gửi; mã lấy từ SaveIntent theo mốc vừa đọc TRƯỚC khi gọi API; khép ý định chỉ sau Thành công; lỗi máy chủ đặt dưới ô', () => {
  const save = bodyOf('async save\\(\\)');
  assert.match(save, /if \(!this\.canSaveNow\)/);
  const order = ['const held = fingerprintOf(this.form.getRawValue());', 'const serverMark = await this.mergeLatest(hotelId);', 'if (serverMark === null) return;', 'const requestId = this.intent.next(held, fingerprintOf(values), serverMark);',
    'this.service.saveSetting(buildPayload(values, requestId))', 'if (!outcome.ok)', 'placeServerFieldError(this.form, outcome.field, outcome.message)', 'this.intent.finish();',
    'if (result?.item && !result.isDuplicate) this.apply(result.item);', 'this.loadSetting()'];
  let at = -1;
  for (const step of order) {
    const next = save.indexOf(step);
    assert.ok(next > at, `thiếu hoặc sai thứ tự: ${step}`);
    at = next;
  }
  assert.equal(component.split('this.intent.finish()').length - 1, 1, 'chỉ khép ý định ở nhánh Thành công');
  const merge = bodyOf('private async mergeLatest');
  assert.match(merge, /this\.form\.patchValue\(mergeUntouched\(this\.form\.getRawValue\(\), this\.saved, latest\)\)/);
  assert.match(merge, /if \(this\.form\.valid\) return serverMarkOf\(fresh\);/);
  // Đường Lưu KHÔNG so mốc: lần ghi đã vào mà mất phản hồi luôn đổi mốc, bỏ mã ở đó là ghi lần hai và đè người khác (R-07-05-20).
  assert.doesNotMatch(merge + save, /intent\.observe|this\.apply\(fresh\)/);
  assert.equal(save.split('this.apply(').length - 1, 1, 'ERR-DUP không đổ kết quả cũ vào form');
});

test('lần chờ: dựng SaveIntent trên phiên trình duyệt của lõi theo vai trò TRƯỚC khi nạp; so mốc CHỈ ở apply (nạp trang / «Tải lại»)', () => {
  const init = bodyOf('override ngOnInit\\(\\)');
  const built = init.indexOf('this.intent = new SaveIntent(appSessionStorage, PENDING_KEY + this.roleContext.currentRoleCodePath);');
  assert.ok(built >= 0 && built < init.indexOf('this.loadSetting();'), 'dựng trước khi nạp');
  assert.match(bodyOf('private apply\\(dto'), /this\.intent\.observe\(serverMarkOf\(dto\)\);/);
  assert.equal(component.split('.observe(').length - 1, 1, 'một chỗ gọi duy nhất');
  assert.doesNotMatch(component, /(?<![.\w])sessionStorage\.|localStorage/);
});

test('khoá form khi đang lưu HOẶC đang nạp lại: `inert` trên form (không disable — còn đặt lỗi dưới ô)', () => {
  assert.match(component, /get locked\(\): boolean \{ return this\.saving \|\| this\.loading; \}/);
  assert.match(html, /<form [^>]*\[attr\.inert\]="locked \? '' : null"/);
  const save = bodyOf('async save\\(\\)');
  assert.ok(save.indexOf('this.saving = true;') < save.indexOf('this.mergeLatest('), 'khoá trước khi đọc lại');
  assert.ok(save.indexOf('this.loadSetting()') < save.indexOf('this.saving = false;'), 'cờ nạp bật trước khi nhả cờ lưu');
  assert.match(bodyOf('loadSetting\\(\\): void'), /^loadSetting\(\): void \{\s*this\.loadRequest\?\.unsubscribe\(\);\s*this\.loading = true;/);
});

test('mẫu: đúng loại ô, MỘT nút Lưu (khoá theo canSaveNow), «Đặt lại» chỉ khi đã đổi, cả hai ẩn khi thiếu quyền; pill «Đang dùng mặc định»', () => {
  for (const key of ['domesticCutoffTime', 'domesticNextDayDeadlineTime']) assert.match(html, new RegExp(`<ct-field type="time"[^>]*controlOptions\\['${key}'\\]`), key);
  for (const key of KEYS.slice(2, 6)) assert.match(html, new RegExp(`<ct-field type="number"[^>]*controlOptions\\['${key}'\\]`), key);
  assert.match(html, /<ct-field type="select"[^>]*controlOptions\['formatCode'\][^>]*\[dataSource\]="formatChoices"[^>]*\[isNumber\]="false"/);
  assert.equal(html.split("'declaration-setting.save' |").length - 1, 1);
  assert.match(html, /\[disabled\]="!canSaveNow"[^>]*\(click\)="save\(\)"/);
  assert.match(html, /@if \(canEdit\) \{\s*<div class="g-form-actions">\s*@if \(changed\) \{/);
  assert.match(html, /<p class="g-card__subtitle g-cluster"><span>\{\{ dto\.hotelName \}\}<\/span>@if \(dto\.isDefault\)[\s\S]{0,80}declaration-setting\.usingDefaults/);
});

test('thẻ số: ba ô LUÔN vẽ (không nằm trong @if tải / lỗi), lỗi có «Thử lại»; không có ô nhập mã quốc tịch (R-07-05-12)', () => {
  for (const key of ['vietnamCount', 'foreignCount', 'unknownCount']) assert.match(html, new RegExp(`countText\\(counts\\?\\.${key}\\)`), key);
  assert.match(html, /<div class="g-stat-tiles"[^>]*>\s*<div class="g-stat-tile">/);
  assert.match(html, /@if \(countsFailed\)[\s\S]*?\(click\)="loadCounts\(\)"/);
  assert.doesNotMatch(component + html, /nationalityId|IsDomestic|isDomestic/);
  assert.match(bodyOf('loadCounts\\(\\): void'), /if \(counts\) this\.counts = counts;/);
});

test('route declaration-setting nạp đúng component và hỏi trước khi rời trang', () => {
  const block = /path: 'declaration-setting',[\s\S]*?\n  \}/.exec(routes)?.[0] ?? '';
  assert.match(block, /import\('\.\/declaration-setting\/declaration-setting\.component'\)\.then\(c => c\.DeclarationSettingComponent\)/);
  assert.match(block, /canDeactivate: \[[\s\S]*?page\.canLeave\(\)\]/);
});

test('i18n: vi và en cùng bộ khoá; mọi khoá mã dùng đều có (kể cả ghi chú theo từng ô và bốn câu miền)', () => {
  const vi = leaves(i18n('vi'));
  assert.deepEqual(vi, leaves(i18n('en')));
  const have = new Set(vi);
  const used = [
    ...[...(component + html).matchAll(/'declaration-setting\.([\w.]+)'/g)].map((m) => `declaration-setting.${m[1]}`),
    ...[...component.matchAll(/this\.t\('([\w.]+)'/g)].map((m) => `declaration-setting.${m[1]}`),
    ...KEYS.map((k) => `declaration-setting.${k}`),
    ...KEYS.map((k) => `declaration-setting.note.${k}`),
    'declaration-setting.title', 'declaration-setting.helpTitle', 'declaration-setting.helpBody',
  ].filter((k) => !k.endsWith(':') && !k.endsWith('.'));
  const missing = [...new Set(used)].filter((k) => !have.has(k) && !k.startsWith('declaration-setting.pending'));
  assert.deepEqual(missing, []);
});
