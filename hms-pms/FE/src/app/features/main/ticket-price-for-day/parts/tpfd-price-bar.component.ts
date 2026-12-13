// parts/tpfd-price-bar.component.ts — THANH «Giá mới» trên lưới giá theo ngày (F-04-01): Áp cho thứ · Chỉ ô chưa có giá · Áp dụng · Xoá giá · đếm ô đang đổi. KHỐI HIỂN THỊ THUẦN (Input / Output).
import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import type { FormGroup } from '@angular/forms';
import { SharedModule } from '@ui/shared.module';
import type { ControlOptions } from '@core/models/app.model';
import { DAY_PRICE_WEEKDAYS } from '../ticket-price-for-day.util';

@Component({
  selector: 'app-tpfd-price-bar',
  standalone: true,
  imports: [SharedModule],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './tpfd-price-bar.component.html',
  styleUrl: './tpfd-price-bar.component.scss',
})
export class TpfdPriceBarComponent {
  /** Form bảy thứ (`d0`…`d6`) + `onlyMissing`. */
  readonly priceForm = input.required<FormGroup>();
  readonly priceOptions = input.required<Record<string, ControlOptions>>();
  /** Đã có lưới (đã Tìm kiếm) — chưa có thì dòng trạng thái để trống, câu hướng dẫn nằm trong lưới. */
  readonly ready = input(false);
  /** Số ô đang đổi (chưa lưu) và số ô giá bất thường trong đó. */
  readonly changed = input(0);
  readonly abnormal = input(0);
  /** Đang chỉ sửa ô chưa có giá và không ô nào khớp. */
  readonly noMissing = input(false);
  /** Khoá bản dịch của lý do không xem trước được ('' = không có). */
  readonly problem = input('');
  /** Khoá bản dịch của lý do khoá «Xoá giá» ('' = bấm được). */
  readonly deleteBlocked = input('');
  /** Quyền Sửa (Áp dụng) · quyền Xoá (Xoá giá) · đang ghi (khoá cả hai nút). */
  readonly canApply = input(false);
  readonly canDelete = input(false);
  readonly busy = input(false);

  readonly applyPrices = output<void>();
  readonly deletePrices = output<void>();

  readonly weekdays = DAY_PRICE_WEEKDAYS;
}
