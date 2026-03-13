using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using System;
using System.Collections.Generic;
using System.IdentityModel.Tokens.Jwt;
using System.Linq;
using System.Security.Claims;
using Xunit;

namespace AdminWebApi.Tests.ControllersTest
{
    public class AuthControllerTest
    {
       
        [Fact]
        public void Login_WithValidCredentials_ReturnsOk_WithToken()
        {
           
            var inMemorySettings = new Dictionary<string, string?>
            {
                { "Jwt:Key", "ThisIsASuperSecretTestingKeyThatIsLongEnough123!" },
                { "Jwt:Issuer", "TestIssuer" },
                { "Jwt:Audience", "TestAudience" }
            };
            IConfiguration config = new ConfigurationBuilder()
                .AddInMemoryCollection(inMemorySettings)
                .Build();

            // Create the controller
            var controller = new AuthController(config);

            // Build a valid login request
            var request = new AuthController.LoginRequest("admin", "admin");

            // ACT
            var result = controller.Login(request);

            // ASSERT
            // Verify response type
            var okResult = Assert.IsType<OkObjectResult>(result);
            Assert.Equal(200, okResult.StatusCode);

          
            var tokenProp = okResult.Value!
                .GetType()
                .GetProperty("token")!
                .GetValue(okResult.Value)!
                .ToString();

            // Ensure token string is not empty and is a valid JWT format
            Assert.False(string.IsNullOrWhiteSpace(tokenProp));
            Assert.Contains(".", tokenProp);  // JWTs have 3 segments separated by '.'

            // Try decoding the token to ensure it’s structurally valid
            var handler = new JwtSecurityTokenHandler();
            var jwt = handler.ReadJwtToken(tokenProp);
            var nameClaim = jwt.Claims.FirstOrDefault(c =>
                c.Type == "name" ||
                c.Type == "unique_name" ||
                c.Type == ClaimTypes.Name ||
                c.Type == "http://schemas.xmlsoap.org/ws/2005/05/identity/claims/name");

            Assert.NotNull(nameClaim);
            Assert.Equal("admin", nameClaim.Value);

            Assert.Equal("TestIssuer", jwt.Issuer);
            Assert.Contains("TestAudience", jwt.Audiences);
        }

      
        [Fact]
        public void Login_WithInvalidUsername_ReturnsUnauthorized()
        {
            // ARRANGE
            var config = BuildFakeConfig();
            var controller = new AuthController(config);

            var request = new AuthController.LoginRequest("wronguser", "admin");

            // ACT
            var result = controller.Login(request);

            // ASSERT
            Assert.IsType<UnauthorizedResult>(result);
        }


        [Fact]
        public void Login_WithInvalidPassword_ReturnsUnauthorized()
        {
            // ARRANGE
            var config = BuildFakeConfig();
            var controller = new AuthController(config);

            var request = new AuthController.LoginRequest("admin", "wrongpassword");

            // ACT
            var result = controller.Login(request);

            // ASSERT
            Assert.IsType<UnauthorizedResult>(result);
        }

        
        private static IConfiguration BuildFakeConfig()
        {
            var settings = new Dictionary<string, string?>
            {
                { "Jwt:Key", "ThisIsASecretKeyForTesting12345" },
                { "Jwt:Issuer", "TestIssuer" },
                { "Jwt:Audience", "TestAudience" }
            };
            return new ConfigurationBuilder()
                .AddInMemoryCollection(settings)
                .Build();
        }
    }
}

