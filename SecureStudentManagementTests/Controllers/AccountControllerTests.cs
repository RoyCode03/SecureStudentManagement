using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Moq;
using SecureStudentManagement.Controllers;
using System.Collections.Generic;
using System.Security.Claims;
using System.Threading.Tasks;
using Xunit;

namespace SecureStudentManagement.Tests
{
    public class AccountControllerTests
    {
        private readonly Mock<ILogger<AccountController>> _loggerMock;
        private readonly Mock<IConfiguration> _configurationMock;
        private readonly AccountController _controller;

        public AccountControllerTests()
        {
            _loggerMock = new Mock<ILogger<AccountController>>();
            _configurationMock = new Mock<IConfiguration>();
            _controller = new AccountController(_loggerMock.Object, _configurationMock.Object);
        }

        [Fact]
        public void Login_ReturnsViewResult()
        {
            // Arrange

            // Act
            var result = _controller.Login();

            // Assert
            var viewResult = Assert.IsType<ViewResult>(result);
        }

        
       

        [Fact]
        public void AccessDenied_ReturnsViewResult()
        {
            // Arrange

            // Act
            var result = _controller.AccessDenied();

            // Assert
            var viewResult = Assert.IsType<ViewResult>(result);
        }

        

        
    }
}
