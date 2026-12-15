// tax-lookup-source.sample.component.ts — BẢN MẪU thẻ «Nguồn tra cứu mã số thuế» (decisions #41) trên trang «Cấu hình hoá đơn điện tử» đang có. Chỉ FE, dữ liệu giả; `?state=` chọn ca.
import { ChangeDetectionStrategy, ChangeDetectorRef, Component, DestroyRef, OnInit, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { MatDialog } from '@angular/material/dialog';
import { ActivatedRoute, Router } from '@angular/router';
import { TranslateService } from '@ngx-translate/core';
import { ConfirmationDialogComponent } from '@ui/dialogs/confirmation/confirmation.component';
import { GSnackbarService } from '@ui/feedback/g-snackbar/g-snackbar.service';
import { SharedModule } from '@ui/shared.module';
import type { SimpleTableColumn } from '@ui/simple-table';
import { TaxLookupSourceDialogSampleComponent } from './tax-lookup-source.dialog.sample.component';
import type { LookupSourceDialogData } from './tax-lookup-source.dialog.sample.component';
import { LOOKUP_CASES, lookupCaseOf, sampleSources } from './tax-lookup-source.sample-data';
import type { LookupCase, LookupSource } from './tax-lookup-source.sample-data';

@Component({
  selector: 'app-tax-lookup-source-sample',
  standalone: true,
  imports: [SharedModule],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './tax-lookup-source.sample.component.html',
  styleUrl: './tax-lookup-source.sample.component.scss',
})
export class TaxLookupSourceSampleComponent implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly dialog = inject(MatDialog);
  private readonly snack = inject(GSnackbarService);
  private readonly translate = inject(TranslateService);
  private readonly cdr = inject(ChangeDetectorRef);
  private readonly destroyRef = inject(DestroyRef);

  readonly cases = LOOKUP_CASES;
  state: LookupCase = 'default';
  sources: LookupSource[] = [];
  readonly allow = (): boolean => true;
  readonly trackSource = (_index: number, row: LookupSource): number => row.id;

  readonly columns: readonly SimpleTableColumn<LookupSource>[] = [
    { key: 'order', label: 'e-invoice.lookupSource.orderShort', width: '4rem', type: 'number', decimals: 0 },
    { key: 'name', label: 'e-invoice.lookupSource.name', width: '16rem', ellipsis: true },
    { key: 'url', label: 'e-invoice.lookupSource.url', ellipsis: true },
    { key: 'lastTest', label: 'e-invoice.lookupSource.lastTest', width: '12rem' },
    { key: 'active', label: 'e-invoice.status', width: '7rem' },
    { key: 'action', label: 'e-invoice.actions', width: '6rem', align: 'center' },
  ];

  ngOnInit(): void {
    this.destroyRef.onDestroy(() => this.dialog.closeAll());
    this.route.queryParamMap.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((q) => {
      this.state = lookupCaseOf(q.get('state'));
      this.boot();
    });
  }

  /** Dựng lại ca đang xem. */
  boot(): void {
    this.dialog.closeAll();
    this.sources = this.state === 'empty' ? [] : sampleSources();
    this.cdr.markForCheck();
    if (this.state === 'add') this.open();
    if (this.state === 'edit') this.open(this.sources[0]);
    if (this.state === 'tested') this.open(this.sources[0], true);
  }

  go(state: LookupCase): void { void this.router.navigate([], { relativeTo: this.route, queryParams: { state } }); }

  open(source?: LookupSource, autoTest = false): void {
    const data: LookupSourceDialogData = { source, nextOrder: Math.max(0, ...this.sources.map((s) => s.order)) + 1, autoTest };
    const ref = this.dialog.open<TaxLookupSourceDialogSampleComponent, LookupSourceDialogData, LookupSource>(TaxLookupSourceDialogSampleComponent, { data, autoFocus: false, panelClass: ['dialog-xl', 'pms-dialog-tall'] });
    ref.afterClosed().subscribe((saved) => { if (saved) this.apply(saved); });
  }

  /** Thay cho lưu ở máy chủ. */
  private apply(saved: LookupSource): void {
    const row = saved.id ? saved : { ...saved, id: Math.max(0, ...this.sources.map((s) => s.id)) + 1 };
    this.sources = [...this.sources.filter((s) => s.id !== row.id), row].sort((a, b) => a.order - b.order);
    this.snack.success({ title: this.translate.instant('e-invoice.lookupSource.saved', { name: row.name }) });
    this.cdr.markForCheck();
  }

  remove(source: LookupSource): void {
    this.dialog.open(ConfirmationDialogComponent, { data: this.translate.instant('e-invoice.lookupSource.deleteConfirm', { name: source.name }), disableClose: true, autoFocus: false, panelClass: 'dialog-confirmation' })
      .afterClosed().subscribe((ok: unknown) => {
        if (!ok) return;
        this.sources = this.sources.filter((s) => s.id !== source.id);
        this.snack.success({ title: this.translate.instant('e-invoice.lookupSource.deleted') });
        this.cdr.markForCheck();
      });
  }
}
