// parts/revenue-report-columns.ts — KHAI BÁO CỘT (`g-simple-table` của lõi) của mọi bảng module Báo cáo doanh thu: dùng CHUNG cho màn và bản in (cùng thứ tự, cùng nhãn).
// Cột theo screens.yaml (RevenueOccupancy · RevenueAdr · RevenueRevpar · RevenueServiceRevenue · RevenueNightAudit · RevenueBySource · M2 · M6). Tiền: số nguyên (VND), âm giữ dấu trừ;
// phần trăm 1 chữ số lẻ (R-15-01-23, R-15-04-27, R-15-13-16); ô null ⇒ dấu chờ «—» của lõi (mẫu số 0 — KHÔNG «0%»). Hàng Tổng của bảng đọc theo `key` cột (máy chủ tính trên TOÀN kết quả).
// Ô tuỳ biến (số bấm được, nhãn Tạm tính, Lệch n đồng) do mẫu HTML của màn vẽ bằng `gSimpleCell`; `format` ở đây là bản CHỮ dùng cho bản in.

import type { SimpleTableColumn } from '@ui/simple-table';
import { cellDate, cellDateTime, cellPill } from '@ui/table/g-cell/cell.model';
import { RESERVATION_ROOM_STATUS } from '../revenue-report.model';
import type {
  RevenueReportAdrRowDTO, RevenueReportCheckRowDTO, RevenueReportOccupancyDetailRowDTO, RevenueReportOccupancyRowDTO, RevenueReportPaymentRowDTO, RevenueReportRevparRowDTO,
  RevenueReportSealRowDTO, RevenueReportServiceRowDTO, RevenueReportShiftRowDTO, RevenueReportSourceRowDTO, RevenueReportTransactionRowDTO, RevenueReportUnbilledRowDTO,
} from '../revenue-report.model';

/** Chữ dùng ở cột chữ của bản in (đã dịch). */
export interface RevenueReportColumnText {
  provisional: string;
  yes: string;
  no: string;
  noShift: string;
  /** «Ca {{n}}» — `{{n}}` thay bằng số ca (không `#id` trên màn — review UX 2026-12-24 S1b). */
  shift: string;
  matched: string;
  mismatched: string;
}

const P = 'revenue-report.col';
/** Cột tiền (VND, số nguyên, căn phải). */
const money = <R>(key: string, label: string): SimpleTableColumn<R> => ({ key, label: `${P}.${label}`, type: 'number', decimals: 0 });
/** Cột đếm (số nguyên). */
const count = <R>(key: string, label: string): SimpleTableColumn<R> => ({ key, label: `${P}.${label}`, type: 'number', decimals: 0 });
/** Cột phần trăm (1 chữ số lẻ). */
const percent = <R>(key: string, label: string): SimpleTableColumn<R> => ({ key, label: `${P}.${label}`, type: 'number', decimals: 1 });
/** Cột số lượng (tối đa 3 chữ số lẻ — kiểu cột nguồn decimal(18,3), R-15-04-24). */
const quantity = <R>(key: string, label: string): SimpleTableColumn<R> => ({ key, label: `${P}.${label}`, type: 'number', decimals: { min: 0, max: 3 } });
/** Cột nhãn Tạm tính (màn vẽ pill; bản in chữ). */
const provisional = <R>(t: RevenueReportColumnText): SimpleTableColumn<R> => ({ key: 'provisional', label: `${P}.provisional`, format: (v) => (v ? t.provisional : '') });

/** Pill Trạng thái phòng-đơn ở M2 (UI-15-01-15: In-house info · Checked out success). Chữ mặc định + khoá dịch (PILL-01). */
export const OCCUPANCY_DETAIL_STATUS_PILL = {
  [RESERVATION_ROOM_STATUS.Checkin]: { text: 'In-house', textKey: 'revenue-report.roomStatus.3', icon: 'login', color: 'info' as const },
  [RESERVATION_ROOM_STATUS.Checkout]: { text: 'Checked out', textKey: 'revenue-report.roomStatus.4', icon: 'logout', color: 'success' as const },
  [RESERVATION_ROOM_STATUS.Booked]: { text: 'Booked', textKey: 'revenue-report.roomStatus.1', icon: 'event', color: 'muted' as const },
};

/** M1 Công suất: Theo ngày 8 cột (STT · Ngày · Phòng khả dụng · Phòng bán · Đã đặt chưa đến · Phòng chưa bán · Công suất (%) · Số liệu); Theo loại phòng 6 cột (UI-15-01-12). */
export function occupancyColumns(viewMode: number, t: RevenueReportColumnText): SimpleTableColumn<RevenueReportOccupancyRowDTO>[] {
  if (viewMode === 1) {
    return [
      { key: 'stt', type: 'stt' },
      { key: 'label', label: `${P}.roomType` },
      count('available', 'availableNights'),
      count('sold', 'soldNights'),
      count('unsold', 'unsoldNights'),
      percent('occupancyPercent', 'occupancyPercent'),
    ];
  }
  return [
    { key: 'stt', type: 'stt' },
    { key: 'label', label: `${P}.day` },
    count('available', 'available'),
    count('sold', 'sold'),
    count('booked', 'booked'),
    count('unsold', 'unsold'),
    percent('occupancyPercent', 'occupancyPercent'),
    provisional(t),
  ];
}

/** M3 ADR: hiện mặc định 8 cột; `withParts` = thêm ba cột thành phần Tiền phòng theo ngày · Phụ phí đến sớm · Phụ phí về muộn (ẩn mặc định — có ở Xuất / In). */
export function adrColumns(withParts: boolean, t: RevenueReportColumnText, withNonLodging = false): SimpleTableColumn<RevenueReportAdrRowDTO>[] {
  return [
    { key: 'stt', type: 'stt' },
    { key: 'label', label: `${P}.period` },
    ...(withParts ? [money<RevenueReportAdrRowDTO>('roomDay', 'roomDay'), money<RevenueReportAdrRowDTO>('earlyIn', 'earlyIn'), money<RevenueReportAdrRowDTO>('lateOut', 'lateOut')] : []),
    money('roomRevenue', 'roomRevenue'),
    ...(withNonLodging ? [money<RevenueReportAdrRowDTO>('nonLodgingRevenue', 'nonLodgingRevenue')] : []),
    count('soldNights', 'soldNights'),
    money('adr', 'adr'),
    money('hourRevenue', 'hourRevenue'),
    money('discount', 'discount'),
    provisional(t),
  ];
}

/** M4 RevPAR: 8 cột hiện mặc định (Phòng-đêm bán ẩn — `withSold` bật); cột Số liệu ở cuối. */
export function revparColumns(withSold: boolean, t: RevenueReportColumnText, withNonLodging = false): SimpleTableColumn<RevenueReportRevparRowDTO>[] {
  return [
    { key: 'stt', type: 'stt' },
    { key: 'label', label: `${P}.period` },
    money('roomRevenue', 'roomRevenue'),
    ...(withNonLodging ? [money<RevenueReportRevparRowDTO>('nonLodgingRevenue', 'nonLodgingRevenue')] : []),
    count('availableNights', 'availableNights'),
    money('revpar', 'revpar'),
    ...(withSold ? [count<RevenueReportRevparRowDTO>('soldNights', 'soldNights')] : []),
    percent('occupancyPercent', 'occupancyPercent'),
    money('adr', 'adr'),
    money('discount', 'discount'),
    provisional(t),
  ];
}

/** M5 doanh thu theo nhóm dịch vụ: [Ngày khi chia theo ngày] · Loại dịch vụ (/ Dịch vụ) · [Số lượng khi Theo dịch vụ] · ba khoản · Tổng cộng · Tỷ trọng (%). */
export function serviceRevenueColumns(viewMode: number, groupByDate: boolean): SimpleTableColumn<RevenueReportServiceRowDTO>[] {
  return [
    ...(groupByDate ? [{ key: 'date', label: `${P}.day`, cell: cellDate() } as SimpleTableColumn<RevenueReportServiceRowDTO>] : []),
    { key: 'label', label: viewMode === 1 ? `${P}.serviceTypeOrService` : `${P}.serviceType` },
    ...(viewMode === 1 ? [quantity<RevenueReportServiceRowDTO>('quantity', 'quantity')] : []),
    money('netAmount', 'netAmount'),
    money('serviceCharge', 'serviceCharge'),
    money('tax', 'tax'),
    money('total', 'total'),
    percent('sharePercent', 'sharePercent'),
  ];
}

/** F-15-11 bảng «Bill chưa có hoá đơn»: 8 cột theo R-15-11-21, thứ tự dòng cố định ở máy chủ. */
export function unbilledBillColumns(): SimpleTableColumn<RevenueReportUnbilledRowDTO>[] {
  return [
    { key: 'stt', type: 'stt' },
    { key: 'bookingReference', label: `${P}.bookingReference` },
    { key: 'partnerName', label: `${P}.partnerName` },
    { key: 'completedDate', label: `${P}.completedDate`, cell: cellDate() },
    { key: 'folioName', label: `${P}.folioName` },
    count('page', 'page'),
    count('transactionCount', 'effectiveTransactionCount'),
    money('revenueTotal', 'revenueTotal'),
  ];
}

/** M9 doanh thu theo nguồn khách (KHÔNG STT — bảng tổng hợp theo nhóm; thứ tự cố định). */
export function sourceColumns(viewMode: number): SimpleTableColumn<RevenueReportSourceRowDTO>[] {
  return [
    { key: 'label', label: viewMode === 1 ? `${P}.groupOrPartner` : `${P}.partnerGroup` },
    money('revenue', 'revenue'),
    percent('revenuePercent', 'revenuePercent'),
    count('nights', 'nights'),
    percent('nightsPercent', 'nightsPercent'),
  ];
}

/** M2 chi tiết Phòng bán: 8 cột (STT · Mã đặt phòng · Phòng · Loại phòng · Ngày nhận · Ngày trả · Trạng thái · Người đặt). */
export function occupancyDetailColumns(): SimpleTableColumn<RevenueReportOccupancyDetailRowDTO>[] {
  return [
    { key: 'stt', type: 'stt' },
    { key: 'bookingReference', label: `${P}.bookingReference`, mono: true },
    { key: 'roomCode', label: `${P}.roomCode`, mono: true },
    { key: 'roomTypeName', label: `${P}.roomType`, ellipsis: true },
    { key: 'checkInTime', label: `${P}.checkInTime`, cell: cellDate() },
    { key: 'checkOutTime', label: `${P}.checkOutTime`, cell: cellDate() },
    { key: 'status', label: `${P}.status`, cell: cellPill(OCCUPANCY_DETAIL_STATUS_PILL) },
    { key: 'ordererFullName', label: `${P}.ordererFullName`, ellipsis: true },
  ];
}

/** M6 chi tiết giao dịch: 15 cột (STT · Mã · Ngày · Giờ ghi · Mã đặt phòng · Phòng · Dịch vụ · Số lượng · ba khoản · Tổng cộng · Trang · Loại giao dịch · Người ghi). */
export function serviceDetailColumns(): SimpleTableColumn<RevenueReportTransactionRowDTO>[] {
  return [
    { key: 'stt', type: 'stt' },
    { key: 'id', label: `${P}.transactionId`, mono: true },
    { key: 'dateSystem', label: `${P}.day`, cell: cellDate() },
    { key: 'createdDate', label: `${P}.createdDate`, cell: cellDateTime() },
    { key: 'bookingReference', label: `${P}.bookingReference`, mono: true },
    { key: 'roomCode', label: `${P}.roomCode`, mono: true },
    { key: 'serviceName', label: `${P}.serviceName`, ellipsis: true },
    quantity('quantity', 'quantity'),
    money('netAmount', 'netAmount'),
    money('serviceCharge', 'serviceCharge'),
    money('tax', 'tax'),
    money('total', 'total'),
    count('page', 'page'),
    { key: 'transactionKind', label: `${P}.transactionKind` },
    { key: 'createdUserName', label: `${P}.createdUser`, value: (r) => r.createdUserName || r.createdUserObject?.displayName || r.createdUser },
  ];
}

/** M7 bảng giao dịch trong ngày (screens.yaml: Mã · Giờ ghi · Mã đặt phòng · Phòng · Trang · Dịch vụ · Số lượng · Tổng cộng · Loại giao dịch · Ghi chú — Ghi chú CHỈ ở màn, decisions #14). */
export function nightAuditTransactionColumns(): SimpleTableColumn<RevenueReportTransactionRowDTO>[] {
  return [
    { key: 'stt', type: 'stt' },
    { key: 'id', label: `${P}.transactionId`, mono: true },
    { key: 'createdDate', label: `${P}.createdDate`, cell: cellDateTime() },
    { key: 'bookingReference', label: `${P}.bookingReference`, mono: true },
    { key: 'roomCode', label: `${P}.roomCode`, mono: true },
    count('page', 'page'),
    { key: 'serviceName', label: `${P}.serviceName`, ellipsis: true },
    quantity('quantity', 'quantity'),
    money('total', 'total'),
    { key: 'transactionKind', label: `${P}.transactionKind` },
    { key: 'note', label: `${P}.note`, ellipsis: true },
  ];
}

/** M7 khối (b) doanh thu theo loại dịch vụ: Loại dịch vụ · Tổng cộng · Doanh thu thuần · Phí dịch vụ · Thuế (+ hàng Tổng). */
export function nightAuditServiceColumns(): SimpleTableColumn<RevenueReportServiceRowDTO>[] {
  return [
    { key: 'label', label: `${P}.serviceType` },
    money('total', 'total'),
    money('netAmount', 'netAmount'),
    money('serviceCharge', 'serviceCharge'),
    money('tax', 'tax'),
  ];
}

/** M7 khối (c) thanh toán: Dịch vụ thanh toán · Loại · Tiền mặt · Số tiền ròng. */
export function nightAuditPaymentColumns(t: RevenueReportColumnText): SimpleTableColumn<RevenueReportPaymentRowDTO>[] {
  return [
    { key: 'label', label: `${P}.paymentService` },
    { key: 'kind', label: `${P}.paymentKind` },
    { key: 'isCash', label: `${P}.isCash`, format: (v) => (v ? t.yes : t.no) },
    money('netAmount', 'netAmount'),
  ];
}

/** M7 khối (d) theo ca: Ca · Tiền mặt thu / chi · Không tiền mặt thu / chi · Sửa sổ không có tiền thật · Số giao dịch. */
export function nightAuditShiftColumns(t: RevenueReportColumnText): SimpleTableColumn<RevenueReportShiftRowDTO>[] {
  return [
    { key: 'shiftId', label: `${P}.shift`, format: (v) => (v == null ? t.noShift : t.shift.replace('{{n}}', String(v))) },
    money('cashIn', 'cashIn'),
    money('cashOut', 'cashOut'),
    money('nonCashIn', 'nonCashIn'),
    money('nonCashOut', 'nonCashOut'),
    money('noRealCash', 'noRealCash'),
    count('transactionCount', 'transactionCount'),
  ];
}

/** M7 khối (g) kết quả kiểm: Nội dung kiểm · Mức · Số vướng · Số vướng theo người · Lý do (tên đọc được, không hiện mã NA-nn / R / W / H). */
export function nightAuditCheckColumns(): SimpleTableColumn<RevenueReportCheckRowDTO>[] {
  return [
    { key: 'checkName', label: `${P}.checkName` },
    { key: 'levelLabel', label: `${P}.checkLevel` },
    count('issueCount', 'issueCount'),
    { key: 'byUser', label: `${P}.byUser`, ellipsis: true },
    { key: 'reason', label: `${P}.reason`, ellipsis: true },
  ];
}

/** M7 khối (h) niêm phong: Chỉ tiêu · Niêm phong · Số trên báo cáo · Đối chiếu · Chênh lệch. */
export function nightAuditSealColumns(t: RevenueReportColumnText): SimpleTableColumn<RevenueReportSealRowDTO>[] {
  return [
    { key: 'label', label: `${P}.sealItem` },
    { key: 'sealed', label: `${P}.sealed`, type: 'number', decimals: { min: 0, max: 2 } },
    { key: 'reported', label: `${P}.reported`, type: 'number', decimals: { min: 0, max: 2 } },
    { key: 'matched', label: `${P}.matched`, format: (v) => (v == null ? '' : v ? t.matched : t.mismatched) },
    { key: 'difference', label: `${P}.difference`, type: 'number', decimals: { min: 0, max: 2 } },
  ];
}
