using System.ComponentModel.DataAnnotations;

namespace FinBridge.ViewModels;

public class ProfileViewModel
{
    [Required(ErrorMessage = "Please enter your full name.")]
    [StringLength(100)]
    [Display(Name = "Full name")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please enter your phone number.")]
    [RegularExpression(
        @"^\+?[0-9]{10,15}$",
        ErrorMessage = "Enter a valid phone number.")]
    [Display(Name = "Phone number")]
    public string PhoneNumber { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please enter your city.")]
    [StringLength(100)]
    public string City { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please enter your address.")]
    [StringLength(300)]
    public string Address { get; set; } = string.Empty;
}