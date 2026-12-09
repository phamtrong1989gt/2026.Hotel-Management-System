// =============================================================================
// reservation-room-price.test.mjs — giá ƯỚC TÍNH của hộp Sửa phòng-đơn (M2, khối «Thay đổi khi lưu») sau decisions #97 (dev chốt 2026-12-04:
// «Giá LUÔN theo giá trong cấu hình biểu đồ giá, sửa tay thì tự đi mà sửa bằng tay»): đêm CŨ giữ giá đang lưu (lưới giá), đêm MỚI LUÔN theo bảng giá cho MỌI
// phòng-đơn kể cả giá tay (KHÔNG room.price), tổng = Σ; báo giá trả rõ đêm thiếu ⇒ lỗi «Chưa có giá …» trên CÙNG ô máy chủ gắn (Ngày trả / Ngày nhận khi kéo sớm).
//   (1) HÀM THUẦN room/reservation-room-price.util.ts · (2) NỐI DÂY room/reservation-room-form.component.ts + i18n.
//   Đột biến thử trên BẢN SAO: đặt `RESERVATION_FE_DIR` (thư mục module). Chạy: `node --test scripts/tests/reservation-room-price.test.mjs`.
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import { loadTs, APP } from './_ts-loader.mjs';

const DIR = process.env.RESERVATION_FE_DIR || join(APP, 'features', 'main', 'reservation');
const raw = (...p) => readFileSync(join(DIR, ...p), 'utf8');
const code = (s) => s.replace(/\/\*[\s\S]*?\*\//g, '').replace(/^\s*\/\/.*$/gm, '');
let u;
const cleanups = [];

before(async () => {
  const util = await loadTs(join(DIR, 'room', 'reservation-room-price.util.ts'));
  u = util.mod;
  cleanups.push(util.cleanup);
});
after(() => cleanups.forEach((c) => c?.()));

const D = (n) => `2026-12-${String(n).padStart(2, '0')}`;
const stored = [{ date: `${D(3)}T00:00:00`, price: 500_000 }, { date: `${D(4)}T00:00:00`, price: 600_000 }];   // phòng-đơn GIÁ TAY theo đêm (room.price = 0)

test('#97 gia hạn: đêm cũ giữ giá đang lưu, đêm thêm theo bảng giá, tổng = Σ (KHÔNG room.price)', () => {
  const e = u.roomStayEstimate([D(3), D(4), D(5), D(6)], [D(5), D(6)], stored, [{ date: D(5), price: 480_000 }, { date: `${D(6)}T00:00:00`, price: 490_000 }]);
  assert.deepEqual(e, { keptTotal: 1_100_000, addedTotal: 970_000, total: 2_070_000, missing: [] });
});

test('#97 rút / dịch khoảng: chỉ cộng đêm CÒN giữ; không đêm thêm ⇒ addedTotal 0', () => {
  assert.deepEqual(u.roomStayEstimate([D(3)], [], stored, null), { keptTotal: 500_000, addedTotal: 0, total: 500_000, missing: [] }, 'rút còn 1 đêm');
  const shifted = u.roomStayEstimate([D(4), D(5)], [D(5)], stored, [{ date: D(5), price: 480_000 }]);
  assert.equal(shifted.total, 1_080_000, 'đêm 4 giữ 600.000 + đêm 5 bảng giá 480.000');
});

test('#97 báo giá trả RÕ đêm thiếu ⇒ missing, addedTotal / total null; đêm báo giá CHƯA phủ ⇒ chưa biết, KHÔNG là thiếu', () => {
  const gap = u.roomStayEstimate([D(3), D(4), D(5), D(6)], [D(5), D(6)], stored, [{ date: D(5), price: 480_000 }, { date: D(6), price: null }]);
  assert.deepEqual(gap.missing, [D(6)]);
  assert.equal(gap.addedTotal, null);
  assert.equal(gap.total, null);
  const stale = u.roomStayEstimate([D(3), D(4), D(5), D(6)], [D(5), D(6)], stored, [{ date: D(5), price: 480_000 }]);
  assert.deepEqual(stale.missing, [], 'báo giá cũ chưa phủ đêm 6 ⇒ không báo lỗi oan');
  assert.equal(stale.addedTotal, null);
  assert.deepEqual(u.roomStayEstimate([D(3), D(4), D(5)], [D(5)], stored, null).missing, [], 'chưa có báo giá ⇒ không lỗi');
});

test('#97 giá 0 của bảng giá là GIÁ (không thiếu); lưới chưa nạp ⇒ keptTotal null', () => {
  assert.deepEqual(u.roomStayEstimate([D(5)], [D(5)], [], [{ date: D(5), price: 0 }]), { keptTotal: 0, addedTotal: 0, total: 0, missing: [] });
  const noGrid = u.roomStayEstimate([D(3), D(4), D(5)], [D(5)], null, [{ date: D(5), price: 480_000 }]);
  assert.equal(noGrid.keptTotal, null);
  assert.equal(noGrid.addedTotal, 480_000);
  assert.equal(noGrid.total, null);
});

test('#97 ô nhận lỗi «Chưa có giá …» = CÙNG luật máy chủ: đêm thiếu trước ngày nhận cũ ⇒ stayFrom, còn lại ⇒ stayTo, không thiếu ⇒ null', () => {
  assert.equal(u.missingPriceControl([], '2026-12-03T14:00'), null);
  assert.equal(u.missingPriceControl([D(6)], '2026-12-03T14:00'), 'stayTo');
  assert.equal(u.missingPriceControl([D(2)], '2026-12-03T14:00'), 'stayFrom');
  assert.equal(u.missingPriceControl([D(6), D(2)], '2026-12-03T14:00'), 'stayFrom', 'đêm thiếu ĐẦU TIÊN quyết định (như absent.Min() ở máy chủ)');
});

test('NỐI DÂY hộp Sửa phòng-đơn: báo giá cho MỌI phòng-đơn thuê ngày, ước tính qua util, lỗi trên ô ngày, không hiện room.price', () => {
  const ts = code(raw('room', 'reservation-room-form.component.ts'));
  assert.doesNotMatch(ts, /else if \(this\.room\?\.isDefaultPrice\)/, 'không còn chặn báo giá theo cờ giá tay');
  assert.match(ts, /else if \(this\.room && this\.room\.rentalType === RENTAL\.Day\)/);
  assert.doesNotMatch(ts, /impact\.manualPrice/, 'không hiện «giá tay của phòng» (room.price = 0 khi nhập theo đêm)');
  assert.match(ts, /roomStayEstimate\(stayNights\(r\.rentalType, s\.checkIn, s\.checkOut\), added, this\.nightPrices, this\.quote\?\.nights \?\? null\)/);
  assert.match(ts, /this\.nightPrices = row \? row\.cells\.map\(\(c\) => \(\{ date: String\(c\.date\)\.slice\(0, 10\), price: c\.price \}\)\) : null;/, 'giá đang lưu đọc từ lưới giá');
  assert.match(ts, /return this\.missingPriceIssue\('stayFrom'\);/);
  assert.match(ts, /name === 'stayTo' && this\.mode === 'edit' \? this\.missingPriceIssue\('stayTo'\)/);
  assert.match(ts, /missingPriceControl\(missing, this\.room \? String\(this\.room\.checkInTime\) : null\) !== control/);
  assert.match(ts, /if \(this\.mode === 'edit'\) this\.revalidateStay\(\);/, 'báo giá về ⇒ kiểm lại lỗi ô ngày');
  assert.match(ts, /impact\.total', \{ total: fmt\(est\.total\) \}/);
});

test('i18n vi / en: có câu lỗi + dòng tổng + đêm thiếu; bỏ khoá impact.manualPrice', () => {
  for (const lang of ['vi', 'en']) {
    const room = JSON.parse(raw('i18n', `${lang}.json`)).reservation.roomForm;
    assert.ok(room.err.tablePriceMissing?.includes('{{days}}'), `${lang} err.tablePriceMissing`);
    assert.ok(room.impact.tablePriceMissing?.includes('{{days}}'), `${lang} impact.tablePriceMissing`);
    assert.ok(room.impact.total?.includes('{{total}}'), `${lang} impact.total`);
    assert.equal(room.impact.manualPrice, undefined, `${lang} impact.manualPrice đã bỏ`);
  }
});
