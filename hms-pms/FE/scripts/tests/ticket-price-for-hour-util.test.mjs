// =============================================================================
// ticket-price-for-hour-util.test.mjs — canh HÀM THUẦN của trang «Giá theo giờ» (F-04-02): giá bị TỪ CHỐI (không làm tròn, không bỏ dấu âm), trạng thái giá từng loại phòng, bảng đang xem,
//   bảng mới bật sẵn khi chưa có bảng đang áp dụng, thân lệnh lưu cả bảng (mốc vắng = xoá; ô trống giữ null; mốc phiên bản), nạp lại không dựng lại bảng không đổi, câu diễn giải mốc giờ,
//   giá bất thường, tham số giá giờ (luôn đủ hai trường, khoá khi chưa đổi, cảnh báo sau lưu) (R-04-02-10/17/18/26/28/30/31/33/35/37/48).
//   Nguồn: ticket-price-for-hour.util.ts và parts/tpfh-tier-range.util.ts nạp bằng _ts-loader.mjs (không Angular / DOM). Chạy: `node --test scripts/tests/ticket-price-for-hour-util.test.mjs`.
//   Đột biến thử trên BẢN SAO: đặt `HOUR_WIRING_DIR` trỏ tới thư mục module bản sao (đặt cạnh thư mục `shared` như bản thật).
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { join } from 'node:path';
import { APP, ROOT, loadTs } from './_ts-loader.mjs';

const DIR = process.env.HOUR_WIRING_DIR || join(APP, 'features', 'main', 'ticket-price-for-hour');
let u;
let r;
const cleanups = [];

before(async () => {
  const util = await loadTs(join(DIR, 'ticket-price-for-hour.util.ts'));
  const range = await loadTs(join(DIR, 'parts', 'tpfh-tier-range.util.ts'));
  u = util.mod;
  r = range.mod;
  cleanups.push(util.cleanup, range.cleanup);
});

after(() => cleanups.forEach((done) => done()));

const DAYS = ['priceMonday', 'priceTuesday', 'priceWednesday', 'priceThursday', 'priceFriday', 'priceSaturday', 'priceSunday'];
const prices = (value) => Object.fromEntries(DAYS.map((day) => [day, value]));
const tier = (id, hour, price) => ({ id, hour, ...prices(price) });
const table = (id, roomTypeId, isActive, items = [tier(id * 10, 1, 100)], extra = {}) => ({
  id, roomTypeId, partnerGroupId: 2, name: `Bảng ${id}`, isActive, items, createdDate: '2026-12-01T08:00:00', updatedDate: null, ...extra,
});
const room = (id, status = true) => ({ id, code: `R${id}`, name: `Phòng ${id}`, status });
const bad = { priceRange: { messageKey: 'ticket-price-for-hour.priceInvalid' } };

test('R-04-02-17: giá là số nguyên đồng 0..9999999999999 — số lẻ, ÂM, quá trần, chữ bị TỪ CHỐI kèm câu; 0 và trần hợp lệ; trống để required lo', () => {
  for (const value of [0, 1, 50000000, 9999999999999, '100000', null, undefined, '']) assert.equal(u.priceValidator({ value }), null, String(value));
  for (const value of [1.5, 0.01, 99999.99, -1, -50000, 10000000000000, 'abc', NaN]) assert.deepEqual(u.priceValidator({ value }), bad, String(value));
  assert.strictEqual(u.numOrNull(''), null);
  assert.strictEqual(u.numOrNull(0), 0);
});

test('Cột loại phòng: theo bảng ĐANG ÁP DỤNG — chưa có bảng · chỉ có bảng tắt · đủ · áp dụng chưa có mốc · thiếu giá giờ đầu (chỉ cách «mốc thấp hơn»)', () => {
  const rooms = [room(1), room(2), room(3), room(4), room(5, false)];
  const tables = [table(1, 1, true), table(2, 2, false), table(3, 3, true, []), table(4, 4, true, [tier(1, 3, 100), tier(2, 5, 200)]), table(5, 5, false, [tier(3, 1, 1), tier(4, 2, 2)]), table(6, 5, true)];
  const byMode = (mode) => u.roomViews(rooms, tables, mode).map((v) => [v.id, v.status, v.tiers, v.stopped]);
  assert.deepEqual(byMode(0), [[1, 'ok', 1, false], [2, 'off', 1, false], [3, 'noTier', 0, false], [4, 'ok', 2, false], [5, 'ok', 1, true]]);
  assert.equal(byMode(1)[3][1], 'gap', 'mốc đầu 3 giờ + cách mốc thấp hơn ⇒ khách ở đến 2 giờ chưa có giá');
  assert.deepEqual(u.roomViews([room(9)], tables, 0)[0], { id: 9, name: 'Phòng 9', stopped: false, status: 'none', tiers: 0 });
});

test('Bảng đang xem: bảng được chọn → bảng đang áp dụng → bảng đầu → null; chỉ trong loại phòng đó', () => {
  const tables = [table(1, 1, false), table(2, 1, true), table(3, 2, true)];
  assert.equal(u.tableOf(tables, 1, 1).id, 1);
  assert.equal(u.tableOf(tables, 1, null).id, 2);
  assert.equal(u.tableOf(tables, 1, 3).id, 2, 'Id của loại phòng khác không được lấy');
  assert.equal(u.tableOf([table(1, 1, false)], 1, null).id, 1);
  assert.equal(u.tableOf(tables, 7, null), null);
  assert.equal(u.tableOf(tables, null, null), null);
});

test('Bảng mới: bật sẵn khi chưa có bảng đang áp dụng của (loại phòng, nhóm); hai mốc 1 và 2 giờ để trống giá; tên gợi ý thêm (n) khi đã có bảng', () => {
  const first = u.draftTable(1, 2, 'Deluxe', 'Khách lẻ', []);
  assert.equal(first.id, 0);
  assert.equal(first.name, 'Deluxe · Khách lẻ');
  assert.equal(first.isActive, true);
  assert.deepEqual(first.items.map((i) => [i.id, i.hour, i.priceMonday, i.priceSunday]), [[0, 1, null, null], [0, 2, null, null]]);
  assert.deepEqual([u.draftTable(1, 2, 'Deluxe', 'Khách lẻ', [table(1, 1, true)]).isActive, u.draftTable(1, 2, 'Deluxe', 'Khách lẻ', [table(1, 1, true)]).name], [false, 'Deluxe · Khách lẻ (2)']);
  assert.equal(u.draftTable(1, 2, 'D', 'K', [table(1, 1, false)]).isActive, true, 'bảng cũ đang tắt ⇒ bảng mới vẫn bật');
  assert.equal(u.draftTable(1, 2, 'D', 'K', [table(1, 9, true)]).name, 'D · K', 'bảng của loại phòng khác không tính');
});

test('Thân lệnh lưu cả bảng: bảng mới để tên gợi ý ⇒ gửi tên TRỐNG, không mốc phiên bản; mốc mới id null; ô trống giữ null (không thành 0)', () => {
  const draft = u.draftTable(1, 2, 'Deluxe', 'Khách lẻ', []);
  const items = [{ id: 0, hour: 1, ...prices(100), priceSunday: null }];
  const body = u.savePayload(draft, { name: draft.name, isActive: true, items });
  assert.deepEqual(body, { id: null, roomTypeId: 1, partnerGroupId: 2, name: '', isActive: true, expectedUpdatedDate: null, items: [{ id: null, hour: 1, ...prices(100), priceSunday: null }] });
  assert.equal(u.savePayload(draft, { name: 'Giá lễ', isActive: false, items }).name, 'Giá lễ', 'người dùng đã đổi tên thì gửi đúng tên đó');
});

test('R-04-02-48: Sửa gửi Id bảng + mốc phiên bản của bản ĐANG SỬA (updatedDate, chưa sửa lần nào thì createdDate) NGUYÊN CHUỖI; tên gửi nguyên; mốc vắng không có trong lệnh', () => {
  const saved = table(7, 1, true);
  const body = u.savePayload(saved, { name: saved.name, isActive: true, items: [{ id: 70, hour: '2', ...prices(5) }] });
  assert.equal(body.id, 7);
  assert.equal(body.name, 'Bảng 7');
  assert.equal(body.expectedUpdatedDate, '2026-12-01T08:00:00');
  assert.deepEqual(body.items.map((i) => [i.id, i.hour]), [[70, 2]]);
  assert.equal(u.savePayload({ ...saved, updatedDate: '2026-12-02T09:30:00.1234567' }, { name: 'x', isActive: false, items: [] }).expectedUpdatedDate, '2026-12-02T09:30:00.1234567');
});

test('Nạp lại: bảng cùng mốc phiên bản giữ NGUYÊN đối tượng cũ (ô đang gõ không mất); bảng đã đổi / mới lấy bản mới; bảng đã xoá không còn', () => {
  const old = [table(1, 1, true), table(2, 2, true), table(3, 3, true)];
  const next = [{ ...old[0] }, { ...old[1], updatedDate: '2026-12-05T00:00:00' }, table(4, 4, false)];
  const kept = u.keepUnchanged(old, next);
  assert.strictEqual(kept[0], old[0]);
  assert.strictEqual(kept[1], next[1]);
  assert.strictEqual(kept[2], next[2]);
  assert.equal(kept.length, 3);
  const noStamp = [{ ...old[0], createdDate: null }];
  assert.strictEqual(u.keepUnchanged(noStamp, noStamp.map((t) => ({ ...t })))[0] === noStamp[0], false, 'không có mốc ⇒ không đoán là không đổi');
});

test('R-04-02-11 · bảng sẽ bị tắt khi bật: bảng KHÁC đang áp dụng của cùng loại phòng; không tính chính nó, bảng tắt hay loại phòng khác', () => {
  const tables = [{ id: 1, roomTypeId: 6, isActive: false }, { id: 2, roomTypeId: 6, isActive: true }, { id: 3, roomTypeId: 8, isActive: true }];
  assert.equal(u.activeRival(tables, { id: 1, roomTypeId: 6 }), tables[1]);
  assert.equal(u.activeRival(tables, { id: 0, roomTypeId: 8 }), tables[2], 'bảng mới');
  assert.equal(u.activeRival(tables, { id: 2, roomTypeId: 6 }), null, 'chính nó');
  assert.equal(u.activeRival(tables, { id: 0, roomTypeId: 9 }), null);
});

test('R-04-02-11 · sau khi lưu: bảng vừa lưu thay theo Id (mới thì thêm); đang áp dụng ⇒ chỉ bảng đang áp dụng của CÙNG loại phòng tắt; lưu bảng tắt không đụng bảng khác', () => {
  const list = [table(1, 1, true), table(2, 1, false), table(3, 2, true)];
  const added = u.withSaved(list, table(4, 1, true));
  assert.deepEqual(added.map((t) => [t.id, t.isActive]), [[1, false], [2, false], [3, true], [4, true]]);
  assert.strictEqual(added[2], list[2], 'bảng loại phòng khác giữ nguyên đối tượng');
  assert.equal(list[0].isActive, true, 'không sửa danh sách cũ');
  const off = u.withSaved(list, table(2, 1, false));
  assert.deepEqual(off.map((t) => [t.id, t.isActive]), [[1, true], [2, false], [3, true]]);
});

test('Lệnh tạo mất phản hồi: chỉ nhận bảng có ĐÚNG giờ và bảy giá vừa gửi (không xét Id, thứ tự)', () => {
  const tier = (id, hour, price) => ({ id, hour, ...Object.fromEntries(['Monday', 'Tuesday', 'Wednesday', 'Thursday', 'Friday', 'Saturday', 'Sunday'].map((d) => ['price' + d, price])) });
  const sent = [tier(null, 1, 100), tier(null, 2, 200)];
  assert.equal(u.sameTiers([tier(8, 2, 200), tier(7, 1, 100)], sent), true);
  assert.equal(u.sameTiers([tier(7, 1, 100), tier(8, 2, 201)], sent), false, 'một giá khác ⇒ bảng của người khác');
  assert.equal(u.sameTiers([tier(7, 1, 100)], sent), false);
  assert.equal(u.sameTiers([tier(7, 1, 100), tier(8, 3, 200)], sent), false);
});

test('Ô chọn nhóm: nhóm ngừng sử dụng và nhóm chưa có giá đang áp dụng được nói rõ (R-04-02-29)', () => {
  const suffix = { noPrice: '(chưa có giá giờ)', stopped: '(ngừng sử dụng)' };
  const list = u.groupChoices([
    { id: 1, name: 'Lẻ', status: true, hasActivePrice: true },
    { id: 2, name: 'OTA', status: true, hasActivePrice: false },
    { id: 3, name: 'Cũ', status: false, hasActivePrice: false },
  ], suffix);
  assert.deepEqual(list, [{ id: 1, name: 'Lẻ' }, { id: 2, name: 'OTA (chưa có giá giờ)' }, { id: 3, name: 'Cũ (ngừng sử dụng) (chưa có giá giờ)' }]);
});

test('R-04-02-35/37: câu «mốc áp cho khách ở bao lâu» theo hai cách chọn mốc', () => {
  const hours = r.validHours([3, 1, 3, null, 'x', 30, 6]);
  assert.deepEqual(hours, [1, 3, 6]);
  assert.deepEqual(hours.map((h) => r.tierRange(h, hours, 0, null)), [{ key: 'upTo', params: { to: 1 } }, { key: 'between', params: { from: 1, to: 3 } }, { key: 'between', params: { from: 3, to: 6 } }]);
  assert.deepEqual(hours.map((h) => r.tierRange(h, hours, 1, null)), [{ key: 'upTo', params: { to: 2 } }, { key: 'between', params: { from: 2, to: 5 } }, { key: 'over', params: { from: 5 } }]);
  assert.deepEqual(r.tierRange(0, [0, 2], 0, null), { key: 'grace' });
  assert.equal(r.tierRange(9, hours, 0, null), null);
});

test('R-04-02-28/37: thiếu giá giờ đầu chỉ với cách «mốc thấp hơn»; câu «quá mốc cuối» theo số giờ chuyển giá ngày', () => {
  assert.equal(r.gapUpTo([3, 5], 1), 2);
  assert.equal(r.gapUpTo([1, 5], 1), null);
  assert.equal(r.gapUpTo([3, 5], 0), null);
  assert.equal(r.gapUpTo([], 1), null);
  assert.deepEqual(r.beyondText([1, 3], 0, null), { key: 'keep', params: { max: 3, to: 3 } });
  assert.deepEqual(r.beyondText([1, 3], 0, 1), { key: 'day', params: { max: 3, to: 3 } });
  assert.deepEqual(r.beyondText([1, 3], 0, 4), { key: 'keepThenDay', params: { max: 3, to: 6 } });
  assert.deepEqual(r.beyondText([1, 3], 1, 2), { key: 'day', params: { max: 4, to: 4 } });
  assert.equal(r.beyondText([1, 3], 1, null), null);
  assert.equal(r.beyondText([], 0, 2), null);
});

test('R-04-02-18 (a): lớn hơn 50,000,000 mới cảnh báo (đúng ngưỡng không)', () => {
  assert.deepEqual(u.findAbnormalPrices(tier(null, 1, 50000000), []), []);
  assert.deepEqual(u.findAbnormalPrices({ ...tier(null, 1, 1), priceFriday: 50000001 }, []), [{ kind: 'over', field: 'priceFriday', hour: 1, price: 50000001 }]);
});

test('R-04-02-18 (c): mốc giờ lớn hơn thấp hơn mốc giờ nhỏ hơn cùng thứ — cả hai chiều; bằng nhau, chính mốc, trùng giờ không tính', () => {
  const higherCheaper = u.findAbnormalPrices({ ...tier(null, 3, 100), priceMonday: 90 }, [tier(1, 1, 100)]);
  assert.deepEqual(higherCheaper, [{ kind: 'lower', field: 'priceMonday', higherHour: 3, higherPrice: 90, lowerHour: 1, lowerPrice: 100 }]);
  const lowerDearer = u.findAbnormalPrices({ ...tier(null, 1, 100), priceSunday: 150 }, [tier(2, 3, 100)]);
  assert.deepEqual(lowerDearer, [{ kind: 'lower', field: 'priceSunday', higherHour: 3, higherPrice: 100, lowerHour: 1, lowerPrice: 150 }]);
  assert.deepEqual(u.findAbnormalPrices(tier(null, 3, 100), [tier(1, 1, 100)]), []);
  assert.deepEqual(u.findAbnormalPrices(tier(5, 3, 1), [tier(5, 1, 100), tier(6, 3, 100)]), []);
  assert.deepEqual(u.findAbnormalPrices(tier(null, null, 1), [tier(1, 1, 100)]), []);
});

test('Giá 0 có ghi chú mềm; trống không phải 0', () => {
  assert.equal(u.isZeroPrice(0), true);
  for (const value of [null, undefined, '', 1]) assert.equal(u.isZeroPrice(value), false, String(value));
});

test('R-04-02-30: thân lưu tham số LUÔN đủ hai khoá; số giờ trống gửi null', () => {
  assert.deepEqual(u.buildSettingPayload({ hourTierMode: 1, hourToDayAfterHours: '' }), { hourTierMode: 1, hourToDayAfterHours: null });
  assert.deepEqual(Object.keys(u.buildSettingPayload({ hourTierMode: 0 })), ['hourTierMode', 'hourToDayAfterHours']);
  assert.deepEqual(u.buildSettingPayload({ hourTierMode: '0', hourToDayAfterHours: '3' }), { hourTierMode: 0, hourToDayAfterHours: 3 });
});

test('R-04-02-31: ô số giờ là ô CHỮ — chữ không đọc được bị validator của lõi TỪ CHỐI (khoá Lưu), không lặng lẽ thành «không chuyển»; chỉ ô trống mới là «không chuyển»', async () => {
  const { mod: v, cleanup: done } = await loadTs(join(ROOT, '..', '..', '..', '0.Core', 'src', 'Core', 'FE', 'platform', 'core', 'utils', 'field-validators.util.ts'));
  try {
    const validators = [v.rangeWithMessage(1, 24, 'x'), v.patternWithMessage(/^-?\d+$/, 'x')];
    const rejected = (value) => validators.some((fn) => fn({ value }) !== null);
    for (const value of ['abc', '3a', 'e', '-', '2.5', '2,5', '1e1', '0', '25', '-3', '+3']) assert.equal(rejected(value), true, value);
    for (const value of [null, '', '   ', '1', ' 3 ', '24', 3]) assert.equal(rejected(value), false, String(value));
  } finally { done(); }
  assert.strictEqual(u.buildSettingPayload({ hourTierMode: 0, hourToDayAfterHours: '   ' }).hourToDayAfterHours, null, 'toàn khoảng trắng là trống, không phải 0');
  assert.strictEqual(u.buildSettingPayload({ hourTierMode: 0, hourToDayAfterHours: ' 3 ' }).hourToDayAfterHours, 3);
});

test('R-04-02-31: «chưa đổi» hoặc chưa nạp được giá trị đang dùng ⇒ lỗi mức form (khoá nút); đổi một trong hai ⇒ mở', () => {
  const base = { hourTierMode: 0, hourToDayAfterHours: null };
  assert.deepEqual(u.settingUnchangedError(null, { hourTierMode: 1 }), { unchanged: true });
  assert.deepEqual(u.settingUnchangedError(base, { hourTierMode: 0, hourToDayAfterHours: '' }), { unchanged: true });
  assert.equal(u.settingUnchangedError(base, { hourTierMode: 1, hourToDayAfterHours: null }), null);
  assert.equal(u.settingUnchangedError(base, { hourTierMode: 0, hourToDayAfterHours: 3 }), null);
  assert.equal(u.settingUnchangedError({ hourTierMode: 0, hourToDayAfterHours: 3 }, { hourTierMode: 0, hourToDayAfterHours: null }), null);
});

test('R-04-02-33: không cảnh báo ⇒ không dòng; (a) câu máy chủ + từng cặp + «còn N cặp»; (b) số và tên bảng giá giờ rồi phụ phí', () => {
  assert.deepEqual(u.settingWarningLines(null), []);
  assert.deepEqual(u.settingWarningLines({ hasWarnings: false, missingDayPricePairCount: 0, missingDayPricePairs: [], missingDayPriceMessage: null, hourHeaderNames: [], ealHeaderNames: [] }), []);
  const lines = u.settingWarningLines({
    hasWarnings: true, missingDayPricePairCount: 3, missingDayPriceMessage: 'Có 3 cặp…',
    missingDayPricePairs: [{ roomTypeName: 'Deluxe', partnerGroupName: 'Lẻ' }, { roomTypeName: 'Suite', partnerGroupName: 'OTA' }],
    hourHeaderNames: ['G1', 'G2'], ealHeaderNames: ['P1'],
  });
  assert.deepEqual(lines, [
    { text: 'Có 3 cặp…' },
    { key: 'ticket-price-for-hour.warning.pair', params: { roomType: 'Deluxe', group: 'Lẻ' } },
    { key: 'ticket-price-for-hour.warning.pair', params: { roomType: 'Suite', group: 'OTA' } },
    { key: 'ticket-price-for-hour.warning.morePairs', params: { n: 1 } },
    { key: 'ticket-price-for-hour.warning.hourHeaders', params: { n: 2, names: 'G1, G2' } },
    { key: 'ticket-price-for-hour.warning.ealHeaders', params: { n: 1, names: 'P1' } },
  ]);
});

test('A-142 · thân lưu tham số: hai tham số + hotelId của hộp LÚC MỞ + mốc dòng tham số (updatedDate ?? createdDate); chưa có dòng / hotelId sai ⇒ null', () => {
  const dto = { hourTierMode: 0, hourToDayAfterHours: 3, hotelId: 7, createdDate: '2026-12-01T08:00:00', updatedDate: '2026-12-02T09:30:00.1234567' };
  assert.deepEqual(u.buildSettingSaveBody({ hourTierMode: '1', hourToDayAfterHours: ' 5 ' }, dto),
    { hourTierMode: 1, hourToDayAfterHours: 5, hotelId: 7, expectedUpdatedDate: '2026-12-02T09:30:00.1234567' });
  assert.equal(u.buildSettingSaveBody({ hourTierMode: 0 }, { ...dto, updatedDate: null }).expectedUpdatedDate, '2026-12-01T08:00:00');
  assert.deepEqual(u.buildSettingSaveBody({ hourTierMode: 0, hourToDayAfterHours: '' }, { hourTierMode: 0, isDefault: true, hotelId: 7 }),
    { hourTierMode: 0, hourToDayAfterHours: null, hotelId: 7, expectedUpdatedDate: null });
  for (const hotelId of [0, -1, '7', null, undefined]) assert.equal(u.buildSettingSaveBody({ hourTierMode: 0 }, { ...dto, hotelId }).hotelId, null, String(hotelId));
  assert.deepEqual(u.buildSettingSaveBody({ hourTierMode: 0 }, null), { hourTierMode: 0, hourToDayAfterHours: null, hotelId: null, expectedUpdatedDate: null });
});

test('sameAsShown: vừa lưu xong giữ lưới / bảng mới đã bị đổi — đổi mốc, giờ, giá, tên hay cờ đều ra khác; chỉ khoảng trắng quanh tên và thứ tự mốc của bảng thì không', () => {
  const draft = u.draftTable(1, 2, 'Deluxe', 'Khách lẻ', []);
  const rows = draft.items.map(({ id, ...row }) => ({ ...row }));
  const same = (name = draft.name, active = draft.isActive, list = rows) => u.sameAsShown(draft, name, active, list);
  assert.equal(same(), true, 'bảng mới còn y như lúc mở');
  assert.equal(same(` ${draft.name} `), true);
  assert.equal(u.sameAsShown({ ...draft, items: [...draft.items].reverse() }, draft.name, draft.isActive, rows), true);
  assert.equal(same('Tên khác'), false);
  assert.equal(same(draft.name, !draft.isActive), false);
  assert.equal(same(draft.name, draft.isActive, [...rows, { ...rows[0], hour: 4 }]), false, 'thêm mốc');
  assert.equal(same(draft.name, draft.isActive, rows.slice(1)), false, 'bỏ mốc');
  assert.equal(same(draft.name, draft.isActive, [{ ...rows[0], hour: 6 }, ...rows.slice(1)]), false, 'đổi giờ, chưa gõ giá');
  assert.equal(same(draft.name, draft.isActive, [{ ...rows[0], priceSunday: 0 }, ...rows.slice(1)]), false, 'giá 0 khác ô trống');
});
