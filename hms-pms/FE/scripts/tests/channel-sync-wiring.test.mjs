// channel-sync-wiring.test.mjs — NỐI DÂY của màn «Đồng bộ phòng trống»: route, quyền, lượt trả về trễ, hỏi khi còn số chưa đẩy, dùng chung khối với bản mẫu.
import test from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import { APP } from './_ts-loader.mjs';

const MAIN = join(APP, 'features', 'main');
const DIR = process.env.CHANNEL_SYNC_DIR || join(MAIN, 'channel-sync');
/** Mã bỏ chú thích — để câu chú thích không làm test xanh hộ. */
const read = (...p) => readFileSync(join(...p), 'utf8').replace(/\r\n/g, '\n').replace(/\/\*[\s\S]*?\*\//g, '').replace(/^\s*\/\/.*$/gm, '').replace(/<!--[\s\S]*?-->/g, '');
const page = read(DIR, 'channel-sync.component.ts');
const html = read(DIR, 'channel-sync.component.html');
const service = read(DIR, 'channel-sync.service.ts');
const log = read(DIR, 'history', 'channel-sync-log.component.ts');
const board = read(DIR, 'parts', 'channel-sync-board.component.ts');

test('route «channel-sync» nạp màn thật, rời trang có guard', () => {
  assert.match(read(MAIN, 'main.routes.ts'), /path: 'channel-sync',[^\n]*\s+loadComponent: \(\) => import\('\.\/channel-sync\/channel-sync\.component'\)[^\n]*\n\s+canDeactivate: \[unsavedChangesGuard\]/);
});

test('quyền: fail-closed; Index mới nạp, Push mới sửa / đẩy, Detail mới xem dữ liệu gửi nhận', () => {
  assert.match(page, /for \(const a of CHANNEL_SYNC_ROLE_ACTIONS\) this\.roleKey\[a\] \?\?= `__no-role-/);
  assert.match(page, /if \(!this\.hasRole\(this\.roleKey\['Index'\]\)\) return;/);
  assert.match(page, /get canPush\(\): boolean \{ return this\.hasRole\(this\.roleKey\['Push'\]\); \}/);
  assert.match(page, /if \(!this\.canPush \|\| this\.locked \|\| this\.reading \|\| this\.reloading\) return;/);
  assert.match(page, /if \(this\.viewer \|\| /);
  assert.match(html, /\[readonly\]="viewer"/);
  assert.match(html, /@if \(!viewer && \(\(read \? driftCount : editedCount\) \|\| hiddenEditedCount\)\)/);
  assert.match(log, /role: this\.roleKey\.Detail/);
  assert.match(log, /if \(!row \|\| !this\.hasRole\(this\.roleKey\.Detail\)\) return;/);
});

test('đọc kênh: lượt trễ (rời màn / đổi khách sạn / đổi khoảng ngày) bị bỏ; không tự gọi lại', () => {
  assert.match(page, /const turn = \+\+this\.readTurn;\s*const stale = \(\): boolean => mustStop\(this\.destroyed, hotel, this\.roleContext\.currentDepartment\) \|\| turn !== this\.readTurn;/);
  assert.match(page, /await firstValueFrom\(this\.service\.readChannel\(\{[^}]*\}\)\);\s*if \(stale\(\)\) return;/);
  assert.match(page, /private clearRangeData\(\): void \{\s*this\.readTurn\+\+;/);
  assert.match(service, /return this\.applyMutationPipe\(this\.http\.post<ApiResponseData<ChannelSyncReadDTO>>\(this\.url \+ '\/ReadChannel'/);
  assert.match(service, /return this\.applyMutationPipe\(this\.http\.post<ApiResponseData<ChannelSyncPushDTO>>\(this\.url \+ '\/Push'/);
});

test('lịch: phản hồi của khách sạn cũ bị bỏ; đổi khách sạn xoá số, đóng hộp', () => {
  assert.match(page, /next: \(res\) => \{\s*if \(hotel !== this\.hotelTurn\) return;/);
  assert.match(page, /this\.hotelTurn\+\+;\s*this\.dialog\.closeAll\(\);\s*this\.clearRangeData\(\);/);
});

test('đầu cột tháng: chỉ còn một, hai ngày thì dùng tên ngắn để không bị cắt chữ', () => {
  assert.match(board, /group: \{ key: this\.monthKey\(day\)/);
  assert.match(board, /return shown < 3 \? 'channel-sync\.monthShort' : 'channel-sync\.monthHead';/);
});

test('đẩy: màn đưa đúng phụ thuộc thật vào chuỗi (hành vi ở channel-sync-push-flow.test.mjs)', () => {
  assert.match(page, /await runPush<ChannelSyncBoardDTO>\(\{\s*stale,\s*shown: \(\) => this\.dto,\s*read: \(\) => this\.readBoard\(\),\s*apply: \(board\) => this\.apply\(board\),\s*targets: \(\) => pushTargets\(this\.rooms\),\s*invalid: \(\) => this\.cellForm\.invalid,/);
  assert.match(page, /confirm: \(targets\) => this\.confirmPush\(targets\),\s*send: \(targets\) => this\.send\(targets, stale\),/);
  assert.match(page, /this\.t\(what === 'mode' \? 'modeChanged' : 'numbersChanged'\) \}\);\s*if \(key\) this\.focusKey\(key\);/);
  assert.match(page, /this\.cdr\.detectChanges\(\);\s*this\.boardView\?\.focusCell\(Number\(roomTypeId\), date\);/);
  assert.equal((page.match(/this\.service\.push\(/g) ?? []).length, 1);
  assert.match(page, /test: this\.testMode, autoMinutes: status\?\.pushEnabled/);
  assert.match(page, /pullStale: status\?\.pullStale === true/);
});

test('đọc lại bảng: được thì xoá lỗi nạp; ngày đã đóng thì về ngày hệ thống', () => {
  assert.match(page, /if \(board\) this\.loadFailed = false;\s*else if \(outcome\.field === 'From' && this\.range\.from\) this\.backToSystemDate\(outcome\.message\);/);
  assert.match(page, /private backToSystemDate\([\s\S]{0,200}?this\.clearRangeData\(\);\s*this\.range = \{ from: null, days: this\.range\.days \};\s*this\.load\(\);/);
});

test('dải về muộn nằm dưới bảng; đóng được; dòng tổng tính lại; loại bỏ ghép mất số tay', () => {
  const boardAt = html.indexOf('<app-channel-sync-board');
  for (const late of ['<app-channel-sync-result', '{{ readError }}', 'channel-sync.loadRangeError']) assert.ok(html.indexOf(late) > boardAt, late);
  assert.match(html, /\(dismiss\)="dismissSummary\(\)"/);
  assert.match(page, /dismissSummary\(\): void \{ this\.pushSummary = null; \}/);
  assert.match(page, /this\.pushSummary = remainingSummary\(this\.pushSummary, this\.outcomes\);/);
  assert.match(page, /dropGoneRooms\(\[this\.typed, this\.outcomes\], dto\.rooms\);/);
});

test('đổi khoảng ngày / đổi khách sạn giữa lượt đẩy: không mở hộp, bỏ kết quả; thanh ngày khoá khi đang hỏi và đang đẩy', () => {
  assert.match(page, /const turn = this\.readTurn;\s*const stale = \(\): boolean => mustStop\(this\.destroyed, hotel, this\.roleContext\.currentDepartment\) \|\| turn !== this\.readTurn;/);
  assert.match(page, /await firstValueFrom\(this\.service\.push\(pushCellsOf\(targets\)\)\);\s*if \(stale\(\)\) return;/);
  assert.match(page, /get locked\(\): boolean \{ return this\.asking \|\| this\.pushing; \}/);
  assert.match(page, /this\.asking = true;\s*this\.syncLock\(\);/);
  assert.match(page, /if \(this\.locked\) this\.form\.disable\(\{ emitEvent: false \}\);/);
  assert.match(page, /this\.form\.invalid \|\| this\.locked \|\| this\.reading/);
  assert.equal((html.match(/\[disabled\]="(!canGoBack \|\| )?locked"/g) ?? []).length >= 3, true);
  assert.match(html, /\[disabled\]="reloading \|\| locked"/);
});

test('kết quả: hỏng một phần không báo thành công; danh sách ô hỏng hiện dưới dòng tổng, bấm thì tới ô; mất kết quả thì nói chưa rõ', () => {
  assert.match(page, /if \(summary\.partial\) this\.gSnack\.error\([^\n]*\n\s*else if \(data\.test\)/);
  assert.match(page, /this\.failures = failureLines\(this\.rooms, this\.outcomes\);/);
  assert.match(html, /<app-channel-sync-result [^>]*\[lines\]="failures\.lines"[^>]*\(pick\)="focusFailed\(\$event\)"/);
  assert.match(page, /this\.boardView\?\.focusCell\(cell\.roomTypeId, cell\.date\)/);
  assert.match(page, /else if \(serverErrorText\(res\)\) this\.readError = this\.t\('pushUnknown'\);/);
  // Lõi điền sẵn «Thực hiện thao tác thành công» vào message khi máy chủ không gửi câu: cảnh báo chỉ lấy ở `warning`.
  assert.match(page, /this\.readError = data\.warning \?\? '';/);
  assert.match(page, /heldOf\(data\.cells, this\.dto\?\.rooms \?\? \[\], data\.warning \?\? ''\)/);
  assert.match(page, /title: data\.warning \|\| this\.t\(summary\.rejected/);
  assert.match(page, /this\.surfaced\.consume\(err\);\s*this\.readError = this\.t\('pushUnknown'\);/);
});

test('nạp khoảng mới: khoá ô khoảng cũ; hỏng thì ô ngày về khoảng đang hiện và có «Thử lại»', () => {
  assert.match(page, /if \(this\.isNewRange\(\)\) this\.cellForm\.disable\(\{ emitEvent: false \}\);/);
  assert.match(page, /if \(!ok && this\.isNewRange\(\)\) \{\s*this\.failedRange = this\.range;\s*this\.range = this\.shown!;/);
  assert.match(page, /this\.form\.patchValue\(\{ fromDate: toDate\(this\.range\.from!\), days: this\.range\.days \}, \{ emitEvent: false \}\);/);
  assert.match(page, /if \(this\.viewer \|\| \(this\.reloading && this\.isNewRange\(\)\)\) this\.cellForm\.disable\(\{ emitEvent: false \}\);\s*else this\.cellForm\.enable\(\{ emitEvent: false \}\);/);
  assert.match(html, /\(click\)="retry\(\)"/);
});

test('số tay ở loại phòng đang ẩn vẫn được nói ra', () => {
  assert.match(page, /get hiddenEditedCount\(\): number \{ return this\.typed\.size - this\.editedCount; \}/);
  assert.match(html, /@if \(hiddenEditedCount\) \{ \{\{ 'channel-sync\.hiddenEdited'/);
});

test('còn số chưa đẩy: đổi khoảng ngày hỏi, đóng tab hỏi, không đồng ý thì trả ô về', () => {
  assert.match(page, /warnBeforeUnload\(this\)/);
  assert.match(page, /if \(!this\.hasUnsavedChanges\(\)\) \{ this\.changeRange\(from, days\); return; \}/);
  assert.match(page, /confirmDiscard\(this\.dialog, this\.translate\)/);
  assert.match(page, /else this\.form\.patchValue\(\{ fromDate: toDate\(shownFrom\), days: this\.range\.days \}, \{ emitEvent: false \}\);/);
});

test('kết cục của ô chỉ mất khi chính ô đó mang số khác số đã gửi', () => {
  assert.match(page, /if \(outcome && outcome\.quantity !== control\.value\) this\.outcomes\.delete\(key\);/);
  assert.match(page, /const value = cellValue\(this\.typed, key, cell\.base\);/);
});

test('đổi ngôn ngữ dựng lại nhãn', () => {
  assert.match(page, /onLangChange\.pipe\(takeUntilDestroyed\(this\.destroyRef\)\)\.subscribe\(\(\) => \{ this\.buildTexts\(\); this\.paint\(\); \}\)/);
  assert.match(log, /onLangChange\.pipe\(takeUntilDestroyed\(this\.destroyRef\)\)\.subscribe\(\(\) => \{\s*this\.buildTexts\(\);/);
});

test('khối dùng chung: lịch theo khoá loại phòng, khung giữ chỗ đọc bất đồng bộ và bỏ lượt khi rời ô', () => {
  assert.match(board, /trackRow = \(_: number, room: ChannelSyncRoom\): number => room\.roomTypeId;/);
  assert.match(board, /leaveCell\(\): void \{\s*clearTimeout\(this\.openTimer\);\s*this\.pending\?\.unsubscribe\(\);/);
  assert.match(board, /setTimeout\(\(\) => this\.hideTip\(\), LEAVE_DELAY_MS\)/);
  const sample = read(APP, 'features', 'sample', 'channel-sync', 'channel-sync.sample.component.ts');
  assert.match(sample, /main\/channel-sync\/parts\/channel-sync-board\.component/);
  assert.match(page, /'\.\/parts\/channel-sync-board\.component'/);
});

test('nhật ký: lọc / phân trang ở máy chủ, cỡ 20 · 50 · 100, ô lọc khoá đúng thuộc tính của lệnh, không cột Khách sạn', () => {
  assert.match(service, /'\/SearchLogs', logQueryOf\(params\)/);
  assert.match(log, /const PAGE_SIZES = \[20, 50, 100\];/);
  const keys = [...log.matchAll(/param: '(\w+)'/g)].map((m) => m[1]).sort();
  assert.deepEqual(keys, ['at', 'message', 'op', 'range', 'result', 'user']);
  assert.doesNotMatch(log, /col\('hotel|select-api/i);
});

test('khung giữ chỗ: sang ô khác thì bỏ lượt đọc của ô trước', () => {
  assert.match(board, /this\.pending\?\.unsubscribe\(\);\s*this\.leaveTip\(\);\s*const load = this\.loadHolds\(\);/);
});

test('«Số ngày đẩy trước»: ô ngoài mốc khoá, bỏ số tay, không đếm số 0; chú giải theo đẩy tự động', () => {
  assert.match(page, /if \(isLocked\(cell\.date, this\.dto\?\.pushUntil\)\) \{ locked\.push\(key\); this\.typed\.delete\(key\); \}/);
  assert.match(page, /else this\.cellForm\.enable\(\{ emitEvent: false \}\);\s*for \(const key of locked\) controls\[key\]\.disable\(\{ emitEvent: false \}\);/);
  assert.match(page, /outcomes: this\.outcomes, pushUntil: this\.dto\?\.pushUntil,/);
  assert.match(page, /c\.push === 0 && !c\.locked/);
  assert.match(html, /\[autoPush\]="status\?\.pushEnabled === true"/);
  const view = read(DIR, 'parts', 'channel-sync-board.component.html');
  assert.match(view, /autoPush\(\) \? 'channel-sync\.legendManual' : 'channel-sync\.legendManualOff'/);
  assert.match(view, /\[class\.is-locked\]="cell\.locked"/);
  assert.match(board, /while \(inputs\[index\]\?\.disabled\) index \+= step;/);
});

test('ngày đầu nhỏ nhất lấy theo máy chủ (bản không nêu ngày), không tự lấy ngày hệ thống', () => {
  assert.match(page, /this\.firstDate = this\.range\.from === null \? dto\.from\.slice\(0, 10\) : this\.firstDate > this\.systemDate \? this\.firstDate : this\.systemDate;\s*this\.minDate = toDate\(this\.firstDate\);/);
  assert.match(page, /today\(\): void \{ this\.pickDate\(this\.firstDate\); \}/);
  assert.match(page, /return iso && this\.firstDate && iso < this\.firstDate \?/);
  assert.match(page, /this\.range\.from > this\.firstDate; \}/);
  assert.match(page, /this\.pickDate\(next < this\.firstDate \? this\.firstDate : next\);/);
});
