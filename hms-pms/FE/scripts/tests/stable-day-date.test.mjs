// =============================================================================
// stable-day-date.test.mjs — lỗi TREO MÀN 2026-12-03 (`/declaration/guest-list`): `[ngModel]="asDate(day)"` mà `asDate` trả `new Date(...)` MỚI mỗi lượt kiểm
// ⇒ NgModel thấy «đổi» (Object.is) ⇒ setValue trong microtask + markForCheck ⇒ zone.js kiểm lại ⇒ Date mới … vòng lặp vô hạn.
// (1) `stableDayDate` trả CÙNG một đối tượng cho cùng một ngày; (2) CHỐT CHẶN toàn app: mọi `[ngModel]="asDate(...)"` trong .html phải thuộc component có
//     `asDate` gọi `stableDayDate` (màn mới chép mẫu cũ sẽ đỏ ở đây).
// =============================================================================

import test, { after } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync, readdirSync, statSync, existsSync } from 'node:fs';
import { join } from 'node:path';
import { APP, loadTs } from './_ts-loader.mjs';

const { mod: util, cleanup } = await loadTs(join(APP, 'features', 'shared', 'stable-day-date.util.ts'));
after(cleanup);

test('stableDayDate: cùng ngày ⇒ CÙNG đối tượng Date (không tạo mới mỗi lượt kiểm); ngày khác ⇒ đối tượng khác; giờ 00:00 giờ máy', () => {
  const a = util.stableDayDate('2026-12-03');
  const b = util.stableDayDate('2026-12-03');
  assert.ok(a instanceof Date);
  assert.ok(Object.is(a, b), 'phải là cùng một đối tượng — Date mới làm [ngModel] lặp vô hạn');
  assert.ok(Object.is(util.stableDayDate('2026-12-03T00:00:00'), a), 'chuỗi ISO cùng ngày dùng chung đối tượng');
  assert.notStrictEqual(util.stableDayDate('2026-12-04'), a);
  assert.deepEqual([a.getFullYear(), a.getMonth(), a.getDate(), a.getHours(), a.getMinutes()], [2026, 11, 3, 0, 0]);
});

test('stableDayDate: trống / sai dạng ⇒ null', () => {
  for (const v of [null, undefined, '', '  ', '03/12/2026', 'abc']) assert.equal(util.stableDayDate(v), null, String(v));
});

/** Mọi tệp trong cây (đệ quy). */
function walk(dir, out = []) {
  for (const name of readdirSync(dir)) {
    const p = join(dir, name);
    if (statSync(p).isDirectory()) walk(p, out); else out.push(p);
  }
  return out;
}

test('CHỐT CHẶN: mọi `[ngModel]="asDate(...)"` thuộc component có asDate dùng stableDayDate (trực tiếp hoặc qua lớp nền đã kiểm)', () => {
  const html = walk(join(APP, 'features')).filter((f) => f.endsWith('.html') && /\[ngModel\]="asDate\(/.test(readFileSync(f, 'utf8')));
  // 2026-12-16: Dashboard M9 đưa ô Ngày xem vào khối `ops-dash-filter` ([ngModel]="date()"), trang truyền `[date]="asDate(...)"` ⇒ còn 6 màn bind thẳng; canh riêng dòng nối đó ở dưới.
  // 2026-12-24 (review UX S5b): «Sửa ngày hệ thống» và «Rà soát dữ liệu» chuyển ô ngày vào form thật (giá trị đặt MỘT lần qua stableDayDate / dayAsDate, đổi ngày bằng isoDay theo lịch địa phương) ⇒ còn 4 màn bind thẳng.
  assert.ok(html.length >= 4, `phải thấy các màn đã biết (thấy ${html.length})`);
  const dashboard = readFileSync(join(APP, 'features', 'main', 'operations-report', 'dashboard', 'operations-report-dashboard.component.html'), 'utf8');
  assert.match(dashboard, /<ops-dash-filter \[date\]="asDate\(filter\.date\)" \[maxDate\]="maxDate"/, 'Dashboard: ngày truyền vào khối lọc phải là đối tượng ổn định (asDate / maxDate của lớp nền)');
  const bad = [];
  for (const h of html) {
    const ts = h.replace(/\.html$/, '.ts');
    const src = existsSync(ts) ? readFileSync(ts, 'utf8') : '';
    const own = /asDate\([^)]*\)[^{]*\{[^}]*stableDayDate\(/.test(src);
    // Lớp nền báo cáo vận hành định nghĩa asDate một lần cho mọi trang con.
    const viaBase = !/\basDate\(/.test(src) && /extends OperationsReportPageBase/.test(src);
    if (!own && !viaBase) bad.push(h.slice(APP.length));
  }
  assert.deepEqual(bad, [], 'component có [ngModel]="asDate(...)" mà asDate không dùng stableDayDate');
  const base = readFileSync(join(APP, 'features', 'main', 'operations-report', 'parts', 'operations-report-page.base.ts'), 'utf8');
  assert.match(base, /asDate\([^)]*\)[^{]*\{\s*return stableDayDate\(/, 'lớp nền báo cáo vận hành phải dùng stableDayDate');
});

test('[ngModel] / [ngModelFrom] / [ngModelTo] không nhận đối tượng MỚI mỗi lượt vẽ: hàm trả mảng hoặc Date phải đi qua stable* — nếu không trang treo (đã xảy ra ở Tồn kho, Báo cáo doanh thu)', async () => {
  const { readdirSync, readFileSync, existsSync } = await import('node:fs');
  const { join, dirname, resolve } = await import('node:path');
  const { fileURLToPath } = await import('node:url');
  const root = join(dirname(fileURLToPath(import.meta.url)), '..', '..', 'src', 'app', 'features');
  const read = (file) => existsSync(file) ? readFileSync(file, 'utf8').replace(/\r\n/g, '\n') : null;
  /** Thân hàm / getter ở chính tệp, không có thì tìm lên lớp cha (import tương đối). */
  const lookup = (file, name, depth = 0) => {
    const ts = read(file);
    if (ts === null) return null;
    const def = new RegExp('^\\s*(?:protected |public |private |override )*(?:get )?' + name + '\\([^)]*\\)\\s*:\\s*([^{]*?)\\s*\\{', 'm').exec(ts);
    if (def) {
      let open = 1, end = def.index + def[0].length;
      while (open && end < ts.length) { if (ts[end] === '{') open++; else if (ts[end] === '}') open--; end++; }
      return { file, type: def[1], body: ts.slice(def.index + def[0].length, end - 1).trim() };
    }
    const parent = depth < 3 && /extends\s+([A-Za-z]+)/.exec(ts)?.[1];
    const from = parent && new RegExp('import[^;]*\\b' + parent + "\\b[^;]*from '(\\.[^']+)'").exec(ts)?.[1];
    return from ? lookup(resolve(dirname(file), from) + '.ts', name, depth + 1) : null;
  };
  const bad = new Set();
  let bound = 0;
  for (const rel of readdirSync(root, { recursive: true })) {
    if (!rel.endsWith('.ts') || /(^|[\\/])sample[\\/]/.test(rel)) continue;
    const file = join(root, rel);
    const html = (read(file.replace(/\.ts$/, '.html')) ?? '') + read(file);
    for (const m of html.matchAll(/\[ngModel(?:From|To)?\]="([A-Za-z_]\w*)(?:\([^"]*\))?"/g)) {
      const def = lookup(file, m[1]);
      if (!def) continue;
      bound++;
      if (/\[\]|\bDate\b/.test(def.type) && !/stable/.test(def.body) && !/^return this\.\w+;/.test(def.body)) bad.add(def.file.slice(root.length + 1).replace(/\\/g, '/') + ' → ' + m[1]);
    }
  }
  assert.ok(bound > 5, 'bộ quét lệch: không tìm thấy hàm nào gắn vào mô hình');
  assert.deepEqual([...bad], []);
});
