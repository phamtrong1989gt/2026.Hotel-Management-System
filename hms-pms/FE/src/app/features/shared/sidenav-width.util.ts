// Thanh bên theo bề rộng cửa sổ (A-238 / K4-7). Điện thoại giữ hành vi cũ; máy quầy hẹp thì tự thu để bảng đủ chỗ.
export const SIDENAV_PHONE_MAX_WIDTH = 768;
export const SIDENAV_COLLAPSE_BELOW_WIDTH = 1400;

/** Thanh bên mở hay đóng. `userChoice` = người dùng đã tự bấm mở / đóng (null = chưa); điện thoại luôn đóng. */
export function sidenavOpenedFor(width: number, userChoice: boolean | null): boolean {
  if (width <= SIDENAV_PHONE_MAX_WIDTH) return false;
  return userChoice ?? width >= SIDENAV_COLLAPSE_BELOW_WIDTH;
}
