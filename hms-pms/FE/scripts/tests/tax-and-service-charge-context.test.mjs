// =============================================================================
// tax-and-service-charge-context.test.mjs — HÀNH VI của màn Mức thuế phí khi KHÁCH SẠN ĐỔI lúc màn / hộp đang mở (A-140 C7, A-145 — dev chốt 2026-12-03; khuôn Floor / BookingStatus):
//   Lưới: CHỈ phản ứng khi khách sạn THẬT SỰ đổi (`!sameHotel`) — bỏ dòng / lựa chọn / tổng số của khách sạn cũ, dựng lại chip, xoá bộ lọc rồi tải lại; làm mới tài khoản cùng khách sạn ⇒ không làm gì;
//         lệnh hàng loạt bắt đầu ở lượt cũ («Thử lại» của bảng kết quả, đồng ý hộp xác nhận Xoá) KHÔNG gửi, báo `tax-and-service-charge.hotelChanged`.
//   Hộp Sửa: đơn vị khác lúc mở ⇒ Lưu / Xoá không gửi; phản hồi Edit về SAU khi đổi khách sạn (kể cả ERR-STATE) ⇒ KHÔNG nạp lại GetById của khách sạn cũ.
// Chạy ĐÚNG lớp `TaxAndServiceChargeComponent` / `TaxAndServiceChargeEditComponent` (transpileModule trên BẢN SAO tạm chỉ bỏ decorator tham số `@Inject(MAT_DIALOG_DATA)`) với lớp nền / service GIẢ.
// Giới hạn nói thẳng: lớp nền là bản giả mô phỏng các hàm màn gọi (search · setDefaultFind · initStatusChips · runBulk · confirmBulk · initFormWithDto); KHÔNG dựng Angular, CHƯA xem trình duyệt.
// Đột biến thử trên BẢN SAO: đặt `TAX_CTX_FEATURES` trỏ tới bản sao thư mục `features` đã bị phá (vd bỏ `sameTurn(turn, …)` ở bulkActivate, bỏ `if (this.hotelChanged) return res;`).
// =============================================================================

import test, { after } from 'node:test';
import assert from 'node:assert/strict';
import { cpSync, mkdtempSync, readFileSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { createRequire } from 'node:module';
import { APP, ROOT, loadTs } from './_ts-loader.mjs';

const FEATURES = process.env.TAX_CTX_FEATURES || join(APP, 'features');
const rx = createRequire(join(ROOT, 'package.json'))('rxjs');

const TMP = mkdtempSync(join(tmpdir(), 'tax-ctx-'));
cpSync(join(FEATURES, 'shared'), join(TMP, 'shared'), { recursive: true });
cpSync(join(FEATURES, 'main', 'tax-and-service-charge'), join(TMP, 'main', 'tax-and-service-charge'), { recursive: true });
const EDIT_FILE = join(TMP, 'main', 'tax-and-service-charge', 'edit', 'tax-and-service-charge-edit.component.ts');
writeFileSync(EDIT_FILE, readFileSync(EDIT_FILE, 'utf8').replace(/@Inject\(MAT_DIALOG_DATA\)\s*/g, ''));

const world = { calls: [] };
globalThis.__taxCtxWorld = world;

const rxStub = `import { createRequire } from 'node:module';
  const rx = createRequire(${JSON.stringify(join(ROOT, 'package.json'))})('rxjs');
  export const EMPTY = rx.EMPTY; export const Observable = rx.Observable; export const firstValueFrom = rx.firstValueFrom;`;

const passthrough = ['col', 'colSelect', 'colStt', 'colAction', 'addBtn', 'exportBtn', 'importBtn', 'editRow', 'bulkBtn', 'deleteBulk', 'exportSelectedBulk',
  'cellName', 'cellCategory', 'cellStatus', 'cellBoolPillPreset', 'cellCreatedDate', 'cellUpdatedDate', 'findSelect', 'findBool'];

const listStubs = {
  '@angular/core': 'export const Component = () => (target: any) => target; export const ChangeDetectionStrategy = { Eager: 0 }; export class Injector {}',
  rxjs: rxStub,
  '@ui/shared.module': 'export class SharedModule {}',
  '@ui/states': 'export class GEmptyStateComponent {}',
  '@ui/base/base-main-module.component': `${passthrough.map((n) => `export const ${n} = (..._a: any[]) => ({});`).join('\n')}
    export class BaseMainModuleComponent {
      constructor() {
        const w = (globalThis as any).__taxCtxWorld; const s = this as any;
        s.calls = []; s.roleContext = w.roleContext; s.service = w.service; s.translate = { instant: (k: string) => k };
        s.gSnack = { warn: (x: any) => w.calls.push(['toast', x.title]) };
        s.roleKey = {}; s.listData = [{ id: 1 }, { id: 2 }]; s.paginator = { length: 2 };
        s.params = { pageIndex: 3, pageSize: 20, type: [0], status: 'true' };
        s.selection = { selected: [{ id: 1 }, { id: 2 }], clear() { this.selected = []; } };
      }
      initStatusChips() { (this as any).calls.push('initStatusChips'); }
      search() { (this as any).calls.push('search'); }
      setDefaultFind() { const s = this as any; s.params = { pageIndex: 1, pageSize: s.defaultPageSize }; s.calls.push('setDefaultFind'); }
      runBulk(_label: string, ids: number[], apiCall: (ids: number[]) => any) {
        const s = this as any; s.calls.push('runBulk'); s.retry = () => apiCall(ids).subscribe(); apiCall(ids).subscribe();
      }
      confirmBulk(label: string, _data: unknown, apiCall: (ids: number[], note?: string) => any) {
        const s = this as any; const ids = s.selection.selected.map((x: any) => x.id);
        s.accept = () => s.runBulk(label, ids, (rows: number[]) => apiCall(rows));
      }
      bulkDelete() { const s = this as any; s.confirmBulk('xoa', {}, (ids: number[]) => s.service.batchDelete(ids)); }
      onContextChanged(_change: unknown) {}
    }`,
  './tax-and-service-charge.service': 'export class TaxAndServiceChargeService {}',
  './edit/tax-and-service-charge-edit.component': 'export class TaxAndServiceChargeEditComponent {}',
};

const editStubs = {
  '@angular/core': 'export const Component = () => (target: any) => target; export const Inject = () => () => {}; export class Injector {} export class DestroyRef {} export const inject = (_t: any) => ({}); export const ChangeDetectionStrategy = { Eager: 0 };',
  '@angular/core/rxjs-interop': 'export const takeUntilDestroyed = (_d?: any) => (s: any) => s;',
  '@angular/material/dialog': 'export class MatDialogRef {} export const MAT_DIALOG_DATA = "MAT_DIALOG_DATA";',
  '@angular/forms': 'export const Validators = { required: () => null };',
  rxjs: rxStub,
  '@ui/shared.module': 'export class SharedModule {}',
  '@ui/base/base-dialog-module.component': `export class BaseDialogModuleComponent {
      constructor(_i: any, _s: any, _r: any) {
        const w = (globalThis as any).__taxCtxWorld; const s = this as any;
        s.roleContext = w.roleContext; s.service = w.service; s.translate = { instant: (k: string) => k };
        const control = (n: string) => ({ value: w.formValue[n], dirty: false, disabled: false, enabled: true, valueChanges: { pipe: () => ({ subscribe: () => ({}) }) },
          setValue() {}, disable() {}, enable() {}, markAsUntouched() {} });
        s.fb = { group: () => ({ valid: true, getRawValue: () => ({ ...w.formValue }), get: (n: string) => control(n) }) };
        s.responseAdapter = { mutation: (r: any) => ({ ok: r?.status === true, field: r?.field, message: r?.message }), payload: (r: any) => r?.data };
        s.gSnack = { warn: (x: any) => w.calls.push(['toast', x.title]) };
        s.cdr = { markForCheck() {} };
      }
      errorResult(message: string) { return { status: false, message }; }
      initFormWithDto(..._a: any[]) { (globalThis as any).__taxCtxWorld.calls.push(['reload']); }
      onContextChanged(_c: any) {}
      updateControlOptionsValueByName(..._a: any[]) {}
    }`,
  '../tax-and-service-charge.service': 'export class TaxAndServiceChargeService {}',
};

const list = await loadTs(join(TMP, 'main', 'tax-and-service-charge', 'tax-and-service-charge.component.ts'), { stubs: listStubs });
const edit = await loadTs(EDIT_FILE, { stubs: editStubs });
after(() => { list.cleanup(); edit.cleanup(); rmSync(TMP, { recursive: true, force: true }); });

// ── LƯỚI ─────────────────────────────────────────────────────────────────────

/** Dựng màn danh sách ở đơn vị 11; nhật ký lời gọi ghi hàng loạt. */
function screen() {
  world.calls = [];
  const writes = [];
  const write = (name) => (ids) => new rx.Observable((sub) => { writes.push([name, ids]); sub.next({ status: true }); sub.complete(); });
  world.roleContext = { currentDepartment: 11 };
  world.service = { batchActivate: write('activate'), batchDeactivate: write('deactivate'), batchDelete: write('delete') };
  const view = new list.mod.TaxAndServiceChargeComponent({});
  view.calls.length = 0;
  return { view, writes };
}
const switchHotel = (view, department = 22) => { world.roleContext.currentDepartment = department; view.onContextChanged({ kind: 'account' }); };

test('Lưới — đổi khách sạn: bỏ NGAY dòng + lựa chọn + tổng số của khách sạn cũ, dựng lại chip, xoá bộ lọc rồi tải lại', () => {
  const { view } = screen();
  switchHotel(view);
  assert.deepEqual(view.listData, []);
  assert.deepEqual(view.selection.selected, []);
  assert.equal(view.paginator.length, 0);
  assert.deepEqual(view.params, { pageIndex: 1, pageSize: 50 }, 'bộ lọc Loại / Trạng thái của khách sạn cũ bị xoá, cỡ trang về 50');
  assert.deepEqual(view.calls, ['initStatusChips', 'setDefaultFind'], 'chip dựng lại TRƯỚC lượt tải mới');
});

test('Lưới — làm mới tài khoản CÙNG khách sạn / đổi danh mục: KHÔNG làm gì (A-145: chỉ phản ứng khi khách sạn thật sự đổi)', () => {
  const { view } = screen();
  view.onContextChanged({ kind: 'account' });
  view.onContextChanged({ kind: 'catalog', keys: ['x'] });
  assert.deepEqual(view.calls, []);
  assert.equal(view.listData.length, 2);
  assert.deepEqual(view.params.type, [0], 'giữ bộ lọc');
});

test('Lưới — đổi qua lại: so với đơn vị của lượt TRƯỚC (không so với lúc mở màn)', () => {
  const { view } = screen();
  switchHotel(view, 22);
  view.calls.length = 0;
  switchHotel(view, 11);
  assert.deepEqual(view.calls, ['initStatusChips', 'setDefaultFind']);
});

test('Lưới — Đặt Sử dụng / Ngừng sử dụng cùng khách sạn: gửi đúng một lần mỗi lệnh', () => {
  const { view, writes } = screen();
  view.bulkActivate();
  view.selection.selected = [{ id: 1 }, { id: 2 }];
  view.bulkDeactivate();
  assert.deepEqual(writes, [['activate', [1, 2]], ['deactivate', [1, 2]]]);
});

test('Lưới — «Thử lại» của lô Đặt Sử dụng / Ngừng sử dụng SAU khi đổi khách sạn: KHÔNG gửi Id của khách sạn cũ, báo hotelChanged', () => {
  for (const action of ['bulkActivate', 'bulkDeactivate']) {
    const { view, writes } = screen();
    view[action]();
    writes.length = 0;
    switchHotel(view);
    view.retry();
    assert.deepEqual(writes, [], action);
    assert.ok(world.calls.some(([k, t]) => k === 'toast' && t === 'tax-and-service-charge.hotelChanged'), action);
  }
});

test('Lưới — Xoá hàng loạt: đồng ý hộp xác nhận SAU khi đổi khách sạn ⇒ KHÔNG xoá; cùng khách sạn ⇒ xoá', () => {
  const late = screen();
  late.view.bulkDelete();
  switchHotel(late.view);
  late.view.accept();
  assert.deepEqual(late.writes, []);

  const same = screen();
  same.view.bulkDelete();
  same.view.accept();
  assert.deepEqual(same.writes, [['delete', [1, 2]]]);
});

// ── HỘP SỬA ──────────────────────────────────────────────────────────────────

const DTO = { id: 5, type: 1, percentage: 7.5, status: true, isHotelDefault: false, createdDate: '2026-11-01T08:00:00', updatedDate: '2026-12-01T09:00:01.7654321' };

/** Dựng hộp Sửa ở đơn vị 11; phản hồi Edit do ca điều khiển (Observable). */
function dialog({ editReply } = {}) {
  world.calls = [];
  world.formValue = { id: 5, type: 1, percentage: 7.5, status: true };
  world.roleContext = { currentDepartment: 11 };
  const sent = [];
  world.service = {
    edit: (p) => { sent.push(['edit', p]); return editReply ?? rx.of({ status: true, data: { ...DTO } }); },
    create: (p) => { sent.push(['create', p]); return rx.of({ status: true, data: { id: 9 } }); },
    delete: (id) => { sent.push(['delete', id]); return rx.of({ status: true }); },
  };
  const c = new edit.mod.TaxAndServiceChargeEditComponent({}, { dto: { ...DTO }, command: { id: 5 }, roleKey: {} }, {});
  world.calls = [];
  return { c, sent };
}

test('Hộp — cùng khách sạn: Lưu gửi Edit kèm mốc; làm mới tài khoản cùng đơn vị KHÔNG chặn', async () => {
  const { c, sent } = dialog();
  c.onContextChanged({ kind: 'account' });
  assert.equal(c.hotelChanged, false);
  const out = await c.saveApi(true);
  assert.equal(out.status, true);
  assert.equal(sent[0][0], 'edit');
  assert.equal(sent[0][1].expectedUpdatedDate, DTO.updatedDate);
});

test('Hộp — đổi khách sạn khi hộp đang mở: Lưu (Sửa lẫn Thêm) / Xoá bị chặn, KHÔNG gửi lệnh nào, báo hotelChanged', async () => {
  const { c, sent } = dialog();
  switchHotel(c);
  assert.equal(c.hotelChanged, true);
  assert.deepEqual(await c.saveApi(true), { status: false, message: 'tax-and-service-charge.hotelChanged' });
  assert.deepEqual(await c.saveApi(false), { status: false, message: 'tax-and-service-charge.hotelChanged' });
  let done = 'chua-goi';
  c.deleteApi((r) => { done = r; });
  assert.equal(done, null, 'nhả nút Xoá của footer');
  assert.deepEqual(sent, []);
  assert.ok(world.calls.some(([k, t]) => k === 'toast' && t === 'tax-and-service-charge.hotelChanged'));
});

test('Hộp — phản hồi ERR-STATE về SAU khi đổi khách sạn: KHÔNG nạp lại GetById của khách sạn cũ, trả nguyên phong bì; cùng khách sạn ⇒ nạp lại', async () => {
  const stale = { status: false, field: 'ExpectedUpdatedDate', message: 'Dữ liệu đã được người khác thay đổi — hãy tải lại rồi làm lại' };
  const reply = new rx.Subject();
  const { c } = dialog({ editReply: reply });
  const pending = c.saveApi(true);
  switchHotel(c);
  reply.next(stale);
  reply.complete();
  assert.deepEqual(await pending, stale);
  assert.deepEqual(world.calls.filter(([k]) => k === 'reload'), [], 'không GetById sau khi đổi khách sạn');

  const same = dialog({ editReply: rx.of(stale) });
  assert.deepEqual(await same.c.saveApi(true), stale);
  assert.deepEqual(world.calls.filter(([k]) => k === 'reload'), [['reload']], 'cùng khách sạn ⇒ ERR-STATE nạp lại bản mới nhất');
});

test('i18n: vi / en có khoá tax-and-service-charge.hotelChanged', () => {
  for (const lang of ['vi', 'en']) {
    const j = JSON.parse(readFileSync(join(FEATURES, 'main', 'tax-and-service-charge', 'i18n', `${lang}.json`), 'utf8'));
    assert.equal(typeof j['tax-and-service-charge'].hotelChanged, 'string', lang);
  }
});
