// =============================================================================
// stock-receipt-util.test.mjs — canh HÀM THUẦN của module Phiếu nhập kho #28 (src/app/features/main/stock-receipt/stock-receipt.util.ts):
//   (1) số lượng R-12-03-5: đúng một lỗi theo thứ tự, KHÔNG làm tròn; câu từ chối của ô tiền lõi đổi sang câu của F-12-03 (lessons #18); hàng «thêm dòng»: có một ô thì ô kia bắt buộc;
//   (2) gộp dòng TRÙNG sản phẩm (R-12-03-8), tồn sau nhập (R-12-03-10, UI-12-03-7), ô tìm sản phẩm lọc cục bộ + xếp mã khớp trước, cắt tối đa;
//   (3) thân lệnh Create ĐỦ trường (lessons #13) + dấu nội dung KHÔNG có ngày; kho điền sẵn (R-12-03-4); đọc GetFormContext / Count / GetFilterOptions;
//   (4) «A, B +N» ở cột Sản phẩm; huỷ phiếu: sản phẩm sẽ âm kho = tồn hiện tại − số lượng < 0 (R-12-03-27), câu «Sẽ âm kho: …»;
//   (5) RequestId theo ý định qua `RequestIntent` dùng chung: mất phản hồi (đã ghi) → bấm lại ⇒ CÙNG mã, ERR-DUP; ERR-DAY giữ mã; Thành công ⇒ mã MỚI; đóng mở lại hộp ⇒ dùng lại mã chờ;
//       ERR-DUP chỉ coi là «đúng lần đang làm» khi khớp nội dung + ngày hệ thống hiện tại (lessons #22); (6) quyền FAIL-CLOSED (RD-75); (7) số trong câu báo kiểu Việt Nam (lessons #33).
//   Giới hạn nói thẳng: KHÔNG dựng component / gọi BE / xem trình duyệt. Đột biến thử trên BẢN SAO ngoài cây git: đặt `STOCK_RECEIPT_FE_DIR` (bản sao phải nằm CẠNH `../stock-transfer`, `../shift`, `../../shared`).
//   Chạy: `node --test scripts/tests/stock-receipt-util.test.mjs` hoặc `npm run check:unit`.
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { join } from 'node:path';
import { APP, loadTs } from './_ts-loader.mjs';

const DIR = process.env.STOCK_RECEIPT_FE_DIR || join(APP, 'features', 'main', 'stock-receipt');
let u;
let m;
let ri;
const cleanups = [];

before(async () => {
  const util = await loadTs(join(DIR, 'stock-receipt.util.ts'));
  const model = await loadTs(join(DIR, 'stock-receipt.model.ts'));
  const intent = await loadTs(join(DIR, '..', '..', 'shared', 'request-intent.util.ts'));
  u = util.mod;
  m = model.mod;
  ri = intent.mod;
  cleanups.push(util.cleanup, model.cleanup, intent.cleanup);
});

after(() => cleanups.forEach((c) => c && c()));

const warehouses = [
  { id: 1, code: 'KHO_CHINH', name: 'Kho chính', isMain: true },
  { id: 2, code: 'BAR', name: 'Quầy bar', isMain: false },
];

const products = [
  { id: 10, code: 'BIA333', name: 'Bia 333 lon', unitName: 'lon', stocks: [{ warehouseId: 1, quantity: 24 }, { warehouseId: 2, quantity: -3 }] },
  { id: 11, code: 'BIA', name: 'Bia Hà Nội', unitName: 'chai', stocks: [] },
  { id: 12, code: 'NUOC', name: 'Nước suối Bia-Lọc', unitName: 'chai', stocks: [{ warehouseId: 1, quantity: 0.5 }] },
  { id: 13, code: 'RUOU', name: 'Rượu vang', unitName: 'chai', stocks: [{ warehouseId: 1, quantity: 7 }] },
];

test('số lượng: một lỗi theo thứ tự trống/≤0 → vượt trần → quá 3 lẻ; không làm tròn', () => {
  for (const v of [null, '', undefined, 0, -1, -0.0001, 'abc']) assert.equal(u.quantityError(v), 'quantityPositive', String(v));
  assert.equal(u.quantityError(10000000), 'quantityTooLarge');
  assert.equal(u.quantityError(9999999.9991), 'quantityTooLarge');
  assert.equal(u.quantityError(9999999.999), null);
  assert.equal(u.quantityError(1.2345), 'quantityScale');
  assert.equal(u.quantityError(0.001), null);
  assert.equal(u.quantityError('24'), null);
  assert.deepEqual(u.lineQuantityRule({ value: 0 }), { quantity: { messageKey: 'stock-receipt.err.quantityPositive' } });
  assert.equal(u.lineQuantityRule({ value: 5 }), null);
});

test('câu từ chối của ô số lõi đổi sang câu của F-12-03; khoá khác giữ nguyên câu lõi', () => {
  assert.equal(u.quantityMessageOfRejection('validate.moneyPrecision'), 'stock-receipt.err.quantityScale');
  assert.equal(u.quantityMessageOfRejection('validate.moneyTooLarge'), 'stock-receipt.err.quantityTooLarge');
  assert.equal(u.quantityMessageOfRejection('validate.moneySign'), 'stock-receipt.err.quantityPositive');
  assert.equal(u.quantityMessageOfRejection('validate.moneyFormat'), null);
  assert.equal(u.quantityMessageOfRejection(undefined), null);
});

test('hàng «thêm dòng»: cả hai ô trống = không làm gì; có một ô thì ô còn lại bắt buộc; lỗi số lượng đặt ở ô số lượng', () => {
  for (const f of ['pickId', 'pickQuantity']) assert.equal(u.pickPairError(f, null, null), null, f);
  assert.equal(u.pickPairError('pickId', null, 5), 'stock-receipt.err.pickRequired');
  assert.equal(u.pickPairError('pickQuantity', null, 5), 'stock-receipt.err.pickRequired', 'ô tìm của lõi không vẽ lỗi ⇒ câu «chọn sản phẩm» đặt cả ở ô số lượng');
  assert.equal(u.pickPairError('pickId', 10, null), null);
  assert.equal(u.pickPairError('pickQuantity', 10, null), 'stock-receipt.err.quantityPositive');
  assert.equal(u.pickPairError('pickQuantity', 10, 1.5555), 'stock-receipt.err.quantityScale');
  assert.equal(u.pickPairError('pickQuantity', 10, 3), null);
});

test('gộp dòng trùng sản phẩm: cộng số lượng vào dòng đầu, giữ thứ tự, không lệch dấu phẩy động', () => {
  assert.deepEqual(u.mergeLines([{ productId: 10, quantity: 2 }, { productId: 11, quantity: 1 }, { productId: 10, quantity: 3 }]), [{ productId: 10, quantity: 5 }, { productId: 11, quantity: 1 }]);
  assert.deepEqual(u.mergeLines([{ productId: 10, quantity: 0.1 }, { productId: 10, quantity: 0.2 }]), [{ productId: 10, quantity: 0.3 }]);
  assert.deepEqual(u.mergeLines([]), []);
  const input = [{ productId: 10, quantity: 2 }];
  u.mergeLines([...input, { productId: 10, quantity: 1 }]);
  assert.equal(input[0].quantity, 2, 'không sửa dòng của người gọi');
  assert.equal(u.sumQuantity(0.1, 0.2), 0.3);
  assert.equal(u.sumQuantity(null, 4), 4);
});

test('tồn sau nhập = tồn + số lượng hợp lệ (phần nghìn); số lượng chưa hợp lệ ⇒ null; tồn âm vẫn tính (cảnh báo, không chặn)', () => {
  assert.equal(u.stockAfter(24, 24), 48);
  assert.equal(u.stockAfter(0.1, 0.2), 0.3);
  assert.equal(u.stockAfter(-10, 3), -7);
  assert.equal(u.stockAfter(null, 3), null);
  assert.equal(u.stockAfter(5, 0), null);
  assert.equal(u.stockAfter(5, 1.2345), null);
  assert.equal(u.stockAfter(5, ''), null);
});

test('ô tìm sản phẩm: lọc cục bộ trên «Tên (Mã)», mã khớp đúng → mã bắt đầu → tên bắt đầu → còn lại; chưa gõ ⇒ rỗng; cắt tối đa', () => {
  const list = u.productSuggestions(products);
  assert.equal(list[0].displayName, 'Bia 333 lon (BIA333)');
  assert.deepEqual(u.suggestProducts(list, 'bia').map((p) => p.code), ['BIA', 'BIA333', 'NUOC'], 'mã «BIA» khớp đúng trước, rồi mã bắt đầu, rồi chỉ có «bia» trong tên');
  assert.deepEqual(u.suggestProducts(list, 'BIA333').map((p) => p.code), ['BIA333']);
  assert.deepEqual(u.suggestProducts(list, 'vang').map((p) => p.code), ['RUOU'], 'không phân biệt hoa thường');
  assert.deepEqual(u.suggestProducts(list, ''), []);
  assert.deepEqual(u.suggestProducts(list, '   '), []);
  assert.deepEqual(u.suggestProducts(list, 'zzz'), []);
  assert.equal(u.suggestProducts(list, 'bia', 2).length, 2);
  assert.equal(u.suggestProducts(list, 'bia', 0).length, 0);
});

test('tồn ở một kho: thiếu kho = 0; chưa chọn kho = 0; tồn âm giữ nguyên', () => {
  const [bia, , nuoc] = u.productSuggestions(products);
  assert.equal(u.stockAt(bia, 1), 24);
  assert.equal(u.stockAt(bia, '2'), -3);
  assert.equal(u.stockAt(bia, 99), 0);
  assert.equal(u.stockAt(bia, null), 0);
  assert.equal(u.stockAt(nuoc, 1), 0.5);
});

test('thân lệnh Create: ĐỦ trường (không HotelId / ngày phiếu), trống = null tường minh, cắt khoảng trắng, dòng trùng gộp, kho / số lượng về số', () => {
  const p = u.buildReceiptPayload({ warehouseId: '2', supplierName: '  Công ty A  ', note: ' thùng ' }, [{ productId: 10, quantity: '2' }, { productId: 11, quantity: 1 }, { productId: 10, quantity: 3 }], '2026-12-01', 'rq-1');
  assert.deepEqual(p, { requestId: 'rq-1', expectedDate: '2026-12-01', warehouseId: 2, supplierName: 'Công ty A', note: 'thùng', lines: [{ productId: 10, quantity: 5 }, { productId: 11, quantity: 1 }] });
  const empty = u.buildReceiptPayload({ warehouseId: '', supplierName: '   ', note: null }, [], null, 'rq-2');
  assert.deepEqual(Object.keys(empty).sort(), ['expectedDate', 'lines', 'note', 'requestId', 'supplierName', 'warehouseId']);
  assert.deepEqual([empty.warehouseId, empty.supplierName, empty.note, empty.expectedDate, empty.lines.length], [null, null, null, null, 0]);
});

test('dấu nội dung: kho, nhà cung cấp, ghi chú, các dòng (xếp theo sản phẩm); KHÔNG có ngày hệ thống; thứ tự dòng không đổi dấu', () => {
  const base = { warehouseId: 2, supplierName: 'A', note: 'x', lines: [{ productId: 11, quantity: 1 }, { productId: 10, quantity: 5 }] };
  const a = u.receiptFingerprint(base);
  assert.equal(a, u.receiptFingerprint({ ...base, lines: [{ productId: 10, quantity: 5 }, { productId: 11, quantity: 1 }] }));
  assert.equal(a, u.receiptFingerprint({ ...base, expectedDate: '2026-12-09', requestId: 'khác' }), 'ngày / mã không vào dấu');
  assert.notEqual(a, u.receiptFingerprint({ ...base, warehouseId: 1 }));
  assert.notEqual(a, u.receiptFingerprint({ ...base, supplierName: 'B' }));
  assert.notEqual(a, u.receiptFingerprint({ ...base, note: null }));
  assert.notEqual(a, u.receiptFingerprint({ ...base, lines: [{ productId: 11, quantity: 1 }, { productId: 10, quantity: 6 }] }));
  assert.ok(!a.includes('2026'));
});

test('kho điền sẵn: kho nơi gọi đưa vào (còn trong danh sách) đè Kho chính; không thì Kho chính; không Kho chính mà một kho ⇒ kho đó; còn lại trống', () => {
  assert.equal(u.initialWarehouseId(warehouses, 2), 2);
  assert.equal(u.initialWarehouseId(warehouses, '2'), 2);
  assert.equal(u.initialWarehouseId(warehouses, 9), 1, 'kho không còn trong danh sách ⇒ Kho chính');
  assert.equal(u.initialWarehouseId(warehouses, null), 1);
  assert.equal(u.initialWarehouseId([{ id: 5, name: 'Chi nhánh', isMain: false }], null), 5);
  assert.equal(u.initialWarehouseId([{ id: 5, name: 'A', isMain: false }, { id: 6, name: 'B', isMain: false }], null), null);
  assert.equal(u.initialWarehouseId([], null), null);
  assert.deepEqual(u.receiptWarehouseOptions(warehouses), [{ id: 1, name: 'Kho chính' }, { id: 2, name: 'Quầy bar' }]);
});

test('đọc ngữ cảnh / đếm / danh sách ô lọc: ngày hệ thống về yyyy-MM-dd, thiếu ⇒ null; dữ liệu lạ ⇒ null / rỗng', () => {
  assert.deepEqual(u.formContextOf({ systemDate: '2026-12-01T00:00:00', warehouses, products }), { systemDate: '2026-12-01', warehouses, products });
  assert.equal(u.formContextOf({ systemDate: null, warehouses: [], products: [] }).systemDate, null);
  assert.equal(u.formContextOf({ warehouses: [] }), null);
  assert.equal(u.formContextOf(null), null);
  assert.deepEqual(u.countRowsOf({ all: 5, posted: 3, cancelled: 2 }), [{ status: null, count: 5 }, { status: 1, count: 3 }, { status: 2, count: 2 }]);
  assert.deepEqual(u.countRowsOf({ all: 5 }), []);
  assert.deepEqual(u.countRowsOf(null), []);
  const options = u.filterOptionsOf({
    warehouses: [{ id: 2, name: 'Quầy bar', active: true }, { id: 3, name: 'Kho cũ', active: false }, { id: 1, name: 'Kho chính', active: true }],
    products: [{ id: 11, code: 'B', name: 'Bia' }, { id: 10, code: 'A', name: 'Anh đào' }],
    users: [{ id: 7, name: 'Lan' }, { id: 5, name: 'An' }],
  }, '(đã ngừng)');
  assert.deepEqual(options.warehouses.map((w) => w.name), ['Kho chính', 'Kho cũ (đã ngừng)', 'Quầy bar']);
  assert.deepEqual(options.products.map((p) => p.name), ['Anh đào (A)', 'Bia (B)']);
  assert.deepEqual(options.users.map((x) => x.name), ['An', 'Lan']);
  assert.equal(u.filterOptionsOf({ warehouses: [] }, ''), null);
});

test('cột Sản phẩm «A, B +N»: tối đa hai tên đầu + số còn lại; không tên ⇒ rỗng', () => {
  assert.equal(u.productSummary(['Bia', 'Nước'], 2), 'Bia, Nước');
  assert.equal(u.productSummary(['Bia', 'Nước'], 5), 'Bia, Nước +3');
  assert.equal(u.productSummary(['Bia', 'Nước', 'Rượu'], 3), 'Bia, Nước +1');
  assert.equal(u.productSummary(['Bia'], 1), 'Bia');
  assert.equal(u.productSummary(['Bia'], undefined), 'Bia');
  assert.equal(u.productSummary([], 4), '');
  assert.equal(u.productSummary(null, 4), '');
  assert.equal(u.productSummary(['', '  '], 3), '');
});

test('huỷ phiếu: chỉ sản phẩm có tồn hiện tại − số lượng < 0 (về đúng 0 không âm); câu «Sẽ âm kho» liệt kê kèm tồn sau huỷ', () => {
  const lines = [
    { productId: 10, productName: 'Bia 333', unitName: 'lon', quantity: 24, currentStock: 30 },
    { productId: 11, productName: 'Nước suối', unitName: 'chai', quantity: 10, currentStock: 4 },
    { productId: 12, productName: 'Rượu', unitName: '', quantity: 3, currentStock: 3 },
    { productId: 13, productName: 'Sữa', unitName: 'hộp', quantity: 0.3, currentStock: 0.1 },
  ];
  const negatives = u.negativeOnCancel(lines);
  assert.deepEqual(negatives.map((n) => [n.productId, n.stockAfter]), [[11, -6], [13, -0.2]]);
  assert.equal(u.negativeText(negatives, (n) => String(n)), 'Nước suối (-6 chai), Sữa (-0.2 hộp)');
  assert.deepEqual(u.negativeOnCancel(null), []);
  assert.deepEqual(u.negativeOnCancel([]), []);
  assert.equal(u.negativeText([], String), '');
});

test('ERR-DUP: phiếu máy chủ trả khớp kho / nhà cung cấp / ghi chú / số dòng + ngày hệ thống hiện tại + đúng mã của hộp này mới coi là đúng lần đang làm', () => {
  const sent = u.buildReceiptPayload({ warehouseId: 2, supplierName: 'A', note: 'x' }, [{ productId: 10, quantity: 1 }, { productId: 11, quantity: 2 }], '2026-12-01', 'rq');
  const receipt = { id: 9, date: '2026-12-01T00:00:00', warehouseId: 2, supplierName: 'A', note: 'x', lineCount: 2 };
  assert.equal(u.duplicateKind(receipt, sent), 'same');
  assert.equal(u.duplicateKind({ ...receipt, warehouseId: 1 }, sent), 'changed');
  assert.equal(u.duplicateKind({ ...receipt, lineCount: 3 }, sent), 'changed');
  assert.equal(u.duplicateKind({ ...receipt, note: 'y' }, sent), 'changed');
  assert.equal(u.duplicateKind({ ...receipt, supplierName: null }, sent), 'changed');
  assert.equal(u.duplicateKind(null, sent), 'unknown');
  assert.equal(u.duplicateView(receipt, sent, true), 'same');
  assert.equal(u.duplicateView(receipt, sent, false), 'check', 'mã lấy từ kho lưu (hộp khác) ⇒ không đóng im lặng');
  assert.equal(u.duplicateView({ ...receipt, date: '2026-11-30T00:00:00' }, sent, true), 'check', 'phiếu của ngày khác ⇒ giữ hộp');
  assert.equal(u.duplicateView({ ...receipt, warehouseId: 1 }, sent, true), 'changed');
  assert.equal(u.duplicateView(undefined, sent, true), 'unknown');
  const attempt = { requestId: 'rq', ownRepeat: true, sameContent: true };
  assert.equal(ri.isSameDuplicate(attempt, false, u.duplicateKind(receipt, sent) === 'same'), true);
  assert.equal(ri.isSameDuplicate({ ...attempt, ownRepeat: false }, false, true), false);
});

test('kết cục lệnh: ERR-STATE tông cảnh báo, còn lại tông lỗi; lỗi gắn ô / mã rõ ⇒ bị từ chối; lỗi chung giữ lần chờ', () => {
  assert.deepEqual(u.noteOfOutcome({ code: 'ERR-STATE', message: 'phiếu đã huỷ' }), { tone: 'warn', text: 'phiếu đã huỷ' });
  for (const code of ['ERR-DAY', 'ERR-BUSY', 'ERR-INPUT', '']) assert.equal(u.noteOfOutcome({ code, message: 'x' }).tone, 'error', code);
  const ok = ri.readCommandOutcome({ status: true, data: { resultCode: 'OK' } });
  assert.deepEqual([ok.ok, ok.settled, ok.rejected, ok.duplicate], [true, true, false, false]);
  const dup = ri.readCommandOutcome({ status: true, data: { resultCode: 'ERR-DUP', isDuplicate: true } });
  assert.deepEqual([dup.duplicate, dup.settled], [true, true]);
  const field = ri.readCommandOutcome({ status: false, field: 'Lines', message: 'Dòng 2: ...' });
  assert.deepEqual([field.rejected, field.settled, field.field], [true, false, 'Lines']);
  assert.equal(ri.readCommandOutcome({ status: false, message: 'lỗi chung' }).rejected, false, 'không mã không ô ⇒ giữ lần chờ');
  assert.equal(m.STOCK_RECEIPT_RESULT.ErrState, 'ERR-STATE');
});

/** Máy chủ giả: nhớ RequestId đã ghi (OK) — gửi lại cùng mã ⇒ ERR-DUP, không ghi thêm; ngày hệ thống đổi ⇒ ERR-DAY. */
function fakeServer() {
  const done = new Map();
  let day = '2026-12-01';
  return {
    rows: [],
    setDay(d) { day = d; },
    create(p) {
      if (done.has(p.requestId)) return { status: true, data: { resultCode: 'ERR-DUP', isDuplicate: true, receipt: done.get(p.requestId) } };
      if (p.expectedDate !== day) return { status: false, message: 'Ngày hệ thống đã đổi', data: { resultCode: 'ERR-DAY', systemDate: day } };
      const receipt = { id: this.rows.length + 1, date: `${day}T00:00:00`, warehouseId: p.warehouseId, supplierName: p.supplierName, note: p.note, lineCount: p.lines.length };
      this.rows.push(receipt);
      done.set(p.requestId, receipt);
      return { status: true, data: { resultCode: 'OK', receipt } };
    },
  };
}

/** Một lần bấm «Nhập kho» y như hộp: dấu nội dung → next → gửi → khép / bỏ theo kết cục. `lost` = mất phản hồi (lỗi mạng). */
function press(intent, server, raw, lines, systemDate, lost = false) {
  const draft = u.buildReceiptPayload(raw, lines, systemDate, '');
  const content = u.receiptFingerprint(draft);
  const { requestId, ownRepeat, sameContent } = intent.next(content);
  const payload = { ...draft, requestId };
  const res = server.create(payload);
  if (lost) return { attempt: { requestId, ownRepeat, sameContent }, payload, res: null };
  const outcome = ri.readCommandOutcome(res);
  if (outcome.settled) intent.settle(requestId);
  else if (outcome.rejected) intent.reject(requestId);
  return { attempt: { requestId, ownRepeat, sameContent }, payload, res, outcome };
}

const memStore = () => { const s = new Map(); return { getItem: (k) => s.get(k) ?? null, setItem: (k, v) => s.set(k, v), removeItem: (k) => s.delete(k) }; };
const seq = () => { let i = 0; return () => `id-${++i}`; };
const key = (scope = 'create') => ri.pendingKey(u.STOCK_RECEIPT_PENDING_PREFIX, 5, 3, scope);
const raw = { warehouseId: 2, supplierName: null, note: null };
const lines = [{ productId: 10, quantity: 24 }, { productId: 11, quantity: 2 }];

test('RequestId: mất phản hồi (đã ghi) → bấm lại ⇒ CÙNG mã, máy chủ trả ERR-DUP khớp ⇒ MỘT phiếu và hộp đóng như xong', () => {
  const server = fakeServer();
  const intent = new ri.RequestIntent(memStore(), key(), new Map(), seq());
  const first = press(intent, server, raw, lines, '2026-12-01', true);
  const second = press(intent, server, raw, lines, '2026-12-01');
  assert.equal(second.attempt.requestId, first.attempt.requestId);
  assert.equal(second.attempt.ownRepeat, true);
  assert.equal(server.rows.length, 1);
  assert.equal(second.outcome.duplicate, true);
  assert.equal(u.duplicateView(second.res.data.receipt, second.payload, second.attempt.ownRepeat), 'same');
});

test('RequestId: ERR-DAY → bấm lại sau khi hộp đọc ngày mới ⇒ GIỮ mã, ghi đúng một phiếu sang ngày mới (R-12-03-15)', () => {
  const server = fakeServer();
  server.setDay('2026-12-02');
  const intent = new ri.RequestIntent(memStore(), key(), new Map(), seq());
  const first = press(intent, server, raw, lines, '2026-12-01');
  assert.equal(first.outcome.code, 'ERR-DAY');
  assert.equal(first.outcome.settled, false, 'ERR-DAY chưa ghi gì nhưng lần chờ được trừ, không khép: mã của hộp giữ cho lần sau');
  assert.equal(first.outcome.rejected, true);
  const second = press(intent, server, raw, lines, '2026-12-02');
  assert.equal(second.attempt.requestId, first.attempt.requestId, 'giữ RequestId qua ERR-DAY');
  assert.equal(second.outcome.ok, true);
  assert.equal(server.rows.length, 1);
});

test('RequestId: Thành công ⇒ phiếu kế tiếp mang mã MỚI (nhập lại đúng nội dung cũ vẫn ra phiếu mới); đóng mở lại hộp sau mất phản hồi ⇒ dùng lại mã đang chờ', () => {
  const server = fakeServer();
  const memory = new Map();
  const store = memStore();
  const intent = new ri.RequestIntent(store, key(), memory, seq());
  const a = press(intent, server, raw, lines, '2026-12-01');
  const b = press(intent, server, raw, lines, '2026-12-01');
  assert.notEqual(b.attempt.requestId, a.attempt.requestId);
  assert.equal(server.rows.length, 2, 'hai lần nhập thật ⇒ hai phiếu');
  const changed = [{ productId: 10, quantity: 3 }];
  const lost = press(intent, server, raw, changed, '2026-12-01', true);
  const reopened = new ri.RequestIntent(store, key(), memory, () => 'other');
  const again = press(reopened, server, raw, changed, '2026-12-01');
  assert.equal(again.attempt.requestId, lost.attempt.requestId);
  assert.equal(server.rows.length, 3);
});

test('RequestId: mất phản hồi rồi SỬA nội dung (cùng số dòng, khác số lượng) → bấm lại dưới mã cũ ⇒ ERR-DUP KHÔNG đóng im lặng (phiếu đã ghi mang số lượng cũ); mã đã khép nên lần sau ghi phiếu mới', () => {
  const server = fakeServer();
  const intent = new ri.RequestIntent(memStore(), key(), new Map(), seq());
  const lost = press(intent, server, raw, lines, '2026-12-01', true);
  const edited = [{ productId: 10, quantity: 25 }, { productId: 11, quantity: 2 }];
  const second = press(intent, server, raw, edited, '2026-12-01');
  assert.equal(second.attempt.requestId, lost.attempt.requestId, 'mã đang chờ được dùng lại');
  assert.equal(second.attempt.sameContent, false, 'hai nội dung khác nhau dưới một mã');
  assert.equal(second.outcome.duplicate, true);
  assert.equal(server.rows.length, 1);
  // Hộp chỉ coi là «đúng lần đang làm» khi ownRepeat VÀ sameContent (form: `ownRepeat && sameContent`).
  assert.equal(u.duplicateView(second.res.data.receipt, second.payload, second.attempt.ownRepeat && second.attempt.sameContent), 'check');
  const third = press(intent, server, raw, edited, '2026-12-01');
  assert.notEqual(third.attempt.requestId, lost.attempt.requestId, 'ERR-DUP đã khép lần chờ ⇒ ý định mới');
  assert.equal(third.outcome.ok, true);
  assert.equal(server.rows.length, 2);
});

test('huỷ phiếu: mỗi phiếu một khoá lần chờ riêng theo người dùng + khách sạn (mã chờ của phiếu này không dính phiếu khác)', () => {
  assert.notEqual(key('cancel:7'), key('cancel:8'));
  assert.notEqual(key('create'), key('cancel:7'));
  assert.notEqual(ri.pendingKey(u.STOCK_RECEIPT_PENDING_PREFIX, 5, 3, 'create'), ri.pendingKey(u.STOCK_RECEIPT_PENDING_PREFIX, 6, 3, 'create'));
  assert.notEqual(ri.pendingKey(u.STOCK_RECEIPT_PENDING_PREFIX, 5, 3, 'create'), ri.pendingKey(u.STOCK_RECEIPT_PENDING_PREFIX, 5, 4, 'create'));
});

test('quyền FAIL-CLOSED: hành động khai mà DB chưa có ⇒ khoá giả; có ⇒ giữ nguyên; trạng thái đã nhập mới huỷ được', () => {
  const keys = u.receiptRoleKey((action) => ({ Index: 'a', Create: 'c' })[action]);
  assert.equal(keys.Index, 'a');
  assert.equal(keys.Create, 'c');
  assert.equal(keys.Detail, '__no-role-StockReceipt-Detail__');
  assert.equal(keys.Cancel, '__no-role-StockReceipt-Cancel__');
  assert.deepEqual([...m.STOCK_RECEIPT_ROLE_ACTIONS], ['Index', 'Detail', 'Create', 'Cancel']);
  assert.equal(u.isPosted({ status: 1 }), true);
  assert.equal(u.isPosted({ status: 2 }), false);
  assert.equal(u.isPosted(null), false);
});

test('số trong câu thông báo: kiểu Việt Nam «1.234,5», tối đa 3 số lẻ, không bù số 0 (lessons #33)', () => {
  assert.equal(u.sentenceNumber(1234.5), '1.234,5');
  assert.equal(u.sentenceNumber(9999999.999), '9.999.999,999');
  assert.equal(u.sentenceNumber(96), '96');
  assert.equal(u.sentenceNumber(1.5), '1,5');
  assert.equal(u.sentenceNumber(null), '');
});
