// =============================================================================
// room-plan-create.test.mjs — TEST HÀNH VI của hộp «Tạo đơn» mở từ Sơ đồ phòng (F-05-04; theo rà độc lập 2026-12-09): chạy LỚP THẬT của hộp (xem `_rp-create-harness.mjs`).
//   Chạy: `npm run check:unit` hoặc `node --test scripts/tests/room-plan-create.test.mjs`.
// =============================================================================

import test from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import { openCreate, rxjs, typeOrderer } from './_rp-create-harness.mjs';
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

for (const [where, event, sends] of [
  ['ở ô một dòng', { target: { tagName: 'INPUT' } }, 1],
  ['ở ô ghi chú', { target: { tagName: 'TEXTAREA' } }, 0],
  ['đã được danh sách / lịch dùng', { target: { tagName: 'INPUT' }, defaultPrevented: true }, 0],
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
