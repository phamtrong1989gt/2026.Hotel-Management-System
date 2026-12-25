// move/folio-move-form.component.ts — M15 «Hộp Chuyển trang» + M16 «Hộp Chuyển FOLIO» (form-dialog create-only, dialog-lg, tông warn; F-08-05 K17, R-08-05-1…26, một lệnh `MoveTransaction`; MỘT component hai chế độ — UI-08-05-1).
// Nguồn (chỉ đọc): số giao dịch chọn (gốc kèm «kèm [k] dòng điều chỉnh»), Folio / phòng / trang nguồn, tổng tiền chuyển. Đích: trang (chuyển trang: khác trang nguồn; chuyển Folio: điền sẵn trang nguồn) và, ở chế độ Folio, Folio đích
// (mọi Folio của đơn trừ nguồn và Folio đã đóng sổ; MAIN = 0). Ghi chú tuỳ chọn ≤ 500. Nút «Xác nhận thực hiện» (+ hộp xác nhận vì là hành động nhạy cảm) gửi theo RequestIntent kèm Folio / trang nguồn lúc mở.
// Vướng ⇒ giữ hộp + thông điệp máy chủ ở đầu thân + tô đỏ dòng vướng (`blockedIds`). UI/UX HOÃN (ui-debt.md UI-08-05-1): control có sẵn, KHÔNG SCSS riêng. KHÔNG «LƯU & THÊM MỚI» (hideSaveNew — UL22).
import { ChangeDetectionStrategy, Component, DestroyRef, Inject, Injector, OnInit, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { AbstractControl, Validators } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { SharedModule } from '@ui/shared.module';
import type { CtInfoOption } from '@ui/forms/ct-info/ct-info.model';
import { GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import { FOLIO_MAX_SELECTED, FOLIO_REFERENT_ADJUST, FOLIO_TEXT_MAX, FolioMoveMode, FolioPostResultDTO, FolioTransactionDTO } from '../folio.model';
import { FolioService } from '../folio.service';
import { FolioWriteBase, FolioWriteData } from '../folio.write-base';
import { folioMoney, folioTargetName, hash53, numOrNull, txLabel } from '../folio.util';
import { MovePlan, buildMovePayload, moveFolioChoices, movePageIssue, moveRouteParts } from '../folio.dot2.util';
import { folioTxColumns, trackTxId } from '../folio.table.util';

export interface FolioMoveData extends FolioWriteData {
  /** `page` = chuyển trang trong cùng Folio (M15); `folio` = chuyển sang Folio khác (M16). */
  mode: FolioMoveMode;
  /** Kế hoạch lập từ các dòng ĐANG HIỆN đã chọn (đã kèm dòng điều chỉnh của gốc). */
  plan: MovePlan;
  /** Nhãn Folio nguồn («FOLIO 101 - P101» / «MAIN»). */
  sourceLabel: string;
}

@Component({
  selector: 'app-folio-move-form',
  templateUrl: './folio-move-form.component.html',
  imports: [SharedModule, GErrorStateComponent, GSkeletonComponent],
  providers: [FolioService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class FolioMoveFormComponent extends FolioWriteBase implements OnInit {
  folioOptions: { id: number; name: string }[] = [];
  readonly columns = folioTxColumns(() => this.translate.instant('folio.card.noRoomShort'));
  readonly maxSelected = FOLIO_MAX_SELECTED;
  /** Khoá theo dõi dòng của bảng chỉ đọc «Giao dịch sẽ chuyển» (Id giao dịch). */
  readonly trackRow = trackTxId;
  private readonly destroyRef = inject(DestroyRef);

  /** Dựng form (ba ô) và bộ giữ mã RequestIntent riêng cho (kiểu chuyển, đơn, tập giao dịch). */
  constructor(
    dialogRef: MatDialogRef<FolioMoveFormComponent>,
    @Inject(MAT_DIALOG_DATA) public override data: FolioMoveData,
    injector: Injector,
  ) {
    super(injector, dialogRef, `move:${data.mode}:${data.reservationId}:${hash53(data.plan.ids.join('-'))}`);
    this.form = this.fb.group({
      targetFolioKey: [null, [(c: AbstractControl) => (this.mode === 'folio' && (c.value === null || c.value === '') ? { required: true } : null)]],
      targetPage: [null, [(c: AbstractControl) => this.pageRule(c)]],
      note: [null, [Validators.maxLength(FOLIO_TEXT_MAX)]],
    });
  }

  /** Gắn nhãn; chế độ Folio điền sẵn trang nguồn; nạp ngữ cảnh «service» (ngày hệ thống + danh sách Folio của đơn). */
  ngOnInit(): void {
    this.initFormWithDto();
    if (this.mode === 'folio') this.form.get('targetPage')!.setValue(this.plan.page, { emitEvent: false });
    this.form.get('targetFolioKey')!.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => this.cdr.markForCheck());
    this.load();
  }

  /** Kiểu chuyển của hộp. */
  get mode(): FolioMoveMode { return this.data.mode; }

  /** Kế hoạch chuyển (dòng, tổng, kèm điều chỉnh). */
  get plan(): MovePlan { return this.data.plan; }

  /** Tiêu đề hộp theo kiểu chuyển. */
  get titleText(): string { return this.translate.instant(`folio.move.title.${this.mode}`); }

  /** Biểu tượng đầu hộp theo kiểu chuyển. */
  get titleIcon(): string { return this.mode === 'folio' ? 'drive_file_move' : 'swap_horiz'; }

  /** Quá 200 dòng (kể cả dòng chọn kèm) ⇒ khoá nút. */
  get tooMany(): boolean { return this.plan.tooMany; }

  /** Khối Nguồn (chỉ đọc): số giao dịch chọn (kèm bao nhiêu dòng điều chỉnh), Folio / trang nguồn, tổng tiền chuyển. */
  get sourceInfo(): CtInfoOption[] {
    const count = this.plan.attached > 0
      ? this.translate.instant('folio.move.countAttached', { n: this.plan.ids.length - this.plan.attached, k: this.plan.attached })
      : String(this.plan.ids.length);
    return [
      { label: this.translate.instant('folio.move.count'), value: count, isTranslate: false },
      { label: this.translate.instant('folio.move.from'), value: this.translate.instant('folio.move.fromValue', { folio: this.data.sourceLabel, page: this.plan.page ?? '—' }), isTranslate: false },
      { label: this.translate.instant('folio.move.total'), value: folioMoney(this.plan.total), isTranslate: false },
    ] as CtInfoOption[];
  }

  /** Dòng điều chỉnh một phần (đi kèm giao dịch gốc) ⇒ gắn nhãn «Điều chỉnh». */
  isAdjust(row: FolioTransactionDTO): boolean { return row.referentType === FOLIO_REFERENT_ADJUST; }

  /** Nạp ngữ cảnh (ngày hệ thống làm ExpectedDate, trang tối đa, Folio của đơn) và dựng danh sách Folio đích. */
  load(): void {
    this.loadContext('service', null, (ctx) => {
      this.folioOptions = moveFolioChoices(ctx.rooms, this.plan.folioKey).map((r) => ({ id: r.folioKey, name: folioTargetName(r, (key, params) => this.translate.instant(key, params)) }));
      this.form.get('targetPage')!.updateValueAndValidity({ emitEvent: false });
      this.cdr.markForCheck();
    });
  }

  /** Kiểm ô trang đích: bắt buộc, 1..CF-08, không phải 100; chuyển TRANG không trùng trang nguồn (R-08-05-3). */
  private pageRule(control: AbstractControl): { [key: string]: unknown } | null {
    const raw = control.value;
    const issue = movePageIssue(this.mode, raw === '' ? null : numOrNull(raw), this.plan.page, this.context?.maxPage ?? 99);
    return issue === null ? null : { page: { messageKey: `folio.err.movePage.${issue}` } };
  }

  override saveApi = (_isEdit: boolean): any => {
    if (this.asking) return null;   // đang hỏi xác nhận: bỏ lần bấm thừa, không báo lỗi
    if (!this.canSend || !this.form.valid || this.tooMany || this.plan.ids.length === 0 || this.plan.orphanIds.length > 0 || !this.plan.sameBill) return this.errorResult(this.translate.instant('validate.format'));
    return this.save();
  };

  /** Dòng «Từ <nguồn> → <đích>» của hộp xác nhận (D1b): Folio · Trang nguồn → Folio · Trang đích; chuyển TRANG thì đích là chính Folio nguồn. */
  private get routeLine(): string {
    const t = (key: string, params?: object): string => this.translate.instant(key, params);
    const picked = this.mode === 'folio' ? this.folioOptions.find((o) => o.id === numOrNull(this.form.get('targetFolioKey')!.value))?.name ?? '—' : this.data.sourceLabel;
    return t('folio.move.route', moveRouteParts(this.data.sourceLabel, this.plan.page, picked, numOrNull(this.form.get('targetPage')!.value), (n) => t('folio.ctx.page', { n })));
  }

  /** Tên đọc được của giao dịch vướng (dòng của bảng «Giao dịch sẽ chuyển»). */
  protected override txLabelOf(id: number): string | null {
    const row = this.plan.rows.find((r) => r.id === id);
    return row ? txLabel(row) : null;
  }

  /** Hỏi xác nhận (hành động nhạy cảm) rồi gửi lệnh Chuyển theo ý định; thành công ⇒ M1 nạp lại, hộp đóng. */
  private async save(): Promise<any> {
    const ok = await this.askConfirm({
      title: this.translate.instant(`folio.move.confirmTitle.${this.mode}`), message: [this.routeLine, this.translate.instant('folio.move.confirmMessage', { n: this.plan.ids.length, total: folioMoney(this.plan.total) })].join('\n'),
      icon: 'help_outline', variant: 'warn', okLabel: this.translate.instant('folio.move.ok'), cancelLabel: this.translate.instant('folio.back'),
    });
    if (!ok || this.destroyed) return null;
    const draft = buildMovePayload(this.mode, this.plan, this.form.getRawValue(), this.reservationId, this.expectedDate, '');
    return this.submit(draft, (requestId) => this.service.moveTransaction({ ...draft, requestId }), { kind: 'service', paymentKind: null });
  }

  /** Câu thành công của lệnh chuyển: «Đã chuyển [N] giao dịch» (máy chủ không trả số dư bill của lệnh chuyển). */
  protected override successMessage(_result: FolioPostResultDTO | null, repeated: boolean): string {
    return this.translate.instant(repeated ? 'folio.move.doneAgain' : 'folio.move.done', { n: this.plan.ids.length });
  }
}
