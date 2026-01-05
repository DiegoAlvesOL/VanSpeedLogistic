using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VanSpeedLogistics.Models;
using VanSpeedLogistics.Models.ViewModels;
using System.Globalization;


namespace VanSpeedLogistics.Controllers;


/// <summary>
/// Controller responsável pela gestão administrativa dos motoristas.
/// Separado do ManagerController para seguir o princípio de responsabilidade única.
/// </summary>
[Authorize(Roles = "Manager")]
public class DriverController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;

    public DriverController(UserManager<ApplicationUser> userManager)
    {
        _userManager = userManager;
    }
    

    /// <summary>
    /// Lista todos os motoristas com suporte a busca por nome ou código.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Index(string? searchString)
    {
        // Query base de usuários
        var usersQuery = _userManager.Users;
        
        // Filtro de busca (Nome ou DriverCode)
        if (!string.IsNullOrEmpty(searchString))
        {
            usersQuery = usersQuery.Where(u =>
                u.FullName.Contains(searchString) ||
                u.DriverCode.Contains(searchString));
        }
        
        // Metodo que realiza a consulta trasendo os dados ordenados.
        var drivers = await usersQuery
            .OrderBy(u => u.FullName)
            .ToListAsync();
        
        return View(drivers);
    }

    /// <summary>
    /// Action Manage (GET): Exibe os detalhes de um motorista específico e as opções de gestão.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Manage(string id)
    {
        // Validação de segurança para ID nulo ou vazio
        if (string.IsNullOrEmpty(id)) 
        {
            return NotFound();
        }
        //Busca o usuário pelo ID (GUID no Identity)
        var driver = await _userManager.FindByIdAsync(id);

        if (driver == null)
        {
            return NotFound();
        }
        
        // Mapeamento manual transformando ApplicationUser em DriverManagementViewModel
        // Isso garante que a View receba exatamente o que precisa
        var viewModel = new DriverManagementViewModel()
        {
            UserId = driver.Id,
            FullName = driver.FullName,
            Email = driver.Email,
            DriverCode = driver.DriverCode,
            LicensePlate = driver.LicensePlate,
            IsActive = driver.IsActive,
            UpdatedAt = driver.UpdatedAt,
            SecurityStamp = driver.SecurityStamp,
        };
        
        return View(viewModel);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateDriver(DriverManagementViewModel model)
    {
        // 1. Nessa etapa estou buscando os dados originais no banco para garantir integridade
        var driver = await _userManager.FindByIdAsync(model.UserId);

        if (driver == null)
        {
            return NotFound();
        }
        
        // Ajuste na formatação dos dados capturados, a ideia é prvinir problemas de digitação que possam causar problemas.
        var driverCodeUpper = model.DriverCode? .Trim().ToUpper() ?? string.Empty;
        var textInfo = CultureInfo.CurrentCulture.TextInfo;
        var fullNameTitleCase = textInfo.ToTitleCase(model.FullName?.Trim().ToLower() ?? string.Empty);
        var licensePlateUpper = model.LicensePlate?.Trim().ToUpper();
        
        
        // 2. Validação de Regra de Negócio: DriverCode único
        // Verificamos se já existe outro usuário com o mesmo código
        var codeExists = await _userManager.Users
            .AnyAsync(u => u.DriverCode == model.DriverCode && u.Id != model.UserId);

        if (codeExists)
        {
            // Se houver esse erro, retornamos para a mesma View de gestão para exibir o erro
            ModelState.AddModelError("DriverCode", "This Driver Code is already in use by another employee.");

            model.IsActive = driver.IsActive;
            model.Email = driver.Email;
            model.UpdatedAt = driver.UpdatedAt;
            model.SecurityStamp = driver.SecurityStamp;
            
            return View("Manage", model);
        }
        // 3. Atualização seletiva, para evitar Over-posting
        driver.FullName = fullNameTitleCase;
        driver.DriverCode = driverCodeUpper;
        driver.LicensePlate = licensePlateUpper;
        driver.UpdatedAt = DateTime.UtcNow;
        
        // 4. Persistência no Banco de dados via Identity
        var result = await _userManager.UpdateAsync(driver);

        if (result.Succeeded)
        {
            // TempData sobrevive a um redirecionamento (diferente de ViewBag)
            TempData["SuccessMessage"] = $"The data for employee {driver.FullName} has been successfully updated!";
            return RedirectToAction(nameof(Manage), new { id = driver.Id });
        }
        
        // Caso ocorra erro no Identity (ex: validação de email)
        foreach (var error in result.Errors)
        {
            ModelState.AddModelError(string.Empty, error.Description);
        }
        return View("Manage", model);
    }

    /// <summary>
    /// Este método serve para resetar a senha do usuário.
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ResetDriverPassword(string id)
    {
        if (string.IsNullOrEmpty(id))
        {
            return NotFound();
        }

        var driver = await _userManager.FindByIdAsync(id);
        if (driver == null)
        {
            return NotFound();
        }

        // 1. Remove a senha atual independente de qual seja 
        var removeResult = await _userManager.RemovePasswordAsync(driver);
        
        if (removeResult.Succeeded)
        {
            // 2. Adiciona a nova senha padrão definida pela VanSpeed
            var addResult = await _userManager.AddPasswordAsync(driver, "VanSpeed@2025");

            if (addResult.Succeeded)
            {
                TempData["SuccessMessage"] =
                    $"The Password for employee {driver.FullName} has been successfully reset!";
                return RedirectToAction(nameof(Manage), new { id = driver.Id });
            }
        }

        TempData["ErrorMessage"] = "Error while attempting to reset the driver's password.";
        return RedirectToAction(nameof(Manage), new { id = driver.Id });
    }

    /// <summary>
    /// Action ToggleStatus: Inverte o status de atividade do motorista.
    /// Caso seja um bloqueio, renomeia esse método vai alterar o DriverCode.
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleStatus(string id)
    {
        if (string.IsNullOrEmpty(id))
        {
            return NotFound();
        }
        
        // 1. Bus o motorista no banco via UserManager
        var driver = await _userManager.FindByIdAsync(id);

        if (driver == null)
        {
            return NotFound();
        }
        
        // Invertendo o boolean IsActive

        driver.IsActive = !driver.IsActive;
        driver.UpdatedAt = DateTime.UtcNow;
        
        // 2. A Lógica só executa no momento do bloqueio.

        if (!driver.IsActive)
        {
            // Captura da data atual para atualizar no DriverCode
            string dateSuffix = DateTime.Now.ToString("yyyymmdd");
            
            // Renomeia o campo DriverCode para o formato DriverCode + INACTIVE - data atual (Ex: L04 -> L04-INACTIVE-20250105)
            driver.DriverCode = $"{driver.DriverCode}-INACTIVE-{dateSuffix}";
            
            // Instrução de bloqueio 
            // Measmo que o usuário esteja logado, o Identity invalidará o cookie do usuário logado.

            await _userManager.UpdateSecurityStampAsync(driver);
        }
        
        // 3. Persistencia dos dados no banco via Identity
        var result = await _userManager.UpdateAsync(driver);

        if (result.Succeeded)
        {
            string statusLabel = driver.IsActive ? "Active" : "Blocked";
            TempData["SuccessMessage"] = $"Driver {driver.FullName} has been successfully {statusLabel}.";
        }
        else
        {
            TempData["ErrorMessage"] = "Error when attempting to change driver status.";
        }
        // Redireciona de volta para a tela de gestão do motorista
        return RedirectToAction(nameof(Manage), new { id = driver.Id });
    }
}