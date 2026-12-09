// scripts/ui-ops/guard-policy.mjs — QUYẾT ĐỊNH THUẦN của chốt chặn ghi trong bộ kiểm HOẠT ĐỘNG giao diện (ui-ops). Không chạm mạng, không chạm trình duyệt; có test ở FE/scripts/tests/ui-ops-guard-policy.test.mjs.
//
// Luật FAIL-CLOSED, áp cho MỌI yêu cầu của trang (không phân biệt địa chỉ): chỉ GET / HEAD là đọc; mọi phương thức khác (kể cả lạ, kể cả rỗng) là lệnh GHI. Lệnh GHI chỉ có ba số phận:
//   1. đường dẫn KẾT THÚC bằng `<guardPrefix><khoá>` của một khoá trong danh sách cho phép của kịch bản (vd `/api/main/` + `product/create`) ⇒ `mockWrite`: trình duyệt TRẢ LỜI THÀNH CÔNG GIẢ, yêu cầu không tới máy chủ;
//   2. là POST tới đường đăng nhập / làm mới phiên / mở phiên SSO (AUTH_TAILS, khớp NGUYÊN đuôi đường dẫn) ⇒ `continue` — ngoài ra trang không đăng nhập được;
//   3. còn lại ⇒ `block`: hủy ngay (BlockedByClient). Gồm: API khác (`/api/App/…`, `/api/identity/SavedFilters/…`), mọi lệnh của API phần mềm ngoài danh sách (xoá, hàng loạt, đổi giá…), đường dẫn mã hoá phần trăm (`%6Dain`),
//      địa chỉ hỏng, phương thức lạ.
// Preflight (OPTIONS) của lệnh GHI ⇒ `mockPreflight` (chốt trả lời, máy chủ thật không thấy), trừ preflight của đường đăng nhập ⇒ `continue`; preflight của lệnh đọc ⇒ `continue`.
// GIỚI HẠN đã biết (ghi ra để không tin quá): lệnh GET làm thay đổi dữ liệu (thiết kế sai của API) vẫn đi qua; WebSocket / Service Worker không đi qua Fetch của CDP (bộ kiểm đếm WebSocket mở ra và báo LỖI nếu có).

/** Phương thức chỉ đọc. Mọi phương thức khác (kể cả lạ) bị coi là GHI. */
export const READ_METHODS = new Set(['GET', 'HEAD']);

/** Đường dẫn của POST thử dùng để tiền kiểm chốt (KHÔNG tồn tại trong API — dù chốt hỏng, máy chủ cũng không ghi gì) và khoá tuyến tương ứng (`routeKey(PROBE_PATH) === PROBE_KEY`, có test). */
export const PROBE_PATH = '/api/main/Product/__probe__';
export const PROBE_KEY = 'product/__probe__';
/** Ba lệnh thử PHẢI bị hủy `[phương thức, đường dẫn]`: trong API phần mềm nhưng ngoài danh sách · ngoài API phần mềm · đường dẫn che bằng phần trăm. Đều không tồn tại trong API (dù chốt hỏng cũng không ghi gì). */
export const PROBE_BLOCKED = [
  ['POST', '/api/main/Product/__probe_blocked__'],
  ['PUT', '/api/identity/SavedFilters/__probe_blocked__'],
  ['DELETE', '/api/%6Dain/Product/__probe_blocked__'],
];

/** Tiền tố đường dẫn API của phần mềm mà danh sách cho phép áp vào (so không phân biệt hoa thường). */
export const DEFAULT_GUARD_PREFIX = '/api/main/';

/**
 * Đường đăng nhập / làm mới phiên được đi tiếp khi là lệnh ghi (đuôi đường dẫn, viết thường, khớp NGUYÊN) — CHỈ với phương thức POST (AUTH_METHOD): `DELETE /api/sso/session` là đăng xuất, bị hủy.
 * `/api/sso/session` là cầu nối mở phiên IdP của máy chủ SSO ngay sau đăng nhập (cycle 11.235): thiếu nó đăng nhập không xong.
 * Cố ý KHÔNG gồm verifyOtp / resendOtp / Logout / UnlockSession: bộ kiểm không đi qua OTP và không đăng xuất.
 */
export const AUTH_TAILS = ['/connect/token', '/api/identity/account/login', '/api/identity/account/refresh', '/api/identity/account/context', '/api/sso/session'];
/**
 * POST dùng để ĐỌC (không ghi): `/api/App/CategoryData` — nạp danh mục khởi động; thân `{}` chỉ để FE niêm phong / giải mã phản hồi (app.service.ts `categoryData`). Thiếu nó ứng dụng không vào được màn.
 * Cố ý KHÔNG gồm `CategoryDataReload` (chỉ nút «Tải lại tất cả» gọi — kịch bản không bấm; nếu gọi thì bị hủy và run đỏ).
 */
export const READ_POST_TAILS = ['/api/app/categorydata'];
/** Mọi đuôi được cho đi tiếp khi là POST, và phương thức duy nhất được hưởng (PUT / DELETE / PATCH cùng đường dẫn vẫn bị hủy). */
export const PASS_TAILS = [...AUTH_TAILS, ...READ_POST_TAILS];
export const PASS_METHOD = 'POST';

/**
 * Nhiễu ĐÃ BIẾT do phần mềm diệt virus (Kaspersky web protection) chèn vào trang: POST tới `https://<…>.kaspersky-labs.com/<GUID>/<GUID>/to/<sự-kiện>` hoặc `…/shutdown/<sự-kiện>` (cũng gặp trên máy cục bộ).
 * Cần KHỚP CẢ host lẫn đường dẫn. Vẫn bị hủy như mọi lệnh ghi lạ (không tới đâu cả) nhưng tính riêng (`benign`), không làm run đỏ. Nhiễu kiểu khác ⇒ run đỏ kèm đường dẫn, để người dùng thêm vào đây CÓ CHỦ Ý.
 */
export const NOISE_HOST_RES = [/(?:^|\.)kaspersky-labs\.com$/i];
export const NOISE_PATH_RES = [/^\/[0-9a-f]{8}(?:-[0-9a-f]{4}){3}-[0-9a-f]{12}\/[0-9a-f]{8}(?:-[0-9a-f]{4}){3}-[0-9a-f]{12}\/(?:to|shutdown)\/[\w.-]+$/];

/**
 * WebSocket ĐÃ BIẾT: hub đẩy «cú hích đồng bộ» `/hubs/sync` của API (SyncPushService ở lõi — client chỉ NGHE sự kiện `sync`, không gọi hàm nào của hub). Chốt Fetch không thấy WebSocket nên bộ kiểm
 * (a) chỉ chấp nhận đúng hub này trên máy cục bộ và (b) soi từng khung GỬI LÊN: chỉ bắt tay / ping / đóng của SignalR được phép (unexpectedSocketFrames). Socket khác hoặc khung lạ ⇒ run đỏ.
 */
export const KNOWN_SOCKET_TAILS = ['/hubs/sync'];

/** Địa chỉ WebSocket có phải hub đã biết trên máy cục bộ không. Tham số: `url` (ws / wss). Trả về: boolean; địa chỉ hỏng ⇒ false. */
export function isKnownSocket(url) {
  try {
    const u = new URL(url);
    const p = u.pathname.toLowerCase().replace(/\/+$/, '');
    return (u.protocol === 'ws:' || u.protocol === 'wss:') && isLoopbackHost(u.hostname) && KNOWN_SOCKET_TAILS.some((t) => p.endsWith(t));
  } catch {
    return false;
  }
}

/**
 * Khung gửi lên WebSocket có điều gì ngoài bắt tay / ping / đóng của SignalR không (giao thức JSON: các bản ghi cách nhau bởi U+001E; bắt tay `{"protocol":…}`, ping `type` 6, đóng `type` 7).
 * Tham số: `payload` nội dung khung; `opcode` 1 = văn bản, 2 = nhị phân (không đọc được ⇒ coi là lạ). Trả về: mảng mô tả phần LẠ (`invoke:<hàm>`, `type:<n>`, `khong-doc-duoc`, `khung-nhi-phan`); rỗng = không có gì lạ.
 */
export function unexpectedSocketFrames(payload, opcode = 1) {
  if (opcode !== 1) return ['khung-nhi-phan'];
  const odd = [];
  for (const part of String(payload ?? '').split('\u001e')) {
    if (part.trim() === '') continue;
    let m;
    try { m = JSON.parse(part); } catch { odd.push('khong-doc-duoc'); continue; }
    const obj = m && typeof m === 'object' && !Array.isArray(m) ? m : null;
    if (obj && 'protocol' in obj && !('type' in obj)) continue;
    if (obj && (obj.type === 6 || obj.type === 7)) continue;
    odd.push(obj?.type === 1 ? `invoke:${String(obj.target ?? '?').slice(0, 40)}` : `type:${obj?.type}`);
  }
  return odd;
}

/**
 * Tên máy là vòng lặp (localhost, *.localhost, 127.x, ::1) hay không. Tham số: `hostname` như `URL.hostname` trả (IPv6 có ngoặc vuông). Trả về: boolean.
 */
export function isLoopbackHost(hostname) {
  const h = String(hostname ?? '').toLowerCase();
  return h === 'localhost' || h.endsWith('.localhost') || h === '[::1]' || h === '::1' || /^127\.\d{1,3}\.\d{1,3}\.\d{1,3}$/.test(h);
}

/**
 * Khoá tuyến của một địa chỉ: hai đoạn cuối của đường dẫn, viết thường, bỏ query (`…/Product/create?x=1` ⇒ `product/create`).
 * Tham số: `url` địa chỉ tuyệt đối. Trả về: chuỗi `đoạn-áp-chót/đoạn-cuối`, hoặc '' khi địa chỉ hỏng.
 */
export function routeKey(url) {
  try {
    return new URL(url).pathname.split('/').filter(Boolean).slice(-2).map((x) => x.toLowerCase()).join('/');
  } catch {
    return '';
  }
}

/** Đường dẫn viết thường, bỏ dấu gạch cuối (`/api/x/` ⇒ `/api/x`). */
const normPath = (u) => u.pathname.toLowerCase().replace(/\/+$/, '');

/**
 * Quyết định cho MỘT yêu cầu đã bị chặn lại ở giai đoạn Request.
 * Tham số: `method`, `url` của yêu cầu; `allowWrites` tập khoá tuyến ghi được trả lời giả (đọc ở LÚC GỌI — kịch bản đổi tập này được); `guardPrefix` tiền tố API gắn trước khoá;
 * `passTails` đuôi được đi tiếp khi là POST (đăng nhập + POST đọc); `preflightMethod` giá trị tiêu đề `Access-Control-Request-Method` (chỉ dùng khi method là OPTIONS).
 * Trả về: `{ action, key, benign? }` với action ∈ `continue` | `mockPreflight` | `mockWrite` | `block`; `key` là khoá được phép khi mockWrite, còn lại là khoá tuyến của địa chỉ;
 * `benign: true` chỉ ở `block` của nhiễu đã biết (NOISE_HOST_RES / máy cục bộ + NOISE_PATH_RES). Địa chỉ hỏng ⇒ `block`.
 */
export function decideRequest({ method, url, allowWrites, guardPrefix = DEFAULT_GUARD_PREFIX, passTails = PASS_TAILS, preflightMethod = '' }) {
  let u;
  try {
    u = new URL(url);
  } catch {
    return { action: 'block', key: '' };
  }
  const path = normPath(u);
  const key = routeKey(url);
  const prefix = guardPrefix.toLowerCase();
  // Đường được đi tiếp chỉ tính khi KHÔNG nằm dưới API phần mềm (chặn kiểu `/api/main/Product/x/api/identity/account/login`).
  const passPath = !path.includes(prefix) && passTails.some((t) => path.endsWith(t));
  const m = String(method ?? '').toUpperCase();
  if (m === 'OPTIONS') {
    const wants = String(preflightMethod ?? '').toUpperCase();
    return { action: wants !== '' && !READ_METHODS.has(wants) && !(passPath && wants === PASS_METHOD) ? 'mockPreflight' : 'continue', key };
  }
  if (READ_METHODS.has(m)) return { action: 'continue', key };
  // Lệnh GHI. Đường dẫn mã hoá phần trăm có thể che một tuyến khác (`/api/%6Dain/…` — máy chủ giải mã còn bộ so chuỗi thì không) ⇒ hủy, không đoán.
  if (path.includes('%')) return { action: 'block', key };
  for (const k of allowWrites) if (path.endsWith(prefix + String(k).toLowerCase())) return { action: 'mockWrite', key: String(k).toLowerCase() };
  if (passPath && m === PASS_METHOD) return { action: 'continue', key };
  const benign = (isLoopbackHost(u.hostname) || NOISE_HOST_RES.some((re) => re.test(u.hostname))) && NOISE_PATH_RES.some((re) => re.test(path));
  return benign ? { action: 'block', key, benign: true } : { action: 'block', key };
}

/**
 * Tiêu đề CORS cho phản hồi giả: phản chiếu ĐÚNG nguồn gốc và danh sách tiêu đề trình duyệt hỏi.
 * KHÔNG dùng `*` cho Allow-Headers khi yêu cầu có danh sách — với yêu cầu mang thông tin xác thực (Authorization) trình duyệt không chấp nhận dấu `*`, preflight hỏng và mọi lệnh sau đó cũng hỏng.
 * Tham số: `headers` tiêu đề của yêu cầu (khoá bất kỳ kiểu chữ); `fallbackOrigin` dùng khi yêu cầu không mang Origin. Trả về: mảng `{ name, value }`.
 */
export function corsHeadersFor(headers, fallbackOrigin) {
  const get = (n) => {
    const k = Object.keys(headers ?? {}).find((x) => x.toLowerCase() === n);
    return k ? String(headers[k]) : '';
  };
  return [
    { name: 'Access-Control-Allow-Origin', value: get('origin') || fallbackOrigin },
    { name: 'Access-Control-Allow-Credentials', value: 'true' },
    { name: 'Access-Control-Allow-Headers', value: get('access-control-request-headers') || '*' },
    { name: 'Access-Control-Allow-Methods', value: get('access-control-request-method') || '*' },
    { name: 'Access-Control-Expose-Headers', value: '*' },
    { name: 'Content-Type', value: 'application/json; charset=utf-8' },
  ];
}

/**
 * Phong bì thành công giả (cùng hình phong bì thật, KHÔNG mã hoá: cờ `encrypting: false` nên FE không giải mã — khác phản hồi thật, vốn có thể mã hoá).
 * Tham số: `data` phần dữ liệu; `extra` ghi đè trường phong bì (vd phân trang). Trả về: chuỗi JSON.
 */
export function envelope(data, extra = {}) {
  const list = Array.isArray(data);
  return JSON.stringify({
    status: true, message: 'Thực hiện thao tác thành công', errorCode: 0, data,
    pageIndex: 1, pageSize: 50, total: list ? data.length : null, page: 1, limit: 50, totalRecord: list ? data.length : null,
    encrypting: false, ...extra,
  });
}

/** Trường phân trang rỗng cho phong bì của một bản ghi đơn (GetById, kết quả Create / Edit). */
export const NO_PAGING = { pageIndex: 0, pageSize: 0, page: 0, limit: 0, total: null, totalRecord: null };
