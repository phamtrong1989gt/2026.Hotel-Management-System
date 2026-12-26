// parts/operations-report-back.component.ts — liên kết «‹ Dashboard» trên đầu năm trang báo cáo chi tiết (thay dải tab báo cáo — dev 2026-12-26, decisions #39). Liên kết thật: Tab tới được, mở được tab mới.
import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { RoleContextService } from '@core/services/role-context.service';
import { SharedModule } from '@ui/shared.module';

@Component({
  selector: 'app-operations-report-back',
  standalone: true,
  imports: [SharedModule, RouterLink],
  changeDetection: ChangeDetectionStrategy.Eager,
  host: { class: 'g-cluster' },   // liên kết chỉ rộng bằng chữ; năm trang báo cáo không có CSS riêng
  template: `
    <a class="g-link-bare g-text--sm g-text--primary" [routerLink]="['/manage', roleContext.currentRoleCodePath, 'operations-report']">
      <mat-icon class="g-icon-baseline" aria-hidden="true">chevron_left</mat-icon><span>{{ 'operations-report.tabs.dashboard' | translate }}</span>
    </a>
  `,
})
export class OperationsReportBackComponent {
  /** Vai trò đang dùng (đường dẫn `/manage/<vai trò>/…` đổi theo khi đổi khách sạn). */
  protected readonly roleContext = inject(RoleContextService);
}
