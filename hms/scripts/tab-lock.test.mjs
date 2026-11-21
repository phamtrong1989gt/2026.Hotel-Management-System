// Test cho scripts/tab-lock.mjs — khoá build + khoá tệp nối chung cho nhiều tab Claude. Chạy: node --test scripts/tab-lock.test.mjs
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import { fileLockName, findRepo, lockState, selftest } from './tab-lock.mjs';

test('tự kiểm của công cụ: tiến trình thật — BẬN, nhả, hết hạn, đợi, đua nguyên tử, khoá chết sau khi giết tiến trình', async () => {
  const log = console.log;
  console.log = () => {};   // selftest in từng ca; test chỉ cần số ca sai
  let bad;
  try { bad = await selftest(); } finally { console.log = log; }
  assert.equal(bad, 0);
});

test('fileLockName: gạch ngược / hoa thường / đường dẫn tuyệt đối cùng ra MỘT tên khoá', () => {
  const repo = path.resolve(os.tmpdir(), 'repo-x');
  const a = fileLockName(repo, 'BE\\Modules\\PmsModule.cs');
  assert.equal(a, 'file:be/modules/pmsmodule.cs');
  assert.equal(fileLockName(repo, 'be/modules/PMSMODULE.cs'), a);
  assert.equal(fileLockName(repo, path.join(repo, 'BE', 'Modules', 'PmsModule.cs')), a);
});

test('lockState: khoá run có pid chết ⇒ dead; thủ công quá hạn ⇒ expired; còn hạn ⇒ live', () => {
  const t = Date.now();
  assert.equal(lockState({ mode: 'manual', pid: 1, expiresAt: t + 5000 }, t), 'live');
  assert.equal(lockState({ mode: 'manual', pid: 1, expiresAt: t - 1 }, t), 'expired');
  assert.equal(lockState({ mode: 'run', pid: 2 ** 22 + 12345, expiresAt: t + 5000 }, t), 'dead');
  assert.equal(lockState({ mode: 'run', pid: process.pid, expiresAt: t + 5000 }, t), 'live');
  assert.equal(lockState(null, t), 'dead');
});

test('findRepo: lấy thư mục tổ tiên gần nhất có app.yaml; không có thì chính thư mục đó', () => {
  const tmp = fs.mkdtempSync(path.join(os.tmpdir(), 'tl-repo-'));
  try {
    fs.mkdirSync(path.join(tmp, 'BE', 'x'), { recursive: true });
    fs.writeFileSync(path.join(tmp, 'app.yaml'), 'code: X\n');
    assert.equal(findRepo(path.join(tmp, 'BE', 'x')), fs.realpathSync(tmp));
    const lone = fs.mkdtempSync(path.join(os.tmpdir(), 'tl-lone-'));
    try { assert.equal(findRepo(lone), fs.realpathSync(lone)); } finally { fs.rmSync(lone, { recursive: true, force: true }); }
  } finally { fs.rmSync(tmp, { recursive: true, force: true }); }
});
