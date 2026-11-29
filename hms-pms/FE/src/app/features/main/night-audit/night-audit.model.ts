// night-audit.model.ts — DTO của MOD-11 «Ngày hệ thống» (api.yaml NightAuditCurrentDateDTO; F-11-01 M1). Chỉ đọc: KHÔNG có Command (đợt 1 không endpoint ghi — R-11-01-13, 24).
// THEO KHÁCH SẠN (H1): không gửi HotelId — máy chủ suy khách sạn từ vai trò đang dùng.

/** Dữ liệu hộp «Ngày hệ thống» (GET /api/main/NightAudit/CurrentDate). */
export interface NightAuditCurrentDateDTO {
  /** Khách sạn của vai trò đang dùng. */
  hotelId: number;
  /** Mã khách sạn. */
  hotelCode: string;
  /** Tên khách sạn. */
  hotelName: string;
  /** false = khách sạn chưa có dòng ngày hệ thống (R-11-01-17). */
  hasBusinessDate: boolean;
  /** Ngày hệ thống (ngày thuần, `yyyy-MM-ddT00:00:00`); null khi chưa có. */
  businessDate: string | null;
  /** Ngày đồng hồ theo UTC+7 (máy chủ tính). */
  clockDate: string;
  /** Ngày đồng hồ trừ ngày hệ thống (ngày): dương = trễ, âm = vượt; null khi chưa có. */
  lagDays: number | null;
}
