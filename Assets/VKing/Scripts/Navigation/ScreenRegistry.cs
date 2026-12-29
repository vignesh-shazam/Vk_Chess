using System;
using System.Collections.Generic;
using UnityEngine;

namespace VKing.UI
{
    /// <summary>
    /// Centralized registry mapping unique screen IDs to UIScreen instances.
    /// Detects duplicate IDs, empty IDs, and missing/destroyed references clearly.
    /// </summary>
    public sealed class ScreenRegistry
    {
        private readonly Dictionary<string, UIScreen> _entries =
            new Dictionary<string, UIScreen>(StringComparer.Ordinal);

        public int Count => _entries.Count;

        /// <summary>
        /// Registers a screen by its ScreenId. Rejects null screens, empty IDs,
        /// and duplicate IDs bound to a different live instance.
        /// </summary>
        public bool TryRegister(UIScreen screen, out string error)
        {
            if (screen == null)
            {
                error = "Cannot register a null UIScreen.";
                return false;
            }

            string id = screen.ScreenId;
            if (string.IsNullOrWhiteSpace(id))
            {
                error = $"UIScreen on '{screen.name}' has an empty or whitespace ScreenId.";
                return false;
            }

            if (_entries.TryGetValue(id, out var existing))
            {
                if (ReferenceEquals(existing, screen))
                {
                    error = null;
                    return true; // idempotent re-register of same instance
                }

                if (existing != null)
                {
                    error = $"Duplicate ScreenId '{id}' on '{screen.name}' (already registered by '{existing.name}').";
                    return false;
                }
            }

            _entries[id] = screen;
            error = null;
            return true;
        }

        public bool Register(UIScreen screen)
        {
            if (TryRegister(screen, out string error))
                return true;
            Debug.LogError($"[ScreenRegistry] {error}");
            return false;
        }

        public bool Unregister(string screenId)
        {
            if (string.IsNullOrEmpty(screenId)) return false;
            return _entries.Remove(screenId);
        }

        public bool Unregister(UIScreen screen)
        {
            if (screen == null || string.IsNullOrEmpty(screen.ScreenId)) return false;
            if (_entries.TryGetValue(screen.ScreenId, out var existing) && ReferenceEquals(existing, screen))
                return _entries.Remove(screen.ScreenId);
            return false;
        }

        public bool Contains(string screenId) =>
            !string.IsNullOrEmpty(screenId) && _entries.TryGetValue(screenId, out var s) && s != null;

        public bool TryGet(string screenId, out UIScreen screen)
        {
            screen = null;
            if (string.IsNullOrEmpty(screenId)) return false;
            if (!_entries.TryGetValue(screenId, out var found)) return false;
            if (found == null)
            {
                _entries.Remove(screenId);
                return false;
            }
            screen = found;
            return true;
        }

        public IEnumerable<KeyValuePair<string, UIScreen>> Entries => _entries;

        public List<string> GetAllIds()
        {
            var ids = new List<string>(_entries.Count);
            foreach (var kv in _entries)
                if (kv.Value != null)
                    ids.Add(kv.Key);
            return ids;
        }

        public int PruneDestroyed()
        {
            var dead = new List<string>();
            foreach (var kv in _entries)
                if (kv.Value == null) dead.Add(kv.Key);
            foreach (var k in dead) _entries.Remove(k);
            return dead.Count;
        }

        /// <summary>Validates all registered entries and returns human-readable errors.</summary>
        public List<string> Validate(IEnumerable<string> expectedIds = null)
        {
            var errors = new List<string>();
            foreach (var kv in _entries)
            {
                if (string.IsNullOrWhiteSpace(kv.Key))
                    errors.Add("Registry contains an empty ScreenId key.");
                else if (kv.Value == null)
                    errors.Add($"ScreenId '{kv.Key}' points to a missing or destroyed UIScreen.");
            }

            if (expectedIds != null)
            {
                foreach (var id in expectedIds)
                {
                    if (!Contains(id))
                        errors.Add($"Expected ScreenId '{id}' is missing from registry.");
                }
            }

            return errors;
        }

        public void Clear() => _entries.Clear();
    }
}
