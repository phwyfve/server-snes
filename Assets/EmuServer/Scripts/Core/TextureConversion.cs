using System;
using System.Runtime.InteropServices;
using UnityEngine;

public static class TextureConversion
{
#if !UNITY_EDITOR && (UNITY_IOS || UNITY_WEBGL)
    private const string dllPath = @"__Internal";
#else
    private const string dllPath = "textureconversion";
#endif


    [DllImport(dllPath, CallingConvention = CallingConvention.Cdecl)]
    public static extern int NP_ARGBToI420(IntPtr argbBufferPtr,
                                                    uint w, uint h,
                                                    IntPtr yPlane, uint yStride,
                                                    IntPtr uPlane, uint uStride,
                                                    IntPtr vPlane, uint vStride);

    [DllImport(dllPath, CallingConvention = CallingConvention.Cdecl)]
    public static extern int NP_RGBAToI420(IntPtr argbBufferPtr,
                                                uint w, uint h,
                                                IntPtr yPlane, uint yStride,
                                                IntPtr uPlane, uint uStride,
                                                IntPtr vPlane, uint vStride);

    [DllImport(dllPath, CallingConvention = CallingConvention.Cdecl)]
    public static extern int NP_BGRAToI420(IntPtr argbBufferPtr,
                                            uint w, uint h,
                                            IntPtr yPlane, uint yStride,
                                            IntPtr uPlane, uint uStride,
                                            IntPtr vPlane, uint vStride);

    [DllImport(dllPath, CallingConvention = CallingConvention.Cdecl)]
    public static extern int NP_RGB565ToI420(IntPtr rgb565BufferPtr,
                                            uint w, uint h,
                                            IntPtr yPlane, uint yStride,
                                            IntPtr uPlane, uint uStride,
                                            IntPtr vPlane, uint vStride);
}
