namespace NetEvolve.CodeBuilder;

using System;
using System.Text;

/// <summary>
/// Provides the base functionality for building code strings with proper indentation and formatting.
/// </summary>
/// <remarks>
/// <para>This class and its derived types are not thread-safe. All operations on a single instance
/// must be performed from a single thread.</para>
/// </remarks>
public abstract partial class CodeBuilderBase
{
    private protected readonly StringBuilder _builder;
    private protected int _indentLevel;
    private protected bool _isNewline = true;
    private string _newLine = Environment.NewLine;

    /// <summary>
    /// Initializes a new instance of the <see cref="CodeBuilderBase"/> class.
    /// </summary>
    private protected CodeBuilderBase() => _builder = new StringBuilder();

    /// <summary>
    /// Initializes a new instance of the <see cref="CodeBuilderBase"/> class with the specified initial capacity.
    /// </summary>
    /// <param name="initialCapacity">The initial capacity of the internal <see cref="StringBuilder"/>.</param>
    private protected CodeBuilderBase(int initialCapacity) => _builder = new StringBuilder(initialCapacity);

    /// <summary>
    /// Gets the current capacity of the internal <see cref="StringBuilder"/>.
    /// </summary>
    /// <value>The capacity of the internal string builder.</value>
    public int Capacity => _builder.Capacity;

    /// <summary>
    /// Gets the current length of the internal <see cref="StringBuilder"/>.
    /// </summary>
    /// <value>The length of the content that has been built so far.</value>
    public int Length => _builder.Length;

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
        set =>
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
    }
}
