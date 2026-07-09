namespace PaymentService.Common
{
    public enum ServiceErrorType
    {
        None,
        Validation,
        NotFound,
        Forbidden,
        Conflict
    }

    public class ServiceResult<T>
    {
        public bool Succeeded { get; init; }
        public T? Value { get; init; }
        public string? Error { get; init; }
        public ServiceErrorType ErrorType { get; init; }

        public static ServiceResult<T> Success(T value) => new() { Succeeded = true, Value = value };
        public static ServiceResult<T> Failure(string error, ServiceErrorType errorType = ServiceErrorType.Validation) => new() { Error = error, ErrorType = errorType };
        public static ServiceResult<T> NotFound(string error = "Không tìm thấy dữ liệu.") => Failure(error, ServiceErrorType.NotFound);
        public static ServiceResult<T> Validation(string error) => Failure(error, ServiceErrorType.Validation);
        public static ServiceResult<T> Forbidden(string error = "Bạn không có quyền thực hiện thao tác này.") => Failure(error, ServiceErrorType.Forbidden);
        public static ServiceResult<T> Conflict(string error) => Failure(error, ServiceErrorType.Conflict);
    }
}
