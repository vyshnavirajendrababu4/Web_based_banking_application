using Microsoft.AspNetCore.Mvc;
using Moq;
using System.Threading.Tasks;
using Xunit;

namespace AdminWebApi.Tests.ControllersTest
{
    
    public class LoginsControllerTest
    {
 
        [Fact]
        public async Task Lock_CallsRepositoryWithTrue_AndReturnsNoContent()
        {
            // ARRANGE
            // Mock repository and track whether SetLockedAsync was called correctly
            var mockRepo = new Mock<ILoginRepository>();
            mockRepo
                .Setup(r => r.SetLockedLoginAsync(It.IsAny<int>(), It.IsAny<bool>()))
                .Returns(Task.CompletedTask);

            // Create controller using the mocked repository
            var controller = new LoginsController(mockRepo.Object);
            int testCustomerId = 1001;

            // ACT
            var result = await controller.LockCustomerLogin(testCustomerId);

            // ASSERT
            // Verify correct method call and response type
            mockRepo.Verify(r => r.SetLockedLoginAsync(testCustomerId, true), Times.Once());
            var actionResult = Assert.IsType<NoContentResult>(result);
            Assert.Equal(204, actionResult.StatusCode);
        }

       
        [Fact]
        public async Task Unlock_CallsRepositoryWithFalse_AndReturnsNoContent()
        {
            // ARRANGE
            var mockRepo = new Mock<ILoginRepository>();
            mockRepo
                .Setup(r => r.SetLockedLoginAsync(It.IsAny<int>(), It.IsAny<bool>()))
                .Returns(Task.CompletedTask);

            var controller = new LoginsController(mockRepo.Object);
            int testCustomerId = 1002;

            // ACT
            var result = await controller.UnlockCustomerLogin(testCustomerId);

            // ASSERT
            mockRepo.Verify(r => r.SetLockedLoginAsync(testCustomerId, false), Times.Once());
            var actionResult = Assert.IsType<NoContentResult>(result);
            Assert.Equal(204, actionResult.StatusCode);
        }

        // Repository throws an exception → test that it bubbles up
        [Fact]
        public async Task Lock_WhenRepositoryThrows_ExceptionIsPropagated()
        {
            // ARRANGE
            var mockRepo = new Mock<ILoginRepository>();
            mockRepo
                .Setup(r => r.SetLockedLoginAsync(It.IsAny<int>(), It.IsAny<bool>()))
                .ThrowsAsync(new System.Exception("DB connection failed"));

            var controller = new LoginsController(mockRepo.Object);

            //ASSERT
            await Assert.ThrowsAsync<System.Exception>(() => controller.LockCustomerLogin(42));

            // Verify call attempt
            mockRepo.Verify(r => r.SetLockedLoginAsync(42, true), Times.Once());
        }
    }
}
