// assign/complaint-assign-form.component.ts — M10 «Phân công khiếu nại» (screens.yaml ComplaintAssignForm, form-dialog edit, dialog-md; F-13-03 M2; quyền Start — decisions #13).
// Ô Người phụ trách = ô tìm người dùng của lõi (SearchAssignees, gõ từ 2 ký tự), điền sẵn người hiện tại; nút phụ «Giao cho tôi» (UI-13-03-4) và «Chưa phân công» (CHỈ khi Open — R-13-03-7).
// Lưu khoá khi chưa đổi gì / đang xử lý; lỗi «Người phụ trách không hợp lệ» hiện `g-note` (nguyên văn máy chủ). Mốc so-sánh-rồi-ghi = bản chi tiết đang mở; lệnh theo ý định `assign:<Id>`.
import { ChangeDetectionStrategy, Component, Inject, Injector, OnInit } from '@angular/core';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { SharedModule } from '@ui/shared.module';
import type { RequestIntent } from '../../../shared/request-intent.util';
import { COMPLAINT_STATUS, ComplaintSaveResultDTO } from '../complaint.model';
import { ComplaintService } from '../complaint.service';
import { ComplaintWriteBase, ComplaintWriteData } from '../complaint.write-base';
import { buildAssignPayload, idOrNull } from '../complaint.util';

@Component({
  selector: 'app-complaint-assign-form',
  templateUrl: './complaint-assign-form.component.html',
  imports: [SharedModule],
  providers: [ComplaintService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class ComplaintAssignFormComponent extends ComplaintWriteBase implements OnInit {
  /** Đường dẫn tìm người dùng (ô select-api). */
  assigneeApiUrl = '';
  /** Tên hiển thị của người đang chọn (khi chưa có trong danh sách gợi ý). */
  selectedName: string | null = null;
  private readonly intent: RequestIntent;

  /** Dựng form một ô (điền sẵn người hiện tại) và bộ giữ mã `assign:<Id>`. */
  constructor(
    dialogRef: MatDialogRef<ComplaintAssignFormComponent>,
    @Inject(MAT_DIALOG_DATA) public override data: ComplaintWriteData,
    injector: Injector,
  ) {
    super(injector, dialogRef);
    this.intent = this.newIntent(`assign:${data.complaint.id}`);
    this.selectedName = data.complaint.assignedUserName ?? null;
    this.form = this.fb.group({ assignedUserId: [data.complaint.assignedUserId ?? null] });
  }

  /** Gắn nhãn ô và đường dẫn tìm. */
  ngOnInit(): void {
    this.initFormWithDto();
    const options = this.controlOptions?.['assignedUserId'];
    if (options) options.label = 'complaint.form.assignedUserId';
    this.form.patchValue({ assignedUserId: this.data.complaint.assignedUserId ?? null }, { emitEvent: false });
    this.assigneeApiUrl = this.service.assigneeSearchUrl;
  }

  /** Tiêu đề «Phân công khiếu nại [Id]». */
  get titleText(): string { return this.translate.instant('complaint.assign.title', { id: this.data.complaint.id }); }

  /** «Chưa phân công» chỉ có khi khiếu nại còn Open (InProgress bắt buộc có người — R-13-03-7). */
  get canUnassign(): boolean { return this.data.complaint.status === COMPLAINT_STATUS.Open; }

  /** Giá trị đang chọn (null = chưa phân công). */
  get chosen(): number | null { return idOrNull(this.form.get('assignedUserId')?.value); }

  /** Lưu khoá khi chưa đổi gì, InProgress mà để trống, hoặc đang xử lý. */
  get canSave(): boolean {
    const chosen = this.chosen;
    return !this.busy && !this.reloadable && chosen !== (this.data.complaint.assignedUserId ?? null) && (chosen !== null || this.canUnassign);
  }

  /** «Giao cho tôi»: điền ô bằng người đang đăng nhập rồi Lưu (UI-13-03-4). */
  assignToMe(): void {
    const me = idOrNull(this.roleContext.accountInfo?.id ?? this.accountInfo?.id);
    if (me === null) return;
    this.selectedName = this.roleContext.accountInfo?.displayName ?? this.accountInfo?.displayName ?? this.translate.instant('complaint.filter.me');
    this.form.get('assignedUserId')!.setValue(me);
    void this.save();
  }

  /** «Chưa phân công» (chỉ khi Open). */
  unassign(): void {
    if (!this.canUnassign) return;
    this.selectedName = null;
    this.form.get('assignedUserId')!.setValue(null);
  }

  /** Gửi lệnh Phân công (đủ trường, mốc của bản đang mở). */
  async save(): Promise<void> {
    if (!this.canSave) return;
    const d = this.data.complaint;
    const draft = buildAssignPayload(d, this.form.get('assignedUserId')!.value, '');
    const result = await this.submitCommand(this.intent, draft, (requestId) => this.service.assign({ ...draft, requestId }), (saved: ComplaintSaveResultDTO | null) => saved?.complaintId === d.id);
    if (result.done) this.finish('complaint.done.assign', result.saved);
  }
}
