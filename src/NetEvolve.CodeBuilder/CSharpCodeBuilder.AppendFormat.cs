namespace NetEvolve.CodeBuilder;

using System;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;

public partial class CSharpCodeBuilder
{
    // A larger format buffer is not kept: Clear() and ToStringAndClear() could not give its memory back.
    private const int MaxRetainedFormatCapacity = 4096;

    private StringBuilder? _formatBuffer;

    /// <summary>
    /// Appends a formatted string to the current builder using invariant culture.
    /// </summary>
    /// <param name="format">A composite format string.</param>
    /// <param name="arg0">The object to format.</param>
    /// <returns>The current <see cref="CSharpCodeBuilder"/> instance to allow for method chaining.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="format"/> is <see langword="null"/>.</exception>
    /// <exception cref="FormatException">Thrown when <paramref name="format"/> is invalid or the index of a format item is greater than zero.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CSharpCodeBuilder AppendFormat(string format, object? arg0) =>
        AppendFormat(CultureInfo.InvariantCulture, format, arg0);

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
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="format"/> or <paramref name="args"/> is <see langword="null"/>.</exception>
    /// <exception cref="FormatException">Thrown when <paramref name="format"/> is invalid or the index of a format item is greater than the number of elements in <paramref name="args"/> minus 1.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CSharpCodeBuilder AppendFormat(string format, params object?[] args) =>
        AppendFormat(CultureInfo.InvariantCulture, format, args);

    /// <summary>
    /// Appends a formatted string to the current builder using the specified format provider.
    /// </summary>
    /// <param name="provider">An object that supplies culture-specific formatting information.</param>
    /// <param name="format">A composite format string.</param>
    /// <param name="arg0">The object to format.</param>
    /// <returns>The current <see cref="CSharpCodeBuilder"/> instance to allow for method chaining.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="format"/> is <see langword="null"/>.</exception>
    /// <exception cref="FormatException">Thrown when <paramref name="format"/> is invalid or the index of a format item is greater than zero.</exception>
    /// <remarks>
    /// Do not pass an interpolated string as <paramref name="format"/>. The compiler formats it with the current culture,
    /// not with <paramref name="provider"/>, and the finished text is then parsed as a format string.
    /// Omit the provider instead (<c>AppendFormat($"...")</c> formats with the invariant culture with C# 13 or later), or cast to
    /// <see cref="FormattableString"/> and pass the result of <see cref="FormattableString.ToString(IFormatProvider)"/> to
    /// <c>Append(string)</c>.
    /// </remarks>
#if NET8_0_OR_GREATER
    [OverloadResolutionPriority(1)] // A null literal as format keeps its meaning next to CompositeFormat.
#endif
    public CSharpCodeBuilder AppendFormat(IFormatProvider? provider, string format, object? arg0)
    {
        if (TryAppendFormat(provider, format, arg0, null, null, null, 1))
        {
            return this;
        }

        var buffer = TakeFormatBuffer();
        _ = buffer.AppendFormat(provider, format, arg0);
        return CompleteFormat(buffer);
    }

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
    /// <remarks>
    /// Do not pass an interpolated string as <paramref name="format"/>. The compiler formats it with the current culture,
    /// not with <paramref name="provider"/>, and the finished text is then parsed as a format string.
    /// Omit the provider instead (<c>AppendFormat($"...")</c> formats with the invariant culture with C# 13 or later), or cast to
    /// <see cref="FormattableString"/> and pass the result of <see cref="FormattableString.ToString(IFormatProvider)"/> to
    /// <c>Append(string)</c>.
    /// </remarks>
#if NET8_0_OR_GREATER
    [OverloadResolutionPriority(1)] // A null literal as format keeps its meaning next to CompositeFormat.
#endif
    public CSharpCodeBuilder AppendFormat(IFormatProvider? provider, string format, object? arg0, object? arg1)
    {
        if (TryAppendFormat(provider, format, arg0, arg1, null, null, 2))
        {
            return this;
        }

        var buffer = TakeFormatBuffer();
        _ = buffer.AppendFormat(provider, format, arg0, arg1);
        return CompleteFormat(buffer);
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
    /// <remarks>
    /// Do not pass an interpolated string as <paramref name="format"/>. The compiler formats it with the current culture,
    /// not with <paramref name="provider"/>, and the finished text is then parsed as a format string.
    /// Omit the provider instead (<c>AppendFormat($"...")</c> formats with the invariant culture with C# 13 or later), or cast to
    /// <see cref="FormattableString"/> and pass the result of <see cref="FormattableString.ToString(IFormatProvider)"/> to
    /// <c>Append(string)</c>.
    /// </remarks>
#if NET8_0_OR_GREATER
    [OverloadResolutionPriority(1)] // A null literal as format keeps its meaning next to CompositeFormat.
#endif
    public CSharpCodeBuilder AppendFormat(
        IFormatProvider? provider,
        string format,
        object? arg0,
        object? arg1,
        object? arg2
    )
    {
        if (TryAppendFormat(provider, format, arg0, arg1, arg2, null, 3))
        {
            return this;
        }

        var buffer = TakeFormatBuffer();
        _ = buffer.AppendFormat(provider, format, arg0, arg1, arg2);
        return CompleteFormat(buffer);
    }

    /// <summary>
    /// Appends a formatted string to the current builder using the specified format provider.
    /// </summary>
    /// <param name="provider">An object that supplies culture-specific formatting information.</param>
    /// <param name="format">A composite format string.</param>
    /// <param name="args">An array of objects to format.</param>
    /// <returns>The current <see cref="CSharpCodeBuilder"/> instance to allow for method chaining.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="format"/> or <paramref name="args"/> is <see langword="null"/>.</exception>
    /// <exception cref="FormatException">Thrown when <paramref name="format"/> is invalid or the index of a format item is greater than the number of elements in <paramref name="args"/> minus 1.</exception>
    /// <remarks>
    /// Do not pass an interpolated string as <paramref name="format"/>. The compiler formats it with the current culture,
    /// not with <paramref name="provider"/>, and the finished text is then parsed as a format string.
    /// Omit the provider instead (<c>AppendFormat($"...")</c> formats with the invariant culture with C# 13 or later), or cast to
    /// <see cref="FormattableString"/> and pass the result of <see cref="FormattableString.ToString(IFormatProvider)"/> to
    /// <c>Append(string)</c>.
    /// </remarks>
#if NET8_0_OR_GREATER
    [OverloadResolutionPriority(1)] // A null literal as format keeps its meaning next to CompositeFormat.
#endif
    public CSharpCodeBuilder AppendFormat(IFormatProvider? provider, string format, params object?[] args)
    {
        // Formatting has to reject null.
        if (args is not null && TryAppendFormat(provider, format, null, null, null, args, args.Length))
        {
            return this;
        }

        var buffer = TakeFormatBuffer();
        _ = buffer.AppendFormat(provider, format, args!);
        return CompleteFormat(buffer);
    }

#if NET8_0_OR_GREATER
    /// <summary>
    /// Appends a formatted string to the current builder using a parsed format and the specified format provider.
    /// </summary>
    /// <typeparam name="TArg0">The type of the object to format.</typeparam>
    /// <param name="provider">An object that supplies culture-specific formatting information.</param>
    /// <param name="format">A parsed composite format string.</param>
    /// <param name="arg0">The object to format.</param>
    /// <returns>The current <see cref="CSharpCodeBuilder"/> instance to allow for method chaining.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="format"/> is <see langword="null"/>.</exception>
    /// <exception cref="FormatException">Thrown when the index of a format item is greater than or equal to the number of supplied arguments.</exception>
    public CSharpCodeBuilder AppendFormat<TArg0>(IFormatProvider? provider, CompositeFormat format, TArg0 arg0)
    {
        var buffer = TakeFormatBuffer();
        _ = buffer.AppendFormat(provider, format, arg0);
        return CompleteFormat(buffer);
    }

    /// <summary>
    /// Appends a formatted string to the current builder using a parsed format and the specified format provider.
    /// </summary>
    /// <typeparam name="TArg0">The type of the first object to format.</typeparam>
    /// <typeparam name="TArg1">The type of the second object to format.</typeparam>
    /// <param name="provider">An object that supplies culture-specific formatting information.</param>
    /// <param name="format">A parsed composite format string.</param>
    /// <param name="arg0">The first object to format.</param>
    /// <param name="arg1">The second object to format.</param>
    /// <returns>The current <see cref="CSharpCodeBuilder"/> instance to allow for method chaining.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="format"/> is <see langword="null"/>.</exception>
    /// <exception cref="FormatException">Thrown when the index of a format item is greater than or equal to the number of supplied arguments.</exception>
    public CSharpCodeBuilder AppendFormat<TArg0, TArg1>(
        IFormatProvider? provider,
        CompositeFormat format,
        TArg0 arg0,
        TArg1 arg1
    )
    {
        var buffer = TakeFormatBuffer();
        _ = buffer.AppendFormat(provider, format, arg0, arg1);
        return CompleteFormat(buffer);
    }

    /// <summary>
    /// Appends a formatted string to the current builder using a parsed format and the specified format provider.
    /// </summary>
    /// <typeparam name="TArg0">The type of the first object to format.</typeparam>
    /// <typeparam name="TArg1">The type of the second object to format.</typeparam>
    /// <typeparam name="TArg2">The type of the third object to format.</typeparam>
    /// <param name="provider">An object that supplies culture-specific formatting information.</param>
    /// <param name="format">A parsed composite format string.</param>
    /// <param name="arg0">The first object to format.</param>
    /// <param name="arg1">The second object to format.</param>
    /// <param name="arg2">The third object to format.</param>
    /// <returns>The current <see cref="CSharpCodeBuilder"/> instance to allow for method chaining.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="format"/> is <see langword="null"/>.</exception>
    /// <exception cref="FormatException">Thrown when the index of a format item is greater than or equal to the number of supplied arguments.</exception>
    public CSharpCodeBuilder AppendFormat<TArg0, TArg1, TArg2>(
        IFormatProvider? provider,
        CompositeFormat format,
        TArg0 arg0,
        TArg1 arg1,
        TArg2 arg2
    )
    {
        var buffer = TakeFormatBuffer();
        _ = buffer.AppendFormat(provider, format, arg0, arg1, arg2);
        return CompleteFormat(buffer);
    }

    /// <summary>
    /// Appends a formatted string to the current builder using a parsed format and the specified format provider.
    /// </summary>
    /// <param name="provider">An object that supplies culture-specific formatting information.</param>
    /// <param name="format">A parsed composite format string.</param>
    /// <param name="args">An array of objects to format.</param>
    /// <returns>The current <see cref="CSharpCodeBuilder"/> instance to allow for method chaining.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="format"/> or <paramref name="args"/> is <see langword="null"/>.</exception>
    /// <exception cref="FormatException">Thrown when the index of a format item is greater than or equal to the number of supplied arguments.</exception>
    public CSharpCodeBuilder AppendFormat(IFormatProvider? provider, CompositeFormat format, params object?[] args)
    {
        var buffer = TakeFormatBuffer();
        _ = buffer.AppendFormat(provider, format, args);
        return CompleteFormat(buffer);
    }
#endif

    /// <summary>
    /// Appends a formattable string to the current builder using invariant culture.
    /// </summary>
    /// <param name="formattable">The formattable string to append.</param>
    /// <returns>The current <see cref="CSharpCodeBuilder"/> instance to allow for method chaining.</returns>
    /// <remarks>
    /// <para>If <paramref name="formattable"/> is <see langword="null"/>, the method returns without appending anything.</para>
    /// <para>
    /// With C# 13 or later, <c>AppendFormat($"...")</c> binds to this overload. Older compilers bind it to
    /// <c>AppendFormat(string, params object[])</c>, unless the argument is cast to <see cref="FormattableString"/>.
    /// Prefer <c>AppendInterpolated</c>, which writes the parts directly into the builder.
    /// </para>
    /// </remarks>
    [OverloadResolutionPriority(1)] // An interpolated string must not be parsed again as a format string.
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
    public CSharpCodeBuilder AppendLineFormat(string format, object? arg0) =>
        AppendFormat(CultureInfo.InvariantCulture, format, arg0).AppendLine();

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
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="format"/> or <paramref name="args"/> is <see langword="null"/>.</exception>
    /// <exception cref="FormatException">Thrown when <paramref name="format"/> is invalid or the index of a format item is greater than the number of elements in <paramref name="args"/> minus 1.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CSharpCodeBuilder AppendLineFormat(string format, params object?[] args) =>
        AppendFormat(CultureInfo.InvariantCulture, format, args).AppendLine();

    /// <summary>
    /// Appends a formatted string followed by a line terminator to the current builder using the specified format provider.
    /// </summary>
    /// <param name="provider">An object that supplies culture-specific formatting information.</param>
    /// <param name="format">A composite format string.</param>
    /// <param name="arg0">The object to format.</param>
    /// <returns>The current <see cref="CSharpCodeBuilder"/> instance to allow for method chaining.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="format"/> is <see langword="null"/>.</exception>
    /// <exception cref="FormatException">Thrown when <paramref name="format"/> is invalid or the index of a format item is greater than zero.</exception>
    /// <remarks>
    /// Do not pass an interpolated string as <paramref name="format"/>. The compiler formats it with the current culture,
    /// not with <paramref name="provider"/>, and the finished text is then parsed as a format string.
    /// Omit the provider instead (<c>AppendLineFormat($"...")</c> formats with the invariant culture with C# 13 or later), or cast to
    /// <see cref="FormattableString"/> and pass the result of <see cref="FormattableString.ToString(IFormatProvider)"/> to
    /// <c>AppendLine(string)</c>.
    /// </remarks>
#if NET8_0_OR_GREATER
    [OverloadResolutionPriority(1)] // A null literal as format keeps its meaning next to CompositeFormat.
#endif
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CSharpCodeBuilder AppendLineFormat(IFormatProvider? provider, string format, object? arg0) =>
        AppendFormat(provider, format, arg0).AppendLine();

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
    /// <remarks>
    /// Do not pass an interpolated string as <paramref name="format"/>. The compiler formats it with the current culture,
    /// not with <paramref name="provider"/>, and the finished text is then parsed as a format string.
    /// Omit the provider instead (<c>AppendLineFormat($"...")</c> formats with the invariant culture with C# 13 or later), or cast to
    /// <see cref="FormattableString"/> and pass the result of <see cref="FormattableString.ToString(IFormatProvider)"/> to
    /// <c>AppendLine(string)</c>.
    /// </remarks>
#if NET8_0_OR_GREATER
    [OverloadResolutionPriority(1)] // A null literal as format keeps its meaning next to CompositeFormat.
#endif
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
    /// <remarks>
    /// Do not pass an interpolated string as <paramref name="format"/>. The compiler formats it with the current culture,
    /// not with <paramref name="provider"/>, and the finished text is then parsed as a format string.
    /// Omit the provider instead (<c>AppendLineFormat($"...")</c> formats with the invariant culture with C# 13 or later), or cast to
    /// <see cref="FormattableString"/> and pass the result of <see cref="FormattableString.ToString(IFormatProvider)"/> to
    /// <c>AppendLine(string)</c>.
    /// </remarks>
#if NET8_0_OR_GREATER
    [OverloadResolutionPriority(1)] // A null literal as format keeps its meaning next to CompositeFormat.
#endif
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
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="format"/> or <paramref name="args"/> is <see langword="null"/>.</exception>
    /// <exception cref="FormatException">Thrown when <paramref name="format"/> is invalid or the index of a format item is greater than the number of elements in <paramref name="args"/> minus 1.</exception>
    /// <remarks>
    /// Do not pass an interpolated string as <paramref name="format"/>. The compiler formats it with the current culture,
    /// not with <paramref name="provider"/>, and the finished text is then parsed as a format string.
    /// Omit the provider instead (<c>AppendLineFormat($"...")</c> formats with the invariant culture with C# 13 or later), or cast to
    /// <see cref="FormattableString"/> and pass the result of <see cref="FormattableString.ToString(IFormatProvider)"/> to
    /// <c>AppendLine(string)</c>.
    /// </remarks>
#if NET8_0_OR_GREATER
    [OverloadResolutionPriority(1)] // A null literal as format keeps its meaning next to CompositeFormat.
#endif
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CSharpCodeBuilder AppendLineFormat(IFormatProvider? provider, string format, params object?[] args) =>
        AppendFormat(provider, format, args).AppendLine();

    /// <summary>
    /// Appends a formattable string followed by a line terminator to the current builder using invariant culture.
    /// </summary>
    /// <param name="formattable">The formattable string to append.</param>
    /// <returns>The current <see cref="CSharpCodeBuilder"/> instance to allow for method chaining.</returns>
    /// <remarks>
    /// <para>If <paramref name="formattable"/> is <see langword="null"/>, only the line terminator is appended.</para>
    /// <para>
    /// With C# 13 or later, <c>AppendLineFormat($"...")</c> binds to this overload. Older compilers bind it to
    /// <c>AppendLineFormat(string, params object[])</c>, unless the argument is cast to <see cref="FormattableString"/>.
    /// Prefer <c>AppendLineInterpolated</c>, which writes the parts directly into the builder.
    /// </para>
    /// </remarks>
    [OverloadResolutionPriority(1)] // An interpolated string must not be parsed again as a format string.
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CSharpCodeBuilder AppendLineFormat(FormattableString? formattable) => AppendFormat(formattable).AppendLine();

#if NET8_0_OR_GREATER
    /// <summary>
    /// Appends a formatted string followed by a line terminator using a parsed format and the specified format provider.
    /// </summary>
    /// <typeparam name="TArg0">The type of the object to format.</typeparam>
    /// <param name="provider">An object that supplies culture-specific formatting information.</param>
    /// <param name="format">A parsed composite format string.</param>
    /// <param name="arg0">The object to format.</param>
    /// <returns>The current <see cref="CSharpCodeBuilder"/> instance to allow for method chaining.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="format"/> is <see langword="null"/>.</exception>
    /// <exception cref="FormatException">Thrown when the index of a format item is greater than or equal to the number of supplied arguments.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CSharpCodeBuilder AppendLineFormat<TArg0>(IFormatProvider? provider, CompositeFormat format, TArg0 arg0) =>
        AppendFormat(provider, format, arg0).AppendLine();

    /// <summary>
    /// Appends a formatted string followed by a line terminator using a parsed format and the specified format provider.
    /// </summary>
    /// <typeparam name="TArg0">The type of the first object to format.</typeparam>
    /// <typeparam name="TArg1">The type of the second object to format.</typeparam>
    /// <param name="provider">An object that supplies culture-specific formatting information.</param>
    /// <param name="format">A parsed composite format string.</param>
    /// <param name="arg0">The first object to format.</param>
    /// <param name="arg1">The second object to format.</param>
    /// <returns>The current <see cref="CSharpCodeBuilder"/> instance to allow for method chaining.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="format"/> is <see langword="null"/>.</exception>
    /// <exception cref="FormatException">Thrown when the index of a format item is greater than or equal to the number of supplied arguments.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CSharpCodeBuilder AppendLineFormat<TArg0, TArg1>(
        IFormatProvider? provider,
        CompositeFormat format,
        TArg0 arg0,
        TArg1 arg1
    ) => AppendFormat(provider, format, arg0, arg1).AppendLine();

    /// <summary>
    /// Appends a formatted string followed by a line terminator using a parsed format and the specified format provider.
    /// </summary>
    /// <typeparam name="TArg0">The type of the first object to format.</typeparam>
    /// <typeparam name="TArg1">The type of the second object to format.</typeparam>
    /// <typeparam name="TArg2">The type of the third object to format.</typeparam>
    /// <param name="provider">An object that supplies culture-specific formatting information.</param>
    /// <param name="format">A parsed composite format string.</param>
    /// <param name="arg0">The first object to format.</param>
    /// <param name="arg1">The second object to format.</param>
    /// <param name="arg2">The third object to format.</param>
    /// <returns>The current <see cref="CSharpCodeBuilder"/> instance to allow for method chaining.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="format"/> is <see langword="null"/>.</exception>
    /// <exception cref="FormatException">Thrown when the index of a format item is greater than or equal to the number of supplied arguments.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CSharpCodeBuilder AppendLineFormat<TArg0, TArg1, TArg2>(
        IFormatProvider? provider,
        CompositeFormat format,
        TArg0 arg0,
        TArg1 arg1,
        TArg2 arg2
    ) => AppendFormat(provider, format, arg0, arg1, arg2).AppendLine();

    /// <summary>
    /// Appends a formatted string followed by a line terminator using a parsed format and the specified format provider.
    /// </summary>
    /// <param name="provider">An object that supplies culture-specific formatting information.</param>
    /// <param name="format">A parsed composite format string.</param>
    /// <param name="args">An array of objects to format.</param>
    /// <returns>The current <see cref="CSharpCodeBuilder"/> instance to allow for method chaining.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="format"/> or <paramref name="args"/> is <see langword="null"/>.</exception>
    /// <exception cref="FormatException">Thrown when the index of a format item is greater than or equal to the number of supplied arguments.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CSharpCodeBuilder AppendLineFormat(
        IFormatProvider? provider,
        CompositeFormat format,
        params object?[] args
    ) => AppendFormat(provider, format, args).AppendLine();
#endif

    // Formatting takes place in a separate buffer, so that a call that fails or produces no text leaves the builder
    // unchanged. The field is empty while the buffer is in use: an argument may append to this builder when formatted.
    // It stays empty after an exception, and the next call creates a new buffer.
    private StringBuilder TakeFormatBuffer()
    {
        var buffer = _formatBuffer ?? new StringBuilder(256);
        _formatBuffer = null;
        return buffer.Clear();
    }

    private CSharpCodeBuilder CompleteFormat(StringBuilder buffer)
    {
        if (buffer.Length != 0)
        {
            EnsureIndented();
            AppendChars(buffer);
            TrackLineBreak();
        }

        _formatBuffer = buffer.Capacity <= MaxRetainedFormatCapacity ? buffer : null;
        return this;
    }
}
