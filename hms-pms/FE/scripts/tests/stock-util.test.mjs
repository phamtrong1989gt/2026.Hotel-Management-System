// =============================================================================
// stock-util.test.mjs — canh HÀM THUẦN của module Kho #38 (src/app/features/main/stock/stock.util.ts):
//   (1) số lượng nhập R-12-03-5: đúng một lỗi theo thứ tự, KHÔNG làm tròn; câu từ chối của ô tiền lõi đổi sang câu của F-12-03 (lessons #18);
//   (2) tồn sau nhập + cảnh báo vẫn âm (R-12-03-10, UI-12-03-7); thay đổi tồn có dấu (UI-12-02-7); (3) ô chọn kho / kho điền sẵn (R-12-03-4, R-12-01-20);
//   (4) thân lệnh đủ bảy trường (lessons #13) + dấu nội dung không có ngày; (5) chặn Lưu tới khi tải xong (lessons #27); (6) ERR-DUP chỉ coi là đã ghi khi khớp (lessons #22);
//   (7) RequestId theo ý định qua `RequestIntent` dùng chung: mất phản hồi · ERR-DAY + «Dùng ngày mới» · Thành công; (8) bộ lọc: danh sách Id / mã enum có 0, khoảng ngày, ngày tra, ngưỡng;
//   (9) M7: khoá ô ngày NA-27 / NA-28, ngày quá ngày hệ thống, lối sửa chỉ tới màn có thật; (10) tên cột sắp của M1 đổi về chữ BE; (11) quyền FAIL-CLOSED; (12) dừng sau `await`.
//   Giới hạn nói thẳng: KHÔNG dựng component / gọi BE / xem trình duyệt. Đột biến thử trên BẢN SAO ngoài cây git: đặt `STOCK_FE_DIR` (bản sao phải có `../room-block` và `../../shared` cạnh nó).
//   Chạy: `node --test scripts/tests/stock-util.test.mjs` hoặc `npm run check:unit`.
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { join } from 'node:path';
import { APP, ROOT, extractExportedFunctions, loadTs } from './_ts-loader.mjs';

const DIR = process.env.STOCK_FE_DIR || join(APP, 'features', 'main', 'stock');
let u;
let m;
let ri;
const cleanups = [];

before(async () => {
  const util = await loadTs(join(DIR, 'stock.util.ts'));
  const model = await loadTs(join(DIR, 'stock.model.ts'));
  const intent = await loadTs(join(DIR, '..', '..', 'shared', 'request-intent.util.ts'));
  u = util.mod;
  m = model.mod;
  ri = intent.mod;
  cleanups.push(util.cleanup, model.cleanup, intent.cleanup);
});

after(() => cleanups.forEach((c) => c && c()));

const warehouses = [
  { id: 1, code: 'KHO_CHINH', name: 'Kho chính', isActive: true, isMain: true },
  { id: 2, code: 'BAR', name: 'Quầy bar', isActive: true, isMain: false },
  { id: 3, code: 'CU', name: 'Kho cũ', isActive: false, isMain: false },
];

test('số lượng nhập: một lỗi theo thứ tự trống/≤0 → vượt trần → quá 3 lẻ; không làm tròn', () => {
  for (const v of [null, '', undefined, 0, -1, -0.0001, 'abc']) assert.equal(u.quantityError(v), 'quantityPositive', String(v));
  assert.equal(u.quantityError(10000000), 'quantityTooLarge');
  assert.equal(u.quantityError(9999999.9991), 'quantityTooLarge');
  assert.equal(u.quantityError(9999999.999), null);
  assert.equal(u.quantityError(1.2345), 'quantityScale');
  assert.equal(u.quantityError(0.001), null);
  assert.equal(u.quantityError('24'), null);
  assert.equal(u.quantityMessageOfRejection('validate.moneyPrecision'), 'stock.err.quantityScale');
  assert.equal(u.quantityMessageOfRejection('validate.moneyTooLarge'), 'stock.err.quantityTooLarge');
  assert.equal(u.quantityMessageOfRejection('validate.moneySign'), 'stock.err.quantityPositive');
  assert.equal(u.quantityMessageOfRejection('validate.moneyFormat'), null);
});

test('tồn sau nhập = tồn + số lượng hợp lệ (phần nghìn, không lệch dấu phẩy động); vẫn âm ⇒ cảnh báo, không chặn', () => {
  assert.equal(u.stockAfterReceive(24, 24), 48);
  assert.equal(u.stockAfterReceive(0.1, 0.2), 0.3);
  assert.equal(u.stockAfterReceive(-10, 3), -7);
  assert.equal(u.stockAfterReceive(null, 3), null);
  assert.equal(u.stockAfterReceive(5, 0), null, 'số lượng chưa hợp lệ ⇒ chưa tính');
  assert.equal(u.stillNegative(-10, 3), true);
  assert.equal(u.stillNegative(-3, 3), false, 'về 0 không còn âm');
  assert.equal(u.stillNegative(null, 3), false);
});

test('thay đổi tồn có dấu rõ «+10» / «−4», 0 không dấu', () => {
  const f = (n) => String(n);
  assert.equal(u.signedChange(10, f), '+10');
  assert.equal(u.signedChange(-4, f), '−4');
  assert.equal(u.signedChange(0, f), '0');
  assert.equal(u.signedChange(null, f), '');
  // «Số lượng» ở hộp xem: cùng dấu trừ «−», số dương không thêm «+».
  assert.equal(u.minusNumber(-2, f), '−2');
  assert.equal(u.minusNumber(5, f), '5');
  assert.equal(u.minusNumber(0, f), '0');
  assert.equal(u.minusNumber(undefined, f), '');
});

test('kho: ô Nhập kho chỉ kho đang dùng; ô lọc gồm kho đã ngừng kèm nhãn; kho điền sẵn = kho của dòng nếu còn dùng, không thì Kho chính', () => {
  assert.deepEqual(u.warehouseOptions(warehouses, true, '(đã ngừng)').map((x) => x.id), [1, 2]);
  assert.deepEqual(u.warehouseOptions(warehouses, false, '(đã ngừng)').map((x) => x.name), ['Kho chính', 'Quầy bar', 'Kho cũ (đã ngừng)']);
  assert.equal(u.defaultReceiveWarehouseId(warehouses, 2), 2);
  assert.equal(u.defaultReceiveWarehouseId(warehouses, 3), 1, 'kho của dòng đã ngừng ⇒ Kho chính');
  assert.equal(u.defaultReceiveWarehouseId(warehouses, null), 1);
  assert.equal(u.defaultReceiveWarehouseId([{ ...warehouses[0], isActive: false }, warehouses[1]], null), null, 'Kho chính đã ngừng ⇒ không điền');
});

test('đọc ngữ cảnh / tồn: ngày hệ thống về yyyy-MM-dd, thiếu ⇒ null; dữ liệu lạ ⇒ null', () => {
  assert.deepEqual(u.formContextOf({ systemDate: '2026-12-01T00:00:00', warehouses }), { systemDate: '2026-12-01', warehouses });
  assert.equal(u.formContextOf({ systemDate: null, warehouses: [] }).systemDate, null);
  assert.equal(u.formContextOf({ systemDate: '2026-12-01' }), null);
  assert.equal(u.formContextOf(null), null);
  assert.deepEqual(u.receiveStockOf({ systemDate: '2026-12-01T00:00:00', unitName: 'chai', stock: -2.5, hasAnyMovement: true }), { systemDate: '2026-12-01', unitName: 'chai', stock: -2.5, hasAnyMovement: true });
  assert.equal(u.receiveStockOf({ stock: null }).stock, null);
  assert.equal(u.receiveStockOf({}).hasAnyMovement, false);
});

test('thân lệnh Nhập kho: ĐỦ bảy trường, trống = null tường minh, ghi chú cắt khoảng trắng, ngày = ngày hệ thống hộp đã đọc', () => {
  const p = u.buildReceivePayload({ productId: '7', warehouseId: 2, quantity: '24', note: '  thùng A  ' }, '2026-12-01', 'rq-1');
  assert.deepEqual(p, { productId: 7, warehouseId: 2, quantity: 24, date: '2026-12-01', note: 'thùng A', expectedDate: '2026-12-01', requestId: 'rq-1' });
  const empty = u.buildReceivePayload({ productId: null, warehouseId: '', quantity: '', note: '   ' }, null, 'rq-2');
  assert.deepEqual(Object.keys(empty).sort(), ['date', 'expectedDate', 'note', 'productId', 'quantity', 'requestId', 'warehouseId']);
  assert.deepEqual([empty.productId, empty.warehouseId, empty.quantity, empty.note, empty.date], [null, null, null, null, null]);
});

test('dấu nội dung: sản phẩm, kho, số lượng, ghi chú; KHÔNG có ngày hệ thống; ghi chú chuẩn hoá', () => {
  const a = u.receiveFingerprint({ productId: 7, warehouseId: 2, quantity: 24, note: ' x ' });
  assert.equal(a, u.receiveFingerprint({ productId: '7', warehouseId: '2', quantity: '24', note: 'x' }));
  assert.notEqual(a, u.receiveFingerprint({ productId: 7, warehouseId: 1, quantity: 24, note: 'x' }));
  assert.notEqual(a, u.receiveFingerprint({ productId: 7, warehouseId: 2, quantity: 25, note: 'x' }));
  assert.ok(!a.includes('2026'), 'không có ngày trong dấu');
});

test('chặn nút «Nhập kho» tới khi nạp xong ngữ cảnh, có ngày hệ thống và đã đọc tồn (lessons #27)', () => {
  assert.equal(u.receiveBlocked(true, '2026-12-01', true), false);
  assert.equal(u.receiveBlocked(false, '2026-12-01', true), true);
  assert.equal(u.receiveBlocked(true, null, true), true);
  assert.equal(u.receiveBlocked(true, '2026-12-01', false), true);
});

test('ERR-DUP: dòng máy chủ trả khớp nội dung + ngày mới coi là đúng lần đang làm', () => {
  const sent = u.buildReceivePayload({ productId: 7, warehouseId: 2, quantity: 24, note: 'x' }, '2026-12-01', 'rq');
  const movement = { id: 9, date: '2026-12-01T00:00:00', productId: 7, warehouseId: 2, quantity: 24, note: 'x' };
  assert.equal(u.movementMatches(movement, sent), true);
  assert.equal(u.movementMatches({ ...movement, quantity: 24.001 }, sent), false);
  assert.equal(u.movementMatches({ ...movement, warehouseId: 1 }, sent), false);
  assert.equal(u.movementMatches({ ...movement, note: 'y' }, sent), false);
  assert.equal(u.movementMatches({ ...movement, date: '2026-11-30T00:00:00' }, sent), false, 'dòng của ngày khác ⇒ không đóng hộp');
  assert.equal(u.movementMatches(null, sent), false);
  const attempt = { requestId: 'rq', ownRepeat: true, sameContent: true };
  assert.equal(ri.isSameDuplicate(attempt, false, u.movementMatches(movement, sent)), true);
  assert.equal(ri.isSameDuplicate({ ...attempt, ownRepeat: false }, false, true), false, 'mã lấy từ kho ⇒ giữ hộp');
});

test('kết cục lệnh: ghi chú đầu thân; ERR-DAY có nút «Dùng ngày mới»; lỗi gắn ô / mã rõ ⇒ bị từ chối; lỗi chung giữ lần chờ', () => {
  assert.deepEqual(u.noteOfOutcome({ code: 'ERR-DAY', message: 'đổi ngày' }), { tone: 'warn', text: 'đổi ngày', useNewDate: true });
  assert.equal(u.noteOfOutcome({ code: 'ERR-BUSY', message: 'bận' }).tone, 'warn');
  assert.deepEqual(u.noteOfOutcome({ code: 'ERR-INPUT', message: 'x' }), { tone: 'error', text: 'x', useNewDate: false });
  const ok = u.readCommandOutcome({ status: true, data: { resultCode: 'OK' } });
  assert.deepEqual([ok.ok, ok.settled, ok.rejected, ok.duplicate], [true, true, false, false]);
  const dup = u.readCommandOutcome({ status: true, data: { resultCode: 'ERR-DUP', isDuplicate: true } });
  assert.deepEqual([dup.duplicate, dup.settled], [true, true]);
  const field = u.readCommandOutcome({ status: false, field: 'Quantity', message: 'Số lượng nhập phải lớn hơn 0' });
  assert.deepEqual([field.rejected, field.settled, field.field], [true, false, 'Quantity']);
  assert.equal(u.readCommandOutcome({ status: false, data: { resultCode: 'HOTEL_MISMATCH' } }).rejected, true);
  assert.equal(u.readCommandOutcome({ status: false, message: 'lỗi chung' }).rejected, false, 'không mã không ô ⇒ giữ lần chờ');
  assert.equal(u.fieldKey('WarehouseId'), 'warehouseId');
  assert.equal(u.fieldKey(''), '');
});

/** Máy chủ giả: nhớ RequestId đã ghi (OK) — gửi lại cùng mã ⇒ ERR-DUP, không ghi thêm. */
function fakeServer() {
  const done = new Map();
  let day = '2026-12-01';
  return {
    rows: [],
    setDay(d) { day = d; },
    receive(p) {
      if (done.has(p.requestId)) return { status: true, data: { resultCode: 'ERR-DUP', isDuplicate: true, movement: done.get(p.requestId) } };
      if (p.expectedDate !== day) return { status: false, message: 'Ngày hệ thống đã đổi', data: { resultCode: 'ERR-DAY', systemDate: day } };
      const movement = { id: this.rows.length + 1, date: `${day}T00:00:00`, productId: p.productId, warehouseId: p.warehouseId, quantity: p.quantity, note: p.note };
      this.rows.push(movement);
      done.set(p.requestId, movement);
      return { status: true, data: { resultCode: 'OK', movement } };
    },
  };
}

/** Một lần bấm «Nhập kho» y như hộp: next → gửi → khép / bỏ theo kết cục. `lost` = mất phản hồi (lỗi mạng). */
function press(intent, server, raw, systemDate, lost = false) {
  const attempt = intent.next(u.receiveFingerprint(raw));
  const payload = u.buildReceivePayload(raw, systemDate, attempt.requestId);
  const res = server.receive(payload);
  if (lost) return { attempt, payload, res: null };
  const outcome = u.readCommandOutcome(res);
  if (outcome.settled) intent.settle(attempt.requestId);
  else if (outcome.rejected) intent.reject(attempt.requestId);
  return { attempt, payload, res, outcome };
}

const memStore = () => { const s = new Map(); return { getItem: (k) => s.get(k) ?? null, setItem: (k, v) => s.set(k, v), removeItem: (k) => s.delete(k) }; };
const seq = () => { let i = 0; return () => `id-${++i}`; };
const key = () => ri.pendingKey(u.STOCK_INTENT_PREFIX, 5, 3, u.STOCK_INTENT_SCOPE);

test('RequestId: mất phản hồi (đã ghi) → bấm lại ⇒ CÙNG mã, máy chủ trả ERR-DUP khớp ⇒ một dòng sổ', () => {
  const server = fakeServer();
  const intent = new ri.RequestIntent(memStore(), key(), new Map(), seq());
  const raw = { productId: 7, warehouseId: 2, quantity: 24, note: null };
  const first = press(intent, server, raw, '2026-12-01', true);
  const second = press(intent, server, raw, '2026-12-01');
  assert.equal(second.attempt.requestId, first.attempt.requestId);
  assert.equal(server.rows.length, 1);
  assert.equal(second.outcome.duplicate, true);
  assert.equal(ri.isSameDuplicate(second.attempt, false, u.movementMatches(second.res.data.movement, second.payload)), true);
});

test('RequestId: ERR-DAY → «Dùng ngày mới» → bấm lại ⇒ GIỮ mã, ghi đúng một dòng sang ngày mới (R-12-03-15)', () => {
  const server = fakeServer();
  server.setDay('2026-12-02');
  const intent = new ri.RequestIntent(memStore(), key(), new Map(), seq());
  const raw = { productId: 7, warehouseId: 2, quantity: 5, note: null };
  const first = press(intent, server, raw, '2026-12-01');
  assert.equal(first.outcome.code, 'ERR-DAY');
  const second = press(intent, server, raw, '2026-12-02');
  assert.equal(second.attempt.requestId, first.attempt.requestId, 'giữ RequestId qua ERR-DAY');
  assert.equal(second.outcome.ok, true);
  assert.equal(server.rows.length, 1);
});

test('RequestId: Thành công ⇒ lần nhập kế tiếp mang mã MỚI; đóng mở lại hộp sau mất phản hồi ⇒ dùng lại mã đang chờ', () => {
  const server = fakeServer();
  const memory = new Map();
  const store = memStore();
  const intent = new ri.RequestIntent(store, key(), memory, seq());
  const raw = { productId: 7, warehouseId: 2, quantity: 1, note: null };
  const a = press(intent, server, raw, '2026-12-01');
  const b = press(intent, server, raw, '2026-12-01');
  assert.notEqual(b.attempt.requestId, a.attempt.requestId);
  assert.equal(server.rows.length, 2, 'hai lần nhập thật ⇒ hai dòng');
  const lost = press(intent, server, { ...raw, quantity: 3 }, '2026-12-01', true);
  const reopened = new ri.RequestIntent(store, key(), memory, () => 'other');
  const again = press(reopened, server, { ...raw, quantity: 3 }, '2026-12-01');
  assert.equal(again.attempt.requestId, lost.attempt.requestId);
  assert.equal(server.rows.length, 3);
});

test('bộ lọc: Id dương / mã enum có 0; cờ «true» từ URL; khoảng ngày sai; ngày tra sau ngày hệ thống; chú thích ngưỡng', () => {
  assert.deepEqual(u.idList('3,1,3,x,0'), [3, 1]);
  assert.deepEqual(u.idList([2, '5', null]), [2, 5]);
  assert.deepEqual(u.codeList('2,0,2'), [0, 2]);
  assert.deepEqual(u.codeList([0]), [0]);
  assert.deepEqual(u.codeList('-1,a'), []);
  assert.equal(u.flagOn('true'), true);
  assert.equal(u.flagOn(true), true);
  assert.equal(u.flagOn('false'), false);
  assert.equal(u.dateRangeInvalid({ dateFrom: '2026-12-02', dateTo: '2026-12-01' }), true);
  assert.equal(u.dateRangeInvalid({ dateFrom: '2026-12-01', dateTo: '2026-12-01' }), false);
  assert.equal(u.dateRangeInvalid({ dateFrom: '2026-12-02' }), false, 'một đầu được');
  assert.equal(u.asOfAfterSystemDate('2026-12-05', '2026-12-01'), true);
  assert.equal(u.asOfAfterSystemDate('2026-12-01', '2026-12-01'), false);
  assert.equal(u.asOfAfterSystemDate('2026-12-05', null), false);
  assert.equal(u.thresholdNoteShown({}), false);
  assert.equal(u.thresholdNoteShown({ warehouseId: [2] }), true);
  assert.equal(u.thresholdNoteShown({ byWarehouse: 'true' }), true);
});

test('M1: lối tắt Nhập kho / Chuyển kho chỉ khi theo dõi kho VÀ đang dùng; tên cột sắp đổi về chữ BE', () => {
  assert.equal(u.receiveAllowed({ useWarehouse: true, productActive: true }), true);
  assert.equal(u.receiveAllowed({ useWarehouse: false, productActive: true }), false);
  assert.equal(u.receiveAllowed({ useWarehouse: true, productActive: false }), false);
  assert.equal(u.receiveAllowed(null), false);
  assert.equal(u.inventorySortBy('productName'), 'ProductName');
  assert.equal(u.inventorySortBy('stock'), 'Stock');
  assert.equal(u.inventorySortBy('PRODUCTCODE'), 'ProductCode');
  assert.equal(u.inventorySortBy('unitName'), '');
  assert.equal(u.inventorySortBy(undefined), '');
  assert.equal(u.productLabel('BIA333', 'Bia 333 lon'), 'BIA333 · Bia 333 lon');
});

test('M7: khoá ô ngày khi lọc NA-27 / NA-28; ngày kiểm sau ngày hệ thống ⇒ không gọi', () => {
  assert.equal(u.integrityDateLocked('NA-27'), true);
  assert.equal(u.integrityDateLocked('na-28'), true);
  assert.equal(u.integrityDateLocked('NA-21'), false);
  assert.equal(u.integrityDateLocked(undefined), false);
  assert.equal(u.integrityDateInvalid('2026-12-02', '2026-12-01'), true);
  assert.equal(u.integrityDateInvalid('2026-12-01', '2026-12-01'), false);
  assert.deepEqual([...m.STOCK_CURRENT_STATE_CHECKS], ['NA-27', 'NA-28']);
});

test('M7 lối sửa: chỉ route CÓ THẬT; M1 không lọc theo Id ⇒ đổi sang tìm theo tên; tham số lạ / ra ngoài ⇒ không gắn', () => {
  assert.deepEqual(u.resolveStockFixLink('/main/stock/movement?productId=7&dateFrom=2026-12-01'), { path: ['stock', 'movement'], queryParams: { productId: '7', dateFrom: '2026-12-01' } });
  assert.deepEqual(u.resolveStockFixLink('/main/stock?productId=7', 'Bia'), { path: ['stock'], queryParams: { key: 'Bia' } });
  assert.deepEqual(u.resolveStockFixLink('/main/stock?productId=7'), { path: ['stock'], queryParams: {} });
  // NA-28 (review m5): BE gửi productId + warehouseId (Mã có dấu cách / Unicode không đi được qua bộ lọc tham số) ⇒ nút «Mở chỗ sửa» vẫn có, key = tên có dấu cách / Unicode
  assert.deepEqual(u.resolveStockFixLink('/main/stock?productId=7&warehouseId=3', 'Bia Hà Nội 330'), { path: ['stock'], queryParams: { warehouseId: '3', key: 'Bia Hà Nội 330' } });
  assert.equal(u.resolveStockFixLink('/main/stock?key=BIA%20333&warehouseId=3'), null, 'dạng cũ mã hoá % bị từ chối — BE không còn gửi');
  assert.deepEqual(u.resolveStockFixLink('/main/stock-count?id=5'), { path: ['stock-count'], queryParams: { id: '5' } }, '#39 đã có màn');
  assert.deepEqual(u.resolveStockFixLink('/main/stock-count/approve?id=5'), { path: ['stock-count', 'approve'], queryParams: { id: '5' } });
  assert.equal(u.resolveStockFixLink('https://x.example/main/stock'), null);
  assert.equal(u.resolveStockFixLink('/main/stock?productId=<script>'), null);
  assert.equal(u.resolveStockFixLink(null), null);
});

test('quyền FAIL-CLOSED: hành động khai mà DB chưa có ⇒ khoá giả; chưa đăng ký controller ⇒ giữ nguyên', () => {
  const keys = u.failClosedRoleKeys({ Index: 'a' }, true, m.STOCK_ROLE_ACTIONS);
  assert.equal(keys.Index, 'a');
  assert.equal(keys.Receive, '__no-role-Receive__');
  assert.equal(keys.Detail, '__no-role-Detail__');
  assert.deepEqual(u.failClosedRoleKeys({}, false, m.STOCK_ROLE_ACTIONS), {});
});

test('dừng sau await khi hộp đóng, khách sạn đổi hoặc hộp «bỏ thay đổi» mở (lessons #25)', () => {
  assert.equal(u.mustStop(false, 3, 3, false), false);
  assert.equal(u.mustStop(true, 3, 3, false), true);
  assert.equal(u.mustStop(false, 3, 4, false), true);
  assert.equal(u.mustStop(false, 3, 3, true), true);
});

test('phản hồi của lệnh GHI: máy chủ vừa ghi thì không bao giờ bỏ (hộp đã đóng, đổi khách sạn, hộp «bỏ thay đổi» mở); kết quả cũ / từ chối vẫn dừng', () => {
  const written = { ok: true, duplicate: false };
  const old = { ok: true, duplicate: true };
  const refused = { ok: false, duplicate: false };
  assert.equal(u.dropWriteReply(written, false, 3, 3, true), false, 'hộp «bỏ thay đổi» mở: im lặng thì bấm «Nhập» lại là ghi lần hai');
  assert.equal(u.dropWriteReply(written, true, 3, 3, false), false, 'đóng bằng × lúc đang gửi: vẫn báo đã ghi');
  assert.equal(u.dropWriteReply(written, false, 3, 4, false), false);
  assert.equal(u.dropWriteReply(old, false, 3, 3, true), false, 'kết quả cũ, hộp còn đó: vẫn xử lý');
  assert.equal(u.dropWriteReply(old, true, 3, 3, false), true);
  assert.equal(u.dropWriteReply(old, false, 3, 4, false), true);
  assert.equal(u.dropWriteReply(refused, false, 3, 3, true), true);
  assert.equal(u.dropWriteReply(refused, true, 3, 3, false), true);
  assert.equal(u.dropWriteReply(refused, false, 3, 3, false), false);
});

test('số trong câu thông báo: kiểu Việt Nam «1.234,5» như máy chủ, tối đa 3 số lẻ, không bù số 0', () => {
  assert.equal(u.sentenceNumber(1234.5), '1.234,5');
  assert.equal(u.sentenceNumber(9999999.999), '9.999.999,999');
  assert.equal(u.sentenceNumber(96), '96');
  assert.equal(u.sentenceNumber(1.5), '1,5');
  assert.equal(u.sentenceNumber(-3), '-3');
  assert.equal(u.sentenceNumber(null), '');
});

test('chứng từ của dòng sổ: phiếu chuyển → phiếu kiểm kê → giao dịch; nhập tay ⇒ không có (R-12-02-26)', () => {
  assert.deepEqual(u.documentOf({ transferId: 4 }), { kind: 'transfer', id: 4 });
  assert.deepEqual(u.documentOf({ stockCountId: 9 }), { kind: 'count', id: 9 });
  assert.deepEqual(u.documentOf({ transactionId: 120 }), { kind: 'transaction', id: 120 });
  assert.deepEqual(u.documentOf({ transferId: 4, stockCountId: 9, transactionId: 120 }), { kind: 'transfer', id: 4 });
  assert.equal(u.documentOf({ transferId: null, stockCountId: null, transactionId: null }), null);
  assert.equal(u.documentOf(null), null);
});

test('quyền mở Chứng từ: đúng controller + action Detail của màn đích; thiếu quyền ⇒ khoá giả, ô chỉ là chữ (R-12-02-26, RD-75)', async () => {
  // Dùng ĐÚNG hàm `roleKeyOf` thật của lõi làm stub ⇒ đổi 'Detail' thành 'Index' trong stock-document.ts là test đỏ.
  const coreBase = join(ROOT, '..', '..', '..', '0.Core', 'src', 'Core', 'FE', 'platform', 'ui', 'base');
  const loaded = await loadTs(join(DIR, 'parts', 'stock-document.ts'), { stubs: { '@ui/base/object-history': extractExportedFunctions(join(coreBase, 'object-history.ts'), ['roleKeyOf']) } });
  cleanups.push(loaded.cleanup);
  const key = loaded.mod.documentRoleKey;
  const controller = (id, actions) => ({ id, roleActions: actions.map((actionName) => ({ actionName, hashRole: `${id}/${actionName}` })) });
  const context = (...roleControllers) => ({ categoryData: { roleControllers } });
  const full = context(controller('StockCount', ['Index', 'Detail']), controller('Folio', ['Index', 'Detail']));
  assert.equal(key(full, 'count', ''), 'StockCount/Detail');
  assert.equal(key(full, 'transaction', ''), 'Folio/Detail');
  assert.equal(key(full, 'transfer', 'quyen-chuyen-kho'), 'quyen-chuyen-kho');
  const indexOnly = context(controller('StockCount', ['Index']), controller('Folio', ['Index']));
  assert.equal(key(indexOnly, 'count', ''), '__no-role-StockCount-Detail__');
  assert.equal(key(indexOnly, 'transaction', ''), '__no-role-Folio-Detail__');
  assert.equal(key(context(), 'count', ''), '__no-role-StockCount-Detail__');
});

test('tên kiểm đọc được thay mã: bốn kiểm có khoá riêng, mã lạ / trống ⇒ «Kiểm khác» (R-12-05-39)', () => {
  for (const code of m.STOCK_INTEGRITY_CHECKS) assert.equal(u.checkNameKey(code), `stock.checks.${code}`);
  assert.equal(u.checkNameKey('NA-99'), 'stock.checks.other');
  assert.equal(u.checkNameKey(undefined), 'stock.checks.other');
});

test('«Nhập và nhập tiếp»: giữ Kho + ngày ghi sổ, xoá Sản phẩm / Số lượng / Ghi chú (UI-12-03-2)', () => {
  const next = u.nextEntryValues(2, '2026-12-01');
  assert.equal(next.productId, null);
  assert.equal(next.quantity, null);
  assert.equal(next.note, null);
  assert.equal(next.warehouseId, 2);
  assert.equal(u.toDateOnlyString(next.expectedDate), '2026-12-01');
  assert.equal(u.nextEntryValues(2, null).expectedDate, null);
});

test('«Nhập và nhập tiếp»: mỗi lần ghi một RequestId MỚI — nhập lại đúng nội dung cũ vẫn ra dòng mới, không bị coi là gửi trùng', () => {
  const server = fakeServer();
  const intent = new ri.RequestIntent(memStore(), key(), new Map(), seq());
  const raw = { productId: 7, warehouseId: 2, quantity: 24, note: null };
  const ids = [1, 2, 3].map(() => {
    const sent = press(intent, server, { ...u.nextEntryValues(2, '2026-12-01'), ...raw }, '2026-12-01');
    assert.equal(sent.outcome.ok, true);
    assert.equal(sent.outcome.duplicate, false);
    return sent.attempt.requestId;
  });
  assert.equal(new Set(ids).size, 3);
  assert.equal(server.rows.length, 3);
});
