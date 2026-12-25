// =============================================================================
// partner-receipt-ux-20261224.test.mjs — hồi quy FE của đợt SỬA THEO REVIEW TRẢI NGHIỆM NGƯỜI DÙNG 2026-12-24 (cụm C: Thu công nợ đối tác).
//   S1f phiếu thu có TÊN đọc được («Phiếu thu ngày 12/12/2026 (500.000)»), không Id trần ở tiêu đề / «Đã bị đảo» / «Đảo phiếu» / nhãn đọc màn hình / tiêu đề nhật ký
//   S4  bảng phiếu thu và bảng khoản nợ có `[trackBy]` khoá thật (Id phiếu / Id giao dịch), không theo chỉ số.
//   Giới hạn nói thẳng: hàm thuần chạy thật; phần nối dây đọc chuỗi mã nguồn (KHÔNG dựng component / trình duyệt). Đột biến thử trên BẢN SAO: đặt `PR_UX_DIR`.
//   Chạy: `node --test scripts/tests/partner-receipt-ux-20261224.test.mjs`.
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { join } from 'node:path';
import { readFileSync } from './_component-source.mjs';
import { APP, loadTs } from './_ts-loader.mjs';

const DIR = process.env.PR_UX_DIR || join(APP, 'features', 'main', 'partner-receipt');
const code = (text) => text.replace(/<!--[\s\S]*?-->/g, '').replace(/\/\*[\s\S]*?\*\//g, '').replace(/^\s*\/\/.*$/gm, '').replace(/\s\/\/.*$/gm, '');
const raw = (...p) => readFileSync(join(DIR, ...p), 'utf8');
const src = (...p) => code(raw(...p));
const lang = (l) => JSON.parse(raw('i18n', `${l}.json`))['partner-receipt'];
const flat = (o, p = '') => Object.entries(o).flatMap(([k, v]) => (v && typeof v === 'object' ? flat(v, `${p}${k}.`) : [[`${p}${k}`, String(v)]]));

let u;
const cleanups = [];
before(async () => {
  const util = await loadTs(join(DIR, 'partner-receipt.util.ts'));
  u = util.mod;
  cleanups.push(util.cleanup);
});
after(() => cleanups.forEach((c) => c?.()));

const interpolate = (text, params) => text.replace(/\{\{(\w+)\}\}/g, (_, k) => String(params?.[k] ?? ''));
const money = (v) => String(v).replace(/\B(?=(\d{3})+(?!\d))/g, '.');

test('S1f: tên phiếu thu = ngày hệ thống + số tiền; trống ngày / số ⇒ «—»; không bao giờ có Id', () => {
  assert.deepEqual(u.receiptNameParams('2026-12-12T08:30:00', 500000, money), { date: '12/12/2026', amount: '500.000' });
  assert.deepEqual(u.receiptNameParams(null, null, money), { date: '—', amount: '—' });
  assert.deepEqual(u.receiptNameParams('2026-12-12', Number.NaN, money), { date: '12/12/2026', amount: '—' });
  assert.deepEqual(u.receiptNameParams('2026-12-12', 0, money), { date: '12/12/2026', amount: '0' });
});

test('S1f: câu hiện ra đúng mẫu dev duyệt — «Phiếu thu ngày …», «Đã bị đảo ngày …», «Đảo phiếu thu ngày …» đều kèm (số tiền); không còn {{id}}', () => {
  const p = u.receiptNameParams('2026-12-12', 500000, money);
  const v = lang('vi');
  assert.equal(interpolate(v.detail.title, p), 'Phiếu thu ngày 12/12/2026 (500.000)');
  assert.equal(interpolate(v.detail.reversedBy, p), 'Đã bị đảo ngày 12/12/2026 (500.000)');
  assert.equal(interpolate(v.detail.reversalOf, p), 'Đảo phiếu thu ngày 12/12/2026 (500.000)');
  assert.equal(interpolate(v.detail.reversalOfUnknown, { amount: '500.000' }), 'Đảo một phiếu thu (500.000)');
  const name = interpolate(v.detail.title, p);
  assert.equal(interpolate(v.debtView.expand, { name }), 'Xem chi tiết: Phiếu thu ngày 12/12/2026 (500.000)');
  assert.equal(interpolate(v.debtView.collapse, { name }), 'Thu gọn: Phiếu thu ngày 12/12/2026 (500.000)');
  for (const l of ['vi', 'en']) {
    const o = lang(l);
    for (const [k, text] of flat({ detail: o.detail, debtView: { expand: o.debtView.expand, collapse: o.debtView.collapse } })) {
      assert.equal(/\{\{\s*id\s*\}\}/i.test(text), false, `${l} ${k}: còn {{id}}`);
    }
  }
});

test('S1f (nối dây): bảng phiếu thu, hộp lịch sử và nhãn nút đều dựng tên bằng `receiptNameParams`; HTML không đưa Id vào chữ', () => {
  const table = src('parts', 'partner-receipt-table.component.ts');
  assert.match(table, /rowName\(row: PartnerReceiptItemDTO\): string \{\s*return receiptName\(row, originalOfReversal\(row, this\.rows\(\)\), \(key, params\) => this\.translate\.instant\(key, params\), \(v\) => this\.money\(v\)\);/);
  assert.match(table, /toggleLabel\(row: PartnerReceiptItemDTO, open: boolean\): string \{\s*return this\.translate\.instant\(open \? 'partner-receipt\.debtView\.collapse' : 'partner-receipt\.debtView\.expand', \{ name: this\.rowName\(row\) \}\);/);
  assert.match(table, /reversedByText\(d: PartnerReceiptDetailDTO\): string \{\s*return this\.translate\.instant\('partner-receipt\.detail\.reversedBy', \{ date: this\.date\(d\.reversedByDate\), amount: this\.money\(d\.amount\) \}\);/);
  const html = src('parts', 'partner-receipt-table.component.html');
  assert.match(html, /\{\{ reversedByText\(d\) \}\}/);
  assert.match(html, /\{\{ reversalOfText\(d\) \}\}/);
  assert.match(html, /\{\{ titleText\(d\) \}\}/);
  assert.equal(/\{\{[^}]*\b(?:d\.id|row\.id|reversedById|reversesReceiptId)\b|translate: \{[^}]*\bid:/.test(html), false, 'không đưa Id phiếu vào chữ hiển thị');
  const debt = src('debt', 'partner-receipt-debt.component.ts');
  assert.match(debt, /this\.openHistory\('PartnerReceipt', row\.id, receiptName\(row, originalOfReversal\(row, this\.receipts\.rows\), \(key, params\) => this\.translate\.instant\(key, params\), \(v\) => formatMoneyVi\(v, \{ maxDecimals: 0 \}\)\)\);/);
});

test('S4 (nối dây): bảng phiếu thu / khoản nợ / dòng phân bổ khoá theo Id thật (phiếu · giao dịch), không theo chỉ số', () => {
  const t = src('parts', 'partner-receipt-table.component.ts');
  assert.match(t, /readonly trackRow = \(_index: number, row: PartnerReceiptItemDTO\): number => row\.id;/);
  assert.match(src('parts', 'partner-receipt-table.component.html'), /<g-simple-table dense[^>]*\[trackBy\]="trackRow"/);
  const r = src('parts', 'partner-receivable-table.component.ts');
  assert.match(r, /readonly trackRow = \(_index: number, row: PartnerReceivableLineDTO\): number => row\.transactionId;/);
  assert.match(src('parts', 'partner-receivable-table.component.html'), /<g-simple-table dense[^>]*\[trackBy\]="trackRow"/);
  assert.match(src('parts', 'partner-receive-body.component.html'), /<g-simple-table dense[^>]*\[trackBy\]="trackLine"/);
});

test('Từ vựng chung: không «đồng» sau số, không «₫», không «Đã thanh toán» / «Dư nợ của đơn» / «Còn phải thu» trong i18n của module; vi / en cùng bộ khoá', () => {
  const v = flat(lang('vi'));
  for (const [k, text] of v) {
    assert.equal(/\{\{\w+\}\} đồng|₫|Đã thanh toán|Dư nợ của đơn|Còn phải thu|Hủy|Xóa|HỦY/.test(text), false, `${k}: ${text}`);
  }
  const a = v.map(([k]) => k).sort();
  const b = flat(lang('en')).map(([k]) => k).sort();
  assert.deepEqual(a.filter((k) => !b.includes(k)), []);
  assert.deepEqual(b.filter((k) => !a.includes(k)), []);
});
