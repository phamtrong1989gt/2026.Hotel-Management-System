// =============================================================================
// notification-setting-util.test.mjs — HÀM THUẦN của trang «Tham số gửi thông báo» (src/app/features/main/notification-setting/notification-setting.util.ts; MOD-14 · F-14-03):
//   lỗi từng ô (R-14-03-22 / 23), kiểm chéo thử lại (R-14-03-24), bật nút Lưu (UI-14-03-8, R-14-03-34), gộp ô chưa chạm trước khi Lưu (lessons #20),
//   payload ĐỦ trường (ô trống ⇒ null không thành 0), cờ xác nhận chỉ gắn cho đúng bản đã đồng ý (R-14-03-25 / 26).
//   Nạp bằng `typescript.transpileModule` (scripts/tests/_ts-loader.mjs). Nối dây vào màn do notification-setting-wiring.test.mjs canh.
//   Chạy: `node --test scripts/tests/notification-setting-util.test.mjs`.
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { join } from 'node:path';
import { APP, loadTs } from './_ts-loader.mjs';

let util;
let cleanup;

before(async () => {
  const dir = process.env.NOTIFICATION_SETTING_UTIL_DIR || join(APP, 'features', 'main', 'notification-setting');   // đột biến thử trên BẢN SAO (lessons #3)
  const u = await loadTs(join(dir, 'notification-setting.util.ts'));
  util = u.mod;
  cleanup = u.cleanup;
});

after(() => cleanup?.());

const server = {
  groupThreshold: 5, retryCount: 3, retryIntervalMinutes: 15, retryWindowHours: 24,
  batchWaitRetryCount: 5, batchWaitMinutes: 2, scanIntervalMinutes: 15, addressRetentionDays: 3650, sendChannelOrderNotices: false,
};
const form = () => util.formValuesOf(server);
const RANGES = [
  ['groupThreshold', 2, 500], ['retryCount', 0, 10], ['retryIntervalMinutes', 1, 1440], ['retryWindowHours', 1, 168],
  ['batchWaitRetryCount', 1, 20], ['batchWaitMinutes', 1, 60], ['scanIntervalMinutes', 5, 60], ['addressRetentionDays', 90, 3650],
];

test('valueErrorOf (R-14-03-22 / 23): hai đầu khoảng hợp lệ, ngoài một đơn vị ⇒ range; trống ⇒ empty (0 KHÔNG phải trống); thập phân / chữ ⇒ integer', () => {
  assert.deepEqual(util.NOTIFICATION_SETTING_NUMBER_KEYS, RANGES.map((r) => r[0]));
  for (const [key, min, max] of RANGES) {
    assert.equal(util.valueErrorOf(key, min), null, `${key} min`);
    assert.equal(util.valueErrorOf(key, max), null, `${key} max`);
    assert.equal(util.valueErrorOf(key, min - 1), 'range', `${key} dưới`);
    assert.equal(util.valueErrorOf(key, max + 1), 'range', `${key} trên`);
  }
  for (const empty of [null, undefined, '', '  ']) assert.equal(util.valueErrorOf('retryCount', empty), 'empty', String(empty));
  assert.equal(util.valueErrorOf('retryCount', 0), null);
  for (const bad of [1.5, '1.5', 'abc', '2,5', Number.NaN]) assert.equal(util.valueErrorOf('retryCount', bad), 'integer', String(bad));
});

test('kiểm chéo (R-14-03-24): bằng đúng tuổi tối đa ⇒ được; vượt một phút ⇒ chặn; chu kỳ quét cũng tính; không tự thử lại ⇒ không chặn; thiếu ô ⇒ không báo ở luật này', () => {
  const base = { ...form(), retryCount: 4, retryIntervalMinutes: 345, scanIntervalMinutes: 15, retryWindowHours: 24 };
  assert.equal(util.isRetryWindowExceeded(base), false);
  assert.equal(util.isRetryWindowExceeded({ ...base, retryIntervalMinutes: 346 }), true);
  assert.equal(util.isRetryWindowExceeded({ ...base, scanIntervalMinutes: 16 }), true);
  assert.equal(util.isRetryWindowExceeded({ ...base, retryCount: 0, retryIntervalMinutes: 1440, retryWindowHours: 1 }), false);
  assert.equal(util.isRetryWindowExceeded({ ...base, retryWindowHours: null, retryCount: 10 }), false);
});

test('isChanged: so theo GIÁ TRỊ (đổi rồi đổi lại là chưa đổi; "5" ≡ 5); ô trống khác 0; công tắc; chưa có bản so ⇒ false', () => {
  const saved = form();
  assert.equal(util.isChanged(form(), saved), false);
  assert.equal(util.isChanged({ ...saved, groupThreshold: '5' }, saved), false);
  assert.equal(util.isChanged({ ...saved, groupThreshold: 6 }, saved), true);
  assert.equal(util.isChanged({ ...saved, sendChannelOrderNotices: true }, saved), true);
  assert.equal(util.isChanged({ ...saved, retryCount: null }, { ...saved, retryCount: 0 }), true);
  assert.equal(util.isChanged(saved, null), false);
});

test('canSave: có hàng ⇒ phải đổi; chưa có hàng ⇒ đã chạm ô là đủ (UI-14-03-8) nhưng chưa chạm thì khoá; thiếu quyền / chưa nạp / không hợp lệ / đang lưu ⇒ khoá (kiểm chéo thử lại KHÔNG khoá: là lỗi của bốn ô, 2026-12-24)', () => {
  const ok = { canEdit: true, loaded: true, valid: true, saving: false, isDefault: false, changed: true, dirty: true };
  assert.equal(util.canSave(ok), true);
  assert.equal(util.canSave({ ...ok, changed: false }), false, 'có hàng, đổi rồi đổi lại ⇒ khoá');
  assert.equal(util.canSave({ ...ok, isDefault: true, changed: false }), true, 'chưa có hàng, đổi rồi đổi lại ⇒ được tạo hàng mặc định');
  assert.equal(util.canSave({ ...ok, isDefault: true, changed: false, dirty: false }), false);
  for (const patch of [{ canEdit: false }, { loaded: false }, { valid: false }, { saving: true }]) {
    assert.equal(util.canSave({ ...ok, ...patch }), false, JSON.stringify(patch));
  }
});

test('mergeUntouched (lessons #20): ô chưa đổi lấy giá trị mới của máy chủ, ô đã đổi giữ của người dùng — đủ chín ô', () => {
  const loaded = form();
  const fresh = {
    groupThreshold: 9, retryCount: 1, retryIntervalMinutes: 20, retryWindowHours: 48, batchWaitRetryCount: 7, batchWaitMinutes: 4,
    scanIntervalMinutes: 10, addressRetentionDays: 365, sendChannelOrderNotices: true,
  };
  assert.deepEqual(util.mergeUntouched({ ...loaded }, loaded, fresh), fresh);
  const mine = util.mergeUntouched({ ...loaded, retryCount: 5, sendChannelOrderNotices: false, groupThreshold: '5' }, loaded, fresh);
  assert.deepEqual(mine, { ...fresh, retryCount: 5 });
});

test('buildPayload: ĐỦ chín trường + hai cờ; ô trống ⇒ null (không thành 0); công tắc luôn là bool; cờ chỉ bật theo mã đã đồng ý', () => {
  const payload = util.buildPayload({ ...form(), retryCount: null, groupThreshold: '7', sendChannelOrderNotices: null }, []);
  assert.deepEqual(payload, { ...server, retryCount: null, groupThreshold: 7, confirmScanInterval: false, confirmAddressRetention: false });
  assert.ok(!('providerTimeoutSeconds' in payload) && !('hotelId' in payload) && !('id' in payload));
  assert.deepEqual([util.buildPayload(form(), ['SCAN_INTERVAL']).confirmScanInterval, util.buildPayload(form(), ['SCAN_INTERVAL']).confirmAddressRetention], [true, false]);
  assert.deepEqual([util.buildPayload(form(), ['ADDRESS_RETENTION']).confirmScanInterval, util.buildPayload(form(), ['ADDRESS_RETENTION']).confirmAddressRetention], [false, true]);
});

test('xác nhận (R-14-03-25 / 26): cờ chỉ gắn khi nội dung gửi và mốc máy chủ y như lúc đồng ý; đổi một trong hai ⇒ gửi không cờ để máy chủ hỏi lại', () => {
  const mark = util.serverMarkOf({ ...server, isDefault: false, updatedDate: '2026-11-29T08:00:00' });
  const fingerprint = util.fingerprintOf({ ...form(), addressRetentionDays: 90 });
  const yes = { serverMark: mark, fingerprint, codes: ['ADDRESS_RETENTION'] };
  assert.deepEqual(util.confirmedCodesFor(yes, mark, fingerprint), ['ADDRESS_RETENTION']);
  assert.deepEqual(util.confirmedCodesFor(null, mark, fingerprint), []);
  const otherMark = util.serverMarkOf({ ...server, addressRetentionDays: 100, isDefault: false, updatedDate: '2026-11-29T08:01:00' });
  assert.notEqual(otherMark, mark);
  assert.deepEqual(util.confirmedCodesFor(yes, otherMark, fingerprint), []);
  assert.deepEqual(util.confirmedCodesFor(yes, mark, util.fingerprintOf({ ...form(), addressRetentionDays: 91 })), []);
  assert.notEqual(util.serverMarkOf({ ...server, isDefault: true }), util.serverMarkOf({ ...server, isDefault: false }));
});

test('isSameHotel: chỉ cùng một mã dương mới là cùng khách sạn; thiếu mã ở bên nào cũng ⇒ false (không ghi sang khách sạn khác)', () => {
  assert.equal(util.isSameHotel(1, 1), true);
  assert.equal(util.isSameHotel(1, 2), false);
  for (const [shown, fresh] of [[undefined, undefined], [null, null], [0, 0], [1, undefined], [undefined, 1]]) {
    assert.equal(util.isSameHotel(shown, fresh), false, `${shown}/${fresh}`);
  }
});

test('warningsToConfirm / confirmMessageOf: chỉ mã CONFIRM_REQUIRED mới hỏi; hai cảnh báo trong MỘT hộp, mỗi cảnh báo một dòng', () => {
  const warnings = [{ code: 'SCAN_INTERVAL', message: 'A' }, { code: 'ADDRESS_RETENTION', message: 'B' }];
  assert.deepEqual(util.warningsToConfirm({ resultCode: 'CONFIRM_REQUIRED', item: null, warnings }), warnings);
  assert.deepEqual(util.warningsToConfirm({ resultCode: 'RETRY_WINDOW_EXCEEDED', item: null, warnings }), []);
  assert.deepEqual(util.warningsToConfirm(null), []);
  assert.equal(util.confirmMessageOf(warnings), 'A\nB');
});
