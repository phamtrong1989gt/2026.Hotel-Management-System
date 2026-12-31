// channel-sync.model.ts — kiểu dữ liệu của màn «Đồng bộ phòng trống» và «Nhật ký Hotel Link», theo DTO máy chủ (api/main/ChannelSync). Ngày là chuỗi ISO máy chủ trả.

export const SYNC_OP = { Push: 1, Receive: 2, Ack: 3, Catalog: 4 } as const;
export const SYNC_RESULT = { Success: 1, Failed: 2, Test: 3 } as const;

export const SYNC_RESULT_PILL = {
  [SYNC_RESULT.Success]: { text: 'Thành công', textKey: 'channel-sync.results.1', icon: 'task_alt', color: 'success' as const },
  [SYNC_RESULT.Failed]: { text: 'Lỗi', textKey: 'channel-sync.results.2', icon: 'error', color: 'error' as const },
  [SYNC_RESULT.Test]: { text: 'Chạy thử', textKey: 'channel-sync.results.3', icon: 'science', color: 'info' as const },
};

/** `ChannelSyncBoardDTO.notReady`. */
export const NOT_READY = { Off: 'OFF', NoMap: 'NO_MAP', NoDate: 'NO_SYSTEM_DATE' } as const;
/** `field` của câu từ chối khi Hotel Link đang tắt / chưa cấu hình / khoá bị từ chối. */
export const FIELD_NOT_READY = 'NOT_READY';

export const CHANNEL_SYNC_ROLE_ACTIONS = ['Index', 'Detail', 'Push'] as const;

export interface ChannelSyncCellDTO {
  date: string;
  free: number;
  base: number;
  blocked: number;
  held: number;
  channelHold: number;
}

export interface ChannelSyncRoomDTO {
  roomTypeId: number;
  roomTypeName: string;
  channelName: string;
  total: number;
  reserve: number;
  inactive: boolean;
  cells: ChannelSyncCellDTO[];
}

export interface ChannelSyncStatusDTO {
  authOk: boolean | null;
  pushEnabled: boolean;
  pushIntervalMinutes: number;
  autoAt: string | null;
  autoOk: boolean | null;
  autoCells: number;
  autoMessage: string | null;
  autoOverdue: boolean;
  pullAt: string | null;
  pullOk: boolean | null;
  pullOrders: number;
  pullStale: boolean;
  manual: { at: string; user: string; cells: number; result: number } | null;
}

export interface ChannelSyncBoardDTO {
  notReady: string | null;
  mode: number;
  systemDate: string;
  from: string;
  to: string;
  /** Đêm cuối được đẩy theo «Số ngày đẩy trước»; ô sau ngày này khoá. */
  pushUntil: string;
  rooms: ChannelSyncRoomDTO[];
  unmapped: string[];
  status: ChannelSyncStatusDTO;
}

export interface ChannelSyncHeldDTO {
  roomTypeId: number;
  date: string;
  channel: number | null;
  error: string | null;
}

export interface ChannelSyncReadDTO {
  readAt: string;
  /** Chỉ đọc được một phần; null = đọc đủ. */
  warning: string | null;
  cells: ChannelSyncHeldDTO[];
}

export interface ChannelSyncHoldDTO {
  id: number;
  room: string;
  code: string;
  guest: string | null;
  from: string;
  to: string | null;
  status: number;
  channelOrder: boolean;
}

export interface ChannelSyncHoldsDTO {
  total: number;
  blocked: number;
  held: number;
  channelHold: number;
  free: number;
  reserve: number;
  base: number;
  rows: ChannelSyncHoldDTO[];
}

export interface ChannelSyncPushCell {
  roomTypeId: number;
  date: string;
  quantity: number;
}

export type ChannelSyncPushState = 'pushed' | 'matched' | 'rejected' | 'notSent' | 'tested';

export interface ChannelSyncPushCellDTO {
  roomTypeId: number;
  date: string;
  state: ChannelSyncPushState;
  channel: number | null;
  message: string | null;
}

export interface ChannelSyncPushDTO {
  test: boolean;
  pushed: number;
  matched: number;
  rejected: number;
  notSent: number;
  tested: number;
  /** Câu chung của lượt đẩy không trọn; null = lý do ở từng ô. */
  warning: string | null;
  cells: ChannelSyncPushCellDTO[];
}

export interface ChannelSyncLogDTO {
  id: number;
  at: string;
  op: number;
  user: string;
  range: string;
  cells: number;
  result: number;
  message: string | null;
}

export interface ChannelSyncLogDetailDTO extends ChannelSyncLogDTO {
  requestPayload: string | null;
  responsePayload: string | null;
}

export interface ChannelSyncLogUserDTO {
  id: number;
  name: string;
}
