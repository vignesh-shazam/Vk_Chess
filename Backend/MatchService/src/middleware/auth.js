/**
 * JWT verification middleware & shared service-role Supabase client.
 * Uses Supabase's auth.getUser() to validate access tokens server-side.
 * Never trust the client's self-reported userId or admin/banned flags.
 */

const crypto = require('crypto');
const { createClient } = require('@supabase/supabase-js');

let _supabase = null;
let _startupDiagLogged = false;

const EMAIL_RE = /[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Za-z]{2,}/g;
const JWT_RE = /eyJ[A-Za-z0-9_-]+\.[A-Za-z0-9_-]+\.[A-Za-z0-9_-]+/g;
const KEY_RE = /\bsb_(?:secret|publishable)_[A-Za-z0-9_-]+/g;
const LONG_TOKEN_RE = /[A-Za-z0-9_+/=-]{32,}/g;

class AuthServiceError extends Error {
  constructor(message, { statusCode = 401, code = 'unauthorized' } = {}) {
    super(message);
    this.name = 'AuthServiceError';
    this.statusCode = statusCode;
    this.code = code;
  }
}

function sanitizeLogText(raw) {
  if (raw === null || raw === undefined) return 'none';
  return String(raw)
    .replace(JWT_RE, '[JWT]')
    .replace(EMAIL_RE, '[EMAIL]')
    .replace(KEY_RE, '[SUPABASE_KEY]')
    .replace(LONG_TOKEN_RE, '[REDACTED]')
    .replace(/\s+/g, ' ')
    .trim()
    .slice(0, 160) || 'none';
}

function describeSupabaseConfig() {
  const rawUrl = process.env.SUPABASE_URL;
  const rawKey = process.env.SUPABASE_SERVICE_ROLE_KEY;
  const hasUrl = typeof rawUrl === 'string' && rawUrl.length > 0;
  const hasKey = typeof rawKey === 'string' && rawKey.length > 0;
  const urlWhitespace = hasUrl && rawUrl !== rawUrl.trim();
  const keyWhitespace = hasKey && rawKey !== rawKey.trim();
  const trimmedUrl = hasUrl ? rawUrl.trim() : '';
  const trimmedKey = hasKey ? rawKey.trim() : '';
  const urlQuoted = trimmedUrl.startsWith('"') || trimmedUrl.startsWith("'");
  const keyQuoted = trimmedKey.startsWith('"') || trimmedKey.startsWith("'");

  let urlHost = 'missing';
  let urlProtocol = 'missing';
  let urlPath = 'missing';
  if (trimmedUrl) {
    try {
      const parsed = new URL(trimmedUrl.replace(/^["']|["']$/g, ''));
      urlHost = parsed.hostname;
      urlProtocol = parsed.protocol;
      urlPath = parsed.pathname || '/';
    } catch {
      urlHost = 'invalid_url';
      urlProtocol = 'invalid_url';
      urlPath = 'invalid_url';
    }
  }

  let keyPrefix = 'empty';
  let keyHash8 = 'none';
  if (trimmedKey) {
    const clean = trimmedKey.replace(/^["']|["']$/g, '');
    if (clean.startsWith('sb_secret_')) keyPrefix = 'sb_secret_';
    else if (clean.startsWith('sb_publishable_')) keyPrefix = 'sb_publishable_';
    else if (clean.startsWith('eyJ')) keyPrefix = 'jwt';
    else keyPrefix = 'other';
    keyHash8 = crypto.createHash('sha256').update(rawKey).digest('hex').slice(0, 8);
  }

  return {
    hasUrl,
    urlProtocol,
    urlHost,
    urlPath,
    urlWhitespace,
    urlQuoted,
    hasKey,
    keyPrefix,
    keyLen: hasKey ? rawKey.length : 0,
    keyHash8,
    keyWhitespace,
    keyQuoted
  };
}

function logSanitizedConfigOnce() {
  if (_startupDiagLogged) return;
  _startupDiagLogged = true;
  const info = describeSupabaseConfig();
  console.log(
    `[Auth] config hasUrl=${info.hasUrl} urlProtocol=${info.urlProtocol} urlHost=${info.urlHost} urlPath=${info.urlPath}` +
    ` urlWhitespace=${info.urlWhitespace} urlQuoted=${info.urlQuoted}` +
    ` hasKey=${info.hasKey} keyPrefix=${info.keyPrefix} keyLen=${info.keyLen} keyHash8=${info.keyHash8}` +
    ` keyWhitespace=${info.keyWhitespace} keyQuoted=${info.keyQuoted}`
  );
}

function classifyGetUserError(error) {
  const errName = sanitizeLogText(error?.name || 'Error');
  const errStatus = typeof error?.status === 'number' ? error.status : 0;
  const errCode = sanitizeLogText(error?.code || 'none');
  const errMsg = sanitizeLogText(error?.message || 'unknown');
  const lowerMsg = errMsg.toLowerCase();

  const isConfigKeyError =
    lowerMsg.includes('invalid api key') ||
    lowerMsg.includes('no api key found') ||
    lowerMsg.includes('apikey');
  const isUpstreamError =
    errName === 'AuthRetryableFetchError' ||
    errStatus >= 500 ||
    (errStatus === 0 && (lowerMsg.includes('fetch failed') || lowerMsg.includes('network') || lowerMsg.includes('timeout')));

  if (isConfigKeyError) {
    return { statusCode: 503, code: 'server_unconfigured', errName, errStatus, errCode, errMsg };
  }
  if (isUpstreamError) {
    return { statusCode: 503, code: 'auth_upstream_error', errName, errStatus, errCode, errMsg };
  }
  return { statusCode: 401, code: 'unauthorized', errName, errStatus, errCode, errMsg };
}

function getServiceSupabase() {
  if (_supabase) return _supabase;
  logSanitizedConfigOnce();
  if (!process.env.SUPABASE_URL || !process.env.SUPABASE_SERVICE_ROLE_KEY) {
    const cfg = describeSupabaseConfig();
    console.log(
      `[Auth] config_missing hasUrl=${cfg.hasUrl} hasKey=${cfg.hasKey} mapped=503:server_unconfigured`
    );
    throw new AuthServiceError('Supabase server configuration missing', {
      statusCode: 503,
      code: 'server_unconfigured'
    });
  }
  try {
    _supabase = createClient(
      process.env.SUPABASE_URL,
      process.env.SUPABASE_SERVICE_ROLE_KEY,
      { auth: { autoRefreshToken: false, persistSession: false } }
    );
  } catch (err) {
    const cfg = describeSupabaseConfig();
    const safeMsg = sanitizeLogText(err?.message);
    console.log(
      `[Auth] client_init_failed name=${sanitizeLogText(err?.name || 'Error')} msg="${safeMsg}"` +
      ` urlProtocol=${cfg.urlProtocol} urlHost=${cfg.urlHost} urlPath=${cfg.urlPath}` +
      ` keyPrefix=${cfg.keyPrefix} keyHash8=${cfg.keyHash8} mapped=503:server_unconfigured`
    );
    throw new AuthServiceError(`Supabase client initialization failed: ${safeMsg}`, {
      statusCode: 503,
      code: 'server_unconfigured'
    });
  }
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
 * Rejects missing, invalid, expired, and anonymous tokens with 401 AuthServiceError.
 * Rejects missing/invalid server configuration or upstream auth errors with 503 AuthServiceError.
 * Returns { userId, email, userMetadata } on success, throws on failure.
 */
async function verifyToken(accessToken, deps = {}) {
  if (!accessToken || typeof accessToken !== 'string') {
    throw new AuthServiceError('No access token provided', {
      statusCode: 401,
      code: 'missing_token'
    });
  }

  let supabase;
  if (deps.supabase) {
    supabase = deps.supabase;
  } else {
    supabase = getServiceSupabase();
  }

  let result;
  try {
    result = await supabase.auth.getUser(accessToken);
  } catch (thrown) {
    const cls = classifyGetUserError(thrown);
    const cfg = describeSupabaseConfig();
    console.log(
      `[Auth] verify_exception name=${cls.errName} status=${cls.errStatus} code=${cls.errCode}` +
      ` msg="${cls.errMsg}" mapped=503:auth_upstream_error` +
      ` urlHost=${cfg.urlHost} keyPrefix=${cfg.keyPrefix} keyHash8=${cfg.keyHash8}`
    );
    throw new AuthServiceError(`Token verification failed: ${cls.errMsg}`, {
      statusCode: 503,
      code: 'auth_upstream_error'
    });
  }

  const { data, error } = result || {};

  if (error || !data?.user?.id) {
    const cls = classifyGetUserError(error || { name: 'AuthError', message: 'unknown' });
    const cfg = describeSupabaseConfig();
    console.log(
      `[Auth] verify_failed name=${cls.errName} status=${cls.errStatus} code=${cls.errCode}` +
      ` hasErr=${Boolean(error)} hasUser=${Boolean(data?.user?.id)}` +
      ` msg="${cls.errMsg}" mapped=${cls.statusCode}:${cls.code}` +
      ` urlHost=${cfg.urlHost} keyPrefix=${cfg.keyPrefix} keyHash8=${cfg.keyHash8}`
    );
    throw new AuthServiceError(`Token verification failed: ${cls.errMsg}`, {
      statusCode: cls.statusCode,
      code: cls.code
    });
  }

  if (data.user.is_anonymous === true) {
    throw new AuthServiceError('Anonymous sessions are not allowed', {
      statusCode: 401,
      code: 'anonymous_forbidden'
    });
  }

  return {
    userId:       data.user.id,
    email:        data.user.email,
    userMetadata: data.user.user_metadata || {}
  };
}

function respondAuthError(res, err, respondFn) {
  if (err?.statusCode === 503) {
    return respondFn(res, 503, {
      error: err.code || 'server_unconfigured',
      message: 'Authentication service is temporarily unavailable.'
    });
  }
  return respondFn(res, 401, {
    error: 'unauthorized',
    message: 'Invalid or expired token.'
  });
}

module.exports = {
  verifyToken,
  extractBearerToken,
  getServiceSupabase,
  AuthServiceError,
  respondAuthError,
  sanitizeLogText,
  describeSupabaseConfig,
  classifyGetUserError
};
