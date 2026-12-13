// =============================================================================
// ticket-price-for-day-util.test.mjs — hàm THUẦN của màn «Giá theo ngày» (F-04-01 M1): điều kiện Tìm kiếm, ngữ cảnh, giá đang đổi, giá bất thường, lệnh Áp dụng / Xoá giá.
//   Chạy: `npm run check:unit` hoặc `node --test scripts/tests/ticket-price-for-day-util.test.mjs`. Đột biến thử trên BẢN SAO: đặt `TICKET_PRICE_FOR_DAY_DIR` trỏ tới bản sao thư mục module.
// =============================================================================

import test, { after } from 'node:test';
import assert from 'node:assert/strict';
import { join } from 'node:path';
import { APP, ROOT, extractExportedFunctions, loadTs } from './_ts-loader.mjs';

const DIR = process.env.TICKET_PRICE_FOR_DAY_DIR || join(APP, 'features', 'main', 'ticket-price-for-day');
// fMoney THẬT của lõi (không chép tay) làm stub cho import '@core/utils/money.util'.
const MONEY = join(ROOT, '..', '..', '..', '0.Core', 'src', 'Core', 'FE', 'platform', 'core', 'utils', 'money.util.ts');
const stubs = { '@core/utils/money.util': extractExportedFunctions(MONEY, ['formatMoney', 'fMoney']) };
const { mod, cleanup } = await loadTs(join(DIR, 'ticket-price-for-day.util.ts'), { stubs });
after(cleanup);

const filter = (over = {}) => ({ fromDate: new Date(2026, 10, 16), toDate: new Date(2026, 10, 22), roomTypeIds: [1, 2], partnerGroupId: 5, ...over });
// Thứ hai 16/11 … Thứ tư 18/11 và Chủ nhật 22/11
const grid = (over = {}) => ({
  fromDate: '2026-11-16', toDate: '2026-11-22', partnerGroupId: 5, hasAnyPrice: true,
  dates: ['2026-11-16', '2026-11-17', '2026-11-18', '2026-11-22'],
  rows: [
    { roomTypeId: 1, code: 'DLX', name: 'Deluxe', prices: [700000, 500000, null, 500000] },
    { roomTypeId: 2, code: 'STE', name: 'Suite', prices: [800000, 800000, 800000, 800000] },
  ],
  ...over,
});
const stage = (over = {}) => mod.stagePrices({ grid: grid(), roomPrices: { 1: 700000, 2: 700000 }, weekdays: [1, 2, 3, 4, 5, 6, 0], groupSelected: true, invalidPrice: false, ...over });

test('Tìm kiếm: đủ điều kiện ⇒ ngữ cảnh ngày yyyy-MM-dd; thiếu ⇒ đúng câu theo thứ tự, không dựng lệnh (R-04-01-14, 15)', () => {
  assert.deepEqual(mod.readSearch(filter()).context, { fromDate: '2026-11-16', toDate: '2026-11-22', roomTypeIds: [1, 2], partnerGroupId: 5 });
  const key = (over) => mod.readSearch(filter(over)).errorKey?.split('.').pop();
  assert.equal(key({ roomTypeIds: [] }), 'noRoomType');
  assert.equal(key({ partnerGroupId: null }), 'noGroup');
  assert.equal(key({ partnerGroupId: 0 }), 'noGroup');
  assert.equal(key({ fromDate: null }), 'noDateRange');
  assert.equal(key({ toDate: '' }), 'noDateRange');
  assert.equal(key({ toDate: new Date(2026, 10, 15) }), 'dateRangeInvalid');
  assert.equal(key({ toDate: new Date(2027, 1, 15) }), undefined, '92 ngày tính cả hai đầu là hợp lệ');
  assert.equal(key({ toDate: new Date(2027, 1, 16) }), 'rangeTooLarge', '93 ngày');
});

test('Ngữ cảnh khoá ba nút: đổi Từ / Đến ngày, loại phòng hoặc nhóm ⇒ khác; đổi THỨ TỰ chọn loại phòng ⇒ vẫn đúng (R-04-01-19)', () => {
  const context = mod.readSearch(filter()).context;
  assert.equal(mod.sameContext(context, filter({ roomTypeIds: [2, 1] })), true);
  for (const over of [{ fromDate: new Date(2026, 10, 17) }, { toDate: new Date(2026, 10, 23) }, { roomTypeIds: [1] }, { roomTypeIds: [1, 3] }, { partnerGroupId: 6 }, { toDate: null }])
    assert.equal(mod.sameContext(context, filter(over)), false, JSON.stringify(over));
});

test('Hôm nay giờ Việt Nam: 18:00 UTC đã sang ngày mới ở UTC+7; 16:59 UTC chưa (R-04-01-16)', () => {
  assert.equal(mod.toIsoDate(mod.todayVn(new Date('2026-11-15T18:00:00Z'))), '2026-11-16');
  assert.equal(mod.toIsoDate(mod.todayVn(new Date('2026-11-15T16:59:00Z'))), '2026-11-15');
});

test('Khoảng điền sẵn = đầu tháng → cuối tháng, đúng cả tháng 2 nhuận và tháng 12 (R-04-01-16)', () => {
  const range = (today) => { const r = mod.monthRange(today); return [mod.toIsoDate(r.fromDate), mod.toIsoDate(r.toDate)]; };
  assert.deepEqual(range(new Date(2026, 11, 13)), ['2026-12-01', '2026-12-31']);
  assert.deepEqual(range(new Date(2028, 1, 29)), ['2028-02-01', '2028-02-29']);
  assert.deepEqual(range(new Date(2027, 3, 1)), ['2027-04-01', '2027-04-30']);
});

test('Đầu bảng lúc chưa Tìm kiếm: đủ ngày của khoảng, qua tháng; thiếu, ngược, quá 92 ngày ⇒ rỗng', () => {
  assert.deepEqual(mod.datesInRange('2026-12-30', '2027-01-02'), ['2026-12-30', '2026-12-31', '2027-01-01', '2027-01-02']);
  for (const [from, to] of [[null, '2026-12-01'], ['2026-12-01', null], ['2026-12-02', '2026-12-01'], ['2026-01-01', '2026-12-31']]) assert.deepEqual(mod.datesInRange(from, to), [], `${from} → ${to}`);
});

test('Xem trước: thiếu lưới → giá → nhóm → thứ theo đúng thứ tự (R-04-01-20)', () => {
  const key = (over) => stage(over).errorKey?.split('.').pop();
  assert.equal(key({ grid: null }), 'noData');
  assert.equal(key({ grid: grid({ rows: [] }) }), 'noData', 'lưới không còn hàng loại phòng (R-04-01-18)');
  assert.equal(key({ roomPrices: { 1: null, 2: '' }, groupSelected: false }), 'noPrice');
  assert.equal(key({ groupSelected: false, weekdays: [] }), 'noGroup');
  assert.equal(key({ weekdays: [] }), 'noWeekday');
  for (const price of [-1, 1.5, 10000000000000]) assert.equal(key({ roomPrices: { 1: price } }), 'priceInvalid', String(price));
  assert.equal(key({ roomPrices: { 1: 0 } }), undefined, 'giá 0 hợp lệ (R-04-01-9)');
  assert.equal(key({ roomPrices: { 2: 900000 } }), undefined, 'chỉ cần một loại phòng');
});

test('Xem trước: loại không gõ giá không đổi; ô bằng giá mới không đánh dấu; ô trống coi là khác; chỉ thứ đã tick (R-04-01-21)', () => {
  const all = stage({ roomPrices: { 1: 700000, 2: 800000 } });
  assert.deepEqual(all.cells.map((c) => [c.roomTypeId, c.date, c.oldPrice, c.newPrice]), [
    [1, '2026-11-17', 500000, 700000],
    [1, '2026-11-18', null, 700000],
    [1, '2026-11-22', 500000, 700000],
  ]);
  const monday = stage({ roomPrices: { 1: 1000, 2: 1000 }, weekdays: [1, 0] });
  assert.deepEqual(monday.cells.map((c) => `${c.roomTypeId}|${c.date}`), ['1|2026-11-16', '1|2026-11-22', '2|2026-11-16', '2|2026-11-22']);
  assert.deepEqual([...new Set(stage({ roomPrices: { 2: 1 } }).cells.map((c) => c.roomTypeId))], [2]);
});

test('«Chỉ điền ô trống hoặc giá 0»: ô đang có giá > 0 giữ nguyên', () => {
  const g = grid();
  g.rows[1].prices = [0, 800000, null, 800000];
  const result = stage({ grid: g, roomPrices: { 1: 900000, 2: 900000 }, onlyMissing: true });
  assert.deepEqual(result.cells.map((c) => [c.roomTypeId, c.date, c.oldPrice]), [
    [1, '2026-11-18', null],
    [2, '2026-11-16', 0],
    [2, '2026-11-18', null],
  ]);
});

test('Xem trước tính lại từ giá lúc Tìm kiếm — không cộng dồn, không sửa lưới (R-04-01-21)', () => {
  const g = grid();
  const run = (price) => mod.stagePrices({ grid: g, roomPrices: { 1: price, 2: price }, weekdays: [1], groupSelected: true });
  const first = run(900000);
  const second = run(700000);
  assert.equal(first.cells.length, 2);
  assert.deepEqual(second.cells.map((c) => [c.roomTypeId, c.oldPrice]), [[2, 800000]], 'ô 700.000 của loại 1 bằng giá mới nên không đánh dấu');
  assert.deepEqual(g.rows[0].prices, [700000, 500000, null, 500000]);
});

test('Giá bất thường: > 50 triệu (đúng 50 triệu thì không); > 3 lần hoặc dưới một phần ba giá hiện có > 0 (đúng biên thì không) (R-04-01-10)', () => {
  assert.equal(mod.isAbnormalPrice(50000000, null), false);
  assert.equal(mod.isAbnormalPrice(50000001, null), true);
  assert.equal(mod.isAbnormalPrice(300, 100), false);
  assert.equal(mod.isAbnormalPrice(301, 100), true);
  assert.equal(mod.isAbnormalPrice(100, 300), false);
  assert.equal(mod.isAbnormalPrice(99, 300), true);
  assert.equal(mod.isAbnormalPrice(1000000, 0), false, 'giá hiện có 0 không so bội số');
  assert.equal(mod.isAbnormalPrice(1000000, null), false, 'ô chưa có bản ghi không so bội số');
  const result = stage({ roomPrices: { 1: 60000000, 2: 60000000 } });
  assert.equal(result.abnormalCount, result.cells.length);
  assert.equal(mod.firstAbnormal(result.cells).length, 3, 'hộp xác nhận nêu ba ô đầu (R-04-01-11)');
});

test('Lệnh Áp dụng mang NGỮ CẢNH lần Tìm kiếm và giá lúc Tìm kiếm của từng ô (R-04-01-19, 25)', () => {
  const context = mod.readSearch(filter()).context;
  const result = stage({ roomPrices: { 1: 1000, 2: 1000 }, weekdays: [3] });
  assert.deepEqual(mod.buildApplyCommand(context, grid(), result.cells), {
    ...context,
    cells: [
      { roomTypeId: 1, date: '2026-11-18', oldPrice: null, newPrice: 1000 },
      { roomTypeId: 2, date: '2026-11-18', oldPrice: 800000, newPrice: 1000 },
    ],
  });
});

test('Xoá giá: đếm ô ĐANG CÓ giá khớp thứ; chưa tick / không ô ⇒ chặn trước khi gọi máy chủ; lệnh mang ngữ cảnh + thứ (R-04-01-27)', () => {
  assert.equal(mod.countDeletable(grid(), [3]), 1, 'ô trống không đếm');
  assert.equal(mod.countDeletable(grid({ rows: [{ roomTypeId: 1, code: 'A', name: 'A', prices: [0, null, null, null] }] }), [1]), 1, 'giá 0 là ô đang có giá');
  assert.equal(mod.deleteBlockKey(grid(), [])?.split('.').pop(), 'noWeekday');
  assert.equal(mod.deleteBlockKey(grid(), [5])?.split('.').pop(), 'nothingToDelete');
  assert.equal(mod.deleteBlockKey(grid(), [1]), null);
  const context = mod.readSearch(filter()).context;
  assert.deepEqual(mod.buildDeleteCommand(context, grid(), [1, 0]), { ...context, weekdays: [1, 0], expectedCount: mod.countDeletable(grid(), [1, 0]) });
  assert.ok(mod.countDeletable(grid(), [1, 0]) > 0, 'ca kiểm phải có ô để xoá');
});

test('Hàng bảng: ô đổi hiện giá mới + giá cũ; ô chưa có «—» khác ô giá 0; T7 / CN đánh dấu; mảng mới mỗi lần', () => {
  const staged = stage({ roomPrices: { 1: 0, 2: 0 }, weekdays: [3] }).cells;
  const rows = mod.buildRows(grid(), staged);
  assert.equal(rows[0].room, 'DLX — Deluxe');
  assert.deepEqual(rows[0].cells[2], { price: 0, text: '0', oldText: '—', changed: true, abnormal: false, zero: true, weekend: false });
  assert.deepEqual(rows[0].cells[0], { price: 700000, text: '700.000', oldText: '700.000', changed: false, abnormal: false, zero: false, weekend: false });
  assert.equal(rows[0].cells[3].weekend, true);
  assert.equal(mod.buildRows(grid(), [])[0].cells[2].text, '—');
  assert.notEqual(mod.buildRows(grid(), []), mod.buildRows(grid(), []));
});

test('Ô chọn nhóm: chỉ nhóm chưa có giá mang hậu tố «(chưa có giá)» (R-04-01-39a)', () => {
  assert.deepEqual(mod.groupChoices([{ id: 1, name: 'Khách lẻ', hasPrice: true }, { id: 2, name: 'Công ty', hasPrice: false }], '(chưa có giá)'),
    [{ id: 1, name: 'Khách lẻ' }, { id: 2, name: 'Công ty (chưa có giá)' }]);
});

test('lệnh ghi chỉ gửi loại phòng đang là HÀNG của lưới: loại đã chọn nhưng máy chủ ẩn (đã ngừng) không đi theo Xoá giá / Áp dụng (R-04-01-3, 19, 27)', () => {
  const context = mod.readSearch(filter({ roomTypeIds: [1, 9, 2] })).context;
  assert.deepEqual(mod.buildDeleteCommand(context, grid(), [1]).roomTypeIds, [1, 2]);
  assert.deepEqual(mod.buildApplyCommand(context, grid(), []).roomTypeIds, [1, 2]);
  assert.deepEqual(mod.buildDeleteCommand(context, grid({ rows: [grid().rows[1]] }), [1]).roomTypeIds, [2]);
  assert.deepEqual(mod.writeContext(context, null).roomTypeIds, [], 'chưa có lưới ⇒ không loại nào');
  assert.deepEqual(context.roomTypeIds, [1, 9, 2], 'ngữ cảnh Tìm kiếm (so với ô lọc) giữ nguyên');
});

test('chữ giá = fMoney của lõi (vi-VN), giá 0 và trần', () => {
  assert.equal(mod.priceText(0), '0');
  assert.equal(mod.priceText(1000), '1.000');
  assert.equal(mod.priceText(9999999999999), '9.999.999.999.999');
  assert.equal(mod.priceText(null), '—');
});

test('từ chối vì loại phòng đã ngừng: nhận theo trường máy chủ gắn, lỗi khác không nhận (R-04-01-51)', () => {
  assert.equal(mod.isRoomTypeRejection('RoomTypeIds'), true);
  assert.equal(mod.isRoomTypeRejection('roomTypeIds'), true);
  for (const field of [undefined, null, '', 'NewPrice', 'TargetFromDate', 'RoomTypeId']) assert.equal(mod.isRoomTypeRejection(field), false, String(field));
});

test('sau khi nạp lại ô chọn: bỏ loại không còn được chào, giữ thứ tự đã chọn (R-04-01-3, 51)', () => {
  const offered = [{ id: 1 }, { id: 3 }];
  assert.deepEqual(mod.keepOfferedRoomTypes([3, 2, 1], offered), [3, 1]);
  assert.deepEqual(mod.keepOfferedRoomTypes([1, 3], offered), [1, 3]);
  assert.deepEqual(mod.keepOfferedRoomTypes([2], offered), []);
  assert.deepEqual(mod.keepOfferedRoomTypes(null, offered), []);
});


// FormGroup THẬT của Angular: ô tiền chế độ từ chối đẩy `null` ra mô hình và tự gắn lỗi `moneyInput` (NG_VALIDATORS của ct-money) — dựng lại đúng trạng thái đó.
await import('@angular/compiler');
const { FormControl, FormGroup } = await import('@angular/forms');
const rejectedBox = () => ({ moneyInput: { messageKey: 'validate.moneyPrecision', params: { n: 2 } } });

/** Ô «Giá mới»: ô nêu trong `bad` mang giá null + lỗi `moneyInput`. Giá và cờ hợp lệ đọc y như component. */
function stageBlock({ rooms = {}, bad = [] }) {
  const box = (name, value) => (bad.includes(name) ? new FormControl(null, [rejectedBox]) : new FormControl(value));
  const roomPriceForm = new FormGroup({ r1: box('r1', rooms[1] ?? null), r2: box('r2', rooms[2] ?? null) });
  return stage({ roomPrices: { 1: roomPriceForm.get('r1').value, 2: roomPriceForm.get('r2').value }, invalidPrice: roomPriceForm.invalid });
}

for (const [name, block] of [
  ['ô giá bị từ chối + ô khác có giá (không được lặng lẽ bỏ ô sai)', { rooms: { 1: 700000 }, bad: ['r2'] }],
  ['chỉ có ô bị từ chối (không được báo «chưa nhập giá»)', { bad: ['r1'] }],
]) {
  test(`Xem trước KHÔNG tính khi ${name} (R-04-01-8, 21, 22)`, () => {
    const result = stageBlock(block);
    assert.equal(result.cells, undefined, 'không tính ô nào');
    assert.equal(result.errorKey, 'ticket-price-for-day.err.priceInvalid');
    assert.equal(result.discardStaged, true);
  });
}

test('Xem trước: ô hợp lệ thì tính; thiếu điều kiện khác không đòi bỏ ô đang đổi (R-04-01-20, 21)', () => {
  assert.ok(stageBlock({ rooms: { 1: 700000, 2: 900000 } }).cells.length > 0);
  const noWeekday = stage({ weekdays: [] });
  assert.equal(noWeekday.errorKey.split('.').pop(), 'noWeekday');
  assert.ok(!noWeekday.discardStaged);
});

test('A-145 · đổi khách sạn: chỉ khi đơn vị THẬT SỰ khác mới là đổi khách sạn (làm mới tài khoản cùng khách sạn giữ lưới + giá đã gõ)', () => {
  assert.equal(mod.isHotelSwitch(11, 11), false, 'làm mới tài khoản / quyền cùng đơn vị');
  assert.equal(mod.isHotelSwitch(11, 22), true);
  assert.equal(mod.isHotelSwitch(null, undefined), false);
  assert.equal(mod.isHotelSwitch(undefined, 11), true);
});

test('A-145 · sau hộp M3 / M4: huỷ ⇒ skip; khách sạn đổi trong lúc hộp mở ⇒ hotelChanged (báo, không bỏ im lặng) — kể cả khi ngữ cảnh cũng đã bị xoá; cùng lượt mà ngữ cảnh đổi ⇒ skip; còn lại ⇒ send', () => {
  const o = (over) => mod.confirmOutcome({ ok: true, turnBefore: 0, turnNow: 0, sameState: true, ...over });
  assert.equal(o({}), 'send');
  assert.equal(o({ ok: false }), 'skip');
  assert.equal(o({ ok: false, turnNow: 1 }), 'skip', 'người dùng đã huỷ thì không cần báo');
  assert.equal(o({ turnNow: 1 }), 'hotelChanged');
  assert.equal(o({ turnNow: 1, sameState: false }), 'hotelChanged', 'đổi khách sạn xoá ngữ cảnh ⇒ vẫn phải báo hotelChanged');
  assert.equal(o({ sameState: false }), 'skip');
});
