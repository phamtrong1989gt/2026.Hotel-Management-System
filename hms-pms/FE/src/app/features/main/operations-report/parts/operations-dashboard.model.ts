// parts/operations-dashboard.model.ts — KIỂU TRÌNH BÀY của Dashboard quản lý (F-15-10, ui-design.md M9, bố cục B). DTO máy chủ (GetDashboard) ở `../operations-report.model`, DTO của GetOverview ở cuối phần Gói B dưới đây — chép đúng BE.
// GÓI A (GetDashboard): dải trạng thái · ô số · 7 ngày · dịch vụ doanh thu cao · 14 đêm · phòng trống đêm mai · «Cần chú ý» ba nguồn (khai báo quá hạn · đặt vượt đêm mai · chưa ghi tiền phòng).
// GÓI B (GetOverview — F-15-10 R-15-10-33…43): Khách đến và đi · Tình trạng phòng · các hàng còn lại của «Cần chú ý».
// Quy ước THIẾU QUYỀN (R-15-10-29, D3): máy chủ quyết bằng `revenueAllowed`; thiếu quyền Doanh thu ⇒ không có số tiền nào. Với bộ đếm Gói B: thuộc tính KHÔNG CÓ (undefined) = thiếu quyền nguồn đó; `null` = nguồn nạp lỗi.
import type {
  OperationsReportArrivalSummaryDTO, OperationsReportDashboardDTO, OperationsReportDashboardForwardNightDTO, OperationsReportDashboardPreviousDTO, OperationsReportDashboardRevenueDTO,
  OperationsReportDashboardTrendDayDTO, OperationsReportTopServiceDTO,
} from '../operations-report.model';

export type {
  OperationsReportArrivalSummaryDTO, OperationsReportDashboardDTO, OperationsReportDashboardForwardNightDTO, OperationsReportDashboardPreviousDTO, OperationsReportDashboardRevenueDTO,
  OperationsReportDashboardTrendDayDTO, OperationsReportTopServiceDTO,
};

/** Pha nạp của MỘT khối (UI-15-10-10): `pending` = đang nạp nhưng chưa quá ngưỡng trễ (khung xương vô hình, giữ chỗ — `stable-load.util`); `loading` = khung xương đang hiện. */
export type DashPhase = 'ready' | 'loading' | 'pending' | 'error';

/**
 * Quyền MỞ MÀN ĐÍCH của vai trò (nút «Đi tới»). KHÔNG dùng để quyết định hiện số tiền — số tiền theo `revenueAllowed` của máy chủ.
 */
export interface DashPermissions {
  revenue: boolean;
  declaration: boolean;
  nightAudit: boolean;
  shift: boolean;
  reservation: boolean;
  complaint: boolean;
  roomPlan: boolean;
  stock: boolean;
  folio: boolean;
}

/** Màn đích của nút «Xem chi tiết» ở ô chỉ số (mở #46 Báo cáo doanh thu). */
export type DashDetailTarget = 'occupancy' | 'adr' | 'revpar' | 'revenue';

/** Mã ô chỉ số: bốn ô mặc định + ô «Phòng trống đêm mai» (thay ADR · RevPAR · Doanh thu khi thiếu quyền Doanh thu). */
export type KpiId = DashDetailTarget | 'tomorrow';

/** Việc «cần chú ý» (khoá cũng là khoá nhóm trong câu «Không có việc ở: …»). Thứ tự khai = thứ tự độ gấp: TRONG NGÀY → tuân thủ → kho → khiếu nại. */
export type AttentionKey = 'tomorrow' | 'unassigned' | 'overdueStay' | 'urgentClean' | 'nightAudit' | 'shift' | 'hold' | 'roomCharge' | 'declaration' | 'stock' | 'complaint';

/** Nơi nút «Đi tới» dẫn đến (màn đích thật, không cuộn trang). */
export type AttentionGoto = 'roomPlan' | 'nightAudit' | 'shift' | 'hold' | 'roomCharge' | 'declaration' | 'stock' | 'complaint' | 'complaintHigh';

// ── Gói B (GET OperationsReport/GetOverview) ──

/** Khách đến (Due in) và đi (Due out) của Ngày xem — cùng công thức `GetArrivalDeparture.summary` (F-15-06), đếm phòng đặt. */
export interface OverviewMovementDTO { dueIn: OperationsReportArrivalSummaryDTO; dueOut: OperationsReportArrivalSummaryDTO; }

/**
 * Tình trạng phòng TẠI THỜI ĐIỂM XEM — đếm của `RoomPlan/GetSummary.counts` (RoomPlanRules.Count): total = trống + đang ở + đã đặt + sắp trả (KHÔNG tính phòng Hỏng); phòng Hỏng đếm riêng.
 * Bẩn / Đang dọn đếm theo buồng phòng của mọi phòng không Hỏng (không phải phần của Trống). Sắp trả gồm CẢ phòng khách ở quá hạn trả; Đã đặt gồm cả khách đến trễ (RoomPlanRules.cs:177,179).
 */
export interface OverviewRoomMixDTO {
  total: number;
  occupied: number;
  dueOut: number;
  reserved: number;
  vacant: number;
  outOfOrder: number;
  dirty: number;
  cleaning: number;
}

/**
 * Bộ đếm «cần chú ý» (Gói B, kiểm quyền TỪNG nguồn): thiếu thuộc tính = vai trò không có quyền xem nguồn đó (máy chủ bỏ hẳn) — KHÔNG đổi thành null (null = nguồn nạp lỗi; máy chủ hiện lỗi cả lệnh).
 * Nguồn: `unassignedArrivals` · `overdueStays` — Khách đến và đi / phòng-đơn (F-15-06; số MỚI cần BE) · `urgentCleanRooms` — RoomPlan counts (RoomPlanRules.cs:200) · `nightAuditLagDays` —
 * NightAudit/CurrentDate · `openShifts` · `pendingCloseRequests` — Shift · `overdueHolds` — Reservation · khiếu nại — Complaint · kho — Stock (BuildStockAsync).
 */
export interface OverviewAttentionDTO {
  unassignedArrivals?: number | null;
  overdueStays?: number | null;
  urgentCleanRooms?: number | null;
  nightAuditLagDays?: number | null;
  openShifts?: number | null;
  pendingCloseRequests?: number | null;
  overdueHolds?: number | null;
  openComplaints?: number | null;
  highComplaints?: number | null;
  stockBelowMinimum?: number | null;
  stockNegative?: number | null;
}

/** Phản hồi GET GetOverview (F-15-10 Gói B — R-15-10-33). `roomMix` vắng = vai trò không mở được Sơ đồ phòng. */
export interface OperationsReportOverviewDTO {
  dataAt: string;
  systemDate: string;
  date: string;
  movement: OverviewMovementDTO;
  roomMix?: OverviewRoomMixDTO;
  attention: OverviewAttentionDTO;
}

// ── Kết quả dựng cho màn (dùng chung các khối) ──

/** Một dòng phụ của ô chỉ số (khoá i18n + tham số đã định dạng). */
export interface KpiLine { key: string; params?: Record<string, string>; tone?: 'warn' | 'error'; small?: boolean; }

/**
 * Mũi tên so với ngày liền trước — trung tính (không xanh / đỏ). `na` = không so được (ngày trước bằng 0 hoặc âm): hiện câu «Không so được với ngày …», KHÔNG im lặng.
 * Chữ là MỘT CÂU tiếng Việt (khoá i18n + tham số do util chọn) — «Giảm 5,0 điểm % so với ngày 13/12» / «Tăng 2,2% so với ngày 13/12» / «Bằng ngày 13/12»; hướng nằm ở chữ, KHÔNG dấu «−» / «+» đứng đầu.
 */
export interface KpiDelta { dir: 'up' | 'down' | 'flat' | 'na'; key: string; params: Record<string, string>; }

/** Một ô chỉ số của hàng đầu trang. */
export interface KpiCell {
  id: KpiId;
  labelKey: string;
  /** Khoá i18n chú giải (icon ⓘ cạnh nhãn + gợi ý); null = không có. */
  helpKey: string | null;
  icon: string;
  value: string;
  unit: '' | '%' | 'money' | 'rooms';
  progress: number | null;
  lines: KpiLine[];
  /** Mũi tên so ngày trước: CHỈ khi Ngày xem và ngày liền trước đều «Đã chốt» (D2). */
  delta: KpiDelta | null;
  /** Dòng «Hôm qua (đã chốt): <số>» thay mũi tên khi Ngày xem chưa chốt mà ngày liền trước đã chốt (D2). */
  prevRef: KpiLine | null;
  failed: boolean;
}

/** Một hàng của khối «Cần chú ý». Mức: error = ĐỎ (chặn / quá hạn trong ngày) · warn = CAM (cần xử lý) · info = XÁM (thông tin). */
export interface AttentionItem {
  key: AttentionKey;
  level: 'error' | 'warn' | 'info';
  icon: string;
  textKey: string;
  params: Record<string, string>;
  detailKey: string | null;
  detailParams: Record<string, string>;
  goto: AttentionGoto | null;
  failed: boolean;
  /**
   * Dòng CHỈ để biết (vd «N ca đang mở» — ca mở trong ngày là bình thường): KHÔNG nút «Đi tới», biểu tượng trung tính
   * (không tô mức), đứng SAU mọi hàng việc, và không ngăn trạng thái «Không có việc cần xử lý».
   */
  infoOnly: boolean;
}

export interface AttentionResult { items: AttentionItem[]; clear: AttentionKey[]; }

/**
 * Cách khối «Cần chú ý» nói về phần KHÔNG có việc: `allClear` = tích xanh «Không có việc cần xử lý» (chỉ khi đã kiểm ĐỦ nguồn) · `noData` = khách sạn mới ·
 * `partial` = mới kiểm một phần nguồn (lượt đang áp chưa về đủ) ⇒ không tích xanh, không câu sạch nào.
 */
export interface AttentionSummary { allClear: boolean; noData: boolean; partial: boolean; }

/** Một dòng của danh sách «Tình trạng phòng» (nhãn = nhãn của Sơ đồ phòng) — Gói B. */
export type MixId = 'occupied' | 'dueOut' | 'reserved' | 'vacant' | 'outOfOrder';
export interface MixSegment { id: MixId; value: number; }
