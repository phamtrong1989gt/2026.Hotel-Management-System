// =============================================================================
// reservation-guests-load-128.test.mjs — «Nạp khách của phòng đang chọn» ở HỘP CHI TIẾT ĐƠN (decisions #128; dọn nợ Reservation, dev chốt 2026-12-09).
// Lỗi cũ (có từ trước #121): `roomGuests(room.id).subscribe({ next })` KHÔNG có nhánh lỗi — nạp lỗi (mạng / phản hồi không ok / không có dữ liệu) ⇒ thẻ khung xương khách đứng mãi.
// Mọi ca CHẠY mã thật của `select` / `fetchFirstGuests` / `reloadGuests` / `retryGuests` / `guestsOf` / `guestsView` / `changed` / `toggleNoId` với `this` giả (`_box-harness.mjs`); dịch vụ giả là bản
// ghi lệnh gọi nên test điều khiển được thứ tự phản hồi (phản hồi của phòng cũ về sau, lỗi mạng, phản hồi không ok) — máy chủ dev không lỗi nên đây là cách duy nhất tái hiện nhánh lỗi.
//   (A) Lượt đầu của phòng: lỗi ⇒ bỏ khung xương + cờ lỗi (khối lỗi gọn của lõi); «Thử lại» gọi lại ĐÚNG phòng đang chọn; phản hồi của phòng đã bị bỏ chọn bị BỎ (cả kết quả lẫn lỗi).
//   (B) Nạp LẠI khi đã có danh sách (sau lệnh ghi): GIỮ danh sách + mờ nhẹ qua cổng riêng; lỗi ⇒ giữ danh sách + dải báo; đổi phòng giữa chừng ⇒ cổng mờ tắt, kết quả cũ bị bỏ.
//   (C) MẪU: khối lỗi gọn nằm trong nhánh khung xương, dải báo cho nạp lại, thân mờ; khoá i18n vi + en.
//   Giới hạn nói thẳng: KHÔNG dựng component Angular — chưa thấy khối lỗi vẽ trên trình duyệt thật (máy chủ dev không lỗi).
//   Đột biến trên BẢN SAO: đặt `RESERVATION_FE_DIR` (thư mục module; chép kèm `features/shared`). Chạy: `node --test scripts/tests/reservation-guests-load-128.test.mjs`.
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { join } from 'node:path';
import { loadTs } from './_ts-loader.mjs';
import { DIR, box, html, raw } from './_box-harness.mjs';

let real;
const cleanups = [];

before(async () => {
  const loaded = await Promise.all(['reservation.util.ts', 'reservation.ui.util.ts'].map((name) => loadTs(join(DIR, name))));
  loaded.forEach((x) => cleanups.push(x.cleanup));
  real = Object.assign({}, ...loaded.map((x) => x.mod));
});
after(() => cleanups.forEach((c) => c?.()));

const adapter = { payload: (res) => res?.data ?? null, mutation: (res) => ({ ok: !!res && res.ok !== false, message: res?.message ?? '' }) };
const A = { id: 5, status: 1 };
const B = { id: 6, status: 1 };
const listOf = (roomId, n = 1) => ({ reservationRoomId: roomId, guests: Array.from({ length: n }, (_, i) => ({ id: roomId * 10 + i })), hint: null, capacity: 2 });
const ok = (roomId, n) => ({ ok: true, data: listOf(roomId, n) });

const HEADS = ['select(', 'private fetchFirstGuests(', 'private reloadGuests(', 'retryGuests(', 'private guestsOf(', 'get guestsView(', 'private changed(', 'async toggleNoId('];

/** Hộp chi tiết giả: mã THẬT của khâu nạp khách; `service.roomGuests` ghi lại từng lệnh (mỗi lệnh có `observer` để test cho phản hồi theo ý). */
function harness() {
  const calls = { requests: [], moves: [], gateStart: 0, gateStop: 0, reloadStart: 0, reloadStop: 0, grid: 0, marks: 0, reload: [], sent: 0 };
  const gate = (kind) => ({
    pending: false, shown: false,
    start() { calls[`${kind}Start`]++; this.pending = true; },
    stop() { if (!this.pending) return; calls[`${kind}Stop`]++; this.pending = false; this.shown = false; },   // như LoadGate thật: stop() khi không chờ là không làm gì
  });
  const x = box('detail', HEADS, {
    mustStop: real.mustStop, reloadView: real.reloadView, canToggleNoId: () => true, buildToggleNoId: () => ({}), newReservationIntent: () => ({}), fingerprintOf: () => 'f',
    sendWithIntent: async () => { calls.sent++; return { outcome: { ok: true } }; }, outcomeKind: () => 'ok', UNSAVED_CHANGES_DIALOG_ID: 'unsaved',
  }, {
    subscriptions: [], destroyed: false, selected: null, guests: null, moves: null, guestsFailed: false, guestsStale: false, guestsGate: gate('gate'), guestsReloadGate: gate('reload'), planCache: null,
    roleContext: { currentDepartment: 1, accountInfo: { id: 1 } }, cdr: { markForCheck() { calls.marks++; } }, responseAdapter: adapter, data: { onChanged() {} }, knownRooms: new Map(), logVersion: 0,
    noIdBusy: new Set(), dialog: { getDialogById: () => null }, gSnack: { warn() {} }, refreshGrid() { calls.grid++; }, loadMoves(room) { calls.moves.push(room.id); }, clearBatch() {},
    guestWriteAllowed: () => true, reload(cause) { calls.reload.push(cause); },
    service: { roomGuests: (id) => ({ subscribe: (observer) => { calls.requests.push({ id, observer }); return { unsubscribe() {} }; } }), toggleNoId: () => null },
  });
  return {
    x, calls,
    last: () => calls.requests.at(-1),
    respond: (request, res) => request.observer.next(res),
    fail: (request) => request.observer.error(new Error('mạng')),
    /** Chọn phòng và cho phản hồi thành công ngay ⇒ đã có danh sách của phòng. */
    async loaded(room = A, n = 1) { x.select(room); this.respond(this.last(), ok(room.id, n)); return x.guests; },
  };
}

// ───────────────────────── (A) Lượt đầu của phòng ─────────────────────────

test('A1 Nạp khách lỗi mạng (error:) ⇒ bỏ khung xương + cờ lỗi (khối lỗi gọn); không còn đứng khung xương mãi', () => {
  const h = harness();
  h.x.select(A);
  assert.equal(h.x.guests, null);
  assert.equal(h.calls.gateStart, 1, 'khung xương có cổng');
  assert.equal(h.x.guestsGate.pending, true);
  h.fail(h.last());
  assert.equal(h.x.guestsGate.pending, false, 'cổng tắt ⇒ khung xương biến');
  assert.equal(h.x.guestsFailed, true, 'cờ lỗi ⇒ mẫu vẽ khối lỗi gọn thay khung xương');
  assert.equal(h.x.guests, null, 'không có danh sách giả');
  assert.equal(h.calls.gateStop, 1);
});

test('A2 Phản hồi KHÔNG ok / không có dữ liệu / khai lỗi dù có thân ⇒ cũng là lỗi nạp (không để khung xương)', () => {
  for (const [label, res] of [['không ok, không dữ liệu', { ok: false, message: 'Máy chủ từ chối', data: null }], ['ok mà không dữ liệu', { ok: true, data: null }], ['khai lỗi dù phong bì còn thân', { ok: false, data: listOf(5) }], ['không có phản hồi', null]]) {
    const h = harness();
    h.x.select(A);
    h.respond(h.last(), res);
    assert.equal(h.x.guestsFailed, true, label);
    assert.equal(h.x.guests, null, `${label}: không nhận danh sách`);
    assert.equal(h.x.guestsGate.pending, false, `${label}: tắt khung xương`);
  }
});

test('A3 «Thử lại» gọi lại ĐÚNG phòng đang chọn: bỏ cờ lỗi, bật khung xương, xong thì có danh sách', () => {
  const h = harness();
  h.x.select(A);
  h.fail(h.last());
  assert.equal(h.x.guestsFailed, true);
  h.x.retryGuests();
  assert.equal(h.x.guestsFailed, false, 'bấm Thử lại ⇒ khối lỗi biến, khung xương lại');
  assert.equal(h.x.guestsGate.pending, true);
  assert.equal(h.calls.requests.length, 2);
  assert.equal(h.last().id, A.id, 'đúng phòng đang chọn');
  assert.equal(h.x.guests, null, 'chưa có danh sách ⇒ không có gì để giữ ⇒ khung xương lượt đầu (không phải nạp lại)');
  assert.equal(h.calls.reloadStart, 0);
  h.respond(h.last(), ok(5, 2));
  assert.equal(h.x.guests.guests.length, 2);
  assert.equal(h.x.guestsFailed, false);
  assert.equal(h.x.guestsGate.pending, false);
});

test('A4 «Thử lại» sau khi đã chọn phòng KHÁC gọi phòng mới, không phòng cũ; không chọn phòng nào ⇒ không làm gì', () => {
  const h = harness();
  h.x.select(A);
  h.fail(h.last());
  h.x.select(B);
  assert.equal(h.x.guestsFailed, false, 'đổi phòng ⇒ lỗi của phòng cũ không dính sang phòng mới');
  h.fail(h.last());
  h.x.retryGuests();
  assert.deepEqual(h.calls.requests.map((r) => r.id), [5, 6, 6]);
  const none = harness();
  none.x.retryGuests();
  assert.equal(none.calls.requests.length, 0);
});

test('A5 Chọn phòng khác giữa chừng ⇒ kết quả CŨ bị bỏ (cả danh sách lẫn lỗi), phòng mới giữ khung xương tới khi phản hồi của nó về', () => {
  const h = harness();
  h.x.select(A);
  const first = h.last();
  h.x.select(B);
  const second = h.last();
  assert.equal(h.x.guestsGate.pending, true);
  h.respond(first, ok(5, 3));
  assert.equal(h.x.guests, null, 'danh sách của phòng cũ không vào bảng của phòng mới');
  assert.equal(h.x.guestsGate.pending, true, 'khung xương của phòng mới vẫn chờ');
  h.fail(first);
  assert.equal(h.x.guestsFailed, false, 'lỗi của phòng cũ không bật khối lỗi cho phòng mới');
  assert.equal(h.x.guestsGate.pending, true);
  h.respond(second, ok(6, 1));
  assert.equal(h.x.guests.reservationRoomId, 6);
  assert.equal(h.x.guestsGate.pending, false);
});

test('A6 Hộp đã đóng ⇒ kết quả và lỗi bị bỏ (không chạm trạng thái)', () => {
  const h = harness();
  h.x.select(A);
  const first = h.last();
  h.x.destroyed = true;
  h.respond(first, ok(5));
  h.fail(first);
  assert.equal(h.x.guests, null);
  assert.equal(h.x.guestsFailed, false);
  assert.equal(h.calls.gateStop, 0);
});

test('A7 Chọn lại đúng phòng đang có danh sách (không có lệnh ghi) ⇒ không gọi lại; bỏ chọn ⇒ xoá sạch cờ', async () => {
  const h = harness();
  await h.loaded(A);
  h.x.select(A);
  assert.equal(h.calls.requests.length, 1, 'không nạp lại khi danh sách còn đúng');
  h.x.guestsFailed = true;   // đang có dải lỗi / lệnh ghi chờ nạp lại / cổng mờ đang chạy ⇒ bỏ chọn phải xoá sạch
  h.x.guestsStale = true;
  h.x.guestsReloadGate.start();
  h.x.select(null);
  assert.deepEqual([h.x.guests, h.x.guestsFailed, h.x.guestsStale, h.x.guestsReloadGate.pending], [null, false, false, false]);
});

// ───────────────────────── (B) Nạp LẠI khi đã có danh sách ─────────────────────────

test('B1 Sau lệnh ghi (changed): danh sách cũ GIỮ, nạp lại KHÔNG qua khung xương — cổng riêng, mờ khi chờ quá 250 ms', async () => {
  const h = harness();
  const old = await h.loaded(A, 2);
  h.x.changed();
  assert.equal(h.x.guests, old, 'lệnh ghi xong KHÔNG xoá danh sách khách');
  assert.equal(h.x.guestsStale, true);
  assert.deepEqual(h.calls.reload, ['write']);
  h.x.select(A);   // lượt nạp lại đơn / lưới về ⇒ chọn lại phòng đang chọn
  assert.equal(h.x.guests, old, 'giữ danh sách trong lúc nạp lại');
  assert.equal(h.calls.requests.length, 2);
  assert.equal(h.calls.gateStart, 1, 'khung xương CHỈ ở lượt đầu của phòng (không bật lại)');
  assert.equal(h.calls.reloadStart, 1);
  assert.equal(h.x.guestsStale, false);
  assert.equal(h.x.guestsView.dim, false, 'chưa quá 250 ms ⇒ chưa mờ');
  h.x.guestsReloadGate.shown = true;
  assert.equal(h.x.guestsView.dim, true, 'quá ngưỡng ⇒ mờ nhẹ');
  assert.equal(h.x.guestsView.skeleton, false, 'không bao giờ khung xương khi nạp lại');
  assert.deepEqual(h.calls.moves, [5, 5], 'tóm tắt đổi phòng vẫn nạp lại');
  h.respond(h.last(), ok(5, 3));
  assert.equal(h.x.guests.guests.length, 3, 'danh sách mới thay vào');
  assert.equal(h.x.guestsReloadGate.pending, false);
  assert.equal(h.x.guestsView.dim, false);
});

test('B2 Nạp lại LỖI ⇒ GIỮ danh sách cũ + cờ lỗi (dải báo kèm «Thử lại»); «Thử lại» nạp lại giữ danh sách, xong thì hết lỗi', async () => {
  for (const [label, trigger] of [['lỗi mạng', (h, r) => h.fail(r)], ['không ok', (h, r) => h.respond(r, { ok: false, data: null })], ['không có dữ liệu', (h, r) => h.respond(r, { ok: true, data: null })]]) {
    const h = harness();
    const old = await h.loaded(A, 2);
    h.x.changed();
    h.x.select(A);
    trigger(h, h.last());
    assert.equal(h.x.guests, old, `${label}: danh sách cũ còn nguyên`);
    assert.equal(h.x.guestsFailed, true, `${label}: dải báo`);
    assert.equal(h.x.guestsReloadGate.pending, false, `${label}: hết mờ`);
    h.x.retryGuests();
    assert.equal(h.x.guestsFailed, false, `${label}: bấm Thử lại ⇒ dải báo biến`);
    assert.equal(h.x.guests, old, `${label}: vẫn giữ danh sách khi thử lại`);
    assert.equal(h.calls.gateStart, 1, `${label}: không quay về khung xương`);
    assert.equal(h.last().id, A.id);
    h.respond(h.last(), ok(5, 4));
    assert.equal(h.x.guests.guests.length, 4, `${label}: thử lại xong`);
    assert.equal(h.x.guestsFailed, false);
  }
});

test('B3 Đổi phòng GIỮA CHỪNG khi đang nạp lại ⇒ cổng mờ tắt (không mờ mãi), kết quả nạp lại của phòng cũ bị bỏ, phòng mới nạp lượt đầu', async () => {
  const h = harness();
  await h.loaded(A, 2);
  h.x.changed();
  h.x.select(A);
  const reload = h.last();
  assert.equal(h.x.guestsReloadGate.pending, true);
  h.x.select(B);
  assert.equal(h.x.guestsReloadGate.pending, false, 'cổng mờ của phòng cũ tắt ngay khi đổi phòng');
  assert.equal(h.x.guests, null, 'danh sách phòng cũ không vẽ cho phòng mới');
  assert.equal(h.x.guestsGate.pending, true, 'phòng mới: khung xương lượt đầu');
  h.respond(reload, ok(5, 9));
  h.fail(reload);
  assert.equal(h.x.guests, null, 'kết quả nạp lại của phòng cũ bị bỏ');
  assert.equal(h.x.guestsFailed, false);
  h.respond(h.last(), ok(6, 1));
  assert.equal(h.x.guests.reservationRoomId, 6);
  assert.equal(h.x.guestsView.dim, false);
});

test('B4 Bật / tắt «Không có giấy tờ» (toggleNoId): danh sách GIỮ (thẻ và ô tích không biến mất), nạp lại trong nền', async () => {
  const h = harness();
  const old = await h.loaded(A, 2);
  await h.x.toggleNoId({ id: 50, noIdDocument: false, documentState: 'Missing' });
  assert.equal(h.calls.sent, 1, 'lệnh ghi đã đi');
  assert.equal(h.x.guests, old, 'danh sách khách KHÔNG bị xoá về khung xương');
  assert.equal(h.calls.requests.length, 2, 'nhưng nạp lại');
  assert.equal(h.calls.gateStart, 1);
  assert.equal(h.calls.reloadStart, 1);
  assert.equal(h.x.noIdBusy.size, 0, 'ô tích mở lại sau khi xong');
});

test('B5 Lần nạp đầu sau khi hỏng nửa chừng: danh sách chưa có thì lệnh ghi (changed) rồi chọn lại phòng vẫn là lượt đầu (khung xương), không tưởng là nạp lại', () => {
  const h = harness();
  h.x.select(A);
  h.fail(h.last());
  h.x.changed();
  h.x.select(A);
  assert.equal(h.calls.requests.length, 2);
  assert.equal(h.calls.gateStart, 2, 'lượt đầu của phòng ⇒ khung xương');
  assert.equal(h.calls.reloadStart, 0);
  assert.equal(h.x.guestsFailed, false);
});

// ───────────────────────── (C) MẪU + i18n ─────────────────────────

test('C1 Mẫu: khối lỗi gọn (g-error-state compact) NẰM TRONG nhánh khung xương và «Thử lại» gọi retryGuests(); dải báo + «Thử lại» cho nạp lại; thân thẻ khách mờ theo guestsView', () => {
  const view = html('detail');
  const skeleton = view.slice(view.indexOf('@if (guests === null || guestsGate.pending) {'), view.indexOf('@for (g of guests.guests; track g.id) {'));
  assert.ok(skeleton.length > 100, 'tìm thấy nhánh khung xương');
  assert.match(skeleton, /@if \(guestsFailed && !guestsGate\.pending\) \{\s*<g-error-state compact title="reservation\.panel\.guestsFailed" retryLabel="reservation\.retry" \(retry\)="retryGuests\(\)" \/>\s*\} @else \{/, 'lỗi lượt đầu: khối lỗi gọn thay khung xương (đợi cổng nhả để không chớp)');
  assert.match(skeleton, /@for \(i of ghostsOf\(room\); track i\)/, 'khung xương vẫn còn cho lúc đang nạp');
  assert.match(view, /@if \(guestsFailed && guests !== null\) \{\s*<div class="g-note g-note--error" role="alert"><mat-icon>error<\/mat-icon><span class="g-note__body g-text--sm">\{\{ 'reservation\.panel\.guestsFailed' \| translate \}\}<\/span><g-button [^>]*\(click\)="retryGuests\(\)">/, 'nạp lại lỗi: dải báo + Thử lại, giữ danh sách');
  assert.match(view, /<div class="rv-sec" \[class\.is-loading\]="guestsView\.dim" \[attr\.aria-busy\]="guestsReloadGate\.pending">\s*<div class="rv-guests-head">/, 'thẻ khách mờ nhẹ khi nạp lại');
  assert.match(raw('detail', 'reservation-detail.component.html'), /<!-- NOFIELD-OK: lỗi nạp danh sách khách[^>]*-->/);
});

test('C2 Khoá i18n reservation.panel.guestsFailed có ở vi + en', () => {
  for (const lang of ['vi', 'en']) {
    const json = JSON.parse(raw('i18n', `${lang}.json`));
    assert.equal(typeof json.reservation.panel.guestsFailed, 'string', lang);
    assert.ok(json.reservation.panel.guestsFailed.length > 5, lang);
  }
});
