namespace ERP.Application.Common.Results;

public class Result
{
    public bool IsSuccess { get; }

    public bool IsFailure => !IsSuccess;
    
    public string? Error { get; }

    public Result(bool isSuccess , string? error)
    {
        IsSuccess = isSuccess;
        Error = error;
    }

    public static Result Success
        => new(isSuccess: true, error: null);
    
    public static Result Failure(string error) 
        => new(isSuccess: false, error: error);
}