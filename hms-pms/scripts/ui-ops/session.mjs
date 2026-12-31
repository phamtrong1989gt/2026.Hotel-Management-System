// scripts/ui-ops/session.mjs — đưa trang tới một màn của phần mềm: tự đăng nhập bằng tệp tài khoản của ui-snap khi gặp ô mật khẩu. Không gửi OTP: gặp bước OTP thì DỪNG và nhờ người.
import fs from 'node:fs';
import { sleep } from './browser.mjs';
import { isLoopbackHost } from './guard-policy.mjs';

/**
 * Đọc tệp tài khoản cùng khuôn với ui-snap (`UI_SNAP_USER=… UI_SNAP_PASSWORD=…`, dòng `export` và dấu nháy đều được).
 * Tham số: `text` nội dung tệp. Trả về: `{ user?, password? }`. KHÔNG in ra đâu cả.
 */
export function parseCred(text) {
  const map = { UI_SNAP_USER: 'user', UI_SNAP_PASSWORD: 'password' };
  const out = {};
  for (const line of String(text ?? '').replace(/^﻿/, '').split(/\r?\n/)) {
    const m = /^\s*(?:export\s+)?([A-Z_]+)\s*=\s*(.*?)\s*$/.exec(line);
    if (!m || !map[m[1]]) continue;
    let v = m[2];
    if (v.length >= 2 && (v[0] === '"' || v[0] === "'") && v[v.length - 1] === v[0]) v = v.slice(1, -1);
    if (v !== '') out[map[m[1]]] = v;
  }
  return out;
}

/** Đang ở trang đăng nhập: có ô mật khẩu và KHÔNG ở trong phần mềm (màn trong `/manage` cũng có ô kiểu mật khẩu, vd khoá Hotel Link — đừng điền tài khoản vào đó). */
const AT_LOGIN = `!!document.querySelector('input[type=password]') && !location.pathname.startsWith('/manage')`;

/**
 * Đăng nhập bằng tài khoản thử vào trang đang hiện ô mật khẩu. KIỂM trước: trang phải ở máy cục bộ (localhost / 127.x / ::1) — điền mật khẩu vào trang ở nơi khác ⇒ ném lỗi, KHÔNG điền gì.
 * Không gửi OTP, không đi qua bước OTP: gặp OTP thì quá hạn chờ ⇒ ném lỗi nhờ người xử lý. LƯU Ý: máy chủ vẫn có thể tự gửi OTP khi mật khẩu đúng và bật OTP thật (bộ kiểm không kiểm được điều đó từ phía trình duyệt).
 * Tham số: `c` trang, `cred` `{ user, password }`. Tác dụng phụ: điền biểu mẫu, bấm nút gửi, POST đăng nhập (đường duy nhất ngoài danh sách mà chốt cho đi — AUTH_TAILS).
 */
async function login(c, cred) {
  const host = await c.ev('location.hostname');
  if (!isLoopbackHost(host)) throw new Error(`Từ chối đăng nhập: trang đang ở «${host}», không phải máy cục bộ — bộ kiểm không điền mật khẩu ra ngoài.`);
  const fill = (user, password) => {
    const set = (el, v) => { Object.getOwnPropertyDescriptor(HTMLInputElement.prototype, 'value').set.call(el, v); el.dispatchEvent(new Event('input', { bubbles: true })); el.dispatchEvent(new Event('change', { bubbles: true })); };
    const pw = document.querySelector('input[type=password]');
    const scope = pw.closest('form') || document;
    const u = [...scope.querySelectorAll('input')].filter((i) => ['text', 'email', 'tel'].includes(i.type)).pop();
    set(u, user); set(pw, password);
    return pw.getBoundingClientRect().height > 0;
  };
  const submit = () => { const b = [...document.querySelectorAll('button[type=submit]')].find((x) => x.getBoundingClientRect().height > 0 && !x.disabled); b?.click(); return !!b; };
  const visible = await c.fn(fill, cred.user, cred.password);
  if (!visible) { await c.fn(submit); await sleep(2500); await c.fn(fill, cred.user, cred.password); }
  await c.fn(submit);
  for (let i = 0; i < 80; i++) {
    await sleep(500);
    try { if (await c.ev(`location.pathname.startsWith('/manage')`)) return; } catch { /* đang chuyển trang */ }
  }
  throw new Error('Đăng nhập không xong (có thể cần OTP hoặc sai tài khoản) — bộ kiểm không gửi OTP, hãy nhờ người xử lý.');
}

/**
 * Tạo hàm `go(path, waitSel, wait)` cho trang `c`: mở `base + path`, chờ tới khi thấy phần tử `waitSel` (hoặc ô mật khẩu ⇒ đăng nhập rồi mở lại). Trả về hàm `go`.
 * Tham số: `base` địa chỉ giao diện, `cred` tài khoản. Tác dụng phụ: điều hướng trang, có thể đăng nhập.
 */
export function makeGo(c, base, cred) {
  return async (path, waitSel, wait = 2500) => {
    const ready = (sel) => c.ev(`!!document.querySelector('${sel}')`);
    const waitFor = async (sel) => { for (let i = 0; i < 160; i++) { await sleep(250); try { if (await ready(sel)) return true; } catch { /* đang chuyển trang */ } } return false; };
    await c.send('Page.navigate', { url: 'about:blank' }); await sleep(150);
    await c.send('Page.navigate', { url: base + path });
    await waitFor(`${waitSel}, input[type=password]`);
    await sleep(wait);
    if (await c.ev(AT_LOGIN)) {
      if (!cred.user || !cred.password) throw new Error('Cần đăng nhập nhưng thiếu tài khoản (UI_SNAP_USER / UI_SNAP_PASSWORD).');
      await login(c, cred);
      await c.send('Page.navigate', { url: base + path });
      await waitFor(waitSel);
      await sleep(wait);
    }
  };
}

/** Đọc tệp tài khoản; không có tệp ⇒ trả `{}` (bộ kiểm vẫn chạy nếu phiên đã đăng nhập). */
export function readCredFile(file) {
  try { return parseCred(fs.readFileSync(file, 'utf8')); } catch { return {}; }
}
