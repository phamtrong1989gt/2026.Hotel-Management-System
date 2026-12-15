// parts/e-invoice-issues.component.ts — KHỐI VƯỚNG ở đầu thân ba hộp lập / sửa nháp (M4 · M5 · M10): vướng Chặn (đỏ) · Cảnh báo (cam) · câu lỗi không thuộc ô nào (mất phản hồi, không đủ quyền, máy chủ từ chối cả lệnh).
// Presentational (Input / Output). Vướng MUC_THUE_CHUA_ANH_XA có nút «Mở Ánh xạ mức thuế» (hộp cha mở màn ở tab mới). Lỗi của MỘT ô nằm TRÊN ô (lõi) — khối này chỉ cho vướng của CẢ nháp (xem NOFIELD-OK trong html).
import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { SharedModule } from '@ui/shared.module';
import type { EInvoiceIssueDTO } from '../e-invoice.model';

/** Mã vướng «mức thuế chưa ánh xạ» (api.yaml; Chặn — F-09-05). */
export const TAX_MAP_ISSUE_CODE = 'MUC_THUE_CHUA_ANH_XA';

@Component({
  selector: 'app-e-invoice-issues',
  standalone: true,
  imports: [SharedModule],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './e-invoice-issues.component.html',
})
export class EInvoiceIssuesComponent {
  readonly block = input<readonly EInvoiceIssueDTO[]>([]);
  readonly warn = input<readonly EInvoiceIssueDTO[]>([]);
  /** Câu lỗi không thuộc ô nào (rỗng ⇒ không hiện). */
  readonly errorText = input('');
  /** Có nút «Tải lại» cạnh câu lỗi (hộp sửa nạp lại nháp mới nhất). */
  readonly reloadable = input(false);
  readonly openTaxMap = output<void>();
  readonly reload = output<void>();
  readonly taxMapCode = TAX_MAP_ISSUE_CODE;
}
