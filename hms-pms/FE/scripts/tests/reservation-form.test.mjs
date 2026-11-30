// =============================================================================
// reservation-form.test.mjs — canh form TẠO ĐƠN (F-06-02), KHÁCH TRONG PHÒNG (F-06-09) và XUẤT (F-06-01 M4) của module Đặt phòng (#28 đợt 1):
//   (1) hàm thuần reservation.form.util.ts: kiểm cùng luật máy chủ (người đặt, điện thoại / email, CF-10 đúng bằng vẫn tạo được, giá nhập tay cần lý do, HoldUntil), thân lệnh LUÔN đủ trường (lessons #13), cận giờ khách (sáu câu),
//   khách cuối của phòng-đơn Checkin, tick Không có giấy tờ; (2) nối dây: tên trường lệnh FE ⇔ Command BE (FE ⊆ BE và PHỦ HẾT trừ trường BE ghi chú «FE chưa dùng»), service ⇔ controller, nút «Thêm mới» có quyền Create.
//   Giới hạn nói thẳng: KHÔNG dựng component / gọi BE. Đột biến thử trên BẢN SAO: `RESERVATION_FE_DIR`, `RESERVATION_WIRING_DIR`.
//   Chạy: `node --test scripts/tests/reservation-form.test.mjs`.
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import { APP, ROOT, loadTs } from './_ts-loader.mjs';

const DIR = process.env.RESERVATION_FE_DIR || join(APP, 'features', 'main', 'reservation');
const BE = join(ROOT, '..', 'BE', 'Modules', 'App.Modules.PMS');
const lower = (s) => s.charAt(0).toLowerCase() + s.slice(1);
const props = (cs) => [...cs.matchAll(/public [\w<>?\[\], ]+ (\w+) \{ get; set; \}/g)].map((m) => lower(m[1]));
const raw = (...p) => readFileSync(join(...p), 'utf8');
const ifaceKeys = (model, name) => [...model.match(new RegExp(`interface ${name} \\{([^}]*)\\}`))[1].matchAll(/(\w+)\??:/g)].map((m) => m[1]);
let u;
const cleanups = [];

before(async () => {
  const util = await loadTs(join(DIR, 'reservation.form.util.ts'));
  const cmd = await loadTs(join(DIR, 'reservation.command.model.ts'));
  const model = await loadTs(join(DIR, 'reservation.model.ts'));
  u = util.mod;
  cleanups.push(util.cleanup, cmd.cleanup, model.cleanup);
});
after(() => cleanups.forEach((c) => c?.()));

const line = (over = {}) => ({ roomTypeId: 1, count: 1, adults: null, checkInTime: null, checkOutTime: null, useManualPrice: false, manualPrice: null, manualPriceReason: '', ...over });
const draft = (over = {}) => ({
  partnerId: 1, paymentId: 1, rentalType: 0, ordererFullName: 'Nguyễn A', ordererPhone: '0903111222', ordererEmail: '', checkInTime: '2026-11-21T14:00', checkOutTime: '2026-11-23T12:00',
  isHold: false, holdUntil: null, lines: [line()], ...over,
});
const NOW = '2026-11-21T10:00';

test('Tạo đơn: thứ tự lỗi như máy chủ — đối tác, thanh toán, thuê, tên, điện thoại, email, liên hệ', () => {
  assert.equal(u.firstCreateError(draft(), 100, NOW), null);
  assert.equal(u.firstCreateError(draft({ partnerId: null }), 100, NOW), 'partner');
  assert.equal(u.firstCreateError(draft({ paymentId: null }), 100, NOW), 'payment');
  assert.equal(u.firstCreateError(draft({ rentalType: null }), 100, NOW), 'rental');
  assert.equal(u.firstCreateError(draft({ ordererFullName: '  ' }), 100, NOW), 'name');
  assert.equal(u.firstCreateError(draft({ ordererPhone: '090a' }), 100, NOW), 'phone');
  assert.equal(u.firstCreateError(draft({ ordererEmail: 'a@b' }), 100, NOW), 'email');
  assert.equal(u.firstCreateError(draft({ ordererPhone: ' ', ordererEmail: ' ' }), 100, NOW), 'contact', 'thiếu cả điện thoại và email');
  assert.equal(u.firstCreateError(draft({ ordererPhone: '', ordererEmail: 'a@b.vn' }), 100, NOW), null, 'chỉ email cũng được');
});

test('Tạo đơn: CF-10 đúng bằng vẫn tạo được, 101 bị chặn; dòng / số phòng / ngày', () => {
  const many = (n) => draft({ lines: [line({ count: n })] });
  assert.equal(u.firstCreateError(many(100), 100, NOW), null);
  assert.equal(u.firstCreateError(many(101), 100, NOW), 'limit');
  assert.equal(u.firstCreateError(draft({ lines: [] }), 100, NOW), 'lines');
  assert.equal(u.firstCreateError(draft({ lines: [line({ count: 0 })] }), 100, NOW), 'count');
  assert.equal(u.firstCreateError(draft({ lines: [line({ adults: 101 })] }), 100, NOW), 'adults');
  assert.equal(u.firstCreateError(draft({ checkOutTime: '2026-11-21T18:00' }), 100, NOW), 'stayOrder', 'thuê ngày: ngày trả phải sau ngày nhận');
  assert.equal(u.firstCreateError(draft({ rentalType: 1, checkOutTime: '2026-11-21T18:00' }), 100, NOW), null, 'thuê giờ: cùng ngày được');
  assert.equal(u.firstCreateError(draft({ rentalType: 1, checkOutTime: '2026-11-21T13:00' }), 100, NOW), 'stayOrder');
  assert.equal(u.totalRooms([{ count: 2 }, { count: '3' }, { count: 0 }]), 5);
});

test('Tạo đơn: giá nhập tay cần lý do + số nguyên 0…9.999.999.999.999, không áp thuê giờ; HoldUntil không ở quá khứ', () => {
  const manual = (over) => draft({ lines: [line({ useManualPrice: true, manualPrice: 500000, manualPriceReason: 'Khách quen', ...over })] });
  assert.equal(u.firstCreateError(manual({}), 100, NOW), null);
  assert.equal(u.firstCreateError(manual({ manualPriceReason: '  ' }), 100, NOW), 'manualReason');
  assert.equal(u.firstCreateError(manual({ manualPrice: -1 }), 100, NOW), 'manualPrice');
  assert.equal(u.firstCreateError(manual({ manualPrice: 10_000_000_000_000 }), 100, NOW), 'manualPrice');
  assert.equal(u.firstCreateError(manual({ manualPrice: 0 }), 100, NOW), null, 'giá 0 được phép kèm lý do');
  assert.equal(u.firstCreateError({ ...manual({}), rentalType: 1 }, 100, NOW), 'manualHour');
  assert.equal(u.firstCreateError(draft({ isHold: true, holdUntil: '2026-11-21T09:00' }), 100, NOW), 'holdPast');
  assert.equal(u.firstCreateError(draft({ isHold: false, holdUntil: '2026-11-21T09:00' }), 100, NOW), null, 'không tạm giữ thì HoldUntil bị bỏ qua');
});

test('Thân lệnh tạo đơn LUÔN đủ trường kể cả bool; không tạm giữ ⇒ holdUntil null', () => {
  const p = u.buildCreatePayload({ partnerId: 1, paymentId: 2, rentalType: 0, ordererFullName: ' A ', isHold: false, holdUntil: '2026-11-22T10:00', checkInTime: '2026-11-21T14:00', checkOutTime: '2026-11-22T12:00' }, [], 'r1');
  const keys = Object.keys(p).sort();
  for (const k of ['isVisitors', 'autoMoveToMain', 'isHold', 'isBreakfast', 'holdUntil', 'lines', 'requestId', 'partnerGroupId', 'ordererCustomerId']) assert.ok(keys.includes(k), `có ${k}`);
  assert.equal(p.isHold, false);
  assert.equal(p.isVisitors, false);
  assert.equal(p.holdUntil, null);
  assert.equal(p.ordererFullName, 'A');
  const l = u.buildLine(line({ useManualPrice: false, manualPrice: 5, manualPriceReason: 'x' }));
  assert.equal(l.manualPrice, null, 'tắt giá nhập tay thì không gửi giá / lý do');
  assert.equal(l.manualPriceReason, null);
});

test('Tổng ước tính một dòng: đủ giá mọi đêm mới tính, thiếu một đêm ⇒ null', () => {
  assert.equal(u.lineTotal([{ price: 100 }, { price: 200 }], 2), 600);
  assert.equal(u.lineTotal([{ price: 100 }, { price: null }], 2), null);
  assert.equal(u.lineTotal([], 2), null);
});

test('Cận giờ khách: sáu câu theo trạng thái phòng-đơn', () => {
  const booked = { status: 1, checkInTime: '2026-11-21T14:00:00', checkOutTime: '2026-11-23T12:00:00' };
  const inRoom = { status: 3, checkInTime: '2026-11-21T14:00:00', checkOutTime: '2026-11-23T12:00:00', actualCheckInTime: '2026-11-21T14:05:00' };
  const now = '2026-11-22T10:00';
  assert.equal(u.guestTimeError(booked, '2026-11-21T14:00', null, now), null);
  assert.equal(u.guestTimeError(booked, '2026-11-24T10:00', null, now), 'inAfterPlanned');
  assert.equal(u.guestTimeError(booked, '2026-11-20T10:00', null, now), 'inBeforeArrival');
  assert.equal(u.guestTimeError(inRoom, '2026-11-22T11:00', null, now), 'inAfterNow');
  assert.equal(u.guestTimeError(inRoom, '2026-11-21T15:00', '2026-11-22T11:00', now), 'outAfterNow');
  assert.equal(u.guestTimeError(inRoom, '2026-11-21T15:00', '2026-11-21T14:00', now), 'outBeforeIn');
  assert.equal(u.guestTimeError(booked, '2026-11-21T15:00', '2026-11-24T12:00', now), 'outAfterPlanned');
});

test('Khách cuối của phòng-đơn Checkin không gỡ được; phòng Booked gỡ hết được', () => {
  const guests = [{ id: 1, checkOutTime: null }, { id: 2, checkOutTime: '2026-11-21T20:00' }];
  assert.equal(u.isLastGuest(guests, 1, 3), true);
  assert.equal(u.isLastGuest([...guests, { id: 3, checkOutTime: null }], 1, 3), false);
  assert.equal(u.isLastGuest(guests, 1, 1), false);
});

test('Tick Không có giấy tờ: bật cho khách ĐÃ Đủ bị khoá, tắt luôn được; lệnh mang bool THẬT', () => {
  assert.equal(u.canToggleNoId('Enough', true), false);
  assert.equal(u.canToggleNoId('Missing', true), true);
  assert.equal(u.canToggleNoId('Enough', false), true);
  const p = u.buildToggleNoId(5, true, ' lý do ', 1, 'r1');
  assert.deepEqual(Object.keys(p).sort(), ['expectedStatus', 'noIdDocument', 'reason', 'requestId', 'reservationRoomCustomerId']);
  assert.equal(p.noIdDocument, true);
  assert.equal(p.reason, 'lý do');
  assert.equal(u.buildToggleNoId(5, false, null, 1, 'r').noIdDocument, false, 'false được GIỮ, không bỏ trường');
});

test('Thêm khách mới: có số giấy tờ thì PHẢI có loại, trống số thì loại bị bỏ; bool đồng ý luôn có', () => {
  assert.equal(u.idTypeRequired('079', null), true);
  assert.equal(u.idTypeRequired('', null), false);
  assert.equal(u.idTypeRequired('079', 0), false, 'loại 0 (CCCD) là giá trị HỢP LỆ');
  const p = u.buildAddNewGuest(7, { fullName: ' B ', sex: 1, nationalityId: 1, identificationCard: '', identificationType: 2, grantEmailConsent: true }, 1, false, 'r1');
  assert.equal(p.identificationType, null);
  assert.equal(p.grantSmsConsent, false);
  assert.equal(p.grantEmailConsent, true);
  assert.equal(p.forceCreate, false);
  assert.equal(u.buildAddNewGuest(7, { fullName: 'B', identificationCard: '079', identificationType: 0 }, 1, true, 'r2').forceCreate, true);
});

test('Xuất: khoá khi bộ lọc trả hơn CF-10 dòng hoặc không có dòng; lý do cắt ≤ 500', () => {
  assert.equal(u.exportBlocked(101, 100), true);
  assert.equal(u.exportBlocked(0, 100), true);
  assert.equal(u.exportBlocked(100, 100), false);
  assert.equal(u.buildExport(3, {}, '  ').reason, null);
  assert.equal(u.buildExport(3, {}, 'x'.repeat(600)).reason.length, 500);
});

test('Nối dây: tên trường lệnh FE ⇔ Command BE (FE ⊆ BE, phủ hết trừ trường FE chưa dùng)', () => {
  const model = raw(DIR, 'reservation.command.model.ts');
  const cmd = (n) => props(raw(BE, 'Application', 'Command', `${n}.cs`));
  const base = [...raw(BE, 'Application', 'Command', 'CustomerInputCommand.cs').matchAll(/public [\w<>?]+ (\w+)\s*(?:\{ get|\r?\n\s*\{)/g)].map((m) => lower(m[1]));
  const cases = [
    ['CreateReservationPayload', cmd('CreateReservationCommand'), []],
    ['CreateReservationLinePayload', cmd('CreateReservationRoomLine'), ['manualPrices']],
    ['AddGuestPayload', cmd('AddGuestCommand'), []],
    ['UpdateGuestTimePayload', cmd('UpdateGuestTimeCommand'), []],
    ['RemoveGuestPayload', cmd('RemoveGuestCommand'), []],
    ['ToggleNoIdPayload', cmd('ToggleNoIdDocumentCommand'), []],
    ['AddNewGuestPayload', [...cmd('AddNewGuestCommand'), ...base], ['careStaffId']],
  ];
  for (const [iface, be, skip] of cases) {
    const fe = ifaceKeys(model, iface).sort();
    for (const k of fe) assert.ok(be.includes(k), `${iface}.${k} có ở BE`);
    for (const k of be) if (!skip.includes(k)) assert.ok(fe.includes(k), `${iface} phủ ${k} (client bỏ trường không đổi cờ — lessons #13)`);
  }
  const exp = ifaceKeys(model, 'ExportRoomsPayload');
  const be = [...cmd('ReservationRoomExportCommand'), ...cmd('ReservationRoomSearchCommand')];
  for (const k of exp) assert.ok(be.includes(k), `ExportRoomsPayload.${k} có ở BE`);
});

test('Service ⇔ controller: các đường dẫn mới có thật; nút «Thêm mới» gắn quyền Create', () => {
  const svc = raw(DIR, 'reservation.service.ts');
  const ctl = raw(BE, 'Controllers', 'ReservationController.cs');
  for (const p of ['GetFormContext', 'GetAvailability', 'GetPriceQuote', 'CreateReservation', 'AddGuest', 'AddNewGuest', 'UpdateGuestTime', 'RemoveGuest', 'ToggleNoIdDocument', 'ExportRooms']) {
    assert.ok(svc.includes(`'/${p}'`), `service gọi ${p}`);
    assert.ok(ctl.includes(`"${p}"`), `controller có ${p}`);
  }
  const list = raw(DIR, 'reservation.component.ts');
  assert.ok(/pageBtn\('add'[\s\S]{0,200}role: this\.roleKey\.Create/.test(list), 'nút Thêm mới theo quyền Create');
});
