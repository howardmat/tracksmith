namespace Tracksmith.Core;

/// <summary>Thrown by <see cref="ITagReader"/> when a file's tags cannot be read.</summary>
public sealed class TagReadException : Exception
{
    /// <summary>Initializes a new instance of the <see cref="TagReadException"/> class.</summary>
    public TagReadException()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="TagReadException"/> class.</summary>
    /// <param name="message">Why the file could not be read.</param>
    public TagReadException(string message)
        : base(message)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="TagReadException"/> class.</summary>
    /// <param name="message">Why the file could not be read.</param>
    /// <param name="innerException">The underlying failure.</param>
    public TagReadException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
