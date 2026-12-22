// --------------------------------------------------------------------------------
// Xanadu.NET
//
// MIT License (see LICENSE file for details)
// --------------------------------------------------------------------------------

using System.Numerics;

namespace Xanadu.Graphics.Vulkan;

public sealed unsafe partial class VkCommands
{
    /// <summary>
    /// Calls <c>vkCmdSetBlendConstants</c> with the blend constants as a <see cref="Vector4"/>.
    /// </summary>
    /// <param name="commandBuffer">
    /// The command buffer to record into.
    /// </param>
    /// <param name="blendConstants">
    /// The blend constants R, G, B and A as X, Y, Z and W.
    /// </param>
    public void CmdSetBlendConstants(CommandBuffer commandBuffer, in Vector4 blendConstants)
    {
        fixed (Vector4* constants = &blendConstants)
        {
            CmdSetBlendConstants(commandBuffer, (float*)constants);
        }
    }
}
