// =============================================================================
// customer-review-fix-20261224.test.mjs — canh đợt sửa sau «review độc lập 24/12» (dev đã chốt mặc định) ở module Khách hàng (chỉ FE, không đổi nghiệp vụ / BE):
//   R9   hộp Gộp khách: «Tiếp tục» khi chưa chọn «Hồ sơ giữ lại» ⇒ ô ĐỎ (validator bắt buộc của ô) + nhảy tới ô bằng bộ của lõi, KHÔNG toast `needKeep`; lý do trống cũng đi đường lõi;
//   R10  hộp Sao chép, cột «Chi tiết» dòng Bỏ qua / Lỗi: mỗi mã lý do MỘT câu đọc được, mã lạ ⇒ «Không sao chép được», mã gốc chỉ ở `title` (tooltip);
//   R12-B hộp Sửa khách: nút chuông «Đồng ý nhận thông báo» GIỮ CHỖ và khoá khi đang nạp (hồ sơ khoá / nạp lỗi ⇒ ẩn).
// Kiểm bằng MÃ THẬT: hàm thuần `customer-ops.util` + lớp hộp Gộp (form + validator của `@angular/forms` thật, `next()` / `pick()` chạy thật) + prototype thật của hộp Sửa / Sao chép — xem
// `_customer-dialog-harness.mjs` (chỉ giả DI, lớp nền hộp, máy chủ, MatDialog và `focusFirstInvalid`). Phần nối dây HTML / i18n đọc chuỗi mã. Trình duyệt: CHƯA kiểm.
// Đổi thư mục nguồn bằng CUSTOMER_UX_DIR (tự kiểm đột biến trên BẢN SAO ngoài cây git).
// =============================================================================
import test from 'node:test';
import assert from 'node:assert/strict';
import { existsSync } from 'node:fs';
import { join } from 'node:path';
import * as rxjs from 'rxjs';
import { readFileSync } from './_component-source.mjs';
import { ROOT } from './_ts-loader.mjs';
import { DIR, copyShell, customer, editShell, makeWorld, moduleFile, openMerge } from './_customer-dialog-harness.mjs';

const u = moduleFile('customer-ops.util.ts');
const code = (text) => text.replace(/<!--[\s\S]*?-->/g, '').replace(/\/\*[\s\S]*?\*\//g, '').replace(/^\s*\/\/.*$/gm, '').replace(/\s\/\/.*$/gm, '').replace(/\r/g, '');
const read = (...p) => code(readFileSync(join(DIR, ...p), 'utf8'));
const i18n = (lang) => JSON.parse(readFileSync(join(DIR, 'i18n', `${lang}.json`), 'utf8'));
const leaves = (obj, prefix = '') => Object.entries(obj).flatMap(([k, v]) => (v !== null && typeof v === 'object' ? leaves(v, `${prefix}${k}.`) : [`${prefix}${k}`])).sort();
const at = (obj, key) => key.split('.').reduce((o, k) => o?.[k], obj);
const BE_RULES = join(ROOT, '..', 'BE', 'Modules', 'App.Modules.PMS', 'Application', 'CustomerCopyRules.cs');

const KEEP_KEY = 'customer.merge.needKeep';

// ── R9 · hộp Gộp khách ───────────────────────────────────────────────────────

test('R9 · keepCustomerValidator: trống / 0 / chữ ⇒ lỗi `required` mang câu (cùng MỘT đối tượng lỗi); Id dương (số hoặc chuỗi số) ⇒ hợp lệ', () => {
  const validate = u.keepCustomerValidator(KEEP_KEY);
  const first = validate({ value: null });
  assert.deepEqual(first, { required: { messageKey: KEEP_KEY } });
  for (const empty of [undefined, '', '  ', 0, -3, 'abc', 1.5, NaN, {}]) assert.deepEqual(validate({ value: empty }), first, `ô có giá trị ${String(empty)} phải bị chặn`);
  assert.equal(validate({ value: undefined }), validate({ value: 0 }), 'cùng một đối tượng lỗi cho mọi lượt kiểm (pipe translate không thấy tham số «mới»)');
  for (const good of [1, 17, '2', ' 5 ']) assert.equal(validate({ value: good }), null, `Id ${good} hợp lệ`);
});

test('R9 · «Tiếp tục» khi CHƯA chọn hồ sơ giữ ⇒ ô đỏ (đã chạm + lỗi mang câu) + nhảy tới ô; không toast, không chạy kiểm tra, không mở xác nhận', async () => {
  const w = makeWorld();
  const comp = await openMerge(w);
  await comp.pick({ id: 2 });
  comp.form.get('reason').setValue('Trùng hồ sơ');
  const keep = comp.form.get('keepCustomerId');
  assert.equal(keep.errors?.required?.messageKey, KEEP_KEY, 'ô lỗi ngay từ đầu (không chọn sẵn — R-03-07-5)');
  assert.equal(keep.touched, false, 'nhưng KHÔNG đỏ sẵn khi vừa mở / vừa chọn hồ sơ còn lại');
  await comp.next();
  assert.equal(keep.touched, true, 'ô đã chạm ⇒ nhóm lựa chọn hiện câu lỗi (ct-radio-group: required + đã chạm)');
  assert.equal(keep.errors.required.messageKey, KEEP_KEY);
  assert.equal(w.focusCalls.length, 1, 'nhảy tới ô lỗi bằng focusFirstInvalid của lõi');
  assert.equal(w.focusCalls[0].touched.keepCustomerId, true, 'đánh dấu đã chạm TRƯỚC khi nhảy');
  assert.deepEqual(w.snacks, [], 'không toast');
  assert.equal(w.checks.length, 0, 'chưa chạy GATE-11');
  assert.equal(w.dialogs.length, 0, 'chưa mở hộp xác nhận');
  assert.equal(w.merges.length, 0);
});

test('R9 · ô «Hồ sơ giữ lại» là ô BẮT BUỘC: dấu * do lõi đọc từ validator (chạy trên giá trị trống); chọn xong ⇒ hết lỗi', async () => {
  const w = makeWorld();
  const comp = await openMerge(w);
  assert.equal(comp.controlOptions.keepCustomerId.required, true);
  await comp.pick({ id: 2 });
  comp.form.get('keepCustomerId').setValue(2);
  assert.equal(comp.form.get('keepCustomerId').valid, true);
  assert.equal(comp.keepId, 2);
});

test('R9 · lý do trống: cùng đường lõi (ô lý do đỏ, nhảy tới ô), không toast; đủ cả hai ⇒ chạy GATE-11 rồi mở hộp xác nhận (M10)', async () => {
  const w = makeWorld();
  const comp = await openMerge(w);
  await comp.pick({ id: 2 });
  comp.form.get('keepCustomerId').setValue(1);
  await comp.next();
  assert.equal(comp.form.get('reason').touched, true, 'lý do trống ⇒ ô lý do hiện lỗi');
  assert.equal(comp.form.get('reason').errors.reasonRequired.messageKey, 'customer.merge.reasonRequired');
  assert.equal(w.focusCalls.length, 1);
  assert.deepEqual(w.snacks, [], 'lý do trống cũng không còn toast');
  assert.equal(w.checks.length, 0);

  comp.form.get('reason').setValue('Trùng hồ sơ');
  await comp.next();
  assert.equal(w.focusCalls.length, 1, 'đủ ô ⇒ không nhảy nữa');
  assert.equal(w.checks.length, 1, 'chạy GATE-11 (CheckMerge)');
  assert.equal(w.dialogs.length, 1, 'không vướng chặn ⇒ mở hộp xác nhận M10');
  assert.deepEqual(w.snacks, []);
});

test('R9 · chưa chọn hồ sơ CÒN LẠI (ô tìm không thuộc form) ⇒ vẫn là toast «Chọn hồ sơ còn lại trước», không nhảy, không đánh dấu ô nào', async () => {
  const w = makeWorld();
  const comp = await openMerge(w);
  await comp.next();
  assert.deepEqual(w.snacks.map((s) => [s.kind, s.title]), [['warn', 'customer.merge.needOther']]);
  assert.equal(w.focusCalls.length, 0);
  assert.equal(comp.form.get('keepCustomerId').touched, false);
  assert.equal(comp.form.get('reason').touched, false);
  assert.equal(w.checks.length, 0);
});

test('ô tìm hồ sơ còn lại: có kết quả ⇒ bảng (trừ chính hồ sơ A và hồ sơ khoá); máy chủ từ chối hoặc mất mạng ⇒ báo không tìm được + thử lại, KHÔNG nói «không có hồ sơ phù hợp»', async () => {
  const w = makeWorld();
  const comp = await openMerge(w);
  const view = () => ({ searched: comp.searched, failed: comp.searchFailed, searching: comp.searching, ids: comp.candidates.map((r) => r.id) });
  const search = async (term, reply) => { w.service.searchMergeCandidates = reply; comp.term = term; await comp.search(); return view(); };
  const found = () => rxjs.of({ status: true, data: [{ id: 1, isReadOnly: false }, { id: 2, isReadOnly: false }, { id: 3, isReadOnly: true }] });
  assert.deepEqual(await search('ng', found), { searched: true, failed: false, searching: false, ids: [2] });
  assert.deepEqual(await search('ng', () => rxjs.of({ status: false, message: 'từ chối' })), { searched: false, failed: true, searching: false, ids: [] });
  assert.deepEqual(await search('ng', found), { searched: true, failed: false, searching: false, ids: [2] }, 'thử lại được thì hết báo lỗi');
  assert.deepEqual(await search('ng', () => rxjs.throwError(() => new Error('405'))), { searched: false, failed: true, searching: false, ids: [] });
  assert.deepEqual(await search('n', found), { searched: false, failed: false, searching: false, ids: [] }, 'xoá bớt chữ thì cất câu lỗi');
  const html = read('merge', 'customer-merge.component.html');
  assert.match(html, /@else if \(searchFailed\) \{[\s\S]{0,260}customer\.merge\.searchFailed[\s\S]{0,160}\(click\)="search\(\)"[\s\S]{0,160}@else if \(searched\) \{/);
  for (const lang of ['vi', 'en']) assert.ok(i18n(lang).customer.merge.searchFailed, lang);
});

test('R9 · đổi hồ sơ còn lại sau khi đã bấm «Tiếp tục» ⇒ ô giữ lại về trạng thái CHƯA CHẠM (hai lựa chọn mới không đỏ sẵn), và trống lại', async () => {
  const w = makeWorld();
  const comp = await openMerge(w);
  await comp.pick({ id: 2 });
  comp.form.get('keepCustomerId').setValue(2);
  await comp.next();   // lý do trống ⇒ nhảy
  comp.form.get('keepCustomerId').markAsTouched();
  await comp.pick({ id: 2 });
  const keep = comp.form.get('keepCustomerId');
  assert.equal(keep.value, null, 'bỏ lựa chọn cũ (R-03-07-5 — không chọn sẵn)');
  assert.equal(keep.touched, false, 'và bỏ cả dấu «đã chạm»');
});

test('R9 · mã: validator gắn đúng ô, không còn `continueMissing` / toast needKeep; không tự focus khi mở hộp; i18n có câu ở vi + en', () => {
  const ts = read('merge', 'customer-merge.component.ts');
  const html = read('merge', 'customer-merge.component.html');
  assert.match(ts, /keepCustomerId: \[null, \[keepCustomerValidator\('customer\.merge\.needKeep'\)\]\]/);
  assert.ok(!/continueMissing/.test(ts), 'không còn hàm «việc còn thiếu» trả khoá toast');
  assert.ok(!/customer\.merge\.needKeep/.test(ts.replace(/keepCustomerValidator\('customer\.merge\.needKeep'\)/, '')), 'chỉ validator của ô dùng câu needKeep — không toast');
  assert.match(ts, /private async revealErrors\(\): Promise<void> \{\s*this\.form\.markAllAsTouched\(\);\s*this\.cdr\.detectChanges\(\);\s*await focusFirstInvalid\(this\.hostElement\.nativeElement\);\s*\}/);
  assert.match(ts, /import \{ focusFirstInvalid \} from '@ui\/dialogs\/dialog-save-flow\/focus-first-invalid';/);
  const onInit = /ngOnInit\(\): void \{[\s\S]*?\n  \}/.exec(ts)?.[0] ?? '';
  assert.ok(onInit.length > 40 && !/focus|revealErrors|markAllAsTouched/i.test(onInit), 'không tự focus / đánh dấu lỗi khi mở hộp (Validate = chỉ lõi)');
  assert.ok(!/attempted|submitted/.test(ts), 'không cờ attempted / submitted');
  assert.match(html, /<ct-field type="radio" \[options\]="controlOptions\.keepCustomerId" \[dataSource\]="keepOptions" \/>/, 'ô radio vẫn là ct-field của lõi (lõi vẽ câu lỗi dưới nhóm)');
  for (const lang of ['vi', 'en']) assert.ok(at(i18n(lang), KEEP_KEY), `${lang}: thiếu ${KEEP_KEY}`);
});

// ── R10 · hộp Sao chép: cột «Chi tiết» ───────────────────────────────────────

const SKIPPED = 2;
const ERROR = 3;
const COPIED = 1;
/** Mã dòng của máy chủ (`CustomerCopyRules.Code*` — «Mã dòng:») → khoá câu RIÊNG mong đợi. */
const ROW_CODES = {
  SOURCE_MERGED: 'customer.copy.detail.sourceMerged',
  SOURCE_ANONYMIZED: 'customer.copy.detail.sourceAnonymized',
  ALREADY_EXISTS: 'customer.copy.existing',
  DUPLICATE_WARNING: 'customer.copy.detail.duplicateWarning',
  SKIPPED_CHANGED: 'customer.copy.detail.skippedChanged',
  ROW_ERROR: 'customer.copy.detail.rowError',
};

test('R10 · copyResultDetailKey: mỗi mã lý do MỘT khoá câu riêng (khác nhau từng mã), cho cả dòng Bỏ qua lẫn Lỗi', () => {
  const keys = new Set();
  for (const [codeText, key] of Object.entries(ROW_CODES)) {
    for (const result of [SKIPPED, ERROR]) assert.equal(u.copyResultDetailKey({ result, code: codeText }), key, `${codeText} / kết quả ${result}`);
    keys.add(key);
  }
  assert.equal(keys.size, Object.keys(ROW_CODES).length, 'mỗi mã một câu — không dồn chung');
  assert.equal(u.copyResultDetailKey({ result: SKIPPED, code: ' SOURCE_MERGED ' }), ROW_CODES.SOURCE_MERGED, 'cắt khoảng trắng');
});

test('R10 · mã lạ / thiếu / không phải chuỗi ở dòng Bỏ qua / Lỗi ⇒ câu chung «Không sao chép được»; mã kiểu object.prototype không lọt', () => {
  for (const bad of ['SOMETHING_NEW', 'source_merged', '', null, undefined, '__proto__', 'constructor', 'toString', 42]) {
    for (const result of [SKIPPED, ERROR]) assert.equal(u.copyResultDetailKey({ result, code: bad }), u.COPY_RESULT_DETAIL_UNKNOWN_KEY, `mã ${String(bad)} / kết quả ${result}`);
  }
  assert.equal(u.COPY_RESULT_DETAIL_UNKNOWN_KEY, 'customer.copy.detail.unknown');
});

test('R10 · dòng Đã sao: «Đã tạo khách mới» khi có khách mới (không hiện Id), không có ⇒ trống; mã gốc không bao giờ vào chữ chính của dòng Đã sao', () => {
  assert.equal(u.copyResultDetailKey({ result: COPIED, code: null, targetCustomerId: 99 }), 'customer.copy.copiedTo');
  assert.equal(u.copyResultDetailKey({ result: COPIED, code: 'SOURCE_MERGED', targetCustomerId: 99 }), 'customer.copy.copiedTo');
  assert.equal(u.copyResultDetailKey({ result: COPIED, code: null, targetCustomerId: null }), '');
  assert.equal(u.copyResultDetailCode({ result: COPIED, code: 'SOURCE_MERGED' }), '', 'dòng Đã sao không có tooltip mã');
});

test('R10 · hộp Sao chép (mã thật): ô Chi tiết = câu dịch, KHÔNG phải mã thô; tooltip giữ mã gốc; mã lạ ⇒ câu chung nhưng tooltip vẫn là mã đó', () => {
  const shell = copyShell();
  for (const [codeText, key] of Object.entries(ROW_CODES)) {
    const row = { sourceCustomerId: 1, fullName: 'Khách', result: SKIPPED, resultName: 'Bỏ qua', code: codeText };
    assert.equal(shell.resultDetailOf(row), `T(${key})`, codeText);
    assert.ok(!shell.resultDetailOf(row).includes(codeText), `chữ chính không chứa mã ${codeText}`);
    assert.equal(shell.resultDetailTitle(row), codeText, `tooltip giữ mã ${codeText}`);
  }
  const strange = { sourceCustomerId: 2, fullName: 'Khách', result: ERROR, resultName: 'Lỗi', code: 'NEW_CODE_FROM_SERVER' };
  assert.equal(shell.resultDetailOf(strange), 'T(customer.copy.detail.unknown)');
  assert.equal(shell.resultDetailTitle(strange), 'NEW_CODE_FROM_SERVER');
  const copied = { sourceCustomerId: 3, fullName: 'Khách', result: COPIED, resultName: 'Đã sao', code: null, targetCustomerId: 55 };
  assert.equal(shell.resultDetailOf(copied), 'T(customer.copy.copiedTo)');
  assert.equal(shell.resultDetailTitle(copied), '');
});

test('R10 · mọi mã DÒNG của máy chủ (CustomerCopyRules «Mã dòng:») có câu riêng — mã mới thêm ở BE mà FE quên sẽ làm test này đỏ', (t) => {
  if (!existsSync(BE_RULES)) { t.skip('không có BE ở cạnh FE'); return; }
  const text = readFileSync(BE_RULES, 'utf8');
  const rowCodes = [...text.matchAll(/<summary>Mã dòng:[^<]*<\/summary>\s*public const string Code\w+ = "([A-Z_]+)";/g)].map((m) => m[1]).sort();
  assert.ok(rowCodes.length >= 6, `đọc được các mã dòng của BE (thấy ${rowCodes.length})`);
  assert.deepEqual(rowCodes, Object.keys(ROW_CODES).sort(), 'bảng mã dòng của test khớp BE');
  for (const c of rowCodes) assert.notEqual(u.copyResultDetailKey({ result: SKIPPED, code: c }), u.COPY_RESULT_DETAIL_UNKNOWN_KEY, `${c} phải có câu riêng`);
});

test('R10 · i18n: mọi khoá câu có ở vi + en, câu không chứa mã thô (HOA_GẠCH_DƯỚI), vi và en cùng bộ khoá lá; ô Chi tiết gắn tooltip mã', () => {
  const keys = [...Object.values(ROW_CODES), u.COPY_RESULT_DETAIL_UNKNOWN_KEY];
  for (const lang of ['vi', 'en']) {
    for (const key of keys) {
      const sentence = at(i18n(lang), key);
      assert.ok(typeof sentence === 'string' && sentence.trim().length > 0, `${lang}: thiếu ${key}`);
      assert.ok(!/\b[A-Z]{2,}(_[A-Z]+)+\b/.test(sentence), `${lang}: ${key} không được chứa mã thô`);
    }
  }
  assert.deepEqual(leaves(i18n('vi')), leaves(i18n('en')), 'vi / en cùng bộ khoá lá');
  const html = read('copy', 'customer-copy.component.html');
  assert.match(html, /<ng-template gSimpleCell="detail" let-row><span \[attr\.title\]="resultDetailTitle\(row\) \|\| null">\{\{ resultDetailOf\(row\) \}\}<\/span><\/ng-template>\s*<\/g-simple-table>\s*\}\s*\}/, 'ô Chi tiết của khối KẾT QUẢ có title = mã gốc');
  const ts = read('copy', 'customer-copy.component.ts');
  assert.ok(!/return row\.code \?\? ''/.test(ts), 'không còn trả mã thô');
});

// ── R12-B · hộp Sửa khách: nút chuông giữ chỗ ────────────────────────────────

const bell = (shell) => shell.dialogHeaderActions.find((a) => a.icon === 'notifications');

test('R12-B · hộp Sửa đang nạp: nút chuông HIỆN nhưng khoá, đứng trước «Lịch sử»; nạp xong ⇒ cùng chỗ, mở khoá (không nhảy chỗ của «Lịch sử»)', () => {
  const loading = editShell({ detailState: 'loading' });
  const before = loading.dialogHeaderActions;
  assert.deepEqual(before.map((a) => a.icon), ['notifications', 'history'], 'chuông trước Lịch sử ngay khi đang nạp');
  assert.equal(bell(loading).disabled, true, 'khoá khi đang nạp');
  const ready = editShell({ detailState: 'ready' });
  const after = ready.dialogHeaderActions;
  assert.deepEqual(after.map((a) => a.icon), ['notifications', 'history'], 'cùng thứ tự sau khi nạp xong');
  assert.equal(bell(ready).disabled, false);
  assert.equal(bell(ready).role, 'cus.index', 'vẫn gác theo quyền Index');
});

test('R12-B · hồ sơ khoá / nạp lỗi ⇒ chuông ẨN (chỉ còn «Lịch sử»); hộp Thêm không có chuông; bấm khi chưa nạp xong không mở hộp', () => {
  for (const [why, fields] of [
    ['nạp lỗi', { detailState: 'failed' }],
    ['hồ sơ ẩn danh', { detailState: 'ready', data: { dto: customer({ id: 9, isAnonymized: true }), roleKey: { Index: 'cus.index' } } }],
    ['hồ sơ khách sạn khác (chỉ đọc)', { detailState: 'ready', data: { dto: customer({ id: 9, isReadOnly: true }), roleKey: { Index: 'cus.index' } } }],
    ['hồ sơ đã gộp', { detailState: 'ready', data: { dto: customer({ id: 9, mergedIntoId: 3 }), roleKey: { Index: 'cus.index' } } }],
  ]) {
    assert.deepEqual(editShell(fields).dialogHeaderActions.map((a) => a.icon), ['history'], why);
  }
  assert.deepEqual(editShell({ isEditing: false, detailState: 'new' }).dialogHeaderActions.map((a) => a.icon), ['history'], 'hộp Thêm');
  const loading = editShell({ detailState: 'loading' });
  assert.doesNotThrow(() => loading.openConsent(), 'đang nạp: openConsent trả về ngay, không mở hộp (không đụng openEditDialog)');
});

test('R12-B · mã: chuông ẩn theo isFooterReadonly và khoá theo isViewOnly (không còn ẩn theo isViewOnly — chính chỗ gây nhảy)', () => {
  const ts = read('edit', 'customer-edit.component.ts');
  const getter = /override get dialogHeaderActions\(\) \{[\s\S]*?\n  \}/.exec(ts)?.[0] ?? '';
  assert.match(getter, /if \(!this\.isEditing \|\| this\.isFooterReadonly\) return base;/);
  assert.match(getter, /disabled: this\.isViewOnly, click: \(\) => this\.openConsent\(\)/);
  assert.ok(!/if \(!this\.isEditing \|\| this\.isViewOnly\) return base;/.test(getter), 'không ẩn khi đang nạp');
});
