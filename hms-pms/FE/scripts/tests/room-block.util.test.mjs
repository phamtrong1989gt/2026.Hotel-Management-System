// =============================================================================
// room-block.util.test.mjs — canh các HÀM THUẦN của module RoomBlock (Khoá phòng; src/app/features/main/room-block/room-block.util.ts + room-block.model.ts):
//   (1) ngày chỉ-NGÀY `yyyy-MM-dd` KHÔNG lệch múi giờ (UI-02-06-4), ngày hệ thống đọc từ GetSystemDate (R-02-06-4), cộng ngày / so ngày;
//   (2) kiểm form Khoá (R-02-06-2…5) và Gia hạn (R-02-06-17 / 18) — mỗi khoá lỗi có ca cạnh biên (bằng ngày hệ thống / bằng ngày bắt đầu / đúng 500 ký tự);
//   (3) thân lệnh luôn ĐỦ trường, trống = null tường minh, KHÔNG âm thầm 0 / OutOfOrder (lessons #13); OutOfService ⇒ ngày cuối null; thân Đóng chỉ có Id (R-02-06-10); thân hàng loạt KHÔNG khoá idempotency do FE sinh (lessons #12);
//   (4) kết quả Khoá / Gia hạn: ERR-DUP = THÀNH CÔNG (decisions #13), ERR-STATE ⇒ RequestId MỚI, lỗi khác GIỮ RequestId (decisions #23), cảnh báo M5;
//   (5) nút dòng theo trạng thái (Gia hạn chỉ OutOfOrder chưa đóng · Mở khoá chỉ chưa đóng) và nhãn Trạng thái dẫn ra (Quá hạn dự kiến); (6) quyền riêng của controller RoomBlock FAIL-CLOSED và KHỚP api.yaml; (7) i18n vi / en cùng bộ khoá lá.
//   Nguồn kiểm: room-block.util.ts nạp bằng `typescript.transpileModule` (scripts/tests/_ts-loader.mjs; KHÔNG Angular / DOM). Giới hạn nói thẳng: KHÔNG dựng component / gọi BE / xem trình duyệt — hình dạng thật trên trình duyệt: CHƯA KIỂM.
//   Đột biến thử trên BẢN SAO (không sửa mã thật): đặt `ROOM_BLOCK_FE_DIR` trỏ tới bản sao thư mục module đã bị phá — mỗi ca khẳng định có ít nhất một đột biến làm nó đỏ (xem báo cáo gen-module).
//   Chạy: `npm run check:unit` (thuộc chuỗi `npm run check`) hoặc `node --test scripts/tests/room-block.util.test.mjs`.
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { existsSync, readFileSync } from 'node:fs';
import { join, resolve } from 'node:path';
import { APP, ROOT, loadTs } from './_ts-loader.mjs';

const DIR = process.env.ROOM_BLOCK_FE_DIR || join(APP, 'features', 'main', 'room-block');
let util;
let model;
let cleanups = [];

before(async () => {
  const u = await loadTs(join(DIR, 'room-block.util.ts'));
  const m = await loadTs(join(DIR, 'room-block.model.ts'));
  util = u.mod; model = m.mod;
  cleanups = [u.cleanup, m.cleanup];
});

after(() => cleanups.forEach((fn) => fn?.()));

/** Khoá lá của một đối tượng i18n lồng nhau (đường dẫn chấm), đã sắp. */
const leaves = (obj, prefix = '') => Object.entries(obj).flatMap(([k, v]) => (v !== null && typeof v === 'object' ? leaves(v, `${prefix}${k}.`) : [`${prefix}${k}`])).sort();
const i18n = (lang) => JSON.parse(readFileSync(join(DIR, 'i18n', `${lang}.json`), 'utf8'));
const SYS = '2026-11-23';
const form = (over = {}) => ({ type: 0, reason: 'Hỏng điều hoà', startDate: new Date(2026, 10, 23), plannedEndDate: new Date(2026, 10, 25), ...over });

test('ngày chỉ-NGÀY: Date địa phương 00:00 ⇒ yyyy-MM-dd KHÔNG lệch múi giờ; chuỗi máy chủ lấy đúng phần ngày; ngày không có thật / rác ⇒ null; chuyển đi-về giữ nguyên', () => {
  assert.equal(util.toDateOnlyString(new Date(2026, 10, 23, 0, 0, 0)), '2026-11-23');
  assert.equal(util.toDateOnlyString(new Date(2026, 0, 1, 23, 59, 59)), '2026-01-01');
  assert.equal(util.toDateOnlyString('2026-11-23T00:00:00'), '2026-11-23');
  assert.equal(util.toDateOnlyString('2026-11-23 00:00:00'), '2026-11-23');
  assert.equal(util.toDateOnlyString('2026-02-30'), null);
  assert.equal(util.toDateOnlyString('23/11/2026'), null);
  assert.equal(util.toDateOnlyString(''), null);
  assert.equal(util.toDateOnlyString(null), null);
  assert.equal(util.toDateOnlyString(new Date('x')), null);
  const d = util.dateOnlyToDate('2026-12-31');
  assert.deepEqual([d.getFullYear(), d.getMonth(), d.getDate(), d.getHours()], [2026, 11, 31, 0]);
  assert.equal(util.dateOnlyToDate('rác'), null);
  assert.equal(util.formatDmy('2026-11-03T00:00:00'), '03/11/2026');
  assert.equal(util.formatDmy(null), '');
});

test('cộng / so ngày: addDays qua tháng + năm + năm nhuận; maxDate chọn ngày lớn hơn, thiếu một phía ⇒ phía còn lại', () => {
  assert.equal(util.addDays('2026-11-30', 1), '2026-12-01');
  assert.equal(util.addDays('2026-12-31', 1), '2027-01-01');
  assert.equal(util.addDays('2028-02-28', 1), '2028-02-29');
  assert.equal(util.addDays('2026-11-23', -1), '2026-11-22');
  assert.equal(util.addDays('x', 1), null);
  assert.equal(util.maxDate('2026-11-23', '2026-11-25'), '2026-11-25');
  assert.equal(util.maxDate('2026-12-01', '2026-11-25'), '2026-12-01');
  assert.equal(util.maxDate(null, '2026-11-25'), '2026-11-25');
  assert.equal(util.maxDate('2026-11-25', null), '2026-11-25');
  assert.equal(util.maxDate(null, null), null);
});

test('ngày hệ thống từ GetSystemDate: đọc `data.date`; thiếu / lạ ⇒ null (hộp coi như CHƯA có ngày hệ thống, khoá Lưu — R-02-06-4, KHÔNG dùng đồng hồ máy)', () => {
  assert.equal(util.systemDateOf({ date: '2026-11-23T00:00:00' }), '2026-11-23');
  assert.equal(util.systemDateOf({ date: '' }), null);
  assert.equal(util.systemDateOf({}), null);
  assert.equal(util.systemDateOf(null), null);
  assert.equal(util.systemDateOf('2026-11-23'), null);
});

test('Loại khoá: chỉ 0 / 1 (kể cả chuỗi từ ô chọn); lạ / trống / âm ⇒ null; ngày cuối BẮT BUỘC chỉ khi OutOfOrder', () => {
  assert.equal(util.blockTypeOf(0), 0);
  assert.equal(util.blockTypeOf('1'), 1);
  for (const bad of [2, -1, null, undefined, '', 'x', 0.5]) assert.equal(util.blockTypeOf(bad), null, String(bad));
  assert.equal(util.plannedEndRequired(0), true);
  assert.equal(util.plannedEndRequired(1), false);
  assert.equal(util.plannedEndRequired(null), false);
});

test('RequestId: có giá trị, ≤ 64 ký tự, mỗi lần một mã khác; nguồn trả quá dài ⇒ cắt 64; nguồn trả rỗng ⇒ vẫn có mã', () => {
  const a = util.newRequestId();
  const b = util.newRequestId();
  assert.ok(a.length >= 1 && a.length <= model.ROOM_BLOCK_REQUEST_ID_MAX);
  assert.notEqual(a, b);
  assert.equal(util.newRequestId(() => 'x'.repeat(100)).length, 64);
  assert.ok(util.newRequestId(() => '   ').length >= 1);
});

test('kiểm form Khoá: hợp lệ ⇒ không lỗi (OutOfOrder đủ ngày, OutOfService không ngày cuối); mỗi khoá lỗi có ca riêng', () => {
  assert.deepEqual(util.validateBlockForm(form(), SYS), {});
  assert.deepEqual(util.validateBlockForm(form({ type: 1, plannedEndDate: null }), SYS), {});
  assert.equal(util.validateBlockForm(form({ type: null }), SYS).type, 'typeRequired');
  assert.equal(util.validateBlockForm(form({ type: 2 }), SYS).type, 'typeRequired');
  assert.equal(util.validateBlockForm(form({ reason: '   ' }), SYS).reason, 'reasonRequired');
  assert.equal(util.validateBlockForm(form({ reason: null }), SYS).reason, 'reasonRequired');
  assert.equal(util.validateBlockForm(form({ reason: 'x'.repeat(501) }), SYS).reason, 'reasonTooLong');
  assert.equal(util.validateBlockForm(form({ startDate: null }), SYS).startDate, 'startRequired');
  assert.equal(util.validateBlockForm(form({ startDate: new Date(2026, 10, 22) }), SYS).startDate, 'startBeforeSystem');
  assert.equal(util.validateBlockForm(form({ plannedEndDate: null }), SYS).plannedEndDate, 'plannedRequired');
  assert.equal(util.validateBlockForm(form({ startDate: new Date(2026, 10, 25), plannedEndDate: new Date(2026, 10, 24) }), SYS).plannedEndDate, 'plannedBeforeStart');
  assert.equal(util.validateBlockForm(form({ type: 1, plannedEndDate: new Date(2026, 10, 25) }), SYS).plannedEndDate, 'plannedNotAllowed');
});

test('kiểm form Khoá — CẠNH BIÊN: ngày bắt đầu BẰNG ngày hệ thống hợp lệ; ngày cuối BẰNG ngày bắt đầu hợp lệ; lý do ĐÚNG 500 hợp lệ; lý do 500 + khoảng trắng đầu / cuối vẫn hợp lệ (cắt trước khi đếm)', () => {
  assert.equal(util.validateBlockForm(form({ plannedEndDate: new Date(2026, 10, 23) }), SYS).plannedEndDate, undefined);
  assert.equal(util.validateBlockForm(form({ startDate: new Date(2026, 10, 23) }), SYS).startDate, undefined);
  assert.equal(util.validateBlockForm(form({ reason: 'x'.repeat(500) }), SYS).reason, undefined);
  assert.equal(util.validateBlockForm(form({ reason: `  ${'x'.repeat(500)}  ` }), SYS).reason, undefined);
});

test('chưa biết ngày hệ thống ⇒ lỗi `noSystemDate` ở ô Ngày bắt đầu (khoá Lưu — fail-closed), KHÔNG rơi về đồng hồ máy', () => {
  assert.equal(util.validateBlockForm(form(), null).startDate, 'noSystemDate');
  assert.equal(util.validateExtendForm({ reason: 'a', newPlannedEndDate: new Date(2026, 10, 30) }, '2026-11-25', null).newPlannedEndDate, 'noSystemDate');
  // ngày bắt đầu TRỐNG vẫn là «bắt buộc» (không phải noSystemDate)
  assert.equal(util.validateBlockForm(form({ startDate: null }), null).startDate, 'startRequired');
});

test('kiểm form Gia hạn: ngày mới LỚN HƠN ngày cuối hiện tại (bằng ⇒ lỗi) và KHÔNG trước ngày hệ thống; lý do kế thừa bắt buộc ≤ 500; khoá cũ không có ngày cuối ⇒ chỉ cần không trước ngày hệ thống', () => {
  const v = (over = {}) => ({ reason: 'Hỏng điều hoà', newPlannedEndDate: new Date(2026, 10, 30), ...over });
  assert.deepEqual(util.validateExtendForm(v(), '2026-11-25T00:00:00', SYS), {});
  assert.equal(util.validateExtendForm(v({ newPlannedEndDate: new Date(2026, 10, 25) }), '2026-11-25', SYS).newPlannedEndDate, 'newEndNotAfterCurrent');
  assert.equal(util.validateExtendForm(v({ newPlannedEndDate: new Date(2026, 10, 24) }), '2026-11-25', SYS).newPlannedEndDate, 'newEndNotAfterCurrent');
  assert.equal(util.validateExtendForm(v({ newPlannedEndDate: new Date(2026, 10, 26) }), '2026-11-25', SYS).newPlannedEndDate, undefined);
  assert.equal(util.validateExtendForm(v({ newPlannedEndDate: new Date(2026, 10, 22) }), '2026-11-20', SYS).newPlannedEndDate, 'newEndBeforeSystem');
  assert.equal(util.validateExtendForm(v({ newPlannedEndDate: new Date(2026, 10, 23) }), '2026-11-20', SYS).newPlannedEndDate, undefined);
  assert.equal(util.validateExtendForm(v({ newPlannedEndDate: null }), '2026-11-25', SYS).newPlannedEndDate, 'newEndRequired');
  assert.equal(util.validateExtendForm(v({ reason: ' ' }), '2026-11-25', SYS).reason, 'reasonRequired');
  assert.equal(util.validateExtendForm(v({ reason: 'x'.repeat(501) }), '2026-11-25', SYS).reason, 'reasonTooLong');
  assert.equal(util.validateExtendForm(v({ newPlannedEndDate: new Date(2026, 10, 24) }), null, SYS).newPlannedEndDate, undefined);
});

test('validator THEO Ô (UL34): khoá «…Required» ⇒ `required: { messageKey }` (đè `required: true` khi đứng sau Validators.required); khoá khác ⇒ `roomBlockRule`; ô chưa gắn nhóm ⇒ null; đọc ngày hệ thống HIỆN TẠI mỗi lần kiểm', () => {
  assert.equal(util.fieldRuleError(undefined), null);
  assert.deepEqual(util.fieldRuleError('startRequired'), { required: { messageKey: 'room-block.err.startRequired' } });
  assert.deepEqual(util.fieldRuleError('plannedBeforeStart'), { roomBlockRule: { messageKey: 'room-block.err.plannedBeforeStart' } });
  const ctl = (raw) => ({ parent: { getRawValue: () => raw } });
  let sys = SYS;
  const start = util.blockFieldRule('startDate', () => sys);
  const planned = util.blockFieldRule('plannedEndDate', () => sys);
  assert.equal(start({ parent: null }), null, 'lúc dựng ô chưa có nhóm cha');
  assert.equal(start(ctl(form())), null);
  assert.deepEqual(start(ctl(form({ startDate: new Date(2026, 10, 22) }))), { roomBlockRule: { messageKey: 'room-block.err.startBeforeSystem' } });
  assert.deepEqual(start(ctl(form({ startDate: null }))), { required: { messageKey: 'room-block.err.startRequired' } });
  assert.deepEqual(planned(ctl(form({ startDate: new Date(2026, 10, 25), plannedEndDate: new Date(2026, 10, 24) }))), { roomBlockRule: { messageKey: 'room-block.err.plannedBeforeStart' } });
  assert.deepEqual(planned(ctl(form({ plannedEndDate: null }))), { required: { messageKey: 'room-block.err.plannedRequired' } });
  assert.equal(planned(ctl(form({ type: 1, plannedEndDate: null }))), null, 'OutOfService không ngày cuối ⇒ hợp lệ');
  sys = null;
  assert.deepEqual(start(ctl(form())), { roomBlockRule: { messageKey: 'room-block.err.noSystemDate' } }, 'chưa có ngày hệ thống ⇒ lỗi trên ô (fail-closed)');
  const ext = util.extendFieldRule(() => '2026-11-25', () => SYS);
  assert.equal(ext(ctl({ reason: 'a', newPlannedEndDate: new Date(2026, 10, 26) })), null);
  assert.deepEqual(ext(ctl({ reason: 'a', newPlannedEndDate: new Date(2026, 10, 25) })), { roomBlockRule: { messageKey: 'room-block.err.newEndNotAfterCurrent' } });
  assert.deepEqual(ext(ctl({ reason: 'a', newPlannedEndDate: null })), { required: { messageKey: 'room-block.err.newEndRequired' } });
  assert.equal(ext(ctl({ reason: '', newPlannedEndDate: new Date(2026, 10, 26) })), null, 'lỗi Lý do thuộc ô Lý do, KHÔNG đặt lên ô ngày');
});

test('ngày nhỏ nhất của ô «Ngày cuối mới»: ngày lớn hơn trong (ngày hệ thống, ngày liền sau ngày cuối hiện tại)', () => {
  assert.equal(util.extendMinDate('2026-11-25', SYS), '2026-11-26');
  assert.equal(util.extendMinDate('2026-11-10', SYS), '2026-11-23');
  assert.equal(util.extendMinDate(null, SYS), '2026-11-23');
  assert.equal(util.extendMinDate('2026-11-25', null), '2026-11-26');
});

test('thân lệnh KHOÁ: đúng SÁU khoá, trống = null tường minh (không 0 / không bỏ trường); ngày là yyyy-MM-dd; OutOfService ⇒ ngày cuối LUÔN null dù form còn giá trị', () => {
  assert.deepEqual(util.buildCreatePayload(form(), 12, 'rid-1'), { roomId: 12, type: 0, reason: 'Hỏng điều hoà', startDate: '2026-11-23', plannedEndDate: '2026-11-25', requestId: 'rid-1' });
  assert.deepEqual(util.buildCreatePayload(form({ type: 1 }), 12, 'rid-1'), { roomId: 12, type: 1, reason: 'Hỏng điều hoà', startDate: '2026-11-23', plannedEndDate: null, requestId: 'rid-1' });
  const empty = util.buildCreatePayload({ type: undefined, reason: undefined, startDate: undefined, plannedEndDate: undefined }, undefined, '');
  assert.deepEqual(empty, { roomId: null, type: null, reason: '', startDate: null, plannedEndDate: null, requestId: '' });
  assert.deepEqual(Object.keys(empty).sort(), ['plannedEndDate', 'reason', 'requestId', 'roomId', 'startDate', 'type']);
  assert.equal(util.buildCreatePayload(form({ reason: '  Sơn lại  ' }), '7', 'r').reason, 'Sơn lại');
  assert.equal(util.buildCreatePayload(form(), 0, 'r').roomId, null);
  assert.equal(util.buildCreatePayload(form(), 12, `  ${'a'.repeat(80)}  `).requestId.length, 64);
});

test('thân lệnh GIA HẠN: đúng BỐN khoá (id · reason · newPlannedEndDate · requestId); thân ĐÓNG chỉ có `id` (KHÔNG requestId — R-02-06-10); Id không hợp lệ ⇒ null', () => {
  assert.deepEqual(util.buildExtendPayload({ reason: ' Hỏng ', newPlannedEndDate: new Date(2026, 10, 30) }, 5, 'rid-2'), { id: 5, reason: 'Hỏng', newPlannedEndDate: '2026-11-30', requestId: 'rid-2' });
  assert.deepEqual(util.buildExtendPayload({ reason: '', newPlannedEndDate: null }, null, ''), { id: null, reason: '', newPlannedEndDate: null, requestId: '' });
  assert.deepEqual(util.buildCloseBody(9), { id: 9 });
  assert.deepEqual(util.buildCloseBody(0), { id: null });
  assert.deepEqual(Object.keys(util.buildCloseBody(9)), ['id']);
});

test('thân lệnh HÀNG LOẠT «nhập MỘT bộ giá trị»: selectedIds = Id PHÒNG + Loại · Lý do · Ngày bắt đầu · Ngày cuối (null khi OutOfService); KHÔNG idempotencyKey / requestId do FE sinh (máy chủ ghép hash — lessons #12)', () => {
  const body = util.buildBatchBody([3, 4], form());
  assert.deepEqual(body, { selectedIds: [3, 4], type: 0, reason: 'Hỏng điều hoà', startDate: '2026-11-23', plannedEndDate: '2026-11-25' });
  assert.deepEqual(util.buildBatchBody([3], form({ type: 1 })).plannedEndDate, null);
  assert.deepEqual(Object.keys(util.buildBatchBody([3], form())).sort(), ['plannedEndDate', 'reason', 'selectedIds', 'startDate', 'type']);
  assert.equal(util.buildBatchBody([3], { type: undefined, reason: '', startDate: null, plannedEndDate: null }).type, null);
});

test('kết quả Khoá / Gia hạn: thành công ⇒ ok + RequestId MỚI + cảnh báo làm sạch; ERR-DUP (Status true + IsDuplicate) ⇒ THÀNH CÔNG, không lỗi', () => {
  const ok = util.readSaveOutcome({ status: true, message: 'ok', data: { resultCode: 'OK', isDuplicate: false, warnings: [{ reservationCode: 'DP-001', fromDate: '2026-11-24T00:00:00', toDate: '2026-11-26T00:00:00', message: 'Khách trả 26/11' }, 'rác', null] } });
  assert.equal(ok.ok, true);
  assert.equal(ok.duplicate, false);
  assert.equal(ok.renewRequestId, true);
  assert.deepEqual(ok.warnings, [{ reservationCode: 'DP-001', fromDate: '2026-11-24', toDate: '2026-11-26', message: 'Khách trả 26/11', isDeparting: false }]);
  const dupFlag = util.readSaveOutcome({ status: true, data: { isDuplicate: true, resultCode: 'ERR-DUP', warnings: [] } });
  assert.deepEqual([dupFlag.ok, dupFlag.duplicate, dupFlag.warnings.length], [true, true, 0]);
  const dupCode = util.readSaveOutcome({ status: true, data: { resultCode: 'ERR-DUP' } });
  assert.deepEqual([dupCode.ok, dupCode.duplicate], [true, true]);
  assert.equal(util.readSaveOutcome({ status: true }).ok, true);
});

test('kết quả LỖI: ERR-STATE (Data.ResultCode) ⇒ RequestId MỚI; lỗi khác (GATE-08 nguyên văn, ngày sai, 403…) ⇒ GIỮ RequestId; phong bì lạ / vắng ⇒ lỗi giữ RequestId; lỗi KHÔNG mang cảnh báo', () => {
  const st = util.readSaveOutcome({ status: false, message: 'Phòng đã có khoá loại này đang hiệu lực', data: { resultCode: 'ERR-STATE', warnings: [{ reservationCode: 'X' }] } });
  assert.deepEqual([st.ok, st.renewRequestId, st.message, st.warnings.length], [false, true, 'Phòng đã có khoá loại này đang hiệu lực', 0]);
  const gate = util.readSaveOutcome({ status: false, message: 'Phòng đang có khách (Checkin)', data: null });
  assert.deepEqual([gate.ok, gate.renewRequestId, gate.message], [false, false, 'Phòng đang có khách (Checkin)']);
  for (const junk of [undefined, null, 5, 'x', [], {}]) {
    const o = util.readSaveOutcome(junk);
    assert.deepEqual([o.ok, o.duplicate, o.renewRequestId, o.warnings.length], [false, false, false, 0], String(junk));
  }
});

test('hộp M5: câu máy chủ đã nêu mã đơn thì in nguyên câu, không lặp mã và ngày; ghi chú không gắn đơn không mang «Đơn chưa rõ mã»; chỉ đơn đặt trước trùng thời gian khoá mới tính là đơn trùng', () => {
  const booked = { reservationCode: 'BK-22', fromDate: '2026-12-28', toDate: '2026-12-29', message: 'Phòng 502 có đơn BK-22 từ 28/12/2026 đến 29/12/2026 trùng với thời gian khoá' };
  const leaving = { reservationCode: 'BK-21', fromDate: '2026-12-26', toDate: '2026-12-27', message: 'Phòng 102 đang có khách, dự kiến trả ngày 27/12/2026 (đơn BK-21)', isDeparting: true };
  const note = { reservationCode: '', fromDate: null, toDate: null, message: 'Sau khi khoá, loại phòng Family thiếu 1 phòng từ ngày 28/12/2026 cho các đơn đã đặt' };
  for (const w of [booked, leaving, note]) assert.equal(util.warningLine(w, 'Đơn chưa rõ mã'), `• ${w.message}`);
  assert.equal(util.overlapCount([booked, leaving, note]), 1);
  assert.equal(util.overlapCount([leaving]), 0);
  assert.equal(util.overlapCount([note]), 0);
  assert.equal(util.overlapCount([]), 0);
  assert.deepEqual(util.warningsOf([{ reservationCode: 'A', isDeparting: true }, { reservationCode: 'B' }, { reservationCode: 'C', isDeparting: 'true' }]).map((w) => w.isDeparting), [true, false, false]);
});

test('hộp M5: câu chưa nêu mã thì ghép «• Mã: khoảng ngày — câu»; thiếu phần nào bỏ phần đó; ngày từ = đến chỉ hiện một ngày; vượt trần gộp «và N đơn khác»', () => {
  const w = (code, from, to, message = '') => ({ reservationCode: code, fromDate: from, toDate: to, message });
  assert.equal(util.warningLine(w('DP-001', '2026-11-24', '2026-11-26', 'Khách trả 26/11'), '?'), '• DP-001: 24/11/2026 – 26/11/2026 — Khách trả 26/11');
  assert.equal(util.warningLine(w('DP-002', '2026-11-24', '2026-11-24'), '?'), '• DP-002: 24/11/2026');
  assert.equal(util.warningLine(w('', null, null), 'Đơn chưa rõ mã'), '• Đơn chưa rõ mã');
  const many = Array.from({ length: 12 }, (_, i) => w(`DP-${i}`, '2026-11-24', '2026-11-25'));
  const lines = util.warningLines(many, 10, '?', (n) => `còn ${n}`);
  assert.equal(lines.length, 11);
  assert.equal(lines[10], 'còn 2');
  assert.equal(util.warningLines(many.slice(0, 3), 10, '?', (n) => `còn ${n}`).length, 3);
});

test('nút dòng + nhãn trạng thái: Gia hạn CHỈ OutOfOrder chưa đóng · Mở khoá CHỈ chưa đóng; đóng được nhận ra qua state HOẶC ActualEndDate; Quá hạn dự kiến chỉ khi CHƯA đóng; khoá CHƯA bắt đầu vẫn «Đang hiệu lực»', () => {
  const row = (over = {}) => ({ id: 1, type: 0, state: 0, actualEndDate: null, isOverdue: false, ...over });
  const cases = [
    [row(), true, true, model.ROOM_BLOCK_STATE_KIND.Open],
    [row({ type: 1 }), false, true, model.ROOM_BLOCK_STATE_KIND.Open],
    [row({ state: 1, actualEndDate: '2026-11-20T00:00:00' }), false, false, model.ROOM_BLOCK_STATE_KIND.Closed],
    [row({ actualEndDate: '2026-11-20T00:00:00' }), false, false, model.ROOM_BLOCK_STATE_KIND.Closed],
    [row({ state: 1 }), false, false, model.ROOM_BLOCK_STATE_KIND.Closed],
    [row({ isOverdue: true }), true, true, model.ROOM_BLOCK_STATE_KIND.Overdue],
    [row({ isOverdue: true, state: 1, actualEndDate: '2026-11-20' }), false, false, model.ROOM_BLOCK_STATE_KIND.Closed],
    [row({ type: 1, isOverdue: true }), false, true, model.ROOM_BLOCK_STATE_KIND.Overdue],
  ];
  for (const [r, extend, close, kind] of cases) {
    assert.equal(util.canExtend(r), extend, `canExtend ${JSON.stringify(r)}`);
    assert.equal(util.canClose(r), close, `canClose ${JSON.stringify(r)}`);
    assert.equal(util.stateKindOf(r), kind, `kind ${JSON.stringify(r)}`);
  }
  assert.equal(util.canExtend(null), false);
  assert.equal(util.canClose(undefined), false);
});

test('withStateKind: gắn `stateKind` vào MẢNG MỚI (không sửa dòng gốc); dòng giữ nguyên các trường khác', () => {
  const rows = [{ id: 1, state: 0, isOverdue: true }, { id: 2, state: 1, isOverdue: false }];
  const out = util.withStateKind(rows);
  assert.deepEqual(out.map((r) => [r.id, r.stateKind]), [[1, model.ROOM_BLOCK_STATE_KIND.Overdue], [2, model.ROOM_BLOCK_STATE_KIND.Closed]]);
  assert.equal('stateKind' in rows[0], false);
  assert.notEqual(out, rows);
});

test('hộp M4 + đầu hộp: ngày đóng hiển thị = ngày LỚN HƠN (ngày hệ thống, ngày bắt đầu) — khoá chưa bắt đầu lấy ngày bắt đầu; tham chiếu phòng cần Id nguyên dương; đầu hộp bỏ phần trống', () => {
  assert.equal(util.closeDateOf('2026-11-20T00:00:00', SYS), '2026-11-23');
  assert.equal(util.closeDateOf('2026-11-28T00:00:00', SYS), '2026-11-28');
  assert.equal(util.closeDateOf('2026-11-28', null), '2026-11-28');
  assert.equal(util.roomRefOf({ id: 4, code: ' 201 ', roomTypeName: 'Deluxe', floorName: 'Tầng 2', zoneName: 'Toà A' }).code, '201');
  assert.equal(util.roomRefOf({ id: 0, code: '1' }), null);
  assert.equal(util.roomRefOf({ id: 'x' }), null);
  assert.equal(util.roomRefOf(null), null);
  assert.equal(util.headerTitleOf('Khoá phòng 201', { roomTypeName: 'Deluxe', floorName: '', zoneName: 'Toà A' }), 'Khoá phòng 201 · Deluxe · Toà A');
  assert.equal(util.headerTitleOf('Khoá phòng 201', null), 'Khoá phòng 201');
});

test('quyền controller RoomBlock FAIL-CLOSED: không có / thiếu hành động ⇒ khoá giả `__no-role-<Action>__` (hasRole(undefined) của lõi trả TRUE); có ⇒ hash thật; hành động lạ / hash rỗng bị bỏ', () => {
  const fake = (a) => `__no-role-${a}__`;
  const none = util.roomBlockRoleKeys(undefined);
  for (const a of util.ROOM_BLOCK_ROLE_ACTIONS) assert.equal(none[a], fake(a), a);
  assert.deepEqual(util.roomBlockRoleKeys([{ id: 'Room', roleActions: [{ actionName: 'Index', hashRole: 'h-room' }] }]).Index, fake('Index'));
  const keys = util.roomBlockRoleKeys([
    { id: 'Room', roleActions: [{ actionName: 'Index', hashRole: 'h-room-index' }] },
    { id: 'RoomBlock', roleActions: [{ actionName: 'Index', hashRole: 'h-idx' }, { actionName: 'BatchCreate', hashRole: 'h-batch' }, { actionName: 'Create', hashRole: '' }, { actionName: 'Edit', hashRole: 'h-edit' }] },
  ]);
  assert.deepEqual([keys.Index, keys.BatchCreate, keys.Create, keys.Extend, keys.Close, keys.Export], ['h-idx', 'h-batch', fake('Create'), fake('Extend'), fake('Close'), fake('Export')]);
  assert.equal('Edit' in keys, false);
});

test('quyền KHỚP api.yaml: tập `permission:` của controller RoomBlock = ROOM_BLOCK_ROLE_ACTIONS (đổi tên quyền ở spec mà giao diện không theo ⇒ đỏ)', (t) => {
  const apiYaml = resolve(ROOT, '..', '_contracts', 'modules', 'RoomBlock', 'api.yaml');
  if (!existsSync(apiYaml)) { t.skip('không thấy _contracts/modules/RoomBlock/api.yaml cạnh thư mục FE'); return; }
  const declared = [...readFileSync(apiYaml, 'utf8').matchAll(/^\s+permission:\s*([A-Za-z]+)/gm)].map((m) => m[1]);
  assert.deepEqual([...new Set(declared)].sort(), [...util.ROOM_BLOCK_ROLE_ACTIONS].sort());
});

test('hằng: trần hàng loạt 100, lý do 500, RequestId 64, cỡ trang 50 (khớp model.yaml / api.yaml)', () => {
  assert.deepEqual([model.ROOM_BLOCK_BATCH_MAX, model.ROOM_BLOCK_REASON_MAX, model.ROOM_BLOCK_REQUEST_ID_MAX, model.ROOM_BLOCK_PAGE_SIZE], [100, 500, 64, 50]);
  assert.deepEqual(model.ROOM_BLOCK_TYPE, { OutOfOrder: 0, OutOfService: 1 });
  assert.deepEqual(model.ROOM_BLOCK_STATE, { Open: 0, Closed: 1 });
  assert.deepEqual(model.ROOM_BLOCK_RESULT_CODE, { Ok: 'OK', Duplicate: 'ERR-DUP', ErrState: 'ERR-STATE' });
});

test('i18n: vi và en cùng bộ khoá lá; câu lỗi có đủ khoá cho MỌI khoá lỗi của util (BlockFieldError + ExtendFieldError); các câu có tham số mang đúng tên tham số', () => {
  const vi = i18n('vi');
  const en = i18n('en');
  assert.deepEqual(leaves(vi), leaves(en));
  const src = readFileSync(join(DIR, 'room-block.util.ts'), 'utf8');
  const union = (name) => new RegExp(`export type ${name} = ([^;]+);`).exec(src)?.[1].match(/'([A-Za-z]+)'/g)?.map((s) => s.slice(1, -1)) ?? [];
  const errKeys = [...union('BlockFieldError'), ...union('ExtendFieldError')];
  assert.ok(errKeys.length >= 12, `chỉ đọc được ${errKeys.length} khoá lỗi`);
  for (const k of new Set(errKeys)) for (const [lang, j] of [['vi', vi], ['en', en]]) assert.ok(j['room-block'].err[k], `${lang}: thiếu room-block.err.${k}`);
  for (const [lang, j] of [['vi', vi], ['en', en]]) {
    const r = j['room-block'];
    assert.match(r.title, /\{\{code\}\}/, lang);
    assert.match(r.extendHint, /\{\{date\}\}/, lang);
    assert.match(r.batchHint, /\{\{n\}\}.*\{\{max\}\}/, lang);
    assert.match(r.batchRun, /\{\{n\}\}/, lang);
    assert.match(r.warn.title, /\{\{n\}\}/, lang);
    assert.match(r.warn.more, /\{\{n\}\}/, lang);
    assert.match(r.close.title, /\{\{code\}\}/, lang);
    assert.match(r.close.effectDate, /\{\{date\}\}/, lang);
    // dev 2026-12-24 chốt review UX (S1d): hộp Mở khoá = tiêu đề + MỘT câu; không còn câu mở đầu dài / câu «sau khi mở» / chữ kỹ thuật.
    assert.ok(!('line1' in r.close) && !('after' in r.close), `${lang}: close.line1 / close.after phải bỏ`);
    assert.match(r.chipAria, /\{\{label\}\}.*\{\{count\}\}|\{\{count\}\}.*\{\{label\}\}/, lang);
  }
});
