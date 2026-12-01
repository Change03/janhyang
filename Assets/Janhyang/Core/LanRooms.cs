using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;

namespace Janhyang
{
    public sealed class ListedRoom
    {
        internal int Id;
        public string Address;
        public int Seats;
    }

    public sealed class LanRooms : IDisposable
    {
        static readonly byte[] query = { 74, 72, Wire.Protocol, 63 };
        readonly List<ListedRoom> rooms = new List<ListedRoom>();
        public IList<ListedRoom> Found { get; private set; }
        UdpClient host, browser;
        int hostId, port, attempts;
        bool loopback;
        float elapsed;
        public bool Searching { get { return browser != null; } }
        public LanRooms() { Found = rooms.AsReadOnly(); }

        public bool Advertise(int gamePort)
        {
            try
            {
                host = new UdpClient(new IPEndPoint(IPAddress.Any, gamePort));
                hostId = Guid.NewGuid().GetHashCode();
                return true;
            }
            catch (SocketException) { return false; }
        }

        public void Search(int gamePort, bool localOnly = false)
        {
            CloseBrowser();
            rooms.Clear();
            elapsed = 0;
            attempts = 0;
            port = gamePort;
            loopback = localOnly;
            try
            {
                browser = new UdpClient(new IPEndPoint(IPAddress.Any, 0));
                browser.EnableBroadcast = !localOnly;
            }
            catch (SocketException) { CloseBrowser(); }
        }

        public void Update(float dt, RoundState state)
        {
            if (host != null)
            {
                try
                {
                    var sender = new IPEndPoint(IPAddress.Any, 0);
                    for (int i = 0; i < 8 && host.Client.Poll(0, SelectMode.SelectRead); i++)
                    {
                        var data = host.Receive(ref sender);
                        if (state == null || state.Phase != Phase.Lobby || state.Count >= 3 ||
                            data.Length != 4 || data[0] != 74 || data[1] != 72 || data[2] != Wire.Protocol || data[3] != 63)
                            continue;
                        byte[] reply = { 74, 72, Wire.Protocol, 33, (byte)state.Count, 0, 0, 0, 0 };
                        Buffer.BlockCopy(BitConverter.GetBytes(hostId), 0, reply, 5, 4);
                        host.Send(reply, reply.Length, sender);
                    }
                }
                catch (SocketException) { }
            }
            if (browser == null)
                return;
            elapsed += dt;
            if (attempts < 3 && elapsed >= attempts * .51f)
            {
                attempts++;
                SendQuery(IPAddress.Loopback);
                if (!loopback)
                    SendQuery(IPAddress.Broadcast);
            }
            try
            {
                var sender = new IPEndPoint(IPAddress.Any, 0);
                for (int i = 0; i < 12 && browser.Client.Poll(0, SelectMode.SelectRead); i++)
                {
                    var data = browser.Receive(ref sender);
                    if (sender.Port != port || data.Length != 9 || data[0] != 74 || data[1] != 72 ||
                        data[2] != Wire.Protocol || data[3] != 33 || data[4] < 1 || data[4] > 2)
                        continue;
                    int id = BitConverter.ToInt32(data, 5);
                    var found = rooms.Find(room => room.Id == id);
                    if (found == null)
                    {
                        if (rooms.Count >= 32)
                            continue;
                        found = new ListedRoom { Id = id };
                        rooms.Add(found);
                    }
                    if (found.Address == null || !IPAddress.IsLoopback(sender.Address))
                        found.Address = sender.ToString();
                    found.Seats = data[4];
                }
            }
            catch (SocketException) { }
            if (elapsed >= 1.8f)
                CloseBrowser();
        }

        void SendQuery(IPAddress destination)
        {
            try { browser.Send(query, query.Length, new IPEndPoint(destination, port)); }
            catch (SocketException) { }
        }

        void CloseBrowser()
        {
            if (browser != null)
                browser.Close();
            browser = null;
        }

        public void Dispose()
        {
            CloseBrowser();
            if (host != null)
                host.Close();
            host = null;
            rooms.Clear();
        }
    }
}
