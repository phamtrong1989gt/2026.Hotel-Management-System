// complaint.write-base.ts — khung CHUNG của các hộp GHI của khiếu nại (M1 ghi / sửa, M10 phân công, M11 / M12 đóng · mở lại, M4 ghi đền bù, M6 / M13 gắn): gửi MỘT lệnh theo ý định (RequestIntent — lessons #22),
// phân loại kết cục (ERR-DUP chỉ là thành công khi đúng lần đang làm; ERR-STATE / ERR-DAY ⇒ nút Tải lại + cha nạp lại), lỗi theo ô dưới ô (placeServerFieldError), dừng NGAY sau await khi hộp đóng / khách sạn đổi /
// hộp «bỏ thay đổi» đang mở (lessons #25), hộp xác nhận ngắn của lõi (ConfirmationDialogComponent). KHÔNG @Component / lifecycle hook ở lớp nền (huỷ qua DestroyRef); mỗi hộp con khai template riêng.
import { Injector } from '@angular/core';
import { MatDialogRef } from '@angular/material/dialog';
import { Observable } from 'rxjs';
import { UNSAVED_CHANGES_DIALOG_ID } from '@ui/dialogs/unsaved-changes/unsaved-changes.guard';
import { placeServerFieldError } from '@core/utils/server-field-error.util';
import type { RequestIntent } from '../../shared/request-intent.util';
import { ComplaintDetailDTO, ComplaintSaveResultDTO } from './complaint.model';
import { ComplaintService } from './complaint.service';
import { ComplaintOutcomeKind, dupAccepted, fieldKey, fingerprintOf, mustStop, outcomeKind } from './complaint.util';
import { newComplaintIntent, sendWithIntent } from './complaint.intent';
import { WriteDialogBase } from '../../shared/write-dialog.base';

export interface ComplaintTopNote { tone: 'warn' | 'error'; text: string }

/** Dữ liệu chung khi hộp chi tiết mở một hộp ghi (`complaint` = bản ĐÃ NẠP bằng GetById; `onChanged` = chi tiết + danh sách nạp lại). */
export interface ComplaintWriteData {
  complaint: ComplaintDetailDTO;
  modulePrefix: string;
  roleKey: any;
  moduleName?: string;
  onChanged?: () => void;
}

/** Kết cục một lần gửi: `done` = thành công (OK, hoặc ERR-DUP đúng lần đang làm). */
export interface ComplaintWriteResult { done: boolean; kind: ComplaintOutcomeKind | 'lost' | 'stopped'; saved: ComplaintSaveResultDTO | null; message: string }

export abstract class ComplaintWriteBase extends WriteDialogBase<ComplaintDetailDTO, ComplaintService> {
  override moduleName = 'Complaint';
  override modulePrefix = 'complaint';

  busy = false;
  topNote: ComplaintTopNote | null = null;
  /** ERR-STATE / ERR-DAY ⇒ nút Tải lại (đóng hộp để nạp lại chi tiết). */
  reloadable = false;
  protected override readonly confirmSize: string = 'dialog-md';

  /** Gắn dịch vụ Khiếu nại và đánh dấu hộp đã huỷ khi đóng (lượt nạp / lệnh đang bay không ghi đè — lessons #25). */
  protected constructor(injector: Injector, dialogRef: MatDialogRef<any>) {
    super(injector, ComplaintService, dialogRef);
  }

  /** RequestIntent theo người dùng + khách sạn + việc (scope ví dụ `edit:12`, `compensate:12`). */
  protected newIntent(scope: string): RequestIntent {
    return newComplaintIntent(this.roleContext.accountInfo?.id, this.roleContext.currentDepartment, scope);
  }

  /**
   * Gửi MỘT lệnh ghi: mã lấy từ ý định (giữ khi bấm lại / mất phản hồi, mới chỉ sau OK / ERR-STATE); lỗi theo ô ⇒ dưới ô; lỗi khác ⇒ `g-note` đầu thân (NGUYÊN VĂN máy chủ, kể cả câu của Folio).
   * `matches` = bản ghi trả về khớp lần đang làm (điều kiện để ERR-DUP được coi là thành công — isSameDuplicate). Cảnh báo trùng (COMPLAINT_DUPLICATE) trả về cho nơi gọi tự mở M2.
   */
  protected async submitCommand(intent: RequestIntent, draft: object, call: (requestId: string) => Observable<unknown>, matches: (saved: ComplaintSaveResultDTO | null) => boolean): Promise<ComplaintWriteResult> {
    this.busy = true;
    this.topNote = null;
    this.reloadable = false;
    const turn = this.roleContext.currentDepartment;
    try {
      const sent = await sendWithIntent(intent, fingerprintOf(draft), call);
      if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment, !!this.dialog.getDialogById(UNSAVED_CHANGES_DIALOG_ID))) return { done: false, kind: 'stopped', saved: null, message: '' };
      const kind = outcomeKind(sent.outcome.ok, sent.outcome.code, sent.outcome.field);
      const saved = this.responseAdapter.payload<ComplaintSaveResultDTO>(sent.res) ?? null;
      const message = sent.outcome.message;
      if (kind === 'ok' || (kind === 'dup' && dupAccepted(sent.attempt, matches(saved)))) return { done: true, kind, saved, message };
      if (kind === 'dup') {
        // ERR-DUP KHÔNG tự coi là thành công: chỉ khi đúng lần đang làm — còn lại giữ hộp và cảnh báo kiểm lại (isSameDuplicate, lessons #22).
        this.topNote = { tone: 'warn', text: this.translate.instant('complaint.dupWarn') };
        this.data?.onChanged?.();
        return { done: false, kind, saved, message };
      }
      if (kind === 'duplicateWarning') return { done: false, kind, saved, message };
      if (kind === 'field' && placeServerFieldError(this.form, fieldKey(sent.outcome.field), message)) {
        this.form.markAllAsTouched();
        return { done: false, kind, saved, message };
      }
      this.topNote = { tone: kind === 'state' || kind === 'busy' || kind === 'day' ? 'warn' : 'error', text: message || this.translate.instant('complaint.saveFailed') };
      this.reloadable = kind === 'state' || kind === 'day';
      if (this.reloadable) this.data?.onChanged?.();
      return { done: false, kind, saved, message };
    } catch {
      // mất phản hồi: giữ giá trị + mã chờ — bấm lại gửi ĐÚNG mã cũ (máy chủ trả kết quả đã lưu nếu lần trước đã ghi)
      if (!this.destroyed) this.topNote = { tone: 'warn', text: this.translate.instant('complaint.lost') };
      return { done: false, kind: 'lost', saved: null, message: '' };
    } finally {
      this.busy = false;
      this.cdr.markForCheck();
    }
  }

  /** Thành công: báo, gọi cha nạp lại, đóng hộp với kết quả. */
  protected finish(messageKey: string, saved: ComplaintSaveResultDTO | null, params?: Record<string, unknown>): void {
    this.gSnack.success({ title: this.translate.instant(messageKey, params) });
    this.data?.onChanged?.();
    this.close(saved ?? true);
  }

  /** Nút Tải lại sau ERR-STATE / ERR-DAY: đóng hộp — chi tiết đã nạp lại bản mới (mã mới cho lần sau). */
  reloadParent(): void {
    this.data?.onChanged?.();
    this.close();
  }
}
