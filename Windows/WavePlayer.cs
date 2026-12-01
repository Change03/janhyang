using System;
using System.Runtime.InteropServices;
using System.Threading;

namespace Janhyang.Desktop
{
    sealed class WavePlayer : IDisposable
    {
        [StructLayout(LayoutKind.Sequential, Pack = 2)]
        struct Format
        {
            public ushort Tag, Channels;
            public uint Rate, Average;
            public ushort Align, Bits, Extra;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct Header
        {
            public IntPtr Data;
            public uint Length, Recorded;
            public UIntPtr User;
            public uint Flags, Loops;
            public IntPtr Next;
            public UIntPtr Reserved;
        }

        [DllImport("winmm.dll")]
        static extern uint waveOutOpen(out IntPtr h, uint device, ref Format format, IntPtr cb, IntPtr user, uint flags);
        [DllImport("winmm.dll")]
        static extern uint waveOutPrepareHeader(IntPtr h, IntPtr head, uint size);
        [DllImport("winmm.dll")]
        static extern uint waveOutWrite(IntPtr h, IntPtr head, uint size);
        [DllImport("winmm.dll")]
        static extern uint waveOutUnprepareHeader(IntPtr h, IntPtr head, uint size);
        [DllImport("winmm.dll")]
        static extern uint waveOutReset(IntPtr h);
        [DllImport("winmm.dll")]
        static extern uint waveOutClose(IntPtr h);
        readonly Soundscape mix;
        readonly Thread worker;
        volatile bool stopped;
        public WavePlayer(Soundscape mixer)
        {
            mix = mixer;
            worker = new Thread(Run);
            worker.IsBackground = true;
            worker.Start();
        }

        void Run()
        {
            var fmt = new Format
            {
                Tag = 1,
                Channels = 2,
                Rate = Soundscape.Rate,
                Average = Soundscape.Rate * 4,
                Align = 4,
                Bits = 16
            };
            IntPtr handle;
            if (waveOutOpen(out handle, 0xffffffff, ref fmt, IntPtr.Zero, IntPtr.Zero, 0) != 0)
                return;
            int size = Marshal.SizeOf(typeof(Header)), flagsOffset = (int)Marshal.OffsetOf(typeof(Header), "Flags");
            var headers = new IntPtr[3];
            var buffers = new IntPtr[3];
            var prepared = new bool[3];
            var sent = new bool[3];
            var floats = new float[512];
            var pcm = new short[floats.Length];
            try
            {
                for (int i = 0; i < 3; i++)
                {
                    buffers[i] = Marshal.AllocHGlobal(pcm.Length * 2);
                    headers[i] = Marshal.AllocHGlobal(size);
                    Marshal.StructureToPtr(new Header { Data = buffers[i], Length = (uint)(pcm.Length * 2) }, headers[i], false);
                    if (waveOutPrepareHeader(handle, headers[i], (uint)size) != 0)
                        return;
                    prepared[i] = true;
                }

                while (!stopped)
                {
                    for (int i = 0; i < 3; i++)
                    {
                        if (sent[i] && (Marshal.ReadInt32(headers[i], flagsOffset) & 1) == 0)
                            continue;
                        mix.Fill(floats);
                        for (int j = 0; j < floats.Length; j++)
                            pcm[j] = (short)(Room.Clamp(floats[j], -1, 1) * 27000);
                        Marshal.Copy(pcm, 0, buffers[i], pcm.Length);
                        if (waveOutWrite(handle, headers[i], (uint)size) != 0)
                            return;
                        sent[i] = true;
                    }

                    Thread.Sleep(4);
                }
            }
            finally
            {
                waveOutReset(handle);
                for (int i = 0; i < 3; i++)
                {
                    if (prepared[i])
                        waveOutUnprepareHeader(handle, headers[i], (uint)size);
                    if (headers[i] != IntPtr.Zero)
                        Marshal.FreeHGlobal(headers[i]);
                    if (buffers[i] != IntPtr.Zero)
                        Marshal.FreeHGlobal(buffers[i]);
                }

                waveOutClose(handle);
            }
        }

        public void Dispose()
        {
            stopped = true;
            if (worker.IsAlive)
                worker.Join(600);
        }
    }
}
