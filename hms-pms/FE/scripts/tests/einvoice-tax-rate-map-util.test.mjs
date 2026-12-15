// =============================================================================
// einvoice-tax-rate-map-util.test.mjs — hàm thuần của màn «Ánh xạ mức thuế» (module #33, F-09-05): loại gán được theo mức, hiển thị, thân lệnh, dấu nội dung của lần chờ.
// Đột biến thử trên BẢN SAO: đặt `EINVOICE_TAX_RATE_MAP_UTIL_DIR` (thư mục module). Chạy: `node --test scripts/tests/einvoice-tax-rate-map-util.test.mjs`.
// =============================================================================

import test, { after } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import { APP, ROOT, loadTs } from './_ts-loader.mjs';

const DIR = process.env.EINVOICE_TAX_RATE_MAP_UTIL_DIR || join(APP, 'features', 'main', 'einvoice-tax-rate-map');
const loaded = await loadTs(join(DIR, 'einvoice-tax-rate-map.util.ts'));
after(() => loaded.cleanup());
const U = loaded.mod;
const row = { id: 4, taxRate: 8, taxRateType: 2, createdDate: '2026-11-20T09:00:00', updatedDate: null };

test('mức → loại gán được: 0 có ba loại, 5 / 8 / 10 một loại; mức khác không gán được; ô trống để «bắt buộc» lo (R-09-05-6)', () => {
  assert.deepEqual(U.allowedTaxRateTypes(0), [0, 4, 5]);
  assert.deepEqual(U.allowedTaxRateTypes('0'), [0, 4, 5]);
  assert.deepEqual(U.allowedTaxRateTypes(5), [1]);
  assert.deepEqual(U.allowedTaxRateTypes(8.0), [2]);
  assert.deepEqual(U.allowedTaxRateTypes(10), [3]);
  for (const v of [null, undefined, '', 'abc', 3.5, 8.0001, -1, 100]) assert.deepEqual(U.allowedTaxRateTypes(v), [], String(v));
  for (const ok of [0, 5, 8, 10, '10', null, undefined, '']) assert.equal(U.isTaxRateUnmappable(ok), false, String(ok));
  for (const bad of [-1, 1, 3.5, 8.0001, 11, 100, 'abc', Number.NaN]) assert.equal(U.isTaxRateUnmappable(bad), true, String(bad));
});

test('chọn loại sau khi đổi mức: một loại ⇒ chọn luôn; ba loại ⇒ giữ loại còn hợp, không thì để trống', () => {
  assert.equal(U.pickTaxRateType([2], null), 2);
  assert.equal(U.pickTaxRateType([2], 3), 2);
  assert.equal(U.pickTaxRateType([0, 4, 5], null), null, 'mức 0 không chọn sẵn');
  assert.equal(U.pickTaxRateType([0, 4, 5], 2), null);
  assert.equal(U.pickTaxRateType([0, 4, 5], 4), 4);
  assert.equal(U.pickTaxRateType([0, 4, 5], 0), 0, 'loại 0 là lựa chọn thật, không phải trống');
  assert.equal(U.pickTaxRateType([], 2), null);
});

test('bảng mức ↔ loại của giao diện khớp máy chủ (EInvoiceTaxRateRules.Pairs + ETaxRateType)', () => {
  const be = (...p) => readFileSync(join(ROOT, '..', 'BE', 'Modules', 'App.Modules.PMS', ...p), 'utf8');
  const ids = Object.fromEntries([...be('Domain', 'ETaxRateType.cs').matchAll(/^\s*([A-Za-z0-9_]+) = (\d+),?\s*$/gm)].map((x) => [x[1], Number(x[2])]));
  const block = be('Application', 'EInvoiceTaxRateRules.cs').match(/Pairs =\s*\[([\s\S]*?)\];/)[1];
  const pairs = [...block.matchAll(/\((\d+)m, ETaxRateType\.([A-Za-z0-9_]+)\)/g)];
  assert.equal(pairs.length, 6);
  const byRate = {};
  for (const [, rate, name] of pairs) (byRate[rate] ??= []).push(ids[name]);
  assert.deepEqual(Object.keys(byRate).sort(), ['0', '10', '5', '8']);
  for (const [rate, types] of Object.entries(byRate)) assert.deepEqual(U.allowedTaxRateTypes(Number(rate)), [...types].sort((a, b) => a - b), rate);
});

test('hiển thị «8%», «3,5%», «0%»; trống ⇒ rỗng; cảnh báo 0% chỉ khi ô đúng bằng 0', () => {
  assert.equal(U.formatRate(8), '8%');
  assert.equal(U.formatRate(8.0), '8%');
  assert.equal(U.formatRate(3.5), '3,5%');
  assert.equal(U.formatRate(8.123), '8,123%');
  assert.equal(U.formatRate(0), '0%');
  assert.equal(U.formatRate(null), '');
  assert.equal(U.isZeroRate(0), true);
  assert.equal(U.isZeroRate('0'), true);
  for (const v of [null, undefined, '', 5]) assert.equal(U.isZeroRate(v), false, String(v));
});

test('thân lệnh: loại 0 (Percent0) và mức 0 gửi số 0 chứ không null; Sửa chép mức thuế của dòng đang mở', () => {
  assert.deepEqual(U.buildCreatePayload({ taxRate: 0, taxRateType: 0 }, 'a'), { taxRate: 0, taxRateType: 0, requestId: 'a' });
  assert.deepEqual(U.buildCreatePayload({ taxRate: null, taxRateType: '' }, 'a'), { taxRate: null, taxRateType: null, requestId: 'a' });
  assert.deepEqual(U.buildEditPayload(row, { taxRate: 10, taxRateType: 4 }, 'b'), { id: 4, taxRate: 8, taxRateType: 4, expectedUpdatedDate: '2026-11-20T09:00:00', requestId: 'b' });
});

test('thân lệnh Sửa mang expectedUpdatedDate = updatedDate (chưa sửa thì createdDate) NGUYÊN chuỗi của dòng đang mở; thiếu ⇒ null nhưng vẫn gửi trường (A-145)', () => {
  const edited = { ...row, updatedDate: '2026-12-03T10:15:30.1234567' };
  assert.equal(U.buildEditPayload(edited, { taxRateType: 4 }, '').expectedUpdatedDate, '2026-12-03T10:15:30.1234567', 'đã sửa ⇒ updatedDate, không làm tròn');
  assert.equal(U.buildEditPayload(row, { taxRateType: 4 }, '').expectedUpdatedDate, '2026-11-20T09:00:00', 'chưa sửa ⇒ createdDate');
  const none = U.buildEditPayload({ id: 4, taxRate: 8, taxRateType: 2 }, { taxRateType: 4 }, '');
  assert.ok('expectedUpdatedDate' in none);
  assert.equal(none.expectedUpdatedDate, null, 'không có mốc ⇒ null — máy chủ từ chối «thiếu mốc», không đoán');
  assert.equal(JSON.parse(JSON.stringify(none)).expectedUpdatedDate, null, 'null vẫn đi qua JSON');
});

test('dấu nội dung phân biệt thêm / sửa / xoá và từng nội dung', () => {
  const create = U.buildCreatePayload({ taxRate: 8, taxRateType: 2 }, '');
  const edit = U.buildEditPayload(row, { taxRateType: 2 }, '');
  assert.equal(U.saveFingerprint(create), 'c|8|2');
  assert.equal(U.saveFingerprint(edit), 'e|4|2');
  assert.notEqual(U.saveFingerprint(create), U.saveFingerprint({ ...create, taxRate: 10 }));
  assert.notEqual(U.saveFingerprint(create), U.saveFingerprint({ ...create, taxRateType: 3 }));
  assert.notEqual(U.saveFingerprint(edit), U.saveFingerprint({ ...edit, id: 5 }));
  assert.equal(U.deleteFingerprint(4), 'd|4');
  assert.equal(U.SEED_FINGERPRINT, 's');
});

test('khung «chưa ánh xạ»: không còn mức ⇒ thu; còn mức thì mở trừ khi người dùng đã thu', () => {
  assert.equal(U.isUnmappedOpen(0, false), false);
  assert.equal(U.isUnmappedOpen(2, false), true);
  assert.equal(U.isUnmappedOpen(2, true), false);
});
