// measure-unit-references.util.ts — hàm THUẦN dựng vế «3 dịch vụ, 12 giao dịch» của câu chặn Xoá (dev 2026-12-24 chốt review UX S10 / luật 11: nói LOẠI, không nói «bản ghi»).
//   Lõi `deleteGate` / `countApi` chỉ truyền { n } = tổng nên câu nêu từng loại do module dựng từ phản hồi CountReferences (`[{ tableName, count }]`) + nhãn `measure-unit.refTable.*`.

/**
 * Vế «số + loại» của câu chặn Xoá: mỗi dòng CountReferences có `count > 0` nêu số (qua `formatCount` do NƠI GỌI truyền vào — hộp Sửa truyền `formatMoneyVi` của PMS, không số lẻ ⇒ «1.234»; hàm này không tự định dạng) + nhãn bảng (qua `labelOf`, chữ thường kiểu Việt), nối bằng «, ».
 * Tham số: `rows` dữ liệu CountReferences (không phải mảng ⇒ ''); `labelOf` tên bảng → nhãn (chưa có nhãn ⇒ để trống để dùng nguyên tên bảng); `formatCount` số → chữ. Trả về: chuỗi ('' khi không dòng nào > 0).
 */
export function deleteBlockedList(rows: unknown, labelOf: (tableName: string) => string, formatCount: (n: number) => string): string {
  if (!Array.isArray(rows)) return '';
  const parts: string[] = [];
  for (const row of rows) {
    const r = (row ?? {}) as { tableName?: unknown; count?: unknown };
    const n = typeof r.count === 'number' ? r.count : Number(r.count);
    if (!Number.isFinite(n) || n <= 0) continue;
    const table = typeof r.tableName === 'string' ? r.tableName : '';
    parts.push(`${formatCount(n)} ${(labelOf(table) || table).toLocaleLowerCase('vi')}`.trim());
  }
  return parts.join(', ');
}
