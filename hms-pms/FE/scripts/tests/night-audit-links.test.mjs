// night-audit-links.test.mjs — mọi lối sửa (`FixLink`) máy chủ phát ra phải mở được trong ứng dụng: được resolveFixLink nhận, có route thật,
// và tham số đúng tên mà màn đích đọc (soát BE↔FE 2026-12-13: liên kết viết đúng ở máy chủ nhưng màn không gắn hoặc không đọc).
import test, { after } from 'node:test';
import assert from 'node:assert/strict';
import { readdirSync, readFileSync } from 'node:fs';
import { join } from 'node:path';
import { APP, loadTs } from './_ts-loader.mjs';

const MAIN = join(APP, 'features', 'main');
const BE = join(APP, '..', '..', '..', 'BE', 'Modules', 'App.Modules.PMS');
const read = (...p) => readFileSync(join(...p), 'utf8');

const { mod, cleanup } = await loadTs(join(MAIN, 'night-audit', 'night-audit.util.ts'));
after(cleanup);

/** Mọi chuỗi «/main/…» trong mã máy chủ (bỏ dòng chú thích); phần ghép sau «=» và biểu thức nội suy thay bằng 1. */
function serverLinks() {
  const out = new Set();
  for (const file of readdirSync(join(BE, 'Application')).filter((f) => f.endsWith('.cs'))) {
    for (const line of read(BE, 'Application', file).split('\n')) {
      if (line.trim().startsWith('//')) continue;
      for (const m of line.matchAll(/"(\/main\/(?:\{[^{}]*\}|[^"{}])*)"/g)) {
        const link = m[1].replace(/\{[^}]*\}/g, '1');
        // biểu thức nội suy có thể chứa dấu nháy (date.ToString("yyyy-MM-dd")) nên mẫu trên nuốt trọn cả khối {…}
        out.add(link.endsWith('=') ? `${link}1` : link);
      }
    }
  }
  return [...out].sort();
}

test('mọi lối sửa của máy chủ mở được và trỏ route có thật', () => {
  const links = serverLinks();
  assert.ok(links.length >= 15, `chỉ thấy ${links.length} liên kết — mẫu quét hỏng`);
  const routes = read(MAIN, 'main.routes.ts');
  for (const link of links) {
    const target = mod.resolveFixLink(link);
    assert.ok(target, `màn không gắn liên kết: ${link}`);
    assert.ok(routes.includes(`path: '${target.path.join('/')}'`), `không có route: ${link}`);
  }
});

test('tham số của lối sửa đúng tên mà màn đích đọc', () => {
  const links = serverLinks();
  const has = (prefix) => links.some((l) => l.startsWith(prefix));
  assert.ok(has('/main/declaration?arrivalDateFrom='), 'màn Khai báo lọc theo arrivalDateFrom');
  assert.ok(!links.some((l) => l.includes('fromDate=') || l.includes('transactionId=')), 'không màn nào đọc fromDate / transactionId');
  // Màn hoá đơn: mỗi trạng thái một màn, đều mở hộp chi tiết theo ?id=
  for (const prefix of ['/main/e-invoice?id=', '/main/e-invoice/sign?id=', '/main/e-invoice/issued?id=']) assert.ok(has(prefix), prefix);
  assert.match(read(MAIN, 'e-invoice', 'e-invoice.list-base.ts'), /const id = Number\(p\['id'\]\);[\s\S]*delete p\['id'\];/);
  // Tồn kho: máy chủ lọc theo sản phẩm, màn tính là đang lọc và bỏ khi đổi khách sạn
  assert.match(read(BE, 'Application', 'Command', 'StockInventorySearchCommand.cs'), /public int\? ProductId \{ get; set; \}/);
  assert.match(read(BE, 'Application', 'StockService.Inventory.cs'), /productId == null \|\| x\.Id == productId/);
  const stock = read(MAIN, 'stock', 'stock.component.ts');
  assert.match(stock, /headerFilterKeys = \[[^\]]*'productId'/);
  assert.match(stock, /delete params\['productId'\];/);
});

test('đóng ngày: dấu nội dung kèm dòng nhật ký mới nhất; × lúc bị chặn làm như «Đóng»; cảnh báo quá một trang thì nói rõ', () => {
  const ts = read(MAIN, 'night-audit', 'close', 'night-audit-close-confirm.component.ts');
  assert.match(ts, /fingerprintOf\(\{ \.\.\.payload, latestLogId: this\.preview\.latestLogId \?\? null \}\)/);
  assert.match(ts, /if \(this\.blocked \|\| this\.state === 'error'\) this\.closeAndRefresh\(\);/);
  assert.match(read(MAIN, 'night-audit', 'close', 'night-audit-close-confirm.component.html'), /'night-audit\.confirm\.warningsCut' \| translate: cut/);
  assert.match(read(BE, 'Application', 'NightAuditService.Preview.cs'), /dto\.LatestLogId = context\.LatestLog\?\.Id;/);
});

test('rà soát: kết quả mới về đúng cỡ trang mặc định (không sót dòng 51–100); mở lại ngày không đủ tiền đề thì ẩn bảng kiểm và tổng vướng', () => {
  const scan = read(MAIN, 'night-audit', 'scan', 'night-audit-scan.component.ts');
  assert.match(scan, /this\.pageIndex = 1;\s*this\.pageSize = NIGHT_AUDIT_PAGE_SIZE;/);
  const reopen = read(MAIN, 'night-audit', 'reopen', 'night-audit-reopen.component.html');
  const guarded = reopen.slice(reopen.indexOf('@if (!hideIssues) {\n              <section'));
  assert.ok(guarded.includes('app-night-audit-check-table') && guarded.includes('app-night-audit-issue-table'), 'hai bảng nằm trong khối !hideIssues');
  assert.match(reopen, /@if \(!hideIssues\) \{ <div class="g-status-band__actions/);
});
