// =============================================================================
// catalog-open-usage.test.mjs — hộp cảnh báo «Ngừng sử dụng» của danh mục nêu phần ĐANG MỞ (A-241, K1-9). Khẳng định:
//   (1) hàm thuần `features/shared/open-usage.util.ts`; (2) ghép với bộ đọc phản hồi THẬT của lõi (count-confirm.ts): chỉ còn việc đã xong ⇒ tổng 0; máy chủ thiếu `openCount` ⇒ coi là không đếm được;
//   (3) bốn danh mục đã có hộp đếm truyền `open` ở CẢ hai đường (hộp Sửa, hàng loạt) và câu `line` có chỗ in `{{open}}`; (4) ba danh mục mới có hộp: đủ khoá vi / en.
//   Giới hạn nói thẳng: (3) đọc CHUỖI mã nguồn, không dựng Angular. Đột biến trên BẢN SAO: đặt `CATALOG_OPEN_USAGE_MAIN` trỏ tới bản sao `features/main`.
// =============================================================================

import test, { after } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { join, resolve } from 'node:path';
import { APP, ROOT, loadTs } from './_ts-loader.mjs';

const MAIN = process.env.CATALOG_OPEN_USAGE_MAIN || join(APP, 'features', 'main');
const util = await loadTs(process.env.CATALOG_OPEN_USAGE_UTIL || join(APP, 'features', 'shared', 'open-usage.util.ts'));
const core = await loadTs(resolve(ROOT, '..', '..', '..', '0.Core', 'src', 'Core', 'FE', 'platform', 'ui', 'dialogs', 'count-confirm', 'count-confirm.ts'));
after(() => { util.cleanup(); core.cleanup(); });

const { openCountOf, openNote, onlyOpenUsage } = util.mod;
const text = (...p) => readFileSync(join(MAIN, ...p), 'utf8');
const i18n = (dir, lang) => JSON.parse(text(dir, 'i18n', `${lang}.json`));
const at = (obj, path) => path.split('.').reduce((o, k) => o?.[k], obj);

test('openCountOf: chỉ nhận số dương hữu hạn; vắng / sai kiểu ⇒ 0', () => {
  assert.equal(openCountOf({ openCount: 3 }), 3);
  for (const row of [undefined, null, {}, { openCount: null }, { openCount: '3' }, { openCount: NaN }, { openCount: Infinity }, { openCount: -1 }, { openCount: 0 }]) assert.equal(openCountOf(row), 0);
});

test('openNote: có việc đang mở ⇒ dịch với { n }; không có ⇒ chuỗi rỗng, không gọi hàm dịch', () => {
  const calls = [];
  const t = (key, params) => { calls.push([key, params]); return `<${params.n}>`; };
  assert.equal(openNote(t, 'k', { count: 9, openCount: 2 }), '<2>');
  assert.equal(openNote(t, 'k', { count: 9, openCount: 0 }), '');
  assert.deepEqual(calls, [['k', { n: 2 }]]);
});

test('onlyOpenUsage: count = openCount, giữ trường khác, không sửa đầu vào; phong bì lỗi / không phải mảng giữ nguyên', () => {
  const res = { status: true, data: [{ id: 1, code: 'A', count: 9, openCount: 2 }] };
  assert.deepEqual(onlyOpenUsage(res), { status: true, data: [{ id: 1, code: 'A', count: 2, openCount: 2 }] });
  assert.equal(res.data[0].count, 9);
  for (const odd of [{ status: false, message: 'x' }, { data: null }, { data: {} }]) assert.equal(onlyOpenUsage(odd), odd);
});

test('Ghép với bộ đọc của lõi: chỉ còn đơn đã xong ⇒ tổng 0 (không hỏi); còn đơn mở ⇒ tổng = số đơn mở; máy chủ thiếu openCount ⇒ KHÔNG đếm được (không ghi)', () => {
  const adapter = { mutation: (r) => ({ ok: r?.status === true, message: r?.message ?? '' }), payload: (r) => r?.data };
  const read = (rows) => core.mod.readCountResponse(onlyOpenUsage({ status: true, data: rows }), adapter, 'không đếm được');
  const done = read([{ count: 9, openCount: 0 }]);
  assert.deepEqual([done.ok, done.total], [true, 0]);
  const open = read([{ count: 9, openCount: 2 }, { count: 1, openCount: 1 }]);
  assert.deepEqual([open.ok, open.total], [true, 3]);
  assert.equal(read([{ count: 9 }]).ok, false);
});

for (const [dir, file] of [['payment-method', 'payment-method'], ['booking-status', 'booking-status'], ['product', 'product'], ['complaint-category', 'complaint-category']]) {
  test(`${dir}: hộp Sửa và ngừng hàng loạt đều truyền phần đang mở; câu \`line\` hai ngôn ngữ có chỗ in`, () => {
    for (const src of [text(dir, 'edit', `${file}-edit.component.ts`), text(dir, `${file}.component.ts`)]) {
      assert.match(src, new RegExp(`lineParams: \\(row\\) => \\(\\{ [^\\n]*n: row\\.count, open: openNote\\(\\(k, p\\) => this\\.translate\\.instant\\(k, p\\), '${dir}\\.confirm\\.openNote', row\\) \\}\\)`));
    }
    for (const lang of ['vi', 'en']) {
      const confirm = at(i18n(dir, lang), `${dir}.confirm`);
      assert.ok(confirm.deactivate.line.endsWith('{{n}}{{open}}'), `${lang}: ${confirm.deactivate.line}`);
      assert.ok(confirm.deactivateBulk.line.endsWith('{{n}}{{open}}'), `${lang}: ${confirm.deactivateBulk.line}`);
      assert.match(confirm.openNote, /^, .*\{\{n\}\}/);
    }
  });
}

test('Đối tác · Nhóm đối tác: đủ khoá hộp đếm của lõi ở hai tiền tố, vi / en; Định nghĩa ca: đủ bốn khoá hộp hỏi', () => {
  for (const lang of ['vi', 'en']) {
    for (const dir of ['partner', 'partner-group']) {
      const all = i18n(dir, lang);
      for (const prefix of [`${dir}.confirm.deactivate`, `${dir}.confirm.deactivateBulk`]) for (const key of core.mod.countConfirmI18nKeys(prefix)) assert.ok(at(all, key), `${lang} thiếu ${key}`);
      assert.match(at(all, `${dir}.confirm.deactivate.line`), /\{\{n\}\}/);
      assert.match(at(all, `${dir}.confirm.deactivateBulk.summary`), /\{\{n\}\}/);
    }
    const shift = at(i18n('shift-definition', lang), 'shift-definition.confirmDeactivate');
    assert.match(shift.title, /\{\{name\}\}/);
    assert.match(shift.message, /\{\{n\}\}/);
    assert.ok(shift.ok && shift.cancel);
  }
});
