/*
 * Stand-ins for the window-system types that the Vulkan platform headers use.
 * They replace <windows.h>, <X11/Xlib.h>, <xcb/xcb.h>, ... so that bindings for
 * every platform can be generated on any host without the platform SDKs.
 *
 * Opaque handles become incomplete structs (generated as empty C# structs).
 * Scalar typedefs keep the size they have on 64-bit targets; 32-bit is not supported.
 */
#ifndef PLATFORM_TYPES_H_
#define PLATFORM_TYPES_H_

/*
 * Freestanding: no C library headers are available for the cross-compile target,
 * so the fixed-width types come from Clang's predefined macros instead of <stdint.h>.
 */
#define VK_NO_STDINT_H
#define VK_NO_STDDEF_H

typedef __INT8_TYPE__ int8_t;
typedef __INT16_TYPE__ int16_t;
typedef __INT32_TYPE__ int32_t;
typedef __INT64_TYPE__ int64_t;
typedef __UINT8_TYPE__ uint8_t;
typedef __UINT16_TYPE__ uint16_t;
typedef __UINT32_TYPE__ uint32_t;
typedef __UINT64_TYPE__ uint64_t;
typedef __SIZE_TYPE__ size_t;

/* Win32 (<windows.h>). HANDLE, HINSTANCE, HMONITOR, HWND and LPCWSTR are remapped in vulkan.rsp. */
typedef uint32_t DWORD;
typedef void* HANDLE;
typedef void* HINSTANCE;
typedef void* HMONITOR;
typedef void* HWND;
typedef const uint16_t* LPCWSTR;
typedef struct _SECURITY_ATTRIBUTES SECURITY_ATTRIBUTES;

/* Xlib (<X11/Xlib.h>, <X11/extensions/Xrandr.h>). XID is unsigned long, 64-bit on LP64. */
typedef struct Display Display;
typedef uint64_t Window;
typedef uint64_t VisualID;
typedef uint64_t RROutput;

/* XCB (<xcb/xcb.h>). */
typedef struct xcb_connection_t xcb_connection_t;
typedef uint32_t xcb_window_t;
typedef uint32_t xcb_visualid_t;

/* DirectFB (<directfb.h>). */
typedef struct IDirectFB IDirectFB;
typedef struct IDirectFBSurface IDirectFBSurface;

/*
 * Wayland, QNX Screen and UBM: the Vulkan headers use these as "struct x*" without a prior
 * declaration, which ClangSharp does not emit. Declaring them here makes them generated types.
 */
struct wl_display;
struct wl_surface;
struct _screen_context;
struct _screen_window;
struct _screen_buffer;
struct ubm_device;
struct ubm_surface;

/* Fuchsia (<zircon/types.h>). */
typedef uint32_t zx_handle_t;

#endif
