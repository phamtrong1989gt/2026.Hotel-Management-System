// channel-order-detail.dialog.sample.component.ts — BẢN MẪU «Chi tiết đơn kênh»: vỏ hộp với dữ liệu giả; thân hộp là khối của màn thật (`parts/channel-order-detail-view`). Bấm việc ở đầu hộp thì đóng và trả tên việc.
import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { TranslateService } from '@ngx-translate/core';
import type { DialogHeaderAction } from '@ui/dialogs/dialog-header/dialog-header.component';
import { SharedModule } from '@ui/shared.module';
import type { ChannelOrderDetailDTO } from '../../main/channel-order/channel-order.model';
import { orderHeaderActions, statusPill } from '../../main/channel-order/channel-order.util';
import { ChannelOrderDetailViewComponent } from '../../main/channel-order/parts/channel-order-detail-view.component';

export interface SampleOrderDetailData { row: ChannelOrderDetailDTO; viewer: boolean; }
export type SampleOrderDetailResult = 'retry' | 'overbook' | 'markHandled' | 'ignore' | 'reservation';

@Component({
  selector: 'app-channel-order-detail-dialog-sample',
  standalone: true,
  imports: [SharedModule, ChannelOrderDetailViewComponent],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './channel-order-detail.dialog.sample.component.html',
})
export class ChannelOrderDetailDialogSampleComponent {
  readonly data = inject<SampleOrderDetailData>(MAT_DIALOG_DATA);
  private readonly ref = inject(MatDialogRef<ChannelOrderDetailDialogSampleComponent, SampleOrderDetailResult>);
  private readonly translate = inject(TranslateService);

  readonly row = this.data.row;
  readonly pill = statusPill(this.row.status);
  readonly title: string = this.translate.instant('channel-order.detailTitle', { code: this.row.code });
  readonly actions: DialogHeaderAction[] = this.buildActions();

  private buildActions(): DialogHeaderAction[] {
    const perms = { detail: true, handle: !this.data.viewer, overbook: !this.data.viewer };
    const close = (result: SampleOrderDetailResult) => () => this.ref.close(result);
    return orderHeaderActions(this.row, perms, (key) => this.translate.instant(key), {
      openReservation: this.row.reservationCode ? close('reservation') : undefined,
      ignore: close('ignore'), markHandled: close('markHandled'), overbook: close('overbook'), retry: close('retry'),
    });
  }

  readonly closeFn = (): void => this.ref.close();
}
