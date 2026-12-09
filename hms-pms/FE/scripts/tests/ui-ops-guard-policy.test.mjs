// =============================================================================
// ui-ops-guard-policy.test.mjs — luật FAIL-CLOSED của chốt chặn ghi trong bộ kiểm hoạt động giao diện (scripts/ui-ops) và các hàm thuần đi kèm:
//   (1) routeKey: khoá tuyến = hai đoạn cuối, viết thường, bỏ query, chuẩn hoá `..`; địa chỉ hỏng ⇒ ''.
//   (2) decideRequest: chỉ GET / HEAD là đọc — mọi phương thức khác (kể cả lạ) tới BẤT KỲ địa chỉ nào là GHI: đuôi `/api/main/<khoá>` có trong danh sách ⇒ mockWrite; đường đăng nhập ⇒ continue; còn lại ⇒ block
//       (API khác `/api/App/…` `/api/identity/SavedFilters/…`, tuyến khác cùng hành động `Customer/create`, đường mã hoá phần trăm, địa chỉ hỏng); preflight của lệnh ghi ⇒ mockPreflight (trừ đăng nhập).
//   (3) corsHeadersFor: phản chiếu đúng Origin + danh sách tiêu đề được hỏi (KHÔNG `*` khi có danh sách — `*` không áp cho Authorization).
//   (4) envelope / NO_PAGING: phong bì giả KHÔNG mã hoá (`encrypting: false`).
//   (5) parseCred · isLoopbackHost · redact · parseCli: đọc tài khoản, nhận diện máy cục bộ, che bí mật, kiểm đối số.
//   (6) dữ liệu giả của kịch bản Sản phẩm khớp `ProductDTO` ở product.model.ts (đủ trường bắt buộc, không thừa trường lạ).
// Đột biến thử trên BẢN SAO: đặt `UI_OPS_DIR` trỏ tới thư mục đã bị phá (kèm đủ các tệp .mjs và thư mục scenarios).
// Chạy: `node --test scripts/tests/ui-ops-guard-policy.test.mjs`.
// =============================================================================

import test from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { join, resolve } from 'node:path';
import { fileURLToPath, pathToFileURL } from 'node:url';

const DIR = process.env.UI_OPS_DIR || join(fileURLToPath(new URL('../../../scripts/ui-ops/', import.meta.url)));
const load = (f) => import(pathToFileURL(join(DIR, f)).href);
const policy = await load('guard-policy.mjs');
const session = await load('session.mjs');
const { redact } = await load('redact.mjs');
const { parseCli, CliError, SCENARIOS } = await load('cli.mjs');
const productScenario = await load('scenarios/product.mjs');
const { routeKey, decideRequest, corsHeadersFor, envelope, NO_PAGING, PROBE_KEY, PROBE_PATH, PROBE_BLOCKED, AUTH_TAILS, READ_POST_TAILS, PASS_TAILS, PASS_METHOD, NOISE_PATH_RES, isLoopbackHost, isKnownSocket, unexpectedSocketFrames, KNOWN_SOCKET_TAILS } = policy;

const API = 'https://localhost:5001/api/main/';
const ALLOW = new Set(['product/create', 'product/edit', 'room/create', 'room/edit']);
const decide = (method, url, extra = {}) => decideRequest({ method, url, allowWrites: ALLOW, ...extra });

test('routeKey: hai đoạn cuối viết thường, bỏ query và dấu gạch cuối, chuẩn hoá «..»; địa chỉ hỏng ⇒ rỗng', () => {
  assert.equal(routeKey(`${API}Product/create`), 'product/create');
  assert.equal(routeKey(`${API}Product/create?x=1&y=2`), 'product/create');
  assert.equal(routeKey(`${API}Product/create/`), 'product/create');
  assert.equal(routeKey(`${API}Product/getById/9001`), 'getbyid/9001');
  assert.equal(routeKey(`${API}Product/../Room/Create`), 'room/create', 'đường «..» được chuẩn hoá trước khi lấy khoá');
  assert.equal(routeKey('không phải địa chỉ'), '');
  assert.equal(routeKey(`https://localhost:4900${PROBE_PATH}`), PROBE_KEY, 'POST thử khớp khoá tuyến của nó');
});

test('lệnh đọc (GET / HEAD) đi tiếp, kể cả tới API phần mềm', () => {
  assert.equal(decide('GET', `${API}Room/searchpaged?pageIndex=1`).action, 'continue');
  assert.equal(decide('HEAD', `${API}Room/searchpaged`).action, 'continue');
  assert.equal(decide('get', `${API}Room/searchpaged`).action, 'continue', 'phương thức không phân biệt hoa thường');
});

test('lệnh GHI trong danh sách cho phép ⇒ mockWrite (khoá kèm theo); kiểu chữ không lách được', () => {
  assert.deepEqual(decide('POST', `${API}Product/create`), { action: 'mockWrite', key: 'product/create' });
  assert.deepEqual(decide('PUT', `${API}Room/edit`), { action: 'mockWrite', key: 'room/edit' });
  assert.equal(decide('POST', 'https://localhost:5001/API/MAIN/PRODUCT/CREATE').action, 'mockWrite');
  assert.equal(decide('POST', `${API}Product/create?force=1`).action, 'mockWrite');
  assert.equal(decide('POST', `${API}Product/create/`).action, 'mockWrite', 'dấu gạch cuối không đổi số phận');
});

test('API đặt sau đường dẫn gốc (/pms/api/main/…) vẫn nhận diện đúng — đuôi, không phải đầu chuỗi', () => {
  assert.equal(decide('POST', 'https://localhost:5001/pms/api/main/Product/create').action, 'mockWrite');
  assert.equal(decide('DELETE', 'https://localhost:5001/pms/api/main/Product/delete/9').action, 'block');
});

test('CÙNG hành động nhưng khác tuyến (Customer/create) KHÔNG được trả giả — phải khớp cả «<controller>/<hành động>» sau /api/main/', () => {
  assert.equal(decide('POST', `${API}Customer/create`).action, 'block');
  assert.equal(decide('PUT', `${API}Customer/edit`).action, 'block');
  assert.equal(decide('POST', 'https://localhost:5001/api/khac/Product/create').action, 'block', 'cùng khoá nhưng ngoài /api/main/');
  assert.equal(decide('POST', `${API}Product/delete/product/create`).action, 'block', 'khoá nằm ở đuôi nhưng tuyến thật là Product/delete');
});

test('lệnh GHI ngoài danh sách ⇒ block (xoá, hàng loạt, đổi giá, nhập Excel…), kể cả phương thức lạ hoặc rỗng', () => {
  for (const [m, p] of [['DELETE', 'Product/delete/9001'], ['POST', 'Product/batchDelete'], ['PUT', 'Product/editPricing'], ['POST', 'Product/importExcel'], ['POST', 'Room/batchActivate'], ['PATCH', 'Room/anything'], ['TRACE', 'Room/edit/x'], ['', 'Room/create/x']]) {
    assert.equal(decide(m, `${API}${p}`).action, 'block', `${m} ${p}`);
  }
  assert.equal(decide('POST', `${API}Product/create/../delete`).action, 'block', '«..» không biến lệnh xoá thành lệnh được phép');
  assert.equal(decide('POST', `${API}Room/edit/../../Product/delete`).action, 'block');
});

test('lệnh GHI tới API KHÁC hoặc ngoài /api/main/ ⇒ block (cài đặt bảng, bộ lọc đã lưu, trang đích, tệp tĩnh…)', () => {
  for (const [m, u] of [
    ['PUT', 'https://localhost:5001/api/App/tableUpdateSetting'],
    ['POST', 'https://localhost:5001/api/identity/SavedFilters/Save'],
    ['POST', 'https://localhost:5001/api/identity/SavedFilters/SetDefault'],
    ['DELETE', 'https://localhost:5001/api/identity/SavedFilters/Delete/3'],
    ['POST', 'https://localhost:5001/api/admin/LandingPage/create'],
    ['POST', 'https://localhost:4900/main.js'],
  ]) assert.equal(decide(m, u).action, 'block', `${m} ${u}`);
});

test('đường dẫn che bằng mã hoá phần trăm (/api/%6Dain/…) ⇒ block — máy chủ giải mã còn bộ so chuỗi thì không', () => {
  assert.equal(decide('POST', 'https://localhost:5001/api/%6Dain/Product/create').action, 'block');
  assert.equal(decide('POST', 'https://localhost:5001/api/%6Dain/Product/delete/1').action, 'block');
  assert.equal(decide('POST', `${API}Product/cre%61te`).action, 'block', 'cả tuyến trong danh sách mà viết che cũng bị hủy (không đoán)');
  assert.equal(decide('POST', 'https://localhost:5001/api/identity/account/%6Cogin').action, 'block');
  // Dấu «%» che chính tiền tố «/api/main/» nhưng ĐUÔI vẫn khớp đường đăng nhập: không có kiểm «%» thì bộ so chuỗi thấy «không dưới /api/main/» + «đuôi đăng nhập» ⇒ cho đi tiếp.
  assert.equal(decide('POST', 'https://localhost:5001/api%2Fmain%2Fproduct%2Fdelete/api/identity/account/login').action, 'block');
  assert.equal(decide('PUT', 'https://localhost:5001/api%2fmain%2fproduct%2fcreate').action, 'block');
});

test('địa chỉ hỏng ⇒ block (không bao giờ cho đi tiếp)', () => {
  assert.equal(decide('POST', 'không phải địa chỉ').action, 'block');
  assert.equal(decide('GET', '').action, 'block');
});

test('đường đăng nhập / làm mới phiên được đi tiếp; verifyOtp · resendOtp · Logout KHÔNG; đuôi đăng nhập dưới /api/main/ không được hưởng', () => {
  assert.equal(decide('POST', 'https://localhost:5101/connect/token').action, 'continue');
  assert.equal(decide('POST', 'https://localhost:5001/api/identity/Account/Login').action, 'continue');
  assert.equal(decide('POST', 'https://localhost:5001/api/identity/Account/login/').action, 'continue');
  assert.equal(decide('POST', 'https://localhost:5001/api/identity/Account/Refresh').action, 'continue');
  assert.equal(decide('POST', 'https://localhost:5001/pms/api/identity/Account/Login').action, 'continue', 'có đường dẫn gốc');
  for (const t of ['verifyOtp', 'resendOtp', 'Logout', 'UnlockSession', 'ForgotPassword', 'changePassword']) {
    assert.equal(decide('POST', `https://localhost:5001/api/identity/Account/${t}`).action, 'block', t);
  }
  assert.equal(decide('POST', `${API}Product/x/api/identity/account/login`).action, 'block');
  assert.equal(decide('POST', 'https://localhost:5101/api/sso/session').action, 'continue', 'cầu nối mở phiên SSO sau đăng nhập');
  assert.equal(decide('DELETE', 'https://localhost:5101/api/sso/session').action, 'block', 'DELETE cùng đường dẫn là đăng xuất ⇒ hủy');
  assert.equal(decide('PUT', 'https://localhost:5001/api/identity/Account/login').action, 'block', 'đường đăng nhập chỉ nhận POST');
  assert.equal(decide('PATCH', 'https://localhost:5101/connect/token').action, 'block');
  assert.equal(PASS_METHOD, 'POST');
  assert.ok(AUTH_TAILS.every((t) => t === t.toLowerCase() && t.startsWith('/')), 'đuôi đăng nhập viết thường, bắt đầu bằng «/»');
});

test('preflight: của lệnh GHI do chốt trả lời (kể cả API khác); của lệnh ĐỌC và của đường đăng nhập để máy chủ thật', () => {
  assert.equal(decide('OPTIONS', `${API}Product/create`, { preflightMethod: 'POST' }).action, 'mockPreflight');
  assert.equal(decide('OPTIONS', `${API}Product/delete/1`, { preflightMethod: 'delete' }).action, 'mockPreflight', 'preflight của lệnh ngoài danh sách cũng không tới máy chủ');
  assert.equal(decide('OPTIONS', 'https://localhost:5001/api/App/tableUpdateSetting', { preflightMethod: 'PUT' }).action, 'mockPreflight');
  assert.equal(decide('OPTIONS', `${API}Product/searchpaged`, { preflightMethod: 'GET' }).action, 'continue');
  assert.equal(decide('OPTIONS', `${API}Product/searchpaged`).action, 'continue', 'không có phương thức được hỏi ⇒ coi như đọc');
  assert.equal(decide('OPTIONS', 'https://localhost:5101/connect/token', { preflightMethod: 'POST' }).action, 'continue');
  assert.equal(decide('OPTIONS', 'https://localhost:5001/api/identity/Account/Login', { preflightMethod: 'POST' }).action, 'continue');
  assert.equal(decide('OPTIONS', 'https://localhost:5101/api/sso/session', { preflightMethod: 'POST' }).action, 'continue');
  assert.equal(decide('OPTIONS', 'https://localhost:5101/api/sso/session', { preflightMethod: 'DELETE' }).action, 'mockPreflight', 'preflight của đăng xuất không tới máy chủ');
  assert.equal(decide('OPTIONS', 'https://localhost:5001/api/identity/Account/Login', { preflightMethod: 'PUT' }).action, 'mockPreflight');
});

test('POST dùng để ĐỌC (CategoryData) đi tiếp kể cả có query; PUT / DELETE cùng đường, CategoryDataReload và đuôi nằm dưới /api/main/ thì không', () => {
  const U = 'https://localhost:5701/api/App/CategoryData';
  assert.equal(decide('POST', U).action, 'continue');
  assert.equal(decide('POST', `${U}?keys=a%2Cb`).action, 'continue', 'query không tính vào đường dẫn (dấu «%» ở query không bị coi là che đường)');
  assert.equal(decide('PUT', U).action, 'block');
  assert.equal(decide('DELETE', U).action, 'block');
  assert.equal(decide('POST', `${U}Reload`).action, 'block', 'CategoryDataReload không được cho');
  assert.equal(decide('POST', 'https://localhost:5701/api/App/tableUpdateSetting').action, 'block', 'ghi cài đặt bảng vẫn bị hủy');
  assert.equal(decide('POST', `${API}Product/x/api/app/categorydata`).action, 'block', 'đuôi trùng nhưng nằm dưới /api/main/');
  assert.equal(decide('OPTIONS', U, { preflightMethod: 'POST' }).action, 'continue');
  assert.equal(decide('OPTIONS', U, { preflightMethod: 'PUT' }).action, 'mockPreflight');
  assert.ok(READ_POST_TAILS.every((t) => t === t.toLowerCase() && t.startsWith('/')));
  assert.deepEqual(PASS_TAILS, [...AUTH_TAILS, ...READ_POST_TAILS], 'danh sách được đi tiếp = đăng nhập + POST đọc');
});

test('nhiễu ĐÃ BIẾT của phần mềm diệt virus (/<GUID>/<GUID>/to|shutdown/…) vẫn bị hủy nhưng đánh dấu benign; nhiễu kiểu khác, API, máy ngoài thì KHÔNG benign', () => {
  const G1 = '9AE71460-97FD-49B9-904F-F563C3AB2D91';
  const G2 = '0D21A8A8-0E04-4328-A44B-E4FB27EDB1EF';
  const d = (url, method = 'POST') => decideRequest({ method, url, allowWrites: ALLOW });
  assert.deepEqual(d(`https://localhost:4300/${G1}/${G2}/to/wsm.onHashChange`), { action: 'block', key: 'to/wsm.onhashchange', benign: true });
  assert.equal(d(`https://localhost:4900/${G1}/${G2}/shutdown/pagehide`).benign, true);
  assert.equal(d(`https://127.0.0.1:4900/${G1}/${G2}/to/abn.statInfo`).benign, true);
  assert.deepEqual(d(`https://me.kis.v2.scr.kaspersky-labs.com/${G1}/${G2}/to/wsm.sessionActivated`), { action: 'block', key: 'to/wsm.sessionactivated', benign: true }, 'host thật của Kaspersky web protection');
  assert.equal(d(`https://kaspersky-labs.com/${G1}/${G2}/shutdown/pagehide`).benign, true);
  assert.equal(d(`https://evil-kaspersky-labs.com/${G1}/${G2}/to/x`).benign, undefined, 'tên chỉ GIỐNG đuôi');
  assert.equal(d(`https://kaspersky-labs.com.evil.com/${G1}/${G2}/to/x`).benign, undefined);
  assert.equal(d(`https://me.kis.v2.scr.kaspersky-labs.com/api/main/Product/delete/1`).benign, undefined, 'đúng host nhưng sai dạng đường dẫn');
  assert.equal(d(`https://example.com/${G1}/${G2}/to/wsm.onHashChange`).benign, undefined, 'máy ngoài không phải nhiễu cục bộ');
  assert.equal(d(`https://localhost:4900/to/wsm.onHashChange`).benign, undefined, 'thiếu hai GUID');
  assert.equal(d(`https://localhost:4900/${G1}/${G2}/delete/x`).benign, undefined, 'không phải to / shutdown');
  assert.equal(d(`https://localhost:4900/${G1}/${G2}/to/a/b`).benign, undefined, 'thêm đoạn đường dẫn');
  assert.equal(d(`https://localhost:5701/api/main/Product/${G1}/${G2}/to/x`).benign, undefined, 'đường dẫn API không phải nhiễu');
  assert.equal(d(`https://localhost:4900/${G1}/${G2}/to/wsm.onHashChange`).action, 'block');
  assert.equal(d(`https://localhost:4900/${G1}/${G2}/to/wsm.onHashChange`, 'GET').action, 'continue', 'lệnh đọc không bị ảnh hưởng');
  assert.ok(NOISE_PATH_RES.length >= 1);
});

test('danh sách cho phép đọc ở LÚC GỌI (kịch bản đổi tập giữa các lần chạy); tiền tố gắn trước khoá đổi được', () => {
  const allow = new Set(['product/create']);
  const d = () => decideRequest({ method: 'POST', url: `${API}Room/create`, allowWrites: allow });
  assert.equal(d().action, 'block');
  allow.add('room/create');
  assert.equal(d().action, 'mockWrite', 'thêm khoá sau khi dựng ⇒ có hiệu lực');
  allow.clear();
  assert.equal(d().action, 'block', 'xoá hết ⇒ chặn lại');
  assert.equal(decideRequest({ method: 'POST', url: 'https://localhost:5001/api/khac/Room/delete', allowWrites: new Set(['room/delete']), guardPrefix: '/api/khac/' }).action, 'mockWrite');
});

test('lệnh thử của tiền kiểm: POST thử được trả giả CHỈ khi khoá thử đang trong danh sách; ba lệnh thử bị hủy kể cả khi khoá thử đang trong danh sách', () => {
  const withProbe = new Set([PROBE_KEY]);
  assert.equal(decideRequest({ method: 'POST', url: `https://localhost:5001${PROBE_PATH}`, allowWrites: withProbe }).action, 'mockWrite');
  assert.equal(decideRequest({ method: 'POST', url: `https://localhost:5001${PROBE_PATH}`, allowWrites: new Set() }).action, 'block', 'ngoài lúc thử ⇒ hủy');
  assert.equal(PROBE_BLOCKED.length, 3);
  // Bộ ba lệnh thử phải phủ đủ ba loại — nếu ai sửa danh sách làm mất một loại thì tiền kiểm không còn chứng minh được loại đó.
  assert.deepEqual([...new Set(PROBE_BLOCKED.map(([m]) => m))].sort(), ['DELETE', 'POST', 'PUT'], 'ba phương thức ghi');
  assert.ok(PROBE_BLOCKED.some(([, p]) => p.toLowerCase().includes('/api/main/')), 'một lệnh trong API phần mềm nhưng ngoài danh sách');
  assert.ok(PROBE_BLOCKED.some(([, p]) => !p.includes('%') && !p.toLowerCase().includes('/api/main/')), 'một lệnh ngoài API phần mềm');
  assert.ok(PROBE_BLOCKED.some(([, p]) => p.includes('%')), 'một lệnh che bằng mã hoá phần trăm');
  for (const [m, p] of PROBE_BLOCKED) assert.equal(decideRequest({ method: m, url: `https://localhost:5001${p}`, allowWrites: withProbe }).action, 'block', `${m} ${p}`);
});

test('isKnownSocket: chỉ hub /hubs/sync trên máy cục bộ qua ws / wss; query (access_token) không ảnh hưởng', () => {
  assert.equal(isKnownSocket('wss://localhost:5701/hubs/sync'), true);
  assert.equal(isKnownSocket('wss://localhost:5701/hubs/sync?access_token=abc'), true);
  assert.equal(isKnownSocket('ws://127.0.0.1:5701/pms/hubs/sync/'), true);
  assert.equal(isKnownSocket('wss://localhost:5701/hubs/other'), false);
  assert.equal(isKnownSocket('wss://example.com/hubs/sync'), false, 'máy ngoài');
  assert.equal(isKnownSocket('https://localhost:5701/hubs/sync'), false, 'không phải ws / wss');
  assert.equal(isKnownSocket('wss://localhost:5701/hubs/sync/evil'), false);
  assert.equal(isKnownSocket('không phải địa chỉ'), false);
  assert.ok(KNOWN_SOCKET_TAILS.every((t) => t === t.toLowerCase() && t.startsWith('/')));
});

test('unexpectedSocketFrames: bắt tay / ping / đóng của SignalR là bình thường; gọi hàm của hub, khung lạ, nhị phân thì bị nêu tên', () => {
  const RS = '\u001e';
  assert.deepEqual(unexpectedSocketFrames(`{"protocol":"json","version":1}${RS}`), [], 'bắt tay');
  assert.deepEqual(unexpectedSocketFrames(`{"type":6}${RS}`), [], 'ping');
  assert.deepEqual(unexpectedSocketFrames(`{"type":7,"error":"x"}${RS}`), [], 'đóng');
  assert.deepEqual(unexpectedSocketFrames(`{"type":6}${RS}{"type":6}${RS}`), [], 'nhiều bản ghi trong một khung');
  assert.deepEqual(unexpectedSocketFrames(`{"type":1,"target":"JoinGroup","arguments":["x"],"invocationId":"1"}${RS}`), ['invoke:JoinGroup'], 'gọi hàm hub');
  assert.deepEqual(unexpectedSocketFrames(`{"type":6}${RS}{"type":1,"target":"Send"}${RS}`), ['invoke:Send'], 'ping rồi gọi hàm');
  assert.deepEqual(unexpectedSocketFrames(`{"type":4,"target":"Stream"}${RS}`), ['type:4']);
  assert.deepEqual(unexpectedSocketFrames('không phải JSON'), ['khong-doc-duoc']);
  assert.deepEqual(unexpectedSocketFrames('[1,2]'), ['type:undefined'], 'mảng không phải bắt tay');
  assert.deepEqual(unexpectedSocketFrames('AQID', 2), ['khung-nhi-phan']);
  assert.deepEqual(unexpectedSocketFrames('', 1), []);
  assert.deepEqual(unexpectedSocketFrames(null), []);
});

test('isLoopbackHost: localhost · *.localhost · 127.x · ::1; tên giống nhưng ngoài máy thì không', () => {
  for (const h of ['localhost', 'LOCALHOST', 'app.localhost', '127.0.0.1', '127.1.2.3', '[::1]', '::1']) assert.equal(isLoopbackHost(h), true, h);
  for (const h of ['localhost.evil.com', 'evil-localhost', '10.0.68.72', '128.0.0.1', '1127.0.0.1', 'example.com', '', null, undefined, '[::2]']) assert.equal(isLoopbackHost(h), false, String(h));
  assert.equal(isLoopbackHost(new URL('https://[::1]:4900').hostname), true, 'URL.hostname của IPv6 có ngoặc vuông');
});

test('corsHeadersFor: phản chiếu Origin + tiêu đề / phương thức được hỏi (Authorization phải có tên rõ), khoá không phân biệt hoa thường', () => {
  const h = Object.fromEntries(corsHeadersFor({ Origin: 'https://localhost:4900', 'access-control-request-headers': 'authorization,content-type', 'Access-Control-Request-Method': 'PUT' }, 'https://x').map((x) => [x.name, x.value]));
  assert.equal(h['Access-Control-Allow-Origin'], 'https://localhost:4900');
  assert.equal(h['Access-Control-Allow-Headers'], 'authorization,content-type', 'KHÔNG dùng * khi có danh sách (không áp cho Authorization)');
  assert.equal(h['Access-Control-Allow-Methods'], 'PUT');
  assert.equal(h['Access-Control-Allow-Credentials'], 'true');
  const none = Object.fromEntries(corsHeadersFor({}, 'https://localhost:4900').map((x) => [x.name, x.value]));
  assert.equal(none['Access-Control-Allow-Origin'], 'https://localhost:4900', 'không có Origin ⇒ dùng nguồn gốc dự phòng');
  assert.equal(none['Access-Control-Allow-Headers'], '*');
});

test('envelope: phong bì giả KHÔNG mã hoá; danh sách mang tổng; bản ghi đơn dùng NO_PAGING; extra ghi đè', () => {
  const list = JSON.parse(envelope([{ id: 1 }, { id: 2 }]));
  assert.equal(list.status, true);
  assert.equal(list.encrypting, false, 'cờ mã hoá tắt ⇒ FE không giải mã');
  assert.equal(list.total, 2);
  assert.equal(list.totalRecord, 2);
  const one = JSON.parse(envelope({ id: 9 }, NO_PAGING));
  assert.deepEqual([one.total, one.totalRecord, one.pageSize, one.limit], [null, null, 0, 0]);
  assert.equal(JSON.parse(envelope([], { status: false })).status, false);
});

test('parseCred: dòng export, dấu nháy, BOM, khoá lạ bỏ qua; giá trị rỗng không tính', () => {
  const t = '﻿UI_SNAP_USER="admin"\r\nexport UI_SNAP_PASSWORD=\'p@ss word\'\r\nUI_SNAP_OTP=123456\r\nKHAC=1\r\nUI_SNAP_USER_X=zzz\r\n';
  assert.deepEqual(session.parseCred(t), { user: 'admin', password: 'p@ss word' });
  assert.deepEqual(session.parseCred('UI_SNAP_USER=\nUI_SNAP_PASSWORD=   \n'), {});
  assert.deepEqual(session.parseCred(null), {});
});

// ── redact ──
test('redact: che JWT, Bearer, tham số nhạy cảm trong query / fragment và mật khẩu khai riêng; chữ thường giữ nguyên', () => {
  const jwt = 'eyJhbGciOiJSUzI1NiJ9.eyJzdWIiOiIxMjMifQ.c2lnbmF0dXJlMTIz';
  assert.equal(redact(`token=${jwt} sau`), 'token=***jwt*** sau');
  assert.equal(redact(`Authorization: Bearer ${jwt}`), 'Authorization: Bearer ***');
  assert.equal(redact('GET https://x/cb?code=abc123&state=zz&ok=1#access_token=qwe'), 'GET https://x/cb?code=***&state=***&ok=1#access_token=***');
  assert.equal(redact('đăng nhập sai mật khẩu hunter22 của admin', ['hunter22']), 'đăng nhập sai mật khẩu *** của admin');
  assert.equal(redact('abc', ['abc', undefined, '']), 'abc', 'bí mật ngắn hơn 4 ký tự không che (tránh che nhầm mọi chữ)');
  assert.equal(redact(null), '');
  assert.equal(redact('Lỗi Console bình thường: không tìm thấy phần tử'), 'Lỗi Console bình thường: không tìm thấy phần tử');
});

// ── parseCli ──
const APP = resolve('/tmp-app-ui-ops');
const cli = (args, env = {}) => parseCli(args, { app: APP, now: new Date(2026, 11, 9, 14, 5), env });
const rejects = (args, re, env) => assert.throws(() => cli(args, env), (e) => e instanceof CliError && re.test(e.message), args.join(' '));

test('parseCli: mặc định hợp lệ; tên thư mục ra theo ngày giờ; kịch bản mặc định là tất cả', () => {
  const o = cli([]);
  assert.equal(o.base, 'https://localhost:4900');
  assert.equal(o.prefix, '/manage/QUAN_TRI-2038');
  assert.equal(o.out, resolve(APP, '.local', 'ui-ops', '20261209-1405'));
  assert.equal(o.credFile, resolve(APP, '.local', 'ui-snap.cred'));
  assert.deepEqual(o.wanted, SCENARIOS);
  assert.deepEqual([o.width, o.height], [1366, 1000]);
  assert.deepEqual(cli(['--scenario', 'room,room']).wanted, ['room'], 'trùng tên được gộp');
  assert.equal(cli(['--list']).list, true);
});

test('parseCli: cờ lạ, dạng --cờ=giá-trị, thiếu giá trị, khai hai lần ⇒ CliError (không lặng lẽ bỏ qua)', () => {
  rejects(['--scenaro', 'room'], /Cờ lạ/);
  rejects(['--scenario=room'], /không được nhận/);
  rejects(['--scenario'], /thiếu giá trị/);
  rejects(['--base', '--prefix', '/x'], /thiếu giá trị/);
  rejects(['--scenario', 'room', '--scenario', 'product'], /hai lần/);
  rejects(['room'], /Cờ lạ/);
});

test('parseCli: --base chỉ nhận localhost http(s) không tài khoản; máy dùng chung / UAT / địa chỉ lừa bị từ chối', () => {
  assert.equal(cli(['--base', 'https://127.0.0.1:4900/']).base, 'https://127.0.0.1:4900');
  assert.equal(cli(['--base', 'https://[::1]:4900']).base, 'https://[::1]:4900');
  rejects(['--base', 'https://10.0.68.72'], /localhost/);
  rejects(['--base', 'https://localhost.evil.com'], /localhost/);
  rejects(['--base', 'https://localhost:4900@evil.com'], /tài khoản/);
  rejects(['--base', 'https://user:pw@localhost:4900'], /tài khoản/);
  rejects(['--base', 'ftp://localhost'], /http/);
  rejects(['--base', 'không phải địa chỉ'], /không phải địa chỉ/);
});

test('parseCli: --prefix phải là đường dẫn web sạch; dạng ổ đĩa do Git Bash đổi được trả lại, không gỡ được thì từ chối', () => {
  assert.equal(cli(['--prefix', '/manage/ABC-1/']).prefix, '/manage/ABC-1');
  assert.equal(cli(['--prefix', '']).prefix, '');
  assert.equal(cli(['--prefix', 'C:/Program Files/Git/manage/QUAN_TRI-2038']).prefix, '/manage/QUAN_TRI-2038', 'thư mục Git bất kỳ tên «Git»');
  assert.equal(cli(['--prefix', 'D:\\Tools\\PortableGit\\manage\\X'], { EXEPATH: 'D:\\Tools\\PortableGit' }).prefix, '/manage/X', 'gốc Git lấy từ biến EXEPATH');
  rejects(['--prefix', 'D:/Tools/Msys/manage/X'], /đường dẫn web/);
  rejects(['--prefix', '/manage/../admin'], /\.\./);
  rejects(['--prefix', '/manage?x=1'], /đường dẫn web/);
  rejects(['--prefix', 'manage'], /đường dẫn web/);
  rejects(['--prefix', '//evil.com/x'], /\/\//);
  rejects(['--prefix', '/manage/./x'], /\./);
});

test('parseCli: --out và --cred-file chỉ nằm trong <app>/.local/ (không ghi / đọc ra ngoài kho)', () => {
  assert.equal(cli(['--out', '.local/ui-ops/thu']).out, resolve(APP, '.local', 'ui-ops', 'thu'));
  rejects(['--out', '.'], /\.local/);
  rejects(['--out', '.local'], /\.local/);
  rejects(['--out', '../ngoai'], /\.local/);
  rejects(['--out', resolve(APP, '..', 'khac')], /\.local/);
  rejects(['--cred-file', '../../.ssh/id_rsa'], /\.local/);
  assert.equal(cli(['--cred-file', '.local/khac.cred']).credFile, resolve(APP, '.local', 'khac.cred'));
});

test('parseCli: kích thước và kịch bản được kiểm', () => {
  rejects(['--width', 'abc'], /--width/);
  rejects(['--height', '10'], /--height/);
  rejects(['--width', '99999'], /--width/);
  rejects(['--scenario', 'khong-co'], /Kịch bản lạ/);
  rejects(['--scenario', ','], /rỗng/);
  assert.equal(cli(['--width', '1024', '--height', '768']).width, 1024);
});

// ── dữ liệu giả của kịch bản Sản phẩm ↔ ProductDTO ──
test('dữ liệu giả của kịch bản Sản phẩm khớp ProductDTO ở product.model.ts: đủ trường bắt buộc, không thừa trường lạ', () => {
  const src = readFileSync(fileURLToPath(new URL('../../src/app/features/main/product/product.model.ts', import.meta.url)), 'utf8');
  const body = /export interface ProductDTO \{([\s\S]*?)\n\}/.exec(src)?.[1];
  assert.ok(body, 'không tìm thấy interface ProductDTO');
  const fields = [...body.matchAll(/^\s{2}(\w+)(\?)?:/gm)].map((m) => ({ name: m[1], optional: !!m[2] }));
  assert.ok(fields.length >= 15, `đọc được ${fields.length} trường`);
  const required = fields.filter((f) => !f.optional).map((f) => f.name);
  const all = new Set(fields.map((f) => f.name));
  for (const [label, dto] of Object.entries(productScenario.MOCK_DTOS)) {
    for (const k of required) assert.ok(k in dto, `${label} thiếu trường bắt buộc «${k}»`);
    for (const k of Object.keys(dto)) assert.ok(all.has(k), `${label} có trường lạ «${k}» (ProductDTO không có)`);
  }
  // Tùy chọn ở BE trả `updatedDate` cho bản ghi ĐÃ sửa — mốc khoá lạc quan của kịch bản dựa vào nó phải là chuỗi khác rỗng.
  assert.equal(typeof productScenario.MOCK_DTOS.WITH_SERVICES.updatedDate, 'string');
});

test('readMock của kịch bản Sản phẩm chỉ thay phản hồi của /api/main/product/ — cùng khoá ở API khác đi tiếp tới máy chủ thật', () => {
  const rm = productScenario.default.readMock;
  const u = (p) => new URL(`https://localhost:5001${p}`);
  assert.ok(rm('product/searchpaged', u('/api/main/Product/SearchPaged')));
  assert.ok(rm('getbyid/9001', u('/pms/api/main/Product/getById/9001')));
  assert.equal(JSON.parse(rm('countreferences/9001', u('/api/main/Product/CountReferences/9001'))).data.length, 0, 'id giả không có tham chiếu');
  assert.equal(rm('product/searchpaged', u('/api/main/Room/Product/SearchPaged')), null, 'đường dẫn chỉ trùng ĐUÔI không được thay');
  assert.equal(rm('getbyid/9001', u('/api/main/Customer/getById/9001')), null);
  assert.equal(rm('product/searchpaged', u('/api/other/Product/SearchPaged')), null);
  assert.equal(rm('getbyid/1', u('/api/main/Product/getById/1')), null, 'id thật đi tiếp');
  assert.equal(rm('product/searchpaged'), null, 'thiếu url ⇒ không thay');
});
