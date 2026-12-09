// =============================================================================
// reservation-ui.test.mjs — canh HÀM THUẦN của các quyết định giao diện chốt sau review Reservation 2026-12-03 (A-146; src/app/features/main/reservation/reservation.ui.util.ts):
//   (1) hộp đang mở khi đổi ngữ cảnh — CHỈ `account` + khách sạn khác lúc mở ⇒ khoá (chốt 1), hộp Huỷ đã ghi phí LUÔN hỏi M3, câu hướng dẫn phí huỷ (chốt 6);
//   (2) lưới theo khuôn booking-status + ô lọc 1 ký tự giữ chữ, KHÔNG gọi API; (3) mục danh mục đã Ngừng ở hộp Sửa, nhóm nguồn khách / đối tác đang Sử dụng (chốt 2, 7);
//   (4) phân trang phòng-đơn, cờ ẩn danh người đặt, cảnh báo tải lại cùng tệp nhập khách; (5) `watchControls` với FormGroup THẬT của Angular — thay `(ngModelChange)` trên ct-field
//   không có [ngModel] (không bao giờ phát): đổi đối tác / loại phòng từng dòng gọi đúng xử lý, xoá dòng ⇒ thôi nghe.
//   Giới hạn nói thẳng: KHÔNG dựng component. Đột biến thử trên BẢN SAO: đặt `RESERVATION_FE_DIR` (thư mục module).
//   Chạy: `node --test scripts/tests/reservation-ui.test.mjs`.
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { join } from 'node:path';
import { APP, loadTs } from './_ts-loader.mjs';

const DIR = process.env.RESERVATION_FE_DIR || join(APP, 'features', 'main', 'reservation');
let u;
let forms;
const cleanups = [];

before(async () => {
  const loaded = await loadTs(join(DIR, 'reservation.ui.util.ts'));
  u = loaded.mod;
  cleanups.push(loaded.cleanup);
  await import('@angular/compiler');   // FormGroup THẬT (gói Angular biên dịch một phần cần JIT khi chạy ngoài ứng dụng)
  forms = await import('@angular/forms');
});
after(() => cleanups.forEach((c) => c?.()));

test('Chốt 1: hộp đang mở CHỈ khoá khi tài khoản đổi VÀ khách sạn khác lúc mở; danh mục / làm mới cùng khách sạn ⇒ bỏ qua (không đóng, không mất dữ liệu)', () => {
  assert.equal(u.dialogContextReaction({ kind: 'catalog' }, 5, 5), 'ignore', 'danh mục đổi');
  assert.equal(u.dialogContextReaction({ kind: 'catalog' }, 5, 7), 'ignore', 'danh mục đổi kể cả khi đơn vị khác (sự kiện account sẽ tới riêng)');
  assert.equal(u.dialogContextReaction({ kind: 'account' }, 5, 5), 'ignore', 'làm mới tài khoản cùng khách sạn');
  assert.equal(u.dialogContextReaction({ kind: 'account' }, 5, 7), 'lock', 'đổi khách sạn');
  assert.equal(u.dialogContextReaction({ kind: 'account' }, null, undefined), 'ignore', 'null / undefined cùng nghĩa 0 (sameHotel)');
  assert.equal(u.dialogContextReaction({ kind: 'account' }, null, 3), 'lock');
  assert.equal(u.dialogContextReaction(null, 5, 7), 'ignore', 'không có sự kiện');
});

test('Hộp Huỷ: đã «Ghi phí huỷ» ⇒ LUÔN hỏi M3 khi đóng (chốt 6)', () => {
  assert.equal(u.cancelCloseAction({ amount: 100000, transactionIds: [9] }), 'remind');
  assert.equal(u.cancelCloseAction(null), 'close');
});

test('Lưới (khuôn booking-status): danh mục ⇒ bỏ qua; cùng đơn vị ⇒ tải lại giữ lọc; khác đơn vị ⇒ dọn rồi tải lại', () => {
  assert.equal(u.gridContextAction({ kind: 'catalog' }, 1, 2), 'ignore');
  assert.equal(u.gridContextAction({ kind: 'account' }, 1, 1), 'reload');
  assert.equal(u.gridContextAction({ kind: 'account' }, 1, 2), 'reset');
  assert.equal(u.gridContextAction({ kind: 'account' }, null, 0), 'reload');
});

test('Ô lọc: 1 ký tự KHÔNG gọi API và GIỮ chữ ở ô lọc (tham số gốc không bị xoá); ≥ 2 ký tự cắt khoảng trắng; trống bỏ khỏi bản sao', () => {
  const params = { pageIndex: 1, pageSize: 50, keyword: 'a' };
  const one = u.listQuery(params);
  assert.deepEqual(one, { query: null, error: null });
  assert.equal(params.keyword, 'a', 'chữ người dùng gõ còn nguyên');
  const two = u.listQuery({ pageIndex: 1, keyword: '  ab ' });
  assert.equal(two.query.keyword, 'ab');
  assert.equal(two.error, null);
  const empty = u.listQuery({ pageIndex: 1, keyword: '   ' });
  assert.ok(empty.query && !('keyword' in empty.query), 'trống ⇒ bỏ');
  const none = u.listQuery({ pageIndex: 2 });
  assert.deepEqual(none.query, { pageIndex: 2 });
});

test('Ô lọc: từ khoá quá 100 / khoảng ngày sai ⇒ báo lỗi, KHÔNG gọi API, không xoá ô lọc', () => {
  const long = { keyword: 'x'.repeat(101) };
  assert.deepEqual(u.listQuery(long), { query: null, error: 'reservation.err.keywordLong' });
  assert.equal(long.keyword.length, 101);
  const half = { arrivalFrom: '2026-12-01' };
  assert.deepEqual(u.listQuery(half), { query: null, error: 'reservation.err.range.incomplete' });
  assert.equal(half.arrivalFrom, '2026-12-01', 'ngày đã chọn còn nguyên');
  assert.equal(u.listQuery({ departureFrom: '2026-12-05', departureTo: '2026-12-01' }).error, 'reservation.err.range.reversed');
  const ok = u.listQuery({ arrivalFrom: '2026-12-01', arrivalTo: '2026-12-05', keyword: 'BK' });
  assert.deepEqual(ok, { query: { arrivalFrom: '2026-12-01', arrivalTo: '2026-12-05', keyword: 'BK' }, error: null });
});

test('Hộp Sửa: hình thức thanh toán / nguồn đặt phòng của đơn đã Ngừng ⇒ chèn mục hiện tại «(Ngừng)» bị khoá (ô không trống)', () => {
  const list = [{ id: 1, name: 'Tiền mặt' }, { id: 2, name: 'Chuyển khoản' }];
  assert.deepEqual(u.withCurrentChoice(list, 2, 'Chuyển khoản', '(Ngừng)'), [{ id: 1, name: 'Tiền mặt', stopped: false }, { id: 2, name: 'Chuyển khoản', stopped: false }]);
  const stopped = u.withCurrentChoice(list, 9, 'Thẻ cũ', '(Ngừng)');
  assert.equal(stopped.length, 3);
  assert.deepEqual(stopped[2], { id: 9, name: 'Thẻ cũ (Ngừng)', stopped: true });
  assert.deepEqual(u.withCurrentChoice(list, null, null, '(Ngừng)').map((x) => x.id), [1, 2], 'đơn chưa có giá trị ⇒ không chèn');
  assert.equal(u.withCurrentChoice([], 4, null, '(Ngừng)')[0].name, '#4 (Ngừng)', 'thiếu tên ⇒ #Id');
  assert.deepEqual(u.withCurrentChoice(undefined, 4, 'X', '(Ngừng)'), [{ id: 4, name: 'X (Ngừng)', stopped: true }]);
});

test('Nhóm nguồn khách MỚI chỉ nhóm đang Sử dụng (chốt 7), nhãn «Mã · Tên», bỏ trùng; đường tra cứu activeOnly đúng HỢP ĐỒNG API', () => {
  const rows = [{ id: 1, code: 'OTA', name: 'Kênh OTA', status: true }, { id: 2, code: 'OLD', name: 'Cũ', status: false }, { id: 1, code: 'OTA', name: 'Kênh OTA', status: true }, { id: 3, name: 'Lẻ' }];
  assert.deepEqual(u.partnerGroupChoices(rows), [{ id: 1, name: 'OTA · Kênh OTA' }, { id: 3, name: 'Lẻ' }]);
  assert.deepEqual(u.partnerGroupChoices(null), []);
  // #110 A1: hằng đường TƯƠNG ĐỐI RESERVATION_LOOKUP đã gỡ — ô tìm của form nhận URL TUYỆT ĐỐI từ service (canh ở reservation-guest-110.test.mjs)
  assert.equal(u.RESERVATION_LOOKUP, undefined);
  assert.equal(u.activeOnlyUrl('https://api.local/api/main/Reservation/SearchPartners'), 'https://api.local/api/main/Reservation/SearchPartners?activeOnly=true');
});

test('Bảng phòng-đơn phân trang: số trang, gộp dòng đã thấy theo Id (dòng mới đè cũ)', () => {
  assert.equal(u.RESERVATION_ROOM_PAGE_SIZE, 100, 'trần máy chủ của SearchRooms');
  assert.equal(u.pageCount(0, 100), 1);
  assert.equal(u.pageCount(100, 100), 1);
  assert.equal(u.pageCount(101, 100), 2);
  assert.equal(u.pageCount(500, 100), 5);
  assert.equal(u.pageCount(null, 100), 1);
  const a = u.rememberRooms(new Map(), [{ id: 1, status: 1 }, { id: 2, status: 1 }]);
  const b = u.rememberRooms(a, [{ id: 2, status: 3 }, { id: 3, status: 1 }]);
  assert.equal(a.size, 2, 'không sửa bản cũ');
  assert.deepEqual([...b.keys()].sort(), [1, 2, 3]);
  assert.equal(b.get(2).status, 3);
});

test('Điền sẵn người đặt cho khách mới: theo cờ máy chủ khi có; chưa có cờ ⇒ lùi về chữ thay thế (một chỗ)', () => {
  assert.equal(u.ordererPrefillAllowed({ ordererFullName: 'Nguyễn A', ordererAnonymized: true }), false, 'cờ thắng chữ');
  assert.equal(u.ordererPrefillAllowed({ ordererFullName: 'ĐÃ ẨN DANH', ordererAnonymized: false }), true);
  assert.equal(u.ordererPrefillAllowed({ ordererFullName: 'ĐÃ ẨN DANH' }), false);
  assert.equal(u.ordererPrefillAllowed({ ordererFullName: 'Nguyễn A' }), true);
  assert.equal(u.ordererPrefillAllowed(null), false);
});

test('Nhập khách: tải lại CÙNG tệp đã Áp dụng cho đơn ⇒ cảnh báo; đơn khác / tệp khác ⇒ không', () => {
  const store = new Map();
  const sig = u.importSignature({ name: 'Khach.xlsx', size: 1200, lastModified: 42 });
  assert.equal(sig, u.importSignature({ name: ' khach.XLSX ', size: 1200, lastModified: 42 }), 'không phân biệt hoa thường / khoảng trắng tên');
  assert.notEqual(sig, u.importSignature({ name: 'Khach.xlsx', size: 1201, lastModified: 42 }));
  assert.equal(u.importAlreadyApplied(store, 7, sig), false);
  u.rememberApplied(store, 7, sig);
  assert.equal(u.importAlreadyApplied(store, 7, sig), true);
  assert.equal(u.importAlreadyApplied(store, 8, sig), false, 'đơn khác');
});

test('watchControls + FormGroup THẬT: đổi đối tác / loại phòng từng dòng gọi đúng xử lý; xoá dòng ⇒ thôi nghe; ô không có ⇒ bỏ qua', () => {
  const { FormGroup, FormControl } = forms;
  const head = new FormGroup({ partnerId: new FormControl(null), checkInTime: new FormControl(null) });
  const calls = [];
  const headWatch = u.watchControls(head, { partnerId: (v) => calls.push(['partner', v]), checkInTime: () => calls.push(['stay']), missing: () => calls.push(['never']) });
  const lines = [1, 2].map((n) => {
    const form = new FormGroup({ roomTypeId: new FormControl(null) });
    return { n, form, watch: u.watchControls(form, { roomTypeId: (v) => calls.push(['type', n, v]) }) };
  });
  head.get('partnerId').setValue(15);
  lines[0].form.get('roomTypeId').setValue(3);
  lines[1].form.get('roomTypeId').setValue(4);
  head.get('checkInTime').setValue('2026-12-03T14:00');
  assert.deepEqual(calls, [['partner', 15], ['type', 1, 3], ['type', 2, 4], ['stay']]);
  calls.length = 0;
  const [removed] = lines.splice(0, 1);
  removed.watch.unsubscribe();   // removeLine
  removed.form.get('roomTypeId').setValue(8);
  head.get('partnerId').setValue(16);
  head.get('partnerId').setValue(16, { emitEvent: false });   // patchValue({ emitEvent: false }) của mã nạp không kích hoạt
  assert.deepEqual(calls, [['partner', 16]]);
  calls.length = 0;
  headWatch.unsubscribe();
  lines[0].watch.unsubscribe();
  head.get('partnerId').setValue(17);
  lines[0].form.get('roomTypeId').setValue(9);
  assert.deepEqual(calls, [], 'hộp huỷ ⇒ không còn nghe');
});

test('Ô chọn đối tác có danh sách BAN ĐẦU (lượt key rỗng) — ct-select-for-api chỉ tự tìm khi gõ ≥ 2 ký tự: bỏ đối tác Ngừng / trùng Id / dòng hỏng, giữ nhóm nguồn khách của đối tác', () => {
  const rows = [{ id: 1, name: 'Khách lẻ', status: true, partnerGroupId: 9 }, { id: 2, name: 'Ngừng', status: false }, { id: 1, name: 'trùng' }, null, { id: 0, name: 'hỏng' }, { id: 3, name: 'Công ty A' }];
  assert.deepEqual(u.partnerChoices(rows).map((r) => [r.id, r.name, r.partnerGroupId ?? null]), [[1, 'Khách lẻ', 9], [3, 'Công ty A', null]]);
  assert.deepEqual(u.partnerChoices(null), []);
  assert.equal(u.partnerGroupChoices([{ id: 4, code: 'KL', name: 'Khách lẻ', status: true }])[0].name, 'KL · Khách lẻ', 'nguồn khách nạp sẵn cho ô chọn thường');
});

test('Dòng 19 (lỗi đỏ «Họ tên» khi vừa mở hộp) — FormGroup THẬT: chuỗi khởi tạo của hộp Tạo đơn (patchValue mặc định, nghe ô người đặt, resetInteraction) KHÔNG làm ô «đã chạm»; chỉ markAllAsTouched (bấm Lưu còn lỗi) mới chạm', () => {
  const { FormBuilder, Validators } = forms;
  const form = new FormBuilder().group({
    ordererFullName: ['', [Validators.required, Validators.maxLength(100)]], ordererPhone: [''], ordererCustomerId: [null], stayFrom: [null, Validators.required], timeIn: [null, Validators.required],
  });
  const keys = [];
  const sub = u.watchControls(form, { ordererFullName: () => keys.push('n'), ordererPhone: () => keys.push('p'), ordererCustomerId: () => keys.push('c') });
  form.patchValue({ stayFrom: new Date(2026, 11, 1), timeIn: '14:00' }, { emitEvent: false });   // loadContext: mặc định cặp ngày + giờ
  form.markAsUntouched(); form.markAsPristine();                                                // resetInteraction
  const name = form.get('ordererFullName');
  // Luật lỗi của Material (ErrorStateMatcher mặc định): invalid && (touched || form.submitted) — ô trống bắt buộc chỉ đỏ khi đã chạm.
  const errorState = (c, submitted) => !!(c && c.invalid && (c.touched || submitted));
  assert.equal(name.invalid, true, 'ô trống bắt buộc là invalid');
  assert.equal(errorState(name, false), false, 'mở hộp: chưa đỏ');
  assert.deepEqual(keys, [], 'mặc định không phát sự kiện tìm hồ sơ');
  form.get('ordererPhone').setValue('0909');                                                     // gõ ô khác ⇒ chỉ đổi giá trị, không chạm ô Họ tên
  assert.equal(name.touched, false);
  form.markAllAsTouched();                                                                       // revealError (bấm Đặt phòng còn lỗi)
  assert.equal(errorState(name, false), true, 'chỉ sau khi bấm Lưu còn lỗi mới đỏ');
  sub.unsubscribe();
});

test('SearchPartners GỬI THẬT partnerGroupId (dev thử 2026-12-03): tham số service + tham số ô Đối tác của lõi, tuần tự hoá bằng HttpParams THẬT của Angular', async () => {
  const { HttpParams } = await import('@angular/common/http');
  const qs = (o) => new HttpParams({ fromObject: o }).toString();
  // Đường service (danh sách ban đầu theo nhóm — partnerSourceOf → service.partners('', true, id)).
  assert.equal(qs(u.partnerSearchParams('', true, 7)), 'key=&activeOnly=true&partnerGroupId=7');
  assert.equal(qs(u.partnerSearchParams('Kh', true, null)), 'key=Kh&activeOnly=true', 'không nhóm ⇒ không gửi (hộp Đổi đối tác như cũ)');
  assert.equal(qs(u.partnerSearchParams('', true, 0)), 'key=&activeOnly=true', 'Id hỏng ⇒ không gửi');
  // Đường gõ tìm của lõi: ct-select-for-api gửi `{ ...queryParams, key }` (ct-select-for-api.component.ts — searchApi) với queryParams = partnerQueryOf(nhóm).
  const c = await loadTs(join(DIR, 'reservation.create.util.ts'));
  cleanups.push(c.cleanup);
  assert.equal(qs({ ...c.mod.partnerQueryOf(7), key: 'Kh' }), 'partnerGroupId=7&activeOnly=true&key=Kh');
  assert.equal(qs({ ...c.mod.partnerQueryOf(9), key: '' }), 'partnerGroupId=9&activeOnly=true&key=', 'đổi nhóm ⇒ lượt sau mang nhóm mới');
});
