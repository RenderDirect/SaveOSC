using BlobHandles;
using BuildSoft.OscCore;
using SaveOSC.OSC;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace SaveOSC.SQL_Integration
{

    ///Single row shown in the preview DataGrid
    public class PreviewItem
    {
        public string Address { get; init; } = string.Empty;
        public string Value { get; set; } = string.Empty;
    }


    /// Live preview of incoming OSC parameters
    /// <see cref="Items"/> is ObservableCollection for UI binding; updates are then passed to the Avalonia UI thread automatically
    public class PreviewWindow : IDisposable
    {
        OSC_Communication OSC;

        private readonly Dictionary<string, PreviewItem> backing = new();
        public ObservableCollection<PreviewItem> Items { get; } = new();
        public event Action? PreviewUpdated;

        // When true, incoming OSC messages are ignored
        private volatile bool _isPaused;
        public bool IsPaused => _isPaused;

        public void Pause() => _isPaused = true;
        public void Resume() => _isPaused = false;

        public PreviewWindow(OSC_Communication master_OSC)
        {
            OSC = master_OSC;
            OSC.receivedParameters += OscDataSubscribe;
        }

        public void Clear()
        {
            List<PreviewItem> empty = new();
            PostToUi(() =>
            {
                lock (backing) backing.Clear();
                lock (Items) Items.Clear();
            });
            PreviewUpdated?.Invoke();
        }

        public void Dispose()
        {
            OSC.receivedParameters -= OscDataSubscribe;
        }

        private void OscDataSubscribe(BlobString address, OscMessageValues value)
        {
            // While paused (window minimized) skip all/disables
            if (_isPaused) return;

            if (address == OSC.reloadCondition)
            {
                Clear();
                return;
            }

            string blobToString = address.ToString();
            object converted = OSC_Conversion.ValueConvert(value);
            string valueString = converted?.ToString() ?? string.Empty;

            lock (backing)
            {
                if (backing.TryGetValue(blobToString, out var existing))
                    existing.Value = valueString;
                else
                    backing[blobToString] = new PreviewItem { Address = blobToString, Value = valueString };
            }

            RebuildItems();
            PreviewUpdated?.Invoke();
        }

        private void RebuildItems()
        {
            List<PreviewItem> snapshot;
            lock (backing)
            {
                snapshot = new List<PreviewItem>(backing.Values);
                snapshot.Sort((a, b) => string.Compare(a.Address, b.Address, StringComparison.Ordinal));
            }

            PostToUi(() =>
            {
                lock (Items)
                {
                    Items.Clear();
                    foreach (var item in snapshot) Items.Add(item);
                }
            });
        }

        private static void PostToUi(Action action)
        {
            var dispatcher = Avalonia.Threading.Dispatcher.UIThread;
            if (dispatcher.CheckAccess())
                action();
            else
                dispatcher.Post(action);
        }
    }
}
