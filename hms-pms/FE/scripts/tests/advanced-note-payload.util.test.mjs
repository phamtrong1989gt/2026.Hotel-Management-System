// =============================================================================
// advanced-note-payload.util.test.mjs — canh HÀM THUẦN dựng thân lệnh Thêm / Sửa của màn Ghi chú nâng cao (src/app/features/main/advanced-note/advanced-note-payload.util.ts).
//   Vì sao: (1) lệnh Sửa là GHI ĐÈ ĐẦY ĐỦ — `type` trống nghĩa là đặt lại «Chưa phân loại», nên thân Sửa PHẢI mang khoá `type` (null khi trống) chứ không bỏ khoá; (2) mục «Chưa phân loại» của ô chọn trả chuỗi rỗng `''`
//   ⇒ phải thành null (không gửi chuỗi rỗng cho kiểu enum); giá trị 0 («Khách thấy được») là HỢP LỆ — bẫy `x || null` làm mất nó; (3) `status` luôn là bool tường minh (lệnh Sửa `bool?` + [Required], mặc định bật chỉ đúng ở Thêm);
//   (4) Mã / Tên cắt khoảng trắng (BR-M01-047); (5) KHÔNG có `hotelId` (HotelId do máy chủ suy từ vai trò — A-83, R-01-05-17) và Thêm KHÔNG có `id`.
//   Nguồn kiểm: advanced-note-payload.util.ts nạp bằng `typescript.transpileModule` (scripts/tests/_ts-loader.mjs; KHÔNG thêm gói npm, KHÔNG cần Angular / DOM). Giới hạn nói thẳng: chỉ kiểm hàm thuần — KHÔNG dựng hộp thật / gọi BE.
//   Chạy: `npm run check:unit` (thuộc chuỗi `npm run check`) hoặc `node --test scripts/tests/advanced-note-payload.util.test.mjs`.
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { join } from 'node:path';
import { APP, loadTs } from './_ts-loader.mjs';

let util;
let cleanup;

before(async () => {
  const u = await loadTs(join(APP, 'features', 'main', 'advanced-note', 'advanced-note-payload.util.ts'));
  util = u.mod;
  cleanup = u.cleanup;
});

after(() => cleanup?.());

/** Giá trị thô GIỐNG `form.getRawValue()` của hộp: đủ ô, kể cả `id: 0` của chế độ Thêm. */
const raw = (over = {}) => ({ id: 0, code: '  PHONG_BIEN ', name: ' Phòng hướng biển  ', type: null, status: true, ...over });
/** Thân như dây thật (JSON): `undefined` biến mất, `null` còn. */
const wire = (payload) => JSON.parse(JSON.stringify(payload));

test('Thêm: KHÔNG có id, đúng bốn khoá, Mã / Tên đã cắt khoảng trắng, Loại trống ⇒ null', () => {
  const p = wire(util.buildSavePayload(raw(), false));
  assert.deepEqual(Object.keys(p).sort(), ['code', 'name', 'status', 'type']);
  assert.equal(p.code, 'PHONG_BIEN');
  assert.equal(p.name, 'Phòng hướng biển');
  assert.strictEqual(p.type, null);
  assert.strictEqual(p.status, true);
});

test('Sửa: có id và LUÔN mang khoá `type` (null khi trống — máy chủ đặt lại «Chưa phân loại», KHÔNG bỏ khoá)', () => {
  const p = wire(util.buildSavePayload(raw({ id: 7 }), true));
  assert.deepEqual(Object.keys(p).sort(), ['code', 'id', 'name', 'status', 'type']);
  assert.equal(p.id, 7);
  assert.ok('type' in p, 'thân Sửa phải có khoá type');
  assert.strictEqual(p.type, null);
});

test('Loại: mục «Chưa phân loại» của ô chọn trả "" / undefined / NaN / chuỗi chữ ⇒ null; KHÔNG bao giờ gửi chuỗi rỗng', () => {
  for (const t of ['', '  ', undefined, null, NaN, 'abc', {}, []]) {
    assert.strictEqual(util.buildSavePayload(raw({ type: t }), true).type, null, `type ${JSON.stringify(t)}`);
    assert.strictEqual(util.buildSavePayload(raw({ type: t }), false).type, null);
  }
});

test('Loại: 0 («Khách thấy được») và 1 («Chỉ nhân viên thấy») được GIỮ — 0 không bị coi là trống; chuỗi số được đổi thành số', () => {
  assert.strictEqual(util.buildSavePayload(raw({ type: 0 }), false).type, 0);
  assert.strictEqual(util.buildSavePayload(raw({ type: 1 }), true).type, 1);
  assert.strictEqual(util.buildSavePayload(raw({ type: '0' }), false).type, 0);
  assert.strictEqual(util.buildSavePayload(raw({ type: '1' }), true).type, 1);
});

test('Loại ngoài miền (vd 5) KHÔNG bị FE tự sửa / chặn — máy chủ trả TYPE_INVALID «Loại không hợp lệ» dưới ô (hàm không bịa luật)', () => {
  assert.strictEqual(util.buildSavePayload(raw({ type: 5 }), false).type, 5);
});

test('Trạng thái: luôn bool tường minh — true / false giữ nguyên; thiếu / null / chuỗi ⇒ false (không bật lặng lẽ)', () => {
  assert.strictEqual(util.buildSavePayload(raw({ status: true }), true).status, true);
  assert.strictEqual(util.buildSavePayload(raw({ status: false }), true).status, false);
  for (const s of [undefined, null, 'true', 1, 0]) assert.strictEqual(util.buildSavePayload(raw({ status: s }), true).status, false, `status ${JSON.stringify(s)}`);
});

test('thân gửi KHÔNG có hotelId dù form / getRawValue có mang (HotelId do máy chủ suy từ vai trò — A-83, R-01-05-17; đột biến «thêm hotelId» phải ĐỎ)', () => {
  for (const isEdit of [false, true]) {
    const p = wire(util.buildSavePayload(raw({ id: 3, hotelId: 5, HotelId: 5, createdUser: 1 }), isEdit));
    assert.ok(!('hotelId' in p) && !('HotelId' in p) && !('createdUser' in p), `thân ${isEdit ? 'Sửa' : 'Thêm'} chỉ mang khoá của lệnh`);
    assert.deepEqual(Object.keys(p).sort(), isEdit ? ['code', 'id', 'name', 'status', 'type'] : ['code', 'name', 'status', 'type']);
  }
});

test('Mã / Tên không phải chuỗi ⇒ "" (máy chủ / validator của form từ chối), không ném lỗi; id lạ ở chế độ Sửa ⇒ bỏ khoá id', () => {
  const p = util.buildSavePayload(raw({ code: null, name: undefined }), false);
  assert.equal(p.code, '');
  assert.equal(p.name, '');
  assert.ok(!('id' in wire(util.buildSavePayload(raw({ id: 'abc' }), true))));
  assert.equal(util.buildSavePayload(raw({ id: '9' }), true).id, 9);
});
