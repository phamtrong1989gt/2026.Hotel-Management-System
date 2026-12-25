// merge/customer-merge-confirm.component.ts — M10 «Xác nhận gộp» (confirm tự dựng, dialog-lg; F-03-07 M2, UI-03-07-3/6/7). Mở từ «Tiếp tục» của M9 khi GATE-11 không chặn.
// Thứ tự thân: hậu quả (g-note cảnh báo «Gộp khách không hoàn tác…») → đối tượng (ct-info bảng hai dòng Hồ sơ giữ / Hồ sơ bị gộp: họ tên, số giấy tờ nguyên văn, quốc tịch, điện thoại)
// → vướng mức cảnh báo + cờ cắt «Danh sách khiếu nại chưa đóng có thể chưa đủ…» → lý do (chỉ đọc) → footer «Huỷ» · «Xác nhận gộp» (nút nguy hiểm, KHÔNG nhận tiêu điểm mặc định).
// Lệnh ghi do M9 chạy (`submit` — giữ RequestId của ý định); đang xử lý: nút quay vòng, «Huỷ» khoá, hộp mở với disableClose (không Esc).

import { ChangeDetectionStrategy, ChangeDetectorRef, Component, OnDestroy, inject } from '@angular/core';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import type { CtInfoOption } from '@ui/forms/ct-info/ct-info.model';
import { SharedModule } from '@ui/shared.module';
import { CustomerDTO, CustomerGateIssue } from '../customer.model';
import { gateSourceKey } from '../customer-ops.util';

/** Kết cục ghi do M9 trả: 'done' xong (đóng hai hộp) · 'back' bị từ chối (về M9, lỗi ở đầu M9) · 'stay' chưa rõ (giữ hộp, bấm lại gửi CÙNG mã). */
export type MergeSubmitResult = 'done' | 'back' | 'stay';

/** Dữ liệu mở hộp xác nhận. */
export interface CustomerMergeConfirmData {
  keep: CustomerDTO;
  merged: CustomerDTO;
  warnings: CustomerGateIssue[];
  truncatedSources: string[];
  reason: string;
  idTypeName: (type: unknown) => string;
  submit: () => Promise<MergeSubmitResult>;
}

@Component({
  selector: 'app-customer-merge-confirm',
  templateUrl: './customer-merge-confirm.component.html',
  imports: [SharedModule],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class CustomerMergeConfirmComponent implements OnDestroy {
  readonly data = inject<CustomerMergeConfirmData>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject<MatDialogRef<CustomerMergeConfirmComponent, boolean>>(MatDialogRef);
  private readonly cdr = inject(ChangeDetectorRef);

  /** Tên đọc được của bên báo vướng (mã module / mã vướng chỉ ở title — dev 2026-12-24 chốt review UX S1a). */
  readonly sourceKey = gateSourceKey;

  /** Khung đối tượng hai dòng (dựng một lần). */
  readonly keepInfo: CtInfoOption[] = this.infoOf(this.data.keep);
  readonly mergedInfo: CtInfoOption[] = this.infoOf(this.data.merged);

  saving = false;
  private closed = false;

  /** Đóng hộp: bỏ phản hồi về muộn. */
  ngOnDestroy(): void {
    this.closed = true;
  }

  /** Bốn ô đối tượng của một hồ sơ: họ tên, loại + số giấy tờ nguyên văn (D90), quốc tịch, điện thoại. */
  private infoOf(c: CustomerDTO): CtInfoOption[] {
    const idType = c.identificationCard ? this.data.idTypeName(c.identificationType) : '';
    return [
      { label: 'customer.fullName', value: c.fullName },
      { label: 'customer.identificationCard', value: [idType, c.identificationCard ?? ''].filter((s) => s !== '').join(' ') },
      { label: 'customer.nationalityId', value: c.nationalityName },
      { label: 'customer.phone', value: c.phone ?? '' },
    ];
  }

  /** «Xác nhận gộp»: chạy lệnh của M9; xong ⇒ đóng (true); bị từ chối ⇒ về M9 (false); chưa rõ ⇒ giữ hộp. */
  async confirm(): Promise<void> {
    if (this.saving) return;
    this.saving = true;
    try {
      const result = await this.data.submit();
      if (this.closed) return;
      if (result === 'done') this.dialogRef.close(true);
      else if (result === 'back') this.dialogRef.close(false);
    } finally {
      this.saving = false;
      if (!this.closed) this.cdr.markForCheck();
    }
  }

  /** «Huỷ» — khoá khi đang xử lý. */
  cancel(): void {
    if (this.saving) return;
    this.dialogRef.close(false);
  }
}
