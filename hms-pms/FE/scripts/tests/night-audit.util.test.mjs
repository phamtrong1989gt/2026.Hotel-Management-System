// =============================================================================
// night-audit.util.test.mjs — hàm THUẦN của hộp «Ngày hệ thống» (MOD-11 · F-11-01 M1; UI-11-01-2, R-11-01-15, 17): chọn thân hộp, nhãn khách sạn, chữ chênh lệch, ngưỡng cảnh báo.
//   Chạy: `npm run check:unit` hoặc `node --test scripts/tests/night-audit.util.test.mjs`. Đột biến thử trên BẢN SAO: đặt `NIGHT_AUDIT_DIR` trỏ tới bản sao thư mục module.
// =============================================================================

import test, { after } from 'node:test';
import assert from 'node:assert/strict';
import { join } from 'node:path';
import { APP, loadTs } from './_ts-loader.mjs';

const DIR = process.env.NIGHT_AUDIT_DIR || join(APP, 'features', 'main', 'night-audit');
const { mod, cleanup } = await loadTs(join(DIR, 'night-audit.util.ts'));
after(cleanup);

const dto = (over = {}) => ({ hotelId: 1, hotelCode: 'KS01', hotelName: 'Hải Đăng', hasBusinessDate: true, businessDate: '2026-11-14T00:00:00', clockDate: '2026-11-15T00:00:00', lagDays: 1, ...over });

test('thân hộp: lỗi khi phong bì không ok hoặc thiếu dữ liệu; chưa có ngày hệ thống là trạng thái rỗng, KHÔNG phải lỗi (R-11-01-17)', () => {
  assert.equal(mod.nightAuditViewState(false, dto()), 'error');
  assert.equal(mod.nightAuditViewState(true, null), 'error');
  assert.equal(mod.nightAuditViewState(true, dto({ hasBusinessDate: false, businessDate: null, lagDays: null })), 'empty');
  assert.equal(mod.nightAuditViewState(true, dto()), 'ready');
});

test('hàng Khách sạn: «Mã · Tên», phần trống bỏ cả dấu ngăn', () => {
  assert.equal(mod.nightAuditHotelLabel('KS01', 'Hải Đăng'), 'KS01 · Hải Đăng');
  assert.equal(mod.nightAuditHotelLabel('', 'Hải Đăng'), 'Hải Đăng');
  assert.equal(mod.nightAuditHotelLabel('KS01', null), 'KS01');
});

test('chữ chênh lệch: 0 = bằng; dương = trễ; âm = vượt với số DƯƠNG; không có giá trị ⇒ null', () => {
  assert.deepEqual(mod.nightAuditLagText(0), { key: 'night-audit.lagEqual' });
  assert.deepEqual(mod.nightAuditLagText(1), { key: 'night-audit.lagBehind', params: { n: 1 } });
  assert.deepEqual(mod.nightAuditLagText(-2), { key: 'night-audit.lagAhead', params: { n: 2 } });
  assert.equal(mod.nightAuditLagText(null), null);
});

test('ghi chú cảnh báo: trễ từ 2 ngày hoặc vượt ngày đồng hồ; 0 và 1 ngày KHÔNG cảnh báo (UI-11-01-2)', () => {
  assert.equal(mod.nightAuditLagWarning(0), null);
  assert.equal(mod.nightAuditLagWarning(1), null);
  assert.deepEqual(mod.nightAuditLagWarning(2), { key: 'night-audit.warnBehind', params: { n: 2 } });
  assert.deepEqual(mod.nightAuditLagWarning(-1), { key: 'night-audit.warnAhead', params: { n: 1 } });
  assert.equal(mod.nightAuditLagWarning(undefined), null);
});
