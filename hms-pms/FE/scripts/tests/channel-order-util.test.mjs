// channel-order-util.test.mjs — HÀM THUẦN và luồng việc trên đơn của màn «Đơn từ Hotel Link» (MOD-16 · F-16-06, F-16-07).
import test from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import { APP, ROOT, loadTs } from './_ts-loader.mjs';

const DIR = process.env.CHANNEL_ORDER_DIR || join(APP, 'features', 'main', 'channel-order');
const money = readFileSync(join(ROOT, '..', '..', '..', '0.Core', 'src', 'Core', 'FE', 'platform', 'core', 'utils', 'money.util.ts'), 'utf8');
const rxjs = 'export const firstValueFrom = (o: any) => new Promise((resolve, reject) => o.subscribe({ next: resolve, error: reject }));';

const { mod: u, cleanup } = await loadTs(join(DIR, 'channel-order.util.ts'), { stubs: { '@core/utils/money.util': money } });
const { mod: a, cleanup: cleanupActions } = await loadTs(join(DIR, 'channel-order.actions.ts'), {
  stubs: {
    rxjs,
    '@core/utils/money.util': money,
    './parts/channel-order-reason.dialog': 'export const openOrderReason = (dialog: any, data: any) => dialog.open(data);',
  },
});
test.after(() => { cleanup(); cleanupActions(); });

const perms = { detail: true, handle: true, overbook: true };

test('việc trên đơn: chỉ đơn Cần xử lý / Lỗi và theo quyền; «Áp dù hết phòng» chỉ khi máy chủ báo canOverbook (R-16-07-14…18)', () => {
  for (const status of [2, 3]) assert.deepEqual(u.orderActionsOf({ status, canOverbook: false }, perms), { retry: true, markHandled: true, ignore: true, overbook: false });
  for (const status of [0, 1, 4, 5, 6, 7]) assert.equal(u.orderActionsOf({ status, canOverbook: false }, perms).retry, false, String(status));
  assert.equal(u.orderActionsOf({ status: 2, canOverbook: true }, perms).overbook, true);
  assert.equal(u.orderActionsOf({ status: 2, canOverbook: true }, { ...perms, overbook: false }).overbook, false);
  assert.deepEqual(u.orderActionsOf({ status: 2, canOverbook: false }, { ...perms, handle: false }), { retry: false, markHandled: false, ignore: false, overbook: false });
});

test('kết cục của lệnh: vẫn vướng thì cảnh báo kèm câu lý do; lỗi theo ô giữ hộp; bị từ chối không ô thì cảnh báo', () => {
  assert.deepEqual(u.outcomeOf({ ok: true, message: 'Đơn đã vào đặt phòng' }, { status: 1 }), { kind: 'success', message: 'Đơn đã vào đặt phòng' });
  assert.deepEqual(u.outcomeOf({ ok: true, message: 'x' }, { status: 2, reasonMessage: 'Hết phòng' }), { kind: 'warn', message: 'Hết phòng' });
  assert.equal(u.outcomeOf({ ok: true, message: 'Sẽ tự thử lại' }, { status: 0 }).kind, 'warn');
  assert.deepEqual(u.outcomeOf({ ok: true, message: 'Đã bỏ qua đơn' }, true), { kind: 'success', message: 'Đã bỏ qua đơn' });
  assert.deepEqual(u.outcomeOf({ ok: false, message: 'Đơn đã được xử lý, tải lại' }), { kind: 'warn', message: 'Đơn đã được xử lý, tải lại' });
  assert.deepEqual(u.outcomeOf({ ok: false, message: 'Không thấy đơn đặt', field: 'BookingCode' }), { kind: 'field', field: 'BookingCode', message: 'Không thấy đơn đặt' });
});

test('mã đặt phòng: đơn Mới / Sửa bắt buộc, đơn Huỷ không gửi (R-16-07-16)', () => {
  assert.equal(u.needsBookingCode({ type: 1 }), true);
  assert.equal(u.needsBookingCode({ type: 2 }), true);
  assert.equal(u.needsBookingCode({ type: 3 }), false);
  assert.deepEqual(u.trimmedCommand(5, { reason: ' a ', bookingCode: ' BK1 ' }, true), { id: 5, reason: 'a', bookingCode: 'BK1' });
  assert.deepEqual(u.trimmedCommand(5, { reason: 'a', bookingCode: 'BK1' }, false), { id: 5, reason: 'a' });
});

test('tình trạng nhận đơn: tắt, chưa cấu hình, chạy thử, lỗi kéo; «Kéo ngay» khoá khi tắt / chưa cấu hình', () => {
  const ok = { enabled: true, configured: true, mode: 1, lastPullOk: true };
  assert.equal(u.noticeOf(null), null);
  assert.equal(u.noticeOf(ok), null);
  assert.equal(u.noticeOf({ ...ok, enabled: false, configured: false }), 'off');
  assert.equal(u.noticeOf({ ...ok, configured: false }), 'unconfigured');
  assert.equal(u.noticeOf({ ...ok, mode: 0 }), 'test');
  assert.equal(u.noticeOf({ ...ok, lastPullOk: false }), 'pullFailed');
  assert.equal(u.canPullNow(null), true);
  assert.equal(u.canPullNow(ok), true);
  assert.equal(u.canPullNow({ ...ok, enabled: false }), false);
  assert.equal(u.canPullNow({ ...ok, configured: false }), false);
});

test('chữ: Nhận – Trả chỉ ghi năm ở ngày trả; tiền kiểu Việt, ngoại tệ kèm mã', () => {
  assert.equal(u.stayText('2026-12-31T00:00:00', '2027-01-02T00:00:00'), '31/12 – 02/01/2027');
  assert.equal(u.stayText(null, '2027-01-02'), '');
  assert.equal(u.amountText(3700000, 'VND'), '3.700.000');
  assert.equal(u.amountText(85.5, 'USD'), '85,5 USD');
  assert.equal(u.amountText(null, 'USD'), '—');
});

/** Máy chủ, hộp và thông báo giả cho `ChannelOrderActions`. */
function harness({ reply, dialogReply, running, hooks } = {}) {
  const log = { toasts: [], done: 0, calls: [], dialogs: [] };
  const state = { destroyed: false, department: 1 };
  let release;
  const command = (name) => (body) => { log.calls.push([name, body]); return name; };
  const service = {
    retry: (id) => { log.calls.push(['retry', id]); return { subscribe: ({ next }) => { release = () => next(reply); } }; },
    markHandled: command('markHandled'),
    ignore: command('ignore'),
    applyOverbook: command('applyOverbook'),
  };
  const actions = new a.ChannelOrderActions({
    running,
    service,
    dialog: { open: (data) => { log.dialogs.push(data); return { subscribe: (fn) => { log.close = fn; if (dialogReply) { data.send({ reason: 'x' }); fn(dialogReply); } } }; } },
    snack: { success: (x) => log.toasts.push(['success', x.title]), warn: (x) => log.toasts.push(['warn', x.title]) },
    translate: { instant: (key) => key },
    adapter: { mutation: (r) => ({ ok: r.status, message: r.message, field: r.field }), payload: (r) => r.data },
    surfaced: { consume: () => false },
    destroyed: () => state.destroyed,
    department: () => state.department,
    done: () => { log.done++; },
    ...hooks,
  });
  return { actions, log, state, release: () => release() };
}

test('Thử lại: bấm lại khi đang chạy không gửi hai lần; đơn vẫn vướng thì cảnh báo rồi nạp lại', async () => {
  const h = harness({ reply: { status: true, message: 'x', data: { status: 2, reasonMessage: 'Hết phòng' } } });
  const first = h.actions.retry({ id: 7 });
  const second = h.actions.retry({ id: 7 });
  h.release();
  await Promise.all([first, second]);
  assert.equal(h.log.calls.length, 1);
  assert.deepEqual(h.log.toasts, [['warn', 'Hết phòng']]);
  assert.equal(h.log.done, 1);
  assert.equal(h.actions.busy(7), false);
});

test('Thử lại: kết quả về sau khi đổi khách sạn hoặc rời màn thì bỏ', async () => {
  for (const change of [(s) => { s.department = 2; }, (s) => { s.destroyed = true; }]) {
    const h = harness({ reply: { status: true, message: 'ok', data: { status: 1 } } });
    const pending = h.actions.retry({ id: 7 });
    change(h.state);
    h.release();
    await pending;
    assert.deepEqual(h.log.toasts, []);
    assert.equal(h.log.done, 0);
  }
});

const tick = () => new Promise((resolve) => setImmediate(resolve));

test('ba việc có hộp lý do: hộp gọi đúng lệnh với đúng thân (đơn Mới / Sửa kèm mã đặt phòng, đơn Huỷ không)', async () => {
  const h = harness();
  const typed = { reason: '  đã gọi khách ', bookingCode: ' BK-1 ' };
  const send = async (run) => { run(); h.log.dialogs.at(-1).send(typed); await tick(); };
  await send(() => h.actions.markHandled({ id: 1, type: 1, code: 'A' }));
  await send(() => h.actions.markHandled({ id: 2, type: 3, code: 'B' }));
  await send(() => h.actions.ignore({ id: 3, type: 1, code: 'C' }));
  await send(() => h.actions.overbook({ id: 4, type: 1, code: 'D', reasonMessage: 'Hết phòng' }));
  assert.deepEqual(h.log.calls, [
    ['markHandled', { id: 1, reason: 'đã gọi khách', bookingCode: 'BK-1' }],
    ['markHandled', { id: 2, reason: 'đã gọi khách' }],
    ['ignore', { id: 3, reason: 'đã gọi khách' }],
    ['applyOverbook', { id: 4, reason: 'đã gọi khách' }],
  ]);
  assert.deepEqual(h.log.dialogs.map((d) => [d.key, d.needsBooking]), [['markHandled', true], ['markHandled', false], ['ignore', false], ['overbook', false]]);
  const typing = harness();
  typing.actions.ignore({ id: 9, type: 1, code: 'E' });
  assert.equal(typing.actions.busy(9), false, 'đang gõ lý do thì chưa khoá');
  await typing.log.close(undefined);
  assert.equal(typing.log.done, 0, 'đóng hộp không gửi thì không nạp lại');

  const lost = harness();
  lost.actions.ignore({ id: 9, type: 1, code: 'E' });
  lost.log.dialogs.at(-1).send(typed);
  assert.equal(lost.actions.busy(9), true, 'đã gửi thì khoá');
  await lost.log.close(undefined);
  assert.deepEqual([lost.log.toasts.length, lost.log.done, lost.actions.busy(9)], [0, 1, false], 'đã gửi mà mất phản hồi: đóng hộp thì nạp lại');

  const sent = harness({ dialogReply: { kind: 'success', message: 'Đã đánh dấu xử lý tay' } });
  sent.actions.markHandled({ id: 1, type: 1, code: 'A' });
  await tick();
  assert.deepEqual(sent.log.toasts, [['success', 'Đã đánh dấu xử lý tay']]);
  assert.equal(sent.log.done, 1);
});

test('đóng hộp chi tiết khi lệnh còn chạy: vẫn báo kết cục và báo danh sách, không nạp lại hộp đã đóng; rời màn thì bỏ', async () => {
  for (const [listGone, toasts, changed] of [[false, 1, 1], [true, 0, 0]]) {
    const seen = { closed: false, changed: 0, loads: 0 };
    const hooks = u.detailHooks({ listGone: () => listGone, onChanged: () => seen.changed++ }, () => seen.closed, async () => { seen.loads++; });
    const h = harness({ reply: { status: true, message: 'ok', data: { status: 1 } }, hooks });
    const pending = h.actions.retry({ id: 7 });
    seen.closed = true;
    h.release();
    await pending;
    assert.deepEqual([h.log.toasts.length, seen.changed, seen.loads], [toasts, changed, 0]);
  }
});

test('khoá chung giữa danh sách và hộp: một đơn chỉ một lệnh, khoá giữ tới khi nạp lại xong', async () => {
  const running = new a.OrderRunning();
  const released = [];
  running.onRelease((id) => released.push(id));
  let loaded;
  const reply = { status: true, message: 'ok', data: { status: 1 } };
  const detail = harness({ running, reply, hooks: { done: () => new Promise((resolve) => { loaded = resolve; }) } });
  const list = harness({ running, reply });
  const pending = detail.actions.retry({ id: 7 });
  await list.actions.retry({ id: 7 });
  list.actions.ignore({ id: 7, type: 1, code: 'A' });
  assert.equal(list.log.calls.length + list.log.dialogs.length, 0);
  detail.release();
  await tick();
  assert.equal(list.actions.busy(7), true, 'đang nạp lại thì còn khoá');
  assert.deepEqual(released, []);
  loaded();
  await pending;
  assert.equal(list.actions.busy(7), false);
  assert.deepEqual(released, [7]);
});

test('nạp lại hộp chi tiết mà bị từ chối / lỗi mạng: giữ nội dung và báo; lần đầu thì hiện khung lỗi', () => {
  assert.deepEqual(u.detailReply(null, { status: true, data: 'mới' }), { order: 'mới', failed: false, warn: null });
  assert.deepEqual(u.detailReply('cũ', { status: false, message: 'Không tìm thấy đơn' }), { order: 'cũ', failed: false, warn: 'Không tìm thấy đơn' });
  assert.deepEqual(u.detailReply('cũ', null), { order: 'cũ', failed: false, warn: '' });
  assert.deepEqual(u.detailReply(null, { status: false, message: 'x' }), { order: null, failed: true, warn: null });
  assert.deepEqual(u.detailReply(null, undefined), { order: null, failed: true, warn: null });
});

test('khối tiền từ kênh: Tổng tiền luôn hiện; 0 và rỗng thì ẩn; kèm mã ngoại tệ; chữ kênh gửi giữ nguyên', () => {
  const empty = { totalAmount: 0, currencyCode: 'VND', deposit: 0, taxFee: null, taxFeeOnArrival: undefined, paymentFee: 0, discount: '  ', payAtHotel: '0' };
  assert.deepEqual(u.channelMoneyRows(empty), [{ key: 'moneyTotal', value: '0' }]);
  const full = { totalAmount: 171, currencyCode: 'USD', deposit: 10, taxFee: 2.5, taxFeeOnArrival: 1, paymentFee: 3, discount: '10%', payAtHotel: 'Yes' };
  assert.deepEqual(u.channelMoneyRows(full).map((r) => [r.key, r.value]), [
    ['moneyTotal', '171 USD'], ['deposit', '10 USD'], ['taxFee', '2,5 USD'], ['taxFeeOnArrival', '1 USD'], ['paymentFee', '3 USD'], ['discount', '10%'], ['payAtHotel', 'Yes'],
  ]);
  assert.deepEqual(u.extraLines([{ name: 'Đón sân bay', quantity: 1, amount: 350000 }, { name: 'Ăn sáng', quantity: null, amount: 0 }, { name: null, quantity: 2 }], 'VND'), ['Đón sân bay × 1 · 350.000', 'Ăn sáng']);
});

test('nút đầu hộp chi tiết: theo trạng thái và quyền; đang chạy thì khoá', () => {
  const on = { ignore() {}, markHandled() {}, overbook() {}, retry() {} };
  const icons = (order, p, handlers = on, busy = false) => u.orderHeaderActions(order, p, (k) => k, handlers, busy).map((x) => x.icon);
  assert.deepEqual(icons({ status: 2, canOverbook: true }, perms), ['block', 'done_all', 'hotel_class', 'replay']);
  assert.deepEqual(icons({ status: 1, canOverbook: false }, perms, { ...on, openReservation() {} }), ['open_in_new']);
  assert.deepEqual(icons({ status: 2, canOverbook: true }, { ...perms, handle: false, overbook: false }), []);
  const locked = u.orderHeaderActions({ status: 2, canOverbook: true }, perms, (k) => k, on, true);
  assert.ok(locked.every((x) => x.disabled === true) && locked.at(-1).loading === true);
});

test('hành động dòng: đơn đang chạy thì ẩn các việc, hiện nút quay không bấm được', async () => {
  const builders = 'export const rowBtn = (icon: any, click: any, opts: any = {}) => ({ icon, click, ...opts }); export const col = () => ({}); export const colAction = col; export const colStt = col; '
    + 'export const cellDateTime = col; export const cellMoney = col; export const cellName = col; export const cellPill = col; export const cellText = col;';
  const { mod: c, cleanup: done } = await loadTs(join(DIR, 'parts', 'channel-order.columns.ts'), {
    stubs: { '@ui/base/table-builders': builders, '@ui/table/g-cell-find/find.model': 'export const findDateRange = () => ({}); export const findText = findDateRange;', '@core/utils/money.util': money },
  });
  const row = { id: 7, status: 2, canOverbook: true };
  const shown = (busy) => c.channelOrderRowActions((k) => k, perms, {}, () => busy).filter((x) => x.show(row)).map((x) => x.icon);
  assert.deepEqual(shown(false), ['replay', 'visibility', 'hotel_class', 'done_all', 'block']);
  assert.deepEqual(shown(true), ['sync', 'visibility']);
  assert.match(c.channelOrderRowActions((k) => k, perms, {}).find((x) => x.icon === 'sync').class, /is-disabled/);
  done();
});

test('service: mỗi lệnh đúng đường và thân', async () => {
  const { mod: s, cleanup: done } = await loadTs(join(DIR, 'channel-order.service.ts'), {
    stubs: {
      '@angular/core': 'export const Injectable = () => (target: any) => target;',
      '@angular/common/http': 'export class HttpClient {}',
      rxjs: 'export class Observable {}',
      '@core/services/settings.service': 'export class AppClientSettings {}',
      '@core/services/app.common.service': 'export class AppCommonService {}',
      '@core/models/app.model': '',
      '@core/base/base-crud.service': 'export class BaseCrudService { constructor(public http: any, public appCommon: any, public url: string) {} applyDefaultPipe(x: any) { return x; } applyMutationPipe(x: any) { return x; } }',
    },
  });
  const sent = [];
  const http = { get: (url) => sent.push(['GET', url]), post: (url, body) => sent.push(['POST', url, body]) };
  const service = new s.ChannelOrderService(http, { settings: { serverAPI: '' } }, { getHeaders: (p) => p });
  service.count(); service.status(); service.detail(5); service.pullNow(); service.retry(5);
  service.markHandled({ id: 5, reason: 'r', bookingCode: 'b' }); service.ignore({ id: 5, reason: 'r' }); service.applyOverbook({ id: 5, reason: 'r' });
  const base = '/api/main/ChannelOrder';
  assert.deepEqual(sent, [
    ['GET', base + '/Count'], ['GET', base + '/GetStatus'], ['GET', base + '/GetById/5'], ['POST', base + '/PullNow', {}], ['POST', base + '/Retry', { id: 5 }],
    ['POST', base + '/MarkHandled', { id: 5, reason: 'r', bookingCode: 'b' }], ['POST', base + '/Ignore', { id: 5, reason: 'r' }], ['POST', base + '/ApplyOverbook', { id: 5, reason: 'r' }],
  ]);
  done();
});
