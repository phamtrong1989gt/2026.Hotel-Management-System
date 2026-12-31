// =============================================================================
// lot5-ui-ux.test.mjs — canh lượt UI/UX đợt 5 (Khai báo lưu trú — hạn · Thông báo — tham số / mẫu / quy tắc / nhật ký · Hoá đơn điện tử — nhà cung cấp / nhật ký), chỉ FE, không đổi nghiệp vụ:
//   (1) nhãn ô KHÔNG gõ tay dấu « *» (dấu do lõi vẽ từ khoá `required` của bộ kiểm; câu lỗi của đặc tả giữ nguyên qua `messageKey`);
//   (2) hộp Mẫu thông báo: công tắc «Đang hoạt động» xuống «Tuỳ chọn khác»; Quy tắc: Sự kiện | Kênh | Mẫu một hàng 3 cột, «Thời điểm gửi», «Tuỳ chọn khác»;
//   (3) hộp cấu hình nhà cung cấp hoá đơn: ô bắt buộc trước ô tuỳ chọn; «Hiệu lực đến» + «Đang hoạt động» ở «Tuỳ chọn khác» (chỉ khi Sửa);
//   (4) ba trang tham số (Hạn khai báo · Tham số thông báo · Thiết lập hoá đơn điện tử) và hộp Gửi lại tới địa chỉ khác: nút chính KHÔNG khoá theo lỗi ô — bấm thì hiện lỗi + nhảy tới ô;
//   (5) công tắc hoá đơn điện tử có khoá `-label` (trước đây hiện nguyên khoá i18n); cột «Loại thông báo» đủ rộng; Tham số thông báo còn ba nhóm.
//   Chạy: `node --test scripts/tests/lot5-ui-ux.test.mjs`.
// =============================================================================

import test, { before, after } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import { APP, loadTs } from './_ts-loader.mjs';

const MAIN = join(APP, 'features', 'main');
const raw = (...p) => readFileSync(join(MAIN, ...p), 'utf8');
const at = (text, needle, label) => {
  const i = text.indexOf(needle);
  assert.ok(i >= 0, `${label}: không thấy «${needle}»`);
  return i;
};

let tpl;
let rule;
const cleanups = [];
before(async () => {
  const t = await loadTs(join(MAIN, 'notification-template', 'notification-template-form.util.ts'));
  tpl = t.mod;
  cleanups.push(t.cleanup);
  const r = await loadTs(join(MAIN, 'notification-rule', 'notification-rule-form.util.ts'));
  rule = r.mod;
  cleanups.push(r.cleanup);
});
after(async () => { for (const c of cleanups) await c?.(); });

test('Nhãn ô không gõ tay dấu « *» ở bảy module (lõi vẽ); không gán tay options.required (FORM-REQ-04)', () => {
  const mods = ['declaration-setting', 'notification-setting', 'notification-template', 'notification-rule', 'notification-log', 'einvoice-provider', 'e-invoice-log'];
  for (const mod of mods) {
    for (const lang of ['vi', 'en']) {
      assert.doesNotMatch(raw(mod, 'i18n', `${lang}.json`), / \*"/, `${mod}/${lang}: còn nhãn gõ tay « *»`);
    }
  }
  for (const rel of [['notification-template', 'edit', 'notification-template-edit.component.ts'], ['notification-rule', 'edit', 'notification-rule-edit.component.ts'], ['notification-log', 'resend-other', 'notification-resend-other.component.ts']]) {
    assert.doesNotMatch(raw(...rel), /\.required\s*=(?!=)/, rel.join('/'));
  }
});

test('Mẫu thông báo: Tiêu đề / Nội dung có khoá required mang câu của đặc tả (lõi vẽ dấu *), nhãn là khoá trơn', () => {
  const ts = raw('notification-template', 'edit', 'notification-template-edit.component.ts');
  assert.match(ts, /bodyTemplate: \[null, \[\(c: AbstractControl\) => bodyRequiredError\(c\.value, this\.currentRule\), \(c: AbstractControl\) => bodyError/);
  assert.match(ts, /control\.setValidators\(\[\(c: AbstractControl\) => subjectRequiredError\(c\.value\), \(c: AbstractControl\) => subjectError/);
  assert.doesNotMatch(ts, /subjectRequired'|bodyTemplateRequired/, 'không còn nhãn «…Required»');
  // hàm thuần
  assert.deepEqual(tpl.subjectRequiredError(''), { required: { messageKey: 'notification-template.error.subject' } });
  assert.deepEqual(tpl.subjectRequiredError('  '), { required: { messageKey: 'notification-template.error.subject' } });
  assert.equal(tpl.subjectRequiredError('Xin chào'), null);
  assert.deepEqual(tpl.bodyRequiredError(null, null), { required: { messageKey: 'notification-template.error.bodyRequired' } });
  assert.deepEqual(tpl.bodyRequiredError('', { maxBodyLength: 160 }), { required: { messageKey: 'notification-template.error.body', params: { max: '160' } } });
  assert.equal(tpl.bodyRequiredError('Nội dung', { maxBodyLength: 160 }), null);
});

test('Hộp Mẫu thông báo: công tắc «Đang hoạt động» ở «Tuỳ chọn khác» (cuối hộp), heading chuẩn', () => {
  const html = raw('notification-template', 'edit', 'notification-template-edit.component.html');
  assert.doesNotMatch(html, /g-fg__head/);
  assert.equal([...html.matchAll(/<h3 class="g-h6 g-m-0 g-cluster"><mat-icon class="g-icon-baseline">[a-z_]+<\/mat-icon><span>/g)].length, 3, 'ba nhóm');
  const order = ['controlOptions.triggerCode', 'controlOptions.channel', 'controlOptions.code', 'controlOptions.name', 'controlOptions.subject', 'controlOptions.bodyTemplate', 'notification-template.sectionOther', 'controlOptions.isActive'].map((n) => at(html, n, 'Tab'));
  assert.deepEqual(order, [...order].sort((a, b) => a - b), 'thứ tự Tab = thứ tự gõ, công tắc cuối');
  assert.match(html, /<g-dialog-footer[^>]*\[jumpToInvalid\]="true"/);
});

test('Quy tắc thông báo: Số nhắc / Giờ gửi mang khoá required (ô khoá thì không), nhãn không còn « *»', () => {
  const lock = { leadLocked: true, leadUnit: 0, leadMin: 0, leadMax: 0, leadDefault: null, sendAtLocked: true, sendAtDefault: null };
  const open = { leadLocked: false, leadUnit: 1, leadMin: 0, leadMax: 30, leadDefault: 1, sendAtLocked: false, sendAtDefault: '09:00' };
  assert.equal(rule.leadRequired(lock, null), null, 'ô khoá không có dấu *');
  assert.equal(rule.sendAtRequired(lock, null), null);
  assert.equal(rule.leadRequired(open, 3), null);
  assert.equal(rule.leadRequired(open, 0), null, '0 ngày là giá trị hợp lệ');
  assert.equal(rule.leadRequired(open, null).required.messageKey, rule.leadError(open, null).leadInvalid.messageKey, 'cùng câu của đặc tả');
  assert.deepEqual(rule.sendAtRequired(open, ''), { required: { messageKey: 'notification-rule.error.sendAt' } });
  assert.equal(rule.sendAtRequired(open, '09:00'), null);
  const ts = raw('notification-rule', 'edit', 'notification-rule-edit.component.ts');
  assert.match(ts, /leadOffset: \[null, \[\(c: AbstractControl\) => leadRequired\(this\.timing, c\.value\), \(c: AbstractControl\) => leadError/);
  assert.match(ts, /sendAtTime: \[null, \[\(c: AbstractControl\) => sendAtRequired\(this\.timing, c\.value\), \(c: AbstractControl\) => sendAtError/);
});

test('Hộp Quy tắc: Sự kiện | Kênh | Mẫu một hàng 3 cột → Thời điểm gửi → Tuỳ chọn khác (công tắc)', () => {
  const html = raw('notification-rule', 'edit', 'notification-rule-edit.component.html');
  assert.doesNotMatch(html, /g-fg__head/);
  assert.equal([...html.matchAll(/<h3 class="g-h6 g-m-0 g-cluster"><mat-icon class="g-icon-baseline">[a-z_]+<\/mat-icon><span>/g)].length, 3, 'ba nhóm');
  const row = at(html, '<div class="g-form-row g-form-row--3">', 'hàng 3 cột');
  const order = ['controlOptions.triggerCode', 'controlOptions.channel', 'controlOptions.templateId', 'controlOptions.leadOffset', 'controlOptions.sendAtTime', 'notification-rule.sectionOther', 'controlOptions.isActive'].map((n) => at(html, n, 'Tab'));
  assert.deepEqual(order, [...order].sort((a, b) => a - b), 'thứ tự Tab = thứ tự gõ, công tắc cuối');
  assert.ok(row < order[0], 'ba ô chọn nằm trong hàng 3 cột');
  assert.ok(html.indexOf('</div>\n    </section>', row) > order[2], 'hàng 3 cột chứa cả ô Mẫu');
  assert.match(html, /<g-dialog-footer[^>]*\[jumpToInvalid\]="true"/);
});

test('Hộp cấu hình nhà cung cấp: ô bắt buộc trước; Hiệu lực đến + Đang hoạt động ở «Tuỳ chọn khác» chỉ khi Sửa', () => {
  const html = raw('einvoice-provider', 'form', 'einvoice-provider-form.component.html');
  assert.doesNotMatch(html, /g-fg__head/);
  assert.equal([...html.matchAll(/<h3 class="g-h6 g-m-0 g-cluster">/g)].length, 3, 'ba nhóm: Nhà cung cấp · Tài khoản và khoá · Tuỳ chọn khác');
  const order = ['controlOptions.providerCode', 'controlOptions.environmentLabel', 'controlOptions.templateNo', 'controlOptions.seriesSymbol', 'controlOptions.effectiveFrom', 'controlOptions.apiEndpoint', 'einvoice-provider.groupCredentials', 'app-einvoice-provider-credentials', 'einvoice-provider.sectionOther', 'controlOptions.effectiveTo', 'controlOptions.isActive'].map((n) => at(html, n, 'Tab'));
  assert.deepEqual(order, [...order].sort((a, b) => a - b), 'thứ tự Tab: Nhà cung cấp (ô bắt buộc trước) → bảng Tài khoản và khoá → Tuỳ chọn khác');
  // Lưới 4 cột chung: hàng 50/50 → 25/25/50 → cả bề rộng (ô hàng sau thẳng cột với hàng trên).
  assert.equal([...html.matchAll(/<div class="g-form-row g-form-row--4">/g)].length, 3, 'hai hàng nhóm ① và một hàng nhóm ③ cùng lưới 4 cột');
  assert.match(html, /<ct-field class="g-col-2" type="select" \[options\]="controlOptions\.providerCode"/);
  assert.match(html, /<ct-field class="g-col-2" type="datetime" \[options\]="controlOptions\.effectiveFrom"/);
  const formTs = raw('einvoice-provider', 'form', 'einvoice-provider-form.component.ts');
  const creds = formTs.slice(formTs.indexOf('this.rows = ['));
  const rowOrder = ["key: 'apiUsername'", "key: 'apiSecret'", 'this.fields.map('].map((n) => at(creds, n, 'dòng bảng'));
  assert.deepEqual(rowOrder, [...rowOrder].sort((a, b) => a - b), 'bảng: Tên đăng nhập → Khoá → khoá riêng');
  const other = html.slice(at(html, 'einvoice-provider.sectionOther', 'nhóm'));
  assert.match(html.slice(0, html.indexOf('einvoice-provider.sectionOther')), /@if \(isEdit\) \{\s*<section class="g-fg">\s*<h3[^>]*>[^\n]*$/s, 'nhóm chỉ vẽ khi Sửa');
  assert.match(other, /controlOptions\.effectiveTo/);
  assert.match(other, /controlOptions\.isActive/);
  assert.match(html, /<g-dialog-footer[^>]*\[jumpToInvalid\]="true"/);
});

test('Hoá đơn điện tử: hai công tắc có khoá -label (vi + en)', () => {
  for (const lang of ['vi', 'en']) {
    const dict = JSON.parse(raw('einvoice-provider', 'i18n', `${lang}.json`))['einvoice-provider'];
    for (const key of ['isActive', 'sendBuyerIdToProvider']) {
      assert.ok(typeof dict[`${key}-label`] === 'string' && dict[`${key}-label`].trim(), `${key}-label (${lang})`);
    }
    assert.ok(dict.sectionOther, `sectionOther (${lang})`);
  }
});

test('Ba trang tham số + hộp Gửi lại: nút chính khoá theo trạng thái, lỗi ô thì bấm hiện lỗi và nhảy tới ô', () => {
  const dec = raw('declaration-setting', 'declaration-setting.component.ts');
  assert.match(dec, /canSave\(\{[^}]*valid: true,/);
  assert.match(dec, /if \(!this\.form\.valid\) \{ await this\.revealErrors\(\); return; \}/);
  assert.match(dec, /focusFirstInvalid\(this\.hostElement\.nativeElement\)/);
  const noti = raw('notification-setting', 'notification-setting.component.ts');
  // 2026-12-24 (review UX S5a, dev chốt): ràng buộc «thử lại × giãn cách ≤ tuổi tối đa» là validator trên chính các ô (cả nhóm đỏ), không còn cờ crossInvalid khoá nút.
  assert.match(noti, /canEdit: this\.canEdit, loaded: !!this\.dto && !this\.loading, valid: true, saving: this\.saving,/);
  assert.doesNotMatch(noti, /crossInvalid/, 'không còn cờ crossInvalid');
  assert.match(noti, /if \(!this\.form\.valid\) \{ await this\.revealErrors\(\); return; \}/);
  const prov = raw('einvoice-provider', 'einvoice-provider.component.ts');
  assert.doesNotMatch(prov.slice(prov.indexOf('get canSaveSetting'), prov.indexOf('get canSaveSetting') + 400), /settingForm\.valid/);
  assert.match(prov, /if \(!this\.settingForm\.valid\) \{ await this\.revealErrors\(\); return; \}/);
  const resend = raw('notification-log', 'resend-other', 'notification-resend-other.component.ts');
  assert.match(resend, /get blocked\(\): boolean \{ return this\.running \|\| !this\.hasRole\(/);
  assert.match(resend, /if \(this\.blocked\) return;\s*\n\s*if \(!this\.form\.valid\) \{ await this\.revealErrors\(\); return; \}/);
  assert.match(raw('notification-log', 'resend-other', 'notification-resend-other.component.html'), /\[disabled\]="blocked"/);
});

test('Hạn khai báo: pill «Đang dùng mặc định» nằm ở đầu thẻ cạnh tên khách sạn (không lơ lửng ngoài thẻ)', () => {
  const html = raw('declaration-setting', 'declaration-setting.component.html');
  const pill = at(html, "declaration-setting.usingDefaults", 'pill');
  assert.ok(pill > at(html, 'class="g-card__subtitle g-cluster"', 'phụ đề thẻ'), 'pill trong phụ đề thẻ');
  assert.equal([...html.matchAll(/usingDefaults/g)].length, 1, 'chỉ một pill');
});

test('Tham số thông báo còn ba nhóm (Chờ gộp lô và quét gộp một hàng); cột «Loại thông báo» của Mẫu / Quy tắc rộng 380px', () => {
  const html = raw('notification-setting', 'notification-setting.component.html');
  assert.equal([...html.matchAll(/<section class="g-fg">/g)].length, 3);
  const scan = at(html, 'controlOptions[\'scanIntervalMinutes\']', 'quét');
  assert.ok(scan > at(html, 'batchWaitMinutes', 'chờ') && scan < at(html, 'groupRetention', 'lưu trữ'), 'Quét cùng nhóm với Chờ gộp lô');
  for (const lang of ['vi', 'en']) {
    const dict = JSON.parse(raw('notification-setting', 'i18n', `${lang}.json`))['notification-setting'];
    assert.ok(dict.groupBatchScan, `groupBatchScan (${lang})`);
    assert.equal(dict.groupBatch, undefined);
    assert.equal(dict.groupScan, undefined);
  }
  assert.match(raw('notification-template', 'notification-template.component.ts'), /field: 'triggerName', width: '380px'/);
  assert.match(raw('notification-rule', 'notification-rule.component.ts'), /field: 'triggerName', width: '380px'/);
  for (const rel of [['notification-template', 'notification-template.component.ts'], ['notification-rule', 'notification-rule.component.ts']]) assert.match(raw(...rel), /col\('channel', \{ cell: cellCategory\('notificationChannels', \{ pill: true/, rel[0] + ': cột Kênh để lõi tự tính độ rộng (đủ chỗ cho ô lọc từ bản lõi 2026-12-24)');
});
