// =============================================================================
// notification-setting-wiring.test.mjs — canh NỐI DÂY của trang «Tham số gửi thông báo» (MOD-14 · F-14-03) bằng cách đọc mã nguồn (component Angular không dựng được trong node thuần):
//   (1) service: baseUrl `/api/main/NotificationSetting`, đọc + PUT /Edit qua applyMutationPipe; không xoá / Excel / nhà cung cấp (A-101);
//   (2) component: quyền fail-closed + khoá ô khi thiếu Edit (R-14-03-34); chín control đúng khoá util; Lưu = đọc lại → gộp ô chưa chạm (lessons #20) → payload kèm cờ theo xác nhận → hỏi khi CONFIRM_REQUIRED, từ chối ⇒ dừng;
//       lỗi kiểm chéo hiện ở thẻ, lỗi ô đặt dưới đúng ô; rời trang dùng guard + beforeunload của lõi; (3) mẫu: chín ô, MỘT nút Lưu, ẩn khi thiếu quyền, dải mặc định;
//   (4) route + guard; (5) i18n vi + en đủ khoá, nhãn ô khớp nhãn trong câu lỗi của máy chủ.
//   Giới hạn nói thẳng: kiểm CHUỖI mã nguồn, KHÔNG dựng component / gọi BE; hình dạng thật trên trình duyệt: CHƯA KIỂM.
//   Đột biến thử trên BẢN SAO (không sửa mã thật): `NOTIFICATION_SETTING_WIRING_DIR` (thư mục module), `NOTIFICATION_SETTING_WIRING_ROUTES` (main.routes.ts) ⇒ test tương ứng PHẢI đỏ (lessons #3).
//   Chạy: `node --test scripts/tests/notification-setting-wiring.test.mjs`.
// =============================================================================

import test from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import { APP, ROOT } from './_ts-loader.mjs';

const DIR = process.env.NOTIFICATION_SETTING_WIRING_DIR || join(APP, 'features', 'main', 'notification-setting');
const ROUTES_FILE = process.env.NOTIFICATION_SETTING_WIRING_ROUTES || join(APP, 'features', 'main', 'main.routes.ts');
const RULES_FILE = join(ROOT, '..', 'BE', 'Modules', 'App.Modules.PMS', 'Application', 'NotificationSettingRules.cs');
// Bỏ chú thích khối, chú thích dòng `//` và `<!-- -->` để chỉ soi MÃ.
const code = (text) => text.replace(/<!--[\s\S]*?-->/g, '').replace(/\/\*[\s\S]*?\*\//g, '').replace(/^\s*\/\/.*$/gm, '').replace(/\s\/\/.*$/gm, '');
const read = (...p) => code(readFileSync(join(DIR, ...p), 'utf8'));

const service = read('notification-setting.service.ts');
const component = read('notification-setting.component.ts');
const html = read('notification-setting.component.html');
const model = read('notification-setting.model.ts');
const routes = code(readFileSync(ROUTES_FILE, 'utf8'));
const i18n = (lang) => JSON.parse(readFileSync(join(DIR, 'i18n', `${lang}.json`), 'utf8'));
const leaves = (obj, prefix = '') => Object.entries(obj).flatMap(([k, v]) => (v !== null && typeof v === 'object' ? leaves(v, `${prefix}${k}.`) : [`${prefix}${k}`])).sort();
/** Thân hàm từ `signature` tới dòng `}` thụt hai dấu cách đầu tiên. */
const bodyOf = (signature) => new RegExp(`${signature}[\\s\\S]*?\\n  \\}`).exec(component)?.[0] ?? '';

const NUMBER_KEYS = ['groupThreshold', 'retryCount', 'retryIntervalMinutes', 'retryWindowHours', 'batchWaitRetryCount', 'batchWaitMinutes', 'scanIntervalMinutes', 'addressRetentionDays'];
const KEYS = [...NUMBER_KEYS, 'sendChannelOrderNotices'];

test('service: baseUrl /api/main/NotificationSetting; đọc qua applyDefaultPipe; PUT /Edit qua applyMutationPipe (KHÔNG retry); không xoá / Excel / danh sách / thời gian chờ', () => {
  assert.match(service, /serverAPI \+ '\/api\/main\/NotificationSetting'/);
  assert.match(service, /applyDefaultPipe\(this\.http\.get<.+>\(this\.url \+ '\/GetSetting'\)\)/);
  assert.match(service, /applyMutationPipe\(this\.http\.put<.+>\(this\.url \+ '\/Edit', payload\)\)/);
  assert.doesNotMatch(service, /delete|batch|export\(|Import|searchPaged|Verify/);
  assert.doesNotMatch(model + html + component, /providerTimeout/i);
});

test('component: moduleName = controller; quyền fail-closed Index / Edit; thiếu Edit ⇒ khoá ô và «đang sửa dở» không tính', () => {
  assert.match(component, /moduleName = 'NotificationSetting'/);
  assert.match(component, /for \(const a of \['Index', 'Edit'\]\) this\.roleKey\[a\] \?\?= `__no-role-\$\{a\}__`/);
  assert.match(component, /get canEdit\(\): boolean \{ return this\.hasRole\(this\.roleKey\.Edit\); \}/);
  assert.match(component, /if \(this\.canEdit\) this\.form\.enable\(\{ emitEvent: false \}\);\s*else this\.form\.disable\(\{ emitEvent: false \}\);/);
  assert.match(component, /hasUnsavedChanges\(\): boolean \{ return this\.canEdit && this\.changed; \}/);
});

test('form: đúng chín control theo thứ tự; tám ô số kiểm bằng validator mang câu của ĐÚNG khoá đó', () => {
  const group = /this\.fb\.group\(\{[\s\S]*?\n  \}\);/.exec(component)?.[0] ?? '';
  assert.deepEqual([...group.matchAll(/^\s{4}(\w+): \[/gm)].map((m) => m[1]), KEYS);
  for (const key of NUMBER_KEYS) assert.match(group, new RegExp(`${key}: \\[null, this\\.valueValidator\\('${key}'\\)\\]`), key);
  assert.match(component, /messageKey: `\$\{this\.modulePrefix\}\.error\.\$\{error\}`, params/);
});

test('Lưu: đọc lại + gộp TRƯỚC khi gửi; cờ lấy từ xác nhận theo mốc vừa đọc; CONFIRM_REQUIRED ⇒ hỏi, từ chối ⇒ dừng, đồng ý ⇒ gửi lại; lỗi kiểm chéo lên thẻ, lỗi ô dưới ô', () => {
  const save = bodyOf('async save\\(\\)');
  assert.match(save, /if \(!this\.canSaveNow\)/);
  const order = ['const hotelId = this.dto?.hotelId;', 'for (;;) {', 'const serverMark = await this.mergeLatest(hotelId);', 'if (serverMark === null) return;', 'const fingerprint = fingerprintOf(values);',
    'if (this.dialog.getDialogById(UNSAVED_CHANGES_DIALOG_ID)) return;',
    'this.service.saveSetting(buildPayload(values, confirmedCodesFor(confirmation, serverMark, fingerprint)))', 'if (this.destroyed) return;', 'if (outcome.ok)', 'if (result?.item) this.apply(result.item);',
    'const warnings = warningsToConfirm(result);', 'const agreed = await firstValueFrom(this.askConfirm(warnings));', 'if (this.destroyed || !agreed) return;',
    'confirmation = { serverMark, fingerprint, codes: warnings.map((w) => w.code) };', 'continue;', 'this.placeRetryWindowServerError(outcome.message',
    'placeServerFieldError(this.form, outcome.field, outcome.message)'];
  let at = -1;
  for (const step of order) {
    const next = save.indexOf(step, at + 1);
    assert.ok(next > at, `thiếu hoặc sai thứ tự: ${step}`);
    at = next;
  }
  assert.equal(component.split('this.service.saveSetting(').length - 1, 1);
  const merge = bodyOf('private async mergeLatest');
  assert.match(merge, /await firstValueFrom\(this\.service\.getSetting\(\)\);\s*if \(this\.destroyed\) return null;/);
  assert.match(merge, /if \(!isSameHotel\(hotelId, fresh\.hotelId\)\) \{[\s\S]*?return null;[\s\S]*this\.form\.patchValue\(/, 'so khách sạn TRƯỚC khi gộp vào form');
  assert.match(merge, /this\.form\.patchValue\(mergeUntouched\(this\.form\.getRawValue\(\), this\.saved, latest\)\)/);
  assert.match(bodyOf('override ngOnInit\\(\\)'), /this\.watchDestroy\(\);/, 'đăng ký dừng khi huỷ trang');

  assert.match(model, /hotelId: number;/);
  assert.match(merge, /if \(this\.form\.valid\) return serverMarkOf\(fresh\);/, 'kiểm chéo đã nằm trong validator của bốn ô');
  assert.match(bodyOf('private askConfirm'), /map\(\(ok\) => ok === true\)/);
  assert.match(bodyOf('get canSaveNow'), /valid: true, saving: this\.saving[\s\S]*dirty: this\.form\.dirty/);
  assert.ok(!/crossInvalid/.test(bodyOf('get canSaveNow')), 'nút Lưu không xám theo kiểm chéo (S5a 2026-12-24)');
});

test('rời trang: guard + beforeunload của lõi; «Tải lại» khi sửa dở hỏi bằng confirmDiscard', () => {
  assert.match(component, /implements OnInit, HasUnsavedChanges/);
  assert.match(component, /stopUnloadWarning = warnBeforeUnload\(this\);/);
  assert.match(component, /import \{ UNSAVED_CHANGES_DIALOG_ID, confirmDiscard, warnBeforeUnload \} from '@ui\/dialogs\/unsaved-changes\/unsaved-changes\.guard';/, 'dùng hằng của lõi');
  assert.match(bodyOf('  reload\\(\\)'), /if \(!this\.hasUnsavedChanges\(\)\)[\s\S]*confirmDiscard\(this\.dialog, this\.translate\)[\s\S]*if \(discard && !this\.destroyed\) this\.load\(\)/);
});

test('mẫu: chín ô đúng loại theo thứ tự, MỘT nút Lưu chỉ khi có quyền và khoá theo canSaveNow, dải mặc định, không dải kiểm chéo dưới thẻ, form khoá khi bận, không CSS riêng', () => {
  const fields = [...html.matchAll(/<ct-field type="(\w+)" \[options\]="controlOptions\['(\w+)'\]" \[note\]="notes\.(\w+)"/g)];
  assert.deepEqual(fields.map((m) => m[2]), KEYS);
  assert.deepEqual(fields.map((m) => m[3]), KEYS, 'ghi chú đúng ô');
  assert.deepEqual(fields.map((m) => m[1]), [...NUMBER_KEYS.map(() => 'number'), 'toggle']);
  assert.equal(html.split('<g-button').length - 1, 1);
  assert.match(html, /@if \(canEdit\) \{\s*<div class="g-form-actions">\s*<g-button [^>]*\[disabled\]="!canSaveNow"/);
  assert.match(html, /@if \(dto\.isDefault\) \{[\s\S]{0,300}notification-setting\.usingDefaults/);
  assert.ok(!/crossMessage|g-note--error/.test(html), 'không còn dải đỏ dưới thẻ — kiểm chéo báo ngay dưới bốn ô liên quan (S5a 2026-12-24)');
  assert.match(html, /\[attr\.inert\]="locked \? '' : null"/);
  assert.match(html, /<g-header \[host\]="this" \[title\]="pageTitle"/);
  assert.doesNotMatch(component, /styleUrl|styles:/);
});

test('route: path = kebab controller, tải đúng component, có guard rời trang của lõi', () => {
  const block = /path: 'notification-setting'[\s\S]*?data: \{ breadcrumb: '' \}/.exec(routes)?.[0] ?? '';
  assert.match(block, /import\('\.\/notification-setting\/notification-setting\.component'\)\.then\(c => c\.NotificationSettingComponent\)/);
  assert.match(block, /canDeactivate: \[unsavedChangesGuard\]/);
  assert.match(routes, /import \{ unsavedChangesGuard \} from '@ui\/dialogs\/unsaved-changes\/unsaved-changes\.guard';/);
});

test('i18n: vi + en cùng khoá; đủ mọi khoá mã dùng; nhãn ô tiếng Việt khớp nhãn trong câu lỗi của máy chủ', () => {
  const vi = i18n('vi')['notification-setting'];
  const en = i18n('en')['notification-setting'];
  assert.deepEqual(leaves(vi), leaves(en));
  const used = new Set([
    ...[...(component + html).matchAll(/'notification-setting\.([\w.]+)'/g)].map((m) => m[1]),
    ...[...component.matchAll(/this\.t\('([\w.]+)'/g)].map((m) => m[1]),
    ...KEYS, 'sendChannelOrderNotices-label', 'error.empty', 'error.integer', 'error.range', 'note.range', 'note.retryCount', 'on', 'off', 'helpTitle', 'helpBody',
  ]);
  const have = new Set(leaves(vi));
  for (const key of used) assert.ok(have.has(key), `thiếu khoá i18n ${key}`);
  const serverLabels = [...readFileSync(RULES_FILE, 'utf8').matchAll(/public const string Label\w+ = "([^"]+)";/g)].map((m) => m[1]);
  assert.deepEqual(serverLabels, KEYS.map((k) => vi[k]));
  assert.equal(vi['sendChannelOrderNotices-label'], vi.sendChannelOrderNotices, 'công tắc lấy nhãn ở khoá -label (UI-11)');
  assert.equal(vi.retryWindowExceeded, /MsgRetryWindowExceeded = "([^"]+)"/.exec(readFileSync(RULES_FILE, 'utf8'))?.[1]);
});
