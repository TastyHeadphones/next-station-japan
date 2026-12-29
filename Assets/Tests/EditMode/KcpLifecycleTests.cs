using System;
using System.Collections.Generic;
using System.Net;
using kcp2k;
using NUnit.Framework;

namespace Shiosai.Tests
{
    // Use the packaged protocol and replace only socket I/O. Each tick drains
    // exactly the supplied datagrams, independent of UDP timing or port use.
    public sealed class KcpLifecycleTests
    {
        static ArraySegment<byte> Copy(ArraySegment<byte> packet)
        {
            // KCP reuses its send buffer. Exercise relayed packets with an offset.
            var bytes = new byte[packet.Count + 1];
            bytes[0] = (byte)KcpChannel.Reliable;
            Array.Copy(packet.Array, packet.Offset, bytes, 1, packet.Count);
            return new ArraySegment<byte>(bytes, 1, packet.Count);
        }

        static ArraySegment<byte> Hello()
        {
            // Both client and server use KcpPeer.SendHello. A socketless peer
            // with no cookie generates the client's first reliable packet.
            var sent = new List<ArraySegment<byte>>();
            var peer = new KcpServerConnection(_ => {}, (m, ch) => {}, () => {},
                (code, text) => Assert.Fail(text), packet => sent.Add(Copy(packet)),
                new KcpConfig(), 0, new IPEndPoint(IPAddress.Loopback, 0));
            peer.SendHello();
            peer.TickOutgoing();
            Assert.That(sent.Count, Is.EqualTo(1));
            return sent[0];
        }

        sealed class Client : KcpClient
        {
            public readonly List<ArraySegment<byte>> Sent = new List<ArraySegment<byte>>();
            public Client() : base(() => {}, (m, ch) => {}, () => {},
                (code, text) => Assert.Fail(text), new KcpConfig()) {}
            protected override void RawSend(ArraySegment<byte> packet) => Sent.Add(Copy(packet));
        }

        sealed class Session
        {
            public readonly Server Wire;
            public readonly List<int> Opened = new List<int>();
            public readonly List<int> Closed = new List<int>();
            public readonly List<int> Data = new List<int>();
            public int Refuse;
            public Session() => Wire = new Server(this);
            public void Open(int id, IPEndPoint endpoint)
            {
                Opened.Add(id);
                if (id == Refuse) Wire.Disconnect(id);
            }
        }

        sealed class Server : KcpServer
        {
            public readonly Queue<(int, ArraySegment<byte>)> Incoming = new Queue<(int, ArraySegment<byte>)>();
            public readonly List<ArraySegment<byte>> Sent = new List<ArraySegment<byte>>();
            public int MissingPeerSends, Created;

            public Server(Session session) : base(session.Open, (id, m, ch) => session.Data.Add(id),
                session.Closed.Add, (id, code, text) => Assert.Fail(text), new KcpConfig()) {}

            protected override bool RawReceiveFrom(out ArraySegment<byte> packet, out int id)
            {
                if (Incoming.Count == 0) { packet = default; id = 0; return false; }
                (id, packet) = Incoming.Dequeue();
                return true;
            }

            protected override void RawSend(int id, ArraySegment<byte> packet)
            {
                if (!connections.ContainsKey(id)) ++MissingPeerSends;
                Sent.Add(Copy(packet));
            }

            protected override KcpServerConnection CreateConnection(int id)
            {
                ++Created;
                return base.CreateConnection(id);
            }
        }

        [Test]
        public void RefusedPeerRepliesCannotCloseAFreshConnectionInTheSameTick()
        {
            var session = new Session { Refuse = 17 };
            var server = session.Wire;
            server.Incoming.Enqueue((1, Hello()));
            server.Incoming.Enqueue((17, Hello()));
            server.TickIncoming();
            var original = server.connections[1];
            Assert.That(server.connections.ContainsKey(17), Is.False);
            Assert.That(server.Sent.Count, Is.EqualTo(5));

            var client = new Client();
            foreach (var packet in server.Sent) client.RawInput(packet);
            Assert.That(client.Sent.Count, Is.EqualTo(5));
            foreach (var packet in client.Sent) server.Incoming.Enqueue((17, packet));
            session.Refuse = 0;
            server.Incoming.Enqueue((17, Hello()));
            server.TickIncoming();

            Assert.That(server.MissingPeerSends, Is.Zero);
            Assert.That(server.Created, Is.EqualTo(3));
            Assert.That(session.Closed, Is.EqualTo(new[] {17}));
            Assert.That(session.Opened, Is.EqualTo(new[] {1, 17, 17}));
            Assert.That(server.connections[1], Is.SameAs(original));
            Assert.That(server.connections.ContainsKey(17), Is.True);
        }

        [Test]
        public void OnlyLivePeersDeliverUnreliableDataAndDisconnectOnce()
        {
            var session = new Session();
            var server = session.Wire;
            server.Incoming.Enqueue((2, Hello()));
            server.TickIncoming();
            server.TickOutgoing();
            var client = new Client();
            client.RawInput(server.Sent[0]); // Server Hello supplies the session cookie.
            client.SendData(new ArraySegment<byte>(new byte[] {42}), KcpChannel.Unreliable);
            server.Incoming.Enqueue((2, client.Sent[0]));
            server.TickIncoming();
            Assert.That(session.Data, Is.EqualTo(new[] {2}));
            client.Sent.Clear();
            client.Disconnect();
            Assert.That(client.Sent.Count, Is.EqualTo(5));
            server.Incoming.Enqueue((2, client.Sent[0]));
            server.TickIncoming();
            Assert.That(server.connections, Is.Empty);
            for (int i = 1; i < client.Sent.Count; ++i)
                server.Incoming.Enqueue((2, client.Sent[i]));
            server.TickIncoming();
            Assert.That(session.Closed, Is.EqualTo(new[] {2}));
            Assert.That(server.MissingPeerSends, Is.Zero);
            Assert.That(server.Created, Is.EqualTo(1));
        }
    }
}
