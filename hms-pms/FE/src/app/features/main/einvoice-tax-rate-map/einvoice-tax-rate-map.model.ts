// einvoice-tax-rate-map.model.ts — kiểu dữ liệu của `api/main/EInvoiceTaxRateMap` (api.yaml EInvoiceTaxRateMap, F-09-05).

/** Quyền của controller (R phạm vi F-09-05, A-100; script sso-089). */
export const EINVOICE_TAX_RATE_MAP_ROLE_ACTIONS = ['Index', 'Create', 'Edit', 'Delete', 'SeedDefault'] as const;

/** Mã kết quả giao diện xử lý riêng. */
export const EINVOICE_TAX_RATE_MAP_CODES = { NotFound: 'NOT_FOUND', ErrState: 'ERR-STATE' } as const;

/** Sáu giá trị của `ETaxRateType` (0 Percent0 … 5 KKKNT_KhongKeKhai) — thứ tự của ô chọn. */
export const TAX_RATE_TYPES = [0, 1, 2, 3, 4, 5] as const;

export interface EInvoiceTaxRateMapDTO {
  id: number;
  taxRate: number;
  taxRateType: number;
  createdDate?: string | null;
  updatedDate?: string | null;
}

export interface EInvoiceUnmappedTaxRateDTO {
  taxRate: number;
  transactionCount: number;
  /** false = mức lạ: không ánh xạ được, sửa tay trên hoá đơn (A-100). */
  canMap: boolean;
  allowedTypes: number[];
}

export interface EInvoiceTaxRateMapOverviewDTO {
  hotelName: string;
  items: EInvoiceTaxRateMapDTO[];
  unmapped: EInvoiceUnmappedTaxRateDTO[];
  canSeedDefault: boolean;
}

export interface CreateEInvoiceTaxRateMapPayload {
  taxRate: number | null;
  taxRateType: number | null;
  requestId: string;
}

export interface EditEInvoiceTaxRateMapPayload extends CreateEInvoiceTaxRateMapPayload {
  id: number;
  /** Mốc của dòng lúc mở hộp (`updatedDate`, chưa sửa thì `createdDate`) NGUYÊN chuỗi máy chủ trả — lệch ⇒ ERR-STATE (A-145, BE `CatalogEditStamp`). */
  expectedUpdatedDate: string | null;
}

export interface EInvoiceTaxRateMapSaveResultDTO {
  id?: number | null;
  item?: EInvoiceTaxRateMapDTO | null;
  addedRates: number[];
  skippedRates: number[];
  notice?: string | null;
  isDuplicate: boolean;
  resultCode: string;
}
