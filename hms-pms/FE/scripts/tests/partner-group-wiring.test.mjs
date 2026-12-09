// =============================================================================
// partner-group-wiring.test.mjs — canh phần KHÔNG chạy được trong node thuần của màn Nhóm đối tác: (1) NỐI DÂY giữa component / mẫu HTML và hàm thuần (đọc mã nguồn bằng chuỗi — component cần Angular nên không dựng được ở đây);
//   (2) quyết định của dev đã chốt mà một lần sửa vô ý dễ phá (prep-prompt 2026-11-23, A-93): ô lọc Khách sạn ĐỌC CHÉO CHỈ-ĐỌC khoá Thêm · Sửa · hàng loạt · Nhập (Xuất theo bộ lọc vẫn dùng được); Ngừng sử dụng KHÔNG đếm tham chiếu;
//   Xoá / Xoá hàng loạt ĐẾM tham chiếu trước (createCountConfirm / createGuardedBulkConfirm); payload ghi đi qua `buildWritePayload` (đủ trường — lessons #13); route `partner-group`;
//   (3) i18n: mọi khoá `partner-group.*` mà mã dùng đều có thật ở vi.json, vi / en cùng bộ khoá lá, năm hậu tố của hộp đếm-trước.
//   Vì sao đọc chuỗi: đây là cách rẻ nhất để nối «hàm thuần đúng» với «màn có gọi hàm đó» — thiếu bước nối (vd `readOnly` không còn đi qua `isReadOnlyView`, hoặc nút Thêm mới quên `disabled: readOnly`) thì nút ghi
//   mở khoá ở khách sạn khác mà test hàm thuần vẫn xanh. Giới hạn nói thẳng: kiểm CHUỖI mã nguồn, KHÔNG dựng component / hộp / gọi BE; hình dạng thật trên trình duyệt: CHƯA KIỂM.
//   Đột biến thử trên BẢN SAO (không sửa mã thật): đặt `PARTNER_GROUP_WIRING_DIR` (thư mục module) và `PARTNER_GROUP_WIRING_ROUTES` (main.routes.ts) trỏ tới bản sao đã bị phá.
//   Chạy: `npm run check:unit` (thuộc chuỗi `npm run check`) hoặc `node --test scripts/tests/partner-group-wiring.test.mjs`.
// =============================================================================

import test from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import { APP } from './_ts-loader.mjs';

const DIR = process.env.PARTNER_GROUP_WIRING_DIR || join(APP, 'features', 'main', 'partner-group');
const ROUTES_FILE = process.env.PARTNER_GROUP_WIRING_ROUTES || join(APP, 'features', 'main', 'main.routes.ts');
const readRaw = (...p) => readFileSync(join(DIR, ...p), 'utf8');
// Bỏ chú thích khối, chú thích dòng `//` và `<!-- -->` để chỉ soi MÃ (chú thích được phép nhắc tên hàm / nút đã bỏ).
const code = (text) => text.replace(/<!--[\s\S]*?-->/g, '').replace(/\/\*[\s\S]*?\*\//g, '').replace(/^\s*\/\/.*$/gm, '').replace(/\s\/\/.*$/gm, '');
const read = (...p) => code(readRaw(...p));

const list = read('partner-group.component.ts');
const listHtml = read('partner-group.component.html');
const edit = read('edit', 'partner-group-edit.component.ts');
const editHtml = read('edit', 'partner-group-edit.component.html');
const service = read('partner-group.service.ts');
const model = read('partner-group.model.ts');

/** Danh sách khoá lá của một đối tượng i18n lồng nhau (đường dẫn chấm), đã sắp. */
const leaves = (obj, prefix = '') => Object.entries(obj).flatMap(([k, v]) => (v !== null && typeof v === 'object' ? leaves(v, `${prefix}${k}.`) : [`${prefix}${k}`])).sort();
const i18n = (lang) => JSON.parse(readFileSync(join(DIR, 'i18n', `${lang}.json`), 'utf8'));
/** Thân hàm / getter từ `signature` tới dòng đóng `}` thụt lề `indent` đầu tiên. */
const bodyOf = (text, signature, indent) => new RegExp(`${signature}[\\s\\S]*?\\n${indent}\\}`).exec(text)?.[0] ?? '';

test('Ô lọc Khách sạn: cột `hotelName` có ô lọc CHỌN MỘT qua API SearchHotels, tham số `hotelId`, TẮT sắp (BE không sắp theo tên khách sạn); hằng khớp BE', () => {
  assert.match(list, /col\('hotelName', \{[^}]*sortable: false[^}]*find: findSelectApi\(PARTNER_GROUP_HOTEL_FILTER_API, \{ param: PARTNER_GROUP_HOTEL_PARAM \}\)/);
  assert.match(model, /export const PARTNER_GROUP_HOTEL_FILTER_API = 'api\/main\/PartnerGroup\/SearchHotels';/);
  assert.match(model, /export const PARTNER_GROUP_HOTEL_PARAM = 'hotelId';/);
  assert.match(list, /import \{[^}]*\bfindSelectApi\b[^}]*\} from '@ui\/base\/base-main-module\.component'/);
  assert.match(list, /hotelIdFromFilter\(this\.params\[PARTNER_GROUP_HOTEL_PARAM\]\)/, 'khách sạn đang xem đọc từ params của lưới qua hàm thuần');
});

test('CHẾ ĐỘ CHỈ ĐỌC theo LƯỢT TẢI (A-140 C7, lessons #14): `readOnly` đi qua readOnlyReasonOf(checkingRoleHotel, loadedHotelId, filterHotelId, currentHotelId); lượt tải chốt khách sạn đã hỏi; đổi vai trò ⇒ hỏi lại (khoá trong lúc hỏi) và tải lại lưới khi khách sạn đổi', () => {
  assert.match(list, /get readOnly\(\): boolean \{\s*return this\.readOnlyReason !== null;/);
  assert.match(list, /get readOnlyReason\(\): ReadOnlyReason \| null \{\s*return readOnlyReasonOf\(this\.checkingRoleHotel, this\.loadedHotelId, this\.filterHotelId, this\.currentHotelId\);/);
  assert.match(list, /override searchPageApi\(\): Observable<any> \{\s*this\.requestedHotelId = this\.filterHotelId;/, 'chụp khách sạn đang hỏi ĐÚNG lúc gửi');
  assert.match(list, /override afterLoadData\(\): void \{\s*this\.loadedHotelId = this\.requestedHotelId;/, 'chỉ lượt tải THÀNH CÔNG mới đổi khách sạn của dòng đang hiện');
  assert.match(list, /get viewedHotelId\(\): number \| null \{\s*return this\.loadedHotelId \?\? null;/, 'khách sạn đối chiếu của lệnh ghi = khách sạn của LƯỢT TẢI, không phải ô lọc');
  assert.match(list, /currentHotelIdOf\(payload\)/);
  assert.match(list, /this\.service\.searchHotels\(\)/);
  assert.match(list, /protected override onContextChanged\(\): void \{\s*this\.checkingRoleHotel = true;\s*this\.loadHotels\(true\);/);
  assert.match(list, /const reload = recheck && needsGridReload\(this\.knownRoleHotelId, hotelId\);/);
  assert.match(list, /error: \(\) => \{ this\.hotelOptions = null; this\.applyRoleHotel\(null, recheck\); \}/, 'lỗi SearchHotels ⇒ chưa biết khách sạn của vai trò ⇒ fail-closed');
  assert.ok(!/isReadOnlyView\(this\.viewedHotelId/.test(list), 'không còn suy readOnly từ ô lọc');
});

test('Chế độ chỉ đọc KHOÁ mọi nút ghi: Thêm mới + Nhập Excel `disabled`, nút Sửa ẩn, MỌI mục hàng loạt `disabled`, hộp Sửa / hàng loạt có chốt `readOnly`; Xuất Excel theo bộ lọc KHÔNG bị khoá', () => {
  const pageActions = bodyOf(list, 'get pageActions\\(\\) \\{', '  ');
  assert.match(pageActions, /\{ \.\.\.addBtn\(\(\) => this\.openEditDialogLocal\(null\), this\.roleKey\.Edit\), disabled: readOnly, tooltip: why \}/);
  assert.match(pageActions, /\{ \.\.\.importBtn\(\(\) => this\.openImportDialog\(\), this\.roleKey\.Edit\), disabled: readOnly, tooltip: why \}/);
  assert.match(pageActions, /\n      exportBtn\(\(\) => this\.exportExcel\(\), this\.roleKey\.Export\),/, 'Xuất Excel theo bộ lọc dùng được khi chỉ đọc (đọc chéo qua cùng SearchPaged)');
  assert.ok(!/exportBtn[^\n]*disabled/.test(pageActions));

  const rowActions = bodyOf(list, 'get rowActions\\(\\) \\{', '  ');
  assert.match(rowActions, /show: \(\) => !this\.readOnly/);

  const bulk = bodyOf(list, 'get bulkActions\\(\\) \\{', '  ');
  for (const item of ['exportSelectedBulk(', "bulkBtn('toggle_on'", "bulkBtn('toggle_off'", 'deleteBulk(']) {
    const at = bulk.indexOf(item);
    assert.ok(at >= 0, `thiếu mục ${item}`);
    assert.match(bulk.slice(at, bulk.indexOf('\n', at)), /disabled \}/, `mục ${item} phải mang disabled`);
  }

  assert.match(bodyOf(list, 'openEditDialogLocal\\(data: PartnerGroupDTO \\| null\\) \\{', '  '), /if \(this\.readOnly\) return;/);
  assert.match(bodyOf(list, 'bulkActivate\\(\\) \\{', '  '), /this\.readOnly/);
  assert.match(bodyOf(list, 'bulkDeactivate\\(\\) \\{', '  '), /this\.readOnly/);
  assert.match(bodyOf(list, 'async bulkDeleteChecked\\(\\) \\{', '  '), /this\.readOnly/);
});

test('Dải chỉ đọc «Đang xem khách sạn <tên> (chỉ đọc)» hiện khi DÒNG ĐANG HIỆN thuộc khách sạn khác (viewingOtherHotel); nút «Thêm nhóm đối tác» của màn rỗng không hiện khi chỉ đọc', () => {
  assert.match(listHtml, /@if \(viewingOtherHotel\) \{[\s\S]*?partner-group\.readOnlyBanner' \| translate: \{ name: viewedHotelName \}/);
  assert.match(list, /get viewingOtherHotel\(\): boolean \{\s*return isOtherHotelOnScreen\(this\.loadedHotelId, this\.currentHotelId\);/);
  assert.match(listHtml, /\[actionLabel\]="hasRole\(roleKey\.Edit\) && !readOnly \? 'partner-group\.emptyAdd' : ''"/);
  assert.match(list, /get viewedHotelName\(\): string/);
  assert.match(list, /this\.translate\.instant\(readOnlyHintKey\(this\.readOnlyReason\)\)/, 'tooltip nói ĐÚNG lý do khoá');
});

test('Ngừng sử dụng KHÔNG đếm tham chiếu (R-03-01-12): bulkDeactivate chỉ xác nhận thường qua bulkAction; hộp Sửa lưu thẳng, không countReferences ở saveApi; service không có hàm đếm cho ngừng sử dụng', () => {
  const deactivate = bodyOf(list, 'bulkDeactivate\\(\\) \\{', '  ');
  assert.match(deactivate, /this\.bulkAction\(/);
  assert.match(deactivate, /this\.service\.batchDeactivate\(rows\)/);
  assert.ok(!/countReferences|createGuardedBulkConfirm|deactivateBulk/.test(deactivate), 'Ngừng sử dụng hàng loạt không được đếm / cảnh báo');
  const saveApi = bodyOf(edit, 'override saveApi = ', '  ');
  assert.ok(saveApi.length > 0);
  assert.ok(!/countReferences|refConfirm|inDialog/.test(saveApi), 'Lưu (kể cả tắt công tắc Trạng thái) không đếm / không hộp cảnh báo');
  assert.ok(!/activeCount|CHILD_ACTIVE|childActive/.test(edit + editHtml + list), 'không còn nhánh CHILD_ACTIVE của Zone / Floor');
});

test('Xoá ĐẾM tham chiếu trước: hộp Sửa dùng refConfirm.deleteGate + [beforeDelete]; xoá hàng loạt qua createGuardedBulkConfirm + countReferencesBatch + tiền tố i18n deleteBulk, rồi mới hộp «Tôi hiểu…» của lõi (bulkDelete)', () => {
  assert.match(edit, /createCountConfirm\(\)/);
  assert.match(edit, /this\.refConfirm\.deleteGate\(\{ countApi: \(\) => this\.service\.countReferences\(id\), blockedKey: 'partner-group\.deleteBlocked' \}\)/);
  assert.match(editHtml, /\[beforeDelete\]="checkDelete"/);
  assert.match(list, /createGuardedBulkConfirm\(\)/);
  assert.match(list, /countApi: \(rows\) => this\.service\.countReferencesBatch\(rows\)/);
  assert.match(list, /i18nPrefix: 'partner-group\.confirm\.deleteBulk'/);
  assert.match(list, /proceed: \(\) => this\.bulkDelete\(\)/);
  assert.match(list, /\{ \.\.\.deleteBulk\(\(\) => this\.bulkDeleteChecked\(\), this\.roleKey\.Delete\)/, 'mục «Xóa hàng loạt» phải đi qua bản ĐẾM TRƯỚC, không gọi bulkDelete trực tiếp');
  assert.ok(!/deleteBulk\(\(\) => this\.bulkDelete\(\)/.test(list));
  assert.match(service, /countReferencesBatch\(ids: number\[\]\)/);
  assert.match(service, /\$\{this\.url\}\/CountReferencesBatch/);
});

test('Payload ghi ĐỦ trường (lessons #13): hộp Sửa dựng lệnh qua buildWritePayload(form.getRawValue(), viewedHotelId, isEdit) — không gửi form thô; Sửa kèm mốc khoá lạc quan (A-140 C2), nạp lại khi ERR-STATE', () => {
  assert.match(edit, /import \{ buildWritePayload, type PartnerGroupWritePayload \} from '\.\.\/partner-group\.util';/);
  assert.match(edit, /buildWritePayload\(this\.form\.getRawValue\(\), this\.data\?\.writeHotelId \?\? null, isEdit\)/);
  assert.match(edit, /return isEdit \? this\.submitEdit\(payload\) : firstValueFrom\(this\.service\.create\(payload\)\);/);
  assert.match(edit, /this\.service\.edit\(withEditStamp\(payload, this\.data\?\.dto\)\)/, 'mốc đọc từ data.dto LÚC GỬI (sau «Lưu» giữ hộp footer đã thay bản mới)');
  assert.match(edit, /if \(isStaleReply\(this\.responseAdapter\.mutation\(res\)\)\) this\.initFormWithDto\(/, 'ERR-STATE ⇒ nạp lại bản mới nhất');
  assert.ok(!/service\.(edit|create)\((value|this\.form)/.test(edit), 'không gửi giá trị form thô');
  assert.match(edit, /isOta: \[false\]/);
  assert.match(edit, /status: \[true\]/);
  assert.match(list, /super\.openEditDialog\(PartnerGroupEditComponent, data, 'dialog-md', undefined, \{ writeHotelId: writeHotelIdOf\(this\.viewedHotelId, this\.currentHotelId\) \}\)/, 'màn truyền khách sạn đối chiếu (đang xem, hoặc của vai trò đã biết — khác null, A-145) cho hộp');
  assert.ok(!/viewedHotelId: this\.viewedHotelId \}/.test(list), 'không còn gửi null khi đang xem khách sạn của vai trò (máy chủ bỏ đối chiếu — review A-145)');
});

test('Đổi khách sạn khi hộp Thêm / Sửa đang mở (A-145, lessons #25): chỉ phản ứng khi đơn vị ĐỔI THẬT (sameHotel), chặn Lưu / Xoá, kiểm lại SAU mỗi await', () => {
  assert.match(edit, /import \{ isStaleReply, sameHotel, withEditStamp \} from '\.\.\/\.\.\/\.\.\/shared\/catalog-edit-stamp\.util';/);
  assert.match(edit, /private readonly openedDepartment = this\.roleContext\.currentDepartment;/, 'chụp đơn vị LÚC MỞ hộp');
  assert.match(edit, /protected override onContextChanged\(change: ContextChange\): void \{\s*if \(change\.kind === 'account' && !sameHotel\(this\.openedDepartment, this\.roleContext\.currentDepartment\)\) this\.hotelChanged = true;/, 'làm mới tài khoản CÙNG khách sạn không được khoá hộp');
  assert.match(edit, /override saveApi = \(isEdit: boolean\): any => \{\s*if \(this\.hotelChanged\) return this\.hotelChangedResult\(\);/, 'Lưu chặn TRƯỚC mọi lời gọi');
  assert.match(edit, /override deleteApi = \(done: \(res: any\) => void\): void => \{\s*if \(this\.hotelChanged\) \{ this\.gSnack\.warn\(/, 'Xoá (sau hộp xác nhận) chặn khi khách sạn đã đổi');
  assert.match(edit, /const res = await firstValueFrom\(this\.service\.edit\([^\n]*\n\s*if \(this\.hotelChanged\) return res;\s*\n\s*if \(isStaleReply/, 'sau await Edit: khách sạn đổi ⇒ không nạp lại bản ghi (GetById sẽ đọc khách sạn mới)');
  assert.match(edit, /if \(this\.hotelChanged\) return \{ ok: false, message: this\.hotelChangedResult\(\)\.message \};\s*const gate = await this\.refConfirm\.deleteGate\([^\n]*\n\s*if \(this\.hotelChanged\) return \{ ok: false, message: this\.hotelChangedResult\(\)\.message \};\s*return gate;/, 'kiểm TRƯỚC và SAU lượt đếm tham chiếu');
  assert.match(edit, /this\.translate\.instant\('partner-group\.hotelChanged'\)/);
});

test('Cột + chip theo screens.yaml: ô chọn dòng ĐẦU TIÊN → STT → Khách sạn → Mã → Tên → Nhóm OTA → Trạng thái → Ngày tạo → Ngày sửa → thao tác; chip Trạng thái bool; cỡ trang 50; KHÔNG cột Loại', () => {
  const at = (needle) => list.indexOf(needle);
  const order = ['colSelect()', 'colStt()', "col('hotelName'", "col('code'", "col('name'", "col('isOta'", "col('status'", "col('createdDate'", "col('updatedDate'", 'colAction()'].map(at);
  assert.ok(order.every((i) => i >= 0), `thiếu cột: ${JSON.stringify(order)}`);
  assert.deepEqual([...order].sort((a, b) => a - b), order, 'thứ tự cột sai');
  assert.match(list, /col\('isOta', \{[^}]*cell: cellBool\(\)[^}]*find: findBool\(\)/);
  assert.match(list, /col\('status', \{[^}]*cellStatus\('active'\)[^}]*findBool\(\)/);
  assert.match(list, /initStatusChips\(\{ param: 'status', boolParam: true, multi: false \}/);
  assert.match(list, /protected override get defaultPageSize\(\): number \{ return PARTNER_GROUP_PAGE_SIZE; \}/);
  assert.match(model, /export const PARTNER_GROUP_PAGE_SIZE = 50;/);
  assert.ok(!/col\('type'|zoneTypes|cellCategory/.test(list));
});

test('Route `partner-group` có trong main.routes.ts và trỏ đúng component (= RouterLink của adm.RoleController PartnerGroup, script sso-076)', () => {
  const routes = readFileSync(ROUTES_FILE, 'utf8');
  assert.match(routes, /path: 'partner-group',/);
  assert.match(routes, /import\('\.\/partner-group\/partner-group\.component'\)\.then\(c => c\.PartnerGroupComponent\)/);
  assert.match(list, /override moduleName = 'PartnerGroup';/);
  assert.match(list, /override modulePrefix = 'partner-group';/);
});

test('i18n: mọi khoá `partner-group.*` mà mã dùng đều có ở vi.json; vi / en cùng bộ khoá lá; hộp đếm-trước có đủ năm hậu tố; tiêu đề cột có khoá', () => {
  const vi = leaves(i18n('vi'));
  const en = leaves(i18n('en'));
  assert.deepEqual(vi, en, 'vi / en lệch bộ khoá lá');
  const have = new Set(vi.map((k) => k.replace(/^partner-group\./, '')));
  const sources = [list, listHtml, edit, editHtml, service, model].join('\n');
  const used = new Set([...sources.matchAll(/['"`]partner-group\.([A-Za-z0-9._-]+?)['"`]/g)].map((m) => m[1]));
  const missing = [...used].filter((k) => !have.has(k) && ![...have].some((h) => h.startsWith(k + '.')));
  assert.deepEqual(missing, [], `khoá i18n còn thiếu ở vi.json: ${missing.join(', ')}`);
  for (const suffix of ['title', 'summary', 'line', 'ok', 'cancel']) assert.ok(have.has(`confirm.deleteBulk.${suffix}`), `thiếu confirm.deleteBulk.${suffix}`);
  for (const c of ['hotelName', 'code', 'name', 'isOta', 'status', 'createdDate', 'updatedDate']) assert.ok(have.has(c), `thiếu tiêu đề cột ${c}`);
  for (const k of ['readOnlyBanner', 'readOnlyHint', 'note.isOta', 'deleteBlocked', 'bulkDeactivateConfirm', 'helpBody']) assert.ok(have.has(k), `thiếu khoá ${k}`);
});

test('Lượt tải lưới bị máy chủ từ chối mà vẫn HTTP 200 (đọc chéo quá trần MaxCrossHotelRows…) ⇒ toast câu của máy chủ, không để lưới rỗng im lặng (review A-140)', () => {
  assert.match(list, /override searchPageApi\(\): Observable<any> \{\s*this\.requestedHotelId = this\.filterHotelId;\s*return super\.searchPageApi\(\)\.pipe\(tap\(\(res\) => \{\s*const message = listFailureMessage\(this\.responseAdapter\.mutation\(res\)\);\s*if \(message\) this\.gSnack\.warn\(\{ title: message \}\);/);
});
