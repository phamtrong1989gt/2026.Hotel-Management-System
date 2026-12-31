// =============================================================================
// basic-screens-uniform-20261231.test.mjs — canh đợt 3 «đồng nhất» của rà soát màn nghiệp vụ cơ bản (dev 2026-12-31, A-259):
//   (12) chân hộp viết tay cùng kiểu nút với `g-dialog-footer` của lõi, nút thoát đứng đầu (góc trái); (13) trạng thái buồng phòng và chữ «Tải lại» mỗi thứ một tên,
//   ô lọc chọn nhiều của Sơ đồ phòng để trống = «Tất cả»; tên bảng (chỉ trình đọc màn hình đọc) không để lộ «{{n}}»; (14) cột Folio bỏ ô tìm / lọc khi đơn ít Folio; (15) Folio đóng sổ khoá cả «Tiền phòng» · «Ghi khác» · «Thu chi khác».
//   Mẫu HTML của Folio được VẼ bằng bộ dựng mẫu của Sơ đồ phòng, quyết định khoá nút là hàm THẬT. Không dựng Angular — vị trí nút, bề rộng phải xem màn thật.
// =============================================================================
import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync, readdirSync } from 'node:fs';
import { join, relative } from 'node:path';
import { APP, ROOT, loadTs } from './_ts-loader.mjs';
import typescript from 'typescript';
import { box, code, html } from './_box-harness.mjs';
import { renderSource } from './_rp-harness.mjs';

const MAIN = join(APP, 'features', 'main');
const STUBS = { '@core/utils/money.util': readFileSync(join(ROOT, '..', '..', '..', '0.Core', 'src', 'Core', 'FE', 'platform', 'core', 'utils', 'money.util.ts'), 'utf8') };
const read = (...p) => readFileSync(join(MAIN, ...p), 'utf8');
const dict = (mod, lang) => JSON.parse(read(mod, 'i18n', `${lang}.json`))[mod];
const flat = (o, at = '') => Object.entries(o).flatMap(([k, v]) => (v && typeof v === 'object' ? flat(v, `${at}${k}.`) : [[`${at}${k}`, String(v)]]));
/** Khai báo lưu trú đang được sửa ở phiên khác nên ba hộp phụ của nó chưa theo kiểu nút chung — làm xong thì bỏ ngoại lệ này. */
const LATER = ['declaration/parts/declaration-batches-box.component.html', 'declaration/parts/declaration-personal-box.component.html', 'declaration/parts/declaration-police-box.component.html'];

let folio;
let done = () => {};
before(async () => { const x = await loadTs(join(MAIN, 'folio', 'folio.util.ts'), { stubs: STUBS }); folio = x.mod; done = x.cleanup; });
after(() => done());

// ───────────── (12) chân hộp ─────────────

const files = (dir) => readdirSync(dir, { withFileTypes: true }).flatMap((e) => (e.isDirectory() ? files(join(dir, e.name)) : /\.(html|component\.ts)$/.test(e.name) ? [join(dir, e.name)] : []));
const TAG = /<g-button\b(?:"[^"]*"|'[^']*'|[^'">])*>/g;
const isQuiet = (tag) => /\stype="text"/.test(tag) && /\scolor="neutral"/.test(tag);
/** Nút thoát: nút chữ trung tính, bấm là đóng / quay lại (không phải «Sao chép», «Đặt lại» cùng kiểu chữ). */
const isExit = (tag) => isQuiet(tag) && /\(click\)="(close|cancel|back|done|tryClose|requestClose|requestCancel|choose\('(cancel|back)')/.test(tag);
/** Bước KẾT QUẢ của thao tác hàng loạt theo hộp kết quả của lõi (`g-bulk-result`): «Sao chép lỗi» bên trái, «Đóng» là nút chính bên phải. */
const RESULT_STEP = ['customer/anonymize-batch/customer-anonymize-batch.component.html', 'housekeeping/batch/housekeeping-batch.component.html'];

/** Mọi chân hộp viết tay của các màn: `{ file, body }`. */
const footers = () => files(MAIN).flatMap((path) => [...code(readFileSync(path, 'utf8')).matchAll(/<mat-dialog-actions[^>]*>([\s\S]*?)<\/mat-dialog-actions>/g)]
  .map((m) => ({ file: relative(MAIN, path).replaceAll('\\', '/'), body: m[1] })));

test('chân hộp viết tay: mọi nút bo tròn, nút chính (tô đặc) nổi — cùng kiểu với g-dialog-footer của lõi', () => {
  const all = footers();
  assert.ok(all.length > 90, `chỉ thấy ${all.length} chân hộp — bộ dò hỏng`);
  for (const { file, body } of all) {
    if (LATER.includes(file)) continue;
    for (const tag of body.match(TAG) ?? []) {
      assert.match(tag, /\sshape="pill"/, `${file}: ${tag}`);
      const filled = !/\s\[?type\]?="/.test(tag) || /\stype="filled"/.test(tag);
      if (filled) assert.match(tag, /\s\[?raised\]?[\s=>/]/, `${file}: nút chính phải nổi ${tag}`);
      if (/\sicon="close"/.test(tag)) assert.ok(isExit(tag), `${file}: nút Đóng là nút chữ trung tính ${tag}`);
    }
  }
});

test('nút thoát (chữ, trung tính) đứng ĐẦU chân hộp; một luật chung đẩy nó về góc trái', () => {
  let seen = 0;
  for (const { file, body } of footers()) {
    if (!(body.match(TAG) ?? []).some(isExit)) continue;
    seen++;
    const first = /<[a-z][\w-]*(?:"[^"]*"|'[^']*'|[^'">])*>/.exec(body)[0];
    assert.ok(first.startsWith('<g-button') && isExit(first), `${file}: phần tử đầu là ${first}`);
  }
  assert.ok(seen > 80, `chỉ thấy ${seen} chân hộp có nút thoát`);
  assert.match(readFileSync(join(ROOT, 'src', 'styles.scss'), 'utf8'), /^\.mat-mdc-dialog-actions > g-button\[type="text"\]\[color="neutral"\]:first-child \{ margin-inline-end: auto; \}$/m);
});

test('nút chữ phụ («Sao chép», «Đặt lại») không đứng trước nút thoát trong cùng một bước của hộp', () => {
  let quiet = 0;
  for (const { file, body } of footers()) {
    if (LATER.includes(file)) continue;
    for (const step of body.split(/@case\s*\([^)]*\)/)) {
      const tags = (step.match(TAG) ?? []).filter(isQuiet);
      if (!tags.length) continue;
      quiet++;
      if (RESULT_STEP.includes(file) && /icon="content_copy"/.test(tags[0])) { assert.match((step.match(TAG) ?? []).at(-1), /color="primary"[^>]*\(click\)="closeDialog\(\)"/, `${file}: Đóng là nút chính, đứng cuối`); continue; }
      assert.ok(isExit(tags[0]), `${file}: ${tags[0]}`);
    }
  }
  assert.ok(quiet > 80, `chỉ xét ${quiet} bước`);
});

test('«Đóng» có mặt cùng nút khác thì đứng trước chúng (hai hộp kết quả lô có «Sao chép lỗi» / «Đặt lại»)', () => {
  for (const [file, exit] of [['room-plan/parts/room-plan-hk-result.component.html', 'close()'], ['e-invoice-log/night-check/e-invoice-log-night-check.component.html', 'cancel()'], ['reservation/batch/reservation-batch-form.component.html', 'close()']]) {
    const body = /<mat-dialog-actions[^>]*>([\s\S]*?)<\/mat-dialog-actions>/.exec(code(read(...file.split('/'))))[1];
    assert.ok(body.match(TAG)[0].includes(`(click)="${exit}"`), `${file}: nút đầu phải là nút thoát`);
  }
  assert.match(code(read('room-plan', 'create', 'room-plan-create.component.html')), /\(click\)="requestClose\(\)">\{\{ 'reservation\.close' \| translate \}\}/, 'thoát hộp là «Đóng», không «Huỷ»');
});

// ───────────── (13) một thứ một tên ─────────────

test('trạng thái buồng phòng: máy chủ, Sơ đồ phòng và Đặt phòng gọi cùng tên', () => {
  const source = readFileSync(join(ROOT, '..', 'BE', 'Modules', 'App.Modules.PMS', 'Domain', 'Room.cs'), 'utf8');
  const body = /enum EHousekeepingStatus : byte\s*\{([\s\S]*?)\n\}/.exec(source)[1];
  const server = Object.fromEntries([...body.matchAll(/\[Display\(Name = "([^"]+)"\)\]\s*(\w+) = (\d)/g)].map((m) => [m[3], m[1]]));
  assert.deepEqual(server, { 0: 'Bẩn', 1: 'Đang dọn', 2: 'Sạch', 3: 'Đã kiểm', 4: 'Không làm phiền' });
  assert.deepEqual(dict('reservation', 'vi').housekeeping, server);
  const tile = dict('room-plan', 'vi').tile;
  for (const mod of ['reservation', 'room-plan', 'housekeeping', 'room', 'folio', 'night-audit'])
    for (const [key, text] of flat(JSON.parse(read(mod, 'i18n', 'vi.json')))) assert.doesNotMatch(text, /đã dọn(?! sạch)|đã kiểm tra/i, `${mod}: ${key}`);
  assert.deepEqual([tile.dirty, tile.cleaning, tile.clean, tile.inspected, tile.doNotDisturb], Object.values(server));
});

test('lấy lại dữ liệu chỉ có một chữ «Tải lại»; «Làm mới dữ liệu» của Khai báo lưu trú là lệnh tính lại hồ sơ nên giữ tên riêng', () => {
  const mods = readdirSync(MAIN, { withFileTypes: true }).filter((e) => e.isDirectory() && !e.name.startsWith('declaration')).map((e) => e.name);
  let checked = 0;
  for (const mod of mods) {
    let texts;
    try { texts = JSON.parse(read(mod, 'i18n', 'vi.json')); } catch { continue; }
    checked++;
    for (const [key, text] of flat(texts)) {
      if (key.includes('Preview.') || key.includes('preview.')) continue;   // chữ của trang mẫu, không ở màn thật
      assert.doesNotMatch(text.replaceAll('«Làm mới dữ liệu»', ''), /làm mới|nạp lại/i, `${mod}: ${key}`);
    }
  }
  assert.ok(checked > 30, `chỉ đọc ${checked} module`);
  for (const [mod, key] of [['folio', 'main.refresh'], ['room-plan', 'refresh'], ['shift', 'refresh'], ['reservation', 'dlg.refresh']]) {
    const at = (lang) => key.split('.').reduce((o, k) => o?.[k], dict(mod, lang)) ?? dict(mod, lang)[key.split('.').at(-1)];
    assert.deepEqual([at('vi'), at('en')], ['Tải lại', 'Reload'], `${mod}.${key}`);
  }
});

test('Sơ đồ phòng: ô lọc chọn nhiều để trống nghĩa là «Tất cả» và ghi đúng như vậy; ô chọn nhiều BẮT BUỘC thì vẫn nhắc «Chọn»', () => {
  const tags = code(read('room-plan', 'room-plan.component.html')).match(/<ct-field type="multi-select"[^>]*>/g);
  assert.equal(tags.length, 4);
  for (const tag of tags) assert.match(tag, /\splaceholder="base\.all"/);
  for (const [mod, file] of [['ticket-price-for-day', 'ticket-price-for-day.component'], ['channel-sync', 'channel-sync.component']]) {
    assert.match(read(mod, `${file}.ts`), /roomTypeIds: \[\[\][^\n]*Validators\.required/, `${mod}: ô bắt buộc`);
    assert.doesNotMatch(code(read(mod, `${file}.html`)), /multi-select"[^>]*base\.all/, `${mod}: trống không phải «Tất cả»`);
  }
});

// ───────────── (14) cột Folio ─────────────

const ALL = -1;
const NO_FILTER = { search: null, roomStatus: ALL, showZero: true, showNegative: true, showPositive: true };

test('ô tìm / lọc của cột Folio: tới 5 Folio thì ẩn, từ 6 thì hiện; đang lọc dở thì không ẩn', () => {
  const need = (total, raw = {}) => folio.listToolsNeeded(total, { ...NO_FILTER, ...raw }, ALL);
  assert.deepEqual([0, 1, 2, 5, 6, 40].map((n) => need(n)), [false, false, false, false, true, true]);
  assert.equal(need(2, { search: '101' }), true);
  assert.equal(need(2, { search: '   ' }), false, 'chỉ có khoảng trắng thì không phải đang lọc');
  assert.equal(need(2, { roomStatus: 0 }), true, 'trạng thái 0 (không đến) cũng là đang lọc');
  assert.equal(need(2, { roomStatus: null }), false);
  assert.equal(need(2, { showZero: false, showNegative: false }), true, 'chip «Còn nợ»');
});

// ───────────── vẽ màn Folio thật với quyền / trạng thái cho trước ─────────────

const MEMBERS = ['get counts()', 'get listToolsShown()', 'private get orderOpen()', 'get moreWriteState()', 'get morePayState()', 'get adjustOnly()', 'private receiptCards(', 'writeState(', 'postState(', 'refundState(', 'why(', 'get canPostService()', 'get roomButtonShown()', 'get moreWriteShown()', 'get morePayShown()', 'get payExtraShown()'];
const ROLES = ['PostService', 'PostRoomCharge', 'PostCompensation', 'PostDiscount', 'Adjust', 'PostPayment', 'PostPaymentAllBills', 'PostPaymentOnBehalf', 'Index'];

function screen({ closed = false, others = [], page = 1, without = [], counts = [1, 0, 1], form = {} } = {}) {
  const has = new Set(ROLES.filter((r) => !without.includes(r)));
  const deps = { writeAction: folio.writeAction, billWriteAction: folio.billWriteAction, refundAction: folio.refundAction, listToolsNeeded: folio.listToolsNeeded, menuAction: folio.menuAction, ALL };
  const scope = box('folioMain', MEMBERS, deps, {
    loadGate: { pending: false, shown: false }, loadState: 'ready', typesPhase: 'ready', page, selectedKey: 7, cancelledPage: 100,
    overview: { countZero: counts[0], countNegative: counts[1], countPositive: counts[2], folioTotal: 2, autoMoveToMain: false, folios: [{ folioKey: 7, isClosed: closed }] }, knownCards: [{ folioKey: 7, isClosed: closed }, ...others],
    card: { folioKey: 7, isClosed: closed, code: '7', roomStatus: 3 }, currentTab: { page, balance: 0 }, data: { roleKey: Object.fromEntries(ROLES.map((r) => [r, r])) }, hasRole: (r) => has.has(r),
    form: { getRawValue: () => ({ ...NO_FILTER, ...form }) }, balanceChips: [{ key: 'all', count: 2 }], isBalanceChipActive: () => false, chipText: (c) => c.key, visibleCards: [], t2Tabs: [], pathSegs: [], selectedIds: [], rows: [],
    typeButtons: [{ id: 1, name: 'Ăn uống' }], typeMore: [], roomManual: [], typeAria: (x) => x.name, paymentKind: {}, opening: false, roomOpening: false,
  });
  const els = renderSource(html('folioMain'), 'folio-main.component.html', scope);
  const at = (mark) => els.find((e) => e.attrs['data-fo'] === mark);
  /** Chú giải của nút = [matTooltip] ở span bọc ngay ngoài. */
  const tip = (mark) => els[els.indexOf(at(mark)) - 1]?.inputs.matTooltip;
  return { els, at, tip };
}

test('cột Folio vẽ thật: đơn 2 Folio không có ô tìm, ô trạng thái, chip; đơn 6 Folio có đủ', () => {
  const tools = (s) => [s.els.some((e) => e.cls.includes('fo-listhead')), !!s.at('balanceChip')];
  assert.deepEqual(tools(screen()), [false, false]);
  assert.deepEqual(tools(screen({ counts: [3, 1, 2] })), [true, true], 'đếm cả ba nhóm số dư');
  assert.deepEqual(tools(screen({ form: { search: '101' } })), [true, true], 'đang lọc thì còn chỗ bỏ lọc');
});

// ───────────── (15) Folio đóng sổ ─────────────

test('Folio đang mở sổ: «Tiền phòng», «Ghi khác», «Thu chi khác» bấm được, không có chú giải', () => {
  const s = screen();
  for (const mark of ['svc-room', 'moreWrite', 'morePay']) assert.deepEqual([s.at(mark).inputs.disabled, s.tip(mark)], [false, ''], mark);
  assert.equal(s.at('adjustAfter'), undefined, 'Điều chỉnh vẫn là một mục của «Ghi khác»');
});

test('Folio đóng sổ, cả đơn đã xong: mọi nút ghi khoá kèm lý do; «Ghi khác» nhường chỗ cho một nút thẳng «Điều chỉnh sau Check-out»', () => {
  const s = screen({ closed: true, others: [{ folioKey: 0, isClosed: true }] });
  for (const mark of ['svc-room', 'svc-type', 'morePay']) assert.deepEqual([s.at(mark).inputs.disabled, s.tip(mark)], [true, 'folio.lock.closed'], mark);
  assert.equal(s.at('moreWrite'), undefined, 'không menu toàn mục khoá');
  assert.equal(s.at('adjustAfter').outputs.click, 'openAdjustAfter()');
  assert.ok(!s.at('adjustAfter').inputs.disabled);
});

test('Folio đóng sổ mà không có quyền Điều chỉnh: «Ghi khác» còn đó nhưng khoá kèm lý do', () => {
  const s = screen({ closed: true, without: ['Adjust'] });
  assert.equal(s.at('adjustAfter'), undefined);
  assert.deepEqual([s.at('moreWrite').inputs.disabled, s.tip('moreWrite')], [true, 'folio.lock.closed']);
});

test('đang xem Folio đã đóng mà đơn còn Folio mở: hai menu vẫn mở để làm việc cấp đơn, mục theo Folio tự khoá', () => {
  const others = [{ folioKey: 0, isClosed: false }, { folioKey: 8, isClosed: false }];
  const s = screen({ closed: true, others });
  assert.equal(s.at('adjustAfter'), undefined, 'Điều chỉnh nằm trong menu cùng «Ghi theo số phòng»');
  for (const mark of ['moreWrite', 'morePay']) assert.deepEqual([s.at(mark).inputs.disabled, s.tip(mark)], [false, ''], mark);
  for (const mark of ['byRoom', 'payAll']) assert.ok(!s.at(mark).inputs.disabled, mark);
  for (const mark of ['svc-room', 'svc-type']) assert.deepEqual([s.at(mark).inputs.disabled, s.tip(mark)], [true, 'folio.lock.closed'], mark);
  const locked = (click) => s.els.find((e) => e.name === 'button' && e.outputs.click === click).inputs.disabled;
  assert.deepEqual(['openCompensation()', 'openDiscount()', 'openPayment(paymentKind.Refund)', 'openPayment(paymentKind.Receivable)', 'openOnBehalf()'].map(locked), [true, true, true, true, true]);
});

test('đang xem Folio đã đóng, đơn còn Folio mở nhưng thiếu quyền việc cấp đơn: menu đó khoá / nhường chỗ như khi cả đơn đã xong', () => {
  const others = [{ folioKey: 8, isClosed: false }];
  const pay = screen({ closed: true, others, without: ['PostPaymentAllBills'] });
  assert.deepEqual([pay.at('morePay').inputs.disabled, pay.tip('morePay'), pay.at('moreWrite').inputs.disabled], [true, 'folio.lock.closed', false]);
  const write = screen({ closed: true, others, without: ['PostService'] });
  assert.ok(write.at('adjustAfter'));
  assert.deepEqual([write.at('moreWrite'), write.at('morePay').inputs.disabled], [undefined, false]);
});

test('trang Đã huỷ của Folio còn mở: «Tiền phòng» khoá như nút loại; hai menu vẫn mở được vì còn mục cấp đơn', () => {
  const s = screen({ page: 100 });
  assert.deepEqual([s.at('svc-room').inputs.disabled, s.tip('svc-room')], [true, 'folio.lock.cancelledPage']);
  assert.deepEqual([s.at('moreWrite').inputs.disabled, s.at('morePay').inputs.disabled], [false, false]);
});

test('việc trong nhãn «Hôm nay» không bị khoá theo Folio đang xem: hộp Tiền phòng và Thanh toán các bill tính cho cả đơn', () => {
  const ts = code(read('folio', 'main', 'folio-main.component.ts'));
  for (const [name, role] of [['openRoomDue', 'PostRoomCharge'], ['openPayAll', 'PostPaymentAllBills']]) {
    const body = new RegExp(`  ${name}\\(\\): void \\{\\n([^\\n]*)`).exec(ts)[1];
    assert.match(body, new RegExp(`!this\\.hasRole\\(this\\.data\\.roleKey\\.${role}\\)`), name);
    assert.doesNotMatch(body, /postState|moreWriteState|morePayState|isClosed/, name);
  }
});

// ───────────── tên bảng cho trình đọc màn hình ─────────────

/** Các khoá câu chữ trong một biểu thức của mẫu, kèm tên tham số được truyền (rỗng = không truyền; `undefined` = truyền bằng biến, không đọc được tên). */
function keysIn(expr) {
  const out = [];
  const walk = (n) => {
    if (typescript.isObjectLiteralExpression(n)) {
      const prop = (name) => n.properties.find((p) => p.name?.text === name)?.initializer;
      const key = prop('key');
      const params = prop('params');
      if (key && typescript.isStringLiteralLike(key)) { out.push([key.text, params && typescript.isObjectLiteralExpression(params) ? params.properties.map((p) => p.name.text) : params ? undefined : []]); return; }
    }
    if (typescript.isStringLiteralLike(n)) out.push([n.text, []]);
    typescript.forEachChild(n, walk);
  };
  walk(typescript.createSourceFile('x.ts', `(${expr})`, typescript.ScriptTarget.Latest, true));
  return out;
}

test('tên bảng: câu chữ có «{{x}}» thì phải truyền đúng tham số x dạng { key, params }, không viết thẳng khoá', () => {
  const SAMPLE = join(APP, 'features', 'sample');
  const pages = [...files(MAIN), ...files(SAMPLE)];
  const text = {};
  for (const mod of readdirSync(MAIN)) {
    let raw;
    try { raw = ['vi', 'en'].map((lang) => JSON.parse(read(mod, 'i18n', `${lang}.json`))); } catch { continue; }
    for (const one of raw) for (const [key, value] of flat(one)) (text[key] ??= []).push(value);
  }
  let seen = 0;
  const leaked = pages.flatMap((path) => [...code(readFileSync(path, 'utf8')).matchAll(/<g-simple-table\b(?:"[^"]*"|'[^']*'|[^'">])*>/g)].flatMap(([tag]) =>
    [...tag.matchAll(/\s(\[?)(?:caption|ariaLabel)\]?="([^"]+)"/g)].flatMap(([, bound, value]) => (bound ? keysIn(value) : [[value, []]])).filter(([key, given]) => {
      if (text[key]) seen++;
      // `params` là biến (không đọc được tên) ⇒ bỏ qua
      return given && text[key]?.some((v) => [...v.matchAll(/\{\{\s*(\w+)\s*\}\}/g)].some(([, name]) => !given.includes(name)));
    }).map(([key]) => `${relative(APP, path)}: ${key}`)));
  assert.ok(seen > 40, `chỉ dò được ${seen} tên bảng — bộ dò hỏng`);
  assert.deepEqual(leaked, []);
});
