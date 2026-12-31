import { ChangeDetectionStrategy, Component, DestroyRef, OnInit, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { MatDialog } from '@angular/material/dialog';
import { RouterLink } from '@angular/router';
import { RoleContextService } from '@core/services/role-context.service';
import { SyncService } from '@core/services/sync.service';
import { WorkplaceDialogComponent } from '@layout/workplace/workplace-dialog.component';
import { SubsystemCardsComponent } from '@ui/subsystem/subsystem-cards.component';
import { SubsystemSuggestionComponent } from '@ui/subsystem/subsystem-suggestion.component';
import { SharedModule } from '@ui/shared.module';
import { AccountHomeComponent } from '@modules/identity/account/home/account-home.component';
import { delegatedUntilOf, hasOtherRole } from './pms-home.util';

/**
 * Bàn làm việc của PMS — HÌNH THỨC giống Bàn làm việc của SSO (dev 2026-12-17): băng đầu một dải (vai trò · đơn vị · đi tới vùng · đổi vai trò),
 * ô chức năng nằm ngang, không «Dùng gần đây», không mục «Phần mềm của tôi» (đã có nút «Phần mềm» ở thanh trên).
 * KẾ THỪA trang đầu của lõi nên luật quyền, việc cần làm, phân hệ, ô tìm vẫn do lõi tính; tệp này chỉ thay template / style và thêm đổi vai trò
 * (cùng bảng «Nơi làm việc» với nút ⇄).
 * TẠM ở app: lõi đưa bản gọn của SSO vào module dùng chung thì xoá thư mục này và trỏ route về `AccountHomeComponent`.
 */
@Component({
  selector: 'app-pms-home',
  imports: [SharedModule, RouterLink, SubsystemCardsComponent, SubsystemSuggestionComponent],
  templateUrl: './pms-home.component.html',
  styleUrl: './pms-home.component.scss',
  changeDetection: ChangeDetectionStrategy.Eager,
})
export class PmsHomeComponent extends AccountHomeComponent implements OnInit {
  // Tên khác các trường private của lớp cha (roleContext, destroyRef).
  private readonly context = inject(RoleContextService);
  private readonly syncService = inject(SyncService);
  private readonly teardown = inject(DestroyRef);
  private readonly dialog = inject(MatDialog);

  canSwitch = false;
  override delegatedUntil: string | null = null;

  /** Dựng phần của lõi, rồi đọc vai trò; gói tài khoản đổi thì đọc lại. Tải lại cờ «vai trò bị chính sách chặn» như SSO. */
  override ngOnInit(): void {
    super.ngOnInit();
    this.readRoles();
    if (this.syncService.isStarted) void this.syncService.recheckAccount();
    this.context.changed$.pipe(takeUntilDestroyed(this.teardown)).subscribe(() => this.readRoles());
  }

  /** Mở bảng «Nơi làm việc» (Đơn vị → Vai trò) — như nút ⇄; tải lại gói tài khoản để cờ vai trò bị chặn không cũ. */
  openWorkplace(): void {
    void this.syncService.recheckAccount();
    this.dialog.open(WorkplaceDialogComponent, { width: '760px', maxWidth: '96vw', autoFocus: 'first-tabbable', data: { entry: false } });
  }

  /** Đọc vai trò từ gói tài khoản đang có (không gọi API). */
  private readRoles(): void {
    const departments = this.context.accountInfo?.departments;
    this.canSwitch = hasOtherRole(departments, this.context.currentDepartment, this.context.currentRoleCode);
    this.delegatedUntil = delegatedUntilOf(departments, this.context.currentDepartment, this.context.currentRoleCode);
  }
}
