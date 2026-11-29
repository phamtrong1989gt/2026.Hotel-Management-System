// night-audit.component.ts — trang của route `night-audit` (= RouterLink adm.RoleController NightAudit, script sso-080; mục menu «Ngày hệ thống», nhóm «Đóng ngày»).
// F-11-01 M1 là HỘP mở từ mục menu; menu của khung chỉ điều hướng theo đường dẫn ⇒ trang này chứa MỘT thẻ và tự mở hộp M1 lúc vào, đóng hộp thì còn nút «Xem ngày hệ thống» (dev chốt 2026-11-26: không chip ở thanh đầu; phương án gần nhất trong khung).
// Kế thừa BaseMainModuleComponent CHỈ để có g-header / roleKey / openEditDialogAny — KHÔNG lưới (isStaticData; không gọi API ở trang, hộp tự đọc).

import { ChangeDetectionStrategy, Component, Injector, OnInit } from '@angular/core';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent } from '@ui/states';   // SharedModule KHÔNG xuất g-empty-state — import riêng
import { BaseMainModuleComponent, TableColumnConfig } from '@ui/base/base-main-module.component';
import { NightAuditCurrentDateDTO } from './night-audit.model';
import { NightAuditService } from './night-audit.service';
import { NightAuditDetailComponent } from './detail/night-audit-detail.component';

@Component({
  selector: 'app-night-audit',
  templateUrl: './night-audit.component.html',
  imports: [SharedModule, GEmptyStateComponent],
  providers: [NightAuditService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class NightAuditComponent extends BaseMainModuleComponent<NightAuditCurrentDateDTO, NightAuditService> implements OnInit {
  override moduleName = 'NightAudit';
  override modulePrefix = 'night-audit';
  override tableColumnSettingKey = 'NightAudit';
  override isChangeUrl = false;
  override isPathToParrams = false;
  override isStaticData = true;
  override columnConfigs: TableColumnConfig[] = [];

  /** Dựng trang: gắn service vào lớp nền (quyền, hộp thoại). */
  constructor(injector: Injector) {
    super(injector, NightAuditService);
  }

  /**
   * FAIL-CLOSED quyền (RD-75): `hasRole(undefined)` của lõi trả TRUE, nên quyền spec khai mà DB chưa có RoleAction phải nhận khoá giả — nếu không hộp tự mở / nút hiện cho MỌI người rồi bấm ra 403.
   * Quyền của màn (api.yaml permission:): Index (CurrentDate).
   */
  override initGetRoleKey() {
    super.initGetRoleKey();
    const declared = (this.categoryData?.roleControllers ?? []).some((m: any) => m.id === this.moduleName);
    if (declared) for (const a of ['Index']) this.roleKey[a] ??= `__no-role-${a}__`;
  }

  /** Khởi tạo của lớp nền (quyền, cấu hình) rồi — CHỈ khi có quyền Index — mở ngay hộp «Ngày hệ thống» (hộp mới gọi API) khi người dùng bấm mục menu. */
  override ngOnInit() {
    super.ngOnInit();
    if (this.hasRole(this.roleKey.Index)) this.openDate();
  }

  /** Trang không có nút đầu trang (hành động duy nhất nằm ở thẻ). */
  get pageActions() {
    return [];
  }

  /** Mở hộp M1 (`dialog-md`, chỉ đọc: Esc / bấm nền đóng được); đóng hộp không tải gì thêm. */
  openDate() {
    this.openEditDialogAny(NightAuditDetailComponent, null, 'dialog-md', () => { /* chỉ đọc — không tải lại */ }, undefined, { disableClose: false });
  }
}
