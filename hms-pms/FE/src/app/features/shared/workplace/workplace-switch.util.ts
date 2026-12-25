import { RoleSwitcherComponent } from '@layout/role-switcher/role-switcher.component';

/**
 * Nút ⇄ (thanh trên và đầu thanh bên) mở thẳng bảng «Nơi làm việc» (Đơn vị → Vai trò) thay cho bảng xổ «Vai trò làm việc» cũ
 * (dev 2026-12-17). Đi cùng `provideUnitRoleWorkplace()` ở `app.config.ts`.
 *
 * TẠM ở app: lõi chỉ mở bảng này khi phần mềm CHIA PHÂN HỆ, PMS thì không chia. Lõi cho mở theo `provideUnitRoleWorkplace()`
 * thì xoá tệp này và chỗ gọi ở `pages.component.ts`. Gọi lại nhiều lần không sao.
 */
export function useWorkplaceBoardForRoleSwitch(): void {
  Object.defineProperty(RoleSwitcherComponent.prototype, 'switchMenu', { configurable: true, get: () => null });
  RoleSwitcherComponent.prototype.onSwitchClick = function (this: RoleSwitcherComponent): void {
    this.openWorkplace();
  };
}
