// scripts/ui-ops/redact.mjs — che bí mật trong mọi chuỗi bộ kiểm in ra màn hình hoặc ghi vào report.json (lỗi Console, chi tiết bước kiểm). Hàm thuần, có test.
// Che: JWT (3 đoạn base64url bắt đầu `eyJ`), `Bearer <mã>`, tham số nhạy cảm trong query / fragment (cùng danh sách với ui-snap), và các giá trị bí mật khai riêng (mật khẩu tài khoản thử).

const SENSITIVE_PARAMS = 'code|token|access_token|id_token|refresh_token|password|pass|pwd|otp|ticket|state|nonce|code_verifier|session_state|secret|client_secret|key|apikey|api_key|sig|signature';

/**
 * Che bí mật trong `text`. Tham số: `text` chuỗi bất kỳ (không phải chuỗi ⇒ ép thành chuỗi); `secrets` các giá trị cần che nguyên văn (bỏ qua giá trị ngắn hơn 4 ký tự để khỏi che nhầm mọi chữ).
 * Trả về: chuỗi đã che (`***`). Không đổi đối số.
 */
export function redact(text, secrets = []) {
  let s = String(text ?? '');
  s = s.replace(/\b(Bearer\s+)[A-Za-z0-9._~+/=-]+/gi, '$1***');   // trước JWT: «Bearer <jwt>» về «Bearer ***»
  s = s.replace(/eyJ[A-Za-z0-9_-]{5,}\.[A-Za-z0-9_-]{5,}\.[A-Za-z0-9_-]*/g, '***jwt***');
  s = s.replace(new RegExp(`([?&#](?:${SENSITIVE_PARAMS})=)[^&#\\s"'<>]*`, 'gi'), '$1***');
  for (const v of secrets) {
    const sec = String(v ?? '');
    if (sec.length >= 4) s = s.split(sec).join('***');
  }
  return s;
}
