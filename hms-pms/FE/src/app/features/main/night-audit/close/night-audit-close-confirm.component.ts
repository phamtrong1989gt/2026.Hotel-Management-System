// close/night-audit-close-confirm.component.ts — F-11-02 M2 «Hộp xác nhận đóng ngày» (screens.yaml NightAuditCloseConfirm, form-dialog create-only, `dialog-xl`; hộp tự dựng — UI-11-02-3, không confirmWithNote vì số ô lý do đổi theo kết quả kiểm).
// Mở hộp ⇒ chạy lại xem trước KHÔNG khoá (R-11-02-55). Thân theo confirm.md: hậu quả (g-note) → đối tượng (ct-info) → «Cảnh báo sẽ được ghi lại» → MỘT ô Lý do 10–500 cho MỖI mã kiểm cần lý do (R-11-02-28) → Ghi chú ≤ 500 (sau khi bỏ khoảng trắng).
// Gửi CloseDay theo Ý ĐỊNH (lessons #22, night-audit.intent.ts). Kết cục (M3): OK / ERR-DUP cùng nội dung ⇒ toast, đóng, màn xem trước lại · ERR-DAY (hoặc lượt chạy lại kiểm trả ngày khác ngày hộp đang hỏi) ⇒ toast lỗi, đóng, màn tải lại · ERR-STATE ⇒ giữ hộp, câu lỗi, chạy lại xem trước,
// GIỮ lý do đã gõ, mã mới · ERR-BUSY ⇒ giữ hộp + mã · GATE_BLOCKED ⇒ hộp chuyển sang trạng thái bị chặn (nút «Đóng») · lỗi ghi / từ chối khác ⇒ giữ hộp và mọi giá trị. Vướng Chặn khi mở ⇒ không cho xác nhận.

import { ChangeDetectionStrategy, Component, ElementRef, Inject, Injector, OnDestroy, OnInit } from '@angular/core';
import { AbstractControl, ValidationErrors, Validators } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { Subscription, firstValueFrom } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { focusFirstInvalid } from '@ui/dialogs/dialog-save-flow/focus-first-invalid';
import { confirmDiscard } from '@ui/dialogs/unsaved-changes/unsaved-changes.guard';
import { NightAuditNamePipe } from '../night-audit-name.pipe';
import { GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import { BaseDialogModuleComponent } from '@ui/base/base-dialog-module.component';
import type { ContextChange } from '@core/services/role-context.service';
import { formatNumberCell } from '@core/utils/number-format.util';
import type { CtInfoOption } from '@ui/forms/ct-info/ct-info.model';
import type { SimpleTableColumn } from '@ui/simple-table/simple-table.state';
import type { RequestIntent } from '../../../shared/request-intent.util';
import { NightAuditClosePreviewDTO, NightAuditCommandResultDTO, NightAuditIssueDTO } from '../night-audit.model';
import { NightAuditService } from '../night-audit.service';
import {
  issueName,
  NIGHT_AUDIT_PAGE_MAX, NIGHT_AUDIT_TEXT_MAX, NightAuditReasonSlot, NightAuditTone, buildCloseCommand, cleanLength, confirmSeed, dayText, fingerprintOf, isValidNote, isValidReason, levelTone, nightAuditHotelLabel, outcomeKind,
  reasonSlots, staleTurn, warningRows,
} from '../night-audit.util';
import { dupIsSame, newNightAuditIntent, sendWithIntent } from '../night-audit.intent';
import { sameHotel } from '../../../shared/catalog-edit-stamp.util';

/** Dữ liệu mở hộp. `onDone` = màn M1 chạy lượt xem trước mới (sau OK / ERR-DUP / ERR-DAY / bị chặn). */
export interface NightAuditCloseConfirmData {
  dto: null;
  modulePrefix: string;
  moduleName?: string;
  roleKey: any;
  /** `closed` = ngày ĐÃ đóng (OK / ERR-DUP cùng nội dung): màn «Đóng ngày» đóng theo, về trang «Ngày hệ thống»; ngược lại màn xem trước lại (dev 2026-12-24, D2). */
  onDone?: (closed: boolean) => void;
  /** Lượt xem trước màn «Đóng ngày» đang hiện: vẽ hộp ngay, trong lúc hộp chạy lại kiểm (R-11-02-55). */
  seed?: NightAuditClosePreviewDTO | null;
}

/** Ô lý do: 10–500 ký tự sau khi bỏ khoảng trắng (câu «Lý do phải từ 10 đến 500 ký tự.»). */
const reasonValidator = (c: AbstractControl): ValidationErrors | null => (isValidReason(c.value) ? null : { reasonLength: { messageKey: 'night-audit.confirm.reasonInvalid' } });
/** Ô ghi chú: ≤ 500 ký tự sau khi bỏ khoảng trắng (NOTE_TOO_LONG). */
const noteValidator = (c: AbstractControl): ValidationErrors | null => (isValidNote(c.value) ? null : { noteLength: { messageKey: 'night-audit.confirm.noteTooLong' } });

@Component({
  selector: 'app-night-audit-close-confirm',
  templateUrl: './night-audit-close-confirm.component.html',
  imports: [SharedModule, NightAuditNamePipe, GErrorStateComponent, GSkeletonComponent],
  providers: [NightAuditService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class NightAuditCloseConfirmComponent extends BaseDialogModuleComponent<NightAuditClosePreviewDTO, never, NightAuditService> implements OnInit, OnDestroy {
  override moduleName = 'NightAudit';
  override modulePrefix = 'night-audit';

  /** Thân hộp: đang chạy lại xem trước · sẵn sàng · lỗi tải. */
  state: 'loading' | 'ready' | 'error' = 'loading';
  /** Câu của máy chủ khi đọc không thành công. */
  errorMessage = '';
  /** Lượt xem trước mới nhất của hộp. */
  preview: NightAuditClosePreviewDTO | null = null;
  /** Các ô Lý do (mỗi mã kiểm cần lý do một ô). */
  slots: NightAuditReasonSlot[] = [];
  /** Bảng «Cảnh báo sẽ được ghi lại». */
  warnings: NightAuditIssueDTO[] = [];
  /** Đang gửi lệnh. */
  saving = false;
  /** Đang chạy lại kiểm mà vẫn giữ nội dung trên hộp (nút xác nhận khoá, quay vòng). */
  checking = false;
  /** Ghi chú trong hộp (kết cục giữ hộp). */
  topNote: { tone: 'warn' | 'error'; text: string } | null = null;

  readonly textMax = NIGHT_AUDIT_TEXT_MAX;
  readonly warningColumns: SimpleTableColumn<NightAuditIssueDTO>[] = [
    { key: 'stt', type: 'stt', label: 'base.order', width: '4rem' },
    { key: 'name', label: 'night-audit.check.condition', width: '260px' },
    { key: 'message', label: 'night-audit.issue.message' },
    { key: 'level', label: 'night-audit.issue.level', width: '170px' },
  ];

  private readonly intent: RequestIntent;
  private destroyed = false;
  private sub?: Subscription;
  private readonly host: ElementRef<HTMLElement>;

  /** Dựng hộp: form chỉ có ô Ghi chú (ô lý do thêm theo kết quả xem trước) và bộ giữ mã theo (người dùng, khách sạn, `close`). */
  constructor(
    dialogRef: MatDialogRef<NightAuditCloseConfirmComponent>,
    @Inject(MAT_DIALOG_DATA) public override data: NightAuditCloseConfirmData,
    injector: Injector,
  ) {
    super(injector, NightAuditService, dialogRef);
    this.host = injector.get<ElementRef<HTMLElement>>(ElementRef);
    this.intent = newNightAuditIntent(this.roleContext.accountInfo?.id, this.roleContext.currentDepartment, 'close');
    this.form = this.fb.group({ note: [null, [noteValidator]] });
  }

  /** Mở hộp ⇒ chạy lại xem trước (danh sách trong hộp là kết quả mới nhất — R-11-02-55); trong lúc chờ vẽ sẵn lượt màn «Đóng ngày» vừa hiện, nút xác nhận còn khoá. */
  ngOnInit(): void {
    const seed = confirmSeed(this.data.seed);
    if (seed) this.apply(seed);
    this.load();
  }

  /** Đánh dấu hộp đã đóng; huỷ lượt đọc đang bay. */
  ngOnDestroy(): void {
    this.destroyed = true;
    this.sub?.unsubscribe();
  }

  /** Khách sạn lúc mở hộp. */
  private readonly openedHotel = this.roleContext.currentDepartment;

  /** Đổi khách sạn giữa chừng ⇒ đóng hộp (lessons #25). Lõi đồng bộ danh mục hay làm mới tài khoản CÙNG khách sạn thì GIỮ hộp — không làm mất phần đang nhập. */
  protected override onContextChanged(change: ContextChange): void {
    if (!this.saving && change.kind === 'account' && !sameHotel(this.openedHotel, this.roleContext.currentDepartment)) this.dialogRef?.close(false);
  }

  /** Tiêu đề «Đóng ngày [D]?». */
  get titleText(): string {
    return this.translate.instant('night-audit.confirm.title', { date: this.askedDate });
  }

  /** Ngày hộp đang hỏi ở tiêu đề `dd/MM/yyyy`: của lượt đang hiện, chưa có thì của màn mở hộp. */
  private get askedDate(): string { return dayText((this.preview ?? this.data.seed)?.businessDate); }

  /** Ngày D `dd/MM/yyyy`. */
  get titleDate(): string { return dayText(this.preview?.businessDate); }

  /** Ngày D + 1 `dd/MM/yyyy`. */
  get nextDate(): string { return dayText(this.preview?.nextDate); }

  /** Lượt xem trước của hộp còn vướng Chặn (hoặc chưa có ngày hệ thống) ⇒ không cho xác nhận. */
  get blocked(): boolean {
    const p = this.preview;
    return !!p && (!p.hasBusinessDate || !p.canClose || p.blockCount > 0);
  }

  /** Nút «Xác nhận đóng ngày» mở: đã có kết quả của CHÍNH hộp (không đang chạy lại kiểm), không bị chặn, không đang gửi. KHÔNG khoá theo ô lý do / ghi chú (dev 2026-12-24 S5a, UD-10): bấm khi còn ô lỗi thì lõi tô đỏ mọi ô và nhảy tới ô đầu. */
  get canConfirm(): boolean {
    return this.state === 'ready' && !!this.preview && !this.blocked && !this.checking && !this.saving;
  }

  /** Bốn hàng đối tượng: Khách sạn · Ngày đóng · Ngày hệ thống sau khi đóng · Số vướng theo mức. */
  get facts(): CtInfoOption[] {
    const p = this.preview;
    if (!p) return [];
    const counts = this.translate.instant('night-audit.confirm.counts', { warn: this.count(p.warningCount), high: this.count(p.highWarningCount), reason: this.count(p.reasonWarningCount) });
    return [
      { label: this.translate.instant('night-audit.hotelName'), isTranslate: false, value: nightAuditHotelLabel(p.hotelCode, p.hotelName) },
      { label: this.translate.instant('night-audit.confirm.closeDate'), isTranslate: false, value: dayText(p.businessDate), valueClass: 'g-text--strong' },
      { label: this.translate.instant('night-audit.closeDay.nextDate'), isTranslate: false, value: dayText(p.nextDate), valueClass: 'g-text--strong' },
      { label: this.translate.instant('night-audit.confirm.countsLabel'), isTranslate: false, value: counts },
    ];
  }

  /** Câu bị chặn «Không thể đóng ngày [D]: còn [N] vướng mức Chặn.» (hoặc «Khách sạn chưa có ngày hệ thống»). */
  get blockedText(): string {
    const p = this.preview;
    if (p && !p.hasBusinessDate) return this.translate.instant('night-audit.noDate');
    return this.translate.instant('night-audit.closeDay.bandBlocked', { date: dayText(p?.businessDate), n: this.count(p?.blockCount) });
  }

  /** Bảng cảnh báo chỉ có trang đầu (máy chủ tối đa ${NIGHT_AUDIT_PAGE_MAX} dòng): còn thiếu ⇒ số đang hiện / tổng; đủ ⇒ null. */
  get warningsCut(): { n: number; total: number } | null {
    const p = this.preview;
    const total = p ? p.highWarningCount + p.reasonWarningCount + p.warningCount : 0;
    return total > this.warnings.length ? { n: this.warnings.length, total } : null;
  }

  /** Số đếm viết kiểu Việt («1.234») trong câu báo (dev 2026-12-24 S2). */
  private count(value: number | null | undefined): string { return formatNumberCell(value ?? 0, 'vi', { decimals: 0 }) ?? '0'; }

  /** Bộ đếm «n/500» của một ô (đếm sau khi bỏ khoảng trắng). */
  counter(control: string): string {
    return `${cleanLength(this.form.get(control)?.value)}/${NIGHT_AUDIT_TEXT_MAX}`;
  }

  /** Pill của mức. */
  tone(level: string): NightAuditTone { return levelTone(level); }

  /** Chạy lại xem trước không khoá; hộp đang có nội dung thì giữ nguyên tới khi có kết quả (trang đầu 100 dòng Vướng — đủ cho bảng cảnh báo khi không còn Chặn). */
  load(): void {
    const department = this.roleContext.currentDepartment;
    if (this.state === 'ready') this.checking = true; else this.state = 'loading';
    this.errorMessage = '';
    this.sub?.unsubscribe();
    this.sub = this.service.previewClose({ pageIndex: 1, pageSize: NIGHT_AUDIT_PAGE_MAX }).subscribe({
      next: (res) => {
        if (staleTurn(this.destroyed, department, this.roleContext.currentDepartment)) return;
        this.checking = false;
        const result = this.responseAdapter.mutation(res);
        const dto = this.responseAdapter.payload<NightAuditClosePreviewDTO>(res) ?? null;
        if (!result.ok || !dto) { this.state = 'error'; this.errorMessage = result.message ?? ''; }
        else if (this.dayChanged(dto)) this.finish('error', this.translate.instant('night-audit.confirm.dayChanged', { from: this.askedDate, to: dayText(dto.businessDate) }));
        else this.apply(dto);
        this.cdr.markForCheck();
      },
      error: () => { this.checking = false; this.state = 'error'; this.cdr.markForCheck(); },
    });
  }

  /** Ngày hệ thống của lượt mới KHÁC ngày hộp đang hỏi (người khác vừa đóng / mở lại ngày): không lẳng lặng đổi ngày rồi mở nút — xử như ERR-DAY. */
  private dayChanged(dto: NightAuditClosePreviewDTO): boolean {
    return !!this.askedDate && dto.hasBusinessDate && dayText(dto.businessDate) !== this.askedDate;
  }

  /**
   * Nhận một lượt xem trước: dựng lại ô lý do theo mã kiểm cần lý do — ô của mã vẫn cần được GIỮ NGUYÊN control nên chữ đã gõ còn (M3 ERR-STATE), ô của mã không còn cần bị bỏ, mã mới thêm ô trống;
   * dựng lại nhãn / ràng buộc của các ô.
   */
  apply(dto: NightAuditClosePreviewDTO): void {
    const next = reasonSlots(dto.reasonCheckCodes, dto.issues);
    for (const old of this.slots) if (!next.some((s) => s.control === old.control)) this.form.removeControl(old.control);
    for (const slot of next) if (!this.form.get(slot.control)) this.form.addControl(slot.control, this.fb.control(null, [Validators.required, reasonValidator]));
    this.slots = next;
    this.preview = dto;
    this.warnings = warningRows(dto.issues);
    this.controlOptions = this.appCommon.getAllControlOptions(this.form, this.modulePrefix);
    this.controlOptions['note'].label = 'night-audit.confirm.note';
    for (const slot of next) {
      const options = this.controlOptions[slot.control];
      options.label = this.translate.instant('night-audit.confirm.reasonFor', { name: issueName((key) => this.translate.instant(key), slot) });
    }
    this.state = 'ready';
  }

  /** «Huỷ» / «Đóng» / ×: đóng hộp, không đổi gì (khoá khi đang gửi). Hộp đang báo bị chặn / lỗi thì × làm như «Đóng»: màn M1 xem trước lại, không để nguyên dải xanh cũ. */
  readonly cancel = (): void => {
    if (this.saving) return;
    if (this.blocked || this.state === 'error') this.closeAndRefresh();
    else this.dialogRef?.close(false);
  };

  /** Hỏi trước khi đóng (S10, UL26): đã gõ lý do / ghi chú thì hỏi «Bỏ thay đổi chưa lưu?»; đang gửi ⇒ giữ hộp; hộp bị chặn (chữ đã gõ không gửi được nữa) ⇒ đóng thẳng. Lỗi đọc vẫn hỏi vì «Thử lại» còn giữ chữ. */
  readonly confirmClose = async (): Promise<boolean> => {
    if (this.saving) return false;
    if (!this.form.dirty || this.blocked) return true;
    return !!(await firstValueFrom(confirmDiscard(this.dialog, this.translate)));
  };

  /** Nút «Huỷ» / «Đóng»: hỏi (nếu đã gõ) rồi đóng. */
  async requestCancel(): Promise<void> {
    if (await this.confirmClose()) this.cancel();
  }

  /** Bấm nút chính khi còn ô lỗi: lõi tô đỏ mọi ô và nhảy tới ô lỗi đầu tiên (S5a; Validate = chỉ lõi). */
  private async revealErrors(): Promise<void> {
    this.form.markAllAsTouched();
    this.cdr.detectChanges();
    await focusFirstInvalid(this.host.nativeElement);
  }

  /** «Đóng» ở trạng thái bị chặn / lỗi: đóng hộp và cho màn M1 xem trước lại. */
  closeAndRefresh(): void {
    this.data.onDone?.(false);
    this.dialogRef?.close(false);
  }

  /** «Xác nhận đóng ngày»: gửi CloseDay theo ý định rồi xử lý kết cục (M3). */
  async confirm(): Promise<void> {
    if (!this.canConfirm || !this.preview) return;
    if (!this.form.valid) {
      await this.revealErrors();
      return;
    }
    const payload = buildCloseCommand(this.preview.businessDate, this.slots, this.form.getRawValue(), this.form.getRawValue().note);
    const turn = this.roleContext.currentDepartment;
    this.saving = true;
    this.topNote = null;
    try {
      // Dấu nội dung kèm dòng nhật ký mới nhất: đóng lại SAU một Mở lại ngày là ý định mới, không dùng lại mã của lần đóng trước đã mất phản hồi.
      const print = fingerprintOf({ ...payload, latestLogId: this.preview.latestLogId ?? null });
      const sent = await sendWithIntent(this.intent, print, (requestId) => this.service.closeDay({ ...payload, requestId }));
      if (staleTurn(this.destroyed, turn, this.roleContext.currentDepartment)) return;
      const result = (sent.res as { data?: NightAuditCommandResultDTO | null })?.data ?? null;
      const message = sent.outcome.message;
      switch (outcomeKind(sent.outcome)) {
        case 'ok':
          this.finish('success', message || this.translate.instant('night-audit.confirm.done'));
          return;
        case 'dup':
          if (dupIsSame(sent)) this.finish('success', message || this.translate.instant('night-audit.confirm.done'));
          else this.finish('warn', this.translate.instant('night-audit.confirm.dupOther'));
          return;
        case 'day':
          this.finish('error', message);
          return;
        case 'state':
          this.topNote = { tone: 'error', text: message };
          this.load();
          return;
        case 'blocked':
          if (result?.preview) this.apply(result.preview);
          else this.load();
          this.topNote = { tone: 'error', text: message };
          return;
        case 'busy':
          this.topNote = { tone: 'warn', text: message };
          return;
        default:
          this.topNote = { tone: 'error', text: message || this.translate.instant('night-audit.confirm.sendFailed') };
      }
    } catch {
      if (!this.destroyed) this.topNote = { tone: 'error', text: this.translate.instant('night-audit.confirm.sendFailed') };
    } finally {
      this.saving = false;
      this.cdr.markForCheck();
    }
  }

  /** Kết thúc hộp: toast theo tông, màn M1 xem trước lại, đóng hộp. */
  private finish(tone: 'success' | 'warn' | 'error', title: string): void {
    if (tone === 'success') this.gSnack.success({ title });
    else if (tone === 'warn') this.gSnack.warn({ title });
    else this.gSnack.error({ title });
    this.data.onDone?.(tone === 'success');
    this.dialogRef?.close(true);
  }
}
