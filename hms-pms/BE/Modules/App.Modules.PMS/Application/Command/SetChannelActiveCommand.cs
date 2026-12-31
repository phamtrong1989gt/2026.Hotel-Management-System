using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>Bật / tắt «Sử dụng Hotel Link».</summary>
public class SetChannelActiveCommand
{
    [Required(ErrorMessage = "Giá trị bật / tắt không được để trống")]
    public bool? Active { get; set; }
}
