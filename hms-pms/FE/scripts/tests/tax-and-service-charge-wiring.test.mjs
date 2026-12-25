// =============================================================================
// tax-and-service-charge-wiring.test.mjs — canh phần KHÔNG chạy được trong node thuần của màn Mức thuế phí: (1) NỐI DÂY giữa component / mẫu và hàm thuần (đọc mã nguồn bằng chuỗi — component cần Angular);
//   (2) quyết định của dev đã chốt mà một lần sửa vô ý dễ phá (prep-prompt 2026-11-23 / A-92): MÀN RIÊNG (route `tax-and-service-charge`), danh sách chuẩn ĐẦY ĐỦ (Xuất · Nhập · ô chọn dòng ĐẦU · hàng loạt), KHÔNG tìm mã / tên,
//   KHÔNG hộp đếm tham chiếu (số tham chiếu luôn 0), mức mặc định của khách sạn khoá thật + pill + nút Xoá ẩn, ô Mức đổi kiểu theo Loại, thân Thêm / Sửa ĐỦ trường; (3) i18n vi / en cùng bộ khoá lá và mọi khoá module dùng đều có.
//   Vì sao đọc chuỗi: cách rẻ nhất để nối «hàm thuần đúng» với «màn có gọi hàm đó» — thiếu bước nối thì ô Mức không đổi theo Loại / pill không hiện dù test hàm thuần xanh (lessons #3: mỗi ca nối dây có ĐỘT BIẾN chứng minh bắt được).
//   Giới hạn nói thẳng: kiểm CHUỖI mã nguồn, KHÔNG dựng component / hộp / gọi BE; hình dạng thật trên trình duyệt: CHƯA KIỂM.
//   Chạy: `npm run check:unit` (thuộc chuỗi `npm run check`) hoặc `node --test scripts/tests/tax-and-service-charge-wiring.test.mjs`.
// =============================================================================

import test from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { join, resolve } from 'node:path';
import { APP, ROOT } from './_ts-loader.mjs';

const DIR = join(APP, 'features', 'main', 'tax-and-service-charge');
const read = (...p) => readFileSync(join(DIR, ...p), 'utf8');
// Bỏ chú thích khối, chú thích dòng `//` và `<!-- -->` để chỉ soi MÃ (chú thích được phép nhắc tên hàm / nút đã bỏ).
const code = (text) => text.replace(/<!--[\s\S]*?-->/g, '').replace(/\/\*[\s\S]*?\*\//g, '').replace(/^\s*\/\/.*$/gm, '').replace(/\s\/\/.*$/gm, '');

const list = code(read('tax-and-service-charge.component.ts'));
const listHtml = code(read('tax-and-service-charge.component.html'));
const edit = code(read('edit', 'tax-and-service-charge-edit.component.ts'));
const editHtml = code(read('edit', 'tax-and-service-charge-edit.component.html'));
const service = code(read('tax-and-service-charge.service.ts'));
const model = code(read('tax-and-service-charge.model.ts'));
const util = code(read('tax-and-service-charge.util.ts'));

/** Danh sách khoá lá của một đối tượng i18n lồng nhau (đường dẫn chấm), đã sắp. */
const leaves = (obj, prefix = '') => Object.entries(obj).flatMap(([k, v]) => (v !== null && typeof v === 'object' ? leaves(v, `${prefix}${k}.`) : [`${prefix}${k}`])).sort();
const i18n = (lang) => JSON.parse(readFileSync(join(DIR, 'i18n', `${lang}.json`), 'utf8'));

test('Cột T1 theo screens.yaml: ô chọn dòng ĐẦU TIÊN → STT → Loại → Mức → Trạng thái → Ngày tạo → Ngày sửa → thao tác; Loại cùng key taxServiceChargeTypes ở ô lưới và ô lọc; KHÔNG cột Mã / Tên', () => {
  const at = (needle) => list.indexOf(needle);
  const order = ['colSelect()', 'colStt()', "col('type'", "col('percentage'", "col('status'", "col('createdDate'", "col('updatedDate'", 'colAction()'].map(at);
  assert.ok(order.every((i) => i >= 0), `thiếu cột: ${JSON.stringify(order)}`);
  assert.deepEqual([...order].sort((a, b) => a - b), order, 'thứ tự cột sai');
  assert.match(list, /col\('type', \{[^}]*cell: cellCategory\('taxServiceChargeTypes', \{[^}]*pill: true[^}]*\}\)[^}]*find: findSelect\('taxServiceChargeTypes', \{ multi: true \}\)/, 'Loại: cellCategory + findSelect CÙNG key (C15 / C16)');
  assert.match(list, /col\('status', \{ cell: cellBoolPillPreset\('inUse', 'success', 'muted'\), find: findBool\(\) \}\)/, 'trạng thái «Sử dụng / Ngừng sử dụng» (D13 2026-12-24: pill của lõi, cùng bộ chữ với Hotel / các danh mục khác)');
  assert.ok(!list.includes("cellStatus('active')"));
  assert.match(list, /col\('createdDate', \{[^}]*hidden: true/);
  assert.match(list, /col\('updatedDate', \{[^}]*hidden: true/);
  assert.doesNotMatch(list, /col\('(code|name)'/, 'bảng không có Code / Name (R-02-13-5)');
  assert.doesNotMatch(list, /findText\(\)/, 'KHÔNG ô tìm chữ (prep-prompt mục 4)');
  assert.doesNotMatch(/col\('percentage', \{[^}]*find:/.exec(list)?.[0] ?? '', /find:/, 'ô Mức không có ô lọc');
});

test('NỐI DÂY pill «Mặc định của khách sạn»: cột Mức đọc suffixText từ trường defaultLabel và afterLoadData gọi withDefaultLabel với khoá i18n defaultPill', () => {
  assert.match(list, /col\('percentage', \{[^}]*cellName\(undefined, \{ suffixText: \{ field: 'defaultLabel', color: 'info' \} \}\)/, 'cột Mức vẽ pill từ `defaultLabel`');
  assert.match(list, /override afterLoadData\(\): void \{\s*withDefaultLabel\(this\.listData, this\.translate\.instant\('tax-and-service-charge\.defaultPill'\)\);\s*\}/);
  assert.match(list, /import \{[^}]*\bwithDefaultLabel\b[^}]*\} from '\.\/tax-and-service-charge\.util'/);
  assert.match(util, /\(row as \{ defaultLabel\?: string \}\)\.defaultLabel = isHotelDefaultRow\(row\) \? label : ''/, 'hàm thuần gắn nhãn CHỈ cho dòng isHotelDefault');
  assert.match(model, /isHotelDefault: boolean/, 'DTO mang cờ do máy chủ tính (R-02-13-10)');
});

test('NỐI DÂY sắp xếp cột Mức: ô hiện percentageText nhưng máy chủ nhận Percentage (percentageText không nằm trong danh sách được sắp)', () => {
  assert.match(list, /override handleSortData\(e: any\) \{\s*super\.handleSortData\(e\.active === 'percentage' \? \{ \.\.\.e, active: 'Percentage' \} : e\);\s*\}/);
});

test('danh sách chuẩn ĐẦY ĐỦ (A-92 mục 3): Thêm · Xuất Excel · Nhập Excel · Lịch sử; menu hàng loạt Xuất đã chọn · Đặt Sử dụng · Đặt Ngừng sử dụng · Xoá (CUỐI); quyền theo hành động đơn; cỡ trang 50', () => {
  for (const token of ['addBtn(', 'exportBtn(() => this.exportExcel(), this.roleKey.Export)', 'importBtn(() => this.openImportDialog(), this.roleKey.Edit)', 'this.historyPageAction', 'exportSelectedBulk(() => this.exportSelected(), this.roleKey.Export)', 'this.service.batchActivate(rows)', 'this.service.batchDeactivate(rows)']) {
    assert.ok(list.includes(token), `thiếu: ${token}`);
  }
  const bulk = /get bulkActions\(\) \{[\s\S]*?\n  \}/.exec(list)?.[0] ?? '';
  const pos = ['exportSelectedBulk', "'toggle_on'", "'toggle_off'", 'deleteBulk'].map((n) => bulk.indexOf(n));
  assert.ok(pos.every((i) => i >= 0), `thiếu mục menu hàng loạt: ${JSON.stringify(pos)}`);
  assert.deepEqual([...pos].sort((a, b) => a - b), pos, 'mục phá huỷ (Xoá) đặt CUỐI');
  assert.match(bulk, /bulkBtn\('toggle_on'[\s\S]*?role: this\.roleKey\.Edit/);
  assert.match(bulk, /bulkBtn\('toggle_off'[\s\S]*?role: this\.roleKey\.Edit/);
  assert.match(bulk, /deleteBulk\(\(\) => this\.bulkDelete\(\), this\.roleKey\.Delete\)/);
  assert.match(list, /defaultPageSize\(\): number \{ return TAX_AND_SERVICE_CHARGE_PAGE_SIZE; \}/);
  assert.match(model, /TAX_AND_SERVICE_CHARGE_PAGE_SIZE = 50;/);
  assert.match(list, /rowActions\(\) \{\s*return \[\s*editRow\([^)]*\)[^\]]*\{ \.\.\.this\.historyRowAction, out: true \},\s*\];/, 'rowActions chỉ Sửa + Lịch sử là nút thẳng (batch_gate: bulkActions có delete ⇒ không deleteRow; S9 2026-12-24 không menu «⋮» một mục)');
  assert.doesNotMatch(list, /deleteRow\(/);
});

test('KHÔNG hộp đếm tham chiếu (số tham chiếu luôn 0 — R-02-13-8): không CountReferences / createCountConfirm / createGuardedBulkConfirm ở màn, hộp Sửa lẫn service', () => {
  for (const [name, text] of [['list', list], ['edit', edit], ['service', service], ['model', model]]) {
    assert.doesNotMatch(text, /countReferences|CountReferences|createCountConfirm|createGuardedBulkConfirm|count-confirm/, `${name} nhắc đếm tham chiếu`);
  }
  assert.match(service, /count\(params: Record<string, unknown> = \{\}\)/);
  assert.match(service, /batchActivate\(/);
  assert.match(service, /batchDeactivate\(/);
  assert.match(service, /'\/api\/main\/TaxAndServiceCharge'/, 'baseUrl khớp api.yaml baseRoute');
});

test('ô Mức ĐỔI KIỂU theo Loại: mẫu @switch (domain) — tax ⇒ ct-field select + taxRateOptions; mặc định ⇒ ct-field money (≤ 2 chữ số thập phân, hậu tố %); CÙNG controlOptions.percentage', () => {
  const sw = /@switch \(domain\) \{[\s\S]*?\n\s{8}\}/.exec(editHtml)?.[0] ?? '';
  assert.ok(sw, 'thiếu @switch (domain)');
  assert.match(sw, /@case \('tax'\) \{\s*<ct-field type="select" \[options\]="controlOptions\.percentage" \[dataSource\]="taxRateOptions" \/>/);
  assert.match(sw, /@default \{\s*<ct-field type="money" \[options\]="controlOptions\.percentage" \[maxDecimals\]="2" currency="%"/);
  assert.match(edit, /get domain\(\): PercentageDomain \{\s*return percentageDomain\(this\.form\?\.get\('type'\)\?\.value\);\s*\}/);
  assert.match(edit, /readonly taxRateOptions: TaxRateOption\[\] = taxRateOptions\(\);/);
});

test('ĐỔI Loại ⇒ Mức làm trống: valueChanges của ô Loại → onTypeChanged chỉ phản ứng khi `dirty` và ngoài cờ chống vòng, gọi applyTypeChange rồi đặt lại trạng thái khoá ô Mức', () => {
  assert.match(edit, /this\.form\.get\('type'\)\?\.valueChanges\.pipe\(takeUntilDestroyed\(this\.destroyRef\)\)\.subscribe\(\(v\) => this\.onTypeChanged\(v\)\)/);
  const fn = /private onTypeChanged\(_value: unknown\): void \{[\s\S]*?\n  \}/.exec(edit)?.[0] ?? '';
  assert.ok(fn, 'thiếu onTypeChanged');
  assert.match(fn, /if \(this\.applyingDependents \|\| !this\.form\.get\('type'\)\?\.dirty\) return;/, 'nạp dữ liệu (patchValue, chưa dirty) KHÔNG kích luật');
  assert.match(fn, /applyTypeChange\(\{ percentage: this\.form\.get\('percentage'\)\?\.value \}\)/);
  assert.match(fn, /this\.form\.get\('percentage'\)\?\.setValue\(next\.percentage\)/);
  assert.match(fn, /this\.syncPercentageAvailability\(\)/);
  assert.match(edit, /private readonly percentageRule = \(control: AbstractControl\)[\s\S]*?percentageError\(control\.parent\?\.get\('type'\)\?\.value, control\.value\)/, 'validator miền Mức theo Loại dùng hàm thuần');
  assert.match(edit, /percentage: \[null, \[Validators\.required, this\.percentageRule\]\]/);
  assert.match(edit, /type: \[null, \[Validators\.required\]\]/, 'Loại KHÔNG điền sẵn (R-02-13-2)');
  assert.match(edit, /status: \[true\]/, 'Trạng thái bật sẵn (R-02-13-9)');
});

test('LƯU: saveApi dựng thân bằng hàm thuần ĐỦ trường (Sửa kèm id + mốc khoá lạc quan A-140 C2), không hotelId, không gửi thẳng form; Create dùng service.create, Edit dùng service.edit; ERR-STATE ⇒ nạp lại', () => {
  const save = /override saveApi = \(isEdit: boolean\): any => \{[\s\S]*?\n  \};/.exec(edit)?.[0] ?? '';
  assert.ok(save, 'thiếu saveApi');
  assert.match(save, /const raw = this\.form\.getRawValue\(\);/, 'getRawValue gồm cả ô đang khoá (mức mặc định)');
  assert.match(save, /if \(isEdit\) return this\.submitEdit\(raw\);/);
  assert.match(save, /firstValueFrom\(this\.service\.create\(buildCreatePayload\(raw\) as unknown as TaxAndServiceChargeCommand\)\)/);
  assert.match(edit, /this\.service\.edit\(withEditStamp\(buildEditPayload\(raw, this\.recordId\), this\.data\?\.dto\) as unknown as TaxAndServiceChargeCommand\)/, 'mốc đọc từ data.dto LÚC GỬI (sau «Lưu» giữ hộp footer đã thay bản mới)');
  assert.match(edit, /if \(isStaleReply\(this\.responseAdapter\.mutation\(res\)\)\) this\.initFormWithDto\(/, 'ERR-STATE ⇒ nạp lại bản mới nhất');
  assert.doesNotMatch(edit, /hotelId/i, 'KHÔNG hotelId ở hộp Sửa (A-83)');
  assert.doesNotMatch(model, /hotelId/i, 'KHÔNG hotelId ở model');
  assert.match(util, /export function buildEditPayload[\s\S]*?status: r\.status === true/, 'status bool thật khi Sửa');
});

test('MỨC MẶC ĐỊNH (R-02-13-10): ba ô Loại · Mức · Trạng thái khoá THẬT từ .ts TRƯỚC initFormWithDto; mẫu: dải g-note theo Loại, nút Xoá ẨN, nút Lưu ẨN (readonly)', () => {
  assert.match(edit, /get isHotelDefault\(\): boolean \{\s*return isHotelDefaultRow\(this\.data\?\.dto\);\s*\}/);
  assert.match(edit, /const LOCKED_WHEN_DEFAULT = \['type', 'percentage', 'status'\] as const;/);
  assert.match(edit, /ngOnInit\(\) \{\s*if \(this\.isHotelDefault\) this\.lockDefaultFields\(\);\s*this\.initFormWithDto\(/, 'khoá TRƯỚC initFormWithDto (ảnh chụp disabled lúc dựng controlOptions)');
  assert.match(edit, /control\.disable\(\{ emitEvent: false \}\);\s*this\.updateControlOptionsValueByName\(name\);/);
  assert.match(edit, /afterSetFormFromDto\(\): void \{\s*if \(this\.isHotelDefault\) this\.lockDefaultFields\(\);/, 'bản MỚI NHẤT (GetById) là mức mặc định ⇒ khoá thêm');
  assert.match(editHtml, /@if \(isHotelDefault\) \{\s*<div class="g-note g-note--info">[\s\S]*?\{\{ defaultLockedKey \| translate \}\}/);
  assert.match(editHtml, /\[roleDelete\]="isHotelDefault \? '' : data\.roleKey\.Delete"/, 'nút Xoá ẨN với mức mặc định');
  assert.match(editHtml, /\[readonly\]="isHotelDefault"/);
  assert.match(edit, /defaultLockedNoteKey\(this\.data\?\.dto\?\.type, this\.data\?\.dto\?\.status\)/, 'ghi chú theo Loại + Trạng thái của bản ghi (mức mặc định vốn đã Ngừng có câu riêng — decisions #24)');
});

test('XOÁ (T3): nút Xoá CHUẨN của footer + hộp xác nhận chuẩn nêu tên mức; KHÔNG móc beforeDelete (không đếm tham chiếu); hộp một cột, MỘT khối không tiêu đề (3 ô < 5), KHÔNG CSS riêng', () => {
  // UL22 (lõi 2026-11-30): đủ nút — KHÔNG ẩn nút phụ. «Lưu và thêm mới» ⇒ Loại về trống ⇒ móc khoá lại ô Mức theo Loại.
  assert.match(editHtml, /<g-dialog-footer [^>]*\[deleteApi\]="deleteApi"[^>]*\[confirmMessage\]="deleteConfirmMessage"/);
  assert.doesNotMatch(editHtml, /hideSaveNew/);
  assert.match(edit, /afterResetForNext\(\): void \{\s*this\.syncPercentageAvailability\(\);/);
  assert.doesNotMatch(editHtml, /beforeDelete/);
  assert.match(edit, /confirm\.delete\.message`, \{ name \}/);
  assert.match(editHtml, /<section class="g-fg">\s*<div class="g-form-row g-form-row--1">/);
  assert.doesNotMatch(editHtml, /\bstyle\s*=|<style/, 'KHÔNG CSS riêng (prep-prompt mục 5)');
  assert.doesNotMatch(listHtml, /\bstyle\s*=|<style/);
});

test('Ô lọc / ô lưới: màn KHÔNG tự dựng #findTpl / #cellTpl (cột dùng ô mặc định của lõi) nên không còn bẫy khoá `<cột>_find` (lessons #1); mọi col.key nếu có phải đúng ngữ cảnh', () => {
  assert.doesNotMatch(listHtml, /col\.key ===/, 'màn dùng ô mặc định của lõi — không so col.key ở mẫu');
  assert.doesNotMatch(listHtml, /headerFind|#findTpl|#cellTpl/);
});

test('NỐI VỚI LÕI: hàng lọc dựng từ findColumnConfigs có `key: c.key + \'_find\'` (lessons #1) — lõi đổi quy ước hậu tố thì test này ĐỎ ngay (không mù)', () => {
  const kit = resolve(ROOT, JSON.parse(readFileSync(join(ROOT, 'fe-app.json'), 'utf8')).kit);
  const core = readFileSync(join(kit, 'platform', 'ui', 'base', 'base-main-module.component.ts'), 'utf8');
  assert.match(core, /findColumnConfigs = this\.columnConfigs\.map\(c => \(\{\s*\.\.\.c,\s*key: c\.key \+ '_find',/);
});

test('ROUTE: main.routes.ts có đúng một khối path `tax-and-service-charge` = RouterLink của RoleController TaxAndServiceCharge (script sso-075), nạp TaxAndServiceChargeComponent', () => {
  const routes = readFileSync(join(APP, 'features', 'main', 'main.routes.ts'), 'utf8');
  const blocks = routes.match(/path: 'tax-and-service-charge'/g) ?? [];
  assert.equal(blocks.length, 1, 'đúng MỘT khối route');
  assert.match(routes, /path: 'tax-and-service-charge',[^\n]*\n\s*loadComponent: \(\) => import\('\.\/tax-and-service-charge\/tax-and-service-charge\.component'\)\.then\(c => c\.TaxAndServiceChargeComponent\)/);
});

test('SSO: script đăng ký ĐÚNG RouterLink `tax-and-service-charge` và controller TaxAndServiceCharge (khớp route + moduleName)', () => {
  const sql = readFileSync(join(ROOT, '..', 'scripts', 'sql', '2026-11-23_sso-075_tax-and-service-charge.sql'), 'utf8');
  assert.match(sql, /\(N'TaxAndServiceCharge', '[A-Z]+', N'Mức thuế phí'[^\n]*N'tax-and-service-charge', 0\)/, 'nhóm menu do script SSO quyết (A-140 C1 — hai vùng); test chỉ canh controller + RouterLink');
  assert.match(list, /override moduleName = 'TaxAndServiceCharge';/);
  assert.match(list, /override modulePrefix = 'tax-and-service-charge';/);
});

test('i18n: vi / en cùng bộ khoá lá; mọi khoá `tax-and-service-charge.*` mà ts / html dùng đều có; có khoá mô tả giúp (helpBody)', () => {
  const vi = i18n('vi');
  const en = i18n('en');
  assert.deepEqual(leaves(vi), leaves(en), 'vi / en lệch khoá lá');
  const root = vi['tax-and-service-charge'];
  assert.ok(root, 'thiếu khoá gốc tax-and-service-charge');
  const have = new Set(leaves(root));
  const used = new Set();
  for (const text of [list, listHtml, edit, editHtml]) {
    for (const m of text.matchAll(/['"`]tax-and-service-charge\.([A-Za-z0-9_.-]+)['"`]/g)) used.add(m[1]);
    for (const m of text.matchAll(/\$\{this\.modulePrefix\}\.([A-Za-z0-9_.-]+)/g)) used.add(m[1]);
  }
  for (const key of ['typeTax', 'typeServiceCharge', 'defaultLocked.tax', 'defaultLocked.serviceCharge', 'defaultLockedStopped.tax', 'defaultLockedStopped.serviceCharge', 'error.taxRate', 'error.range', 'confirm.delete.message', 'helpBody', 'bulkDeleteMessage', 'chipsLabel', 'chipAria', 'loadError.title', 'loadError.hint']) used.add(key);
  const dynamic = new Set(['error.${code}', 'defaultLocked.tax', 'defaultLocked.serviceCharge']);
  const missing = [...used].filter((k) => !have.has(k) && !k.includes('${') && !k.endsWith('.') && !dynamic.has(k));   // khoá kết thúc bằng '.' = tiền tố động (vd error.${code}) — hai khoá lá error.taxRate / error.range được kiểm riêng ở dưới
  assert.deepEqual(missing, [], `khoá i18n thiếu: ${missing.join(', ')}`);
  assert.match(vi['tax-and-service-charge'].error.taxRate, /Thuế suất chỉ nhận 0, 5, 8 hoặc 10/);
  assert.match(vi['tax-and-service-charge'].error.range, /từ 0 đến 100, tối đa 2 chữ số thập phân/);
});
