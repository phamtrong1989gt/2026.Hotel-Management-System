// =============================================================================
// notification-log-reload-1224.test.mjs — canh sửa R8 của review độc lập 2026-12-24 cho Nhật ký thông báo #45 (features/main/notification-log):
//   hộp chi tiết mở với `disableClose: false` có nút «Gửi lại»; Esc / bấm ra ngoài sau khi gửi lại trả `undefined` (không mang cờ) ⇒ lưới cũ KHÔNG nạp lại.
//   Nay hộp báo `onChanged` ngay khi gửi lại xong; lưới nạp lại khi hộp đóng mà đã có gửi lại (nút · Esc · bấm ra ngoài), không nạp khi chỉ xem, không nạp khi hộp đóng vì ĐỔI KHÁCH SẠN.
// Hành vi chạy trên LỚP MÀN THẬT `NotificationLogComponent` + hàm thuần `createDetailCloseTracker` với lớp nền lõi giả, hộp thoại giả (`world.dialogs[i].close(giá_trị)` = lúc hộp đóng)
// (`_cluster-g-harness.mjs`); hộp chi tiết thật (`NotificationLogDetailComponent`) KHÔNG dựng — phần hộp báo `onChanged` canh bằng đọc chuỗi mã (nói thẳng).
// Đột biến thử trên BẢN SAO ngoài cây git: `NOTIFICATION_LOG_DIR` (thư mục module FE).
// Chạy: `node --test scripts/tests/notification-log-reload-1224.test.mjs`.
// =============================================================================

import test, { after, before, beforeEach } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import { NOTI_DIR, destroy, loadScreen, newWorld, openPage } from './_cluster-g-harness.mjs';
import { loadTs } from './_ts-loader.mjs';

const code = (text) => text.replace(/<!--[\s\S]*?-->/g, '').replace(/\/\*[\s\S]*?\*\//g, '').replace(/^\s*\/\/.*$/gm, '').replace(/\s\/\/.*$/gm, '');
const src = (rel) => code(readFileSync(join(NOTI_DIR, rel), 'utf8'));

let util, List, world;
const cleanups = [];

before(async () => {
  world = newWorld();
  const u = await loadTs(join(NOTI_DIR, 'notification-log.util.ts'));
  util = u.mod;
  cleanups.push(u.cleanup);
  const l = await loadScreen(join(NOTI_DIR, 'notification-log.component.ts'), 'NotificationLogComponent');
  List = l.Cls;
  cleanups.push(l.cleanup);
});

after(() => cleanups.forEach((c) => c && c()));

beforeEach(() => {
  world = newWorld();
});

const ROW = { id: 41 };
/** Mở màn rồi mở hộp chi tiết của một dòng; trả `{ page, box, reloads }` — `reloads()` = số lần lưới nạp lại SAU lúc mở hộp. */
function openDetail() {
  const page = openPage(List, world);
  const before = world.searchCount ?? 0;
  page.openDetail(ROW);
  return { page, box: world.dialogs.at(-1), reloads: () => (world.searchCount ?? 0) - before };
}

// ── hàm thuần ──────────────────────────────────────────────────────────────
test('R8 createDetailCloseTracker: nạp lại khi đóng = true HOẶC đã báo gửi lại; đóng vì đổi khách sạn (null) ⇒ không; chỉ xem ⇒ không; mỗi lần mở một bộ nhớ riêng', () => {
  const t = util.createDetailCloseTracker();
  assert.equal(t.shouldReload(undefined), false, 'chỉ xem, Esc');
  assert.equal(t.shouldReload(false), false);
  assert.equal(t.shouldReload(true), true, 'nút Đóng sau khi gửi lại');
  assert.equal(t.shouldReload(null), false, 'đóng vì đổi khách sạn: lưới đã tự nạp');
  t.markChanged();
  assert.equal(t.shouldReload(undefined), true, 'Esc / bấm ra ngoài sau khi gửi lại');
  assert.equal(t.shouldReload(false), true);
  assert.equal(t.shouldReload(null), false, 'đã gửi lại rồi đổi khách sạn: vẫn để lưới tự nạp theo khách sạn mới');
  const other = util.createDetailCloseTracker();
  assert.equal(other.shouldReload(undefined), false, 'không dùng chung cờ giữa hai lần mở');
});

// ── màn thật ───────────────────────────────────────────────────────────────
test('R8: mở hộp chi tiết — dialog-xl, Esc / bấm ra ngoài đóng được, mang id dòng và hàm báo gửi lại', () => {
  const { box } = openDetail();
  assert.equal(box.config.disableClose, false);
  assert.equal(box.config.panelClass, 'dialog-xl');
  assert.deepEqual(box.data.dto, { id: 41 });
  assert.equal(typeof box.data.onChanged, 'function');
});

test('R8: đã gửi lại rồi đóng bằng Esc / bấm ra ngoài (trả undefined) ⇒ lưới nạp lại ĐÚNG MỘT lần', () => {
  const { box, reloads } = openDetail();
  box.data.onChanged();
  box.close(undefined);
  assert.equal(reloads(), 1);
});

test('R8: đã gửi lại rồi đóng bằng nút (trả true) ⇒ nạp lại MỘT lần (hai tín hiệu không nạp đôi)', () => {
  const { box, reloads } = openDetail();
  box.data.onChanged();
  box.close(true);
  assert.equal(reloads(), 1);
});

test('R8: đóng bằng nút trả true dù chưa có tín hiệu onChanged ⇒ vẫn nạp lại (đường cũ giữ nguyên)', () => {
  const { box, reloads } = openDetail();
  box.close(true);
  assert.equal(reloads(), 1);
});

test('R8: chỉ xem rồi đóng (Esc hoặc nút) ⇒ KHÔNG nạp lại lưới (không nháy vô ích)', () => {
  for (const value of [undefined, false]) {
    world = newWorld();
    const { box, reloads } = openDetail();
    box.close(value);
    assert.equal(reloads(), 0, `đóng = ${String(value)}`);
  }
});

test('R8: hộp đóng vì đổi khách sạn (null) ⇒ không nạp thêm (màn đã tự nạp theo khách sạn mới)', () => {
  const { box, reloads } = openDetail();
  box.data.onChanged();
  box.close(null);
  assert.equal(reloads(), 0);
});

test('R8: màn đã rời (huỷ) khi hộp đóng ⇒ không nạp', () => {
  const { page, box, reloads } = openDetail();
  box.data.onChanged();
  destroy(world);
  box.close(undefined);
  assert.equal(reloads(), 0);
  assert.equal(page.destroyed, true);
});

test('R8: mở hộp lần hai không mang cờ của lần một (gửi lại ở hộp 1, hộp 2 chỉ xem ⇒ hộp 2 đóng không nạp)', () => {
  const page = openPage(List, world);
  page.openDetail({ id: 1 });
  const first = world.dialogs.at(-1);
  first.data.onChanged();
  first.close(undefined);
  const afterFirst = world.searchCount;
  page.openDetail({ id: 2 });
  const second = world.dialogs.at(-1);
  second.close(undefined);
  assert.equal(world.searchCount, afterFirst, 'hộp hai chỉ xem ⇒ không nạp');
});

test('R8: nạp lại giữ trang đang xem (searchPage, KHÔNG search ⇒ không về trang 1) và giữ khoảng ngày', () => {
  const page = openPage(List, world);
  page.params.pageIndex = 3;
  page.params.fromDate = '2026-12-01';
  page.params.toDate = '2026-12-10';
  page.openDetail(ROW);
  const box = world.dialogs.at(-1);
  box.data.onChanged();
  box.close(undefined);
  const last = world.calls.filter((c) => c[0] === 'searchPaged').at(-1)[1];
  assert.equal(last.pageIndex, 3);
  assert.equal(last.fromDate, '2026-12-01');
  assert.equal(last.toDate, '2026-12-10');
});

test('R8: thiếu quyền Detail hoặc dòng trống ⇒ không mở hộp', () => {
  const page = openPage(List, world);
  page.openDetail(null);
  assert.equal(world.dialogs.length, 0);
  page.hasRole = () => false;
  page.openDetail(ROW);
  assert.equal(world.dialogs.length, 0);
});

// ── nối dây phía hộp chi tiết ──────────────────────────────────────────────
test('R8 nối dây: hộp chi tiết báo `data.onChanged` qua markChanged ở CẢ hai nơi gửi lại; hộp con chồng báo tiếp lên hộp cha; nút Đóng vẫn trả cờ', () => {
  const ts = src('detail/notification-log-detail.component.ts');
  assert.match(ts, /onChanged\?: \(\) => void \}/, 'kiểu data có onChanged');
  assert.match(ts, /private markChanged\(\): void \{\s*this\.changed = true;\s*this\.data\.onChanged\?\.\(\);\s*\}/);
  assert.match(/private afterResend\([\s\S]*?\n  \}\n/.exec(ts)?.[0] ?? '', /this\.markChanged\(\);/, 'Gửi lại (M3)');
  assert.match(/openResendOther\(\): void \{[\s\S]*?\n  \}\n/.exec(ts)?.[0] ?? '', /this\.markChanged\(\);/, 'Gửi lại tới địa chỉ khác (M4)');
  assert.doesNotMatch(ts, /this\.changed = true;(?![\s\S]{0,40}onChanged)/, 'không còn chỗ ghi cờ riêng lẻ ngoài markChanged');
  assert.match(ts, /NotificationLogDetailComponent, \{ id \}, 'dialog-xl', \(\) => undefined, \{ onChanged: \(\) => this\.markChanged\(\) \}\)/);
  assert.match(ts, /done\(\): void \{ this\.close\(this\.changed\); \}/);
});

test('R8 nối dây: màn dùng createDetailCloseTracker — truyền onChanged, hỏi shouldReload khi đóng, giữ disableClose: false', () => {
  const ts = src('notification-log.component.ts');
  assert.match(ts, /const closing = createDetailCloseTracker\(\);/);
  assert.match(ts, /NotificationLogDetailComponent[^\n]*closing\.shouldReload\(closeData\)[^\n]*\{ onChanged: \(\) => closing\.markChanged\(\) \}, \{ disableClose: false \}\)/);
});
