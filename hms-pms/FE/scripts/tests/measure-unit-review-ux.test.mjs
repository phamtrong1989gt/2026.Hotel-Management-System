// =============================================================================
// measure-unit-review-ux.test.mjs — canh các sửa của «dev 2026-12-24 chốt review UX» ở màn Đơn vị tính (S6b · S10 luật 11 · S11 · D13).
//   (1) Hàm thuần `deleteBlockedList` (measure-unit-references.util.ts): câu chặn Xoá nêu LOẠI («3 dịch vụ, 12 sản phẩm»), không «bản ghi».
//   (2) Nối dây: hộp Sửa bật `patchDtoOnce`; cột Trạng thái là pill «Sử dụng / Ngừng sử dụng»; chip dùng khoá riêng; «Ngày tạo / Ngày sửa» ẩn mặc định; «Lịch sử» là nút thẳng; checkDelete dựng câu theo loại.
//   (3) Chữ: vi.json dùng «Xoá» / «Huỷ» (không «Xóa» / «Hủy»), không «bản ghi» ở câu chặn / tóm tắt.
// Giới hạn nói thẳng: kiểm CHUỖI mã nguồn + hàm thuần; không dựng component / không soi trình duyệt.
// Đột biến thử trên BẢN SAO ngoài git (chạy 2026-12-24): bỏ `patchDtoOnce` · đổi `hidden: true` · bỏ `out: true` · bỏ nhánh `deleteBlockedBy` ⇒ test tương ứng ĐỎ (bản đối chứng xanh).
// Chạy: node --test scripts/tests/measure-unit-review-ux.test.mjs
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import { APP, loadTs } from './_ts-loader.mjs';

const DIR = process.env.MEASURE_UNIT_REVIEW_DIR || join(APP, 'features', 'main', 'measure-unit');
const code = (text) => text.replace(/<!--[\s\S]*?-->/g, '').replace(/\/\*[\s\S]*?\*\//g, '').replace(/^\s*\/\/.*$/gm, '').replace(/\s\/\/.*$/gm, '').replace(/\r/g, '');
const list = code(readFileSync(join(DIR, 'measure-unit.component.ts'), 'utf8'));
const edit = code(readFileSync(join(DIR, 'edit', 'measure-unit-edit.component.ts'), 'utf8'));
const i18n = (lang) => JSON.parse(readFileSync(join(DIR, 'i18n', `${lang}.json`), 'utf8'))['measure-unit'];

let util;
const cleanups = [];
before(async () => {
  const u = await loadTs(join(DIR, 'measure-unit-references.util.ts'));
  util = u.mod;
  cleanups.push(u.cleanup);
});
after(() => cleanups.forEach((fn) => fn?.()));

test('deleteBlockedList: nêu «số + loại» cho mỗi bảng count > 0, nối «, »; bảng 0 / số lạ bỏ; chữ thường kiểu Việt; số qua hàm định dạng', () => {
  const labels = { Service: 'Dịch vụ', Product: 'Sản phẩm' };
  assert.equal(util.deleteBlockedList([{ tableName: 'Service', count: 3 }, { tableName: 'Product', count: 1234 }, { tableName: 'Lạ', count: 0 }], (t) => labels[t] ?? '', (n) => (n >= 1000 ? '1.234' : String(n))), '3 dịch vụ, 1.234 sản phẩm');
});

test('deleteBlockedList: bảng chưa có nhãn ⇒ nguyên tên bảng; không phải mảng / dòng lạ ⇒ chuỗi rỗng (không ném lỗi)', () => {
  assert.equal(util.deleteBlockedList([{ tableName: 'Mới', count: 2 }], () => '', String), '2 mới');
  for (const v of [undefined, null, {}, 'x', 5, [], [null], [{}], [{ tableName: 'Service' }]]) assert.equal(util.deleteBlockedList(v, () => 'X', String), '');
});

test('S6b — hộp Sửa đổ dto MỘT lần (patchDtoOnce); việc đếm khoá ô Tên vẫn nối sau initFormWithDto khi Sửa', () => {
  assert.match(edit, /protected override readonly patchDtoOnce = true;/);
  assert.match(edit, /if \(this\.isEdit\) void this\.loadNameLock\(\);/);
});

test('D13 — pill «Sử dụng / Ngừng sử dụng», chip khoá riêng, ngày tạo / sửa ẩn mặc định, «Lịch sử» nút thẳng', () => {
  assert.match(list, /col\('status', \{ cell: cellBoolPillPreset\('inUse', 'success', 'muted'\), find: findBool\(\) \}\)/);
  assert.doesNotMatch(list, /cellStatus\('active'\)/);
  assert.match(list, /translate\.instant\('measure-unit\.chipOn'\)/);
  assert.match(list, /translate\.instant\('measure-unit\.chipOff'\)/);
  assert.doesNotMatch(list, /statusChips\.flag/);
  assert.match(list, /col\('createdDate', \{ width: '150px', hidden: true,/);
  assert.match(list, /col\('updatedDate', \{ width: '150px', hidden: true,/);
  assert.match(list, /\{ \.\.\.this\.historyRowAction, out: true \}/);
  for (const lang of ['vi', 'en']) assert.ok(i18n(lang).chipOn && i18n(lang).chipOff, `${lang}: thiếu chipOn / chipOff`);
  assert.equal(i18n('vi').chipOn, 'Sử dụng');
  assert.equal(i18n('vi').chipOff, 'Ngừng sử dụng');
});

test('S10 / luật 11 — checkDelete dựng câu theo LOẠI (deleteBlockedBy) với đường lùi {n}; chữ không còn «bản ghi» ở câu chặn / tóm tắt', () => {
  assert.match(edit, /deleteBlockedList\(refs\.items, \(table\) => this\.referenceTableLabel\(table\)/);
  assert.match(edit, /list \? this\.translate\.instant\('measure-unit\.deleteBlockedBy', \{ list \}\) : this\.translate\.instant\('measure-unit\.deleteBlocked', \{ n: refs\.total \}\)/);
  for (const lang of ['vi', 'en']) {
    const j = i18n(lang);
    assert.match(j.deleteBlockedBy, /\{\{list\}\}/);
    assert.match(j.deleteBlocked, /\{\{n\}\}/);
    assert.ok(Object.keys(j.refTable).length >= 2);
  }
  const vi = i18n('vi');
  for (const text of [vi.deleteBlocked, vi.deleteBlockedBy, vi.confirm.deactivate.summary]) assert.doesNotMatch(text, /bản ghi/);
});

test('S11 — chính tả «Xoá» / «Huỷ» trong vi.json (không «Xóa» / «Hủy»)', () => {
  assert.doesNotMatch(readFileSync(join(DIR, 'i18n', 'vi.json'), 'utf8'), /Xóa|xóa|Hủy|hủy/);
});
