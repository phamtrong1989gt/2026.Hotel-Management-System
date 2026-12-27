// parts/hotel-setup-links.ts — lối tắt của thẻ «Thiết lập tiếp theo»: các màn dựng tiếp sau khi có khách sạn, theo đúng thứ tự làm. Trang thật lọc theo quyền; bản mẫu dùng nguyên danh sách.

/** Lối tắt tới một màn thiết lập riêng của khách sạn. */
export interface HotelSetupLink {
  /** Phần cuối đường dẫn `/manage/{vai trò}/{path}` (`main.routes.ts`). */
  path: string;
  /** Tên màn trong bảng quyền — chỉ hiện nút khi người dùng có quyền xem màn đó. */
  module: string;
  labelKey: string;
  icon: string;
}

export const HOTEL_SETUP_LINKS: readonly HotelSetupLink[] = [
  { path: 'zone', module: 'Zone', labelKey: 'hotel.next.zone', icon: 'map' },
  { path: 'floor', module: 'Floor', labelKey: 'hotel.next.floor', icon: 'layers' },
  { path: 'room-type', module: 'RoomType', labelKey: 'hotel.next.roomType', icon: 'bed' },
  { path: 'room', module: 'Room', labelKey: 'hotel.next.room', icon: 'meeting_room' },
  { path: 'service-type', module: 'ServiceType', labelKey: 'hotel.next.serviceType', icon: 'room_service' },
  { path: 'service', module: 'Service', labelKey: 'hotel.next.service', icon: 'local_laundry_service' },
];
