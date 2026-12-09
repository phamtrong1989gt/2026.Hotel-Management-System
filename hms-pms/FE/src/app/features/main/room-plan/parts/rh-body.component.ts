// parts/rh-body.component.ts — THÂN hộp «Cập nhật buồng phòng»: ô trạng thái (năm ô) + giờ cập nhật cuối · ghi chú ≤ 500 · nhãn ghi chú nâng cao (chỉ đọc).
// Khung giữ cỡ: dòng giờ và dải nhãn có chỗ cố định, ghi chú phủ khung xương khi nạp lần đầu, nạp lỗi lần đầu thì `g-error-state` phủ ĐÚNG vùng ghi chú + nhãn (không đổi cao). Chỉ Input / Output.
import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { SharedModule } from '@ui/shared.module';
import { GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import type { ControlOptions } from '@core/models/app.model';
import { RhStatusTilesComponent } from './rh-status-tiles.component';

@Component({
  selector: 'app-rh-body',
  standalone: true,
  imports: [SharedModule, GErrorStateComponent, GSkeletonComponent, RhStatusTilesComponent],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './rh-body.component.html',
  styleUrl: './rh-body.component.scss',
})
export class RhBodyComponent {
  readonly status = input.required<number>();
  readonly storedStatus = input.required<number>();
  readonly statusDisabled = input(false);
  readonly updatedAt = input<string | null>(null);
  /** Đã đọc được chi tiết ít nhất một lần. */
  readonly hasDetail = input(false);
  readonly skeleton = input(false);
  readonly noteOptions = input.required<ControlOptions>();
  readonly noteCount = input(0);
  readonly noteMax = input.required<number>();
  readonly advancedNotes = input<string[]>([]);
  /** Câu lỗi của lần đọc ĐẦU (null = không lỗi). */
  readonly loadError = input<string | null>(null);

  readonly statusPick = output<number>();
  readonly retry = output<void>();
}
