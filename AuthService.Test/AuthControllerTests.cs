using System.Net;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Moq;
using NUnit.Framework;
using AuthService.Core.Services;
using AuthService.Data.Models;

namespace AuthService.Test.Controllers
{
    public class AuthControllerTests
    {
        private Mock<IAuthenticationService> _authServiceMock = null!;
        private Mock<IUserService> _userServiceMock = null!;
        private AuthController _controller = null!;

        [SetUp]
        public void SetUp()
        {
            _authServiceMock = new Mock<IAuthenticationService>(MockBehavior.Strict);
            _userServiceMock = new Mock<IUserService>(MockBehavior.Strict);
            _controller = new AuthController(_authServiceMock.Object, _userServiceMock.Object);
        }

        [TearDown]
        public void TearDown()
        {
            _authServiceMock.VerifyAll();
            _userServiceMock.VerifyAll();
        }

        [Test]
        public async Task Login_ReturnsOk_WithAuthResult()
        {
            var req = new LoginRequest { Email = "a@b.com", Password = "p" };
            var expected = new AuthResult { IsSuccess = true, AccessToken = "tok" };

            _authServiceMock
                .Setup(s => s.LoginAsync(req))
                .ReturnsAsync(expected);

            var result = await _controller.Login(req);

            Assert.IsInstanceOf<OkObjectResult>(result);
            var ok = (OkObjectResult)result;
            Assert.AreSame(expected, ok.Value);
        }

        [Test]
        public async Task Refresh_ReturnsOk_WithAuthResult()
        {
            var token = "refresh-token";
            var expected = new AuthResult { IsSuccess = true, RefreshToken = token };

            _authServiceMock
                .Setup(s => s.RefreshTokenAsync(token))
                .ReturnsAsync(expected);

            var result = await _controller.Refresh(token);

            Assert.IsInstanceOf<OkObjectResult>(result);
            var ok = (OkObjectResult)result;
            Assert.AreSame(expected, ok.Value);
        }

        [Test]
        public async Task RequestOtp_CallsSendOtp_ReturnsOk_WithAuthResult()
        {
            var req = new OtpLoginRequest { EmailOrPhone = "user@example.com" };
            var expected = new AuthResult { IsSuccess = true, Message = "otp-sent" };

            _authServiceMock
                .Setup(s => s.SendOtpAsync(req.EmailOrPhone))
                .ReturnsAsync(expected);

            var result = await _controller.RequestOtp(req);

            Assert.IsInstanceOf<OkObjectResult>(result);
            var ok = (OkObjectResult)result;
            Assert.AreSame(expected, ok.Value);
        }

        [Test]
        public async Task OtpLogin_CallsValidateOtp_ReturnsOk_WithAuthResult()
        {
            var req = new OtpLoginRequest { EmailOrPhone = "user@example.com", Code = "1234" };
            var expected = new AuthResult { IsSuccess = true, Message = "ok" };

            _authServiceMock
                .Setup(s => s.ValidateOtpAsync(req.EmailOrPhone, req.Code))
                .ReturnsAsync(expected);

            var result = await _controller.OtpLogin(req);

            Assert.IsInstanceOf<OkObjectResult>(result);
            var ok = (OkObjectResult)result;
            Assert.AreSame(expected, ok.Value);
        }

        [Test]
        public async Task VerifyMfa_CallsVerifyMfa_ReturnsOk_WithAuthResult()
        {
            var req = new MfaVerifyRequest { UserId = "uid", Code = "000000" };
            var expected = new AuthResult { IsSuccess = true, Message = "mfa ok" };

            _authServiceMock
                .Setup(s => s.VerifyMfaAsync(req.UserId, req.Code))
                .ReturnsAsync(expected);

            var result = await _controller.VerifyMfa(req);

            Assert.IsInstanceOf<OkObjectResult>(result);
            var ok = (OkObjectResult)result;
            Assert.AreSame(expected, ok.Value);
        }

        [Test]
        public async Task Register_WhenSucceeded_ReturnsOkMessage()
        {
            var req = new RegisterUserRequest { Email = "a@b.com", Password = "p" };
            var success = IdentityResult.Success;

            _userServiceMock
                .Setup(s => s.RegisterAsync(req))
                .ReturnsAsync(success);

            var result = await _controller.Register(req);

            Assert.IsInstanceOf<OkObjectResult>(result);
            var ok = (OkObjectResult)result;
            // controller returns an anonymous object { message = "User registered successfully" }
            Assert.IsNotNull(ok.Value);
            var msgProp = ok.Value.GetType().GetProperty("message");
            Assert.IsNotNull(msgProp);
            Assert.AreEqual("User registered successfully", msgProp!.GetValue(ok.Value));
        }

        [Test]
        public async Task Register_WhenFailed_ReturnsBadRequestWithErrors()
        {
            var req = new RegisterUserRequest { Email = "a@b.com", Password = "p" };
            var errors = new[] { new IdentityError { Description = "err" } };
            var failed = IdentityResult.Failed(errors);

            _userServiceMock
                .Setup(s => s.RegisterAsync(req))
                .ReturnsAsync(failed);

            var result = await _controller.Register(req);

            Assert.IsInstanceOf<BadRequestObjectResult>(result);
            var bad = (BadRequestObjectResult)result;
            Assert.AreSame(failed.Errors, bad.Value);
        }

        [Test]
        public async Task ConfirmEmail_WhenSuccess_ReturnsOkMessage_AndPassesDecodedToken()
        {
            var userId = "uid";
            var rawToken = "tok/with+chars?=";
            var encoded = WebUtility.UrlEncode(rawToken);

            _userServiceMock
                .Setup(s => s.ConfirmEmailAsync(userId, rawToken))
                .ReturnsAsync(IdentityResult.Success);

            var result = await _controller.ConfirmEmail(userId, encoded);

            Assert.IsInstanceOf<OkObjectResult>(result);
            var ok = (OkObjectResult)result;
            Assert.AreEqual("Email confirmed", ok.Value);
        }

        [Test]
        public async Task ConfirmEmail_WhenFailed_ReturnsBadRequestInvalidToken()
        {
            var userId = "uid";
            var token = "badtoken";

            _userServiceMock
                .Setup(s => s.ConfirmEmailAsync(userId, token))
                .ReturnsAsync(IdentityResult.Failed(new IdentityError { Description = "invalid" }));

            var result = await _controller.ConfirmEmail(userId, token);

            Assert.IsInstanceOf<BadRequestObjectResult>(result);
            var bad = (BadRequestObjectResult)result;
            Assert.AreEqual("Invalid token", bad.Value);
        }
    }
}