// pms-links.test.mjs — A-238 / K4-5: lối tắt dùng chung. Chạy mã THẬT của `shared/pms-links.ts` (thay `PMS_LOADERS`) và thành viên THẬT của các màn.
import test, { after } from 'node:test';
import assert from 'node:assert/strict';
import { readdirSync, statSync } from 'node:fs';
import { readFileSync } from './_component-source.mjs';
import { join, relative } from 'node:path';
import typescript from 'typescript';
import { APP, loadTs } from './_ts-loader.mjs';
import { member } from './_box-harness.mjs';

const loaded = [];
after(() => loaded.forEach((x) => x.cleanup()));
const load = async (path, stubs = {}) => { const x = await loadTs(join(APP, path), { stubs }); loaded.push(x); return x.mod; };

const links = await load('features/shared/pms-links.ts', {
  '@ui/base/object-history': 'export function roleKeyOf(ctx: any, c: string, a: string) { return ctx.roles.includes(c + "/" + a) ? c + "/" + a : undefined; }',
});

/** Nơi mở giả: MatDialog ghi lại hộp đã mở. */
function host(...roles) {
  const opened = [];
  const dialog = { open: (component, config) => { let closed; opened.push({ component, config, close: (v) => closed?.(v) }); return { afterClosed: () => ({ subscribe: (fn) => { closed = fn; } }) }; } };
  const roleContext = { roles, currentDepartment: 1, currentRoleCodePath: 'vai-tro' };
  return { opened, dialog, roleContext, hasRole: (k) => roles.includes(k) };
}
const tick = () => new Promise((r) => setImmediate(r));
const fakeLoaders = () => {
  const calls = [];
  for (const key of Object.keys(links.PMS_LOADERS)) links.PMS_LOADERS[key] = async () => { calls.push(key); return key === 'invoice' ? (input) => { calls.push(input); } : `hộp:${key}`; };
  return calls;
};

test('fail-closed: không có quyền module đích ⇒ canOpen = false, không nạp mã, không mở', async () => {
  const calls = fakeLoaders();
  const h = host();
  for (const can of ['canOpenReservation', 'canOpenFolio', 'canCreateComplaint', 'canCreateInvoice', 'canOpenShift', 'canOpenDeclaration']) assert.equal(links[can](h), false, can);
  assert.equal(links.openReservation(h, 5, () => {}), false);
  assert.equal(links.openFolio(h, 5, () => {}), false);
  assert.equal(links.openComplaintCreate(h, { reservationId: 5 }), false);
  assert.equal(links.openInvoiceCreate(h, {}, 'BK-1'), false);
  assert.equal(links.openShiftScreen(h, {}), false);
  assert.equal(links.openDeclarationScreen(h, {}, 'BK-1'), false);
  await tick();
  assert.deepEqual([calls, h.opened], [[], []]);
  // thiếu Id đơn / mã đơn cũng không mở
  assert.equal(links.openReservation(host('Reservation/Detail'), 0, () => {}), false);
  assert.equal(links.openInvoiceCreate(host('EInvoice/Index', 'EInvoice/CreateDraft'), {}, ''), false);
});

test('hoàn tác phòng: chỉ phòng đóng trong ngày hệ thống và có quyền của ĐÚNG loại; hộp mang phòng, mã đơn, khoá quyền Reservation', async () => {
  const calls = fakeLoaders();
  const room = (status, statusDateSystem = '2026-12-29') => ({ id: 7, status, statusDateSystem });
  const order = { bookingReference: 'BK-1', systemDate: '2026-12-29' };
  let done = 0;
  const h = host('Reservation/UndoCheckOut');
  for (const no of [room(2), room(0), room(3), room(1), room(4, '2026-12-28'), room(4, null)]) assert.equal(links.openReservationUndo(h, no, order, () => {}), false, JSON.stringify(no));
  assert.equal(links.openReservationUndo(h, room(4), { ...order, systemDate: null }, () => {}), false, 'chưa có ngày hệ thống');
  assert.deepEqual([calls, h.opened], [[], []]);
  assert.equal(links.openReservationUndo(h, room(4), order, () => { done++; }), true);
  await tick();
  const [{ component, config, close }] = h.opened;
  assert.deepEqual([component, config.panelClass, config.disableClose, config.data.room.id, config.data.bookingReference, config.data.modulePrefix, config.data.roleKey.UndoCheckOut], ['hộp:undo', ['dialog-md'], true, 7, 'BK-1', 'reservation', 'Reservation/UndoCheckOut']);
  close();
  assert.equal(done, 0, 'đóng mà chưa hoàn tác thì màn gọi không nạp lại');
  config.data.onChanged();
  assert.equal(done, 1);
});

test('hộp đơn: một cỡ, mang Id + khoá quyền của Reservation; đóng ⇒ màn gốc nạp lại', async () => {
  fakeLoaders();
  const h = host('Reservation/Detail');
  let reloads = 0;
  assert.equal(links.openReservation(h, 42, () => { reloads++; }), true);
  await tick();
  assert.equal(h.opened.length, 1);
  const [{ config, close }] = h.opened;
  assert.deepEqual(config.panelClass, ['dialog-fullscreen']);
  assert.equal(config.data.id, 42);
  assert.equal(config.data.roleKey.Detail, 'Reservation/Detail');
  assert.match(config.data.roleKey.Edit, /^__no-role-Reservation-Edit__$/);
  close();
  assert.equal(reloads, 1);
});

test('bấm lặp trong lúc nạp mã ⇒ một hộp; đổi khách sạn trong lúc nạp ⇒ không mở; nạp lỗi ⇒ bấm lại được', async () => {
  const calls = fakeLoaders();
  const h = host('Folio/Index');
  links.openFolio(h, 1, () => {});
  links.openFolio(h, 1, () => {});
  await tick();
  assert.deepEqual([calls.length, h.opened.length], [1, 1]);
  links.openFolio(h, 1, () => {});
  h.roleContext.currentDepartment = 2;
  await tick();
  assert.equal(h.opened.length, 1, 'phòng của khách sạn cũ không được mở');
  links.PMS_LOADERS.folio = () => Promise.reject(new Error('mạng'));
  links.openFolio(h, 1, () => {});
  await tick();
  fakeLoaders();
  links.openFolio(h, 1, () => {});
  await tick();
  assert.equal(h.opened.length, 2);
});

test('sang màn khác hoặc đóng hộp đang gọi trong lúc nạp ⇒ không bật hộp lên chỗ khác', async () => {
  fakeLoaders();
  const h = host('Reservation/Detail');
  h.dialog.openDialogs = [{}];
  globalThis.location = { pathname: '/manage/vai-tro/room-plan' };
  try {
    links.openReservation(h, 1, () => {});
    globalThis.location.pathname = '/manage/vai-tro/folio';
    await tick();
    assert.equal(h.opened.length, 0, 'đã sang màn khác');
    links.openReservation(h, 1, () => {});
    h.dialog.openDialogs = [];
    await tick();
    assert.equal(h.opened.length, 0, 'hộp đang gọi đã đóng');
    links.openReservation(h, 1, () => {});
    await tick();
    assert.equal(h.opened.length, 1, 'còn ở chỗ cũ thì mở');
  } finally { delete globalThis.location; }
});

test('«Thêm hoá đơn»: khoá bấm lặp giữ tới khi luồng xong (đọc ngữ cảnh còn chờ mạng); luồng hỏi lại được chỗ đứng', async () => {
  fakeLoaders();
  const flows = [];
  links.PMS_LOADERS.invoice = async () => (input) => new Promise((done) => { flows.push({ input, done }); });
  const h = host('EInvoice/Index', 'EInvoice/CreateDraft');
  links.openInvoiceCreate(h, 'inj', 'BK-1');
  await tick();
  links.openInvoiceCreate(h, 'inj', 'BK-1');
  await tick();
  assert.equal(flows.length, 1, 'bấm lần hai khi ngữ cảnh chưa về ⇒ bỏ');
  assert.equal(flows[0].input.stillHere(), true);
  h.roleContext.currentDepartment = 2;
  assert.equal(flows[0].input.stillHere(), false);
  flows[0].done();
  await tick();
  links.openInvoiceCreate(h, 'inj', 'BK-1');
  await tick();
  assert.equal(flows.length, 2, 'luồng xong thì mở lại được');
  assert.match(readFileSync(join(APP, 'features/shared/pms-links.invoice.ts'), 'utf8'), /context = res\.data;[\s\S]*?if \(!input\.stillHere\(\)\) return;[\s\S]*?dialog\.open\(EInvoiceBillPickComponent/, 'hỏi lại chỗ đứng SAU khi ngữ cảnh về, TRƯỚC khi mở hộp');
});

test('ghi khiếu nại: mang đơn + phòng; chỉ nạp lại khi đã ghi', async () => {
  fakeLoaders();
  const h = host('Complaint/Create');
  let reloads = 0;
  links.openComplaintCreate(h, { reservationId: 7, reservationRoomId: 70 }, () => { reloads++; });
  await tick();
  const [{ config, close }] = h.opened;
  assert.deepEqual(config.data.preset, { reservationId: 7, reservationRoomId: 70 });
  assert.equal(config.data.mode, 'create');
  assert.equal(config.disableClose, true);
  close(undefined);
  assert.equal(reloads, 0);
  close({ complaintId: 1 });
  assert.equal(reloads, 1);
});

test('hoá đơn cần CẢ EInvoice/Index lẫn CreateDraft; ca làm việc, khai báo lưu trú mở tab mới đúng đường', async () => {
  const calls = fakeLoaders();
  assert.equal(links.canCreateInvoice(host('EInvoice/CreateDraft')), false);
  assert.equal(links.canCreateInvoice(host('EInvoice/Index')), false);
  assert.equal(links.openInvoiceCreate(host('EInvoice/Index', 'EInvoice/CreateDraft'), 'inj', 'BK-9'), true);
  await tick();
  assert.equal(calls.find((c) => typeof c === 'object').bookingReference, 'BK-9');
  const anchors = [];
  globalThis.document = { createElement: () => { const a = { click: () => anchors.push(a), remove: () => {} }; return a; }, body: { appendChild: () => {} } };
  const router = { createUrlTree: (path, { queryParams }) => [path.join('/'), new URLSearchParams(queryParams)].filter((x) => `${x}`).join('?'), serializeUrl: (u) => u };
  assert.equal(links.openShiftScreen(host('Shift/Index'), router), true);
  assert.equal(links.openDeclarationScreen(host('Declaration/Index'), router, 'BK-2026-00128'), true);
  delete globalThis.document;
  assert.deepEqual([anchors[0].href, anchors[0].target], ['/manage/vai-tro/shift', '_blank']);
  assert.deepEqual([anchors[1].href, anchors[1].target], ['/manage/vai-tro/declaration?keyword=BK-2026-00128', '_blank']);
  // Màn đích đọc đúng tham số đó làm ô tìm (khớp mã đặt phòng ở máy chủ).
  assert.match(readFileSync(join(APP, 'features/main/declaration/declaration.component.ts'), 'utf8'), /param: 'keyword'/);
});

/** Lớp nhỏ gồm thành viên THẬT của một tệp. */
function boxOf(file, heads, deps, state) {
  const source = readFileSync(join(APP, file), 'utf8').replace(/\r\n/g, '\n');
  const js = typescript.transpileModule(`class Box {\n${heads.map((h) => member(source, h)).join('\n')}\n}`, { compilerOptions: { target: typescript.ScriptTarget.ES2022 } }).outputText;
  const Box = new Function(...Object.keys(deps), `${js}\nreturn Box;`)(...Object.values(deps));
  return Object.assign(new Box(), state);
}
const STATUS = { NoShow: 0, Booked: 1, Cancel: 2, Checkin: 3, Checkout: 4 };

test('ô «Mã đặt phòng»: liên kết chỉ khi có mã, có Id đơn và có quyền', () => {
  const make = (code, id, allowed) => boxOf('features/shared/reservation-code.component.ts', ['get openable()'], { canOpenReservation: () => allowed }, { code: () => code, reservationId: () => id }).openable;
  assert.equal(make('BK', 1, true), true);
  assert.equal(make('BK', 1, false), false);
  assert.equal(make('BK', null, true), false);
  assert.equal(make('', 1, true), false);
});

test('Folio: «Thêm hoá đơn» chỉ khi đơn đã trả hết (còn phòng Đã đặt / Đang ở ⇒ chưa)', () => {
  const ended = (...statuses) => boxOf('features/main/folio/main/folio-main.component.ts', ['get reservationEnded()'], { RESERVATION_STATUS: STATUS },
    { knownCards: [{ folioKey: 0, roomStatus: null }, ...statuses.map((roomStatus, i) => ({ folioKey: i + 1, roomStatus }))] }).reservationEnded;
  assert.equal(ended(4), true);
  assert.equal(ended(4, 2, 0), true);
  assert.equal(ended(4, 3), false);
  assert.equal(ended(4, 1), false);
  assert.equal(ended(2), false, 'huỷ hết thì không phải đơn đã trả');
});

test('hộp khiếu nại mở từ lối tắt: chọn sẵn đơn + phòng, không coi là đã sửa; Sửa thì bỏ qua', () => {
  const run = (isEdit, preset) => {
    const patched = [];
    const changed = [];
    boxOf('features/main/complaint/edit/complaint-edit.component.ts', ['private applyPreset()'], { idOrNull: (v) => v ?? null, GENERAL_ROOM: 0 }, {
      isEdit, data: { preset }, form: { get: () => ({ value: null }), patchValue: (v, o) => patched.push([v, o]) }, onReservationChanged: (...a) => changed.push(a),
    }).applyPreset();
    return { patched, changed };
  };
  const r = run(false, { reservationId: 3, reservationRoomId: 31 });
  assert.deepEqual(r.patched, [[{ reservationId: 3, reservationRoomId: 31 }, { emitEvent: false }]]);
  assert.deepEqual(r.changed, [[3, 31]]);
  assert.deepEqual(run(false, { reservationId: 3 }).patched[0][0], { reservationId: 3, reservationRoomId: 0 });
  assert.deepEqual(run(true, { reservationId: 3 }).changed, []);
  assert.deepEqual(run(false, undefined).changed, []);
});

test('hộp chọn bill: lọc sẵn mã đặt phòng khi mở từ đơn; mở từ màn hoá đơn thì không', () => {
  const run = (pick) => {
    let find;
    boxOf('features/main/e-invoice/bill-pick/e-invoice-bill-pick.component.ts', ['ngOnInit()'], { toDateOnly: (d) => d.toISOString().slice(0, 10) }, { pick, find: { set: (v) => { find = v; } }, load: async () => {} }).ngOnInit();
    return find;
  };
  assert.equal(run({ context: null, bookingReference: ' BK-5 ' }).bookingReference, 'BK-5');
  assert.equal('bookingReference' in run({ context: null }), false);
});

test('mọi nơi mở hộp đơn dùng MỘT cỡ (ngoại lệ có lý do)', () => {
  // Báo cáo «Khách đến và đi» thuộc operations-report/** — đợt này chỉ được sửa bảng đích «Đi tới» (phiên khác đang làm Dashboard).
  const EXCEPTIONS = { 'features/main/operations-report/arrival/operations-report-arrival.component.ts': 'dialog-xl' };
  const walk = (dir) => readdirSync(dir).flatMap((n) => { const p = join(dir, n); return statSync(p).isDirectory() ? walk(p) : p.endsWith('.ts') ? [p] : []; });
  let seen = 0;
  for (const file of walk(join(APP, 'features'))) {
    const name = relative(APP, file).replace(/\\/g, '/');
    if (name.startsWith('features/sample/')) continue;
    for (const m of readFileSync(file, 'utf8').matchAll(/open\(ReservationDetailComponent,[\s\S]{0,400}?panelClass: \['([^']+)'\]/g)) {
      seen++;
      assert.equal(m[1], EXCEPTIONS[name] ?? 'dialog-fullscreen', name);
    }
  }
  assert.ok(seen >= 3, 'quét phải thấy các nơi mở trực tiếp');
});

test('chi tiết đơn: «Ghi khiếu nại» mang đơn + phòng đã nhận; «Thêm hoá đơn» chỉ khi đơn đã trả phòng', () => {
  const FILE = 'features/main/reservation/detail/reservation-detail.component.ts';
  const calls = [];
  const make = (status, extra = {}) => boxOf(FILE, ['get complaintShown()', 'get invoiceShown()', 'logComplaint()'], {
    RESERVATION_STATUS: STATUS, canCreateComplaint: () => true, canCreateInvoice: () => true, openComplaintCreate: (_h, t) => calls.push(t),
  }, { reservation: { status }, hotelChanged: false, links: {}, data: { id: 9 }, ...extra });
  assert.deepEqual([1, 2, 3, 4].map((s) => make(s).complaintShown), [false, false, true, true]);
  assert.deepEqual([1, 3, 4].map((s) => make(s).invoiceShown), [false, false, true]);
  assert.equal(make(4, { hotelChanged: true }).invoiceShown, false);
  make(3, { selected: { id: 31, status: 3 } }).logComplaint();
  make(3, { selected: { id: 32, status: 1 } }).logComplaint();
  assert.deepEqual(calls, [{ reservationId: 9, reservationRoomId: 31 }, { reservationId: 9, reservationRoomId: null }]);
});

test('Sơ đồ phòng: phòng có khách + quyền Complaint/Create ⇒ nút «Ghi khiếu nại» mang đơn và phòng; phòng trống hoặc thiếu quyền ⇒ không nút', async () => {
  const { openDetail, detail, line, ComplaintEditComponent } = await import('./_rp-detail-harness.mjs');
  const allow = (w) => { w.roleContext.catalog['Complaint/Create'] = 'cp.create'; w.roleContext.allowActions.add('cp.create'); };
  const button = (d) => d.view().actions.find((a) => a.icon === 'add_comment');
  const occupied = openDetail(detail({ reservations: [line()] }), allow);
  button(occupied).click();
  assert.equal(occupied.w.dialogs.at(-1).component, ComplaintEditComponent);
  assert.deepEqual(occupied.w.dialogs.at(-1).data.preset, { reservationId: 91, reservationRoomId: 11 });
  assert.equal(button(openDetail(detail({ reservations: [line({ status: 1 })] }), allow)), undefined);
  assert.equal(button(openDetail(detail({ reservations: [line()] }))), undefined);
});

test('Đóng ngày xong: nút báo cáo Night Audit chỉ đúng khách sạn đã đóng và có quyền; mở bằng ?date=', () => {
  const went = [];
  const make = (dept, allowed) => boxOf('features/main/night-audit/night-audit.component.ts', ['get closedReportDay()', 'openClosedReport()'], { roleKeyOf: () => (allowed ? 'k' : undefined) }, {
    justClosed: { day: '2026-12-26', hotel: 1 }, roleContext: { currentDepartment: dept, currentRoleCodePath: 'r' }, hasRole: () => true, router: { navigate: (...a) => went.push(a) },
  });
  assert.equal(make(2, true).closedReportDay, null);
  assert.equal(make(1, false).closedReportDay, null);
  make(1, true).openClosedReport();
  assert.deepEqual(went, [[['/manage', 'r', 'revenue-report', 'night-audit'], { queryParams: { date: '2026-12-26' } }]]);
});

test('từ chối vì chưa mở ca: mã máy chủ đúng và hộp thu / chi có nút mở ca', () => {
  const read = (p) => readFileSync(join(APP, p), 'utf8');
  const shown = (code, allowed) => boxOf('features/shared/open-shift-button.component.ts', ['get shown()'], { NO_OPEN_SHIFT_CODE: 'CA_CHUA_MO', canOpenShift: () => allowed }, { code: () => code }).shown;
  assert.deepEqual([shown('CA_CHUA_MO', true), shown('CA_CHUA_MO', false), shown('ERR-DAY', true)], [true, false, false]);
  assert.match(read('features/shared/open-shift-button.component.ts'), /NO_OPEN_SHIFT_CODE = 'CA_CHUA_MO'/);
  assert.match(read('features/main/folio/folio.write-base.ts'), /this\.topNote = \{[^}]*code: sent\.outcome\.code \};/);
  for (const p of ['folio/payment/folio-payment-form', 'folio/pay-all/folio-pay-all-form', 'folio/cancel/folio-cancel-form', 'folio/on-behalf/folio-on-behalf-form', 'folio/adjust-after/folio-adjust-after-form', 'reservation/create/reservation-create-form']) {
    assert.match(read(`features/main/${p}.component.html`), /<app-open-shift-button \[code\]="topNote\.code" \/>/, p);
    assert.match(read(`features/main/${p}.component.ts`), /imports: \[SharedModule, OpenShiftButtonComponent, /, p);
  }
});

test('hộp khiếu nại: nạp xong danh mục thì mới áp đơn chọn sẵn', () => {
  const calls = [];
  boxOf('features/main/complaint/edit/complaint-edit.component.ts', ['private ready()'], {}, {
    loaded: null, categories: [], translate: { instant: (k) => k }, cdr: { markForCheck: () => {} }, applyPreset: () => calls.push('preset'),
  }).ready();
  assert.deepEqual(calls, ['preset']);
});
