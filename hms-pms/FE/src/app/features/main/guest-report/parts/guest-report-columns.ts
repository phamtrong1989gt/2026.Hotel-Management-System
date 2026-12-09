// parts/guest-report-columns.ts — KHAI BÁO CỘT (`g-simple-table` của lõi) của mọi bảng module Báo cáo khách: dùng CHUNG cho màn và khung in (cùng thứ tự, cùng nhãn).
// Cột theo screens.yaml (GuestsByNationality · CancelNoShow · StayLength · ServiceUsage · GuestPayments · Orders · OrderDetail) + hai bảng tổng của F-15-18.
// Tiền: số nguyên (VND), âm giữ dấu trừ; phần trăm 1 chữ số lẻ; trung bình 2 chữ số lẻ; số lượng tối đa 3 chữ số lẻ; ô null ⇒ dấu chờ «—» của lõi (mẫu số 0 — KHÔNG «0%»).
// Cột Ghi chú (F-15-17) CHỈ ở màn — `withoutScreenOnly` bỏ khi in (OQ-M15-043, DEV CHỐT 4); cột `actions` KHÔNG vào khung in.

import type { SimpleTableColumn } from '@ui/simple-table';
import { cellDate, cellDateTime } from '@ui/table/g-cell/cell.model';
import type {
  GuestReportCancelRowDTO, GuestReportGuestRowDTO, GuestReportOrderDetailRowDTO, GuestReportOrderRowDTO, GuestReportPaymentMethodRowDTO, GuestReportPaymentRowDTO,
  GuestReportServiceUsageRowDTO, GuestReportShiftRowDTO, GuestReportStayRowDTO,
} from '../guest-report.model';

/** Chữ «Có» / «Không» đã dịch (cột cờ). */
export interface GuestReportYesNo { yes: string; no: string; }

const P = 'guest-report.col';
/** Cột tiền (VND, số nguyên). */
const money = <R>(key: string, label = key): SimpleTableColumn<R> => ({ key, label: `${P}.${label}`, type: 'number', decimals: 0 });
/** Cột đếm. */
const count = <R>(key: string, label = key): SimpleTableColumn<R> => ({ key, label: `${P}.${label}`, type: 'number', decimals: 0 });
/** Cột phần trăm (1 chữ số lẻ). */
const percent = <R>(key: string, label = key): SimpleTableColumn<R> => ({ key, label: `${P}.${label}`, type: 'number', decimals: 1 });
/** Cột trung bình (2 chữ số lẻ — R-15-16-17). */
const average = <R>(key: string, label = key): SimpleTableColumn<R> => ({ key, label: `${P}.${label}`, type: 'number', decimals: 2 });
/** Cột số lượng (tối đa 3 chữ số lẻ). */
const quantity = <R>(key: string, label = key): SimpleTableColumn<R> => ({ key, label: `${P}.${label}`, type: 'number', decimals: { min: 0, max: 3 } });
/** Cột chữ. */
const text = <R>(key: string, label = key): SimpleTableColumn<R> => ({ key, label: `${P}.${label}` });
/** Cột cờ «Có / Không» (null ⇒ trống). */
const flag = <R>(key: string, yn: GuestReportYesNo): SimpleTableColumn<R> => ({ key, label: `${P}.${key}`, align: 'center', format: (v) => (v === true ? yn.yes : v === false ? yn.no : '') });
/** Cột tác vụ (chỉ màn — nút do mẫu HTML vẽ). */
const actions = <R>(): SimpleTableColumn<R> => ({ key: 'actions', label: `${P}.actions`, align: 'center' });
const stt = <R>(): SimpleTableColumn<R> => ({ key: 'stt', type: 'stt' });

/** Khoá cột CHỈ ở màn (không in / không xuất). */
const SCREEN_ONLY = new Set(['actions', 'note']);

/** Bỏ cột chỉ ở màn (Tác vụ, Ghi chú) cho khung in. */
export function withoutScreenOnly<R>(cols: SimpleTableColumn<R>[]): SimpleTableColumn<R>[] { return cols.filter((c) => !SCREEN_ONLY.has(c.key)); }

/** M1 F-15-14: Theo quốc tịch (cột Trong nước) | Theo hạng khách (cột Nổi bật) · Số khách · Tỷ trọng (R-15-14-17, 18, 22). */
export function guestColumns(viewMode: number, yn: GuestReportYesNo): SimpleTableColumn<GuestReportGuestRowDTO>[] {
  return [
    stt(), { key: 'label', label: `${P}.${viewMode === 1 ? 'guestClass' : 'nationality'}` },
    viewMode === 1 ? flag('isHighlighted', yn) : flag('isDomestic', yn), count('guests'), percent('sharePercent'),
  ];
}

/** M2 F-15-15: Loại phòng | Nhóm nguồn khách · Đã đặt · Huỷ · Không đến · ba tỷ lệ · Phí huỷ ghi trong kỳ (R-15-15-11, 17, 18). */
export function cancelColumns(viewMode: number): SimpleTableColumn<GuestReportCancelRowDTO>[] {
  return [
    stt(), { key: 'label', label: `${P}.${viewMode === 1 ? 'partnerGroup' : 'roomType'}` }, count('booked'), count('cancelled'), count('noShow'),
    percent('cancelPercent'), percent('noShowPercent'), percent('cancelNoShowPercent'), money('cancelFee'),
  ];
}

/** M3 F-15-16: Loại phòng · Số phòng-đơn · Tổng số đêm · Số đêm TB · Tổng số khách · Số khách TB (R-15-16-13…17). */
export function stayColumns(): SimpleTableColumn<GuestReportStayRowDTO>[] {
  return [stt(), { key: 'label', label: `${P}.roomType` }, count('stays'), count('nights'), average('averageNights'), count('guests', 'guestCount'), average('averageGuests')];
}

/** M4 F-15-17: một dòng một giao dịch (R-15-17-17…21); Ghi chú CHỈ màn. */
export function usageColumns(yn: GuestReportYesNo): SimpleTableColumn<GuestReportServiceUsageRowDTO>[] {
  return [
    stt(), { key: 'dateSystem', label: `${P}.dateSystem`, cell: cellDate() }, text('bookingReference'), text('roomCode'), { key: 'guestName', label: `${P}.guestName`, ellipsis: true },
    text('serviceName'), text('serviceTypeName'), quantity('quantity'), money('price'), money('discount'), money('netAmount'), money('serviceCharge'), money('tax'), money('total'),
    flag('isNet', yn), text('transactionKind'), text('createdUserName', 'createdUser'), { key: 'note', label: `${P}.note`, ellipsis: true },
  ];
}

/** M5 F-15-18 bảng giao dịch (R-15-18-17…21): Số tiền = số đối của Total. */
export function paymentColumns(): SimpleTableColumn<GuestReportPaymentRowDTO>[] {
  return [
    stt(), { key: 'dateSystem', label: `${P}.dateSystem`, cell: cellDate() }, { key: 'createdDate', label: `${P}.createdDate`, cell: cellDateTime() }, text('bookingReference'), text('roomLabel', 'roomCode'),
    { key: 'guestName', label: `${P}.payer`, ellipsis: true }, text('serviceName', 'paymentMethod'), text('paymentKindLabel', 'paymentKind'), money('amount'), text('paymentRef'), text('shiftLabel', 'shift'),
    text('transactionKind'), text('createdUserName', 'collector'),
  ];
}

/** M5 bảng tổng theo hình thức (R-15-18-23…25). */
export function methodColumns(yn: GuestReportYesNo): SimpleTableColumn<GuestReportPaymentMethodRowDTO>[] {
  return [text('serviceName', 'paymentMethod'), flag('isCash', yn), money('payment'), money('deposit'), money('refund'), money('receivable'), money('netReceived')];
}

/** M5 bảng tiền mặt theo ca (R-15-18-26, 27). */
export function shiftColumns(): SimpleTableColumn<GuestReportShiftRowDTO>[] {
  return [text('label', 'shift'), money('cashIn'), money('cashOut'), money('netCash')];
}

/** M6 F-15-19 (R-15-19-15…21 + Trạng thái đơn — DEV CHỐT 5); Tác vụ CHỈ màn. */
export function orderColumns(): SimpleTableColumn<GuestReportOrderRowDTO>[] {
  return [
    stt(), text('bookingReference'), text('orderStatusLabel', 'orderStatus'), { key: 'guestName', label: `${P}.guestName`, ellipsis: true }, text('partnerName', 'partner'), text('roomCodes'),
    { key: 'checkIn', label: `${P}.checkIn`, cell: cellDate() }, { key: 'checkOut', label: `${P}.checkOut`, cell: cellDate() }, count('nights'),
    money('roomCharge'), money('otherServices'), money('discount'), money('total'), money('paid'), money('receivable'), money('remaining'), money('partnerDebtRemaining'), actions(),
  ];
}

/** M7 hộp chi tiết đơn (R-15-19-26, 27): Số tiền giữ DẤU LƯU. */
export function orderDetailColumns(): SimpleTableColumn<GuestReportOrderDetailRowDTO>[] {
  return [
    stt(), count('id', 'txCode'), { key: 'dateSystem', label: `${P}.dateSystem`, cell: cellDate() }, { key: 'createdDate', label: `${P}.createdDate`, cell: cellDateTime() }, text('roomCode'),
    text('serviceName'), text('group'), quantity('quantity'), money('total', 'storedAmount'), count('page'), text('transactionKind'), text('createdUserName', 'createdUser'),
  ];
}
