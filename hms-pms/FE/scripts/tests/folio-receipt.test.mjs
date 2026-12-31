// =============================================================================
// folio-receipt.test.mjs — khung xem trước «Phiếu thanh toán» (M20, F-08-07 R-08-07-6…9; dev 2026-12-28 «in cho khách hàng … các con số phải là dương»):
//   (1) hàm thuần `folio.receipt.util.ts` chạy với CHÍNH vi.json / en.json của module; (2) chữ của khung xem trước = chữ của bản in, đọc thẳng từ MÃ NGUỒN BE (`FolioReceiptTotalKeys`, `PmsReportDocuments.Receipt`)
//   ⇒ đổi nhãn một bên mà quên bên kia thì đỏ; (3) nối dây hộp: hai bảng, cột theo dữ liệu, đổi ngôn ngữ dựng lại chữ.
//   Giới hạn nói thẳng: không dựng component, không so ảnh với tệp PDF. Đột biến thử trên BẢN SAO: đặt `FOLIO_FE_DIR` (thư mục module).
//   Chạy: `node --test scripts/tests/folio-receipt.test.mjs`.
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import { APP, ROOT, loadTs } from './_ts-loader.mjs';

const DIR = process.env.FOLIO_FE_DIR || join(APP, 'features', 'main', 'folio');
const BE = join(ROOT, '..', 'BE', 'Modules', 'App.Modules.PMS', 'Application');
const STUBS = { '@core/utils/money.util': readFileSync(join(ROOT, '..', '..', '..', '0.Core', 'src', 'Core', 'FE', 'platform', 'core', 'utils', 'money.util.ts'), 'utf8') };
const raw = (...p) => readFileSync(join(DIR, ...p), 'utf8');
const code = (text) => text.replace(/<!--[\s\S]*?-->/g, '').replace(/\/\*[\s\S]*?\*\//g, '').replace(/^\s*\/\/.*$/gm, '').replace(/\s\/\/.*$/gm, '');
const json = (lang) => JSON.parse(raw('i18n', `${lang}.json`)).folio;
const translator = (lang) => {
  const all = json(lang);
  return (key, params) => {
    const node = key.replace(/^folio\./, '').split('.').reduce((o, k) => (o && typeof o === 'object' ? o[k] : undefined), all);
    if (typeof node !== 'string') throw new Error(`thiếu khoá ${lang}: ${key}`);
    return node.replace(/\{\{(\w+)\}\}/g, (_, k) => String(params?.[k] ?? ''));
  };
};
const vi = translator('vi');

let r;
let cleanup;
before(async () => { const loaded = await loadTs(join(DIR, 'folio.receipt.util.ts'), { stubs: STUBS }); r = loaded.mod; cleanup = loaded.cleanup; });
after(() => cleanup?.());

const total = (key, amount, strong = false) => ({ key, amount, strong });
const line = (id, over = {}) => ({ id, dateSystem: '2026-12-22T00:00:00', serviceName: 'Minibar', quantity: 2, price: 20000, totalDiscount: 0, total: 40000, items: [], ...over });
const pay = (id, over = {}) => ({ id, dateSystem: '2026-12-23T00:00:00', name: 'Tiền mặt', amount: 40000, refundAmount: null, isVoid: false, ...over });
const section = (page, over = {}) => ({ page, info: null, lines: [line(page * 10)], payments: [pay(page * 10 + 1)], totals: [total('service', 40000), total('payable', 40000, true), total('paid', 40000), total('remaining', 0, true)], ...over });
const body = (over = {}) => ({
  title: 'PHIẾU THANH TOÁN', disclaimer: 'x', hotelName: 'KS', bookingReference: 'BK-1', customerName: 'Nguyễn An', ordererFullName: 'Nguyễn An', folioKey: 10, roomCode: '103',
  checkInTime: '2026-12-22T14:05:09', checkOutTime: null, page: null, isPartial: false, printedAt: '2026-12-23T09:30:40', isEmpty: false, emptyMessage: null, sections: [section(1)],
  totals: [total('service', 40000), total('payable', 40000, true), total('paid', 40000), total('remaining', 0, true)], serviceFeeAmount: 0, taxAmount: 0, ...over,
});

// ── (1) hàm thuần ─────────────────────────────────────────────────────────
test('Đầu phiếu: bốn mục cố định theo thứ tự bản in, giờ không có giây, trống ⇒ «—»; không «Folio», không «Tất cả trang»', () => {
  const info = r.receiptInfo(body(), vi);
  assert.deepEqual(info.map((x) => [x.label, x.value]), [
    ['Khách hàng', 'Nguyễn An'], ['Mã đặt phòng', 'BK-1'], ['Phòng', '103'], ['Nhận phòng – Trả phòng', '22/12/2026 14:05 – —']]);
  const stay = (over) => r.receiptInfo(body(over), vi)[3].value;
  assert.equal(stay({ checkOutTime: '2026-12-24T12:00:30' }), '22/12/2026 14:05 – 24/12/2026 12:00');
  assert.equal(stay({ checkInTime: null }), '—', 'sổ quỹ chung không có giờ phòng ⇒ một gạch, không «— – —»');
  assert.equal(r.receiptPreview(body(), vi).subtitle, 'x · In lúc 23/12/2026 09:30', 'giờ in nằm ở dòng phụ dưới tên phiếu');
  assert.equal(/Folio|Tất cả trang/.test(JSON.stringify(r.receiptPreview(body(), vi))), false);
});

test('Đầu phiếu: phòng chung / chưa xếp phòng; người đặt chỉ khi khác khách hàng; trang chỉ khi in một phần', () => {
  const rows = (over) => r.receiptInfo(body(over), vi).slice(4).map((x) => [x.label, x.value]);
  const room = (over) => r.receiptInfo(body(over), vi)[2].value;
  assert.equal(room({ roomCode: null, folioKey: 0 }), 'Chung cho cả đơn');
  assert.equal(room({ roomCode: null, folioKey: 10 }), 'Chưa xếp phòng');
  assert.deepEqual(rows({ customerName: 'Công ty Alpha', page: 2, isPartial: true }), [['Người đặt', 'Nguyễn An'], ['Trang', '2']]);
  assert.deepEqual(rows({ page: 1, isPartial: false }), [], 'Folio một trang: không ghi «Trang»');
});

test('Thông tin khách: chỉ dòng CÓ chữ; in một trang bỏ tên người nhận (đã là «Khách hàng»), in nhiều trang ghi rõ của trang nào', () => {
  const info = { receiverName: ' Công ty Alpha ', receiverTaxCode: '0301', receiverPhone: '  ', note: 'n' };
  const tail = (sections) => r.receiptInfo(body({ sections }), vi).slice(4).map((x) => `${x.label}: ${x.value}`);
  assert.deepEqual(tail([section(1, { info })]), ['Mã số thuế: 0301', 'Ghi chú: n']);
  assert.deepEqual(tail([section(1, { info }), section(2)]), ['Tên người nhận (trang 1): Công ty Alpha', 'Mã số thuế (trang 1): 0301', 'Ghi chú (trang 1): n']);
  assert.deepEqual(r.receiptGuestLines(null, true), []);
});

test('Bảng dịch vụ: dòng + sản phẩm con, ô không có số để trống; cột «Chiết khấu» chỉ khi có dòng được chiết khấu', () => {
  const items = [{ productName: 'Bia', quantity: 1.5, price: 10000, total: 15000 }];
  const p = r.receiptPreview(body({ sections: [section(1, { lines: [line(5, { items }), line(6, { totalDiscount: 5000, total: 35000 })] })] }), vi);
  assert.deepEqual(p.services.map((x) => [x.kind, x.date, x.name, x.quantity, x.price, x.discount, x.total]), [
    ['line', '22/12/2026', 'Minibar', '2', '20.000', '', '40.000'], ['item', '', '— Bia', '1,5', '10.000', '', '15.000'], ['line', '22/12/2026', 'Minibar', '2', '20.000', '5.000', '35.000']]);
  assert.equal(p.showDiscount, true);
  assert.equal(r.receiptPreview(body(), vi).showDiscount, false);
  assert.equal(new Set(p.services.map((x) => x.id)).size, 3, 'mỗi hàng một khoá');
});

test('Bảng thanh toán: khoản thu ở «Số tiền», khoản hoàn ở «Hoàn lại khách»; cột hoàn chỉ khi có khoản hoàn', () => {
  const p = r.receiptPreview(body({ sections: [section(1, { payments: [pay(7), pay(8, { amount: null, refundAmount: 15000 })] })] }), vi);
  assert.deepEqual(p.payments.map((x) => [x.total, x.refund]), [['40.000', ''], ['', '15.000']]);
  assert.equal(p.refundColumn, 'refund');
  assert.equal(r.receiptPreview(body(), vi).refundColumn, null);
  const voided = (over) => r.receiptPreview(body({ sections: [section(1, { payments: [pay(8, over), pay(9, { amount: null, refundAmount: 1 })] })] }), vi).refundColumn;
  assert.equal(voided({ amount: null, refundAmount: 15000, isVoid: true }), 'refundOrVoid', 'có khoản bị huỷ ⇒ không gọi cả cột là tiền hoàn khách');
  assert.equal(voided({ isVoid: true }), 'refund', '«Huỷ khoản hoàn» nằm ở cột «Số tiền», không đổi tên cột');
});

test('Nhiều trang: tên trang rồi số cuối của trang nằm ngay trong hai bảng; một trang thì không', () => {
  const second = section(2, { lines: [], totals: [total('discount', 5000), total('payableBack', 5000, true), total('remainingBack', 45000, true)] });
  const p = r.receiptPreview(body({ sections: [section(1), second, section(3, { lines: [], payments: [], totals: [total('paid', 1), total('remaining', 0, true)] })] }), vi);
  const texts = (rows) => rows.map((x) => `${x.kind}|${x.name}|${x.total}`);
  assert.deepEqual(texts(p.services), ['head|TRANG 1|', 'line|Minibar|40.000', 'total|Phải thanh toán (trang 1)|40.000', 'head|TRANG 2|', 'total|Giảm giá (trang 2)|5.000', 'total|Khách sạn phải hoàn khách (trang 2)|5.000']);
  assert.deepEqual(texts(p.payments), ['head|TRANG 1|', 'line|Tiền mặt|40.000', 'total|Còn phải trả (trang 1)|0', 'head|TRANG 2|', 'line|Tiền mặt|40.000', 'total|Khách sạn còn phải hoàn khách (trang 2)|45.000', 'head|TRANG 3|', 'total|Còn phải trả (trang 3)|0']);
  assert.deepEqual(r.receiptPreview(body(), vi).services.map((x) => x.kind), ['line']);
});

test('Bảng rỗng vẫn còn, ghi «Chưa có dịch vụ» / «Chưa có thanh toán»', () => {
  const p = r.receiptPreview(body({ sections: [section(1, { lines: [], payments: [] })] }), vi);
  assert.deepEqual([p.services.map((x) => x.name), p.payments.map((x) => x.name)], [['Chưa có dịch vụ'], ['Chưa có thanh toán']]);
});

test('Phần tổng giữ thứ tự máy chủ và cờ in đậm; câu phí / thuế bỏ vế bằng 0', () => {
  const p = r.receiptPreview(body({ totals: [total('service', 1155000), total('paid', 800000), total('remainingBack', 200000, true)] }), vi);
  assert.deepEqual(p.totals.map((x) => [x.label, x.amount, x.strong]), [['Tiền dịch vụ', '1.155.000', false], ['Khách đã trả', '800.000', false], ['Khách sạn còn phải hoàn khách', '200.000', true]]);
  assert.equal(r.receiptTaxNote(1000, 2000, vi), 'Thành tiền đã gồm phí phục vụ 1.000 và thuế 2.000.');
  assert.equal(r.receiptTaxNote(1000, 0, vi), 'Thành tiền đã gồm phí phục vụ 1.000.');
  assert.equal(r.receiptTaxNote(0, 2000, vi), 'Thành tiền đã gồm thuế 2.000.');
  assert.equal(r.receiptTaxNote(0, 0, vi), null);
});

// ── (2) khớp bản in của BE ────────────────────────────────────────────────
test('Mọi mã dòng tổng của BE có nhãn vi + en; nhãn vi đúng chữ của bản in; FE không có mã thừa', () => {
  const cs = readFileSync(join(BE, 'FolioReceiptTotalKeys.cs'), 'utf8');
  const keys = Object.fromEntries([...cs.matchAll(/public const string (\w+) = "(\w+)";/g)].map((x) => [x[1], x[2]]));
  const labels = Object.fromEntries([...cs.matchAll(/^\s+(\w+) => "([^"]+)",$/gm)].map((x) => [keys[x[1]], x[2]]));
  assert.equal(Object.keys(labels).length, 12);
  assert.deepEqual(json('vi').receipt.total, labels);
  assert.deepEqual(Object.keys(json('en').receipt.total).sort(), Object.keys(labels).sort());
});

test('Chữ của khung xem trước có đúng trong mã dựng bản in (nhãn đầu phiếu, tên bảng, tên cột, câu báo trống, câu phí / thuế)', () => {
  const cs = readFileSync(join(BE, 'PmsReportDocuments.Receipt.cs'), 'utf8');
  const v = json('vi').receipt;
  const texts = [v.customer, v.booking, v.room, v.stay, v.orderer, v.page, v.roomShared, v.roomUnassigned, v.services, v.payments, v.noService, v.noPayment, v.signGuest, v.signCashier, ...Object.values(v.col)];
  for (const text of texts) assert.ok(cs.includes(`"${text}"`), `bản in không có «${text}»`);
  for (const key of ['receiverName', 'receiverAddress', 'receiverTaxCode', 'receiverPhone', 'receiverEmail', 'note']) assert.ok(cs.includes(`("${json('vi')[key]}", `), `bản in không có «${json('vi')[key]}»`);
  for (const text of Object.values(v.taxNote)) assert.ok(cs.includes(text.replace('{{fee}}', '{Money(fee)}').replace('{{tax}}', '{Money(tax)}')), `bản in không có «${text}»`);
  assert.ok(cs.includes(`Subtitle = $"{body.Disclaimer} · ${v.printedAt.replace('{{time}}', '{Moment(body.PrintedAt)}')}"`), 'dòng phụ hai bên phải cùng chữ');
  assert.ok(cs.includes(`$"${v.pageHead.replace('{{page}}', '{section.Page}')}"`));
  assert.ok(cs.includes(' (trang {section.Page})') && v.ofPage === '{{label}} (trang {{page}})');
});

test('en.json đủ khoá của phiếu như vi.json, dựng được cả khung', () => {
  const keys = (o, p = '') => Object.entries(o).flatMap(([k, x]) => (typeof x === 'string' ? [p + k] : keys(x, `${p}${k}.`)));
  assert.deepEqual(keys(json('en').receipt).sort(), keys(json('vi').receipt).sort());
  assert.doesNotThrow(() => r.receiptPreview(body({ sections: [section(1), section(2)], serviceFeeAmount: 1, taxAmount: 1 }), translator('en')));
});

// ── (3) nối dây ───────────────────────────────────────────────────────────
test('Hộp: khung xem trước dựng ngay khi có thân phiếu và dựng lại khi đổi ngôn ngữ; cột «Chiết khấu» / «Hoàn lại khách» theo dữ liệu', () => {
  const ts = code(raw('receipt', 'folio-receipt-dialog.component.ts'));
  assert.match(ts, /this\.body = dto\.body;\s*this\.buildPreview\(\);/);
  assert.match(ts, /this\.translate\.onLangChange\.pipe\(takeUntilDestroyed\(this\.destroyRef\)\)\.subscribe\(\(\) => this\.buildTexts\(\)\);/);
  assert.match(ts, /private buildTexts\(\): void \{[\s\S]*?this\.buildPageOptions\(\);\s*this\.buildPreview\(\);/);
  assert.match(ts, /this\.preview = this\.body && !this\.body\.isEmpty \? receiptPreview\(this\.body, /);
  assert.match(ts, /this\.preview\?\.showDiscount \? \[money\('discount', 'discount'\)\] : \[\]/);
  assert.match(ts, /this\.preview\?\.refundColumn \? \[money\('refund', this\.preview\.refundColumn\)\] : \[\]/);
});

test('Hộp: hai bảng lõi dùng cột + hàng của khung xem trước, phần tổng đủ dòng; không tô đỏ số âm, không «Tổng nhóm»', () => {
  const html = code(raw('receipt', 'folio-receipt-dialog.component.html'));
  assert.match(html, /<ct-info \[options\]="p\.info"/);
  assert.match(html, /\{\{ preview\?\.subtitle \?\? body\.disclaimer \}\}/, 'dòng phụ có giờ in; phiếu trống chỉ còn câu «không có giá trị hoá đơn»');
  assert.match(html, /\[columns\]="serviceColumns" \[rows\]="p\.services" \[trackBy\]="trackRow"/);
  assert.match(html, /\[columns\]="paymentColumns" \[rows\]="p\.payments" \[trackBy\]="trackRow"/);
  assert.match(html, /@for \(line of p\.totals; track line\.key\)/);
  assert.match(html, /\{\{ p\.taxNote \}\}/);
  assert.match(html, /@for \(key of \['signGuest', 'signCashier'\]; track key\)/, 'hai ô ký như bản in');
  assert.doesNotMatch(html, /g-text--error|groupTotal|< 0/);
});
