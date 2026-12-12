// write-frame/folio-write-target.component.ts — đầu hộp của KHUÔN HỘP GHI (đợt 1, bản mẫu folio-adjust-preview, dev 2026-12-11 áp màn thật): mã đơn + nơi ghi, đặt vào ô `title-suffix` của `g-dialog-header`.
// Thay ô «Folio đích» / «Trang» và dải «Ghi vào …» trong thân. Chỉ Input, không gọi API.
import { ChangeDetectionStrategy, Component, booleanAttribute, input } from '@angular/core';
import { SharedModule } from '@ui/shared.module';

@Component({
  selector: 'app-folio-write-target',
  templateUrl: './folio-write-target.component.html',
  imports: [SharedModule],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class FolioWriteTargetComponent {
  readonly bookingRef = input.required<string>();
  /** Các đoạn của đường dẫn đích («P.103», «Folio 10», «Trang 1»); rỗng khi chưa nạp xong. */
  readonly path = input<readonly string[]>([]);
  /** Đang xem Folio phòng nhưng ghi vào sổ quỹ chung (AutoMoveToMain). */
  readonly autoMoved = input(false, { transform: booleanAttribute });
}
