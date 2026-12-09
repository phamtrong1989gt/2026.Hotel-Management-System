// scripts/ui-ops/guard.mjs — cài chốt chặn ghi (CDP Fetch, giai đoạn Request, MỌI địa chỉ) vào một trang. Luật quyết định nằm ở guard-policy.mjs (hàm thuần, có test); tệp này chỉ nối nó với trình duyệt.
//  - lệnh ghi được phép ⇒ trả thành công giả ngay trong trình duyệt và GHI LẠI thân lệnh (đã mã hoá — dùng `capture` ở helpers.mjs để lấy dữ liệu thô);
//  - lệnh ghi khác ⇒ hủy (trừ đường đăng nhập); lệnh đọc đi tiếp, trừ phản hồi do kịch bản thay bằng `readMock`.
import { corsHeadersFor, decideRequest, envelope, isKnownSocket, NO_PAGING, PROBE_BLOCKED, PROBE_KEY, PROBE_PATH, unexpectedSocketFrames } from './guard-policy.mjs';
import { redact } from './redact.mjs';

/**
 * Cài chốt vào trang `c` (kết quả của connectPage).
 * Tham số: `allowWrites` TẬP khoá tuyến ghi được trả giả — đối tượng `Set` do nơi gọi giữ và ĐỔI theo kịch bản đang chạy (chốt đọc nó mỗi yêu cầu); `readMock(key, url)` trả chuỗi JSON thay phản hồi đọc, hoặc null để đi tiếp;
 * `origin` nguồn gốc giao diện (dùng khi yêu cầu không mang Origin).
 * Trả về: `state` với `writes` (lệnh ghi được trả giả), `blocked` (lệnh ghi bị hủy: «PHƯƠNG-THỨC nguồn-gốc+đường-dẫn», không query), `ignored` (cũng bị hủy nhưng là nhiễu ĐÃ BIẾT của phần mềm diệt virus — NOISE_PATH_RES; không làm run đỏ),
 * `mockedReads` (khoá tuyến đã thay phản hồi đọc), `sockets` (WebSocket trang mở), `unknownSockets` (trong số đó, cái KHÔNG phải hub đã biết), `socketSends` (khung gửi lên WebSocket ngoài bắt tay / ping / đóng) — chốt Fetch KHÔNG canh được WebSocket nên chỉ ghi nhận.
 * Tác dụng phụ: bật Network + Fetch cho MỌI địa chỉ; từ đây mọi yêu cầu của trang đi qua chốt. Bật lỗi ⇒ ném (nơi gọi dừng, chưa điều hướng).
 */
export async function installGuard(c, { allowWrites, readMock = () => null, origin }) {
  const state = { writes: [], blocked: [], ignored: [], mockedReads: new Set(), sockets: [], unknownSockets: [], socketSends: [] };
  // WebSocket không đi qua Fetch: ghi lại socket nào được mở (chỉ hub đã biết là hợp lệ) và mọi khung GỬI LÊN không phải bắt tay / ping / đóng.
  c.on('Network.webSocketCreated', (p) => {
    const shown = redact(String(p.url ?? '').replace(/[?#].*$/, ''));
    state.sockets.push(shown);
    if (!isKnownSocket(String(p.url ?? ''))) state.unknownSockets.push(shown);
  });
  c.on('Network.webSocketFrameSent', (p) => {
    for (const odd of unexpectedSocketFrames(p.response?.payloadData, p.response?.opcode)) state.socketSends.push(odd);
  });

  /**
   * Xử lý MỘT yêu cầu bị dừng: hỏi decideRequest rồi trả lời giả / hủy / cho đi tiếp. Lỗi bất ngờ ⇒ hủy yêu cầu (FAIL-CLOSED), không bao giờ cho đi tiếp.
   * Tham số: `p` tham số sự kiện `Fetch.requestPaused`. Tác dụng phụ: một lệnh CDP trả lời; ghi `state`.
   */
  c.on('Fetch.requestPaused', async (p) => {
    const id = p.requestId;
    const fail = () => c.send('Fetch.failRequest', { requestId: id, errorReason: 'BlockedByClient' }).catch(() => {});
    try {
      const h = p.request.headers ?? {};
      const hget = (n) => { const k = Object.keys(h).find((x) => x.toLowerCase() === n); return k ? String(h[k]) : ''; };
      const d = decideRequest({ method: p.request.method, url: p.request.url, allowWrites, preflightMethod: hget('access-control-request-method') });
      const reply = (code, body) => c.send('Fetch.fulfillRequest', { requestId: id, responseCode: code, responseHeaders: corsHeadersFor(h, origin), body: Buffer.from(body, 'utf8').toString('base64') });
      if (d.action === 'mockPreflight') { await reply(204, ''); return; }
      if (d.action === 'mockWrite') {
        let body = null;
        try { body = JSON.parse(p.request.postData ?? 'null'); } catch { body = p.request.postData ?? null; }
        state.writes.push({ method: p.request.method, path: new URL(p.request.url).pathname, key: d.key, body });
        const echo = body && typeof body === 'object' ? { ...body, id: body.id || 9100 } : { id: 9100 };
        await reply(200, envelope(echo, NO_PAGING));
        return;
      }
      if (d.action === 'block') { const u = new URL(p.request.url); (d.benign ? state.ignored : state.blocked).push(`${p.request.method} ${u.origin}${u.pathname}`); await fail(); return; }
      if (String(p.request.method).toUpperCase() === 'GET') {
        const body = readMock(d.key, new URL(p.request.url));
        if (body !== null && body !== undefined) { state.mockedReads.add(d.key); await reply(200, body); return; }
      }
      await c.send('Fetch.continueRequest', { requestId: id });
    } catch {
      await fail();
    }
  });
  await c.send('Network.enable');
  await c.send('Fetch.enable', { patterns: [{ urlPattern: '*', requestStage: 'Request' }] });
  return state;
}

/**
 * Tiền kiểm chốt qua ĐƯỜNG THẬT của ứng dụng: yêu cầu XHR CHÉO NGUỒN gốc tới API (có tiêu đề Authorization ⇒ có preflight), đúng như HttpClient của FE gửi.
 *   - POST thử tới API phần mềm với khoá PROBE_KEY (được thêm vào `allowWrites` chỉ trong lúc thử) ⇒ phải nhận 200 giả và có ở `state.writes`;
 *   - ba lệnh thử trong PROBE_BLOCKED (ngoài danh sách · API khác · che bằng phần trăm) ⇒ phải bị hủy: XHR lỗi (status 0) và có ở `state.blocked`.
 * Tham số: `c` trang (đã mở một màn đã gọi API, để biết địa chỉ API), `state` của installGuard, `allowWrites` tập khoá của chốt.
 * Trả về: `{ ok, problems }` — `problems` liệt kê điều không đạt. Tác dụng phụ: 4 XHR trong trang (cả bốn đường dẫn đều KHÔNG tồn tại trong API); dọn `state.writes` / `state.blocked` sau khi thử.
 */
export async function probeGuard(c, state, allowWrites) {
  const problems = [];
  const apiBase = await c.fn(() => {
    const n = performance.getEntriesByType('resource').map((r) => r.name).find((x) => /\/api\//i.test(x));
    return n ? n.slice(0, n.search(/\/api\//i)) : null;
  });
  if (!apiBase) return { ok: false, problems: ['Trang chưa gọi yêu cầu /api/ nào nên chưa biết địa chỉ API để thử chốt.'] };
  const xhr = (method, url) => c.fn((method, url) => new Promise((resolve) => {
    const x = new XMLHttpRequest();
    x.open(method, url);
    x.timeout = 8000;
    x.setRequestHeader('Content-Type', 'application/json');
    x.setRequestHeader('Authorization', 'Bearer ui-ops-probe');
    x.onload = () => resolve(x.status);
    x.onerror = () => resolve(0);
    x.ontimeout = () => resolve(-1);
    x.send('{}');
  }), method, url).catch(() => -2);

  allowWrites.add(PROBE_KEY);
  const okStatus = await xhr('POST', apiBase + PROBE_PATH);
  allowWrites.delete(PROBE_KEY);
  if (okStatus !== 200) problems.push(`POST thử được phép nhận status ${okStatus} (cần 200 giả)`);
  if (!state.writes.some((w) => w.key === PROBE_KEY)) problems.push('POST thử được phép không có ở danh sách lệnh ghi đã bắt');

  for (const [method, path] of PROBE_BLOCKED) {
    const before = state.blocked.length;
    const st = await xhr(method, apiBase + path);
    if (st !== 0) problems.push(`${method} ${path} phải bị hủy (status 0), nhận ${st}`);
    if (state.blocked.length === before) problems.push(`${method} ${path} không có ở danh sách lệnh bị hủy`);
  }
  state.writes.length = 0;
  state.blocked.length = 0;
  return { ok: problems.length === 0, problems };
}
