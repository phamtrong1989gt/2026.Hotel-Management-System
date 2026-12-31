// reservation-today-work.test.mjs — phần chữ và chia nhóm của khối «Hôm nay: n việc» (`reservation/detail/parts/today-work.util.ts`), dịch bằng tệp vi.json thật.
//   Chạy: `node --test scripts/tests/reservation-today-work.test.mjs`.
import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import { loadTs, ROOT } from './_ts-loader.mjs';
import { DIR } from './_box-harness.mjs';

const CORE_MONEY = join(ROOT, '..', '..', '..', '0.Core', 'src', 'Core', 'FE', 'platform', 'core', 'utils', 'money.util.ts');

let u;
let cleanup = () => {};
const dict = JSON.parse(readFileSync(join(DIR, 'i18n/vi.json'), 'utf8'));
const t = (key, params = {}) => {
  const text = key.split('.').reduce((node, part) => node?.[part], dict);
  assert.equal(typeof text, 'string', `thiếu nhãn ${key}`);
  return text.replace(/\{\{(\w+)\}\}/g, (_, name) => { assert.ok(name in params, `${key} thiếu tham số ${name}`); return String(params[name]); });
};
const room = (id, roomCode, roomTypeName = 'Deluxe') => ({ reservationRoomId: id, roomCode, roomTypeName, undo: 'UndoCheckOut' });
const item = (kind, more = {}) => ({ kind, required: true, rooms: [room(1, '201')], amount: null, since: null, allowed: true, ...more });
const row = (kind, more) => u.workRow(item(kind, more), '2026-12-28', t);

before(async () => { const loaded = await loadTs(join(DIR, 'detail/parts/today-work.util.ts'), { stubs: { '@core/utils/money.util': readFileSync(CORE_MONEY, 'utf8') } }); u = loaded.mod; cleanup = loaded.cleanup; });
after(() => cleanup());

test('mọi loại việc đều có tiêu đề và nhãn nút', () => {
  for (const kind of ['overdue', 'checkOut', 'notArrived', 'roomCharge', 'assign', 'guestArriving', 'checkIn', 'guestStaying', 'hold', 'unsettled', 'declaration', 'roomMoney']) {
    const r = row(kind, { since: '2026-12-27T18:00' });
    assert.ok(r.title && r.action && r.icon && r.actionIcon, kind);
  }
});

test('tiền đêm ghi ngày hệ thống và tổng tiền; đến hạn trả ghi số còn thiếu, đủ tiền thì không ghi', () => {
  const charge = row('roomCharge', { rooms: [room(1, '201'), room(2, '203')], amount: 1700000 });
  assert.equal(charge.title, 'Chưa ghi tiền đêm 28/12');
  assert.equal(charge.detail, 'P.201, P.203 · 1.700.000');
  assert.equal(row('checkOut', { amount: 1200000 }).detail, 'P.201 · còn nợ 1.200.000');
  assert.equal(row('checkOut', { amount: 0 }).detail, 'P.201');
});

test('đến hạn trả đã hết nợ mà còn dư tiền khách: tiêu đề và số nói rõ còn dư, nút Check-out vẫn chỉ nói về phòng', () => {
  const credit = row('checkOut', { amount: -300000, sharedFolio: true });
  assert.deepEqual([credit.title, credit.detail, credit.action, credit.actionAria], ['Đến hạn trả hôm nay, khách còn thừa tiền', 'P.201 · khách thừa 300.000 · gồm cả sổ quỹ chung', 'Check-out', 'Check-out: P.201']);
  const late = row('overdue', { amount: -1, since: '2026-12-26T12:00:00' });
  assert.deepEqual([late.title, late.detail], ['Quá hạn trả từ 26/12, khách còn thừa tiền', 'P.201 · khách thừa 1']);
  assert.equal(row('roomCharge', { amount: -1 }).title, 'Chưa ghi tiền đêm 28/12', 'việc không nói về số dư thì tiêu đề không đổi');
});

test('trả các phòng cuối cùng của đơn: tiền có cả sổ quỹ chung thì ghi rõ; nút Check-out vẫn chỉ nói về phòng', () => {
  const last = row('checkOut', { amount: 700000, sharedFolio: true, closesOrder: true });
  assert.deepEqual([last.detail, last.action, last.actionAria], ['P.201 · còn nợ 700.000 · gồm cả sổ quỹ chung', 'Check-out', 'Check-out: P.201']);
});

test('màn khác đặt nút riêng cho việc: nhãn, biểu tượng, câu nhắc theo màn đó; sổ quỹ chung được gọi tên như một nơi phải thu', () => {
  const pay = row('checkOut', { amount: 700000, sharedFolio: true, button: { op: 'pay', label: 'reservation.today.postRoom', icon: 'payments' } });
  assert.deepEqual([pay.action, pay.actionIcon, pay.icon, pay.actionAria], ['Ghi tiền phòng', 'payments', 'logout', 'Ghi tiền phòng: Sổ quỹ chung, P.201']);
  const named = u.workRow(item('checkOut', { amount: 1, sharedFolio: true, button: { op: 'pay', label: 'a', icon: 'b', hint: 'c' } }), '2026-12-28', (key, p) => (key === 'c' ? `nhắc ${p.name}` : key === 'reservation.tx.mainFund' ? 'SQC' : key === 'reservation.label.room' ? `P.${p.code}` : key));
  assert.equal(named.detail, 'SQC, P.201 · reservation.today.due · nhắc SQC', 'câu nhắc nhận tên đứng đầu dòng');
});

test('đã trả / huỷ phòng mà sổ chưa về 0: nêu còn thiếu hay còn dư, nút «Hoàn tác»; không rõ phòng nào thì «Mở Folio»', () => {
  const owe = row('unsettled', { amount: 950000, sharedFolio: true });
  assert.deepEqual([owe.title, owe.detail, owe.action], ['Đã trả hoặc huỷ phòng, còn nợ', 'Sổ quỹ chung, P.201 · còn nợ 950.000 · hoàn tác để mở lại sổ', 'Hoàn tác']);
  const credit = row('unsettled', { amount: -300000 });
  assert.deepEqual([credit.title, credit.detail, credit.action], ['Đã trả hoặc huỷ phòng, khách còn thừa tiền', 'P.201 · khách thừa 300.000 · hoàn tác để mở lại sổ', 'Hoàn tác']);
  const shared = row('unsettled', { amount: 50000, sharedFolio: true, rooms: [] });
  assert.deepEqual([shared.detail, shared.actionAria], ['Sổ quỹ chung · còn nợ 50.000 · hoàn tác để mở lại sổ', 'Mở Folio: Sổ quỹ chung']);
  const old = row('unsettled', { amount: 90000, rooms: [{ ...room(1, '201'), undo: null }] });
  assert.deepEqual([old.detail, old.action], ['P.201 · còn nợ 90.000 · đóng từ hôm trước, không hoàn tác được', 'Mở Folio'], 'không hứa «Hoàn tác» cho phòng không hoàn tác được nữa');
  assert.equal(row('unsettled', { amount: 1, rooms: [{ ...room(1, '201'), undo: null }, room(2, '202')] }).action, 'Hoàn tác', 'còn một phòng hoàn tác được');
  const many = row('unsettled', { amount: 1, sharedFolio: true, rooms: ['301', '302', '303', '304', '305'].map((c, i) => room(i + 1, c)) });
  assert.equal(many.detail, 'Sổ quỹ chung, P.301, P.302, P.303 và 2 phòng khác · còn nợ 1 · hoàn tác để mở lại sổ', 'sổ quỹ chung không tính là phòng');
});

test('tiền thu chưa khớp theo phòng: mỗi phòng một số thiếu / thừa, không cộng chung; cách gỡ theo chiều lệch và theo việc trả xong có hết đơn không', () => {
  const off = (dues, more) => row('roomMoney', { rooms: dues.map((due, i) => ({ ...room(i + 1, String(201 + i)), due })), ...more });
  const short = off([500000]);
  assert.deepEqual([short.title, short.detail, short.action, short.actionAria], ['Phòng phải trả, tiền thu chưa khớp', 'P.201 còn nợ 500.000 · chia khoản đã thu cho phòng, chưa đủ thì thu thêm', 'Mở Folio', 'Mở Folio: P.201 còn nợ 500.000']);
  assert.equal(off([-100000]).detail, 'P.201 thừa 100.000 · chia sang phòng khác hoặc hoàn cho khách');
  assert.equal(off([500000, -100000], { closesOrder: true }).detail, 'P.201 còn nợ 500.000, P.202 thừa 100.000 · chia lại khoản đã thu giữa các phòng');
  assert.equal(off([500000, 1], { closesOrder: true }).detail, 'P.201 còn nợ 500.000, P.202 còn nợ 1 · chia khoản đã thu cho phòng', 'mọi bill đã về 0: không mời thu thêm');
  assert.equal(off([-100000], { closesOrder: true }).detail, 'P.201 thừa 100.000 · huỷ phiếu tính sai phòng rồi ghi lại', 'mọi bill đã về 0: không mời hoàn');
  assert.equal(row('roomMoney', { rooms: [{ ...room(1, null), due: 5 }] }).detail.split(' · ')[0], '1 phòng Deluxe còn nợ 5');
  const many = off([1, 2, 3, 4, 5, 6]);
  assert.ok(many.detail.startsWith('P.201 còn nợ 1, P.202 còn nợ 2, P.203 còn nợ 3, P.204 còn nợ 4 và 2 phòng khác'), many.detail);
  assert.ok(many.fullRooms.endsWith('P.206 còn nợ 6'));
});

test('khai báo lưu trú: tiêu đề theo hạn (quá hạn, còn hạn, chưa có hạn); nêu số khách; có khách chưa có hồ sơ thì chỉ đúng nút «Làm mới dữ liệu» của màn Khai báo', () => {
  const late = row('declaration', { required: false, since: '2026-12-27T23:00', late: true, guestCount: 2, needsRefresh: true, rooms: [room(1, '201'), room(2, '203')] });
  assert.deepEqual([late.title, late.detail, late.action, late.actionAria], ['Quá hạn khai báo lưu trú từ 23:00 27/12', 'P.201, P.203 · 2 khách · bấm «Làm mới dữ liệu» trước', 'Khai báo', 'Khai báo: P.201, P.203']);
  const due = row('declaration', { since: '2026-12-29T08:00', late: false, guestCount: 1, needsRefresh: false });
  assert.deepEqual([due.title, due.detail], ['Khai báo lưu trú trước 08:00 29/12', 'P.201 · 1 khách']);
  const none = row('declaration', { late: false, guestCount: 3, rooms: [room(1, '201'), room(2, '203')] });
  assert.deepEqual([none.title, none.detail], ['Chưa khai báo lưu trú', 'P.201, P.203 · 3 khách']);
  assert.equal(row('declaration', { since: '2026-12-29T08:00', guestCount: 0 }).detail, 'P.201', 'hồ sơ còn là dòng thiếu khách: không ghi «0 khách»');
  for (const lang of ['vi', 'en']) {
    const text = (screen) => JSON.parse(readFileSync(new URL(`../../src/app/features/main/${screen}/i18n/${lang}.json`, import.meta.url), 'utf8'));
    assert.ok(text('reservation').reservation.today.needsRefresh.includes(text('declaration').declaration.refresh.button), `câu nhắc ${lang} phải gọi đúng tên nút của màn Khai báo`);
  }
});

test('việc quá hạn nêu đúng mốc', () => {
  assert.equal(row('overdue', { since: '2026-12-27' }).title, 'Quá hạn trả từ 27/12');
  assert.equal(row('hold', { rooms: [], since: '2026-12-27T18:00' }).title, 'Quá hạn giữ phòng lúc 18:00 27/12');
  assert.equal(row('overdue', { since: '2025-12-31' }).title, 'Quá hạn trả từ 31/12/2025', 'khác năm ngày hệ thống thì ghi đủ năm');
  assert.equal(row('declaration', { since: '2027-01-01T08:00' }).title, 'Khai báo lưu trú trước 08:00 01/01/2027');
});

test('nhiều phòng: nêu bốn tên rồi đếm PHÒNG còn lại, kể cả phòng chưa xếp gộp theo loại', () => {
  const rooms = ['301', '302', '303', '304'].map((c, i) => room(i + 1, c));
  assert.equal(row('roomCharge', { rooms: [...rooms, room(5, '305')] }).detail, 'P.301, P.302, P.303, P.304, P.305');
  const mixed = row('notArrived', { rooms: [...rooms, room(5, null), room(6, null), room(7, null, 'Family')], since: '2026-12-27' });
  assert.equal(mixed.detail, 'P.301, P.302, P.303, P.304 và 3 phòng khác');
  assert.equal(mixed.fullRooms, 'P.301, P.302, P.303, P.304, 2 phòng Deluxe, 1 phòng Family');
});

test('chia nhóm: phải xong trước, nên làm sau; nhóm rỗng không vẽ', () => {
  const work = { date: '2026-12-28', items: [item('guestStaying', { required: false }), item('checkOut'), item('roomCharge')] };
  assert.deepEqual(u.workGroups(work, t).map((g) => [g.key, g.rows.map((r) => r.item.kind)]), [['must', ['checkOut', 'roomCharge']], ['should', ['guestStaying']]]);
  assert.deepEqual(u.workGroups({ date: '2026-12-28', items: [] }, t), []);
  assert.deepEqual(u.workGroups(null, t), []);
});

// ───────────── Nối vào hộp chi tiết đơn (detail/reservation-today-work.ts) ─────────────

const KINDS = ['overdue', 'checkOut', 'notArrived', 'roomCharge', 'assign', 'guestArriving', 'checkIn', 'guestStaying', 'hold', 'unsettled', 'declaration', 'roomMoney'];
const dtoOf = (...items) => ({ reservationId: 9, systemDate: '2026-12-28T00:00:00', isRelevant: true, items });
const dtoItem = (kind, ids = [1], more = {}) => ({ kind: KINDS.indexOf(kind), required: true, amount: null, since: null, rooms: ids.map((id) => ({ reservationRoomId: id, roomCode: `20${id}`, roomTypeName: 'Deluxe', status: kind === 'unsettled' ? 4 : 3, statusDateSystem: '2026-12-28' })), ...more });

test('số của loại việc khớp enum máy chủ; đơn không có gì để theo dõi ⇒ không vẽ; loại lạ ⇒ bỏ qua', () => {
  const source = readFileSync(join(ROOT, '..', 'BE', 'Modules', 'App.Modules.PMS', 'Domain', 'EReservationTodayWork.cs'), 'utf8');
  const server = [...source.matchAll(/^\s+(\w+) = (\d+),/gm)].map((m) => [m[1], Number(m[2])]);
  const same = { hold: 'HoldExpired' };
  assert.deepEqual(server, u.TODAY_WORK_KINDS.map((kind, i) => [same[kind] ?? kind[0].toUpperCase() + kind.slice(1), i]));
  const yes = () => true;
  assert.equal(u.toTodayWork(null, yes), null);
  assert.equal(u.toTodayWork({ ...dtoOf(), isRelevant: false }, yes), null);
  assert.equal(u.toTodayWork({ ...dtoOf(), systemDate: null }, yes), null);
  assert.deepEqual(u.toTodayWork(dtoOf(), yes), { date: '2026-12-28', items: [] });
  const work = u.toTodayWork(dtoOf(dtoItem('roomCharge', [1], { amount: 500000 }), { ...dtoItem('hold', []), kind: 99 }), (kind) => kind !== 'roomCharge');
  assert.equal(u.toTodayWork(dtoOf(dtoItem('unsettled', [], { amount: 5, sharedFolio: true })), yes).items[0].sharedFolio, true);
  assert.deepEqual(work.items, [{ kind: 'roomCharge', required: true, amount: 500000, since: null, allowed: false, rooms: [{ reservationRoomId: 1, roomCode: '201', roomTypeName: 'Deluxe' }] }]);
  assert.deepEqual(u.toTodayWork(dtoOf(dtoItem('declaration', [1], { required: false, since: '2026-12-28T23:00:00', late: true, guestCount: 2, needsRefresh: true })), yes).items[0], { kind: 'declaration', required: false, amount: null, since: '2026-12-28T23:00:00', allowed: true, late: true, guestCount: 2, needsRefresh: true, rooms: [{ reservationRoomId: 1, roomCode: '201', roomTypeName: 'Deluxe' }] });
  const due = u.toTodayWork(dtoOf({ ...dtoItem('checkOut', [1, 2], { closesOrder: true }), rooms: [{ reservationRoomId: 1, due: 0 }, { reservationRoomId: 2, due: null }] }), yes).items[0];
  assert.deepEqual([due.closesOrder, due.rooms.map((r) => r.due), due.held], [true, [0, undefined], undefined], 'số 0 vẫn là số; máy chủ không trả thì không có');
  assert.deepEqual([true, false].map((refundable) => u.toTodayWork(dtoOf(dtoItem('checkOut', [1], { amount: -9, refundable })), yes).items[0].refundable), [true, undefined]);
  const heldOf = (more) => u.toTodayWork(dtoOf(dtoItem('checkOut', [1], { amount: 9, ...more })), yes).items[0].held;
  assert.deepEqual([heldOf({ held: 7 }), heldOf({ held: 7, heldFolioReservationRoomId: 3 }), heldOf({ held: null })], [{ amount: 7, folio: 0 }, { amount: 7, folio: 3 }, undefined]);
  const offOf = (more) => u.toTodayWork(dtoOf({ ...dtoItem('roomMoney', [1], { closesOrder: true, ...more }), rooms: [{ reservationRoomId: 1, due: -7 }] }), yes).items[0];
  assert.deepEqual([offOf({}).folio, offOf({ folioReservationRoomId: null }).folio, offOf({ folioReservationRoomId: 3 }).folio, offOf({}).rooms[0].due, offOf({}).closesOrder, due.folio], [0, 0, 3, -7, true, undefined], 'trống = sổ quỹ chung; việc khác không mang Folio');
  const undoOf = (status, statusDateSystem) => u.toTodayWork(dtoOf({ ...dtoItem('unsettled'), rooms: [{ reservationRoomId: 1, status, statusDateSystem }] }), yes).items[0].rooms[0].undo;
  assert.deepEqual([undoOf(4, '2026-12-28'), undoOf(2, '2026-12-28'), undoOf(0, '2026-12-28'), undoOf(4, '2026-12-27'), undoOf(4, null)], ['UndoCheckOut', 'UndoCancel', 'UndoCancel', null, null], 'chỉ phòng đóng trong ngày hệ thống mới hoàn tác được');
});

/** Lớp THẬT với hộp giả ghi lại mọi lời gọi; `rights` = quyền có, `known` = phòng đã nằm trong trang lưới, `batch` = quyền thao tác lô. */
let wire;
async function wireOf() {
  if (wire) return wire;
  const file = join(DIR, 'detail/reservation-today-work.ts');
  const stubs = {
    '@ui/base/object-history': 'export const roleKeyOf = (_c: any, controller: string, action: string) => `${controller}.${action}`;',
    '../../../shared/stable-load.util': 'export class LoadGate { shown = false; start() {} stop() {} dispose() {} }',
    '@angular/router': 'export class Router {}',
    '../../../shared/pms-links': `export const foreignRoleKey = (_c: any, controller: string) => ({ from: controller });
      export const canOpenDeclaration = (h: any) => h.hasRole('Declaration.Index');
      export const openDeclarationScreen = (h: any, router: any, reference: string) => { if (!canOpenDeclaration(h)) return false; h.openedScreen(router, reference); return true; };`,
    '../../folio/folio.model': 'export const FOLIO_ROLE_ACTIONS: string[] = [];',
    '../../folio/folio.service': 'export class FolioService {}',
    '../../folio/room-charge/folio-room-due-dialog.component': 'export class FolioRoomDueDialogComponent {}',
    '../../folio/room-charge/folio-room-due.load': 'export const loadRoomDue = (folio: any, id: number) => ({ folio, id });',
    '../reservation.ui.util': 'export const rememberRooms = (known: any, rows: any[]) => new Map([...known, ...rows.map((r: any) => [r.id, r] as const)]);',
    '@core/utils/money.util': readFileSync(CORE_MONEY, 'utf8'),
  };
  const loaded = await loadTs(file, { stubs });
  after(() => loaded.cleanup());
  return (wire = loaded.mod.ReservationTodayWork);
}
const ALL_RIGHTS = ['CheckOut', 'NoShow', 'AssignRoom', 'ManageGuest', 'CheckIn', 'Edit', 'Folio.PostRoomCharge', 'Folio.Index', 'UndoCheckOut', 'UndoCancel', 'Declaration.Index'];
/** `known` = phòng ở trang lưới đang xem; `stale` = phòng nhớ từ trang đã xem trước đó; `status` = trạng thái mọi phòng (1 Booked · 3 đang ở). */
async function box({ rights = ALL_RIGHTS, known = [1, 2, 3], stale = [], status = 3, batch = true, reply = null, ...over } = {}) {
  const statusOf = () => status;
  const calls = []; const pending = [];
  const answer = (name) => (...args) => { calls.push([name, ...args]); return { subscribe: (o) => { pending.push(o); return { unsubscribe: () => calls.push(['unsubscribe']) }; } }; };
  class Host {
    batchOpVisible() { return batch; }
    can(action) { return rights.includes(action); }
    hasRole(key) { return rights.includes(key); }
    openAutoAssign() { calls.push(['autoAssign']); }
    openBatchFor(op, ids) { calls.push(['batch', op, ids]); }
    openEdit() { calls.push(['edit']); }
    openedScreen(router, reference) { calls.push(['declaration', router, reference]); }
    get folioRight() { return !this.hotelChanged && rights.includes('Folio.Index'); }
    openFolio(key) { calls.push(['folio', key]); }
    undoAllowed(room) { return rights.includes({ 3: 'UndoCheckIn', 4: 'UndoCheckOut' }[room.status] ?? 'UndoCancel'); }
    runRoomOp(op, room) { assert.equal(this.selected, room, 'phải chọn phòng TRƯỚC khi mở hộp (hộp Khách đọc phòng đang chọn)'); calls.push(['room', op, room.id]); }
    select(room) { this.selected = room; }
    openWrite(component, data, size, key, source) { calls.push(['write', component.name, data, size, source()]); }
  }
  const host = Object.assign(new Host(), {
    autoAssignAllowed: batch, cdr: { markForCheck() {} }, data: { id: 9 }, destroyed: false, editing: false, hotelChanged: false, readOnly: false, opening: null, subscriptions: [], tabIndex: 2,
    knownRooms: new Map([...stale, ...known].map((id) => [id, { id, status: statusOf(id) }])), rooms: known.map((id) => ({ id, status: statusOf(id) })), roomsFailed: false, reservation: { bookingReference: 'BK-1' }, roleContext: { currentDepartment: 5 }, injector: { get: (token) => (token.name === 'Router' ? 'router' : 'folio') },
    responseAdapter: { mutation: (r) => ({ ok: r.status }), payload: (r) => r.data, paged: (r) => ({ rows: r.data }) },
    service: { todayWork: answer('todayWork'), room: answer('getRoom'), rooms: answer('getRooms') }, gSnack: { warn: (x) => calls.push(['warn', x.title]) }, translate: { instant: (k) => k }, ...over,
  });
  const today = new (await wireOf())(host);
  if (reply !== false) today.apply(reply ?? { status: true, data: dtoOf(...KINDS.map((k) => dtoItem(k, k === 'hold' ? [] : [1]))) });
  return { host, today, calls, pending, item: (kind, ids) => ({ ...today.work.items.find((x) => x.kind === kind), ...(ids ? { rooms: ids.map((id) => ({ reservationRoomId: id })) } : {}) }) };
}

/** Trạng thái phòng của từng việc: phòng đang ở (3) hay đã đặt (1). */
const STATUS = { overdue: 3, checkOut: 3, roomCharge: 3, guestStaying: 3, notArrived: 1, assign: 1, guestArriving: 1, checkIn: 1 };

test('mỗi việc trên một phòng mở đúng hộp của phòng đó, về tab Phòng', async () => {
  for (const [kind, op] of [['overdue', 'checkOut'], ['checkOut', 'checkOut'], ['notArrived', 'noShow'], ['assign', 'assign'], ['guestArriving', 'guestNew'], ['checkIn', 'checkIn'], ['guestStaying', 'guestNew']]) {
    const b = await box({ status: STATUS[kind] }); b.today.act(b.item(kind));
    assert.deepEqual(b.calls, [['room', op, 1]], kind);
    assert.equal(b.host.tabIndex, 0);
  }
  const hold = await box(); hold.today.act(hold.item('hold')); assert.deepEqual(hold.calls, [['edit']]);
});

test('«Ghi tiền phòng» mở hộp Tiền phòng của Folio cho cả đơn, bằng quyền của Folio', async () => {
  const b = await box(); b.today.act(b.item('roomCharge', [1, 2]));
  const [, name, data, size, source] = b.calls[0];
  assert.equal(b.calls.length, 1); assert.equal(name, 'FolioRoomDueDialogComponent'); assert.equal(size, 'dialog-xl');
  assert.deepEqual(data, { reservationId: 9, bookingReference: 'BK-1', folioKey: null, page: null, modulePrefix: 'folio', moduleName: 'Folio', roleKey: { from: 'Folio' } });
  assert.deepEqual(source, { folio: 'folio', id: 9 }, 'nạp danh sách khoản còn thiếu trước khi mở');
});

/** Việc «còn nợ sau khi trả phòng» trên đơn chỉ xem; `rooms` = các phòng trong lưới (trạng thái 4 đã trả · 2 huỷ · 0 No-show), `today` false = đóng từ hôm trước. `press` bấm nút rồi trả lời lượt đọc lại bằng `fresh`. */
async function owing(rooms, { rights, sharedFolio = false } = {}) {
  const items = [{ ...dtoItem('unsettled', []), amount: 1, sharedFolio, rooms: rooms.map((r) => ({ reservationRoomId: r.id, roomCode: null, roomTypeName: 'Deluxe', status: r.status, statusDateSystem: r.today === false ? '2026-12-27' : '2026-12-28' })) }];
  const b = await box({ readOnly: true, rights, known: [], reply: { status: true, data: dtoOf(...items) }, rooms, knownRooms: new Map(rooms.map((r) => [r.id, r])) });
  const only = b.today.work.items[0];
  const press = (fresh = rooms) => { b.today.act(only); b.pending[0]?.next({ status: true, data: fresh.length === 1 ? fresh[0] : fresh }); return b.calls; };
  return { ...b, only, press };
}

test('còn nợ sau khi trả phòng: sổ đã đóng ⇒ mở hộp Hoàn tác của phòng, theo đúng quyền của loại hoàn tác', async () => {
  for (const [status, role] of [[4, 'UndoCheckOut'], [2, 'UndoCancel'], [0, 'UndoCancel']]) {
    const b = await owing([{ id: 7, status }], { rights: [role] }); assert.equal(b.only.allowed, true, role); assert.deepEqual(b.press(), [['getRoom', 7], ['room', 'undo', 7]], role); assert.equal(b.host.tabIndex, 0);
    assert.equal((await owing([{ id: 7, status }], { rights: ALL_RIGHTS.filter((x) => x !== role) })).only.allowed, false, `thiếu ${role}`);
  }
  const mixed = await owing([{ id: 7, status: 4 }, { id: 8, status: 2 }], { rights: ['UndoCancel'] }); assert.deepEqual(mixed.press().at(-1), ['room', 'undo', 8], 'bỏ qua phòng không có quyền hoàn tác');
});

test('còn nợ sau khi trả phòng: không rõ phòng nào, hoặc phòng đóng từ hôm trước ⇒ mở Folio; người khác vừa hoàn tác ⇒ báo', async () => {
  const shared = await owing([], { rights: ['Folio.Index'], sharedFolio: true }); shared.today.act(shared.only); assert.deepEqual(shared.calls, [['folio', 0]]);
  assert.equal((await owing([], { rights: ['UndoCheckOut'], sharedFolio: true })).only.allowed, false, 'mở Folio cần quyền Folio');
  const old = await owing([{ id: 7, status: 4, today: false }], { rights: ['Folio.Index'] }); assert.equal(old.only.allowed, true, 'không cần quyền hoàn tác'); assert.deepEqual(old.press(), [['folio', 7]]);
  assert.equal((await owing([{ id: 7, status: 4, today: false }], { rights: ['UndoCheckOut'] })).only.allowed, false, 'có quyền hoàn tác mà không xem được Folio: khoá, không để bấm rồi báo lỗi');
  const some = await owing([{ id: 7, status: 4, today: false }, { id: 8, status: 4 }]); assert.deepEqual(some.press([{ id: 8, status: 4 }]), [['getRoom', 8], ['room', 'undo', 8]], 'chỉ hoàn tác phòng đóng hôm nay');
  const undone = await owing([{ id: 7, status: 4 }], { rights: [...ALL_RIGHTS, 'UndoCheckIn'] }); assert.deepEqual(undone.press([{ id: 7, status: 3 }]).at(-1), ['warn', 'reservation.today.openFailed'], 'lưới còn ghi đã trả nhưng phòng vừa về đang ở: không mở nhầm Hoàn tác Check-in');
});

test('tiền thu chưa khớp theo phòng ⇒ mở đúng Folio máy chủ chỉ ra, chỉ cần quyền xem Folio, không đọc lại phòng', async () => {
  const open = async (more, over = {}) => { const b = await box({ known: [], rights: ['Folio.Index'], reply: { status: true, data: dtoOf(dtoItem('roomMoney', [7, 8], more)) }, ...over }); b.today.act(b.item('roomMoney')); return b.calls; };
  assert.deepEqual(await open({ folioReservationRoomId: 8 }), [['folio', 8]]);
  assert.deepEqual(await open({ folioReservationRoomId: null }), [['folio', 0]], 'sổ quỹ chung, không phải Folio của phòng đứng đầu');
  assert.deepEqual(await open({}, { readOnly: true }), [['folio', 0]], 'chỉ xem nên đơn chỉ xem vẫn mở được');
  assert.deepEqual(await open({}, { rights: ['CheckOut'] }), []);
});

test('việc có nhiều phòng: mở hộp hàng loạt đúng loại và đúng phòng; không có quyền lô ⇒ làm từng phòng', async () => {
  for (const [kind, call] of [['overdue', ['batch', 1, [1, 3]]], ['checkOut', ['batch', 1, [1, 3]]], ['notArrived', ['batch', 3, [1, 3]]], ['checkIn', ['batch', 0, [1, 3]]], ['assign', ['autoAssign']], ['guestArriving', ['room', 'guestNew', 1]]]) {
    const b = await box({ status: STATUS[kind] }); b.today.act(b.item(kind, [1, 3])); assert.deepEqual(b.calls, [call], kind);
  }
  for (const [kind, op] of [['checkOut', 'checkOut'], ['assign', 'assign']]) {
    const b = await box({ batch: false, status: STATUS[kind] }); b.today.act(b.item(kind, [1, 3])); assert.deepEqual(b.calls, [['room', op, 1]], kind);
  }
});

test('phòng không nằm trong trang lưới đang xem ⇒ đọc trước rồi mới mở; đang đọc thì khoá, lỗi thì báo và mở khoá', async () => {
  const one = await box({ known: [2] }); one.today.act(one.item('checkOut'));
  assert.deepEqual(one.calls, [['getRoom', 1]]); assert.equal(one.today.locked, true);
  one.today.act(one.item('checkOut')); assert.equal(one.calls.length, 1, 'bấm lặp bị bỏ');
  one.pending[0].next({ status: true, data: { id: 1, status: 3 } });
  assert.deepEqual(one.calls.at(-1), ['room', 'checkOut', 1]); assert.equal(one.today.locked, false);
  assert.deepEqual([...one.host.knownRooms.keys()], [2, 1]);

  const many = await box({ known: [1] }); many.today.act(many.item('checkOut', [1, 40]));
  assert.deepEqual(many.calls, [['getRooms', { reservationId: 9, pageIndex: 1, pageSize: 100 }]]);
  many.pending[0].next({ status: true, data: [1, 40, 41].map((id) => ({ id, status: 3 })) });
  assert.deepEqual(many.calls.at(-1), ['batch', 1, [1, 40]], 'chỉ đúng phòng của việc');

  for (const fail of [(o) => o.error(), (o) => o.next({ status: false })]) {
    const b = await box({ known: [] }); b.today.act(b.item('checkOut')); fail(b.pending[0]);
    assert.deepEqual(b.calls.at(-1), ['warn', 'reservation.today.openFailed']); assert.equal(b.host.opening, null);
  }
  const moved = await box({ known: [] }); moved.today.act(moved.item('checkOut')); moved.host.hotelChanged = true; moved.pending[0].next({ status: true, data: { id: 1, status: 3 } });
  assert.equal(moved.calls.length, 1, 'đổi khách sạn trong lúc chờ ⇒ không mở'); assert.equal(moved.host.opening, null);
  const closed = await box({ known: [] }); closed.today.act(closed.item('checkOut')); closed.today.dispose(); assert.deepEqual(closed.calls.at(-1), ['unsubscribe']);
});

test('phòng nhớ từ trang đã xem trước ⇒ đọc lại, không tin trạng thái cũ; trang đang xem tải lỗi cũng vậy', async () => {
  const stale = await box({ known: [2], stale: [1], status: 1 }); stale.today.act(stale.item('checkOut'));
  assert.deepEqual(stale.calls, [['getRoom', 1]]); stale.pending[0].next({ status: true, data: { id: 1, status: 3 } });
  assert.deepEqual(stale.calls.at(-1), ['room', 'checkOut', 1]);
  const lost = await box({ known: [2], stale: [1] }); lost.today.act(lost.item('checkOut')); lost.pending[0].error();
  assert.deepEqual(lost.calls.at(-1), ['warn', 'reservation.today.openFailed'], 'đọc lỗi thì báo, không mở theo bản cũ');
  const failed = await box({ roomsFailed: true }); failed.today.act(failed.item('checkOut')); assert.deepEqual(failed.calls, [['getRoom', 1]]);
});

test('người khác vừa làm xong ⇒ báo tải lại, không im lặng; việc nhiều phòng chỉ mở phòng còn làm được', async () => {
  for (const [kind, status] of Object.entries(STATUS)) {
    if (kind === 'roomCharge') continue;
    const b = await box({ status: 4 }); b.today.act(b.item(kind)); assert.deepEqual(b.calls, [['warn', 'reservation.today.openFailed']], kind);
    if (kind.startsWith('guest')) continue;
    const wrong = await box({ status: status === 3 ? 1 : 3 }); wrong.today.act(wrong.item(kind)); assert.deepEqual(wrong.calls, [['warn', 'reservation.today.openFailed']], kind);
  }
  const part = await box({ known: [] }); part.today.act(part.item('checkOut', [1, 2, 3]));
  part.pending[0].next({ status: true, data: [{ id: 1, status: 3 }, { id: 2, status: 4 }, { id: 3, status: 3 }] });
  assert.deepEqual(part.calls.at(-1), ['batch', 1, [1, 3]]);
});

test('đơn quá 100 phòng ⇒ đọc tiếp trang sau tới khi đủ phòng của việc; hết trang mà vẫn thiếu thì làm phần có', async () => {
  const page = (from, n) => ({ status: true, data: Array.from({ length: n }, (_, i) => ({ id: from + i, status: 3 })) });
  const big = await box({ known: [] }); big.today.act(big.item('checkOut', [5, 150]));
  big.pending[0].next(page(1, 100)); assert.deepEqual(big.calls.at(-1), ['getRooms', { reservationId: 9, pageIndex: 2, pageSize: 100 }]); assert.equal(big.today.locked, true);
  big.pending[1].next(page(101, 100)); assert.deepEqual(big.calls.at(-1), ['batch', 1, [5, 150]], 'đủ phòng thì dừng, không đọc trang 3'); assert.equal(big.today.locked, false);
  const short = await box({ known: [] }); short.today.act(short.item('checkOut', [5, 150])); short.pending[0].next(page(1, 100)); short.pending[1].next(page(101, 3));
  assert.deepEqual(short.calls.at(-1), ['room', 'checkOut', 5]);
  const broken = await box({ known: [], stale: [5] }); broken.today.act(broken.item('checkOut', [5, 150])); broken.pending[0].next(page(1, 100)); broken.pending[1].error();
  assert.deepEqual(broken.calls.at(-1), ['warn', 'reservation.today.openFailed'], 'lỗi giữa chừng ⇒ không mở hộp thiếu phòng'); assert.equal(broken.host.opening, null);
});

test('quyền từng việc theo đúng quyền của thao tác; đơn chỉ xem ⇒ chỉ còn việc «còn nợ sau khi trả phòng», khai báo lưu trú và mở Folio của phòng lệch tiền; đang Sửa giá / chờ mở hộp ⇒ khoá', async () => {
  const need = { overdue: 'CheckOut', checkOut: 'CheckOut', notArrived: 'NoShow', roomCharge: 'Folio.PostRoomCharge', assign: 'AssignRoom', guestArriving: 'ManageGuest', checkIn: 'CheckIn', guestStaying: 'ManageGuest', hold: 'Edit', unsettled: 'UndoCheckOut', declaration: 'Declaration.Index', roomMoney: 'Folio.Index' };
  for (const right of ALL_RIGHTS) {
    const b = await box({ rights: [right] });
    assert.deepEqual(b.today.work.items.filter((x) => x.allowed).map((x) => x.kind), KINDS.filter((k) => need[k] === right), right);
  }
  const allowedOf = (b) => b.today.work.items.filter((x) => x.allowed).map((x) => x.kind);
  assert.deepEqual(allowedOf(await box({ readOnly: true })), ['unsettled', 'declaration', 'roomMoney']);
  assert.deepEqual(allowedOf(await box({ readOnly: true, hotelChanged: true })), [], 'đổi khách sạn ⇒ không việc nào');
  const denied = await box({ rights: [] }); denied.today.act(denied.item('checkOut')); assert.deepEqual(denied.calls, []);
  for (const over of [{ editing: true }, { opening: 'edit' }, { hotelChanged: true }]) { const b = await box(over); b.today.act(b.item('checkOut')); b.today.act(b.item('hold')); assert.deepEqual(b.calls, [], JSON.stringify(over)); }
});

/** Trang giả: ghi tay nghe `visibilitychange`; `go(state)` = chuyển tab. */
function fakePage() {
  const handlers = new Set();
  globalThis.document = { visibilityState: 'visible', addEventListener: (name, fn) => { assert.equal(name, 'visibilitychange'); handlers.add(fn); }, removeEventListener: (_n, fn) => handlers.delete(fn) };
  return { handlers, go: (state) => { globalThis.document.visibilityState = state; [...handlers].forEach((fn) => fn()); } };
}

test('«Khai báo»: mở màn Khai báo lưu trú lọc theo mã đơn, đơn chỉ xem vẫn mở được; quay về tab thì đọc lại ngầm, đóng hộp thì thôi nghe', async () => {
  const page = fakePage();
  try {
    const b = await box({ readOnly: true, reply: { status: true, data: dtoOf(dtoItem('declaration', [1], { required: false, guestCount: 1, needsRefresh: true })) } });
    b.today.act(b.item('declaration'));
    assert.deepEqual(b.calls, [['declaration', 'router', 'BK-1']]); assert.equal(b.host.opening, null, 'không khoá các việc khác');
    page.go('hidden'); assert.equal(b.calls.length, 1, 'rời tab thì chưa đọc');
    page.go('visible'); assert.deepEqual(b.calls.at(-1), ['todayWork', 9]);
    assert.deepEqual([b.today.state, b.today.work.items.length], ['ready', 1], 'giữ nhãn cũ trong lúc đọc, không vẽ khung chờ');
    b.pending[0].next({ status: true, data: dtoOf() }); assert.deepEqual(b.today.work.items, [], 'khai báo xong: hết việc');

    b.today.act({ kind: 'declaration', allowed: true, rooms: [] }); assert.equal(page.handlers.size, 1, 'mở lần hai không nghe hai lần');
    page.go('visible'); b.pending[1].error(); assert.equal(b.today.state, 'ready', 'đọc ngầm lỗi thì giữ bản cũ');
    page.go('visible'); b.pending[2].next({ status: false }); assert.deepEqual([b.today.state, b.today.work.items], ['ready', []]);
    page.go('visible'); b.host.roleContext.currentDepartment = 6; b.pending[3].next({ status: true, data: dtoOf(dtoItem('checkOut')) }); assert.deepEqual(b.today.work.items, [], 'đổi khách sạn trong lúc chờ: bỏ');
    b.host.roleContext.currentDepartment = 5; page.go('visible'); b.today.apply({ status: true, data: dtoOf(dtoItem('checkOut')) }); assert.deepEqual(b.calls.at(-1), ['unsubscribe'], 'cả hộp vừa nạp lại: bỏ lượt ngầm cũ hơn');
    const before = b.calls.length; b.host.hotelChanged = true; page.go('visible'); assert.equal(b.calls.length, before); b.host.hotelChanged = false;
    page.go('visible'); b.today.dispose(); assert.deepEqual([b.calls.at(-1), page.handlers.size], [['unsubscribe'], 0]);

    const noCode = await box({ reservation: null }); noCode.today.act(noCode.item('declaration')); assert.deepEqual([noCode.calls, page.handlers.size], [[], 0]);
    const denied = await box({ rights: ['Edit'] }); denied.today.act(denied.item('declaration')); assert.deepEqual([denied.calls, page.handlers.size], [[], 0]);
  } finally { delete globalThis.document; }
});

test('không tải được ⇒ nhãn lỗi; bấm thì chỉ nạp lại việc hôm nay', async () => {
  for (const res of [null, { status: false }]) {
    const b = await box({ reply: false }); b.today.apply(res); assert.equal(b.today.state, 'error'); assert.equal(b.today.work, null);
    b.today.retry(); b.today.retry(); assert.deepEqual(b.calls, [['todayWork', 9]], 'bấm lặp không gọi hai lần'); assert.equal(b.today.state, 'loading');
    b.pending[0].next({ status: true, data: dtoOf(dtoItem('checkOut')) }); assert.equal(b.today.state, 'ready'); assert.equal(b.today.work.items.length, 1);
  }
  const again = await box({ reply: false }); again.today.apply(null); again.today.retry(); again.pending[0].error(); assert.equal(again.today.state, 'error');
});

test('nạp lại cả đơn mà lỗi ⇒ nhãn về «chưa tải được», không kẹt ở khung chờ của lượt tải lại riêng', () => {
  assert.match(readFileSync(join(DIR, 'detail/reservation-detail.component.ts'), 'utf8'), /error: \(\) => \{[^}]*this\.today\.apply\(null\);[^}]*this\.loadState = 'error'/);
});

test('hộp đơn: khối đứng đầu cụm nhãn, đủ dây nối; đổi khách sạn ⇒ không vẽ', () => {
  const html = readFileSync(join(DIR, 'detail/reservation-detail.component.html'), 'utf8');
  const cluster = html.slice(html.indexOf('title-suffix>'), html.indexOf('header-actions>'));
  assert.ok(cluster.indexOf('<app-today-work') > 0 && cluster.indexOf('<app-today-work') < cluster.indexOf('vip.length'));
  assert.match(cluster, /<app-today-work \[work\]="hotelChanged \? null : today\.work" \[state\]="hotelChanged \? 'ready' : today\.state" \[wait\]="\{ shown: today\.gate\.shown \}" \[locked\]="today\.locked" \(act\)="today\.act\(\$event\)" \(retry\)="today\.retry\(\)" \/>/);
  assert.match(readFileSync(join(DIR, 'detail/parts/today-work.component.html'), 'utf8'), /\[disabled\]="locked\(\)"/);
});
