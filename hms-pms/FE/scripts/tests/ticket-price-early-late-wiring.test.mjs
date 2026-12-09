// =============================================================================
// ticket-price-early-late-wiring.test.mjs — canh NỐI DÂY giữa component / mẫu HTML và hàm thuần / API (đọc mã nguồn bằng chuỗi — component cần Angular nên không dựng được trong node):
//   (1) quyết định đã chốt dễ bị sửa vô ý: KHÔNG Xuất / Nhập Excel, hàng loạt chỉ «Ngừng hoạt động» + «Xóa», không Bật hàng loạt, không CSS riêng;
//   (2) ô lọc tiêu đề cột gọi đúng API + tham số; lưới mốc đọc theo tiêu đề + loại; hai tab; lưu hai bước; hỏi M4 / M5 / M6 trước khi ghi; xoá tiêu đề đi qua [beforeDelete];
//   (3) i18n: mọi khoá `ticket-price-early-late.*` mà mã dùng đều có ở vi.json, vi / en cùng bộ khoá lá; khoá ô lọc của lõi mang hậu tố `_find` (lessons #1).
//   Giới hạn nói thẳng: kiểm CHUỖI, không dựng component, hình trên trình duyệt CHƯA KIỂM.
//   Đột biến thử trên BẢN SAO (không sửa mã thật): đặt `EAL_WIRING_DIR` (thư mục module) và `EAL_WIRING_ROUTES` (main.routes.ts) trỏ tới bản sao đã bị phá.
//   Chạy: `node --test scripts/tests/ticket-price-early-late-wiring.test.mjs`.
// =============================================================================

import test from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import { APP } from './_ts-loader.mjs';

const DIR = process.env.EAL_WIRING_DIR || join(APP, 'features', 'main', 'ticket-price-early-late');
const ROUTES_FILE = process.env.EAL_WIRING_ROUTES || join(APP, 'features', 'main', 'main.routes.ts');
// Bỏ chú thích khối, chú thích dòng và `<!-- -->` để chỉ soi MÃ.
const code = (text) => text.replace(/<!--[\s\S]*?-->/g, '').replace(/\/\*[\s\S]*?\*\//g, '').replace(/^\s*\/\/.*$/gm, '').replace(/\s\/\/.*$/gm, '');
const read = (...p) => code(readFileSync(join(DIR, ...p), 'utf8'));

const list = read('ticket-price-early-late.component.ts');
const listHtml = read('ticket-price-early-late.component.html');
const service = read('ticket-price-early-late.service.ts');
const model = read('ticket-price-early-late.model.ts');
const edit = read('edit', 'ticket-price-early-late-edit.component.ts');
const editHtml = read('edit', 'ticket-price-early-late-edit.component.html');
const item = read('item', 'ticket-price-early-late-item.component.ts');
const itemHtml = read('item', 'ticket-price-early-late-item.component.html');
const itemEdit = read('item-edit', 'ticket-price-early-late-item-edit.component.ts');
const itemEditHtml = read('item-edit', 'ticket-price-early-late-item-edit.component.html');
const all = [list, listHtml, service, edit, editHtml, item, itemHtml, itemEdit, itemEditHtml];

/** Danh sách khoá lá của đối tượng i18n (đường dẫn chấm), đã sắp. */
const leaves = (obj, prefix = '') => Object.entries(obj).flatMap(([k, v]) => (v !== null && typeof v === 'object' ? leaves(v, `${prefix}${k}.`) : [`${prefix}${k}`])).sort();
const i18n = (lang) => JSON.parse(readFileSync(join(DIR, 'i18n', `${lang}.json`), 'utf8'))['ticket-price-early-late'];
/** Thân hàm từ `signature` tới dòng đóng `}` thụt lề `indent` đầu tiên. */
const bodyOf = (text, signature, indent = '  ') => new RegExp(`${signature}[\\s\\S]*?\\n${indent}\\}`).exec(text)?.[0] ?? '';

test('route đúng RouterLink của SSO và tải đúng component', () => {
  const routes = code(readFileSync(ROUTES_FILE, 'utf8'));
  assert.match(routes, /path: 'ticket-price-early-late',\s*loadComponent: \(\) => import\('\.\/ticket-price-early-late\/ticket-price-early-late\.component'\)\.then\(c => c\.TicketPriceEarlyLateComponent\)/);
  assert.match(list, /override moduleName = 'TicketPriceEarlyLate';/);
  assert.match(service, /serverAPI \+ '\/api\/main\/TicketPriceEarlyLate'\)/);
});

test('dev chốt 2026-11-27: KHÔNG Xuất / Nhập Excel; hàng loạt CHỈ «Ngừng hoạt động» (Edit) + «Xóa» (Delete, cuối); không Bật hàng loạt; không nút xoá ở dòng', () => {
  for (const text of all) assert.ok(!/exportBtn|importBtn|exportSelected|exportExcel|openImportDialog|roleKey\.Export|\/Export|\/Import|batchActivate|BatchActivate/.test(text));
  const bulk = bodyOf(list, 'get bulkActions\\(\\)');
  assert.match(bulk, /bulkBtn\('toggle_off', this\.translate\.instant\('ticket-price-early-late\.bulkDeactivate'\), \(\) => this\.bulkDeactivate\(\), \{ role: this\.roleKey\.Edit \}\)/);
  assert.ok(bulk.indexOf('bulkBtn(') < bulk.indexOf('deleteBulk('), 'mục phá huỷ đặt cuối');
  assert.match(bulk, /deleteBulk\(\(\) => this\.bulkDelete\(\), this\.roleKey\.Delete\)/);
  assert.equal((bulk.match(/bulkBtn\(/g) ?? []).length, 1);
  assert.match(list, /const turn = this\.hotelTurn;\s*this\.runBulk\([^;]*\(rows\) => this\.sameTurn\(turn, \(\) => this\.service\.batchDeactivate\(rows\)\)\);/);
  assert.match(service, /this\.batchAction\('\/BatchDeactivate', \{ selectedIds: ids, note \}\)/);
  assert.ok(!/deleteRow/.test(list));
  assert.ok(!/createCountConfirm|new MatDialog/.test(list), 'xoá hàng loạt dùng hộp của lõi (bulkDelete), không tự dựng');
});

test('M1: cột theo screens.yaml, ô lọc tiêu đề cột đúng API + tham số, chip bool theo isActive, cỡ trang 50', () => {
  const order = ['colSelect()', 'colStt()', "col('isActive'", "col('name'", "col('roomTypeName'", "col('partnerGroupName'", "col('createdDate'", "col('updatedDate'", "col('id'", "col('createdUserObject'", "col('updatedUserObject'", 'colAction()'].map((n) => list.indexOf(n));
  assert.ok(order.every((i) => i >= 0), JSON.stringify(order));
  assert.deepEqual([...order].sort((a, b) => a - b), order, 'thứ tự cột sai');
  assert.match(list, /col\('roomTypeName', \{[^}]*sortable: false[^}]*findSelectApi\(EAL_ROOM_TYPE_FILTER_API, \{ param: 'roomTypeId' \}\)/);
  assert.match(list, /col\('partnerGroupName', \{[^}]*sortable: false[^}]*findSelectApi\(EAL_PARTNER_GROUP_FILTER_API, \{ param: 'partnerGroupId' \}\)/);
  assert.match(model, /EAL_ROOM_TYPE_FILTER_API = 'api\/main\/TicketPriceEarlyLate\/SearchRoomTypes';/);
  assert.match(model, /EAL_PARTNER_GROUP_FILTER_API = 'api\/main\/TicketPriceEarlyLate\/SearchPartnerGroups';/);
  assert.match(list, /col\('isActive', \{[^}]*cellStatus\('active'\)[^}]*findBool\(\)/);
  assert.match(list, /initStatusChips\(\{ param: 'isActive', boolParam: true, multi: false \}/);
  for (const name of ['id', 'createdUserObject', 'updatedUserObject']) assert.match(list, new RegExp(`col\\('${name}', \\{[^}]*hidden: true`));
  assert.match(model, /export const EAL_PAGE_SIZE = 50;/);
  assert.match(list, /get defaultPageSize\(\): number \{ return EAL_PAGE_SIZE; \}/);
  assert.match(list, /this\.historyPageAction/);
  assert.match(list, /this\.historyRowAction/);
});

test('lessons #1: không mẫu HTML nào so col.key === tên cột (khoá ô lọc của lõi là <cột>_find)', () => {
  for (const text of [listHtml, itemHtml, editHtml]) assert.ok(!/col\.key\s*===/.test(text));
});

test('M2: hai tab hai loại, lưới con nhận tiêu đề + loại + cảnh báo và báo lại; chưa lưu thì khoá kèm câu; ô loại phòng / nhóm chỉ ở hộp Thêm', () => {
  assert.match(editHtml, /gTab="checkIn">[\s\S]*?\[parentId\]="headerId" \[openedDepartment\]="openedDepartment" \[type\]="typeCheckIn" \[missingToHour\]="missingToHour\(typeCheckIn\)" \(changed\)="reloadDetail\(\)"/);
  assert.match(editHtml, /gTab="checkOut">[\s\S]*?\[parentId\]="headerId" \[openedDepartment\]="openedDepartment" \[type\]="typeCheckOut" \[missingToHour\]="missingToHour\(typeCheckOut\)" \(changed\)="reloadDetail\(\)"/);
  assert.match(edit, /readonly typeCheckIn = EAL_TYPE_CHECK_IN;/);
  assert.match(edit, /readonly typeCheckOut = EAL_TYPE_CHECK_OUT;/);
  assert.match(edit, /id: 'checkIn'[^\n]*disabled: locked[\s\S]*?id: 'checkOut'[^\n]*disabled: locked/);
  assert.match(editHtml, /ticket-price-early-late\.note\.saveFirst/);
  assert.match(editHtml, /@if \(isCreate\) \{\s*<ct-select-for-api \[dataSource\]="roomTypeApiUrl"[\s\S]*?<ct-select-for-api \[dataSource\]="partnerGroupApiUrl"[\s\S]*?\} @else \{\s*<ct-field \[options\]="controlOptions\.roomTypeName"/);
  assert.match(service, /get activeRoomTypeSearchUrl\(\): string \{ return `\$\{this\.url\}\/SearchActiveRoomTypes`; \}/);
  assert.match(service, /get activePartnerGroupSearchUrl\(\): string \{ return `\$\{this\.url\}\/SearchActivePartnerGroups`; \}/);
});

test('M2: khoá công tắc TRƯỚC khi base chụp controlOptions, đổi khoá tại chỗ phải cập nhật controlOptions; lưu lần đầu giữ hộp ([stayOpenOnCreate] của lõi) và không gửi isActive', () => {
  const init = bodyOf(edit, '\\n  ngOnInit\\(\\)');
  assert.ok(init.indexOf("this.form.get('isActive')?.disable()") >= 0 && init.indexOf("this.form.get('isActive')?.disable()") < init.indexOf('this.initFormWithDto('));
  assert.match(init, /\(form, rs, data\) => this\.applyDetail\(\)/);
  const apply = bodyOf(edit, 'private applyDetail\\(\\)');
  assert.match(apply, /isActiveLocked\(this\.isCreate, dto\)/);
  assert.match(apply, /toggle\.enable\(\)/);
  assert.match(apply, /this\.updateControlOptionsValueByName\('isActive'\)/);
  // UL22 (lõi 2026-11-30): hai bước do LÕI lo — footer [stayOpenOnCreate]: «Lưu» ở chế độ Thêm GIỮ hộp, chuyển sang Sửa tại chỗ (lõi đổ data.dto / data.command
  // bằng commandClass của initFormWithDto rồi nạp lại chi tiết qua lastCallback = applyDetail); thêm «Lưu và thêm mới». saveCreate chỉ gửi lệnh và trả NGUYÊN phong bì.
  const create = bodyOf(edit, 'private saveCreate\\(\\)');
  assert.match(create, /return firstValueFrom\(this\.service\.create\(buildCreatePayload\(this\.form\.getRawValue\(\)\) as TicketPriceEALCheckInCommand\)\);\s*\n  \}$/);
  assert.doesNotMatch(create, /return null|data\.command =|data\.dto =/, 'không tự chuyển chế độ — lõi lo');
  assert.match(editHtml, /<g-dialog-footer\b[^>]*\[stayOpenOnCreate\]="true"/);
  assert.doesNotMatch(editHtml, /hideSaveNew|saveLabel/);
  assert.doesNotMatch(edit, /get saveLabel\(\)/);
});

test('M4 · DỮ LIỆU CŨ: Lưu khi sửa ĐỌC LẠI getById trước, quyết định bằng hàm thuần, gửi true thì tìm tiêu đề bật khác (dừng khi Huỷ / không đọc được) TRƯỚC khi gọi Edit', () => {
  const save = bodyOf(edit, 'private async saveEdit\\(\\)');
  assert.match(save, /const read = await firstValueFrom\(this\.service\.getById\(this\.headerId\)\);\s*const readResult = this\.responseAdapter\.mutation\(read\);\s*const fresh = readResult\.ok \? this\.responseAdapter\.payload<TicketPriceEALCheckInDTO>\(read\) : null;\s*if \(!fresh\?\.id\) return readResult\.ok \? this\.errorResult\(this\.translate\.instant\('base\.msg-not-data'\)\) : read;/);
  assert.match(save, /const toggle = this\.form\.get\('isActive'\);\s*const decision = decideActive\(toggle\?\.value, toggle\?\.dirty === true, fresh\);\s*this\.data\.dto = fresh;\s*this\.applyDetail\(\);\s*const name = this\.form\.getRawValue\(\)\.name;/);
  assert.match(save, /if \(decision\.askOther\) \{/);
  assert.match(save, /searchPaged\(\{ roomTypeId: fresh\.roomTypeId, partnerGroupId: fresh\.partnerGroupId, isActive: true,/);
  assert.match(save, /const other = m\.ok \? findOtherActive<TicketPriceEALCheckInDTO>\(this\.responseAdapter\.payload<unknown>\(res\), fresh\.id\) : undefined;\s*if \(other === undefined\) return this\.errorResult\(/);
  assert.match(save, /if \(other && !\(await this\.confirmActivate\([^;]*\)\)\) return null;/);
  assert.ok(save.indexOf('confirmActivate(') < save.indexOf('this.service.edit('), 'hỏi trước khi ghi');
  assert.match(save, /if \(this\.hotelChanged\) return this\.hotelChangedResult\(\);\s*const res = await firstValueFrom\(this\.service\.edit\(withEditStamp\(buildEditPayload\(\{ name, isActive: decision\.isActive \}, fresh\), opened\) as unknown as TicketPriceEALCheckInCommand\)\);\s*const m = this\.responseAdapter\.mutation\(res\);\s*if \(!isStaleReply\(m\)\) return res;\s*this\.gSnack\.warn\(\{ title: m\.message \?\? '' \}\);\s*this\.cdr\.markForCheck\(\);\s*return null;\s*\n  \}$/);
  assert.ok(!/this\.data\.dto!/.test(save), 'không dùng bản lúc mở hộp');
  assert.match(bodyOf(edit, 'private async confirmActivate\\('), /return !!\(await firstValueFrom\(ref\.afterClosed\(\)\)\);/);
});

test('M2 · DỮ LIỆU CŨ: applyDetail đồng bộ giá trị công tắc theo bản vừa đọc khi người dùng chưa chạm, rồi mới khoá / mở và chụp lại controlOptions', () => {
  assert.match(bodyOf(edit, 'private applyDetail\\(\\)'), /const locked = isActiveLocked\(this\.isCreate, dto\);\s*const next = syncActiveSwitch\(locked, toggle\.dirty, toggle\.value, dto\);\s*toggle\.setValue\(next\.value\);\s*if \(!next\.touched\) toggle\.markAsPristine\(\);\s*if \(locked\) toggle\.disable\(\); else toggle\.enable\(\);\s*this\.updateControlOptionsValueByName\('isActive'\);/);
});

test('R-04-03-47 · DỮ LIỆU CŨ (ô Tên): applyDetail đồng bộ ô Tên theo bản vừa đọc khi người dùng chưa sửa (dirty); Lưu lấy tên SAU khi áp bản mới; không chỗ nào khác ghi / đặt lại dấu của ô', () => {
  const apply = bodyOf(edit, 'private applyDetail\\(\\)');
  assert.match(apply, /const dto = this\.data\?\.dto;[\s\S]*?const nameBox = this\.form\.get\('name'\);\s*if \(nameBox\) \{\s*const name = decideName\(nameBox\.value, nameBox\.dirty, dto\);\s*if \(name !== nameBox\.value\) nameBox\.setValue\(name\);\s*\}/);
  const save = bodyOf(edit, 'private async saveEdit\\(\\)');
  assert.match(save, /this\.data\.dto = fresh;\s*this\.applyDetail\(\);\s*const name = this\.form\.getRawValue\(\)\.name;/);
  assert.equal((save.match(/\bname =/g) ?? []).length, 1, 'tên gửi đi chỉ lấy một lần, sau applyDetail');
  assert.match(bodyOf(edit, 'reloadDetail\\(\\): void \\{'), /this\.data\.dto = dto;\s*this\.applyDetail\(\);/);
  assert.ok(!/nameBox\.(markAs|reset|patchValue)|get\('name'\)\??\.(markAs|reset|setValue|patchValue)/.test(edit), 'ô Tên không bị đánh dấu / đặt lại ngoài applyDetail');
  assert.match(editHtml, /<ct-textbox \[options\]="controlOptions\.name"/);
  assert.match(edit, /import \{[^}]*\bdecideName\b[^}]*\} from '\.\.\/ticket-price-early-late\.util';/);
});

test('M7: xoá tiêu đề đi qua [beforeDelete] đếm lại mốc, câu chặn nêu N, fail-closed', () => {
  assert.match(editHtml, /\[beforeDelete\]="checkDelete"/);
  assert.match(editHtml, /\[confirmMessage\]="deleteConfirmMessage"/);
  const gate = bodyOf(edit, 'checkDelete = async');
  assert.match(gate, /itemTotalOf\(/);
  assert.match(gate, /if \(total === null\) return \{ ok: false/);
  assert.match(gate, /total > 0 \? \{ ok: false, message: this\.translate\.instant\('ticket-price-early-late\.deleteBlocked', \{ n: total \}\) \} : \{ ok: true \}/);
});

test('Lưới mốc: đọc theo tiêu đề + loại, không gọi khi chưa có Id, không tệp CSS riêng; ghi xong nạp lại bảng và báo hộp cha; xoá hỏi M6 trước', () => {
  assert.match(item, /this\.service\.item_searchPaged\(this\._parentId, this\.type, this\.convertArrayParamsToString\(this\.params\)\)/);
  assert.match(item, /override initCheckParrams\(\): boolean \{ return this\._parentId > 0; \}/);
  assert.match(service, /getHeaders\(\{ \.\.\.params, ticketPriceEALCheckInId: headerId, type \}\)/);
  assert.match(item, /override isAutoHeightTable = false;/);
  for (const text of [list, edit, item, itemEdit]) assert.ok(!/styleUrl|styleUrls|styles:/.test(text), 'KHÔNG CSS riêng');
  const remove = bodyOf(item, 'async removeItem\\(');
  assert.ok(remove.indexOf('ConfirmationDialogComponent') >= 0 && remove.indexOf('if (!(await firstValueFrom(ref.afterClosed()))) return;') >= 0);
  assert.ok(remove.indexOf('afterClosed()') < remove.indexOf('item_delete('), 'hỏi trước khi xoá');
  assert.match(bodyOf(item, 'private afterWrite\\(\\)'), /this\.reload\(\);\s*this\.changed\.emit\(\);/);
  assert.match(item, /\{ headerId: this\._parentId, itemType: this\.type, openedDepartment: this\.openedDepartment \}/);
  assert.match(itemHtml, /ticket-price-early-late\.item\.priceNote/);
  assert.match(item, /\.\.\.EAL_PRICE_FIELDS\.map\(\(field\) => col\(field, \{[^}]*cell: \{ type: 'price' \}/);
});

test('M3 / M5: ô tiền 2 chữ số lẻ + validator từ chối; giá bất thường so mốc cùng loại và hỏi «Vẫn lưu / Sửa lại» TRƯỚC khi ghi', () => {
  assert.match(itemEditHtml, /<ct-field type="money" \[options\]="controlOptions\[field\]" \[maxDecimals\]="2"/);
  assert.ok(!/type="number"[^>]*price|ct-numberbox/.test(itemEditHtml), 'tiền dùng ct-money');
  assert.match(itemEdit, /const price = \(\) => \[null, \[Validators\.required, priceValidator\]\];/);
  assert.match(itemEdit, /rangeWithMessage\(EAL_HOUR_MIN, EAL_HOUR_MAX, 'ticket-price-early-late\.hourInvalid'\)/);
  const save = bodyOf(itemEdit, 'private async saveItem\\(');
  assert.match(save, /item_searchPaged\(this\.data\.headerId, this\.data\.itemType,/);
  assert.match(save, /findAbnormalPrices\(\{ \.\.\.value, id, type: this\.data\.itemType \}, siblings\)/);
  assert.match(save, /if \(warnings\.length && !\(await this\.confirmAbnormal\(warnings\)\)\) return null;/);
  assert.ok(save.indexOf('confirmAbnormal(') < save.indexOf('item_create('), 'hỏi trước khi ghi');
  assert.match(save, /if \(!isEdit\) return firstValueFrom\(this\.service\.item_create\(payload\)\);\s*const res = await firstValueFrom\(this\.service\.item_edit\(withTierStamp\(payload, this\.data\.dto\)\)\);\s*return isStaleReply\(this\.responseAdapter\.mutation\(res\)\) \? this\.reloadAfterStale\(res\) : res;/);
  assert.match(itemEdit, /return this\.service\.item_getById\(this\.data\.dto!\.id\);/);
  assert.ok(!/roleDelete|deleteApi/.test(itemEditHtml), 'xoá mốc chỉ ở nút dòng');
});

test('lessons #3 · M2: ghi mốc xong hộp cha ĐỌC LẠI bản chi tiết và áp vào hộp (số đếm tab, cảnh báo, khoá công tắc)', () => {
  assert.match(edit, /get headerId\(\): number \{ return this\.data\?\.dto\?\.id \?\? 0; \}/);
  assert.match(bodyOf(edit, 'reloadDetail\\(\\): void \\{'),
    /const id = this\.headerId;\s*if \(!id\) return;\s*this\.service\.getById\(id\)\.pipe\(takeUntilDestroyed\(this\.destroyRef\)\)\.subscribe\(\(res\) => \{\s*if \(!this\.responseAdapter\.mutation\(res\)\.ok\) return;\s*const dto = this\.responseAdapter\.payload<TicketPriceEALCheckInDTO>\(res\);\s*if \(!dto\) return;\s*this\.data\.dto = dto;\s*this\.applyDetail\(\);\s*\}\);/);
});

test('lessons #3 · lưới mốc: xoá (thành công, bị từ chối, lỗi HTTP) và đóng hộp mốc THẾ NÀO cũng gọi afterWrite; nút dòng / nút Thêm / nhấp đúp gọi đúng hàm đúng quyền', () => {
  assert.match(bodyOf(item, 'async removeItem\\('),
    /this\.service\.item_delete\(item\.id\)\.subscribe\(\{\s*next: \(res\) => \{\s*const m = this\.responseAdapter\.mutation\(res\);\s*if \(m\.ok\) this\.gSnack\.success\([^;]*\);\s*else this\.gSnack\.warn\([^;]*\);\s*this\.afterWrite\(\);\s*\},\s*error: \(\) => this\.afterWrite\(\),\s*\}\);\s*\n  \}$/);
  assert.match(bodyOf(item, 'openItemDialog\\(item: '),
    /this\.openEditDialogAny\(\s*TicketPriceEarlyLateItemEditComponent, item, 'dialog-lg',\s*\(\) => this\.afterWrite\(\),\s*\{ headerId: this\._parentId, itemType: this\.type, openedDepartment: this\.openedDepartment \},\s*\);/);
  assert.match(item, /editRow\(\(el: TicketPriceEALCheckInItemDTO\) => this\.openItemDialog\(el\), this\.roleKey\.Edit\)/);
  assert.match(item, /rowBtn\('delete_outline', \(el: TicketPriceEALCheckInItemDTO\) => this\.removeItem\(el\), \{[^\n]*role: this\.roleKey\.Delete/);
  assert.match(itemHtml, /\[roles-is\]="roleKey\.Edit" \(click\)="openItemDialog\(null\)"/);
  assert.match(itemHtml, /\(click\)="reload\(\)"/);
  assert.match(itemHtml, /\(rowDblClick\)="hasRole\(roleKey\.Edit\) && openItemDialog\(\$event\)"/);
  assert.match(item, /reload\(\): void \{ this\.searchPage\(\); \}/);
});

test('lessons #3 · M7: số mốc trước khi xoá lấy từ phản hồi getById VỪA ĐỌC, không từ bản đang mở trong hộp', () => {
  const gate = bodyOf(edit, 'checkDelete = async');
  assert.match(gate, /const res = await firstValueFrom\(this\.service\.getById\(id\)\);\s*const m = this\.responseAdapter\.mutation\(res\);\s*const total = m\.ok \? itemTotalOf\(this\.responseAdapter\.payload<TicketPriceEALCheckInDTO>\(res\)\) : null;/);
  assert.ok(!/this\.data/.test(gate), 'không dùng dto cũ của hộp');
});

test('lessons #3 · lưu: footer gọi saveApi; Sửa đi saveEdit / item_edit, Thêm đi saveCreate / item_create; thân lệnh mốc nhận tiêu đề + loại THẬT của hộp', () => {
  for (const html of [editHtml, itemEditHtml]) assert.match(html, /<g-dialog-footer \[form\]="form" \[data\]="data"[^>]*\[saveApi\]="saveApi"/);
  assert.match(bodyOf(edit, 'override saveApi ='), /if \(!this\.form\?\.valid\) return this\.errorResult\([^;]*\);\s*return isEdit \? this\.saveEdit\(\) : this\.saveCreate\(\);\s*\n  \}/);
  assert.match(bodyOf(edit, 'private async saveEdit\\(\\)'), /const read = await firstValueFrom[\s\S]*const res = await firstValueFrom\(this\.service\.edit\(withEditStamp\(buildEditPayload\(\{ name, isActive: decision\.isActive \}, fresh\), opened\) as unknown as TicketPriceEALCheckInCommand\)\);/);
  assert.match(bodyOf(edit, 'private saveCreate\\(\\)'), /this\.service\.create\(buildCreatePayload\(this\.form\.getRawValue\(\)\) as TicketPriceEALCheckInCommand\)/);
  assert.match(edit, /\(form, rs, data\) => this\.applyDetail\(\),\s*TicketPriceEALCheckInCommand,/, 'lõi chuyển sang Sửa tại chỗ cần commandClass + lastCallback của initFormWithDto');
  assert.match(bodyOf(itemEdit, 'override saveApi ='), /if \(!this\.form\?\.valid\) return this\.errorResult\([^;]*\);\s*return this\.saveItem\(isEdit\);\s*\n  \}/);
  const save = bodyOf(itemEdit, 'private async saveItem\\(');
  assert.match(save, /const value = this\.form\.getRawValue\(\);\s*const id = isEdit \? this\.data\.dto!\.id : null;/);
  assert.match(save, /const payload = buildItemPayload\(value, \{ headerId: this\.data\.headerId, type: this\.data\.itemType, id \}\);\s*if \(!isEdit\) return firstValueFrom\(this\.service\.item_create\(payload\)\);\s*const res = await firstValueFrom\(this\.service\.item_edit\(withTierStamp\(payload, this\.data\.dto\)\)\);/);
  assert.match(service, /item_create\(command[\s\S]*?this\.http\.post<[^\n]*\/TicketPriceEALCheckInItem\/Create`, command\)/);
  assert.match(service, /item_edit\(command[\s\S]*?this\.http\.put<[^\n]*\/TicketPriceEALCheckInItem\/Edit`, command\)/);
  assert.match(service, /item_delete\(id[\s\S]*?this\.http\.delete<[^\n]*\/TicketPriceEALCheckInItem\/Delete\/\$\{id\}`\)/);
  for (const text of [bodyOf(edit, 'private async confirmActivate\\('), bodyOf(itemEdit, 'private async confirmAbnormal\\(')]) assert.match(text, /return !!\(await firstValueFrom\(ref\.afterClosed\(\)\)\);/);
});

test('M3 / M5: ô tiền cho gõ số âm để validator TỪ CHỐI (không lặng lẽ bỏ dấu); giá trong hộp M5 định dạng bằng fMoney của lõi', () => {
  assert.match(itemEditHtml, /<ct-field type="money" \[options\]="controlOptions\[field\]" \[maxDecimals\]="2" \[allowNegative\]="true"/);
  assert.match(itemEdit, /import \{ fMoney \} from '@core\/utils\/money\.util';/);
  const line = bodyOf(itemEdit, 'private warningLine\\(');
  assert.match(line, /price: fMoney\(warning\.price\)/);
  assert.match(line, /higherPrice: fMoney\(warning\.higherPrice\),\s*lower: warning\.lowerHour, lowerPrice: fMoney\(warning\.lowerPrice\),/);
});

test('i18n: vi / en cùng bộ khoá; mọi khoá mã dùng (kể cả khoá ghép theo tên ô / chế độ) đều có ở vi.json', () => {
  const vi = i18n('vi');
  const keys = new Set(leaves(vi));
  assert.deepEqual(leaves(i18n('en')), leaves(vi));
  const used = new Set();
  for (const text of all) for (const m of text.matchAll(/['"]ticket-price-early-late\.([A-Za-z0-9_.-]+[A-Za-z0-9])['"]/g)) used.add(m[1]);
  for (const field of ['priceSunday', 'priceMonday', 'priceTuesday', 'priceWednesday', 'priceThursday', 'priceFriday', 'priceSaturday', 'hourTierMode-0', 'hourTierMode-1', 'bulkDeleteTitle', 'bulkDeleteMessage', 'helpTitle', 'helpBody']) used.add(field);
  const missing = [...used].filter((k) => !keys.has(k) && ![...keys].some((x) => x.startsWith(`${k}.`)));
  // `ticket-price-early-late.hourTierMode-` là khoá ghép (đã liệt kê hai khoá thật ở trên).
  assert.deepEqual(missing.filter((k) => k !== 'hourTierMode'), []);
});

// ─── A-142 (Dev chốt theo đề xuất reviewer 2026-12-03): đổi khách sạn + khoá lạc quan. Mỗi luật có CA ĐỘT BIẾN trên bản sao chuỗi (phá đúng dòng canh ⇒ biểu thức phải hụt). ───

/** Bản sao đã phá: thay \`from\` bằng \`to\` (phải có \`from\` — nếu không, ca đột biến vô nghĩa). */
const mutate = (text, from, to = '') => { assert.ok(text.includes(from), 'ca đột biến phải chạm mã thật: ' + from); return text.replace(from, to); };

test('A-142 · lưới: đổi khách sạn tăng hotelTurn, bỏ dữ liệu + bộ lọc của khách sạn cũ; lô bắt đầu ở lượt cũ báo hotelChanged và KHÔNG gửi; cột Hoạt động không độ rộng tay', () => {
  const ctx = /protected override onContextChanged\(change: ContextChange\) \{\s*if \(change\.kind !== 'account'\) return;\s*this\.reloadForHotel\(\);\s*\}/;
  assert.match(list, ctx);
  const reload = /if \(department === this\.loadedDepartment\) \{\s*this\.search\(\);\s*return;\s*\}\s*this\.loadedDepartment = department;\s*this\.hotelTurn\+\+;\s*this\.listData = \[\];\s*this\.selection\.clear\(\);[\s\S]*?this\.setDefaultFind\(\);/;
  assert.match(list, reload);
  const turn = /if \(turn === this\.hotelTurn\) return call\(\);\s*this\.gSnack\.warn\(\{ title: this\.translate\.instant\('ticket-price-early-late\.hotelChanged'\) \}\);\s*return EMPTY;/;
  assert.match(list, turn);
  const confirm = /protected override confirmBulk\([\s\S]*?\): void \{\s*const turn = this\.hotelTurn;\s*super\.confirmBulk\(label, dialogData, \(ids, note\) => this\.sameTurn\(turn, \(\) => apiCall\(ids, note\)\)\);\s*\}/;
  assert.match(list, confirm);
  assert.match(list, /col\('isActive', \{ cell: cellStatus\('active'\), find: findBool\(\) \}\)/);
  // ĐỘT BIẾN
  assert.doesNotMatch(mutate(list, 'this.reloadForHotel();'), ctx);
  assert.doesNotMatch(mutate(list, 'this.hotelTurn++;'), reload);
  assert.doesNotMatch(mutate(list, 'if (turn === this.hotelTurn) return call();', 'return call();'), turn);
  assert.doesNotMatch(mutate(list, '(ids, note) => this.sameTurn(turn, () => apiCall(ids, note))', 'apiCall'), confirm);
});

test('A-141 / A-142 · hộp tiêu đề: mốc lấy từ bản LÚC MỞ (trước khi đọc lại), hotelChanged chặn Lưu / Xoá; hộp mốc gửi bản chụp giá lúc mở + nạp lại khi ERR-STATE', () => {
  const save = bodyOf(edit, 'private async saveEdit\\(\\)');
  assert.ok(save.indexOf('const opened = this.data.dto;') >= 0 && save.indexOf('const opened = this.data.dto;') < save.indexOf('this.service.getById('), 'chụp bản lúc mở TRƯỚC khi đọc lại');
  assert.doesNotMatch(mutate(save, 'fresh), opened)', 'fresh), fresh)'), /withEditStamp\(buildEditPayload\([^)]*\), opened\)/, 'mốc lấy nhầm bản vừa đọc lại');
  const guard = /override saveApi = \(isEdit: boolean\): any => \{\s*if \(this\.hotelChanged\) return this\.hotelChangedResult\(\);/;
  assert.match(edit, guard);
  assert.doesNotMatch(mutate(edit, '    if (this.hotelChanged) return this.hotelChangedResult();\n    if (!this.form?.valid)', '    if (!this.form?.valid)'), guard);
  assert.match(edit, /if \(change\.kind === 'account' && !sameHotel\(this\.openedDepartment, this\.roleContext\.currentDepartment\)\) this\.hotelChanged = true;/);
  assert.match(bodyOf(edit, 'override deleteApi ='), /if \(this\.hotelChanged\) \{ this\.gSnack\.warn\([^;]*\); done\(null\); return; \}/);
  assert.match(bodyOf(itemEdit, 'private async reloadAfterStale\\('), /await this\.reloadDetailAfterCreate\(\);/);
});

test('A-142 · i18n: hotelChanged cùng câu vi / en với floor (một nghĩa — một câu)', () => {
  const floor = (lang) => JSON.parse(readFileSync(join(APP, 'features', 'main', 'floor', 'i18n', lang + '.json'), 'utf8')).floor.hotelChanged;
  for (const lang of ['vi', 'en']) assert.equal(i18n(lang).hotelChanged, floor(lang), lang);
});

/** Bản sao đã phá bằng biểu thức (dòng có chú thích cuối dòng — `code()` để lại khoảng trắng nên không thay chuỗi trần được). */
const mutateRe = (text, re, to = '') => { assert.match(text, re, 'ca đột biến phải chạm mã thật: ' + re); return text.replace(re, to); };

test('A-143 · lưới mốc + hộp mốc: khách sạn đổi so với lúc mở hộp cha ⇒ KHÔNG mở hộp mốc, KHÔNG xoá mốc, KHÔNG lưu mốc; báo ticket-price-early-late.hotelChanged (như hộp cha)', () => {
  assert.match(editHtml, /\[openedDepartment\]="openedDepartment"/);
  assert.match(edit, /\n  readonly openedDepartment = this\.roleContext\.currentDepartment;/);
  const block = /private blockedByHotel\(\): boolean \{\s*if \(!sameHotel\(this\.openedDepartment, this\.roleContext\.currentDepartment\)\) this\.hotelChanged = true;\s*if \(!this\.hotelChanged\) return false;\s*this\.gSnack\.warn\(\{ title: this\.translate\.instant\('ticket-price-early-late\.hotelChanged'\) \}\);\s*return true;\s*\}/;
  assert.match(item, block);
  assert.match(item, /@Input\(\{ required: true \}\) openedDepartment: number \| null \| undefined = null;/);
  const open = /openItemDialog\(item: TicketPriceEALCheckInItemDTO \| null\): void \{\s*if \(this\.blockedByHotel\(\)\) return;\s*this\.openEditDialogAny\(/;
  assert.match(item, open);
  const removeFirst = /async removeItem\(item: TicketPriceEALCheckInItemDTO\): Promise<void> \{\s*if \(this\.blockedByHotel\(\)\) return;/;
  assert.match(item, removeFirst);
  const removeAfter = /if \(!\(await firstValueFrom\(ref\.afterClosed\(\)\)\)\) return;\s*if \(this\.blockedByHotel\(\)\) return;\s*this\.service\.item_delete/;
  assert.match(item, removeAfter);
  const init = /this\.openedDepartment = data\.openedDepartment !== undefined \? data\.openedDepartment : this\.roleContext\.currentDepartment;\s*this\.hotelChanged = !sameHotel\(this\.openedDepartment, this\.roleContext\.currentDepartment\);/;
  assert.match(itemEdit, init);
  const ctx = /protected override onContextChanged\(change: ContextChange\): void \{\s*if \(change\.kind === 'account' && !sameHotel\(this\.openedDepartment, this\.roleContext\.currentDepartment\)\) this\.hotelChanged = true;\s*\}/;
  assert.match(itemEdit, ctx);
  const guard = /override saveApi = \(isEdit: boolean\): any => \{\s*if \(this\.hotelChanged\) return this\.hotelChangedResult\(\);/;
  assert.match(itemEdit, guard);
  const afterM5 = /if \(warnings\.length && !\(await this\.confirmAbnormal\(warnings\)\)\) return null;\s*if \(this\.hotelChanged\) return this\.hotelChangedResult\(\);\s*const payload/;
  assert.match(itemEdit, afterM5);
  assert.match(bodyOf(itemEdit, 'private hotelChangedResult\\(\\)'), /this\.errorResult\(this\.translate\.instant\('ticket-price-early-late\.hotelChanged'\)\)/);
  // ĐỘT BIẾN
  assert.doesNotMatch(mutate(item, '!sameHotel(this.openedDepartment', 'sameHotel(this.openedDepartment'), block, 'đảo điều kiện cùng khách sạn ở lưới mốc');
  assert.doesNotMatch(mutate(item, '    if (this.blockedByHotel()) return;\n    this.openEditDialogAny(', '    this.openEditDialogAny('), open, 'mở hộp mốc khi khách sạn đã đổi');
  assert.doesNotMatch(mutateRe(item, /(Promise<void> \{)\s*if \(this\.blockedByHotel\(\)\) return;/, '$1'), removeFirst, 'hỏi M6 khi khách sạn đã đổi');
  assert.doesNotMatch(mutateRe(item, /(afterClosed\(\)\)\)\) return;)\s*if \(this\.blockedByHotel\(\)\) return;/, '$1'), removeAfter, 'xoá mốc khi khách sạn đổi trong lúc hỏi M6');
  assert.doesNotMatch(mutate(itemEdit, '    if (this.hotelChanged) return this.hotelChangedResult();\n    if (!this.form?.valid)', '    if (!this.form?.valid)'), guard, 'Lưu mốc không chặn');
  assert.doesNotMatch(mutateRe(itemEdit, /(confirmAbnormal\(warnings\)\)\) return null;)\s*if \(this\.hotelChanged\) return this\.hotelChangedResult\(\);/, '$1'), afterM5, 'gửi mốc khi khách sạn đổi trong lúc đọc mốc / hỏi M5');
  assert.doesNotMatch(mutate(itemEdit, 'this.hotelChanged = !sameHotel(', 'this.hotelChanged = sameHotel('), init, 'hộp mốc mở khi đã đổi khách sạn mà không chặn');
  assert.doesNotMatch(mutate(itemEdit, "change.kind === 'account' && !sameHotel(", "change.kind === 'account' && sameHotel("), ctx, 'đảo điều kiện ở hộp mốc');
});
