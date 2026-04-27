using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using APIWorkKurs.Contexts;
using APIWorkKurs.Models;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace APIWorkKurs.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        private static readonly Dictionary<string, string> _codes = new Dictionary<string, string>();

        public AuthController(ApplicationDbContext context)
        {
            _context = context;
        }

        // POST: api/auth/send-code
        [HttpPost("send-code")]
        public IActionResult SendCode([FromBody] SendCodeRequest request) //на продакшн сервере должен быть сервис отправки смс, например sms.ru
        {
            var phone = request.Phone;

            var code = "123456"; // тестовый код

            _codes[phone] = code;

            // Удаляем код через 5 минут
            Task.Delay(TimeSpan.FromMinutes(5)).ContinueWith(_ => _codes.Remove(phone));

            Console.WriteLine($"Код для {phone}: {code}");

            return Ok(new { message = "Код отправлен", debugCode = code });
        }

        // POST: api/auth/verify-code
        [HttpPost("verify-code")]
        public async Task<IActionResult> VerifyCode([FromBody] VerifyCodeRequest request)
        {
            var phone = request.Phone;
            var code = request.Code;

            if (!_codes.ContainsKey(phone) || _codes[phone] != code)
                return BadRequest(new { message = "Неверный код" });

            var client = await _context.clients
                .FirstOrDefaultAsync(c => c.phone == phone);

            if (client == null)
            {
                client = new Clients
                {
                    phone = phone,
                    clientFIO = phone == "+79999999999" ? "Администратор" : "Гость",
                    email = ""
                };
                _context.clients.Add(client);
                await _context.SaveChangesAsync();
            }

            string role = phone == "+79999999999" ? "Administrator" : "Client";

            var claims = new List<Claim>
            {
              new Claim(ClaimTypes.NameIdentifier, client.clientId.ToString()),
              new Claim(ClaimTypes.MobilePhone, phone),
              new Claim("ClientId", client.clientId.ToString()),
              new Claim(ClaimTypes.Role, role)  
            };

            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            var principal = new ClaimsPrincipal(identity);

            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal);

            _codes.Remove(phone);

            return Ok(new
            {
                success = true,
                clientId = client.clientId,
                role = role,
                message = "Вход выполнен"
            });
        }

        // GET: api/auth/me
        [HttpGet("me")]
        public IActionResult GetCurrentUser()
        {
            if (!User.Identity.IsAuthenticated)
                return Unauthorized(new { message = "Не авторизован" });

            var clientId = User.FindFirst("ClientId")?.Value;
            var phone = User.FindFirst(ClaimTypes.MobilePhone)?.Value;

            return Ok(new
            {
                clientId = clientId,
                phone = phone,
                isAuthenticated = true
            });
        }

        // POST: api/auth/logout
        [HttpPost("logout")]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return Ok(new { message = "Выход выполнен" });
        }
    }

    // DTO-классы
    public class SendCodeRequest
    {
        public string Phone { get; set; } = string.Empty;
    }

    public class VerifyCodeRequest
    {
        public string Phone { get; set; } = string.Empty;
        public string Code { get; set; } = string.Empty;
    }
}