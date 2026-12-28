// =============================================================================
// list-load-error.test.mjs — máy chủ lỗi thì danh sách phải báo lỗi, không hiện như chưa có dữ liệu (features/shared/list-load-error.interceptor.ts).
//   · chạy THẬT interceptor với HttpRequest / HttpResponse của Angular;
//   · quét MỌI màn ghi đè `searchPageApi()`: lượt nạp phải nằm trong danh sách đường dẫn, hoặc màn tự báo lỗi (SELF_HANDLED kèm bằng chứng trong mã);
//   · câu phụ dưới dòng lỗi đúng với mọi nguyên nhân: không nhắc thông báo nào khác, không đổ cho mạng;
//   · mọi bảng danh sách có câu lỗi riêng, đủ tiếng Việt và tiếng Anh (thiếu thì lõi hiện «Đã xảy ra lỗi»);
//   · hộp «Danh sách khách giao công an»: lượt lỗi bỏ số dòng cũ và giữ yêu cầu ghi nhật ký xem.
//   Đột biến: LIST_LOAD_ERROR_FILE trỏ tới bản sao của interceptor.
// =============================================================================
import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync, readdirSync } from 'node:fs';
import { createRequire } from 'node:module';
import { join } from 'node:path';
import { APP, ROOT, loadTs } from './_ts-loader.mjs';

const FILE = process.env.LIST_LOAD_ERROR_FILE || join(APP, 'features', 'shared', 'list-load-error.interceptor.ts');
const MAIN = join(APP, 'features', 'main');
const text = (file) => readFileSync(file, 'utf8').replace(/\r\n/g, '\n');
const rx = createRequire(join(ROOT, 'package.json'))('rxjs');

let u; let http; let cleanup;
before(async () => {
  await import('@angular/compiler');
  http = await import('@angular/common/http');
  const loaded = await loadTs(FILE, { stubs: {
    '@angular/common/http': `export { HttpResponse } from ${JSON.stringify(import.meta.resolve('@angular/common/http'))};`,
    rxjs: `import { createRequire } from 'node:module'; export const { map } = createRequire(${JSON.stringify(join(ROOT, 'package.json'))})('rxjs');`,
  } });
  u = loaded.mod; cleanup = loaded.cleanup;
});
after(() => cleanup?.());

const FAILED = { status: false, errorCode: 2, message: 'Thao tác không thành công, vui lòng thử lại', data: null };
/** Gửi một lượt gọi qua interceptor; trả `{ body }` khi màn nhận được phong bì, `{ error }` khi màn nhận được lỗi. */
const send = (url, body, method = 'GET') => rx.firstValueFrom(
  u.listLoadErrorInterceptor(new http.HttpRequest(method, url, method === 'POST' ? {} : undefined), () => rx.of(new http.HttpResponse({ status: 200, body, url }))),
).then((event) => ({ body: event.body }), (error) => ({ error }));

test('danh sách + lỗi hệ thống ⇒ màn nhận LỖI là câu của máy chủ (chuỗi như errorInterceptor của lõi)', async () => {
  for (const url of ['https://x/api/main/Zone/searchpaged', '/api/main/Customer/SearchPaged', '/api/main/EInvoiceLog/LogSearchPaged', '/api/main/Stock/SearchInventory?pageIndex=1'])
    assert.deepEqual(await send(url, FAILED), { error: FAILED.message }, url);
  assert.deepEqual(await send('/api/main/Customer/SearchPaged', FAILED, 'POST'), { error: FAILED.message }, 'danh sách đọc bằng POST');
  assert.deepEqual(await send('/a/searchpaged', { ...FAILED, errorCode: 'ServerError' }), { error: FAILED.message }, 'mã lỗi gửi dạng tên');
  assert.deepEqual(await send('/a/searchpaged', { ...FAILED, message: '  ' }), { error: 'ServerError' }, 'không có câu vẫn là lỗi');
});

test('không phải lỗi hệ thống ⇒ phong bì đi qua nguyên vẹn', async () => {
  const rejected = { ...FAILED, errorCode: 3, message: 'Khoảng ngày quá dài' };
  const rows = { status: true, errorCode: 0, data: [{ id: 1 }], totalRecord: 1 };
  for (const body of [rejected, { ...FAILED, errorCode: 1 }, rows, { ...rows, errorCode: 2 }, null, 'chữ']) assert.equal((await send('/a/searchpaged', body)).body, body);
});

test('lượt gọi khác danh sách ⇒ màn vẫn tự đọc phong bì như trước', async () => {
  for (const url of ['/api/main/Zone/create', '/api/main/Zone/Count', '/api/main/RoomPlan/GetRooms', '/api/main/Zone/searchpagedExport', '/api/main/RevenueReport/GetAdr'])
    assert.equal((await send(url, FAILED)).body, FAILED, url);
});

test('đã nối: ngay sau pendingRequestInterceptor, ngoài mã hoá và ngoài bộ báo lỗi chung', () => {
  const list = /withInterceptors\(\[([^\]]+)\]\)/.exec(text(join(APP, 'app.config.ts')))[1].split(',').map((x) => x.trim());
  assert.deepEqual(list.slice(0, 2), ['pendingRequestInterceptor', 'listLoadErrorInterceptor']);
  for (const inner of ['cryptoInterceptor', 'errorInterceptor']) assert.ok(list.indexOf(inner) > 1, inner);
});

/** Màn tự đọc phong bì và tự báo lỗi ⇒ không cần nằm trong danh sách đường dẫn; giá trị = mã chứng minh. */
const SELF_HANDLED = {
  'guest-report/parts/guest-report-page.base.ts': /this\.failedMessage = page \? ''/,
  'operations-report/parts/operations-report-page.base.ts': /this\.failedMessage = page \? ''/,
  'revenue-report/parts/revenue-report-page.base.ts': /this\.failedMessage = page \? ''/,
  'revenue-report/night-audit/revenue-report-night-audit.component.ts': /this\.transactionMessage = outcome\.ok \? ''/,
  'einvoice-tax-rate-map/einvoice-tax-rate-map.component.ts': /if \(!overview\) throw new Error/,
  'e-invoice-log/locks/e-invoice-log-locks.component.ts': /this\.lookupMessage = res\?\.message/,
};
const files = readdirSync(MAIN, { recursive: true }).map(String).filter((f) => f.endsWith('.ts')).map((f) => f.replace(/\\/g, '/'));
/** Tên endpoint cuối đường dẫn mà hàm `method` của một service trong thư mục module gọi tới. */
const endpointsOf = (dir, method) => files.filter((f) => f.startsWith(`${dir}/`) && f.endsWith('.service.ts')).flatMap((f) => {
  const src = text(join(MAIN, f)); const at = src.search(new RegExp(`^  (?:override )?${method}\\(`, 'm'));
  if (at < 0) return [];
  const url = /['`](?:\$\{this\.url\})?(\/\w+)['`]/.exec(src.slice(at));
  return url ? [url[1]] : [];
});

test('mọi màn ghi đè searchPageApi(): lượt nạp nằm trong danh sách đường dẫn, hoặc màn tự báo lỗi', () => {
  const overrides = files.filter((f) => /override searchPageApi\(\)/.test(text(join(MAIN, f))));
  assert.ok(overrides.length >= 25, `chỉ thấy ${overrides.length} màn — đường quét hỏng`);
  for (const f of overrides) {
    const src = text(join(MAIN, f)); const from = src.indexOf('override searchPageApi()'); const body = src.slice(from, src.indexOf('\n  }\n', from));
    if (SELF_HANDLED[f]) { assert.match(body, SELF_HANDLED[f], f); continue; }
    const calls = [...body.matchAll(/this\.service\.(\w+)\(/g)].map((m) => m[1]);
    assert.ok(calls.length || /super\.searchPageApi\(\)/.test(body), `${f}: không nhận ra lượt nạp — khai SELF_HANDLED nếu màn tự báo lỗi`);
    for (const method of calls) {
      const urls = endpointsOf(f.split('/')[0], method); if (method === 'searchPaged') urls.push('/searchpaged');   // hàm có sẵn của BaseCrudService
      assert.ok(urls.length, `${f}: không thấy đường dẫn của ${method}()`);
      for (const url of urls) assert.ok(u.isListLoadUrl(`/api/main/X${url}`), `${f}: ${url} chưa có trong LIST_LOAD_PATH ⇒ máy chủ lỗi sẽ hiện như chưa có dữ liệu`);
    }
  }
});

test('service tự viết searchPaged() cũng gọi đường dẫn đã nhận', () => {
  const own = files.filter((f) => f.endsWith('.service.ts') && /override searchPaged\(/.test(text(join(MAIN, f))));
  assert.ok(own.length >= 2, `chỉ thấy ${own.length} service — đường quét hỏng`);
  for (const f of own) for (const url of endpointsOf(f.split('/')[0], 'searchPaged')) assert.ok(u.isListLoadUrl(url), `${f}: ${url}`);
});

test('câu phụ dưới dòng lỗi: không dựa vào một thông báo khác, không đổ cho kết nối (máy chủ lỗi thì cả hai đều sai)', () => {
  const sources = readdirSync(MAIN, { recursive: true }).map(String).filter((f) => /\.(html|ts)$/.test(f));
  const keys = new Set(sources.flatMap((f) => {
    const src = text(join(MAIN, f));
    const values = [...src.matchAll(/errorDescription\]?="([^"]+)"/g), ...[...src.matchAll(/<g-error-state([^>]*)>/g)].flatMap((m) => [...m[1].matchAll(/\[?description\]?="([^"]+)"/g)])].map((m) => m[1]);
    return values.flatMap((v) => v.match(/[a-z][\w-]*(?:\.[\w-]+)+/g) ?? []);
  }));
  let seen = 0;
  for (const [lang, wrong] of [['vi', /thông báo cho biết|kiểm tra kết nối/i], ['en', /if the message says|check (the|your) (network )?connection/i]]) {
    for (const f of readdirSync(MAIN, { recursive: true }).map(String).filter((x) => x.endsWith(join('i18n', `${lang}.json`)))) {
      const walk = (o, path) => { for (const [k, v] of Object.entries(o)) { const key = path ? `${path}.${k}` : k; if (v && typeof v === 'object') walk(v, key); else if (keys.has(key)) { seen++; assert.doesNotMatch(String(v), wrong, `${lang} ${key}`); } } };
      walk(JSON.parse(text(join(MAIN, f))), '');
    }
  }
  assert.ok(seen >= 80, `chỉ soát ${seen} câu — đường quét hỏng`);
});

test('mọi bảng danh sách có câu lỗi riêng, khoá có đủ ở hai ngôn ngữ (thiếu thì chỉ hiện «Đã xảy ra lỗi»)', () => {
  const dict = {};
  for (const lang of ['vi', 'en']) for (const f of readdirSync(MAIN, { recursive: true }).map(String).filter((x) => x.endsWith(join('i18n', `${lang}.json`)))) Object.assign(dict[lang] ??= {}, JSON.parse(text(join(MAIN, f))));
  const read = (lang, key) => key.split('.').reduce((o, k) => o?.[k], dict[lang]);
  let tables = 0;
  for (const f of readdirSync(MAIN, { recursive: true }).map(String).filter((x) => /\.(html|ts)$/.test(x))) {
    for (const [tag] of text(join(MAIN, f)).matchAll(/<g-table-template\b[^>]*>/g)) {
      tables++;
      const title = /\serrorTitle="([^"]+)"/.exec(tag)?.[1]; const hint = /\serrorDescription="([^"]+)"/.exec(tag)?.[1];
      assert.ok(title, `${f}: bảng chưa có errorTitle`);
      for (const key of [title, hint].filter(Boolean)) for (const lang of ['vi', 'en']) assert.ok(typeof read(lang, key) === 'string' && read(lang, key).trim(), `${f}: ${key} chưa có câu ${lang}`);
    }
  }
  assert.ok(tables >= 35, `chỉ thấy ${tables} bảng — đường quét hỏng`);
});

test('hộp giao công an: lượt lỗi bỏ số dòng cũ (khoá Xuất / In) và giữ yêu cầu ghi nhật ký cho lần thử lại', async () => {
  const src = text(join(MAIN, 'declaration', 'parts', 'declaration-police-box.component.ts'));
  const from = src.indexOf('override searchPageApi()'); const method = src.slice(src.indexOf('{', from), src.indexOf('\n  }\n', from) + 4);
  const ts = (await import('typescript')).default;
  const js = ts.transpile(`(function (tap, buildGuestListCommand, DECLARATION_PAGE_SIZE, messageText) ${method})`, { target: ts.ScriptTarget.ES2022 });
  const sent = []; let reply;
  const box = { params: {}, applied: { range: {} }, logViewNext: true, total: 9, errorNote: 'câu cũ', translate: { instant: (k) => k },
    service: { searchGuestList: (cmd) => { sent.push(cmd.logView); return reply; } },
    responseAdapter: { mutation: (r) => ({ ok: r.status, message: r.message }), paged: (r) => ({ total: r.total }) } };
  const load = () => rx.firstValueFrom((0, eval)(js).call(box, rx.tap, (_r, _n, _s, _c, logView) => ({ logView }), 50, (m) => m)).catch(() => undefined);
  reply = rx.throwError(() => 'lỗi'); await load();
  assert.deepEqual([box.total, box.errorNote, box.logViewNext], [0, '', true]);
  reply = rx.of({ status: true, total: 4 }); await load(); await load();
  assert.deepEqual([box.total, box.logViewNext], [4, false]);
  assert.deepEqual(sent, [true, true, false], 'lần thử lại vẫn ghi nhật ký, lật trang thì không');
});
