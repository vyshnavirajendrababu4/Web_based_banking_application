using Microsoft.AspNetCore.Mvc;
using Moq;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Xunit;


namespace AdminWebApi.Tests.ControllersTest
{
    public class PayeesControllerTest
    {
        
        [Fact]
        public async Task Get_ReturnsAllPayees_WhenPostcodeIsNull()
        {
            // ARRANGE
            var payees = new List<Payee>
            {
                new Payee { PayeeID = 1, Name = "Alice", Address = "A St", City = "Melbourne", State = "VIC", Postcode = "3000", Phone = "1111" },
                new Payee { PayeeID = 2, Name = "Bob", Address = "B St", City = "Sydney", State = "NSW", Postcode = "2000", Phone = "2222" }
            };

            // Mock the repository and set up expected behavior.
            var mockRepo = new Mock<IPayeeRepository>();
            mockRepo.Setup(r => r.GetAllPayeeDetailsAsync()).ReturnsAsync(payees);

            // Create the controller with the mocked repo.
            var controller = new PayeesController(mockRepo.Object);

            // ACT
            var result = await controller.GetPayees(null);

            // ASSERT
            // Verify result shape and count.
            Assert.Equal(2, result.Count());
            Assert.Contains(result, p => p.Name == "Alice");
            mockRepo.Verify(r => r.GetAllPayeeDetailsAsync(), Times.Once());
            mockRepo.Verify(r => r.FilterPayeeByPostcodeAsync(It.IsAny<string>()), Times.Never());
        }

        [Fact]
        public async Task Get_ReturnsFilteredPayees_WhenPostcodeProvided()
        {
            // ARRANGE
            var filtered = new List<Payee>
            {
                new Payee { PayeeID = 3, Name = "Charlie", Address = "C St", City = "Brisbane", State = "QLD", Postcode = "4000", Phone = "3333" }
            };

            var mockRepo = new Mock<IPayeeRepository>();
            mockRepo.Setup(r => r.FilterPayeeByPostcodeAsync("4000")).ReturnsAsync(filtered);

            var controller = new PayeesController(mockRepo.Object);

            // ACT
            var result = await controller.GetPayees("4000");

            // ASSERT
            Assert.Single(result);
            Assert.Equal("Charlie", result.First().Name);
            mockRepo.Verify(r => r.FilterPayeeByPostcodeAsync("4000"), Times.Once());
            mockRepo.Verify(r => r.GetAllPayeeDetailsAsync(), Times.Never());
        }

        
        [Fact]
        public async Task Update_ReturnsNoContent_WhenPayeeExists()
        {
            // ARRANGE
            // Existing payee in the repository.
            var existing = new Payee { PayeeID = 1, Name = "Old Name", Address = "Old Addr", City = "Old City", State = "ST", Postcode = "0000", Phone = "1234" };

            var mockRepo = new Mock<IPayeeRepository>();
            mockRepo.Setup(r => r.GetPayeeDetailsByIdAsync(1)).ReturnsAsync(existing);
            mockRepo.Setup(r => r.UpdatePayeeDetailsAsync(It.IsAny<Payee>())).Returns(Task.CompletedTask);

            var controller = new PayeesController(mockRepo.Object);

            // DTO representing new data
            var dto = new PayeeDto(1, "New Name", "New Addr", "New City", "NSW", "2000", "9999");

            // ACT
            var result = await controller.UpdatePayees(1, dto);

            // ASSERT
            var actionResult = Assert.IsType<NoContentResult>(result);
            Assert.Equal(204, actionResult.StatusCode);

            // Verify that repo.UpdateAsync was called with updated values.
            mockRepo.Verify(r => r.UpdatePayeeDetailsAsync(It.Is<Payee>(p =>
                p.Name == "New Name" &&
                p.Postcode == "2000" &&
                p.Phone == "9999"
            )), Times.Once());
        }

        [Fact]
        public async Task Update_ReturnsNotFound_WhenPayeeDoesNotExist()
        {
            // ARRANGE
            var mockRepo = new Mock<IPayeeRepository>();
            mockRepo.Setup(r => r.GetPayeeDetailsByIdAsync(99)).ReturnsAsync((Payee?)null);

            var controller = new PayeesController(mockRepo.Object);

            var dto = new PayeeDto(99, "Ghost", "No St", "City", "ST", "9999", "0000");

            // ACT
            var result = await controller.UpdatePayees(99, dto);

            // ASSERT
            Assert.IsType<NotFoundResult>(result);
            mockRepo.Verify(r => r.UpdatePayeeDetailsAsync(It.IsAny<Payee>()), Times.Never());
        }
    }
}

