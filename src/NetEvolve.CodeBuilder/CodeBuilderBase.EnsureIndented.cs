namespace NetEvolve.CodeBuilder;

using System.Runtime.CompilerServices;

public partial class CodeBuilderBase
{
    /// <summary>
    /// Ensures that indentation is applied if we are at the start of a new line.
    /// </summary>
    /// <remarks>
    /// This method adds the appropriate indentation (tabs or spaces) at the beginning of a line
    /// based on the current indentation level. It only applies indentation if the current position is
    /// at the start of a new line (when <see cref="_isNewline"/> is <see langword="true"/>).
    /// </remarks>
    /// <param name="textLength">
    /// The length of the text that follows, if it is known, so that one growth makes room for both, and a text that is
    /// too long is rejected before the indentation is written.
    /// </param>
    /// <param name="paramName">The parameter to name if the text is too long.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private protected void EnsureIndented(int textLength = 0, string paramName = "count")
    {
        if (_isNewline)
        {
            AppendIndentation(textLength, paramName);
        }
    }

    // Separate method, so that only the check above is inlined into the callers.
    private void AppendIndentation(int textLength, string paramName)
    {
        if (_indentLevel != 0)
        {
            var count = UseTabs ? _indentLevel : _indentLevel * 4;
            if (textLength > _buffer.Length - _length - count)
            {
                // A sum beyond the limit becomes negative, which is rejected.
                Grow(unchecked(count + textLength), paramName);
            }

            if (UseTabs)
            {
                AppendRepeated('\t', _indentLevel);
            }
            else
            {
                AppendSpaces(count);
            }
        }

        _isNewline = false;
    }

    /// <summary>
    /// Records whether the builder ends with a line break, so that the next append is indented.
    /// </summary>
    /// <remarks>
    /// Only valid directly after at least one character has been written.
    /// For text in a span or a <see cref="System.Text.StringBuilder"/>. On .NET Framework, reading the last character of a span
    /// again is slower than reading it from the buffer.
    /// </remarks>
    private protected void TrackLineBreak() => _isNewline = _buffer[_length - 1] is '\r' or '\n';

    /// <summary>
    /// Records whether the appended text ends with a line break, so that the next append is indented.
    /// </summary>
    /// <param name="lastChar">The last character of the appended text.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)] // The JIT of .NET Framework does not inline it on its own.
    private protected void TrackLineBreak(char lastChar) => _isNewline = lastChar is '\r' or '\n';

    /// <summary>
    /// Increments the indentation level by one.
    /// </summary>
    /// <remarks>
    /// This method increases the current indentation level, which affects subsequent lines
    /// that are appended to the builder.
    /// </remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal void IncrementIndent() => _indentLevel++;

    /// <summary>
    /// Decrements the indentation level by one.
    /// </summary>
    /// <remarks>
    /// This method decreases the current indentation level, which affects subsequent lines
    /// that are appended to the builder. The indentation level will not go below zero.
    /// </remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal void DecrementIndent()
    {
        if (--_indentLevel < 0)
        {
            _indentLevel = 0;
        }
    }
}
