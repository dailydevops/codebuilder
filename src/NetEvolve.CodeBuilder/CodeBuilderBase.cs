namespace NetEvolve.CodeBuilder;

using System;

/// <summary>
/// Provides the base functionality for building code strings with proper indentation and formatting.
/// </summary>
/// <remarks>
/// <para>This class and its derived types are not thread-safe. All operations on a single instance
/// must be performed from a single thread.</para>
/// </remarks>
public abstract partial class CodeBuilderBase
{
    private protected int _indentLevel;
    private protected bool _isNewline = true;
    private string _newLine = Environment.NewLine;

    // The characters of the line terminator, so that writing it does not read the string.
    private protected int _newLineLength = Environment.NewLine.Length;
    private protected char _newLineFirst = Environment.NewLine[0];
    private protected char _newLineLast = Environment.NewLine[Environment.NewLine.Length - 1];

    /// <summary>
    /// Initializes a new instance of the <see cref="CodeBuilderBase"/> class.
    /// </summary>
    private protected CodeBuilderBase()
        : this(0) { }

    /// <summary>
    /// Initializes a new instance of the <see cref="CodeBuilderBase"/> class with the specified initial capacity.
    /// </summary>
    /// <param name="initialCapacity">The minimum initial capacity of the internal buffer.</param>
    private protected CodeBuilderBase(int initialCapacity) => _buffer = RentInitial(initialCapacity);

    /// <summary>
    /// Gets the current capacity of the internal buffer.
    /// </summary>
    /// <value>The number of characters that fit into the builder before it has to grow.</value>
    public int Capacity => _buffer.Length;

    /// <summary>
    /// Gets the current length of the content.
    /// </summary>
    /// <value>The length of the content that has been built so far.</value>
    public int Length => _length;

    /// <summary>
    /// Gets or sets a value indicating whether to use tabs instead of spaces for indentation.
    /// </summary>
    /// <value><see langword="true"/> to use tabs for indentation; <see langword="false"/> to use spaces.</value>
    public bool UseTabs { get; set; }

    /// <summary>
    /// Gets or sets the line terminator that the builder writes.
    /// </summary>
    /// <value>
    /// <c>"\n"</c>, <c>"\r\n"</c> or <c>"\r"</c>. The default is <see cref="Environment.NewLine"/>.
    /// </value>
    /// <remarks>
    /// Set a fixed value to get the same output on every operating system. The value applies to line breaks written after
    /// it is set. Line breaks inside longer appended text are not changed.
    /// </remarks>
    /// <exception cref="ArgumentNullException">Thrown when the value is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">Thrown when the value is not one of the supported line terminators.</exception>
    public string NewLine
    {
        get => _newLine;
        set
        {
            _newLine = value switch
            {
                // The indentation tracking relies on a line that ends with '\r' or '\n'.
                "\n" or "\r\n" or "\r" => value,
                null => throw new ArgumentNullException(nameof(value)),
                _ => throw new ArgumentException(
                    "The line terminator must be a line feed, a carriage return, or both.",
                    nameof(value)
                ),
            };
            _newLineLength = _newLine.Length;
            _newLineFirst = _newLine[0];
            _newLineLast = _newLine[_newLine.Length - 1];
        }
    }
}
