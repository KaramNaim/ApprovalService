namespace ApprovalService.Application.DTO;

public class BulkOperationResultModel
{
    public int TotalRequested { get; set; }
    public int Succeeded { get; set; }
    public int Failed { get; set; }
    public List<BulkOperationItemResult> Results { get; set; } = new();
}

public class BulkOperationItemResult
{
    public Guid ApprovalRequestId { get; set; }
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public int ErrorCode { get; set; }
}
