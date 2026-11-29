// =============================================================================
// einvoice-tax-rate-map-util.test.mjs — hàm thuần của màn «Ánh xạ mức thuế» (module #33, F-09-05): miền mức thuế, hiển thị, thân lệnh, dấu nội dung của lần chờ.
// Đột biến thử trên BẢN SAO: đặt `EINVOICE_TAX_RATE_MAP_UTIL_DIR` (thư mục module). Chạy: `node --test scripts/tests/einvoice-tax-rate-map-util.test.mjs`.
// =============================================================================

import test, { after } from 'node:test';
import assert from 'node:assert/strict';
import { join } from 'node:path';
import { APP, loadTs } from './_ts-loader.mjs';

const DIR = process.env.EINVOICE_TAX_RATE_MAP_UTIL_DIR || join(APP, 'features', 'main', 'einvoice-tax-rate-map');
const loaded = await loadTs(join(DIR, 'einvoice-tax-rate-map.util.ts'));
after(() => loaded.cleanup());
const U = loaded.mod;
const row = { id: 4, taxRate: 8, taxRateType: 2, createdDate: '2026-11-20T09:00:00', updatedDate: null };

test('mức thuế: 0…100, tối đa 3 chữ số thập phân; ô trống để «bắt buộc» lo (R-09-05-3)', () => {
  for (const ok of [0, 3.5, 8, 8.123, 100, '10', null, undefined, '']) assert.equal(U.isTaxRateInvalid(ok), false, String(ok));
  for (const bad of [-1, -0.001, 100.001, 100.5, 8.1234, 0.0001, 'abc', Number.NaN]) assert.equal(U.isTaxRateInvalid(bad), true, String(bad));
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
  assert.deepEqual(U.buildEditPayload(row, { taxRate: 10, taxRateType: 4 }, 'b'), { id: 4, taxRate: 8, taxRateType: 4, requestId: 'b' });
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
