// parts/ops-dash-filter.component.ts — HÀNG LỌC MỘT DÒNG của Dashboard (analytics-dashboard.md mục 5: hàng lọc đứng đầu, MỘT hàng, ô cỡ sm — U11 / U12): «Ngày xem» (≤ ngày hệ thống) +
// nhóm nút «Làm mới» (chính) · «Đặt lại bộ lọc» (icon) SÁT NHAU (vòng 3: nút đặt lại không còn đứng lẻ cách xa — hai nút cùng cao 32px, cách nhau một nhịp nhỏ `--g-space-1`).
// KHÔNG ô Khách sạn (một vai trò = một khách sạn). Dòng «Ngày hệ thống · Số liệu lúc» của thanh lọc chung chuyển vào dải trạng thái (không nói hai lần).
// Thanh đang nạp lại: vạch mảnh `mat-progress-bar` nằm TRONG khe giữa hàng lọc và dải trạng thái (vị trí tuyệt đối, hiện / ẩn bằng visibility) ⇒ không chiếm thêm chiều cao nào và bấm Làm mới không làm trang nhảy.
import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { SharedModule } from '@ui/shared.module';

@Component({
  selector: 'ops-dash-filter',
  standalone: true,
  imports: [SharedModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="opsd-filter" role="search">
      <ct-date class="input-sm mb-0" label="operations-report.dashboard.date" [maxDate]="maxDate()!" [disabled]="disabled()" [ngModel]="date()"
        (ngModelChange)="dateChange.emit($event)" (change)="onCommit($event)" (enter)="refresh.emit()" />
      <div class="opsd-filter__actions">
        <g-button size="sm" icon="refresh" [disabled]="disabled() || blocked()" [attr.title]="blockTitle()" (click)="refresh.emit()">{{ 'operations-report.dashboard.refresh' | translate }}</g-button>
        <g-button size="sm" type="text" color="neutral" icon="restart_alt" iconOnly [disabled]="disabled()" [ariaLabel]="'operations-report.reset' | translate"
          [attr.title]="'operations-report.reset' | translate" (click)="reset.emit()" />
      </div>
      <ng-content />
    </div>
    <div class="opsd-filter__bar" [class.opsd-filter__bar--on]="busy()">
      <mat-progress-bar mode="indeterminate" [attr.aria-label]="'operations-report.dashboard.refreshing' | translate" />
    </div>
  `,
  styleUrl: './ops-dash-filter.component.scss',
})
export class OpsDashFilterComponent {
  /** Ngày xem (Date địa phương — `ct-date`). */
  readonly date = input<Date | null>(null);
  /** Ngày lớn nhất chọn được = ngày hệ thống. */
  readonly maxDate = input<Date | null>(null);
  /** Khách sạn chưa có ngày hệ thống ⇒ khoá cả hàng (R-15-10-5). */
  readonly disabled = input(false);
  /** Đang nạp lại (giữ số cũ, hiện vạch tiến trình). */
  readonly busy = input(false);
  /** «Làm mới» đang khoá (bộ lọc sai, đang đọc, thiếu quyền …); ô ngày vẫn sửa được. */
  readonly blocked = input(false);
  /** Lý do khoá «Làm mới» ĐÃ DỊCH (title của nút — không chữ lỗi chen vào hàng lọc, UL34); null = không khoá. */
  readonly blockTitle = input<string | null>(null);
  readonly dateChange = output<Date | null>();
  readonly refresh = output<void>();
  readonly reset = output<void>();
  /** Người dùng rời ô khi để TRỐNG. */
  readonly cleared = output<void>();

  /** `change` của ô nhập (nổi bọt lên `ct-date`). Cần riêng vì đang gõ dở cũng phát `ngModelChange` null. */
  protected onCommit(event: Event): void {
    if ((event.target as HTMLInputElement | null)?.value?.trim() === '') this.cleared.emit();
  }
}
