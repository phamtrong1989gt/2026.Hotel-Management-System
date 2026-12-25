// =============================================================================
// catalog-edit-stamp.test.mjs — HÀNH VI đợt sửa A-140 NHÓM 1 (GuestClass · MeasureUnit · BookingStatus) ở FE + hàm thuần dùng chung `features/shared/catalog-edit-stamp.util.ts`:
//   C2 khoá lạc quan — hộp Sửa gửi `expectedUpdatedDate` = mốc NGUYÊN CHUỖI của bản ghi HIỆN TẠI (`data.dto`, chưa sửa ⇒ `createdDate`); «Lưu» giữ hộp (footer thay `data.dto` bằng phản hồi có `id`)
//      ⇒ lần sau gửi mốc MỚI; ERR-STATE (`field: 'ExpectedUpdatedDate'`) ⇒ nạp lại bản ghi (initFormWithDto) và trả phong bì cho footer toast.
//   C7 đổi khách sạn khi hộp đang mở — đơn vị khác lúc mở ⇒ Lưu / Xoá bị chặn (kể cả khi đổi trong lúc hộp M4 đang hỏi); màn danh sách bỏ dòng cũ + xoá lọc + đếm lại chip.
// Chạy ĐÚNG lớp component (biên dịch bằng transpileModule) với lớp nền / service / hộp xác nhận GIẢ. Tham số `@Inject(MAT_DIALOG_DATA)` bị bỏ trên BẢN SAO tạm (transpileModule không hỗ trợ
// decorator tham số khi không bật experimentalDecorators) — phần còn lại của tệp giữ nguyên. Giới hạn: KHÔNG dựng Angular, KHÔNG chạy g-dialog-footer thật (đã đọc dialog-save-flow.ts:344-347:
// chỉ thay dto khi payload có `id` — phản hồi Edit của ba module trả bản ghi có `id`).
// Tệp của nhóm 1 (khoá tệp owner fixg1) — nhóm khác dùng tệp `catalog-edit-stamp-group<N>.test.mjs` riêng, KHÔNG ghi đè tệp này.
// Đột biến thử trên BẢN SAO: đặt `CATALOG_FEATURES` trỏ tới bản sao thư mục `features` đã bị phá.
// A-145 (2026-12-03): GuestClass / BookingStatus chuyển M3 / M4 sang helper lõi `createCountConfirm` — tệp này nối helper THẬT (`count-confirm.ts` của lõi: countThenConfirm · referenceDeleteGate) với
// hộp xác nhận / dịch giả của `world`; thêm ca «đếm trả data không phải mảng ⇒ fail-closed» và nội dung hộp M4 cho cả ba module.
// =============================================================================

import test, { after } from 'node:test';
import assert from 'node:assert/strict';
import { cpSync, mkdtempSync, readFileSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { createRequire } from 'node:module';
import { APP, ROOT, loadTs } from './_ts-loader.mjs';

const FEATURES = process.env.CATALOG_FEATURES || join(APP, 'features');
const rx = createRequire(join(ROOT, 'package.json'))('rxjs');
const CORE_UI = join(ROOT, JSON.parse(readFileSync(join(ROOT, 'fe-app.json'), 'utf8')).kit, 'platform', 'ui');
const countConfirm = await loadTs(join(CORE_UI, 'dialogs', 'count-confirm', 'count-confirm.ts'));   // helper THẬT của lõi (hàm thuần)

// Bản sao tạm: features/main/<module> + features/shared (đường import tương đối giữ nguyên), bỏ decorator tham số của hộp.
const TMP = mkdtempSync(join(tmpdir(), 'catalog-stamp-g1-'));
cpSync(join(FEATURES, 'shared'), join(TMP, 'shared'), { recursive: true });
const MODULES = [
  { dir: 'guest-class', edit: 'guest-class-edit.component.ts', list: 'guest-class.component.ts', service: 'GuestClassService', editClass: 'GuestClassEditComponent', sameCall: 'searchPage',
    formValue: { id: 5, code: 'VIP', name: 'Khach VIP', note: null, isHighlighted: false, status: true } },
  { dir: 'measure-unit', edit: 'measure-unit-edit.component.ts', list: 'measure-unit.component.ts', service: 'MeasureUnitService', editClass: 'MeasureUnitEditComponent', sameCall: 'search', deleteBy: true,
    formValue: { id: 5, code: 'LON', name: 'Lon', status: true } },
  { dir: 'booking-status', edit: 'booking-status-edit.component.ts', list: 'booking-status.component.ts', service: 'BookingStatusService', editClass: 'BookingStatusEditComponent', sameCall: 'search',
    formValue: { id: 5, code: 'OTA', name: 'Booking OTA', status: true } },
];
for (const m of MODULES) {
  cpSync(join(FEATURES, 'main', m.dir), join(TMP, 'main', m.dir), { recursive: true });
  const file = join(TMP, 'main', m.dir, 'edit', m.edit);
  writeFileSync(file, readFileSync(file, 'utf8').replace(/@Inject\(MAT_DIALOG_DATA\)\s*/g, ''));
}

const world = { calls: [] };
globalThis.__catalogStampG1World = world;
world.cc = countConfirm.mod;
/** Phụ thuộc của helper lõi khi chạy trong bài thử: phong bì / dịch giả như lớp nền giả; hộp xác nhận đi qua `world.dialog` (cùng đường với hộp tự viết của MeasureUnit). */
world.ccDeps = () => ({
  adapter: { mutation: (r) => ({ ok: r?.status === true, field: r?.field, message: r?.message }), payload: (r) => r?.data },
  translate: { instant: (k, p) => (p && 'n' in p ? `${k}#${p.n}` : k) },
  notify: { warn: (x) => world.calls.push(['toast', x.title]) },
  surfaced: { consume: () => false },
  first: (src) => (rx.isObservable(src) ? rx.firstValueFrom(src, { defaultValue: undefined }) : Promise.resolve(src)),   // như createCountConfirm của lõi
  confirm: async (data) => (await rx.firstValueFrom(world.dialog.open(null, { data }).afterClosed(), { defaultValue: false })) === true,
});

const stubs = (m) => ({
  '@angular/core': 'export const Component = () => (target: any) => target; export const Inject = () => () => {}; export class Injector {} export const ChangeDetectionStrategy = { Eager: 0 }; export class DestroyRef { onDestroy(_f: unknown) {} } export const inject = (_t: unknown) => new DestroyRef();',
  '@angular/material/dialog': 'export class MatDialogRef {} export const MAT_DIALOG_DATA = "MAT_DIALOG_DATA";',
  '@angular/forms': 'export const Validators = { required: () => null, maxLength: () => () => null };',
  rxjs: `import { createRequire } from 'node:module';
    const rx = createRequire(${JSON.stringify(join(ROOT, 'package.json'))})('rxjs');
    export const firstValueFrom = rx.firstValueFrom; export const EMPTY = rx.EMPTY; export const takeWhile = rx.takeWhile; export const tap = rx.tap;`,
  '@core/utils/field-validators.util': 'export const notBlank = () => null; export const patternWithMessage = () => () => null;',
  '@core/utils/money.util': 'export const formatMoneyVi = (n: number) => String(n);',   // số đếm trong câu chặn xoá qua bộ định dạng (review 24/12 cụm F)
  '@ui/shared.module': 'export class SharedModule {}',
  '@ui/states': 'export class GEmptyStateComponent {}',
  '@ui/status-chips': 'export {};',
  '@ui/dialogs/confirmation/confirmation.component': 'export class ConfirmationDialogComponent {}',
  '@ui/dialogs/dialog-footer/dialog-footer.component': 'export {};',
  '@ui/dialogs/count-confirm/count-confirm': 'export const readCountResponse = () => ({ ok: false });',   // câu chặn xoá nêu loại bản ghi (S10 2026-12-24)
  '@ui/dialogs/count-confirm/count-confirm.factory': `export const createGuardedBulkConfirm = () => ({ run: () => undefined });
    export const createCountConfirm = () => {
      const w = (globalThis as any).__catalogStampG1World;
      return {
        inDialog: (o: any) => w.cc.countThenConfirm({ ...o, mode: 'dialog' }, w.ccDeps()),
        deleteGate: (o: any) => w.cc.referenceDeleteGate(o, w.ccDeps()),
      };
    };`,
  '@ui/base/base-dialog-module.component': `export class BaseDialogModuleComponent {
      constructor(_i: any, _s: any, _r: any) {
        const w = (globalThis as any).__catalogStampG1World; const s = this as any;
        s.roleContext = w.roleContext; s.service = w.service; s.dialog = w.dialog;
        s.translate = { instant: (k: string, p?: any) => (p && 'n' in p ? k + '#' + p.n : p && 'list' in p ? k + '#' + p.list : k) };
        s.fb = { group: () => ({ valid: true, getRawValue: () => ({ ...w.formValue }), get: (n: string) => ({ value: w.formValue[n], enabled: true, disable() {}, enable() {}, setValue() {} }) }) };   // disable / enable cho khoá ô Mã + Tên khi Sửa (dev 2026-12-09)
        s.cdr = { markForCheck() {} };
        s.responseAdapter = { mutation: (r: any) => ({ ok: r?.status === true, field: r?.field, message: r?.message }), payload: (r: any) => r?.data };
        s.gSnack = { warn: (x: any) => w.calls.push(['toast', x.title]) };
      }
      errorResult(message: string) { return { status: false, message }; }
      updateControlOptionsValueByName(_n: string) {}
      initFormWithDto(..._a: any[]) { (globalThis as any).__catalogStampG1World.calls.push(['reload']); }
      async reloadDetailAfterCreate() { (globalThis as any).__catalogStampG1World.calls.push(['reload']); return 'loaded'; }   // ERR-STATE nạp lại không ẩn thân hộp (review 24/12 R12-F)
      onContextChanged(_c: any) {}
    }`,
  '@ui/base/base-main-module.component': `${['col', 'colSelect', 'colStt', 'colAction', 'addBtn', 'exportBtn', 'importBtn', 'editRow', 'bulkBtn', 'deleteBulk', 'exportSelectedBulk', 'cellName', 'cellText',
      'cellBoolIcon', 'cellStatus', 'cellBoolPillPreset', 'cellCreatedDate', 'cellUpdatedDate', 'findText', 'findBool'].map((n) => `export const ${n} = (..._a: any[]) => ({});`).join('\n')}
    export class BaseMainModuleComponent {
      constructor() {
        const w = (globalThis as any).__catalogStampG1World; const s = this as any;
        s.roleContext = w.roleContext; s.service = w.service; s.translate = { instant: (k: string) => k }; s.roleKey = {};
        s.listData = [{ id: 1 }]; s.paginator = { length: 1 }; s.selection = { selected: [], clear() {} };
      }
      initStatusChips() { (globalThis as any).__catalogStampG1World.calls.push(['chips']); }
      search() { (globalThis as any).__catalogStampG1World.calls.push(['search']); }
      searchPage() { (globalThis as any).__catalogStampG1World.calls.push(['searchPage']); }
      setDefaultFind() { (globalThis as any).__catalogStampG1World.calls.push(['setDefaultFind']); }
      confirmBulk() {}
      runBulk() {}
      onContextChanged(_c: any) {}
    }`,
  [`../${m.dir}.service`]: `export class ${m.service} {}`,
  [`./${m.dir}.service`]: `export class ${m.service} {}`,
  [`./edit/${m.edit.replace(/\.ts$/, '')}`]: `export class ${m.editClass} {}`,
});

const loaded = [];
for (const m of MODULES) {
  m.editMod = await loadTs(join(TMP, 'main', m.dir, 'edit', m.edit), { stubs: stubs(m) });
  m.listMod = await loadTs(join(TMP, 'main', m.dir, m.list), { stubs: stubs(m) });
  loaded.push(m.editMod, m.listMod);
}
const util = await loadTs(join(TMP, 'shared', 'catalog-edit-stamp.util.ts'));
after(() => { for (const x of loaded) x.cleanup(); util.cleanup(); countConfirm.cleanup(); rmSync(TMP, { recursive: true, force: true }); });

/** Dựng một hộp Sửa của module `m` (đơn vị 11), với phản hồi Edit / CountReferences và câu trả lời hộp xác nhận do ca điều khiển. */
function dialog(m, { dto, editReply, refs = [], countReply, answer = true, onConfirm } = {}) {
  world.calls = [];
  world.formValue = { ...m.formValue };
  world.roleContext = { currentDepartment: 11 };
  const sent = [];
  world.service = {
    edit: (p) => { sent.push(['edit', p]); return rx.of(editReply ?? { status: true, data: { ...dto, updatedDate: '2026-12-01T10:00:02.2222222' } }); },
    create: (p) => { sent.push(['create', p]); return rx.of({ status: true, data: { id: 9 } }); },
    delete: (id) => { sent.push(['delete', id]); return rx.of({ status: true }); },
    countReferences: () => { sent.push(['count']); return rx.of(countReply ?? { status: true, data: refs }); },
  };
  world.confirms = [];
  world.dialog = { open: (_c, cfg) => { world.confirms.push(cfg?.data); return { afterClosed: () => { onConfirm?.(); return rx.of(answer); } }; } };
  const Edit = Object.values(m.editMod.mod).find((x) => typeof x === 'function' && x.name === m.editClass);
  const data = { dto: { ...dto }, command: { id: dto?.id }, roleKey: {} };
  const c = new Edit({}, data, {});
  return { c, data, sent };
}

const DTO = { id: 5, status: true, createdDate: '2026-11-01T08:00:00.1234567', updatedDate: '2026-12-01T09:00:01.7654321' };

test('Hàm thuần: mốc = updatedDate NGUYÊN chuỗi, chưa sửa ⇒ createdDate; ERR-STATE nhận theo trường; đơn vị khác ⇒ khác khách sạn', () => {
  const u = util.mod;
  assert.equal(u.editStamp(DTO), DTO.updatedDate);
  assert.equal(u.editStamp({ ...DTO, updatedDate: null }), DTO.createdDate);
  assert.equal(u.editStamp({ ...DTO, updatedDate: undefined }), DTO.createdDate);
  assert.equal(u.editStamp({ createdDate: DTO.createdDate, updatedDate: new Date() }), null, 'updatedDate có mà không phải chuỗi ⇒ null (không đổi Date ⇒ chuỗi, KHÔNG rơi về createdDate)');
  assert.equal(u.editStamp({ createdDate: DTO.createdDate, updatedDate: '  ' }), null, 'updatedDate rỗng ⇒ null, KHÔNG rơi về createdDate');
  assert.equal(u.editStamp({ updatedDate: null, createdDate: null }), null);
  assert.deepEqual(u.withEditStamp({ a: 1 }, DTO), { a: 1, expectedUpdatedDate: DTO.updatedDate });
  assert.equal(u.isStaleReply({ ok: false, field: 'ExpectedUpdatedDate' }), true);
  assert.equal(u.isStaleReply({ ok: false, field: 'expectedUpdatedDate' }), true);
  assert.equal(u.isStaleReply({ ok: false, field: 'Code' }), false);
  assert.equal(u.isStaleReply({ ok: true, field: 'ExpectedUpdatedDate' }), false);
  assert.equal(u.sameHotel(11, 11), true);
  assert.equal(u.sameHotel(11, 22), false);
});

for (const m of MODULES) {
  test(`${m.dir}: Sửa gửi mốc của data.dto LÚC GỬI — «Lưu» giữ hộp thay dto ⇒ lần hai gửi mốc mới; chưa sửa lần nào ⇒ createdDate`, async () => {
    const { c, data, sent } = dialog(m, { dto: DTO });
    const first = await c.saveApi(true);
    assert.equal(first.status, true);
    assert.equal(sent.at(-1)[1].expectedUpdatedDate, DTO.updatedDate);
    data.dto = first.data;   // dialog-save-flow.ts:346 — payload có id ⇒ thay dto
    await c.saveApi(true);
    assert.equal(sent.at(-1)[1].expectedUpdatedDate, '2026-12-01T10:00:02.2222222', 'lần lưu thứ hai dùng mốc của bản vừa lưu');

    const fresh = dialog(m, { dto: { ...DTO, updatedDate: null } });
    await fresh.c.saveApi(true);
    assert.equal(fresh.sent.at(-1)[1].expectedUpdatedDate, DTO.createdDate);
    assert.equal(world.calls.some(([k]) => k === 'reload'), false);
  });

  test(`${m.dir}: ERR-STATE ⇒ nạp lại bản ghi + trả phong bì cho footer; lỗi khác không nạp lại`, async () => {
    const stale = { status: false, message: 'Dữ liệu đã được người khác thay đổi — hãy tải lại rồi làm lại', field: 'ExpectedUpdatedDate' };
    const { c } = dialog(m, { dto: DTO, editReply: stale });
    assert.deepEqual(await c.saveApi(true), stale);
    assert.deepEqual(world.calls, [['reload']]);

    const dup = dialog(m, { dto: DTO, editReply: { status: false, message: 'trùng', field: 'Code' } });
    await dup.c.saveApi(true);
    assert.deepEqual(world.calls, []);
  });

  test(`${m.dir}: đổi khách sạn khi hộp đang mở ⇒ Lưu / kiểm xoá / Xoá bị chặn, không gọi máy chủ; làm mới cùng đơn vị vẫn lưu được`, async () => {
    const same = dialog(m, { dto: DTO });
    same.c.onContextChanged({ kind: 'account' });
    assert.equal((await same.c.saveApi(true)).status, true, 'cùng đơn vị ⇒ vẫn ghi');

    const { c, sent } = dialog(m, { dto: DTO });
    world.roleContext.currentDepartment = 22;
    c.onContextChanged({ kind: 'account' });
    assert.deepEqual(await c.saveApi(true), { status: false, message: `${m.dir}.hotelChanged` });
    assert.deepEqual(await c.checkDelete(), { ok: false, message: `${m.dir}.hotelChanged` });
    let done = 'chua';
    c.deleteApi((r) => { done = r; });
    assert.equal(done, null);
    assert.deepEqual(sent, [], 'không lệnh nào tới máy chủ');
  });

  test(`${m.dir}: đổi khách sạn TRONG LÚC hộp M4 (ngừng sử dụng) đang hỏi ⇒ đồng ý cũng không gửi Edit`, async () => {
    const { c, sent } = dialog(m, { dto: DTO, refs: [{ tableName: 'X', count: 2 }], answer: true, onConfirm: () => { world.roleContext.currentDepartment = 22; c.onContextChanged({ kind: 'account' }); } });
    world.formValue.status = false;
    const res = await c.saveApi(true);
    assert.deepEqual(res, { status: false, message: `${m.dir}.hotelChanged` });
    assert.deepEqual(sent.filter(([k]) => k === 'edit'), []);
  });

  test(`${m.dir}: màn danh sách — đổi đơn vị ⇒ bỏ dòng, đếm lại chip, xoá lọc; cùng đơn vị ⇒ chỉ tải lại`, () => {
    world.calls = [];
    world.roleContext = { currentDepartment: 11 };
    world.service = {};
    const List = Object.values(m.listMod.mod).find((x) => typeof x === 'function' && /Component$/.test(x.name));
    const list = new List({});
    world.calls = [];
    list.onContextChanged({ kind: 'account' });
    assert.deepEqual(world.calls, [[m.sameCall]]);
    world.calls = [];
    world.roleContext.currentDepartment = 22;
    list.onContextChanged({ kind: 'account' });
    assert.deepEqual(list.listData, []);
    assert.equal(list.paginator.length, 0);
    assert.deepEqual(world.calls, [['chips'], ['setDefaultFind']]);
  });
}

for (const m of MODULES) {
  test(`${m.dir}: đếm tham chiếu trả THÀNH CÔNG mà data không phải mảng ⇒ Lưu (tắt) KHÔNG gửi Edit, kiểm xoá chặn (fail-closed — A-145, không \`payload ?? []\`)`, async () => {
    for (const bad of [{ status: true, data: { tableName: 'X', count: 3 } }, { status: true, data: null }, { status: true }]) {
      const { c, sent } = dialog(m, { dto: { ...DTO, name: m.formValue.name }, countReply: bad });
      world.formValue.status = false;
      const res = await c.saveApi(true);
      assert.equal(res?.status, false, `${JSON.stringify(bad)}: phải trả lỗi, không coi là «không còn tham chiếu»`);
      assert.deepEqual(sent.filter(([k]) => k === 'edit'), [], 'không gửi Edit');
      assert.deepEqual(world.confirms, [], 'không mở hộp M4');
      const gate = await c.checkDelete();
      assert.equal(gate.ok, false, 'kiểm xoá chặn');
    }
  });

  test(`${m.dir}: M4 còn tham chiếu ⇒ MỘT hộp cảnh báo nêu tổng + từng bảng; Từ chối ⇒ null, không gửi Edit; Xác nhận ⇒ gửi Edit`, async () => {
    const refs = [{ tableName: 'Customer', count: 2 }, { tableName: 'Service', count: 3 }];
    const declined = dialog(m, { dto: { ...DTO, name: m.formValue.name }, refs, answer: false });
    world.formValue.status = false;
    assert.equal(await declined.c.saveApi(true), null);
    assert.deepEqual(declined.sent.filter(([k]) => k === 'edit'), []);
    assert.equal(world.confirms.length, 1);
    const box = world.confirms[0];
    assert.equal(box.variant, 'warn');
    assert.match(box.message, new RegExp(`^${m.dir}\\.confirm\\.deactivate\\.summary`), 'dòng đầu là dòng tổng');
    assert.equal(box.message.split('\n').length, 3, 'tổng + một dòng mỗi bảng');

    const accepted = dialog(m, { dto: { ...DTO, name: m.formValue.name }, refs, answer: true });
    world.formValue.status = false;
    assert.equal((await accepted.c.saveApi(true)).status, true);
    assert.equal(accepted.sent.filter(([k]) => k === 'edit').length, 1);

    const none = dialog(m, { dto: { ...DTO, name: m.formValue.name }, refs: [] });
    world.formValue.status = false;
    assert.equal((await none.c.saveApi(true)).status, true, 'không còn tham chiếu ⇒ ghi, không hỏi');
    assert.deepEqual(world.confirms, []);
  });

  test(`${m.dir}: kiểm xoá — còn tham chiếu ⇒ chặn kèm câu deleteBlocked, không mở hộp; hết tham chiếu ⇒ cho xoá; BE báo lỗi đếm ⇒ chặn`, async () => {
    const blocked = dialog(m, { dto: DTO, refs: [{ tableName: 'Customer', count: 2 }, { tableName: 'Service', count: 1 }] });
    const gate = await blocked.c.checkDelete();
    assert.equal(gate.ok, false);
    assert.match(gate.message, new RegExp(`^${m.dir}\\.deleteBlocked`));
    if (m.deleteBy) {
      // 2026-12-24 (review UX S10 / luật 11, dev chốt): câu chặn xoá nêu LOẠI + số của TỪNG bảng (deleteBlockedBy), không còn tổng «N bản ghi»
      assert.match(gate.message, new RegExp(`^${m.dir}\\.deleteBlockedBy#`), 'câu theo loại');
      assert.match(gate.message, /\b2\b/, 'số của bảng thứ nhất');
      assert.match(gate.message, /\b1\b/, 'số của bảng thứ hai');
    } else assert.match(gate.message, /3$/, 'tổng của mọi bảng');
    assert.deepEqual(world.confirms, []);
    assert.deepEqual(await dialog(m, { dto: DTO, refs: [] }).c.checkDelete(), { ok: true });
    const failed = await dialog(m, { dto: DTO, countReply: { status: false, message: 'Lỗi đếm' } }).c.checkDelete();
    assert.deepEqual(failed, { ok: false, message: 'Lỗi đếm' });
  });
}
