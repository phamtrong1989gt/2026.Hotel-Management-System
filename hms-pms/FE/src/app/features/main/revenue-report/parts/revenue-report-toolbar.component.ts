// parts/revenue-report-toolbar.component.ts — HÀNG LỌC CHUNG của sáu báo cáo (UI-15-01-2…6): ô lọc riêng của màn CHIẾU vào (`ng-content`), cuối hàng «Xem» (chính) · «Đặt lại bộ lọc» (icon) ·
// «Xuất Excel» · «Xem bản in» · «In» (viền, giữ chữ; ẩn khi thiếu quyền Export / Print — trang đối chiếu: quyền ReconciliationExport, không «In»; khoá + `title` nêu lý do khi chưa chạy / đang lỗi / đang xử lý). Bộ lọc sai ⇒ «Xem» khoá, câu lỗi CỤ THỂ
// ở `title` của nút (KHÔNG chữ lỗi chen vào hàng lọc — kinds/list.md «Lỗi của ô lọc», UL34). Dưới hàng: dòng «Ngày hệ thống · Số liệu lúc»,
// dải «Khách sạn chưa có ngày hệ thống» (R-15-01-8), dải lỗi nạp ngữ cảnh, dải vượt trần Xuất / In (câu máy chủ, không toast). Mọi nút cỡ sm (UL6 / UL9). Bố cục (đợt 6, dev duyệt 2026-12-09): hàng ô (rộng theo nội dung) rồi hàng nút — CSS CHUNG duy nhất ở report-filter/report-filter.scss (ba thanh lọc cùng một nguồn); ô «Cách xem» là ô chọn, không nhóm nút liền khối.

import { ChangeDetectionStrategy, Component, Input, ViewEncapsulation } from '@angular/core';
import { SharedModule } from '@ui/shared.module';
import type { RevenueReportPageBase } from './revenue-report-page.base';

@Component({
  selector: 'app-revenue-report-toolbar',
  standalone: true,
  imports: [SharedModule],
  changeDetection: ChangeDetectionStrategy.Eager,
  template: `
    <div class="rpt-filter" role="search">
    <div class="rpt-filter__fields"><ng-content /></div>
    <div class="rpt-filter__actions">
      <g-button size="sm" icon="visibility" [disabled]="!!host.viewBlockKey" [attr.title]="viewTitleKey ? (viewTitleKey | translate) : null" (click)="host.view()">{{ 'revenue-report.view' | translate }}</g-button>
      <g-button size="sm" type="text" color="neutral" icon="restart_alt" iconOnly [ariaLabel]="'revenue-report.reset' | translate" [attr.title]="'revenue-report.reset' | translate" (click)="host.resetFilter()" />
      @if (host.hasRole(host.roleKey[host.exportAction])) {
        <g-button size="sm" type="outlined" color="neutral" icon="table_view" [disabled]="!!host.outputBlockKey" [loading]="host.running"
          [attr.title]="host.outputBlockKey ? (host.outputBlockKey | translate) : null" (click)="host.exportReport()">{{ 'revenue-report.export' | translate }}</g-button>
      }
      @if (host.printable && host.hasRole(host.roleKey['Print'])) {
        <g-button size="sm" type="outlined" color="neutral" icon="preview" [disabled]="!!host.outputBlockKey" [loading]="host.running"
          [attr.title]="host.outputBlockKey ? (host.outputBlockKey | translate) : null" (click)="host.preview()">{{ 'revenue-report.preview' | translate }}</g-button>
        <g-button size="sm" type="outlined" color="neutral" icon="print" [disabled]="!!host.outputBlockKey" [loading]="host.running"
          [attr.title]="host.outputBlockKey ? (host.outputBlockKey | translate) : null" (click)="host.print()">{{ 'revenue-report.print' | translate }}</g-button>
      }
    </div>
    <p class="g-text--xs g-text--muted g-m-0">
      {{ 'revenue-report.systemDateLine' | translate: { day: host.systemDate ? host.dmy(host.systemDate) : '—' } }}
      @if (host.dataAt; as at) { · {{ 'revenue-report.dataAtLine' | translate: { at: (at | date: 'dd/MM/yyyy HH:mm') } }} }
    </p>
    @if (host.filterChanged) {
      <p class="g-text--xs g-text--warn g-m-0" role="status">{{ 'revenue-report.block.changed' | translate }}</p>
    }
    @if (host.contextState === 'ready' && !host.systemDate) {
      <p class="g-note g-note--warn g-m-0"><mat-icon>event_busy</mat-icon><span class="g-note__body">{{ 'revenue-report.noSystemDate' | translate }}</span></p>
    }
    @if (host.contextState === 'failed' && host.hasRole(host.roleKey['Index'])) {
      <p class="g-note g-note--error g-m-0" role="alert"><mat-icon>error</mat-icon><span class="g-note__body">{{ 'revenue-report.contextFailed' | translate }}</span></p>
    }
    @if (host.limitNote) {
      <p class="g-note g-note--warn g-m-0" role="alert"><mat-icon>warning</mat-icon><span class="g-note__body">{{ host.limitNote }}</span></p>
    }
    </div>
  `,
  styleUrl: '../../report-filter/report-filter.scss',
  encapsulation: ViewEncapsulation.None,
})
export class RevenueReportToolbarComponent {
  /** Trang báo cáo chủ (lớp nền chung). */
  @Input({ required: true }) host!: RevenueReportPageBase<any>;

  /**
   * Khoá i18n `title` của nút «Xem» đang khoá: lý do «bộ lọc chưa hợp lệ» ⇒ câu CỤ THỂ của bộ lọc (thay dòng chữ lỗi dưới hàng lọc — UL34);
   * lý do khác (thiếu quyền, chưa nạp ngữ cảnh, chưa có ngày hệ thống / ngày đã đóng, đang chạy) giữ nguyên; Xem được ⇒ null.
   */
  get viewTitleKey(): string | null {
    const block = this.host.viewBlockKey;
    return block === 'revenue-report.viewBlock.filter' ? this.host.filterErrorKey ?? block : block;
  }
}
