// =============================================================================
// product-service-choices.util.test.mjs — HÀNH VI của ô «Dịch vụ liên kết» tìm phía máy chủ (`ServiceChoicePicker`): từ khoá gửi đi, mục đã chọn / đang liên kết nằm ngoài trang kết quả KHÔNG mất
// (R-02-11-12 / 21), phản hồi muộn bị bỏ, lỗi giữ kết quả cũ, «khách sạn chưa có dịch vụ» khác «không khớp từ khoá», chạm trần 50.
//   Chạy: `node --test scripts/tests/product-service-choices.util.test.mjs` (hoặc `npm run check:unit`).
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { join } from 'node:path';
import { APP, loadTs } from './_ts-loader.mjs';

const FILE = process.env.PRODUCT_CHOICES_FILE || join(APP, 'features', 'main', 'product', 'product-service-choices.util.ts');

let Picker;
let cleanup;
before(async () => {
  const loaded = await loadTs(FILE);
  Picker = loaded.mod.ServiceChoicePicker;
  cleanup = loaded.cleanup;
});
after(() => cleanup?.());

const svc = (id, code, status = true) => ({ id, code, name: code, displayName: `${code} - ${code}`, billType: 1, status });

/** Bộ tìm giả: ghi lại từ khoá và giữ hàm `done` của từng lượt để test trả kết quả theo thứ tự tuỳ ý. */
function rig() {
  const calls = [];
  let changes = 0;
  const picker = new Picker((key, done) => { calls.push({ key, done }); }, () => { changes++; });
  const reply = (list, index = calls.length - 1) => calls[index].done(list);
  return { picker, calls, reply, changes: () => changes };
}
const ids = (options) => options.map((x) => x.id).sort((a, b) => a - b);
/** Ô chọn NHIỀU chỉ giữ được giá trị có mục tương ứng ở lần bấm kế tiếp — mô phỏng đúng điều đó. */
const keptByMultiSelect = (selected, options) => selected.filter((id) => options.some((o) => o.id === id));

test('Tìm phía máy chủ: từ khoá đã cắt khoảng trắng gửi đi; kết quả thành lựa chọn; mỗi đổi trạng thái đều báo vẽ lại', () => {
  const r = rig();
  r.picker.search('  bar  ');
  assert.deepEqual(r.calls.map((c) => c.key), ['bar']);
  assert.equal(r.picker.state, 'loading');
  assert.equal(r.picker.loaded, false);
  r.reply([svc(2, 'BAR')]);
  assert.equal(r.picker.state, 'ready');
  assert.equal(r.picker.loaded, true);
  assert.deepEqual(ids(r.picker.options([], null, 'x')), [2]);
  assert.equal(r.changes(), 2);
});

test('Mục ĐÃ CHỌN ngoài trang kết quả mới VẪN có trong lựa chọn với tên cũ ⇒ ô chọn nhiều không đánh rơi liên kết khi lưu', () => {
  const r = rig();
  r.picker.search('mini');
  r.reply([svc(1, 'MINIBAR')]);
  const selected = [1];
  r.picker.search('bar');
  r.reply([svc(2, 'BAR')]);
  const options = r.picker.options(selected, null, 'x');
  assert.deepEqual(ids(options), [1, 2]);
  assert.equal(options.find((o) => o.id === 1).displayName, 'MINIBAR - MINIBAR');
  assert.deepEqual(keptByMultiSelect([1, 2], options), [1, 2]);
  // Lượt đang tải và lượt không khớp gì cũng không làm mất mục đã chọn.
  r.picker.search('zzz');
  assert.deepEqual(ids(r.picker.options([1], null, 'x')).includes(1), true);
  r.reply([]);
  assert.deepEqual(ids(r.picker.options([1, 2], null, 'x')), [1, 2]);
});

test('Liên kết đã lưu của bản ghi luôn hiện (kể cả đã ngừng — gắn hậu tố — hay nằm ngoài trang đầu); Id chưa từng thấy giữ bằng nhãn #Id', () => {
  const r = rig();
  r.picker.search('');
  r.reply([svc(1, 'AAA')]);
  const linked = [svc(60, 'ZZZ'), svc(7, 'OLD', false)];
  const options = r.picker.options([60, 7], linked, '(ngừng)');
  assert.deepEqual(ids(options), [1, 7, 60]);
  assert.equal(options.find((o) => o.id === 7).displayName, 'OLD - OLD (ngừng)');
  assert.equal(options.find((o) => o.id === 60).displayName, 'ZZZ - ZZZ');
  const unknown = r.picker.options([999], null, 'x');
  assert.equal(unknown.find((o) => o.id === 999).displayName, '#999');
  assert.deepEqual(keptByMultiSelect([999], unknown), [999]);
});

test('Phản hồi MUỘN của từ khoá cũ bị bỏ — danh sách đang hiện đúng với từ khoá mới nhất', () => {
  const r = rig();
  r.picker.search('a');
  r.picker.search('ab');
  r.reply([svc(2, 'AB')], 1);
  r.reply([svc(1, 'A1'), svc(3, 'A3')], 0);
  assert.deepEqual(ids(r.picker.options([], null, 'x')), [2]);
  assert.equal(r.picker.state, 'ready');
});

test('Lỗi tải: trạng thái failed, GIỮ kết quả và mục đã chọn; «Thử lại» gửi lại đúng từ khoá', () => {
  const r = rig();
  r.picker.search('');
  r.reply([svc(1, 'AAA'), svc(2, 'BBB')]);
  r.picker.search('bar');
  r.reply(null);
  assert.equal(r.picker.state, 'failed');
  const options = r.picker.options([1], null, 'x');
  assert.deepEqual(ids(options), [1, 2], 'kết quả trước đó còn chọn tiếp được');
  assert.equal(options.find((o) => o.id === 1).displayName, 'AAA - AAA', 'mục đã chọn giữ tên');
  r.picker.retry();
  assert.equal(r.calls.at(-1).key, 'bar');
  assert.equal(r.picker.state, 'loading');
});

test('«Khách sạn chưa có dịch vụ» CHỈ khi lượt KHÔNG từ khoá trả rỗng; từ khoá không khớp là noMatch; tải lỗi không kết luận gì', () => {
  const r = rig();
  r.picker.search('');
  r.reply(null);
  assert.equal(r.picker.catalogEmpty, false);
  assert.equal(r.picker.loaded, false);
  r.picker.search('');
  r.reply([]);
  assert.equal(r.picker.catalogEmpty, true);
  assert.equal(r.picker.noMatch, false);
  r.picker.search('bar');
  r.reply([svc(2, 'BAR')]);
  assert.equal(r.picker.catalogEmpty, false, 'có dịch vụ khớp từ khoá ⇒ khách sạn có dịch vụ');
  const k = rig();
  k.picker.search('xyz');
  k.reply([]);
  assert.equal(k.picker.noMatch, true);
  assert.equal(k.picker.catalogEmpty, false);
});

test('Chạm trần 50 mục mỗi lượt ⇒ nhắc gõ từ khoá hẹp hơn; 49 mục thì không', () => {
  const list = (n) => Array.from({ length: n }, (_, i) => svc(i + 1, `DV${String(i).padStart(2, '0')}`));
  const r = rig();
  r.picker.search('');
  r.reply(list(49));
  assert.equal(r.picker.truncated, false);
  r.picker.search('dv');
  r.reply(list(50));
  assert.equal(r.picker.truncated, true);
  r.picker.search('dv0');
  assert.equal(r.picker.truncated, false, 'đang tải thì chưa kết luận');
});
