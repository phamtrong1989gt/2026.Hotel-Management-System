// =============================================================================
// lot4-dialog-ux.test.mjs — canh lượt UI/UX đợt 4 (Kho · Chuyển kho · Kiểm kê · Khai báo lưu trú), chỉ FE, không đổi nghiệp vụ:
//   (1) hộp Phiếu nhập kho (#28, thay hộp Nhập kho một sản phẩm) / Chuyển kho: ô «Ngày» thành dòng chữ «Ngày ghi sổ»; Phiếu nhập: ba nhóm `section.g-fg` (Thông tin phiếu → Hàng nhập → Ghi chú), nút chính `[jumpToInvalid]`;
//       Chuyển kho: thứ tự Tab = thứ tự gõ (Sản phẩm → Số lượng → Kho → Ghi chú), Ghi chú ở «Tuỳ chọn khác», gộp hai nhóm thành một (Số lượng | Kho nguồn | Kho đích);
//   (2) nhãn ô KHÔNG gõ tay dấu « *» (dấu do lõi vẽ; trước đây «Sản phẩm **», «Lý do **»); ô bắt buộc có bộ kiểm tự viết khai `required` tường minh;
//   (3) hộp Lập phiếu / Duyệt / Từ chối / Đặt ngưỡng kiểm kê: nút chính khoá THEO TRẠNG THÁI (`blocked`), ô sai thì bấm được ⇒ `revealErrors()` (lõi: markAllAsTouched + focusFirstInvalid);
//   (4) hộp Xác nhận / Báo lỗi / Khai báo lại: cùng cách; chuỗi ≥ 9 chữ số chưa tick vẫn khoá nút (chặn CÓ CHỦ ĐÍCH, decisions #15); chữ chỉ có khoảng trắng = trống;
//   (5) Danh sách khách giao công an: bỏ nhóm nút «Một ngày | Khoảng ngày» — luôn hai ô Từ / Đến ngày; xem một ngày = Từ = Đến (máy chủ nhận như trước).
//   Chạy: `node --test scripts/tests/lot4-dialog-ux.test.mjs`.
// =============================================================================

import test, { before, after } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import { APP, loadTs } from './_ts-loader.mjs';

const MAIN = join(APP, 'features', 'main');
const raw = (...p) => readFileSync(join(MAIN, ...p), 'utf8');
const at = (text, needle, label) => {
  const i = text.indexOf(needle);
  assert.ok(i >= 0, `${label}: không thấy «${needle}»`);
  return i;
};

const receiptHtml = raw('stock-receipt', 'form', 'stock-receipt-form.component.html');
const receiptTs = raw('stock-receipt', 'form', 'stock-receipt-form.component.ts');
const transferHtml = raw('stock-transfer', 'form', 'stock-transfer-form.component.html');
const transferTs = raw('stock-transfer', 'form', 'stock-transfer-form.component.ts');

test('Phiếu nhập kho: ô Ngày thành dòng chữ «Ngày ghi sổ», ba nhóm g-fg theo thứ tự gõ, nút chính [jumpToInvalid]', () => {
  assert.doesNotMatch(receiptHtml, /controlOptions\.expectedDate|g-fg__head/, 'ngày hệ thống không là ô nhập; tiêu đề nhóm dùng kiểu chuẩn');
  assert.match(receiptHtml, /'stock-receipt\.postingDate' \| translate: \{ date: postingDateText \}/);
  assert.match(receiptTs, /get postingDateText\(\): string \{ return formatDmy\(this\.systemDate\); \}/);
  assert.equal([...receiptHtml.matchAll(/<section class="g-fg">/g)].length, 3, 'ba nhóm: Thông tin phiếu + Hàng nhập + Ghi chú');
  const order = ['controlOptions.warehouseId', 'controlOptions.supplierName', 'data-pick', 'data-qty', '<app-stock-receipt-lines', 'controlOptions.note'].map((n) => at(receiptHtml, n, 'Phiếu nhập kho'));
  assert.deepEqual(order, [...order].sort((a, b) => a - b), 'thứ tự Tab = thứ tự gõ');
  assert.match(receiptHtml, /<g-dialog-footer[^>]*\[jumpToInvalid\]="true"/);
});

test('Chuyển kho: một nhóm «Hàng chuyển» (Số lượng | Kho nguồn | Kho đích), Ghi chú ở «Tuỳ chọn khác», nút chính [jumpToInvalid]', () => {
  assert.doesNotMatch(transferHtml, /controlOptions\.expectedDate|g-fg__head|sectionWarehouses/);
  assert.match(transferHtml, /'stock-transfer\.postingDate' \| translate: \{ date: postingDateText \}/);
  assert.match(transferTs, /get postingDateText\(\): string \{ return formatDmy\(this\.systemDate\); \}/);
  assert.match(transferTs, /expectedDate: \[\{ value: null, disabled: true \}\]/);
  assert.match(transferHtml, /<div class="g-form-row g-form-row--3">\s*<ct-field type="money" \[options\]="controlOptions\.quantity"[^>]*\/>\s*<ct-field type="select" \[options\]="controlOptions\.fromWarehouseId"[^>]*\/>\s*<ct-field type="select" \[options\]="controlOptions\.toWarehouseId"/);
  const order = ['[dataSource]="productApiUrl"', 'controlOptions.quantity', 'controlOptions.fromWarehouseId', 'controlOptions.toWarehouseId', 'controlOptions.note'].map((n) => at(transferHtml, n, 'Chuyển kho'));
  assert.deepEqual(order, [...order].sort((a, b) => a - b), 'thứ tự Tab = thứ tự gõ');
  assert.equal([...transferHtml.matchAll(/<section class="g-fg">/g)].length, 2, 'hai nhóm: Hàng chuyển + Tuỳ chọn khác');
  assert.match(transferHtml, /<g-dialog-footer[^>]*\[jumpToInvalid\]="true"/);
});

test('Nhãn ô không gõ tay dấu « *» (lõi vẽ); ô bắt buộc khai Validators.required trên FormControl, KHÔNG gán tay options.required (FORM-REQ-04)', () => {
  for (const mod of ['stock', 'stock-receipt', 'stock-transfer', 'stock-count', 'declaration']) {
    for (const lang of ['vi', 'en']) {
      const text = raw(mod, 'i18n', `${lang}.json`);
      assert.doesNotMatch(text, / \*"/, `${mod}/${lang}: còn nhãn gõ tay « *»`);
    }
  }
  const createTs = raw('stock-count', 'create', 'stock-count-create.component.ts');
  const resolveTs = raw('stock-count', 'resolve', 'stock-count-resolve.component.ts');
  for (const [name, ts] of [['receipt', receiptTs], ['transfer', transferTs], ['create', createTs], ['resolve', resolveTs]]) {
    assert.doesNotMatch(ts, /\.required\s*=(?!=)/, `${name}: còn gán tay cờ required của ControlOptions`);
  }
  assert.match(receiptTs, /warehouseId: \[null, \[Validators\.required\]\]/);
  assert.match(transferTs, /fromWarehouseId: \[null, \[Validators\.required[\s\S]*toWarehouseId: \[null, \[Validators\.required/);
  assert.match(transferTs, /quantity: \[null, \[Validators\.required, requiredWithMessage\('stock-transfer\.err\.quantityPositive'\)/);
  assert.match(createTs, /warehouseId: \[null, \[Validators\.required[\s\S]*reason: \['', \[Validators\.required/);
  assert.match(resolveTs, /note: \['', \[Validators\.required/);
});

test('i18n Phiếu nhập kho / Chuyển kho: có khoá mới, vi và en cùng bộ, khoá cũ đã bỏ', () => {
  for (const lang of ['vi', 'en']) {
    const stock = JSON.parse(raw('stock', 'i18n', `${lang}.json`)).stock;
    assert.equal(stock.form, undefined, `stock/${lang}: nhãn ô của hộp Nhập kho một sản phẩm đã chuyển sang stock-receipt`);
    assert.equal(stock.sectionGoods, undefined, `stock/${lang}: khoá cũ sectionGoods`);
    const receipt = JSON.parse(raw('stock-receipt', 'i18n', `${lang}.json`))['stock-receipt'];
    assert.ok(receipt.sectionHeader && receipt.sectionLines && receipt.sectionOther && receipt.postingDate?.includes('{{date}}'), `stock-receipt/${lang}`);
    assert.equal(receipt.expectedDate, undefined, `stock-receipt/${lang}: ô Ngày không còn nhãn`);
    const transfer = JSON.parse(raw('stock-transfer', 'i18n', `${lang}.json`))['stock-transfer'];
    assert.ok(transfer.sectionGoods && transfer.sectionOther && transfer.postingDate?.includes('{{date}}'), `stock-transfer/${lang}`);
    assert.equal(transfer.sectionWarehouses, undefined, `stock-transfer/${lang}: khoá cũ sectionWarehouses`);
    assert.equal(transfer.form.expectedDate, undefined, `stock-transfer/${lang}: ô Ngày không còn nhãn`);
  }
});

test('Kiểm kê: hộp Lập phiếu / Duyệt / Từ chối / Đặt ngưỡng khoá THEO TRẠNG THÁI, ô sai thì hiện lỗi + nhảy tới ô', () => {
  assert.match(raw('stock-count', 'stock-count.write-base.ts'), /class StockCountWriteBase extends WriteDialogBase</);
  const base = raw('..', 'shared', 'write-dialog.base.ts');
  assert.match(base, /import \{ focusFirstInvalid \} from '@ui\/dialogs\/dialog-save-flow\/focus-first-invalid';/);
  assert.match(base, /protected async revealErrors\(\): Promise<void> \{\s*this\.form\.markAllAsTouched\(\);\s*this\.cdr\.detectChanges\(\);\s*await focusFirstInvalid\(this\.hostElement\.nativeElement\);/);
  for (const [dir, name] of [['create', 'stock-count-create'], ['resolve', 'stock-count-resolve'], ['threshold', 'stock-count-threshold']]) {
    const html = raw('stock-count', dir, `${name}.component.html`);
    const ts = raw('stock-count', dir, `${name}.component.ts`);
    assert.match(html, /<g-button[^>]*\[disabled\]="blocked" \(click\)="save\(\)"/, `${name}: nút chính chỉ khoá theo blocked`);
    assert.doesNotMatch(html, /\[disabled\]="!canSave"/, `${name}: không khoá theo lỗi ô`);
    assert.match(ts, /if \(this\.blocked\) return;\s*if \(!this\.form\.valid\) \{ await this\.revealErrors\(\); return; \}/, `${name}: bấm khi ô sai ⇒ revealErrors`);
    assert.match(ts, /get canSave\(\): boolean \{ return !this\.blocked && this\.form\.valid; \}/, name);
  }
  assert.match(raw('stock-count', 'create', 'stock-count-create.component.ts'), /get blocked\(\): boolean \{ return this\.busy \|\| this\.contextState !== 'ready' \|\| !this\.systemDate \|\| this\.reloadable; \}/, 'Lập phiếu vẫn khoá khi chưa có ngày hệ thống / đang xử lý / cần tải lại');
});

test('Khai báo: hộp Xác nhận / Báo lỗi / Khai báo lại — ô trống bấm được, chuỗi số giấy tờ chưa tick vẫn khoá, chữ toàn khoảng trắng = trống', () => {
  const ts = raw('declaration', 'process-dialog', 'declaration-process-dialog.component.ts');
  const html = raw('declaration', 'process-dialog', 'declaration-process-dialog.component.html');
  assert.match(html, /\[loading\]="running" \[disabled\]="blocked" \(click\)="submit\(\)"/);
  assert.match(ts, /get blocked\(\): boolean \{ return this\.running \|\| !this\.hasRole\(this\.data\.roleKey\?\.\[ROLE_OF\[this\.action\]\]\) \|\| \(this\.hasIdNumber && !this\.notIdNumberConfirmed\); \}/);
  assert.match(ts, /if \(this\.blocked\) return;\s*if \(this\.form\.invalid \|\| this\.textError\) \{ await this\.revealErrors\(\); return; \}/);
  assert.match(ts, /await focusFirstInvalid\(this\.hostElement\.nativeElement\)/);
  assert.match(ts, /\[Validators\.required, blankText, Validators\.maxLength\(DECLARATION_TEXT_MAX\)\]/);
  assert.match(ts, /const blankText = [^\n]*trim\(\) === '' \? \{ required: true \} : null/);
});

let u;
const cleanups = [];
before(async () => {
  const util = await loadTs(join(MAIN, 'declaration', 'declaration.util.ts'));
  u = util.mod;
  cleanups.push(util.cleanup);
});
after(async () => { for (const c of cleanups) await c?.(); });

test('Khách giao công an: luôn hai ô Từ / Đến ngày, không còn nhóm nút; xem một ngày = Từ = Đến', () => {
  const html = raw('declaration', 'parts', 'declaration-police-box.component.html');
  const ts = raw('declaration', 'parts', 'declaration-police-box.component.ts');
  assert.doesNotMatch(html, /ct-choice-group|modeOptions|modeValue|setMode/);
  assert.match(html, /label="declaration\.guest\.from"[\s\S]*?label="declaration\.guest\.to"/);
  assert.match(ts, /guestListRange\('range', null, this\.from, this\.to\)/, 'luôn khoảng ngày');
  assert.doesNotMatch(ts, /modeOptions|modeValue|setMode|modeDay|modeRange/);
  assert.match(ts, /resetFilter\(\): void \{\s*this\.from = this\.to = this\.systemDate;/);
  for (const lang of ['vi', 'en']) {
    const guest = JSON.parse(raw('declaration', 'i18n', `${lang}.json`)).declaration.guest;
    assert.equal(guest.mode, undefined, `${lang}: khoá mode`);
    assert.equal(guest.modeDay, undefined, `${lang}: khoá modeDay`);
    assert.equal(guest.modeRange, undefined, `${lang}: khoá modeRange`);
    assert.equal(guest.day, undefined, `${lang}: khoá day`);
    assert.ok(guest.from && guest.to, `${lang}: còn nhãn Từ / Đến ngày`);
  }
  assert.deepEqual(u.guestListRange('range', null, '2026-12-01', '2026-12-01'), { from: '2026-12-01', to: '2026-12-01' }, 'một ngày gửi from = to như kiểu «Một ngày» trước đây');
  assert.equal(u.guestListFilterError('range', null, '2026-12-01', '2026-12-01', ''), null);
  assert.equal(u.guestListFilterError('range', null, '2026-12-02', '2026-12-01', ''), 'inverted');
  assert.equal(u.guestListFilterError('range', null, null, '2026-12-01', ''), 'required');
});

test('Tham số / lọc: Tồn kho ở hàng lọc của lưới, Kiểm toàn vẹn ở hàng công cụ của lưới, Khách giao công an là lưới lõi (không còn cụm flex kéo mỗi ô hết một dòng)', () => {
  // UI-12-01-7 (dev 2026-12-15): Tồn kho không còn hàng ô tham số — ô Kho và Ngày tra nằm ở hàng lọc của lưới.
  const stock = raw('stock', 'stock.component.html');
  assert.doesNotMatch(stock, /g-form-row|<ct-date/);
  assert.match(stock, /@case \('stock_find'\)/);
  const integrity = raw('stock', 'integrity', 'stock-integrity.component.html');
  // dev 2026-12-16 «cho vào bar trạng thái cho gọn»: ô Ngày kiểm nằm ở khe [toolbar-actions] của lưới, không còn hàng tham số riêng.
  assert.match(integrity, /<ct-date toolbar-actions class="input-sm mb-0" label="stock\.integrity\.checkDate"/);
  assert.doesNotMatch(integrity, /g-form-row/);
  assert.doesNotMatch(integrity, /<div class="g-cluster g-cluster--center">\s*<ct-date/);
  const guest = raw('declaration', 'parts', 'declaration-police-box.component.html');
  // Hai hàng ô nằm trong `.g-form` (lõi quản khoảng giữa hàng, UL21); `role="search"` đặt ở khối bọc.
  assert.match(guest, /<div class="g-form" role="search">\s*<div class="g-form-row g-form-row--4">\s*<ct-date class="input-sm mb-0" label="declaration\.guest\.from"/);
  assert.ok(guest.indexOf('declaration.roomCode') < guest.indexOf('declaration.guest.view'), 'nút Xem nằm ở hàng riêng dưới lưới lọc');
});

test('Cột Trạng thái của danh sách phiếu kiểm kê (gộp đếm + duyệt) rộng 160px để «Chờ duyệt» không bị cắt (decisions #25)', () => {
  assert.match(raw('stock-count', 'stock-count.component.ts'), /col\('status', \{ width: '160px', cell: cellPill\(STOCK_COUNT_STATUS_PILL\)/);
});
