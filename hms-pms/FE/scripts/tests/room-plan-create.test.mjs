// =============================================================================
// room-plan-create.test.mjs — TEST HÀNH VI của hộp «Tạo đơn» mở từ Sơ đồ phòng (F-05-04; theo rà độc lập 2026-12-09): chạy LỚP THẬT của hộp (xem `_rp-create-harness.mjs`).
//   Chạy: `npm run check:unit` hoặc `node --test scripts/tests/room-plan-create.test.mjs`.
// =============================================================================

import test, { mock } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import { destroyOpened, openCreate, pendingOf, rxjs, typeOrderer } from './_rp-create-harness.mjs';
import { DIR, renderTemplate, rp } from './_rp-harness.mjs';

const envelope = (data) => rxjs.of({ status: true, data });
const elements = (comp, name) => renderTemplate('create/room-plan-create.component.html', comp).filter((e) => e.name === name);

// ── B1 · ngữ cảnh đổi khi hộp mở ─────────────────────────────────────────────

for (const [why, change] of [['đồng bộ danh mục', { kind: 'catalog' }], ['làm mới tài khoản cùng khách sạn', { kind: 'account' }]]) {
  test(`RPC-01 ${why} ⇒ hộp và dữ liệu đang nhập còn nguyên, vẫn đặt được`, async () => {
    const { comp, w, closed } = openCreate();
    typeOrderer(comp);
    comp.onContextChanged(change);
    assert.equal(closed.length, 0);
    assert.equal(comp.form.get('ordererFullName').value, 'Nguyễn Văn A');
    assert.equal(comp.blockKey, null);
    await comp.save(false);
    assert.equal(w.created.length, 1);
  });
}

test('RPC-02 khách sạn THẬT đổi ⇒ giữ hộp + dữ liệu, khoá ghi và báo; không gửi gì', async () => {
  const { comp, w, closed } = openCreate();
  typeOrderer(comp);
  w.roleContext.currentDepartment = 6;
  comp.onContextChanged({ kind: 'account' });
  assert.equal(closed.length, 0);
  assert.equal(comp.form.get('ordererFullName').value, 'Nguyễn Văn A');
  assert.equal(comp.blockKey, 'hotelChanged');
  assert.deepEqual(comp.footNote, { tone: 'error', text: 'room-plan.create.hotelChanged' });
  await comp.save(false);
  assert.equal(w.log.create.length, 0);
});

test('RPC-03 làm mới tài khoản giữa lúc đang lưu ⇒ kết quả vẫn được báo và Lịch được nạp lại', async () => {
  const answer = new rxjs.Subject();
  const { comp, w, closed } = openCreate((world) => { world.createAnswer = () => answer; });
  typeOrderer(comp);
  const saving = comp.save(false);
  comp.onContextChanged({ kind: 'account' });
  answer.next({ status: true, data: { reservationId: 77, bookingReference: 'BK-1', resultCode: 'OK' } });
  await saving;
  assert.equal(w.created.length, 1);
  assert.equal(closed.length, 1);
});

// ── M1 · «bỏ thay đổi» ───────────────────────────────────────────────────────

test('RPC-04 mở rồi đóng ngay ⇒ không hỏi; đã gõ ⇒ hỏi: «Ở lại» giữ hộp, «Bỏ thay đổi» mới đóng', async () => {
  const untouched = openCreate();
  await untouched.comp.requestClose();
  assert.deepEqual([untouched.w.dialog.asked, untouched.closed.length], [0, 1]);

  const { comp, w, closed } = openCreate();
  typeOrderer(comp);
  await comp.requestClose();
  assert.deepEqual([w.dialog.asked, closed.length], [1, 0]);
  w.dialog.discard = true;
  await comp.requestClose();
  assert.deepEqual([w.dialog.asked, closed.length], [2, 1]);
});

for (const [what, change] of [
  ['bỏ một phòng', (comp) => comp.removeRoom(3)],
  ['sửa số người', (comp) => { const c = comp.rows[0].form.get('guests'); c.setValue(1); c.markAsDirty(); }],
  ['đặt giá tay', (comp) => { comp.rows = comp.rows.map((r) => ({ ...r, manual: { price: 1, reason: 'r' } })); }],
]) {
  test(`RPC-05 ${what} cũng là thay đổi cần hỏi`, async () => {
    const { comp, w, closed } = openCreate();
    change(comp);
    await comp.requestClose();
    assert.deepEqual([w.dialog.asked, closed.length], [1, 0]);
  });
}

test('RPC-06 đang lưu ⇒ × và «Huỷ» đều không đóng; mẫu khoá nút «Huỷ» và nối × qua canClose', async () => {
  const answer = new rxjs.Subject();
  const { comp, w, closed } = openCreate((world) => { world.createAnswer = () => answer; });
  typeOrderer(comp);
  const saving = comp.save(false);
  assert.equal(await comp.canCloseDialog(), false);
  await comp.requestClose();
  assert.deepEqual([w.dialog.asked, closed.length], [0, 0]);
  const [header] = elements(comp, 'g-dialog-header');
  assert.equal(header.inputs.canClose, comp.canCloseDialog);
  const cancel = elements(comp, 'g-button').find((b) => b.outputs.click === 'requestClose()');
  assert.equal(cancel.inputs.disabled, true);
  answer.next({ status: false, message: 'x', data: {} });
  await saving;
});

// ── m1 · một thông báo ───────────────────────────────────────────────────────

test('RPC-07 máy chủ trả cảnh báo ⇒ hộp chuyển cho màn, không tự bật toast; màn bật ĐÚNG MỘT thông báo mang cả mã đơn lẫn cảnh báo', async () => {
  const warnings = ['Số điện thoại không gửi được SMS'];
  const { comp, w } = openCreate((world) => { world.createAnswer = () => envelope({ reservationId: 77, bookingReference: 'BK-1', resultCode: 'OK', warnings }); });
  typeOrderer(comp);
  await comp.save(false);
  assert.deepEqual(w.created[0], [77, 'BK-1', false, warnings]);
  assert.equal(w.snacks.length, 0);

  const { RoomPlanComponent } = rp('room-plan.component');
  const toast = (list) => {
    const shown = [];
    let data;
    RoomPlanComponent.prototype.openCreate.call({
      picker: { createPlan: () => ({ rooms: [], firstDay: 'a', lastDay: 'a' }), dropPicks: () => undefined },
      st: { systemDate: '2026-03-10' }, canCreate: true, canReadReservation: true, loader: { refreshSilently: () => undefined },
      gSnack: { success: (s) => shown.push(['success', s]), warn: (s) => shown.push(['warn', s]) },
      translate: { instant: (k, p) => `${k}:${p?.ref}` },
      dialog: { open: (_c, config) => { data = config.data; } },
    });
    data.onCreated(77, 'BK-1', false, list);
    return shown;
  };
  assert.deepEqual(toast(warnings), [['warn', { title: 'room-plan.create.done:BK-1', description: warnings[0], duration: 8000 }]]);
  assert.deepEqual(toast([]), [['success', { title: 'room-plan.create.done:BK-1' }]]);
});

// ── m2 · ERR-DUP ─────────────────────────────────────────────────────────────

for (const [ref, key] of [['BK-9', 'room-plan.create.dupWarn {"ref":"BK-9"}'], ['', 'room-plan.create.dupWarnNoRef']]) {
  test(`RPC-08 ERR-DUP ${ref ? 'có' : 'không có'} mã đơn ⇒ nêu đúng câu, nạp lại Lịch, giữ hộp và khoá ghi khi phòng đã có đơn`, async () => {
    const { comp, w, closed } = openCreate((world) => {
      world.createAnswer = () => { world.taken.add(9); return envelope({ resultCode: 'ERR-DUP', isDuplicate: true, reservationId: 5, bookingReference: ref }); };
    });
    typeOrderer(comp);
    await comp.save(false);
    assert.equal(comp.footNote.text, key);
    assert.ok(w.conflicts >= 1);
    assert.deepEqual([w.created.length, closed.length, comp.blockKey], [0, 0, 'roomCheck']);
  });
}

test('RPC-08b câu «đã gửi trước đó» không khẳng định nội dung khác; câu có mã dùng {{ref}}', () => {
  const vi = JSON.parse(readFileSync(join(DIR, 'i18n', 'vi.json'), 'utf8').replace(/^﻿/, ''));
  const create = (vi['room-plan'] ?? vi).create;
  assert.match(create.dupWarn, /\{\{ref\}\}/);
  assert.doesNotMatch(create.dupWarn + create.dupWarnNoRef, /nội dung khác/);
});

// ── m6 · Thử lại + Enter ─────────────────────────────────────────────────────

test('RPC-09 nạp ngữ cảnh lỗi ⇒ khung lỗi có «Thử lại», khoá ghi; thử lại được thì hộp mở khoá', () => {
  const { comp, w } = openCreate((world) => { world.fail.context = true; });
  assert.equal(comp.contextError, '');
  assert.equal(comp.blockKey, 'loading');
  const [state] = elements(comp, 'g-error-state');
  assert.equal(state.outputs.retry, 'loadContext()');
  w.fail.context = false;
  comp.loadContext();
  assert.deepEqual([comp.contextError, comp.blockKey, elements(comp, 'g-error-state').length], [null, null, 0]);
});

test('RPC-10 CheckRooms lỗi mạng ⇒ khung lỗi có «Thử lại», khoá ghi, chân hộp không lặp câu; thử lại được thì mở khoá', () => {
  const { comp, w } = openCreate((world) => { world.fail.check = true; });
  assert.deepEqual([comp.checkFailure, comp.blockKey, comp.footNote], ['', 'roomCheck', null]);
  const [state] = elements(comp, 'g-error-state');
  assert.equal(state.outputs.retry, 'recheck()');
  w.fail.check = false;
  comp.recheck();
  assert.deepEqual([comp.checkFailure, comp.blockKey], [null, null]);
});

// Enter chỉ lưu ở ô CHỮ một dòng của ENTER_SAVE_FIELDS (hộp Thêm mới — dev 2026-12-24, D3): ô nhận phím cho biết mình qua `data-field` của phần tử bao.
const inField = (tagName, field) => ({ tagName, closest: () => ({ getAttribute: () => field }) });
for (const [where, event, sends] of [
  ['ở ô chữ một dòng (Họ tên)', { target: inField('INPUT', 'ordererFullName') }, 1],
  ['ở ô số (Số giờ)', { target: inField('INPUT', 'stayHours') }, 0],
  ['ở ô không rõ là ô nào', { target: { tagName: 'INPUT' } }, 0],
  ['ở ô ghi chú', { target: inField('TEXTAREA', 'note') }, 0],
  ['đã được danh sách / lịch dùng', { target: inField('INPUT', 'ordererFullName'), defaultPrevented: true }, 0],
]) {
  test(`RPC-11 Enter ${where} ⇒ ${sends ? 'đặt phòng' : 'không đặt'}`, async () => {
    const { comp, w } = openCreate();
    typeOrderer(comp);
    comp.onEnter({ defaultPrevented: false, preventDefault: () => undefined, ...event });
    await new Promise((done) => setImmediate(done));
    assert.equal(w.log.create.length, sends);
  });
}

// ── m7 · thấy khác lưu ───────────────────────────────────────────────────────

test('RPC-12 thuê Theo ngày gõ 00:00 ⇒ rời ô là ô đổi sang giờ chuẩn kèm câu báo; Theo giờ giữ 00:00', () => {
  const { comp } = openCreate();
  comp.form.get('timeIn').setValue('00:00');
  comp.form.get('timeOut').setValue('00:00');
  comp.applyStandardTimes();
  assert.deepEqual([comp.form.get('timeIn').value, comp.form.get('timeOut').value, comp.stayNote, comp.stdNoteSlot], ['14:00', '12:00', 'room-plan.create.stdTime', true]);
  for (const name of ['timeIn', 'timeOut']) {
    const field = elements(comp, 'ct-field').find((f) => f.attrs['data-field'] === name);
    assert.equal(field.outputs.focusout, 'applyStandardTimes()');
  }

  const hourly = openCreate().comp;
  hourly.form.get('rentalType').setValue(1);
  hourly.form.get('timeIn').setValue('00:00');
  hourly.applyStandardTimes();
  assert.equal(hourly.form.get('timeIn').value, '00:00');
});

test('RPC-13 xoá trống Số người ⇒ Tóm tắt đếm đúng số máy chủ sẽ lưu (sức chứa), lệnh gửi trống', async () => {
  const { comp, w } = openCreate();
  typeOrderer(comp);
  comp.rows[0].form.get('guests').setValue(null);
  comp.rows[1].form.get('guests').setValue(1);
  assert.equal(comp.summary.guests, 3);
  await comp.save(false);
  assert.deepEqual(w.log.create[0].rooms.map((r) => [r.roomId, r.adults]), [[3, 1], [9, null]]);
});

test('RPC-14 đổi nhóm đối tác: đang tra giá thì khoá ghi (tổng còn giá cũ), có giá mới mới mở', async () => {
  const { comp, w } = openCreate();
  typeOrderer(comp);
  assert.deepEqual([comp.summary.total, comp.blockKey], [2000000, null]);
  w.holdQuote = new rxjs.Subject();
  comp.onGroupPicked(4, [{ id: 4, name: 'OTA' }]);
  assert.equal(comp.blockKey, 'pricing');
  await comp.save(false);
  assert.equal(w.log.create.length, 0);
  w.holdQuote.next({ status: true, data: { nights: [{ date: '2026-03-10', price: 800000 }, { date: '2026-03-11', price: 800000 }] } });
  w.holdQuote.complete();
  assert.deepEqual([comp.summary.total, comp.blockKey], [3200000, null]);
});

test('RPC-14b vừa sửa giờ ⇒ khoá ghi ngay, không đợi hết nhịp gộp lượt gõ', () => {
  const { comp } = openCreate();
  comp.form.get('timeIn').setValue('15:00');
  assert.equal(comp.blockKey, 'checking');
  comp.recheck();
  assert.equal(comp.blockKey, null);
  comp.ngOnDestroy();
});

// ── Khách sạn đổi giữa lúc đang chờ máy chủ (rà lại 2026-12-09) ──────────────

const switchHotel = (comp, w) => { w.roleContext.currentDepartment = 6; comp.onContextChanged({ kind: 'account' }); };

test('RPC-30 khách sạn đổi giữa lúc kiểm phòng ⇒ dấu chờ tắt, không quay mãi', () => {
  const answer = new rxjs.Subject();
  const { comp, w } = openCreate((world) => { world.checkAnswer = answer; });
  assert.equal(comp.checking, true);
  switchHotel(comp, w);
  answer.next({ status: true, data: [] });
  assert.equal(comp.checking, false);
  assert.equal(comp.blockKey, 'hotelChanged');
});

test('RPC-31 khách sạn đổi giữa lúc nạp hộp ⇒ khung không bị khoá chờ mãi, không nhận dữ liệu cũ', () => {
  const answer = new rxjs.Subject();
  const { comp, w } = openCreate((world) => { world.contextAnswer = answer; });
  assert.equal(comp.loading, true);
  switchHotel(comp, w);
  answer.next({ status: true, data: { systemDate: '2026-03-10T00:00:00' } });
  answer.complete();
  assert.equal(comp.loading, false);
  assert.equal(comp.context, null);
});

test('RPC-32 khách sạn đổi khi lệnh ĐANG GỬI ⇒ chân hộp nói đơn có thể đã tạo; không coi là thành công ở khách sạn mới', async () => {
  const answer = new rxjs.Subject();
  const { comp, w, closed } = openCreate((world) => { world.createAnswer = () => answer; });
  typeOrderer(comp);
  const saving = comp.save(false);
  switchHotel(comp, w);
  assert.equal(comp.footNote.text, 'room-plan.create.hotelChangedSent');
  answer.next({ status: true, data: { reservationId: 77, bookingReference: 'BK-1', resultCode: 'OK' } });
  await saving;
  assert.deepEqual([comp.busy, w.created.length, closed.length], [false, 0, 0]);
  assert.equal(comp.footNote.text, 'room-plan.create.hotelChangedSent');
});

test('RPC-33 ô «Đặt cọc»: gõ sai rồi gõ đúng thì ô hết đỏ (luật đọc GIÁ TRỊ, không trả lại lỗi của lượt trước)', () => {
  const { comp } = openCreate();
  const amount = comp.form.get('depositAmount');
  amount.setValue(-5);
  assert.ok(amount.errors?.depositAmount, 'số âm phải đỏ');
  amount.setValue(500000);
  assert.equal(amount.errors, null);
  amount.setErrors({ moneyInput: true });   // ct-money gắn khi chữ gõ vào không phải số tiền
  amount.setValue(200000);
  assert.equal(amount.errors, null, 'gõ lại đúng thì lỗi cũ phải mất');
});

// ── Rà độc lập 2026-12-09: ngày hệ thống của HỘP (VW-01) và kiểm phòng trên ĐÚNG khung sẽ lưu ────────────────────

/** Đồng hồ máy giả (chỉ `Date`; RxJS dùng bộ hẹn giờ thật) để giờ «hiện tại» của khung Theo giờ không phụ thuộc lúc chạy test. */
const atClock = (stamp, run) => {
  mock.timers.enable({ apis: ['Date'], now: stamp });
  try { return run(); } finally { mock.timers.reset(); }
};

test('RPC-40 Theo giờ: khung mặc định theo NGÀY HỆ THỐNG CỦA HỘP (GetContext), không theo ngày cũ của trang (R-05-04-3: lấy từ VW-01, không từ máy khách)', () => {
  atClock(new Date(2030, 0, 1, 23, 5), () => {   // A-233: đồng hồ máy trạm cố ý sai — giờ dự kiến lấy từ TimeMarks của máy chủ (09:41)
    // Trang nạp từ hôm qua (09/03) rồi đóng ngày; ô quét là 10/03 = ngày hệ thống HIỆN TẠI (ngữ cảnh của hộp: 10/03).
    const { comp, w } = openCreate((world) => { world.data.systemDate = '2026-03-09'; });
    assert.equal(comp.systemDate, '2026-03-10T00:00:00', 'ngữ cảnh của hộp thắng ngày của trang');
    comp.form.get('rentalType').setValue(1);
    assert.deepEqual([comp.form.get('timeIn').value, comp.form.get('timeOut').value], ['09:41', '10:41'], 'ô của ngày hệ thống ⇒ giờ hiện tại, trả = nhận + 1 giờ');
    assert.equal(comp.form.get('stayFrom').errors, null, 'ngày nhận không lỗi');
    assert.equal(w.log.checks.at(-1).checkInTime, '2026-03-10T09:41');
    comp.ngOnDestroy();
  });
});

test('RPC-40b Theo giờ: ô quét SAU ngày hệ thống của hộp ⇒ giờ chuẩn nhận (không phải giờ hiện tại); ngày hệ thống của hộp đã SANG ngày mới hơn trang ⇒ ô ở ngày cũ không còn là «hôm nay»', () => {
  atClock(new Date(2026, 2, 10, 9, 41), () => {
    const later = openCreate((world) => { world.data.firstDay = '2026-03-11'; world.data.lastDay = '2026-03-11'; });
    later.comp.form.get('rentalType').setValue(1);
    assert.equal(later.comp.form.get('timeIn').value, '14:00');
    later.comp.ngOnDestroy();

    // Trang tin ngày hệ thống là 10/03 và ô quét 10/03, nhưng hộp đọc được ngày hệ thống đã là 11/03 ⇒ ô 10/03 KHÔNG được coi là hôm nay (giờ chuẩn, không phải giờ hiện tại).
    const moved = openCreate((world) => { world.context.systemDate = '2026-03-11T00:00:00'; });
    moved.comp.form.get('rentalType').setValue(1);
    assert.equal(moved.comp.form.get('timeIn').value, '14:00');
    moved.comp.ngOnDestroy();
  });
});

/** Mở hộp, gõ người đặt, đưa hai ô giờ về 00:00 rồi kiểm lại ĐÚNG khung 00:00 (như người dùng vừa gõ xong và chờ xong nhịp gộp lượt gõ). */
function openAtMidnight(setup) {
  const opened = openCreate(setup);
  const { comp } = opened;
  typeOrderer(comp);
  comp.form.get('timeIn').setValue('00:00');
  comp.form.get('timeOut').setValue('00:00');
  comp.recheck();
  assert.equal(opened.w.log.checks.at(-1).checkInTime, '2026-03-10T00:00', 'tiền đề: lần kiểm gần nhất là của khung 00:00');
  assert.equal(comp.blockKey, null, 'tiền đề: nút Lưu đang mở');
  return opened;
}

test('RPC-41 thuê Theo ngày để 00:00 rồi Lưu ngay ⇒ CheckRooms chạy trên khung ĐÃ ĐỔI sang giờ chuẩn TRƯỚC khi gửi; lệnh gửi đúng khung đó (R-05-04-5 / R-05-04-23)', async () => {
  const { comp, w, closed } = openAtMidnight();
  await comp.save(false);
  const sentAt = w.log.calls.findIndex(([kind]) => kind === 'create');
  assert.ok(sentAt > 0, 'phải gửi lệnh tạo đơn');
  const lastCheck = w.log.calls.slice(0, sentAt).findLast(([kind]) => kind === 'check')[1];
  assert.deepEqual([lastCheck.checkInTime, lastCheck.checkOutTime], ['2026-03-10T14:00', '2026-03-12T12:00'], 'lần kiểm ngay trước khi gửi phải là khung sẽ lưu');
  const body = w.log.create[0];
  assert.deepEqual([body.checkInTime, body.checkOutTime], [lastCheck.checkInTime, lastCheck.checkOutTime], 'lệnh mang đúng khung đã kiểm');
  assert.deepEqual([w.log.create.length, closed.length, comp.busy], [1, 1, false]);
  comp.ngOnDestroy();
});

test('RPC-42 đổi giờ chuẩn làm phòng TRÙNG ⇒ KHÔNG gửi Create; hộp giữ mở, lỗi hiện ở DÒNG phòng, nút khoá, Lịch được nạp lại; hết trùng thì Lưu gửi được', async () => {
  const { comp, w, closed } = openAtMidnight((world) => { world.conflictWhen = (q, id) => id === 3 && q.checkInTime.endsWith('T14:00'); });
  await comp.save(false);
  assert.equal(w.log.create.length, 0, 'không được gửi khi lần kiểm trên khung mới báo phòng trùng');
  assert.deepEqual([closed.length, comp.busy, comp.saving], [0, false, null]);
  assert.deepEqual(comp.rows.map((r) => [r.id, !!r.error]), [[9, false], [3, true]], 'lỗi hiện ở đúng dòng phòng trùng (dòng 202 = Id 3; bảng xếp theo mã)');
  assert.deepEqual([comp.blockKey, comp.footNote?.tone], ['roomCheck', 'error']);
  assert.ok(w.conflicts >= 1, 'phòng đã bị chiếm ⇒ Lịch nạp lại');
  assert.equal(comp.form.get('timeIn').value, '14:00', 'ô giờ đã đổi sang giờ chuẩn (người dùng thấy đúng khung)');

  w.conflictWhen = null;   // người kia huỷ đơn
  comp.recheck();
  assert.equal(comp.blockKey, null);
  await comp.save(false);
  assert.deepEqual([w.log.create.length, closed.length], [1, 1]);
  comp.ngOnDestroy();
});

test('RPC-43 đang kiểm lại lúc bấm Lưu: nút khoá + bấm đúp không gửi hai lần, × / Huỷ không đóng; kiểm xong mới gửi MỘT lệnh; RequestId chỉ sinh khi thật sự gửi', async () => {
  let pendingAtSend = null;
  const { comp, w, closed } = openAtMidnight((world) => {
    world.createAnswer = () => { pendingAtSend = pendingOf(world).map((e) => e.requestId); return envelope({ reservationId: 77, bookingReference: 'BK-1', resultCode: 'OK', warnings: [] }); };
  });
  const check = new rxjs.Subject();
  w.checkAnswer = check;
  const first = comp.save(false);
  assert.deepEqual([comp.busy, comp.saving, comp.blockKey], [true, 'close', 'checking'], 'đặt cờ đồng bộ: nút khoá ngay');
  assert.deepEqual(pendingOf(w), [], 'đang kiểm ⇒ chưa có mã yêu cầu nào');
  const second = comp.save(false);   // bấm đúp
  assert.equal(await comp.canCloseDialog(), false, '× / Esc bị chặn khi đang lưu');
  await comp.requestClose();
  assert.equal(closed.length, 0);
  assert.equal(w.log.create.length, 0, 'chưa kiểm xong ⇒ chưa gửi');
  check.next({ status: true, data: [9, 3].map((id) => ({ roomId: id, code: String(id), guestNumber: 2, bookable: true, message: '', reasonCode: '', roomTypeId: 5, roomTypeName: 'Deluxe' })) });
  await Promise.all([first, second]);
  assert.deepEqual([w.log.create.length, closed.length, comp.busy], [1, 1, false]);
  assert.deepEqual(pendingAtSend, [w.log.create[0].requestId], 'lúc gửi: đúng MỘT mã chờ và là mã mang theo lệnh');
  assert.deepEqual(pendingOf(w), [], 'máy chủ trả OK ⇒ mã khép');
  comp.ngOnDestroy();
});

test('RPC-44 lần kiểm lại lúc Lưu bị lỗi mạng ⇒ KHÔNG gửi; khung lỗi + «Thử lại» ở khối Phòng, hộp giữ mở', async () => {
  const { comp, w, closed } = openAtMidnight();
  w.fail.check = true;
  await comp.save(false);
  assert.deepEqual([w.log.create.length, closed.length, comp.busy, comp.checkFailure, comp.blockKey], [0, 0, false, '', 'roomCheck']);
  comp.ngOnDestroy();
});

test('RPC-45 giờ đã là giờ chuẩn (không có gì để đổi) ⇒ Lưu gửi NGAY, không kiểm thêm (không thêm một vòng chờ vô ích)', async () => {
  const { comp, w } = openCreate();
  typeOrderer(comp);
  const checks = w.log.check;
  await comp.save(false);
  assert.deepEqual([w.log.check, w.log.create.length], [checks, 1]);
  comp.ngOnDestroy();
});

test('RPC-46 vừa rời ô giờ (applyStandardTimes) làm đổi giờ ⇒ khoá ghi NGAY tới khi kiểm lại xong (như mọi lần sửa khung), không đợi hết nhịp gộp lượt gõ', () => {
  const { comp } = openAtMidnight();
  comp.applyStandardTimes();
  assert.equal(comp.form.get('timeIn').value, '14:00');
  assert.equal(comp.blockKey, 'checking');
  comp.recheck();
  assert.equal(comp.blockKey, null);
  comp.ngOnDestroy();
});

test('RPC-47 khách sạn đổi giữa lúc kiểm lại TRƯỚC khi gửi ⇒ không gửi gì, chân hộp chỉ nói «đã đổi khách sạn» (không khẳng định đơn có thể đã tạo)', async () => {
  const { comp, w, closed } = openAtMidnight();
  const check = new rxjs.Subject();
  w.checkAnswer = check;
  const saving = comp.save(false);
  switchHotel(comp, w);
  check.next({ status: true, data: [9, 3].map((id) => ({ roomId: id, code: String(id), guestNumber: 2, bookable: true, message: '', reasonCode: '', roomTypeId: 5, roomTypeName: 'Deluxe' })) });
  await saving;
  assert.deepEqual([w.log.create.length, closed.length, comp.busy], [0, 0, false]);
  assert.equal(comp.footNote.text, 'room-plan.create.hotelChanged');
  comp.ngOnDestroy();
});

// ── Rà lại sau review độc lập: hẹn giờ 400 ms (nhịp gộp lượt gõ) phải NỔ THẬT, máy chủ trả CHẬM ────────────────

/**
 * Đồng hồ giả cho CẢ hẹn giờ RxJS (nhịp gộp `debounceTime(400)` của khung ở) lẫn `Date`: `tick(ms)` làm hẹn giờ nổ thật. KHÔNG huỷ hộp trước khi hẹn giờ nổ
 * (bản đầu của RPC-41…47 gọi `ngOnDestroy` nên không ca nào thấy lượt kiểm thừa 400 ms sau).
 */
async function withTimers(run) {
  destroyOpened();   // hẹn giờ THẬT của ca trước phải huỷ trước khi đồng hồ giả bật
  mock.timers.enable({ apis: ['setTimeout', 'setInterval', 'Date'], now: new Date(2026, 2, 10, 9, 41) });
  try { await run((ms) => mock.timers.tick(ms)); } finally { mock.timers.reset(); }
}

/** Như `openAtMidnight` nhưng KHÔNG gọi `recheck()` tay: để nhịp gộp lượt gõ tự nổ (`tick(450)`) như lúc người dùng gõ xong. */
function openAtMidnightTimed(tick, setup) {
  const opened = openCreate(setup);
  const { comp, w } = opened;
  typeOrderer(comp);
  comp.form.get('timeIn').setValue('00:00');
  comp.form.get('timeOut').setValue('00:00');
  tick(450);
  assert.equal(w.log.checks.at(-1).checkInTime, '2026-03-10T00:00', 'tiền đề: nhịp gộp đã kiểm khung 00:00');
  assert.equal(comp.blockKey, null, 'tiền đề: nút Lưu đang mở');
  return opened;
}

const bookable = () => ({ status: true, data: [9, 3].map((id) => ({ roomId: id, code: String(id), guestNumber: 2, bookable: true, message: '', reasonCode: '', roomTypeId: 5, roomTypeName: 'Deluxe' })) });
/** Chờ tới khi điều kiện đúng (chỉ vi tác vụ / setImmediate — không dính đồng hồ giả). */
const until = async (cond) => { for (let i = 0; i < 50 && !cond(); i += 1) await new Promise((resolve) => setImmediate(resolve)); assert.ok(cond(), 'điều kiện chờ không xảy ra'); };

test('RPC-48 CheckRooms của lần Lưu trả CHẬM hơn nhịp gộp 400 ms ⇒ không có lượt kiểm thừa thay lượt của Lưu; vẫn gửi ĐÚNG MỘT lệnh', async () => {
  await withTimers(async (tick) => {
    const { comp, w, closed } = openAtMidnightTimed(tick);
    const before = w.log.check;
    const slow = new rxjs.Subject();
    w.checkAnswer = slow;
    const saving = comp.save(false);
    tick(450);   // nhịp 400 ms do `standardize` hẹn nổ trong lúc máy chủ chưa trả
    assert.equal(w.log.check, before + 1, 'chỉ MỘT lượt kiểm — của chính lần Lưu');
    slow.next(bookable());
    await saving;
    assert.deepEqual([w.log.create.length, closed.length, comp.busy], [1, 1, false]);
    comp.ngOnDestroy();
  });
});

test('RPC-49 rời ô giờ làm đổi 00:00 ⇒ khoá ghi, rồi nhịp gộp 400 ms TỰ kiểm lại khung mới và mở khoá (không ai gọi recheck() tay)', async () => {
  await withTimers(async (tick) => {
    const { comp, w } = openAtMidnightTimed(tick);
    const before = w.log.check;
    comp.applyStandardTimes();
    assert.equal(comp.blockKey, 'checking');
    tick(300);
    assert.deepEqual([comp.blockKey, w.log.check], ['checking', before], 'chưa hết nhịp gộp: vẫn khoá, chưa kiểm');
    tick(150);
    assert.equal(w.log.check, before + 1);
    assert.deepEqual([w.log.checks.at(-1).checkInTime, comp.blockKey], ['2026-03-10T14:00', null]);
    comp.ngOnDestroy();
  });
});

test('RPC-50 đổi giờ + lệnh tới máy chủ nhưng MẤT phản hồi, phòng nay bị chính đơn đó chiếm ⇒ không lượt kiểm nào chạy sau khi gửi; nút mở; bấm lại gửi CÙNG mã và nhận ERR-DUP ⇒ đóng hộp (lessons #22)', async () => {
  await withTimers(async (tick) => {
    let answers = 0;
    const { comp, w, closed } = openAtMidnightTimed(tick, (world) => {
      world.createAnswer = () => {
        answers += 1;
        if (answers === 1) { world.taken.add(9); world.taken.add(3); return rxjs.throwError(() => new Error('Http failure response: 0 Unknown Error')); }
        return envelope({ resultCode: 'ERR-DUP', isDuplicate: true, reservationId: 77, bookingReference: 'BK-1' });
      };
    });
    await comp.save(false);
    const sentId = w.log.create[0].requestId;
    assert.deepEqual([w.log.create.length, closed.length, comp.topNote?.text, comp.busy], [1, 0, 'room-plan.create.lost', false]);
    const before = w.log.check;
    tick(450);
    assert.equal(w.log.check, before, 'sau khi lệnh đã phát KHÔNG được có lượt kiểm nào (nó sẽ thấy phòng bị chính đơn này chiếm)');
    assert.deepEqual([comp.blockKey, comp.checkErrors.length], [null, 0], 'nút Lưu vẫn mở để gửi lại đúng lệnh cũ');
    assert.deepEqual(pendingOf(w).map((e) => e.requestId), [sentId]);

    await comp.save(false);
    assert.deepEqual([w.log.create.length, w.log.create[1].requestId === sentId], [2, true]);
    assert.deepEqual([w.created.length, closed.length, pendingOf(w).length], [1, 1, 0], 'ERR-DUP của đúng lần đang làm ⇒ đóng hộp, khép mã chờ');
    comp.ngOnDestroy();
  });
});

test('RPC-51 lần kiểm lại lúc Lưu báo phòng trùng hoặc lỗi mạng ⇒ KHÔNG gửi và kho mã yêu cầu CHƯA có mã chờ nào; gửi được sau đó thì mã khép lại', async () => {
  await withTimers(async (tick) => {
    for (const bad of ['conflict', 'network']) {
      const { comp, w, closed } = openAtMidnightTimed(tick, bad === 'conflict' ? (world) => { world.conflictWhen = (q) => q.checkInTime.endsWith('T14:00'); } : undefined);
      if (bad === 'network') w.fail.check = true;
      assert.equal(pendingOf(w).length, 0);
      await comp.save(false);
      assert.deepEqual([bad, w.log.create.length, closed.length, pendingOf(w).length], [bad, 0, 0, 0], 'mã yêu cầu chỉ sinh khi thật sự gửi');
      w.fail.check = false;
      w.conflictWhen = null;
      comp.recheck();
      await comp.save(false);
      assert.deepEqual([w.log.create.length, closed.length, pendingOf(w).length], [1, 1, 0]);
      comp.ngOnDestroy();
    }
  });
});

test('RPC-52 đổi giờ lúc Lưu nhưng form còn ô sai ⇒ không gửi, KHÔNG kẹt khoá: nhịp gộp tự kiểm lại và mở nút (không ai gọi recheck() tay)', async () => {
  await withTimers(async (tick) => {
    const { comp, w } = openAtMidnightTimed(tick);
    comp.form.get('ordererFullName').setValue('');
    await comp.save(false);
    assert.deepEqual([w.log.create.length, comp.form.get('timeIn').value, comp.blockKey], [0, '14:00', 'checking']);
    tick(450);
    assert.deepEqual([comp.blockKey, w.log.checks.at(-1).checkInTime], [null, '2026-03-10T14:00']);
    comp.ngOnDestroy();
  });
});

test('RPC-53 lượt kiểm của Lưu bị lượt kiểm khác THAY giữa chừng ⇒ lần Lưu đó KHÔNG gửi (kết quả kiểm không còn chắc là của khung sẽ lưu); bấm lại thì gửi', async () => {
  await withTimers(async (tick) => {
    const { comp, w, closed } = openAtMidnightTimed(tick);
    const first = new rxjs.Subject();
    w.checkAnswer = first;
    const saving = comp.save(false);
    w.checkAnswer = null;
    comp.recheck();   // bất kỳ ai kiểm lại (vd «Thử lại») ⇒ thay lượt của Lưu
    first.next(bookable());
    await saving;
    assert.deepEqual([w.log.create.length, closed.length, comp.busy, comp.saving], [0, 0, false, null]);
    await comp.save(false);
    assert.deepEqual([w.log.create.length, closed.length], [1, 1]);
    comp.ngOnDestroy();
  });
});

test('RPC-54 lệnh đã phát đi (đang chờ phản hồi) ⇒ không bắt đầu lượt kiểm nào dù có ai gọi recheck() hoặc nhịp gộp nổ', async () => {
  await withTimers(async (tick) => {
    const reply = new rxjs.Subject();
    const { comp, w, closed } = openAtMidnightTimed(tick, (world) => { world.createAnswer = () => reply; });
    const saving = comp.save(false);
    await until(() => w.log.create.length === 1);
    const before = w.log.check;
    comp.recheck();
    tick(450);
    assert.equal(w.log.check, before);
    reply.next({ status: true, data: { reservationId: 77, bookingReference: 'BK-1', resultCode: 'OK' } });
    await saving;
    assert.deepEqual([w.log.create.length, closed.length], [1, 1]);
    comp.ngOnDestroy();
  });
});
