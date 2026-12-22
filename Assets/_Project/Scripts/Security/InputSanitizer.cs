using System;
using System.Collections.Generic;

namespace ChessRealms.Security
{
    /// <summary>
    /// Input sanitizer for all user-supplied text in VigMate.
    ///
    /// Strips or encodes:
    ///   - HTML/script tags (XSS prevention)
    ///   - SQL comment sequences (injection prevention)
    ///   - Null bytes and control characters
    ///   - Excessive whitespace
    ///
    /// Applied to:
    ///   - Display names and usernames
    ///   - Chat messages (before server send)
    ///   - Report details
    ///   - Any field that goes to Supabase or is displayed to other players
    ///
    /// Note: SQL injection protection for Supabase is also enforced at the
    /// server via parameterised queries and RLS. This is defence-in-depth.
    /// </summary>
    public static class InputSanitizer
    {
        private static readonly string[] DangerousPatterns = {
            "<script", "</script>", "javascript:", "onerror=", "onload=",
            "' OR ", "\" OR ", "'--", "\"--", "; DROP ", "; DELETE ",
            "UNION SELECT", "INSERT INTO", "UPDATE SET", "exec(", "xp_"
        };

        /// <summary>
        /// Sanitize user input. Returns the cleaned string.
        /// Never returns null — returns empty string for null input.
        /// </summary>
        public static string Sanitize(string input)
        {
            if (string.IsNullOrEmpty(input)) return string.Empty;

            var result = input;

            // Strip null bytes and control characters
            result = System.Text.RegularExpressions.Regex.Replace(result, @"[\x00-\x08\x0B\x0C\x0E-\x1F\x7F]", "");

            // Remove dangerous patterns (case-insensitive)
            foreach (var pattern in DangerousPatterns)
                result = System.Text.RegularExpressions.Regex.Replace(
                    result, System.Text.RegularExpressions.Regex.Escape(pattern), "",
                    System.Text.RegularExpressions.RegexOptions.IgnoreCase);

            // Strip HTML tags
            result = System.Text.RegularExpressions.Regex.Replace(result, "<[^>]*>", "");

            // Collapse excessive whitespace
            result = System.Text.RegularExpressions.Regex.Replace(result, @"\s{3,}", "  ");

            return result.Trim();
        }

        /// <summary>Validate a username: 2-32 chars, alphanumeric + underscore + hyphen.</summary>
        public static bool IsValidUsername(string username)
        {
            if (string.IsNullOrEmpty(username)) return false;
            if (username.Length < 2 || username.Length > 32) return false;
            return System.Text.RegularExpressions.Regex.IsMatch(username, @"^[a-zA-Z0-9_\-]+$");
        }

        /// <summary>Validate a chat message: not empty, max 200 chars, sanitised.</summary>
        public static (bool valid, string sanitised) ValidateChatMessage(string message)
        {
            if (string.IsNullOrWhiteSpace(message)) return (false, "");
            var clean = Sanitize(message);
            if (clean.Length > 200) clean = clean.Substring(0, 200);
            if (string.IsNullOrWhiteSpace(clean)) return (false, "");
            return (true, clean);
        }
    }

    /// <summary>
    /// Token-bucket rate limiter for preventing abuse.
    /// Thread-safe; each key gets its own bucket.
    /// </summary>
    public sealed class RateLimiter
    {
        private readonly int    _maxRequests;
        private readonly double _windowSeconds;
        private readonly Dictionary<string, (int count, DateTime windowStart)> _buckets = new();
        private readonly object _lock = new();

        public RateLimiter(int maxRequests, int windowSeconds)
        {
            _maxRequests   = maxRequests;
            _windowSeconds = windowSeconds;
        }

        /// <summary>Returns true if the request is allowed; false if rate-limited.</summary>
        public bool TryConsume(string key)
        {
            lock (_lock)
            {
                var now = DateTime.UtcNow;
                if (!_buckets.TryGetValue(key, out var bucket) ||
                    (now - bucket.windowStart).TotalSeconds >= _windowSeconds)
                {
                    _buckets[key] = (1, now);
                    return true;
                }

                if (bucket.count < _maxRequests)
                {
                    _buckets[key] = (bucket.count + 1, bucket.windowStart);
                    return true;
                }

                return false; // rate-limited
            }
        }

        /// <summary>Returns remaining requests in the current window for a key.</summary>
        public int GetRemaining(string key)
        {
            lock (_lock)
            {
                if (!_buckets.TryGetValue(key, out var bucket)) return _maxRequests;
                var now = DateTime.UtcNow;
                if ((now - bucket.windowStart).TotalSeconds >= _windowSeconds) return _maxRequests;
                return Math.Max(0, _maxRequests - bucket.count);
            }
        }

        /// <summary>Manually reset a key (e.g. after a ban is lifted).</summary>
        public void Reset(string key) { lock (_lock) { _buckets.Remove(key); } }
    }
}
