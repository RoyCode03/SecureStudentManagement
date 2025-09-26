using Microsoft.AspNetCore.Mvc;
using Moq;
using SecureStudentManagement.Controllers;
using SecureStudentManagement.Models;
using Microsoft.Extensions.Logging;
using Xunit;
using Microsoft.AspNetCore.Http;
using System.Diagnostics;

namespace SecureStudentManagement.Tests
{
    public class HomeControllerTests
    {
        private readonly Mock<ILogger<HomeController>> _loggerMock;
        private readonly HomeController _controller;

        public HomeControllerTests()
        {
            _loggerMock = new Mock<ILogger<HomeController>>();
            _controller = new HomeController(_loggerMock.Object);
        }

        [Fact]
        public void Index_ReturnsViewResult()
        {
            // Act
            var result = _controller.Index();

            // Assert
            var viewResult = Assert.IsType<ViewResult>(result);
        }

        [Fact]
        public void Privacy_ReturnsViewResult()
        {
            // Act
            var result = _controller.Privacy();

            // Assert
            var viewResult = Assert.IsType<ViewResult>(result);
        }

       
    }
}
