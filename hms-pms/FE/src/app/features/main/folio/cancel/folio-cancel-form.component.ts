// cancel/folio-cancel-form.component.ts — M13 «Hộp Huỷ giao dịch» (form-dialog create-only, dialog-lg, tông warn; F-08-04 K16, R-08-04-4…25). Liệt kê giao dịch ĐANG HIỆN đã chọn (lessons #19) + tổng giá trị huỷ; lý do 1–500;
// ô «Có trả hoặc nhận tiền mặt thật» ở dòng TIỀN MẶT đã gắn ca (mặc định Có; chọn Không chỉ hợp lệ khi ca đã chốt — máy chủ từ chối `HASREALCASH_INVALID` nếu ca còn mở; DTO chưa có trạng thái ca ⇒ GAP).
// Nút «Xác nhận thực hiện» (nguy hiểm, KHÔNG nhận focus mặc định) khoá khi chưa nhập lý do, quá 200 dòng hoặc đang xử lý; giao dịch vướng (GATE-07) ⇒ giữ hộp + thông điệp máy chủ ở đầu thân + TÔ ĐỎ đúng các dòng
// máy chủ báo ở `blockedIds` (đợt 2, A-111 · 6c).
import { ChangeDetectionStrategy, Component, Inject, Injector, OnInit } from '@angular/core';
import { AbstractControl, Validators } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { SharedModule } from '@ui/shared.module';
import { OpenShiftButtonComponent } from '../../../shared/open-shift-button.component';
import type { SimpleTableColumn } from '@ui/simple-table';
import { GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import { FOLIO_MAX_SELECTED, FOLIO_TEXT_MAX, FolioTransactionDTO } from '../folio.model';
import { FolioService } from '../folio.service';
import { FolioWriteBase, FolioWriteData } from '../folio.write-base';
import { buildCancelPayload, cancelTotal, cleanText, needsRealCashFlag, txLabel } from '../folio.util';
import { folioTxColumns, trackTxId } from '../folio.table.util';

export interface FolioCancelData extends FolioWriteData {
  /** Dòng ĐANG HIỆN đã chọn ở M1 (1–200), cùng một bill. */
  rows: FolioTransactionDTO[];
}

@Component({
  selector: 'app-folio-cancel-form',
  templateUrl: './folio-cancel-form.component.html',
  imports: [SharedModule, OpenShiftButtonComponent, GErrorStateComponent, GSkeletonComponent],
  // Công tắc trong dòng bảng gọn: bỏ vùng chạm 48px, nếu không dòng thấp làm thân hộp cuộn thừa.
  styleUrl: './folio-cancel-form.component.scss',
  providers: [FolioService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class FolioCancelFormComponent extends FolioWriteBase implements OnInit {
  /** Lựa chọn «Có trả hoặc nhận tiền mặt thật» theo Id giao dịch (mặc định Có). */
  realCash: Record<number, boolean> = {};
  /** Trần số giao dịch của một lệnh huỷ (máy chủ trả MỘT thông điệp chung khi có dòng vướng nên chưa tô đỏ từng dòng — GAP). */
  readonly maxSelected = FOLIO_MAX_SELECTED;
  /** Cột của bảng «Giao dịch sẽ huỷ»; cột «tiền mặt thật» chỉ có khi một dòng thuộc diện hỏi. */
  columns: SimpleTableColumn<FolioTransactionDTO>[] = [];

  /** Dựng form (một ô lý do) và bộ giữ mã RequestIntent của lệnh Huỷ (một ý định theo tập dòng chọn). */
  constructor(
    dialogRef: MatDialogRef<FolioCancelFormComponent>,
    @Inject(MAT_DIALOG_DATA) public override data: FolioCancelData,
    injector: Injector,
  ) {
    super(injector, dialogRef, `cancel:${data.reservationId}:${[...data.rows.map((r) => r.id)].sort((a, b) => a - b).join('-')}`);
    this.form = this.fb.group({
      reason: [null, [(c: AbstractControl) => (cleanText(c.value) === null ? { required: true } : null), Validators.maxLength(FOLIO_TEXT_MAX)]],
    });
  }

  /** Gắn nhãn, mặc định «Có» cho mọi dòng tiền mặt, nạp ngữ cảnh «service» lấy ngày hệ thống. */
  ngOnInit(): void {
    this.initFormWithDto();
    this.columns = [
      // Hộp này nhiều cột hơn hộp chuyển: giữ chỗ cho tên dịch vụ để không xuống nhiều dòng.
      ...folioTxColumns(() => this.translate.instant('folio.card.noRoomShort')).map((col) => (col.key === 'serviceName' ? { ...col, width: '12rem' } : col)),
      { key: 'isCash', label: 'folio.col.cash' },
      ...(this.anyFlag ? [{ key: 'realCash', label: 'folio.cancel.realCash' }] : []),
    ];
    for (const row of this.data.rows) if (needsRealCashFlag(row)) this.realCash[row.id] = true;
    this.load();
  }

  /** Dựng tiêu đề hộp từ khoá dịch của chức năng. */
  get titleText(): string { return this.translate.instant('folio.cancel.title'); }

  /** Khoá theo dõi dòng của bảng (ô công tắc «tiền mặt thật» đi theo Id giao dịch, không theo chỉ số). */
  readonly trackRow = trackTxId;

  /** Tên đọc được của giao dịch vướng (dòng của bảng «Giao dịch sẽ huỷ»). */
  protected override txLabelOf(id: number): string | null {
    const row = this.data.rows.find((r) => r.id === id);
    return row ? txLabel(row) : null;
  }

  /** Tổng giá trị huỷ = tổng `total` các dòng đã chọn. */
  get total(): number { return cancelTotal(this.data.rows); }

  /** Quá 200 dòng ⇒ khoá nút (máy chủ vẫn kiểm). */
  get tooMany(): boolean { return this.data.rows.length > FOLIO_MAX_SELECTED; }

  /** Có dòng nào thuộc diện hỏi «tiền mặt thật» không (tiền mặt của ca đã chốt — R-08-04-18); không có thì ẩn cả cột. */
  get anyFlag(): boolean { return this.data.rows.some((r) => needsRealCashFlag(r)); }

  /** Dòng có ô «Có trả hoặc nhận tiền mặt thật». */
  hasFlag(row: FolioTransactionDTO): boolean { return needsRealCashFlag(row); }

  /** Đặt lựa chọn «Có / Không» của một dòng tiền mặt. */
  setFlag(row: FolioTransactionDTO, on: boolean): void {
    this.realCash = { ...this.realCash, [row.id]: on };
    this.cdr.markForCheck();
  }

  /**
   * Huỷ KHÔNG theo điều kiện mở của hộp ghi dịch vụ: đơn không còn phòng Giữ chỗ / Đang ở vẫn phải huỷ được phí huỷ để hoàn tác (R-08-04-8).
   * Ngữ cảnh chỉ để lấy ngày hệ thống; máy chủ kiểm mọi điều kiện huỷ.
   */
  override get blockedReason(): string | null { return null; }

  /** Nút «Huỷ giao dịch» bấm được khi đã nạp xong, biết ngày hệ thống và không đang gửi / đang hỏi xác nhận. Trả về: có cho gửi không. */
  protected override get canSend(): boolean {
    return this.loadState === 'ready' && this.expectedDate !== null && !this.saving && !this.asking;
  }

  /** Nạp ngữ cảnh (lấy ngày hệ thống làm ExpectedDate). */
  load(): void {
    this.loadContext('service', null);
  }

  override saveApi = (_isEdit: boolean): any => {
    if (this.asking) return null;   // đang hỏi xác nhận: bỏ lần bấm thừa, không báo lỗi
    if (!this.canSend || !this.form.valid || this.tooMany || this.data.rows.length === 0) return this.errorResult(this.translate.instant('validate.format'));
    return this.save();
  };

  /** Gửi lệnh Huỷ theo ý định; thành công ⇒ M1 nạp lại, hộp đóng. */
  private async save(): Promise<any> {
    const draft = buildCancelPayload(this.reservationId, this.data.rows, this.realCash, this.form.getRawValue().reason, this.expectedDate, '');
    return this.submit(draft, (requestId) => this.service.cancelTransaction({ ...draft, requestId }), { kind: 'service', paymentKind: null });
  }
}
