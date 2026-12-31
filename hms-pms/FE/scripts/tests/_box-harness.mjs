// =============================================================================
// _box-harness.mjs — dựng «hộp giả» từ mã THẬT của component Angular để test chạy được trong `node --test` (không Angular, không DOM).
//
//   `box(key, heads, deps, state)` lấy NGUYÊN VĂN các thành viên của lớp component (theo dòng khai báo thụt 2, tới ngoặc đóng của thân), biên dịch thành một lớp nhỏ và chạy với
//   `this` giả (`state`) — nên một ca test chạy ĐÚNG mã đang chạy trong ứng dụng, đột biến mã là đỏ. `deps` = các tên tự do mà thân dùng (hàm thuần thật nạp bằng `loadTs`, hoặc stub).
//   Giới hạn nói thẳng: KHÔNG dựng component Angular, không có chu kỳ sống / ngOnChanges của control lõi — chỗ đó chỉ canh được bằng cờ `options.disabled` + tham chiếu options.
//   Đột biến trên BẢN SAO: đặt `RESERVATION_FE_DIR` (thư mục module) — mọi đường đọc ở đây theo biến đó.
//   Tên tệp bắt đầu bằng `_` và không kết thúc `.test.mjs` nên `node --test` không coi đây là tệp test.
// =============================================================================

import assert from 'node:assert/strict';
import { readFileSync } from './_component-source.mjs';
import { join } from 'node:path';
import typescript from 'typescript';
import { APP } from './_ts-loader.mjs';

export const DIR = process.env.RESERVATION_FE_DIR || join(APP, 'features', 'main', 'reservation');
export const raw = (...p) => readFileSync(join(DIR, ...p), 'utf8');
/** Bỏ chú thích HTML / khối / dòng để regex chỉ thấy mã. */
export const code = (text) => text.replace(/<!--[\s\S]*?-->/g, '').replace(/\/\*[\s\S]*?\*\//g, '').replace(/^\s*\/\/.*$/gm, '').replace(/\s\/\/.*$/gm, '');

export const BOXES = {
  guest: ['guest', 'reservation-guest-form'],
  edit: ['edit', 'reservation-edit-form'],
  room: ['room', 'reservation-room-form'],
  shorten: ['room', 'reservation-shorten-dialog'],
  sensitive: ['sensitive', 'reservation-sensitive-form'],
  import: ['import-guests', 'reservation-import-guests-form'],
  result: ['batch', 'reservation-batch-result'],
  detail: ['detail', 'reservation-detail'],
  checkout: ['check-out', 'reservation-check-out-form'],
  checkIn: ['check-in', 'reservation-check-in-form'],
  allRooms: ['batch', 'reservation-all-rooms-form'],
  undo: ['undo', 'reservation-undo-form'],
  batch: ['batch', 'reservation-batch-form'],
  cancel: ['cancel', 'reservation-cancel-form'],
  // Hộp của Folio (thư mục cạnh Đặt phòng)
  folioMain: ['../folio/main', 'folio-main'],
  folioPayment: ['../folio/payment', 'folio-payment-form'],
  folioCompensation: ['../folio/compensation', 'folio-compensation-form'],
};
export const html = (key) => code(raw(BOXES[key][0], `${BOXES[key][1]}.component.html`));
export const ts = (key) => code(raw(BOXES[key][0], `${BOXES[key][1]}.component.ts`));

/** `translate.instant` giả: trả khoá (kèm tham số nếu có) — ca test so khoá, không so chữ. */
export const t = (k, p) => (p ? `${k}:${JSON.stringify(p)}` : k);

/** Nguyên văn một thành viên của lớp component: từ dòng khai báo (thụt 2) tới ngoặc nhọn đóng của THÂN (bỏ qua ngoặc trong chữ ký). */
export function member(source, head) {
  const at = source.indexOf(`\n  ${head}`);
  assert.ok(at >= 0, `không thấy thành viên «${head}»`);
  let paren = 0;
  let depth = 0;
  let body = false;
  for (let i = at; i < source.length; i++) {
    const c = source[i];
    if (c === '(') paren++;
    else if (c === ')') paren--;
    else if (c === '{' && paren === 0 && !body && depth === 0 && ':|&<,'.includes(previousSignificant(source, i))) {
      // ngoặc nhọn của KIỂU trả về (`get x(): { a: 1 } {`) — bỏ qua tới ngoặc đóng tương ứng, chưa phải thân
      let inner = 0;
      for (; i < source.length; i++) { if (source[i] === '{') inner++; else if (source[i] === '}' && --inner === 0) break; }
    } else if (c === '{') { if (paren === 0) body = true; depth++; } else if (c === '}' && --depth === 0 && body && paren === 0) return source.slice(at, i + 1);
  }
  throw new Error(`không khớp ngoặc của «${head}»`);
}

/** Ký tự khác khoảng trắng đứng ngay trước vị trí `at`. */
function previousSignificant(source, at) {
  let i = at - 1;
  while (i >= 0 && /\s/.test(source[i])) i--;
  return i >= 0 ? source[i] : '';
}

/** Lớp CHỈ gồm các thành viên đã nêu của component THẬT, chạy với `this` giả (không Angular). */
export function box(key, heads, deps, state) {
  const source = ts(key);
  const js = typescript.transpileModule(`class Box {\n${heads.map((h) => member(source, h)).join('\n')}\n}`, { compilerOptions: { target: typescript.ScriptTarget.ES2022 } }).outputText;
  const Box = new Function(...Object.keys(deps), `${js}\nreturn Box;`)(...Object.values(deps));
  return Object.assign(new Box(), { translate: { instant: t }, band: [], ...state });
}

/** Mỗi dấu mốc phải CÓ và đứng đúng thứ tự trong mẫu. */
export function order(source, marks, where) {
  let last = -1;
  for (const mark of marks) {
    const at = source.indexOf(mark, last + 1);
    assert.ok(at > last, `${where}: «${mark}» không có hoặc sai thứ tự`);
    last = at;
  }
}

/** Đoạn mẫu của một khối `<section|aside ... data-section="x">` tới thẻ đóng của nó. */
export function section(source, name, tag = 'section') {
  const at = source.indexOf(`data-section="${name}"`);
  assert.ok(at >= 0, `không thấy khối ${name}`);
  return source.slice(at, source.indexOf(`</${tag}>`, at));
}

/** Mảng hằng khai ngoài lớp (`const X = [...]`) của component thật. */
export function listConst(key, name) {
  const found = new RegExp(`const ${name} = (\\[[^\\]]*\\])`).exec(ts(key));
  assert.ok(found, `không thấy mảng ${name}`);
  return new Function(`return ${found[1]};`)();
}
