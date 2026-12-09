// import-guests/reservation-import-guests-form.component.ts — ĐỢT 4 (A-137) F-06-13 M1–M3 «Nhập danh sách khách» (dialog-xl, hộp tự dựng; khuôn nút chọn tệp ẩn + «Tải mẫu» của hộp nhập của lõi):
// Nhập (chọn / thả .csv UTF-8 hoặc .xlsx ≤ 2 MB, Tải tệp mẫu) › Xem trước (tổng Hợp lệ / Cảnh báo / Lỗi, lọc mức, trang 100 dòng; số giấy tờ hiện NGUYÊN VĂN cho người được vào màn — D90; thông điệp
// không chứa số giấy tờ; KHÔNG chép số giấy tờ vào ô sao chép lỗi) › Chính sách trùng (BẮT BUỘC, KHÔNG mặc định — R-06-13-14) › Áp dụng (ImportGuestsApply — RequestId theo ý định) › Kết quả
// (Chờ quyết định HOLD tách khỏi Bỏ qua, nội dung dòng HOLD, Thử lại dòng Lỗi — khung ReservationBatchBase). Tệp chỉ ở chỗ tạm của máy chủ (CF-15); FE không giữ nội dung tệp sau khi gửi.
// ĐỢT 3 UI (decisions #124 — bản mẫu dev chốt 2026-12-09, ui-design «v3-Đ3»): đơn / người đặt / số phòng nhận khách ở dải đầu hộp + badge «Ngày HT»; «Khi trùng hồ sơ» TRÊN bảng (Đ3-A);
// ẩn mã kỹ thuật sau câu lý do ở bảng xem trước và bảng kết quả của lô NHẬP KHÁCH (Đ3-B).
import { ChangeDetectionStrategy, Component, Inject, Injector, OnInit } from '@angular/core';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { firstValueFrom } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent, GSkeletonComponent } from '@ui/states';
import { downloadBlob, fileNameFromContentDisposition } from '@core/utils/download.util';
import {
  BATCH_IMPORT_MAX_BYTES, BATCH_LEVEL, BATCH_OP, BatchResultDTO, DUPLICATE_POLICY, DUPLICATE_POLICY_KEYS, ImportPreviewDTO,
} from '../reservation.batch.model';
import { importApplyBlock, importFileIssue, resultMatches } from '../reservation.batch.util';
import { ReservationService } from '../reservation.service';
import { ReservationBatchBase, ReservationBatchData } from '../batch/reservation-batch-base';
import { ReservationBatchResultComponent } from '../batch/reservation-batch-result.component';
import { importAlreadyApplied, importSignature, rememberApplied } from '../reservation.ui.util';
import { importCounts } from '../reservation.satellite.util';
import { Validators } from '@angular/forms';
import type { PageEvent } from '@angular/material/paginator';
import type { SimpleTableColumn } from '@ui/simple-table';
import type { StatusChip } from '@ui/status-chips';
import type { ImportRowDTO } from '../reservation.batch.model';
import { ReservationContextBandComponent } from '../context-band/reservation-context-band.component';
import { type BandCell, bandCell, previewFallbackCode } from '../reservation.band.util';
import { systemDayText } from '../reservation.detail.util';

/** Dữ liệu mở hộp: thêm số phòng-đơn nhận khách (Đã đặt + Đang ở — dev chốt 2026-12-03, I2) và người đặt (dải đầu hộp). Mở một lô cũ ⇒ không có `roomCount`. */
export interface ReservationImportGuestsData extends ReservationBatchData { roomCount?: number | null; ordererFullName?: string | null; ordererAnonymized?: boolean }

/** Tệp đã Áp dụng thành công theo đơn trong phiên làm việc (bộ nhớ, không lưu trình duyệt) — tải lại CÙNG tệp ⇒ cảnh báo tạo hồ sơ khách lần hai (A-146 chốt 7). */
const APPLIED_IMPORTS = new Map<number, Set<string>>();

@Component({
  selector: 'app-reservation-import-guests-form',
  templateUrl: './reservation-import-guests-form.component.html',
  imports: [SharedModule, GSkeletonComponent, GEmptyStateComponent, ReservationBatchResultComponent, ReservationContextBandComponent],
  providers: [ReservationService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class ReservationImportGuestsFormComponent extends ReservationBatchBase implements OnInit {
  readonly LEVEL = BATCH_LEVEL;
  readonly policyOptions = Object.values(DUPLICATE_POLICY).map((id) => ({ id, name: '' }));
  step: 'upload' | 'preview' | 'result' = 'upload';
  fileName = '';
  preview: ImportPreviewDTO | null = null;
  level: number | null = null;
  /** Tệp đang xem trước TRÙNG tệp đã Áp dụng cho đơn này trong phiên ⇒ cảnh báo (không chặn — máy chủ không nhận diện tệp lặp). */
  sameFileWarning = false;
  /** Dải ngữ cảnh ở đầu hộp. */
  band: BandCell[] = [];
  private fileSignature: string | null = null;

  /** Dựng hộp (ô chính sách trùng là ct-choice-group gắn ngModel). */
  constructor(
    dialogRef: MatDialogRef<ReservationImportGuestsFormComponent>,
    @Inject(MAT_DIALOG_DATA) public override data: ReservationImportGuestsData,
    injector: Injector,
  ) {
    super(injector, dialogRef, data);
    // Chính sách trùng: BẮT BUỘC, KHÔNG chọn sẵn (R-06-13-14) — ô radio của lõi, lỗi đỏ dưới nhóm khi bấm Nhập mà chưa chọn (I5).
    this.form = this.fb.group({ policy: [null, Validators.required] });
  }

  /** Khởi tạo: nhãn chính sách trùng; mở lô cũ ⇒ bước Kết quả. */
  ngOnInit(): void {
    this.initFormWithDto();
    for (const option of this.policyOptions) option.name = this.translate.instant(`reservation.importGuests.policy.${DUPLICATE_POLICY_KEYS[option.id]}`);
    if (this.controlOptions?.['policy']) this.controlOptions['policy'].label = 'reservation.importGuests.policyTitle';
    this.band = this.buildBand();
    if (this.data.batchId) {
      this.step = 'result';
      this.loadBatch(this.data.batchId);
    }
  }

  /** Tiêu đề kèm mã đặt phòng. */
  get titleText(): string { return this.translate.instant('reservation.importGuests.title', { ref: this.data.bookingReference ?? '' }); }

  /** Chữ badge «Ngày HT» của đầu hộp. */
  get systemDay(): string | null {
    return systemDayText(this.result?.currentSystemDate ?? this.data.systemDate, (i) => this.translate.instant(`reservation.grid.dow.${i}`));
  }

  /** Ô của dải đầu hộp: Mã đặt phòng (người đặt) · Phòng nhận khách (chỉ khi mở từ menu đơn — mở lại một lô cũ không có số này). */
  private buildBand(): BandCell[] {
    const t = (key: string, p?: Record<string, unknown>): string => this.translate.instant(key, p);
    const orderer = this.data.ordererAnonymized ? t('reservation.band.anonymized') : this.data.ordererFullName ?? undefined;
    const cells = [bandCell(t('reservation.bookingReference'), this.data.bookingReference, { sub: orderer })];
    if (typeof this.data.roomCount === 'number') {
      cells.push(bandCell(t('reservation.importGuests.roomsLabel'), t('reservation.importGuests.roomsValue', { n: this.data.roomCount }), { sub: t('reservation.importGuests.roomsSub') }));
    }
    return cells;
  }

  /** Đ3-B: mã kỹ thuật KHÔNG hiện sau câu lý do — chỉ hiện khi dòng không Hợp lệ mà ngoài mã không có chữ nào (cùng luật với bảng xem trước lô). */
  fallbackCode(row: ImportRowDTO): string | null { return previewFallbackCode(row); }

  /** Chính sách trùng đang chọn (null = chưa chọn). */
  get policy(): number | null { const v = this.form.get('policy')?.value; return v === null || v === undefined || v === '' ? null : Number(v); }

  /** Lý do khoá Áp dụng (null = mở) — chưa có quyền ⇒ khoá (fail-closed). */
  get applyBlock(): string | null {
    if (!this.hasRole(this.data.roleKey?.ImportGuestsApply) || !this.hasRole(this.data.roleKey?.ManageGuest)) return 'right';
    return importApplyBlock(this.preview, this.policy, this.busy);
  }

  /** Số khách sẽ nhập (Hợp lệ + Cảnh báo) và số dòng Lỗi bị bỏ (I1). */
  get counts(): { apply: number; skipped: number } { return importCounts(this.preview); }

  /** Bước hiện tại của dải bước «1 Chọn tệp › 2 Xem trước › 3 Kết quả» (I7). */
  get stepNo(): number { return this.step === 'upload' ? 1 : this.step === 'preview' ? 2 : 3; }

  /** «Quay lại» bước 1 (giữ tệp đã tải — chọn tệp khác hoặc xem lại). */
  backToUpload(): void { this.step = 'upload'; this.cdr.markForCheck(); }

  /** Pill mức của dòng xem trước (tông theo mức — I5). */
  levelTone(level: number): string { return level === this.LEVEL.Block ? 'g-status--error' : level === this.LEVEL.Warning ? 'g-status--warn' : 'g-status--success'; }

  /** Icon pill mức (icon + chữ — UL25). */
  levelIcon(level: number): string { return level === this.LEVEL.Block ? 'error' : level === this.LEVEL.Warning ? 'warning' : 'check_circle'; }

  /** Chip lọc mức có số đếm (g-status-chips của lõi — I3); dựng lại khi bản xem trước đổi (mảng MỚI). */
  levelChips: StatusChip[] = [];

  /** Chip đang chọn = mức đang lọc (null = Tất cả). */
  readonly isLevelActive = (chip: StatusChip): boolean => chip.id === this.level;

  /** Bấm chip ⇒ trang 1 của mức đó (máy chủ đọc lại tệp tạm — không ghi). */
  onLevelChip(chip: StatusChip): void { void this.page(1, chip.id); }

  /** Cột bảng xem trước (g-simple-table của lõi — I3): Dòng tệp · Phòng / thứ tự · Họ tên · Số giấy tờ (nguyên văn — D90) · Kết quả (pill) · Lý do. Bề rộng đủ cho chữ cỡ bảng Material. */
  readonly columns: SimpleTableColumn<ImportRowDTO>[] = [
    { key: 'rowNo', label: 'reservation.importGuests.col.rowNo', type: 'number', width: '6rem' },
    { key: 'room', label: 'reservation.importGuests.col.room', width: '9rem', value: (row) => row.roomCode || `#${row.roomOrder ?? ''}` },
    { key: 'fullName', label: 'reservation.importGuests.col.name', width: '13rem' },
    { key: 'identificationCard', label: 'reservation.importGuests.col.idCard', width: '10rem' },
    { key: 'level', label: 'reservation.batch.col.level', width: '9rem' },
    { key: 'message', label: 'reservation.batch.col.message' },
  ];

  /** Khoá dòng bảng xem trước. */
  readonly trackRow = (_: number, row: ImportRowDTO): number => row.rowNo;

  /** Phân trang (mat-paginator của lõi): đổi trang ⇒ đọc lại trang của mức đang lọc. */
  onPage(event: PageEvent): void { void this.page(event.pageIndex + 1); }

  /** Dựng lại chip mức theo bản xem trước hiện tại. */
  private refreshChips(): void {
    const p = this.preview;
    const t = (key: string) => this.translate.instant(key);
    this.levelChips = p ? [
      { key: 'all', id: null, name: t('reservation.filter.all'), count: p.totalRows },
      { key: 'valid', id: this.LEVEL.Valid, name: t('reservation.batch.level.0'), count: p.validCount },
      { key: 'warn', id: this.LEVEL.Warning, name: t('reservation.batch.level.1'), count: p.warningCount },
      { key: 'error', id: this.LEVEL.Block, name: t('reservation.importGuests.errorLevel'), count: p.errorCount },
    ] : [];
  }

  /** Tải tệp mẫu CSV (GET ImportGuestsTemplate). */
  downloadTemplate(): void {
    this.service.importGuestsTemplate().subscribe({
      next: (res) => { if (res.body) downloadBlob(res.body, fileNameFromContentDisposition(res.headers.get('content-disposition'), 'mau-nhap-danh-sach-khach.csv')); },
      error: () => { this.topNote = { tone: 'error', text: this.translate.instant('reservation.importGuests.templateError') }; this.cdr.markForCheck(); },
    });
  }

  /** Chọn tệp bằng nút. */
  onFile(event: Event): void {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0];
    input.value = '';
    if (file) void this.upload(file);
  }

  /** Thả tệp vào vùng nhập. */
  onDrop(event: DragEvent): void {
    event.preventDefault();
    const file = event.dataTransfer?.files?.[0];
    if (file) void this.upload(file);
  }

  /** Cho phép thả. */
  onDragOver(event: DragEvent): void { event.preventDefault(); }

  /** Tải tệp lên chỗ tạm của máy chủ (kiểm đuôi / dung lượng trước; máy chủ kiểm mẫu cả tệp) ⇒ trang xem trước đầu. Chọn tệp khác ⇒ bỏ chính sách đã chọn. */
  async upload(file: File): Promise<void> {
    if (this.hotelChanged) return;   // chốt 1 A-146: khách sạn đã đổi sau khi mở hộp ⇒ không nạp dữ liệu khách sạn mới vào hộp cũ
    const issue = importFileIssue(file.name, file.size, BATCH_IMPORT_MAX_BYTES);
    if (issue) {
      this.topNote = { tone: 'error', text: this.translate.instant(`reservation.importGuests.fileErr.${issue}`) };
      this.cdr.markForCheck();
      return;
    }
    this.busy = true;
    this.topNote = null;
    const turn = this.turn;
    try {
      const res = await firstValueFrom(this.service.importGuestsUpload(this.data.reservationId, file));
      if (this.readStopped(turn)) return;
      const outcome = this.responseAdapter.mutation(res);
      const dto = outcome.ok ? this.responseAdapter.payload<ImportPreviewDTO>(res) : null;
      if (!dto) {
        this.topNote = { tone: 'error', text: outcome.message || this.translate.instant('reservation.importGuests.uploadError') };
        return;
      }
      this.fileName = file.name;
      this.fileSignature = importSignature(file);
      this.sameFileWarning = importAlreadyApplied(APPLIED_IMPORTS, this.data.reservationId, this.fileSignature);
      this.preview = dto;
      this.level = null;
      this.refreshChips();
      this.form.get('policy')?.setValue(null);
      this.form.markAsUntouched();
      this.step = 'preview';
    } catch {
      this.topNote = { tone: 'warn', text: this.translate.instant('reservation.lost') };
    } finally {
      this.busy = false;
      this.cdr.markForCheck();
    }
  }

  /** Đổi lọc mức / trang (máy chủ đọc lại tệp tạm — không ghi). */
  async page(pageIndex: number, level: number | null = this.level): Promise<void> {
    if (this.hotelChanged) return;   // chốt 1 A-146: khách sạn đã đổi sau khi mở hộp ⇒ không nạp dữ liệu khách sạn mới vào hộp cũ
    if (!this.preview || this.busy) return;
    this.busy = true;
    const turn = this.turn;
    try {
      const res = await firstValueFrom(this.service.importGuestsPreview({ reservationId: this.data.reservationId, fileKey: this.preview.fileKey, pageIndex, level }));
      if (this.readStopped(turn)) return;
      const outcome = this.responseAdapter.mutation(res);
      const dto = outcome.ok ? this.responseAdapter.payload<ImportPreviewDTO>(res) : null;
      if (dto) {
        this.preview = dto;
        this.level = level;
        this.refreshChips();
      } else {
        this.topNote = { tone: 'error', text: outcome.message || this.translate.instant('reservation.importGuests.uploadError') };
      }
    } catch {
      this.topNote = { tone: 'warn', text: this.translate.instant('reservation.lost') };
    } finally {
      this.busy = false;
      this.cdr.markForCheck();
    }
  }

  /** Số trang xem trước (100 dòng). */
  get pages(): number { return this.preview ? Math.max(1, Math.ceil(this.preview.filteredRows / Math.max(1, this.preview.pageSize))) : 1; }

  /** Nhập: chưa chọn chính sách ⇒ lỗi đỏ dưới nhóm (I5); hộp xác nhận theo đặc tả M2 (I1 — «Nhập N khách vào đơn ‹BK›?», nêu L dòng Lỗi bị bỏ) → ImportGuestsApply (RequestId của ý định). */
  async apply(): Promise<void> {
    const p = this.preview;
    if (this.applyBlock === 'policy') { await this.revealFieldErrors(); return; }   // bộ của LÕI: lỗi đỏ dưới nhóm + cuộn / con trỏ tới ô
    if (!p || this.applyBlock !== null) return;
    const turn = this.turn;
    const n = this.counts;
    const ok = await this.askConfirm({
      title: this.translate.instant('reservation.importGuests.confirmTitle', { count: n.apply, ref: this.data.bookingReference ?? '' }),
      message: this.translate.instant('reservation.importGuests.confirmMessage', { skipped: n.skipped, policy: this.policyOptions.find((o) => o.id === this.policy)?.name ?? '' }),
      icon: 'group_add', variant: 'info', okLabel: this.translate.instant('reservation.importGuests.applyN', { count: n.apply }), cancelLabel: this.translate.instant('reservation.cancel'),
    });
    if (!ok || this.afterAwaitStopped(turn)) return;
    const draft = { reservationId: this.data.reservationId, fileKey: p.fileKey, duplicatePolicy: this.policy };
    const sent = await this.write<BatchResultDTO>(this.intentOf(`import-guests:${this.data.reservationId}:${p.fileKey}`), draft, (requestId) => this.service.importGuestsApply({ ...draft, requestId }),
      (saved) => resultMatches(saved, BATCH_OP.ImportGuests, this.data.reservationId), 'reservation.batch.runFailed');
    if (sent.done && sent.saved) {
      if (this.fileSignature) rememberApplied(APPLIED_IMPORTS, this.data.reservationId, this.fileSignature);
      this.result = sent.saved;
      this.step = 'result';
      this.data.onChanged?.();
    }
    this.cdr.markForCheck();
  }
}
