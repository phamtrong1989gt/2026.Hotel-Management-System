// Dev 2026-12-27 «click vào nháy form input search vì ko cố định thẻ … áp dụng cho mọi danh sách PMS»: ô lọc ở hàng tiêu đề đứng yên đúng bề rộng cột (src/styles.scss đặt lại hai biến giãn của lõi).
// Vì ô không còn giãn 240px khi rê / bấm: ô hai ngày cần cột từ 210px (đo ở hộp «Tra cứu ca»), cột hẹp hơn dùng bản gọn `findDateRange({ compact: true })`.
import { test } from 'node:test';
import assert from 'node:assert/strict';
import { existsSync, readFileSync, readdirSync } from 'node:fs';
import { join } from 'node:path';
import { APP } from './_ts-loader.mjs';

const MIN_TWO_DATES = 210;   // px — cột hẹp hơn thì «01/12/2026 – 05/12/2026» bị cắt
const styles = readFileSync(join(APP, '..', 'styles.scss'), 'utf8').replace(/\/\/[^\n]*/g, '');
const coreRoot = join(APP, '..', '..', '..', '..', '..', '0.Core', 'src', 'Core', 'FE', 'platform');
const coreScss = readFileSync(join(coreRoot, 'theme', 'styles', '_custom.scss'), 'utf8');

test('styles.scss khoá hai biến giãn của lõi tại khung ô lọc, đặt SAU khối lõi', () => {
  const rule = /^\.findRow \.filters-container \{ --g-find-expand-w: 100%; --g-find-shift: 0px; \}$/m;
  assert.match(styles, rule);
  assert.ok(styles.search(rule) > styles.indexOf('@import "platform/theme/styles/custom"'), 'luật của PMS đứng sau khối của lõi');
});

test('lõi vẫn giãn ô lọc bằng đúng hai biến đó — lõi đổi tên thì khoá của PMS mất tác dụng', () => {
  assert.match(coreScss, /width: max\(100%, var\(--g-find-expand-w\)\)/);
  assert.match(coreScss, /margin-left: var\(--g-find-shift\)/);
});

test('danh sách chọn mở từ ô lọc rộng theo nội dung, không bó theo cột hẹp', () => {
  assert.match(styles, /^\.findRow \.cdk-overlay-pane:has\(> \.mat-mdc-select-panel\) \{ min-inline-size: max-content; \}$/m);
});

test('cột khoảng ngày: ô hai ngày thì đủ 210px, hẹp hơn thì bản gọn', () => {
  const FEATURES = join(APP, 'features');
  const bad = [];
  let seen = 0;
  for (const f of readdirSync(FEATURES, { recursive: true }).map(String)) {
    if (!f.endsWith('.component.ts') || /^sample[\\/]/.test(f)) continue;
    // Màn tự vẽ ô bằng <ct-date-range> trong #findTpl (khoá máy chủ khác `<param>From / To`) ⇒ `compact` khai ở cột không có tác dụng, chỉ còn cách đủ rộng.
    const html = join(FEATURES, f.replace(/\.ts$/, '.html'));
    const handDrawn = existsSync(html) && /<ng-template #findTpl[\s\S]*?<ct-date-range/.test(readFileSync(html, 'utf8'));
    for (const line of readFileSync(join(FEATURES, f), 'utf8').split('\n')) {
      if (!/\bcol\('/.test(line) || !/findDateRange\(|type: 'daterange'/.test(line)) continue;
      seen++;
      if (/compact: true/.test(line) && !handDrawn) continue;
      const width = Number(line.match(/width: '(\d+)px'/)?.[1] ?? 0);
      if (width < MIN_TWO_DATES) bad.push(`${f}: ${line.trim().slice(0, 90)}`);
    }
  }
  assert.ok(seen >= 15, `đọc được cột khoảng ngày (thấy ${seen})`);
  assert.deepEqual(bad, [], `cột dưới ${MIN_TWO_DATES}px: khai findDateRange({ compact: true }) hoặc nới cột`);
});
