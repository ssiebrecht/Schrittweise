using ErrorOr;

namespace Schrittweise.Application.Tests.Support;

/// <summary>Small helpers for asserting on <see cref="ErrorOr{TValue}"/> results.</summary>
internal static class ErrorAssert
{
    public static TValue Success<TValue>(ErrorOr<TValue> result)
    {
        Assert.False(
            result.IsError,
            result.IsError ? $"Expected success, got: {string.Join(", ", result.Errors.Select(e => e.Code))}" : null);
        return result.Value;
    }

    public static void HasError<TValue>(ErrorOr<TValue> result, string code)
    {
        Assert.True(result.IsError, $"Expected error '{code}', but the result was a success.");
        Assert.Contains(result.Errors, e => e.Code == code);
    }
}
