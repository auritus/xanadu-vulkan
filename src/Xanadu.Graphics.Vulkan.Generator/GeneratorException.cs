// --------------------------------------------------------------------------------
// Xanadu.NET
//
// MIT License (see LICENSE file for details)
// --------------------------------------------------------------------------------

namespace Xanadu.Graphics.Vulkan.Generator;

/// <summary>
/// Generation failed for a reason the user can act on; the message says which.
/// </summary>
public sealed class GeneratorException : Exception
{
    /// <summary>
    /// Initializes a new instance of the <see cref="GeneratorException"/> class.
    /// </summary>
    public GeneratorException()
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="GeneratorException"/> class with a message.
    /// </summary>
    /// <param name="message">
    /// What failed and what to do about it.
    /// </param>
    public GeneratorException(string message)
        : base(message)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="GeneratorException"/> class with a message and a cause.
    /// </summary>
    /// <param name="message">
    /// What failed and what to do about it.
    /// </param>
    /// <param name="innerException">
    /// The exception that caused this one.
    /// </param>
    public GeneratorException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
