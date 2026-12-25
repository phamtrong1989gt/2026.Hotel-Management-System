// =============================================================================
// advanced-note-wiring.test.mjs — canh phần KHÔNG chạy được trong node thuần của màn Ghi chú nâng cao: (1) NỐI DÂY giữa component và hàm thuần (đọc mã nguồn bằng chuỗi — component cần Angular nên không dựng được ở đây);
//   (2) quyết định của dev đã chốt mà một lần sửa vô ý dễ phá: KHÔNG Xuất / Nhập Excel (2026-11-22), ô chọn dòng đứng ĐẦU, nút «Lưu và thêm mới» chuẩn của footer (decisions #8), lỗi theo trường KHÔNG chiếu tay (Platform 2.33.0),
//   danh mục THEO KHÁCH SẠN (A-97: FE không gửi HotelId, làm mới tài khoản thì tải lại lưới), chữ báo xoá / ngừng sử dụng đi qua helper lõi; (3) i18n vi / en cùng bộ khoá lá, đủ năm khoá của hai hộp xác nhận (M4 · M6), mọi khoá module dùng đều có thật.
//   Vì sao đọc chuỗi: đây là cách rẻ nhất để nối «hàm thuần đúng» với «màn có gọi hàm đó» — thiếu bước nối thì ô lọc «Chưa phân loại» không bao giờ chạy mà test hàm thuần vẫn xanh (đã có tiền lệ ở module khác).
//   Giới hạn nói thẳng: kiểm CHUỖI mã nguồn, KHÔNG dựng component / hộp / gọi BE; hình dạng thật trên trình duyệt: CHƯA KIỂM.
//   Chạy: `npm run check:unit` (thuộc chuỗi `npm run check`) hoặc `node --test scripts/tests/advanced-note-wiring.test.mjs`.
// =============================================================================

import test from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { join, resolve } from 'node:path';
import { APP, ROOT } from './_ts-loader.mjs';

const DIR = process.env.ADVANCED_NOTE_FE_DIR || join(APP, 'features', 'main', 'advanced-note');   // biến môi trường: đột biến trên BẢN SAO
const read = (...p) => readFileSync(join(DIR, ...p), 'utf8');
// Bỏ chú thích khối, chú thích dòng `//` và `<!-- -->` để chỉ soi MÃ (chú thích được phép nhắc tên hàm / nút đã bỏ).
const code = (text) => text.replace(/<!--[\s\S]*?-->/g, '').replace(/\/\*[\s\S]*?\*\//g, '').replace(/^\s*\/\/.*$/gm, '').replace(/\s\/\/.*$/gm, '');

const list = code(read('advanced-note.component.ts'));
const listHtml = code(read('advanced-note.component.html'));
const edit = code(read('edit', 'advanced-note-edit.component.ts'));
const editHtml = code(read('edit', 'advanced-note-edit.component.html'));
const service = code(read('advanced-note.service.ts'));
const model = code(read('advanced-note.model.ts'));

/** Danh sách khoá lá của một đối tượng i18n lồng nhau (đường dẫn chấm), đã sắp. */
const leaves = (obj, prefix = '') => Object.entries(obj).flatMap(([k, v]) => (v !== null && typeof v === 'object' ? leaves(v, `${prefix}${k}.`) : [`${prefix}${k}`])).sort();
const i18n = (lang) => JSON.parse(readFileSync(join(DIR, 'i18n', `${lang}.json`), 'utf8'));

test('NỐI DÂY: màn ghi đè convertArrayParamsToString và đưa qua applyTypeFilter — đường DUY NHẤT cấp tham số cho SearchPaged lẫn Count (hàng chip)', () => {
  assert.match(list, /protected override convertArrayParamsToString\(params: any\): any \{\s*return applyTypeFilter\(super\.convertArrayParamsToString\(params\)\);\s*\}/);
  assert.match(list, /import \{[^}]*\bapplyTypeFilter\b[^}]*\} from '\.\/advanced-note-filter\.util'/);
});

test('Ô lọc / ô lưới cột Loại: g-table-template nhận [headerFind] + [content]; ô lọc là ô chọn NHIỀU dùng danh mục có «Chưa phân loại»; không khai placeholder / class (UI-12)', () => {
  assert.match(listHtml, /\[headerFind\]="findTpl"/);
  assert.match(listHtml, /\[content\]="cellTpl"/);
  const find = /<ct-select-for-storage\b[^>]*>/.exec(listHtml)?.[0] ?? '';
  assert.ok(find, 'thiếu ct-select-for-storage trong #findTpl');
  assert.match(find, /\[multiline\]="true"/);
  assert.match(find, /\[dataSource\]="typeFindOptions"/, 'tên getter KHÔNG chứa «filter» (UL6 khớp theo tên)');
  assert.doesNotMatch(find, /\bplaceholder\s*=|\bclass\s*=|\bplain\b/, 'có placeholder / class / plain ⇒ UI-12 đòi nhãn (ô lọc trong cột không cần nhãn)');
  assert.match(listHtml, /element\.type == null[\s\S]*advanced-note\.typeUnclassified/, 'ô lưới Loại trống phải hiện chữ «Chưa phân loại»');
  assert.match(listHtml, /<g-cell-find\b/, 'cột khác phải giữ ô lọc mặc định của lõi');
  assert.match(listHtml, /<g-cell\b/, 'cột khác phải giữ ô lưới mặc định của lõi');
});

test('KHOÁ CỘT ĐÚNG NGỮ CẢNH: ô LỌC (#findTpl, hàng find của lõi) so `type_find`; ô LƯỚI (#cellTpl, cột dữ liệu) so `type` — nhầm một trong hai thì nhánh «Chưa phân loại» không bao giờ chạy mà mọi kiểm tra chuỗi khác vẫn xanh', () => {
  const findTpl = /<ng-template #findTpl\b[\s\S]*?<\/ng-template>/.exec(listHtml)?.[0] ?? '';
  const cellTpl = /<ng-template #cellTpl\b[\s\S]*?<\/ng-template>/.exec(listHtml)?.[0] ?? '';
  assert.ok(findTpl && cellTpl, 'thiếu #findTpl / #cellTpl');
  assert.match(findTpl, /@if \(col\.key === 'type_find'\)[\s\S]*?<ct-select-for-storage/, 'ô lọc Loại phải nằm trong nhánh `col.key === \'type_find\'`');
  assert.doesNotMatch(findTpl, /col\.key === 'type'(?!_)/, 'trong #findTpl `col.key === \'type\'` KHÔNG BAO GIỜ đúng (khoá hàng lọc có hậu tố _find)');
  assert.match(cellTpl, /col\.key === 'type' && element\.type == null/, 'ô lưới đọc cột dữ liệu ⇒ khoá `type` không hậu tố');
  assert.doesNotMatch(cellTpl, /_find/, 'ô lưới không được so khoá hàng lọc');
  assert.doesNotMatch(listHtml, /col\.key === '(?!type_find'|type')/, 'mọi chỗ so col.key khác ở template phải được rà lại theo ngữ cảnh lưới / hàng lọc');
});

test('NỐI VỚI LÕI: hàng lọc của g-table-template dựng từ findColumnConfigs có `key: c.key + \'_find\'` (base-main-module.component.ts của nguồn chung) — lõi đổi quy ước hậu tố thì test này ĐỎ và `type_find` phải được xét lại', () => {
  const kit = resolve(ROOT, JSON.parse(readFileSync(join(ROOT, 'fe-app.json'), 'utf8')).kit);
  const core = readFileSync(join(kit, 'platform', 'ui', 'base', 'base-main-module.component.ts'), 'utf8');
  assert.match(core, /findColumnConfigs = this\.columnConfigs\.map\(c => \(\{\s*\.\.\.c,\s*key: c\.key \+ '_find',/, 'findColumnConfigs không còn đặt key = c.key + \'_find\'');
  assert.match(core, /displayedColumnsFind = this\.columnConfigs\.filter\(c => c\.visible\)\.map\(c => c\.key \+ '_find'\)/);
  const table = readFileSync(join(kit, 'platform', 'ui', 'table', 'g-table-template', 'g-table-template.component.html'), 'utf8');
  assert.match(table, /@for \(col of findColumnConfigs; track \$index\)[\s\S]*?headerFind; context: \{ col: col \}/, 'headerFind không còn nhận cột của findColumnConfigs');
});

test('Cột M1 theo screens.yaml: ô chọn dòng ĐẦU TIÊN → STT → Mã → Tên → Loại → Trạng thái → Ngày tạo → Ngày sửa → thao tác; Loại cùng key advancedNoteTypes ở ô lưới và ô lọc', () => {
  const at = (needle) => list.indexOf(needle);
  const order = ['colSelect()', 'colStt()', "col('code'", "col('name'", "col('type'", "col('status'", "col('createdDate'", "col('updatedDate'", 'colAction()'].map(at);
  assert.ok(order.every((i) => i >= 0), `thiếu cột: ${JSON.stringify(order)}`);
  assert.deepEqual([...order].sort((a, b) => a - b), order, 'thứ tự cột sai');
  assert.match(list, /col\('type', \{[^}]*cell: cellCategory\('advancedNoteTypes', \{ pill: true, icons: ADVANCED_NOTE_TYPE_ICONS \}\)[^}]*find: findSelect\('advancedNoteTypes', \{ multi: true \}\)/, 'pill xám trung tính (không colors) nhưng MỌI giá trị có icon + chữ (UL25)');
  assert.match(model, /ADVANCED_NOTE_TYPE_ICONS[^=]*=\s*\{\s*0:\s*'[a-z_]+',\s*1:\s*'[a-z_]+'\s*\}/, 'UL25: đủ icon cho CẢ HAI giá trị enum (0 Khách thấy được · 1 Chỉ nhân viên thấy)');
  assert.match(list, /col\('status', \{[^}]*cellBoolPillPreset\('inUse', 'success', 'muted'\)[^}]*findBool\(\)/, 'D13 (dev 2026-12-24): cột Trạng thái là pill «Sử dụng / Ngừng sử dụng» của lõi');
});

test('D13 (dev 2026-12-24): «Ngày tạo / Ngày sửa» ẩn mặc định (hidden: true); chip + cột + công tắc dùng chữ «Sử dụng / Ngừng sử dụng» của module; «Lịch sử» là NÚT THẲNG (menu «⋮» chỉ có một mục); hộp Sửa nạp dữ liệu một lần (S6)', () => {
  assert.match(list, /col\('createdDate', \{[^}]*hidden: true[^}]*\}\)/);
  assert.match(list, /col\('updatedDate', \{[^}]*hidden: true[^}]*\}\)/);
  assert.match(list, /\{ id: 1, name: this\.translate\.instant\('advanced-note\.chipOn'\) \}, \{ id: 0, name: this\.translate\.instant\('advanced-note\.chipOff'\) \}/);
  assert.match(list, /\{ \.\.\.this\.historyRowAction, out: true \}/, 'một mục duy nhất ngoài «Sửa» ⇒ không dựng menu «⋮»');
  assert.match(edit, /protected override readonly patchDtoOnce = true;/, 'S6: hộp Sửa nạp DTO một lần (không đè giá trị người dùng đang gõ)');
  const vi = i18n('vi')['advanced-note']; const en = i18n('en')['advanced-note'];
  assert.equal(vi.chipOn, 'Sử dụng');
  assert.equal(vi.chipOff, 'Ngừng sử dụng');
  assert.ok(en.chipOn && en.chipOff, 'en cũng phải có chipOn / chipOff');
  assert.ok(!/[Hh]ủy|[Xx]óa/.test(JSON.stringify(vi)), 'S11: chính tả «huỷ / xoá» (không «hủy / xóa»)');
});

test('dev chốt 2026-11-22: KHÔNG Xuất / Nhập Excel, KHÔNG «Xuất đã chọn», KHÔNG quyền Export — màn không nhắc nút / hàm / quyền nào của chúng', () => {
  for (const token of ['exportBtn(', 'importBtn(', 'exportSelectedBulk(', 'exportExcel', 'exportSelected', 'openImportDialog', 'roleKey.Export', "'Export'", 'GImportDialog']) {
    assert.ok(!list.includes(token), `màn danh sách còn nhắc ${token}`);
  }
  assert.match(list, /for \(const a of \['Index', 'Edit', 'Delete'\]\)/, 'quyền fail-closed chỉ gồm Index · Edit · Delete');
  assert.ok(!/Export|Import/.test(service.replace(/\bImportant\b/g, '')), 'service không được có endpoint Export / Import');
});

test('Menu hàng loạt: Đặt Sử dụng · Đặt Ngừng sử dụng · Xoá hàng loạt (mục phá huỷ CUỐI); nút trang Thêm mới + Lịch sử; dòng chỉ Sửa + Lịch sử (batch_gate: không deleteRow)', () => {
  const bulk = /get bulkActions\(\) \{[\s\S]*?\n  \}/.exec(list)?.[0] ?? '';
  const order = ["bulkActivate'", "bulkDeactivate'", 'deleteBulk('].map((n) => bulk.indexOf(n));
  assert.ok(order.every((i) => i >= 0) && order[0] < order[1] && order[1] < order[2], `thứ tự menu hàng loạt: ${JSON.stringify(order)}`);
  assert.match(list, /addBtn\([\s\S]*this\.historyPageAction/);
  assert.match(list, /editRow\([\s\S]*this\.historyRowAction/);
  assert.ok(!list.includes('deleteRow('), 'batch_gate: bulkActions có delete ⇒ không deleteRow');
});

test('M6 theo recipe B24 của lõi: createGuardedBulkConfirm + countReferencesBatch; KHÔNG blockedBy / lineParams / blockedNote (không có «con chặn»)', () => {
  assert.match(list, /createGuardedBulkConfirm\(\)/);
  assert.match(list, /countApi: \(rows\) => this\.service\.countReferencesBatch\(rows\)/);
  assert.match(list, /i18nPrefix: 'advanced-note\.confirm\.deactivateBulk'/);
  for (const token of ['blockedBy', 'lineParams', 'blockedNote']) assert.ok(!list.includes(token), `màn danh sách không được dùng ${token}`);
});

test('Cỡ trang mặc định 50 (R-01-05-18): model khai 50 và màn ghi đè ĐÚNG accessor defaultPageSize (không ghi đè initParams / setDefaultFind)', () => {
  assert.match(model, /export const ADVANCED_NOTE_PAGE_SIZE = 50;/);
  assert.match(list, /protected override get defaultPageSize\(\): number \{ return ADVANCED_NOTE_PAGE_SIZE; \}/);
  assert.ok(!/initParams|override setDefaultFind/.test(list));
});

test('Hộp M2: «Lưu và thêm mới» CHUẨN của footer được giữ (không hideSaveNew — decisions #8); lỗi theo trường KHÔNG chiếu tay (không mat-error, không g-field__note--warn)', () => {
  assert.ok(!editHtml.includes('hideSaveNew'), 'decisions #8: chấp nhận nút «Lưu và thêm mới» của footer');
  assert.ok(!editHtml.includes('g-field__note--warn'), 'Platform 2.33.0: ô chọn / công tắc tự hiện khoá server');
  assert.ok(!/<mat-error/.test(editHtml));
  assert.match(editHtml, /\[beforeDelete\]="checkDelete"/);
  assert.match(editHtml, /<ct-field type="select" \[options\]="controlOptions\.type" \[dataSource\]="categoryData\?\.advancedNoteTypes"/);
  assert.match(editHtml, /\[placeholder\]="'advanced-note\.typeUnclassified' \| translate"/, 'chữ mục rỗng / gợi ý của ô Loại phải là «Chưa phân loại» đã dịch');
  assert.ok(!/ct-field type="toggle"[^>]*\bnote\b/.test(editHtml));
});

test('Hộp M2: ô Loại KHÔNG bắt buộc + trống sẵn; Trạng thái bật sẵn; Mã ≤ 50 có mẫu ký tự chung; Tên ≤ 200; M4 nêu Tên (titleParams); thân lệnh qua buildSavePayload', () => {
  assert.match(edit, /type: \[null\],/);
  assert.match(edit, /status: \[true\],/);
  assert.match(edit, /code: \[null, \[Validators\.required, notBlank, Validators\.maxLength\(50\), patternWithMessage\(ADVANCED_NOTE_CODE_PATTERN, 'advanced-note\.codeFormat'\)\]\]/);
  assert.match(edit, /name: \[null, \[Validators\.required, notBlank, Validators\.maxLength\(200\)\]\]/);
  assert.match(edit, /titleParams: \{ name: value\.name \}/);
  assert.match(edit, /const value = buildSavePayload\(this\.form\.getRawValue\(\), isEdit\);/);
  assert.match(edit, /i18nPrefix: 'advanced-note\.confirm\.deactivate'/);
  assert.match(edit, /blockedKey: 'advanced-note\.deleteBlocked'/);
  assert.match(edit, /gate\.outcome === 'failed'[\s\S]*gate\.outcome === 'cancelled'/);
});

test('Danh mục THEO KHÁCH SẠN: FE không gửi HotelId (model / service / hộp — A-83, R-01-05-17), không đọc categoryData của entity, baseUrl đúng api.yaml baseRoute', () => {
  for (const [name, text] of [['list', list], ['listHtml', listHtml], ['edit', edit], ['editHtml', editHtml]]) assert.ok(!/categoryData\??\.advancedNotes\b|categoryData\??\.?\[['"]advancedNotes['"]\]/.test(text), `${name} đọc categoryData.advancedNotes`);
  for (const [name, text] of [['model', model], ['service', service], ['list', list], ['edit', edit]]) assert.ok(!/hotelId|HotelId|HOTEL_/.test(text), `${name} nhắc hotelId`);
  assert.match(service, /serverAPI \+ '\/api\/main\/AdvancedNote'/);
  for (const ep of ['/Count', '/CountReferences/', '/CountReferencesBatch', "'/BatchActivate'", "'/BatchDeactivate'"]) assert.ok(service.includes(ep), `service thiếu ${ep}`);
});

test('Làm mới tài khoản / quyền (`account`) cùng đơn vị ⇒ tải lại TRANG đang xem bằng searchPage(); đổi đơn vị (khách sạn) đi nhánh dọn lưới (HÀNH VI: advanced-note-context.test.mjs — A-140 C7); lõi vẫn gọi onContextChanged của màn', () => {
  assert.match(list, /protected override onContextChanged\(change: ContextChange\): void \{\s*if \(change\.kind !== 'account'\) return;[\s\S]{0,200}?this\.searchPage\(\);[\s\S]{0,300}?this\.hotelTurn\+\+;/);
  assert.match(list, /import type \{ ContextChange \} from '@core\/services\/role-context\.service';/);
  const kit = resolve(ROOT, JSON.parse(readFileSync(join(ROOT, 'fe-app.json'), 'utf8')).kit);
  assert.match(readFileSync(join(kit, 'platform', 'ui', 'base', 'base-main-module.component.ts'), 'utf8'), /this\.onContextChanged\(change\);/, 'lõi đổi tên móc ngữ cảnh ⇒ màn không còn tải lại');
});

test('Trợ giúp nói danh mục theo khách sạn (A-97), không còn nói «dùng chung»', () => {
  assert.match(i18n('vi')['advanced-note'].helpBody, /của khách sạn đang mở[\s\S]*Mỗi khách sạn có danh mục riêng/);
  assert.match(i18n('en')['advanced-note'].helpBody, /of the current hotel[\s\S]*Each hotel has its own list/);
  assert.ok(!/dùng chung/.test(i18n('vi')['advanced-note'].helpBody) && !/is shared/.test(i18n('en')['advanced-note'].helpBody));
});

test('Route: main.routes.ts có khối advanced-note đúng khuôn (path = RouterLink của script sso-069, loadComponent, breadcrumb rỗng)', () => {
  const routes = readFileSync(join(APP, 'features', 'main', 'main.routes.ts'), 'utf8');
  assert.match(routes, /path: 'advanced-note',[^\n]*\n\s*loadComponent: \(\) => import\('\.\/advanced-note\/advanced-note\.component'\)\.then\(c => c\.AdvancedNoteComponent\),\n\s*data: \{ breadcrumb: '' \}/);
});

test('i18n: vi và en CÙNG bộ khoá lá, một khoá gốc `advanced-note`; hai hộp xác nhận đủ năm khoá (title · summary · line · ok · cancel)', () => {
  const vi = i18n('vi');
  const en = i18n('en');
  assert.deepEqual(Object.keys(vi), ['advanced-note']);
  assert.deepEqual(Object.keys(en), ['advanced-note']);
  assert.deepEqual(leaves(vi), leaves(en));
  for (const prefix of ['deactivate', 'deactivateBulk']) {
    for (const suffix of ['title', 'summary', 'line', 'ok', 'cancel']) {
      for (const lang of [vi, en]) assert.ok(typeof lang['advanced-note'].confirm[prefix][suffix] === 'string' && lang['advanced-note'].confirm[prefix][suffix].length > 0, `thiếu confirm.${prefix}.${suffix}`);
    }
  }
  for (const lang of [vi, en]) {
    assert.ok(lang['advanced-note'].confirm.deactivate.title.includes('{{name}}'), 'tiêu đề M4 phải nhận {{name}} (titleParams)');
    assert.ok(lang['advanced-note'].confirm.deactivate.summary.includes('{{n}}') && lang['advanced-note'].confirm.deactivateBulk.summary.includes('{{n}}'));
    assert.ok(lang['advanced-note'].confirm.deactivate.line.includes('{{table}}') && lang['advanced-note'].confirm.deactivate.line.includes('{{n}}'));
    assert.ok(['{{code}}', '{{name}}', '{{n}}'].every((p) => lang['advanced-note'].confirm.deactivateBulk.line.includes(p)));
    assert.ok(lang['advanced-note'].deleteBlocked.includes('{{n}}'));
    assert.ok(lang['advanced-note'].chipAria.includes('{{label}}') && lang['advanced-note'].chipAria.includes('{{count}}'));
    assert.ok(lang['advanced-note'].refTable.RoomAdvancedNote.length > 0, 'thiếu nhãn bảng tham chiếu RoomAdvancedNote');
    assert.ok(lang['advanced-note'].typeUnclassified.length > 0);
  }
});

test('i18n: MỌI khoá `advanced-note.*` mà mã module dùng (trong dấu nháy) đều có thật ở vi.json — không khoá mồ côi', () => {
  const vi = i18n('vi')['advanced-note'];
  const raw = [read('advanced-note.component.ts'), read('advanced-note.component.html'), read('edit', 'advanced-note-edit.component.ts'), read('edit', 'advanced-note-edit.component.html')].join('\n');
  const used = new Set([...raw.matchAll(/['"]advanced-note\.([A-Za-z0-9_-]+(?:\.[A-Za-z0-9_-]+)*)/g)].map((m) => m[1]));
  assert.ok(used.size >= 15, `quét được quá ít khoá (${used.size}) — regex hỏng?`);
  for (const path of used) {
    const hit = path.split('.').reduce((node, key) => (node && typeof node === 'object' ? node[key] : undefined), vi);
    assert.ok(hit !== undefined, `khoá advanced-note.${path} được dùng nhưng KHÔNG có ở vi.json`);
  }
});
