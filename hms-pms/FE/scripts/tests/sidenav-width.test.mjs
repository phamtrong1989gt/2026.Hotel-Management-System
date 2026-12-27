// Thanh bên tự thu dưới 1.400px (A-238 / K4-7): hàm thuần + ba chỗ nối của `PagesComponent` chạy mã thật.
import test from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import ts from 'typescript';
import { APP, loadTs } from './_ts-loader.mjs';
import { member } from './_box-harness.mjs';

const { mod: util, cleanup } = await loadTs(join(APP, 'features', 'shared', 'sidenav-width.util.ts'));
test.after(cleanup);
const source = readFileSync(join(APP, 'features', 'pages.component.ts'), 'utf8');

test('điện thoại luôn đóng; 769–1399 tự thu; từ 1400 mở; người dùng đã chọn thì theo họ', () => {
  assert.equal(util.sidenavOpenedFor(768, null), false);
  assert.equal(util.sidenavOpenedFor(768, true), false);
  assert.equal(util.sidenavOpenedFor(769, null), false);
  assert.equal(util.sidenavOpenedFor(1366, null), false);
  assert.equal(util.sidenavOpenedFor(1399, null), false);
  assert.equal(util.sidenavOpenedFor(1400, null), true);
  assert.equal(util.sidenavOpenedFor(1366, true), true);
  assert.equal(util.sidenavOpenedFor(1920, false), false);
});

/** Hai phương thức thật của PagesComponent, chạy với `window` / `sidenav` giả. */
function page(width) {
  const code = ts.transpileModule(`class P { ${member(source, 'public toggleSidenav()')} ${member(source, 'public onWindowResize()')} }`, { compilerOptions: { target: ts.ScriptTarget.ES2022 } }).outputText;
  const window = { innerWidth: width };
  const P = new Function('window', 'SIDENAV_PHONE_MAX_WIDTH', 'sidenavOpenedFor', `${code}; return P;`)(window, util.SIDENAV_PHONE_MAX_WIDTH, util.sidenavOpenedFor);
  const p = new P();
  p.userSidenav = null;
  p.defaultMenu = 'vertical';
  p.settings = { sidenavIsOpened: util.sidenavOpenedFor(width, null), sidenavIsPinned: true, menu: 'vertical' };
  p.sidenav = { opened: p.settings.sidenavIsOpened, toggle(v) { this.opened = v ?? !this.opened; } };
  return { p, window };
}

test('máy 1366: bấm mở rồi đổi cỡ cửa sổ vẫn mở', () => {
  const { p, window } = page(1366);
  p.toggleSidenav();
  assert.equal(p.sidenav.opened, true);
  assert.equal(p.settings.sidenavIsOpened, true);
  window.innerWidth = 1280;
  p.onWindowResize();
  assert.equal(p.settings.sidenavIsOpened, true);
});

test('chưa bấm: thu cửa sổ dưới 1400 thì thu, nới ra thì mở', () => {
  const { p, window } = page(1600);
  window.innerWidth = 1366;
  p.onWindowResize();
  assert.equal(p.settings.sidenavIsOpened, false);
  window.innerWidth = 1600;
  p.onWindowResize();
  assert.equal(p.settings.sidenavIsOpened, true);
});

test('điện thoại: đóng + không ghim như cũ, bấm mở không thành «ý người dùng» của màn rộng', () => {
  const { p, window } = page(600);
  p.toggleSidenav();
  assert.equal(p.sidenav.opened, true);
  assert.equal(p.userSidenav, null);
  p.onWindowResize();
  assert.equal(p.settings.sidenavIsOpened, false);
  assert.equal(p.settings.sidenavIsPinned, false);
  window.innerWidth = 1366;
  p.onWindowResize();
  assert.equal(p.settings.sidenavIsOpened, false);
});

test('lúc mở trang cũng theo bề rộng', () => {
  assert.match(source, /this\.settings\.sidenavIsOpened = sidenavOpenedFor\(window\.innerWidth, this\.userSidenav\);\s*this\.defaultMenu/);
});
