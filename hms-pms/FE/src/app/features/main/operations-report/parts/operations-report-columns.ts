// parts/operations-report-columns.ts — KHAI BÁO CỘT (`g-simple-table` của lõi) của mọi bảng module Báo cáo vận hành: dùng CHUNG cho màn và bản in (cùng thứ tự, cùng nhãn).
// Cột theo screens.yaml (OperationsLedger ×3 · OperationsArrivalDeparture · OperationsDailyFlash · OperationsStock · OperationsDashboard · OperationsInternalControl ×2 · M2 · M3 · M5 · M8).
// Tiền: số nguyên (VND), âm giữ dấu trừ; phần trăm 1 chữ số lẻ; số lượng tối đa 3 chữ số lẻ (decimal(18,3)); ô null ⇒ dấu chờ «—» của lõi (mẫu số 0 — KHÔNG «0%»).
// Hàng Tổng đọc theo `key` cột (máy chủ tính trên TOÀN kết quả). Ô bấm được / nút tác vụ do mẫu HTML của màn vẽ bằng `gSimpleCell`; cột `actions` KHÔNG vào bản in.

import type { SimpleTableColumn } from '@ui/simple-table';
import { cellDate, cellDateTime } from '@ui/table/g-cell/cell.model';
import type {
  OperationsReportArrivalGroupRowDTO, OperationsReportArrivalRowDTO, OperationsReportCityLedgerDetailRowDTO, OperationsReportCityLedgerRowDTO, OperationsReportDepositBillDTO,
  OperationsReportDepositRowDTO, OperationsReportGuestLedgerRowDTO, OperationsReportInternalControlRowDTO, OperationsReportInternalStockRowDTO, OperationsReportStockMovementRowDTO,
  OperationsReportStockRowDTO, OperationsReportTomorrowRowDTO, OperationsReportTopServiceDTO,
} from '../operations-report.model';
import { stockLevelTone, userText } from '../operations-report.util';

/** Chữ dùng ở cột chữ (đã dịch). */
export interface OperationsReportColumnText {
  /** «Vượt {{n}} phòng» — `{{n}}` thay bằng số. */
  overbooked: string;
}

const P = 'operations-report.col';
/** Cột tiền (VND, số nguyên, căn phải). */
const money = <R>(key: string, label = key): SimpleTableColumn<R> => ({ key, label: `${P}.${label}`, type: 'number', decimals: 0 });
/** Cột đếm (số nguyên). */
const count = <R>(key: string, label = key): SimpleTableColumn<R> => ({ key, label: `${P}.${label}`, type: 'number', decimals: 0 });
/** Cột phần trăm (1 chữ số lẻ). */
const percent = <R>(key: string, label = key): SimpleTableColumn<R> => ({ key, label: `${P}.${label}`, type: 'number', decimals: 1 });
/** Cột số lượng (tối đa 3 chữ số lẻ). */
const quantity = <R>(key: string, label = key): SimpleTableColumn<R> => ({ key, label: `${P}.${label}`, type: 'number', decimals: { min: 0, max: 3 } });
/** Cột chữ. */
const text = <R>(key: string, label = key): SimpleTableColumn<R> => ({ key, label: `${P}.${label}` });
/** Bề rộng cột Khách (máy chủ trả tối đa 3 tên; một dòng, dài thì «…» kèm tooltip). Cột `ellipsis` PHẢI khai `width`: ô cắt chữ của lõi không tự đẩy cột rộng ra, thiếu thì cột chỉ bằng tiêu đề «Khách» và một tên cũng bị cắt. 14rem vừa hai tên. */
const GUESTS_WIDTH = '14rem';
/** Cột tác vụ (chỉ màn — nút do mẫu HTML vẽ). */
const actions = <R>(): SimpleTableColumn<R> => ({ key: 'actions', label: `${P}.actions`, align: 'center' });
const stt = <R>(): SimpleTableColumn<R> => ({ key: 'stt', type: 'stt' });

/** Bỏ cột tác vụ (bản in / tệp — R-15-05-45). */
export function withoutActions<R>(cols: SimpleTableColumn<R>[]): SimpleTableColumn<R>[] { return cols.filter((c) => c.key !== 'actions'); }

/** Thẻ Guest Ledger (UI-15-05-11, R-15-05-17): STT · Mã đặt phòng · Folio · Trang · Khách · Người đặt · Đối tác · Ngày nhận · Ngày trả · Dư nợ · Dư có · Tác vụ (Mở Folio). */
export function guestLedgerColumns(): SimpleTableColumn<OperationsReportGuestLedgerRowDTO>[] {
  return [
    stt(), text('bookingReference'), text('folioName', 'folio'), count('page'), { key: 'guests', label: `${P}.guests`, width: GUESTS_WIDTH, ellipsis: true },
    text('ordererFullName'), text('partnerName'), { key: 'checkInTime', label: `${P}.checkInTime`, cell: cellDate() }, { key: 'checkOutTime', label: `${P}.checkOutTime`, cell: cellDate() },
    money('debit'), money('credit'), actions(),
  ];
}

/** Thẻ Tiền cọc nhận trước (R-15-05-25): STT · Mã đặt phòng · Người đặt · Đối tác · Ngày nhận sớm nhất · Số phòng-đơn · Số bill có cọc · Tiền cọc (bấm ⇒ M2) · Dư nợ chưa nhận phòng · Tác vụ. */
export function depositColumns(): SimpleTableColumn<OperationsReportDepositRowDTO>[] {
  return [
    stt(), text('bookingReference'), text('ordererFullName'), text('partnerName'), { key: 'earliestCheckIn', label: `${P}.earliestCheckIn`, cell: cellDate() },
    count('roomCount'), count('depositBillCount'), money('deposit'), money('unpaidDebit'), actions(),
  ];
}

/** Thẻ City Ledger (R-15-05-28…30): STT · Đối tác · Nhóm nguồn khách · Số đơn · Số giao dịch · Công nợ phải thu (bấm ⇒ M3) · bốn thẻ tuổi nợ · Dư chưa phân bổ · Ngày cũ nhất · Ngày gần nhất. */
export function cityLedgerColumns(): SimpleTableColumn<OperationsReportCityLedgerRowDTO>[] {
  return [
    stt(), text('partnerName'), text('partnerGroupName'), count('reservationCount'), count('transactionCount'), money('debt'),
    money('age0To30'), money('age31To60'), money('age61To90'), money('ageOver90'), money('unallocated'),
    { key: 'oldestDate', label: `${P}.oldestDate`, cell: cellDate() }, { key: 'latestDate', label: `${P}.latestDate`, cell: cellDate() },
  ];
}

/** M2 bill có cọc (R-15-05-26): STT · Folio · Trang · Tiền cọc. */
export function depositBillColumns(): SimpleTableColumn<OperationsReportDepositBillDTO>[] {
  return [stt(), text('folioName', 'folio'), count('page'), money('deposit')];
}

/** M3 đơn còn nợ (R-15-05-37): STT · Mã đặt phòng · Số giao dịch còn nợ · Phần còn nợ · Ngày công nợ cũ nhất. */
export function cityLedgerDetailColumns(): SimpleTableColumn<OperationsReportCityLedgerDetailRowDTO>[] {
  return [stt(), text('bookingReference'), count('transactionCount', 'openTransactionCount'), money('outstanding'), { key: 'oldestDate', label: `${P}.oldestDate`, cell: cellDate() }];
}

/**
 * Khách đến và đi chế độ thường (M4 / M5 — R-15-06-19, 20): STT · Mã đặt phòng · Người đặt · Đối tác · Phòng · Loại phòng · Nhận · Trả · Số đêm · Trạng thái (dòng việc còn lại tô cảnh báo) ·
 * Khách · Số khách · Buồng phòng (chỉ thẻ Khách đến khi máy chủ bật) · Số dư Folio · Bill khác 0 (chỉ thẻ Khách đi) · Tác vụ (Mở đơn).
 */
export function arrivalColumns(tab: number, showHousekeeping: boolean, withActions = true): SimpleTableColumn<OperationsReportArrivalRowDTO>[] {
  const departures = tab === 1;
  return [
    stt(), text('bookingReference'), text('ordererFullName'), text('partnerName'), text('roomCode'), text('roomTypeName'),
    { key: 'checkInTime', label: `${P}.checkInTime`, cell: cellDateTime() }, { key: 'checkOutTime', label: `${P}.checkOutTime`, cell: cellDateTime() }, count('nights'),
    { key: 'statusLabel', label: `${P}.status`, cellTone: (_v, row) => (row.highlight ? 'warn' : null) },
    { key: 'guests', label: `${P}.guests`, width: GUESTS_WIDTH, ellipsis: true }, count('guestCount'),
    ...(!departures && showHousekeeping ? [text<OperationsReportArrivalRowDTO>('housekeeping')] : []),
    ...(departures ? [money<OperationsReportArrivalRowDTO>('folioBalance'), count<OperationsReportArrivalRowDTO>('nonZeroBills')] : []),
    ...(withActions ? [actions<OperationsReportArrivalRowDTO>()] : []),
  ];
}

/** Khách đến và đi khi Gom theo đơn (R-15-06-23): STT · Mã đặt phòng · Người đặt · Đối tác · Số phòng-đơn · Số khách · Ngày (nhận sớm nhất / trả muộn nhất) · Trạng thái tổng hợp · Số dư Folio (Khách đi) · Tác vụ. */
export function arrivalGroupColumns(tab: number): SimpleTableColumn<OperationsReportArrivalGroupRowDTO>[] {
  return [
    stt(), text('bookingReference'), text('ordererFullName'), text('partnerName'), count('roomCount'), count('guestCount'),
    { key: 'date', label: `${P}.${tab === 1 ? 'latestCheckOut' : 'earliestCheckIn'}`, cell: cellDate() }, text('statusSummary'),
    ...(tab === 1 ? [money<OperationsReportArrivalGroupRowDTO>('folioBalance')] : []), actions(),
  ];
}

/** Top 5 dịch vụ (R-15-07-19 — KHÔNG cột Số lượng, decisions #13): STT · Mã · Tên dịch vụ · Doanh thu. */
export function topServiceColumns(): SimpleTableColumn<OperationsReportTopServiceDTO>[] {
  return [stt(), text('code', 'serviceCode'), text('name', 'serviceName'), money('total', 'revenue')];
}

/**
 * Tồn kho (R-15-09-10…17 — KHÔNG hàng Tổng): STT · Mã · Sản phẩm · Kho (chỉ khi ô Kho có chọn) · Đơn vị · Tồn đầu kỳ · Nhập · Xuất · Điều chỉnh · Tồn cuối kỳ (bấm ⇒ M8) · Tối thiểu · Tối đa · Cảnh báo.
 */
export function stockColumns(byWarehouse: boolean): SimpleTableColumn<OperationsReportStockRowDTO>[] {
  return [
    stt(), text('productCode'), text('productName'), ...(byWarehouse ? [text<OperationsReportStockRowDTO>('warehouseName')] : []), text('unitName'),
    quantity('opening'), quantity('import'), quantity('export'), quantity('adjustment'), quantity('closing'), quantity('minimumInventory'), quantity('maximumInventory'),
    { key: 'levelLabel', label: `${P}.levelLabel`, cellTone: (_v, row) => stockLevelTone(row.level) },
  ];
}

/** M8 biến động kho (R-15-09-22, 23): STT · Ngày · Loại · Kho · Số lượng · Giao dịch liên kết · Người ghi · Thời điểm ghi · Ghi chú (chỉ màn — KHÔNG xuất / in). */
/** `linked` = chữ «Có» khi dòng có giao dịch liên kết — màn không hiện `#id` (review UX 2026-12-24 S1b). */
export function stockMovementColumns(linked: string): SimpleTableColumn<OperationsReportStockMovementRowDTO>[] {
  return [
    stt(), { key: 'date', label: `${P}.day`, cell: cellDate() }, text('typeLabel', 'movementType'), text('warehouseName'), quantity('quantity'),
    { key: 'transactionId', label: `${P}.transactionId`, format: (v) => (v == null ? '-' : linked) },
    { key: 'createdUserObject', label: `${P}.createdUser`, value: (row) => userText(row.createdUserObject, row.createdUser) },
    { key: 'createdDate', label: `${P}.createdDate`, cell: cellDateTime() }, { key: 'note', label: `${P}.note`, ellipsis: true },
  ];
}

/** Phòng trống đêm mai theo loại phòng (R-15-10-12): Loại phòng · Phòng khả dụng · Phòng bị giữ · Phòng trống («Vượt N phòng» khi đặt vượt). */
export function tomorrowColumns(t: OperationsReportColumnText): SimpleTableColumn<OperationsReportTomorrowRowDTO>[] {
  return [
    text('roomTypeName'), count('totalRooms'), count('heldRooms'),
    { key: 'freeRooms', label: `${P}.freeRooms`, type: 'number', decimals: 0, format: (v, row) => (row && row.overbooked > 0 ? t.overbooked.replace('{{n}}', String(row.overbooked)) : v == null ? null : String(v)) },
  ];
}

/** Đền bù và điều chỉnh (R-15-12-17…20): STT · Nhãn (người / tháng theo Xem theo) · Đền bù (số, tổng, thuần) · Điều chỉnh (số, tổng, thuần) · Giảm trừ · Doanh thu phòng · Tỷ lệ (%). */
export function internalControlColumns(viewMode: number): SimpleTableColumn<OperationsReportInternalControlRowDTO>[] {
  return [
    stt(), text('label', viewMode === 1 ? 'month' : viewMode === 2 ? 'userMonth' : 'recordedBy'),
    count('compensationCount'), money('compensationTotal'), money('compensationNet'),
    count('adjustmentCount'), money('adjustmentTotal'), money('adjustmentNet'), money('deduction'), money('roomRevenue'), percent('percent'),
  ];
}

/** Điều chỉnh kiểm kê (R-15-12-23…27): STT · Người lập phiếu · Người duyệt · Tuần (thứ Hai) · Số dòng / Giá trị giảm tồn · Số dòng / Giá trị tăng tồn. */
export function internalStockColumns(): SimpleTableColumn<OperationsReportInternalStockRowDTO>[] {
  return [
    stt(), text('label', 'createdBy'), text('resolvedUserName'), { key: 'weekStart', label: `${P}.weekStart`, cell: cellDate() },
    count('decreaseCount'), money('decreaseValue'), count('increaseCount'), money('increaseValue'),
  ];
}
