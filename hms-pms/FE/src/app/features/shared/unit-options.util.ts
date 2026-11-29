// features/shared/unit-options.util — ĐƠN VỊ TÍNH THEO KHÁCH SẠN (A-97) cho các màn DÙNG danh mục (Sản phẩm, Dịch vụ). Hàm THUẦN (không Angular / DOM ⇒ nạp được vào `node --test`: scripts/tests/unit-options.util.test.mjs).
// Danh mục KHÔNG còn ở categoryData (entity theo khách sạn — A-84 mục 4): mỗi màn nạp qua API có phạm vi của chính module (`SearchUnits`, quyền Index) — mọi đơn vị của khách sạn của vai trò, kể cả Ngừng sử dụng.

/** Một đơn vị tính của ô chọn / ô lọc (GET SearchUnits — BE `MinUnitDTO`). `status === false` = Ngừng sử dụng. */
export interface UnitOption {
  id: number;
  code?: string;
  name: string;
  status?: boolean;
}

/** Trạng thái của lượt nạp mới nhất: đang nạp (danh sách rỗng tạm) · xong · lỗi. */
export type UnitOptionsState = 'loading' | 'ready' | 'failed';

/** Đơn vị hợp lệ từ `data` của SearchUnits (bỏ phần tử lạ); không phải mảng ⇒ null (= không tải được — KHÔNG kết luận «khách sạn chưa có đơn vị»). */
export function unitOptionsOf(payload: unknown): UnitOption[] | null {
  if (!Array.isArray(payload)) return null;
  return (payload as UnitOption[]).filter((x) => x !== null && typeof x === 'object' && Number.isInteger(x.id) && x.id > 0);
}

/** `value` có phải Id của một đơn vị trong danh sách không (nhận cả chuỗi số). Trống ⇒ false. */
export function unitInOptions(options: readonly UnitOption[], value: unknown): boolean {
  return value !== null && value !== undefined && value !== '' && options.some((x) => x.id === Number(value));
}

/** Đổi ngữ cảnh nào buộc nạp lại đơn vị tính (không nằm trong categoryData nên lõi không tự thay): `account` (đổi vai trò / làm mới tài khoản) hoặc `catalog` do người dùng bấm «Tải lại tất cả» (`manual`). */
export function reloadsUnitOptions(change: { kind: string; manual?: boolean }): boolean {
  return change.kind === 'account' || (change.kind === 'catalog' && change.manual === true);
}

/** Bộ nạp đơn vị tính: `load` chỉ gọi mạng khi chưa nạp được (đang bay / đã xong thì thôi; lỗi thì lượt sau gọi lại); `reset` bỏ danh sách và vô hiệu lượt đang bay. */
export interface UnitOptionsLoader { load(): void; reset(): void; }

/**
 * Dựng bộ nạp CHỈ NHẬN kết quả của lượt mới nhất (số thứ tự lượt): phản hồi muộn — vd của vai trò trước — bị bỏ.
 * Tham số: `fetch` gọi API rồi gọi `done` (null = không tải được); `apply` nhận danh sách để hiện kèm trạng thái.
 */
export function createUnitOptionsLoader(
  fetch: (done: (options: UnitOption[] | null) => void) => unknown,
  apply: (options: UnitOption[], state: UnitOptionsState) => void,
): UnitOptionsLoader {
  let turn = 0;
  let requested = false;
  return {
    load() {
      if (requested) return;
      requested = true;
      const mine = ++turn;
      apply([], 'loading');
      fetch((options) => {
        if (mine !== turn) return;   // phản hồi muộn
        if (options === null) requested = false;
        apply(options ?? [], options === null ? 'failed' : 'ready');
      });
    },
    reset() {
      turn++;
      requested = false;
      apply([], 'loading');
    },
  };
}

/**
 * Phản ứng của MỘT LƯỚI khi ngữ cảnh đổi. `account` ⇒ BỎ đơn vị đang lọc (`params[paramName]` — là đơn vị của khách sạn cũ; sửa tại chỗ). Đổi ngữ cảnh cần nạp lại ⇒ `reset` bộ nạp.
 * Trả true khi bên gọi phải nạp lại đơn vị tính.
 */
export function applyUnitListContext(change: { kind: string; manual?: boolean }, params: Record<string, unknown>, paramName: string, loader: Pick<UnitOptionsLoader, 'reset'>): boolean {
  if (!reloadsUnitOptions(change)) return false;
  if (change.kind === 'account') delete params[paramName];
  loader.reset();
  return true;
}
