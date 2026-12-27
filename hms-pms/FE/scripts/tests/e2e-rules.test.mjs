// Luật an toàn của bộ kiểm luồng chính (scripts/e2e/rules.mjs): bộ kiểm GHI THẬT nên phải chắc nó chỉ chạm CSDL thử trên máy này.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import { E2E_DB, isE2eHotels, maskSecret, prepareScript, toE2eConnection } from '../../../scripts/e2e/rules.mjs';

const DEV = 'Data Source=.;Initial Catalog=HMS.OPER;User ID=sa;Password=p@ss=1;Max Pool Size=200;TrustServerCertificate=true;';

test('chuỗi kết nối luôn trỏ sang CSDL thử, không còn tên CSDL dev', () => {
  const t = toE2eConnection(DEV);
  assert.equal(E2E_DB, 'HMS.E2E');
  assert.match(t.connection, /;Initial Catalog=HMS\.E2E;$/);
  assert.doesNotMatch(t.connection, /HMS\.OPER/);
  assert.equal(t.password, 'p@ss=1');
  assert.equal(t.user, 'sa');
  assert.doesNotMatch(toE2eConnection('Server=localhost\\SQL2022;Database=HMS.OPER;Integrated Security=true').connection, /HMS\.OPER/);
});

test('máy chủ SQL ở máy khác hoặc không khai thì từ chối', () => {
  for (const s of ['Data Source=10.0.0.5;Initial Catalog=X', 'Server=db.khachsan.vn,1433;Database=X', 'Server=localhost.evil.vn;Database=X', 'Initial Catalog=X', '']) assert.throws(() => toE2eConnection(s), /máy này/, s);
});

test('chỉ coi là CSDL thử khi mọi khách sạn mang dấu «E2E », không đọc được thì coi là không', () => {
  assert.equal(isE2eHotels([]), true);
  assert.equal(isE2eHotels([{ name: 'E2E Khách sạn thử' }]), true);
  for (const bad of [[{ name: 'E2E A' }, { name: 'Khách sạn 1' }], [{ name: 'E2Everest' }], [{}], null, undefined, { items: [] }]) assert.equal(isE2eHotels(bad), false);
});

test('điền đúng hai dòng khai báo của script cài đặt, không đụng câu báo lỗi có cùng chữ', () => {
  const sql = "DECLARE @ConfirmDb   sysname       = N'';\nDECLARE @DryRun     bit          = 1;  -- 1 = chạy thử\nTHROW 5, N'sửa DECLARE @ConfirmDb = đúng tên CSDL', 1;\nDECLARE @GhiSoCaiMoi bit = 0;";
  const out = prepareScript(sql);
  assert.match(out, /@ConfirmDb {3}sysname {7}= N'HMS\.E2E';/);
  assert.match(out, /@DryRun {5}bit {10}= 0; {2}-- 1 = chạy thử/);
  assert.match(out, /@GhiSoCaiMoi bit = 1;/);
  assert.match(out, /N'sửa DECLARE @ConfirmDb = đúng tên CSDL'/);
  assert.equal(prepareScript('SELECT 1'), 'SELECT 1');
});

test('mọi script cài mới thật đều được tắt chế độ chạy thử', () => {
  const app = new URL('../../../', import.meta.url);
  const order = JSON.parse(fs.readFileSync(new URL('scripts/sql/install-order.json', app), 'utf8')).freshInstall.filter((f) => !f.startsWith('0.Core/'));
  assert.ok(order.length >= 5);
  for (const f of order) {
    const out = prepareScript(fs.readFileSync(new URL(f, app), 'utf8'));
    assert.doesNotMatch(out, /DECLARE\s+@DryRun\s+bit\s*=\s*1/i, f);
    assert.doesNotMatch(out, /DECLARE\s+@ConfirmDb\s+sysname\s*=\s*N''/i, f);
  }
});

test('che mật khẩu trước khi in', () => {
  assert.equal(maskSecret('Login failed p@ss=1 end', 'p@ss=1'), 'Login failed *** end');
  assert.equal(maskSecret('x', ''), 'x');
});
