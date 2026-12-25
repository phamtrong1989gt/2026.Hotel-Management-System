// =============================================================================
// warehouse-context.test.mjs — HÀNH VI của màn Kho (#14) khi ĐỔI KHÁCH SẠN lúc màn / hộp đang mở (A-140 C7 / A-145 — review toàn bộ danh mục 2026-12-03, lô 4; khuôn zone-floor-context + catalog-edit-stamp-group3):
//   LƯỚI — chạy ĐÚNG lớp `WarehouseComponent` (transpileModule) với lớp nền / service GIẢ và `countThenConfirmBulk` THẬT của lõi:
//     đổi đơn vị ⇒ bỏ dòng + lựa chọn + tổng số, dựng lại chip, xoá bộ lọc, tải lại; cùng đơn vị ⇒ chỉ tải lại; đếm M6 về muộn / M6 đang mở / «thử lại» / đồng ý Xoá hàng loạt sau khi đổi ⇒ KHÔNG ghi Id cũ + BÁO warehouse.hotelChanged.
//   HỘP — chạy ĐÚNG lớp `WarehouseEditComponent` trên BẢN SAO tạm (chỉ bỏ decorator tham số `@Inject(MAT_DIALOG_DATA)`): khách sạn THẬT SỰ đổi (`!sameHotel`) ⇒ Lưu / kiểm Xoá / Xoá bị chặn, không gửi lệnh nào;
//     đổi trong lúc đếm M4 (sau await) ⇒ không gửi Edit; làm mới cùng đơn vị ⇒ không chặn.
//   Giới hạn nói thẳng: lớp nền là bản giả (search · setDefaultFind · runBulk · confirmBulk · errorResult); giả định của nó đã được booking-status-context.test.mjs đối chiếu với mã lõi thật. KHÔNG dựng DOM / gọi BE.
//   Đột biến thử trên BẢN SAO: đặt `WAREHOUSE_CONTEXT_DIR` trỏ tới bản sao thư mục module đã bị phá.
//   Chạy: `node --test scripts/tests/warehouse-context.test.mjs`.
// =============================================================================

import test, { after } from 'node:test';
import assert from 'node:assert/strict';
import { cpSync, mkdtempSync, readFileSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { createRequire } from 'node:module';
import { Observable, Subject, of } from 'rxjs';
import { APP, ROOT, loadTs } from './_ts-loader.mjs';

const DIR = process.env.WAREHOUSE_CONTEXT_DIR || join(APP, 'features', 'main', 'warehouse');
const CORE_UI = join(ROOT, JSON.parse(readFileSync(join(ROOT, 'fe-app.json'), 'utf8')).kit, 'platform', 'ui');
const rx = createRequire(join(ROOT, 'package.json'))('rxjs');

const world = { calls: [] };
globalThis.__warehouseContextWorld = world;

// ── LƯỚI ─────────────────────────────────────────────────────────────────────
const passthrough = ['col', 'colSelect', 'colStt', 'colAction', 'addBtn', 'editRow', 'bulkBtn', 'deleteBulk',
  'cellName', 'cellText', 'cellBoolPillPreset', 'cellCreatedDate', 'cellUpdatedDate', 'findText', 'findBool'];

const baseStub = `${passthrough.map((n) => `export const ${n} = (..._a: any[]) => ({});`).join('\n')}
    export class BaseMainModuleComponent {
      constructor() {
        const w = (globalThis as any).__warehouseContextWorld;
        const self = this as any;
        self.calls = []; self.roleContext = w.roleContext; self.service = w.service; self.translate = { instant: (k: string) => k };
        self.snacks = []; self.gSnack = { warn: (x: any) => self.snacks.push(x.title) };
        self.roleKey = {}; self.listData = [{ id: 1 }, { id: 2 }]; self.paginator = { length: 2 };
        self.params = { pageIndex: 3, pageSize: 20, code: 'KHO', isActive: 'true' };
        self.selection = { selected: [{ id: 1 }, { id: 2 }], clear() { this.selected = []; } };
      }
      initStatusChips() { (this as any).calls.push('initStatusChips'); }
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
      onContextChanged(_change: unknown) {}
    }`;

const list = await loadTs(join(DIR, 'warehouse.component.ts'), {
  stubs: {
    '@angular/core': 'export const Component = () => (target: any) => target; export const ChangeDetectionStrategy = { Eager: 0 }; export class Injector {}',
    rxjs: `import { createRequire } from 'node:module';
      const rx = createRequire(${JSON.stringify(join(ROOT, 'package.json'))})('rxjs');
      export const EMPTY = rx.EMPTY; export const takeWhile = rx.takeWhile; export const Observable = rx.Observable;`,
    '@ui/shared.module': 'export class SharedModule {}',
    '@ui/states': 'export class GEmptyStateComponent {}',
    '@ui/base/base-main-module.component': baseStub,
    '@ui/status-chips': 'export const StatusOption = null;',
    '@ui/dialogs/count-confirm/count-confirm.factory': 'export const createGuardedBulkConfirm = () => ({ run: (o: unknown) => (globalThis as any).__warehouseContextWorld.guarded(o) }); export const trackBusy = (_g: any, s: any) => s;',
    '@ui/dialogs/count-confirm/count-confirm': 'export const createBusyGuard = () => ({ run: (fn: any) => fn() });',
    './warehouse.service': 'export class WarehouseService {}',
    './edit/warehouse-edit.component': 'export class WarehouseEditComponent {}',
  },
});
const countConfirm = await loadTs(join(CORE_UI, 'dialogs', 'count-confirm', 'count-confirm.ts'));

/** Dựng màn mới ở đơn vị 11: nhật ký lời gọi ghi, hộp xác nhận M6 do ca điều khiển. Tham số: `count` nguồn trả lời CountReferencesBatch. */
function screen({ count } = {}) {
  const writes = [];
  const dialogs = [];
  const write = (name) => (arg) => new Observable((sub) => { writes.push([name, arg]); sub.next({ status: true }); sub.complete(); });
  world.roleContext = { currentDepartment: 11 };
  world.service = {
    batchActivate: write('activate'), batchDeactivate: write('deactivate'), batchDelete: write('delete'),
    countReferencesBatch: () => count ?? of({ status: true, data: [{ id: 1, code: 'KHO-A', name: 'Kho A', count: 2, activeCount: 0, isMain: false }] }),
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
  return { view: new list.mod.WarehouseComponent({}), writes, dialogs };
}

const switchHotel = (view) => { world.roleContext.currentDepartment = 22; view.onContextChanged({ kind: 'account' }); };
const tick = () => new Promise((resolve) => setImmediate(resolve));

test('Lưới — đổi khách sạn: bỏ NGAY dòng + lựa chọn + tổng số, dựng lại chip, xoá bộ lọc cũ rồi tải lại (cỡ trang 50)', () => {
  const { view } = screen();
  view.calls.length = 0;
  switchHotel(view);
  assert.deepEqual(view.listData, []);
  assert.deepEqual(view.selection.selected, []);
  assert.equal(view.paginator.length, 0);
  assert.deepEqual(view.params, { pageIndex: 1, pageSize: 50 });
  assert.deepEqual(view.calls, ['initStatusChips', 'setDefaultFind'], 'chip dựng lại TRƯỚC lượt tải mới');
});

test('Lưới — làm mới tài khoản cùng đơn vị: chỉ tải lại, GIỮ bộ lọc và dòng; sự kiện khác `account`: không làm gì', () => {
  const { view } = screen();
  view.calls.length = 0;
  view.onContextChanged({ kind: 'catalog', keys: ['x'] });
  assert.deepEqual(view.calls, []);
  view.onContextChanged({ kind: 'account' });
  assert.deepEqual(view.calls, ['search']);
  assert.equal(view.params.code, 'KHO');
  assert.equal(view.listData.length, 2);
});

test('Lưới — phản hồi đếm M6 về MUỘN sau khi đổi khách sạn: không mở hộp, không ghi', async () => {
  const late = new Subject();
  const { view, writes, dialogs } = screen({ count: late });
  const running = view.bulkDeactivate();
  switchHotel(view);
  late.next({ status: true, data: [{ id: 1, code: 'KHO-A', name: 'Kho A', count: 2, activeCount: 0, isMain: false }] });
  late.complete();
  await tick();
  assert.equal(dialogs.length, 0);
  await running;
  assert.deepEqual(writes, []);
});

test('Lưới — đổi khách sạn trong lúc M6 đang mở rồi bấm Xác nhận: không ghi; cùng khách sạn thì ghi đúng một lần', async () => {
  const a = screen();
  const runA = a.view.bulkDeactivate();
  await tick();
  assert.equal(a.dialogs.length, 1);
  a.dialogs[0](true);
  await runA;
  assert.deepEqual(a.writes.map(([k]) => k), ['deactivate']);

  const b = screen();
  const runB = b.view.bulkDeactivate();
  await tick();
  assert.equal(b.dialogs.length, 1);
  switchHotel(b.view);
  b.dialogs[0](true);
  await runB;
  assert.deepEqual(b.writes, []);
  assert.ok(!b.view.calls.includes('runBulk'), 'M6 xác nhận sau khi đổi khách sạn ⇒ không chạy lô nào (không đụng lưới mới)');
});

test('Lưới — «thử lại» Đặt Sử dụng / đồng ý Xoá hàng loạt sau khi đổi khách sạn: không gửi Id cũ và BÁO warehouse.hotelChanged; còn đúng lượt thì không báo', async () => {
  const a = screen();
  await a.view.bulkActivate();
  a.view.retry();
  assert.equal(a.writes.length, 2);
  assert.deepEqual(a.view.snacks, [], 'cùng khách sạn ⇒ không báo');
  switchHotel(a.view);
  a.view.retry();
  assert.equal(a.writes.length, 2);
  assert.deepEqual(a.view.snacks, ['warehouse.hotelChanged']);

  const b = screen();
  b.view.bulkDelete();
  switchHotel(b.view);
  b.view.accept();
  assert.deepEqual(b.writes, []);
  assert.deepEqual(b.view.snacks, ['warehouse.hotelChanged']);
});

// ── HỘP ──────────────────────────────────────────────────────────────────────
const TMP = mkdtempSync(join(tmpdir(), 'warehouse-context-'));
cpSync(join(APP, 'features', 'shared'), join(TMP, 'shared'), { recursive: true });
cpSync(DIR, join(TMP, 'main', 'warehouse'), { recursive: true });
const editFile = join(TMP, 'main', 'warehouse', 'edit', 'warehouse-edit.component.ts');
writeFileSync(editFile, readFileSync(editFile, 'utf8').replace(/@Inject\(MAT_DIALOG_DATA\)\s*/g, ''));

const edit = await loadTs(editFile, {
  stubs: {
    '@angular/core': 'export const Component = () => (target: any) => target; export const Inject = () => () => {}; export class Injector {} export const ChangeDetectionStrategy = { Eager: 0 };',
    '@angular/material/dialog': 'export class MatDialogRef {} export const MAT_DIALOG_DATA = "MAT_DIALOG_DATA";',
    '@angular/forms': 'export const Validators = { required: () => null, maxLength: () => () => null };',
    rxjs: `import { createRequire } from 'node:module';
      const rx = createRequire(${JSON.stringify(join(ROOT, 'package.json'))})('rxjs');
      export const firstValueFrom = rx.firstValueFrom; export const tap = rx.tap;`,
    '@core/utils/field-validators.util': 'export const notBlank = () => null;',
    '@core/utils/money.util': 'export const formatMoneyVi = (n: number) => String(n);',   // hộp Sửa kho dùng bộ định dạng số PMS cho câu chặn Xoá (R12-F, 2026-12-24); thay stub chết `number-format.util` (hộp không import)
    '@ui/shared.module': 'export class SharedModule {}',
    '@ui/dialogs/dialog-footer/dialog-footer.component': 'export {};',
    '@ui/dialogs/count-confirm/count-confirm.factory': `export const createCountConfirm = () => ({
        inDialog: (o: any) => (globalThis as any).__warehouseContextWorld.inDialog(o),
        deleteGate: async (o: any) => {   // như lõi: đếm, tổng > 0 ⇒ chặn bằng câu { n }
          const w = (globalThis as any).__warehouseContextWorld; w.sent.push(['countReferences']);
          const res: any = await new Promise((resolve) => (o.countApi ? o.countApi() : w.service.countReferences()).subscribe({ next: resolve, error: () => resolve(null) }));
          const total = ((res?.data ?? []) as any[]).reduce((s, r) => s + (r.count ?? 0), 0);
          return total > 0 ? { ok: false, message: o.blockedKey + ':' + total } : { ok: true };
        },
      });`,
    '@ui/dialogs/count-confirm/count-confirm': 'export const activeCountOf = () => 0;',
    '@ui/base/base-dialog-module.component': `export class BaseDialogModuleComponent {
        constructor(_i: any, _s: any, _r: any) {
          const w = (globalThis as any).__warehouseContextWorld; const s = this as any;
          s.roleContext = w.roleContext; s.service = w.service;
          s.translate = { instant: (k: string, p?: any) => (k.startsWith('warehouse.refTable.') ? ({ Service: 'Dịch vụ', TransactionItem: 'Giao dịch' } as any)[k.split('.').pop() as string] ?? k : p ? k + '|' + JSON.stringify(p) : k) };
          const control = (_n: string) => ({ disable() {}, value: null });
          s.fb = { group: () => ({ valid: true, getRawValue: () => ({ ...w.formValue }), get: control }) };
          s.responseAdapter = { mutation: (r: any) => ({ ok: r?.status === true, field: r?.field, message: r?.message }), payload: (r: any) => r?.data };
          s.gSnack = { warn: (x: any) => w.calls.push(['toast', x.title]) };
        }
        errorResult(message: string) { return { status: false, message }; }
        initFormWithDto(..._a: any[]) { (globalThis as any).__warehouseContextWorld.calls.push(['init']); }
        async reloadDetailAfterCreate() { (globalThis as any).__warehouseContextWorld.calls.push(['reload']); return 'loaded'; }
        onContextChanged(_c: any) {}
      }`,
    '../warehouse.service': 'export class WarehouseService {}',
  },
});
after(() => { list.cleanup(); countConfirm.cleanup(); edit.cleanup(); rmSync(TMP, { recursive: true, force: true }); });

const DTO = { id: 5, code: 'KHO-A', name: 'Kho A', isActive: true, createdDate: '2026-11-01T08:00:00.1234567', updatedDate: '2026-12-01T09:00:01.7654321' };

/** Dựng hộp Sửa kho ở đơn vị 11 (bản ghi Sử dụng); form gửi `formValue`; `inDialog` (đếm M4) do ca điều khiển. */
function dialog({ formValue = { id: 5, code: 'KHO-A', name: 'Kho A moi', isActive: true }, inDialog } = {}) {
  world.calls = [];
  world.sent = [];
  world.formValue = formValue;
  world.roleContext = { currentDepartment: 11 };
  world.inDialog = inDialog ?? (async () => { world.sent.push(['countReferences']); return { outcome: 'proceed' }; });
  world.service = {
    edit: (p) => { world.sent.push(['edit', p]); return rx.of({ status: true, data: { ...DTO, updatedDate: '2026-12-02T00:00:00' } }); },
    create: (p) => { world.sent.push(['create', p]); return rx.of({ status: true, data: { id: 9 } }); },
    delete: (id) => { world.sent.push(['delete', id]); return rx.of({ status: true }); },
    countReferences: () => rx.of(world.references ?? { status: true, data: [] }),
  };
  const c = new edit.mod.WarehouseEditComponent({}, { dto: { ...DTO }, command: { id: 5 }, roleKey: {} }, {});
  return c;
}

test('Hộp — cùng khách sạn: Lưu gửi Edit kèm mốc; làm mới tài khoản cùng đơn vị KHÔNG chặn', async () => {
  const c = dialog();
  c.onContextChanged({ kind: 'account' });
  assert.equal(c.hotelChanged, false);
  const res = await c.saveApi(true);
  assert.equal(res.status, true);
  assert.deepEqual(world.sent.map(([k]) => k), ['edit']);
  assert.equal(world.sent[0][1].expectedUpdatedDate, DTO.updatedDate);
});

test('Hộp — khách sạn THẬT SỰ đổi: Lưu / kiểm Xoá / Xoá bị chặn kèm warehouse.hotelChanged, không gửi lệnh nào', async () => {
  const c = dialog();
  world.roleContext.currentDepartment = 22;
  c.onContextChanged({ kind: 'account' });
  assert.equal(c.hotelChanged, true);
  assert.deepEqual(await c.saveApi(true), { status: false, message: 'warehouse.hotelChanged' });
  assert.deepEqual(await c.checkDelete(), { ok: false, message: 'warehouse.hotelChanged' });
  let done = 'chua';
  c.deleteApi((r) => { done = r; });
  assert.equal(done, null);
  assert.deepEqual(world.sent, [], 'không Edit / CountReferences / Delete nào của khách sạn cũ');
  assert.ok(world.calls.some(([k, t]) => k === 'toast' && t === 'warehouse.hotelChanged'));
});

test('Hộp — tắt kho: khách sạn đổi TRONG LÚC đếm M4 (sau await) ⇒ không gửi Edit, không đặt lỗi số đếm cũ', async () => {
  let c;
  c = dialog({
    formValue: { id: 5, code: 'KHO-A', name: 'Kho A', isActive: false },
    inDialog: async () => {
      world.sent.push(['countReferences']);
      world.roleContext.currentDepartment = 22;
      c.onContextChanged({ kind: 'account' });
      return { outcome: 'cancelled', blocked: 1, blockedRows: [{ tableName: 'Service', count: 1, activeCount: 1, activeCodes: ['DV01'] }] };
    },
  });
  const res = await c.saveApi(true);
  assert.deepEqual(res, { status: false, message: 'warehouse.hotelChanged' });
  assert.deepEqual(world.sent.map(([k]) => k), ['countReferences'], 'chỉ có lượt đếm đã bay trước khi đổi — không Edit');
});

test('Hộp — khách sạn đổi trong lúc M4 rồi người dùng Xác nhận (proceed): vẫn không gửi Edit', async () => {
  let c;
  c = dialog({
    formValue: { id: 5, code: 'KHO-A', name: 'Kho A', isActive: false },
    inDialog: async () => {
      world.roleContext.currentDepartment = 22;
      c.onContextChanged({ kind: 'account' });
      return { outcome: 'proceed' };
    },
  });
  assert.deepEqual(await c.saveApi(true), { status: false, message: 'warehouse.hotelChanged' });
  assert.deepEqual(world.sent, []);
});

test('i18n — khoá warehouse.hotelChanged có ở vi + en của module (thiếu ⇒ toast hiện tên khoá)', () => {
  for (const lang of ['vi', 'en']) {
    const dict = JSON.parse(readFileSync(join(DIR, 'i18n', `${lang}.json`), 'utf8'));
    assert.equal(typeof dict.warehouse?.hotelChanged, 'string', `warehouse/i18n/${lang}.json thiếu warehouse.hotelChanged`);
    assert.ok(dict.warehouse.hotelChanged.length > 10);
  }
});

// ── Xoá bị chặn: câu nêu LOẠI (dev 2026-12-24 chốt review UX S10 / luật 11) ─────────────────────────────────

test('Hộp — Xoá bị chặn: câu nêu từng LOẠI đang dùng («3 dịch vụ, 12 giao dịch»), bảng 0 không nêu; KHÔNG câu «{n} bản ghi»', async () => {
  const c = dialog();
  world.references = { status: true, data: [{ tableName: 'Service', count: 3 }, { tableName: 'TransactionItem', count: 12 }, { tableName: 'StockCount', count: 0 }] };
  const res = await c.checkDelete();
  world.references = undefined;
  assert.deepEqual(res, { ok: false, message: 'warehouse.deleteBlockedBy|{"list":"3 dịch vụ, 12 giao dịch"}' });
});

test('Hộp — Xoá: không còn tham chiếu ⇒ cho đi tiếp (hộp xác nhận xoá chuẩn)', async () => {
  const c = dialog();
  world.references = { status: true, data: [{ tableName: 'Service', count: 0 }] };
  const res = await c.checkDelete();
  world.references = undefined;
  assert.deepEqual(res, { ok: true });
});
