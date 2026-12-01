using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;

namespace Janhyang
{
    public static class RoomInvite
    {
        public const string Alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
        public static bool Valid(string code)
        {
            if (code == null || code.Length != 6)
                return false;
            foreach (char c in code)
                if (Alphabet.IndexOf(c) < 0)
                    return false;
            return true;
        }

        public static bool Endpoint(string address, out Uri uri)
        {
            string raw = (address ?? "").Trim();
            if (raw.IndexOf("://", StringComparison.Ordinal) < 0)
                raw = "tcp://" + raw;
            return Uri.TryCreate(raw, UriKind.Absolute, out uri) && (uri.Scheme == "tcp" || uri.Scheme == "tls") && uri.Host.Length > 0 && uri.UserInfo.Length == 0 && uri.Query.Length == 0 && uri.Fragment.Length == 0 && (uri.AbsolutePath == "/" || uri.AbsolutePath.Length == 0) && uri.Port != 0;
        }

        internal static Stream Open(TcpClient socket, Uri endpoint, string code)
        {
            socket.ReceiveTimeout = socket.SendTimeout = 5000;
            Stream stream = socket.GetStream();
            if (endpoint.Scheme == "tls")
            {
                var tls = new SslStream(stream, false);
                tls.AuthenticateAsClient(endpoint.DnsSafeHost, null, SslProtocols.Tls12, true);
                stream = tls;
            }

            Request(stream, code);
            return stream;
        }

        internal static void Request(Stream stream, string code)
        {
            var bytes = new byte[10];
            bytes[0] = 74;
            bytes[1] = 72;
            bytes[2] = Wire.Protocol;
            bytes[3] = (byte)(code == "" ? 0 : 1);
            if (code != "")
                Encoding.ASCII.GetBytes(code, 0, 6, bytes, 4);
            stream.Write(bytes, 0, bytes.Length);
        }
    }

    public sealed class RoomService : IDisposable
    {
        sealed class Arrival
        {
            public TcpClient Socket;
            public Stream Stream;
            public string Code;
        }

        readonly TcpListener listener;
        readonly X509Certificate2 certificate;
        readonly Dictionary<string, Session> rooms = new Dictionary<string, Session>();
        readonly List<string> empty = new List<string>();
        readonly HashSet<TcpClient> negotiating = new HashSet<TcpClient>();
        readonly ConcurrentQueue<Arrival> incoming = new ConcurrentQueue<Arrival>();
        readonly RandomNumberGenerator random = RandomNumberGenerator.Create();
        bool closed;
        public int Port
        {
            get
            {
                return ((IPEndPoint)listener.LocalEndpoint).Port;
            }
        }

        public int Count
        {
            get
            {
                return rooms.Count;
            }
        }

        public RoomService(IPAddress bind, int port, X509Certificate2 certificate = null)
        {
            this.certificate = certificate;
            listener = new TcpListener(bind, port);
            listener.Start(80);
        }

        void Handshake(TcpClient socket)
        {
            bool transferred = false;
            try
            {
                socket.NoDelay = true;
                socket.ReceiveTimeout = socket.SendTimeout = 5000;
                Stream stream = socket.GetStream();
                if (certificate != null)
                {
                    var tls = new SslStream(stream, false);
                    tls.AuthenticateAsServer(certificate, false, SslProtocols.Tls12, false);
                    stream = tls;
                }

                var head = new byte[10];
                Peer.ReadAll(stream, head, head.Length);
                if (head[0] != 74 || head[1] != 72 || head[2] != Wire.Protocol || head[3] > 1)
                    return;
                string code = head[3] == 0 ? "" : Encoding.ASCII.GetString(head, 4, 6);
                if (head[3] == 1 && !RoomInvite.Valid(code))
                    return;
                lock (negotiating)
                    if (!closed)
                    {
                        incoming.Enqueue(new Arrival { Socket = socket, Stream = stream, Code = code });
                        transferred = true;
                    }
            }
            catch (IOException)
            {
            }
            catch (SocketException)
            {
            }
            catch (AuthenticationException)
            {
            }
            catch (ObjectDisposedException)
            {
            }
            finally
            {
                lock (negotiating)
                    if (!transferred)
                    {
                        negotiating.Remove(socket);
                        socket.Close();
                    }
            }
        }

        string NewCode()
        {
            var bytes = new byte[6];
            var letters = new char[6];
            do
            {
                random.GetBytes(bytes);
                for (int i = 0; i < 6; i++)
                    letters[i] = RoomInvite.Alphabet[bytes[i] & 31];
            }
            while (rooms.ContainsKey(new string (letters)));
            return new string (letters);
        }

        void Seat(Arrival arrival)
        {
            Session room = null;
            if (arrival.Code.Length == 0 && rooms.Count < 32)
            {
                string code = NewCode();
                room = new Session();
                room.OpenDedicated(code);
                rooms.Add(code, room);
            }
            else if (arrival.Code.Length != 0)
                rooms.TryGetValue(arrival.Code, out room);
            if (room == null)
            {
                try
                {
                    Peer.Immediate(arrival.Socket, Wire.Packet(Wire.Reject, w => w.Write((byte)(arrival.Code.Length == 0 ? 4 : 3))), arrival.Stream);
                }
                finally
                {
                    arrival.Socket.Close();
                }

                return;
            }

            room.AcceptSeat(arrival.Socket, arrival.Stream);
        }

        public void Update(float dt)
        {
            for (int i = 0; i < 8 && listener.Pending(); i++)
            {
                TcpClient socket = listener.AcceptTcpClient();
                lock (negotiating)
                {
                    if (negotiating.Count >= 32)
                    {
                        socket.Close();
                        continue;
                    }

                    negotiating.Add(socket);
                }

                Peer.Background(delegate
                {
                    Handshake(socket);
                });
            }

            Arrival arrival;
            while (incoming.TryDequeue(out arrival))
            {
                lock (negotiating)
                    negotiating.Remove(arrival.Socket);
                try
                {
                    Seat(arrival);
                }
                catch (IOException)
                {
                    arrival.Socket.Close();
                }
                catch (SocketException)
                {
                    arrival.Socket.Close();
                }
            }

            empty.Clear();
            foreach (var pair in rooms)
            {
                pair.Value.Update(dt);
                if (pair.Value.State.Count == 0)
                {
                    pair.Value.Dispose();
                    empty.Add(pair.Key);
                }
            }

            foreach (string key in empty)
                rooms.Remove(key);
        }

        public void Dispose()
        {
            lock (negotiating)
            {
                closed = true;
                foreach (var socket in negotiating)
                    socket.Close();
                negotiating.Clear();
            }

            listener.Stop();
            foreach (var room in rooms.Values)
                room.Dispose();
            rooms.Clear();
            random.Dispose();
        }
    }
}
