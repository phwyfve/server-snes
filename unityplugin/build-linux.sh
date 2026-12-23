#!/usr/bin/env bash
# Builds Assets/EmuServer/Plugins/LinuxX64/libwebrtc_unity_plugin.so without a
# Chromium checkout: the sources of this folder are compiled against a prebuilt
# libwebrtc (M88, the version the plugin was written for).
#
# The prebuilt library embeds Chromium's own libc++, built with the unstable
# libc++ ABI. The plugin must be compiled with libc++ headers of the same period
# (libc++ 10) and the same ABI flags, and must not be linked with another C++
# runtime: mixing it with the libc++ or libstdc++ of a current distribution
# compiles and links, but corrupts every std::string crossing the library
# boundary. That is why a 2020 compiler and libc++ headers are downloaded too.
#
# Requirements: bash, curl, tar, xz, libx11-dev (libx11-6 at run time). About 1.5 GB of disk in unityplugin/.deps.
set -euo pipefail

WEBRTC_BUILD_VERSION="${WEBRTC_BUILD_VERSION:-m88.4324.3.1}"
LLVM_VERSION="${LLVM_VERSION:-11.0.0}"
LIBCXX_VERSION="${LIBCXX_VERSION:-10.0.0}"

HERE="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
DEPS="${DEPS_DIR:-$HERE/.deps}"
OUT="${1:-$HERE/../Assets/EmuServer/Plugins/LinuxX64/libwebrtc_unity_plugin.so}"
WEBRTC="$DEPS/webrtc-$WEBRTC_BUILD_VERSION"
LLVM="$DEPS/llvm-$LLVM_VERSION"
LIBCXX="$DEPS/libcxx-$LIBCXX_VERSION"
BUILD="$DEPS/build"

if [ ! -f "$WEBRTC/lib/libwebrtc.a" ]; then
  echo "Downloading libwebrtc $WEBRTC_BUILD_VERSION"
  mkdir -p "$WEBRTC"
  curl -fSL "https://github.com/shiguredo-webrtc-build/webrtc-build/releases/download/$WEBRTC_BUILD_VERSION/webrtc.ubuntu-20.04_x86_64.tar.gz" \
    | tar xz -C "$WEBRTC" --strip-components=1
fi

if [ ! -x "$LLVM/bin/clang++" ]; then
  echo "Downloading LLVM $LLVM_VERSION"
  mkdir -p "$LLVM"
  curl -fSL "https://github.com/llvm/llvm-project/releases/download/llvmorg-$LLVM_VERSION/clang+llvm-$LLVM_VERSION-x86_64-linux-gnu-ubuntu-20.04.tar.xz" \
    | tar xJ -C "$LLVM" --strip-components=1
fi

if [ ! -f "$LIBCXX/libcxx/include/string" ]; then
  echo "Downloading libc++ $LIBCXX_VERSION headers"
  for project in libcxx libcxxabi; do
    mkdir -p "$LIBCXX/$project"
    curl -fSL "https://github.com/llvm/llvm-project/releases/download/llvmorg-$LIBCXX_VERSION/$project-$LIBCXX_VERSION.src.tar.xz" \
      | tar xJ -C "$LIBCXX/$project" --strip-components=1
  done
fi

# The sources include each other as "examples/unityplugin/...", and must be
# found before the stock headers of the same name shipped with libwebrtc.
rm -rf "$BUILD"
mkdir -p "$BUILD/src/examples" "$BUILD/obj"
ln -s "$HERE" "$BUILD/src/examples/unityplugin"

CXXFLAGS=(
  -std=c++14 -O2 -fPIC -fno-rtti -fvisibility=hidden -w
  -nostdinc++ -isystem "$LIBCXX/libcxx/include" -isystem "$LIBCXX/libcxxabi/include"
  -D_LIBCPP_ABI_UNSTABLE -D_LIBCPP_DISABLE_VISIBILITY_ANNOTATIONS
  -D_LIBCXXABI_DISABLE_VISIBILITY_ANNOTATIONS -D_LIBCPP_ENABLE_NODISCARD
  -DWEBRTC_POSIX -DWEBRTC_LINUX -DNDEBUG
  -I"$BUILD/src" -I"$WEBRTC/include"
  -I"$WEBRTC/include/third_party/abseil-cpp"
  -I"$WEBRTC/include/third_party/libyuv/include"
)

for name in simple_peer_connection unity_plugin_apis video_observer custom_audio_device_manager; do
  echo "Compiling $name.cc"
  "$LLVM/bin/clang++" "${CXXFLAGS[@]}" -c "$HERE/$name.cc" -o "$BUILD/obj/$name.o" &
done
wait

echo "Linking $OUT"
"$LLVM/bin/clang++" -shared -fuse-ld=lld -nostdlib++ -o "$OUT" "$BUILD"/obj/*.o \
  "$WEBRTC/lib/libwebrtc.a" \
  -Wl,--exclude-libs,ALL -Wl,--gc-sections -Wl,-z,defs \
  -lX11 -lpthread -ldl -lrt -lm
"$LLVM/bin/llvm-strip" --strip-unneeded "$OUT"
ls -l "$OUT"
