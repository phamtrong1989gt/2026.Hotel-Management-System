// =============================================================================
// room-plan-detail.test.mjs — TEST HÀNH VI của hộp «Chi tiết phòng» (F-05-02 M2; bố cục dev duyệt 2026-12-09, ui-design.md mục 11): chạy LỚP THẬT của hộp và ba khối hiển thị
//   (xem `_rp-detail-harness.mjs`). Chạy: `npm run check:unit` hoặc `node --test scripts/tests/room-plan-detail.test.mjs`.
//   Giới hạn: không có DOM / CSS thật ⇒ chiều cao cố định, màu pill, bố cục hai cột trên trình duyệt KHÔNG được kiểm ở đây.
// =============================================================================

import test from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import { ReservationDetailComponent, detail, hkDialogClass, line, mountHk, openDetail, rxjs } from './_rp-detail-harness.mjs';
import { DIR, histories } from './_rp-harness.mjs';

const ok = (data) => rxjs.of({ status: true, data });
const occupied = (over = {}) => detail({ status: 1, displayStatus: 2, reservations: [line()], ...over });
const NO_RESERVATION = 'room-plan.detail.noReservation';

// ── 0 · 1 · 2 đơn ────────────────────────────────────────────────────────────

test('RPD-01 không đơn, không khoá: câu «không có đơn» (không để trống cột trái); đầu hộp đủ tiêu đề + pill; chân CHỈ «Đóng»', () => {
  const { w, view } = openDetail(detail());
  const v = view();
  assert.deepEqual(w.requests, [201]);
  assert.equal(v.cards.length, 0);
  assert.equal(v.empty.attrs.title, NO_RESERVATION);
  assert.equal(v.empty.attrs.description, 'room-plan.detail.noReservationHint');
  assert.equal(v.title, 'room-plan.detail.title {"code":"201","type":"Deluxe"}');
  assert.ok(v.chips.includes('room-plan.display.dirty'), 'pill trạng thái hiển thị ở đầu hộp');
  assert.ok(!v.chips.some((t) => t.includes('arrivalToday')));
  assert.equal(v.button.disabled, false);
  assert.deepEqual(v.footerButtons.map((b) => b.text), [['room-plan.close']]);
  assert.deepEqual(v.options.map((o) => o.value).slice(0, 3), ['Khu A', 'Tầng 2', 'Deluxe']);
  assert.ok(v.text.includes('Thay ga') && v.text.includes('VIP'), 'ghi chú buồng phòng + nhãn ghi chú nâng cao');
});

test('RPD-02 một đơn: một thẻ đủ bốn trường + khách; «Mở đơn» mở hộp đơn đúng Id; hộp con đóng ⇒ đọc lại và báo màn cha', () => {
  const { w, view } = openDetail(occupied());
  const v = view();
  assert.equal(v.cards.length, 1);
  assert.equal(v.empty, null);
  assert.deepEqual(v.cards[0].info.map((o) => o.value), ['09/03/2026 14:00', '11/03/2026 12:00', 'Nguyễn Văn A', 'Công ty ABC']);
  assert.deepEqual(v.cards[0].part.guests().map((g) => g.initials), ['NA', 'TB']);
  assert.ok(v.cards[0].text.includes('BK-1') && v.cards[0].text.includes('room-plan.rrStatus.checkin') && v.cards[0].text.includes('room-plan.rental.day'));
  v.cards[0].open();
  assert.equal(w.dialogs.length, 1);
  assert.equal(w.dialogs[0].component, ReservationDetailComponent);
  assert.equal(w.dialogs[0].data.id, 91);
  w.dialogs[0].closed.next();
  assert.deepEqual([w.requests.length, w.changed], [2, 1]);
});

test('RPD-03 phòng vừa trả vừa đến: hai thẻ theo thứ tự máy chủ, mỗi thẻ «Mở đơn» của ĐÚNG đơn mình; «Đến hôm nay» ở đầu hộp; đơn chưa có khách', async () => {
  const dto = occupied({ displayStatus: 1, arrivalToday: true, reservations: [line(), line({ reservationRoomId: 12, reservationId: 92, bookingReference: 'BK-2', status: 1, rentalType: 1, guestNames: [] })] });
  const { w, view } = openDetail(dto);
  const v = view();
  assert.equal(v.cards.length, 2);
  assert.ok(v.chips.includes('room-plan.display.dueOut') && v.chips.includes('room-plan.arrivalToday'));
  assert.ok(v.cards[1].text.includes('BK-2') && v.cards[1].text.includes('room-plan.rrStatus.booked') && v.cards[1].text.includes('room-plan.rental.hour'));
  assert.ok(v.cards[1].text.includes('room-plan.detail.noGuest'));
  v.cards[1].open();
  await new Promise((r) => setImmediate(r));   // hộp trước mở xong thì lối tắt mới nhận lần bấm tiếp
  v.cards[0].open();
  assert.deepEqual(w.dialogs.map((d) => d.data.id), [92, 91]);
});

// ── Khoá phòng · phòng Hỏng · ngoài tập ──────────────────────────────────────

const blocked = (type, over = {}) => ({ blockId: 7, type, reason: 'Hỏng điều hoà', startDate: '2026-03-08T00:00:00', plannedEndDate: '2026-03-09T00:00:00', effectiveFrom: '2026-03-08', effectiveTo: null, isOverdue: true, ...over });

test('RPD-04 khoá phòng đứng TRÊN thẻ đơn, cùng cột trái; chỉ xem (không nút Khoá / Mở khoá); «Quá hạn dự kiến» + «Cần xếp lại»', () => {
  const { view } = openDetail(detail({ status: 3, displayStatus: 0, reservations: [line({ status: 1, needsReassign: true })], block: blocked(0) }));
  const v = view();
  const at = (element) => v.nodes.indexOf(element);
  assert.ok(at(v.columns[0]) < at(v.lock) && at(v.lock) < at(v.cards[0].element) && at(v.cards[0].element) < at(v.columns[1]), 'cột trái: khoá rồi đơn; cột phải sau');
  assert.deepEqual(v.options.filter((o) => o.label.startsWith('room-plan.detail.block')).map((o) => o.value), ['room-plan.blockType.outOfOrder', 'Hỏng điều hoà', '08/03/2026', '09/03/2026']);
  assert.ok(v.text.includes('room-plan.blockOverdue'));
  assert.ok(v.cards[0].text.includes('room-plan.needsReassign'));
  assert.equal(v.nodes.filter((e) => e.name === 'g-button').length, 0, 'thân hộp không có nút nào ngoài nút của thẻ đơn');
});

test('RPD-05 khoá «Ngừng phục vụ» không hiện ngày dự kiến kết thúc; có khoá mà không đơn thì KHÔNG thêm câu «không có đơn» (như bản mẫu)', () => {
  const v = openDetail(detail({ displayStatus: 0, block: blocked(1, { isOverdue: false }) })).view();
  assert.deepEqual(v.options.filter((o) => o.label.startsWith('room-plan.detail.block')).map((o) => o.label), ['room-plan.detail.blockType', 'room-plan.detail.blockReason', 'room-plan.detail.blockStart']);
  assert.ok(!v.text.includes('room-plan.blockOverdue'));
  assert.equal(v.empty, null);
});

test('RPD-06 phòng Hỏng (trong tập): nút «Đổi trạng thái buồng phòng» BẤM ĐƯỢC và mở hộp buồng phòng của đúng phòng', () => {
  const { w, view } = openDetail(detail({ status: 3, displayStatus: 0, block: blocked(0) }));
  const v = view();
  assert.deepEqual([v.button.disabled, v.button.tooltip], [false, '']);
  v.button.click();
  assert.equal(w.dialogs.length, 1);
  assert.equal(w.dialogs[0].component, hkDialogClass(), 'cùng một hộp với lối từ sơ đồ (UI-05-03-12)');
  assert.deepEqual([w.dialogs[0].data.room.id, w.dialogs[0].data.room.code, w.dialogs[0].data.placeText], [201, '201', 'Deluxe · Khu A · Tầng 2']);
  assert.deepEqual(w.dialogs[0].data.lockOf(w.dialogs[0].data.room), { ok: true, reason: '' }, 'lối Chi tiết phòng KHÔNG khoá phòng Hỏng');
  w.dialogs[0].closed.next();
  assert.deepEqual([w.requests.length, w.changed], [2, 1]);
});

for (const [reason, key] of [[0, 'inactive'], [1, 'nonHotelZone']]) {
  test(`RPD-07 ngoài tập (${key}): nút KHOÁ kèm lý do (R-05-03-6), ghi chú đầu thân; gọi thẳng cũng không mở; vẫn «Mở đơn» được`, () => {
    const { comp, w, view } = openDetail(occupied({ outOfSetReason: reason }));
    const v = view();
    // đầu hộp của lõi dùng tooltip làm aria-label ⇒ tooltip phải mang CẢ tên nút
    assert.deepEqual([v.button.disabled, v.button.tooltip], [true, 'room-plan.detail.changeHousekeeping — room-plan.hk.lock.outOfSet']);
    const note = v.nodes.flatMap((e) => (e.cls.includes('g-note__body') || e.cls.includes('g-text--xs') ? e.text : []));
    assert.ok(note.includes(`room-plan.outOfSet.${key}`) && note.includes('room-plan.hk.lock.outOfSet'));
    assert.ok(v.nodes.indexOf(v.outOfSetNote) < v.nodes.indexOf(v.cards[0].element), 'ghi chú là khối đầu cột trái');
    comp.changeHousekeeping();
    v.button.click();
    assert.equal(w.dialogs.length, 0);
    v.cards[0].open();
    assert.equal(w.dialogs[0].component, ReservationDetailComponent);
  });
}

// ── Quyền (fail-closed) ──────────────────────────────────────────────────────

test('RPD-08 thiếu quyền buồng phòng ⇒ nút ẨN; thiếu Reservation/Detail ⇒ không có «Mở đơn»; gọi thẳng cũng không mở hộp nào', () => {
  const { comp, w, view } = openDetail(occupied(), (world) => { world.roleContext.allowActions = new Set(); });
  const v = view();
  assert.equal(v.button, null);
  assert.equal(v.cards[0].canOpen, false);
  comp.changeHousekeeping();
  comp.openOrder(line());
  assert.equal(w.dialogs.length, 0);
});

test('RPD-09 hành động chưa seed trong danh mục quyền ⇒ cũng ẩn (không mở theo mặc định)', () => {
  const v = openDetail(occupied(), (world) => { world.roleContext.catalog = {}; }).view();
  assert.deepEqual([v.button, v.cards[0].canOpen], [null, false]);
});

// ── Đang tải · lỗi · nạp lại ─────────────────────────────────────────────────

test('RPD-10 đang tải: khung xương hai cột, tiêu đề «Phòng 201» (không dấu «·» treo), không pill, nút khoá nhưng GIỮ CHỖ; về thì thay nội dung', () => {
  const answer = new rxjs.Subject();
  const { view } = openDetail(detail(), (w) => { w.answer = () => answer; });
  let v = view();
  assert.ok(v.skeletons > 0);
  assert.equal(v.columns.length, 2);
  assert.equal(v.title, 'room-plan.hk.dialog.roomTitle {"code":"201"}');
  assert.equal(v.chips, null);
  assert.equal(v.button.disabled, true);
  assert.equal(v.progress, false);
  answer.next({ status: true, data: occupied() });
  v = view();
  assert.deepEqual([v.skeletons, v.cards.length, v.button.disabled], [0, 1, false]);
});

test('RPD-11 máy chủ từ chối ⇒ lỗi hiện nguyên văn; «Thử lại» đọc lại (khung xương) rồi ra nội dung', () => {
  const { w, view } = openDetail(detail(), (world) => { world.answer = () => rxjs.of({ status: false, message: 'Dữ liệu không tồn tại' }); });
  let v = view();
  assert.deepEqual([v.error.title, v.error.description, v.error.retryLabel], ['room-plan.detail.loadError', 'Dữ liệu không tồn tại', 'room-plan.load.retry']);
  assert.deepEqual([v.chips, v.button.disabled, v.skeletons], [null, true, 0]);
  const retried = new rxjs.Subject();
  w.answer = () => retried;
  v.error.retry();
  v = view();
  assert.ok(v.skeletons > 0 && v.error === null, 'Thử lại ⇒ khung xương');
  retried.next({ status: true, data: occupied() });
  v = view();
  assert.deepEqual([w.requests.length, v.cards.length, v.error], [2, 1, null]);
});

test('RPD-12 lỗi mạng ⇒ câu gợi ý chung + Thử lại', () => {
  const v = openDetail(detail(), (w) => { w.answer = () => rxjs.throwError(() => new Error('net')); }).view();
  assert.equal(v.error.description, 'room-plan.loadErrorHint');
});

test('RPD-13 đọc lại sau khi hộp con đóng: GIỮ nội dung cũ (không khung xương), mờ + vạch tiến trình; về thì thay MỘT lần', () => {
  const { w, view } = openDetail(occupied());
  view().button.click();
  const answer = new rxjs.Subject();
  w.answer = () => answer;
  w.dialogs[0].closed.next();
  let v = view();
  assert.deepEqual([v.skeletons, v.cards.length, v.progress, v.busy], [0, 1, true, true]);
  assert.ok('aria-label' in v.progressBar.inputs, 'vạch tiến trình có tên truy cập');
  assert.equal(v.title, 'room-plan.detail.title {"code":"201","type":"Deluxe"}');
  assert.ok(v.chips.includes('room-plan.display.occupied'));
  answer.next({ status: true, data: occupied({ housekeepingStatus: 2, housekeepingNote: 'Đã dọn' }) });
  v = view();
  assert.deepEqual([v.progress, v.busy], [false, false]);
  assert.ok(v.text.includes('Đã dọn') && v.text.includes('room-plan.tile.clean'));
});

test('RPD-14 đọc lại bị lỗi ⇒ bỏ số liệu cũ (R-05-02-39): lỗi + Thử lại, không còn vạch chờ', () => {
  const { w, view } = openDetail(occupied());
  view().button.click();
  w.answer = () => rxjs.throwError(() => new Error('net'));
  w.dialogs[0].closed.next();
  const v = view();
  assert.ok(v.error);
  assert.deepEqual([v.cards.length, v.chips, v.progress, v.busy, v.button.disabled], [0, null, false, false, true]);
});

// ── Ngữ cảnh đổi khi hộp mở ──────────────────────────────────────────────────

for (const [why, change] of [['đồng bộ danh mục', { kind: 'catalog' }], ['làm mới tài khoản cùng khách sạn', { kind: 'account' }]]) {
  test(`RPD-15 ${why} ⇒ hộp còn nguyên, lượt đang bay vẫn được nhận`, () => {
    const answer = new rxjs.Subject();
    const { comp, w, view } = openDetail(detail(), (world) => { world.answer = () => answer; });
    comp.onContextChanged(change);
    assert.equal(w.closed.length, 0);
    answer.next({ status: true, data: occupied() });
    assert.equal(view().cards.length, 1);
  });
}

test('RPD-16 đổi khách sạn giữa lúc chờ lần đầu ⇒ đóng hộp; phản hồi cũ bị bỏ, không áp', () => {
  const answer = new rxjs.Subject();
  const { comp, w } = openDetail(detail(), (world) => { world.answer = () => answer; });
  w.roleContext.currentDepartment = 6;
  comp.onContextChanged({ kind: 'account' });
  assert.equal(w.closed.length, 1);
  answer.next({ status: true, data: occupied() });
  assert.equal(comp.room, null);
  assert.equal(comp.reloading, false);
});

for (const [how, emit] of [['phản hồi về', (a) => a.next({ status: true, data: detail({ roomTypeName: 'CỦA KS KHÁC' }) })], ['lượt đọc lỗi', (a) => a.error(new Error('net'))]]) {
  test(`RPD-17 khách sạn đã đổi lúc đang đọc lại, ${how} ⇒ bỏ lượt, KHÔNG để vạch chờ quay mãi, đóng hộp`, () => {
    const { comp, w, view } = openDetail(occupied());
    const answer = new rxjs.Subject();
    w.answer = () => answer;
    comp.reload();
    assert.equal(comp.reloading, true);
    w.roleContext.currentDepartment = 6;
    emit(answer);
    assert.equal(comp.reloading, false);
    assert.equal(comp.room.roomTypeName, 'Deluxe');
    assert.equal(view().progress, false);
    assert.equal(w.closed.length, 1);
  });
}

test('RPD-18 hộp con đóng SAU khi đã đổi khách sạn ⇒ không đọc phòng cũ bằng khách sạn mới', () => {
  const { w, view } = openDetail(occupied());
  view().cards[0].open();
  w.roleContext.currentDepartment = 6;
  w.dialogs[0].closed.next();
  assert.equal(w.requests.length, 1);
  assert.equal(w.closed.length, 1);
});

test('RPD-19 hộp đã huỷ ⇒ phản hồi muộn và hộp con đóng muộn đều không làm gì', () => {
  const { comp, w, view } = openDetail(occupied());
  view().button.click();
  const answer = new rxjs.Subject();
  w.answer = () => answer;
  comp.reload();
  comp.ngOnDestroy();
  const marks = w.marks;
  answer.next({ status: true, data: detail() });
  w.dialogs[0].closed.next();
  assert.deepEqual([w.requests.length, w.changed, w.marks - marks, comp.room.displayStatus], [2, 0, 0, 2]);
});

// ── Chép mã ──────────────────────────────────────────────────────────────────

test('RPD-20 chép mã đặt phòng: nút của thẻ đi tới `copyWithToast` của lõi (báo được / bị chặn) với ĐÚNG mã của thẻ; không khối nào tự đụng clipboard', () => {
  const dto = occupied({ reservations: [line(), line({ reservationRoomId: 12, reservationId: 92, bookingReference: 'BK-2' })] });
  const { w, view } = openDetail(dto);
  const v = view();
  v.cards[1].copy();
  v.cards[0].copy();
  assert.deepEqual(w.copied, ['BK-2', 'BK-1']);
  const files = ['rd-body.component.ts', 'rd-reservation-card.component.ts', 'room-plan-room-detail.component.ts'];
  assert.doesNotMatch(files.map((f) => readFileSync(join(DIR, 'detail', f), 'utf8')).join('\n'), /navigator\.clipboard|copyText\(/);
});

// ── Máy chủ từ chối · thứ tự phản hồi · trình bày ────────────────────────────

test('RPD-22 máy chủ TỪ CHỐI (NOT_FOUND…) ⇒ báo màn cha nạp lại lưới MỘT lần, bấm «Thử lại» không báo lặp', () => {
  const refuse = () => rxjs.of({ status: false, message: 'Dữ liệu không tồn tại' });
  const { w, view } = openDetail(detail(), (world) => { world.answer = refuse; });
  assert.equal(w.changed, 1);
  view().error.retry();
  assert.deepEqual([w.requests.length, w.changed], [2, 1]);
});

test('RPD-23 đọc được hoặc lỗi mạng KHÔNG phải từ chối ⇒ không bắt lưới nạp lại', () => {
  assert.equal(openDetail(occupied()).w.changed, 0);
  assert.equal(openDetail(detail(), (w) => { w.answer = () => rxjs.throwError(() => new Error('net')); }).w.changed, 0);
});

for (const [order, emit] of [['mới về trước, cũ về sau', ['second', 'first']], ['cũ về trước, mới về sau', ['first', 'second']]]) {
  test(`RPD-24 hai lượt đọc chồng nhau, ${order} ⇒ chỉ nhận lượt MỚI`, () => {
    const { comp, w, view } = openDetail(occupied());
    const answers = { first: new rxjs.Subject(), second: new rxjs.Subject() };
    w.answer = () => answers.first;
    comp.reload();
    w.answer = () => answers.second;
    comp.reload();
    for (const which of emit) {
      answers[which].next({ status: true, data: occupied({ housekeepingNote: which === 'first' ? 'CŨ' : 'MỚI' }) });
      if (which === 'first' && emit[0] === 'first') assert.equal(comp.reloading, true, 'lượt cũ về không tắt vạch chờ của lượt mới');
    }
    const v = view();
    assert.ok(v.text.includes('MỚI') && !v.text.includes('CŨ'));
    assert.equal(v.progress, false);
  });
}

test('RPD-25 dòng «Cập nhật lần cuối lúc [dd/MM/yyyy HH:mm]» chỉ hiện khi cột có giá trị (R-05-02-25b)', () => {
  const vi = JSON.parse(readFileSync(join(DIR, 'i18n', 'vi.json'), 'utf8'));
  assert.equal(vi['room-plan'].housekeepingUpdatedAt, 'Cập nhật lần cuối lúc');
  const has = openDetail(detail()).view().text.filter((t) => t.includes('housekeepingUpdatedAt'));
  assert.deepEqual(has, ['room-plan.housekeepingUpdatedAt 10/03/2026 07:50']);
  const none = openDetail(detail({ housekeepingUpdatedAt: null })).view().text.filter((t) => t.includes('housekeepingUpdatedAt'));
  assert.deepEqual(none, []);
});

test('RPD-26 pill đầu hộp đúng SẮC và chữ của chín trạng thái hiển thị (cùng bảng màu ô phòng)', () => {
  const expected = [
    ['red', 'outOfOrder'], ['orange', 'dueOut'], ['green', 'occupied'], ['blue', 'reserved'], ['amber', 'dirty'],
    ['grey', 'cleaning'], ['teal', 'clean'], ['indigo', 'inspected'], ['purple', 'doNotDisturb'],
  ];
  expected.forEach(([tone, key], displayStatus) => {
    const v = openDetail(detail({ displayStatus })).view();
    assert.equal(v.pill, `rp-chip rp-tone--${tone}`, key);
    assert.ok(v.chips.includes(`room-plan.display.${key}`), key);
  });
});

test('RPD-34 ct-info trong thẻ nhóm (ui-design.md 0b #22): thẻ đơn · khoá phòng · vị trí ĐỀU inline, KHÔNG bordered / table — vẽ thật ở hai phòng-đơn + khoá', () => {
  const two = [line(), line({ reservationRoomId: 12, reservationId: 92, bookingReference: 'BK-2', status: 1, rentalType: 1 })];
  const v = openDetail(detail({ status: 3, displayStatus: 0, reservations: two, block: blocked(0) })).view();
  const infos = [...v.nodes.filter((e) => e.name === 'ct-info'), ...v.cards.map((c) => c.infoElement)];
  assert.equal(infos.length, 4, 'khoá phòng · vị trí · hai thẻ đơn');
  for (const el of infos) {
    assert.equal(el.attrs.layout, 'inline');
    assert.ok(!('bordered' in el.attrs) && el.inputs.bordered === undefined, 'không bảng viền lồng trong thẻ nhóm');
    assert.ok(!('dense' in el.attrs) && el.inputs.dense === undefined);
  }
  const lock = v.nodes.find((e) => e.name === 'ct-info' && (e.inputs.options ?? []).some((o) => o.label === 'room-plan.detail.blockType'));
  const place = v.nodes.find((e) => e.name === 'ct-info' && (e.inputs.options ?? []).some((o) => o.label === 'room-plan.zoneName'));
  assert.deepEqual([lock.inputs.columns, place.inputs.columns, ...v.cards.map((c) => c.infoElement.inputs.columns)], [2, undefined, 2, 2], 'khoá + hai thẻ đơn hai cột, vị trí một cột');
  assert.match(lock.attrs.labelWidth, /^\d+px$/, 'khoá phòng: labelWidth theo nhãn dài nhất để hai cột thẳng giá trị');
  // Sàn = nhãn dài nhất «Ngày dự kiến kết thúc:» đo Chrome 129,5px (tiếng Việt) + vài px; nhỏ hơn ⇒ giá trị lệch cột (rà độc lập 2026-12-10).
  assert.ok(parseInt(lock.attrs.labelWidth, 10) >= 132, `labelWidth khoá phòng ${lock.attrs.labelWidth} nhỏ hơn nhãn dài nhất (≥ 132px)`);
  assert.deepEqual(v.cards[0].info.map((o) => o.label), ['room-plan.bar.checkInTime', 'room-plan.bar.checkOutTime', 'room-plan.bar.ordererFullName', 'room-plan.bar.partnerName'], 'thứ tự đọc Nhận → Trả → Người đặt → Đối tác (hàng 1: Nhận | Trả, hàng 2: Người đặt | Đối tác)');
  assert.deepEqual(place.inputs.options.map((o) => o.label), ['room-plan.zoneName', 'room-plan.floorName', 'room-plan.roomTypeName']);
  // Thẻ Buồng phòng GIỮ dựng tay (ghi chú nhiều dòng + nhãn xuống dòng): pill g-status và ghi chú vẫn là chữ trong mẫu, không nằm trong ct-info.
  assert.ok(v.text.includes('Thay ga') && v.text.includes('VIP') && v.text.includes('room-plan.tile.dirty'));
  assert.equal(v.nodes.filter((e) => e.name === 'ct-info').length, 2, 'ngoài khoá + vị trí, thân hộp không còn ct-info nào (Buồng phòng không dùng)');
});

test('RPD-21 không khối nào của hộp đọc số giấy tờ (R-05-02-12)', () => {
  const files = ['room-plan-room-detail.component.ts', 'rd-body.component.ts', 'rd-body.component.html', 'rd-reservation-card.component.ts', 'rd-reservation-card.component.html'];
  assert.doesNotMatch(files.map((f) => readFileSync(join(DIR, 'detail', f), 'utf8')).join('\n'), /identityNumber|passport|idCard|citizenId/i);
});

// ── Hộp «Cập nhật buồng phòng» mở từ hộp Chi tiết (ui-design.md mục 12) ──────

/** Bấm nút đầu hộp rồi dựng hộp con thật. */
const openHk = (opened) => { opened.view().button.click(); return mountHk(opened.w, opened.w.dialogs.at(-1)); };

test('RPD-27 phòng Hỏng đổi được từ hộp Chi tiết: lưu ⇒ gửi Update đủ trường, báo CÙNG câu với lối từ sơ đồ, chi tiết đọc lại, lưới được báo', () => {
  const opened = openDetail(detail({ status: 3, displayStatus: 0, block: blocked(0) }));
  const { w, view } = opened;
  const d = openHk(opened);
  assert.equal(d.comp.saveDisabled, false);
  d.comp.pickStatus(2);
  assert.equal(d.status(), 2);
  d.comp.save();
  assert.deepEqual(w.updates, [{ roomId: 201, housekeepingStatus: 2, housekeepingNote: 'Thay ga', expectedHousekeepingStatus: 0 }]);
  assert.equal(d.closed.length, 1);
  assert.deepEqual(w.snacks, [{ kind: 'success', title: 'room-plan.hk.done {"room":"201","from":"room-plan.tile.dirty","to":"room-plan.tile.clean"}' }]);
  assert.equal(w.changed, 1, 'màn cha được báo');
  assert.deepEqual(w.written.map((r) => [r.roomId, r.outcome, r.to]), [[201, 'done', 2]], 'lưới biết giá trị vừa ghi');
  assert.ok(view().text.includes('room-plan.tile.clean'), 'hộp Chi tiết đọc lại');
});

test('RPD-28 thiếu Housekeeping/Update ⇒ hộp mở CHỈ XEM kèm lý do; chọn ô và Lưu đều không ghi', () => {
  const opened = openDetail(detail(), (w) => { w.roleContext.allowActions = new Set(['hk.index', 'rsv.detail']); });
  const d = openHk(opened);
  assert.deepEqual(d.comp.lock, { ok: false, reason: 'noPermission' });
  assert.equal(d.comp.lockText, 'room-plan.hk.lock.noPermission');
  d.comp.pickStatus(2);
  assert.equal(d.status(), 0);
  assert.equal(d.comp.saveDisabled, true);
  d.comp.save();
  assert.equal(opened.w.updates.length, 0);
});

test('RPD-29 đổi khách sạn / tài khoản khi hộp buồng phòng mở ⇒ đóng, không ghi; phản hồi về muộn bị bỏ (lessons #25, A-145)', () => {
  for (const change of [(w) => { w.roleContext.currentDepartment = 6; }, (w) => { w.roleContext.accountInfo = { id: 2 }; }]) {
    const opened = openDetail(detail());
    const d = openHk(opened);
    d.comp.pickStatus(2);
    change(opened.w);
    opened.w.roleContext.changed$.next({ kind: 'account' });
    assert.equal(d.closed.length, 1);
    d.comp.save();
    assert.equal(opened.w.updates.length, 0);
    assert.equal(d.closed.length, 1, 'đóng một lần');
  }
});

test('RPD-30 đổi khách sạn GIỮA lần đọc lại và lệnh ghi ⇒ không gửi Update', () => {
  const opened = openDetail(detail());
  const d = openHk(opened);
  d.comp.pickStatus(2);
  const reread = new rxjs.Subject();
  opened.w.answer = () => reread;
  d.comp.save();
  opened.w.roleContext.currentDepartment = 6;
  reread.next({ status: true, data: detail() });
  assert.equal(opened.w.updates.length, 0);
  assert.equal(d.closed.length, 1);
});

test('RPD-31 làm mới tài khoản CÙNG khách sạn ⇒ hộp giữ nguyên, chữ đã gõ còn, vẫn lưu được', () => {
  const opened = openDetail(detail());
  const d = openHk(opened);
  d.set({ housekeepingNote: 'đang gõ' });
  opened.w.roleContext.accountInfo = { id: 1 };
  opened.w.roleContext.changed$.next({ kind: 'account' });
  opened.w.roleContext.changed$.next({ kind: 'catalog' });
  assert.equal(d.closed.length, 0);
  d.comp.save();
  assert.deepEqual(opened.w.updates.map((u) => u.housekeepingNote), ['đang gõ']);
});

test('RPD-32 «Lịch sử» ở đầu hộp buồng phòng: theo đối tượng Housekeeping + Id phòng; có hộp xem của lõi thì giữ hộp, không có thì đóng rồi sang Nhật ký', () => {
  for (const [opener, closes] of [[() => undefined, 0], [null, 1]]) {
    const opened = openDetail(detail());
    opened.view().button.click();
    const d = mountHk(opened.w, opened.w.dialogs.at(-1), { historyOpener: opener });
    histories.length = 0;
    const [history] = d.comp.headerActions;
    assert.deepEqual([history.icon, history.role], ['history', 'log.index']);
    history.click();
    assert.deepEqual(histories.map((h) => [h.names, h.id, h.opener, h.label]), [['Housekeeping', 201, opener, '201']]);
    assert.equal(d.closed.length, closes);
  }
});

test('RPD-33 lối Chi tiết phòng: bản đọc mới nhất đổi sang Hỏng ⇒ vẫn sửa được; đổi sang ngoài tập ⇒ chỉ xem (R-05-02-43, R-05-03-6)', () => {
  for (const [latest, lock] of [[{ status: 3, displayStatus: 0 }, { ok: true, reason: '' }], [{ outOfSetReason: 1 }, { ok: false, reason: 'outOfSet' }]]) {
    const opened = openDetail(detail());
    Object.assign(opened.w, { dto: { ...opened.w.dto, ...latest } });
    const d = openHk(opened);
    assert.deepEqual(d.comp.lock, lock);
    assert.equal(d.comp.saveDisabled, !lock.ok);
  }
});
