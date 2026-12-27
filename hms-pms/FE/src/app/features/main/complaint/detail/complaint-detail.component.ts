// detail/complaint-detail.component.ts — M9 «Chi tiết khiếu nại» (screens.yaml ComplaintDetail, detail-dialog dialog-xl, chỉ đọc, footer chỉ «Đóng»; F-13-03 M1 + F-13-02 M1 khối Đền bù + khối Hoàn tiền).
// Nạp lại theo Id (GetById, quyền Detail — R-13-03-5); «Dữ liệu không tồn tại» khi không còn. Nút đầu hộp theo trạng thái (UI-13-03-2): Lịch sử · Sửa (M1, Edit) · Phân công (M10, Start) · Bắt đầu xử lý (ghi trực tiếp, Start —
// khoá kèm chú thích khi chưa có người phụ trách) · Đã xử lý xong (M11, Resolve) · Mở lại (M12, Reopen). Nút TRONG khối (UI-13-02-2, UI-13-03-6; quyền Compensate — decisions #14): Ghi đền bù (M4 + M5) · Gắn đền bù đã ghi (M6 + M7)
// · Gỡ gắn đền bù (M8) · Gắn hoàn tiền (M13) · Gỡ gắn hoàn tiền (M14) — gỡ gắn dùng `confirmWithNote` của lõi (lý do 1–500 bắt buộc, UI-13-02-6 / UI-13-03-7). Thành công ⇒ nạp lại chi tiết + danh sách.
import { ChangeDetectionStrategy, Component, Inject, Injector, OnDestroy, OnInit } from '@angular/core';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { Observable, Subscription, defer, from, map } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import { BaseDialogModuleComponent } from '@ui/base/base-dialog-module.component';
import type { CtInfoOption } from '@ui/forms/ct-info/ct-info.model';
import { cellDate, cellDateTime, cellPill } from '@ui/base/base-main-module.component';
import type { HeaderAction } from '@ui/table/g-header/g-header.component';
import { UNSAVED_CHANGES_DIALOG_ID } from '@ui/dialogs/unsaved-changes/unsaved-changes.guard';
import { formatMoneyVi } from '@core/utils/money.util';
import { canOpenReservation, openReservation, PmsLinkHost } from '../../../shared/pms-links';
import type { RequestIntent } from '../../../shared/request-intent.util';
import { COMPLAINT_STATUS, ComplaintDetailDTO, ComplaintLinkKind, ComplaintRoomDTO, ComplaintSaveResultDTO, ComplaintTransactionDTO } from '../complaint.model';
import { ComplaintService } from '../complaint.service';
import { COMPLAINT_SEVERITY_PILL, COMPLAINT_STATUS_PILL } from '../complaint.pills';
import {
  buildUnlinkPayload, compensationButtons, detailActions, dupAccepted, fingerprintOf, folioLabel, mergeReloaded, mustStop, outcomeKind, refundButtons, roomStatusKey, stateOf,
} from '../complaint.util';
import { newComplaintIntent, sendWithIntent } from '../complaint.intent';
import { ComplaintEditComponent } from '../edit/complaint-edit.component';
import { ComplaintAssignFormComponent } from '../assign/complaint-assign-form.component';
import { ComplaintCloseFormComponent, ComplaintCloseMode } from '../close/complaint-close-form.component';
import { ComplaintCompensateFormComponent } from '../compensate/complaint-compensate-form.component';
import { ComplaintLinkFormComponent } from '../link/complaint-link-form.component';
import type { ContextChange } from '@core/services/role-context.service';
import { sameHotel } from '../../../shared/catalog-edit-stamp.util';

export interface ComplaintDetailData {
  id: number;
  dto?: { id: number };
  modulePrefix: string;
  roleKey: any;
  moduleName?: string;
  onChanged?: () => void;
}

@Component({
  selector: 'app-complaint-detail',
  templateUrl: './complaint-detail.component.html',
  imports: [SharedModule, GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent],
  providers: [ComplaintService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class ComplaintDetailComponent extends BaseDialogModuleComponent<ComplaintDetailDTO, never, ComplaintService> implements OnInit, OnDestroy {
  override moduleName = 'Complaint';
  override modulePrefix = 'complaint';

  loadState: 'loading' | 'ready' | 'missing' | 'error' = 'loading';
  errorMessage = '';
  complaint: ComplaintDetailDTO | null = null;
  complaintInfo: CtInfoOption[] = [];
  reservationInfo: CtInfoOption[] = [];
  handlingInfo: CtInfoOption[] = [];
  compensationInfo: CtInfoOption[] = [];
  refundInfo: CtInfoOption[] = [];
  /** Đang gửi «Bắt đầu xử lý» (nút quay vòng). */
  starting = false;
  /** Lỗi của «Bắt đầu xử lý» (nguyên văn máy chủ) — `g-note` đầu thân. */
  topNote: { tone: 'warn' | 'error'; text: string } | null = null;
  private destroyed = false;
  private loadSub?: Subscription;
  private startIntent: RequestIntent | null = null;
  private readonly unlinkIntents: Record<ComplaintLinkKind, RequestIntent | null> = { compensation: null, refund: null };

  /** Gắn dịch vụ khiếu nại; hộp chỉ đọc nên form rỗng. */
  constructor(
    dialogRef: MatDialogRef<ComplaintDetailComponent>,
    @Inject(MAT_DIALOG_DATA) public override data: ComplaintDetailData,
    injector: Injector,
  ) {
    super(injector, ComplaintService, dialogRef);
    this.form = this.fb.group({});
  }

  /** Khởi tạo hộp: nạp chi tiết theo Id. */
  ngOnInit(): void {
    this.reload();
  }

  /** Đóng hộp ⇒ huỷ lượt nạp đang bay để không ghi đè hộp đã đóng (lessons #25). */
  ngOnDestroy(): void {
    this.destroyed = true;
    this.loadSub?.unsubscribe();
  }

  /** Khách sạn lúc mở hộp. */
  private readonly openedHotel = this.roleContext.currentDepartment;

  /** Đổi khách sạn giữa chừng ⇒ đóng hộp (lessons #25). Lõi đồng bộ danh mục hay làm mới tài khoản CÙNG khách sạn thì GIỮ hộp — không làm mất phần đang nhập. */
  protected override onContextChanged(change: ContextChange): void {
    if (change.kind === 'account' && !sameHotel(this.openedHotel, this.roleContext.currentDepartment)) this.close();
  }

  /** Tiêu đề «Khiếu nại [Id]». */
  get titleText(): string { return this.translate.instant('complaint.detail.title', { id: this.complaint?.id ?? this.data.id }); }

  /** Pill trạng thái / mức độ ở đầu thân (màu lớp g-badge). */
  pillOf(kind: 'status' | 'severity'): { text: string; icon: string; cls: string } | null {
    if (!this.complaint) return null;
    const map: Record<number, { textKey: string; icon: string; color: string }> = kind === 'status' ? COMPLAINT_STATUS_PILL : COMPLAINT_SEVERITY_PILL;
    const entry = map[kind === 'status' ? this.complaint.status : this.complaint.severity];
    if (!entry) return null;
    return { text: this.translate.instant(entry.textKey), icon: entry.icon, cls: entry.color === 'muted' ? '' : `g-badge--${entry.color}` };
  }

  /** Nút đầu hộp theo trạng thái + quyền (Lịch sử của lõi đứng đầu). Bước kế tiếp theo trạng thái là nút chính. */
  get headerActions(): HeaderAction[] {
    const d = this.complaint;
    const history = this.dialogHeaderActions;
    if (!d || this.loadState !== 'ready') return history;
    const can = detailActions(d);
    const rk = this.data.roleKey ?? {};
    const actions: HeaderAction[] = [...history];
    if (can.edit) actions.push({ icon: 'edit', label: this.translate.instant('complaint.act.edit'), role: rk['Edit'], out: true, click: () => this.openEdit() });
    if (can.assign) actions.push({ icon: 'person_add', label: this.translate.instant('complaint.act.assign'), role: rk['Start'], out: true, click: () => this.openAssign() });
    if (can.start) {
      actions.push({
        icon: 'play_arrow', label: this.translate.instant('complaint.act.start'), role: rk['Start'], out: true, primary: !can.startBlocked, disabled: can.startBlocked || this.starting, loading: this.starting,
        tooltip: can.startBlocked ? this.translate.instant('complaint.notAssignedHint') : '', click: () => void this.start(),
      });
    }
    if (can.resolve) actions.push({ icon: 'task_alt', label: this.translate.instant('complaint.act.resolve'), role: rk['Resolve'], out: true, primary: d.status === COMPLAINT_STATUS.InProgress, click: () => this.openClose('resolve') });
    if (can.reopen) actions.push({ icon: 'replay', label: this.translate.instant('complaint.act.reopen'), role: rk['Reopen'], out: true, primary: true, click: () => this.openClose('reopen') });
    return actions;
  }

  /** Nút trong khối Đền bù (F-13-02 M1) — cần quyền Compensate. */
  get compensation() { return this.complaint ? compensationButtons(this.complaint) : { post: false, postBlock: null, link: false, unlink: false }; }
  /** Nút trong khối Hoàn tiền (F-13-03 M1) — cần quyền Compensate. */
  get refund() { return this.complaint ? refundButtons(this.complaint) : { link: false, unlink: false }; }
  /** Người dùng giữ quyền Compensate. */
  get canCompensate(): boolean { return this.hasRole(this.data.roleKey?.['Compensate']); }

  /** Nạp (lại) chi tiết theo Id; bản đọc lại chỉ gộp khi cùng khách sạn + cùng khiếu nại (lessons #20, #25). */
  reload(): void {
    this.loadSub?.unsubscribe();
    if (!this.complaint) this.loadState = 'loading';
    const turn = this.roleContext.currentDepartment;
    this.loadSub = this.service.detail(this.data.id).subscribe({
      next: (res) => {
        if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment, false)) return;
        const outcome = this.responseAdapter.mutation(res);
        const dto = outcome.ok ? mergeReloaded(this.complaint, this.responseAdapter.payload<ComplaintDetailDTO>(res) ?? null) : null;
        if (!dto) {
          this.complaint = null;
          this.loadState = 'missing';
          this.errorMessage = outcome.message || this.translate.instant('complaint.detail.missing');
        } else {
          this.complaint = dto;
          this.fill(dto);
          this.loadState = 'ready';
        }
        this.cdr.markForCheck();
      },
      error: () => {
        if (this.destroyed) return;
        this.loadState = this.complaint ? 'ready' : 'error';
        this.cdr.markForCheck();
      },
    });
  }

  /** Dựng các khối ct-info (giá trị rỗng hiện «—»). */
  private fill(d: ComplaintDetailDTO): void {
    const t = (key: string, p?: Record<string, unknown>) => this.translate.instant(key, p);
    const dash = (v: unknown) => (v === null || v === undefined || v === '' ? '—' : v);
    this.complaintInfo = [
      { label: t('complaint.id'), value: d.id },
      { label: t('complaint.createdDate'), value: d.createdDate, cell: cellDateTime() },
      { label: t('complaint.complaintCategoryId'), value: d.complaintCategoryActive ? dash(d.complaintCategoryName) : `${dash(d.complaintCategoryName)} (${t('complaint.categoryInactive')})` },
      { label: t('complaint.severity'), value: d.severity, cell: cellPill(COMPLAINT_SEVERITY_PILL) },
      { label: t('complaint.status'), value: d.status, cell: cellPill(COMPLAINT_STATUS_PILL) },
      { label: t('complaint.createdUser'), value: dash(d.createdUserName) },
      { label: t('complaint.description'), value: dash(d.description), class: 'g-col-full' },
    ];
    const rooms = d.rooms.map((r) => `${r.roomCode ?? t('complaint.noRoom')} · ${t('complaint.roomStatus.' + roomStatusKey(r.status))}`).join(', ');
    this.reservationInfo = [
      // A-238 (K4-5): có quyền xem đơn ⇒ mã bấm mở được đơn; không thì chữ thường
      { label: t('complaint.bookingReference'), value: dash(d.bookingReference), ...(d.bookingReference && canOpenReservation(this.links) ? { click: () => this.openOrder(d.reservationId) } : {}) },
      { label: t('complaint.reservationStatus'), value: d.reservationStatus === null ? '—' : t('complaint.roomStatus.' + roomStatusKey(d.reservationStatus)) },
      { label: t('complaint.ordererFullName'), value: dash(d.ordererFullName) },
      { label: t('complaint.bookingName'), value: dash(d.bookingName) },
      { label: t('complaint.roomCode'), value: dash(d.roomCode) },
      { label: t('complaint.currentRoomCode'), value: dash(d.currentRoomCode) },
      { label: t('complaint.rooms'), value: rooms || '—', class: 'g-col-full' },
    ];
    this.handlingInfo = [
      { label: t('complaint.assignedUserId'), value: d.assignedUserId ? dash(d.assignedUserName) : t('complaint.unassigned') },
      { label: t('complaint.resolvedDate'), value: d.resolvedDate ?? '—', cell: d.resolvedDate ? cellDateTime() : undefined },
      { label: t('complaint.resolvedNote'), value: dash(d.resolvedNote), class: 'g-col-full' },
    ];
    this.compensationInfo = d.compensation ? this.transactionInfo(d.compensation, true, d.rooms) : [];
    this.refundInfo = d.refund ? this.transactionInfo(d.refund, false, d.rooms) : [];
  }

  /** Nơi mở lối tắt sang hộp đơn. */
  private get links(): PmsLinkHost { return { dialog: this.dialog, roleContext: this.roleContext, hasRole: (k) => this.hasRole(k) }; }

  /** Mở đơn của khiếu nại; đóng ⇒ đọc lại chi tiết (trạng thái đơn / phòng có thể đã đổi), giữ nội dung cũ. */
  private openOrder(reservationId: number): void {
    openReservation(this.links, reservationId, () => { if (!this.destroyed) this.reload(); });
  }

  /** Một giao dịch đã gắn: Dịch vụ · Số tiền (giá trị tuyệt đối, «Đã huỷ») · Folio và trang · Phòng liên quan · Ngày hệ thống · Người ghi · Lý do / Ghi chú. */
  private transactionInfo(x: ComplaintTransactionDTO, withRoom: boolean, rooms: readonly ComplaintRoomDTO[]): CtInfoOption[] {
    const t = (key: string, p?: Record<string, unknown>) => this.translate.instant(key, p);
    const amount = formatMoneyVi(Math.abs(x.amount), { maxDecimals: 0 }) + (x.isCancelled ? ` · ${t('complaint.cancelled')}` : '');
    const folioText = folioLabel(x, rooms);
    const folio = t(folioText.key, folioText.params);   // mã phòng, không Id phòng-đơn (review UX 2026-12-24 S1b)
    const rows: CtInfoOption[] = [
      { label: t('complaint.tx.service'), value: x.serviceName || '—' },
      { label: t('complaint.tx.amount'), value: amount, valueClass: x.isCancelled ? 'g-text--muted' : '' },
      { label: t('complaint.tx.folio'), value: folio },
    ];
    if (withRoom) rows.push({ label: t('complaint.tx.room'), value: x.useRoomCode ?? '—' });
    rows.push(
      { label: t('complaint.tx.dateSystem'), value: x.dateSystem, cell: cellDate() },
      { label: t('complaint.tx.createdUser'), value: x.createdUserName ?? '—' },
      { label: t(withRoom ? 'complaint.tx.reason' : 'complaint.tx.note'), value: x.note ?? '—', class: 'g-col-full' },
    );
    return rows;
  }

  /** Dòng `g-audit-line`: «Ghi lúc … bởi …; cập nhật lúc … bởi …». */
  get auditLine(): string {
    const d = this.complaint;
    if (!d) return '';
    const fmt = (v: string | null) => (v ? v.replace('T', ' ').slice(0, 16) : '—');
    const created = this.translate.instant('complaint.detail.audit.created', { at: fmt(d.createdDate), by: d.createdUserName ?? '—' });
    return d.updatedDate ? `${created}; ${this.translate.instant('complaint.detail.audit.updated', { at: fmt(d.updatedDate), by: d.updatedUserName ?? '—' })}` : created;
  }

  /** Dữ liệu chung truyền cho hộp ghi con (bản ĐÃ NẠP + cha nạp lại khi xong). */
  private childData(): Record<string, unknown> {
    return { complaint: this.complaint, modulePrefix: this.modulePrefix, moduleName: this.moduleName, roleKey: this.data.roleKey, onChanged: () => this.changed() };
  }

  /** Một lệnh ghi xong (ở hộp con / tại chỗ): nạp lại chi tiết + danh sách. */
  private changed(): void {
    this.reload();
    this.data.onChanged?.();
  }

  /** M1 Sửa (quyền Edit; hộp sửa nạp lại theo Id và chặn Lưu tới khi tải xong — lessons #27). */
  openEdit(): void {
    if (!this.complaint || !this.hasRole(this.data.roleKey?.['Edit'])) return;
    this.dialog.open(ComplaintEditComponent, { data: { ...this.childData(), mode: 'edit' }, autoFocus: false, panelClass: ['dialog-lg'], disableClose: true });
  }

  /** M10 Phân công (quyền Start). */
  openAssign(): void {
    if (!this.complaint || !this.hasRole(this.data.roleKey?.['Start'])) return;
    this.dialog.open(ComplaintAssignFormComponent, { data: this.childData(), autoFocus: false, panelClass: ['dialog-md'], disableClose: true });
  }

  /** M11 Đã xử lý xong (Resolve) / M12 Mở lại (Reopen). */
  openClose(mode: ComplaintCloseMode): void {
    if (!this.complaint || !this.hasRole(this.data.roleKey?.[mode === 'resolve' ? 'Resolve' : 'Reopen'])) return;
    this.dialog.open(ComplaintCloseFormComponent, { data: { ...this.childData(), mode }, autoFocus: false, panelClass: ['dialog-md'], disableClose: true });
  }

  /** M4 Ghi đền bù (Compensate) — hộp nạp ngữ cảnh riêng; nút khoá có chú thích khi chưa cấu hình dịch vụ / đơn hết phòng mở. */
  openCompensate(): void {
    if (!this.complaint || !this.canCompensate || this.compensation.postBlock) return;
    this.dialog.open(ComplaintCompensateFormComponent, { data: this.childData(), autoFocus: false, panelClass: ['dialog-lg'], disableClose: true });
  }

  /** M6 Gắn đền bù đã ghi / M13 Gắn hoàn tiền (Compensate). */
  openLink(kind: ComplaintLinkKind): void {
    if (!this.complaint || !this.canCompensate) return;
    this.dialog.open(ComplaintLinkFormComponent, { data: { ...this.childData(), kind }, autoFocus: false, panelClass: ['dialog-xl'], disableClose: true });
  }

  /**
   * K52 «Bắt đầu xử lý» ghi trực tiếp, không hộp (UI-13-03-3): mỗi lần bấm MỘT ý định (RequestId theo `start:<Id>`), mốc là bản đang hiện. Thành công / ERR-STATE ⇒ nạp lại;
   * từ chối khác (NOT_ASSIGNED…) ⇒ `g-note` nguyên văn máy chủ.
   */
  async start(): Promise<void> {
    const d = this.complaint;
    if (!d || this.starting || !this.hasRole(this.data.roleKey?.['Start']) || detailActions(d).startBlocked) return;
    this.startIntent ??= newComplaintIntent(this.roleContext.accountInfo?.id, this.roleContext.currentDepartment, `start:${d.id}`);
    this.starting = true;
    this.topNote = null;
    const turn = this.roleContext.currentDepartment;
    const draft = stateOf(d, '');
    try {
      const sent = await sendWithIntent(this.startIntent, fingerprintOf(draft), (requestId) => this.service.start({ ...draft, requestId }));
      if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment, !!this.dialog.getDialogById(UNSAVED_CHANGES_DIALOG_ID))) return;
      const kind = outcomeKind(sent.outcome.ok, sent.outcome.code, sent.outcome.field);
      const saved = this.responseAdapter.payload<ComplaintSaveResultDTO>(sent.res) ?? null;
      if (kind === 'ok' || (kind === 'dup' && dupAccepted(sent.attempt, saved?.complaintId === d.id && saved?.status === COMPLAINT_STATUS.InProgress))) {
        this.gSnack.success({ title: this.translate.instant('complaint.done.start') });
        this.changed();
        return;
      }
      this.topNote = { tone: kind === 'state' || kind === 'busy' || kind === 'dup' ? 'warn' : 'error', text: kind === 'dup' ? this.translate.instant('complaint.dupWarn') : sent.outcome.message || this.translate.instant('complaint.saveFailed') };
      if (kind === 'state' || kind === 'dup') this.changed();
    } catch {
      if (!this.destroyed) this.topNote = { tone: 'warn', text: this.translate.instant('complaint.lost') };
    } finally {
      this.starting = false;
      this.cdr.markForCheck();
    }
  }

  /**
   * M8 / M14 Gỡ gắn đền bù / hoàn tiền — `confirmWithNote` của lõi (ghi chú BẮT BUỘC ≤ 500 = Lý do gỡ gắn; API chạy trong hộp, lỗi giữ hộp + lý do). Lệnh gửi theo ý định (`unlink-<loại>:<Id>`);
   * ERR-DUP không đúng lần đang làm ⇒ đổi thành lỗi để hộp GIỮ và báo kiểm lại; ERR-STATE ⇒ chi tiết nạp lại.
   */
  unlink(kind: ComplaintLinkKind): void {
    const d = this.complaint;
    if (!d || !this.canCompensate) return;
    const tx = kind === 'compensation' ? d.compensation : d.refund;
    const t = (key: string, p?: Record<string, unknown>) => this.translate.instant(key, p);
    const intent = (this.unlinkIntents[kind] ??= newComplaintIntent(this.roleContext.accountInfo?.id, this.roleContext.currentDepartment, `unlink-${kind}:${d.id}`));
    const turn = this.roleContext.currentDepartment;
    const call = (note?: string): Observable<unknown> => defer(() => {
      const draft = buildUnlinkPayload(d, kind, note ?? null, '');
      return from(sendWithIntent(intent, fingerprintOf(draft), (requestId) => (kind === 'compensation' ? this.service.unlinkCompensation({ ...draft, requestId }) : this.service.unlinkRefund({ ...draft, requestId }))));
    }).pipe(map((sent) => {
      if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment, false)) return { status: false, message: '' };
      const kindOf = outcomeKind(sent.outcome.ok, sent.outcome.code, sent.outcome.field);
      const saved = this.responseAdapter.payload<ComplaintSaveResultDTO>(sent.res) ?? null;
      const cleared = kind === 'compensation' ? saved?.transactionId == null : saved?.refundTransactionId == null;
      if (kindOf === 'dup' && !dupAccepted(sent.attempt, saved?.complaintId === d.id && cleared)) {
        this.changed();
        return { status: false, message: t('complaint.dupWarn') };
      }
      if (kindOf === 'state') this.changed();
      return sent.res;
    }));
    this.confirmWithNote(
      {
        title: t(`complaint.unlink.${kind}.title`, { id: d.id }), message: t(`complaint.unlink.${kind}.message`), noteRequired: true, showNote: true,
        noteLabel: t('complaint.unlink.reason'), cancelLabel: t('complaint.close'), confirmLabel: t('complaint.unlink.ok'), confirmColor: 'warn',
        facts: [
          { label: t('complaint.unlink.complaint'), value: d.id },
          { label: t('complaint.unlink.transaction'), value: tx?.id ?? (kind === 'compensation' ? d.transactionId : d.refundTransactionId) ?? '—' },
          { label: t('complaint.tx.amount'), value: tx ? formatMoneyVi(Math.abs(tx.amount), { maxDecimals: 0 }) : '—' },
          { label: t('complaint.status'), value: tx?.isCancelled ? t('complaint.cancelled') : '—' },
        ],
      },
      call,
      { onSuccess: () => { this.gSnack.success({ title: t(`complaint.done.unlink.${kind}`) }); this.changed(); } },
    );
  }
}
