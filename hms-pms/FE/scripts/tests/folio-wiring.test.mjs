// =============================================================================
// folio-wiring.test.mjs — canh NỐI DÂY của module Folio (#31 đợt 1 + đợt 2): service ⇔ FolioController (23 endpoint, đủ hai chiều), tham số đọc ⇔ Query / Command của BE (lessons #23), thân lệnh + DTO ⇔ thuộc tính BE (lessons #13),
//   mọi lệnh ghi đi qua sendWithIntent (lessons #22), dừng sau await bằng mustStop (lessons #25), quyền (`roleKey`) ⇔ [AuthorizePermission], route `folio` ⇔ script SSO, i18n vi / en cùng khoá và đủ khoá đang dùng,
//   M1 toàn màn hình KHÔNG footer · hộp thao tác ẩn «Lưu & thêm mới» (UL22), chặn Lưu tới khi tải xong (lessons #27), KHÔNG nút / lối vào / endpoint của đợt sau, KHÔNG SCSS riêng.
//   Giới hạn nói thẳng: đọc chuỗi mã nguồn, KHÔNG dựng component / gọi BE / xem trình duyệt. Đột biến thử trên BẢN SAO: `FOLIO_WIRING_DIR`, `FOLIO_WIRING_ROUTES`.
//   Chạy: `node --test scripts/tests/folio-wiring.test.mjs`.
// =============================================================================

import test from 'node:test';
import assert from 'node:assert/strict';
import { existsSync, readdirSync, statSync } from 'node:fs';
import { readFileSync as readRaw } from 'node:fs';
import { readFileSync } from './_component-source.mjs';
import { join } from 'node:path';
import { APP, ROOT } from './_ts-loader.mjs';

const DIR = process.env.FOLIO_WIRING_DIR || join(APP, 'features', 'main', 'folio');
const ROUTES_FILE = process.env.FOLIO_WIRING_ROUTES || join(APP, 'features', 'main', 'main.routes.ts');
const BE = join(ROOT, '..', 'BE', 'Modules', 'App.Modules.PMS');
const SQL = join(ROOT, '..', 'scripts', 'sql', '2026-11-30_sso-098_folio.sql');
const SQL2 = join(ROOT, '..', 'scripts', 'sql', '2026-12-01_sso-099_folio-dot-2.sql');
const RESV = process.env.FOLIO_WIRING_RESV || join(APP, 'features', 'main', 'reservation', 'detail');
const code = (text) => text.replace(/<!--[\s\S]*?-->/g, '').replace(/\/\*[\s\S]*?\*\//g, '').replace(/^\s*\/\/.*$/gm, '').replace(/\s\/\/.*$/gm, '');
const raw = (...p) => readFileSync(join(...p), 'utf8');
const walk = (dir) => readdirSync(dir).flatMap((n) => (statSync(join(dir, n)).isDirectory() ? walk(join(dir, n)) : [join(dir, n)]));
const lower = (s) => s.charAt(0).toLowerCase() + s.slice(1);
const files = () => walk(DIR).filter((f) => /\.(ts|html)$/.test(f));
const tsFiles = () => files().filter((f) => f.endsWith('.ts'));
const htmlOf = (name) => code(raw(DIR, name));
// ĐỢT 3 (A-136): controller là partial — FolioController.cs + FolioController.Ops.cs (4 endpoint lô / sau đóng).
const controller = () => raw(BE, 'Controllers', 'FolioController.cs') + '\n' + raw(BE, 'Controllers', 'FolioController.Ops.cs');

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
test('Service: mọi đường dẫn có thật ở FolioController và ngược lại (29 endpoint: 15 + 6 + 4 + AmountPreview dev 2026-12-03 + GetOrderSummaries dev 2026-12-09 + SplitPayment dev 2026-12-11 + ReceiptPdf; AdjustPartial đã gỡ, dev 2026-12-08); lệnh ghi qua mutation pipe', () => {
  const svc = code(raw(DIR, 'folio.service.ts'));
  // `FolioPickerService` (cuối tệp) trỏ route của Đặt phòng — soi riêng ở ca «Màn chọn đơn»; riêng lời gọi `folioUrl` của nó là endpoint của Folio.
  const [own, picker] = svc.split('export class FolioPickerService');
  const paths = [...own.matchAll(/this\.url \+ '\/(\w+)'|`\$\{this\.url\}\/(\w+)/g)].map((m) => m[1] || m[2]).concat([...picker.matchAll(/this\.folioUrl \+ '\/(\w+)'/g)].map((m) => m[1]));
  const be = controller();
  const routes = [...be.matchAll(/\[Http(?:Get|Post)\("(\w+)/g)].map((m) => m[1]);
  assert.equal(routes.length, 29, 'BE đúng 29 endpoint');
  const retired = ['ReceiptPrint'];   // máy chủ giữ, FE không gọi nữa: in phiếu đi qua ReceiptPdf (máy chủ tự ghi lần in)
  for (const p of paths) assert.ok(routes.includes(p), `BE có endpoint ${p}`);
  assert.deepEqual(sortUniq(paths), sortUniq(routes.filter((r) => !retired.includes(r))), 'FE gọi đủ endpoint còn dùng, không thừa');
  const posts = [...be.matchAll(/\[HttpPost\("(\w+)"\)/g)].map((m) => m[1]);
  assert.equal(posts.length, 17);   // 18 trừ AdjustPartial (đã gỡ, dev 2026-12-08)
  for (const post of posts.filter((p) => !retired.includes(p))) {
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
  assert.match(code(raw(DIR, 'folio.component.ts')), /find: \{ \.\.\.findText\(\{[^}]*\}\), param: PICKER_KEYWORD_PARAM \}/);
});

test('Màn chọn đơn (dev 2026-12-09): cột nào lọc được thì có ô lọc, tham số có thật ở BE; xin xếp đơn đang ở trước', () => {
  const props = csProps(join(BE, 'Application', 'Command', 'ReservationSearchPagedCommand.cs'));
  for (const name of ['roomCode', 'bookingName', 'keyword', 'ordererPhone', 'bookingReference', 'status', 'partnerId', 'arrivalFrom', 'arrivalTo', 'departureFrom', 'departureTo', 'createdDateFrom', 'createdDateTo', 'inHouseFirst']) {
    assert.ok(props.includes(name), `ReservationSearchPagedCommand có ${name}`);
  }
  const ts = code(raw(DIR, 'folio.component.ts'));
  const cols = [...ts.matchAll(/col\('(\w+)', \{([^\n]*)\}\),/g)];
  const noFind = cols.filter((m) => !/find: /.test(m[2])).map((m) => m[1]);
  assert.deepEqual(noFind, ['folioBalance', 'serviceAmount', 'paidAmount', 'createdUser'], 'cột tiền máy chủ không lọc; «Người tạo» (ẩn) chưa có ô chọn người dùng');
  // Tham số THẬT của từng ô lọc (param khai tay, không có thì khoá cột; khoảng ngày thêm From / To) phải có ở lệnh BE.
  const sent = cols.filter((m) => /find: /.test(m[2])).flatMap((m) => {
    const named = /param: (?:'(\w+)'|(PICKER_KEYWORD_PARAM))/.exec(m[2]);
    const key = named ? (named[2] ? 'keyword' : named[1]) : m[1];
    return /findDateRange\(/.test(m[2]) ? [`${key}From`, `${key}To`] : [key];
  });
  for (const name of sent) assert.ok(props.includes(name), `ô lọc gửi ${name} — lệnh BE không có`);
  assert.equal(sent.length, 13);
  assert.match(ts, /protected override showSearchRejection = true;/, 'máy chủ từ chối bộ lọc thì phải nói, không báo «không có đơn»');
  assert.match(ts, /query\['inHouseFirst'\] = true;/);
  assert.ok(raw(BE, 'Controllers', 'ReservationController.cs').includes('SearchPartners'), 'ô lọc Đối tác có endpoint');
});

test('Màn chọn đơn (dev 2026-12-09): mỗi ô một dòng · hai cột ẩn mặc định · chip Đang ở / Đi hôm nay / Còn nợ = shortcut 3 / 2 / 5 · mã phòng + Folio còn nợ từ Folio · bấm một lần mở, không Enter', () => {
  const picker = code(raw(DIR, 'folio.service.ts')).split('export class FolioPickerService')[1];
  assert.match(picker, /this\.url \+ '\/Count'/);
  assert.ok(raw(BE, 'Controllers', 'ReservationController.cs').includes('HttpGet("Count")'), 'BE Đặt phòng có Count');
  assert.ok(csProps(join(BE, 'Application', 'Command', 'ReservationSearchPagedCommand.cs')).includes('shortcut'));
  const shortcuts = raw(BE, 'Application', 'DTO', 'EReservationShortcut.cs');
  assert.match(shortcuts, /InHouse = 3\b/);
  assert.match(shortcuts, /DepartureToday = 2\b/);
  assert.match(shortcuts, /Owing = 5\b/);
  assert.ok(csProps(join(BE, 'Application', 'DTO', 'ReservationDTO.cs')).includes('folioBalance'));
  const ts = code(raw(DIR, 'folio.component.ts'));
  const cols = [...ts.matchAll(/col\('(\w+)', \{([^\n]*)\}\),/g)];
  assert.deepEqual(cols.map((m) => m[1]), ['roomCodes', 'bookingName', 'ordererFullName', 'ordererPhone', 'bookingReference', 'status', 'folioBalance', 'arrival', 'departure', 'serviceAmount', 'paidAmount', 'partnerName', 'createdUser', 'createdDate']);
  assert.deepEqual(cols.filter((m) => /hidden: true/.test(m[2])).map((m) => m[1]), ['bookingName', 'partnerName', 'createdUser', 'createdDate'], 'Tên đặt phòng ẩn sẵn: viết cạnh Người đặt (dev 2026-12-31)');
  assert.match(raw(DIR, 'folio.component.html'), /@case \('ordererFullName'\) \{[\s\S]*?@let bookingName = bookingNameLine\(element\);[\s\S]*?@if \(bookingName\) \{ <span class="g-text--muted">· \{\{ bookingName \}\}<\/span> \}/, 'tên đặt phòng đứng sau người đặt');
  assert.match(ts, /col\('ordererFullName', \{ width: '224px'/, 'đủ chỗ cho họ tên người Việt bốn chữ và tên đoàn');
  const dto = csProps(join(BE, 'Application', 'DTO', 'ReservationDTO.cs'));
  for (const field of ['ordererPhone', 'arrival', 'departure', 'roomCount', 'guestCount', 'serviceAmount', 'paidAmount', 'isArrivalToday', 'isDepartureToday']) assert.ok(dto.includes(field), `SearchPaged trả ${field}`);
  assert.match(ts, /searchPaged\(query\)\.pipe\(switchMap\(\(res\) => this\.withFolioExtras\(res\)\)\)/, 'ghép xong rồi mới vẽ — không nháy hai lần');
  assert.match(ts, /!this\.hasRole\(this\.roleKey\.Index\)\) return of\(res\)/);
  assert.match(ts, /catchError\(\(\) => of\(res\)\)/, 'đọc phần ghép hỏng vẫn ra danh sách');
  assert.match(ts, /initStatusChips\(\{ param: PICKER_SHORTCUT_PARAM, multi: true, highlightMulti: true/);
  assert.equal(/initParams\(\) \{|\[PICKER_SHORTCUT_PARAM\] (\|\|)?=/.test(ts), false, 'mở màn không chip nào sáng — lấy tất cả đơn (dev 2026-12-09)');
  assert.match(ts, /pickerQuery\(this\.convertArrayParamsToString\(this\.params\)\)/);
  assert.match(ts, /FolioMainComponent, \{\s*data: \{[^}]*onChanged: \(\) => this\.searchPage\(\)/, 'ghi trong M1 xong thì danh sách nạp lại số dư');
  assert.equal(/keydown|Enter\b/.test(htmlOf('folio.component.html')), false, 'không «Enter mở Folio»');
  const html = htmlOf('folio.component.html');
  assert.match(html, /<g-status-chips [^>]*\[chips\]="statusChipList"[^>]*\(chipSelect\)="selectStatusChip\(\$event\)"/);
  assert.match(html, /@if \(searchSkipsChips\) \{[\s\S]*?'folio\.orderList\.searchAllPicked'/, 'chỉ báo khi đang tìm; không câu hướng dẫn thường trực (dev 2026-12-08)');
  assert.match(html, /\(rowClick\)="onRowClick\(\$event\)"/);
  assert.match(ts, /Date\.now\(\) - this\.actionAt < 400\) return;/, 'bấm nút của dòng không mở hai hộp');
  assert.match(ts, /this\.openSetting\(\), \{[^}]*out: false/, '«Cấu hình Folio» nằm trong menu ⋮');
  assert.match(html, /@if \(element\.hiddenOwingCount\)[\s\S]*?'folio\.orderList\.hiddenOwing'/);
  assert.equal(/folio\.pickHint/.test(html), false);
  assert.match(html, /@case \('folioBalance'\)[\s\S]*?balanceWord\(element\) \| translate[\s\S]*?balanceText\(element\)/);
  // Ô «Phòng» khi đơn chưa có mã nào: khoá chọn theo số phòng chưa gán (một phòng ⇒ «Chưa gán phòng», nhiều ⇒ «n phòng chưa gán»), tham số là số máy chủ đếm, chữ cắt thì rê chuột thấy đủ.
  assert.match(html, /@case \('roomCodes'\)[\s\S]*?@let noRoomText = noRoomKey\(element\) \| translate: \{ count: element\.unassignedRooms \};\s*<span[^>]*\[attr\.title\]="noRoomText"[^>]*>\{\{ noRoomText \}\}<\/span>/);
  assert.match(ts, /noRoomKey\(row: FolioReservationRow\)[^{]*\{ return noRoomLabelKey\(row\.unassignedRooms\); \}/);
});

// ── Tham số · thân lệnh · DTO ⇔ BE ─────────────────────────────────────────
test('Tham số đọc ⇔ Query / Command của BE (lessons #23)', () => {
  const model = code(raw(DIR, 'folio.model.ts'));
  const paged = ['pageIndex', 'pageSize'];
  assert.deepEqual(sortUniq(tsFields(model, 'FolioOverviewParams')), sortUniq([...csProps(join(BE, 'Application', 'Command', 'FolioOverviewQuery.cs')).filter((p) => !['sortBy', 'sortType', 'sort', 'sortby', 'sorttype', 'keyword'].includes(p)), ...paged]));
  assert.deepEqual(sortUniq(tsFields(model, 'FolioTransactionParams')), sortUniq([...csProps(join(BE, 'Application', 'Command', 'FolioTransactionSearchCommand.cs')).filter((p) => !['sortBy', 'sortType', 'sort', 'sortby', 'sorttype', 'keyword'].includes(p)), ...paged]));
  // đợt 2: bill còn số dư (M12) · phiếu thanh toán (M20)
  assert.deepEqual(sortUniq(tsFields(model, 'FolioBillParams')), sortUniq([...csProps(join(BE, 'Application', 'Command', 'FolioBillSearchCommand.cs')), ...paged]));
  assert.deepEqual(sortUniq(tsFields(model, 'FolioReceiptParams')), sortUniq(csProps(join(BE, 'Application', 'Command', 'FolioReceiptQuery.cs'))));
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
    ['PostCompensationPayload', 'PostFolioCompensationCommand'], ['PostDiscountPayload', 'PostFolioDiscountCommand'],
    ['PostPaymentPayload', 'PostFolioPaymentCommand'], ['CancelTransactionPayload', 'CancelFolioTransactionCommand'], ['SaveSettingPayload', 'SaveFolioSettingCommand'],
    ['FolioProductLinePayload', 'FolioProductLine'],
    // đợt 2
    ['MoveTransactionPayload', 'MoveFolioTransactionCommand'], ['ReceiptPrintPayload', 'LogFolioReceiptPrintCommand'], ['PostPaymentOnBehalfPayload', 'PostFolioPaymentOnBehalfCommand'],
    ['PostPaymentAllBillsPayload', 'PostFolioPaymentAllBillsCommand'], ['ExpectedBillPayload', 'FolioExpectedBill'],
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
    // đợt 2
    ['FolioReceiptDTO', 'FolioReceiptDTO'], ['FolioReceiptFolioDTO', 'FolioReceiptFolioDTO'], ['FolioReceiptBodyDTO', 'FolioReceiptBodyDTO'], ['FolioReceiptSectionDTO', 'FolioReceiptSectionDTO'],
    ['FolioReceiptPaymentDTO', 'FolioReceiptPaymentDTO'], ['FolioReceiptTotalDTO', 'FolioReceiptTotalDTO'], ['FolioReceiptLineDTO', 'FolioReceiptLineDTO'], ['FolioReceiptItemDTO', 'FolioReceiptItemDTO'], ['FolioReceiptInfoDTO', 'FolioReceiptInfoDTO'],
    ['FolioPrintResultDTO', 'FolioPrintResultDTO'], ['FolioGateIssueDTO', 'FolioGateIssueDTO'], ['FolioCheckoutConditionDTO', 'FolioCheckoutConditionDTO'],
  ];
  for (const [ts, cs] of pairs) assert.deepEqual(sortUniq(tsFields(model, ts)), sortUniq(dto(cs)), `${ts} ⇔ ${cs}`);
});

test('SearchTransactions đọc FolioTransactionPageDTO (tổng giảm giá `discountTotal` của bill, `total` phân trang); «Σ theo loại dịch vụ» của dải = CẤP ĐƠN (overview.byServiceType, R-08-01-13 — ui-design v2.3 #2)', () => {
  const main = code(raw(DIR, 'main', 'folio-main.component.ts'));
  const html = htmlOf('main/folio-main.component.html');
  assert.match(main, /FolioTransactionPageDTO>\(res\)/);
  assert.match(main, /get groups\(\) \{ return this\.overview\?\.byServiceType \?\? \[\]; \}/);
  assert.match(html, /\[gPopover\]="byTypeTpl"/);
  assert.match(html, /\[rows\]="groups"/);
  assert.match(html, /txPage\?\.discountTotal/);
  assert.match(html, /txPage\?\.total/);
});

// ── Lệnh ghi: RequestId · dừng sau await ───────────────────────────────────
test('Mọi lệnh ghi tiền / thông tin khách / cấu hình đi qua sendWithIntent + fingerprintOf (lessons #22)', () => {
  const base = code(raw(DIR, 'folio.write-base.ts'));
  assert.match(base, /sendWithIntent\(this\.intent, fingerprintOf\(draft\), call\)/);
  for (const [file, call] of [
    ['post-service/folio-post-service-form.component.ts', 'postService'], ['compensation/folio-compensation-form.component.ts', 'postCompensation'],
    ['discount/folio-discount-form.component.ts', 'postDiscount'], ['payment/folio-payment-form.component.ts', 'postPayment'], ['cancel/folio-cancel-form.component.ts', 'cancelTransaction'],
    ['move/folio-move-form.component.ts', 'moveTransaction'], ['on-behalf/folio-on-behalf-form.component.ts', 'postPaymentOnBehalf'], ['pay-all/folio-pay-all-form.component.ts', 'postPaymentAllBills'],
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
    for (const call of ['postService', 'postCompensation', 'postDiscount', 'postPayment', 'cancelTransaction', 'savePageInfo', 'saveSetting', 'moveTransaction', 'postPaymentOnBehalf', 'postPaymentAllBills']) {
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
    ['move/folio-move-form.component.ts', '`move:${data.mode}:${data.reservationId}:${hash53(data.plan.ids.join(\'-\'))}`'], ['on-behalf/folio-on-behalf-form.component.ts', '`onbehalf:${data.reservationId}`'],
    ['pay-all/folio-pay-all-form.component.ts', '`payall:${data.reservationId}`'],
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
    if (/subscribe\(\{\s*next: \(res\)/.test(text)) assert.match(text, /mustStop\(|this\.readStopped\(turn\)/, `${f}: lượt nạp có kiểm mustStop`);
  }
  // mọi hộp đóng khi đổi khách sạn, và CHỈ khi đó: lõi đồng bộ danh mục (kind `catalog`) không được đóng hộp đang nhập dở
  assert.match(code(raw(DIR, 'folio.write-base.ts')), /class FolioWriteBase extends WriteDialogBase</);
  assert.doesNotMatch(code(raw(DIR, 'folio.write-base.ts')), /onContextChanged/, 'khung Folio không ghi đè luật đóng hộp của khung chung');
  for (const f of ['../../shared/write-dialog.base.ts', 'main/folio-main.component.ts', 'detail/folio-transaction-detail.component.ts', 'page-info/folio-page-info-form.component.ts', 'setting/folio-setting-form.component.ts', 'receipt/folio-receipt-dialog.component.ts']) {
    assert.match(code(raw(DIR, f)), /if \(change\.kind === 'account' && !sameHotel\(this\.openedHotel, this\.roleContext\.currentDepartment\)\) this\.close\(\);/, `${f}: chỉ đổi khách sạn mới đóng`);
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
test('Quyền FE ⇔ [AuthorizePermission] của FolioController (mười tám quyền: 10 đợt 1 + 6 đợt 2 + 2 đợt 3, fail-closed; AdjustPartial đã gỡ)', () => {
  const model = code(raw(DIR, 'folio.model.ts'));
  const list = [...(/FOLIO_ROLE_ACTIONS = \[([\s\S]*?)\] as const/.exec(model)?.[1] ?? '').matchAll(/'(\w+)'/g)].map((m) => m[1]);
  assert.equal(list.length, 18);
  assert.equal(list.includes('AdjustPartial'), false, 'dev 2026-12-08: quyền AdjustPartial đã gỡ cùng endpoint');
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
  for (const f of ['compensation/folio-compensation-form.component.html', 'discount/folio-discount-form.component.html', 'cancel/folio-cancel-form.component.html', 'page-info/folio-page-info-form.component.html', 'setting/folio-setting-form.component.html',
    'move/folio-move-form.component.html', 'on-behalf/folio-on-behalf-form.component.html', 'pay-all/folio-pay-all-form.component.html']) {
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
  for (const f of ['post-service', 'payment', 'compensation', 'discount', 'cancel', 'move', 'on-behalf', 'pay-all'].map((d) => `${d}/folio-${d}-form.component.html`)) {
    assert.match(htmlOf(f), /@if \(topNote\)/, `${f}: topNote`);
  }
});

test('ĐỢT 3 đã làm (A-136): lối vào M7 / M17 / M21 có, KHÔNG còn câu «làm ở đợt sau»; vẫn KHÔNG có in Folio riêng / Xuất Excel', () => {
  const svc = code(raw(DIR, 'folio.service.ts'));
  for (const later of ['PrintFolio', 'Export']) {
    assert.equal(svc.includes(later), false, `service không có ${later}`);
    assert.equal(controller().replaceAll('ExportFileDto', '').includes(later), false, `BE không có ${later}`);   // ExportFileDto = kiểu tệp PDF trả về, không phải Xuất Excel
  }
  const html = files().filter((f) => f.endsWith('.html')).map((f) => code(readFileSync(f, 'utf8'))).join('\n');
  for (const later of ['printFolio', 'exportExcel']) assert.equal(html.includes(later), false, `html không có ${later}`);
  const main = htmlOf('main/folio-main.component.html');
  for (const entry of ['openServiceByRoom()', 'openRoomDue()', 'openAdjustAfter()']) assert.ok(main.includes(entry), `M1 có lối vào ${entry}`);
  assert.equal(/folio\.main\.laterNote/.test(main), false, 'bỏ câu «làm ở đợt sau»');
});

test('Style ở tệp .scss cạnh component (dev 2026-12-20: KHÔNG viết style trong .ts); CHỈ M1, thân M5, khối tiền và hai hộp có công tắc: lớp .fo-*, chỉ token --g-*, không !important / ::ng-deep / cỡ icon', () => {
  const STYLED = ['main/folio-main', 'post-service/folio-post-body', 'amount-summary/folio-amount-summary', 'cancel/folio-cancel-form', 'room-charge/folio-room-charge-dialog']
    .map((x) => join(...`${x}.component.scss`.split('/')));
  assert.deepEqual(walk(DIR).filter((f) => /\.(scss|css)$/.test(f)).map((f) => f.slice(DIR.length + 1)).sort(), [...STYLED].sort());
  for (const f of files()) {
    const text = code(readRaw(f, 'utf8'));
    assert.equal(/\sstyle="/.test(text) || /\[style\./.test(text), false, `${f}: không style nội tuyến`);
    assert.equal(/\bstyles\s*:/.test(text), false, `${f}: không khối styles trong mã`);
  }
  for (const file of STYLED) {
    const css = readRaw(join(DIR, file), 'utf8').replace(/\/\*[\s\S]*?\*\//g, '');
    assert.ok(css.trim().length > 20, `${file} có style`);
    assert.equal(/!important|::ng-deep|mat-icon|\.mat-/.test(css), false, `${file}: không !important / ::ng-deep / ghi đè icon / lớp Material`);
    for (const sel of css.match(/(^|[\s,}])\.[a-z][\w-]*/g) ?? []) assert.match(sel.trim().replace(/^[,}]/, ''), /^\.(fo-|g-|is-)/, `${file}: lớp ${sel.trim()} phải là .fo-* / .is-* (hoặc lớp lõi .g-*)`);
    for (const v of css.match(/var\(--[\w-]+/g) ?? []) assert.match(v, /var\(--g-/, `${v}: chỉ token --g-*`);
    for (const hex of css.match(/#[0-9a-fA-F]{3,8}\b|rgba?\(/g) ?? []) assert.fail(`${file}: màu cứng ${hex}`);
  }
});

test('Ô tiền PMS: luật kiểm đọc GIÁ TRỊ, không trả lại control.errors (lỗi lượt trước — ô đỏ mãi); lỗi moneyInput do ct-money tự gắn (lessons #18)', () => {
  for (const f of ['post-service/folio-post-service-form.component.ts', 'payment/folio-payment-form.component.ts', 'compensation/folio-compensation-form.component.ts', 'discount/folio-discount-form.component.ts', 'setting/folio-setting-form.component.ts', 'on-behalf/folio-on-behalf-form.component.ts']) {
    const text = code(raw(DIR, f));
    assert.match(text, /moneyValueOf\(control\.value\)/, `${f}: moneyValueOf`);
  }
  for (const f of files().filter((x) => x.endsWith('.component.ts'))) {
    assert.equal(/return (control|c)\.errors|readMoney\(control\.value, control\.errors\)/.test(code(readFileSync(f, 'utf8'))), false, `${f}: luật kiểm không đọc lỗi lượt trước`);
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
  const ask = /protected async askOnce[\s\S]*?\n  \}/.exec(code(raw((process.env.WRITE_DIALOG_BASE || join(APP, 'features', 'shared', 'write-dialog.base.ts')))))?.[0] ?? '';
  assert.match(code(raw((process.env.WRITE_DIALOG_BASE || join(APP, 'features', 'shared', 'write-dialog.base.ts')))), /protected askConfirm\([^)]*\)[^{]*\{\s*return this\.askOnce\(\(\) => this\.dialog\.open\(/, 'askConfirm đi qua cờ chặn');
  assert.ok(ask.indexOf('if (this.asking) return false;') > 0, 'askConfirm từ chối khi đang hỏi');
  assert.ok(ask.indexOf('this.asking = true;') > 0 && ask.indexOf('this.asking = true;') < ask.indexOf('open()'), 'cờ bật TRƯỚC khi mở hộp');
  assert.match(ask, /finally \{\s*this\.asking = false;/);
  assert.match(base, /this\.context\.canOpen && !this\.saving && !this\.asking/);
  for (const f of ['post-service/folio-post-service-form.component.ts', 'payment/folio-payment-form.component.ts', 'compensation/folio-compensation-form.component.ts', 'discount/folio-discount-form.component.ts', 'cancel/folio-cancel-form.component.ts', 'move/folio-move-form.component.ts', 'on-behalf/folio-on-behalf-form.component.ts', 'pay-all/folio-pay-all-form.component.ts']) {
    assert.match(code(raw(DIR, f)), /override saveApi = \(_isEdit: boolean\): any => \{\s*if \(this\.asking\) return null;/, `${f}: saveApi bỏ lần bấm thừa`);
  }
});

test('Hộp huỷ: cột «tiền mặt thật» chỉ hiện khi có dòng tiền mặt của ca đã chốt (sourceShiftClosed, R-08-04-18)', () => {
  const html = htmlOf('cancel/folio-cancel-form.component.html');
  assert.match(code(raw(DIR, 'cancel/folio-cancel-form.component.ts')), /\.\.\.\(this\.anyFlag \? \[\{ key: 'realCash'/, 'cột chỉ dựng khi có dòng thuộc diện hỏi');
  assert.match(html, /@if \(anyFlag\) \{ <p [^>]*>\{\{ 'folio\.cancel\.realCashHint'/, 'câu giải thích ẩn cùng cột');
  assert.match(code(raw(DIR, 'folio.util.ts')), /row\.isCash && row\.sourceShiftClosed === true/);
  assert.ok(csProps(join(BE, 'Application', 'DTO', 'FolioTransactionDTO.cs')).includes('sourceShiftClosed'));
});

test('Mã chặn có câu giải thích riêng hiện ở đầu thân hộp (câu có tên dòng vướng); AMOUNT_ZERO đã bỏ cùng «Điều chỉnh một phần»', () => {
  assert.match(code(raw(DIR, 'folio.write-base.ts')), /blockedNote\(sent\.outcome\.code, sent\.outcome\.message \?\? '', this\.blockedIds,/);
  const vi = JSON.parse(raw(DIR, 'i18n', 'vi.json'));
  for (const key of ['ADJUSTMENT_PAIR', 'RECEIVABLE_ALLOCATED']) assert.ok(vi.folio.code[key].length > 20, key);
  assert.equal(vi.folio.code.DEBT_NEGATIVE_AFTER_CANCEL, undefined, 'công nợ âm dùng câu máy chủ (có số tiền), không khoá cố định');
  assert.equal(vi.folio.code.AMOUNT_ZERO, undefined);
});

// ── Thiết kế lại v2 (ui-design.md v2.2 H1 · H2, v2.3 #1 · #7 — 2026-12-06) ──────────────
test('v2.2 / v2.3: mọi footer form có [jumpToInvalid]="true" (validate = lõi); TIỀN không qua | number / formatNumber (một kiểu «2.000.000»); ⋮ đầu hộp M1 không còn mục cần dòng chọn (về dải chọn)', () => {
  let footers = 0;
  for (const f of files().filter((x) => x.endsWith('.html'))) {
    const text = code(readFileSync(f, 'utf8'));
    for (const footer of text.match(/<g-dialog-footer[^>]*>/g) ?? []) {
      footers++;
      assert.match(footer, /\[jumpToInvalid\]="true"/, `${f}: footer thiếu [jumpToInvalid]="true"`);
    }
    for (const pipe of text.matchAll(/([\w.?]+)\s*\|\s*number\b/g)) assert.match(pipe[1], /(taxRate|serviceRate|percent|quantity)$/i, `${f}: «${pipe[1]} | number» — tiền phải qua money()`);
  }
  assert.ok(footers >= 14, `đếm được footer (${footers})`);
  for (const f of tsFiles()) assert.equal(/formatNumber\(/.test(code(readFileSync(f, 'utf8'))), false, `${f}: không formatNumber cho tiền`);
  const main = code(raw(DIR, 'main', 'folio-main.component.ts'));
  const header = /get headerActions\(\): DialogHeaderAction\[\] \{[\s\S]*?\n  \}\n/.exec(main)?.[0] ?? '';
  assert.ok(header.length > 100, 'có headerActions');
  for (const row of ['openMove', 'openAdjust()', 'openReplace', 'openCancel', 'openDetail', 'selectedIds', 'chosenRows', 'withRows', 'moveState']) assert.equal(header.includes(row), false, `⋮ đầu hộp không có ${row}`);
  const sel = /private buildSelectionActions\(\)[\s\S]*?\n  \}\n/.exec(main)?.[0] ?? '';
  for (const call of ["openMove('page')", "openMove('folio')", 'openCancel()']) assert.ok(sel.includes(call), `dải chọn có ${call}`);
  assert.ok(sel.includes('state: this.cancelState()'), 'nút Huỷ giao dịch theo cancelState — mở cho phí huỷ trên Folio đóng sổ');
  const cancel = code(raw(DIR, 'cancel', 'folio-cancel-form.component.ts'));
  assert.match(cancel, /override get blockedReason\(\): string \| null \{ return null; \}/, 'hộp Huỷ không mượn điều kiện mở của hộp ghi dịch vụ (đơn hết phòng mở vẫn huỷ được)');
  assert.match(cancel, /protected override get canSend\(\): boolean \{\s*return this\.loadState === 'ready' && this\.expectedDate !== null && !this\.saving && !this\.asking;\s*\}/);
  assert.match(main, /openCancel\(\): void \{[^}]*!this\.cancelState\(\)\.enabled/, 'lúc bấm cũng kiểm bằng cancelState');
  assert.match(main, /return cancelAction\(this\.card, this\.chosenRows, this\.selectedIds\.length, this\.hasRole\(this\.data\.roleKey\.CancelTransaction\)\);/);
  assert.equal(/openAdjust\(|FolioAdjustFormComponent\b/.test(main + htmlOf('main/folio-main.component.html')), false, 'dev 2026-12-08: gỡ lối vào «Điều chỉnh một phần»');
  const html = htmlOf('main/folio-main.component.html');
  assert.match(html, /@if \(selectedIds\.length > 0\) \{\s*<div class="fo-selbar"[\s\S]*?\} @else \{\s*<div class="fo-toolbar"/, 'dải chọn THAY hàng công cụ cùng chỗ');
  assert.equal(/\[jumpToInvalid\]|g-dialog-footer/.test(html), false, 'M1 không footer');
});

// ── Vòng 2 (chụp kiểm v2, 2026-12-06): R2-1 … R2-6 · m1 … m4 ─────────────────────────────
test('vòng 2 (sửa theo bản mẫu chốt 2026-12-08): cột thẻ 328 px (bốn chip dư nợ một hàng, vẫn cho xuống dòng nếu chữ to) · ô «Trạng thái» nhãn ngắn · hàng lọc .fo-toolbar thay g-list-toolbar (cùng cao dải chọn) · bill = hàng tab Trang · «Người ghi» ≥ 150 px', () => {
  const ts = code(raw(DIR, 'main', 'folio-main.component.ts'));
  const html = htmlOf('main/folio-main.component.html');
  assert.match(ts, /\.fo-split \{[^}]*grid-template-columns: 328px minmax\(0, 1fr\)/, 'cột thẻ 328 px');
  assert.match(ts, /\.fo-chips \{[^}]*flex-wrap: wrap/, 'chip dư nợ không bị cắt');
  assert.match(html, /<div class="fo-chips" role="group"[\s\S]*?@for \(chip of balanceChips; track chip\.key\) \{\s*<g-button data-fo="balanceChip"[^>]*toggle[^>]*\[pressed\]="isBalanceChipActive\(chip\)"[^>]*\(click\)="selectBalanceChip\(chip\)">\{\{ chipText\(chip\) \}\} \{\{ chip\.count \}\}/, 'chip bật / tắt có số đếm');
  assert.match(html, /<div class="fo-vtabs" role="tablist" aria-orientation="vertical"/, 'thẻ Folio = tab dọc');
  assert.match(html, /<ct-field type="select"[^>]*label="folio\.filter\.roomStatus"[^>]*controlOptions\.roomStatus/, 'R2-2: nhãn ngắn riêng');
  const vi = JSON.parse(raw(DIR, 'i18n', 'vi.json'));
  assert.equal(vi.folio.filter.roomStatus, 'Trạng thái');
  assert.equal(/g-list-toolbar|GListToolbarComponent/.test(html + ts), false, 'R2-3: bỏ g-list-toolbar');
  assert.match(html, /<div class="fo-toolbar" role="toolbar"/, 'R2-3: hàng lọc tự dựng');
  assert.equal((html.match(/class="fo-toolbar__f /g) ?? []).length, 4, 'R2-3: 4 ô lọc bên trái');
  assert.match(html, /<span class="fo-toolbar__end">[\s\S]*?mat-spinner[\s\S]*?clearTxFilter\(\)/, 'R2-3: dấu chờ + Xoá lọc bên phải');
  assert.match(ts, /\.fo-toolbar, \.fo-selbar \{[^}]*min-height: calc\(/, 'R2-3: hàng lọc và dải chọn CÙNG min-height');
  for (const [k, w] of [['room', 180], ['service', 220], ['date', 150]]) assert.match(ts, new RegExp(`\.fo-toolbar__f--${k} \{ width: ${w}px; \}`), `R2-3: ô ${k} ${w}px`);
  assert.equal(/billChips|isBillActive|selectBill/.test(html + ts), false, 'R2-4: bỏ chip bill (số đếm)');
  const bills = /<div class="fo-t2" role="tablist"[\s\S]*?\(click\)="selectTab\(tab\)">/.exec(html)?.[0] ?? '';
  assert.match(bills, /@for \(tab of t2Tabs; track tab\.page\)/);
  assert.match(bills, /<button type="button" role="tab" class="fo-t2tab" data-fo="bill"[^>]*\[class\.is-sel\]="tab\.page === page"[^>]*\[attr\.aria-selected\]="tab\.page === page"/, 'tab Trang: đang chọn có aria-selected');
  const user = /key: 'createdUserName'[^}]*width: '(\d+)px'/.exec(ts);
  assert.ok(user && Number(user[1]) >= 150, 'R2-5: «Người ghi» ≥ 150 px');
  for (const css of ts.match(/styles: \[`[\s\S]*?`\]/)?.[0]?.match(/[^;{}]+;/g) ?? []) assert.equal(/!important|::ng-deep/.test(css), false, `không !important / ::ng-deep: ${css}`);
});

test('vòng 2: R2-6 bảng «Bill còn số dư» = g-simple-table dense không khung + chân Tổng thu / Tổng hoàn · m4 dịch vụ hoàn bắt buộc khai qua lõi (updateControlOptionsValueByName) · m1 nhãn ngắn + chữ phụ · m2 nhãn cột ngắn + tooltip', () => {
  const html = htmlOf('pay-all/folio-pay-all-form.component.html');
  assert.match(html, /<g-simple-table [^>]*\[columns\]="billColumns"[^>]*dense[^>]*\[framed\]="false"[^>]*\[footer\]="billFooter"/, 'R2-6');
  assert.equal(/<table|payAll\.totals/.test(html), false, 'R2-6: bỏ bảng tay + dòng tổng <p>');
  const ts = code(raw(DIR, 'pay-all', 'folio-pay-all-form.component.ts'));
  assert.match(ts, /key: 'page'[^}]*align: 'center'/, 'R2-6: Trang canh giữa');
  assert.match(ts, /key: 'balance'[^}]*type: 'number'/, 'R2-6: tiền canh phải');
  for (const name of ['paymentServiceId', 'refundServiceId']) assert.ok(ts.includes(`'${name}'`), `m4: ${name}`);
  assert.match(ts, /this\.updateControlOptionsValueByName\(name\)/, 'm4: dấu * theo lõi');
  const vi = JSON.parse(raw(DIR, 'i18n', 'vi.json'));
  const en = JSON.parse(raw(DIR, 'i18n', 'en.json'));
  assert.equal(vi.folio.payAll.totals, undefined);
  assert.ok(vi.folio.payAll.footer && en.folio.payAll.footer);
  assert.equal(vi.folio.detail.hasRealCash, 'Tiền mặt thật', 'm1');
  assert.ok(vi.folio.detail.hasRealCashHint.length > vi.folio.detail.hasRealCash.length, 'm1: nghĩa đủ ở chữ phụ');
  assert.match(code(raw(DIR, 'detail', 'folio-transaction-detail.component.ts')), /hasRealCash\), hint: t\('folio\.detail\.hasRealCashHint'\)/);
  const amount = code(raw(DIR, 'amount-summary', 'folio-amount-summary.component.ts'));
  for (const k of ['firstTax', 'rate', 'money']) assert.ok(amount.includes(`'folio.amountBox.col.${k}'`), `m2: nhãn ngắn ${k}`);
  assert.ok((amount.match(/headerTooltip: /g) ?? []).length >= 5, 'm2: nhãn đủ ở tooltip đầu cột');
  assert.match(code(raw(DIR, 'checkout-condition', 'folio-checkout-condition.component.html')), /\{\{ referenceKey \| translate \}\}/, 'm3');
});

// ── Vòng 3 (ảnh màn thật vòng 2, 2026-12-06): r3-1 … r3-4 ─────────────────────────────────
test('vòng 3: cột Phòng ≥ 64 px · chân bảng «Cộng n dòng» ngắn · popover điều kiện: câu «không vướng» theo loại (huỷ có câu riêng), Folio chưa có bill ⇒ ẩn bảng, chỉ câu chữ phụ', () => {
  const ts = code(raw(DIR, 'main', 'folio-main.component.ts'));
  const room = /key: 'roomCode'[^}]*width: '(\d+)px'/.exec(ts);
  assert.ok(room && Number(room[1]) >= 64, 'r3-1: cột Phòng ≥ 64 px');
  const vi = JSON.parse(raw(DIR, 'i18n', 'vi.json'));
  const en = JSON.parse(raw(DIR, 'i18n', 'en.json'));
  assert.equal(vi.folio.table.footerService, 'Tiền DV ({{n}} dòng)', 'r3-2 (dev 2026-12-25: chân bảng là tiền dịch vụ, không cộng lẫn thanh toán)');
  assert.ok(en.folio.table.footerService.includes('{{n}}'));
  assert.match(vi.folio.condition.noIssueCancel, /huỷ phòng/, 'r3-3: câu huỷ riêng');
  assert.equal(/Check-out/.test(vi.folio.condition.noIssueCancel), false, 'r3-3: câu huỷ không nhắc Check-out');
  assert.ok(en.folio.condition.noIssueCancel);
  const html = htmlOf('checkout-condition/folio-checkout-condition.component.html');
  assert.match(html, /\{\{ noIssueKey \| translate \}\}/, 'r3-3: chọn câu theo loại');
  assert.equal(html.includes("'folio.condition.noIssue' |"), false, 'r3-3: không còn câu Check-out cứng');
  assert.match(html, /@if \(dto\.bills\.length > 0\) \{\s*<g-simple-table[\s\S]*?<\/g-simple-table>\s*\} @else \{\s*<p class="[^"]*g-text--muted[^"]*"[^>]*>\{\{ 'folio\.condition\.noBills' \| translate \}\}<\/p>/, 'r3-4: rỗng ⇒ ẩn bảng, chỉ câu chữ phụ');
  assert.equal(/<td colspan="4"[^>]*>\{\{ 'folio\.condition\.noBills'/.test(html), false, 'r3-4: bỏ dòng rỗng trong bảng');
});

// ── Vòng 4 (review độc lập pt-rev, 2026-12-06): R4-1 … R4-12 ─────────────────────────────
test('vòng 4 R4-1: bill Đã huỷ ⇒ nút ghi hàng B + mục menu ghi vào bill KHOÁ kèm lý do (postState bọc writeState thuần); hàm mở hộp gác cùng điều kiện', () => {
  const ts = code(raw(DIR, 'main', 'folio-main.component.ts'));
  const html = htmlOf('main/folio-main.component.html');
  assert.match(ts, /writeState\(role: string\): ActionState \{ return writeAction\(this\.card, this\.hasRole\(role\)\); \}/, 'writeState giữ nguyên');
  assert.match(ts, /postState\(role: string\): ActionState \{ return billWriteAction\(this\.writeState\(role\), this\.page\); \}/);
  assert.equal(/writeState\(/.test(html), false, 'mọi nút / mục ghi trên M1 dùng postState');
  for (const r of ['PostService', 'PostPayment', 'PostCompensation', 'PostDiscount', 'PostPaymentOnBehalf']) {
    assert.match(html, new RegExp(`\\[disabled\\]="!postState\\(data\\.roleKey\\.${r}\\)\\.enabled"`), `nút ${r} khoá theo postState`);
    assert.match(ts, new RegExp(`if \\(!this\\.postState\\(this\\.data\\.roleKey\\.${r}\\)\\.enabled\\) return;`), `hàm mở hộp ${r} gác postState`);
  }
  const vi = JSON.parse(raw(DIR, 'i18n', 'vi.json'));
  const en = JSON.parse(raw(DIR, 'i18n', 'en.json'));
  assert.equal(vi.folio.lock.cancelledPage, 'Bill đã huỷ chỉ để xem');
  assert.ok(en.folio.lock.cancelledPage);
});

test('vòng 4 R4-2 / R4-3 / R4-10: khối điều kiện nhận roomStatus của thẻ · khoá chọn dòng NGAY khi đổi (pickLocked) + bỏ câu nhắc cùng lựa chọn · chip / hàng tổng / dải chọn tính MỘT lần', () => {
  const cond = code(raw(DIR, 'checkout-condition', 'folio-checkout-condition.component.ts'));
  assert.match(cond, /@Input\(\) roomStatus: number \| null \| undefined = null;/);
  for (const g of ['titleKey', 'referenceKey', 'noIssueKey']) assert.match(cond, new RegExp(`get ${g}\\(\\): string \\{ return \\w+\\(this\\.dto\\?\\.roomStatus \\?\\? this\\.roomStatus, this\\.dto\\?\\.gate\\); \\}`), `R4-2: ${g}`);
  assert.match(htmlOf('main/folio-main.component.html'), /<app-folio-checkout-condition [^>]*\[roomStatus\]="card\.roomStatus"/);
  const ts = code(raw(DIR, 'main', 'folio-main.component.ts'));
  assert.match(ts, /canPick\(row: FolioTransactionDTO\): boolean \{ return !this\.pickLocked && rowSelectable\(row\); \}/, 'R4-3: dòng cũ không chọn được khi đang nạp');
  assert.match(ts, /get anySelectable\(\): boolean \{ return !this\.pickLocked &&/);
  for (const fn of ['withRows', 'moveState', 'cancelState']) assert.match(ts, new RegExp(`${fn}\\([^)]*\\): ActionState \\{\\s*if \\(this\\.pickLocked\\) return`), `R4-3: ${fn} khoá khi đang nạp`);
  for (const fn of ['toggleRow', 'toggleAll']) assert.match(ts, new RegExp(`${fn}\\([^)]*\\): void \\{\\s*if \\(this\\.pickLocked\\) return;`));
  assert.match(ts, /if \(!opts\.silent\) \{\s*this\.txGate\.start\(\);\s*this\.setPickLocked\(true\);/, 'R4-3: bật cờ NGAY khi nạp bảng');
  assert.match(ts, /private resetSelection\(\): void \{\s*this\.selectedIds = \[\];\s*this\.selectionNote = null;/, 'R4-3: câu nhắc xoá CÙNG lựa chọn');
  assert.equal((ts.match(/this\.selectedIds = \[\];/g) ?? []).length, 1, 'R4-3: chỉ resetSelection bỏ lựa chọn');
  for (const g of ['balanceChips', 'byTypeFooter', 'selectionActions']) assert.equal(new RegExp(`get ${g}\\(`).test(ts), false, `R4-10: ${g} không còn là getter`);
  assert.match(ts, /private syncOverviewView\(\): void \{[\s\S]*?this\.balanceChips = \[[\s\S]*?this\.byTypeFooter = /);
  assert.match(ts, /private syncSelection\(\): void \{\s*this\.syncRowTone\(\);\s*this\.selectionActions = this\.buildSelectionActions\(\);/);
});

test('vòng 4 R4-4 … R4-9: tiền MỘT helper · pay-all báo lỗi dịch vụ hoàn, không giữ chỗ ô ẩn · tổng âm tô xanh như M1 · «Folio» · không chữ cứng KXĐ · luật trang 100 qua postPageOf', () => {
  for (const f of tsFiles()) {
    const text = code(readFileSync(f, 'utf8'));
    assert.equal(/Intl\.NumberFormat/.test(text), false, `${f}: R4-4 không Intl.NumberFormat`);
    if (!f.endsWith('folio.util.ts')) assert.equal(/formatMoneyVi/.test(text), false, `${f}: R4-4 gọi folioMoney / folioNumber / folioRate của folio.util`);
    for (const m of text.matchAll(/\n  money\([^)]*\): string \{([^}]*)\}/g)) assert.match(m[1], /return (folioMoney|money)\(value\)/, `${f}: money() = helper chung`);
    assert.equal(/'KXĐ'/.test(text), false, `${f}: R4-8 không chữ cứng KXĐ`);
    assert.equal(/!== 100 \?/.test(text), false, `${f}: R4-9 luật trang 100 qua postPageOf`);
  }
  for (const f of files().filter((x) => x.endsWith('.html'))) assert.equal(/\|\s*number\s*:/.test(code(readFileSync(f, 'utf8'))), false, `${f}: R4-4 không pipe number`);
  const postPage = tsFiles().reduce((n, f) => n + (code(readFileSync(f, 'utf8')).match(/postPageOf\((this\.)?data\.page\)/g) ?? []).length, 0);
  assert.ok(postPage >= 4, `R4-9: postPageOf ở ${postPage} chỗ (compensation, discount, room-charge, service-by-room)`);
  // dev 2026-12-08: Thêm dịch vụ lấy đích qua writeTargetOf, thu chi qua paymentTargetOf (cả hai bọc postPageOf).
  assert.match(code(raw(DIR, 'post-service', 'folio-post-service-form.component.ts')), /return writeTargetOf\(this\.data\.folioKey, this\.data\.page, this\.data\.autoMoveToMain, this\.context\?\.maxPage\)/);
  assert.match(code(raw(DIR, 'payment', 'folio-payment-form.component.ts')), /this\.fixedTarget \?\?= paymentTargetOf\(this\.kind, this\.data\.folioKey, this\.data\.page, this\.data\.autoMoveToMain, this\.context\?\.bills \?\? \[\], this\.context\?\.maxPage, this\.data\.shownBalance\)/);
  assert.match(code(raw(DIR, 'folio.util.ts')), /export function writeTargetOf\([\s\S]*?const bill = postPageOf\(page\);/);
  const payAll = code(raw(DIR, 'pay-all', 'folio-pay-all-form.component.ts'));
  assert.match(payAll, /loadRefundServices\(\): void \{[\s\S]*?error: \(\) => \{[\s\S]*?this\.refundState = 'error';/, 'R4-5: nhánh error');
  const payHtml = htmlOf('pay-all/folio-pay-all-form.component.html');
  assert.match(payHtml, /@if \(refundState === 'error'[^{]*\{[\s\S]*?folio\.payAll\.refundLoadError[\s\S]*?\(click\)="loadRefundServices\(\)"/, 'R4-5: câu báo + Tải lại');
  assert.equal(/<span aria-hidden="true"><\/span>/.test(payHtml), false, 'pay-all: không giữ chỗ ô ẩn (lỗ trống đầu hàng — điều phối duyệt ảnh vòng 4)');
  for (const f of ['move/folio-move-form.component.html', 'cancel/folio-cancel-form.component.html']) {
    const h = htmlOf(f);
    assert.match(h, /\[class\.g-text--success\]="row\.total < 0"/, `${f}: R4-6 âm = đã thu = xanh như M1`);
    assert.equal(/g-text--error\]="row\.total < 0"/.test(h), false);
  }
  for (const lang of ['vi', 'en']) {
    const text = raw(DIR, 'i18n', `${lang}.json`);
    assert.equal(/: "[^"]*\bFOLIO\b/.test(text), false, `${lang}: R4-7 viết «Folio»`);
    assert.ok(JSON.parse(text).folio.card.noRoomShort, `${lang}: R4-8 khoá noRoomShort`);
  }
});

test('vòng 4 R4-11 / R4-12: mọi hộp g-note--error có NOFIELD-OK kèm lý do (≤ 3 dòng trước) · dọn lớp / trạng thái / import thừa của M1', () => {
  let boxes = 0;
  for (const f of files().filter((x) => x.endsWith('.html'))) {
    const lines = readFileSync(f, 'utf8').split('\n');
    lines.forEach((line, i) => {
      if (!/<div[^>]*g-note--error/.test(line)) return;
      boxes++;
      assert.match(lines.slice(Math.max(0, i - 3), i).join('\n'), /NOFIELD-OK:[ \t]*[^\s-]/, `${f}:${i + 1} thiếu NOFIELD-OK`);
    });
  }
  assert.ok(boxes >= 25, `đếm được hộp lỗi (${boxes})`);   // 2026-12-24: bỏ hai hộp «Giao dịch vướng: {Id}» của Huỷ / Chuyển (S1c) nên ngưỡng hạ từ 30
  const ts = code(raw(DIR, 'main', 'folio-main.component.ts'));
  const html = htmlOf('main/folio-main.component.html');
  assert.equal(/\.fo-body\b/.test(ts + html), false, 'R4-12: bỏ lớp .fo-body');
  assert.equal(/'missing'/.test(ts + html), false, "R4-12: bỏ nhánh 'missing' không bao giờ gán");
  assert.equal((ts.match(/from '\.\.\/folio\.model';/g) ?? []).length, 1, 'R4-12: một import từ folio.model');
});

test('Hộp Thêm dịch vụ: ô khoá khớp ControlOptions, đang gửi thì × không đóng, giá món chỉ hiện số, phần nhập dở của dịch vụ khác được giữ', () => {
  const ts = code(raw(DIR, 'post-service/folio-post-service-form.component.ts'));
  assert.match(ts, /updateControlOptionsValueByName\(name\)/, 'bật / khoá ô cập nhật cả options (ct-* bật lại theo options khi được dựng)');
  assert.equal(/\.get\('price'\)!?\.(enable|disable)\(/.test(ts), false, 'không bật / khoá ô giá ngoài setEnabled');
  assert.match(ts, /confirmClose = async \(\): Promise<boolean> => !this\.saving &&/);
  assert.equal(/productPrices|priceOptions/.test(ts), false, 'giá món không sửa được (dev 2026-12-11)');
  assert.equal(/drafts\.clear\(\)/.test(ts), false, 'ghi xong chỉ bỏ phần của dịch vụ vừa ghi');
  const body = htmlOf('post-service/folio-post-body.component.html');
  assert.equal(/<ct-money/.test(body), false, 'bảng món không có ô nhập giá');
  assert.match(code(raw(DIR, 'post-service/folio-post-body.component.ts')), /if \(!\(event instanceof Event\)\) return;/, 'nút ✕ ô tìm phát (enter) với chuỗi');
});

// ── v2.8 (dev 2026-12-10 «áp vào thật đi»): tab giả «+» · nút theo LOẠI · hộp hai / ba cột · lưới 4 phần · dải tab cao đều · mũi tên menu ──
test('v2.8: «+ Trang mới» là TAB GIẢ liền sau dải tab (nét đứt, ngoài role=tablist), tab «Đã huỷ» nhạt, dải tab cao đều', () => {
  const html = htmlOf('main/folio-main.component.html');
  const ts = code(raw(DIR, 'main', 'folio-main.component.ts'));
  const ghost = /<button type="button" class="fo-t2tab fo-t2tab--new"[^>]*>/.exec(html)?.[0] ?? '';
  assert.match(ghost, /\[attr\.aria-label\]="'folio\.pageTab\.new' \| translate"/, 'tên đọc «Trang mới»');
  assert.match(ghost, /\[matTooltip\]="'folio\.pageTab\.new' \| translate"/);
  assert.match(ghost, /\(click\)="selectTab\(newTab\)"/, 'bấm = như nút cũ');
  assert.equal(/role="tab"/.test(ghost), false, 'tab giả không điều khiển panel');
  assert.equal(/<g-button[^>]*>\{\{ 'folio\.pageTab\.new'/.test(html), false, 'bỏ chữ lơ lửng ngoài dải tab');
  const strip = html.slice(html.indexOf('<div class="fo-t2" role="tablist"'), html.indexOf('fo-t2tab--new'));
  assert.ok(strip.includes('</div>'), 'đứng NGOÀI .fo-t2 (tablist), trong cùng hàng');
  assert.match(html, /\[class\.fo-t2tab--cancelled\]="tab\.kind === 'cancelled'"/);
  assert.match(html, /<mat-icon class="fo-t2ic" aria-hidden="true">block<\/mat-icon>/);
  assert.equal(/class="icon-sm"[^>]*>block</.test(html), false, 'tab Trang không dùng hộp icon 24 px');
  assert.match(ts, /\.fo-t2row \{[^}]*align-items: stretch;[^}]*gap: var\(--g-space-1\)/);
  assert.match(ts, /\.fo-t2tab > \.fo-t2ic \{[^}]*font-size: var\(--g-text-lg\); inline-size: 1em; block-size: 1em; line-height: 1;/);
  assert.match(ts, /\.fo-t2tab--new \{[^}]*border-style: dashed/);
  assert.match(ts, /\.fo-t2tab--cancelled:not\(\.is-sel\) \{ color: var\(--g-color-outline\); \}/);
});

test('v2.8: thanh ghi = MỘT nút mỗi loại (thiếu quyền ẨN, bill huỷ khoá), «Khác (n)», khung rỗng MỘT menu loại; mũi tên menu theo cỡ icon nút', () => {
  const html = htmlOf('main/folio-main.component.html');
  const ts = code(raw(DIR, 'main', 'folio-main.component.ts'));
  assert.match(html, /@if \(canPostService \|\| roomButtonShown \|\| moreWriteShown\) \{\s*<div class="g-cluster fo-wsvc" role="group"/, 'hàng 1 = tiền dịch vụ; không có mục nào được thấy thì ẨN cả hàng');
  assert.match(html, /@if \(canPostService\) \{\s*@switch \(typesPhase\) \{/, 'thiếu quyền PostService ⇒ nút loại ẨN');
  assert.match(html, /@for \(t of typeButtons; track t\.id\) \{\s*<span \[matTooltip\]="why\(postState\(data\.roleKey\.PostService\)\)"><g-button type="tonal" size="sm" icon="add"[^>]*\[disabled\]="!postState\(data\.roleKey\.PostService\)\.enabled" \(click\)="openPostService\(t\.id\)">/, 'nút loại tonal; khoá kèm lý do khi bill huỷ / đóng sổ');
  assert.match(html, /@if \(typeMore\.length > 0\)[\s\S]*?folio\.btn\.moreTypes' \| translate: \{ n: typeMore\.length \}/);
  assert.match(html, /@case \('loading'\)[\s\S]*?g-skeleton[\s\S]*?@case \('error'\)[\s\S]*?\(click\)="retryTypes\(\)"/, 'nạp loại: khung xương đúng chỗ / «Tải lại»');
  assert.match(html, /@if \(addServiceShown\) \{\s*<g-button type="outlined" icon="add" data-fo="svc-empty" \[matMenuTriggerFor\]="emptyTypesMenu">/, 'khung rỗng: MỘT nút menu');
  assert.equal(/\(click\)="openPostService\(\)"/.test(html), false, 'không còn một nút «Thêm dịch vụ» mở hộp không loại');
  assert.match(ts, /serviceTypes = serviceTypesOf\(ctx\.services\)|this\.serviceTypes = serviceTypesOf\(ctx\.services\)/);
  assert.match(ts, /splitRoomType\(ctx\.services, ctx\.elsewhereServices \?\? \[\], this\.serviceTypes\)/);
  assert.match(ts, /splitTypeButtons\(this\.otherTypes, this\.roomButtonShown \? FOLIO_TYPE_BUTTONS_MAX - 1 : FOLIO_TYPE_BUTTONS_MAX\)/, '«Tiền phòng» chiếm một chỗ');
  assert.equal(/'dialog-2xl'\);\s*\}\s*\n\s*openCompensation/.test(ts), false);
  // dòng 47: mũi tên cuối nút menu dùng lớp riêng theo cỡ icon của nút, không còn icon-sm g-ml-1
  assert.equal(/icon-sm g-ml-1/.test(html), false);
  assert.equal((html.match(/<mat-icon class="fo-menuic[^"]*" aria-hidden="true">expand_more<\/mat-icon>/g) ?? []).length, 4, '«Khác (n)» · ghi khác · thu chi khác · khung rỗng («Tiền phòng» không còn menu — dev 2026-12-28)');
  assert.equal(/<g-button[^>]*>(?:(?!<\/g-button>)[\s\S])*?icon-sm/.test(html), false, 'không icon-sm trong g-button');
  assert.match(ts, /\.fo-menuic \{[^}]*font-size: var\(--g-text-lg\); inline-size: 1em; block-size: 1em; line-height: 1;/);
});

test('v2.8: hộp mở từ nút loại — tiêu đề nêu loại, bỏ cột loại; loại một dịch vụ vẫn có cột danh sách; ô tìm luôn có; cỡ hộp xl / 2xl', () => {
  const body = htmlOf('post-service/folio-post-body.component.html');
  const bodyTs = code(raw(DIR, 'post-service', 'folio-post-body.component.ts'));
  const form = code(raw(DIR, 'post-service', 'folio-post-service-form.component.ts'));
  const formHtml = htmlOf('post-service/folio-post-service-form.component.html');
  const main = code(raw(DIR, 'main', 'folio-main.component.ts'));
  assert.match(body, /@if \(!locked\(\)\) \{\s*<nav class="fo-pc__types"/, 'khoá loại ⇒ không cột «Loại dịch vụ»');
  assert.doesNotMatch(body, /single\(\)|showSearch\(\)/, 'không còn nhánh một cột hay ngưỡng ẩn ô tìm');
  assert.match(body, /<section class="fo-pc__services"[^>]*>\s*<div class="fo-pc__search">\s*<ct-textbox plain clearable prefixIcon="search" label="folio\.postCols\.search" class="input-sm mb-0"/, 'cột dịch vụ LUÔN có, mở đầu bằng ô tìm cỡ sm');
  assert.match(body, /label="folio\.postCols\.searchProductLabel" class="input-sm mb-0"/, 'ô tìm sản phẩm cỡ sm');
  assert.match(body, /<mat-action-list class="list-hoverable list-divided fo-pc__svclist">[\s\S]*?<button mat-list-item type="button" class="fo-pc__svc" \[class\.is-active\]="selected\(\)\?\.id === hit\.service\.id"/, 'danh sách chọn của lõi, mục đang chọn .is-active');
  assert.match(body, /ct-textbox plain clearable prefixIcon="search" label="folio\.postCols\.searchProductLabel"/, 'ô tìm SẢN PHẨM ở khối nhập');
  assert.match(body, /\[class\.fo-pc--locked\]="locked\(\)"/);
  assert.match(bodyTs, /imports: \[SharedModule, MatListModule, GEmptyStateComponent, FolioDiscountFieldComponent\]/);
  assert.match(bodyTs, /if \(src\.locked !== null\) return src\.locked;/, 'khoá loại: loại đang mở luôn là loại đã chốt (không «Gần đây»)');
  assert.match(bodyTs, /const pool = this\.locked\(\) \? this\.typeServices\(\) : this\.services\(\);/, 'tìm chỉ trong loại đã chốt');
  assert.match(bodyTs, /\.fo-pc__span-3 \{ grid-column: span 3; \}/);
  assert.match(form, /this\.lockedType = lockedTypeOf\(serviceTypesOf\(ctx\.services\), this\.data\.typeId\);\s*this\.preselectSingle\(\);/);
  assert.match(form, /this\.translate\.instant\('folio\.post\.service\.titleType', \{ type: this\.lockedType\.name \}\)/);
  assert.match(formHtml, /\[lockedType\]="lockedType"/);
  assert.match(main, /openPostService\(typeId\?: number, serviceId\?: number\)[\s\S]*?postBoxModeOf\(this\.serviceTypes, typeId\)[\s\S]*?postBoxPanelOf\(mode\), 'pms-dialog-tall'\)/);
  const vi = JSON.parse(raw(DIR, 'i18n', 'vi.json'));
  const en = JSON.parse(raw(DIR, 'i18n', 'en.json'));
  for (const doc of [vi, en]) for (const v of [doc.folio.post.service.titleType, doc.folio.btn.addServiceType, doc.folio.btn.moreTypes, doc.folio.main.typesLoading, doc.folio.main.typesError, doc.folio.main.typesRetry, doc.folio.postCols.pickServiceLeft]) assert.ok(v, 'khoá vi / en đủ');
});

test('v2.8 dòng 45: bốn hộp D14 theo lưới 4 phần — không còn hàng chia 2 đều lẫn 3 đều; ô chiếm 2 phần dùng .g-col-2 của lõi', () => {
  for (const f of ['post-service/folio-post-body.component.html', 'discount/folio-discount-form.component.html', 'on-behalf/folio-on-behalf-form.component.html']) {
    const html = htmlOf(f);
    assert.equal(/g-form-row--[23]\b/.test(html), false, `${f}: không g-form-row--2 / --3`);
    assert.match(html, /g-form-row--4/, f);
    assert.match(html, /g-col-2/, f);
  }
  const body = htmlOf('post-service/folio-post-body.component.html');
  assert.match(body, /<div class="fo-pc__title">\s*<p class="fo-pc__name">[\s\S]*?<ct-field class="g-col-2" type="select" \[options\]="options\(\)\['useReservationRoomId'\]"/, 'tiêu đề dịch vụ đứng riêng; Phòng phát sinh ở hàng ô của nó');
  assert.match(body, /<ct-field class="g-col-2" type="money" \[options\]="options\(\)\['price'\]"[\s\S]*?<ct-field class="g-col-2" type="money" \[options\]="options\(\)\['quantity'\]"/, 'giá | số lượng = 2+2');
  // [dòng 59 · 61] Chiết khấu là khối chuẩn chung ghim trên dải tiền; dịch vụ thường ghi chú cả hàng, theo sản phẩm «Phòng · Ghi chú» 2+2 ở đầu cột phải.
  assert.match(body, /<app-folio-discount-field \[options\]="options\(\)" \[resetKey\]="discountResetKey\(\)" inline \/>[\s\S]*?<div class="fo-pc__money">/, 'chiết khấu ngay trên dải tiền');
  assert.match(body, /class="g-col-full" type="textarea" \[options\]="options\(\)\['note'\]"/, 'dịch vụ thường: ghi chú cả hàng');
  assert.match(body, /options\(\)\['useReservationRoomId'\][^\n]*\s*@if \(byProduct\(\)\) \{ <ct-field class="g-col-2 mb-0" type="textarea" \[options\]="options\(\)\['note'\]"/, 'theo sản phẩm: phòng · ghi chú 2+2');
  assert.match(body, /<div class="g-form-row--4 fo-pc__pbar">\s*<div class="fo-pc__psearch fo-pc__span-3">/, 'ô tìm món | «Đã chọn» = 3+1');
});

test('Danh sách dòng trong hộp dùng bảng gọn CÓ VIỀN của lõi (dev 2026-12-11): không còn bảng trần g-table, không tắt khung', () => {
  const files = ['adjust-after/folio-adjust-after-form', 'cancel/folio-cancel-form', 'checkout-condition/folio-checkout-condition', 'detail/folio-transaction-detail',
    'move/folio-move-form', 'receipt/folio-receipt-dialog', 'room-charge/folio-room-charge-dialog', 'service-by-room/folio-service-by-room-form'];
  for (const f of files) {
    const html = code(readFileSync(join(DIR, ...`${f}.component.html`.split('/')), 'utf8'));
    assert.equal(/<table/.test(html), false, `${f}: không bảng viết tay`);
    const tables = [...html.matchAll(/<g-simple-table [^>]*>/g)].map((m) => m[0]);
    assert.ok(tables.length > 0 && tables.every((x) => /\sdense\b/.test(x) && !/framed/.test(x)), `${f}: bảng gọn có viền`);
  }
});

test('dev 2026-12-11: hàng trên = tiền dịch vụ (Tiền phòng · nút loại · Ghi khác ▾), hàng dưới = tiền thanh toán; hộp ghi không liệt kê tiền phòng', () => {
  const html = htmlOf('main/folio-main.component.html');
  const bar = html.slice(html.indexOf('class="fo-write"'), html.indexOf('class="fo-filterbtn"'));
  const cut = bar.indexOf('@if (hasRole(data.roleKey.PostPayment))');
  const [top, bottom] = [bar.slice(0, cut), bar.slice(cut)];
  const at = (needle) => top.indexOf(needle);
  assert.ok(at('data-fo="svc-room"') >= 0 && at('data-fo="svc-room"') < at('data-fo="svc-type"') && at('data-fo="svc-type"') < at('data-fo="moreWrite"'), 'thứ tự hàng trên');
  assert.ok(at('data-fo="moreWrite"') < at('data-fo="svc-room-item"'), 'dịch vụ ghi tay của loại tiền phòng nằm trong «Ghi khác ▾» (dev 2026-12-28)');
  assert.doesNotMatch(bottom, /moreWrite|openRoomDue|openCompensation|openDiscount|openServiceByRoom|openAdjustAfter/, 'hàng dưới chỉ còn tiền thanh toán');
  assert.match(bottom, /openPayment\(paymentKind\.Payment\)/);
  const form = code(raw(DIR, 'post-service', 'folio-post-service-form.component.ts'));
  assert.match(form, /this\.elsewhere = \(ctx\.elsewhereServices \?\? \[\]\)\.filter\(\(e\) => e\.route !== 'roomCharge'\);/);
  assert.match(htmlOf('post-service/folio-post-service-form.component.html'), /\[elsewhere\]="elsewhere"/);
});

test('dev 2026-12-25: bảng giao dịch — chân bảng «Tiền DV» lấy từ hàm thuần, cột «Phí» / «Thuế» ghi phần trăm thay cột số tiền «Thuế & phí»', () => {
  const ts = code(raw(DIR, 'main', 'folio-main.component.ts'));
  const html = htmlOf('main/folio-main.component.html');
  const sync = ts.slice(ts.indexOf('private syncFooter('), ts.indexOf('private syncFooter(') + 420);
  assert.match(sync, /const sum = txServiceFooter\(rows\);/, 'tổng do hàm thuần tính (có test riêng)');
  assert.match(sync, /this\.tableFooter = \{ discount: sum\.discount, total: sum\.total \};/, 'chân bảng chỉ có Giảm giá và Tổng');
  assert.match(sync, /key: 'folio\.table\.footerService', params: \{ n: sum\.count \}/, 'n = số dòng dịch vụ');
  assert.doesNotMatch(sync, /rows\.length|reduce\(/, 'không đếm / cộng mọi dòng');
  const cols = ts.slice(ts.indexOf('private buildColumns('), ts.indexOf('private buildColumns(') + 2600);
  const keys = [...cols.matchAll(/\{ key: '(\w+)'/g)].map((m) => m[1]);
  assert.deepEqual(keys, ['sel', 'dateSystem', 'service', 'roomCode', 'quantity', 'price', 'discount', 'feeRate', 'taxRate', 'total', 'createdUserName', 'view'], 'thứ tự cột');
  assert.match(cols, /\{ key: 'feeRate', label: 'folio\.col\.feeRate', headerTooltip: 'folio\.col\.feeRateTip', type: 'number', width: '\d+px', mutedWhenZero: true, value: \(r\) => txRate\(r, r\.serviceRate\), format: \(_v, r\) => txRateText\(r, r\.serviceRate\) \}/, 'Phí: nhãn + chú thích đầu cột + 0% mờ + phần trăm của dòng dịch vụ');
  assert.ok(Number(/key: 'feeRate'[^\n]*?width: '(\d+)px'/.exec(cols)?.[1]) >= 48 && Number(/key: 'taxRate'[^\n]*?width: '(\d+)px'/.exec(cols)?.[1]) >= 54, 'đủ rộng cho tiêu đề «Phí» / «Thuế» (ảnh 2026-12-25: 52 / 48 px làm cắt chữ)');
  assert.equal(JSON.parse(raw(DIR, 'i18n', 'vi.json')).folio.col.feeRate, 'Phí', 'nhãn ngắn; tên đủ «Phí phục vụ (%)» ở chú thích đầu cột');
  assert.match(cols, /\{ key: 'taxRate', label: 'folio\.col\.taxRate', headerTooltip: 'folio\.col\.taxRateTip', type: 'number', width: '\d+px', mutedWhenZero: true, value: \(r\) => txRate\(r, r\.taxRate\), format: \(_v, r\) => txRateText\(r, r\.taxRate\) \}/, 'Thuế: nhãn + chú thích đầu cột + 0% mờ + phần trăm của dòng dịch vụ');
  assert.match(html, /<g-simple-table \[columns\]="columns" \[rows\]="rows"[^>]*\[footer\]="tableFooter" \[footerLabel\]="footerLabel" footerLabelColumn="service">/, 'chân bảng nối đủ: số liệu + nhãn «Tiền DV» + nhãn đặt ở cột Dịch vụ');
  assert.doesNotMatch(ts, /totalTax \+ r\.totalService|taxFeeTip/, 'danh sách không còn số tiền thuế + phí');
  assert.doesNotMatch(html, /gSimpleCell="taxFee"|row\.totalTax|row\.totalService/);
  const width = (k) => Number(new RegExp("key: '" + k + "'[^\\n]*?width: '(\\d+)px'").exec(cols)?.[1]);
  const fixed = keys.reduce((sum, k) => sum + width(k), 0);
  assert.ok(Number.isFinite(fixed) && fixed <= 942, 'tổng bề rộng tối thiểu ' + fixed + ' px ≤ 942 px — mức đã đo vừa ở 1366 trước khi tách cột');
  for (const lang of ['vi', 'en']) {
    const col = JSON.parse(raw(DIR, 'i18n', lang + '.json')).folio.col;
    for (const k of ['feeRate', 'feeRateTip', 'taxRate', 'taxRateTip']) assert.ok(col[k], lang + ': folio.col.' + k);
  }
});
