// channel-order.model.ts — «Đơn từ Hotel Link» (MOD-16 · F-16-06, F-16-07): hình dạng dữ liệu của `api/main/ChannelOrder` (bám DTO / Command của máy chủ) và các mã enum. Không Angular.

export const ORDER_STATUS = { Pending: 0, Applied: 1, NeedAction: 2, Failed: 3, Handled: 4, TestOnly: 5, Ignored: 6, Superseded: 7 } as const;
export const ORDER_TYPE = { New: 1, Modify: 2, Cancel: 3 } as const;
export const RECEIVED_VIA = { Webhook: 1, Schedule: 2, Manual: 3 } as const;
export const ACK_STATE = { Waiting: 0, Acked: 1, NotNeeded: 2 } as const;
export const ORDER_MODE = { Test: 0, Live: 1 } as const;

export const CHANNEL_ORDER_ROLE_ACTIONS = ['Index', 'Detail', 'Pull', 'Handle', 'Overbook'] as const;
export const CHANNEL_ORDER_PAGE_SIZE = 50;
export const CHANNEL_ORDER_PAGE_SIZES = [20, 50, 100];
/** Lý do tối đa (máy chủ: `ChannelOrderRules.ReasonMaxLength`). */
export const REASON_MAX = 200;
export const BOOKING_CODE_MAX = 50;

export interface ChannelOrderDTO {
  id: number;
  code: string;
  otaReference?: string | null;
  source: string | null;
  guestName: string | null;
  status: number;
  type: number;
  reasonCode: string | null;
  reasonShort: string | null;
  reasonMessage: string | null;
  arrivalDate: string;
  departureDate: string;
  roomCount: number;
  roomsText: string | null;
  totalAmount: number;
  currencyCode: string;
  reservationId: number | null;
  reservationCode: string | null;
  receivedAt: string;
  canOverbook: boolean;
}

export interface ChannelOrderExtraDTO { name: string | null; quantity: number | null; amount: number | null; }
export interface ChannelOrderRoomDTO {
  channelRoom: string;
  roomTypeName: string | null;
  quantity: number;
  adults: number;
  children: number;
  babies: number;
  amount: number | null;
}
export interface ChannelOrderNightDTO { date: string; channelRoom: string; price: number | null; }
export interface ChannelOrderEventDTO { createdDate: string; action: string; actionName: string; note: string | null; userName: string | null; }

export interface ChannelOrderDetailDTO extends ChannelOrderDTO {
  receivedVia: number;
  ackState: number;
  ackedAt: string | null;
  appliedAt: string | null;
  phone: string | null;
  email: string | null;
  country: string | null;
  note: string | null;
  personalDataCleared: boolean;
  /** Tiền kênh gửi — chỉ để tham khảo, không ghi vào bill (A-255). */
  deposit?: number | null;
  taxFee?: number | null;
  taxFeeOnArrival?: number | null;
  paymentFee?: number | null;
  discount?: string | null;
  payAtHotel?: string | null;
  extras: ChannelOrderExtraDTO[];
  rooms: ChannelOrderRoomDTO[];
  nights: ChannelOrderNightDTO[];
  events: ChannelOrderEventDTO[];
}

/** Trả về của Thử lại / Áp dù hết phòng: trạng thái sau khi áp và câu lý do. */
export interface ChannelOrderActionDTO { status: number; reasonCode: string | null; reasonMessage: string | null; }
export interface ChannelOrderPullDTO { newOrders: number; busy: boolean; }
export interface ChannelOrderStatusDTO {
  enabled: boolean;
  configured: boolean;
  mode: number;
  lastPullAt: string | null;
  lastPullOk: boolean | null;
  lastPullMessage: string | null;
  pulling: boolean;
  sources: string[];
}

export interface ChannelOrderCountRow { status: number | null; count: number; }

/** Quyền của người đang xem trên từng việc. */
export interface ChannelOrderPerms { detail: boolean; handle: boolean; overbook: boolean; }
