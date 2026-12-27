// pms-link-host.ts — dựng `PmsLinkHost` cho thành phần KHÔNG kế thừa lớp nền của lõi (ô / nút dùng chung). Cùng hàm kiểm quyền với directive [roles-is].
import { inject } from '@angular/core';
import { MatDialog } from '@angular/material/dialog';
import { CheckRolesDirective } from '@core/services/app.check-role';
import { RoleContextService } from '@core/services/role-context.service';
import type { PmsLinkHost } from './pms-links';

/** Gọi trong ngữ cảnh khởi tạo (trường lớp / constructor). */
export function injectPmsLinkHost(): PmsLinkHost {
  const roleContext = inject(RoleContextService);
  return { dialog: inject(MatDialog), roleContext, hasRole: (value) => CheckRolesDirective.allowed(value, roleContext.allowActions) };
}
