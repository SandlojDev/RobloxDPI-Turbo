using System;
using System.Runtime.InteropServices;

namespace RobloxDPITurbo
{
    /// <summary>
    /// WinDivert 2.2 native WINDIVERT_ADDRESS structure (80 bytes on x64/x86).
    /// </summary>
    [StructLayout(LayoutKind.Sequential, Size = 80)]
    public struct WINDIVERT_ADDRESS
    {
        public long Timestamp;
        public uint LayerEventFlags;
        public uint Reserved2;

        // Backing fields for the 64-byte union (Network/Flow/Socket/Reflect)
        // so value-type struct copies always preserve IfIdx/SubIfIdx across JIT optimizations.
        private ulong _unionData0;
        private ulong _unionData1;
        private ulong _unionData2;
        private ulong _unionData3;
        private ulong _unionData4;
        private ulong _unionData5;
        private ulong _unionData6;
        private ulong _unionData7;

        public const uint FlagSniffed = 0x00010000u;
        public const uint FlagOutbound = 0x00020000u;
        public const uint FlagLoopback = 0x00040000u;
        public const uint FlagImpostor = 0x00080000u;
        public const uint FlagIPv6 = 0x00100000u;
        public const uint FlagIPChecksum = 0x00200000u;
        public const uint FlagTCPChecksum = 0x00400000u;
        public const uint FlagUDPChecksum = 0x00800000u;

        public bool IsSniffed
        {
            get { return (LayerEventFlags & FlagSniffed) != 0; }
        }

        public bool IsOutbound
        {
            get { return (LayerEventFlags & FlagOutbound) != 0; }
            set
            {
                if (value)
                {
                    LayerEventFlags |= FlagOutbound;
                }
                else
                {
                    LayerEventFlags &= ~FlagOutbound;
                }
            }
        }

        public bool IsLoopback
        {
            get { return (LayerEventFlags & FlagLoopback) != 0; }
        }

        public bool IsImpostor
        {
            get { return (LayerEventFlags & FlagImpostor) != 0; }
            set
            {
                if (value)
                {
                    LayerEventFlags |= FlagImpostor;
                }
                else
                {
                    LayerEventFlags &= ~FlagImpostor;
                }
            }
        }

        public bool IsIPv6
        {
            get { return (LayerEventFlags & FlagIPv6) != 0; }
            set
            {
                if (value)
                {
                    LayerEventFlags |= FlagIPv6;
                }
                else
                {
                    LayerEventFlags &= ~FlagIPv6;
                }
            }
        }

        public void ClearChecksumFlags()
        {
            LayerEventFlags &= ~(FlagIPChecksum | FlagTCPChecksum | FlagUDPChecksum);
        }
    }

    /// <summary>
    /// P/Invoke declarations and flag helpers for WinDivert 2.2 (WinDivert.dll).
    /// </summary>
    public static class NativeWinDivert
    {
        public static readonly IntPtr INVALID_HANDLE_VALUE = new IntPtr(-1);

        public const int WINDIVERT_LAYER_NETWORK = 0;

        public const int WINDIVERT_SHUTDOWN_RECV = 1;
        public const int WINDIVERT_SHUTDOWN_SEND = 2;
        public const int WINDIVERT_SHUTDOWN_BOTH = 3;

        public const int WINDIVERT_PARAM_QUEUE_LENGTH = 0;
        public const int WINDIVERT_PARAM_QUEUE_TIME = 1;
        public const int WINDIVERT_PARAM_QUEUE_SIZE = 2;

        public const uint FlagOutbound = 0x00020000u;
        public const uint FlagImpostor = 0x00080000u;
        public const uint FlagIPv6 = 0x00100000u;

        public static bool IsOutbound(ref WINDIVERT_ADDRESS addr)
        {
            return (addr.LayerEventFlags & FlagOutbound) != 0;
        }

        public static bool IsImpostor(ref WINDIVERT_ADDRESS addr)
        {
            return (addr.LayerEventFlags & FlagImpostor) != 0;
        }

        public static bool IsIPv6(ref WINDIVERT_ADDRESS addr)
        {
            return (addr.LayerEventFlags & FlagIPv6) != 0;
        }

        public static void SetOutbound(ref WINDIVERT_ADDRESS addr, bool outbound)
        {
            if (outbound)
            {
                addr.LayerEventFlags |= FlagOutbound;
            }
            else
            {
                addr.LayerEventFlags &= ~FlagOutbound;
            }
        }

        public static void SetImpostor(ref WINDIVERT_ADDRESS addr, bool impostor)
        {
            if (impostor)
            {
                addr.LayerEventFlags |= FlagImpostor;
            }
            else
            {
                addr.LayerEventFlags &= ~FlagImpostor;
            }
        }

        [DllImport("WinDivert.dll", CallingConvention = CallingConvention.Cdecl, SetLastError = true)]
        public static extern IntPtr WinDivertOpen(
            [MarshalAs(UnmanagedType.LPStr)] string filter,
            int layer,
            short priority,
            ulong flags);

        [DllImport("WinDivert.dll", CallingConvention = CallingConvention.Cdecl, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool WinDivertRecv(
            IntPtr handle,
            byte[] pPacket,
            uint packetLen,
            out uint pRecvLen,
            out WINDIVERT_ADDRESS pAddr);

        [DllImport("WinDivert.dll", CallingConvention = CallingConvention.Cdecl, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool WinDivertSend(
            IntPtr handle,
            byte[] pPacket,
            uint packetLen,
            out uint pSendLen,
            ref WINDIVERT_ADDRESS pAddr);

        [DllImport("WinDivert.dll", CallingConvention = CallingConvention.Cdecl, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool WinDivertHelperCalcChecksums(
            byte[] pPacket,
            uint packetLen,
            ref WINDIVERT_ADDRESS pAddr,
            ulong flags);

        [DllImport("WinDivert.dll", CallingConvention = CallingConvention.Cdecl, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool WinDivertHelperCompileFilter(
            [MarshalAs(UnmanagedType.LPStr)] string filter,
            int layer,
            byte[] obj,
            uint objLen,
            out IntPtr errorStr,
            out uint errorPos);

        [DllImport("WinDivert.dll", CallingConvention = CallingConvention.Cdecl, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool WinDivertShutdown(
            IntPtr handle,
            int how);

        [DllImport("WinDivert.dll", CallingConvention = CallingConvention.Cdecl, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool WinDivertClose(
            IntPtr handle);

        [DllImport("WinDivert.dll", CallingConvention = CallingConvention.Cdecl, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool WinDivertSetParam(
            IntPtr handle,
            int param,
            ulong value);
    }
}
