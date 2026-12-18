using System;
using System.Runtime.InteropServices;

public static class JoyShockNative
{
    private const string DLL_NAME = "JoyShockLibrary";

    [StructLayout(LayoutKind.Sequential)]
    public struct JOY_SHOCK_STATE
    {
        public int buttons;
        public float lX, lY;
        public float rX, rY;
        public float triggerL, triggerR;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct IMU_STATE
    {
        public float accelX, accelY, accelZ;
        public float gyroX, gyroY, gyroZ;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct MOTION_STATE
    {
        public float quatW;
        public float quatX;
        public float quatY;
        public float quatZ;
        public float accelX;
        public float accelY;
        public float accelZ;
        public float gravX;
        public float gravY;
        public float gravZ;
    }

    [DllImport(DLL_NAME, EntryPoint = "JslConnectDevices", CallingConvention = CallingConvention.Cdecl)]
    public static extern int JSLConnectDevices();

    [DllImport(DLL_NAME, EntryPoint = "JslGetConnectedDeviceHandles", CallingConvention = CallingConvention.Cdecl)]
    public static extern int JSLGetConnectedDeviceHandles(int[] deviceHandles, int maxDevices);

    [DllImport(DLL_NAME, EntryPoint = "JslDisconnectAndDisposeAll", CallingConvention = CallingConvention.Cdecl)]
    public static extern void JSLDisconnectAndDisposeAll();

    [DllImport(DLL_NAME, EntryPoint = "JslGetSimpleState", CallingConvention = CallingConvention.Cdecl)]
    public static extern JOY_SHOCK_STATE JSLGetSimpleState(int deviceId);

    [DllImport(DLL_NAME, EntryPoint = "JslGetIMUState", CallingConvention = CallingConvention.Cdecl)]
    public static extern IMU_STATE JSLGetIMUState(int deviceId);

    [DllImport(DLL_NAME, EntryPoint = "JslGetMotionState", CallingConvention = CallingConvention.Cdecl)]
    public static extern MOTION_STATE JSLGetMotionState(int deviceId);
}