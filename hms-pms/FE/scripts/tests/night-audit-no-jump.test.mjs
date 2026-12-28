// =============================================================================
// night-audit-no-jump.test.mjs — màn «Ngày hệ thống» và các hộp KHÔNG NHẢY khi API về (dev 2026-12-28).
//   Chạy THÂN THẬT của phương thức component (`this` giả): bản chụp vẽ ngay, chữ nút lúc đang nạp, tên khách sạn + ngày của trang mở hộp, hộp xác nhận vẽ sẵn rồi mới chạy lại kiểm.
//   Giới hạn nói thẳng: KHÔNG dựng Angular; chiều cao thật đo trên trình duyệt (ghi ở _session/history.md của NightAudit).
//   Đột biến thử trên BẢN SAO ngoài cây git: đặt `NIGHT_AUDIT_DIR` trỏ tới bản sao thư mục module.
// =============================================================================

import test, { after } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import ts from 'typescript';
import { APP, loadTs } from './_ts-loader.mjs';

const DIR = process.env.NIGHT_AUDIT_DIR || join(APP, 'features', 'main', 'night-audit');
const code = (text) => text.replace(/<!--[\s\S]*?-->/g, '').replace(/\/\*[\s\S]*?\*\//g, '').replace(/^\s*\/\/.*$/gm, '').replace(/\s\/\/.*$/gm, '');
const read = (...p) => code(readFileSync(join(DIR, ...p), 'utf8'));
const page = read('night-audit.component.ts');
const pageHtml = read('night-audit.component.html');
const confirm = read('close', 'night-audit-close-confirm.component.ts');

const { mod: util, cleanup: c1 } = await loadTs(join(DIR, 'night-audit.util.ts'));
const { mod: dates, cleanup: c2 } = await loadTs(join(APP, 'features', 'shared', 'system-date', 'system-date.util.ts'));
const { mod: snapshots, cleanup: c3 } = await loadTs(join(APP, 'features', 'shared', 'screen-snapshot.util.ts'));
after(() => { c1(); c2(); c3(); });
Object.assign(globalThis, util, { systemDayParts: dates.systemDayParts });

/** Lấy THÂN THẬT của một phương thức / getter rồi dựng thành hàm chạy được với `this` giả. Ném khi không thấy (test đỏ). */
function method(text, signature, params = []) {
  const found = new RegExp(`${signature} \\{\\r?\\n([\\s\\S]*?)\\r?\\n  \\}`).exec(text);
  assert.ok(found, `không thấy phương thức /${signature}/`);
  const js = ts.transpileModule(`function run(${params.join(', ')}) {\n${found[1]}\n}`, { compilerOptions: { target: ts.ScriptTarget.ES2022 } }).outputText;
  return new Function(`${js}\nreturn run;`)();
}

const DAY = { hotelId: 5, hotelCode: 'KS01', hotelName: 'Khách sạn mẫu 1', hasBusinessDate: true, businessDate: '2026-12-26T00:00:00', clockDate: '2026-12-28T00:00:00', lagDays: 2 };
const adapter = { mutation: (r) => ({ ok: r.status, message: r.message }), payload: (r) => r.data };
const area = () => { const kept = {}; return { getItem: (k) => kept[k] ?? null, setItem: (k, v) => { kept[k] = v; } }; };

test('trang: mở lại thì vẽ NGAY ngày vừa đọc của đúng người + khách sạn + vai trò; lượt đọc lỗi thì bỏ bản chụp', () => {
  const saved = new snapshots.ScreenSnapshot('k', area());
  const reload = method(page, '  reload\\(\\)');
  const restore = method(page, 'private restore\\(\\)');
  const open = (owner, call) => ({ savedDate: saved, owner, current: null, loadState: 'loading', service: { currentDate: () => ({ subscribe: call }) }, responseAdapter: adapter, cdr: { markForCheck() {} } });
  const ok = (o) => { o.next({ status: true, data: DAY }); return { unsubscribe() {} }; };

  const first = open('u1|5|QT', ok);
  restore.call(first);
  assert.deepEqual([first.loadState, first.current], ['loading', null], 'chưa có bản chụp ⇒ khung xương');
  reload.call(first);
  assert.equal(first.loadState, 'ready');

  let state;
  const again = open('u1|5|QT', () => ({ unsubscribe() {} }));
  restore.call(again);
  reload.call(again);
  state = [again.loadState, again.current?.businessDate, again.isReloading];
  assert.deepEqual(state, ['ready', DAY.businessDate, true], 'API chưa về mà đã có ngày trên màn, nút «Tải lại» còn quay');

  const other = open('u1|6|QT', ok);
  restore.call(other);
  assert.equal(other.current, null, 'khách sạn khác không thấy ngày của khách sạn này');

  for (const fail of [(o) => { o.next({ status: false, message: 'x' }); return {}; }, (o) => { o.error(); return {}; }]) {
    reload.call(open('u1|5|QT', ok));
    const bad = open('u1|5|QT', fail);
    reload.call(bad);
    assert.deepEqual([bad.loadState, bad.current, saved.read('u1|5|QT')], ['error', null, null], 'đọc lỗi ⇒ không giữ ngày cũ cho lần sau');
  }
});

test('trang: chữ nút «Đóng ngày» lúc đang nạp đứng đúng chỗ (phần trước ngày), template giữ sẵn chỗ của ngày; câu cảnh báo nằm ở chân thẻ', () => {
  const label = method(page, 'get closeLabel\\(\\): string');
  const translate = { instant: (k, p) => (k === 'night-audit.closeDay.closeDate' ? `Đóng ngày ${p.date}` : 'Đóng ngày') };
  assert.equal(label.call({ translate, loadState: 'loading', businessDay: null }), 'Đóng ngày');
  assert.equal(label.call({ translate, loadState: 'ready', businessDay: { day: '26/12/2026' } }), 'Đóng ngày 26/12/2026');
  assert.equal(label.call({ translate, loadState: 'error', businessDay: null }), 'Đóng ngày');
  assert.match(pageHtml, /\{\{ closeLabel \}\}@if \(loadState === 'loading'\) \{<span class="is-invisible" aria-hidden="true">&nbsp;00\/00\/0000<\/span>\}<\/g-button>/);
  const foot = pageHtml.slice(pageHtml.indexOf('nah__foot'));
  assert.ok(foot.includes('lagWarning') && foot.includes('closeLabel'), 'câu cảnh báo cùng nút neo ở đáy thẻ');
  const scss = readFileSync(join(DIR, 'night-audit.component.scss'), 'utf8');
  assert.match(scss, /\.nah__foot \{[^}]*margin-top: auto;/);
  assert.doesNotMatch(/\.nah__day \{[^}]*\}/.exec(scss)[0], /justify-content: center/, 'canh giữa dọc ⇒ câu cảnh báo hiện ra là đẩy cả khối');
});

test('hộp: tên khách sạn và ngày ở đầu hộp lấy của trang mở hộp trong lúc chờ; đổi khách sạn thì bỏ', () => {
  assert.match(page, /roleKey: this\.roleKey, day: this\.current \}/);
  const translate = { instant: (k) => k };
  for (const [dir, known] of [['close', 2], ['reopen', 1], ['set-date', 2]]) {
    const src = read(dir, `night-audit-${dir}.component.ts`);
    const self = { preview: null, data: { day: DAY }, translate, deadline: {} };
    assert.match(method(src, 'get pageTitle\\(\\): string').call(self), / · Khách sạn mẫu 1$/, dir);
    const facts = method(src, 'get facts\\(\\): NightAuditFact\\[\\]');
    assert.deepEqual(facts.call(self).map((f) => f.value), ['26/12/2026', '28/12/2026', '—'].slice(0, known).concat(Array(3 - known).fill('—')), dir);
    assert.doesNotThrow(() => facts.call({ ...self, data: {} }), `${dir}: mở không kèm ngày vẫn chạy`);
    assert.match(src, /onContextChanged[\s\S]*?this\.data\.day = null;/, dir);
    const html = read(dir, `night-audit-${dir}.component.html`);
    assert.match(html, /state !== 'error' && preview\?\.hasBusinessDate !== false\) \{\s*<app-night-audit-band/, `${dir}: dải ngày đứng sẵn khi đang nạp`);
  }
  const scan = read('scan', 'night-audit-scan.component.ts');
  assert.match(method(scan, 'get pageTitle\\(\\): string').call({ info: null, data: { day: DAY }, translate }), / · Khách sạn mẫu 1$/);
  assert.match(scan, /onContextChanged[\s\S]*?this\.data\.day = null;/);
});

const run = (over = {}) => ({ hasBusinessDate: true, canClose: true, blockCount: 0, totalIssueCount: 1, issues: [{ level: 'WARN' }], ...over });

test('confirmSeed: chỉ dùng lượt đóng được và ĐỦ dòng vướng (đang lọc / hơn một trang ⇒ null)', () => {
  const good = run();
  assert.equal(util.confirmSeed(good), good);
  assert.ok(util.confirmSeed(run({ totalIssueCount: 0, issues: [] })));
  for (const bad of [null, undefined, run({ totalIssueCount: 60 }), run({ issues: [] }), run({ canClose: false }), run({ blockCount: 1 }), run({ hasBusinessDate: false })]) assert.equal(util.confirmSeed(bad), null);
});

test('hộp xác nhận: vẽ sẵn lượt của màn rồi CHẠY LẠI kiểm; nút xác nhận khoá tới khi có lượt mới; chạy lại không xoá nội dung đang hiện', () => {
  const init = method(confirm, 'ngOnInit\\(\\): void');
  const load = method(confirm, 'load\\(\\): void');
  const can = method(confirm, 'get canConfirm\\(\\): boolean');
  const changed = method(confirm, 'private dayChanged\\(dto: NightAuditClosePreviewDTO\\): boolean', ['dto']);
  const make = (seed) => {
    const s = {
      data: { seed }, translate: { instant: (k, p) => `${k} ${p.from}→${p.to}` }, finish(...a) { this.finished = a; }, dayChanged(dto) { return changed.call(this, dto); },
      get askedDate() { return util.dayText((this.preview ?? this.data.seed)?.businessDate); }, state: 'loading', checking: false, saving: false, blocked: false, preview: null, destroyed: false, roleContext: { currentDepartment: 5 }, responseAdapter: adapter, cdr: { markForCheck() {} },
      apply(p) { this.preview = p; this.state = 'ready'; }, service: { previewClose: () => ({ subscribe: (o) => { s.answer = o; return { unsubscribe() {} }; } }) },
    };
    s.load = () => load.call(s);
    init.call(s);
    return s;
  };
  const seeded = make(run());
  assert.deepEqual([seeded.state, seeded.checking, can.call(seeded)], ['ready', true, false], 'thấy nội dung ngay nhưng CHƯA xác nhận được');
  const fresh = run({ previewRunId: 'moi' });
  seeded.answer.next({ status: true, data: fresh });
  assert.deepEqual([seeded.preview, seeded.checking, can.call(seeded)], [fresh, false, true]);

  // Người khác vừa đóng ngày: hộp đang hỏi ngày 26 không được lẳng lặng thành ngày 27 rồi mở nút.
  for (const seed of [run({ businessDate: '2026-12-26' }), run({ businessDate: '2026-12-26', totalIssueCount: 60 })]) {
    const moved = make(seed);
    const before = moved.preview;
    moved.answer.next({ status: true, data: run({ businessDate: '2026-12-27' }) });
    assert.deepEqual([moved.finished, moved.preview === before], [['error', 'night-audit.confirm.dayChanged 26/12/2026→27/12/2026'], true]);
    const same = make(seed);
    same.answer.next({ status: true, data: run({ businessDate: '2026-12-26T00:00:00' }) });
    assert.deepEqual([same.finished, same.state], [undefined, 'ready']);
  }
  const none = make(run({ businessDate: '2026-12-26' }));
  none.answer.next({ status: true, data: { hasBusinessDate: false } });
  assert.equal(none.finished, undefined, 'khách sạn hết ngày hệ thống ⇒ hộp tự báo bị chặn');

  const failed = make(run());
  failed.answer.error();
  assert.deepEqual([failed.state, failed.checking, can.call(failed)], ['error', false, false], 'chạy lại kiểm lỗi ⇒ không xác nhận bằng lượt cũ');
  failed.load();
  assert.equal(failed.state, 'loading', '«Thử lại» từ thẻ lỗi ⇒ khung xương, không kẹt thẻ lỗi');

  const cold = make(run({ issues: [] }));
  assert.deepEqual([cold.state, cold.checking, can.call(cold)], ['loading', false, false], 'thiếu dòng vướng ⇒ chờ lượt của hộp');
});

test('kiểm lại: vạch tiến trình không chiếm chỗ (đặt tuyệt đối) ở cả ba hộp', () => {
  const work = [read('parts', 'night-audit-close-work.component.html'), readFileSync(join(DIR, 'parts', 'night-audit-close-work.component.scss'), 'utf8')];
  for (const [html, css, box, bar] of [[...work, 'ncw__body', 'ncw__progress'], ...['reopen', 'set-date'].map((d) => [read(d, `night-audit-${d}.component.html`), readFileSync(join(DIR, 'parts', 'night-audit-recheck-bar.scss'), 'utf8'), 'na-body', 'na-body__progress'])]) {
    assert.deepEqual(html.match(/<mat-progress-bar[^>]*>/g), [`<mat-progress-bar class="${bar}" mode="indeterminate" />`]);
    assert.ok(html.indexOf(box) < html.indexOf(bar), `${bar} nằm trong ${box}`);
    assert.match(css, new RegExp(`\\.${box} \\{ position: relative;`));
    assert.match(css, new RegExp(`\\.${bar} \\{ position: absolute; inset: [^;}]+ auto;`));
  }
  for (const d of ['reopen', 'set-date']) assert.match(read(d, `night-audit-${d}.component.ts`), /styleUrl: '\.\.\/parts\/night-audit-recheck-bar\.scss'/, d);
});

test('hộp Đóng ngày: dải trạng thái cùng một khuôn chiều cao ở cả ba trạng thái; hai nhóm đứng sẵn khi đang chạy', () => {
  const summary = read('parts', 'night-audit-close-summary.component.html');
  assert.equal((summary.match(/<section /g) ?? []).length, 3);
  assert.equal((summary.match(/<section class="[^"]*\bnas__band\b/g) ?? []).length, 3);
  assert.doesNotMatch(summary, /g-card--compact/);
  assert.match(readFileSync(join(DIR, 'parts', 'night-audit-close-summary.component.scss'), 'utf8'), /\.nas__band \{[^}]*min-height: 3\.5rem;[^}]*padding: /, 'ba dải chung một khuôn cao tối thiểu + lề');
  const work = read('parts', 'night-audit-close-work.component.html');
  assert.doesNotMatch(work, /@if \(!loading\(\)\)/, 'nhóm «Kết quả kiểm» không hiện muộn');
  assert.match(readFileSync(join(DIR, 'parts', 'night-audit-close-work.component.scss'), 'utf8'), /\.ncw__body \{[^}]*min-height: calc/);
  assert.match(readFileSync(join(DIR, 'parts', 'night-audit-close-work.component.scss'), 'utf8'), /\.ncw__head \{[^}]*min-height: 2rem;/, '0 vướng: ô lọc ẩn đi, hàng đầu không thấp xuống');
});
