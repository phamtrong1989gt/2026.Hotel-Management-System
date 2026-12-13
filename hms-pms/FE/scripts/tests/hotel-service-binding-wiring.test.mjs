// =============================================================================
// hotel-service-binding-wiring.test.mjs — canh phần KHÔNG chạy được trong node thuần của màn «Gán dịch vụ cấu hình» (src/app/features/main/hotel-service-binding): (1) NỐI DÂY màn / mẫu HTML / service ↔ hàm thuần;
//   (2) NỐI DÂY với BE (đọc HotelServiceBindingController.cs: route + quyền của GetBindings · SearchHotels · SearchEligibleServices · SaveBinding · DeleteBinding) — FE gọi sai route / quyền thì máy chủ trả 404 / 403 chứ không báo lỗi lúc build;
//   (3) quyết định dev đã chốt mà một lần sửa vô ý dễ phá (2026-11-22): màn RIÊNG, lưới cố định KHÔNG phân trang / hàng tìm / chọn dòng / Excel, KHÔNG ô chọn Khách sạn ở màn lẫn hộp (2026-12-13 — khách sạn = đơn vị của vai trò),
//   không hiện mã kỹ thuật, Dịch vụ chọn bằng BẢNG từ SearchEligibleServices kèm Giá · Thuế · Phí (dev 2026-12-13), Bỏ gán LUÔN hỏi xác nhận trước khi gọi API; (4) i18n: vi · en CÙNG bộ khoá lá + CÙNG tham số, đủ ý nghĩa + hậu quả cho SÁU mã, mọi khoá mã dùng đều có thật.
//   Giới hạn nói thẳng: kiểm CHUỖI mã nguồn, KHÔNG dựng component / hộp / gọi BE thật; hình dạng thật trên trình duyệt: CHƯA KIỂM.
//   Đột biến thử trên BẢN SAO (không sửa mã thật): đặt `HSB_WIRING_DIR` (thư mục module), `HSB_WIRING_ROUTES` (main.routes.ts), `HSB_WIRING_BE` (thư mục App.Modules.PMS của BE) trỏ tới bản sao đã bị phá.
//   Chạy: `npm run check:unit` (thuộc chuỗi `npm run check`) hoặc `node --test scripts/tests/hotel-service-binding-wiring.test.mjs`.
// =============================================================================

import test from 'node:test';
import assert from 'node:assert/strict';
import { existsSync, readFileSync } from 'node:fs';
import { join } from 'node:path';
import { APP, ROOT } from './_ts-loader.mjs';

const DIR = process.env.HSB_WIRING_DIR || join(APP, 'features', 'main', 'hotel-service-binding');
const ROUTES_FILE = process.env.HSB_WIRING_ROUTES || join(APP, 'features', 'main', 'main.routes.ts');
const BE_ROOT = process.env.HSB_WIRING_BE || join(ROOT, '..', 'BE', 'Modules', 'App.Modules.PMS');
const readRaw = (...p) => readFileSync(join(DIR, ...p), 'utf8');
// Bỏ chú thích khối, chú thích dòng `//` và `<!-- -->` để chỉ soi MÃ (chú thích được phép nhắc tên hàm / nút đã bỏ).
const code = (text) => text.replace(/<!--[\s\S]*?-->/g, '').replace(/\/\*[\s\S]*?\*\//g, '').replace(/^\s*\/\/.*$/gm, '').replace(/\s\/\/.*$/gm, '');
const read = (...p) => code(readRaw(...p));
const readBe = (...p) => { const f = join(BE_ROOT, ...p); return existsSync(f) ? readFileSync(f, 'utf8') : null; };

const list = read('hotel-service-binding.component.ts');
const listHtml = read('hotel-service-binding.component.html');
const edit = read('edit', 'hotel-service-binding-edit.component.ts');
const editHtml = read('edit', 'hotel-service-binding-edit.component.html');
const service = read('hotel-service-binding.service.ts');
const model = read('hotel-service-binding.model.ts');
const util = read('hotel-service-binding.util.ts');

const leaves = (obj, prefix = '') => Object.entries(obj).flatMap(([k, v]) => (v !== null && typeof v === 'object' ? leaves(v, `${prefix}${k}.`) : [`${prefix}${k}`])).sort();
const leafMap = (obj, prefix = '') => Object.fromEntries(Object.entries(obj).flatMap(([k, v]) => (v !== null && typeof v === 'object' ? Object.entries(leafMap(v, `${prefix}${k}.`)) : [[`${prefix}${k}`, v]])));
const params = (s) => [...new Set([...String(s).matchAll(/\{\{\s*(\w+)\s*\}\}/g)].map((m) => m[1]))].sort();
const i18n = (lang) => JSON.parse(readFileSync(join(DIR, 'i18n', `${lang}.json`), 'utf8'));
const bodyOf = (text, signature, indent) => new RegExp(`${signature}[\\s\\S]*?\\n${indent}\\}`).exec(text)?.[0] ?? '';

test('Route: main.routes.ts có khối `hotel-service-binding` đúng khuôn (path = RouterLink của script sso-072, loadComponent, breadcrumb rỗng) và RouterLink khớp script SSO', () => {
  const routes = readFileSync(ROUTES_FILE, 'utf8');
  assert.match(routes, /path: 'hotel-service-binding',[^\n]*\n\s*loadComponent: \(\) => import\('\.\/hotel-service-binding\/hotel-service-binding\.component'\)\.then\(c => c\.HotelServiceBindingComponent\),\n\s*data: \{ breadcrumb: '' \}/);
  const sso = join(ROOT, '..', 'scripts', 'sql', '2026-11-22_sso-072_service.sql');
  if (existsSync(sso)) assert.match(readFileSync(sso, 'utf8'), /N'HotelServiceBinding',[^\n]*N'hotel-service-binding', 0\)/);
  assert.match(list, /override moduleName = 'HotelServiceBinding';/, 'moduleName = id adm.RoleController đăng ký ở SSO');
  assert.match(list, /override modulePrefix = 'hotel-service-binding';/);
});

test('Dữ liệu: KHÔNG SearchPaged — bảng bảy dòng đọc bằng GetBindings qua `searchPageApi()`; FE không gửi hotelId (máy chủ suy từ vai trò)', () => {
  assert.match(list, /override searchPageApi\(\): Observable<any> \{\s*return this\.service\.getBindings\(\);/);
  assert.match(service, /getBindings\(\): Observable[\s\S]*?this\.url \+ '\/GetBindings'/);
  assert.ok(!/searchPaged/.test(list), 'màn không gọi SearchPaged (BE không có)');
  for (const [name, text] of Object.entries({ list, listHtml, edit, editHtml, service, model })) assert.ok(!/hotelId\b/.test(text), name + ' không được mang hotelId');
});

test('KHÔNG ô chọn Khách sạn (dev 2026-12-13): màn và hộp Gán / Đổi không có ô nào chọn / hiện khách sạn, FE không gọi SearchHotels', () => {
  assert.ok(!/ct-select-for-api|ct-field/.test(listHtml), 'đầu màn không còn ô chọn');
  assert.ok(!/ct-select-for-api|<ct-field\b/.test(editHtml), 'hộp không còn ô chọn nào — Dịch vụ chọn bằng bảng');
  assert.ok(!/SearchHotels|searchHotels|hotelSearchUrl|hotelChoices/.test(list + edit + service + model));
});

test('Đổi khách sạn (khuôn Floor, lessons #25): onContextChanged quyết bằng contextChangeAction (hàm thuần); «reset» ⇒ tăng lượt, BỎ dòng cũ rồi tải bảng', () => {
  const body = bodyOf(list, 'protected override onContextChanged\\(change: ContextChange\\): void \\{', '  ');
  assert.ok(body.length > 100, 'không trích được thân onContextChanged');
  assert.match(body, /contextChangeAction\(change\.kind, this\.loadedDepartment, this\.roleContext\.currentDepartment\)/);
  const order = ['this.hotelTurn++', 'this.listData = []', 'this.search()'].map((n) => body.indexOf(n));
  assert.ok(order.every((i) => i >= 0), `thiếu bước: ${JSON.stringify(order)}`);
  assert.deepEqual([...order].sort((a, b) => a - b), order, `thứ tự bước: ${JSON.stringify(order)}`);
});

test('Lưới cố định: KHÔNG ô chọn dòng, KHÔNG phân trang / g-table-footer, KHÔNG hàng tìm, KHÔNG Thêm / Xuất / Nhập Excel; nút trang chỉ Lịch sử (lõi); cột đủ theo spec và không sắp', () => {
  assert.ok(!/colSelect\(|bulkActions|find: |findText|findSelect|findBool|exportBtn\(|importBtn\(|addBtn\(|editRow\(|exportExcel|openImportDialog|GImportDialog|importTemplate|importExcel/.test(list), 'màn có thứ không thuộc lưới cố định');
  assert.ok(!/g-table-footer|mat-paginator|g-status-chips/.test(listHtml), 'không phân trang / chip');
  assert.match(list, /get pageActions\(\) \{\s*return \[\s*this\.historyPageAction,/);
  const cols = [...list.matchAll(/\bcol\('(\w+)'/g)].map((m) => m[1]);
  assert.deepEqual(cols, ['meaning', 'bindingCode', 'serviceCode', 'serviceName', 'price', 'taxRateText', 'serviceChargeText', 'consequence']);
  assert.equal((list.match(/sortable: false/g) ?? []).length, cols.length, 'mọi cột tắt sắp (sáu dòng theo thứ tự danh mục)');
  assert.match(list, /colStt\(\),\s*col\('meaning', \{ width: '200px', sticky: true/, '«Ý nghĩa» là cột đầu');
  assert.match(list, /col\('bindingCode', \{ codeLength: 12, hidden: true,/, 'mã kỹ thuật ẩn mặc định');
  assert.match(list, /for \(const a of \['Index', 'Edit', 'Delete'\]\)/);
  assert.ok(!/roleKey\.Export/.test(list));
});

test('Thuế / Phí hiện số theo định dạng Việt Nam «10,5»: cột lưới đọc taxRateText / serviceChargeText, bảng chọn của hộp qua formatPercent / formatVnNumber — KHÔNG nội suy số thô', () => {
  assert.ok(!/col\('taxRate'|col\('serviceCharge'/.test(list), 'cột số thô hiện «10.5» kiểu Anh');
  assert.match(util, /priceText: formatVnNumber\(o\.price\), taxText: formatPercent\(o\.taxRate\), chargeText: formatPercent\(o\.serviceCharge\)/);
  assert.ok(!/row\.(price|taxRate|serviceCharge)\s*\}\}/.test(editHtml), 'mẫu không nội suy số thô');
  for (const lang of ['vi', 'en']) for (const k of ['taxRateText', 'serviceChargeText']) assert.ok(i18n(lang)['hotel-service-binding'][k], 'thiếu nhãn cột ' + k + ' (' + lang + ')');
});

test('Nút dòng: Gán (dòng chưa gán, Edit) · Đổi (đã gán, Edit) · Bỏ gán (đã gán, Delete) — `show` theo isAssigned; KHÔNG Lịch sử ở dòng (không có id)', () => {
  const rows = bodyOf(list, 'get rowActions\\(\\) \\{', '  ');
  assert.match(rows, /rowBtn\('add_link'[\s\S]*?role: this\.roleKey\.Edit[\s\S]*?show: \(el: HotelServiceBindingDTO\) => !el\?\.isAssigned/);
  assert.match(rows, /rowBtn\('swap_horiz'[\s\S]*?role: this\.roleKey\.Edit[\s\S]*?show: \(el: HotelServiceBindingDTO\) => !!el\?\.isAssigned/);
  assert.match(rows, /rowBtn\('link_off'[\s\S]*?this\.unbind\(el\)[\s\S]*?role: this\.roleKey\.Delete[\s\S]*?show: \(el: HotelServiceBindingDTO\) => !!el\?\.isAssigned/);
  assert.ok(!/historyRowAction/.test(rows));
});

test('Bỏ gán: LUÔN hỏi xác nhận nêu HẬU QUẢ của mã TRƯỚC khi gọi DeleteBinding; Huỷ / đóng ⇒ KHÔNG ghi; chỉ dòng đã gán', () => {
  const body = bodyOf(list, 'async unbind\\(el: HotelServiceBindingDTO\\) \\{', '  ');
  assert.ok(body.length > 500, 'không trích được thân unbind');
  const order = ['if (!el?.isAssigned) return;', 'const turn = this.hotelTurn;', 'deleteParamsOf(expectedServiceIdOf(el))', 'ConfirmationDialogComponent', 'code.${code}.consequence', 'if (ok !== true) return;', 'if (turn !== this.hotelTurn)', 'this.service.deleteBinding('].map((n) => body.indexOf(n));
  assert.ok(order.every((i) => i >= 0), `thiếu bước: ${JSON.stringify(order)}`);
  assert.deepEqual([...order].sort((a, b) => a - b), order, `thứ tự bước: ${JSON.stringify(order)}`);
  assert.match(body, /variant: 'warn'/);
  assert.match(body, /this\.service\.deleteBinding\(code, params\)/, 'gửi dịch vụ CHỤP lúc bấm (A-142)');
  assert.match(body, /hotel-service-binding\.hotelChanged/);
});

test('Hộp Gán / Đổi: Dịch vụ chọn bằng BẢNG (SearchEligibleServices theo MÃ) — nút chọn mỗi dòng + bấm dòng; lỗi hiện dưới bảng; lưu bằng MỘT lệnh SaveBinding qua buildSavePayload', () => {
  assert.match(edit, /serviceId: \[null, \[Validators\.required\]\]/, 'Dịch vụ bắt buộc, KHÔNG điền sẵn khi Gán');
  assert.match(edit, /this\.form\.get\('serviceId'\)\?\.setValue\(numOrNull\(this\.data\?\.dto\?\.serviceId\) \?\? null\);/, 'Đổi chọn sẵn dịch vụ đang gán');
  const table = /<g-simple-table\b[\s\S]*?<\/g-simple-table>/.exec(editHtml)?.[0] ?? '';
  assert.ok(table, 'thiếu bảng chọn dịch vụ');
  for (const binding of ['[rows]="choices"', '[rowTone]="toneOf"', '[invalid]="!!serviceError"', '(rowClick)="onServicePicked($event.row.id)"', '(findChange)="onFind($event)"', 'gSimpleCell="pick"']) assert.ok(table.includes(binding), `bảng chọn thiếu ${binding}`);
  assert.match(table, /<g-button\b[^>]*iconOnly[^>]*radio_button_checked[\s\S]*?\[ariaLabel\]=/, 'nút chọn có tên đọc được (bàn phím)');
  assert.match(edit, /this\.service\.searchEligibleServices\(this\.bindingCode\)/);
  assert.match(edit, /key: 'name', label: 'hotel-service-binding\.serviceId', find: findText\(\)/, 'ô lọc theo tên');
  assert.match(edit, /key: 'typeName',[^\n]*find: \{ \.\.\.findSelect\('', \{ isNumber: false \}\), items: \(\) => this\.typeItems \}/, 'ô lọc theo loại, mục lấy từ danh sách đã nạp');
  assert.match(edit, /this\.choices = filterChoiceRows\(this\.allRows, this\.find, matchVi\);/, 'lọc không dấu trên danh sách đã nạp');
  assert.match(editHtml, /choice\.selected' \| translate: \{ name: hiddenSelectedName \}/, 'dịch vụ đang chọn bị lọc khuất vẫn được nói rõ');
  assert.match(edit, /firstValueFrom\(this\.service\.saveBinding\(buildSavePayload\(this\.bindingCode, raw\.serviceId, expectedServiceIdOf\(this\.data\?\.dto\)\)\)\)/, 'gửi dịch vụ ĐANG THẤY (A-142)');
  assert.match(edit, /if \(!isStaleBindingReply\(m\)\) return res;\s*this\.gSnack\.warn\(\{ title: m\.message \?\? '' \}\);\s*this\.close\(\);\s*return null;/, 'ERR-STATE ⇒ báo + đóng hộp (màn nạp lại bảng), không đặt lỗi dưới ô');
  assert.match(edit, /if \(this\.hotelChanged \|\| !sameHotel\(this\.openedDepartment, this\.roleContext\.currentDepartment\)\) return this\.errorResult\(this\.translate\.instant\('hotel-service-binding\.hotelChanged'\)\);/, 'đổi khách sạn khi hộp mở ⇒ KHÔNG gửi (kiểm cả đơn vị hiện tại — lessons #25)');
  assert.match(list, /openWhenReady\(this\.service\.searchEligibleServices\(data\.bindingCode\)/, 'nạp trước rồi mới mở hộp (không nháy)');
  assert.match(list, /super\.openEditDialog\(HotelServiceBindingEditComponent, data, 'dialog-lg', undefined, \{ ready \}\)/);
  assert.match(edit, /takeReady\(this\.data,/);
  assert.match(readRaw('edit', 'hotel-service-binding-edit.component.html'), /<!-- NOFIELD-OK: [^>]*-->\s*@if \(serviceError\) \{\s*<div class="g-note g-note--error"/);
  assert.ok(!editHtml.includes('<mat-error') && !editHtml.includes('g-field__note--warn'), 'không `<mat-error>` / `<p>` lỗi tay');
});

test('Hộp Gán / Đổi — đổi khách sạn khi hộp mở (A-145): onContextChanged quyết bằng dialogShouldLock (hàm thuần, CHỈ khi khách sạn thật sự đổi) ⇒ bật hotelChanged + báo MỘT lần; nút chọn khoá, bấm dòng không tác dụng, hàng lọc không gọi máy chủ; footer [readonly]; g-note', () => {
  const body = bodyOf(edit, 'protected override onContextChanged\\(change: ContextChange\\): void \\{', '  ');
  assert.ok(body.length > 80, 'không trích được thân onContextChanged');
  const order = ['if (!dialogShouldLock(change.kind, this.hotelChanged, this.openedDepartment, this.roleContext.currentDepartment)) return;', 'this.hotelChanged = true;', "this.translate.instant('hotel-service-binding.hotelChanged')", 'this.cdr.markForCheck();'].map((n) => body.indexOf(n));
  assert.ok(order.every((i) => i >= 0), `thiếu bước: ${JSON.stringify(order)}`);
  assert.deepEqual([...order].sort((a, b) => a - b), order, `thứ tự bước: ${JSON.stringify(order)}`);
  assert.match(edit, /import \{[^}]*\bdialogShouldLock\b[^}]*\} from '\.\.\/hotel-service-binding\.util';/);
  assert.match(edit, /private readonly openedDepartment = this\.roleContext\.currentDepartment;/, 'chụp đơn vị LÚC MỞ hộp');
  assert.match(editHtml, /\[rowClickable\]="!hotelChanged"/);
  assert.match(editHtml, /<g-button\b[^>]*\[disabled\]="hotelChanged"/);
  assert.doesNotMatch(bodyOf(edit, 'onFind\\(value: Record<string, unknown>\\): void \\{', '  '), /this\.service\./, 'lọc tại chỗ — không gọi máy chủ với khách sạn cũ (tránh 403 ⇒ /error)');
  assert.match(edit, /if \(!ctrl \|\| this\.hotelChanged\) return;/);
  const footer = /<g-dialog-footer\b[^>]*>/.exec(editHtml)?.[0] ?? '';
  assert.ok(footer.includes('[readonly]="hotelChanged"'), 'chân hộp chỉ còn Đóng khi khách sạn đổi');
  assert.match(editHtml, /@if \(hotelChanged\) \{\s*<div class="g-note g-note--warn">[\s\S]*?'hotel-service-binding\.hotelChanged' \| translate/, 'g-note báo khách sạn đã đổi');
});

test('Hộp Gán / Đổi: không GetById (dòng không có id) — detailApi trả EMPTY; không nút Xóa; bảng đủ Giá · Thuế · Phí · Giá đã gồm thuế phí + câu «khoản đã ghi giữ dịch vụ cũ» khi Đổi và chỗ đổi giá', () => {
  assert.match(edit, /override detailApi\(\): Observable<any> \{\s*return EMPTY;\s*\}/);
  assert.ok(!/\[deleteApi\]|\[roleDelete\]/.test(editHtml), 'Bỏ gán là nút dòng + hộp xác nhận ở màn danh sách');
  // UL22 MIỄN TRỪ có chủ đích (A-143, decisions #9 — dev chốt 2026-12-03): bảng 6 dòng cố định, lệnh Gán / Đổi không có Id ⇒ khung coi là Thêm; nút phụ «Lưu và thêm mới» vô nghĩa và
  // giữ data.dto cũ ⇒ Lưu lần 2 ERR-STATE đóng hộp. Chân hộp: Đóng · «Lưu & đóng». Miễn trừ ghi bằng dấu `<!-- SAVENEW-NA: <lý do> -->` ngay trên footer (fe-layout-lint UL22, 2026-12-05 — trước ở sổ nợ dự án).
  assert.match(editHtml, /<g-dialog-footer\b[^>]*\[saveApi\]="saveApi"[^>]*\[jumpToInvalid\]="true"[^>]*\[hideSaveNew\]="true"/, 'thiếu [hideSaveNew]="true" ⇒ «Lưu và thêm mới» với data.dto cũ');
  assert.match(edit, /beforeFocusInvalid\(\): void \{\s*this\.cdr\.detectChanges\(\);\s*\}/);
  for (const key of ['priceText', 'taxText', 'chargeText']) assert.match(edit, new RegExp(`key: '${key}'`), `bảng chọn thiếu cột ${key}`);
  assert.match(editHtml, /row\.isNET \? 'hotel-service-binding\.choice\.net' : 'hotel-service-binding\.choice\.gross'/, 'thiếu «Giá đã gồm thuế phí»');
  for (const k of ['choice\\.priceNet', 'choice\\.priceGross']) assert.match(edit, new RegExp(`'hotel-service-binding\\.${k}'`), 'tiêu đề cột giá phải nói đã / chưa gồm thuế phí');
  assert.match(editHtml, /@if \(priceMode === 'mixed'\)/, 'lẫn lộn thì ghi ở từng dòng');
  assert.match(editHtml, /@if \(isChange\) \{ <span>\{\{ 'hotel-service-binding\.note\.effectChange' \| translate \}\}/);
  assert.match(editHtml, /hotel-service-binding\.note\.pricingReadonly/);
  assert.match(editHtml, /hotel-service-binding\.note\.onlyCurrent/);
});

test('Service ↔ BE: mọi route FE gọi có thật ở HotelServiceBindingController; quyền: đọc = Index · SaveBinding = Edit (POST) · DeleteBinding = Delete (DELETE /{bindingCode}); FE không gửi HotelId; không RAW_ERROR', (t) => {
  for (const ep of ["'/GetBindings'", '/SearchEligibleServices', "'/SaveBinding'", '/DeleteBinding/']) assert.ok(service.includes(ep), `service thiếu ${ep}`);
  assert.match(service, /this\.http\.post<ApiResponseData<HotelServiceBindingDTO>>\(this\.url \+ '\/SaveBinding', payload\)/);
  assert.match(service, /this\.http\.delete<ApiResponseData<HotelServiceBindingDTO>>\(`\$\{this\.url\}\/DeleteBinding\/\$\{encodeURIComponent\(bindingCode\)\}`, this\.appCommon\.getHeaders\(params\)\)/);
  const del = readBe('Application', 'Command', 'DeleteHotelServiceBindingCommand.cs');
  if (del) assert.match(del, /\[Required[^\]]*\]\s*public int\? ExpectedServiceId \{ get; set; \}/, 'BE: Bỏ gán đòi ExpectedServiceId');
  assert.match(service, /serverAPI \+ '\/api\/main\/HotelServiceBinding'/);
  assert.ok(!/RAW_ERROR|HttpContext/.test(service));
  assert.match(model, /interface SaveHotelServiceBindingPayload \{\s*bindingCode: string;\s*serviceId: number \| null;/);
  const ctrl = readBe('Controllers', 'HotelServiceBindingController.cs');
  if (!ctrl) return t.skip('repo không kèm BE');
  for (const [route, verb, perm] of [['GetBindings', 'HttpGet', 'Index'], ['SearchEligibleServices', 'HttpGet', 'Index'], ['SaveBinding', 'HttpPost', 'Edit'], ['DeleteBinding/{bindingCode}', 'HttpDelete', 'Delete']]) {
    assert.match(ctrl, new RegExp(`\\[AuthorizePermission\\("${perm}"\\)\\]\\s*\\[${verb}\\("${route.replace(/[{}]/g, '\\$&')}"\\)\\]`), `BE: ${route} phải là ${verb} + quyền ${perm}`);
  }
  const cmd = readBe('Application', 'Command', 'SaveHotelServiceBindingCommand.cs');
  if (cmd) for (const p of ['BindingCode', 'ServiceId', 'ExpectedServiceId']) assert.match(cmd, new RegExp(`public [\\w?]+ ${p} \\{ get; set; \\}`), `BE: SaveHotelServiceBindingCommand thiếu ${p}`);
});

test('i18n: vi và en CÙNG bộ khoá lá và CÙNG tham số; một khoá gốc `hotel-service-binding`; đủ ý nghĩa + hậu quả cho CẢ SÁU mã (đúng BINDING_CODES của model)', () => {
  const vi = i18n('vi');
  const en = i18n('en');
  assert.deepEqual(Object.keys(vi), ['hotel-service-binding']);
  assert.deepEqual(Object.keys(en), ['hotel-service-binding']);
  assert.deepEqual(leaves(vi), leaves(en));
  const lv = leafMap(vi);
  const le = leafMap(en);
  for (const key of Object.keys(lv)) {
    assert.ok(typeof lv[key] === 'string' && lv[key].trim().length > 0, `vi.${key} rỗng`);
    assert.ok(typeof le[key] === 'string' && le[key].trim().length > 0, `en.${key} rỗng`);
    assert.deepEqual(params(lv[key]), params(le[key]), `tham số của ${key} lệch giữa vi và en`);
  }
  const codes = [...(/BINDING_CODES = \[([^\]]*)\]/.exec(model)?.[1] ?? '').matchAll(/'(\w+)'/g)].map((m) => m[1]);
  assert.deepEqual(codes, ['ROOM_DAY', 'ROOM_HOUR', 'EAL_IN', 'EAL_OUT', 'CANCEL_FEE', 'COMPENSATION', 'DEPOSIT']);   // DEPOSIT thêm CUỐI 2026-12-03 (R-02-12-20)
  for (const lang of [vi, en]) {
    assert.deepEqual(Object.keys(lang['hotel-service-binding'].code), codes, 'khoá code.* phải đủ bảy mã theo thứ tự');
    for (const c of codes) assert.ok(lang['hotel-service-binding'].code[c].meaning && lang['hotel-service-binding'].code[c].consequence, `thiếu ý nghĩa / hậu quả của ${c}`);
    assert.deepEqual(params(lang['hotel-service-binding'].dialog.titleAssign), ['meaning']);
    assert.deepEqual(params(lang['hotel-service-binding'].confirm.unassign.target), ['meaning', 'service']);
  }
});

test('i18n: MỌI khoá `hotel-service-binding.*` mà mã module dùng (trong dấu nháy) đều có thật ở vi.json và en.json — không khoá mồ côi', () => {
  const vi = i18n('vi')['hotel-service-binding'];
  const en = i18n('en')['hotel-service-binding'];
  const raw = [readRaw('hotel-service-binding.component.ts'), readRaw('hotel-service-binding.component.html'), readRaw('edit', 'hotel-service-binding-edit.component.ts'), readRaw('edit', 'hotel-service-binding-edit.component.html')].join('\n');
  const used = new Set([...raw.matchAll(/['"`]hotel-service-binding\.([A-Za-z0-9_-]+(?:\.[A-Za-z0-9_-]+)*)/g)].map((m) => m[1]));
  assert.ok(used.size >= 25, `quét được quá ít khoá (${used.size}) — regex hỏng?`);
  const get = (lang, path) => path.split('.').reduce((node, key) => (node && typeof node === 'object' ? node[key] : undefined), lang);
  for (const path of used) {
    if (/\$\{/.test(path)) continue;   // khoá ghép theo mã: `code.${code}.meaning` — đã kiểm đủ sáu mã ở test trên
    assert.ok(get(vi, path) !== undefined, `khoá hotel-service-binding.${path} được dùng nhưng KHÔNG có ở vi.json`);
    assert.ok(get(en, path) !== undefined, `khoá hotel-service-binding.${path} được dùng nhưng KHÔNG có ở en.json`);
  }
});

test('Không hiện mã kỹ thuật: không chữ hiển thị nào (vi · en) chứa mã cấu hình ROOM_DAY… (dev 2026-12-13)', () => {
  const codeRe = /\b(ROOM_DAY|ROOM_HOUR|EAL_IN|EAL_OUT|CANCEL_FEE|COMPENSATION|DEPOSIT)\b/;
  for (const lang of ['vi', 'en']) for (const [key, value] of Object.entries(leafMap(i18n(lang)))) assert.ok(!codeRe.test(value), lang + '.' + key + ' còn mã kỹ thuật');
});
