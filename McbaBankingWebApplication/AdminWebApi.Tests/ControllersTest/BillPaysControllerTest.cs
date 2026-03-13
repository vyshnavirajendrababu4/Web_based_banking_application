using Microsoft.AspNetCore.Mvc;
using Moq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Xunit;


namespace AdminWebApi.Tests.ControllersTest
{
   
    public class BillPaysControllerTest
    {
        
        [Fact]
        public async Task Get_ReturnsAllBills_WhenCustomerIdIsNull()
        {
            // ARRANGE
            var bills = new List<BillPay>
            {
                new BillPay { BillPayID = 1, AccountNumber = 1111, PayeeID = 10, Amount = 100m,
                              ScheduleTimeUtc = DateTime.UtcNow, Period = BillPayPeriod.Monthly, Status = PaymentStatus.Pending },
                new BillPay { BillPayID = 2, AccountNumber = 2222, PayeeID = 11, Amount = 250m,
                              ScheduleTimeUtc = DateTime.UtcNow.AddDays(3), Period = BillPayPeriod.OneOff, Status = PaymentStatus.Blocked }
            };

            var mockRepo = new Mock<IBillPayRepository>();
            mockRepo.Setup(r => r.GetBillDetailsAsync(null)).ReturnsAsync(bills);

            var controller = new BillPayController(mockRepo.Object);

            // ACT
            var result = await controller.GetAllBillPayDetails(null);

            // ASSERT
            var model = Assert.IsAssignableFrom<IEnumerable<BillPayDto>>(result);
            Assert.Equal(2, model.Count());
            Assert.Contains(model, b => b.BillPayID == 1);
            Assert.Contains(model, b => b.Status == "Blocked");
        }

       
        [Fact]
        public async Task Get_ReturnsFilteredBills_WhenCustomerIdIsProvided()
        {
            // ARRANGE
            var filtered = new List<BillPay>
            {
                new BillPay { BillPayID = 5, AccountNumber = 3333, PayeeID = 22, Amount = 300m,
                              ScheduleTimeUtc = DateTime.UtcNow.AddDays(5), Period = BillPayPeriod.OneOff, Status = PaymentStatus.Pending }
            };

            var mockRepo = new Mock<IBillPayRepository>();
            mockRepo.Setup(r => r.GetBillDetailsAsync(123)).ReturnsAsync(filtered);

            var controller = new BillPayController(mockRepo.Object);

            // ACT
            var result = await controller.GetAllBillPayDetails(123);

            // ASSERT
            var model = Assert.IsAssignableFrom<IEnumerable<BillPayDto>>(result);
            var item = Assert.Single(model);
            Assert.Equal(5, item.BillPayID);
            Assert.Equal("Pending", item.Status);
        }

        // block sets status to Blocked and returns NoContent
        [Fact]
        public async Task Block_ChangesStatusAndReturnsNoContent()
        {
            // ARRANGE
            var mockRepo = new Mock<IBillPayRepository>();
            var controller = new BillPayController(mockRepo.Object);

            // ACT
            var result = await controller.BlockBillPayment(42);

            // ASSERT
            var noContent = Assert.IsType<NoContentResult>(result);
            Assert.Equal(204, noContent.StatusCode);
            mockRepo.Verify(r => r.SetPaymentStatusAsync(42, PaymentStatus.Blocked), Times.Once());
        }


        [Fact]
        public async Task Unblock_ChangesStatusAndReturnsNoContent()
        {
            // ARRANGE
            var mockRepo = new Mock<IBillPayRepository>();
            var controller = new BillPayController(mockRepo.Object);

            // ACT
            var result = await controller.UnblockBillPayment(99);

            // ASSERT
            var noContent = Assert.IsType<NoContentResult>(result);
            mockRepo.Verify(r => r.SetPaymentStatusAsync(99, PaymentStatus.Pending), Times.Once());
        }
    }

}

