using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;
using VanSpeedLogistics.Models;

namespace VanSpeedLogistics.Controllers;

// [Authorize(Roles = "Manager")] // Descomente isto após recuperar o acesso!
public class AdminController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;
    
    public AdminController(UserManager<ApplicationUser> userManager)
    {
        _userManager = userManager;
    }
    
    [HttpGet]
    public IActionResult ResetPassword()
    {
        return View();
    }
    
    [HttpPost]
    [ValidateAntiForgeryToken] // Adicionado para segurança extra contra CSRF
    public async Task<IActionResult> ResetPassword(AdminResetViewModel model)
    {
        // CORREÇÃO: Devemos prosseguir apenas se o modelo for VÁLIDO (!)
        if (!ModelState.IsValid)
        {
            return View(model);
        }
        
        var user = await _userManager.FindByEmailAsync(model.Email);

        if (user == null)
        {
            ModelState.AddModelError(string.Empty, "User not found.");
            return View(model);
        }
        
        // Remove a senha antiga e adiciona a nova gerando o Hash nativo do Railway
        await _userManager.RemovePasswordAsync(user);
        var result = await _userManager.AddPasswordAsync(user, model.NewPassword);

        if (result.Succeeded)
        {
            await _userManager.UpdateSecurityStampAsync(user);
            TempData["SuccessMessage"] = $"Password for {model.Email} has been changed successfully!";
            return RedirectToAction("ResetPassword");
        }
        
        foreach (var error in result.Errors)
        {
            ModelState.AddModelError(string.Empty, error.Description);
        }

        return View(model);
    }
}