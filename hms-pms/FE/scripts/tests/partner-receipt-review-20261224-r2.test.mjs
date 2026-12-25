// =============================================================================
// partner-receipt-review-20261224-r2.test.mjs — hồi quy FE của ĐỢT SỬA SAU REVIEW ĐỘC LẬP 2026-12-24 (cụm C: Thu công nợ đối tác; dev chốt mặc định):
//   R12-C dòng ĐẢO phiếu thu không còn trùng tên với phiếu gốc: «Đảo phiếu thu ngày …» ở nhãn đọc màn hình, dòng chân phần mở rộng và tiêu đề nhật ký.
// Hàm thuần chạy THẬT với chính i18n của module; phần nối dây đọc chuỗi mã nguồn (KHÔNG dựng component / trình duyệt).
// Đột biến thử trên BẢN SAO ngoài git: đặt `PR_R2_DIR` trỏ tới bản sao của thư mục `features/main/partner-receipt`.
// Chạy: `node --test scripts/tests/partner-receipt-review-20261224-r2.test.mjs`.
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { join } from 'node:path';
import { readFileSync } from './_component-source.mjs';
import { APP, loadTs } from './_ts-loader.mjs';

const DIR = process.env.PR_R2_DIR || join(APP, 'features', 'main', 'partner-receipt');
const code = (text) => text.replace(/<!--[\s\S]*?-->/g, '').replace(/\/\*[\s\S]*?\*\//g, '').replace(/^\s*\/\/.*$/gm, '').replace(/\s\/\/.*$/gm, '');
const raw = (...p) => readFileSync(join(DIR, ...p), 'utf8');
const src = (...p) => code(raw(...p));
const lang = (l) => JSON.parse(raw('i18n', `${l}.json`))['partner-receipt'];

let u;
const cleanups = [];
before(async () => {
  const util = await loadTs(join(DIR, 'partner-receipt.util.ts'));
  u = util.mod;
  cleanups.push(util.cleanup);
});
after(() => cleanups.forEach((c) => c?.()));

/** Bộ dịch dùng CHÍNH vi.json của module (khoá `partner-receipt.a.b`), thay {{x}}. */
const tr = (key, params) => {
  const node = key.replace(/^partner-receipt\./, '').split('.').reduce((o, k) => (o && typeof o === 'object' ? o[k] : undefined), lang('vi'));
  return typeof node === 'string' ? node.replace(/\{\{(\w+)\}\}/g, (_, k) => String(params?.[k] ?? '')) : key;
};
const money = (v) => String(v).replace(/\B(?=(\d{3})+(?!\d))/g, '.');

const RECEIPT = { id: 15, kind: 0, dateSystem: '2026-12-12', amount: 500000, reversesReceiptId: null };
const REVERSAL = { id: 16, kind: 1, dateSystem: '2026-12-20', amount: 500000, reversesReceiptId: 15 };

test('R12-C: phiếu thu gọi «Phiếu thu ngày …»; dòng ĐẢO gọi «Đảo phiếu thu ngày …» (ngày của phiếu GỐC) — hai tên KHÁC nhau', () => {
  const rows = [REVERSAL, RECEIPT];
  const receiptName = u.receiptName(RECEIPT, u.originalOfReversal(RECEIPT, rows), tr, money);
  const reversalName = u.receiptName(REVERSAL, u.originalOfReversal(REVERSAL, rows), tr, money);
  assert.equal(receiptName, 'Phiếu thu ngày 12/12/2026 (500.000)');
  assert.equal(reversalName, 'Đảo phiếu thu ngày 12/12/2026 (500.000)');
  assert.notEqual(reversalName, receiptName, 'dòng đảo không trùng tên phiếu gốc');
});

test('R12-C: phiếu gốc nằm ở trang khác của bảng ⇒ «Đảo một phiếu thu (500.000)» (số tiền phiếu đảo = phiếu gốc); không Id', () => {
  const name = u.receiptName(REVERSAL, u.originalOfReversal(REVERSAL, [REVERSAL]), tr, money);
  assert.equal(name, 'Đảo một phiếu thu (500.000)');
  assert.equal(/\b15\b|\b16\b/.test(name), false);
  assert.equal(u.receiptName({ kind: 1, dateSystem: '2026-12-20', amount: Number.NaN }, undefined, tr, money), 'Đảo một phiếu thu (—)');
});

test('R12-C: `originalOfReversal` chỉ tìm phiếu gốc cho dòng ĐẢO, đúng theo `reversesReceiptId`', () => {
  const other = { id: 99, kind: 0, dateSystem: '2026-11-01', amount: 1, reversesReceiptId: null };
  assert.equal(u.originalOfReversal(REVERSAL, [other, RECEIPT, REVERSAL]), RECEIPT);
  assert.equal(u.originalOfReversal(REVERSAL, [other]), undefined);
  assert.equal(u.originalOfReversal(RECEIPT, [RECEIPT, REVERSAL]), undefined, 'phiếu thu thường không có phiếu gốc');
  assert.equal(u.originalOfReversal({ kind: 1, reversesReceiptId: null }, [RECEIPT]), undefined);
  assert.equal(u.originalOfReversal({ kind: 0, reversesReceiptId: 15 }, [RECEIPT]), undefined, 'phiếu thu (kind 0) không bao giờ có «phiếu gốc», dù dữ liệu lạ mang reversesReceiptId');
});

test('R12-C: nhãn nút mở / thu gọn nhận TÊN dòng; vi + en không còn {{date}} / {{amount}} / {{id}} ở hai nhãn đó', () => {
  const name = u.receiptName(REVERSAL, RECEIPT, tr, money);
  assert.equal(tr('partner-receipt.debtView.expand', { name }), 'Xem chi tiết: Đảo phiếu thu ngày 12/12/2026 (500.000)');
  assert.equal(tr('partner-receipt.debtView.collapse', { name }), 'Thu gọn: Đảo phiếu thu ngày 12/12/2026 (500.000)');
  for (const l of ['vi', 'en']) {
    for (const k of ['expand', 'collapse']) {
      const text = lang(l).debtView[k];
      assert.match(text, /\{\{name\}\}/, `${l} ${k}`);
      assert.equal(/\{\{(?:date|amount|id)\}\}/.test(text), false, `${l} ${k}: còn tham số cũ`);
    }
  }
});

test('R12-C (nối dây): bảng phiếu thu gọi tên bằng MỘT hàm `rowName` cho nhãn nút, dòng chân và dòng «Đảo …»; nhật ký phiếu cũng dùng `receiptName`', () => {
  const table = src('parts', 'partner-receipt-table.component.ts');
  assert.match(table, /rowName\(row: PartnerReceiptItemDTO\): string \{\s*return receiptName\(row, originalOfReversal\(row, this\.rows\(\)\), \(key, params\) => this\.translate\.instant\(key, params\), \(v\) => this\.money\(v\)\);/);
  assert.match(table, /toggleLabel\(row: PartnerReceiptItemDTO, open: boolean\): string \{\s*return this\.translate\.instant\(open \? 'partner-receipt\.debtView\.collapse' : 'partner-receipt\.debtView\.expand', \{ name: this\.rowName\(row\) \}\);/);
  assert.match(table, /titleText\(d: PartnerReceiptDetailDTO\): string \{\s*return this\.rowName\(d\);/);
  assert.match(table, /reversalOfText\(d: PartnerReceiptDetailDTO\): string \{\s*return this\.rowName\(d\);/);
  assert.equal(/detail\.title/.test(table), false, 'bảng không tự ghép «Phiếu thu ngày …» cho mọi dòng nữa');
  const debt = src('debt', 'partner-receipt-debt.component.ts');
  assert.match(debt, /this\.openHistory\('PartnerReceipt', row\.id, receiptName\(row, originalOfReversal\(row, this\.receipts\.rows\), \(key, params\) => this\.translate\.instant\(key, params\), \(v\) => formatMoneyVi\(v, \{ maxDecimals: 0 \}\)\)\);/);
  assert.equal(/detail\.title/.test(debt), false, 'tiêu đề nhật ký không còn ghép «Phiếu thu ngày …» cho dòng đảo');
});
