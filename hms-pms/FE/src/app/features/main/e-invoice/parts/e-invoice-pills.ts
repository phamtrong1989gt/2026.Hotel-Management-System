// parts/e-invoice-pills.ts — pill của cột Trạng thái hoá đơn (EInvoiceStatus) và Môi trường (EInvoiceEnvironment) — chữ theo i18n `e-invoice.statuses.*` / `e-invoice.environments.*`.

import { EINVOICE_STATUS } from '../e-invoice.model';

/** Pill Trạng thái hoá đơn (SM-02). */
export const EINVOICE_STATUS_PILL = {
  [EINVOICE_STATUS.Draft]: { text: 'Nháp', textKey: 'e-invoice.statuses.0', icon: 'edit_note', color: 'muted' as const },
  [EINVOICE_STATUS.Signed]: { text: 'Đã ký', textKey: 'e-invoice.statuses.1', icon: 'draw', color: 'info' as const },
  [EINVOICE_STATUS.Issued]: { text: 'Đã phát hành', textKey: 'e-invoice.statuses.2', icon: 'task_alt', color: 'success' as const },
  [EINVOICE_STATUS.Cancelled]: { text: 'Đã huỷ', textKey: 'e-invoice.statuses.3', icon: 'block', color: 'error' as const },
  [EINVOICE_STATUS.Adjusted]: { text: 'Đã điều chỉnh', textKey: 'e-invoice.statuses.4', icon: 'tune', color: 'warn' as const },
  [EINVOICE_STATUS.Replaced]: { text: 'Đã thay thế', textKey: 'e-invoice.statuses.5', icon: 'swap_horiz', color: 'muted' as const },
};

/** Pill Môi trường (0 Thử · 1 Thật) — trống khi chưa phát hành lần nào. */
export const EINVOICE_ENV_PILL = {
  0: { text: 'Thử', textKey: 'e-invoice.environments.0', icon: 'science', color: 'error' as const },
  1: { text: 'Thật', textKey: 'e-invoice.environments.1', icon: 'verified', color: 'success' as const },
};
