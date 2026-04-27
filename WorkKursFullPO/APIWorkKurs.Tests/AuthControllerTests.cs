using APIWorkKurs.Controllers;
using APIWorkKurs.Contexts;
using APIWorkKurs.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Moq;
using System.Security.Claims;
using System.Text.Json;
using Xunit;

namespace APIWorkKurs.Tests
{
    public class AuthControllerTests
    {
        private readonly ApplicationDbContext _context;
        private readonly AuthController _controller;

        public AuthControllerTests()
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(databaseName: "TestAuthDb_" + Guid.NewGuid())
                .Options;
            _context = new ApplicationDbContext(options);

            var authServiceMock = new Mock<IAuthenticationService>();
            authServiceMock
                .Setup(x => x.SignInAsync(
                    It.IsAny<HttpContext>(),
                    It.IsAny<string>(),
                    It.IsAny<ClaimsPrincipal>(),
                    It.IsAny<AuthenticationProperties>()))
                .Returns(Task.CompletedTask);

            var serviceProvider = new Mock<IServiceProvider>();
            serviceProvider
                .Setup(x => x.GetService(typeof(IAuthenticationService)))
                .Returns(authServiceMock.Object);

            _controller = new AuthController(_context)
            {
                ControllerContext = new ControllerContext
                {
                    HttpContext = new DefaultHttpContext { RequestServices = serviceProvider.Object }
                }
            };
        }

        // Вспомогательный метод: конвертирует анонимный объект в типизированный через JSON
        private static T Deserialize<T>(object obj)
        {
            var json = JsonSerializer.Serialize(obj);
            return JsonSerializer.Deserialize<T>(json)!;
        }

        [Fact]
        public void SendCode_ValidPhone_ReturnsOkWithDebugCode()
        {
            var request = new SendCodeRequest { Phone = "+79991234567" };

            var result = _controller.SendCode(request);

            var okResult = Assert.IsType<OkObjectResult>(result);
            var response = Deserialize<SendCodeResponse>(okResult.Value!);
            Assert.Equal("Код отправлен", response.message);
            Assert.Equal("123456", response.debugCode);
        }

        [Fact]
        public async Task VerifyCode_InvalidCode_ReturnsBadRequest()
        {
            var request = new VerifyCodeRequest { Phone = "+79991234567", Code = "000000" };
            _controller.SendCode(new SendCodeRequest { Phone = request.Phone });

            var result = await _controller.VerifyCode(request);

            var badRequestResult = Assert.IsType<BadRequestObjectResult>(result);
            var response = Deserialize<ErrorResponse>(badRequestResult.Value!);
            Assert.Equal("Неверный код", response.message);
        }

        [Fact]
        public async Task VerifyCode_NewClient_CreatesClientInDatabase()
        {
            var phone = "+79001234567";
            _controller.SendCode(new SendCodeRequest { Phone = phone });

            await _controller.VerifyCode(new VerifyCodeRequest { Phone = phone, Code = "123456" });

            var client = await _context.clients.FirstOrDefaultAsync(c => c.phone == phone);
            Assert.NotNull(client);
            Assert.Equal("Гость", client.clientFIO);
        }

        [Fact]
        public async Task VerifyCode_AdminPhone_AssignsAdminRole()
        {
            var phone = "+79999999999";
            _controller.SendCode(new SendCodeRequest { Phone = phone });

            var result = await _controller.VerifyCode(new VerifyCodeRequest { Phone = phone, Code = "123456" });

            var okResult = Assert.IsType<OkObjectResult>(result);
            var response = Deserialize<VerifyCodeResponse>(okResult.Value!);
            Assert.Equal("Administrator", response.role);
        }

        [Fact]
        public void GetCurrentUser_Unauthenticated_ReturnsUnauthorized()
        {
            _controller.ControllerContext.HttpContext.User = new ClaimsPrincipal(new ClaimsIdentity());

            var result = _controller.GetCurrentUser();

            Assert.IsType<UnauthorizedObjectResult>(result);
        }
    }
}