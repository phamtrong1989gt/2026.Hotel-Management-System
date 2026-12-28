// =============================================================================
// shift-definition-context.test.mjs — HÀNH VI của «Danh mục ca» (#25) khi ĐỔI KHÁCH SẠN lúc màn / hộp đang mở (A-140 C7 / A-145 — review toàn bộ danh mục 2026-12-03, lô 5; khuôn zone-floor-context + warehouse-context):
//   LƯỚI — chạy ĐÚNG lớp `ShiftDefinitionComponent` (transpileModule) với lớp nền / service / MatDialog GIẢ:
//     khách sạn THẬT SỰ đổi ⇒ bỏ dòng + tổng số + ý định Ngừng / Dùng lại, dựng lại chip, xoá bộ lọc, tải lại; cùng đơn vị / sự kiện khác ⇒ KHÔNG làm gì;
//     hộp Nhập Excel mở ở lượt cũ ⇒ kiểm thử lẫn nhập thật KHÔNG gọi máy chủ, trả câu `shift-definition.hotelChanged`, đóng hộp không nạp lại; kết quả Ngừng dùng về sau khi đổi ⇒ không báo / không nạp lại.
//   HỘP — chạy ĐÚNG lớp `ShiftDefinitionEditComponent` trên BẢN SAO tạm (chỉ bỏ decorator tham số `@Inject(MAT_DIALOG_DATA)`): khách sạn đổi ⇒ Thêm / Sửa không gửi;
//     đổi trong lúc hỏi M3 (sau await) ⇒ không gửi Edit; ERR-STATE về sau khi đổi ⇒ không nạp lại ca của khách sạn cũ; Thứ tự điền sẵn về sau khi đổi ⇒ không điền; làm mới cùng đơn vị ⇒ không chặn.
//   Giới hạn nói thẳng: lớp nền là bản giả (search · setDefaultFind · initStatusChips · refuseWrite / writeStamp / writeRefused · errorResult · initFormWithDto); KHÔNG dựng DOM / gọi BE.
//   Đột biến thử trên BẢN SAO: đặt `SHIFT_DEFINITION_CONTEXT_DIR` trỏ tới bản sao thư mục module đã bị phá (lessons #3).
//   Chạy: `node --test scripts/tests/shift-definition-context.test.mjs`.
// =============================================================================

import test, { after } from 'node:test';
import assert from 'node:assert/strict';
import { cpSync, mkdtempSync, readFileSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { createRequire } from 'node:module';
import { APP, ROOT, loadTs } from './_ts-loader.mjs';

const DIR = process.env.SHIFT_DEFINITION_CONTEXT_DIR || join(APP, 'features', 'main', 'shift-definition');
const rx = createRequire(join(ROOT, 'package.json'))('rxjs');

const world = { calls: [] };
globalThis.__shiftDefinitionContextWorld = world;

const RXJS_STUB = `import { createRequire } from 'node:module';
  const rx = createRequire(${JSON.stringify(join(ROOT, 'package.json'))})('rxjs');
  export const firstValueFrom = rx.firstValueFrom; export const of = rx.of;`;

// Bản sao tạm: thư mục module + features/shared (đường import tương đối giữ nguyên); hộp bỏ decorator tham số (transpileModule không hỗ trợ).
const TMP = mkdtempSync(join(tmpdir(), 'shift-definition-context-'));
cpSync(join(APP, 'features', 'shared'), join(TMP, 'shared'), { recursive: true });
cpSync(DIR, join(TMP, 'main', 'shift-definition'), { recursive: true });
const listFile = join(TMP, 'main', 'shift-definition', 'shift-definition.component.ts');
const editFile = join(TMP, 'main', 'shift-definition', 'edit', 'shift-definition-edit.component.ts');
writeFileSync(editFile, readFileSync(editFile, 'utf8').replace(/@Inject\(MAT_DIALOG_DATA\)\s*/g, ''));

// ── LƯỚI ─────────────────────────────────────────────────────────────────────
const passthrough = ['col', 'colStt', 'colAction', 'pageBtn', 'exportBtn', 'importBtn', 'editRow', 'rowBtn',
  'cellName', 'cellText', 'cellBoolText', 'cellBoolPill', 'cellBoolPillPreset', 'cellCreatedDate', 'cellUpdatedDate', 'findText', 'findBool'];

const list = await loadTs(listFile, {
  stubs: {
    '@angular/core': 'export const Component = () => (target: any) => target; export class Injector {} export const ChangeDetectionStrategy = { Eager: 0 };',
    rxjs: RXJS_STUB,
    '@ui/shared.module': 'export class SharedModule {}',
    '@ui/states': 'export class GEmptyStateComponent {}',
    '@ui/status-chips': 'export const StatusOption = null;',
    '@ui/dialogs/import-dialog/import-dialog.component': 'export class GImportDialogComponent {}',
    '@ui/dialogs/confirmation/confirmation.component': 'export class ConfirmationDialogComponent {}',
    '@ui/base/base-main-module.component': `${passthrough.map((n) => `export const ${n} = (..._a: any[]) => ({});`).join('\n')}
      export class BaseMainModuleComponent {
        constructor(_i: any, _s: any) {
          const w = (globalThis as any).__shiftDefinitionContextWorld; const s = this as any;
          s.roleContext = w.roleContext; s.service = w.service; s.translate = { instant: (k: string, p?: any) => (p && k.includes('confirmDeactivate') ? k + "|" + JSON.stringify(p) : k) };
          s.gSnack = { success: (x: any) => w.calls.push(['success', x.title]), warn: (x: any) => w.calls.push(['warn', x.title]) };
          s.dialog = { open: (_c: any, cfg: any) => { w.dialogData = cfg.data; return { afterClosed: () => w.dialogClosed }; } };
          s.listData = [{ id: 1 }, { id: 2 }]; s.paginator = { length: 2 }; s.params = { pageIndex: 3, name: 'Ca' };
          s.roleKey = {}; s.modulePrefix = 'shift-definition';
        }
        initStatusChips() { (globalThis as any).__shiftDefinitionContextWorld.calls.push(['initStatusChips']); }
        search() { (globalThis as any).__shiftDefinitionContextWorld.calls.push(['search']); }
        setDefaultFind() { (this as any).params = { pageIndex: 1 }; (globalThis as any).__shiftDefinitionContextWorld.calls.push(['setDefaultFind']); }
        searchPage() { (globalThis as any).__shiftDefinitionContextWorld.calls.push(['searchPage']); }
        refuseWrite() { return false; }
        writeStamp() { return ''; }
        writeRefused() { return false; }
        initGetRoleKey() {}
        hasRole() { return true; }
        afterLoadData() {}
        onContextChanged(_c: any) {}
      }`,
    './shift-definition.service': 'export class ShiftDefinitionService {}',
    './edit/shift-definition-edit.component': 'export class ShiftDefinitionEditComponent {}',
  },
});

/** Dựng màn danh sách ở đơn vị 11; `service` GIẢ ghi lại lời gọi. */
function page() {
  world.calls = [];
  world.roleContext = { currentDepartment: 11 };
  world.dialogClosed = new rx.Subject();
  world.service = {
    importExcel: (_f, dryRun) => { world.calls.push(['importExcel', dryRun]); return rx.of({ status: true }); },
    importTemplate: () => rx.of(null),
    deactivateShiftDefinition: (p) => { world.calls.push(['deactivate', p.id]); return world.toggleReply ?? rx.of({ status: true, data: { resultCode: 'OK' } }); },
    reactivateShiftDefinition: (p) => { world.calls.push(['reactivate', p.id]); return rx.of({ status: true, data: { resultCode: 'OK' } }); },
  };
  world.toggleReply = null;
  const c = new list.mod.ShiftDefinitionComponent({});
  world.calls = [];   // bỏ initStatusChips của constructor
  return c;
}

const kinds = (only) => world.calls.filter((x) => !only || only.includes(x[0])).map((x) => x[0]);

test('Lưới — làm mới tài khoản CÙNG đơn vị / sự kiện danh mục: KHÔNG làm gì (chỉ phản ứng khi khách sạn thật sự đổi)', () => {
  const c = page();
  c.onContextChanged({ kind: 'account' });
  c.onContextChanged({ kind: 'catalog' });
  world.roleContext.currentDepartment = 12;
  c.onContextChanged({ kind: 'catalog' });
  assert.deepEqual(world.calls, []);
  assert.equal(c.listData.length, 2);
});

test('Lưới — khách sạn đổi: bỏ NGAY dòng + tổng số + ý định Ngừng / Dùng lại, dựng lại chip, xoá bộ lọc rồi tải lại', () => {
  const c = page();
  c.intents.set('1|x|false', 'REQ-OLD');
  world.roleContext.currentDepartment = 12;
  c.onContextChanged({ kind: 'account' });
  assert.deepEqual(kinds(), ['initStatusChips', 'setDefaultFind']);
  assert.deepEqual([c.listData.length, c.paginator.length, c.intents.size, c.params.name], [0, 0, 0, undefined]);
  world.calls = [];
  c.onContextChanged({ kind: 'account' });   // cùng đơn vị MỚI ⇒ không làm lại
  assert.deepEqual(world.calls, []);
});

test('Hộp Nhập Excel — đối chứng: cùng khách sạn ⇒ kiểm thử và nhập thật đều gọi máy chủ; nhập xong nạp lại lưới', async () => {
  const c = page();
  c.openImportDialog();
  await rx.firstValueFrom(world.dialogData.import({}, true));
  await rx.firstValueFrom(world.dialogData.import({}, false));
  assert.deepEqual(world.calls, [['importExcel', true], ['importExcel', false]]);
  world.dialogClosed.next({ imported: 2 });
  assert.deepEqual(kinds(['searchPage']), ['searchPage']);
});

test('Hộp Nhập Excel — khách sạn đổi khi hộp đang mở: kiểm thử lẫn nhập thật KHÔNG gọi máy chủ, hộp nhận câu hotelChanged; đóng hộp không nạp lại lần hai', async () => {
  const c = page();
  c.openImportDialog();
  world.roleContext.currentDepartment = 12;
  c.onContextChanged({ kind: 'account' });
  world.calls = [];
  for (const dryRun of [true, false]) {
    const res = await rx.firstValueFrom(world.dialogData.import({}, dryRun));
    assert.deepEqual(res, { status: false, message: 'shift-definition.hotelChanged' });
  }
  assert.deepEqual(kinds(['importExcel']), []);
  world.dialogClosed.next({ imported: 1 });
  assert.deepEqual(kinds(['searchPage']), [], 'lưới đã tự tải khách sạn mới');
});

test('Ngừng dùng — phản hồi về SAU khi đổi khách sạn: không báo theo ca cũ, không nạp lại lần hai; đối chứng cùng khách sạn thì báo + nạp lại', async () => {
  const c = page();
  await c.toggleActive({ id: 1, name: 'Ca A', isActive: true, updatedDate: '2026-01-01T00:00:00' }, false);
  assert.deepEqual(kinds(['success', 'searchPage']), ['success', 'searchPage']);

  const late = page();
  const reply = new rx.Subject();
  world.toggleReply = reply;
  const running = late.toggleActive({ id: 1, name: 'Ca A', isActive: true, updatedDate: '2026-01-01T00:00:00' }, false);
  world.roleContext.currentDepartment = 12;
  late.onContextChanged({ kind: 'account' });
  world.calls = [];
  reply.next({ status: true, data: { resultCode: 'OK' } });
  reply.complete();
  await running;
  assert.deepEqual(world.calls, []);
});

const NEED = { status: false, field: 'ConfirmUsed', message: 'm', data: { resultCode: 'USED_CONFIRM_REQUIRED', openShiftCount: 2 } };
const ROW = { id: 1, name: 'Ca A', isActive: true, updatedDate: '2026-01-01T00:00:00' };

/** Màn có máy chủ GIẢ đòi xác nhận khi thiếu `confirmUsed`; ghi lại mọi payload đã gửi. */
function pageNeedConfirm(answer) {
  const c = page();
  const sent = [];
  world.service.deactivateShiftDefinition = (p) => { sent.push(p); return rx.of(p.confirmUsed ? { status: true, data: { resultCode: 'OK' } } : NEED); };
  world.dialogData = null;
  world.dialogClosed = answer;
  return { c, sent };
}

test('Ngừng dùng ca còn ca làm việc chưa đóng (R-10-09-24): hộp hỏi nêu tên + số ca; Đồng ý ⇒ gửi lại CÙNG RequestId kèm confirmUsed; Huỷ ⇒ không gửi lại, không báo, không nạp lại', async () => {
  const yes = pageNeedConfirm(rx.of(true));
  await yes.c.toggleActive(ROW, false);
  assert.deepEqual(yes.sent.map((p) => p.confirmUsed), [false, true]);
  assert.equal(yes.sent[0].requestId, yes.sent[1].requestId);
  assert.ok(yes.sent[0].requestId);
  assert.equal(world.dialogData.message, 'shift-definition.confirmDeactivate.message|{"n":2}');
  assert.equal(world.dialogData.title, 'shift-definition.confirmDeactivate.title|{"name":"Ca A"}');
  assert.deepEqual(kinds(['success', 'warn', 'searchPage']), ['success', 'searchPage']);

  for (const answer of [rx.of(false), rx.of(undefined), rx.EMPTY]) {
    const no = pageNeedConfirm(answer);
    await no.c.toggleActive(ROW, false);
    assert.equal(no.sent.length, 1);
    assert.deepEqual(kinds(['success', 'warn', 'searchPage']), []);
    assert.equal(no.c.busyIds.has(1), false, 'huỷ xong phải bấm lại được');
  }
});

test('Ngừng dùng — khách sạn đổi trong lúc hộp hỏi đang mở: Đồng ý cũng KHÔNG gửi lại', async () => {
  const answer = new rx.Subject();
  const { c, sent } = pageNeedConfirm(answer);
  const running = c.toggleActive(ROW, false);
  await new Promise((r) => setTimeout(r, 0));
  assert.ok(world.dialogData, 'hộp đã mở');
  world.roleContext.currentDepartment = 12;
  c.onContextChanged({ kind: 'account' });
  answer.next(true);
  answer.complete();
  world.calls = [];
  await running;
  assert.equal(sent.length, 1);
  assert.deepEqual(world.calls, [['warn', 'shift-definition.hotelChangedKept']], 'báo rõ là không ghi');
});

test('Dùng lại: gửi thẳng một lần, không mở hộp hỏi', async () => {
  const { c } = pageNeedConfirm(rx.of(true));
  await c.toggleActive({ ...ROW, isActive: false }, true);
  assert.equal(world.dialogData, null);
  assert.deepEqual(kinds(['reactivate', 'deactivate']), ['reactivate']);
});

// ── HỘP ──────────────────────────────────────────────────────────────────────
const edit = await loadTs(editFile, {
  stubs: {
    '@angular/core': 'export const Component = () => (target: any) => target; export const Inject = () => () => {}; export class Injector {} export const ChangeDetectionStrategy = { Eager: 0 }; export class DestroyRef {} export const inject = (_t: any) => ({});',
    '@angular/core/rxjs-interop': 'export const takeUntilDestroyed = (_d?: any) => (s: any) => s;',
    '@angular/material/dialog': 'export class MatDialogRef {} export const MAT_DIALOG_DATA = "MAT_DIALOG_DATA";',
    '@angular/forms': 'export const Validators = { required: () => null, maxLength: () => () => null };',
    rxjs: RXJS_STUB,
    '@core/utils/field-validators.util': 'export const notBlank = () => null; export const rangeWithMessage = () => () => null;',
    '@ui/shared.module': 'export class SharedModule {}',
    '@ui/dialogs/confirmation/confirmation.component': 'export class ConfirmationDialogComponent {}',
    '@ui/base/base-dialog-module.component': `export class BaseDialogModuleComponent {
        constructor(_i: any, _s: any, _r: any) {
          const w = (globalThis as any).__shiftDefinitionContextWorld; const s = this as any;
          s.roleContext = w.roleContext; s.service = w.service;
          s.translate = { instant: (k: string) => k };
          const order = { value: null, setValue(v: any) { this.value = v; w.calls.push(['setOrder', v]); } };
          s.fb = { group: () => ({ valid: true, getRawValue: () => ({ ...w.formValue }), get: (n: string) => (n === 'order' ? order : { value: w.formValue[n] }), updateValueAndValidity() {} }) };
          s.responseAdapter = { mutation: (r: any) => ({ ok: r?.status === true, field: r?.field, message: r?.message }), payload: (r: any) => r?.data };
          s.gSnack = { warn: (x: any) => w.calls.push(['toast', x.title]) };
          s.cdr = { markForCheck() {} };
          s.dialog = { open: () => ({ afterClosed: () => w.confirmAnswer }) };
        }
        errorResult(message: string) { return { status: false, message }; }
        initFormWithDto(..._a: any[]) { (globalThis as any).__shiftDefinitionContextWorld.calls.push(['reload']); }
        onContextChanged(_c: any) {}
      }`,
    '../shift-definition.service': 'export class ShiftDefinitionService {}',
  },
});
after(() => { list.cleanup(); edit.cleanup(); rmSync(TMP, { recursive: true, force: true }); });

const DTO = { id: 5, name: 'Ca Sang', startTime: '06:00', endTime: '14:00', order: 1, isActive: true, usedCount: 2, updatedDate: '2026-01-01T00:00:00' };

/** Dựng hộp ở đơn vị 11; `dto` null = Thêm. `edit` / `create` trả phản hồi do ca điều khiển. */
function dialog({ dto = { ...DTO }, formValue = { id: 5, name: 'Ca Sang', startTime: '06:00', endTime: '14:00', order: 2 }, editReply, nextOrder } = {}) {
  world.calls = [];
  world.formValue = formValue;
  world.roleContext = { currentDepartment: 11 };
  world.confirmAnswer = rx.of(true);
  world.service = {
    editShiftDefinition: (p) => { world.calls.push(['edit', p.id]); return editReply ?? rx.of({ status: true, data: { resultCode: 'OK', item: { ...DTO, order: 2, updatedDate: '2026-01-02T00:00:00' } } }); },
    createShiftDefinition: (p) => { world.calls.push(['create', p.name]); return rx.of({ status: true, data: { resultCode: 'OK', item: { ...DTO, id: 9 } } }); },
    getNextOrder: () => nextOrder ?? rx.of({ status: true, data: { order: 7 } }),
  };
  return new edit.mod.ShiftDefinitionEditComponent({}, { dto, command: dto ? { id: dto.id } : null, roleKey: {} }, {});
}

const sent = () => world.calls.filter((x) => x[0] === 'edit' || x[0] === 'create');

test('Hộp — cùng khách sạn: làm mới tài khoản cùng đơn vị KHÔNG chặn; Sửa gửi Edit', async () => {
  const c = dialog();
  c.onContextChanged({ kind: 'account' });
  assert.equal(c.hotelChanged, false);
  const res = await c.saveApi(true);
  assert.equal(res.status, true);
  assert.deepEqual(sent(), [['edit', 5]]);
});

test('Hộp — khách sạn đổi: Sửa và Thêm trả câu hotelChanged, KHÔNG gửi lệnh nào', async () => {
  const c = dialog();
  world.roleContext.currentDepartment = 12;
  c.onContextChanged({ kind: 'account' });
  assert.equal(c.hotelChanged, true);
  assert.deepEqual(await c.saveApi(true), { status: false, message: 'shift-definition.hotelChanged' });

  const add = dialog({ dto: null, formValue: { id: 0, name: 'Ca Moi', startTime: '06:00', endTime: '14:00', order: 3 } });
  world.roleContext.currentDepartment = 12;
  add.onContextChanged({ kind: 'account' });
  assert.deepEqual(await add.saveApi(false), { status: false, message: 'shift-definition.hotelChanged' });
  assert.deepEqual(sent(), []);
});

test('Hộp — khách sạn đổi TRONG LÚC hỏi M3 (ca đã được chọn, đổi Tên): bấm Lưu ở M3 cũng KHÔNG gửi Edit', async () => {
  const answer = new rx.Subject();
  const c = dialog({ formValue: { id: 5, name: 'Ca Doi Ten', startTime: '06:00', endTime: '14:00', order: 1 } });
  world.confirmAnswer = answer;
  const running = c.saveApi(true);
  world.roleContext.currentDepartment = 12;
  c.onContextChanged({ kind: 'account' });
  answer.next(true);
  answer.complete();
  assert.deepEqual(await running, { status: false, message: 'shift-definition.hotelChanged' });
  assert.deepEqual(sent(), []);
});

test('Hộp — ERR-STATE về SAU khi đổi khách sạn: không nạp lại (GetById) ca của khách sạn cũ; đối chứng cùng khách sạn thì nạp lại', async () => {
  const errState = { status: false, message: 'Ca đã được người khác đổi', data: { resultCode: 'ERR-STATE' } };
  const same = dialog({ editReply: rx.of(errState) });
  await same.saveApi(true);
  assert.deepEqual(world.calls.filter((x) => x[0] === 'reload'), [['reload']]);

  const reply = new rx.Subject();
  const c = dialog({ editReply: reply });
  const running = c.saveApi(true);
  world.roleContext.currentDepartment = 12;
  c.onContextChanged({ kind: 'account' });
  reply.next(errState);
  reply.complete();
  await running;
  assert.deepEqual(world.calls.filter((x) => x[0] === 'reload'), []);
});

test('Hộp Thêm — Thứ tự điền sẵn về SAU khi đổi khách sạn: không điền; đối chứng cùng khách sạn thì điền', () => {
  const same = dialog({ dto: null, formValue: { id: 0, name: '', startTime: null, endTime: null, order: null } });
  same.loadNextOrder();
  assert.deepEqual(world.calls, [['setOrder', 7]]);

  const reply = new rx.Subject();
  const c = dialog({ dto: null, formValue: { id: 0, name: '', startTime: null, endTime: null, order: null }, nextOrder: reply });
  c.loadNextOrder();
  world.roleContext.currentDepartment = 12;
  c.onContextChanged({ kind: 'account' });
  reply.next({ status: true, data: { order: 7 } });
  assert.deepEqual(world.calls, []);
});
