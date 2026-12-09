// =============================================================================
// ticket-price-for-hour-util.test.mjs — canh HÀM THUẦN của màn giá theo giờ (F-04-02): giá bị TỪ CHỐI (không làm tròn, không bỏ dấu âm), thân lệnh (Thêm không mang isActive, Sửa luôn mang),
//   khoá công tắc Hoạt động, hỏi khi bật, cảnh báo thiếu mốc, giá bất thường, tham số giá giờ (luôn đủ hai trường, khoá khi chưa đổi, cảnh báo sau lưu) (R-04-02-9/10/11/17/18/28/30/31/33).
//   Nguồn: src/app/features/main/ticket-price-for-hour/ticket-price-for-hour.util.ts nạp bằng _ts-loader.mjs (không Angular / DOM). Chạy: `node --test scripts/tests/ticket-price-for-hour-util.test.mjs`.
//   Đột biến thử trên BẢN SAO: đặt `HOUR_WIRING_DIR` trỏ tới thư mục module bản sao.
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { join } from 'node:path';
import { APP, ROOT, loadTs } from './_ts-loader.mjs';

const DIR = process.env.HOUR_WIRING_DIR || join(APP, 'features', 'main', 'ticket-price-for-hour');
let u;
let cleanup;

before(async () => {
  const loaded = await loadTs(join(DIR, 'ticket-price-for-hour.util.ts'));
  u = loaded.mod;
  cleanup = loaded.cleanup;
});

after(() => cleanup?.());

const bad = { priceRange: { messageKey: 'ticket-price-for-hour.priceInvalid' } };

test('R-04-02-17: giá là số nguyên đồng 0..9999999999999 — số lẻ, ÂM, quá trần, chữ bị TỪ CHỐI kèm câu; 0 và trần hợp lệ; trống để required lo', () => {
  for (const value of [0, 1, 50000000, 9999999999999, '100000', null, undefined, '']) assert.equal(u.priceValidator({ value }), null, String(value));
  for (const value of [1.5, 0.01, 99999.99, -1, -50000, 10000000000000, 'abc', NaN]) assert.deepEqual(u.priceValidator({ value }), bad, String(value));
  assert.strictEqual(u.numOrNull(''), null);
  assert.strictEqual(u.numOrNull(0), 0);
});

test('Bảy ô giá theo thứ tự Chủ nhật → Thứ bảy (UI-04-02-9)', () => {
  assert.deepEqual([...u.HOUR_PRICE_FIELDS], ['priceSunday', 'priceMonday', 'priceTuesday', 'priceWednesday', 'priceThursday', 'priceFriday', 'priceSaturday']);
});

test('R-04-02-9: lệnh Thêm chỉ mang tên đã cắt, loại phòng, nhóm — KHÔNG có khoá isActive kể cả khi form có true', () => {
  const payload = u.buildCreatePayload({ name: '  Giá giờ  ', roomTypeId: '3', partnerGroupId: 4, isActive: true });
  assert.deepEqual(payload, { name: 'Giá giờ', roomTypeId: 3, partnerGroupId: 4 });
  assert.ok(!('isActive' in payload));
});

test('lessons #13 + R-04-02-8: lệnh Sửa LUÔN mang isActive (boolean) và loại phòng / nhóm ĐÃ LƯU, không lấy từ ô trên màn', () => {
  const dto = { id: 9, roomTypeId: 1, partnerGroupId: 2 };
  assert.deepEqual(u.buildEditPayload({ name: ' A ', roomTypeId: 77, partnerGroupId: 88, isActive: true }, dto), { id: 9, name: 'A', isActive: true, roomTypeId: 1, partnerGroupId: 2 });
  for (const isActive of [false, null, undefined]) assert.strictEqual(u.buildEditPayload({ name: 'A', isActive }, dto).isActive, false);
});

test('R-04-02-10 / UI-04-02-7: công tắc khoá khi Thêm; tiêu đề tắt chưa có mốc / chưa biết số mốc ⇒ khoá; có mốc ⇒ mở; đang bật ⇒ luôn mở (kể cả hết mốc)', () => {
  assert.equal(u.isActiveLocked(true, null), true);
  assert.equal(u.isActiveLocked(true, { isActive: false, itemCount: 2 }), true);
  assert.equal(u.isActiveLocked(false, { isActive: false }), true, 'bản của lưới chưa có số đếm ⇒ khoá (fail-closed)');
  assert.equal(u.isActiveLocked(false, { isActive: false, itemCount: 0 }), true);
  assert.equal(u.isActiveLocked(false, { isActive: false, itemCount: 1 }), false);
  assert.equal(u.isActiveLocked(false, { isActive: true, itemCount: 0 }), false);
  assert.equal(u.itemCountOf({}), null);
  assert.equal(u.itemCountOf({ itemCount: 0 }), 0);
});

test('R-04-02-11: tiêu đề bật khác bỏ chính nó và dòng đang tắt; phản hồi lạ ⇒ undefined (không ghi)', () => {
  const rows = [{ id: 1, isActive: true, name: 'chính nó' }, { id: 2, isActive: false }, { id: 3, isActive: true, name: 'khác' }];
  assert.equal(u.findOtherActive(rows, 1).name, 'khác');
  assert.equal(u.findOtherActive(rows.slice(0, 2), 1), null);
  assert.equal(u.findOtherActive([], 1), null);
  for (const strange of [undefined, null, 'x', {}]) assert.equal(u.findOtherActive(strange, 1), undefined);
});

test('R-04-02-11 · DỮ LIỆU CŨ: công tắc CHƯA chạm gửi giá trị VỪA ĐỌC (không phải giá trị lúc mở hộp); giá trị sắp gửi là true thì LUÔN phải tìm tiêu đề bật khác để hỏi', () => {
  // (a) mở hộp khi X bật, người khác bật Y (X thành tắt), người này chỉ đổi tên: KHÔNG bật lại X
  assert.deepEqual(u.decideActive(true, false, { isActive: false }), { isActive: false, askOther: false });
  // (b) mở hộp khi X tắt, người khác bật X, người này thêm mốc / đổi tên: KHÔNG tắt X
  assert.deepEqual(u.decideActive(false, false, { isActive: true }), { isActive: true, askOther: true });
  // người dùng tự chọn thì theo người dùng
  assert.deepEqual(u.decideActive(true, true, { isActive: false }), { isActive: true, askOther: true });
  assert.deepEqual(u.decideActive(true, true, { isActive: true }), { isActive: true, askOther: true }, 'chạm rồi gạt về bật: vẫn phải hỏi');
  assert.deepEqual(u.decideActive(false, true, { isActive: true }), { isActive: false, askOther: false });
  // bản vừa đọc thiếu cờ ⇒ coi như tắt
  assert.deepEqual(u.decideActive(true, false, {}), { isActive: false, askOther: false });
  assert.deepEqual(u.decideActive(undefined, true, { isActive: true }), { isActive: false, askOther: false });
});

test('R-04-02-11 · DỮ LIỆU CŨ: áp bản vừa đọc vào công tắc — chưa chạm thì đồng bộ theo bản đọc; đã chạm giữ lựa chọn; đang khoá thì tắt và bỏ dấu «đã chạm»', () => {
  assert.deepEqual(u.syncActiveSwitch(false, false, false, { isActive: true }), { value: true, touched: false });
  assert.deepEqual(u.syncActiveSwitch(false, false, true, { isActive: false }), { value: false, touched: false });
  assert.deepEqual(u.syncActiveSwitch(false, true, true, { isActive: false }), { value: true, touched: true });
  assert.deepEqual(u.syncActiveSwitch(false, true, false, { isActive: true }), { value: false, touched: true });
  assert.deepEqual(u.syncActiveSwitch(true, true, true, { isActive: false }), { value: false, touched: false });
  assert.deepEqual(u.syncActiveSwitch(false, false, true, null), { value: false, touched: false });
});

test('R-04-02-48 · DỮ LIỆU CŨ: ô Tên CHƯA sửa hiện và gửi tên VỪA ĐỌC (người khác vừa đổi tên), không ghi đè bằng tên lúc mở hộp', () => {
  // mở hộp thấy «Giá giờ cũ», người khác đổi thành «Giá giờ mới», người này không gõ vào ô Tên rồi bấm Lưu
  const fresh = { id: 9, name: 'Giá giờ mới', roomTypeId: 1, partnerGroupId: 2, isActive: false };
  const name = u.decideName('Giá giờ cũ', false, fresh);
  assert.strictEqual(name, 'Giá giờ mới');
  assert.strictEqual(u.buildEditPayload({ name, isActive: false }, fresh).name, 'Giá giờ mới');
});

test('R-04-02-48: ô Tên người dùng ĐÃ sửa giữ chữ của họ (kể cả gõ lại đúng tên cũ, hoặc xoá trắng); bản đọc không mang tên thì không xoá trắng ô', () => {
  const fresh = { name: 'Giá giờ mới' };
  assert.strictEqual(u.decideName('Tên tôi gõ', true, fresh), 'Tên tôi gõ');
  assert.strictEqual(u.decideName('Giá giờ cũ', true, fresh), 'Giá giờ cũ', 'đã gõ vào ô thì là lựa chọn của người dùng');
  assert.strictEqual(u.decideName('', true, fresh), '');
  assert.strictEqual(u.decideName(null, true, fresh), null);
  for (const strange of [null, undefined, {}, { name: null }]) assert.strictEqual(u.decideName('Giá giờ cũ', false, strange), 'Giá giờ cũ');
  assert.strictEqual(u.decideName(null, false, fresh), 'Giá giờ mới', 'ô còn trống (bản của lưới chưa mang tên) thì nhận tên vừa đọc');
});

test('R-04-02-28: cảnh báo chỉ cho tiêu đề ĐANG BẬT — hết mốc nêu loại phòng + nhóm; thiếu khoảng đầu nêu số giờ; tắt / đủ ⇒ không', () => {
  const base = { isActive: true, roomTypeName: 'Deluxe', partnerGroupName: 'Khách lẻ' };
  assert.deepEqual(u.tierWarningOf({ ...base, itemCount: 0, missingToHour: null }), { key: 'ticket-price-for-hour.missing.noItems', params: { roomType: 'Deluxe', group: 'Khách lẻ' } });
  assert.deepEqual(u.tierWarningOf({ ...base, itemCount: 2, missingToHour: 3 }), { key: 'ticket-price-for-hour.missing.range', params: { to: 3 } });
  assert.equal(u.tierWarningOf({ ...base, itemCount: 2, missingToHour: null }), null);
  assert.equal(u.tierWarningOf({ ...base, itemCount: 2, missingToHour: 0 }), null);
  assert.equal(u.tierWarningOf({ ...base, isActive: false, itemCount: 0, missingToHour: 3 }), null);
  assert.equal(u.tierWarningOf({ ...base }), null, 'chưa biết số mốc ⇒ không đoán');
  assert.equal(u.tierWarningOf(null), null);
});

test('Thân lệnh mốc: tiêu đề cha lấy từ ngữ cảnh của hộp, đủ bảy giá, id chỉ khi Sửa; trống giữ null (không thành 0)', () => {
  const value = { hour: '2', priceSunday: 1, priceMonday: 2, priceTuesday: 3, priceWednesday: 4, priceThursday: 5, priceFriday: 6, priceSaturday: null, ticketPriceForHourId: 999 };
  assert.deepEqual(u.buildItemPayload(value, { headerId: 7, id: null }), { ticketPriceForHourId: 7, hour: 2, priceSunday: 1, priceMonday: 2, priceTuesday: 3, priceWednesday: 4, priceThursday: 5, priceFriday: 6, priceSaturday: null });
  assert.equal(u.buildItemPayload(value, { headerId: 7, id: 11 }).id, 11);
});

const tier = (id, hour, price) => ({ id, hour, priceSunday: price, priceMonday: price, priceTuesday: price, priceWednesday: price, priceThursday: price, priceFriday: price, priceSaturday: price });

test('R-04-02-18 (a): lớn hơn 50,000,000 mới cảnh báo (đúng ngưỡng không)', () => {
  const at = u.findAbnormalPrices({ ...tier(null, 1, 50000000) }, []);
  assert.deepEqual(at, []);
  const over = u.findAbnormalPrices({ ...tier(null, 1, 1), priceFriday: 50000001 }, []);
  assert.deepEqual(over, [{ kind: 'over', field: 'priceFriday', hour: 1, price: 50000001 }]);
});

test('R-04-02-18 (c): mốc giờ lớn hơn thấp hơn mốc giờ nhỏ hơn cùng thứ — cả hai chiều; bằng nhau, chính mốc, trùng giờ không tính', () => {
  const higherCheaper = u.findAbnormalPrices({ ...tier(null, 3, 100), priceMonday: 90 }, [tier(1, 1, 100)]);
  assert.deepEqual(higherCheaper, [{ kind: 'lower', field: 'priceMonday', higherHour: 3, higherPrice: 90, lowerHour: 1, lowerPrice: 100 }]);
  const lowerDearer = u.findAbnormalPrices({ ...tier(null, 1, 100), priceSunday: 150 }, [tier(2, 3, 100)]);
  assert.deepEqual(lowerDearer, [{ kind: 'lower', field: 'priceSunday', higherHour: 3, higherPrice: 100, lowerHour: 1, lowerPrice: 150 }]);
  assert.deepEqual(u.findAbnormalPrices({ ...tier(null, 3, 100) }, [tier(1, 1, 100)]), []);
  assert.deepEqual(u.findAbnormalPrices({ ...tier(5, 3, 1) }, [tier(5, 1, 100), tier(6, 3, 100)]), []);
  assert.deepEqual(u.findAbnormalPrices({ ...tier(null, null, 1) }, [tier(1, 1, 100)]), []);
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

test('Lựa chọn cách chọn mốc: tên từ categoryData, vắng thì nhãn i18n; chỉ lựa chọn 0 mang «(mặc định)»', () => {
  const labels = { smallest: 'Nhỏ', largest: 'Lớn', defaultSuffix: '(mặc định)' };
  assert.deepEqual(u.tierModeOptions(undefined, labels), [{ id: 0, name: 'Nhỏ (mặc định)' }, { id: 1, name: 'Lớn' }]);
  assert.deepEqual(u.tierModeOptions([{ id: 1, name: 'Máy chủ 1' }, { id: 0, name: 'Máy chủ 0' }], labels), [{ id: 0, name: 'Máy chủ 0 (mặc định)' }, { id: 1, name: 'Máy chủ 1' }]);
});

test('UI-04-02-6: dải tóm tắt theo giá trị đang dùng; chưa đọc được ⇒ null (không đoán)', () => {
  assert.equal(u.settingSummary(null), null);
  assert.equal(u.settingSummary({}), null);
  assert.deepEqual(u.settingSummary({ hourTierMode: 0, hourToDayAfterHours: null }), { modeKey: 'ticket-price-for-hour.summary.mode-0', dayKey: 'ticket-price-for-hour.summary.noDay', hours: null });
  assert.deepEqual(u.settingSummary({ hourTierMode: 1, hourToDayAfterHours: 3 }), { modeKey: 'ticket-price-for-hour.summary.mode-1', dayKey: 'ticket-price-for-hour.summary.day', hours: 3 });
});

test('R-04-02-33: không cảnh báo ⇒ không dòng; (a) câu máy chủ + từng cặp + «còn N cặp»; (b) số và tên tiêu đề giá giờ rồi phụ phí', () => {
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

// ─── A-142 (Dev chốt theo đề xuất reviewer 2026-12-03): hộp tham số mang khách sạn + mốc; mốc mang bản chụp giá ────────────────

test('A-142 · thân lưu tham số: hai tham số + hotelId của hộp LÚC MỞ + mốc dòng tham số (updatedDate ?? createdDate); chưa có dòng / hotelId sai ⇒ null', () => {
  const dto = { hourTierMode: 0, hourToDayAfterHours: 3, hotelId: 7, createdDate: '2026-12-01T08:00:00', updatedDate: '2026-12-02T09:30:00.1234567' };
  assert.deepEqual(u.buildSettingSaveBody({ hourTierMode: '1', hourToDayAfterHours: ' 5 ' }, dto),
    { hourTierMode: 1, hourToDayAfterHours: 5, hotelId: 7, expectedUpdatedDate: '2026-12-02T09:30:00.1234567' });
  // chưa sửa lần nào ⇒ mốc = createdDate NGUYÊN CHUỖI
  assert.equal(u.buildSettingSaveBody({ hourTierMode: 0 }, { ...dto, updatedDate: null }).expectedUpdatedDate, '2026-12-01T08:00:00');
  // khách sạn chưa có dòng (isDefault) ⇒ không mốc, máy chủ thêm mới; hotelId vẫn gửi (GetSetting điền khách sạn đang làm việc)
  assert.deepEqual(u.buildSettingSaveBody({ hourTierMode: 0, hourToDayAfterHours: '' }, { hourTierMode: 0, isDefault: true, hotelId: 7 }),
    { hourTierMode: 0, hourToDayAfterHours: null, hotelId: 7, expectedUpdatedDate: null });
  // ĐỘT BIẾN: hotelId không phải số dương / dto rỗng ⇒ null (không đoán khách sạn)
  for (const hotelId of [0, -1, '7', null, undefined]) assert.equal(u.buildSettingSaveBody({ hourTierMode: 0 }, { ...dto, hotelId }).hotelId, null, String(hotelId));
  assert.deepEqual(u.buildSettingSaveBody({ hourTierMode: 0 }, null), { hourTierMode: 0, hourToDayAfterHours: null, hotelId: null, expectedUpdatedDate: null });
});

test('A-142 · lệnh Sửa mốc mang bản chụp giờ + bảy giá LÚC MỞ (`expected`), không đổi thân gốc; không có dto ⇒ expected null (máy chủ từ chối «thiếu mốc»)', async () => {
  const shared = await loadTs(join(APP, 'features', 'shared', 'rate-price.util.ts'));
  try {
    const r = shared.mod;
    const dto = { id: 9, hour: 3, priceSunday: 7, priceMonday: 1, priceTuesday: 2, priceWednesday: 3, priceThursday: 4, priceFriday: 5, priceSaturday: 6, isNET: true };
    const body = { id: 9, ticketPriceForHourId: 2, hour: 4, priceMonday: 10 };
    const sent = r.withTierStamp(body, dto);
    assert.deepEqual(sent.expected, { hour: 3, priceSunday: 7, priceMonday: 1, priceTuesday: 2, priceWednesday: 3, priceThursday: 4, priceFriday: 5, priceSaturday: 6 });
    assert.equal(sent.hour, 4, 'giá trị MỚI giữ nguyên');
    assert.ok(!('expected' in body), 'không sửa thân gốc');
    assert.ok(!('id' in sent.expected) && !('isNET' in sent.expected), 'chỉ tám cột khoá');
    assert.equal(r.withTierStamp(body, null).expected, null);
    // ĐỘT BIẾN: ô giá chuỗi số ⇒ số; ô trống ⇒ null (máy chủ thấy lệch ⇒ ERR-STATE, không đoán)
    assert.deepEqual(r.tierSnapshot({ hour: '2', priceMonday: '' }), { hour: 2, priceSunday: null, priceMonday: null, priceTuesday: null, priceWednesday: null, priceThursday: null, priceFriday: null, priceSaturday: null });
  } finally {
    shared.cleanup();
  }
});
