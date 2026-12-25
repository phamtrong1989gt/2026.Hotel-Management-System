// =============================================================================
// reservation-satellite.test.mjs — hộp vệ tinh NHÓM B của Đặt phòng (dev chốt 2026-12-03, _contracts/modules/Reservation/ui-review-ve-tinh-B.md; decisions #93):
//   (1) HÀM THUẦN reservation.satellite.util.ts — E1 kiểm ĐT / Email CHỈ khi ô đổi (R-06-04-6), trống cả hai, chỉ có ĐT (E4), màu lịch (Q6), đêm thêm / bỏ (R1), ngày theo ngày hệ thống (R2),
//       sàn rút ngày trả không quyền (R3 / UI-06-04-5), giờ rời mặc định khi gỡ khách (G2 / R-06-09-18), quốc tịch mặc định (Q9), đêm giữ theo lý do (khối Ảnh hưởng), số khách nhập (I1);
//   (2) NỐI DÂY các lỗi mức cao: S1 không hỏi hai lần · S3 câu hậu quả mới · R3 popup lý do · G2 gỡ khách không gửi giờ vào · P5 không dòng lỗi xám cuối form / nút không khoá theo lỗi · G6 không lỗi khi mở ·
//       Sửa đơn dùng validator E1 (không phoneError trần) · xem trước của MÁY CHỦ (không FE tự ước tính) · Thêm phòng gửi giá tay.
//   Đột biến thử trên BẢN SAO: đặt `RESERVATION_FE_DIR` (thư mục module). Chạy: `node --test scripts/tests/reservation-satellite.test.mjs`.
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from './_component-source.mjs';
import { join } from 'node:path';
import { loadTs, APP } from './_ts-loader.mjs';

const DIR = process.env.RESERVATION_FE_DIR || join(APP, 'features', 'main', 'reservation');
const raw = (...p) => readFileSync(join(DIR, ...p), 'utf8');
const code = (s) => s.replace(/\/\*[\s\S]*?\*\//g, '').replace(/^\s*\/\/.*$/gm, '').replace(/<!--[\s\S]*?-->/g, '');
let u;
let edit;
const cleanups = [];

before(async () => {
  const util = await loadTs(join(DIR, 'reservation.satellite.util.ts'));
  u = util.mod;
  cleanups.push(util.cleanup);
  const e = await loadTs(join(DIR, 'reservation.edit.util.ts'));
  edit = e.mod;
  cleanups.push(e.cleanup);
});
after(() => cleanups.forEach((c) => c?.()));

const BOOKED = 1;
const CHECKIN = 3;

test('E1 (R-06-04-6): ĐT / Email sai mẫu KHÔNG đổi ⇒ không báo; đổi sang sai ⇒ báo; đổi sang đúng ⇒ không báo', () => {
  assert.equal(u.contactFieldError('phone', '12ab', '12ab'), false, 'số cũ sai mẫu từ kênh bán giữ nguyên ⇒ vẫn lưu được');
  assert.equal(u.contactFieldError('phone', ' 12ab ', '12ab'), false, 'chỉ khác khoảng trắng ⇒ không coi là đổi');
  assert.equal(u.contactFieldError('phone', '12abc', '12ab'), true);
  assert.equal(u.contactFieldError('phone', '0903111222', '12ab'), false);
  assert.equal(u.contactFieldError('email', 'x@', 'x@'), false);
  assert.equal(u.contactFieldError('email', 'y@', 'x@'), true);
});

test('R-06-04-6: bản đọc có liên hệ mà sửa trống CẢ HAI ⇒ lỗi; bản đọc vốn trống ⇒ không; E4 chỉ có ĐT ⇒ cảnh báo mềm', () => {
  assert.equal(u.contactCleared('', ' ', '0903', null), true);
  assert.equal(u.contactCleared('', '', null, null), false);
  assert.equal(u.contactCleared('0903', '', '0903', 'a@b.vn'), false);
  assert.equal(u.phoneOnly('0903', ''), true);
  assert.equal(u.phoneOnly('0903', 'a@b.vn'), false);
  assert.equal(u.phoneOnly('', ''), false);
});

test('Q6: màu lịch — mã #RRGGBB là màu; giá trị cũ không phải mã màu ⇒ hiện thành chữ', () => {
  assert.equal(u.isHexColor('#1A2b3C'), true);
  assert.equal(u.isHexColor('red'), false);
  assert.equal(u.legacyColorText('đỏ'), 'đỏ');
  assert.equal(u.legacyColorText('#FF0000'), null);
  assert.equal(u.legacyColorText(''), null);
});

test('R1: đêm thêm / bỏ khi đổi khoảng ngày (thuê ngày); thuê giờ không có đêm; đêm bỏ đã ghi tiền phòng', () => {
  const d = u.stayNightDiff(0, '2026-12-03T14:00', '2026-12-06T12:00', '2026-12-03T14:00', '2026-12-05T12:00');
  assert.deepEqual(d, { added: [], removed: ['2026-12-05'] });
  const e = u.stayNightDiff(0, '2026-12-03T14:00', '2026-12-05T12:00', '2026-12-04T14:00', '2026-12-07T12:00');
  assert.deepEqual(e, { added: ['2026-12-05', '2026-12-06'], removed: ['2026-12-03'] });
  assert.deepEqual(u.stayNights(1, '2026-12-03T09:00', '2026-12-03T12:00'), []);
  assert.deepEqual(u.stayNights(0, '2026-12-31T14:00', '2027-01-02T12:00'), ['2026-12-31', '2027-01-01'], 'qua năm theo lịch');
  assert.deepEqual(u.postedRemoved(['2026-12-04', '2026-12-05'], ['2026-12-04']), ['2026-12-04']);
});

test('R2 (R-06-04-3 / -11): Booked ĐỔI ngày nhận về trước ngày HT ⇒ lỗi; không đổi ⇒ không; Checkin thuê ngày trả < ngày HT + 1 ⇒ lỗi', () => {
  assert.equal(u.bookedCheckInPast(BOOKED, true, '2026-12-02', '2026-12-03'), true);
  assert.equal(u.bookedCheckInPast(BOOKED, false, '2026-12-01', '2026-12-03'), false, 'ngày cũ đã qua mà không đổi ⇒ không tô đỏ');
  assert.equal(u.bookedCheckInPast(CHECKIN, true, '2026-12-01', '2026-12-03'), false);
  assert.equal(u.checkinCheckOutTooEarly(CHECKIN, 0, '2026-12-03', '2026-12-03'), true);
  assert.equal(u.checkinCheckOutTooEarly(CHECKIN, 0, '2026-12-04', '2026-12-03'), false);
  assert.equal(u.checkinCheckOutTooEarly(CHECKIN, 1, '2026-12-03', '2026-12-03'), false, 'thuê giờ không áp');
  assert.equal(u.checkinCheckOutTooEarly(BOOKED, 0, '2026-12-03', '2026-12-03'), false);
});

test('R3 (UI-06-04-5): không quyền rút ⇒ sàn ô Ngày trả = ngày trả hiện tại (Checkin); có quyền / Booked ⇒ không sàn', () => {
  assert.equal(u.shortenFloor(CHECKIN, false, '2026-12-06T12:00'), '2026-12-06');
  assert.equal(u.shortenFloor(CHECKIN, true, '2026-12-06T12:00'), null);
  assert.equal(u.shortenFloor(BOOKED, false, '2026-12-06T12:00'), null);
  assert.equal(u.overRoomCapacity(2, 1, 2), true);
  assert.equal(u.overRoomCapacity(2, 0, 2), false);
  assert.equal(u.overRoomCapacity(5, 5, 0), false, 'không biết sức chứa ⇒ không cảnh báo');
});

test('G2 (R-06-09-18; ĐỔI 2026-12-04 #102 mục 5): gỡ khách — giờ vào của dòng còn SAU «bây giờ» (ngày hệ thống + giờ hiện tại) ⇒ giờ rời mặc định = giờ vào; còn lại ⇒ bây giờ', () => {
  assert.equal(u.removeDefaultOut(BOOKED, '2026-12-05T14:00', '2026-12-03T10:00'), '2026-12-05T14:00');
  assert.equal(u.removeDefaultOut(BOOKED, '2026-12-01T14:00', '2026-12-03T10:00'), '2026-12-03T10:00');
  assert.equal(u.removeDefaultOut(CHECKIN, '2026-12-05T14:00', '2026-12-03T10:00'), '2026-12-05T14:00', 'ĐANG Ở mà ngày hệ thống trễ ⇒ không trước giờ vào (cùng máy chủ NotBefore)');
  assert.equal(u.removeDefaultOut(CHECKIN, '2026-12-01T14:00', '2026-12-03T10:00'), '2026-12-03T10:00');
});

test('Q9 / G3: quốc tịch mặc định Việt Nam (mã VN / VNM hoặc tên), bỏ mục Ngừng; ngày sinh trong [1900, hôm nay]', () => {
  assert.equal(u.defaultNationalityId([{ id: 3, code: 'US', name: 'Mỹ' }, { id: 7, code: 'VN', name: 'Việt Nam' }]), 7);
  assert.equal(u.defaultNationalityId([{ id: 9, code: 'X', name: 'Việt Nam' }]), 9);
  assert.equal(u.defaultNationalityId([{ id: 7, code: 'VN', status: false }]), null);
  assert.equal(u.birthdayOutOfRange('2026-12-04', '2026-12-03'), true);
  assert.equal(u.birthdayOutOfRange('1899-12-31', '2026-12-03'), true);
  assert.equal(u.birthdayOutOfRange('1990-05-01', '2026-12-03'), false);
  assert.equal(u.birthdayOutOfRange(null, '2026-12-03'), false);
});

test('Khối Ảnh hưởng: đêm giữ gom theo lý do (Posted → Manual → Past), tối đa 5 nhãn + «+n»; I1 số khách nhập = Hợp lệ + Cảnh báo', () => {
  const kept = [
    { reservationRoomId: 1, roomCode: '203', date: '2026-12-03', oldPrice: 1, reason: 'Manual' },
    { reservationRoomId: 1, roomCode: null, date: '2026-12-02', oldPrice: 1, reason: 'Past' },
    ...Array.from({ length: 6 }, (_, i) => ({ reservationRoomId: 2, roomCode: '204', date: `2026-12-1${i}`, oldPrice: 1, reason: 'Posted' })),
  ];
  const g = u.keptGroups(kept, (code) => `room{${code}}`);   // #110 C4: nhãn phòng do màn dịch (khoá reservation.label.room) — hết «P.» cứng
  assert.deepEqual(g.map((x) => [x.reason, x.count, x.more]), [['Posted', 6, 1], ['Manual', 1, 0], ['Past', 1, 0]]);
  assert.equal(g[1].labels[0], '03/12 (room{203})');
  assert.equal(u.nightLabel({ date: '2026-12-03', roomCode: '203' }), '03/12 (203)', 'không truyền nhãn ⇒ chỉ mã, không «P.» cứng');
  assert.equal(u.shortDays(['2026-12-03', '2026-12-04']), '03/12, 04/12');
  assert.deepEqual(u.importCounts({ validCount: 24, warningCount: 4, errorCount: 2 }), { apply: 28, skipped: 2 });
});

test('Thêm phòng gửi giá tay khi bật (Q5 / Q7); tắt ⇒ cả ba trường null (lệnh luôn đủ trường)', () => {
  const dto = { id: 7, status: BOOKED, updatedDate: '2026-12-01T10:20:30.123' };
  const on = edit.buildAddRoom(dto, { roomTypeId: 2, adults: 2, useManualPrice: true, manualPrice: 800000, manualPriceReason: ' khách quen ' }, '2026-12-03T14:00', '2026-12-04T12:00', '2026-12-03', 'r');
  assert.deepEqual([on.useManualPrice, on.manualPrice, on.manualPriceReason], [true, 800000, 'khách quen']);
  const off = edit.buildAddRoom(dto, { roomTypeId: 2, adults: 2, useManualPrice: false, manualPrice: 800000, manualPriceReason: 'x' }, '2026-12-03T14:00', '2026-12-04T12:00', '2026-12-03', 'r');
  assert.deepEqual([off.useManualPrice, off.manualPrice, off.manualPriceReason], [false, null, null]);
});

test('Nối dây mức cao: S1 không hỏi hai lần + S3 câu mới · xem trước của MÁY CHỦ · E1 validator · R3 popup lý do · G2 không ô giờ vào · P5 không dòng lỗi xám, nút không khoá theo lỗi', () => {
  const sensitive = code(raw('sensitive', 'reservation-sensitive-form.component.ts'));
  assert.ok(!/askConfirm\(/.test(sensitive), 'S1 / Q3: hộp nhạy cảm không mở hộp xác nhận thứ hai');
  assert.match(sensitive, /this\.service\.previewChange\(params\)/, 'GAP-3: ảnh hưởng lấy từ xem trước của máy chủ');
  assert.ok(!/priceQuote\(/.test(sensitive) && !/priceGrid\(/.test(sensitive), 'KHÔNG tự ước tính giá ở FE');
  const vi = JSON.parse(raw('i18n', 'vi.json')).reservation;
  assert.ok(!/Bạn có thực sự muốn lưu/.test(JSON.stringify(vi.sensitive.consequence)), 'S3: bỏ đuôi «Bạn có thực sự muốn lưu?»');
  assert.match(vi.sensitive.consequence.priceGroup, /đêm nhập giá tay/, 'S3: câu theo #86 (giá tay theo từng đêm)');
  assert.ok(!/nhóm nguồn khách|nhóm giá/i.test(JSON.stringify([vi.header, vi.act, vi.sensitive])), 'Q1: một tên «Nhóm đối tác»');

  const editTs = code(raw('edit', 'reservation-edit-form.component.ts'));
  assert.match(editTs, /contactFieldError\('phone', control\.value, dto\.ordererPhone\)/, 'E1: so với giá trị đã đọc');
  assert.ok(!/phoneError\(v\.ordererPhone\)/.test(editTs), 'E1: không kiểm số trần');

  const roomTs = code(raw('room', 'reservation-room-form.component.ts'));
  assert.match(roomTs, /if \(this\.shortening\) \{\s*const reason = await this\.askShortenReason\(room, checkOut!\);\s*if \(reason === null \|\| this\.afterAwaitStopped\(turn\)\) return;/, 'R3 / Q4: lý do trong MỘT popup lúc Lưu');
  assert.ok(!/askConfirm\(/.test(roomTs), 'R3: không thêm hộp xác nhận thứ hai');
  assert.ok(!/shortenStayReason/.test(code(raw('room', 'reservation-room-form.component.html'))), 'R3: bỏ ô lý do chen giữa form');

  const guestTs = code(raw('guest', 'reservation-guest-form.component.ts'));
  const guestHtml = code(raw('guest', 'reservation-guest-form.component.html'));
  assert.match(guestTs, /removeDefaultOut\(data\.room\.status, inStamp, now\)/, 'G2: giờ rời mặc định theo R-06-09-18');
  assert.match(guestTs, /const checkIn = this\.mode === 'remove' \? toStamp\(this\.data\.guest\?\.checkInTime\)/, 'G2: gỡ khách không đọc ô giờ vào');
  assert.match(guestHtml, /@default \{\s*<section class="g-card g-fg pms-card-raised">\s*<div class="g-form-row g-form-row--2" \[class\.g-mb-6\]="[^"]+">\s*<ct-field data-field="outDate"/, 'G2: hộp gỡ chỉ có Ngày rời + Giờ rời');
  assert.match(guestTs, /this\.form\.markAsUntouched\(\);\s*\/\/ G6|this\.form\.markAsUntouched\(\);/, 'G6: mở hộp không có lỗi đỏ');

  for (const f of ['edit/reservation-edit-form.component.html', 'room/reservation-room-form.component.html', 'sensitive/reservation-sensitive-form.component.html', 'guest/reservation-guest-form.component.html', 'import-guests/reservation-import-guests-form.component.html']) {
    const html = code(raw(...f.split('/')));
    assert.ok(!/<p class="g-text--muted"><mat-icon class="g-icon-baseline">info<\/mat-icon>/.test(html), `${f}: P5 — không còn dòng lỗi xám cuối form`);
    assert.ok(!/errorKey !== null/.test(html), `${f}: P5 — nút chính không khoá theo lỗi (bấm ⇒ hiện lỗi dưới ô)`);
  }
});

test('Dev chốt 2026-12-04 (decisions #100 A): hộp «Đổi đối tác» GỘP đổi nhóm — gửi nhóm ô 1, quyền đổi nhóm khoá ô, đối tác ngoài nhóm là lỗi; menu không còn «Đổi nhóm» riêng', () => {
  const ts = code(raw('sensitive', 'reservation-sensitive-form.component.ts'));
  const html = code(raw('sensitive', 'reservation-sensitive-form.component.html'));
  assert.match(ts, /buildPartner\(reservation, v\.target, v\.partnerGroupId, v\.reason, systemDay, ''\)/, 'lệnh gửi nhóm đã chọn ở ô 1');
  assert.match(ts, /get canChangeGroup\(\): boolean \{ return this\.hasRole\(this\.data\.roleKey\?\.ChangePriceGroup\); \}/, 'đổi nhóm cần THÊM quyền ChangePriceGroup');
  assert.match(ts, /if \(!this\.canChangeGroup\) this\.form\.get\('partnerGroupId'\)\?\.disable\(/, 'thiếu quyền ⇒ ô Nhóm khoá ở nhóm hiện tại');
  assert.match(ts, /params\['partnerGroupId'\] = intOrNull\(this\.form\.getRawValue\(\)\.partnerGroupId\)/, 'xem trước gửi nhóm đã chọn');
  // 2026-12-05 (UL31 — Validate = CHỈ lõi): đối tác ngoài nhóm = VALIDATOR của ô Đối tác (khoá notInGroup) ⇒ form invalid ⇒ không lưu, lõi hiện lỗi + nhảy tới ô
  assert.match(ts, /\(c\) => this\.notInGroupIssue\(c\)\]\);/, 'đối tác ngoài nhóm = lỗi của ô Đối tác');
  assert.match(ts, /this\.mode === 'partner' && !!this\.preview\?\.partnerOutsideGroup && !!intOrNull\(control\.value\) \? \{ notInGroup: \{ messageKey: 'reservation\.sensitive\.err\.notInGroup' \} \} : null;/);
  assert.match(ts, /if \(this\.form\.invalid\) \{ await this\.revealFieldErrors\(\); return; \}/, 'đối tác ngoài nhóm ⇒ không lưu');
  assert.ok(!/get errorKey\(|\battempted\b/.test(ts), 'không getter «lỗi đầu», không cờ attempted');
  assert.match(html, /data-field="partnerGroupId"[^>]*\[options\]="controlOptions\.partnerGroupId"/);
  // 2026-12-05: ô Đối tác gắn control bằng [fieldControl] của lõi ⇒ lõi TỰ hiện lỗi (bắt buộc mang câu riêng · trùng · ngoài nhóm) + host ng-invalid; màn KHÔNG tự tính câu lỗi
  assert.match(html, /\[fieldControl\]="form\.get\('target'\)"/);
  assert.ok(!/\[errorText\]|partnerFieldError|get partnerError/.test(html + ts), 'không còn câu lỗi tự tính cho ô Đối tác');
  assert.match(ts, /requiredWithMessage\('reservation\.sensitive\.err\.target'\)/,'bắt buộc giữ câu «Chọn giá trị mới»');
  const detailTs = code(raw('detail', 'reservation-detail.component.ts'));
  const detailHtml = code(raw('detail', 'reservation-detail.component.html'));
  assert.ok(!/openSensitive\('priceGroup'\)/.test(detailTs + detailHtml), 'menu ⋮ / thẻ Thông tin đơn không còn «Đổi nhóm» riêng');
  // v2 V2-14 (decisions #108): bỏ nút «Đổi đối tác» trong tab Thông tin đơn — MỘT lối vào ở menu ⋮ đầu hộp
  assert.match(detailTs, /\{ icon: 'handshake', out: false, label: t\('reservation\.header\.partner'\), show: this\.partnerAllowed, disabled: this\.editing, click: \(\) => this\.openSensitive\('partner'\) \}/);
  assert.ok(!/openSensitive\('partner'\)/.test(detailHtml), 'tab Thông tin đơn không lặp nút');
  const e = edit.buildPartner({ id: 7, status: 1, updatedDate: null }, 5, 3, ' lý do ', '2026-12-04', 'r');
  assert.deepEqual([e.partnerId, e.partnerGroupId, e.reason], [5, 3, 'lý do']);
});

test('Dev chốt 2026-12-04 (decisions #100 B): ô «Trạng thái đơn» ở dải đầu — pill CÙNG bảng danh sách + đếm phòng-đơn bỏ số 0; header không lặp pill', () => {
  assert.deepEqual(u.roomStatusCounts({ booked: 2, checkin: 1, checkout: 0, cancelOrNoShow: 0 }), [{ key: 'checkin', n: 1 }, { key: 'booked', n: 2 }]);
  assert.deepEqual(u.roomStatusCounts({ booked: 0, checkin: 0, checkout: 3, cancelOrNoShow: 1 }), [{ key: 'checkout', n: 3 }, { key: 'cancel', n: 1 }]);
  assert.deepEqual(u.roomStatusCounts(null), []);
  const html = code(raw('detail', 'reservation-detail.component.html'));
  const band = html.slice(html.indexOf('rv-band"'));
  assert.ok(band.indexOf('data-band="status"') >= 0 && band.indexOf('data-band="status"') < band.indexOf("'reservation.band.partner'"), 'trạng thái ở khối ĐẦU của dải (cạnh tên người đặt), trước đối tác');
  assert.match(band, /<span class="g-status g-status--sm" data-band="status" \[ngClass\]="statusTone\(reservation\.status\)"[^>]*>[^<]*<mat-icon[^>]*>\{\{ statusIcon\(reservation\.status\) \}\}<\/mat-icon>\{\{ statusPillText \}\}/);
  const head = html.slice(0, html.indexOf('header-actions'));
  assert.ok(!/statusTone\(reservation\.status\)/.test(head), 'đầu hộp không lặp pill trạng thái');
  const ts = code(raw('detail', 'reservation-detail.component.ts'));
  assert.match(ts, /RESERVATION_STATUS_PILL\[this\.reservation\?\.status \?\? -1\]/, 'nhãn ngắn cùng bảng danh sách');
  assert.match(ts, /\.rv-band \{ display: flex; flex-flow: row wrap;/, 'v3.12: dải đầu ba khối');
});
