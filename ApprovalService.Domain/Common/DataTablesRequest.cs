namespace ApprovalService.Domain.Common;

public class DataTablesRequest<T> where T : class
{
    public int PageIndex { get; set; }
    public int PageSize { get; set; }
    public string SortCol { get; set; } = string.Empty;
    public string SortDirection { get; set; } = "asc";
    public T TableFilter { get; set; }
}
