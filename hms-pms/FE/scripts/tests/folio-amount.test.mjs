// =============================================================================
// folio-amount.test.mjs — canh KHỐI TÓM TẮT TIỀN của hộp chọn dịch vụ (dev 2026-12-03: «chọn dịch vụ đều SHOW trước thuế, sau thuế, thuế, tiền thuế — nhìn giống màn bill»):
//   (1) hàm thuần folio.amount.util.ts: tham số xem trước dựng từ ĐÚNG thân lệnh ghi của từng hộp (M5 / M7 / M8 / M9 / M14), phẳng hoá GET khớp model binding, khoá so trùng, dòng bảng (ready / chưa
//       đủ / thuế suất hiện khi đã biết dịch vụ), dòng chữ trạng thái; (2) khoá tham số FE ⇔ thuộc tính FolioAmountPreviewQuery.cs (lessons #23); (3) KHÔNG công thức thuế phí ở FE (DEV CHỐT 5 — số liệu
//       IsNET / không IsNET / phí phục vụ / làm tròn canh ở BE: FolioAmountPreviewTests, có đột biến); (4) nối dây: năm hộp dùng CHUNG component, M17 / M21 thêm cột như bill, khoá i18n vi + en.
//   Giới hạn nói thẳng: KHÔNG dựng component / gọi BE. Đột biến trên BẢN SAO: đặt `FOLIO_FE_DIR`.
//   Chạy: `node --test scripts/tests/folio-amount.test.mjs`.
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import { APP, ROOT, loadTs } from './_ts-loader.mjs';

const DIR = process.env.FOLIO_FE_DIR || join(APP, 'features', 'main', 'folio');
const BE = join(ROOT, '..', 'BE', 'Modules', 'App.Modules.PMS');
const code = (text) => text.replace(/<!--[\s\S]*?-->/g, '').replace(/\/\*[\s\S]*?\*\//g, '').replace(/^\s*\/\/.*$/gm, '').replace(/\s\/\/.*$/gm, '');
const src = (name) => code(readFileSync(join(DIR, name), 'utf8'));
let u;
const cleanups = [];

before(async () => {
  const loaded = await loadTs(join(DIR, 'folio.amount.util.ts'));
  u = loaded.mod;
  if (loaded.cleanup) cleanups.push(loaded.cleanup);
});
after(() => { for (const c of cleanups) c(); });

const post = (over = {}) => ({ serviceId: 5, quantity: 2, price: 100000, discountRate: 10, discountPrice: 0, products: null, ...over });

// ── (1) Tham số từ thân lệnh ──
test('M5: chưa chọn dịch vụ / Số lượng trống ⇒ null (khối «—», không câu lỗi khi chưa gõ); có dịch vụ ⇒ kiểu 0 mang ĐÚNG giá / SL / chiết khấu / sản phẩm của thân lệnh', () => {
  assert.equal(u.amountQueryFromPost(post({ serviceId: null })), null);
  assert.equal(u.amountQueryFromPost(post({ quantity: null })), null, 'ô Số lượng trống');
  assert.equal(u.amountQueryFromPost(post({ quantity: null, products: [] })), null, 'bán theo sản phẩm, chưa dòng nào có số lượng');
  const q = u.amountQueryFromPost(post());
  assert.equal(q.kind, 0);
  assert.deepEqual([q.serviceId, q.quantity, q.price, q.discountRate, q.discountPrice], [5, 2, 100000, 10, 0]);
  assert.equal(q.transactionId, null);
  const items = u.amountQueryFromPost(post({ quantity: null, products: [{ productId: 7, quantity: 1.5, price: null }] }));
  assert.deepEqual(items.products, [{ productId: 7, quantity: 1.5, price: null }]);
});

test('M14: chỉ giao dịch doanh thu; mang Id giao dịch cũ (máy chủ giữ snapshot thuế khi cùng dịch vụ)', () => {
  const payload = { transactionId: 42, serviceId: 5, quantity: 1, price: null, discountRate: 0, discountPrice: 0, products: null };
  assert.equal(u.amountQueryFromReplace(payload, false), null, 'thanh toán không có thuế phí');
  assert.equal(u.amountQueryFromReplace({ ...payload, serviceId: null }, true), null);
  assert.equal(u.amountQueryFromReplace({ ...payload, quantity: null }, true), null);
  const q = u.amountQueryFromReplace(payload, true);
  assert.deepEqual([q.kind, q.transactionId, q.serviceId, q.quantity], [0, 42, 5, 1]);
});

test('M9: Số tiền ⇒ kiểu 1 (SL −1 ở máy chủ); Phần trăm ⇒ kiểu 2 mang đơn / Folio / trang (cơ sở của bill); thiếu dịch vụ / kiểu ⇒ null', () => {
  const base = { reservationId: 9, serviceId: 3, folioReservationRoomId: null, page: 2, amount: 50000, percent: 10 };
  assert.equal(u.amountQueryFromDiscount({ ...base, isPercent: null }), null);
  assert.equal(u.amountQueryFromDiscount({ ...base, serviceId: null, isPercent: false }), null);
  assert.equal(u.amountQueryFromDiscount({ ...base, isPercent: false, amount: null }), null, 'Số tiền trống');
  assert.equal(u.amountQueryFromDiscount({ ...base, isPercent: true, percent: null }), null, 'Phần trăm trống');
  const amount = u.amountQueryFromDiscount({ ...base, isPercent: false });
  assert.deepEqual([amount.kind, amount.amount, amount.percent, amount.reservationId], [1, 50000, null, null]);
  const pct = u.amountQueryFromDiscount({ ...base, isPercent: true });
  assert.deepEqual([pct.kind, pct.percent, pct.amount, pct.reservationId, pct.folioReservationRoomId, pct.page], [2, 10, null, 9, null, 2]);
});

test('M8: dịch vụ gán COMPENSATION (không chọn), kiểu 1; Số tiền trống ⇒ null', () => {
  assert.equal(u.amountQueryFromCompensation({ amount: null }), null);
  const q = u.amountQueryFromCompensation({ amount: 120000 });
  assert.deepEqual([q.kind, q.bindingCode, q.serviceId, q.amount], [1, 'COMPENSATION', null, 120000]);
});

test('M7: dòng chưa chọn dịch vụ ⇒ null; dịch vụ thường ⇒ SL; có sản phẩm ⇒ MỘT dòng sản phẩm, không gửi SL', () => {
  assert.equal(u.amountQueryFromByRoomRow(null), null);
  assert.equal(u.amountQueryFromByRoomRow({ reservationRoomId: 1, serviceId: null, productId: null, quantity: 1, page: null }), null);
  assert.equal(u.amountQueryFromByRoomRow({ reservationRoomId: 1, serviceId: 4, productId: null, quantity: null, page: null }), null);
  const plain = u.amountQueryFromByRoomRow({ reservationRoomId: 1, serviceId: 4, productId: null, quantity: 3, page: null });
  assert.deepEqual([plain.serviceId, plain.quantity, plain.products], [4, 3, null]);
  const item = u.amountQueryFromByRoomRow({ reservationRoomId: 1, serviceId: 4, productId: 8, quantity: 2, page: null });
  assert.deepEqual([item.quantity, item.products], [null, [{ productId: 8, quantity: 2, price: null }]]);
});

// ── (2) Tham số GET + khoá ──
test('Phẳng hoá GET: bỏ ô null, sản phẩm thành products[i].productId / quantity / price (khớp [FromQuery]); khoá đổi khi SL đổi, giữ khi giống', () => {
  assert.equal(u.amountQueryParams(null), null);
  const p = u.amountQueryParams(u.amountQueryFromPost(post({ discountPrice: null, products: [{ productId: 7, quantity: 2, price: null }, { productId: 8, quantity: 1, price: 9000 }] })));
  assert.deepEqual(p, {
    kind: 0, serviceId: 5, price: 100000, quantity: 2, discountRate: 10,
    'products[0].productId': 7, 'products[0].quantity': 2, 'products[1].productId': 8, 'products[1].quantity': 1, 'products[1].price': 9000,
  });
  assert.equal(u.amountQueryKey(null), '');
  assert.equal(u.amountQueryKey(u.amountQueryFromPost(post())), u.amountQueryKey(u.amountQueryFromPost(post())));
  assert.notEqual(u.amountQueryKey(u.amountQueryFromPost(post())), u.amountQueryKey(u.amountQueryFromPost(post({ quantity: 3 }))));
  assert.notEqual(u.amountQueryKey(u.amountQueryFromPost(post())), u.amountQueryKey(u.amountQueryFromPost(post({ serviceId: 6 }))));
});

test('Khoá tham số FE ⇔ thuộc tính FolioAmountPreviewQuery.cs (không gửi khoá máy chủ bỏ qua — lessons #23)', () => {
  const cs = readFileSync(join(BE, 'Application', 'Command', 'FolioAmountPreviewQuery.cs'), 'utf8');
  const props = [...cs.matchAll(/public [\w<>?]+ (\w+) \{ get; set; \}/g)].map((m) => m[1].charAt(0).toLowerCase() + m[1].slice(1)).sort();
  const full = { kind: 0, serviceId: 1, bindingCode: 'X', transactionId: 2, price: 3, quantity: 4, discountRate: 5, discountPrice: 6, products: [{ productId: 1, quantity: 1, price: 1 }], amount: 7, percent: 8, reservationId: 9, folioReservationRoomId: 10, page: 11 };
  const sent = [...new Set(Object.keys(u.amountQueryParams(full)).map((k) => k.replace(/\[\d+\]\..*$/, '')))].sort();
  assert.deepEqual(sent, props);
});

// ── (3) Dòng bảng + trạng thái ──
test('Dòng bảng: chưa có kết quả ⇒ mọi ô null («—», chỗ cố định); chưa đủ số ⇒ tiền null nhưng thuế suất / tỷ lệ phí của dịch vụ vẫn hiện; ready ⇒ đúng số máy chủ trả', () => {
  const empty = u.amountRowOf(null);
  assert.ok(Object.values(empty).every((v) => v === null));
  assert.deepEqual(Object.keys(empty), ['price', 'quantity', 'totalDiscount', 'totalFirstTax', 'serviceRate', 'totalService', 'taxRate', 'totalTax', 'total'], 'thứ tự cột như bill');
  const waiting = u.amountRowOf({ ready: false, message: 'x', serviceId: 3, isNET: false, taxRate: 8, serviceRate: 5, total: 999 });
  const refused = u.amountRowOf({ ready: false, message: 'Khách sạn chưa cấu hình dịch vụ đền bù', isNET: false, taxRate: 0, serviceRate: 0 });
  assert.deepEqual([refused.taxRate, refused.serviceRate], [null, null], 'chưa xác định dịch vụ ⇒ không hiện «0%» sai');
  assert.deepEqual([waiting.taxRate, waiting.serviceRate, waiting.total, waiting.totalTax], [8, 5, null, null]);
  const ready = u.amountRowOf({ ready: true, serviceId: 3, isNET: true, taxRate: 10, serviceRate: 5, price: 99999, quantity: 0.5, totalDiscount: 0, totalFirstTax: 43290, totalService: 2165, totalTax: 4545, total: 50000 });
  assert.deepEqual(Object.values(ready), [99999, 0.5, 0, 43290, 5, 2165, 10, 4545, 50000]);
});

test('Dòng chữ: chưa có tham số ⇒ «chọn dịch vụ»; lỗi tải ⇒ cảnh báo; lý do máy chủ ⇒ hiện nguyên câu; NET / cộng thêm theo cờ IsNET', () => {
  assert.equal(u.amountStatus(false, null, false).key, 'folio.amountBox.status.pick');
  assert.deepEqual([u.amountStatus(true, null, true).key, u.amountStatus(true, null, true).tone], ['folio.amountBox.status.failed', 'warn']);
  assert.equal(u.amountStatus(true, null, false).key, 'folio.amountBox.status.wait');
  const msg = u.amountStatus(true, { ready: false, message: 'Số lượng phải lớn hơn 0', isNET: false, taxRate: 0, serviceRate: 0 }, false);
  assert.deepEqual([msg.key, msg.params.message, msg.tone], ['folio.amountBox.status.message', 'Số lượng phải lớn hơn 0', 'warn']);
  assert.equal(u.amountStatus(true, { ready: true, isNET: true, taxRate: 0, serviceRate: 0 }, false).key, 'folio.amountBox.status.net');
  assert.equal(u.amountStatus(true, { ready: true, isNET: false, taxRate: 0, serviceRate: 0 }, false).key, 'folio.amountBox.status.gross');
});

test('KHÔNG tính thuế phí ở FE (DEV CHỐT 5): tiện ích + component không nhân / chia theo thuế suất, phí, không làm tròn tiền', () => {
  for (const f of ['folio.amount.util.ts', 'amount-summary/folio-amount-summary.component.ts']) {
    const s = src(f);
    assert.doesNotMatch(s, /(taxRate|serviceRate|serviceCharge)\s*[*/]|[*/]\s*(taxRate|serviceRate|serviceCharge)|\/\s*100\b|Math\.round/, `${f} không có công thức`);
  }
});

// ── (4) Nối dây ──
test('Năm hộp chọn dịch vụ dùng CHUNG <app-folio-amount-summary [query]> + import component; tham số dựng từ ĐÚNG hàm build*Payload của lệnh ghi', () => {
  const boxes = [
    ['post-service/folio-post-service-form.component', 'amountQueryFromPost(buildPostServicePayload('],
    ['compensation/folio-compensation-form.component', 'amountQueryFromCompensation(buildCompensationPayload('],
    ['discount/folio-discount-form.component', 'amountQueryFromDiscount(buildDiscountPayload('],
    ['replace/folio-replace-form.component', 'amountQueryFromReplace(buildReplacePayload('],
    ['service-by-room/folio-service-by-room-form.component', 'amountQueryFromByRoomRow(this.amountRow)'],
  ];
  for (const [name, builder] of boxes) {
    const html = src(`${name}.html`);
    const ts = src(`${name}.ts`);
    assert.match(html, /<app-folio-amount-summary \[query\]="amountQuery"/, `${name}: có khối tóm tắt`);
    assert.ok(ts.includes('FolioAmountSummaryComponent]') || /imports: \[[^\]]*FolioAmountSummaryComponent/.test(ts), `${name}: import component`);
    assert.ok(ts.includes(builder), `${name}: tham số từ thân lệnh ghi`);
  }
  assert.match(src('replace/folio-replace-form.component.html'), /@if \(revenue\) \{\s*<app-folio-amount-summary/, 'M14 chỉ doanh thu');
  assert.match(src('service-by-room/folio-service-by-room-form.component.ts'), /this\.activeRow = row;/, 'M7 khối theo dòng vừa sửa');
});

test('Component: gọi GET AmountPreview qua FolioService, chờ + huỷ lượt cũ (debounce + switchMap), bảng lõi g-simple-table dense fixed, Tổng đậm', () => {
  const ts = src('amount-summary/folio-amount-summary.component.ts');
  const html = src('amount-summary/folio-amount-summary.component.html');
  assert.match(ts, /debounceTime\(FOLIO_AMOUNT_DEBOUNCE_MS\)[\s\S]*switchMap/);
  assert.match(ts, /this\.folio\.amountPreview\(params\)/);
  assert.match(src('folio.service.ts'), /amountPreview\([\s\S]*?applyDefaultPipe\(this\.http\.get<.+?>\(this\.url \+ '\/AmountPreview'/);
  assert.match(html, /<g-simple-table [^>]*dense fixed/);
  assert.match(html, /gSimpleCell="total"[^>]*><span class="g-text--strong">/);
  const be = readFileSync(join(BE, 'Controllers', 'FolioController.Ops.cs'), 'utf8');
  assert.match(be, /\[AuthorizePermission\("Index"\)\]\s*\[HttpGet\("AmountPreview"\)\]/, 'BE: GET chỉ đọc, quyền xem Folio');
});

test('M17 / M21: thêm cột Trước thuế phí · Phí · Thuế như bill từ số máy chủ đã tính; dải M17 hiện thuế suất / phí phục vụ', () => {
  const rc = src('room-charge/folio-room-charge-dialog.component.html');
  for (const k of ['folio.col.totalFirstTax', 'folio.col.totalService', 'folio.col.totalTax', 'folio.roomCharge.rates']) assert.ok(rc.includes(k), `M17 ${k}`);
  assert.match(rc, /money\(row\.totalFirstTax\)/, 'tiền một kiểu «2.000.000» (v2.2 H2 — money(), không | number)');
  const aa = src('adjust-after/folio-adjust-after-form.component.html');
  for (const k of ['folio.col.totalFirstTax', 'folio.col.totalService', 'folio.amountBox.col.taxRate', 'folio.col.totalTax']) assert.ok(aa.includes(k), `M21 ${k}`);
  assert.match(aa, /calc\.taxRate/);
});

test('Mọi khoá i18n của khối có ở vi + en (kể cả nhãn cột lấy từ folio.col.* của bill)', () => {
  const vi = JSON.parse(readFileSync(join(DIR, 'i18n', 'vi.json'), 'utf8'));
  const en = JSON.parse(readFileSync(join(DIR, 'i18n', 'en.json'), 'utf8'));
  const get = (o, k) => k.split('.').reduce((a, p) => (a == null ? a : a[p]), o);
  const used = new Set();
  for (const f of ['amount-summary/folio-amount-summary.component.ts', 'amount-summary/folio-amount-summary.component.html', 'folio.amount.util.ts', 'service-by-room/folio-service-by-room-form.component.ts', 'room-charge/folio-room-charge-dialog.component.html', 'adjust-after/folio-adjust-after-form.component.html']) {
    for (const m of src(f).matchAll(/'(folio\.(?:amountBox|col|roomCharge\.rates)[\w.]*)'/g)) used.add(m[1]);
  }
  for (const s of ['pick', 'failed', 'wait', 'message', 'net', 'gross']) used.add(`folio.amountBox.status.${s}`);
  assert.ok(used.size > 10);
  for (const k of used) {
    assert.equal(typeof get(vi, k), 'string', `vi thiếu ${k}`);
    assert.equal(typeof get(en, k), 'string', `en thiếu ${k}`);
  }
  assert.equal(typeof get(vi, 'folio.amount'), 'string', 'khoá cũ folio.amount («Số tiền») giữ nguyên');
});
