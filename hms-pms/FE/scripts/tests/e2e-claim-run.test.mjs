// Mỗi lúc chỉ một lượt e2e: `HMS.E2E` là một cho cả máy. Ngày 31/12/2026 một lượt bị từ chối vẫn chạy bước dọn và xoá CSDL của lượt đang chạy.
import test from 'node:test';
import assert from 'node:assert/strict';
import net from 'node:net';
import { spawn } from 'node:child_process';
import { fileURLToPath } from 'node:url';
import { claimRun } from '../../../scripts/e2e/setup.mjs';

/** Mở một cổng trống bất kỳ; `close` để trả lại. */
const listen = () => new Promise((resolve) => { const s = net.createServer((c) => c.destroy()).listen(0, '127.0.0.1', () => resolve({ port: s.address().port, close: () => new Promise((r) => s.close(r)) })); });
const freePort = async () => { const s = await listen(); await s.close(); return s.port; };

test('hai lượt bắt đầu cùng lúc: đúng một lượt giành được, lượt đầu xong thì lượt sau chạy được', async () => {
  const ports = { lockPort: await freePort(), apiPort: await freePort() };
  const both = await Promise.allSettled([claimRun(ports), claimRun(ports)]);
  assert.deepEqual(both.map((r) => r.status).sort(), ['fulfilled', 'rejected']);
  assert.match(both.find((r) => r.status === 'rejected').reason.message, /Một lượt kiểm khác đang chạy/);
  await both.find((r) => r.status === 'fulfilled').value();
  await (await claimRun(ports))();
});

test('API của lượt bị tắt ngang còn chạy: từ chối và trả lại chỗ đã giữ', async () => {
  const api = await listen();
  const lockPort = await freePort();
  await assert.rejects(claimRun({ lockPort, apiPort: api.port }), new RegExp(`Cổng ${api.port} đang bận`));
  await api.close();
  await (await claimRun({ lockPort, apiPort: api.port }))();
});

test('lượt bị từ chối dừng trước mọi bước: không cài, không dọn CSDL thử', async () => {
  // Đang có lượt thật chạy thì khỏi giữ chỗ: tiến trình con vẫn phải bị từ chối.
  const release = await claimRun().catch(() => null);
  try {
    // PATH trống nên không tìm thấy sqlcmd: ca này có hỏng cũng không xoá được CSDL của ai, chỉ in thêm dòng LỖI ở bước dọn.
    const env = Object.fromEntries(Object.entries(process.env).filter(([k]) => !/^path$/i.test(k)));
    const child = spawn(process.execPath, [fileURLToPath(new URL('../../../scripts/e2e/e2e.mjs', import.meta.url)), '--dll', fileURLToPath(import.meta.url)], { env, windowsHide: true });
    let out = ''; let err = '';
    child.stdout.on('data', (d) => { out += d; }); child.stderr.on('data', (d) => { err += d; });
    const code = await new Promise((resolve) => child.once('close', resolve));
    assert.equal(code, 2);
    assert.match(err, /lượt kiểm khác/);
    assert.equal(out, '');
  } finally { await release?.(); }
});
