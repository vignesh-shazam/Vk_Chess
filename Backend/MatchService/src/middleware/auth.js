/**
 * JWT verification middleware & shared service-role Supabase client.
 * Uses Supabase's auth.getUser() to validate access tokens server-side.
 * Never trust the client's self-reported userId or admin/banned flags.
 */

const { createClient } = require('@supabase/supabase-js');

let _supabase = null;

function getServiceSupabase() {
  if (_supabase) return _supabase;
  if (!process.env.SUPABASE_URL || !process.env.SUPABASE_SERVICE_ROLE_KEY) {
    throw new Error('Supabase server configuration missing');
  }
  _supabase = createClient(
    process.env.SUPABASE_URL,
    process.env.SUPABASE_SERVICE_ROLE_KEY,
    { auth: { autoRefreshToken: false, persistSession: false } }
  );
  return _supabase;
}

function extractBearerToken(req) {
  const header = req?.headers?.authorization || req?.headers?.Authorization || '';
  if (typeof header !== 'string' || !header.startsWith('Bearer ')) return null;
  const token = header.slice(7).trim();
  return token.length > 0 ? token : null;
}

/**
 * Verify a Supabase JWT access token.
 * Rejects missing, invalid, expired, and anonymous tokens.
 * Returns { userId, email, userMetadata } on success, throws on failure.
 */
async function verifyToken(accessToken, deps = {}) {
  if (!accessToken || typeof accessToken !== 'string') {
    throw new Error('No access token provided');
  }

  const supabase = deps.supabase || getServiceSupabase();
  const { data, error } = await supabase.auth.getUser(accessToken);

  if (error || !data?.user?.id) {
    throw new Error(`Token verification failed: ${error?.message ?? 'unknown'}`);
  }

  if (data.user.is_anonymous === true) {
    throw new Error('Anonymous sessions are not allowed');
  }

  return {
    userId:       data.user.id,
    email:        data.user.email,
    userMetadata: data.user.user_metadata || {}
  };
}

module.exports = { verifyToken, extractBearerToken, getServiceSupabase };
