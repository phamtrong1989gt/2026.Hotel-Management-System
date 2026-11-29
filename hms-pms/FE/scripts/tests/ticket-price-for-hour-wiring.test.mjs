// =============================================================================
// ticket-price-for-hour-wiring.test.mjs — canh NỐI DÂY giữa component / mẫu HTML và hàm thuần / API (đọc mã nguồn bằng chuỗi — component cần Angular nên không dựng được trong node):
//   (1) quyết định đã chốt dễ bị sửa vô ý: KHÔNG Xuất / Nhập Excel, hàng loạt chỉ «Ngừng hoạt động» + «Xóa», không Bật hàng loạt, không CSS riêng;
//   (2) ô lọc tiêu đề cột gọi đúng API + tham số; lưới mốc đọc theo tiêu đề; lưu hai bước; hỏi M4 / M5 / M6 trước khi ghi; xoá tiêu đề đi qua [beforeDelete]; tham số giá giờ (M8 / M9, dải tóm tắt);
//   (3) i18n: mọi khoá `ticket-price-for-hour.*` mà mã dùng đều có ở vi.json, vi / en cùng bộ khoá lá; khoá ô lọc của lõi mang hậu tố `_find` (lessons #1).
//   Giới hạn nói thẳng: kiểm CHUỖI, không dựng component, hình trên trình duyệt CHƯA KIỂM.
//   Đột biến thử trên BẢN SAO (không sửa mã thật): đặt `HOUR_WIRING_DIR` (thư mục module) và `HOUR_WIRING_ROUTES` (main.routes.ts) trỏ tới bản sao đã bị phá.
//   Chạy: `node --test scripts/tests/ticket-price-for-hour-wiring.test.mjs`.
// =============================================================================

import test from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import { APP } from './_ts-loader.mjs';

const DIR = process.env.HOUR_WIRING_DIR || join(APP, 'features', 'main', 'ticket-price-for-hour');
const ROUTES_FILE = process.env.HOUR_WIRING_ROUTES || join(APP, 'features', 'main', 'main.routes.ts');
// Bỏ chú thích khối, chú thích dòng và `<!-- -->` để chỉ soi MÃ.
const code = (text) => text.replace(/<!--[\s\S]*?-->/g, '').replace(/\/\*[\s\S]*?\*\//g, '').replace(/^\s*\/\/.*$/gm, '').replace(/\s\/\/.*$/gm, '');
const read = (...p) => code(readFileSync(join(DIR, ...p), 'utf8').replace(/\r\n/g, '\n'));

const list = read('ticket-price-for-hour.component.ts');
const listHtml = read('ticket-price-for-hour.component.html');
const service = read('ticket-price-for-hour.service.ts');
const model = read('ticket-price-for-hour.model.ts');
const edit = read('edit', 'ticket-price-for-hour-edit.component.ts');
const editHtml = read('edit', 'ticket-price-for-hour-edit.component.html');
const item = read('item', 'ticket-price-for-hour-item.component.ts');
const itemHtml = read('item', 'ticket-price-for-hour-item.component.html');
const itemEdit = read('item-edit', 'ticket-price-for-hour-item-edit.component.ts');
const itemEditHtml = read('item-edit', 'ticket-price-for-hour-item-edit.component.html');
const setting = read('setting', 'ticket-price-for-hour-setting.component.ts');
const settingHtml = read('setting', 'ticket-price-for-hour-setting.component.html');
const all = [list, listHtml, service, edit, editHtml, item, itemHtml, itemEdit, itemEditHtml, setting, settingHtml];

/** Danh sách khoá lá của đối tượng i18n (đường dẫn chấm), đã sắp. */
const leaves = (obj, prefix = '') => Object.entries(obj).flatMap(([k, v]) => (v !== null && typeof v === 'object' ? leaves(v, `${prefix}${k}.`) : [`${prefix}${k}`])).sort();
const i18n = (lang) => JSON.parse(readFileSync(join(DIR, 'i18n', `${lang}.json`), 'utf8'))['ticket-price-for-hour'];
/** Thân hàm từ `signature` tới dòng đóng `}` thụt lề `indent` đầu tiên. */
const bodyOf = (text, signature, indent = '  ') => new RegExp(`${signature}[\\s\\S]*?\\n${indent}\\}`).exec(text)?.[0] ?? '';

test('route đúng RouterLink của SSO và tải đúng component', () => {
  const routes = code(readFileSync(ROUTES_FILE, 'utf8').replace(/\r\n/g, '\n'));
  assert.match(routes, /path: 'ticket-price-for-hour',\s*loadComponent: \(\) => import\('\.\/ticket-price-for-hour\/ticket-price-for-hour\.component'\)\.then\(c => c\.TicketPriceForHourComponent\)/);
  assert.match(list, /override moduleName = 'TicketPriceForHour';/);
  assert.match(service, /serverAPI \+ '\/api\/main\/TicketPriceForHour'\)/);
});

test('dev chốt 2026-11-27: KHÔNG Xuất / Nhập Excel; hàng loạt CHỈ «Ngừng hoạt động» (Edit) + «Xóa» (Delete, cuối); không Bật hàng loạt; không nút xoá ở dòng', () => {
  for (const text of all) assert.ok(!/exportBtn|importBtn|exportSelected|exportExcel|openImportDialog|roleKey\.Export|\/Export|\/Import|batchActivate|BatchActivate/.test(text));
  const bulk = bodyOf(list, 'get bulkActions\\(\\)');
  assert.match(bulk, /bulkBtn\('toggle_off', this\.translate\.instant\('ticket-price-for-hour\.bulkDeactivate'\), \(\) => this\.bulkDeactivate\(\), \{ role: this\.roleKey\.Edit \}\)/);
  assert.ok(bulk.indexOf('bulkBtn(') < bulk.indexOf('deleteBulk('), 'mục phá huỷ đặt cuối');
  assert.match(bulk, /deleteBulk\(\(\) => this\.bulkDelete\(\), this\.roleKey\.Delete\)/);
  assert.equal((bulk.match(/bulkBtn\(/g) ?? []).length, 1);
  assert.match(bodyOf(list, 'bulkDeactivate\\(\\) \\{'), /const ids = this\.selection\.selected\.map\([^;]*\);\s*if \(!ids\.length\) return;\s*this\.runBulk\([^;]*\(rows\) => this\.service\.batchDeactivate\(rows\)\);/);
  assert.match(service, /this\.batchAction\('\/BatchDeactivate', \{ selectedIds: ids, note \}\)/);
  assert.ok(!/deleteRow/.test(list));
  assert.ok(!/createCountConfirm|new MatDialog/.test(list), 'xoá hàng loạt dùng hộp của lõi (bulkDelete), không tự dựng');
});

test('M1: cột theo screens.yaml, ô lọc tiêu đề cột đúng API + tham số, chip bool theo isActive, cỡ trang 50, nút đầu trang', () => {
  const order = ['colSelect()', 'colStt()', "col('isActive'", "col('name'", "col('roomTypeName'", "col('partnerGroupName'", "col('createdDate'", "col('updatedDate'", "col('id'", "col('createdUserObject'", "col('updatedUserObject'", 'colAction()'].map((n) => list.indexOf(n));
  assert.ok(order.every((i) => i >= 0), JSON.stringify(order));
  assert.deepEqual([...order].sort((a, b) => a - b), order, 'thứ tự cột sai');
  assert.match(list, /col\('roomTypeName', \{[^}]*sortable: false[^}]*findSelectApi\(HOUR_ROOM_TYPE_FILTER_API, \{ param: 'roomTypeId' \}\)/);
  assert.match(list, /col\('partnerGroupName', \{[^}]*sortable: false[^}]*findSelectApi\(HOUR_PARTNER_GROUP_FILTER_API, \{ param: 'partnerGroupId' \}\)/);
  assert.match(model, /HOUR_ROOM_TYPE_FILTER_API = 'api\/main\/TicketPriceForHour\/SearchRoomTypes';/);
  assert.match(model, /HOUR_PARTNER_GROUP_FILTER_API = 'api\/main\/TicketPriceForHour\/SearchPartnerGroups';/);
  assert.match(list, /col\('isActive', \{[^}]*cellStatus\('active'\)[^}]*findBool\(\)/);
  assert.match(list, /initStatusChips\(\{ param: 'isActive', boolParam: true, multi: false \}, \(\) => this\.flagOptions\(\), \(p\) => this\.service\.count\(p\)\);/);
  for (const name of ['id', 'createdUserObject', 'updatedUserObject']) assert.match(list, new RegExp(`col\\('${name}', \\{[^}]*hidden: true`));
  assert.match(model, /export const HOUR_PAGE_SIZE = 50;/);
  assert.match(list, /get defaultPageSize\(\): number \{ return HOUR_PAGE_SIZE; \}/);
  const page = bodyOf(list, 'get pageActions\\(\\)');
  assert.match(page, /addBtn\(\(\) => this\.openEditDialogLocal\(null\), this\.roleKey\.Edit\),\s*pageBtn\('tune', this\.translate\.instant\('ticket-price-for-hour\.settingButton'\), \(\) => this\.openSetting\(\), \{ role: this\.roleKey\.Index \}\),\s*this\.historyPageAction,/);
  assert.match(list, /editRow\(\(el: TicketPriceForHourDTO\) => this\.openEditDialogLocal\(el\), this\.roleKey\.Edit\),\s*this\.historyRowAction,/);
  assert.match(list, /super\.openEditDialog\(TicketPriceForHourEditComponent, data, 'dialog-xl'\);/);
  assert.match(listHtml, /\(rowDblClick\)="openEditDialogLocal\(\$event\)"/);
});

test('M1 / UI-04-02-6: dải tóm tắt đọc GetSetting lúc mở, khi đổi vai trò và sau khi đóng hộp tham số; cần quyền xem; lượt mới huỷ lượt cũ', () => {
  assert.match(bodyOf(list, 'override ngOnInit\\(\\)'), /super\.ngOnInit\(\);\s*this\.loadSetting\(\);/);
  assert.match(bodyOf(list, 'protected override onContextChanged\\('), /if \(change\.kind !== 'account'\) return;\s*this\.setting = null;\s*this\.loadSetting\(\);/);
  assert.match(bodyOf(list, 'openSetting\\(\\): void'), /this\.openEditDialogAny\(TicketPriceHourSettingComponent, \{\}, 'dialog-md', \(\) => this\.loadSetting\(\)\);/);
  const load = bodyOf(list, 'loadSetting\\(\\): void');
  assert.match(load, /this\.settingSubscription\?\.unsubscribe\(\);\s*if \(!this\.hasRole\(this\.roleKey\.Index\)\) return;\s*this\.settingSubscription = this\.service\.getSetting\(\)\.pipe\(takeUntilDestroyed\(this\.destroy\)\)\.subscribe/);
  assert.match(load, /this\.setting = this\.responseAdapter\.mutation\(res\)\.ok \? this\.responseAdapter\.payload<TicketPriceHourSettingDTO>\(res\) \?\? null : null;/);
  assert.match(load, /error: \(\) => \{ this\.setting = null;/);
  assert.match(listHtml, /@if \(summaryText\) \{[\s\S]*?\{\{ summaryText \}\}/);
  assert.match(bodyOf(list, 'get summaryText\\(\\)'), /const summary = settingSummary\(this\.setting\);\s*if \(!summary\) return '';[\s\S]*day: this\.translate\.instant\(summary\.dayKey, \{ n: summary\.hours \}\)/);
  assert.match(service, /getSetting\(\)[\s\S]*?this\.http\.get<[^\n]*this\.url \+ '\/GetSetting'\)/);
});

test('lessons #1: không mẫu HTML nào so col.key === tên cột (khoá ô lọc của lõi là <cột>_find)', () => {
  for (const text of [listHtml, itemHtml, editHtml]) assert.ok(!/col\.key\s*===/.test(text));
});

test('M2: lưới mốc nhận tiêu đề + cảnh báo và báo lại; chưa lưu thì khoá kèm câu, không dựng lưới; ô loại phòng / nhóm chỉ ở hộp Thêm, nối đúng ô', () => {
  assert.match(editHtml, /@if \(isCreate\) \{\s*<div class="g-note g-note--info">[\s\S]*?ticket-price-for-hour\.note\.saveFirst[\s\S]*?\} @else \{\s*<app-ticket-price-for-hour-item \[parentId\]="headerId" \[warning\]="tierWarning" \(changed\)="reloadDetail\(\)" \/>\s*\}/);
  assert.match(editHtml, /@if \(isCreate\) \{\s*<ct-select-for-api \[dataSource\]="roomTypeApiUrl"[\s\S]*?<ct-select-for-api \[dataSource\]="partnerGroupApiUrl"[\s\S]*?\} @else \{\s*<ct-field \[options\]="controlOptions\.roomTypeName"/);
  assert.match(editHtml, /\[filteredOptions\]="roomTypeOptions\$"[^>]*\[errorText\]="selectError\('roomTypeId'\)" \(valueChange\)="onPicked\('roomTypeId', \$event\)"/);
  assert.match(editHtml, /\[filteredOptions\]="partnerGroupOptions\$"[^>]*\[errorText\]="selectError\('partnerGroupId'\)" \(valueChange\)="onPicked\('partnerGroupId', \$event\)"/);
  assert.match(bodyOf(edit, 'selectError\\(name: '), /const server = ctrl\?\.errors\?\.\['server'\];\s*if \(typeof server === 'string'\) return server;/);
  assert.match(service, /get activeRoomTypeSearchUrl\(\): string \{ return `\$\{this\.url\}\/SearchActiveRoomTypes`; \}/);
  assert.match(service, /get activePartnerGroupSearchUrl\(\): string \{ return `\$\{this\.url\}\/SearchActivePartnerGroups`; \}/);
  assert.match(bodyOf(edit, 'private loadInitialOptions\\(\\)'), /this\.roomTypeOptions\$ = options\(this\.service\.searchActiveRoomTypes\(\)\);\s*this\.partnerGroupOptions\$ = options\(this\.service\.searchActivePartnerGroups\(\)\);/);
});

test('M2: khoá công tắc TRƯỚC khi base chụp controlOptions, đổi khoá tại chỗ phải cập nhật controlOptions và cảnh báo; lưu lần đầu giữ hộp (trả null) và không gửi isActive', () => {
  const init = bodyOf(edit, '\\n  ngOnInit\\(\\)');
  assert.ok(init.indexOf("this.form.get('isActive')?.disable()") >= 0 && init.indexOf("this.form.get('isActive')?.disable()") < init.indexOf('this.initFormWithDto('));
  assert.match(init, /\(form, rs, data\) => this\.applyDetail\(\),\s*TicketPriceForHourCommand,/);
  const apply = bodyOf(edit, 'private applyDetail\\(\\)');
  assert.match(apply, /isActiveLocked\(this\.isCreate, dto\)/);
  assert.match(apply, /this\.tierWarning = tierWarningOf\(dto\);/);
  const create = bodyOf(edit, 'private async saveCreate\\(\\)');
  assert.match(create, /this\.service\.create\(buildCreatePayload\(this\.form\.getRawValue\(\)\)/);
  assert.match(create, /if \(!m\.ok\) return res;/);
  assert.match(create, /this\.data\.dto = dto;\s*this\.data\.command = new TicketPriceForHourCommand\(dto\);\s*this\.form\.patchValue\(this\.data\.command\);\s*this\.form\.markAsPristine\(\);\s*this\.applyDetail\(\);\s*return null;\s*\n  \}$/);
});

test('M4 · DỮ LIỆU CŨ: Lưu khi sửa ĐỌC LẠI getById trước, quyết định bằng hàm thuần, gửi true thì tìm tiêu đề bật khác (dừng khi Huỷ / không đọc được) TRƯỚC khi gọi Edit', () => {
  const save = bodyOf(edit, 'private async saveEdit\\(\\)');
  assert.match(save, /const read = await firstValueFrom\(this\.service\.getById\(this\.headerId\)\);\s*const readResult = this\.responseAdapter\.mutation\(read\);\s*const fresh = readResult\.ok \? this\.responseAdapter\.payload<TicketPriceForHourDTO>\(read\) : null;\s*if \(!fresh\?\.id\) return readResult\.ok \? this\.errorResult\(this\.translate\.instant\('base\.msg-not-data'\)\) : read;/);
  assert.match(save, /const toggle = this\.form\.get\('isActive'\);\s*const decision = decideActive\(toggle\?\.value, toggle\?\.dirty === true, fresh\);\s*this\.data\.dto = fresh;\s*this\.applyDetail\(\);\s*const name = this\.form\.getRawValue\(\)\.name;/);
  assert.match(save, /if \(decision\.askOther\) \{/);
  assert.match(save, /searchPaged\(\{ roomTypeId: fresh\.roomTypeId, partnerGroupId: fresh\.partnerGroupId, isActive: true,/);
  assert.match(save, /const other = m\.ok \? findOtherActive<TicketPriceForHourDTO>\(this\.responseAdapter\.payload<unknown>\(res\), fresh\.id\) : undefined;\s*if \(other === undefined\) return this\.errorResult\(/);
  assert.match(save, /if \(other && !\(await this\.confirmActivate\([^;]*\)\)\) return null;/);
  assert.ok(save.indexOf('confirmActivate(') < save.indexOf('this.service.edit('), 'hỏi trước khi ghi');
  assert.match(save, /return firstValueFrom\(this\.service\.edit\(buildEditPayload\(\{ name, isActive: decision\.isActive \}, fresh\) as TicketPriceForHourCommand\)\);\s*\n  \}$/);
  assert.ok(!/this\.data\.dto!/.test(save), 'không dùng bản lúc mở hộp');
  assert.match(bodyOf(edit, 'private async confirmActivate\\('), /return !!\(await firstValueFrom\(ref\.afterClosed\(\)\)\);/);
});

test('M2 · DỮ LIỆU CŨ: applyDetail đồng bộ giá trị công tắc theo bản vừa đọc khi người dùng chưa chạm, rồi mới khoá / mở và chụp lại controlOptions', () => {
  assert.match(bodyOf(edit, 'private applyDetail\\(\\)'), /const locked = isActiveLocked\(this\.isCreate, dto\);\s*const next = syncActiveSwitch\(locked, toggle\.dirty, toggle\.value, dto\);\s*toggle\.setValue\(next\.value\);\s*if \(!next\.touched\) toggle\.markAsPristine\(\);\s*if \(locked\) toggle\.disable\(\); else toggle\.enable\(\);\s*this\.updateControlOptionsValueByName\('isActive'\);/);
});

test('R-04-02-48 · DỮ LIỆU CŨ (ô Tên): applyDetail đồng bộ ô Tên theo bản vừa đọc khi người dùng chưa sửa (dirty); Lưu lấy tên SAU khi áp bản mới; không chỗ nào khác ghi / đặt lại dấu của ô', () => {
  const apply = bodyOf(edit, 'private applyDetail\\(\\)');
  assert.match(apply, /const dto = this\.data\?\.dto;[\s\S]*?const nameBox = this\.form\.get\('name'\);\s*if \(nameBox\) \{\s*const name = decideName\(nameBox\.value, nameBox\.dirty, dto\);\s*if \(name !== nameBox\.value\) nameBox\.setValue\(name\);\s*\}/);
  const save = bodyOf(edit, 'private async saveEdit\\(\\)');
  assert.match(save, /this\.data\.dto = fresh;\s*this\.applyDetail\(\);\s*const name = this\.form\.getRawValue\(\)\.name;/);
  assert.equal((save.match(/\bname =/g) ?? []).length, 1, 'tên gửi đi chỉ lấy một lần, sau applyDetail');
  assert.match(bodyOf(edit, 'reloadDetail\\(\\): void \\{'), /this\.data\.dto = dto;\s*this\.applyDetail\(\);/);
  assert.ok(!/nameBox\.(markAs|reset|patchValue)|get\('name'\)\??\.(markAs|reset|setValue|patchValue)/.test(edit), 'ô Tên không bị đánh dấu / đặt lại ngoài applyDetail');
  assert.match(editHtml, /<ct-textbox \[options\]="controlOptions\.name"/);
  assert.match(edit, /import \{[^}]*\bdecideName\b[^}]*\} from '\.\.\/ticket-price-for-hour\.util';/);
});

test('M7: xoá tiêu đề đi qua [beforeDelete] đọc lại số mốc bằng getById VỪA GỌI, câu chặn nêu N, fail-closed', () => {
  assert.match(editHtml, /<g-dialog-footer \[form\]="form" \[data\]="data" \[roleDelete\]="data\.roleKey\.Delete" \[roleEdit\]="data\.roleKey\.Edit" \[deleteApi\]="deleteApi" \[beforeDelete\]="checkDelete" \[confirmMessage\]="deleteConfirmMessage" \[saveApi\]="saveApi" \[hideSaveNew\]="true"/);
  const gate = bodyOf(edit, 'checkDelete = async');
  assert.match(gate, /const res = await firstValueFrom\(this\.service\.getById\(id\)\);\s*const m = this\.responseAdapter\.mutation\(res\);\s*const total = m\.ok \? itemCountOf\(this\.responseAdapter\.payload<TicketPriceForHourDTO>\(res\)\) : null;/);
  assert.match(gate, /if \(total === null\) return \{ ok: false/);
  assert.match(gate, /total > 0 \? \{ ok: false, message: this\.translate\.instant\('ticket-price-for-hour\.deleteBlocked', \{ n: total \}\) \} : \{ ok: true \}/);
  assert.ok(!/this\.data/.test(gate), 'không dùng dto cũ của hộp');
});

test('lessons #3 · M2: ghi mốc xong hộp cha ĐỌC LẠI bản chi tiết và áp vào hộp (số mốc, cảnh báo, khoá công tắc)', () => {
  assert.match(edit, /get headerId\(\): number \{ return this\.data\?\.dto\?\.id \?\? 0; \}/);
  assert.match(bodyOf(edit, 'reloadDetail\\(\\): void \\{'),
    /const id = this\.headerId;\s*if \(!id\) return;\s*this\.service\.getById\(id\)\.pipe\(takeUntilDestroyed\(this\.destroyRef\)\)\.subscribe\(\(res\) => \{\s*if \(!this\.responseAdapter\.mutation\(res\)\.ok\) return;\s*const dto = this\.responseAdapter\.payload<TicketPriceForHourDTO>\(res\);\s*if \(!dto\) return;\s*this\.data\.dto = dto;\s*this\.applyDetail\(\);\s*\}\);/);
});

test('Lưới mốc: đọc theo tiêu đề, không gọi khi chưa có Id, đổi cha thì tải lại, cột Giờ + bảy giá, không CSS riêng, cảnh báo + ghi chú giá mới', () => {
  assert.match(item, /return this\.service\.item_searchPaged\(this\._parentId, this\.convertArrayParamsToString\(this\.params\)\);/);
  assert.match(item, /override initCheckParrams\(\): boolean \{ return this\._parentId > 0; \}/);
  assert.match(item, /if \(next > 0 && this\.initialized\) this\.search\(\);/);
  assert.match(service, /getHeaders\(\{ \.\.\.params, ticketPriceForHourId: headerId \}\)/);
  assert.match(item, /override isAutoHeightTable = false;/);
  for (const text of [list, edit, item, itemEdit, setting]) assert.ok(!/styleUrl|styleUrls|styles:/.test(text), 'KHÔNG CSS riêng');
  assert.match(item, /col\('hour', \{[^}]*cellText\(\) \}\),\s*\.\.\.HOUR_PRICE_FIELDS\.map\(\(field\) => col\(field, \{[^}]*cell: \{ type: 'price' \}/);
  assert.match(itemHtml, /@if \(warning\) \{\s*<div class="g-note g-note--warn">[\s\S]*?\{\{ warning\.key \| translate: warning\.params \}\}/);
  assert.match(itemHtml, /ticket-price-for-hour\.item\.priceNote/);
});

test('lessons #3 · lưới mốc: xoá (hỏi M6 trước; thành công, bị từ chối, lỗi HTTP), đóng hộp mốc THẾ NÀO và «Tải lại» đều nạp lưới + báo hộp cha; nút gọi đúng hàm đúng quyền', () => {
  const remove = bodyOf(item, 'async removeItem\\(');
  assert.match(remove, /if \(!\(await firstValueFrom\(ref\.afterClosed\(\)\)\)\) return;\s*this\.service\.item_delete\(item\.id\)\.subscribe\(\{\s*next: \(res\) => \{\s*const m = this\.responseAdapter\.mutation\(res\);\s*if \(m\.ok\) this\.gSnack\.success\([^;]*\);\s*else this\.gSnack\.warn\([^;]*\);\s*this\.afterWrite\(\);\s*\},\s*error: \(\) => this\.afterWrite\(\),\s*\}\);\s*\n  \}$/);
  assert.match(bodyOf(item, '\\n  afterWrite\\(\\): void'), /this\.reload\(\);\s*this\.changed\.emit\(\);/);
  assert.match(item, /reload\(\): void \{ this\.searchPage\(\); \}/);
  assert.match(bodyOf(item, 'openItemDialog\\(item: '),
    /this\.openEditDialogAny\(\s*TicketPriceForHourItemEditComponent, item, 'dialog-lg',\s*\(\) => this\.afterWrite\(\),\s*\{ headerId: this\._parentId \},\s*\);/);
  assert.match(item, /editRow\(\(el: TicketPriceForHourItemDTO\) => this\.openItemDialog\(el\), this\.roleKey\.Edit\)/);
  assert.match(item, /rowBtn\('delete_outline', \(el: TicketPriceForHourItemDTO\) => this\.removeItem\(el\), \{[^\n]*role: this\.roleKey\.Delete/);
  assert.match(itemHtml, /\[roles-is\]="roleKey\.Edit" \(click\)="openItemDialog\(null\)"/);
  assert.match(itemHtml, /icon="refresh"[^>]*\(click\)="afterWrite\(\)"/);
  assert.match(itemHtml, /\(rowDblClick\)="hasRole\(roleKey\.Edit\) && openItemDialog\(\$event\)"/);
});

test('M3 / M5: ô tiền cho gõ số lẻ / số âm để validator TỪ CHỐI; giá bất thường so mốc của tiêu đề và hỏi «Vẫn lưu / Sửa lại» TRƯỚC khi ghi; nhánh Sửa / Thêm đúng; giá định dạng bằng fMoney', () => {
  assert.match(itemEditHtml, /<ct-field type="money" \[options\]="controlOptions\[field\]" \[maxDecimals\]="2" \[allowNegative\]="true"[^>]*\[note\]="zeroNote\(field\)"/);
  assert.ok(!/type="number"[^>]*price|ct-numberbox/.test(itemEditHtml), 'tiền dùng ct-money');
  assert.match(itemEdit, /const price = \(\) => \[null, \[Validators\.required, priceValidator\]\];/);
  assert.match(itemEdit, /priceSunday: price\(\), priceMonday: price\(\), priceTuesday: price\(\), priceWednesday: price\(\), priceThursday: price\(\), priceFriday: price\(\), priceSaturday: price\(\),/);
  assert.match(itemEdit, /rangeWithMessage\(HOUR_MIN, HOUR_MAX, 'ticket-price-for-hour\.hourInvalid'\), patternWithMessage\(/);
  assert.match(bodyOf(itemEdit, 'override saveApi ='), /if \(!this\.form\?\.valid\) return this\.errorResult\([^;]*\);\s*return this\.saveItem\(isEdit\);\s*\n  \}/);
  const save = bodyOf(itemEdit, 'private async saveItem\\(');
  assert.match(save, /const value = this\.form\.getRawValue\(\);\s*const id = isEdit \? this\.data\.dto!\.id : null;/);
  assert.match(save, /item_searchPaged\(this\.data\.headerId, \{ pageIndex: 1, pageSize: HOUR_ITEM_COMPARE_SIZE \}\)/);
  assert.match(save, /const warnings = findAbnormalPrices\(\{ \.\.\.value, id \}, siblings\);\s*if \(warnings\.length && !\(await this\.confirmAbnormal\(warnings\)\)\) return null;\s*const payload = buildItemPayload\(value, \{ headerId: this\.data\.headerId, id \}\);\s*return firstValueFrom\(isEdit \? this\.service\.item_edit\(payload\) : this\.service\.item_create\(payload\)\);/);
  assert.match(itemEdit, /return this\.service\.item_getById\(this\.data\.dto!\.id\);/);
  assert.match(bodyOf(itemEdit, 'private async confirmAbnormal\\('), /return !!\(await firstValueFrom\(ref\.afterClosed\(\)\)\);/);
  assert.match(itemEdit, /import \{ fMoney \} from '@core\/utils\/money\.util';/);
  const line = bodyOf(itemEdit, 'private warningLine\\(');
  assert.match(line, /price: fMoney\(warning\.price\)/);
  assert.match(line, /higherPrice: fMoney\(warning\.higherPrice\),\s*lower: warning\.lowerHour, lowerPrice: fMoney\(warning\.lowerPrice\),/);
  assert.ok(!/roleDelete|deleteApi/.test(itemEditHtml), 'xoá mốc chỉ ở nút dòng');
  assert.match(itemEditHtml, /<g-dialog-footer \[form\]="form" \[data\]="data" \[roleEdit\]="data\.roleKey\.Edit" \[saveApi\]="saveApi"/);
  assert.match(service, /item_create\(command[\s\S]*?this\.http\.post<[^\n]*\/TicketPriceForHourItem\/Create`, command\)/);
  assert.match(service, /item_edit\(command[\s\S]*?this\.http\.put<[^\n]*\/TicketPriceForHourItem\/Edit`, command\)/);
  assert.match(service, /item_delete\(id[\s\S]*?this\.http\.delete<[^\n]*\/TicketPriceForHourItem\/Delete\/\$\{id\}`\)/);
});

test('M8: nạp bằng GetSetting, khoá khi chưa đổi / chưa nạp được (lỗi mức form + chụp giá trị sau khi nạp), lỗi ô chọn hiện dưới nhóm nút, không nút Xoá', () => {
  assert.match(setting, /\{ validators: \[\(group: AbstractControl\) => settingUnchangedError\(this\.baseline, \(group as FormGroup\)\.getRawValue\(\)\)\] \}/);
  assert.match(setting, /override detailApi\(\) \{\s*return this\.service\.getSetting\(\);\s*\}/);
  assert.match(bodyOf(setting, '\\n  ngOnInit\\(\\)'), /\(form, rs, data\) => this\.captureBaseline\(rs\),\s*TicketPriceHourSettingCommand,/);
  assert.match(bodyOf(setting, 'private captureBaseline\\('), /this\.baseline = this\.responseAdapter\.mutation\(rs\)\.ok \? buildSettingPayload\(this\.form\.getRawValue\(\)\) : null;\s*this\.form\.updateValueAndValidity\(\);/);
  assert.match(setting, /hourTierMode: \[null, \[Validators\.required\]\],/);
  assert.match(setting, /hourToDayAfterHours: \[null, \[rangeWithMessage\(HOUR_TO_DAY_MIN, HOUR_TO_DAY_MAX, 'ticket-price-for-hour\.toDayHoursInvalid'\), patternWithMessage\(/);
  assert.match(settingHtml, /<ct-field type="radio" \[options\]="controlOptions\.hourTierMode" \[dataSource\]="tierModes" \/>\s*@if \(tierModeError\) \{\s*<mat-error>\{\{ tierModeError \}\}<\/mat-error>/);
  assert.match(bodyOf(setting, 'get tierModeError\\(\\)'), /const server = ctrl\?\.errors\?\.\['server'\];\s*if \(typeof server === 'string'\) return server;/);
  // Ô CHỮ có chủ đích: ô số của trình duyệt trả TRỐNG khi gõ chữ không đọc được ⇒ sẽ thành «không chuyển» lặng lẽ.
  assert.match(settingHtml, /<ct-field type="text" \[options\]="controlOptions\.hourToDayAfterHours"[^>]*note="ticket-price-for-hour\.setting\.toDayNote"/);
  assert.ok(!/type="number"/.test(settingHtml));
  assert.match(settingHtml, /<g-dialog-footer \[form\]="form" \[data\]="data" \[roleEdit\]="data\.roleKey\.Edit" \[saveApi\]="saveApi" \[hideSaveNew\]="true"/);
  assert.ok(!/roleDelete|deleteApi/.test(settingHtml));
  assert.match(model, /export const HOUR_TO_DAY_MIN = 1;/);
  assert.match(model, /export const HOUR_TO_DAY_MAX = 24;/);
});

test('M8 / M9: lưu gửi đủ hai trường bằng PUT SaveSetting; chỉ khi thành công và có cảnh báo mới hiện hộp một nút «Đóng», rồi trả phản hồi cho footer', () => {
  assert.match(bodyOf(setting, 'override saveApi ='), /if \(!this\.form\?\.valid\) return this\.errorResult\([^;]*\);\s*return this\.saveSetting\(\);\s*\n  \}/);
  const save = bodyOf(setting, 'private async saveSetting\\(\\)');
  assert.match(save, /const res = await firstValueFrom\(this\.service\.saveSetting\(buildSettingPayload\(this\.form\.getRawValue\(\)\)\)\);\s*if \(!this\.responseAdapter\.mutation\(res\)\.ok\) return res;/);
  assert.match(save, /const lines = settingWarningLines\(saved\?\.warnings\);\s*if \(lines\.length\) await this\.showWarnings\(lines\);\s*return res;/);
  const show = bodyOf(setting, 'private async showWarnings\\(');
  assert.match(show, /hideCancel: true,/);
  assert.match(show, /'text' in line \? line\.text : this\.translate\.instant\(line\.key, line\.params\)/);
  assert.match(show, /message: text\.join\('\\n'\),/);
  assert.match(service, /saveSetting\(command[\s\S]*?this\.applyMutationPipe\(this\.http\.put<[^\n]*this\.url \+ '\/SaveSetting', command\)\)/);
});

test('lessons #3 · lưu tiêu đề: footer gọi saveApi; form sai thì không ghi; Sửa đi saveEdit, Thêm đi saveCreate', () => {
  assert.match(bodyOf(edit, 'override saveApi ='), /if \(!this\.form\?\.valid\) return this\.errorResult\([^;]*\);\s*return isEdit \? this\.saveEdit\(\) : this\.saveCreate\(\);\s*\n  \}/);
});

test('quyền fail-closed ở hai lưới', () => {
  for (const text of [list, item]) assert.match(bodyOf(text, 'override initGetRoleKey\\(\\)'), /for \(const a of \['Index', 'Edit', 'Delete'\]\) this\.roleKey\[a\] \?\?= `__no-role-\$\{a\}__`;/);
});

test('i18n: vi / en cùng bộ khoá; mọi khoá mã dùng (kể cả khoá ghép theo tên ô / chế độ) đều có ở vi.json', () => {
  const vi = i18n('vi');
  const keys = new Set(leaves(vi));
  assert.deepEqual(leaves(i18n('en')), leaves(vi));
  const used = new Set();
  for (const text of [...all, read('ticket-price-for-hour.util.ts')]) for (const m of text.matchAll(/['"`]ticket-price-for-hour\.([A-Za-z0-9_.-]+[A-Za-z0-9])['"`]/g)) used.add(m[1]);
  for (const field of ['priceSunday', 'priceMonday', 'priceTuesday', 'priceWednesday', 'priceThursday', 'priceFriday', 'priceSaturday', 'summary.mode-0', 'summary.mode-1', 'summary.line', 'hourTierMode', 'hourToDayAfterHours', 'name', 'isActive', 'isActive-label', 'hour', 'roomTypeName', 'partnerGroupName', 'bulkDeleteTitle', 'bulkDeleteMessage', 'helpTitle', 'helpBody', 'title', 'title-l']) used.add(field);
  const missing = [...used].filter((k) => !keys.has(k) && ![...keys].some((x) => x.startsWith(`${k}.`)));
  assert.deepEqual(missing, []);
});
