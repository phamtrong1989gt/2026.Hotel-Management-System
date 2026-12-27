// scripts/e2e/client.mjs — gọi API PMS thật qua phiên đăng nhập của giao diện: mở Edge không cửa sổ, đăng nhập như người dùng, dùng chính HttpClient của ứng dụng (lõi lo JWT, vai trò, phong bì mã hoá).
import fs from 'node:fs';
import path from 'node:path';
import { connectPage, launchBrowser, sleep } from '../ui-ops/browser.mjs';
import { API_PORT } from './setup.mjs';
import { makeGo, readCredFile } from '../ui-ops/session.mjs';

// Giao diện và SSO chỉ biết API ở cổng 5701 ⇒ giữ nguyên địa chỉ, riêng trình duyệt này chuyển kết nối sang API thử. API dev ở 5701 không bị đụng tới.
const API = 'https://localhost:5701/api';
const REDIRECT = `--host-resolver-rules=MAP localhost:5701 localhost:${API_PORT}`;

/** Mở phiên. `prefix` = đoạn «/manage/<vai trò>» của địa chỉ. Trả về `{ call, screen, close }`. */
export async function openClient({ app, base, prefix, out }) {
  const br = await launchBrowser([REDIRECT]);
  process.on('exit', () => br.killNow());
  const c = await connectPage(br.wsUrl, 1440, 900);
  const go = makeGo(c, base, readCredFile(path.join(app, '.local/ui-snap.cred')));
  const home = () => go(`${prefix}/reservation`, '#main', 3000);

  // Trang có thể nạp lại giữa chừng (ng serve dựng lại) làm mất hàm đã cài ⇒ kiểm trước mỗi lệnh.
  const install = async () => {
    for (let i = 0; i < 4; i++) {
      const ok = await c.fn(() => {
        if (typeof window.__e2eCall === 'function') return true;
        if (!window.ng) return false;
        for (const el of document.querySelectorAll('*')) {
          let cmp; try { cmp = window.ng.getComponent(el); } catch { continue; }
          for (const v of Object.values(cmp ?? {})) {
            if (typeof v?.http?.request !== 'function') continue;
            window.__e2eCall = (method, url, body) => new Promise((done) => v.http.request(method, url, body ? { body } : {}).subscribe({
              next: (b) => done(b), error: (e) => done({ status: false, httpStatus: e?.status, message: e?.error?.message ?? e?.message ?? String(e) }),
            }));
            return true;
          }
        }
        return false;
      });
      if (ok) return;
      await home();
    }
    throw new Error('Không lấy được HttpClient từ trang (giao diện có chạy bằng ng serve không?)');
  };

  await home();
  /** Gọi một API; `route` bắt đầu bằng «/» = đường dẫn dưới `/api`, còn lại = API nghiệp vụ dưới `/api/main`. Trả về nguyên phong bì `{ status, message, data, errors }`. */
  const call = async (method, route, body) => { await install(); return c.fn((m, u, b) => window.__e2eCall(m, u, b), method, API + (route.startsWith('/') ? route : `/main/${route}`), body ?? null); };
  /** Mở một màn thật, chụp ảnh, trả về chữ đang hiện. */
  const screen = async (route, name) => {
    await go(`${prefix}/${route}`, '#main', 2000);
    const text = await c.fn(() => (document.querySelector('#main')?.innerText ?? '').replace(/\s+/g, ' '));
    const shot = await c.send('Page.captureScreenshot', { format: 'jpeg', quality: 85 });
    fs.writeFileSync(path.join(out, `${name}.jpg`), Buffer.from(shot.data, 'base64'));
    return text;
  };
  return { call, screen, close: async () => { await br.close(); await sleep(200); } };
}
