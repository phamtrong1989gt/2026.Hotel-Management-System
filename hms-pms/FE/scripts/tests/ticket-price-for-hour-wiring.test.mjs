// =============================================================================
// ticket-price-for-hour-wiring.test.mjs — canh NỐI DÂY của trang «Giá theo giờ» (đọc mã nguồn bằng chuỗi — component cần Angular nên không dựng được trong node):
//   (1) API: đúng năm lời gọi của api.yaml, không còn đường danh sách / hộp / hàng loạt / Excel;
//   (2) không mất chữ đang gõ: hỏi trước khi đổi nhóm / loại phòng / bảng / rời trang; nạp lại giữ bảng không đổi;
//   (3) ghi an toàn: lưu cả bảng kèm mốc phiên bản, xoá bảng phải hỏi, ERR-STATE nạp lại, đổi khách sạn bỏ dữ liệu cũ (A-142, lessons #25), quyền fail-closed và quyền Xoá;
//   (4) lưới: gõ một ô tự điền ô TRỐNG cùng mốc (R-04-02-16), giá bất thường / bật thay bảng khác phải hỏi;
//   (5) i18n: mọi khoá `ticket-price-for-hour.*` mà mã dùng đều có ở vi.json, vi / en cùng bộ khoá lá.
//   Giới hạn nói thẳng: kiểm CHUỖI, không dựng component; hình và thao tác trên trình duyệt kiểm bằng ảnh chụp, không kiểm ở đây.
//   Đột biến thử trên BẢN SAO (không sửa mã thật): đặt `HOUR_WIRING_DIR` (thư mục module) và `HOUR_WIRING_ROUTES` (main.routes.ts) trỏ tới bản sao đã bị phá.
//   Chạy: `node --test scripts/tests/ticket-price-for-hour-wiring.test.mjs`.
// =============================================================================

import test from 'node:test';
import assert from 'node:assert/strict';
import { existsSync, readFileSync } from 'node:fs';
import { join } from 'node:path';
import { APP } from './_ts-loader.mjs';

const DIR = process.env.HOUR_WIRING_DIR || join(APP, 'features', 'main', 'ticket-price-for-hour');
const ROUTES_FILE = process.env.HOUR_WIRING_ROUTES || join(APP, 'features', 'main', 'main.routes.ts');
// Bỏ chú thích khối, chú thích dòng và `<!-- -->` để chỉ soi MÃ.
const code = (text) => text.replace(/<!--[\s\S]*?-->/g, '').replace(/\/\*[\s\S]*?\*\//g, '').replace(/^\s*\/\/.*$/gm, '').replace(/\s\/\/.*$/gm, '');
const read = (...p) => code(readFileSync(join(DIR, ...p), 'utf8').replace(/\r\n/g, '\n'));
const bodyOf = (text, signature) => new RegExp(`${signature}[\\s\\S]*?\\n  \\}`).exec(text)?.[0] ?? '';

const page = read('ticket-price-for-hour.component.ts');
const pageHtml = read('ticket-price-for-hour.component.html');
const service = read('ticket-price-for-hour.service.ts');
const board = read('parts', 'tpfh-price-board.component.ts');
const boardHtml = read('parts', 'tpfh-price-board.component.html');
const fields = read('parts', 'tpfh-setting-fields.component.ts');
const fieldsHtml = read('parts', 'tpfh-setting-fields.component.html');
const roomHtml = read('parts', 'tpfh-room-list.component.html');
const setting = read('setting', 'ticket-price-for-hour-setting.component.ts');
const settingHtml = read('setting', 'ticket-price-for-hour-setting.component.html');
const routes = code(readFileSync(ROUTES_FILE, 'utf8').replace(/\r\n/g, '\n'));

test('api.yaml: đúng năm lời gọi — GetBoard, SaveTable, DeleteTable, GetSetting, SaveSetting; không còn đường danh sách / hộp / hàng loạt / Excel', () => {
  const called = [...service.matchAll(/this\.url \+ '\/([A-Za-z]+)'/g)].map((m) => m[1]).sort();
  assert.deepEqual(called, ['DeleteTable', 'GetBoard', 'GetSetting', 'SaveSetting', 'SaveTable']);
  assert.doesNotMatch(service, /SearchPaged|Batch|Export|Import|TicketPriceForHourItem\/|GetById/);
  assert.match(service, /this\.url \+ '\/GetBoard', this\.appCommon\.getHeaders\(partnerGroupId \? \{ partnerGroupId \} : \{\}\)/);
  assert.match(service, /this\.http\.post<[^>]*>>\(this\.url \+ '\/SaveTable', command\)/);
  assert.match(service, /this\.http\.post<[^>]*>>\(this\.url \+ '\/DeleteTable', command\)/);
  for (const gone of ['edit', 'item', 'item-edit']) assert.equal(existsSync(join(DIR, gone)), false, `thư mục ${gone} phải đã gỡ`);
});

test('Rời khi còn giá chưa lưu: route hỏi bằng guard của lõi; đóng / tải lại tab cũng hỏi; đổi nhóm / loại phòng / bảng hỏi trước', () => {
  const route = /path: 'ticket-price-for-hour',[\s\S]*?\n  \}/.exec(routes)?.[0] ?? '';
  assert.match(route, /canDeactivate: \[unsavedChangesGuard\]/);
  assert.match(page, /private readonly stopUnloadWarning = warnBeforeUnload\(this\);/);
  assert.match(bodyOf(page, 'hasUnsavedChanges\\(\\): boolean \\{'), /this\.canEdit && !!this\.board\(\)\?\.hasTypedChanges/);
  assert.match(page, /return !this\.hasUnsavedChanges\(\) \|\| firstValueFrom\(confirmDiscard\(this\.dialog, this\.translate\)\);/);
  assert.match(bodyOf(page, 'async selectRoom\\(id: number\\)'), /!\(await this\.canLeave\(\)\)\) return;/);
  assert.match(bodyOf(page, 'async pickTable\\(id: number\\)'), /!\(await this\.canLeave\(\)\)\) return;/);
  assert.match(bodyOf(page, 'async addTable\\(\\)'), /if \(await this\.canLeave\(\)\) this\.createTable\(\);/);
  assert.match(bodyOf(page, 'private async pickGroup\\('), /if \(!\(await this\.canLeave\(\)\)\) \{\s*this\.filterForm\.setValue\(\{ partnerGroupId: this\.groupId \}, \{ emitEvent: false \}\);/);
  assert.match(board, /get hasTypedChanges\(\): boolean \{ return this\.isNew \? this\.draftEdited : this\.dirty; \}/);
});

test('Nạp: vẽ bản chụp của ĐÚNG chủ rồi đọc lại; lượt cũ bị bỏ; bảng không đổi giữ nguyên; đang hiện dữ liệu cũ thì khoá (inert)', () => {
  const load = bodyOf(page, 'async load\\(groupId');
  assert.match(load, /const turn = \+\+this\.turn;/);
  assert.match(load, /const saved = this\.snapshot\.read\(this\.owner\);/);
  assert.match(load, /if \(turn !== this\.turn\) return;/);
  assert.match(load, /this\.snapshot\.save\(this\.owner, dto\);/);
  assert.match(load, /finalize\(\(\) => resolve\(null\)\)/, 'lượt bị huỷ vẫn kết thúc lời hứa (nơi đang chờ không treo)');
  assert.match(page, /return `\$\{this\.roleContext\.accountInfo\?\.id\}\|\$\{this\.roleContext\.currentDepartment\}\|\$\{this\.roleContext\.currentRoleCodePath\}`;/);
  assert.match(bodyOf(page, 'private apply\\('), /keepUnchanged\(this\.boardData\.tables, dto\.tables\)/);
  assert.match(pageHtml, /\[attr\.inert\]="frozen \|\| saving \? '' : null"/);
});

test('Ghi: lưu cả bảng qua savePayload; xoá bảng PHẢI hỏi và kèm mốc phiên bản; thành công đọc lại; ERR-STATE bỏ bảng nháp rồi đọc lại; lỗi khác giữ ô đang gõ', () => {
  assert.match(bodyOf(page, 'async saveTable\\('), /if \(!table \|\| this\.saving \|\| !this\.canEdit\) return;\s*const command = savePayload\(table, value\);\s*await this\.send\(\s*this\.service\.saveTable\(command\),/);
  const remove = bodyOf(page, 'async removeTable\\(\\)');
  assert.match(remove, /if \(!this\.canDelete\) return;/);
  assert.ok(remove.indexOf('ConfirmationDialogComponent') < remove.indexOf('this.service.deleteTable'), 'hỏi trước khi xoá');
  assert.match(remove, /if \(!\(await firstValueFrom\(ref\.afterClosed\(\)\)\) \|\| department !== this\.department\) return;/);
  assert.match(remove, /this\.service\.deleteTable\(\{ id: table\.id, expectedUpdatedDate: editStamp\(table\) \}\)/);
  const write = bodyOf(page, 'private async send\\(');
  assert.match(write, /if \(department !== this\.department \|\| this\.pageDestroyRef\.destroyed\) return;/);
  assert.match(write, /if \(isStaleReply\(outcome\)\) \{\s*this\.draft = null;\s*await this\.load\(\);/);
  assert.match(write, /finally \{\s*this\.saving = false;/);
  assert.match(bodyOf(page, 'private putTable\\('), /saved\.partnerGroupId !== this\.boardData\.partnerGroupId\) return;[\s\S]*withSaved\(this\.boardData\.tables, saved\)/);
});

test('Đang ghi thì khoá cả ô chọn nhóm lẫn hai cột, không chuyển bảng được; lệnh tạo mất phản hồi thì đọc lại và nhận bảng đã ghi', () => {
  assert.match(pageHtml, /class="g-cluster tps__filter" \[attr\.inert\]="saving \? '' : null"/);
  assert.match(bodyOf(page, 'private async canLeave\\(\\)'), /if \(this\.saving\) return false;/);
  assert.match(bodyOf(page, 'async saveTable\\('), /table\.id \? undefined : \(\) => this\.adoptLanded\(command\)/);
  assert.match(bodyOf(page, 'private async adoptLanded\\('), /sameTiers\(t\.items, command\.items\)/);
  assert.match(bodyOf(page, 'private afterSend\\('), /this\.cdr\.detectChanges\(\);[\s\S]*role="tab"\]\[aria-selected="true"/);
  assert.match(bodyOf(page, 'private async send\\('), /await lost\?\.\(\);/);
});

test('Không mất giá trong im lặng: tên sai thì mở ô tên; đọc nhóm lỗi giữ bảng nháp; bị người khác sửa thì báo; cửa sổ mất tiêu điểm không tự điền; thêm lại mốc bật lại công tắc; ô nhóm bắt buộc', () => {
  assert.match(bodyOf(board, 'async submit\\(\\): Promise<void> \\{'), /if \(this\.form\.controls\.name\.invalid\) this\.renaming = true;/);
  assert.match(boardHtml, /\(keydown\.enter\)="renaming = form\.controls\.name\.invalid"/);
  assert.doesNotMatch(bodyOf(page, 'private async pickGroup\\('), /this\.draft = null;/);
  assert.match(bodyOf(page, 'private async reloadKeepingEdits\\('), /if \(editing && this\.current !== editing\) this\.gSnack\.warn/);
  assert.match(bodyOf(board, 'onBlur\\(event: FocusEvent'), /ownerDocument\.activeElement === event\.target\) return;/);
  assert.match(bodyOf(board, 'addTier\\(\\): void \\{'), /if \(this\.restoreActive\)/);
  assert.match(bodyOf(board, 'removeTier\\(row: TpfhTierRow\\): void \\{'), /!this\.rows\.length && active\.value/);
  assert.doesNotMatch(bodyOf(board, 'private refresh\\(\\): void \\{'), /active\.setValue/);   // bảng đọc lên không mốc: giữ cờ của máy chủ
  assert.match(page, /partnerGroupId: new FormControl<number \| null>\(null, Validators\.required\)/);
  assert.match(page, /getControlOptionsByName\(this\.filterForm, 'partnerGroupId'\)/);
});

test('Mượt (dev 2026-12-13): hai đầu thẻ cao cố định; đọc nhanh không mờ; vừa lưu xong không dựng lại lưới; khung chờ đúng hai cột', () => {
  assert.match(board, /if \(!this\.adopt\(changes\['table'\]\.previousValue\)\) this\.load\(\);/);
  assert.match(read('parts', 'tpfh-price-board.component.scss'), /\.tpfh__title \{[^}]*min-block-size: 2rem/);
  assert.match(read('parts', 'tpfh-room-list.component.scss'), /\.tpfh-rail__title \{[^}]*min-block-size: 2rem/);
  assert.match(read('ticket-price-for-hour.component.scss'), /\.tps__split--frozen \{[^}]*transition: opacity[^;]*400ms/);
  assert.match(pageHtml, /g-split__aside"><g-skeleton/);
});

test('Bố cục (dev 2026-12-13): tab dọc loại phòng kiểu Folio, ô nhóm đối tác nằm trong cột; bảng viền mảnh, đầu bảng tô màu', () => {
  assert.match(roomHtml, /role="tablist" aria-orientation="vertical"/);
  assert.match(roomHtml, /role="tab"[\s\S]*\[attr\.aria-selected\]/);
  assert.match(roomHtml, /<ng-content \/>/);
  assert.match(pageHtml, /<app-tpfh-room-list[^>]*>[\s\S]*tps__filter[\s\S]*<\/app-tpfh-room-list>/);
  const boardScss = read('parts', 'tpfh-price-board.component.scss');
  assert.match(boardScss, /border-inline-start: 1px solid var\(--g-color-outline-variant\)/);
  assert.match(boardScss, /--tpfh-head: color-mix/);
});

test('Ô sai trong lưới hẹp: bỏ biểu tượng + hộp lỗi của lõi (đè số, đè lưới), câu lỗi đọc ở chân thẻ kèm thứ và mốc; không đếm là ô chưa nhập', () => {
  const boardScss = read('parts', 'tpfh-price-board.component.scss');
  assert.match(boardScss, /mat-form-field-invalid \.mat-mdc-form-field-flex::after \{ content: none; \}/);
  assert.match(boardScss, /mat-form-field-invalid \.mat-mdc-form-field-subscript-wrapper \{ display: none; \}/);
  assert.match(boardHtml, /@else if \(problem\) \{[\s\S]*board\.state\.priceError[\s\S]*board\.state\.hourError/);
  assert.match(board, /if \(wrong\) problem \?\?= \{ day,[^\n]*\n\s*else if \(value === null\) empty\+\+;/);
  for (const lang of ['vi', 'en']) {
    const state = JSON.parse(read('i18n', `${lang}.json`))['ticket-price-for-hour'].board.state;
    assert.match(state.priceError, /\{\{day\}\}[\s\S]*\{\{hour\}\}[\s\S]*\{\{message\}\}/);
    assert.match(state.hourError, /\{\{hour\}\}[\s\S]*\{\{message\}\}/);
  }
});

test('Tab loại phòng (dev 2026-12-14): chỉ hiện TÊN, trạng thái giá là biểu tượng kèm chú giải + aria-label, không còn dòng chữ thứ hai', () => {
  assert.doesNotMatch(roomHtml, /tpfh-tab__l2|>bed</);
  assert.match(roomHtml, /role="img" aria-hidden="false" \[attr\.aria-label\]="statusText" \[matTooltip\]="statusText">\{\{ statusIcon\[room\.status\] \}\}<\/mat-icon>/);
  assert.match(roomHtml, /\[matTooltip\]="stoppedText">block<\/mat-icon>/);
  const roomTs = read('parts', 'tpfh-room-list.component.ts');
  for (const status of ['ok', 'off', 'none', 'gap', 'noTier']) assert.match(roomTs, new RegExp(`STATUS_ICON[\\s\\S]*?\\n  ${status}: '[a-z_]+'`));
});

test('Cột giờ vừa đủ + màn hẹp (dev 2026-12-14): chỉ cột giờ và cột bỏ mốc có bề rộng, bảy cột giá chia đều; ≤1100px tab phòng thành hàng ngang, khối phòng không chia đôi chiều cao', () => {
  assert.match(board, /board\.hourCol', width: '84px' \}/);
  assert.doesNotMatch(board, /width: '92px'/);
  assert.match(read('parts', 'tpfh-price-board.component.scss'), /\.g-table-lite \{ min-inline-size: 764px; \}/);
  assert.match(read('parts', 'tpfh-room-list.component.scss'), /@media \(max-width: 1100px\)[\s\S]*flex-direction: row; flex-wrap: wrap/);
  assert.match(read('ticket-price-for-hour.component.scss'), /grid-template-rows: max-content minmax\(24rem, 1fr\)/);
});

test('Review độc lập 2026-12-14: đọc lại đúng nhóm của bản chụp; chữ «Đang cập nhật» không chiếm chỗ; rời ô giờ thì câu lỗi ra; trả bàn phím không cuộn màn', () => {
  assert.match(bodyOf(page, 'async load\\('), /getBoard\(groupId \?\? this\.groupId\)/);
  assert.match(pageHtml, /<span class="g-sr-only" role="status">\{\{ updating && frozen/);
  assert.match(boardHtml, /\(focusout\)="onHourBlur\(\)"/);
  assert.match(boardHtml, /board\.state\.hourEmpty/);
  assert.match(bodyOf(page, 'private afterSend\\('), /focus\(\{ preventScroll: true \}\)/);
  assert.match(read('parts', 'tpfh-room-list.component.scss'), /max-height: 160px;/);
  assert.match(board, /\(this\.isNew \|\| !shown\.isActive\)/);
});

test('A-142 · đổi khách sạn khi trang đang mở: chỉ khi khách sạn THẬT đổi — tăng lượt, bỏ dữ liệu / bảng nháp / lựa chọn, đọc lại', () => {
  const change = bodyOf(page, 'protected override onContextChanged\\(change: ContextChange\\): void \\{');
  assert.match(change, /if \(change\.kind !== 'account' \|\| sameHotel\(this\.department, this\.roleContext\.currentDepartment\)\) return;/);
  for (const reset of [/this\.turn\+\+;/, /this\.boardData = null;/, /this\.draft = null;/, /this\.groupId = null;/, /this\.roomId = null;/, /void this\.load\(null\)/]) assert.match(change, reset);
});

test('Quyền fail-closed (RD-75): Index / Edit / Delete; không có quyền xem thì không gọi API; nút xoá mốc / xoá bảng theo quyền Delete', () => {
  assert.match(page, /if \(declared\) for \(const a of \['Index', 'Edit', 'Delete'\]\) this\.roleKey\[a\] \?\?= `__no-role-\$\{a\}__`;/);
  assert.match(page, /if \(this\.canView\) void this\.load\(null\);/);
  assert.match(pageHtml, /\[canEdit\]="canEdit" \[canDelete\]="canDelete" \[canHistory\]="canHistory"/);
  assert.match(boardHtml, /@if \(canEdit\(\) && \(row\.tierId === 0 \|\| canDelete\(\)\)\) \{/);
  assert.match(boardHtml, /@if \(canDelete\(\)\) \{\s*<button mat-menu-item type="button" \[disabled\]="isNew \|\| saving\(\)" \(click\)="removeTable\.emit\(\)">/);
});

test('R-04-02-16 (dev đổi 2026-12-13): rời một ô giá vừa gõ ⇒ chỉ điền các ô CÒN TRỐNG cùng mốc, ô đã có giá không bị đè', () => {
  const blur = bodyOf(board, 'onBlur\\(event: FocusEvent, row: TpfhTierRow, day: HourBoardDay\\): void \\{');
  assert.match(blur, /if \(value === null \|\| source\.invalid \|\| value === this\.focusValue\) return;/);
  assert.match(blur, /if \(other !== day && control\.value === null && !control\.errors\?\.\['moneyInput'\]\) control\.setValue\(value\);/);
  assert.match(boardHtml, /\(focusout\)="onBlur\(\$event, row, day\)"/);
});

test('R-04-02-11: sắp bật bảng thì ĐỌC LẠI rồi mới hỏi; không đọc được hoặc đã sang bảng khác thì không lưu; bản đọc lại không áp lên màn', () => {
  const submit = bodyOf(board, 'async submit\\(\\): Promise<void> \\{');
  assert.match(submit, /if \(save\.isActive && \(this\.isNew \|\| !shown\.isActive\)\) \{/);
  const read = submit.indexOf('await this.readRival()(shown)');
  assert.ok(read > 0 && read < submit.indexOf('this.confirmActivate(') && read < submit.indexOf('this.saveTable.emit'));
  assert.match(submit, /if \(rival === undefined \|\| this\.table\(\) !== shown \|\| this\.destroyRef\.destroyed\) return;/);
  const reread = /readonly readRival = async[\s\S]*?\n  \};/.exec(page)?.[0] ?? '';
  assert.match(reread, /this\.service\.getBoard\(shown\.partnerGroupId\)/);
  assert.match(reread, /return activeRival\(dto\.tables, shown\);/);
  assert.doesNotMatch(reread, /this\.(apply|load|sync|snapshot)\b/);
  assert.match(pageHtml, /\[readRival\]="readRival"/);
});

test('R-04-02-18 / 10 / 11: giá bất thường và «bật thay bảng đang áp dụng» hỏi TRƯỚC khi phát lệnh lưu; không còn mốc thì công tắc khoá', () => {
  const submit = bodyOf(board, 'async submit\\(\\): Promise<void> \\{');
  assert.ok(submit.indexOf('confirmAbnormal') > 0 && submit.indexOf('confirmAbnormal') < submit.indexOf('this.saveTable.emit'));
  assert.ok(submit.indexOf('confirmActivate') > 0 && submit.indexOf('confirmActivate') < submit.indexOf('this.saveTable.emit'));
  assert.match(submit, /if \(this\.form\.invalid\) \{[^}]*this\.form\.markAllAsTouched\(\);/);
  assert.match(board, /const locked = !this\.canEdit\(\) \|\| !this\.rows\.length;/);
  assert.match(board, /if \(this\.isFull\) return;/);
});

test('Hộp «Cách tính giờ»: hai ô ở khối dùng chung; lưu kèm hotelId + mốc; đổi khách sạn thì chặn; chân hộp nhảy tới ô lỗi', () => {
  assert.match(settingHtml, /<app-tpfh-setting-fields \[form\]="form" \/>/);
  assert.match(settingHtml, /<g-dialog-footer[^>]*\[jumpToInvalid\]="true"/);
  assert.match(fieldsHtml, /<ct-radio-group \[options\]="modeOptions" \[dataSource\]="modes"/);
  assert.match(fieldsHtml, /\[options\]="toDayOptions" prefixIcon="timer"/);
  assert.match(fields, /HOUR_MODE_LARGEST \? 'ticket-price-for-hour\.board\.setting\.exampleLower' : 'ticket-price-for-hour\.board\.setting\.exampleHigher'/);
  assert.match(setting, /if \(this\.hotelChanged\) return this\.hotelChangedResult\(\);/);
  assert.match(setting, /this\.service\.saveSetting\(buildSettingSaveBody\(this\.form\.getRawValue\(\), this\.data\?\.dto\)\)/);
  assert.match(bodyOf(page, 'openSetting\\(\\): void \\{'), /this\.openEditDialogAny\(TicketPriceHourSettingComponent, \{\}, 'dialog-md',/);
});

test('Trang không tự viết thông báo lỗi ô / không control Material thô cho nhập liệu', () => {
  for (const html of [pageHtml, boardHtml, fieldsHtml, roomHtml, settingHtml]) assert.doesNotMatch(html, /<mat-error|<mat-form-field|<input[\s>]|<mat-slide-toggle/);
});

/** Danh sách khoá lá của đối tượng i18n (đường dẫn chấm), đã sắp. */
const leaves = (node, path = []) => Object.entries(node).flatMap(([k, v]) => (v && typeof v === 'object' ? leaves(v, [...path, k]) : [[...path, k].join('.')])).sort();
const i18n = (lang) => JSON.parse(readFileSync(join(DIR, 'i18n', `${lang}.json`), 'utf8'))['ticket-price-for-hour'];

test('i18n: vi / en cùng bộ khoá; mọi khoá mã dùng (kể cả khoá ghép theo thứ / trạng thái / cách tính) đều có ở vi.json', () => {
  const vi = i18n('vi');
  assert.deepEqual(leaves(i18n('en')), leaves(vi));
  const known = new Set(leaves(vi));
  const used = new Set();
  const sources = [page, pageHtml, board, boardHtml, fields, fieldsHtml, roomHtml, setting, settingHtml, read('ticket-price-for-hour.util.ts')];
  for (const text of sources) for (const m of text.matchAll(/['"`]ticket-price-for-hour\.([A-Za-z0-9_.-]+[A-Za-z0-9])['"`]/g)) used.add(m[1]);
  for (const day of ['Monday', 'Tuesday', 'Wednesday', 'Thursday', 'Friday', 'Saturday', 'Sunday']) used.add(`price${day}`);
  for (const status of ['ok', 'gap', 'noTier', 'off', 'none']) used.add(`board.status.${status}`);
  for (const key of ['grace', 'upTo', 'over', 'between', 'all']) used.add(`board.range.${key}`);
  for (const key of ['keep', 'keepThenDay', 'day']) used.add(`board.beyond.${key}`);
  for (const key of ['title', 'helpTitle', 'helpBody']) used.add(key);
  const missing = [...used].filter((key) => !known.has(key));
  assert.deepEqual(missing, []);
});

test('A-142 · i18n: hotelChanged cùng câu vi / en với floor (một nghĩa — một câu)', () => {
  const floor = (lang) => JSON.parse(readFileSync(join(APP, 'features', 'main', 'floor', 'i18n', lang + '.json'), 'utf8')).floor.hotelChanged;
  for (const lang of ['vi', 'en']) assert.equal(i18n(lang).hotelChanged, floor(lang), lang);
});
