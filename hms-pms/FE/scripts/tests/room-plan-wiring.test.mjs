// =============================================================================
// room-plan-wiring.test.mjs — canh phần KHÔNG chạy được trong node thuần của Sơ đồ phòng (#29 + decisions #24): NỐI DÂY giữa service / trang / bộ giúp (store · loader · picker · housekeeping) /
//   mẫu HTML / parts / route / i18n và hàm thuần. Màn THẬT sau khi chuyển bản mẫu đã chốt (2026-12-06):
//   (1) service: baseUrl `/api/main/RoomPlan`, tám đường dẫn màn này gọi (api.yaml còn GetCreateContext / SearchPartners, hộp tạo đơn không gọi nữa từ 2026-12-08), đọc qua pipe mặc định, K02 qua mutation pipe; KHÔNG create / edit / delete / Excel;
//   (2) trang + loader: controller, fail-closed hai quyền, GetSummary ‖ GetCalendar rồi GetRooms từng tầng ≤ 4 cùng lúc (`fetchGroups`), bỏ phản hồi cũ / khách sạn khác (`staleRead`), tự nạp chỉ khi
//       tab hiện + không hộp nào mở, KHÔNG ghi đè `search()`; chip lấy Counts, bảng trạng thái lấy DisplayTotals (thiếu ⇒ «—»); mã đơn null = khớp, NO_BOOKING_MATCH ⇒ không nhóm / không nhóm «ngoài tập»;
//   (3) tạo đơn: nút gác CreateReservation, các phòng KHÁC khoảng ngày ⇒ chặn ở dải chọn, mở M5 dialog-2xl (cần thêm Reservation/Index);
//   (4) buồng phòng (CHỈ GỌI, module Housekeeping): QuickUpdate / Update / BatchUpdate / BatchRetry / BatchResume; ba RequestIntent; Hoàn tác = QuickUpdate đảo chiều; nút gác Housekeeping/Update; «Chọn tất cả theo bộ lọc» = gom GetRooms;
//   (5) lưới: parts dùng g-simple-table (KHÔNG <table> tay); KHÔNG còn import từ `features/sample`, thư mục bản mẫu đã xoá, route bản mẫu đã gỡ;
//   (6) M5 · M3 · mở hộp có sẵn · route · i18n như cũ.
//   Giới hạn nói thẳng: kiểm CHUỖI mã nguồn, KHÔNG dựng component / gọi BE; hình dạng thật trên trình duyệt: xem ảnh ui-snap.
//   Đột biến thử trên BẢN SAO: đặt `ROOM_PLAN_DIR` (thư mục module) và `ROOM_PLAN_ROUTES` (tệp route).
//   Chạy: `npm run check:unit` hoặc `node --test scripts/tests/room-plan-wiring.test.mjs`.
// =============================================================================

import test from 'node:test';
import assert from 'node:assert/strict';
import { existsSync, readFileSync } from 'node:fs';
import { join } from 'node:path';
import { APP } from './_ts-loader.mjs';

const DIR = process.env.ROOM_PLAN_DIR || join(APP, 'features', 'main', 'room-plan');
const ROUTES_FILE = process.env.ROOM_PLAN_ROUTES || join(APP, 'features', 'main', 'main.routes.ts');
const code = (text) => text.replace(/<!--[\s\S]*?-->/g, '').replace(/\/\*[\s\S]*?\*\//g, '').replace(/^\s*\/\/.*$/gm, '').replace(/\s\/\/.*$/gm, '');
const raw = (...p) => readFileSync(join(DIR, ...p), 'utf8');
const read = (...p) => code(raw(...p));

const service = read('room-plan.service.ts');
const page = read('room-plan.component.ts');
const pageHtml = read('room-plan.component.html');
const store = read('room-plan.store.ts');
const loader = read('room-plan.loader.ts');
const picker = read('room-plan.picker.ts');
const hk = read('room-plan.housekeeping.ts');
const create = read('create', 'room-plan-create.component.ts');
const createHtml = read('create', 'room-plan-create.component.html');
const detail = read('detail', 'room-plan-room-detail.component.ts');
const detailHtml = read('detail', 'room-plan-room-detail.component.html');
// Ba khối hiển thị của M3 (bản mẫu dev duyệt 2026-12-09 chuyển sang) — canh cùng luật với vỏ hộp.
const detailParts = ['rd-body.component.ts', 'rd-body.component.html', 'rd-head-chips.component.ts', 'rd-reservation-card.component.ts', 'rd-reservation-card.component.html']
  .map((f) => read('detail', f)).join('\n');
const links = read('room-plan.links.ts');
const shared = read('..', '..', 'shared', 'pms-links.ts');
const hkOpen = read('room-plan.hk-open.ts');
const hkResult = read('room-plan.hk-result.ts');
const routes = code(readFileSync(ROUTES_FILE, 'utf8'));
const calendarHtml = read('parts', 'room-plan-calendar.component.html');
const boardHtml = read('parts', 'room-plan-board.component.html');
const PARTS = ['room-plan-calendar.component.ts', 'room-plan-board.component.ts', 'room-plan-hk-button.component.ts', 'room-plan-hk-dialog.component.ts', 'room-plan-hk-result.component.ts', 'room-plan-hk-quick.component.ts', 'rh-body.component.ts', 'rh-status-tiles.component.ts', 'hkr-body.component.ts'];

test('service: baseUrl + ĐÚNG tám đường dẫn đang gọi; đọc qua pipe mặc định, K02 qua mutation pipe; không CRUD / Excel', () => {
  assert.match(service, /'\/api\/main\/RoomPlan'/);
  for (const path of ['/GetContext', '/GetSummary', '/GetRooms', '/GetCalendar', '/SearchRooms', '/GetRoomDetail/', '/CheckRooms']) {
    assert.match(service, new RegExp(`applyDefaultPipe\\(this\\.http\\.get<[^>]*>>\\(this\\.url \\+ '${path}'`), `đọc ${path} qua pipe mặc định`);
  }
  assert.match(service, /applyMutationPipe\(this\.http\.post<[^>]*>>\(this\.url \+ '\/CreateReservation', body\)\)/);
  assert.equal((service.match(/this\.url \+ '/g) ?? []).length, 8);
  assert.doesNotMatch(service, /GetCreateContext|SearchPartners/, 'tra cứu + giá của hộp tạo đơn đi qua service Đặt phòng — không viết lại');
  assert.doesNotMatch(service, /\b(create|edit|delete|exportRequest|importExcel)\s*\(/, 'module KHÔNG Thêm / Sửa CRUD / Xoá / Excel');
  assert.match(service, /getHeaders\(toHttpParams\(query\)\)/, 'mảng truy vấn đi thành khoá lặp');
});

test('trang: controller + fail-closed hai quyền; trang chỉ LẮP RÁP (bộ giúp là @Injectable của trang); không ghi đè search(); đổi khách sạn ⇒ reset + nạp lại ngữ cảnh', () => {
  assert.match(page, /moduleName = 'RoomPlan'/);
  assert.match(page, /modulePrefix = 'room-plan'/);
  assert.match(page, /for \(const a of ROOM_PLAN_ROLE_ACTIONS\) keys\[a\] \?\?= `__no-role-\$\{a\}__`/);
  for (const c of ['RoomPlanService', 'HousekeepingService', 'RoomPlanStore', 'RoomPlanPicker', 'RoomPlanLoader', 'RoomPlanHousekeeping', 'RoomPlanSearch']) {
    assert.match(page, new RegExp(`providers: \\[[^\\]]*\\b${c}\\b`), `${c} cấp theo từng trang (không dùng chung giữa các lần mở)`);
  }
  assert.doesNotMatch(page, /^\s*(override\s+)?search\(\)\s*[:{]/m, 'không ghi đè search() của lớp nền');
  // Lỗi thật bắt được bằng ui-snap (2026-12-06): `super.ngOnInit()` của lớp nền vẽ mẫu ĐỒNG BỘ ⇒ form lọc phải có TRƯỚC (constructor), không dựng sau `super.ngOnInit()`.
  const ctor = page.slice(page.indexOf('constructor(injector: Injector)'), page.indexOf('override initGetRoleKey()'));
  assert.match(ctor, /this\.initForms\(\);/, 'form lọc dựng ở constructor');
  const onInit = page.slice(page.indexOf('override ngOnInit()'), page.indexOf('ngOnDestroy()'));
  assert.doesNotMatch(onInit, /initForms\(\)/, 'ngOnInit không dựng form sau super.ngOnInit()');
  assert.doesNotMatch(page, /this\.service\.get(Summary|Rooms|Calendar)\(/, 'trang không tự gọi API đọc — việc đó ở loader');
  const ctxFn = page.slice(page.indexOf('protected override onContextChanged('), page.indexOf('private entryOf('));
  assert.match(ctxFn, /if \(change\.kind !== 'account'\) return;/, 'danh mục đổi không đặt lại bộ lọc của người dùng (A-83 / A-97)');
  assert.match(ctxFn, /if \(department === this\.loadedDepartment\) \{[^}]*refreshSilently\(\)/, 'cùng khách sạn ⇒ nạp ngầm, GIỮ bộ lọc + lựa chọn');
  assert.match(ctxFn, /this\.loadedDepartment = department;\s*this\.loader\.reset\(\);/, 'khách sạn khác ⇒ xoá + nạp lại ngữ cảnh');
  assert.match(page, /ngOnDestroy\(\): void \{\s*this\.destroyed = true;\s*this\.loader\.dispose\(\);\s*this\.hk\.dispose\(\);/);
  assert.match(pageHtml, /@if \(!hasRole\(roleKey\.Index\)\)/);
});

test('loader: GetSummary ‖ GetCalendar rồi GetRooms từng tầng bằng fetchGroups (≤ 4 cùng lúc); bỏ phản hồi cũ / khách sạn khác; tự nạp chỉ khi tab hiện + không hộp nào mở', () => {
  assert.match(loader, /forkJoin\(\[summary\$, calendar\$\]\)/);
  assert.match(loader, /h\.service\.getSummary\(req\.filter\)/);
  assert.match(loader, /h\.service\.getCalendar\(\{ fromDate: req\.from, days: req\.dayCount, roomTypeIds: req\.filter\.roomTypeIds \}\)/);
  assert.match(loader, /fetchGroups\(seeds, this\.queryOf\(req\), this\.page\$, /, 'mọi tầng đi qua fetchGroups (mặc định ROOM_PLAN_LOAD_CONCURRENCY)');
  assert.doesNotMatch(loader, /fetchGroups\([^)]*,\s*\d+\s*\)/, 'không tự đặt trần khác 4 ở loader');
  const model = read('room-plan.model.ts');
  assert.match(model, /export const ROOM_PLAN_LOAD_CONCURRENCY = 4;/);
  const fetchUtil = read('room-plan-fetch.util.ts');
  assert.match(fetchUtil, /concurrency: number = ROOM_PLAN_LOAD_CONCURRENCY/);
  assert.match(fetchUtil, /mergeMap\(/);
  assert.ok((loader.match(/staleRead\(h\.destroyed/g) ?? []).length >= 4, 'mọi lượt đọc chính so số lượt + khách sạn');
  assert.match(loader, /const seq = \+\+st\.seq;/);
  assert.match(loader, /document\.hidden\) return;/, 'tab ẩn ⇒ không tự nạp');
  assert.match(loader, /!this\.st\.host\.dialog\.openDialogs\.length\) this\.refreshSilently\(\)/, 'tự nạp chỉ khi không hộp nào mở');
  assert.match(loader, /if \(this\.st\.firstLoading \|\| this\.st\.gate\.loading\) return;/, 'không chồng lượt nạp');
  assert.match(loader, /this\.load\(false, true, true, after\)/, 'nạp ngầm: giữ lựa chọn, không mờ, không khung xương');
  const search = read('room-plan.search.ts');
  assert.match(search, /const seq = \+\+st\.searchSeq;/);
  assert.ok((search.match(/staleRead\(h\.destroyed, seq, st\.searchSeq,/g) ?? []).length >= 2, 'Tìm phòng: next + error bỏ lượt cũ');
});

test('dữ liệu thật: chip = Counts; bảng trạng thái = DisplayTotals qua displayTotalsOf (thiếu ⇒ null ⇒ «—»); mã đơn null = khớp; NO_BOOKING_MATCH ⇒ không nhóm tầng / không nhóm ngoài tập', () => {
  assert.match(loader, /displayTotals: displayTotalsOf\(summary\.displayTotals\)/);
  assert.match(loader, /const floors = visibleGroups\(summary\);/);
  assert.match(loader, /if \(!bookingNoMatch\(summary\.bookingResultCode\) && summary\.outOfSetCount > 0\)/, 'lọc đơn không khớp ⇒ ẩn nhóm ngoài tập');
  assert.match(page, /bookingNoMatch\(this\.st\.summary\?\.bookingResultCode\) \? 'room-plan\.bookingNoMatch' : 'room-plan\.noRoomMatch'/);
  assert.match(pageHtml, /\[statusTotals\]="st\.displayTotals"/);
  assert.match(store, /this\.counts = /, 'chip đếm lấy từ Counts của máy chủ');
  const calendar = read('parts', 'room-plan-calendar.component.ts');
  assert.match(calendar, /statusTotals: Record<number, number> \| null = null/);
  assert.match(read('parts', 'room-plan-calendar.component.html'), /hasTotals/, 'API cũ không có DisplayTotals ⇒ ẩn / «—», KHÔNG vỡ');
  assert.match(raw('room-plan-data.util.ts'), /export function bookingMatched([^)]*): boolean {[^}]*null|export function bookingMatched/, 'BookingResultCode null = khớp (test hành vi: room-plan-data.util.test.mjs)');
});

test('trang: «Tạo đơn» gác CreateReservation; phòng KHÁC khoảng ngày ⇒ chặn ở dải chọn (R-05-04-7) rồi mới mở M5 (dialog-2xl); thanh đơn / phòng mở hộp có sẵn', () => {
  assert.match(page, /const plan = this\.picker\.createPlan\(\);/);
  assert.match(page, /if \(!plan \|\| !this\.canCreate \|\| !this\.canReadReservation \|\| !systemDate\) return;/);
  assert.match(page, /get canReadReservation\(\): boolean \{ return this\.hasRole\(reservationRoleKey\(this\.roleContext\)\['Index'\]\); \}/, 'R-05-04-41: hộp đọc ngữ cảnh + giá của Đặt phòng');
  assert.match(pageHtml, /\[disabled\]="!canReadReservation \|\| \(!isHour && !st\.strip\.canCreate\)" \(click\)="openCreate\(\)"/);
  assert.match(pageHtml, /@if \(picked && !canReadReservation\) \{[\s\S]{0,400}room-plan\.noReservationRead/, 'thiếu quyền ⇒ nói lý do nút khoá');
  assert.match(page, /this\.dialog\.open\(RoomPlanCreateComponent, \{ data, autoFocus: false, disableClose: true, panelClass: \['dialog-2xl'\] \}\)/);
  assert.match(picker, /createBlock\(sel\)/);
  assert.match(picker, /block === 'differ' \? t\('room-plan\.selection\.differ'\)/, 'khác khoảng ngày ⇒ câu báo ở dải chọn');
  assert.match(picker, /return \{ summary, tip, error, canCreate: block === '' \};/, 'khác khoảng ngày ⇒ nút Tạo đơn khoá');
  assert.match(picker, /if \(st\.scale === 'hour'\) return this\.hourPlan\(\);/);
  assert.match(picker, /if \(!sel \|\| createBlock\(sel\) !== ''\) return null;/);
  assert.match(pageHtml, /\(click\)="openCreate\(\)"/);
  assert.match(pageHtml, /@if \(st\.isCalendar && canCreate\)/, 'dải chọn + nút Tạo đơn chỉ khi có quyền CreateReservation');
  assert.match(page, /get canCreate\(\): boolean \{ return this\.hasRole\(this\.roleKey\.CreateReservation\)/);
  assert.match(page, /openReservation\(this\.links, bar\.reservationId,/);
  assert.match(page, /this\.dialog\.open\(RoomPlanRoomDetailComponent, \{/);
  assert.match(page, /pageBtn\('add', [^\n]*\{ role: reservationRoleKey\(this\.roleContext\)\['Create'\],/, '«Thêm mới» gác Reservation/Create');
  assert.match(store, /get maxRooms\(\): number \{ return Math\.max\(1, this\.context\?\.maxRoomsPerReservation \?\? 1\); \}/, 'CF-10: thiếu ngữ cảnh ⇒ 1 phòng, không mở');
  assert.doesNotMatch(store + picker, /MAX_SAFE_INTEGER/);
});

test('buồng phòng (CHỈ GỌI module Housekeeping): QuickUpdate / Update / BatchUpdate / BatchRetry / BatchResume; ba RequestIntent; Hoàn tác = QuickUpdate đảo chiều (expected = giá trị vừa đặt)', () => {
  const hkService = code(readFileSync(join(APP, 'features', 'main', 'housekeeping', 'housekeeping.service.ts'), 'utf8'));
  for (const m of ['quickUpdate', 'update', 'batchUpdate', 'batchRetry', 'batchResume', 'getContext']) assert.match(hkService, new RegExp(`\\b${m}\\(`), `service Housekeeping có ${m}`);
  assert.match(page, /providers: \[[^\]]*HousekeepingService/, 'dùng lại service Housekeeping có sẵn — không viết service mới');
  assert.doesNotMatch(raw('room-plan.service.ts'), /Housekeeping/, 'service RoomPlan không chứa lời gọi ghi buồng phòng');
  assert.match(hk, /h\.housekeeping\.quickUpdate\(body\)/);
  assert.match(hkOpen, /ports\.housekeeping\.update\(buildUpdatePayload\(room\.id, \{ housekeepingStatus: value, housekeepingNote: note \}, expected\)\)/);
  assert.doesNotMatch(hk + links + detail, /housekeeping\.update\(|const data: RoomPlanHkDialogData/, 'dữ liệu mở hộp «kèm ghi chú» chỉ dựng ở MỘT chỗ');
  assert.match(hk, /openRoomPlanHkDialog\(h, \{ room: cur, placeText, lockOf: \(r\) => canEditHousekeeping\(r, h\.hkAllowed\)/);
  assert.match(hk, /h\.housekeeping\.batchUpdate\(\{ requestId: attempt\.requestId, targetStatus: value, expectedDate, items \}\)/);
  assert.match(hkResult, /h\.housekeeping\.batchRetry\(\{ requestId: attempt\.requestId, batchRequestId: run\.root, items \}\)/);
  assert.match(hkResult, /h\.housekeeping\.batchResume\(\{ requestId: attempt\.requestId, batchRequestId: run\.root, expectedDate, items \}\)/);
  assert.equal((hk.match(/new RequestIntent\(/g) ?? []).length, 0, 'lô không tự dựng ý định — qua intentFor (theo nội dung)');
  assert.equal((hkResult.match(/new RequestIntent\(/g) ?? []).length, 1, 'MỘT chỗ dựng ý định: intentFor (lessons #22)');
  assert.match(hk, /intentFor\(this\.intents, `\$\{owner\.department\}\|\$\{owner\.account\}\|\$\{content\}`\)/, 'mã còn chờ gắn khách sạn + tài khoản + nội dung (lessons #25)');
  assert.match(hkResult, /intentFor\(retryIntents, content\)[\s\S]*intentFor\(resumeIntents, content\)/, 'thử lại · tiếp tục: ý định RIÊNG của mỗi lô, theo nội dung');
  assert.ok(hk.indexOf('intent.next(') > 0 && hk.indexOf('intent.next(') < hk.indexOf('h.housekeeping.batchUpdate('), 'intent.next TRƯỚC lời gọi lô');
  assert.match(hk, /this\.send\(room, buildQuickPayload\(\{ id: room\.id, housekeepingStatus: from \}, e\.value\), from, false\);/, 'bấm thường: mong đợi = giá trị đang hiện');
  assert.match(hk, /this\.send\(room, undoCommand\(room\.id, justSet, original\), /, 'Hoàn tác = đảo chiều, mong đợi = giá trị vừa đặt (R-05-03-40); hành vi: room-plan-flows.test.mjs');
  assert.match(hk, /ref\.onAction\(\)\.subscribe\(undo\)/);
  assert.match(hk, /row\?\.errorCode === 'ERR-STATE'/);
  assert.match(hk, /row\?\.errorCode === 'ERR-BUSY'/);
  const api = raw('room-plan-hk-api.util.ts');
  assert.match(api, /expectedHousekeepingStatus: justSet|expectedHousekeepingStatus: /, 'lệnh đảo chiều mang giá trị mong đợi');
  assert.match(api, /ERR-DAY/, 'ERR-DAY: dừng cả lô, dòng chưa xử lý còn «chờ»');
  assert.match(hkResult, /housekeeping\.getContext\(\)/, 'Tiếp tục (n): lấy ngày hệ thống MỚI rồi BatchResume');
});

test('buồng phòng: nút gác Housekeeping/Update (không quyền ⇒ khoá + MỘT g-note); phòng Hỏng không nút / nhãn / ô tích; «Chọn tất cả theo bộ lọc» = gom GetRooms, bỏ Hỏng / ngoài tập', () => {
  assert.match(page, /this\.hkAllowed = this\.hasRole\(housekeepingRoleKey\(this\.roleContext\)\['Update'\]\);/);
  assert.match(pageHtml, /@if \(!hkAllowed\) \{\s*<div class="g-note g-note--info rp-note" role="status">[\s\S]{0,200}room-plan\.hk\.readOnlyNote/, 'MỘT g-note «Bạn chỉ xem được buồng phòng»');
  assert.match(pageHtml, /\[disabled\]="!!st\.batch \|\| !!st\.resending \|\| !hkAllowed"/, 'nút đổi hàng loạt khoá khi thiếu quyền / khi một lệnh lô còn đang chạy');
  assert.match(hk, /canEditHousekeeping\(room, h\.hkAllowed\)/);
  assert.match(picker, /gatherRooms\(seeds, queryOf, page\$, ROOM_PLAN_LOAD_CONCURRENCY\)/);
  assert.match(picker, /const picked = selectableOf\(rooms, h\.hkAllowed\);/);
  assert.match(picker, /if \(st\.batch \|\| this\.gathering \|\| !h\.hkAllowed\) return;/);
  assert.match(picker, /const groups = Object\.values\(st\.groups\);[\s\S]{0,400}groups\.map\(\(g\) => \(\{ key: g\.key/, 'chỉ các tầng trong tập — nhóm ngoài tập không được gom');
  assert.match(raw('room-plan-data.util.ts'), /selectableOf[\s\S]{0,400}canEditHousekeeping/, 'Hỏng / ngoài tập bị loại bằng đúng hàm khoá của hàng đơn');
  assert.match(calendarHtml, /app-room-plan-hk-button/);
  assert.match(boardHtml, /app-room-plan-hk-quick/);
});

test('lưới: parts dùng g-simple-table của lõi (KHÔNG <table> tay), ô tích chọn phòng ở Bảng phòng có nhãn đọc (aria-label); lưới tầng cũ đã bỏ; bảng trạng thái ở Lịch dùng ct-checkbox', () => {
  assert.doesNotMatch(calendarHtml + boardHtml + pageHtml, /<table[\s>]/, 'không bảng viết tay');
  assert.match(calendarHtml, /<g-simple-table class="rp-cal"/);
  assert.match(calendarHtml, /<ct-checkbox class="rp-fpanel__row"/, 'bảng trạng thái dùng control lõi (CTRL-04), không mat-checkbox thô');
  assert.doesNotMatch(calendarHtml + boardHtml, /<mat-checkbox[s>]/);
  assert.match(boardHtml, /<input type="checkbox"[^>]*[attr.aria-label]/, 'ô tích chọn phòng có nhãn đọc');
  assert.match(boardHtml, /<g-simple-table [^>]*\[trackBy\]="trackRoom"/);
  // Lỗi thật bắt được bằng ui-snap (2026-12-06, 1366): bảng gọn khai tổng rộng > khung ⇒ cột «Ghi chú» (không khai độ rộng) còn 2px, chữ tràn đè «Đổi nhanh».
  const boardTs = raw('parts', 'room-plan-board.component.ts');
  const cols = boardTs.slice(boardTs.indexOf('readonly compactColumns'), boardTs.indexOf('];', boardTs.indexOf('readonly compactColumns')));
  const remTotal = [...cols.matchAll(/width: '([0-9.]+)rem'/g)].reduce((n, m) => n + Number(m[1]), 0);
  assert.ok(remTotal > 0 && remTotal <= 53, `tổng cột khai sẵn ${remTotal}rem phải để chỗ cho cột Ghi chú ở 1366 (≈ 938px = 58rem)`);
  assert.match(boardHtml, /g-text--truncate rp-compact__note/, 'ghi chú gọn có lớp block để cắt «…»');
  assert.match(raw('parts', 'room-plan-board.component.scss'), /.rp-compact__note { display: block;/);
  assert.match(pageHtml, /<app-room-plan-calendar /);
  assert.match(pageHtml, /<app-room-plan-board /);
  assert.equal(existsSync(join(DIR, 'parts', 'room-plan-group.component.ts')), false, 'lưới tầng cũ đã thay bằng Bảng phòng + Lịch');
  for (const f of PARTS) assert.ok(existsSync(join(DIR, 'parts', f)), `có parts/${f}`);
  assert.doesNotMatch(read('parts', 'room-plan-calendar.component.ts') + read('parts', 'room-plan-board.component.ts'), /HttpClient|RoomPlanService|HousekeepingService/, 'parts chỉ @Input / @Output — không gọi API');
});

test('bản mẫu đã chuyển (UL35): không import từ features/sample, thư mục bản mẫu xoá, route bản mẫu gỡ, không còn nút «Bản mẫu» / ?state= / ?autoRefresh=', () => {
  const sampleDir = join(APP, 'features', 'sample', 'room-plan');
  assert.equal(existsSync(sampleDir), false, 'thư mục features/sample/room-plan đã xoá');
  const sampleRoutes = code(readFileSync(join(APP, 'features', 'sample', 'sample.routes.ts'), 'utf8'));
  assert.doesNotMatch(sampleRoutes, /room-plan/, 'route bản mẫu Sơ đồ phòng đã gỡ');
  const files = [page, pageHtml, store, loader, picker, hk, ...PARTS.map((f) => read('parts', f)), read('room-plan.host.ts'), read('room-plan-data.util.ts'), read('room-plan-fetch.util.ts'), read('room-plan-hk-api.util.ts')].join('\n');
  assert.doesNotMatch(files, /features\/sample|\.\.\/sample\//, 'không import từ bản mẫu');
  assert.doesNotMatch(files, /autoRefresh|room-plan\.sample|Bản mẫu/i);
  assert.doesNotMatch(pageHtml + page, /queryParam[^\n]*['"]state['"]|get\('state'\)/, 'không còn ?state= (trạng thái giả)');
  // Bản mẫu hộp «Tạo đơn» (dev chốt 2026-12-08) cũng đã chuyển: thư mục + route gỡ, hộp thật không nhập từ bản mẫu
  assert.equal(existsSync(join(APP, 'features', 'sample', 'plan-create')), false, 'thư mục features/sample/plan-create đã xoá');
  assert.doesNotMatch(sampleRoutes, /plan-create/);
  assert.doesNotMatch(create + createHtml, /features\/sample|\.\.\/sample\//);
  // Bản mẫu hộp «Chi tiết phòng» (dev duyệt 2026-12-09) cũng đã chuyển
  assert.equal(existsSync(join(APP, 'features', 'sample', 'room-hk')), false, 'thư mục features/sample/room-hk đã xoá');
  assert.doesNotMatch(sampleRoutes, /room-hk/);
  const hkFiles = ['room-plan-hk-dialog.component.html', 'rh-body.component.html'].map((f) => read('parts', f)).join('\n') + hkOpen;
  assert.doesNotMatch(hkFiles, /features\/sample|\.\.\/sample\/|\.sample-data|Bản mẫu/i);
  assert.doesNotMatch(hkFiles, /housekeeping\.(note|quick)\./, 'chữ của hộp là khoá room-plan.*, không mượn khoá màn Buồng phòng như bản mẫu');
  // Bản mẫu «Kết quả đổi buồng phòng hàng loạt» (dev duyệt 2026-12-09) cũng đã chuyển
  assert.equal(existsSync(join(APP, 'features', 'sample', 'hk-batch-result')), false, 'thư mục features/sample/hk-batch-result đã xoá');
  assert.doesNotMatch(sampleRoutes, /hk-batch-result/);
  const boxFiles = ['hkr-body.component.ts', 'hkr-body.component.html', 'hkr-view.util.ts', 'room-plan-hk-result.component.ts', 'room-plan-hk-result.component.html'].map((f) => read('parts', f)).join('\n') + hkResult;
  assert.doesNotMatch(boxFiles, /features\/sample|\.\.\/sample\/|\.sample-data|Bản mẫu/i);
  assert.equal(existsSync(join(APP, 'features', 'sample', 'room-detail')), false, 'thư mục features/sample/room-detail đã xoá');
  assert.doesNotMatch(sampleRoutes, /room-detail/);
  assert.doesNotMatch(detail + detailHtml + detailParts, /features\/sample|\.\.\/sample\/|\.sample-data|Bản mẫu/i);
});

test('file lớn tách nhỏ: trang chỉ lắp ráp; mọi .ts của module (trừ phần đã chốt UI chuyển nguyên) dưới ~500 dòng', () => {
  const lines = (...p) => raw(...p).split('\n').length;
  for (const f of ['room-plan.component.ts', 'room-plan.store.ts', 'room-plan.loader.ts', 'room-plan.search.ts', 'room-plan.picker.ts', 'room-plan.housekeeping.ts', 'room-plan.host.ts', 'room-plan-data.util.ts', 'room-plan-fetch.util.ts', 'room-plan-hk-api.util.ts', 'room-plan.hk-result.ts', 'parts/hkr-view.util.ts', 'parts/hkr-body.component.ts', 'parts/room-plan-hk-result.component.ts']) {
    assert.ok(lines(f) <= 500, `${f}: ${lines(f)} dòng (> 500)`);
  }
});

test('M5: RequestIntent MỘT lần ở constructor; ghi lần chờ TRƯỚC khi gọi API; khép / trừ theo kết cục; lệnh ĐỦ trường; dừng sau await (lessons #22, #25)', () => {
  const ctor = create.slice(create.indexOf('constructor('), create.indexOf('ngOnInit('));
  assert.match(ctor, /this\.intent = new RequestIntent\(appSessionStorage, pendingKey\('room-plan', this\.roleContext\.accountInfo\?\.id, this\.roleContext\.currentDepartment, 'create'\)\)/);
  assert.equal((create.match(/new RequestIntent\(/g) ?? []).length, 1, 'không sinh mã mới ở chỗ khác');
  const save = create.slice(create.indexOf('async save('));
  const next = save.indexOf('this.intent.next(fingerprintOf(draft))');
  const call = save.indexOf('this.service.createReservation({ ...draft, requestId: attempt.requestId })');
  assert.ok(next > 0 && call > next, 'intent.next TRƯỚC lời gọi');
  assert.match(save, /const draft = buildCreateCommand\(this\.draft\(\), ''\);/);
  assert.match(save, /if \(outcome\.settled\) this\.intent\.settle\(attempt\.requestId\);\s*else if \(outcome\.rejected\) this\.intent\.reject\(attempt\.requestId\);/);
  assert.match(save, /mustStop\(this\.destroyed, dept, this\.roleContext\.currentDepartment, !!this\.dialog\.getDialogById\(UNSAVED_CHANGES_DIALOG_ID\)\)/);
  assert.match(save, /kind === 'dup' && isSameDuplicate\(attempt, false, matches\)/, 'ERR-DUP chỉ coi là xong khi đúng lần đang làm');
  assert.match(save, /if \(kind === 'room'\) this\.data\.onRoomConflict\(\);/, 'ERR-ROOM ⇒ Lịch nạp lại ở nền');
});

test('M5: khoá Lưu tới khi nạp + kiểm xong (lessons #27); luật ô = CÙNG hàm của «Thêm mới»; ô tiền đọc moneyInput (lessons #18)', () => {
  assert.match(create, /if \(this\.loading \|\| !this\.context\) return 'loading';/);
  assert.match(create, /if \(this\.checking \|\| this\.stayPending\) return 'checking';/);
  assert.match(create, /if \(this\.checkErrors\.length\) return 'roomCheck';/);
  for (const [f, re] of [['stayFrom', /stayFrom: \[null, \[Validators\.required/], ['timeIn', /timeIn: \[null, Validators\.required\]/], ['partnerGroupId', /partnerGroupId: \[null, Validators\.required\]/],
    ['partnerId', /partnerId: \[null, Validators\.required\]/], ['ordererFullName', /ordererFullName: \['', \[Validators\.required/], ['paymentId', /paymentId: \[null, \[Validators\.required/]]) {
    assert.match(create, re, `${f} bắt buộc ở FormControl`);
  }
  for (const v of ['ordererPhoneIssue', 'ordererEmailIssue', 'hoursIssue', 'holdUntilIssue', 'beforeSystemDate', 'checkOutNotAfter', 'stayTooLong', 'depositIssue']) assert.ok(create.includes(v + '('), 'luật ô = hàm của «Thêm mới»: ' + v);
  assert.match(create, /return readMoney\(control\?\.value, control\?\.errors\);/);
  assert.match(create, /depositIssue\(readMoney\(control\.value, null\), this\.context\?\.depositServices, null, null\)/, 'luật ô tiền đọc GIÁ TRỊ — ct-money tự gắn moneyInput');
  assert.doesNotMatch(create, /return control\.errors/, 'không trả lại lỗi lượt trước (ô đỏ mãi)');
  // Validate = CHỈ lõi (UL31): nút lưu khoá theo vướng KHÔNG thuộc ô; lỗi ô = validator, bấm lưu ⇒ lõi hiện lỗi + nhảy tới ô lỗi đầu
  assert.match(createHtml, /\[disabled\]="busy \|\| blockKey !== null" \[loading\]="saving === 'close'" \(click\)="save\(false\)"/);
  assert.match(createHtml, /\[disabled\]="busy \|\| blockKey !== null" \[loading\]="saving === 'open'" \(click\)="save\(true\)"/);
  assert.match(create, /const forms = \[this\.form, \.\.\.this\.rows\.map\(\(r\) => r\.form\)\];\s*if \(forms\.some\(\(f\) => f\.invalid\)\) \{ await revealInvalidFields\(forms, this\.host, this\.cdr, this\.destroyed\); return; \}/);
  assert.doesNotMatch(create, /focusFirstInvalid\(|\.focus\(\)|autoFocus: true/, 'không tự đặt con trỏ / không bản sao reveal');
  assert.ok(!/get errorKey\(/.test(create), 'không getter «lỗi đầu»');
  assert.match(createHtml, /type="money" \[options\]="controlOptions\.depositAmount" \[maxDecimals\]="0"/);
  // Hai ô tìm của «Thêm mới»: URL TUYỆT ĐỐI qua getter của service Đặt phòng
  assert.match(createHtml, /<ct-select-for-api data-field="partnerGroupId" #groupPicker \[dataSource\]="groupApiUrl"/);
  assert.match(createHtml, /<ct-select-for-api data-field="partnerId" #partnerPicker \[dataSource\]="partnerApiUrl"/);
  assert.match(create, /get partnerApiUrl\(\): string \{ return this\.reservations\.partnerSearchUrl; \}/);
  // Cũ của hộp trước 2026-12-08 không còn: Trẻ em · Em bé · Màu khách đoàn
  assert.doesNotMatch(createHtml, /childrens|babies|colorVisitors/);
});

test('M5 đặt cọc (R-05-04-38): ghi tiền cần thêm Reservation/Create — thiếu quyền ⇒ ẩn khối, không kiểm ô ẩn, lệnh không mang cọc', () => {
  assert.match(create, /this\.depositRole = reservationRoleKey\(this\.roleContext\)\['Create'\];/);
  assert.match(create, /get canDeposit\(\): boolean \{ return this\.hasRole\(this\.depositRole\); \}/);
  assert.match(create, /if \(!this\.form \|\| !this\.canDeposit\) return null;/);
  const from = createHtml.indexOf('@if (canDeposit) {');
  const to = createHtml.indexOf('@let s = summary;');
  assert.ok(from > 0 && to > from, 'có cổng @if (canDeposit)');
  for (const f of ['depositAmount', 'depositServiceId', 'depositPaymentRef']) {
    assert.ok(createHtml.slice(from, to).includes(`controlOptions.${f}"`), `${f} nằm trong cổng quyền`);
    assert.equal(createHtml.split(`controlOptions.${f}"`).length - 1, 1);
  }
  assert.match(create, /const deposit = this\.canDeposit && this\.depositRead\(\)\.kind === 'ok';/);
});

test('M3 + mở hộp có sẵn: GetRoomDetail, KHÔNG tự ghi Khoá / Mở khoá (nút «Khoá phòng…» chỉ MỞ hộp của RoomBlock — dev 2026-12-24 D6b); hộp đơn / form tạo đơn / buồng phòng là component CÓ SẴN của MOD-06 / #30', () => {
  assert.match(detail, /this\.service\.getRoomDetail\(this\.data\.id\)/);
  assert.doesNotMatch(detailHtml + detail, /\b(lock|unlock|Lock|Unlock)\s*\(/, 'không tự gọi Khoá / Mở khoá — việc ghi do hộp của RoomBlock lo (R-05-02-28)');
  assert.doesNotMatch(detailParts, /\(click\)="[^"]*\b(lock|unlock|Lock|Unlock)\b|\b(unlock|Unlock|lockRoom|unlockRoom)\s*\(/, 'khối hiển thị cũng không có nút Khoá / Mở khoá');
  assert.doesNotMatch(detailParts, /Service\b[^\n]*inject|HttpClient|\.subscribe\(/, 'khối hiển thị thuần: không gọi API');
  assert.match(detailHtml, /<app-rd-head-chips title-suffix \[room\]="r" \/>/, 'pill trạng thái ở đầu hộp (khe title-suffix)');
  assert.match(detailHtml, /<app-rd-body [^>]*\(retry\)="reload\(\)" \(openOrder\)="openOrder\(\$event\)" \(copyReference\)="copyReference\(\$event\)" \/>/);
  assert.equal((detailHtml.match(/<g-button/g) ?? []).length, 1, 'chân hộp chỉ «Đóng»');
  const bodyScss = read('detail', 'rd-body.component.scss');
  assert.match(bodyScss, /block-size: max\(14rem, min\(29rem, /, 'thân cao cố định CÓ SÀN (màn thấp / phóng to thì hộp cuộn, không co về 0)');
  assert.match(bodyScss, /\.g-badge\.rd__tag \{[^}]*white-space: normal;[^}]*overflow-wrap: anywhere;/, 'nhãn ghi chú nâng cao dài xuống dòng');
  assert.match(detailParts, /class="g-badge rd__tag"/);
  assert.match(read('detail', 'rd-head-chips.component.scss'), /@include rp\.tones;/, 'pill dùng chung lớp tông của sơ đồ');
  // A-238: hộp đơn là lối tắt DÙNG CHUNG (`shared/pms-links.ts`) — Sơ đồ phòng không giữ bản thứ hai.
  assert.match(links, /from '\.\.\/\.\.\/shared\/pms-links'/);
  assert.match(shared, /import\('\.\.\/main\/reservation\/detail\/reservation-detail\.component'\)/);
  assert.doesNotMatch(links, /function openReservation\(|ReservationDetailComponent/);
  assert.match(links, /from '\.\.\/reservation\/create\/reservation-create-form\.component'/);
  assert.doesNotMatch(links + detail, /HousekeepingEditComponent|housekeeping-edit/, 'hộp Chi tiết phòng mở hộp CỦA SƠ ĐỒ (UI-05-03-12); hộp của màn Buồng phòng không dùng ở module này');
  assert.match(links, /openRoomPlanHkDialog\(ports,/);
  assert.match(shared, /if \(!reservationId \|\| !host\.hasRole\(roleKey\['Detail'\]\)\) return false;/, 'hộp đơn gác Reservation/Detail');
  assert.match(links, /if \(!room\.id \|\| !host\.hasRole\(roleKey\['Index'\]\)\) return false;/, 'hộp buồng phòng gác Housekeeping/Index');
  assert.match(shared, /roleKeyOf\(roleContext, controller, action\) \?\? `__no-role-\$\{controller\}-\$\{action\}__`/, 'quyền module khác fail-closed');
});

test('M3 ct-info trong thẻ nhóm: BA thẻ (đơn · khoá phòng · vị trí) đều layout="inline", KHÔNG bordered / table / stacked / dense — cấm khung lồng khung (ui-design.md 0b #22; kinds/detail-dialog.md)', () => {
  const tags = [...detailParts.matchAll(/<ct-info\b[^>]*>/g)].map((m) => m[0]);
  assert.equal(tags.length, 3, 'hộp M3 có đúng ba ct-info: thẻ đơn (dùng cho mỗi phòng-đơn) · khoá phòng · vị trí');
  for (const tag of tags) {
    assert.match(tag, /\blayout="inline"/, `ct-info trong thẻ nhóm phải inline: ${tag}`);
    assert.doesNotMatch(tag, /\bbordered\b|\[bordered\]|layout="(?:table|stacked)"|\bdense\b|\[dense\]/, `không bảng viền / stacked / dense trong thẻ nhóm: ${tag}`);
  }
  assert.match(read('detail', 'rd-reservation-card.component.html'), /<ct-info layout="inline" \[columns\]="2" \[options\]="info\(\)" \/>/, 'thẻ đơn: Nhận | Trả / Người đặt | Đối tác — hai cột');
  assert.match(read('detail', 'rd-body.component.html'), /<ct-info layout="inline" \[columns\]="2" labelWidth="\d+px" \[options\]="lock\.info" \/>/, 'khoá phòng: hai cột, labelWidth theo nhãn dài nhất');
  const lockWidth = Number(/<ct-info layout="inline" \[columns\]="2" labelWidth="(\d+)px" \[options\]="lock\.info"/.exec(read('detail', 'rd-body.component.html'))?.[1]);
  assert.ok(lockWidth >= 132, `labelWidth khoá phòng ${lockWidth}px nhỏ hơn nhãn dài nhất «Ngày dự kiến kết thúc:» (đo Chrome 129,5px) ⇒ giá trị lệch cột`);
  assert.match(read('detail', 'rd-body.component.html'), /<ct-info layout="inline" \[options\]="location\(\)" \/>/, 'vị trí: một cột');
  // Thẻ Buồng phòng GIỮ dựng tay: ct-info không giữ xuống dòng (pre-line) của ghi chú nhiều dòng và không vẽ huy hiệu xuống dòng — hai hành vi dev đã chốt.
  assert.match(read('detail', 'rd-body.component.scss'), /\.rd__note \{[^}]*white-space: pre-line;/);
  assert.match(detailParts, /class="g-status g-status--\{\{ hk\.tone \}\}"/, 'trạng thái buồng phòng vẫn là pill g-status');
});

test('Cỡ hộp mở từ Sơ đồ phòng CÙNG màn Đặt phòng (Reservation #109 W4 / N2): Chi tiết đơn `dialog-fullscreen` (hub v2 cần chiều cao đầy hộp), Tạo đơn `dialog-2xl` (#108)', () => {
  const open = shared.match(/export function openReservation\([\s\S]*?\n\}/)?.[0] ?? '';
  const create = links.match(/export function openReservationCreate\([\s\S]*?\n\}/)?.[0] ?? '';
  assert.ok(open && create, 'tìm thấy hai hàm mở hộp');
  assert.match(open, /host\.dialog\.open\(component, \{[\s\S]{0,300}panelClass: RESERVATION_DIALOG_SIZE/, 'W4: hộp Chi tiết đơn toàn màn hình');
  assert.match(shared, /export const RESERVATION_DIALOG_SIZE = \['dialog-fullscreen'\];/);
  assert.ok(!/dialog-xl/.test(open), 'không còn dialog-xl ở hộp Chi tiết đơn');
  assert.match(create, /host\.dialog\.open\(ReservationCreateFormComponent, \{[\s\S]{0,400}panelClass: \['dialog-2xl'\]/, 'hộp Tạo đơn 2xl (trước chỉ canh ở bộ test Reservation)');
  const list = readFileSync(join(DIR, '..', 'reservation', 'reservation.component.ts'), 'utf8');
  assert.match(list, /this\.dialog\.open\(ReservationDetailComponent, \{[\s\S]*?panelClass: \['dialog-fullscreen'\]/, 'màn Đặt phòng cùng cỡ');
});

test('route `room-plan` (= RouterLink sso-107) nạp lười RoomPlanComponent', () => {
  assert.match(routes, /path: 'room-plan',\s*loadComponent: \(\) => import\('\.\/room-plan\/room-plan\.component'\)\.then\(c => c\.RoomPlanComponent\)/);
});


test('i18n: mọi khoá `room-plan.*` dùng trong mã có ở vi + en; hai tệp cùng tập khoá; họ khoá động đủ giá trị; không còn khoá bản mẫu', () => {
  const vi = JSON.parse(raw('i18n', 'vi.json'));
  const en = JSON.parse(raw('i18n', 'en.json'));
  const flat = (o, p = '') => Object.entries(o).flatMap(([k, v]) => (v && typeof v === 'object' ? flat(v, `${p}${k}.`) : [`${p}${k}`]));
  const viKeys = new Set(flat(vi));
  const enKeys = new Set(flat(en));
  assert.deepEqual([...viKeys].filter((k) => !enKeys.has(k)), [], 'vi có mà en thiếu');
  assert.deepEqual([...enKeys].filter((k) => !viKeys.has(k)), [], 'en có mà vi thiếu');
  assert.deepEqual([...viKeys].filter((k) => k.startsWith('room-plan.sample.')), [], 'khoá riêng của bản mẫu đã xoá');
  for (const gone of ['yes', 'detail.reservations', 'detail.outOfSet', 'detail.rrStatus', 'detail.rentalType']) assert.ok(!viKeys.has(`room-plan.${gone}`), `khoá hết dùng sau bố cục M3 mới: ${gone}`);
  // khoá M3 viết dạng thuộc tính / pipe trong mẫu (không bắt được bằng chuỗi trong nháy đơn ở trên)
  const detailKeys = [...detailParts.matchAll(/(?:title|description|label)[=:]\s*["'](room-plan\.[A-Za-z0-9.]+)["']/g)].map((m) => m[1]);
  assert.ok(detailKeys.length >= 10, 'đọc được khoá dạng thuộc tính của M3');
  assert.deepEqual(detailKeys.filter((k) => !viKeys.has(k)), [], 'khoá thuộc tính của M3 mà vi.json thiếu');
  const parts = ['room-plan-calendar.component.ts', 'room-plan-calendar.component.html', 'room-plan-board.component.ts', 'room-plan-board.component.html', 'room-plan-hk-button.component.ts', 'room-plan-hk-button.component.html',
    'room-plan-hk-dialog.component.ts', 'room-plan-hk-dialog.component.html', 'room-plan-hk-result.component.ts', 'room-plan-hk-result.component.html', 'room-plan-hk-quick.component.ts', 'room-plan-hk.util.ts', 'rh-body.component.ts', 'rh-body.component.html', 'rh-status-tiles.component.ts', 'hkr-body.component.ts', 'hkr-body.component.html', 'hkr-view.util.ts',
    'room-plan-status-filter.util.ts', 'room-plan-bar-tip.util.ts', 'room-plan-counts.util.ts', 'room-plan-hours.util.ts', 'room-plan-load.util.ts', 'room-plan-selection.util.ts', 'room-plan-calendar.util.ts', 'room-plan-board.util.ts'];
  const sources = [page, pageHtml, store, loader, picker, hk, create, createHtml, detail, detailHtml, detailParts, ...parts.map((f) => read('parts', f)), read('room-plan.util.ts'), read('room-plan-hk-api.util.ts'), read('room-plan-data.util.ts'), hkOpen, hkResult].join('\n');
  const used = new Set([...sources.matchAll(/'(room-plan\.[A-Za-z0-9.\-]+[A-Za-z0-9])'/g)].map((m) => m[1]));
  const missing = [...used].filter((k) => !viKeys.has(k));
  assert.deepEqual(missing, [], 'khoá dùng trong mã mà vi.json thiếu');
  const family = (prefix, values) => values.forEach((v) => assert.ok(viKeys.has(`${prefix}.${v}`), `${prefix}.${v}`));
  family('room-plan.display', ['outOfOrder', 'dueOut', 'occupied', 'reserved', 'dirty', 'cleaning', 'clean', 'inspected', 'doNotDisturb', 'unknown']);
  family('room-plan.housekeeping', ['unknown']);   // dev 2026-12-24 (S3): tên trạng thái buồng phòng trong hộp Chi tiết dùng lại họ `room-plan.tile.*` («Sạch», «Đã kiểm»); chỉ còn câu «Không rõ»
  family('room-plan.tile', ['vacant', 'occupied', 'reserved', 'outOfOrder', 'dueOut', 'dirty', 'cleaning', 'clean', 'inspected', 'doNotDisturb', 'urgentClean', 'total']);
  family('room-plan.filter', ['view', 'fromDate', 'days', 'colorMode', 'roomTypeIds', 'zoneIds', 'floorIds', 'bookingReference', 'keyword', 'compact', 'scale']);
  family('room-plan.weekdayShort', ['0', '1', '2', '3', '4', '5', '6']);
  family('room-plan.rrStatus', ['noShow', 'booked', 'cancel', 'checkin', 'checkout']);
  family('room-plan.bar', ['bookingReference', 'onlineCode', 'bookingName', 'partnerName', 'ordererFullName', 'ordererPhone']);   // `arrive` / `leave` của thanh đơn nằm ở họ `room-plan.barTip` (RP-07 đã bỏ bản `bar.*` không dùng)
  family('room-plan.selection', ['differ', 'gap', 'cleared']);
  const util = readFileSync(join(DIR, 'room-plan.util.ts'), 'utf8');
  const body = util.slice(util.indexOf('export function createBlockKey('), util.indexOf('export interface CreateDraftRoom'));
  const errKeys = [...body.matchAll(/return '([a-zA-Z]+)';/g)].map((m) => m[1]);
  assert.deepEqual(errKeys, ['noSystemDate', 'noRooms', 'roomLimit'], 'đọc được các khoá của createBlockKey');
  family('room-plan.create.err', [...errKeys, 'roomCheck']);
});

test('i18n hộp M5: chữ lấy từ bản dịch của «Thêm mới» (reservation.*) —mọi khoá dùng trong hộp và nhãn từng ô có ở vi + en', () => {
  const flat = (o, p = '') => Object.entries(o).flatMap(([k, v]) => (v && typeof v === 'object' ? flat(v, `${p}${k}.`) : [`${p}${k}`]));
  const used = new Set([...(create + createHtml).matchAll(/'(reservation\.[A-Za-z0-9.\-]+[A-Za-z0-9])'|label="(reservation\.[A-Za-z0-9.]+)"/g)].map((m) => m[1] ?? m[2]).filter((k) => k !== 'reservation.form'));
  const ctor = create.slice(create.indexOf('this.form = this.fb.group({'), create.indexOf('ngOnInit('));
  const fields = [...ctor.matchAll(/^      (\w+): \[/gm)].map((m) => m[1]).filter((f) => f !== 'ordererCustomerId' && f !== 'rentalHour');   // rentalHour: công tắc «Thuê theo giờ» (D10) có nhãn riêng room-plan.create.rentalHour (gán ở ngOnInit)
  assert.ok(fields.length >= 20, 'đọc được tên các ô của form');
  for (const lang of ['vi', 'en']) {
    const keys = new Set(flat(JSON.parse(readFileSync(join(DIR, '..', 'reservation', 'i18n', `${lang}.json`), 'utf8'))));
    assert.deepEqual([...used].filter((k) => !keys.has(k)), [], `${lang}: khoá reservation.* hộp dùng mà thiếu`);
    assert.deepEqual(fields.filter((f) => !keys.has(`reservation.form.${f}`)), [], `${lang}: nhãn ô thiếu`);
  }
});

test('M5 quyền giá tay Reservation/SetManualPrice (decisions #11 ĐỔI 2026-12-04): thiếu quyền ⇒ không nút sửa giá, lệnh không mang giá tay; MANUAL_PRICE_FORBIDDEN ⇒ câu i18n ở chân hộp', () => {
  const resModel = code(readFileSync(join(APP, 'features', 'main', 'reservation', 'reservation.model.ts'), 'utf8'));
  assert.match(resModel, /RESERVATION_ROLE_ACTIONS = \[[\s\S]*'SetManualPrice',[\s\S]*\] as const;/, 'hằng quyền Reservation có SetManualPrice');
  assert.match(create, /import \{ reservationRoleKey \} from '\.\.\/room-plan\.links';/);
  assert.match(create, /this\.manualPriceRole = reservationRoleKey\(this\.roleContext\)\['SetManualPrice'\];/);
  assert.match(create, /get canManualPrice\(\): boolean \{ return this\.hasRole\(this\.manualPriceRole\); \}/);
  assert.match(createHtml, /@if \(!isHour && canManualPrice\) \{\s*<g-button [^>]*icon="edit"[^>]*\(click\)="openManual\(row\)"/);
  assert.equal(createHtml.split('openManual(').length - 1, 1, 'không có đường mở giá tay thứ hai');
  assert.match(create, /openManual\(row: RoomPlanCreateRow\): void \{\s*if \(this\.isHour \|\| !this\.canManualPrice\) return;/);
  assert.match(create, /manual: this\.canManualPrice \? r\.manual : null/);
  assert.match(create, /ReservationManualPriceDialogComponent, \{ data, autoFocus: false, panelClass: \['dialog-md'\] \}/, 'hộp giá tay là hộp CÓ SẴN của Đặt phòng');
  const save = create.slice(create.indexOf('async save('));
  assert.match(save, /const text = kind === 'manualForbidden' \? this\.translate\.instant\('room-plan\.create\.manualForbidden'\) : outcome\.message \|\| this\.translate\.instant\('room-plan\.create\.failed'\);/);
  assert.match(save, /roomErrorTarget\(outcome\.field, draft\.rooms\)/, 'Rooms[j] theo thứ tự lệnh ĐÃ GỬI');
  const vi = JSON.parse(raw('i18n', 'vi.json'))['room-plan'].create.manualForbidden;
  const en = JSON.parse(raw('i18n', 'en.json'))['room-plan'].create.manualForbidden;
  assert.match(vi, /không có quyền nhập giá tay/);
  assert.match(en, /permission to enter a manual price/);
  for (const text of [vi, en]) assert.doesNotMatch(text, /lỗi hệ thống|system error|MANUAL_PRICE_FORBIDDEN/i);
});

test('RP-01: nạp lại lỗi mà tầng đã có phòng ⇒ GIỮ phòng cũ (previousOf cùng bộ lọc) + dải «Không làm mới được»; chỉ tầng chưa có phòng mới hiện dòng lỗi', () => {
  assert.match(loader, /const previousOf = \(key: string\)[^\n]*req\.sig === this\.st\.loadedSig \? this\.st\.groupByKey\(key\)/, 'chỉ giữ phòng cũ khi bộ lọc (sig) không đổi');
  assert.match(loader, /fetchGroups\(seeds, this\.queryOf\(req\), this\.page\$, h\.translate\.instant\('room-plan\.loadError'\), undefined, previousOf\)/);
  assert.match(loader, /st\.loadError = hasStaleGroup\(data\) \? 'stale' : null;/, 'lượt xong: còn tầng giữ phòng cũ ⇒ dải lỗi; không ⇒ xoá cờ');
  assert.match(loader, /st\.loadError = hasStaleGroup\(hit\.data\) \? 'stale' : null;/, 'đổi chế độ dùng lại dữ liệu nhớ cũng giữ dải');
  assert.match(pageHtml, /st\.loadError === 'stale'[\s\S]{0,300}room-plan\.load\.failStale[\s\S]{0,200}loader\.retryLoad\(\)/, 'dải «Không làm mới được» + Thử lại ở đầu trang');
  assert.match(boardHtml, /g\.error && !g\.rooms\.length/, 'dòng lỗi + Thử lại ở tầng CHỈ khi tầng chưa có phòng');
  assert.match(read('room-plan-fetch.util.ts'), /kept && kept\.rooms\.length\) return of<RoomPlanGroupView>\(\{ \.\.\.kept, open: true, loading: false, error: '', stale: true \}\)/);
});

test('RP-03 (Validate = CHỈ lõi): hộp buồng phòng — Lưu KHÔNG khoá theo lỗi / chưa đổi; không ghi chú cảnh báo tay; lỗi hiện bằng bộ của lõi (markAllAsTouched + focusFirstInvalid)', () => {
  const dlg = read('parts', 'room-plan-hk-dialog.component.ts');
  const dlgHtml = read('parts', 'room-plan-hk-dialog.component.html');
  assert.match(dlg, /get saveDisabled\(\): boolean \{\s*return this\.loading \|\| !this\.loaded \|\| this\.saving \|\| !this\.lock\.ok;\s*\}/, 'nút khoá chỉ khi đang nạp / chưa đọc được chi tiết (RP2-01) / lưu / không sửa được');
  assert.doesNotMatch(dlg, /get saveDisabled[^}]*(dirty|noteCount|noteMax|invalid)/, 'không khoá theo lỗi hoặc «chưa đổi»');
  assert.doesNotMatch(dlgHtml, /g-field__note--warn/, 'không câu cảnh báo vẽ tay cạnh Validators.maxLength');
  assert.match(dlg, /housekeepingNote: \[\{ value: '', disabled: true \}, noteLengthValidator\]/, 'luật ≤ 500 nằm ở ô (validator; tên khác `noteMax` = số 500 của mẫu)');
  assert.match(dlg, /return noteTooLong\(control\.value\) \? \{ maxlength:/, 'đếm SAU khi cắt đầu cuối (R-05-03-7) bằng hàm của Buồng phòng — hành vi ở RPHK-31…33');
  assert.doesNotMatch(dlg, /Validators\.maxLength/, 'Validators.maxLength đếm chuỗi thô + đặt maxlength native ⇒ sai R-05-03-7');
  assert.match(dlg, /if \(this\.form\.invalid\) \{ void this\.revealErrors\(\); return; \}/);
  assert.match(dlg, /this\.form\.markAllAsTouched\(\);[\s\S]{0,80}await focusFirstInvalid\(this\.host\.nativeElement\)/);
  assert.match(dlg, /focusFirstInvalid \} from '@ui\/dialogs\/dialog-save-flow\/focus-first-invalid'/);
  assert.match(dlg, /if \(!this\.dirty\) \{[^\n]*room-plan\.hk\.noChange[^\n]*this\.dialogRef\.close\(\); return; \}/, 'chưa đổi gì ⇒ không gọi máy chủ, đóng hộp kèm câu «Không có thay đổi»');
  assert.doesNotMatch(dlg, /\.focus\(\)|autoFocus|cdkFocusInitial/, 'không tự đặt con trỏ khi mở');
});

test('hộp «Cập nhật buồng phòng»: đóng khi đổi khách sạn / tài khoản; «Lịch sử» + năm ô; mở dialog-md ở MỘT chỗ; khối trình bày chỉ Input / Output', () => {
  const dlg = read('parts', 'room-plan-hk-dialog.component.ts');
  assert.match(dlg, /this\.roleContext\.changed\$\.pipe\(takeUntilDestroyed\(this\.destroyRef\)\)\.subscribe\(\(\) => this\.dropStale\(\)\);/);
  assert.match(dlg, /sameHotel\(this\.openedDepartment, this\.roleContext\.currentDepartment\)/);
  assert.match(read('parts', 'room-plan-hk-dialog.component.html'), /\[actions\]="headerActions" \[roleCheck\]="hasRole"[\s\S]*<app-rh-body /);
  assert.match(hkOpen, /ports\.dialog\.open\(RoomPlanHkDialogComponent, \{ data, disableClose: true, autoFocus: false, panelClass: 'dialog-md' \}\)/);
  assert.doesNotMatch(read('parts', 'rh-body.component.ts') + read('parts', 'rh-status-tiles.component.ts'), /HttpClient|RoomPlanService|HousekeepingService|MatDialog/, 'khối trình bày chỉ Input / Output');
});

test('RPHK-27 trang truyền cho hộp Chi tiết phòng đường báo lưới khi hộp buồng phòng ghi (cùng hàm với lối từ sơ đồ)', () => {
  assert.match(page, /onChanged: \(\) => this\.loader\.refreshSilently\(\),[\s\S]{0,200}onWritten: \(row: HkRowResult\) => this\.hk\.applyDialogRow\(row\)/);
});

test('RP-06: «Chọn tất cả theo bộ lọc» chặn TRƯỚC khi gom khi quá 1000 phòng (HousekeepingRules.BatchItemsMax) + câu «thu hẹp bộ lọc» ở vi / en', () => {
  assert.match(read('room-plan.model.ts'), /export const ROOM_PLAN_BATCH_MAX = 1000;/);
  const at = picker.indexOf('exceedsBatchMax(groups.map((g) => g.total), ROOM_PLAN_BATCH_MAX)');
  assert.ok(at > 0, 'có kiểm trần');
  assert.ok(at < picker.indexOf('gatherRooms(seeds, queryOf, page$'), 'kiểm trần đứng TRƯỚC lời gọi gom');
  assert.match(picker, /if \(picked\.length > ROOM_PLAN_BATCH_MAX\) \{ this\.tooMany\(picked\.length\); return; \}/, 'kiểm lại sau khi gom');
  assert.match(picker, /h\.gSnack\.warn\(\{ title: h\.translate\.instant\('room-plan\.hk\.selectAllTooMany', \{ max: sentenceNumber\(ROOM_PLAN_BATCH_MAX\), n: sentenceNumber\(n\) \}\) \}\)/);   // số trong câu viết «1.000» (dev 2026-12-24 S2)
  for (const lang of ['vi', 'en']) {
    const j = JSON.parse(raw('i18n', `${lang}.json`));
    assert.match(j['room-plan'].hk.selectAllTooMany, /\{\{max\}\}[\s\S]*\{\{n\}\}/, `${lang}: có {{max}} và {{n}}`);
  }
});

test('RP-04: khoá dòng khung xương lấy số cuối bằng /(\d+)$/ (không phải /(d+)$/ — luôn rơi về mẫu 0)', () => {
  const src = read('parts', 'room-plan-calendar.component.ts');
  const m = /Number\((\/[^/]+\/)\.exec\(key\)/.exec(src);
  assert.ok(m, 'tìm thấy biểu thức tách số ở skeletonBars');
  const re = new RegExp(m[1].slice(1, -1));
  assert.equal(re.exec('skel-f1-7')?.[1], '7');
  assert.equal(re.exec('skel-f12-123')?.[1], '123');
  assert.equal(re.exec('skel-d-dd')?.[1], undefined, 'không có số cuối ⇒ không khớp (rơi về 0)');
  assert.doesNotMatch(src, /\(d\+\)\$/, 'không còn /(d+)$/');
});

test('RP-07: không còn 23 khoá i18n không dùng (đã đối chiếu toàn FE kể cả ghép chuỗi động) ở cả vi lẫn en', () => {
  const dead = ['selection.pending', 'selection.ready', 'selection.stay', 'selectHint', 'selectHintShort', 'zoneHead', 'floorHead', 'outOfSetHead', 'grid.prevPage', 'grid.nextPage', 'grid.flags', 'grid.selectCell',
    'grid.unassignedRow', 'grid.dayHeadWeekend', 'daysOption', 'tilesLabel', 'search', 'occupancyLabel', 'occupancy', 'hk.selectedN', 'scaleLabel', 'bar.arrive', 'bar.leave'];
  for (const lang of ['vi', 'en']) {
    const j = JSON.parse(raw('i18n', `${lang}.json`))['room-plan'];
    for (const k of dead) assert.equal(k.split('.').reduce((o, p) => o?.[p], j), undefined, `${lang}: room-plan.${k} đã bỏ`);
  }
});

test('RP-02: Lịch — `pointerover` gắn NGOÀI vùng Angular (rê chuột khi chưa kéo không gây vòng change detection nào), gỡ ở ngOnDestroy; chỉ vẽ khi đoạn xem trước ĐỔI', () => {
  const cal = read('parts', 'room-plan-calendar.component.ts');
  assert.doesNotMatch(cal, /@HostListener\('pointerover'/, 'không còn HostListener pointerover (mỗi lần rê = một vòng CD cả trang)');
  assert.match(cal, /this\.zone\.runOutsideAngular\(\(\) => this\.host\.nativeElement\.addEventListener\('pointerover', this\.overListener\)\)/);
  assert.match(cal, /this\.host\.nativeElement\.removeEventListener\('pointerover', this\.overListener\)/, 'gỡ bộ nghe khi huỷ');
  assert.match(cal, /onGridOver\(e: PointerEvent\): void \{\s*if \(!this\.drag\) return;/, 'chưa kéo ⇒ không làm gì');
  assert.match(cal, /if \(this\.onFreeEnter\(c\.row, c\.i, e\)\) this\.cdr\.markForCheck\(\);/, 'chỉ đánh dấu vẽ khi xem trước đổi');
  assert.match(cal, /was\.days\.every\(\(day, k\) => day === extent\.days\[k\]\)\) return false;/, 'cùng đoạn xem trước ⇒ không dựng lại');
  for (const ev of ['pointerdown', 'click', 'focusin', 'keydown']) assert.ok(cal.includes(`@HostListener('${ev}'`), `${ev} vẫn là HostListener (mỗi lần bấm / phím là một thao tác thật)`);
});

// Thân MỘT luật CSS không lồng (`sel { … }`, đã bỏ chú thích) + kiểm đủ các khai báo cần có.
const needCss = (css, sel, ...decls) => {
  const body = new RegExp(`${sel.replace(/[.[\]()]/g, '\\$&')} \\{([^}]*)\\}`).exec(css)?.[1] ?? '';
  for (const d of decls) assert.ok(body.includes(d), `${sel} thiếu «${d}»`);
  return body;
};
const scrollDecls = (css) => css.match(/overflow(-[xy])?:\s*(auto|scroll)/g) ?? [];

test('UI-23 (ui-design 0b #23): tab Bảng phòng CUỘN trong khung ở cả HAI chế độ (thẻ ô phòng · Chế độ gọn) — trang đứng yên, chỉ danh sách tầng cuộn', () => {
  const pageScss = read('room-plan.component.scss');
  const boardScss = read('parts', 'room-plan-board.component.scss');
  const boardHtml = read('parts', 'room-plan-board.component.html');
  // (i) lớp lấp khung nhìn của lõi KHÔNG còn phụ thuộc chế độ xem — chỉ còn điều kiện «đã có ngày hệ thống» (trước: chỉ Lịch ⇒ Bảng phòng làm cả trang cuộn)
  const fill = /\[class\.fix-page--fill\]="([^"]*)"/.exec(pageHtml)?.[1] ?? '';
  assert.ok(fill && !/isCalendar/.test(fill), 'fix-page--fill bật cho cả hai chế độ xem (không riêng Lịch)');
  assert.match(fill, /!!st\.systemDate/, 'giữ điều kiện đã có ngày hệ thống (lỗi / chưa có ngày hệ thống: trang tự cao)');
  // chuỗi vỏ trang → khung viền → thân: mỗi mắt xích lấp + co được (min-block-size: 0); khung + thân là cột flex để con lấp tiếp
  needCss(pageScss, '.rp-page', 'flex: 1 1 auto;', 'min-block-size: 0;');
  for (const sel of ['.rp-frame', '.rp-body']) needCss(pageScss, sel, 'flex: 1 1 auto;', 'min-block-size: 0;', 'display: flex;', 'flex-direction: column;');
  // (ii) host của Bảng phòng = MỘT vùng cuộn dọc (thẻ ô phòng lẫn bảng gọn) trong cột flex; ngang bị cắt như trước, thanh cuộn hiện / mất không đổi bề rộng
  const host = needCss(boardScss, ':host', 'display: block;', 'flex: 1 1 auto;', 'min-block-size: 0;', 'overflow-x: hidden;', 'overflow-y: auto;', 'scrollbar-gutter: stable;');
  assert.doesNotMatch(host, /display: (contents|none)/, 'host là hộp thật (display: contents làm mất vùng cuộn)');
  // KHÔNG có vùng cuộn nào khác (cuộn lồng): board chỉ host; trang chỉ `.rp-page` dự phòng (`.rp-frame` / `.rp-rack__row` / bảng gọn không tự cuộn)
  assert.deepEqual(scrollDecls(boardScss), ['overflow-y: auto'], 'board: một vùng cuộn duy nhất');
  assert.deepEqual(scrollDecls(pageScss), ['overflow-y: auto'], 'trang: chỉ `.rp-page` dự phòng cuộn');
  assert.doesNotMatch(boardHtml, /fillHeight|stickyLive|stickyHeader|stickyFooter|stickyStart|stickyEnd/, 'g-simple-table của tầng không có khung cuộn riêng');
  assert.doesNotMatch(boardScss, /max-(block-size|height)\s*:/, 'tầng / bảng gọn không đặt trần chiều cao riêng');
  // sàn khung Bảng phòng (đặt ở KHUNG) + cuộn DỌC dự phòng của `.rp-page` (lõi `.box-sh` overflow ẩn ⇒ không có cuộn trang, phần tràn bị cắt)
  assert.match(pageHtml, /\[class\.rp-frame--board\]="!st\.isCalendar"/, 'khung mang lớp riêng khi xem Bảng phòng');
  const floor = Number(/\.rp-frame--board \{[^}]*min-block-size: ([\d.]+)rem;/.exec(pageScss)?.[1]);
  assert.ok(floor > 0 && floor <= 24, `sàn khung ${floor}rem phải trong (0; 24] — sàn lớn hơn khung ⇒ cắt mất vùng cuộn`);
  needCss(pageScss, '.rp-page:has(> .rp-frame--board)', 'overflow-y: auto;');
  // thanh chọn nhiều phòng (`.rp-bulk`, fixed) phủ đáy vùng cuộn ⇒ host mang `has-bulk` khi có phòng chọn + đệm đáy bằng token lõi (không px cứng)
  assert.match(read('parts', 'room-plan-board.component.ts'), /host: \{ '\[class\.has-bulk\]': 'selected\.size > 0' \}/, 'host gắn has-bulk theo selected');
  needCss(boardScss, ':host(.has-bulk)', 'padding-block-end: calc(var(--g-space-9) + var(--g-space-2));');
  assert.doesNotMatch(pageScss + boardScss, /!important/, 'không !important');
});

test('UI-24 (ui-design 0b #24): Chế độ gọn — MỌI tầng cùng MỘT bộ cột cố định ⇒ các tầng thẳng cột (không ẩn «Ghi chú» theo tầng)', () => {
  const ts = read('parts', 'room-plan-board.component.ts');
  const html = read('parts', 'room-plan-board.component.html');
  // (i) compactOf không lọc / bỏ cột nào: cols của mọi tầng là CHÍNH compactColumns
  const of = /private compactOf\([^)]*\)[^{]*\{([\s\S]*?)\n  \}/.exec(ts)?.[1] ?? '';
  assert.match(of, /cols: this\.compactColumns[,\s]/, 'mọi tầng dùng cùng compactColumns');
  assert.doesNotMatch(of, /\.filter\(\(c\)|hasNote|key !== 'note'/, 'không còn nhánh bỏ cột «Ghi chú» theo tầng (ui-review R-21 cũ)');
  assert.match(html, /\[columns\]="r\.cols"/, 'bảng của tầng nhận cols của dòng');
  assert.match(html, /<g-simple-table [^>]*\sfixed\s/, 'bảng gọn `fixed` THUẦN (không `[fixed]`): cột theo độ rộng khai sẵn, không theo nội dung từng tầng');
  assert.match(html, /<g-simple-table [^>]*class="[^"]*\brp-compact\b/, 'g-simple-table mang `rp-compact` (mốc của luật căn lề ô «Phòng»)');
  // (ii) mọi cột khai sẵn độ rộng tuyệt đối (rem) — TRỪ «Ghi chú» (cột cuối nhận phần còn lại; mọi tầng cùng bộ cột ⇒ cùng bề rộng); không `fill` (sàn của nó nâng bề rộng tối thiểu của bảng)
  const decl = ts.slice(ts.indexOf('readonly compactColumns'), ts.indexOf('];', ts.indexOf('readonly compactColumns')));
  const cols = [...decl.matchAll(/\{ key: '(\w+)'[^}]*\}/g)].map((m) => ({ key: m[1], rem: Number(/width: '([0-9.]+)rem'/.exec(m[0])?.[1] ?? 0), fill: /fill: true/.test(m[0]) }));
  assert.deepEqual(cols.map((c) => c.key), ['pick', 'code', 'roomTypeName', 'displayStatus', 'housekeepingStatus', 'note', 'quick'], 'bộ cột + thứ tự không đổi');
  assert.deepEqual(cols.filter((c) => !c.rem).map((c) => c.key), ['note'], 'chỉ «Ghi chú» không khai độ rộng (rem)');
  assert.equal(cols.filter((c) => c.fill).length, 0, 'không dùng fill');
  // (iii) tổng khai sẵn ≤ 53rem (giữ chỗ cho «Ghi chú» ở 1366): do test «bảng gọn khai tổng rộng» phía trên phủ, không lặp lại.
  // (iv) chữ mã phòng thẳng với tiêu đề: nút chữ sm đệm 12px + viền 1px ⇒ kéo lề trái bằng đúng đệm + viền, đúng ở mọi tầng
  assert.match(html, /gSimpleCell="code"[\s\S]*?<g-button type="text" size="sm" \[attr\.data-rp-room\]/, 'nút mã phòng mang data-rp-room (mốc của luật căn lề)');
  needCss(read('parts', 'room-plan-board.component.scss'), '.rp-compact g-button[data-rp-room]', 'margin-inline-start: calc(-1 * var(--g-space-3) - 1px);');
});
