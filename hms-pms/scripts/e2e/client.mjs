// scripts/e2e/client.mjs — gọi API PMS thật qua phiên đăng nhập của giao diện: mở Edge không cửa sổ, đăng nhập như người dùng, dùng chính HttpClient của ứng dụng (lõi lo JWT, vai trò, phong bì mã hoá).
import fs from 'node:fs';
import path from 'node:path';
import { connectPage, launchBrowser, sleep } from '../ui-ops/browser.mjs';
import { API_PORT } from './setup.mjs';
import { makeGo, readCredFile } from '../ui-ops/session.mjs';

// Giao diện và SSO chỉ biết API ở cổng 5701 ⇒ giữ nguyên địa chỉ, riêng trình duyệt này chuyển kết nối sang API thử. API dev ở 5701 không bị đụng tới.
const API = 'https://localhost:5701/api';
// `fePort`: giao diện dựng ở cổng khác (vd `ng serve --port 4910` khi máy chủ 4900 đang phát bản cũ) — trang vẫn mang địa chỉ `base` nên SSO và CORS không đổi.
const redirect = (base, fePort) => `--host-resolver-rules=MAP localhost:5701 localhost:${API_PORT}${fePort ? `,MAP ${new URL(base).host} localhost:${fePort}` : ''}`;

// `ng serve` tự nạp lại trang mỗi khi có tệp giao diện được lưu, làm lệnh đang gửi mất phản hồi giữa câu chuyện. Trình duyệt này nhận một kênh nạp lại GIẢ (mở mà không bao giờ báo gì); WebSocket khác giữ nguyên.
const NO_LIVE_RELOAD = `(() => {
  const Real = window.WebSocket;
  window.WebSocket = new Proxy(Real, { construct(target, args) {
    if (!/^vite-/.test(String([].concat(args[1] ?? [])[0]))) return Reflect.construct(target, args);
    const quiet = Object.assign(new EventTarget(), { readyState: 1, send() {}, close() {} });
    setTimeout(() => quiet.dispatchEvent(new Event('open')));
    return quiet;
  } });
})()`;

/** Hộp thoại, menu hoặc bảng nổi đang mở; `SEEN` đánh dấu cái đã mở TRƯỚC lần bấm (không đếm số: bảng nổi đóng cùng lúc hộp mới mở thì số không đổi). */
const POPUP = 'mat-dialog-container, .mat-mdc-menu-panel, .g-popover';
const SEEN = 'data-e2e-seen';

/** Mở phiên. `prefix` = đoạn «/manage/<vai trò>» của địa chỉ. Trả về `{ call, screen, look, click, press, hover, close }`. */
export async function openClient({ app, base, prefix, out, fePort }) {
  const br = await launchBrowser([redirect(base, fePort)]);
  process.on('exit', () => br.killNow());
  const c = await connectPage(br.wsUrl, 1440, 900);
  await c.send('Page.addScriptToEvaluateOnNewDocument', { source: NO_LIVE_RELOAD });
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
  /** Mở một màn thật, chờ tới khi hiện đủ `texts` (tối đa 20 giây: máy bận thì bảng còn đang nạp), chụp ảnh, trả về chữ đang hiện. */
  const screen = async (route, name, texts = []) => {
    await go(`${prefix}/${route}`, '#main', 2000);
    return look('#main', name, texts);
  };
  /** Chờ phần tử cuối cùng khớp `selector` hiện đủ `texts` (tối đa 20 giây), chụp ảnh, trả về chữ đang hiện. */
  const look = async (selector, name, texts) => {
    const read = () => c.fn((s) => ([...document.querySelectorAll(s)].at(-1)?.innerText ?? '').replace(/\s+/g, ' '), selector);
    let text = await read();
    for (const end = Date.now() + 20_000; !texts.every((t) => text.includes(t)) && Date.now() < end; text = await read()) await sleep(500);
    const shot = await c.send('Page.captureScreenshot', { format: 'jpeg', quality: 85 });
    fs.writeFileSync(path.join(out, `${name}.jpg`), Buffer.from(shot.data, 'base64'));
    return text;
  };
  /** Bấm nút có nhãn `label` (ở dòng có chữ `row` nếu nêu; `label` rỗng = bấm vào chính dòng đó; đang có bảng nổi hoặc hộp thoại thì tìm trong bảng / hộp trên cùng). Trả về có thấy nút không. */
  const click = (label, row = '') => c.fn((wanted, inRow, popup, seen) => {
    document.querySelectorAll(popup).forEach((el) => el.setAttribute(seen, ''));
    const root = document.querySelector('.g-popover') ?? [...document.querySelectorAll('mat-dialog-container')].at(-1) ?? document.querySelector('#main');
    const scope = inRow ? [...root.querySelectorAll('tr')].find((tr) => tr.innerText.includes(inRow)) : root;
    const button = !wanted ? scope?.querySelector('td:nth-child(3)') : [...(scope?.querySelectorAll('button, a') ?? [])].find((b) => b.offsetParent && [b.getAttribute('aria-label'), b.getAttribute('mattooltip'), b.innerText].some((t) => t?.includes(wanted)));
    button?.click();
    return !!button;
  }, label, row, POPUP, SEEN);
  /** Như `click`, rồi chờ hộp / menu VỪA mở hiện đủ `texts`. Trả về chữ của nó, '' khi không thấy nút. */
  const press = async (label, name, texts, row = '') => (await click(label, row)) ? look(`:is(${POPUP}):not([${SEEN}])`, name, texts) : '';
  /** Đưa chuột thật vào giữa phần tử đầu tiên khớp `selector`, chờ phần tử `seen` hiện đủ `texts`. Xong thì đưa chuột ra góc màn. */
  const hover = async (selector, seen, name, texts) => {
    const at = await c.fn((s) => { const el = document.querySelector(s); el?.scrollIntoView({ block: 'center', inline: 'center' }); const r = el?.getBoundingClientRect(); return r ? { x: r.x + r.width / 2, y: r.y + r.height / 2 } : null; }, selector);
    if (!at) return '';
    await c.send('Input.dispatchMouseEvent', { type: 'mouseMoved', x: 2, y: 2 });
    await c.send('Input.dispatchMouseEvent', { type: 'mouseMoved', ...at });
    const text = await look(seen, name, texts);
    await c.send('Input.dispatchMouseEvent', { type: 'mouseMoved', x: 2, y: 2 });
    await sleep(600);
    return text;
  };
  return { call, screen, look, click, press, hover, close: async () => { await br.close(); await sleep(200); } };
}
