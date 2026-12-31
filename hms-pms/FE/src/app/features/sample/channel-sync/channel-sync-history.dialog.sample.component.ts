// channel-sync-history.dialog.sample.component.ts — BẢN MẪU «Nhật ký Hotel Link» (đẩy phòng trống, nhận đơn, báo đã nhận, lấy loại phòng), chỉ đọc: danh sách trong hộp có lọc theo cột, phân trang (decisions A-206),
// nút dòng «Dữ liệu gửi nhận» vì hỗ trợ của Hotel Link đòi đúng dữ liệu đó khi lỗi (A-207).
// «Máy chủ giả» lọc + cắt trang trên mảng; màn thật lọc / phân trang ở máy chủ vì số lượt đẩy dồn lên nhanh.
import { SelectionModel } from '@angular/cdk/collections';
import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { MAT_DIALOG_DATA, MatDialog, MatDialogRef } from '@angular/material/dialog';
import { PageEvent } from '@angular/material/paginator';
import { TranslateService } from '@ngx-translate/core';
import { cellDateTime, cellNumber, cellPill, cellText, col, colAction, colStt, rowBtn } from '@ui/base/table-builders';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent } from '@ui/states';
import { findDateRange, findText } from '@ui/table/g-cell-find/find.model';
import type { HeaderAction } from '@ui/table/g-header/g-header.component';
import { ChannelSyncPayloadDialogSampleComponent } from './channel-sync-payload.dialog.sample.component';
import { SYNC_OP, SYNC_RESULT, SYNC_RESULT_PILL } from './channel-sync.sample-data';
import type { SampleSyncLog } from './channel-sync.sample-data';

export interface SyncHistoryData { log: SampleSyncLog[]; }

const PAGE_SIZES = [20, 50, 100];
/** Giá trị lọc của các lượt do job chạy (dòng không có người đẩy). */
const AUTO = 'auto';

@Component({
  selector: 'app-channel-sync-history-dialog-sample',
  standalone: true,
  imports: [SharedModule, GEmptyStateComponent],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './channel-sync-history.dialog.sample.component.html',
  styles: `.csh__message { display: block; max-inline-size: 9rem; }`,
})
export class ChannelSyncHistoryDialogSampleComponent {
  readonly data = inject<SyncHistoryData>(MAT_DIALOG_DATA);
  private readonly ref = inject(MatDialogRef<ChannelSyncHistoryDialogSampleComponent>);
  private readonly translate = inject(TranslateService);

  readonly title: string = this.translate.instant('channel-sync.history');
  private readonly dialog = inject(MatDialog);
  private readonly opItems = Object.values(SYNC_OP).map((id) => ({ id, name: this.translate.instant(`channel-sync.ops.${id}`) as string }));
  private readonly userItems = [
    { id: AUTO, name: this.translate.instant('channel-sync.auto') as string },
    ...[...new Set(this.data.log.map((l) => l.user).filter(Boolean))].map((name) => ({ id: name, name })),
  ];
  private readonly resultItems = Object.values(SYNC_RESULT).map((id) => ({ id, name: this.translate.instant(`channel-sync.results.${id}`) as string }));

  readonly columnConfigs = [
    colStt(),
    col('at', { label: 'channel-sync.logAt', width: '150px', sortable: false, cell: cellDateTime(), find: { ...findDateRange({ compact: true }), param: 'at' } }),
    col('opText', { label: 'channel-sync.logOp', width: '185px', sortable: false, cell: cellText(), find: { type: 'select', items: () => this.opItems, isNumber: true, param: 'op' } }),
    col('user', { label: 'channel-sync.logUser', width: '170px', sortable: false, cell: cellText(), find: { type: 'select', items: () => this.userItems, param: 'user' } }),
    col('range', { label: 'channel-sync.logRange', width: '170px', sortable: false, cell: cellText(), find: { ...findText({ maxLength: 100 }), param: 'range' } }),
    col('cells', { label: 'channel-sync.logCells', width: '80px', sortable: false, cell: cellNumber({ decimals: 0 }) }),
    col('result', { label: 'channel-sync.logResult', sortable: false, cell: cellPill(SYNC_RESULT_PILL), find: { type: 'select', items: () => this.resultItems, isNumber: true, param: 'result' } }),
    col('message', { label: 'channel-sync.logMessage', width: '150px', sortable: false, cell: cellText(), find: { ...findText({ maxLength: 200 }), param: 'message' } }),
    colAction(),
  ];
  readonly displayedColumns = this.columnConfigs.map((c) => c.key);
  readonly displayedColumnsFind = this.columnConfigs.map((c) => c.key + '_find');
  readonly findColumnConfigs = this.columnConfigs.map((c) => ({ ...c, key: c.key + '_find' }));

  params: Record<string, unknown> = { pageIndex: 1, pageSize: PAGE_SIZES[0] };
  listData: SampleSyncLog[] = [];
  total = 0;
  readonly pageSizeOptions = PAGE_SIZES;
  readonly selection = new SelectionModel<SampleSyncLog>(true, []);
  readonly pageActions: HeaderAction[] = [{ label: this.translate.instant('channel-sync.clearFilter'), icon: 'filter_alt_off', readSafe: true, click: () => this.clearFind() }];

  readonly allow = (): boolean => true;
  readonly rowActions = [rowBtn('code', (row: SampleSyncLog) => this.openPayload(row), { label: this.translate.instant('channel-sync.payload'), tooltip: this.translate.instant('channel-sync.payload'), out: true })];
  readonly runSearch = (): void => { this.params['pageIndex'] = 1; this.refresh(); };
  readonly closeFn = (): void => this.ref.close();

  constructor() { this.refresh(); }

  get filtered(): boolean { return Object.keys(this.params).some((k) => k !== 'pageIndex' && k !== 'pageSize' && String(this.params[k] ?? '') !== ''); }

  /** «Máy chủ giả»: lọc theo ô lọc ở cột rồi cắt trang. */
  refresh(): void {
    const day = (value: unknown) => (value instanceof Date ? `${value.getFullYear()}-${String(value.getMonth() + 1).padStart(2, '0')}-${String(value.getDate()).padStart(2, '0')}` : String(value ?? '').slice(0, 10));
    const from = day(this.params['atFrom']);
    const to = day(this.params['atTo']);
    const user = String(this.params['user'] ?? '');
    const result = Number(this.params['result'] ?? 0);
    const op = Number(this.params['op'] ?? 0);
    const message = String(this.params['message'] ?? '').trim().toLocaleLowerCase('vi');
    const range = String(this.params['range'] ?? '').trim().toLocaleLowerCase('vi');
    const hits = this.data.log.filter((r) => (!from || day(r.at) >= from) && (!to || day(r.at) <= to) && (!user || (r.user || AUTO) === user) && (!op || r.op === op)
      && (!result || r.result === result) && (!message || r.message.toLocaleLowerCase('vi').includes(message))
      && (!range || r.range.toLocaleLowerCase('vi').includes(range)));
    this.total = hits.length;
    const size = Number(this.params['pageSize']);
    const start = (Number(this.params['pageIndex']) - 1) * size;
    this.listData = hits.slice(start, start + size);
  }

  private openPayload(row: SampleSyncLog): void {
    this.dialog.open(ChannelSyncPayloadDialogSampleComponent, { data: { row }, autoFocus: 'dialog', panelClass: ['dialog-lg'] });
  }

  clearFind(): void { this.params = { pageIndex: 1, pageSize: Number(this.params['pageSize']) }; this.refresh(); }
  handlePage(e: PageEvent): void { this.params['pageIndex'] = e.pageIndex + 1; this.params['pageSize'] = e.pageSize; this.refresh(); }
  findKey(column: { key: string; find?: { param?: string }; field?: string }): string { return column.find?.param || column.field || column.key.replace('_find', ''); }
  setFindValue(column: { key: string; find?: { param?: string }; field?: string }, value: unknown): void { this.params[this.findKey(column)] = value; }
}
