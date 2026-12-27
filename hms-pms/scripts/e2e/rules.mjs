// scripts/e2e/rules.mjs — luật an toàn của bộ kiểm luồng chính, tách riêng để có test (FE/scripts/tests/e2e-rules.test.mjs). Không đọc đĩa, không nối mạng.

/** CSDL duy nhất bộ kiểm được tạo, xoá và ghi. Không nhận tên khác từ dòng lệnh: gõ nhầm tên CSDL dev là mất dữ liệu. */
export const E2E_DB = 'HMS.E2E';

/** Máy chủ SQL được phép: chỉ máy đang chạy. */
const LOCAL_SERVERS = new Set(['.', '(local)', 'localhost', '127.0.0.1']);

/** Tách chuỗi kết nối thành `{ khoá thường: giá trị }`. */
export function parseConnection(text) {
  const out = {};
  for (const part of String(text ?? '').split(';')) {
    const i = part.indexOf('=');
    if (i > 0) out[part.slice(0, i).trim().toLowerCase()] = part.slice(i + 1).trim();
  }
  return out;
}

/** Từ chuỗi kết nối của máy dev, dựng chuỗi trỏ sang CSDL thử. Máy chủ SQL không phải máy cục bộ ⇒ ném lỗi. */
export function toE2eConnection(devConnection) {
  const c = parseConnection(devConnection);
  const server = c['data source'] ?? c.server ?? '';
  const host = server.split('\\')[0].split(',')[0].toLowerCase();
  if (!LOCAL_SERVERS.has(host)) throw new Error('Chuỗi kết nối không trỏ tới SQL Server trên máy này — bộ kiểm không chạy.');
  const kept = String(devConnection).split(';').filter((p) => p.trim() && !/^\s*(initial catalog|database)\s*=/i.test(p));
  return { server, user: c['user id'] ?? c.uid ?? '', password: c.password ?? c.pwd ?? '', connection: `${kept.join(';')};Initial Catalog=${E2E_DB};` };
}

/** Khách sạn API trả về có đúng là của CSDL thử không: rỗng (vừa cài) hoặc MỌI tên bắt đầu bằng «E2E » (mã khách sạn phải theo mã đơn vị ở SSO nên không dùng làm dấu được). Không đọc được danh sách ⇒ coi là không. */
export function isE2eHotels(hotels) {
  return Array.isArray(hotels) && hotels.every((h) => typeof h?.name === 'string' && h.name.startsWith('E2E '));
}

/** Điền hai dòng khai báo của script cài đặt: `@ConfirmDb` = CSDL thử, `@DryRun` = 0, `@GhiSoCaiMoi` = 1. Script không có dòng nào trong số đó thì giữ nguyên. */
export function prepareScript(sql) {
  return sql
    .replace(/(DECLARE\s+@ConfirmDb\s+(?:sysname|nvarchar\(\d+\))\s*=\s*)N'[^']*'/i, `$1N'${E2E_DB}'`)
    .replace(/(DECLARE\s+@DryRun\s+bit\s*=\s*)1/i, '$10')
    .replace(/(DECLARE\s+@GhiSoCaiMoi\s+bit\s*=\s*)0/i, '$11');
}

/** Bỏ mật khẩu khỏi một đoạn chữ trước khi in. */
export function maskSecret(text, secret) {
  return secret ? String(text).split(secret).join('***') : String(text);
}
