// context-strip/folio-context-strip.component.ts — dải CHỈ ĐỌC «Ghi vào: P.103 › Folio 10 › Trang 1» của hộp Thêm dịch vụ và hộp thu chi (R-08-02-9, dev 2026-12-08).
// Thay hai ô «Folio đích» + «Trang»: đích = Folio + bill đang xem ở màn Folio (tự chuyển ghi ⇒ sổ quỹ chung); muốn nơi khác thì đóng hộp rồi chọn, hoặc dùng chuyển trang / chuyển Folio.
// Chỉ Input / Output, không gọi API. Giá trị gửi đi vẫn nằm ở form của hộp cha. KHÔNG SCSS riêng.
import { ChangeDetectionStrategy, Component, booleanAttribute, input, output } from '@angular/core';
import { SharedModule } from '@ui/shared.module';

@Component({
  selector: 'app-folio-context-strip',
  templateUrl: './folio-context-strip.component.html',
  imports: [SharedModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  standalone: true,
})
export class FolioContextStripComponent {
  /** Các đoạn của đường dẫn đích («P.103», «Folio 10», «Trang 1»). */
  readonly path = input.required<readonly string[]>();
  /** Đang xem Folio phòng nhưng ghi vào sổ quỹ chung (AutoMoveToMain). */
  readonly autoMoved = input(false, { transform: booleanAttribute });
  /** Chữ «Phòng phát sinh» đang điền sẵn; null = hộp không có phòng, hoặc ô chọn phòng đang mở. */
  readonly room = input<string | null>(null);
  /** Bấm «Đổi»: hộp cha mở ô chọn phòng phát sinh. */
  readonly changeRoom = output<void>();
}
