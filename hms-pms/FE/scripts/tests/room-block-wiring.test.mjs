// =============================================================================
// room-block-wiring.test.mjs — canh phần KHÔNG chạy được trong node thuần của module RoomBlock (Khoá phòng): NỐI DÂY giữa component / mẫu HTML / service và hàm thuần (đọc mã nguồn bằng chuỗi — component cần Angular nên không dựng được ở đây):
//   (1) service: đúng baseUrl `/api/main/RoomBlock`, đúng sáu đường dẫn riêng, ba lệnh ghi qua mutation pipe (KHÔNG retry), hàng loạt qua `batchAction('/BatchCreate')`, KHÔNG Sửa / Xoá / GetById (R-02-06-6);
//   (2) M1 danh sách TRONG hộp: `RoomId` đi kèm MỌI lần gọi (SearchPaged · Count · Export), hàng chip bản SELECT chọn ĐƠN, cột + thứ tự + lọc `state` gửi tham số `state`, nút trang / nút dòng theo QUYỀN RIÊNG + điều kiện hiện,
//       KHÔNG chọn dòng / Sửa / Xoá / Nhập, «Mở khoá» HỎI trước rồi mới gọi CloseRoomBlock rồi LUÔN tải lại, M5 chỉ-đóng và chỉ mở khi có cảnh báo;
//   (3) M2 / M3: gửi qua `submit` của lớp nền (RequestId theo NỘI DUNG — hành vi ở room-block-request-id-20261231.test.mjs), thân qua `buildCreatePayload` / `buildExtendPayload`, lỗi chặn ở `g-note` tông lỗi và GIỮ giá trị (trả null), footer khoá theo ngày hệ thống;
//   (4) B6 hàng loạt: KHÔNG footer lưu / KHÔNG RequestId, đóng kèm bộ giá trị, nút chạy khoá theo ngày hệ thống + 1–100 phòng; (5) R-02-06-4: KHÔNG đồng hồ máy cho ngày hệ thống; KHÔNG route / menu riêng; KHÔNG CSS riêng;
//   (6) phần THÊM ở màn Room (#11): mục «Khoá phòng» ở menu ⋮ của dòng (quyền RoomBlock/Index) và ở menu hàng loạt (RoomBlock/BatchCreate), mở đúng hộp, `runBulk` + `isBatchSizeOk` (≤ 100), dịch vụ RoomBlock có trong `providers`;
//   (7) i18n: mọi khoá `room-block.*` mà mã dùng đều có ở vi.json + en.json.
//   Vì sao đọc chuỗi: đây là cách rẻ nhất để nối «hàm thuần đúng» với «màn có gọi hàm đó» — thiếu bước nối (vd bỏ `roomId` khỏi Count, đổi khoá quyền, bỏ hỏi trước khi Mở khoá) thì hàm thuần vẫn xanh mà màn sai.
//   Giới hạn nói thẳng: kiểm CHUỖI mã nguồn, KHÔNG dựng component / hộp / gọi BE; hình dạng thật trên trình duyệt: CHƯA KIỂM.
//   Đột biến thử trên BẢN SAO (không sửa mã thật): đặt `ROOM_BLOCK_WIRING_DIR` (thư mục module), `ROOM_BLOCK_WIRING_ROOM_DIR` (thư mục màn Room) và `ROOM_BLOCK_WIRING_ROUTES` (main.routes.ts) trỏ tới bản sao đã bị phá.
//   Chạy: `npm run check:unit` (thuộc chuỗi `npm run check`) hoặc `node --test scripts/tests/room-block-wiring.test.mjs`.
// =============================================================================

import test from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync, readdirSync, statSync } from 'node:fs';
import { join } from 'node:path';
import { APP } from './_ts-loader.mjs';

const DIR = process.env.ROOM_BLOCK_WIRING_DIR || join(APP, 'features', 'main', 'room-block');
const ROOM_DIR = process.env.ROOM_BLOCK_WIRING_ROOM_DIR || join(APP, 'features', 'main', 'room');
const ROUTES_FILE = process.env.ROOM_BLOCK_WIRING_ROUTES || join(APP, 'features', 'main', 'main.routes.ts');
// Bỏ chú thích khối, chú thích dòng `//` và `<!-- -->` để chỉ soi MÃ (chú thích được phép nhắc tên hàm / nút đã bỏ).
const code = (text) => text.replace(/<!--[\s\S]*?-->/g, '').replace(/\/\*[\s\S]*?\*\//g, '').replace(/^\s*\/\/.*$/gm, '').replace(/\s\/\/.*$/gm, '');
const read = (base, ...p) => code(readFileSync(join(base, ...p), 'utf8'));

const service = read(DIR, 'room-block.service.ts');
const util = read(DIR, 'room-block.util.ts');
const list = read(DIR, 'room-block.component.ts');
const listHtml = read(DIR, 'room-block.component.html');
const base = read(DIR, 'dialogs', 'room-block-dialog.base.ts');
const form = read(DIR, 'form', 'room-block-form.component.ts');
const formHtml = read(DIR, 'form', 'room-block-form.component.html');
const extend = read(DIR, 'extend', 'room-block-extend.component.ts');
const extendHtml = read(DIR, 'extend', 'room-block-extend.component.html');
const batch = read(DIR, 'batch', 'room-block-batch.component.ts');
const batchHtml = read(DIR, 'batch', 'room-block-batch.component.html');
const room = read(ROOM_DIR, 'room.component.ts');
const routes = readFileSync(ROUTES_FILE, 'utf8');

/** Danh sách khoá lá của một đối tượng i18n lồng nhau (đường dẫn chấm), đã sắp. */
const leaves = (obj, prefix = '') => Object.entries(obj).flatMap(([k, v]) => (v !== null && typeof v === 'object' ? leaves(v, `${prefix}${k}.`) : [`${prefix}${k}`])).sort();
const i18n = (dir, lang) => JSON.parse(readFileSync(join(dir, 'i18n', `${lang}.json`), 'utf8'));
/** Thân hàm / getter từ `signature` tới dòng đóng `}` thụt lề `indent` đầu tiên. */
const bodyOf = (text, signature, indent) => new RegExp(`${signature}[\\s\\S]*?\\n${indent}\\}`).exec(text)?.[0] ?? '';
/** Mọi tệp .ts / .html / .scss dưới một thư mục (đường dẫn tuyệt đối). */
const walk = (dir) => readdirSync(dir).flatMap((f) => (statSync(join(dir, f)).isDirectory() ? walk(join(dir, f)) : [join(dir, f)]));
const moduleFiles = walk(DIR);
const moduleCode = moduleFiles.filter((f) => /\.(ts|html)$/.test(f)).map((f) => ({ f, text: code(readFileSync(f, 'utf8')) }));

test('service: baseUrl /api/main/RoomBlock; sáu đường dẫn riêng; ba lệnh ghi qua applyMutationPipe (KHÔNG retry), hai lệnh đọc qua applyDefaultPipe; hàng loạt qua batchAction("/BatchCreate"); KHÔNG Sửa / Xoá / GetById / Nhập', () => {
  assert.match(service, /serverAPI \+ '\/api\/main\/RoomBlock'/);
  assert.match(service, /applyDefaultPipe\(this\.http\.get<.+>\(this\.url \+ '\/Count'/);
  assert.match(service, /applyDefaultPipe\(this\.http\.get<.+>\(this\.url \+ '\/GetSystemDate'\)\)/);
  assert.match(service, /applyMutationPipe\(this\.http\.post<.+>\(this\.url \+ '\/CreateRoomBlock', payload\)\)/);
  assert.match(service, /applyMutationPipe\(this\.http\.post<.+>\(this\.url \+ '\/ExtendRoomBlock', payload\)\)/);
  assert.match(service, /applyMutationPipe\(this\.http\.post<.+>\(this\.url \+ '\/CloseRoomBlock', buildCloseBody\(id\)\)\)/);
  assert.match(service, /return this\.batchAction\('\/BatchCreate', buildBatchBody\(ids, raw\)\);/);
  assert.ok(!/\b(edit|delete|getById|importExcel|importTemplate)\s*\(/.test(service.replace(/[A-Za-z.]*\.(edit|delete|getById)\(/g, '')), 'khoá chỉ thêm và đóng — không Sửa / Xoá / GetById / Nhập');
  assert.ok(!/hotelId/i.test(service + list + form + extend + batch), 'THEO KHÁCH SẠN (H1): FE KHÔNG gửi HotelId');
  assert.ok(!/retry\(/.test(service), 'lệnh ghi không được retry (khoá trùng)');
});

test('M1 — RoomId đi kèm MỌI lần gọi: SearchPaged (searchPageApi) · Count (chip) · Export (exportExcel); cỡ trang mặc định 50; KHÔNG ô chọn dòng / Sửa / Xoá / Nhập / hàng loạt trong hộp', () => {
  assert.match(list, /override searchPageApi\(\): Observable<any> \{\s*return this\.service\.searchPaged\(\{ \.\.\.this\.convertArrayParamsToString\(this\.params\), roomId: this\.roomId \}\);/);
  assert.match(list, /\(p\) => this\.service\.count\(\{ \.\.\.p, roomId: this\.roomId \}\)/);
  assert.match(list, /override exportExcel\(\): void \{\s*this\.runExport\(\{ search: \{ \.\.\.this\.params, roomId: this\.roomId \} \}, this\.defaultExportFileName\(\)\);/);
  assert.match(list, /get roomId\(\): number \{\s*return this\.data\.room\.id;/);
  assert.match(list, /get defaultPageSize\(\): number \{ return ROOM_BLOCK_PAGE_SIZE; \}/);
  assert.ok(!/colSelect\(|editRow\(|deleteRow\(|importBtn\(|deleteBulk|exportSelectedBulk/.test(list), 'không chọn dòng / Sửa / Xoá / Nhập / hàng loạt (R-02-05-43, R-02-06-6)');
  assert.match(list, /get bulkActions\(\) \{ return \[\]; \}/);
  assert.match(list, /override isChangeUrl = false;\s*override isPathToParrams = false;/);
});

test('M1 — hàng chip: MỘT dòng initStatusChips bản SELECT chọn ĐƠN (param state, multi false) đọc categoryData.roomBlockStates; .html nối ba tên của lớp nền và chỉ khi có quyền Index; KHÔNG chip tự viết', () => {
  assert.match(list, /this\.initStatusChips\(\{ param: 'state', multi: false \}, \(\) => this\.categoryData\?\.roomBlockStates \?\? \[\],/);
  assert.match(listHtml, /@if \(hasRole\(roleKey\.Index\)\) \{\s*<g-status-chips \[chips\]="statusChipList" \[isActive\]="isStatusChipActive"[^>]*\(chipSelect\)="selectStatusChip\(\$event\)" \/>/);
  assert.ok(!/new StatusChipsState\(|statusChipList\s*[:=(]|selectStatusChip\s*\(chip/.test(list), 'không tự nối chip (SC8)');
});

test('M1 — cột theo screens.yaml: STT → Loại → Lý do → Ngày bắt đầu → Ngày cuối dự kiến → Ngày đóng → Trạng thái → Người tạo → Ngày tạo (ẨN) → thao tác; ô lọc Loại chọn MỘT; ô lọc Trạng thái gửi tham số `state`', () => {
  const at = (needle) => list.indexOf(needle);
  const order = ['colStt()', "col('type'", "col('stateKind'", "col('reason'", "col('startDate'", "col('plannedEndDate'", "col('actualEndDate'", "col('createdUser'", "col('createdDate'", 'colAction()'].map(at);
  assert.ok(order.every((i) => i >= 0), `thiếu cột: ${JSON.stringify(order)}`);
  assert.deepEqual([...order].sort((a, b) => a - b), order, 'thứ tự cột sai');
  assert.match(list, /col\('type', \{[\s\S]*?find: findSelect\('roomBlockTypes', \{ multi: false \}\)/);
  assert.match(list, /find: \{ \.\.\.findSelect\('roomBlockStates', \{ multi: false \}\), param: 'state' \}/);
  assert.match(list, /\[ROOM_BLOCK_STATE_KIND\.Open\]: \{ text: 'Đang hiệu lực',[^}]*\},\s*\[ROOM_BLOCK_STATE_KIND\.Closed\]: \{ text: 'Đã đóng',[^}]*\},\s*\[ROOM_BLOCK_STATE_KIND\.Overdue\]: \{ text: 'Quá hạn dự kiến', icon: 'schedule', color: 'warn' \}/);
  assert.ok(!/textKey/.test(list), 'luật PILL-01 (check:cells): chữ trong cellPill vẽ nguyên văn, không là khoá i18n');
  assert.match(list, /col\('createdDate', \{[^}]*hidden: true/);
  assert.match(list, /col\('createdUser', \{[^}]*cellUser\('createdUserObject'\)/);
  for (const k of ['reason', 'stateKind', 'createdUser']) assert.match(list, new RegExp(`col\\('${k}', \\{[\\s\\S]*?sortable: false`), `${k} không sắp được ở máy chủ`);
  assert.match(list, /override afterLoadData\(\): void \{\s*super\.afterLoadData\(\);\s*this\.listData = withStateKind\(this\.listData\);/);
  assert.ok(!/order: true/.test(list), 'thứ tự mặc định do máy chủ (StartDate giảm dần rồi Id giảm dần)');
});

test('M1 — nút trang + nút dòng theo QUYỀN RIÊNG: Khoá phòng = Create · Xuất = Export · Gia hạn = Extend (chỉ canExtend) · Mở khoá = Close (chỉ canClose); fail-closed cho cả sáu quyền', () => {
  const page = bodyOf(list, 'get pageActions\\(\\)', '  ');
  assert.match(page, /pageBtn\('lock', this\.translate\.instant\('room-block\.lockRoom'\), \(\) => this\.openLock\(\), \{ role: this\.roleKey\.Create, primary: true, out: true \}\)/);
  assert.match(page, /exportBtn\(\(\) => this\.exportExcel\(\), this\.roleKey\.Export\)/);
  const rows = bodyOf(list, 'get rowActions\\(\\)', '  ');
  assert.match(rows, /rowBtn\('event_repeat', \(el: RoomBlockDTO\) => this\.openExtend\(el\),[^\n]*role: this\.roleKey\.Extend, out: true, show: \(el: RoomBlockDTO\) => canExtend\(el\)/);
  assert.match(rows, /rowBtn\('lock_open', \(el: RoomBlockDTO\) => void this\.closeRow\(el\),[^\n]*role: this\.roleKey\.Close, out: true, show: \(el: RoomBlockDTO\) => canClose\(el\)/);
  assert.match(list, /for \(const a of ROOM_BLOCK_ROLE_ACTIONS\) this\.roleKey\[a\] \?\?= `__no-role-\$\{a\}__`;/);
  assert.match(list, /override moduleName = 'RoomBlock';/);
  assert.match(listHtml, /\[actions\]="pageActions" \[roleCheck\]="hasRole\.bind\(this\)"/);
});

test('M1 — mở M2 / M3 bằng dialog-md qua openEditDialogAny kèm `room`; đóng có phong bì ⇒ tải lại + (chỉ khi CÓ cảnh báo) M5; đóng không lưu ⇒ không làm gì', () => {
  assert.match(list, /this\.openEditDialogAny\(RoomBlockFormComponent, null, 'dialog-md', \(res: unknown\) => this\.afterWrite\(res\), \{ room: this\.data\.room, refreshList: this\.refreshFromDialog \}\)/);
  assert.match(list, /this\.openEditDialogAny\(RoomBlockExtendComponent, row, 'dialog-md', \(res: unknown\) => this\.afterWrite\(res\), \{ room: this\.data\.room, refreshList: this\.refreshFromDialog \}\)/);
  const after = bodyOf(list, 'private afterWrite\\(res: unknown\\): void', '  ');
  assert.match(after, /if \(!res\) return;\s*this\.searchPage\(\);\s*const outcome = readSaveOutcome\(res\);\s*if \(outcome\.ok && outcome\.warnings\.length > 0\) void this\.showWarnings\(outcome\.warnings\);/);
});

test('M5: hộp CHỈ nút Đóng (hideCancel), tông cảnh báo, liệt kê qua warningLines; tiêu đề nêu SỐ đơn TRÙNG; không có đơn trùng ⇒ tiêu đề và lời nhắc khác', () => {
  const body = bodyOf(list, 'private async showWarnings\\(', '  ');
  assert.match(body, /variant: 'warn',\s*hideCancel: true,/);
  assert.match(body, /warningLines\(warnings, 10,/);
  assert.match(body, /const overlaps = overlapCount\(warnings\);/);
  assert.match(body, /title: overlaps > 0 \? this\.translate\.instant\('room-block\.warn\.title', \{ n: overlaps \}\) : this\.translate\.instant\('room-block\.warn\.titleNote'\),/);
  assert.match(body, /overlaps > 0 \? 'room-block\.warn\.footer' : 'room-block\.warn\.footerNote'/);
  assert.match(body, /ConfirmationDialogComponent/);
});

test('M4 «Mở khoá»: HỎI trước (ConfirmationDialog, Huỷ ⇒ dừng) rồi MỚI gọi closeRoomBlock rồi LUÔN tải lại danh sách (kể cả ERR-STATE «đã đóng»); có cờ bận; lỗi chặn ⇒ toast cảnh báo câu của máy chủ', () => {
  const body = bodyOf(list, 'async closeRow\\(row: RoomBlockDTO\\): Promise<void>', '  ');
  const at = (needle) => body.indexOf(needle);
  const order = ['this.closeBusy.run(', 'readSystemDate()', 'ConfirmationDialogComponent', 'if (!ok) return;', 'this.service.closeRoomBlock(row.id)', 'this.searchPage();'].map(at);
  assert.ok(order.every((i) => i >= 0), `thiếu bước: ${JSON.stringify(order)}`);
  assert.deepEqual([...order].sort((a, b) => a - b), order, 'thứ tự bước sai (hỏi PHẢI trước khi gọi API)');
  assert.match(body, /else this\.gSnack\.warn\(\{ title: m\.message \|\| this\.translate\.instant\('room-block\.close\.failed'\) \}\)/);
  assert.match(body, /variant: 'warn',[\s\S]*okColor: 'primary',/);   // «Mở khoá» là nút chính, KHÔNG phải nút nguy hiểm (SRS M4)
  assert.equal((list.match(/closeRoomBlock\(/g) ?? []).length, 1, 'chỉ MỘT chỗ gọi CloseRoomBlock');
  assert.match(list, /private readonly closeBusy = createBusyGuard\(\);/);
});

test('M1 .html: không `#findTpl` / ô tìm riêng; rỗng tách đôi (đang lọc ⇒ «Xóa bộ lọc»; chưa từng khoá ⇒ nút Khoá phòng CHỈ khi có quyền Create); nút Đóng chân hộp; lỗi tải có khoá i18n', () => {
  assert.ok(!/#findTpl|onKeywordTyping/.test(listHtml));
  assert.match(listHtml, /@if \(hasActiveFilter\) \{\s*<g-empty-state icon="filter_alt_off" title="room-block\.emptyFiltered" actionLabel="room-block\.emptyClear" \(action\)="setDefaultFind\(\)" \/>/);
  assert.match(listHtml, /\[actionLabel\]="hasRole\(roleKey\.Create\) \? 'room-block\.emptyAdd' : ''" \(action\)="openLock\(\)"/);
  assert.match(listHtml, /errorTitle="room-block\.loadError\.title" errorDescription="room-block\.loadError\.hint"/);
  assert.match(listHtml, /<mat-dialog-actions align="end">\s*<g-button[^>]*\(click\)="close\(\)"/);
});

test('M2 Khoá: gửi qua submit của lớp nền (mã theo nội dung, đọc kết quả bằng readSaveOutcome; thành công trả phong bì; lỗi chặn ⇒ blockError + trả null, KHÔNG toast chung, GIỮ giá trị); hộp KHÔNG tự sinh mã', () => {
  assert.match(form, /return this\.submit\(buildCreatePayload\(this\.form\.getRawValue\(\) as BlockFormValues, this\.data\?\.room\?\.id, ''\), \(payload\) => this\.service\.createRoomBlock\(payload\)\);/);
  assert.ok(!/newRequestId|private requestId/.test(form + extend + batch), 'mã ý định chỉ sinh ở BlockRequestIds');
  assert.match(base, /this\.blockError = '';\s*const payload = this\.requestIds\.stamp\(draft\);\s*const res = await this\.send\(call\(payload\)\);\s*const outcome = readSaveOutcome\(res\);\s*this\.requestIds\.answered\(payload\.requestId, outcome\.renewRequestId\);\s*if \(outcome\.ok\) \{\s*if \(this\.closed\) this\.refreshList\(res\);\s*return res;\s*\}\s*this\.blockError = outcome\.message \|\| this\.translate\.instant\('room-block\.saveFailed'\);/);
  assert.match(form, /if \(this\.dateState !== 'ready'\) return this\.errorResult\(/);
  assert.match(form, /if \(!this\.form\?\.valid\) return this\.errorResult\(/);
  assert.match(form, /protected override onSystemDate\(date: string\): void \{\s*const start = this\.form\.get\('startDate'\);\s*if \(start && !start\.value\) start\.setValue\(dateOnlyToDate\(date\)\);/);
  assert.match(form, /type: \[ROOM_BLOCK_TYPE\.OutOfOrder, \[Validators\.required\]\]/);
  assert.match(form, /valueChanges\.pipe\(takeUntilDestroyed\(this\.destroyRef\)\)\.subscribe\(\(\) => this\.syncPlannedEnd\(\)\)/);
});

test('M2 .html: `g-note` tông LỖI đầu thân cho lỗi chặn; cảnh báo + «Thử lại» khi chưa có ngày hệ thống; chỉ 2 ô ngày cùng hàng; footer: quyền Create, KHÔNG «Lưu và thêm mới», khoá khi đang nạp ngày; KHÔNG nút Xoá', () => {
  assert.match(formHtml, /@if \(blockError\) \{\s*<p class="g-note g-note--error g-m-0" role="alert">/);
  assert.match(formHtml, /@if \(dateState === 'failed'\)[\s\S]*?\(click\)="loadSystemDate\(\)"/);
  assert.match(formHtml, /<ct-field type="radio" \[options\]="controlOptions\.type" \[dataSource\]="typeOptions" optionFormat="\{name\}: \{hint\}" \/>/);   // dev 2026-12-24 chốt review UX (S9): Loại = radio có nhãn + một dòng mô tả
  assert.match(formHtml, /<ct-field type="date" \[options\]="controlOptions\.startDate" \[minDate\]="minDate" \/>/);
  assert.match(formHtml, /<ct-field type="date" \[options\]="controlOptions\.plannedEndDate" \[minDate\]="minDate" \/>/);
  assert.match(formHtml, /<g-dialog-footer [^>]*\[roleEdit\]="data\.roleKey\.Create" \[saveApi\]="saveApi"[^>]*\[hideSaveNew\]="true" \[loading\]="dateState === 'loading'"/);
  assert.ok(!/deleteApi|roleDelete/.test(formHtml));
});

test('lớp nền hộp: ngày hệ thống CHỈ từ GetSystemDate (chưa có ⇒ failed, KHÔNG đồng hồ máy); OutOfService ⇒ XOÁ giá trị + disable() thật + dựng lại controlOptions; OutOfOrder ⇒ bắt buộc + enable', () => {
  assert.match(base, /this\.service\.getSystemDate\(\)\.pipe\(takeUntilDestroyed\(this\.destroyRef\)\)/);
  assert.match(base, /const date = m\.ok \? systemDateOf\(this\.responseAdapter\.payload<unknown>\(res\)\) : null;/);
  assert.match(base, /this\.dateState = 'failed';\s*this\.dateMessage = m\.message \|\| this\.translate\.instant\('room-block\.sysDateFailed'\);/);
  assert.match(base, /if \(plannedEndRequired\(this\.form\.get\('type'\)\?\.value\)\) \{\s*ctrl\.setValidators\(\[Validators\.required, this\.plannedEndRule\]\);\s*ctrl\.enable\(\{ emitEvent: false \}\);/, 'OutOfOrder ⇒ bắt buộc + GIỮ luật so ngày (đứng sau required)');
  assert.match(base, /protected readonly startDateRule: ValidatorFn = blockFieldRule\('startDate', \(\) => this\.systemDate\);/);
  assert.match(base, /protected readonly plannedEndRule: ValidatorFn = blockFieldRule\('plannedEndDate', \(\) => this\.systemDate\);/);
  assert.match(base, /ctrl\.clearValidators\(\);\s*ctrl\.setValue\(null, \{ emitEvent: false \}\);\s*ctrl\.disable\(\{ emitEvent: false \}\);/);
  assert.match(base, /this\.updateControlOptionsValueByName\('plannedEndDate'\);/);
  assert.ok(!/ngOnInit|ngOnChanges|ngAfterViewInit/.test(base), 'lớp nền không decorator ⇒ không vòng đời Angular');
});

test('M3 Gia hạn: thân qua buildExtendPayload, gửi qua submit của lớp nền; CHỈ khoá OutOfOrder (khác ⇒ phong bì lỗi, không gửi); ngày nhỏ nhất = extendMinDate; footer quyền Extend', () => {
  assert.match(extend, /return this\.submit\(buildExtendPayload\(this\.form\.getRawValue\(\) as ExtendFormValues, this\.data\?\.dto\?\.id, ''\), \(payload\) => this\.service\.extendRoomBlock\(payload\)\);/);
  assert.match(extend, /if \(this\.data\?\.dto\?\.type !== ROOM_BLOCK_TYPE\.OutOfOrder\) return this\.errorResult\(/);
  assert.match(extend, /protected override computeMinDate\(\): string \| null \{\s*return extendMinDate\(this\.data\?\.dto\?\.plannedEndDate, this\.systemDate\);/);
  assert.match(extend, /reason: \[data\?\.dto\?\.reason \?\? null,/);
  // Hộp CÓ `data.dto` (khoá cũ): `initFormWithDto` sẽ gọi GetById mà RoomBlock KHÔNG có endpoint đó ⇒ dựng controlOptions thẳng (fe-codegen-guide §1d).
  assert.ok(!/initFormWithDto\(/.test(extend), 'M3 không được gọi initFormWithDto (GetById không tồn tại)');
  assert.match(extend, /this\.controlOptions = this\.appCommon\.getAllControlOptions\(this\.form, this\.modulePrefix\);/);
  assert.ok(!/getById|detailApi/.test(extend + form + batch + list), 'RoomBlock không có GetById');
  assert.match(extendHtml, /\[roleEdit\]="data\.roleKey\.Extend"/);
  assert.match(extendHtml, /@if \(blockError\) \{\s*<p class="g-note g-note--error g-m-0" role="alert">/);
  assert.match(extendHtml, /<ct-field type="date" \[options\]="controlOptions\.newPlannedEndDate" \[minDate\]="minDate" \/>/);
});

test('UL34: lỗi ô ngày = validator TRÊN Ô (M2 / M3 / B6), ô ngày lõi tự hiện; KHÔNG chữ lỗi tự vẽ, KHÔNG validator cấp form; đổi Ngày bắt đầu ⇒ kiểm lại ô ngày cuối', () => {
  assert.match(form, /startDate: \[null, \[Validators\.required, this\.startDateRule\]\]/);
  assert.match(form, /plannedEndDate: \[null, \[Validators\.required, this\.plannedEndRule\]\]/);
  assert.match(extend, /newPlannedEndDate: \[null, \[Validators\.required, extendFieldRule\(\(\) => this\.data\?\.dto\?\.plannedEndDate, \(\) => this\.systemDate\)\]\]/);
  for (const ts of [form, batch]) assert.match(ts, /this\.form\.get\('startDate'\)\?\.valueChanges\.pipe\(takeUntilDestroyed\(this\.destroyRef\)\)\.subscribe\(\(\) => this\.revalidate\('plannedEndDate'\)\)/);
  for (const ts of [form, batch, extend]) assert.ok(!/validators: \[/.test(ts), 'không validator cấp form');
  for (const html of [formHtml, batchHtml, extendHtml]) assert.ok(!/g-field__note--warn/.test(html), 'không chữ lỗi tự vẽ dưới ô');
});

test('B6 hàng loạt: KHÔNG footer lưu, KHÔNG RequestId, KHÔNG gọi API ghi; «Khoá N phòng» đóng kèm bộ giá trị; nút chạy khoá khi chưa có ngày hệ thống / sai luật / ngoài 1–100 phòng', () => {
  assert.ok(!/g-dialog-footer/.test(batchHtml), 'hộp không ghi gì — footer lưu sẽ toast «đã lưu» sai nghĩa');
  assert.ok(!/requestId|newRequestId|createRoomBlock|batchCreate\(/i.test(batch + batchHtml), 'RequestId / API ghi KHÔNG ở hộp (khoá idempotency do máy chủ ghép hash)');
  assert.match(batch, /get canConfirm\(\): boolean \{\s*return this\.dateState === 'ready' && this\.sizeOk;/, 'nút chạy khoá theo ngày hệ thống + số phòng, KHÔNG theo lỗi ô');
  assert.match(batch, /return this\.roomCount >= 1 && this\.roomCount <= ROOM_BLOCK_BATCH_MAX;/);
  assert.match(batch, /if \(!this\.canConfirm\) return;\s*if \(this\.form\.invalid\) \{ await this\.revealErrors\(\); return; \}\s*this\.close\(this\.form\.getRawValue\(\) as BlockFormValues\);/);
  assert.match(batch, /this\.form\.markAllAsTouched\(\);\s*this\.cdr\.detectChanges\(\);\s*await focusFirstInvalid\(this\.host\.nativeElement\);/, 'form lỗi ⇒ hiện lỗi dưới ô + nhảy tới ô lỗi đầu (lõi)');
  assert.match(batchHtml, /<g-button [^>]*\[disabled\]="!canConfirm" \(click\)="confirm\(\)">\{\{ runLabel \}\}<\/g-button>/);
  // CÙNG luật M2 (validateBlockForm) — nay là validator TRÊN Ô (lớp nền), không còn validator cấp form
  assert.match(batch, /startDate: \[null, \[Validators\.required, this\.startDateRule\]\]/);
  assert.match(batch, /plannedEndDate: \[null, \[Validators\.required, this\.plannedEndRule\]\]/);
});

test('R-02-06-4 + «KHÔNG CSS riêng»: ngày hệ thống KHÔNG lấy từ đồng hồ máy (không `new Date()` rỗng, không `Date.now()` ngoài nguồn sinh RequestId); KHÔNG .scss / style="…"; KHÔNG route / menu riêng cho RoomBlock', () => {
  for (const { f, text } of moduleCode.filter((x) => !x.f.endsWith('room-block.util.ts'))) assert.ok(!/new Date\(\)|Date\.now\(\)/.test(text), `${f} dùng đồng hồ máy`);
  const noClock = util.replace(/function defaultRandomId\(\): string \{[\s\S]*?\n\}/, '');
  assert.ok(!/new Date\(\)|Date\.now\(\)/.test(noClock), 'room-block.util.ts chỉ được dùng Date.now() trong nguồn sinh RequestId');
  assert.ok(!moduleFiles.some((f) => f.endsWith('.scss') || f.endsWith('.css')), 'KHÔNG CSS riêng (decisions #9)');
  for (const { f, text } of moduleCode.filter((x) => x.f.endsWith('.html'))) assert.ok(!/\sstyle="/.test(text), `${f} có style="…"`);
  assert.ok(!/room-block|RoomBlock/.test(routes), 'KHÔNG route / menu riêng — hộp mở từ màn Room');
});

test('PHẦN THÊM ở màn Room (#11): «Khoá phòng» ở menu ⋮ của dòng (RoomBlock/Index, KHÔNG out) mở hộp M1 dialog-xl kèm `room` từ dòng phòng; ở menu hàng loạt (RoomBlock/BatchCreate) trước mục phá huỷ; hành vi cũ giữ nguyên', () => {
  const rows = bodyOf(room, 'get rowActions\\(\\)', '  ');
  // Chỉ canh phần của RoomBlock (nút «Khoá phòng» mở M1, quyền RoomBlock/Index); cách bày nút (tooltip / out) do màn Room quyết nên không ghim ở đây.
  assert.match(rows, /editRow\(\(el: RoomDTO\) => this\.openEditDialogLocal\(el\), this\.roleKey\.Edit\),\s*rowBtn\('lock', \(el: RoomDTO\) => this\.openLockList\(el\), \{ label: this\.translate\.instant\('room\.lockRoom'\),[^}]*role: this\.roomBlockKeys\.Index[^}]*\}\),/);
  const bulk = bodyOf(room, 'get bulkActions\\(\\)', '  ');
  const at = (needle) => bulk.indexOf(needle);
  const order = ['exportSelectedBulk(', 'this.bulkChangeType()', 'this.bulkAssignNote()', 'this.bulkLock()', 'this.bulkDeactivate()'].map(at);
  assert.ok(order.every((i) => i >= 0), `thiếu mục: ${JSON.stringify(order)}`);
  assert.deepEqual([...order].sort((a, b) => a - b), order, 'thứ tự mục sai (Ngừng sử dụng phải CUỐI)');
  assert.match(bulk, /bulkBtn\('lock', this\.translate\.instant\('room\.bulkLock'\), \(\) => this\.bulkLock\(\), \{ role: this\.roomBlockKeys\.BatchCreate \}\)/);
  assert.match(room, /this\.openEditDialogAny\(RoomBlockComponent, null, 'dialog-xl', \(\) => undefined, \{ room \}, \{ disableClose: false \}\)/);
  assert.match(room, /const room = roomRefOf\(row\);\s*if \(!room\) return;/);
  assert.match(room, /get roomBlockKeys\(\): RoomBlockRoleKeys \{[\s\S]*?roomBlockRoleKeys\(src\)/);
  assert.match(room, /providers: \[RoomService, RoomBlockService\]/);
  assert.match(room, /private readonly roomBlockService = inject\(RoomBlockService\);/);
});

test('PHẦN THÊM ở màn Room — khoá HÀNG LOẠT: ≤ 100 phòng (isBatchSizeOk) TRƯỚC khi mở hộp; hộp dialog-md nhận Id phòng; đóng có giá trị ⇒ runBulk(label, ids, batchCreate(rows, values)); Đóng ⇒ không ghi', () => {
  const body = bodyOf(room, '  bulkLock\\(\\)', '  ');
  assert.match(body, /const ids = roomIdsOf\(this\.selection\.selected\);\s*if \(!isBatchSizeOk\(ids\)\) return;/);
  assert.match(body, /this\.openEditDialogAny\(RoomBlockBatchComponent, null, 'dialog-md', \(values: BlockFormValues \| null\) => \{\s*if \(values && turn === this\.hotelTurn\) this\.runBulk\(label, ids, \(rows\) => this\.sameTurn\(turn, \(\) => this\.roomBlockService\.batchCreate\(rows, values\)\)\);\s*\}, \{ roomIds: ids, room: null \}\);/);   // review Room 2026-12-02: lượt khách sạn
});

test('i18n: mọi khoá `room-block.*` mà mã dùng (chuỗi tĩnh) đều có ở vi.json VÀ en.json; vi / en cùng bộ khoá lá; khoá `room.lockRoom` / `room.bulkLock` của màn Room có đủ hai ngôn ngữ', () => {
  const vi = i18n(DIR, 'vi');
  const en = i18n(DIR, 'en');
  assert.deepEqual(leaves(vi), leaves(en));
  const has = (j, key) => key.split('.').reduce((o, k) => (o && typeof o === 'object' ? o[k] : undefined), j) !== undefined;
  const used = new Set();
  for (const { text } of moduleCode) for (const m of text.matchAll(/'(room-block\.[A-Za-z0-9_.]+)'/g)) used.add(m[1]);
  assert.ok(used.size >= 40, `chỉ tìm thấy ${used.size} khoá — kiểm lại regex`);
  for (const key of used) { assert.ok(has(vi, key), `vi thiếu ${key}`); assert.ok(has(en, key), `en thiếu ${key}`); }
  // nhãn cột / ô: `${modulePrefix}.${field}` — mỗi khoá cột + mỗi controlOptions.<ô> dùng ở .html
  const fields = new Set();
  for (const m of list.matchAll(/\bcol\('([A-Za-z]+)'/g)) fields.add(m[1]);
  for (const { text } of moduleCode.filter((x) => x.f.endsWith('.html'))) for (const m of text.matchAll(/controlOptions\.([A-Za-z]+)/g)) fields.add(m[1]);
  assert.ok(fields.size >= 9, `chỉ tìm thấy ${fields.size} nhãn — kiểm lại regex`);
  for (const k of fields) { assert.ok(has(vi, `room-block.${k}`), `vi thiếu nhãn room-block.${k}`); assert.ok(has(en, `room-block.${k}`), `en thiếu nhãn room-block.${k}`); }
  for (const lang of ['vi', 'en']) for (const k of ['lockRoom', 'bulkLock']) assert.ok(i18n(ROOM_DIR, lang).room[k], `${lang}: thiếu room.${k}`);
  // khoá mà màn Room dùng cho hai mục mới đúng là hai khoá trên
  assert.ok(/'room\.lockRoom'/.test(room) && /'room\.bulkLock'/.test(room));
});
