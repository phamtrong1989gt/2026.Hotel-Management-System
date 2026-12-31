// checkout-condition/folio-checkout-condition.component.ts — M24 «Điều kiện trả phòng» (KHỐI chỉ đọc nằm trong màn Folio của đơn, dưới thẻ Trang của Folio phòng-đơn Booked / Checkin; F-08-09 R-08-09-67…, endpoint `CheckoutCondition`).
// Hiện số dư của đơn, tiền phòng đủ / thiếu (kèm đêm thiếu), số dư từng bill của Folio (gợi ý ghi thanh toán / hoàn tiền vào đúng bill) và danh sách vướng (Chặn / Cảnh báo, câu nguyên văn của máy chủ) với pill tổng.
// KẾT QUẢ CHỈ ĐỂ THAM KHẢO — Check-out / huỷ phòng vẫn kiểm lại từ đầu. Nạp khi mở thẻ Folio, khi bấm «Tải lại» và khi `reloadKey` đổi (sau khi đóng một hộp ghi — UI-08-09-2). Lỗi tải ⇒ «Thử lại», KHÔNG chặn gì khác.
// Máy chủ báo không áp dụng (MAIN / phòng-đơn đã ở trạng thái cuối) ⇒ khối ẩn hẳn. UI/UX HOÃN (ui-debt.md UI-08-09-1): g-card + g-simple-table + g-badge có sẵn, KHÔNG SCSS riêng. Gác quyền `CheckoutCondition` do màn M1 làm.
import { ChangeDetectionStrategy, ChangeDetectorRef, Component, DestroyRef, Input, OnChanges, SimpleChanges, inject } from '@angular/core';
import { TranslateService } from '@ngx-translate/core';
import { SharedModule } from '@ui/shared.module';
import type { SimpleTableColumn } from '@ui/simple-table';
import { RESPONSE_ADAPTER } from '@core/base/response-adapter';
import { RoleContextService } from '@core/services/role-context.service';
import { GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import { FolioCheckoutConditionDTO, FolioGateIssueDTO } from '../folio.model';
import { FolioService } from '../folio.service';
import { balanceWords, folioDate, mustStop, owedCell } from '../folio.util';
import { billHint, conditionNoIssueKey, conditionPill, conditionReferenceKey, conditionTitleKey, issueLevel } from '../folio.dot2.util';
import { balanceToneClass, nothingPosted } from '../../../shared/balance-tone.util';

@Component({
  selector: 'app-folio-checkout-condition',
  templateUrl: './folio-checkout-condition.component.html',
  imports: [SharedModule, GErrorStateComponent, GSkeletonComponent],
  providers: [FolioService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class FolioCheckoutConditionComponent implements OnChanges {
  /** Màu số dư dùng chung của mọi màn (A-237). */
  readonly toneClass = balanceToneClass;
  readonly nothingPosted = nothingPosted;
  @Input({ required: true }) reservationId!: number;
  @Input({ required: true }) folioKey!: number;
  /** Nhãn Folio hiện ở dòng tóm tắt (mã Folio). */
  @Input() folioLabel = '';
  /** Tăng giá trị ⇒ tải lại (sau khi đóng hộp ghi / nạp lại màn). */
  @Input() reloadKey = 0;
  /** Trạng thái phòng-đơn của thẻ M1 (vòng 4 R4-2): khi chưa có kết quả (đang nạp / lỗi) tiêu đề + câu vẫn theo ĐÚNG loại như nút mở ở M1 (Đã đặt ⇒ huỷ phòng). */
  @Input() roomStatus: number | null | undefined = null;

  state: 'loading' | 'ready' | 'error' | 'hidden' = 'loading';
  dto: FolioCheckoutConditionDTO | null = null;
  /** Đang tải lại nhưng vẫn giữ dữ liệu cũ. */
  refreshing = false;
  readonly billColumns: SimpleTableColumn[] = [
    { key: 'stt', label: 'base.order', type: 'stt', width: '4rem' },
    { key: 'page', label: 'folio.col.page', width: '6rem' },
    { key: 'balance', label: 'folio.condition.balance', type: 'number', width: '10rem' },
    { key: 'hint', label: 'folio.condition.hintCol' },
  ];

  private readonly service = inject(FolioService);
  private readonly translate = inject(TranslateService);
  private readonly adapter = inject(RESPONSE_ADAPTER);
  private readonly roleContext = inject(RoleContextService);
  private readonly cdr = inject(ChangeDetectorRef);
  private destroyed = false;
  private seq = 0;

  /** Đăng ký đánh dấu «đã huỷ» khi khối bị gỡ để mọi lượt nạp đang bay bị bỏ (lessons #25). */
  constructor() {
    inject(DestroyRef).onDestroy(() => { this.destroyed = true; });
  }

  /** Đổi đơn / Folio ⇒ nạp lại từ đầu (bỏ dữ liệu của Folio cũ); chỉ `reloadKey` đổi ⇒ nạp lại, giữ dữ liệu cũ tới khi có bản mới. */
  ngOnChanges(changes: SimpleChanges): void {
    // Chỉ trạng thái phòng của thẻ đổi (làm mới im lặng) ⇒ không nạp lại: tiêu đề tự theo, kết quả lấy ở lượt nạp kế.
    if (Object.keys(changes).every((k) => k === 'roomStatus')) return;
    if (changes['reservationId'] || changes['folioKey']) {
      this.dto = null;
      this.state = 'loading';
    }
    this.load();
  }

  /** Pill tổng: Đủ điều kiện · Còn vướng · Chỉ có cảnh báo. */
  get pill(): 'ok' | 'block' | 'warn' { return this.dto ? conditionPill(this.dto) : 'ok'; }

  /** Tiêu đề: phòng-đơn Booked chạy kiểm huỷ phòng (GATE-04) nên đổi tiêu đề (UI-08-09-5). */
  get titleKey(): string { return conditionTitleKey(this.dto?.roomStatus ?? this.roomStatus, this.dto?.gate); }

  /** Câu ghi chú «chỉ để tham khảo» theo loại điều kiện (huỷ / trả phòng — vòng 2 m3). */
  get referenceKey(): string { return conditionReferenceKey(this.dto?.roomStatus ?? this.roomStatus, this.dto?.gate); }

  /** Câu «không có vướng» theo loại điều kiện (huỷ / trả phòng — vòng 3 r3-3). */
  get noIssueKey(): string { return conditionNoIssueKey(this.dto?.roomStatus ?? this.roomStatus, this.dto?.gate); }

  /** Số dư cả đơn viết bằng chữ: «Còn nợ …» · «Thừa …» · «Đã cân». */
  words(value: number): string { return balanceWords(value, (key) => this.translate.instant(key)); }
  /** Ô «Còn nợ» của một bill: khách thừa ⇒ «Thừa …», không dấu âm. */
  owed(value: number): string { return owedCell(value, (key) => this.translate.instant(key)); }

  /** Đêm còn thiếu tiền phòng, ngày/tháng/năm, nối bằng dấu phẩy. */
  get missingText(): string {
    return (this.dto?.missingNights ?? []).map((d) => folioDate(d)).join(', ');
  }

  /** Gợi ý của bill theo dấu số dư. */
  hintKey(balance: number): string | null {
    const hint = billHint(balance);
    return hint === null ? null : `folio.condition.hint.${hint}`;
  }

  /** Mức của một vướng: chặn / cảnh báo. */
  level(issue: FolioGateIssueDTO): 'block' | 'warn' { return issueLevel(issue.level); }

  /** Nạp điều kiện trả phòng (lượt cũ bị bỏ; dừng khi khối huỷ / khách sạn đổi — lessons #25). */
  load(): void {
    const seq = ++this.seq;
    const turn = this.roleContext.currentDepartment;
    if (this.dto === null) this.state = 'loading'; else this.refreshing = true;
    this.service.checkoutCondition(this.reservationId, this.folioKey).subscribe({
      next: (res) => {
        if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment, false) || seq !== this.seq) return;
        const dto = this.adapter.mutation(res).ok ? this.adapter.payload<FolioCheckoutConditionDTO>(res) : null;
        this.refreshing = false;
        if (!dto) {
          this.state = this.dto === null ? 'error' : this.state;
        } else if (!dto.applicable) {
          this.dto = null;
          this.state = 'hidden';
        } else {
          this.dto = dto;
          this.state = 'ready';
        }
        this.cdr.markForCheck();
      },
      error: () => {
        if (seq !== this.seq || this.destroyed) return;
        this.refreshing = false;
        if (this.dto === null) this.state = 'error';
        this.cdr.markForCheck();
      },
    });
  }

  /** Nhãn mức đã dịch (dùng cho aria / tooltip). */
  levelText(issue: FolioGateIssueDTO): string { return this.translate.instant(`folio.condition.level.${this.level(issue)}`); }
}
