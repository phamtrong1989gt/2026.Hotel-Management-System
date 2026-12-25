// =============================================================================
// room-wiring.test.mjs — canh phần KHÔNG chạy được trong node thuần của màn Phòng: (1) NỐI DÂY giữa component / mẫu HTML và hàm thuần (đọc mã nguồn bằng chuỗi — component cần Angular nên không dựng được ở đây);
//   (2) quyết định của dev đã chốt mà một lần sửa vô ý dễ phá: KHÔNG xoá hàng loạt / bật lại hàng loạt (decisions #6; «Khoá phòng» của decisions #3 đã GỠ HOÃN ở #12 RoomBlock — phần thêm đó do room-block-wiring.test.mjs canh), CÓ Xuất + Nhập Excel chuẩn (decisions #5), hàng loạt «nhập MỘT giá trị» chỉ ĐÓNG hộp rồi `runBulk` ghi (decisions #14),
//   hộp B24 Ngừng sử dụng đi qua `createGuardedBulkConfirm` + xem trước cổng TRƯỚC (lessons #5), lệnh Sửa luôn qua `buildEditPayload` với `confirmWarnings` (lessons #13) và chỉ ghi SAU khi M5 cho phép, khu vực ĐỔI ⇒ xoá Tầng (decisions #11 / #18),
//   ô Mã khoá FAIL-CLOSED theo phản hồi GetById, ba ô chọn dùng `[errorText]`, hai khối con dùng quyền của controller CON và KHOÁ khi Thêm, KHÔNG route riêng cho RoomConnection / RoomAdvancedNote (decisions #1 / #20), khoá `<cột>_find` (lessons #1);
//   (3) i18n: mọi khoá `room.*` mà mã dùng đều có thật ở vi.json.
//   Vì sao đọc chuỗi: đây là cách rẻ nhất để nối «hàm thuần đúng» với «màn có gọi hàm đó» — thiếu bước nối (vd bỏ `summaryParams: { gate }` hay gọi `service.edit` trước khi hỏi «Vẫn lưu») thì test hàm thuần vẫn xanh.
//   Giới hạn nói thẳng: kiểm CHUỖI mã nguồn, KHÔNG dựng component / hộp / gọi BE; hình dạng thật trên trình duyệt: CHƯA KIỂM.
//   Đột biến thử trên BẢN SAO (không sửa mã thật): đặt `ROOM_WIRING_DIR` (thư mục module) và `ROOM_WIRING_ROUTES` (main.routes.ts) trỏ tới bản sao đã bị phá.
//   Chạy: `npm run check:unit` (thuộc chuỗi `npm run check`) hoặc `node --test scripts/tests/room-wiring.test.mjs`.
// =============================================================================

import test from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync, readdirSync, statSync } from 'node:fs';
import { join } from 'node:path';
import { APP } from './_ts-loader.mjs';

const DIR = process.env.ROOM_WIRING_DIR || join(APP, 'features', 'main', 'room');
const ROUTES_FILE = process.env.ROOM_WIRING_ROUTES || join(APP, 'features', 'main', 'main.routes.ts');
const readRaw = (...p) => readFileSync(join(DIR, ...p), 'utf8');
// Bỏ chú thích khối, chú thích dòng `//` và `<!-- -->` để chỉ soi MÃ (chú thích được phép nhắc tên hàm / nút đã bỏ).
const code = (text) => text.replace(/<!--[\s\S]*?-->/g, '').replace(/\/\*[\s\S]*?\*\//g, '').replace(/^\s*\/\/.*$/gm, '').replace(/\s\/\/.*$/gm, '');
const read = (...p) => code(readRaw(...p));

const list = read('room.component.ts');
const listHtml = read('room.component.html');
const edit = read('edit', 'room-edit.component.ts');
const editHtml = read('edit', 'room-edit.component.html');
const range = read('range', 'room-range.component.ts');
const rangeHtml = read('range', 'room-range.component.html');
const bulk = read('bulk', 'room-bulk.component.ts');
const bulkHtml = read('bulk', 'room-bulk.component.html');
const service = read('room.service.ts');
const model = read('room.model.ts');
const util = read('room.util.ts');
const connService = read('blocks', 'room-connection.service.ts');
const noteService = read('blocks', 'room-advanced-note.service.ts');
const connBlock = read('blocks', 'room-connection-block.component.ts');
const noteBlock = read('blocks', 'room-note-block.component.ts');
const connBlockHtml = read('blocks', 'room-connection-block.component.html');
const noteBlockHtml = read('blocks', 'room-note-block.component.html');
const connPick = read('blocks', 'room-connection-pick.component.ts');
const notePick = read('blocks', 'room-note-pick.component.ts');
const routes = readFileSync(ROUTES_FILE, 'utf8');

/** Danh sách khoá lá của một đối tượng i18n lồng nhau (đường dẫn chấm), đã sắp. */
const leaves = (obj, prefix = '') => Object.entries(obj).flatMap(([k, v]) => (v !== null && typeof v === 'object' ? leaves(v, `${prefix}${k}.`) : [`${prefix}${k}`])).sort();
const i18n = (lang) => JSON.parse(readFileSync(join(DIR, 'i18n', `${lang}.json`), 'utf8'));
/** Thân hàm từ `signature` tới dòng đóng `}` thụt lề `indent` đầu tiên. */
const bodyOf = (text, signature, indent) => new RegExp(`${signature}[\\s\\S]*?\\n${indent}\\}`).exec(text)?.[0] ?? '';
/** Mọi tệp .ts / .html dưới thư mục module (đường dẫn tương đối). */
const walk = (dir = DIR) => readdirSync(dir).flatMap((f) => (statSync(join(dir, f)).isDirectory() ? walk(join(dir, f)) : [join(dir, f)]));
const allCode = walk().filter((f) => /\.(ts|html)$/.test(f)).map((f) => ({ f, text: code(readFileSync(f, 'utf8')) }));

test('B24 Ngừng sử dụng hàng loạt: createGuardedBulkConfirm + countReferencesBatch + summaryParams.gate; xem trước cổng (CheckGate kind Deactivate) CHẠY TRƯỚC hộp; ghi qua track(batchDeactivate); KHÔNG lọc dòng / blockedBy giả', () => {
  assert.match(list, /createGuardedBulkConfirm\(\)/);
  assert.match(list, /countApi: \(rows\) => this\.service\.countReferencesBatch\(rows\)/);
  assert.match(list, /i18nPrefix: 'room\.confirm\.deactivateBulk'/);
  assert.match(list, /summaryParams: \{ gate: gateText \}/);
  assert.match(list, /proceed: \(track\) => \{\s*if \(turn !== this\.hotelTurn\) return;[\s\S]{0,200}?this\.runBulk\(label, ids, \(rows\) => this\.sameTurn\(turn, \(\) => track\(this\.service\.batchDeactivate\(rows\)\)\)\)/);
  assert.match(list, /this\.service\.checkGate\(ids, ROOM_GATE_KIND\.Deactivate\)/);
  const body = bodyOf(list, 'async bulkDeactivate\\(\\)', '  ');
  assert.ok(body.indexOf('previewGate(') > 0 && body.indexOf('previewGate(') < body.indexOf('this.deactivate.run('), 'cổng phải được xem trước TRƯỚC khi hỏi B24');
  assert.match(body, /if \(gate === null \|\| turn !== this\.hotelTurn\) return;/, 'không đọc được cổng ⇒ KHÔNG ghi (fail-closed); đã đổi khách sạn ⇒ bỏ');
  assert.ok(!/blockedBy/.test(list), 'Room không có activeCount ⇒ không blockedBy');
});

test('decisions #6: KHÔNG xoá hàng loạt, KHÔNG bật lại hàng loạt — màn / service / hộp không nhắc nút / hàm / endpoint nào của chúng («Khoá phòng» đã thêm ở #12, xem room-block-wiring.test.mjs)', () => {
  for (const [name, text] of [['room.component.ts', list], ['room.service.ts', service], ['room-edit.component.ts', edit], ['room-bulk.component.ts', bulk], ['room.component.html', listHtml]]) {
    assert.ok(!/deleteBulk|bulkDelete|batchDelete|BatchDelete|bulkActivate|batchActivate|BatchActivate/i.test(text), `${name} nhắc xoá / bật lại hàng loạt`);
  }
  assert.ok(!/deleteRow\(/.test(list), 'không nút xoá ở dòng — Xoá MỘT phòng nằm ở footer hộp Sửa');
  assert.match(list, /get rowActions\(\) \{\s*return \[\s*editRow\([^)]*\)[^\]]*\{ \.\.\.this\.historyRowAction, out: true \},\s*\];/, '«Lịch sử» là nút thẳng, không menu «⋮» (S9 2026-12-24)');
});

test('Menu «Hành động (N)»: Xuất đã chọn · Đổi loại phòng · Gán ghi chú · Ngừng sử dụng (phá huỷ đặt CUỐI), quyền Edit / Export theo hành động', () => {
  const body = bodyOf(list, 'get bulkActions\\(\\)', '  ');
  const at = (needle) => body.indexOf(needle);
  const order = ['exportSelectedBulk(', 'this.bulkChangeType()', 'this.bulkAssignNote()', 'this.bulkDeactivate()'].map(at);
  assert.ok(order.every((i) => i >= 0), `thiếu mục: ${JSON.stringify(order)}`);
  assert.deepEqual([...order].sort((a, b) => a - b), order, 'thứ tự mục sai (Ngừng sử dụng phải CUỐI)');
  assert.match(body, /exportSelectedBulk\(\(\) => this\.exportSelected\(\), this\.roleKey\.Export\)/);
  assert.equal((body.match(/\{ role: this\.roleKey\.Edit \}/g) ?? []).length, 3);
});

test('decisions #5: Xuất Excel + Nhập Excel CHUẨN — exportBtn(exportExcel, Export) · importBtn(openImportDialog maxRows 1000, Edit); service KHÔNG tự viết exportRequest / importExcel (dùng của lớp nền)', () => {
  assert.match(list, /exportBtn\(\(\) => this\.exportExcel\(\), this\.roleKey\.Export\)/);
  assert.match(list, /importBtn\(\(\) => this\.openImportDialog\(\{ maxRows: 1000 \}\), this\.roleKey\.Edit\)/);
  assert.ok(!/exportRequest|importExcel|importTemplate|runExport/.test(service + edit + list), 'dùng exportRequest / importTemplate / importExcel CỦA lớp nền, không viết lại');
});

test('Cột M1 theo screens.yaml: ô chọn dòng ĐẦU TIÊN → STT → Mã → Khu vực → Tầng → Loại phòng → Thứ tự → Buồng phòng → Trạng thái → Ngày tạo → Ngày sửa → thao tác; Thứ tự chỉ để sắp (không find, không order: true)', () => {
  const at = (needle) => list.indexOf(needle);
  const order = ['colSelect()', 'colStt()', "col('code'", "col('zoneName'", "col('floorName'", "col('roomTypeName'", "col('order'", "col('housekeepingStatus'", "col('status'", "col('createdDate'", "col('updatedDate'", 'colAction()'].map(at);
  assert.ok(order.every((i) => i >= 0), `thiếu cột: ${JSON.stringify(order)}`);
  assert.deepEqual([...order].sort((a, b) => a - b), order, 'thứ tự cột sai');
  const orderCol = /col\('order', \{[^}]*\}\)/.exec(list)?.[0] ?? '';
  assert.ok(orderCol && !/find:|order: true/.test(orderCol), 'cột Thứ tự không có ô tìm và KHÔNG order: true (sẽ ghi đè thứ tự hai khoá của BE)');
  assert.match(list, /col\('status', \{ cell: cellBoolPillPreset\('inUse', 'success', 'muted'\), find: findBool\(\) \}\)/, 'trạng thái «Sử dụng / Ngừng sử dụng» (D13 2026-12-24: pill của lõi, cùng bộ chữ với Hotel / các danh mục khác)');
  assert.ok(!list.includes("cellStatus('active')"));
  assert.match(list, /col\('createdDate', \{[^}]*hidden: true/);
  assert.match(list, /col\('updatedDate', \{[^}]*hidden: true/);
  const visible = [...list.matchAll(/^    col\('(\w+)', \{([^\n]*)\}\),?/gm)].filter((m) => !/hidden: true/.test(m[2])).map((m) => m[1]);
  assert.ok(visible.length <= 8, `Room hiện mặc định tối đa 8 cột dữ liệu (D13), đang ${visible.length}: ${visible.join(', ')}`);
  assert.match(list, /col\('housekeepingStatus', \{[^}]*sortable: false[^}]*cellCategory\('housekeepingStatuses'/);
  assert.match(list, /initStatusChips\(\{ param: 'status', boolParam: true, multi: false \}/);
  assert.match(list, /protected override get defaultPageSize\(\): number \{ return ROOM_PAGE_SIZE; \}/);
  assert.match(model, /export const ROOM_PAGE_SIZE = 50;/);
});

test('Ba ô lọc Khu vực / Tầng / Loại phòng: chọn MỘT NẠP SẴN khi mở màn (S7 2026-12-24), đúng tham số zoneId / floorId / roomTypeId, TẮT nút sắp (BE chỉ sắp theo ZoneId… — bấm sắp sẽ rơi im về mặc định); Tầng không cần chọn Khu vực trước', () => {
  assert.match(list, /col\('zoneName', \{[^}]*sortable: false[^}]*find: this\.zoneFindSelect\(\)/);
  assert.match(list, /col\('floorName', \{[^}]*sortable: false[^}]*find: this\.floorFindSelect\(\)/);
  assert.match(list, /col\('roomTypeName', \{[^}]*sortable: false[^}]*find: this\.roomTypeFindSelect\(\)/);
  assert.match(list, /private zoneFindSelect\(\): FindDef \{ return \{ type: 'select', items: \(\) => this\.zoneFilterOptions, param: 'zoneId' \}; \}/);
  assert.match(list, /private floorFindSelect\(\): FindDef \{ return \{ type: 'select', items: \(\) => this\.floorFilterOptions, param: 'floorId' \}; \}/);
  assert.match(list, /private roomTypeFindSelect\(\): FindDef \{ return \{ type: 'select', items: \(\) => this\.roomTypeFilterOptions, param: 'roomTypeId' \}; \}/);
  // nạp sẵn khi mở màn: khu vực + loại phòng song song, rồi tầng của TỪNG khu vực (SearchFloors thiếu ZoneId trả rỗng); lỗi / danh sách đầy cỡ trần ⇒ về select-api như cũ
  assert.match(bodyOf(list, 'override searchPageApi\\(\\): Observable<any> \\{', '  '), /this\.loadFilterLookups\(\);\s*return super\.searchPageApi\(\);/);
  assert.match(list, /forkJoin\(\{ zones: this\.service\.searchFilterZones\(\), roomTypes: this\.service\.searchFilterRoomTypes\(\) \}\)/);
  assert.match(list, /this\.service\.searchFilterFloors\(/);
  assert.match(service, /searchFilterZones\(\)[\s\S]*?SearchZones\?\$\{ROOM_ALL_STATES_PARAM\}/);
  assert.match(bodyOf(list, 'private syncFloorFilter\\(\\): void \\{', '  '), /if \(!this\.floorFilterIsApi\) return;/, 'chỉ dựng lại ô lọc Tầng theo Khu vực khi đã về select-api');
  assert.match(list, /set\('zoneName', this\.zoneFilterIsApi, zoneApi, \(\) => findSelectApi\(ROOM_ZONE_FILTER_API, \{ param: 'zoneId' \}\)/);
  assert.match(model, /ROOM_ALL_STATES_PARAM = 'activeOnly=false'/);   // ô lọc chọn được cả mục đã Ngừng sử dụng (review Room 2026-12-02)
  assert.match(model, /ROOM_ZONE_FILTER_API = `api\/main\/Room\/SearchZones\?\$\{ROOM_ALL_STATES_PARAM\}`/);
  assert.match(model, /ROOM_FLOOR_FILTER_API = 'api\/main\/Room\/SearchFloors'/);
  assert.match(model, /ROOM_TYPE_FILTER_API = `api\/main\/Room\/SearchRoomTypes\?\$\{ROOM_ALL_STATES_PARAM\}`/);
});

test('Ô lọc Tầng dựng lại theo khu vực đang lọc: search() và setDefaultFind() đều gọi syncFloorFilter; hàm đó dùng floorFilterApi + bỏ floorId cũ + updateTableColumns', () => {
  assert.match(bodyOf(list, 'override search\\(\\)', '  '), /this\.syncFloorFilter\(\);\s*super\.search\(\);/, 'dựng lại ô lọc TRƯỚC khi tải');
  assert.match(bodyOf(list, 'override setDefaultFind\\(\\)', '  '), /super\.setDefaultFind\(\);\s*this\.syncFloorFilter\(\);/);
  const body = bodyOf(list, 'private syncFloorFilter\\(\\)', '  ');
  assert.match(body, /zoneIdFromFilter\(this\.params\['zoneId'\]\)/);
  assert.match(body, /delete this\.params\['floorId'\]/);
  assert.match(body, /findSelectApi\(floorFilterApi\(zone\), \{ param: 'floorId' \}\)/);
  assert.match(body, /this\.updateTableColumns\(\)/);
  assert.match(util, /\?zoneId=\$\{zoneId\}/);
});

test('lessons #1: mẫu HTML của lưới KHÔNG tự dựng ô lọc theo `col.key ===` (khoá lọc của lõi là `<cột>_find`); nếu có `#findTpl` thì chỉ so khoá có hậu tố', () => {
  for (const { f, text } of allCode.filter((x) => x.f.endsWith('.html'))) {
    for (const m of text.matchAll(/col\.key\s*===\s*'([^']+)'/g)) assert.match(m[1], /_find$/, `${f}: so khoá trần '${m[1]}'`);
  }
  assert.ok(!/#findTpl/.test(listHtml));
  assert.match(listHtml, /<g-table-template \[host\]="this"[^>]*\(rowDblClick\)="openEditDialogLocal\(\$event\)"/);
});

test('Nút trang: Thêm phòng · Tạo theo dải · Xuất · Nhập · Lịch sử; Thêm / Tạo theo dải ẨN khi chưa có khu vực Hotel (noActiveZone === true); kiểm khu vực bằng SearchZones khi lưới rỗng + chưa lọc', () => {
  const body = bodyOf(list, 'get pageActions\\(\\)', '  ');
  assert.match(body, /addBtn\(\(\) => this\.openEditDialogLocal\(null\), this\.roleKey\.Edit\)[^\n]*show: this\.noActiveZone !== true/);
  assert.match(body, /pageBtn\('view_list', this\.translate\.instant\('room\.range\.open'\), \(\) => this\.openRangeDialog\(\), \{ role: this\.roleKey\.Edit, out: true, show: this\.noActiveZone !== true \}\)/);
  assert.match(body, /this\.historyPageAction,\s*\.\.\.this\.basePageActions,\s*this\.baseHelpAction/);
  assert.match(list, /this\.service\.searchZones\(''\)/);
  assert.match(list, /if \(this\.listData\.length > 0 \|\| this\.hasActiveFilter \|\| !this\.hasRole\(this\.roleKey\.Index\)\) return;/);
  assert.match(listHtml, /noActiveZone === false \? 'room\.emptyAdd' : ''/);
});

test('Mở hộp: Thêm = dialog-lg (kèm prefillRoomTypeId từ bộ lọc), Sửa = dialog-xl (còn hai khối con); Tạo theo dải = dialog-xl; hàng loạt = dialog-lg qua openEditDialogAny', () => {
  assert.match(list, /super\.openEditDialog\(RoomEditComponent, data, data \? 'dialog-xl' : 'dialog-lg', undefined, data \? undefined : \{ prefillRoomTypeId: zoneIdFromFilter\(this\.params\['roomTypeId'\]\) \}\)/);
  assert.match(list, /super\.openEditDialog\(RoomRangeComponent, null, 'dialog-xl'\)/);
  assert.equal((list.match(/this\.openEditDialogAny\(RoomBulkComponent, null, 'dialog-lg'/g) ?? []).length, 2);
});

test('decisions #14 hàng loạt «nhập MỘT giá trị»: màn gọi runBulk với batchChangeRoomType / batchAssignNote SAU khi hộp đóng kèm giá trị; HỘP không gọi API ghi nào', () => {
  assert.match(bodyOf(list, '\\n  bulkChangeType\\(\\) \\{', '  '), /if \(res\?\.roomTypeId && turn === this\.hotelTurn\) this\.runBulk\(label, ids, \(rows\) => this\.sameTurn\(turn, \(\) => this\.service\.batchChangeRoomType\(rows, res\.roomTypeId!\)\)\)/);
  assert.match(bodyOf(list, '\\n  bulkAssignNote\\(\\) \\{', '  '), /if \(res\?\.advancedNoteId && turn === this\.hotelTurn\) this\.runBulk\(label, ids, \(rows\) => this\.sameTurn\(turn, \(\) => this\.service\.batchAssignNote\(rows, res\.advancedNoteId!\)\)\)/);
  assert.ok(!/batch(ChangeRoomType|AssignNote|Deactivate)|createRange|\.create\(|\.edit\(/.test(bulk), 'hộp M4a / M4b không được ghi gì — chỉ đóng kèm giá trị');
  assert.match(bulk, /this\.service\.checkGate\(this\.data\.roomIds, ROOM_GATE_KIND\.ChangeRoomType\)/);
  // S5b (2026-12-24): nút KHÔNG xám theo lỗi nhập; chỉ khoá CÓ CHỦ Ý (lockReasonKey) khi cổng chưa đọc được / đang kiểm / mọi phòng Chặn / khách sạn đổi — kèm tooltip lý do
  const lock = bodyOf(bulk, 'get lockReasonKey\\(\\)', '  ');
  assert.match(lock, /if \(this\.hotelChanged\) return 'room\.hotelChanged';/);
  assert.match(lock, /if \(this\.gateState === 'failed'\) return 'room\.bulk\.lockFailed';[\s\S]*if \(this\.gateState !== 'ready'\) return 'room\.bulk\.lockLoading';/);
  assert.match(lock, /this\.summary\.valid \+ this\.summary\.warning > 0 \? null : 'room\.bulk\.lockAllBlocked'/);
  assert.match(bodyOf(bulk, 'get canConfirm\\(\\)', '  '), /return this\.lockReasonKey === null && this\.form\.valid;/);
  assert.match(bulk, /this\.close\(this\.isChangeType \? \{ roomTypeId:/);
  assert.match(bulkHtml, /\(click\)="confirm\(\)"/);
  assert.ok(!/<g-dialog-footer/.test(bulkHtml), 'hộp không «Lưu» — footer lưu sẽ toast sai nghĩa');
});

test('lessons #13 / R-02-05-11: Sửa LUÔN dựng thân bằng buildEditPayload(raw, confirmWarnings); Thêm bằng buildCreatePayload; confirmWarnings chỉ = true SAU khi người dùng bấm «Vẫn lưu»; Chặn / Huỷ ⇒ KHÔNG gọi service.edit', () => {
  assert.match(edit, /const raw = this\.form\.getRawValue\(\);\s*this\.keptForNext = \{[^}]*\};\s*return firstValueFrom\(this\.service\.create\(buildCreatePayload\(raw\)\)\);/);
  const body = bodyOf(edit, 'private async saveEdit\\(\\)', '  ');
  assert.match(body, /let confirmWarnings = false;/);
  assert.match(body, /firstValueFrom\(this\.service\.edit\(withEditStamp\(buildEditPayload\(raw, confirmWarnings\), this\.data\?\.dto\)\)\)/, 'lệnh Sửa LUÔN mang expectedUpdatedDate (khoá lạc quan)');
  const iBlock = body.indexOf("mode === 'block'");
  const iAsk = body.indexOf('askStillSave(');
  const iTrue = body.indexOf('confirmWarnings = true');
  const iEdit = body.indexOf('this.service.edit(');
  assert.ok(iBlock > 0 && iBlock < iEdit, 'Chặn phải được xử lý TRƯỚC khi ghi');
  assert.match(body, /if \(mode === 'block'\) \{ await this\.showBlocked\(preview\.gate\); return null; \}/);
  assert.match(body, /if \(!\(await this\.askStillSave\(preview\.gate, preview\.refs\)\)\) return null;/);
  assert.ok(iAsk > 0 && iTrue > iAsk && iTrue < iEdit, 'confirmWarnings = true CHỈ sau khi hỏi «Vẫn lưu»');
  assert.match(body, /if \('failed' in preview\) return this\.errorResult\(preview\.failed\);/, 'không đọc được cổng / không đếm được ⇒ KHÔNG ghi (fail-closed)');
  assert.match(body, /gateKindsOf\(this\.data\?\.dto, raw\)/);
  assert.match(body, /saveConfirmMode\(preview\.gate, deactivating, preview\.refTotal\)/);
  const preview = bodyOf(edit, 'private async previewChange\\(', '  ');
  assert.match(preview, /this\.service\.checkGate\(\[this\.recordId\], kind\)/);
  assert.match(preview, /if \(deactivating\) \{[\s\S]*this\.service\.countReferences\(this\.recordId\)/, 'đếm tham chiếu CHỈ khi tắt Trạng thái (R-02-05-15)');
  assert.match(preview, /mergeGateItems\(lists\)/);
  assert.match(util, /confirmWarnings: confirmWarnings === true,/);
  assert.match(model, /export class RoomCommand[\s\S]*confirmWarnings\?: boolean;/);
});

test('M5 «Vẫn lưu» / Chặn: hộp Chặn CHỈ có nút Đóng (hideCancel); hộp «Vẫn lưu» dùng countConfirmDialogConfig và nhãn i18n room.confirm.save.*', () => {
  assert.match(bodyOf(edit, 'private async showBlocked\\(', '  '), /hideCancel: true/);
  const ask = bodyOf(edit, 'private async askStillSave\\(', '  ');
  assert.match(ask, /\.\.\.countConfirmDialogConfig\(\)/);
  assert.match(ask, /'room\.confirm\.save\.ok'/);
  assert.match(ask, /'room\.confirm\.save\.cancel'/);
  assert.match(ask, /\) === true;|=== true;/, 'chỉ true khi bấm «Vẫn lưu»');
});

test('decisions #11 / #18: ba ô chọn dùng ct-select-for-api + [errorText]; Tầng dùng floorApiUrl (kèm ?zoneId=); đổi Khu vực ⇒ floorAfterZoneChange xoá Tầng + nạp lại danh sách; KHÔNG dependsOn', () => {
  for (const name of ['zoneError', 'floorError', 'roomTypeError']) assert.ok(editHtml.includes(`[errorText]="${name}"`), `thiếu [errorText]="${name}"`);
  assert.equal((editHtml.match(/<ct-select-for-api/g) ?? []).length, 3);
  assert.match(editHtml, /\[dataSource\]="floorApiUrl"/);
  assert.ok(!/dependsOn|type="select-api"/.test(editHtml + rangeHtml), 'ct-field select-api không nối errorText; dependsOn chỉ cho select / multi-select');
  const zone = bodyOf(edit, 'onZonePicked\\(value: unknown, shown\\?: unknown\\): void', '  ');
  assert.match(zone, /floorAfterZoneChange\(zone\.value, next, floor\.value\)/);
  assert.match(zone, /this\.zoneId\$\.next\(next\)/);
  assert.match(service, /floorSearchUrl\(zoneId: number \| null\): string \{\s*return zoneId \? `\$\{this\.url\}\/SearchFloors\?zoneId=\$\{zoneId\}`/);
  assert.match(bodyOf(range, 'onZonePicked\\(value: unknown\\): void', '  '), /floorAfterZoneChange\(zone\.value, next, floor\.value\)/);
});

test('R-02-05-8 Thứ tự điền sẵn: hộp THÊM gọi GetNextOrder theo TẦNG (switchMap) + canApplyNextOrder (dirty); hộp SỬA KHÔNG gọi', () => {
  assert.match(edit, /switchMap\(\(floorId\) => this\.service\.getNextOrder\(floorId\)/);
  assert.match(edit, /canApplyNextOrder\(\{ requestedFloorId: floorId, currentFloorId: this\.form\.get\('floorId'\)\?\.value, orderTouchedByUser: ctrl\.dirty \}\)/);
  assert.match(edit, /if \(this\.isCreate && id !== null\) this\.nextOrderRequest\$\.next\(id\);/);
  assert.match(edit, /if \(this\.isCreate\) this\.initCreateMode\(\);/);
});

test('R-02-05-13 ô Mã (dev 2026-12-09): Sửa KHOÁ ngay khi mở (trước initFormWithDto), KHÔNG còn nhánh mở khoá theo referenceCount, KHÔNG ghi chú đếm; biểu tượng khoá; lệnh Sửa lấy Mã từ getRawValue', () => {
  const init = bodyOf(edit, 'ngOnInit\\(\\)', '  ');
  assert.ok(init.indexOf("this.form.get('code')?.disable({ emitEvent: false })") >= 0 && init.indexOf("this.form.get('code')?.disable") < init.indexOf('this.initFormWithDto('), 'khoá TRƯỚC khi dựng controlOptions');
  const after = bodyOf(edit, 'private afterLoaded\\(\\): void', '  ');
  assert.doesNotMatch(after, /code\?\.enable|codeEditableAfterLoad|referenceCount/, 'KHÔNG mở khoá ô Mã sau khi nạp');
  assert.doesNotMatch(edit, /codeEditableAfterLoad|codeNote|room\.codeLocked|referenceCount: number/, 'đã bỏ luật «mở khoá khi đếm = 0» và ghi chú đếm');
  assert.doesNotMatch(model, /referenceCount/, 'GetById không còn đếm tham chiếu (dev 2026-12-09) ⇒ RoomDTO / model FE không còn trường referenceCount; số tham chiếu chỉ lấy qua CountReferences / CountReferencesBatch');
  assert.match(editHtml, /\[prefixIcon\]="isCreate \? 'tag' : 'lock'"/);
  assert.doesNotMatch(editHtml, /\[note\]="codeNote"/);
  assert.match(edit, /const raw = this\.form\.getRawValue\(\);[\s\S]{0,1500}buildEditPayload\(raw, confirmWarnings\)/, 'ô Mã bị disable không nằm trong form.value ⇒ lệnh Sửa phải dựng từ getRawValue()');
});

test('M2a Xoá: footer chuẩn + [beforeDelete]="checkDelete" (deleteGate đếm CountReferences) + confirmMessage; Thêm mới ⇒ chặn (chưa có Id); lưu xong đóng hộp, nhảy tới ô lỗi', () => {
  assert.match(editHtml, /<g-dialog-footer [^>]*\[beforeDelete\]="checkDelete"[^>]*\[confirmMessage\]="deleteConfirmMessage"[^>]*\[saveApi\]="saveApi" \[jumpToInvalid\]="true"/);
  // UL22 (lõi 2026-11-30): đủ nút — KHÔNG ẩn nút phụ. «Lưu và thêm mới» (dev 2026-12-09, đợt «dễ nhập») ⇒ chọn lại Khu vực · Tầng · Loại phòng vừa dùng THEO ID (KHÔNG lọc qua danh sách ban đầu — máy chủ chỉ trả 20 mục mỗi danh sách,
  // mục chọn bằng tìm kiếm nằm ngoài; review độc lập 2026-12-09), nhãn qua `[selectedLabel]`; Tầng chỉ giữ khi Khu vực được giữ; không có Loại phòng để giữ ⇒ điền theo bộ lọc của lưới như lúc mở; giữ được Tầng ⇒ tính lại Thứ tự (GetNextOrder).
  // HÀNH VI (không chỉ chuỗi): room-add-next.test.mjs.
  assert.doesNotMatch(editHtml, /hideSaveNew/);
  const resetNext = bodyOf(edit, 'afterResetForNext\\(\\): void \\{', '  ');
  assert.match(resetNext, /if \(!this\.isCreate\) return;\s*const \{ zoneId, floorId, roomTypeId \} = this\.keptForNext;/);
  assert.match(resetNext, /const zoneKept = zoneId;/);
  assert.match(resetNext, /const floorKept = zoneKept !== null \? floorId : null;/);
  assert.match(resetNext, /const typeKept = roomTypeId;/);
  assert.doesNotMatch(resetNext, /zones\.some|floors\.some|forkJoin|floorOptions\$|zoneOptions\$/,'không còn lọc qua danh sách ban đầu (tối đa 20 mục) — mục chọn bằng tìm kiếm không được rơi');
  assert.match(resetNext, /if \(typeKept === null && prefill !== null\) \{\s*this\.roomTypeOptions\$\.pipe\(take\(1\)/, 'không có Loại phòng để giữ ⇒ bộ lọc của lưới');
  for (const f of ['zoneId', 'floorId', 'roomTypeId']) assert.match(resetNext, new RegExp(`this\\.setQuietly\\('${f}', \\w+\\)`), `${f} chọn lại không đánh dấu dirty`);
  assert.match(resetNext, /this\.zoneId\$\.next\(zoneKept\);\s*if \(floorKept !== null\) this\.nextOrderRequest\$\.next\(floorKept\);/);
  assert.doesNotMatch(resetNext, /'order'/, 'Thứ tự KHÔNG chép lại — máy tính số kế tiếp của tầng');
  // Nhãn của mục chọn bằng tìm kiếm: ba ô khai `#…Sel` và truyền `displayItems` cho hàm chọn; `[selectedLabel]` vẫn là MỘT cơ chế dự phòng (không dựng cơ chế thứ hai).
  for (const [ref, handler] of [['zoneSel', 'onZonePicked'], ['floorSel', 'onFloorPicked'], ['roomTypeSel', 'onRoomTypePicked']]) {
    assert.ok(editHtml.includes(`#${ref} `) && editHtml.includes(`(valueChange)="${handler}($event, ${ref}.displayItems)"`), `${handler} nhận danh sách đang hiện của ô`);
  }
  assert.doesNotMatch(edit, /import \{ loadAll \}/, 'import `loadAll` thừa (chỉ room-edit-open.util.ts dùng)');
  assert.match(bodyOf(edit, 'private setQuietly\\(', '  '), /setValue\(value, \{ emitEvent: false \}\)/);
  assert.match(editHtml, /\[roleDelete\]="data\.roleKey\.Delete" \[roleEdit\]="data\.roleKey\.Edit"/);
  assert.match(edit, /this\.refConfirm\.deleteGate\(\{ countApi: \(\) => this\.service\.countReferences\(id\), blockedKey: 'room\.deleteBlocked' \}\)/);
  assert.match(edit, /if \(!id\) return \{ ok: false \};/);
  assert.match(edit, /beforeFocusInvalid\(\): void \{\s*this\.cdr\.detectChanges\(\);/);
  assert.match(editHtml, /<g-dialog-header [^>]*\[actions\]="dialogHeaderActions"[^>]*\[roleCheck\]="hasRole\.bind\(this\)"/);
});

test('decisions #1 / #20 hai khối con: chỉ vẽ trong hộp Sửa (Thêm ⇒ một dòng gợi ý), KHOÁ khi đã đổi khách sạn (hotelChanged), quyền theo controller CON (không roleKey của Room), service riêng, KHÔNG route / menu riêng', () => {
  // review Room 2026-12-02 mục 2: đổi khách sạn khi hộp Sửa mở ⇒ khối con cũng khoá (không Thêm / Gỡ cho phòng của khách sạn cũ).
  assert.match(editHtml, /<app-room-connection-block [^>]*\[roomId\]="recordId \|\| null"[^>]*\[disabled\]="hotelChanged"[^>]*\[canView\]="hasRole\(connectionKeys\.Index\)" \[canAdd\]="hasRole\(connectionKeys\.Edit\)" \[canRemove\]="hasRole\(connectionKeys\.Delete\)"/);
  assert.match(editHtml, /<app-room-note-block [^>]*\[roomId\]="recordId \|\| null"[^>]*\[disabled\]="hotelChanged"[^>]*\[canView\]="hasRole\(noteKeys\.Index\)" \[canAdd\]="hasRole\(noteKeys\.Edit\)" \[canRemove\]="hasRole\(noteKeys\.Delete\)"/);
  // Dev 2026-12-09 (đợt «dễ nhập»): hộp THÊM không vẽ hai khối bị khoá mà chỉ MỘT dòng gợi ý; hai khối chỉ vẽ khi Sửa (`@else`).
  assert.match(editHtml, /@if \(isCreate\) \{\s*<div class="g-note(?: g-mt-2)?">[\s\S]*?room\.hint\.childAfterSave[\s\S]*?\} @else \{\s*<app-room-connection-block[\s\S]*?<app-room-note-block[\s\S]*?\}\s*<\/mat-dialog-content>/);
  for (const lang of ['vi', 'en']) assert.equal(typeof i18n(lang).room.hint.childAfterSave, 'string', 'room.hint.childAfterSave thiếu ở ' + lang + '.json');
  assert.match(edit, /^\s*hotelChanged = false;$/m, 'tên thuộc tính mẫu HTML dùng phải có thật trên component');
  // review Room 2026-12-02 (câu khoá): đã đổi khách sạn ⇒ khối con KHÔNG được nói «Lưu phòng trước…» — cha truyền lý do khoá [hotelChanged], khối hiện câu theo blockLockKey (Thêm ⇒ saveFirst).
  assert.match(editHtml, /<app-room-connection-block [^>]*\[disabled\]="hotelChanged" \[hotelChanged\]="hotelChanged"/);
  assert.match(editHtml, /<app-room-note-block [^>]*\[disabled\]="hotelChanged" \[hotelChanged\]="hotelChanged"/);
  for (const [name, ts, html] of [['connection', connBlock, connBlockHtml], ['note', noteBlock, noteBlockHtml]]) {
    assert.match(ts, /readonly hotelChanged = input\(false, \{ transform: booleanAttribute \}\);/, name + ': input hotelChanged');
    assert.match(ts, /protected readonly lockKey = computed\(\(\) => blockLockKey\(this\.hotelChanged\(\)\)\);/, name + ': lockKey theo blockLockKey');
    assert.match(html, /@if \(disabled\(\)\) \{\s*<p class="g-text--xs g-text--muted">\{\{ lockKey\(\) \| translate \}\}<\/p>/, name + ': câu khoá đọc lockKey()');
    assert.ok(!html.includes('room.blocks.saveFirst'), name + ': không còn cứng câu saveFirst trong mẫu');
    assert.match(html, /<div class="g-cluster g-cluster--between">/, name + ': giữ hàng tiêu đề .g-cluster--between');
  }
  for (const lang of ['vi', 'en']) assert.equal(typeof i18n(lang).room.blocks.hotelChanged, 'string', 'room.blocks.hotelChanged thiếu ở ' + lang + '.json');
  assert.match(edit, /childRoleKeys\(src, 'RoomConnection'\)[\s\S]*childRoleKeys\(src, 'RoomAdvancedNote'\)/);
  assert.ok(!/\bRoomService\b/.test(connBlock + noteBlock + connPick + notePick), 'khối con gọi service của controller CON');
  assert.match(connBlock, /providers: \[RoomConnectionService\]/);
  assert.match(noteBlock, /providers: \[RoomAdvancedNoteService\]/);
  assert.match(connService, /\/api\/main\/RoomConnection/);
  assert.match(noteService, /\/api\/main\/RoomAdvancedNote/);
  assert.match(connService, /removePair\(roomId: number, otherRoomId: number\)[\s\S]*http\.delete[\s\S]*`\$\{this\.url\}\/Delete\/\$\{roomId\}\/\$\{otherRoomId\}`/);
  assert.match(noteService, /removeNote\(roomId: number, advancedNoteId: number\)[\s\S]*http\.delete[\s\S]*`\$\{this\.url\}\/Delete\/\$\{roomId\}\/\$\{advancedNoteId\}`/);
  for (const block of [connBlock, noteBlock]) {
    assert.match(block, /const active = blockActive\(this\.state\(\)\);\s*untracked\(\(\) => \(active \? this\.reload\(\) : this\.clear\(\)\)\);/, 'khối khoá / thiếu quyền ⇒ không gọi mạng');
    assert.match(block, /return \{ canView: this\.canView\(\), disabled: this\.disabled\(\), roomId: this\.roomId\(\) \};/, 'state() đọc signal HIỆN HÀNH');
    assert.match(bodyOf(block, 'private clear\\(\\): void', '  '), /this\.loadSub\?\.unsubscribe\(\);/, 'khoá ⇒ huỷ lần tải đang bay (A-145)');
    assert.match(bodyOf(block, '  reload\\(\\): void', '  '), /if \(id === null \|\| !blockActive\(this\.state\(\)\)\) return;/, 'reload() không gọi mạng khi khối đã khoá (A-145)');
    assert.match(block, /afterClosed\(\)\.subscribe\(\(res\) => \{ if \(res && blockActive\(this\.state\(\)\)\) this\.reload\(\); \}\)/, 'hộp chọn đóng khi khối đã khoá ⇒ không tải lại (A-145)');
  }
  for (const html of [connBlockHtml, noteBlockHtml]) {
    assert.match(html, /@if \(canView\(\)\)/);
    assert.match(html, /\[disabled\]="disabled\(\) \|\| busy\(\)"/, 'nút Thêm khoá thật khi đang Thêm phòng');
    assert.match(html, /@if \(canRemove\(\)\)/);
    assert.match(html, /<g-simple-table /);
    // review Room 2026-12-02 mục 6: khối con ở NGOÀI form.body-modal ⇒ lõi không cấp nhịp; khoảng trên = lớp lõi g-mt-6 (--g-space-6, cùng nhịp nhóm ↔ nhóm trong dialog), không px / style riêng.
    assert.match(html, /<section class="g-fg g-mt-6">/, 'khối con phải cách khối trên bằng g-mt-6');
    assert.ok(!/style=|\d+px/.test(html), 'không style inline / px cứng');
  }
  assert.ok(!/path: '(room-connection|room-advanced-note|roomconnection|roomadvancednote)'/i.test(routes), 'hai khối con KHÔNG có route riêng');
  assert.equal((routes.match(/path: 'room',/g) ?? []).length, 1);
  assert.match(routes, /path: 'room',[\s\S]*?loadComponent: \(\) => import\('\.\/room\/room\.component'\)\.then\(c => c\.RoomComponent\),\s*data: \{ breadcrumb: '' \}/);
});

test('Hộp con: xác nhận gỡ (M7 / M10) bằng ConfirmationDialogComponent trước khi gọi API; Thêm / Gắn dùng quyền Edit của controller con (data.roleKey = khoá con); lỗi trường hiện dưới ô qua [errorText]', () => {
  for (const [block, remove] of [[connBlock, 'removePair'], [noteBlock, 'removeNote']]) {
    const body = bodyOf(block, 'async remove\\(row', '  ');
    assert.ok(body.indexOf('ConfirmationDialogComponent') > 0 && body.indexOf('ConfirmationDialogComponent') < body.indexOf(`this.service.${remove}(`), 'hỏi xác nhận TRƯỚC khi gỡ');
    // A-145: lượt Gỡ đi qua helper chung removeFromBlock (kiểm lại khối sau xác nhận, chỉ tải lại khi khối còn mở) — hành vi canh ở room-note-options.test.mjs.
    assert.match(body, /if \(this\.busy\(\) \|\| !blockActive\(this\.state\(\)\)\) return;\s*await removeFromBlock\(\{/);
    assert.match(body, /\{ defaultValue: false \}\)\) === true,\s*state: \(\) => this\.state\(\),/);
    assert.match(body, /locked: \(\) => this\.snack\.warn\(\{ title: this\.translate\.instant\(this\.lockKey\(\)\) \}\)/);
  }
  assert.match(connBlock, /data: \{ roomId: id, roomCode: this\.roomCode\(\), roleKey: keys,/);
  assert.match(noteBlock, /data: \{ roomId: id, roomCode: this\.roomCode\(\), roleKey: keys,/);
  assert.match(connPick, /this\.service\.create\(buildConnectionPayload\(this\.data\.roomId, this\.form\.get\('connectedRoomId'\)\?\.value\)\)/);
  assert.match(notePick, /this\.service\.create\(buildNotePayload\(this\.data\.roomId, this\.form\.get\('advancedNoteId'\)\?\.value\)\)/);
  for (const pick of [connPick, notePick]) assert.match(pick, /\[Validators\.required\]/);
  assert.match(readRaw('blocks', 'room-connection-pick.component.html'), /\[roleEdit\]="data\.roleKey\.Edit"[\s\S]*\[errorText\]="fieldError"|\[errorText\]="fieldError"[\s\S]*\[roleEdit\]="data\.roleKey\.Edit"/);
});

test('M3 Tạo theo dải: Xem trước (PreviewRange, không ghi) rồi Tạo (CreateRange) — «Xem trước» khoá theo form + isRangePayloadValid, «Tạo» CHỈ khi máy chủ cho (canCreate === true, còn dòng Hợp lệ); phân trang 100; KHÔNG mat-stepper', () => {
  assert.match(bodyOf(range, 'get canPreview\\(\\): boolean', '  '), /this\.form\.valid && isRangePayloadValid\(this\.payload\(\)\) && !this\.busy/);
  assert.match(bodyOf(range, 'get canCreate\\(\\): boolean', '  '), /this\.step === 'preview' && this\.result\?\.canCreate === true && \(this\.counts\[ROOM_RANGE_RESULT\.Valid\] \?\? 0\) > 0 && !this\.busy/);
  assert.match(bodyOf(range, 'async preview\\(\\): Promise<void>', '  '), /this\.service\.previewRange\(this\.payload\(\)\)/);
  assert.match(bodyOf(range, 'async create\\(\\): Promise<void>', '  '), /if \(!this\.canCreate\) return;[\s\S]*this\.service\.createRange\(this\.payload\(\)\)/);
  assert.ok(!/createRange/.test(bodyOf(range, 'async preview\\(\\): Promise<void>', '  ')), 'Xem trước KHÔNG được ghi');
  assert.match(range, /readonly pageSize = ROOM_RANGE_PAGE_SIZE;/);
  assert.match(model, /ROOM_RANGE_PAGE_SIZE = 100;/);
  // dev 2026-12-09 (chuẩn lõi «Validate chuẩn form»): «Xem trước» KHÔNG khoá theo lỗi — bấm khi form lỗi ⇒ markAllAsTouched + `focusFirstInvalid` của lõi (nhảy tới ô lỗi đầu); chỉ khoá khi đã đổi khách sạn.
  assert.match(rangeHtml, /\[disabled\]="hotelChanged" \(click\)="preview\(\)"[\s\S]*\[disabled\]="!canCreate"/);
  const previewBody = bodyOf(range, 'async preview\\(\\): Promise<void>', '  ');
  assert.match(previewBody, /if \(this\.busy \|\| this\.hotelChanged\) return;\s*if \(!this\.canPreview\) \{\s*this\.form\.markAllAsTouched\(\);\s*this\.cdr\.detectChanges\(\);\s*await focusFirstInvalid\(this\.host\.nativeElement, \{ form: this\.form, beforeFocus: \(\) => this\.cdr\.detectChanges\(\) \}\);\s*return;\s*\}/);
  assert.match(range, /import \{ focusFirstInvalid \} from '@ui\/dialogs\/dialog-save-flow\/focus-first-invalid';/);
  assert.match(range, /private readonly host = inject<ElementRef<HTMLElement>>\(ElementRef\);/);
  assert.ok(!/mat-stepper/.test(rangeHtml + range));
  assert.match(range, /placeServerFieldError\(this\.form, m\.field, m\.message\)/);
  assert.match(range, /step: \[1,[\s\S]*digits: \[1,/, 'Bước nhảy và Số chữ số mặc định 1');
});

test('Service: đủ endpoint của api.yaml, KHÔNG HotelId (A-83), KHÔNG RAW_ERROR; lệnh GHI (CreateRange · Batch*) qua mutation pipe, lệnh ĐỌC (Count · CheckGate · PreviewRange · CountReferences*) qua pipe mặc định', () => {
  for (const ep of ['/Count', '/GetNextOrder', '/SearchZones', '/SearchFloors', '/SearchRoomTypes', '/SearchAdvancedNotes', '/CountReferences', '/CountReferencesBatch', '/CheckGate', '/PreviewRange', '/CreateRange', '/BatchChangeRoomType', '/BatchAssignNote', '/BatchDeactivate']) {
    assert.ok(service.includes(ep), `thiếu endpoint ${ep}`);
  }
  assert.ok(!/hotelId|HotelId|RAW_ERROR/.test(service + util + edit + list), 'khách sạn do máy chủ suy từ vai trò; 403 do interceptor');
  assert.match(service, /createRange\([^)]*\)[^{]*\{\s*return this\.applyMutationPipe\(/);
  for (const read of ['checkGate', 'previewRange', 'countReferences', 'countReferencesBatch', 'count']) assert.match(bodyOf(service, `  ${read}\\(`, '  '), /this\.applyDefaultPipe\(/, `${read} là lệnh ĐỌC`);
  assert.match(service, /batchChangeRoomType\([^)]*\)[^{]*\{\s*return this\.batchAction\('\/BatchChangeRoomType', buildChangeTypeBody\(ids, roomTypeId\)\)/);
  assert.match(service, /batchAssignNote\([^)]*\)[^{]*\{\s*return this\.batchAction\('\/BatchAssignNote', buildAssignNoteBody\(ids, advancedNoteId\)\)/);
  assert.match(service, /batchDeactivate\([^)]*\)[^{]*\{\s*return this\.batchAction\('\/BatchDeactivate', \{ selectedIds: ids, note \}\)/);
  assert.match(connService, /api\/main\/RoomConnection/);
});

test('Quyền fail-closed của màn Room: Index · Edit · Delete · Export nhận khoá giả khi controller đã khai mà thiếu hành động; chip cùng quyền Index', () => {
  assert.match(list, /for \(const a of \['Index', 'Edit', 'Delete', 'Export'\]\) this\.roleKey\[a\] \?\?= `__no-role-\$\{a\}__`;/);
  assert.match(listHtml, /@if \(hasRole\(roleKey\.Index\)\) \{\s*<g-status-chips/);
  assert.match(list, /override moduleName = 'Room';/);
});

test('Luật khung ở HTML: không control / bảng thô (mat-form-field · mat-checkbox · mat-button · <table · mat-error · mat-stepper), mọi nút là g-button, bảng nhỏ là g-simple-table, KHÔNG SCSS riêng', () => {
  for (const { f, text } of allCode.filter((x) => x.f.endsWith('.html'))) {
    assert.ok(!/<table|mat-form-field|mat-checkbox|mat-radio|<button|mat-button|mat-raised|<mat-error|mat-stepper|mat-select/.test(text), `${f}: dùng control / bảng thô`);
  }
  const styles = walk().filter((f) => /\.s?css$/.test(f));
  assert.deepEqual(styles, [], 'màn hoãn UI/UX KHÔNG có CSS riêng');
  assert.ok(!allCode.some(({ f, text }) => f.endsWith('.ts') && /styleUrl|styles:|ChangeDetectionStrategy\.Default/.test(text)));
});

test('i18n: mọi khoá `room.*` viết nguyên chữ trong mã (ts + html) đều có ở vi.json VÀ en.json; vi / en cùng bộ khoá lá', () => {
  const vi = i18n('vi');
  const en = i18n('en');
  assert.deepEqual(leaves(vi), leaves(en));
  const used = new Set();
  for (const { text } of allCode) for (const m of text.matchAll(/['"`](room\.[A-Za-z0-9_.-]+)['"`]/g)) if (!m[1].endsWith('.')) used.add(m[1]);
  assert.ok(used.size > 60, `đọc được ${used.size} khoá — quá ít, regex có thể hỏng`);
  // Tiền tố hộp xác nhận lõi (`i18nPrefix`) là NHÓM khoá (title · summary · line · ok · cancel) chứ không phải chữ — kiểm riêng ở room.util.test.mjs (countConfirmI18nKeys).
  const prefixes = new Set([...list.matchAll(/i18nPrefix: '(room\.[A-Za-z0-9_.]+)'/g)].map((m) => m[1]));
  assert.ok(prefixes.has('room.confirm.deactivateBulk'));
  for (const key of used) {
    for (const [lang, bundle] of [['vi', vi], ['en', en]]) {
      const v = key.split('.').slice(1).reduce((node, part) => node?.[part], bundle.room);
      if (prefixes.has(key)) assert.ok(v && typeof v === 'object', `tiền tố ${key} phải là nhóm khoá (${lang})`);
      else assert.ok(typeof v === 'string' && v.length > 0, `thiếu khoá ${key} (${lang})`);
    }
  }
});

// ── review Room 2026-12-02 ───────────────────────────────────────────────────────────────────────────────────────────────────────────────────

test('Khoá lạc quan (A-140 C2): Sửa gửi withEditStamp(…, data.dto); ERR-STATE (isStaleReply) ⇒ toast + nạp lại bản ghi + trả null (không đóng hộp)', () => {
  const body = bodyOf(edit, 'private async saveEdit\\(\\)', '  ');
  assert.match(body, /isStaleReply\(this\.responseAdapter\.mutation\(res\)\) \? this\.reloadAfterStale\(res\) : res/);
  const reload = bodyOf(edit, 'private async reloadAfterStale\\(', '  ');
  assert.match(reload, /this\.gSnack\.warn\(/);
  assert.match(reload, /await this\.reloadDetailAfterCreate\(\)/);
  assert.match(reload, /return null;/);
  assert.match(edit, /from '\.\.\/\.\.\/\.\.\/shared\/catalog-edit-stamp\.util'/);
});

test('Đổi khách sạn khi HỘP SỬA mở: hotelChanged (sameHotel) chặn Lưu / Xoá — kiểm lại SAU mỗi await (xem trước cổng, hộp «Vẫn lưu»), deleteApi, checkDelete', () => {
  assert.match(edit, /private readonly openedDepartment = this\.roleContext\.currentDepartment;/);
  assert.match(edit, /protected override onContextChanged\(change: ContextChange\): void \{\s*if \(change\.kind === 'account' && !sameHotel\(this\.openedDepartment, this\.roleContext\.currentDepartment\)\) this\.hotelChanged = true;/);
  assert.match(edit, /override saveApi = \(isEdit: boolean\): any => \{\s*if \(this\.hotelChanged\) return this\.hotelChangedResult\(\);/);
  const body = bodyOf(edit, 'private async saveEdit\\(\\)', '  ');
  const iPreview = body.indexOf('await this.previewChange(');
  const iCheck1 = body.indexOf('if (this.hotelChanged)', iPreview);
  const iAsk = body.indexOf('askStillSave(');
  const iCheck2 = body.indexOf('if (this.hotelChanged)', iAsk);
  const iEdit = body.indexOf('this.service.edit(');
  assert.ok(iPreview > 0 && iCheck1 > iPreview && iCheck1 < iAsk, 'kiểm hotelChanged ngay sau xem trước cổng, TRƯỚC hộp hỏi');
  assert.ok(iCheck2 > iAsk && iCheck2 < iEdit, 'kiểm lại sau hộp «Vẫn lưu», TRƯỚC khi gửi Edit');
  assert.match(edit, /override deleteApi = \(done: \(res: any\) => void\): void => \{\s*if \(this\.hotelChanged\)/);
  assert.match(edit, /checkDelete = async \(\): Promise<DeleteGateResult> => \{[\s\S]*?if \(this\.hotelChanged\) return \{ ok: false/);
});

test('decisions #29: hộp THÊM ẨN công tắc Trạng thái (@if (!isCreate)) và lệnh Thêm KHÔNG có status; RoomCreatePayload không khai status', () => {
  assert.match(editHtml, /@if \(!isCreate\) \{\s*<div class="ct-toggle-field"><ct-field type="toggle" \[options\]="controlOptions\.status" \/><\/div>\s*\}/);
  assert.doesNotMatch(util, /status: raw\['status'\] !== false/);
  assert.match(model, /export interface RoomCreatePayload \{[^}]*\}/);
  assert.doesNotMatch(model.match(/export interface RoomCreatePayload \{[^}]*\}/)[0], /status/);
});

test('Đổi khách sạn khi LƯỚI mở (A-140 C7, lessons #25): onContextChanged tăng hotelTurn, xoá dòng + bỏ chọn + đặt lại chip và bộ lọc (setDefaultFind); lệnh ghi hàng loạt qua sameTurn; hộp B24 / đếm kiểm lượt', () => {
  const ctx = bodyOf(list, 'protected override onContextChanged\\(', '  ');
  assert.match(ctx, /if \(change\.kind !== 'account'\) return;/);
  assert.match(ctx, /this\.hotelTurn\+\+;/);
  assert.match(ctx, /this\.listData = \[\];/);
  assert.match(ctx, /this\.selection\.clear\(\);/);
  assert.match(ctx, /this\.noActiveZone = null;/);
  assert.match(ctx, /this\.startStatusChips\(\);/);
  assert.match(ctx, /this\.setDefaultFind\(\);/);
  assert.match(ctx, /this\.zoneCheckSub\?\.unsubscribe\(\);/);
  assert.match(list, /private sameTurn<R>\(turn: number, call: \(\) => Observable<R>\): Observable<R> \{\s*if \(turn === this\.hotelTurn\) return call\(\);\s*this\.gSnack\.warn\(\{ title: this\.translate\.instant\('room\.hotelChanged'\) \}\);\s*return EMPTY;\s*\}/,
    'review Room 2026-12-02 mục 3: «Thử lại» của bảng kết quả lô sau khi đổi khách sạn ⇒ BÁO room.hotelChanged trước khi trả nguồn rỗng (runBulk lõi đóng hộp — không được im lặng)');
  assert.match(list, /this\.runBulk\(label, ids, \(rows\) => this\.sameTurn\(turn, \(\) => this\.service\.batchChangeRoomType\(rows, res\.roomTypeId!\)\)\)/);
  assert.match(list, /this\.runBulk\(label, ids, \(rows\) => this\.sameTurn\(turn, \(\) => this\.service\.batchAssignNote\(rows, res\.advancedNoteId!\)\)\)/);
  assert.match(list, /this\.runBulk\(label, ids, \(rows\) => this\.sameTurn\(turn, \(\) => this\.roomBlockService\.batchCreate\(rows, values\)\)\)/);
  assert.match(list, /proceed: \(track\) => \{\s*if \(turn !== this\.hotelTurn\) return;[\s\S]{0,200}?this\.sameTurn\(turn, \(\) => track\(this\.service\.batchDeactivate\(rows\)\)\)/);
  assert.match(list, /countApi: \(rows\) => this\.service\.countReferencesBatch\(rows\)\.pipe\(takeWhile\(\(\) => turn === this\.hotelTurn\)\)/);
  assert.match(list, /if \(gate === null \|\| turn !== this\.hotelTurn\) return;/);
});

test('Đổi khách sạn khi hộp HÀNG LOẠT / TẠO THEO DẢI mở: roomContextEffect + hotelChanged khoá nút chạy (canConfirm / canPreview / canCreate), confirm() chặn; hộp Đổi loại cũng nạp lại Loại phòng', () => {
  assert.match(bulk, /const effect = roomContextEffect\(change, this\.openedDepartment, this\.roleContext\.currentDepartment\);/);
  assert.match(bulk, /if \(effect\.hotelChanged\) this\.hotelChanged = true;/);
  assert.match(bulk, /if \(this\.isChangeType\) \{[\s\S]*?if \(effect\.clearCatalogSelection\) this\.form\.get\('roomTypeId'\)\?\.setValue\(null\);[\s\S]*?if \(effect\.reloadLookups\) this\.roomTypeOptions\$ = this\.loadRoomTypes\(\);/);
  assert.match(bulk, /get lockReasonKey\(\): string \| null \{\s*if \(this\.hotelChanged\) return 'room\.hotelChanged';/);
  assert.match(bulk, /confirm\(\): void \{\s*if \(this\.hotelChanged\)/);
  assert.match(bulkHtml, /@if \(hotelChanged\)/);
  assert.match(range, /const effect = roomContextEffect\(change, this\.openedDepartment, this\.roleContext\.currentDepartment\);/);
  assert.match(range, /return !this\.hotelChanged && this\.form\.valid && isRangePayloadValid\(this\.payload\(\)\) && !this\.busy;/);
  assert.match(range, /return !this\.hotelChanged && this\.step === 'preview' && this\.result\?\.canCreate === true/);
  assert.match(range, /if \(this\.hotelChanged\) return;/);
  assert.match(rangeHtml, /@if \(hotelChanged\)/);
});

test('Bố cục «dễ nhập» (dev 2026-12-09): ô hay gõ đứng đầu đúng thứ tự Tab, Thứ tự + Trạng thái ở «Tuỳ chọn khác»; hộp Tạo theo dải đưa Bước nhảy · Số chữ số (đều có sẵn 1) xuống «Tuỳ chọn khác»', () => {
  const at = (html, needle) => { const i = html.indexOf(needle); assert.ok(i >= 0, needle); return i; };
  const sorted = (xs) => [...xs].sort((a, b) => a - b);
  // Hộp Thêm / Sửa: Khu vực · Tầng · Loại phòng · Mã (một nhóm «Thông tin phòng»), rồi «Tuỳ chọn khác»: Thứ tự · Trạng thái.
  const order = ['label="room.zoneId"', 'label="room.floorId"', 'label="room.roomTypeId"', 'controlOptions.code', 'controlOptions.order', 'controlOptions.status'].map((n) => at(editHtml, n));
  assert.deepEqual(sorted(order), order, 'thứ tự Tab = thứ tự gõ');
  const sections = [...editHtml.matchAll(/'room\.(section\w+)' \| translate/g)].map((m) => m[1]);
  assert.deepEqual(sections, ['sectionInfo', 'sectionOther']);
  assert.ok(at(editHtml, 'controlOptions.code') < at(editHtml, 'room.sectionOther'), 'Mã thuộc «Thông tin phòng»');
  assert.ok(at(editHtml, 'controlOptions.order') > at(editHtml, 'room.sectionOther') && at(editHtml, 'controlOptions.status') > at(editHtml, 'room.sectionOther'), 'Thứ tự và Trạng thái dưới «Tuỳ chọn khác»');
  assert.match(editHtml, /<ct-field \[options\]="controlOptions\.code" \[prefixIcon\]="isCreate \? 'tag' : 'lock'" \/>/, 'Mã khoá khi Sửa (biểu tượng khoá)');
  assert.match(edit, /if \(!this\.isCreate\) this\.form\.get\('code'\)\?\.disable\(\{ emitEvent: false \}\);/);
  assert.match(editHtml, /<div class="g-form-row">\s*<ct-field type="number" \[options\]="controlOptions\.order"[\s\S]*?@if \(!isCreate\) \{[\s\S]*?controlOptions\.status/, 'Thứ tự và Trạng thái CÙNG một hàng');
  // Hộp Tạo theo dải: ba nhóm; Bước nhảy · Số chữ số ở «Tuỳ chọn khác».
  const rangeSections = [...rangeHtml.matchAll(/'(room\.(?:range\.)?section\w+)' \| translate/g)].map((m) => m[1]);
  assert.deepEqual(rangeSections, ['room.sectionPlace', 'room.range.sectionCode', 'room.sectionOther']);
  const rOrder = ['label="room.zoneId"', 'label="room.floorId"', 'label="room.roomTypeId"', 'controlOptions.prefix', 'controlOptions.startNumber', 'controlOptions.count', 'controlOptions.step', 'controlOptions.digits'].map((n) => at(rangeHtml, n));
  assert.deepEqual(sorted(rOrder), rOrder, 'thứ tự Tab hộp theo dải');
  assert.ok(at(rangeHtml, 'controlOptions.step') > at(rangeHtml, 'room.sectionOther') && at(rangeHtml, 'controlOptions.digits') > at(rangeHtml, 'room.sectionOther'), 'Bước nhảy · Số chữ số dưới «Tuỳ chọn khác»');
  assert.ok(at(rangeHtml, 'controlOptions.count') < at(rangeHtml, 'room.sectionOther') && at(rangeHtml, 'spanText') < at(rangeHtml, 'room.sectionOther'), 'dòng «Mã đầu … mã cuối» nằm dưới nhóm «Cách đặt mã»');
  assert.equal((rangeHtml.match(/g-form-row g-form-row--3/g) ?? []).length, 2, 'hai hàng ba ô: ba ô chọn và Tiền tố · Số bắt đầu · Số lượng');
  for (const lang of ['vi', 'en']) assert.ok(i18n(lang).room.sectionOther, `${lang}: room.sectionOther`);
});
