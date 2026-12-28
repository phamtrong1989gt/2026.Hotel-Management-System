// =============================================================================
// topbar-status.test.mjs — ô tình trạng ở thanh trên (K4-3, A-237 mục 5): ngày hệ thống trễ (số ngày máy chủ tính) và ca của tôi.
//   Chạy: `node --test scripts/tests/topbar-status.test.mjs`.
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import * as rx from 'rxjs';
import { APP, ROOT, loadTs } from './_ts-loader.mjs';

const SHARED = join(APP, 'features', 'shared');
const read = (...p) => readFileSync(join(...p), 'utf8');

let date;
let shift;
const loaded = [];
before(async () => {
  const a = await loadTs(join(SHARED, 'system-date', 'system-date.util.ts'));
  const b = await loadTs(join(SHARED, 'my-shift', 'my-shift.util.ts'));
  loaded.push(a, b);
  date = a.mod;
  shift = b.mod;
});
after(() => loaded.forEach((x) => x.cleanup()));

test('ngày hệ thống: lagDays lấy nguyên của máy chủ; thiếu trường ⇒ không tô', () => {
  assert.deepEqual(date.systemDayStatus({ businessDate: '2026-12-24', lagDays: 3 }, 'businessDate'), { dow: 4, day: '24/12/2026', lagDays: 3 });
  assert.equal(date.systemDayStatus({ date: '2026-12-24' }, 'date').lagDays, null);
  assert.equal(date.systemDayStatus({ systemDate: '2026-12-24', lagDays: '2' }, 'systemDate').lagDays, null);
  assert.equal(date.systemDayStatus({ lagDays: 2 }, 'date'), null);
  assert.equal(date.systemDayStatus(null, 'date'), null);
});

test('trễ 1 ngày cam, từ 2 ngày đỏ, không trễ / đi trước / không biết thì như cũ', () => {
  assert.deepEqual(date.systemLag(1), { tone: 'warn', days: 1 });
  assert.deepEqual(date.systemLag(2), { tone: 'error', days: 2 });
  assert.deepEqual(date.systemLag(9), { tone: 'error', days: 9 });
  for (const v of [0, -1, null, undefined, NaN]) assert.equal(date.systemLag(v), null, String(v));
});

test('ca của tôi: chưa mở / đang mở; khác ngày thêm dd/MM theo giờ máy chủ (openedAt + openMinutes); quá giờ', () => {
  assert.deepEqual(shift.myShiftOf({ hasShift: false }), { open: false, time: '', date: null, overdue: false });
  assert.deepEqual(shift.myShiftOf({ hasShift: true, openedAt: '2026-12-27T08:05:00', openMinutes: 60, isOverdue: false }), { open: true, time: '08:05', date: null, overdue: false });
  assert.deepEqual(shift.myShiftOf({ hasShift: true, openedAt: '2026-12-26T22:00:00', openMinutes: 180, isOverdue: true }), { open: true, time: '22:00', date: '26/12', overdue: true });
  assert.equal(shift.myShiftOf({ hasShift: true, openedAt: '2026-12-31T23:59:00', openMinutes: 1 }).date, '31/12', 'qua năm vẫn là khác ngày');
  assert.equal(shift.myShiftOf({ hasShift: true, openedAt: '2026-12-27T23:00:00', openMinutes: 59 }).date, null);
  for (const bad of [null, undefined, {}, { hasShift: true }]) assert.equal(shift.myShiftOf(bad), null);
});

test('máy chủ: GetCurrent gác Index và có đủ trường giao diện đọc', () => {
  const BE = join(ROOT, '..', 'BE', 'Modules', 'App.Modules.PMS');
  assert.match(read(BE, 'Controllers', 'ShiftController.cs'), /\[AuthorizePermission\("Index"\)\]\s*\[HttpGet\("GetCurrent"\)\]/);
  const dto = read(BE, 'Application', 'DTO', 'ShiftCurrentDTO.cs');
  for (const name of ['HasShift', 'OpenedAt', 'OpenMinutes', 'IsOverdue']) assert.match(dto, new RegExp(`public [\\w?]+ ${name} \\{`), name);
});

test('thanh trên: ô ca nối dây (cam khi chưa mở / quá giờ, bấm mở Ca làm việc, hẹp còn biểu tượng + chú giải)', () => {
  const html = read(APP, 'features', 'pages.component.html');
  assert.match(html, /@if \(myShift\.value\(\); as shift\) \{/);
  assert.match(html, /<a class="toolbar-date toolbar-shift" \[class\.toolbar-date--warn\]="!shift\.open \|\| shift\.overdue" \[routerLink\]="shiftLink" \[matTooltip\]="shiftTip" \[attr\.aria-label\]="shiftTip">/);
  assert.match(html, /<span class="tb-mid">\{\{ shiftText \}\}<\/span>/);
  const ts = read(APP, 'features', 'pages.component.ts');
  assert.match(ts, /get shiftLink\(\): string \{ return `\/manage\/\$\{this\.roleContext\.currentRoleCodePath\}\/shift`; \}/);
  assert.match(ts, /\n {4}RouterLink,\n|\r\n {4}RouterLink,\r\n/);
  const scss = read(APP, 'features', 'pages.component.scss');
  assert.match(scss, /@media \(max-width: 1399\.98px\) \{ \.tb-mid \{ display: none; \} \}/);
  assert.match(scss, /@media \(max-width: 1699\.98px\) \{\s*\.tb-wide \{ display: none; \}\s*\.tb-narrow \{ display: inline; \}/);
  assert.match(scss, /\.toolbar-date--warn \{ background: [^}]*--g-color-warn/);
  assert.match(scss, /\.toolbar-date--error \{ background: var\(--g-color-error\); \}/);
  for (const lang of ['vi', 'en']) {
    const dict = JSON.parse(read(SHARED, 'my-shift', 'i18n', `${lang}.json`))['my-shift'];
    assert.match(dict.open, /\{\{time\}\}/);
    assert.ok(dict.none && dict.overdue && dict.goTip);
    const sd = JSON.parse(read(SHARED, 'system-date', 'i18n', `${lang}.json`))['system-date'];
    assert.match(sd.lag, /\{\{n\}\}/);
    assert.match(sd.lagTip, /\{\{n\}\}/);
  }
});

test('ca của tôi: vai trò không có quyền Index của Shift thì KHÔNG gọi và không vẽ; lỗi thì ẩn; nạp lại giữ giá trị cũ', async () => {
  class NavigationEnd { constructor(url) { this.urlAfterRedirects = url; } }
  const events = new rx.Subject();
  const changed = new rx.Subject();
  const done = new rx.Subject();
  const requests = [];
  const allow = { shift: false, open: true };
  const document = new EventTarget();
  document.visibilityState = 'visible';
  const kept = {};
  const area = { getItem: (k) => kept[k] ?? null, setItem: (k, v) => { kept[k] = v; } };
  const role = { changed$: changed, scope$: new rx.Subject(), allowActions: [], currentDepartment: 7, currentRoleCodePath: 'QT-7', accountInfo: { id: 3, departments: [{ id: 7, name: 'KS Một' }] }, list: () => [] };
  const http = { get: (url) => new rx.Observable((observer) => { requests.push({ url, observer }); }) };
  const di = new Map([
    ['HttpClient', http], ['AppClientSettings', { settings: { serverAPI: '' } }], ['RoleContextService', role],
    ['RESPONSE_ADAPTER', { mutation: () => ({ ok: true }), payload: (r) => r }], ['DestroyRef', { onDestroy: () => {} }], ['Router', { events }], ['MatDialog', { afterOpened: new rx.Subject() }],
  ]);
  const previous = globalThis.document;
  Object.assign(globalThis, { document, __ms: { rx, di, NavigationEnd, done, allow, area } });
  const token = (...names) => names.map((n) => `export const ${n} = '${n}';`).join('');
  const { mod, cleanup } = await loadTs(join(SHARED, 'my-shift', 'my-shift-status.service.ts'), {
    stubs: {
      '@angular/core': 'export const Injectable = () => (c: any) => c; export const inject = (t: any) => (globalThis as any).__ms.di.get(t); export const signal = (v: any) => { let x = v; const s: any = () => x; s.set = (n: any) => { x = n; }; s.asReadonly = () => s; return s; };' + token('DestroyRef'),
      '@angular/core/rxjs-interop': 'export const takeUntilDestroyed = () => (globalThis as any).__ms.rx.takeUntil((globalThis as any).__ms.done);',
      '@angular/common/http': token('HttpClient') + 'export class HttpContext { set() { return this; } }',
      '@angular/router': token('Router') + 'export const NavigationEnd = (globalThis as any).__ms.NavigationEnd;',
      '@angular/material/dialog': token('MatDialog'),
      rxjs: 'export const { Subscription, distinctUntilChanged, filter, fromEvent, interval, map, merge, mergeMap } = (globalThis as any).__ms.rx;',
      '@core/http/error.interceptor': token('BACKGROUND_REQUEST'),
      '@core/http/jwt.interceptor': token('DROP_WHILE_LOCKED', 'NOT_USER_ACTIVITY'),
      '@core/base/response-adapter': token('RESPONSE_ADAPTER'),
      '@core/services/settings.service': token('AppClientSettings'),
      '@core/services/role-context.service': token('RoleContextService'),
      '@core/storage/ns-storage': 'export const appSessionStorage = (globalThis as any).__ms.area;',
      '@core/services/app.check-role': 'export const CheckRolesDirective = { allowed: (k: string) => k.endsWith(".Open") ? (globalThis as any).__ms.allow.open : (globalThis as any).__ms.allow.shift };',
      '@ui/base/object-history': 'export const roleKeyOf = (_: any, m: string, a: string) => m + "." + a;',
    },
  });
  try {
    const service = new mod.MyShiftStatusService();
    assert.equal(requests.length, 0, 'thiếu quyền ⇒ không gọi');
    assert.equal(service.value(), null);
    allow.shift = true;
    changed.next({});
    assert.equal(requests[0].url, '/api/main/Shift/GetCurrent');
    requests[0].observer.next({ hasShift: false });
    assert.equal(service.value().open, false);
    changed.next({});
    assert.equal(service.value().open, false, 'đang nạp lại: giữ giá trị cũ');
    requests[1].observer.error(new Error('500'));
    assert.equal(service.value(), null, 'lỗi ⇒ ẩn');

    allow.open = false;
    changed.next({});
    requests[2].observer.next({ hasShift: false });
    assert.equal(service.value(), null, 'chưa mở ca mà không có quyền Mở ca ⇒ không vẽ');
    changed.next({});
    requests[3].observer.next({ hasShift: true, openedAt: '2026-12-27T08:00:00', openMinutes: 1 });
    assert.equal(service.value().open, true, 'đang có ca mở thì vẫn vẽ');
    assert.equal(new mod.MyShiftStatusService().value()?.open, true, 'F5: vẽ ngay ca đọc lần trước khi API chưa về (dev 2026-12-28)');
    requests.pop();

    role.currentDepartment = 99;
    changed.next({});
    assert.equal(requests.length, 4, 'không có khách sạn đang làm việc ⇒ không gọi');
    assert.equal(service.value(), null, 'và không vẽ');
  } finally { done.next(); cleanup(); globalThis.document = previous; delete globalThis.__ms; }
});

test('thanh trên bản hẹp vẫn ghi đây là ngày hệ thống (tiền tố ngắn); nền cam đủ tương phản với chữ trắng', () => {
  const html = read(APP, 'features', 'pages.component.html');
  assert.match(html, /<span class="tb-narrow">\{\{ 'system-date\.short' \| translate: \{ day: /);
  for (const [lang, prefix] of [['vi', 'HT '], ['en', 'Sys ']]) {
    assert.equal(JSON.parse(read(SHARED, 'system-date', 'i18n', `${lang}.json`))['system-date'].short, `${prefix}{{day}}`);
  }
  const share = Number(read(APP, 'features', 'pages.component.scss').match(/--g-color-warn\) (\d+)%, var\(--g-color-neutral-900\)/)[1]) / 100;
  const linear = (c) => { const v = c / 255; return v <= 0.03928 ? v / 12.92 : ((v + 0.055) / 1.055) ** 2.4; };
  // Token lõi: --g-color-warn #ed6c02 · --g-color-neutral-900 #212121.
  const [r, g, b] = [237, 108, 2].map((v) => linear(share * v + (1 - share) * 33));
  const contrast = 1.05 / (0.2126 * r + 0.7152 * g + 0.0722 * b + 0.05);
  assert.ok(contrast >= 4.5, `tương phản ${contrast.toFixed(2)}`);
});
