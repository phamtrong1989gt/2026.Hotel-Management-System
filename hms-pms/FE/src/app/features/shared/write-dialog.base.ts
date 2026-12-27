// features/shared/write-dialog.base.ts — phần GIỐNG NHAU của bốn khung hộp ghi (`complaint` · `folio` · `reservation` · `stock-count` `.write-base.ts`, A-238 K3-5): cờ hộp đã huỷ, khách sạn lúc mở và luật đóng hộp
// khi đổi khách sạn, dừng sau `await`, hiện lỗi ô, hộp xác nhận một-lần. Phần gửi lệnh và phân loại kết cục khác nhau giữa các module nên ở lại lớp con.
// KHÔNG @Component / lifecycle hook ở lớp nền (huỷ qua DestroyRef).
import { DestroyRef, ElementRef, Injector, Type } from '@angular/core';
import { MatDialogRef } from '@angular/material/dialog';
import { Observable, firstValueFrom } from 'rxjs';
import { BaseDialogModuleComponent } from '@ui/base/base-dialog-module.component';
import { ConfirmationDialogComponent, ConfirmationDialogData } from '@ui/dialogs/confirmation/confirmation.component';
import { UNSAVED_CHANGES_DIALOG_ID } from '@ui/dialogs/unsaved-changes/unsaved-changes.guard';
import { focusFirstInvalid } from '@ui/dialogs/dialog-save-flow/focus-first-invalid';
import type { ContextChange } from '@core/services/role-context.service';
import { sameHotel } from './catalog-edit-stamp.util';
import { mustStop } from './write-command.util';

export abstract class WriteDialogBase<TDto, TService> extends BaseDialogModuleComponent<TDto, unknown, TService> {
  protected destroyed = false;
  /** Đang hỏi xác nhận: bật TRƯỚC khi mở hộp hỏi nên bấm đúp / Enter lặp không mở hai hộp và không gửi hai lệnh. */
  protected asking = false;
  /** Cỡ mặc định của hộp xác nhận (module khác cỡ thì ghi đè). */
  protected readonly confirmSize: string = 'dialog-sm';
  /** Phần tử gốc của hộp — vùng `focusFirstInvalid` tìm ô lỗi đầu. */
  protected readonly hostElement: ElementRef<HTMLElement>;
  /** Khách sạn lúc mở hộp. */
  private readonly openedHotel = this.roleContext.currentDepartment;

  /** Gắn dịch vụ của module và đánh dấu hộp đã huỷ khi đóng (lượt nạp / lệnh đang bay không ghi đè — lessons #25). */
  protected constructor(injector: Injector, service: Type<TService>, dialogRef: MatDialogRef<any>) {
    super(injector, service, dialogRef);
    injector.get(DestroyRef).onDestroy(() => { this.destroyed = true; });
    this.hostElement = injector.get(ElementRef);
  }

  /** Đổi khách sạn giữa chừng ⇒ đóng hộp (lessons #25). Lõi đồng bộ danh mục hay làm mới tài khoản CÙNG khách sạn thì GIỮ hộp — không làm mất phần đang nhập. */
  protected override onContextChanged(change: ContextChange): void {
    if (change.kind === 'account' && !sameHotel(this.openedHotel, this.roleContext.currentDepartment)) this.close();
  }

  /** Lượt chụp «khách sạn đang mở» TRƯỚC một await (hộp xác nhận, lệnh ghi) để so sau await (lessons #25). */
  protected get turn(): unknown { return this.roleContext.currentDepartment; }

  /** Sau một await của đường GHI: dừng, KHÔNG gửi lệnh khi hộp đã đóng / khách sạn đổi / hộp «bỏ thay đổi» đang mở. `turn` = giá trị chụp trước await. */
  protected afterAwaitStopped(turn: unknown): boolean {
    return mustStop(this.destroyed, turn, this.roleContext.currentDepartment, !!this.dialog.getDialogById(UNSAVED_CHANGES_DIALOG_ID));
  }

  /** Lượt nạp đọc (không ghi) phải dừng: hộp đã đóng hoặc khách sạn đổi giữa chừng. */
  protected readStopped(turn: unknown): boolean {
    return mustStop(this.destroyed, turn, this.roleContext.currentDepartment, false);
  }

  /** Bộ của LÕI cho nút tự dựng (doc-v3 form-standard-validation): hiện MỌI lỗi dưới ô (`markAllAsTouched`), vẽ lại rồi đưa con trỏ tới ô lỗi ĐẦU theo DOM (`focusFirstInvalid`). Nút chính KHÔNG khoá theo lỗi ô — bấm khi còn lỗi thì gọi hàm này. */
  protected async revealErrors(): Promise<void> {
    this.form.markAllAsTouched();
    this.cdr.detectChanges();
    await focusFirstInvalid(this.hostElement.nativeElement);
  }

  /** Hộp xác nhận ngắn của lõi: `true` khi người dùng bấm xác nhận; đang hỏi dở thì không mở hộp thứ hai (`false`). */
  protected askConfirm(data: ConfirmationDialogData, size: string = this.confirmSize): Promise<boolean> {
    return this.askOnce(() => this.dialog.open(ConfirmationDialogComponent, { data, disableClose: true, autoFocus: false, panelClass: [size, 'dialog-confirmation'] }).afterClosed());
  }

  /** Chạy MỘT câu hỏi tại một thời điểm — `open` mở hộp hỏi và trả luồng đóng hộp. */
  protected async askOnce(open: () => Observable<unknown>): Promise<boolean> {
    if (this.asking) return false;
    this.asking = true;
    try {
      return !!(await firstValueFrom(open()));
    } finally {
      this.asking = false;
    }
  }

  /** Đang hỏi xác nhận (nút chính khoá). */
  get confirming(): boolean { return this.asking; }
}
