// =============================================================================
// zone-floor-context.test.mjs — HÀNH VI của màn danh sách Khu vực (#8), Tầng (#9), Loại phòng (#10), Loại dịch vụ (#13 — review N3) khi ĐỔI KHÁCH SẠN lúc màn đang mở (A-140 C7, khuôn booking-status-context.test.mjs):
//   chạy ĐÚNG lớp `ZoneComponent` / `FloorComponent` (biên dịch bằng transpileModule) và `countThenConfirmBulk` THẬT của lõi, với lớp nền / service / hộp xác nhận GIẢ để điều khiển thời điểm phản hồi.
//   Ca: đổi đơn vị ⇒ bỏ dòng + lựa chọn + tổng số, dựng lại chip, xoá bộ lọc (Tầng: cả ô Khu vực + kết quả «có khu vực Sử dụng»), tải lại; cùng đơn vị ⇒ chỉ tải lại; phản hồi đếm muộn / hộp M6 đang mở /
//   «thử lại» / đồng ý xoá hàng loạt sau khi đổi khách sạn ⇒ KHÔNG ghi Id của khách sạn cũ.
//   Giới hạn nói thẳng: lớp nền là bản giả (search · setDefaultFind · runBulk · confirmBulk); giả định của nó đã được booking-status-context.test.mjs đối chiếu với mã lõi thật. KHÔNG dựng DOM / gọi BE.
//   Đột biến thử trên BẢN SAO: đặt `ZONE_CONTEXT_DIR` / `FLOOR_CONTEXT_DIR` trỏ tới bản sao thư mục module đã bị phá.
//   Chạy: `node --test scripts/tests/zone-floor-context.test.mjs`.
// =============================================================================

import test, { after } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import { Observable, Subject, of } from 'rxjs';
import { APP, ROOT, loadTs } from './_ts-loader.mjs';

const ZONE_DIR = process.env.ZONE_CONTEXT_DIR || join(APP, 'features', 'main', 'zone');
const FLOOR_DIR = process.env.FLOOR_CONTEXT_DIR || join(APP, 'features', 'main', 'floor');
const CORE_UI = join(ROOT, JSON.parse(readFileSync(join(ROOT, 'fe-app.json'), 'utf8')).kit, 'platform', 'ui');

const world = {};
globalThis.__zoneFloorWorld = world;

const passthrough = ['col', 'colSelect', 'colStt', 'colAction', 'addBtn', 'exportBtn', 'importBtn', 'editRow', 'bulkBtn', 'deleteBulk', 'exportSelectedBulk',
  'cellName', 'cellText', 'cellCategory', 'cellBoolText', 'findNumber', 'cellStatus', 'cellBoolPillPreset', 'cellCreatedDate', 'cellUpdatedDate', 'findText', 'findSelect', 'findBool', 'findSelectApi'];

const baseStub = `${passthrough.map((n) => `export const ${n} = (..._a: any[]) => ({});`).join('\n')}
    export class BaseMainModuleComponent {
      constructor() {
        const w = (globalThis as any).__zoneFloorWorld;
        const self = this as any;
        self.calls = []; self.roleContext = w.roleContext; self.service = w.service; self.translate = { instant: (k: string) => k };
        self.snacks = []; self.gSnack = { warn: (x: any) => self.snacks.push(x.title) };
        self.cdr = { markForCheck() {} };   // ô lọc Khu vực nạp sẵn (S7 2026-12-24) vẽ lại khi đổi danh sách
        self.roleKey = {}; self.listData = [{ id: 1 }, { id: 2 }]; self.paginator = { length: 2 };
        self.params = { pageIndex: 3, pageSize: 20, code: 'KV', status: 'true', zoneId: 7 };
        self.selection = { selected: [{ id: 1 }, { id: 2 }], clear() { this.selected = []; } };
      }
      initStatusChips() { (this as any).calls.push('initStatusChips'); }
      updateTableColumns() {}
      search() { const s = this as any; s.params.pageIndex = 1; s.calls.push('search'); }
      setDefaultFind() { const s = this as any; s.params = { pageIndex: 1, pageSize: s.defaultPageSize }; s.calls.push('setDefaultFind'); }
      runBulk(_label: string, ids: number[], apiCall: (ids: number[]) => any) {
        const s = this as any; s.calls.push('runBulk'); s.retry = () => apiCall(ids).subscribe(); apiCall(ids).subscribe();
      }
      confirmBulk(label: string, _data: unknown, apiCall: (ids: number[], note?: string) => any) {
        const s = this as any; const ids = s.selection.selected.map((x: any) => x.id);
        s.accept = () => s.runBulk(label, ids, (rows: number[]) => apiCall(rows, 'ghi chu'));
      }
      bulkDelete() { const s = this as any; s.confirmBulk('xoa', {}, (ids: number[], note?: string) => s.service.batchDelete({ ids, note })); }
      afterLoadData() {}
      hasRole() { return true; }
      get hasActiveFilter() { return false; }
      onContextChanged(_change: unknown) {}
    }`;

const commonStubs = {
  '@angular/core': 'export const Component = () => (target: any) => target; export const ChangeDetectionStrategy = { Eager: 0 }; export class DestroyRef {} export const inject = (_t: any) => ({});',
  '@angular/core/rxjs-interop': 'export const takeUntilDestroyed = (_d?: any) => (s: any) => s;',
  rxjs: `import { createRequire } from 'node:module';
    const rx = createRequire(${JSON.stringify(join(ROOT, 'package.json'))})('rxjs');
    export const EMPTY = rx.EMPTY; export const takeWhile = rx.takeWhile; export const Observable = rx.Observable; export const Subscription = rx.Subscription;`,
  '@ui/shared.module': 'export class SharedModule {}',
  '@ui/states': 'export class GEmptyStateComponent {}',
  '@ui/base/base-main-module.component': baseStub,
  '@ui/status-chips': 'export const StatusOption = null;',
  '@ui/dialogs/count-confirm/count-confirm.factory': 'export const createGuardedBulkConfirm = () => ({ run: (o: unknown) => (globalThis as any).__zoneFloorWorld.guarded(o) }); export const trackBusy = (_g: any, s: any) => s;',
  '@ui/dialogs/count-confirm/count-confirm': 'export const createBusyGuard = () => ({ run: (fn: any) => fn() });',
};

const zone = await loadTs(join(ZONE_DIR, 'zone.component.ts'), {
  stubs: { ...commonStubs, './zone.service': 'export class ZoneService {}', './edit/zone-edit.component': 'export class ZoneEditComponent {}' },
});
const floor = await loadTs(join(FLOOR_DIR, 'floor.component.ts'), {
  stubs: { ...commonStubs, './floor.service': 'export class FloorService {}', './edit/floor-edit.component': 'export class FloorEditComponent {}' },
});
const ROOM_TYPE_DIR = process.env.ROOM_TYPE_CONTEXT_DIR || join(APP, 'features', 'main', 'room-type');
const SERVICE_TYPE_DIR = process.env.SERVICE_TYPE_CONTEXT_DIR || join(APP, 'features', 'main', 'service-type');
const roomType = await loadTs(join(ROOM_TYPE_DIR, 'room-type.component.ts'), {
  stubs: { ...commonStubs, './room-type.service': 'export class RoomTypeService {}', './edit/room-type-edit.component': 'export class RoomTypeEditComponent {}' },
});
const serviceType = await loadTs(join(SERVICE_TYPE_DIR, 'service-type.component.ts'), {
  stubs: { ...commonStubs, './service-type.service': 'export class ServiceTypeService {}', './edit/service-type-edit.component': 'export class ServiceTypeEditComponent {}' },
});
const countConfirm = await loadTs(join(CORE_UI, 'dialogs', 'count-confirm', 'count-confirm.ts'));
after(() => { zone.cleanup(); floor.cleanup(); roomType.cleanup(); serviceType.cleanup(); countConfirm.cleanup(); });

/** Dựng một màn mới ở đơn vị 11: nhật ký lời gọi ghi, hộp xác nhận do ca điều khiển. Tham số: `make` hàm dựng component; `count` nguồn trả lời CountReferencesBatch. */
function screen(make, { count } = {}) {
  const writes = [];
  const dialogs = [];
  const write = (name) => (arg) => new Observable((sub) => { writes.push([name, arg]); sub.next({ status: true }); sub.complete(); });
  world.roleContext = { currentDepartment: 11 };
  world.service = {
    batchActivate: write('activate'), batchDeactivate: write('deactivate'), batchDelete: write('delete'),
    countReferencesBatch: () => count ?? of({ status: true, data: [{ id: 1, code: 'KV01', name: 'Khu A', count: 2, activeCount: 0, activeRoomCount: 0 }] }),
    searchActiveZones: () => of({ status: true, data: [] }),
  };
  const deps = {
    adapter: { mutation: (r) => ({ ok: r?.status === true, message: r?.message }), payload: (r) => r?.data },
    notify: { warn: () => {} },
    translate: { instant: (k) => k },
    first: (source) => new Promise((resolve, reject) => {
      let done = false;
      source.subscribe({ next: (v) => { if (!done) { done = true; resolve(v); } }, error: reject, complete: () => { if (!done) resolve(undefined); } });
    }),
    confirm: () => new Promise((resolve) => dialogs.push(resolve)),
  };
  world.guarded = async ({ proceed, ...bulk }) => {
    const outcome = await countConfirm.mod.countThenConfirmBulk(bulk, deps);
    if (outcome === 'proceed') await proceed((source) => source);
    return outcome;
  };
  return { view: make(), writes, dialogs };
}

const switchHotel = (view) => { world.roleContext.currentDepartment = 22; view.onContextChanged({ kind: 'account' }); };
const tick = () => new Promise((resolve) => setImmediate(resolve));

const screens = [
  ['Khu vực', () => new zone.mod.ZoneComponent({}), 'zone'],
  ['Tầng', () => new floor.mod.FloorComponent({}), 'floor'],
  ['Loại phòng', () => new roomType.mod.RoomTypeComponent({}), 'room-type'],
  ['Loại dịch vụ', () => new serviceType.mod.ServiceTypeComponent({}), 'service-type'],
];

for (const [name, make] of screens) {
  test(`${name} — đổi khách sạn: bỏ NGAY dòng + lựa chọn + tổng số, dựng lại chip, xoá bộ lọc cũ rồi tải lại`, () => {
    const { view } = screen(make);
    view.calls.length = 0;
    switchHotel(view);
    assert.deepEqual(view.listData, []);
    assert.deepEqual(view.selection.selected, []);
    assert.equal(view.paginator.length, 0);
    assert.deepEqual(view.params, { pageIndex: 1, pageSize: 50 }, 'bộ lọc (kể cả Id khu vực) của khách sạn cũ bị xoá, cỡ trang về 50');
    assert.deepEqual(view.calls, ['initStatusChips', 'setDefaultFind'], 'chip dựng lại TRƯỚC lượt tải mới');
  });

  test(`${name} — làm mới tài khoản cùng đơn vị: chỉ tải lại, GIỮ bộ lọc; đổi danh mục: không làm gì`, () => {
    const { view } = screen(make);
    view.calls.length = 0;
    view.onContextChanged({ kind: 'catalog', keys: ['x'] });
    assert.deepEqual(view.calls, []);
    view.onContextChanged({ kind: 'account' });
    assert.deepEqual(view.calls, ['search']);
    assert.equal(view.params.code, 'KV');
    assert.equal(view.listData.length, 2);
  });

  test(`${name} — phản hồi đếm M6 về MUỘN sau khi đổi khách sạn: không mở hộp, không ghi`, async () => {
    const late = new Subject();
    const { view, writes, dialogs } = screen(make, { count: late });
    const running = view.bulkDeactivate();
    switchHotel(view);
    late.next({ status: true, data: [{ id: 1, code: 'KV01', name: 'Khu A', count: 2 }] });
    late.complete();
    await tick();
    assert.equal(dialogs.length, 0);
    await running;
    assert.deepEqual(writes, []);
  });

  test(`${name} — đổi khách sạn trong lúc M6 đang mở rồi bấm Xác nhận: không ghi`, async () => {
    const { view, writes, dialogs } = screen(make);
    const running = view.bulkDeactivate();
    await tick();
    assert.equal(dialogs.length, 1);
    switchHotel(view);
    dialogs[0](true);
    await running;
    assert.deepEqual(writes, []);
  });

  test(`${name} — «thử lại» Đặt Sử dụng và đồng ý Xoá hàng loạt sau khi đổi khách sạn: không gửi Id cũ`, async () => {
    const a = screen(make);
    await a.view.bulkActivate();
    a.view.retry();
    assert.equal(a.writes.length, 2);
    switchHotel(a.view);
    a.view.retry();
    assert.equal(a.writes.length, 2);

    const b = screen(make);
    b.view.bulkDelete();
    switchHotel(b.view);
    b.view.accept();
    assert.deepEqual(b.writes, []);
  });
}

// review Room 2026-12-02 mục 3 — áp cho CẢ BỐN màn (Tầng trước, rồi Khu vực / Loại phòng / Loại dịch vụ): mỗi màn báo khoá `<ns>.hotelChanged` CỦA CHÍNH NÓ.
for (const [name, make, ns] of screens) {
  test(`${name} — «thử lại» / đồng ý lô sau khi đổi khách sạn: BÁO ${ns}.hotelChanged (không đóng hộp im lặng), không ghi; còn đúng lượt thì không báo`, async () => {
    const a = screen(make);
    await a.view.bulkActivate();
    a.view.retry();
    assert.deepEqual(a.view.snacks, [], 'cùng khách sạn ⇒ không báo');
    switchHotel(a.view);
    a.view.retry();
    assert.equal(a.writes.length, 2);
    assert.deepEqual(a.view.snacks, [`${ns}.hotelChanged`]);

    const b = screen(make);
    b.view.bulkDelete();
    switchHotel(b.view);
    b.view.accept();
    assert.deepEqual(b.writes, []);
    assert.deepEqual(b.view.snacks, [`${ns}.hotelChanged`]);
  });

  test(`${name} — khoá ${ns}.hotelChanged có thật ở i18n vi + en của module (thiếu ⇒ toast hiện tên khoá)`, () => {
    for (const lang of ['vi', 'en']) {
      const dict = JSON.parse(readFileSync(join(APP, 'features', 'main', ns, 'i18n', `${lang}.json`), 'utf8'));
      assert.equal(typeof dict[ns]?.hotelChanged, 'string', `${ns}/i18n/${lang}.json thiếu ${ns}.hotelChanged`);
      assert.ok(dict[ns].hotelChanged.length > 10);
    }
  });
}

test('Tầng — đổi khách sạn: kết quả «có khu vực Sử dụng» của khách sạn cũ bị bỏ (về CHƯA BIẾT)', () => {
  const { view } = screen(() => new floor.mod.FloorComponent({}));
  view.noActiveZone = true;
  switchHotel(view);
  assert.equal(view.noActiveZone, null);
});
