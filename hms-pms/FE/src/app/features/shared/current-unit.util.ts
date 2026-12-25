// current-unit.util.ts — tên khách sạn đang làm việc cho thanh trên cùng (dev 2026-12-11: «hiển thị tên khách sạn ở đâu để người dùng biết là đang xử lý hotel nào»).
// Mỗi khách sạn gắn MỘT đơn vị (`Hotel.DepartmentMappingId`, A-83) nên tên đơn vị của vai trò đang chọn là tên khách sạn đang xử lý: FE có sẵn cho mọi vai trò, không gọi API, không thêm quyền.

/** Một đơn vị trong gói tài khoản hoặc danh mục của lõi. */
interface UnitRef { id: number; name?: string | null }

/** Phần của `RoleContextService` mà hàm cần. */
export interface UnitContext {
  currentDepartment: number;
  accountInfo?: { departments?: UnitRef[] | null } | null;
  list(key: string): UnitRef[];
}

/** Tên đơn vị của vai trò đang chọn: gói tài khoản trước, thiếu thì danh mục `departments`; chưa có ⇒ chuỗi rỗng (không vẽ). */
export function currentUnitName(context: UnitContext): string {
  const nameIn = (units?: UnitRef[] | null): string => units?.find((unit) => unit.id === context.currentDepartment)?.name?.trim() ?? '';
  return nameIn(context.accountInfo?.departments) || nameIn(context.list('departments'));
}
