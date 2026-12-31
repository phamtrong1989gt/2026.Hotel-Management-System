// =============================================================================
// folio-money-path.test.mjs — canh HÀNH VI đường tiền của Màn Folio (review 2026-12-08): lấy NGUYÊN VĂN thành viên lớp từ component (TypeScript AST),
// biên dịch thành một lớp thử rồi chạy trên màn GIẢ — không dựng Angular / DOM / BE.
//   (1) hộp Thêm dịch vụ / thu chi: thân lệnh mang đúng Folio + trang đang xem, hoặc sổ quỹ chung khi AutoMoveToMain;
//   (2) M1: đổi Folio rồi bấm ghi ngay / nhịp tự làm mới đè lượt đổi / nạp lỗi — không hộp nào mở với Trang của Folio cũ, dòng Folio cũ không còn chọn được;
//   (3) chờ số dư mới sau lệnh ghi: khoá «Tính số dư về 0» và Lưu; ERR-STATE tính lại ô chưa sửa;
//   (4) chip lối tắt của màn chọn đơn trên lớp chip THẬT của lõi; (5) lỗi số lượng nằm ĐÚNG ô của món.
//   Đột biến thử trên BẢN SAO: đặt `FOLIO_FE_DIR` (thư mục module). Chạy: `node --test scripts/tests/folio-money-path.test.mjs`.
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from './_component-source.mjs';
import { join } from 'node:path';
import ts from 'typescript';
import { APP, ROOT, loadTs } from './_ts-loader.mjs';

const DIR = process.env.FOLIO_FE_DIR || join(APP, 'features', 'main', 'folio');
const CORE = join(ROOT, '..', '..', '..', '0.Core', 'src', 'Core', 'FE', 'platform');
const STUBS = { '@core/utils/money.util': readFileSync(join(CORE, 'core', 'utils', 'money.util.ts'), 'utf8') };

let u;
let m;
let chips;
let payFor;
const cleanups = [];

before(async () => {
  const util = await loadTs(join(DIR, 'folio.util.ts'), { stubs: STUBS });
  const model = await loadTs(join(DIR, 'folio.model.ts'));
  const state = await loadTs(join(CORE, 'ui', 'status-chips', 'status-chips.state.ts'));
  const payForUtil = await loadTs(join(DIR, 'folio.payfor.util.ts'), { stubs: STUBS });
  [u, m, chips, payFor] = [util.mod, model.mod, state.mod, payForUtil.mod];
  cleanups.push(util.cleanup, model.cleanup, state.cleanup, payForUtil.cleanup);
});

after(() => cleanups.forEach((fn) => fn()));

/** Lớp thử chỉ gồm các thành viên `names` (nguyên văn) của lớp đầu tiên trong tệp; `scope` = các tên tự do mã đó dùng. */
function probe(file, names, scope = {}) {
  const path = join(DIR, ...file.split('/'));
  const source = ts.createSourceFile(path, readFileSync(path, 'utf8'), ts.ScriptTarget.ES2022, true);
  const cls = source.statements.find((s) => ts.isClassDeclaration(s));
  const members = names.map((name) => {
    const member = cls.members.find((x) => x.name?.getText(source) === name);
    assert.ok(member, `${file}: thiếu thành viên ${name}`);
    return member.getText(source);
  });
  const js = ts.transpileModule(`class Probe {\n${members.join('\n')}\n}`, { compilerOptions: { target: ts.ScriptTarget.ES2022 } }).outputText;
  const all = { ...u, ...m, ...scope };
  return new Function(...Object.keys(all), `${js}\nreturn Probe;`)(...Object.values(all));
}

const control = (value) => ({
  value, pristine: true, errors: null,
  setValue(next) { this.value = next; }, updateValueAndValidity() {}, markAsDirty() { this.pristine = false; }, markAsPristine() { this.pristine = true; },
});
const fakeForm = (values) => {
  const controls = Object.fromEntries(Object.entries(values).map(([k, v]) => [k, control(v)]));
  return {
    get: (k) => controls[k],
    patchValue(patch) { for (const [k, v] of Object.entries(patch)) if (controls[k]) controls[k].value = v; },
    getRawValue: () => Object.fromEntries(Object.entries(controls).map(([k, c]) => [k, c.value])),
  };
};

// ── (1) thân lệnh theo bill đang xem ───────────────────────────────────────
const context = {
  maxPage: 9, systemDate: '2026-12-08', services: [{ id: 4, name: 'Tiền mặt', isCash: true }], rooms: [{ folioKey: 10, code: 'F10', roomCode: '103', roomStatus: 3 }],
  bills: [{ folioReservationRoomId: 10, page: 2, balance: 700000 }, { folioReservationRoomId: null, page: 2, balance: 90000 }],
};
const WRITE_CASES = [
  { title: 'xem Folio phòng', data: { folioKey: 10, page: 2, autoMoveToMain: false }, room: 10, page: 2, amount: 700000 },
  { title: 'tự chuyển ghi', data: { folioKey: 10, page: 2, autoMoveToMain: true }, room: null, page: 2, amount: 90000 },
  { title: 'xem sổ quỹ chung', data: { folioKey: 0, page: 2, autoMoveToMain: false }, room: null, page: 2, amount: 90000 },
];

/** Hộp thu chi thử: nạp ngữ cảnh `ctx` rồi trả hộp cùng bộ đổi ngữ cảnh (lượt nạp sau thấy số dư mới). */
function paymentBox(data, ctx) {
  const Payment = probe('payment/folio-payment-form.component.ts', ['load', 'prefill', 'syncPayFor', 'fixedTarget', 'target', 'kind', 'balanceNow', 'refundableNow', 'afterResetForNext'], { lastMethodId: () => null, ...payFor });
  const box = Object.assign(new Payment(), {
    data, context: ctx, memoryScope: '1:1', prefilled: false,
    form: fakeForm({ serviceId: null, folioReservationRoomId: null, page: null, amount: null, payFor: null, paymentRef: null, note: null }), payForChoices: [],
    translate: { instant: (k) => k }, cdr: { markForCheck() {} }, loadContext(_kind, _payment, then) { then(this.context); },
  });
  box.load();
  return box;
}
const bodyOf = (box) => u.buildPaymentPayload(box.form.getRawValue(), 9, box.data.kind, false, context.systemDate, 'r');
/** Thêm bill sổ quỹ chung ở Trang 3 (Folio phòng không có gì ở Trang 3 = đã cân). */
const withMainPage3 = { ...context, bills: [...context.bills, { folioReservationRoomId: null, page: 3, balance: 40000 }] };

test('Thu chi: thân lệnh mang đúng bill đích; tự chuyển ghi chỉ đẩy về sổ quỹ chung khi bill đang xem đã cân; số điền sẵn theo ĐÚNG bill đích', () => {
  const cases = [
    { title: 'xem Folio phòng', data: { folioKey: 10, page: 2, autoMoveToMain: false }, room: 10, page: 2, amount: 700000, moved: false },
    { title: 'tự chuyển ghi, bill phòng còn nợ ⇒ thu vào phòng', data: { folioKey: 10, page: 2, autoMoveToMain: true }, room: 10, page: 2, amount: 700000, moved: false },
    { title: 'tự chuyển ghi, bill phòng đã cân ⇒ sổ quỹ chung', data: { folioKey: 10, page: 3, autoMoveToMain: true }, room: null, page: 3, amount: 40000, moved: true },
    { title: 'xem sổ quỹ chung', data: { folioKey: 0, page: 2, autoMoveToMain: true }, room: null, page: 2, amount: 90000, moved: false },
  ];
  for (const c of cases) {
    const box = paymentBox({ ...c.data, kind: m.FOLIO_PAYMENT_KIND.Payment }, withMainPage3);
    const body = bodyOf(box);
    assert.deepEqual([body.folioReservationRoomId, body.page, body.amount, body.serviceId, box.autoMoved], [c.room, c.page, c.amount, 4, c.moved], c.title);
  }
});

test('Thu chi tự chuyển ghi, bill phòng còn số dư: Hoàn tiền · Công nợ ghi vào phòng, Đặt cọc vẫn vào sổ quỹ chung', () => {
  const data = { folioKey: 10, page: 2, autoMoveToMain: true };
  const owing = (kind) => bodyOf(paymentBox({ ...data, kind }, context)).folioReservationRoomId;
  const { Refund, Receivable, Deposit } = m.FOLIO_PAYMENT_KIND;
  assert.deepEqual([owing(Refund), owing(Receivable), owing(Deposit)], [10, 10, null]);
});

test('Thu chi: đích chốt lúc mở — bill về 0 sau lệnh đã ghi, «Lưu & thêm mới» và «Thử lại» vẫn ghi vào phòng', () => {
  const box = paymentBox({ folioKey: 10, page: 2, autoMoveToMain: true, kind: m.FOLIO_PAYMENT_KIND.Payment }, context);
  box.context = { ...context, bills: [{ folioReservationRoomId: 10, page: 2, balance: 0 }] };
  box.afterResetForNext();
  box.load();
  const body = bodyOf(box);
  assert.deepEqual([body.folioReservationRoomId, body.page, body.amount, box.autoMoved], [10, 2, null, false]);
});

test('Thêm dịch vụ: thân lệnh mang đúng Folio + trang đang xem (tự chuyển ghi ⇒ sổ quỹ chung)', () => {
  const Post = probe('post-service/folio-post-service-form.component.ts', ['load', 'target', 'preselectSingle']);   // v2.8: nạp xong ngữ cảnh thì tự chọn dịch vụ khi loại chỉ có một (không loại ⇒ không làm gì)
  for (const c of WRITE_CASES) {
    const box = Object.assign(new Post(), {
      data: c.data, context, form: fakeForm({ serviceId: 4, useReservationRoomId: 10, folioReservationRoomId: null, page: null, quantity: 1, price: 1000, discountRate: null, discountPrice: null, note: null }),
      translate: { instant: (k) => k }, cdr: { markForCheck() {} }, loadContext: (_kind, _payment, then) => then(context), rebuildUseRooms() {}, syncUseRoom() {}, rebuildRecent() {},
    });
    box.load();
    const body = u.buildPostServicePayload(box.form.getRawValue(), 9, { id: 4, billType: 0 }, [], context.systemDate, 'r');
    assert.deepEqual([body.folioReservationRoomId, body.page, body.useReservationRoomId], [c.room, c.page, 10], c.title);
  }
});

test('Thu chi: màn còn hiện nợ nhưng máy khác vừa thu xong ⇒ vẫn mở vào phòng, ô tiền TRỐNG (không điền số của sổ quỹ chung)', () => {
  const settled = { ...context, bills: [{ folioReservationRoomId: null, page: 2, balance: 90000 }] };
  const box = paymentBox({ folioKey: 10, page: 2, autoMoveToMain: true, kind: m.FOLIO_PAYMENT_KIND.Payment, shownBalance: 700000 }, settled);
  const body = bodyOf(box);
  assert.deepEqual([body.folioReservationRoomId, body.amount, box.autoMoved], [10, null, false]);
});

// ── (2) M1: chốt bill vừa đổi ──────────────────────────────────────────────
const MAIN_MEMBERS = ['loadOverview', 'apply', 'loadTransactions', 'selectCard', 'showCard', 'showFolio', 'payBill', 'selectTab', 'dropStaleRows', 'billPending', 'refresh', 'openChild', 'writeData', 'openPostService', 'openPayment', 'refundState',
  'openCompensation', 'openDiscount', 'openOnBehalf', 'currentTab', 'elsewhereRoutes', 'openElsewhere'];
const pageTab = (page, count) => ({ page, count, balance: count * 1000, hasInfo: false });
/** Folio 10 có giao dịch ở Trang 2; Folio 11 chỉ có ở Trang 1 (nhưng cũng trả thẻ Trang 2 trống). */
const overviewOf = (key, auto = false) => ({
  selectedFolioKey: key, folios: [{ folioKey: 10 }, { folioKey: 11 }], pages: key === 10 ? [pageTab(2, 3)] : [pageTab(1, 2), pageTab(2, 0)],
  countZero: 2, countNegative: 0, countPositive: 0, autoMoveToMain: auto, bookingReference: 'BK1',
});
const gate = () => ({ on: false, start() { this.on = true; }, stop() { this.on = false; } });

function mainScreen() {
  const Main = probe('main/folio-main.component.ts', MAIN_MEMBERS, {
    ALL: -1, FolioPostServiceFormComponent: 'service', FolioPaymentFormComponent: 'payment', FolioCompensationFormComponent: 'compensation', FolioDiscountFormComponent: 'discount', FolioOnBehalfFormComponent: 'onBehalf',
  });
  const overview = [];
  const rows = [];
  const opened = [];
  const request = (list) => (params) => ({ subscribe: (handlers) => { list.push({ params, ...handlers }); return {}; } });
  const roleKey = { PostService: 1, PostPayment: 2, PostCompensation: 3, PostDiscount: 4, PostPaymentOnBehalf: 5 };
  const screen = Object.assign(new Main(), {
    data: { reservationId: 9, roleKey }, roleContext: { currentDepartment: 1 }, destroyed: false, subscriptions: [], overviewSeq: 0, txSeq: 0, lastListAt: Date.now(), childOpen: 0, conditionReload: 0,
    overview: overviewOf(10), selectedKey: 10, page: 2, tabs: [], lastCard: null, knownCards: [], billStale: false, afterBill: null, today: { loads: 0, load() { this.loads++; } }, rowPage: 1, rowPageSize: 50, selectedIds: [7], pickLocked: false,
    txPage: { rows: [{ id: 7 }] }, txState: 'ready', form: { getRawValue: () => ({ useReservationRoomId: -1, serviceId: -1, dateFrom: null, dateTo: null }) },
    service: { overview: request(overview), transactions: request(rows) },
    responseAdapter: { mutation: (res) => ({ ok: res.ok }), payload: (res) => res.data },
    dialog: { open: (component, config) => { opened.push({ component, data: config.data, panel: config.panelClass?.[0] }); return { afterClosed: () => ({ subscribe() {} }) }; } },
    listGate: gate(), txGate: gate(), loadGate: gate(), cdr: { markForCheck() {} }, gSnack: { warn() {} }, translate: { instant: (k) => k }, close() {},
    overviewParams() { return { folioKey: this.selectedKey }; }, setPickLocked(on) { this.pickLocked = on; }, resetSelection() { this.selectedIds = []; },
    syncOverviewView() {}, syncSelection() {}, syncRail() {}, syncBill() {}, syncFooter() {}, schedule() {}, showRangeError() {},
    postState: () => ({ enabled: true }), refundState: () => ({ enabled: true }), hasRole: () => true,
  });
  return { screen, overview, rows, opened };
}
const reply = (request, data) => request.next({ ok: true, data });

test('M1: writeData mang Folio + trang đang xem và cờ AutoMoveToMain của tổng quan', () => {
  const { screen, opened } = mainScreen();
  screen.openPostService();
  screen.overview = overviewOf(10, true);
  screen.openPayment(1);
  assert.deepEqual(opened.map((o) => [o.component, o.data.folioKey, o.data.page, o.data.autoMoveToMain]), [['service', 10, 2, false], ['payment', 10, 2, true]]);
  screen.tabs = [{ page: 2, balance: 3000 }];
  screen.openPayment(1);
  assert.equal(opened.at(-1).data.shownBalance, 3000, 'hộp thu chi nhận số dư màn đang hiện');
});

test('M1: đổi Folio rồi bấm ghi ngay ⇒ KHÔNG mở hộp; bill về thì Trang là mặc định của Folio MỚI', () => {
  const { screen, overview, rows, opened } = mainScreen();
  screen.selectCard({ folioKey: 11 });
  screen.openPostService();
  assert.equal(opened.length, 0, 'chưa có bill của Folio mới thì không mở');
  screen.refundState = () => ({ enabled: false });   // số dư đang hiện còn của Folio cũ
  const asked = overview.length;
  screen.openPayment(m.FOLIO_PAYMENT_KIND.Refund);
  assert.equal(overview.length, asked + 1, '«Hoàn tiền» chốt bill trước khi xét số dư');
  reply(overview.at(-1), overviewOf(11));
  assert.deepEqual([screen.selectedKey, screen.page, screen.billStale, screen.listGate.on], [11, 1, false, false]);
  assert.deepEqual([rows.at(-1).params.folioKey, rows.at(-1).params.page], [11, 1]);
  screen.openPostService();
  assert.deepEqual([opened[0].data.folioKey, opened[0].data.page], [11, 1]);
});

test('M1: nhịp tự làm mới đè lượt đổi Folio ⇒ lượt im lặng vẫn áp danh sách, đặt trang mặc định, tắt mờ', () => {
  const { screen, overview, rows } = mainScreen();
  screen.selectCard({ folioKey: 11 });
  screen.refresh(false);
  reply(overview[0], overviewOf(11));
  assert.equal(screen.billStale, true, 'lượt đổi đã bị đè nên bị bỏ');
  reply(overview[1], overviewOf(11));
  assert.deepEqual([screen.page, screen.billStale, screen.listGate.on], [1, false, false]);
  assert.equal(rows.length, 1);
  assert.equal(screen.txGate.on, true, 'bảng nạp theo kiểu thường (lỗi thì báo, không giữ dòng cũ)');
});

// ── «Hôm nay: n việc» (R-08-01-39): chuyển tới Folio còn nợ rồi mới mở hộp thu ──
test('M1: việc chờ bill chạy đúng MỘT lần sau khi bill của Folio đích đã về, kể cả khi đích là Folio đang xem', () => {
  for (const key of [11, 10]) {
    const { screen, overview, rows } = mainScreen();
    const seen = [];
    assert.equal(screen.showFolio(key, () => seen.push([screen.selectedKey, screen.billStale, rows.length])), true);
    assert.deepEqual([seen, screen.billStale, overview.length], [[], true, 1], 'chưa có bill thì chưa chạy');
    reply(overview.at(-1), overviewOf(key));
    assert.deepEqual(seen, [[key, false, 1]]);
    screen.refresh(true);
    reply(overview.at(-1), overviewOf(key));
    assert.equal(seen.length, 1, 'lượt nạp sau không chạy lại');
  }
});

test('M1: việc chờ bill bị BỎ khi người dùng chọn Folio khác hoặc nạp lỗi; nhịp tự làm mới đè lượt đổi thì vẫn chạy', () => {
  const start = () => { const m1 = mainScreen(); const seen = []; m1.screen.showFolio(11, () => seen.push(1)); return { ...m1, seen }; };
  const moved = start();
  moved.screen.selectCard({ folioKey: 10 });
  reply(moved.overview.at(-1), overviewOf(10));
  assert.deepEqual(moved.seen, [], 'đã sang Folio khác: không tự mở hộp thu ở đó');
  const failed = start();
  failed.overview.at(-1).error();
  failed.screen.refresh(true);
  reply(failed.overview.at(-1), overviewOf(11));
  assert.deepEqual(failed.seen, [], 'nạp lỗi rồi mới bấm Làm mới: hộp thu không bật ra muộn');
  const ticked = start();
  ticked.screen.refresh(false);
  reply(ticked.overview.at(-1), overviewOf(11));
  assert.deepEqual(ticked.seen, [1]);
  const covered = start();
  covered.screen.childOpen = 1;
  reply(covered.overview.at(-1), overviewOf(11));
  covered.screen.childOpen = 0;
  covered.screen.refresh(true);
  reply(covered.overview.at(-1), overviewOf(11));
  assert.deepEqual(covered.seen, [], 'trong lúc chờ đã mở «In phiếu»: hộp thu không bật chồng lên, cũng không bật ra muộn');
});

test('M1: Folio ngoài trang thẻ đang lọc vẫn tới được qua danh sách phòng của đơn; Folio lạ ⇒ false, không đổi gì', () => {
  const { screen, overview } = mainScreen();
  screen.knownCards = [{ folioKey: 0 }, { folioKey: 12 }];
  screen.selectCard({ folioKey: 10 });
  assert.equal(overview.length, 0, 'bấm lại thẻ đang xem thì không nạp lại');
  assert.equal(screen.showFolio(99), false);
  assert.deepEqual([screen.selectedKey, overview.length], [10, 0]);
  assert.equal(screen.showFolio(0), true, 'sổ quỹ chung có khoá 0');
  assert.deepEqual([screen.selectedKey, overview.length], [0, 1]);
});

test('M1: mở Thanh toán ở đúng trang được giao; trang không có hoặc sổ đã đóng ⇒ false, không mở hộp', () => {
  const { screen, opened } = mainScreen();
  screen.tabs = [{ page: 2, balance: 0 }, { page: 3, balance: 4000 }];
  assert.equal(screen.payBill(3, false), true);
  assert.deepEqual(opened.map((o) => [o.component, o.data.folioKey, o.data.page, o.data.kind, o.data.shownBalance]), [['payment', 10, 3, m.FOLIO_PAYMENT_KIND.Payment, 4000]]);
  assert.equal(screen.payBill(7, false), false);
  screen.postState = () => ({ enabled: false });
  assert.equal(screen.payBill(2, false), false);
  assert.equal(opened.length, 1);
});

test('M1: mở Hoàn tiền ở đúng trang được giao; trang không còn dư hoặc sổ đã đóng ⇒ false, không mở hộp', () => {
  const { screen, opened } = mainScreen();
  delete screen.refundState;   // dùng điều kiện thật của nút «Hoàn tiền»
  screen.tabs = [{ page: 2, balance: 4000 }, { page: 3, balance: -4000 }, { page: 4, balance: 0 }];
  assert.equal(screen.payBill(3, true), true);
  assert.deepEqual(opened.map((o) => [o.component, o.data.folioKey, o.data.page, o.data.kind, o.data.shownBalance]), [['payment', 10, 3, m.FOLIO_PAYMENT_KIND.Refund, -4000]]);
  for (const page of [2, 4, 7]) assert.equal(screen.payBill(page, true), false, `trang ${page}`);
  screen.postState = () => ({ enabled: false });
  assert.equal(screen.payBill(3, true), false);
  assert.equal(opened.length, 1);
});

test('M1: «Hôm nay» đọc lại khi bấm Làm mới và sau lệnh ghi, KHÔNG theo nhịp tự làm mới', () => {
  const { screen } = mainScreen();
  screen.refresh(false);
  assert.equal(screen.today.loads, 0);
  screen.refresh(true);
  assert.equal(screen.today.loads, 1);
});

test('M1: nạp lỗi sau khi đổi Folio ⇒ bỏ dòng Folio cũ; mọi hộp ghi vẫn bị chặn; «Thử lại» nạp cả đơn', () => {
  for (const silentTick of [false, true]) {
    const { screen, overview, rows, opened } = mainScreen();
    screen.selectCard({ folioKey: 11 });
    if (silentTick) screen.refresh(false);
    overview.at(-1).error();
    assert.deepEqual([screen.txPage, screen.txState, screen.selectedIds, screen.listGate.on], [null, 'error', [], false], `silentTick ${silentTick}`);
    for (const open of ['openCompensation', 'openDiscount', 'openOnBehalf', 'openPostService']) screen[open]();
    screen.openPayment(1);
    assert.equal(opened.length, 0);
    const before = overview.length;
    screen.loadTransactions();
    assert.equal(overview.length, before + 1);
    assert.equal(rows.length, 0, 'không nạp giao dịch Folio mới với Trang cũ');
  }
});

// ── (3) chờ số dư mới sau lệnh ghi ─────────────────────────────────────────
test('Thu chi: số dư mới chưa về thì «Tính số dư về 0» và Lưu không làm gì; ERR-STATE tính lại ô chưa sửa, sau lệnh ĐÃ ghi giữ trống', () => {
  const Payment = probe('payment/folio-payment-form.component.ts', ['zeroBalance', 'zeroAvailable', 'saveApi', 'onContextReloaded', 'syncPayFor', 'kind', 'balanceNow', 'refundableNow'], payFor);
  const make = (reloading) => Object.assign(new Payment(), {
    data: { kind: 0 }, context, reloading, asking: false, canSend: true, partnerBlocked: false, cdr: { markForCheck() {} }, save: () => 'sent',
    form: Object.assign(fakeForm({ folioReservationRoomId: 10, page: 2, amount: null, payFor: null }), { valid: true }), translate: { instant: (k) => k }, payForChoices: [],
  });
  const waiting = make(true);
  waiting.zeroBalance();
  assert.deepEqual([waiting.form.get('amount').value, waiting.zeroAvailable, waiting.saveApi(false)], [null, false, null]);
  const ready = make(false);
  assert.equal(ready.saveApi(false), 'sent');
  ready.onContextReloaded(false);
  assert.equal(ready.form.get('amount').value, null, 'sau lệnh đã ghi không điền lại (R-08-03-20)');
  ready.onContextReloaded(true);
  assert.equal(ready.form.get('amount').value, 700000);
  ready.form.get('amount').value = 5;
  ready.form.get('amount').markAsDirty();
  ready.onContextReloaded(true);
  assert.equal(ready.form.get('amount').value, 5, 'ô người ghi đã sửa được giữ');
  // Khoá khi đang chờ số dư mới, nhưng nạp hỏng thì nhả để bấm được «Thử lại» (lớp phủ của chân hộp che cả thân hộp).
  assert.match(readFileSync(join(DIR, 'payment', 'folio-payment-form.component.html'), 'utf8'), /\[loading\]="loadState === 'loading' \|\| \(reloading && loadState !== 'failed'\)"/);
});

// ── (3b) hộp Hoàn tiền dùng TRẦN HOÀN của máy chủ (A-232 · UI-08-03-3), không tự tính từ số dư ────────────────
test('Hoàn tiền: trần, số điền sẵn và «Tính số dư về 0» lấy `refundableMax` của bill do máy chủ trả — bill thừa 150.000 nhưng tiền thật chỉ 40.000 ⇒ điền 40.000, quá 40.000 là lỗi; trần 0 ⇒ nút tắt', () => {
  const Payment = probe('payment/folio-payment-form.component.ts', ['zeroBalance', 'zeroAvailable', 'zeroTipKey', 'prefill', 'amountRule', 'onContextReloaded', 'syncPayFor', 'kind', 'balanceNow', 'refundableNow'], { lastMethodId: () => null, ...payFor });
  const ctx = (refundableMax) => ({ ...context, bills: [{ folioReservationRoomId: 10, page: 2, balance: -150000, refundableMax }] });
  const make = (refundableMax, amount = null) => Object.assign(new Payment(), {
    data: { kind: 2 }, context: ctx(refundableMax), reloading: false, memoryScope: 's', money: (v) => String(v), cdr: { markForCheck() {} }, translate: { instant: (k) => k }, payForChoices: [],
    form: fakeForm({ folioReservationRoomId: 10, page: 2, amount, payFor: null, serviceId: 4 }),
  });
  const amountOf = (box) => box.form.get('amount').value;
  const money = make(40000);
  assert.deepEqual([money.balanceNow, money.refundableNow, money.zeroAvailable], [-150000, 40000, true]);
  money.zeroBalance();
  assert.equal(money.form.get('amount').value, 40000, 'nút điền TRẦN HOÀN, không điền số thừa 150.000');
  assert.equal(money.amountRule({ value: 40000 }), null);
  const over = money.amountRule({ value: 40001 });
  assert.equal(over.cap.messageKey, 'folio.err.refundCap');
  assert.equal(over.cap.params.max, '40000', 'câu báo nêu số hoàn tối đa');
  assert.equal(make(150000).amountRule({ value: 150000 }), null);
  // Hai câu khác nhau: vượt SỐ THỪA (150.000) ⇒ câu «đang thừa» khớp máy chủ; không vượt số thừa mà vượt tiền thật ⇒ câu «tiền thật».
  const surplus = money.amountRule({ value: 150001 });
  assert.deepEqual([surplus.cap.messageKey, surplus.cap.params.surplus], ['folio.err.refundOverSurplus', '150000']);
  assert.equal(money.amountRule({ value: 150000 }).cap.messageKey, 'folio.err.refundCap');
  // Điền sẵn khi mở (prefill) và sau lệnh bị từ chối (onContextReloaded) lấy TRẦN HOÀN của máy chủ; trần 0 ⇒ để trống; sau lệnh ĐÃ ghi không điền (R-08-03-20).
  const opened = make(40000);
  opened.prefill();
  assert.equal(amountOf(opened), 40000, 'prefill điền trần hoàn, không điền số thừa 150.000');
  const openedBlocked = make(0);
  openedBlocked.prefill();
  assert.equal(amountOf(openedBlocked), null, 'trần 0 ⇒ để trống');
  const rejected = make(40000);
  rejected.onContextReloaded(true);
  assert.equal(amountOf(rejected), 40000, 'lệnh bị từ chối ⇒ tính lại ô chưa sửa theo trần hoàn mới');
  const posted = make(40000);
  posted.onContextReloaded(false);
  assert.equal(amountOf(posted), null, 'sau lệnh đã ghi không điền lại');
  const typed = make(40000, 5);
  typed.form.get('amount').markAsDirty();
  typed.onContextReloaded(true);
  assert.equal(amountOf(typed), 5, 'ô người ghi đã sửa được giữ');
  // Chữ gợi ý của nút «Tính số dư về 0»: Hoàn tiền dùng khoá riêng (điền trần hoàn), các loại khác khoá cũ; khoá có thật ở vi + en và khác nhau; html gắn đúng getter.
  assert.equal(make(40000).zeroTipKey, 'folio.post.payment.zeroTipRefund');
  assert.equal(Object.assign(make(40000), { data: { kind: 0 } }).zeroTipKey, 'folio.post.payment.zeroTip');
  for (const lang of ['vi', 'en']) {
    const tips = JSON.parse(readFileSync(join(DIR, 'i18n', lang + '.json'), 'utf8')).folio.post.payment;
    assert.ok(tips.zeroTipRefund && tips.zeroTip && tips.zeroTipRefund !== tips.zeroTip, lang);
    assert.ok(JSON.parse(readFileSync(join(DIR, 'i18n', lang + '.json'), 'utf8')).folio.err.refundOverSurplus.includes('{{surplus}}'), lang);
  }
  assert.match(readFileSync(join(DIR, 'payment', 'folio-payment-form.component.html'), 'utf8'), /\[matTooltip\]="zeroTipKey \| translate"/);
  const blocked = make(0);
  assert.deepEqual([blocked.refundableNow, blocked.zeroAvailable], [0, false], 'thừa do công nợ / giảm giá, không có tiền thật ⇒ nút tắt');
  blocked.zeroBalance();
  assert.equal(blocked.form.get('amount').value, null);
  assert.equal(blocked.amountRule({ value: 1 }).cap.messageKey, 'folio.err.refundCap');
  assert.equal(Object.assign(make(40000), { context: { ...context, bills: [] } }).refundableNow, 0, 'bill chưa có giao dịch ⇒ trần 0');
});

test('Khung hộp ghi: cờ `reloading` bật tới khi ngữ cảnh mới về; hộp thu chi nạp lại hỏng thì hiện lỗi + «Thử lại»', () => {
  const Base = probe('folio.write-base.ts', ['loadContext', 'reloadContext', 'onContextReloaded']);
  const sent = [];
  const box = (retryWhenStale) => Object.assign(new Base(), {
    context: { old: true }, loadState: 'ready', reloading: false, retryWhenStale, destroyed: false, roleContext: { currentDepartment: 1 }, reservationId: 9,
    service: { postContext: () => ({ subscribe: (h) => { sent.push(h); return { unsubscribe() {} }; } }) },
    responseAdapter: { mutation: (res) => ({ ok: res.ok }), payload: (res) => res.data }, translate: { instant: (k) => k }, cdr: { markForCheck() {} },
  });
  const ok = box(true);
  ok.reloadContext('payment', 1, false);
  assert.equal(ok.reloading, true);
  reply(sent.at(-1), { fresh: true });
  assert.deepEqual([ok.reloading, ok.context], [false, { fresh: true }]);
  const lost = box(true);
  lost.reloadContext('payment', 1, false);
  sent.at(-1).error();
  assert.deepEqual([lost.reloading, lost.loadState], [true, 'failed']);
  const other = box(false);
  other.reloadContext('service', null, false);
  sent.at(-1).error();
  assert.equal(other.loadState, 'ready', 'hộp khác giữ như cũ');
});

// ── (4) chip lối tắt của màn chọn đơn ──────────────────────────────────────
test('Chip màn chọn đơn: Count trả năm lối tắt nhưng chỉ còn «Tất cả», 3, 2, 5 trên lớp chip thật của lõi', () => {
  const answer = { status: true, message: 'x', data: [null, 1, 2, 3, 4, 5].map((status, i) => ({ status, count: i })) };
  const row = (rows) => {
    const state = new chips.StatusChipsState({ param: 'shortcut', multi: true, highlightMulti: true, order: [3, 2, 5] }, () => [{ id: 3, name: 'Đang ở' }, { id: 2, name: 'Đi hôm nay' }, { id: 5, name: 'Còn nợ' }]);
    state.build();
    state.applyCounts(rows);
    return state.chips.map((c) => [c.key, c.count]);
  };
  const kept = u.pickerCounts(answer);
  assert.deepEqual([kept.status, kept.message], [true, 'x'], 'giữ vỏ phản hồi');
  assert.deepEqual(row(kept.data), [['all', 0], ['3', 3], ['2', 2], ['5', 5]]);
  assert.ok(row(answer.data).length > 4, 'không lọc thì lõi vẽ thêm chip nhãn là mã số');
  const failed = { status: false, data: null };
  assert.equal(u.pickerCounts(failed), failed);
  assert.match(readFileSync(join(DIR, 'folio.component.ts'), 'utf8'), /this\.service\.count\(p\)\.pipe\(map\(pickerCounts\)\)/);
});

// ── (5) lỗi số lượng đúng ô ────────────────────────────────────────────────
test('Lưới món: số lượng vượt trần là lỗi của ĐÚNG ô món đó (form không hợp lệ); khối chung chỉ còn «chưa chọn món»', async () => {
  await import('@angular/compiler');
  const forms = await import('@angular/forms');
  const Post = probe('post-service/folio-post-service-form.component.ts', ['bindProductRows', 'setRow', 'step', 'productsError'], {
    FormGroup: forms.FormGroup, FormControl: forms.FormControl, takeUntilDestroyed: () => (source) => source, ControlOptions: class { constructor(data) { Object.assign(this, data); } },
  });
  const box = Object.assign(new Post(), {
    form: new forms.FormGroup({ productQuantities: new forms.FormGroup({}) }), context: { maxQuantity: 10 }, productMode: true, selectedService: { isAllowEditPrice: true }, destroyRef: null, cdr: { markForCheck() {} },
  });
  box.bindProductRows(u.productRowsOf({ products: [{ productId: 1, name: 'Bia', price: 1 }, { productId: 2, name: 'Nước', price: 1 }] }));
  assert.equal(box.productsError, 'folio.err.products.none');
  const field = (id) => box.quantityOptions[id].form.get(String(id));
  field(2).setValue(11);
  assert.equal(field(1).errors, null);
  assert.equal(field(2).errors.quantity.messageKey, 'folio.post.products.max');
  assert.deepEqual([box.form.valid, box.productRows[1].quantity, box.productsError], [false, 11, null]);
  field(2).setValue(10);
  assert.equal(box.form.valid, true);
  box.step(box.productRows[0], 1);
  assert.deepEqual([box.productRows[0].quantity, field(1).value, field(1).dirty], [1, 1, true]);
  // Giá món không sửa được kể cả khi dịch vụ cho sửa giá: không có ô giá, form không giữ nhóm giá, bảng chỉ hiện số.
  assert.deepEqual([box.priceOptions, box.form.get('productPrices'), box.productRows.map((r) => r.price)], [undefined, null, [1, 1]]);
  assert.equal(/ct-money/.test(readFileSync(join(DIR, 'post-service', 'folio-post-body.component.html'), 'utf8')), false);
  // Ô số lượng là bộ «− n +» của lõi, gắn đúng control của món (một món một dòng).
  assert.match(readFileSync(join(DIR, 'post-service', 'folio-post-body.component.html'), 'utf8'), /<ct-stepper [^>]*\[options\]="quantityOptions\(\)\[p\.productId\]"/);
});

// ── (6) v2.8 (dev 2026-12-10): nút theo LOẠI dịch vụ ⇒ hộp đã chốt loại; một dịch vụ ⇒ tự chọn ─────────────────
test('v2.8: bấm nút loại ⇒ hộp mang typeId, hộp hai cột dialog-xl kể cả loại một dịch vụ; không loại / loại đã mất ⇒ ba cột dialog-2xl; bill khoá ⇒ không mở', () => {
  const { screen, opened } = mainScreen();
  screen.serviceTypes = [{ id: 7, name: 'A', count: 3 }, { id: 3, name: 'B', count: 1 }];
  for (const typeId of [7, 3, undefined, 99]) screen.openPostService(typeId);
  assert.deepEqual(opened.map((o) => [o.data.typeId, o.panel]), [[7, 'dialog-xl'], [3, 'dialog-xl'], [undefined, 'dialog-2xl'], [undefined, 'dialog-2xl']]);
  screen.postState = () => ({ enabled: false });
  screen.openPostService(7);
  assert.equal(opened.length, 4);
});

test('v2.8: loại dịch vụ gom từ ngữ cảnh «service» đã gọi; lỗi nạp ⇒ pha «error», «Tải lại» nạp lại; > 5 loại ⇒ 4 nút + phần «Khác»', () => {
  const Main = probe('main/folio-main.component.ts', ['loadFilterContext', 'retryTypes'], { ALL: -1 });
  const calls = [];
  const screen = Object.assign(new Main(), {
    data: { reservationId: 9 }, roleContext: { currentDepartment: 1 }, destroyed: false, subscriptions: [], serviceTypes: [], typeButtons: [], typeMore: [], typesPhase: 'loading',
    service: { postContext: (...args) => ({ subscribe: (handlers) => { calls.push({ args, ...handlers }); return {}; } }) },
    responseAdapter: { mutation: (res) => ({ ok: res.ok }), payload: (res) => res.data },
    translate: { instant: (k) => k }, cdr: { markForCheck() {} }, overview: null,
  });
  screen.loadFilterContext();
  assert.deepEqual(calls[0].args, [9, 'service'], 'không API mới: cùng cuộc gọi của ô lọc «Dịch vụ»');
  calls[0].next({ ok: false });
  assert.equal(screen.typesPhase, 'error');
  screen.retryTypes();
  assert.equal(screen.typesPhase, 'loading');
  calls[1].error();
  assert.equal(screen.typesPhase, 'error');
  screen.retryTypes();
  const services = [1, 2, 3, 4, 5, 6].map((n) => ({ id: n, name: 'S' + n, serviceTypeId: n, serviceTypeName: 'L' + n }));
  calls[2].next({ ok: true, data: { rooms: [], services } });
  assert.deepEqual([screen.typesPhase, screen.serviceTypes.length, screen.typeButtons.map((t) => t.id), screen.typeMore.map((t) => t.id)], ['ready', 6, [1, 2, 3, 4], [5, 6]]);
  screen.loadFilterContext(); calls[3].next({ ok: false });
  screen.loadFilterContext(); calls[4].error();
  assert.deepEqual([screen.typesPhase, screen.typeButtons.length], ['ready', 4], 'đọc lại ngầm mà lỗi: giữ các nút đang dùng được');
});

test('M1: đọc lại Folio của đơn: Folio đang xem ngoài trang thẻ nhận trạng thái sổ mới; có trong trang thẻ hoặc đang chờ bill thì không đụng', () => {
  const Main = probe('main/folio-main.component.ts', ['loadFilterContext'], { ALL: -1 });
  const run = (more) => {
    let handlers;
    const screen = Object.assign(new Main(), {
      data: { reservationId: 9 }, roleContext: { currentDepartment: 1 }, destroyed: false, subscriptions: [], typesPhase: 'ready', selectedKey: 12, billStale: false, lastCard: { folioKey: 12, isClosed: true, balance: 5 }, get card() { return this.lastCard; },
      overview: { folios: [{ folioKey: 10 }], pages: [{ page: 1, balance: 700 }] }, syncRail() {}, syncBill() {},
      service: { postContext: () => ({ subscribe: (h) => { handlers = h; return {}; } }) }, responseAdapter: { mutation: (res) => ({ ok: res.ok }), payload: (res) => res.data }, translate: { instant: (k) => k }, cdr: { markForCheck() {} }, ...more,
    });
    screen.loadFilterContext();
    handlers.next({ ok: true, data: { rooms: [{ folioKey: 12, isClosed: false }], services: [] } });
    return [screen.lastCard.isClosed, screen.lastCard.balance];
  };
  assert.deepEqual(run({}), [false, 700]);
  assert.deepEqual(run({ billStale: true }), [true, 5]);
  assert.deepEqual(run({ overview: { folios: [{ folioKey: 12 }], pages: [] } }), [true, 5]);
});

test('v2.8: loại chỉ có MỘT dịch vụ ⇒ tự chọn đúng dịch vụ đó (không đánh dấu đã chạm); loại nhiều dịch vụ / không loại / đã có dịch vụ ⇒ không đụng', () => {
  const Post = probe('post-service/folio-post-service-form.component.ts', ['preselectSingle']);
  const run = (lockedType, selectedService = null, serviceId = undefined) => {
    const box = Object.assign(new Post(), {
      data: { serviceId }, lockedType, selectedService, context: { services: [{ id: 1, serviceTypeId: 7 }, { id: 2, serviceTypeId: 3 }, { id: 3, serviceTypeId: 7 }] }, form: fakeForm({ serviceId: null }),
    });
    box.preselectSingle();
    return box.form.get('serviceId');
  };
  assert.deepEqual([run({ id: 3 }).value, run({ id: 3 }).pristine], [2, true]);
  assert.equal(run({ id: 7 }).value, null);
  assert.equal(run(null).value, null);
  assert.equal(run({ id: 3 }, { id: 2 }).value, null);
  assert.equal(run({ id: 7 }, null, 3).value, 3, 'mục dịch vụ ghi tay của loại tiền phòng ⇒ chọn sẵn đúng dịch vụ đã bấm');
  assert.equal(run({ id: 7 }, null, 2).value, null, 'dịch vụ không thuộc loại đã chốt ⇒ bỏ qua');
});
