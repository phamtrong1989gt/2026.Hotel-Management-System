// einvoice-tax-rate-map.pills.ts — pill của cột «Loại thuế suất» (F-09-05 M1: pill XÁM kèm icon — cột LOẠI không dùng màu mạnh; UL25 bắt buộc icon).
// Chữ Việt nguyên văn (`text`, dùng khi khoá chưa nạp) + khoá i18n (`textKey`, g-cell dịch LÚC VẼ nên đổi ngôn ngữ là đổi chữ ngay) — cùng nhãn với ô chọn của hộp (`type.N`).

/** Pill của `ETaxRateType` (0 = 0%, 1 = 5%, 2 = 8%, 3 = 10%, 4 = Không chịu thuế, 5 = Không kê khai, không nộp thuế). */
export const EINVOICE_TAX_RATE_TYPE_PILL = {
  0: { text: '0%', textKey: 'einvoice-tax-rate-map.type.0', icon: 'percent', color: 'muted' as const },
  1: { text: '5%', textKey: 'einvoice-tax-rate-map.type.1', icon: 'percent', color: 'muted' as const },
  2: { text: '8%', textKey: 'einvoice-tax-rate-map.type.2', icon: 'percent', color: 'muted' as const },
  3: { text: '10%', textKey: 'einvoice-tax-rate-map.type.3', icon: 'percent', color: 'muted' as const },
  4: { text: 'Không chịu thuế', textKey: 'einvoice-tax-rate-map.type.4', icon: 'money_off', color: 'muted' as const },
  5: { text: 'Không kê khai, không nộp thuế', textKey: 'einvoice-tax-rate-map.type.5', icon: 'block', color: 'muted' as const },
};
