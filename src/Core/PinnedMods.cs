using System;
using System.Collections.Generic;
using System.Threading;
using BepInEx.Configuration;

namespace OC2ModSettings
{
    internal sealed class PinnedMods : IDisposable
    {
        internal const string FixedFirstGuid = "com.ch3ngyz.plugin.HostUtilities";
        internal static bool IsFixed(string guid) { return StringComparer.Ordinal.Equals(guid, FixedFirstGuid); }
        private sealed class ConfigurationManagerAttributes { public readonly bool Browsable = false; }
        private readonly ConfigEntry<string> entry, groupEntry;
        private readonly object gate = new object();
        private HashSet<string> values, groupValues;
        private int revision;
        internal int Revision { get { return Interlocked.CompareExchange(ref revision, 0, 0); } }
        internal PinnedMods(ConfigFile file)
        {
            entry = file.Bind("Navigation", "PinnedMods", "", new ConfigDescription(
                "Pinned MOD GUIDs, one per line. Display names may change without losing pins.", null,
                new ConfigurationManagerAttributes()));
            groupEntry = file.Bind("Navigation", "PinnedGroups", "", new ConfigDescription(
                "Pinned settings groups by owner GUID and stable category key.", null, new ConfigurationManagerAttributes()));
            values = Read(entry.Value); groupValues = Read(groupEntry.Value);
            entry.SettingChanged += Changed; groupEntry.SettingChanged += Changed;
        }
        private static HashSet<string> Read(string raw)
        { return new HashSet<string>((raw ?? "").Split(new char[] { '\n' }, StringSplitOptions.RemoveEmptyEntries), StringComparer.Ordinal); }
        private void Changed(object sender, EventArgs args)
        {
            lock (gate) { values = Read(entry.Value); groupValues = Read(groupEntry.Value); }
            Interlocked.Increment(ref revision);
        }
        internal bool Contains(string guid) { lock (gate) return !IsFixed(guid) && values.Contains(guid); }
        internal bool ContainsGroup(string guid, string category)
        { lock (gate) return groupValues.Contains(GroupKey(guid, category)); }
        private static string GroupKey(string guid, string category)
        {
            // Encode both segments so even embedded newlines cannot collide with another pin.
            return Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(guid)) + ":"
                + Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(category));
        }
        internal int Compare(ModConfig a, ModConfig b)
        {
            int order = IsFixed(b.Guid).CompareTo(IsFixed(a.Guid));
            if (order == 0) order = Contains(b.Guid).CompareTo(Contains(a.Guid));
            return order == 0 ? StringComparer.Ordinal.Compare(a.Guid, b.Guid) : order;
        }
        internal CommitResult Toggle(string guid)
        {
            if (IsFixed(guid)) return new CommitResult { Success = true, ActualValue = entry.Value };
            return TogglePin(entry, guid);
        }
        internal CommitResult ToggleGroup(string guid, string category)
        { return TogglePin(groupEntry, GroupKey(guid, category)); }
        private CommitResult TogglePin(ConfigEntry<string> target, string key)
        {
            List<string> next;
            lock (gate)
            {
                bool modPin = target == entry;
                HashSet<string> copy = new HashSet<string>(modPin ? values : groupValues, StringComparer.Ordinal);
                if (modPin) copy.Remove(FixedFirstGuid);
                if (!copy.Remove(key)) copy.Add(key);
                next = new List<string>(copy);
            }
            next.Sort(StringComparer.Ordinal);
            return ConfigCommit.Apply(new SettingRow { Entry = target, Metadata = EntryMetadata.Read(target, null) }, string.Join("\n", next.ToArray()));
        }
        public void Dispose() { entry.SettingChanged -= Changed; groupEntry.SettingChanged -= Changed; }
    }
}
