// form/room-block-form.component.ts — M2 «Hộp khoá phòng» (screens.yaml RoomBlockForm, type: form-dialog create, dialog-md; K78 CreateRoomBlock; F-02-06 M02-F06-ADD). Bốn ô: Loại* (OutOfOrder / OutOfService) · Lý do* (≤ 500, textarea) ·
// Ngày bắt đầu* (mặc định NGÀY HỆ THỐNG từ GetSystemDate, không chọn được ngày trước đó; chỉ NGÀY — UI-02-06-4) · Ngày cuối khoá dự kiến (BẮT BUỘC khi OutOfOrder; khoá `disabled` thật + trống khi OutOfService — R-02-06-5).
// CHỐNG GỬI TRÙNG (DC-08 / R-02-06-10 / 11; `submit` của lớp nền): bấm lại ĐÚNG nội dung ⇒ giữ `RequestId`, nội dung khác ⇒ `RequestId` khác (lệnh mới, decisions #42); sinh MỚI sau Thành công hoặc ERR-STATE (`Data.ResultCode`, decisions #23). Gửi lại cùng RequestId đã Thành công
// ⇒ máy chủ trả `Status true` + `IsDuplicate` ⇒ coi như thành công, KHÔNG báo lỗi (decisions #13). Lỗi chặn (kể cả thông điệp GATE-08 NGUYÊN VĂN) hiện `g-note` tông lỗi ĐẦU thân, GIỮ giá trị đã nhập (không toast). Thành công có cảnh báo ⇒ hộp đóng kèm phong bì
// để danh sách mở M5 SAU khi ghi (UI-02-06-3). Nút «Khoá phòng» khoá khi đang nạp ngày hệ thống; form lỗi (kể cả CHƯA có ngày hệ thống — lỗi `noSystemDate` trên ô Ngày bắt đầu, fail-closed) ⇒ bấm thì footer [jumpToInvalid] nhảy tới ô lỗi đầu.
// Lỗi của ô ngày = validator trên control (`startDateRule` / `plannedEndRule` của lớp nền — CÙNG luật `validateBlockForm`), ô ngày LÕI tự hiện câu dưới ô — KHÔNG chữ lỗi tự vẽ (UL34). Mọi màn đơn giản ⇒ theo ux/kinds, KHÔNG CSS riêng.
// ⚠️ ngOnInit KHÔNG `override` (base dialog không khai ngOnInit — noImplicitOverride).

import { Component, OnInit, Inject, Injector, ChangeDetectionStrategy } from '@angular/core';
import { MatDialogRef, MAT_DIALOG_DATA } from '@angular/material/dialog';
import { Validators } from '@angular/forms';
import { notBlank } from '@core/utils/field-validators.util';
import { SharedModule } from '@ui/shared.module';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { RoomBlockFormData, ROOM_BLOCK_REASON_MAX, ROOM_BLOCK_TYPE } from '../room-block.model';
import { RoomBlockService } from '../room-block.service';
import { buildCreatePayload, dateOnlyToDate, formatDmy, type BlockFormValues } from '../room-block.util';
import { RoomBlockDialogBase } from '../dialogs/room-block-dialog.base';

@Component({
  selector: 'app-room-block-form',
  templateUrl: './room-block-form.component.html',
  imports: [SharedModule],
  providers: [RoomBlockService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class RoomBlockFormComponent extends RoomBlockDialogBase implements OnInit {
  /** Dựng hộp: gắn dialogRef + dữ liệu phòng vào lớp nền và khai form — Loại mặc định OutOfOrder (như hình phác SRS), Lý do (≤ 500, không toàn khoảng trắng), Ngày bắt đầu (điền sau khi có ngày hệ thống), Ngày cuối dự kiến (bắt buộc khi OutOfOrder). */
  constructor(
    dialogRef: MatDialogRef<RoomBlockFormComponent>,
    @Inject(MAT_DIALOG_DATA) public override data: RoomBlockFormData,
    injector: Injector,
  ) {
    super(injector, dialogRef);
    this.form = this.fb.group({
      type: [ROOM_BLOCK_TYPE.OutOfOrder, [Validators.required]],
      reason: [null, [Validators.required, notBlank, Validators.maxLength(ROOM_BLOCK_REASON_MAX)]],
      startDate: [null, [Validators.required, this.startDateRule]],          // R-02-06-4 · luật đứng SAU required (câu riêng đè `required: true`)
      plannedEndDate: [null, [Validators.required, this.plannedEndRule]],    // R-02-06-5 · syncPlannedEnd gắn / gỡ theo Loại
    });
  }

  /** Khởi tạo hộp: dựng `controlOptions` (nhãn / dấu *), nối đổi Loại ⇒ đồng bộ ô «Ngày cuối dự kiến» và đổi Ngày bắt đầu ⇒ kiểm lại ô ngày cuối (luật «không trước ngày bắt đầu»), rồi nạp ngày hệ thống. Không có bản ghi nên base không gọi GetById. */
  ngOnInit() {
    this.initFormWithDto();
    this.form.get('type')?.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => this.syncPlannedEnd());
    this.form.get('startDate')?.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => this.revalidate('plannedEndDate'));
    this.syncPlannedEnd();
    this.revalidate('startDate');   // lúc dựng ô chưa gắn nhóm ⇒ luật chưa chạy; kiểm lại để có câu riêng
    this.loadSystemDate();
  }

  /** Sau khi có ngày hệ thống: điền «Ngày bắt đầu» mặc định = ngày hệ thống (chỉ khi ô còn trống — không đè ngày người dùng đã chọn) rồi kiểm lại ô (luật «không trước ngày hệ thống» đọc ngày vừa về). Tham số: `date` ngày hệ thống. */
  protected override onSystemDate(date: string): void {
    const start = this.form.get('startDate');
    if (start && !start.value) start.setValue(dateOnlyToDate(date));
    this.revalidate('startDate');
  }

  /** Tiêu đề hộp: «Khoá phòng [Mã]». */
  get titleText(): string {
    return this.translate.instant('room-block.modalCreate', { code: this.data?.room?.code ?? '' });
  }

  /** Dải chỉ đọc đầu thân: «Phòng [Mã] · [Loại phòng] · Ngày hệ thống [dd/MM/yyyy]» (chưa có ngày ⇒ «—»). */
  get stripText(): string {
    const room = this.data?.room;
    const first = this.translate.instant('room-block.strip', { code: room?.code ?? '' });
    const date = this.translate.instant('room-block.systemDate', { date: formatDmy(this.systemDate) || '—' });
    return [first, room?.roomTypeName ?? '', date].filter((s) => s.trim() !== '').join(' · ');
  }

  /** Ghi chú GỢI Ý dưới ô «Ngày cuối khoá dự kiến» (không phải lỗi — lỗi do ô ngày lõi tự hiện): «Khoá dài hạn không có ngày cuối» khi OutOfService (ô khoá), ngược lại «Ngày cuối cùng phòng còn bị khoá theo kế hoạch, tính cả ngày đó». */
  get plannedEndNote(): string {
    return this.translate.instant(this.form.get('plannedEndDate')?.disabled ? 'room-block.note.plannedLocked' : 'room-block.note.plannedHint');
  }

  /**
   * Lưu CHUẨN của hộp (ghi đè saveApi của base) cho `g-dialog-footer`: chưa có ngày hệ thống / form không hợp lệ ⇒ phong bì lỗi (footer toast, KHÔNG gửi); còn lại gửi `CreateRoomBlock` qua `submit` của lớp nền.
   * Trả về: Promise phong bì thành công (footer toast + đóng, trả phong bì cho danh sách) hoặc `null` khi máy chủ từ chối — câu lỗi hiện ở `g-note` đầu thân, hộp GIỮ nguyên giá trị. Lỗi mạng / HTTP ném cho footer bắt.
   */
  override saveApi = (_isEdit: boolean): any => {
    if (this.dateState !== 'ready') return this.errorResult(this.dateMessage || this.translate.instant('room-block.sysDateFailed'));
    if (!this.form?.valid) return this.errorResult(this.translate.instant('validate.format'));
    return this.submit(buildCreatePayload(this.form.getRawValue() as BlockFormValues, this.data?.room?.id, ''), (payload) => this.service.createRoomBlock(payload));
  };
}
