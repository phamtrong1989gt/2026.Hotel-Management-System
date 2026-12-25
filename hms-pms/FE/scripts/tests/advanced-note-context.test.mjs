// =============================================================================
// advanced-note-context.test.mjs — HÀNH VI của màn danh sách Ghi chú nâng cao khi NGỮ CẢNH đổi (A-97, A-83; A-140 C7 — chép khuôn payment-method-context): chạy ĐÚNG lớp `AdvancedNoteComponent` (biên dịch bằng transpileModule) và ĐÚNG luật đếm
// `countThenConfirmBulk` của lõi, với lớp nền / service / hộp xác nhận GIẢ để điều khiển được thời điểm phản hồi.
// Giới hạn nói thẳng: lớp nền là bản giả mô phỏng năm hàm (searchPage · setDefaultFind · runBulk · confirmBulk · convertArrayParamsToString) — ca cuối đối chiếu các giả định đó với mã thật của lõi; KHÔNG dựng Angular, CHƯA xem trình duyệt.
// Đột biến thử trên BẢN SAO (không sửa mã thật): đặt `ADVANCED_NOTE_DIR` trỏ tới bản sao thư mục module đã bị phá.
// =============================================================================

import test, { after } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import { Observable, Subject, of } from 'rxjs';
import { APP, ROOT, loadTs } from './_ts-loader.mjs';

const DIR = process.env.ADVANCED_NOTE_DIR || join(APP, 'features', 'main', 'advanced-note');
const CORE_UI = join(ROOT, JSON.parse(readFileSync(join(ROOT, 'fe-app.json'), 'utf8')).kit, 'platform', 'ui');

const world = {};
globalThis.__advancedNoteWorld = world;

const passthrough = ['col', 'colSelect', 'colStt', 'colAction', 'addBtn', 'editRow', 'bulkBtn', 'deleteBulk',
  'cellName', 'cellText', 'cellCategory', 'cellBoolPillPreset', 'cellCreatedDate', 'cellUpdatedDate', 'findText', 'findSelect', 'findBool'];

const stubs = {
  '@angular/core': 'export const Component = () => (target: any) => target; export const ChangeDetectionStrategy = { Eager: 0 };',
  rxjs: `import { createRequire } from 'node:module';
    const rx = createRequire(${JSON.stringify(join(ROOT, 'package.json'))})('rxjs');
    export const EMPTY = rx.EMPTY; export const takeWhile = rx.takeWhile;`,
  '@ui/shared.module': 'export class SharedModule {}',
  '@ui/states': 'export class GEmptyStateComponent {}',
  '@ui/base/base-main-module.component': `${passthrough.map((n) => `export const ${n} = (..._a: any[]) => ({});`).join('\n')}
    export class BaseMainModuleComponent {
      constructor() {
        const w = (globalThis as any).__advancedNoteWorld;
        const self = this as any;
        self.calls = []; self.roleContext = w.roleContext; self.service = w.service; self.translate = { instant: (k: string) => k };
        self.snacks = []; self.gSnack = { warn: (x: any) => self.snacks.push(x.title) };   // A-145: sameTurn báo <ns>.hotelChanged
        self.roleKey = {}; self.listData = [{ id: 1 }, { id: 2 }]; self.paginator = { length: 2 };
        self.params = { pageIndex: 3, pageSize: 20, code: 'SEA', type: [0], status: 'true' };
        self.selection = { selected: [{ id: 1 }, { id: 2 }], clear() { this.selected = []; } };
      }
      initStatusChips() { (this as any).calls.push('initStatusChips'); }
      search() { const s = this as any; s.params.pageIndex = 1; s.calls.push('search'); }
      searchPage() { (this as any).calls.push('searchPage'); }
      convertArrayParamsToString(p: any) { return { ...p }; }
      getParamKey(c: any) { return c; }
      setDefaultFind() { const s = this as any; s.params = { pageIndex: 1, pageSize: s.defaultPageSize }; s.calls.push('setDefaultFind'); }
      runBulk(_label: string, ids: number[], apiCall: (ids: number[]) => any) {
        const s = this as any; s.calls.push('runBulk'); s.retry = () => apiCall(ids).subscribe(); apiCall(ids).subscribe();
      }
      confirmBulk(label: string, _data: unknown, apiCall: (ids: number[], note?: string) => any) {
        const s = this as any; const ids = s.selection.selected.map((x: any) => x.id);
        s.accept = () => s.runBulk(label, ids, (rows: number[]) => apiCall(rows, 'ghi chu'));
      }
      bulkDelete() { const s = this as any; s.confirmBulk('xoa', {}, (ids: number[], note?: string) => s.service.batchDelete({ ids, note })); }
      onContextChanged(_change: unknown) {}
    }`,
  '@ui/dialogs/count-confirm/count-confirm.factory': 'export const createGuardedBulkConfirm = () => ({ run: (o: unknown) => (globalThis as any).__advancedNoteWorld.guarded(o) });',
  './advanced-note.service': 'export class AdvancedNoteService {}',
  './edit/advanced-note-edit.component': 'export class AdvancedNoteEditComponent {}',
};

const component = await loadTs(join(DIR, 'advanced-note.component.ts'), { stubs });
const countConfirm = await loadTs(join(CORE_UI, 'dialogs', 'count-confirm', 'count-confirm.ts'));
after(() => { component.cleanup(); countConfirm.cleanup(); });

/** Dựng một màn mới: khách sạn của đơn vị 11, nhật ký lời gọi service, hộp xác nhận do ca điều khiển. */
function screen({ count } = {}) {
  const writes = [];
  const dialogs = [];
  const toasts = [];
  const write = (name) => (arg) => new Observable((sub) => { writes.push([name, arg]); sub.next({ status: true }); sub.complete(); });
  world.roleContext = { currentDepartment: 11 };
  world.service = {
    batchActivate: write('activate'), batchDeactivate: write('deactivate'), batchDelete: write('delete'),
    countReferencesBatch: () => count ?? of({ status: true, data: [{ id: 1, code: 'SEA', name: 'Huong bien', count: 2 }] }),
  };
  const deps = {
    adapter: { mutation: (r) => ({ ok: r?.status === true, message: r?.message }), payload: (r) => r?.data },
    notify: { warn: (c) => toasts.push(c.title) },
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
  const view = new component.mod.AdvancedNoteComponent({});
  return { view, writes, dialogs, toasts };
}

const switchHotel = (view) => { world.roleContext.currentDepartment = 22; view.onContextChanged({ kind: 'account' }); };
const tick = () => new Promise((resolve) => setImmediate(resolve));

test('Đổi khách sạn: bỏ NGAY dòng + lựa chọn + tổng số của khách sạn cũ, dựng lại hàng chip, xoá bộ lọc cũ rồi tải lại', () => {
  const { view } = screen();
  view.calls.length = 0;
  switchHotel(view);
  assert.deepEqual(view.listData, []);
  assert.deepEqual(view.selection.selected, []);
  assert.equal(view.paginator.length, 0);
  assert.deepEqual(view.params, { pageIndex: 1, pageSize: 50 }, 'bộ lọc Mã / Loại / Trạng thái của khách sạn cũ bị xoá, cỡ trang về 50');
  assert.deepEqual(view.calls, ['initStatusChips', 'setDefaultFind'], 'chip dựng lại TRƯỚC lượt tải mới');
});

test('Làm mới tài khoản cùng đơn vị: tải lại TRANG ĐANG XEM, GIỮ bộ lọc, không dựng lại chip; đổi danh mục: không làm gì', () => {
  const { view } = screen();
  view.calls.length = 0;
  view.onContextChanged({ kind: 'catalog', keys: ['x'] });
  assert.deepEqual(view.calls, []);
  view.onContextChanged({ kind: 'account' });
  assert.deepEqual(view.calls, ['searchPage']);
  assert.equal(view.params.code, 'SEA');
  assert.deepEqual(view.params.type, [0]);
  assert.equal(view.listData.length, 2);
});

test('Đổi qua lại hai khách sạn: mỗi lần đơn vị đổi đều xoá bộ lọc (so với đơn vị của lượt TRƯỚC, không so với lúc mở màn)', () => {
  const { view } = screen();
  switchHotel(view);
  view.calls.length = 0;
  world.roleContext.currentDepartment = 11;
  view.onContextChanged({ kind: 'account' });
  assert.deepEqual(view.calls, ['initStatusChips', 'setDefaultFind']);
});

test('Ngừng sử dụng hàng loạt, cùng khách sạn: hiện M6, đồng ý ⇒ ghi đúng một lần', async () => {
  const { view, writes, dialogs } = screen();
  const running = view.bulkDeactivate();
  await tick();
  assert.equal(dialogs.length, 1);
  dialogs[0](true);
  await running;
  assert.deepEqual(writes, [['deactivate', [1, 2]]]);
});

test('Phản hồi đếm về MUỘN sau khi đổi khách sạn: không mở M6, không ghi', async () => {
  const late = new Subject();
  const { view, writes, dialogs } = screen({ count: late });
  const running = view.bulkDeactivate();
  switchHotel(view);
  late.next({ status: true, data: [{ id: 1, code: 'SEA', name: 'Huong bien', count: 2 }] });
  late.complete();
  await tick();
  assert.equal(dialogs.length, 0);   // khẳng định TRƯỚC khi chờ: hộp mà mở thì luồng treo chờ bấm
  await running;
  assert.deepEqual(writes, []);
});

test('Phản hồi đếm muộn báo «không còn tham chiếu» sau khi đổi khách sạn: vẫn KHÔNG ghi', async () => {
  const late = new Subject();
  const { view, writes } = screen({ count: late });
  const running = view.bulkDeactivate();
  switchHotel(view);
  late.next({ status: true, data: [] });
  late.complete();
  await running;
  assert.deepEqual(writes, []);
});

test('Đổi khách sạn trong lúc M6 đang mở rồi bấm Xác nhận: không ghi, không đụng lưới mới', async () => {
  const { view, writes, dialogs } = screen();
  const running = view.bulkDeactivate();
  await tick();
  switchHotel(view);
  view.calls.length = 0;
  dialogs[0](true);
  await running;
  assert.deepEqual(writes, []);
  assert.deepEqual(view.calls, [], 'không runBulk ⇒ không tải lại, không báo kết quả của khách sạn cũ');
});

test('Đặt Sử dụng hàng loạt: «thử lại» sau khi đổi khách sạn không gửi Id cũ; trước khi đổi thì gửi', () => {
  const { view, writes } = screen();
  view.bulkActivate();
  view.retry();
  assert.equal(writes.length, 2);
  switchHotel(view);
  view.retry();
  assert.equal(writes.length, 2);
});

test('A-145 — «thử lại» / đồng ý lô sau khi đổi khách sạn: BÁO advanced-note.hotelChanged (không đóng hộp im lặng), không ghi; còn đúng lượt thì không báo', () => {
  const a = screen();
  a.view.bulkActivate();
  a.view.retry();
  assert.deepEqual(a.view.snacks, [], 'cùng khách sạn ⇒ không báo');
  switchHotel(a.view);
  a.view.retry();
  assert.deepEqual(a.view.snacks, ['advanced-note.hotelChanged']);
  assert.equal(a.writes.length, 2, 'không gửi Id của khách sạn cũ');

  const b = screen();
  b.view.bulkDelete();
  switchHotel(b.view);
  b.view.accept();
  assert.deepEqual(b.view.snacks, ['advanced-note.hotelChanged']);
  assert.deepEqual(b.writes, []);
});

test('A-145 — khoá advanced-note.hotelChanged có thật ở i18n vi + en của module (thiếu ⇒ toast hiện tên khoá)', () => {
  for (const lang of ['vi', 'en']) {
    const dict = JSON.parse(readFileSync(join(DIR, 'i18n', `${lang}.json`), 'utf8'));
    assert.equal(typeof dict['advanced-note']?.hotelChanged, 'string', `advanced-note/i18n/${lang}.json thiếu advanced-note.hotelChanged`);
    assert.ok(dict['advanced-note'].hotelChanged.length > 10);
  }
});

test('Xoá hàng loạt: đồng ý hộp của lõi sau khi đổi khách sạn không gửi gì; cùng khách sạn thì gửi kèm ghi chú', () => {
  const same = screen();
  same.view.bulkDelete();
  same.view.accept();
  assert.deepEqual(same.writes, [['delete', { ids: [1, 2], note: 'ghi chu' }]]);

  const changed = screen();
  changed.view.bulkDelete();
  switchHotel(changed.view);
  changed.view.accept();
  assert.deepEqual(changed.writes, []);
});

test('Giả định của lớp nền giả khớp lõi thật: lượt tải mới huỷ lượt đang bay · «Xóa bộ lọc» đặt lại params · xoá hàng loạt đi qua confirmBulk · ngữ cảnh gọi onContextChanged', () => {
  const base = readFileSync(join(CORE_UI, 'base', 'base-main-module.component.ts'), 'utf8').replace(/\r/g, '');
  assert.match(base, /\n  searchPage\(\): void \{[\s\S]{0,600}?this\._searchSub\?\.unsubscribe\(\);/);
  assert.match(base, /\n  setDefaultFind\(\) \{\n    this\.params = \{ pageIndex: 1, pageSize: this\.defaultPageSize \};[\s\S]{0,120}?this\.searchPage\(\);/);
  assert.match(base, /\n  bulkDelete\(\) \{[\s\S]{0,400}?this\.confirmBulk\(/);
  assert.match(base, /protected confirmBulk\(label: string, dialogData: BatchConfirmData, apiCall: \(ids: any\[\], note\?: string\) => Observable<any>\)/);
  assert.match(base, /this\.onContextChanged\(change\);/);
});

