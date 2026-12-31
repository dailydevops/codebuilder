namespace NetEvolve.CodeBuilder;

using System;
using System.Globalization;
using System.Runtime.CompilerServices;

public partial class CSharpCodeBuilder
{
    /// <summary>
    /// Appends a formatted string to the current builder using invariant culture.
    /// </summary>
    /// <param name="format">A composite format string.</param>
    /// <param name="arg0">The object to format.</param>
    /// <returns>The current <see cref="CSharpCodeBuilder"/> instance to allow for method chaining.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="format"/> is <see langword="null"/>.</exception>
    /// <exception cref="FormatException">Thrown when <paramref name="format"/> is invalid or the index of a format item is greater than zero.</exception>
    public CSharpCodeBuilder AppendFormat(string format, object? arg0)
    {
        var length = _builder.Length;
        var isNewline = _isNewline;
        EnsureIndented();
        var start = _builder.Length;
        try
        {
            _ = _builder.AppendFormat(CultureInfo.InvariantCulture, format, arg0);
        }
        catch
        {
            Rollback(length, isNewline);
            throw;
        }

        return CompleteFormat(length, start, isNewline);
    }

    /// <summary>
    /// Appends a formatted string to the current builder using invariant culture.
    /// </summary>
    /// <param name="format">A composite format string.</param>
    /// <param name="arg0">The first object to format.</param>
    /// <param name="arg1">The second object to format.</param>
    /// <returns>The current <see cref="CSharpCodeBuilder"/> instance to allow for method chaining.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="format"/> is <see langword="null"/>.</exception>
    /// <exception cref="FormatException">Thrown when <paramref name="format"/> is invalid or the index of a format item is greater than one.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CSharpCodeBuilder AppendFormat(string format, object? arg0, object? arg1) =>
        AppendFormat(CultureInfo.InvariantCulture, format, arg0, arg1);

    /// <summary>
    /// Appends a formatted string to the current builder using invariant culture.
    /// </summary>
    /// <param name="format">A composite format string.</param>
    /// <param name="arg0">The first object to format.</param>
    /// <param name="arg1">The second object to format.</param>
    /// <param name="arg2">The third object to format.</param>
    /// <returns>The current <see cref="CSharpCodeBuilder"/> instance to allow for method chaining.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="format"/> is <see langword="null"/>.</exception>
    /// <exception cref="FormatException">Thrown when <paramref name="format"/> is invalid or the index of a format item is greater than two.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CSharpCodeBuilder AppendFormat(string format, object? arg0, object? arg1, object? arg2) =>
        AppendFormat(CultureInfo.InvariantCulture, format, arg0, arg1, arg2);

    /// <summary>
    /// Appends a formatted string to the current builder using invariant culture.
    /// </summary>
    /// <param name="format">A composite format string.</param>
    /// <param name="args">An array of objects to format.</param>
    /// <returns>The current <see cref="CSharpCodeBuilder"/> instance to allow for method chaining.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="format"/> is <see langword="null"/>.</exception>
    /// <exception cref="FormatException">Thrown when <paramref name="format"/> is invalid or the index of a format item is greater than the number of elements in <paramref name="args"/> minus 1.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CSharpCodeBuilder AppendFormat(string format, params object?[] args) =>
        AppendFormat(CultureInfo.InvariantCulture, format, args);

    /// <summary>
    /// Appends a formatted string to the current builder using the specified format provider.
    /// </summary>
    /// <param name="provider">An object that supplies culture-specific formatting information.</param>
    /// <param name="format">A composite format string.</param>
    /// <param name="arg0">The first object to format.</param>
    /// <param name="arg1">The second object to format.</param>
    /// <returns>The current <see cref="CSharpCodeBuilder"/> instance to allow for method chaining.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="format"/> is <see langword="null"/>.</exception>
    /// <exception cref="FormatException">Thrown when <paramref name="format"/> is invalid or the index of a format item is greater than one.</exception>
    public CSharpCodeBuilder AppendFormat(IFormatProvider? provider, string format, object? arg0, object? arg1)
    {
        var length = _builder.Length;
        var isNewline = _isNewline;
        EnsureIndented();
        var start = _builder.Length;
        try
        {
            _ = _builder.AppendFormat(provider, format, arg0, arg1);
        }
        catch
        {
            Rollback(length, isNewline);
            throw;
        }

        return CompleteFormat(length, start, isNewline);
    }

    /// <summary>
    /// Appends a formatted string to the current builder using the specified format provider.
    /// </summary>
    /// <param name="provider">An object that supplies culture-specific formatting information.</param>
    /// <param name="format">A composite format string.</param>
    /// <param name="arg0">The first object to format.</param>
    /// <param name="arg1">The second object to format.</param>
    /// <param name="arg2">The third object to format.</param>
    /// <returns>The current <see cref="CSharpCodeBuilder"/> instance to allow for method chaining.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="format"/> is <see langword="null"/>.</exception>
    /// <exception cref="FormatException">Thrown when <paramref name="format"/> is invalid or the index of a format item is greater than two.</exception>
    public CSharpCodeBuilder AppendFormat(
        IFormatProvider? provider,
        string format,
        object? arg0,
        object? arg1,
        object? arg2
    )
    {
        var length = _builder.Length;
        var isNewline = _isNewline;
        EnsureIndented();
        var start = _builder.Length;
        try
        {
            _ = _builder.AppendFormat(provider, format, arg0, arg1, arg2);
        }
        catch
        {
            Rollback(length, isNewline);
            throw;
        }

        return CompleteFormat(length, start, isNewline);
    }

    /// <summary>
    /// Appends a formatted string to the current builder using the specified format provider.
    /// </summary>
    /// <param name="provider">An object that supplies culture-specific formatting information.</param>
    /// <param name="format">A composite format string.</param>
    /// <param name="args">An array of objects to format.</param>
    /// <returns>The current <see cref="CSharpCodeBuilder"/> instance to allow for method chaining.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="format"/> is <see langword="null"/>.</exception>
    /// <exception cref="FormatException">Thrown when <paramref name="format"/> is invalid or the index of a format item is greater than the number of elements in <paramref name="args"/> minus 1.</exception>
    public CSharpCodeBuilder AppendFormat(IFormatProvider? provider, string format, params object?[] args)
    {
        var length = _builder.Length;
        var isNewline = _isNewline;
        EnsureIndented();
        var start = _builder.Length;
        try
        {
            _ = _builder.AppendFormat(provider, format, args);
        }
        catch
        {
            Rollback(length, isNewline);
            throw;
        }

        return CompleteFormat(length, start, isNewline);
    }

    /// <summary>
    /// Appends a formattable string to the current builder using invariant culture.
    /// </summary>
    /// <param name="formattable">The formattable string to append.</param>
    /// <returns>The current <see cref="CSharpCodeBuilder"/> instance to allow for method chaining.</returns>
    /// <remarks>If <paramref name="formattable"/> is <see langword="null"/>, the method returns without appending anything.</remarks>
    public CSharpCodeBuilder AppendFormat(FormattableString? formattable)
    {
        if (formattable is null)
        {
            return this;
        }

        return AppendFormat(CultureInfo.InvariantCulture, formattable.Format, formattable.GetArguments());
    }

    /// <summary>
    /// Appends a formatted string followed by a line terminator to the current builder using invariant culture.
    /// </summary>
    /// <param name="format">A composite format string.</param>
    /// <param name="arg0">The object to format.</param>
    /// <returns>The current <see cref="CSharpCodeBuilder"/> instance to allow for method chaining.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="format"/> is <see langword="null"/>.</exception>
    /// <exception cref="FormatException">Thrown when <paramref name="format"/> is invalid or the index of a format item is greater than zero.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CSharpCodeBuilder AppendLineFormat(string format, object? arg0) => AppendFormat(format, arg0).AppendLine();

    /// <summary>
    /// Appends a formatted string followed by a line terminator to the current builder using invariant culture.
    /// </summary>
    /// <param name="format">A composite format string.</param>
    /// <param name="arg0">The first object to format.</param>
    /// <param name="arg1">The second object to format.</param>
    /// <returns>The current <see cref="CSharpCodeBuilder"/> instance to allow for method chaining.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="format"/> is <see langword="null"/>.</exception>
    /// <exception cref="FormatException">Thrown when <paramref name="format"/> is invalid or the index of a format item is greater than one.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CSharpCodeBuilder AppendLineFormat(string format, object? arg0, object? arg1) =>
        AppendFormat(CultureInfo.InvariantCulture, format, arg0, arg1).AppendLine();

    /// <summary>
    /// Appends a formatted string followed by a line terminator to the current builder using invariant culture.
    /// </summary>
    /// <param name="format">A composite format string.</param>
    /// <param name="arg0">The first object to format.</param>
    /// <param name="arg1">The second object to format.</param>
    /// <param name="arg2">The third object to format.</param>
    /// <returns>The current <see cref="CSharpCodeBuilder"/> instance to allow for method chaining.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="format"/> is <see langword="null"/>.</exception>
    /// <exception cref="FormatException">Thrown when <paramref name="format"/> is invalid or the index of a format item is greater than two.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CSharpCodeBuilder AppendLineFormat(string format, object? arg0, object? arg1, object? arg2) =>
        AppendFormat(CultureInfo.InvariantCulture, format, arg0, arg1, arg2).AppendLine();

    /// <summary>
    /// Appends a formatted string followed by a line terminator to the current builder using invariant culture.
    /// </summary>
    /// <param name="format">A composite format string.</param>
    /// <param name="args">An array of objects to format.</param>
    /// <returns>The current <see cref="CSharpCodeBuilder"/> instance to allow for method chaining.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="format"/> is <see langword="null"/>.</exception>
    /// <exception cref="FormatException">Thrown when <paramref name="format"/> is invalid or the index of a format item is greater than the number of elements in <paramref name="args"/> minus 1.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CSharpCodeBuilder AppendLineFormat(string format, params object?[] args) =>
        AppendFormat(CultureInfo.InvariantCulture, format, args).AppendLine();

    /// <summary>
    /// Appends a formatted string followed by a line terminator to the current builder using the specified format provider.
    /// </summary>
    /// <param name="provider">An object that supplies culture-specific formatting information.</param>
    /// <param name="format">A composite format string.</param>
    /// <param name="arg0">The first object to format.</param>
    /// <param name="arg1">The second object to format.</param>
    /// <returns>The current <see cref="CSharpCodeBuilder"/> instance to allow for method chaining.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="format"/> is <see langword="null"/>.</exception>
    /// <exception cref="FormatException">Thrown when <paramref name="format"/> is invalid or the index of a format item is greater than one.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CSharpCodeBuilder AppendLineFormat(IFormatProvider? provider, string format, object? arg0, object? arg1) =>
        AppendFormat(provider, format, arg0, arg1).AppendLine();

    /// <summary>
    /// Appends a formatted string followed by a line terminator to the current builder using the specified format provider.
    /// </summary>
    /// <param name="provider">An object that supplies culture-specific formatting information.</param>
    /// <param name="format">A composite format string.</param>
    /// <param name="arg0">The first object to format.</param>
    /// <param name="arg1">The second object to format.</param>
    /// <param name="arg2">The third object to format.</param>
    /// <returns>The current <see cref="CSharpCodeBuilder"/> instance to allow for method chaining.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="format"/> is <see langword="null"/>.</exception>
    /// <exception cref="FormatException">Thrown when <paramref name="format"/> is invalid or the index of a format item is greater than two.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CSharpCodeBuilder AppendLineFormat(
        IFormatProvider? provider,
        string format,
        object? arg0,
        object? arg1,
        object? arg2
    ) => AppendFormat(provider, format, arg0, arg1, arg2).AppendLine();

    /// <summary>
    /// Appends a formatted string followed by a line terminator to the current builder using the specified format provider.
    /// </summary>
    /// <param name="provider">An object that supplies culture-specific formatting information.</param>
    /// <param name="format">A composite format string.</param>
    /// <param name="args">An array of objects to format.</param>
    /// <returns>The current <see cref="CSharpCodeBuilder"/> instance to allow for method chaining.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="format"/> is <see langword="null"/>.</exception>
    /// <exception cref="FormatException">Thrown when <paramref name="format"/> is invalid or the index of a format item is greater than the number of elements in <paramref name="args"/> minus 1.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CSharpCodeBuilder AppendLineFormat(IFormatProvider? provider, string format, params object?[] args) =>
        AppendFormat(provider, format, args).AppendLine();

    /// <summary>
    /// Appends a formattable string followed by a line terminator to the current builder using invariant culture.
    /// </summary>
    /// <param name="formattable">The formattable string to append.</param>
    /// <returns>The current <see cref="CSharpCodeBuilder"/> instance to allow for method chaining.</returns>
    /// <remarks>If <paramref name="formattable"/> is <see langword="null"/>, only the line terminator is appended.</remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CSharpCodeBuilder AppendLineFormat(FormattableString? formattable) => AppendFormat(formattable).AppendLine();

    // Inlined, so that sharing it costs the overloads nothing.
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private CSharpCodeBuilder CompleteFormat(int length, int start, bool isNewline)
    {
        if (_builder.Length == start)
        {
            Rollback(length, isNewline); // Nothing appended, so drop the indentation again
        }
        else
        {
            TrackLineBreak();
        }

        return this;
    }

    // Discards the indentation and partial output of a call that failed (StringBuilder.AppendFormat writes while parsing)
    // or appended nothing.
    private void Rollback(int length, bool isNewline)
    {
        _builder.Length = length;
        _isNewline = isNewline;
    }
}
