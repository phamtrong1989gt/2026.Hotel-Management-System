// =============================================================================
// room-block-ux-fix-20261224.test.mjs — canh các sửa của «dev 2026-12-24 chốt review UX» ở module RoomBlock (chỉ FE, không đổi nghiệp vụ):
//   S9  ô «Loại» là radio có nhãn + MỘT dòng mô tả «Tên: mô tả» (hộp Khoá phòng + hộp Khoá hàng loạt); mô tả dựng MỘT lần cho một danh mục (mảng ổn định);
//   S1d hộp Mở khoá = tiêu đề + MỘT câu «Phòng nhận khách lại từ …»; cảnh báo trùng đơn không nói «module» / «máy chủ»; i18n vi = en;
//   S11 chính tả «Xoá».
// Đọc mã nguồn bằng chuỗi (component Angular không chạy được trong node thuần) + chạy ĐÚNG đoạn getter `typeOptions` lấy từ mã thật.
// Đổi thư mục nguồn bằng ROOM_BLOCK_UX_DIR (dùng cho tự kiểm đột biến trên bản sao).
// =============================================================================
import test from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from './_component-source.mjs';
import { join } from 'node:path';
import ts from 'typescript';
import { APP } from './_ts-loader.mjs';

const DIR = process.env.ROOM_BLOCK_UX_DIR || join(APP, 'features', 'main', 'room-block');
const code = (text) => text.replace(/<!--[\s\S]*?-->/g, '').replace(/\/\*[\s\S]*?\*\//g, '').replace(/^\s*\/\/.*$/gm, '').replace(/\s\/\/.*$/gm, '');
const read = (...p) => code(readFileSync(join(DIR, ...p), 'utf8'));
const i18n = (lang) => JSON.parse(readFileSync(join(DIR, 'i18n', `${lang}.json`), 'utf8'));

const base = read('dialogs', 'room-block-dialog.base.ts');
const formHtml = read('form', 'room-block-form.component.html');
const batchHtml = read('batch', 'room-block-batch.component.html');
const list = read('room-block.component.ts');

/** Dựng lớp T chỉ chứa getter `typeOptions` (+ bộ nhớ) từ MÃ THẬT của lớp nền; translate / categoryData do test cấp. */
function makeTypeOptionsHost(categoryData) {
  const start = base.indexOf('private typeOptionsMemo');
  const end = base.indexOf('constructor(injector');
  assert.ok(start > 0 && end > start, 'không tìm thấy getter typeOptions trong lớp nền');
  const js = ts.transpileModule(
    `function make(ROOM_BLOCK_TYPE) { class T { translate: any; categoryData: any; ${base.slice(start, end)} } return T; }`,
    { compilerOptions: { target: ts.ScriptTarget.ES2022 } },
  ).outputText;
  const T = new Function(`${js}; return make;`)()({ OutOfOrder: 0, OutOfService: 1 });
  const host = new T();
  host.translate = { instant: (key) => `T(${key})` };
  host.categoryData = categoryData;
  return host;
}

test('S9: ô «Loại» của hộp Khoá phòng và Khoá hàng loạt là radio có nhãn «Tên: mô tả», không còn ô chọn', () => {
  for (const [name, html] of [['form', formHtml], ['batch', batchHtml]]) {
    assert.match(html, /<ct-field type="radio" \[options\]="controlOptions\.type" \[dataSource\]="typeOptions" optionFormat="\{name\}: \{hint\}" \/>/, `${name}: Loại phải là radio + typeOptions`);
    assert.ok(!/<ct-field type="select" \[options\]="controlOptions\.type"/.test(html), `${name}: không còn ô chọn Loại`);
  }
});

test('S9: typeOptions thêm mô tả theo id (0 có ngày cuối · 1 dài hạn) và trả CÙNG một mảng khi danh mục không đổi', () => {
  const cat = [{ id: 0, name: 'Hỏng tạm thời' }, { id: 1, name: 'Ngừng phục vụ' }, { id: 7, name: 'Lạ' }];
  const host = makeTypeOptionsHost({ roomBlockTypes: cat });
  const a = host.typeOptions;
  assert.deepEqual(a.map((o) => [o.id, o.name, o.hint]), [
    [0, 'Hỏng tạm thời', 'T(room-block.typeHint.outOfOrder)'],
    [1, 'Ngừng phục vụ', 'T(room-block.typeHint.outOfService)'],
    [7, 'Lạ', ''],
  ]);
  assert.equal(host.typeOptions, a, 'mảng mới mỗi vòng kiểm tra thay đổi làm radio vẽ lại');
  host.categoryData = { roomBlockTypes: [{ id: 0, name: 'Khác' }] };
  assert.notEqual(host.typeOptions, a, 'danh mục đổi ⇒ dựng lại');
  assert.deepEqual(host.typeOptions.map((o) => o.name), ['Khác']);
  host.categoryData = undefined;
  assert.deepEqual(host.typeOptions, [], 'danh mục chưa nạp ⇒ rỗng, không lỗi');
});

test('S9: hai dòng mô tả có ở vi và en; vi đúng lời dev chốt', () => {
  const vi = i18n('vi')['room-block'];
  const en = i18n('en')['room-block'];
  assert.equal(vi.typeHint.outOfOrder, 'có ngày cuối');
  assert.equal(vi.typeHint.outOfService, 'dài hạn, không có ngày cuối');
  assert.ok(en.typeHint.outOfOrder && en.typeHint.outOfService);
});

test('S1d: hộp Mở khoá chỉ có tiêu đề + MỘT câu; không còn câu mở đầu / câu «sau khi mở» / chữ «máy chủ»', () => {
  const close = list.slice(list.indexOf('async closeRow'));
  assert.match(close, /message: this\.translate\.instant\(closeDate \? 'room-block\.close\.effectDate' : 'room-block\.close\.effectNoDate', params\),/);
  assert.ok(!/room-block\.close\.(line1|after)/.test(list), 'khoá i18n cũ không còn được dùng');
  for (const lang of ['vi', 'en']) {
    const r = i18n(lang)['room-block'];
    assert.ok(!('line1' in r.close) && !('after' in r.close), `${lang}: close.line1 / after phải bỏ`);
  }
  const vi = i18n('vi')['room-block'];
  assert.equal(vi.close.effectDate, 'Phòng nhận khách lại từ {{date}}.');
  assert.equal(vi.close.effectNoDate, 'Phòng nhận khách lại từ ngày hệ thống.');
});

test('S1d: lời trong hộp tiếng Việt không nói «module» / «máy chủ»; cảnh báo trùng đơn chỉ đường tới màn Sơ đồ phòng / Đặt phòng', () => {
  const vi = JSON.stringify(i18n('vi'));
  assert.ok(!/module|máy chủ/i.test(vi), `còn chữ kỹ thuật: ${/.{20}(module|máy chủ).{20}/i.exec(vi)?.[0]}`);
  assert.equal(i18n('vi')['room-block'].warn.footer, 'Hãy xếp lại phòng cho các đơn này ở màn Sơ đồ phòng hoặc Đặt phòng. Khoá vẫn có hiệu lực.');
});

test('S11: chính tả «Xoá» (không «Xóa» / «Hủy») trong i18n RoomBlock', () => {
  for (const lang of ['vi', 'en']) assert.ok(!/Xóa|Hủy|xóa|hủy/.test(JSON.stringify(i18n(lang))), lang);
  assert.equal(i18n('vi')['room-block'].emptyClear, 'Xoá bộ lọc');
});
