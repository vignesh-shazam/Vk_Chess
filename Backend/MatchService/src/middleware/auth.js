/**
 * JWT verification middleware.
 * Uses Supabase's JWT secret to validate access tokens.
 * Never trust the client's self-reported userId — always extract from the token.
 */

const { createClient } = require('@supabase/supabase-js');

let _supabase = null;

function getSupabase() {
  if (_supabase) return _supabase;
  _supabase = createClient(
    process.env.SUPABASE_URL,
    process.env.SUPABASE_SERVICE_ROLE_KEY
  );
  return _supabase;
}

/**
 * Verify a Supabase JWT access token.
 * Returns { userId, email } on success, throws on failure.
 */
async function verifyToken(accessToken) {
  if (!accessToken) throw new Error('No access token provided');

  const supabase = getSupabase();
  const { data, error } = await supabase.auth.getUser(accessToken);

  if (error || !data?.user) {
    throw new Error(`Token verification failed: ${error?.message ?? 'unknown'}`);
  }

  return {
    userId: data.user.id,
    email:  data.user.email
  };
}

module.exports = { verifyToken };
