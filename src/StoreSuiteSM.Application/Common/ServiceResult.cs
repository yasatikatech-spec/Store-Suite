namespace StoreSuiteSM.Application.Common;

public class ServiceResult
{
    public bool Succeeded { get; }
    public string? Error { get; }

    protected ServiceResult(bool succeeded, string? error)
    {
        Succeeded = succeeded;
        Error = error;
    }

    public static ServiceResult Success() => new(true, null);
    public static ServiceResult Failure(string error) => new(false, error);
}

public class ServiceResult<T> : ServiceResult
{
    public T? Data { get; }

    private ServiceResult(bool succeeded, T? data, string? error) : base(succeeded, error)
    {
        Data = data;
    }

    public static ServiceResult<T> Success(T data) => new(true, data, null);
    public static new ServiceResult<T> Failure(string error) => new(false, default, error);
}
