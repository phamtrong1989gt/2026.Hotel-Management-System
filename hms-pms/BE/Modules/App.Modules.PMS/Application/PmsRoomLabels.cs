using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;

namespace App.Modules.PMS.Application;

/// <summary>
/// Tên đọc được của phòng trong đơn cho câu trả người dùng và nhật ký thao tác (A-238, K1-10): Id dòng phòng ⇒ số phòng; chưa xếp phòng ⇒ «chưa xếp (tên loại phòng)».
/// Folio ⇒ «Folio phòng 101» / «sổ quỹ chung». Dựng MỘT lần cho một đơn (đọc theo lô), không đọc trong vòng lặp.
/// </summary>
public sealed class PmsRoomLabels
{
    private readonly IReadOnlyDictionary<int, string> _labels;

    public PmsRoomLabels(IReadOnlyDictionary<int, string> labels) => _labels = labels;

    /// <summary>Không có dữ liệu phòng: mọi dòng phòng hiện «chưa xếp».</summary>
    public static PmsRoomLabels Empty { get; } = new(new Dictionary<int, string>());

    /// <summary>Đọc số phòng và (chỉ khi có dòng chưa xếp) tên loại phòng — tối đa hai truy vấn.</summary>
    public static async Task<PmsRoomLabels> LoadAsync(IEnumerable<ReservationRoom> rooms, IRoomRepository roomRepository, IRoomTypeRepository? roomTypes, CancellationToken ct)
    {
        var list = rooms.ToList();
        var roomIds = list.Where(x => x.RoomId != null).Select(x => x.RoomId!.Value).Distinct().ToList();
        var codes = roomIds.Count == 0 ? [] : (await roomRepository.GetAllAsync(x => roomIds.Contains(x.Id), ct)).ToDictionary(x => x.Id, x => x.Code);
        var typeIds = list.Where(x => x.RoomId == null || !codes.ContainsKey(x.RoomId.Value)).Select(x => x.RoomTypeId).Distinct().ToList();
        var types = typeIds.Count == 0 || roomTypes is null ? [] : (await roomTypes.GetAllAsync(x => typeIds.Contains(x.Id), ct)).ToDictionary(x => x.Id, x => x.Name);
        return new PmsRoomLabels(list.ToDictionary(x => x.Id, x => LabelOf(x.RoomId is { } id ? codes.GetValueOrDefault(id) : null, types.GetValueOrDefault(x.RoomTypeId))));
    }

    /// <summary>Nhãn của một phòng: số phòng, hoặc «chưa xếp (loại phòng)».</summary>
    public static string LabelOf(string? roomCode, string? typeName)
        => !string.IsNullOrEmpty(roomCode) ? roomCode : typeName is null ? "chưa xếp" : $"chưa xếp ({typeName})";

    /// <summary>Nhãn của dòng phòng.</summary>
    public string Label(int reservationRoomId) => _labels.GetValueOrDefault(reservationRoomId) ?? "chưa xếp";

    /// <summary>«phòng 101».</summary>
    public string Room(int reservationRoomId) => "phòng " + Label(reservationRoomId);

    /// <summary>Tên Folio giữa câu: «Folio phòng 101» / «sổ quỹ chung».</summary>
    public string Folio(int? reservationRoomId) => reservationRoomId is { } id ? "Folio " + Room(id) : PmsText.MainFundInline;

    /// <summary>Tên Folio đứng đầu dòng / một ô: «Folio phòng 101» / «Sổ quỹ chung».</summary>
    public string FolioTitle(int? reservationRoomId) => reservationRoomId is { } id ? "Folio " + Room(id) : PmsText.MainFund;

    /// <summary>Giá trị cột «Folio» của bảng: số phòng / «Sổ quỹ chung».</summary>
    public string FolioColumn(int? reservationRoomId) => reservationRoomId is { } id ? Label(id) : PmsText.MainFund;
}
