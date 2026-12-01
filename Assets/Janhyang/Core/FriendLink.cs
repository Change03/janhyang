using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;

namespace Janhyang
{
    public static class FriendInvite
    {
        const string Alphabet = "abcdefghijklmnopqrstuvwxyz234567";
        const string Prefix = "JH4.";
        static string Pack(byte[] bytes)
        {
            var result = new StringBuilder();
            int bits = 0, carry = 0;
            foreach (byte value in bytes)
            {
                carry = (carry << 8) | value;
                bits += 8;
                while (bits >= 5)
                {
                    bits -= 5;
                    result.Append(Alphabet[(carry >> bits) & 31]);
                }
            }

            if (bits != 0)
                result.Append(Alphabet[(carry << (5 - bits)) & 31]);
            return result.ToString();
        }

        static byte[] Unpack(string text)
        {
            using (var stream = new MemoryStream())
            {
                int bits = 0, carry = 0;
                foreach (char c in text)
                {
                    int n = Alphabet.IndexOf(char.ToLowerInvariant(c));
                    if (n < 0)
                        return null;
                    carry = (carry << 5) | n;
                    bits += 5;
                    if (bits >= 8)
                    {
                        bits -= 8;
                        stream.WriteByte((byte)(carry >> bits));
                    }
                }

                return stream.ToArray();
            }
        }

        static bool IsRelay(byte[] data)
        {
            if (data == null || data.Length < 45 || data.Length > 155 || data[0] != 0 || data[33] != 1 || data[34] != 0 || data[35] != data.Length - 36)
                return false;
            string raw = Encoding.ASCII.GetString(data, 36, data.Length - 36);
            Uri uri;
            if (!Uri.TryCreate(raw, UriKind.Absolute, out uri))
                return false;
            string host = uri.DnsSafeHost.TrimEnd('.');
            return uri.Scheme == "https" && uri.IsDefaultPort && uri.UserInfo == "" && uri.AbsolutePath == "/" && uri.Fragment == "" && uri.Query == "" && (host.EndsWith(".iroh.network", StringComparison.OrdinalIgnoreCase) || host.EndsWith(".iroh.link", StringComparison.OrdinalIgnoreCase));
        }

        internal static string FromTicket(string ticket)
        {
            if (ticket == null || !ticket.StartsWith("endpoint") || ticket.Length > 900)
                return null;
            byte[] ticketBytes = Unpack(ticket.Substring(8));
            if (ticketBytes == null || ticketBytes.Length < 36 || ticketBytes[0] != 0 || ticketBytes[33] == 0 || ticketBytes[34] != 0 || ticketBytes[35] >= 128 || ticketBytes.Length < 36 + ticketBytes[35])
                return null;
            var data = new byte[36 + ticketBytes[35]];
            Buffer.BlockCopy(ticketBytes, 0, data, 0, data.Length);
            data[33] = 1;
            if (!IsRelay(data))
                return null;
            var address = Encoding.ASCII.GetString(data, 36, data.Length - 36);
            byte[] key = new byte[32];
            Buffer.BlockCopy(data, 1, key, 0, 32);
            string token = Convert.ToBase64String(key).TrimEnd('=').Replace('+', '-').Replace('/', '_');
            string host = new Uri(address).Host.TrimEnd('.');
            string route = host.EndsWith(".iroh.network") ? "N" + host.Substring(0, host.Length - 13) : "L" + host.Substring(0, host.Length - 10);
            return Prefix + (new Uri(address).Host.EndsWith(".") ? "R" : "S") + route + "." + token;
        }

        internal static string Ticket(string code)
        {
            if (code == null || code.Length > 160 || !code.StartsWith(Prefix, StringComparison.OrdinalIgnoreCase))
                return null;
            string[] parts = code.Substring(Prefix.Length).Split(new char[] { '.' }, StringSplitOptions.None);
            int split = code.LastIndexOf('.');
            if (parts.Length < 2 || split <= Prefix.Length + 2 || parts[parts.Length - 1].Length != 43)
                return null;
            char fqdn = char.ToUpperInvariant(code[Prefix.Length]);
            if (fqdn != 'S' && fqdn != 'R')
                return null;
            string region = code.Substring(Prefix.Length + 2, split - Prefix.Length - 2).ToLowerInvariant();
            foreach (char c in region)
                if (!(c >= 'a' && c <= 'z' || c >= '0' && c <= '9' || c == '-' || c == '.'))
                    return null;
            char domain = char.ToUpperInvariant(code[Prefix.Length + 1]);
            if (domain != 'N' && domain != 'L')
                return null;
            string token = code.Substring(split + 1);
            foreach (char c in token)
                if (!(c >= 'A' && c <= 'Z' || c >= 'a' && c <= 'z' || c >= '0' && c <= '9' || c == '_' || c == '-'))
                    return null;
            byte[] key;
            try
            {
                key = Convert.FromBase64String(token.Replace('-', '+').Replace('_', '/') + "=");
            }
            catch (FormatException)
            {
                return null;
            }

            string address = "https://" + region + (domain == 'N' ? ".iroh.network" : ".iroh.link") + (fqdn == 'R' ? "./" : "/");
            byte[] url = Encoding.ASCII.GetBytes(address);
            byte[] data = new byte[36 + url.Length];
            Buffer.BlockCopy(key, 0, data, 1, 32);
            data[33] = 1;
            data[35] = (byte)url.Length;
            Buffer.BlockCopy(url, 0, data, 36, url.Length);
            return IsRelay(data) ? "endpoint" + Pack(data) : null;
        }

        public static bool Valid(string code)
        {
            return Ticket(code) != null;
        }
    }

    internal sealed class FriendLink : IDisposable
    {
        public static string DirectoryOverride { get; set; }

        const string Digest = "7D6EDEF3F30C98499C36166748F7190A93ED74A2BE4E01FE9DAA889730D05C6F";
        readonly object gate = new object ();
        readonly Stopwatch timer = Stopwatch.StartNew();
        internal readonly Stopwatch Heartbeat = Stopwatch.StartNew();
        Process process;
        IntPtr job;
        volatile bool closed;
        public volatile string Code, Failure;
        public volatile Stream Duplex;
        public bool Expired
        {
            get
            {
                return timer.Elapsed.TotalSeconds > 28;
            }
        }

        readonly bool host;
        public FriendLink(bool hosting)
        {
            host = hosting;
        }

        public void Start(int localPort, string ticket)
        {
            Peer.Background(delegate
            {
                try
                {
                    string directory = DirectoryOverride ?? Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "JanhyangLink");
                    string path = Path.Combine(directory, "dumbpipe.exe");
                    using (var file = File.OpenRead(path))
                    using (var hash = SHA256.Create())
                        if (BitConverter.ToString(hash.ComputeHash(file)).Replace("-", "") != Digest)
                            throw new InvalidDataException();
                    int port = localPort;
                    if (!host)
                    {
                        var reserve = new TcpListener(IPAddress.Loopback, 0);
                        reserve.Start();
                        try
                        {
                            port = ((IPEndPoint)reserve.LocalEndpoint).Port;
                        }
                        finally
                        {
                            reserve.Stop();
                        }
                    }

                    var info = new ProcessStartInfo(path, host ? "listen-tcp --host 127.0.0.1:" + port + " -v --custom-alpn utf8:janhyang-match-v6" : "connect-tcp --addr 127.0.0.1:" + port + " " + ticket + " --custom-alpn utf8:janhyang-match-v6");
                    info.UseShellExecute = false;
                    info.CreateNoWindow = true;
                    info.RedirectStandardInput = info.RedirectStandardOutput = info.RedirectStandardError = true;
                    info.WorkingDirectory = directory;
                    info.EnvironmentVariables.Remove("IROH_SECRET");
                    lock (gate)
                    {
                        if (closed)
                            return;
                        process = new Process
                        {
                            StartInfo = info
                        };
                        process.ErrorDataReceived += delegate (object sender, DataReceivedEventArgs e)
                        {
                            const string prefix = "dumbpipe connect-tcp ";
                            if (!host || e.Data == null || !e.Data.StartsWith(prefix, StringComparison.Ordinal))
                                return;
                            string code = FriendInvite.FromTicket(e.Data.Substring(prefix.Length).Trim());
                            if (code != null)
                                Code = code;
                        };
                        process.EnableRaisingEvents = true;
                        process.Exited += delegate
                        {
                            Failure = "연결이 종료됐습니다. 방장이 방을 열어 둔 상태에서 다시 시도하세요.";
                        };
                        process.Start();
                        job = ChildLifetime.Attach(process.Handle);
                        process.BeginErrorReadLine();
                        process.BeginOutputReadLine();
                    }

                    if (!host)
                    {
                        while (!closed && Failure == null && !Expired)
                        {
                            var client = new TcpClient();
                            try
                            {
                                client.Connect(IPAddress.Loopback, port);
                            }
                            catch (SocketException)
                            {
                                client.Close();
                                System.Threading.Thread.Sleep(75);
                                continue;
                            }

                            client.NoDelay = true;
                            client.ReceiveTimeout = 16000;
                            client.SendTimeout = 3000;
                            var stream = client.GetStream();
                            byte[] knock =
                            {
                                2,
                                0,
                                Wire.Knock,
                                Wire.Protocol
                            };
                            stream.Write(knock, 0, knock.Length);
                            lock (gate)
                            {
                                if (closed)
                                    client.Close();
                                else
                                    Duplex = stream;
                            }

                            break;
                        }
                    }
                }
                catch (Exception e)
                {
                    Failure = e is FileNotFoundException || e is DirectoryNotFoundException || e is InvalidDataException ? "연결 모듈을 찾을 수 없습니다. Windows 배포 ZIP 전체를 풀고 다시 여세요." : "인터넷 연결을 시작하지 못했습니다. 네트워크를 확인하고 다시 시도하세요.";
                }
            });
        }

        public void Dispose()
        {
            lock (gate)
            {
                closed = true;
                if (Duplex != null)
                {
                    Duplex.Dispose();
                    Duplex = null;
                }

                if (job != IntPtr.Zero)
                {
                    ChildLifetime.Release(job);
                    job = IntPtr.Zero;
                }

                if (process != null)
                {
                    try
                    {
                        if (!process.HasExited)
                            process.Kill();
                    }
                    catch (InvalidOperationException)
                    {
                    }
                    catch (System.ComponentModel.Win32Exception)
                    {
                    }

                    process.Dispose();
                    process = null;
                }
            }
        }

        static class ChildLifetime
        {
            [StructLayout(LayoutKind.Sequential)]
            struct Basic
            {
                public long ProcessTime, JobTime;
                public uint Flags;
                public UIntPtr Min, Max;
                public uint Active;
                public UIntPtr Affinity;
                public uint Priority, Schedule;
            }

            [StructLayout(LayoutKind.Sequential)]
            struct Extended
            {
                public Basic Limits;
                public ulong Read, Write, Other, ReadBytes, WriteBytes, OtherBytes;
                public UIntPtr ProcessMemory, JobMemory, PeakProcess, PeakJob;
            }

            [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
            static extern IntPtr CreateJobObject(IntPtr attributes, string name);
            [DllImport("kernel32.dll")]
            static extern bool SetInformationJobObject(IntPtr job, int kind, ref Extended limits, uint length);
            [DllImport("kernel32.dll")]
            static extern bool AssignProcessToJobObject(IntPtr job, IntPtr process);
            [DllImport("kernel32.dll")]
            static extern bool CloseHandle(IntPtr handle);
            public static IntPtr Attach(IntPtr process)
            {
                IntPtr handle = CreateJobObject(IntPtr.Zero, null);
                if (handle == IntPtr.Zero)
                    return handle;
                var limits = new Extended();
                limits.Limits.Flags = 0x2000;
                if (SetInformationJobObject(handle, 9, ref limits, (uint)Marshal.SizeOf(typeof(Extended))) && AssignProcessToJobObject(handle, process))
                    return handle;
                CloseHandle(handle);
                return IntPtr.Zero;
            }

            public static void Release(IntPtr handle)
            {
                CloseHandle(handle);
            }
        }
    }

    public partial class Session
    {
        FriendLink friend;
        public bool IsFriendRoom
        {
            get
            {
                return friend != null;
            }
        }

        public string FriendCode
        {
            get
            {
                return friend == null ? null : friend.Code;
            }
        }

        public bool OpenFriends()
        {
            Leave();
            try
            {
                listener = new TcpListener(IPAddress.Loopback, 0);
                listener.Start(4);
                Port = ((IPEndPoint)listener.LocalEndpoint).Port;
                CreateLocalArena(Role.Host);
                friend = new FriendLink(true);
                friend.Start(Port, null);
                return true;
            }
            catch (SocketException)
            {
                Leave();
                Notice = "친구 방을 열지 못했습니다.";
                return false;
            }
        }

        public void JoinFriends(string code)
        {
            Leave();
            string ticket = FriendInvite.Ticket((code ?? "").Trim());
            if (ticket == null)
            {
                Notice = "방장이 복사한 JH4. 초대 코드 전체를 붙여넣으세요.";
                return;
            }

            RoleNow = Role.Joining;
            friend = new FriendLink(false);
            friend.Code = code.Trim();
            friend.Start(0, ticket);
        }

        void UpdateFriends()
        {
            if (friend == null)
                return;
            if (friend.Failure != null || RoleNow == Role.Guest && friend.Heartbeat.Elapsed.TotalSeconds > 7 || friend.Expired && (RoleNow == Role.Joining || RoleNow == Role.Host && friend.Code == null))
            {
                string error = friend.Failure ?? (RoleNow == Role.Guest ? "방장과의 연결이 종료됐습니다." : "방의 인터넷 경로를 찾지 못했습니다. 방을 다시 열거나 코드를 확인하세요.");
                Leave();
                Notice = error;
                return;
            }

            if (RoleNow == Role.Joining && server == null && friend.Duplex != null)
                server = new Peer(null, friend.Duplex);
        }
    }
}
