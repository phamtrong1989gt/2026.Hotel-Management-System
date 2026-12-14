// =============================================================================
// stock-transfer-util.test.mjs — canh HÀM THUẦN của module Chuyển kho (src/app/features/main/stock-transfer/stock-transfer.util.ts):
//   (1) số lượng R-12-07-8: đúng một lỗi theo thứ tự, KHÔNG làm tròn; câu từ chối của ô tiền lõi đổi sang câu của F-12-07;
//   (2) thiếu hàng R-12-07-10 (kể cả tồn 0 / âm) và tồn sau chuyển R-12-07-23; (3) ô chọn kho: nguồn gồm kho đã ngừng, đích chỉ đang dùng, Kho chính điền sẵn, đủ hai kho (R-12-07-5/6/30);
//   (4) thân lệnh đủ tám trường; (5) kết cục lệnh: RequestId mới sau Thành công / ERR-STATE, giữ ở lỗi khác; ghi chú đầu thân; (6) khoảng ngày lọc R-12-07-25;
//   (7) bảng sổ kho; (8) quyền FAIL-CLOSED; (9) lần chờ RequestId (R-12-07-19) mô phỏng cùng máy chủ giả: mất phản hồi đã ghi / chưa ghi × bấm lại · đóng mở lại hộp · F5 · đổi nội dung trong hộp (giữ mã) · từ chối không lưu (bỏ khỏi danh sách chờ) · chuyển lần hai · khi nào ERR-DUP được đóng hộp; (10) câu ERR-DUP.
//   Giới hạn nói thẳng: KHÔNG dựng component / gọi BE / xem trình duyệt. Đột biến thử trên BẢN SAO: đặt `STOCK_TRANSFER_FE_DIR` (thư mục bản sao phải nằm CẠNH `room-block`).
//   Chạy: `node --test scripts/tests/stock-transfer-util.test.mjs` hoặc `npm run check:unit`.
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { join } from 'node:path';
import { APP, loadTs } from './_ts-loader.mjs';

const DIR = process.env.STOCK_TRANSFER_FE_DIR || join(APP, 'features', 'main', 'stock-transfer');
let u;
let m;
let r;   // features/shared/request-intent.util — bộ ý định RequestId mà hộp dùng
const cleanups = [];

before(async () => {
  const util = await loadTs(join(DIR, 'stock-transfer.util.ts'));
  const model = await loadTs(join(DIR, 'stock-transfer.model.ts'));
  const intent = await loadTs(join(APP, 'features', 'shared', 'request-intent.util.ts'));
  u = util.mod;
  m = model.mod;
  r = intent.mod;
  cleanups.push(util.cleanup, model.cleanup, intent.cleanup);
});

after(() => cleanups.forEach((c) => c && c()));

const warehouses = [
  { id: 1, code: 'KHO_CHINH', name: 'Kho chính', isActive: true, isMain: true },
  { id: 2, code: 'BAR', name: 'Quầy bar', isActive: true, isMain: false },
  { id: 3, code: 'CU', name: 'Kho cũ', isActive: false, isMain: false },
];

test('số lượng: một lỗi theo thứ tự trống/≤0 → vượt trần → quá 3 lẻ; không làm tròn', () => {
  for (const v of [null, '', undefined, 0, -1, -0.0001]) assert.equal(u.quantityError(v), 'quantityPositive', String(v));
  assert.equal(u.quantityError(10000000), 'quantityTooLarge');
  assert.equal(u.quantityError(9999999.9991), 'quantityTooLarge');
  assert.equal(u.quantityError(1.2345), 'quantityScale');
  assert.equal(u.quantityError(0.0001), 'quantityScale');
  assert.equal(u.quantityError(9999999.9985), 'quantityScale');
  for (const v of [0.001, 1.5, 1.234, 9999999.999, 0.1 + 0.2 - 0.0000000000000000001]) assert.equal(u.quantityError(Math.round(v * 1000) / 1000), null, String(v));
});

test('câu từ chối của ô số lõi đổi sang câu của R-12-07-8; khoá khác giữ nguyên', () => {
  assert.equal(u.quantityMessageOfRejection('validate.moneyPrecision'), 'stock-transfer.err.quantityScale');
  assert.equal(u.quantityMessageOfRejection('validate.moneyTooLarge'), 'stock-transfer.err.quantityTooLarge');
  assert.equal(u.quantityMessageOfRejection('validate.moneySign'), 'stock-transfer.err.quantityPositive');
  assert.equal(u.quantityMessageOfRejection('validate.moneyFormat'), null);
  assert.equal(u.quantityMessageOfRejection(undefined), null);
});

test('số trong câu thông báo: kiểu Việt Nam, tối đa 3 lẻ', () => {
  assert.equal(u.sentenceNumber(1234.5), '1.234,5');
  assert.equal(u.sentenceNumber(9999999.999), '9.999.999,999');
  assert.equal(u.sentenceNumber(-3), '-3');
  assert.equal(u.sentenceNumber(null), '');
});

test('thiếu hàng: lớn hơn tồn (kể cả tồn 0 / âm); bằng tồn thì được; số lượng sai hoặc chưa biết tồn không tính', () => {
  assert.equal(u.isInsufficient(24.001, 24), true);
  assert.equal(u.isInsufficient(24, 24), false);
  assert.equal(u.isInsufficient(0.3, 0.1 + 0.2), false);
  assert.equal(u.isInsufficient(1, 0), true);
  assert.equal(u.isInsufficient(1, -5), true);
  assert.equal(u.isInsufficient(0, -5), false);
  assert.equal(u.isInsufficient(1, null), false);
});

test('tồn sau chuyển: nguồn trừ, đích cộng; chưa hợp lệ ⇒ null', () => {
  assert.equal(u.stockAfter(24, 10, -1), 14);
  assert.equal(u.stockAfter(6, 10, 1), 16);
  assert.equal(u.stockAfter(0.3, 0.1, -1), 0.2);
  assert.equal(u.stockAfter(-15, 10, 1), -5);
  assert.equal(u.stockAfter(null, 10, 1), null);
  assert.equal(u.stockAfter(6, 1.2345, 1), null);
});

test('ô chọn kho: nguồn gồm kho đã ngừng kèm nhãn, đích chỉ đang dùng; Kho chính điền sẵn; đủ hai kho', () => {
  assert.deepEqual(u.warehouseOptions(warehouses, false, '(đã ngừng)').map((x) => x.name), ['Kho chính', 'Quầy bar', 'Kho cũ (đã ngừng)']);
  assert.deepEqual(u.warehouseOptions(warehouses, true, '(đã ngừng)').map((x) => x.id), [1, 2]);
  assert.equal(u.defaultSourceId(warehouses), 1);
  assert.equal(u.defaultSourceId(warehouses.slice(1)), null);
  assert.equal(u.enoughWarehouses(warehouses), true);
  assert.equal(u.enoughWarehouses([warehouses[0]]), false);
  assert.equal(u.enoughWarehouses([warehouses[2], { ...warehouses[2], id: 4 }]), false, 'không có kho đích đang dùng');
  assert.equal(u.enoughWarehouses([warehouses[0], warehouses[2]]), true);
});

test('lỗi ô Kho đích: chưa chọn rồi trùng', () => {
  assert.equal(u.targetErrorKey(1, null), 'stock-transfer.err.targetRequired');
  assert.equal(u.targetErrorKey(1, 1), 'stock-transfer.err.sameWarehouse');
  assert.equal(u.targetErrorKey('1', 1), 'stock-transfer.err.sameWarehouse');
  assert.equal(u.targetErrorKey(1, 2), '');
});

test('ghi chú: đúng 500 được, 501 chặn', () => {
  assert.equal(u.noteTooLong('a'.repeat(500)), false);
  assert.equal(u.noteTooLong(` ${'a'.repeat(500)} `), false);
  assert.equal(u.noteTooLong('a'.repeat(501)), true);
  assert.equal(u.noteTooLong(null), false);
});

test('nút Lưu khoá khi chưa có ngày hệ thống, chưa đủ kho hoặc chưa biết tồn (tồn 0 là ĐÃ biết)', () => {
  assert.equal(u.transferBlocked(null, true, 5), true);
  assert.equal(u.transferBlocked('2026-11-21', false, 5), true);
  assert.equal(u.transferBlocked('2026-11-21', true, null), true);
  assert.equal(u.transferBlocked('2026-11-21', true, 0), false);
});

test('thân lệnh luôn đủ tám trường, trống = null, ghi chú cắt khoảng trắng', () => {
  const payload = u.buildTransferPayload({ productId: 7, fromWarehouseId: 1, toWarehouseId: 2, quantity: 10, note: '  bổ sung ' }, '2026-11-21', 0, 'r-1');
  assert.deepEqual(payload, { productId: 7, fromWarehouseId: 1, toWarehouseId: 2, quantity: 10, note: 'bổ sung', expectedDate: '2026-11-21', expectedStock: 0, requestId: 'r-1' });
  const empty = u.buildTransferPayload({ productId: '', fromWarehouseId: 0, toWarehouseId: null, quantity: '', note: '  ' }, null, null, 'r-2');
  assert.deepEqual(empty, { productId: null, fromWarehouseId: null, toWarehouseId: null, quantity: null, note: null, expectedDate: null, expectedStock: null, requestId: 'r-2' });
});

test('kết cục lệnh: khép ý định sau Thành công / ERR-DUP / ERR-STATE; giữ ở ERR-DAY / ERR-BUSY / ERR-INPUT / lỗi theo ô; ERR-DUP được nhận riêng', () => {
  const ok = u.readTransferOutcome({ status: true, data: { resultCode: 'OK' } });
  assert.deepEqual([ok.settled, ok.duplicate], [true, false]);
  for (const data of [{ resultCode: 'ERR-DUP', isDuplicate: true }, { resultCode: 'ERR-DUP' }, { isDuplicate: true }]) {
    const dup = u.readTransferOutcome({ status: true, data });
    assert.deepEqual([dup.ok, dup.settled, dup.duplicate], [true, true, true], JSON.stringify(data));
  }
  const state = u.readTransferOutcome({ status: false, message: 'đổi', data: { resultCode: 'ERR-STATE', currentSourceStock: 0 } });
  assert.deepEqual([state.settled, state.duplicate, state.currentSourceStock], [true, false, 0]);
  for (const code of ['ERR-DAY', 'ERR-BUSY', 'ERR-INPUT', 'NO_SYSTEM_DATE', '']) {
    assert.equal(u.readTransferOutcome({ status: false, data: { resultCode: code } }).settled, false, code);
  }
  assert.equal(u.readTransferOutcome({ status: false, field: 'Quantity', message: 'x' }).field, 'Quantity');
});

test('bị từ chối RÕ: chỉ lỗi theo ô, ERR-BUSY, ERR-DAY, ERR-INPUT, NO_SYSTEM_DATE; lỗi chung / 500 / mất mạng / hết phiên không tính', () => {
  for (const code of ['ERR-BUSY', 'ERR-DAY', 'ERR-INPUT', 'NO_SYSTEM_DATE']) assert.equal(u.readTransferOutcome({ status: false, data: { resultCode: code } }).rejected, true, code);
  assert.equal(u.readTransferOutcome({ status: false, field: 'Quantity', message: 'x' }).rejected, true);
  for (const res of [{ status: false, message: 'lỗi chung' }, { status: false, data: { resultCode: '' } }, { status: false, data: { resultCode: 'ERR-500' } }, null, undefined, 'x', {},
    { status: 500, error: 'x' }, { status: 401 }, { status: true, data: { resultCode: 'OK' } }, { status: true, data: { resultCode: 'ERR-DUP' } }, { status: false, data: { resultCode: 'ERR-STATE' } }]) {
    assert.equal(u.readTransferOutcome(res).rejected, false, JSON.stringify(res));
  }
});

// ─── Lần chờ RequestId (R-12-07-19) ─────────────────────────────────────────

/** Kho phiên giả (sống qua «F5»); `broken` = mọi hàm ném. */
function fakeStorage(broken = false) {
  const data = new Map();
  const guard = () => { if (broken) throw new Error('storage blocked'); };
  return {
    data,
    getItem: (k) => { guard(); return data.has(k) ? data.get(k) : null; },
    setItem: (k, v) => { guard(); data.set(k, v); },
    removeItem: (k) => { guard(); data.delete(k); },
  };
}

/** Một «trình duyệt»: kho phiên + bộ nhớ phiên trang + máy chủ giả ghi theo RequestId; `send` đi đúng đường của hộp (next → gửi → đọc kết cục → settle). */
function world({ broken = false } = {}) {
  const storage = fakeStorage(broken);
  const slips = [];
  const stored = new Map();
  let memory = new Map();
  let counter = 0;
  let today = '2026-11-21';
  const nextDay = (day) => { today = day; };
  const key = u.pendingKey(7, 11);
  const open = () => new r.RequestIntent(storage, key, memory, () => `id-${++counter}`);
  const reload = () => { memory = new Map(); };
  /** `network`: 'ok' · 'lost-written' (máy chủ ghi, mất phản hồi) · 'lost-unwritten' (không tới máy chủ) · 'field' hoặc mã từ chối KHÔNG lưu ('ERR-BUSY' …) · 'generic' (lỗi chung không mã không ô). Máy chủ giả tra RequestId TRƯỚC (R-12-07-19). */
  const send = (intent, form, network = 'ok') => {
    const { requestId, ownRepeat } = intent.next(u.transferFingerprint(form));
    if (network === 'lost-unwritten') return { requestId, ownRepeat, outcome: null };
    const sent = u.buildTransferPayload(form, today, 24, requestId);
    let response;
    if (stored.has(requestId)) {
      response = { status: true, data: { resultCode: 'ERR-DUP', isDuplicate: true, transfer: stored.get(requestId) } };
    } else if (network === 'generic') {
      response = { status: false, message: 'lỗi chung' };
    } else if (network.startsWith('ERR-') || network === 'field' || network === 'NO_SYSTEM_DATE') {
      response = { status: false, field: network === 'field' ? 'Quantity' : undefined, data: network === 'field' ? undefined : { resultCode: network } };
    } else {
      const slip = { id: slips.length + 1, date: `${today}T00:00:00`, createdDate: `${today}T08:15:00`, ...sent };
      slips.push(slip);
      stored.set(requestId, slip);
      response = { status: true, data: { resultCode: 'OK', transfer: slip } };
    }
    if (network === 'lost-written') return { requestId, ownRepeat, outcome: null };
    const outcome = u.readTransferOutcome(response);
    if (outcome.settled) intent.settle(requestId);
    else if (outcome.rejected) intent.reject(requestId);
    const slip = response.data?.transfer;
    return { requestId, ownRepeat, outcome, kind: outcome.duplicate ? u.duplicateKind(slip, sent) : null, view: outcome.duplicate ? u.duplicateView(slip, sent, ownRepeat) : null };
  };
  /** Các lần chờ đang nằm trong kho phiên. */
  const pending = () => r.parsePendingRequests(storage.data.get(key));
  return { storage, slips, open, reload, send, key, pending, nextDay };
}

const X = { productId: 7, fromWarehouseId: 1, toWarehouseId: 2, quantity: 10, note: 'bổ sung' };
const Y = { ...X, quantity: 3 };

for (const [label, between] of [
  ['bấm lại trong hộp', (w, intent) => intent],
  ['đóng mở lại hộp', (w) => w.open()],
  ['tải lại trang (F5)', (w) => { w.reload(); return w.open(); }],
]) {
  test(`mất phản hồi ĐÃ ghi → ${label}: cùng mã, nhận ERR-DUP, không ghi lần hai`, () => {
    const w = world();
    const first = w.open();
    const lost = w.send(first, X, 'lost-written');
    const again = w.send(between(w, first), { ...X, note: '  bổ sung ' });
    assert.equal(again.requestId, lost.requestId);
    assert.equal(again.outcome.duplicate, true);
    assert.equal(again.view, label === 'bấm lại trong hộp' ? 'same' : 'check', 'mã lấy từ kho không đóng hộp');
    assert.equal(w.slips.length, 1);
  });

  test(`mất phản hồi CHƯA ghi → ${label}: cùng mã, ghi đúng một lần`, () => {
    const w = world();
    const first = w.open();
    const lost = w.send(first, X, 'lost-unwritten');
    const again = w.send(between(w, first), X);
    assert.equal(again.requestId, lost.requestId);
    assert.equal(again.outcome.duplicate, false);
    assert.equal(w.slips.length, 1);
  });
}

test('chuyển tiếp lần hai hợp lệ sau khi thành công (cùng nội dung, cùng hộp / hộp mới / sau F5) ⇒ mã MỚI, ghi thêm phiếu', () => {
  const w = world();
  const intent = w.open();
  const a = w.send(intent, X);
  const b = w.send(intent, X);
  const c = w.send(w.open(), X);
  w.reload();
  const d = w.send(w.open(), X);
  assert.equal(new Set([a, b, c, d].map((x) => x.requestId)).size, 4);
  assert.equal(w.slips.length, 4);
  assert.equal(w.storage.data.size, 0, 'không còn lần chờ');
});

test('sau khi ERR-DUP đã khép, gửi lại cùng nội dung là ý định mới', () => {
  const w = world();
  w.send(w.open(), X, 'lost-written');
  const intent = w.open();
  const dup = w.send(intent, X);
  const next = w.send(intent, X);
  assert.notEqual(next.requestId, dup.requestId);
  assert.equal(w.slips.length, 2);
});

test('trong một hộp: X mất (đã ghi) → đổi kho đích → gửi ⇒ cùng mã, ERR-DUP «khác nội dung», một phiếu', () => {
  const w = world();
  const intent = w.open();
  const x = w.send(intent, X, 'lost-written');
  const changed = w.send(intent, { ...X, toWarehouseId: 3 });
  assert.equal(changed.requestId, x.requestId);
  assert.deepEqual([changed.outcome.duplicate, changed.kind], [true, 'changed']);
  assert.equal(w.slips.length, 1);
  assert.equal(w.slips[0].toWarehouseId, 2);
  const confirmed = w.send(intent, { ...X, toWarehouseId: 3 });   // đã được báo rồi mới bấm lần nữa ⇒ ý định mới
  assert.notEqual(confirmed.requestId, x.requestId);
  assert.equal(w.slips.length, 2);
});

test('trong một hộp: X mất (chưa ghi) → đổi nội dung → gửi ⇒ cùng mã, ghi đúng Y, một phiếu', () => {
  const w = world();
  const intent = w.open();
  const x = w.send(intent, X, 'lost-unwritten');
  const y = w.send(intent, Y);
  assert.equal(y.requestId, x.requestId);
  assert.equal(y.outcome.duplicate, false);
  assert.deepEqual(w.slips.map((s) => s.quantity), [3]);
  assert.equal(w.storage.data.size, 0);
});

for (const code of ['ERR-BUSY', 'ERR-DAY', 'ERR-INPUT', 'NO_SYSTEM_DATE', 'field']) {
  test(`trong một hộp: bị từ chối rõ (${code}) → bỏ lần chờ trong kho, đổi nội dung hộp vẫn GIỮ mã`, () => {
    const w = world();
    const intent = w.open();
    const rejected = w.send(intent, X, code);
    assert.deepEqual(w.pending(), [], 'chắc chắn không ghi ⇒ không còn lần chờ');
    const retried = w.send(intent, Y);
    assert.equal(retried.requestId, rejected.requestId);
    assert.deepEqual(w.slips.map((s) => s.quantity), [3]);
  });
}

for (const [label, firstNet, secondNet, expectedKind] of [
  ['X ghi rồi mất, Y mất', 'lost-written', 'lost-written', 'same'],
  ['X chưa tới, Y chưa tới', 'lost-unwritten', 'lost-unwritten', null],
  ['X chưa tới, Y ghi rồi mất', 'lost-unwritten', 'lost-written', 'changed'],
]) {
  test(`X mất → đổi Y → lại mất → F5 → gửi X: dùng lại mã cũ, đúng một phiếu (${label})`, () => {
    const w = world();
    const intent = w.open();
    const x = w.send(intent, X, firstNet);
    const y = w.send(intent, Y, secondNet);
    assert.equal(y.requestId, x.requestId);
    w.reload();
    const back = w.send(w.open(), X);
    assert.equal(back.requestId, x.requestId);
    assert.equal(back.kind, expectedKind);
    assert.notEqual(back.view, 'same', 'mã lấy từ kho không đóng hộp');
    assert.equal(w.slips.length, 1);
  });
}

test('hộp mở lại dùng mã từ kho thì GIỮ mã đó như của mình khi đổi nội dung, và dấu mới cũng được nhớ', () => {
  const w = world();
  const x = w.send(w.open(), X, 'lost-unwritten');
  w.reload();
  const reopened = w.open();
  assert.equal(w.send(reopened, X, 'lost-unwritten').requestId, x.requestId);
  assert.equal(w.send(reopened, Y, 'lost-unwritten').requestId, x.requestId);
  w.reload();
  assert.equal(w.send(w.open(), Y).requestId, x.requestId);
  assert.equal(w.slips.length, 1);
});

test('hộp mới / sau F5 gửi nội dung KHÁC mọi lần đã gửi ⇒ mã mới của hộp; lần chờ cũ vẫn còn để quay lại ở hộp khác', () => {
  const w = world();
  const x = w.send(w.open(), X, 'lost-written');
  w.reload();
  const other = w.send(w.open(), Y, 'lost-unwritten');
  assert.notEqual(other.requestId, x.requestId);
  const back = w.send(w.open(), X);
  assert.equal(back.requestId, x.requestId);
  assert.deepEqual([back.kind, back.view], ['same', 'check']);
  assert.equal(w.slips.length, 1);
});

test('mã chưa khép của CHÍNH hộp được ưu tiên hơn lần chờ khác có nội dung trùng', () => {
  const w = world();
  const old = w.send(w.open(), X, 'lost-unwritten');
  const intent = w.open();
  const mine = w.send(intent, Y, 'lost-unwritten');
  assert.notEqual(mine.requestId, old.requestId);
  assert.equal(w.send(intent, X, 'lost-unwritten').requestId, mine.requestId);
});

test('lần chờ chỉ bị bỏ khi MỌI lần gửi của mã đều bị từ chối rõ: đã có lần mất phản hồi thì giữ', () => {
  for (const lost of ['lost-unwritten', 'generic']) {
    const w = world();
    const intent = w.open();
    const x = w.send(intent, X, lost);
    w.send(intent, Y, 'ERR-BUSY');
    w.send(intent, Y, 'field');
    assert.deepEqual(w.pending().map((e) => [e.requestId, e.open]), [[x.requestId, 1]], lost);
    w.reload();
    assert.equal(w.send(w.open(), X).requestId, x.requestId, lost);
  }
});

for (const second of ['lost-unwritten', 'generic']) {
  test(`chuỗi D (#22): X mất (đã ghi) → hộp mới gửi Z hỏng (${second}) → đổi về X ⇒ nhắc kiểm sổ, chưa gửi; bấm lại dùng mã của X, một phiếu`, () => {
    const Z = { ...X, quantity: 5 };
    const w = world();
    const x = w.send(w.open(), X, 'lost-written');
    const intent = w.open();
    w.send(intent, Z, second);
    assert.equal(intent.needsCheck(u.transferFingerprint(X)), true);
    assert.equal(intent.needsCheck(u.transferFingerprint(X)), false, 'bấm lần nữa thì đi tiếp');
    assert.equal(w.send(intent, X).requestId, x.requestId);
    assert.equal(w.slips.length, 1);
  });
}

test('không đan nhau thì không nhắc: lần đầu, bấm lại cùng nội dung, sửa sang nội dung chưa từng gửi', () => {
  const w = world();
  const intent = w.open();
  assert.equal(intent.needsCheck(u.transferFingerprint(X)), false);
  w.send(intent, X, 'lost-unwritten');
  assert.equal(intent.needsCheck(u.transferFingerprint(X)), false);
  assert.equal(intent.needsCheck(u.transferFingerprint({ ...X, quantity: 5 })), false);
});

test('chuỗi A: X mất (đã ghi) → hộp mới gửi Z bị từ chối → đổi về X ⇒ ra mã của X, không ghi lần hai, giữ hộp', () => {
  const Z = { ...X, quantity: 5 };
  const w = world();
  const x = w.send(w.open(), X, 'lost-written');
  const intent = w.open();
  const z = w.send(intent, Z, 'ERR-BUSY');
  assert.notEqual(z.requestId, x.requestId);
  const back = w.send(intent, X);
  assert.equal(back.requestId, x.requestId);
  assert.deepEqual([back.ownRepeat, back.view], [false, 'check']);
  assert.equal(w.slips.length, 1);
  assert.deepEqual(w.pending(), []);
});

test('chuỗi C: X bị từ chối → hộp mới gửi Z mất → đổi X mất (đã ghi) → hộp sau gửi X ⇒ không chọn mã bị từ chối', () => {
  const Z = { ...X, quantity: 5 };
  const w = world();
  const rejected = w.send(w.open(), X, 'ERR-INPUT');
  const intent = w.open();
  const z = w.send(intent, Z, 'lost-unwritten');
  const x = w.send(intent, X, 'lost-written');
  assert.equal(x.requestId, z.requestId);
  const later = w.send(w.open(), X);
  assert.notEqual(later.requestId, rejected.requestId);
  assert.equal(later.requestId, z.requestId);
  assert.deepEqual([later.outcome.duplicate, later.view], [true, 'check']);
  assert.equal(w.slips.length, 1);
});

test('lần chờ cũ trùng nội dung của lượt chuyển mới: giữ hộp, bấm lần nữa mới ghi bằng mã mới', () => {
  const w = world();
  w.send(w.open(), X, 'lost-written');
  w.reload();
  w.nextDay('2026-11-22');
  const intent = w.open();
  const old = w.send(intent, X);
  assert.deepEqual([old.outcome.duplicate, old.view], [true, 'check']);
  assert.equal(w.slips.length, 1);
  const again = w.send(intent, X);
  assert.notEqual(again.requestId, old.requestId);
  assert.deepEqual([again.outcome.duplicate, again.view, w.slips.length], [false, null, 2]);
});

test('hộp đã gửi mã nhưng ngày hệ thống đã sang ngày khác phiếu ⇒ không đóng', () => {
  const w = world();
  const intent = w.open();
  w.send(intent, X, 'lost-written');
  w.nextDay('2026-11-22');
  const again = w.send(intent, X);
  assert.deepEqual([again.ownRepeat, again.view], [true, 'check']);
  assert.equal(w.slips.length, 1);
});

test('cờ «hộp đã gửi»: lần đầu false, gửi lại true, mã lấy từ kho luôn false, mã mới sau khi khép lại false', () => {
  const w = world();
  const intent = w.open();
  assert.equal(w.send(intent, X, 'lost-unwritten').ownRepeat, false);
  assert.equal(w.send(intent, X, 'lost-unwritten').ownRepeat, true);
  const adopted = w.open();
  assert.equal(w.send(adopted, X, 'lost-unwritten').ownRepeat, false);
  assert.equal(w.send(adopted, X).ownRepeat, false);
  assert.equal(w.send(adopted, X).ownRepeat, false);
  const fresh = w.open();
  w.send(fresh, Y);
  assert.equal(w.send(fresh, Y, 'lost-unwritten').ownRepeat, false, 'sau khi khép là mã chưa gửi');
});

test('ERR-DUP chỉ đóng hộp khi hộp đã gửi mã VÀ phiếu mang ngày hệ thống hiện tại VÀ trùng nội dung', () => {
  const sent = u.buildTransferPayload(X, '2026-11-21', 24, 'r');
  const slip = { id: 3, date: '2026-11-21T00:00:00', productId: 7, fromWarehouseId: 1, toWarehouseId: 2, quantity: 10, note: 'bổ sung' };
  assert.equal(u.duplicateView(slip, sent, true), 'same');
  assert.equal(u.duplicateView(slip, sent, false), 'check');
  assert.equal(u.duplicateView({ ...slip, date: '2026-11-20T00:00:00' }, sent, true), 'check');
  assert.equal(u.duplicateView({ ...slip, date: undefined }, sent, true), 'check');
  assert.equal(u.duplicateView(slip, { ...sent, expectedDate: null }, true), 'check');
  assert.equal(u.duplicateView({ ...slip, quantity: 3 }, sent, true), 'changed');
  assert.equal(u.duplicateView(null, sent, true), 'unknown');
});

test('ngày giờ tạo phiếu: giữ nguyên giờ máy chủ, không đổi múi giờ', () => {
  assert.equal(u.formatDmyHm('2026-11-21T23:59:10.5'), '21/11/2026 23:59');
  assert.equal(u.formatDmyHm('2026-11-21 08:05:00'), '21/11/2026 08:05');
  assert.equal(u.formatDmyHm('2026-11-21'), '21/11/2026');
  assert.equal(u.formatDmyHm(null), '');
  assert.equal(u.formatDmyHm('x'), '');
});

test('sau ERR-STATE: khép, lần gửi sau trong cùng hộp mang mã mới', () => {
  const w = world();
  const intent = w.open();
  const state = w.send(intent, X, 'ERR-STATE');
  assert.equal(state.outcome.settled, true);
  const next = w.send(intent, X);
  assert.notEqual(next.requestId, state.requestId);
  assert.equal(w.slips.length, 1);
});

test('dấu nội dung: đủ năm ô người dùng chọn; ngày / tồn đã đọc KHÔNG vào dấu', () => {
  const base = u.transferFingerprint(X);
  for (const change of [{ productId: 8 }, { fromWarehouseId: 3 }, { toWarehouseId: 3 }, { quantity: 10.001 }, { note: 'khác' }]) {
    assert.notEqual(u.transferFingerprint({ ...X, ...change }), base, JSON.stringify(change));
  }
  assert.equal(u.transferFingerprint({ ...X, expectedStock: 5, expectedDate: '2026-11-22' }), base);
  assert.equal(u.transferFingerprint({ ...X, productId: '7', note: ' bổ sung ' }), base);
});

test('kho trình duyệt ném: vẫn giữ mã trong phiên trang (bấm lại, đóng mở lại hộp)', () => {
  const w = world({ broken: true });
  const first = w.open();
  const lost = w.send(first, X, 'lost-written');
  assert.equal(w.send(first, X, 'lost-unwritten').requestId, lost.requestId);
  const again = w.send(w.open(), X);
  assert.equal(again.requestId, lost.requestId);
  assert.equal(w.slips.length, 1);
});

test('khoá lưu theo người dùng + khách sạn; chưa biết người dùng thì không lưu chung', () => {
  assert.equal(u.pendingKey(7, 11), 'stock-transfer:pending:7:11');
  assert.notEqual(u.pendingKey(8, 11), u.pendingKey(7, 11));
  assert.notEqual(u.pendingKey(7, 22), u.pendingKey(7, 11));
  for (const [user, dept] of [[null, 11], ['', 11], [0, 11], [7, 0], [7, null]]) assert.equal(u.pendingKey(user, dept), null);
  const storage = fakeStorage();
  const memory = new Map();
  let n = 0;
  const open = (key) => new r.RequestIntent(storage, key, memory, () => `k-${++n}`);
  const idOf = (intent, form) => intent.next(u.transferFingerprint(form)).requestId;
  const mine = idOf(open(u.pendingKey(7, 11)), X);
  assert.notEqual(idOf(open(u.pendingKey(8, 11)), X), mine);
  assert.notEqual(idOf(open(u.pendingKey(7, 22)), X), mine);
  const anonymous = open(null);
  const held = idOf(anonymous, X);
  assert.equal(idOf(anonymous, Y), held, 'chưa biết người dùng vẫn giữ mã trong hộp');
  assert.notEqual(idOf(open(null), X), held);
  assert.equal(storage.data.size, 3);
});

test('đọc kho hỏng / rác ⇒ rỗng; quá trần thì bỏ lần chờ cũ nhất', () => {
  assert.deepEqual(r.parsePendingRequests('{'), []);
  assert.deepEqual(r.parsePendingRequests('{"requestId":"a"}'), []);
  const raw = [{ requestId: '', fingerprints: ['f'] }, null, { requestId: 'b', fingerprints: [] }, { requestId: 'c', fingerprint: 'f' }, { requestId: 'x'.repeat(65), fingerprints: ['f'] }, { requestId: 'a', fingerprints: ['f', '', 5, 'g'] }];
  assert.deepEqual(r.parsePendingRequests(JSON.stringify(raw)), [{ requestId: 'a', fingerprints: ['f', 'g'], open: 1 }]);
  for (const [stored, open] of [[3, 3], [0, 1], [-2, 1], [1.5, 1], ['2', 1], [undefined, 1]]) {
    assert.equal(r.parsePendingRequests(JSON.stringify([{ requestId: 'a', fingerprints: ['f'], open: stored }]))[0].open, open, String(stored));
  }
  const storage = fakeStorage();
  const memory = new Map();
  let n = 0;
  const ids = Array.from({ length: 12 }, (_, i) => new r.RequestIntent(storage, 'k', memory, () => `c-${++n}`).next(`f${i}`).requestId);
  assert.equal(new Set(ids).size, 12);
  const kept = JSON.parse(storage.data.get('k'));
  assert.equal(kept.length, 10);
  assert.deepEqual(kept[0].fingerprints, ['f2']);
  const one = new r.RequestIntent(storage, 'k', new Map(), () => `d-${++n}`);
  const own = one.next('f5').requestId;
  one.next('f5');
  one.next('z');
  assert.deepEqual(JSON.parse(storage.data.get('k')).find((e) => e.requestId === own).fingerprints, ['f5', 'z'], 'một lần chờ nhớ mọi dấu, không lặp');
});

test('ERR-DUP: so phiếu THẬT với thân lệnh vừa gửi — trùng / khác từng ô / không kèm phiếu', () => {
  const sent = u.buildTransferPayload(X, '2026-11-21', 24, 'r');
  const slip = { id: 3, productId: 7, fromWarehouseId: 1, toWarehouseId: 2, quantity: 10.0, note: 'bổ sung' };
  assert.equal(u.duplicateKind(slip, sent), 'same');
  assert.equal(u.duplicateKind({ ...slip, note: null }, { ...sent, note: null }), 'same');
  for (const change of [{ productId: 8 }, { fromWarehouseId: 3 }, { toWarehouseId: 3 }, { quantity: 10.001 }, { note: 'khác' }, { note: null }]) {
    assert.equal(u.duplicateKind({ ...slip, ...change }, sent), 'changed', JSON.stringify(change));
  }
  assert.equal(u.duplicateKind(null, sent), 'unknown');
});

test('ghi chú đầu thân: ERR-STATE cảnh báo, còn lại lỗi; chỉ ERR-DAY có «Dùng ngày mới»', () => {
  assert.deepEqual(u.noteOfOutcome({ code: 'ERR-STATE', message: 'a' }), { tone: 'warn', text: 'a', useNewDate: false });
  assert.deepEqual(u.noteOfOutcome({ code: 'ERR-DAY', message: 'b' }), { tone: 'error', text: 'b', useNewDate: true });
  assert.deepEqual(u.noteOfOutcome({ code: 'ERR-BUSY', message: 'c' }), { tone: 'error', text: 'c', useNewDate: false });
});

test('ngữ cảnh hộp và tồn: ngày dạng máy chủ đọc đúng ngày; dữ liệu lạ ⇒ null', () => {
  assert.equal(u.formContextOf({ systemDate: '2026-11-21T00:00:00', warehouses: [] }).systemDate, '2026-11-21');
  assert.equal(u.formContextOf({ systemDate: null, warehouses: [] }).systemDate, null);
  assert.equal(u.formContextOf({}), null);
  assert.deepEqual(u.stockOf({ unitName: 'chai', fromStock: 0, toStock: null }), { systemDate: null, unitName: 'chai', fromStock: 0, toStock: null });
  assert.equal(u.stockOf(null), null);
});

test('khoảng ngày lọc: chỉ sai khi đủ hai đầu và Từ > Đến', () => {
  assert.equal(u.dateRangeInvalid({ dateFrom: '2026-11-22', dateTo: '2026-11-21' }), true);
  assert.equal(u.dateRangeInvalid({ dateFrom: '2026-11-21', dateTo: '2026-11-21' }), false);
  assert.equal(u.dateRangeInvalid({ dateFrom: '2026-11-22' }), false);
  assert.equal(u.dateRangeInvalid({}), false);
});

test('bảng sổ kho: loại, kho kèm nhãn ngừng, thay đổi tồn có dấu', () => {
  const rows = u.movementRows([
    { id: 1, type: m.STOCK_TRANSFER_MOVEMENT.Export, warehouseId: 3, warehouseName: 'Kho cũ', warehouseActive: false, quantity: 10, stockChange: -10 },
    { id: 2, type: m.STOCK_TRANSFER_MOVEMENT.Import, warehouseId: 2, warehouseName: 'Quầy bar', warehouseActive: true, quantity: 10, stockChange: 10 },
  ], '(đã ngừng)', (n) => String(n));
  assert.deepEqual(rows.map((r) => [r.typeKey, r.warehouse, r.change]), [
    ['stock-transfer.movementExport', 'Kho cũ (đã ngừng)', '−10'],
    ['stock-transfer.movementImport', 'Quầy bar', '+10'],
  ]);
});

test('quyền FAIL-CLOSED: hành động thiếu nhận khoá giả khi controller đã đăng ký; không đè khoá thật', () => {
  const keys = u.failClosedRoleKeys({ Index: 'h1' }, true, m.STOCK_TRANSFER_ROLE_ACTIONS);
  assert.deepEqual(keys, { Index: 'h1', Detail: '__no-role-Detail__', Create: '__no-role-Create__' });
  assert.deepEqual(u.failClosedRoleKeys({}, false, m.STOCK_TRANSFER_ROLE_ACTIONS), {});
});

test('kho đích điền sẵn: chỉ khi đúng MỘT kho đang dùng khác nguồn và ô trống / trùng nguồn — không đè lựa chọn hợp lệ', () => {
  assert.equal(u.autoTargetId(warehouses, 1, null), 2, 'khách sạn còn đúng một kho đích');
  assert.equal(u.autoTargetId(warehouses, 2, 2), 1, 'đổi nguồn trùng đích ⇒ lấy kho còn lại');
  assert.equal(u.autoTargetId(warehouses, 1, 2), null, 'đã chọn hợp lệ ⇒ giữ');
  assert.equal(u.autoTargetId(warehouses, 3, null), null, 'nguồn là kho đã ngừng ⇒ còn hai kho đích, không đoán');
  assert.equal(u.autoTargetId(warehouses, null, null), null);
  assert.equal(u.autoTargetId([...warehouses, { id: 4, code: 'K4', name: 'Kho 4', isActive: true, isMain: false }], 1, null), null, 'hai ứng viên ⇒ người dùng tự chọn');
});

test('kho nguồn khi mở hộp: kho nơi gọi đưa vào đè Kho chính; không có / lạ ⇒ Kho chính', () => {
  assert.equal(u.initialSourceId(warehouses, 2), 2);
  assert.equal(u.initialSourceId(warehouses, 3), 3, 'kho đã ngừng vẫn chuyển hàng RA được');
  assert.equal(u.initialSourceId(warehouses, null), 1);
  assert.equal(u.initialSourceId(warehouses, 99), 1);
});

test('danh sách ô lọc nạp sẵn: xếp theo tên, người tạo trùng tên thêm số; dữ liệu lạ ⇒ null', () => {
  const options = u.filterOptionsOf({ products: [{ id: 2, name: 'Lạc' }, { id: 1, name: 'Bia' }], creators: [{ id: 8, name: 'An' }, { id: 7, name: 'An' }, { id: 9, name: 'Bình' }] });
  assert.deepEqual(options.products.map((x) => x.id), [1, 2]);
  assert.deepEqual(options.creators.map((x) => x.name), ['An (#7)', 'An (#8)', 'Bình']);
  assert.equal(u.filterOptionsOf(null), null);
  assert.equal(u.filterOptionsOf({ products: [] }), null);
});

test('mở hộp từ màn Stock: quyền đọc theo controller StockTransfer, hành động thiếu nhận khoá giả', () => {
  const keys = u.transferRoleKey((action) => (action === 'Create' ? 'h-create' : undefined));
  assert.deepEqual(keys, { Index: '__no-role-StockTransfer-Index__', Detail: '__no-role-StockTransfer-Detail__', Create: 'h-create' });
});

test('khoá lưu lần chờ giữ nguyên chuỗi cũ (lần chờ đã lưu trước đó còn đọc được)', () => {
  assert.equal(u.pendingKey(7, 11), 'stock-transfer:pending:7:11');
  assert.equal(u.pendingKey(0, 11), null);
  assert.equal(u.pendingKey(7, 0), null);
});
