// =============================================================================
// notification-log-ux-1224.test.mjs — canh các sửa của «dev chốt review UX 2026-12-24» cho Nhật ký thông báo #45 (features/main/notification-log):
//   S1a hộp chi tiết không đưa mã nội bộ lên phần đọc chính: tiêu đề không «#id», dòng nguồn / nối tiếp ghi «Thời điểm · Kênh» (không «#123»), nhà cung cấp + các mã (mẫu, khách, phòng-đơn, hoá đơn, lô, sự kiện)
//   nằm trong nhóm «Chi tiết kỹ thuật» ĐÓNG SẴN; lý do lỗi (errorMessage) vẫn ở nhóm «Kết quả»;  S9b hộp chi tiết và 9 hộp của «Cảnh báo vận hành» đóng được bằng Esc;  S11 chính tả.
// Giới hạn nói thẳng: KHÔNG dựng component / gọi BE / xem trình duyệt — hàm thuần chạy thật, phần nối dây đọc chuỗi mã.
// Đột biến thử trên BẢN SAO ngoài cây git: `NOTIFICATION_LOG_UX_DIR` (thư mục module FE; bản sao giữ `../../shared`).
// Chạy: `node --test scripts/tests/notification-log-ux-1224.test.mjs`.
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync, readdirSync } from 'node:fs';
import { join } from 'node:path';
import { APP, loadTs } from './_ts-loader.mjs';

const DIR = process.env.NOTIFICATION_LOG_UX_DIR || join(APP, 'features', 'main', 'notification-log');
// Bỏ chú thích để chỉ soi MÃ.
const code = (text) => text.replace(/<!--[\s\S]*?-->/g, '').replace(/\/\*[\s\S]*?\*\//g, '').replace(/^\s*\/\/.*$/gm, '').replace(/\s\/\/.*$/gm, '');
const src = (rel) => code(readFileSync(join(DIR, rel), 'utf8'));
const lang = (l) => JSON.parse(readFileSync(join(DIR, 'i18n', `${l}.json`), 'utf8'))['notification-log'];

let u;
const cleanups = [];

before(async () => {
  const a = await loadTs(join(DIR, 'notification-log.util.ts'));
  u = a.mod;
  cleanups.push(a.cleanup);
});

after(() => cleanups.forEach((c) => c && c()));

// ── S1a ────────────────────────────────────────────────────────────────────
test('S1a: nhãn dòng liên kết = «dd/MM/yyyy HH:mm · Kênh»; thiếu phần nào bỏ phần đó; thiếu cả hai ⇒ rỗng (nút dùng chữ chung)', () => {
  assert.equal(u.formatLogTime('2026-12-20T14:05:00'), '20/12/2026 14:05');
  assert.equal(u.formatLogTime('2026-01-02T03:04:59'), '02/01/2026 03:04');
  assert.equal(u.formatLogTime(null), '');
  assert.equal(u.formatLogTime('không phải ngày'), '');
  assert.equal(u.linkedLogLabel('2026-12-20T14:05:00', 'Email'), '20/12/2026 14:05 · Email');
  assert.equal(u.linkedLogLabel('2026-12-20T14:05:00', ''), '20/12/2026 14:05');
  assert.equal(u.linkedLogLabel(null, ' SMS '), 'SMS');
  assert.equal(u.linkedLogLabel(null, null), '');
});

test('S1a nối dây: nút liên kết dùng nhãn «Thời điểm · Kênh» (không #id); tiêu đề đang nạp không #id; nhóm «Chi tiết kỹ thuật» đóng sẵn giữ nhà cung cấp + các mã', () => {
  const html = src('detail/notification-log-detail.component.html');
  assert.doesNotMatch(html, /#\{\{/, 'không còn «#{{ mã }}»');
  assert.match(html, /\{\{ previousLabel \?\? \('notification-log\.detailDialog\.openLinked' \| translate\) \}\}/);
  assert.match(html, /\{\{ followUpLabel \?\? \('notification-log\.detailDialog\.openLinked' \| translate\) \}\}/);
  assert.match(html, /<mat-expansion-panel>[\s\S]*?'notification-log\.section\.technical' \| translate[\s\S]*?\[options\]="techInfo"/);
  assert.doesNotMatch(html, /<mat-expansion-panel [^>]*expanded/, 'đóng sẵn');
  const ts = src('detail/notification-log-detail.component.ts');
  assert.doesNotMatch(ts, /`#\$\{this\.data\.dto\.id\}`/, 'tiêu đề không «#id»');
  assert.match(ts, /linkedLogLabel\(res\.data\.createdDate, res\.data\.channel == null \? '' : this\.channelText\(res\.data\.channel\)\)/);
  // Phần chính (buildInfo) KHÔNG còn dòng mã; nhóm kỹ thuật (buildTech) giữ đủ.
  const main = /private buildInfo\([\s\S]*?\n  \}\n/.exec(ts)?.[0] ?? '';
  const tech = /private buildTech\([\s\S]*?\n  \}\n/.exec(ts)?.[0] ?? '';
  assert.ok(main && tech, 'tìm thấy buildInfo / buildTech');
  for (const k of ['providerCode', 'providerMessageId', 'templateId', 'customerId', 'reservationRoomId', 'eInvoiceId', 'batchId', 'sourceEventId']) {
    assert.doesNotMatch(main, new RegExp(`notification-log\\.${k}`), `${k} không ở phần chính`);
    assert.match(tech, new RegExp(`notification-log\\.${k}`), `${k} ở «Chi tiết kỹ thuật»`);
  }
  for (const k of ['errorMessage', 'reasonName', 'bookingReference']) assert.match(main, new RegExp(`notification-log\\.${k}`), `${k} còn ở phần chính`);
  for (const l of ['vi', 'en']) {
    assert.ok(lang(l).detailDialog.openLinked, `openLinked ${l}`);
    assert.ok(lang(l).section.technical, `section.technical ${l}`);
  }
  assert.equal(lang('vi').section.technical, 'Chi tiết kỹ thuật');
  for (const k of ['templateId', 'reservationRoomId', 'eInvoiceId']) assert.match(lang('vi')[k], /^Mã /, `nhãn ${k} nói rõ là mã`);
});

// ── S9b · S11 ──────────────────────────────────────────────────────────────
test('S9b: hộp chi tiết + hộp của «Cảnh báo vận hành» mở với `disableClose: false` (Esc / bấm ra ngoài đóng được)', () => {
  const list = src('notification-log.component.ts');
  assert.match(list, /NotificationLogDetailComponent[^\n]*\{ disableClose: false \}/);
  const alerts = readdirSync(join(DIR, 'alerts')).filter((f) => f.endsWith('.ts')).map((f) => src(`alerts/${f}`)).join('\n');
  const opened = (alerts.match(/openEditDialog(Any)?\(/g) ?? []).length;
  const relaxed = (alerts.match(/\{ disableClose: false \}\)/g) ?? []).length;
  assert.ok(opened >= 1, 'có hộp mở từ Cảnh báo');
  assert.ok(relaxed >= 1, 'có hộp chỉ xem đóng được bằng Esc');
});

test('S11: chính tả «Xoá / Huỷ» ở bản dịch tiếng Việt', () => {
  assert.doesNotMatch(readFileSync(join(DIR, 'i18n', 'vi.json'), 'utf8'), /[Xx]óa|[Hh]ủy/);
});
