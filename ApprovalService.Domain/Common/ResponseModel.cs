using ApprovalService.Domain.Enums;

namespace ApprovalService.Domain.Common;

public interface IResponseModel
{
    bool Success { get; set; }
    string Message { get; set; }
}

public class ResponseModel<T> : IResponseModel
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public int ErrorCode { get; set; }
    public T Result { get; set; }

    public static ResponseModel<T> IsSuccess(T result, string message = "Success")
    {
        return new ResponseModel<T>
        {
            Success = true,
            Message = message,
            Result = result
        };
    }

    public static ResponseModel<T> IsError(string message)
    {
        return new ResponseModel<T>
        {
            Success = false,
            Message = message,
            Result = default
        };
    }

    public static ResponseModel<T> IsError(Error error)
    {
        return new ResponseModel<T>
        {
            Success = false,
            Message = error.ToString(),
            ErrorCode = (int)error,
            Result = default
        };
    }
}

public class TableResponse<T>
{
    public List<T> Data { get; set; } = new();
    public int TotalRecords { get; set; }
}
