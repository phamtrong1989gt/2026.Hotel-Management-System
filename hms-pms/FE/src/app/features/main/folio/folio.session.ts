// folio.session.ts — nhớ TẠM trong bộ nhớ (mất khi tải lại trang): dịch vụ vừa ghi («Gần đây») và phương thức thu chi dùng gần nhất, theo phạm vi «tài khoản:khách sạn» (dev 2026-12-08).
// Chỉ giữ mã số; KHÔNG localStorage, KHÔNG gọi API, KHÔNG dữ liệu khách.

const RECENT_MAX = 5;
const recent = new Map<string, number[]>();
const methods = new Map<string, number>();

/** Ghi nhận dịch vụ vừa ghi thành công (mới nhất đứng đầu, tối đa 5). */
export function rememberService(scope: string, serviceId: number): void {
  recent.set(scope, [serviceId, ...(recent.get(scope) ?? []).filter((id) => id !== serviceId)].slice(0, RECENT_MAX));
}

/** Mã dịch vụ vừa dùng, mới nhất trước. */
export function recentServiceIds(scope: string): number[] {
  return [...(recent.get(scope) ?? [])];
}

/** Ghi nhận phương thức vừa dùng của một loại thu chi. */
export function rememberMethod(scope: string, kind: number, serviceId: number): void {
  methods.set(`${scope}:${kind}`, serviceId);
}

/** Phương thức dùng gần nhất của một loại thu chi; chưa có ⇒ null. */
export function lastMethodId(scope: string, kind: number): number | null {
  return methods.get(`${scope}:${kind}`) ?? null;
}
