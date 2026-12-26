// =============================================================================
// report-drill.test.mjs — canh `features/shared/report-drill.util.ts`: tham số Dashboard gửi sang báo cáo (`?date=`) dùng MỘT lần; lõi đồng bộ lại tài khoản
// mà khách sạn không đổi (mở bằng địa chỉ, F5, thẻ mới) thì được dùng lại; đổi khách sạn hoặc người dùng đã tự «Xem» bộ lọc khác thì bỏ hẳn.
// Phần đầu thử riêng lớp; phần sau chạy CÙNG một bộ tình huống trên mã thật của cả ba nơi nhận tham số: Sổ công nợ (lớp nền Báo cáo vận hành), lớp nền Báo cáo doanh thu,
// trang Thanh toán của khách (`_cluster-g-harness.mjs`: lớp nền lõi giả, dịch vụ giả; KHÔNG dựng Angular). Chạy: `node --test scripts/tests/report-drill.test.mjs`.
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { join } from 'node:path';
import { OPS_DIR, loadScreen, newWorld, ok, openPage, rx, serverPage } from './_cluster-g-harness.mjs';
import { APP, loadTs } from './_ts-loader.mjs';

const MAIN = join(APP, 'features', 'main');
const cleanups = [];
let ReportDrill, pages;

before(async () => {
  const u = await loadTs(join(APP, 'features', 'shared', 'report-drill.util.ts'));
  ReportDrill = u.mod.ReportDrill;
  cleanups.push(u.cleanup);
  newWorld();
  const load = async (file, name) => { const s = await loadScreen(file, name); cleanups.push(s.cleanup); return s.Cls; };
  const Ledger = await load(join(OPS_DIR, 'ledger', 'operations-report-ledger.component.ts'), 'OperationsReportLedgerComponent');
  const Payments = await load(join(MAIN, 'guest-report', 'payments', 'guest-report-payments.component.ts'), 'GuestReportPaymentsComponent');
  const RevenueBase = await load(join(MAIN, 'revenue-report', 'parts', 'revenue-report-page.base.ts'), 'RevenueReportPageBase');
  /** Trang ADR rút gọn: chỉ khai báo cáo và lệnh đọc, phần còn lại là lớp nền thật. */
  class Adr extends RevenueBase { kind = 1; readPage(applied) { return globalThis.__clusterG.service.revenue(applied); } }
  pages = [
    { name: 'Sổ công nợ', Cls: Ledger, query: { book: 'city' }, day: (f) => f?.asOfDate, change: (p) => p.setDay('asOfDate', '2026-12-10') },
    { name: 'Báo cáo doanh thu', Cls: Adr, query: {}, day: (f) => f?.fromDate, change: (p) => p.setDay('fromDate', '2026-12-10') },
    { name: 'Thanh toán của khách', Cls: Payments, query: {}, day: (f) => f?.fromDate, change: (p) => p.setDay('fromDate', '2026-12-10') },
  ];
});
after(() => cleanups.forEach((c) => c?.()));

// ── Riêng lớp ReportDrill ──────────────────────────────────────────────────
test('tham số dùng MỘT lần: lấy xong là hết; không có tham số ⇒ null', () => {
  const d = new ReportDrill('2026-12-25');
  assert.equal(d.take(), '2026-12-25');
  assert.equal(d.take(), null);
  assert.equal(new ReportDrill(null).take(), null);
});

test('đồng bộ lại tài khoản, vẫn khách sạn đó và vẫn lượt Xem của Dashboard ⇒ được dùng lại, và cứ thế ở những lần đồng bộ sau', () => {
  const d = new ReportDrill('2026-12-25');
  for (let i = 0; i < 3; i++) {
    const applied = { lan: i };
    d.viewed(d.take(), 11, applied);
    assert.equal(d.take(), null, 'chưa có tín hiệu thì không tự Xem thêm');
    d.accountSynced(11, applied);
  }
  assert.equal(d.take(), '2026-12-25');
});

test('đổi khách sạn ⇒ bỏ hẳn, kể cả khi quay lại khách sạn cũ', () => {
  const d = new ReportDrill('2026-12-25');
  const applied = {};
  d.viewed(d.take(), 11, applied);
  d.accountSynced(12, applied);
  assert.equal(d.take(), null);
  d.accountSynced(11, applied);
  assert.equal(d.take(), null);
});

test('hai tín hiệu liền nhau khi ô lọc chưa nạp xong (trang đã dọn bộ lọc đã áp) ⇒ vẫn khách sạn đó thì giữ, tín hiệu sau là khách sạn khác thì bỏ hẳn', () => {
  for (const [second, expected] of [[11, '2026-12-25'], [12, null]]) {
    const d = new ReportDrill('2026-12-25');
    const applied = {};
    d.viewed(d.take(), 11, applied);
    d.accountSynced(11, applied);
    d.accountSynced(second, null);
    assert.equal(d.take(), expected);
  }
});

test('người dùng đã tự «Xem» bộ lọc khác ⇒ không quay lại số của Dashboard (so đúng đối tượng của lượt, không so nội dung)', () => {
  const d = new ReportDrill('2026-12-25');
  d.viewed(d.take(), 11, { ngay: 'a' });
  d.accountSynced(11, { ngay: 'a' });
  assert.equal(d.take(), null);
});

test('«Xem» bị khoá (chưa có bộ lọc đã áp) ⇒ không có lượt nào để nhớ, tín hiệu sau không trả tham số ra', () => {
  const d = new ReportDrill('2026-12-25');
  d.viewed(d.take(), 11, null);
  d.accountSynced(11, null);
  assert.equal(d.take(), null);
});

test('tín hiệu về trước khi dùng tham số ⇒ tham số vẫn còn nguyên cho lần nạp ô lọc sau', () => {
  const d = new ReportDrill('2026-12-25');
  d.accountSynced(11, null);
  assert.equal(d.take(), '2026-12-25');
});

// ── Ba trang nhận tham số, mã thật ─────────────────────────────────────────
const DAY = '2026-12-20';
const ACCOUNT = { kind: 'account' };

/** Chạy `run(trang, thế giới giả, mô tả trang)` cho từng nơi nhận tham số; `date` null = mở bình thường. */
function eachPage(run, date = DAY) {
  for (const p of pages) {
    const world = newWorld({ context: { systemDate: '2026-12-24', roomTypes: [], maxDays: 366 } });
    world.query = date ? { ...p.query, date } : {};
    run(openPage(p.Cls, world), world, p);
  }
}
/** Từ giờ ô lọc KHÔNG nạp xong ngay: mỗi lần nạp để lại một phản hồi chờ, gọi hàm trả về thì mọi phản hồi về. */
function holdContext(world) {
  const held = [];
  world.service.context = () => { const s = new rx.Subject(); held.push(s); return s; };
  return () => held.splice(0).forEach((s) => s.next(ok(world.context)));
}

test('ba trang: mở từ Dashboard ⇒ tự «Xem» đúng một lần, đúng ngày; mở bình thường ⇒ chờ bấm «Xem»', () => {
  eachPage((page, world, p) => {
    assert.equal(world.requests.length, 1, p.name);
    assert.equal(p.day(page.applied), DAY, p.name);
  });
  eachPage((page, world, p) => {
    page.onContextChanged(ACCOUNT);
    assert.equal(world.requests.length, 0, p.name);
    assert.equal(page.viewed, false, p.name);
  }, null);
});

test('ba trang: đồng bộ lại tài khoản, vẫn khách sạn đó ⇒ «Xem» lại đúng ngày; số của lượt đã bị dọn không hiện', () => {
  eachPage((page, world, p) => {
    page.onContextChanged(ACCOUNT);
    assert.equal(world.requests.length, 2, p.name);
    assert.equal(page.viewed, true, p.name);
    assert.equal(p.day(page.applied), DAY, p.name);
    world.requests[0].subject.next(serverPage([{ id: 1 }]));
    assert.deepEqual(page.listData, [], p.name);
    world.requests[1].subject.next(serverPage([{ id: 2 }]));
    assert.deepEqual(page.listData, [{ id: 2 }], p.name);
  });
});

test('ba trang: đổi khách sạn, hoặc đã tự «Xem» bộ lọc khác ⇒ không tự «Xem»', () => {
  eachPage((page, world, p) => {
    world.roleContext.currentDepartment = 12;
    page.onContextChanged(ACCOUNT);
    assert.equal(world.requests.length, 1, p.name);
    assert.equal(page.viewed, false, p.name);
    assert.notEqual(p.day(page.filter), DAY, `${p.name}: ô lọc về mặc định của khách sạn mới`);
  });
  eachPage((page, world, p) => {
    world.requests[0].subject.next(serverPage([]));
    p.change(page);
    page.view();
    assert.equal(world.requests.length, 2, `${p.name}: người dùng tự Xem`);
    page.onContextChanged(ACCOUNT);
    assert.equal(world.requests.length, 2, p.name);
    assert.equal(page.viewed, false, p.name);
  });
});

test('ba trang: hai tín hiệu liền nhau khi ô lọc chưa nạp xong ⇒ cùng khách sạn thì «Xem» lại MỘT lần, tín hiệu sau là khách sạn khác thì không', () => {
  for (const [hotel, reads] of [[11, 2], [12, 1]]) {
    eachPage((page, world, p) => {
      const release = holdContext(world);
      page.onContextChanged(ACCOUNT);
      world.roleContext.currentDepartment = hotel;
      page.onContextChanged(ACCOUNT);
      assert.equal(world.requests.length, 1, `${p.name}: ô lọc chưa nạp xong thì chưa đọc`);
      release();
      assert.equal(world.requests.length, reads, `${p.name}, khách sạn ${hotel}`);
      assert.equal(page.viewed, hotel === 11, p.name);
    });
  }
});
