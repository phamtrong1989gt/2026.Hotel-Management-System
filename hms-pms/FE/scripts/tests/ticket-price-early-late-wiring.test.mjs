// =============================================================================
// ticket-price-early-late-wiring.test.mjs — canh NỐI DÂY của trang «Phụ phí đến sớm và về muộn» (đọc mã nguồn bằng chuỗi — component cần Angular nên không dựng được trong node):
//   (1) API: đúng ba lời gọi của api.yaml, không còn đường danh sách / hộp / hàng loạt / Excel, không còn bản mẫu;
//   (2) không mất chữ đang gõ: hỏi trước khi đổi nhóm / loại phòng / bảng / rời trang; nạp lại giữ bảng không đổi;
//   (3) ghi an toàn: lưu cả bảng kèm mốc phiên bản, xoá bảng phải hỏi, ERR-STATE nạp lại, đổi khách sạn bỏ dữ liệu cũ (lessons #25), quyền fail-closed và quyền Xoá;
//   (4) lưới: hai phần «Đến sớm» / «Về muộn», gõ một ô tự điền ô TRỐNG cùng mốc, giá bất thường / bật thay bảng khác phải hỏi;
//   (5) i18n: mọi khoá `ticket-price-early-late.*` mà mã dùng đều có ở vi.json, vi / en cùng bộ khoá lá.
//   Giới hạn nói thẳng: kiểm CHUỖI, không dựng component; hình và thao tác trên trình duyệt kiểm bằng ảnh chụp, không kiểm ở đây.
//   Đột biến thử trên BẢN SAO (không sửa mã thật): đặt `EAL_WIRING_DIR` (thư mục module) và `EAL_WIRING_ROUTES` (main.routes.ts) trỏ tới bản sao đã bị phá.
//   Chạy: `node --test scripts/tests/ticket-price-early-late-wiring.test.mjs`.
// =============================================================================

import test from 'node:test';
import assert from 'node:assert/strict';
import { existsSync, readFileSync } from 'node:fs';
import { join } from 'node:path';
import { APP } from './_ts-loader.mjs';

const DIR = process.env.EAL_WIRING_DIR || join(APP, 'features', 'main', 'ticket-price-early-late');
const ROUTES_FILE = process.env.EAL_WIRING_ROUTES || join(APP, 'features', 'main', 'main.routes.ts');
// Bỏ chú thích khối, chú thích dòng và `<!-- -->` để chỉ soi MÃ.
const code = (text) => text.replace(/<!--[\s\S]*?-->/g, '').replace(/\/\*[\s\S]*?\*\//g, '').replace(/^\s*\/\/.*$/gm, '').replace(/\s\/\/.*$/gm, '');
const read = (...p) => code(readFileSync(join(DIR, ...p), 'utf8').replace(/\r\n/g, '\n'));
const bodyOf = (text, signature) => new RegExp(`${signature}[\\s\\S]*?\\n  \\}`).exec(text)?.[0] ?? '';

const page = read('ticket-price-early-late.component.ts');
const pageHtml = read('ticket-price-early-late.component.html');
const service = read('ticket-price-early-late.service.ts');
const board = read('parts', 'tpel-price-board.component.ts');
const boardHtml = read('parts', 'tpel-price-board.component.html');
const boardScss = read('parts', 'tpel-price-board.component.scss');
const roomHtml = read('parts', 'tpel-room-list.component.html');
const routes = code(readFileSync(ROUTES_FILE, 'utf8').replace(/\r\n/g, '\n'));

test('route đúng RouterLink của SSO, tải đúng component; bản mẫu ở features/sample đã gỡ', () => {
  assert.match(routes, /path: 'ticket-price-early-late',\s*loadComponent: \(\) => import\('\.\/ticket-price-early-late\/ticket-price-early-late\.component'\)\.then\(c => c\.TicketPriceEarlyLateComponent\)/);
  assert.match(page, /override moduleName = 'TicketPriceEarlyLate';/);
  assert.match(service, /serverAPI \+ '\/api\/main\/TicketPriceEarlyLate'\)/);
  assert.equal(existsSync(join(APP, 'features', 'sample', 'ticket-price-early-late')), false, 'bản mẫu đã chuyển thành màn thật');
  assert.doesNotMatch(readFileSync(join(APP, 'features', 'sample', 'sample.routes.ts'), 'utf8'), /ticket-price-early-late/);
});

test('api.yaml: đúng ba lời gọi — GetBoard, SaveTable, DeleteTable; không còn đường danh sách / hộp / hàng loạt / Excel', () => {
  const called = [...service.matchAll(/this\.url \+ '\/([A-Za-z]+)'/g)].map((m) => m[1]).sort();
  assert.deepEqual(called, ['DeleteTable', 'GetBoard', 'SaveTable']);
  assert.doesNotMatch(service, /SearchPaged|Batch|Export|Import|TicketPriceEarlyLateItem\/|GetById/);
  assert.match(service, /this\.url \+ '\/GetBoard', this\.appCommon\.getHeaders\(partnerGroupId \? \{ partnerGroupId \} : \{\}\)/);
  assert.match(service, /this\.http\.post<[^>]*>>\(this\.url \+ '\/SaveTable', command\)/);
  assert.match(service, /this\.http\.post<[^>]*>>\(this\.url \+ '\/DeleteTable', command\)/);
  for (const gone of ['edit', 'item', 'item-edit']) assert.equal(existsSync(join(DIR, gone)), false, `thư mục ${gone} phải đã gỡ`);
});

test('Rời khi còn giá chưa lưu: route hỏi bằng guard của lõi; đóng / tải lại tab cũng hỏi; đổi nhóm / loại phòng / bảng hỏi trước', () => {
  const route = /path: 'ticket-price-early-late',[\s\S]*?\n  \}/.exec(routes)?.[0] ?? '';
  assert.match(route, /canDeactivate: \[unsavedChangesGuard\]/);
  assert.match(page, /private readonly stopUnloadWarning = warnBeforeUnload\(this\);/);
  assert.match(bodyOf(page, 'hasUnsavedChanges\\(\\): boolean \\{'), /this\.canEdit && !!this\.board\(\)\?\.hasTypedChanges/);
  assert.match(page, /return !this\.hasUnsavedChanges\(\) \|\| firstValueFrom\(confirmDiscard\(this\.dialog, this\.translate\)\);/);
  assert.match(bodyOf(page, 'async selectRoom\\(id: number\\)'), /!\(await this\.canLeave\(\)\)\) return;/);
  assert.match(bodyOf(page, 'async pickTable\\(id: number\\)'), /!\(await this\.canLeave\(\)\)\) return;/);
  assert.match(bodyOf(page, 'async addTable\\(\\)'), /if \(await this\.canLeave\(\)\) this\.createTable\(\);/);
  assert.match(bodyOf(page, 'private async pickGroup\\('), /if \(!\(await this\.canLeave\(\)\)\) \{\s*this\.filterForm\.setValue\(\{ partnerGroupId: this\.groupId \}, \{ emitEvent: false \}\);/);
  assert.match(board, /get hasTypedChanges\(\): boolean \{ return this\.isNew \? this\.draftEdited : this\.dirty; \}/);
  assert.match(board, /this\.draftEdited = !!table && table\.id === 0 && !sameAsShown\(/, 'bảng mới: đổi giờ / tên cũng tính là đã gõ');
});

test('Nạp: vẽ bản chụp của ĐÚNG chủ rồi đọc lại; lượt cũ bị bỏ; bảng không đổi giữ nguyên; đang hiện dữ liệu cũ thì khoá (inert)', () => {
  const load = bodyOf(page, 'async load\\(groupId');
  assert.match(load, /const turn = \+\+this\.turn;/);
  assert.match(load, /const saved = this\.snapshot\.read\(this\.owner\);/);
  assert.match(load, /if \(turn !== this\.turn\) return;/);
  assert.match(load, /this\.snapshot\.save\(this\.owner, dto\);/);
  assert.match(load, /getBoard\(groupId \?\? this\.groupId\)/, 'bản chụp của nhóm nào thì đọc lại đúng nhóm đó');
  assert.match(load, /finalize\(\(\) => resolve\(null\)\)/, 'lượt bị huỷ vẫn kết thúc lời hứa (nơi đang chờ không treo)');
  assert.match(page, /return `\$\{this\.roleContext\.accountInfo\?\.id\}\|\$\{this\.roleContext\.currentDepartment\}\|\$\{this\.roleContext\.currentRoleCodePath\}`;/);
  assert.match(bodyOf(page, 'private apply\\('), /keepUnchanged\(this\.tables, next\)/);
  assert.match(pageHtml, /\[attr\.inert\]="frozen \|\| saving \? '' : null"/);
  assert.match(pageHtml, /\[locked\]="frozen \|\| saving"/);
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
  assert.match(bodyOf(page, 'private putTable\\('), /saved\.partnerGroupId !== this\.boardData\.partnerGroupId\) return;[\s\S]*withSaved\(this\.tables, viewOf\(saved\)\)/);
});

test('Đang ghi thì khoá cả ô chọn nhóm lẫn hai cột, không chuyển bảng được; lệnh tạo mất phản hồi thì đọc lại và nhận bảng đã ghi', () => {
  assert.match(pageHtml, /class="g-cluster tpl__filter" \[attr\.inert\]="saving \? '' : null"/);
  assert.match(bodyOf(page, 'private async canLeave\\(\\)'), /if \(this\.saving\) return false;/);
  assert.match(bodyOf(page, 'async saveTable\\('), /table\.id \? undefined : \(\) => this\.adoptLanded\(command\)/);
  assert.match(bodyOf(page, 'private async adoptLanded\\('), /sameTiers\(t, command\.items\)/);
  assert.match(bodyOf(page, 'private afterSend\\('), /this\.cdr\.detectChanges\(\);[\s\S]*role="tab"\]\[aria-selected="true"/);
  assert.match(bodyOf(page, 'private async send\\('), /await lost\?\.\(\);/);
});

test('Không mất giá trong im lặng: tên sai thì mở ô tên; thêm lại mốc bật lại công tắc; cửa sổ mất tiêu điểm không tự điền; vừa lưu xong không dựng lại lưới; ô nhóm bắt buộc', () => {
  assert.match(bodyOf(board, 'async submit\\(\\): Promise<void> \\{'), /if \(this\.form\.controls\.name\.invalid\) this\.renaming = true;/);
  assert.match(boardHtml, /\(keydown\.enter\)="renaming = form\.controls\.name\.invalid"/);
  assert.doesNotMatch(bodyOf(page, 'private async pickGroup\\('), /this\.draft = null;/);
  assert.match(bodyOf(board, 'onBlur\\(event: FocusEvent'), /ownerDocument\.activeElement === event\.target\) return;/);
  assert.match(bodyOf(board, 'addTier\\(phase: TpelPhase\\): void \\{'), /if \(this\.restoreActive\)/);
  assert.match(bodyOf(board, 'removeTier\\(row: TpelTierRow\\): void \\{'), /!this\.tierTotal && active\.value/);
  assert.doesNotMatch(bodyOf(board, 'private refresh\\(\\): void \\{'), /active\.setValue/);   // bảng đọc lên không mốc: giữ cờ của máy chủ
  assert.match(board, /if \(!this\.adopt\(changes\['table'\]\.previousValue\)\) this\.load\(\);/);
  assert.match(page, /partnerGroupId: new FormControl<number \| null>\(null, Validators\.required\)/);
  assert.match(page, /getControlOptionsByName\(this\.filterForm, 'partnerGroupId'\)/);
});

test('R-04-03-14 / 27: một lưới hai phần «Đến sớm» / «Về muộn» — mỗi phần một hàng tiêu đề trải hết bề ngang, nút thêm mốc riêng, trần riêng; bỏ mốc đang có đòi quyền Xoá', () => {
  assert.match(bodyOf(board, 'private refresh\\(\\): void \\{'), /for \(const phase of TPEL_PHASES\) \{[\s\S]*kind: 'head'[\s\S]*kind: 'add'/);
  assert.match(board, /row\.kind !== 'tier' && column\.key === 'hour' \? this\.columns\.length : null/);
  assert.match(boardHtml, /board\.phase\.' \+ row\.phase/);
  assert.match(boardHtml, /board\.phaseHint\.' \+ row\.phase/);
  assert.match(boardHtml, /\[disabled\]="isFull\(row\.phase\)" \(click\)="addTier\(row\.phase\)"/);
  assert.match(bodyOf(board, 'addTier\\(phase: TpelPhase\\): void \\{'), /if \(this\.isFull\(phase\)\) return;/);
  assert.match(boardHtml, /@if \(row\.kind === 'tier' && canEdit\(\) && \(row\.tierId === 0 \|\| canDelete\(\)\)\) \{/);
});

test('Ô sai trong lưới hẹp: bỏ biểu tượng + hộp lỗi của lõi (đè số, đè lưới), câu lỗi đọc ở chân thẻ kèm phần, thứ và mốc; không đếm là ô chưa nhập', () => {
  assert.match(boardScss, /mat-form-field-invalid \.mat-mdc-form-field-flex::after \{ content: none; \}/);
  assert.match(boardScss, /mat-form-field-invalid \.mat-mdc-form-field-subscript-wrapper \{ display: none; \}/);
  // Ô giờ bỏ trống nói thành câu riêng; ô sai khác kèm phần, thứ và mốc.
  assert.match(boardHtml, /@if \(problem && !problem\.day && problem\.hour === ''\) \{[\s\S]*board\.state\.hourEmpty[\s\S]*@else if \(problem\) \{[\s\S]*board\.state\.priceError[\s\S]*board\.state\.hourError/);
  assert.match(boardHtml, /\(focusout\)="onHourBlur\(\)"/);
  assert.match(board, /onHourBlur\(\): void \{ this\.refresh\(\); \}/);
  assert.match(board, /if \(wrong\) problem \?\?= \{ phase, day,[^\n]*\n\s*else if \(value === null\) empty\+\+;/);
  for (const lang of ['vi', 'en']) {
    const state = JSON.parse(read('i18n', `${lang}.json`))['ticket-price-early-late'].board.state;
    assert.match(state.priceError, /\{\{phase\}\}[\s\S]*\{\{day\}\}[\s\S]*\{\{hour\}\}[\s\S]*\{\{message\}\}/);
    assert.match(state.hourError, /\{\{phase\}\}[\s\S]*\{\{hour\}\}[\s\S]*\{\{message\}\}/);
  }
});

test('Bố cục (dev chốt 2026-12-14): hai cột kiểu «Giá theo giờ», tab dọc loại phòng, ô nhóm đối tác nằm trong cột; bảng viền mảnh, đầu bảng tô màu; khung chờ đúng hai cột', () => {
  assert.match(roomHtml, /role="tablist" aria-orientation="vertical"/);
  assert.match(roomHtml, /role="tab"[\s\S]*\[attr\.aria-selected\]/);
  assert.match(roomHtml, /<ng-content \/>/);
  assert.match(pageHtml, /<app-tpel-room-list[^>]*>[\s\S]*tpl__filter[\s\S]*<\/app-tpel-room-list>/);
  assert.match(boardScss, /border-inline-start: 1px solid var\(--g-color-outline-variant\)/);
  assert.match(boardScss, /--tpel-head: color-mix/);
  assert.match(pageHtml, /g-split__aside"><g-skeleton/);
});

test('Đồng bộ giao diện với «Giá theo giờ» (dev 2026-12-14): tab chỉ tên + biểu tượng, màn hẹp thành hàng nút, cột giờ 84px, «Đang cập nhật» không đẩy bố cục, chân thẻ một dòng', () => {
  const hour = (...p) => code(readFileSync(join(APP, 'features', 'main', 'ticket-price-for-hour', ...p), 'utf8').replace(/\r\n/g, '\n'));
  const roomTs = read('parts', 'tpel-room-list.component.ts');
  const roomScss = read('parts', 'tpel-room-list.component.scss');
  const pageScss = read('ticket-price-early-late.component.scss');

  // Cột trái: cùng một khuôn SCSS với màn giá theo giờ (chỉ khác tiền tố lớp) ⇒ sửa một bên mà quên bên kia thì đỏ.
  assert.equal(roomScss.replace(/tpel-/g, 'tp-').replace(/\s+/g, ' ').trim(), hour('parts', 'tpfh-room-list.component.scss').replace(/tpfh-/g, 'tp-').replace(/\s+/g, ' ').trim());
  assert.match(roomHtml, /class="tpel-tab__icon" \[class\]="statusTone\[room\.status\]" role="img" aria-hidden="false" \[attr\.aria-label\]="statusText" \[matTooltip\]="statusText">\{\{ statusIcon\[room\.status\] \}\}/);
  assert.doesNotMatch(roomHtml, /tpel-tab__l2|>bed</);
  for (const icon of ['check_circle', 'pause_circle', 'radio_button_unchecked', 'warning']) assert.match(roomTs, new RegExp(`'${icon}'`));

  assert.match(pageHtml, /<span class="g-sr-only" role="status">\{\{ updating && frozen \? /);
  assert.doesNotMatch(pageScss, /__updating|@keyframes/);
  assert.match(page, /\.focus\(\{ preventScroll: true \}\)/);

  assert.match(board, /key: 'hour', label: 'ticket-price-early-late\.board\.hourCol', width: '84px'/);
  assert.doesNotMatch(board, /width: '92px'|width: '108px'/);
  assert.match(boardScss, /\.g-table-lite \{ min-inline-size: 764px; \}/);
  assert.match(boardScss, /@media \(max-width: 600px\) \{\s*\.tpel__panel > \.g-card__header \{ flex-wrap: wrap; \}/);
  // Khác màn giờ CÓ CHỦ Ý: ghim cột thì hàng tiêu đề phần (ô trải cả bảng) bị bó vào cột đầu.
  assert.match(boardHtml, /\[cellSpan\]="spanRow"/);
  assert.doesNotMatch(boardHtml, /stickyStart|stickyFirstColumn/);
  // Cả hai màn: còn lỗi / còn ô trống thì nhường chỗ cho câu lỗi.
  for (const html of [boardHtml, hour('parts', 'tpfh-price-board.component.html')]) {
    assert.match(html, /@if \(!problem && !hasDuplicateHour && !emptyCount\) \{\s*<span class="g-text--muted">\{\{ 'ticket-price-[a-z-]+\.board\.priceNote'/);
  }
});

test('Đổi khách sạn khi trang đang mở: chỉ khi khách sạn THẬT đổi — tăng lượt, bỏ dữ liệu / bảng nháp / lựa chọn, đọc lại', () => {
  const change = bodyOf(page, 'protected override onContextChanged\\(change: ContextChange\\): void \\{');
  assert.match(change, /if \(change\.kind !== 'account' \|\| sameHotel\(this\.department, this\.roleContext\.currentDepartment\)\) return;/);
  for (const reset of [/this\.turn\+\+;/, /this\.boardData = null;/, /this\.tables = \[\];/, /this\.draft = null;/, /this\.groupId = null;/, /this\.roomId = null;/, /void this\.load\(null\)/]) assert.match(change, reset);
});

test('Quyền fail-closed (RD-75): Index / Edit / Delete; không có quyền xem thì không gọi API; xoá bảng theo quyền Delete', () => {
  assert.match(page, /if \(declared\) for \(const a of \['Index', 'Edit', 'Delete'\]\) this\.roleKey\[a\] \?\?= `__no-role-\$\{a\}__`;/);
  assert.match(page, /if \(this\.canView\) void this\.load\(null\);/);
  assert.match(pageHtml, /\[canEdit\]="canEdit" \[canDelete\]="canDelete" \[canHistory\]="canHistory"/);
  assert.match(boardHtml, /@if \(canDelete\(\)\) \{\s*<button mat-menu-item type="button" \[disabled\]="isNew \|\| saving\(\)" \(click\)="removeTable\.emit\(\)">/);
});

test('Rời một ô giá vừa gõ ⇒ chỉ điền các ô CÒN TRỐNG cùng mốc, ô đã có giá không bị đè', () => {
  const blur = bodyOf(board, 'onBlur\\(event: FocusEvent, row: TpelTierRow, day: TpelDay\\): void \\{');
  assert.match(blur, /if \(value === null \|\| source\.invalid \|\| value === this\.focusValue\) return;/);
  assert.match(blur, /if \(other !== day && control\.value === null && !control\.errors\?\.\['moneyInput'\]\) control\.setValue\(value\);/);
  assert.match(boardHtml, /\(focusout\)="onBlur\(\$event, row, day\)"/);
});

test('R-04-03-19 / 10 / 11: giá bất thường và «bật thay bảng đang áp dụng» hỏi TRƯỚC khi phát lệnh lưu; không còn mốc thì công tắc khoá', () => {
  const submit = bodyOf(board, 'async submit\\(\\): Promise<void> \\{');
  assert.ok(submit.indexOf('confirmAbnormal') > 0 && submit.indexOf('confirmAbnormal') < submit.indexOf('this.saveTable.emit'));
  assert.ok(submit.indexOf('confirmActivate') > 0 && submit.indexOf('confirmActivate') < submit.indexOf('this.saveTable.emit'));
  assert.match(submit, /if \(this\.form\.invalid\) \{[\s\S]*this\.form\.markAllAsTouched\(\);/);
  assert.match(board, /const locked = !this\.canEdit\(\) \|\| \(!this\.tierTotal && !this\.form\.controls\.isActive\.value\);/, 'tắt luôn được');
  assert.match(submit, /if \(save\.isActive && \(this\.isNew \|\| !shown\.isActive\)\) \{/, 'bảng mới bật sẵn vẫn hỏi khi đã có bảng khác áp dụng');
});

test('Trang không tự viết thông báo lỗi ô / không control Material thô cho nhập liệu', () => {
  for (const html of [pageHtml, boardHtml, roomHtml]) assert.doesNotMatch(html, /<mat-error|<mat-form-field|<input[\s>]|<mat-slide-toggle/);
});

test('R-04-03-2 / 31: loại phòng hoặc nhóm đã ngừng thì không mời tạo bảng; bảng tắt không cảnh báo thiếu giá giờ đầu', () => {
  assert.match(page, /this\.canCreate = !!room\?\.status && !!group\?\.status;/);
  assert.match(bodyOf(page, 'createTable\\(\\): void \\{'), /!this\.canCreate/);
  assert.match(pageHtml, /\[canCreate\]="canCreate"/);
  assert.match(boardHtml, /\[actionLabel\]="canEdit\(\) && canCreate\(\) \?/);
  assert.match(boardHtml, /\[disabled\]="isNew \|\| !canCreate\(\)" \(click\)="addTable\.emit\(\)"/);
  assert.match(board, /gapTo: this\.form\.controls\.isActive\.value \? gapUpTo\(hours, mode\) : null/);
});

test('R-04-03-11: sắp bật bảng thì ĐỌC LẠI rồi mới hỏi; không đọc được hoặc đã sang bảng khác thì không lưu; bản đọc lại không áp lên màn', () => {
  const submit = bodyOf(board, 'async submit\\(\\): Promise<void> \\{');
  const read = submit.indexOf('await this.readRival()(shown)');
  assert.ok(read > 0 && read < submit.indexOf('this.confirmActivate(') && read < submit.indexOf('this.saveTable.emit'));
  assert.match(submit, /if \(rival === undefined \|\| this\.table\(\) !== shown \|\| this\.destroyRef\.destroyed\) return;/);
  const reread = /readonly readRival = async[\s\S]*?\n  \};/.exec(page)?.[0] ?? '';
  assert.match(reread, /this\.service\.getBoard\(shown\.partnerGroupId\)/);
  assert.match(reread, /return activeRival\(dto\.tables\.map\(viewOf\), shown\);/);
  assert.doesNotMatch(reread, /this\.(apply|load|sync|snapshot)\b/);
  assert.match(pageHtml, /\[readRival\]="readRival"/);
});

/** Danh sách khoá lá của đối tượng i18n (đường dẫn chấm), đã sắp. */
const leaves = (node, path = []) => Object.entries(node).flatMap(([k, v]) => (v && typeof v === 'object' ? leaves(v, [...path, k]) : [[...path, k].join('.')])).sort();
const i18n = (lang) => JSON.parse(readFileSync(join(DIR, 'i18n', `${lang}.json`), 'utf8'))['ticket-price-early-late'];

test('i18n: vi / en cùng bộ khoá; mọi khoá mã dùng (kể cả khoá ghép theo thứ / phần / trạng thái / cách tính) đều có ở vi.json', () => {
  const vi = i18n('vi');
  assert.deepEqual(leaves(i18n('en')), leaves(vi));
  const known = new Set(leaves(vi));
  const used = new Set();
  const sources = [page, pageHtml, board, boardHtml, roomHtml, read('ticket-price-early-late.util.ts')];
  for (const text of sources) for (const m of text.matchAll(/['"`]ticket-price-early-late\.([A-Za-z0-9_.-]+[A-Za-z0-9])['"`]/g)) used.add(m[1]);
  for (const day of ['Monday', 'Tuesday', 'Wednesday', 'Thursday', 'Friday', 'Saturday', 'Sunday']) used.add(`price${day}`);
  for (const status of ['ok', 'gap', 'off', 'none']) used.add(`board.status.${status}`);
  for (const key of ['upTo', 'over', 'between', 'all', 'unused']) used.add(`board.range.${key}`);
  for (const phase of ['early', 'late']) for (const group of ['phase', 'phaseHint', 'addTier', 'noTier']) used.add(`board.${group}.${phase}`);
  for (const key of ['board.mode-0', 'board.mode-1', 'title', 'helpTitle', 'helpBody']) used.add(key);
  const missing = [...used].filter((key) => !known.has(key));
  assert.deepEqual(missing, []);
});
