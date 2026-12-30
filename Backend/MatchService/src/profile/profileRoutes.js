/**
 * Authenticated player profile endpoints (server-verified identity only).
 *
 * Routes:
 *   GET   /profile/me      — read own safe profile DTO (404 if missing, 403 if banned)
 *   POST  /profile/ensure  — idempotently create missing own profile (safe defaults only)
 *   PATCH /profile/me      — update allowlisted fields only (display_name, avatar_local_id, avatar_url)
 *
 * Security invariants:
 *   - Uses verified Supabase JWT strictly; ignores any client-supplied id/userId/playerId.
 *   - Preserves Stage 0 pgTAP 42501 privilege denial on direct client UPDATE public.profiles.
 *   - Rejects any privileged field submitted in PATCH body with 403.
 *   - Never logs access tokens, JWTs, or secret keys.
 */

const crypto = require('crypto');
const {
  verifyToken: defaultVerifyToken,
  extractBearerToken,
  getServiceSupabase: defaultGetSupabase
} = require('../middleware/auth');

const PROFILE_SELECT_COLS = [
  'id', 'username', 'display_name', 'avatar_url', 'avatar_local_id',
  'games_played', 'games_won', 'games_lost', 'games_drawn',
  'rating', 'rating_peak', 'is_banned', 'created_at'
].join(',');

const PRIVILEGED_FIELDS = new Set([
  'id', 'user_id', 'player_id', 'is_admin', 'is_banned',
  'rating', 'rating_peak', 'games_played', 'games_won',
  'games_lost', 'games_drawn', 'coin_balance', 'created_at', 'username'
]);

const ALLOWED_PATCH_FIELDS = new Set(['display_name', 'avatar_local_id', 'avatar_url']);
const DISPLAY_NAME_RE = /^[a-zA-Z0-9_\- ]+$/;
const AVATAR_ID_RE    = /^[a-zA-Z0-9_\-]{1,64}$/;

function toPublicProfileDto(row) {
  return {
    id:              row.id,
    username:        row.username,
    display_name:    row.display_name,
    avatar_url:      row.avatar_url ?? null,
    avatar_local_id: row.avatar_local_id ?? null,
    games_played:    row.games_played ?? 0,
    games_won:       row.games_won ?? 0,
    games_lost:      row.games_lost ?? 0,
    games_drawn:     row.games_drawn ?? 0,
    rating:          row.rating ?? 1200,
    rating_peak:     row.rating_peak ?? 1200,
    created_at:      row.created_at ?? null
  };
}

function validateDisplayName(raw) {
  if (typeof raw !== 'string') return { error: 'invalid_display_name' };
  const cleaned = raw.replace(/[\x00-\x1F\x7F]/g, '').replace(/<[^>]*>/g, '').replace(/\s{3,}/g, '  ').trim();
  if (cleaned.length < 2 || cleaned.length > 32) return { error: 'display_name_length' };
  if (!DISPLAY_NAME_RE.test(cleaned)) return { error: 'display_name_chars' };
  return { value: cleaned };
}

function validateAvatarUrl(raw) {
  if (raw === null) return { value: null };
  if (typeof raw !== 'string' || raw.length > 512) return { error: 'invalid_avatar_url' };
  const trimmed = raw.trim();
  if (!trimmed) return { value: null };
  try {
    const parsed = new URL(trimmed);
    if (parsed.protocol !== 'https:') return { error: 'avatar_url_must_be_https' };
    return { value: parsed.toString() };
  } catch {
    return { error: 'invalid_avatar_url' };
  }
}

function buildBaseUsername(verified) {
  const emailPrefix = typeof verified.email === 'string' ? verified.email.split('@')[0] : '';
  const metaName = verified.userMetadata?.username || verified.userMetadata?.full_name || '';
  const raw = (metaName || emailPrefix || 'player').toLowerCase().replace(/[^a-z0-9_\-]/g, '');
  const trimmed = raw.slice(0, 24);
  return trimmed.length >= 2 ? trimmed : 'player';
}

function respond(res, status, body) {
  return res.status(status).json(body);
}

function createProfileHandlers(deps = {}) {
  const verifyTokenFn = deps.verifyToken || defaultVerifyToken;
  const getSupabaseFn = deps.getSupabase || defaultGetSupabase;

  async function authenticate(req, res) {
    const token = extractBearerToken(req);
    if (!token) {
      respond(res, 401, { error: 'unauthorized', message: 'Missing bearer token.' });
      return null;
    }
    try {
      return await verifyTokenFn(token);
    } catch {
      respond(res, 401, { error: 'unauthorized', message: 'Invalid or expired token.' });
      return null;
    }
  }

  async function handleGetProfileMe(req, res) {
    const verified = await authenticate(req, res);
    if (!verified) return;

    let supabase;
    try { supabase = getSupabaseFn(); }
    catch { return respond(res, 503, { error: 'server_unconfigured' }); }

    const { data, error } = await supabase
      .from('profiles')
      .select(PROFILE_SELECT_COLS)
      .eq('id', verified.userId)
      .maybeSingle();

    if (error) {
      console.error(`[Profile] get_me failed code=${error.code || 'unknown'}`);
      return respond(res, 500, { error: 'profile_lookup_failed' });
    }
    if (!data) {
      return respond(res, 404, { error: 'profile_not_found', message: 'Profile has not been initialized yet.' });
    }
    if (data.is_banned) {
      return respond(res, 403, { error: 'account_banned', message: 'Account is suspended.' });
    }

    return respond(res, 200, toPublicProfileDto(data));
  }

  async function handleEnsureProfile(req, res) {
    const verified = await authenticate(req, res);
    if (!verified) return;

    let supabase;
    try { supabase = getSupabaseFn(); }
    catch { return respond(res, 503, { error: 'server_unconfigured' }); }

    const existing = await supabase
      .from('profiles')
      .select(PROFILE_SELECT_COLS)
      .eq('id', verified.userId)
      .maybeSingle();

    if (existing.error) {
      console.error(`[Profile] ensure_lookup failed code=${existing.error.code || 'unknown'}`);
      return respond(res, 500, { error: 'profile_lookup_failed' });
    }
    if (existing.data) {
      if (existing.data.is_banned) {
        return respond(res, 403, { error: 'account_banned', message: 'Account is suspended.' });
      }
      return respond(res, 200, toPublicProfileDto(existing.data));
    }

    const body = req.body && typeof req.body === 'object' ? req.body : {};
    let displayName = 'Player';
    if (body.display_name !== undefined && body.display_name !== null) {
      const checked = validateDisplayName(body.display_name);
      if (checked.value) displayName = checked.value;
    } else if (verified.userMetadata?.full_name || verified.userMetadata?.name) {
      const checked = validateDisplayName(verified.userMetadata.full_name || verified.userMetadata.name);
      if (checked.value) displayName = checked.value;
    }

    let avatarUrl = null;
    if (body.avatar_url !== undefined) {
      const checkedUrl = validateAvatarUrl(body.avatar_url);
      if (checkedUrl.value) avatarUrl = checkedUrl.value;
    }

    const baseUsername = buildBaseUsername(verified);
    let lastError = null;

    for (let attempt = 0; attempt < 4; attempt++) {
      const username = attempt === 0
        ? baseUsername
        : `${baseUsername.slice(0, 20)}_${crypto.randomBytes(3).toString('hex')}`;

      // Explicitly force safe non-privileged defaults server-side.
      const insertRow = {
        id:           verified.userId,
        username,
        display_name: displayName,
        avatar_url:   avatarUrl,
        is_admin:     false,
        is_banned:    false
      };

      const { data: created, error: insertErr } = await supabase
        .from('profiles')
        .insert(insertRow)
        .select(PROFILE_SELECT_COLS)
        .single();

      if (!insertErr && created) {
        return respond(res, 201, toPublicProfileDto(created));
      }

      lastError = insertErr;
      if (insertErr?.code === '23505') {
        // Check if another concurrent request already created this user's profile row.
        const raceCheck = await supabase
          .from('profiles')
          .select(PROFILE_SELECT_COLS)
          .eq('id', verified.userId)
          .maybeSingle();
        if (!raceCheck.error && raceCheck.data) {
          if (raceCheck.data.is_banned) return respond(res, 403, { error: 'account_banned' });
          return respond(res, 200, toPublicProfileDto(raceCheck.data));
        }
        continue; // Username collision; retry with suffix.
      }
      break;
    }

    console.error(`[Profile] ensure_insert failed code=${lastError?.code || 'unknown'}`);
    return respond(res, 500, { error: 'profile_create_failed' });
  }

  async function handlePatchProfileMe(req, res) {
    const verified = await authenticate(req, res);
    if (!verified) return;

    const body = req.body;
    if (!body || typeof body !== 'object' || Array.isArray(body)) {
      return respond(res, 400, { error: 'invalid_body' });
    }

    const keys = Object.keys(body);
    if (keys.length === 0) {
      return respond(res, 400, { error: 'empty_update' });
    }

    for (const k of keys) {
      if (PRIVILEGED_FIELDS.has(k)) {
        return respond(res, 403, { error: 'privileged_field_forbidden', message: `Field '${k}' cannot be updated by client.` });
      }
      if (!ALLOWED_PATCH_FIELDS.has(k)) {
        return respond(res, 400, { error: 'unknown_field', message: `Unsupported field '${k}'.` });
      }
    }

    const updates = {};
    if (Object.prototype.hasOwnProperty.call(body, 'display_name')) {
      const checked = validateDisplayName(body.display_name);
      if (checked.error) {
        return respond(res, 400, { error: checked.error, message: 'Display name must be 2-32 valid characters.' });
      }
      updates.display_name = checked.value;
    }
    if (Object.prototype.hasOwnProperty.call(body, 'avatar_local_id')) {
      if (body.avatar_local_id === null) {
        updates.avatar_local_id = null;
      } else if (typeof body.avatar_local_id !== 'string' || !AVATAR_ID_RE.test(body.avatar_local_id.trim())) {
        return respond(res, 400, { error: 'invalid_avatar_local_id' });
      } else {
        updates.avatar_local_id = body.avatar_local_id.trim();
      }
    }
    if (Object.prototype.hasOwnProperty.call(body, 'avatar_url')) {
      const checkedUrl = validateAvatarUrl(body.avatar_url);
      if (checkedUrl.error) {
        return respond(res, 400, { error: checkedUrl.error, message: 'Avatar URL must use HTTPS.' });
      }
      updates.avatar_url = checkedUrl.value;
    }

    let supabase;
    try { supabase = getSupabaseFn(); }
    catch { return respond(res, 503, { error: 'server_unconfigured' }); }

    const current = await supabase
      .from('profiles')
      .select('id, is_banned')
      .eq('id', verified.userId)
      .maybeSingle();

    if (current.error) {
      console.error(`[Profile] patch_check failed code=${current.error.code || 'unknown'}`);
      return respond(res, 500, { error: 'profile_lookup_failed' });
    }
    if (!current.data) {
      return respond(res, 404, { error: 'profile_not_found' });
    }
    if (current.data.is_banned) {
      return respond(res, 403, { error: 'account_banned', message: 'Account is suspended.' });
    }

    const { data: updated, error: updateErr } = await supabase
      .from('profiles')
      .update(updates)
      .eq('id', verified.userId)
      .select(PROFILE_SELECT_COLS)
      .single();

    if (updateErr || !updated) {
      console.error(`[Profile] patch_update failed code=${updateErr?.code || 'unknown'}`);
      return respond(res, 500, { error: 'profile_update_failed' });
    }

    return respond(res, 200, toPublicProfileDto(updated));
  }

  return {
    handleGetProfileMe,
    handleEnsureProfile,
    handlePatchProfileMe
  };
}

const defaultHandlers = createProfileHandlers();

module.exports = {
  createProfileHandlers,
  handleGetProfileMe:   defaultHandlers.handleGetProfileMe,
  handleEnsureProfile:  defaultHandlers.handleEnsureProfile,
  handlePatchProfileMe: defaultHandlers.handlePatchProfileMe,
  PRIVILEGED_FIELDS,
  ALLOWED_PATCH_FIELDS
};
