// =============================================================================
// floor-wiring.test.mjs — canh phần KHÔNG chạy được trong node thuần của màn Tầng: (1) NỐI DÂY giữa component / mẫu HTML và hàm thuần (đọc mã nguồn bằng chuỗi — component cần Angular nên không dựng được ở đây);
//   (2) quyết định của dev đã chốt mà một lần sửa vô ý dễ phá: KHÔNG Xuất / Nhập Excel / «Xuất đã chọn» (2026-11-22), khu vực BẤT BIẾN sau khi tạo (lệnh Sửa KHÔNG zoneId, decisions #1), HotelId do máy chủ suy từ vai trò (A-83),
//   ô chọn Khu vực dùng `[errorText]` (ct-field select-api không nối lỗi), nút Xoá đi qua `[beforeDelete]`, bấm Lưu khi form lỗi nhảy tới ô lỗi (`[jumpToInvalid]` + `beforeFocusInvalid`), Thứ tự điền sẵn chỉ theo `dirty`;
//   (3) i18n: mọi khoá `floor.*` mà mã dùng đều có thật ở vi.json, vi / en cùng bộ khoá lá.
//   Vì sao đọc chuỗi: đây là cách rẻ nhất để nối «hàm thuần đúng» với «màn có gọi hàm đó» — thiếu bước nối (vd `blockedBy` trỏ nhầm `activeCountOf` mặc định của lõi đọc `activeCount`, trong khi BE Floor trả `activeRoomCount`)
//   thì ghi chú «sẽ bị chặn» của hộp M6 biến mất mà test hàm thuần vẫn xanh.
//   Giới hạn nói thẳng: kiểm CHUỖI mã nguồn, KHÔNG dựng component / hộp / gọi BE; hình dạng thật trên trình duyệt: CHƯA KIỂM.
//   Đột biến thử trên BẢN SAO (không sửa mã thật): đặt `FLOOR_WIRING_DIR` (thư mục module) và `FLOOR_WIRING_ROUTES` (main.routes.ts) trỏ tới bản sao đã bị phá.
//   Chạy: `npm run check:unit` (thuộc chuỗi `npm run check`) hoặc `node --test scripts/tests/floor-wiring.test.mjs`.
// =============================================================================

import test from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import { APP } from './_ts-loader.mjs';

const DIR = process.env.FLOOR_WIRING_DIR || join(APP, 'features', 'main', 'floor');
const ROUTES_FILE = process.env.FLOOR_WIRING_ROUTES || join(APP, 'features', 'main', 'main.routes.ts');
const readRaw = (...p) => readFileSync(join(DIR, ...p), 'utf8');
// Bỏ chú thích khối, chú thích dòng `//` và `<!-- -->` để chỉ soi MÃ (chú thích được phép nhắc tên hàm / nút đã bỏ).
const code = (text) => text.replace(/<!--[\s\S]*?-->/g, '').replace(/\/\*[\s\S]*?\*\//g, '').replace(/^\s*\/\/.*$/gm, '').replace(/\s\/\/.*$/gm, '');
const read = (...p) => code(readRaw(...p));

const list = read('floor.component.ts');
const listHtml = read('floor.component.html');
const edit = read('edit', 'floor-edit.component.ts');
const editHtml = read('edit', 'floor-edit.component.html');
const service = read('floor.service.ts');
const model = read('floor.model.ts');
const util = read('floor.util.ts');

/** Danh sách khoá lá của một đối tượng i18n lồng nhau (đường dẫn chấm), đã sắp. */
const leaves = (obj, prefix = '') => Object.entries(obj).flatMap(([k, v]) => (v !== null && typeof v === 'object' ? leaves(v, `${prefix}${k}.`) : [`${prefix}${k}`])).sort();
const i18n = (lang) => JSON.parse(readFileSync(join(DIR, 'i18n', `${lang}.json`), 'utf8'));
/** Thân hàm từ `signature` tới dòng đóng `}` thụt lề `indent` đầu tiên. */
const bodyOf = (text, signature, indent) => new RegExp(`${signature}[\\s\\S]*?\\n${indent}\\}`).exec(text)?.[0] ?? '';

test('M6: hàng loạt qua createGuardedBulkConfirm + countReferencesBatch; ghi chú «sẽ bị chặn» do blockedBy: activeRoomCountOf (KHÔNG activeCountOf mặc định của lõi — BE Floor trả activeRoomCount)', () => {
  assert.match(list, /createGuardedBulkConfirm\(\)/);
  assert.match(list, /countApi: \(rows\) => this\.service\.countReferencesBatch\(rows\)/);
  assert.match(list, /i18nPrefix: 'floor\.confirm\.deactivateBulk'/);
  assert.match(list, /blockedBy: activeRoomCountOf,/);
  assert.match(list, /import \{[^}]*\bactiveRoomCountOf\b[^}]*\} from '\.\/floor\.util'/);
  assert.ok(!list.includes('activeCountOf'), 'dùng activeCountOf mặc định ⇒ mất ghi chú «sẽ bị chặn» (đọc activeCount, BE trả activeRoomCount)');
  assert.ok(!/bulkLineParams|lineParams|\{\{note\}\}/.test(list), 'ghi chú chặn do helper lõi nối qua blockedNote, không tự nhúng vào dòng');
  assert.match(list, /proceed: \(track\) => \{[\s\S]{0,200}?this\.runBulk\(label, ids, \(rows\) => this\.sameTurn\(turn, \(\) => track\(this\.service\.batchDeactivate\(rows\)\)\)\)/);
  // review Room 2026-12-02 mục 3 (áp cùng cách cho Tầng): lượt cũ ⇒ BÁO floor.hotelChanged trước khi trả nguồn rỗng — «Thử lại» / đồng ý lô không được đóng hộp im lặng.
  assert.match(list, /private sameTurn<R>\(turn: number, call: \(\) => Observable<R>\): Observable<R> \{\s*if \(turn === this\.hotelTurn\) return call\(\);\s*this\.gSnack\.warn\(\{ title: this\.translate\.instant\('floor\.hotelChanged'\) \}\);\s*return EMPTY;\s*\}/);   // A-140 C7: lượt khách sạn cũ không ghi
});

test('Cột Khu vực: tên phẳng zoneName, ô lọc CHỌN MỘT NẠP SẴN khi mở màn (S7 2026-12-24) gửi tham số zoneId, TẮT nút sắp (BE chỉ sắp theo ZoneId — bấm sắp sẽ rơi im về mặc định); danh sách đầy cỡ trần ⇒ về select-api', () => {
  assert.match(list, /col\('zoneName', \{[^}]*sortable: false[^}]*find: \{ type: 'select', items: \(\) => this\.zoneFilterOptions, param: 'zoneId' \}/);
  assert.match(model, /export const FLOOR_ZONE_FILTER_API = 'api\/main\/Floor\/SearchZones';/);
  assert.match(list, /import \{[^}]*\bfindSelectApi\b[^}]*\} from '@ui\/base\/base-main-module\.component'/);
  // nạp sẵn: GET SearchZones qua bộ nạp lượt-mới-nhất của dự án; mở màn (searchPageApi) và «Tải lại tất cả» đều nạp; đổi khách sạn bỏ danh sách cũ
  assert.match(service, /searchZones\(key = ''\)/);
  assert.match(list, /createUnitOptionsLoader\(\s*\(done\) => this\.service\.searchZones\(''\)/);
  assert.match(bodyOf(list, 'override searchPageApi\\(\\): Observable<any> \\{', '  '), /this\.loadZoneFilter\(\);\s*return super\.searchPageApi\(\);/);
  assert.match(list, /if \(change\.kind === 'catalog' && reloadsUnitOptions\(change\)\) \{ this\.zoneLoader\.reset\(\); this\.loadZoneFilter\(\); return; \}/);
  assert.match(list, /this\.hotelTurn\+\+;[\s\S]*?this\.zoneLoader\.reset\(\);/, 'đổi khách sạn: khu vực của khách sạn cũ không còn là lựa chọn');
  // danh sách đầy cỡ trần (20) có thể bị cắt ⇒ select-api (gõ để tìm), không giấu khu vực
  // review R12-H 2026-12-24: nạp LỖI ⇒ select-api (không để ô chọn sẵn mở ra rỗng); đang nạp giữ kiểu hiện có — hành vi chạy thật ở catalog-config-ux-2026-12-24-review2.test.mjs
  assert.match(list, /const useApi = state === 'loading' \? zoneCol\?\.find\?\.type === 'select-api' : state === 'failed' \|\| lookupMayBeTruncated\(options\.length, FLOOR_ZONE_LOOKUP_CAP\);/);
  assert.match(list, /\? findSelectApi\(FLOOR_ZONE_FILTER_API, \{ param: 'zoneId' \}\)\s*: \{ type: 'select', items: \(\) => this\.zoneFilterOptions, param: 'zoneId' \}/);
});

test('Cột M1 theo screens.yaml (S9 2026-12-24: Mã ghim đứng đầu, Tên không width / wrap, Khu vực + Thứ tự sau Tên): ô chọn dòng ĐẦU TIÊN → STT → Mã → Tên → Khu vực → Thứ tự → Trạng thái → Ngày tạo → Ngày sửa → thao tác; Thứ tự chỉ để sắp (không find, không order: true)', () => {
  const at = (needle) => list.indexOf(needle);
  const order = ['colSelect()', 'colStt()', "col('code'", "col('name'", "col('zoneName'", "col('order'", "col('status'", "col('createdDate'", "col('updatedDate'", 'colAction()'].map(at);
  assert.ok(order.every((i) => i >= 0), `thiếu cột: ${JSON.stringify(order)}`);
  assert.deepEqual([...order].sort((a, b) => a - b), order, 'thứ tự cột sai');
  const orderCol = /col\('order', \{[^}]*\}\)/.exec(list)?.[0] ?? '';
  assert.ok(orderCol && !/find:|order: true/.test(orderCol), 'cột Thứ tự không có ô tìm và KHÔNG order: true (sẽ ghi đè thứ tự hai khoá của BE)');
  assert.match(list, /col\('code', \{[^}]*sticky: true/, 'Mã ghim (S9)');
  assert.ok(!/col\('name', \{[^}]*(width|wrap):/.test(list), 'cột Tên không width / wrap (S9)');
  assert.match(list, /col\('status', \{ cell: cellBoolPillPreset\('inUse', 'success', 'muted'\), find: findBool\(\) \}\)/, 'trạng thái «Sử dụng / Ngừng sử dụng» (D13 2026-12-24: pill của lõi, cùng bộ chữ với Hotel / các danh mục khác)');
  assert.ok(!list.includes("cellStatus('active')"), 'không dùng «Hoạt động / Ngừng» (cellStatus) nữa');
  assert.match(list, /col\('createdDate', \{[^}]*hidden: true/);
  assert.match(list, /col\('updatedDate', \{[^}]*hidden: true/);
  assert.match(list, /\{ \.\.\.this\.historyRowAction, out: true \}/, '«Lịch sử» là nút thẳng, không menu «⋮» một mục (S9)');
  assert.match(list, /initStatusChips\(\{ param: 'status', boolParam: true, multi: false \}/);
  assert.match(list, /protected override get defaultPageSize\(\): number \{ return FLOOR_PAGE_SIZE; \}/);
  assert.match(model, /export const FLOOR_PAGE_SIZE = 50;/);
});

test('dev chốt 2026-11-22: KHÔNG Xuất / Nhập Excel, KHÔNG «Xuất đã chọn», KHÔNG quyền Export — màn / service / hộp không nhắc nút / hàm / quyền / endpoint nào của chúng', () => {
  for (const token of ['exportBtn(', 'importBtn(', 'exportSelectedBulk(', 'exportExcel', 'exportSelected', 'openImportDialog', 'roleKey.Export', "'Export'", 'GImportDialog', 'exportRequest', 'importTemplate', 'importExcel']) {
    for (const [name, text] of [['danh sách', list], ['hộp', edit], ['service', service]]) assert.ok(!text.includes(token), `${name} còn nhắc ${token}`);
  }
  assert.match(list, /for \(const a of \['Index', 'Edit', 'Delete'\]\)/, 'quyền fail-closed chỉ gồm Index · Edit · Delete');
  assert.ok(!/Export|Import/.test(listHtml + editHtml), 'mẫu HTML không có nút Xuất / Nhập');
});

test('Menu hàng loạt: Đặt Sử dụng · Đặt Ngừng sử dụng · Xoá hàng loạt (mục phá huỷ CUỐI); nút trang Thêm mới + Lịch sử; dòng chỉ Sửa + Lịch sử (batch_gate: không deleteRow)', () => {
  const bulk = bodyOf(list, 'get bulkActions\\(\\) \\{', '  ');
  const order = ["floor.bulkActivate'", "floor.bulkDeactivate'", 'deleteBulk('].map((n) => bulk.indexOf(n));
  assert.ok(order.every((i) => i >= 0) && order[0] < order[1] && order[1] < order[2], `thứ tự menu hàng loạt: ${JSON.stringify(order)}`);
  assert.match(list, /addBtn\([\s\S]*this\.historyPageAction/);
  assert.match(list, /editRow\([\s\S]*this\.historyRowAction/);
  assert.ok(!list.includes('deleteRow('), 'batch_gate: bulkActions có delete ⇒ không deleteRow');
});

test('Màn rỗng «Chưa có tầng»: noActiveZone là BA trạng thái (null = chưa biết ⇒ ẩn nút, không nháy); lỗi kiểm ⇒ false (hiện nút); nút chỉ hiện khi === false', () => {
  assert.match(list, /noActiveZone: boolean \| null = null;/);
  assert.match(list, /error: \(\) => \{ this\.noActiveZone = false; \}/, 'lỗi kiểm khu vực ⇒ coi như có khu vực');
  assert.match(list, /\? zoneOptionsOf\([^)]*\)[^)]*\)\.length === 0 : false/, 'phong bì lỗi ⇒ false');
  assert.match(listHtml, /\[actionLabel\]="hasRole\(roleKey\.Edit\) && noActiveZone === false \? 'floor\.emptyAdd' : ''"/);
  assert.match(listHtml, /\[description\]="noActiveZone === true \? 'floor\.emptyNoZone' : 'floor\.emptyHint'"/);
});

test('Mở hộp: Thêm truyền prefillZoneId từ bộ lọc zoneId của lưới qua zoneIdFromFilter; Sửa không truyền', () => {
  assert.match(list, /data \? undefined : \{ prefillZoneId: zoneIdFromFilter\(this\.params\['zoneId'\]\) \}/);
  assert.match(list, /import \{[^}]*\bzoneIdFromFilter\b[^}]*\} from '\.\/floor\.util'/);
});

test('M2: lệnh Sửa KHÔNG zoneId (khu vực bất biến — decisions #1) và KHÔNG hotelId (A-83): thân dựng qua buildSavePayload; chỉ nhánh Thêm có zoneId', () => {
  assert.match(edit, /const payload = buildSavePayload\(this\.form\.getRawValue\(\), isEdit\);/);
  assert.match(edit, /if \(!isEdit\) return firstValueFrom\(this\.service\.create\(payload\)\);/);
  assert.match(edit, /this\.service\.edit\(withEditStamp\(payload, this\.data\?\.dto\)\)/);   // A-140 C2: lệnh Sửa mang mốc khoá lạc quan
  const saveBody = bodyOf(edit, 'private async saveFloor\\(isEdit: boolean\\): Promise<any> \\{', '  ');
  assert.ok(saveBody.length > 200, 'không trích được thân saveFloor');
  assert.ok(!/zoneId|hotelId|HotelId/.test(saveBody), 'saveFloor không được tự ghép zoneId / hotelId vào thân');
  const buildBody = bodyOf(util, 'export function buildSavePayload\\(raw: Record<string, unknown>, isEdit: boolean\\): FloorSavePayload \\{', '');
  assert.ok(buildBody.length > 100, 'không trích được thân buildSavePayload');
  const zoneLines = buildBody.split('\n').filter((line) => /zoneId/.test(line));
  assert.ok(zoneLines.length >= 1 && zoneLines.every((line) => /^\s*if \(!isEdit\) return \{ zoneId:/.test(line)), `zoneId chỉ được có ở nhánh Thêm: ${JSON.stringify(zoneLines)}`);
  for (const [name, text] of [['model', model], ['service', service], ['list', list], ['edit', edit], ['util', util]]) assert.ok(!/hotelId|HotelId|HOTEL_/.test(text), `${name} nhắc hotelId (HotelId do máy chủ suy từ vai trò)`);
});

test('M2: ô chọn Khu vực dùng ct-select-for-api THẲNG với [errorText] + danh sách ban đầu + bắt buộc; hộp Sửa = ô chỉ đọc zoneName (disabled) + ghi chú; không mat-error / g-field__note--warn chiếu tay', () => {
  const select = /<ct-select-for-api\b[^>]*>/.exec(editHtml)?.[0] ?? '';
  assert.ok(select, 'thiếu ct-select-for-api');
  for (const binding of ['[errorText]="zoneError"', '[filteredOptions]="zoneOptions$"', '[required]="true"', '(valueChange)="onZonePicked($event)"', '[dataSource]="zoneApiUrl"']) assert.ok(select.includes(binding), `ô chọn Khu vực thiếu ${binding}`);
  assert.match(editHtml, /@if \(isCreate\) \{[\s\S]*<ct-select-for-api[\s\S]*\} @else \{[\s\S]*controlOptions\.zoneName[\s\S]*\[note\]="'floor\.note\.zoneLocked'"/);
  assert.match(edit, /zoneName: \[\{ value: null, disabled: true \}, \[Validators\.required\]\]/, 'zoneName phải disabled NGAY khi dựng form (§1f)');
  assert.ok(!editHtml.includes('g-field__note--warn'), 'Platform 2.33.0: lỗi theo trường của công tắc / ô chọn tự hiện');
  assert.ok(!/<mat-error/.test(editHtml));
  assert.ok(!/ct-field type="toggle"[^>]*\bnote\b/.test(editHtml));
  assert.match(edit, /readonly zoneApiUrl: string;/);
  assert.match(edit, /this\.zoneApiUrl = this\.service\.activeZoneSearchUrl;/);
  assert.match(service, /get activeZoneSearchUrl\(\): string \{\s*return `\$\{this\.url\}\/SearchActiveZones`;/);
});

test('M2: chân hộp — nút Xoá qua [beforeDelete]="checkDelete" (đếm tham chiếu trước), ĐỦ NÚT theo lõi (UL22: không hideSaveNew; «Lưu và thêm mới» điền lại Khu vực + Thứ tự như lúc mở), Lưu khi form lỗi nhảy tới ô lỗi ([jumpToInvalid] + beforeFocusInvalid ép vẽ lại)', () => {
  assert.match(editHtml, /<g-dialog-footer\b[^>]*\[beforeDelete\]="checkDelete"[^>]*\[confirmMessage\]="deleteConfirmMessage"[^>]*\[jumpToInvalid\]="true"/);
  assert.doesNotMatch(editHtml, /hideSaveNew/);
  // Sau «Lưu và thêm mới» form về ảnh chụp lúc mở (Khu vực / Thứ tự máy điền SAU lúc mở ⇒ trống) ⇒ móc điền lại khu vực theo bộ lọc rồi GetNextOrder mới (qua applyPrefillZone).
  assert.match(bodyOf(edit, 'afterResetForNext\\(\\): void \\{', '  '), /if \(!this\.isCreate\) return;\s*this\.zoneOptions\$\.pipe\(take\(1\)\)\.subscribe\(\(list\) => this\.applyPrefillZone\(list\)\);/);
  assert.match(edit, /beforeFocusInvalid\(\): void \{\s*this\.cdr\.detectChanges\(\);\s*\}/);
  assert.match(edit, /refConfirm\.deleteGate\(\{ countApi: \(\) => this\.service\.countReferences\(id\)\.pipe\(tap\(\(res\) => \{ blockedBy = this\.blockingTablesOf\(res\); \}\)\), blockedKey: 'floor\.deleteBlocked' \}\)/);
  assert.match(edit, /return gate\.ok \|\| !blockedBy \? gate : \{ \.\.\.gate, message: this\.translate\.instant\('floor\.deleteBlockedBy', \{ tables: blockedBy \}\) \};/, 'câu chặn nêu LOẠI bản ghi đang dùng (S10)');
  assert.match(edit, /if \(!id\) return \{ ok: false \};/);
});

test('M2: Thứ tự — điền sẵn CHỈ khi ô chưa dirty (KHÔNG touched: markAllAsTouched của nhảy-lỗi chạm mọi ô); luồng switchMap theo khu vực; hộp Sửa không gọi GetNextOrder; miền qua rangeWithMessage', () => {
  assert.match(edit, /orderTouchedByUser: ctrl\.dirty \}/);
  assert.ok(!/ctrl\.touched|order\.touched/.test(edit), 'không dùng touched để chặn điền sẵn Thứ tự');
  assert.match(edit, /this\.nextOrderRequest\$\.pipe\(\s*switchMap\(\(zoneId\) => this\.service\.getNextOrder\(zoneId\)/);
  assert.match(edit, /if \(this\.isCreate\) this\.initCreateMode\(\);/);
  assert.match(edit, /order: \[null, \[Validators\.required, rangeWithMessage\(FLOOR_ORDER_MIN, FLOOR_ORDER_MAX, 'floor\.orderRange'\), patternWithMessage\(\/\^-\?\\d\+\$\/, 'floor\.integerOnly'\)\]\]/);
  assert.ok(!/Validators\.(min|max)\(/.test(edit), 'Thứ tự dùng MỘT câu «từ … đến …» của spec, không hai câu min / max chung');
  assert.match(edit, /const id = resolvePrefillZone\(this\.data\?\.prefillZoneId, list\);/);
});

test('M4: khi tắt công tắc — chỉ hỏi khi bật → tắt (isDeactivating); blockedBy: activeCountOf + titleParams nêu Tên; BỊ CHẶN (gate.blocked) ⇒ vẫn gọi Edit lấy câu CHILD_ACTIVE; Huỷ ⇒ null; không đếm được ⇒ errorResult (fail-closed)', () => {
  assert.match(edit, /if \(isEdit && isDeactivating\(this\.data\?\.dto\?\.status, payload\.status\)\) \{/);
  assert.match(edit, /i18nPrefix: 'floor\.confirm\.deactivate',/);
  assert.match(edit, /titleParams: \{ name: this\.data\?\.dto\?\.name \?\? payload\.name \},/);
  assert.match(edit, /blockedBy: activeCountOf,/);
  assert.match(edit, /import \{ activeCountOf, readCountResponse \} from '@ui\/dialogs\/count-confirm\/count-confirm';/);
  assert.match(edit, /if \(gate\.outcome === 'failed'\) return this\.errorResult\(gate\.message\);/);
  assert.match(edit, /if \(gate\.outcome === 'cancelled' && !gate\.blocked\) return null;/, 'Huỷ M4 (không có blocked) ⇒ không ghi; có blocked ⇒ đi tiếp tới Edit để máy chủ chặn thật');
  assert.ok(!/maskWhenActive|activeBlockOf|childActiveNote|activeBlock\b/.test(edit + editHtml), 'không còn khối chép tay của Zone / RoomType (lõi đã có blockedBy)');
});

test('Service: baseUrl đúng api.yaml baseRoute, đủ endpoint riêng, KHÔNG Export / Import, KHÔNG tham số HotelId, KHÔNG RAW_ERROR (fe-patterns §B26)', () => {
  assert.match(service, /serverAPI \+ '\/api\/main\/Floor'/);
  for (const ep of ["'/Count'", "'/GetNextOrder'", "'/SearchActiveZones'", '/CountReferences/', '/CountReferencesBatch', "'/BatchActivate'", "'/BatchDeactivate'"]) assert.ok(service.includes(ep), `service thiếu ${ep}`);
  assert.ok(!/RAW_ERROR|HttpContext/.test(service), 'request lưới / hộp không gắn RAW_ERROR (mất toast chung + nút thử lại)');
  assert.match(service, /getHeaders\(\{ zoneId \}\)/, 'GetNextOrder gửi zoneId (theo khu vực)');
});

test('Route: main.routes.ts có khối floor đúng khuôn (path = RouterLink của script sso-070, loadComponent, breadcrumb rỗng)', () => {
  const routes = readFileSync(ROUTES_FILE, 'utf8');
  assert.match(routes, /path: 'floor',[^\n]*\n\s*loadComponent: \(\) => import\('\.\/floor\/floor\.component'\)\.then\(c => c\.FloorComponent\),\n\s*data: \{ breadcrumb: '' \}/);
});

test('i18n: vi và en CÙNG bộ khoá lá, một khoá gốc `floor`; câu miền Thứ tự nhận {{min}} / {{max}} (rangeWithMessage truyền params)', () => {
  const vi = i18n('vi');
  const en = i18n('en');
  assert.deepEqual(Object.keys(vi), ['floor']);
  assert.deepEqual(Object.keys(en), ['floor']);
  assert.deepEqual(leaves(vi), leaves(en));
  for (const lang of [vi, en]) {
    assert.ok(lang.floor.orderRange.includes('{{min}}') && lang.floor.orderRange.includes('{{max}}'), 'floor.orderRange phải nhận {{min}} và {{max}}');
    assert.ok(lang.floor.integerOnly.length > 0);
  }
});

test('i18n: MỌI khoá `floor.*` mà mã module dùng (trong dấu nháy) đều có thật ở vi.json — không khoá mồ côi', () => {
  const vi = i18n('vi').floor;
  const raw = [readRaw('floor.component.ts'), readRaw('floor.component.html'), readRaw('edit', 'floor-edit.component.ts'), readRaw('edit', 'floor-edit.component.html'), readRaw('floor.util.ts')].join('\n');
  const used = new Set([...raw.matchAll(/['"]floor\.([A-Za-z0-9_-]+(?:\.[A-Za-z0-9_-]+)*)/g)].map((m) => m[1]));
  assert.ok(used.size >= 15, `quét được quá ít khoá (${used.size}) — regex hỏng?`);
  for (const path of used) {
    const hit = path.split('.').reduce((node, key) => (node && typeof node === 'object' ? node[key] : undefined), vi);
    assert.ok(hit !== undefined, `khoá floor.${path} được dùng nhưng KHÔNG có ở vi.json`);
  }
});
