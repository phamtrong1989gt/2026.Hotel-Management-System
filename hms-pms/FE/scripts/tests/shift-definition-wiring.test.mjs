// =============================================================================
// shift-definition-wiring.test.mjs — canh phần KHÔNG chạy được trong node thuần của module Danh mục ca (MOD-10 · F-10-09): NỐI DÂY giữa component / mẫu HTML / service và hàm thuần (đọc mã nguồn bằng chuỗi — component Angular không dựng được ở đây):
//   (1) service: baseUrl `/api/main/ShiftDefinition`, đúng đường dẫn riêng; bốn lệnh GHI qua applyMutationPipe (KHÔNG retry), đọc qua applyDefaultPipe; KHÔNG xoá / hàng loạt (R-10-09-3);
//   (2) S1 danh sách: cột + chip theo `isActive`, nhãn pill NGUYÊN VĂN «Đang dùng» / «Ngừng dùng» (UI-10-09-1), nút trang + nút dòng theo QUYỀN RIÊNG (Create · Edit · Deactivate · Reactivate · Export), KHÔNG chọn dòng / hàng loạt / Xoá,
//       Ngừng dùng / Dùng lại làm NGAY (không hộp xác nhận), mỗi ý định MỘT RequestId (giữ khi bấm lại), mốc của DÒNG, LUÔN tải lại;
//   (3) S2 hộp: MỘT RequestId mỗi lần mở hộp, payload Sửa qua `buildEditPayload` (ĐỦ trường, mốc nguyên chuỗi), HỎI xác nhận (ConfirmUsed) TRƯỚC khi gọi API chỉ khi `needsConfirmUsed`, sinh RequestId MỚI chỉ qua `readSaveOutcome().renewRequestId`,
//       USED_CONFIRM_REQUIRED hỏi lại rồi gửi lại, ERR-STATE nạp lại bản ghi, ô giờ = `type="time"`; (4) KHÔNG đồng hồ máy cho giờ nghiệp vụ (`new Date(`) trong module; (5) route `shift-definition` ở main.routes.ts; (6) i18n: mọi khoá `shift-definition.*` mã dùng đều có ở vi + en.
//   Vì sao đọc chuỗi: cách rẻ nhất để nối «hàm thuần đúng» với «màn có gọi hàm đó» — thiếu bước nối (bỏ hỏi xác nhận, đổi khoá quyền, bỏ mốc ExpectedUpdatedDate…) thì test đỏ.
//   Giới hạn nói thẳng: kiểm CHUỖI mã nguồn, KHÔNG dựng component / hộp / gọi BE; hình dạng thật trên trình duyệt: CHƯA KIỂM.
//   Đột biến thử trên BẢN SAO (không sửa mã thật): đặt `SHIFT_DEFINITION_WIRING_DIR` (thư mục module) và `SHIFT_DEFINITION_WIRING_ROUTES` (main.routes.ts) trỏ tới bản sao đã sửa ⇒ test tương ứng PHẢI đỏ (lessons #3).
//   Chạy: `npm run check:unit` (thuộc chuỗi `npm run check`) hoặc `node --test scripts/tests/shift-definition-wiring.test.mjs`.
// =============================================================================

import test from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync, readdirSync, statSync } from 'node:fs';
import { join } from 'node:path';
import { APP } from './_ts-loader.mjs';

const DIR = process.env.SHIFT_DEFINITION_WIRING_DIR || join(APP, 'features', 'main', 'shift-definition');
const ROUTES_FILE = process.env.SHIFT_DEFINITION_WIRING_ROUTES || join(APP, 'features', 'main', 'main.routes.ts');
// Bỏ chú thích khối, chú thích dòng `//` và `<!-- -->` để chỉ soi MÃ (chú thích được phép nhắc tên hàm / nút đã bỏ).
const code = (text) => text.replace(/<!--[\s\S]*?-->/g, '').replace(/\/\*[\s\S]*?\*\//g, '').replace(/^\s*\/\/.*$/gm, '').replace(/\s\/\/.*$/gm, '');
const read = (...p) => code(readFileSync(join(DIR, ...p), 'utf8'));

const service = read('shift-definition.service.ts');
const list = read('shift-definition.component.ts');
const listHtml = read('shift-definition.component.html');
const edit = read('edit', 'shift-definition-edit.component.ts');
const editHtml = read('edit', 'shift-definition-edit.component.html');
const routes = readFileSync(ROUTES_FILE, 'utf8');

const leaves = (obj, prefix = '') => Object.entries(obj).flatMap(([k, v]) => (v !== null && typeof v === 'object' ? leaves(v, `${prefix}${k}.`) : [`${prefix}${k}`])).sort();
const i18n = (lang) => JSON.parse(readFileSync(join(DIR, 'i18n', `${lang}.json`), 'utf8'));
/** Thân hàm / getter từ `signature` tới dòng đóng `}` thụt lề `indent` đầu tiên. */
const bodyOf = (text, signature, indent) => new RegExp(`${signature}[\\s\\S]*?\\n${indent}\\}`).exec(text)?.[0] ?? '';
const walk = (dir) => readdirSync(dir).flatMap((f) => (statSync(join(dir, f)).isDirectory() ? walk(join(dir, f)) : [join(dir, f)]));
const moduleCode = walk(DIR).filter((f) => /\.(ts|html)$/.test(f)).map((f) => ({ f, text: code(readFileSync(f, 'utf8')) }));

test('service: baseUrl /api/main/ShiftDefinition; bốn lệnh ghi qua applyMutationPipe (KHÔNG retry), đọc qua applyDefaultPipe; Sửa là PUT /Edit; KHÔNG Xoá / hàng loạt', () => {
  assert.match(service, /serverAPI \+ '\/api\/main\/ShiftDefinition'/);
  assert.match(service, /applyDefaultPipe\(this\.http\.get<.+>\(this\.url \+ '\/Count'/);
  assert.match(service, /applyDefaultPipe\(this\.http\.get<.+>\(this\.url \+ '\/GetNextOrder'\)\)/);
  assert.match(service, /applyMutationPipe\(this\.http\.post<.+>\(this\.url \+ '\/CreateShiftDefinition', payload\)\)/);
  assert.match(service, /applyMutationPipe\(this\.http\.put<.+>\(this\.url \+ '\/Edit', payload\)\)/);
  assert.match(service, /applyMutationPipe\(this\.http\.post<.+>\(this\.url \+ '\/DeactivateShiftDefinition', payload\)\)/);
  assert.match(service, /applyMutationPipe\(this\.http\.post<.+>\(this\.url \+ '\/ReactivateShiftDefinition', payload\)\)/);
  assert.doesNotMatch(service, /batchAction|batchDelete|Delete|delete\(|BatchActivate|BatchDeactivate/, 'không xoá / hàng loạt (R-10-09-3)');
});

test('S1 cột: Tên + Trạng thái có ô lọc; nhãn pill «Sử dụng / Ngừng sử dụng» của lõi (dev 2026-12-24 chốt review UX D13, thay «Đang dùng / Ngừng dùng» của UI-10-09-1); hai cột tính ra có mặt; KHÔNG ô chọn dòng', () => {
  assert.match(list, /col\('name', \{[^}]*find: findText\(\)/);
  assert.match(list, /col\('isActive', \{[^}]*cellBoolPillPreset\('inUse', 'success', 'muted'\)[^}]*find: findBool\(\)/);
  assert.doesNotMatch(list, /Đang dùng|Ngừng dùng/, 'D13: một bộ chữ «Sử dụng / Ngừng sử dụng» cho mọi danh mục');
  for (const key of ['isOvernight', 'usedCount', 'order']) assert.match(list, new RegExp(`col\\('${key}'`), key);
  // Hai cột giờ: khoá cột `…TimeText` (tránh máy canh UI-07 đoán theo tên …Time là ngày ISO) nhưng DỮ LIỆU vẫn là startTime / endTime của DTO.
  assert.match(list, /col\('startTimeText', \{ field: 'startTime', label: 'shift-definition\.startTime'/);
  assert.match(list, /col\('endTimeText', \{ field: 'endTime', label: 'shift-definition\.endTime'/);
  // Hai cột TÍNH RA không sắp được ở máy chủ (R-10-09-12 / 7) ⇒ khai sortable: false.
  assert.match(list, /col\('isOvernight', \{[^}]*sortable: false/);
  assert.match(list, /col\('usedCount', \{[^}]*sortable: false/);
  assert.doesNotMatch(list, /colSelect\(\)/, 'KHÔNG chọn nhiều dòng (prep-prompt mục 5)');
  assert.match(list, /initStatusChips\(\{ param: 'isActive', boolParam: true, multi: false \}/, 'chip theo cột isActive (bool, chọn đơn)');
});

test('S1 nút: trang Thêm ca = quyền Create, Xuất = Export, Nhập = Create (A-140 — Nhập = Thêm ca; máy chủ kiểm Edit + Create); dòng Sửa = Edit, Ngừng dùng = Deactivate (chỉ dòng Đang dùng), Dùng lại = Reactivate (chỉ dòng Ngừng dùng); KHÔNG Xoá / hàng loạt', () => {
  const page = bodyOf(list, 'get pageActions\\(\\)', '  ');
  assert.match(page, /shift-definition\.add'\), \(\) => this\.openEditDialogLocal\(null\), \{ role: this\.roleKey\.Create/);
  assert.match(page, /exportBtn\(\(\) => this\.exportExcel\(\), this\.roleKey\.Export\)/);
  assert.match(page, /\{ \.\.\.importBtn\(\(\) => this\.openImportDialog\(\), this\.roleKey\.Create\), show: canImport\(\(key\) => this\.hasRole\(key\), this\.roleKey\) \}/, 'Nhập cần CẢ Edit (thuộc tính) lẫn Create (thân action) như máy chủ');
  const rows = bodyOf(list, 'get rowActions\\(\\)', '  ');
  assert.match(rows, /editRow\(\(el: ShiftDefinitionDTO\) => this\.openEditDialogLocal\(el\), this\.roleKey\.Edit\)/);
  assert.match(rows, /toggleActive\(el, false\)[\s\S]*?role: this\.roleKey\.Deactivate[\s\S]*?show: \(el: ShiftDefinitionDTO\) => canDeactivate\(el\)/);
  assert.match(rows, /toggleActive\(el, true\)[\s\S]*?role: this\.roleKey\.Reactivate[\s\S]*?show: \(el: ShiftDefinitionDTO\) => canReactivate\(el\)/);
  assert.doesNotMatch(list, /deleteRow|deleteBulk|bulkActions|bulkDelete|batchActivate|batchDeactivate/, 'KHÔNG xoá / hàng loạt');
  assert.doesNotMatch(listHtml, /selection|bulk/i);
});

test('S1 Ngừng dùng / Dùng lại: làm NGAY, chỉ hỏi khi máy chủ đòi xác nhận (R-10-09-24), RequestId THEO Ý ĐỊNH, mốc của DÒNG, đổi sinh MỚI chỉ qua renewRequestId, LUÔN tải lại; chặn bấm đúp', () => {
  const body = bodyOf(list, 'async toggleActive\\(', '  ');
  assert.match(body, /if \(this\.busyIds\.has\(row\.id\)\) return;/);
  assert.match(body, /const key = toggleIntentKey\(row, activate\);/, 'khoá ý định gắn updatedDate của dòng (lessons #22)');
  assert.match(list, /override afterLoadData\(\): void \{\s*pruneToggleIntents\(this\.intents, this\.listData\);/, 'dòng đổi mốc sau khi tải lại ⇒ bỏ ý định cũ');
  assert.match(body, /buildActivePayload\(row, intentRequestId\(this\.intents, key\), confirmUsed\)/);
  assert.match(body, /activate \? this\.service\.reactivateShiftDefinition\(payload\) : this\.service\.deactivateShiftDefinition\(payload\)/);
  assert.match(body, /if \(outcome\.renewRequestId\) this\.intents\.delete\(key\);/);
  assert.match(body, /this\.searchPage\(\);/);
  assert.match(body, /let res = await send\(false\);\s*if \(turn === this\.hotelTurn && readSaveOutcome\(res\)\.needsConfirm\) \{/, 'UI-10-09-3: lần đầu gửi thẳng, chỉ hỏi khi máy chủ đòi');
  assert.doesNotMatch(body, /openConfirmDialog|confirmAndCall|confirmWithNote/);
});

test('S1 HTML: hàng chip của lõi; rỗng tách đôi; KHÔNG ô tìm nhanh riêng; khoá i18n riêng', () => {
  assert.match(listHtml, /<g-status-chips \[chips\]="statusChipList" \[isActive\]="isStatusChipActive"/);
  assert.match(listHtml, /title="shift-definition\.empty"/);
  assert.match(listHtml, /title="shift-definition\.emptyFiltered" actionLabel="shift-definition\.emptyClear"/);
  assert.match(listHtml, /hasRole\(roleKey\.Create\) \? 'shift-definition\.emptyAdd' : ''/);
  assert.doesNotMatch(listHtml, /quick|search-box|g-search/i);
});

test('S2 chống gửi trùng: MỘT RequestId ở khởi tạo hộp; Thêm qua buildCreatePayload; Sửa qua buildEditPayload(raw, this.data.dto, this.requestId, confirmUsed); sinh MỚI chỉ qua renewRequestId của applySaveResult', () => {
  assert.equal((edit.match(/newRequestId\(\)/g) ?? []).length, 2, 'một ở khai báo, một ở nhánh renewRequestId');
  assert.match(edit, /private requestId = newRequestId\(\);/);
  assert.match(edit, /const raw = this\.form\.getRawValue\(\) as ShiftFormValues;\s*const res = await firstValueFrom\(this\.service\.createShiftDefinition\(buildCreatePayload\(raw, this\.requestId\)\)\);\s*return this\.finish\(res, raw\);/);
  assert.match(edit, /this\.service\.editShiftDefinition\(buildEditPayload\(raw, this\.data\.dto, this\.requestId, confirmUsed\)\)/);
  assert.match(edit, /if \(outcome\.renewRequestId\) this\.requestId = newRequestId\(\);/);
  assert.doesNotMatch(edit, /this\.service\.(create|edit)\(/, 'KHÔNG dùng create / edit của lớp nền (không mang RequestId / mốc)');
});

test('S2 ConfirmUsed: HỎI TRƯỚC khi gọi API chỉ khi needsConfirmUsed; Hủy ⇒ không gọi; máy chủ đòi xác nhận ⇒ hỏi lại với số MỚI rồi gửi lại với confirmUsed = true; chỉ mở hộp qua ConfirmationDialogComponent', () => {
  const body = bodyOf(edit, 'private async submitEdit\\(', '  ');
  const ask = body.indexOf('needsConfirmUsed(this.data.dto, raw)');
  const call = body.indexOf('this.service.editShiftDefinition(');
  assert.ok(ask > 0 && call > ask, 'hỏi xác nhận phải đứng TRƯỚC lời gọi API');
  assert.match(body, /if \(!\(await this\.askConfirmUsed\(this\.usedCount\)\)\) return null;/);
  assert.match(body, /if \(outcome\.needsConfirm\) \{[\s\S]*?askConfirmUsed\(outcome\.usedCount\)[\s\S]*?return this\.submitEdit\(true\);/);
  assert.match(edit, /ConfirmationDialogComponent, \{ data, disableClose: true/);
  assert.match(edit, /shift-definition\.confirmUsed\.title/);
});

test('S2 kết quả (A-140 BLOCKER + lessons #22): finish đọc bằng applySaveResult; Sửa thành công ⇒ data.dto = ca máy chủ trả (mốc MỚI) rồi kiểm lại luật form; ERR-DUP lệch nội dung ⇒ g-note «kiểm lại» + nạp lại, KHÔNG trả phong bì thành công; ERR-STATE ⇒ g-note + nạp lại; lỗi theo ô ⇒ footer; lỗi khác ⇒ g-note', () => {
  const body = bodyOf(edit, 'private finish\\(res: unknown, raw: ShiftFormValues\\)', '  ');
  assert.match(body, /const step = applySaveResult\(this\.data\?\.dto, raw, res\);/);
  assert.match(body, /if \(step\.duplicateMismatch\) \{\s*const notice = duplicateNotice\(outcome\.item, this\.isEdit\);[\s\S]*?this\.blockError = this\.translate\.instant\(notice\.key, notice\.params\);[\s\S]*?this\.reloadRecord\(\);[\s\S]*?return null;\s*\}/, 'hộp Thêm nêu RÕ ca đã tạo');
  assert.match(body, /if \(outcome\.ok\) \{\s*if \(this\.isEdit && step\.dto\) \{\s*this\.data\.dto = step\.dto;[\s\S]*?this\.form\.updateValueAndValidity\(\);[\s\S]*?return res;\s*\}/);
  assert.ok(body.indexOf('step.duplicateMismatch') < body.indexOf('outcome.ok'), 'ERR-DUP lệch nội dung phải chặn TRƯỚC nhánh thành công');
  assert.doesNotMatch(body, /setTimeout/, 'không chờ footer thay dto (footer KHÔNG thay — phản hồi Edit không có id ở gốc)');
  assert.match(body, /if \(outcome\.errState\) \{[\s\S]*?this\.blockError = outcome\.message[\s\S]*?this\.reloadRecord\(\);/);
  assert.match(edit, /private reloadRecord\(\): void \{\s*if \(this\.hotelChanged\) return;[^\n]*\n\s*this\.initFormWithDto\(/, 'khách sạn đổi ⇒ không GetById ca của khách sạn cũ (A-145)');
  assert.match(body, /outcome\.field !== '' && this\.form\.get\(/);
  assert.match(body, /this\.blockError = outcome\.message \|\| this\.translate\.instant\('shift-definition\.saveFailed'\);/);
  assert.match(edit, /order: \[null, \[Validators\.required, integerOrder, rangeWithMessage\(/, 'ô Thứ tự kiểm số NGUYÊN (isIntegerOrBlank)');
});

test('S2 form: ô giờ = ct-field type="time"; Giờ kết thúc KHÁC giờ bắt đầu; Thêm điền sẵn Thứ tự từ GetNextOrder; Sửa chưa đổi gì ⇒ khoá Lưu; footer quyền Create / Edit, KHÔNG Xoá, KHÔNG «Lưu và thêm mới»', () => {
  assert.equal((editHtml.match(/<ct-field type="time"/g) ?? []).length, 2);
  assert.match(editHtml, /controlOptions\.startTime/);
  assert.match(editHtml, /controlOptions\.endTime/);
  assert.match(edit, /endTime: \[null, \[Validators\.required, timeFormat, endAfterStart\]\]/);
  assert.match(edit, /this\.service\.getNextOrder\(\)/);
  assert.match(edit, /this\.isEdit && isUnchanged\(this\.data\?\.dto, \(group as FormGroup\)\.getRawValue\(\) as ShiftFormValues\)/);
  assert.match(editHtml, /\[roleEdit\]="isEdit \? data\.roleKey\.Edit : data\.roleKey\.Create"/);
  // UL22 (lõi 2026-11-30): đủ nút — KHÔNG ẩn nút phụ, nhãn nút chính mặc định của lõi (bỏ saveLabel «Lưu» cũ). «Lưu và thêm mới» ⇒ bỏ câu chặn cũ + điền lại Thứ tự.
  assert.doesNotMatch(editHtml, /hideSaveNew|saveLabel/);
  assert.match(bodyOf(edit, 'afterResetForNext\\(\\): void \\{', '  '), /this\.blockError = '';\s*if \(!this\.isEdit\) this\.loadNextOrder\(\);/);
  assert.doesNotMatch(editHtml, /deleteApi|roleDelete|type="toggle"/, 'KHÔNG Xoá, KHÔNG công tắc Trạng thái');
});

test('giờ nghiệp vụ: KHÔNG đồng hồ máy `new Date(` / Date.now ở bất kỳ tệp mã nào của module (giờ là CHUỖI HH:mm do máy chủ quy ước UTC+7)', () => {
  for (const { f, text } of moduleCode) assert.doesNotMatch(text.replace(/`sd-\$\{Date\.now\(\)\.toString\(36\)\}[^`]*`/g, ''), /new Date\(|Date\.now\(/, f);
});

test('route: `shift-definition` ở main.routes.ts trỏ đúng component (= RouterLink của adm.RoleController ShiftDefinition, script sso-077)', () => {
  assert.match(routes, /path: 'shift-definition',[\s\S]*?import\('\.\/shift-definition\/shift-definition\.component'\)\.then\(c => c\.ShiftDefinitionComponent\)/);
});

test('i18n: mọi khoá `shift-definition.*` mà mã dùng đều có ở vi.json + en.json; hai tệp cùng tập khoá lá', () => {
  const vi = leaves(i18n('vi'));
  const en = leaves(i18n('en'));
  assert.deepEqual(vi, en, 'vi / en lệch khoá');
  const used = new Set();
  for (const { text } of moduleCode) for (const m of text.matchAll(/['"`]shift-definition\.([A-Za-z0-9_.-]+)['"`]/g)) used.add(`shift-definition.${m[1]}`);
  const have = new Set(vi.map((k) => k));
  const missing = [...used].filter((k) => !have.has(k) && !vi.some((v) => v === k));
  assert.deepEqual(missing, [], `khoá thiếu ở i18n: ${missing.join(', ')}`);
});
