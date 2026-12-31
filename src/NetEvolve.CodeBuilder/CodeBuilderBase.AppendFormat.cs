namespace NetEvolve.CodeBuilder;

using System;
using System.Globalization;

public partial class CodeBuilderBase
{
    /// <summary>
    /// Appends a composite format directly to the buffer, if it only has items like <c>{0}</c> and all arguments are
    /// strings or <see langword="null"/>. Formatting other values could run foreign code that uses this builder.
    /// </summary>
    /// <param name="provider">The format provider of the call.</param>
    /// <param name="format">The composite format string.</param>
    /// <param name="arg0">The first argument, if <paramref name="args"/> is <see langword="null"/>.</param>
    /// <param name="arg1">The second argument, if <paramref name="args"/> is <see langword="null"/>.</param>
    /// <param name="arg2">The third argument, if <paramref name="args"/> is <see langword="null"/>.</param>
    /// <param name="args">The arguments, or <see langword="null"/>.</param>
    /// <param name="count">The number of arguments.</param>
    /// <returns>
    /// <see langword="false"/>, with the builder unchanged, if the general formatting has to handle the call. This
    /// includes every invalid format and a result that does not fit into the buffer.
    /// </returns>
    private protected bool TryAppendFormat(
        IFormatProvider? provider,
        string? format,
        object? arg0,
        object? arg1,
        object? arg2,
        object?[]? args,
        int count
    )
    {
        // Any other provider may supply a custom formatter, which also applies to strings.
        if (
            format is null
            || (provider is not null && provider.GetType() != typeof(CultureInfo))
            || !(args is null ? IsText(arg0) && IsText(arg1) && IsText(arg2) : Array.TrueForAll(args, IsText))
        )
        {
            return false;
        }

        // The text goes behind the end of the content, after the space for indentation that is due. It becomes part of
        // the content at the end, so there is nothing to undo when this method gives up.
        var buffer = _buffer;
        var start = _isNewline ? _length + (_indentLevel * (UseTabs ? 1 : 4)) : _length;
        var position = start;

        for (var i = 0; i < format.Length; i++)
        {
            var literalLength = format.AsSpan(i).IndexOfAny('{', '}');
            if (literalLength != 0)
            {
                literalLength = literalLength < 0 ? format.Length - i : literalLength;
                if (literalLength > buffer.Length - position)
                {
                    return false;
                }

                format.CopyTo(i, buffer, position, literalLength);
                position += literalLength;
                i += literalLength;
                if (i == format.Length)
                {
                    break;
                }
            }

            var brace = format[i++];
            if (i == format.Length)
            {
                return false;
            }

            if (format[i] == brace)
            {
                // An escaped brace
                if (position >= buffer.Length)
                {
                    return false;
                }

                buffer[position++] = brace;
                continue;
            }

            var index = format[i] - '0';
            if (brace == '}' || (uint)index > 9 || index >= count || ++i == format.Length || format[i] != '}')
            {
                return false;
            }

            var arg = index switch
            {
                _ when args is not null => args[index],
                0 => arg0,
                1 => arg1,
                _ => arg2,
            };
            if ((string?)arg is { } text)
            {
                if (text.Length > buffer.Length - position)
                {
                    return false;
                }

                text.CopyTo(0, buffer, position, text.Length);
                position += text.Length;
            }
        }

        if (position > start)
        {
            EnsureIndented();
            _length = position;
            TrackLineBreak(buffer[position - 1]);
        }

        return true;
    }

    private static bool IsText(object? value) => value is null or string;
}
