// Copyright (c) OMS contributors. Licensed under the MIT Licence.

using System;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using osu.Game.Online;
using osu.Game.Online.API;

namespace osu.Game.Tests.NonVisual
{
    [TestFixture]
    public class PersistentEndpointClientConnectorTest
    {
        [Test]
        public async Task TestImmediateSignInAfterLogoutReplacesTheSession()
        {
            using var api = new DummyAPIAccess();
            using var connector = new TestConnector(api);
            var first = new TaskCompletionSource<TestConnection>(TaskCreationOptions.RunContinuationsAsynchronously);
            var second = new TaskCompletionSource<TestConnection>(TaskCreationOptions.RunContinuationsAsynchronously);
            connector.IsConnected.BindValueChanged(change =>
            {
                if (!change.NewValue)
                    return;

                var connection = (TestConnection)connector.CurrentConnection!;
                if (!first.TrySetResult(connection))
                    second.TrySetResult(connection);
            });

            connector.Start();
            var original = await first.Task.WaitAsync(TimeSpan.FromSeconds(5));
            api.SetState(APIState.Offline);
            api.SetState(APIState.Online);
            var replacement = await second.Task.WaitAsync(TimeSpan.FromSeconds(5));
            Assert.That(replacement, Is.Not.SameAs(original));
            Assert.That(original.Disposals, Is.EqualTo(1));
            api.SetState(APIState.Offline);
            await connector.Reconnect();
        }

        [Test]
        public async Task TestTransientApiFailureKeepsTheSession()
        {
            using var api = new DummyAPIAccess();
            using var connector = new TestConnector(api);
            await connector.Reconnect();
            var original = (TestConnection)connector.CurrentConnection!;

            api.SetState(APIState.Failing);
            await connector.Reconnect();
            Assert.That(connector.IsConnected.Value, Is.True);
            Assert.That(connector.CurrentConnection, Is.SameAs(original));
            Assert.That(original.Disposals, Is.Zero);

            api.SetState(APIState.Offline);
            await connector.Reconnect();
            Assert.That(original.Disposals, Is.EqualTo(1));
            Assert.That(connector.CurrentConnection, Is.Null);
        }

        [Test]
        public async Task TestOfflineWithdrawsConnectionBeforeDisposing()
        {
            using var api = new DummyAPIAccess();
            using var connector = new TestConnector(api);
            await connector.Reconnect();
            var original = (TestConnection)connector.CurrentConnection!;
            original.Disposing = () =>
            {
                Assert.That(connector.CurrentConnection, Is.Null);
                Assert.That(connector.IsConnected.Value, Is.False);
            };

            api.SetState(APIState.Offline);
            await connector.Reconnect();
            await connector.Reconnect();
            Assert.That(original.Disposals, Is.EqualTo(1));
            Assert.That(connector.CurrentConnection, Is.Null);
        }

        [TestCase(true)]
        [TestCase(false)]
        public async Task TestServerShutdownOrClosedTransportReplacesConnection(bool explicitReconnect)
        {
            using var api = new DummyAPIAccess();
            using var connector = new TestConnector(api);
            await connector.Reconnect();
            var original = (TestConnection)connector.CurrentConnection!;

            if (explicitReconnect)
                await connector.Reconnect();
            else
                await original.Close();

            Assert.That(original.Disposals, Is.EqualTo(1));
            Assert.That(connector.CurrentConnection, Is.Not.Null.And.Not.SameAs(original));
            Assert.That(connector.IsConnected.Value, Is.True);
            api.SetState(APIState.Offline);
            await connector.Reconnect();
        }

        private sealed class TestConnector : PersistentEndpointClientConnector
        {
            public TestConnector(IAPIProvider api)
                : base(api)
            {
            }

            protected override Task<PersistentEndpointClient> BuildConnectionAsync(CancellationToken cancellationToken) =>
                Task.FromResult<PersistentEndpointClient>(new TestConnection());
        }

        private sealed class TestConnection : PersistentEndpointClient
        {
            public Action? Disposing;
            public int Disposals { get; private set; }

            public Task Close() => InvokeClosed(null);

            public override Task ConnectAsync(CancellationToken cancellationToken) => Task.CompletedTask;

            public override ValueTask DisposeAsync()
            {
                Disposals++;
                Disposing?.Invoke();
                return base.DisposeAsync();
            }
        }
    }
}
