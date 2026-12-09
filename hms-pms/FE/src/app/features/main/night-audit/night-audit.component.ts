// night-audit.component.ts — trang của route `night-audit` (= RouterLink adm.RoleController NightAudit, script sso-080; mục menu «Ngày hệ thống», nhóm «Đóng ngày»).
// F-11-01 M1 là HỘP mở từ mục menu; menu của khung chỉ điều hướng theo đường dẫn ⇒ trang này chứa MỘT thẻ và tự mở hộp M1 lúc vào, đóng hộp thì còn nút «Xem ngày hệ thống» (dev chốt 2026-11-26: không chip ở thanh đầu; phương án gần nhất trong khung).
// Đợt 2 (A-114): sso-102 KHÔNG thêm mục menu (một controller NightAudit) ⇒ ba màn mới vào bằng nút đầu trang theo quyền: «Đóng ngày» (CloseDay → night-audit/close) · «Mở lại ngày» (ReopenDay → night-audit/reopen) · «Nhật ký đóng ngày» (Index → night-audit/log).
// Kế thừa BaseMainModuleComponent CHỈ để có g-header / roleKey / openEditDialogAny — KHÔNG lưới (isStaticData; không gọi API ở trang, hộp tự đọc).

import { ChangeDetectionStrategy, Component, Injector, OnInit } from '@angular/core';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent } from '@ui/states';   // SharedModule KHÔNG xuất g-empty-state — import riêng
import { BaseMainModuleComponent, TableColumnConfig, pageBtn } from '@ui/base/base-main-module.component';
import { NightAuditCurrentDateDTO } from './night-audit.model';
import { NightAuditService } from './night-audit.service';
import { NightAuditDetailComponent } from './detail/night-audit-detail.component';
import { failClosedRoleKeys } from './night-audit.util';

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
   * FAIL-CLOSED quyền (RD-75): controller đã khai mà thiếu RoleAction ⇒ khoá giả cho Index · Detail · CloseDay · ReopenDay (hộp tự mở / nút hiện cho MỌI người rồi bấm ra 403 nếu không khoá).
   */
  override initGetRoleKey() {
    super.initGetRoleKey();
    const declared = (this.categoryData?.roleControllers ?? []).some((m: any) => m.id === this.moduleName);
    failClosedRoleKeys(this.roleKey, declared);
  }

  /** Khởi tạo của lớp nền (quyền, cấu hình) rồi — CHỈ khi có quyền Index — mở ngay hộp «Ngày hệ thống» (hộp mới gọi API) khi người dùng bấm mục menu. */
  override ngOnInit() {
    super.ngOnInit();
    if (this.hasRole(this.roleKey.Index)) this.openDate();
  }

  /** Nút đầu trang (header tự lọc theo quyền): lối vào ba màn của đợt 2; KHÔNG Thêm / Xuất / Lịch sử. */
  get pageActions() {
    return [
      pageBtn('event_available', this.translate.instant('night-audit.closeDay.title'), () => this.go('close'), { role: this.roleKey.CloseDay, out: true, primary: true }),
      pageBtn('event_repeat', this.translate.instant('night-audit.reopen.title'), () => this.go('reopen'), { role: this.roleKey.ReopenDay, out: true }),
      pageBtn('history', this.translate.instant('night-audit.log.title'), () => this.go('log'), { role: this.roleKey.Index, out: true, readSafe: true }),
      pageBtn('edit_calendar', this.translate.instant('night-audit.setDate.title'), () => this.go('set-date'), { role: this.roleKey.SetDate, out: true }),
      pageBtn('fact_check', this.translate.instant('night-audit.scan.title'), () => this.go('scan'), { role: this.roleKey.ScanIndex, out: true, readSafe: true }),
    ];
  }

  /** Mở hộp M1 (`dialog-md`, chỉ đọc: Esc / bấm nền đóng được); đóng hộp không tải gì thêm. */
  openDate() {
    this.openEditDialogAny(NightAuditDetailComponent, null, 'dialog-md', () => { /* chỉ đọc — không tải lại */ }, undefined, { disableClose: false });
  }

  /** Sang một màn con của module (route `night-audit/<màn>` dưới vai trò đang dùng). */
  go(screen: 'close' | 'reopen' | 'log' | 'set-date' | 'scan') {
    void this.router.navigate(['/manage', this.roleContext.currentRoleCodePath, 'night-audit', screen]);
  }
}
