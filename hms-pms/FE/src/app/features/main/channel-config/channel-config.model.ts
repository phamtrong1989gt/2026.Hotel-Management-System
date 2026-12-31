// channel-config.model.ts — hình dạng dữ liệu của `api/main/ChannelConfig` (api.yaml của module): DTO trang, bốn lệnh Lưu và lệnh công tắc.

/** Mức của dải trạng thái (máy chủ tính trên cấu hình ĐÃ LƯU). */
export type ChannelBand = 'off' | 'unset' | 'failed' | 'test' | 'noPush' | 'ok';

export interface ChannelOptionDTO { id: number; name: string; }
export interface ChannelRoomOptionDTO { code: string; name: string; }

export interface ChannelRoomMapRowDTO {
  roomTypeId: number;
  roomTypeName: string;
  roomCount: number;
  channelRoomCode?: string | null;
  channelRoomName?: string | null;
  reserveRooms: number;
}

/** Toàn bộ dữ liệu trang trong một lời gọi; không mang khoá xác thực. */
export interface ChannelConnectionDTO {
  active: boolean;
  available: boolean;
  band: ChannelBand;
  /** Mốc khoá lạc quan của cấu hình, gửi lại NGUYÊN CHUỖI ở bốn lệnh Lưu; null = chưa lưu lần nào. */
  updatedDate?: string | null;
  propertyCode?: string | null;
  hasAuthKey: boolean;
  authKeyUnreadable: boolean;
  mode: number;
  lastAuthOk?: boolean | null;
  pushEnabled: boolean;
  pushIntervalMinutes: number;
  pushDays: number;
  pullEnabled: boolean;
  pullIntervalMinutes: number;
  pullLookbackDays: number;
  lastPushAt?: string | null;
  lastPushOk?: boolean | null;
  lastPushCells?: number | null;
  lastPushMessage?: string | null;
  lastPullAt?: string | null;
  lastPullOk?: boolean | null;
  lastPullOrders?: number | null;
  lastPullMessage?: string | null;
  lastOrderAt?: string | null;
  webhookUrl?: string | null;
  webhookHidden: boolean;
  bookingStatusId?: number | null;
  partnerId?: number | null;
  paymentId?: number | null;
  roomTypes: ChannelRoomMapRowDTO[];
  channelRooms: ChannelRoomOptionDTO[];
  bookingStatuses: ChannelOptionDTO[];
  partners: ChannelOptionDTO[];
  payments: ChannelOptionDTO[];
}

/** Mốc đã nạp đi kèm mọi lệnh Lưu. */
export interface ChannelStamped { expectedUpdatedDate: string | null; }

export interface SaveChannelConnectionPayload extends ChannelStamped { propertyCode: string; authKey: string | null; mode: number; }
export interface ChannelRoomMapLinePayload { roomTypeId: number; channelRoomCode: string | null; reserveRooms: number | null; }
export interface SaveChannelRoomMapPayload extends ChannelStamped { lines: ChannelRoomMapLinePayload[]; }
export interface SaveChannelDefaultsPayload extends ChannelStamped { bookingStatusId: number; partnerId: number; paymentId: number; }
export interface SaveChannelSchedulePayload extends ChannelStamped {
  pushEnabled: boolean;
  pushIntervalMinutes: number;
  pushDays: number;
  pullEnabled: boolean;
  pullIntervalMinutes: number;
  pullLookbackDays: number;
}
