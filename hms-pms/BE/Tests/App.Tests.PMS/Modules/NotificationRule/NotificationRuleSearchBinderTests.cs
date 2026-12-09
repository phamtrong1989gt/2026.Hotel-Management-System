using System.Globalization;
using System.Reflection;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.Extensions.Primitives;
using Rig = App.Tests.PMS.Modules.NotificationRule.NotificationRuleRig;

namespace App.Tests.PMS.Modules.NotificationRule;

/// <summary>
/// Bind THẬT ô lọc chọn nhiều trên query (A-140 C4; khuôn ComplaintSearchBinderTests): <c>?TriggerCode=1,2</c> và <c>?Channel=0,1</c> đi qua ĐÚNG bộ ghép khai trên thuộc tính của
/// <see cref="NotificationRuleSearchPagedCommand"/> (đọc <c>[ModelBinder]</c> bằng phản chiếu — bỏ thuộc tính ⇒ test ĐỎ), rồi danh sách đã ghép lọc đúng ở dịch vụ (Loại lưu dạng chuỗi mã).
/// </summary>
public sealed class NotificationRuleSearchBinderTests : IDisposable
{
    private readonly Rig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    /// <summary>«?TriggerCode=1,2» ⇒ [Đặt phòng thành công, Nhắc Check-in] ⇒ hai quy tắc tương ứng; quy tắc Chào mừng bị loại.</summary>
    [Fact]
    public async Task TriggerCode_1_2_BindThat_LocDung()
    {
        var (booking, _) = _rig.SeedPair(1);
        var (reminder, _) = _rig.SeedPair(1, ENotificationTriggerCode.CheckInReminder, leadOffset: 1);
        _rig.SeedPair(1, ENotificationTriggerCode.WelcomeCheckIn);

        var bound = await BindAsync<ENotificationTriggerCode>(nameof(NotificationRuleSearchPagedCommand.TriggerCode), "1,2");

        bound.Should().Equal(ENotificationTriggerCode.BookingConfirmed, ENotificationTriggerCode.CheckInReminder);
        (await IdsAsync(new NotificationRuleSearchPagedCommand { TriggerCode = bound })).Should().BeEquivalentTo([booking, reminder]);
    }

    /// <summary>«?Channel=0,1» ⇒ [Email, SMS] ⇒ cả hai quy tắc; «?Channel=1» ⇒ chỉ quy tắc SMS.</summary>
    [Fact]
    public async Task Channel_0_1_BindThat_LocDung()
    {
        var (email, _) = _rig.SeedPair(1, ENotificationTriggerCode.WelcomeCheckIn);
        var (sms, _) = _rig.SeedPair(1, ENotificationTriggerCode.CheckOutReminder, ENotificationChannel.Sms, leadOffset: 60);

        var both = await BindAsync<ENotificationChannel>(nameof(NotificationRuleSearchPagedCommand.Channel), "0,1");
        var smsOnly = await BindAsync<ENotificationChannel>(nameof(NotificationRuleSearchPagedCommand.Channel), "1");

        both.Should().Equal(ENotificationChannel.Email, ENotificationChannel.Sms);
        (await IdsAsync(new NotificationRuleSearchPagedCommand { Channel = both })).Should().BeEquivalentTo([email, sms]);
        (await IdsAsync(new NotificationRuleSearchPagedCommand { Channel = smsOnly })).Should().Equal(sms);
    }

    /// <summary>
    /// Ô lọc «Mẫu» có trần 500 mẫu khớp (theo Mã): 501 mẫu khớp ⇒ quy tắc của mẫu thứ 501 không vào kết quả và có ĐÚNG MỘT cảnh báo kỹ thuật; 500 mẫu (chưa vượt) ⇒ đủ kết quả, không cảnh báo (A-140).
    /// </summary>
    [Fact]
    public async Task OLocMau_ChamTran500_CatVaCanhBao_ChuaChamThiKhong()
    {
        var first = _rig.SeedTemplate(1, code: "ZZ_0001");
        for (var i = 2; i <= 500; i++)
            _rig.SeedTemplate(1, code: $"ZZ_{i:0000}");
        var inside = _rig.SeedRule(1, "EV-01", ENotificationChannel.Email, first);

        var atCap = _rig.Request();
        var full = await atCap.Service.SearchPagedAsync(new NotificationRuleSearchPagedCommand { TemplateText = "ZZ_" });
        full.Data!.Select(x => x.Id).Should().Equal(inside);
        atCap.ServiceLog.Entries.Count(e => e.Level == Microsoft.Extensions.Logging.LogLevel.Warning).Should().Be(0, "đúng 500 mẫu chưa vượt trần");

        var beyond = _rig.SeedTemplate(1, code: "ZZ_0501");
        var cut = _rig.SeedRule(1, "EV-01", ENotificationChannel.Sms, beyond);
        var overCap = _rig.Request();
        var page = await overCap.Service.SearchPagedAsync(new NotificationRuleSearchPagedCommand { TemplateText = "ZZ_" });

        page.Data!.Select(x => x.Id).Should().Equal(inside).And.NotContain(cut);
        overCap.ServiceLog.Entries.Count(e => e.Level == Microsoft.Extensions.Logging.LogLevel.Warning && e.Message.Contains("500")).Should().Be(1);
    }

    private async Task<List<int>> IdsAsync(NotificationRuleSearchPagedCommand command)
    {
        var response = await _rig.Request().Service.SearchPagedAsync(command);
        response.Status.Should().BeTrue(response.Message);
        return response.Data!.Select(x => x.Id).ToList();
    }

    /// <summary>Hàm làm gì: ghép giá trị query <paramref name="raw"/> bằng bộ ghép KHAI TRÊN thuộc tính <paramref name="property"/> của lệnh tìm. Trả về: danh sách enum đã ghép. Tác dụng phụ: không.</summary>
    private static async Task<List<T>> BindAsync<T>(string property, string raw)
    {
        var attribute = typeof(NotificationRuleSearchPagedCommand).GetProperty(property)!.GetCustomAttribute<ModelBinderAttribute>();
        attribute.Should().NotBeNull($"{property} phải khai bộ ghép danh sách — thiếu thì «?{property}=0,1» không vào lệnh tìm");
        var binder = (IModelBinder)Activator.CreateInstance(attribute!.BinderType!)!;
        var query = new QueryCollection(new Dictionary<string, StringValues> { [property] = new StringValues(raw) });
        var context = new DefaultModelBindingContext
        {
            ModelName = property,
            ValueProvider = new QueryStringValueProvider(BindingSource.Query, query, CultureInfo.InvariantCulture),
        };
        await binder.BindModelAsync(context);
        context.Result.IsModelSet.Should().BeTrue();
        return (List<T>)context.Result.Model!;
    }
}
