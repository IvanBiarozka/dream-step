using DreamDuelArena.Server;
using NUnit.Framework;

namespace DreamDuelArena.Tests.EditMode
{
    public sealed class ClientWatchdogTests
    {
        [Test]
        public void ASteadyStreamStaysActive()
        {
            ClientWatchdog dog = new ClientWatchdog(3, 6);

            for (int i = 0; i < 100; i++)
                Assert.AreEqual(WatchdogState.Active, dog.Observe(true));
        }

        [Test]
        public void SilenceFirstReleasesHeldButtonsThenTimesOut()
        {
            ClientWatchdog dog = new ClientWatchdog(3, 6);

            Assert.AreEqual(WatchdogState.Active, dog.Observe(false));
            Assert.AreEqual(WatchdogState.Active, dog.Observe(false));
            Assert.AreEqual(WatchdogState.HeldReleased, dog.Observe(false));
            Assert.AreEqual(WatchdogState.HeldReleased, dog.Observe(false));
            Assert.AreEqual(WatchdogState.HeldReleased, dog.Observe(false));
            Assert.AreEqual(WatchdogState.TimedOut, dog.Observe(false));
        }

        [Test]
        public void InputBeforeTheTimeoutBringsTheClientBack()
        {
            ClientWatchdog dog = new ClientWatchdog(3, 6);

            for (int i = 0; i < 4; i++)
                dog.Observe(false);

            Assert.AreEqual(WatchdogState.HeldReleased, dog.State);
            Assert.AreEqual(WatchdogState.Active, dog.Observe(true));
            Assert.AreEqual(0, dog.SilentTicks);
        }

        [Test]
        public void ATimeoutIsFinalUntilReset()
        {
            ClientWatchdog dog = new ClientWatchdog(1, 2);
            dog.Observe(false);
            dog.Observe(false);

            Assert.AreEqual(WatchdogState.TimedOut, dog.Observe(true));

            dog.Reset();

            Assert.AreEqual(WatchdogState.Active, dog.Observe(true));
        }
    }
}
