// batch/room-block-batch.component.ts — B6 «Hộp khoá phòng HÀNG LOẠT» (screens.yaml RoomBlockBatchForm, type: form-dialog create, dialog-md; R-02-05-40 / 44, decisions #2 / #15): mở từ THANH HÀNG LOẠT của màn Room (#11) cho các phòng đã chọn (≤ 100).
// CÙNG bốn ô như M2 (Loại* · Lý do* · Ngày bắt đầu* mặc định ngày hệ thống · Ngày cuối dự kiến — bắt buộc khi OutOfOrder, khoá + trống khi OutOfService) + dòng «Số phòng đã chọn: N (tối đa 100)». KHÔNG ô RequestId (khoá idempotency của lô do máy chủ ghép hash bộ giá trị — lessons #12).
// Hộp KHÔNG ghi gì (như hộp hàng loạt của Room): «Khoá N phòng» chỉ ĐÓNG và trả MỘT bộ giá trị cho màn Room, nơi `runBulk` của lớp nền gọi BatchCreate — xác nhận MỘT lần cho cả lô; kết quả TỪNG phòng (Hợp lệ / Lỗi kèm thông điệp:
// GATE_BLOCKED · GATE_UNAVAILABLE · ERR-STATE) hiện ở bảng kết quả CHUẨN của lõi (BulkResultDialog). Cảnh báo của cổng chỉ ghi log máy chủ — KHÔNG có M5 từng phòng (decisions #15). Quyền RIÊNG RoomBlock/BatchCreate (Quản trị viên).
// Ngày hệ thống từ GetSystemDate (KHÔNG đồng hồ máy); chưa có ⇒ khoá nút (fail-closed). UI/UX theo ux/kinds, KHÔNG CSS riêng. ⚠️ ngOnInit KHÔNG `override` (noImplicitOverride).

import { Component, OnInit, Inject, Injector, ChangeDetectionStrategy } from '@angular/core';
import { MatDialogRef, MAT_DIALOG_DATA } from '@angular/material/dialog';
import { AbstractControl, FormGroup, ValidationErrors, Validators } from '@angular/forms';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { notBlank } from '@core/utils/field-validators.util';
import { SharedModule } from '@ui/shared.module';
import { RoomBlockFormData, ROOM_BLOCK_BATCH_MAX, ROOM_BLOCK_REASON_MAX, ROOM_BLOCK_TYPE } from '../room-block.model';
import { RoomBlockService } from '../room-block.service';
import { dateOnlyToDate, validateBlockForm, type BlockFormValues } from '../room-block.util';
import { RoomBlockDialogBase } from '../dialogs/room-block-dialog.base';

@Component({
  selector: 'app-room-block-batch',
  templateUrl: './room-block-batch.component.html',
  imports: [SharedModule],
  providers: [RoomBlockService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class RoomBlockBatchComponent extends RoomBlockDialogBase implements OnInit {
  /** Dựng hộp: gắn dialogRef + dữ liệu (`data.roomIds` = Id PHÒNG đã chọn, ≤ 100) vào lớp nền và khai form — Loại mặc định OutOfOrder, Lý do, Ngày bắt đầu (điền sau khi có ngày hệ thống), Ngày cuối dự kiến (bắt buộc khi OutOfOrder). */
  constructor(
    dialogRef: MatDialogRef<RoomBlockBatchComponent>,
    @Inject(MAT_DIALOG_DATA) public override data: RoomBlockFormData,
    injector: Injector,
  ) {
    super(injector, dialogRef);
    this.form = this.fb.group({
      type: [ROOM_BLOCK_TYPE.OutOfOrder, [Validators.required]],
      reason: [null, [Validators.required, notBlank, Validators.maxLength(ROOM_BLOCK_REASON_MAX)]],
      startDate: [null, [Validators.required]],
      plannedEndDate: [null, [Validators.required]],
    }, { validators: [(group: AbstractControl) => this.groupError(group)] });   // FORM-REQ-NA: luật SO NGÀY (bắt đầu không trước ngày hệ thống, ngày cuối không trước ngày bắt đầu) chỉ khoá nút chạy; các ô bắt buộc tự có Validators.required trên FormControl
  }

  /** Khởi tạo hộp: dựng `controlOptions` (nhãn / dấu *), nối đổi Loại ⇒ đồng bộ ô «Ngày cuối dự kiến», rồi nạp ngày hệ thống. Không có bản ghi nên base không gọi GetById. */
  ngOnInit() {
    this.initFormWithDto();
    this.form.get('type')?.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => this.syncPlannedEnd());
    this.syncPlannedEnd();
    this.loadSystemDate();
  }

  /** Luật cấp FORM — CÙNG luật và thông điệp với M2 (R-02-06-2…5): kiểm bộ giá trị MỘT lần TRƯỚC khi chạm phòng nào; chưa có ngày hệ thống ⇒ lỗi ⇒ khoá nút. Trả về: `{ block }` hoặc null. */
  private groupError(group: AbstractControl): ValidationErrors | null {
    const errors = validateBlockForm((group as FormGroup).getRawValue() as BlockFormValues, this.systemDate);
    return Object.keys(errors).length ? { block: errors } : null;
  }

  /** Sau khi có ngày hệ thống: điền «Ngày bắt đầu» mặc định = ngày hệ thống (chỉ khi ô còn trống) rồi kiểm lại form. Tham số: `date` ngày hệ thống. */
  protected override onSystemDate(date: string): void {
    const start = this.form.get('startDate');
    if (start && !start.value) start.setValue(dateOnlyToDate(date));
    this.form.updateValueAndValidity();
  }

  /** Số phòng đã chọn (hiện ở dòng «Số phòng đã chọn: N»). */
  get roomCount(): number {
    return this.data?.roomIds?.length ?? 0;
  }

  /** Số phòng đã chọn nằm trong 1–100 (R53.G)? Ngoài khoảng ⇒ khoá nút chạy (màn Room cũng không mở hộp khi quá 100). */
  get sizeOk(): boolean {
    return this.roomCount >= 1 && this.roomCount <= ROOM_BLOCK_BATCH_MAX;
  }

  /** Tiêu đề hộp: «Khoá phòng hàng loạt». */
  get titleText(): string {
    return this.translate.instant('room-block.modalBatch');
  }

  /** Dòng hướng dẫn: «Số phòng đã chọn: N (tối đa 100). Cùng một bộ giá trị được áp cho mọi phòng; phòng lỗi hiện ở bảng kết quả, không hoàn lại phòng khác.» */
  get hintText(): string {
    return this.translate.instant('room-block.batchHint', { n: this.roomCount, max: ROOM_BLOCK_BATCH_MAX });
  }

  /** Nhãn nút chạy: «Khoá N phòng». */
  get runLabel(): string {
    return this.translate.instant('room-block.batchRun', { n: this.roomCount });
  }

  /** Nút «Khoá N phòng» mở khi: form hợp lệ (cùng luật M2), ĐÃ có ngày hệ thống và số phòng trong 1–100. */
  get canConfirm(): boolean {
    return this.dateState === 'ready' && this.sizeOk && this.form.valid;
  }

  /** Câu lỗi dưới ô «Ngày bắt đầu» (bắt buộc chỉ sau khi chạm ô · trước ngày hệ thống · chưa có ngày hệ thống); '' khi hợp lệ. */
  get startDateError(): string {
    const key = validateBlockForm(this.form.getRawValue() as BlockFormValues, this.systemDate).startDate;
    if (key === 'startRequired' && !this.form.get('startDate')?.touched) return '';
    return this.errorText(key);
  }

  /** Câu lỗi dưới ô «Ngày cuối khoá dự kiến» (bắt buộc chỉ sau khi chạm ô · trước ngày bắt đầu); '' khi hợp lệ hoặc ô đã khoá. */
  get plannedEndError(): string {
    const key = validateBlockForm(this.form.getRawValue() as BlockFormValues, this.systemDate).plannedEndDate;
    if (key === 'plannedRequired' && !this.form.get('plannedEndDate')?.touched) return '';
    return this.errorText(key);
  }

  /** Ghi chú dưới ô «Ngày cuối khoá dự kiến»: lỗi nếu có; không thì «Khoá dài hạn không có ngày cuối» (OutOfService) hoặc câu giải thích «tính cả ngày đó». */
  get plannedEndNote(): string {
    if (this.plannedEndError) return this.plannedEndError;
    return this.translate.instant(this.form.get('plannedEndDate')?.disabled ? 'room-block.note.plannedLocked' : 'room-block.note.plannedHint');
  }

  /** Bấm «Khoá N phòng»: chưa đủ điều kiện ⇒ đánh dấu mọi ô đã chạm để hiện lỗi; đủ ⇒ ĐÓNG hộp và trả bộ giá trị `{ type, reason, startDate, plannedEndDate }` cho màn Room (nơi `runBulk` gọi BatchCreate). Hộp KHÔNG ghi gì. */
  confirm(): void {
    if (!this.canConfirm) { this.form.markAllAsTouched(); return; }
    this.close(this.form.getRawValue() as BlockFormValues);
  }
}
