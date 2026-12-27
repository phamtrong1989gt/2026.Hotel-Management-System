// =============================================================================
// room-tones.test.mjs — MỘT bảng màu trạng thái phòng / buồng (K4-6, A-237 mục 7): Sơ đồ phòng · Buồng phòng · Phòng · Dashboard.
//   Chạy: `node --test scripts/tests/room-tones.test.mjs`.
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync, readdirSync } from 'node:fs';
import { join } from 'node:path';
import { APP, loadTs } from './_ts-loader.mjs';

const read = (...p) => readFileSync(join(APP, 'features', ...p), 'utf8');

let u;
let plan;
const loaded = [];
before(async () => {
  const a = await loadTs(join(APP, 'features', 'shared', 'room-tones.ts'));
  const b = await loadTs(join(APP, 'features', 'main', 'room-plan', 'parts', 'room-plan-tones.ts'));
  loaded.push(a, b);
  u = a.mod;
  plan = b.mod;
});
after(() => loaded.forEach((x) => x.cleanup()));

test('buồng phòng: Bẩn vàng · Đang dọn xám · Trống sạch xanh ngọc · Đã kiểm chàm · Không làm phiền tím; lạ ⇒ xám', () => {
  assert.deepEqual([0, 1, 2, 3, 4].map(u.housekeepingPalette), ['amber', 'grey', 'teal', 'indigo', 'purple']);
  for (const bad of [null, undefined, -1, 9]) assert.equal(u.housekeepingPalette(bad), 'grey', String(bad));
});

test('Sơ đồ phòng dùng CÙNG bảng (không chép bảng thứ hai); mỗi tông có lớp CSS, chỉ token lõi', () => {
  for (let d = 0; d <= 8; d++) assert.equal(plan.displayPalette(d), u.displayPalette(d), String(d));
  assert.doesNotMatch(read('main', 'room-plan', 'parts', 'room-plan-tones.ts'), /DISPLAY_TONES[^=\n]*= \{/);
  assert.match(read('main', 'room-plan', 'parts', '_room-plan-tones.scss'), /^@forward '\.\.\/\.\.\/\.\.\/shared\/room-tones';$/m);
  assert.doesNotMatch(read('main', 'room-plan', 'parts', '_room-plan-tones.scss'), /\.rp-tone--/);
  const scss = read('shared', '_room-tones.scss');
  for (const tone of new Set(Object.values(u.DISPLAY_TONES))) assert.match(scss, new RegExp(`\\.rp-tone--${tone}\\b`), tone);
  assert.doesNotMatch(scss.replace(/\/\/.*$/gm, ''), /#[0-9a-f]{3,8}\b|rgb\(/i);
});

test('nhãn trạng thái buồng dùng chung: lớp tông theo trạng thái, giữ icon + chữ', () => {
  const chip = read('shared', 'hk-status-chip.component.ts');
  assert.match(chip, /`rp-tone--\$\{housekeepingPalette\(this\.status\(\)\)\}`/);
  assert.match(chip, /<span class="rp-chip" \[ngClass\]="tone\(\)"[^>]*><mat-icon aria-hidden="true">\{\{ icon\(\) \}\}<\/mat-icon>\{\{ label\(\) \}\}<\/span>/);
  assert.match(read('shared', 'hk-status-chip.component.scss'), /@use '\.\/room-tones' as rp;\s*@include rp\.tones;/);
});

test('danh sách Buồng phòng và Phòng nối ô `#cellTpl` vào lưới', () => {
  for (const [folder, icons] of [['housekeeping', 'HK_STATUS_ICONS'], ['room', 'ROOM_HOUSEKEEPING_ICONS']]) {
    const html = read('main', folder, `${folder}.component.html`);
    assert.match(html, /\[content\]="cellTpl"/, folder);
    assert.match(html, /@case \('housekeepingStatus'\) \{\s*<pms-hk-status \[status\]="element\.housekeepingStatus" \[label\]="element\.housekeepingStatus \| lookupFormat: categoryData : 'housekeepingStatuses'" \[icon\]="hkIcons\[element\.housekeepingStatus\]" \/>/, folder);
    assert.match(html, /@default \{\s*<g-cell \[col\]="col"/, `${folder}: cột khác giữ mặc định`);
    const ts = read('main', folder, `${folder}.component.ts`);
    assert.match(ts, new RegExp(`readonly hkIcons = ${icons};`));
    assert.match(ts, /imports: \[[^\]]*HkStatusChipComponent\]/);
  }
  for (const file of readdirSync(join(APP, 'features', 'main', 'housekeeping')).filter((f) => f.endsWith('.ts'))) assert.doesNotMatch(read('main', 'housekeeping', file), /HK_STATUS_COLORS/);
});

test('Dashboard: chấm màu lấy từ bảng chung (kể cả Bẩn, Đang dọn)', () => {
  const ts = read('main', 'operations-report', 'parts', 'ops-dash-room-tiles.component.ts');
  assert.match(ts, /const MIX_DISPLAY = \{ outOfOrder: 0, dueOut: 1, occupied: 2, reserved: 3, dirty: 4, cleaning: 5 \} as const;/);
  assert.equal(ts.match(/dot: dot\(MIX_DISPLAY\[id\]\)/g).length, 2);
  const scss = read('main', 'operations-report', 'parts', 'ops-dash-room-tiles.component.scss');
  assert.match(scss, /background: var\(--rp-c\);/);
  assert.match(ts, /const vacant: RoomCell = \{ id: 'vacant',[^\n]*dot: 'opsc-dot--neutral' \};/, '«Trống» gồm cả phòng bẩn ⇒ chấm trung tính');
  assert.match(scss, /\.opsc-dot--neutral \{ --rp-c: var\(--g-color-outline\); \}/);
});
