// =============================================================================
// report-pdf-print.test.mjs — canh «In thẳng» của PDF báo cáo / phiếu (dev chốt 2026-12-21: quầy lễ tân MỘT máy in mặc định, bấm «In» là in luôn;
//   trình duyệt lễ tân mở bằng `--kiosk-printing`). Nguồn: src/app/features/shared/report-pdf.util.ts + 6 nơi gọi.
//   (1) `printReportPdf`: nạp PDF vào MỘT khung ẩn (có kích thước thật, KHÔNG display:none / visibility:hidden — trình xem PDF không dựng thì in tờ trắng),
//       chờ `load` + một nhịp rồi mới `print()`; thành công KHÔNG tải tệp; gỡ khung + thu hồi địa chỉ sau khi giao lệnh in;
//   (2) lỗi (`print` ném, khung không có cửa sổ, khung không nạp trong hạn) ⇒ rơi về TẢI tệp đúng một lần, không ném;
//   (3) bấm «In» liên tiếp ⇒ khung cũ bị gỡ + địa chỉ cũ thu hồi, không chồng khung, khung cũ không in nữa và KHÔNG tải tệp thừa khi hẹn giờ cũ tới hạn;
//   (3b) in xong trả tiêu điểm bàn phím về phần tử cũ (kể cả khi print ném); tệp rỗng / base64 hỏng ⇒ NÉM (nơi gọi báo «in không được»), không gắn khung, không tải;
//   (4) 6 nơi «In» (Khai báo lưu trú · Phiếu Folio · Báo cáo khách · vận hành · doanh thu · Ca) gọi `printReportPdf`, không còn `downloadPdf`.
//   Giới hạn nói thẳng: KHÔNG có trình duyệt / máy in thật ở đây (DOM giả) — việc ra giấy thật kiểm ở máy lễ tân; test chỉ canh luồng gọi.
//   Đột biến thử trên BẢN SAO: đặt `PDF_UTIL_FILE` (đường dẫn tệp util bản sao) / `PDF_SITES_DIR` (thư mục features/main bản sao).
//   Chạy: `node --test scripts/tests/report-pdf-print.test.mjs` hoặc `npm run check:unit`.
// =============================================================================

import test, { after, afterEach, before, beforeEach, mock } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import { APP, loadTs } from './_ts-loader.mjs';

const UTIL = process.env.PDF_UTIL_FILE || join(APP, 'features', 'shared', 'report-pdf.util.ts');
const SITES = process.env.PDF_SITES_DIR || join(APP, 'features', 'main');
const SITE_FILES = [
  'declaration/parts/declaration-police-box.component.ts',
  'folio/receipt/folio-receipt-dialog.component.ts',
  'guest-report/parts/guest-report-page.base.ts',
  'operations-report/parts/operations-report-page.base.ts',
  'revenue-report/parts/revenue-report-page.base.ts',
  'shift/report/shift-report.component.ts',
];

const STUB_DOWNLOAD = `export function downloadBlob(blob: Blob, name: string): void { (globalThis as any).__downloads.push({ blob, name }); }`;
const FILE = { fileName: 'Phieu.pdf', content: Buffer.from('%PDF-1.4 thu').toString('base64') };

let u;
let cleanup;
before(async () => {
  const loaded = await loadTs(UTIL, { stubs: { '@core/utils/download.util': STUB_DOWNLOAD } });
  u = loaded.mod;
  cleanup = loaded.cleanup;
});
after(() => cleanup && cleanup());

let revoked;
beforeEach(() => {
  globalThis.__downloads = [];
  revoked = [];
  mock.method(URL, 'revokeObjectURL', (url) => { revoked.push(url); });
  mock.timers.enable({ apis: ['setTimeout'] });
});
afterEach(() => {
  mock.timers.tick(u.PRINT_CLEANUP_MS + u.PRINT_LOAD_TIMEOUT_MS + 1000);   // chạy hết hẹn giờ còn lại ⇒ khung của ca này không dính sang ca sau (liveFrame là trạng thái module)
  mock.timers.reset();
  mock.restoreAll();
});

/** DOM giả vừa đủ: một `body`, `createElement('iframe')` trả khung ghi lại cuộc gọi. `opts.print` / `opts.window` đổi hành vi của cửa sổ khung. */
function fakeDoc(opts = {}) {
  const frames = [];
  const body = {
    children: [],
    appendChild(f) { this.children.push(f); },
  };
  const doc = {
    body,
    activeElement: opts.active ?? null,
    createElement(tag) {
      assert.equal(tag, 'iframe');
      const listeners = {};
      const calls = { focus: 0, print: 0 };
      const frame = {
        style: {},
        attrs: {},
        src: '',
        title: '',
        tabIndex: 0,
        calls,
        setAttribute(k, v) { this.attrs[k] = v; },
        addEventListener(type, fn) { listeners[type] = fn; },
        fire(type) { listeners[type]?.(); },
        remove() { body.children = body.children.filter((c) => c !== frame); frame.removed = true; },
        contentWindow: opts.window === null ? null : {
          focus() { calls.focus++; },
          print() { calls.print++; if (opts.print) opts.print(); },
        },
      };
      frames.push(frame);
      return frame;
    },
  };
  return { doc, body, frames };
}

test('in thẳng: khung ẩn có kích thước thật, chờ load + một nhịp rồi print đúng một lần, KHÔNG tải tệp', () => {
  const { doc, body, frames } = fakeDoc();
  u.printReportPdf(FILE, doc);

  assert.equal(frames.length, 1);
  const f = frames[0];
  assert.equal(body.children.length, 1, 'khung gắn vào body');
  assert.match(f.src, /^blob:/, 'nạp PDF bằng địa chỉ blob');
  assert.equal(f.attrs['aria-hidden'], 'true');
  assert.match(f.style.cssText, /position:\s*fixed/);
  assert.match(f.style.cssText, /left:\s*-\d+px/, 'đặt ngoài màn');
  assert.match(f.style.cssText, /width:\s*1px/, 'có kích thước thật (không 0)');
  assert.doesNotMatch(f.style.cssText, /display\s*:\s*none|visibility\s*:\s*hidden/, 'ẩn kiểu display:none / visibility:hidden làm trình xem PDF không dựng ⇒ tờ trắng');

  mock.timers.tick(u.PRINT_AFTER_LOAD_MS + 1000);
  assert.equal(f.calls.print, 0, 'chưa load thì chưa in');

  f.fire('load');
  mock.timers.tick(u.PRINT_AFTER_LOAD_MS - 1);
  assert.equal(f.calls.print, 0, 'load xong còn phải chờ một nhịp rồi mới in');
  mock.timers.tick(1);
  assert.equal(f.calls.print, 1);
  assert.equal(f.calls.focus, 1, 'focus khung trước khi in');
  assert.equal(globalThis.__downloads.length, 0, 'in được thì KHÔNG tải tệp');

  mock.timers.tick(u.PRINT_CLEANUP_MS);
  assert.equal(f.removed, true, 'gỡ khung sau khi giao lệnh in');
  assert.equal(body.children.length, 0);
  assert.equal(f.calls.print, 1, 'không in lần hai');
  assert.equal(globalThis.__downloads.length, 0);
  assert.deepEqual(revoked, [f.src], 'thu hồi đúng địa chỉ blob của khung, đúng một lần');
});

test('print ném lỗi ⇒ tải tệp đúng một lần, gỡ khung, không ném ra ngoài', () => {
  const { doc, body, frames } = fakeDoc({ print: () => { throw new Error('bị chặn'); } });
  assert.doesNotThrow(() => u.printReportPdf(FILE, doc));
  frames[0].fire('load');
  assert.doesNotThrow(() => mock.timers.tick(u.PRINT_AFTER_LOAD_MS));
  assert.equal(globalThis.__downloads.length, 1);
  assert.equal(globalThis.__downloads[0].name, 'Phieu.pdf');
  assert.equal(globalThis.__downloads[0].blob.type, 'application/pdf');
  assert.equal(body.children.length, 0, 'khung đã gỡ');
  assert.deepEqual(revoked, [frames[0].src], 'thu hồi địa chỉ khi rơi về tải');
  mock.timers.tick(u.PRINT_CLEANUP_MS + u.PRINT_LOAD_TIMEOUT_MS);
  assert.equal(globalThis.__downloads.length, 1, 'không tải thêm lần nào khi các hẹn giờ còn lại tới hạn');
  assert.equal(revoked.length, 1, 'không thu hồi lần hai');
});

test('khung không có cửa sổ (contentWindow = null) ⇒ tải tệp', () => {
  const { doc, frames } = fakeDoc({ window: null });
  u.printReportPdf(FILE, doc);
  frames[0].fire('load');
  mock.timers.tick(u.PRINT_AFTER_LOAD_MS);
  assert.equal(globalThis.__downloads.length, 1);
});

test('khung không nạp xong trong hạn ⇒ tải tệp, gỡ khung; load đến muộn không in nữa', () => {
  const { doc, body, frames } = fakeDoc();
  u.printReportPdf(FILE, doc);
  mock.timers.tick(u.PRINT_LOAD_TIMEOUT_MS - 1);
  assert.equal(globalThis.__downloads.length, 0, 'chưa hết hạn');
  mock.timers.tick(1);
  assert.equal(globalThis.__downloads.length, 1);
  assert.equal(body.children.length, 0);
  frames[0].fire('load');
  mock.timers.tick(u.PRINT_AFTER_LOAD_MS + 1000);
  assert.equal(frames[0].calls.print, 0, 'khung đã bị bỏ thì load muộn không in');
  assert.equal(globalThis.__downloads.length, 1);
});

test('bấm In liên tiếp: khung cũ bị gỡ + thu hồi, không in, không tải thừa khi hẹn giờ cũ tới hạn; chỉ khung mới in', () => {
  const { doc, body, frames } = fakeDoc();
  u.printReportPdf(FILE, doc);
  u.printReportPdf(FILE, doc);
  assert.equal(frames.length, 2);
  assert.equal(frames[0].removed, true, 'khung đầu bị gỡ khi bấm lần hai');
  assert.deepEqual(revoked, [frames[0].src], 'địa chỉ của khung đầu được thu hồi ngay');
  assert.equal(body.children.length, 1, 'không chồng khung');
  frames[0].fire('load');
  frames[1].fire('load');
  mock.timers.tick(u.PRINT_AFTER_LOAD_MS);
  assert.equal(frames[0].calls.print, 0);
  assert.equal(frames[1].calls.print, 1);
  mock.timers.tick(u.PRINT_LOAD_TIMEOUT_MS + 1000);   // hẹn giờ «không nạp được» của khung đầu mà không được xoá sẽ tải một PDF thừa ở đây
  assert.equal(globalThis.__downloads.length, 0, 'không tải tệp thừa');
});

test('bấm In khi khung trước CHƯA nạp: hẹn giờ cũ không được rơi về tải sau khi bị thay', () => {
  const { doc, frames } = fakeDoc();
  u.printReportPdf(FILE, doc);
  u.printReportPdf(FILE, doc);   // thay khung đầu trước khi nó load
  mock.timers.tick(u.PRINT_LOAD_TIMEOUT_MS - 1);
  assert.equal(globalThis.__downloads.length, 0);
  frames[1].fire('load');
  mock.timers.tick(u.PRINT_AFTER_LOAD_MS + u.PRINT_LOAD_TIMEOUT_MS);   // qua hạn của khung đầu
  assert.equal(globalThis.__downloads.length, 0, 'khung đầu đã bị thay: hẹn giờ của nó không được tải PDF');
  assert.equal(frames[1].calls.print, 1);
});

test('tiêu điểm bàn phím: trả về phần tử cũ sau khi in, cả khi print ném lỗi', () => {
  const focused = [];
  const before = { focus() { focused.push('cũ'); } };
  const { doc, frames } = fakeDoc({ active: before });
  u.printReportPdf(FILE, doc);
  frames[0].fire('load');
  mock.timers.tick(u.PRINT_AFTER_LOAD_MS);
  assert.equal(frames[0].calls.focus, 1);
  assert.deepEqual(focused, ['cũ'], 'sau print() trả tiêu điểm về phần tử đang có trước đó');

  focused.length = 0;
  const bad = fakeDoc({ active: before, print: () => { throw new Error('x'); } });
  u.printReportPdf(FILE, bad.doc);
  bad.frames[0].fire('load');
  mock.timers.tick(u.PRINT_AFTER_LOAD_MS);
  assert.deepEqual(focused, ['cũ'], 'print ném lỗi vẫn trả tiêu điểm');
});

test('tệp rỗng hoặc base64 hỏng: NÉM lỗi (nơi gọi báo «in không được»), không gắn khung, không tải, không giết khung đang sống', () => {
  const { doc, body, frames } = fakeDoc();
  u.printReportPdf(FILE, doc);   // một khung đang sống
  assert.throws(() => u.printReportPdf({ fileName: 'x.pdf', content: '***không phải base64***' }, doc));
  assert.throws(() => u.printReportPdf({ fileName: 'x.pdf', content: '' }, doc), /rỗng/);
  assert.throws(() => u.printReportPdf(null, doc));
  assert.equal(body.children.length, 1, 'khung đang sống còn nguyên');
  assert.equal(frames.length, 1, 'không tạo thêm khung');
  assert.equal(frames[0].removed, undefined);
  assert.equal(globalThis.__downloads.length, 0);
});

test('downloadPdf vẫn tải tệp (đường rơi về / dùng riêng)', () => {
  u.downloadPdf(FILE);
  assert.equal(globalThis.__downloads.length, 1);
  assert.equal(globalThis.__downloads[0].name, 'Phieu.pdf');
  assert.equal(globalThis.__downloads[0].blob.type, 'application/pdf');
});

test('6 nơi «In» gọi printReportPdf, không còn gọi downloadPdf', () => {
  for (const rel of SITE_FILES) {
    const text = readFileSync(join(SITES, rel), 'utf8');
    assert.match(text, /import \{[^}]*\bprintReportPdf\b[^}]*\} from '[./]+\/shared\/report-pdf\.util'/, `${rel}: import printReportPdf`);
    assert.match(text, /printReportPdf\(file\)/, `${rel}: gọi printReportPdf(file)`);
    assert.doesNotMatch(text, /\bdownloadPdf\b/, `${rel}: không còn downloadPdf`);
  }
});
