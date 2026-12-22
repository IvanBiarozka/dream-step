using System.Collections.Generic;
using DreamDuelArena.Server;
using NUnit.Framework;

namespace DreamDuelArena.Tests.EditMode
{
    public sealed class ServerLifecycleTests
    {
        private readonly List<LifecycleState> seen = new List<LifecycleState>();

        [Test]
        public void StartsIdleAndOpensForPlayers()
        {
            ServerLifecycle lifecycle = new ServerLifecycle();

            Assert.AreEqual(LifecycleState.Idle, lifecycle.State);
            Assert.IsFalse(lifecycle.AcceptsPlayers);

            lifecycle.Open();

            Assert.AreEqual(LifecycleState.WaitingPlayers, lifecycle.State);
            Assert.IsTrue(lifecycle.AcceptsPlayers);
        }

        [Test]
        public void TheMatchStartsWhenTheSecondPlayerArrives()
        {
            ServerLifecycle lifecycle = Opened();

            lifecycle.TryAdmit(1);
            Assert.AreEqual(LifecycleState.WaitingPlayers, lifecycle.State);

            lifecycle.TryAdmit(2);
            Assert.AreEqual(LifecycleState.InMatch, lifecycle.State);
        }

        [Test]
        public void ALeavingPlayerBeforeTheMatchOnlyFreesTheSlot()
        {
            ServerLifecycle lifecycle = Opened();
            lifecycle.TryAdmit(1);

            lifecycle.Remove(1);

            Assert.AreEqual(LifecycleState.WaitingPlayers, lifecycle.State);
            Assert.AreEqual(0, lifecycle.PlayerCount);
            Assert.IsTrue(lifecycle.AcceptsPlayers);
        }

        [Test]
        public void DisconnectDuringTheMatchFinishesItWithThatPlayerAsTheLoser()
        {
            ServerLifecycle lifecycle = InMatch();

            lifecycle.Remove(2);

            Assert.AreEqual(LifecycleState.Finished, lifecycle.State);
            Assert.AreEqual(FinishReason.Disconnect, lifecycle.Reason);
            Assert.AreEqual(2, lifecycle.LoserId);
        }

        [Test]
        public void ATimeoutDuringTheMatchIsATechnicalLoss()
        {
            ServerLifecycle lifecycle = InMatch();

            lifecycle.ReportTimeout(1);

            Assert.AreEqual(LifecycleState.Finished, lifecycle.State);
            Assert.AreEqual(FinishReason.TechnicalLoss, lifecycle.Reason);
            Assert.AreEqual(1, lifecycle.LoserId);
        }

        [Test]
        public void ATimeoutOfAStrangerOrBeforeTheMatchChangesNothing()
        {
            ServerLifecycle waiting = Opened();
            waiting.TryAdmit(1);
            waiting.ReportTimeout(1);
            ServerLifecycle running = InMatch();
            running.ReportTimeout(99);

            Assert.AreEqual(LifecycleState.WaitingPlayers, waiting.State);
            Assert.AreEqual(LifecycleState.InMatch, running.State);
        }

        [Test]
        public void AFinishedMatchAdmitsNobodyAndExitsAfterTheLinger()
        {
            ServerLifecycle lifecycle = InMatch();
            lifecycle.Finish(FinishReason.Completed, 1);

            Assert.IsFalse(lifecycle.TryAdmit(3));

            lifecycle.Tick(ServerLifecycle.FinishedLingerSeconds - 1f);
            Assert.AreEqual(LifecycleState.Finished, lifecycle.State);

            lifecycle.Tick(1f);
            Assert.AreEqual(LifecycleState.Exited, lifecycle.State);
        }

        [Test]
        public void ARematchTurnsTheFinishedMatchBackIntoARunningOne()
        {
            ServerLifecycle lifecycle = InMatch();
            lifecycle.Finish(FinishReason.Completed, 1);

            bool isRestarted = lifecycle.TryRematch();

            Assert.IsTrue(isRestarted);
            Assert.AreEqual(LifecycleState.InMatch, lifecycle.State);
            Assert.AreEqual(FinishReason.None, lifecycle.Reason);
            Assert.AreEqual(ServerLifecycle.NoPlayer, lifecycle.LoserId);
        }

        [Test]
        public void NoRematchAfterAPlayerLeft()
        {
            ServerLifecycle lifecycle = InMatch();
            lifecycle.Remove(1);

            bool isRestarted = lifecycle.TryRematch();

            Assert.IsFalse(isRestarted);
            Assert.AreEqual(LifecycleState.Finished, lifecycle.State);
        }

        [Test]
        public void ASecondFinishKeepsTheFirstResult()
        {
            ServerLifecycle lifecycle = InMatch();
            lifecycle.Remove(1);

            lifecycle.ReportTimeout(2);
            lifecycle.Finish(FinishReason.Completed, 2);

            Assert.AreEqual(FinishReason.Disconnect, lifecycle.Reason);
            Assert.AreEqual(1, lifecycle.LoserId);
        }

        [Test]
        public void EveryStateChangeIsAnnounced()
        {
            ServerLifecycle lifecycle = new ServerLifecycle();
            lifecycle.StateChanged += seen.Add;

            lifecycle.Open();
            lifecycle.TryAdmit(1);
            lifecycle.TryAdmit(2);
            lifecycle.Remove(1);
            lifecycle.Tick(ServerLifecycle.FinishedLingerSeconds);

            CollectionAssert.AreEqual(
                new[]
                {
                    LifecycleState.WaitingPlayers,
                    LifecycleState.InMatch,
                    LifecycleState.Finished,
                    LifecycleState.Exited,
                },
                seen);
        }

        private static ServerLifecycle Opened()
        {
            ServerLifecycle lifecycle = new ServerLifecycle();
            lifecycle.Open();
            return lifecycle;
        }

        private static ServerLifecycle InMatch()
        {
            ServerLifecycle lifecycle = Opened();
            lifecycle.TryAdmit(1);
            lifecycle.TryAdmit(2);
            return lifecycle;
        }
    }
}
