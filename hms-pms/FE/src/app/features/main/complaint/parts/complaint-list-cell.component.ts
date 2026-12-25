// parts/complaint-list-cell.component.ts — ô tự vẽ của lưới «Khiếu nại» (mỗi dòng MỘT hàng chữ). Chỉ Input; ô còn lại để `g-cell` của lõi (mã, phòng, pill, nội dung cắt «…» có title).
// Ghép từ doc-v3: table/table-cell-builders · table/table-find-cells. Bản mẫu dev chốt 2026-12-11 (chuyển từ features/sample/complaint).
import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { SharedModule } from '@ui/shared.module';
import { formatMoneyVi } from '@core/utils/money.util';
import type { ComplaintItemDTO } from '../complaint.model';
import { complaintAge, isUnresolved } from '../complaint.util';

@Component({
  selector: 'app-complaint-list-cell',
  standalone: true,
  imports: [SharedModule],
  changeDetection: ChangeDetectionStrategy.Eager,
  styleUrl: './complaint-list-cell.component.scss',
  template: `
    @switch (col().key) {
      @case ('complaintCategoryId') { <span class="g-badge" [attr.title]="row().complaintCategoryName"><span class="g-text--truncate">{{ row().complaintCategoryName || '—' }}</span></span> }
      @case ('assignedUserId') {
        @if (row().assignedUserId) {
          <span class="g-text--truncate" [attr.title]="row().assignedUserName">{{ row().assignedUserName || '—' }}</span>
        } @else {
          <span class="g-text--warn g-text--strong"><mat-icon aria-hidden="true" class="g-icon-baseline icon-sm">person_off</mat-icon> {{ 'complaint.unassigned' | translate }}</span>
        }
      }
      @case ('openAge') {
        @if (age; as a) { <span class="g-num">{{ 'complaint.age.' + a.unit | translate: { n: a.n } }}</span> } @else { <span class="g-text--muted">—</span> }
      }
      @case ('compensationAmount') {
        @if (row().transactionId) {
          <span class="g-num">{{ money(row().compensationAmount) }}</span>
          @if (row().compensationCancelled) { <span class="g-badge">{{ 'complaint.cancelled' | translate }}</span> }
        } @else { <span class="g-text--muted">—</span> }
      }
      @case ('createdUser') { <span>{{ row().createdUserName || '—' }}</span> }
    }
  `,
})
export class ComplaintListCellComponent {
  readonly col = input.required<{ key: string }>();
  readonly row = input.required<ComplaintItemDTO>();
  /** Mốc tính tuổi (một mốc cho cả lưới, đổi mỗi lần nạp). */
  readonly now = input.required<number>();

  /** Tính tuổi của khiếu nại chưa xử lý xong ở dòng này (đã xong ⇒ null). */
  get age(): ReturnType<typeof complaintAge> { return complaintAge(this.row().createdDate, isUnresolved(this.row().status), this.now()); }

  /** Viết số tiền đền bù (giá trị tuyệt đối, nguyên đồng; chưa có ⇒ «—»). */
  money(value: number | null): string { return value === null ? '—' : formatMoneyVi(Math.abs(value), { maxDecimals: 0 }); }
}
