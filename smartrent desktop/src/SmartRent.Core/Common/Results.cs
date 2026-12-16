namespace SmartRent.Core.Common;

/// <summary>Kết quả thao tác nghiệp vụ: thành công hoặc danh sách lỗi theo trường.</summary>
public class OperationResult
{
    protected OperationResult(bool success, IReadOnlyList<FieldError> errors, string? message)
    {
        Success = success;
        Errors = errors;
        Message = message;
    }

    public bool Success { get; }
    public IReadOnlyList<FieldError> Errors { get; }
    public string? Message { get; }

    /// <summary>Thông điệp lỗi đầu tiên để hiển thị toast.</summary>
    public string ErrorSummary => Message ?? (Errors.Count > 0 ? Errors[0].Message : "Thao tác không thành công.");

    public static OperationResult Ok(string? message = null) => new(true, [], message);
    public static OperationResult Fail(string message) => new(false, [new FieldError(null, message)], message);
    public static OperationResult Fail(IReadOnlyList<FieldError> errors) => new(false, errors, null);
    public static OperationResult Fail(string field, string message) => new(false, [new FieldError(field, message)], null);
}

public sealed class OperationResult<T> : OperationResult
{
    private OperationResult(bool success, T? value, IReadOnlyList<FieldError> errors, string? message)
        : base(success, errors, message) => Value = value;

    public T? Value { get; }

    public static OperationResult<T> Ok(T value, string? message = null) => new(true, value, [], message);
    public new static OperationResult<T> Fail(string message) => new(false, default, [new FieldError(null, message)], message);
    public new static OperationResult<T> Fail(IReadOnlyList<FieldError> errors) => new(false, default, errors, null);
    public new static OperationResult<T> Fail(string field, string message) => new(false, default, [new FieldError(field, message)], null);
}

/// <param name="Field">Tên thuộc tính trên form (null = lỗi chung).</param>
public sealed record FieldError(string? Field, string Message);

/// <summary>Bộ gom lỗi validation tiện dùng trong service.</summary>
public sealed class ValidationBag
{
    private readonly List<FieldError> _errors = [];
    public bool HasErrors => _errors.Count > 0;
    public IReadOnlyList<FieldError> Errors => _errors;

    public ValidationBag Add(string? field, string message)
    {
        _errors.Add(new FieldError(field, message));
        return this;
    }

    public ValidationBag Require(bool condition, string? field, string message)
    {
        if (!condition) _errors.Add(new FieldError(field, message));
        return this;
    }
}

public sealed record PagedResult<T>(IReadOnlyList<T> Items, int TotalCount, int PageIndex, int PageSize)
{
    public int PageCount => PageSize <= 0 ? 1 : Math.Max(1, (int)Math.Ceiling(TotalCount / (double)PageSize));
}

/// <summary>
/// Đích điều hướng độc lập với UI: một đối tượng cụ thể (Id) hoặc một danh sách có bộ lọc (Filter).
/// Desktop ánh xạ sang trang tương ứng. Dùng cho dashboard, thông báo, tìm kiếm, AI.
/// </summary>
public sealed record NavigationTarget(Enums.EntityKind Kind, int? Id = null, string? Filter = null);
