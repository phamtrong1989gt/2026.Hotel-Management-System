// housekeeping-edit.component.ts — M1 «Hộp cập nhật buồng phòng» (screens.yaml HousekeepingForm: form-dialog, dialog-md, CHỈ Sửa — UI-05-03-1; F-05-03 R-05-03-7…14, -38).
// Mở: nạp lại phòng mới nhất (GetById — K65 bước 1); giá trị MONG ĐỢI = trạng thái lúc nạp (R-05-03-8). Hai ô: Trạng thái* (select từ enum — UI-05-03-2) · Ghi chú (≤ 500 ký tự SAU khi cắt — R-05-03-7).
// Vùng chỉ đọc: Loại phòng · Khu vực · Tầng · nhãn Ghi chú nâng cao (mọi Type — R-05-03-13) · «Cập nhật lần cuối lúc …». Lỗi chặn (ERR-STATE / ERR-BUSY / ngừng sử dụng) = g-note lỗi ĐẦU THÂN, giữ giá trị đã nhập;
// ERR-STATE kèm nút «Tải lại» (đọc lại phòng, đặt lại giá trị mong đợi, KHÔNG đóng hộp, giữ ghi chú đã gõ — UI-05-03-5). Thiếu quyền Update ⇒ hai ô disabled, footer ẩn Lưu (R-05-03-38).
// GHI CHÚ KHÔNG BỊ ĐÈ (cùng luật hộp buồng phòng của Sơ đồ phòng, decisions #20): máy chủ chỉ so TRẠNG THÁI nên hộp ĐỌC LẠI ngay trước khi ghi — không đọc được thì không ghi; không sửa ghi chú ⇒ gửi ghi chú ĐANG LƯU;
// đã sửa mà người khác vừa đổi ⇒ chưa ghi, cho thấy ghi chú của họ, bấm Lưu lần nữa mới ghi.

import { Component, OnInit, OnDestroy, Inject, Injector, ChangeDetectionStrategy } from '@angular/core';
import { MatDialogRef, MAT_DIALOG_DATA } from '@angular/material/dialog';
import { AbstractControl, ValidationErrors, Validators } from '@angular/forms';
import { firstValueFrom } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { BaseDialogModuleComponent } from '@ui/base/base-dialog-module.component';
import type { ContextChange } from '@core/services/role-context.service';
import { HOUSEKEEPING_NOTE_MAX, HousekeepingRoomDTO, HousekeepingUpdateCommand } from '../housekeeping.model';
import { HousekeepingService } from '../housekeeping.service';
import { buildUpdatePayload, noteLength, noteTooLong, normalizeNote, readUpdateOutcome } from '../housekeeping.util';
import { sameHotel } from '../../../shared/catalog-edit-stamp.util';

/** Ghi chú vượt 500 ký tự SAU khi cắt đầu cuối (R-05-03-7) ⇒ lỗi `maxlength` (khoá Lưu). */
function noteMax(control: AbstractControl): ValidationErrors | null {
  return noteTooLong(control.value) ? { maxlength: { requiredLength: HOUSEKEEPING_NOTE_MAX, actualLength: noteLength(control.value) } } : null;
}

@Component({
  selector: 'app-housekeeping-edit',
  templateUrl: './housekeeping-edit.component.html',
  imports: [SharedModule],
  providers: [HousekeepingService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class HousekeepingEditComponent
  extends BaseDialogModuleComponent<HousekeepingRoomDTO, HousekeepingUpdateCommand, HousekeepingService>
  implements OnInit, OnDestroy {
  override modulePrefix = 'housekeeping';

  /** Hộp Sửa gọi GetById ⇒ đổ dto MỘT lần khi chi tiết về, không nháy (form-dialog.md T1–T5; dev 2026-12-24 chốt review UX S6). */
  protected override readonly patchDtoOnce = true;

  /** Bản ghi đã nạp lại (vùng chỉ đọc). */
  room: HousekeepingRoomDTO | null = null;

  /** Vùng chỉ đọc vẽ NGAY từ dòng lưới (`data.dto`) rồi thay bằng bản GetById khi về — dải không chèn sau API, hộp không nhảy. */
  get roomView(): HousekeepingRoomDTO | null { return this.room ?? this.data?.dto ?? null; }

  /** Giá trị mong đợi = trạng thái lúc nạp / tải lại gần nhất, sau khi lưu = trạng thái máy chủ trả (R-05-03-8). */
  expected: number | null = null;

  /** Lỗi chặn đang hiện ở đầu thân (null = không có). */
  blockError: { kind: 'errState' | 'busy' | 'inactive' | 'notFound'; message: string } | null = null;

  /** Đang nạp lại phòng. */
  reloading = false;

  /** Ghi chú người khác lưu trong lúc mình còn chữ chưa ghi ('' = họ đã xoá; null = không có). Ở lại hộp báo tới khi ghi xong. */
  theirNote: string | null = null;

  /** Ghi chú đang lưu theo lần đọc / ghi gần nhất (đã cắt; '' = trống) — mốc để biết mình có sửa và người khác có đổi. */
  private baseNote = '';

  /** Hộp đã đóng / màn đã rời (dừng xử lý kết quả về muộn — lessons #25). */
  private closed = false;

  /** Đang có lượt lưu chưa xong. */
  private saving = false;

  /** ✕ ở đầu hộp (`[canClose]` của lõi): đang lưu ⇒ giữ hộp, không bỏ kết quả. Đổi khách sạn đóng thẳng, không qua đây. */
  readonly canClose = (): boolean => !this.saving;

  /** Dựng hộp M1: TOKEN lớp service cho lớp nền; form hai ô (Trạng thái* · Ghi chú ≤ 500 sau khi cắt). Tham số: dialogRef, dữ liệu mở hộp (dòng lưới + quyền), injector. */
  constructor(
    dialogRef: MatDialogRef<HousekeepingEditComponent>,
    @Inject(MAT_DIALOG_DATA)
    public override data: { command: HousekeepingUpdateCommand | { id: number } | null; dto: HousekeepingRoomDTO; roleKey: any; modulePrefix: string; moduleName: string; tableColumnSettingKey: string; historyObjectNames?: string[] },
    injector: Injector,
  ) {
    super(injector, HousekeepingService, dialogRef);
    // Hộp CHỈ SỬA (UI-05-03-1): chân hộp của lõi đọc `data.command.id` để biết đang Sửa. Thiếu ⇒ nút giữ hộp thành «Lưu và thêm mới», lưu xong form về giá trị lúc mở và lần lưu sau ghi đè lại giá trị cũ.
    if (this.data?.dto?.id) this.data.command = { id: this.data.dto.id };
    this.form = this.fb.group({
      id: [this.data?.dto?.id ?? 0],
      housekeepingStatus: [null, [Validators.required]],   // R-05-03-4 — trống ⇒ khoá Lưu
      housekeepingNote: [null, [noteMax]],                  // R-05-03-7
    });
  }

  /** Mở hộp: lớp nền dựng `controlOptions` và nạp lại phòng mới nhất (GetById) — `applyLoaded` giữ bản đọc làm giá trị mong đợi; thiếu quyền Update ⇒ khoá hai ô (chỉ xem). */
  ngOnInit(): void {
    this.initFormWithDto(undefined, (_form, rs) => this.applyLoaded(rs));
    if (!this.canEdit) this.form.disable({ emitEvent: false });
  }

  /** Đóng hộp: dừng xử lý kết quả về muộn. */
  ngOnDestroy(): void {
    this.closed = true;
  }

  /** Đóng hộp: dừng NGAY việc đang bay — Material huỷ component trễ hơn `close()` (hiệu ứng đóng). */
  override close(input: any = null): void {
    this.closed = true;
    super.close(input);
  }

  /** Khách sạn lúc mở hộp. */
  private readonly openedHotel = this.roleContext.currentDepartment;

  /** Đổi khách sạn khi hộp đang mở ⇒ dừng và đóng (lessons #14, #25). Mở khoá màn / đồng bộ lại quyền ở CÙNG khách sạn thì GIỮ hộp — không làm mất phần đang nhập. */
  protected override onContextChanged(change: ContextChange): void {
    super.onContextChanged(change);
    if (change.kind !== 'account' || this.closed || sameHotel(this.openedHotel, this.roleContext.currentDepartment)) return;
    this.closed = true;
    this.close(null);
  }

  /** Có quyền ghi (K65 — Housekeeping/Update). */
  get canEdit(): boolean {
    return this.hasRole(this.data?.roleKey?.Update);
  }

  /** Bộ đếm «x/500» (tính sau khi cắt đầu cuối). */
  get noteCount(): number {
    return noteLength(this.form.get('housekeepingNote')?.value);
  }

  /** Giới hạn ghi chú. */
  readonly noteMaxLength = HOUSEKEEPING_NOTE_MAX;

  /**
   * Nạp lại phòng (nút «Tải lại» sau ERR-STATE): đặt lại trạng thái và giá trị mong đợi theo bản mới nhất, giữ ghi chú đang gõ dở, xoá lỗi chặn. Không còn / ngừng sử dụng ⇒ «Dữ liệu không tồn tại» và đóng hộp.
   * Tác dụng phụ: GET /GetById.
   */
  async reload(): Promise<void> {
    const id = this.data?.dto?.id;
    if (!id) return;
    this.reloading = true;
    try {
      const res = await firstValueFrom(this.service.getById(id));
      if (!this.closed) this.applyLoaded(res);
    } finally {
      this.reloading = false;
      if (!this.closed) this.cdr.markForCheck();
    }
  }

  /**
   * Áp bản vừa nạp: phòng còn ⇒ vùng chỉ đọc + trạng thái + giá trị mong đợi theo bản mới nhất, xoá lỗi chặn; ghi chú lấy bản đang lưu, TRỪ KHI đang có chữ gõ dở (giữ lại, người khác đã đổi thì nêu của họ).
   * Không còn / ngừng sử dụng (máy chủ «Dữ liệu không tồn tại») ⇒ báo và đóng hộp (K65 bước 1). Tham số: phong bì GetById. Tác dụng phụ: sửa form / trạng thái hộp; có thể đóng hộp.
   */
  private applyLoaded(res: unknown): void {
    const dto = this.roomOf(res);
    if (!dto) {
      this.gSnack.error({ title: (res as any)?.message || this.translate.instant('housekeeping.notFound') });
      this.close();
      return;
    }
    const typed = this.typedNote();
    const keepTyped = this.room !== null && typed !== this.baseNote;   // lần nạp ĐẦU luôn lấy bản máy chủ (form đang giữ bản của dòng lưới)
    this.takeStoredNote(dto, keepTyped ? typed : null);
    this.room = dto;
    this.expected = dto.housekeepingStatus;
    this.form.patchValue({ housekeepingStatus: dto.housekeepingStatus, ...(keepTyped ? {} : { housekeepingNote: dto.housekeepingNote ?? null }) }, { emitEvent: false });
    if (!keepTyped) this.form.markAsPristine();
    this.blockError = null;
  }

  /** Phòng trong phong bì GetById; null = máy chủ từ chối hoặc rỗng. */
  private roomOf(res: unknown): HousekeepingRoomDTO | null {
    return (res as any)?.status === false ? null : this.responseAdapter.payload<HousekeepingRoomDTO>(res) ?? null;
  }

  /** Chữ đang ở ô ghi chú, đã cắt ('' = trống). */
  private typedNote(): string {
    return normalizeNote(this.form.get('housekeepingNote')?.value) ?? '';
  }

  /**
   * Nhận ghi chú đang lưu vừa đọc làm mốc mới. Tham số: bản phòng; chữ mình đã sửa (null = không sửa gì).
   * Trả về true khi người khác VỪA đổi sang một ghi chú khác chữ của mình (ghi vào `theirNote` để hộp nêu).
   */
  private takeStoredNote(dto: HousekeepingRoomDTO, typed: string | null): boolean {
    const stored = normalizeNote(dto.housekeepingNote) ?? '';
    const theirs = typed !== null && stored !== this.baseNote && stored !== typed;
    if (theirs) this.theirNote = stored;
    else if (typed === null || this.theirNote !== stored) this.theirNote = null;
    this.baseNote = stored;
    return theirs;
  }

  /** Câu đầu hộp báo: lỗi chặn của máy chủ; chỉ có ghi chú người khác ⇒ câu mời bấm Lưu lần nữa. */
  get noticeText(): string {
    return this.blockError?.message ?? this.translate.instant('housekeeping.noteConflict', { code: this.room?.code ?? '' });
  }

  /**
   * Lưu (K65): thân LUÔN đủ trường (`buildUpdatePayload`, lessons #13) với giá trị mong đợi lúc bấm. OK ⇒ báo «Đã cập nhật buồng phòng [Mã]»; NO_CHANGE ⇒ footer báo «Không có thay đổi»;
   * cả hai: «Lưu & đóng» thì đóng hộp, «Lưu» thì giữ hộp. ERR-STATE / ERR-BUSY / ngừng sử dụng ⇒ g-note lỗi đầu thân, GIỮ hộp và giá trị đã nhập (trả null = footer không đóng).
   */
  override saveApi = (_isEdit: boolean): any => {
    if (!this.canEdit) return null;
    if (!this.form?.valid) return this.errorResult(this.translate.instant('validate.format'));
    this.saving = true;
    return this.save().finally(() => { this.saving = false; });
  };

  /**
   * Đọc lại phòng ngay trước khi ghi (giá trị mong đợi KHÔNG đổi: người khác đổi trạng thái thì máy chủ vẫn trả ERR-STATE). Tham số: phòng; chữ ở ô ghi chú lúc bấm Lưu.
   * Trả về ghi chú sẽ gửi (không sửa ⇒ bản đang lưu), hoặc null = CHƯA ghi: hộp đã đóng, không đọc được phòng, hoặc người khác vừa đổi ghi chú mà mình cũng đã sửa. Lỗi HTTP ⇒ ném (lõi đã báo).
   */
  private async readBeforeWrite(roomId: number, note: string | null): Promise<{ note: string | null } | null> {
    const res = await firstValueFrom(this.service.getById(roomId));
    if (this.closed) return null;
    const dto = this.roomOf(res);
    if (!dto) {
      this.blockError = { kind: 'notFound', message: (res as any)?.message || this.translate.instant('housekeeping.notFound') };
      this.cdr.markForCheck();
      return null;
    }
    const typed = normalizeNote(note) ?? '';
    const edited = typed !== this.baseNote;
    const now = this.typedNote();   // gõ thêm TRONG lúc đọc cũng là chữ chưa ghi của mình
    const conflict = this.takeStoredNote(dto, edited ? typed : now !== typed ? now : null);
    this.room = dto;
    if (conflict) this.blockError = null;
    if (!edited && now === typed) this.form.patchValue({ housekeepingNote: dto.housekeepingNote ?? null }, { emitEvent: false });
    this.cdr.markForCheck();
    return conflict ? null : { note: edited ? note : dto.housekeepingNote ?? null };
  }

  /** Đọc lại rồi gửi Update (POST) với thân đủ trường + giá trị mong đợi; đọc kết cục theo mã máy chủ (xem `saveApi`). Trả về: phong bì cho footer, hoặc null để GIỮ hộp. */
  private async save(): Promise<any> {
    const roomId = this.room?.id ?? this.data?.dto?.id ?? 0;
    const value = this.form.getRawValue();
    const expected = this.expected;   // chụp CÙNG LÚC với giá trị: «Tải lại» về giữa chừng không ghép lựa chọn cũ với mốc mới
    // Chưa đọc được chi tiết lần nào ⇒ không có giá trị mong đợi, máy chủ từ chối lệnh (không ghi được gì).
    if (this.room) {
      const fresh = await this.readBeforeWrite(roomId, value.housekeepingNote);
      if (!fresh) return null;
      value.housekeepingNote = fresh.note;
    }
    const res = await firstValueFrom(this.service.update(buildUpdatePayload(roomId, value, expected)));
    if (this.closed) return null;
    const outcome = readUpdateOutcome(res);
    switch (outcome.kind) {
      case 'ok':
      case 'noChange':
        this.expected = outcome.status;   // «Lưu» giữ hộp mở ⇒ lần lưu sau mong đợi giá trị máy chủ đang giữ
        this.baseNote = normalizeNote(value.housekeepingNote) ?? '';
        this.theirNote = null;
        this.blockError = null;
        this.cdr.markForCheck();
        if (outcome.kind === 'noChange') return res;
        return { ...(res as object), message: this.translate.instant('housekeeping.saved', { code: this.room?.code ?? '' }) };
      case 'errState':
      case 'busy':
      case 'inactive':
      case 'notFound':
        this.blockError = { kind: outcome.kind, message: outcome.message || this.translate.instant(`housekeeping.quick.${outcome.kind}`) };
        this.cdr.markForCheck();
        return null;
      default:
        return res;
    }
  }
}
