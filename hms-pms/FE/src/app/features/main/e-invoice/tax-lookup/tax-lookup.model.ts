// tax-lookup/tax-lookup.model.ts — kiểu dữ liệu của «Nguồn tra cứu mã số thuế» (decisions #41; api.yaml controller EInvoiceTaxLookup). DÙNG CHUNG mọi khách sạn.
// [Bảo mật] Giá trị khoá (header) CHỈ đi lên (body của POST / PUT), KHÔNG BAO GIỜ đi xuống: máy chủ chỉ trả tên khoá (`headerNames`).

/** Cách gọi: 0 = GET, 1 = POST (EInvoiceTaxLookupMethod). */
export const LOOKUP_METHOD = { Get: 0, Post: 1 } as const;

/** Mã giữ chỗ của mã số thuế trong địa chỉ / nội dung gửi kèm. */
export const TAX_CODE_SLOT = '{mst}';

/** Quyền của controller EInvoiceTaxLookup (RoleAction; cấp riêng cho vai quản trị — decisions #41). */
export const TAX_LOOKUP_ROLE_ACTIONS = ['Index', 'Create', 'Edit', 'Delete', 'Test'] as const;
export type TaxLookupRoleAction = (typeof TAX_LOOKUP_ROLE_ACTIONS)[number];

export interface EInvoiceTaxLookupHeaderDTO { name: string; }

/** Một nguồn (EInvoiceTaxLookupSourceDTO). */
export interface EInvoiceTaxLookupSourceDTO {
  id: number;
  sortOrder: number;
  name: string;
  isActive: boolean;
  method: number;
  url: string;
  body?: string | null;
  timeoutSeconds: number;
  headerNames: EInvoiceTaxLookupHeaderDTO[];
  /** Khoá đã lưu không giải mã được (khoá mã hoá của hệ thống đổi) — phải nhập lại. */
  headersUnreadable: boolean;
  successPath?: string | null;
  successValue?: string | null;
  namePath: string;
  addressPath: string;
  statusPath?: string | null;
  emailPath?: string | null;
  lastTestOk?: boolean | null;
  lastTestAt?: string | null;
  expectedUpdatedDate: string;
}

export interface EInvoiceTaxLookupPathDTO { path: string; value: string; }

/** Kết quả gọi thử (EInvoiceTaxLookupTestDTO). */
export interface EInvoiceTaxLookupTestDTO {
  ok: boolean;
  status: number;
  error?: string | null;
  responseText?: string | null;
  /** Máy chủ đã ghi kết quả vào nguồn đã lưu (chỉ khi gọi đúng cấu hình đã lưu) — danh sách cần nạp lại. */
  recorded?: boolean;
  paths: EInvoiceTaxLookupPathDTO[];
}

/** Một khoá gửi lên; `value` rỗng = giữ khoá đã lưu (chỉ khi cách gọi, địa chỉ và nội dung gửi KHÔNG đổi so với bản đã lưu). */
export interface EInvoiceTaxLookupHeaderInput { name: string; value: string | null; }

export interface CreateEInvoiceTaxLookupSourceCommand {
  sortOrder: number;
  name: string;
  isActive: boolean;
  method: number;
  url: string;
  body: string | null;
  timeoutSeconds: number;
  headers: EInvoiceTaxLookupHeaderInput[];
  successPath: string;
  successValue: string;
  namePath: string;
  addressPath: string;
  statusPath: string | null;
  emailPath: string | null;
}

export interface EditEInvoiceTaxLookupSourceCommand extends CreateEInvoiceTaxLookupSourceCommand {
  id: number;
  expectedUpdatedDate: string | null;
}

export interface TestEInvoiceTaxLookupCommand {
  id: number | null;
  method: number;
  url: string;
  body: string | null;
  timeoutSeconds: number;
  headers: EInvoiceTaxLookupHeaderInput[];
  taxCode: string;
}

/** Dữ liệu mở hộp thêm / sửa nguồn. */
export interface TaxLookupDialogData {
  /** Nguồn đang sửa; vắng = thêm mới. */
  source: EInvoiceTaxLookupSourceDTO | null;
  nextOrder: number;
}
