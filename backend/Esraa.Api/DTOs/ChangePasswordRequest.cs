using System.ComponentModel.DataAnnotations;
namespace Esraa.Api.DTOs;

public class ChangePasswordRequest
{
    [Required] public string CurrentPassword { get; set; } = "";
    [Required] public string NewPassword { get; set; } = "";
}
