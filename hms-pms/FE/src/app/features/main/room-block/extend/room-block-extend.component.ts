// extend/room-block-extend.component.ts — M3 «Hộp gia hạn» (screens.yaml RoomBlockExtendForm, type: form-dialog create, dialog-md; K79 ExtendRoomBlock; F-02-06 M02-F06-EXTEND). HAI ô: Lý do* (KẾ THỪA của khoá cũ, sửa được, ≤ 500) ·
// Ngày cuối khoá dự kiến MỚI* (LỚN HƠN ngày cuối hiện tại và KHÔNG trước ngày hệ thống — R-02-06-18; không đạt ⇒ khoá nút Gia hạn). Đầu thân có dải CHỈ ĐỌC của khoá cũ (Phòng · Loại · Ngày bắt đầu · Ngày cuối dự kiến hiện tại + «Quá hạn dự kiến» nếu có)
// và câu «Khoá hiện tại sẽ được đóng và một khoá mới cùng loại bắt đầu từ [ngày]; phòng không có khoảng hở nhận khách». Mở từ nút dòng «Gia hạn» CHỈ ở khoá OutOfOrder chưa đóng (R-02-06-17) — khoá khác máy chủ từ chối ERR-STATE.
// RequestId MỚI cho MỖI lần mở hộp, giữ khi bấm lại, sinh MỚI sau Thành công / ERR-STATE (R-02-06-10, decisions #23). `ERR-DUP` = thành công (decisions #13). Lỗi chặn hiện `g-note` tông lỗi ĐẦU thân, GIỮ giá trị; thành công có cảnh báo ⇒ hộp đóng kèm phong bì
// để danh sách mở M5. Ngày hệ thống từ GetSystemDate (KHÔNG đồng hồ máy); chưa có ⇒ khoá nút (fail-closed). UI/UX theo ux/kinds, KHÔNG CSS riêng.
// ⚠️ ngOnInit KHÔNG `override` (base dialog không khai ngOnInit — noImplicitOverride).

import { Component, OnInit, Inject, Injector, ChangeDetectionStrategy } from '@angular/core';
import { MatDialogRef, MAT_DIALOG_DATA } from '@angular/material/dialog';
import { AbstractControl, FormGroup, ValidationErrors, Validators } from '@angular/forms';
import { firstValueFrom } from 'rxjs';
import { notBlank } from '@core/utils/field-validators.util';
import { SharedModule } from '@ui/shared.module';
import type { CtInfoOption } from '@ui/forms/ct-info/ct-info.model';
import { RoomBlockFormData, ROOM_BLOCK_REASON_MAX, ROOM_BLOCK_TYPE } from '../room-block.model';
import { RoomBlockService } from '../room-block.service';
import {
  buildExtendPayload, closeDateOf, extendMinDate, formatDmy, newRequestId, readSaveOutcome, validateExtendForm, type ExtendFormValues,
} from '../room-block.util';
import { RoomBlockDialogBase } from '../dialogs/room-block-dialog.base';

@Component({
  selector: 'app-room-block-extend',
  templateUrl: './room-block-extend.component.html',
  imports: [SharedModule],
  providers: [RoomBlockService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class RoomBlockExtendComponent extends RoomBlockDialogBase implements OnInit {
  /** Câu lỗi CHẶN của máy chủ (GATE-08 nguyên văn · «Khoá này đã được đóng» · «Chỉ gia hạn được khoá hỏng tạm thời» · …) hiện ở `g-note` đầu thân; '' khi không có. Giá trị đã nhập được GIỮ. */
  blockError = '';

  /** Các dòng CHỈ ĐỌC của khoá cũ (ct-info) — dựng MỘT lần ở `ngOnInit` (mảng mới mỗi vòng kiểm tra thay đổi làm control dựng lại khối). */
  facts: CtInfoOption[] = [];

  /** Mã ý định thao tác của lần mở hộp này (R-02-06-10): sinh MỘT lần, giữ khi bấm lại, đổi sau Thành công / ERR-STATE. */
  private requestId = newRequestId();

  /** Dựng hộp: gắn dialogRef + dữ liệu (khoá cũ ở `data.dto`) vào lớp nền; form gồm Lý do (điền sẵn lý do của khoá cũ, sửa được) và Ngày cuối dự kiến mới (bắt buộc). */
  constructor(
    dialogRef: MatDialogRef<RoomBlockExtendComponent>,
    @Inject(MAT_DIALOG_DATA) public override data: RoomBlockFormData,
    injector: Injector,
  ) {
    super(injector, dialogRef);
    this.form = this.fb.group({
      reason: [data?.dto?.reason ?? null, [Validators.required, notBlank, Validators.maxLength(ROOM_BLOCK_REASON_MAX)]],
      newPlannedEndDate: [null, [Validators.required]],
    }, { validators: [(group: AbstractControl) => this.groupError(group)] });   // FORM-REQ-NA: luật SO NGÀY (ngày mới lớn hơn ngày cuối hiện tại, không trước ngày hệ thống) chỉ khoá nút Lưu; hai ô bắt buộc tự có Validators.required trên FormControl
  }

  /**
   * Khởi tạo hộp: dựng `controlOptions` (nhãn / dấu *) THẲNG bằng `getAllControlOptions` — KHÔNG gọi `initFormWithDto`: hộp CÓ `data.dto` (khoá cũ) nên `initFormWithDto` sẽ gọi GetById mà RoomBlock không có endpoint đó
   * (decisions #1; fe-codegen-guide §1d «bản ghi KHÔNG thuộc service của hộp»). Rồi dựng dải chỉ đọc của khoá cũ và nạp ngày hệ thống.
   */
  ngOnInit() {
    this.controlOptions = this.appCommon.getAllControlOptions(this.form, this.modulePrefix);
    this.facts = this.buildFacts();
    this.loadSystemDate();
  }

  /** Luật cấp FORM (R-02-06-17…18): gom lỗi của `validateExtendForm` (Lý do · ngày mới lớn hơn ngày cuối hiện tại, không trước ngày hệ thống); chưa có ngày hệ thống ⇒ lỗi ⇒ Gia hạn khoá. Trả về: `{ block }` hoặc null. */
  private groupError(group: AbstractControl): ValidationErrors | null {
    const errors = validateExtendForm((group as FormGroup).getRawValue() as ExtendFormValues, this.data?.dto?.plannedEndDate, this.systemDate);
    return Object.keys(errors).length ? { block: errors } : null;
  }

  /** Ngày nhỏ nhất chọn được ở ô «Ngày cuối mới»: ngày lớn hơn trong (ngày hệ thống, ngày liền sau ngày cuối hiện tại) — R-02-06-18. Trả về: `yyyy-MM-dd` hoặc null. */
  protected override computeMinDate(): string | null {
    return extendMinDate(this.data?.dto?.plannedEndDate, this.systemDate);
  }

  /** Sau khi có ngày hệ thống: dựng lại câu «khoá mới bắt đầu từ [ngày]», kiểm lại form (ngày mới có thể đã chọn trước khi ngày hệ thống về). Tham số: `date` ngày hệ thống. */
  protected override onSystemDate(date: string): void {
    void date;
    this.form.updateValueAndValidity();
  }

  /** Bốn dòng chỉ đọc của khoá cũ: Phòng · Loại · Ngày bắt đầu · Ngày cuối dự kiến hiện tại (nhãn là khoá i18n — ct-info tự dịch; giá trị đã dựng sẵn). Trả về: mảng dòng. */
  private buildFacts(): CtInfoOption[] {
    const dto = this.data?.dto;
    const room = this.data?.room;
    const typeName = (this.categoryData?.roomBlockTypes ?? []).find((t: { id: number }) => t.id === dto?.type)?.name ?? '';
    return [
      { label: 'room-block.info.room', value: [room?.code ?? '', room?.roomTypeName ?? ''].filter((s) => s !== '').join(' · ') },
      { label: 'room-block.info.type', value: typeName },
      { label: 'room-block.info.startDate', value: formatDmy(dto?.startDate) },
      { label: 'room-block.info.plannedEndDate', value: formatDmy(dto?.plannedEndDate) },
    ];
  }

  /** Tiêu đề hộp: «Gia hạn khoá phòng [Mã]». */
  get titleText(): string {
    return this.translate.instant('room-block.modalExtend', { code: this.data?.room?.code ?? '' });
  }

  /** Khoá cũ đang QUÁ HẠN dự kiến (`isOverdue` của máy chủ — R-02-06-23) ⇒ hiện pill «Quá hạn dự kiến» cạnh dải chỉ đọc. */
  get overdue(): boolean {
    return this.data?.dto?.isOverdue === true;
  }

  /** Câu gợi ý «Khoá hiện tại sẽ được đóng và một khoá mới cùng loại bắt đầu từ [ngày]…»: ngày = ngày hệ thống, hoặc ngày bắt đầu cũ khi khoá cũ CHƯA bắt đầu (R-02-06-20); chưa biết ngày hệ thống ⇒ '' (ẩn câu). */
  get hintText(): string {
    const from = closeDateOf(this.data?.dto?.startDate, this.systemDate);
    return from ? this.translate.instant('room-block.extendHint', { date: formatDmy(from) }) : '';
  }

  /** Câu lỗi dưới ô «Ngày cuối mới»: bắt buộc (chỉ sau khi chạm ô) · không lớn hơn ngày cuối hiện tại · trước ngày hệ thống · chưa có ngày hệ thống; '' khi hợp lệ. */
  get newEndError(): string {
    const key = validateExtendForm(this.form.getRawValue() as ExtendFormValues, this.data?.dto?.plannedEndDate, this.systemDate).newPlannedEndDate;
    if (key === 'newEndRequired' && !this.form.get('newPlannedEndDate')?.touched) return '';
    return this.errorText(key);
  }

  /** Ghi chú dưới ô «Ngày cuối mới»: lỗi nếu có, không thì «Phải sau ngày cuối hiện tại và không trước ngày hệ thống». */
  get newEndNote(): string {
    return this.newEndError || this.translate.instant('room-block.note.newEndHint');
  }

  /**
   * Lưu CHUẨN của hộp (ghi đè saveApi của base) cho `g-dialog-footer`: khoá cũ không phải OutOfOrder / chưa có ngày hệ thống / form không hợp lệ ⇒ phong bì lỗi (footer toast, KHÔNG gửi); còn lại gửi `ExtendRoomBlock`.
   * Trả về: Promise phong bì thành công (footer toast + đóng, trả phong bì cho danh sách) hoặc `null` khi máy chủ từ chối — câu lỗi hiện ở `g-note` đầu thân, giá trị được GIỮ.
   */
  override saveApi = (_isEdit: boolean): any => {
    if (this.data?.dto?.type !== ROOM_BLOCK_TYPE.OutOfOrder) return this.errorResult(this.translate.instant('room-block.err.extendNotAllowed'));
    if (this.dateState !== 'ready') return this.errorResult(this.dateMessage || this.translate.instant('room-block.sysDateFailed'));
    if (!this.form?.valid) return this.errorResult(this.translate.instant('validate.format'));
    return this.send();
  };

  /**
   * Gửi MỘT lần ExtendRoomBlock rồi đọc kết quả (`readSaveOutcome`): thành công (kể cả ERR-DUP) ⇒ RequestId MỚI + trả phong bì; lỗi ⇒ câu của máy chủ ở `g-note`, RequestId MỚI CHỈ khi ERR-STATE, trả null.
   * Tác dụng phụ: POST /ExtendRoomBlock; đổi `blockError`, `requestId`.
   */
  private async send(): Promise<any> {
    this.blockError = '';
    const payload = buildExtendPayload(this.form.getRawValue() as ExtendFormValues, this.data?.dto?.id, this.requestId);
    const res = await firstValueFrom(this.service.extendRoomBlock(payload));
    const outcome = readSaveOutcome(res);
    if (outcome.renewRequestId) this.requestId = newRequestId();
    if (outcome.ok) return res;
    this.blockError = outcome.message || this.translate.instant('room-block.saveFailed');
    this.cdr.markForCheck();
    return null;
  }
}
