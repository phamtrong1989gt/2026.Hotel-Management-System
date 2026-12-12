// =============================================================================
// shift-wiring.test.mjs — canh phần KHÔNG chạy được trong node thuần của module Ca làm việc (#26): NỐI DÂY giữa component / mẫu HTML / service / route / i18n / BE / script SSO và hàm thuần.
//   (1) service: đúng baseUrl, MỌI đường dẫn có thật ở ShiftController (api.yaml), lệnh ghi qua mutation pipe, KHÔNG create / edit / delete / export của khung;
//   (2) tham số lọc (lessons #23): khoá `param` của cột / ô lọc đối chiếu thuộc tính của Command BE (OpenedAtFrom / To, Status, Id, ShiftId);
//   (3) thân lệnh: tên trường FE ⊆ thuộc tính Command BE và PHỦ HẾT thuộc tính (client bỏ trường không đổi cờ — lessons #13);
//   (4) mọi lệnh ghi đi qua `sendWithIntent` (RequestIntent — lessons #22), không tự sinh mã; dừng sau await bằng `mustStop` (lessons #25);
//   (5) MỘT route `shift` ba tab (route cũ `shift/close-requests` chuyển hướng); quyền ở model = tám + Edit của script sso-094; SCSS chỉ bố cục, không Excel / chọn dòng / hàng loạt;
//   (6) i18n vi / en cùng khoá, đủ khoá mã dùng; câu lỗi khớp máy chủ (ShiftRules).
//   Vì sao đọc chuỗi: cách rẻ nhất để nối «hàm thuần đúng» với «màn có gọi hàm đó». Giới hạn: KHÔNG dựng component / gọi BE / xem trình duyệt.
//   Đột biến thử trên BẢN SAO: `SHIFT_WIRING_DIR` (thư mục module), `SHIFT_WIRING_ROUTES`.
//   Chạy: `node --test scripts/tests/shift-wiring.test.mjs` hoặc `npm run check:unit`.
// =============================================================================

import test from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync, readdirSync, statSync, existsSync } from 'node:fs';
import { join } from 'node:path';
import { APP, ROOT } from './_ts-loader.mjs';

const DIR = process.env.SHIFT_WIRING_DIR || join(APP, 'features', 'main', 'shift');
const ROUTES_FILE = process.env.SHIFT_WIRING_ROUTES || join(APP, 'features', 'main', 'main.routes.ts');
const REPO = join(ROOT, '..');
const BE = join(REPO, 'BE', 'Modules', 'App.Modules.PMS');
const code = (text) => text.replace(/<!--[\s\S]*?-->/g, '').replace(/\/\*[\s\S]*?\*\//g, '').replace(/^\s*\/\/.*$/gm, '').replace(/\s\/\/.*$/gm, '');
const raw = (...p) => readFileSync(join(...p), 'utf8');
const read = (...p) => code(raw(...p));

function walk(dir) {
  const out = [];
  for (const name of readdirSync(dir)) {
    const full = join(dir, name);
    if (statSync(full).isDirectory()) out.push(...walk(full));
    else out.push(full);
  }
  return out;
}

const files = walk(DIR);
const ts = files.filter((f) => f.endsWith('.ts'));
const html = files.filter((f) => f.endsWith('.html'));
const all = [...ts, ...html].map((f) => [f, read(f)]);
const service = read(DIR, 'shift.service.ts');
const model = read(DIR, 'shift.model.ts');
const controller = read(BE, 'Controllers', 'ShiftController.cs');

const beProps = (file) => [...read(BE, 'Application', 'Command', file).matchAll(/public\s+[\w<>?\[\]]+\s+(\w+)\s*\{\s*get;/g)].map((m) => m[1]);
const camel = (s) => s.charAt(0).toLowerCase() + s.slice(1);
const ifaceProps = (name) => {
  const body = new RegExp(`export interface ${name} \\{([\\s\\S]*?)\\n\\}`).exec(model)?.[1] ?? '';
  return [...body.matchAll(/^\s*(\w+)\??:/gm)].map((m) => m[1]);
};

// ── (1) service ────────────────────────────────────────────────────────────
test('service: baseUrl api/main/Shift; mọi đường dẫn FE có thật ở ShiftController', () => {
  assert.match(service, /\/api\/main\/Shift/);
  const paths = [...service.matchAll(/this\.url \+ '\/(\w+)'|`\$\{this\.url\}\/(\w+)\//g)].map((m) => m[1] ?? m[2]);
  assert.ok(paths.length >= 16, `thiếu đường dẫn: ${paths.join(',')}`);
  const routes = [...controller.matchAll(/\[Http(?:Get|Post)\("(\w+)/g)].map((m) => m[1]);
  assert.equal(routes.length, 21, 'ShiftController phải đúng 21 endpoint (api.yaml)');
  assert.ok(paths.includes('Count') && routes.includes('Count'), 'hàng chip trạng thái đếm qua GET Count');
  for (const p of paths) assert.ok(routes.includes(p), `ShiftController không có ${p}`);
});

test('service: lệnh ghi qua mutation pipe, KHÔNG create / edit / delete / export / import', () => {
  for (const name of ['open', 'editOpening', 'viewDifference', 'forceViewDifference', 'closeShift', 'withdrawClose', 'approve', 'reject', 'forceClose', 'saveSetting']) {
    const m = new RegExp(`${name}\\([^)]*\\)[^{]*\\{\\s*return this\\.(applyMutationPipe|applyDefaultPipe)`).exec(service);
    assert.ok(m, `không thấy hàm ${name}`);
    assert.equal(m[1], 'applyMutationPipe', `${name} phải qua applyMutationPipe`);
  }
  assert.doesNotMatch(service, /\/(create|edit|delete|export|import)\b/i);
});

// ── (2) tham số lọc (lessons #23) ──────────────────────────────────────────
test('tham số lọc: khoá FE khớp thuộc tính Command BE', () => {
  const shift = beProps('ShiftSearchPagedCommand.cs');
  for (const k of ['openedAtFrom', 'openedAtTo', 'status', 'unclosed', 'userId', 'id']) assert.ok(shift.map(camel).includes(k), `ShiftSearchPagedCommand thiếu ${k}`);
  const list = read(DIR, 'list', 'shift-list.component.ts');
  assert.match(list, /find: \{ \.\.\.findDateRange\(\{ compact: true \}\), param: 'openedAt' \}/, 'cột openedAt phải dùng ô khoảng ngày bản gọn và khai param = openedAt (→ openedAtFrom / openedAtTo)');
  assert.match(list, /initStatusChips\(\{ param: 'status', order: CHIP_ORDER \}/, 'lọc trạng thái = hàng chip của lõi, tham số status');
  assert.doesNotMatch(list, /col\('status', \{[^}]*find:/, 'không còn ô lọc trạng thái ở cột (ui-design #20)');
  assert.match(list, /this\.service\.count\(this\.apiParams\(p\)\)/, 'số trên chip đếm cùng bộ lọc với lưới, không gửi tham số chỉ dùng ở FE');
  assert.match(list, /defaultTimeWindow: DefaultTimeWindow = \{ from: 'openedAtFrom', to: 'openedAtTo', days: 6, skipIfParams: \['id'\] \}/, 'mặc định 6 ngày trước → hôm nay; mở một ca thì bỏ khoảng ngày');
  assert.match(list, /if \(p\['shiftId'\] !== undefined\) p\['id'\] = p\['shiftId'\];/, '?shiftId= (FixLink Đóng ngày) → lọc theo Id của lệnh tìm');
  const requests = beProps('ShiftCloseRequestSearchPagedCommand.cs').map(camel);
  for (const k of ['status', 'shiftId']) assert.ok(requests.includes(k), `ShiftCloseRequestSearchPagedCommand thiếu ${k}`);
  const requestList = read(DIR, 'close-request', 'shift-close-request.component.ts');
  assert.match(requestList, /col\('shiftId', \{[^}]*find: findNumber\(\)/, 'ô lọc Mã ca dùng khoá shiftId của cột');
  assert.match(requestList, /\['status'\] = SHIFT_REQUEST_STATUS\.Pending/, 'mặc định Chờ duyệt (R-10-03-17)');
});

// ── (3) thân lệnh ──────────────────────────────────────────────────────────
test('thân lệnh: tên trường FE ⇄ thuộc tính Command BE (cả hai chiều)', () => {
  const pairs = [
    ['OpenShiftPayload', 'OpenShiftCommand.cs'], ['EditOpeningPayload', 'EditShiftOpeningCommand.cs'], ['ViewDifferencePayload', 'ShiftViewDifferenceCommand.cs'],
    ['ClosePayload', 'CloseShiftCommand.cs'], ['WithdrawPayload', 'WithdrawShiftCloseCommand.cs'], ['DecidePayload', 'DecideShiftCloseRequestCommand.cs'],
    ['ForceClosePayload', 'ForceCloseShiftCommand.cs'], ['SaveSettingPayload', 'SaveShiftSettingCommand.cs'],
  ];
  for (const [iface, file] of pairs) {
    const fe = ifaceProps(iface).sort();
    const be = beProps(file).map(camel).sort();
    assert.deepEqual(fe, be, `${iface} ≠ ${file}`);
  }
});

// ── (4) RequestId theo ý định + dừng sau await ─────────────────────────────
test('mọi lệnh ghi đi qua sendWithIntent (không tự sinh mã); SAU MỖI lần gửi có kiểm huỷ qua mustStop kèm hộp «bỏ thay đổi» của lõi (lessons #25)', () => {
  const writers = ['edit-opening/shift-edit-opening-form.component.ts', 'note/shift-note-dialog.component.ts', 'force/shift-force-form.component.ts', 'setting/shift-setting-form.component.ts', 'mine/shift-mine.component.ts'];
  for (const rel of writers) {
    const src = read(DIR, ...rel.split('/'));
    assert.doesNotMatch(src, /newRequestId|randomUUID|Math\.random/, `${rel} không được tự sinh requestId`);
    assert.match(src, /UNSAVED_CHANGES_DIALOG_ID/, `${rel}: phải xét hộp «bỏ thay đổi» của lõi`);
    const sends = [...src.matchAll(/sendWithIntent\(/g)];
    assert.ok(sends.length >= 1, `${rel} phải gửi qua sendWithIntent`);
    for (const m of sends) {
      const after = src.slice(m.index, m.index + 700);
      assert.match(after, /(?:mustStop\(|\bstop\(\))/, `${rel}: không thấy kiểm huỷ (mustStop) ngay SAU lần gửi tại vị trí ${m.index}`);
    }
  }
  const setting = read(DIR, 'setting', 'shift-setting-form.component.ts');
  assert.match(setting, /await firstValueFrom\(this\.service\.setting\(\)\);\s*\n\s*if \(stop\(\)\)/, 'bản đọc lại tham số: dừng NGAY sau await');
  const intent = read(DIR, 'shift.intent.ts');
  assert.match(intent, /intent\.next\(fingerprint\)/);
  assert.match(intent, /outcome\.settled\) intent\.settle/);
  assert.match(intent, /outcome\.rejected\) intent\.reject/);
});

test('ERR-DUP: mọi hộp dùng isSameDuplicate (dupIsSame) — không báo «đã lưu» khi nội dung đã đổi (lessons #22)', () => {
  assert.match(read(DIR, 'shift.intent.ts'), /isSameDuplicate\(sent\.attempt/);
  for (const rel of ['edit-opening/shift-edit-opening-form.component.ts', 'note/shift-note-dialog.component.ts', 'force/shift-force-form.component.ts', 'setting/shift-setting-form.component.ts', 'mine/shift-mine.component.ts']) {
    const src = read(DIR, ...rel.split('/'));
    const sends = [...src.matchAll(/sendWithIntent\(/g)].length;
    const guards = [...src.matchAll(/(?:kind|outcome) === 'dup' && !dupIsSame\(sent\)/g)].length;
    assert.ok(guards >= 1, `${rel}: thiếu chốt dupIsSame`);
    assert.ok(guards >= sends, `${rel}: mỗi lần gửi phải có chốt ERR-DUP (${guards} chốt / ${sends} lần gửi)`);
  }
});

test('màn đóng ca: số tiền phải có trong két chỉ đến từ phiếu đóng ca / chi tiết (quyền Close), không có trong «Ca của tôi»', () => {
  const current = ifaceProps('ShiftCurrentDTO');
  for (const banned of ['expectedCash', 'difference', 'differenceThreshold', 'totalCashIn', 'totalCashOut', 'totalDrop', 'totalPayout', 'lastViewedCountedCash']) assert.ok(!current.includes(banned), `ShiftCurrentDTO có ${banned}`);
  assert.match(controller, /\[AuthorizePermission\("Close"\)\]\s*\[HttpGet\("GetCloseSheet"\)\]/, 'phiếu đóng ca cùng quyền với đóng ca');
  assert.match(controller, /\[AuthorizePermission\("Close"\)\]\s*\[HttpGet\("GetCashLines"\)\]/, 'chi tiết khoản cùng quyền với phiếu đóng ca');
  const mine = read(DIR, 'mine', 'shift-mine.component.ts');
  assert.match(mine, /if \(!this\.hasRole\(this\.roleKey\.Close\)\) return;[\s\S]{0,200}this\.service\.closeSheet\(\)/, 'không quyền Đóng thì không gọi phiếu');
  assert.doesNotMatch(mine, /viewDifference|this\.viewed\b/, 'chủ ca không còn bước «Xem chênh lệch»');
  assert.match(mine, /closeShift\(\): void \{\s*if \(this\.isPending \|\| !this\.hasRole\(this\.roleKey\.Close\)\) return;\s*this\.dialog\.open\(ShiftCloseFormComponent/, '«Đóng ca» mở HỘP, cần quyền Đóng và ca không chờ duyệt');
  assert.match(mine, /showLines\(kind: ShiftLineKind\): void \{\s*if \(this\.isPending \|\| !this\.hasRole\(this\.roleKey\.Close\)\) return;\s*this\.dialog\.open\(ShiftCashLinesDialogComponent/, 'chi tiết khoản cần quyền Đóng');
  const page = read(DIR, 'mine', 'shift-mine.component.html');
  assert.doesNotMatch(page, /app-shift-close-block|closePanelOpen/, 'không còn khối đóng ca trên trang — đã chuyển vào hộp');
  assert.match(page, /<app-shift-money-block [^>]*\[sheet\]="sheet" \[sheetExpected\]="!isPending && hasRole\(roleKey\.Close\)"/s, 'bảng tiền luôn hiện; chỉ người có quyền Đóng, ca đang mở mới được đọc phiếu');
  assert.match(page, /\(detail\)="showLines\(\$event\)"/, 'bấm số của một khoản ⇒ hộp chi tiết');
  assert.match(page, /@else if \(hasRole\(roleKey\.Close\)\) \{[\s\S]{0,900}<g-button size="lg" fullWidth icon="lock" \(click\)="closeShift\(\)"/, 'nút «Đóng ca» to hết ngang, nằm trong khối có mô tả, mở hộp');
  for (const part of ['shift-activity-block', 'shift-pending-block', 'shift-open-block']) {
    assert.doesNotMatch(read(DIR, 'parts', `${part}.component.html`), /expectedCash|differenceThreshold|\.difference\b/, `${part}: không có số két`);
  }
});

test('hộp «Chi tiết»: chỉ đọc qua cashLines; chỉ bốn khoản có số khác 0 mới bấm được (tiền đầu ca và số phải có thì không)', () => {
  const dialog = read(DIR, 'lines', 'shift-cash-lines-dialog.component.ts');
  assert.match(dialog, /this\.service\.cashLines\(this\.data\.kind\)/);
  assert.match(dialog, /change\.kind === 'account' && !sameHotel\(this\.openedHotel, this\.roleContext\.currentDepartment\)\) this\.close\(\)/, 'đổi khách sạn ⇒ đóng hộp, không giữ số khách sạn cũ');
  assert.match(read(DIR, 'shift.service.ts'), /'\/GetCashLines', this\.appCommon\.getHeaders\(\{ kind, pageIndex: 1, pageSize: 100 \}\)/);
  const money = read(DIR, 'parts', 'shift-money-block.component.ts');
  assert.match(money, /hasDetail\(row: ShiftCalcRow\): boolean \{ return row\.kind !== undefined && row\.amount > 0; \}/);
  for (const kind of ['Receipt', 'Refund', 'Drop', 'Payout']) assert.match(money, new RegExp(`kind: SHIFT_LINE_KIND\\.${kind}`), `dòng ${kind} có chi tiết`);
  assert.match(money, /label: 'shift\.diff\.openingCash', sign: '', amount: s\.openingCash \}/, 'tiền đầu ca không có kind');
  assert.match(read(DIR, 'parts', 'shift-money-block.component.html'), /@if \(hasDetail\(row\)\)[\s\S]*?\(click\)="detail\.emit\(row\.kind\)"/);
});

test('cột «Giờ ghi» hiện đủ ngày tháng năm', () => {
  const html = read(DIR, 'parts', 'shift-activity-block.component.html');
  assert.match(html, /date: 'dd\/MM\/yyyy HH:mm'/);
  assert.doesNotMatch(read(DIR, 'parts', 'shift-activity-block.component.ts'), /spansDays|timeFormat/, 'không còn kiểu giờ rút gọn');
  assert.match(read(DIR, 'lines', 'shift-cash-lines-dialog.component.html'), /date: 'dd\/MM\/yyyy HH:mm'/);
});

test('sổ ca bám NGÀY HỆ THỐNG + giờ trong ngày (decisions #43): hộp «Chi tiết», khối hoạt động, giờ mở ca, báo cáo đều ghép qua systemAt; giờ máy thật chỉ ở chú thích', () => {
  const dialog = read(DIR, 'lines', 'shift-cash-lines-dialog.component.html');
  assert.match(dialog, /\{\{ at\(row\.dateSystem, row\.createdDate\) \| date: 'dd\/MM\/yyyy HH:mm' \}\}/, 'chi tiết: ngày hệ thống ghép giờ');
  assert.match(dialog, /\[attr\.title\]="row\.createdDate \| date: 'dd\/MM\/yyyy HH:mm'"/, 'giờ máy đầy đủ nằm ở chú thích');
  assert.doesNotMatch(dialog, /gSimpleCell="dateSystem"/, 'không còn cột «Ngày HT» tách rời: một cột ngày giờ cho cả bốn loại');
  assert.match(read(DIR, 'parts', 'shift-activity-block.component.html'), /\{\{ at\(row\.businessDate, row\.createdDate\) \| date: 'dd\/MM\/yyyy HH:mm' \}\}/, 'khối hoạt động');
  assert.match(read(DIR, 'mine', 'shift-mine.component.html'), /at\(current\.businessDate, current\.openedAt\) \| date/, 'giờ mở ca');
  const report = read(DIR, 'report', 'shift-report.component.ts');
  assert.match(report, /row\('openedAt', systemAt\(r\.shift\.businessDate, r\.shift\.openedAt\)/, 'báo cáo: giờ mở ca');
  assert.match(report, /row\('closedAt', systemAt\(r\.shift\.closedBusinessDate, r\.shift\.closedAt\)/, 'báo cáo: giờ đóng ca');
  assert.match(report, /createdText: this\.fmtDateTime\(systemAt\(m\.businessDate, m\.createdDate\)\)/, 'báo cáo: khoản nộp két / chi');
  const model = read(DIR, 'shift.model.ts');
  assert.match(model, /export interface ShiftCashLineDTO \{[\s\S]*?dateSystem\?: string \| null;/);
  assert.match(model, /openedAt: string;\s*[\s\S]{0,140}businessDate\?: string \| null;\s*closedAt: string \| null;[\s\S]{0,140}closedBusinessDate\?: string \| null;/, 'ShiftDTO có hai ngày hệ thống');
  assert.match(read(DIR, '..', 'shift-cash-movement', 'shift-cash-movement.model.ts'), /createdDate: string;\s*[\s\S]{0,140}businessDate\?: string \| null;/, 'khoản nộp két / chi có ngày hệ thống');
});

test('số phải có trong két không được cũ: ghi / huỷ khoản nạp lại phiếu; nạp lỗi thì bỏ số cũ; hộp Đóng ca tự đọc phiếu mới và nạp lại khi bị bác', () => {
  const src = read(DIR, 'mine', 'shift-mine.component.ts');
  assert.match(src, /if \(current\.status === SHIFT_STATUS\.Open\) this\.loadSheet\(\);/, 'bảng tiền nạp cùng ca');
  assert.match(src, /private afterMovement\(\): void \{\s*this\.load\(\);/);
  assert.match(src, /error: \(\) => this\.setSheet\(null, true\)/);
  assert.match(src, /if \(this\.sheet\) this\.setSheet\(null, true\);/, 'nạp ca lỗi ⇒ bỏ số cũ');
  assert.match(read(DIR, 'mine', 'shift-mine.component.html'), /<app-shift-money-block [^>]*\(retry\)="refresh\(\)"/s, '«Thử lại» của phiếu xoá cả dải cảnh báo');
  const form = read(DIR, 'close', 'shift-close-form.component.ts');
  assert.match(form, /ngOnInit\(\): void \{[\s\S]*?this\.loadSheet\(\);/, 'mở hộp ⇒ đọc phiếu mới');
  assert.match(form, /if \(kind === 'state'\) \{\s*this\.data\.onStale\?\.\(\);\s*this\.loadSheet\(\);/, 'bị bác vì số đổi ⇒ trang và hộp cùng nạp lại, giữ số đang gõ');
  assert.match(form, /error: \(\) => this\.setSheet\(null\)/, 'nạp phiếu lỗi ⇒ không đóng bằng số chưa chắc');
  assert.match(form, /if \(!sheet \|\| this\.sheetState !== 'ready'\) return this\.errorResult/, 'chưa có phiếu ⇒ không gửi lệnh');
});

test('lệnh Đóng gửi expectedCashSeen = số của phiếu đang xem; ca khớp thì không gửi lý do chênh lệch; nút trong hộp là lời xác nhận', () => {
  const src = read(DIR, 'close', 'shift-close-form.component.ts');
  assert.match(src, /buildClosePayload\(\{ \.\.\.raw, differenceReason: difference === 0 \? null : raw\.differenceReason \}, sheet\.expectedCash, ''\)/);
  assert.match(src, /sendWithIntent\(this\.intent, fingerprintOf\(draft\)/, 'lệnh đóng theo ý định (RequestId)');
  assert.match(src, /this\.data\.onClosed\(result \?\? null\)/, 'báo trang khi máy chủ nhận lệnh');
  assert.match(read(DIR, 'close', 'shift-close-form.component.html'), /overThreshold \? 'shift\.sendApproval' : 'shift\.closeShift'/, 'vượt ngưỡng ⇒ nút «Gửi duyệt»');
});

// ── (5) route, quyền, giao diện ────────────────────────────────────────────
test('route: MỘT màn shift ba tab, route cũ shift/close-requests chuyển hướng; RouterLink khớp script SSO', () => {
  const routes = read(ROUTES_FILE);
  assert.match(routes, /path: 'shift',[\s\S]*?ShiftComponent/);
  assert.match(routes, /path: 'shift\/close-requests',\s*canActivate: \[[^\n]*parseUrl\(shiftRequestsUrl\(state\.url\)\)\],\s*children: \[\]/);
  assert.doesNotMatch(routes, /ShiftCloseRequestComponent/, 'yêu cầu đóng ca là tab, không còn là màn riêng');
  assert.match(read(DIR, 'shift.component.ts'), /shiftViewOf\(query\.get\('view'\), query\.get\('shiftId'\)\)/);
  const sql = existsSync(join(REPO, 'scripts', 'sql', '2026-11-29_sso-094_shift.sql')) ? raw(REPO, 'scripts', 'sql', '2026-11-29_sso-094_shift.sql') : '';
  assert.match(sql, /N'Shift', 'THUN', N'Ca làm việc'[^\n]*N'shift'/, 'RouterLink của controller Shift phải là shift');
});

test('quyền: SHIFT_ROLE_ACTIONS = hành động ở script sso-094 = quyền của ShiftController', () => {
  const sql = raw(REPO, 'scripts', 'sql', '2026-11-29_sso-094_shift.sql');
  const sqlActions = [...sql.matchAll(/\(N'Shift', N'(\w+)'/g)].map((m) => m[1]).sort();
  const feActions = [...model.matchAll(/export const SHIFT_ROLE_ACTIONS = \[([^\]]+)\]/g)][0][1].match(/'(\w+)'/g).map((s) => s.replaceAll("'", '')).sort();
  assert.deepEqual(feActions, sqlActions);
  const ctrl = [...new Set([...controller.matchAll(/AuthorizePermission\("(\w+)"\)/g)].map((m) => m[1]))].sort();
  assert.deepEqual(ctrl, sqlActions);
});

test('giao diện: SCSS chỉ bố cục, không Excel / chọn dòng / hàng loạt / Lịch sử; báo cáo in bằng window.print', () => {
  const styles = files.filter((f) => /\.s?css$/.test(f)).map((f) => f.slice(DIR.length + 1).replaceAll('\\', '/')).sort();
  assert.deepEqual(styles, ['parts/shift-activity-block.component.scss', 'shift.component.scss'], 'chỉ các tệp bố cục: hàng đầu trang, bảng khoản cuộn (hai cột dùng .g-sidebar của lõi)');
  for (const f of styles) assert.doesNotMatch(read(DIR, ...f.split('/')), /#[0-9a-fA-F]{3,8}\b|rgba?\(|hsla?\(|\bcolor\s*:|background|font|!important|::ng-deep/, `${f}: chỉ bố cục, không màu / cỡ chữ`);
  for (const [f, src] of all) {
    assert.doesNotMatch(src, /exportExcel|importExcel|bulkAction|selection\.|basePageActions\.export/i, `${f}: không Excel / hàng loạt`);
  }
  const list = read(DIR, 'list', 'shift-list.component.ts');
  assert.doesNotMatch(list, /colCheck|selectColumn|hasSelect/);
  assert.match(read(DIR, 'report', 'shift-report.component.ts'), /window\.print\(\)/);
  assert.match(list, /canForceClose\(/);
  assert.match(read(DIR, 'close-request', 'shift-close-request.component.ts'), /canDecide\(/);
});

// ── (6) i18n ───────────────────────────────────────────────────────────────
function flat(obj, prefix = '') {
  return Object.entries(obj).flatMap(([k, v]) => (v !== null && typeof v === 'object' ? flat(v, `${prefix}${k}.`) : [`${prefix}${k}`]));
}

test('i18n: vi / en cùng khoá, đủ khoá mã dùng', () => {
  const vi = JSON.parse(raw(DIR, 'i18n', 'vi.json'));
  const en = JSON.parse(raw(DIR, 'i18n', 'en.json'));
  const viKeys = flat(vi).sort();
  assert.deepEqual(viKeys, flat(en).sort(), 'vi / en lệch khoá');
  const have = new Set(viKeys);
  const used = new Set();
  for (const [, src] of all) for (const m of src.matchAll(/['"`](shift\.[A-Za-z0-9_.-]+)['"`]/g)) used.add(m[1]);
  const missing = [...used].filter((k) => !k.endsWith('.') && !have.has(k) && ![...have].some((h) => h.startsWith(`${k}.`)));
  assert.deepEqual(missing, [], `khoá thiếu ở i18n: ${missing.join(', ')}`);
});

test('i18n: câu lỗi KHỚP máy chủ (ShiftRules)', () => {
  const vi = JSON.parse(raw(DIR, 'i18n', 'vi.json')).shift;
  const rules = raw(BE, 'Application', 'ShiftRules.cs');
  for (const text of [vi.err.openingCash, vi.err.countedCash, vi.err.newEqualsOld, vi.err.range, vi.err.threshold, vi.err.limit, vi.err.recount, vi.err.hours, vi.openDuplicate.replace('.', '')]) {
    if (text === vi.openDuplicate.replace('.', '')) continue;   // câu ERR-DUP do máy chủ trả ở CommandRequestGuard
    assert.ok(rules.includes(text), `câu «${text}» không có ở ShiftRules.cs`);
  }
});

test('Nút trên dòng: ẩn / hiện theo dòng khai bằng «show» (lõi không đọc «visible» ⇒ nút hiện ở mọi dòng)', () => {
  const list = code(raw(DIR, 'list', 'shift-list.component.ts'));
  const requests = code(raw(DIR, 'close-request', 'shift-close-request.component.ts'));
  const requestRows = code(raw(DIR, 'close-request', 'shift-close-request.component.html'));
  assert.match(list, /show: \(el: ShiftDTO\) => canForceClose\(el, this\.roleContext\.accountInfo\?\.id\)/);
  for (const [action, name] of [['approve', 'Approve'], ['reject', 'Reject']]) {
    // Duyệt / Từ chối nay là nút chữ trong ô Trạng thái: ẩn theo dòng (canDecide) VÀ theo quyền
    assert.match(requestRows, new RegExp(`@if \\(may${name}\\(element\\)\\) \\{ <g-button[^>]*decide\\(element, '${action}'\\)`), `nút ${action} phải ẩn theo dòng`);
    assert.match(requests, new RegExp(`may${name}\\(row: ShiftCloseRequestDTO\\): boolean \\{ return canDecide\\(row\\) && this\\.hasRole\\(this\\.roleKey\\.${name}\\); \\}`));
  }
  assert.match(requests, /if \(!row \|\| !\(kind === 'approve' \? this\.mayApprove\(row\) : this\.mayReject\(row\)\)\) return;/, 'lệnh cũng kiểm lại');
  assert.doesNotMatch(list + requests, /\bvisible:|\} as any\),/, 'không khai khoá lạ rồi che bằng as any');
});

// ── (7) trang gộp ba tab (decisions Shift #32) ─────────────────────────────
test('ba tab: «Chờ duyệt (n)» chỉ khi có quyền Index và đếm bằng chính API tìm yêu cầu; «Ca của tôi» giữ sống khi chuyển tab', () => {
  const shell = read(DIR, 'shift.component.ts');
  assert.match(shell, /return this\.hasRole\(this\.roleKey\.Index\) \? \['mine', 'list', 'requests'\] : \['mine'\];/);
  assert.match(shell, /if \(!this\.hasRole\(this\.roleKey\.Index\)\) return;\s*this\.countSubscription\?\.unsubscribe\(\);/, 'không quyền thì không gọi');
  assert.match(shell, /searchCloseRequests\(\{ status: SHIFT_REQUEST_STATUS\.Pending, pageIndex: 1, pageSize: 1 \}\)/);
  const page = read(DIR, 'shift.component.html');
  assert.match(page, /<div \[hidden\]="view !== 'mine'">\s*<app-shift-mine /, 'chuyển tab không huỷ số đã đếm / ô đang gõ');
  assert.match(page, /<app-shift-list class="g-fill" \/>/);
  assert.match(page, /<app-shift-close-request class="g-fill" /);
});

test('hai lưới lấp khung (L9): [host] của lớp nền trong khối g-fill', () => {
  for (const rel of ['list/shift-list.component.html', 'close-request/shift-close-request.component.html']) {
    const text = read(DIR, ...rel.split('/'));
    assert.match(text, /<div class="tParentLoading g-fill">\s*<g-table-template \[host\]="this"/, rel);
    assert.match(text, /<g-table-footer \[host\]="this">/, rel);
  }
});

test('«Ca của tôi» làm tại chỗ và dùng lại hộp / API của ShiftCashMovement; không còn hộp «Mở ca» / «Ca của tôi»', () => {
  const mine = read(DIR, 'mine', 'shift-mine.component.ts');
  assert.match(mine, /ShiftCashMovementAddFormComponent/);
  assert.match(mine, /ShiftCashMovementNoteDialogComponent/);
  assert.match(mine, /providers: \[ShiftService, ShiftCashMovementService\]/);
  assert.doesNotMatch(mine, /MatDialogRef|MAT_DIALOG_DATA/, 'không phải hộp thoại');
  assert.equal(existsSync(join(DIR, 'open')), false);
});

test('hai danh sách bám NGÀY HỆ THỐNG (decisions #44): cột giờ ghép systemAt, khoảng lọc mặc định kết thúc ở Ngày HT', () => {
  const list = read(DIR, 'list', 'shift-list.component.ts');
  assert.match(list, /inject\(HotelSystemDateService, \{ optional: true \}\)/, 'Ngày HT của thanh trên cùng');
  assert.match(list, /defaultDateRange\(systemDayToDate\(this\.systemDate\?\.value\(\)\?\.day\) \?\? new Date\(\)\)/, 'hôm nay = Ngày HT, chưa nạp ⇒ ngày máy');
  const html = read(DIR, 'list', 'shift-list.component.html');
  assert.match(html, /@case \('openedAt'\)[\s\S]*?at\(element\.businessDate, element\.openedAt\) \| date: 'dd\/MM\/yyyy HH:mm'/, 'cột Mở ca');
  assert.match(html, /@case \('closedAt'\)[\s\S]*?at\(element\.closedBusinessDate, element\.closedAt\) \| date: 'dd\/MM\/yyyy HH:mm'/, 'cột Đóng ca');
  assert.match(html, /\[attr\.title\]="element\.openedAt \| date: 'dd\/MM\/yyyy HH:mm'"/, 'giờ máy thật ở chú thích');
  for (const file of ['shift-cash-movement.component.html', 'pending/shift-cash-movement-pending.component.html']) {
    assert.match(read(DIR, '..', 'shift-cash-movement', file), /@case \('createdDate'\)[\s\S]*?at\(element\.businessDate, element\.createdDate\) \| date: 'dd\/MM\/yyyy HH:mm'/, file);
  }
});

test('phiếu chờ duyệt + lịch sử sửa tiền đầu ca + quyết định / huỷ khoản bám NGÀY HỆ THỐNG (decisions #45)', () => {
  const requests = read(DIR, 'close-request', 'shift-close-request.component.html');
  assert.match(requests, /@case \('createdDate'\)[\s\S]*?at\(element\.businessDate, element\.createdDate\) \| date: 'dd\/MM\/yyyy HH:mm'/, 'cột Giờ gửi');
  assert.match(requests, /@case \('openedAt'\)[\s\S]*?at\(element\.openedBusinessDate, element\.openedAt\) \| date: 'dd\/MM\/yyyy HH:mm'/, 'cột Giờ mở');
  assert.match(requests, /\[attr\.title\]="element\.createdDate \| date: 'dd\/MM\/yyyy HH:mm'"/, 'giờ máy thật ở chú thích');
  assert.match(read(DIR, 'close-request', 'shift-close-request.component.ts'), /readonly at = systemAt;/);
  const detail = read(DIR, 'close-request', 'shift-close-request-detail.component.ts');
  assert.match(detail, /row\('createdDate', systemAt\(dto\.businessDate, dto\.createdDate\)/);
  assert.match(detail, /row\('openedAt', systemAt\(dto\.openedBusinessDate, dto\.openedAt\)/);
  assert.match(detail, /row\('updatedDate', systemAt\(dto\.decidedBusinessDate, dto\.updatedDate\)/);
  assert.match(read(DIR, 'parts', 'shift-pending-block.component.html'), /at\(current\(\)\.requestBusinessDate, current\(\)\.requestCreatedDate\) \| date: 'dd\/MM\/yyyy HH:mm'/, 'khối «Chờ duyệt» của Ca của tôi');
  const report = read(DIR, 'report', 'shift-report.component.ts');
  assert.match(report, /systemAt\(r\.firstCountedBusinessDate, r\.firstCountedAt\)/, 'đếm lần đầu');
  assert.match(report, /fmtDateTime\(systemAt\(e\.businessDate, e\.createdDate\)\)/, 'lịch sử sửa tiền đầu ca');
  const movement = read(DIR, '..', 'shift-cash-movement', 'detail', 'shift-cash-movement-detail.component.ts');
  assert.match(movement, /row\('decidedAt', systemAt\(dto\.decidedBusinessDate, dto\.decidedAt\)/);
  assert.match(movement, /row\('updatedDate', systemAt\(dto\.voidedBusinessDate, dto\.updatedDate\)/);
});

test('«Tất cả ca» nạp lại trang: Ngày HT tải xong sau lượt đầu ⇒ đặt lại khoảng ngày mặc định (chỉ khi người dùng chưa lọc gì, không mở sâu)', () => {
  const list = read(DIR, 'list', 'shift-list.component.ts');
  assert.match(list, /effect\(\(\) => \{\s*if \(this\.systemDate\?\.value\(\)\?\.day\) untracked\(\(\) => this\.realignDefaultWindow\(\)\);\s*\}\);/, 'effect đọc Ngày HT');
  assert.match(list, /private realignDefaultWindow\(\): void \{\s*const applied = this\.appliedTimeWindow;\s*if \(!applied\) return;/, 'mở sâu (`id`) không có cửa sổ mặc định ⇒ không đụng');
  assert.match(list, /const FRAME_ONLY_PARAMS = new Set\(\[[^\]]*'filterMeta'[^\]]*'view'\]\);/, 'tham số khung của lõi (filterMeta…) không tính là bộ lọc của người dùng');
  assert.match(list, /const userFilter = Object\.entries\(p\)\.some\(\(\[key, value\]\) => !FRAME_ONLY_PARAMS\.has\(key\) && !\(key in applied\)/, 'đã lọc (chip / ô / nâng cao) thì giữ');
  assert.doesNotMatch(list, /DBG|console\./, 'không để dòng gỡ lỗi');
  assert.match(list, /Object\.entries\(applied\)\.some\(\(\[key, value\]\) => p\[key\] !== value\)\) return;/, 'người dùng đã đổi khoảng ngày thì giữ');
  assert.match(list, /range\.from === applied\['openedAtFrom'\] && range\.to === applied\['openedAtTo'\]\) return;\s*this\.setDefaultFind\(\);/, 'khoảng không đổi thì không tải lại');
});

test('cột ngày hệ thống đợt 2: model FE có đủ trường BE trả (đúng tên camelCase của DTO)', () => {
  const model = read(DIR, 'shift.model.ts');
  for (const field of ['requestBusinessDate', 'firstCountedBusinessDate', 'openedBusinessDate', 'decidedBusinessDate']) assert.match(model, new RegExp(`\\b${field}\\?:`), field);
  assert.match(model, /export interface ShiftOpeningEditDTO \{[^}]*businessDate\?:/, 'lần sửa tiền đầu ca');
  assert.match(model, /export interface ShiftCloseRequestDTO \{[^}]*businessDate\?:/, 'yêu cầu đóng ca');
  const movement = read(DIR, '..', 'shift-cash-movement', 'shift-cash-movement.model.ts');
  for (const field of ['decidedBusinessDate', 'voidedBusinessDate']) assert.match(movement, new RegExp(`\\b${field}\\?:`), field);
  const dto = raw(BE, 'Application', 'DTO', 'ShiftCloseRequestDTO.cs') + raw(BE, 'Application', 'DTO', 'ShiftOpeningEditDTO.cs') + raw(BE, 'Application', 'DTO', 'ShiftCashMovementItemDTO.cs')
    + raw(BE, 'Application', 'DTO', 'ShiftCurrentDTO.cs') + raw(BE, 'Application', 'DTO', 'ShiftReportDTO.cs');
  for (const field of ['RequestBusinessDate', 'FirstCountedBusinessDate', 'OpenedBusinessDate', 'DecidedBusinessDate', 'VoidedBusinessDate', 'BusinessDate']) assert.match(dto, new RegExp(`\\b${field}\\b`), field);
});

test('CF-24 «ca người khác kéo qua đóng ngày» đã bỏ (decisions #47): không còn ở hộp Tham số ca, lệnh Lưu, DTO, nhật ký; Đóng ngày luôn chặn khi còn ca đang mở', () => {
  for (const [file, content] of all) assert.doesNotMatch(content, /allowOtherShiftCarryOver/i, 'FE còn nhắc CF-24: ' + file);
  const be = [['Application', 'Command', 'SaveShiftSettingCommand.cs'], ['Application', 'DTO', 'ShiftSettingDTO.cs'], ['Application', 'ShiftChangeLog.cs'], ['Application', 'ShiftService.Setting.cs']]
    .map((p) => read(BE, ...p)).join('\n');
  assert.doesNotMatch(be, /AllowOtherShiftCarryOver/, 'BE còn đọc / ghi CF-24 (chỉ cột của thực thể được giữ lại)');
  const na08 = read(BE, 'Application', 'ShiftOpenNightAuditCheck.cs');
  const na14 = read(BE, 'Application', 'ShiftOwnOpenNightAuditCheck.cs');
  for (const check of [na08, na14]) {
    assert.match(check, /NightAuditIssueLevel\.Block/, 'còn ca đang mở ⇒ Chặn');
    assert.doesNotMatch(check, /NightAuditIssueLevel\.Warning/, 'không còn mức Cảnh báo kéo qua ngày mới');
  }
  // decisions #48: mã vướng NA-14 đổi cho khớp nghĩa — không còn mã «24H», hằng số + lớp đổi tên theo
  const rules = read(BE, 'Application', 'ShiftDayCutRules.cs');
  assert.match(rules, /const string OwnOpen = "CA_CUA_MINH_CON_MO";/, 'mã vướng NA-14 mới');
  assert.doesNotMatch(rules, /const string OwnOverdue\b/, 'hằng số cũ đã bỏ');
  assert.match(na14, /public sealed class ShiftOwnOpenNightAuditCheck\b/, 'lớp NA-14 đã đổi tên');
  assert.doesNotMatch(read(BE, 'PmsModule.cs'), /ShiftOwnOverdueNightAuditCheck/, 'đăng ký DI dùng tên lớp mới');
});
