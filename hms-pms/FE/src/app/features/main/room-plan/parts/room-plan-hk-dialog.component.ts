// parts/room-plan-hk-dialog.component.ts — HỘP «CẬP NHẬT BUỒNG PHÒNG» (F-05-03 M1; bố cục dev duyệt 2026-12-09, ui-design.md mục 12). MỘT hộp cho hai lối vào: Sơ đồ phòng
// (nhấp đúp mã phòng / «Sửa kèm ghi chú…») và nút «Đổi trạng thái buồng phòng» của hộp Chi tiết phòng — cả hai mở qua `room-plan.hk-open.ts`.
// dialog-md: «Cập nhật buồng phòng · Phòng [Mã]» + «Lịch sử» → dải chỉ đọc «Loại · Khu · Tầng» + pill → hộp báo (chỉ khi có) → `app-rh-body` (năm ô trạng thái · ghi chú ≤ 500 · nhãn nâng cao) → «Đóng · Lưu».
// CHỈ nhận hàm `load` / `save` của nơi mở. Nạp chi tiết: thân giữ chỗ cố định (không đổi cỡ), ghi chú phủ khung xương `g-skeleton` (lõi tự ẩn 250 ms đầu); nạp lỗi lần đầu ⇒ `g-error-state` phủ vùng ghi chú + nhãn.
// Lỗi máy chủ KHÔNG thuộc ô nào (ERR-STATE / ERR-BUSY / ngừng sử dụng / không còn / lỗi mạng) ⇒ một hộp báo ở đầu thân, GIỮ hộp và chữ đã gõ; chữ máy chủ trước, khoá i18n chỉ dự phòng.
// Mở mà phòng không còn ⇒ báo «Dữ liệu không tồn tại» rồi đóng. Khoá (chỉ xem, lý do ở dải) tính theo ô phòng lúc mở rồi tính LẠI theo từng bản đọc (`data.lockOf` — mỗi lối vào một luật phòng Hỏng).
// Đóng (× / «Đóng»): đang lưu ⇒ giữ hộp; còn thay đổi chưa lưu ⇒ hỏi «Bỏ thay đổi?» của lõi.
// KHÔNG BAO GIỜ ghi khi chưa đọc được chi tiết: Update ghi đè ghi chú, gửi ghi chú rỗng / cũ là mất dữ liệu (review RP2-01). Người khác đổi ghi chú trong lúc mình gõ ⇒ CHO THẤY ghi chú của họ, bấm Lưu lần nữa mới ghi (RP3-01).
// Đổi KHÁCH SẠN / TÀI KHOẢN khi hộp mở ⇒ đóng, không gửi thêm lệnh nào (lessons #25, A-145); làm mới cùng khách sạn ⇒ giữ nguyên.

import { ChangeDetectionStrategy, ChangeDetectorRef, Component, DestroyRef, ElementRef, Inject, OnInit, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { AbstractControl, FormBuilder, FormGroup, ValidationErrors, Validators } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialog, MatDialogRef } from '@angular/material/dialog';
import { Router } from '@angular/router';
import { TranslateService } from '@ngx-translate/core';
import { firstValueFrom, type Observable } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { focusFirstInvalid } from '@ui/dialogs/dialog-save-flow/focus-first-invalid';
import type { DialogHeaderAction } from '@ui/dialogs/dialog-header/dialog-header.component';
import { confirmDiscard } from '@ui/dialogs/unsaved-changes/unsaved-changes.guard';
import { OBJECT_HISTORY_OPENER, historyRoleKey, openObjectHistory } from '@ui/base/object-history';
import { GSnackbarService } from '@ui/feedback/g-snackbar/g-snackbar.service';
import { AppCommonService } from '@core/services/app.common.service';
import { CheckRolesDirective } from '@core/services/app.check-role';
import { RoleContextService } from '@core/services/role-context.service';
import type { ControlOptions } from '@core/models/app.model';
import { sameHotel } from '../../../shared/catalog-edit-stamp.util';
import { HOUSEKEEPING_NOTE_MAX } from '../../housekeeping/housekeeping.model';
import { noteLength, noteTooLong } from '../../housekeeping/housekeeping.util';
import { RdHeadChipsComponent } from '../detail/rd-head-chips.component';
import { mergeHkDetail, type HkEditability, type HkRowResult, type RoomPlanHkDetail, type RoomPlanHkGone, type RoomPlanHkRoom } from './room-plan-hk.util';
import { RhBodyComponent } from './rh-body.component';

/** Dữ liệu mở hộp (nơi mở đưa vào — hộp không biết nguồn dữ liệu). */
export interface RoomPlanHkDialogData {
  room: RoomPlanHkRoom;
  /** «Loại · Khu · Tầng» đã ghép sẵn. */
  placeText: string;
  /** Sửa được không (+ lý do khi không) của MỘT bản phòng: ô phòng lúc mở, rồi từng bản đọc. Luật do lối vào quyết. */
  lockOf: (room: RoomPlanHkRoom) => HkEditability;
  /** Nạp ghi chú + giờ cập nhật cuối + nhãn nâng cao; `{ gone }` = phòng không còn; null / lỗi = không đọc được. */
  load: () => Observable<RoomPlanHkDetail | RoomPlanHkGone | null>;
  /** Lưu (Update): `expected` = buồng phòng hộp đang tin là hiện có. Trả kết quả MỘT phòng. */
  save: (value: number, note: string, expected: number) => Observable<RoomPlanHkSaveReply>;
}

/** Trả lời của một lệnh lưu: dòng kết quả (null = lỗi chung) + câu của máy chủ ('' = không có). */
export interface RoomPlanHkSaveReply { row: HkRowResult | null; message: string; }

/** Kết quả trả khi đóng sau khi lưu xong. */
export interface RoomPlanHkDialogResult { row: HkRowResult; from: number; noteChanged: boolean; }

/**
 * Luật ghi chú ≤ 500 ký tự SAU khi cắt khoảng trắng / xuống dòng đầu cuối (R-05-03-7; máy chủ cắt rồi mới đếm): lỗi `maxlength` gắn CHÍNH ô, đếm bằng `noteLength` của Buồng phòng.
 * KHÔNG dùng `Validators.maxLength`: nó đếm chuỗi thô ⇒ 500 chữ + một dấu cách cuối bị đỏ dù máy chủ nhận, và lõi còn đặt `maxlength` native cắt IM LẶNG chữ dán dài hơn 500 thô.
 * Chạy trên giá trị `{ length }` (lõi dò giới hạn ô) ⇒ không phải chuỗi ⇒ không có `maxlength` native.
 */
function noteLengthValidator(control: AbstractControl): ValidationErrors | null {
  return noteTooLong(control.value) ? { maxlength: { requiredLength: HOUSEKEEPING_NOTE_MAX, actualLength: noteLength(control.value) } } : null;
}

/** Lỗi máy chủ không thuộc ô nào. `theirNote` = ghi chú người khác vừa lưu (rỗng = họ đã xoá); không có = ghi chú không đổi. */
interface BlockError { kind: 'errState' | 'statusMoved' | 'errBusy' | 'inactive' | 'notFound' | 'failed' | 'loadFailed' | 'noteConflict'; text: string; theirNote?: string; }

@Component({
  selector: 'app-room-plan-hk-dialog',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [SharedModule, RdHeadChipsComponent, RhBodyComponent],
  templateUrl: './room-plan-hk-dialog.component.html',
  styleUrl: './room-plan-hk-dialog.component.scss',
})
export class RoomPlanHkDialogComponent implements OnInit {
  readonly form: FormGroup;
  readonly noteOptions: ControlOptions;
  readonly noteMax = HOUSEKEEPING_NOTE_MAX;
  /** `g-dialog-header` đọc `data.dto` để chọn biểu tượng mặc định; biểu tượng truyền thẳng nên chỉ cần đối tượng rỗng. */
  readonly headerData = {};
  readonly headerActions: DialogHeaderAction[];

  /** Đang nạp chi tiết. */
  loading = true;
  /** Lần đọc chi tiết GẦN NHẤT thành công — chỉ khi đó mới được Lưu. */
  loaded = false;
  /** Đã từng đọc được chi tiết (đọc lại thì giữ nội dung đang hiện, không phủ khung xương). */
  hasDetail = false;
  saving = false;
  /** Sửa được không — theo bản phòng mới nhất đã biết. */
  lock: HkEditability;
  /** Hộp báo đang hiện (dựng ở `notice`). */
  blockError: BlockError | null = null;
  /** Lỗi chặn gần nhất, chưa kèm ghi chú người khác. */
  private error: BlockError | null = null;
  /** Ghi chú người khác lưu trong lúc mình còn chữ chưa ghi: Ở LẠI hộp báo tới khi ghi xong (null = không có). */
  private theirNote: string | null = null;
  advancedNotes: string[] = [];
  updatedAt: string | null = null;
  /** Pill trạng thái + «Đến hôm nay» của dải: theo ô phòng lúc mở, rồi theo bản đọc mới nhất. */
  headRoom: Pick<RoomPlanHkRoom, 'displayStatus' | 'arrivalToday'>;
  /** Giá trị lúc mở / lúc nạp xong — để biết «có thay đổi không». */
  private baseStatus: number;
  private baseNote = '';
  /** Hộp đã bị bỏ vì khách sạn / tài khoản đổi: phản hồi về muộn không làm gì, không gửi lệnh ghi nào nữa. */
  private dropped = false;

  private readonly dialogRef = inject<MatDialogRef<RoomPlanHkDialogComponent, RoomPlanHkDialogResult>>(MatDialogRef);
  private readonly cdr = inject(ChangeDetectorRef);
  private readonly destroyRef = inject(DestroyRef);
  private readonly translate = inject(TranslateService);
  private readonly gSnack = inject(GSnackbarService);
  private readonly roleContext = inject(RoleContextService);
  private readonly router = inject(Router);
  private readonly matDialog = inject(MatDialog);
  private readonly historyOpener = inject(OBJECT_HISTORY_OPENER, { optional: true });
  /** Phần tử gốc của hộp — vùng `focusFirstInvalid` tìm ô lỗi đầu. */
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);
  private readonly openedDepartment: number;
  private readonly openedAccount: unknown;

  /** Dựng form (trạng thái + ghi chú, mặc định = buồng phòng đang hiện), nút «Lịch sử» và mốc khách sạn / tài khoản lúc mở. @param data phòng + khoá + hàm nạp / lưu; @param fb tạo form; @param appCommon dựng tuỳ chọn ô. */
  constructor(@Inject(MAT_DIALOG_DATA) public readonly data: RoomPlanHkDialogData, fb: FormBuilder, appCommon: AppCommonService) {
    this.baseStatus = data.room.housekeepingStatus;
    this.headRoom = data.room;
    this.lock = data.lockOf(data.room);
    this.form = fb.group({
      housekeepingStatus: [data.room.housekeepingStatus, Validators.required],
      housekeepingNote: [{ value: '', disabled: true }, noteLengthValidator],   // R-05-03-7: ≤ 500 SAU khi cắt đầu cuối — cùng hàm với hộp của màn Buồng phòng
    });
    this.noteOptions = appCommon.getControlOptionsByName(this.form, 'housekeepingNote')!;
    this.noteOptions.label = 'room-plan.hk.dialog.note';
    this.openedDepartment = this.roleContext.currentDepartment;
    this.openedAccount = this.roleContext.accountInfo?.id;
    // Cùng nút của `BaseDialogModuleComponent.dialogHeaderActions` (hộp này không kế thừa lớp nền).
    this.headerActions = [{
      icon: 'history', label: this.translate.instant('room-plan.hk.dialog.history'), tooltip: this.translate.instant('room-plan.hk.dialog.historyTip'), role: historyRoleKey(this.roleContext), click: () => this.openHistory(),
    }];
  }

  /** Mở hộp: theo dõi đổi ngữ cảnh; phòng bị khoá ⇒ khoá ô trạng thái; rồi nạp chi tiết phòng (ghi chú hiện có) bằng `data.load`. Tác dụng phụ: gọi API đọc. */
  ngOnInit(): void {
    this.roleContext.changed$.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => this.dropStale());
    if (!this.lock.ok) this.form.get('housekeepingStatus')?.disable({ emitEvent: false });
    this.fetch();
  }

  /** Quyền của nút ở đầu hộp (một nguồn với [roles-is]). */
  readonly hasRole = (role?: string | number): boolean => CheckRolesDirective.allowed(role, this.roleContext.allowActions);

  /** «Cập nhật buồng phòng · Phòng [Mã]» (F-05-03 M1). */
  get title(): string {
    return `${this.translate.instant('room-plan.hk.dialog.title')} · ${this.translate.instant('room-plan.hk.dialog.roomTitle', { code: this.data.room.code })}`;
  }

  /** Trạng thái đang chọn. */
  get status(): number {
    return Number(this.form.get('housekeepingStatus')?.value);
  }

  /** Trạng thái đang lưu ở máy chủ theo lần đọc gần nhất (ô ghi «đang hiện»). */
  get storedStatus(): number {
    return this.baseStatus;
  }

  /** Số ký tự ghi chú đang nhập (sau khi cắt đầu cuối — R-05-03-7). */
  get noteCount(): number {
    return noteLength(this.form.get('housekeepingNote')?.value);
  }

  /** Có thay đổi so với giá trị đã nạp (Lưu khi chưa đổi gì ⇒ không gọi máy chủ, đóng hộp kèm câu «Không có thay đổi»). */
  get dirty(): boolean {
    return this.status !== this.baseStatus || String(this.form.get('housekeepingNote')?.value ?? '').trim() !== this.baseNote;
  }

  /**
   * Nút Lưu khoá CHỈ khi: đang nạp / chưa đọc được chi tiết / đang lưu / không sửa được. Form còn lỗi (ghi chú > 500) hay chưa đổi gì KHÔNG khoá nút: bấm Lưu ⇒ lõi hiện lỗi dưới ô + đưa con trỏ
   * tới ô lỗi (Validate = CHỈ lõi, UL30 / UL31 / UL34 — review RP-03).
   */
  get saveDisabled(): boolean {
    return this.loading || !this.loaded || this.saving || !this.lock.ok;
  }

  /** Phủ khung xương (lần đọc đầu; `g-skeleton` của lõi tự ẩn 250 ms đầu — nạp nhanh không nháy). */
  get skeleton(): boolean {
    return this.loading && !this.hasDetail;
  }

  /** Lý do khoá (chữ đã dịch) hoặc ''. */
  get lockText(): string {
    return this.lock.ok ? '' : this.translate.instant(`room-plan.hk.lock.${this.lock.reason}`);
  }

  /** Câu lỗi của lần đọc ĐẦU (phủ vùng ghi chú + nhãn thay vì hộp báo — ô trống không bị hiểu là «không có ghi chú»). */
  get openingFailureText(): string | null {
    return this.blockError?.kind === 'loadFailed' && !this.hasDetail ? this.blockError.text : null;
  }

  /** Chạm một ô trạng thái (đang lưu / chỉ xem ⇒ bỏ qua). @param value 0..4. */
  pickStatus(value: number): void {
    if (this.saving || !this.lock.ok) return;
    this.form.get('housekeepingStatus')?.setValue(value);
  }

  /**
   * Hàm làm gì: đọc chi tiết (ghi chú, nhãn nâng cao, giờ cập nhật cuối); xong ⇒ đổ giá trị MỘT lần, giữ ô người dùng đã sửa (`mergeHkDetail`). Lỗi ⇒ Lưu khoá + báo kèm «Thử lại».
   * @param keep hộp báo lỗi giữ lại trong lúc đọc (vd ERR-STATE). Tác dụng phụ: gọi API đọc; đổi form + cờ nạp.
   */
  fetch(keep: BlockError | null = null): void {
    this.loading = true;
    this.loaded = false;
    this.notice(keep);
    this.readDetail((detail) => this.show(detail));
  }

  /** Đọc chi tiết rồi giao cho `then`; phòng không còn ⇒ `roomGone`; không đọc được ⇒ khoá Lưu + «Thử lại». */
  private readDetail(then: (detail: RoomPlanHkDetail) => void): void {
    this.data.load().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (read) => {
        if (this.dropStale()) return;
        if (!read) this.loadFailed();
        else if ('gone' in read) this.roomGone(read.gone);
        else then(read);
      },
      error: () => { if (!this.dropStale()) this.loadFailed(); },
    });
  }

  /** Phòng không còn: lúc MỞ ⇒ báo rồi đóng (F-05-03 «không mở hộp»); đã có nội dung ⇒ hộp báo, giữ chữ đã gõ, KHÔNG ghi. @param message câu của máy chủ. */
  private roomGone(message: string): void {
    const text = message || this.translate.instant('room-plan.hk.err.notFound');
    if (!this.hasDetail) { this.gSnack.warn({ title: text }); this.dialogRef.close(); return; }
    this.loading = false;
    if (this.saving) this.setSaving(false);
    this.notice({ kind: 'notFound', text });
    this.cdr.markForCheck();
  }

  /** `true` = khách sạn / tài khoản đã khác lúc mở: đóng hộp (một lần) và bỏ mọi việc còn lại. */
  private dropStale(): boolean {
    if (this.dropped) return true;
    const account = this.roleContext.accountInfo?.id;
    const sameAccount = this.openedAccount === undefined || account === undefined || account === this.openedAccount;
    if (sameAccount && sameHotel(this.openedDepartment, this.roleContext.currentDepartment)) return false;
    this.dropped = true;
    this.dialogRef.close();
    return true;
  }

  /** Ghi chú người khác vừa lưu: khác ghi chú đã đọc lần trước VÀ khác chữ đang gõ; null = không có gì phải báo (kể cả lần đọc đầu). */
  private othersNote(detail: RoomPlanHkDetail): string | null {
    const server = detail.note.trim();
    const typed = String(this.form.get('housekeepingNote')?.value ?? '').trim();
    return this.hasDetail && server !== this.baseNote && server !== typed ? server : null;
  }

  /** Dựng hộp báo từ lỗi chặn (null = hết lỗi): còn ghi chú người kia thì nó ở lại, kể cả khi không còn lỗi nào. Chỉ xem (không còn nút Lưu) ⇒ chỉ nêu ghi chú đang lưu, không mời bấm Lưu. */
  private notice(error: BlockError | null = this.error): void {
    this.error = error;
    if (this.theirNote === null) { this.blockError = error; return; }
    const invite = this.lock.ok ? this.translate.instant('room-plan.hk.dialog.noteConflict', { room: this.data.room.code }) : '';
    const base: BlockError = error ?? { kind: 'noteConflict', text: invite };
    this.blockError = { ...base, theirNote: this.theirNote };
  }

  /** Ghi chú đang lưu không còn là bản đã nêu ⇒ bỏ bản cũ khỏi hộp báo. */
  private forgetOutdatedNote(detail: RoomPlanHkDetail): void {
    if (this.theirNote !== null && detail.note.trim() !== this.theirNote) this.theirNote = null;
  }

  /** Khoá / mở theo bản phòng mới nhất: hai ô tắt hoặc bật theo. */
  private applyLock(room: RoomPlanHkRoom): void {
    this.lock = this.data.lockOf(room);
    for (const name of ['housekeepingStatus', 'housekeepingNote']) {
      const control = this.form.get(name);
      if (this.lock.ok) control?.enable({ emitEvent: false });
      else control?.disable({ emitEvent: false });
    }
  }

  /** Đổ chi tiết vừa đọc vào hộp; thứ người khác vừa đổi mà đụng tới việc đang làm (trạng thái đã chọn, ghi chú) được nêu trong hộp báo. */
  private show(detail: RoomPlanHkDetail): void {
    this.applyLock(detail.room);
    const typed = { status: this.status, note: String(this.form.get('housekeepingNote')?.value ?? '') };
    const stored = detail.room.housekeepingStatus;
    // Đã chọn một ô khác giá trị mình thấy, mà người khác đã đổi sang giá trị KHÁC NỮA ⇒ lựa chọn bị thay: phải nói ra.
    if (this.lock.ok && !this.error && typed.status !== this.baseStatus && stored !== this.baseStatus && stored !== typed.status) {
      this.error = { kind: 'statusMoved', text: this.translate.instant('room-plan.hk.err.stateDialog', { room: this.data.room.code }) };
    }
    const theirs = this.othersNote(detail);
    this.forgetOutdatedNote(detail);
    // Chữ mình đang gõ được giữ ⇒ không báo thì lần Lưu sau đè ghi chú của họ mà không ai thấy.
    if (theirs !== null && typed.note.trim() !== this.baseNote) this.theirNote = theirs;
    else if (theirs !== null && this.error) this.error = { ...this.error, theirNote: theirs };
    this.notice();
    const next = mergeHkDetail(typed, { status: this.baseStatus, note: this.baseNote }, { status: stored, note: detail.note });
    this.baseStatus = next.base.status;
    this.baseNote = next.base.note;
    this.headRoom = detail.room;
    this.advancedNotes = detail.room.advancedNoteNames ?? [];
    this.updatedAt = detail.updatedAt;
    // Chỉ xem ⇒ ô trạng thái luôn là giá trị đang lưu (lựa chọn đó không ghi được); chữ ghi chú đang gõ vẫn giữ để chép.
    this.form.patchValue({ housekeepingStatus: this.lock.ok ? next.form.status : next.base.status, housekeepingNote: next.form.note }, { emitEvent: false });
    this.loading = false;
    this.loaded = true;
    this.hasDetail = true;
    this.cdr.markForCheck();
  }

  /** Không đọc được chi tiết ⇒ khoá Lưu (ghi chú đang giữ không tin được). */
  private loadFailed(): void {
    this.loading = false;
    this.loaded = false;
    if (this.saving) this.setSaving(false);   // chỉ mở lại khi đang lưu — lần đọc ĐẦU lỗi thì ghi chú vẫn khoá
    this.notice({ kind: 'loadFailed', text: this.translate.instant('room-plan.hk.dialog.loadFailed') });
    this.cdr.markForCheck();
  }

  /**
   * Hàm làm gì: Lưu — form còn lỗi ⇒ hiện MỌI lỗi dưới ô + con trỏ tới ô lỗi đầu (bộ của lõi), không gọi máy chủ; chưa đổi gì ⇒ «Không có thay đổi» + đóng hộp (không ghi, cùng cách với kết quả `noChange`);
   * có đổi ⇒ ĐỌC LẠI ngay trước khi ghi (người khác đổi riêng ghi chú thì trạng thái không đổi, máy chủ không báo ERR-STATE — lessons #19): phòng vừa hết sửa được ⇒ không ghi; KHÔNG sửa ghi chú ⇒ gửi ghi chú ĐANG LƯU;
   * ĐÃ sửa mà ghi chú đang lưu vừa bị người khác đổi ⇒ chưa gửi, cho thấy ghi chú của họ, bấm Lưu lần nữa mới ghi. Mốc trạng thái giữ nguyên ⇒ họ đổi cả trạng thái thì máy chủ vẫn trả ERR-STATE.
   * Tác dụng phụ: đọc / ghi qua nơi mở; đóng hộp khi thành công / không đổi.
   */
  save(): void {
    if (this.dropStale() || this.saveDisabled) return;
    if (this.form.invalid) { void this.revealErrors(); return; }
    if (!this.dirty) { this.gSnack.info({ title: this.translate.instant('room-plan.hk.noChange') }); this.dialogRef.close(); return; }
    const value = this.status;
    const note = String(this.form.get('housekeepingNote')?.value ?? '');
    const from = this.baseStatus;
    const noteChanged = note.trim() !== this.baseNote;
    this.setSaving(true);
    this.notice(null);
    this.readDetail((detail) => {
      if (!this.data.lockOf(detail.room).ok) { this.lockedOnSave(detail, noteChanged); return; }
      const theirs = noteChanged ? this.othersNote(detail) : null;
      this.forgetOutdatedNote(detail);
      if (theirs === null) { this.notice(); this.submit(value, noteChanged ? note : detail.note, from, noteChanged); return; }
      this.baseNote = theirs;
      this.updatedAt = detail.updatedAt;
      this.setSaving(false);
      this.theirNote = theirs;
      this.notice(null);
      this.cdr.markForCheck();
    });
  }

  /**
   * Đọc lại trước khi ghi thấy phòng không còn sửa được (vd vừa Hỏng): KHÔNG ghi, chuyển chỉ xem, nói lý do.
   * Đã sửa ghi chú ⇒ giữ chữ đang gõ (kèm ghi chú đang lưu nếu người khác vừa đổi); chưa sửa ⇒ đổ lại ghi chú vừa đọc. @param noteChanged người dùng đã sửa ghi chú.
   */
  private lockedOnSave(detail: RoomPlanHkDetail, noteChanged: boolean): void {
    this.setSaving(false);
    const theirs = noteChanged ? this.othersNote(detail) : null;
    this.forgetOutdatedNote(detail);
    if (theirs !== null) this.theirNote = theirs;
    else if (!noteChanged) this.theirNote = null;
    this.applyLock(detail.room);
    this.baseStatus = detail.room.housekeepingStatus;
    this.baseNote = detail.note.trim();
    this.form.patchValue({ housekeepingStatus: this.baseStatus, ...(noteChanged ? {} : { housekeepingNote: detail.note }) }, { emitEvent: false });
    this.headRoom = detail.room;
    this.advancedNotes = detail.room.advancedNoteNames ?? [];
    this.updatedAt = detail.updatedAt;
    this.notice();
    this.gSnack.warn({ title: this.lockText });
    this.cdr.markForCheck();
  }

  /** Đang lưu ⇒ khoá hai ô (gõ thêm lúc này không nằm trong lệnh ghi — RP4-03): ghi chú CHỈ ĐỌC (không đổi dáng), ô trạng thái tắt. @param on đang lưu. */
  private setSaving(on: boolean): void {
    this.saving = on;
    this.noteOptions.readonly = on;
    if (!this.lock.ok) return;
    const status = this.form.get('housekeepingStatus');
    if (on) status?.disable({ emitEvent: false });
    else status?.enable({ emitEvent: false });
  }

  /** Gửi lệnh ghi và đọc kết quả. `from` = trạng thái người dùng ĐÃ THẤY (giá trị mong đợi). */
  private submit(value: number, note: string, from: number, noteChanged: boolean): void {
    this.data.save(value, note, from).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: ({ row, message }) => {
        if (this.dropStale()) return;
        this.setSaving(false);
        if (!row) {
          this.fail('failed', message, 'room-plan.hk.err.saveFailed');
        } else if (row.errorCode === 'ERR-STATE') {
          // Người khác vừa đổi: đặt trạng thái mới rồi ĐỌC LẠI chi tiết (ghi chú của họ) — người dùng chọn lại; đọc lại lỗi ⇒ Lưu khoá.
          this.baseStatus = row.to;
          this.form.patchValue({ housekeepingStatus: row.to }, { emitEvent: false });
          this.fetch({ kind: 'errState', text: message || this.translate.instant('room-plan.hk.err.stateDialog', { room: this.data.room.code }) });
        } else if (row.errorCode === 'NOT_FOUND') {
          this.fail('notFound', message, 'room-plan.hk.err.notFound');
        } else if (row.outcome === 'error') {
          this.fail('errBusy', message, 'room-plan.hk.err.busy');
        } else if (row.skipReason === 'outOfSet') {
          // Phòng đã ngừng sử dụng: KHÔNG ghi — không được báo như «Không có thay đổi».
          this.fail('inactive', message, 'room-plan.hk.err.inactive');
        } else if (row.outcome === 'skipped') {
          this.gSnack.info({ title: this.translate.instant('room-plan.hk.noChange') });
          this.dialogRef.close();
          return;
        } else {
          this.dialogRef.close({ row, from, noteChanged });
          return;
        }
        this.cdr.markForCheck();
      },
      error: () => {
        if (this.dropStale()) return;
        this.setSaving(false);
        this.fail('failed', '', 'room-plan.hk.err.saveFailed');
      },
    });
  }

  /** Bộ của LÕI cho nút tự dựng (doc-v3 form-standard-validation): hiện MỌI lỗi dưới ô (`markAllAsTouched`), vẽ lại rồi đưa con trỏ tới ô lỗi ĐẦU theo DOM (`focusFirstInvalid`). */
  private async revealErrors(): Promise<void> {
    this.form.markAllAsTouched();
    this.cdr.detectChanges();
    await focusFirstInvalid(this.host.nativeElement);
  }

  /** «Tải lại» (ERR-STATE) / «Thử lại» (lỗi đọc): đọc lại chi tiết. */
  reload(): void {
    if (this.dropStale()) return;
    this.fetch();
  }

  /** Đóng không lưu (sau khi `canClose` cho phép). */
  readonly cancel = (): void => this.dialogRef.close();

  /** × đầu hộp (`[canClose]` của lõi) và «Đóng»: đang lưu ⇒ giữ hộp (không huỷ lệnh ghi đang bay); còn thay đổi chưa lưu ⇒ hỏi «Bỏ thay đổi?». Đóng tự động (đổi khách sạn) không qua đây. */
  readonly canClose = async (): Promise<boolean> => {
    if (this.saving) return false;
    return !this.dirty || !!(await firstValueFrom(confirmDiscard(this.matDialog, this.translate)));
  };

  /** «Đóng» ở chân hộp: cùng luật với ×. */
  async requestClose(): Promise<void> {
    if (await this.canClose()) this.cancel();
  }

  /** «Lịch sử» của phòng (UI-05-03-6): có hộp xem của lõi thì mở CHỒNG lên; không thì đóng hộp (cùng luật `canClose`) rồi sang màn Nhật ký. Đối tượng = Housekeeping (nơi ghi lệnh Update). */
  private openHistory(): void {
    const show = (): void => { openObjectHistory(this.router, this.roleContext, 'Housekeeping', this.data.room.id, this.historyOpener, this.data.room.code); };
    if (this.historyOpener) { show(); return; }
    const leave = (): void => { this.cancel(); show(); };
    if (!this.saving && !this.dirty) leave();
    else void this.canClose().then((ok) => { if (ok) leave(); });
  }

  /**
   * Hàm làm gì: hiện lỗi chặn ở hộp báo (giữ hộp và giá trị đã nhập, mở lại nút).
   * @param kind loại; @param message câu của máy chủ ('' = không có); @param fallbackKey khoá dự phòng. Tác dụng phụ: đổi `blockError`.
   */
  private fail(kind: BlockError['kind'], message: string, fallbackKey: string): void {
    this.notice({ kind, text: message || this.translate.instant(fallbackKey, { room: this.data.room.code }) });
    this.cdr.markForCheck();
  }
}
