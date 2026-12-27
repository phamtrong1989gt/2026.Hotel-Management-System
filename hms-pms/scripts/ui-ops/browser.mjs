// scripts/ui-ops/browser.mjs — mở Edge / Chrome không giao diện (hồ sơ tạm, cổng gỡ lỗi do hệ điều hành cấp) và điều khiển một trang qua DevTools Protocol.
// Chỉ nói chuyện với trình duyệt do CHÍNH lần chạy này mở: tắt bằng Browser.close, hết hạn thì tắt cả cây của đúng PID đã sinh (Windows: taskkill /PID <pid> /T /F) — KHÔNG tắt theo tên tiến trình.
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import { spawn, spawnSync } from 'node:child_process';

export const sleep = (ms) => new Promise((r) => setTimeout(r, ms));

const CANDIDATES = [
  'C:\\Program Files (x86)\\Microsoft\\Edge\\Application\\msedge.exe', 'C:\\Program Files\\Microsoft\\Edge\\Application\\msedge.exe',
  'C:\\Program Files\\Google\\Chrome\\Application\\chrome.exe', 'C:\\Program Files (x86)\\Google\\Chrome\\Application\\chrome.exe',
];

/** Đường dẫn trình duyệt: biến CHROME_PATH nếu có, không thì Edge / Chrome cài sẵn. Ném lỗi khi không thấy. */
export function findBrowser() {
  const found = [process.env.CHROME_PATH, ...CANDIDATES].filter(Boolean).find((p) => fs.existsSync(p));
  if (!found) throw new Error('Không thấy Edge / Chrome — đặt biến CHROME_PATH.');
  return found;
}

/**
 * Mở trình duyệt không giao diện với hồ sơ tạm và cổng gỡ lỗi tự cấp (`--remote-debugging-port=0`, đọc cổng từ tệp DevToolsActivePort).
 * Trả về: `{ wsUrl, close, killNow }` — `close()` đóng trình duyệt (Browser.close), chờ tiến trình thoát (quá 8 giây thì tắt CẢ CÂY của đúng PID đã sinh) và xoá hồ sơ tạm;
 * `killNow()` ĐỒNG BỘ (dùng ở `process.on('exit')`, tín hiệu, lỗi chưa bắt): tắt cây tiến trình của đúng PID đã sinh + xoá hồ sơ tạm; gọi nhiều lần được.
 * `extraArgs` = cờ thêm cho trình duyệt. Không tìm thấy trình duyệt ⇒ ném TRƯỚC khi tạo hồ sơ tạm (không để lại rác).
 */
export async function launchBrowser(extraArgs = []) {
  const exe = findBrowser();
  const profile = fs.mkdtempSync(path.join(os.tmpdir(), 'ui-ops-'));
  const proc = spawn(exe, [
    '--headless=new', '--disable-gpu', '--no-first-run', '--no-default-browser-check', '--disable-extensions', '--disable-sync', '--lang=vi-VN',
    '--remote-debugging-port=0', `--user-data-dir=${profile}`, ...extraArgs, 'about:blank',
  ], { stdio: 'ignore' });
  let exited = false;
  proc.on('exit', () => { exited = true; });
  // Chỉ nhắm đúng PID do chính lần chạy này sinh (không bao giờ theo tên tiến trình). Windows: taskkill /T tắt luôn các tiến trình con (GPU, renderer…).
  const killTree = () => {
    if (exited || !proc.pid) return;
    try {
      if (process.platform === 'win32') spawnSync('taskkill', ['/PID', String(proc.pid), '/T', '/F'], { stdio: 'ignore' });
      else proc.kill('SIGKILL');
    } catch { /* đã thoát */ }
  };
  // Windows còn giữ khoá tệp một lúc sau khi tiến trình bị tắt ⇒ cho rmSync tự thử lại (đồng bộ, tối đa ~2 giây); vẫn không xoá được thì bỏ qua (thư mục tạm của hệ điều hành).
  const rmProfile = () => { try { fs.rmSync(profile, { recursive: true, force: true, maxRetries: 8, retryDelay: 250 }); } catch { /* còn bị giữ */ } };
  const killNow = () => { killTree(); rmProfile(); };
  const portFile = path.join(profile, 'DevToolsActivePort');
  let wsUrl = null;
  for (let i = 0; i < 80 && !wsUrl; i++) {
    await sleep(250);
    try {
      const [port, wsPath] = fs.readFileSync(portFile, 'utf8').split(/\r?\n/);
      if (port && wsPath) wsUrl = `ws://127.0.0.1:${port}${wsPath}`;
    } catch { /* chưa có */ }
  }
  const close = async () => {
    try {
      const ws = new WebSocket(wsUrl);
      await new Promise((resolve, reject) => { ws.onopen = resolve; ws.onerror = reject; });
      ws.send(JSON.stringify({ id: 1, method: 'Browser.close' }));
    } catch { /* đã đóng */ }
    for (let i = 0; i < 32 && !exited; i++) await sleep(250);
    killTree();
    for (let i = 0; i < 5; i++) {
      try { fs.rmSync(profile, { recursive: true, force: true }); break; } catch { await sleep(500); }
    }
  };
  if (!wsUrl) { await close(); throw new Error('Trình duyệt không mở được cổng gỡ lỗi.'); }
  return { wsUrl, close, killNow };
}

/**
 * Nối vào MỘT trang của trình duyệt và trả bộ thao tác. Tham số: `wsUrl` của trình duyệt, kích thước khung nhìn.
 * Bộ thao tác: `send` · `ev` (đánh giá biểu thức) · `fn` (chạy hàm trong trang với đối số JSON) · `on` (đăng ký sự kiện CDP) · `mouse` · `locate` (tìm phần tử hiện, ưu tiên lớp phủ trên cùng) · `click` · `size` · `errors` · `close`.
 */
export async function connectPage(wsUrl, width = 1366, height = 1000) {
  const ws = new WebSocket(wsUrl);
  await new Promise((resolve, reject) => { ws.onopen = resolve; ws.onerror = reject; });
  let seq = 0; let sessionId;
  const handlers = {}; const pending = new Map(); const errors = [];
  ws.onmessage = (m) => {
    const d = JSON.parse(m.data);
    if (d.id && pending.has(d.id)) { const p = pending.get(d.id); pending.delete(d.id); d.error ? p.reject(new Error(d.error.message)) : p.resolve(d.result); return; }
    if (handlers[d.method]) { handlers[d.method](d.params); return; }
    if (d.method === 'Runtime.exceptionThrown') errors.push((d.params.exceptionDetails.exception?.description || d.params.exceptionDetails.text || '').slice(0, 300));
    else if (d.method === 'Runtime.consoleAPICalled' && d.params.type === 'error') errors.push(d.params.args.map((a) => a.value ?? a.description).join(' ').slice(0, 300));
  };
  const send = (method, params = {}, sid = sessionId) => new Promise((resolve, reject) => {
    const id = ++seq; pending.set(id, { resolve, reject });
    ws.send(JSON.stringify({ id, method, params, ...(sid ? { sessionId: sid } : {}) }));
  });
  const { targetInfos } = await send('Target.getTargets', {}, null);
  let target = targetInfos.find((x) => x.type === 'page');
  if (!target) target = { targetId: (await send('Target.createTarget', { url: 'about:blank' }, null)).targetId };
  sessionId = (await send('Target.attachToTarget', { targetId: target.targetId, flatten: true }, null)).sessionId;
  await send('Page.enable'); await send('Runtime.enable');
  const size = (w, h) => send('Emulation.setDeviceMetricsOverride', { width: w, height: h, deviceScaleFactor: 1, mobile: false });
  await size(width, height);
  await send('Emulation.setFocusEmulationEnabled', { enabled: true });

  const ev = async (expr) => {
    const r = await send('Runtime.evaluate', { expression: expr, returnByValue: true, awaitPromise: true });
    if (r.exceptionDetails) throw new Error('eval: ' + (r.exceptionDetails.exception?.description || r.exceptionDetails.text));
    return r.result.value;
  };
  const fn = (f, ...a) => ev(`(${f.toString()})(...${JSON.stringify(a)})`);
  const mouse = async (x, y, clickCount = 1) => {
    await send('Input.dispatchMouseEvent', { type: 'mouseMoved', x, y });
    await send('Input.dispatchMouseEvent', { type: 'mousePressed', x, y, button: 'left', clickCount });
    await send('Input.dispatchMouseEvent', { type: 'mouseReleased', x, y, button: 'left', clickCount });
  };
  // Tìm phần tử HIỆN theo bộ chọn + (tuỳ chọn) chữ chứa; ưu tiên lớp phủ trên cùng (hộp thoại / menu đang mở).
  const locate = (sel, text = null, nth = 0) => fn((sel, text, nth) => {
    const panes = [...document.querySelectorAll('.cdk-overlay-pane')];
    for (const root of [...panes.reverse(), document]) {
      const hits = [...root.querySelectorAll(sel)].filter((e) => { const r = e.getBoundingClientRect(); return r.width > 0 && r.height > 0 && (!text || (e.innerText || e.getAttribute('aria-label') || '').replace(/\s+/g, ' ').includes(text)); });
      if (hits.length > nth) {
        const e = hits[nth]; e.scrollIntoView({ block: 'nearest' });
        const r = e.getBoundingClientRect();
        return { x: r.x + r.width / 2, y: r.y + r.height / 2, text: (e.innerText || '').slice(0, 100) };
      }
    }
    return null;
  }, sel, text, nth);
  const click = async (sel, text = null, nth = 0, wait = 600) => {
    const p = await locate(sel, text, nth);
    if (!p) return null;
    await mouse(p.x, p.y); await sleep(wait); return p;
  };
  return { send, ev, fn, on: (method, handler) => { handlers[method] = handler; }, mouse, locate, click, size, errors, close: () => ws.close() };
}
