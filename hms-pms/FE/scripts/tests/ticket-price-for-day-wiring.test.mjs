// =============================================================================
// ticket-price-for-day-wiring.test.mjs — NỐI DÂY màn «Giá theo ngày»: route ↔ controller ↔ service ↔ mẫu HTML ↔ khoá i18n. Đọc TỆP THẬT (không dựng Angular).
//   Đột biến chứng minh bắt được: sao thư mục module sang thư mục tạm, đổi một khoá / bỏ một dòng, đặt `TICKET_PRICE_FOR_DAY_DIR` (tệp route: `TICKET_PRICE_FOR_DAY_ROUTES`) ⇒ phải đỏ.
// =============================================================================

import test from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import { APP, ROOT } from './_ts-loader.mjs';

const DIR = process.env.TICKET_PRICE_FOR_DAY_DIR || join(APP, 'features', 'main', 'ticket-price-for-day');
const read = (...parts) => readFileSync(join(DIR, ...parts), 'utf8');
const routes = readFileSync(process.env.TICKET_PRICE_FOR_DAY_ROUTES || join(APP, 'features', 'main', 'main.routes.ts'), 'utf8');

const page = read('ticket-price-for-day.component.ts');
const pageHtml = read('ticket-price-for-day.component.html');
const bar = read('parts', 'tpfd-price-bar.component.ts');
const barHtml = read('parts', 'tpfd-price-bar.component.html');
const gridPart = read('parts', 'tpfd-price-grid.component.ts');
const gridHtml = read('parts', 'tpfd-price-grid.component.html');
const dialog = read('copy', 'ticket-price-for-day-copy.component.ts');
const dialogHtml = read('copy', 'ticket-price-for-day-copy.component.html');
const service = read('ticket-price-for-day.service.ts');
const sources = [page, pageHtml, bar, barHtml, gridPart, gridHtml, dialog, dialogHtml, read('ticket-price-for-day.util.ts'), read('ticket-price-for-day-copy.util.ts')].join('\n');

const flatten = (node, prefix = '') => Object.entries(node).flatMap(([k, v]) => (typeof v === 'object' ? flatten(v, `${prefix}${k}.`) : [`${prefix}${k}`]));
const dict = (lang) => new Set(flatten(JSON.parse(read('i18n', `${lang}.json`))));

test('route ticket-price-for-day trỏ đúng thành phần; moduleName = id controller; service gọi api/main/TicketPriceForDay', () => {
  assert.match(routes, /path: 'ticket-price-for-day',[^\n]*\n\s*loadComponent: \(\) => import\('\.\/ticket-price-for-day\/ticket-price-for-day\.component'\)\.then\(c => c\.TicketPriceForDayComponent\)/);
  assert.match(page, /override moduleName = 'TicketPriceForDay';/);
  assert.match(page, /override modulePrefix = 'ticket-price-for-day';/);
  assert.match(service, /'\/api\/main\/TicketPriceForDay'/);
});

test('service gọi đủ sáu endpoint của api.yaml đúng tên', () => {
  for (const [method, verb, action] of [['options', 'get', 'Options'], ['grid', 'post', 'Grid'], ['apply', 'post', 'Apply'], ['deletePrices', 'post', 'DeletePrices'], ['copyPreview', 'post', 'CopyPreview'], ['copyApply', 'post', 'CopyApply']])
    assert.match(service, new RegExp(`${method}\\([^)]*\\)[^{]*\\{\\s*return this\\.\\w+\\(this\\.http\\.${verb}<[^\\n]*this\\.url \\+ '/${action}'`), action);
  assert.doesNotMatch(service, /Export|Import/);
});

test('quyền: Sao chép giá và Áp dụng theo Edit, Xoá giá theo Delete, mọi tải theo Index', () => {
  assert.match(page, /pageBtn\('content_copy',[^\n]*role: this\.roleKey\.Edit/);
  assert.match(pageHtml, /\[canApply\]="hasRole\(roleKey\.Edit\)" \[canDelete\]="hasRole\(roleKey\.Delete\)" \[busy\]="isWriting"/);
  assert.match(barHtml, /\[disabled\]="!changed\(\) \|\| busy\(\) \|\| !canApply\(\)"[^\n]*\(click\)="applyPrices\.emit\(\)"/);
  assert.match(barHtml, /@if \(canDelete\(\)\) \{[\s\S]*?\[disabled\]="busy\(\) \|\| !!deleteBlocked\(\)" \(click\)="deletePrices\.emit\(\)"/);
  assert.match(page, /if \(!this\.hasRole\(this\.roleKey\.Index\) \|\| this\.loadState === 'loading'\) return;/);
  assert.match(page, /this\.historyPageAction,/);
});

test('ngữ cảnh và xem trước: đổi ô chọn xoá lưới; gõ giá không gọi service; Áp dụng 0 ô không mở hộp, không gọi máy chủ (R-04-01-19, 21, 23)', () => {
  assert.match(page, /filterForm\.valueChanges\.subscribe\(\(\) => this\.onFilterChanged\(\)\)/);
  assert.match(page, /if \(held && !sameContext\(held, this\.filterForm\.getRawValue\(\)\)\) this\.clearGrid\(\);/);
  const preview = page.slice(page.indexOf('  private preview() {'), page.indexOf('  async apply() {'));
  assert.ok(preview.length > 100);
  assert.doesNotMatch(preview, /this\.service\./, 'xem trước chỉ tính trên màn hình');
  assert.match(page, /priceForm\.valueChanges\.subscribe\(\(\) => this\.preview\(\)\)/);
  assert.match(page, /this\.roomPriceSubscription = this\.roomPriceForm\.valueChanges\.subscribe\(\(\) => this\.preview\(\)\);/);
  assert.match(page, /if \(!this\.staged\.length\) \{[^\n]*err\.noChange[^\n]*return; \}[\s\S]*?await this\.confirm\(/);
  const clear = page.slice(page.indexOf('  private clearGrid() {'), page.indexOf('  selectAllRooms('));
  assert.match(clear, /this\.staged = \[\];/);
});

test('Xoá giá: hộp nguy hiểm; thành công thì tải lại lưới và nhãn nhóm', () => {
  assert.match(page, /variant: 'danger',\s*okLabel: this\.translate\.instant\('ticket-price-for-day\.delete'\)/);
  assert.match(page, /if \(this\.context === context\) this\.loadGrid\(context\);\s*this\.loadOptions\(\);/);
});

test('vào trang là thấy công cụ và đầu bảng: thanh giá và lưới không chờ Tìm kiếm; chưa có lưới thì khoá Xoá giá (decisions #32)', () => {
  assert.doesNotMatch(pageHtml, /@if \(gridLoaded\)|g-empty-state/);
  assert.match(pageHtml, /\[deleteBlocked\]="gridLoaded \? deleteBlocked : 'ticket-price-for-day\.deleteBlockedNoGrid'"/);
  assert.match(pageHtml, /\[emptyText\]="grid \? 'ticket-price-for-day\.err\.noData' : 'ticket-price-for-day\.idle'"/);
  assert.match(page, /const next = this\.grid\?\.dates \?\? datesInRange\(/);
});

test('lưới: g-simple-table nhận cột sinh lúc chạy, mỗi cột ngày một ô tuỳ biến cùng khoá d<i> (DEV CHỐT 1); đầu bảng gộp theo tháng', () => {
  assert.match(pageHtml, /<app-tpfd-price-grid \[dates\]="gridDates" \[rows\]="rows" \[roomPriceOptions\]="roomPriceOptions" /);
  assert.match(gridHtml, /<g-simple-table [^\n]*\[columns\]="columns\(\)" \[rows\]="rows\(\)"/);
  assert.match(gridHtml, /<ng-template \[gSimpleCell\]="day\.key" let-cell="value">/);
  assert.match(gridPart, /key: `d\$\{i\}`,/);
  assert.match(gridPart, /value: \(row\) => row\.cells\[i\],/);
  assert.match(gridPart, /group: \{ key: 'ticket-price-for-day\.monthHead'/);
});

test('hộp sao chép: đổi tham số xoá bảng; nút Áp dụng khoá theo canApply; gửi lại đúng PreviewDigest; đóng trả nhóm đích', () => {
  assert.match(dialog, /form\.valueChanges\.subscribe\(\(\) => this\.onParametersChanged\(\)\)/);
  assert.match(dialog, /copyFingerprint\(this\.value\) !== this\.previewFingerprint\) this\.clearPreview\(\);/);
  assert.match(dialogHtml, /\[disabled\]="!canApply" \(click\)="applyCopy\(\)"/);
  assert.match(dialog, /return !this\.hotelChanged && !!this\.preview && !this\.blockReason &&/);
  assert.match(dialog, /copyApply\(\{ \.\.\.command, previewDigest: preview\.previewDigest \}\)/);
  assert.match(dialog, /this\.close\(\{ targetPartnerGroupId: command\.targetPartnerGroupId \}\);/);
  assert.match(page, /this\.context\.partnerGroupId === result\.targetPartnerGroupId\) this\.loadGrid\(this\.context\);/);
});

test('mọi khoá i18n mà mã / mẫu dùng đều có ở cả vi và en; hai tệp cùng bộ khoá', () => {
  const vi = dict('vi');
  const en = dict('en');
  assert.deepEqual([...vi].sort(), [...en].sort());
  const used = new Set([...sources.matchAll(/ticket-price-for-day\.([A-Za-z0-9_.-]*[A-Za-z0-9_])(?=['"`])/g)].map((m) => `ticket-price-for-day.${m[1]}`));
  // khoá ghép động
  for (const name of [...sources.matchAll(/err\.\$\{name\}|error\('\w+', '(\w+)'\)|`\$\{PREFIX\}\.err\.(\w+)`/g)].flatMap((m) => [m[1], m[2]]).filter(Boolean)) used.add(`ticket-price-for-day.err.${name}`);
  for (const name of [...dialog.matchAll(/text\('([\w.]+)'\)/g)].map((m) => m[1])) used.add(`ticket-price-for-day.${name}`);
  for (let d = 0; d <= 6; d++) { used.add(`ticket-price-for-day.weekdayShort.${d}`); used.add(`ticket-price-for-day.d${d}`); }
  for (const s of ['TAO_MOI', 'CAP_NHAT', 'BO_QUA_NGUON_TRONG', 'BO_QUA_DICH_CO_GIA', 'BO_QUA_KHONG_DOI', 'LOI_GIA_AM', 'LOI_VUOT_TRAN']) used.add(`ticket-price-for-day.status.${s}`);
  for (const form of ['fromDate', 'toDate', 'roomTypeIds', 'partnerGroupId', 'onlyMissing', 'sourcePartnerGroupId', 'sourceFromDate', 'sourceToDate', 'targetPartnerGroupId', 'adjustMode', 'adjustDirection', 'adjustValue', 'overwriteMode', 'title', 'helpTitle', 'helpBody'])
    used.add(`ticket-price-for-day.${form}`);
  for (const key of used) if (/.(component|html|scss|model|service|util)$/.test(key)) used.delete(key);   // tên tệp trong import / templateUrl, không phải khoá
  assert.ok(used.size > 80, `chỉ thấy ${used.size} khoá — biểu thức gom khoá hỏng`);
  assert.deepEqual([...used].filter((k) => !vi.has(k)).sort(), []);
});

// ── Vòng sửa review #21 ──────────────────────────────────────────────────────
const CORE_FORMS = join(ROOT, '..', '..', '..', '0.Core', 'src', 'Core', 'FE', 'platform', 'ui', 'forms');
const core = (...parts) => readFileSync(join(CORE_FORMS, ...parts), 'utf8');
const copyUtil = read('ticket-price-for-day-copy.util.ts');
const tags = (html, name) => [...html.matchAll(new RegExp(`<${name}(?![\\w-])[^>]*?>`, 'g'))].map((m) => m[0]);

test('lệnh ghi dựng theo HÀNG lưới: component truyền grid cho buildApplyCommand / buildDeleteCommand (R-04-01-19, 27)', () => {
  assert.match(page, /const grid = this\.grid;\s*const cells = this\.staged;/);
  assert.match(page, /this\.service\.apply\(buildApplyCommand\(context, grid, cells\)\)/);
  assert.match(page, /this\.service\.deletePrices\(buildDeleteCommand\(context, grid, weekdays\)\)/);
});

test('tiền đề đường hiện lỗi — đọc mẫu control LÕI: ngày / số / tiền vẽ messageKey, ô chọn và nhóm nút vẽ serverError (nhóm nút: lõi 7.2), nhóm nút vẽ cả messageKey trên dòng cảnh báo riêng (lõi 2026-12-06), không mat-error', () => {
  for (const file of [['ct-quick-date', 'ct-quick-date.component.html'], ['ct-numberbox', 'ct-numberbox.component.html'], ['ct-money', 'ct-money.component.html']])
    assert.match(core(...file), /customError\.messageKey \| translate/, file[0]);
  assert.match(core('ct-select-for-storage', 'ct-select-for-storage.component.html'), /serverError && !hasProjectedError/);
  // Lõi 7.2 thêm dòng lỗi MÁY CHỦ theo trường cho nhóm nút (khoá `server`); lõi 2026-12-06 cho dòng đó hiện cả lỗi bắt buộc và lỗi mang câu `{ key: { messageKey } }` (`customError`).
  // Màn này vẫn KHÔNG đặt lỗi cho nhóm nút (copyFieldError trả null ⇒ câu lỗi đi qua gSnack; ba nhóm nút không có validator) ⇒ không hiện hai lần, không có dòng mới.
  const choice = core('ct-choice-group', 'ct-choice-group.component.html');
  assert.match(choice, /serverError/);
  assert.match(choice, /customError\?\.messageKey \| translate/);
  assert.doesNotMatch(choice, /mat-error/);
});

test('bảng loại control của hộp sao chép khớp mẫu thật của từng ô', () => {
  const kinds = Object.fromEntries([...copyUtil.slice(copyUtil.indexOf('DAY_PRICE_COPY_CONTROLS'), copyUtil.indexOf('export interface DayPriceCopyFieldError'))
    .matchAll(/(\w+): '(date|select|radio|value)'/g)].map((m) => [m[1], m[2]]));
  assert.equal(Object.keys(kinds).length, 9);
  const allowed = { date: /type="quick-date"/, select: /type="(multi-)?select"/, radio: /type="radio"/, value: /type="(number|money)"/ };
  for (const [field, kind] of Object.entries(kinds)) {
    const used = tags(dialogHtml, 'ct-field').filter((t) => t.includes(`controlOptions.${field}"`));
    assert.ok(used.length >= 1, field);
    for (const tag of used) assert.match(tag, allowed[kind], `${field}: ${tag}`);
  }
  assert.match(dialog, /const placed = copyFieldError\(field, message, this\.form\.get\('adjustMode'\)\?\.value\);/);
  assert.match(dialog, /if \(!placed \|\| !control\) \{ this\.gSnack\.warn\(\{ title: message \}\); return; \}\s*placeCopyFieldError\(control, placed\.errors\);/);
  assert.doesNotMatch(dialog, /\.setErrors\(/, 'mọi câu đặt tay đi qua placeCopyFieldError (không đè lỗi moneyInput)');
  assert.doesNotMatch(dialog, /placeServerFieldError/);
});

test('ô «Giá mới» nối qua [options] của lõi (nhánh duy nhất vẽ được lỗi), không nhãn; ô mang tên loại phòng cho trình đọc màn hình (R-04-01-8)', () => {
  const cell = tags(gridHtml, 'ct-money');
  assert.equal(cell.length, 1);
  assert.match(cell[0], /\[options\]="roomPriceOptions\(\)\['r' \+ row\.roomTypeId\]"/);
  assert.doesNotMatch(cell[0], /formControl|ngModel/);
  assert.match(gridHtml, /<div role="group" \[attr\.aria-label\]="\('ticket-price-for-day\.newPriceCol' \| translate\) \+ ' ' \+ row\.room">/);
  assert.match(page, /new ControlOptions\(\{ form: this\.roomPriceForm, key: name \}\)/);
  assert.match(core('ct-money', 'ct-money.component.html'), /^[\s\S]*@if\(options && options\.form\)[\s\S]*customError\.messageKey[\s\S]*@else \{/);
});

test('đang ghi ⇒ khoá cả vùng lọc · thanh giá · lưới (không đổi lọc hay gõ giá giữa chừng)', () => {
  assert.match(pageHtml, /<div class="g-fill g-stack g-stack--sm" \[attr\.inert\]="isWriting \? '' : null">/);
});

test('hộp Xoá giá và hộp sao chép nêu tên nhóm đối tác sẽ bị ghi', () => {
  assert.match(page, /group: this\.options\?\.partnerGroups\.find\(\(g\) => g\.id === context\.partnerGroupId\)\?\.name/);
  assert.match(dialog, /source: this\.groupName\(command\.sourcePartnerGroupId\), target: this\.groupName\(command\.targetPartnerGroupId\),/);
});

test('ô tiền cho gõ dấu âm để validator TỪ CHỐI (không lặng lẽ đổi thành số dương); phần trăm là ô số', () => {
  const money = [...tags(gridHtml, 'ct-money'), ...tags(dialogHtml, 'ct-field').filter((t) => t.includes('type="money"'))];
  assert.equal(money.length, 2);
  for (const tag of money) assert.match(tag, /\[allowNegative\]="true"/);
  assert.match(dialogHtml, /@if \(form\.get\('adjustMode'\)\?\.value === percentMode\) \{\s*<ct-field type="number" \[options\]="controlOptions\.adjustValue"/);
});

test('mẫu dùng routerLink ⇒ component nạp RouterLink (không thì liên kết là thuộc tính chết, ngc vẫn xanh)', () => {
  assert.match(pageHtml, /<a routerLink="\/room-type">/);
  assert.match(pageHtml, /<a routerLink="\/partner-group">/);
  assert.match(page, /import \{ RouterLink \} from '@angular\/router';/);
  assert.match(page, /imports: \[[^\]]*\bRouterLink\b[^\]]*\]/);
});

test('lỗi đặt tay của hộp sao chép được tính lại khi đổi tham số và TRƯỚC khi kiểm điều kiện Xem trước', () => {
  assert.match(dialog, /private onParametersChanged\(\) \{\s*this\.clearFieldErrors\(\);/);
  assert.match(dialog, /if \(this\.isLoadingPreview \|\| this\.isApplying\) return;\s*if \(this\.blockedByHotelChange\(\)\) return;\s*this\.clearFieldErrors\(\);\s*const error = copyError\(this\.value\);/);
  assert.match(dialog, /private clearFieldErrors\(\) \{\s*clearCopyFieldErrors\(Object\.values\(this\.form\.controls\)\);\s*\}/);
});

test('đang Áp dụng sao chép: nút Đóng khoá và dấu × bị chặn', () => {
  assert.match(dialogHtml, /<g-dialog-header [^>]*\[canClose\]="canClose"/);
  assert.match(dialog, /readonly canClose = \(\) => !this\.isApplying;/);
  assert.match(dialogHtml, /icon="close" \[disabled\]="isApplying" \(click\)="close\(\)"/);
});

test('mọi ô ngày của module là ô gõ nhanh của lõi — hàng lọc và hộp Sao chép giá (decisions #29, #31)', () => {
  const all = read('ticket-price-for-day.component.html') + dialogHtml;
  assert.equal(all.match(/<ct-field type="quick-date"/g).length, 4);
  assert.doesNotMatch(all, /<ct-date[ >]|type="date(time)?"/);
});

test('loại phòng chọn sẵn tất cả: lượt nạp ô chọn đầu, Xóa lọc, đổi khách sạn; nạp lại sau đó giữ lựa chọn (decisions #30)', () => {
  assert.match(page, /private pickAllRooms = true;/);
  assert.match(page, /if \(this\.pickAllRooms && this\.options\) \{ this\.pickAllRooms = false; this\.selectAllRooms\(true\); \}/);
  assert.match(page, /roomTypeIds: this\.roomChoices\.map\(\(x\) => x\.id\), partnerGroupId: null \}\);/);
  const changed = page.slice(page.indexOf('protected override onContextChanged'), page.indexOf('get pageActions()'));
  assert.match(changed, /this\.filterForm\.get\('roomTypeIds'\)!\.setValue\(\[\]\);[^\n]*\n\s*this\.pickAllRooms = true;/);
});

test('đổi khách sạn (A-145): cùng khách sạn chỉ nạp lại ô chọn, GIỮ lưới + giá đã gõ; khách sạn khác ⇒ tăng lượt, xoá giá đã gõ, tick lại bảy thứ; lượt nạp ô chọn trước bị huỷ', () => {
  const changed = page.slice(page.indexOf('protected override onContextChanged'), page.indexOf('get pageActions()'));
  const same = changed.slice(0, changed.indexOf('this.hotelTurn++'));
  assert.match(changed, /if \(!isHotelSwitch\(this\.loadedDepartment, department\)\) \{\s*if \(this\.hasRole\(this\.roleKey\.Index\)\) this\.loadOptions\(\);\s*return;\s*\}\s*this\.loadedDepartment = department;\s*this\.hotelTurn\+\+;\s*this\.resetFilter\(\);/);
  assert.doesNotMatch(same, /resetFilter|resetPriceInputs|clearGrid/, 'cùng khách sạn không được bỏ lưới / giá đã gõ');
  assert.match(changed, /this\.resetPriceInputs\(\);/);
  assert.match(changed, /this\.optionsSubscription\?\.unsubscribe\(\);/);
  assert.match(page, /private resetPriceInputs\(\) \{\s*this\.priceForm\.reset\(\);[^\n]*\n\s*this\.roomPriceForm = this\.formBuilder\.group\(\{\}\);/);
  assert.match(page, /`d\$\{day\}`, this\.formBuilder\.nonNullable\.control\(true\)\]/);
  assert.match(page, /loadOptions\(dropStopped = false\) \{\s*this\.optionsSubscription\?\.unsubscribe\(\);[^\n]*\n\s*this\.optionsSubscription = this\.service\.options\(\)\.subscribe\(/);
});

test('bị từ chối vì loại phòng đã ngừng — trang: lỗi lệnh ghi mang trường RoomTypeIds ⇒ bỏ lưới + giá đã gõ, nạp lại ô chọn và bỏ loại đã ngừng; lỗi khác giữ nguyên (R-04-01-25, 51)', () => {
  const send = page.slice(page.indexOf('  private send('), page.indexOf('  private async confirm('));
  assert.ok(send.length > 100);
  assert.match(send, /if \(!result\.ok\) \{\s*this\.gSnack\.warn\(\{ title: result\.message \?\? '' \}\);\s*(?:\/\/[^\n]*\s*)*if \(isRoomTypeRejection\(result\.field\)\) \{\s*if \(this\.context === context\) this\.clearGrid\(\);\s*this\.loadOptions\(true\);\s*\}\s*\} else \{/);
  assert.equal(send.match(/this\.clearGrid\(\)/g).length, 1, 'chỉ lời từ chối vì loại phòng mới bỏ lưới');
  assert.match(page, /this\.render\(\);\s*if \(dropStopped && this\.options\) this\.dropStoppedRooms\(\);/);
  assert.match(page, /private dropStoppedRooms\(\) \{\s*const control = this\.filterForm\.get\('roomTypeIds'\)!;\s*const kept = keepOfferedRoomTypes\(control\.value, this\.roomChoices\);\s*if \(kept\.length !== \(control\.value \?\? \[\]\)\.length\) control\.setValue\(kept\);/);
});

test('bị từ chối vì loại phòng đã ngừng — hộp sao chép: Xem trước và Áp dụng đi chung một đường ⇒ bỏ bảng, nạp lại ô chọn, bỏ loại đã ngừng, câu báo còn dưới ô (R-04-01-36, 51)', () => {
  assert.match(dialog, /this\.clearPreview\(\);\s*this\.showRefusal\(result\.field, result\.message \?\? ''\);\s*\} else if \(expectedDigest/);
  assert.match(dialog, /if \(!result\.ok\) \{\s*this\.showRefusal\(result\.field, result\.message \?\? ''\);\s*\} else \{/);
  const refusal = dialog.slice(dialog.indexOf('  private showRefusal('), dialog.indexOf('  private showError('));
  assert.ok(refusal.length > 100);
  assert.match(refusal, /if \(!isRoomTypeRejection\(field\)\) \{ this\.showError\(field, message\); return; \}\s*this\.clearPreview\(\);\s*this\.showError\(field, message\);\s*this\.loadOptions\(\(\) => \{/);
  assert.match(refusal, /const kept = keepOfferedRoomTypes\(control\.value, this\.roomChoices\);[\s\S]*?control\.setValue\(kept\);[^\n]*\n\s*this\.showError\(field, message\);/);
  assert.doesNotMatch(refusal, /this\.close\(/, 'hộp không đóng');
  assert.match(dialog, /this\.render\(\);\s*then\?\.\(\);/);
  assert.match(dialog, /this\.optionsSubscription\?\.unsubscribe\(\);\s*this\.subscriptions\.unsubscribe\(\);/);
  assert.match(dialog, /ngOnInit\(\) \{[\s\S]*?this\.loadOptions\(\);\s*\}/);
});

test('hàng lọc: bốn ô cỡ sm rộng vừa đủ; hộp sao chép không còn nhóm nút liền khối', () => {
  const filterRow = pageHtml.slice(pageHtml.indexOf('<form [formGroup]="filterForm"'), pageHtml.indexOf('</form>'));
  assert.match(filterRow, /^<form \[formGroup\]="filterForm" class="tpfd__filter"/);
  const fields = tags(filterRow, 'ct-field');
  assert.equal(fields.length, 4);
  for (const tag of fields) assert.match(tag, /size="sm"/);
  assert.equal(tags(dialogHtml, 'ct-field').filter((t) => t.includes('type="choice"')).length, 0);
  assert.equal(tags(dialogHtml, 'ct-field').filter((t) => t.includes('type="radio"')).length, 1, 'Ô đích đã có giá = radio có nhãn');
});


test('xem trước xét hợp lệ cả thanh giá mới lẫn ô «Giá mới»; ô không hợp lệ ⇒ không ô nào đang đổi (Áp dụng khoá), lý do hiện ở thanh giá mới, không snack (R-04-01-8, 21, 22)', () => {
  const preview = page.slice(page.indexOf('  private preview() {'), page.indexOf('  async apply() {'));
  assert.match(preview, /invalidPrice: this\.priceForm\.invalid \|\| this\.roomPriceForm\.invalid,/);
  assert.match(preview, /this\.staged = result\.cells \?\? \[\];/);
  assert.match(preview, /this\.problem = grid && result\.errorKey/);
  assert.doesNotMatch(preview, /gSnack/);
  assert.match(barHtml, /@else if \(problem\(\)\) \{\s*<span class="g-text--warn">\{\{ problem\(\) \| translate \}\}<\/span>/);
});

test('giá đã gõ không đè nhầm: đổi khoảng ngày / nhóm thì bỏ, ghi xong thì xoá trắng (decisions #28)', () => {
  assert.match(page, /const key = `\$\{context\.fromDate\}\|\$\{context\.toDate\}\|\$\{context\.partnerGroupId\}`;\s*const previous = \(key === this\.typedKey \? this\.roomPriceForm\.getRawValue\(\) : \{\}\)/);
  const send = page.slice(page.indexOf('  private send('), page.indexOf('  private async confirm('));
  assert.match(send, /if \(this\.context === context\) this\.roomPriceForm\.reset\(\);\s*if \(this\.context === context\) this\.loadGrid\(context\);/);
});

// ─── A-142 (Dev chốt theo đề xuất reviewer 2026-12-03): hộp Sao chép giá chặn khi đổi khách sạn — có CA ĐỘT BIẾN trên bản sao chuỗi ───

test('A-142 · hộp sao chép: đổi khách sạn khi hộp mở ⇒ bỏ bảng xem trước, khoá Áp dụng, chặn Xem trước / Áp dụng (kể cả sau hộp M5) kèm câu hotelChanged', () => {
  const mutate = (text, from, to = '') => { assert.ok(text.includes(from), 'ca đột biến phải chạm mã thật: ' + from); return text.replace(from, to); };
  const ctx = /protected override onContextChanged\(change: ContextChange\): void \{\s*if \(change\.kind !== 'account' \|\| sameHotel\(this\.openedDepartment, this\.roleContext\.currentDepartment\)\) return;\s*this\.hotelChanged = true;\s*this\.clearPreview\(\);/;
  assert.match(dialog, ctx);
  const block = /private blockedByHotelChange\(\): boolean \{\s*if \(!this\.hotelChanged\) return false;\s*this\.gSnack\.warn\(\{ title: this\.translate\.instant\('ticket-price-for-day\.hotelChanged'\) \}\);\s*return true;\s*\}/;
  assert.match(dialog, block);
  const afterConfirm = /if \(!ok \|\| this\.preview !== preview\) return;[^\n]*\n\s*if \(this\.blockedByHotelChange\(\)\) return;[^\n]*\n\s*this\.isApplying = true;/;
  assert.match(dialog, afterConfirm);
  assert.doesNotMatch(mutate(dialog, 'this.clearPreview();\n    this.cdr.markForCheck();\n  }', 'this.cdr.markForCheck();\n  }'), ctx, 'giữ bảng xem trước của khách sạn cũ');
  assert.doesNotMatch(mutate(dialog, '    if (this.blockedByHotelChange()) return;      // khách sạn đổi trong lúc hộp M5 mở ⇒ không gửi (lessons #25)\n'), afterConfirm, 'gửi Áp dụng sau khi đổi khách sạn');
  const floor = (lang) => JSON.parse(readFileSync(join(APP, 'features', 'main', 'floor', 'i18n', lang + '.json'), 'utf8')).floor.hotelChanged;
  for (const lang of ['vi', 'en']) assert.equal(JSON.parse(read('i18n', lang + '.json'))['ticket-price-for-day'].hotelChanged, floor(lang), lang);
});

test('A-145 · hộp M3 / M4: lượt khách sạn chụp TRƯỚC hộp, quyết định qua confirmOutcome; hotelChanged ⇒ toast ticket-price-for-day.hotelChanged; trả lời của lượt cũ không đụng lưới mới', () => {
  const apply = page.slice(page.indexOf('  async apply()'), page.indexOf('  async deletePrices()'));
  const del = page.slice(page.indexOf('  async deletePrices()'), page.indexOf('  private proceedAfterConfirm('));
  for (const [name, body, state] of [['apply', apply, 'this.context === context && this.staged === cells'], ['delete', del, 'this.context === context']]) {
    assert.ok(body.indexOf('const turn = this.hotelTurn;') >= 0 && body.indexOf('const turn = this.hotelTurn;') < body.indexOf('await this.confirm('), name + ': lượt chụp trước hộp');
    assert.ok(body.includes(`if (!this.proceedAfterConfirm(ok, turn, ${state})) return;`), name);
    assert.match(body, /this\.send\([^\n]*, context, turn, \(data\) =>/, name);
  }
  assert.match(page, /private proceedAfterConfirm\(ok: boolean, turn: number, sameState: boolean\): boolean \{\s*const outcome = confirmOutcome\(\{ ok, turnBefore: turn, turnNow: this\.hotelTurn, sameState \}\);\s*if \(outcome === 'hotelChanged'\) this\.gSnack\.warn\(\{ title: this\.translate\.instant\('ticket-price-for-day\.hotelChanged'\) \}\);\s*return outcome === 'send';/);
  const send = page.slice(page.indexOf('  private send('), page.indexOf('  private async confirm('));
  const stale = send.slice(send.indexOf('if (turn !== this.hotelTurn) {'), send.indexOf('if (!result.ok) {'));
  assert.ok(stale.length > 50, 'nhánh lượt cũ có mặt, đứng TRƯỚC xử lý lưới');
  assert.match(stale, /return;\s*\}\s*$/);
  assert.doesNotMatch(stale, /loadGrid|loadOptions|clearGrid/);
});
