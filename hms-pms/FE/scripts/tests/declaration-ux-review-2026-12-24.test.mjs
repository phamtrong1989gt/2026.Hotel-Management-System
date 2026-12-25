// =============================================================================
// declaration-ux-review-2026-12-24.test.mjs — canh các sửa theo danh sách review UX độc lập (dev chốt 2026-12-24) cho module Khai báo lưu trú (declaration, #37).
//   HÀM THUẦN: bộ lọc «Danh sách giao công an» đã đổi mà chưa bấm Xem ⇒ `stale` theo TỪNG trường (S8) · thứ tự lý do khoá Xuất / In (đang chạy → chưa Xem → đã đổi → rỗng → quá nhiều) ·
//   dòng «Hồ sơ bị loại» ở hộp Kết quả xuất: tên (máy chủ → lưới → «—»), mã đặt phòng, lý do ĐỌC ĐƯỢC, không bao giờ mã thô (S1e) · nhãn của lưới theo Id (S1e).
//   NỐI DÂY (đọc mã, bỏ chú thích): hộp giao công an dùng `stale` để khoá Xuất / In + dòng nhắc «Bộ lọc đã đổi — bấm Xem để cập nhật», không còn toast «Đang tạo tệp…» (S8) · hộp Kết quả xuất
//   không còn cột Mã hồ sơ / không in reasonCode (S1e) · hộp xác nhận xuất: «Định dạng file», dòng «Khoảng ngày đến» chỉ khi có khoảng (S1g) · ô «File» của lô «dd/MM HH:mm» (S2) ·
//   ngày giờ / tiền ở hộp chi tiết dùng kiểu có sẵn (S2) · mọi g-simple-table `dense` + `[trackBy]` (S4) · chỗ cố định cho dải cảnh báo (S6) · chữ Huỷ / Xoá (S11) · vi / en cùng khoá.
// ĐỢT SỬA SAU REVIEW ĐỘC LẬP (dev «sửa theo mặc định» 2026-12-24): R7 dải «N phòng chưa có hồ sơ» chỉ giữ chỗ tới khi thẻ đếm về · R12-E đủ câu cho mọi mã lý do BE trả (test ĐỌC `DeclarationService*.cs` + `DeclarationRules.cs`).
// Giới hạn nói thẳng: KHÔNG dựng component / gọi BE / xem trình duyệt. Đột biến thử trên BẢN SAO: đặt `DECLARATION_FE_DIR` (thư mục bản sao của module).
// Chạy: `node --test scripts/tests/declaration-ux-review-2026-12-24.test.mjs`.
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { existsSync, readFileSync, readdirSync, statSync } from 'node:fs';
import { join } from 'node:path';
import { APP, ROOT, loadTs } from './_ts-loader.mjs';

const DIR = process.env.DECLARATION_FE_DIR || join(APP, 'features', 'main', 'declaration');
const raw = (...p) => readFileSync(join(...p), 'utf8');
/** Mã không kể chú thích (chú thích có thể nhắc đúng chuỗi cần cấm). */
const code = (text) => text.replace(/<!--[\s\S]*?-->/g, '').replace(/\/\*[\s\S]*?\*\//g, '').replace(/^\s*\/\/.*$/gm, '').replace(/\s\/\/.*$/gm, '');
const read = (...p) => code(raw(...p));
const walk = (dir, out = []) => {
  for (const f of readdirSync(dir)) {
    const p = join(dir, f);
    if (statSync(p).isDirectory()) walk(p, out); else out.push(p);
  }
  return out;
};
const leaves = (node, prefix = '') => Object.entries(node).flatMap(([k, v]) => (typeof v === 'object' ? leaves(v, `${prefix}${k}.`) : [`${prefix}${k}`]));

let u;
const cleanups = [];
before(async () => {
  const util = await loadTs(join(DIR, 'declaration.util.ts'));
  u = util.mod;
  cleanups.push(util.cleanup);
});
after(() => cleanups.forEach((c) => c && c()));

const applied = { range: { from: '2026-12-01', to: '2026-12-10' }, nationalityKind: 1, declarationState: 2, roomCode: '305' };
const same = { from: '2026-12-01', to: '2026-12-10', nationalityKind: 1, declarationState: 2, roomCode: '305' };

// ───────────────────────────── S8 — bộ lọc đã đổi chưa Xem lại ─────────────────────────────

test('S8 — guestListFilterStale: chưa Xem ⇒ false; giống bộ đã Xem ⇒ false; đổi BẤT KỲ trường nào ⇒ true', () => {
  assert.equal(u.guestListFilterStale(null, same), false, 'chưa Xem lần nào: đã có lý do «chưa Xem»');
  assert.equal(u.guestListFilterStale(applied, same), false);
  assert.equal(u.guestListFilterStale(applied, { ...same, from: '2026-12-02' }), true, 'Từ ngày');
  assert.equal(u.guestListFilterStale(applied, { ...same, to: '2026-12-11' }), true, 'Đến ngày');
  assert.equal(u.guestListFilterStale(applied, { ...same, nationalityKind: 2 }), true, 'Quốc tịch');
  assert.equal(u.guestListFilterStale(applied, { ...same, declarationState: null }), true, 'Trạng thái');
  assert.equal(u.guestListFilterStale(applied, { ...same, roomCode: '306' }), true, 'Số phòng');
  assert.equal(u.guestListFilterStale(applied, { ...same, from: null }), true, 'xoá ngày ⇒ lệch');
});

test('S8 — số phòng: chỉ khác khoảng trắng / rỗng ↔ null thì KHÔNG coi là đã đổi', () => {
  assert.equal(u.guestListFilterStale(applied, { ...same, roomCode: ' 305 ' }), false);
  const noRoom = { ...applied, roomCode: null, declarationState: null };
  assert.equal(u.guestListFilterStale(noRoom, { ...same, roomCode: '', declarationState: null }), false);
  assert.equal(u.guestListFilterStale(noRoom, { ...same, roomCode: null, declarationState: null }), false);
});

test('S8 — guestListOutputBlock: đang chạy → chưa Xem → đã đổi → rỗng → quá nhiều; dùng được ⇒ null', () => {
  assert.equal(u.guestListOutputBlock(true, 10, true, true), 'running');
  assert.equal(u.guestListOutputBlock(false, 10, false, true), 'notViewed', 'chưa Xem thắng «đã đổi»');
  assert.equal(u.guestListOutputBlock(true, 10, false, true), 'stale');
  assert.equal(u.guestListOutputBlock(true, 0, false, true), 'stale', 'đã đổi thắng «không có dòng» (kết quả cũ chưa đáng tin)');
  assert.equal(u.guestListOutputBlock(true, 0, false, false), 'empty');
  assert.equal(u.guestListOutputBlock(true, 5001, false, false), 'tooMany');
  assert.equal(u.guestListOutputBlock(true, 10, false, false), null);
  assert.equal(u.guestListOutputBlock(true, 10, false), null, 'bỏ tham số stale ⇒ như false');
});

test('S8 — hộp giao công an: `stale` chỉ tính khi đã Xem; Xuất / In bị khoá; có dòng nhắc; KHÔNG còn toast «Đang tạo tệp…»', () => {
  const ts = read(DIR, 'parts', 'declaration-police-box.component.ts');
  const html = raw(DIR, 'parts', 'declaration-police-box.component.html');
  assert.match(ts, /get stale\(\): boolean \{\s*return this\.viewed && guestListFilterStale\(this\.applied,/, 'stale = đã Xem && lệch bộ lọc đã Xem');
  assert.match(ts, /guestListOutputBlock\(this\.viewed && !this\.errorNote, this\.total, this\.running, this\.stale\)/, 'lý do khoá Xuất / In phải nhận stale');
  for (const field of ['from', 'to', 'nationalityKind', 'declarationState', 'roomCode']) {
    assert.match(ts, new RegExp(`guestListFilterStale\\(this\\.applied, \\{[^}]*\\b${field}: this\\.${field}\\b`), `stale phải so trường ${field}`);
  }
  assert.match(ts, /async exportGuestList\(\)[\s\S]*?if \(this\.outputBlock \|\| !this\.applied/, 'Xuất Excel kiểm outputBlock (gồm stale) ngay đầu hàm');
  assert.match(ts, /async printGuestList\(\)[\s\S]*?if \(this\.outputBlock \|\| !this\.applied/, 'In kiểm outputBlock (gồm stale) ngay đầu hàm');
  assert.doesNotMatch(ts, /guest\.exporting/, 'bỏ toast «Đang tạo tệp…»: nút đã có [loading]');
  assert.match(html, /@if \(stale\)\s*\{\s*<p[^>]*role="status"[^>]*>\{\{ 'declaration\.guest\.filterChanged' \| translate \}\}/, 'dòng nhắc «Bộ lọc đã đổi — bấm Xem để cập nhật»');
  assert.match(html, /\[disabled\]="[^"]*outputBlock[^"]*"/, 'nút Xuất / In khoá theo outputBlock');
});

// ───────────────────────────── S1e — Hồ sơ bị loại ─────────────────────────────

test('S1e — exclusionReasonKey: mã đã biết ⇒ khoá riêng; mã lạ / rỗng ⇒ «other»; không bao giờ trả mã thô', () => {
  for (const c of ['ERR-STATE', 'CONTENT_CHANGED', 'RETRY_NOT_ALLOWED', 'REDECLARE_NOT_ALLOWED', 'NOT_FOUND', 'MISSING', 'ERR-BUSY', 'BATCH_FAILED', 'READ_FAILED', 'NOT_ELIGIBLE', 'FAILED']) {
    assert.equal(u.exclusionReasonKey(c), `declaration.result.reasons.${c}`);
  }
  assert.equal(u.exclusionReasonKey('SOMETHING_NEW'), 'declaration.result.reasons.other');
  assert.equal(u.exclusionReasonKey(null), 'declaration.result.reasons.other');
  assert.equal(u.exclusionReasonKey(''), 'declaration.result.reasons.other');
});

test('R12-E — MỌI mã lý do máy chủ trả (BE `Rejected(id, "<MÃ>", …)` + `DeclarationRules.CodeBusy`) có câu đọc được ở vi + en; không câu mồ côi', () => {
  const be = join(ROOT, '..', 'BE', 'Modules', 'App.Modules.PMS', 'Application');
  const files = readdirSync(be).filter((f) => /^DeclarationService.*\.cs$/.test(f)).map((f) => join(be, f));
  assert.ok(files.length > 0, 'tìm thấy DeclarationService*.cs của BE');
  const sent = new Set();
  for (const f of files) for (const m of readFileSync(f, 'utf8').matchAll(/Rejected\([^,()]+,\s*"([A-Z][A-Z_\-]+)"/g)) sent.add(m[1]);
  const rules = join(be, 'DeclarationRules.cs');
  assert.ok(existsSync(rules), 'có DeclarationRules.cs');
  const busy = /CodeBusy\s*=\s*"([^"]+)"/.exec(readFileSync(rules, 'utf8'));
  assert.ok(busy, 'đọc được mã bận');
  sent.add(busy[1]);
  for (const c of ['BATCH_FAILED', 'READ_FAILED', 'NOT_ELIGIBLE', 'FAILED', 'ERR-BUSY']) assert.ok(sent.has(c), `BE vẫn trả mã ${c} (nếu mất thì bỏ câu)`);
  for (const lang of ['vi', 'en']) {
    const reasons = JSON.parse(raw(DIR, 'i18n', `${lang}.json`)).declaration.result.reasons;
    for (const c of sent) {
      assert.equal(u.exclusionReasonKey(c), `declaration.result.reasons.${c}`, `${c}: khoá riêng, không rơi về «other»`);
      assert.ok(typeof reasons[c] === 'string' && reasons[c].trim().length > 8, `${lang}: thiếu câu cho mã ${c}`);
      assert.doesNotMatch(reasons[c], /[A-Z]{3,}_[A-Z]|ERR-/, `${lang}: câu của ${c} không in mã thô`);
    }
    for (const k of Object.keys(reasons)) if (k !== 'other') assert.ok(sent.has(k) || ['ERR-STATE', 'CONTENT_CHANGED', 'RETRY_NOT_ALLOWED', 'REDECLARE_NOT_ALLOWED', 'NOT_FOUND', 'MISSING'].includes(k), `${lang}: câu mồ côi ${k}`);
  }
});

test('S1e — exportLabelsOf: họ tên và mã đặt phòng theo Id hồ sơ, bỏ ô trống', () => {
  const l = u.exportLabelsOf([{ id: 1, fullName: 'Nguyễn Văn A', bookingReference: 'BK-1' }, { id: 2, fullName: null, bookingReference: '' }, { id: 3, fullName: 'Lê B' }]);
  assert.deepEqual(l.names, { 1: 'Nguyễn Văn A', 3: 'Lê B' });
  assert.deepEqual(l.bookingReferences, { 1: 'BK-1' });
});

test('S1e — excludedExportRows: tên = máy chủ → lưới → «—»; lý do = câu của máy chủ (bỏ mã đầu câu) → chữ theo mã; không mã thô', () => {
  const reasonText = (code) => `chữ:${code}`;
  const rows = [
    { id: 1, ok: false, fullName: 'Tên máy chủ', message: 'Hồ sơ không còn ở trạng thái xuất được.', reasonCode: 'ERR-STATE' },
    { id: 2, ok: false, message: null, reasonCode: 'NOT_FOUND' },
    { id: 3, ok: false, message: null, reasonCode: 'MISSING' },
    { id: 4, ok: false, fullName: 'D', message: 'CONTENT_CHANGED: Nội dung đã đổi sau khi xuất.', reasonCode: 'CONTENT_CHANGED' },
  ];
  const out = u.excludedExportRows(rows, { names: { 2: 'Tên lưới' }, bookingReferences: { 1: 'BK-9' } }, reasonText);
  assert.equal(out[0].name, 'Tên máy chủ');
  assert.equal(out[1].name, 'Tên lưới', 'máy chủ không trả tên ⇒ lấy ở lưới');
  assert.equal(out[2].name, '—', 'không có ở đâu ⇒ «—», không bao giờ Id');
  assert.equal(out[0].bookingReference, 'BK-9');
  assert.equal(out[1].bookingReference, '—');
  assert.equal(out[0].message, 'Hồ sơ không còn ở trạng thái xuất được.', 'câu của máy chủ');
  assert.equal(out[3].message, 'Nội dung đã đổi sau khi xuất.', 'bỏ mã gợi ý đầu câu «MÃ: câu»');
  assert.equal(out[1].message, 'chữ:NOT_FOUND', 'không có câu ⇒ chữ theo mã');
  for (const r of out) assert.doesNotMatch(r.message, /^[A-Z][A-Z0-9_-]{2,}:\s/, 'không có mã thô đầu câu');
});

test('S1e — hộp Kết quả xuất: không cột Mã hồ sơ (id), không in reasonCode, cột Mã đặt phòng chỉ khi có dòng mang mã, khoá dòng là Id', () => {
  const ts = read(DIR, 'export-result', 'declaration-export-result.component.ts');
  const html = raw(DIR, 'export-result', 'declaration-export-result.component.html');
  const excludedCols = /const EXCLUDED_COLUMNS[\s\S]*?\];/.exec(ts)?.[0] ?? '';
  assert.ok(excludedCols, 'có EXCLUDED_COLUMNS');
  assert.doesNotMatch(excludedCols, /key: 'id'/, 'bỏ cột mã hồ sơ (dev 2026-12-24)');
  assert.doesNotMatch(excludedCols, /reasonCode/, 'không hiện mã lý do thô');
  assert.match(excludedCols, /key: 'name'/);
  assert.match(excludedCols, /key: 'bookingReference'/);
  assert.match(excludedCols, /key: 'message'/);
  assert.match(ts, /this\.excluded\.some\(\(r\) => r\.bookingReference !== '—'\) \? EXCLUDED_COLUMNS : EXCLUDED_COLUMNS\.filter\(\(c\) => c\.key !== 'bookingReference'\)/, 'cột Mã đặt phòng chỉ khi có dòng mang mã');
  assert.match(ts, /trackExcluded = \(_index: number, row: ExcludedExportRow\): number => row\.id/);
  assert.match(html, /<g-simple-table [^>]*\[trackBy\]="trackExcluded"[^>]*\bdense\b/);
  assert.doesNotMatch(html, /reasonCode/);
});

test('S1e — màn chính truyền họ tên / mã đặt phòng của dòng lưới vào hộp Kết quả xuất (chọn tay: dòng đã chọn; xuất tất cả: lưới đang hiện)', () => {
  const ts = read(DIR, 'declaration.component.ts');
  assert.match(ts, /exportLabelsOf\(selectAll \? this\.listData : this\.selection\.selected\)/);
  assert.match(ts, /\{ \.\.\.result, \.\.\.labels \} satisfies DeclarationExportResultData/);
});

test('S1e — hộp Kết quả xử lý (M11) cũng bỏ cột Mã hồ sơ, tên lấy ở lưới', () => {
  const ts = read(DIR, 'process-result', 'declaration-process-result.component.ts');
  const html = raw(DIR, 'process-result', 'declaration-process-result.component.html');
  const cols = /const COLUMNS[\s\S]*?\];/.exec(ts)?.[0] ?? ts;
  assert.doesNotMatch(cols, /key: 'id'/);
  assert.match(cols, /key: 'name'/);
  assert.match(html, /\[trackBy\]="trackRow"[^>]*\bdense\b|\bdense\b[^>]*\[trackBy\]="trackRow"/);
  const rows = u.processResultRows([{ id: 5, ok: true, message: null }, { id: 4, ok: false, message: 'MISSING: Thiếu ngày sinh' }], {});
  assert.equal(rows[0].id, 4, 'dòng bị loại lên đầu');
  assert.equal(rows[0].name, '—', 'không có tên ⇒ «—», không Id');
  assert.equal(rows[0].message, 'Thiếu ngày sinh', 'bỏ mã gợi ý đầu câu');
});

// ───────────────────────────── S1g — hộp xác nhận xuất ─────────────────────────────

test('S1g — hộp xác nhận xuất: dòng «Khoảng ngày đến» chỉ khi có khoảng (không in «—»), nhãn rộng đủ', () => {
  const ts = raw(DIR, 'export-confirm', 'declaration-export-confirm.component.ts');
  const html = raw(DIR, 'export-confirm', 'declaration-export-confirm.component.html');
  assert.match(code(ts), /\.\.\.\(range \? \[row\('range', range\)\] : \[\]\)/, 'dòng khoảng ngày chỉ khi range có giá trị');
  assert.doesNotMatch(code(ts), /row\('range', range \|\| '—'\)|range \?\? '—'/, 'không đệm «—» cho khoảng ngày');
  assert.match(html, /<ct-info [^>]*labelWidth="120px"/);
  const vi = JSON.parse(raw(DIR, 'i18n', 'vi.json'));
  assert.equal(vi.declaration.exportConfirm.format, 'Định dạng file');
});

// ───────────────────────────── S2 — ngày giờ / tiền ─────────────────────────────

test('S2 — cột «File» của lô: dd/MM HH:mm (file giữ nhiều giờ nên có thể sang ngày khác)', () => {
  const ts = read(DIR, 'parts', 'declaration-batches-box.component.ts');
  assert.match(ts, /import \{[^}]*\bformatDateTime\b[^}]*\} from '@core\/utils\/date\.util'/);
  assert.match(ts, /formatDateTime\(row\.fileExpiresAt, 'dd\/MM HH:mm'\)/);
  assert.match(ts, /formatDateTime\(row\.fileDeletedAt, 'dd\/MM HH:mm'\)/);
  assert.doesNotMatch(ts, /formatHm\(row\.file/, 'không còn chỉ giờ phút (mất ngày)');
});

// ───────────────────────────── S4 / S6 ─────────────────────────────

test('S4 — mọi g-simple-table của module trong hộp / màn: `dense` và `[trackBy]` (đọc cả thẻ nhiều dòng)', () => {
  const files = walk(DIR).filter((f) => f.endsWith('.html'));
  const tags = [];
  for (const f of files) {
    const text = raw(f).replace(/<!--[\s\S]*?-->/g, '');
    for (const m of text.matchAll(/<g-simple-table\b[\s\S]*?>/g)) tags.push({ f, tag: m[0] });
  }
  assert.ok(tags.length >= 4, `phải thấy các bảng (thấy ${tags.length})`);
  for (const { f, tag } of tags) {
    assert.match(tag, /\bdense\b/, `${f}: thiếu dense — ${tag.slice(0, 120)}`);
    assert.match(tag, /\[trackBy\]=/, `${f}: thiếu [trackBy] — ${tag.slice(0, 120)}`);
  }
});

test('S6 / R7 — dải cảnh báo: GIỮ CHỖ chỉ tới khi thẻ đếm về (không đẩy lưới xuống khi hiện); về rồi không có cảnh báo thì thu lại, không chiếm chỗ thường trực', () => {
  const html = raw(DIR, 'declaration.component.html');
  const scss = raw(DIR, 'declaration.component.scss');
  const ts = read(DIR, 'declaration.component.ts');
  assert.match(html, /@if \(roomsWithoutRecord > 0\) \{\s*<div class="dcs__warn">\s*<app-dcs-notice[\s\S]*?\} @else if \(holdWarnSlot\) \{\s*<div class="dcs__warn dcs__warn--hold" aria-hidden="true"><\/div>/);
  assert.match(scss, /\.dcs__warn--hold\s*\{[^}]*min-block-size:/, 'chỉ chỗ giữ có chiều cao tối thiểu');
  assert.doesNotMatch(scss, /\.dcs__warn\s*\{[^}]*min-block-size/, 'dòng thật không giữ chỗ thường trực');
  assert.match(ts, /countsSettled = false;/);
  assert.match(ts, /get holdWarnSlot\(\): boolean \{ return !this\.countsSettled && this\.hasRole\(this\.roleKey\['Index'\]\); \}/, 'không có quyền xem lưới ⇒ không có lượt nạp thẻ đếm ⇒ không giữ chỗ');
  assert.match(ts, /this\.countsError = !ok;\s*this\.countsSettled = true;/, 'thẻ đếm về (kể cả báo lỗi) ⇒ hết giữ chỗ');
  assert.match(ts, /error: \(\) => \{ this\.countsError = true; this\.countsSettled = true;/, 'lỗi mạng ⇒ hết giữ chỗ');
  assert.match(ts, /this\.counts = null;\s*this\.countsSettled = false;/, 'đổi khách sạn ⇒ giữ chỗ lại tới khi thẻ mới về');
});

// ───────────────────────────── S11 / i18n ─────────────────────────────

test('S11 — chữ hiển thị: «Huỷ» / «Xoá», không còn «Hủy» / «Xóa» ở hai ngôn ngữ của module; «Bộ chuyển đổi» đổi thành «Định dạng file»', () => {
  const vi = JSON.parse(raw(DIR, 'i18n', 'vi.json'));
  const text = JSON.stringify(vi);
  assert.doesNotMatch(text, /Hủy|Xóa|hủy|xóa/, 'đã đổi sang Huỷ / Xoá');
  assert.doesNotMatch(text, /Bộ chuyển đổi/);
  assert.equal(vi.declaration.cancel, 'Huỷ');
  assert.equal(vi.declaration.clearFilter, 'Xoá bộ lọc');
  assert.equal(vi.declaration.guest.filterChanged, 'Bộ lọc đã đổi — bấm Xem để cập nhật');
  assert.ok(vi.declaration.guest.block.stale, 'có lý do khoá Xuất / In khi bộ lọc đã đổi');
});

test('i18n — vi và en cùng bộ khoá; có đủ khoá lý do loại hồ sơ', () => {
  const vi = JSON.parse(raw(DIR, 'i18n', 'vi.json'));
  const en = JSON.parse(raw(DIR, 'i18n', 'en.json'));
  assert.deepEqual(leaves(vi).sort(), leaves(en).sort(), 'khoá vi ≠ en');
  const reasons = Object.keys(vi.declaration.result.reasons);
  for (const c of ['ERR-STATE', 'CONTENT_CHANGED', 'RETRY_NOT_ALLOWED', 'REDECLARE_NOT_ALLOWED', 'NOT_FOUND', 'MISSING', 'ERR-BUSY', 'BATCH_FAILED', 'READ_FAILED', 'NOT_ELIGIBLE', 'FAILED', 'other']) {
    assert.ok(reasons.includes(c), `thiếu chữ lý do ${c}`);
  }
  assert.ok(vi.declaration.result.bookingReference, 'có nhãn cột Mã đặt phòng');
  assert.equal(vi.declaration.guest.exporting, undefined, 'khoá toast «Đang tạo tệp…» đã bỏ');
});
