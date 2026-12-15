// =============================================================================
// einvoice-provider-util.test.mjs — hàm thuần của module #33 «Cấu hình hoá đơn điện tử» (F-09-04): khoá giữ / thay / xoá, ô khoá khi dòng đã dùng, thân lệnh + mốc đối chiếu,
// dấu nội dung KHÔNG chứa khoá, `requestId` theo ý định (features/shared/request-intent.util.ts), ERR-DUP, thiết lập, trạng thái hiệu lực.
// Đột biến thử trên BẢN SAO: đặt `EINVOICE_PROVIDER_UTIL_DIR` (thư mục module) và `REQUEST_INTENT_FILE`.
// Chạy: `node --test scripts/tests/einvoice-provider-util.test.mjs`.
// =============================================================================

import test, { after } from 'node:test';
import assert from 'node:assert/strict';
import { join } from 'node:path';
import { APP, loadTs } from './_ts-loader.mjs';

const DIR = process.env.EINVOICE_PROVIDER_UTIL_DIR || join(APP, 'features', 'main', 'einvoice-provider');
const INTENT = process.env.REQUEST_INTENT_FILE || join(APP, 'features', 'shared', 'request-intent.util.ts');
const u = await loadTs(join(DIR, 'einvoice-provider.util.ts'));
const r = await loadTs(INTENT);
after(() => { u.cleanup(); r.cleanup(); });
const U = u.mod;
const R = r.mod;

const SECRET = 'S3cr3t-Value-9f2';
const KEYVAL = 'ACC-0312345678';

const adapter = (over = {}) => ({
  providerCode: 'MINVOICE', requiresUsername: true, requiresSecret: true, supportsConnectionTest: true, taxRateTypes: [0, 1],
  keys: [{ keyName: 'MaDvcs', isRequired: true, dataType: 'string', defaultValue: null }, { keyName: 'AccountTaxCode', isRequired: true, dataType: 'string', defaultValue: null }],
  capabilities: [{ code: '1', name: 'Kiểu phát hành', isSupported: null, description: 'Hai bước', evidence: 'CT' }, { code: '3b', name: 'Điều chỉnh', isSupported: false, description: 'Không có', evidence: 'KC' }],
  ...over,
});
const viettel = adapter({ providerCode: 'VIETTEL', requiresSecret: false, keys: [{ keyName: 'InvoiceTypeCode', isRequired: false, dataType: 'string', defaultValue: '1' }, { keyName: 'AccountTaxCode', isRequired: true, dataType: 'string', defaultValue: null }] });
const detail = (over = {}) => ({
  id: 7, providerCode: 'MINVOICE', templateNo: '1', seriesSymbol: 'C26TAA', apiEndpoint: 'https://api.example.vn', apiUsername: 'u1', hasApiSecret: true, environmentLabel: 0,
  isActive: true, isEffective: true, effectiveFrom: '2026-11-01T08:00:00', effectiveTo: null, usedCount: 0, hasAdapter: true, requiresUsername: true, requiresSecret: true, lockedFields: [],
  keys: [{ keyName: 'MaDvcs', isRequired: true, defaultValue: null, isSet: true, isLocked: false, canClear: false }, { keyName: 'AccountTaxCode', isRequired: true, defaultValue: null, isSet: true, isLocked: true, canClear: false }],
  ...over,
});
const raw = (over = {}) => ({
  providerCode: 'MINVOICE', templateNo: ' 1 ', seriesSymbol: 'C26TAA', apiEndpoint: 'https://api.example.vn', apiUsername: 'u1', apiSecret: null, environmentLabel: 0,
  effectiveFrom: '2026-11-01 08:00:00', effectiveTo: null, isActive: true, key_MaDvcs: null, key_AccountTaxCode: '', ...over,
});

test('khoá: trống / khoảng trắng ⇒ null (giữ); gõ ⇒ chữ đã bỏ khoảng trắng; «Xoá giá trị» ⇒ chuỗi rỗng kể cả khi còn chữ', () => {
  assert.equal(U.secretToSend(null, false), null);
  assert.equal(U.secretToSend(undefined, false), null);
  assert.equal(U.secretToSend('', false), null);
  assert.equal(U.secretToSend('   ', false), null);
  assert.equal(U.secretToSend(` ${SECRET} `, false), SECRET);
  assert.equal(U.secretToSend(null, true), '');
  assert.equal(U.secretToSend(SECRET, true), '');
});

test('khoá bắt buộc: đã đặt và giá trị cũ còn tính ⇒ trống được; đổi nhà cung cấp / chưa đặt / đánh dấu xoá ⇒ thiếu', () => {
  const base = { required: true, storedSet: true, storedCounts: true, typed: null, cleared: false };
  assert.equal(U.isSecretMissing(base), false);
  assert.equal(U.isSecretMissing({ ...base, storedCounts: false }), true);
  assert.equal(U.isSecretMissing({ ...base, storedSet: false }), true);
  assert.equal(U.isSecretMissing({ ...base, cleared: true }), true);
  assert.equal(U.isSecretMissing({ ...base, storedSet: false, typed: 'x' }), false);
  assert.equal(U.isSecretMissing({ ...base, storedSet: false, typed: '  ' }), true);
  assert.equal(U.isSecretMissing({ ...base, required: false, storedSet: false, cleared: true }), false);
});

test('ô khoá riêng: cùng nhà cung cấp lấy trạng thái máy chủ (khoá, đã đặt); đổi nhà cung cấp / hộp Thêm không có gì «đã đặt» và điền mặc định', () => {
  const same = U.keyFields(adapter(), detail());
  assert.deepEqual(same.map((f) => [f.keyName, f.isSet, f.locked]), [['MaDvcs', true, false], ['AccountTaxCode', true, true]]);
  const other = U.keyFields(viettel, detail());
  assert.deepEqual(other.map((f) => [f.keyName, f.isSet, f.locked, f.defaultValue]), [['InvoiceTypeCode', false, false, '1'], ['AccountTaxCode', false, false, null]]);
  assert.deepEqual(U.keyFields(null, null), []);
  assert.equal(U.prefillOf(other[0], false), '1');
  assert.equal(U.prefillOf(other[0], true), null, 'giá trị cũ còn tính ⇒ ô trống (trống = giữ), không điền mặc định đè');
  assert.equal(U.storedValuesCount(detail(), 'MINVOICE'), true);
  assert.equal(U.storedValuesCount(detail(), 'VIETTEL'), false);
  assert.equal(U.storedValuesCount(null, 'MINVOICE'), false);
});

test('«Xoá giá trị» của khoá bí mật: chỉ khi sửa, cùng nhà cung cấp, đã đặt và bộ không bắt buộc', () => {
  const d = detail({ providerCode: 'VIETTEL', requiresSecret: false });
  assert.equal(U.canClearSecret(d, viettel, 'VIETTEL'), true);
  assert.equal(U.canClearSecret({ ...d, hasApiSecret: false }, viettel, 'VIETTEL'), false);
  assert.equal(U.canClearSecret(detail(), adapter(), 'MINVOICE'), false, 'bộ bắt buộc khoá');
  assert.equal(U.canClearSecret(d, viettel, 'MINVOICE'), false);
  assert.equal(U.canClearSecret(null, viettel, 'VIETTEL'), false);
});

test('ô khoá khi dòng đã dùng theo lockedFields (kể cả AccountTaxCode); tên lạ bỏ qua', () => {
  assert.deepEqual(U.lockedControls(['ProviderCode', 'TemplateNo', 'SeriesSymbol', 'EffectiveFrom', 'AccountTaxCode', 'Khac']),
    ['providerCode', 'templateNo', 'seriesSymbol', 'effectiveFrom', 'key_AccountTaxCode']);
  assert.deepEqual(U.lockedControls([]), []);
  assert.deepEqual(U.lockedControls(undefined), []);
});

test('thân lệnh Thêm: đủ trường, khoá theo bộ đang chọn (giá trị ô của bộ khác không gửi), null và "" phân biệt sau JSON.stringify', () => {
  const fields = U.keyFields(adapter(), null);
  const payload = U.buildCreatePayload(raw({ apiSecret: SECRET, key_MaDvcs: KEYVAL, key_InvoiceTypeCode: 'la-cua-bo-khac' }), fields, new Set(), 'rq1');
  assert.deepEqual(payload, {
    providerCode: 'MINVOICE', templateNo: '1', seriesSymbol: 'C26TAA', apiEndpoint: 'https://api.example.vn', apiUsername: 'u1', apiSecret: SECRET,
    keys: [{ keyName: 'MaDvcs', value: KEYVAL }, { keyName: 'AccountTaxCode', value: null }], environmentLabel: 0, effectiveFrom: '2026-11-01 08:00:00', confirmCloseConfigId: null, requestId: 'rq1',
  });
  assert.equal(U.buildCreatePayload(raw(), fields, new Set(), 'x', 3).confirmCloseConfigId, 3);
  assert.equal(U.buildCreatePayload(raw({ apiUsername: '  ' }), fields, new Set(), 'x').apiUsername, null);
  const wire = JSON.parse(JSON.stringify(U.buildCreatePayload(raw(), fields, new Set(['apiSecret']), 'x')));
  assert.equal(wire.apiSecret, '');
  assert.equal(wire.keys[0].value, null);
  assert.ok('value' in wire.keys[0]);
});

test('thân lệnh Sửa: luôn có expectedIsActive / expectedEffectiveTo CHÉP NGUYÊN từ bản đang mở (không theo form), cờ xác nhận xoá; không mang confirmCloseConfigId', () => {
  const d = detail({ isActive: true, effectiveTo: '2026-12-01T10:30:00' });
  const fields = U.keyFields(adapter(), d);
  const payload = U.buildEditPayload(raw({ isActive: false, effectiveTo: '2026-12-31 00:00:00' }), fields, new Set(), 'rq2', d);
  assert.equal(payload.id, 7);
  assert.equal(payload.isActive, false);
  assert.equal(payload.effectiveTo, '2026-12-31 00:00:00');
  assert.equal(payload.expectedIsActive, true);
  assert.equal(payload.expectedEffectiveTo, '2026-12-01T10:30:00');
  assert.equal(payload.confirmRemoveValues, false);
  assert.equal('confirmCloseConfigId' in payload, false);
  assert.equal(U.buildEditPayload(raw(), fields, new Set(), 'r', detail(), true).confirmRemoveValues, true);
  const open = U.buildEditPayload(raw(), fields, new Set(), 'r', detail());
  assert.equal(open.expectedEffectiveTo, null);
  assert.ok('expectedEffectiveTo' in JSON.parse(JSON.stringify(open)), 'gửi null chứ không bỏ trường');
  assert.equal(open.effectiveTo, null);
});

test('thân lệnh Sửa mang expectedUpdatedDate = updatedDate (chưa sửa thì createdDate) NGUYÊN chuỗi của bản đang mở; không có ⇒ null nhưng vẫn gửi trường (A-140 C2)', () => {
  const fields = U.keyFields(adapter(), detail());
  const edited = U.buildEditPayload(raw(), fields, new Set(), 'r', detail({ createdDate: '2026-11-01T08:00:00.1', updatedDate: '2026-12-01T10:30:00.1234567' }));
  assert.equal(edited.expectedUpdatedDate, '2026-12-01T10:30:00.1234567');
  const fresh = U.buildEditPayload(raw(), fields, new Set(), 'r', detail({ createdDate: '2026-11-01T08:00:00.1', updatedDate: null }));
  assert.equal(fresh.expectedUpdatedDate, '2026-11-01T08:00:00.1');
  const none = U.buildEditPayload(raw(), fields, new Set(), 'r', detail());
  assert.equal(none.expectedUpdatedDate, null);
  assert.ok('expectedUpdatedDate' in JSON.parse(JSON.stringify(none)), 'gửi null chứ không bỏ trường');
  assert.equal(U.providerFingerprint(edited), U.providerFingerprint({ ...edited, expectedUpdatedDate: 'khác' }), 'mốc đối chiếu không đổi dấu ý định');
});

test('dấu nội dung KHÔNG chứa giá trị khoá, chỉ ghi việc giữ / xoá / thay; đổi trường thường ⇒ dấu khác; cờ xác nhận và mốc đối chiếu không đổi dấu', () => {
  const fields = U.keyFields(adapter(), null);
  const make = (over, cleared = new Set()) => U.buildCreatePayload(raw(over), fields, cleared, 'r');
  const withSecret = U.providerFingerprint(make({ apiSecret: SECRET, key_MaDvcs: KEYVAL }));
  assert.ok(!withSecret.includes(SECRET) && !withSecret.includes(KEYVAL), withSecret);
  assert.equal(withSecret, U.providerFingerprint(make({ apiSecret: 'khac', key_MaDvcs: 'khac2' })), 'hai giá trị khác nhau ra cùng dấu ⇒ không thể dò khoá');
  assert.notEqual(withSecret, U.providerFingerprint(make({ key_MaDvcs: KEYVAL })), 'giữ khác thay');
  assert.notEqual(U.providerFingerprint(make({})), U.providerFingerprint(make({}, new Set(['apiSecret']))), 'giữ khác xoá');
  assert.notEqual(U.providerFingerprint(make({})), U.providerFingerprint(make({ templateNo: '2' })));
  assert.notEqual(U.providerFingerprint(make({})), U.providerFingerprint(make({ seriesSymbol: 'K' })));
  assert.notEqual(U.providerFingerprint(make({})), U.providerFingerprint(make({ apiEndpoint: 'https://b.vn' })));
  assert.notEqual(U.providerFingerprint(make({})), U.providerFingerprint(make({ environmentLabel: 1 })));
  assert.notEqual(U.providerFingerprint(make({})), U.providerFingerprint(make({ effectiveFrom: '2026-11-02 08:00:00' })));
  assert.equal(U.providerFingerprint(make({})), U.providerFingerprint({ ...make({}), confirmCloseConfigId: 9, requestId: 'zz' }));
  const d = detail();
  const e = U.buildEditPayload(raw(), fields, new Set(), 'r', d);
  assert.equal(U.providerFingerprint(e), U.providerFingerprint({ ...e, confirmRemoveValues: true, expectedIsActive: false, expectedEffectiveTo: '2027-01-01' }));
  assert.notEqual(U.providerFingerprint(e), U.providerFingerprint({ ...e, isActive: false }));
  assert.notEqual(U.providerFingerprint(e), U.providerFingerprint({ ...e, id: 8 }));
});

test('hộp Thêm: «Hiệu lực từ» không đổi thì dấu là hằng — mở lại ở PHÚT KHÁC rồi nhập y hệt vẫn lấy lại đúng mã đang chờ; người dùng tự sửa thì giá trị vào dấu', () => {
  const fields = U.keyFields(adapter(), null);
  const opened = (minute) => U.nowMinute(new Date(2026, 10, 28, 9, minute, 30));
  const send = (prefilled, from = prefilled) => U.providerFingerprint(U.buildCreatePayload(raw({ effectiveFrom: from, apiSecret: SECRET }), fields, new Set(), ''), prefilled);
  const first = opened(7);
  const later = opened(12);
  assert.notEqual(first, later);
  assert.equal(send(first), send(later), 'hai lần mở khác phút, không chạm ô ⇒ cùng dấu');
  assert.equal(send(first, first.replace(' ', 'T')), send(later), 'cùng phút ở dạng khác vẫn là giá trị điền sẵn');
  assert.ok(send(first).includes(U.PREFILLED_FROM) && !send(first).includes(first.slice(0, 16)));
  assert.notEqual(send(first), send(first, '2026-12-01 00:00:00'), 'người dùng tự đặt mốc ⇒ ý định khác');
  assert.notEqual(send(first, '2026-12-01 00:00:00'), send(later, '2026-12-02 00:00:00'));
  assert.equal(send(first, '2026-12-01 00:00:00'), send(later, '2026-12-01 00:00:00'), 'cùng mốc tự đặt ⇒ cùng dấu');
  const s = store();
  const random = seq();
  const lost = new R.RequestIntent(s, KEY, new Map(), random).next(send(first));
  const reopened = new R.RequestIntent(s, KEY, new Map(), random).next(send(later));
  assert.equal(reopened.requestId, lost.requestId, 'đóng / tải lại rồi nhập lại ⇒ cùng mã: máy chủ đã ghi thì trả ERR-DUP, chưa ghi thì ghi một lần');
  assert.equal(R.isSameDuplicate(reopened, true, true), false, 'ERR-DUP của mã lấy từ kho ⇒ giữ hộp, cảnh báo');
  const d = detail();
  const edit = U.buildEditPayload(raw(), U.keyFields(adapter(), d), new Set(), '', d);
  assert.ok(!U.providerFingerprint(edit, null).includes(U.PREFILLED_FROM), 'hộp Sửa luôn ghi mốc thật');
});

test('carriesSecret + matchesItem: chỉ «thay» là mang khoá; bản máy chủ khác một trường ⇒ không khớp', () => {
  const fields = U.keyFields(adapter(), null);
  assert.equal(U.carriesSecret(U.buildCreatePayload(raw(), fields, new Set(), 'r')), false);
  assert.equal(U.carriesSecret(U.buildCreatePayload(raw(), fields, new Set(['apiSecret']), 'r')), false);
  assert.equal(U.carriesSecret(U.buildCreatePayload(raw({ apiSecret: 'a' }), fields, new Set(), 'r')), true);
  assert.equal(U.carriesSecret(U.buildCreatePayload(raw({ key_MaDvcs: 'a' }), fields, new Set(), 'r')), true);
  const p = U.buildCreatePayload(raw(), fields, new Set(), 'r');
  assert.equal(U.matchesItem(detail(), p), true);
  for (const over of [{ providerCode: 'FAST' }, { templateNo: '2' }, { seriesSymbol: 'x' }, { apiEndpoint: 'https://z' }, { apiUsername: 'u2' }, { environmentLabel: 1 }, { effectiveFrom: '2026-11-03T08:00:00' }]) {
    assert.equal(U.matchesItem(detail(over), p), false, JSON.stringify(over));
  }
  assert.equal(U.matchesItem(null, p), false);
  const e = U.buildEditPayload(raw(), fields, new Set(), 'r', detail());
  assert.equal(U.matchesItem(detail({ isActive: false }), e), false);
  assert.equal(U.matchesItem(detail({ effectiveTo: '2026-12-01T00:00:00' }), e), false);
});

test('lỗi theo ô: ô chữ / ô mật khẩu và ô chọn Môi trường (SIMULATOR_REAL_ENVIRONMENT) nhận câu dưới ô; Nhà cung cấp, ô ngày giờ và trường lạ ⇒ ghi chú đầu thân', () => {
  const fields = U.keyFields(adapter(), null);
  assert.equal(U.serverFieldControl('MaDvcs', fields), 'key_MaDvcs');
  assert.equal(U.serverFieldControl('ApiSecret', fields), 'apiSecret');
  assert.equal(U.serverFieldControl('ApiEndpoint', fields), 'apiEndpoint');
  assert.equal(U.serverFieldControl('EnvironmentLabel', fields), 'environmentLabel');
  for (const f of ['EffectiveFrom', 'EffectiveTo', 'ProviderCode', 'Khac', '']) assert.equal(U.serverFieldControl(f, fields), null, f);
});

test('bộ giả lập SIMULATOR: chỉ chọn được khi Môi trường khác Thật; mục Nhà cung cấp giữ thứ tự máy chủ (giả lập cuối), Thật thì bỏ giả lập kể cả mã của dòng đang sửa', () => {
  const sim = adapter({ providerCode: 'SIMULATOR', requiresUsername: false, requiresSecret: false, keys: [] });
  const list = [adapter(), adapter({ providerCode: 'FAST' }), viettel, sim];
  assert.equal(U.isTestOnlyProvider('SIMULATOR'), true);
  assert.equal(U.isTestOnlyProvider(' SIMULATOR '), true, 'cắt khoảng trắng như ô chọn');
  for (const c of ['simulator', 'MINVOICE', '', null, undefined]) assert.equal(U.isTestOnlyProvider(c), false, String(c));
  assert.equal(U.isProviderAllowed('SIMULATOR', 1), false);
  assert.equal(U.isProviderAllowed('SIMULATOR', '1'), false, 'giá trị ô chọn dạng chữ');
  for (const env of [0, null, undefined, '']) assert.equal(U.isProviderAllowed('SIMULATOR', env), true, String(env));
  assert.equal(U.isProviderAllowed('MINVOICE', 1), true);
  assert.equal(U.isProviderAllowed(null, 1), true, 'chưa chọn nhà cung cấp');
  const ids = (env, current) => U.providerOptions(list, current, env).map((o) => o.id);
  assert.deepEqual(ids(0), ['MINVOICE', 'FAST', 'VIETTEL', 'SIMULATOR']);
  assert.deepEqual(ids(undefined), ['MINVOICE', 'FAST', 'VIETTEL', 'SIMULATOR'], 'chưa chọn môi trường: đủ mục');
  assert.deepEqual(ids(1), ['MINVOICE', 'FAST', 'VIETTEL']);
  assert.deepEqual(ids(1, 'SIMULATOR'), ['MINVOICE', 'FAST', 'VIETTEL']);
  assert.deepEqual(ids(1, 'BKAV'), ['MINVOICE', 'FAST', 'VIETTEL', 'BKAV'], 'mã của dòng không còn bộ vẫn giữ (R-09-04-23)');
  assert.deepEqual(U.providerOptions(list)[3], { id: 'SIMULATOR', name: 'SIMULATOR' });
});

test('ngày giờ: so tới phút, «đến» phải sau «từ»; điền sẵn hiện tại cắt giây; hiển thị dd/MM/yyyy HH:mm', () => {
  assert.equal(U.isRangeInvalid('2026-11-01T08:00:00', '2026-11-01 08:00:59'), true);
  assert.equal(U.isRangeInvalid('2026-11-01 08:00:00', '2026-11-01 08:01:00'), false);
  assert.equal(U.isRangeInvalid('2026-11-01 08:00:00', null), false);
  assert.equal(U.nowMinute(new Date(2026, 10, 28, 9, 7, 45)), '2026-11-28 09:07:00');
  assert.equal(U.displayMoment('2026-11-28T09:07:00'), '28/11/2026 09:07');
  assert.equal(U.displayMoment(null), '');
});

test('ô ngày giờ chỉ đọc ISO có «T»: toPickerMoment đổi dạng dấu cách, giữ phút giây; dấu ý định (so theo phút) không đổi (F-1)', () => {
  assert.equal(U.toPickerMoment('2026-11-28 09:07:00'), '2026-11-28T09:07:00');
  assert.equal(U.toPickerMoment(U.nowMinute(new Date(2026, 10, 28, 9, 7, 45))), '2026-11-28T09:07:00', 'giá trị điền sẵn của hộp Thêm');
  assert.equal(U.toPickerMoment('2026-11-01T08:00:00'), '2026-11-01T08:00:00', 'đã có «T» thì giữ nguyên (gọi lại không đổi gì)');
  assert.equal(U.toPickerMoment(U.toPickerMoment('2026-11-28 09:07:00')), '2026-11-28T09:07:00');
  assert.equal(U.toPickerMoment(null), null);
  assert.equal(U.toPickerMoment(undefined), null);
  assert.equal(U.toPickerMoment('   '), null);
  const prefilled = U.nowMinute(new Date(2026, 10, 28, 9, 7, 45));
  const create = { ...U.buildCreatePayload(raw({ effectiveFrom: U.toPickerMoment(prefilled) }), [], new Set(), 'x'), keys: [] };
  const untouched = U.providerFingerprint(create, prefilled);
  assert.equal(untouched, U.providerFingerprint({ ...create, effectiveFrom: prefilled }, prefilled), 'dạng «T» hay dấu cách đều là cùng ý định');
  assert.ok(untouched.includes(U.PREFILLED_FROM), 'chưa đổi giá trị điền sẵn ⇒ dấu ghi hằng, không ghi phút mở hộp');
});

test('trạng thái cạnh dòng khoá: Thêm / đổi nhà cung cấp ⇒ không có (không «Chưa đặt» từng dòng); Sửa ⇒ Đã đặt · Chưa đặt · Đã có hoá đơn; bấm «Xoá giá trị» ⇒ Sẽ xoá khi lưu (UI-09-04-13)', () => {
  const state = (over = {}) => U.credentialStatus({ storedCounts: true, isSet: false, locked: false, cleared: false, ...over });
  assert.equal(state({ storedCounts: false }), 'none');
  assert.equal(state({ storedCounts: false, isSet: true }), 'none', 'giá trị cũ không còn tính ⇒ không báo «Đã đặt»');
  assert.equal(state({ isSet: true }), 'set');
  assert.equal(state(), 'notSet');
  assert.equal(state({ isSet: true, locked: true }), 'locked');
  assert.equal(state({ isSet: true, cleared: true }), 'willClear');
  assert.equal(state({ storedCounts: false, cleared: true }), 'willClear', 'đã bấm xoá thì luôn báo, kể cả khi vừa đổi cờ');
  // Khớp việc dựng ô khoá: hộp Sửa cùng nhà cung cấp tính giá trị cũ, đổi nhà cung cấp thì không.
  const d = detail();
  const fields = U.keyFields(adapter(), d);
  assert.deepEqual(fields.map((f) => state({ storedCounts: U.storedValuesCount(d, 'MINVOICE'), isSet: f.isSet, locked: f.locked })), ['set', 'locked'], 'AccountTaxCode của dòng đã dùng bị khoá');
  assert.deepEqual(U.keyFields(adapter(), d).map((f) => state({ storedCounts: U.storedValuesCount(d, 'FAST'), isSet: f.isSet, locked: f.locked })), ['none', 'none']);
});

test('trạng thái hiệu lực trên lưới theo cờ máy chủ; dòng chưa tới giờ là «chưa hiệu lực», đã qua mà không hiệu lực là «đã đóng»', () => {
  const now = new Date(2026, 10, 28, 12, 0);
  const row = { isActive: true, isEffective: false, effectiveFrom: '2026-11-28T11:59:00' };
  assert.equal(U.configState({ ...row, isEffective: true }, now), 'effective');
  assert.equal(U.configState(row, now), 'closed');
  assert.equal(U.configState({ ...row, effectiveFrom: '2026-11-28T12:01:00' }, now), 'pending');
  assert.equal(U.configState({ ...row, isActive: false, isEffective: true }, now), 'off');
});

const GROUP_TITLE = (key) => `NHOM-${key}`;
const cap = (code, over = {}) => ({ code, name: `Ten ${code}`, isSupported: true, description: `Mo ta ${code}`, evidence: 'CT-BI-MAT', ...over });
const CODES_22 = ['1', '2', '3a', '3b', '3c', '4', '5', '6', '7', '8', '9', '10', '11', '12', '13', '14', '15', '16', '17', '18', '19', '20'];

test('bảng khả năng: 5 nhóm theo việc, hàng tiêu đề rồi các khả năng của nhóm; «không có» hiện câu chung chữ mờ; không lộ mức bằng chứng; nhãn không số', () => {
  const rows = U.capabilityOptions(adapter(), GROUP_TITLE, 'KHONG-CO');
  assert.deepEqual(rows.map((r) => r.header ?? r.label), ['NHOM-issue', 'Kiểu phát hành', 'NHOM-revise', 'Điều chỉnh']);
  assert.deepEqual(rows[0], { header: 'NHOM-issue', icon: 'send', label: '', value: null, isTranslate: false });
  assert.deepEqual(rows[1], { label: 'Kiểu phát hành', value: 'Hai bước', isTranslate: false, valueClass: undefined });
  assert.deepEqual(rows[3], { label: 'Điều chỉnh', value: 'KHONG-CO', isTranslate: false, valueClass: 'g-text--muted' });
  assert.ok(!JSON.stringify(rows).includes('KC') && !JSON.stringify(rows).includes('CT'));
  assert.ok(rows.every((r) => !/\(\w+\)/.test(r.label)), 'nhãn không mang số «(3a)»');
  assert.equal(U.capabilityText(adapter(), '1'), 'Hai bước');
  assert.equal(U.capabilityText(adapter(), '20'), '—');
});

test('bảng khả năng: 22 mã BE vào đủ 5 nhóm, mỗi mã đúng một lần, thứ tự nhóm cố định; không nhóm «Khác» khi mọi mã đều biết', () => {
  const full = adapter({ capabilities: [...CODES_22].reverse().map((c) => cap(c)) });
  const rows = U.capabilityOptions(full, GROUP_TITLE, 'KHONG-CO');
  assert.deepEqual(rows.filter((r) => r.header).map((r) => r.header), ['NHOM-issue', 'NHOM-revise', 'NHOM-content', 'NHOM-party', 'NHOM-keys']);
  assert.equal(rows.filter((r) => !r.header).length, 22);
  assert.deepEqual(rows.filter((r) => !r.header).map((r) => r.label).sort(), CODES_22.map((c) => `Ten ${c}`).sort());
  // Trong nhóm theo thứ tự khai của FE, không theo thứ tự BE trả.
  const order = rows.filter((r) => !r.header).map((r) => r.label.replace('Ten ', ''));
  assert.deepEqual(order.slice(0, 6), ['1', '2', '13', '16', '17', '20']);
  assert.deepEqual(order.slice(6, 9), ['3a', '3b', '3c']);
  assert.deepEqual(U.CAPABILITY_GROUPS.flatMap((g) => g.codes).sort(), [...CODES_22].sort());
});

test('bảng khả năng: mã lạ rơi nhóm «Khác» ở cuối (không mất); nhóm không có khả năng nào bị bỏ; bộ không khai gì ⇒ mảng rỗng', () => {
  const rows = U.capabilityOptions(adapter({ capabilities: [cap('14'), cap('99'), cap('1')] }), GROUP_TITLE, 'KHONG-CO');
  assert.deepEqual(rows.map((r) => r.header ?? r.label), ['NHOM-issue', 'Ten 1', 'NHOM-keys', 'Ten 14', 'NHOM-other', 'Ten 99']);
  assert.deepEqual(U.capabilityOptions(adapter({ capabilities: [] }), GROUP_TITLE, 'KHONG-CO'), []);
  assert.deepEqual(U.capabilityOptions(null, GROUP_TITLE, 'KHONG-CO'), []);
});

test('thiết lập: ô trống ⇒ null chứ không 0; «đã đổi» so theo giá trị; ô chưa chạm lấy giá trị mới của máy chủ', () => {
  const dto = { maxLinesPerInvoice: 100, maxOrdersPerInvoice: 20, lateInvoiceWarnDays: 3, maxIssueAttempts: 5, retentionYears: 10, sendBuyerIdToProvider: false };
  const form = U.settingFormValues(dto);
  assert.equal(U.isSettingChanged({ ...form, maxLinesPerInvoice: '100' }, form), false);
  assert.equal(U.isSettingChanged({ ...form, lateInvoiceWarnDays: null }, form), true);
  assert.equal(U.isSettingChanged({ ...form, sendBuyerIdToProvider: true }, form), true);
  assert.equal(U.isSettingChanged(form, null), false);
  const p = U.buildSettingPayload({ ...form, lateInvoiceWarnDays: '', maxIssueAttempts: null }, 's1');
  assert.deepEqual(p, { maxLinesPerInvoice: 100, maxOrdersPerInvoice: 20, lateInvoiceWarnDays: null, maxIssueAttempts: null, retentionYears: 10, sendBuyerIdToProvider: false, requestId: 's1' });
  const merged = U.mergeUntouchedSetting({ ...form, maxLinesPerInvoice: 50 }, form, { ...form, maxLinesPerInvoice: 200, retentionYears: 12 });
  assert.equal(merged.maxLinesPerInvoice, 50);
  assert.equal(merged.retentionYears, 12);
  assert.notEqual(U.settingFingerprint(form), U.settingFingerprint({ ...form, retentionYears: 11 }));
});

// ─── requestId theo ý định (features/shared/request-intent.util.ts) ─────────────

const store = (throwing = false) => {
  const map = new Map();
  const boom = () => { if (throwing) throw new Error('blocked'); };
  return { map, getItem: (k) => { boom(); return map.get(k) ?? null; }, setItem: (k, v) => { boom(); map.set(k, v); }, removeItem: (k) => { boom(); map.delete(k); } };
};
const seq = () => { let n = 0; return () => `id-${++n}`; };
const KEY = 'einvoice-provider:pending:5:9:create';

test('(a) lần gửi chưa rõ kết quả giữ NGUYÊN mã dù đổi nội dung; ghi lần chờ TRƯỚC khi gửi', () => {
  const s = store();
  const intent = new R.RequestIntent(s, KEY, new Map(), seq());
  const first = intent.next('A');
  assert.ok(s.map.get(KEY).includes(first.requestId), 'đã ghi trước khi biết kết quả');
  assert.deepEqual([first.ownRepeat, first.sameContent], [false, true]);
  const again = intent.next('A');
  assert.deepEqual([again.requestId, again.ownRepeat, again.sameContent], [first.requestId, true, true]);
  const changed = intent.next('B');
  assert.deepEqual([changed.requestId, changed.ownRepeat, changed.sameContent], [first.requestId, true, false]);
});

test('mở lại hộp / tải lại trang: cùng nội dung lấy lại mã từ kho (ownRepeat = false), nội dung khác lấy mã mới', () => {
  const s = store();
  const random = seq();
  const first = new R.RequestIntent(s, KEY, new Map(), random).next('A');
  const reload = new R.RequestIntent(s, KEY, new Map(), random).next('A');
  assert.equal(reload.requestId, first.requestId);
  assert.equal(reload.ownRepeat, false);
  const other = new R.RequestIntent(s, KEY, new Map(), random).next('Z');
  assert.notEqual(other.requestId, first.requestId);
  const resumed = new R.RequestIntent(s, KEY, new Map(), random);
  resumed.next('A');
  const edited = resumed.next('B');
  assert.deepEqual([edited.requestId, edited.sameContent], [first.requestId, false], 'mã lấy từ kho vẫn còn chờ ⇒ đổi nội dung KHÔNG đổi mã (a)');
  const reopen = new Map();
  const a = new R.RequestIntent(store(true), KEY, reopen, random).next('A');
  assert.equal(new R.RequestIntent(store(true), KEY, reopen, random).next('A').requestId, a.requestId, 'đóng / mở lại trong phiên khi kho ném');
});

test('(settle) sau Thành công / ERR-STATE: mã mới, lần chờ được bỏ; (d) từ chối rõ bỏ khỏi danh sách chờ nhưng còn lần chưa rõ thì giữ', () => {
  const s = store();
  const intent = new R.RequestIntent(s, KEY, new Map(), seq());
  const one = intent.next('A');
  intent.settle(one.requestId);
  assert.equal(s.map.has(KEY), false);
  const two = intent.next('A');
  assert.notEqual(two.requestId, one.requestId);
  intent.reject(two.requestId);
  assert.equal(s.map.has(KEY), false, 'bị từ chối rõ ⇒ không còn chờ');
  const three = intent.next('B');
  intent.next('B');
  intent.reject(three.requestId);
  assert.ok(s.map.has(KEY), 'một lần trước vẫn chưa rõ kết quả');
});

test('(e) kho ném vẫn dùng được; chưa biết người dùng / khách sạn ⇒ không lưu chung; mã ≤ 64 ký tự', () => {
  const intent = new R.RequestIntent(store(true), KEY, new Map(), seq());
  const a = intent.next('A');
  assert.equal(intent.next('A').requestId, a.requestId);
  intent.settle(a.requestId);
  const s = store();
  new R.RequestIntent(s, null, new Map(), seq()).next('A');
  assert.equal(s.map.size, 0);
  assert.equal(R.pendingKey('p', null, 9, 'create'), null);
  assert.equal(R.pendingKey('p', 0, 9, 'create'), null);
  assert.equal(R.pendingKey('p', 5, 0, 'create'), null);
  assert.equal(R.pendingKey('p', 5, 9, 'create'), 'p:pending:5:9:create');
  assert.equal(R.newIntentId(() => 'x'.repeat(100)).length, 64);
  assert.ok(R.newIntentId(() => '  ').length > 0);
  assert.deepEqual(R.parsePendingRequests('khong-phai-json'), []);
  assert.deepEqual(R.parsePendingRequests('[{"requestId":"a","fingerprints":[]},null]'), []);
});

test('kho trình duyệt chỉ giữ mã + dấu: không bao giờ có giá trị khoá', () => {
  const s = store();
  const intent = new R.RequestIntent(s, KEY, new Map(), seq());
  const fields = U.keyFields(adapter(), null);
  intent.next(U.providerFingerprint(U.buildCreatePayload(raw({ apiSecret: SECRET, key_MaDvcs: KEYVAL }), fields, new Set(), '')));
  const dump = [...s.map.entries()].flat().join('|');
  assert.ok(dump.length > 0);
  assert.ok(!dump.includes(SECRET) && !dump.includes(KEYVAL), dump);
});

test('đọc phong bì: ERR-STATE khép; từ chối có mã / ô là «rõ»; lỗi chung không mã không ô giữ lần chờ', () => {
  const env = (status, resultCode, field = '', isDuplicate = false) => ({ status, field, message: 'm', data: resultCode === null ? null : { resultCode, isDuplicate } });
  const ok = R.readCommandOutcome(env(true, 'OK'));
  assert.deepEqual([ok.ok, ok.settled, ok.rejected, ok.duplicate], [true, true, false, false]);
  assert.equal(R.readCommandOutcome(env(true, 'ERR-DUP')).duplicate, true);
  assert.equal(R.readCommandOutcome(env(true, 'OK', '', true)).duplicate, true);
  const stale = R.readCommandOutcome(env(false, 'ERR-STATE'));
  assert.deepEqual([stale.settled, stale.rejected], [true, false]);
  for (const e of [env(false, 'ERR-BUSY'), env(false, 'CONFIRM_CLOSE_REQUIRED'), env(false, null, 'TemplateNo')]) assert.equal(R.readCommandOutcome(e).rejected, true);
  const generic = R.readCommandOutcome({ status: false, message: 'lỗi' });
  assert.deepEqual([generic.settled, generic.rejected], [false, false]);
  const nothing = R.readCommandOutcome(null);
  assert.deepEqual([nothing.ok, nothing.settled, nothing.rejected], [false, false, false]);
});

test('(c) ERR-DUP chỉ được coi là «đúng lần này» khi: chính nơi này gửi lại, cùng nội dung, không mang khoá, bản máy chủ khớp', () => {
  const own = { requestId: 'a', ownRepeat: true, sameContent: true };
  assert.equal(R.isSameDuplicate(own, false, true), true);
  assert.equal(R.isSameDuplicate({ ...own, ownRepeat: false }, false, true), false);
  assert.equal(R.isSameDuplicate({ ...own, sameContent: false }, false, true), false);
  assert.equal(R.isSameDuplicate(own, true, true), false);
  assert.equal(R.isSameDuplicate(own, false, false), false);
});

test('vòng «Lưu thiết lập» sau mỗi await (A-145, lessons #25): huỷ trang ⇒ dừng trước tiên; khách sạn khác ⇒ hotelChanged; hộp «Bỏ thay đổi?» mở ⇒ asking; còn lại đi tiếp', () => {
  const go = { destroyed: false, shownHotel: 3, currentHotel: 3, asking: false };
  assert.equal(U.settingSaveStop(go), null);
  assert.equal(U.settingSaveStop({ ...go, currentHotel: 4 }), 'hotelChanged');
  assert.equal(U.settingSaveStop({ ...go, asking: true }), 'asking');
  assert.equal(U.settingSaveStop({ ...go, destroyed: true, currentHotel: 4, asking: true }), 'destroyed', 'trang đã huỷ: dừng im lặng, không báo');
  assert.equal(U.settingSaveStop({ ...go, currentHotel: 4, asking: true }), 'hotelChanged', 'khách sạn đổi được báo trước câu hỏi rời trang');
  assert.equal(U.settingSaveStop({ ...go, shownHotel: null, currentHotel: 0 }), null, 'chưa biết đơn vị ≡ 0 (cùng quy ước sameHotel)');
  assert.equal(U.settingSaveStop({ ...go, shownHotel: null, currentHotel: 5 }), 'hotelChanged');
});
