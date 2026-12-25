// =============================================================================
// warehouse-wiring.test.mjs — canh NỐI DÂY của hộp Sửa kho với khoá lạc quan dùng chung (A-140 C2): hàm thuần `withEditStamp` / `isStaleReply`
// (features/shared/catalog-edit-stamp.util.ts) đã có test riêng (catalog-edit-stamp.util.test.mjs); ở đây chỉ canh hộp CÓ gọi chúng đúng chỗ:
// mốc đọc từ `data.dto` LÚC GỬI (sau «Lưu» giữ hộp footer lõi đã thay bằng bản vừa lưu ⇒ mốc mới) và ERR-STATE ⇒ nạp lại bản mới nhất.
// Giới hạn nói thẳng: kiểm CHUỖI mã nguồn (bỏ chú thích), không dựng component. Đột biến thử: bỏ `withEditStamp(` ở lời gọi edit ⇒ ca 1 ĐỎ.
// Chạy: `node --test scripts/tests/warehouse-wiring.test.mjs`.
// =============================================================================

import test from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import { APP } from './_ts-loader.mjs';

const DIR = process.env.WAREHOUSE_WIRING_DIR || join(APP, 'features', 'main', 'warehouse');
const code = (text) => text.replace(/<!--[\s\S]*?-->/g, '').replace(/\/\*[\s\S]*?\*\//g, '').replace(/^\s*\/\/.*$/gm, '').replace(/\s\/\/.*$/gm, '');
const edit = code(readFileSync(join(DIR, 'edit', 'warehouse-edit.component.ts'), 'utf8'));
const list = code(readFileSync(join(DIR, 'warehouse.component.ts'), 'utf8'));

test('Sửa kho gửi mốc khoá lạc quan (A-140 C2) đọc từ data.dto lúc gửi; ERR-STATE ⇒ nạp lại bản mới nhất; Thêm KHÔNG gửi mốc', () => {
  assert.match(edit, /import \{ isStaleReply, sameHotel, withEditStamp \} from '\.\.\/\.\.\/\.\.\/shared\/catalog-edit-stamp\.util';/);
  assert.match(edit, /this\.service\.edit\(withEditStamp\(buildEditPayload\(raw, this\.recordId\), this\.data\?\.dto\) as unknown as WarehouseCommand\)/);
  assert.match(edit, /if \(isStaleReply\(this\.responseAdapter\.mutation\(res\)\) && !this\.hotelChanged\) await this\.reloadDetailAfterCreate\(\);/, 'ERR-STATE nạp lại bằng reloadDetailAfterCreate (không ẩn thân hộp) — R12-F a');
  assert.doesNotMatch(edit, /\)\) this\.initFormWithDto\(/, 'không gọi lại initFormWithDto khi ERR-STATE (dtoPending ẩn thân hộp)');
  assert.match(edit, /if \(!isEdit\) return firstValueFrom\(this\.service\.create\(buildCreatePayload\(raw\) as unknown as WarehouseCommand\)\);/);
  assert.doesNotMatch(edit, /this\.service\.edit\(buildEditPayload/, 'không còn đường Sửa thiếu mốc');
});

test('Cột trạng thái KHÔNG khai độ rộng tay (UL27 — lõi tự tính)', () => {
  assert.match(list, /col\('isActive', \{ cell: cellBoolPillPreset\('inUse', 'success', 'muted'\), find: findBool\(\) \}\)/, 'pill «Sử dụng / Ngừng sử dụng» của lõi (dev 2026-12-24), không còn cột icon «Hoạt động / Ngừng»');
  assert.doesNotMatch(list, /cellStatus\('active'\)/);
});

test('D13 — chip trạng thái dùng khoá RIÊNG chipOn / chipOff («Sử dụng / Ngừng sử dụng»), không dùng statusChips.flagOn / flagOff của lõi', () => {
  assert.match(list, /translate\.instant\('warehouse\.chipOn'\)/);
  assert.match(list, /translate\.instant\('warehouse\.chipOff'\)/);
  assert.doesNotMatch(list, /statusChips\.flag/);
  const vi = JSON.parse(readFileSync(join(DIR, 'i18n', 'vi.json'), 'utf8')).warehouse;
  assert.equal(vi.chipOn, 'Sử dụng');
  assert.equal(vi.chipOff, 'Ngừng sử dụng');
});

test('D13 — «Ngày tạo» / «Ngày sửa» ẩn mặc định; «Lịch sử» là nút thẳng (menu «⋮» chỉ còn nó)', () => {
  assert.match(list, /col\('createdDate', \{ width: '150px', hidden: true, cell: cellCreatedDate\(\) \}\)/);
  assert.match(list, /col\('updatedDate', \{ width: '150px', hidden: true, cell: cellUpdatedDate\(\) \}\)/);
  assert.match(list, /\{ \.\.\.this\.historyRowAction, out: true \}/);
  assert.doesNotMatch(list, /^\s*this\.historyRowAction,\s*$/m, 'không còn `this.historyRowAction` trần (vào menu «⋮»)');
});

test('S6 — hộp Sửa kho đổ dto MỘT lần (patchDtoOnce), không nháy', () => {
  assert.match(edit, /protected override readonly patchDtoOnce = true;/);
});

test('S10 / luật 11 — câu chặn Xoá nêu LOẠI (refTable) qua deleteBlockedList; câu {n} của lõi chỉ còn là đường lùi; không còn chữ «bản ghi» ở câu chặn / tóm tắt', () => {
  assert.match(edit, /deleteBlockedList\(this\.responseAdapter\.payload\(counted\)/);
  assert.match(edit, /translate\.instant\('warehouse\.deleteBlockedBy', \{ list \}\)/);
  const vi = JSON.parse(readFileSync(join(DIR, 'i18n', 'vi.json'), 'utf8')).warehouse;
  for (const text of [vi.deleteBlocked, vi.deleteBlockedBy, vi.confirm.deactivate.summary, vi.confirm.deactivateBulk.summary]) assert.doesNotMatch(text, /bản ghi/);
  assert.doesNotMatch(vi.confirm.deactivate.summary, /MOD-\d/, 'không mã module trên màn');
  assert.match(vi.confirm.deactivate.summary, /màn Chuyển kho/);
});
