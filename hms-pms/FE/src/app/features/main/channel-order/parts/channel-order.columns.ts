// channel-order.columns.ts — cột và hành động dòng của danh sách «Đơn từ Hotel Link» (bản mẫu đã chốt: 12 cột vừa 1920, ghim STT · mã · khách · hành động). Màn thật và bản mẫu dùng chung.
// Ngoài: Thử lại, Xem chi tiết; menu ⋮ của đơn vướng: Áp dù hết phòng · Đã xử lý tay · Bỏ qua.
import { cellDateTime, cellMoney, cellName, cellPill, cellText, col, colAction, colStt, rowBtn } from '@ui/base/table-builders';
import type { TableColumnConfig } from '@ui/base/base-main-module.component';
import { findDateRange, findText } from '@ui/table/g-cell-find/find.model';
import type { ChannelOrderDTO, ChannelOrderPerms } from '../channel-order.model';
import { ORDER_STATUS_PILL, ORDER_TYPE_PILL, orderActionsOf } from '../channel-order.util';
import type { OrderActionKey } from '../channel-order.util';

export interface OrderColumnOptions {
  status: () => readonly { id: string | number; name: string }[];
  type: () => readonly { id: number; name: string }[];
  source: () => readonly { id: string; name: string }[];
}

/** Dựng 12 cột của danh sách; các hàm trong `options` trả danh mục ô lọc. */
export function channelOrderColumns(options: OrderColumnOptions): TableColumnConfig[] {
  return [
    colStt(),
    col('code', { label: 'channel-order.code', sortable: false, codeLength: 15, sticky: true, cell: cellText(), find: { ...findText({ maxLength: 100 }), param: 'code' } }),
    col('guestName', { label: 'channel-order.guestName', width: '140px', sortable: false, sticky: true, cell: cellName(), find: { ...findText({ maxLength: 200 }), param: 'guestName' } }),
    // WIDTH-OK: ô này vẽ nhãn KÈM lý do ngắn trên một dòng; lõi chỉ tính được phần nhãn.
    col('status', { label: 'channel-order.status', width: '274px', sortable: false, cell: cellPill(ORDER_STATUS_PILL), find: { type: 'select', items: options.status, isNumber: true, multi: true, param: 'status' } }),
    // WIDTH-OK: bề rộng của bản mẫu đã chốt (12 cột vừa khung 1920).
    col('type', { label: 'channel-order.type', width: '110px', sortable: false, cell: cellPill(ORDER_TYPE_PILL), find: { type: 'select', items: options.type, isNumber: true, param: 'type' } }),
    col('stayText', { label: 'channel-order.stay', width: '160px', sortable: false, cell: cellText(), find: { ...findDateRange({ compact: true }), param: 'arrival' } }),
    col('roomsText', { label: 'channel-order.rooms', width: '158px', sortable: false, cell: cellText() }),
    col('source', { label: 'channel-order.source', width: '120px', sortable: false, cell: cellText(), find: { type: 'select', items: options.source, param: 'source' } }),
    col('totalAmount', { label: 'channel-order.totalAmount', width: '104px', sortable: false, align: 'right', cell: cellMoney() }),
    col('reservationCode', { label: 'channel-order.reservationCode', sortable: false, codeLength: 13, cell: cellText(), find: { ...findText({ maxLength: 50 }), param: 'reservationCode' } }),
    col('receivedAt', { label: 'channel-order.receivedAt', width: '98px', sortable: false, cell: cellDateTime() }),
    // Bề rộng khai tay = 2 nút ngoài + menu ⋮: để lõi tự tính thì nút quay (chỉ hiện thay «Thử lại») bị tính thành nút thứ ba, bảng cuộn ngang ở 1920.
    colAction('114px'),
  ];
}

export type OrderRowHandlers = Record<OrderActionKey | 'view', (row: ChannelOrderDTO) => void>;

/** `perms` quyết việc nào hiện; `busy` = đơn đang chạy một việc (ẩn các việc, hiện nút quay). */
export function channelOrderRowActions(t: (key: string) => string, perms: ChannelOrderPerms, on: OrderRowHandlers, busy: (id: number) => boolean = () => false) {
  const act = (key: OrderActionKey, icon: string, label: string, out: boolean) =>
    rowBtn(icon, on[key], { label, tooltip: label, out, show: (r: ChannelOrderDTO) => orderActionsOf(r, perms)[key] && !busy(r.id) });
  const running = t('channel-order.running');
  const view = t('channel-order.viewDetail');
  return [
    act('retry', 'replay', t('channel-order.retry'), true),
    // Đơn đang chạy: thay «Thử lại» bằng nút quay, không bấm được.
    rowBtn('sync', () => undefined, { label: running, tooltip: running, out: true, class: 'is-disabled g-spin', show: (r: ChannelOrderDTO) => orderActionsOf(r, perms).retry && busy(r.id) }),
    rowBtn('visibility', on.view, { label: view, tooltip: view, out: true, readSafe: true, show: () => perms.detail }),
    act('overbook', 'hotel_class', t('channel-order.overbook'), false),
    act('markHandled', 'done_all', t('channel-order.markHandled'), false),
    act('ignore', 'block', t('channel-order.ignore'), false),
  ];
}
