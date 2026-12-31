// =============================================================================
// folio-fix-20261211.test.mjs — hồi quy FE của đợt sửa lỗi dev duyệt 2026-12-11:
//   Lỗi 1 (R-08-06-10): ô «Giờ ra» cho phòng thuê giờ / phí về muộn đang thiếu giờ (từ 2026-12-28 ở hộp «Tiền phòng»: folio-room-due.test.mjs), và GỬI giờ đó khi ghi.
//   Lỗi 2 (R-08-03-41): ô «Trả cho phòng» của hộp thu chi và Thanh toán thay khách.
//   Giới hạn nói thẳng: KHÔNG dựng component Angular (hàm thuần + kiểm nối dây trên mã nguồn).
//   Chạy: `node --test scripts/tests/folio-fix-20261211.test.mjs`.
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from './_component-source.mjs';
import { join } from 'node:path';
import { APP, ROOT, loadTs } from './_ts-loader.mjs';

const DIR = process.env.FOLIO_FE_DIR || join(APP, 'features', 'main', 'folio');
const STUBS = { '@core/utils/money.util': readFileSync(join(ROOT, '..', '..', '..', '0.Core', 'src', 'Core', 'FE', 'platform', 'core', 'utils', 'money.util.ts'), 'utf8') };
const raw = (...p) => readFileSync(join(DIR, ...p), 'utf8');
const t = (key, params) => (params ? `${key}:${Object.values(params).join('|')}` : key);
let d;
let p;
let s;
let u;
let m;
const cleanups = [];

before(async () => {
  const dot3 = await loadTs(join(DIR, 'folio.dot3.util.ts'), { stubs: STUBS });
  const payFor = await loadTs(join(DIR, 'folio.payfor.util.ts'), { stubs: STUBS });
  const model = await loadTs(join(DIR, 'folio.model.ts'));
  const split = await loadTs(join(DIR, 'folio.split.util.ts'));
  const util = await loadTs(join(DIR, 'folio.util.ts'), { stubs: STUBS });
  s = split.mod;
  u = util.mod;
  cleanups.push(split.cleanup, util.cleanup);
  d = dot3.mod;
  p = payFor.mod;
  m = model.mod;
  cleanups.push(dot3.cleanup, payFor.cleanup, model.cleanup);
});
after(() => cleanups.forEach((c) => c?.()));

// ─────────── Lỗi 1: ô «Giờ ra» ───────────

test('Lỗi 1: kiểm ô «Giờ ra» — trống, trước giờ vào, sau giờ hiện tại', () => {
  const now = '2026-12-11T15:00';
  assert.equal(d.roomChargeTimeIssue(null, '2026-12-11T09:00:00', now), 'required');
  assert.equal(d.roomChargeTimeIssue('2026-12-11T08:59', '2026-12-11T09:00:00', now), 'before');
  assert.equal(d.roomChargeTimeIssue('2026-12-11T09:00', '2026-12-11T09:00:00', now), null);
  assert.equal(d.roomChargeTimeIssue('2026-12-11T15:01', null, now), 'future');
});

test('Lỗi 1: lệnh ghi một dòng GỬI đúng giờ ra; lệnh nhiều dòng không bao giờ mang giờ ra', () => {
  const line = { reservationRoomId: 7, expectedTotal: 200000, expectedPriceBasis: null };
  const send = (lines) => d.buildRoomChargePayload('ROOM_HOUR', lines, 1, null, '2026-12-11', 5, '2026-12-11T15:00', null, 'r1').checkoutTime;
  assert.equal(send([line]), '2026-12-11T15:00');
  assert.equal(send([line, { ...line, reservationRoomId: 8 }]), null);
});

test('Lỗi 1: nối dây hộp — ô datetime, nút «Nhập giờ ra», xem trước kèm phòng + giờ, lệnh ghi mang giờ của lô', () => {
  const ts = raw('room-charge', 'folio-room-due-dialog.component.ts');
  const html = raw('room-charge', 'folio-room-due-dialog.component.html');
  assert.match(html, /type="datetime" \[options\]="controlOptions\.checkoutTime"/);
  assert.match(html, /\(click\)="enterTime\(item\)"/);
  assert.match(ts, /reservationRoomId: item\.row\.reservationRoomId, checkoutTime: time,/);
  assert.match(ts, /buildRoomChargePayload\(batch\.binding, batch\.lines, page, note, date, this\.reservationId, batch\.checkoutTime, null, ''\)/);
});

// ─────────── Lỗi 2: ô «Trả cho phòng» ───────────

const room = (folioKey, over = {}) => ({ folioKey, code: String(folioKey), roomCode: `10${folioKey}`, roomStatus: 3, balance: 0, isClosed: false, roomDue: 0, ...over });
const main = { folioKey: 0, code: 'MAIN', balance: 0, isClosed: false, roomDue: 0 };

test('Lỗi 2: sổ quỹ chung, đoàn nhiều phòng còn thiếu ⇒ mặc định «Các phòng còn thiếu»; thứ tự: còn thiếu → từng phòng → không gắn', () => {
  const rooms = [main, room(1, { roomDue: 500000 }), room(2, { roomDue: 700000 })];
  const options = p.payForOptions(rooms, m.FOLIO_PAYMENT_KIND.Payment, 0, t);
  assert.deepEqual(options.map((o) => o.id), ['DUE_ROOMS', '1', '2', 'NONE']);
  assert.equal(p.payForDefault(options, rooms, m.FOLIO_PAYMENT_KIND.Payment, 0), 'DUE_ROOMS');
});

test('Lỗi 2: đang ở Folio phòng ⇒ đúng phòng đó; đơn một phòng đang mở ⇒ tự chọn phòng đó (kể cả đặt cọc)', () => {
  const two = [main, room(1, { roomDue: 500000 }), room(2)];
  const inRoom = p.payForOptions(two, m.FOLIO_PAYMENT_KIND.Payment, 2, t);
  assert.equal(inRoom.some((o) => o.id === 'DUE_ROOMS'), false, 'Folio phòng không có «Các phòng còn thiếu»');
  assert.equal(p.payForDefault(inRoom, two, m.FOLIO_PAYMENT_KIND.Payment, 2), '2');
  const one = [main, room(1)];
  const options = p.payForOptions(one, m.FOLIO_PAYMENT_KIND.Deposit, 0, t);
  assert.deepEqual(options.map((o) => o.id), ['1', 'NONE']);
  assert.equal(p.payForDefault(options, one, m.FOLIO_PAYMENT_KIND.Deposit, 0), '1');
});

test('Lỗi 2: hoàn tiền không có «Các phòng còn thiếu»; đúng một phòng thu thừa ⇒ chọn phòng đó, còn lại «Không gắn phòng»', () => {
  const rooms = [main, room(1, { roomDue: -50000 }), room(2, { roomDue: 700000 })];
  const options = p.payForOptions(rooms, m.FOLIO_PAYMENT_KIND.Refund, 0, t);
  assert.equal(options.some((o) => o.id === 'DUE_ROOMS'), false);
  assert.equal(p.payForDefault(options, rooms, m.FOLIO_PAYMENT_KIND.Refund, 0), '1');
  const none = [main, room(1), room(2)];
  assert.equal(p.payForDefault(p.payForOptions(none, m.FOLIO_PAYMENT_KIND.Refund, 0, t), none, m.FOLIO_PAYMENT_KIND.Refund, 0), 'NONE');
});

// Dev 2026-12-29 «đổi mặc định hoàn tiền sang «Không gắn phòng» luôn đi»: trước đó đơn còn một phòng mở luôn chọn sẵn phòng ấy, hoàn cọc thừa xong phòng đang cân thành thiếu.
test('Hoàn tiền ở sổ quỹ chung, đơn còn một phòng mở: cọc thừa không của phòng nào ⇒ «Không gắn phòng»; chính cọc của phòng đó ⇒ phòng đó', () => {
  const pick = (rooms, kind = m.FOLIO_PAYMENT_KIND.Refund, folioKey = 0) => p.payForDefault(p.payForOptions(rooms, kind, folioKey, t), rooms, kind, folioKey);
  const loose = { ...main, balance: -300000 };
  assert.equal(pick([loose, room(1)]), 'NONE', 'phòng cuối đã cân');
  assert.equal(pick([loose, room(1), room(2, { roomStatus: 4 })]), 'NONE', 'phòng khác đã trả, đã cân');
  assert.equal(pick([loose, room(1, { balance: 200000, roomDue: 200000 })]), 'NONE', 'phòng còn nợ, tiền ở sổ quỹ chung chưa tính cho phòng nào');
  assert.equal(pick([loose, room(1, { roomDue: 300000 })]), 'NONE', 'tiền phòng ghi ở sổ quỹ chung, chưa có khoản nào tính cho phòng');
  assert.equal(pick([loose, room(1, { balance: 1000000, roomDue: 700000 })]), '1', 'cọc 300.000 tính cho phòng: trả lại cọc để khách trả đủ ở Folio phòng');
  assert.equal(pick([loose, room(1, { balance: 300000 })]), '1', 'cọc vừa đủ tiền phòng: phòng cân nhưng Folio phòng còn nợ');
  assert.equal(pick([loose, room(1, { balance: 300000 }), room(2)]), 'NONE', 'hai phòng mở: không đoán');
  assert.equal(pick([loose, room(1, { roomDue: -300000 })]), '1', 'phòng thu thừa ⇒ phòng đó');
  assert.equal(pick([main, room(1, { balance: -50000 })], m.FOLIO_PAYMENT_KIND.Refund, 1), '1', 'hoàn ở Folio phòng ⇒ phòng đó');
  assert.equal(pick([loose, room(1)], m.FOLIO_PAYMENT_KIND.Payment), '1', 'thu tiền không đổi');
});

test('Lỗi 2: phòng đã trả còn lệch tiền vẫn chọn được; phòng đã trả đã cân thì ẩn; đơn không phòng ⇒ ẩn ô', () => {
  const rooms = [main, room(1, { roomStatus: 4, roomDue: 300000 }), room(2, { roomStatus: 4 }), room(3)];
  assert.deepEqual(p.payForRooms(rooms).map((r) => r.folioKey), [1, 3]);
  assert.deepEqual(p.payForOptions([main], m.FOLIO_PAYMENT_KIND.Payment, 0, t), []);
  assert.equal(p.payForDefault([], [main], m.FOLIO_PAYMENT_KIND.Payment, 0), null);
});

test('Lỗi 2: nhãn phòng nêu «thiếu / thừa» và giá trị ô đổi thành payFor / payForRoomId', () => {
  const rooms = [main, room(1, { roomDue: 500000 }), room(2, { roomDue: -20000 })];
  const names = p.payForOptions(rooms, m.FOLIO_PAYMENT_KIND.Payment, 0, t).map((o) => o.name);
  assert.match(names[0], /folio\.payForOpt\.dueRooms:500\.000/);
  assert.match(names[1], /folio\.payForOpt\.short:folio\.card\.room:101\|500\.000/);
  assert.match(names[2], /folio\.payForOpt\.over:folio\.card\.room:102\|20\.000/);
  assert.deepEqual(u.payForPayload('DUE_ROOMS'), { payFor: 'DUE_ROOMS', payForRoomId: null });
  assert.deepEqual(u.payForPayload('12'), { payFor: 'ROOM', payForRoomId: 12 });
  assert.deepEqual(u.payForPayload('NONE'), { payFor: 'NONE', payForRoomId: null });
  assert.deepEqual(u.payForPayload(null), { payFor: null, payForRoomId: null });
  assert.equal(u.buildPaymentPayload({ payFor: '12' }, 9, 0, false, null, '').payForRoomId, 12, 'thân lệnh thu mang phòng được trả');
});

test('Lỗi 2: hai hộp thu chi có ô «Trả cho phòng» và gửi kèm trong lệnh ghi', () => {
  for (const [ts, html] of [['payment/folio-payment-form.component', 'payment'], ['on-behalf/folio-on-behalf-form.component', 'on-behalf']]) {
    const src = raw(`${ts}.ts`);
    assert.match(src, /build(Payment|OnBehalf)Payload\(this\.form\.getRawValue\(\)/, `${html}: lệnh ghi dựng từ form (mang «Trả cho phòng»)`);
    assert.match(src, /control\.setValue\(payForDefault\(/, `${html}: đặt mặc định`);
    assert.match(raw(`${ts}.html`), /\[options\]="controlOptions\.payFor" \[dataSource\]="payForChoices"/, `${html}: có ô`);
  }
});

// ─────────── Lỗi 2 (c): «Chia cho các phòng» gắn phòng cho khoản đã thu ───────────

const bill = (folioKey, balance, page = 1) => ({ folioReservationRoomId: folioKey === 0 ? null : folioKey, page, balance });
const card = (folioKey, over = {}) => room(folioKey, { balance: 0, roomStatus: 3, ...over });

test('Lỗi 2: phiếu ở sổ quỹ chung, tiền phòng cũng ở đó ⇒ dòng «ở lại, tính cho phòng» được điền sẵn đúng số còn thiếu (đã tái hiện: bill đều 0, phòng thiếu 1.200.000)', () => {
  const ctx = { rooms: [main, card(1, { roomDue: 700000 }), card(2, { roomDue: 500000 })], bills: [bill(0, 0)] };
  const lines = s.splitLines(ctx, { folioKey: 0, page: 1 }, 1200000);
  const stay = lines.filter((l) => l.useRoomKey);
  assert.deepEqual(stay.map((l) => [l.folioKey, l.page, l.useRoomKey, l.amount]), [[0, 1, 1, 700000], [0, 1, 2, 500000]]);
  const body = s.buildSplitPayload({ id: 9, folioReservationRoomId: null, page: 1 }, lines, 5, '2026-12-11', 'r');
  assert.deepEqual(body.parts, [{ folioKey: 0, page: 1, amount: 700000, useRoomKey: 1 }, { folioKey: 0, page: 1, amount: 500000, useRoomKey: 2 }]);
});

test('Lỗi 2: phòng có tiền dịch vụ ở bill Folio riêng ⇒ chuyển sang bill đó như cũ (không nhân đôi bằng dòng «ở lại»); phòng phiếu đang tính cho không có dòng «ở lại»', () => {
  const ctx = { rooms: [main, card(1, { roomDue: 300000 }), card(2, { roomDue: 500000 })], bills: [bill(1, 300000), bill(2, 300000)] };
  const lines = s.splitLines(ctx, { folioKey: 0, page: 1 }, 1000000);
  assert.deepEqual(lines.map((l) => [l.folioKey, l.useRoomKey ?? 0, l.debt]), [[1, 0, 300000], [2, 0, 300000], [0, 2, 200000]]);
  const own = s.splitLines(ctx, { folioKey: 0, page: 1, attributedTo: 2 }, 1000000);
  assert.deepEqual(own.filter((l) => l.useRoomKey).length, 0);
});

test('Lỗi 2: phiếu ở Folio phòng ⇒ chỉ chính phòng đó có dòng «ở lại»', () => {
  const ctx = { rooms: [main, card(1, { roomDue: 400000 }), card(2, { roomDue: 900000 })], bills: [bill(1, 0), bill(2, 0)] };
  const lines = s.splitLines(ctx, { folioKey: 1, page: 1 }, 400000);
  assert.deepEqual(lines.filter((l) => l.useRoomKey).map((l) => [l.folioKey, l.useRoomKey, l.amount]), [[1, 1, 400000]]);
});
