// =============================================================================
// ticket-price-early-late-util.test.mjs — canh HÀM THUẦN của màn phụ phí đến sớm / về muộn (F-04-03): giá bị TỪ CHỐI (không làm tròn), thân lệnh (Thêm không mang isActive, Sửa luôn mang),
//   khoá công tắc Hoạt động, hỏi khi bật, tiêu đề đang bật khác, cảnh báo thiếu mốc, giá bất thường (R-04-03-9/10/11/18/19/31).
//   Nguồn: src/app/features/main/ticket-price-early-late/ticket-price-early-late.util.ts nạp bằng _ts-loader.mjs (không Angular / DOM). Chạy: `node --test scripts/tests/ticket-price-early-late-util.test.mjs`.
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import { APP, ROOT, loadTs } from './_ts-loader.mjs';

const DIR = process.env.EAL_WIRING_DIR || join(APP, 'features', 'main', 'ticket-price-early-late');
let u;
let cleanup;

before(async () => {
  const loaded = await loadTs(join(DIR, 'ticket-price-early-late.util.ts'));
  u = loaded.mod;
  cleanup = loaded.cleanup;
});

after(() => cleanup?.());

const bad = { priceRange: { messageKey: 'ticket-price-early-late.priceInvalid' } };

test('R-04-03-18: giá là số nguyên đồng 0..9999999999999 — số lẻ, âm, quá trần, chữ bị TỪ CHỐI kèm câu (không làm tròn); 0 và trần hợp lệ; trống để required lo', () => {
  for (const value of [0, 1, 50000000, 9999999999999, '100000', null, undefined, '']) assert.equal(u.priceValidator({ value }), null, String(value));
  for (const value of [1.5, 0.01, 99999.99, -1, 10000000000000, 'abc', NaN]) assert.deepEqual(u.priceValidator({ value }), bad, String(value));
});

test('R-04-03-9: lệnh Thêm chỉ mang tên đã cắt, loại phòng, nhóm — KHÔNG có khoá isActive kể cả khi form có true', () => {
  const payload = u.buildCreatePayload({ name: '  Phụ phí  ', roomTypeId: '3', partnerGroupId: 4, isActive: true });
  assert.deepEqual(payload, { name: 'Phụ phí', roomTypeId: 3, partnerGroupId: 4 });
  assert.ok(!('isActive' in payload));
});

test('lessons #13 + R-04-03-8: lệnh Sửa LUÔN mang isActive (boolean) và loại phòng / nhóm ĐÃ LƯU, không lấy từ ô trên màn', () => {
  const dto = { id: 9, roomTypeId: 1, partnerGroupId: 2 };
  assert.deepEqual(u.buildEditPayload({ name: ' A ', roomTypeId: 77, partnerGroupId: 88, isActive: true }, dto), { id: 9, name: 'A', isActive: true, roomTypeId: 1, partnerGroupId: 2 });
  for (const isActive of [false, null, undefined]) assert.strictEqual(u.buildEditPayload({ name: 'A', isActive }, dto).isActive, false);
});

test('R-04-03-10 / UI-04-03-7: công tắc khoá khi Thêm; tiêu đề tắt chưa có mốc / chưa biết số mốc ⇒ khoá; có mốc ⇒ mở; đang bật ⇒ luôn mở (kể cả hết mốc)', () => {
  assert.equal(u.isActiveLocked(true, null), true);
  assert.equal(u.isActiveLocked(true, { isActive: false, checkInSomItemCount: 2, checkOutMuonItemCount: 0 }), true);
  assert.equal(u.isActiveLocked(false, { isActive: false }), true, 'bản của lưới chưa có số đếm ⇒ khoá (fail-closed)');
  assert.equal(u.isActiveLocked(false, { isActive: false, checkInSomItemCount: 0, checkOutMuonItemCount: 0 }), true);
  assert.equal(u.isActiveLocked(false, { isActive: false, checkInSomItemCount: 0, checkOutMuonItemCount: 1 }), false);
  assert.equal(u.isActiveLocked(false, { isActive: true, checkInSomItemCount: 0, checkOutMuonItemCount: 0 }), false);
  assert.equal(u.itemTotalOf({ checkInSomItemCount: 2, checkOutMuonItemCount: 3 }), 5);
  assert.equal(u.itemTotalOf({ checkInSomItemCount: 2 }), null);
});

test('R-04-03-11: tiêu đề bật khác bỏ chính nó và dòng đang tắt; phản hồi lạ ⇒ undefined (không ghi)', () => {
  const rows = [{ id: 1, isActive: true, name: 'chính nó' }, { id: 2, isActive: false }, { id: 3, isActive: true, name: 'khác' }];
  assert.equal(u.findOtherActive(rows, 1).name, 'khác');
  assert.equal(u.findOtherActive(rows.slice(0, 2), 1), null);
  assert.equal(u.findOtherActive([], 1), null);
  for (const strange of [undefined, null, 'x', {}]) assert.equal(u.findOtherActive(strange, 1), undefined);
});

test('R-04-03-11 · DỮ LIỆU CŨ: công tắc CHƯA chạm gửi giá trị VỪA ĐỌC (không phải giá trị lúc mở hộp); giá trị sắp gửi là true thì LUÔN phải tìm tiêu đề bật khác để hỏi', () => {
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

test('R-04-03-11 · DỮ LIỆU CŨ: áp bản vừa đọc vào công tắc — chưa chạm thì đồng bộ theo bản đọc; đã chạm giữ lựa chọn; đang khoá thì tắt và bỏ dấu «đã chạm»', () => {
  assert.deepEqual(u.syncActiveSwitch(false, false, false, { isActive: true }), { value: true, touched: false });
  assert.deepEqual(u.syncActiveSwitch(false, false, true, { isActive: false }), { value: false, touched: false });
  assert.deepEqual(u.syncActiveSwitch(false, true, true, { isActive: false }), { value: true, touched: true });
  assert.deepEqual(u.syncActiveSwitch(false, true, false, { isActive: true }), { value: false, touched: true });
  assert.deepEqual(u.syncActiveSwitch(true, true, true, { isActive: false }), { value: false, touched: false });
  assert.deepEqual(u.syncActiveSwitch(false, false, true, null), { value: false, touched: false });
});

test('R-04-03-47 · DỮ LIỆU CŨ: ô Tên CHƯA sửa hiện và gửi tên VỪA ĐỌC (người khác vừa đổi tên), không ghi đè bằng tên lúc mở hộp', () => {
  // mở hộp thấy «Phụ phí cũ», người khác đổi thành «Phụ phí mới», người này không gõ vào ô Tên rồi bấm Lưu
  const fresh = { id: 9, name: 'Phụ phí mới', roomTypeId: 1, partnerGroupId: 2, isActive: false };
  const name = u.decideName('Phụ phí cũ', false, fresh);
  assert.strictEqual(name, 'Phụ phí mới');
  assert.strictEqual(u.buildEditPayload({ name, isActive: false }, fresh).name, 'Phụ phí mới');
});

test('R-04-03-47: ô Tên người dùng ĐÃ sửa giữ chữ của họ (kể cả gõ lại đúng tên cũ, hoặc xoá trắng); bản đọc không mang tên thì không xoá trắng ô', () => {
  const fresh = { name: 'Phụ phí mới' };
  assert.strictEqual(u.decideName('Tên tôi gõ', true, fresh), 'Tên tôi gõ');
  assert.strictEqual(u.decideName('Phụ phí cũ', true, fresh), 'Phụ phí cũ', 'đã gõ vào ô thì là lựa chọn của người dùng');
  assert.strictEqual(u.decideName('', true, fresh), '');
  assert.strictEqual(u.decideName(null, true, fresh), null);
  for (const strange of [null, undefined, {}, { name: null }]) assert.strictEqual(u.decideName('Phụ phí cũ', false, strange), 'Phụ phí cũ');
  assert.strictEqual(u.decideName(null, false, fresh), 'Phụ phí mới', 'ô còn trống (bản của lưới chưa mang tên) thì nhận tên vừa đọc');
});

test('R-04-03-31: số giờ thiếu theo đúng loại; trống / 0 ⇒ không cảnh báo', () => {
  const dto = { checkInSomMissingToHour: 2, checkOutMuonMissingToHour: null };
  assert.equal(u.missingToHourOf(dto, 0), 2);
  assert.equal(u.missingToHourOf(dto, 1), null);
  assert.equal(u.missingToHourOf({ checkOutMuonMissingToHour: 4 }, 1), 4);
  assert.equal(u.missingToHourOf({ checkInSomMissingToHour: 0 }, 0), null);
  assert.equal(u.missingToHourOf(null, 0), null);
});

test('thân lệnh mốc: tiêu đề cha + loại do màn truyền (bỏ giá trị lạ trong form); id chỉ khi Sửa; 0 giữ nguyên là 0', () => {
  const value = { hour: '0', type: 9, ticketPriceEALCheckInId: 999, priceSunday: 0, priceMonday: 1, priceTuesday: 2, priceWednesday: 3, priceThursday: 4, priceFriday: 5, priceSaturday: 6 };
  const created = u.buildItemPayload(value, { headerId: 7, type: 1 });
  assert.deepEqual(created, { ticketPriceEALCheckInId: 7, type: 1, hour: 0, priceSunday: 0, priceMonday: 1, priceTuesday: 2, priceWednesday: 3, priceThursday: 4, priceFriday: 5, priceSaturday: 6 });
  assert.equal(u.buildItemPayload(value, { headerId: 7, type: 0, id: 12 }).id, 12);
});

test('thứ tự ô giá theo SRS: Chủ nhật đứng đầu rồi Thứ hai … Thứ bảy (UI-04-03-10)', () => {
  assert.deepEqual([...u.EAL_PRICE_FIELDS], ['priceSunday', 'priceMonday', 'priceTuesday', 'priceWednesday', 'priceThursday', 'priceFriday', 'priceSaturday']);
});

const week = (price) => ({ priceSunday: price, priceMonday: price, priceTuesday: price, priceWednesday: price, priceThursday: price, priceFriday: price, priceSaturday: price });

test('R-04-03-19 (a): đúng 50,000,000 KHÔNG cảnh báo; lớn hơn 1 đồng thì cảnh báo đúng thứ', () => {
  assert.deepEqual(u.findAbnormalPrices({ type: 0, hour: 1, ...week(50000000) }, []), []);
  const result = u.findAbnormalPrices({ type: 0, hour: 1, ...week(100), priceFriday: 50000001 }, []);
  assert.deepEqual(result, [{ kind: 'over', field: 'priceFriday', hour: 1, price: 50000001 }]);
});

test('R-04-03-19 (c): giờ lớn hơn mà giá thấp hơn — bắt cả hai chiều; bằng giá, khác loại, chính mốc đang sửa, trùng giờ không tính', () => {
  const sibling = (id, hour, price, type = 0) => ({ id, type, hour, ...week(price) });
  const asHigher = u.findAbnormalPrices({ type: 0, hour: 3, ...week(100), priceMonday: 90 }, [sibling(1, 1, 100)]);
  assert.deepEqual(asHigher, [{ kind: 'lower', field: 'priceMonday', higherHour: 3, higherPrice: 90, lowerHour: 1, lowerPrice: 100 }]);
  const asLower = u.findAbnormalPrices({ type: 0, hour: 1, ...week(100), priceSunday: 120 }, [sibling(2, 4, 110)]);
  assert.deepEqual(asLower, [{ kind: 'lower', field: 'priceSunday', higherHour: 4, higherPrice: 110, lowerHour: 1, lowerPrice: 120 }]);
  assert.deepEqual(u.findAbnormalPrices({ type: 0, hour: 3, ...week(100) }, [sibling(1, 1, 100), sibling(2, 5, 100)]), []);
  assert.deepEqual(u.findAbnormalPrices({ type: 0, hour: 3, ...week(1) }, [sibling(1, 1, 100, 1)]), [], 'khác loại');
  assert.deepEqual(u.findAbnormalPrices({ id: 1, type: 0, hour: 3, ...week(1) }, [sibling(1, 1, 100)]), [], 'chính mốc đang sửa');
  assert.deepEqual(u.findAbnormalPrices({ type: 0, hour: 1, ...week(1) }, [sibling(2, 1, 100)]), [], 'trùng giờ do máy chủ chặn');
  assert.deepEqual(u.findAbnormalPrices({ type: 0, hour: null, ...week(1) }, [sibling(2, 1, 100)]), []);
});

// Bộ đọc số THẬT của lõi mà ct-money dùng (hàm thuần, không import) — canh hành vi mà ô giá dựa vào.
const MONEY = join(ROOT, '..', '..', '..', '0.Core', 'src', 'Core', 'FE', 'platform', 'core', 'utils', 'money.util.ts');

test('R-04-03-18 qua ct-money: cho âm thì «-5000» giữ nguyên dấu và bị validator TỪ CHỐI; không cho âm thì lõi không đọc được thành số âm', async () => {
  const { mod: money, cleanup: done } = await loadTs(MONEY);
  try {
    const kept = money.parseMoneyInput('-5000', { maxDecimals: 2, allowNegative: true });
    assert.equal(kept.value, -5000);
    assert.deepEqual(u.priceValidator({ value: kept.value }), bad);
    assert.equal(money.sanitizeMoneyTyping('-5000', true), '-5000');
    assert.equal(money.sanitizeMoneyTyping('-5000', false), '5000', 'bộ lọc ký tự của chế độ mặc định bỏ dấu trừ; ô giá bật allowNegative để số âm bị từ chối bằng câu của module');
  } finally { done(); }
});

test('R-04-03-18 qua ô tiền chế độ từ chối (decisions #22): PMS bật token nên «80,000», «100,004» bị TỪ CHỐI thay vì thành 80, 100', async () => {
  assert.match(readFileSync(join(APP, 'app.config.ts'), 'utf8'), /\{ provide: CT_MONEY_STRICT_INPUT, useValue: true \}/);
  const { mod: money, cleanup: done } = await loadTs(MONEY);
  try {
    const strict = { maxDecimals: 2, allowNegative: true, rejectExcessDecimals: true };
    for (const text of ['80,000', '100,004']) {
      const parsed = money.parseMoneyInput(text, strict);
      assert.deepEqual([parsed.ok, parsed.value, parsed.reason], [false, null, 'precision'], text);
    }
    assert.equal(money.parseMoneyInput('80.000', strict).value, 80000, 'dấu chấm nghìn đọc đúng');
    const fraction = money.parseMoneyInput('1,5', strict).value;
    assert.deepEqual(u.priceValidator({ value: fraction }), bad, 'số lẻ ≤ 2 chữ số vẫn bị từ chối');
  } finally { done(); }
});

test('isZeroPrice chỉ đúng với 0 (trống không phải 0)', () => {
  assert.equal(u.isZeroPrice(0), true);
  assert.equal(u.isZeroPrice('0'), true);
  for (const value of [null, undefined, '', 1]) assert.equal(u.isZeroPrice(value), false, String(value));
});
