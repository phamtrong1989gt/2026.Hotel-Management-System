// edit/complaint-edit.component.ts — M1 «Ghi khiếu nại / Sửa khiếu nại» (screens.yaml ComplaintForm, form-dialog DUAL, dialog-lg; F-13-01 M1) + M2 «Cảnh báo trùng» (ComplaintDuplicateConfirm, confirm dialog-md tông warn).
// Bố cục theo bản mẫu dev chốt 2026-12-11 (parts/complaint-form-body): ô «Phòng / đơn» tìm ở máy chủ (ReservationOptions — chưa gõ thì liệt kê đơn đang ở, tối đa 20) · dải tóm tắt đơn đã chọn (GetReservation) ·
// Loại (chỉ loại đang Sử dụng; Sửa giữ loại hiện tại) | Mức độ (ô chọn, không chọn sẵn) · Mô tả (≤ 2000, dòng nhắc «Không nhập số giấy tờ của khách») · Phòng liên quan (mục đầu «Khiếu nại chung của đơn»).
// Sửa: nạp lại GetById và CHẶN Lưu tới khi tải xong (lessons #27); ô đơn khoá khi đã gắn đền bù / hoàn tiền. Lệnh ghi theo ý định (lessons #22): COMPLAINT_DUPLICATE ⇒ M2 «Vẫn ghi» gửi lại CÙNG RequestId
// kèm ConfirmDuplicate. Ghi xong ⇒ mở chi tiết (UI-13-01-3). Chống nháy: khung xương trễ, cao bằng từng hàng của hộp (shared/stable-load.util).
import { ChangeDetectionStrategy, Component, DestroyRef, Inject, Injector, OnInit, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { AbstractControl, ValidationErrors } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { Subscription, distinctUntilChanged } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import type { HeaderAction } from '@ui/table/g-header/g-header.component';
import { requiredWithMessage } from '@core/utils/field-validators.util';
import type { RequestIntent } from '../../../shared/request-intent.util';
import { LoadGate } from '../../../shared/stable-load.util';
import { COMPLAINT_SEVERITY_KEYS, COMPLAINT_STATUS, COMPLAINT_TEXT_MAX, ComplaintCategoryOptionDTO, ComplaintDetailDTO, ComplaintReservationDTO, ComplaintSaveResultDTO } from '../complaint.model';
import { ComplaintService } from '../complaint.service';
import { ComplaintWriteBase, ComplaintWriteData } from '../complaint.write-base';
import { buildCreatePayload, buildEditPayload, idOrNull, mergeReloaded, reservationLocked, roomStatusKey, statusKey, textIssue } from '../complaint.util';
import { ComplaintFormBodyComponent, ComplaintStaySummary } from '../parts/complaint-form-body.component';

export type ComplaintEditMode = 'create' | 'edit';

export interface ComplaintEditData extends Omit<ComplaintWriteData, 'complaint'> {
  mode: ComplaintEditMode;
  complaint: ComplaintDetailDTO | null;
  /** Ghi xong (K51): danh sách mở chi tiết khiếu nại vừa ghi. */
  onCreated?: (id: number) => void;
  /** Thêm mở từ màn khác (lối tắt, A-238): đơn và phòng-đơn chọn sẵn. */
  preset?: { reservationId: number; reservationRoomId?: number | null };
  dto?: { id: number };
}

/** Mục «Khiếu nại chung của đơn» ở ô Phòng liên quan (lệnh gửi null). */
const GENERAL_ROOM = 0;

@Component({
  selector: 'app-complaint-edit',
  templateUrl: './complaint-edit.component.html',
  imports: [SharedModule, GErrorStateComponent, GSkeletonComponent, ComplaintFormBodyComponent],
  providers: [ComplaintService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class ComplaintEditComponent extends ComplaintWriteBase implements OnInit {
  /** Cờ nạp có trễ — chống nháy: khung xương chỉ hiện khi chờ lâu, đã hiện thì giữ đủ lâu (shared/stable-load.util). */
  readonly loadGate = new LoadGate(() => this.cdr.markForCheck());
  private _loadState: 'loading' | 'ready' | 'failed' = 'loading';
  /** Đọc trạng thái nạp của hộp. */
  get loadState(): 'loading' | 'ready' | 'failed' { return this._loadState; }
  /** Đổi trạng thái nạp và bật / tắt cờ khung xương có trễ theo đó. */
  set loadState(value: 'loading' | 'ready' | 'failed') { this._loadState = value; this.loadGate.set(value === 'loading'); }
  /** Bản ĐÃ NẠP bằng GetById (Sửa) — mốc so-sánh-rồi-ghi; null khi Thêm. */
  loaded: ComplaintDetailDTO | null = null;
  reservation: ComplaintReservationDTO | null = null;
  /** Dải tóm tắt đơn đã chọn (luôn đủ bốn ô; chưa có đơn thì «—»). */
  summary: ComplaintStaySummary[] = [];
  roomOptions: { id: number; name: string }[] = [];
  categoryOptions: { id: number; name: string }[] = [];
  severityOptions: { id: number; name: string }[] = [];
  /** Chưa có loại khiếu nại đang Sử dụng (R-13-01-8) ⇒ Lưu khoá. */
  noActiveCategory = false;
  private readonly intent: RequestIntent;
  private readonly destroyRef = inject(DestroyRef);
  private reservationSub?: Subscription;
  private categories: ComplaintCategoryOptionDTO[] = [];

  /** Dựng form năm ô và bộ giữ mã RequestIntent (`create` / `edit:<Id>`). */
  constructor(
    dialogRef: MatDialogRef<ComplaintEditComponent>,
    @Inject(MAT_DIALOG_DATA) public override data: ComplaintEditData,
    injector: Injector,
  ) {
    super(injector, dialogRef);
    if (data.mode === 'edit' && data.complaint) data.dto = { id: data.complaint.id };
    this.intent = this.newIntent(data.mode === 'edit' && data.complaint ? `edit:${data.complaint.id}` : 'create');
    this.form = this.fb.group({
      reservationId: [null, [requiredWithMessage('complaint.err.reservationRequired')]],
      reservationRoomId: [GENERAL_ROOM],
      complaintCategoryId: [null, [requiredWithMessage('complaint.err.categoryRequired')]],
      severity: [null, [requiredWithMessage('complaint.err.severityRequired')]],
      description: ['', [requiredWithMessage('complaint.err.descriptionRequired'), (c: AbstractControl) => this.descriptionLengthRule(c)]],
    });
  }

  /** Gắn nhãn, nạp danh mục (+ bản ghi khi Sửa), theo dõi ô «Phòng / đơn». */
  ngOnInit(): void {
    this.initFormWithDto();
    for (const name of ['reservationRoomId', 'complaintCategoryId', 'severity', 'description']) {
      const options = this.controlOptions?.[name];
      if (options) options.label = `complaint.form.${name}`;
    }
    const reservationOption = this.controlOptions?.['reservationId'];
    if (reservationOption) reservationOption.label = 'complaint.form.roomOrReservation';
    this.severityOptions = Object.keys(COMPLAINT_SEVERITY_KEYS).map((k) => ({ id: Number(k), name: this.translate.instant(`complaint.severityName.${COMPLAINT_SEVERITY_KEYS[Number(k)]}`) }));
    this.summary = this.summaryOf(null);
    this.roomOptions = [{ id: GENERAL_ROOM, name: this.translate.instant('complaint.form.generalRoom') }];
    this.form.get('reservationId')!.valueChanges.pipe(distinctUntilChanged(), takeUntilDestroyed(this.destroyRef)).subscribe((v) => this.onReservationChanged(idOrNull(v)));
    this.destroyRef.onDestroy(() => this.loadGate.dispose());
    this.load();
  }

  /** Ghi (Thêm) hay Sửa. */
  get isEdit(): boolean { return this.data.mode === 'edit'; }

  /** Tiêu đề «Ghi khiếu nại» / «Sửa khiếu nại [Id]». */
  get titleText(): string { return this.isEdit ? this.translate.instant('complaint.edit.titleEdit', { id: this.data.complaint?.id ?? '' }) : this.translate.instant('complaint.edit.titleCreate'); }

  /** Nhãn trạng thái chỉ đọc cạnh tiêu đề khi Sửa. */
  get statusLabel(): string { return this.translate.instant(`complaint.statusName.${statusKey(this.loaded?.status ?? this.data.complaint?.status ?? COMPLAINT_STATUS.Open)}`); }

  /** Đường dẫn của ô «Phòng / đơn». */
  get reservationApiUrl(): string { return this.service.reservationOptionsUrl; }

  /** Chữ của đơn đang chọn khi danh sách gợi ý chưa có nó (hộp Sửa mà đơn không còn đang ở): nhãn đầy đủ khi đã đọc xong đơn, trước đó là mã đặt phòng của bản đã nạp. */
  get reservationLabel(): string | null {
    const id = idOrNull(this.form.get('reservationId')!.value);
    if (this.reservation && this.reservation.id === id) return this.reservation.label;
    return this.loaded && this.loaded.reservationId === id ? this.loaded.bookingReference : null;
  }

  /** Nút «Lịch sử» của lõi ở đầu hộp khi Sửa (UI-13-01-2). */
  get headerActions(): HeaderAction[] { return this.isEdit ? this.dialogHeaderActions : []; }

  /** Ô Đơn khoá khi Sửa mà khiếu nại đã gắn đền bù / hoàn tiền (R-13-01-18). */
  get reservationLocked(): boolean { return this.isEdit && reservationLocked(this.loaded); }

  /** Số ký tự mô tả đã nhập (đếm trên 2000). */
  get descriptionLength(): number { return String(this.form.get('description')?.value ?? '').trim().length; }

  /** Mã quyền của nút Lưu ở chân hộp (Thêm: Create · Sửa: Edit). */
  get saveRole(): string { return this.data.roleKey?.[this.isEdit ? 'Edit' : 'Create'] ?? ''; }

  /** Không có gì để lưu (nạp lỗi, hoặc chưa có loại khiếu nại đang dùng — R-13-01-8) ⇒ chân hộp chỉ còn «Đóng». */
  get saveUnavailable(): boolean { return this.loadState === 'failed' || this.noActiveCategory; }

  /** Nút Lưu của chân hộp lõi: ghi, báo và đóng hộp do `save()` lo (RequestIntent, cảnh báo trùng) ⇒ trả null để chân hộp không làm thêm gì. */
  readonly saveFromFooter = async (): Promise<null> => { await this.save(); return null; };

  /** Chân hộp lõi gọi trước khi nhảy tới ô lỗi đầu: vẽ lại để ô «Phòng / đơn» (select-api) hiện lỗi. */
  beforeFocusInvalid(): void { this.cdr.detectChanges(); }

  /** Đủ điều kiện bấm Lưu theo NGHIỆP VỤ: đã tải xong (Sửa: GetById thành công — lessons #27), có loại đang Sử dụng, không đang xử lý. Ô còn lỗi KHÔNG khoá nút: bấm ⇒ `save()` hiện mọi lỗi dưới ô + nhảy tới ô lỗi đầu. */
  get canSave(): boolean {
    return this.loadState === 'ready' && (!this.isEdit || this.loaded !== null) && !this.noActiveCategory && !this.busy && !this.confirming;
  }

  /** Nạp danh mục loại và — khi Sửa — bản ghi mới nhất theo Id; lỗi ⇒ «Thử lại», Lưu khoá. */
  load(): void {
    this.loadState = 'loading';
    const turn = this.turn;
    this.service.categoryOptions().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (res) => {
        if (this.readStopped(turn)) return;
        if (!this.responseAdapter.mutation(res).ok) { this.loadState = 'failed'; this.cdr.markForCheck(); return; }
        this.categories = this.responseAdapter.payload<ComplaintCategoryOptionDTO[]>(res) ?? [];
        this.noActiveCategory = !this.categories.some((c) => c.status);
        if (this.isEdit) this.loadComplaint(turn); else this.ready();
      },
      error: () => { this.loadState = 'failed'; this.cdr.markForCheck(); },
    });
  }

  /** Sửa: GetById (bản mới nhất, cùng khách sạn — lessons #25) rồi đổ form; Resolved ⇒ không sửa được. */
  private loadComplaint(turn: unknown): void {
    this.service.detail(this.data.complaint!.id).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (res) => {
        if (this.readStopped(turn)) return;
        const outcome = this.responseAdapter.mutation(res);
        const dto = outcome.ok ? mergeReloaded(this.data.complaint, this.responseAdapter.payload<ComplaintDetailDTO>(res) ?? null) : null;
        if (!dto || dto.status === COMPLAINT_STATUS.Resolved) {
          this.loadState = 'failed';
          this.topNote = { tone: 'error', text: dto ? this.translate.instant('complaint.edit.resolved') : outcome.message || this.translate.instant('complaint.detail.missing') };
          this.cdr.markForCheck();
          return;
        }
        this.loaded = dto;
        this.form.patchValue({
          reservationId: dto.reservationId, reservationRoomId: dto.reservationRoomId ?? GENERAL_ROOM, complaintCategoryId: dto.complaintCategoryId, severity: dto.severity, description: dto.description,
        }, { emitEvent: false });
        if (this.reservationLocked) this.form.get('reservationId')!.disable({ emitEvent: false });
        this.onReservationChanged(dto.reservationId, dto.reservationRoomId);
        this.ready();
      },
      error: () => { this.loadState = 'failed'; this.cdr.markForCheck(); },
    });
  }

  /** Dựng danh sách loại (đang Sử dụng; Sửa thêm loại hiện tại kể cả đã Ngừng) rồi mở form. */
  private ready(): void {
    const current = this.loaded?.complaintCategoryId ?? null;
    this.categoryOptions = this.categories
      .filter((c) => c.status || c.id === current)
      .map((c) => ({ id: c.id, name: c.status ? c.name : `${c.name} (${this.translate.instant('complaint.categoryInactive')})` }));
    this.loadState = 'ready';
    this.applyPreset();
    this.cdr.markForCheck();
  }

  /** Lối tắt từ màn khác: chọn sẵn đơn + phòng như người dùng vừa chọn (form không tính là đã sửa). Sửa bản ghi ⇒ bỏ qua. */
  private applyPreset(): void {
    const preset = this.data.preset;
    if (this.isEdit || !preset || idOrNull(this.form.get('reservationId')!.value) !== null) return;
    const room = preset.reservationRoomId ?? null;
    this.form.patchValue({ reservationId: preset.reservationId, reservationRoomId: room ?? GENERAL_ROOM }, { emitEvent: false });
    this.onReservationChanged(preset.reservationId, room);
  }

  /** Chọn đơn ⇒ GetReservation: dải tóm tắt + phòng-đơn; Phòng liên quan về «chung» trừ khi đang giữ phòng-đơn của bản Sửa. */
  private onReservationChanged(id: number | null, keepRoom: number | null = null): void {
    this.reservationSub?.unsubscribe();
    this.reservation = null;
    this.summary = this.summaryOf(null);
    this.roomOptions = [{ id: GENERAL_ROOM, name: this.translate.instant('complaint.form.generalRoom') }];
    if (keepRoom === null) this.form.get('reservationRoomId')!.setValue(GENERAL_ROOM, { emitEvent: false });
    if (id === null) { this.cdr.markForCheck(); return; }
    const turn = this.turn;
    this.reservationSub = this.service.reservation(id).subscribe({
      next: (res) => {
        if (this.readStopped(turn)) return;
        const outcome = this.responseAdapter.mutation(res);
        const r = outcome.ok ? this.responseAdapter.payload<ComplaintReservationDTO>(res) ?? null : null;
        if (!r) {
          this.topNote = { tone: 'error', text: outcome.message || this.translate.instant('complaint.err.reservationNotFound') };
        } else {
          this.reservation = r;
          this.summary = this.summaryOf(r);
          this.roomOptions = [
            { id: GENERAL_ROOM, name: this.translate.instant('complaint.form.generalRoom') },
            ...r.rooms.map((x) => ({ id: x.reservationRoomId, name: `${x.roomCode ?? this.translate.instant('complaint.noRoom')} · ${this.translate.instant('complaint.roomStatus.' + roomStatusKey(x.status))}` })),
          ];
        }
        this.cdr.markForCheck();
      },
    });
  }

  /** Bốn ô của dải tóm tắt: Người đặt · Tên đặt phòng · Trạng thái đơn · Phòng (chưa có đơn ⇒ «—», dải không đổi chiều cao). */
  private summaryOf(r: ComplaintReservationDTO | null): ComplaintStaySummary[] {
    const dash = '—';
    return [
      { label: 'complaint.ordererFullName', value: r?.ordererFullName || dash },
      { label: 'complaint.bookingName', value: r?.bookingName || dash },
      { label: 'complaint.reservationStatus', value: r ? this.translate.instant('complaint.roomStatus.' + roomStatusKey(r.status)) : dash },
      { label: 'complaint.form.stayRooms', value: r?.rooms.map((x) => x.roomCode ?? this.translate.instant('complaint.noRoom')).join(', ') || dash },
    ];
  }

  /** Mô tả: ≤ 2000 ký tự sau cắt (trống do `requiredWithMessage` báo) — câu khớp máy chủ. */
  private descriptionLengthRule(control: AbstractControl): ValidationErrors | null {
    return textIssue(control.value, false, COMPLAINT_TEXT_MAX) === 'tooLong' ? { descriptionTooLong: { messageKey: 'complaint.err.descriptionTooLong' } } : null;
  }

  /** Lưu: dựng lệnh ĐỦ trường (lessons #13) từ bản đã nạp; cảnh báo trùng ⇒ M2; thành công ⇒ Thêm mở chi tiết vừa ghi, Sửa đóng + cha nạp lại. */
  async save(confirmDuplicate = false): Promise<void> {
    if (!confirmDuplicate && !this.canSave) return;
    const raw = this.form.getRawValue() as Record<string, unknown>;
    const loaded = this.loaded;
    const draft = this.isEdit && loaded ? buildEditPayload(loaded, raw, '') : buildCreatePayload(raw, confirmDuplicate, '');
    const call = (requestId: string) => (this.isEdit ? this.service.editComplaint({ ...(draft as ReturnType<typeof buildEditPayload>), requestId }) : this.service.createComplaint({ ...(draft as ReturnType<typeof buildCreatePayload>), requestId }));
    const matches = (saved: ComplaintSaveResultDTO | null) => (this.isEdit ? saved?.complaintId === loaded?.id : (saved?.complaintId ?? 0) > 0);
    const result = await this.submitCommand(this.intent, draft, call, matches);
    if (result.kind === 'stopped') return;
    if (result.kind === 'duplicateWarning' && !this.isEdit) { await this.askDuplicate(result.message, result.saved?.duplicateComplaintId ?? null); return; }
    if (!result.done) return;
    if (this.isEdit) { this.finish('complaint.done.edit', result.saved); return; }
    this.gSnack.success({ title: this.translate.instant('complaint.done.create', { id: result.saved?.complaintId ?? '' }) });
    this.close(result.saved);
    this.data.onCreated?.(result.saved?.complaintId ?? 0);
  }

  /** M2 «Đã có khiếu nại cùng loại» (UI-13-01-4): «Vẫn ghi» gửi lại CÙNG RequestId kèm ConfirmDuplicate; «Đóng cảnh báo» về M1 giữ nguyên dữ liệu. */
  private async askDuplicate(message: string, duplicateId: number | null): Promise<void> {
    const turn = this.turn;
    const ok = await this.askConfirm({
      title: this.translate.instant('complaint.duplicate.title'),
      message: `${message || this.translate.instant('complaint.duplicate.message', { id: duplicateId ?? '' })}\n${this.translate.instant('complaint.duplicate.hint')}`,
      icon: 'warning', variant: 'warn', okLabel: this.translate.instant('complaint.duplicate.ok'), cancelLabel: this.translate.instant('complaint.duplicate.dismiss'),
    });
    if (!ok || this.afterAwaitStopped(turn)) return;
    await this.save(true);
  }
}
