// =============================================================================
// tax-and-service-charge.util.test.mjs — canh các HÀM THUẦN của màn Mức thuế phí (src/app/features/main/tax-and-service-charge/tax-and-service-charge.util.ts).
//   Vì sao: khung giao diện không có khoá cho ô PHỤ THUỘC (ô Mức đổi kiểu theo Loại — UI-02-13) và cho hành vi theo DỮ LIỆU DÒNG (khoá ô + pill theo mức mặc định của khách sạn — R-02-13-10) nên FE tự làm; sai ở đây là:
//   (1) cho nhập thuế ngoài 0 / 5 / 8 / 10 hoặc phí dịch vụ quá 2 chữ số thập phân ⇒ máy chủ từ chối lúc Lưu (R-02-13-3/4); (2) KHÔNG nhận ra mức mặc định ⇒ ô không khoá, nút Xoá vẫn hiện, lưới thiếu pill;
//   (3) đổi Loại mà Mức cũ còn lại ⇒ Mức thuộc miền KHÁC bị gửi đi; (4) thân Thêm / Sửa thiếu trường (`JSON.stringify` bỏ khoá `undefined`) ⇒ lệnh BE là kiểu nullable + [Required] nên bị từ chối, hoặc đồng bộ sai (lessons #13);
//   (5) gửi `hotelId` (A-83: khách sạn do máy chủ suy từ vai trò).
//   Nguồn kiểm: tax-and-service-charge.util.ts nạp bằng `typescript.transpileModule` (scripts/tests/_ts-loader.mjs; KHÔNG thêm gói npm, KHÔNG cần Angular / DOM).
//   Chạy: `npm run check:unit` (thuộc chuỗi `npm run check`) hoặc `node --test scripts/tests/tax-and-service-charge.util.test.mjs`.
//   Giới hạn nói thẳng: chỉ kiểm hàm thuần — KHÔNG dựng component / gọi BE thật (nối dây ở tax-and-service-charge-wiring.test.mjs; hành vi lúc chạy trên trình duyệt: CHƯA KIỂM).
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { existsSync, readFileSync } from '../../../../../0.Core/src/Core/FE/tools/fe-overlay-fs.mjs';
import { join } from 'node:path';
import { APP, ROOT, loadTs } from './_ts-loader.mjs';

let util;
let cleanup;

before(async () => {
  const u = await loadTs(join(APP, 'features', 'main', 'tax-and-service-charge', 'tax-and-service-charge.util.ts'));
  util = u.mod;
  cleanup = u.cleanup;
});

after(() => cleanup?.());

const lowerFirst = (s) => s.charAt(0).toLowerCase() + s.slice(1);
const CREATE_KEYS = ['percentage', 'status', 'type'];
const EDIT_KEYS = ['id', ...CREATE_KEYS].sort();
const wireKeys = (obj) => Object.keys(JSON.parse(JSON.stringify(obj))).sort();

test('hợp đồng không trôi: danh sách khoá khớp api.yaml (dòng «Create/EditTaxAndServiceChargeCommand = [...]», khi có tệp hợp đồng)', (t) => {
  const yaml = join(ROOT, '..', '_contracts', 'modules', 'TaxAndServiceCharge', 'api.yaml');
  if (!existsSync(yaml)) return t.skip('repo không kèm hợp đồng');
  const text = readFileSync(yaml, 'utf8');
  const fieldsOf = (name) => {
    const m = new RegExp(`${name}\\s*=\\s*\\[([^\\]]*)\\]`).exec(text);
    return m ? m[1].split(',').map((s) => lowerFirst(s.trim())).filter(Boolean).sort() : null;
  };
  const create = fieldsOf('CreateTaxAndServiceChargeCommand');
  const edit = fieldsOf('EditTaxAndServiceChargeCommand');
  if (!create || !edit) return t.skip('api.yaml không còn dòng liệt kê trường lệnh — cập nhật test cùng lúc');
  assert.deepEqual(create, CREATE_KEYS, 'CreateTaxAndServiceChargeCommand ≠ khoá của test — cập nhật tax-and-service-charge.util.ts + test cùng lúc');
  assert.deepEqual(edit, EDIT_KEYS, 'EditTaxAndServiceChargeCommand ≠ khoá của test — cập nhật tax-and-service-charge.util.ts + test cùng lúc');
});

test('miền Mức theo Loại: Thuế (0) ⇒ ô chọn; Phí dịch vụ (1) ⇒ ô số; chưa chọn / giá trị lạ ⇒ none (ô Mức khoá); nhận cả chuỗi số', () => {
  assert.equal(util.percentageDomain(0), 'tax');
  assert.equal(util.percentageDomain('0'), 'tax', 'giá trị từ ô chọn / URL có thể là chuỗi');
  assert.equal(util.percentageDomain(1), 'service');
  assert.equal(util.percentageDomain('1'), 'service');
  for (const bad of [null, undefined, '', 'abc', 2, -1, NaN, {}, []]) assert.equal(util.percentageDomain(bad), 'none', `Loại lạ ${JSON.stringify(bad)} ⇒ none`);
  assert.equal(util.isTaxType(0), true);
  assert.equal(util.isTaxType(1), false);
  assert.equal(util.isServiceChargeType(1), true);
  assert.equal(util.isServiceChargeType(null), false);
});

test('ô chọn mức thuế: ĐÚNG bốn giá trị 0 · 5 · 8 · 10 (R-02-13-3, D92), nhãn «n%», mỗi lần gọi trả mảng MỚI', () => {
  const a = util.taxRateOptions();
  assert.deepEqual(a, [{ id: 0, name: '0%' }, { id: 5, name: '5%' }, { id: 8, name: '8%' }, { id: 10, name: '10%' }]);
  a.push({ id: 99, name: 'x' });
  assert.equal(util.taxRateOptions().length, 4, 'không dùng chung tham chiếu — sửa một nơi không đổi nơi khác');
});

test('kiểm Mức THUẾ: chỉ 0 / 5 / 8 / 10; khác (7, 9.5, 100, âm) ⇒ taxRate; kể cả khi gõ dạng chuỗi', () => {
  for (const ok of [0, 5, 8, 10, '10', '8', ' 5 ']) assert.equal(util.percentageError(0, ok), null, `thuế ${ok} hợp lệ`);
  for (const bad of [1, 7, 9.5, 10.01, 11, 100, -5, '7', '5.5']) assert.equal(util.percentageError(0, bad), 'taxRate', `thuế ${bad} bị từ chối`);
});

test('kiểm Mức PHÍ DỊCH VỤ: 0–100, tối đa 2 chữ số thập phân; ngoài khoảng / quá 2 chữ số ⇒ range (dấu phẩy thập phân kiểu Việt cũng nhận)', () => {
  for (const ok of [0, 5, 7.5, 7.55, 12.34, 99.99, 100, '7,5', '7.55']) assert.equal(util.percentageError(1, ok), null, `phí ${ok} hợp lệ`);
  for (const bad of [-0.01, 100.01, 250, 5.555, 0.001, 7.555, '5,555']) assert.equal(util.percentageError(1, bad), 'range', `phí ${bad} bị từ chối`);
  assert.equal(util.percentageError(1, 7.55), null, '7.55 × 100 = 755.0000000000001 trong dấu phẩy động — KHÔNG được báo quá 2 chữ số');
});

test('ô trống / Loại chưa chọn ⇒ KHÔNG báo lỗi miền (lỗi «bắt buộc» là việc của Validators.required)', () => {
  for (const empty of [null, undefined, '', '  ', 'abc']) {
    assert.equal(util.percentageError(0, empty), null);
    assert.equal(util.percentageError(1, empty), null);
  }
  assert.equal(util.percentageError(null, 7), null, 'chưa chọn Loại ⇒ không có miền để kiểm');
  assert.equal(util.percentageError(undefined, 999), null);
});

test('ĐỔI Loại ⇒ ô Mức làm trống (UI-02-13): applyTypeChange luôn trả percentage = null, kể cả khi Mức cũ còn hợp lệ ở miền mới', () => {
  assert.deepEqual(util.applyTypeChange({ percentage: 10 }), { percentage: null });
  assert.deepEqual(util.applyTypeChange({ percentage: 7.5 }), { percentage: null });
  assert.deepEqual(util.applyTypeChange({ percentage: null }), { percentage: null });
});

test('nhận ra MỨC MẶC ĐỊNH của khách sạn (R-02-13-10): CHỈ `isHotelDefault === true` thật; chuỗi / số / thiếu / null ⇒ false', () => {
  assert.equal(util.isHotelDefaultRow({ id: 1, isHotelDefault: true }), true);
  for (const row of [{ isHotelDefault: false }, { isHotelDefault: 'true' }, { isHotelDefault: 1 }, {}, null, undefined, 'x', 5, []]) {
    assert.equal(util.isHotelDefaultRow(row), false, `không phải mức mặc định: ${JSON.stringify(row)}`);
  }
});

test('ghi chú khoá theo Loại: Thuế ⇒ «mức thuế mặc định»; Phí dịch vụ ⇒ «mức phí dịch vụ mặc định» (R-02-13-10)', () => {
  assert.equal(util.defaultLockedNoteKey(0), 'defaultLocked.tax');
  assert.equal(util.defaultLockedNoteKey('0'), 'defaultLocked.tax');
  assert.equal(util.defaultLockedNoteKey(1), 'defaultLocked.serviceCharge');
  assert.equal(util.defaultLockedNoteKey(null), 'defaultLocked.tax', 'Loại lạ ⇒ rơi về câu thuế (không ném lỗi)');
});

test('ghi chú khoá của mức mặc định ĐANG Ngừng sử dụng (dữ liệu cũ): câu riêng — KHÔNG nói «không ngừng sử dụng» cho mức vốn đã ngừng; chỉ status === false thật mới đổi câu', () => {
  assert.equal(util.defaultLockedNoteKey(0, false), 'defaultLockedStopped.tax');
  assert.equal(util.defaultLockedNoteKey(1, false), 'defaultLockedStopped.serviceCharge');
  for (const active of [true, undefined, null, 'false', 0]) {
    assert.equal(util.defaultLockedNoteKey(0, active), 'defaultLocked.tax', `status ${JSON.stringify(active)} ⇒ coi là đang Sử dụng`);
    assert.equal(util.defaultLockedNoteKey(1, active), 'defaultLocked.serviceCharge');
  }
});

test('pill «Mặc định của khách sạn»: dòng mặc định nhận nhãn, dòng khác nhận chuỗi rỗng; sửa TẠI CHỖ; không phải mảng ⇒ trả nguyên', () => {
  const rows = [{ id: 1, isHotelDefault: true }, { id: 2, isHotelDefault: false, defaultLabel: 'cũ' }, { id: 3 }];
  const same = util.withDefaultLabel(rows, 'Mặc định');
  assert.equal(same, rows, 'cùng mảng — chọn dòng / dòng đang chọn không lệch');
  assert.deepEqual(rows.map((r) => r.defaultLabel), ['Mặc định', '', ''], 'nhãn cũ ở dòng không còn là mặc định bị xoá');
  assert.equal(util.withDefaultLabel(null, 'x'), null);
  assert.equal(util.withDefaultLabel(undefined, 'x'), undefined);
  assert.deepEqual(util.withDefaultLabel([null, 5, 'a'], 'x'), [null, 5, 'a'], 'phần tử lạ không ném lỗi');
});

test('tên dòng cho hộp xác nhận / bảng kết quả: «Thuế 10%», «Phí dịch vụ 7,5%»; thiếu dữ liệu ⇒ rỗng', () => {
  const labels = { tax: 'Thuế', serviceCharge: 'Phí dịch vụ' };
  assert.equal(util.levelName({ type: 0, percentage: 10 }, labels), 'Thuế 10%');
  assert.equal(util.levelName({ type: 1, percentage: 7.5 }, labels), 'Phí dịch vụ 7,5%');
  assert.equal(util.levelName({ type: 1, percentage: 5 }, labels), 'Phí dịch vụ 5%');
  assert.equal(util.levelName({ type: 9, percentage: 5 }, labels), '5%');
  assert.equal(util.levelName({ type: 0 }, labels), '');
  assert.equal(util.levelName(null, labels), '');
  assert.equal(util.formatPercentage(7.505), '7,51', 'tối đa 2 chữ số thập phân, dấu phẩy kiểu Việt');
  assert.equal(util.formatPercentage('abc'), '');
});

test('thân THÊM: ĐỦ khoá type · percentage · status (không bị JSON.stringify bỏ), KHÔNG hotelId / id; Mức dạng chuỗi ⇒ số; thiếu ⇒ null (không phải undefined)', () => {
  const full = util.buildCreatePayload({ id: 0, type: 1, percentage: '7,5', status: true, hotelId: 9, defaultLabel: 'x' });
  assert.deepEqual(full, { type: 1, percentage: 7.5, status: true });
  assert.deepEqual(wireKeys(full), CREATE_KEYS, 'khoá trên dây khớp lệnh BE');

  const empty = util.buildCreatePayload({});
  assert.deepEqual(wireKeys(empty), CREATE_KEYS, 'form rỗng vẫn gửi ĐỦ khoá (null) — BE báo «bắt buộc» thay vì thiếu trường');
  assert.deepEqual(JSON.parse(JSON.stringify(empty)), { type: null, percentage: null, status: true });
  assert.deepEqual(util.buildCreatePayload(undefined), { type: null, percentage: null, status: true });
  assert.equal(util.buildCreatePayload({ type: 0, percentage: 10, status: false }).status, false, 'tắt công tắc ⇒ false thật');
  assert.equal('hotelId' in util.buildCreatePayload({ hotelId: 3 }), false, 'KHÔNG hotelId (A-83)');
});

test('thân SỬA: ĐỦ khoá id · type · percentage · status; status là bool THẬT (false giữ false, thiếu ⇒ false chứ không bỏ khoá — lessons #13)', () => {
  const edit = util.buildEditPayload({ type: 0, percentage: 8, status: false, hotelId: 2 }, 41);
  assert.deepEqual(edit, { id: 41, type: 0, percentage: 8, status: false });
  assert.deepEqual(wireKeys(edit), EDIT_KEYS);
  assert.equal(util.buildEditPayload({ type: 1, percentage: 5, status: true }, 7).status, true);
  const missing = util.buildEditPayload({}, 3);
  assert.deepEqual(wireKeys(missing), EDIT_KEYS, 'khoá không bị mất khi form thiếu giá trị');
  assert.equal(typeof missing.status, 'boolean');
  assert.equal(util.buildEditPayload({ type: '1', percentage: '12,5', status: true }, 5).type, 1, 'Loại dạng chuỗi ⇒ số');
});

test('toNumber: số hữu hạn, chuỗi số (cả dấu phẩy), còn lại ⇒ null', () => {
  assert.equal(util.toNumber(5), 5);
  assert.equal(util.toNumber(' 7,5 '), 7.5);
  for (const bad of [null, undefined, '', '  ', 'x', NaN, Infinity, {}, true]) assert.equal(util.toNumber(bad), null);
});
