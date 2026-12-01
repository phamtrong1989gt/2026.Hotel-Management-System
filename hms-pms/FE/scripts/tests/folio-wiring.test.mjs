// =============================================================================
// folio-wiring.test.mjs — canh NỐI DÂY của module Folio (#31 đợt 1): service ⇔ FolioController (16 endpoint, đủ hai chiều), tham số đọc ⇔ Query / Command của BE (lessons #23), thân lệnh + DTO ⇔ thuộc tính BE (lessons #13),
//   mọi lệnh ghi đi qua sendWithIntent (lessons #22), dừng sau await bằng mustStop (lessons #25), quyền (`roleKey`) ⇔ [AuthorizePermission], route `folio` ⇔ script SSO, i18n vi / en cùng khoá và đủ khoá đang dùng,
//   M1 toàn màn hình KHÔNG footer · hộp thao tác ẩn «Lưu & thêm mới» (UL22), chặn Lưu tới khi tải xong (lessons #27), KHÔNG nút / lối vào / endpoint của đợt sau, KHÔNG SCSS riêng.
//   Giới hạn nói thẳng: đọc chuỗi mã nguồn, KHÔNG dựng component / gọi BE / xem trình duyệt. Đột biến thử trên BẢN SAO: `FOLIO_WIRING_DIR`, `FOLIO_WIRING_ROUTES`.
//   Chạy: `node --test scripts/tests/folio-wiring.test.mjs`.
// =============================================================================

import test from 'node:test';
import assert from 'node:assert/strict';
import { existsSync, readFileSync, readdirSync, statSync } from 'node:fs';
import { join } from 'node:path';
import { APP, ROOT } from './_ts-loader.mjs';

const DIR = process.env.FOLIO_WIRING_DIR || join(APP, 'features', 'main', 'folio');
const ROUTES_FILE = process.env.FOLIO_WIRING_ROUTES || join(APP, 'features', 'main', 'main.routes.ts');
const BE = join(ROOT, '..', 'BE', 'Modules', 'App.Modules.PMS');
const SQL = join(ROOT, '..', 'scripts', 'sql', '2026-11-30_sso-098_folio.sql');
const code = (text) => text.replace(/<!--[\s\S]*?-->/g, '').replace(/\/\*[\s\S]*?\*\//g, '').replace(/^\s*\/\/.*$/gm, '').replace(/\s\/\/.*$/gm, '');
const raw = (...p) => readFileSync(join(...p), 'utf8');
const walk = (dir) => readdirSync(dir).flatMap((n) => (statSync(join(dir, n)).isDirectory() ? walk(join(dir, n)) : [join(dir, n)]));
const lower = (s) => s.charAt(0).toLowerCase() + s.slice(1);
const files = () => walk(DIR).filter((f) => /\.(ts|html)$/.test(f));
const tsFiles = () => files().filter((f) => f.endsWith('.ts'));
const htmlOf = (name) => code(raw(DIR, name));
const controller = () => raw(BE, 'Controllers', 'FolioController.cs');

/** Thuộc tính `public T Name { get; set; }` của một tệp C# (camelCase) + của lớp cha cùng thư mục nếu có. */
function csProps(file) {
  const text = raw(file);
  const own = [...text.matchAll(/public [\w<>?\[\], .]+ (\w+) \{ get; set; \}/g)].map((m) => lower(m[1]));
  const parent = /class \w+ : (\w+)/.exec(text)?.[1];
  const parentFile = parent && existsSync(join(file, '..', `${parent}.cs`)) ? join(file, '..', `${parent}.cs`) : null;
  return [...new Set([...own, ...(parentFile ? csProps(parentFile) : [])])];
}

/** Tên trường của một `export interface` trong folio.model.ts (đếm ngoặc nhọn; kèm cha `extends` cùng tệp). */
function tsFields(model, name) {
  const head = new RegExp(`export interface ${name}(?: extends (\\w+))? \\{`).exec(model);
  assert.ok(head, `model có interface ${name}`);
  let depth = 1;
  let i = head.index + head[0].length;
  const start = i;
  while (i < model.length && depth) { const c = model[i++]; if (c === '{') depth++; else if (c === '}') depth--; }
  const full = model.slice(start, i - 1);
  let level = 0;
  const body = [...full].map((c) => { if (c === '{') { level++; return ' '; } if (c === '}') { level--; return ' '; } return level === 0 ? c : ' '; }).join('');
  const own = [...body.matchAll(/(?:^|[;{\s])(\w+)\??:/g)].map((m) => m[1]);
  return [...new Set([...own, ...(head[1] ? tsFields(model, head[1]) : [])])];
}

const sortUniq = (a) => [...new Set(a)].sort();

// ── Service ⇔ Controller ───────────────────────────────────────────────────
test('Service: mọi đường dẫn có thật ở FolioController và ngược lại (16 endpoint); lệnh ghi qua mutation pipe', () => {
  const svc = code(raw(DIR, 'folio.service.ts'));
  const paths = [...svc.matchAll(/this\.url \+ '\/(\w+)'|`\$\{this\.url\}\/(\w+)/g)].map((m) => m[1] || m[2]);
  const be = controller();
  const routes = [...be.matchAll(/\[Http(?:Get|Post)\("(\w+)/g)].map((m) => m[1]);
  assert.equal(routes.length, 16, 'BE đúng 16 endpoint');
  for (const p of paths) assert.ok(routes.includes(p), `BE có endpoint ${p}`);
  assert.deepEqual(sortUniq(paths), sortUniq(routes), 'FE gọi đủ 16 endpoint, không thừa');
  const posts = [...be.matchAll(/\[HttpPost\("(\w+)"\)/g)].map((m) => m[1]);
  assert.equal(posts.length, 9);
  for (const post of posts) {
    const at = svc.indexOf(`'/${post}'`);
    assert.ok(at > 0 && svc.lastIndexOf('applyMutationPipe', at) > svc.lastIndexOf('applyDefaultPipe', at), `${post} qua applyMutationPipe`);
  }
});

test('Màn chọn đơn gọi đúng endpoint tìm đơn của Đặt phòng và khoá lọc `keyword` có thật ở BE (lessons #23)', () => {
  const svc = code(raw(DIR, 'folio.service.ts'));
  assert.ok(svc.includes("'/api/main/Reservation'"));
  assert.ok(raw(BE, 'Controllers', 'ReservationController.cs').includes('SearchPaged'));
  const util = code(raw(DIR, 'folio.util.ts'));
  assert.match(util, /PICKER_KEYWORD_PARAM = 'keyword'/);
  assert.ok(csProps(join(BE, 'Application', 'Command', 'ReservationSearchPagedCommand.cs')).includes('keyword'));
  assert.match(code(raw(DIR, 'folio.component.ts')), /find: \{ \.\.\.findText\(\), param: PICKER_KEYWORD_PARAM \}/);
});

// ── Tham số · thân lệnh · DTO ⇔ BE ─────────────────────────────────────────
test('Tham số đọc ⇔ Query / Command của BE (lessons #23)', () => {
  const model = code(raw(DIR, 'folio.model.ts'));
  const paged = ['pageIndex', 'pageSize'];
  assert.deepEqual(sortUniq(tsFields(model, 'FolioOverviewParams')), sortUniq([...csProps(join(BE, 'Application', 'Command', 'FolioOverviewQuery.cs')).filter((p) => !['sortBy', 'sortType', 'sort', 'sortby', 'sorttype', 'keyword'].includes(p)), ...paged]));
  assert.deepEqual(sortUniq(tsFields(model, 'FolioTransactionParams')), sortUniq([...csProps(join(BE, 'Application', 'Command', 'FolioTransactionSearchCommand.cs')).filter((p) => !['sortBy', 'sortType', 'sort', 'sortby', 'sorttype', 'keyword'].includes(p)), ...paged]));
  // ô lọc của M1 (khoá form) đúng tên tham số BE
  const main = code(raw(DIR, 'main', 'folio-main.component.ts'));
  const overview = csProps(join(BE, 'Application', 'Command', 'FolioOverviewQuery.cs'));
  const search = csProps(join(BE, 'Application', 'Command', 'FolioTransactionSearchCommand.cs'));
  for (const k of ['search', 'roomStatus', 'showZero', 'showNegative', 'showPositive']) {
    assert.ok(overview.includes(k), `Query có ${k}`);
    assert.match(main, new RegExp(`\\b${k}: \\[`), `form M1 có ô ${k}`);
  }
  for (const k of ['useReservationRoomId', 'serviceId', 'dateFrom', 'dateTo']) {
    assert.ok(search.includes(k), `SearchCommand có ${k}`);
    assert.match(main, new RegExp(`\\b${k}: \\[`), `form M1 có ô ${k}`);
  }
  // khoá gửi đi lấy từ chính các ô đó
  assert.match(main, /search: cleanText\(raw\.search\)/);
  assert.match(main, /useReservationRoomId: raw\.useReservationRoomId === ALL/);
});

test('Thân lệnh ghi LUÔN đủ trường và tên khớp từng thuộc tính của Command BE (lessons #13)', () => {
  const model = code(raw(DIR, 'folio.model.ts'));
  const cmd = (n) => csProps(join(BE, 'Application', 'Command', `${n}.cs`));
  const pairs = [
    ['SavePageInfoPayload', 'SaveFolioPageInfoCommand'], ['ClearPageInfoPayload', 'ClearFolioPageInfoCommand'], ['PostServicePayload', 'PostFolioServiceCommand'],
    ['AdjustPartialPayload', 'AdjustFolioPartialCommand'], ['PostCompensationPayload', 'PostFolioCompensationCommand'], ['PostDiscountPayload', 'PostFolioDiscountCommand'],
    ['PostPaymentPayload', 'PostFolioPaymentCommand'], ['CancelTransactionPayload', 'CancelFolioTransactionCommand'], ['SaveSettingPayload', 'SaveFolioSettingCommand'],
    ['FolioProductLinePayload', 'FolioProductLine'],
  ];
  for (const [ts, cs] of pairs) assert.deepEqual(sortUniq(tsFields(model, ts)), sortUniq(cmd(cs)), `${ts} ⇔ ${cs}`);
  assert.match(model, /transactionId: number; hasRealCash: boolean/);
  assert.deepEqual(sortUniq(cmd('FolioRealCashFlag')), ['hasRealCash', 'transactionId']);
});

test('Xoá thông tin khách của đơn KHÔNG mang RequestId (decisions #17) — cả FE lẫn BE', () => {
  const model = code(raw(DIR, 'folio.model.ts'));
  assert.equal(tsFields(model, 'ClearPageInfoPayload').includes('requestId'), false);
  assert.equal(csProps(join(BE, 'Application', 'Command', 'ClearFolioPageInfoCommand.cs')).includes('requestId'), false);
  const main = code(raw(DIR, 'main', 'folio-main.component.ts'));
  assert.match(main, /confirmWithNote\(/);
  assert.match(main, /noteRequired: true/);
});

test('DTO của FE ⇔ DTO của BE (tên thuộc tính)', () => {
  const model = code(raw(DIR, 'folio.model.ts'));
  const dto = (n) => csProps(join(BE, 'Application', 'DTO', `${n}.cs`));
  const pairs = [
    ['FolioOverviewDTO', 'FolioOverviewDTO'], ['FolioCardDTO', 'FolioCardDTO'], ['FolioPageTabDTO', 'FolioPageTabDTO'], ['FolioServiceTypeTotalDTO', 'FolioServiceTypeTotalDTO'],
    ['FolioTransactionDTO', 'FolioTransactionDTO'], ['FolioTransactionDetailDTO', 'FolioTransactionDetailDTO'], ['FolioItemDTO', 'FolioItemDTO'], ['FolioTransactionPageDTO', 'FolioTransactionPageDTO'],
    ['FolioBillDTO', 'FolioBillDTO'], ['FolioPostContextDTO', 'FolioPostContextDTO'], ['FolioServiceOptionDTO', 'FolioServiceOptionDTO'], ['FolioProductOptionDTO', 'FolioProductOptionDTO'],
    ['FolioPageInfoDTO', 'FolioPageInfoDTO'], ['FolioPageInfoSaveResultDTO', 'FolioPageInfoSaveResultDTO'], ['FolioClearResultDTO', 'FolioClearResultDTO'], ['FolioPostResultDTO', 'FolioPostResultDTO'],
    ['FolioSettingDTO', 'FolioSettingDTO'], ['FolioSettingSaveResultDTO', 'FolioSettingSaveResultDTO'],
  ];
  for (const [ts, cs] of pairs) assert.deepEqual(sortUniq(tsFields(model, ts)), sortUniq(dto(cs)), `${ts} ⇔ ${cs}`);
});

test('SearchTransactions đọc dòng NHÓM (`groups`) và tổng giảm giá (`discountTotal`) từ FolioTransactionPageDTO, không phải phân trang chuẩn', () => {
  const main = code(raw(DIR, 'main', 'folio-main.component.ts'));
  const html = htmlOf('main/folio-main.component.html');
  assert.match(main, /FolioTransactionPageDTO>\(res\)/);
  assert.match(main, /this\.txPage\?\.groups/);
  assert.match(html, /txPage\?\.discountTotal/);
  assert.match(html, /txPage\?\.total/);
});

// ── Lệnh ghi: RequestId · dừng sau await ───────────────────────────────────
test('Mọi lệnh ghi tiền / thông tin khách / cấu hình đi qua sendWithIntent + fingerprintOf (lessons #22)', () => {
  const base = code(raw(DIR, 'folio.write-base.ts'));
  assert.match(base, /sendWithIntent\(this\.intent, fingerprintOf\(draft\), call\)/);
  for (const [file, call] of [
    ['post-service/folio-post-service-form.component.ts', 'postService'], ['adjust/folio-adjust-form.component.ts', 'adjustPartial'], ['compensation/folio-compensation-form.component.ts', 'postCompensation'],
    ['discount/folio-discount-form.component.ts', 'postDiscount'], ['payment/folio-payment-form.component.ts', 'postPayment'], ['cancel/folio-cancel-form.component.ts', 'cancelTransaction'],
  ]) {
    const text = code(raw(DIR, file));
    assert.match(text, new RegExp(`this\\.submit\\(draft, \\(requestId\\) => this\\.service\\.${call}\\(\\{ \\.\\.\\.draft, requestId \\}\\)`), `${file} gửi ${call} qua submit`);
    assert.match(text, /extends FolioWriteBase/);
  }
  for (const [file, call] of [['page-info/folio-page-info-form.component.ts', 'savePageInfo'], ['setting/folio-setting-form.component.ts', 'saveSetting']]) {
    const text = code(raw(DIR, file));
    assert.match(text, new RegExp(`sendWithIntent\\(this\\.intent, fingerprintOf\\(draft\\), \\(requestId\\) => this\\.service\\.${call}\\(\\{ \\.\\.\\.draft, requestId \\}\\)\\)`), `${file} gửi ${call}`);
  }
  // không nơi nào khác gọi lệnh ghi trực tiếp
  for (const f of tsFiles().filter((x) => !x.endsWith('folio.service.ts'))) {
    const text = code(readFileSync(f, 'utf8'));
    for (const call of ['postService', 'adjustPartial', 'postCompensation', 'postDiscount', 'postPayment', 'cancelTransaction', 'savePageInfo', 'saveSetting']) {
      for (const hit of text.matchAll(new RegExp(`this\\.service\\.${call}\\(`, 'g'))) {
        const before = text.slice(Math.max(0, hit.index - 160), hit.index);
        assert.match(before, /requestId\) =>\s*$/, `${f}: ${call} chỉ gọi trong closure nhận requestId của sendWithIntent`);
      }
    }
  }
});

test('RequestId: mã chờ riêng theo (việc, đơn) — kho theo người dùng + khách sạn; ERR-DUP không báo «đã ghi» khi không chắc (lessons #22)', () => {
  const intent = code(raw(DIR, 'folio.intent.ts'));
  assert.match(intent, /pendingKey\('folio', accountId, departmentId, scope\)/);
  assert.match(intent, /intent\.settle\(attempt\.requestId\)/);
  assert.match(intent, /intent\.reject\(attempt\.requestId\)/);
  const base = code(raw(DIR, 'folio.write-base.ts'));
  assert.match(base, /kind === 'ok' \|\| \(kind === 'dup' && dupIsSame\(sent\)\)/);
  assert.match(base, /folio\.duplicateCheck/);
  assert.match(code(raw(DIR, 'page-info', 'folio-page-info-form.component.ts')), /dupIsSame\(sent, true\)/);   // lệnh mang dữ liệu khách ⇒ coi như mang bí mật
  assert.match(code(raw(DIR, 'payment', 'folio-payment-form.component.ts')), /confirmDuplicateRef/);
  for (const [file, scope] of [
    ['post-service/folio-post-service-form.component.ts', '`service:${data.reservationId}`'], ['payment/folio-payment-form.component.ts', '`pay:${data.kind}:${data.reservationId}`'],
    ['compensation/folio-compensation-form.component.ts', '`compensation:${data.reservationId}`'], ['discount/folio-discount-form.component.ts', '`discount:${data.reservationId}`'],
  ]) assert.ok(code(raw(DIR, file)).includes(scope), `${file} có phạm vi mã chờ riêng`);
});

test('Dừng sau mỗi await khi huỷ / hộp «bỏ thay đổi» mở / khách sạn đổi bằng mustStop (lessons #25)', () => {
  const base = code(raw(DIR, 'folio.write-base.ts'));
  assert.match(base, /mustStop\(this\.destroyed, turn, this\.roleContext\.currentDepartment, !!this\.dialog\.getDialogById\(UNSAVED_CHANGES_DIALOG_ID\)\)/);
  for (const f of ['page-info/folio-page-info-form.component.ts', 'setting/folio-setting-form.component.ts']) {
    assert.match(code(raw(DIR, f)), /mustStop\(this\.destroyed, turn, this\.roleContext\.currentDepartment, !!this\.dialog\.getDialogById\(UNSAVED_CHANGES_DIALOG_ID\)\)/, f);
  }
  for (const f of tsFiles().filter((x) => /(\.component\.ts|write-base\.ts)$/.test(x))) {
    const text = code(readFileSync(f, 'utf8'));
    if (/subscribe\(\{\s*next: \(res\)/.test(text)) assert.match(text, /mustStop\(/, `${f}: lượt nạp có kiểm mustStop`);
  }
  // mọi hộp đóng khi đổi khách sạn / tài khoản
  for (const f of ['folio.write-base.ts', 'main/folio-main.component.ts', 'detail/folio-transaction-detail.component.ts', 'page-info/folio-page-info-form.component.ts', 'setting/folio-setting-form.component.ts']) {
    assert.match(code(raw(DIR, f)), /onContextChanged\(\): void \{\s*this\.close\(\);/, `${f}: đổi ngữ cảnh ⇒ đóng hộp`);
  }
});

test('Bản đọc cấu hình / thông tin khách: chặn Lưu tới khi tải xong; nạp lại giữ ô đã chạm (lessons #27, #20)', () => {
  for (const f of ['page-info/folio-page-info-form.component.ts', 'setting/folio-setting-form.component.ts']) {
    const text = code(raw(DIR, f));
    assert.match(text, /this\.state !== 'ready' \|\| this\.readOnly/, `${f}: saveApi chặn khi chưa tải xong`);
    assert.match(text, /keepDirty/, `${f}: nạp lại giữ ô đã sửa`);
    assert.match(text, /\.dirty/, `${f}: dùng cờ dirty`);
  }
  assert.match(code(raw(DIR, 'folio.write-base.ts')), /loadState === 'ready' && this\.context !== null && this\.expectedDate !== null && this\.context\.canOpen/);
  assert.match(htmlOf('page-info/folio-page-info-form.component.html'), /\(click\)="reload\(\)"/);
  assert.match(htmlOf('setting/folio-setting-form.component.html'), /\(click\)="reload\(\)"/);
});

// ── Quyền · route ──────────────────────────────────────────────────────────
test('Quyền FE ⇔ [AuthorizePermission] của FolioController (mười một quyền, fail-closed)', () => {
  const model = code(raw(DIR, 'folio.model.ts'));
  const list = [...(/FOLIO_ROLE_ACTIONS = \[([\s\S]*?)\] as const/.exec(model)?.[1] ?? '').matchAll(/'(\w+)'/g)].map((m) => m[1]);
  assert.equal(list.length, 11);
  const be = [...controller().matchAll(/AuthorizePermission\("(\w+)"\)/g)].map((m) => m[1]);
  assert.deepEqual(sortUniq(list), sortUniq(be));
  assert.match(code(raw(DIR, 'folio.component.ts')), /for \(const a of FOLIO_ROLE_ACTIONS\) keys\[a\] \?\?= `__no-role-\$\{a\}__`/);
  // mọi khoá roleKey đang dùng đều nằm trong danh sách
  for (const f of files()) {
    const text = code(readFileSync(f, 'utf8'));
    for (const hit of text.matchAll(/(?:data\.)?roleKey\.(\w+)/g)) assert.ok(list.includes(hit[1]), `${f}: roleKey.${hit[1]} có thật`);
  }
});

test('Route `folio` trùng RouterLink của script SSO và trỏ FolioComponent', () => {
  const routes = code(readFileSync(ROUTES_FILE, 'utf8'));
  assert.match(routes, /path: 'folio',\s*loadComponent: \(\) => import\('\.\/folio\/folio\.component'\)\.then\(c => c\.FolioComponent\)/);
  if (existsSync(SQL)) assert.match(raw(SQL), /RouterLink folio/);
});

// ── i18n ───────────────────────────────────────────────────────────────────
function flat(obj, prefix = '') {
  return Object.entries(obj).flatMap(([k, v]) => (v !== null && typeof v === 'object' ? flat(v, `${prefix}${k}.`) : [`${prefix}${k}`]));
}

test('i18n: vi và en cùng bộ khoá; mọi khoá chữ «folio.…» đang dùng và nhãn ô form đều có thật', () => {
  const vi = JSON.parse(raw(DIR, 'i18n', 'vi.json'));
  const en = JSON.parse(raw(DIR, 'i18n', 'en.json'));
  const viKeys = flat(vi);
  assert.deepEqual(sortUniq(viKeys), sortUniq(flat(en)), 'vi và en cùng khoá');
  const has = (key) => viKeys.includes(key) || viKeys.some((k) => k.startsWith(`${key}.`));
  const used = new Set();
  for (const f of files()) {
    const text = code(readFileSync(f, 'utf8'));
    for (const hit of text.matchAll(/['"`](folio\.[A-Za-z0-9_.-]+)(?:\$\{[^}]*\}[A-Za-z0-9_.-]*)?['"`]/g)) used.add(hit[1].replace(/\.$/, ''));
  }
  for (const key of used) assert.ok(has(key), `thiếu khoá i18n ${key}`);
  // nhãn mặc định của mọi ô form = `folio.<tên ô>`; công tắc cần thêm `-label`
  for (const f of tsFiles()) {
    const text = code(readFileSync(f, 'utf8'));
    const group = /this\.form = this\.fb\.group\(\{([\s\S]*?)\n    \}\);/.exec(text)?.[1] ?? '';
    for (const hit of group.matchAll(/^\s{6}(\w+): \[/gm)) assert.ok(has(`folio.${hit[1]}`), `${f}: thiếu nhãn folio.${hit[1]}`);
  }
  for (const f of files().filter((x) => x.endsWith('.html'))) {
    for (const hit of readFileSync(f, 'utf8').matchAll(/type="toggle" \[options\]="controlOptions\.(\w+)"/g)) assert.ok(has(`folio.${hit[1]}-label`), `${f}: thiếu folio.${hit[1]}-label`);
  }
});

// ── Phạm vi đợt 1 · giao diện ──────────────────────────────────────────────
test('M1 toàn màn hình KHÔNG footer; mở bằng dialog-fullscreen; hộp thao tác ẩn «Lưu & thêm mới», chỉ M5 và M10 giữ (UL10, UL22)', () => {
  assert.equal(htmlOf('main/folio-main.component.html').includes('g-dialog-footer'), false);
  assert.match(code(raw(DIR, 'folio.component.ts')), /panelClass: \['dialog-fullscreen'\]/);
  for (const f of ['compensation/folio-compensation-form.component.html', 'discount/folio-discount-form.component.html', 'adjust/folio-adjust-form.component.html', 'cancel/folio-cancel-form.component.html', 'page-info/folio-page-info-form.component.html', 'setting/folio-setting-form.component.html']) {
    assert.match(htmlOf(f), /<g-dialog-footer[^>]*\[hideSaveNew\]="true"/, `${f} ẩn Lưu & thêm mới`);
  }
  for (const f of ['post-service/folio-post-service-form.component.html', 'payment/folio-payment-form.component.html']) {
    const footer = /<g-dialog-footer[^>]*>/.exec(htmlOf(f))?.[0] ?? '';
    assert.equal(footer.includes('hideSaveNew'), false, `${f} giữ Lưu & thêm mới`);
    assert.match(footer, /\[afterResetForNext\]="afterResetForNext"/);
  }
  const main = code(raw(DIR, 'main', 'folio-main.component.ts'));
  assert.match(main, /'dialog-xl'/);
  assert.match(main, /'dialog-md'/);
});

test('Tiêu đề nhóm có icon (UL24) và mọi hộp có ghi chú lỗi ở ĐẦU thân (giữ giá trị)', () => {
  for (const f of files().filter((x) => /(form|detail)\.component\.html$/.test(x))) {
    const text = code(readFileSync(f, 'utf8'));
    for (const h of text.matchAll(/<h3 class="g-h6[^>]*>([\s\S]*?)<\/h3>/g)) assert.match(h[1], /<mat-icon/, `${f}: tiêu đề nhóm thiếu icon`);
  }
  for (const f of ['post-service', 'payment', 'compensation', 'discount', 'adjust', 'cancel'].map((d) => `${d}/folio-${d}-form.component.html`)) {
    assert.match(htmlOf(f), /@if \(topNote\)/, `${f}: topNote`);
  }
});

test('KHÔNG nút / lối vào / endpoint của chức năng đợt sau (M7, M11, M12, M14–M24)', () => {
  const svc = code(raw(DIR, 'folio.service.ts'));
  for (const later of ['PostByRoom', 'SettleBills', 'PayForDeparted', 'CancelAndRepost', 'MoveTransactions', 'RoomCharge', 'PrintFolio', 'AdjustAfterCheckout', 'Export']) {
    assert.equal(svc.includes(later), false, `service không có ${later}`);
    assert.equal(controller().includes(later), false, `BE đợt 1 không có ${later}`);
  }
  const html = files().filter((f) => f.endsWith('.html')).map((f) => code(readFileSync(f, 'utf8'))).join('\n');
  for (const later of ['printFolio', 'byRoom', 'roomCharge', 'moveFolio', 'cancelRepost', 'settleBills', 'payForDeparted', 'exportExcel']) assert.equal(html.includes(later), false, `html không có ${later}`);
  // chỉ MỘT dòng chú thích «đợt sau» ở M1
  assert.match(htmlOf('main/folio-main.component.html'), /folio\.main\.laterNote/);
});

test('KHÔNG SCSS riêng, KHÔNG style nội tuyến', () => {
  assert.equal(walk(DIR).some((f) => /\.(scss|css)$/.test(f)), false);
  for (const f of files()) {
    const text = code(readFileSync(f, 'utf8'));
    assert.equal(/\bstyles?:\s*\[/.test(text) || /\sstyle="/.test(text) || /\[style\./.test(text), false, `${f}: không style nội tuyến`);
  }
});

test('Ô tiền PMS: ô giữ chuỗi bị từ chối không bị coi là trống — mọi luật ô tiền đi qua readMoney (lessons #18)', () => {
  for (const f of ['post-service/folio-post-service-form.component.ts', 'payment/folio-payment-form.component.ts', 'compensation/folio-compensation-form.component.ts', 'discount/folio-discount-form.component.ts', 'adjust/folio-adjust-form.component.ts', 'setting/folio-setting-form.component.ts']) {
    const text = code(raw(DIR, f));
    assert.match(text, /readMoney\(control\.value, control\.errors\)/, `${f}: readMoney`);
    assert.match(text, /read\.kind === 'bad'\) return control\.errors/, `${f}: giữ lỗi moneyInput`);
  }
  const html = files().filter((f) => f.endsWith('.html')).map((f) => code(readFileSync(f, 'utf8'))).join('\n');
  assert.equal(/<input\b/.test(html), false, 'không ô nhập thô');
  assert.match(htmlOf('payment/folio-payment-form.component.html'), /type="money" \[options\]="controlOptions\.amount" \[maxDecimals\]="0"/);
});

test('Validator chạy NGAY lúc dựng form (this.form còn chưa gán) ⇒ getter mà validator gọi phải dùng `this.form?.get` (không ném lỗi lúc mở hộp)', () => {
  for (const f of tsFiles().filter((x) => x.endsWith('-form.component.ts'))) {
    const text = code(readFileSync(f, 'utf8'));
    if (!text.includes('this.fb.group(')) continue;
    assert.equal(/^\s*get \w+\(\)[^\n]*this\.form\.get\(/m.test(text), false, `${f}: getter đọc this.form.get( không an toàn lúc dựng form`);
    assert.equal(/return billBalance\([^\n]*this\.form\.get\(/.test(text), false, `${f}: balanceNow không an toàn lúc dựng form`);
  }
});

test('Chặn bấm đúp lúc hỏi xác nhận: cờ `asking` bật TRƯỚC khi mở hộp hỏi, saveApi bỏ lần bấm thừa, canSend khoá (cả bốn hộp ghi + điều chỉnh + huỷ)', () => {
  const base = code(raw(DIR, 'folio.write-base.ts'));
  const ask = /protected async askConfirm[\s\S]*?\n  \}/.exec(base)?.[0] ?? '';
  assert.ok(ask.indexOf('if (this.asking) return false;') > 0, 'askConfirm từ chối khi đang hỏi');
  assert.ok(ask.indexOf('this.asking = true;') > 0 && ask.indexOf('this.asking = true;') < ask.indexOf('this.dialog.open('), 'cờ bật TRƯỚC dialog.open');
  assert.match(ask, /finally \{\s*this\.asking = false;/);
  assert.match(base, /this\.context\.canOpen && !this\.saving && !this\.asking/);
  for (const f of ['post-service/folio-post-service-form.component.ts', 'payment/folio-payment-form.component.ts', 'compensation/folio-compensation-form.component.ts', 'discount/folio-discount-form.component.ts', 'adjust/folio-adjust-form.component.ts', 'cancel/folio-cancel-form.component.ts']) {
    assert.match(code(raw(DIR, f)), /override saveApi = \(_isEdit: boolean\): any => \{\s*if \(this\.asking\) return null;/, `${f}: saveApi bỏ lần bấm thừa`);
  }
});

test('Hộp điều chỉnh: nạp sản phẩm có xử lý lỗi + «Nạp lại», chặn Lưu kiểu Sản phẩm tới khi tải xong, gộp ProductId (lessons #27)', () => {
  const ts = code(raw(DIR, 'adjust', 'folio-adjust-form.component.ts'));
  assert.match(ts, /error: \(\) => \{ this\.productsState = 'error'/);
  assert.match(ts, /this\.mode === 'products' && this\.productsState !== 'ready'/);
  assert.match(ts, /mergeItemsByProduct\(dto\.items/);
  assert.match(htmlOf('adjust/folio-adjust-form.component.html'), /\(click\)="loadProducts\(\)"/);
  assert.match(code(raw(DIR, 'folio.util.ts')), /merged\.get\(l\.productId\)/);
});

test('Hộp huỷ: cột «tiền mặt thật» chỉ hiện khi có dòng tiền mặt của ca đã chốt (sourceShiftClosed, R-08-04-18)', () => {
  const html = htmlOf('cancel/folio-cancel-form.component.html');
  assert.equal((html.match(/@if \(anyFlag\)/g) ?? []).length >= 3, true);
  assert.match(code(raw(DIR, 'folio.util.ts')), /row\.isCash && row\.sourceShiftClosed === true/);
  assert.ok(csProps(join(BE, 'Application', 'DTO', 'FolioTransactionDTO.cs')).includes('sourceShiftClosed'));
});

test('Mã chặn AMOUNT_ZERO hiện câu giải thích riêng ở đầu thân hộp', () => {
  assert.match(code(raw(DIR, 'folio.write-base.ts')), /blockedMessageKey\(sent\.outcome\.code\)/);
  const vi = JSON.parse(raw(DIR, 'i18n', 'vi.json'));
  assert.ok(vi.folio.code.AMOUNT_ZERO.length > 20);
});
