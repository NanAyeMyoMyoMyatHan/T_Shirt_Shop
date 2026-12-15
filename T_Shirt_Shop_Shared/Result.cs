using System.Text.Json.Serialization;

namespace T_Shirt_Shop_Shared;

public enum ResultFailureReason
{
    None = 0,
    Conflict = 1,
    InvalidCredentials = 2,
    Locked = 3,
    Unauthorized = 4
}

public class Result<T>
{
    [JsonIgnore]
    [Newtonsoft.Json.JsonIgnore]
    public ResultFailureReason FailureReason { get; set; }

    public bool IsSuccess { get; set; }

    public bool IsError() => !IsSuccess;

    public EnumRespType Type { get; set; }

    public T? Data { get; set; }

    public string Message { get; set; } = string.Empty;

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? ResponseCode { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? ResponseCodeMsg { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? CorrelationId { get; set; }

    public static Result<T> Success(T data, string message = "Success") => new()
    {
        IsSuccess = true,
        Type = EnumRespType.Success,
        Data = data,
        Message = message
    };

    public static Result<T> InvalidCredentialsError(string message)
    {
        var result = Error(message);
        result.FailureReason = ResultFailureReason.InvalidCredentials;
        return result;
    }

    public static Result<T> LockedError(string message)
    {
        var result = Error(message);
        result.FailureReason = ResultFailureReason.Locked;
        return result;
    }

    public static Result<T> UnauthorizedError(string message)
    {
        var result = Error(message);
        result.FailureReason = ResultFailureReason.Unauthorized;
        return result;
    }

    public static Result<T> ValidationError(string message, T? data = default) => new()
    {
        IsSuccess = false,
        Type = EnumRespType.ValidationError,
        Data = data,
        Message = message
    };

    public static Result<T> ConflictValidationError(string message, T? data = default)
    {
        var result = ValidationError(message, data);
        result.FailureReason = ResultFailureReason.Conflict;
        return result;
    }

    public static Result<T> SystemError(string message, T? data = default) => new()
    {
        IsSuccess = false,
        Type = EnumRespType.SystemError,
        Data = data,
        Message = message
    };

    public static Result<T> Error(string message = "Some Error Occurred", T? data = default) => new()
    {
        IsSuccess = false,
        Type = EnumRespType.Error,
        Data = data,
        Message = message
    };

    public static Result<T> DuplicateRecordError(string message = "Duplicate Record", T? data = default) => new()
    {
        IsSuccess = false,
        Type = EnumRespType.DuplicateRecord,
        Data = data,
        Message = message
    };

    public static Result<T> NotFoundError(string message = "Not Found", T? data = default) => new()
    {
        IsSuccess = false,
        Type = EnumRespType.NotFound,
        Data = data,
        Message = message
    };

    public static Result<T> InvalidDataError(string message = "Invalid Data", T? data = default) => new()
    {
        IsSuccess = false,
        Type = EnumRespType.InvalidData,
        Data = data,
        Message = message
    };

    public static Result<T> BadRequestError(string message = "Bad Request", T? data = default) => new()
    {
        IsSuccess = false,
        Type = EnumRespType.BadRequest,
        Data = data,
        Message = message
    };

    public enum EnumRespType
    {
        None = 0,
        Success = 1,
        Error = 2,
        ValidationError = 3,
        SystemError = 4,
        NotFound = 5,
        DuplicateRecord = 6,
        InvalidData = 7,
        BadRequest = 8
    }
}
