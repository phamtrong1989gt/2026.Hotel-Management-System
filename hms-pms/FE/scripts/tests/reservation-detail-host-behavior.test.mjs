// =============================================================================
// reservation-detail-host-behavior.test.mjs — SÁU LỚP TÁCH của hộp chi tiết đơn gọi hàm của hộp qua `host` mà KHÔNG mất `this` (A-238, K3-4; sửa lỗi 28/12/2026).
//   Lỗi đã xảy ra: `get can() { return this.host.can; }` rồi `this.can(x)` ⇒ hàm của hộp chạy với `this` = lớp tách ⇒ «this.hasRole is not a function» ⇒ hộp đơn đứng mãi ở khung xám. Kiểm kiểu và test đọc chuỗi đều không thấy.
//   Chạy ĐÚNG sáu lớp thật với một `host` giả có hàm nằm trên prototype và tự kiểm `this`; mọi import ngoài là bản rỗng. Đột biến trên BẢN SAO: đặt `RESERVATION_DETAIL_DIR`.
// =============================================================================

import test, { after } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync, readdirSync } from 'node:fs';
import { join } from 'node:path';
import { APP, loadTs } from './_ts-loader.mjs';

const DIR = process.env.RESERVATION_DETAIL_DIR || join(APP, 'features', 'main', 'reservation', 'detail');
const FILES = readdirSync(DIR).filter((x) => x.endsWith('.ts') && /constructor\(private readonly host: \w+\)/.test(readFileSync(join(DIR, x), 'utf8')));

/** Bản rỗng cho mọi import của tệp: tên hoa ⇒ lớp / hằng nhận mọi khoá, tên thường ⇒ hàm. `batchOpAllowed` gọi đúng hàm hỏi quyền được truyền vào (như bản thật). */
const stubOf = (name) => {
  if (name === 'batchOpAllowed') return 'export const batchOpAllowed = (_op: any, _ro: any, can: (a: string) => boolean) => can("BatchRun");';
  if (/^[A-Z][A-Z0-9_]*$/.test(name)) return `export const ${name} = new Proxy({} as any, { get: (_t, k) => (typeof k === 'string' ? k : undefined) });`;
  if (/^[A-Z]/.test(name)) return `export class ${name} { changed = { subscribe: () => ({ unsubscribe() {} }) }; constructor(..._a: any[]) {} }`;
  return `export const ${name} = (..._a: any[]) => undefined as any;`;
};

const loadedAll = [];
async function load(file) {
  const src = readFileSync(join(DIR, file), 'utf8'); const stubs = {};
  for (const [, typeOnly, names, spec] of src.matchAll(/^import (type )?\{([\s\S]*?)\} from '([^']+)';/gm)) {
    if (typeOnly) continue;
    stubs[spec] = names.split(',').map((x) => x.trim()).filter((x) => x && !x.startsWith('type ')).map(stubOf).join('\n');
  }
  const loaded = await loadTs(join(DIR, file), { stubs }); loadedAll.push(loaded);
  return { file, src, cls: Object.values(loaded.mod).find((x) => typeof x === 'function' && /^class /.test(String(x))) };
}
const PARTS = []; for (const f of FILES) PARTS.push(await load(f));
after(() => { for (const x of loadedAll) x.cleanup(); });

/** Tên mọi hàm chuyển tiếp của lớp tách (nhận dạng bằng CHỮ KÝ `private x(...args: `, không bằng thân — thân sai vẫn phải bị thử). */
const forwards = (src) => [...src.matchAll(/^  private (\w+)\(\.\.\.args: /gm)].map((m) => m[1]);

test('tìm thấy đủ sáu lớp tách và lớp nào cũng có hàm chuyển tiếp', () => {
  assert.deepEqual([...FILES].sort(), ['reservation-batch-selection.ts', 'reservation-detail-satellites.ts', 'reservation-grid-view.ts', 'reservation-price-edit.ts', 'reservation-room-panel.ts', 'reservation-today-work.ts']);
  for (const p of PARTS) assert.ok(p.cls && forwards(p.src).length > 0, p.file);
});

test('không lớp tách nào LẤY hàm của hộp ra bằng get rồi gọi (mất this)', () => {
  for (const { file, src } of PARTS) {
    const taken = [...src.matchAll(/get (\w+)\(\)[^{]*\{ return this\.host\.(\w+); \}/g)].map((m) => m[1]);
    assert.ok(taken.length > 0, `${file}: không đọc được lối đọc nào — mẫu tìm đã lệch`);
    assert.deepEqual(taken.filter((n) => new RegExp(`this\\.${n}(?:\\?\\.)?\\(`).test(src)), [], file);
  }
});

test('không lớp tách nào đem hàm của hộp đi chỗ khác mà không gọi ngay (callback, gán biến)', () => {
  for (const { file, src } of PARTS) {
    const code = src.replace(/\/\*[\s\S]*?\*\/|\/\/.*$/gm, '');
    for (const name of forwards(src)) assert.doesNotMatch(code, new RegExp(`this\\.(?:host\\.)?${name}\\b(?!\\()`), `${file}: ${name}`);
  }
});

test('mỗi hàm chuyển tiếp chạy trên ĐÚNG hộp, giữ nguyên đối số và kết quả', () => {
  for (const { file, src, cls } of PARTS) {
    for (const name of forwards(src)) {
      class Host {} let seen = null; const result = { of: name };
      Host.prototype[name] = function (...args) { seen = { self: this, args }; return result; };
      const host = new Host(); const part = new cls(host);
      assert.equal(part[name]('a', 7), result, `${file}: ${name} không trả kết quả của hộp`);
      assert.ok(seen?.self === host, `${file}: ${name} chạy với this không phải hộp`);
      assert.deepEqual(seen.args, ['a', 7], `${file}: ${name}`);
    }
  }
});

const partOf = (file) => PARTS.find((p) => p.file === file).cls;

test('mở đơn: hỏi quyền lô đi qua hasRole của hộp (đúng ca đã lỗi)', () => {
  class Host { hasRole(key) { return key === 'k-run'; } can(action) { return this.hasRole({ BatchRun: 'k-run' }[action]); } }
  const Batch = partOf('reservation-batch-selection.ts');
  assert.equal(new Batch(new Host()).addRoomsAllowed, true);
  class Denied extends Host { hasRole() { return false; } }
  assert.equal(new Batch(new Denied()).addRoomsAllowed, false);
});

test('mở đơn: dựng lưới khi chưa có giá vẫn dựng được khối «Lưu trú» của hộp (đúng ca đã lỗi)', () => {
  class Host { grid = null; panel = { buildStayInfo: () => ['lưu trú'] }; buildStayInfo() { return this.panel.buildStayInfo(); } }
  const host = new Host(); new (partOf('reservation-grid-view.ts'))(host).refreshGrid();
  assert.deepEqual(host.stayInfo, ['lưu trú']);
});
