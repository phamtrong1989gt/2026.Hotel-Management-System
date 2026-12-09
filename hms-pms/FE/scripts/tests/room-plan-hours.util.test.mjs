// =============================================================================
// room-plan-hours.util.test.mjs — hàm THUẦN của thang GIỜ trong Lịch phòng (bản mẫu, dev góp ý #11): vị trí thanh theo giờ thật (`barGeometry`, % bề rộng khung, cắt ở mép khoảng xem)
//   và phát hiện ĐÈ GIỜ (`findTimeOverlaps`: cặp liền kề cùng phòng, trả đơn trước > nhận đơn sau; sát giờ KHÔNG đè; chỉ Đã đặt / Đang ở).
//   Năm ca mẫu: chuẩn · sát giờ · đè giờ · ba đơn theo giờ trong một ngày · bắt đầu trước khoảng xem — cộng cắt mép phải, ngoài khoảng, dữ liệu xấu, thước giờ.
//   Chạy: `node --test scripts/tests/room-plan-hours.util.test.mjs`.
//   Hàm nằm ở `features/main/room-plan/parts/` (chuyển từ bản mẫu 2026-12-06; `check:unit` quét tệp này).
// =============================================================================

import test, { after } from 'node:test';
import assert from 'node:assert/strict';
import { join } from 'node:path';
import { APP, loadTs } from './_ts-loader.mjs';

const HERE = join(APP, 'features', 'main', 'room-plan', 'parts');
const { mod, cleanup } = await loadTs(join(HERE, 'room-plan-hours.util.ts'));
after(cleanup);

const FROM = '2026-12-01';   // khung 7 ngày: 12-01 00:00 → 12-08 00:00
const N = 7;
let seq = 0;
const bar = (inAt, outAt, over = {}) => ({
  reservationRoomId: ++seq, reservationId: 10, status: 1, rentalType: 0, checkInTime: `${inAt}:00`, checkOutTime: `${outAt}:00`, bookingReference: `BK-${seq}`,
  onlineCode: null, bookingName: null, ordererFullName: 'A', ordererPhone: '090', partnerName: null, colorVisitors: null, needsReassign: false, ...over,
});
const near = (actual, expected, msg) => assert.ok(Math.abs(actual - expected) < 1e-6, `${msg ?? ''} ${actual} ≠ ${expected}`);

test('Ca CHUẨN: nhận 14:00 ngày 1, trả 12:00 ngày 3 ⇒ trái 14/24 ngày, rộng 1 ngày 22 giờ (theo % của 7 ngày)', () => {
  const g = mod.barGeometry(bar('2026-12-01T14:00', '2026-12-03T12:00'), FROM, N);
  near(g.left, (14 / 24 / N) * 100, 'left');
  near(g.width, ((2.5 - 14 / 24) / N) * 100, 'width');
  assert.equal(g.startsBefore, false);
  assert.equal(g.endsAfter, false);
});

test('Ca SÁT GIỜ: trả 12:00 == nhận 12:00 của đơn sau ⇒ KHÔNG đè (hai thanh chạm nhau)', () => {
  const a = bar('2026-12-01T14:00', '2026-12-03T12:00');
  const b = bar('2026-12-03T12:00', '2026-12-05T12:00');
  assert.deepEqual(mod.findTimeOverlaps([a, b]), []);
  const ga = mod.barGeometry(a, FROM, N);
  const gb = mod.barGeometry(b, FROM, N);
  near(ga.left + ga.width, gb.left, 'đầu thanh sau = cuối thanh trước');
});

test('Ca ĐÈ GIỜ: trả 15:00 > nhận 14:00 ⇒ một cặp đè 60 phút, đoạn đè từ giờ nhận của đơn sau tới giờ trả của đơn trước', () => {
  const a = bar('2026-12-01T14:00', '2026-12-03T15:00');
  const b = bar('2026-12-03T14:00', '2026-12-05T12:00');
  const out = mod.findTimeOverlaps([b, a]);               // thứ tự vào bất kỳ — hàm tự sắp theo giờ nhận
  assert.equal(out.length, 1);
  assert.equal(out[0].first, a);
  assert.equal(out[0].second, b);
  assert.equal(out[0].minutes, 60);
  assert.equal(out[0].from, '2026-12-03T14:00');
  assert.equal(out[0].to, '2026-12-03T15:00');
});

test('Ca BA ĐƠN THEO GIỜ trong một ngày (08–11, 13–16, 19–22): không đè, ba thanh nằm trong cùng ngày', () => {
  const bars = [
    bar('2026-12-01T08:00', '2026-12-01T11:00', { rentalType: 1 }),
    bar('2026-12-01T13:00', '2026-12-01T16:00', { rentalType: 1 }),
    bar('2026-12-01T19:00', '2026-12-01T22:00', { rentalType: 1 }),
  ];
  assert.deepEqual(mod.findTimeOverlaps(bars), []);
  const g = bars.map((x) => mod.barGeometry(x, FROM, N));
  near(g[0].left, (8 / 24 / N) * 100);
  near(g[0].width, (3 / 24 / N) * 100);
  near(g[2].left, (19 / 24 / N) * 100);
  assert.ok(g[0].left + g[0].width < g[1].left && g[1].left + g[1].width < g[2].left, 'ba thanh nối tiếp, không chồng');
  assert.ok(g.every((x) => x.left + x.width < 100 / N), 'cả ba nằm trong ngày đầu');
});

test('Ca BẮT ĐẦU TRƯỚC khoảng xem: cắt ở mép trái (left = 0) và đánh dấu startsBefore; kết thúc đúng giờ trả', () => {
  const g = mod.barGeometry(bar('2026-11-28T14:00', '2026-12-02T12:00'), FROM, N);
  assert.equal(g.left, 0);
  near(g.width, (1.5 / N) * 100, 'width = 1,5 ngày');
  assert.equal(g.startsBefore, true);
  assert.equal(g.endsAfter, false);
  assert.ok(g.start < 0);
});

test('Cắt ở mép PHẢI: trả sau khoảng xem ⇒ thanh tới 100%, endsAfter; hoàn toàn ngoài khoảng ⇒ null', () => {
  const g = mod.barGeometry(bar('2026-12-06T14:00', '2026-12-10T12:00'), FROM, N);
  near(g.left, ((5 + 14 / 24) / N) * 100);
  near(g.left + g.width, 100, 'tới mép phải');
  assert.equal(g.endsAfter, true);
  assert.equal(g.startsBefore, false);
  assert.equal(mod.barGeometry(bar('2026-12-08T14:00', '2026-12-09T12:00'), FROM, N), null);
  assert.equal(mod.barGeometry(bar('2026-11-20T14:00', '2026-11-30T12:00'), FROM, N), null);
  assert.equal(mod.barGeometry(bar('2026-12-01T14:00', '2026-12-02T12:00'), FROM, 0), null);
});

test('Dữ liệu xấu (trả ≤ nhận) ⇒ kéo dài 1 giờ để vẫn thấy thanh', () => {
  const g = mod.barGeometry(bar('2026-12-02T10:00', '2026-12-02T10:00'), FROM, N);
  near(g.width, (1 / 24 / N) * 100);
});

test('Đè giờ chỉ xét Đã đặt (1) và Đang ở (3): Đã trả / huỷ không tính; đè LIỀN KỀ theo giờ nhận', () => {
  const a = bar('2026-12-01T14:00', '2026-12-03T15:00', { status: 3 });
  const done = bar('2026-12-03T10:00', '2026-12-03T16:00', { status: 4 });
  const cancelled = bar('2026-12-03T10:00', '2026-12-03T16:00', { status: 5 });
  const b = bar('2026-12-03T14:00', '2026-12-05T12:00', { status: 1 });
  assert.deepEqual(mod.findTimeOverlaps([a, done]), []);
  assert.deepEqual(mod.findTimeOverlaps([a, cancelled]), []);
  assert.equal(mod.findTimeOverlaps([a, done, cancelled, b]).length, 1);
  // ba đơn chồng liên tiếp ⇒ hai cặp liền kề (A–B, B–C)
  const c = bar('2026-12-05T11:00', '2026-12-06T12:00');
  assert.equal(mod.findTimeOverlaps([a, b, c]).length, 2);
});

test('hourViewOf: thanh đã cắt + cờ overlap + chữ giờ; khoá phòng tính theo ngày nguyên; đoạn đè nằm trong khoảng xem', () => {
  const a = bar('2026-12-01T14:00', '2026-12-03T15:00');
  const b = bar('2026-12-03T14:00', '2026-12-05T12:00');
  const alone = bar('2026-12-06T08:00', '2026-12-06T09:00', { rentalType: 1 });
  const room = { bars: [b, a, alone], blockSpans: [{ blockId: 7, type: 2, reason: 'x', startDate: '2026-12-02', effectiveFrom: '2026-12-02', effectiveTo: '2026-12-04', isOverdue: false }] };
  const v = mod.hourViewOf(room, FROM, N);
  assert.deepEqual(v.bars.map((x) => x.bar), [a, b, alone]);                // sắp theo giờ nhận
  assert.deepEqual(v.bars.map((x) => x.overlap), [true, true, false]);
  assert.equal(v.bars[0].wide, true);
  assert.equal(v.bars[2].wide, false);                                      // 1 giờ: không đủ rộng để ghi giờ
  assert.equal(v.bars[0].timeText, '14:00 → 03/12 15:00');
  assert.equal(v.bars[2].timeText, '08:00 → 09:00');
  assert.equal(v.overlaps.length, 1);
  near(v.overlaps[0].left, ((2 + 14 / 24) / N) * 100);
  near(v.overlaps[0].width, (1 / 24 / N) * 100);
  assert.equal(v.blocks.length, 1);
  near(v.blocks[0].left, (1 / N) * 100);
  near(v.blocks[0].width, (2 / N) * 100);
});

test('overlapsInRange: chỉ đếm cặp đè có đoạn đè chạm khoảng xem', () => {
  const a = bar('2026-12-01T14:00', '2026-12-03T15:00');
  const b = bar('2026-12-03T14:00', '2026-12-05T12:00');
  assert.equal(mod.overlapsInRange([a, b], FROM, N).length, 1);
  assert.equal(mod.overlapsInRange([a, b], '2026-12-10', N).length, 0);
});

test('Thước giờ: 6 · 12 · 18 của mỗi ngày theo % khung; pastDayCount đếm ngày trước ngày hệ thống', () => {
  const t = mod.rulerTicks(2);
  assert.equal(t.length, 6);
  near(t[0].left, (6 / 24 / 2) * 100);
  assert.equal(t[0].label, '6');
  near(t[5].left, ((1 + 18 / 24) / 2) * 100);
  assert.deepEqual(mod.rulerTicks(0), []);
  const days = ['2026-11-30', '2026-12-01', '2026-12-02'];
  assert.equal(mod.pastDayCount(days, '2026-12-01'), 1);
  assert.equal(mod.pastDayCount(days, null), 0);
  assert.equal(mod.pastDayCount(days, '2026-12-09'), 3);
});

// ── Chọn giờ để tạo đơn (R-05-01-53, dev 2026-12-08) ────────────────────────

test('stampOfHour: giờ thứ n tính từ 00:00 ngày đầu, qua tháng / năm vẫn đúng', () => {
  assert.equal(mod.stampOfHour(FROM, 14), '2026-12-01T14:00');
  assert.equal(mod.stampOfHour(FROM, 24), '2026-12-02T00:00');
  assert.equal(mod.stampOfHour('2026-12-31', 30), '2027-01-01T06:00');
});

test('hourAtRatio: bám XUỐNG giờ tròn, kẹp trong khung', () => {
  assert.equal(mod.hourAtRatio(0, N), 0);
  assert.equal(mod.hourAtRatio(14.9 / (N * 24), N), 14);
  assert.equal(mod.hourAtRatio(-0.2, N), 0);
  assert.equal(mod.hourAtRatio(1.4, N), N * 24 - 1);
});

test('busyHours: thanh đơn theo giờ thật; khoá phòng trọn ngày (chưa kết thúc ⇒ hết khung)', () => {
  const room = { bars: [bar('2026-12-01T14:00', '2026-12-02T12:30')], blockSpans: [{ blockId: 1, effectiveFrom: '2026-12-05T00:00:00', effectiveTo: null }] };
  assert.deepEqual(mod.busyHours(room, FROM, N), [{ from: 14, to: 36.5 }, { from: 96, to: 168 }]);
});

test('hourExtent: dừng trước giờ bị giữ (giờ lẻ làm tròn vào trong), quá khứ kẹp im lặng, bắt đầu trên giờ bị giữ ⇒ null', () => {
  const busy = [{ from: 14, to: 36.5 }];
  assert.deepEqual(mod.hourExtent(8, 11, [], 0, 168), { from: 8, to: 12, stoppedAt: null });
  assert.deepEqual(mod.hourExtent(11, 8, [], 0, 168), { from: 8, to: 12, stoppedAt: null });
  assert.deepEqual(mod.hourExtent(10, 20, busy, 0, 168), { from: 10, to: 14, stoppedAt: 14 });
  assert.deepEqual(mod.hourExtent(40, 30, busy, 0, 168), { from: 37, to: 41, stoppedAt: 37 });
  assert.deepEqual(mod.hourExtent(26, 20, [], 24, 168), { from: 24, to: 27, stoppedAt: null });
  assert.equal(mod.hourExtent(36, 40, busy, 0, 168), null, 'giờ 36 còn bị giữ tới 36:30');
  assert.equal(mod.hourExtent(20, 40, busy, 0, 168), null);
});

test('rentalTypeOfSpan: cùng ngày (kể cả kết thúc đúng 24:00) ⇒ Theo giờ; sang ngày khác ⇒ Theo ngày', () => {
  assert.equal(mod.rentalTypeOfSpan('2026-12-01T14:00', '2026-12-01T18:00'), 1);
  assert.equal(mod.rentalTypeOfSpan('2026-12-01T20:00', '2026-12-02T00:00'), 1);
  assert.equal(mod.rentalTypeOfSpan('2026-12-01T22:00', '2026-12-02T02:00'), 0);
});

test('stayFits: giữ giờ đã quét khi hợp loại thuê — Theo ngày cần ngày trả sau ngày nhận', () => {
  const sameDay = { checkIn: '2026-12-01T14:00', checkOut: '2026-12-01T18:00' };
  const nextDay = { checkIn: '2026-12-01T22:00', checkOut: '2026-12-02T02:00' };
  assert.equal(mod.stayFits(sameDay, 1), true);
  assert.equal(mod.stayFits(sameDay, 0), false);
  assert.equal(mod.stayFits(nextDay, 0), true);
  assert.equal(mod.stayFits(nextDay, 1), true);
});

test('hourPickView: vị trí theo % khung + nhãn giờ; sát mép phải thì nhãn lật sang trái', () => {
  const v = mod.hourPickView({ checkIn: '2026-12-01T14:00', checkOut: '2026-12-01T18:00' }, FROM, N);
  near(v.left, (14 / (N * 24)) * 100, 'left');
  near(v.width, (4 / (N * 24)) * 100, 'width');
  assert.equal(v.label, '14:00 → 18:00');
  assert.equal(v.flip, false);
  assert.equal(mod.hourPickView({ checkIn: '2026-12-07T20:00', checkOut: '2026-12-07T23:00' }, FROM, N).flip, true);
  assert.equal(mod.hourPickView({ checkIn: '2026-11-01T14:00', checkOut: '2026-11-01T18:00' }, FROM, N), null);
});
