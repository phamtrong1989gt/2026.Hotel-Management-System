// tax-lookup/tax-lookup.util.ts — hàm THUẦN của cài đặt nguồn tra cứu (kiểm được bằng node): luật khớp máy chủ (EInvoiceTaxLookupRules) để báo lỗi trên ô trước khi gửi.
// Máy chủ vẫn kiểm lại mọi luật; FE chỉ báo sớm.

import { LOOKUP_METHOD, TAX_CODE_SLOT } from './tax-lookup.model';

/** Địa chỉ phải là https (máy chủ chỉ gọi https). */
export function httpsUrlError(url: unknown): { messageKey: string } | null {
  const text = String(url ?? '').trim();
  return /^https:\/\/\S+$/i.test(text) ? null : { messageKey: 'e-invoice.lookupSource.urlHttps' };
}

/** Đuôi tên miền nội bộ (khớp `EInvoiceTaxLookupRules._internalSuffixes`): không có trên Internet công khai. */
const INTERNAL_SUFFIXES = ['localhost', 'local', 'internal', 'lan', 'intranet', 'corp', 'home', 'localdomain', 'home.arpa', 'in-addr.arpa', 'ip6.arpa'];

/** Cổng được phép gọi ra (khớp `EInvoiceTaxLookupRules.AllowedPorts`). */
export const ALLOWED_PORTS: readonly number[] = [443, 8443];

/** Đọc địa chỉ thành `URL` (chỗ `{mst}` thay bằng '0' để đọc được); không đọc được ⇒ null. Không có tác dụng phụ. */
function parseUrl(url: unknown): URL | null {
  try {
    return new URL(String(url ?? '').trim().replace(TAX_CODE_SLOT, '0'));
  } catch {
    return null;
  }
}

/**
 * Máy chủ phải là TÊN MIỀN công khai (khớp `IsPublicHostName` của máy chủ): không địa chỉ IP viết thẳng (kể cả dạng số thập phân / hệ 16 — `URL` đã đổi về dạng chấm),
 * không localhost, không tên một nhãn (tên máy nội bộ), không đuôi nội bộ. Địa chỉ không phải https thì để luật https báo (không báo hai lần);
 * địa chỉ có https:// nhưng máy chủ không đọc được (vd số bốn phần vượt 255) ⇒ báo máy chủ không hợp lệ.
 */
export function publicHostError(url: unknown): { messageKey: string } | null {
  const parsed = parseUrl(url);
  if (!parsed) return httpsUrlError(url) === null ? { messageKey: 'e-invoice.lookupSource.urlHost' } : null;
  const host = parsed.hostname.toLowerCase().replace(/\.$/, '');
  const labels = host.split('.');
  const bad = !host || host.startsWith('[') || !host.includes('.') || /^\d+(\.\d+){3}$/.test(host) || /^\d+$/.test(labels[labels.length - 1])
    || INTERNAL_SUFFIXES.some((suffix) => host === suffix || host.endsWith('.' + suffix));
  return bad ? { messageKey: 'e-invoice.lookupSource.urlHost' } : null;
}

/** Cổng chỉ 443 hoặc 8443 (không ghi cổng = 443), khớp máy chủ. */
export function portError(url: unknown): { messageKey: string } | null {
  const parsed = parseUrl(url);
  if (!parsed) return null;
  const port = parsed.port ? Number(parsed.port) : 443;
  return ALLOWED_PORTS.includes(port) ? null : { messageKey: 'e-invoice.lookupSource.urlPort' };
}

/** Phần của một lời gọi dùng để quyết định có dùng lại khoá đã lưu hay không. */
export interface CallShape { method: unknown; url: unknown; body: unknown; }

/**
 * Hai lời gọi GIỐNG HỆT (cách gọi, địa chỉ từng ký tự, nội dung gửi — khớp `SameCall` của máy chủ). Đổi bất kỳ chỗ nào ⇒ khoá đã lưu không dùng lại được, phải nhập lại.
 */
export function sameCall(stored: CallShape, now: CallShape): boolean {
  const text = (value: unknown): string => String(value ?? '').trim();
  return Number(stored.method) === Number(now.method) && text(stored.url) === text(now.url) && text(stored.body) === text(now.body);
}

/** Có chỗ đặt mã số thuế: trong địa chỉ, hoặc trong nội dung gửi kèm khi gọi POST. */
export function hasTaxCodeSlot(method: unknown, url: unknown, body: unknown): boolean {
  const has = (text: unknown): boolean => String(text ?? '').includes(TAX_CODE_SLOT);
  return has(url) || (Number(method) === LOOKUP_METHOD.Post && has(body));
}

/** Lỗi «thiếu {mst}» — đặt trên CẢ địa chỉ và nội dung gửi kèm (luật «một trong hai»). */
export function taxCodeSlotError(method: unknown, url: unknown, body: unknown): { messageKey: string } | null {
  return hasTaxCodeSlot(method, url, body) ? null : { messageKey: 'e-invoice.lookupSource.needPlaceholder' };
}

/** Máy chủ (scheme + host + cổng) của một địa chỉ; null khi không đọc được. */
export function originOf(url: unknown): string | null {
  try {
    const parsed = new URL(String(url ?? '').replace(TAX_CODE_SLOT, 'x'));
    return parsed.origin.toLowerCase();
  } catch {
    return null;
  }
}

/** Kết luận của lần gọi thử so với điều kiện thành công đã khai. */
export type TestVerdict = { tone: 'error' | 'warn' | 'success' | 'info'; key: string; status: number };
/** Kết luận lần gọi thử: lỗi gọi, tìm thấy, không tìm thấy hoặc chỉ báo đã gọi được (khi chưa khai điều kiện). */
export function testVerdict(reply: { ok: boolean; status: number; paths: readonly { path: string; value: string }[] } | null, successPath: unknown, successValue: unknown): TestVerdict | null {
  if (!reply) return null;
  if (!reply.ok) return { tone: 'error', key: 'e-invoice.lookupSource.testFailed', status: reply.status };
  const path = String(successPath ?? '').trim();
  const expected = String(successValue ?? '').trim();
  if (!path || !expected) return { tone: 'info', key: 'e-invoice.lookupSource.testDone', status: reply.status };
  const found = reply.paths.find((p) => p.path === path)?.value === expected;
  return { tone: found ? 'success' : 'warn', key: found ? 'e-invoice.lookupSource.testFound' : 'e-invoice.lookupSource.testNotFound', status: reply.status };
}

/** Dấu của phần CẤU HÌNH GỌI (đổi phần này thì kết quả gọi thử cũ không còn đúng ⇒ xoá). Không đưa giá trị khoá vào dấu. */
export function callFingerprint(method: unknown, url: unknown, body: unknown, timeoutSeconds: unknown, headerNames: readonly string[]): string {
  return JSON.stringify([Number(method), String(url ?? '').trim(), Number(method) === LOOKUP_METHOD.Post ? String(body ?? '') : '', Number(timeoutSeconds), [...headerNames].sort()]);
}

/** Giờ lần thử gần nhất dạng dd/MM/yyyy HH:mm. */
export function testTimeText(value: string | null | undefined): string {
  if (!value) return '';
  const d = new Date(value);
  if (Number.isNaN(d.getTime())) return '';
  const p = (n: number): string => String(n).padStart(2, '0');
  return `${p(d.getDate())}/${p(d.getMonth() + 1)}/${d.getFullYear()} ${p(d.getHours())}:${p(d.getMinutes())}`;
}
