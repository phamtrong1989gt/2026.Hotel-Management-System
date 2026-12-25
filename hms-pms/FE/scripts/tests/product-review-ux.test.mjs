// =============================================================================
// product-review-ux.test.mjs — canh các sửa của «dev 2026-12-24 chốt review UX» ở màn Sản phẩm (S1d · S6b · S10 luật 11 · S11 · D13).
//   (1) Hàm thuần `deleteBlockedList` (product-references.util.ts): câu chặn Xoá nêu LOẠI («3 giao dịch bán, 12 biến động kho»), không «bản ghi».
//   (2) Nối dây: hộp Sửa bật `patchDtoOnce` và việc phụ thuộc giá trị ở `afterDtoApplied`; cột Trạng thái là pill «Sử dụng / Ngừng sử dụng»; «Lịch sử» nút thẳng; «Ngày tạo / Ngày sửa» ẩn mặc định; checkDelete dựng câu theo loại.
//   (3) Chữ: không «cờ kho» / «phân hệ Kho» / «chức năng nhập kho thủ công» ở i18n (thay bằng «theo dõi tồn kho» / «Kho hàng» / màn «Phiếu nhập kho»); «Xoá» / «Huỷ» đúng chính tả; không «bản ghi» ở câu chặn / tóm tắt.
// Giới hạn nói thẳng: kiểm CHUỖI mã nguồn + hàm thuần; không dựng component / không soi trình duyệt.
// Đột biến thử trên BẢN SAO ngoài git (chạy 2026-12-24): bỏ `patchDtoOnce` · đổi `afterDtoApplied` về `afterSetFormFromDto` · bỏ `out: true` · bỏ nhánh `deleteBlockedBy` · chép lại «cờ kho» vào i18n ⇒ test tương ứng ĐỎ (bản đối chứng xanh).
// Chạy: node --test scripts/tests/product-review-ux.test.mjs
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import { APP, loadTs } from './_ts-loader.mjs';

const DIR = process.env.PRODUCT_REVIEW_DIR || join(APP, 'features', 'main', 'product');
const code = (text) => text.replace(/<!--[\s\S]*?-->/g, '').replace(/\/\*[\s\S]*?\*\//g, '').replace(/^\s*\/\/.*$/gm, '').replace(/\s\/\/.*$/gm, '').replace(/\r/g, '');
const list = code(readFileSync(join(DIR, 'product.component.ts'), 'utf8'));
const edit = code(readFileSync(join(DIR, 'edit', 'product-edit.component.ts'), 'utf8'));
const rawI18n = (lang) => readFileSync(join(DIR, 'i18n', `${lang}.json`), 'utf8');
const i18n = (lang) => JSON.parse(rawI18n(lang)).product;

let util;
const cleanups = [];
before(async () => {
  const u = await loadTs(join(DIR, 'product-references.util.ts'));
  util = u.mod;
  cleanups.push(u.cleanup);
});
after(() => cleanups.forEach((fn) => fn?.()));

test('deleteBlockedList: nêu «số + loại» cho mỗi bảng count > 0, nối «, »; bảng 0 / số lạ bỏ; chữ thường kiểu Việt; số qua hàm định dạng', () => {
  const labels = { TransactionItem: 'Giao dịch bán', StockMovement: 'Biến động kho', StockTransfer: 'Phiếu chuyển kho' };
  assert.equal(util.deleteBlockedList([{ tableName: 'TransactionItem', count: 3 }, { tableName: 'StockMovement', count: 1234 }, { tableName: 'StockTransfer', count: 0 }], (t) => labels[t] ?? '', (n) => (n >= 1000 ? '1.234' : String(n))), '3 giao dịch bán, 1.234 biến động kho');
});

test('deleteBlockedList: bảng chưa có nhãn ⇒ nguyên tên bảng; không phải mảng / dòng lạ ⇒ chuỗi rỗng (không ném lỗi)', () => {
  assert.equal(util.deleteBlockedList([{ tableName: 'Mới', count: 2 }], () => '', String), '2 mới');
  for (const v of [undefined, null, {}, 'x', 5, [], [null], [{}], [{ tableName: 'StockMovement' }]]) assert.equal(util.deleteBlockedList(v, () => 'X', String), '');
});

test('S6b — hộp Sửa đổ dto MỘT lần (patchDtoOnce); dựng lại lựa chọn dịch vụ + kiểm Tồn tối đa ở afterDtoApplied (không còn afterSetFormFromDto chạy hai lần)', () => {
  assert.match(edit, /protected override readonly patchDtoOnce = true;/);
  assert.match(edit, /protected override afterDtoApplied\(\): void \{\s*this\.refreshServiceOptions\(\);\s*this\.form\.get\('maximumInventory'\)\?\.updateValueAndValidity\(\{ emitEvent: false \}\);/);
  assert.doesNotMatch(edit, /afterSetFormFromDto/);
});

test('D13 — pill «Sử dụng / Ngừng sử dụng», ngày tạo / sửa ẩn mặc định, «Lịch sử» nút thẳng', () => {
  assert.match(list, /col\('status', \{ cell: cellBoolPillPreset\('inUse', 'success', 'muted'\), find: findBool\(\) \}\)/);
  assert.doesNotMatch(list, /cellStatus\('active'\)/);
  assert.match(list, /col\('createdDate', \{ width: '150px', hidden: true,/);
  assert.match(list, /col\('updatedDate', \{ width: '150px', hidden: true,/);
  assert.match(list, /\{ \.\.\.this\.historyRowAction, out: true \}/);
  assert.equal(i18n('vi').statusActive, 'Sử dụng');
  assert.equal(i18n('vi').statusInactive, 'Ngừng sử dụng');
});

test('S10 / luật 11 — checkDelete dựng câu theo LOẠI (deleteBlockedBy) với đường lùi {n}; chữ không còn «bản ghi» ở câu chặn / tóm tắt / ghi chú khoá đơn vị', () => {
  assert.match(edit, /deleteBlockedList\(this\.responseAdapter\.payload\(counted\), \(table\) => this\.referenceTableLabel\(table\)/);
  assert.match(edit, /list \? \{ ok: false, message: this\.translate\.instant\('product\.deleteBlockedBy', \{ list \}\) \} : gate/);
  for (const lang of ['vi', 'en']) {
    const j = i18n(lang);
    assert.match(j.deleteBlockedBy, /\{\{list\}\}/);
    assert.match(j.deleteBlocked, /\{\{n\}\}/);
  }
  const vi = i18n('vi');
  for (const text of [vi.deleteBlocked, vi.deleteBlockedBy, vi.note.unitLocked, vi.note.unitUnknown, vi.confirm.deactivate.summary, vi.confirm.deactivateBulk.summary, vi.confirm.delete.message]) assert.doesNotMatch(text, /bản ghi/);
});

test('S1d — chữ cho người dùng: không «cờ kho» / «phân hệ Kho» / «nhập kho thủ công»; nhắc tồn đầu kỳ nêu tên màn thật «Phiếu nhập kho»', () => {
  const viRaw = rawI18n('vi');
  assert.doesNotMatch(viRaw, /cờ kho|phân hệ Kho|nhập kho thủ công/i);
  const vi = i18n('vi');
  assert.equal(vi.rowEditPricing, 'Đổi giá, giá nhập và theo dõi tồn kho');
  assert.equal(vi.pricing.title, 'Đổi giá, giá nhập và theo dõi tồn kho');
  assert.match(vi.confirm.openingStock.message, /màn «Phiếu nhập kho»/);
  assert.match(vi.note.useWarehouse, /«Kho hàng»/);
  assert.doesNotMatch(rawI18n('en'), /stock flag|Warehouse module/i);
});

test('S11 — chính tả «Xoá» / «Huỷ» trong vi.json (không «Xóa» / «Hủy»)', () => {
  assert.doesNotMatch(rawI18n('vi'), /Xóa|xóa|Hủy|hủy/);
});
