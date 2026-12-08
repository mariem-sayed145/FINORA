namespace ERP.Application.Common.Results;

public class GenericResult<T> : Result
{
    public T? Data { get; }

    public GenericResult(bool isSuccess , T? data , string? error) 
        : base(isSuccess, error)
    {
        Data = data;
    }

    public new static GenericResult<T> Success(T data)
        => new(isSuccess: true, data: data, error: null);

    public new static GenericResult<T> Failure(string error)
        => new (isSuccess: false, data: default, error: error);

}