// =============================================================================
// write-outcome.test.mjs — BẢNG CHÂN TRỊ phân loại kết cục lệnh ghi của CHÍN module (A-238, K3-5): mọi mã × có / không ô lỗi × ok / không ok.
// Bảng được chụp từ mã TRƯỚC khi gộp vào `features/shared/write-command.util.ts` và giữ nguyên. Mỗi dòng: `base` = kết quả của một mã lạ, `codes` = chỉ các mã cho kết quả KHÁC `base`.
//   Thứ tự bốn ô: ok không ô · ok có ô · lỗi không ô · lỗi có ô (Kiểm kê: thêm bốn ô cùng thứ tự khi có lỗi dòng; Đóng ngày: ok · ok trùng · lỗi · lỗi trùng).
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { join } from 'node:path';
import { APP, loadTs } from './_ts-loader.mjs';

const CODES = [
  '', 'OK', 'ERR-DUP', 'ERR-STATE', 'ERR-BUSY', 'ERR-DAY', 'ERR-INPUT', 'ERR-LIMIT', 'ERR-ROOM', 'ROOM_OUT_OF_SET', 'CELL_NOT_BOOKABLE', 'MANUAL_PRICE_FORBIDDEN', 'GATE_BLOCKED', 'WRITE_FAILED', 'COMPLAINT_DUPLICATE',
  'WARN_DUP_PAYMENTREF', 'CA_CHUA_MO', 'CA_CHO_DUYET', 'REFUND_CAP', 'RECEIVABLE_CAP', 'COMPENSATION_CAP', 'MAX_PAGE_IN_USE', 'DEBT_NEGATIVE_AFTER_CANCEL', 'RECEIVABLE_ALLOCATED', 'ADJUST_EXCEEDS', 'ADJUSTMENT_PAIR',
  'ALREADY_OPEN', 'SHARED_DRAWER_BUSY', 'SHIFT_DEFINITION_INACTIVE', 'PENDING_PAYOUT', 'RECOUNT_LIMIT', 'SAME_USER', 'OWN_SHIFT_BLOCKED', 'PENDING_CLOSE_BLOCKED', 'NOT_SHIFT_OWNER', 'TYPE_INVALID',
  'NO_SYSTEM_DATE', 'NOT_FOUND', 'COUNT_INVALID', 'SUBMIT_AFTER_DAY', 'APPROVE_AFTER_DAY', 'constructor', 'toString',
];
const UNKNOWN = 'MA_LA';
const STUBS = { '@core/utils/money.util': 'export const formatMoneyVi = (v: unknown) => String(v);' };

const MODULES = ['complaint', 'folio', 'night-audit', 'partner-receipt', 'reservation', 'room-plan', 'shift', 'shift-cash-movement', 'stock-count'];

/** Kết quả của một module cho một mã. */
function row(name, fn, code) {
  if (name === 'night-audit') return [[true, false], [true, true], [false, false], [false, true]].map(([ok, duplicate]) => fn({ ok, code, duplicate })).join(' ');
  const four = (...more) => [[true, ''], [true, 'x'], [false, ''], [false, 'x']].map(([ok, field]) => fn(ok, code, field, ...more));
  return (name === 'stock-count' ? [...four(false), ...four(true)] : four()).join(' ');
}

const EXPECTED = {
  'complaint': {
    base: 'ok ok blocked field',
    codes: {
      '': 'ok ok other field',
      'ERR-DUP': 'dup dup blocked field',
      'ERR-STATE': 'ok ok state state',
      'ERR-BUSY': 'ok ok busy busy',
      'ERR-DAY': 'ok ok day day',
      'COMPLAINT_DUPLICATE': 'ok ok duplicateWarning duplicateWarning',
    },
  },
  'folio': {
    base: 'ok ok blocked field',
    codes: {
      '': 'ok ok other field',
      'ERR-DUP': 'dup dup blocked field',
      'ERR-STATE': 'ok ok state state',
      'ERR-BUSY': 'ok ok busy busy',
      'ERR-DAY': 'ok ok day day',
      'WARN_DUP_PAYMENTREF': 'ok ok dupRef dupRef',
    },
  },
  'night-audit': {
    base: 'ok dup rejected rejected',
    codes: {
      'ERR-STATE': 'ok dup state state',
      'ERR-BUSY': 'ok dup busy busy',
      'ERR-DAY': 'ok dup day day',
      'GATE_BLOCKED': 'ok dup blocked blocked',
      'WRITE_FAILED': 'ok dup failed failed',
    },
  },
  'partner-receipt': {
    base: 'ok ok blocked field',
    codes: {
      '': 'ok ok other field',
      'ERR-DUP': 'dup dup blocked field',
      'ERR-STATE': 'ok ok state state',
      'ERR-BUSY': 'ok ok busy busy',
      'ERR-DAY': 'ok ok day day',
      'WARN_DUP_PAYMENTREF': 'ok ok dupRef dupRef',
    },
  },
  'reservation': {
    base: 'ok ok blocked field',
    codes: {
      '': 'ok ok other field',
      'ERR-DUP': 'dup dup blocked field',
      'ERR-STATE': 'ok ok state state',
      'ERR-BUSY': 'ok ok busy busy',
      'ERR-DAY': 'ok ok day day',
      'ERR-ROOM': 'ok ok room room',
    },
  },
  'room-plan': {
    base: 'ok ok blocked field',
    codes: {
      '': 'ok ok other field',
      'ERR-DUP': 'dup dup blocked field',
      'ERR-BUSY': 'ok ok busy busy',
      'ERR-ROOM': 'ok ok room room',
      'ROOM_OUT_OF_SET': 'ok ok room room',
      'CELL_NOT_BOOKABLE': 'ok ok room room',
      'MANUAL_PRICE_FORBIDDEN': 'ok ok manualForbidden manualForbidden',
    },
  },
  'shift': {
    base: 'ok ok blocked field',
    codes: {
      '': 'ok ok other field',
      'ERR-DUP': 'dup dup blocked field',
      'ERR-STATE': 'ok ok state state',
      'ERR-BUSY': 'ok ok busy busy',
    },
  },
  'shift-cash-movement': {
    base: 'ok ok blocked field',
    codes: {
      '': 'ok ok other field',
      'ERR-DUP': 'dup dup blocked field',
      'ERR-STATE': 'ok ok state state',
      'ERR-BUSY': 'ok ok busy busy',
    },
  },
  'stock-count': {
    base: 'ok ok error field ok ok lines lines',
    codes: {
      'ERR-DUP': 'dup dup error field dup dup lines lines',
      'ERR-STATE': 'ok ok state state ok ok state state',
      'ERR-BUSY': 'ok ok busy busy ok ok busy busy',
      'ERR-DAY': 'ok ok day day ok ok day day',
      'ERR-INPUT': 'ok ok day day ok ok day day',
    },
  },
};

const mods = {};
const cleanups = [];
before(async () => {
  for (const name of MODULES) {
    const m = await loadTs(join(APP, 'features', 'main', name, `${name}.util.ts`), { stubs: STUBS });
    mods[name] = m.mod;
    cleanups.push(m.cleanup);
  }
});
after(() => cleanups.forEach((c) => c()));

for (const name of MODULES) {
  test(`kết cục lệnh ghi — ${name}: đúng bảng chân trị`, () => {
    const want = EXPECTED[name];
    for (const code of [...CODES, UNKNOWN]) {
      const expected = Object.prototype.hasOwnProperty.call(want.codes, code) ? want.codes[code] : want.base;
      assert.equal(row(name, mods[name].outcomeKind, code), expected, `${name} · mã «${code}»`);
    }
  });
}
