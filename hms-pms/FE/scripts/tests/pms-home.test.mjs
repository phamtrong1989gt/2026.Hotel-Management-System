// =============================================================================
// pms-home.test.mjs — Bàn làm việc PMS theo hình thức SSO + đổi vai trò bản mới (dev 2026-12-17):
//   (1) nút đổi vai trò chỉ hiện khi còn cặp (đơn vị, vai trò) khác; (2) route trang đầu trỏ đúng component;
//   (3) không còn «Dùng gần đây» / «Phần mềm của tôi»; (4) thanh trên 4 cụm, nút «Phần mềm» không cắt tên;
//   (5) các bản TẠM đè lên lõi còn khớp với lõi — lõi đổi tên thành viên / thêm lớp thì bài này đỏ để gỡ bản tạm.
//   Chạy: `node --test scripts/tests/pms-home.test.mjs`.
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from './_component-source.mjs';
import { join } from 'node:path';
import { APP, loadTs } from './_ts-loader.mjs';

const read = (...p) => readFileSync(join(APP, 'features', ...p), 'utf8');
const core = (...p) => readFileSync(join(APP, '..', '..', '..', '..', '..', '0.Core', 'src', 'Core', 'FE', ...p), 'utf8');

let util;
let loaded;
before(async () => { loaded = await loadTs(join(APP, 'features', 'shared', 'home', 'pms-home.util.ts')); util = loaded.mod; });
after(() => loaded.cleanup());

const departments = [
  { id: 1, name: 'Khách sạn A', roles: [{ code: 'LT', name: 'Lễ tân' }] },
  { id: 2, name: 'Khách sạn B', roles: [{ code: 'LT', name: 'Lễ tân', delegatedUntil: '2026-12-31T00:00:00' }] },
];

test('nút đổi vai trò: cùng mã vai trò ở đơn vị khác vẫn tính là nơi khác; chỉ một nơi thì ẩn', () => {
  assert.equal(util.hasOtherRole(departments, 1, 'LT'), true);
  assert.equal(util.hasOtherRole([departments[0]], 1, 'LT'), false);
  assert.equal(util.hasOtherRole(undefined, 1, 'LT'), false);
});

test('hạn uỷ quyền lấy theo vai trò đang dùng; thiếu dữ liệu ⇒ rỗng', () => {
  assert.equal(util.delegatedUntilOf(departments, 2, 'LT'), '2026-12-31T00:00:00');
  assert.equal(util.delegatedUntilOf(departments, 1, 'LT'), null);
  assert.equal(util.delegatedUntilOf(null, 1, 'LT'), null);
});

test('trang đầu là Bàn làm việc PMS, không còn «Dùng gần đây» / «Phần mềm của tôi»; nút đổi vai trò mở «Nơi làm việc»', () => {
  assert.match(read('pages.routes.ts'), /import\('\.\/shared\/home\/pms-home\.component'\)\.then\(c => c\.PmsHomeComponent\)/);
  const html = read('shared', 'home', 'pms-home.component.html');
  assert.doesNotMatch(html, /app-sso-linked-apps|ah-recent|account-home\.recent/);
  assert.match(html, /@if \(canSwitch\)[\s\S]{0,260}\(click\)="openWorkplace\(\)"/);
  assert.match(read('shared', 'home', 'pms-home.component.ts'), /dialog\.open\(WorkplaceDialogComponent/);
});

test('thanh trên 4 cụm như SSO; nút «Phần mềm» nằm ở cụm nơi làm việc', () => {
  const html = read('pages.component.html');
  assert.equal(html.match(/class="tb__group[ "]/g).length, 4);
  assert.match(html, /<div class="tb__group">\s*<app-applications [^>]*><\/app-applications>\s*<app-pms-software-menu \/>/);
  assert.match(readFileSync(join(APP, '..', 'styles.scss'), 'utf8'), /@import "platform\/theme\/styles\/topbar";/);
});

test('nút «Phần mềm» chỉ biểu tượng như lõi: cùng thẻ mở menu, tên chức năng ở chú thích', () => {
  const button = (source) => source.match(/<g-button[\s\S]*?\/>/)?.[0].replace(/\s+/g, ' ');
  const own = read('shared', 'workplace', 'software-menu.component.ts');
  assert.ok(button(own), 'nút là g-button');
  assert.equal(button(own), button(core('modules', 'sso-client', 'linked-apps', 'linked-apps-menu.component.ts')));
  assert.match(own, /imports: \[[^\]]*MatTooltipModule[^\]]*GButtonComponent/);
  assert.doesNotMatch(own + read('shared', 'workplace', 'software-menu.component.scss'), /sla-menu/);
});

test('menu đổi màu có công tắc «Phẳng | Nổi» của lõi, và có nạp kiểu «Nổi»', () => {
  const menu = read('pages.component.html').match(/<mat-menu #themeMenu[\s\S]*?<\/mat-menu>/)?.[0] ?? '';
  assert.match(menu, /<\/div>\s*<app-look-toggle \/>/, 'đặt dưới các ô màu');
  assert.match(read('pages.component.ts'), /imports: \[[\s\S]*?\bLookToggleComponent,[\s\S]*?\],\n  providers/);
  assert.match(readFileSync(join(APP, '..', 'styles.scss'), 'utf8'), /^@import "platform\/theme\/styles\/look-raised";/m);
  for (const lang of ['vi', 'en']) {
    const { look } = JSON.parse(core('platform', 'i18n', `${lang}.json`));
    for (const key of ['title', 'flat', 'raised']) assert.ok(look?.[key], `look.${key} (${lang})`);
  }
});

test('bản TẠM: nút ⇄ mở «Nơi làm việc»; mục phần mềm cao theo nội dung', () => {
  assert.match(readFileSync(join(APP, 'app.config.ts'), 'utf8'), /^\s*provideUnitRoleWorkplace\(\),/m);
  assert.match(read('pages.component.ts'), /useWorkplaceBoardForRoleSwitch\(\);/);
  const patch = read('shared', 'workplace', 'workplace-switch.util.ts');
  assert.match(patch, /'switchMenu', \{ configurable: true, get: \(\) => null \}/);
  const switcher = core('platform', 'layout', 'role-switcher', 'role-switcher.component.ts');
  for (const member of [/get switchMenu\(\)/, /onSwitchClick\(\): void/, /openWorkplace\(entry = false\): void/]) assert.match(switcher, member);
  assert.match(read('shared', 'workplace', 'software-menu.component.ts'), /mat-menu-item[^>]*class="g-menu-item--auto/);
  assert.doesNotMatch(core('modules', 'sso-client', 'linked-apps', 'linked-apps-menu.component.ts'), /g-menu-item--auto/,
    'lõi đã sửa mục bị cắt chữ → xoá software-menu.component.ts, dùng lại <app-sso-linked-apps-menu />');
});
