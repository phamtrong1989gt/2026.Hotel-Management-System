// folio-today-work.test.mjs — nhãn «Hôm nay: n việc» ở Màn Folio (F-08-01 R-08-01-39): lọc việc về tiền (`folio/main/folio-today-work.util.ts`), chữ trên dòng việc (dịch bằng tệp vi.json THẬT) và lớp nối
// (`folio/main/folio-today-work.ts`) chạy với màn giả ghi lại mọi lời gọi. Phần chuyển Folio rồi mới mở hộp thu nằm ở `folio-money-path.test.mjs`.
//   Chạy: `node --test scripts/tests/folio-today-work.test.mjs`.
import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from './_component-source.mjs';
import { join } from 'node:path';
import { APP, ROOT, loadTs } from './_ts-loader.mjs';

const MAIN = join(APP, 'features', 'main');
const DIR = process.env.FOLIO_FE_DIR || join(MAIN, 'folio');
const CORE_MONEY = readFileSync(join(ROOT, '..', '..', '..', '0.Core', 'src', 'Core', 'FE', 'platform', 'core', 'utils', 'money.util.ts'), 'utf8');
const KINDS = ['overdue', 'checkOut', 'notArrived', 'roomCharge', 'assign', 'guestArriving', 'checkIn', 'guestStaying', 'hold', 'unsettled', 'declaration', 'roomMoney'];
const TODAY = '2026-12-29';

let u; let block; let Today;
const loaded = [];
after(() => loaded.forEach((x) => x.cleanup()));
before(async () => {
  const load = async (path, stubs) => { const x = await loadTs(path, { stubs }); loaded.push(x); return x.mod; };
  const money = { '@core/utils/money.util': CORE_MONEY };
  u = await load(join(DIR, 'main', 'folio-today-work.util.ts'), money);
  block = await load(join(MAIN, 'reservation', 'detail', 'parts', 'today-work.util.ts'), money);
  Today = (await load(join(DIR, 'main', 'folio-today-work.ts'), {
    ...money,
    '../../../shared/stable-load.util': 'export class LoadGate { on = false; start() { this.on = true; } stop() { this.on = false; } dispose() { this.gone = true; } }',
    '../folio.util': "export const mustStop = (destroyed: boolean, turn: unknown, now: unknown, other: boolean) => destroyed || turn !== now || other;",
    '../../../shared/pms-links': `export const canOpenReservation = (h: any) => h.hasRole('Detail');
      export const reservationRoleKey = () => ({ UndoCheckOut: 'UndoCheckOut', UndoCancel: 'UndoCancel', UndoCheckIn: 'UndoCheckIn' });
      export const openReservationUndo = (h: any, room: any, order: any, changed: any) => h.undo(room, order, changed);`,
  })).FolioTodayWork;
});

const dicts = Object.assign({}, ...['reservation', 'folio'].map((name) => JSON.parse(readFileSync(join(MAIN, name, 'i18n', 'vi.json'), 'utf8'))));
const t = (key, params = {}) => {
  const text = key.split('.').reduce((node, part) => node?.[part], dicts);
  assert.equal(typeof text, 'string', `thiếu nhãn ${key}`);
  return text.replace(/\{\{(\w+)\}\}/g, (_, name) => { assert.ok(name in params, `${key} thiếu tham số ${name}`); return String(params[name]); });
};
const room = (id, due = null, more = {}) => ({ reservationRoomId: id, roomCode: String(100 + id), roomTypeName: 'Deluxe', status: 3, statusDateSystem: null, due, ...more });
const item = (kind, rooms, more = {}) => ({ kind: KINDS.indexOf(kind), required: true, amount: null, since: null, rooms, ...more });
const dto = (...items) => ({ reservationId: 9, systemDate: `${TODAY}T00:00:00`, isRelevant: true, items });
const ALL = { postRoom: true, pay: true, payAll: true, undo: () => true };
const NONE = { postRoom: false, pay: false, payAll: false, undo: () => false };
const works = (items, rights = ALL) => u.folioTodayWork(dto(...items), rights)?.items ?? [];
const row = (one) => block.workRow(one, TODAY, t);

test('chỉ giữ việc về tiền; không còn việc nào về tiền ⇒ không vẽ nhãn, không báo «đã xong»', () => {
  const every = KINDS.map((k) => item(k, [room(1, 500000)], { amount: 500000 }));
  assert.deepEqual(works(every).map((x) => x.kind), ['overdue', 'checkOut', 'roomCharge', 'unsettled', 'roomMoney']);
  const others = KINDS.filter((k) => !['overdue', 'checkOut', 'roomCharge', 'unsettled', 'roomMoney'].includes(k)).map((k) => item(k, [room(1)]));
  assert.equal(u.folioTodayWork(dto(...others), ALL), null);
  assert.equal(u.folioTodayWork(dto(), ALL), null);
  assert.equal(u.folioTodayWork(null, ALL), null);
});

test('đến hạn trả: chỉ nêu phòng còn nợ; hết nợ thì không phải việc thu', () => {
  const [one] = works([item('checkOut', [room(1, 0), room(2, 700000)], { amount: 700000 })]);
  const r = row(one);
  assert.deepEqual([r.title, r.detail, r.action, r.actionIcon, r.actionAria], ['Đến hạn trả hôm nay', 'P.102 · còn thiếu 700.000', 'Thanh toán', 'payments', 'Thanh toán: P.102']);
  assert.deepEqual(works([item('checkOut', [room(1, 0), room(3)])]), []);
});

test('nhiều Folio còn nợ mà đơn còn phòng ở lại: thu lần lượt, nói rõ bắt đầu từ đâu, KHÔNG mở hộp cả đơn', () => {
  const [one] = works([item('overdue', [room(1, 300000), room(2, 400000)], { amount: 700000, since: '2026-12-27T12:00:00' })]);
  const r = row(one);
  assert.deepEqual([one.button.op, r.title, r.detail, r.action], ['pay', 'Quá hạn trả từ 27/12', 'P.101, P.102 · còn thiếu 700.000 · thu lần lượt, bắt đầu từ P.101', 'Thanh toán']);
  assert.deepEqual(u.dueFolios(one), [1, 2]);
});

test('trả các phòng này xong là hết đơn: từ hai Folio nợ thì thu cả đơn một lần; không có quyền đó thì thu lần lượt; một Folio nợ thì hộp Thanh toán thường', () => {
  const last = item('checkOut', [room(1, 0), room(2, 400000)], { amount: 5400000, sharedFolio: true, closesOrder: true });
  const [both] = works([last]);
  assert.deepEqual([both.button.op, both.allowed, row(both).detail, row(both).action], ['payAll', true, 'Sổ quỹ chung, P.102 · còn thiếu 5.400.000', 'Thanh toán cả đơn']);
  const [byTurn] = works([last], { ...ALL, payAll: false });
  assert.deepEqual([byTurn.button.op, u.dueFolios(byTurn), row(byTurn).detail], ['pay', [0, 2], 'Sổ quỹ chung, P.102 · còn thiếu 5.400.000 · thu lần lượt, bắt đầu từ Sổ quỹ chung']);
  const [single] = works([item('checkOut', [room(1, 0), room(2, 0)], { amount: 5000000, sharedFolio: true, closesOrder: true })]);
  assert.deepEqual([single.button.op, u.dueFolios(single), row(single).detail], ['pay', [0], 'Sổ quỹ chung · còn thiếu 5.000.000']);
  assert.equal(works([last], { ...NONE, payAll: true })[0].allowed, true, 'chỉ cần quyền của hộp cả đơn');
});

test('đơn đang giữ tiền của khách ở bill khác ⇒ KHÔNG mời thu (thu hai lần), đưa tới nơi đang giữ; kể cả khi thu được cả đơn', () => {
  const [deposit] = works([item('checkOut', [room(1, 0), room(2, 1500000)], { amount: 1500000, held: 2000000, closesOrder: true })], NONE);
  const r = row(deposit);
  assert.deepEqual([deposit.button.op, deposit.allowed, u.viewFolio(deposit), r.action, r.detail], ['view', true, 0, 'Xem Folio', 'P.102 · còn thiếu 1.500.000 · đơn đang giữ 2.000.000 của khách · chuyển sang nơi còn nợ trước khi thu thêm']);
  const [both] = works([item('checkOut', [room(1, 100), room(2, 200)], { amount: 300, held: 50, heldFolioReservationRoomId: 2, closesOrder: true })]);
  assert.deepEqual([both.button.op, u.viewFolio(both)], ['view', 2], 'hộp cả đơn cũng thu thêm nên không mời');
  assert.deepEqual(works([item('checkOut', [room(1, 0)], { held: 50 })]), [], 'không nợ thì không phải việc thu');
});

test('hết nợ mà còn dư tiền khách ⇒ «Hoàn tiền» ở đúng nơi còn dư, nói rõ hoàn xong mới trả phòng được; đơn còn phòng ở lại thì nhắc chuyển được sang phòng khác', () => {
  const [one] = works([item('checkOut', [room(1, 0), room(2, -300000)], { amount: -300000, refundable: true })], { ...NONE, pay: true });
  const r = row(one);
  assert.deepEqual([one.button.op, one.allowed, u.dueFolios(one)], ['refund', true, [2]]);
  assert.deepEqual([r.title, r.detail, r.action, r.actionIcon, r.actionAria], ['Đến hạn trả hôm nay, còn dư tiền khách', 'P.102 · còn dư 300.000 · hoàn hoặc chuyển sang phòng khác xong mới trả phòng được', 'Hoàn tiền', 'undo', 'Hoàn tiền: P.102']);
  const [shared] = works([item('checkOut', [room(1, 0)], { amount: -5000, sharedFolio: true, closesOrder: true, refundable: true })]);
  assert.deepEqual([row(shared).detail, u.dueFolios(shared)], ['Sổ quỹ chung · còn dư 5.000 · hoàn xong mới trả phòng được', [0]]);
});

test('máy chủ báo chưa hoàn thẳng được ⇒ KHÔNG mời hoàn, mở Folio để xem; phòng quá hạn thì nhắc gia hạn trước', () => {
  const [late] = works([item('overdue', [room(1, 0), room(2, -5000)], { amount: -5000, since: '2026-12-27T12:00:00' })], NONE);
  assert.deepEqual([late.button.op, late.allowed, u.viewFolio(late), row(late).title, row(late).action], ['view', true, 2, 'Quá hạn trả từ 27/12, còn dư tiền khách', 'Xem Folio']);
  assert.equal(row(late).detail, 'P.102 · còn dư 5.000 · gia hạn phòng trước, tiền dư có thể trả cho đêm ở thêm');
  const [moved] = works([item('checkOut', [room(1, -5000)], { amount: -5000, closesOrder: true })]);
  assert.deepEqual([moved.button.op, row(moved).detail], ['view', 'P.101 · còn dư 5.000 · chưa hoàn thẳng được, xem lại các khoản đã thu']);
});

test('mọi bill đã cân mà tiền tính cho phòng còn lệch ⇒ việc trả phòng không nêu, việc riêng «Xem Folio» tới đúng Folio máy chủ chỉ ra, không cần quyền ghi tiền', () => {
  const list = [item('checkOut', [room(1, 0), room(2, 0)]), item('roomMoney', [room(1, -100000), room(2, 500000)], { folioReservationRoomId: 2 })];
  const [one, ...rest] = works(list, NONE);
  assert.deepEqual([rest, one.kind, one.button.op, one.allowed, u.viewFolio(one)], [[], 'roomMoney', 'view', true, 2]);
  assert.deepEqual([row(one).title, row(one).detail, row(one).action, row(one).actionIcon], ['Phòng phải trả, tiền thu chưa khớp', 'P.101 thừa 100.000, P.102 thiếu 500.000 · chia lại khoản đã thu giữa các phòng', 'Xem Folio', 'visibility']);
  assert.equal(u.viewFolio(works([item('roomMoney', [room(2, 500000)])])[0]), 0, 'phí nằm ở sổ quỹ chung thì mở sổ quỹ chung, không mở Folio trống của phòng');
  const s = screen({ items: [item('roomMoney', [room(1, 500000)], { folioReservationRoomId: 2 })], roles: ['Detail'] }); s.today.act(s.item());
  assert.deepEqual([s.calls, s.state.then], [[['folio', 2]], undefined], 'chỉ xem, không mở hộp thu');
});

test('nhiều nơi còn dư: hoàn lần lượt, sổ quỹ chung trước; KHÔNG dùng hộp cả đơn; thiếu quyền ghi tiền thì khoá nút', () => {
  const list = [item('checkOut', [room(1, -100000), room(2, 0), room(3, -50000)], { amount: -250000, sharedFolio: true, closesOrder: true, refundable: true })];
  const [all] = works(list);
  assert.deepEqual([all.button.op, u.dueFolios(all), row(all).detail], ['refund', [0, 1, 3], 'Sổ quỹ chung, P.101, P.103 · còn dư 250.000 · hoàn lần lượt, bắt đầu từ Sổ quỹ chung']);
  assert.equal(works(list, { ...NONE, payAll: true })[0].allowed, false);
});

test('còn phòng nợ thì thu trước: phòng đang dư không nằm trong việc thu, và ngược lại', () => {
  const [owes] = works([item('checkOut', [room(1, -100000), room(2, 400000)], { amount: 400000 })]);
  assert.deepEqual([owes.button.op, u.dueFolios(owes), row(owes).detail], ['pay', [2], 'P.102 · còn thiếu 400.000']);
  const [credit] = works([item('checkOut', [room(1, -100000), room(2, 400000)], { amount: -100000, refundable: true })]);
  assert.deepEqual([credit.button.op, u.dueFolios(credit)], ['refund', [1]]);
});

test('sổ đã đóng: phòng đóng hôm nay ⇒ Hoàn tác; đóng từ hôm trước ⇒ Xem Folio; chỉ sổ quỹ chung mà không rõ phòng ⇒ xem, nhắc hoàn tác trong đơn', () => {
  const closed = (id, day) => room(id, null, { status: 4, statusDateSystem: day });
  const [today] = works([item('unsettled', [closed(1, TODAY)], { amount: 90000 })]);
  assert.deepEqual([today.button, today.allowed, row(today).action, row(today).detail], [undefined, true, 'Hoàn tác', 'P.101 · còn thiếu 90.000 · hoàn tác để mở lại sổ']);
  const [old] = works([item('unsettled', [closed(1, '2026-12-28')], { amount: 90000 })], NONE);
  assert.deepEqual([old.button.op, old.allowed, row(old).action, row(old).detail], ['view', true, 'Xem Folio', 'P.101 · còn thiếu 90.000 · đóng từ hôm trước, không hoàn tác được']);
  assert.equal(u.viewFolio(old), 1);
  assert.equal(u.viewFolio(works([item('unsettled', [closed(1, '2026-12-28')], { amount: 90000, sharedFolio: true })])[0]), 0, 'sổ quỹ chung đứng đầu dòng thì mở sổ quỹ chung');
  const [shared] = works([item('unsettled', [], { amount: 50000, sharedFolio: true })], NONE);
  assert.deepEqual([shared.allowed, row(shared).action, row(shared).detail], [true, 'Xem Folio', 'Sổ quỹ chung · còn thiếu 50.000 · vào đơn hoàn tác một phòng để mở lại sổ']);
});

test('quyền: mỗi nút theo đúng quyền của hộp nó mở; hoàn tác xét quyền của TỪNG loại phòng', () => {
  const list = [item('checkOut', [room(1, 1000)], { amount: 1000 }), item('roomCharge', [room(1)]), item('unsettled', [room(2, null, { status: 2, statusDateSystem: TODAY })], { amount: 1 })];
  const allowed = (rights) => works(list, { ...NONE, ...rights }).map((x) => x.allowed);
  assert.deepEqual(allowed({}), [false, false, false], 'thiếu quyền vẫn thấy việc, chỉ không có nút');
  assert.deepEqual(allowed({ pay: true }), [true, false, false]);
  assert.deepEqual(allowed({ postRoom: true }), [false, true, false]);
  assert.deepEqual(allowed({ undo: (k) => k === 'UndoCancel' }), [false, false, true]);
  assert.deepEqual(allowed({ undo: (k) => k === 'UndoCheckOut' }), [false, false, false], 'phòng đã huỷ cần quyền hoàn tác Huỷ');
});

test('trang phải thu / phải hoàn: trang đang xem nếu còn nợ, không thì trang nợ đầu tiên; bỏ trang đã huỷ; không trang nào nợ ⇒ null', () => {
  const pages = (...balances) => balances.map(([page, balance]) => ({ page, balance, count: 1, hasInfo: false }));
  assert.equal(u.duePage(pages([1, 100], [2, 200]), 2, false), 2);
  assert.equal(u.duePage(pages([3, 50], [2, 200], [1, 0]), 1, false), 2);
  assert.equal(u.duePage(pages([1, -100], [2, 0], [100, 500]), 1, false), null);
  assert.equal(u.duePage(pages([1, -100], [2, -200]), 2, true), 2);
  assert.equal(u.duePage(pages([3, -50], [2, -200], [1, 0]), 1, true), 2);
  assert.equal(u.duePage(pages([1, 100], [2, 0], [100, -500]), 1, true), null);
});

// ───────────── Lớp nối ─────────────
const CLOSED = (id, status = 4) => ({ id, status, statusDateSystem: TODAY });
/** Màn giả: `roles` = quyền có; `pages` = thẻ Trang của Folio đang xem; `known` = Folio màn biết. */
function screen({ roles = ['Detail', 'PostRoomCharge', 'PostPayment', 'PostPaymentAllBills', 'UndoCheckOut', 'UndoCancel'], items = [], pages = [{ page: 1, balance: 700000 }], known = [0, 1, 2], payOk = true, undoOk = true } = {}) {
  const calls = []; const pending = { work: [], room: [] };
  const state = { destroyed: false, busy: false, hotel: 5 };
  const links = { roleContext: { get currentDepartment() { return state.hotel; } }, hasRole: (k) => roles.includes(k), undo: (r, order, changed) => { calls.push(['undo', r.id, order]); state.changed = changed; return undoOk; } };
  const ask = (kind) => (id) => ({ subscribe: (o) => { calls.push([kind, id]); pending[kind].push(o); return { unsubscribe: () => calls.push([`stop-${kind}`]) }; } });
  const host = {
    service: { todayWork: ask('work'), room: ask('room') }, links: () => links, reservationId: () => 9, bookingReference: () => 'BK-1', destroyed: () => state.destroyed, busy: () => state.busy, pages: () => pages, page: () => 1,
    roleKey: () => ({ PostRoomCharge: 'PostRoomCharge', PostPayment: 'PostPayment', PostPaymentAllBills: 'PostPaymentAllBills' }),
    read: (r) => (r.status ? r.data : null), warn: (k) => calls.push(['warn', k]), changed: () => { state.painted = (state.painted ?? 0) + 1; },
    openRoomDue: () => calls.push(['roomDue']), openPayAll: () => calls.push(['payAll']), written: () => calls.push(['written']), reloadFolios: () => calls.push(['reload-folios']),
    showFolio: (key, then) => { calls.push(['folio', key]); if (!known.includes(key)) return false; state.then = then; return true; }, payBill: (page, refund) => { calls.push([refund ? 'refund' : 'pay', page]); return payOk; },
  };
  const today = new Today(host);
  today.load();
  pending.work.at(-1)?.next({ status: true, data: dto(...items) });
  calls.length = 0;
  return { today, calls, pending, state, item: (i = 0) => today.work.items[i] };
}

test('thiếu quyền xem đơn ⇒ không gọi API, không nhãn; có quyền ⇒ đọc theo đúng đơn', () => {
  const none = screen({ roles: ['PostPayment'] });
  none.today.load();
  assert.deepEqual([none.calls, none.pending.work.length, none.today.work, none.today.state], [[], 0, null, 'ready']);
  const s = screen(); s.today.load();
  assert.deepEqual(s.calls, [['stop-work'], ['work', 9]], 'lượt trước bị bỏ để kết quả cũ không đè');
});

test('mỗi việc một hộp: tiền phòng, thu cả đơn, thu ở Folio còn nợ, xem Folio', () => {
  const s = screen({ items: [item('roomCharge', [room(1)]), item('checkOut', [room(1, 5), room(2, 5)], { amount: 10, closesOrder: true }), item('unsettled', [room(2, null, { status: 4, statusDateSystem: '2026-12-01' })], { amount: 5 })] });
  for (const i of [0, 1, 2]) s.today.act(s.today.work.items[i]);
  assert.deepEqual(s.calls, [['roomDue'], ['payAll'], ['folio', 2]]);
  const held = screen({ items: [item('checkOut', [room(2, 5)], { amount: 5, held: 9 })] }); held.today.act(held.item());
  assert.deepEqual([held.calls, held.state.then], [[['folio', 0]], undefined], 'tới nơi đang giữ tiền, không mở hộp thu');
  assert.equal(s.state.then, undefined, 'chỉ xem thì không mở hộp nào sau khi tới Folio');
});

test('thu tiền: tới Folio đứng đầu, bill về rồi mới mở hộp ở trang còn nợ', () => {
  const s = screen({ items: [item('checkOut', [room(1, 0), room(2, 700000)], { amount: 700000 })], pages: [{ page: 1, balance: 0 }, { page: 3, balance: 700000 }] });
  s.today.act(s.item());
  assert.deepEqual(s.calls, [['folio', 2]], 'chưa có bill thì chưa mở');
  s.state.then();
  assert.deepEqual(s.calls, [['folio', 2], ['pay', 3]]);
});

test('hoàn tiền: tới Folio đứng đầu, bill về rồi mới mở hộp Hoàn tiền ở trang còn dư; vừa có người hoàn xong ⇒ báo, không mở', () => {
  const items = [item('checkOut', [room(1, 0), room(2, -300000)], { amount: -300000, refundable: true })];
  const s = screen({ items, pages: [{ page: 1, balance: 0 }, { page: 2, balance: 40 }, { page: 3, balance: -300000 }] });
  s.today.act(s.item());
  assert.deepEqual(s.calls, [['folio', 2]], 'chưa có bill thì chưa mở');
  s.state.then();
  assert.deepEqual(s.calls, [['folio', 2], ['refund', 3]]);
  const done = screen({ items, pages: [{ page: 1, balance: 0 }] }); done.today.act(done.item()); done.state.then();
  assert.deepEqual(done.calls.slice(0, 2), [['folio', 2], ['warn', 'folio.today.stale']]);
});

test('vừa có người thu xong, sổ vừa đóng, hoặc màn không biết Folio ⇒ báo và đọc lại danh sách, không mở hộp thu 0 đồng', () => {
  const items = [item('checkOut', [room(2, 700000)], { amount: 700000 })];
  const paid = screen({ items, pages: [{ page: 1, balance: 0 }] }); paid.today.act(paid.item()); paid.state.then();
  assert.deepEqual(paid.calls, [['folio', 2], ['warn', 'folio.today.stale'], ['reload-folios'], ['stop-work'], ['work', 9]]);
  const locked = screen({ items, payOk: false }); locked.today.act(locked.item()); locked.state.then();
  assert.deepEqual(locked.calls.slice(0, 3), [['folio', 2], ['pay', 1], ['warn', 'folio.today.stale']]);
  const unknown = screen({ items, known: [1] }); unknown.today.act(unknown.item());
  assert.deepEqual(unknown.calls.slice(0, 2), [['folio', 2], ['warn', 'folio.today.stale']]);
  assert.ok(t('folio.today.stale'));
});

test('hoàn tác: đọc lại phòng rồi mở hộp; ghi xong thì màn nạp lại; phòng đã đổi trạng thái hoặc đọc lỗi ⇒ báo', () => {
  const closed = (id, status = 4) => room(id, null, { status, statusDateSystem: TODAY });
  const items = [item('unsettled', [closed(1, 2), closed(2)], { amount: 5 })];
  const s = screen({ items, roles: ['Detail', 'UndoCheckOut'] });
  s.today.act(s.item());
  assert.deepEqual([s.calls, s.today.locked], [[['room', 2]], true], 'phòng đầu tiên CÓ quyền hoàn tác; đang đọc thì khoá nút');
  s.today.act(s.item());
  assert.equal(s.calls.length, 1, 'bấm lặp bị bỏ');
  s.pending.room[0].next({ status: true, data: CLOSED(2) });
  assert.deepEqual([s.calls.at(-1), s.today.locked], [['undo', 2, { bookingReference: 'BK-1', systemDate: TODAY }], false]);
  s.state.changed();
  assert.deepEqual(s.calls.slice(-2), [['reload-folios'], ['written']], 'sổ vừa mở lại: đọc lại Folio nào còn đóng, không thì nút Thanh toán sau đó vẫn bị chặn');
  const after1 = (reply) => { const x = screen({ items: [item('unsettled', [closed(2)], { amount: 5 })] }); x.today.act(x.item()); reply(x.pending.room[0], x); return x; };
  const back = after1((r) => r.next({ status: true, data: CLOSED(2, 3) }));
  assert.deepEqual(back.calls.slice(1, 2), [['warn', 'folio.today.stale']], 'người khác vừa hoàn tác, phòng đã về đang ở: không mở «Hoàn tác Check-in»');
  const lost = after1((r) => r.error());
  assert.deepEqual([lost.calls.slice(1, 2), lost.today.locked], [[['warn', 'folio.today.stale']], false]);
  const gone = after1((r, x) => { x.state.destroyed = true; r.next({ status: true, data: CLOSED(2) }); });
  assert.deepEqual(gone.calls, [['room', 2]], 'đã đóng màn');
});

test('đang mở hộp khác hoặc không có quyền ⇒ bấm không làm gì', () => {
  const s = screen({ items: [item('roomCharge', [room(1)])] });
  s.state.busy = true; s.today.act(s.item()); assert.deepEqual([s.calls, s.today.locked], [[], true]);
  const no = screen({ items: [item('roomCharge', [room(1)])], roles: ['Detail'] }); no.today.act(no.item()); assert.deepEqual(no.calls, []);
  const ops = (...roles) => screen({ roles: ['Detail', ...roles], items: [item('roomCharge', [room(1)]), item('checkOut', [room(1, 5), room(2, 5)], { amount: 10, closesOrder: true })] }).today.work.items.map((x) => [x.button?.op ?? x.kind, x.allowed]);
  assert.deepEqual(ops('PostRoomCharge'), [['roomCharge', true], ['pay', false]]);
  assert.deepEqual(ops('PostPayment'), [['roomCharge', false], ['pay', true]]);
  assert.deepEqual(ops('PostPaymentAllBills'), [['roomCharge', false], ['payAll', true]]);
});

test('đọc lỗi ⇒ nhãn «chưa tải được», không giữ danh sách cũ; tải lại vẽ khung chờ và không gọi chồng; đổi khách sạn giữa chừng ⇒ bỏ kết quả', () => {
  const s = screen({ items: [item('roomCharge', [room(1)])] });
  s.today.load();
  assert.equal(s.today.work.items.length, 1, 'đang đọc lại thì giữ nhãn cũ');
  s.pending.work.at(-1).error();
  assert.deepEqual([s.today.state, s.today.work], ['error', null]);
  s.today.load(); s.pending.work.at(-1).next({ status: false }); assert.equal(s.today.state, 'error', 'phản hồi không OK cũng là lỗi');
  s.today.retry(); s.today.retry();
  assert.deepEqual([s.today.state, s.today.gate.on, s.pending.work.length], ['loading', true, 4]);
  s.pending.work.at(-1).next({ status: true, data: dto(item('roomCharge', [room(1)])) });
  assert.deepEqual([s.today.state, s.today.gate.on, s.today.work.items.length], ['ready', false, 1]);
  s.today.load(); s.state.hotel = 6; s.pending.work.at(-1).next({ status: true, data: dto() });
  assert.equal(s.today.work.items.length, 1);
  s.calls.length = 0; s.today.dispose(); assert.deepEqual(s.calls, [['stop-work']]);
});

test('màn thật nối đủ: khối ở cuối hàng nhãn sau tiêu đề, đúng tiêu đề bảng nổi, mở màn thì đọc, đóng màn thì dừng', () => {
  const html = readFileSync(join(DIR, 'main', 'folio-main.component.html'), 'utf8');
  const tag = /<app-today-work[^>]*\/>/.exec(html)?.[0] ?? '';
  for (const part of ['[work]="today.work"', '[state]="today.state"', '[locked]="today.locked"', 'headingKey="folio.today.heading"', '(act)="today.act($event)"', '(retry)="today.retry()"', 'today.gate.shown']) assert.ok(tag.includes(part), part);
  assert.ok(html.indexOf('folio.main.autoMove') < html.indexOf('<app-today-work') && html.indexOf('<app-today-work') < html.indexOf('header-actions'), 'về sau đơn nên đứng cuối hàng nhãn');
  const block = readFileSync(join(MAIN, 'reservation', 'detail', 'parts', 'today-work.component.ts'), 'utf8');
  assert.match(block, /headingKey = input\('reservation\.today\.heading'\)/, 'hộp đơn không đặt thì giữ tiêu đề cũ');
  assert.match(block, /return this\.t\(this\.headingKey\(\), \{ day:/);
  assert.equal(t('folio.today.heading', { day: 'T3 29/12' }), 'Việc về tiền hôm nay · T3 29/12');
  const code = readFileSync(join(DIR, 'main', 'folio-main.component.ts'), 'utf8');
  assert.match(code, /ngOnInit\(\): void \{[\s\S]*?this\.today\.load\(\);\n  \}/);
  assert.match(code, /payBill: \(page, refund\) => this\.payBill\(page, refund\), reloadFolios: \(\) => this\.loadFilterContext\(\), written: \(\) => this\.afterWrite\(\),/);
  assert.match(code, /onDestroy\(\(\) => \{[\s\S]*?this\.today\.dispose\(\);/);
  assert.match(code, /busy: \(\) => this\.childOpen > 0 \|\| this\.cancelOpening !== null \|\| this\.billStale/);
  assert.match(code, /providers: \[FolioService, ReservationService\]/);
});
