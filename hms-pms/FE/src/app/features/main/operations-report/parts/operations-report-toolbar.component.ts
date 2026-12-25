// parts/operations-report-toolbar.component.ts — HÀNG LỌC CHUNG của sáu báo cáo (UI-15-05-2…6): ô lọc riêng của màn CHIẾU vào (`ng-content`), cuối hàng «Xem» (chính; Dashboard «Làm mới») ·
// «Đặt lại bộ lọc» (icon) · «Xuất Excel» · «In» (viền, giữ chữ; ẩn khi báo cáo không có hoặc thiếu quyền Export / Print; khoá + `title` nêu lý do khi chưa chạy / đang lỗi / đang xử lý).
// Bộ lọc sai ⇒ nút chạy khoá, câu lỗi CỤ THỂ ở `title` của nút (KHÔNG chữ lỗi chen vào hàng lọc — kinds/list.md «Lỗi của ô lọc», UL34).
// Dưới hàng: dòng «Ngày hệ thống · Số liệu lúc», chú thích Đến ngày sau D (City Ledger — R-15-05-31), dải «Khách sạn chưa có ngày hệ thống» (R-15-05-8), dải lỗi nạp ngữ cảnh,
// dải vượt trần Xuất / In (câu máy chủ, không toast). Mọi nút cỡ sm. Bố cục (đợt 6, dev duyệt 2026-12-09): hàng ô (rộng theo nội dung) rồi hàng nút — CSS CHUNG duy nhất ở report-filter/report-filter.scss (ba thanh lọc cùng một nguồn); ô «Cách xem» là ô chọn, không nhóm nút liền khối.

import { ChangeDetectionStrategy, Component, Input, ViewEncapsulation } from '@angular/core';
import { SharedModule } from '@ui/shared.module';
import type { OperationsReportPageBase } from './operations-report-page.base';

@Component({
  selector: 'app-operations-report-toolbar',
  standalone: true,
  imports: [SharedModule],
  changeDetection: ChangeDetectionStrategy.Eager,
  template: `
    <div class="rpt-filter" role="search">
    <div class="rpt-filter__fields"><ng-content /></div>
    <div class="rpt-filter__actions">
      <g-button size="sm" [icon]="viewIcon" [disabled]="!!host.viewBlockKey" [attr.title]="viewTitleKey ? (viewTitleKey | translate: { day: host.dmy(host.systemDate) }) : null" (click)="host.view()">{{ viewLabel | translate }}</g-button>
      <g-button size="sm" type="text" color="neutral" icon="restart_alt" iconOnly [ariaLabel]="'operations-report.reset' | translate" [attr.title]="'operations-report.reset' | translate" (click)="host.resetFilter()" />
      @if (host.showExport) {
        <g-button size="sm" type="outlined" color="neutral" icon="table_view" [disabled]="!!host.outputBlockKey" [loading]="host.running"
          [attr.title]="host.outputBlockKey ? (host.outputBlockKey | translate) : null" (click)="host.exportReport()">{{ 'operations-report.export' | translate }}</g-button>
      }
      @if (host.showPrint) {
        <g-button size="sm" type="outlined" color="neutral" icon="print" [disabled]="!!host.outputBlockKey" [loading]="host.running"
          [attr.title]="host.outputBlockKey ? (host.outputBlockKey | translate) : null" (click)="host.print()">{{ 'operations-report.print' | translate }}</g-button>
      }
    </div>
    <p class="g-text--xs g-text--muted g-m-0">
      {{ 'operations-report.systemDateLine' | translate: { day: host.systemDate ? host.dmy(host.systemDate) : '—' } }}
      @if (host.dataAt; as at) { · {{ 'operations-report.dataAtLine' | translate: { at: (at | date: 'dd/MM/yyyy HH:mm') } }} }
    </p>
    @if (host.filterChanged) {
      <p class="g-text--xs g-text--warn g-m-0" role="status">{{ 'operations-report.block.changed' | translate }}</p>
    }
    @if (host.asOfNote) {
      <p class="g-note g-note--info g-m-0"><mat-icon>info</mat-icon><span class="g-note__body">{{ 'operations-report.ledger.asOfAfterSystem' | translate: { day: host.dmy(host.systemDate) } }}</span></p>
    }
    @if (host.contextState === 'ready' && !host.systemDate) {
      <p class="g-note g-note--warn g-m-0"><mat-icon>event_busy</mat-icon><span class="g-note__body">{{ 'operations-report.noSystemDate' | translate }}</span></p>
    }
    @if (host.contextState === 'failed' && host.hasRole(host.roleKey['Index'])) {
      <p class="g-note g-note--error g-m-0" role="alert"><mat-icon>error</mat-icon><span class="g-note__body">{{ 'operations-report.contextFailed' | translate }}</span></p>
    }
    @if (host.limitNote) {
      <p class="g-note g-note--warn g-m-0" role="alert"><mat-icon>warning</mat-icon><span class="g-note__body">{{ host.limitNote }}</span></p>
    }
    </div>
  `,
  styleUrl: '../../report-filter/report-filter.scss',
  encapsulation: ViewEncapsulation.None,
})
export class OperationsReportToolbarComponent {
  /** Trang báo cáo chủ (lớp nền chung). */
  @Input({ required: true }) host!: OperationsReportPageBase<any>;
  /** Nhãn nút chạy (Dashboard: «Làm mới» — UI-15-10-2). */
  @Input() viewLabel = 'operations-report.view';
  /** Biểu tượng nút chạy. */
  @Input() viewIcon = 'visibility';

  /**
   * Khoá i18n `title` của nút chạy đang khoá: lý do «bộ lọc chưa hợp lệ» ⇒ câu CỤ THỂ của bộ lọc (thay dòng chữ lỗi dưới hàng lọc — UL34);
   * lý do khác (thiếu quyền, chưa nạp ngữ cảnh, chưa có ngày hệ thống, đang tính) giữ nguyên; chạy được ⇒ null.
   */
  get viewTitleKey(): string | null {
    const block = this.host.viewBlockKey;
    return block === 'operations-report.viewBlock.filter' ? this.host.filterErrorKey ?? block : block;
  }
}
