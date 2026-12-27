// =============================================================================
// notification-log-util.test.mjs — hàm thuần của module Nhật ký gửi thông báo (features/main/notification-log, #45, F-14-04 / 05 / 06):
// lý do của «Gửi lại tới địa chỉ khác» không chứa email / số điện thoại (R-14-04-42 — CÙNG luật với NotificationLogRules.ReasonHasPersonalData ở BE: bỏ dấu cách / chấm / gạch / ngoặc / + trước khi đếm ≥ 9 chữ số),
// chuẩn hoá địa chỉ (R-14-04-16, 17), khoảng ngày (R-14-04-52, mặc định theo UTC+7), huy hiệu «99+» (R-14-06-24). Có ca ĐỘT BIẾN chứng minh test bắt được (lessons #3).
// Chạy: `node --test scripts/tests/notification-log-util.test.mjs`.
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { copyFileSync, mkdirSync, mkdtempSync, readFileSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { APP, loadTs } from './_ts-loader.mjs';

const DIR = join(APP, 'features', 'main', 'notification-log');
const UTIL = join(DIR, 'notification-log.util.ts');
/** Đoạn mã bỏ dấu phân cách trong reasonError (đích của ca đột biến). */
const STRIP = ".test(s.replace(/[\\s.\\-()+]/g, ''))";
let u;
const cleanups = [];

before(async () => {
  const a = await loadTs(UTIL);
  u = a.mod;
  cleanups.push(a.cleanup);
});
after(() => cleanups.forEach((fn) => fn?.()));

test('lý do: email / ≥ 9 chữ số (kể cả có dấu cách, chấm, gạch, ngoặc) ⇒ personal; trống ⇒ required; > 500 ⇒ length', () => {
  assert.equal(u.reasonError('khách báo gõ sai địa chỉ'), null);
  assert.equal(u.reasonError('gọi lại 12345678'), null, '8 chữ số chưa phải số điện thoại');
  assert.equal(u.reasonError('liên hệ a@b.vn'), 'personal');
  assert.equal(u.reasonError('0912345678'), 'personal');
  assert.equal(u.reasonError('0912 345 678'), 'personal');
  assert.equal(u.reasonError('0912.345.678'), 'personal');
  assert.equal(u.reasonError('(091) 234-5678'), 'personal');
  assert.equal(u.reasonError('   '), 'required');
  assert.equal(u.reasonError('x'.repeat(501)), 'length');
});

test('ĐỘT BIẾN: bỏ bước bỏ dấu phân cách ⇒ «0912 345 678» lọt (ca trên phải đỏ)', async () => {
  const src = readFileSync(UTIL, 'utf8');
  assert.equal(src.split(STRIP).length - 1, 1, 'đoạn cần đột biến phải xuất hiện đúng 1 lần');
  const tmp = mkdtempSync(join(tmpdir(), 'ntf-util-'));
  cleanups.push(() => rmSync(tmp, { recursive: true, force: true }));
  // Bản sao giữ đúng độ sâu thư mục: tệp util nhập hàm chung bằng đường tương đối `../../shared/`.
  const copy = join(tmp, 'main', 'notification-log');
  mkdirSync(copy, { recursive: true });
  mkdirSync(join(tmp, 'shared'), { recursive: true });
  copyFileSync(join(DIR, '..', '..', 'shared', 'write-command.util.ts'), join(tmp, 'shared', 'write-command.util.ts'));
  copyFileSync(join(DIR, 'notification-log.model.ts'), join(copy, 'notification-log.model.ts'));
  writeFileSync(join(copy, 'notification-log.util.ts'), src.replace(STRIP, '.test(s)'));
  const b = await loadTs(join(copy, 'notification-log.util.ts'));
  cleanups.push(b.cleanup);
  assert.equal(b.mod.reasonError('0912 345 678'), null, 'bản đột biến không bắt được số có dấu cách');
  assert.equal(u.reasonError('0912 345 678'), 'personal', 'bản thật bắt được');
});

test('địa chỉ: Email một @ + dấu chấm; SMS 0 → 84, 9–15 chữ số', () => {
  assert.equal(u.normalizeEmail(' an@gmail.com '), 'an@gmail.com');
  assert.equal(u.normalizeEmail('an@gmail'), null);
  assert.equal(u.normalizeEmail('a@b@c.vn'), null);
  assert.equal(u.normalizeSms('0912 345 678'), '84912345678');
  assert.equal(u.normalizeSms('+84 912 345 678'), '84912345678');
  assert.equal(u.normalizeSms('12345678'), null);
});

test('khoảng ngày: bắt buộc, không ngược, ≤ 92 ngày; mặc định 7 ngày theo UTC+7', () => {
  assert.equal(u.rangeError('2026-12-01', '2026-12-03'), null);
  assert.equal(u.rangeError('', '2026-12-03'), 'invalid');
  assert.equal(u.rangeError('2026-12-03', '2026-12-01'), 'reversed');
  assert.equal(u.rangeError('2026-01-01', '2026-12-01'), 'tooLong');
  // 2026-12-02 20:00 UTC = 2026-12-03 03:00 giờ Việt Nam
  assert.deepEqual(u.defaultRange(new Date(Date.UTC(2026, 11, 2, 20, 0, 0))), { fromDate: '2026-11-27', toDate: '2026-12-03' });
});

test('huy hiệu: 0 ⇒ rỗng, > 99 ⇒ 99+', () => {
  assert.equal(u.badgeText(0), '');
  assert.equal(u.badgeText(5), '5');
  assert.equal(u.badgeText(120), '99+');
});
