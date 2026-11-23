// =============================================================================
// service-type-payload.util.test.mjs — canh các HÀM THUẦN của hộp Thêm / Sửa loại dịch vụ (src/app/features/main/service-type/service-type-payload.util.ts).
//   Vì sao: khung giao diện không có khoá cho hành vi phụ thuộc theo Bản chất (spec G1 / G3) nên FE tự làm; sai ở đây là gửi lên máy chủ thân sai luật:
//   (1) Doanh thu mà vẫn gửi `paymentKind` ⇒ BE từ chối «Loại thanh toán không hợp lệ» (R-02-09-10: PHẢI trống); (2) Gắn phòng bị mặc định `false` khi người dùng chưa chọn ⇒ lọt qua [Required] của lệnh `bool?`
//   (R-02-09-9, bài học Newtonsoft của PMS); (3) khoá `undefined` bị JSON.stringify bỏ mất ⇒ lệnh Sửa thiếu trường; (4) chọn Thanh toán không điền sẵn Không / chọn Doanh thu không xoá giá trị điền sẵn (PRD 9.10).
//   Nguồn kiểm: service-type-payload.util.ts nạp bằng `typescript.transpileModule` (scripts/tests/_ts-loader.mjs; KHÔNG thêm gói npm, KHÔNG cần Angular / DOM).
//   Chạy: `npm run check:unit` (thuộc chuỗi `npm run check`) hoặc `node --test scripts/tests/service-type-payload.util.test.mjs`.
//   Giới hạn nói thẳng: chỉ kiểm hàm thuần — KHÔNG dựng component / gọi BE thật (luồng khoá ba ô, M3 / M4 / M6 là hành vi lúc chạy, soi tay).
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { existsSync, readFileSync } from '../../../../../0.Core/src/Core/FE/tools/fe-overlay-fs.mjs';
import { join } from 'node:path';
import { APP, ROOT, loadTs } from './_ts-loader.mjs';

let util;
let cleanup;

before(async () => {
  const u = await loadTs(join(APP, 'features', 'main', 'service-type', 'service-type-payload.util.ts'));
  util = u.mod;
  cleanup = u.cleanup;
});

after(() => cleanup?.());

const lowerFirst = (s) => s.charAt(0).toLowerCase() + s.slice(1);
const CREATE_KEYS = ['code', 'name', 'nature', 'paymentKind', 'requireRoom', 'status'].sort();
const EDIT_KEYS = ['id', ...CREATE_KEYS].sort();
const wireKeys = (obj) => Object.keys(JSON.parse(JSON.stringify(obj))).sort();

test('hợp đồng không trôi: danh sách khoá khớp api.yaml (dòng «Create/EditServiceTypeCommand = [...]», khi có tệp hợp đồng)', (t) => {
  const yaml = join(ROOT, '..', '_contracts', 'modules', 'ServiceType', 'api.yaml');
  if (!existsSync(yaml)) return t.skip('repo không kèm hợp đồng');
  const text = readFileSync(yaml, 'utf8');
  const fieldsOf = (name) => {
    const m = new RegExp(`${name}\\s*=\\s*\\[([^\\]]*)\\]`).exec(text);
    return m ? m[1].split(',').map((s) => lowerFirst(s.trim())).filter(Boolean).sort() : null;
  };
  const create = fieldsOf('CreateServiceTypeCommand');
  const edit = fieldsOf('EditServiceTypeCommand');
  if (!create || !edit) return t.skip('api.yaml không còn dòng liệt kê trường lệnh — cập nhật test cùng lúc');
  assert.deepEqual(create, CREATE_KEYS, 'CreateServiceTypeCommand ≠ khoá của test — cập nhật service-type-payload.util.ts + test cùng lúc');
  assert.deepEqual(edit, EDIT_KEYS, 'EditServiceTypeCommand ≠ khoá của test — cập nhật service-type-payload.util.ts + test cùng lúc');
});

test('Bản chất = Thanh toán: Loại thanh toán HIỆN với giá trị Thanh toán (0) và Gắn phòng điền sẵn Không (false) — ghi nhớ là máy điền', () => {
  const next = util.applyNatureChange(1, { requireRoom: null, paymentKind: null, requireRoomAutoFilled: false });
  assert.deepEqual(next, { requireRoom: false, paymentKind: 0, requireRoomAutoFilled: true });
  assert.equal(util.isPaymentNature(1), true);
  assert.equal(util.isPaymentNature('1'), true, 'giá trị từ URL / chuỗi vẫn là Thanh toán');
  assert.equal(util.isPaymentNature(0), false);
  assert.equal(util.isPaymentNature(null), false);
});

test('Bản chất → Thanh toán KHÔNG ghi đè Gắn phòng người dùng đã chọn: true / false do người dùng ⇒ GIỮ; chỉ trống hoặc do máy điền mới điền Không', () => {
  const keepTrue = util.applyNatureChange(1, { requireRoom: true, paymentKind: null, requireRoomAutoFilled: false });
  assert.deepEqual(keepTrue, { requireRoom: true, paymentKind: 0, requireRoomAutoFilled: false }, 'người dùng (hoặc bản ghi đã lưu) chọn Có ⇒ GIỮ, không phải máy điền');
  const keepFalse = util.applyNatureChange(1, { requireRoom: false, paymentKind: null, requireRoomAutoFilled: false });
  assert.deepEqual(keepFalse, { requireRoom: false, paymentKind: 0, requireRoomAutoFilled: false }, 'false do người dùng chọn cũng giữ và KHÔNG bị gắn cờ máy điền');
  const fillEmpty = util.applyNatureChange(1, { requireRoom: null, paymentKind: null, requireRoomAutoFilled: false });
  assert.deepEqual(fillEmpty, { requireRoom: false, paymentKind: 0, requireRoomAutoFilled: true }, 'ô trống ⇒ điền Không, ghi nhớ do máy điền');
  const refill = util.applyNatureChange(1, { requireRoom: false, paymentKind: null, requireRoomAutoFilled: true });
  assert.deepEqual(refill, { requireRoom: false, paymentKind: 0, requireRoomAutoFilled: true }, 'giá trị đang là do máy điền ⇒ vẫn là máy điền');
});

test('Vòng Doanh thu → Thanh toán → Doanh thu: `true` người dùng chọn KHÔNG mất; false do máy điền thì xoá về null', () => {
  let s = { requireRoom: true, paymentKind: null, requireRoomAutoFilled: false };   // SỬA loại chưa có dịch vụ, bản ghi lưu Gắn phòng = Có
  s = util.applyNatureChange(1, s);
  assert.strictEqual(s.requireRoom, true, 'sang Thanh toán vẫn Có');
  s = util.applyNatureChange(0, s);
  assert.deepEqual(s, { requireRoom: true, paymentKind: null, requireRoomAutoFilled: false }, 'về Doanh thu vẫn Có — không bị xoá');
  let m = util.applyNatureChange(1, { requireRoom: null, paymentKind: null, requireRoomAutoFilled: false });   // THÊM, ô trống ⇒ máy điền Không
  m = util.applyNatureChange(0, { ...m, paymentKind: 1 });
  assert.deepEqual(m, { requireRoom: null, paymentKind: null, requireRoomAutoFilled: false }, 'false do máy điền ⇒ về «chưa chọn» khi sang Doanh thu');
});

test('Bản chất = Doanh thu: Loại thanh toán ẨN + xoá giá trị; Gắn phòng do MÁY điền về «chưa chọn», do NGƯỜI chọn thì GIỮ', () => {
  const afterPayment = util.applyNatureChange(1, { requireRoom: null, paymentKind: null, requireRoomAutoFilled: false });
  const back = util.applyNatureChange(0, { ...afterPayment, paymentKind: 2 });
  assert.deepEqual(back, { requireRoom: null, paymentKind: null, requireRoomAutoFilled: false }, 'Không điền sẵn khi Doanh thu — buộc chọn Có / Không (R-02-09-9)');
  const userPicked = util.applyNatureChange(0, { requireRoom: true, paymentKind: 3, requireRoomAutoFilled: false });
  assert.deepEqual(userPicked, { requireRoom: true, paymentKind: null, requireRoomAutoFilled: false }, 'người dùng đã chọn Có ⇒ đổi sang Doanh thu KHÔNG xoá');
  const userFalse = util.applyNatureChange(0, { requireRoom: false, paymentKind: null, requireRoomAutoFilled: false });
  assert.strictEqual(userFalse.requireRoom, false, 'false do người dùng chọn là giá trị thật — không bị coi là trống');
});

test('Thêm — Doanh thu: Loại thanh toán LUÔN null kể cả khi ô còn giá trị cũ; Gắn phòng giữ đúng giá trị chọn', () => {
  const p = util.buildCreatePayload({ code: '  PHONG ', name: ' Tiền phòng  ', nature: 0, requireRoom: true, paymentKind: 2, status: true });
  assert.deepEqual(p, { code: 'PHONG', name: 'Tiền phòng', nature: 0, requireRoom: true, paymentKind: null, status: true });
  assert.deepEqual(wireKeys(p), CREATE_KEYS, 'khoá paymentKind có mặt (null tường minh), KHÔNG có id / hotelId');
});

test('Thêm — Thanh toán: giữ Loại thanh toán (kể cả 0) và Gắn phòng false (không bị bỏ / thành null)', () => {
  const p = util.buildCreatePayload({ code: 'COC', name: 'Đặt cọc', nature: 1, requireRoom: false, paymentKind: 1, status: true });
  assert.deepEqual(p, { code: 'COC', name: 'Đặt cọc', nature: 1, requireRoom: false, paymentKind: 1, status: true });
  const zero = util.buildCreatePayload({ code: 'TT', name: 'Thanh toán', nature: 1, requireRoom: false, paymentKind: 0, status: true });
  assert.strictEqual(zero.paymentKind, 0, '0 là Loại thanh toán hợp lệ (Thanh toán) — KHÔNG thành null');
  assert.strictEqual(zero.requireRoom, false);
});

test('Gắn phòng chưa chọn gửi null — KHÔNG mặc định false (máy chủ bắt [Required])', () => {
  for (const v of [null, undefined, '', 'true']) {
    const p = util.buildCreatePayload({ code: 'A', name: 'B', nature: 0, requireRoom: v, status: true });
    assert.strictEqual(p.requireRoom, null, `requireRoom=${JSON.stringify(v)} phải ra null`);
  }
  assert.strictEqual(util.requireRoomOrNull(true), true);
  assert.strictEqual(util.requireRoomOrNull(false), false);
  const noNature = util.buildCreatePayload({ code: 'A', name: 'B', nature: null, requireRoom: false, paymentKind: 3, status: true });
  assert.deepEqual([noNature.nature, noNature.paymentKind], [null, null], 'Bản chất chưa chọn ⇒ nature null và paymentKind null (máy chủ báo «Bản chất không được để trống»)');
});

test('Tái khoá sau KEY_ATTRIBUTE_LOCKED: chép lại ba giá trị GỐC từ bản ghi đã lưu (kể cả false / 0), không giữ giá trị người dùng vừa đổi', () => {
  const dto = { nature: 1, requireRoom: false, paymentKind: 0, status: true };   // bản ghi đã lưu; người dùng đổi trong form rồi bị từ chối
  assert.deepEqual(util.pickLockableValues(dto), { nature: 1, requireRoom: false, paymentKind: 0 }, 'false và 0 là giá trị thật — không thành null');
  assert.deepEqual(util.pickLockableValues({ nature: 0, requireRoom: true, paymentKind: 2 }), { nature: 0, requireRoom: true, paymentKind: null }, 'Doanh thu ⇒ paymentKind null');
  assert.deepEqual(util.pickLockableValues({}), { nature: null, requireRoom: null, paymentKind: null });
  assert.strictEqual(util.pickLockableValues(null), null, 'không có bản ghi ⇒ không có gì để chép');
});

test('Sửa gửi ĐỦ khoá (id + 6 trường) — kể cả khi form trả giá trị thiếu: không khoá nào là undefined', () => {
  const p = util.buildEditPayload({ code: ' X ', name: ' Y ', nature: 1, requireRoom: false, paymentKind: 3, status: false }, 7);
  assert.deepEqual(p, { id: 7, code: 'X', name: 'Y', nature: 1, requireRoom: false, paymentKind: 3, status: false });
  assert.deepEqual(wireKeys(p), EDIT_KEYS);
  const empty = util.buildEditPayload({}, 9);
  assert.deepEqual(wireKeys(empty), EDIT_KEYS, 'raw trống hoàn toàn: mọi khoá VẪN có mặt sau vòng JSON');
  for (const [k, v] of Object.entries(empty)) assert.notEqual(v, undefined, `khoá ${k} là undefined ⇒ bị JSON bỏ mất`);
  assert.strictEqual(empty.status, true, 'Trạng thái chỉ false khi đúng false (mặc định bật — R-02-09-15)');
});

test('Sửa — Doanh thu cũng ép paymentKind = null (ô ẩn có thể còn giá trị cũ trong getRawValue)', () => {
  const p = util.buildEditPayload({ code: 'A', name: 'B', nature: 0, requireRoom: true, paymentKind: 2, status: true }, 3);
  assert.strictEqual(p.paymentKind, null);
});

test('sumActiveCount cộng dịch vụ ĐANG Sử dụng; dòng lạ / âm / không phải số tính 0', () => {
  assert.equal(util.sumActiveCount([]), 0);
  assert.equal(util.sumActiveCount([{ activeCount: 2 }, { activeCount: 3 }]), 5);
  assert.equal(util.sumActiveCount([{ activeCount: 0 }, { activeCount: -1 }, { activeCount: null }, {}, null, undefined, { activeCount: Number.NaN }]), 0);
});
