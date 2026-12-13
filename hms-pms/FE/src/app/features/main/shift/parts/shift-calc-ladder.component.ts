// parts/shift-calc-ladder.component.ts — BẢNG PHÉP TÍNH tiền mặt phải có trong két (dev CHỐT 2026-12-12): Tiền đầu ca · + Thu (n) · − Hoàn (n) · − Nộp két (n) · − Chi (n) → dòng chân «Tiền mặt phải có trong két».
// DÙNG CHUNG cho hộp «Đóng ca» và khối «Tiền trong ca» của «Ca của tôi». Số trong ngoặc là số dòng cấu thành (4 số đếm của phiếu đóng ca).
// MỌI SỐ TIỀN là chữ số thường `g-num` căn phải trong CÙNG MỘT cột (dev 2026-12-12: nút bọc số làm số thụt vào, lệch «Tiền đầu ca» — nay không bọc nút).
// Xem chi tiết: dòng có chi tiết (số > 0) bấm được NGUYÊN DÒNG (`rowClickable` + `(rowClick)` của lõi: con trỏ tay + rê sáng), số của dòng đó hiện màu liên kết (token primary);
// cột hẹp cuối dòng có nút mũi tên (`g-button` text iconOnly + tên truy cập) — lõi bắt buộc có nút thật cho bàn phím; nút KHÔNG có `(click)` riêng vì lượt bấm nổi lên dòng (một lượt = một lần phát).
// Dòng không có chi tiết (Tiền đầu ca, số 0, dòng chân) để ô mũi tên trống nhưng cột vẫn chiếm chỗ ⇒ số thẳng hàng. THUẦN Input / Output.
import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';
import { SharedModule } from '@ui/shared.module';
import type { SimpleTableColumn } from '@ui/simple-table';
import { formatMoneyVi } from '@core/utils/money.util';
import { SHIFT_LINE_KIND } from '../shift.model';
import type { ShiftCloseSheetDTO, ShiftLineKind } from '../shift.model';

export interface ShiftCalcRow {
  label: string;
  sign: '' | '+' | '−';
  amount: number;
  /** Số dòng cấu thành; vắng ⇒ không hiện ngoặc. */
  count?: number;
  /** Loại khoản có chi tiết (thu / hoàn / nộp két / chi); vắng ⇒ dòng không bấm được. */
  kind?: ShiftLineKind;
}

@Component({
  selector: 'app-shift-calc-ladder',
  standalone: true,
  imports: [SharedModule],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './shift-calc-ladder.component.html',
  styleUrl: './shift-calc-ladder.component.scss',
})
export class ShiftCalcLadderComponent {
  /** Tiền đầu ca — dùng khi chưa có phiếu (chỉ một dòng). */
  readonly openingCash = input.required<number>();
  /** Phiếu đọc từ máy chủ; null = chưa có (đang nạp, lỗi hoặc không được đọc). */
  readonly sheet = input<ShiftCloseSheetDTO | null>(null);
  /** Bấm dòng (hoặc mũi tên cuối dòng) của một khoản: xem các dòng cấu thành. */
  readonly detail = output<ShiftLineKind>();

  readonly columns: SimpleTableColumn[] = [
    { key: 'label', label: 'shift.calc.title' },
    // Không khai `width` cho nhãn / số (bản đang chạy khai 120px): bảng tự co giãn nên số 13 chữ số không tràn (ca «số tiền rất lớn»). Đầu «Số tiền» căn phải đúng trên cột số.
    { key: 'amount', label: 'shift.movement.amount', align: 'end' },
    // Cột mũi tên: hẹp (nút 32px + đệm ô 2 × 12px = 56px = 3,5rem), đầu cột «Xem» (dev 2026-12-12).
    { key: 'go', label: 'shift.lines.view', align: 'center', width: '3.5rem' },
  ];

  readonly rows = computed<ShiftCalcRow[]>(() => {
    const s = this.sheet();
    if (!s) return [{ label: 'shift.diff.openingCash', sign: '', amount: this.openingCash() }];
    return [
      { label: 'shift.diff.openingCash', sign: '', amount: s.openingCash },
      { label: 'shift.calc.cashIn', sign: '+', amount: s.totalCashIn, count: s.cashInCount, kind: SHIFT_LINE_KIND.Receipt },
      { label: 'shift.calc.cashOut', sign: '−', amount: s.totalCashOut, count: s.cashOutCount, kind: SHIFT_LINE_KIND.Refund },
      { label: 'shift.diff.totalDrop', sign: '−', amount: s.totalDrop, count: s.dropCount, kind: SHIFT_LINE_KIND.Drop },
      { label: 'shift.diff.totalPayout', sign: '−', amount: s.totalPayout, count: s.payoutCount, kind: SHIFT_LINE_KIND.Payout },
    ];
  });

  /** Dòng «Tiền mặt phải có trong két» chỉ có khi đã có phiếu. Đối tượng MỚI mỗi lần phiếu đổi (bảng lõi là OnPush). */
  readonly footer = computed(() => {
    const s = this.sheet();
    return s ? { label: '', amount: this.money(s.expectedCash) } : null;
  });

  /** Dòng này xem được chi tiết: thuộc nhóm có chi tiết và có dòng (phiếu cũ không có số đếm ⇒ theo số tiền khác 0). */
  hasDetail(row: ShiftCalcRow): boolean { return row.kind !== undefined && (row.count ?? row.amount) > 0; }

  /** Bấm một dòng bất kỳ của bảng (lõi: `rowClickable` áp cho MỌI dòng, không chọn từng dòng) — chỉ dòng có chi tiết mới phát. */
  open(row: ShiftCalcRow): void {
    if (this.hasDetail(row)) this.detail.emit(row.kind!);
  }

  /** Định dạng số tiền VND nguyên có dấu phân cách hàng nghìn. */
  money(value: number): string { return formatMoneyVi(value, { maxDecimals: 0 }); }
}
