// =============================================================================
// booking-status-wiring.test.mjs — canh các quyết định UX dev chốt 2026-12-24 (review UX độc lập, nhóm D13 + S6 + S11) trên màn Trạng thái đặt phòng.
//   Đọc MÃ NGUỒN bằng chuỗi (component cần Angular nên không dựng được trong node thuần): chữ «Sử dụng / Ngừng sử dụng» ở cột + chip + công tắc, «Ngày tạo / Ngày sửa» ẩn mặc định,
//   «Lịch sử» là nút thẳng khi menu «⋮» chỉ còn một mục, hộp Sửa nạp DTO một lần (patchDtoOnce — không đè giá trị đang gõ), chính tả «Huỷ / Xoá», vi / en cùng bộ khoá.
//   Giới hạn nói thẳng: kiểm CHUỖI mã nguồn, KHÔNG dựng component; hình dạng thật trên trình duyệt: CHƯA KIỂM.
//   Chạy: `node --test scripts/tests/booking-status-wiring.test.mjs`. Đột biến: biến môi trường BOOKING_STATUS_FE_DIR trỏ tới BẢN SAO.
// =============================================================================

import test from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import { APP } from './_ts-loader.mjs';

const DIR = process.env.BOOKING_STATUS_FE_DIR || join(APP, 'features', 'main', 'booking-status');
const read = (...p) => readFileSync(join(DIR, ...p), 'utf8');
const code = (text) => text.replace(/<!--[\s\S]*?-->/g, '').replace(/\/\*[\s\S]*?\*\//g, '').replace(/^\s*\/\/.*$/gm, '').replace(/\s\/\/.*$/gm, '');
const leaves = (obj, prefix = '') => Object.entries(obj).flatMap(([k, v]) => (v !== null && typeof v === 'object' ? leaves(v, `${prefix}${k}.`) : [`${prefix}${k}`])).sort();
const i18n = (lang) => JSON.parse(readFileSync(join(DIR, 'i18n', `${lang}.json`), 'utf8'))['booking-status'];

const list = code(read('booking-status.component.ts'));
const edit = code(read('edit', 'booking-status-edit.component.ts'));

test('D13 (dev 2026-12-24): cột Trạng thái là pill «Sử dụng / Ngừng sử dụng» của lõi (tắt = xám); chip trạng thái lấy chữ riêng của module chipOn / chipOff', () => {
  assert.match(list, /col\('status', \{[^}]*cell: cellBoolPillPreset\('inUse', 'success', 'muted'\)[^}]*find: findBool\(\)/);
  assert.match(list, /\{ id: 1, name: this\.translate\.instant\('booking-status\.chipOn'\) \}, \{ id: 0, name: this\.translate\.instant\('booking-status\.chipOff'\) \}/);
  assert.equal(i18n('vi').chipOn, 'Sử dụng');
  assert.equal(i18n('vi').chipOff, 'Ngừng sử dụng');
  assert.ok(i18n('en').chipOn && i18n('en').chipOff, 'en cũng phải có chipOn / chipOff');
});

test('D13: «Ngày tạo / Ngày sửa» ẨN mặc định (hidden: true — vẫn bật được ở «Cấu hình cột»); «Lịch sử» là NÚT THẲNG (out: true) vì menu «⋮» chỉ còn một mục', () => {
  assert.match(list, /col\('createdDate', \{[^}]*hidden: true[^}]*\}\)/);
  assert.match(list, /col\('updatedDate', \{[^}]*hidden: true[^}]*\}\)/);
  assert.match(list, /\{ \.\.\.this\.historyRowAction, out: true \}/);
});

test('S6 (dev 2026-12-24): hộp Sửa nạp DTO MỘT lần (patchDtoOnce) — nạp lại không đè giá trị người dùng đang gõ', () => {
  assert.match(edit, /protected override readonly patchDtoOnce = true;/);
});

test('S11: chính tả «Huỷ / Xoá» trong i18n của module (không «Hủy / Xóa»); vi / en cùng bộ khoá lá', () => {
  assert.ok(!/[Hh]ủy|[Xx]óa/.test(JSON.stringify(i18n('vi'))), 'còn «hủy» / «xóa» trong vi.json (chuẩn «huỷ» / «xoá»)');
  assert.deepEqual(leaves(i18n('en')), leaves(i18n('vi')), 'vi / en lệch khoá');
});
