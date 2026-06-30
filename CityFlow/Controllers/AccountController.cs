using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using CityFlow.Models;
using Microsoft.EntityFrameworkCore;

namespace CityFlow.Controllers
{
    /// <summary>
    /// Controlador de autenticación. Gestiona login y logout del administrador.
    /// Usa cookie de sesión con el esquema "CityFlowCookie" configurado en Program.cs.
    /// </summary>
    public class AccountController : Controller
    {
        private readonly AppDbContext _db;
        public AccountController(AppDbContext db) => _db = db;

        /// <summary>
        /// Muestra el formulario de login. Si ya está autenticado, redirige al home
        /// para evitar mostrar el login a un admin con sesión activa.
        /// </summary>
        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            if (User.Identity?.IsAuthenticated == true)
                return RedirectToAction("Index", "Home");
            ViewBag.ReturnUrl = returnUrl;
            return View();
        }

        /// <summary>
        /// Verifica las credenciales comparando el hash SHA-256 de la contraseña ingresada
        /// contra el hash almacenado en BD. Si son correctas, crea la cookie de sesión
        /// con el rol "Admin" y redirige a la URL original o al home.
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> Login(string username, string password, string? returnUrl = null)
        {
            var hash = AppUser.Hash(password);
            var user = await _db.Users.FirstOrDefaultAsync(u =>
                u.Username == username && u.PasswordHash == hash);

            if (user == null)
            {
                ViewBag.Error = "Usuario o contraseña incorrectos.";
                ViewBag.ReturnUrl = returnUrl;
                return View();
            }

            // Crear los claims del usuario: nombre e rol Admin
            var claims = new List<Claim>
            {
                new(ClaimTypes.Name, user.Username),
                new(ClaimTypes.Role, "Admin")
            };
            var identity  = new ClaimsIdentity(claims, "CityFlowCookie");
            var principal = new ClaimsPrincipal(identity);
            await HttpContext.SignInAsync("CityFlowCookie", principal);

            return Redirect(returnUrl ?? "/");
        }

        /// <summary>Invalida la cookie de sesión y redirige al home.</summary>
        [HttpPost]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync("CityFlowCookie");
            return RedirectToAction("Index", "Home");
        }
    }
}
