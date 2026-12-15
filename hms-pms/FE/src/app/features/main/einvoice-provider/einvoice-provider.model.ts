// einvoice-provider.model.ts — kiểu dữ liệu của `api/main/EInvoiceProvider` (api.yaml module EInvoiceProvider, F-09-04). Không DTO nào mang giá trị khoá (R-09-04-38): chỉ cờ đã đặt.

/** Quyền của controller (api.yaml `permission:`; script sso-089). */
export const EINVOICE_PROVIDER_ROLE_ACTIONS = ['Index', 'Create', 'Edit', 'EditSetting'] as const;

/** Mã kết quả mà giao diện xử lý riêng. */
export const EINVOICE_PROVIDER_CODES = {
  ConfirmClose: 'CONFIRM_CLOSE_REQUIRED',
  ConfirmRemove: 'REMOVE_VALUE_CONFIRM_REQUIRED',
  ErrState: 'ERR-STATE',
} as const;

/** Cỡ trang của danh sách cấu hình (R-09-04-40): cỡ TỐI ĐA của máy chủ — bảng gọn không phân trang, một trang đủ cho mọi cấu hình (decisions #41). */
export const EINVOICE_PROVIDER_PAGE_SIZE = 100;

/** Nhãn môi trường (`EInvoiceEnvironment`). */
export const EINVOICE_ENVIRONMENT = { Thu: 0, That: 1 } as const;

/** Bộ chuyển đổi CHỈ dùng với cấu hình nhãn Thử (bộ giả lập — api.yaml SIMULATOR_REAL_ENVIRONMENT, decisions #29–#33 của EInvoiceProvider; máy chủ là chốt chặn cuối). */
export const EINVOICE_TEST_ONLY_PROVIDERS: readonly string[] = ['SIMULATOR'];

/** Tên khoá riêng bị khoá khi dòng đã dùng (R-09-04-16). */
export const ACCOUNT_TAX_CODE_KEY = 'AccountTaxCode';

/** Giới hạn độ dài của ô (khớp lệnh máy chủ). */
export const EINVOICE_PROVIDER_MAX = {
  templateNo: 20, seriesSymbol: 20, apiEndpoint: 500, apiUsername: 200, apiSecret: 1000, keyValue: 2000,
} as const;

/** Miền thiết lập (R-09-04-28). */
export const EINVOICE_SETTING_RANGES = {
  maxLinesPerInvoice: { min: 1, max: 500 },
  maxOrdersPerInvoice: { min: 1, max: 100 },
  lateInvoiceWarnDays: { min: 1, max: 365 },
  maxIssueAttempts: { min: 1, max: 10 },
  retentionYears: { min: 1, max: 50 },
} as const;

export interface EInvoiceProviderOverviewDTO {
  hotelName: string;
  configCount: number;
  hasEffectiveConfig: boolean;
  effectiveConfigId?: number | null;
  effectiveProviderCode?: string | null;
  isTestEnvironment: boolean;
}

export interface EInvoiceProviderConfigDTO {
  id: number;
  providerCode: string;
  templateNo: string;
  seriesSymbol: string;
  apiEndpoint: string;
  apiUsername?: string | null;
  hasApiSecret: boolean;
  environmentLabel?: number | null;
  isActive: boolean;
  isEffective: boolean;
  effectiveFrom: string;
  effectiveTo?: string | null;
  usedCount: number;
  hasAdapter: boolean;
  createdDate?: string | null;
  updatedDate?: string | null;
}

export interface EInvoiceProviderKeyDTO {
  keyName: string;
  isRequired: boolean;
  defaultValue?: string | null;
  isSet: boolean;
  isLocked: boolean;
  canClear: boolean;
}

export interface EInvoiceProviderConfigDetailDTO extends EInvoiceProviderConfigDTO {
  requiresUsername: boolean;
  requiresSecret: boolean;
  lockedFields: string[];
  keys: EInvoiceProviderKeyDTO[];
}

export interface EInvoiceProviderAdapterKeyDTO {
  keyName: string;
  isRequired: boolean;
  dataType: string;
  defaultValue?: string | null;
}

export interface EInvoiceProviderCapabilityDTO {
  code: string;
  name: string;
  isSupported?: boolean | null;
  description: string;
  evidence?: string | null;
}

export interface EInvoiceProviderAdapterDTO {
  providerCode: string;
  requiresUsername: boolean;
  requiresSecret: boolean;
  supportsConnectionTest: boolean;
  taxRateTypes: number[];
  keys: EInvoiceProviderAdapterKeyDTO[];
  capabilities: EInvoiceProviderCapabilityDTO[];
}

/** Một khoá riêng gửi lên: `null` = giữ · `""` = xoá · khác = thay (R-09-04-9). */
export interface EInvoiceProviderKeyInput {
  keyName: string;
  value: string | null;
}

export interface CreateEInvoiceProviderPayload {
  providerCode: string;
  templateNo: string;
  seriesSymbol: string;
  apiEndpoint: string;
  apiUsername: string | null;
  apiSecret: string | null;
  keys: EInvoiceProviderKeyInput[];
  environmentLabel: number | null;
  effectiveFrom: string | null;
  confirmCloseConfigId: number | null;
  requestId: string;
}

export interface EditEInvoiceProviderPayload extends Omit<CreateEInvoiceProviderPayload, 'confirmCloseConfigId'> {
  id: number;
  isActive: boolean;
  effectiveTo: string | null;
  expectedIsActive: boolean;
  expectedEffectiveTo: string | null;
  /** Mốc của dòng lúc mở hộp (`updatedDate`, chưa sửa thì `createdDate`) — NGUYÊN chuỗi máy chủ trả; lệch ⇒ ERR-STATE (A-140 C2). */
  expectedUpdatedDate: string | null;
  confirmRemoveValues: boolean;
}

export interface EInvoiceCloseConfirmDTO {
  openConfigId: number;
  openProviderCode: string;
  closeAt: string;
  message: string;
  unissuedTotal: number;
  unissuedInvoiceIds: number[];
  warning?: string | null;
}

export interface EInvoiceRemoveConfirmDTO {
  keyNames: string[];
  usedCount: number;
  message: string;
}

export interface EInvoiceProviderSaveResultDTO {
  configId?: number | null;
  closedConfigId?: number | null;
  item?: EInvoiceProviderConfigDetailDTO | null;
  confirmClose?: EInvoiceCloseConfirmDTO | null;
  confirmRemove?: EInvoiceRemoveConfirmDTO | null;
  isDuplicate: boolean;
  resultCode: string;
}

export interface EInvoiceSettingValuesDTO {
  maxLinesPerInvoice: number;
  maxOrdersPerInvoice: number;
  lateInvoiceWarnDays?: number | null;
  maxIssueAttempts: number;
  retentionYears: number;
  sendBuyerIdToProvider: boolean;
}

export interface EInvoiceSettingDTO extends EInvoiceSettingValuesDTO {
  isDefault: boolean;
  updatedDate?: string | null;
  updatedUser?: number | null;
  defaults: EInvoiceSettingValuesDTO;
}

export interface EditEInvoiceSettingPayload {
  maxLinesPerInvoice: number | null;
  maxOrdersPerInvoice: number | null;
  lateInvoiceWarnDays: number | null;
  maxIssueAttempts: number | null;
  retentionYears: number | null;
  sendBuyerIdToProvider: boolean;
  requestId: string;
}

export interface EInvoiceSettingSaveResultDTO {
  item?: EInvoiceSettingDTO | null;
  isDuplicate: boolean;
  resultCode: string;
}

/** Giá trị thô của form hộp cấu hình (ô khoá riêng nằm ở các control `key_<Tên>`). */
export interface EInvoiceProviderFormValues {
  providerCode?: unknown;
  templateNo?: unknown;
  seriesSymbol?: unknown;
  apiEndpoint?: unknown;
  apiUsername?: unknown;
  apiSecret?: unknown;
  environmentLabel?: unknown;
  effectiveFrom?: unknown;
  effectiveTo?: unknown;
  isActive?: unknown;
  [key: string]: unknown;
}
