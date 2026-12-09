using System.Globalization;
using System.Reflection;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Controllers;
using App.Modules.PMS.Domain;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.Extensions.Primitives;
using Newtonsoft.Json;
using PTCore.AspNetCore.ModelBinders;
using PTCore.Tests.Modules.Identity;

namespace App.Tests.PMS.Modules.StockCount;

/// <summary>
/// Bảng quyền của <see cref="StockCountController"/> (R67; A-132 DEV CHỐT 5, 6, 10 — tên theo tệp luồng §3) + binder dấu phẩy của mọi danh sách trên query (A-131: «0,1» và lặp khoá đều nhận).
/// </summary>
public sealed class StockCountControllersPermissionTests
{
    [Fact]
    public void BangQuyen_StockCount() => ControllerPermissionMap.AssertMatches(typeof(StockCountController), new()
    {
        ["SearchPaged"] = "Index",
        ["Count"] = "Index",
        ["SearchReview"] = "Index",
        ["CountReview"] = "Index",
        ["GetById"] = "Detail",
        ["SearchLines"] = "Detail",
        ["GetFormContext"] = "Index",
        ["SearchProducts"] = "Index",
        ["Create"] = "Create",        // K60
        ["SaveDraft"] = "Edit",       // thao tác con (DEV CHỐT 5)
        ["AddLine"] = "Edit",
        ["AddAllLines"] = "Edit",
        ["RemoveLine"] = "Edit",
        ["RefreshStock"] = "Edit",
        ["Delete"] = "Delete",        // K62
        ["Post"] = "Post",            // K61
        ["ConfirmPost"] = "Post",
        ["Approve"] = "Approve",      // K63
        ["Reject"] = "Reject",        // K64
        ["SetThreshold"] = "Edit",    // StockSetting/Edit (DEV CHỐT 6)
    });

    [Fact]
    public void SetThreshold_QuyenCuaManStockSetting_ConLaiCuaStockCount()
    {
        var endpoints = ControllerPermissionMap.Endpoints(typeof(StockCountController)).ToList();
        Assert.Equal("StockSetting", ControllerPermissionMap.ScreenOf(endpoints.Single(x => x.Name == "SetThreshold")));
        Assert.All(endpoints.Where(x => x.Name != "SetThreshold"), x => Assert.Null(ControllerPermissionMap.ScreenOf(x)));
    }

    [Theory]
    [InlineData(nameof(StockCountSearchPagedCommand.Status), typeof(StockCountSearchPagedCommand), typeof(CommaSeparatedEnumListBinder<EStockCountStatus>))]
    [InlineData(nameof(StockCountSearchPagedCommand.WarehouseId), typeof(StockCountSearchPagedCommand), typeof(CommaSeparatedIntListBinder))]
    [InlineData(nameof(StockCountLineSearchCommand.Result), typeof(StockCountLineSearchCommand), typeof(CommaSeparatedEnumListBinder<EStockCountLineResult>))]
    public void DanhSachTrenQuery_GanBinderDauPhay_VaBoDoiJson(string property, Type command, Type binder)
    {
        var info = command.GetProperty(property)!;
        Assert.Equal(binder, info.GetCustomAttribute<ModelBinderAttribute>()!.BinderType);
        Assert.Equal(typeof(CommaSeparatedListJsonConverter), info.GetCustomAttribute<JsonConverterAttribute>()!.ConverterType);
    }

    [Theory]
    [InlineData("0,1")]
    [InlineData("0", "1")]
    public async Task BinderTrangThai_NhanDauPhayVaLapKhoa(params string[] values)
    {
        var context = Context("Status", values);
        await new CommaSeparatedEnumListBinder<EStockCountStatus>().BindModelAsync(context);
        Assert.Equal([EStockCountStatus.Draft, EStockCountStatus.PendingApproval], ((List<EStockCountStatus>)context.Result.Model!).Distinct().ToList());
    }

    [Fact]
    public async Task BinderKho_NhanDauPhay()
    {
        var context = Context("WarehouseId", ["3,5"]);
        await new CommaSeparatedIntListBinder().BindModelAsync(context);
        Assert.Equal([3, 5], (List<int>)context.Result.Model!);
    }

    private static DefaultModelBindingContext Context(string name, string[] values) => new()
    {
        ModelName = name,
        ValueProvider = new QueryStringValueProvider(BindingSource.Query, new QueryCollection(new Dictionary<string, StringValues> { [name] = new StringValues(values) }), CultureInfo.InvariantCulture),
    };
}
