// parts/folio-pay-body.component.ts — THÂN hộp «Thanh toán · Đặt cọc · Hoàn tiền · Công nợ» (lưới 4 phần: phương thức · số tiền → «Tuỳ chọn khác»: mã tham chiếu · ghi chú). Thân THUẦN: Input / Output, KHÔNG gọi API.
// Nơi ghi ở đầu hộp, dải số dư ở khuôn hộp ghi; thân chỉ còn ô nhập. Một phương thức ⇒ hiện chữ thay ô chọn.
import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';
import type { FormGroup } from '@angular/forms';
import { SharedModule } from '@ui/shared.module';
import type { ControlOptions } from '@core/models/app.model';
import type { FolioMethodOption } from './folio-write.model';

@Component({
  selector: 'app-folio-pay-body',
  standalone: true,
  imports: [SharedModule],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './folio-pay-body.component.html',
  styleUrl: './folio-pay-body.component.scss',
})
export class FolioPayBodyComponent {
  readonly form = input.required<FormGroup>();
  readonly options = input.required<Record<string, ControlOptions>>();
  readonly methods = input<FolioMethodOption[]>([]);
  readonly moreOpen = input(false);
  readonly moreChange = output<boolean>();
  readonly oneMethod = computed(() => (this.methods().length === 1 ? this.methods()[0] : null));
}
