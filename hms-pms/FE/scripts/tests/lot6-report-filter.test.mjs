// =============================================================================
// lot6-report-filter.test.mjs — canh lượt UI/UX đợt 6 (RevenueReport · OperationsReport · GuestReport), chỉ FE, không đổi nghiệp vụ:
//   (1) hàng lọc của 16 trang báo cáo: MỘT hàng ô rộng theo nội dung (không xếp chồng kín bề ngang) + hàng nút riêng; CSS chung ở report-filter/report-filter.scss;
//   (2) KHÔNG còn nhóm nút liền khối (ct-choice-group) ở ba module — «Cách xem» / «Tính theo» / «Loại số dư» / «Trạng thái đơn» là ô chọn có nhãn;
//   (3) câu trạng thái chưa bấm Xem không nhắc «khách sạn» (màn không có ô chọn khách sạn — khách sạn theo vai trò).
//   Chạy: `node --test scripts/tests/lot6-report-filter.test.mjs`.
// =============================================================================

import test from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync, readdirSync, statSync, existsSync } from 'node:fs';
import { join } from 'node:path';
import { APP } from './_ts-loader.mjs';

const MAIN = join(APP, 'features', 'main');
const MODS = ['revenue-report', 'operations-report', 'guest-report'];
const walk = (d) => readdirSync(d).flatMap((n) => { const p = join(d, n); return statSync(p).isDirectory() ? walk(p) : [p]; });
const htmlOf = (mod) => walk(join(MAIN, mod)).filter((f) => f.endsWith('.html'));
const get = (obj, path) => path.split('.').reduce((o, k) => (o == null ? o : o[k]), obj);

test('Ba module báo cáo: không còn nhóm nút liền khối; mười hai chỗ đổi thành ô chọn một giá trị có nhãn', () => {
  let selects = 0;
  for (const mod of MODS) {
    const vi = JSON.parse(readFileSync(join(MAIN, mod, 'i18n', 'vi.json'), 'utf8'));
    const en = JSON.parse(readFileSync(join(MAIN, mod, 'i18n', 'en.json'), 'utf8'));
    for (const f of htmlOf(mod)) {
      const t = readFileSync(f, 'utf8');
      assert.doesNotMatch(t, /ct-choice-group|type="choice"/, `${f}: còn nhóm nút liền khối`);
      for (const m of t.matchAll(/<ct-select-for-storage class="input-sm mb-0 rpt-w-mode"[^>]*\[dataSource\]="(\w+)"\s*\n\s*\[label\]="'([^']+)' \| translate" \[ngModel\]="filter\.(\w+)" \(ngModelChange\)="setField\('(\w+)', \+\(\$event \?\? 0\)\)">/g)) {
        selects++;
        assert.equal(m[3], m[4], `${f}: ô chọn đọc / ghi hai trường khác nhau`);
        assert.equal(typeof get(vi, m[2]), 'string', `${m[2]} (vi)`);
        assert.equal(typeof get(en, m[2]), 'string', `${m[2]} (en)`);
      }
    }
  }
  assert.equal(selects, 12);
});

test('Ba thanh lọc: hàng ô (ng-content) + hàng nút tách riêng, trong khung rpt-filter; CSS chung MỘT nguồn', () => {
  for (const [mod, file] of [['revenue-report', 'revenue-report-toolbar'], ['operations-report', 'operations-report-toolbar'], ['guest-report', 'guest-report-toolbar']]) {
    const t = readFileSync(join(MAIN, mod, 'parts', `${file}.component.ts`), 'utf8');
    assert.match(t, /<div class="rpt-filter" role="search">\s*<div class="rpt-filter__fields"><ng-content \/><\/div>\s*<div class="rpt-filter__actions">/, `${file}: khung`);
    assert.match(t, /styleUrl: '\.\.\/\.\.\/report-filter\/report-filter\.scss',\s*encapsulation: ViewEncapsulation\.None,/, `${file}: CSS chung`);
    assert.doesNotMatch(t, /g-cluster g-gap-2/, `${file}: không còn hàng gộp ô + nút`);
    // nút chính vẫn nằm trong hàng nút và vẫn khoá theo `viewBlockKey` (lý do ở title)
    assert.match(t, /rpt-filter__actions[\s\S]*viewBlockKey/, `${file}: nút Xem`);
  }
  const scss = readFileSync(join(MAIN, 'report-filter', 'report-filter.scss'), 'utf8');
  const code = scss.replace(/\/\/.*$/gm, '');
  assert.doesNotMatch(code, /!important|#[0-9a-fA-F]{3,8}\b|font\s*:/, 'token lõi, không màu / !important / font tắt');
  for (const v of ['--rpt-w-range', '--rpt-w-date', '--rpt-w-select', '--rpt-w-mode', '--rpt-w-text', '--rpt-w-wide']) assert.match(code, new RegExp(`${v}:`), v);
  for (const sel of ['.rpt-filter__fields > ct-date-range', '.rpt-filter__fields > ct-date ', '.rpt-filter__fields > ct-textbox', '.rpt-filter__fields > .rpt-w-mode', '.rpt-filter__fields > .rpt-w-wide']) assert.ok(code.includes(sel), sel);
  assert.match(code, /padding-block-start:\s*var\(--g-space-3\)/, 'chừa chỗ cho nhãn nổi của ô đầu hàng');
  assert.equal(existsSync(join(MAIN, 'report-filter', 'report-filter.scss')), true);
});

test('Câu «chưa bấm Xem» không nhắc khách sạn (màn không có ô chọn khách sạn); nhãn «Xem theo» của báo cáo kiểm soát nội bộ gọn', () => {
  for (const mod of ['revenue-report', 'operations-report']) {
    for (const lang of ['vi', 'en']) {
      const dict = JSON.parse(readFileSync(join(MAIN, mod, 'i18n', `${lang}.json`), 'utf8'))[mod];
      assert.doesNotMatch(dict.notViewed, /khách sạn|hotel/i, `${mod}/${lang}`);
    }
  }
  const ops = JSON.parse(readFileSync(join(MAIN, 'operations-report', 'i18n', 'vi.json'), 'utf8'))['operations-report'];
  assert.equal(ops.control.viewMode, 'Xem theo');
});

test('Nút «Chọn tất cả / Bỏ tất cả» luôn nằm CÙNG khối .rpt-pair với ô chọn nhiều của nó (xuống dòng thì đi cùng nhau, không mồ côi)', () => {
  let pairs = 0;
  for (const mod of MODS) {
    for (const f of htmlOf(mod)) {
      const t = readFileSync(f, 'utf8');
      const BTN = /<g-button[^>]*\(click\)="(selectAll\w*|clearRoomTypes|clearWarehouses)\(\)"/g;
      const buttons = t.match(BTN) ?? [];
      const blocks = [...t.matchAll(/<div class="rpt-pair">([\s\S]*?)<\/div>/g)].map((m) => m[1]);
      const inBlocks = blocks.flatMap((b) => b.match(BTN) ?? []);
      assert.equal(inBlocks.length, buttons.length, `${f}: nút chọn tất cả / bỏ tất cả phải nằm trong .rpt-pair`);
      for (const b of blocks) { assert.match(b, /^\s*<ct-select-for-storage/, `${f}: khối mở đầu bằng ô chọn`); pairs++; }
    }
  }
  assert.equal(pairs, 5, 'năm trang có nút chọn tất cả');
  const code = readFileSync(join(MAIN, 'report-filter', 'report-filter.scss'), 'utf8').replace(/\/\/.*$/gm, '');
  for (const sel of ['.rpt-filter__fields > .rpt-pair', '.rpt-pair > ct-select-for-storage', '.rpt-pair > .rpt-w-wide']) assert.ok(code.includes(sel), sel);
});
