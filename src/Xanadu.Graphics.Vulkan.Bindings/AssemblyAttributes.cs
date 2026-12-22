// --------------------------------------------------------------------------------
// Xanadu.NET
//
// MIT License (see LICENSE file for details)
// --------------------------------------------------------------------------------

using System.Runtime.CompilerServices;

// All signatures are blittable: no marshalling stubs, calls go straight through the function pointers.
[assembly: DisableRuntimeMarshalling]

// stackalloc buffers (e.g. for UTF-8 strings in the overloads) need no zeroing.
[module: SkipLocalsInit]
