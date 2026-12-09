// room-plan-grid-nav.util.ts — HÀM THUẦN điều hướng bàn phím trong lưới Lịch phòng (ui-review R-06 / R-09, lượt 5): MỘT điểm dừng Tab cho cả lưới ô trống (roving tabindex) + mũi tên di chuyển giữa các ô.
// Mô hình: lưới = các DÒNG PHÒNG (theo thứ tự hiện) × các NGÀY; mỗi dòng có tập ngày «có ô trống bấm được». Hàm nhận ma trận boolean đã dựng sẵn — không biết Angular / DOM (bộ nạp test node).
// Phím: ← → ô trống kế trong dòng · ↑ ↓ dòng kế (cùng ngày, không có thì ngày GẦN NHẤT) · Home / End đầu / cuối dòng (Ctrl: đầu / cuối lưới) · PageUp / PageDown ± 10 dòng.
// Test node: scripts/tests/room-plan-grid-nav.util.test.mjs.

/** Vị trí một ô trong lưới: chỉ số dòng phòng + chỉ số ngày. */
export interface GridPos { row: number; day: number; }

/** Khoảng nhảy của PageUp / PageDown (số dòng). */
export const GRID_PAGE_ROWS = 10;

/** Phím điều hướng được xử lý. */
export type GridKey = 'ArrowLeft' | 'ArrowRight' | 'ArrowUp' | 'ArrowDown' | 'Home' | 'End' | 'PageUp' | 'PageDown';

/**
 * Hàm làm gì: tìm ô trống GẦN NHẤT với ngày `day` trong một dòng (ưu tiên đúng ngày, rồi lệch dần sang trái trước phải).
 * @param free các ngày của dòng (true = có ô trống bấm được); @param day ngày mong muốn. @returns chỉ số ngày hoặc -1 khi dòng không có ô nào. Tác dụng phụ: không.
 */
export function nearestFreeDay(free: readonly boolean[], day: number): number {
  for (let d = 0; d < free.length; d++) {
    if (free[day - d]) return day - d;
    if (free[day + d]) return day + d;
  }
  return -1;
}

/**
 * Hàm làm gì: ô trống đầu tiên của lưới (dòng trên cùng có ô, ngày đầu của dòng đó) — điểm dừng Tab mặc định.
 * @param grid ma trận [dòng][ngày] = có ô trống. @returns vị trí hoặc null khi lưới không có ô nào. Tác dụng phụ: không.
 */
export function firstFree(grid: readonly (readonly boolean[])[]): GridPos | null {
  for (let r = 0; r < grid.length; r++) {
    const d = grid[r].indexOf(true);
    if (d >= 0) return { row: r, day: d };
  }
  return null;
}

/**
 * Hàm làm gì: ô trống cuối cùng của lưới (dòng dưới cùng có ô, ngày cuối của dòng đó).
 * @param grid ma trận [dòng][ngày]. @returns vị trí hoặc null. Tác dụng phụ: không.
 */
export function lastFree(grid: readonly (readonly boolean[])[]): GridPos | null {
  for (let r = grid.length - 1; r >= 0; r--) {
    const d = grid[r].lastIndexOf(true);
    if (d >= 0) return { row: r, day: d };
  }
  return null;
}

/**
 * Hàm làm gì: ô đích khi bấm một phím điều hướng từ `from`; không đi được (hết lưới) ⇒ giữ nguyên `from`.
 * @param grid ma trận [dòng][ngày] = có ô trống; @param from ô hiện tại; @param key phím; @param ctrl có giữ Ctrl / Cmd (Home / End theo cả lưới).
 * @returns vị trí đích (luôn là ô trống hợp lệ nếu `from` hợp lệ). Tác dụng phụ: không.
 */
export function moveInGrid(grid: readonly (readonly boolean[])[], from: GridPos, key: GridKey, ctrl = false): GridPos {
  const rowFree = grid[from.row] ?? [];
  if (key === 'ArrowLeft') { for (let d = from.day - 1; d >= 0; d--) if (rowFree[d]) return { row: from.row, day: d }; return from; }
  if (key === 'ArrowRight') { for (let d = from.day + 1; d < rowFree.length; d++) if (rowFree[d]) return { row: from.row, day: d }; return from; }
  if (key === 'Home') return ctrl ? (firstFree(grid) ?? from) : { row: from.row, day: Math.max(0, rowFree.indexOf(true)) };
  if (key === 'End') return ctrl ? (lastFree(grid) ?? from) : { row: from.row, day: Math.max(0, rowFree.lastIndexOf(true)) };
  const step = key === 'ArrowDown' ? 1 : key === 'ArrowUp' ? -1 : key === 'PageDown' ? GRID_PAGE_ROWS : -GRID_PAGE_ROWS;
  const dir = step > 0 ? 1 : -1;
  if (Math.abs(step) === 1) {
    // ↑ ↓: dòng KẾ theo hướng có ô trống (bỏ dòng không có), ngày giữ nguyên hoặc gần nhất.
    for (let r = from.row + dir; r >= 0 && r < grid.length; r += dir) {
      const d = nearestFreeDay(grid[r], from.day);
      if (d >= 0) return { row: r, day: d };
    }
    return from;
  }
  // PageUp / PageDown: đích = ±10 dòng (kẹp trong lưới), rồi lùi về phía ô hiện tại tới dòng có ô trống đầu tiên.
  for (let r = Math.min(grid.length - 1, Math.max(0, from.row + step)); r !== from.row; r -= dir) {
    const d = nearestFreeDay(grid[r], from.day);
    if (d >= 0) return { row: r, day: d };
  }
  return from;
}
