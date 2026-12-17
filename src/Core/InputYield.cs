using System;
using System.Collections.Generic;

namespace OC2ModSettings
{
    // Main-thread only. Keep the close-frame edge away from other input readers.
    internal sealed class InputYield : IDisposable
    {
        private sealed class Subscription : IDisposable
        {
            private InputYield owner;
            internal Action<bool> Callback;
            internal Subscription(InputYield owner, Action<bool> callback) { this.owner = owner; Callback = callback; }
            public void Dispose()
            {
                if (owner == null) return;
                owner.subscriptions.Remove(this); owner = null; Callback = null;
            }
        }

        private readonly List<Subscription> subscriptions = new List<Subscription>();
        private readonly Action<Exception> report;
        private bool open, disposed;
        private int closeFrame;

        internal InputYield(Action<Exception> report) { this.report = report; }
        internal bool Active { get; private set; }

        internal IDisposable Subscribe(Action<bool> callback)
        {
            if (callback == null) throw new ArgumentNullException("callback");
            if (disposed) throw new ObjectDisposedException("InputYield");
            Subscription lease = new Subscription(this, callback);
            subscriptions.Add(lease);
            Notify(callback);
            return lease;
        }

        internal void SetPageOpen(bool value, int frame)
        {
            if (disposed || open == value) return;
            open = value;
            if (open) Publish(true);
            else closeFrame = frame;
        }

        internal void Tick(int frame)
        {
            if (Active && !open && frame != closeFrame) Publish(false);
        }

        private void Publish(bool value)
        {
            if (Active == value) return;
            Active = value;
            foreach (Subscription lease in subscriptions.ToArray()) Notify(lease.Callback);
        }

        private void Notify(Action<bool> callback)
        {
            if (callback == null) return;
            try { callback(Active); }
            catch (Exception error) { report(error); }
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            Publish(false);
            while (subscriptions.Count > 0) subscriptions[subscriptions.Count - 1].Dispose();
        }
    }
}
