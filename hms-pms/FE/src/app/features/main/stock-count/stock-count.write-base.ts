// stock-count.write-base.ts — khung CHUNG của các hộp GHI của phiếu kiểm kê (M2 lập phiếu, M3 phiếu, M5 màn duyệt, hộp Duyệt / Từ chối, M6 ngưỡng): gửi MỘT lệnh theo ý định (RequestIntent — lessons #22),
// phân loại kết cục (ERR-DUP chỉ là thành công khi đúng lần đang làm; ERR-STATE / ERR-DAY ⇒ g-note + nút Tải lại), dừng NGAY sau await khi hộp đóng / khách sạn đổi / hộp «bỏ thay đổi» đang mở (lessons #25),
// hộp xác nhận ngắn của lõi (ConfirmationDialogComponent). KHÔNG @Component ở lớp nền; mỗi hộp con khai template riêng.
import { DestroyRef, ElementRef, Injector } from '@angular/core';
import { AbstractControl } from '@angular/forms';
import { MatDialogRef } from '@angular/material/dialog';
import { Observable, firstValueFrom } from 'rxjs';
import { BaseDialogModuleComponent } from '@ui/base/base-dialog-module.component';
import { ConfirmationDialogComponent, ConfirmationDialogData } from '@ui/dialogs/confirmation/confirmation.component';
import { UNSAVED_CHANGES_DIALOG_ID } from '@ui/dialogs/unsaved-changes/unsaved-changes.guard';
import { focusFirstInvalid } from '@ui/dialogs/dialog-save-flow/focus-first-invalid';
import type { RequestIntent } from '../../shared/request-intent.util';
import { StockCountDTO } from './stock-count.model';
import { StockCountService } from './stock-count.service';
import { StockCountConfirmRow, StockCountOutcomeKind, dupAccepted, fingerprintOf, mustStop, outcomeKind } from './stock-count.util';
import { StockCountConfirmComponent } from './confirm/stock-count-confirm.component';
import { newStockCountIntent, sendWithIntent } from './stock-count.intent';
import type { ContextChange } from '@core/services/role-context.service';
import { sameHotel } from '../../shared/catalog-edit-stamp.util';

export interface StockCountTopNote { tone: 'warn' | 'error' | 'info'; text: string }

/** Kết cục một lần gửi: `done` = thành công (OK, hoặc ERR-DUP đúng lần đang làm). */
export interface StockCountWriteResult<T> { done: boolean; kind: StockCountOutcomeKind | 'lost' | 'stopped'; saved: T | null; message: string; field: string }

export abstract class StockCountWriteBase extends BaseDialogModuleComponent<StockCountDTO, unknown, StockCountService> {
  override moduleName = 'StockCount';
  override modulePrefix = 'stock-count';

  busy = false;
  topNote: StockCountTopNote | null = null;
  /** ERR-STATE / ERR-DAY ⇒ nút Tải lại. */
  reloadable = false;
  protected destroyed = false;
  private asking = false;

  /** Gắn dịch vụ Kiểm kê và đánh dấu hộp đã huỷ khi đóng (lượt nạp / lệnh đang bay không ghi đè — lessons #25). */
  protected constructor(injector: Injector, dialogRef: MatDialogRef<any>) {
    super(injector, StockCountService, dialogRef);
    injector.get(DestroyRef).onDestroy(() => { this.destroyed = true; });
    this.hostElement = injector.get(ElementRef);
  }

  /** Phần tử gốc của hộp — vùng `focusFirstInvalid` tìm ô lỗi đầu. */
  private readonly hostElement: ElementRef<HTMLElement>;

  /** Bộ của LÕI cho nút tự dựng (doc-v3 form-standard-validation): hiện MỌI lỗi dưới ô (`markAllAsTouched`), vẽ lại rồi đưa con trỏ tới ô lỗi ĐẦU theo DOM (`focusFirstInvalid`). Nút chính của hộp KHÔNG khoá theo lỗi ô — chỉ theo trạng thái (đang gửi / chưa có ngày hệ thống…). */
  protected async revealErrors(): Promise<void> {
    this.form.markAllAsTouched();
    this.cdr.detectChanges();
    await focusFirstInvalid(this.hostElement.nativeElement);
  }

  /** Như {@link revealErrors} cho một form khác `this.form` (ô số đếm theo dòng của M3): hiện lỗi mọi ô rồi đưa con trỏ tới ô lỗi đầu. */
  protected async revealFormErrors(form: AbstractControl): Promise<void> {
    form.markAllAsTouched();
    this.cdr.detectChanges();
    await focusFirstInvalid(this.hostElement.nativeElement);
  }

  /** Khách sạn lúc mở hộp. */
  private readonly openedHotel = this.roleContext.currentDepartment;

  /** Đổi khách sạn giữa chừng ⇒ đóng hộp (lessons #25). Lõi đồng bộ danh mục hay làm mới tài khoản CÙNG khách sạn thì GIỮ hộp — không làm mất phần đang nhập. */
  protected override onContextChanged(change: ContextChange): void {
    if (change.kind === 'account' && !sameHotel(this.openedHotel, this.roleContext.currentDepartment)) this.close();
  }

  /** RequestIntent theo người dùng + khách sạn + việc. */
  protected newIntent(scope: string): RequestIntent {
    return newStockCountIntent(this.roleContext.accountInfo?.id, this.roleContext.currentDepartment, scope);
  }

  /** Lượt chụp «khách sạn đang mở» TRƯỚC một await để so sau await. */
  protected get turn(): unknown { return this.roleContext.currentDepartment; }

  /** Sau một await: dừng khi hộp đã đóng / khách sạn đổi / hộp «bỏ thay đổi» đang mở. */
  protected stopped(turn: unknown): boolean {
    return mustStop(this.destroyed, turn, this.roleContext.currentDepartment, !!this.dialog.getDialogById(UNSAVED_CHANGES_DIALOG_ID));
  }

  /** Lượt nạp đọc phải dừng: hộp đã đóng hoặc khách sạn đổi. */
  protected readStopped(turn: unknown): boolean {
    return mustStop(this.destroyed, turn, this.roleContext.currentDepartment, false);
  }

  /**
   * Gửi MỘT lệnh ghi: mã lấy từ ý định (giữ khi bấm lại / mất phản hồi, mới chỉ sau OK / ERR-STATE); lỗi khác ⇒ `g-note` đầu thân (NGUYÊN VĂN máy chủ).
   * `matches` = bản ghi trả về khớp lần đang làm (điều kiện để ERR-DUP được coi là thành công).
   */
  protected async submit<T>(intent: RequestIntent, draft: object, call: (requestId: string) => Observable<unknown>, matches: (saved: T | null) => boolean): Promise<StockCountWriteResult<T>> {
    this.busy = true;
    this.topNote = null;
    this.reloadable = false;
    const turn = this.turn;
    try {
      const sent = await sendWithIntent(intent, fingerprintOf(draft), call);
      if (this.stopped(turn)) return { done: false, kind: 'stopped', saved: null, message: '', field: '' };
      const saved = this.responseAdapter.payload<T>(sent.res) ?? null;
      const lineErrors = !!(saved as { lines?: unknown[] } | null)?.lines?.length && !sent.outcome.ok;
      const kind = outcomeKind(sent.outcome.ok, sent.outcome.code, sent.outcome.field, lineErrors);
      const message = sent.outcome.message;
      const field = sent.outcome.field;
      if (kind === 'ok' || (kind === 'dup' && dupAccepted(sent.attempt, matches(saved)))) return { done: true, kind, saved, message, field };
      if (kind === 'dup') {
        this.topNote = { tone: 'warn', text: this.translate.instant('stock-count.dupWarn') };
        return { done: false, kind, saved, message, field };
      }
      this.topNote = { tone: kind === 'state' || kind === 'busy' || kind === 'day' ? 'warn' : 'error', text: message || this.translate.instant('stock-count.saveFailed') };
      this.reloadable = kind === 'state' || kind === 'day';
      return { done: false, kind, saved, message, field };
    } catch {
      // mất phản hồi: giữ mã chờ — bấm lại gửi ĐÚNG mã cũ (máy chủ trả kết quả đã lưu nếu lần trước đã ghi)
      if (!this.destroyed) this.topNote = { tone: 'warn', text: this.translate.instant('stock-count.lost') };
      return { done: false, kind: 'lost', saved: null, message: '', field: '' };
    } finally {
      this.busy = false;
      this.cdr.markForCheck();
    }
  }

  /** Hộp xác nhận ngắn của lõi; bấm hai lần không mở hai hộp. */
  protected async askConfirm(data: ConfirmationDialogData, size: 'dialog-md' | 'dialog-lg' = 'dialog-md'): Promise<boolean> {
    if (this.asking) return false;
    this.asking = true;
    try {
      const ref = this.dialog.open(ConfirmationDialogComponent, { data, disableClose: true, autoFocus: false, panelClass: [size, 'dialog-confirmation'] });
      return !!(await firstValueFrom(ref.afterClosed()));
    } finally {
      this.asking = false;
    }
  }

  /** Hộp «Xác nhận tồn mới và ghi lại»: bảng dòng Tồn đã đổi (D5b); bấm hai lần không mở hai hộp. */
  protected async askStockChanges(rows: readonly StockCountConfirmRow[]): Promise<boolean> {
    if (this.asking) return false;
    this.asking = true;
    try {
      const ref = this.dialog.open(StockCountConfirmComponent, { data: { rows }, disableClose: true, autoFocus: false, panelClass: ['dialog-lg', 'dialog-confirmation'] });
      return !!(await firstValueFrom(ref.afterClosed()));
    } finally {
      this.asking = false;
    }
  }

  /** Đang hỏi xác nhận (nút chính khoá). */
  get confirming(): boolean { return this.asking; }
}
