using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;
using VanSpeedLogistics.Models;

namespace VanSpeedLogistics.Controllers;


// Nota: O atributo [Authorize] não será implementado temporariamente para 
// que consiga acessar em produção e resetar o Peter Parker.
public class AdminController : Controller
{
    //Variável criada para armazenar o motor de usuários
    private readonly UserManager<ApplicationUser> _userManager;
    
    //Construtor: Aqui o ASP.NET entrega o UserManager
    public AdminController(UserManager<ApplicationUser> userManager)
    {
        _userManager = userManager;
    }
    
    [HttpGet]
    public IActionResult ResetPassword()
    {
        return View();
    }
    
    //POST, nesta etapa do código estou recebendo os dados do formulário
    [HttpPost]
    public async Task<IActionResult> ResetPassword(AdminResetViewModel model)
    {
        //1. validando se o formulário segue as regas da ViewModel
        if (ModelState.IsValid)
        {
            return View(model);
        }
        
        //2. Busca o usuário no banco de dados pelo e-mail
        var user = await _userManager.FindByEmailAsync(model.Email);

        if (user == null)
        {
            ModelState.AddModelError(string.Empty, "User not found");
            return View(model);
        }
        
        //3. Removendo a senha antiga
        // Nessa etapa apenas removo a senha não checo se ouve tentativar de longin
        await _userManager.RemovePasswordAsync(user);
        
        
        //4. Adiciona a nova senha e faz como o sistema gere a hash
        var result = await _userManager.AddPasswordAsync(user, model.NewPassword);

        if (result.Succeeded)
        {
            // 5. Atualiza o selo de segurança para derrubar seções antigas.
            await _userManager.UpdateSecurityStampAsync(user);
            
            TempData["SuccessMessage"] = $"Your password {model.Email} has been changed successfully!";
            
            return RedirectToAction("ResetPassword");
        }
        
        //6. Se algo deu errado (ex: senha curta)
        foreach (var error in result.Errors)
        {
            ModelState.AddModelError(string.Empty, error.Description);
        }
        return View(model);
    }
}