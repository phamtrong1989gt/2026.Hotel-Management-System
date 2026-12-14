// tax-and-service-charge.model.ts — kiểu dữ liệu + hằng của màn «Mức thuế phí» (screens.yaml TaxAndServiceChargeList / TaxAndServiceChargeForm; api.yaml; model.yaml). Gen bởi fe-developer (module #17).
// DTO KHÁC Command (R-fe.2): DTO = bản ghi máy chủ trả (có `isHotelDefault` — máy chủ tính từ Hotel.DefaultTaxRate / DefaultServiceCharge, R-02-13-10, KHÔNG phải cột; `defaultLabel` do lưới gắn để vẽ pill);
// Command = thân Thêm / Sửa. KHÔNG có `hotelId` ở cả hai (khách sạn do máy chủ suy từ vai trò — A-83). `type` / `percentage` / `status` LUÔN gửi đủ (lessons #13: lệnh BE là kiểu nullable + [Required], thiếu ⇒ lỗi chứ không lặng lẽ đổi giá trị).

/** Cỡ trang MẶC ĐỊNH của lưới = 50 (R-02-13-15; model.yaml root.listStandard.pageSize.default). BE kẹp tối đa 100. */
export const TAX_AND_SERVICE_CHARGE_PAGE_SIZE = 50;

/** Icon Material của pill cột Loại theo giá trị enum (trung tính, không màu — màu mạnh chỉ dành cho Trạng thái). */
export const TAX_AND_SERVICE_CHARGE_TYPE_ICONS: { [value: string]: string } = {
  0: 'receipt_long',
  1: 'room_service',
};

export interface MinUserRef { id: number; displayName: string; avatar?: string | null; }

/** Một mức thuế / phí dịch vụ máy chủ trả cho lưới và hộp sửa (TaxAndServiceChargeDTO). */
export class TaxAndServiceChargeDTO {
  id: number;
  type: number;
  percentage: number;
  status: boolean;
  /** true = mức đang là mặc định của khách sạn (R-02-13-10) — không xoá / ngừng / đổi Loại hay Mức được. */
  isHotelDefault: boolean;
  /** Chữ pill «Mặc định của khách sạn» do LƯỚI gắn sau khi tải (cell lõi `cellName(…, { suffixText })` đọc trường chuỗi này); KHÔNG do máy chủ trả. */
  defaultLabel?: string;
  percentageText?: string;
  createdDate: Date;
  createdUser: number;
  createdUserObject?: MinUserRef | null;
  updatedDate?: Date | null;
  updatedUser?: number | null;
  updatedUserObject?: MinUserRef | null;
}

/** Thân Thêm / Sửa (CreateTaxAndServiceChargeCommand / EditTaxAndServiceChargeCommand). Gửi lên máy chủ bằng `buildCreatePayload` / `buildEditPayload` (hàm thuần) — KHÔNG gửi thẳng đối tượng này. */
export class TaxAndServiceChargeCommand {
  id?: number;
  type: number | null = null;
  percentage: number | null = null;
  status: boolean = true;

  /** Dựng lệnh từ bản ghi (hộp Sửa): chép mọi trường của DTO vào lệnh; không có DTO (Thêm mới) ⇒ giữ giá trị đầu (Loại / Mức trống, Trạng thái bật). Tham số: `dto` bản ghi máy chủ trả. */
  constructor(dto?: TaxAndServiceChargeDTO) {
    if (dto) { Object.assign(this, dto); }
  }
}
