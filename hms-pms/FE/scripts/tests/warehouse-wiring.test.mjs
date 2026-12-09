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
  assert.match(edit, /if \(isStaleReply\(this\.responseAdapter\.mutation\(res\)\) && !this\.hotelChanged\) this\.initFormWithDto\(/);
  assert.match(edit, /if \(!isEdit\) return firstValueFrom\(this\.service\.create\(buildCreatePayload\(raw\) as unknown as WarehouseCommand\)\);/);
  assert.doesNotMatch(edit, /this\.service\.edit\(buildEditPayload/, 'không còn đường Sửa thiếu mốc');
});

test('Cột trạng thái KHÔNG khai độ rộng tay (UL27 — lõi tự tính)', () => {
  assert.match(list, /col\('isActive', \{ cell: cellStatus\('active'\)/);
});
