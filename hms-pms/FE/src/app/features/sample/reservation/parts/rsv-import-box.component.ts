// parts/rsv-import-box.component.ts — HỘP «Nhập danh sách khách» (F-06-13, dialog-2xl): Chọn tệp → Xem trước → Kết quả. Bản mẫu không đọc / gửi tệp: bấm «Chọn tệp» là sang bước xem trước giả.
import { ChangeDetectionStrategy, Component, ElementRef, OnInit, inject } from '@angular/core';
import { FormGroup, Validators } from '@angular/forms';
import type { ControlOptions } from '@core/models/app.model';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent, GSkeletonComponent } from '@ui/states';
import type { SimpleTableColumn } from '@ui/simple-table';
import type { StatusChip } from '@ui/status-chips/status-chips.state';
import { focusFirstInvalid } from '@ui/dialogs/dialog-save-flow/focus-first-invalid';
import { ReservationContextBandComponent } from '../../../main/reservation/context-band/reservation-context-band.component';
import { bandCell } from '../../../main/reservation/reservation.band.util';
import type { BandCell } from '../../../main/reservation/reservation.band.util';
import type { BatchItemDTO, BatchResultDTO, ImportRowDTO } from '../../../main/reservation/reservation.batch.model';
import { itemKey } from '../../../main/reservation/reservation.batch.util';
import { itemTone } from '../../../main/reservation/reservation.dialog.util';
import { importCounts } from '../../../main/reservation/reservation.satellite.util';
import { BOOKING_REF, ORDERER } from '../reservation-ops.sample-data';
import { IMPORT_FILE, importPreview, importResult } from '../reservation-d3.sample-data';
import { RsvOpBase } from './rsv-op.base';
import { RsvSampleBarComponent } from './rsv-sample-bar.component';

@Component({
  selector: 'app-rsv-import-box',
  standalone: true,
  imports: [SharedModule, GEmptyStateComponent, GSkeletonComponent, ReservationContextBandComponent, RsvSampleBarComponent],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './rsv-import-box.component.html',
})
export class RsvImportBoxComponent extends RsvOpBase implements OnInit {
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);
  step: 'upload' | 'preview' | 'result' = 'upload';
  form!: FormGroup;
  options: Record<string, ControlOptions> = {};
  band: BandCell[] = [];
  policies: { id: number; name: string }[] = [];
  readonly fileName = IMPORT_FILE;
  preview = importPreview(this.data.state);
  result: BatchResultDTO = importResult(this.data.state);
  rows: ImportRowDTO[] = this.preview.rows;
  levelChips: StatusChip[] = [];
  private level: number | null = null;
  readonly isLevelActive = (chip: StatusChip): boolean => chip.id === this.level;
  readonly trackRow = (_i: number, row: ImportRowDTO): number => row.rowNo;
  readonly columns: SimpleTableColumn<ImportRowDTO>[] = [
    { key: 'rowNo', label: 'reservation.importGuests.col.rowNo', type: 'number', width: '6rem' },
    { key: 'room', label: 'reservation.importGuests.col.room', width: '9rem', value: (row) => row.roomCode || `#${row.roomOrder ?? ''}` },
    { key: 'fullName', label: 'reservation.importGuests.col.name', width: '13rem' },
    { key: 'identificationCard', label: 'reservation.importGuests.col.idCard', width: '10rem' },
    { key: 'level', label: 'reservation.batch.col.level', width: '9rem' },
    { key: 'message', label: 'reservation.batch.col.message' },
  ];
  readonly resultColumns: SimpleTableColumn<BatchItemDTO>[] = [
    { key: 'itemNo', label: 'reservation.autoAssign.colNo', width: '56px', align: 'end' },
    { key: 'roomCode', label: 'reservation.room.room', width: '88px' },
    { key: 'result', label: 'reservation.batch.col.result', width: '170px' },
    { key: 'message', label: 'reservation.batch.col.message' },
    { key: 'customerName', label: 'reservation.batch.col.customer', width: '200px' },
  ];

  ngOnInit(): void {
    const state = this.data.state;
    this.step = state.startsWith('ket-qua') ? 'result' : state.startsWith('xem-truoc') || state === 'loading' ? 'preview' : 'upload';
    this.form = this.fb.group({ policy: [null, Validators.required] });
    this.options = this.appCommon.getAllControlOptions(this.form, 'reservation.importGuests.form');
    this.options['policy'].label = 'reservation.importGuests.policyTitle';
    this.policies = (['useExisting', 'hold', 'forceCreate'] as const).map((key, id) => ({ id, name: this.t(`reservation.importGuests.policy.${key}`) }));
    this.band = [
      bandCell(this.t('reservation.bookingReference'), BOOKING_REF, { sub: ORDERER }),
      bandCell(this.t('reservation.importGuests.roomsLabel'), this.t('reservation.importGuests.roomsValue', { n: 4 }), { sub: this.t('reservation.importGuests.roomsSub') }),
    ];
    const p = this.preview;
    this.levelChips = [
      { key: 'all', id: null, name: this.t('reservation.filter.all'), count: p.totalRows },
      { key: 'valid', id: 0, name: this.t('reservation.batch.level.0'), count: p.validCount },
      { key: 'warn', id: 1, name: this.t('reservation.batch.level.1'), count: p.warningCount },
      { key: 'error', id: 2, name: this.t('reservation.importGuests.errorLevel'), count: p.errorCount },
    ];
  }

  get title(): string { return this.t('reservation.importGuests.title', { ref: BOOKING_REF }); }
  get stepNo(): number { return this.step === 'upload' ? 1 : this.step === 'preview' ? 2 : 3; }
  get applyCount(): number { return importCounts(this.preview).apply; }

  pickLevel(id: unknown): void {
    this.level = typeof id === 'number' ? id : null;
    this.rows = this.level === null ? this.preview.rows : this.preview.rows.filter((r) => r.level === this.level);
    this.cdr.markForCheck();
  }

  tone(item: BatchItemDTO): string { return itemTone(itemKey(item)); }
  itemText(item: BatchItemDTO): string { return `reservation.batch.item.${itemKey(item)}`; }

  async apply(): Promise<void> {
    if (this.form.invalid) { this.form.markAllAsTouched(); this.cdr.detectChanges(); await focusFirstInvalid(this.host.nativeElement); return; }
    const policy = this.policies.find((p) => p.id === this.form.get('policy')!.value)?.name ?? '';
    const ok = await this.ask({
      title: this.t('reservation.importGuests.confirmTitle', { count: this.applyCount, ref: BOOKING_REF }), message: this.t('reservation.importGuests.confirmMessage', { policy, skipped: importCounts(this.preview).skipped }),
      icon: 'group_add', okLabel: this.t('reservation.importGuests.applyN', { count: this.applyCount }), cancelLabel: this.t('reservation.cancel'),
    });
    if (ok) { this.step = 'result'; this.cdr.markForCheck(); }
  }
}
