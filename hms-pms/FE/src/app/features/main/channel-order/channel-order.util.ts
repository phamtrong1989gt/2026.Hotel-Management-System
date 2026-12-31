// channel-order.util.ts — HÀM THUẦN của màn «Đơn từ Hotel Link» (F-16-06, F-16-07): pill trạng thái, việc được làm trên đơn (R-16-07-14…18), kết quả của một lệnh, tình trạng nhận đơn, chữ tiền / ngày.
// Không Angular lúc chạy (test `scripts/tests/channel-order-util.test.mjs`).
import { formatMoneyVi } from '@core/utils/money.util';
import { ACK_STATE, ORDER_MODE, ORDER_STATUS as S, ORDER_TYPE as T } from './channel-order.model';
import type { ChannelOrderDetailDTO, ChannelOrderDTO, ChannelOrderExtraDTO, ChannelOrderPerms, ChannelOrderStatusDTO } from './channel-order.model';
import type { DialogHeaderAction } from '@ui/dialogs/dialog-header/dialog-header.component';

export const ORDER_STATUS_PILL = {
  [S.Pending]: { text: 'Chờ áp', textKey: 'channel-order.statuses.0', icon: 'hourglass_empty', color: 'info' as const },
  [S.Applied]: { text: 'Đã vào đặt phòng', textKey: 'channel-order.statuses.1', icon: 'task_alt', color: 'success' as const },
  [S.NeedAction]: { text: 'Cần xử lý', textKey: 'channel-order.statuses.2', icon: 'pending_actions', color: 'warn' as const },
  [S.Failed]: { text: 'Lỗi', textKey: 'channel-order.statuses.3', icon: 'error', color: 'error' as const },
  [S.Handled]: { text: 'Đã xử lý tay', textKey: 'channel-order.statuses.4', icon: 'done_all', color: 'muted' as const },
  [S.TestOnly]: { text: 'Chạy thử', textKey: 'channel-order.statuses.5', icon: 'science', color: 'info' as const },
  [S.Ignored]: { text: 'Bỏ qua', textKey: 'channel-order.statuses.6', icon: 'block', color: 'muted' as const },
  [S.Superseded]: { text: 'Đã có bản mới hơn', textKey: 'channel-order.statuses.7', icon: 'history', color: 'muted' as const },
};

export const ORDER_TYPE_PILL = {
  [T.New]: { text: 'Mới', textKey: 'channel-order.types.1', icon: 'add_circle', color: 'info' as const },
  [T.Modify]: { text: 'Sửa', textKey: 'channel-order.types.2', icon: 'edit', color: 'warn' as const },
  [T.Cancel]: { text: 'Huỷ', textKey: 'channel-order.types.3', icon: 'cancel', color: 'muted' as const },
};

/** Chip / ô lọc Trạng thái: đơn vướng trước (đơn «Đã có bản mới hơn» không đếm, không lọc). */
export const STATUS_ORDER: readonly number[] = [S.NeedAction, S.Failed, S.Applied, S.Handled, S.Ignored, S.TestOnly];
export const TYPE_ORDER: readonly number[] = [T.New, T.Modify, T.Cancel];
/** Ô lọc cột Trạng thái: thêm hai trạng thái không có chip. */
export const STATUS_FILTER_ORDER: readonly number[] = [...STATUS_ORDER, S.Pending, S.Superseded];

export const statusPill = (status: number) => ORDER_STATUS_PILL[status as keyof typeof ORDER_STATUS_PILL] ?? ORDER_STATUS_PILL[S.Pending];

/** Đơn còn phải có người xử lý (máy chủ: `ChannelOrderRules.IsPending`). */
export const isPending = (row: Pick<ChannelOrderDTO, 'status'>): boolean => row.status === S.NeedAction || row.status === S.Failed;

/** «Đã xử lý tay» của đơn Mới / Sửa đòi mã đặt phòng tương ứng (R-16-07-16); đơn Huỷ thì không. */
export const needsBookingCode = (row: Pick<ChannelOrderDTO, 'type'>): boolean => row.type !== T.Cancel;

export type OrderActionKey = 'retry' | 'overbook' | 'markHandled' | 'ignore';

/** Việc được làm trên một đơn theo trạng thái và quyền. «Áp dù hết phòng» chỉ khi máy chủ báo `canOverbook`. */
export function orderActionsOf(row: Pick<ChannelOrderDTO, 'status' | 'canOverbook'>, perms: ChannelOrderPerms): Record<OrderActionKey, boolean> {
  const handle = perms.handle && isPending(row);
  return { retry: handle, markHandled: handle, ignore: handle, overbook: perms.overbook && row.canOverbook === true };
}

export interface MutationLike { ok: boolean; message?: string | null; field?: string | null; }

/** `field` = lỗi của một ô (giữ hộp); `success` / `warn` = báo rồi nạp lại (kể cả «Đơn đã được xử lý, tải lại»). */
export interface OrderOutcome { kind: 'field' | 'success' | 'warn'; message: string; field?: string; }

/** Đọc kết quả một lệnh trên đơn: bị từ chối ⇒ cảnh báo; áp xong mà chưa vào đặt phòng ⇒ cảnh báo kèm câu lý do, KHÔNG báo thành công. */
export function outcomeOf(verdict: MutationLike, data?: unknown): OrderOutcome {
  const message = (verdict.message ?? '').trim();
  if (!verdict.ok) return verdict.field ? { kind: 'field', field: verdict.field, message } : { kind: 'warn', message };
  const after = data && typeof data === 'object' ? (data as { status?: unknown; reasonMessage?: string | null }) : null;
  if (after && typeof after.status === 'number' && after.status !== S.Applied) return { kind: 'warn', message: (after.reasonMessage ?? '').trim() || message };
  return { kind: 'success', message };
}

export type NoticeKey = 'off' | 'unconfigured' | 'test' | 'pullFailed';

/** Dải báo tình trạng nhận đơn; null = đang chạy bình thường hoặc chưa biết. */
export function noticeOf(status: ChannelOrderStatusDTO | null): NoticeKey | null {
  if (!status) return null;
  if (!status.enabled) return 'off';
  if (!status.configured) return 'unconfigured';
  if (status.mode === ORDER_MODE.Test) return 'test';
  return status.lastPullOk === false ? 'pullFailed' : null;
}

/** «Kéo ngay» bấm được: chưa đọc được tình trạng thì vẫn cho bấm, máy chủ tự từ chối. */
export const canPullNow = (status: ChannelOrderStatusDTO | null): boolean => !status || (status.enabled && status.configured);

const DAY = /^(\d{4})-(\d{2})-(\d{2})/;

/** «24/12 – 26/12/2026»: năm chỉ ghi ở ngày trả, kể cả đơn qua năm. */
export function stayText(arrival: string | null | undefined, departure: string | null | undefined): string {
  const from = DAY.exec(arrival ?? '');
  const to = DAY.exec(departure ?? '');
  return from && to ? `${from[3]}/${from[2]} – ${to[3]}/${to[2]}/${to[1]}` : '';
}

/** Tiền kiểu Việt; ngoại tệ kèm mã tiền. Không có số ⇒ «—». */
export function amountText(value: number | null | undefined, currency: string | null | undefined): string {
  const text = formatMoneyVi(value ?? null, { maxDecimals: 2 });
  if (!text) return '—';
  return currency && currency !== 'VND' ? `${text} ${currency}` : text;
}

/** Mỗi dịch vụ thêm một dòng «Đón sân bay × 1 · 350.000»; thiếu số lượng / số tiền thì chỉ ghi phần có. */
export function extraLines(extras: ChannelOrderExtraDTO[] | null | undefined, currency: string | null | undefined): string[] {
  return (extras ?? []).filter((x) => !!x.name).map((x) => {
    const name = x.quantity ? `${x.name} × ${formatMoneyVi(x.quantity)}` : String(x.name);
    return x.amount ? `${name} · ${amountText(x.amount, currency)}` : name;
  });
}

export interface ChannelMoneyRow { key: string; value: string; }

const ZERO_TEXT = /^0+([.,]0+)?$/;

/** Khối «Tiền từ kênh»: Tổng tiền luôn hiện; ô khác chỉ hiện khi có giá trị (0 và rỗng thì ẩn). `discount`, `payAtHotel` là chữ kênh gửi. */
export function channelMoneyRows(order: Pick<ChannelOrderDetailDTO, 'totalAmount' | 'currencyCode' | 'deposit' | 'taxFee' | 'taxFeeOnArrival' | 'paymentFee' | 'discount' | 'payAtHotel'>): ChannelMoneyRow[] {
  const money = (key: string, value: number | null | undefined): ChannelMoneyRow[] => (value ? [{ key, value: amountText(value, order.currencyCode) }] : []);
  const text = (key: string, value: string | null | undefined): ChannelMoneyRow[] => {
    const shown = (value ?? '').trim();
    return shown && !ZERO_TEXT.test(shown) ? [{ key, value: shown }] : [];
  };
  return [
    { key: 'moneyTotal', value: amountText(order.totalAmount, order.currencyCode) },
    ...money('deposit', order.deposit),
    ...money('taxFee', order.taxFee),
    ...money('taxFeeOnArrival', order.taxFeeOnArrival),
    ...money('paymentFee', order.paymentFee),
    ...text('discount', order.discount),
    ...text('payAtHotel', order.payAtHotel),
  ];
}

export interface OrderHeaderHandlers {
  /** Có thì hiện nút «Mở đặt phòng» (nơi gọi đã xét quyền). */
  openReservation?: () => void;
  ignore: () => void;
  markHandled: () => void;
  overbook: () => void;
  retry: () => void;
}

/** Nút đầu hộp chi tiết (màn thật và bản mẫu dùng chung): Mở đặt phòng · Bỏ qua · Đã xử lý tay · Áp dù hết phòng · Thử lại. Đơn đang chạy một việc thì khoá. */
export function orderHeaderActions(order: Pick<ChannelOrderDTO, 'status' | 'canOverbook'>, perms: ChannelOrderPerms, t: (key: string) => string, on: OrderHeaderHandlers, busy = false): DialogHeaderAction[] {
  const can = orderActionsOf(order, perms);
  const list: DialogHeaderAction[] = [];
  if (on.openReservation) list.push({ label: t('channel-order.openReservation'), icon: 'open_in_new', out: true, click: on.openReservation });
  const add = (show: boolean, key: OrderActionKey, icon: string, more: Partial<DialogHeaderAction> = {}) => {
    if (show) list.push({ label: t(`channel-order.${key}`), icon, out: true, disabled: busy, click: on[key], ...more });
  };
  add(can.ignore, 'ignore', 'block');
  add(can.markHandled, 'markHandled', 'done_all');
  add(can.overbook, 'overbook', 'hotel_class');
  add(can.retry, 'retry', 'replay', { primary: true, loading: busy });
  return list;
}

export interface DetailReply<T> { order: T | null; failed: boolean; warn: string | null; }

/** Kết quả nạp hộp chi tiết; `res` vắng = lỗi mạng. Đã có đơn trên màn thì giữ nguyên và báo, không xoá trắng. */
export function detailReply<T>(current: T | null, res: { status?: boolean; message?: string | null; data?: T | null } | null | undefined): DetailReply<T> {
  if (res?.status && res.data) return { order: res.data, failed: false, warn: null };
  return current ? { order: current, failed: false, warn: res?.message ?? '' } : { order: null, failed: true, warn: null };
}

/** Móc của hộp chi tiết cho luồng việc: đóng hộp không bỏ kết quả (chỉ bỏ khi màn danh sách đã huỷ); xong thì báo danh sách, hộp còn mở mới nạp lại. */
export function detailHooks(data: { listGone?: () => boolean; onChanged?: () => void }, closed: () => boolean, load: () => Promise<void>) {
  return {
    destroyed: (): boolean => data.listGone?.() === true,
    done: (): Promise<void> | undefined => { data.onChanged?.(); return closed() ? undefined : load(); },
  };
}

export type AckView = { kind: 'acked' | 'waiting' | 'none' };
export const ackViewOf = (state: number): AckView => ({ kind: state === ACK_STATE.Acked ? 'acked' : state === ACK_STATE.Waiting ? 'waiting' : 'none' });

/** Lý do nhập vào: bắt buộc, không toàn khoảng trắng, tối đa 200 ký tự sau khi cắt. */
export function trimmedCommand<T extends { reason?: string | null; bookingCode?: string | null }>(id: number, value: T, withBooking: boolean): { id: number; reason: string; bookingCode?: string } {
  const command = { id, reason: (value.reason ?? '').trim() };
  return withBooking ? { ...command, bookingCode: (value.bookingCode ?? '').trim() } : command;
}
