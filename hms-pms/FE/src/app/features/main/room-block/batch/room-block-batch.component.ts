// batch/room-block-batch.component.ts — B6 «Hộp khoá phòng HÀNG LOẠT» (screens.yaml RoomBlockBatchForm, type: form-dialog create, dialog-md; R-02-05-40 / 44, decisions #2 / #15): mở từ THANH HÀNG LOẠT của màn Room (#11) cho các phòng đã chọn (≤ 100).
// CÙNG bốn ô như M2 (Loại* · Lý do* · Ngày bắt đầu* mặc định ngày hệ thống · Ngày cuối dự kiến — bắt buộc khi OutOfOrder, khoá + trống khi OutOfService) + dòng «Số phòng đã chọn: N (tối đa 100)». KHÔNG ô RequestId (khoá idempotency của lô do máy chủ ghép hash bộ giá trị — lessons #12).
// Hộp KHÔNG ghi gì (như hộp hàng loạt của Room): «Khoá N phòng» chỉ ĐÓNG và trả MỘT bộ giá trị cho màn Room, nơi `runBulk` của lớp nền gọi BatchCreate — xác nhận MỘT lần cho cả lô; kết quả TỪNG phòng (Hợp lệ / Lỗi kèm thông điệp:
// GATE_BLOCKED · GATE_UNAVAILABLE · ERR-STATE) hiện ở bảng kết quả CHUẨN của lõi (BulkResultDialog). Cảnh báo của cổng chỉ ghi log máy chủ — KHÔNG có M5 từng phòng (decisions #15). Quyền RIÊNG RoomBlock/BatchCreate (Quản trị viên).
// Ngày hệ thống từ GetSystemDate (KHÔNG đồng hồ máy); chưa có ⇒ khoá nút (fail-closed). UI/UX theo ux/kinds, KHÔNG CSS riêng. ⚠️ ngOnInit KHÔNG `override` (noImplicitOverride).
// Lỗi của ô ngày = validator trên control (`startDateRule` / `plannedEndRule` của lớp nền — CÙNG luật M2), ô ngày LÕI tự hiện dưới ô — KHÔNG chữ lỗi tự vẽ (UL34). Nút chạy KHÔNG khoá vì lỗi ô:
// bấm khi form lỗi ⇒ đánh dấu mọi ô đã chạm + nhảy tới ô lỗi đầu (`focusFirstInvalid` của lõi — như [jumpToInvalid] của footer).

import { Component, OnInit, Inject, Injector, ChangeDetectionStrategy, ElementRef, inject } from '@angular/core';
import { MatDialogRef, MAT_DIALOG_DATA } from '@angular/material/dialog';
import { Validators } from '@angular/forms';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { notBlank } from '@core/utils/field-validators.util';
import { SharedModule } from '@ui/shared.module';
import { focusFirstInvalid } from '@ui/dialogs/dialog-save-flow/focus-first-invalid';
import { RoomBlockFormData, ROOM_BLOCK_BATCH_MAX, ROOM_BLOCK_REASON_MAX, ROOM_BLOCK_TYPE } from '../room-block.model';
import { RoomBlockService } from '../room-block.service';
import { dateOnlyToDate, type BlockFormValues } from '../room-block.util';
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
  /** Phần tử gốc của hộp — nơi `focusFirstInvalid` tìm ô lỗi đầu tiên khi bấm «Khoá N phòng» lúc form còn lỗi. */
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);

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
      startDate: [null, [Validators.required, this.startDateRule]],          // CÙNG luật và thông điệp với M2 (R-02-06-4) · luật đứng SAU required
      plannedEndDate: [null, [Validators.required, this.plannedEndRule]],    // R-02-06-5 · syncPlannedEnd gắn / gỡ theo Loại
    });
  }

  /** Khởi tạo hộp: dựng `controlOptions` (nhãn / dấu *), nối đổi Loại ⇒ đồng bộ ô «Ngày cuối dự kiến» và đổi Ngày bắt đầu ⇒ kiểm lại ô ngày cuối, rồi nạp ngày hệ thống. Không có bản ghi nên base không gọi GetById. */
  ngOnInit() {
    this.initFormWithDto();
    this.form.get('type')?.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => this.syncPlannedEnd());
    this.form.get('startDate')?.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => this.revalidate('plannedEndDate'));
    this.syncPlannedEnd();
    this.revalidate('startDate');   // lúc dựng ô chưa gắn nhóm ⇒ luật chưa chạy; kiểm lại để có câu riêng
    this.loadSystemDate();
  }

  /** Sau khi có ngày hệ thống: điền «Ngày bắt đầu» mặc định = ngày hệ thống (chỉ khi ô còn trống) rồi kiểm lại ô (luật «không trước ngày hệ thống»). Tham số: `date` ngày hệ thống. */
  protected override onSystemDate(date: string): void {
    const start = this.form.get('startDate');
    if (start && !start.value) start.setValue(dateOnlyToDate(date));
    this.revalidate('startDate');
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

  /** Nút «Khoá N phòng» mở khi: ĐÃ có ngày hệ thống và số phòng trong 1–100. KHÔNG khoá vì lỗi ô (form lỗi ⇒ bấm thì nhảy tới ô lỗi — `confirm`). */
  get canConfirm(): boolean {
    return this.dateState === 'ready' && this.sizeOk;
  }

  /** Ghi chú GỢI Ý dưới ô «Ngày cuối khoá dự kiến» (không phải lỗi — lỗi do ô ngày lõi tự hiện): «Khoá dài hạn không có ngày cuối» (OutOfService) hoặc câu giải thích «tính cả ngày đó». */
  get plannedEndNote(): string {
    return this.translate.instant(this.form.get('plannedEndDate')?.disabled ? 'room-block.note.plannedLocked' : 'room-block.note.plannedHint');
  }

  /**
   * Bấm «Khoá N phòng»: chưa đủ điều kiện (ngày hệ thống / số phòng) ⇒ không làm gì; form còn lỗi (cùng luật M2) ⇒ đánh dấu mọi ô đã chạm + nhảy tới ô lỗi đầu; hợp lệ ⇒ ĐÓNG hộp và trả bộ giá trị
   * `{ type, reason, startDate, plannedEndDate }` cho màn Room (nơi `runBulk` gọi BatchCreate). Hộp KHÔNG ghi gì.
   */
  async confirm(): Promise<void> {
    if (!this.canConfirm) return;
    if (this.form.invalid) { await this.revealErrors(); return; }
    this.close(this.form.getRawValue() as BlockFormValues);
  }

  /** Hiện lỗi của mọi ô rồi đưa con trỏ tới ô lỗi ĐẦU TIÊN (`focusFirstInvalid` của lõi — cùng hành vi [jumpToInvalid] của footer). Tác dụng phụ: markAllAsTouched, vẽ lại, cuộn + focus. */
  private async revealErrors(): Promise<void> {
    this.form.markAllAsTouched();
    this.cdr.detectChanges();
    await focusFirstInvalid(this.host.nativeElement);
  }
}
