using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;
namespace VanSpeedLogistics.Models;

public class ApplicationUser : IdentityUser
{
    public string FullName {get; set;} = string.Empty;
    
    // O campo IsActive vai controlar o acesso de quem pode ou não acessar o sistema.
    // Para que o usuário não sejam criado como bloqueados, todos naceram como true.
    public bool IsActive {get; set;} = true;
    
    
    // O Campo DriverCode armazena o código operacional (ex: L04, L15).  
    // O campo 'string?' (com interrogação) em caso do dado não ser preenchido ou alterado quando for associado.
    [MaxLength(20)]
    public string? DriverCode{get; set;}
    
    // LicensePlate armazena a placa da Van que o motorista está utilizando.
    // Assim como campo DriverCode esse também será opcional.
    [MaxLength(15)]
    public string? LicensePlate{get; set;}
    
    
    // UpdatedAt serve para auditoria. Toda vez que mudar algo no perfil, 
    // será registrado o momento exato para saber quão atualizada está a informação.
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}