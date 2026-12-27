// =============================================================================
// write-command.test.mjs — HÀM CHUNG của khung «gửi một lệnh ghi» (features/shared/write-command.util.ts): dừng sau await, băm, dấu nội dung;
// và canh: dấu nội dung của MỌI module đem cất chỉ là BĂM (A-109), module không chép lại thân hàm.
//   Đột biến thử trên BẢN SAO: đặt `WRITE_COMMAND_FILE`.  Chạy: `node --test scripts/tests/write-command.test.mjs`.
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync, readdirSync } from 'node:fs';
import { join } from 'node:path';
import { APP, loadTs } from './_ts-loader.mjs';

const FILE = process.env.WRITE_COMMAND_FILE || join(APP, 'features', 'shared', 'write-command.util.ts');
let w;
let cleanup;

before(async () => ({ mod: w, cleanup } = await loadTs(FILE)));
after(() => cleanup?.());

test('mustStop: huỷ · đổi khách sạn · hộp «bỏ thay đổi» · đổi lượt nạp — từng điều kiện một mình đã dừng', () => {
  assert.equal(w.mustStop(false, 1, 1), false);
  assert.equal(w.mustStop(true, 1, 1), true);
  assert.equal(w.mustStop(false, 1, 2), true);
  assert.equal(w.mustStop(false, 1, 1, false), false);
  assert.equal(w.mustStop(false, 1, 1, true), true);
  assert.equal(w.mustStop(false, 1, 1, 3, 3), false);
  assert.equal(w.mustStop(false, 1, 1, 3, 4), true);
  assert.equal(w.mustStop(false, 1, 1, 0, 0), false);
  assert.equal(w.mustStop(true, 1, 1, 3, 3), true);
  assert.equal(w.mustStop(false, 1, 2, 3, 3), true);
});

test('mustStopByDepartment: null / undefined / 0 là một; khác mã ⇒ dừng', () => {
  assert.equal(w.mustStopByDepartment(false, null, 0), false);
  assert.equal(w.mustStopByDepartment(false, undefined, null), false);
  assert.equal(w.mustStopByDepartment(false, 0, 5), true);
  assert.equal(w.mustStopByDepartment(true, 5, 5), true);
});

test('hash53: hex 14 ký tự; cơ số 36 là CÙNG số viết ngắn; giá trị cố định (dấu đang chờ không đổi qua bản phát hành)', () => {
  assert.equal(w.hash53(''), '0bdcb81aee8d83');
  assert.match(w.hash53('abc'), /^[0-9a-f]{14}$/);
  assert.equal(parseInt(w.hash53('abc', 36), 36), parseInt(w.hash53('abc'), 16));
  assert.notEqual(w.hash53('abc'), w.hash53('abd'));
});

test('fingerprintOf: bỏ requestId + khoá khai thêm; khoá sắp ổn định; undefined = null; chỉ còn băm', () => {
  const a = w.fingerprintOf({ b: 'Nguyễn Văn A', a: undefined, requestId: 'x' });
  assert.match(a, /^fp:[0-9a-f]{14}$/);
  assert.equal(a, w.fingerprintOf({ requestId: 'y', a: null, b: 'Nguyễn Văn A' }));
  assert.notEqual(a, w.fingerprintOf({ a: null, b: 'khác' }));
  assert.notEqual(w.fingerprintOf({ a: 1, d: 1 }), w.fingerprintOf({ a: 1, d: 2 }));
  assert.equal(w.fingerprintOf({ a: 1, d: 1 }, ['d']), w.fingerprintOf({ a: 1, d: 2 }, ['d']));
});

test('stableJson: sắp khoá ở mọi tầng, bỏ khoá ở mọi tầng, giữ thứ tự mảng', () => {
  assert.equal(w.stableJson({ b: 1, a: [{ y: 2, x: 1, requestId: 'q' }] }, ['requestId']), '{"a":[{"x":1,"y":2}],"b":1}');
  assert.notEqual(w.stableJson([1, 2]), w.stableJson([2, 1]));
});

test('mọi module chỉ cất BĂM và không chép lại thân hàm', async () => {
  const main = join(APP, 'features', 'main');
  for (const rel of ['shift/shift', 'shift-cash-movement/shift-cash-movement', 'partner-receipt/partner-receipt', 'night-audit/night-audit', 'stock-count/stock-count', 'complaint/complaint', 'folio/folio', 'reservation/reservation', 'room-plan/room-plan', 'declaration-setting/declaration-setting', 'notification-setting/notification-setting']) {
    const source = readFileSync(join(main, `${rel}.util.ts`), 'utf8');
    const body = /export function fingerprintOf\([^)]*\): string \{\s*return (\w+)\(/.exec(source);
    assert.ok(body && ['commandFingerprint', 'fingerprintText'].includes(body[1]), `${rel}: dấu phải đi qua hàm băm chung`);
  }
  const files = readdirSync(main, { recursive: true }).map(String).filter((f) => f.endsWith('.ts'));
  const copies = files.filter((f) => /function (mustStop|mustStopByDepartment|hash53)\b|0xdeadbeef/.test(readFileSync(join(main, f), 'utf8')));
  assert.deepEqual(copies, []);
});

test('classifyOutcome: ok / dup · mã trong bảng đứng trước ô lỗi · ô lỗi chỉ xét khi module khai · còn mã / không mã', () => {
  const rules = { byCode: { S: 'state' }, field: 'field', coded: 'blocked', uncoded: 'other' };
  const c = (...a) => w.classifyOutcome(rules, ...a);
  assert.deepEqual([c(true, false, 'S'), c(true, true, ''), c(false, true, 'S', 'x'), c(false, false, 'Z', 'x'), c(false, false, 'Z'), c(false, false, '')], ['ok', 'dup', 'state', 'field', 'blocked', 'other']);
  assert.equal(c(false, false, 'toString'), 'blocked', 'không đọc khoá kế thừa');
  assert.equal(w.classifyOutcome({ byCode: {}, coded: 'a', uncoded: 'b' }, false, false, '', 'x'), 'b');
});
