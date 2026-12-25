// parts/guest-report-toolbar.component.ts — HÀNG LỌC CHUNG của sáu báo cáo (UI-15-xx-2…6): ô lọc riêng của màn CHIẾU vào (`ng-content`), cuối hàng «Xem» (chính) · «Đặt lại bộ lọc» (icon) ·
// «Xuất Excel» · «In» (viền; ẩn khi thiếu quyền Export / Print; khoá + `title` nêu lý do khi chưa chạy / đang lỗi / đang xử lý). Bộ lọc sai ⇒ «Xem» khoá, câu lỗi CỤ THỂ ở `title` của nút
// (KHÔNG chữ lỗi chen vào hàng lọc — kinds/list.md «Lỗi của ô lọc», UL34). Dưới hàng: «Ngày hệ thống · Số liệu lúc», chữ chờ sau 10 giây,
// dải «Khách sạn chưa có ngày hệ thống» (R-15-14-5), dải lỗi nạp ngữ cảnh, dải vượt trần Xuất / In (câu máy chủ, không toast). Mọi nút cỡ sm. Bố cục (đợt 6, dev duyệt 2026-12-09): hàng ô (rộng theo nội dung) rồi hàng nút — CSS CHUNG duy nhất ở report-filter/report-filter.scss (ba thanh lọc cùng một nguồn); ô «Cách xem» là ô chọn, không nhóm nút liền khối.

import { ChangeDetectionStrategy, Component, Input, ViewEncapsulation } from '@angular/core';
import { SharedModule } from '@ui/shared.module';
import type { GuestReportPageBase } from './guest-report-page.base';

@Component({
  selector: 'app-guest-report-toolbar',
  standalone: true,
  imports: [SharedModule],
  changeDetection: ChangeDetectionStrategy.Eager,
  template: `
    <div class="rpt-filter" role="search">
    <div class="rpt-filter__fields"><ng-content /></div>
    <div class="rpt-filter__actions">
      <g-button size="sm" icon="visibility" [disabled]="!!host.viewBlockKey" [attr.title]="viewTitleKey ? (viewTitleKey | translate: { day: host.dmy(host.systemDate) }) : null" (click)="host.view()">{{ 'guest-report.view' | translate }}</g-button>
      <g-button size="sm" type="text" color="neutral" icon="restart_alt" iconOnly [ariaLabel]="'guest-report.reset' | translate" [attr.title]="'guest-report.reset' | translate" (click)="host.resetFilter()" />
      @if (host.showExport) {
        <g-button size="sm" type="outlined" color="neutral" icon="table_view" [disabled]="!!host.outputBlockKey" [loading]="host.running"
          [attr.title]="host.outputBlockKey ? (host.outputBlockKey | translate) : null" (click)="host.exportReport()">{{ 'guest-report.export' | translate }}</g-button>
      }
      @if (host.showPrint) {
        <g-button size="sm" type="outlined" color="neutral" icon="print" [disabled]="!!host.outputBlockKey" [loading]="host.running"
          [attr.title]="host.outputBlockKey ? (host.outputBlockKey | translate) : null" (click)="host.print()">{{ 'guest-report.print' | translate }}</g-button>
      }
    </div>
    <p class="g-text--xs g-text--muted g-m-0">
      {{ 'guest-report.systemDateLine' | translate: { day: host.systemDate ? host.dmy(host.systemDate) : '—' } }}
      @if (host.dataAt; as at) { · {{ 'guest-report.dataAtLine' | translate: { at: (at | date: 'dd/MM/yyyy HH:mm') } }} }
    </p>
    @if (host.filterChanged) {
      <p class="g-text--xs g-text--warn g-m-0" role="status">{{ 'guest-report.block.changed' | translate }}</p>
    }
    @if (host.slow) {
      <p class="g-text--xs g-text--muted g-m-0" role="status">{{ 'guest-report.slow' | translate }}</p>
    }
    @if (host.contextState === 'ready' && !host.systemDate) {
      <p class="g-note g-note--warn g-m-0"><mat-icon>event_busy</mat-icon><span class="g-note__body">{{ 'guest-report.noSystemDate' | translate }}</span></p>
    }
    @if (host.contextState === 'failed' && host.hasRole(host.roleKey['Index'])) {
      <p class="g-note g-note--error g-m-0" role="alert"><mat-icon>error</mat-icon><span class="g-note__body">{{ 'guest-report.contextFailed' | translate }}</span></p>
    }
    @if (host.limitNote) {
      <p class="g-note g-note--warn g-m-0" role="alert"><mat-icon>warning</mat-icon><span class="g-note__body">{{ host.limitNote }}</span></p>
    }
    </div>
  `,
  styleUrl: '../../report-filter/report-filter.scss',
  encapsulation: ViewEncapsulation.None,
})
export class GuestReportToolbarComponent {
  /** Trang báo cáo chủ (lớp nền chung). */
  @Input({ required: true }) host!: GuestReportPageBase<any>;

  /**
   * Khoá i18n `title` của nút «Xem» đang khoá: lý do «bộ lọc chưa hợp lệ» ⇒ câu CỤ THỂ của bộ lọc (thay dòng chữ lỗi dưới hàng lọc — UL34);
   * lý do khác (thiếu quyền, chưa nạp ngữ cảnh, chưa có ngày hệ thống, đang chạy) giữ nguyên; Xem được ⇒ null.
   */
  get viewTitleKey(): string | null {
    const block = this.host.viewBlockKey;
    return block === 'guest-report.viewBlock.filter' ? this.host.filterErrorKey ?? block : block;
  }
}
