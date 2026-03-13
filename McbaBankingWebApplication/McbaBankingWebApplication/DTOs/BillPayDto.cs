//BillPayDto
public record BillPayDto(int BillPayID, int AccountNumber, int PayeeID, decimal Amount, DateTime ScheduleTimeUtc, int Period);
