// =============================================================================
// housekeeping-wiring.test.mjs — canh phần KHÔNG chạy được trong node thuần của module Housekeeping (Buồng phòng): NỐI DÂY giữa service / component / mẫu HTML / route / i18n và hàm thuần:
//   (1) service: baseUrl `/api/main/Housekeeping`, đúng chín đường dẫn riêng, năm lệnh ghi qua mutation pipe (KHÔNG thử lại), đọc qua pipe mặc định; KHÔNG create / edit / delete / export / import;
//   (2) màn chủ: moduleName = controller, hàng chip CHỌN NHIỀU trên cột `housekeepingStatus` đếm qua Count, nút hàng loạt / chọn tất cả / đổi nhanh gác quyền Update, đổi nhanh qua `buildQuickPayload` + `readUpdateOutcome`;
//   (3) M1: thân qua `buildUpdatePayload` với giá trị mong đợi của lần nạp, footer gác quyền Update, nút «Tải lại» khi ERR-STATE; (4) M3 / M4: mã yêu cầu theo nội dung (hành vi ở housekeeping-batch.test.mjs),
//       ngày MỚI đọc lại trước M4, g-simple-table (không <table> tay); (5) route `housekeeping` (= RouterLink sso-105); (6) i18n: mọi khoá `housekeeping.*` dùng trong mã có ở vi + en, hai tệp cùng tập khoá.
//   Giới hạn nói thẳng: kiểm CHUỖI mã nguồn, KHÔNG dựng component / gọi BE; hình dạng thật trên trình duyệt: CHƯA KIỂM.
//   Đột biến thử trên BẢN SAO: đặt `HOUSEKEEPING_WIRING_DIR` (thư mục module) và `HOUSEKEEPING_WIRING_ROUTES` (tệp route).
//   Chạy: `npm run check:unit` hoặc `node --test scripts/tests/housekeeping-wiring.test.mjs`.
// =============================================================================

import test from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import { APP } from './_ts-loader.mjs';

const DIR = process.env.HOUSEKEEPING_WIRING_DIR || join(APP, 'features', 'main', 'housekeeping');
const ROUTES_FILE = process.env.HOUSEKEEPING_WIRING_ROUTES || join(APP, 'features', 'main', 'main.routes.ts');
const code = (text) => text.replace(/<!--[\s\S]*?-->/g, '').replace(/\/\*[\s\S]*?\*\//g, '').replace(/^\s*\/\/.*$/gm, '').replace(/\s\/\/.*$/gm, '');
const read = (...p) => code(readFileSync(join(DIR, ...p), 'utf8'));

const service = read('housekeeping.service.ts');
const list = read('housekeeping.component.ts');
const listHtml = read('housekeeping.component.html');
const edit = read('edit', 'housekeeping-edit.component.ts');
const editHtml = read('edit', 'housekeeping-edit.component.html');
const batch = read('batch', 'housekeeping-batch.component.ts');
const batchHtml = read('batch', 'housekeeping-batch.component.html');
const routes = code(readFileSync(ROUTES_FILE, 'utf8'));

test('service: baseUrl + chín đường dẫn riêng; ghi qua mutation pipe, đọc qua pipe mặc định; không CRUD / Excel', () => {
  assert.match(service, /'\/api\/main\/Housekeeping'/);
  for (const path of ['/Count', '/GetContext', '/SelectAll', '/GetBatch']) {
    assert.match(service, new RegExp(`applyDefaultPipe\\([^;]*'${path}'`), `đọc ${path} qua pipe mặc định`);
  }
  for (const path of ['/Update', '/QuickUpdate', '/BatchUpdate', '/BatchRetry', '/BatchResume']) {
    assert.match(service, new RegExp(`applyMutationPipe\\(this\\.http\\.post<[^>]*>>\\(this\\.url \\+ '${path}'`), `ghi ${path} qua mutation pipe`);
  }
  assert.doesNotMatch(service, /\b(create|edit|delete|exportRequest|importExcel)\s*\(/, 'module KHÔNG Thêm / Sửa CRUD / Xoá / Excel');
});

test('màn chủ: controller, chip chọn nhiều trên housekeepingStatus đếm qua Count, quyền Update gác ghi, đổi nhanh qua hàm thuần', () => {
  assert.match(list, /moduleName = 'Housekeeping'/);
  assert.match(list, /initStatusChips\(\{ param: 'housekeepingStatus', multi: true \}, \(\) => this\.categoryData\?\.\['housekeepingStatuses'\][^,]*, \(p\) => this\.service\.count\(p\)\)/);
  assert.match(list, /for \(const a of \['Index', 'Update'\]\)/, 'fail-closed quyền Index + Update');
  assert.match(list, /bulkBtn\('rule',[^)]*\), \(\) => this\.openBatchForSelected\(\), \{ role: this\.roleKey\.Update \}\)/);
  assert.match(list, /pageBtn\('select_all',[^)]*\), \(\) => this\.openBatchForFilter\(\), \{ role: this\.roleKey\.Update \}\)/);
  assert.match(list, /this\.service\.quickUpdate\(buildQuickPayload\(row, status\)\)/);
  assert.match(list, /readUpdateOutcome\(res\)/);
  assert.match(list, /!this\.hasRole\(this\.roleKey\.Update\)\) return;/, 'đổi nhanh chặn khi thiếu quyền');
  assert.match(list, /housekeepingStatus: x\.housekeepingStatus/, 'lô mang giá trị ĐANG HIỆN làm mong đợi (R-05-03-16)');
  assert.match(list, /'dialog-xl'/);
  assert.match(listHtml, /<ct-choice-group[\s\S]*\(ngModelChange\)="quickSet\(row, \$event\)"/);
  assert.match(listHtml, /\[disabled\]="busyRows\.has\(row\.id\) \|\| !hasRole\(roleKey\.Update\)"/);
  assert.match(listHtml, /<g-status-chips /);
});

test('M1: thân đủ trường với giá trị mong đợi của lần nạp; footer gác Update; Tải lại khi ERR-STATE', () => {
  // Hành vi (đọc lại trước khi ghi, ghi chú người khác, nút giữ hộp) canh bằng thao tác thật ở housekeeping-edit.test.mjs.
  assert.match(edit, /const expected = this\.expected;[\s\S]*this\.service\.update\(buildUpdatePayload\(roomId, value, expected\)\)/, 'mốc chụp cùng lúc với giá trị');
  assert.match(edit, /this\.expected = dto\.housekeepingStatus;/, 'mong đợi = trạng thái của lần nạp gần nhất');
  assert.match(edit, /case 'errState':[\s\S]*return null;/, 'ERR-STATE giữ hộp');
  assert.match(editHtml, /\[roleEdit\]="data\.roleKey\.Update"/);
  assert.match(editHtml, /blockError\?\.kind === 'errState'[\s\S]*\(click\)="reload\(\)"/);
  assert.doesNotMatch(editHtml, /deleteApi/, 'không nút Xoá');
});

test('M3 / M4: mã theo nội dung cho Xác nhận / Thử lại / Tiếp tục, ngày mới đọc lại trước M4, bảng của lõi', () => {
  // Hành vi mã yêu cầu (giữ / đổi mã, mất phản hồi, bảng phát lại) canh bằng thao tác thật ở housekeeping-batch.test.mjs.
  assert.match(batch, /this\.attemptFor\(batchFingerprint\(target, expectedDate, items\)\)/);
  assert.match(batch, /this\.attemptFor\(this\.rowsFingerprint\('retry', null, items\)\)/);
  assert.match(batch, /if \(settlesIntent\(kind\) \|\| kind === 'conflict'\) intent\.settle\(requestId\);\s*else if \(\(res as any\)\?\.status === false\) intent\.reject\(requestId\);/, 'đã nhận bảng (hoặc mã đã dùng) mới khép ý định; từ chối rõ trả lần gửi');
  assert.match(batch, /const context = await this\.loadContext\(\)[\s\S]*ConfirmationDialogComponent[\s\S]*this\.attemptFor\(this\.rowsFingerprint\('resume', newDate, items\)\)[\s\S]*batchResume\(\{ requestId, batchRequestId: this\.rootRequestId, expectedDate: newDate, items \}\)/, 'Tiếp tục: ngày MỚI đọc lại');
  assert.match(batch, /find\(\(b\) => b\.status === BATCH_STOPPED_BY_DAY\)/);
  assert.match(batchHtml, /row\.result === resultKeys\.Error \|\| row\.resultCode === 'ERR-DAY'/, '«Trạng thái hiện tại» cho cả dòng ERR-DAY');
  for (const dlg of [batch, edit]) {
    assert.match(dlg, /protected override onContextChanged\(change: ContextChange\): void \{[\s\S]*?change\.kind !== 'account'[\s\S]*?this\.closed = true;\s*this\.close\(null\);/, 'đổi vai trò ⇒ dừng + đóng hộp (lessons #25)');
  }
  assert.match(list, /if \(payload\?\.truncated\) this\.gSnack\.warn\(/, 'Chọn tất cả bị cắt ⇒ cảnh báo');
  assert.match(batchHtml, /<g-simple-table /);
  assert.doesNotMatch(batchHtml, /<table\b/, 'không <table> tay (CTRL-11)');
});

test('«Lịch sử» của màn lọc đúng đối tượng Housekeeping, nơi máy chủ ghi dòng tóm tắt lô (UI-05-03-9, R-05-03-35)', () => {
  // Máy chủ ghi dòng tóm tắt lô dưới đối tượng «Housekeeping» (HousekeepingBatchTests / HousekeepingBatchConflictTests kiểm bằng LogObjectScope).
  assert.match(list, /override moduleName = 'Housekeeping';/);
  assert.doesNotMatch(list, /historyObjectNames/, 'không ghi đè phạm vi Lịch sử — mặc định = [moduleName]');
  assert.doesNotMatch(batch, /BatchOperation/, 'hộp lô không lọc theo đối tượng dùng chung BatchOperation');
});

test('M3: «Gỡ lô kẹt và chạy tiếp» chỉ hiện sau khi tải lại vẫn Đang chạy, gửi Thử lại bằng mã gốc, chống bấm đúp; «Ngày hệ thống» ở bước chọn', () => {
  // Hành vi (hiện / ẩn, mã mới, dòng gửi) canh bằng thao tác thật ở housekeeping-batch.test.mjs.
  assert.match(batch, /get showUnstick\(\)[\s\S]*?this\.stillRunningAfterReload && hasRunningBatch\(this\.result\)/);
  assert.match(batch, /this\.sendRetry\(UNSTICK_TEXT, retryRows\(this\.result\)\)/);
  assert.match(batch, /private async sendRetry\([\s\S]*?this\.running = true;[\s\S]*?batchRetry\(\{ requestId, batchRequestId: this\.rootRequestId, items \}\)/, 'đặt running TRƯỚC khi gọi (chống bấm đúp) và Retry theo mã gốc');
  assert.match(batchHtml, /@if \(showUnstick\)[\s\S]*?\(click\)="unstick\(\)"/);
  assert.match(batchHtml, /'housekeeping\.batch\.systemDate' \| translate: \{ date: systemDateText \}/);
  assert.match(batch, /case 'conflict':[\s\S]*?housekeeping\.batch\.requestIdConflict/, 'REQUEST_ID_CONFLICT báo lỗi, không báo xanh, không «chưa rõ kết quả»');
});

test('route housekeeping trỏ đúng component', () => {
  assert.match(routes, /path: 'housekeeping',\s*loadComponent: \(\) => import\('\.\/housekeeping\/housekeeping\.component'\)\.then\(c => c\.HousekeepingComponent\)/);
});

test('i18n: mọi khoá housekeeping.* dùng trong mã có ở vi + en; hai tệp cùng tập khoá', () => {
  const leaves = (obj, prefix = '') => Object.entries(obj).flatMap(([k, v]) => (v !== null && typeof v === 'object' ? leaves(v, `${prefix}${k}.`) : [`${prefix}${k}`])).sort();
  const vi = JSON.parse(readFileSync(join(DIR, 'i18n', 'vi.json'), 'utf8'));
  const en = JSON.parse(readFileSync(join(DIR, 'i18n', 'en.json'), 'utf8'));
  const viKeys = leaves(vi);
  assert.deepEqual(viKeys, leaves(en), 'vi và en cùng tập khoá');
  const used = new Set();
  for (const text of [list, listHtml, edit, editHtml, batch, batchHtml]) {
    for (const m of text.matchAll(/'(housekeeping\.[A-Za-z0-9_.-]+)'/g)) if (!m[1].endsWith('.')) used.add(m[1]);
  }
  for (const key of used) assert.ok(viKeys.includes(key), `thiếu khoá ${key}`);
  for (const id of [0, 1, 2, 3, 4]) assert.ok(viKeys.includes(`housekeeping.quickLabel.${id}`), `nhãn đổi nhanh ${id}`);
  for (const r of [0, 1, 2, 3]) assert.ok(viKeys.includes(`housekeeping.batch.result.${r}`), `nhãn kết quả ${r}`);
});
