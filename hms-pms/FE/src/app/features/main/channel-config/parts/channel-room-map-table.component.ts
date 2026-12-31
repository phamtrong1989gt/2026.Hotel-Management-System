// parts/channel-room-map-table.component.ts — bảng «Ghép loại phòng»: mỗi loại phòng PMS một dòng, chọn loại phòng trên Hotel Link (để trống = không đồng bộ) và số phòng giữ lại.
// KHỐI HIỂN THỊ THUẦN (Input): ô nhập do trang dựng (`options`). Màn thật và trang mẫu dùng CHUNG khối này.
import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import type { ControlOptions } from '@core/models/app.model';
import { SharedModule } from '@ui/shared.module';
import type { SimpleTableColumn } from '@ui/simple-table';

export interface ChannelRoomMapView {
  roomTypeId: number;
  roomTypeName: string;
  roomCount: number;
}

@Component({
  selector: 'app-channel-room-map-table',
  standalone: true,
  imports: [SharedModule],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './channel-room-map-table.component.html',
})
export class ChannelRoomMapTableComponent {
  readonly rows = input<readonly ChannelRoomMapView[]>([]);
  /** Ô chọn `code_<mã loại phòng>` và ô số `keep_<mã loại phòng>`. */
  readonly options = input.required<Record<string, ControlOptions>>();
  /** Loại phòng trên Hotel Link, dòng đầu là «Không đồng bộ». */
  readonly choices = input<readonly { id: string; name: string }[]>([]);

  readonly columns: SimpleTableColumn<ChannelRoomMapView>[] = [
    { key: 'roomTypeName', label: 'channel-config.roomType', width: '34%', ellipsis: true },
    { key: 'roomCount', label: 'channel-config.roomCount', width: '14%', type: 'number', decimals: 0 },
    { key: 'code', label: 'channel-config.channelRoom', width: '38%' },
    { key: 'keep', label: 'channel-config.reserveRooms', width: '14%', headerTooltip: 'channel-config.reserveRoomsHint' },
  ];

  readonly trackRow = (_: number, row: ChannelRoomMapView): number => row.roomTypeId;
}
