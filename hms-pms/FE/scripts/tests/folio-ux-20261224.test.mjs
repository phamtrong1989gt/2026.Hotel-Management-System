// =============================================================================
// folio-ux-20261224.test.mjs — hồi quy FE của đợt SỬA THEO REVIEW TRẢI NGHIỆM NGƯỜI DÙNG 2026-12-24 (cụm C: Folio). Dev chốt: «sửa theo danh sách review UX độc lập».
//   D1a hộp xác nhận ghi tiền hiện SỐ NGƯỜI GÕ (dương) + động từ theo loại · D1b xác nhận Chuyển có dòng «Từ nguồn → đích» · D1c «In phiếu» mở sẵn Folio + Trang đang xem
//   S1  Id nội bộ không lên chữ chính (Tính tiền phòng · Ghi theo số phòng · MAIN · cột Mã · câu vướng · chi tiết giao dịch · cột «Ghi chú») · S2 tỷ lệ kiểu Việt, bỏ «đồng»
//   S3  một con số một tên (Tiền DV · Tiền thanh toán · Còn nợ · Giảm giá) · S4 `[trackBy]` khoá ổn định · S11 khoá i18n thừa, «Tiền mặt (Tiền mặt)», chính tả Huỷ / Xoá.
//   Giới hạn nói thẳng: hàm thuần chạy thật; phần nối dây đọc chuỗi mã nguồn (KHÔNG dựng component / trình duyệt). Đột biến thử trên BẢN SAO: đặt `FOLIO_UX_DIR`.
//   Chạy: `node --test scripts/tests/folio-ux-20261224.test.mjs`.
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { readdirSync, statSync } from 'node:fs';
import { join } from 'node:path';
import { readFileSync } from './_component-source.mjs';
import { APP, ROOT, loadTs } from './_ts-loader.mjs';

const DIR = process.env.FOLIO_UX_DIR || join(APP, 'features', 'main', 'folio');
const STUBS = { '@core/utils/money.util': readFileSync(join(ROOT, '..', '..', '..', '0.Core', 'src', 'Core', 'FE', 'platform', 'core', 'utils', 'money.util.ts'), 'utf8') };
const code = (text) => text.replace(/<!--[\s\S]*?-->/g, '').replace(/\/\*[\s\S]*?\*\//g, '').replace(/^\s*\/\/.*$/gm, '').replace(/\s\/\/.*$/gm, '');
const raw = (...p) => readFileSync(join(DIR, ...p), 'utf8');
const src = (...p) => code(raw(...p));
const walk = (dir) => readdirSync(dir).flatMap((n) => (statSync(join(dir, n)).isDirectory() ? walk(join(dir, n)) : [join(dir, n)]));
const vi = () => JSON.parse(raw('i18n', 'vi.json')).folio;
const en = () => JSON.parse(raw('i18n', 'en.json')).folio;
const flat = (o, p = '') => Object.entries(o).flatMap(([k, v]) => (v && typeof v === 'object' ? flat(v, `${p}${k}.`) : [[`${p}${k}`, String(v)]]));

let u;
let d2;
let d3;
let sp;
let uid;
let tbl;
const cleanups = [];

before(async () => {
  const util = await loadTs(join(DIR, 'folio.util.ts'), { stubs: STUBS });
  const dot2 = await loadTs(join(DIR, 'folio.dot2.util.ts'), { stubs: STUBS });
  const dot3 = await loadTs(join(DIR, 'folio.dot3.util.ts'), { stubs: STUBS });
  const split = await loadTs(join(DIR, 'folio.split.util.ts'));
  const rowUid = await loadTs(join(DIR, 'folio.row-uid.util.ts'));
  const table = await loadTs(join(DIR, 'folio.table.util.ts'), { stubs: STUBS });
  u = util.mod; d2 = dot2.mod; d3 = dot3.mod; sp = split.mod; uid = rowUid.mod; tbl = table.mod;
  cleanups.push(util.cleanup, dot2.cleanup, dot3.cleanup, split.cleanup, rowUid.cleanup, table.cleanup);
});
after(() => cleanups.forEach((c) => c?.()));

const t = (map) => (key, params) => (map[key] ?? key).replace(/\{\{(\w+)\}\}/g, (_, k) => String(params?.[k] ?? ''));
const VI = t({ 'folio.card.main': 'Sổ quỹ chung', 'folio.card.room': 'P.{{room}}', 'folio.card.noRoom': 'Chưa gán phòng', 'folio.main.folio': 'Folio {{code}}', 'folio.ctx.page': 'Trang {{n}}' });

// ── D1a — số người gõ, động từ theo loại ───────────────────────────────────
test('D1a: hộp xác nhận ghi tiền hiện SỐ DƯƠNG người gõ (kể cả khi nhận nhầm số có dấu); trống ⇒ «—»', () => {
  assert.equal(u.typedAmountText(500000), '500.000');
  assert.equal(u.typedAmountText(-500000), '500.000', 'số có dấu chỉ ở sổ — câu hỏi luôn hiện số dương');
  assert.equal(u.typedAmountText(0), '0');
  assert.equal(u.typedAmountText(null), '—');
  assert.equal(u.typedAmountText(undefined), '—');
  assert.equal(u.typedAmountText(Number.NaN), '—');
});

test('D1a: động từ theo loại — Thu · Đặt cọc · Hoàn · Ghi công nợ (Thanh toán thay có khoá riêng); đủ ở vi + en', () => {
  for (const kind of [0, 1, 2, 3]) {
    const key = u.paymentVerbKey(kind);
    assert.equal(key, `folio.write.verb.payment.${kind}`);
    assert.ok(flat(vi()).some(([k]) => `folio.${k}` === key), `vi thiếu ${key}`);
    assert.ok(flat(en()).some(([k]) => `folio.${k}` === key), `en thiếu ${key}`);
  }
  const verbs = vi().write.verb;
  assert.deepEqual([verbs.payment[0], verbs.payment[1], verbs.payment[2], verbs.payment[3], verbs.onBehalf], ['Thu', 'Đặt cọc', 'Hoàn', 'Ghi công nợ', 'Thanh toán thay']);
  assert.match(vi().post.confirmPayLine, /^\{\{verb\}\} \{\{amount\}\} · \{\{method\}\} · ghi vào \{\{target\}\}, Trang \{\{page\}\}$/);
});

test('D1a (nối dây): hộp Thanh toán và Thanh toán thay xác nhận bằng `confirmPayment` với số GÕ — không truyền `signedAmount` / số âm vào câu hỏi', () => {
  const base = src('folio.write-base.ts');
  assert.match(base, /protected confirmPayment\(action: string, verb: string, amount: number \| string \| null,/);
  assert.match(base, /folio\.post\.confirmPayLine', \{ verb, amount: typeof amount === 'string' \? amount : typedAmountText\(amount\)/);
  const pay = src('payment', 'folio-payment-form.component.ts');
  const save = /private async save\(\): Promise<any> \{[\s\S]*?\n  \}/.exec(pay)?.[0] ?? '';
  assert.match(save, /await this\.confirmPayment\(action, this\.translate\.instant\(paymentVerbKey\(this\.kind\)\), amount, this\.selected\?\.name \?\? ''/);
  assert.equal(/signedAmount|confirmWrite/.test(save), false, 'câu xác nhận không dùng số có dấu');
  const onBehalf = src('on-behalf', 'folio-on-behalf-form.component.ts');
  const save2 = /private async save\(\): Promise<any> \{[\s\S]*?\n  \}/.exec(onBehalf)?.[0] ?? '';
  assert.match(save2, /await this\.confirmPayment\(action, this\.translate\.instant\('folio\.write\.verb\.onBehalf'\), amount, method,/);
  assert.equal(/folioMoney\(-amount\)|confirmWrite/.test(save2), false, 'Thanh toán thay không đảo dấu số hiện ở câu hỏi');
});

// ── D1b — «Từ nguồn → đích» ────────────────────────────────────────────────
test('D1b: dòng «Từ nguồn → đích» ghép tên Folio + Trang hai đầu; chuyển trang thì đích là chính Folio nguồn; trang chưa biết bỏ đoạn Trang', () => {
  const page = (n) => `Trang ${n}`;
  assert.deepEqual(d2.moveRouteParts('P.103 · Folio 10', 2, 'P.105 · Folio 12', 1, page), { from: 'P.103 · Folio 10 · Trang 2', to: 'P.105 · Folio 12 · Trang 1' });
  assert.deepEqual(d2.moveRouteParts('P.103 · Folio 10', 2, 'P.103 · Folio 10', 3, page), { from: 'P.103 · Folio 10 · Trang 2', to: 'P.103 · Folio 10 · Trang 3' });
  assert.deepEqual(d2.moveRouteParts('Sổ quỹ chung', null, 'P.105 · Folio 12', null, page), { from: 'Sổ quỹ chung', to: 'P.105 · Folio 12' });
  assert.equal(vi().move.route, 'Từ {{from}} → {{to}}');
});

test('D1b (nối dây): hộp xác nhận Chuyển có dòng route từ `sourceLabel` · `folioOptions` · `targetPage`; nhãn Folio nguồn là tên đọc được, không «MAIN»', () => {
  const move = src('move', 'folio-move-form.component.ts');
  assert.match(move, /message: \[this\.routeLine, this\.translate\.instant\('folio\.move\.confirmMessage'/);
  assert.match(move, /moveRouteParts\(this\.data\.sourceLabel, this\.plan\.page, picked, numOrNull\(this\.form\.get\('targetPage'\)!\.value\)/);
  assert.match(move, /this\.folioOptions\.find\(\(o\) => o\.id === numOrNull\(this\.form\.get\('targetFolioKey'\)!\.value\)\)/);
  const main = src('main', 'folio-main.component.ts');
  assert.match(main, /private cardLabel\(\): string \{\s*const c = this\.card;\s*return c \? this\.panelTitle\(c\) : this\.translate\.instant\('folio\.card\.main'\);/);
});

// ── D1c — «In phiếu» mở sẵn Folio + Trang ──────────────────────────────────
test('D1c: Folio + Trang đang xem làm lựa chọn sẵn; trang không có trong phiếu / HỦY ⇒ «Tất cả trang»; Folio không có ⇒ không chọn sẵn', () => {
  const folios = [{ folioKey: 0, pages: [1] }, { folioKey: 10, pages: [1, 2] }];
  assert.deepEqual(d2.receiptInitialChoice(folios, 10, 2), { folioKey: 10, page: 2 });
  assert.deepEqual(d2.receiptInitialChoice(folios, 10, 5), { folioKey: 10, page: d2.RECEIPT_ALL_PAGES }, 'trang không có giao dịch ⇒ tất cả trang');
  assert.deepEqual(d2.receiptInitialChoice(folios, 10, 100), { folioKey: 10, page: d2.RECEIPT_ALL_PAGES }, 'trang HỦY ⇒ tất cả trang');
  assert.deepEqual(d2.receiptInitialChoice(folios, 0, 1), { folioKey: 0, page: 1 }, 'sổ quỹ chung (khoá 0) cũng chọn sẵn được');
  assert.deepEqual(d2.receiptInitialChoice(folios, 99, 1), { folioKey: null, page: d2.RECEIPT_ALL_PAGES });
  assert.deepEqual(d2.receiptInitialChoice(folios, null, 1), { folioKey: null, page: d2.RECEIPT_ALL_PAGES });
  assert.deepEqual(d2.receiptInitialChoice([], 10, 1), { folioKey: null, page: d2.RECEIPT_ALL_PAGES });
});

test('D1c (nối dây): màn Folio truyền Folio + Trang đang xem; hộp phiếu chọn sẵn MỘT lần ngay sau khi nạp danh sách và nạp thân phiếu; đổi Folio của người dùng không bị đè', () => {
  const main = src('main', 'folio-main.component.ts');
  assert.match(main, /folioKey: this\.selectedKey, page: this\.page,\s*openPageInfo:/);
  const dialog = src('receipt', 'folio-receipt-dialog.component.ts');
  assert.match(dialog, /folioKey\?: number \| null;\s*page\?: number \| null;/);
  assert.match(dialog, /this\.listState = 'ready';\s*this\.preselect\(\);/);
  assert.match(dialog, /private preselect\(\): void \{\s*if \(this\.preselected\) return;\s*this\.preselected = true;\s*const choice = receiptInitialChoice\(this\.folios, this\.data\.folioKey, this\.data\.page\);\s*if \(choice\.folioKey === null\) return;/);
  assert.match(dialog, /this\.form\.get\('folioKey'\)!\.setValue\(choice\.folioKey, \{ emitEvent: false \}\);\s*this\.buildPageOptions\(\);\s*this\.form\.get\('page'\)!\.setValue\(choice\.page, \{ emitEvent: false \}\);\s*this\.loadBody\(\);/);
  assert.match(dialog, /private onFolioChanged\(\): void \{\s*this\.preselected = true;/);
});

// ── S1a — Tính tiền phòng · Ghi theo số phòng ─────────────────────────────
test('S1a: cột «Phòng» của bảng kết quả lô lấy số phòng theo phòng-đơn; cột «Folio» là «P.103 · Folio 10» / «Sổ quỹ chung» (không Id trần)', () => {
  const preview = {
    rows: [{ reservationRoomId: 10, roomCode: '103' }, { reservationRoomId: 11, roomCode: null }],
    selection: [{ reservationRoomId: 12, roomCode: '105' }, { reservationRoomId: 10, roomCode: '103' }],
  };
  const codes = d3.roomCodeIndex(preview);
  assert.deepEqual([...codes.entries()].sort(([a], [b]) => a - b), [[10, '103'], [11, null], [12, '105']]);
  const more = d3.roomCodeIndex({ rows: [{ reservationRoomId: 20, roomCode: '201' }], selection: [] }, codes);
  assert.equal(more, codes, 'ghi tiếp vào cùng bản đồ (giữ qua các trang)');
  assert.equal(codes.get(20), '201');
  assert.equal(d3.batchRoomText({ reservationRoomId: 12 }, codes), '105');
  assert.equal(d3.batchRoomText({ reservationRoomId: 11 }, codes), '—');
  assert.equal(d3.batchRoomText({ reservationRoomId: 999 }, codes), '—');
  assert.equal(d3.folioWhereText(null, codes, VI), 'Sổ quỹ chung');
  assert.equal(d3.folioWhereText(0, codes, VI), 'Sổ quỹ chung');
  assert.equal(d3.folioWhereText(10, codes, VI), 'P.103 · Folio 10');
  assert.equal(d3.folioWhereText(77, codes, VI), 'Folio 77', 'chưa biết số phòng của Folio ⇒ không đoán «chưa gán phòng»');
  assert.equal(d3.folioWhereText(11, codes, VI), 'Folio 11');
});

test('S1a (nối dây): hộp Tính tiền phòng và Ghi theo số phòng bỏ cột «Phòng-đơn» (Id); không còn chữ «MAIN»; khoá `roomOrder` đã xoá', () => {
  const rc = src('room-charge', 'folio-room-charge-dialog.component.ts');
  assert.equal(/roomOrder/.test(rc), false);
  assert.match(rc, /\{ key: 'roomCode', label: 'folio\.roomCharge\.col\.room', value: \(row\) => batchRoomText\(row, this\.roomCodes\) \}/);
  assert.match(rc, /\{ key: 'folio', label: 'folio\.roomCharge\.col\.folio', value: \(row\) => folioWhereText\(row\.folioReservationRoomId, this\.roomCodes,/);
  assert.match(rc, /this\.preview = dto;\s*roomCodeIndex\(dto, this\.roomCodes\);/);
  const br = src('service-by-room', 'folio-service-by-room-form.component.ts');
  assert.equal(/roomOrder|reservationRoomId', label/.test(br), false);
  assert.match(br, /\{ key: 'roomCode', label: 'folio\.byRoom\.col\.room', value: \(row\) => this\.roomCodeOf\(row\.reservationRoomId\) \}/);
  assert.equal(JSON.stringify(vi().roomCharge.col).includes('roomOrder'), false);
});

// ── S1b — «MAIN» và dòng gốc ───────────────────────────────────────────────
test('S1b (nối dây): không còn chữ «MAIN» trên màn thật của Folio (mã nguồn, trừ chú thích)', () => {
  for (const f of walk(DIR).filter((x) => /\.(ts|html)$/.test(x))) {
    const text = code(readFileSync(f, 'utf8'));
    assert.equal(/['"`]MAIN['"`]|MAIN ·| · MAIN/.test(text), false, `${f}: còn «MAIN» lên chữ chính`);
  }
  // Siết lại (review độc lập 2026-12-24, R4): quét chữ «MAIN» trong mã nguồn KHÔNG thấy nhãn «FOLIO MAIN - MAIN» / «FOLIO 10 - 103» do MÁY CHỦ dựng (nó đến lúc chạy, từ `label` / `folioLabel` của phiếu)
  // — nên cấm thẳng chỗ đọc hai trường đó ở hộp «In phiếu»; hành vi dựng tên nằm ở `folio-review-20261224-r2.test.mjs` (receiptFolioOptions).
  const receiptText = src('receipt', 'folio-receipt-dialog.component.ts') + src('receipt', 'folio-receipt-dialog.component.html');
  assert.equal(/\bf\.label\b|\bfolio\.label\b|body\.folioLabel/.test(receiptText), false, 'hộp In phiếu còn hiện nhãn «FOLIO … - …» của máy chủ');
  const adjust = src('adjust-after', 'folio-adjust-after-form.component.ts');
  assert.match(adjust, /this\.translate\.instant\('folio\.card\.main'\)\} · \$\{this\.translate\.instant\('folio\.ctx\.page', \{ n: b\.page \}\)/);
  const html = src('adjust-after', 'folio-adjust-after-form.component.html');
  assert.equal(/line\.rootId \}\}/.test(html), false, 'dòng gốc không còn «Id · Tên (số)»');
  assert.match(html, /\{\{ rootLabel\(line\.rootId\) \}\}/);
});

test('S1b: tên dòng gốc «Minibar · 12/12/2026 · 50.000» (dịch vụ · ngày · số tiền), không Id; Folio đích «P.105 · Folio 12» / «Sổ quỹ chung»', () => {
  assert.equal(u.txLabel({ serviceName: 'Minibar', dateSystem: '2026-12-12', total: 50000 }), 'Minibar · 12/12/2026 · 50.000');
  assert.equal(u.txLabel(null), '');
  assert.equal(u.folioTargetName({ folioKey: 0, code: 'MAIN', roomCode: null }, VI), 'Sổ quỹ chung');
  assert.equal(u.folioTargetName({ folioKey: 12, code: '12', roomCode: '105' }, VI), 'P.105 · Folio 12');
});

// ── S1c — Huỷ / Chuyển: không cột Mã, câu vướng có tên dòng ───────────────
test('S1c: bảng «giao dịch sẽ huỷ / chuyển» không còn cột Mã (Id); khoá theo dõi dòng là Id giao dịch', () => {
  const cols = tbl.folioTxColumns(() => 'Chưa gán');
  assert.deepEqual(cols.map((c) => c.key), ['serviceName', 'room', 'total', 'dateSystem']);
  assert.equal(tbl.trackTxId(0, { id: 48210 }), 48210);
  assert.equal(tbl.trackTxId(7, { id: 5 }), 5, 'không theo chỉ số');
});

test('S1c: «Giao dịch 48210:» của máy chủ đổi thành TÊN dòng; dòng lạ giữ nguyên; nhiều dòng nối «; » đổi từng dòng', () => {
  const rows = new Map([[48210, 'Minibar · 12/12/2026 · 50.000'], [48211, 'Giặt ủi · 12/12/2026 · 80.000']]);
  const labelOf = (id) => rows.get(id) ?? null;
  assert.equal(u.humanizeTxRefs('Giao dịch 48210: Khoản công nợ đã có phiếu thu phân bổ', labelOf), 'Minibar · 12/12/2026 · 50.000: Khoản công nợ đã có phiếu thu phân bổ');
  assert.equal(u.humanizeTxRefs('Giao dịch 48210: a; Giao dịch 48211: b', labelOf), 'Minibar · 12/12/2026 · 50.000: a; Giặt ủi · 12/12/2026 · 80.000: b');
  assert.equal(u.humanizeTxRefs('Giao dịch 999: lạ', labelOf), 'Giao dịch 999: lạ');
  assert.equal(u.humanizeTxRefs('Hoá đơn đã phát hành', labelOf), 'Hoá đơn đã phát hành');
  assert.equal(u.blockedRowsText([48210, 999, 48211], labelOf), 'Minibar · 12/12/2026 · 50.000; Giặt ủi · 12/12/2026 · 80.000');
  assert.equal(u.blockedRowsText([], labelOf), '');
});

test('S1c (nối dây): hộp Huỷ / Chuyển nêu dòng vướng bằng TÊN; hai mã công nợ có câu riêng ở vi + en; không còn khoá liệt kê Id', () => {
  const base = src('folio.write-base.ts');
  assert.match(base, /const text = blockedNote\(sent\.outcome\.code, sent\.outcome\.message \?\? '', this\.blockedIds, \(id\) => this\.txLabelOf\(id\), \(key, params\) => this\.translate\.instant\(key, params\)\) \|\| this\.translate\.instant\('folio\.saveFailed'\)/);
  for (const f of [['cancel', 'folio-cancel-form.component.ts'], ['move', 'folio-move-form.component.ts']]) {
    assert.match(src(...f), /protected override txLabelOf\(id: number\): string \| null \{[\s\S]*?return row \? txLabel\(row\) : null;/, f[0]);
  }
  for (const lang of [vi(), en()]) {
    assert.equal(lang.code.DEBT_NEGATIVE_AFTER_CANCEL, undefined, 'công nợ âm dùng câu máy chủ có số tiền (review R3a)');
    assert.match(lang.code.RECEIVABLE_ALLOCATED, /\{\{rows\}\}/);
    assert.equal(lang.cancel.blockedIds, undefined);
    assert.equal(lang.move.blockedIds, undefined);
  }
});

// ── S1d — Chi tiết giao dịch ───────────────────────────────────────────────
test('S1d: «Loại liên kết» là CHỮ theo EReferentType (0 huỷ · 1 đảo · 2 điều chỉnh · 3 thay thế · 4 chia); trống / lạ ⇒ ẩn', () => {
  assert.deepEqual([0, 1, 2, 3, 4].map((x) => u.referentTypeKey(x)), [0, 1, 2, 3, 4].map((x) => `folio.detail.referent.${x}`));
  for (const bad of [null, undefined, 5, -1, 1.5]) assert.equal(u.referentTypeKey(bad), null, String(bad));
  const names = vi().detail.referent;
  assert.deepEqual([names[0], names[1], names[2], names[3], names[4]], ['Giao dịch đã huỷ', 'Dòng đảo do huỷ', 'Dòng điều chỉnh', 'Dòng thay thế', 'Phiếu đã chia']);
  assert.equal(Object.keys(en().detail.referent).length, 5);
});

test('S1d: nút mở giao dịch liên kết nói rõ là dòng đảo / giao dịch gốc / dòng điều chỉnh theo loại liên kết của giao dịch đang xem', () => {
  assert.equal(u.relatedOpenKey(0), 'folio.detail.open.reversal');
  assert.equal(u.relatedOpenKey(1), 'folio.detail.open.original');
  assert.equal(u.relatedOpenKey(2), 'folio.detail.open.original');
  assert.equal(u.relatedOpenKey(null), 'folio.detail.open.adjustment');
  assert.equal(u.relatedOpenKey(undefined), 'folio.detail.open.adjustment');
  assert.equal(u.relatedOpenKey(3), 'folio.detail.open.related');
  assert.equal(u.relatedOpenKey(4), 'folio.detail.open.related');
  for (const k of ['reversal', 'original', 'adjustment', 'related', 'replaced']) {
    assert.match(vi().detail.open[k], /\{\{service\}\}/, `vi ${k} kèm tên dịch vụ`);
    assert.match(en().detail.open[k], /\{\{service\}\}/, `en ${k}`);
  }
});

test('S1d (nối dây): tiêu đề / «Quay lại» / nút mở dùng TÊN dịch vụ; dòng «Ca» (chỉ có Id) bỏ vì DTO chưa có tên ca', () => {
  const ts = src('detail', 'folio-transaction-detail.component.ts');
  assert.match(ts, /this\.translate\.instant\('folio\.detail\.titleNamed', \{ service: this\.tx\.serviceName \}\)/);
  assert.equal(/folio\.detail\.shift|value: d\.shiftId/.test(ts), false, 'không hiện «Ca: 17»');
  assert.equal(/\{ label: t\('folio\.detail\.referentType'\), value: d\.referentType \}/.test(ts), false, 'không hiện số 3 trần');
  assert.match(ts, /referentTypeKey\(d\.referentType\)/);
  assert.match(ts, /this\.trail\.push\(\{ id: this\.currentId, service: this\.tx\?\.serviceName \?\? '' \}\)/);
  const html = src('detail', 'folio-transaction-detail.component.html');
  assert.equal(/\{ id: backId \}|\{ id: id \}|\{ id: tx\.replacedById \}/.test(html), false, 'nút không truyền Id vào chữ');
  assert.match(html, /\{\{ backText \}\}/);
  assert.match(html, /\{\{ relatedText\(i\) \}\}/);
  assert.match(html, /\{\{ replacedText \}\}/);
  assert.equal(/\{\{id\}\}/.test(vi().detail.titleNamed + vi().detail.backToNamed + vi().detail.titleBare), false);
});

// ── S1e — cột «Ghi chú» ────────────────────────────────────────────────────
test('S1e: cột kết quả lô của hộp Tính tiền phòng / Ghi theo số phòng tên «Ghi chú», không «Mã và thông điệp»', () => {
  assert.equal(vi().batch.col.message, 'Ghi chú');
  assert.equal(en().batch.col.message, 'Note');
});

// ── S2 — tỷ lệ kiểu Việt, bỏ «đồng» ───────────────────────────────────────
test('S2: thuế suất / phí phục vụ qua bộ định dạng có sẵn («8,5%»); số tiền trong câu không còn «đồng» sau số', () => {
  assert.equal(u.folioRate(8.5), '8,5%');
  assert.equal(u.folioRate(5), '5%');
  const html = src('room-charge', 'folio-room-charge-dialog.component.html');
  assert.match(html, /'folio\.roomCharge\.rates' \| translate: \{ tax: rate\(preview\?\.taxRate\), fee: rate\(preview\?\.serviceRate\) \}/);
  assert.match(src('room-charge', 'folio-room-charge-dialog.component.ts'), /rate\(value: number \| null \| undefined\): string \{ return folioRate\(value \?\? 0\); \}/);
  assert.equal(vi().roomCharge.rates, 'Thuế suất {{tax}} · Phí phục vụ {{fee}}', 'dấu % do folioRate thêm, không viết cứng sau số');
  for (const [k, v] of flat(vi())) if (!k.startsWith('adjustPreview.')) assert.equal(/\{\{\w+\}\} đồng/.test(v), false, `«đồng» sau số ở ${k}`);
});

// ── S3 — một con số một tên ───────────────────────────────────────────────
test('S3: dải đầu Folio · danh sách chọn đơn · phiếu thanh toán dùng «Tiền DV» · «Tiền thanh toán» · «Còn nợ»; «CK» → «Giảm giá»', () => {
  const v = vi();
  assert.deepEqual([v.band.service, v.band.paid, v.band.balance], ['Tiền DV', 'Tiền thanh toán', 'Còn nợ']);
  assert.deepEqual([v.orderList.col.due, v.orderList.col.service, v.orderList.col.paid], ['Còn nợ', 'Tiền DV', 'Tiền thanh toán']);
  assert.deepEqual([v.receipt.serviceTotal, v.receipt.paidTotal, v.receipt.balance], ['Tiền DV', 'Tiền thanh toán', 'Còn nợ']);
  assert.equal(v.col.totalDiscount, 'Giảm giá');
  for (const [k, text] of flat(v)) {
    if (k.startsWith('adjustPreview.')) continue;   // bản mẫu của pt-ui, không thuộc màn thật
    assert.equal(/^(Đã thanh toán|Đã thu|Còn phải thu|Dư nợ của đơn|Tổng tiền dịch vụ|Tiền dịch vụ|CK)$/.test(text), false, `từ vựng cũ ở ${k}: ${text}`);
  }
});

// ── S4 — [trackBy] khoá ổn định ───────────────────────────────────────────
test('S4: khoá uid theo dòng — xoá dòng giữa / lọc lại mảng không đổi khoá của các dòng còn lại; dòng mới khoá mới; sửa trường không đổi khoá', () => {
  const a = { n: 1 }; const b = { n: 2 }; const c = { n: 3 };
  const [ua, ub, uc] = [a, b, c].map((r) => uid.rowUid(r));
  assert.equal(new Set([ua, ub, uc]).size, 3);
  const after = [a, c];
  assert.deepEqual(after.map((r, i) => uid.trackRowUid(i, r)), [ua, uc], 'xoá dòng giữa: c giữ khoá cũ dù chỉ số đổi từ 2 sang 1');
  b.n = 99; a.n = 7;
  assert.equal(uid.rowUid(a), ua);
  const d = { n: 4 };
  assert.ok(![ua, ub, uc].includes(uid.rowUid(d)));
  assert.equal(uid.rowUid(d), uid.rowUid(d));
});

test('S4: khoá nơi nhận của hộp Chia = (Folio · trang · phòng tính), không theo chỉ số', () => {
  const line = (folioKey, page, useRoomKey) => ({ folioKey, page, useRoomKey });
  assert.equal(sp.splitLineKey(line(10, 2)), '10|2|0');
  assert.equal(sp.splitLineKey(line(10, 2, 7)), '10|2|7');
  const lines = [line(10, 1), line(11, 1), line(12, 2)];
  assert.deepEqual(lines.map((l, i) => sp.trackSplitLine(i, l)), ['10|1|0', '11|1|0', '12|2|0']);
  assert.equal(sp.trackSplitLine(0, line(12, 2)), sp.trackSplitLine(5, line(12, 2)), 'cùng bill ⇒ cùng khoá dù chỉ số khác');
});

test('S4 (nối dây): năm bảng có ô nhập / công tắc dùng `[trackBy]`; xoá dòng theo chính dòng, không theo chỉ số', () => {
  const need = [
    ['adjust-after', 'folio-adjust-after-form.component.html', /<g-simple-table \[columns\]="lineColumns" \[rows\]="lines" \[trackBy\]="trackLine"/],
    ['service-by-room', 'folio-service-by-room-form.component.html', /<g-simple-table \[columns\]="inputColumns" \[rows\]="rows" \[trackBy\]="trackRow"/],
    ['room-charge', 'folio-room-charge-dialog.component.html', /<g-simple-table \[columns\]="previewColumns" \[rows\]="preview!\.rows" \[trackBy\]="trackRoom"/],
    ['split', 'folio-split-form.component.html', /<g-simple-table \[columns\]="columns" \[rows\]="lines" \[trackBy\]="trackLine"/],
    ['cancel', 'folio-cancel-form.component.html', /<g-simple-table \[columns\]="columns" \[rows\]="data\.rows" \[trackBy\]="trackRow"/],
    ['move', 'folio-move-form.component.html', /<g-simple-table \[columns\]="columns" \[rows\]="plan\.rows" \[trackBy\]="trackRow"/],
  ];
  for (const [dir, file, re] of need) assert.match(src(dir, file), re, `${dir}: thiếu [trackBy]`);
  assert.match(src('room-charge', 'folio-room-charge-dialog.component.ts'), /readonly trackRoom = \(_index: number, row: FolioRoomChargeRowDTO\): number => row\.reservationRoomId;/);
  const byRoom = src('service-by-room', 'folio-service-by-room-form.component.ts');
  assert.match(byRoom, /removeRow\(row: ServiceByRoomRow\): void \{\s*this\.rows = this\.rows\.filter\(\(r\) => r !== row\);/);
  assert.match(byRoom, /previewRow\(row: ServiceByRoomRow\) \{\s*const index = this\.rows\.indexOf\(row\);/);
  const byRoomHtml = src('service-by-room', 'folio-service-by-room-form.component.html');
  assert.match(byRoomHtml, /previewRow\(row\)/);
  assert.match(byRoomHtml, /removeRow\(row\)/);
  assert.equal(/removeRow\(i\)|previewRow\(i\)/.test(byRoomHtml), false);
  const adjust = src('adjust-after', 'folio-adjust-after-form.component.ts');
  assert.match(adjust, /removeLine\(line: FolioAdjustLinePayload\): void \{ this\.lines = this\.lines\.filter\(\(l\) => l !== line\); \}/);
  assert.equal(/removeLine\(i\)/.test(src('adjust-after', 'folio-adjust-after-form.component.html')), false);
  assert.match(adjust, /this\.previewLines = \[\.\.\.this\.lines\];/, 'số tính ra đi theo dòng, không lệch khi xoá dòng');
});

// ── S11 — dọn khoá thừa, tên phương thức, chính tả ─────────────────────────
test('S11: tên phương thức tiền mặt chỉ gắn «(Tiền mặt)» khi tên chưa chứa chữ đó', () => {
  assert.equal(u.methodLabel('Tiền mặt', true, 'Tiền mặt'), 'Tiền mặt');
  assert.equal(u.methodLabel('TIỀN MẶT VND', true, 'Tiền mặt'), 'TIỀN MẶT VND', 'không phân biệt hoa thường');
  assert.equal(u.methodLabel('Quỹ ngăn kéo', true, 'Tiền mặt'), 'Quỹ ngăn kéo (Tiền mặt)');
  assert.equal(u.methodLabel('Chuyển khoản', false, 'Tiền mặt'), 'Chuyển khoản');
  const pay = src('payment', 'folio-payment-form.component.ts');
  const onBehalf = src('on-behalf', 'folio-on-behalf-form.component.ts');
  for (const text of [pay, onBehalf]) {
    assert.match(text, /name: methodLabel\(s\.name, s\.isCash, this\.translate\.instant\('folio\.post\.payment\.cash'\)\)/);
    assert.equal(/\(\$\{this\.translate\.instant\('folio\.post\.payment\.cash'\)\}\)/.test(text), false);
  }
});

test('S11: khoá i18n còn sót của «Điều chỉnh một phần» đã xoá ở vi + en; mã AMOUNT_ZERO không còn ở FE', () => {
  const gone = ['mode', 'main.adjMore', 'main.adjLess', 'detail.calc.adjusted', 'detail.calc.remaining', 'detail.calc.how.adjusted', 'detail.calc.how.remaining', 'detail.adjustedTotal', 'detail.finalTotal', 'detail.pendingHint',
    'detail.titleIn', 'txTable', 'err.adjustQuantity', 'code.AMOUNT_ZERO', 'move.folioLabel', 'roomCharge.col.roomOrder'];
  const has = (o, path) => path.split('.').reduce((a, k) => (a == null ? a : a[k]), o) !== undefined;
  for (const lang of [vi(), en()]) for (const p of gone) assert.equal(has(lang, p), false, `còn khoá ${p}`);
  const everything = walk(DIR).filter((x) => /\.(ts|html)$/.test(x)).map((x) => code(readFileSync(x, 'utf8'))).join('\n');
  for (const word of ["'folio.mode'", 'adjMore', 'adjLess', 'adjustedTotal', 'finalTotal', 'pendingHint', 'txTable', 'adjustQuantity', 'AMOUNT_ZERO', 'folio.move.folioLabel', 'AmountZero']) {
    assert.equal(everything.includes(word), false, `mã nguồn còn dùng ${word}`);
  }
});

test('S11: chính tả hiển thị Huỷ / Xoá / HUỶ trong i18n (vi) — không còn «Hủy», «Xóa», «HỦY»', () => {
  for (const [k, text] of flat(vi())) assert.equal(/[Hh][ủỦ][yY]|HỦY|[Xx][óÓ]a|XÓA/.test(text), false, `${k}: ${text}`);
});

test('i18n vi / en của Folio cùng bộ khoá (kể cả khoá mới của đợt này)', () => {
  const a = flat(vi()).map(([k]) => k).sort();
  const b = flat(en()).map(([k]) => k).sort();
  assert.deepEqual(a.filter((k) => !b.includes(k)), [], 'có ở vi, thiếu ở en');
  assert.deepEqual(b.filter((k) => !a.includes(k)), [], 'có ở en, thiếu ở vi');
});
