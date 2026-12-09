// edit/complaint-edit.component.ts — M1 «Ghi khiếu nại / Sửa khiếu nại» (screens.yaml ComplaintForm, form-dialog DUAL, dialog-lg; F-13-01 M1) + M2 «Cảnh báo trùng» (ComplaintDuplicateConfirm, confirm dialog-md tông warn).
// Nhóm «Đơn đặt phòng»: ô tìm đơn (gõ từ 2 ký tự ⇒ SearchReservations, tối đa 20 gợi ý + dòng nhắc khi còn nữa) + ô chọn đơn + dải ct-info của đơn đã chọn (GetReservation) + Phòng liên quan (mục đầu «Khiếu nại chung của đơn»).
// Nhóm «Nội dung khiếu nại»: Loại (chỉ loại đang Sử dụng; Sửa giữ loại hiện tại) · Mức độ (không chọn sẵn) · Mô tả (≤ 2000, dòng nhắc «Không nhập số giấy tờ của khách»). Sửa: nạp lại GetById và CHẶN Lưu tới khi tải xong
// (lessons #27); ô Đơn khoá khi đã gắn đền bù / hoàn tiền. Lệnh ghi theo ý định (lessons #22): COMPLAINT_DUPLICATE ⇒ M2 «Vẫn ghi» gửi lại CÙNG RequestId kèm ConfirmDuplicate. Ghi xong ⇒ mở chi tiết (UI-13-01-3).
// GAP: ct-select-for-api gửi `key` và đọc danh sách, SearchReservations nhận `Keyword` và trả {items, hasMore} ⇒ ô tìm + ô chọn riêng (ui-debt UI-13-01-1).
import { ChangeDetectionStrategy, Component, DestroyRef, Inject, Injector, OnInit, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { AbstractControl, ValidationErrors } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { Subscription, debounceTime, distinctUntilChanged } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import type { CtInfoOption } from '@ui/forms/ct-info/ct-info.model';
import type { HeaderAction } from '@ui/table/g-header/g-header.component';
import type { RequestIntent } from '../../../shared/request-intent.util';
import {
  COMPLAINT_SEARCH_MIN, COMPLAINT_SEVERITY_KEYS, COMPLAINT_STATUS, COMPLAINT_TEXT_MAX, ComplaintCategoryOptionDTO, ComplaintDetailDTO, ComplaintReservationDTO, ComplaintReservationOptionDTO,
  ComplaintReservationSearchDTO, ComplaintSaveResultDTO,
} from '../complaint.model';
import { ComplaintService } from '../complaint.service';
import { ComplaintWriteBase, ComplaintWriteData } from '../complaint.write-base';
import { buildCreatePayload, buildEditPayload, idOrNull, mergeReloaded, reservationLocked, roomStatusKey, statusKey, textIssue } from '../complaint.util';

export type ComplaintEditMode = 'create' | 'edit';

export interface ComplaintEditData extends Omit<ComplaintWriteData, 'complaint'> {
  mode: ComplaintEditMode;
  complaint: ComplaintDetailDTO | null;
  /** Ghi xong (K51): danh sách mở chi tiết khiếu nại vừa ghi. */
  onCreated?: (id: number) => void;
  dto?: { id: number };
}

/** Mục «Khiếu nại chung của đơn» ở ô Phòng liên quan (lệnh gửi null). */
const GENERAL_ROOM = 0;

@Component({
  selector: 'app-complaint-edit',
  templateUrl: './complaint-edit.component.html',
  imports: [SharedModule, GErrorStateComponent, GSkeletonComponent],
  providers: [ComplaintService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class ComplaintEditComponent extends ComplaintWriteBase implements OnInit {
  loadState: 'loading' | 'ready' | 'failed' = 'loading';
  /** Bản ĐÃ NẠP bằng GetById (Sửa) — mốc so-sánh-rồi-ghi; null khi Thêm. */
  loaded: ComplaintDetailDTO | null = null;
  reservation: ComplaintReservationDTO | null = null;
  reservationInfo: CtInfoOption[] = [];
  reservationOptions: { id: number; name: string }[] = [];
  roomOptions: { id: number; name: string }[] = [];
  categoryOptions: { id: number; name: string }[] = [];
  severityOptions: { id: number; name: string }[] = [];
  /** Kết quả ô tìm đơn: «không có» / «còn nhiều hơn 20». */
  searchNote: 'none' | 'more' | null = null;
  searching = false;
  /** Chưa có loại khiếu nại đang Sử dụng (R-13-01-8) ⇒ Lưu khoá. */
  noActiveCategory = false;
  private readonly intent: RequestIntent;
  private readonly destroyRef = inject(DestroyRef);
  private searchSub?: Subscription;
  private reservationSub?: Subscription;
  private categories: ComplaintCategoryOptionDTO[] = [];

  /** Dựng form năm ô + ô tìm đơn (không gửi) và bộ giữ mã RequestIntent (`create` / `edit:<Id>`). */
  constructor(
    dialogRef: MatDialogRef<ComplaintEditComponent>,
    @Inject(MAT_DIALOG_DATA) public override data: ComplaintEditData,
    injector: Injector,
  ) {
    super(injector, dialogRef);
    if (data.mode === 'edit' && data.complaint) data.dto = { id: data.complaint.id };
    this.intent = this.newIntent(data.mode === 'edit' && data.complaint ? `edit:${data.complaint.id}` : 'create');
    this.form = this.fb.group({
      reservationKeyword: [''],
      reservationId: [null, [(c: AbstractControl) => (idOrNull(c.value) === null ? { reservationRequired: { messageKey: 'complaint.err.reservationRequired' } } : null)]],
      reservationRoomId: [GENERAL_ROOM],
      complaintCategoryId: [null, [(c: AbstractControl) => (idOrNull(c.value) === null ? { categoryRequired: { messageKey: 'complaint.err.categoryRequired' } } : null)]],
      severity: [null, [(c: AbstractControl) => (c.value === null || c.value === undefined || c.value === '' ? { severityRequired: { messageKey: 'complaint.err.severityInvalid' } } : null)]],
      description: ['', [(c: AbstractControl) => this.descriptionRule(c)]],
    });
  }

  /** Gắn nhãn, nạp danh mục (+ bản ghi khi Sửa), theo dõi ô tìm đơn và ô chọn đơn. */
  ngOnInit(): void {
    this.initFormWithDto();
    for (const name of ['reservationKeyword', 'reservationId', 'reservationRoomId', 'complaintCategoryId', 'severity', 'description']) {
      const options = this.controlOptions?.[name];
      if (options) options.label = `complaint.form.${name}`;
    }
    this.severityOptions = Object.keys(COMPLAINT_SEVERITY_KEYS).map((k) => ({ id: Number(k), name: this.translate.instant(`complaint.severityName.${COMPLAINT_SEVERITY_KEYS[Number(k)]}`) }));
    this.form.get('reservationKeyword')!.valueChanges.pipe(debounceTime(300), distinctUntilChanged(), takeUntilDestroyed(this.destroyRef)).subscribe((v) => this.searchReservations(v));
    this.form.get('reservationId')!.valueChanges.pipe(distinctUntilChanged(), takeUntilDestroyed(this.destroyRef)).subscribe((v) => this.onReservationChanged(idOrNull(v)));
    this.load();
  }

  /** Ghi (Thêm) hay Sửa. */
  get isEdit(): boolean { return this.data.mode === 'edit'; }

  /** Tiêu đề «Ghi khiếu nại» / «Sửa khiếu nại [Id]». */
  get titleText(): string { return this.isEdit ? this.translate.instant('complaint.edit.titleEdit', { id: this.data.complaint?.id ?? '' }) : this.translate.instant('complaint.edit.titleCreate'); }

  /** Nhãn trạng thái chỉ đọc ở đầu hộp (Thêm: «Mới ghi nhận»). */
  get statusLabel(): string { return this.translate.instant(`complaint.statusName.${statusKey(this.loaded?.status ?? COMPLAINT_STATUS.Open)}`); }

  /** Nút «Lịch sử» của lõi ở đầu hộp khi Sửa (UI-13-01-2). */
  get headerActions(): HeaderAction[] { return this.isEdit ? this.dialogHeaderActions : []; }

  /** Ô Đơn khoá khi Sửa mà khiếu nại đã gắn đền bù / hoàn tiền (R-13-01-18). */
  get reservationLocked(): boolean { return this.isEdit && reservationLocked(this.loaded); }

  /** Số ký tự mô tả đã nhập (đếm trên 2000). */
  get descriptionLength(): number { return String(this.form.get('description')?.value ?? '').trim().length; }

  /** Đủ điều kiện bấm Lưu: đã tải xong (Sửa: GetById thành công — lessons #27), có loại đang Sử dụng, form hợp lệ, không đang xử lý. */
  get canSave(): boolean {
    return this.loadState === 'ready' && (!this.isEdit || this.loaded !== null) && !this.noActiveCategory && this.form.valid && !this.busy && !this.confirming;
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
        const dto = outcome.ok ? mergeReloaded(this.data.complaint, this.responseAdapter.payload<ComplaintDetailDTO>(res) ?? null, this.roleContext.currentDepartment) : null;
        if (!dto || dto.status === COMPLAINT_STATUS.Resolved) {
          this.loadState = 'failed';
          this.topNote = { tone: 'error', text: dto ? this.translate.instant('complaint.edit.resolved') : outcome.message || this.translate.instant('complaint.detail.missing') };
          this.cdr.markForCheck();
          return;
        }
        this.loaded = dto;
        this.reservationOptions = [{ id: dto.reservationId, name: dto.bookingReference ?? `#${dto.reservationId}` }];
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
    this.cdr.markForCheck();
  }

  /** Ô tìm đơn: < 2 ký tự không gọi (R-13-01-5); tối đa 20 gợi ý «Mã · Tên đặt phòng · Người đặt · Trạng thái»; giữ đơn đang chọn trong danh sách. */
  private searchReservations(raw: unknown): void {
    const keyword = String(raw ?? '').trim();
    this.searchSub?.unsubscribe();
    if (keyword.length < COMPLAINT_SEARCH_MIN) { this.searchNote = null; return; }
    this.searching = true;
    const turn = this.turn;
    this.searchSub = this.service.searchReservations(keyword).subscribe({
      next: (res) => {
        if (this.readStopped(turn)) return;
        const dto = this.responseAdapter.payload<ComplaintReservationSearchDTO>(res);
        const items = dto?.items ?? [];
        const selected = idOrNull(this.form.get('reservationId')!.value);
        const keep = this.reservationOptions.filter((o) => o.id === selected && !items.some((i) => i.id === selected));
        this.reservationOptions = [...keep, ...items.map((o) => ({ id: o.id, name: this.optionLabel(o) }))];
        this.searchNote = items.length === 0 ? 'none' : dto?.hasMore ? 'more' : null;
        this.searching = false;
        this.cdr.markForCheck();
      },
      error: () => { this.searching = false; this.cdr.markForCheck(); },
    });
  }

  /** Nhãn một gợi ý đơn. */
  private optionLabel(o: ComplaintReservationOptionDTO): string {
    return [o.bookingReference, o.bookingName, o.ordererFullName, this.translate.instant('complaint.roomStatus.' + roomStatusKey(o.status))].filter((x) => !!x).join(' · ');
  }

  /** Chọn đơn ⇒ GetReservation: dải chỉ đọc + phòng-đơn; Phòng liên quan về «chung» trừ khi đang giữ phòng-đơn của bản Sửa. */
  private onReservationChanged(id: number | null, keepRoom: number | null = null): void {
    this.reservationSub?.unsubscribe();
    this.reservation = null;
    this.reservationInfo = [];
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
          const t = (key: string) => this.translate.instant(key);
          this.reservation = r;
          this.reservationInfo = [
            { label: t('complaint.bookingReference'), value: r.bookingReference },
            { label: t('complaint.reservationStatus'), value: t('complaint.roomStatus.' + roomStatusKey(r.status)) },
            { label: t('complaint.ordererFullName'), value: r.ordererFullName || '—' },
            { label: t('complaint.bookingName'), value: r.bookingName || '—' },
          ];
          this.roomOptions = [
            { id: GENERAL_ROOM, name: t('complaint.form.generalRoom') },
            ...r.rooms.map((x) => ({ id: x.reservationRoomId, name: `${x.roomCode ?? t('complaint.noRoom')} · ${t('complaint.roomStatus.' + roomStatusKey(x.status))}` })),
          ];
        }
        this.cdr.markForCheck();
      },
    });
  }

  /** Mô tả: bắt buộc (sau cắt) và ≤ 2000 ký tự — câu khớp máy chủ. */
  private descriptionRule(control: AbstractControl): ValidationErrors | null {
    const issue = textIssue(control.value, true, COMPLAINT_TEXT_MAX);
    if (issue === 'required') return { descriptionRequired: { messageKey: 'complaint.err.descriptionRequired' } };
    return issue === 'tooLong' ? { descriptionTooLong: { messageKey: 'complaint.err.descriptionTooLong' } } : null;
  }

  /** Lưu: dựng lệnh ĐỦ trường (lessons #13) từ bản đã nạp; cảnh báo trùng ⇒ M2; thành công ⇒ Thêm mở chi tiết vừa ghi, Sửa đóng + cha nạp lại. */
  async save(confirmDuplicate = false): Promise<void> {
    if (!this.canSave && !confirmDuplicate) { this.form.markAllAsTouched(); return; }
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
