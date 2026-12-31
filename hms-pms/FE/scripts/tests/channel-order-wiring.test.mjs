// channel-order-wiring.test.mjs — NỐI DÂY của màn «Đơn từ Hotel Link»: quyền, lượt trả về trễ, hộp lý do, bản mẫu dùng lại đúng khối của màn thật.
import test from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync, readdirSync } from 'node:fs';
import { join } from 'node:path';
import { APP, ROOT } from './_ts-loader.mjs';

const MAIN = join(APP, 'features', 'main');
const DIR = process.env.CHANNEL_ORDER_DIR || join(MAIN, 'channel-order');
/** Mã bỏ chú thích — để câu chú thích không làm test xanh hộ. */
const read = (...p) => readFileSync(join(...p), 'utf8').replace(/\/\*[\s\S]*?\*\//g, '').replace(/^\s*\/\/.*$/gm, '').replace(/<!--[\s\S]*?-->/g, '');
const list = read(DIR, 'channel-order.component.ts');
const detail = read(DIR, 'detail', 'channel-order-detail.component.ts');
const dialog = read(DIR, 'parts', 'channel-order-reason.dialog.ts');
const columns = read(DIR, 'parts', 'channel-order.columns.ts');

test('route «channel-order» nạp màn thật', () => {
  assert.match(read(MAIN, 'main.routes.ts'), /path: 'channel-order',[^\n]*\s+loadComponent: \(\) => import\('\.\/channel-order\/channel-order\.component'\)/);
});

test('quyền: fail-closed, «Kéo ngay» = Pull, xem chi tiết = Detail, việc trên đơn = Handle / Overbook', () => {
  assert.match(list, /for \(const a of CHANNEL_ORDER_ROLE_ACTIONS\) this\.roleKey\[a\] \?\?= `__no-role-/);
  assert.match(list, /role: this\.roleKey\['Pull'\]/);
  assert.match(list, /disabled: this\.pulling \|\| !canPullNow\(this\.status\)/);
  assert.match(list, /if \(!row \|\| !this\.hasRole\(this\.roleKey\['Detail'\]\)\) return;/);
  assert.match(list, /handle: this\.hasRole\(this\.roleKey\['Handle'\]\), overbook: this\.hasRole\(this\.roleKey\['Overbook'\]\)/);
  assert.match(detail, /handle: this\.hasRole\(this\.data\.roleKey\?\.\['Handle'\]\), overbook: this\.hasRole\(this\.data\.roleKey\?\.\['Overbook'\]\)/);
});

test('«Kéo ngay»: không gửi hai lần, kết quả trễ (rời màn / đổi khách sạn) bị bỏ', () => {
  assert.match(list, /if \(this\.pulling \|\| !this\.hasRole\(this\.roleKey\['Pull'\]\)\) return;/);
  assert.match(list, /const res = await firstValueFrom\(this\.service\.pullNow\(\)\);\s*if \(stale\(\)\) return;/);
  assert.match(list, /const stale = \(\) => mustStop\(this\.destroyed, hotel, this\.roleContext\.currentDepartment\) \|\| turn !== this\.pullTurn;/);
  assert.match(list, /this\.pullTurn\+\+;\s*this\.pulling = false;/);
});

test('tình trạng nhận đơn: lượt cũ / khách sạn cũ không ghi đè; đổi khách sạn bỏ nguồn và bộ lọc cũ', () => {
  assert.match(list, /if \(mustStop\(this\.destroyed, hotel, this\.roleContext\.currentDepartment\) \|\| turn !== this\.statusTurn\) return;/);
  assert.match(list, /this\.status = null;\s*this\.sourceOptions = \[\];\s*this\.listData = \[\];\s*this\.setDefaultFind\(\);/);
});

test('đổi ngôn ngữ dựng lại nhãn ô lọc và chip', () => {
  assert.match(list, /onLangChange\.pipe\(takeUntilDestroyed\(this\.destroyRef\)\)\.subscribe\(\(\) => \{\s*this\.buildOptions\(\);\s*this\.searchPage\(\);/);
});

test('hộp lý do: chỉ validator của lõi, lỗi máy chủ về đúng ô, đổi khách sạn thì đóng', () => {
  assert.match(dialog, /reason: \['', \[Validators\.required, notBlank, Validators\.maxLength\(REASON_MAX\)\]\]/);
  assert.match(dialog, /this\.data\.needsBooking \? \[Validators\.required, notBlank/);
  assert.match(dialog, /if \(outcome\.kind === 'field' && placeServerFieldError\(this\.form, outcome\.field, outcome\.message\)\) return null;/);
  assert.match(dialog, /\[jumpToInvalid\]="true"/);
  assert.match(dialog, /!sameHotel\(opened, this\.roleContext\.currentDepartment\)\) this\.close\(\);/);
});

test('hộp lý do: ô nhập trải hết bề ngang hộp', () => {
  assert.match(dialog, /<div class="g-form-row g-form-row--1">[\s\S]*?controlOptions\['reason'\]/);
});

test('lưới: không cột / ô lọc Khách sạn, không select-api; ô lọc khoá đúng thuộc tính của lệnh máy chủ', () => {
  assert.doesNotMatch(columns, /col\('hotel|param: 'hotel/i);
  assert.doesNotMatch(columns, /select-api/);
  const keys = [...columns.matchAll(/param: '(\w+)'/g)].map((m) => m[1]).sort();
  // Khoá lọc đọc từ lệnh tìm của máy chủ; «ArrivalFrom / ArrivalTo» là một ô khoảng ngày «arrival».
  const command = read(ROOT, '..', 'BE', 'Modules', 'App.Modules.PMS', 'Application', 'Command', 'ChannelOrderSearchPagedCommand.cs');
  const server = [...new Set([...command.matchAll(/public [\w<>?]+\?? (\w+) \{ get; set; \}/g)].map((m) => m[1].replace(/(From|To)$/, '')).map((n) => n[0].toLowerCase() + n.slice(1)))].sort();
  assert.ok(server.length >= 5, 'không đọc được lệnh tìm');
  assert.deepEqual(keys, server);
  assert.match(columns, /findDateRange\(\{ compact: true \}\), param: 'arrival'/);
});

test('bản mẫu dùng lại đúng khối của màn thật; mã màn thật không kéo features/sample', () => {
  const sample = process.env.CHANNEL_ORDER_SAMPLE || join(APP, 'features', 'sample', 'channel-order');
  const all = readdirSync(sample).filter((f) => f.endsWith('.ts')).map((f) => read(sample, f)).join('\n');
  for (const block of ['channel-order-cell.component', 'channel-order.columns', 'channel-order-notice.component', 'channel-order-detail-view.component', 'channel-order.actions', 'orderHeaderActions']) {
    assert.ok(all.includes(`main/channel-order/`) && all.includes(block), block);
  }
  for (const f of readdirSync(DIR, { recursive: true }).filter((x) => String(x).endsWith('.ts'))) assert.doesNotMatch(read(DIR, String(f)), /features\/sample|\.\.\/sample\//, String(f));
});

test('hộp lý do: đang gửi thì không đóng được bằng × (Esc / nền do disableClose)', () => {
  assert.match(dialog, /\[canClose\]="canClose"/);
  assert.match(dialog, /readonly canClose = \(\): boolean => !this\.sending;/);
  assert.match(dialog, /this\.sending = true;\s*let res: unknown;/);
  assert.match(dialog, /disableClose: true,/);
});

test('danh sách và hộp chi tiết dùng chung tập đơn đang chạy; hộp dùng móc «đóng hộp không bỏ kết quả»', () => {
  assert.match(list, /done: \(\) => this\.refresh\(\), running: this\.running,/);
  assert.match(list, /listGone: \(\) => this\.destroyed, running: this\.running/);
  assert.match(list, /\}, \(id\) => this\.running\.has\(id\)\);/);
  assert.match(detail, /const running = data\.running \?\? new OrderRunning\(\);/);
  assert.match(detail, /\.\.\.detailHooks\(data, \(\) => this\.closed, \(\) => this\.load\(\)\),/);
  assert.match(detail, /by !== this\.actions && id === this\.data\.dto\.id && !this\.closed\) void this\.load\(\);/);
  assert.match(detail, /const reply = detailReply\(this\.order, res\);\s*this\.order = reply\.order;/);
});

test('cột hành động giữ bề rộng 2 nút + menu dù có thêm nút quay', () => {
  assert.match(columns, /colAction\('114px'\),/);
});

test('«Kéo ngay» đang có lượt khác là thông tin, không phải cảnh báo', () => {
  assert.match(list, /else if \(data\?\.busy\) this\.gSnack\.info\(/);
  assert.match(list, /if \(!verdict\.ok\) this\.gSnack\.warn\(/);
});

test('ô lọc Trạng thái có thêm «Chờ áp» và «Đã có bản mới hơn»; chip thì không', () => {
  assert.match(list, /status: \(\) => this\.statusFilterOptions/);
  assert.match(list, /this\.statusFilterOptions = STATUS_FILTER_ORDER\.map/);
  assert.match(list, /order: \[\.\.\.STATUS_ORDER\] \}, \(\) => this\.statusOptions/);
  assert.match(read(DIR, 'channel-order.util.ts'), /STATUS_FILTER_ORDER: readonly number\[\] = \[\.\.\.STATUS_ORDER, S\.Pending, S\.Superseded\];/);
});

test('hộp chi tiết: khối tiền tham khảo, mã trang bán, người thực hiện', () => {
  const view = read(DIR, 'parts', 'channel-order-detail-view.component.html');
  const code = read(DIR, 'parts', 'channel-order-detail-view.component.ts');
  assert.ok(view.indexOf('sectionRooms') < view.indexOf('sectionMoney') && view.indexOf('sectionMoney') < view.indexOf('sectionLog'));
  assert.match(view, /moneyHint/);
  // Bộ nút đầu hộp: một hàm chung cho hộp thật và bản mẫu.
  assert.match(detail, /return orderHeaderActions\(order, perms,/);
  assert.match(view, /@if \(order\.otaReference\)/);
  assert.match(code, /this\.money = channelMoneyRows\(order\);/);
  assert.match(code, /key: 'userName'.*\|\| '—'/);
});
