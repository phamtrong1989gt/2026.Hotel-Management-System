// =============================================================================
// smooth-dialog.util.test.mjs — test HÀNH VI của «hộp nạp xong mới hiện» `features/shared/smooth-dialog.util.ts` (dev 2026-12-10 «loading mượt hơn»):
//   hộp không gọi API ⇒ hiện ngay; có gọi ⇒ ẩn tới khi xong (kể cả lượt nối sau); quá 400 ms ⇒ hiện luôn; lượt gọi cũ (nạp nền, openWhenReady đã quá giờ)
//   ⇒ không đợi; đóng hộp lúc đang ẩn ⇒ dọn sạch. Cuối: kiểm đã nối vào app.config + styles. Đồng hồ giả.
//   Chạy: `node --test scripts/tests/smooth-dialog.util.test.mjs`.
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { createRequire } from 'node:module';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import { APP, ROOT, loadTs } from './_ts-loader.mjs';

const DIR = process.env.SMOOTH_DIALOG_DIR || join(APP, 'features', 'shared');
const rx = createRequire(join(ROOT, 'package.json'))('rxjs');
const RX_NAMES = ['Observable', 'ReplaySubject', 'Subject', 'Subscription', 'catchError', 'debounce', 'defaultIfEmpty', 'forkJoin', 'of', 'timer'];
const stubs = {
  rxjs: `import { createRequire } from 'node:module';
    const rx = createRequire(${JSON.stringify(join(ROOT, 'package.json'))})('rxjs');
    ${RX_NAMES.map((n) => `export const ${n} = rx.${n};`).join('\n')}`,
};
let u;
let cleanup;

before(async () => {
  const loaded = await loadTs(join(DIR, 'smooth-dialog.util.ts'), { stubs });
  u = loaded.mod;
  cleanup = loaded.cleanup;
});
after(() => cleanup?.());

/** Đồng hồ giả: `advance(ms)` chạy các hẹn giờ tới hạn theo đúng thứ tự. */
function fakeClock() {
  let now = 1000;
  let next = 0;
  const timers = new Map();
  return {
    set: (fn, ms) => { timers.set(++next, { fn, at: now + ms }); return next; },
    clear: (id) => { timers.delete(id); },
    now: () => now,
    pending: () => timers.size,
    advance(ms) {
      const end = now + ms;
      for (;;) {
        const due = [...timers].filter(([, t]) => t.at <= end).sort((a, b) => a[1].at - b[1].at || a[0] - b[0])[0];
        if (!due) break;
        timers.delete(due[0]);
        now = due[1].at;
        due[1].fn();
      }
      now = end;
    },
  };
}

/** Hộp giả: giữ tập lớp đang gắn + luồng đóng. */
function fakeDialog() {
  const classes = new Set();
  const closed = new rx.Subject();
  return {
    addPanelClass: (c) => classes.add(c),
    removePanelClass: (c) => classes.delete(c),
    afterClosed: () => closed,
    hidden: () => classes.has('pms-dialog-settling'),
    close: () => closed.next(),
  };
}

function setup() {
  const clock = fakeClock();
  const requests = new u.PendingRequests(clock);
  const dialog = fakeDialog();
  return { clock, requests, dialog };
}

test('hộp không gọi API ⇒ hiện ngay nhịp đầu', () => {
  const { clock, requests, dialog } = setup();
  u.holdDialog(dialog, requests, clock);
  assert.equal(dialog.hidden(), true);
  clock.advance(0);
  assert.equal(dialog.hidden(), false);
  assert.equal(clock.pending(), 0, 'không để lại hẹn giờ');
});

test('gọi API sau khi mở ⇒ ẩn tới khi xong', () => {
  const { clock, requests, dialog } = setup();
  u.holdDialog(dialog, requests, clock);
  const done = requests.begin();
  clock.advance(150);
  assert.equal(dialog.hidden(), true);
  done();
  assert.equal(dialog.hidden(), true, 'còn một nhịp để hộp vẽ dữ liệu');
  clock.advance(0);
  assert.equal(dialog.hidden(), false);
});

test('lượt gọi phát ra ngay trong open() (trước khi nhận hộp) vẫn được đợi', () => {
  const { clock, requests, dialog } = setup();
  const done = requests.begin();
  clock.advance(10);
  u.holdDialog(dialog, requests, clock);
  clock.advance(50);
  assert.equal(dialog.hidden(), true);
  done();
  clock.advance(0);
  assert.equal(dialog.hidden(), false);
});

test('lượt nối sau (lượt 2 bắt đầu ngay khi lượt 1 trả) ⇒ đợi cả hai', () => {
  const { clock, requests, dialog } = setup();
  u.holdDialog(dialog, requests, clock);
  const first = requests.begin();
  clock.advance(100);
  const second = requests.begin();
  first();
  clock.advance(0);
  assert.equal(dialog.hidden(), true);
  clock.advance(80);
  second();
  clock.advance(0);
  assert.equal(dialog.hidden(), false);
});

test('API chậm ⇒ hiện sau 400 ms, không treo', () => {
  const { clock, requests, dialog } = setup();
  u.holdDialog(dialog, requests, clock);
  const done = requests.begin();
  clock.advance(u.DIALOG_HOLD_MAX_MS - 1);
  assert.equal(dialog.hidden(), true);
  clock.advance(1);
  assert.equal(dialog.hidden(), false);
  assert.equal(u.DIALOG_HOLD_MAX_MS, 400);
  done();
  assert.equal(clock.pending(), 0, 'đã hiện thì thôi theo dõi');
});

test('lượt gọi cũ (openWhenReady đã quá giờ, nạp nền) ⇒ không đợi thêm', () => {
  const { clock, requests, dialog } = setup();
  requests.begin();
  clock.advance(400);
  u.holdDialog(dialog, requests, clock);
  clock.advance(0);
  assert.equal(dialog.hidden(), false);
});

test('đóng hộp lúc đang ẩn ⇒ bỏ lớp, không còn hẹn giờ', () => {
  const { clock, requests, dialog } = setup();
  u.holdDialog(dialog, requests, clock);
  const done = requests.begin();
  clock.advance(20);
  dialog.close();
  assert.equal(dialog.hidden(), false);
  done();
  assert.equal(clock.pending(), 0);
});

test('begin(): báo xong hai lần chỉ phát một lần', () => {
  const { requests } = setup();
  let count = 0;
  requests.settled.subscribe(() => { count += 1; });
  const done = requests.begin();
  done();
  done();
  assert.equal(count, 1);
  assert.equal(requests.runningSince(0), false);
});

test('đã nối: interceptor đứng đầu, provideSmoothDialogs, kiểu ẩn ở styles.scss', () => {
  const config = readFileSync(join(APP, 'app.config.ts'), 'utf8');
  assert.match(config, /withInterceptors\(\[pendingRequestInterceptor, jwtInterceptor/);
  assert.match(config, /^\s*provideSmoothDialogs\(\),/m);
  const styles = readFileSync(join(ROOT, 'src', 'styles.scss'), 'utf8');
  assert.match(styles, /\.mat-mdc-dialog-panel\.pms-dialog-settling \{ opacity: 0;/);
});
