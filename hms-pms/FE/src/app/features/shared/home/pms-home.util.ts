// Phần THUẦN (không Angular) của Bàn làm việc PMS: hai điều băng đầu cần đọc từ gói tài khoản.
// Kiểm bằng scripts/tests/pms-home.test.mjs.

/**
 * Còn cặp (đơn vị, vai trò) nào khác cặp đang dùng không — có thì mới hiện nút «Đổi vai trò / đơn vị».
 *
 * @param departments `accountInfo.departments`; thiếu ⇒ không
 * @param currentDepartment mã đơn vị đang dùng
 * @param currentRoleCode mã vai trò đang dùng
 */
export function hasOtherRole(departments: any[] | null | undefined, currentDepartment: number, currentRoleCode: string): boolean {
  return (departments ?? []).some((d: any) => (d.roles ?? []).some((r: any) => !(d.id == currentDepartment && r.code == currentRoleCode)));
}

/** Hạn uỷ quyền của vai trò ĐANG DÙNG; vai trò thường ⇒ null. Cùng tham số với {@link hasOtherRole}. */
export function delegatedUntilOf(departments: any[] | null | undefined, currentDepartment: number, currentRoleCode: string): string | null {
  const department = (departments ?? []).find((d: any) => d.id == currentDepartment);
  return (department?.roles ?? []).find((r: any) => r.code == currentRoleCode)?.delegatedUntil ?? null;
}
