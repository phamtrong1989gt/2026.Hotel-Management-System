// =============================================================================
// _chunk-args.mjs — chia danh sách đối số dòng lệnh thành các LÔ đủ ngắn để `spawnSync` không vượt giới hạn độ dài lệnh của hệ điều hành.
//
// Vì sao: `check-unit.mjs` truyền MỌI tệp `*.test.mjs` (đường dẫn tuyệt đối) cho một lệnh `node --test`. Windows (CreateProcess) chỉ nhận lệnh dài tối đa
//   32 767 ký tự; khi số tệp test lên ~440 (249 của ứng dụng + 190 của nguồn chung) lệnh dài ≈ 35 000 ký tự ⇒ `spawnSync … ENAMETOOLONG`, cổng `check:unit` đỏ dù
//   không test nào hỏng (lõi 7.3.0 thêm 32 tệp test so với 7.2.3 nên vượt ngưỡng). Chia lô là cách chữa đúng gốc, không phụ thuộc số tệp.
// Tệp bắt đầu bằng `_` là hàm dùng chung, KHÔNG phải test (xem `check-unit.mjs`); test của hàm này ở `chunk-args.test.mjs`.
// =============================================================================

/** Ngân sách độ dài MỘT lô (ký tự) — thấp hơn nhiều so với 32 767 để chừa chỗ cho đường dẫn `node`, cờ `--test`, dấu nháy và dấu cách. */
export const DEFAULT_CHUNK_CHARS = 20000;

/** Phần thêm cho mỗi đối số khi tính độ dài: dấu cách ngăn cách + hai dấu nháy bọc đường dẫn có khoảng trắng (vd `Hotel Management System`). */
const PER_ARG_OVERHEAD = 3;

/**
 * Hàm làm gì: gom các đối số liên tiếp vào từng lô sao cho tổng độ dài (cộng phần thêm mỗi đối số) của một lô không vượt `maxChars`; giữ NGUYÊN thứ tự đầu vào.
 * Một đối số tự nó dài hơn ngân sách vẫn được đưa ra thành lô riêng (không bỏ rơi, không cắt).
 * @param {string[]} items Các đối số (thường là đường dẫn tệp test).
 * @param {number} [maxChars] Ngân sách độ dài một lô.
 * @returns {string[][]} Danh sách lô; đầu vào rỗng ⇒ danh sách rỗng. Không có tác dụng phụ.
 */
export function chunkByLength(items, maxChars = DEFAULT_CHUNK_CHARS) {
  const chunks = [];
  let current = [];
  let used = 0;
  for (const item of items) {
    const cost = item.length + PER_ARG_OVERHEAD;
    if (current.length && used + cost > maxChars) {
      chunks.push(current);
      current = [];
      used = 0;
    }
    current.push(item);
    used += cost;
  }
  if (current.length) chunks.push(current);
  return chunks;
}
