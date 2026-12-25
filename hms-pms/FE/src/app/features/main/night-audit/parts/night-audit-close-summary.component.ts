// parts/night-audit-close-summary.component.ts — KHỐI TÓM TẮT đầu màn Đóng ngày (F-11-02 M1): ① hàng ngày (ct-info ngang D · C · D + 1) → ② dải trạng thái (mảng màu DUY NHẤT; thêm câu «việc tiếp theo»)
// [dev 2026-12-12] Đóng được (không còn vướng Chặn) ⇒ dải thành KHỐI LỚN (xanh; còn cảnh báo thì vàng) mang nút «Đóng ngày [D]» cỡ lớn — chỗ duy nhất có nút này; còn Chặn thì dải một dòng.
// KHỐI HIỂN THỊ THUẦN (chỉ Input). Số vướng theo mức do hàng chip đầu bảng mang (dev 2026-12-13: bỏ năm ô số lớn).
import { ChangeDetectionStrategy, Component, computed, inject, input, output } from '@angular/core';
import { TranslateService } from '@ngx-translate/core';
import { SharedModule } from '@ui/shared.module';
import { NightAuditCountPipe } from '../night-audit-count.pipe';
import type { NightAuditClosePreviewDTO } from '../night-audit.model';
import { closeBand, dayText } from '../night-audit.util';
import type { NightAuditBand } from '../night-audit.util';

@Component({
  selector: 'app-night-audit-close-summary',
  standalone: true,
  imports: [SharedModule, NightAuditCountPipe],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './night-audit-close-summary.component.html',
  styleUrl: './night-audit-close-summary.component.scss',
})
export class NightAuditCloseSummaryComponent {
  private readonly translate = inject(TranslateService);

  /** Lượt xem trước đang xem (null khi lần đầu chưa có dữ liệu). */
  readonly preview = input<NightAuditClosePreviewDTO | null>(null);
  /** Lần đầu đang chạy kiểm. */
  readonly loading = input(false);
  /** Đang chạy lượt MỚI mà vẫn giữ dữ liệu cũ (nút trong khối quay). */
  readonly refreshing = input(false);
  /** Lý do khoá lệnh đóng ngày còn hiệu lực (đang chạy kiểm / đang xử lý) — nút trong khối mờ đi nhưng giữ chỗ. */
  readonly locked = input(false);
  /** Bấm «Đóng ngày» trong khối (màn cha mở hộp xác nhận). */
  readonly closeDay = output<void>();

  /** Dải trạng thái (null khi chưa có dữ liệu). */
  readonly band = computed<NightAuditBand | null>(() => closeBand(this.preview()));

  /** Dải «đóng được» (không Chặn) ⇒ khối lớn kèm nút. */
  readonly closable = computed(() => !!this.band() && this.band()!.tone !== 'error');

  /** Ngày D (nhãn nút) và D + 1 + số kiểm (dòng phụ khi sạch). */
  readonly day = computed(() => dayText(this.preview()?.businessDate));
  readonly nextDay = computed(() => dayText(this.preview()?.nextDate));

  /** Câu «việc tiếp theo» dưới tiêu đề dải: đỏ ⇒ xử lý rồi kiểm lại · vàng ⇒ xác nhận cảnh báo · xanh ⇒ đóng ngày. */
  readonly nextKey = computed<string | null>(() => {
    const b = this.band();
    if (!b) return null;
    return b.tone === 'error' ? 'night-audit.closeDay.nextBlocked' : b.tone === 'warn' ? 'night-audit.closeDay.nextWarn' : 'night-audit.closeDay.nextReady';
  });
}
