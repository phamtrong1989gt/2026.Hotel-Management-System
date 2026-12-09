// =============================================================================
// room-plan-bar-tip.util.test.mjs — bộ tooltip thanh đơn (ui-review R-13): đúng 8 mục theo F-05-01 R-05-01-30, đúng thứ tự, mục trống = «---», người đặt kèm điện thoại.
//   Chạy: `node --test scripts/tests/room-plan-bar-tip.util.test.mjs`.
// =============================================================================

import test, { after } from 'node:test';
import assert from 'node:assert/strict';
import { join } from 'node:path';
import { APP, loadTs } from './_ts-loader.mjs';

const HERE = join(APP, 'features', 'main', 'room-plan', 'parts');
const { mod, cleanup } = await loadTs(join(HERE, 'room-plan-bar-tip.util.ts'));
after(cleanup);

const fmt = (iso) => iso.replace('T', ' ');
const bar = (extra = {}) => ({ bookingReference: 'BK-1', onlineCode: 'OTA-9', bookingName: 'Đoàn Hoa Sen', ordererFullName: 'Lê An', ordererPhone: '0900', partnerName: 'Agoda', checkInTime: '2026-12-01T14:00', checkOutTime: '2026-12-03T12:00', ...extra });

test('Đúng TÁM mục theo thứ tự spec (có Phòng, Mã Online, Nguồn khách hàng, Ngày đến / đi)', () => {
  const items = mod.barTipItems(bar(), '203', fmt);
  assert.deepEqual(items.map((i) => i.key), ['bookingReference', 'roomCode', 'onlineCode', 'bookingName', 'orderer', 'partnerName', 'arrive', 'leave']);
  assert.deepEqual(items.map((i) => i.value), ['BK-1', '203', 'OTA-9', 'Đoàn Hoa Sen', 'Lê An · 0900', 'Agoda', '2026-12-01 14:00', '2026-12-03 12:00']);
});

test('Mục trống hiện «---» (không bỏ mục): đơn lẻ không mã online / đoàn / đối tác / điện thoại', () => {
  const items = mod.barTipItems(bar({ onlineCode: null, bookingName: '', partnerName: undefined, ordererPhone: null }), undefined, fmt);
  assert.equal(items.length, 8);
  assert.deepEqual(items.map((i) => i.value), ['BK-1', '---', '---', '---', 'Lê An', '---', '2026-12-01 14:00', '2026-12-03 12:00']);
});

test('Người đặt trống nhưng có điện thoại ⇒ chỉ điện thoại; cả hai trống ⇒ «---»', () => {
  assert.equal(mod.barTipItems(bar({ ordererFullName: '' }), '1', fmt)[4].value, '0900');
  assert.equal(mod.barTipItems(bar({ ordererFullName: '', ordererPhone: '' }), '1', fmt)[4].value, '---');
});
