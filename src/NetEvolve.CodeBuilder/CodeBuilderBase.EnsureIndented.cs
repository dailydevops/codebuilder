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
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private protected void EnsureIndented()
    {
        if (_isNewline)
        {
            AppendIndentation();
        }
    }

    /// <summary>
    /// Ensures the indentation like <see cref="EnsureIndented()"/>, and that the buffer grows at most once for the
    /// indentation and the text.
    /// </summary>
    /// <param name="textLength">The length of the text that follows; not negative.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private protected void EnsureIndented(int textLength)
    {
        if (_isNewline)
        {
            if (_indentLevel != 0 && (uint)(textLength + (_indentLevel * 4)) > (uint)(_buffer.Length - _length))
            {
                ReserveIndentedLines(textLength, 1);
            }

            AppendIndentation();
        }
    }

    // Separate method, so that only the check above is inlined into the callers.
    private void AppendIndentation()
    {
        if (_indentLevel != 0)
        {
            if (UseTabs)
            {
                AppendRepeated('\t', _indentLevel);
            }
            else
            {
                AppendRepeated(' ', _indentLevel * 4);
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
