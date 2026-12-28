// =============================================================================
// system-date.test.mjs — «Ngày HT» trên thanh trên cùng (dev 2026-12-11; `features/shared/system-date`):
//   (1) chọn nguồn đọc theo quyền (API sẵn có, không nới quyền); (2) tách ngày thuần thành thứ + dd/MM/yyyy;
//   (3) mỗi nguồn khớp endpoint GET gác quyền Index + trường ngày thật của máy chủ; (4) khung trang vẽ, request nền.
//   Chạy: `node --test scripts/tests/system-date.test.mjs`.
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import * as rx from 'rxjs';
import { APP, ROOT, loadTs } from './_ts-loader.mjs';

const DIR = join(APP, 'features', 'shared', 'system-date');
const BE = join(ROOT, '..', 'BE', 'Modules', 'App.Modules.PMS');
const read = (...p) => readFileSync(join(...p), 'utf8');

let u;
let loaded;
before(async () => { loaded = await loadTs(join(DIR, 'system-date.util.ts')); u = loaded.mod; });
after(() => loaded.cleanup());

test('nguồn đọc: theo thứ tự ưu tiên trong các chức năng được xem; không được xem chức năng nào ⇒ không hiện', () => {
  const pick = (...allowed) => u.pickSystemDateSource((m) => allowed.includes(m))?.module ?? null;
  assert.equal(pick('Reservation', 'RoomBlock', 'NightAudit'), 'NightAudit');
  assert.equal(pick('Reservation', 'RoomBlock'), 'RoomBlock');
  assert.equal(pick('Reservation'), 'Reservation');
  assert.equal(pick(), null);
});

test('ngày thuần ⇒ thứ + dd/MM/yyyy (không đổi múi giờ); trống / sai dạng ⇒ null', () => {
  assert.deepEqual(u.systemDayParts('2026-12-01T00:00:00'), { dow: 2, day: '01/12/2026' });
  assert.deepEqual(u.systemDayParts('2026-12-06'), { dow: 0, day: '06/12/2026' });
  for (const bad of [null, undefined, '', 'x', 20261201]) assert.equal(u.systemDayParts(bad), null);
});

test('mỗi nguồn là GET sẵn có gác quyền Index, trả đúng trường ngày', () => {
  const dto = { NightAudit: ['NightAuditCurrentDateDTO', 'BusinessDate'], RoomBlock: ['RoomBlockSystemDateDTO', 'Date'], Reservation: ['ReservationFormContextDTO', 'SystemDate'] };
  for (const { module, path, field } of u.SYSTEM_DATE_SOURCES) {
    const action = path.split('/').pop();
    assert.equal(path, `/api/main/${module}/${action}`);
    assert.match(read(BE, 'Controllers', `${module}Controller.cs`), new RegExp(`\\[AuthorizePermission\\("Index"\\)\\]\\s*\\[HttpGet\\("${action}"\\)\\]`), path);
    const [name, property] = dto[module];
    assert.equal(field, property[0].toLowerCase() + property.slice(1));
    assert.match(read(BE, 'Application', 'DTO', `${name}.cs`), new RegExp(`public [\\w?]+ ${property} \\{ get; set; \\}`), name);
  }
});

test('khung trang: vẽ cạnh đồng hồ, có chú thích; request nền (lỗi không toast, không gia hạn phiên)', () => {
  const html = read(APP, 'features', 'pages.component.html');
  assert.match(html, /@if \(systemDate\.value\(\); as day\) \{[\s\S]{0,300}@let lag = systemLag\(day\.lagDays\);\s*<span class="toolbar-date toolbar-day" \[class\.toolbar-date--warn\]="lag\?\.tone === 'warn'" \[class\.toolbar-date--error\]="lag\?\.tone === 'error'"/);
  assert.match(html, /\[matTooltip\]="\(lag \? 'system-date\.lagTip' : 'system-date\.tip'\) \| translate: \{ n: lag\?\.days \}"/);
  assert.match(html, /@if \(lag\) \{ <span>· \{\{ 'system-date\.lag' \| translate: \{ n: lag\.days \} \}\}<\/span> \}/, 'số ngày trễ hiện bằng chữ, cả màn hẹp');
  assert.match(html, /'system-date\.label' \| translate: \{ day: \('system-date\.dow\.' \+ day\.dow \| translate\) \+ ' ' \+ day\.day \}/);
  assert.match(read(APP, 'features', 'pages.component.ts'), /providers: \[MenuService, HotelSystemDateService, MyShiftStatusService\]/);
  const service = read(DIR, 'hotel-background-value.ts');
  assert.match(service, /set\(BACKGROUND_REQUEST, true\)\.set\(DROP_WHILE_LOCKED, true\)\.set\(NOT_USER_ACTIVITY, true\)/);
  assert.match(service, /return !!key && CheckRolesDirective\.allowed\(key, this\.roleContext\.allowActions\);/);
  for (const lang of ['vi', 'en']) {
    const dict = JSON.parse(read(DIR, 'i18n', `${lang}.json`))['system-date'];
    assert.match(dict.label, /\{\{day\}\}/);
    assert.ok(dict.tip.trim() && Object.keys(dict.dow).length === 7);
  }
});

test('bộ nạp: đọc lại khi đổi ĐƯỜNG DẪN và sau MỖI hộp đóng; đổi lọc trên cùng đường dẫn thì không; huỷ lượt cũ, tab ẩn không gọi', async () => {
  class NavigationEnd { constructor(url) { this.urlAfterRedirects = url; } }
  const events = new rx.Subject();
  const opened = new rx.Subject();
  const changed = new rx.Subject();
  const destroy = [];
  const done = new rx.Subject();
  const requests = [];
  const kept = {};
  const area = { getItem: (k) => kept[k] ?? null, setItem: (k, v) => { kept[k] = v; } };
  const scope = new rx.Subject();
  let allowed = true;
  const context = { changed$: changed, scope$: scope, allowActions: [], accountInfo: { id: 7 }, currentDepartment: 1, currentRoleCodePath: 'QT-1' };
  const document = new EventTarget();
  document.visibilityState = 'visible';
  const http = { get: (url) => new rx.Observable((observer) => { const r = { url, observer, cancelled: false }; requests.push(r); return () => { r.cancelled = true; }; }) };
  const di = new Map([
    ['HttpClient', http], ['AppClientSettings', { settings: { serverAPI: '' } }], ['RoleContextService', context],
    ['RESPONSE_ADAPTER', { mutation: () => ({ ok: true }), payload: (r) => r }], ['DestroyRef', { onDestroy: (f) => destroy.push(f) }], ['Router', { events }], ['MatDialog', { afterOpened: opened }],
  ]);
  const previous = globalThis.document;
  Object.assign(globalThis, { document, __sd: { rx, di, NavigationEnd, done, area, can: () => allowed } });
  const token = (...names) => names.map((n) => `export const ${n} = '${n}';`).join('');
  const { mod, cleanup } = await loadTs(join(DIR, 'hotel-system-date.service.ts'), {
    stubs: {
      '@angular/core': 'export const Injectable = () => (c: any) => c; export const inject = (t: any) => (globalThis as any).__sd.di.get(t); export const signal = (v: any) => { let x = v; const s: any = () => x; s.set = (n: any) => { x = n; }; s.asReadonly = () => s; return s; };' + token('DestroyRef'),
      '@angular/core/rxjs-interop': 'export const takeUntilDestroyed = () => (globalThis as any).__sd.rx.takeUntil((globalThis as any).__sd.done);',
      '@angular/common/http': token('HttpClient') + 'export class HttpContext { set() { return this; } }',
      '@angular/router': token('Router') + 'export const NavigationEnd = (globalThis as any).__sd.NavigationEnd;',
      '@angular/material/dialog': token('MatDialog'),
      rxjs: 'export const { Subscription, distinctUntilChanged, filter, fromEvent, interval, map, merge, mergeMap } = (globalThis as any).__sd.rx;',
      '@core/http/error.interceptor': token('BACKGROUND_REQUEST'),
      '@core/http/jwt.interceptor': token('DROP_WHILE_LOCKED', 'NOT_USER_ACTIVITY'),
      '@core/base/response-adapter': token('RESPONSE_ADAPTER'),
      '@core/services/settings.service': token('AppClientSettings'),
      '@core/services/role-context.service': token('RoleContextService'),
      '@core/storage/ns-storage': 'export const appSessionStorage = (globalThis as any).__sd.area;',
      '@core/services/app.check-role': 'export const CheckRolesDirective = { allowed: () => (globalThis as any).__sd.can() };',
      '@ui/base/object-history': 'export const roleKeyOf = () => "k";',
    },
  });
  try {
    const service = new mod.HotelSystemDateService();
    assert.equal(requests.length, 1, 'nạp lần đầu');
    events.next(new NavigationEnd('/manage/a?page=1'));
    events.next(new NavigationEnd('/manage/a?page=2'));
    assert.equal(requests.length, 2, 'đổi lọc trên cùng đường dẫn không gọi lại');
    events.next(new NavigationEnd('/manage/b'));
    assert.equal(requests.length, 3);
    assert.equal(requests[1].cancelled, true, 'lượt cũ bị bỏ');
    const parent = new rx.Subject();
    const child = new rx.Subject();
    opened.next({ afterClosed: () => parent });
    opened.next({ afterClosed: () => child });
    child.next();
    assert.equal(requests.length, 4, 'hộp con đóng, hộp cha còn mở ⇒ vẫn đọc lại');
    requests[3].observer.next({ businessDate: '2026-12-13' });
    assert.equal(service.value().day, '13/12/2026');
    document.visibilityState = 'hidden';
    changed.next({});
    assert.equal(requests.length, 4, 'tab ẩn không gọi');

    // F5 = dựng lại dịch vụ: có ngày NGAY khi API chưa về, rồi mới cập nhật; khách sạn khác / lượt lỗi thì không vẽ bản cũ.
    document.visibilityState = 'visible';
    const again = new mod.HotelSystemDateService();
    assert.equal(requests.length, 5, 'vẫn đọc lại');
    assert.equal(again.value()?.day, '13/12/2026', 'vẽ ngay ngày đọc lần trước');
    requests[4].observer.next({ businessDate: '2026-12-14' });
    assert.equal(again.value().day, '14/12/2026');
    allowed = false;
    const booting = new mod.HotelSystemDateService();
    assert.deepEqual([booting.value(), requests.length], [null, 5], 'chưa có quyền ⇒ không vẽ, không gọi');
    scope.next();
    assert.equal(booting.value(), null, 'nạp quyền xong mà không được xem ⇒ vẫn không vẽ');
    allowed = true;
    scope.next();
    assert.deepEqual([booting.value()?.day, requests.length], ['14/12/2026', 5], 'quyền vừa nạp xong ⇒ vẽ ngay bản đã lưu, không thêm lượt gọi');
    context.currentDepartment = 2;
    assert.equal(new mod.HotelSystemDateService().value(), null, 'khách sạn khác: không thấy ngày của khách sạn này');
    context.currentDepartment = 1;
    const failing = new mod.HotelSystemDateService();
    requests.at(-1).observer.error(new Error('x'));
    assert.equal(failing.value(), null);
    assert.equal(new mod.HotelSystemDateService().value(), null, 'lượt lỗi ⇒ bỏ bản đã lưu');
    destroy.forEach((f) => f());
  } finally { done.next(); cleanup(); globalThis.document = previous; delete globalThis.__sd; }
});
