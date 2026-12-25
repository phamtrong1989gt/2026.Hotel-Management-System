// reservation.write-base.ts — khung CHUNG của các hộp GHI đợt 2 (A-113: sửa đơn, phòng-đơn, nhạy cảm, đổi phòng, Check-out, Huỷ / NoShow): gửi MỘT lệnh theo ý định (RequestIntent — lessons #22),
// phân loại kết cục (ERR-DUP chỉ là thành công khi dupAccepted; ERR-STATE / ERR-DAY ⇒ nút Tải lại), dừng NGAY sau await khi hộp đóng / khách sạn đổi / hộp «bỏ thay đổi» mở (lessons #25),
// hộp xác nhận ngắn của lõi (ConfirmationDialogComponent), mở Folio chồng lên (UI-06-07-4, UI-06-08-5). KHÔNG @Component / lifecycle hook ở lớp nền (huỷ qua DestroyRef); mỗi hộp con khai template riêng.
import { ChangeDetectorRef, DestroyRef, ElementRef, Injector } from '@angular/core';
import type { AbstractControl } from '@angular/forms';
import { MatDialogRef } from '@angular/material/dialog';
import { Observable, firstValueFrom } from 'rxjs';
import { BaseDialogModuleComponent } from '@ui/base/base-dialog-module.component';
import { ConfirmationDialogComponent, ConfirmationDialogData } from '@ui/dialogs/confirmation/confirmation.component';
import { UNSAVED_CHANGES_DIALOG_ID } from '@ui/dialogs/unsaved-changes/unsaved-changes.guard';
import { focusFirstInvalid } from '@ui/dialogs/dialog-save-flow/focus-first-invalid';
import { roleKeyOf } from '@ui/base/object-history';
import type { ContextChange } from '@core/services/role-context.service';
import { placeServerFieldError } from '@core/utils/server-field-error.util';
import type { CommandOutcome, RequestIntent } from '../../shared/request-intent.util';
import { LoadGate } from '../../shared/stable-load.util';
import { FolioMainComponent } from '../folio/main/folio-main.component';
import { FOLIO_ROLE_ACTIONS } from '../folio/folio.model';
import { ReservationDTO } from './reservation.model';
import { ReservationService } from './reservation.service';
import { OutcomeKind, dupAccepted, fingerprintOf, mustStop, outcomeKind } from './reservation.util';
import { newReservationIntent, sendWithIntent } from './reservation.intent';
import { dialogContextReaction } from './reservation.ui.util';
import { askDiscardInput } from './reservation.discard';

export interface ReservationTopNote { tone: 'warn' | 'error'; text: string }

/**
 * Bấm nút chính khi form còn lỗi Ô — bộ của LÕI (kinds/form-dialog.md «Validate = CHỈ lõi»), MỘT bản cho mọi hộp ghi của Đặt phòng (hộp nền `revealFieldErrors`, Tạo đơn, Check-in, Sơ đồ phòng Tạo đơn):
 * `markAllAsTouched` mọi form (hiện MỌI lỗi trên ô) → `detectChanges` (ô không phải CVA như ct-select-for-api chỉ mang `ng-invalid` khi `[errorText]` đã vẽ) → `focusFirstInvalid` (cuộn + con trỏ tới ô lỗi
 * ĐẦU theo DOM trong `host`). Tham số: `forms` các form / nhóm cần hiện lỗi, `host` phần tử gốc của hộp, `cdr` bộ phát hiện đổi của hộp, `destroyed` hộp đã đóng ⇒ bỏ qua. Tác dụng phụ: cờ chạm, DOM.
 */
export async function revealInvalidFields(forms: readonly AbstractControl[], host: HTMLElement, cdr: Pick<ChangeDetectorRef, 'detectChanges'>, destroyed = false): Promise<void> {
  if (destroyed) return;
  for (const form of forms) form.markAllAsTouched();
  cdr.detectChanges();
  await focusFirstInvalid(host);
}

/** Dữ liệu chung khi hộp đơn mở một hộp ghi đợt 2 (`onChanged` = hộp đơn + danh sách nạp lại). */
export interface ReservationWriteData {
  modulePrefix: string;
  roleKey: any;
  moduleName?: string;
  onChanged?: () => void;
  /** Kết quả lượt nạp ĐẦU đã gọi trước khi mở hộp (`openWhenReady` ở hộp đơn) — hộp dùng MỘT lần qua `takeReady`, Thử lại / Tải lại gọi API mới. */
  ready?: Observable<any> | null;
}

/** Kết cục một lần gửi: `done` = thành công (OK, hoặc ERR-DUP đúng lần đang làm). */
export interface ReservationWriteResult<T> { done: boolean; kind: OutcomeKind | 'lost' | 'stopped'; saved: T | null }

export abstract class ReservationWriteBase extends BaseDialogModuleComponent<ReservationDTO, unknown, ReservationService> {
  override moduleName = 'Reservation';
  override modulePrefix = 'reservation';

  busy = false;
  topNote: ReservationTopNote | null = null;
  /** ERR-STATE / ERR-DAY ⇒ hiện nút Tải lại (UI-06-04-9). */
  reloadable = false;
  protected destroyed = false;
  private asking = false;
  /** Đơn vị của vai trò LÚC MỞ hộp — máy chủ suy khách sạn từ đơn vị (A-83), nên đơn vị đổi = khách sạn đổi (chốt 1 A-146). */
  protected readonly openedDepartment = this.roleContext.currentDepartment;
  /** Khách sạn đã đổi sau khi mở hộp ⇒ GIỮ hộp + giá trị đã nhập, khoá mọi nút ghi, không nạp lại (dữ liệu thuộc khách sạn cũ); người dùng đóng rồi mở lại. */
  hotelChanged = false;
  /** Kết cục máy chủ của lần gửi GẦN NHẤT qua `write` (mã / ô lỗi) — hộp cần đặt lỗi đúng ô (vd lý do đổi giá) đọc ở đây; null khi chưa gửi / mất phản hồi. */
  protected lastOutcome: CommandOutcome | null = null;
  /** Chống nháy (dev 2026-12-03): khung xương chỉ hiện khi nạp > 250 ms, đã hiện thì giữ ≥ 300 ms; trong lúc chờ vẽ khung xương VÔ HÌNH (giữ chỗ). Xem features/shared/stable-load.util.ts. */
  readonly loadGate = new LoadGate(() => this.cdr.markForCheck());
  /** Phần tử gốc của hộp — `focusFirstInvalid` của lõi tìm ô lỗi ĐẦU theo DOM trong phần tử này. */
  private readonly hostRef: ElementRef<HTMLElement>;

  /** Gắn dịch vụ Đặt phòng và đánh dấu hộp đã huỷ khi đóng (lượt nạp / lệnh đang bay không ghi đè — lessons #25). */
  protected constructor(injector: Injector, dialogRef: MatDialogRef<any>) {
    super(injector, ReservationService, dialogRef);
    this.hostRef = injector.get(ElementRef);
    injector.get(DestroyRef).onDestroy(() => { this.destroyed = true; this.loadGate.dispose(); });
  }

  /** Hộp có phần người dùng ĐÃ nhập chưa lưu (form chạm tay) — hộp có thêm nơi nhập ngoài `form` ghi đè. Dev 2026-12-24 (S10). */
  protected hasUnsavedInput(): boolean { return !!this.form?.dirty; }

  /**
   * `[canClose]` của dấu × và nút «Đóng» (dev 2026-12-24, S10; form-dialog.md UL26): hộp ĐÃ sửa ⇒ hỏi «Bỏ thông tin đã nhập?»; chưa sửa ⇒ đóng thẳng.
   */
  readonly confirmClose = async (): Promise<boolean> => !this.hasUnsavedInput() || await askDiscardInput(this.dialog, this.translate);

  /** Nút «Đóng» ở chân hộp: cùng luật {@link confirmClose}. */
  async closeAsk(): Promise<void> { if (await this.confirmClose()) this.close(); }

  /** Bấm nút chính khi form còn lỗi Ô ⇒ bộ của LÕI qua `revealInvalidFields` (hiện mọi lỗi trên ô + con trỏ tới ô lỗi ĐẦU theo DOM). Hộp đã đóng ⇒ bỏ qua. */
  protected revealFieldErrors(): Promise<void> {
    return revealInvalidFields([this.form], this.hostRef.nativeElement, this.cdr, this.destroyed);
  }

  /**
   * Ngữ cảnh đổi khi hộp đang mở (chốt 1 A-146): CHỈ khi tài khoản đổi VÀ khách sạn khác lúc mở ⇒ GIỮ hộp (không mất dữ liệu đang nhập; hộp Huỷ đã ghi phí vẫn hỏi M3 khi đóng),
   * khoá nút ghi (`hotelChanged`), báo `reservation.hotelChanged`. Danh mục đổi / làm mới tài khoản cùng khách sạn ⇒ bỏ qua. Tham số: `change` sự kiện ngữ cảnh của lõi.
   */
  protected override onContextChanged(change: ContextChange): void {
    if (dialogContextReaction(change, this.openedDepartment, this.roleContext.currentDepartment) !== 'lock') return;
    this.hotelChanged = true;
    this.topNote = { tone: 'error', text: this.translate.instant('reservation.hotelChanged') };
    this.reloadable = false;
    this.cdr.markForCheck();
  }

  /** RequestIntent theo người dùng + khách sạn + việc (scope ví dụ `edit:12`, `checkout:45`). */
  protected newIntent(scope: string): RequestIntent {
    return newReservationIntent(this.roleContext.accountInfo?.id, this.roleContext.currentDepartment, scope);
  }

  /** Lượt chụp «khách sạn đang mở» TRƯỚC một await (hộp xác nhận, lệnh ghi) để so sau await (lessons #25). */
  protected get turn(): unknown { return this.roleContext.currentDepartment; }

  /**
   * Sau `await askConfirm(...)` (người dùng có thể đổi khách sạn / rời trang / hộp «bỏ thay đổi» đang mở trong lúc hộp xác nhận mở): dừng, KHÔNG gửi lệnh ghi (lessons #25, review #28 đợt 2).
   * `turn` = giá trị `this.turn` chụp TRƯỚC khi mở hộp xác nhận.
   */
  protected afterAwaitStopped(turn: unknown): boolean {
    return this.hotelChanged || mustStop(this.destroyed, turn, this.roleContext.currentDepartment, !!this.dialog.getDialogById(UNSAVED_CHANGES_DIALOG_ID));
  }

  /** Lượt nạp đọc (không ghi) phải dừng: hộp đã đóng, khách sạn đổi giữa chừng, hoặc khách sạn đã đổi sau khi mở hộp (không nạp dữ liệu khách sạn mới vào hộp cũ). */
  protected readStopped(turn: unknown): boolean {
    return this.hotelChanged || mustStop(this.destroyed, turn, this.roleContext.currentDepartment, false);
  }

  /** Tên ô của form ứng với trường máy chủ (`MutationResult.field`) — hộp có tên ô khác tên trường BE ghi đè (vd CheckOutTime ⇒ stayTo, RoomTypeId ⇒ target). */
  protected serverFieldName(field: string): string { return field; }

  /**
   * Gửi MỘT lệnh ghi: mã lấy từ ý định (giữ khi bấm lại / mất phản hồi, mới chỉ sau OK / ERR-STATE); lỗi có `field` khớp ô ⇒ câu máy chủ TRÊN ô (vòng 9–10);
   * lỗi khác ⇒ giữ hộp + giá trị, `g-note` đầu thân (nguyên văn máy chủ). `matches` = bản ghi trả về khớp lần đang làm (điều kiện để ERR-DUP được coi là thành công — isSameDuplicate).
   */
  protected async write<T>(intent: RequestIntent, draft: object, call: (requestId: string) => Observable<unknown>, matches: (saved: T | null) => boolean, failKey: string): Promise<ReservationWriteResult<T>> {
    if (this.hotelChanged) {
      this.topNote = { tone: 'error', text: this.translate.instant('reservation.hotelChanged') };
      return { done: false, kind: 'stopped', saved: null };
    }
    this.busy = true;
    this.topNote = null;
    this.reloadable = false;
    this.lastOutcome = null;
    const turn = this.roleContext.currentDepartment;
    try {
      const sent = await sendWithIntent(intent, fingerprintOf(draft), call);
      if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment, !!this.dialog.getDialogById(UNSAVED_CHANGES_DIALOG_ID))) return { done: false, kind: 'stopped', saved: null };
      this.lastOutcome = sent.outcome;
      const kind = outcomeKind(sent.outcome.ok, sent.outcome.code, sent.outcome.field);
      const saved = this.responseAdapter.payload<T>(sent.res);
      if (kind === 'ok' || (kind === 'dup' && dupAccepted(sent.attempt, matches(saved)))) return { done: true, kind, saved };
      if (kind === 'dup') {
        // ERR-DUP KHÔNG tự coi là thành công: chỉ khi đúng lần đang làm — còn lại giữ hộp và cảnh báo (isSameDuplicate, lessons #22).
        this.topNote = { tone: 'warn', text: this.translate.instant('reservation.dupWarn') };
        this.data?.onChanged?.();
        return { done: false, kind, saved };
      }
      // Vòng 9 (dev 2026-12-04 «LUÔN ƯU TIÊN validate CHUẨN FORM»): lỗi máy chủ có `field` khớp một ô của form ⇒ câu máy chủ TRÊN ô đó (setErrors server), không dải lỗi đầu hộp.
      if (sent.outcome.field && placeServerFieldError(this.form, this.serverFieldName(sent.outcome.field), sent.outcome.message)) return { done: false, kind, saved };
      this.topNote = { tone: kind === 'state' || kind === 'busy' || kind === 'day' || kind === 'room' ? 'warn' : 'error', text: sent.outcome.message || this.translate.instant(failKey) };
      this.reloadable = kind === 'state' || kind === 'day';
      if (this.reloadable) this.data?.onChanged?.();
      return { done: false, kind, saved };
    } catch {
      // mất phản hồi: giữ giá trị + mã chờ — bấm lại gửi ĐÚNG mã cũ (máy chủ trả kết quả đã lưu nếu lần trước đã ghi)
      this.topNote = { tone: 'warn', text: this.translate.instant('reservation.lost') };
      return { done: false, kind: 'lost', saved: null };
    } finally {
      this.busy = false;
      this.cdr.markForCheck();
    }
  }

  /** Hộp xác nhận ngắn của lõi (M3 / M6 của F-06-04, M3 của F-06-06, M3 của F-06-08); bấm hai lần không mở hai hộp. */
  protected async askConfirm(data: ConfirmationDialogData): Promise<boolean> {
    if (this.asking) return false;
    this.asking = true;
    try {
      const ref = this.dialog.open(ConfirmationDialogComponent, { data, disableClose: true, autoFocus: false, panelClass: ['dialog-sm', 'dialog-confirmation'] });
      return !!(await firstValueFrom(ref.afterClosed()));
    } finally {
      this.asking = false;
    }
  }

  /** Báo thành công + cảnh báo mềm của máy chủ (vd phòng chưa sạch, Check-out 0 đêm không tự tính tiền phòng). */
  protected notifyDone(messageKey: string, warnings: string[] | null | undefined, params?: Record<string, unknown>): void {
    const title = this.translate.instant(messageKey, params);
    if (warnings?.length) this.gSnack.warn({ title, description: warnings.join(' · '), duration: 9000 }); else this.gSnack.success({ title });
  }

  /** Nút «Mở Folio» (thanh toán / hoàn tiền / ghi tiền phòng) chỉ khi có quyền Folio/Index — khoá đọc từ danh mục quyền, chưa seed ⇒ ẩn (như hộp đơn). */
  get folioAllowed(): boolean {
    const key = roleKeyOf(this.roleContext, 'Folio', 'Index');
    return !!key && this.hasRole(key);
  }

  /** Mở màn Folio của ĐÚNG đơn CHỒNG lên hộp đang mở (không đóng — giữ ô đã nhập); quay lại bấm Làm mới. */
  protected openFolioOf(reservationId: number, onBack: () => void): void {
    if (!this.folioAllowed) return;
    const roleKey: Record<string, string> = {};
    for (const action of FOLIO_ROLE_ACTIONS) roleKey[action] = roleKeyOf(this.roleContext, 'Folio', action) ?? `__no-role-${action}__`;
    const ref = this.dialog.open(FolioMainComponent, {
      data: { reservationId, modulePrefix: 'folio', moduleName: 'Folio', roleKey, onChanged: () => this.data?.onChanged?.() }, autoFocus: false, panelClass: ['dialog-fullscreen'],
    });
    ref.afterClosed().subscribe(() => { if (!this.destroyed) onBack(); });
  }
}
