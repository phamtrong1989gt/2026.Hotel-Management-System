// parts/rsv-autoassign-box.component.ts — HỘP «Gợi ý xếp phòng» (F-06-12, dialog-xl). Khung = màn thật `main/reservation/auto-assign`; kết quả = component THẬT `app-reservation-batch-result`.
// ĐỔI: dải tóm tắt 4 dòng chữ → ba ô một hàng ở đầu hộp · cột «Lưu trú» chỉ ghi ngày (một dòng) · bảng là thẻ.
import { ChangeDetectionStrategy, Component, OnInit } from '@angular/core';
import { SharedModule } from '@ui/shared.module';
import type { SimpleTableColumn } from '@ui/simple-table';
import { GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import { BATCH_OP } from '../../../main/reservation/reservation.batch.model';
import type { BatchResultDTO } from '../../../main/reservation/reservation.batch.model';
import { ReservationBatchResultComponent } from '../../../main/reservation/batch/reservation-batch-result.component';
import { BOOKING_REF, batchResult, roomChoices, suggestCase } from '../reservation-ops.sample-data';
import type { SuggestCase, SuggestLine } from '../reservation-ops.sample-data';
import { RsvOpBase } from './rsv-op.base';
import { RsvOpBandComponent } from './rsv-op-band.component';
import type { BandCell } from './rsv-op-band.component';
import { RsvSampleBarComponent } from './rsv-sample-bar.component';

@Component({
  selector: 'app-rsv-autoassign-box',
  standalone: true,
  imports: [SharedModule, GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent, ReservationBatchResultComponent, RsvOpBandComponent, RsvSampleBarComponent],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './rsv-autoassign-box.component.html',
})
export class RsvAutoassignBoxComponent extends RsvOpBase implements OnInit {
  c!: SuggestCase;
  lines: SuggestLine[] = [];
  band: BandCell[] = [];
  result: BatchResultDTO | null = null;
  readonly trackLine = (_i: number, row: SuggestLine): number => row.id;
  readonly columns: SimpleTableColumn<SuggestLine>[] = [
    { key: 'checked', label: 'reservation.autoAssign.colPick', hideLabel: true, width: '48px' },
    { key: 'no', label: 'reservation.autoAssign.colNo', width: '56px', align: 'end' },
    { key: 'type', label: 'reservation.room.type', ellipsis: true },
    { key: 'stay', label: 'reservation.dlg.fact.stay', width: '270px', value: (r) => `${this.day(r.stay.checkInTime)} → ${this.day(r.stay.checkOutTime)} · ${this.t('reservation.dlg.nights', { n: r.stay.nights })}` },
    { key: 'roomCode', label: 'reservation.room.room', width: '168px' },
    { key: 'note', label: 'reservation.autoAssign.colNote', width: '220px' },
  ];

  ngOnInit(): void {
    this.c = suggestCase(this.data.state);
    this.lines = this.c.lines;
    if (this.data.state === 'ket-qua') this.apply(false);
    this.buildBand();
  }

  private buildBand(): void {
    const found = this.lines.filter((l) => !l.missing).length;
    const missing = this.lines.length - found;
    this.band = [
      { label: this.t('reservation.autoAssign.sumUnassigned'), value: String(this.c.unassigned) },
      { label: this.t('reservation.autoAssign.sumSuggested'), value: String(found) },
      { label: this.t('reservation.autoAssign.sumMissing'), value: String(missing), tone: missing ? 'error' : undefined },
    ];
  }

  get title(): string { return this.t('reservation.autoAssign.title', { ref: BOOKING_REF }); }
  get picked(): SuggestLine[] { return this.lines.filter((l) => l.checked && l.roomId); }
  get duplicates(): Set<number> {
    const seen = new Set<number>();
    const dup = new Set<number>();
    for (const l of this.picked) { if (seen.has(l.roomId!)) dup.add(l.roomId!); seen.add(l.roomId!); }
    return dup;
  }
  get missingCount(): number { return this.lines.filter((l) => l.missing).length; }
  get allChecked(): boolean { const list = this.lines.filter((l) => !l.missing); return !!list.length && list.every((l) => l.checked); }
  get applyText(): string { return this.t('reservation.autoAssign.applyN', { n: this.picked.length }); }

  checkAll(on: boolean): void { this.lines = this.lines.map((l) => (l.missing ? l : { ...l, checked: on })); }
  toggle(row: SuggestLine, on: boolean): void { this.lines = this.lines.map((l) => (l.id === row.id ? { ...l, checked: on } : l)); }
  edit(row: SuggestLine): void { this.lines = this.lines.map((l) => (l.id === row.id ? { ...l, options: roomChoices(this.lines) } : l)); }
  pick(row: SuggestLine, roomId: number): void {
    const name = row.options?.find((o) => o.id === roomId)?.name ?? '';
    this.lines = this.lines.map((l) => (l.id === row.id ? { ...l, roomId, roomCode: name, isConnected: false, checked: true } : l));
  }
  reSuggest(): void { this.lines = suggestCase('default').lines; this.buildBand(); }

  async apply(confirm = true): Promise<void> {
    if (confirm) {
      const ok = await this.ask({
        title: this.t('reservation.autoAssign.confirmTitle', { count: this.picked.length, ref: BOOKING_REF }), message: this.t('reservation.autoAssign.confirmMessage'),
        icon: 'done_all', variant: 'primary', okLabel: this.t('reservation.autoAssign.apply'), cancelLabel: this.t('reservation.cancel'), focusOk: true,
      });
      if (!ok) return;
    }
    const rows = this.picked.map((l) => ({ id: l.id, room: l.roomCode, type: l.type, stay: l.stay, status: 1, guest: '' }));
    this.result = batchResult(BATCH_OP.AutoAssign, rows);
    this.cdr.markForCheck();
  }
  back(): void { this.result = null; this.cdr.markForCheck(); }
}
