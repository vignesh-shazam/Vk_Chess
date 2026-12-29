using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace VKing.UI.Screens
{
    /// <summary>
    /// Lightweight splash screen animator.
    /// All animation runs in coroutines — no Update() polling.
    /// Designed for low-end Android devices: no particle systems,
    /// no post-processing, no expensive shaders.
    ///
    /// Wired by VKChessScreenFactory via reflection after generation.
    /// </summary>
    public class SplashScreenAnimator : MonoBehaviour
    {
        // ── Inspector refs (wired by builder) ────────────────────────────────
        [Header("Logo")]
        [SerializeField] private CanvasGroup _logoGroup;        // fade
        [SerializeField] private RectTransform _logoTransform;  // scale
        [SerializeField] private Image _logoGlow;               // pulse

        [Header("Hero Chess Pieces")]
        [SerializeField] private CanvasGroup _kingGroup;
        [SerializeField] private RectTransform _kingTransform;
        [SerializeField] private RectTransform _raysTransform;

        [Header("Tagline")]
        [SerializeField] private CanvasGroup _taglineGroup;

        [Header("Loading section")]
        [SerializeField] private CanvasGroup _loadingGroup;
        [SerializeField] private Image _barFillImage;           // glow on fill

        [Header("Particles — UI dots")]
        [SerializeField] private RectTransform[] _particles;    // small gold dots

        [Header("Screen fade")]
        [SerializeField] private CanvasGroup _screenFade;       // black overlay, starts alpha=1

        [Header("Timing")]
        [SerializeField] private float _fadeInDuration    = 0.6f;
        [SerializeField] private float _scaleFromPercent  = 0.85f;
        [SerializeField] private float _glowPulsePeriod   = 2.0f;
        [SerializeField] private float _fadeOutDuration   = 0.5f;

        private Coroutine _glowCoroutine;
        private Coroutine _particleCoroutine;

        // ── Public API called by SplashScreen ─────────────────────────────────

        private void OnDisable()
        {
            StopAllCoroutines();
            _glowCoroutine = null;
            _particleCoroutine = null;
        }

        /// <summary>Play intro animation (called on screen show).</summary>
        public void PlayIntro()
        {
            StopAllCoroutines();
            StartCoroutine(IntroSequence());
        }

        /// <summary>Start the loading bar glow (called once bar begins).</summary>
        public void StartLoadingGlow()
        {
            if (_glowCoroutine != null) StopCoroutine(_glowCoroutine);
            _glowCoroutine = StartCoroutine(GlowPulse());
        }

        /// <summary>Fade the screen to black then invoke callback.</summary>
        public void PlayOutro(System.Action onComplete)
        {
            StartCoroutine(OutroFade(onComplete));
        }

        // ── Sequences ────────────────────────────────────────────────────────

        IEnumerator IntroSequence()
        {
            // Instant-hide logo, hero pieces, tagline, loading; screen starts black
            SetAlpha(_logoGroup,    0f);
            SetAlpha(_kingGroup,    0f);
            SetAlpha(_taglineGroup, 0f);
            SetAlpha(_loadingGroup, 0f);
            if (_screenFade != null) _screenFade.alpha = 1f;
            if (_logoTransform != null) _logoTransform.localScale = Vector3.one * _scaleFromPercent;
            if (_kingTransform != null) _kingTransform.localScale = Vector3.one * 0.90f;

            // 1. Fade in screen (reveal cinematic background)
            yield return StartCoroutine(FadeCanvasGroup(_screenFade, 1f, 0f, _fadeInDuration * 0.55f));

            // 2. Logo + Crown fade-in + scale up
            yield return StartCoroutine(FadeAndScale(_logoGroup, _logoTransform,
                0f, 1f, _scaleFromPercent, 1f, _fadeInDuration * 0.85f));

            // 3. Central King & flanking chess pieces reveal
            if (_kingGroup != null)
            {
                yield return StartCoroutine(FadeAndScale(_kingGroup, _kingTransform,
                    0f, 1f, 0.90f, 1f, _fadeInDuration * 0.85f));
            }

            // 4. Tagline (skip if accidentally wired to the same group as logo) + Loading bar fade-in
            if (_taglineGroup != null && !ReferenceEquals(_taglineGroup, _logoGroup))
                yield return StartCoroutine(FadeCanvasGroup(_taglineGroup, 0f, 1f, _fadeInDuration * 0.4f));
            yield return StartCoroutine(FadeCanvasGroup(_loadingGroup, 0f, 1f, _fadeInDuration * 0.5f));

            // 5. Start continuous glow pulse (replace any existing glow coroutine) + particle drift
            if (_glowCoroutine != null) StopCoroutine(_glowCoroutine);
            if (_particleCoroutine != null) StopCoroutine(_particleCoroutine);
            _glowCoroutine     = StartCoroutine(GlowPulse());
            _particleCoroutine = StartCoroutine(ParticleDrift());
        }

        IEnumerator OutroFade(System.Action onComplete)
        {
            if (_glowCoroutine    != null) StopCoroutine(_glowCoroutine);
            if (_particleCoroutine != null) StopCoroutine(_particleCoroutine);

            yield return StartCoroutine(FadeCanvasGroup(_screenFade, 0f, 1f, _fadeOutDuration));
            onComplete?.Invoke();
        }

        // ── Logo glow pulse ───────────────────────────────────────────────────

        IEnumerator GlowPulse()
        {
            if (_logoGlow == null) yield break;
            float half = _glowPulsePeriod * 0.5f;
            while (true)
            {
                yield return StartCoroutine(FadeImage(_logoGlow, 0.0f, 0.35f, half));
                yield return StartCoroutine(FadeImage(_logoGlow, 0.35f, 0.0f, half));
            }
        }

        // ── Particle drift (UI dots floating upward) ─────────────────────────

        IEnumerator ParticleDrift()
        {
            if (_particles == null || _particles.Length == 0) yield break;

            // Assign random starting positions across 1920x1080 landscape
            const float xRange = 860f;
            const float maxY   = 540f;
            const float wrapY  = -520f;

            for (int i = 0; i < _particles.Length; i++)
            {
                if (_particles[i] == null) continue;
                float startY = Random.Range(-460f, 380f);
                _particles[i].anchoredPosition = new Vector2(Random.Range(-xRange, xRange), startY);
                _particles[i].gameObject.SetActive(true);
            }

            float speed = 42f;    // px per second upward

            while (true)
            {
                float dt = Time.deltaTime;
                if (_raysTransform != null)
                    _raysTransform.Rotate(0f, 0f, 3.5f * dt);

                for (int i = 0; i < _particles.Length; i++)
                {
                    if (_particles[i] == null) continue;
                    var pos = _particles[i].anchoredPosition;
                    pos.y += speed * dt;
                    if (pos.y > maxY)
                    {
                        pos.y = wrapY;
                        pos.x = Random.Range(-xRange, xRange);
                    }
                    _particles[i].anchoredPosition = pos;
                }
                yield return null;   // one frame per step — lightweight
            }
        }

        // ── Primitive animation helpers ───────────────────────────────────────

        static IEnumerator FadeCanvasGroup(CanvasGroup cg, float from, float to, float dur)
        {
            if (cg == null) yield break;
            cg.alpha = from;
            float t = 0f;
            while (t < dur)
            {
                t += Time.deltaTime;
                cg.alpha = Mathf.Lerp(from, to, t / dur);
                yield return null;
            }
            cg.alpha = to;
        }

        static IEnumerator FadeAndScale(CanvasGroup cg, RectTransform rt,
            float alphaFrom, float alphaTo,
            float scaleFrom, float scaleTo, float dur)
        {
            if (cg == null) yield break;
            cg.alpha = alphaFrom;
            if (rt != null) rt.localScale = Vector3.one * scaleFrom;
            float t = 0f;
            while (t < dur)
            {
                t += Time.deltaTime;
                float p = Mathf.SmoothStep(0f, 1f, t / dur);
                cg.alpha = Mathf.Lerp(alphaFrom, alphaTo, p);
                if (rt != null) rt.localScale = Vector3.one * Mathf.Lerp(scaleFrom, scaleTo, p);
                yield return null;
            }
            cg.alpha = alphaTo;
            if (rt != null) rt.localScale = Vector3.one * scaleTo;
        }

        static IEnumerator FadeImage(Image img, float from, float to, float dur)
        {
            if (img == null) yield break;
            float t = 0f;
            Color c = img.color;
            while (t < dur)
            {
                t += Time.deltaTime;
                c.a   = Mathf.Lerp(from, to, t / dur);
                img.color = c;
                yield return null;
            }
            c.a = to; img.color = c;
        }

        static void SetAlpha(CanvasGroup cg, float a)
        { if (cg != null) cg.alpha = a; }
    }
}
