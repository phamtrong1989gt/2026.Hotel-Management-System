// =============================================================================
// ticket-price-for-day-copy.test.mjs — hàm THUẦN của hộp «Sao chép giá» (F-04-01 M2): điều kiện theo từng ô, lệnh đủ trường, dấu vân tham số, khoá Áp dụng sao chép, pill trạng thái.
//   Chạy: `node --test scripts/tests/ticket-price-for-day-copy.test.mjs`. Đột biến trên BẢN SAO: đặt `TICKET_PRICE_FOR_DAY_DIR`.
// =============================================================================

import test, { after } from 'node:test';
import assert from 'node:assert/strict';
import { join } from 'node:path';
import { APP, ROOT, extractExportedFunctions, loadTs } from './_ts-loader.mjs';

const DIR = process.env.TICKET_PRICE_FOR_DAY_DIR || join(APP, 'features', 'main', 'ticket-price-for-day');
// fMoney THẬT của lõi (không chép tay) làm stub cho import '@core/utils/money.util'.
const MONEY = join(ROOT, '..', '..', '..', '0.Core', 'src', 'Core', 'FE', 'platform', 'core', 'utils', 'money.util.ts');
const stubs = { '@core/utils/money.util': extractExportedFunctions(MONEY, ['formatMoney', 'fMoney']) };
const { mod, cleanup } = await loadTs(join(DIR, 'ticket-price-for-day-copy.util.ts'), { stubs });
after(cleanup);

const form = (over = {}) => ({
  sourcePartnerGroupId: 1, sourceFromDate: new Date(2026, 10, 1), sourceToDate: new Date(2026, 10, 30), targetPartnerGroupId: 2, targetFromDate: new Date(2026, 11, 1),
  roomTypeIds: [3, 4], adjustMode: 0, adjustDirection: 0, adjustValue: null, overwriteMode: 0, ...over,
});
const preview = (over = {}) => ({ createCount: 0, updateCount: 0, skipSourceEmptyCount: 0, skipTargetHasPriceCount: 0, skipUnchangedCount: 0, negativeCount: 0, overMaxCount: 0, ...over });

test('Ngày cuối khoảng đích dài đúng bằng khoảng nguồn (R-04-01-30)', () => {
  assert.equal(mod.targetToIso(form()), '2026-12-30');
  assert.equal(mod.targetToIso(form({ targetFromDate: null })), null);
  assert.equal(mod.targetToIso(form({ sourceToDate: new Date(2026, 9, 1) })), null);
});

test('Điều kiện Xem trước: lỗi đặt đúng ô và đúng câu; đủ thì null (R-04-01-30, 32)', () => {
  assert.equal(mod.copyError(form()), null);
  const err = (over) => { const e = mod.copyError(form(over)); return e ? `${e.field}:${e.key.split('.').pop()}` : null; };
  assert.equal(err({ sourcePartnerGroupId: null }), 'sourcePartnerGroupId:copyNoSourceGroup');
  assert.equal(err({ targetPartnerGroupId: 0 }), 'targetPartnerGroupId:copyNoTargetGroup');
  assert.equal(err({ sourceFromDate: null }), 'sourceFromDate:copyNoSourceRange');
  assert.equal(err({ sourceToDate: null }), 'sourceToDate:copyNoSourceRange');
  assert.equal(err({ targetFromDate: null }), 'targetFromDate:copyNoTargetFrom');
  assert.equal(err({ roomTypeIds: [] }), 'roomTypeIds:noRoomType');
  assert.equal(err({ adjustMode: 1 }), 'adjustValue:noAdjustValue');
  assert.equal(err({ adjustMode: 1, adjustValue: 5, adjustDirection: null }), 'adjustDirection:adjustChoice');
  assert.equal(err({ adjustMode: 1, adjustValue: 1000 }), null);
  assert.equal(err({ adjustMode: 1, adjustValue: 1000.01 }), 'adjustValue:adjustPercent');
  assert.equal(err({ adjustMode: 1, adjustValue: -1 }), 'adjustValue:adjustPercent');
  assert.equal(err({ adjustMode: 1, adjustValue: 1.005 }), 'adjustValue:adjustPercent');
  assert.equal(err({ adjustMode: 1, adjustValue: 0.07 }), null, 'hai chữ số thập phân hợp lệ dù sai số số thực');
  assert.equal(err({ adjustMode: 2, adjustValue: 1.5 }), 'adjustValue:adjustAmount');
  assert.equal(err({ adjustMode: 2, adjustValue: 9999999999999 }), null);
  assert.equal(err({ sourceToDate: new Date(2026, 9, 31) }), 'sourceToDate:dateRangeInvalid');
  assert.equal(err({ sourceToDate: new Date(2027, 0, 31) }), null, '92 ngày');
  assert.equal(err({ sourceToDate: new Date(2027, 1, 1) }), 'sourceToDate:rangeTooLarge', '93 ngày');
  assert.equal(err({ targetPartnerGroupId: 1, targetFromDate: new Date(2026, 10, 1) }), 'targetFromDate:copySameTarget');
  assert.equal(err({ targetPartnerGroupId: 1 }), null, 'cùng nhóm khác ngày đầu được chép');
});

test('Lệnh sao chép LUÔN đủ mười trường; không điều chỉnh ⇒ hướng và giá trị null dù ô còn chữ', () => {
  const keep = mod.buildCopyCommand(form({ adjustMode: 0, adjustDirection: 1, adjustValue: 9 }));
  assert.deepEqual(Object.keys(keep).sort(), ['adjustDirection', 'adjustMode', 'adjustValue', 'overwriteMode', 'roomTypeIds', 'sourceFromDate', 'sourcePartnerGroupId', 'sourceToDate', 'targetFromDate', 'targetPartnerGroupId']);
  assert.equal(keep.adjustDirection, null);
  assert.equal(keep.adjustValue, null);
  assert.equal(keep.sourceToDate, '2026-11-30');
  const amount = mod.buildCopyCommand(form({ adjustMode: 2, adjustDirection: 1, adjustValue: 9, overwriteMode: 1 }));
  assert.deepEqual([amount.adjustMode, amount.adjustDirection, amount.adjustValue, amount.overwriteMode], [2, 1, 9, 1]);
});

test('Đổi BẤT KỲ tham số nào làm đổi dấu vân ⇒ bảng xem trước bị xoá (R-04-01-36)', () => {
  const base = mod.copyFingerprint(form({ adjustMode: 1, adjustValue: 5 }));
  for (const over of [
    { sourcePartnerGroupId: 9 }, { sourceFromDate: new Date(2026, 10, 2) }, { sourceToDate: new Date(2026, 10, 29) }, { targetPartnerGroupId: 9 }, { targetFromDate: new Date(2026, 11, 2) },
    { roomTypeIds: [3] }, { adjustMode: 2 }, { adjustDirection: 1 }, { adjustValue: 6 }, { overwriteMode: 1 },
  ]) assert.notEqual(mod.copyFingerprint(form({ adjustMode: 1, adjustValue: 5, ...over })), base, JSON.stringify(over));
  assert.equal(mod.copyFingerprint(form({ adjustMode: 1, adjustValue: 5, roomTypeIds: [4, 3] })), base, 'thứ tự chọn loại phòng không tính');
  assert.equal(mod.copyFingerprint(form({ adjustMode: 0, adjustValue: 7 })), mod.copyFingerprint(form()), 'không điều chỉnh thì giá trị ẩn không tính');
});

test('Khoá Áp dụng sao chép: còn ô lỗi (kể cả có ô cần ghi) hoặc không ô cần ghi; ô bỏ qua không khoá (R-04-01-34, 36)', () => {
  assert.deepEqual(mod.copyBlockReason(preview({ createCount: 3, negativeCount: 1, overMaxCount: 2 })), { key: 'ticket-price-for-day.copy.hasErrors', params: { n: 3 } });
  assert.equal(mod.copyBlockReason(preview({ skipSourceEmptyCount: 4 })).key, 'ticket-price-for-day.err.noChange');
  assert.equal(mod.copyBlockReason(preview({ createCount: 1, skipSourceEmptyCount: 4, skipTargetHasPriceCount: 2, skipUnchangedCount: 1 })), null);
  assert.equal(mod.copyBlockReason(preview({ updateCount: 1 })), null);
  assert.equal(mod.copySkipCount(preview({ skipSourceEmptyCount: 4, skipTargetHasPriceCount: 2, skipUnchangedCount: 1 })), 7);
});

test('Pill trạng thái: bảy mã, lỗi màu đỏ, bỏ qua màu xám', () => {
  assert.equal(mod.copyStatusView('TAO_MOI').css, 'g-badge g-badge--success');
  assert.equal(mod.copyStatusView('CAP_NHAT').css, 'g-badge g-badge--info');
  for (const s of ['BO_QUA_NGUON_TRONG', 'BO_QUA_DICH_CO_GIA', 'BO_QUA_KHONG_DOI']) assert.equal(mod.copyStatusView(s).css, 'g-badge');
  for (const s of ['LOI_GIA_AM', 'LOI_VUOT_TRAN']) assert.equal(mod.copyStatusView(s).css, 'g-badge g-badge--error');
  assert.equal(mod.copyStatusView('LOI_GIA_AM').key, 'ticket-price-for-day.status.LOI_GIA_AM');
});

test('đường hiện lỗi theo LOẠI CONTROL: ngày / số nhận { messageKey }, ô chọn nhận khoá server, nhóm nút và trường lạ rơi về thông báo nhanh', () => {
  const place = (field, mode = 1) => mod.copyFieldError(field, 'Câu lỗi', mode);
  for (const field of ['sourceFromDate', 'sourceToDate', 'targetFromDate', 'adjustValue'])
    assert.deepEqual(place(field), { field, errors: { copyRule: { messageKey: 'Câu lỗi' } } }, field);
  for (const field of ['sourcePartnerGroupId', 'targetPartnerGroupId', 'roomTypeIds'])
    assert.deepEqual(place(field), { field, errors: { server: 'Câu lỗi' } }, field);
  for (const field of ['adjustMode', 'adjustDirection', 'overwriteMode', 'previewDigest', 'unknown', '', null, undefined, 'toString'])
    assert.equal(place(field), null, String(field));
  assert.equal(place('SourceToDate').field, 'sourceToDate', 'tên trường C# của máy chủ');
  assert.equal(place('TargetPartnerGroupId').errors.server, 'Câu lỗi');
  assert.equal(place('adjustValue', 0), null, 'ô giá trị đang ẩn');
  assert.equal(mod.copyFieldError('sourceFromDate', '', 1), null);
});

test('mọi lỗi mà kiểm điều kiện trả về đều có chỗ hiện: hoặc đặt được dưới ô, hoặc ô là nhóm nút (thông báo nhanh)', () => {
  for (const field of Object.keys(form())) {
    const kind = mod.DAY_PRICE_COPY_CONTROLS[field];
    assert.ok(['date', 'select', 'choice', 'value'].includes(kind), field);
    assert.equal(mod.copyFieldError(field, 'x', 1) === null, kind === 'choice', field);
  }
});

// FormGroup THẬT của Angular (nạp @angular/compiler trước vì gói forms biên dịch một phần): hành vi setErrors / chạy lại validator đúng như trên màn.
await import('@angular/compiler');
const { FormControl, FormGroup, Validators } = await import('@angular/forms');

const angularForm = () => new FormGroup(Object.fromEntries(Object.entries(form()).map(([key, value]) => [key, new FormControl(value, key === 'adjustValue' || key.startsWith('adjust') ? [] : [Validators.required])])));
/** Đặt lỗi y như showError của hộp. */
const place = (group, field, message) => {
  const placed = mod.copyFieldError(field, message, group.get('adjustMode').value);
  group.get(placed.field).setErrors(placed.errors);
};

for (const [name, field, other, value] of [
  ['trần 92 ngày ở Đến ngày rồi sửa Từ ngày', 'sourceToDate', 'sourceFromDate', new Date(2026, 10, 20)],
  ['nguồn trùng đích ở Từ ngày đích rồi đổi nhóm', 'targetFromDate', 'targetPartnerGroupId', 9],
  ['lỗi máy chủ ở ô chọn nhóm rồi sửa ngày', 'SourcePartnerGroupId', 'targetFromDate', new Date(2026, 11, 5)],
]) {
  test(`lỗi đặt tay được xoá khi sửa Ô KHÁC: ${name}`, () => {
    const group = angularForm();
    place(group, field, 'Câu lỗi');
    const holder = group.get(field.charAt(0).toLowerCase() + field.slice(1));
    group.get(other).setValue(value);
    assert.equal(group.valid, false, 'tiền đề: Angular KHÔNG tự xoá lỗi của ô khác');
    let emitted = 0;
    group.valueChanges.subscribe(() => emitted++);
    mod.clearCopyFieldErrors(Object.values(group.controls));
    assert.equal(holder.errors, null);
    assert.equal(group.valid, true);
    assert.equal(emitted, 0, 'không phát valueChanges (không gọi vòng lại onParametersChanged)');
  });
}

test('xoá lỗi đặt tay: lỗi «bắt buộc» còn đúng thì vẫn còn; ô không mang lỗi đặt tay giữ nguyên', () => {
  const group = angularForm();
  group.get('sourceFromDate').setValue(null);
  place(group, 'sourceFromDate', 'Bạn chưa chọn khoảng ngày nguồn');
  group.get('adjustValue').setErrors({ other: true });
  mod.clearCopyFieldErrors(Object.values(group.controls));
  assert.deepEqual(group.get('sourceFromDate').errors, { required: true });
  assert.deepEqual(group.get('adjustValue').errors, { other: true });
});


test('ô «Giá trị» đang mang lỗi moneyInput (chuỗi bị từ chối, mô hình null): câu đặt tay KHÔNG đè, chỉ đánh dấu đã chạm', () => {
  const rejected = { moneyInput: { messageKey: 'validate.moneyPrecision', params: { n: 2 } } };
  const control = new FormControl(null, [() => rejected]);
  const error = mod.copyError(form({ adjustMode: 2, adjustValue: control.value }));
  assert.equal(error.key.split('.').pop(), 'noAdjustValue', 'tiền đề: kiểm điều kiện thấy ô như trống');
  mod.placeCopyFieldError(control, mod.copyFieldError(error.field, 'Bạn chưa nhập giá trị điều chỉnh', 2).errors);
  assert.deepEqual(control.errors, rejected);
  assert.equal(control.touched, true);
});

test('ô không mang lỗi moneyInput: câu đặt tay được đặt và ô đánh dấu đã chạm', () => {
  const control = new FormControl(null);
  mod.placeCopyFieldError(control, { copyRule: { messageKey: 'x' } });
  assert.deepEqual(control.errors, { copyRule: { messageKey: 'x' } });
  assert.equal(control.touched, true);
});
