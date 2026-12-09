// Hai lỗi từng lặp ở nhiều module, canh cho TOÀN BỘ màn thật (features/main + features/shared):
//   1. Hộp thoại tự đóng khi lõi đồng bộ danh mục (`changed$` kind `catalog`) hay làm mới tài khoản cùng khách sạn ⇒ mất phần đang nhập.
//   2. Validator trả lại `control.errors` (lỗi của lượt TRƯỚC) ⇒ ô đỏ mãi dù đã gõ đúng.
import { test } from 'node:test';
import assert from 'node:assert/strict';
import { readdirSync, readFileSync } from 'node:fs';
import { dirname, join, relative } from 'node:path';
import { fileURLToPath } from 'node:url';

const FEATURES = join(dirname(fileURLToPath(import.meta.url)), '..', '..', 'src', 'app', 'features');
const sources = ['main', 'shared'].flatMap((root) =>
  readdirSync(join(FEATURES, root), { recursive: true })
    .filter((f) => f.endsWith('.ts'))
    .map((f) => join(FEATURES, root, f)));
/** Mã đã bỏ chú thích (chú thích được phép nhắc tên mẫu sai). */
const code = (file) => readFileSync(file, 'utf8').replace(/\r\n/g, '\n').replace(/\/\*[\s\S]*?\*\//g, '').replace(/(^|[^:])\/\/[^\n]*/g, '$1');
const name = (file) => relative(FEATURES, file).replace(/\\/g, '/');

test('Đổi ngữ cảnh: không hộp nào đóng mà bỏ qua loại tín hiệu — đồng bộ danh mục không được làm mất phần đang nhập (lessons #25)', () => {
  let handlers = 0;
  const bad = [];
  for (const file of sources) {
    const text = code(file);
    const re = /onContextChanged\([^)]*\)\s*(?::\s*void)?\s*\{/g;
    while (re.exec(text)) {
      let depth = 1, i = re.lastIndex;
      while (depth && i < text.length) { if (text[i] === '{') depth++; else if (text[i] === '}') depth--; i++; }
      const body = text.slice(re.lastIndex, i - 1);
      handlers++;
      // đóng thì phải xét CẢ loại tín hiệu LẪN khách sạn hiện tại: tín hiệu `account` cũng đến khi mở khoá màn / đồng bộ lại quyền ở cùng khách sạn
      if (/(this\.close\(|dialogRef\??\.close\()/.test(body) && !(/\.kind\b/.test(body) && /currentDepartment/.test(body))) bad.push(name(file));
    }
  }
  assert.ok(handlers > 30, `chỉ tìm thấy ${handlers} móc onContextChanged — bộ quét lệch`);
  assert.deepEqual(bad, [], 'chỉ đóng khi change.kind === \'account\' và khách sạn thật sự đổi (sameHotel — lessons #14)');
});

test('Validator không trả lại control.errors: đó là lỗi của lượt trước, ô sẽ đỏ mãi; lỗi moneyInput do ct-money tự gắn (lessons #18)', () => {
  const bad = sources.filter((f) => /return\s+(control|ctl|c)\??\.errors\b/.test(code(f))).map(name);
  assert.deepEqual(bad, []);
});
