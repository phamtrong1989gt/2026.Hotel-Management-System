// close/complaint-close-form.component.ts — M11 «Đã xử lý xong» (ComplaintResolveForm, K53, quyền Resolve) và M12 «Mở lại khiếu nại» (ComplaintReopenForm, K54, quyền Reopen) — form-dialog edit, dialog-md (F-13-03 M3 / M4).
// M11: `g-note` đầu thân — cảnh báo ẩn danh (IsAnonymized: mô tả + cách xử lý sẽ bị che) và nhắc chưa gắn đền bù (+ số giao dịch đền bù chưa gắn — UI-13-03-5); ô Cách xử lý* ≤ 2000.
// M12: `g-note` hậu quả «Cách xử lý và ngày xử lý xong hiện có sẽ bị xoá…»; ô Lý do mở lại* ≤ 500. Cả hai: dòng nhắc «Không nhập số giấy tờ của khách», Xác nhận khoá khi trống / quá dài / đang xử lý.
import { ChangeDetectionStrategy, Component, Inject, Injector, OnInit } from '@angular/core';
import { AbstractControl, ValidationErrors } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { SharedModule } from '@ui/shared.module';
import type { RequestIntent } from '../../../shared/request-intent.util';
import { COMPLAINT_REASON_MAX, COMPLAINT_STATUS, COMPLAINT_TEXT_MAX, ComplaintSaveResultDTO } from '../complaint.model';
import { ComplaintService } from '../complaint.service';
import { ComplaintWriteBase, ComplaintWriteData } from '../complaint.write-base';
import { buildReopenPayload, buildResolvePayload, textIssue } from '../complaint.util';

export type ComplaintCloseMode = 'resolve' | 'reopen';

export interface ComplaintCloseData extends ComplaintWriteData {
  mode: ComplaintCloseMode;
}

@Component({
  selector: 'app-complaint-close-form',
  templateUrl: './complaint-close-form.component.html',
  imports: [SharedModule],
  providers: [ComplaintService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class ComplaintCloseFormComponent extends ComplaintWriteBase implements OnInit {
  private readonly intent: RequestIntent;

  /** Dựng form một ô (Cách xử lý / Lý do mở lại) và bộ giữ mã `resolve:<Id>` / `reopen:<Id>`. */
  constructor(
    dialogRef: MatDialogRef<ComplaintCloseFormComponent>,
    @Inject(MAT_DIALOG_DATA) public override data: ComplaintCloseData,
    injector: Injector,
  ) {
    super(injector, dialogRef);
    this.intent = this.newIntent(`${data.mode}:${data.complaint.id}`);
    this.form = this.fb.group({ note: ['', [(c: AbstractControl) => this.noteRule(c)]] });
  }

  /** Gắn nhãn ô theo chế độ. */
  ngOnInit(): void {
    this.initFormWithDto();
    const options = this.controlOptions?.['note'];
    if (options) options.label = this.mode === 'resolve' ? 'complaint.form.resolvedNote' : 'complaint.form.reopenReason';
  }

  /** Chế độ hộp. */
  get mode(): ComplaintCloseMode { return this.data.mode; }

  /** Trần độ dài của ô (2000 cách xử lý · 500 lý do mở lại). */
  get max(): number { return this.mode === 'resolve' ? COMPLAINT_TEXT_MAX : COMPLAINT_REASON_MAX; }

  /** Tiêu đề hộp. */
  get titleText(): string { return this.translate.instant(`complaint.${this.mode}.title`, { id: this.data.complaint.id }); }

  /** Số ký tự đã nhập (sau cắt). */
  get length(): number { return String(this.form.get('note')?.value ?? '').trim().length; }

  /** M11: dòng nhắc ẩn danh (cảnh báo). */
  get anonymizedNote(): boolean { return this.mode === 'resolve' && this.data.complaint.isAnonymized; }
  /** M11: dòng nhắc chưa gắn đền bù (thông tin). */
  get noCompensationNote(): boolean { return this.mode === 'resolve' && !this.data.complaint.hasActiveCompensation; }
  /** M11: số giao dịch đền bù của đơn chưa gắn khiếu nại nào. */
  get unlinkedCount(): number { return this.data.complaint.unlinkedCompensationCount ?? 0; }

  /** Câu nhắc đền bù (+ «Đơn có [n] giao dịch đền bù đã ghi chưa gắn…» khi có). */
  get compensationNoteText(): string {
    const head = this.translate.instant('complaint.resolve.noCompensation');
    return this.unlinkedCount > 0 ? `${head} ${this.translate.instant('complaint.resolve.unlinked', { n: this.unlinkedCount })}` : head;
  }

  /** Xác nhận khoá khi đang xử lý / cần Tải lại. Ô còn lỗi KHÔNG khoá nút: bấm ⇒ `save()` hiện mọi lỗi dưới ô + nhảy tới ô lỗi đầu. */
  get canSave(): boolean { return !this.busy && !this.reloadable; }

  /** Ô bắt buộc (sau cắt) và không quá trần — câu khớp máy chủ. */
  private noteRule(control: AbstractControl): ValidationErrors | null {
    const issue = textIssue(control.value, true, this.data?.mode === 'reopen' ? COMPLAINT_REASON_MAX : COMPLAINT_TEXT_MAX);
    if (!issue) return null;
    return { [issue]: { messageKey: `complaint.err.${this.data?.mode === 'reopen' ? 'reopen' : 'resolve'}.${issue}` } };
  }

  /** Gửi K53 / K54 (đủ trường, mốc của bản đang mở). */
  async save(): Promise<void> {
    if (!this.canSave) return;
    if (this.form.invalid) { await this.revealErrors(); return; }
    const d = this.data.complaint;
    const note = this.form.get('note')!.value;
    const target = this.mode === 'resolve' ? COMPLAINT_STATUS.Resolved : COMPLAINT_STATUS.Open;
    const matches = (saved: ComplaintSaveResultDTO | null) => saved?.complaintId === d.id && saved?.status === target;
    if (this.mode === 'resolve') {
      const draft = buildResolvePayload(d, note, '');
      const result = await this.submitCommand(this.intent, draft, (requestId) => this.service.resolve({ ...draft, requestId }), matches);
      if (result.done) this.finish('complaint.done.resolve', result.saved);
    } else {
      const draft = buildReopenPayload(d, note, '');
      const result = await this.submitCommand(this.intent, draft, (requestId) => this.service.reopen({ ...draft, requestId }), matches);
      if (result.done) this.finish('complaint.done.reopen', result.saved);
    }
  }
}
