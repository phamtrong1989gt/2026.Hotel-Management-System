// parts/folio-context-strip.component.ts — DẢI NGỮ CẢNH CHỈ ĐỌC «Ghi vào: P.103 · Folio 10 · Trang 1» dùng CHUNG cho mọi hộp ghi của màn Folio (ui-design.md v2.5.8, quy tắc dev vòng 4:
// «Folio đang chọn là nơi ghi»). Thay hai ô «Folio đích» + «Trang» của năm hộp ghi: trong hộp KHÔNG sửa được (muốn ghi chỗ khác ⇒ đóng hộp, chọn Folio / bill khác ở màn Folio). Giá trị vẫn gửi như cũ.
// Chế độ `compact` = MỘT huy hiệu «Đang ghi vào: P.103 · Trang 1» cho thanh nút hàng B của màn Folio (cùng chữ với dải trong hộp ⇒ nhất quán). Chỉ Input / Output, không gọi API.
// Bản mẫu: dev «chốt UI» ⇒ `git mv` sang `features/main/folio/shared/` (dùng chung 5 hộp ghi + màn Folio).
import { ChangeDetectionStrategy, Component, booleanAttribute, computed, inject, input, output } from '@angular/core';
import { TranslateService } from '@ngx-translate/core';
import { SharedModule } from '@ui/shared.module';
import type { CtInfoOption } from '@ui/forms/ct-info/ct-info.model';
import type { FolioWriteCtx } from './folio-write.model';

@Component({
  selector: 'app-folio-context-strip',
  standalone: true,
  imports: [SharedModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './folio-context-strip.component.html',
  styleUrl: './folio-context-strip.component.scss',
})
export class FolioContextStripComponent {
  /** Nơi ghi (Folio + bill đang chọn ở màn Folio) và cách xác định «Phòng phát sinh». */
  readonly ctx = input.required<FolioWriteCtx>();
  /** Hiện thêm «Phòng phát sinh: … · Đổi» (hộp Thêm dịch vụ / đền bù / giảm giá; hộp Thanh toán không có phòng ⇒ false). */
  readonly showRoom = input(false, { transform: booleanAttribute });
  /** MỘT huy hiệu «Đang ghi vào: …» (thanh nút hàng B của màn Folio). */
  readonly compact = input(false, { transform: booleanAttribute });
  /** Bấm «Đổi»: mở ô chọn «Phòng phát sinh» (UseReservationRoomId độc lập với Folio đích — cả hai đều hợp lệ). */
  readonly changeRoom = output<void>();

  /** Chữ phòng phát sinh: tên phòng (Folio phòng / tự chọn) hoặc «Cả đơn» (dịch vụ không đòi phòng). */
  private readonly translate = inject(TranslateService);

  /** Dải chỉ đọc theo SRS (ct-info ngang): Khách sạn · Giờ nhận → giờ trả · Đối tác. */
  readonly infoOptions = computed<CtInfoOption[]>(() => {
    const i = this.ctx().info;
    const t = (k: string) => this.translate.instant(k);
    return i ? [{ label: t('folio.ctx.hotel'), value: i.hotel }, { label: t('folio.ctx.stay'), value: i.stay }, { label: t('folio.ctx.partner'), value: i.partner }].map((o) => ({ ...o, isTranslate: false })) as CtInfoOption[] : [];
  });

  /** Đường dẫn «P.103 › Folio 10 › Trang 1» (cùng định dạng với tiêu đề panel của màn Folio và tiêu đề hộp Chi tiết): các đoạn của nhãn Folio + «Trang n». */
  readonly path = computed<string[]>(() => [...this.ctx().folioLabel.split(' · '), this.translate.instant('folio.ctx.page', { n: this.ctx().page })]);

  readonly roomKey = computed(() => (this.ctx().roomMode === 'whole' ? 'folio.ctx.wholeOrder' : ''));
}
