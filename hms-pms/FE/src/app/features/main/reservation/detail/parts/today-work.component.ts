// parts/today-work.component.ts — nhãn «Hôm nay: n việc» cạnh tên đơn (đầu hộp chi tiết, F-06-01 M2; đầu Màn Folio, F-08-01 R-08-01-39) + bảng nổi liệt kê việc, mỗi dòng một nút làm ngay. KHỐI HIỂN THỊ thuần: nhận dữ liệu, phát việc được bấm;
// nơi chứa mở đúng hộp đang có (Tiền phòng, Check-out, Xếp phòng, Khách, Check-in, Sửa đơn). Ví dụ lõi: popover/popover-basic, badge/badge-basic, lists/lists-meta-list.
import { ChangeDetectionStrategy, Component, computed, inject, input, output } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { TranslateService } from '@ngx-translate/core';
import { GPopoverDirective } from '@ui/popover/g-popover.directive';
import { SharedModule } from '@ui/shared.module';
import { GSkeletonComponent } from '@ui/states';
import { systemDayText } from '../../reservation.detail.util';
import { TodayWork, TodayWorkItem, workGroups } from './today-work.util';

@Component({
  selector: 'app-today-work',
  standalone: true,
  imports: [SharedModule, GPopoverDirective, GSkeletonComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './today-work.component.html',
  host: { class: 'g-flex g-items-center' },
})
export class TodayWorkComponent {
  private readonly translate = inject(TranslateService);
  private readonly lang = toSignal(this.translate.onLangChange);

  /** Việc của đơn; `null` = đơn không có gì để theo dõi hôm nay (chưa tới ngày nhận, đã kết thúc) ⇒ không vẽ. */
  readonly work = input.required<TodayWork | null>();
  readonly state = input<'loading' | 'ready' | 'error'>('ready');
  /** Cổng chống nháy của lượt nạp: khung xương vô hình nhưng giữ chỗ cho tới khi cổng hiện (nơi chứa truyền `{ shown: loadGate.shown }`). */
  readonly wait = input<{ shown: boolean }>({ shown: true });
  /** Khoá mọi nút của danh sách (đang Sửa giá, hoặc một hộp đang chờ mở). */
  readonly locked = input(false);

  /** Khoá dịch của tiêu đề bảng nổi (có `{{day}}`). */
  readonly headingKey = input('reservation.today.heading');

  /** Người dùng bấm nút của một việc (bảng nổi đã tự đóng). */
  readonly act = output<TodayWorkItem>();
  readonly retry = output<void>();

  private readonly t = (key: string, params?: Record<string, unknown>): string => this.translate.instant(key, params);

  readonly count = computed(() => this.work()?.items.length ?? 0);
  readonly tone = computed(() => (this.work()?.items.some((i) => i.required) ? 'g-badge--error' : 'g-badge--warn'));
  readonly groups = computed(() => { this.lang(); return workGroups(this.work(), this.t); });
  readonly heading = computed(() => {
    this.lang();
    return this.t(this.headingKey(), { day: systemDayText(this.work()?.date, (i) => this.t(`reservation.grid.dow.${i}`)) ?? '' });
  });
}
