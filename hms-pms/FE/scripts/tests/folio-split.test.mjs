// =============================================================================
// folio-split.test.mjs — canh LUẬT THUẦN của hộp «Chia cho các phòng» (folio.split.util.ts; F-08-05 R-08-05-27…36):
//   (1) phiếu nào chia được; (2) nơi nhận: bill còn nợ đứng trước, Folio đóng sổ và bill đang giữ phiếu không có mặt; (3) điền sẵn không vượt số tiền phiếu;
//   (4) tổng / phần ở lại / lỗi của bảng; (5) thân lệnh chỉ gửi ô có tiền kèm Folio / trang của phiếu lúc mở.
//   Chạy: `node --test scripts/tests/folio-split.test.mjs`.
// =============================================================================

import test, { before } from 'node:test';
import assert from 'node:assert/strict';
import { join } from 'node:path';
import { APP, loadTs } from './_ts-loader.mjs';

let u;
before(async () => { u = (await loadTs(join(APP, 'features', 'main', 'folio', 'folio.split.util.ts'))).mod; });

const row = (over = {}) => ({ id: 7, nature: 1, paymentKind: 1, total: -5_000_000, page: 1, isCancelled: false, referentType: null, postMode: 0, folioReservationRoomId: null, ...over });
const card = (folioKey, over = {}) => ({ folioKey, code: String(folioKey), roomCode: `10${folioKey}`, balance: 0, isClosed: false, ...over });
const bill = (folioKey, balance, page = 1) => ({ folioReservationRoomId: folioKey === 0 ? null : folioKey, page, balance });

test('chia được: phiếu thanh toán / đặt cọc còn hiệu lực và phần đã chia; không phải phí, hoàn tiền, công nợ, dòng huỷ, dòng điều chỉnh', () => {
  assert.equal(u.canSplit(row()), true);
  assert.equal(u.canSplit(row({ paymentKind: 0, referentType: 3, postMode: 2 })), true);
  for (const wrong of [{ nature: 0, paymentKind: null }, { paymentKind: 2, total: 10 }, { paymentKind: 3 }, { total: 100 }, { page: 100 }, { isCancelled: true }, { referentType: 2 }, { postMode: 1 }]) {
    assert.equal(u.canSplit(row(wrong)), false, JSON.stringify(wrong));
  }
});

test('nơi nhận: bill còn nợ đứng trước và được điền sẵn; Folio đóng sổ, bill đang giữ phiếu không có mặt', () => {
  const ctx = { rooms: [card(0), card(1), card(2), card(3), card(4, { isClosed: true })], bills: [bill(0, -5_000_000), bill(2, 1_800_000), bill(3, 1_200_000), bill(4, 900_000)] };
  const lines = u.splitLines(ctx, { folioKey: 0, page: 1 }, 5_000_000);
  assert.deepEqual(lines.map((l) => [l.folioKey, l.page, l.debt, l.amount]), [[2, 1, 1_800_000, 1_800_000], [3, 1, 1_200_000, 1_200_000], [1, 1, 0, null]]);
});

test('điền sẵn không vượt số tiền phiếu; phiếu ở phòng thì sổ quỹ chung vẫn nhận được; trang khác còn nợ của cùng Folio là một nơi nhận', () => {
  const ctx = { rooms: [card(0), card(1), card(2)], bills: [bill(1, -1_000_000), bill(1, 300_000, 2), bill(2, 900_000)] };
  const lines = u.splitLines(ctx, { folioKey: 1, page: 1 }, 1_000_000);
  assert.deepEqual(lines.map((l) => [l.folioKey, l.page, l.amount]), [[1, 2, 300_000], [2, 1, 700_000], [0, 1, null]]);
});

test('tổng chia, phần ở lại và lỗi của bảng', () => {
  const sum = (amounts) => u.splitSummary(amounts.map((amount) => ({ amount })), 100);
  assert.deepEqual(sum([60, null, 40]), { moved: 100, remain: 0, count: 2, issue: null });
  assert.deepEqual(sum([null, 0]), { moved: 0, remain: 100, count: 0, issue: 'none' });
  assert.equal(sum([60, 41]).issue, 'over');
  assert.equal(sum([-1]).issue, 'invalid');
  assert.equal(sum([10.5]).issue, 'invalid');
});

test('thân lệnh: chỉ ô có tiền, kèm Folio / trang của phiếu lúc mở (0 = sổ quỹ chung)', () => {
  const lines = [{ folioKey: 2, page: 1, amount: 60 }, { folioKey: 3, page: 1, amount: null }, { folioKey: 0, page: 2, amount: 0 }];
  assert.deepEqual(u.buildSplitPayload(row(), lines, 9, '2026-12-11T00:00:00', 'r1'), {
    reservationId: 9, transactionId: 7, parts: [{ folioKey: 2, page: 1, amount: 60 }], expectedFolioKey: 0, expectedPage: 1, expectedDate: '2026-12-11T00:00:00', requestId: 'r1',
  });
});
