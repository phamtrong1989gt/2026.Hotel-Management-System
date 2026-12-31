// =============================================================================
// shift-wiring.test.mjs — canh phần KHÔNG chạy được trong node thuần của module Ca làm việc (#26): NỐI DÂY giữa component / mẫu HTML / service / route / i18n / BE / script SSO và hàm thuần.
//   (1) service: đúng baseUrl, MỌI đường dẫn có thật ở ShiftController (api.yaml), lệnh ghi qua mutation pipe, KHÔNG create / edit / delete / export của khung;
//   (2) tham số lọc (lessons #23): khoá `param` của cột / ô lọc đối chiếu thuộc tính của Command BE (OpenedAtFrom / To, Status, Id, ShiftId);
//   (3) thân lệnh: tên trường FE ⊆ thuộc tính Command BE và PHỦ HẾT thuộc tính (client bỏ trường không đổi cờ — lessons #13);
//   (4) mọi lệnh ghi đi qua `sendWithIntent` (RequestIntent — lessons #22), không tự sinh mã; dừng sau await bằng `mustStop` (lessons #25);
//   (5) MỘT route `shift`: trang «Ca của tôi» + hai hộp «Tra cứu ca» / «Chờ duyệt» (route cũ `shift/close-requests` chuyển hướng); quyền ở model = tám + Edit của script sso-094; SCSS chỉ bố cục, không Excel / chọn dòng / hàng loạt;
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
/** Thân một phương thức / getter của lớp: từ chữ ký đến dấu `}` đầu tiên cùng lề 2 khoảng trắng. */
function method(text, signature) {
  const start = text.indexOf(signature);
  assert.ok(start >= 0, `không thấy ${signature}`);
  const end = text.indexOf('\n  }', start);
  return text.slice(start, end + 4);
}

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
  assert.equal(routes.length, 24, 'ShiftController phải đúng 24 endpoint (api.yaml)');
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
  for (const k of ['closedAtFrom', 'closedAtTo', 'closeKind']) assert.ok(shift.map(camel).includes(k), `ShiftSearchPagedCommand thiếu ${k}`);
  const list = read(DIR, 'list', 'shift-list.component.ts');
  // Ô lọc cột do LÕI vẽ theo col.find (decisions #54) — không màn nào tự viết hàng lọc.
  for (const rel of ['list/shift-list', 'close-request/shift-close-request']) {
    const src = read(DIR, ...`${rel}.component.ts`.split('/'));
    assert.doesNotMatch(read(DIR, ...`${rel}.component.html`.split('/')), /findTpl|headerFind|g-cell-find/, `${rel}: không tự vẽ hàng lọc`);
    assert.doesNotMatch(src, /setFindValue|findKey\(|runSearch/, `${rel}: không tự viết luồng ô lọc`);
    assert.doesNotMatch(src, /findSelectApi/, `${rel}: ô chọn người dùng nạp sẵn (ô gọi API mở ra rỗng)`);
    assert.match(src, /items: \(\) => this\.userOptions, param: 'userId'/, `${rel}: ô lọc người dùng`);
    assert.match(src, /userFilterOptions\(this\.responseAdapter\.mutation\(res\)\.ok \? this\.responseAdapter\.payload<MinUserRef\[\]>\(res\) : null\)/, `${rel}: nạp từ SearchUsers`);
    for (const money of ['openingCash', 'expectedCash', 'countedCash', 'difference', 'thresholdAtRequest', 'recountCount']) {
      assert.doesNotMatch(src, new RegExp(`col\\('${money}', \\{[^\\n]*find:`), `${rel}: không lọc theo ${money} (đếm mù)`);
    }
  }
  assert.match(list, /col\('id', \{[^}]*find: findNumber\(\{ placeholder: 'shift\.find\.id' \}\)/, 'ô lọc Mã ca = ô số, khoá `id` của lệnh tìm, có chữ gợi ý');
  assert.match(list, /col\('status', \{[^\n]*find: \{ type: 'select', items: \(\) => this\.statusOptions, param: 'status' \}/, 'ô chọn trạng thái dùng cùng tham số với hàng chip');
  assert.match(list, /initStatusChips\(\{ param: 'status', order: CHIP_ORDER, multi: false \}/, 'hàng chip của lõi, tham số status, chọn MỘT');
  for (const name of ['openedAt', 'closedAt']) {
    assert.match(list, new RegExp(`col\\('${name}', \\{ width: '210px'[^\\n]*findDateRange\\(\\), param: '${name}' \\}`), `cột ${name}: ô hai ô «Từ ngày – Đến ngày» của lõi (→ ${name}From / ${name}To)`);
  }
  assert.match(list, /col\('closeKind', \{[^\n]*items: \(\) => this\.closeKindOptions, param: 'closeKind'/, 'ô chọn Loại đóng');
  assert.doesNotMatch(read(DIR, 'list', 'shift-list.component.html'), /oneShiftId/, 'không còn dòng «Đang xem ca #…» phía trên bảng (decisions #51)');
  assert.match(list, /this\.service\.count\(this\.apiParams\(p\)\)/, 'số trên chip đếm cùng bộ lọc với lưới, không gửi tham số chỉ dùng ở FE');
  assert.match(list, /defaultTimeWindow: DefaultTimeWindow = \{ from: 'openedAtFrom', to: 'openedAtTo', days: 6, skipIfParams: \['id'\] \}/, 'mặc định 6 ngày trước → hôm nay; mở một ca thì bỏ khoảng ngày');
  assert.match(list, /const shiftId = shiftIdOf\(this\.initialShiftId\(\)\);\s*if \(shiftId !== null\) \(this\.params as unknown as Record<string, unknown>\)\['id'\] = shiftId;\s*super\.ngOnInit\(\);/, '?shiftId= (FixLink Đóng ngày) → lọc theo Id của một ca');
  assert.match(list, /filter\(\(\[, value\]\) => value !== null && value !== undefined && value !== ''\)/, 'ô lọc bỏ trống / «Tất cả» ⇒ không gửi (`id` rỗng máy chủ hiểu là «một ca»)');
  assert.match(list, /if \(shiftIdOf\(rest\['id'\]\) === null\) delete rest\['id'\];/, 'ô Mã ca chỉ gửi số nguyên dương trong tầm int (cả lưới lẫn số trên chip)');
  assert.match(list, /override searchPage\(\): void \{\s*this\.restoreWindowAfterOneShift\(\);/, 'vào bằng một ca rồi xoá ô Mã ca ⇒ đặt lại khoảng ngày mặc định');
  assert.match(list, /if \(this\.oneShift && !one && !p\['openedAtFrom'\] && !p\['openedAtTo'\]\) \{\s*this\.applyDefaultTimeWindow\(\);\s*this\.closedFiltered = false;[^\n]*\s*\}\s*this\.oneShift = one;/);
  assert.match(list, /this\.closedFiltered = syncOpenedWindow\(this\.params as unknown as Record<string, unknown>, this\.appliedTimeWindow, this\.closedFiltered\);/, 'lọc Giờ đóng không bị khoảng Giờ mở mặc định cắt');
  assert.match(read(DIR, 'lines', 'shift-cash-lines-dialog.component.ts'), /afterClosed\(\)\.subscribe\(\(\) => \{\s*this\.run\(this\.query, false\);\s*this\.refreshSheet\(\);\s*\}\);/, 'đóng hộp đơn đọc lại cả phiếu');
  assert.match(read(DIR, 'mine', 'shift-mine.component.ts'), /this\.hotel = this\.roleContext\.currentDepartment;\s*this\.cancelLines\?\.\(\);[^\n]*\s*this\.openingLines = false;/, 'đổi khách sạn huỷ hộp Chi tiết đang chờ');
  assert.match(list, /if \(shiftIdOf\(\(this\.params as unknown as Record<string, unknown>\)\['id'\]\) !== null\) \{\s*this\.appliedTimeWindow = null;\s*return;/, 'đang xem đúng một ca thì không đặt khoảng ngày');
  const requests = beProps('ShiftCloseRequestSearchPagedCommand.cs').map(camel);
  for (const k of ['status', 'shiftId', 'userId', 'createdDateFrom', 'createdDateTo']) assert.ok(requests.includes(k), `ShiftCloseRequestSearchPagedCommand thiếu ${k}`);
  const requestList = read(DIR, 'close-request', 'shift-close-request.component.ts');
  assert.match(requestList, /col\('shiftId', \{[^}]*find: findNumber\(\{ placeholder: 'shift\.find\.id' \}\)/, 'ô lọc Mã ca dùng khoá shiftId của cột');
  assert.match(requestList, /col\('createdDate', \{[^\n]*width: '210px'[^\n]*findDateRange\(\), param: 'createdDate' \}/, 'ô khoảng ngày gửi = hai ô của lõi');
  assert.match(requestList, /if \(shiftIdOf\(rest\['shiftId'\]\) === null\) delete rest\['shiftId'\];/, 'mã ca không hợp lệ ⇒ không lọc');
  assert.match(requestList, /\['status'\] = SHIFT_REQUEST_STATUS\.Pending/, 'mặc định Chờ duyệt (R-10-03-17)');
  assert.doesNotMatch(requestList, /ALL_STATUSES/, 'mục «Tất cả» do lõi thêm — không khai thêm một mục trùng');
  assert.match(requestList, /EXTRA_FILTERS\.some\(/, 'lọc theo chủ ca / ngày gửi cũng tính là «đang lọc»');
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
  assert.match(mine, /showLines\(kind: ShiftLineKind\): void \{\s*if \(this\.isPending \|\| !this\.hasRole\(this\.roleKey\.Close\) \|\| this\.openingLines\) return;\s*this\.cancelLines = openShiftCashLines\(/, 'chi tiết khoản cần quyền Đóng; bấm đúp không mở hai hộp');
  const page = read(DIR, 'mine', 'shift-mine.component.html');
  assert.doesNotMatch(page, /app-shift-close-block|closePanelOpen/, 'không còn khối đóng ca trên trang — đã chuyển vào hộp');
  assert.match(page, /<app-shift-money-block [^>]*\[sheet\]="sheet" \[sheetExpected\]="!isPending && hasRole\(roleKey\.Close\)"/s, 'bảng tiền luôn hiện; chỉ người có quyền Đóng, ca đang mở mới được đọc phiếu');
  assert.match(page, /\(detail\)="showLines\(\$event\)"/, 'bấm số của một khoản ⇒ hộp chi tiết');
  assert.match(page, /@else if \(hasRole\(roleKey\.Close\)\) \{[\s\S]{0,900}<g-button size="lg" fullWidth icon="lock" \(click\)="closeShift\(\)"/, 'nút «Đóng ca» to hết ngang, nằm trong khối có mô tả, mở hộp');
  for (const part of ['shift-activity-block', 'shift-pending-block', 'shift-open-block']) {
    assert.doesNotMatch(read(DIR, 'parts', `${part}.component.html`), /expectedCash|differenceThreshold|\.difference\b/, `${part}: không có số két`);
  }
});

test('hộp «Chi tiết» (decisions #52): chỉ đọc qua cashLines, lượt mới thay lượt cũ, nạp trang đầu trước khi mở; đổi khách sạn thì đóng', () => {
  const dialog = read(DIR, 'lines', 'shift-cash-lines-dialog.component.ts');
  assert.match(dialog, /this\.loadSubscription\?\.unsubscribe\(\);\s*this\.query = query;/, 'lượt gọi mới bỏ lượt cũ');
  assert.match(dialog, /takeReady\(this\.data, \(\) => this\.service\.cashLines\(query\)\)/);
  assert.match(dialog, /openWhenReady\(service\.cashLines\(defaultLineQuery\(data\.kind\)\)/, 'trang đầu xin trước khi mở hộp');
  assert.match(dialog, /panelClass: \['dialog-2xl'\]/);
  assert.match(dialog, /change\.kind === 'account' && !sameHotel\(this\.openedHotel, this\.roleContext\.currentDepartment\)\) this\.close\(\)/, 'đổi khách sạn ⇒ đóng hộp, không giữ số khách sạn cũ');
  assert.match(dialog, /if \(linesDifferFromSheet\(this\.sheet, query\.kind, page\)\) this\.refreshSheet\(\);/, 'trang lệch phiếu ⇒ đọc lại phiếu');
  assert.match(dialog, /private refreshSheet\(\): void \{\s*this\.data\.onStale\?\.\(\);/, 'và báo nơi mở');
  assert.match(dialog, /if \(!line\.reservationId \|\| !this\.canOpenOrder\) return;/, 'mở đơn cần quyền Reservation/Detail');
  assert.match(dialog, /roleKeyOf\(this\.roleContext, 'Reservation', 'Detail'\);\s*return !!key && this\.hasRole\(key\);/);
  assert.doesNotMatch(dialog, /closeShift|editOpening|service\.(approve|reject|forceClose)/, 'hộp chỉ đọc');
  assert.match(read(DIR, 'shift.service.ts'), /'\/GetCashLines', this\.appCommon\.getHeaders\(lineQueryParams\(query\)\)/);
});

test('bảng phép tính dùng chung: chỉ bốn khoản có dòng mới bấm được (tiền đầu ca và số phải có thì không); hai nơi dùng cùng mở hộp Chi tiết', () => {
  const ladder = read(DIR, 'parts', 'shift-calc-ladder.component.ts');
  assert.match(ladder, /hasDetail\(row: ShiftCalcRow\): boolean \{ return row\.kind !== undefined && \(row\.count \?\? row\.amount\) > 0; \}/);
  for (const kind of ['Receipt', 'Refund', 'Drop', 'Payout']) assert.match(ladder, new RegExp(`kind: SHIFT_LINE_KIND\\.${kind}`), `dòng ${kind} có chi tiết`);
  assert.match(ladder, /label: 'shift\.diff\.openingCash', sign: '', amount: s\.openingCash \}/, 'tiền đầu ca không có kind');
  assert.match(ladder, /open\(row: ShiftCalcRow\): void \{\s*if \(this\.hasDetail\(row\)\) this\.detail\.emit\(row\.kind!\);/);
  assert.match(read(DIR, 'parts', 'shift-calc-ladder.component.html'), /rowClickable[\s\S]*\(rowClick\)="open\(\$event\.row\)"/);
  assert.match(read(DIR, 'parts', 'shift-money-block.component.html'), /<app-shift-calc-ladder \[openingCash\]="openingCash\(\)" \[sheet\]="sheet\(\)" \(detail\)="detail\.emit\(\$event\)" \/>/);
  assert.match(read(DIR, 'parts', 'shift-close-body.component.html'), /<app-shift-calc-ladder [^>]*\(detail\)="detail\.emit\(\$event\)"/);
  assert.match(read(DIR, 'close', 'shift-close-form.component.html'), /<app-shift-close-body [\s\S]*?\(detail\)="openLines\(\$event\)"/);
  const form = read(DIR, 'close', 'shift-close-form.component.ts');
  assert.match(form, /openLines\(kind: ShiftLineKind\): void \{\s*if \(this\.openingLines\) return;\s*this\.cancelLines = openShiftCashLines\(/);
  assert.match(form, /onStale: \(\) => \{ this\.loadSheet\(\); this\.data\.onStale\?\.\(\); \}/, 'số đổi ⇒ hộp Đóng ca và trang cùng đọc lại');
});

test('bảng «Chi tiết»: lọc theo cột / sắp / phân trang gửi máy chủ bằng đúng tên tham số; tick đối chiếu chỉ giữ trên màn', () => {
  const view = read(DIR, 'parts', 'shift-cash-lines-view.component.ts');
  const own = beProps('ShiftCashLinesCommand.cs').map(camel);
  for (const name of ['kind', 'who', 'content', 'ref', 'amount']) {
    assert.ok(own.includes(name), `ShiftCashLinesCommand thiếu ${name}`);
    if (name !== 'kind') assert.match(view, new RegExp(`key: '${name}',[^\\n]*find: find(Text|Number)`), `cột ${name} có ô lọc cùng tên`);
  }
  assert.doesNotMatch(view, /HttpClient|ShiftService|localStorage|sessionStorage/, 'thân bảng thuần Input / Output; tick không lưu');
  assert.match(read(DIR, 'parts', 'shift-cash-lines-view.component.html'), /stickyHeader fillHeight/, 'đầu bảng + hàng lọc dính, cuộn trong khung bảng');
  assert.match(read(DIR, 'parts', 'shift-cash-lines-view.component.html'), /@if \(canOpenOrder\(\)\)/, 'không quyền xem đơn thì mã đơn chỉ là chữ');
});

test('cột «Giờ ghi» hiện đủ ngày tháng năm', () => {
  const html = read(DIR, 'parts', 'shift-activity-block.component.html');
  // khối «Trong ca» (cột hẹp): giờ dòng trên, ngày đủ năm dòng dưới; chú thích ghép cả hai
  assert.match(html, /when \| date: 'HH:mm'/);
  assert.match(html, /when \| date: 'dd\/MM\/yyyy' \}\}/);
  assert.match(html, /\[attr\.title\]="when \| date: 'dd\/MM\/yyyy HH:mm'"/);
  assert.doesNotMatch(read(DIR, 'parts', 'shift-activity-block.component.ts'), /spansDays|timeFormat/, 'không còn kiểu giờ rút gọn');
  assert.match(read(DIR, 'parts', 'shift-cash-lines-view.component.html'), /date: 'dd\/MM\/yyyy HH:mm'/);
});

test('sổ ca bám NGÀY HỆ THỐNG + giờ trong ngày (decisions #43): hộp «Chi tiết», khối hoạt động, báo cáo đều ghép qua systemAt; giờ máy thật chỉ ở chú thích', () => {
  const dialog = read(DIR, 'parts', 'shift-cash-lines-view.component.html');
  assert.match(dialog, /\{\{ at\(row\.dateSystem, row\.createdDate\) \| date: 'dd\/MM\/yyyy HH:mm' \}\}/, 'chi tiết: ngày hệ thống ghép giờ');
  assert.match(dialog, /\[attr\.title\]="row\.createdDate \| date: 'dd\/MM\/yyyy HH:mm'"/, 'giờ máy đầy đủ nằm ở chú thích');
  assert.doesNotMatch(dialog, /gSimpleCell="dateSystem"/, 'không còn cột «Ngày HT» tách rời: một cột ngày giờ cho cả bốn loại');
  assert.match(read(DIR, 'parts', 'shift-activity-block.component.html'), /@let when = at\(row\.businessDate, row\.createdDate\);/, 'khối hoạt động');
  // Riêng dòng «Mở từ …» của Ca của tôi: giờ THẬT, vì «Đã mở n giờ» đứng cạnh tính theo giờ thật; ngày hệ thống ghi riêng khi khác (dev 2026-12-31)
  const mine = read(DIR, 'mine', 'shift-mine.component.html');
  assert.match(mine, /'shift\.openedSince' \| translate: \{ at: \(current\.openedAt \| date: 'HH:mm dd\/MM\/yyyy'\) \}/, 'giờ mở ca');
  assert.match(mine, /@if \(otherSystemDay\(current\.businessDate, current\.openedAt\); as day\) \{[\s\S]*?'shift\.systemDay' \| translate: \{ date: \(day \| date: 'dd\/MM\/yyyy'\) \}/, 'ngày hệ thống ghi riêng');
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
  assert.match(read(DIR, 'close', 'shift-close-form.component.html'), /overThreshold \? 'shift\.sendApproval' : 'shift\.confirmClose'/, 'vượt ngưỡng ⇒ nút «Gửi duyệt»');
});

// ── (5) route, quyền, giao diện ────────────────────────────────────────────
test('route: MỘT màn shift, route cũ shift/close-requests chuyển hướng; RouterLink khớp script SSO', () => {
  const routes = read(ROUTES_FILE);
  assert.match(routes, /path: 'shift',[\s\S]*?ShiftComponent/);
  assert.match(routes, /path: 'shift\/close-requests',\s*canActivate: \[[^\n]*parseUrl\(shiftRequestsUrl\(state\.url\)\)\],\s*children: \[\]/);
  assert.doesNotMatch(routes, /ShiftCloseRequestComponent/, 'yêu cầu đóng ca là hộp của trang Ca làm việc, không còn là màn riêng');
  assert.match(read(DIR, 'shift.component.ts'), /\.subscribe\(\(query\) => this\.openFromAddress\(query\.get\('view'\), query\.get\('shiftId'\)\)\);/);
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

test('giao diện: SCSS chỉ bố cục, không Excel / chọn dòng / hàng loạt / Lịch sử; báo cáo in bằng PDF máy chủ dựng', () => {
  const styles = files.filter((f) => /\.s?css$/.test(f)).map((f) => f.slice(DIR.length + 1).replaceAll('\\', '/')).sort();
  assert.deepEqual(styles, [
    'mine/shift-mine.component.scss', 'parts/shift-activity-block.component.scss', 'parts/shift-calc-ladder.component.scss', 'parts/shift-cash-lines-view.component.scss', 'parts/shift-close-body.component.scss',
  ], 'chỉ các tệp bố cục: bảng khoản cuộn, cột phải rộng hơn của «Ca của tôi», bảng phép tính, bảng «Chi tiết» (decisions #52)');
  for (const f of styles) assert.doesNotMatch(read(DIR, ...f.split('/')), /#[0-9a-fA-F]{3,8}\b|rgba?\(|hsla?\(|\bcolor\s*:|background|font|!important|::ng-deep/, `${f}: chỉ bố cục, không màu / cỡ chữ`);
  for (const [f, src] of all) {
    assert.doesNotMatch(src, /exportExcel|importExcel|bulkAction|basePageActions\.export/i, `${f}: không Excel / hàng loạt`);
    // Tick «đã đối chiếu» của hộp «Chi tiết» (decisions #52) là chỗ DUY NHẤT được chọn dòng: chỉ đếm trên màn, không thao tác hàng loạt.
    if (!f.replaceAll('\\', '/').includes('parts/shift-cash-lines-view')) assert.doesNotMatch(src, /selection\./i, `${f}: không chọn dòng`);
  }
  const list = read(DIR, 'list', 'shift-list.component.ts');
  assert.doesNotMatch(list, /colCheck|selectColumn|hasSelect/);
  const printing = read(DIR, 'report', 'shift-report.component.ts');
  assert.match(printing, /this\.service\.reportPdf\(this\.data\.dto\.id, this\.withAppendix && this\.appendixAllowed\)/, 'phụ lục chỉ xin khi số không bị ẩn');
  assert.match(printing, /printReportPdf\(file\)/);
  assert.doesNotMatch(printing, /window\.print/);
  assert.match(read(DIR, 'shift.service.ts'), /this\.url \+ '\/ReportPdf'/);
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

// ── (7) trang «Ca làm việc» + hai hộp danh sách (decisions Shift #53) ──────
test('trang: nội dung = «Ca của tôi», đầu trang có nút «Tra cứu ca» / «Chờ duyệt (n)» / «Tham số ca» theo quyền Index, không còn tab', () => {
  const page = read(DIR, 'shift.component.html');
  assert.match(page, /<g-header \[icon\]="'schedule'" \[title\]="'shift\.title' \| translate" \[actions\]="pageActions" \[roleCheck\]="roleCheck" \/>\s*<app-shift-mine \(changed\)="loadCounts\(\)" \(viewUnclosed\)="openLookup\('list'\)" \(currentChecked\)="onCurrentChecked\(\$event\)" \/>/);
  assert.doesNotMatch(page, /g-tabs|app-shift-list|app-shift-close-request/, 'danh sách chỉ nằm trong hộp');
  const shell = read(DIR, 'shift.component.ts');
  assert.doesNotMatch(shell, /GTabsComponent|styleUrl/);
  assert.match(shell, /const open = \{ role: this\.roleKey\.Index, out: true \};/, 'quyền hiện nút = quyền hiện tab cũ (Index)');
  for (const action of [/pageBtn\('manage_search', this\.translate\.instant\('shift\.lookupButton'\), \(\) => this\.openLookup\('list'\)/, /count > 0 \? 'shift\.requestsButtonCount' : 'shift\.requestsButton', \{ count \}\), \(\) => this\.openLookup\('requests'\)/, /pageBtn\('tune', this\.translate\.instant\('shift\.settingButton'\)/]) assert.match(shell, action);
  assert.match(shell, /openLookup\([^)]*\): void \{\s*if \(!this\.hasRole\(this\.roleKey\.Index\)\) return;/, 'liên kết sâu cũng kiểm quyền');
  assert.match(shell, /if \(!this\.hasRole\(this\.roleKey\.Index\)\) return;\s*this\.countSubscription\?\.unsubscribe\(\);/, 'không quyền thì không gọi');
  assert.match(shell, /searchCloseRequests\(\{ status: SHIFT_REQUEST_STATUS\.Pending, pageIndex: 1, pageSize: 1 \}\)/);
  // A-181: «Chi chờ xác nhận (n)» chỉ hiện khi có khoản chờ, theo quyền xem của module Nộp quỹ / chi
  assert.match(shell, /\.\.\.\(this\.payoutCount > 0 \? \[pageBtn\('pending_actions', this\.translate\.instant\('shift\.payoutsButton', \{ count: this\.payoutCount \}\), \(\) => this\.openPayouts\(\), \{ role: this\.cashRole\['Index'\]/);
  assert.match(shell, /if \(!this\.hasRole\(this\.cashRole\['Index'\]\)\) return;\s*this\.payoutSubscription\?\.unsubscribe\(\);/, 'không quyền thì không gọi');
  assert.match(shell, /openPayouts\(\): void \{\s*if \(!this\.hasRole\(this\.cashRole\['Index'\]\) \|\| this\.payouts\) return;/, 'liên kết sâu cũng kiểm quyền, không mở chồng');
});

test('hộp danh sách: liên kết sâu mở đúng hộp; đóng hộp ⇒ đếm lại, gỡ tham số, có ghi thì «Ca của tôi» đọc lại', () => {
  const shell = read(DIR, 'shift.component.ts');
  const open = method(shell, 'private openFromAddress(');
  assert.match(open, /const target = shiftLinkTarget\(viewParam, shiftParam, this\.ownShiftId\);/, 'đích do hàm thuần quyết');
  assert.match(open, /if \(target !== 'payouts'\) this\.payouts\?\.close\(\);\s*if \(target === 'mine' \|\| target === 'payouts'\) this\.lookup\?\.close\(\);\s*if \(target === 'payouts'\) this\.openPayouts\(\);\s*else if \(target !== 'mine'\) this\.openLookup\(target, shiftId\);/);
  // D7 (dev 2026-12-24): liên kết «Ca của bạn còn mở» (chỉ ?shiftId= = ca của chính mình) không mở «Tra cứu ca»; chưa biết ca của mình thì chờ «Ca của tôi» nạp xong.
  assert.match(open, /if \(target === 'wait'\) \{\s*this\.waitingLink = \{ view: viewParam, shiftId: shiftParam \};\s*return;\s*\}/, 'chưa biết ca của mình ⇒ chờ, không mở hộp');
  assert.match(open, /else if \(shiftId !== null\) this\.clearAddress\(\);/, 'ca của mình ⇒ ở «Ca của tôi», gỡ ?shiftId= khỏi địa chỉ');
  assert.match(method(shell, 'onCurrentChecked('), /this\.ownShiftId = ownShiftId;[\s\S]*?this\.openFromAddress\(waiting\.view, waiting\.shiftId\);/, 'nạp xong thì quyết liên kết đang chờ');
  assert.match(read(DIR, 'shift.component.html'), /<app-shift-mine [^>]*\(currentChecked\)="onCurrentChecked\(\$event\)"/);
  const mine = read(DIR, 'mine', 'shift-mine.component.ts');
  assert.match(mine, /readonly currentChecked = output<number \| null>\(\);/);
  assert.match(mine, /this\.current = current;\s*this\.currentChecked\.emit\(current\.hasShift \? current\.shiftId : null\);/, 'nạp xong ca hiện tại thì báo id ca của mình');
  assert.match(method(mine, 'private loadFailed()'), /this\.currentChecked\.emit\(/, 'nạp lỗi cũng báo (để liên kết đang chờ không treo)');
  assert.match(shell, /panelClass: \['dialog-3xl'\]/);
  assert.match(shell, /if \(changed && !this\.mine\(\)\?\.busy\) this\.mine\(\)\?\.load\(\);\s*if \(this\.lookup !== ref\) return;\s*this\.lookup = undefined;\s*this\.loadPendingCount\(\);\s*this\.clearAddress\(\);/, 'hộp bị thay không gỡ tham số của hộp mới');
  assert.match(shell, /ref\.afterClosed\(\)\.subscribe\(\(\) => \{\s*if \(this\.destroyed\) return;/, 'rời trang thì không đụng địa chỉ');
  assert.match(shell, /if \(this\.router\.currentNavigation\(\) \|\| \(!query\.has\('view'\) && !query\.has\('shiftId'\)\)\) return;\s*void this\.router\.navigate\(\[\], \{ relativeTo: route, queryParams: \{\}, replaceUrl: true \}\);/);
  const box = read(DIR, 'lookup', 'shift-lookup-dialog.component.html');
  assert.match(box, /<app-shift-list [^>]*\[initialShiftId\]="data\.shiftId" \(changed\)="data\.onChanged\(\)" \/>/);
  assert.match(box, /<app-shift-close-request [^>]*\[initialShiftId\]="data\.shiftId" \(changed\)="data\.onChanged\(\)" \/>/);
  const listTs = read(DIR, 'list', 'shift-list.component.ts');
  assert.equal((listTs.match(/onChanged: \(\) => this\.afterShiftClosed\(\)/g) ?? []).length, 2, 'đóng cưỡng bức (từ báo cáo hay từ dòng) báo danh sách + trang');
  assert.match(listTs, /private afterShiftClosed\(\): void \{\s*this\.search\(\);\s*this\.changed\.emit\(\);\s*\}/);
  assert.match(read(DIR, 'close-request', 'shift-close-request.component.ts'), /onChanged: \(\) => \{ this\.search\(\); this\.changed\.emit\(\); \}/, 'duyệt / từ chối báo trang');
});

test('đổi khách sạn khi hộp đang mở: hộp danh sách và hộp con tự đóng', () => {
  const rule = /if \(change\.kind === 'account' && !sameHotel\(this\.openedHotel, this\.roleContext\.currentDepartment\)\) this\.close\(\);/;
  for (const rel of ['lookup/shift-lookup-dialog.component.ts', 'note/shift-note-dialog.component.ts', 'force/shift-force-form.component.ts', 'report/shift-report.component.ts', 'close-request/shift-close-request-detail.component.ts']) {
    assert.match(read(DIR, ...rel.split('/')), rule, rel);
  }
});

test('hai danh sách trong hộp: không đọc / ghi địa chỉ trang, bảng cao cố định cuộn trong khung, chip trạng thái do màn vẽ bằng g-status-chips', () => {
  for (const rel of ['list/shift-list', 'close-request/shift-close-request']) {
    const ts = read(DIR, ...`${rel}.component.ts`.split('/'));
    assert.match(ts, /override isChangeUrl = false;\s*override isPathToParrams = false;\s*override isAutoHeightTable = false;\s*override heightTable = \d+;/, rel);
    assert.doesNotMatch(ts, /initParams\(|\['view'\]/, `${rel}: không còn tham số tab trên địa chỉ`);
    const html = read(DIR, ...`${rel}.component.html`.split('/'));
    assert.match(html, /<div class="tParentLoading">\s*<g-table-template \[host\]="this"/, rel);
    assert.match(html, /<g-table-footer \[host\]="this">/, rel);
  }
  for (const [rel, count] of [['list/shift-list', 'count'], ['close-request/shift-close-request', 'countCloseRequests']]) {
    assert.match(read(DIR, ...`${rel}.component.html`.split('/')), /<div table-top><g-status-chips \[chips\]="statusChipList" \[isActive\]="isStatusChipActive"[^>]*g-w-100[^>]*\(chipSelect\)="selectStatusChip\(\$event\)" \/>/, `${rel}: chip nằm trong khung bảng`);
    assert.match(read(DIR, ...`${rel}.component.ts`.split('/')), new RegExp(`initStatusChips\\(\\{ param: 'status',[^\\n]*this\\.service\\.${count}\\(this\\.apiParams\\(p\\)\\)`), `${rel}: số chip cùng bộ lọc với danh sách`);
  }
  assert.match(read(DIR, 'shift.service.ts'), /this\.url \+ '\/CountCloseRequests'/);
});

// ── (8) sửa theo lượt soát độc lập (decisions Shift #53) ───────────────────
test('hộp «Chi tiết»: hiện đúng câu của máy chủ, ca đã đổi thì báo màn cha; ô Số tiền là ô chữ; tick bỏ khi số của khoản đổi', () => {
  const dialog = read(DIR, 'lines', 'shift-cash-lines-dialog.component.ts');
  assert.match(dialog, /else if \(result\.ok\) this\.fail\(null\);\s*else this\.refused\(result\.message \?\? null\);/);
  assert.match(dialog, /private refused\(message: string \| null\): void \{\s*this\.fail\(message\);\s*this\.data\.onStale\?\.\(\);/);
  assert.match(dialog, /applyUnreadableAmount\(query\.find, read\)/);
  assert.match(read(DIR, 'lines', 'shift-cash-lines-dialog.component.html'), /\[errorMessage\]="errorMessage"/);
  const viewHtml = read(DIR, 'parts', 'shift-cash-lines-view.component.html');
  assert.match(viewHtml, /\[description\]="errorMessage\(\) \|\| 'shift\.lines\.loadErrorHint'"/);
  const view = read(DIR, 'parts', 'shift-cash-lines-view.component.ts');
  assert.doesNotMatch(view, /findNumber/, 'input type=number đọc «300.000» thành 300');
  assert.match(view, /findText\(\{ placeholder: 'shift\.lines\.find\.amount'/);
  assert.match(view, /if \(ticksStale\(this\.seen\[kind\], page\)\) this\.selections\[kind\]\.clear\(\);/);
});

test('hộp Đóng ca: đọc lại phiếu thì giữ phiếu cũ tới khi có dữ liệu mới', () => {
  const close = read(DIR, 'close', 'shift-close-form.component.ts');
  assert.match(close, /loadSheet\(\): void \{\s*this\.sheetSubscription\?\.unsubscribe\(\);\s*if \(!this\.sheet\) this\.sheetState = 'loading';\s*this\.sheetSubscription/);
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
  assert.match(read(DIR, '..', 'shift-cash-movement', 'pending', 'shift-cash-movement-pending-dialog.component.html'),
    /gSimpleCell="time"[\s\S]*?at\(row\.businessDate, row\.createdDate\) \| date: 'dd\/MM\/yyyy HH:mm'/, 'hộp chi chờ xác nhận');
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
  assert.match(list, /const FRAME_ONLY_PARAMS = new Set\(\[[^\]]*'filterMeta'\]\);/, 'tham số khung của lõi (filterMeta…) không tính là bộ lọc của người dùng');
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

test('CF-44 két chung: khách sạn chưa lưu tham số ⇒ MẶC ĐỊNH BẬT (decisions #49), một nguồn duy nhất ở BE, mở ca / ngữ cảnh mở ca / màn tham số cùng dùng', () => {
  const rules = read(BE, 'Application', 'ShiftRules.cs');
  assert.match(rules, /const bool DefaultSharedCashDrawer = true;/, 'hằng số mặc định');
  assert.match(rules, /IsSharedDrawer\(ShiftSetting\? setting\) => setting\?\.SharedCashDrawer \?\? DefaultSharedCashDrawer/, 'chưa có dòng ⇒ mặc định, có dòng ⇒ giá trị đã lưu');
  for (const file of ['ShiftService.Open.cs', 'ShiftService.Read.cs']) {
    const code = read(BE, 'Application', file);
    assert.match(code, /ShiftRules\.IsSharedDrawer\(setting\)/, file + ' dùng hàm chung');
    assert.doesNotMatch(code, /SharedCashDrawer == true/, file + ' không tự so với false nữa');
  }
  assert.match(read(BE, 'Application', 'ShiftService.Setting.cs'), /new ShiftSettingDTO \{ SharedCashDrawer = ShiftRules\.DefaultSharedCashDrawer \}/, 'màn tham số hiện đúng mặc định khi chưa có dòng');
  assert.match(read(DIR, 'setting', 'shift-setting-form.component.ts'), /sharedCashDrawer: \[true\]/, 'form FE khởi tạo cùng mặc định');
});

// ── (9) cột thao tác HAI nút ở «Tra cứu ca», «Đóng cưỡng bức» cả ở chân hộp báo cáo (dev 2026-12-24 D7 thay decisions Shift #54) ──
test('cột thao tác HAI nút hiện thẳng (Báo cáo + Đóng cưỡng bức, không menu «…»); «Đóng cưỡng bức» còn ở chân hộp báo cáo, cùng điều kiện và quyền; cột chữ không ghim nhận phần dư', () => {
  const list = read(DIR, 'list', 'shift-list.component.ts');
  const rows = method(list, 'get rowActions() {');
  assert.match(rows, /return \[\s*rowBtn\('description'[\s\S]*?role: this\.roleKey\.Detail, out: true,[\s\S]*?rowBtn\('gavel'[\s\S]*?role: this\.roleKey\.ForceClose, out: true,[\s\S]*?show: \(el: ShiftDTO\) => canForceClose\(el, this\.roleContext\.accountInfo\?\.id\),/, 'Báo cáo (Detail) + Đóng cưỡng bức (ForceClose, chỉ ca đang mở của người khác) — cả hai out');
  assert.doesNotMatch(rows, /if \(this\.hasRole/, 'không còn nhánh «một nút»: quyền nào thì nút đó, lõi tự ẩn');
  assert.doesNotMatch(rows, /out: false|menu/, 'không nút nào vào menu «…»');
  const report = read(DIR, 'report', 'shift-report.component.ts');
  assert.match(report, /get mayForceClose\(\): boolean \{[^}]*this\.loadState === 'ready'[\s\S]*?this\.hasRole\(key\)\s*&& canForceClose\(this\.report\.shift, this\.roleContext\.accountInfo\?\.id\)/);
  assert.match(report, /if \(!this\.report \|\| !this\.mayForceClose\) return;/, 'lệnh cũng kiểm lại');
  assert.match(report, /onChanged: \(\) => \{ this\.data\.onChanged\?\.\(\); this\.reload\(\); \}/, 'xong thì danh sách, trang và báo cáo cùng đọc lại');
  assert.match(read(DIR, 'report', 'shift-report.component.html'), /@if \(mayForceClose\) \{\s*<g-button[^>]*\(click\)="openForceClose\(\)"/);
  assert.match(list, /col\('closeKind', \{ width: lookupFlexWidth\(130, OTHER_COLUMNS_PX, window\.innerWidth\)/);
  assert.match(read(DIR, 'close-request', 'shift-close-request.component.ts'), /col\('differenceReason', \{[^\n]*width: lookupFlexWidth\(180, OTHER_COLUMNS_PX, window\.innerWidth\)/);
  // Hằng số tổng bề rộng phải khớp các cột hiện sẵn khai trong tệp. Cột nút lõi tự tính: 24 đệm + 30 mỗi nút + 2 khe (ở «Tra cứu ca» HAI nút = 86; ở «Yêu cầu đóng ca» MỘT nút = 54).
  for (const [rel, flex, actionPx] of [['list/shift-list', 'closeKind', 86], ['close-request/shift-close-request', 'differenceReason', 54]]) {
    const src = read(DIR, ...`${rel}.component.ts`.split('/'));
    const sum = [...src.matchAll(/^\s*col\('(\w+)', \{(.*)$/gm)].filter(([, key, rest]) => key !== flex && !rest.includes('hidden: true'))
      .reduce((total, [, , rest]) => total + Number(/width: '(\d+)px'/.exec(rest)[1]), 0);
    assert.equal(Number(/const OTHER_COLUMNS_PX = (\d+);/.exec(src)[1]), sum + 50 + actionPx, `${rel}: sửa bề rộng cột thì sửa OTHER_COLUMNS_PX`);
  }
});
