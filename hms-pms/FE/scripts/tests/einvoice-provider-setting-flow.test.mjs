// =============================================================================
// einvoice-provider-setting-flow.test.mjs — CHẠY THẬT luồng «Lưu thiết lập» của trang «Cấu hình hoá đơn điện tử» (module #33, F-09-04; A-145 — dev chốt, lessons #25):
//   chụp khách sạn lúc bấm Lưu; SAU MỖI `await` (đọc lại / PUT) khách sạn đổi ⇒ dừng + báo `hotelChanged` (không PUT giá trị của khách sạn A — kể cả «Gửi số giấy tờ người mua» — sang B),
//   trang huỷ ⇒ dừng im lặng, hộp «Bỏ thay đổi?» đang mở ⇒ không PUT; làm mới tài khoản CÙNG khách sạn ⇒ không làm gì; đổi khách sạn khi không Lưu ⇒ nạp lại ngay, đang Lưu ⇒ nạp lại khi vòng Lưu xong.
//   Cách làm (khuôn notification-setting-flow.test.mjs): lấy NGUYÊN VĂN thân các hàm `saveSetting`, `mergeLatestSetting`, `onContextChanged`, `switchHotel`, `saveStopped` từ component,
//   biên dịch bằng TypeScript thành một lớp trần, cấp hàm thuần THẬT của util (einvoice-provider.util, catalog-edit-stamp.util, request-intent.util) + rxjs thật; Angular / lõi được thay bằng đồ giả tối thiểu.
//   Giới hạn: không dựng component thật, không có trình duyệt.
//   Đột biến thử trên BẢN SAO ngoài cây git: `EINVOICE_PROVIDER_FLOW_DIR` (thư mục module) ⇒ test PHẢI đỏ (lessons #3).
//   Chạy: `node --test scripts/tests/einvoice-provider-setting-flow.test.mjs`.
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import ts from 'typescript';
import { firstValueFrom, of } from 'rxjs';
import { APP, loadTs } from './_ts-loader.mjs';
import { readFileSync as readCore } from '../../../../../0.Core/src/Core/FE/tools/fe-overlay-fs.mjs';

const DIR = process.env.EINVOICE_PROVIDER_FLOW_DIR || join(APP, 'features', 'main', 'einvoice-provider');
const SHARED = join(APP, 'features', 'shared');
const METHODS = [
  /^ {2}async saveSetting\(\)[\s\S]*?\n {2}\}/m,
  /^ {2}private async mergeLatestSetting\([\s\S]*?\n {2}\}/m,
  /^ {2}protected override onContextChanged\([\s\S]*?\n {2}\}/m,
  /^ {2}private switchHotel\(\)[\s\S]*?\n {2}\}/m,
  /^ {2}private saveStopped\([\s\S]*?\n {2}\}/m,
];

/** Mã hộp «bỏ thay đổi?» — đọc HẰNG THẬT của lõi, không chép tay. */
const LEAVE_DIALOG_ID = /export const UNSAVED_CHANGES_DIALOG_ID = '([^']+)'/.exec(
  readCore(join(APP, 'platform', 'ui', 'dialogs', 'unsaved-changes', 'unsaved-changes.guard.ts'), 'utf8'))?.[1];

let util;
let Page;
const cleanups = [];

before(async () => {
  const u = await loadTs(join(DIR, 'einvoice-provider.util.ts'));
  const stamp = await loadTs(join(SHARED, 'catalog-edit-stamp.util.ts'));
  const intent = await loadTs(join(SHARED, 'request-intent.util.ts'));
  cleanups.push(u.cleanup, stamp.cleanup, intent.cleanup);
  util = u.mod;
  assert.ok(LEAVE_DIALOG_ID, 'không đọc được UNSAVED_CHANGES_DIALOG_ID của lõi');
  const source = readFileSync(join(DIR, 'einvoice-provider.component.ts'), 'utf8').replace(/\r\n/g, '\n');
  const bodies = METHODS.map((pattern) => {
    const found = pattern.exec(source)?.[0];
    assert.ok(found, `không lấy được hàm ${pattern}`);
    return found;
  });
  const js = ts.transpileModule(`class Harness {\n${bodies.join('\n\n')}\n}`, { compilerOptions: { target: ts.ScriptTarget.ES2022, module: ts.ModuleKind.ESNext } }).outputText;
  const deps = {
    ...util, sameHotel: stamp.mod.sameHotel, readCommandOutcome: intent.mod.readCommandOutcome, firstValueFrom,
    placeServerFieldError: () => false,
    UNSAVED_CHANGES_DIALOG_ID: LEAVE_DIALOG_ID,
  };
  Page = new Function(...Object.keys(deps), `${js}\nreturn Harness;`)(...Object.values(deps));
});

after(() => cleanups.forEach((c) => c?.()));

const server = (patch = {}) => ({
  maxLinesPerInvoice: 100, maxOrdersPerInvoice: 10, lateInvoiceWarnDays: null, maxIssueAttempts: 3, retentionYears: 10, sendBuyerIdToProvider: false,
  isDefault: false, updatedDate: '2026-12-01T08:00:00', defaults: {}, ...patch,
});
const read = (dto) => ({ status: true, data: dto });
const saved = (dto) => ({ status: true, data: { resultCode: 'OK', isDuplicate: false, item: dto } });

/**
 * Trang đang hiện thiết lập của khách sạn 3; người dùng vừa BẬT «Gửi số giấy tờ người mua» và đổi số dòng tối đa thành 250.
 * `reads` / `writes`: mỗi phần tử là hàm trả phản hồi (được làm việc phụ — đổi khách sạn, huỷ trang, mở hộp rời trang — trước khi trả).
 */
function makePage({ reads = [], writes = [] } = {}) {
  const page = new Page();
  const log = [];
  const shown = server();
  const values = { ...util.settingFormValues(shown), maxLinesPerInvoice: 250, sendBuyerIdToProvider: true };
  const openIds = new Set();
  const context = { currentDepartment: 3 };
  const destroyRef = { destroyed: false };
  Object.assign(page, {
    settingHotel: 3, contextStale: false, settingSaving: false, settingNote: null, settingUnconfirmed: false, canEditSetting: true,
    setting: shown, savedSetting: util.settingFormValues(shown),
    settingIntent: { next: () => ({ requestId: 'rq-1' }), settle: () => log.push(['settle']), reject: () => log.push(['reject']) },
    destroyRef,
    roleContext: context,
    settingForm: { valid: true, getRawValue: () => ({ ...values }), patchValue: (v) => Object.assign(values, v), markAllAsTouched() {} },
    service: {
      setting: () => of(reads.shift()()),
      saveSetting: (payload) => { log.push(['put', payload]); return of(writes.shift()()); },
    },
    responseAdapter: { mutation: (r) => ({ ok: r.status, message: r.message, field: r.field }), payload: (r) => r.data },
    gSnack: { success: () => log.push(['success']), warn: (m) => log.push(['warn', m.title]) },
    dialog: { getDialogById: (id) => (openIds.has(id) ? { id } : undefined) },
    t: (key) => key,
    applySetting: () => log.push(['apply']),
    loadSetting: () => log.push(['loadSetting']),
    reloadAll: () => log.push(['reloadAll', context.currentDepartment]),
    newSettingIntent: () => ({ next: () => ({ requestId: `rq-${context.currentDepartment}` }), settle() {}, reject() {} }),
  });
  Object.defineProperty(page, 'canSaveSetting', { get: () => !page.settingSaving });
  const count = (kind) => log.filter((x) => x[0] === kind).length;
  /** Lõi đổi đơn vị của vai trò rồi phát sự kiện `account` (như role-context.service). */
  const switchTo = (hotel) => { context.currentDepartment = hotel; page.onContextChanged({ kind: 'account' }); };
  return { page, log, values, count, switchTo, destroyRef, leaveDialog: () => openIds.add(LEAVE_DIALOG_ID) };
}

test('cùng khách sạn: đọc lại một lần ⇒ PUT đủ giá trị đang sửa ⇒ báo đã lưu, đổ kết quả', async () => {
  const t = makePage({ reads: [() => read(server())], writes: [() => saved(server({ maxLinesPerInvoice: 250, sendBuyerIdToProvider: true }))] });
  await t.page.saveSetting();
  assert.equal(t.count('put'), 1);
  const payload = t.log.find((x) => x[0] === 'put')[1];
  assert.equal(payload.maxLinesPerInvoice, 250);
  assert.equal(payload.sendBuyerIdToProvider, true);
  assert.equal(t.count('success'), 1);
  assert.equal(t.count('reloadAll'), 0);
  assert.equal(t.page.settingSaving, false);
});

test('khách sạn đổi GIỮA lượt đọc lại: KHÔNG PUT, không gộp bản của khách sạn mới vào form, báo hotelChanged MỘT lần, vòng Lưu xong mới nạp lại theo khách sạn mới', async () => {
  const t = makePage({
    reads: [() => { t.switchTo(4); return read(server({ maxLinesPerInvoice: 7, maxOrdersPerInvoice: 99, sendBuyerIdToProvider: false })); }],
    writes: [() => saved(server())],
  });
  await t.page.saveSetting();
  assert.equal(t.count('put'), 0, 'giá trị của khách sạn 3 (kể cả Gửi số giấy tờ) KHÔNG được ghi sang khách sạn 4');
  assert.deepEqual(t.log.filter((x) => x[0] === 'warn'), [['warn', 'hotelChanged']]);
  assert.equal(t.values.maxLinesPerInvoice, 250);
  assert.equal(t.values.maxOrdersPerInvoice, 10, 'ô chưa chạm KHÔNG lấy giá trị của khách sạn khác (không gộp bản đọc)');
  assert.deepEqual(t.log.filter((x) => x[0] === 'reloadAll'), [['reloadAll', 4]], 'nạp lại đúng một lần, SAU khi vòng Lưu kết thúc');
  assert.equal(t.page.settingHotel, 4);
  assert.equal(t.page.contextStale, false);
  assert.equal(t.page.settingSaving, false);
});

test('khách sạn đổi trong lúc chờ PUT: không đổ kết quả của khách sạn cũ vào form, không báo «đã lưu», nạp lại theo khách sạn mới', async () => {
  const t = makePage({
    reads: [() => read(server())],
    writes: [() => { t.switchTo(4); return saved(server({ maxLinesPerInvoice: 250 })); }],
  });
  await t.page.saveSetting();
  assert.equal(t.count('put'), 1, 'PUT đã đi trước khi đổi — đúng khách sạn 3');
  assert.equal(t.count('apply'), 0);
  assert.equal(t.count('success'), 0);
  assert.equal(t.count('loadSetting'), 0);
  assert.deepEqual(t.log.filter((x) => x[0] === 'reloadAll'), [['reloadAll', 4]]);
});

test('trang bị huỷ giữa lượt đọc lại: dừng im lặng (không PUT, không báo, không nạp lại)', async () => {
  const t = makePage({ reads: [() => { t.destroyRef.destroyed = true; return read(server()); }], writes: [() => saved(server())] });
  await t.page.saveSetting();
  assert.equal(t.count('put'), 0);
  assert.equal(t.count('warn'), 0);
  assert.equal(t.count('reloadAll'), 0);
});

test('hộp «Bỏ thay đổi?» của lượt rời trang đang mở: người dùng chưa quyết ⇒ KHÔNG PUT, không báo', async () => {
  const t = makePage({ reads: [() => { t.leaveDialog(); return read(server()); }], writes: [() => saved(server())] });
  await t.page.saveSetting();
  assert.equal(t.count('put'), 0);
  assert.equal(t.count('warn'), 0);
});

test('làm mới tài khoản CÙNG khách sạn: không nạp lại, không đổi lần chờ (chữ đang sửa giữ nguyên); đổi khách sạn khi KHÔNG Lưu ⇒ nạp lại ngay', () => {
  const t = makePage();
  const intent = t.page.settingIntent;
  t.page.onContextChanged({ kind: 'account' });
  t.page.onContextChanged({ kind: 'catalog' });
  assert.equal(t.count('reloadAll'), 0);
  assert.equal(t.page.settingIntent, intent);
  assert.equal(t.page.setting !== null, true);

  t.switchTo(5);
  assert.deepEqual(t.log.filter((x) => x[0] === 'reloadAll'), [['reloadAll', 5]]);
  assert.equal(t.page.settingHotel, 5);
  assert.notEqual(t.page.settingIntent, intent, 'lần chờ theo khách sạn mới');
  assert.equal(t.page.setting, null);
});
