// =============================================================================
// basic-screens-20261231.test.mjs — canh đợt sửa «rà soát màn nghiệp vụ cơ bản» (dev 2026-12-31, A-258):
//   (1) Folio mở sẵn trang còn nợ; (2) một số dư một cách gọi «Còn nợ» / «Khách thừa», không dấu âm; (3) nút thoát hộp không gọi là «Huỷ»;
//   (4) giờ mở ca là giờ thật; (5) loại phòng không có phòng dùng được không lên bảng tạo đơn; (6) không còn chữ nội bộ «MAIN» / «Module».
//   Hàm thuần chạy THẬT; phần còn lại đọc mẫu HTML / i18n. Không dựng Angular — bề rộng, chữ tràn phải xem màn thật.
// =============================================================================
import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync, readdirSync } from 'node:fs';
import { join } from 'node:path';
import { APP, ROOT, loadTs } from './_ts-loader.mjs';
import { DIR as RSV, box, html as rsvHtml, raw as rsvRaw } from './_box-harness.mjs';

const MAIN = join(APP, 'features', 'main');
const STUBS = { '@core/utils/money.util': readFileSync(join(ROOT, '..', '..', '..', '0.Core', 'src', 'Core', 'FE', 'platform', 'core', 'utils', 'money.util.ts'), 'utf8') };
const read = (...p) => readFileSync(join(MAIN, ...p), 'utf8');
const dict = (mod, lang) => JSON.parse(read(mod, 'i18n', `${lang}.json`))[mod];
const flat = (o, at = '') => Object.entries(o).flatMap(([k, v]) => (v && typeof v === 'object' ? flat(v, `${at}${k}.`) : [[`${at}${k}`, String(v)]]));
const say = (mod) => (key, params) => {
  const text = key.split('.').slice(1).reduce((o, k) => o?.[k], dict(mod, 'vi'));
  assert.equal(typeof text, 'string', `thiếu khoá ${key}`);
  return text.replace(/\{\{(\w+)\}\}/g, (_, k) => String(params?.[k]));
};

let folio; let list; let create; let shift;
const cleanups = [];
before(async () => {
  const load = async (...p) => { const x = await loadTs(join(MAIN, ...p), { stubs: STUBS }); cleanups.push(x.cleanup); return x.mod; };
  folio = await load('folio', 'folio.util.ts');
  list = await load('reservation', 'reservation.list.util.ts');
  create = await load('reservation', 'reservation.create.util.ts');
  shift = await load('shift', 'shift.util.ts');
});
after(() => cleanups.forEach((f) => f()));

// ───────────── (1) Folio mở đúng chỗ còn nợ ─────────────

test('trang mở sẵn: trang đầu tiên CÒN NỢ, không trang nào nợ thì trang có giao dịch đầu tiên; trang HỦY không bao giờ được chọn', () => {
  const page = (n, count, balance) => ({ page: n, count, balance, hasInfo: false });
  assert.equal(folio.defaultPage([page(1, 2, 0), page(2, 3, 500_000), page(3, 1, 900_000)]), 2, 'trang 1 đã cân ⇒ mở trang 2 còn nợ');
  assert.equal(folio.defaultPage([page(3, 1, 10), page(2, 1, 20), page(1, 1, -50)]), 2, 'xếp theo số trang, trang thừa tiền không phải trang nợ');
  assert.equal(folio.defaultPage([page(1, 0, 0), page(2, 4, -200_000)]), 2, 'không nợ ⇒ trang có giao dịch');
  assert.equal(folio.defaultPage([page(1, 0, 0), page(100, 5, 700_000)]), 1, 'trang HỦY không tính');
  assert.equal(folio.defaultPage([]), 1);
});

test('mở Folio lần đầu là đứng ngay ở trang còn nợ; làm mới tự động không đổi trang người dùng đang xem', () => {
  const pages = [1, 2, 3].map((n) => ({ page: n, count: n === 3 ? 0 : 2, balance: n === 2 ? 500_000 : 0, hasInfo: false }));
  const dto = { pages, folios: [], selectedFolioKey: 7, countZero: 0, countNegative: 0, countPositive: 1 };
  const deps = { refreshPlan: folio.refreshPlan, listDue: folio.listDue, cardOfSelected: folio.cardOfSelected, buildTabs: folio.buildTabs, defaultPage: folio.defaultPage };
  const quiet = Object.fromEntries(['syncOverviewView', 'syncSelection', 'schedule', 'loadTransactions'].map((k) => [k, () => {}]));
  const screen = (state) => box('folioMain', ['private apply('], deps, { overview: null, page: 1, billStale: false, knownCards: [], lastCard: null, lastListAt: 0, selectedKey: null, afterBill: null, childOpen: 0, ...quiet, ...state });
  const first = screen({});
  first.apply(dto, { first: true });
  assert.equal(first.page, 2, 'trang 1 đã cân ⇒ mở ra là trang 2');
  first.page = 1;
  first.apply(dto, { silent: true, applyList: true });
  assert.equal(first.page, 1, 'người dùng đã bấm về trang 1 thì giữ');
  first.apply(dto, {});
  assert.equal(first.page, 1, 'nạp lại sau khi ghi cũng giữ trang');
});

// ───────────── (2) một số dư, một cách gọi ─────────────

test('ô số dư: còn nợ là số trơn, khách thừa viết «Thừa …», không bao giờ có dấu âm', () => {
  const t = say('reservation');
  assert.deepEqual([500_000, 0, -250_000, null].map((v) => list.owedText(v, t)), ['500.000', '0', 'Thừa 250.000', '—']);
  const f = say('folio');
  assert.deepEqual([500_000, 0, -250_000].map((v) => folio.owedCell(v, f)), ['500.000', '0', 'Thừa 250.000']);
  assert.equal(folio.balanceWords(-250_000, f), 'Thừa 250.000');
});

test('bảng bill và dải của Check-out, Huỷ phòng, thao tác nhiều phòng dùng owedText; không chỗ nào còn in số dư có dấu', () => {
  for (const [dir, file] of [['check-out', 'reservation-check-out-form'], ['cancel', 'reservation-cancel-form'], ['batch', 'reservation-batch-form']]) {
    const src = rsvRaw(dir, `${file}.component.ts`);
    assert.match(src, /\bowedText\(/, file);
    assert.doesNotMatch(src, /signedMoneyText/, file);
  }
  for (const [dir, file, call] of [
    ['checkout-condition', 'folio-checkout-condition', 'owed(bill.balance)'], ['pay-all', 'folio-pay-all-form', 'owed(row.balance)'], ['adjust-after', 'folio-adjust-after-form', 'owed(b.balanceAfter)'],
  ]) assert.ok(read('folio', dir, `${file}.component.html`).includes(`{{ ${call} }}`), file);
  assert.match(read('folio', 'folio.write-base.ts'), /balance: result \? this\.words\(result\.billBalance\) : '—'/, 'câu báo ghi xong viết bằng chữ');
});

test('dải đầu hộp đơn: nhãn theo chiều, số luôn dương', () => {
  const nothingPosted = (...a) => a.every((x) => !x);
  const band = (moneySummary, moneyFailed = false) => box('detail', ['get balanceShown(', 'get balanceLabelKey('], { totalView: list.totalView, nothingPosted }, { moneySummary, moneyFailed, money: (v) => (v === null ? '—' : `M${v}`) });
  const seen = (b) => [b.balanceLabelKey.split('.').pop(), b.balanceShown.text, b.balanceShown.cls];
  assert.deepEqual(seen(band({ balance: 700, paidNet: 100 })), ['label', 'M700', 'g-text--error']);
  assert.deepEqual(seen(band({ balance: -700, paidNet: 900 })), ['creditLabel', 'M700', 'g-text--warn'], 'khách thừa: nhãn «Khách thừa», số không dấu âm');
  assert.deepEqual(seen(band({ balance: 0, paidNet: 900 })), ['label', 'M0', 'g-text--success']);
  assert.deepEqual(seen(band({ balance: -700, paidNet: 900 }, true)), ['label', '—', ''], 'chưa đọc được tiền thì không khẳng định chiều');
  assert.match(rsvHtml('detail'), /class="rv-band__label">\{\{ balanceLabelKey \| translate \}\}/);
  const b = dict('reservation', 'vi').band.balance;
  assert.deepEqual([b.label, b.creditLabel], ['Còn nợ', 'Khách thừa']);
  const main = read('folio', 'main', 'folio-main.component.html');
  assert.match(main, /\(overview\.totalBalance < 0 \? 'folio\.band\.credit' : 'folio\.band\.balance'\) \| translate/);
  assert.match(main, /\{\{ amountOf\(overview\.totalBalance\) \}\}/);
  assert.deepEqual([700, -700, 0].map((v) => box('folioMain', ['amountOf('], { folioMoney: folio.folioMoney }, {}).amountOf(v)), ['700', '700', '0']);
  assert.match(read('folio', 'checkout-condition', 'folio-checkout-condition.component.html'), /'folio\.condition\.orderBalance' \| translate \}\}: <span[^>]*>\{\{ words\(dto\.orderBalance\) \}\}/, 'số dư cả đơn không có cột «Còn nợ» đứng trên ⇒ viết đủ chữ');
  assert.deepEqual([dict('folio', 'vi').band.balance, dict('folio', 'vi').band.credit], ['Còn nợ', 'Khách thừa']);
});

test('lưới phòng của đơn và bảng điều khiển phòng: khách thừa có chữ «Thừa», số không dấu âm', () => {
  const words = (balance) => box('detail', ['get panelFolioText(', 'private folioWords('], {}, { selected: { id: 1, folioBalance: balance }, rowViews: [], money: (v) => (v === null ? '—' : `M${v}`), translate: { instant: say('reservation') } }).panelFolioText;
  assert.deepEqual([900, -900, 0, null].map(words), ['còn nợ M900', 'thừa M900', 'đã cân', '—']);
  assert.equal(dict('reservation', 'vi').grid.credit, 'Thừa');
  const grid = rsvRaw('detail', 'reservation-grid-view.ts');
  assert.match(grid, /folioText: this\.money\(typeof folio === 'number' \? Math\.abs\(folio\) : folio\), folioWord: \(folio \?\? 0\) < 0 \? this\.translate\.instant\('reservation\.grid\.credit'\) : '',/);
  assert.match(rsvHtml('detail'), /@if \(row\.folioWord\) \{<span class="g-text--xs">\{\{ row\.folioWord \}\}&nbsp;<\/span>\}\{\{ row\.folioText \}\}/);
  const panel = rsvRaw('detail', 'reservation-room-panel.ts');
  assert.match(panel, /label: t\('reservation\.panel\.folioRow'\), isTranslate: false, value: this\.folioWords\(balance\)/);
  assert.match(panel, /t\('reservation\.panel\.folioOpen', \{ v: this\.folioWords\(balance\) \}\)/);
});

test('chữ hiển thị: mọi nhãn số dư của Đặt phòng là «Còn nợ»', () => {
  const vi = dict('reservation', 'vi');
  assert.deepEqual([vi.room.folio, vi.checkOut.balance, vi.checkOut.remaining, vi.batch.col.balance, vi.grid.colFolio, vi.grid.colDue, vi.folioBalance], Array(7).fill('Còn nợ'));
  for (const [key, text] of flat(vi)) assert.doesNotMatch(text, /Số dư Folio|còn dư|đang dư|số âm/i, key);
  assert.match(vi.today.due, /còn nợ/); assert.match(vi.today.credit, /khách thừa/); assert.match(vi.tx.due, /Còn nợ/); assert.match(vi.tx.over, /Khách thừa/);
});

test('Huỷ phòng: bước 2 nói đúng việc phải làm — thu khoản còn nợ hay hoàn khoản khách thừa', () => {
  const step = (left) => {
    const b = box('cancel', ['stepText('], { billTotal: () => left, blockingBills: () => [] }, { billsBlocking: true, feePosted: null, precheck: {}, money: (v) => `M${v}`, translate: { instant: say('reservation') } });
    return b.stepText('collect');
  };
  assert.deepEqual([200_000, -200_000, 0].map(step), ['Thu ở Folio — khách còn nợ M200000', 'Hoàn ở Folio — khách thừa M200000', 'Thu / hoàn chênh lệch ở Folio']);
});

test('ô số tiền: khách không còn nợ thì nói thẳng, không ghi «còn nợ (-300.000)»', () => {
  const key = (name, balance, extra = {}) => {
    const b = box(name, ['private amountRule('], { moneyValueOf: folio.moneyValueOf, isWholeMoney: folio.isWholeMoney, paymentCapIssue: folio.paymentCapIssue, compensationCap: folio.compensationCap },
      { balanceNow: balance, refundableNow: 0, money: (v) => `M${v}`, ...extra });
    return b.amountRule({ value: 400_000 })?.cap?.messageKey ?? null;
  };
  const owe = { kind: 3 };
  assert.deepEqual([-300_000, 0, 100_000, 400_000].map((v) => key('folioPayment', v, owe)), ['folio.err.noDebt', 'folio.err.noDebt', 'folio.err.receivableCap', null]);
  assert.deepEqual([-300_000, 0, 100_000, 400_000].map((v) => key('folioCompensation', v)), ['folio.err.noDebt', 'folio.err.noDebt', 'folio.err.compensationCap', null]);
  assert.equal(dict('folio', 'vi').err.noDebt, 'Khách không còn nợ ở bill này');
});

// ───────────── (3) nút thoát hộp ─────────────

test('nút thoát hộp Đặt phòng là «Đóng»; «Huỷ» chỉ còn ở hộp hỏi lại', () => {
  const files = readdirSync(RSV, { recursive: true }).map(String).filter((f) => f.endsWith('.html'));
  assert.ok(files.length > 20);
  for (const f of files) assert.doesNotMatch(rsvRaw(f), /'reservation\.cancel'/, `${f}: nút thoát hộp gọi là «Huỷ» dễ nhầm với huỷ đơn`);
  assert.equal(dict('reservation', 'vi').close, 'Đóng');
  assert.equal(dict('shift', 'vi').confirmClose, 'Xác nhận đóng ca', 'khác hẳn nút thoát «Đóng» đứng cạnh');
});

// ───────────── (4) giờ mở ca ─────────────

test('ngày hệ thống của ca chỉ ghi khi KHÁC ngày thật', () => {
  assert.equal(shift.otherSystemDay('2026-12-24T00:00:00', '2026-12-31T08:05:00'), '2026-12-24');
  assert.equal(shift.otherSystemDay('2026-12-31T00:00:00', '2026-12-31T08:05:00'), null);
  assert.equal(shift.otherSystemDay(null, '2026-12-31T08:05:00'), null);
  assert.equal(shift.otherSystemDay('2026-12-31', null), null);
});

// ───────────── (5) tạo đơn, xếp phòng ─────────────

test('loại không có phòng dùng được không lên bảng tạo đơn (nên không bị đếm vào cảnh báo thiếu giá), trừ khi đang chọn', () => {
  const stock = (roomTypeId, totalRooms, available) => ({ roomTypeId, totalRooms, available });
  const ids = (stocks, picked = []) => create.planStockRows(stocks, picked).map((r) => r.roomTypeId);
  const stocks = [stock(1, 0, 0), stock(2, 4, 0), stock(3, 5, 2), stock(4, 0, -1)];
  assert.deepEqual(ids(stocks), [3, 2], 'hết phòng vẫn hiện ở cuối; tổng 0 phòng thì không');
  assert.deepEqual(ids(stocks, [{ roomTypeId: 1, count: 0 }]), [3, 2], 'dòng chưa nhập số phòng không giữ lại');
  assert.deepEqual(ids(stocks, [{ roomTypeId: 1, count: 1 }]), [3, 1, 2], 'đang chọn thì còn để người dùng tự bỏ');
  assert.equal(create.planStockRows(stocks, [{ roomTypeId: 1, count: 1 }])[1].stock.totalRooms, 0, 'giữ tồn thật, không thành loại đã ngừng');
  assert.deepEqual(ids([{ roomTypeId: 9, available: 0 }]), [9], 'máy chủ cũ không trả tổng ⇒ vẫn hiện');
});

test('cột «Còn trống» rộng 6rem: chữ ngắn, tổng số ở chú thích', () => {
  const src = rsvRaw('create', 'reservation-create-form.component.html');
  for (const key of ['availableShort', 'availableNone', 'availableOver']) assert.match(src, new RegExp(`g-progress-block__value"[^\\n]*'reservation\\.create\\.${key}' \\| translate`), key);
  assert.doesNotMatch(src, /'reservation\.create\.availableOf'/, 'câu dài «n / tổng phòng» đè sang cột Giá');
  const c = dict('reservation', 'vi').create;
  assert.deepEqual([c.availableShort, c.availableNone, c.availableOver], ['{{n}} / {{total}}', 'Hết phòng', 'Vượt {{over}}']);
});

test('xếp phòng: chỉ ghi số phòng chọn được; đặt vượt mới thêm câu vượt', () => {
  const src = rsvRaw('assign', 'reservation-assign-form.component.ts');
  assert.match(src, /return this\.available !== null && this\.available < 0 \? `\$\{free\} · \$\{this\.translate\.instant\('reservation\.assign\.over', \{ n: -this\.available \}\)\}` : free;/);
  assert.equal(dict('reservation', 'vi').assign.stock, undefined, 'bỏ «Tồn của loại»');
});

test('bảng nhẹ là khối chứa của chú thích ẩn: thiếu thì hộp có bảng nằm sâu dưới vùng cuộn mọc thêm thanh cuộn ngoài', () => {
  assert.match(readFileSync(join(ROOT, 'src', 'styles.scss'), 'utf8'), /^g-simple-table \{ position: relative; \}$/m);
});

// ───────────── (6) không chữ nội bộ ─────────────

test('không còn «MAIN» và «Module» trong chữ người dùng đọc', () => {
  for (const [key, text] of flat(dict('reservation', 'vi'))) assert.doesNotMatch(text, /\bMain\b/i, key);
  for (const [key, text] of flat(dict('folio', 'vi'))) if (!key.startsWith('adjustPreview.')) assert.doesNotMatch(text, /\bMain\b/i, key);
  for (const [key, text] of flat(dict('night-audit', 'vi'))) assert.doesNotMatch(text.replace(/\{\{.*?\}\}/g, ''), /\bmodule\b|Không xác định/i, key);
  const src = read('folio', 'page-info', 'folio-page-info-form.component.ts');
  assert.match(src, /this\.data\.folioKey === 0 \? this\.translate\.instant\('folio\.card\.main'\) : this\.translate\.instant\('folio\.main\.folio', \{ code: this\.data\.folioLabel \}\)/);
  assert.equal(say('folio')('folio.pageInfo.title', { folio: 'Sổ quỹ chung', page: 1 }), 'Thông tin khách · Sổ quỹ chung · Trang 1');
});
