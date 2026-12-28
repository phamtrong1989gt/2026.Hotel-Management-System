// report-progress-no-jump.test.mjs — màn báo cáo: vạch «đang nạp lại» không chiếm chỗ, đổi trang không đẩy bảng xuống rồi kéo lên (dev 2026-12-28).
// Trước khi sửa, đo trên màn thật: bảng tụt 16px ở trang, 32px ở Đối chiếu hoá đơn, 36px ở hộp chi tiết.
//   Chạy: node --test scripts/tests/report-progress-no-jump.test.mjs

import test from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync, readdirSync } from 'node:fs';
import { join } from 'node:path';
import { APP } from './_ts-loader.mjs';

const MAIN = join(APP, 'features', 'main');
const templates = ['guest-report', 'operations-report', 'revenue-report'].flatMap((dir) =>
  readdirSync(join(MAIN, dir), { recursive: true }).map(String).filter((f) => f.endsWith('.html')).map((f) => join(dir, f)));

/** Mọi thẻ `mat-progress-bar` của template kèm thẻ mở của phần tử cha TRỰC TIẾP (bỏ chú thích; thẻ tự đóng / thẻ rỗng không mở cấp). */
function bars(html) {
  const open = [];
  const found = [];
  for (const [tag, close, name, , self] of html.replace(/<!--[\s\S]*?-->/g, '').matchAll(/<(\/?)([a-z][\w-]*)((?:"[^"]*"|[^">])*?)(\/?)>/g)) {
    if (close) { open.pop(); continue; }
    if (name === 'mat-progress-bar') found.push({ tag, parent: open.at(-1) });
    if (!self && !['br', 'hr', 'img', 'input'].includes(name)) open.push(tag);
  }
  assert.equal(open.length, 0, 'thẻ mở / đóng khớp nhau (bộ đọc của test còn đúng)');
  return found;
}

test('mọi vạch tiến trình của ba nhóm báo cáo không chiếm chỗ, nằm trực tiếp trong cột .g-stack', () => {
  let over = 0;
  for (const file of templates) {
    for (const { tag, parent } of bars(readFileSync(join(MAIN, file), 'utf8'))) {
      if (/\[class\.is-invisible\]=/.test(tag)) continue;   // giữ chỗ sẵn, chỉ ẩn / hiện
      assert.match(tag, /class="pms-progress-over"/, `${file}: thiếu lớp pms-progress-over`);
      assert.match(parent, /class="[^"]*\bg-stack\b/, `${file}: cha trực tiếp phải là .g-stack (nơi neo vạch)`);
      over++;
    }
  }
  assert.ok(over >= 25, `đã soát ${over} vạch`);
});

test('kiểu dáng: vạch đặt tuyệt đối trong lề trên của cột chứa nó', () => {
  const scss = readFileSync(join(APP, '..', 'styles.scss'), 'utf8');
  assert.match(scss, /^\.g-stack:has\(> \.pms-progress-over\) \{ position: relative; \}/m);
  assert.match(scss, /^\.mat-mdc-progress-bar\.pms-progress-over \{ position: absolute; inset: calc\(-1 \* var\(--g-space-2\)\) 0 auto; \}/m);
});

// ————— Bấm «Xem» lần nữa (dev 2026-12-28): trước khi sửa thẻ co 906 → 313 → 906px, ô số và thẻ phía trên mất rồi hiện lại, dòng «Bộ lọc đã đổi» đẩy cả màn 26px —————

const html = (file) => readFileSync(join(MAIN, file), 'utf8').replace(/<!--[\s\S]*?-->/g, '').replace(/\r\n/g, '\n');

/** Mọi khung xương của template kèm danh sách thẻ mở đang bọc nó (ngoài → trong). */
function skeletons(source) {
  const open = [];
  const found = [];
  for (const [tag, close, name, , self] of source.matchAll(/<(\/?)([a-z][\w-]*)((?:"[^"]*"|[^">])*?)(\/?)>/g)) {
    if (close) { open.pop(); continue; }
    if (name === 'g-skeleton') found.push([...open]);
    if (!self && !['br', 'hr', 'img', 'input'].includes(name)) open.push(tag);
  }
  return found;
}

test('màn có nút «Xem»: mọi khung xương nằm trong khối giữ chiều cao, phân trang cùng khối', () => {
  let screens = 0;
  let blocks = 0;
  const seen = {};
  for (const file of templates.filter((f) => /<app-(guest|operations|revenue)-report-toolbar /.test(html(f)))) {
    screens++;
    for (const parents of skeletons(html(file))) {
      const when = (parents.at(-1) ?? '').match(/\[pmsHoldHeight\]="([^"]*)"/)?.[1];
      assert.ok(when, `${file}: khung xương phải nằm trực tiếp trong khối [pmsHoldHeight]`);
      seen[when] = (seen[when] ?? 0) + 1;
      blocks++;
    }
    assert.match(readFileSync(join(MAIN, file.replace(/\.html$/, '.ts')), 'utf8'), /imports: \[[^\]]*\bHoldHeightDirective\b/, `${file}: màn chưa khai HoldHeightDirective`);
  }
  assert.equal(screens, 18);
  // Đúng biểu thức ở đúng số khối: 15 lưới + 2 thẻ Đối chiếu · 2 bảng tổng Thanh toán · Tồn kho của Kiểm soát nội bộ · thân Night Audit và Báo cáo nhanh · bảng giao dịch Night Audit.
  assert.deepEqual(seen, { waiting: 17, '!report': 2, '!control': 1, reportLoading: 2, transactionsWaiting: 1 });
  assert.equal(blocks, 23);
});

test('điều kiện giữ chiều cao trùng điều kiện vẽ khung xương', () => {
  for (const file of templates) {
    const source = html(file);
    assert.doesNotMatch(source, /isProcess\.listDataTable && !result/, `${file}: dùng getter waiting của lớp nền`);
    if (source.includes('@else if (waiting) {')) assert.match(source, /<div class="g-card__body g-stack g-stack--sm" \[pmsHoldHeight\]="waiting">/, file);
  }
  for (const kind of ['guest', 'operations', 'revenue']) {
    const base = readFileSync(join(MAIN, `${kind}-report`, 'parts', `${kind}-report-page.base.ts`), 'utf8');
    assert.match(base, /get waiting\(\): boolean \{ return this\.viewed && this\.isProcess\.listDataTable && !this\.result; \}/, kind);
  }
  const na = html(join('revenue-report', 'night-audit', 'revenue-report-night-audit.component.html'));
  assert.match(na, /\[pmsHoldHeight\]="transactionsWaiting">[\s\S]*?@else if \(transactionsWaiting\) \{\s*<g-skeleton/);
  assert.match(na, /\[class\.is-hidden\]="!viewed \|\| failed \|\| !hasRole\(roleKey\['Detail'\]\)"/, 'thẻ giao dịch ẩn bằng lớp của lõi ([hidden] bị .g-card đè)');
});

test('khối phía trên bảng không biến mất trong lúc chờ', () => {
  assert.match(html(join('guest-report', 'payments', 'guest-report-payments.component.html')), /@if \(viewed && !failed\) \{/);
  assert.match(html(join('guest-report', 'guests', 'guest-report-guests.component.html')), /@if \(viewed && !failed\) \{/);
  assert.match(html(join('operations-report', 'arrival', 'operations-report-arrival.component.html')), /@if \(viewed && !failed\) \{/);
  assert.match(html(join('revenue-report', 'service-revenue', 'revenue-report-service-revenue.component.html')), /<div class="g-stack" \[pmsHoldHeight\]="waiting">\s*@if \(viewed && !failed && \(result\?\.mismatchCount/);
});

test('hàng lọc: «Bộ lọc đã đổi» và «đang tính» nằm cùng dòng Ngày hệ thống, không thêm dòng mới', () => {
  for (const kind of ['guest', 'operations', 'revenue']) {
    const bar = readFileSync(join(MAIN, `${kind}-report`, 'parts', `${kind}-report-toolbar.component.ts`), 'utf8');
    const line = bar.match(/<p class="g-text--xs g-text--muted g-m-0">[\s\S]*?<\/p>/)?.[0] ?? '';
    assert.match(line, /systemDateLine[\s\S]*@if \(host\.filterChanged\) \{ · <span class="g-text--warn" role="status">/, kind);
    assert.equal(bar.split('host.filterChanged').length, 2, `${kind}: chỉ một chỗ`);
    if (kind === 'guest') assert.match(line, /@if \(host\.slow\) \{ · <span role="status">/);
  }
});

test('chỉ thị: đo lúc bắt đầu chờ, thả khi hết chờ, khối vừa dựng thì không giữ', async () => {
  const source = readFileSync(join(APP, 'features', 'shared', 'hold-height.directive.ts'), 'utf8');
  const body = source.match(/ngOnChanges\(changes: SimpleChanges\): void \{([\s\S]*?)\n {2}\}/)[1];
  const run = new Function('changes', body);
  const box = { getBoundingClientRect: () => ({ height: size }) };
  let size = 480.5;
  const at = (waiting, firstChange) => { const self = { pmsHoldHeight: waiting, box, height: null }; run.call(self, { pmsHoldHeight: { firstChange } }); return self.height; };
  assert.equal(at(true, false), 480.5);
  assert.equal(at(false, false), null);
  assert.equal(at(true, true), null, 'khối vừa dựng ở trạng thái chờ: không có chiều cao cũ');
  size = 0;
  assert.equal(at(true, false), null, 'khối đang ẩn (cao 0) thì không khoá ở 0');
  assert.match(source, /host: \{ '\[style\.height\.px\]': 'height', '\[class\.pms-hold-height\]': 'height !== null' \}/);
  const scss = readFileSync(join(APP, '..', 'styles.scss'), 'utf8').replace(/\r\n/g, '\n');
  assert.match(scss, /^\.pms-hold-height,\n\.pms-hold-height > g-skeleton \{ overflow: hidden; \}\n\.pms-hold-height > \.paginator-table \{ margin-top: auto; \}/m);
  assert.match(scss, /^\.pms-hold-height > \.paginator-table \.mat-mdc-paginator-range-label \{ visibility: hidden; \}/m, 'tổng số dòng của lần xem trước không còn hiện lúc chờ');
});

test('lúc chờ không hiện số của lần xem trước, cũng không hiện 0 giả', () => {
  for (const file of templates) for (const [line] of html(file).matchAll(/<p class="g-card__subtitle">[\s\S]*?<\/p>/g)) assert.doesNotMatch(line, /(totalRows|transactionCount) \?\? 0/, file);
  const na = readFileSync(join(MAIN, 'revenue-report', 'night-audit', 'revenue-report-night-audit.component.ts'), 'utf8').replace(/\r\n/g, '\n');
  const onView = na.match(/onView\(\): void \{([\s\S]*?)\n {2}\}/)[1];
  assert.match(onView, /this\.report = null;[\s\S]*this\.loadError = false;[\s\S]*this\.listData = \[\];[\s\S]*\.nightAudit\(/);
});
