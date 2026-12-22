/*
 * Entry point for binding generation: the Vulkan core API plus every platform
 * extension, independent of the host. Replaces vulkan.h, which only includes the
 * platform headers selected via VK_USE_PLATFORM_* and pulls in the real platform SDKs.
 *
 * Not included:
 *   vulkan_ggp.h - Google Stadia was shut down; its GGP SDK types are not public.
 */
#ifndef VULKAN_ALL_H_
#define VULKAN_ALL_H_

#include "platform_types.h"

/*
 * vulkan_core.h guards the enum values of the provisional extensions (VK_STRUCTURE_TYPE_*_AMDX,
 * VK_STRUCTURE_TYPE_PHYSICAL_DEVICE_PORTABILITY_SUBSET_*_KHR, ...) with this macro; their
 * structs come from vulkan_beta.h below.
 */
#define VK_ENABLE_BETA_EXTENSIONS

#include <vulkan/vulkan_core.h>

#include <vulkan/vulkan_android.h>
#include <vulkan/vulkan_directfb.h>
#include <vulkan/vulkan_fuchsia.h>
#include <vulkan/vulkan_ios.h>
#include <vulkan/vulkan_macos.h>
#include <vulkan/vulkan_metal.h>
#include <vulkan/vulkan_ohos.h>
#include <vulkan/vulkan_screen.h>
#include <vulkan/vulkan_ubm.h>
#include <vulkan/vulkan_vi.h>
#include <vulkan/vulkan_wayland.h>
#include <vulkan/vulkan_win32.h>
#include <vulkan/vulkan_xcb.h>
#include <vulkan/vulkan_xlib.h>
#include <vulkan/vulkan_xlib_xrandr.h>

/* Provisional extensions; last, like in vulkan.h. */
#include <vulkan/vulkan_beta.h>

#endif
