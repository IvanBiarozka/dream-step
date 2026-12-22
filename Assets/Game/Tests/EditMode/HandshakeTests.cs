using DreamDuelArena.Server;
using NUnit.Framework;

namespace DreamDuelArena.Tests.EditMode
{
    public sealed class HandshakeTests
    {
        private static readonly HandshakeInfo Server = new HandshakeInfo(1, 100u, 200u);

        [Test]
        public void MatchingInfoIsAcceptedWhileTheServerHasRoom()
        {
            Assert.AreEqual(HandshakeResult.Accepted, HandshakeChecker.Check(Server, Server, true));
        }

        [Test]
        public void DifferentProtocolIsRejected()
        {
            HandshakeInfo client = new HandshakeInfo(2, 100u, 200u);

            Assert.AreEqual(HandshakeResult.ProtocolMismatch, HandshakeChecker.Check(Server, client, true));
        }

        [Test]
        public void DifferentContentIsRejected()
        {
            HandshakeInfo client = new HandshakeInfo(1, 101u, 200u);

            Assert.AreEqual(HandshakeResult.ContentMismatch, HandshakeChecker.Check(Server, client, true));
        }

        [Test]
        public void DifferentConfigIsRejected()
        {
            HandshakeInfo client = new HandshakeInfo(1, 100u, 201u);

            Assert.AreEqual(HandshakeResult.ConfigMismatch, HandshakeChecker.Check(Server, client, true));
        }

        [Test]
        public void AFullServerRejectsAnOtherwiseValidClient()
        {
            Assert.AreEqual(HandshakeResult.ServerFull, HandshakeChecker.Check(Server, Server, false));
        }

        [Test]
        public void TheThirdPlayerIsNotAdmitted()
        {
            ServerLifecycle lifecycle = new ServerLifecycle();
            lifecycle.Open();

            Assert.IsTrue(lifecycle.TryAdmit(1));
            Assert.IsTrue(lifecycle.TryAdmit(2));
            Assert.IsFalse(lifecycle.AcceptsPlayers);
            Assert.AreEqual(
                HandshakeResult.ServerFull,
                HandshakeChecker.Check(Server, Server, lifecycle.AcceptsPlayers));
            Assert.IsFalse(lifecycle.TryAdmit(3));
            Assert.AreEqual(2, lifecycle.PlayerCount);
        }

        [Test]
        public void RepeatingTheHandshakeChangesNothing()
        {
            ServerLifecycle lifecycle = new ServerLifecycle();
            lifecycle.Open();

            Assert.IsTrue(lifecycle.TryAdmit(1));
            Assert.IsTrue(lifecycle.TryAdmit(1));

            Assert.AreEqual(1, lifecycle.PlayerCount);
            Assert.AreEqual(LifecycleState.WaitingPlayers, lifecycle.State);
        }

        [Test]
        public void HashIsStableAndSensitiveToTheText()
        {
            Assert.AreEqual(StableHash.Of("abc"), StableHash.Of("abc"));
            Assert.AreNotEqual(StableHash.Of("abc"), StableHash.Of("abd"));
        }
    }
}
