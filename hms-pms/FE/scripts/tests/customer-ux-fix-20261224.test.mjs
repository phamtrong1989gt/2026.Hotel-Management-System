// =============================================================================
// customer-ux-fix-20261224.test.mjs — canh các sửa của «dev 2026-12-24 chốt review UX» ở module Khách hàng (chỉ FE, không đổi nghiệp vụ / BE):
//   S1  bảng vướng của Gộp / Ẩn danh hoá chỉ còn «Mức» + «Thông điệp» (không cột Mã / Module, không viên mã); tên module đọc được (MOD-13 ⇒ «Khiếu nại»); mã vẫn ở `title`;
//       sao chép: «Đã có ở khách sạn đích» / «Đã tạo khách mới» (không «#12345»); lời nói «máy chủ» / «module» đã bỏ;
//   S2  số lớn trong CÂU viết «1.000» (bộ định dạng số của lõi, hàm thuần `sentenceNumber`);
//   S4  mọi `g-simple-table` của module có `[trackBy]` theo id ổn định; hộp trùng khách / trùng đối tác không còn `<table>` viết tay;
//   S6  hộp Sửa khách: `patchDtoOnce` + việc phụ ở `afterDtoApplied`, chân hộp vẽ đủ nút khi đang nạp (`isFooterReadonly`), «Hạng khách» có ô giữ chỗ cùng cỡ;
//   S10 `g-text--warn` (không `g-text--warning`);  S11 chính tả «Xoá» / «Huỷ»;
//   D9  bảng kết quả ẩn danh hoá theo lô hiện HỌ TÊN (giữ trong bộ nhớ hộp), không cột «Mã khách» / «Mã», «Đã ẩn danh hoá khách» không kèm #id.
// (1) hàm thuần chạy thật (loadTs); (2) nối dây = đọc chuỗi mã (component Angular không chạy được trong node thuần). Trình duyệt: CHƯA kiểm.
// Đổi thư mục nguồn bằng CUSTOMER_UX_DIR (tự kiểm đột biến trên BẢN SAO ngoài cây git).
// =============================================================================
import test, { after } from 'node:test';
import assert from 'node:assert/strict';
import { readdirSync, statSync } from 'node:fs';
import { readFileSync } from './_component-source.mjs';
import { join } from 'node:path';
import { APP, ROOT, loadTs } from './_ts-loader.mjs';

const DIR = process.env.CUSTOMER_UX_DIR || join(APP, 'features', 'main', 'customer');
const KIT = join(ROOT, JSON.parse(readFileSync(join(ROOT, 'fe-app.json'), 'utf8')).kit);
const contactRules = readFileSync(join(KIT, 'platform', 'core', 'utils', 'contact-rules.util.ts'), 'utf8');
const numberFormat = readFileSync(join(KIT, 'platform', 'core', 'utils', 'number-format.util.ts'), 'utf8');
const { mod: u, cleanup } = await loadTs(join(DIR, 'customer-ops.util.ts'), { stubs: { '@core/utils/contact-rules.util': contactRules, '@core/utils/number-format.util': numberFormat } });
after(cleanup);

const code = (text) => text.replace(/<!--[\s\S]*?-->/g, '').replace(/\/\*[\s\S]*?\*\//g, '').replace(/^\s*\/\/.*$/gm, '').replace(/\s\/\/.*$/gm, '').replace(/\r/g, '');
const read = (...p) => code(readFileSync(join(DIR, ...p), 'utf8'));
const walk = (dir) => readdirSync(dir).flatMap((n) => { const p = join(dir, n); return statSync(p).isDirectory() ? walk(p) : [p]; });
const i18n = (lang) => JSON.parse(readFileSync(join(DIR, 'i18n', `${lang}.json`), 'utf8'));
const leaves = (obj, prefix = '') => Object.entries(obj).flatMap(([k, v]) => (v !== null && typeof v === 'object' ? leaves(v, `${prefix}${k}.`) : [`${prefix}${k}`])).sort();
const bodyOf = (text, signature, indent = '  ') => new RegExp(`${signature}[\\s\\S]*?\\n${indent}\\}`).exec(text)?.[0] ?? '';

const htmlFiles = walk(DIR).filter((f) => f.endsWith('.html')).map((f) => ({ f: f.slice(DIR.length + 1), text: code(readFileSync(f, 'utf8')) }));
const model = read('customer.model.ts');
const anonHtml = read('anonymize', 'customer-anonymize.component.html');
const anon = read('anonymize', 'customer-anonymize.component.ts');
const batch = read('anonymize-batch', 'customer-anonymize-batch.component.ts');
const batchHtml = read('anonymize-batch', 'customer-anonymize-batch.component.html');
const merge = read('merge', 'customer-merge.component.ts');
const mergeHtml = read('merge', 'customer-merge.component.html');
const mergeConfirmHtml = read('merge', 'customer-merge-confirm.component.html');
const copy = read('copy', 'customer-copy.component.ts');
const copyHtml = read('copy', 'customer-copy.component.html');
const dup = read('duplicate', 'customer-duplicate.component.ts');
const dupHtml = read('duplicate', 'customer-duplicate.component.html');
const pdup = read('partner-duplicate', 'customer-partner-duplicate.component.ts');
const pdupHtml = read('partner-duplicate', 'customer-partner-duplicate.component.html');
const edit = read('edit', 'customer-edit.component.ts');
const editHtml = read('edit', 'customer-edit.component.html');

// ── (1) HÀM THUẦN ────────────────────────────────────────────────────────────

test('S2 · sentenceNumber: kiểu Việt Nam «1.000», không thập phân; không phải số ⇒ chuỗi rỗng', () => {
  assert.equal(u.sentenceNumber(1000), '1.000');
  assert.equal(u.sentenceNumber(12000), '12.000');
  assert.equal(u.sentenceNumber(5000), '5.000');
  assert.equal(u.sentenceNumber(0), '0');
  assert.equal(u.sentenceNumber(7), '7');
  assert.equal(u.sentenceNumber(Number.NaN), '');
  assert.equal(u.sentenceNumber(undefined), '');
  assert.equal(u.sentenceNumber('1000'), '', 'chuỗi không tự thành số');
});

test('S1 · gateSourceKey: mã module ⇒ khoá tên đọc được; mã lạ / trống / khoá nguyên mẫu ⇒ «Khác»', () => {
  assert.equal(u.gateSourceKey('MOD-03'), 'customer.ops.source.customer');
  assert.equal(u.gateSourceKey('MOD-06'), 'customer.ops.source.reservation');
  assert.equal(u.gateSourceKey('MOD-07'), 'customer.ops.source.declaration');
  assert.equal(u.gateSourceKey('MOD-09'), 'customer.ops.source.eInvoice');
  assert.equal(u.gateSourceKey(' MOD-13 '), 'customer.ops.source.complaint');
  for (const x of ['MOD-99', '', undefined, null, 'constructor', '__proto__', 'toString']) assert.equal(u.gateSourceKey(x), 'customer.ops.source.other', String(x));
});

test('S4 · khoá theo dõi dòng: theo id ổn định (không theo số thứ tự); dòng vướng gồm cả khách + nguồn + mã + câu', () => {
  assert.equal(u.trackById(5, { id: 42 }), 42);
  assert.equal(u.trackByCustomerId(0, { customerId: 9 }), 9);
  assert.equal(u.trackBySourceCustomerId(3, { sourceCustomerId: 11 }), 11);
  assert.equal(u.trackByKey(1, { key: 'phone' }), 'phone');
  const a = { customerId: 1, source: 'MOD-13', code: 'KHIEU_NAI_CHUA_DONG', message: 'x' };
  assert.notEqual(u.trackGateIssue(0, a), u.trackGateIssue(0, { ...a, message: 'y' }));
  assert.equal(u.trackGateIssue(0, a), u.trackGateIssue(7, a), 'không phụ thuộc chỉ số dòng');
});

test('D9 · batchNamesOf: chỉ khách ĐÃ CHỌN; họ tên lấy từ bảng «Lập danh sách»; thiếu tên ⇒ rỗng (không ném lỗi)', () => {
  const rows = [{ id: 1, fullName: 'Nguyễn Văn A' }, { id: 2, fullName: 'Trần Thị B' }, { id: 3, fullName: null }, { id: 4 }];
  const names = u.batchNamesOf(rows, new Set([1, 3, 4]));
  assert.deepEqual([...names.entries()], [[1, 'Nguyễn Văn A'], [3, ''], [4, '']]);
  assert.equal(names.has(2), false, 'khách không chọn không vào bảng');
  assert.equal(u.batchNamesOf([], new Set([1])).size, 0);
});

// ── (2) NỐI DÂY ──────────────────────────────────────────────────────────────

test('S1 · bảng vướng (Gộp / Ẩn danh hoá): chỉ cột Mức + Thông điệp; không viên mã, không «MOD-nn» trong chữ chính; mã ở title', () => {
  const cols = /export const CUSTOMER_GATE_COLUMNS[^=]*=\s*\[([\s\S]*?)\n\];/.exec(model)?.[1] ?? '';
  assert.deepEqual([...cols.matchAll(/key: '(\w+)'/g)].map((m) => m[1]), ['levelName', 'message']);
  for (const [name, html] of [['merge', mergeHtml], ['mergeConfirm', mergeConfirmHtml], ['anonymize', anonHtml]]) {
    assert.ok(!/\{\{\s*w\.code\s*\}\}/.test(html) && !/\{\{\s*row\.(code|source)\s*\}\}/.test(html), `${name}: mã không lên chữ chính`);
    assert.ok(!/\{\{\s*(?:w|row)\.source\s*\}\}/.test(html), `${name}: «MOD-nn» không lên chữ chính`);
  }
  for (const [name, html] of [['merge', mergeHtml], ['anonymize', anonHtml]]) {
    assert.match(html, /gSimpleCell="message"[\s\S]*?\[attr\.title\]="row\.code \+ ' · ' \+ row\.source"/, `${name}: mã nằm ở title của thông điệp`);
  }
  assert.match(mergeConfirmHtml, /\[attr\.title\]="w\.code \+ ' · ' \+ w\.source"/);
  for (const html of [mergeHtml, mergeConfirmHtml, anonHtml]) assert.match(html, /source: \(sourceKey\(source\) \| translate\)/, 'câu «có thể chưa đủ» nêu tên module đọc được');
  for (const ts of [merge, anon, read('merge', 'customer-merge-confirm.component.ts')]) assert.match(ts, /readonly sourceKey = gateSourceKey;/);
});

test('S1 · i18n: bỏ cột Mã / Module, bỏ «Mã khách #id», tên module đọc được, câu sao chép không kèm #id; vi và en cùng bộ khoá lá', () => {
  const vi = i18n('vi').customer;
  const en = i18n('en').customer;
  assert.deepEqual(leaves(i18n('vi')), leaves(i18n('en')));
  assert.ok(!('colCode' in vi.ops) && !('colSource' in vi.ops) && !('customerId' in vi.anonymize), 'khoá cột mã đã bỏ');
  assert.equal(vi.ops.source.complaint, 'Khiếu nại');
  assert.equal(vi.ops.source.reservation, 'Đặt phòng');
  for (const k of ['customer', 'reservation', 'declaration', 'eInvoice', 'complaint', 'other']) assert.ok(vi.ops.source[k] && en.ops.source[k], `ops.source.${k}`);
  assert.match(vi.ops.truncated, /\{\{source\}\}/);
  assert.equal(vi.copy.existing, 'Đã có ở khách sạn đích');
  assert.equal(vi.copy.copiedTo, 'Đã tạo khách mới');
  assert.equal(vi.anonymize.done, 'Đã ẩn danh hoá khách');
  assert.ok(!/#\{\{/.test(JSON.stringify(i18n('vi')) + JSON.stringify(i18n('en'))), 'không còn «#{{id}}» trong câu báo');
  assert.ok(!/module|máy chủ/i.test(JSON.stringify(i18n('vi'))), 'tiếng Việt không nói «module» / «máy chủ»');
});

test('S1 · sao chép: câu «Đã có» / «Đã tạo khách mới» không truyền mã khách; chi tiết trùng không gắn #id', () => {
  assert.ok(!/translate\.instant\('customer\.copy\.(existing|copiedTo)', \{/.test(copy), 'không truyền {id}');
  assert.ok(!/#\$\{|'#' \+|`#/.test(copy), 'không dựng chuỗi #id');
  assert.ok(!/#\{\{/.test(copyHtml));
});

test('S2 · số lớn trong câu báo đi qua sentenceNumber (hộp lô: tiến độ, đã chọn, quá lớn, tóm tắt, chip lọc, thử lại)', () => {
  assert.match(batch, /readonly num = sentenceNumber;/);
  for (const key of ['progress', 'selected', 'selectAll', 'tooMany', 'summary', 'warned', 'retry']) {
    const found = [...batchHtml.matchAll(new RegExp(`customer\\.batch\\.${key}'[^}]*\\}`, 'g'))].map((m) => m[0]);
    assert.ok(found.length > 0, `không thấy customer.batch.${key} trong mẫu`);
    for (const f of found) assert.ok(!/\bn: [a-z]+\.?[a-zA-Z]*\s*[,}]/.test(f.replace(/num\([^)]*\)/g, 'NUM')), `${key}: số thô không qua num(): ${f}`);
  }
  assert.match(batch, /customer\.batch\.done', \{ processed: sentenceNumber\(c\.processed\), skipped: sentenceNumber\(c\.skipped\), error: sentenceNumber\(c\.error\) \}/);
});

test('S4 · MỌI g-simple-table của module có [trackBy] theo id ổn định; không còn <table> viết tay', () => {
  let tables = 0;
  for (const { f, text } of htmlFiles) {
    assert.ok(!/<table[\s>]/.test(text), `${f}: <table> viết tay`);
    for (const m of text.matchAll(/<g-simple-table\b[^>]*>/g)) { tables++; assert.match(m[0], /\[trackBy\]="\w+"/, `${f}: thiếu [trackBy]: ${m[0].slice(0, 80)}`); }
  }
  assert.ok(tables >= 11, `chỉ thấy ${tables} bảng — kiểm lại regex`);
});

test('S4 · hộp trùng khách / trùng đối tác: g-simple-table dense; nút «Dùng hồ sơ này» qua gSimpleCell; cột khai ở .ts', () => {
  for (const [html, ts, tag] of [[dupHtml, dup, 'duplicate'], [pdupHtml, pdup, 'partner-duplicate']]) {
    assert.match(html, /<g-simple-table [^>]*\[columns\]="columns"[^>]*\[trackBy\]="trackId"[^>]*dense/, tag);
    assert.match(html, /gSimpleCell="action"[\s\S]*?\(click\)="useExisting\(row\)"/, `${tag}: nút Dùng hồ sơ này`);
    assert.match(ts, /readonly columns[^=]*=/, tag);
    assert.match(ts, /readonly trackId = trackById;/, tag);
  }
  for (const key of ['fullName', 'identificationCard', 'nationalityName', 'phone', 'createdDate', 'matchTypeName']) assert.match(dup, new RegExp(`key: '${key}'`), `cột ${key}`);
});

test('S6 · hộp Sửa khách: patchDtoOnce + afterDtoApplied (không lastCallback); chân hộp vẽ đủ nút khi đang nạp; chỉ khoá khi hồ sơ khoá / nạp lỗi', () => {
  assert.match(edit, /protected override readonly patchDtoOnce = true;/);
  assert.match(edit, /protected override afterDtoApplied\(\): void \{\s*this\.applyViewLock\(\);\s*\}/);
  assert.match(bodyOf(edit, 'private loadDetail\\(\\)'), /this\.initFormWithDto\(\s*\(\) => \{ \},\s*undefined,\s*CustomerCommand,\s*\);\s*if \(!this\.data\.dto\) this\.applyViewLock\(\);/);
  assert.match(bodyOf(edit, 'get isFooterReadonly\\(\\)'), /return this\.isEditing && \(this\.lockKey !== '' \|\| this\.detailState === 'failed'\);/);
  assert.ok(!/isFooterReadonly[^\n]*detailState !== 'ready'/.test(edit), 'đang nạp KHÔNG được tính là chỉ-xem (chân hộp nhảy nút)');
  assert.match(editHtml, /<g-dialog-footer [^>]*\[readonly\]="isFooterReadonly" \[roleDelete\]="isFooterReadonly \? '' : data\.roleKey\.Delete"/);
  assert.match(bodyOf(edit, 'get isViewOnly\\(\\)'), /return this\.isEditing && \(this\.lockKey !== '' \|\| this\.detailState !== 'ready'\);/, 'mọi chỗ chặn GHI vẫn dùng isViewOnly');
  assert.match(bodyOf(edit, 'afterSetFormFromDto\\(\\)'), /control\.setValue\(toLocalDate\(control\.value\), \{ emitEvent: false \}\)/);
});

test('S6 · «Hạng khách»: danh sách chưa về mà hồ sơ có hạng ⇒ ô giữ chỗ MỘT mục cùng tên (cùng một mảng giữa các vòng kiểm tra)', () => {
  const body = bodyOf(edit, 'get guestClassOptions\\(\\)');
  assert.match(body, /if \(this\.guestClasses\.length === 0 && current !== null && textOrNull\(dto\?\.guestClassName\) !== null\) return this\.guestClassHolder\(current, String\(dto\?\.guestClassName\)\);/);
  const holder = bodyOf(edit, 'private guestClassHolder\\(id: number, name: string\\)');
  assert.match(holder, /if \(kept && kept\[0\]\.id === id && kept\[0\]\.name === name\) return kept;/);
  assert.match(holder, /\[\{ id, code: '', name, isHighlighted: false, status: true \}\]/);
});

test('S10 · không còn g-text--warning (lớp đúng của lõi là g-text--warn)', () => {
  for (const { f, text } of htmlFiles) assert.ok(!/g-text--warning/.test(text), f);
  assert.match(batchHtml, /g-text--warn/);
  assert.match(mergeHtml, /g-text--warn/);
});

test('S11 · chính tả «Xoá» / «Huỷ» trong i18n Khách hàng', () => {
  for (const lang of ['vi', 'en']) assert.ok(!/Xóa|Hủy|xóa|hủy/.test(JSON.stringify(i18n(lang))), lang);
  assert.equal(i18n('vi').customer.emptyClear, 'Xoá bộ lọc');
});

test('D9 · bảng kết quả lô: STT · Họ tên · Kết quả; họ tên đọc từ bộ nhớ hộp (batchNamesOf lúc nhận kết quả), không cột Mã khách / Mã; mã kết quả ở title', () => {
  const cols = /readonly resultColumns[^=]*=\s*\[([\s\S]*?)\n\s*\];/.exec(batch)?.[1] ?? '';
  assert.deepEqual([...cols.matchAll(/key: '(\w+)'/g)].map((m) => m[1]), ['stt', 'fullName', 'result']);
  assert.match(cols, /value: \(row\) => this\.names\.get\(row\.customerId\) \?\? ''/);
  assert.ok(!/customerId'|resultCode'/.test(cols), 'không cột mã khách / mã kết quả');
  assert.match(batch, /private names = new Map<number, string>\(\);/);
  assert.match(batch, /this\.names = batchNamesOf\(this\.rows, this\.selected\);/);
  assert.ok(!/(localStorage|sessionStorage|console\.|Sentry|logger)[^\n]*names/.test(batch), 'họ tên chỉ ở bộ nhớ hộp, không lưu / ghi nhật ký');
  assert.match(batchHtml, /\[attr\.title\]="row\.resultCode \|\| null"/);
  assert.ok(!/#\{\{|row\.customerId \}\}/.test(batchHtml), 'không in Id khách');
});
