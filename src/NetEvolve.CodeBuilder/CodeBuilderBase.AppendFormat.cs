namespace NetEvolve.CodeBuilder;

using System;
using System.Globalization;
using System.Runtime.CompilerServices;

public partial class CodeBuilderBase
{
    /// <summary>
    /// Appends a composite format directly to the buffer, if it only has items like <c>{0}</c> or <c>{0,-10}</c> and
    /// all arguments are strings, integers or <see langword="null"/>. Formatting other values could run foreign code
    /// that uses this builder.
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
    /// includes every invalid format. The buffer may have grown.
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
            || !(args is null ? IsDirect(arg0) && IsDirect(arg1) && IsDirect(arg2) : AreDirect(args))
        )
        {
            return false;
        }

        // The text goes behind the end of the content, after the space for indentation that is due. It becomes part of
        // the content at the end, so there is nothing to undo when this method gives up. Growing replaces the buffer.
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
                    buffer = GrowBehindContent(position, literalLength);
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
                    buffer = GrowBehindContent(position, 1);
                }

                buffer[position++] = brace;
                continue;
            }

            var index = format[i] - '0';
            if (brace == '}' || (uint)index > 9 || index >= count || ++i == format.Length)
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
            if (format[i] == '}' && arg is string text)
            {
                if (text.Length > buffer.Length - position)
                {
                    buffer = GrowBehindContent(position, text.Length);
                }

                text.CopyTo(0, buffer, position, text.Length);
                position += text.Length;
            }
            else if (format[i] != '}' || arg is not null)
            {
                var end = i;
                position = WriteItem(provider, format, ref end, arg, position);
                if (position < 0)
                {
                    return false;
                }

                buffer = _buffer;
                i = end;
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

    private static bool IsDirect(object? value) => value is null or string or int or long;

    // A loop, because Array.TrueForAll calls a delegate for every argument.
    private static bool AreDirect(object?[] args)
    {
        foreach (var arg in args)
        {
            if (!IsDirect(arg))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Writes an integer or an aligned value. Separate method, so that items like <c>{0}</c> with strings stay fast.
    /// </summary>
    /// <param name="provider">The format provider of the call.</param>
    /// <param name="format">The composite format string.</param>
    /// <param name="index">The position after the argument index; on success, the position of the closing brace.</param>
    /// <param name="arg">The argument.</param>
    /// <param name="position">The position of the item in the buffer, which grows if the item does not fit.</param>
    /// <returns>The position after the item, or <c>-1</c>, if the general formatting has to handle the call.</returns>
    private int WriteItem(IFormatProvider? provider, string format, ref int index, object? arg, int position)
    {
        // Without an alignment, the parser is not needed, and the first call does not have to compile it.
        var alignment = 0;
        if (format[index] != '}' && !TryReadAlignment(format, ref index, out alignment))
        {
            return -1;
        }

        var text = arg as string ?? "";
        var isInteger = arg is not (null or string);
        var integer =
            !isInteger ? 0
            : arg is int number ? number
            : (long)arg!;

        // Other cultures may have another negative sign.
        if (integer < 0 && !ReferenceEquals(provider, CultureInfo.InvariantCulture))
        {
            return -1;
        }

        var length = isInteger ? GetIntegerLength(integer) : text.Length;
        var padding = Math.Max(Math.Abs(alignment) - length, 0);
        var buffer = _buffer;
        if (length + padding > buffer.Length - position)
        {
            buffer = GrowBehindContent(position, length + padding);
        }

        var start = alignment > 0 ? position + padding : position;
        var paddingStart = alignment > 0 ? position : position + length;
        for (var i = 0; i < padding; i++)
        {
            buffer[paddingStart + i] = ' ';
        }

        if (isInteger)
        {
            WriteInteger(buffer, start + length, integer);
        }
        else
        {
            text.CopyTo(0, buffer, start, length);
        }

        return position + length + padding;
    }

    // Reads an optional alignment like ",-10" with the rules of string.Format. Spaces are only expected after the comma;
    // the general formatting handles them elsewhere.
    private static bool TryReadAlignment(string format, ref int index, out int alignment)
    {
        alignment = 0;
        var i = index;
        if (format[i] == ',')
        {
            do
            {
                i++;
            } while (i < format.Length && format[i] == ' ');

            var isLeft = i < format.Length && format[i] == '-';
            var start = isLeft ? ++i : i;
            var width = 0;
            for (; i < format.Length && width < 1_000_000 && format[i] is >= '0' and <= '9'; i++)
            {
                width = (width * 10) + (format[i] - '0');
            }

            if (i == start || i == format.Length)
            {
                return false;
            }

            alignment = isLeft ? -width : width;
        }

        index = i;
        return format[i] == '}';
    }

    private protected void AppendInteger(long value)
    {
        var length = GetIntegerLength(value);
        if (length > _buffer.Length - _length)
        {
            Grow(length);
        }

        var end = _length + length;
        WriteInteger(_buffer, end, value);
        _length = end;
    }

    private protected static int GetIntegerLength(long value)
    {
        var length = value < 0 ? 2 : 1;
        var magnitude = GetMagnitude(value);
        if (magnitude < 10)
        {
            // Without this, a single digit is slower on .NET Framework.
            return length;
        }

        for (; magnitude >= 10_000; magnitude /= 10_000)
        {
            length += 4;
        }

        return magnitude < 10 ? length
            : magnitude < 100 ? length + 1
            : magnitude < 1_000 ? length + 2
            : length + 3;
    }

    /// <summary>
    /// Writes the decimal digits, with <c>'-'</c> as the negative sign, backwards from <paramref name="end"/>.
    /// </summary>
    /// <param name="buffer">The target.</param>
    /// <param name="end">The position after the last digit; the text has the length of <see cref="GetIntegerLength"/>.</param>
    /// <param name="value">The integer to write.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)] // .NET Framework does not inline loops by itself.
    private static void WriteInteger(char[] buffer, int end, long value)
    {
        var position = end;
        var remaining = GetMagnitude(value);

        do
        {
            var quotient = remaining / 10;
            buffer[--position] = (char)('0' + (int)(remaining - (quotient * 10)));
            remaining = quotient;
        } while (remaining != 0);

        if (value < 0)
        {
            buffer[--position] = '-';
        }
    }

    // Also correct for long.MinValue
    private static ulong GetMagnitude(long value) => unchecked((ulong)(value < 0 ? -value : value));
}
