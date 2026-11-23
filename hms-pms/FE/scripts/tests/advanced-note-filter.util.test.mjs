// =============================================================================
// advanced-note-filter.util.test.mjs — canh các HÀM THUẦN dựng ô lọc cột Loại có «Chưa phân loại» của màn Ghi chú nâng cao (src/app/features/main/advanced-note/advanced-note-filter.util.ts).
//   Vì sao: khung chưa có ô lọc enum cho phép giá trị trống (GAP G6, decisions #7 (c)) ⇒ FE tự dựng mục giả «Chưa phân loại» (id −1) trong ô chọn nhiều của cột Loại; trước khi gọi máy chủ mục giả PHẢI đổi thành cờ
//   `typeUnclassified=true` và `type` chỉ còn giá trị enum thật — nếu id giả −1 lọt lên dây, BE (`CommaSeparatedEnumListBinder<EAdvancedNoteType>`) coi như giá trị lạ và lọc sai / báo lỗi; nếu cờ bị rơi thì «Chưa phân loại»
//   không bao giờ lọc ra dòng Loại trống (R-01-05-12). Cùng hàm phải phục vụ CẢ SearchPaged lẫn Count (hàng chip) — màn ghi đè `convertArrayParamsToString` (xem advanced-note-wiring.test.mjs).
//   Nguồn kiểm: advanced-note-filter.util.ts nạp bằng `typescript.transpileModule` (scripts/tests/_ts-loader.mjs; KHÔNG thêm gói npm, KHÔNG cần Angular / DOM). Giới hạn nói thẳng: chỉ kiểm hàm thuần — KHÔNG dựng ô chọn thật / gọi BE.
//   Chạy: `npm run check:unit` (thuộc chuỗi `npm run check`) hoặc `node --test scripts/tests/advanced-note-filter.util.test.mjs`.
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { join } from 'node:path';
import { APP, loadTs } from './_ts-loader.mjs';

let util;
let model;
let cleanup;
let cleanupModel;

before(async () => {
  const u = await loadTs(join(APP, 'features', 'main', 'advanced-note', 'advanced-note-filter.util.ts'));
  util = u.mod;
  cleanup = u.cleanup;
  const m = await loadTs(join(APP, 'features', 'main', 'advanced-note', 'advanced-note.model.ts'));
  model = m.mod;
  cleanupModel = m.cleanup;
});

after(() => { cleanup?.(); cleanupModel?.(); });

const ENUM = [{ id: 0, name: 'Khách thấy được' }, { id: 1, name: 'Chỉ nhân viên thấy' }];

test('id giả «Chưa phân loại» là số ÂM (không thể trùng giá trị enum byte)', () => {
  assert.equal(model.ADVANCED_NOTE_TYPE_UNCLASSIFIED_ID, -1);
  assert.ok(model.ADVANCED_NOTE_TYPE_UNCLASSIFIED_ID < 0);
});

test('buildTypeFilterOptions: «Chưa phân loại» ĐỨNG ĐẦU rồi các giá trị enum thật theo thứ tự nguồn', () => {
  const opts = util.buildTypeFilterOptions(ENUM, 'Chưa phân loại');
  assert.deepEqual(opts, [{ id: -1, name: 'Chưa phân loại' }, { id: 0, name: 'Khách thấy được' }, { id: 1, name: 'Chỉ nhân viên thấy' }]);
});

test('buildTypeFilterOptions: nguồn lạ / trống ⇒ chỉ còn mục «Chưa phân loại»; phần tử hỏng và id giả trùng bị bỏ (không bịa mục)', () => {
  for (const bad of [undefined, null, 'x', 7, {}, []]) {
    assert.deepEqual(util.buildTypeFilterOptions(bad, 'CPL'), [{ id: -1, name: 'CPL' }], `nguồn ${JSON.stringify(bad)}`);
  }
  const mixed = [null, 'lạ', { id: 'a', name: 'sai id' }, { id: 1.5, name: 'id lẻ' }, { id: 0 }, { id: -1, name: 'đè mục giả' }, { id: '1', name: 'Chuỗi số' }];
  assert.deepEqual(util.buildTypeFilterOptions(mixed, 'CPL'), [{ id: -1, name: 'CPL' }, { id: 1, name: 'Chuỗi số' }]);
});

test('buildTypeFilterOptions: KHÔNG sửa nguồn (categoryData dùng chung toàn app)', () => {
  const src = JSON.parse(JSON.stringify(ENUM));
  const frozen = Object.freeze(src.map((x) => Object.freeze({ ...x })));
  util.buildTypeFilterOptions(frozen, 'CPL');
  assert.deepEqual(src, ENUM);
});

test('splitTypeFilter: mảng / chuỗi nối dấu phẩy / số đơn đều tách đúng giá trị thật và cờ «Chưa phân loại»', () => {
  assert.deepEqual(util.splitTypeFilter([-1, 0]), { types: [0], unclassified: true });
  assert.deepEqual(util.splitTypeFilter('-1,0,1'), { types: [0, 1], unclassified: true });
  assert.deepEqual(util.splitTypeFilter(' 1 , 0 '), { types: [1, 0], unclassified: false });
  assert.deepEqual(util.splitTypeFilter(1), { types: [1], unclassified: false });
  assert.deepEqual(util.splitTypeFilter(0), { types: [0], unclassified: false }, '0 là giá trị hợp lệ («Khách thấy được»), KHÔNG phải trống');
  assert.deepEqual(util.splitTypeFilter(['-1', '1']), { types: [1], unclassified: true });
});

test('splitTypeFilter: trống / lạ ⇒ không lọc; số lẻ, số âm khác id giả, chữ bị bỏ; trùng được gộp', () => {
  for (const empty of [undefined, null, '', [], ',', ' ']) assert.deepEqual(util.splitTypeFilter(empty), { types: [], unclassified: false }, `giá trị ${JSON.stringify(empty)}`);
  assert.deepEqual(util.splitTypeFilter(['x', 2.5, null, undefined, -5, '1.5', {}]), { types: [], unclassified: false });
  assert.deepEqual(util.splitTypeFilter([1, 1, '1', 0, 0]), { types: [1, 0], unclassified: false });
});

test('applyTypeFilter: chỉ chọn giá trị enum ⇒ type "0,1" và KHÔNG có cờ typeUnclassified', () => {
  const out = util.applyTypeFilter({ type: [0, 1], pageIndex: 1, pageSize: 50 });
  assert.equal(out.type, '0,1');
  assert.ok(!('typeUnclassified' in out));
  assert.equal(out.pageIndex, 1);
  assert.equal(out.pageSize, 50);
});

test('applyTypeFilter: chọn «Chưa phân loại» + giá trị thật ⇒ type chỉ còn giá trị thật + typeUnclassified === true (mục giả KHÔNG lọt lên dây)', () => {
  for (const type of [[-1, 0], '-1,0', ['-1', '0']]) {
    const out = util.applyTypeFilter({ type });
    assert.equal(out.type, '0');
    assert.strictEqual(out.typeUnclassified, true);
    assert.ok(!JSON.stringify(out).includes('-1'), 'id giả −1 không được lọt vào tham số gửi máy chủ');
  }
});

test('applyTypeFilter: CHỈ chọn «Chưa phân loại» ⇒ BỎ khoá type (không gửi type rỗng), cờ typeUnclassified === true', () => {
  const out = util.applyTypeFilter({ type: [-1] });
  assert.ok(!('type' in out), 'type rỗng không được gửi (BE bind chuỗi rỗng thành danh sách trống nhưng dây phải sạch)');
  assert.strictEqual(out.typeUnclassified, true);
});

test('applyTypeFilter: không chọn gì ⇒ không có type lẫn typeUnclassified (không lọc)', () => {
  for (const type of [undefined, null, '', []]) {
    const out = util.applyTypeFilter({ type, code: 'A' });
    assert.ok(!('type' in out) && !('typeUnclassified' in out));
    assert.equal(out.code, 'A');
  }
});

test('applyTypeFilter: cờ typeUnclassified CŨ / lạ trong params bị bỏ khi không chọn «Chưa phân loại» (cờ chỉ do mục giả sinh ra)', () => {
  const out = util.applyTypeFilter({ type: '0', typeUnclassified: true });
  assert.ok(!('typeUnclassified' in out));
  assert.equal(out.type, '0');
  assert.ok(!('typeUnclassified' in util.applyTypeFilter({ typeUnclassified: true })));
});

test('applyTypeFilter: KHÔNG sửa params gốc (ô lọc vẫn đọc params.type có mục giả) và trả BẢN SAO mới', () => {
  const params = { type: [-1, 0], status: 'true', pageIndex: 2 };
  const before = JSON.parse(JSON.stringify(params));
  const out = util.applyTypeFilter(params);
  assert.notStrictEqual(out, params);
  assert.deepEqual(params, before);
  assert.deepEqual(out.status, 'true');
});

test('applyTypeFilter: giữ nguyên mọi tham số khác (Mã, Tên, Trạng thái, sắp xếp, phân trang) — dùng chung cho Count của hàng chip', () => {
  const out = util.applyTypeFilter({ code: 'A1', name: 'biển', status: 'false', sortby: 'name', sorttype: 'asc', pageIndex: 3, pageSize: 100, type: '-1' });
  assert.deepEqual(out, { code: 'A1', name: 'biển', status: 'false', sortby: 'name', sorttype: 'asc', pageIndex: 3, pageSize: 100, typeUnclassified: true });
});

test('applyTypeFilter: params null / undefined ⇒ đối tượng rỗng (không ném lỗi)', () => {
  assert.deepEqual(util.applyTypeFilter(null), {});
  assert.deepEqual(util.applyTypeFilter(undefined), {});
});
