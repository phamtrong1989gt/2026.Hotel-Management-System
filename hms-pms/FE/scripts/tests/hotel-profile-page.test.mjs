// =============================================================================
// hotel-profile-page.test.mjs — trang «Khách sạn» dạng HỒ SƠ (dev chốt 2026-12-27; ui-design.md §11): thay lưới danh sách.
//   Chạy THẬT lớp `HotelComponent` với lớp nền rút gọn (nạp / quyền / mở hộp giả): khách sạn được chọn sau mỗi lần nạp, gom đủ mọi trang dữ liệu, vẽ ngay từ dòng danh sách rồi mới lấy logo,
//   thêm xong thì chuyển sang khách sạn mới, nút thiết lập theo quyền và khoá khi khác khách sạn của vai trò. Thêm `pickHotel` và bảy nhóm ô của hộp.
//   Đột biến: đặt HOTEL_EDIT_DIR trỏ tới BẢN SAO thư mục `features/main/hotel`. Giới hạn: không dựng Angular, không vẽ màn (việc của ui-snap trên bản mẫu).
// =============================================================================
import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { createRequire } from 'node:module';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import { APP, ROOT, loadTs } from './_ts-loader.mjs';

const DIR = process.env.HOTEL_EDIT_DIR || join(APP, 'features', 'main', 'hotel');
const raw = (...p) => readFileSync(join(DIR, ...p), 'utf8').replace(/\r\n/g, '\n');
const markup = (...p) => raw(...p).replace(/<!--[\s\S]*?-->/g, '');
const rxPath = JSON.stringify(join(ROOT, 'package.json'));
const { Subject, of, throwError } = createRequire(join(ROOT, 'package.json'))('rxjs');

/** Lớp nền rút gọn: đúng thứ tự gọi của `BaseMainModuleComponent` (nạp → ghi `listData` → `afterLoadData`). */
const BASE = `
export class BaseMainModuleComponent {
  listData = []; loadError = false; isProcess = { listDataTable: true }; roleKey = {};
  constructor(injector) {
    Object.assign(this, injector.world);
    this.injector = injector; this.params = { pageIndex: 1, pageSize: this.defaultPageSize }; this.opened = []; this.loads = 0;
    this.responseAdapter = { paged: (r) => ({ rows: r.data ?? [], total: r.total ?? 0, page: 1 }), payload: (r) => r?.data ?? null, mutation: (r) => ({ ok: r?.status === true }) };
  }
  ngOnInit() { this.initGetRoleKey(); }
  initGetRoleKey() { this.roleKey = { ...this.declaredKeys }; }
  hasRole(key) { return key === undefined || this.allowed.includes(key); }
  searchPage() {
    this.loads++; this.isProcess.listDataTable = true; this.loadError = false;
    this.searchPageApi().subscribe({ next: (r) => { this.listData = this.responseAdapter.paged(r).rows; this.isProcess.listDataTable = false; this.afterLoadData(); }, error: () => { this.isProcess.listDataTable = false; this.loadError = true; } });
  }
  openEditDialog(component, data, panel, afterClose, extra, options) { this.opened.push({ data, panel, afterClose, extra, options }); }
  exportExcel() {} openHistory() {}
}
export const addBtn = (click, role) => ({ label: 'Thêm mới', click, role, out: true, primary: true });
export const exportBtn = (click, role) => ({ label: 'Xuất Excel', click, role });`;

let HotelComponent; let pickHotel; let groups; let links;
const cleanups = [];
before(async () => {
  const forms = 'export const Validators = { required: () => null };';
  const load = async (file, stubs) => { const r = await loadTs(join(DIR, ...file.split('/')), { stubs }); cleanups.push(r.cleanup); return r.mod; };
  ({ HotelComponent } = await load('hotel.component.ts', {
    '@angular/core': 'export const Component = () => (value) => value; export const ChangeDetectionStrategy = {}; export class DestroyRef {} export class Injector {}',
    rxjs: `import { createRequire } from 'node:module'; const rx = createRequire(${rxPath})('rxjs'); export const { EMPTY, expand, last, tap, Observable, Subscription } = rx;`,
    '@ui/shared.module': 'export const SharedModule = {};',
    '@ui/states': 'export const GEmptyStateComponent = {}; export const GErrorStateComponent = {};',
    '@ui/base/base-main-module.component': BASE,
    '@ui/base/object-history': "export const historyRoleKey = () => 'history'; export const roleKeyOf = (ctx, module) => ctx.indexKeys[module];",
    './hotel.service': 'export class HotelService {}',
    './edit/hotel-edit.component': 'export class HotelEditComponent {}',
    './parts/hotel-board.component': 'export class HotelBoardComponent {}',
  }));
  ({ pickHotel } = await load('hotel-pick.util.ts', {}));
  groups = await load('parts/hotel-groups.ts', { '@angular/forms': forms });
  links = (await load('parts/hotel-setup-links.ts', {})).HOTEL_SETUP_LINKS;
});
after(() => cleanups.forEach((c) => c()));

const hotel = (id, more = {}) => ({ id, code: `KS0${id}`, name: `Khách sạn ${id}`, status: true, departmentMappingId: id * 10, ...more });
const page = (rows, total = rows.length) => ({ status: true, data: rows, total });

/** Dựng trang với dữ liệu giả. `list` = các khách sạn máy chủ trả (cắt trang theo `pageSize`); `detail` = hàm GetById. */
function open({ list = [hotel(1)], detail, allowed = ['Index', 'Detail', 'Edit', 'Create', 'Export', 'zone', 'service'], department = 10, pageSize } = {}) {
  const world = { rows: list, calls: [], details: [] };
  const destroys = [];
  const component = new HotelComponent({
    get: () => ({ onDestroy: (fn) => destroys.push(fn) }),
    world: {
      declaredKeys: { Index: 'Index', Detail: 'Detail', Edit: 'Edit', Create: 'Create', Export: 'Export' }, allowed, categoryData: { roleControllers: [{ id: 'Hotel' }] },
      roleContext: { currentDepartment: department, currentRoleCodePath: 'VAI_TRO', indexKeys: { Zone: 'zone', Service: 'service', Room: 'room' } },
      translate: { instant: (k) => k }, router: { went: [], navigate(path) { this.went.push(path); } },
      service: {
        searchPaged: (p) => { const size = pageSize ?? p.pageSize; world.calls.push(p); return of(page(world.rows.slice((p.pageIndex - 1) * size, p.pageIndex * size), world.rows.length)); },
        getById: (id) => { world.details.push(id); return detail ? detail(id) : of({ status: true, data: { ...world.rows.find((h) => h.id === id), logoImage: `logo-${id}` } }); },
      },
    },
  });
  return { component, world, destroy: () => destroys.forEach((fn) => fn()), start: () => { component.ngOnInit(); return component; } };
}

test('pickHotel: vừa tạo → đang xem → của vai trò → đang sử dụng → dòng đầu; mã không còn thì xuống bậc sau', () => {
  const list = [hotel(1, { status: false }), hotel(2), hotel(3)];
  assert.equal(pickHotel(list, [3, 2], 10).id, 3);
  assert.equal(pickHotel(list, [null, 2], 10).id, 2);
  assert.equal(pickHotel(list, [99, undefined], 30).id, 3, 'mã không còn ⇒ khách sạn của vai trò');
  assert.equal(pickHotel(list, [], 10).id, 1, 'khách sạn của vai trò được chọn dù đã ngừng sử dụng');
  assert.equal(pickHotel(list, [], 999).id, 2, 'không khớp vai trò ⇒ khách sạn đang sử dụng đầu tiên');
  assert.equal(pickHotel([hotel(1, { status: false, departmentMappingId: null })], [], null).id, 1);
  assert.equal(pickHotel([], [1], 10), null);
});

test('mở trang: tự nạp, chọn khách sạn của vai trò, lấy logo từ bản chi tiết', () => {
  const { world, start } = open({ list: [hotel(1), hotel(2)], department: 20 });
  const c = start();
  assert.equal(world.calls.length, 1);
  assert.deepEqual([world.calls[0].pageIndex, world.calls[0].pageSize], [1, 100]);
  assert.equal(c.hotel.id, 2);
  assert.equal(c.hotel.logoImage, 'logo-2');
  assert.equal(c.logoPending, false);
  assert.equal(c.otherRole, false);
});

test('nhiều hơn một trang dữ liệu: gọi tiếp tới khi đủ tổng, cột chọn không thiếu khách sạn nào', () => {
  const list = Array.from({ length: 5 }, (_, i) => hotel(i + 1));
  const { world, start } = open({ list, pageSize: 2 });
  const c = start();
  assert.deepEqual(world.calls.map((p) => p.pageIndex), [1, 2, 3]);
  assert.deepEqual(c.listData.map((h) => h.id), [1, 2, 3, 4, 5]);
  c.searchPage();
  assert.equal(c.listData.length, 5, 'nạp lại không cộng dồn');
});

test('tổng báo thừa (có người vừa đổi dữ liệu) ⇒ dừng ở trang rỗng, không gọi mãi', () => {
  const { component, world } = open();
  component.service.searchPaged = (p) => { world.calls.push(p); return of(page(p.pageIndex === 1 ? [hotel(1)] : [], 7)); };
  component.ngOnInit();
  assert.equal(world.calls.length, 2);
  assert.equal(component.listData.length, 1);
});

test('máy chủ báo lỗi trong phong bì (HTTP 200) ⇒ báo lỗi nạp có «Thử lại», KHÔNG báo nhầm «Chưa có khách sạn»; thử lại được thì hiện hồ sơ', () => {
  const { component } = open();
  const good = component.service.searchPaged;
  component.service.searchPaged = () => of({ status: false, message: 'Hệ thống đang bận', data: null });
  component.ngOnInit();
  assert.deepEqual([component.loadError, component.loaded, component.hotel], [true, false, null]);
  const html = markup('hotel.component.html');
  assert.ok(html.indexOf('@if (loadError)') >= 0 && html.indexOf('@if (loadError)') < html.indexOf('g-empty-state'), 'trạng thái lỗi xét trước trạng thái trống');
  component.service.searchPaged = good;
  component.searchPage();
  assert.deepEqual([component.loadError, component.loaded, component.hotel.id], [false, true, 1]);
});

test('trang dữ liệu thứ hai bị lỗi ⇒ báo lỗi nạp, không hiện cột chọn thiếu khách sạn', () => {
  const { component } = open({ list: [hotel(1), hotel(2), hotel(3)], pageSize: 2 });
  const good = component.service.searchPaged;
  component.service.searchPaged = (p) => (p.pageIndex === 2 ? of({ status: false, message: 'x', data: null }) : good(p));
  component.ngOnInit();
  assert.deepEqual([component.loadError, component.loaded, component.listData.length], [true, false, 0]);
});

test('bản chi tiết đang về: đã thấy đủ thông tin, ô logo để trống; về rồi mới có logo; chọn lại thì hiện ngay logo đã nhớ', () => {
  const waiting = new Subject();
  let first = true;
  const { start } = open({ list: [hotel(1), hotel(2)], detail: (id) => (id === 1 && first ? ((first = false), waiting) : of({ status: true, data: { ...hotel(id), logoImage: `logo-${id}` } })) });
  const c = start();
  assert.equal(c.hotel.name, 'Khách sạn 1');
  assert.equal(c.logoPending, true);
  waiting.next({ status: true, data: { ...hotel(1), logoImage: 'logo-1' } });
  assert.deepEqual([c.logoPending, c.hotel.logoImage], [false, 'logo-1']);
  c.pick(2);
  c.service.getById = () => new Subject();
  c.pick(1);
  assert.deepEqual([c.hotel.id, c.logoPending, c.hotel.logoImage], [1, false, 'logo-1']);
});

test('chuyển nhanh sang khách sạn khác: bản chi tiết về muộn của khách sạn trước không đè lên', () => {
  const late = new Subject();
  const { start } = open({ list: [hotel(1), hotel(2)], detail: (id) => (id === 1 ? late : of({ status: true, data: { ...hotel(2), logoImage: null } })) });
  const c = start();
  c.pick(2);
  late.next({ status: true, data: { ...hotel(1), logoImage: 'logo-1' } });
  assert.equal(c.hotel.id, 2);
});

test('nạp chi tiết lỗi hoặc không có quyền xem chi tiết: vẫn hiện hồ sơ, không kẹt trạng thái chờ', () => {
  const failed = open({ detail: () => throwError(() => new Error('500')) }).start();
  assert.deepEqual([failed.hotel.id, failed.logoPending], [1, false]);
  const refused = open({ detail: () => of({ status: false, message: 'không còn' }) }).start();
  assert.deepEqual([refused.hotel.id, refused.logoPending], [1, false]);
  const denied = open({ allowed: ['Index'] });
  const c = denied.start();
  assert.deepEqual([c.hotel.id, c.logoPending, denied.world.details.length], [1, false, 0]);
});

test('✎ ở thẻ nào thì hộp mở đúng nhóm; đóng hộp (kể cả bằng ×) ⇒ nạp lại và giữ khách sạn đang xem', () => {
  const { start } = open({ list: [hotel(1), hotel(2)] });
  const c = start();
  c.pick(2);
  c.openForm(c.hotel, 'company');
  const [call] = c.opened;
  assert.deepEqual([call.data.id, call.panel, call.extra, call.options], [2, 'dialog-2xl', { group: 'company' }, { closeOnNavigation: false }]);
  call.afterClose(undefined);
  assert.deepEqual([c.loads, c.hotel.id, c.opened.length], [2, 2, 1]);
});

test('sửa xong chính khách sạn đang xem: giữ hồ sơ cũ tới khi bản mới về rồi thay một lần (logo vừa đổi không chớp ảnh cũ); bản mới lỗi ⇒ vẫn cập nhật chữ', () => {
  const { start, world } = open();
  const c = start();
  const before = c.hotel;
  const next = new Subject();
  c.service.getById = () => next;
  world.rows = [hotel(1, { name: 'Tên mới' })];
  c.searchPage();
  assert.equal(c.hotel, before);
  next.next({ status: true, data: { ...hotel(1, { name: 'Tên mới' }), logoImage: 'logo-moi' } });
  assert.deepEqual([c.hotel.name, c.hotel.logoImage], ['Tên mới', 'logo-moi']);
  world.rows = [hotel(1, { name: 'Tên nữa' })];
  c.service.getById = () => throwError(() => new Error('500'));
  c.searchPage();
  assert.equal(c.hotel.name, 'Tên nữa');
});

test('Thêm xong ⇒ trang chuyển sang khách sạn vừa tạo, không mở lại hộp; đóng không lưu / lưu bị từ chối ⇒ đứng yên', () => {
  const { start, world } = open({ list: [hotel(1)] });
  const c = start();
  c.openForm(null);
  assert.deepEqual([c.opened[0].data, c.opened[0].extra], [null, { group: 'general' }]);
  world.rows = [hotel(1), hotel(2)];
  c.opened[0].afterClose({ status: true, data: hotel(2) });
  assert.deepEqual([c.hotel.id, c.opened.length], [2, 1]);
  c.pick(1);
  c.searchPage();
  assert.equal(c.hotel.id, 1, 'chỉ chuyển MỘT lần');
  c.openForm(null);
  c.opened[1].afterClose({ status: false, data: hotel(2) });
  assert.equal(c.hotel.id, 1);
});

test('màn đã rời đi (đăng xuất đóng mọi hộp) ⇒ không gọi API', () => {
  const { start, destroy } = open();
  const c = start();
  c.openForm(c.hotel);
  destroy();
  c.opened[0].afterClose({ status: true });
  assert.equal(c.loads, 1);
});

test('chưa có khách sạn nào: hồ sơ trống, hết trạng thái nạp ⇒ mẫu vẽ câu hướng dẫn; nút Thêm chỉ khi có quyền', () => {
  const c = open({ list: [] }).start();
  assert.deepEqual([c.hotel, c.logoPending, c.loaded], [null, false, true]);
  c.service.searchPaged = () => new Subject();
  c.openForm(null);
  c.opened[0].afterClose(undefined);
  assert.equal(c.loaded, true, 'nạp lại không chớp về khung chờ');
  const html = markup('hotel.component.html');
  assert.match(html, /@if \(loadError\) \{\s*<g-error-state [^>]*\(retry\)="retryLoad\(\)"/);
  assert.match(html, /@else if \(loaded && !hotel\) \{\s*<g-empty-state [^>]*\[actionLabel\]="hasRole\(roleKey\.Create\) \? 'hotel\.emptyAdd' : ''"/);
  assert.match(html, /@else \{\s*<app-hotel-board \[hotels\]="listData" \[hotel\]="hotel" \[logoPending\]="logoPending" \[canEdit\]="canEdit" \[canHistory\]="canHistory" \[links\]="links" \[otherRole\]="otherRole"/);
  assert.match(html, /\(pick\)="pick\(\$event\)" \(edit\)="openForm\(hotel, \$event\)" \(history\)="openHistory\(hotel\)" \(openLink\)="openSetup\(\$event\)"/);
});

test('«Thiết lập tiếp theo»: chỉ màn có quyền xem (thiếu khai quyền = ẩn), đổi quyền thì dựng lại; khoá khi khách sạn khác vai trò; mở theo vai trò đang dùng', () => {
  const { start } = open({ list: [hotel(1), hotel(2)] });
  const c = start();
  assert.deepEqual(c.links.map((l) => l.path), ['zone', 'service']);
  assert.equal(c.otherRole, false);
  c.pick(2);
  assert.equal(c.otherRole, true);
  c.allowed.push('room');
  c.onContextChanged();
  assert.deepEqual(c.links.map((l) => l.path), ['zone', 'room', 'service']);
  c.openSetup(c.links[0]);
  assert.deepEqual(c.router.went, [['/manage', 'VAI_TRO', 'zone']]);
  assert.match(markup('parts', 'hotel-profile.component.html'), /@if \(h\.status && links\(\)\.length\)[\s\S]*\[disabled\]="otherRole\(\)"/);
});

test('mỗi lối tắt trỏ vào một đường dẫn có thật', () => {
  const routes = readFileSync(join(APP, 'features', 'main', 'main.routes.ts'), 'utf8');
  for (const l of links) assert.match(routes, new RegExp(`path: '${l.path}'`), l.path);
});

test('nút đầu trang: «Thêm khách sạn» và «Xuất Excel» theo quyền riêng; quyền chưa khai ⇒ khoá giả, không hiện', () => {
  const c = open({ allowed: ['Index'] }).start();
  const [add, excel] = c.pageActions;
  assert.deepEqual([add.label, add.role, excel.role, excel.out], ['hotel.modal-create', 'Create', 'Export', true]);
  assert.equal(c.canEdit, false);
  assert.equal(c.roleKey.ChannelSync, '__no-role-ChannelSync__');
});

test('bảy nhóm phủ ĐÚNG các ô của form, mỗi ô một nhóm; ô ẩn không nằm trong nhóm nào; mỗi ô của nhóm có mặt trong khối', () => {
  const edit = raw('edit', 'hotel-edit.component.ts');
  const form = edit.slice(edit.indexOf('this.form = this.fb.group({'), edit.indexOf('this.channelForm = '));
  const controls = [...form.matchAll(/^ {6}(\w+): \[/gm)].map((m) => m[1]);
  const hidden = ['id', 'logo', 'overbookingLimit', 'reservationRetentionYears'];
  const grouped = groups.HOTEL_GROUPS.flatMap((g) => g.fields);
  assert.equal(new Set(grouped).size, grouped.length);
  assert.deepEqual([...grouped].sort(), controls.filter((name) => !hidden.includes(name)).sort());
  const tabs = markup('parts', 'hotel-form-tabs.component.html');
  for (const g of groups.HOTEL_GROUPS) {
    const start = tabs.indexOf(`data-g-section="${g.id}"`);
    assert.ok(start > 0, g.id);
    const next = tabs.indexOf('data-g-section=', start + 20);
    const panel = tabs.slice(start, next < 0 ? undefined : next);
    for (const name of g.fields.filter((n) => !['code', 'logoImage'].includes(n))) assert.ok(panel.includes(`'${name}'`), `${g.id}: thiếu ô ${name}`);
  }
  for (const name of hidden.slice(1)) assert.ok(!tabs.includes(`'${name}'`), `${name} không được có ô nhập`);
});

test('tra nhóm theo tên ô', () => {
  for (const [name, id] of [['taxCode', 'general'], ['companyName', 'company'], ['gateRunTimeoutSeconds', 'dayClose'], ['khong-co', null]]) assert.equal(groups.groupOfField(name), id);
});
