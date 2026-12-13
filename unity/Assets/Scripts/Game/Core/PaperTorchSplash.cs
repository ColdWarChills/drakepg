using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace PaperTorchGames
{
    /// <summary>
    /// Self-contained, resolution-independent Paper Torch Games studio splash intro
    /// (Dog-Ear Corner Wick variant). Zero external textures, shaders, or codecs needed.
    ///
    /// Quick start:
    ///   1) Put this script anywhere in Assets/Scripts/
    ///   2) Option A: Add PaperTorchSplash to an empty GameObject in a dedicated Splash scene
    ///      and set `nextSceneName` in the Inspector.
    ///   3) Option B: Call `PaperTorchSplash.PlayOverlay(() => ShowTitleScreen());` from your
    ///      boot script to play it as a fullscreen overlay before your title screen.
    /// </summary>
    public class PaperTorchSplash : MonoBehaviour
    {
        [Header("Playback")]
        [Tooltip("Optional scene to load automatically when the splash finishes (leave empty if using PlayOverlay callback).")]
        public string nextSceneName = "";
        public bool showStudioTitle = true;
        public bool allowSkip = true;
        [Range(0.5f, 2f)] public float playbackSpeed = 1f;
        public int canvasSortOrder = 9999;

        [Header("Optional Audio")]
        [Tooltip("Full 3.9s synced splash SFX (paper_torch_splash_sfx.wav); starts at t=0 so the match strike hits right on 0.38s.")]
        public AudioClip splashClip;
        [Range(0f, 1f)] public float audioVolume = 0.7f;

        private Action _onFinished;
        private Canvas _canvas;
        private CanvasGroup _group;
        private PaperTorchGraphic _graphic;
        private Text _titleText;
        private Text _subText;
        private AudioSource _audio;

        private float _elapsed;
        private bool _audioStarted;
        private bool _skipping;
        private float _skipFade;
        private bool _done;

        public const float Duration = 3.9f;
        private const float TIgnite = 0.38f;
        private const float THoldEnd = 1.32f;
        private const float TBurnEnd = 3.00f;
        private const float TOutEnd = 3.42f;

        /// <summary>
        /// Spawns and plays the studio splash as a fullscreen overlay, then destroys itself
        /// and invokes <paramref name="onFinished"/>.
        /// </summary>
        public static PaperTorchSplash PlayOverlay(Action onFinished, bool showTitle = true, AudioClip splashSfx = null, float volume = 0.7f)
        {
            var go = new GameObject("PaperTorchSplash");
            DontDestroyOnLoad(go);
            var splash = go.AddComponent<PaperTorchSplash>();
            splash.showStudioTitle = showTitle;
            splash.splashClip = splashSfx;
            splash.audioVolume = volume;
            splash._onFinished = onFinished;
            return splash;
        }

        private void Awake()
        {
            BuildUi();
        }

        private void BuildUi()
        {
            _canvas = gameObject.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = canvasSortOrder;

            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            _group = gameObject.AddComponent<CanvasGroup>();
            _group.blocksRaycasts = true;

            // Fullscreen procedural GPU vector canvas
            var artGo = new GameObject("PaperTorchGraphic");
            artGo.transform.SetParent(transform, false);
            var artRect = artGo.AddComponent<RectTransform>();
            artRect.anchorMin = Vector2.zero;
            artRect.anchorMax = Vector2.one;
            artRect.offsetMin = Vector2.zero;
            artRect.offsetMax = Vector2.zero;
            _graphic = artGo.AddComponent<PaperTorchGraphic>();
            _graphic.raycastTarget = false;

            if (showStudioTitle)
            {
                Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                if (font == null) font = Resources.GetBuiltinResource<Font>("Arial.ttf");

                _titleText = CreateLabel("Title", "P A P E R   T O R C H", font, 34, FontStyle.Bold, new Vector2(0f, -265f));
                _subText = CreateLabel("Subtitle", "G  A  M  E  S", font, 21, FontStyle.Normal, new Vector2(0f, -315f));
            }

            _audio = gameObject.AddComponent<AudioSource>();
            _audio.playOnAwake = false;
            _audio.spatialBlend = 0f;
        }

        private Text CreateLabel(string name, string text, Font font, int fontSize, FontStyle style, Vector2 anchoredPos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(900f, 80f);
            rt.anchoredPosition = anchoredPos;

            var t = go.AddComponent<Text>();
            t.text = text;
            t.font = font;
            t.fontSize = fontSize;
            t.fontStyle = style;
            t.alignment = TextAnchor.MiddleCenter;
            t.color = new Color(1f, 1f, 1f, 0f);
            t.raycastTarget = false;
            return t;
        }

        private void Update()
        {
            if (_done) return;

            if (allowSkip && !_skipping && _elapsed > 0.2f && AnySkipInputPressed())
            {
                _skipping = true;
            }

            if (_skipping)
            {
                _skipFade += Time.unscaledDeltaTime * 4.5f;
                float remain = Mathf.Clamp01(1f - _skipFade);
                _group.alpha = remain;
                if (_audio != null && _audio.isPlaying)
                    _audio.volume = audioVolume * remain;
                if (_skipFade >= 1f)
                {
                    Finish();
                }
                return;
            }

            if (!_audioStarted)
            {
                _audioStarted = true;
                if (_audio != null && splashClip != null && audioVolume > 0.001f)
                {
                    _audio.clip = splashClip;
                    _audio.volume = audioVolume;
                    _audio.pitch = playbackSpeed;
                    _audio.Play();
                }
            }

            _elapsed += Time.unscaledDeltaTime * playbackSpeed;

            _graphic.SetTime(_elapsed);
            UpdateTitleAlpha(_elapsed);

            if (_elapsed >= Duration)
            {
                Finish();
            }
        }

        private void UpdateTitleAlpha(float t)
        {
            if (!showStudioTitle || _titleText == null) return;
            float flicker = 0.5f
                + 0.26f * Mathf.Sin(t * 19.1f)
                + 0.15f * Mathf.Sin(t * 32.4f + 1.0f)
                + 0.09f * Mathf.Cos(t * 47.0f);
            float titleIn = Smoothstep(TIgnite + 0.08f, TIgnite + 0.48f, t);
            float titleOut = Smoothstep(TBurnEnd - 0.28f, TOutEnd - 0.04f, t);
            float a = titleIn * (1f - titleOut) * (0.86f + 0.14f * flicker);

            _titleText.color = new Color(0.97f, 0.94f, 0.89f, a);
            if (_subText != null)
                _subText.color = new Color(1.0f, 0.68f, 0.32f, a * 0.78f);
        }

        private static bool AnySkipInputPressed()
        {
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame) return true;
            if (Mouse.current != null && (Mouse.current.leftButton.wasPressedThisFrame || Mouse.current.rightButton.wasPressedThisFrame)) return true;
            if (Gamepad.current != null && (Gamepad.current.buttonSouth.wasPressedThisFrame || Gamepad.current.startButton.wasPressedThisFrame)) return true;
            return false;
#else
            return Input.anyKeyDown || Input.GetMouseButtonDown(0);
#endif
        }

        private void Finish()
        {
            if (_done) return;
            _done = true;

            Action cb = _onFinished;
            _onFinished = null;

            if (!string.IsNullOrEmpty(nextSceneName))
            {
                SceneManager.LoadScene(nextSceneName);
            }
            else
            {
                Destroy(gameObject);
            }

            if (cb != null) cb.Invoke();
        }

        private static float Smoothstep(float a, float b, float x)
        {
            float u = Mathf.Clamp01((x - a) / (b - a));
            return u * u * (3f - 2f * u);
        }
    }

    /// <summary>
    /// GPU procedural vector mesh renderer for the Paper Torch Corner-Wick animation.
    /// Draws natively on CanvasRenderer at any screen resolution (1080p, 4K, ultrawide, Steam Deck).
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class PaperTorchGraphic : MaskableGraphic
    {
        private const float TIgnite = 0.38f;
        private const float THoldEnd = 1.32f;
        private const float TBurnEnd = 3.00f;
        private const float TOutEnd = 3.42f;
        private const float Tilt = 0.34f; // right dog-ear corner burns deeper first

        private struct Spark { public float Ang, Spd, Size, Life, Delay; public bool Diamond; }
        private struct Ember { public float SpawnU, XOff, Vx, Vy, SwayAmp, SwayFreq, SwayPhase, Life, Size, Rot, RotSpd; public bool IsAsh; }

        private Spark[] _sparks;
        private Ember[] _embers;
        private float _t;

        protected override void Awake()
        {
            base.Awake();
            InitParticles();
        }

        private void InitParticles()
        {
            uint seed = 903u;
            Func<float> rand = () =>
            {
                seed += 0x6d2b79f5u;
                uint x = seed;
                x = (x ^ (x >> 15)) * (x | 1u);
                x ^= x + ((x ^ (x >> 7)) * (x | 61u));
                return (x ^ (x >> 14)) / 4294967296f;
            };

            _sparks = new Spark[16];
            for (int i = 0; i < _sparks.Length; i++)
            {
                _sparks[i] = new Spark
                {
                    Ang = -Mathf.PI + rand() * Mathf.PI * 1.4f - 0.2f,
                    Spd = 44f + rand() * 88f,
                    Size = 1.2f + rand() * 2.0f,
                    Life = 0.24f + rand() * 0.34f,
                    Delay = rand() * 0.045f,
                    Diamond = rand() > 0.45f
                };
            }

            _embers = new Ember[76];
            for (int i = 0; i < _embers.Length; i++)
            {
                _embers[i] = new Ember
                {
                    SpawnU = rand(),
                    XOff = (rand() - 0.5f) * 2.0f,
                    Vx = (rand() - 0.5f) * 26f,
                    Vy = -(38f + rand() * 76f),
                    SwayAmp = 5f + rand() * 14f,
                    SwayFreq = 2.3f + rand() * 3.6f,
                    SwayPhase = rand() * Mathf.PI * 2f,
                    Life = 0.55f + rand() * 0.95f,
                    Size = 1.2f + rand() * 2.5f,
                    IsAsh = rand() > 0.58f,
                    Rot = rand() * Mathf.PI * 2f,
                    RotSpd = (rand() - 0.5f) * 5.2f
                };
            }
        }

        public void SetTime(float t)
        {
            _t = t;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (_sparks == null) InitParticles();

            Rect r = rectTransform.rect;
            float w = r.width;
            float h = r.height;
            if (w <= 1f || h <= 1f) return;

            // Background dark theater
            AddQuad(vh, new Vector2(r.xMin, r.yMin), new Vector2(r.xMax, r.yMax), new Color32(8, 8, 11, 255));

            float t = _t;
            float flicker = 0.5f
                + 0.26f * Mathf.Sin(t * 19.1f)
                + 0.15f * Mathf.Sin(t * 32.4f + 1.0f)
                + 0.09f * Mathf.Cos(t * 47.0f);
            float sway = Mathf.Sin(t * 6.9f) * 0.54f + Mathf.Cos(t * 11.8f) * 0.24f;

            float igniteProg = Mathf.Clamp01((t - TIgnite) / 0.32f);
            float coreProg = Mathf.Clamp01((t - (TIgnite + 0.055f)) / 0.30f);
            float burnProg = EaseInOutCubic(Mathf.Clamp01((t - THoldEnd) / (TBurnEnd - THoldEnd)));
            float extinguish = Smoothstep(TBurnEnd - 0.10f, TOutEnd, t);

            float flameScale = 0f;
            float coreScale = 0f;
            float light = 0f;
            if (t >= TIgnite)
            {
                float pop = EaseOutBack(igniteProg);
                float midBoost = 1f + 0.13f * Mathf.Sin(burnProg * Mathf.PI);
                float tailShrink = 1f - Mathf.Pow(burnProg, 2.9f) * 0.56f;
                flameScale = pop * midBoost * tailShrink * (1f - extinguish);
                coreScale = EaseOutCubic(coreProg);
                light = EaseOutCubic(igniteProg) * (0.89f + 0.11f * flicker) * (1f - extinguish);
            }

            // Unity UI Y points UP, so we convert from canvas-down (dx, dy) via ToUi(dx, dy) = (cx + dx, cy - dy)
            float S = Mathf.Min(w / 340f, h / 270f) * 0.92f;
            Vector2 center = new Vector2(r.center.x, r.center.y + h * 0.07f);

            float flameBaseX = 9.5f * S;
            float flameBaseY = -4.5f * S;
            float paperTopY = -14f * S;
            float paperBotY = 72f * S;
            float burnY = Mathf.Lerp(paperTopY, paperBotY, burnProg);

            float targetFlameX = Mathf.Lerp(flameBaseX, -6f * S, burnProg);
            float targetFlameY = burnProg > 0f ? burnY + targetFlameX * Tilt - 2.5f * S : flameBaseY;

            // 1. Multi-ring GPU radial torchlight glow
            if (light > 0.01f)
            {
                Vector2 glowPos = ToUi(center, targetFlameX, targetFlameY - 14f * S);
                float radius = (165f + 22f * flicker) * S * (0.55f + 0.45f * light);
                AddRadialGlow(vh, glowPos, radius, light);
            }

            // Match-strike ignition flash
            float flashT = (t - TIgnite) / 0.21f;
            if (flashT > 0f && flashT < 1f)
            {
                float fa = Mathf.Sin(flashT * Mathf.PI) * 0.65f;
                float fr = (16f + flashT * 52f) * S;
                AddSimpleGlow(vh, ToUi(center, flameBaseX, flameBaseY), fr, new Color(1f, 0.96f, 0.84f, fa), new Color(1f, 0.65f, 0.25f, 0f));
            }

            // 2. Dog-Ear Slip paper body (column-tessellated for exact diagonal wavy burn clip + heat bleed)
            if (burnProg < 0.995f)
            {
                DrawBurnableSlip(vh, center, S, light, burnProg, burnY, flicker);
            }

            // 3. Three-layer minimalist flame
            if (flameScale > 0.01f && light > 0.01f)
            {
                float lean = Mathf.Lerp(0.14f, -0.06f, burnProg);
                Vector2 fPos = ToUi(center, targetFlameX, targetFlameY);
                float a = Mathf.Clamp01(light * 1.15f);
                float sy = flameScale * (0.94f + 0.08f * flicker);
                float tx = sway * 5.2f * S;
                float fw = 18.5f * S;
                float fh = 50f * S;

                AddFlameLayer(vh, fPos, fw, fh, tx, 4f * S, flameScale, sy, lean, new Color(0.973f, 0.376f, 0.141f, a));
                if (coreScale > 0.02f)
                {
                    AddFlameLayer(vh, fPos, fw * 0.64f, fh * 0.72f, tx * 0.6f, 2.5f * S, flameScale * coreScale, sy * coreScale, lean, new Color(1f, 0.729f, 0.235f, a));
                    AddFlameLayer(vh, fPos, fw * 0.32f, fh * 0.42f, tx * 0.3f, 0.5f * S, flameScale * coreScale, sy * coreScale, lean, new Color(1f, 0.973f, 0.855f, a));
                }
            }

            // 4. Ignition strike sparks
            for (int i = 0; i < _sparks.Length; i++)
            {
                Spark p = _sparks[i];
                float dt = t - (TIgnite + p.Delay);
                if (dt <= 0f || dt >= p.Life) continue;
                float u = dt / p.Life;
                float dist = p.Spd * EaseOutCubic(u) * 0.4f * S;
                float px = flameBaseX + Mathf.Cos(p.Ang) * dist;
                float py = flameBaseY + Mathf.Sin(p.Ang) * dist + 12f * u * u * S;
                float alpha = (1f - u) * (1f - u);
                Color col = new Color(1f, Mathf.Lerp(0.93f, 0.42f, u), Mathf.Lerp(0.67f, 0.13f, u), alpha);
                float rad = p.Size * (1f - 0.45f * u) * S;
                AddRotatedQuad(vh, ToUi(center, px, py), rad * 1.55f, rad * 1.55f, p.Diamond ? 45f : 0f, col);
            }

            // 5. Rising embers & curling ash flecks
            for (int i = 0; i < _embers.Length; i++)
            {
                Ember p = _embers[i];
                float spawnTime = Mathf.Lerp(THoldEnd, TBurnEnd, p.SpawnU);
                float dt = t - spawnTime;
                if (dt <= 0f || dt >= p.Life) continue;
                float u = dt / p.Life;

                float halfW = Mathf.Lerp(18f, 9.5f, p.SpawnU) * S;
                float startX = p.XOff * halfW * 0.85f;
                float startY = Mathf.Lerp(paperTopY, paperBotY, p.SpawnU) + startX * Tilt;

                float px = startX + p.Vx * dt * S + Mathf.Sin(dt * p.SwayFreq + p.SwayPhase) * p.SwayAmp * u * S;
                float py = startY + p.Vy * dt * S * (0.75f + 0.35f * u);
                float fade = Mathf.Sin(Mathf.Clamp01(u * 5f) * Mathf.PI * 0.5f) * Mathf.Pow(1f - u, 1.45f);
                float sz = p.Size * S * (1f - 0.35f * u);

                if (p.IsAsh)
                {
                    float em = Mathf.Max(0f, 1f - u * 2.6f);
                    Color col = new Color(
                        Mathf.Lerp(0.22f, 0.93f, em),
                        Mathf.Lerp(0.20f, 0.42f, em),
                        Mathf.Lerp(0.21f, 0.18f, em),
                        fade * 0.86f);
                    AddRotatedQuad(vh, ToUi(center, px, py), sz * 2.3f, sz * 0.84f, (p.Rot + p.RotSpd * dt) * Mathf.Rad2Deg, col);
                }
                else
                {
                    Color col = new Color(1f, Mathf.Lerp(0.89f, 0.35f, u), Mathf.Lerp(0.50f, 0.10f, u), fade);
                    AddRotatedQuad(vh, ToUi(center, px, py), sz * 1.45f, sz * 1.45f, 45f, col);
                }
            }
        }

        private void DrawBurnableSlip(VertexHelper vh, Vector2 center, float S, float light, float burnProg, float burnY, float flicker)
        {
            // Tessellate slip into vertical strips spanning x in [-19*S, 20*S]
            float amb = 0.085f + 0.915f * light;
            int cols = 40;
            float x0 = -19f * S;
            float x1 = 20f * S;
            float dx = (x1 - x0) / cols;

            Color baseCream = new Color(0.961f * amb, 0.933f * amb, 0.886f * amb, 1f);
            Color rightShade = new Color(0.865f * amb, 0.825f * amb, 0.768f * amb, 1f);
            Color warmTop = new Color(1f, 0.58f, 0.20f, 0.42f * light);

            for (int i = 0; i < cols; i++)
            {
                float xa = x0 + i * dx;
                float xb = xa + dx;

                float topA, botA, topB, botB;
                if (!GetSlipColumnY(xa, S, out topA, out botA)) continue;
                if (!GetSlipColumnY(xb, S, out topB, out botB)) continue;

                float burnA = burnProg > 0.002f ? burnY + xa * Tilt + BurnWave(xa, burnProg, S) : -9999f;
                float burnB = burnProg > 0.002f ? burnY + xb * Tilt + BurnWave(xb, burnProg, S) : -9999f;

                float yTopA = Mathf.Max(topA, burnA);
                float yTopB = Mathf.Max(topB, burnB);
                if (yTopA >= botA && yTopB >= botB) continue;
                yTopA = Mathf.Min(yTopA, botA);
                yTopB = Mathf.Min(yTopB, botB);

                float uA = (xa - x0) / (x1 - x0);
                float uB = (xb - x0) / (x1 - x0);
                Color colA = Color.Lerp(baseCream, rightShade, uA);
                Color colB = Color.Lerp(baseCream, rightShade, uB);

                // Warm top bounce light blend
                float bounceA = Mathf.Clamp01(1f - (yTopA + 12f * S) / (68f * S)) * 0.42f * light;
                float bounceB = Mathf.Clamp01(1f - (yTopB + 12f * S) / (68f * S)) * 0.42f * light;
                Color topColA = Color.Lerp(colA, new Color(1f, 0.62f, 0.24f, 1f), bounceA);
                Color topColB = Color.Lerp(colB, new Color(1f, 0.62f, 0.24f, 1f), bounceB);

                AddColoredQuad(vh,
                    ToUi(center, xa, yTopA), topColA,
                    ToUi(center, xb, yTopB), topColB,
                    ToUi(center, xb, botB), colB,
                    ToUi(center, xa, botA), colA);

                // Dog-ear folded corner flap (for columns inside x in [3*S, 20*S])
                if (xa >= 2.8f * S && xb <= 20.2f * S)
                {
                    float flapTopA = Mathf.Lerp(-11f * S, 5f * S, Mathf.Clamp01((xa - 3f * S) / (17f * S)));
                    float flapTopB = Mathf.Lerp(-11f * S, 5f * S, Mathf.Clamp01((xb - 3f * S) / (17f * S)));
                    float flapBot = 5.5f * S;
                    float fa = Mathf.Max(flapTopA, yTopA);
                    float fb = Mathf.Max(flapTopB, yTopB);
                    if (fa < flapBot || fb < flapBot)
                    {
                        fa = Mathf.Min(fa, flapBot);
                        fb = Mathf.Min(fb, flapBot);
                        Color flapCol = new Color(0.847f * amb, 0.800f * amb, 0.729f * amb, 1f);
                        // Subtle shadow strip right underneath the dog-ear flap
                        float shBotA = Mathf.Min(botA, flapBot + 3.2f * S * (1f - (xa - 3f * S) / (17f * S)));
                        float shBotB = Mathf.Min(botB, flapBot + 3.2f * S * (1f - (xb - 3f * S) / (17f * S)));
                        if (shBotA > flapBot || shBotB > flapBot)
                        {
                            Color sh = new Color(0.07f, 0.05f, 0.04f, 0.24f * amb);
                            AddColoredQuad(vh,
                                ToUi(center, xa, Mathf.Max(flapBot, yTopA)), sh,
                                ToUi(center, xb, Mathf.Max(flapBot, yTopB)), sh,
                                ToUi(center, xb, Mathf.Max(shBotB, yTopB)), new Color(sh.r, sh.g, sh.b, 0f),
                                ToUi(center, xa, Mathf.Max(shBotA, yTopA)), new Color(sh.r, sh.g, sh.b, 0f));
                        }
                        AddColoredQuad(vh,
                            ToUi(center, xa, fa), flapCol,
                            ToUi(center, xb, fb), flapCol,
                            ToUi(center, xb, flapBot), flapCol,
                            ToUi(center, xa, flapBot), flapCol);
                    }
                }

                // Glowing subsurface heat bleed + charred strip + incandescent ember rim along burn line
                if (burnProg > 0.004f && (burnA > topA - 2f * S || burnB > topB - 2f * S))
                {
                    float eA = Mathf.Clamp(burnA, topA, botA);
                    float eB = Mathf.Clamp(burnB, topB, botB);

                    // Subsurface amber heat bleed ahead of char
                    float bleed = 11f * S;
                    Color bleedC = new Color(1f, 0.52f, 0.15f, 0.45f * (0.85f + 0.15f * flicker));
                    Color bleedZ = new Color(1f, 0.52f, 0.15f, 0f);
                    AddColoredQuad(vh,
                        ToUi(center, xa, eA), bleedC,
                        ToUi(center, xb, eB), bleedC,
                        ToUi(center, xb, Mathf.Min(botB, eB + bleed)), bleedZ,
                        ToUi(center, xa, Mathf.Min(botA, eA + bleed)), bleedZ);

                    // Charred black band
                    float charW = 5.2f * S;
                    Color charC = new Color(0.08f, 0.05f, 0.04f, 0.94f);
                    AddColoredQuad(vh,
                        ToUi(center, xa, eA), charC,
                        ToUi(center, xb, eB), charC,
                        ToUi(center, xb, Mathf.Min(botB, eB + charW)), charC,
                        ToUi(center, xa, Mathf.Min(botA, eA + charW)), charC);

                    // Incandescent orange-gold ember rim right on the burn edge
                    float rimW = 2.4f * S;
                    Color rimTop = new Color(1f, 0.91f, 0.56f, 0.96f);
                    Color rimBot = new Color(1f, 0.34f, 0.09f, 0.95f * (0.86f + 0.14f * flicker));
                    AddColoredQuad(vh,
                        ToUi(center, xa, eA), rimTop,
                        ToUi(center, xb, eB), rimTop,
                        ToUi(center, xb, Mathf.Min(botB, eB + rimW)), rimBot,
                        ToUi(center, xa, Mathf.Min(botA, eA + rimW)), rimBot);
                }
            }
        }

        // Exact vertical span [topY, botY] of the 5-vertex Corner-Wick slip polygon at column x
        private static bool GetSlipColumnY(float x, float S, out float topY, out float botY)
        {
            float tlx = -19f * S, tly = -6f * S;
            float ftx = 3f * S, fty = -11f * S;
            float fsx = 20f * S, fsy = 5f * S;
            float brx = 11f * S, bry = 64f * S;
            float blx = -12f * S, bly = 64f * S;

            if (x < tlx || x > fsx) { topY = botY = 0f; return false; }

            topY = x <= ftx
                ? Mathf.Lerp(tly, fty, (x - tlx) / (ftx - tlx))
                : Mathf.Lerp(fty, fsy, (x - ftx) / (fsx - ftx));

            if (x < blx)
                botY = Mathf.Lerp(tly, bly, (x - tlx) / (blx - tlx));
            else if (x <= brx)
                botY = bly;
            else
                botY = Mathf.Lerp(bry, fsy, (x - brx) / (fsx - brx));

            return botY > topY;
        }

        private static void AddFlameLayer(VertexHelper vh, Vector2 origin, float w, float h, float tipX, float baseY, float sx, float sy, float leanRad, Color col)
        {
            int segs = 22;
            Vector2 p0 = new Vector2(0f, baseY);
            Vector2 c1L = new Vector2(-w, baseY * 0.25f);
            Vector2 c2L = new Vector2(-w * 1.05f, -h * 0.48f);
            Vector2 tip = new Vector2(tipX, -h);
            Vector2 c1R = new Vector2(w * 1.05f, -h * 0.48f);
            Vector2 c2R = new Vector2(w, baseY * 0.25f);

            float cos = Mathf.Cos(leanRad);
            float sin = Mathf.Sin(leanRad);

            Func<Vector2, Vector2> xform = pt =>
            {
                float x = pt.x * sx;
                float y = pt.y * sy;
                float rx = x * cos - y * sin;
                float ry = x * sin + y * cos;
                return new Vector2(origin.x + rx, origin.y - ry);
            };

            Vector2 centerPt = xform(new Vector2(tipX * 0.35f, -h * 0.36f));
            int centerIdx = vh.currentVertCount;
            vh.AddVert(centerPt, col, Vector2.zero);

            int firstIdx = vh.currentVertCount;
            int count = segs * 2;
            for (int i = 0; i < segs; i++)
            {
                float u = i / (float)segs;
                vh.AddVert(xform(CubicBezier(p0, c1L, c2L, tip, u)), col, Vector2.zero);
            }
            for (int i = 0; i < segs; i++)
            {
                float u = i / (float)segs;
                vh.AddVert(xform(CubicBezier(tip, c1R, c2R, p0, u)), col, Vector2.zero);
            }

            for (int i = 0; i < count; i++)
            {
                int next = (i + 1) % count;
                vh.AddTriangle(centerIdx, firstIdx + i, firstIdx + next);
            }
        }

        private static void AddRadialGlow(VertexHelper vh, Vector2 center, float radius, float light)
        {
            int segs = 40;
            float[] rings = { 0f, 0.25f, 0.50f, 0.76f, 1.0f };
            Color[] cols =
            {
                new Color(1.00f, 0.68f, 0.27f, 0.38f * light),
                new Color(0.98f, 0.54f, 0.21f, 0.22f * light),
                new Color(0.92f, 0.36f, 0.14f, 0.09f * light),
                new Color(0.75f, 0.22f, 0.09f, 0.025f * light),
                new Color(0.60f, 0.18f, 0.08f, 0f)
            };

            int centerIdx = vh.currentVertCount;
            vh.AddVert(center, cols[0], Vector2.zero);

            int prevRingStart = -1;
            for (int ri = 1; ri < rings.Length; ri++)
            {
                int ringStart = vh.currentVertCount;
                float rad = radius * rings[ri];
                Color c = cols[ri];
                for (int s = 0; s < segs; s++)
                {
                    float ang = (s / (float)segs) * Mathf.PI * 2f;
                    vh.AddVert(center + new Vector2(Mathf.Cos(ang) * rad, Mathf.Sin(ang) * rad), c, Vector2.zero);
                }

                for (int s = 0; s < segs; s++)
                {
                    int sn = (s + 1) % segs;
                    if (ri == 1)
                    {
                        vh.AddTriangle(centerIdx, ringStart + s, ringStart + sn);
                    }
                    else
                    {
                        vh.AddTriangle(prevRingStart + s, ringStart + s, ringStart + sn);
                        vh.AddTriangle(prevRingStart + s, ringStart + sn, prevRingStart + sn);
                    }
                }
                prevRingStart = ringStart;
            }
        }

        private static void AddSimpleGlow(VertexHelper vh, Vector2 center, float radius, Color inner, Color outer)
        {
            int segs = 28;
            int cIdx = vh.currentVertCount;
            vh.AddVert(center, inner, Vector2.zero);
            int start = vh.currentVertCount;
            for (int s = 0; s < segs; s++)
            {
                float a = (s / (float)segs) * Mathf.PI * 2f;
                vh.AddVert(center + new Vector2(Mathf.Cos(a) * radius, Mathf.Sin(a) * radius), outer, Vector2.zero);
            }
            for (int s = 0; s < segs; s++)
                vh.AddTriangle(cIdx, start + s, start + ((s + 1) % segs));
        }

        private static void AddQuad(VertexHelper vh, Vector2 min, Vector2 max, Color col)
        {
            int i = vh.currentVertCount;
            vh.AddVert(new Vector2(min.x, min.y), col, Vector2.zero);
            vh.AddVert(new Vector2(min.x, max.y), col, Vector2.zero);
            vh.AddVert(new Vector2(max.x, max.y), col, Vector2.zero);
            vh.AddVert(new Vector2(max.x, min.y), col, Vector2.zero);
            vh.AddTriangle(i, i + 1, i + 2);
            vh.AddTriangle(i, i + 2, i + 3);
        }

        private static void AddColoredQuad(VertexHelper vh, Vector2 p0, Color c0, Vector2 p1, Color c1, Vector2 p2, Color c2, Vector2 p3, Color c3)
        {
            int i = vh.currentVertCount;
            vh.AddVert(p0, c0, Vector2.zero);
            vh.AddVert(p1, c1, Vector2.zero);
            vh.AddVert(p2, c2, Vector2.zero);
            vh.AddVert(p3, c3, Vector2.zero);
            vh.AddTriangle(i, i + 1, i + 2);
            vh.AddTriangle(i, i + 2, i + 3);
        }

        private static void AddRotatedQuad(VertexHelper vh, Vector2 center, float w, float h, float deg, Color col)
        {
            float rad = deg * Mathf.Deg2Rad;
            float c = Mathf.Cos(rad);
            float s = Mathf.Sin(rad);
            float hw = w * 0.5f;
            float hh = h * 0.5f;
            Vector2 rx = new Vector2(c * hw, s * hw);
            Vector2 ry = new Vector2(-s * hh, c * hh);
            AddColoredQuad(vh,
                center - rx - ry, col,
                center - rx + ry, col,
                center + rx + ry, col,
                center + rx - ry, col);
        }

        private static Vector2 ToUi(Vector2 center, float dx, float dy)
        {
            return new Vector2(center.x + dx, center.y - dy);
        }

        private static Vector2 CubicBezier(Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3, float t)
        {
            float u = 1f - t;
            return u * u * u * p0 + 3f * u * u * t * p1 + 3f * u * t * t * p2 + t * t * t * p3;
        }

        private static float BurnWave(float x, float b, float S)
        {
            return Mathf.Sin(x * 0.16f / S + b * 10.2f) * 2.7f * S + Mathf.Cos(x * 0.31f / S - b * 7.4f) * 1.4f * S;
        }

        private static float Smoothstep(float a, float b, float x)
        {
            float u = Mathf.Clamp01((x - a) / (b - a));
            return u * u * (3f - 2f * u);
        }

        private static float EaseOutCubic(float t) { float c = 1f - Mathf.Clamp01(t); return 1f - c * c * c; }
        private static float EaseInOutCubic(float t) { float c = Mathf.Clamp01(t); return c < 0.5f ? 4f * c * c * c : 1f - Mathf.Pow(-2f * c + 2f, 3f) / 2f; }
        private static float EaseOutBack(float t) { float c = Mathf.Clamp01(t); float d = c - 1f; return 1f + 2.6f * d * d * d + 1.6f * d * d; }
    }
}
