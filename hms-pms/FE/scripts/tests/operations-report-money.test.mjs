// =============================================================================
// operations-report-money.test.mjs — canh BỐN Ô TIỀN của Dashboard (R-15-10-44, decisions #39): số trên ô = hàng TỔNG của báo cáo gốc, mỗi ô một trạng thái.
//   (1) tham số đọc đúng kỳ của ô; (2) rút hàng tổng, vắng tổng ⇒ 0, không đọc được cọc ⇒ KHÔNG thành 0; (3) bộ nạp THẬT (OpsDashMoneyLoader) với dịch vụ giả: chờ lệnh chính, lỗi riêng từng ô, bỏ lượt cũ,
//   đổi ngày bỏ số của ngày khác, đổi khách sạn xoá sạch; (4) khối ô tiền THẬT: ô nào vẽ, ô nào «thử lại»; (5) trang chỉ gọi khi cả hai lệnh chính đã về và máy chủ cho xem tiền.
//   Giới hạn: signal / inject của Angular là bản giả tối thiểu; không dựng mẫu .html. Đột biến thử trên BẢN SAO: `OPERATIONS_REPORT_FE_DIR`.
//   Chạy: `node --test scripts/tests/operations-report-money.test.mjs`.
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import * as rx from 'rxjs';
import ts from 'typescript';
import { APP, loadTs } from './_ts-loader.mjs';

const DIR = process.env.OPERATIONS_REPORT_FE_DIR || join(APP, 'features', 'main', 'operations-report');
const DAY = '2026-12-16';
let u;
let Loader;
let world;
const cleanups = [];

before(async () => {
  globalThis.__money = { rx, inject: (token) => world[token] };
  const names = ['Observable', 'Subscription', 'catchError', 'forkJoin', 'map', 'of'];
  const l = await loadTs(join(DIR, 'parts', 'ops-dash-money.loader.ts'), {
    stubs: {
      '@angular/core': `export const Injectable = () => (t: any) => t; export const inject = (t: any) => (globalThis as any).__money.inject(t);
        export const signal = (v: any) => { let x = v; const s: any = () => x; s.set = (n: any) => { x = n; }; s.update = (f: any) => { x = f(x); }; return s; };`,
      rxjs: names.map((n) => `export const ${n} = (globalThis as any).__money.rx.${n};`).join('\n'),
      '@core/base/response-adapter': "export const RESPONSE_ADAPTER = 'adapter';",
      '../../guest-report/guest-report.service': "export const GuestReportService = 'guests';",
      '../operations-report.service': "export const OperationsReportService = 'service';",
    },
  });
  Loader = l.mod.OpsDashMoneyLoader;
  const m = await loadTs(join(DIR, 'parts', 'ops-dash-money.util.ts'));
  u = m.mod;
  cleanups.push(l.cleanup, m.cleanup);
});

after(() => cleanups.forEach((c) => c && c()));

test('tham số: Thực thu đúng MỘT ngày, đủ loại thanh toán; City Ledger tính đến Ngày xem; Kiểm soát nội bộ từ ngày 1; mọi lệnh trang 1 cỡ 20', () => {
  const pay = u.paymentsQuery(DAY);
  assert.deepEqual([pay.fromDate, pay.toDate, pay.includeCancelled], [DAY, DAY, false]);
  assert.ok(String(pay.paymentKinds).split(',').length >= 4, 'thiếu loại nào là số khác báo cáo gốc');
  assert.equal(u.cityLedgerQuery(DAY).asOfDate, DAY);
  const control = u.controlQuery(DAY);
  assert.deepEqual([control.fromDate, control.toDate], ['2026-12-01', DAY]);
  assert.equal(u.openLedgerQuery('guest').balanceKind, 0, 'như mặc định của Sổ công nợ');
  assert.equal('balanceKind' in u.openLedgerQuery('deposit'), false);
  for (const q of [pay, control, u.cityLedgerQuery(DAY), u.openLedgerQuery('guest'), u.openLedgerQuery('deposit')]) assert.deepEqual([q.pageIndex, q.pageSize], [1, 20]);
});

test('rút hàng tổng: tiền mặt = Σ hình thức tiền mặt; vắng hàng tổng ⇒ 0; không đọc được cọc ⇒ null, không thành 0', () => {
  assert.deepEqual(u.paymentsTotal({ methodTotal: { netReceived: 900 }, methods: [{ isCash: true, netReceived: 300 }, { isCash: false, netReceived: 400 }, { isCash: true, netReceived: -50 }, { isCash: null, netReceived: 250 }] }), { netReceived: 900, cash: 250 });
  assert.deepEqual(u.paymentsTotal({ methodTotal: null, methods: [] }), { netReceived: 0, cash: 0 });
  assert.deepEqual(u.guestLedgerTotal({ total: { debit: 500, billCount: 3 } }, { total: { deposit: 70 } }), { debit: 500, billCount: 3, deposit: 70 });
  assert.deepEqual(u.guestLedgerTotal({ total: null }, { total: null }), { debit: 0, billCount: 0, deposit: 0 });
  assert.equal(u.guestLedgerTotal({ total: { debit: 500, billCount: 3 } }, null).deposit, null);
  assert.deepEqual(u.cityLedgerTotal({ total: { debt: 10, ageOver90: 4 } }), { debt: 10, ageOver90: 4 });
  assert.deepEqual(u.controlTotal({ total: { deduction: 10 } }), { deduction: 10, percent: null });
});

/** Thế giới giả: mỗi lệnh trả một Subject để test quyết lúc nào về. */
function make() {
  const calls = [];
  const api = (name) => (params) => { const s = new rx.Subject(); calls.push({ name, params, s, ok: (data) => { s.next({ status: true, data }); s.complete(); }, no: () => { s.next({ status: false }); s.complete(); }, err: () => s.error(new Error('net')) }); return s; };
  world = {
    service: { guestLedger: api('guestLedger'), deposits: api('deposits'), cityLedger: api('cityLedger'), internalControl: api('control') }, guests: { guestPayments: api('payments') },
    adapter: { mutation: (r) => ({ ok: r.status }), payload: (r) => r.data },
  };
  const loader = new Loader();
  const last = (name) => calls.filter((c) => c.name === name).at(-1);
  const answer = () => {
    last('payments').ok({ methodTotal: { netReceived: 9 }, methods: [] }); last('guestLedger').ok({ total: { debit: 5, billCount: 1 } }); last('deposits').ok({ total: { deposit: 2 } });
    last('cityLedger').ok({ total: { debt: 7, ageOver90: 0 } }); last('control').ok({ total: { deduction: 3, percent: 1 } });
  };
  return { loader, calls, last, answer };
}

test('bộ nạp: prepare chỉ giữ chỗ (chưa gọi); load gọi mỗi lệnh MỘT lần, gọi lại không trùng; về ⇒ ready', () => {
  const { loader, calls, answer } = make();
  loader.prepare(u.MONEY_TILES, DAY);
  assert.equal(calls.length, 0);
  assert.deepEqual(loader.states(), { payments: 'loading', guestLedger: 'loading', cityLedger: 'loading', control: 'loading' });
  loader.load();
  loader.load();
  assert.deepEqual(calls.map((c) => c.name).sort(), ['cityLedger', 'control', 'deposits', 'guestLedger', 'payments']);
  answer();
  assert.deepEqual(Object.values(loader.states()), ['ready', 'ready', 'ready', 'ready']);
  assert.deepEqual(loader.money(), { payments: { netReceived: 9, cash: 0 }, guestLedger: { debit: 5, billCount: 1, deposit: 2 }, cityLedger: { debt: 7, ageOver90: 0 }, control: { deduction: 3, percent: 1 } });
  loader.load();
  assert.equal(calls.length, 5, 'đã có số thì không đọc lại');
});

test('bộ nạp: không có quyền Báo cáo khách ⇒ không gọi, không có ô «Thực thu»', () => {
  const { loader, calls } = make();
  loader.prepare(['guestLedger', 'cityLedger', 'control'], DAY);
  loader.load();
  assert.equal(calls.some((c) => c.name === 'payments'), false);
  assert.equal('payments' in loader.states(), false);
});

test('bộ nạp: ô lỗi (máy chủ từ chối hoặc lỗi mạng) chỉ hỏng ô đó và bỏ số cũ; «thử lại» đọc đúng một lệnh; cọc lỗi thì ô nợ vẫn có số', () => {
  for (const fail of ['no', 'err']) {
    const { loader, calls, last, answer } = make();
    loader.prepare(u.MONEY_TILES, DAY); loader.load(); answer();
    loader.prepare(u.MONEY_TILES, DAY); loader.load();
    last('control')[fail]();
    assert.deepEqual([loader.states().control, loader.money().control, loader.states().payments], ['failed', undefined, 'loading'], fail);
    const n = calls.length;
    loader.retry('payments');
    assert.equal(calls.length, n, 'ô không lỗi thì thử lại không làm gì');
    loader.retry('control');
    assert.equal(calls.length, n + 1);
    last('control').ok({ total: { deduction: 8, percent: null } });
    assert.deepEqual([loader.states().control, loader.money().control.deduction], ['ready', 8]);
    last('guestLedger').ok({ total: { debit: 5, billCount: 1 } });
    last('deposits')[fail]();
    assert.deepEqual([loader.states().guestLedger, loader.money().guestLedger.deposit], ['ready', null], fail);
  }
});

test('bộ nạp: làm mới cùng ngày giữ số cũ; đổi ngày bỏ số của ngày khác (giữ «còn nợ» vì là số tại thời điểm xem); lượt cũ bị huỷ', () => {
  const { loader, calls, last, answer } = make();
  loader.prepare(u.MONEY_TILES, DAY); loader.load(); answer();
  loader.prepare(u.MONEY_TILES, DAY);
  assert.equal(loader.money().payments.netReceived, 9, 'cùng ngày: số cũ còn vẽ');
  loader.load();
  const old = last('payments');
  loader.prepare(u.MONEY_TILES, '2026-12-15');
  assert.deepEqual(Object.keys(loader.money()), ['guestLedger']);
  assert.equal(old.s.observed, false, 'lượt cũ đã huỷ');
  loader.load();
  assert.equal(last('payments').params.fromDate, '2026-12-15');
  assert.equal(calls.length, 15);
});

test('bộ nạp: đổi khách sạn / đóng trang ⇒ huỷ lượt đang bay, không còn số nào', () => {
  const { loader, last, answer } = make();
  loader.prepare(u.MONEY_TILES, DAY); loader.load(); answer();
  loader.prepare(u.MONEY_TILES, DAY); loader.load();
  loader.clear();
  assert.deepEqual([loader.money(), loader.states(), last('control').s.observed], [{}, {}, false]);
  loader.prepare(u.MONEY_TILES, DAY); loader.load();
  loader.ngOnDestroy();
  assert.equal(last('control').s.observed, false);
});

/** Khối ô tiền chạy ĐÚNG thân lớp của component (input / computed / inject giả). */
function tiles(inputs) {
  const source = readFileSync(join(DIR, 'parts', 'ops-dash-money-tiles.component.ts'), 'utf8');
  const body = source.slice(source.indexOf('export class OpsDashMoneyTilesComponent')).replace('export class', 'return class');
  const js = ts.transpileModule(`function make(input: any, output: any, computed: any, inject: any, TranslateService: any, injectDashFmt: any, P: any, C: any) { ${body} }`, { compilerOptions: { target: ts.ScriptTarget.ES2022 } }).outputText;
  const t = { instant: (key, params) => [key.split('.').pop(), ...Object.values(params ?? {})].join('|') };
  const Block = new Function(`${js}; return make;`)()((v) => () => v, () => ({}), (f) => f, () => t, class {}, () => () => ({ num: (v) => String(v) }), 'p', 'c');
  return Object.assign(new Block(), Object.fromEntries(Object.entries(inputs).map(([k, v]) => [k, () => v]))).tiles();
}

test('khối ô tiền: ô không quyền không vẽ; đang nạp «—»; lỗi ⇒ nút thử lại, không liên kết; nợ quá 90 ngày ⇒ cam', () => {
  const link = { commands: ['x'] };
  const links = { payments: link, guestLedger: link, cityLedger: link, control: link };
  const out = tiles({ date: DAY, links, states: { guestLedger: 'loading', cityLedger: 'ready', control: 'failed' }, money: { cityLedger: { debt: 7, ageOver90: 4 }, control: undefined } });
  assert.deepEqual(out.map((x) => [x.id, x.value, x.failed, x.tone, !!x.link]), [['guestLedger', '—', false, '', false], ['cityLedger', '7', false, 'warn', true], ['control', '—', true, 'error', false]]);
  const again = tiles({ date: DAY, links, states: { payments: 'loading', cityLedger: 'ready', guestLedger: 'ready' }, money: { payments: { netReceived: 9, cash: 1 }, cityLedger: { debt: 7, ageOver90: 0 }, guestLedger: { debit: 5, billCount: 2, deposit: null } } });
  assert.deepEqual(again.map((x) => [x.id, x.value, x.tone, x.sub]), [['payments', '9', '', 'paymentsCash|1'], ['guestLedger', '5', '', 'guestLedgerBills|2'], ['cityLedger', '7', '', 'over90None']], 'nạp lại: số cũ vẫn vẽ');
  assert.deepEqual(tiles({ date: DAY, links, states: {}, money: {} }), []);
});

test('trang: ô tiền chỉ đọc khi CẢ HAI lệnh chính đã về và máy chủ cho xem tiền; không cho ⇒ xoá ô, không gọi', () => {
  const source = readFileSync(join(DIR, 'dashboard', 'operations-report-dashboard.component.ts'), 'utf8').replace(/\r\n/g, '\n');
  const member = (name) => new RegExp(`  private ${name}\\([^)]*\\)[^{]*\\{[\\s\\S]*?\\n  \\}\\n`).exec(source)[0];
  const js = ts.transpileModule(`function make(MONEY_TILES: any, roleKeyOf: any) { return class { ${member('moneyTiles')} ${member('loadMoney')} } }`, { compilerOptions: { target: ts.ScriptTarget.ES2022 } }).outputText;
  const Page = new Function(`${js}; return make;`)()(u.MONEY_TILES, (_c, module) => module);
  const run = (state) => { const log = []; const p = Object.assign(new Page(), { reportLoading: false, overviewLoading: false, report: { revenueAllowed: true }, canOpenRevenue: true, moneyLoader: { load: () => log.push('load'), clear: () => log.push('clear') }, ...state }); p.loadMoney(); return log; };
  assert.deepEqual(run({}), ['load']);
  assert.deepEqual([run({ reportLoading: true }), run({ overviewLoading: true })], [[], []]);
  assert.deepEqual(run({ report: { revenueAllowed: false } }), ['clear'], 'máy chủ quyết, không theo quyền suy ở client');
  assert.deepEqual([run({ report: null }), run({ report: null, canOpenRevenue: false })], [['load'], ['clear']], 'GetDashboard lỗi');
  const ids = (allowed, guest) => Object.assign(new Page(), { roleContext: {}, hasRole: () => guest }).moneyTiles(allowed);
  assert.deepEqual([ids(true, true), ids(true, false), ids(false, true)], [['payments', 'guestLedger', 'cityLedger', 'control'], ['guestLedger', 'cityLedger', 'control'], []]);
  assert.match(source, /private finishLoading\(\): void \{\s*this\.reportLoading = false;[\s\S]*?this\.loadMoney\(\);/);
  assert.match(source, /private finishOverview\(\): void \{\s*this\.overviewLoading = false;[\s\S]*?this\.loadMoney\(\);/);
  assert.match(source, /onView\(\): void \{[\s\S]*?this\.overviewLoading = true;\s*this\.prepareMoney\(applied\.date \?\? this\.systemDate\);/);
  assert.match(source, /resetOnContext\(\): void \{[\s\S]*?this\.moneyLoader\.clear\(\);/);
});
