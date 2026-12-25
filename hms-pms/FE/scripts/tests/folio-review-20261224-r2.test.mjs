// =============================================================================
// folio-review-20261224-r2.test.mjs — hồi quy FE của ĐỢT SỬA SAU REVIEW ĐỘC LẬP 2026-12-24 (cụm C: Folio; dev chốt mặc định):
//   R3a  câu chặn huỷ «công nợ đối tác âm» GIỮ SỐ TIỀN của từng dòng (câu máy chủ qua `humanizeTxRefs`, không câu cố định ở FE)
//   R3b  huỷ nhiều dòng vướng LẪN mã: chỉ dùng câu riêng theo mã khi MỌI khối cùng loại; lẫn ⇒ mỗi dòng giữ câu máy chủ của chính nó
//   R4   hộp «In phiếu» dựng TÊN Folio ở FE («P.103 · Folio 10» / «Sổ quỹ chung»), không hiện nhãn «FOLIO 10 - 103» / «FOLIO MAIN - MAIN» của máy chủ
//   Q1   xác nhận Đền bù / Giảm giá theo D1a: SỐ NGƯỜI GÕ (dương) + động từ, không số có dấu
//   R12-C hộp Thanh toán các bill không còn «Tiền mặt (Tiền mặt)»
// Hàm thuần chạy THẬT (câu server lấy từ chính mã nguồn BE để lệch chữ là đỏ); phần nối dây đọc chuỗi mã nguồn (KHÔNG dựng component / trình duyệt).
// Đột biến thử trên BẢN SAO ngoài git: đặt `FOLIO_R2_DIR` trỏ tới bản sao của thư mục `features/main/folio`.
// Chạy: `node --test scripts/tests/folio-review-20261224-r2.test.mjs`.
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { join } from 'node:path';
import { readFileSync } from './_component-source.mjs';
import { APP, ROOT, loadTs } from './_ts-loader.mjs';

const DIR = process.env.FOLIO_R2_DIR || join(APP, 'features', 'main', 'folio');
const BE = join(ROOT, '..', 'BE', 'Modules', 'App.Modules.PMS', 'Application');
const STUBS = { '@core/utils/money.util': readFileSync(join(ROOT, '..', '..', '..', '0.Core', 'src', 'Core', 'FE', 'platform', 'core', 'utils', 'money.util.ts'), 'utf8') };
const code = (text) => text.replace(/<!--[\s\S]*?-->/g, '').replace(/\/\*[\s\S]*?\*\//g, '').replace(/^\s*\/\/.*$/gm, '').replace(/\s\/\/.*$/gm, '');
const raw = (...p) => readFileSync(join(DIR, ...p), 'utf8');
const src = (...p) => code(raw(...p));
const viJson = () => JSON.parse(raw('i18n', 'vi.json')).folio;
const enJson = () => JSON.parse(raw('i18n', 'en.json')).folio;

let u;
let d2;
const cleanups = [];
before(async () => {
  const util = await loadTs(join(DIR, 'folio.util.ts'), { stubs: STUBS });
  const dot2 = await loadTs(join(DIR, 'folio.dot2.util.ts'), { stubs: STUBS });
  u = util.mod; d2 = dot2.mod;
  cleanups.push(util.cleanup, dot2.cleanup);
});
after(() => cleanups.forEach((c) => c?.()));

/** Bộ dịch dùng CHÍNH vi.json của module (khoá `folio.a.b`), thay {{x}}; khoá thiếu ⇒ trả lại khoá để test thấy ngay. */
const tr = (key, params) => {
  const node = key.replace(/^folio\./, '').split('.').reduce((o, k) => (o && typeof o === 'object' ? o[k] : undefined), viJson());
  return typeof node === 'string' ? node.replace(/\{\{(\w+)\}\}/g, (_, k) => String(params?.[k] ?? '')) : key;
};

// ── Câu của máy chủ lấy từ MÃ NGUỒN BE (lệch chữ ⇒ test đỏ, không giữ bản chép tay) ─────────────────────────────────
const rulesCs = readFileSync(join(BE, 'PartnerReceiptRules.cs'), 'utf8');
const cancelCs = readFileSync(join(BE, 'FolioService.Cancel.cs'), 'utf8');
const RECEIVABLE_ALLOCATED_TEXT = /MsgReceivableAllocated = "([^"]+)"/.exec(rulesCs)?.[1] ?? '';
const DEBT_TEMPLATE = /MsgDebtNegativeAfterCancel\(decimal debtAfter\) => \$"([^"]+)"/.exec(rulesCs)?.[1] ?? '';
const debtText = (money) => DEBT_TEMPLATE.replace('{FolioRules.FormatMoney(-debtAfter)}', money);
const row = (id, text) => `Giao dịch ${id}: ${text}`;

const LABELS = new Map([[48210, 'Minibar · 12/12/2026 · 50.000'], [48211, 'Giặt ủi · 12/12/2026 · 80.000']]);
const labelOf = (id) => LABELS.get(id) ?? null;
const note = (codeName, message, ids, label = labelOf) => u.blockedNote(codeName, message, ids, label, tr);

test('Câu máy chủ lấy từ BE đủ dùng: «Khoản công nợ đã có phiếu thu phân bổ…», «Huỷ khoản này làm công nợ đối tác âm {số tiền}…», khuôn «Giao dịch {id}: …»', () => {
  assert.match(RECEIVABLE_ALLOCATED_TEXT, /phiếu thu phân bổ/);
  assert.match(debtText('30.000'), /^Huỷ khoản này làm công nợ đối tác âm 30\.000, đảo phiếu thu/);
  assert.match(cancelCs, /\$"Giao dịch \{id\}: \{PartnerReceiptRules\.MsgDebtNegativeAfterCancel\(debtAfter\)\}"/, 'BE vẫn nối «Giao dịch {id}: » + câu có số tiền');
});

// ── R3a — công nợ âm giữ SỐ TIỀN ──────────────────────────────────────────
test('R3a: huỷ làm công nợ đối tác âm ⇒ câu hiện ra có SỐ TIỀN của dòng và TÊN dòng, không Id', () => {
  const text = note('DEBT_NEGATIVE_AFTER_CANCEL', row(48210, debtText('30.000')), [48210]);
  assert.match(text, /30\.000/, 'số tiền công nợ âm còn trên câu');
  assert.ok(text.startsWith('Minibar · 12/12/2026 · 50.000: Huỷ khoản này làm công nợ đối tác âm 30.000'), text);
  assert.equal(/48210/.test(text), false, 'không Id giao dịch');
});

test('R3a: hai dòng công nợ âm ⇒ mỗi dòng giữ số tiền CỦA MÌNH (không gộp một số cho cả lệnh)', () => {
  const message = `${row(48210, debtText('30.000'))}; ${row(48211, debtText('10.000'))}`;
  const text = note('DEBT_NEGATIVE_AFTER_CANCEL', message, [48210, 48211]);
  assert.match(text, /Minibar · 12\/12\/2026 · 50\.000: Huỷ khoản này làm công nợ đối tác âm 30\.000/);
  assert.match(text, /Giặt ủi · 12\/12\/2026 · 80\.000: Huỷ khoản này làm công nợ đối tác âm 10\.000/);
});

test('R3a: mã công nợ âm KHÔNG còn câu cố định ở FE (khoá `folio.code.DEBT_NEGATIVE_AFTER_CANCEL` đã bỏ ở vi + en)', () => {
  assert.equal(u.blockedMessageKey('DEBT_NEGATIVE_AFTER_CANCEL'), null);
  assert.equal(viJson().code.DEBT_NEGATIVE_AFTER_CANCEL, undefined);
  assert.equal(enJson().code.DEBT_NEGATIVE_AFTER_CANCEL, undefined);
  assert.equal(u.blockedMessageKey('RECEIVABLE_ALLOCATED'), 'folio.code.RECEIVABLE_ALLOCATED');
});

// ── R3b — nhiều dòng vướng LẪN mã ─────────────────────────────────────────
test('R3b: mọi khối CÙNG mã Receivable ⇒ câu riêng của mã kèm TÊN cả hai dòng', () => {
  const message = `${row(48210, RECEIVABLE_ALLOCATED_TEXT)}; ${row(48211, RECEIVABLE_ALLOCATED_TEXT)}`;
  const text = note('RECEIVABLE_ALLOCATED', message, [48210, 48211]);
  assert.equal(text, tr('folio.code.RECEIVABLE_ALLOCATED', { rows: 'Minibar · 12/12/2026 · 50.000; Giặt ủi · 12/12/2026 · 80.000' }));
});

test('R3b: mã đầu RECEIVABLE_ALLOCATED nhưng dòng thứ hai vướng CÔNG NỢ ÂM ⇒ KHÔNG gán câu «đã có phiếu thu phân bổ» cho dòng thứ hai; mỗi dòng giữ câu của mình', () => {
  const message = `${row(48210, RECEIVABLE_ALLOCATED_TEXT)}; ${row(48211, debtText('10.000'))}`;
  const text = note('RECEIVABLE_ALLOCATED', message, [48210, 48211]);
  assert.equal(text, `Minibar · 12/12/2026 · 50.000: ${RECEIVABLE_ALLOCATED_TEXT}; Giặt ủi · 12/12/2026 · 80.000: ${debtText('10.000')}`);
  assert.equal(text.includes(tr('folio.code.RECEIVABLE_ALLOCATED', { rows: '' }).slice(0, 12)), false, 'không dùng câu cố định «Không huỷ được …»');
  assert.match(text, /âm 10\.000/);
});

test('R3b: thứ tự ngược (mã đầu là công nợ âm, dòng sau là Receivable) cũng giữ câu của từng dòng', () => {
  const message = `${row(48211, debtText('10.000'))}; ${row(48210, RECEIVABLE_ALLOCATED_TEXT)}`;
  const text = note('DEBT_NEGATIVE_AFTER_CANCEL', message, [48211, 48210]);
  assert.match(text, /Giặt ủi · 12\/12\/2026 · 80\.000: Huỷ khoản này làm công nợ đối tác âm 10\.000/);
  assert.match(text, /Minibar · 12\/12\/2026 · 50\.000: Khoản công nợ đã có phiếu thu phân bổ/);
});

test('R3b: lẫn với khối KHÁC của máy chủ (đã huỷ…) ⇒ câu máy chủ của từng dòng, không câu riêng của mã đầu', () => {
  const cancelled = /MsgCancelledAlready = "([^"]+)"/.exec(readFileSync(join(BE, 'FolioRules.cs'), 'utf8'))?.[1] ?? '';
  assert.ok(cancelled.length > 10);
  const text = note('ALREADY_CANCELLED', `${row(48210, cancelled)}; ${row(48211, RECEIVABLE_ALLOCATED_TEXT)}`, [48210, 48211]);
  assert.equal(text, `Minibar · 12/12/2026 · 50.000: ${cancelled}; Giặt ủi · 12/12/2026 · 80.000: ${RECEIVABLE_ALLOCATED_TEXT}`);
});

test('R3b: ADJUSTMENT_PAIR của hộp Chuyển (câu không mở đầu «Giao dịch») — cùng loại ⇒ câu riêng; lẫn FOLIO_CLOSED ⇒ câu máy chủ', () => {
  const pair = (id) => `Dòng điều chỉnh phải chuyển cùng giao dịch gốc ${id}`;
  assert.equal(note('ADJUSTMENT_PAIR', `${pair(5)}; ${pair(7)}`, [48210, 48211]), tr('folio.code.ADJUSTMENT_PAIR', {}));
  const closed = 'Cập nhật thất bại, đơn đã ở trạng thái cuối';
  assert.equal(note('ADJUSTMENT_PAIR', `${pair(5)}; ${closed}`, [48210]), `${pair(5)}; ${closed}`);
});

test('R3b: không biết tên dòng nào ⇒ câu Receivable cần tên dòng quay về câu máy chủ (không «Không huỷ được : …»); thông điệp trống ⇒ chuỗi trống (nơi gọi dùng câu chung)', () => {
  const only = row(48210, RECEIVABLE_ALLOCATED_TEXT);
  assert.equal(note('RECEIVABLE_ALLOCATED', only, [48210], () => null), only);
  assert.equal(note('RECEIVABLE_ALLOCATED', '', [48210]), '');
  assert.equal(note('KHONG_BIET', 'Hoá đơn đã phát hành', []), 'Hoá đơn đã phát hành');
});

test('R3b: `sameBlockedKind` / `blockedSentences` — bỏ «Giao dịch {id}: » và che số trước khi so; câu lạ ⇒ lẫn', () => {
  assert.deepEqual(u.blockedSentences('a; b ;;c'), ['a', 'b', 'c']);
  assert.equal(u.sameBlockedKind(`${row(1, 'âm 30.000, x')}; ${row(2, 'âm 10.000, x')}`), true);
  assert.equal(u.sameBlockedKind(`${row(1, 'x')}; ${row(2, 'y')}`), false);
  assert.equal(u.sameBlockedKind(''), false);
});

test('R3a / R3b (nối dây): lệnh ghi dùng `blockedNote`; hai khoá câu riêng còn lại chỉ ADJUSTMENT_PAIR + RECEIVABLE_ALLOCATED', () => {
  assert.match(src('folio.write-base.ts'), /const text = blockedNote\(sent\.outcome\.code, sent\.outcome\.message \?\? '', this\.blockedIds, \(id\) => this\.txLabelOf\(id\), \(key, params\) => this\.translate\.instant\(key, params\)\) \|\| this\.translate\.instant\('folio\.saveFailed'\)/);
  assert.deepEqual(Object.keys(viJson().code).sort(), ['ADJUSTMENT_PAIR', 'RECEIVABLE_ALLOCATED']);
  assert.deepEqual(Object.keys(enJson().code).sort(), ['ADJUSTMENT_PAIR', 'RECEIVABLE_ALLOCATED']);
});

// ── R4 — hộp «In phiếu» tự dựng tên Folio ─────────────────────────────────
const CARDS = [
  { folioKey: 0, code: 'MAIN', roomCode: null },
  { folioKey: 10, code: '10', roomCode: '103' },
  { folioKey: 12, code: '12', roomCode: null },
];

test('R4: tên Folio do FE dựng — «P.103 · Folio 10», «Chưa gán phòng · Folio 12», «Sổ quỹ chung» (không «MAIN»)', () => {
  assert.equal(d2.receiptFolioName(10, CARDS, tr), 'P.103 · Folio 10');
  assert.equal(d2.receiptFolioName(12, CARDS, tr), 'Chưa gán phòng · Folio 12');
  assert.equal(d2.receiptFolioName(0, CARDS, tr), 'Sổ quỹ chung');
  assert.equal(d2.receiptFolioName(0, [], tr), 'Sổ quỹ chung', 'sổ quỹ chung luôn gọi được dù chưa biết thẻ nào');
});

test('R4: thẻ chưa biết ⇒ lấy số phòng của thân phiếu nếu có, không thì chỉ «Folio {mã}» (không đoán phòng)', () => {
  assert.equal(d2.receiptFolioName(10, [], tr, '103'), 'P.103 · Folio 10');
  assert.equal(d2.receiptFolioName(10, [], tr), 'Folio 10');
  assert.equal(d2.receiptFolioName(10, [], tr, null), 'Folio 10');
});

test('R4: ô Folio của hộp lấy tên FE, BỎ QUA nhãn «FOLIO 10 - 103» / «FOLIO MAIN - MAIN» máy chủ gửi kèm', () => {
  const folios = [
    { folioKey: 0, label: 'FOLIO MAIN - MAIN', pages: [1] },
    { folioKey: 10, label: 'FOLIO 10 - 103', pages: [1, 2] },
    { folioKey: 12, label: 'FOLIO 12 - Chưa gán phòng', pages: [] },
  ];
  const options = d2.receiptFolioOptions(folios, CARDS, tr);
  assert.deepEqual(options, [{ id: 0, name: 'Sổ quỹ chung' }, { id: 10, name: 'P.103 · Folio 10' }, { id: 12, name: 'Chưa gán phòng · Folio 12' }]);
  for (const o of options) assert.equal(/FOLIO|MAIN| - /.test(o.name), false, `${o.name}: còn dấu vết nhãn máy chủ`);
});

test('R4: mã Folio cho tiêu đề «Thông tin khách · Folio {mã}» mở từ hộp phiếu — «10» hoặc «Sổ quỹ chung», không «MAIN»', () => {
  assert.equal(d2.receiptFolioCode(10, tr), '10');
  assert.equal(d2.receiptFolioCode(0, tr), 'Sổ quỹ chung');
});

test('R4 (nối dây): hộp phiếu KHÔNG đọc nhãn máy chủ (`label` của Folio, `folioLabel` của thân phiếu); màn Folio truyền thẻ đã biết', () => {
  const ts = src('receipt', 'folio-receipt-dialog.component.ts');
  const html = src('receipt', 'folio-receipt-dialog.component.html');
  assert.equal(/\bf\.label\b|\bfolio\.label\b|body\.folioLabel|\.folioLabel\b/.test(ts + html), false, 'hộp In phiếu còn đọc nhãn BE');
  assert.match(ts, /this\.folioOptions = receiptFolioOptions\(this\.folios, this\.data\.cards \?\? \[\], \(key, params\) => this\.translate\.instant\(key, params\)\);/);
  assert.match(ts, /get folioNameText\(\): string \{\s*return this\.body \? receiptFolioName\(this\.body\.folioKey, this\.data\.cards \?\? \[\], \(key, params\) => this\.translate\.instant\(key, params\), this\.body\.roomCode\) : '';/);
  assert.match(html, /<span>\{\{ folioNameText \}\}<\/span>/);
  const main = src('main', 'folio-main.component.ts');
  assert.match(main, /cards: this\.receiptCards\(\),/);
  assert.match(main, /private receiptCards\(\): FolioCardDTO\[\] \{\s*return \[\.\.\.this\.knownCards, \.\.\.\(this\.overview\?\.folios \?\? \[\]\)\];/);
});

// ── Q1 — Đền bù / Giảm giá xác nhận theo D1a ──────────────────────────────
test('Q1: giảm giá theo SỐ TIỀN ⇒ số người gõ, luôn dương («50.000»); nhận nhầm số âm vẫn hiện dương; chưa gõ ⇒ «—»', () => {
  assert.equal(u.discountTypedText(false, 50000, null, -50000), '50.000');
  assert.equal(u.discountTypedText(false, 50000, null, null), '50.000');
  assert.equal(u.discountTypedText(false, -50000, null, null), '50.000');
  assert.equal(u.discountTypedText(false, null, null, null), '—');
});

test('Q1: giảm giá theo PHẦN TRĂM ⇒ «10%» (kèm số tiền máy chủ tính nếu có, luôn dương); số lẻ kiểu Việt; chưa gõ ⇒ «—»', () => {
  assert.equal(u.discountTypedText(true, null, 10, null), '10%');
  assert.equal(u.discountTypedText(true, null, 10, -50000), '10% (50.000)');
  assert.equal(u.discountTypedText(true, null, 8.5, null), '8,5%');
  assert.equal(u.discountTypedText(true, null, null, -50000), '—');
});

test('Q1: câu xác nhận ghép đúng khuôn D1a — «Giảm giá 50.000 · Minibar · ghi vào P.103 › Folio 10, Trang 2» và «Đền bù 50.000 · …»; động từ đủ ở vi + en', () => {
  const line = (verb, amount, method) => tr('folio.post.confirmPayLine', { verb, amount, method, target: 'P.103 › Folio 10', page: 2 });
  assert.equal(line(tr('folio.write.verb.discount'), u.discountTypedText(false, 50000, null, null), 'Minibar'), 'Giảm giá 50.000 · Minibar · ghi vào P.103 › Folio 10, Trang 2');
  assert.equal(line(tr('folio.write.verb.compensation'), u.typedAmountText(50000), 'P.103'), 'Đền bù 50.000 · P.103 · ghi vào P.103 › Folio 10, Trang 2');
  assert.equal(viJson().write.verb.discount, 'Giảm giá');
  assert.equal(viJson().write.verb.compensation, 'Đền bù');
  assert.ok(enJson().write.verb.discount && enJson().write.verb.compensation);
});

test('Q1 (nối dây): hộp Đền bù và Giảm giá xác nhận bằng `confirmPayment` với số GÕ — không `confirmWrite`, không số âm (-amount / previewTotal) vào câu hỏi', () => {
  const comp = src('compensation', 'folio-compensation-form.component.ts');
  const compSave = /private async save\(\): Promise<any> \{[\s\S]*?\n  \}/.exec(comp)?.[0] ?? '';
  assert.match(compSave, /await this\.confirmPayment\(action, this\.translate\.instant\('folio\.write\.verb\.compensation'\), numOrNull\(this\.form\.get\('amount'\)!\.value\), room,/);
  assert.equal(/confirmWrite|-\(numOrNull|previewTotal\(\) \?\?/.test(compSave), false, 'Đền bù không đưa số có dấu vào câu hỏi');
  const disc = src('discount', 'folio-discount-form.component.ts');
  const discSave = /private async save\(\): Promise<any> \{[\s\S]*?\n  \}/.exec(disc)?.[0] ?? '';
  assert.match(discSave, /const amountText = discountTypedText\(this\.isPercent, numOrNull\(this\.form\.get\('amount'\)!\.value\), numOrNull\(this\.form\.get\('percent'\)!\.value\), this\.previewTotal\(\)\);/);
  assert.match(discSave, /await this\.confirmPayment\(action, this\.translate\.instant\('folio\.write\.verb\.discount'\), amountText, this\.selected\?\.name \?\? '',/);
  assert.equal(/confirmWrite|-amount/.test(discSave), false, 'Giảm giá không đưa số có dấu vào câu hỏi');
});

// ── R12-C — «Tiền mặt (Tiền mặt)» ở hộp Thanh toán các bill ───────────────
test('R12-C: tên phương thức ở hộp Thanh toán các bill đi qua `methodLabel` (cả ô Thanh toán lẫn ô Hoàn); không còn ghép hậu tố tay', () => {
  assert.equal(u.methodLabel('Tiền mặt', true, 'Tiền mặt'), 'Tiền mặt');
  assert.equal(u.methodLabel('VND', true, 'Tiền mặt'), 'VND (Tiền mặt)');
  assert.equal(u.methodLabel('Chuyển khoản', false, 'Tiền mặt'), 'Chuyển khoản');
  const payAll = src('pay-all', 'folio-pay-all-form.component.ts');
  assert.match(payAll, /this\.paymentOptions = ctx\.services\.map\(\(s\) => \(\{ id: s\.id, name: methodLabel\(s\.name, s\.isCash, this\.translate\.instant\('folio\.post\.payment\.cash'\)\) \}\)\);/);
  assert.match(payAll, /this\.refundOptions = this\.refundServices\.map\(\(s\) => \(\{ id: s\.id, name: methodLabel\(s\.name, s\.isCash, this\.translate\.instant\('folio\.post\.payment\.cash'\)\) \}\)\);/);
  assert.equal(/s\.isCash \? `\$\{s\.name\}/.test(payAll), false, 'còn ghép «(Tiền mặt)» bằng tay');
});
