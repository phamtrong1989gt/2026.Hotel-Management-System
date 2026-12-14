// =============================================================================
// stock-count-screens.test.mjs — HÀNH VI của màn đếm (M3) và màn xem (M5) phiếu kiểm kê: chạy ĐÚNG lớp component + lớp nền ghi + hàm thuần trong node, FormGroup thật;
//   chỉ giả lớp nền hộp của lõi, dịch vụ Kiểm kê (một máy chủ giả có lọc / phân trang / mốc sửa) và các khối giao diện. Lỗi của lượt rà 2026-12-14 (1, 2, 4, 5, 6, 7).
//   Chạy: `node --test scripts/tests/stock-count-screens.test.mjs`.
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { join } from 'node:path';
import { APP } from './_ts-loader.mjs';
import { loadDialogs, rx } from './_catalog-dialog-harness.mjs';

const DIR = process.env.STOCK_COUNT_FE_DIR || join(APP, 'features', 'main', 'stock-count');

const W = '(globalThis as any).__catalogDialogHarness';
const stubs = {
  '@angular/core': `export const Component = () => (t: any) => t; export const Inject = () => () => {}; export const ViewChild = () => () => {}; export const Input = () => () => {}; export const Output = () => () => {};
    export class Injector {} export class DestroyRef {} export class ElementRef {} export const ChangeDetectionStrategy = { Eager: 0 };`,
  '@angular/forms': `export const FormGroup = ${W}.forms.FormGroup; export const FormControl = ${W}.forms.FormControl; export const Validators = ${W}.forms.Validators;`,
  '@angular/material/paginator': 'export class MatPaginator {}',
  '@core/models/app.model': 'export class ControlOptions { constructor(o: any) { Object.assign(this, o); } }',
  '@core/utils/money.util': 'export const formatMoneyVi = (v: number) => String(v);',
  '@core/utils/date.util': 'export const formatDateTime = (v: string) => v;',
  '@core/storage/ns-storage': 'const m = new Map(); export const appSessionStorage = { getItem: (k: string) => m.get(k) ?? null, setItem: (k: string, v: string) => m.set(k, v), removeItem: (k: string) => m.delete(k) };',
  '@ui/advanced-search/g-list-toolbar.component': 'export class GListToolbarComponent {}',
  '@ui/base/base-main-module.component': 'export const pageBtn = (icon: any, name: any, click: any, o: any = {}) => ({ icon, name, click, ...o });',
  '@ui/states': 'export class GEmptyStateComponent {} export class GErrorStateComponent {} export class GSkeletonComponent {}',
  '@ui/dialogs/dialog-save-flow/focus-first-invalid': `export const focusFirstInvalid = async (_el: unknown) => { ${W}.calls.push(['focusFirstInvalid']); };`,
  '@ui/dialogs/unsaved-changes/unsaved-changes.guard': 'export const UNSAVED_CHANGES_DIALOG_ID = "unsaved";',
  '@ui/base/base-dialog-module.component': `export class BaseDialogModuleComponent {
    constructor(_i: any, _s: any, _r: any) {
      const w = ${W}; const s = this as any;
      s.roleContext = w.roleContext; s.service = w.service; s.dialog = w.dialog; s.translate = w.translate; s.fb = w.fb; s.responseAdapter = w.adapter;
      s.cdr = { markForCheck() {}, detectChanges() {} };
      s.gSnack = { warn: (x: any) => w.calls.push(['warn', x.title]), success: (x: any) => w.calls.push(['success', x.title]) };
      s.dialogHeaderActions = [];
    }
    hasRole(_k: unknown) { return true; }
    close(v: unknown) { ${W}.calls.push(['close', v]); }
    openEditDialog() {}
    onContextChanged(_c: any) {}
  }`,
  '../stock-count.service': 'export class StockCountService {}',
  './stock-count.service': 'export class StockCountService {}',
  '../parts/count-lines.component': 'export class StockCountLinesComponent {}',
  '../parts/count-view-lines.component': 'export class StockCountViewLinesComponent {}',
  '../resolve/stock-count-resolve.component': 'export class StockCountResolveComponent {}',
};

let classes; let world; let cleanup;
before(async () => {
  ({ classes, world, cleanup } = await loadDialogs({
    moduleDir: DIR,
    entries: [
      { entry: ['form', 'stock-count-form.component.ts'], className: 'StockCountFormComponent' },
      { entry: ['review-detail', 'stock-count-review-detail.component.ts'], className: 'StockCountReviewDetailComponent' },
      { entry: ['parts', 'count-view-lines.component.ts'], className: 'StockCountViewLinesComponent' },
    ],
    stubs,
  }));
});
after(() => cleanup?.());

const row = (i, over = {}) => ({ id: i, productId: 100 + i, productName: `SP${i}`, countedQuantity: null, note: null, result: 0, resultMessage: null, stockHidden: true, expectedStock: null, stockAtPosting: null, currentStock: null, ...over });
const okRes = (data, extra = {}) => ({ status: true, data, ...extra });

/** Máy chủ giả: lọc «Chưa đếm» / kết quả / chữ tìm TRƯỚC khi phân trang; Lưu nháp ghi vào dòng và đổi mốc. `hold.lines` / `hold.save` = giữ phản hồi lại để test tự nhả. */
function server(n, { status = 0, head = {} } = {}) {
  const s = { lines: Array.from({ length: n }, (_, i) => row(i + 1)), calls: [], hold: {}, pending: [], stamp: 0 };
  const respond = (kind, make) => {
    if (!s.hold[kind]) return rx.of(make());
    const subject = new rx.Subject();
    s.pending.push(() => { subject.next(make()); subject.complete(); });
    return subject;
  };
  const saved = () => okRes({ id: 5, resultCode: 'OK', status, updatedDate: `u${s.stamp}` });
  const command = (name) => (p) => { s.calls.push([name, p]); s.stamp++; return rx.of(saved()); };
  s.headDto = () => ({
    id: 5, status, updatedDate: `u${s.stamp}`, systemDate: '2026-12-14', countDate: '2026-12-14', reason: 'x', warehouseName: 'K', lineCount: s.lines.length,
    missingCountLineCount: s.lines.filter((l) => l.countedQuantity === null).length, pendingLineCount: s.lines.length, doneLineCount: 0, stockChangedLineCount: s.lines.filter((l) => l.result === 3).length,
    thresholdAtSubmit: null, submittedUser: null, resolvedUser: null, ...head,
  });
  s.service = {
    productSearchUrl: 'x',
    detail: () => rx.of(okRes(s.headDto())),
    lines: (q) => {
      s.calls.push(['lines', { ...q }]);
      return respond('lines', () => {
        let set = s.lines;
        if (q.notCounted) set = set.filter((l) => l.countedQuantity === null);
        if (q.result !== undefined) set = set.filter((l) => l.result === q.result);
        if (q.key) set = set.filter((l) => l.productName.includes(q.key));
        const start = (q.pageIndex - 1) * q.pageSize;
        return okRes(set.slice(start, start + q.pageSize).map((l) => ({ ...l })), { total: set.length });
      });
    },
    saveDraft: (p) => {
      s.calls.push(['saveDraft', p]);
      return respond('save', () => { for (const x of p.lines) Object.assign(s.lines.find((l) => l.id === x.lineId), { countedQuantity: x.countedQuantity, note: x.note }); s.stamp++; return saved(); });
    },
    addLine: command('addLine'), addAllLines: command('addAllLines'), refreshStock: command('refreshStock'), removeLine: command('removeLine'), post: command('post'),
  };
  world.service = s.service;
  return s;
}

function prepare(confirm = false) {
  world.calls.length = 0;
  world.roleContext = { currentDepartment: 11, accountInfo: { id: 7 } };
  world.dialog = { getDialogById: () => null, open: () => ({ afterClosed: () => rx.of(confirm) }) };
}
const injector = { get: () => ({ onDestroy() {}, nativeElement: {} }) };
const data = { dto: { id: 5 }, modulePrefix: 'stock-count', roleKey: { Edit: 'e', Post: 'p', Delete: 'd' } };

function openCount(srv) {
  world.service = srv.service;
  const c = new classes.StockCountFormComponent({}, data, injector);
  c.ngOnInit();
  assert.equal(c.loadState, 'ready');
  return c;
}
const type = (c, id, value) => c.linesForm.controls[`c${id}`].setValue(value);
const sent = (srv, name) => srv.calls.filter((x) => x[0] === name);
const flush = async () => { for (let i = 0; i < 20; i++) await null; };

test('lỗi 1: sau Lưu nháp, sửa tiếp số đếm KHÔNG làm mất ghi chú đã lưu', async () => {
  prepare();
  const srv = server(1);
  const c = openCount(srv);
  type(c, 1, 5);
  c.setNote({ line: c.lines[0], value: 'tủ 101' });
  assert.equal(await c.saveDraft(false), true);
  type(c, 1, 6);
  assert.equal(await c.saveDraft(false), true);
  assert.deepEqual(sent(srv, 'saveDraft').at(-1)[1].lines, [{ lineId: 1, countedQuantity: 6, note: 'tủ 101' }]);
  assert.equal(srv.lines[0].note, 'tủ 101');
});

test('lỗi 1: bấm Ghi phiếu (lưu ngầm), huỷ xác nhận, sửa tiếp ⇒ ghi chú vẫn đi cùng', async () => {
  prepare(false);
  const srv = server(1);
  const c = openCount(srv);
  type(c, 1, 5);
  c.setNote({ line: c.lines[0], value: 'kệ trên' });
  await c.post();
  assert.equal(sent(srv, 'post').length, 0, 'đã huỷ xác nhận');
  type(c, 1, 4);
  await c.post();
  assert.deepEqual(sent(srv, 'saveDraft').at(-1)[1].lines, [{ lineId: 1, countedQuantity: 4, note: 'kệ trên' }]);
});

for (const [n, first, count] of [[60, 51, 10], [120, 51, 50]]) {
  test(`lỗi 2: lọc «Chưa đếm», ${n} dòng, đếm đủ trang 1 rồi bấm trang sau ⇒ thấy dòng ${first} trở đi, không rỗng, không nhảy cóc`, async () => {
    prepare();
    const srv = server(n);
    const c = openCount(srv);
    await c.selectChip({ key: 'missing' });
    for (let i = 1; i <= 50; i++) type(c, i, 1);
    await c.changePage({ pageIndex: 1, pageSize: 50 });
    assert.equal(c.lines.length, count);
    assert.equal(c.lines[0].id, first);
    assert.equal(c.linePage, 1);
  });
}

test('lỗi 2: trang đang xem vượt trang cuối (màn đếm) ⇒ lùi về trang cuối và nạp lại', async () => {
  prepare();
  const srv = server(60);
  const c = openCount(srv);
  await c.changePage({ pageIndex: 1, pageSize: 50 });
  assert.equal(c.lines.length, 10);
  srv.lines.splice(50);
  c.reload();
  await flush();
  assert.equal(c.linePage, 1);
  assert.equal(c.lines.length, 50);
});

test('lỗi 2: màn xem — trang vượt cuối cũng lùi về trang cuối', async () => {
  prepare();
  const srv = server(60, { status: 1 });
  const c = new classes.StockCountReviewDetailComponent({}, data, injector);
  c.ngOnInit();
  c.changePage({ pageIndex: 1, pageSize: 50 });
  assert.equal(c.lines.length, 10);
  srv.lines.splice(20);
  c.reload();
  await flush();
  assert.equal(c.linePage, 1);
  assert.equal(c.lines.length, 20);
});

test('lỗi 4: màn xem có chip «Tồn đã đổi» khi phiếu còn dòng tồn đã đổi và lọc bằng tham số Result', () => {
  prepare();
  const srv = server(3, { status: 1 });
  srv.lines[1].result = 3;
  const c = new classes.StockCountReviewDetailComponent({}, data, injector);
  c.ngOnInit();
  const chip = c.chips.find((x) => x.key === 'changed');
  assert.equal(chip?.count, 1);
  c.selectChip(chip);
  assert.equal(sent(srv, 'lines').at(-1)[1].result, 3);
  assert.deepEqual(c.lines.map((l) => l.id), [2]);
});

test('lỗi 4: cột Kết quả ở màn xem hiện khi có dòng đã xử lý hoặc có câu kết quả; phiếu chưa xử lý dòng nào thì không', () => {
  const has = (status, lines, processed = false) => {
    const t = new classes.StockCountViewLinesComponent();
    t.status = status;
    t.processed = processed;
    t.lines = lines;
    t.ngOnChanges();
    return t.columns.some((x) => x.key === 'result');
  };
  for (const status of [1, 3]) {
    assert.equal(has(status, [row(1), row(2)]), false, `trạng thái ${status}: chưa dòng nào`);
    assert.equal(has(status, [row(1), row(2, { result: 3 })]), true);
    assert.equal(has(status, [row(1, { resultMessage: 'Lệch vượt giới hạn một dòng kho.' })]), true);
    assert.equal(has(status, [row(1)], true), true, 'trang này toàn «Chưa ghi» nhưng phiếu đã có dòng được xử lý');
  }
  assert.equal(has(2, [row(1)]), true, 'phiếu Đã ghi luôn có cột');
});

test('lỗi 5: còn ô số đếm sai thì Thêm sản phẩm / Thêm mọi / Lấy lại tồn chỉ ra ô lỗi kèm câu báo, không im lặng', async () => {
  for (const run of [(c) => c.addProduct(9), (c) => c.addAll(), (c) => c.refreshStock()]) {
    prepare();
    const srv = server(3);
    const c = openCount(srv);
    type(c, 1, 10000000);
    await run(c);
    assert.equal(srv.calls.filter((x) => ['addLine', 'addAllLines', 'refreshStock'].includes(x[0])).length, 0);
    assert.ok(world.calls.some((x) => x[0] === 'warn' && x[1] === 'stock-count.form.fixInvalid'), 'có câu báo');
    assert.ok(world.calls.some((x) => x[0] === 'focusFirstInvalid'), 'chỉ ra ô lỗi');
  }
});

test('lỗi 5: bỏ CHÍNH dòng đang sai thì bỏ được; bỏ dòng khác khi còn ô sai thì báo', async () => {
  prepare(true);
  const srv = server(3);
  const c = openCount(srv);
  type(c, 1, 10000000);
  await c.removeLine(c.lines[1]);
  assert.equal(sent(srv, 'removeLine').length, 0);
  assert.ok(world.calls.some((x) => x[0] === 'warn' && x[1] === 'stock-count.form.fixInvalid'));
  await c.removeLine(c.lines[0]);
  assert.equal(sent(srv, 'removeLine').length, 1);
  assert.equal(sent(srv, 'removeLine')[0][1].lineId, 1);
});

test('lỗi 6: gõ ô tìm trong lúc đang lưu ngầm không mất chữ gõ sau; chỉ gửi MỘT lệnh lưu', async () => {
  prepare();
  const srv = server(3);
  const c = openCount(srv);
  type(c, 1, 2);
  srv.hold.save = true;
  const a = c.applySearch('S');
  await flush();
  const b = c.applySearch('SP2');
  await flush();
  srv.pending.splice(0).forEach((release) => release());
  await Promise.all([a, b]);
  assert.equal(sent(srv, 'saveDraft').length, 1);
  assert.equal(c.search, 'SP2');
  assert.equal(sent(srv, 'lines').at(-1)[1].key, 'SP2');
  assert.deepEqual(c.lines.map((l) => l.id), [2]);
});

test('lỗi 7: đang nạp trang mới thì vùng bảng bị khoá; nạp lại (sau lệnh) chen ngang không làm kẹt lượt đổi lọc kế tiếp', async () => {
  prepare();
  const srv = server(60);
  const c = openCount(srv);
  srv.hold.lines = true;
  const move = c.changePage({ pageIndex: 1, pageSize: 50 });
  await flush();
  assert.equal(c.linesLocked, true);
  srv.pending.splice(0).forEach((release) => release());
  await move;
  assert.equal(c.linesLocked, false);

  const first = c.changePage({ pageIndex: 0, pageSize: 50 });
  await flush();
  srv.hold.lines = false;
  c.reload();                       // huỷ lượt đọc dòng đang bay
  await first;                      // không được treo
  await c.selectChip({ key: 'missing' });
  assert.equal(c.filter, 'missing');
  assert.equal(c.linesLocked, false);
});
