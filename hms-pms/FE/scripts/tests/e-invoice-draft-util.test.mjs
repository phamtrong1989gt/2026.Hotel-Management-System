// =============================================================================
// e-invoice-draft-util.test.mjs — HÀM THUẦN của màn chi tiết MỘT trang + hộp chọn bill + cài đặt nguồn tra cứu MST (src/app/features/main/e-invoice/e-invoice.util.ts, tax-lookup/tax-lookup.util.ts; F-09-01 / F-09-03, decisions #35–#41):
//   (1) người mua theo NĐ 254/2026: Đơn vị cần MST HOẶC mã đơn vị quan hệ ngân sách (lỗi ở CẢ HAI ô); chuẩn hoá bỏ trường mà kiểu người mua không dùng, Người tiêu dùng không mang gì, khách nước ngoài luôn là Hộ chiếu;
//   (2) điều chỉnh tay (#39): tổng gồm thuế phải bằng tổng giao dịch nguồn (lệch ⇒ ba số viết kiểu Việt), bảng thuế tính từ dòng, dòng gửi lên đủ mọi dòng kèm giao dịch nguồn, dòng mới lineNo null;
//   (3) hộp chọn bill: khoảng ngày ≤ 31 ngày khi không tìm theo mã đặt phòng;
//   (4) tổng sau điều chỉnh (M10), số dòng âm, ngày dd/MM/yyyy, tiền có dấu nghìn;
//   (5) nguồn tra cứu MST (#41): chỉ https, có {mst} trong địa chỉ hoặc nội dung POST, máy chủ của địa chỉ, kết luận lần gọi thử, dấu cấu hình gọi (không chứa giá trị khoá).
// Giới hạn nói thẳng: KHÔNG dựng component / gọi BE. Đột biến thử trên BẢN SAO: đặt `EINVOICE_FE_DIR`.
// Chạy: `node --test scripts/tests/e-invoice-draft-util.test.mjs`.
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { join } from 'node:path';
import { readFileSync } from 'node:fs';
import { APP, ROOT, loadTs } from './_ts-loader.mjs';

// Helper tiền THẬT của lõi (kho tách: ../../0.Core) làm stub cho import '@core/utils/money.util' của e-invoice.util.ts (moneyText).
const STUBS = { '@core/utils/money.util': readFileSync(join(ROOT, '..', '..', '..', '0.Core', 'src', 'Core', 'FE', 'platform', 'core', 'utils', 'money.util.ts'), 'utf8') };
const DIR = process.env.EINVOICE_FE_DIR || join(APP, 'features', 'main', 'e-invoice');
let u;
let t;
const cleanups = [];

before(async () => {
  const util = await loadTs(join(DIR, 'e-invoice.util.ts'), { stubs: STUBS });
  u = util.mod;
  cleanups.push(util.cleanup);
  const lookup = await loadTs(join(DIR, 'tax-lookup', 'tax-lookup.util.ts'));
  t = lookup.mod;
  cleanups.push(lookup.cleanup);
});
after(() => cleanups.forEach((c) => c?.()));

test('Đơn vị phải có MST HOẶC mã đơn vị quan hệ ngân sách; có một trong hai là đủ (decisions #38)', () => {
  assert.deepEqual(u.organizationIdentityError('', ''), { messageKey: 'e-invoice.err.taxOrBudget' });
  assert.deepEqual(u.organizationIdentityError('   ', null), { messageKey: 'e-invoice.err.taxOrBudget' });
  assert.equal(u.organizationIdentityError('0101234567', ''), null);
  assert.equal(u.organizationIdentityError('', 'VQ1234567'), null, 'chỉ có mã đơn vị quan hệ ngân sách');
  assert.equal(u.organizationIdentityError(null, ' VQ1 '), null);
});

test('chuẩn hoá người mua: Người tiêu dùng không mang gì; Cá nhân bỏ MST + mã ngân sách; Đơn vị bỏ giấy tờ', () => {
  const m = u.model ?? null;
  const consumer = u.normalizeBuyer({ kind: 2, sourceType: 1, sourceId: 9, name: 'Ai đó', taxCode: '0101234567', address: 'HN', idCard: '123', email: 'a@b.c' });
  assert.equal(consumer.sourceType, 0, 'Người tiêu dùng luôn nhập tay');
  assert.equal(consumer.sourceId, null);
  assert.equal(consumer.name, '');
  assert.equal(consumer.taxCode, null);
  assert.equal(consumer.address, null);
  assert.equal(consumer.idCard, null);
  assert.equal(consumer.email, null);
  const person = u.normalizeBuyer({ kind: 0, name: ' An ', taxCode: '0101234567', budgetUnitCode: 'VQ1', address: ' HN ', idCard: '0123456789' });
  assert.equal(person.name, 'An', 'tên được cắt');
  assert.equal(person.taxCode, null);
  assert.equal(person.budgetUnitCode, null);
  assert.equal(person.address, 'HN');
  assert.equal(person.idCard, '0123456789');
  assert.equal(person.idType, 1, 'có số mà chưa chọn loại ⇒ Căn cước công dân');
  const unit = u.normalizeBuyer({ kind: 1, name: 'Cty', taxCode: ' 0101234567 ', idCard: '999', budgetUnitCode: ' ' });
  assert.equal(unit.taxCode, '0101234567');
  assert.equal(unit.idCard, null, 'đơn vị không có giấy tờ cá nhân');
  assert.equal(unit.budgetUnitCode, null, 'chuỗi trắng ⇒ null');
  assert.equal(m, null);
});

test('khách nước ngoài: loại giấy tờ luôn là Hộ chiếu và giữ quốc tịch; người Việt bỏ quốc tịch', () => {
  const foreigner = u.normalizeBuyer({ kind: 0, name: 'John', idCard: 'P123', idType: 2, nationalityId: 77, nationality: 'Anh' });
  assert.equal(foreigner.idType, 2);
  assert.equal(foreigner.nationalityId, 77);
  const local = u.normalizeBuyer({ kind: 0, name: 'An', idCard: '012', idType: 1, nationalityId: 77 });
  assert.equal(local.nationalityId, null);
});

test('tổng điều chỉnh tay phải BẰNG tổng giao dịch nguồn: khớp ⇒ null; lệch ⇒ ba số viết kiểu Việt; chưa biết tổng nguồn ⇒ không kết luận', () => {
  assert.equal(u.totalMismatch(1_100_000, 1_100_000), null);
  const bad = u.totalMismatch(1_200_000, 1_100_000);
  assert.match(bad.total, /^1[.  ]200[.  ]000$/);
  assert.match(bad.source, /^1[.  ]100[.  ]000$/);
  assert.match(bad.diff, /^\+100[.  ]000$/);
  const under = u.totalMismatch(900_000, 1_000_000);
  assert.match(under.diff, /^-100[.  ]000$/);
  assert.equal(u.totalMismatch(5, null), null);
  assert.equal(u.totalMismatch(5, undefined), null);
});

test('tổng các dòng: trước thuế + thuế = gồm thuế; danh sách trống/null ⇒ 0', () => {
  assert.deepEqual(u.lineTotals([{ amountBeforeTax: 100, taxAmount: 10 }, { amountBeforeTax: 50, taxAmount: 0 }, { amountBeforeTax: -20, taxAmount: -2 }]), { before: 130, tax: 8, total: 138 });
  assert.deepEqual(u.lineTotals([]), { before: 0, tax: 0, total: 0 });
  assert.deepEqual(u.lineTotals(null), { before: 0, tax: 0, total: 0 });
});

test('bảng thuế (chỉ xem): một dòng cho mỗi loại thuế suất, cộng đúng, xếp theo loại', () => {
  const rows = u.summarizeTax([
    { taxRateType: 2, amountBeforeTax: 100, taxAmount: 10 },
    { taxRateType: 1, amountBeforeTax: 40, taxAmount: 0 },
    { taxRateType: 2, amountBeforeTax: 50, taxAmount: 5 },
  ]);
  assert.deepEqual(rows, [
    { taxRateType: 1, totalAmountBeforeTax: 40, totalTaxAmount: 0 },
    { taxRateType: 2, totalAmountBeforeTax: 150, totalTaxAmount: 15 },
  ]);
  assert.deepEqual(u.summarizeTax([]), []);
});

test('sửa rồi trả về như cũ thì coi như chưa điều chỉnh (so theo nội dung sửa được, bỏ qua số dòng)', () => {
  const a = { lineNo: 1, description: 'Phòng 101', itemCode: null, unit: 'đêm', quantity: 2, unitPrice: 100, amountBeforeTax: 200, taxRateType: 1, taxAmount: 20 };
  assert.equal(u.sameLines([a], [{ ...a, lineNo: 7 }]), true);
  assert.equal(u.sameLines([a], [{ ...a, unitPrice: 101 }]), false);
  assert.equal(u.sameLines([a], [{ ...a, itemCode: '' }]), true, 'mã hàng trống = không có');
  assert.equal(u.sameLines([a], [a, a]), false);
});

test('dòng gửi lên khi điều chỉnh tay: ĐỦ mọi dòng, cắt khoảng trắng, mã hàng trống ⇒ null, kèm giao dịch nguồn; dòng thêm mới lineNo null', () => {
  const rows = u.adjustedLineInputs([
    { lineNo: 1, originalLineNo: 3, description: '  Phòng 101  ', itemCode: ' ', unit: ' đêm ', quantity: 2, unitPrice: 100, amountBeforeTax: 200, taxRateType: 1, taxAmount: 20, sourceTransactionIds: [11, 12] },
    { lineNo: 2, originalLineNo: null, description: 'Dòng thêm', itemCode: 'X1', unit: 'cái', quantity: 1, unitPrice: 5, amountBeforeTax: 5, taxRateType: 1, taxAmount: 0 },
    { lineNo: 3, description: 'Giữ số', unit: 'cái', quantity: 1, unitPrice: 1, amountBeforeTax: 1, taxRateType: 1, taxAmount: 0 },
  ]);
  assert.equal(rows.length, 3, 'gửi đủ mọi dòng, không chỉ dòng đã sửa');
  assert.deepEqual(rows[0], { lineNo: 3, description: 'Phòng 101', itemCode: null, unit: 'đêm', quantity: 2, unitPrice: 100, amountBeforeTax: 200, taxRateType: 1, taxAmount: 20, sourceTransactionIds: [11, 12] });
  assert.equal(rows[1].lineNo, null, 'dòng thêm mới');
  assert.deepEqual(rows[1].sourceTransactionIds, []);
  assert.equal(rows[1].itemCode, 'X1');
  assert.equal(rows[2].lineNo, 3, 'không có originalLineNo ⇒ lineNo hiện tại');
});

test('hộp chọn bill: khoảng ngày hoàn tất ≤ 31 ngày; thiếu ngày ⇒ quá rộng; tìm theo mã đặt phòng thì không áp', () => {
  assert.equal(u.billRangeTooLarge('2026-12-01', '2026-12-31', ''), false, '31 ngày vừa đủ');
  assert.equal(u.billRangeTooLarge('2026-12-01', '2027-01-01', ''), true, '32 ngày');
  assert.equal(u.billRangeTooLarge('2026-12-10', '2026-12-10', null), false);
  assert.equal(u.billRangeTooLarge('', '2026-12-10', ''), true);
  assert.equal(u.billRangeTooLarge(null, null, undefined), true);
  assert.equal(u.billRangeTooLarge('2026-01-01', '2026-12-31', 'DP123'), false, 'có mã đặt phòng ⇒ không cần khoảng ngày');
  assert.equal(u.billRangeTooLarge('2026-01-01', '2026-12-31', '  '), true, 'mã toàn trắng không tính');
});

test('mã số thuế đủ 10 hoặc 13 chữ số (chỉ cảnh báo); trống ⇒ hợp lệ; bỏ khoảng trắng và gạch nối', () => {
  assert.equal(u.taxCodeFormatOk(''), true);
  assert.equal(u.taxCodeFormatOk('0101234567'), true);
  assert.equal(u.taxCodeFormatOk('0101234567-001'), true, '13 chữ số có gạch nối');
  assert.equal(u.taxCodeFormatOk('12345'), false);
  assert.equal(u.taxCodeFormatOk('01012345ab'), false);
});

test('Nháp điều chỉnh mở hộp riêng; hoá đơn thường (kể cả nháp thay thế) mở màn chi tiết', () => {
  assert.equal(u.isAdjustmentDraft({ status: 0, relationType: 0 }), true);
  assert.equal(u.isAdjustmentDraft({ status: 0, relationType: 1 }), false);
  assert.equal(u.isAdjustmentDraft({ status: 0, relationType: null }), false);
  assert.equal(u.isAdjustmentDraft({ status: 2, relationType: 0 }), false, 'đã phát hành không còn là nháp');
});

test('điều chỉnh đã phát hành của cùng gốc chỉ tính khi: kiểu Điều chỉnh + Issued / Adjusted + KHÔNG phải nháp này', () => {
  const rel = (id, relationType, status) => ({ id, relationType, status });
  assert.equal(u.countsAsIssuedAdjustment(rel(5, 0, 2), 9), true, 'Điều chỉnh đã phát hành');
  assert.equal(u.countsAsIssuedAdjustment(rel(5, 0, 4), 9), true, 'Điều chỉnh đã bị điều chỉnh tiếp (Adjusted)');
  assert.equal(u.countsAsIssuedAdjustment(rel(9, 0, 2), 9), false, 'chính nháp này');
  assert.equal(u.countsAsIssuedAdjustment(rel(5, 0, 0), 9), false, 'còn là nháp');
  assert.equal(u.countsAsIssuedAdjustment(rel(5, 0, 1), 9), false, 'mới ký, chưa phát hành');
  assert.equal(u.countsAsIssuedAdjustment(rel(5, 1, 2), 9), false, 'thay thế không phải điều chỉnh');
  assert.equal(u.countsAsIssuedAdjustment(rel(5, null, 2), 9), false, 'hoá đơn gốc');
});

test('tổng sau điều chỉnh = gốc + đã phát hành + nháp (có thể âm); thiếu số ⇒ null', () => {
  assert.equal(u.totalAfterAdjust(1_000_000, 200_000, -50_000), 1_150_000);
  assert.equal(u.totalAfterAdjust(100_000, -60_000, -50_000), -10_000, 'âm — dải tổng báo đỏ, máy chủ từ chối');
  assert.equal(u.totalAfterAdjust(0, 0, 0), 0);
  assert.equal(u.totalAfterAdjust(null, 0, 10), null);
  assert.equal(u.totalAfterAdjust(100, null, 10), null);
  assert.equal(u.totalAfterAdjust(undefined, undefined, 10), null);
});

test('số dòng âm: tiền trước thuế âm HOẶC cả dòng (trước thuế + thuế) âm (R-09-01-14)', () => {
  assert.equal(u.negativeLineCount([{ amountBeforeTax: 100, taxAmount: 8 }, { amountBeforeTax: -100, taxAmount: -8 }, { amountBeforeTax: 100, taxAmount: -150 }]), 2);
  assert.equal(u.negativeLineCount([]), 0);
  assert.equal(u.negativeLineCount(null), 0);
});

test('ngày dd/MM/yyyy (+ HH:mm); không đọc được ⇒ gạch ngang', () => {
  assert.equal(u.dmy('2026-12-09'), '09/12/2026');
  assert.equal(u.dmy('2026-12-09T14:35:00'), '09/12/2026');
  assert.equal(u.dmy(''), '—');
  assert.equal(u.dmy(null), '—');
  assert.equal(u.dmy('hôm qua'), '—');
  assert.equal(u.dmyHm('2026-12-09T14:35:00'), '09/12/2026 14:35');
  assert.equal(u.dmyHm('2026-12-09'), '09/12/2026', 'không có giờ ⇒ chỉ ngày');
  assert.equal(u.dmyHm(undefined), '—');
});

test('tiền có dấu nghìn kiểu vi-VN', () => {
  assert.match(u.moneyText(1234567), /^1[.  ]234[.  ]567$/);
  assert.equal(u.moneyText(0), '0');
  assert.equal(u.moneyText(null), '0');
});

test('nguồn tra cứu: địa chỉ chỉ được https (không http, không giao thức khác, không khoảng trắng)', () => {
  assert.equal(t.httpsUrlError('https://api.example.vn/tax/{mst}'), null);
  assert.equal(t.httpsUrlError('HTTPS://api.example.vn/x'), null);
  for (const bad of ['http://api.example.vn/x', 'ftp://x/y', 'file:///etc/passwd', '//api.example.vn/x', 'https://a b/c', '', null, undefined]) {
    assert.deepEqual(t.httpsUrlError(bad), { messageKey: 'e-invoice.lookupSource.urlHttps' }, String(bad));
  }
});

test('nguồn tra cứu: {mst} phải có trong địa chỉ, hoặc trong nội dung gửi kèm khi gọi POST (GET không đếm nội dung)', () => {
  assert.equal(t.hasTaxCodeSlot(0, 'https://a/b/{mst}', ''), true);
  assert.equal(t.hasTaxCodeSlot(0, 'https://a/b', '{"mst":"{mst}"}'), false, 'GET không gửi nội dung');
  assert.equal(t.hasTaxCodeSlot(1, 'https://a/b', '{"mst":"{mst}"}'), true, 'POST có {mst} ở nội dung');
  assert.equal(t.hasTaxCodeSlot(1, 'https://a/b', ''), false);
  assert.deepEqual(t.taxCodeSlotError(1, 'https://a/b', ''), { messageKey: 'e-invoice.lookupSource.needPlaceholder' });
  assert.equal(t.taxCodeSlotError(1, 'https://a/b', '{mst}'), null);
});

test('nguồn tra cứu: máy chủ của địa chỉ (đổi máy chủ ⇒ khoá đã lưu phải nhập lại)', () => {
  assert.equal(t.originOf('https://API.Example.vn/tax/{mst}'), 'https://api.example.vn');
  assert.equal(t.originOf('https://api.example.vn:8443/x'), 'https://api.example.vn:8443');
  assert.notEqual(t.originOf('https://api.example.vn/x'), t.originOf('https://evil.example.vn/x'));
  assert.equal(t.originOf('không phải địa chỉ'), null);
  assert.equal(t.originOf(''), null);
});

test('nguồn tra cứu: máy chủ phải là tên miền công khai — không IP viết thẳng (kể cả dạng số), không localhost / tên nội bộ (khớp IsPublicHostName của máy chủ)', () => {
  for (const ok of ['https://api.example.vn/x/{mst}', 'https://api.example.vn./x', 'https://tra-cuu.vidu.vn:8443/x', 'https://xn--bcher-kva.example/x']) {
    assert.equal(t.publicHostError(ok), null, ok);
  }
  for (const bad of ['https://127.0.0.1/x', 'https://8.8.8.8/x', 'https://[::1]/x', 'https://[2404:6800::1]/x', 'https://2130706433/x', 'https://0x7f.1/x', 'https://localhost/x', 'https://LOCALHOST./x',
    'https://app.localhost/x', 'https://intranet/x', 'https://may-noi-bo/x', 'https://api.local/x', 'https://db.internal/x', 'https://nas.lan/x', 'https://a.b.corp/x', 'https://999.999.0.1/x']) {
    assert.deepEqual(t.publicHostError(bad), { messageKey: 'e-invoice.lookupSource.urlHost' }, bad);
  }
  assert.equal(t.publicHostError('không phải địa chỉ'), null, 'địa chỉ không đọc được để luật https báo');
});

test('nguồn tra cứu: cổng chỉ 443 hoặc 8443 (không ghi cổng = 443)', () => {
  for (const ok of ['https://a.example.vn/x', 'https://a.example.vn:443/x', 'https://a.example.vn:8443/x']) assert.equal(t.portError(ok), null, ok);
  for (const bad of ['https://a.example.vn:8080/x', 'https://a.example.vn:444/x', 'https://a.example.vn:22/x', 'https://a.example.vn:6379/x']) {
    assert.deepEqual(t.portError(bad), { messageKey: 'e-invoice.lookupSource.urlPort' }, bad);
  }
});

test('nguồn tra cứu: khoá đã lưu chỉ dùng lại khi lời gọi GIỐNG HỆT — đổi đường dẫn, tham số, cổng, giao thức, viết hoa host, dấu chấm cuối, cách gọi hay nội dung đều phải nhập lại (khớp SameCall)', () => {
  const stored = { method: 0, url: 'https://a.vn/x/{mst}', body: null };
  assert.equal(t.sameCall(stored, { method: 0, url: '  https://a.vn/x/{mst}  ', body: '' }), true);
  for (const url of ['https://a.vn/y/{mst}', 'https://a.vn/x/{mst}?k=1', 'https://a.vn:8443/x/{mst}', 'http://a.vn/x/{mst}', 'https://A.VN/x/{mst}', 'https://a.vn./x/{mst}', 'https://b.vn/x/{mst}']) {
    assert.equal(t.sameCall(stored, { method: 0, url, body: null }), false, url);
  }
  assert.equal(t.sameCall(stored, { method: 1, url: stored.url, body: null }), false, 'đổi cách gọi');
  const post = { method: 1, url: 'https://a.vn/x', body: '{"m":"{mst}"}' };
  assert.equal(t.sameCall(post, { ...post, body: ' {"m":"{mst}"} ' }), true);
  assert.equal(t.sameCall(post, { ...post, body: '{"m":"{mst}","x":1}' }), false, 'đổi nội dung gửi');
});

test('nguồn tra cứu: kết luận lần gọi thử so với điều kiện thành công', () => {
  const reply = { ok: true, status: 200, paths: [{ path: 'code', value: '00' }, { path: 'data.name', value: 'Cty A' }] };
  assert.equal(t.testVerdict(null, 'code', '00'), null);
  assert.deepEqual(t.testVerdict({ ok: false, status: 500, paths: [] }, 'code', '00'), { tone: 'error', key: 'e-invoice.lookupSource.testFailed', status: 500 });
  assert.equal(t.testVerdict(reply, 'code', '00').key, 'e-invoice.lookupSource.testFound');
  assert.equal(t.testVerdict(reply, 'code', '01').key, 'e-invoice.lookupSource.testNotFound');
  assert.equal(t.testVerdict(reply, 'code', '01').tone, 'warn');
  assert.equal(t.testVerdict(reply, '', '').key, 'e-invoice.lookupSource.testDone', 'chưa khai điều kiện');
});

test('nguồn tra cứu: dấu cấu hình gọi đổi khi đổi phần gọi, KHÔNG phụ thuộc giá trị khoá, bỏ qua nội dung khi GET', () => {
  const a = t.callFingerprint(0, 'https://a/{mst}', '', 10, ['X-Key']);
  assert.equal(a, t.callFingerprint(0, ' https://a/{mst} ', 'bỏ qua', 10, ['X-Key']), 'GET không tính nội dung; địa chỉ được cắt');
  assert.notEqual(a, t.callFingerprint(0, 'https://a/{mst}', '', 11, ['X-Key']), 'đổi thời gian chờ');
  assert.notEqual(a, t.callFingerprint(1, 'https://a/{mst}', '', 10, ['X-Key']), 'đổi cách gọi');
  assert.notEqual(a, t.callFingerprint(0, 'https://a/{mst}', '', 10, ['X-Key', 'X-Other']), 'thêm tiêu đề');
  assert.equal(t.callFingerprint(0, 'u', '', 1, ['b', 'a']), t.callFingerprint(0, 'u', '', 1, ['a', 'b']), 'thứ tự khoá không đổi dấu');
});

test('nguồn tra cứu: giờ lần thử dd/MM/yyyy HH:mm; không đọc được ⇒ rỗng', () => {
  assert.equal(t.testTimeText(null), '');
  assert.equal(t.testTimeText('không phải ngày'), '');
  assert.match(t.testTimeText('2026-12-15T08:05:00'), /^15\/12\/2026 08:05$/);
});
