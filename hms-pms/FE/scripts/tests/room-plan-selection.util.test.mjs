// =============================================================================
// room-plan-selection.util.test.mjs — hàm THUẦN chọn NGÀY TRỐNG của Lịch phòng (bản mẫu, dev góp ý #9): bấm tích / bỏ tích, kéo đoạn dừng ở thanh đơn, Shift+bấm đoạn,
//   «liền nhau» / «có khoảng hở» (điều kiện Tạo đơn), nhiều phòng, giới hạn số phòng một đơn (CF-10), nhận / trả của từng phòng, dấu ô lúc kéo.
//   Chạy: `node --test scripts/tests/room-plan-selection.util.test.mjs`.
//   Hàm nằm ở `features/main/room-plan/parts/` (chuyển từ bản mẫu 2026-12-06; `check:unit` quét tệp này).
// =============================================================================

import test, { after } from 'node:test';
import assert from 'node:assert/strict';
import { join } from 'node:path';
import { APP, loadTs } from './_ts-loader.mjs';

const HERE = join(APP, 'features', 'main', 'room-plan', 'parts');
const { mod, cleanup } = await loadTs(join(HERE, 'room-plan-selection.util.ts'));
after(cleanup);

const DAYS = ['2026-12-01', '2026-12-02', '2026-12-03', '2026-12-04', '2026-12-05', '2026-12-06', '2026-12-07', '2026-12-08'];
const SYS = '2026-12-01';
const bar = (from, to, over = {}) => ({
  reservationRoomId: 1, reservationId: 10, status: 1, rentalType: 0, checkInTime: `${from}T14:00:00`, checkOutTime: `${to}T12:00:00`, bookingReference: 'BK-1',
  onlineCode: null, bookingName: null, ordererFullName: 'A', ordererPhone: '090', partnerName: null, colorVisitors: null, needsReassign: false, ...over,
});
const room = (over = {}) => ({ id: 1, code: '101', bars: [], blockSpans: [], outOfSetReason: null, ...over });
const canOf = (r) => mod.canPickFor(r, DAYS, SYS);
const daysOf = (sel, id) => [...mod.picksOf(sel, id)];

test('Bấm ô trống = tích; bấm lại = bỏ tích (không còn «chờ ô cuối»); bỏ hết ⇒ lựa chọn null', () => {
  let r = mod.togglePick(null, 1, 2, true, 5);
  assert.deepEqual(daysOf(r.selection, 1), [2]);
  r = mod.togglePick(r.selection, 1, 4, true, 5);
  assert.deepEqual(daysOf(r.selection, 1), [2, 4]);
  r = mod.togglePick(r.selection, 1, 2, true, 5);
  assert.deepEqual(daysOf(r.selection, 1), [4]);
  r = mod.togglePick(r.selection, 1, 4, true, 5);
  assert.equal(r.selection, null);
  assert.equal(r.error, null);
});

test('Ô không đặt được ⇒ giữ nguyên + lỗi notBookable; ô đã tích vẫn bỏ tích được', () => {
  const r = mod.togglePick(null, 1, 2, false, 5);
  assert.equal(r.selection, null);
  assert.equal(r.error, 'notBookable');
});

test('Kéo (extentBetween) đi cả hai chiều và DỪNG TRƯỚC thanh đơn — không nhảy qua thanh', () => {
  // Phòng có thanh phủ ngày 12-04 và 12-05 (nhận 12-04, trả 12-06).
  const r = room({ bars: [bar('2026-12-04', '2026-12-06')] });
  const can = canOf(r);
  assert.deepEqual(can(2), true);
  assert.deepEqual(can(3), false);
  const right = mod.extentBetween(1, 6, can);
  assert.deepEqual(right.days, [1, 2]);
  assert.equal(right.stoppedAt, 3);
  const free = mod.extentBetween(0, 2, can);
  assert.deepEqual(free.days, [0, 1, 2]);
  assert.equal(free.stoppedAt, null);
  const left = mod.extentBetween(7, 2, can);          // từ phải sang trái: 7, 6, 5 trống rồi gặp ô 4 (thanh đơn) ⇒ dừng
  assert.deepEqual(left.days, [7, 6, 5]);
  assert.equal(left.stoppedAt, 4);
  assert.deepEqual(mod.extentBetween(3, 6, can).days, []); // ô gốc là thanh ⇒ rỗng
});

test('Kéo 4 ngày trống liền nhau ⇒ thêm đoạn; quá khứ bị chặn (ô trước ngày hệ thống không chọn được)', () => {
  const r = room();
  const ext = mod.extentBetween(2, 5, canOf(r));
  assert.deepEqual(ext.days, [2, 3, 4, 5]);
  const sel = mod.addPicks(null, 1, ext.days, 5).selection;
  assert.deepEqual(daysOf(sel, 1), [2, 3, 4, 5]);
  const past = mod.canPickFor(r, DAYS, '2026-12-03');
  assert.equal(past(1), false);
  assert.equal(past(2), true);
  assert.deepEqual(mod.extentBetween(4, 0, past).days, [4, 3, 2]);
});

test('Phòng ngoài tập cho thuê không chọn được (R-05-04-36)', () => {
  const can = canOf(room({ outOfSetReason: 2 }));
  assert.equal(can(3), false);
});

test('Shift+bấm: chọn đoạn từ ô đã tích GẦN NHẤT của cùng phòng; dừng trước thanh đơn và báo ô chặn', () => {
  const r = room({ bars: [bar('2026-12-05', '2026-12-07')] });          // phủ 12-05, 12-06 (chỉ số 4, 5)
  const can = canOf(r);
  const base = mod.togglePick(null, 1, 1, true, 5).selection;           // tích ngày 02
  const ok = mod.shiftPick(base, 1, 3, can, 5);                         // Shift+bấm ngày 04 ⇒ 02..04
  assert.deepEqual(daysOf(ok.selection, 1), [1, 2, 3]);
  assert.equal(ok.stoppedAt, null);
  const stop = mod.shiftPick(base, 1, 6, can, 5);                       // Shift+bấm ngày 07: ô 4, 5 là thanh ⇒ dừng
  assert.deepEqual(daysOf(stop.selection, 1), [1, 2, 3]);
  assert.equal(stop.stoppedAt, 4);
  const first = mod.shiftPick(null, 1, 2, can, 5);                      // chưa tích ô nào ⇒ như bấm thường
  assert.deepEqual(daysOf(first.selection, 1), [2]);
  const again = mod.shiftPick(first.selection, 1, 2, can, 5);           // Shift+bấm đúng ô đã tích ⇒ bỏ tích
  assert.equal(again.selection, null);
});

test('Shift+bấm lấy ô đã tích gần nhất của CHÍNH phòng đó, không phải phòng khác', () => {
  let sel = mod.togglePick(null, 1, 0, true, 5).selection;
  sel = mod.togglePick(sel, 2, 6, true, 5).selection;
  const can = () => true;
  const r = mod.shiftPick(sel, 2, 4, can, 5);                           // phòng 2 có ô 6 ⇒ đoạn 4..6, phòng 1 không đổi
  assert.deepEqual(daysOf(r.selection, 2), [4, 5, 6]);
  assert.deepEqual(daysOf(r.selection, 1), [0]);
  assert.equal(mod.nearestPicked(sel, 2, 3), 6);
  assert.equal(mod.nearestPicked(sel, 3, 3), null);
});

test('Liền nhau / có khoảng hở: Tạo đơn chỉ khi MỖI phòng một đoạn liền', () => {
  const contiguous = mod.addPicks(null, 1, [2, 3, 4], 5).selection;
  assert.equal(mod.canCreate(contiguous), true);
  assert.deepEqual(mod.runsOf([4, 2, 3]), [{ from: 2, to: 4 }]);
  const gap = mod.addPicks(contiguous, 1, [6], 5).selection;            // thêm ô 6 ⇒ 2..4 và 6
  assert.equal(mod.canCreate(gap), false);
  assert.deepEqual(mod.runsOf(mod.picksOf(gap, 1)), [{ from: 2, to: 4 }, { from: 6, to: 6 }]);
  const sum = mod.summarize(gap);
  assert.equal(sum.gaps.length, 1);
  assert.equal(sum.gaps[0].roomId, 1);
  assert.equal(mod.canCreate(null), false);
  // lấp ô giữa ⇒ liền lại
  assert.equal(mod.canCreate(mod.addPicks(gap, 1, [5], 5).selection), true);
});

test('Nhiều phòng: thêm phòng bằng bấm / kéo ô phòng khác; tóm tắt đoạn chung khi mọi phòng cùng một đoạn', () => {
  let sel = mod.addPicks(null, 1, [2, 3], 5).selection;
  sel = mod.addPicks(sel, 2, [2, 3], 5).selection;
  let s = mod.summarize(sel);
  assert.equal(s.rooms, 2);
  assert.equal(s.nights, 4);
  assert.deepEqual(s.common, { from: 2, to: 3 });
  sel = mod.addPicks(sel, 3, [3, 4], 5).selection;                      // phòng 3 khác đoạn ⇒ không còn đoạn chung (mỗi phòng vẫn liền ⇒ canCreate true; TẠO ĐƠN thì chặn — xem createBlock)
  s = mod.summarize(sel);
  assert.equal(s.common, null);
  assert.equal(mod.canCreate(sel), true);
  assert.deepEqual(sel.picks.map((p) => p.roomId), [1, 2, 3]);          // thứ tự tích đầu tiên
});

test('Giới hạn số phòng một đơn (CF-10): phòng mới vượt giới hạn ⇒ roomLimit, giữ nguyên; phòng đã có vẫn thêm ngày được', () => {
  let sel = null;
  for (const id of [1, 2, 3]) sel = mod.togglePick(sel, id, 2, true, 3).selection;
  const over = mod.togglePick(sel, 4, 2, true, 3);
  assert.equal(over.error, 'roomLimit');
  assert.equal(over.selection, sel);
  const dragOver = mod.addPicks(sel, 4, [2, 3], 3);
  assert.equal(dragOver.error, 'roomLimit');
  const more = mod.togglePick(sel, 2, 3, true, 3);
  assert.equal(more.error, null);
  assert.deepEqual(daysOf(more.selection, 2), [2, 3]);
});

test('Kéo BỎ tích (removePicks): bỏ cả đoạn; phòng hết ngày rời lựa chọn; hết phòng ⇒ null', () => {
  let sel = mod.addPicks(null, 1, [1, 2, 3, 4], 5).selection;
  sel = mod.addPicks(sel, 2, [1], 5).selection;
  sel = mod.removePicks(sel, 1, [2, 3]);
  assert.deepEqual(daysOf(sel, 1), [1, 4]);
  sel = mod.removePicks(sel, 1, [1, 4]);
  assert.deepEqual(sel.picks.map((p) => p.roomId), [2]);
  assert.equal(mod.removePicks(sel, 2, [1]), null);
});

test('Nhận / trả của từng phòng: nhận = ngày đầu, trả = ngày SAU ngày cuối (mỗi ô một đêm); ngày rời nhau ⇒ null', () => {
  const stay = mod.stayOfPick({ roomId: 1, days: [2, 3, 4] }, DAYS);
  assert.deepEqual(stay, { checkIn: '2026-12-03', checkOut: '2026-12-06', nights: 3 });
  assert.deepEqual(mod.stayOfPick({ roomId: 1, days: [7] }, DAYS), { checkIn: '2026-12-08', checkOut: '2026-12-09', nights: 1 });
  assert.equal(mod.stayOfPick({ roomId: 1, days: [2, 4] }, DAYS), null);
  assert.equal(mod.stayOfPick({ roomId: 1, days: [] }, DAYS), null);
});

test('Dấu ô lúc kéo (marksOf): đã tích / sẽ thêm / sẽ bỏ, chỉ ở phòng đang kéo', () => {
  const sel = mod.addPicks(null, 1, [1, 2], 5).selection;
  const add = { roomId: 1, days: [2, 3, 4], mode: 'add' };
  assert.deepEqual(mod.marksOf(sel, add, 1, 6), ['', 'on', 'on', 'drag', 'drag', '']);
  const remove = { roomId: 1, days: [1, 2, 3], mode: 'remove' };
  assert.deepEqual(mod.marksOf(sel, remove, 1, 6), ['', 'off', 'off', '', '', '']);
  assert.deepEqual(mod.marksOf(sel, add, 2, 3), ['', '', '']);          // phòng khác không bị ảnh hưởng
  assert.deepEqual(mod.marksOf(null, null, 1, 3), ['', '', '']);
});

test('createBlock (R-05-04-7): chưa chọn = empty; ngày rời = gap; các phòng KHÁC khoảng ngày = differ (một đơn chỉ một khoảng nhận / trả); cùng khoảng = tạo được', () => {
  assert.equal(mod.createBlock(null), 'empty');
  const one = mod.addPicks(null, 1, [2, 3], 5).selection;
  assert.equal(mod.createBlock(one), '');
  const same = mod.addPicks(one, 2, [2, 3], 5).selection;
  assert.equal(mod.createBlock(same), '', 'hai phòng cùng khoảng ⇒ tạo được');
  const differ = mod.addPicks(same, 3, [3, 4], 5).selection;
  assert.equal(mod.createBlock(differ), 'differ', 'phòng 3 khác khoảng ⇒ chặn');
  assert.equal(mod.canCreate(differ), true, 'canCreate chỉ xét tính liền của từng phòng');
  const gap = mod.addPicks(one, 1, [6], 5).selection;
  assert.equal(mod.createBlock(gap), 'gap');
  assert.equal(mod.createBlock(mod.removePicks(differ, 3, [3, 4])), '', 'bỏ phòng lệch ⇒ hết chặn');
});
