namespace VanSpeedLogistics.Models.ViewModels;


public class DriverManagementViewModel
{
    public string UserId { get; set; }
    public string Email { get; set; }
    public string SecurityStamp { get; set; }
    
    
    // Dados do motorista Sincronizado com SQL e ApplicationUser
    public string FullName { get;  set; }
    public string DriverCode { get; set; }
    public string LicensePlate { get; set; }
    public bool IsActive { get; set; }
    public DateTime UpdatedAt { get; set; }
    
    // Lógica de UI: Helpers para não sujar o HTML com IFs complexos
    public string StatusLabel => IsActive ? "Account Active" : "Account Deactivated";
    public string StatusClasses =>  IsActive ? "bg-green-100 text-green-800 border-green-200" :
        "bg-red-100 text-red-800 border-red-200";
    
    public string ActionButtonClasses => IsActive ? "border-red-100 hover:bg-red-50 text-red-600" :
        "border-green-100 hover:bg-green-50 text-green-600";
}