// =============================================================================
// stable-load.util.test.mjs — test HÀNH VI của tiện ích CHỐNG NHÁY dùng chung `features/shared/stable-load.util.ts` (dev 2026-12-03 «form mở lên nháy»):
//   (1) LoadGate: API nhanh hơn trễ ⇒ KHÔNG hiện khung xương; chậm ⇒ hiện sau trễ và giữ đủ thời gian tối thiểu; nạp lại khi đang giữ ⇒ không chớp tắt / bật;
//   (2) openWhenReady: gọi nguồn MỘT lần, mở hộp khi API về (không đợi hết thời gian chờ), quá thời gian chờ ⇒ vẫn mở và hộp nhận đúng kết quả đang bay, lỗi đi vào hộp,
//       huỷ trước khi mở ⇒ không mở; takeReady dùng kết quả nạp trước MỘT lần;
//   (3) loadAll: mọi nguồn được gọi CÙNG LÚC (trước khi nguồn nào trả), phát MỘT lần; nguồn mềm lỗi ⇒ null, nguồn chính lỗi ⇒ lỗi;
//   (4) debounceUnlessNow: lần nạp đầu (`true`) đi NGAY — không gọi lặp; chuỗi đổi ô (`false`) gộp thành MỘT lần.
//   Đồng hồ giả cho (1)(2); (4) dùng hẹn giờ thật ngắn. Đột biến thử trên BẢN SAO: `STABLE_LOAD_DIR`.
//   Chạy: `node --test scripts/tests/stable-load.util.test.mjs`.
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { createRequire } from 'node:module';
import { join } from 'node:path';
import { APP, ROOT, loadTs } from './_ts-loader.mjs';

const DIR = process.env.STABLE_LOAD_DIR || join(APP, 'features', 'shared');
const rx = createRequire(join(ROOT, 'package.json'))('rxjs');
const RX_NAMES = ['Observable', 'ReplaySubject', 'catchError', 'debounce', 'defaultIfEmpty', 'forkJoin', 'of', 'timer'];
const stubs = {
  rxjs: `import { createRequire } from 'node:module';
    const rx = createRequire(${JSON.stringify(join(ROOT, 'package.json'))})('rxjs');
    ${RX_NAMES.map((n) => `export const ${n} = rx.${n};`).join('\n')}`,
};
let u;
let cleanup;

before(async () => {
  const loaded = await loadTs(join(DIR, 'stable-load.util.ts'), { stubs });
  u = loaded.mod;
  cleanup = loaded.cleanup;
});
after(() => cleanup?.());

/** Đồng hồ giả: `advance(ms)` chạy các hẹn giờ tới hạn theo thứ tự thời gian. */
function fakeClock() {
  let now = 0;
  let seq = 0;
  const timers = new Map();
  return {
    set: (fn, ms) => { const id = ++seq; timers.set(id, { at: now + ms, fn }); return id; },
    clear: (id) => { timers.delete(id); },
    now: () => now,
    pending: () => timers.size,
    advance(ms) {
      const end = now + ms;
      for (;;) {
        const due = [...timers.entries()].filter(([, t]) => t.at <= end).sort((a, b) => a[1].at - b[1].at)[0];
        if (!due) break;
        timers.delete(due[0]);
        now = due[1].at;
        due[1].fn();
      }
      now = end;
    },
  };
}

test('LoadGate: API nhanh hơn trễ ⇒ khung xương KHÔNG bao giờ hiện, nội dung vẽ ngay khi dữ liệu về', () => {
  const clock = fakeClock();
  let changes = 0;
  const gate = new u.LoadGate(() => changes++, { clock });
  gate.start();
  assert.equal(gate.pending, true);
  assert.equal(gate.shown, false);
  clock.advance(u.LOAD_SHOW_DELAY_MS - 1);
  gate.stop();
  assert.equal(gate.pending, false);
  assert.equal(gate.shown, false);
  assert.equal(clock.pending(), 0, 'dữ liệu về ⇒ huỷ NGAY hẹn giờ hiện (không để hẹn giờ treo)');
  clock.advance(5000);
  assert.equal(gate.shown, false, 'hẹn giờ hiện phải bị huỷ khi dữ liệu về');
  assert.equal(changes, 0);
  assert.equal(clock.pending(), 0);
});

test('LoadGate: chờ quá trễ ⇒ hiện; dữ liệu về ngay sau đó ⇒ giữ đủ thời gian tối thiểu rồi mới vẽ (không chớp)', () => {
  const clock = fakeClock();
  let changes = 0;
  const gate = new u.LoadGate(() => changes++, { clock, delay: 250, minShown: 300 });
  gate.start();
  clock.advance(250);
  assert.equal(gate.shown, true);
  assert.equal(changes, 1);
  clock.advance(50);
  gate.stop();
  assert.equal(gate.loading, false);
  assert.equal(gate.pending, true, 'còn giữ khung xương (mới hiện 50 ms)');
  clock.advance(249);
  assert.equal(gate.pending, true);
  clock.advance(1);
  assert.equal(gate.pending, false);
  assert.equal(gate.shown, false);
  assert.equal(changes, 2);
});

test('LoadGate: đã hiện đủ lâu ⇒ dữ liệu về là vẽ ngay; start lặp không đặt thêm hẹn giờ; nạp lại khi đang giữ ⇒ khung xương liền mạch', () => {
  const clock = fakeClock();
  const gate = new u.LoadGate(() => undefined, { clock, delay: 250, minShown: 300 });
  gate.start();
  gate.start();
  assert.equal(clock.pending(), 1);
  clock.advance(1000);
  gate.stop();
  assert.equal(gate.pending, false);

  gate.start();
  clock.advance(250);
  gate.stop();                 // đang giữ khung xương
  gate.start();                // nạp lại ngay ⇒ giữ nguyên trạng thái hiện, không tắt rồi bật
  assert.equal(gate.shown, true);
  clock.advance(10_000);
  assert.equal(gate.shown, true, 'đang nạp ⇒ khung xương vẫn hiện');
  gate.stop();
  assert.equal(gate.pending, false);
  gate.set(true);
  assert.equal(gate.loading, true);
  gate.dispose();
  assert.equal(clock.pending(), 0);
});

test('openWhenReady: gọi nguồn MỘT lần, mở hộp NGAY khi API về (không đợi hết thời gian chờ), hộp nhận kết quả không gọi lại', () => {
  const clock = fakeClock();
  let calls = 0;
  const subject = new rx.Subject();
  const source = new rx.Observable((sub) => { calls++; return subject.subscribe(sub); });
  const busy = [];
  let ready = null;
  u.openWhenReady(source, (r) => { ready = r; }, { clock, onBusy: (b) => busy.push(b) });
  assert.equal(calls, 1);
  assert.equal(ready, null);
  clock.advance(100);
  subject.next('ctx');
  subject.complete();
  assert.ok(ready, 'mở hộp khi API về ở 100 ms');
  const seen = [];
  ready.subscribe((v) => seen.push(v));
  assert.deepEqual(seen, ['ctx']);
  assert.equal(calls, 1);
  assert.deepEqual(busy, [true, false]);
  assert.equal(clock.pending(), 0);
});

test('openWhenReady: API chậm ⇒ mở sau thời gian chờ; hộp nhận đúng kết quả đang bay; lỗi ⇒ mở ngay và hộp nhận lỗi', () => {
  const clock = fakeClock();
  const subject = new rx.Subject();
  let calls = 0;
  let ready = null;
  u.openWhenReady(new rx.Observable((sub) => { calls++; return subject.subscribe(sub); }), (r) => { ready = r; }, { clock, wait: 400 });
  clock.advance(399);
  assert.equal(ready, null);
  clock.advance(1);
  assert.ok(ready);
  const seen = [];
  ready.subscribe((v) => seen.push(v));
  subject.next('late');
  subject.complete();
  assert.deepEqual(seen, ['late']);
  assert.equal(calls, 1);

  const clock2 = fakeClock();
  let errReady = null;
  u.openWhenReady(rx.throwError(() => new Error('x')), (r) => { errReady = r; }, { clock: clock2 });
  assert.ok(errReady, 'lỗi ⇒ mở ngay (hộp hiện lỗi + Thử lại)');
  let got = null;
  errReady.subscribe({ error: (e) => { got = e.message; } });
  assert.equal(got, 'x');
  assert.equal(clock2.pending(), 0);
});

test('openWhenReady: huỷ trước khi mở ⇒ không mở, bỏ lượt nạp; nguồn đồng bộ ⇒ mở ngay không để lại hẹn giờ', () => {
  const clock = fakeClock();
  let unsubscribed = false;
  let opened = false;
  const busy = [];
  const cancel = u.openWhenReady(new rx.Observable(() => () => { unsubscribed = true; }), () => { opened = true; }, { clock, onBusy: (b) => busy.push(b) });
  cancel();
  clock.advance(10_000);
  assert.equal(opened, false);
  assert.equal(unsubscribed, true);
  assert.deepEqual(busy, [true, false]);
  cancel();
  assert.deepEqual(busy, [true, false], 'huỷ lần hai không báo lại');

  const clock2 = fakeClock();
  let syncOpened = false;
  u.openWhenReady(rx.of(1), () => { syncOpened = true; }, { clock: clock2 });
  assert.equal(syncOpened, true);
  assert.equal(clock2.pending(), 0);
});

test('takeReady: lần đầu dùng kết quả nạp trước rồi bỏ; Thử lại gọi API mới; không có ⇒ gọi API', () => {
  const holder = { ready: rx.of('pre') };
  let fresh = 0;
  const make = () => { fresh++; return rx.of('fresh'); };
  const seen = [];
  u.takeReady(holder, make).subscribe((v) => seen.push(v));
  u.takeReady(holder, make).subscribe((v) => seen.push(v));
  u.takeReady(null, make).subscribe((v) => seen.push(v));
  assert.deepEqual(seen, ['pre', 'fresh', 'fresh']);
  assert.equal(fresh, 2);
  assert.equal(holder.ready, null);
});

test('loadAll: mọi nguồn được gọi CÙNG LÚC (song song), phát MỘT lần; nguồn mềm lỗi ⇒ null; nguồn chính lỗi ⇒ lỗi', () => {
  const subjects = { detail: new rx.Subject(), rooms: new rx.Subject(), money: new rx.Subject() };
  const started = [];
  const src = (k) => new rx.Observable((sub) => { started.push(k); return subjects[k].subscribe(sub); });
  const results = [];
  u.loadAll({ detail: src('detail'), rooms: src('rooms'), money: src('money') }, ['money']).subscribe({ next: (r) => results.push(r) });
  assert.deepEqual(started.sort(), ['detail', 'money', 'rooms'], 'cả ba gọi trước khi nguồn nào trả (không waterfall)');
  subjects.money.error(new Error('500'));
  subjects.rooms.next([1]); subjects.rooms.complete();
  assert.equal(results.length, 0, 'chưa đủ ⇒ chưa vẽ');
  subjects.detail.next({ id: 7 }); subjects.detail.complete();
  assert.deepEqual(results, [{ detail: { id: 7 }, rooms: [1], money: null }]);

  let failed = false;
  u.loadAll({ detail: rx.throwError(() => new Error('404')), money: rx.of(1) }, ['money']).subscribe({ error: () => { failed = true; } });
  assert.equal(failed, true);

  const empty = [];
  u.loadAll({ a: rx.EMPTY, b: rx.of(2) }).subscribe((r) => empty.push(r));
  assert.deepEqual(empty, [{ a: null, b: 2 }], 'nguồn rỗng không nuốt cả lượt');
});

test('debounceUnlessNow: lần đầu đi NGAY (không trễ, không lặp); đổi ô liên tiếp gộp MỘT lần; «Làm mới» huỷ lượt chờ và đi ngay', async () => {
  const subject = new rx.Subject();
  const out = [];
  const sub = subject.pipe(u.debounceUnlessNow(40)).subscribe((v) => out.push(v));
  subject.next(true);
  assert.deepEqual(out, [true], 'lần đầu đi đồng bộ');
  subject.next(false); subject.next(false); subject.next(false);
  assert.deepEqual(out, [true]);
  await new Promise((r) => setTimeout(r, 80));
  assert.deepEqual(out, [true, false], 'ba lần đổi ô ⇒ một lần nạp');
  subject.next(false);
  subject.next(true);
  await new Promise((r) => setTimeout(r, 80));
  assert.deepEqual(out, [true, false, true], 'lượt chờ bị thay bằng lượt ngay — không gọi thêm');
  sub.unsubscribe();
});
