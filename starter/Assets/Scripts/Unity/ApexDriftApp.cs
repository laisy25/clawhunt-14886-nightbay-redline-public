using System;
using System.Globalization;
using UnityEngine;
using NightbayRedline.Core;
using NightbayRedline.Starter;

namespace NightbayRedline.Game
{
    /// <summary>
    /// Unity-facing shell: input, the fixed-step accumulator, IMGUI drawing, HUD and sound.
    /// All race rules live in NightbayRedline.Core, which also compiles outside Unity.
    /// </summary>
    public sealed class ApexDriftApp : MonoBehaviour
    {
        private const float LogicalWidth = 1280f;
        private const float LogicalHeight = 720f;
        private const float ViewWorldWidth = 680f;
        private const float ViewWorldHeight = 382.5f;
        private const int MapWidth = 2048;
        private const int MapHeight = 1536;

        private RaceSim _sim;
        private Texture2D _map;
        private Texture2D _white;
        private Texture2D[] _carTextures;
        private AudioSource _engine;
        private AudioSource _effects;
        private AudioClip _hitClip;
        private bool _muted;
        private float _accumulator;
        private bool _stylesBuilt;
        private GUIStyle _hudStyle;
        private GUIStyle _hudSmall;
        private GUIStyle _titleStyle;
        private GUIStyle _centerStyle;
        private GUIStyle _centerSmall;
        private GUIStyle _rowStyle;
        private int _lastWallHits;
        private int _lastCarHits;
        private float _scale = 1f;
        private float _offsetX;
        private float _offsetY;
        private StarterCheckReport _selfCheck;
        private float _selfCheckUntil;

        private void Awake()
        {
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 0;
            Time.fixedDeltaTime = 1f / 60f;
        }

        private void Start()
        {
            _sim = new RaceSim(3, false, 0);
            BuildTextures();
            BuildAudio();
            _lastWallHits = 0;
            _lastCarHits = 0;
            _muted = false;
        }

        private void BuildTextures()
        {
            _white = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            _white.SetPixel(0, 0, Color.white);
            _white.Apply();
            _white.filterMode = FilterMode.Bilinear;
            _white.wrapMode = TextureWrapMode.Clamp;

            Rgba[] mapPixels = MapRaster.Render(_sim.Track, MapWidth, MapHeight);
            Color32[] mapColors = new Color32[mapPixels.Length];
            for (int i = 0; i < mapPixels.Length; i++)
            {
                Rgba c = mapPixels[i];
                mapColors[i] = new Color32(c.R, c.G, c.B, c.A);
            }
            _map = new Texture2D(MapWidth, MapHeight, TextureFormat.RGBA32, false);
            _map.SetPixels32(mapColors);
            _map.Apply();
            _map.filterMode = FilterMode.Bilinear;
            _map.wrapMode = TextureWrapMode.Clamp;

            byte[][] colors = new byte[4][];
            colors[0] = new byte[] { 255, 214, 64 };
            colors[1] = new byte[] { 232, 64, 64 };
            colors[2] = new byte[] { 72, 140, 240 };
            colors[3] = new byte[] { 64, 200, 120 };
            _carTextures = new Texture2D[4];
            for (int i = 0; i < 4; i++)
            {
                Rgba[] pixels = SpriteRaster.RenderCar(32, 64, colors[i][0], colors[i][1], colors[i][2]);
                Color32[] cc = new Color32[pixels.Length];
                for (int k = 0; k < pixels.Length; k++)
                {
                    Rgba c = pixels[k];
                    cc[k] = new Color32(c.R, c.G, c.B, c.A);
                }
                _carTextures[i] = new Texture2D(32, 64, TextureFormat.RGBA32, false);
                _carTextures[i].SetPixels32(cc);
                _carTextures[i].Apply();
                _carTextures[i].filterMode = FilterMode.Bilinear;
                _carTextures[i].wrapMode = TextureWrapMode.Clamp;
            }
        }

        private void BuildAudio()
        {
            try
            {
                _engine = gameObject.AddComponent<AudioSource>();
                _engine.playOnAwake = false;
                _engine.loop = true;
                _engine.spatialBlend = 0f;
                _engine.volume = 0f;

                int rate = 44100;
                int length = 22050;
                float[] engineData = new float[length];
                for (int i = 0; i < length; i++)
                {
                    float t = (float)i / rate;
                    engineData[i] = 0.16f * (float)Math.Sin(2.0 * Math.PI * 82.0 * t) +
                                    0.06f * (float)Math.Sin(2.0 * Math.PI * 164.0 * t);
                }
                AudioClip engineClip = AudioClip.Create("NB_Engine", length, 1, rate, false);
                engineClip.SetData(engineData, 0);
                _engine.clip = engineClip;
                _engine.Play();

                _effects = gameObject.AddComponent<AudioSource>();
                _effects.playOnAwake = false;
                _effects.loop = false;
                _effects.spatialBlend = 0f;
                _effects.volume = 0.5f;

                int hitLength = 4410;
                float[] hitData = new float[hitLength];
                for (int i = 0; i < hitLength; i++)
                {
                    float u = (float)i / hitLength;
                    hitData[i] = 0.45f * (1f - u) * (float)Math.Sin(2.0 * Math.PI * 95.0 * (float)i / rate);
                }
                _hitClip = AudioClip.Create("NB_Hit", hitLength, 1, rate, false);
                _hitClip.SetData(hitData, 0);

                if (UnityEngine.Object.FindObjectOfType<AudioListener>() == null)
                {
                    gameObject.AddComponent<AudioListener>();
                }
            }
            catch (Exception)
            {
                _engine = null;
                _effects = null;
                _hitClip = null;
            }
        }

        private void Update()
        {
            if (_sim == null) return;

            if (Input.GetKeyDown(KeyCode.M)) _muted = !_muted;

            if (Input.GetKeyDown(KeyCode.F3))
            {
                _selfCheck = StarterSelfCheck.RunAll();
                _selfCheckUntil = Time.unscaledTime + 12f;
                int shown = 0;
                for (int i = 0; i < _selfCheck.Checks.Count && shown < 6; i++)
                {
                    if (_selfCheck.Checks[i].Passed) continue;
                    Debug.Log("[StarterCheck] FAIL " + _selfCheck.Checks[i].Id + " " +
                              _selfCheck.Checks[i].Description + " | expected: " +
                              _selfCheck.Checks[i].Expected + " | actual: " +
                              _selfCheck.Checks[i].Actual);
                    shown++;
                }
                Debug.Log("[StarterCheck] passed=" + _selfCheck.Passed + " failed=" + _selfCheck.Failed +
                          " total=" + _selfCheck.Total);
            }

            if (Input.GetKeyDown(KeyCode.F2))
            {
                bool enabling = _sim.PlayerAutopilotProfile < 0;
                _sim.SetPlayerAutopilot(enabling, 3);
            }

            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
            {
                if (_sim.State == RaceState.Menu)
                {
                    _sim.StartRace();
                    _accumulator = 0f;
                }
                else if (_sim.State == RaceState.Finished)
                {
                    _sim.ReturnToMenu();
                    _accumulator = 0f;
                    _lastWallHits = 0;
                    _lastCarHits = 0;
                }
            }

            if (Input.GetKeyDown(KeyCode.Space) && _sim.State == RaceState.Menu)
            {
                _sim.StartRace();
                _accumulator = 0f;
            }

            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P))
            {
                if (_sim.State == RaceState.Racing || _sim.State == RaceState.Paused)
                {
                    _sim.TogglePause();
                }
                else if (_sim.State == RaceState.Finished)
                {
                    _sim.ReturnToMenu();
                    _accumulator = 0f;
                    _lastWallHits = 0;
                    _lastCarHits = 0;
                }
            }

            if (Input.GetKeyDown(KeyCode.R))
            {
                if (_sim.State != RaceState.Menu)
                {
                    _sim.Restart();
                    _accumulator = 0f;
                    _lastWallHits = 0;
                    _lastCarHits = 0;
                }
            }

            CarInput input = CarInput.Neutral;
            if (_sim.State == RaceState.Racing)
            {
                if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) input.Throttle = 1f;
                if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) input.Throttle = -1f;
                if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) input.Steer = -1f;
                if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) input.Steer = 1f;
                input.Handbrake = Input.GetKey(KeyCode.Space);
                input.Nitro = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
            }
            _sim.PlayerInput = input;

            if (_sim.State == RaceState.Racing || _sim.State == RaceState.Countdown)
            {
                float dt = Time.unscaledDeltaTime;
                if (dt > 0.1f) dt = 0.1f;
                _accumulator += dt;
                int steps = 0;
                while (_accumulator >= RaceSim.FixedDt && steps < 5)
                {
                    _sim.Step();
                    _accumulator -= RaceSim.FixedDt;
                    steps++;
                }
                if (_accumulator > 0.2f) _accumulator = 0.2f;
            }
            else
            {
                _accumulator = 0f;
            }

            if (_engine != null)
            {
                float ratio = Mathf.Clamp01(_sim.Cars[0].Speed / 300f);
                _engine.pitch = 0.75f + ratio * 0.9f;
                if (_sim.State == RaceState.Racing || _sim.State == RaceState.Countdown)
                {
                    _engine.volume = _muted ? 0f : (0.05f + ratio * 0.10f);
                }
                else
                {
                    _engine.volume = 0f;
                }
            }

            if (!_muted && _effects != null && _hitClip != null)
            {
                int wall = _sim.Cars[0].WallHits;
                int hit = _sim.Cars[0].CarHits;
                if (wall > _lastWallHits || hit > _lastCarHits)
                {
                    _effects.PlayOneShot(_hitClip, 0.55f);
                }
                _lastWallHits = wall;
                _lastCarHits = hit;
            }
        }

        private void EnsureStyles()
        {
            if (_stylesBuilt) return;
            _stylesBuilt = true;
            GUIStyle baseStyle = GUI.skin.label;

            _hudStyle = new GUIStyle(baseStyle);
            _hudStyle.fontSize = 22;
            _hudStyle.fontStyle = FontStyle.Bold;
            _hudStyle.alignment = TextAnchor.MiddleLeft;
            _hudStyle.normal.textColor = Color.white;

            _hudSmall = new GUIStyle(baseStyle);
            _hudSmall.fontSize = 17;
            _hudSmall.alignment = TextAnchor.MiddleLeft;
            _hudSmall.normal.textColor = Color.white;

            _titleStyle = new GUIStyle(baseStyle);
            _titleStyle.fontSize = 62;
            _titleStyle.fontStyle = FontStyle.Bold;
            _titleStyle.alignment = TextAnchor.MiddleCenter;
            _titleStyle.normal.textColor = Color.white;

            _centerStyle = new GUIStyle(baseStyle);
            _centerStyle.fontSize = 46;
            _centerStyle.fontStyle = FontStyle.Bold;
            _centerStyle.alignment = TextAnchor.MiddleCenter;
            _centerStyle.normal.textColor = Color.white;

            _centerSmall = new GUIStyle(baseStyle);
            _centerSmall.fontSize = 22;
            _centerSmall.alignment = TextAnchor.MiddleCenter;
            _centerSmall.normal.textColor = Color.white;

            _rowStyle = new GUIStyle(baseStyle);
            _rowStyle.fontSize = 24;
            _rowStyle.alignment = TextAnchor.MiddleLeft;
            _rowStyle.normal.textColor = Color.white;
        }

        private void OnGUI()
        {
            if (_sim == null || _map == null) return;
            if (Event.current == null || Event.current.type != EventType.Repaint) return;
            EnsureStyles();

            float scaleX = Screen.width / LogicalWidth;
            float scaleY = Screen.height / LogicalHeight;
            _scale = Mathf.Min(scaleX, scaleY);
            _offsetX = (Screen.width - LogicalWidth * _scale) * 0.5f;
            _offsetY = (Screen.height - LogicalHeight * _scale) * 0.5f;

            Matrix4x4 old = GUI.matrix;
            GUI.matrix = Matrix4x4.identity;
            GUI.color = Color.black;
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), _white);
            GUI.color = Color.white;
            GUI.matrix = Matrix4x4.TRS(new Vector3(_offsetX, _offsetY, 0f), Quaternion.identity,
                new Vector3(_scale, _scale, 1f));

            DrawWorld();
            DrawHud();
            DrawOverlay();
            DrawStarterWatermark();

            GUI.color = Color.white;
            GUI.matrix = old;
        }

        private void DrawWorld()
        {
            Car player = _sim.Cars[0];
            float halfW = ViewWorldWidth * 0.5f;
            float halfH = ViewWorldHeight * 0.5f;
            float cameraX = Mathf.Clamp(player.Pos.X, halfW, Track.WorldWidth - halfW);
            float cameraY = Mathf.Clamp(player.Pos.Y, halfH, Track.WorldHeight - halfH);
            float left = cameraX - halfW;
            float bottom = cameraY - halfH;

            GUI.color = Color.white;
            GUI.DrawTextureWithTexCoords(new Rect(0f, 0f, LogicalWidth, LogicalHeight), _map,
                new Rect(left / Track.WorldWidth, bottom / Track.WorldHeight,
                    ViewWorldWidth / Track.WorldWidth, ViewWorldHeight / Track.WorldHeight));

            for (int i = 1; i < _sim.Cars.Length; i++)
            {
                DrawCar(_sim.Cars[i], i, left, bottom);
            }
            DrawCar(_sim.Cars[0], 0, left, bottom);
        }

        private void DrawCar(Car car, int index, float left, float bottom)
        {
            float x = (car.Pos.X - left) / ViewWorldWidth * LogicalWidth;
            float y = (1f - (car.Pos.Y - bottom) / ViewWorldHeight) * LogicalHeight;
            float w = 16f / ViewWorldWidth * LogicalWidth;
            float h = 30f / ViewWorldHeight * LogicalHeight;
            Matrix4x4 old = GUI.matrix;
            float angle = 90f - car.Heading * Mathf.Rad2Deg;
            // RotateAroundPivot operates in screen pixels (Unity 2021.3 calls GUIClip.Unclip and
            // composes its matrix with the current GUI.matrix). The OnGUI matrix above already
            // scales logical 1280x720 coordinates and centres them, so the pivot must be the
            // screen-space position of (x, y). Passing (x, y) here only works at 1280x720.
            Vector2 pivot = new Vector2(_offsetX + x * _scale, _offsetY + y * _scale);
            GUIUtility.RotateAroundPivot(angle, pivot);
            GUI.color = Color.white;
            GUI.DrawTexture(new Rect(x - w * 0.5f, y - h * 0.5f, w, h), _carTextures[index % _carTextures.Length],
                ScaleMode.StretchToFill, true);
            GUI.matrix = old;
        }

        private void Panel(Rect rect, Color color)
        {
            GUI.color = color;
            GUI.DrawTexture(rect, _white);
            GUI.color = Color.white;
        }

        private void DrawLabel(Rect rect, string text, GUIStyle style, Color color)
        {
            GUI.color = color;
            GUI.Label(rect, text, style);
            GUI.color = Color.white;
        }

        private static string FormatTime(float seconds)
        {
            if (seconds < 0f || float.IsNaN(seconds)) seconds = 0f;
            int minutes = (int)(seconds / 60f);
            float rem = seconds - minutes * 60f;
            return minutes.ToString("00", CultureInfo.InvariantCulture) + ":" +
                   rem.ToString("00.00", CultureInfo.InvariantCulture);
        }

        private void DrawHud()
        {
            Car p = _sim.Cars[0];
            Panel(new Rect(0f, 0f, LogicalWidth, 68f), new Color(0f, 0f, 0f, 0.42f));

            int currentLap = Math.Min(p.Lap + 1, Track.RaceLaps);
            DrawLabel(new Rect(24f, 8f, 150f, 44f), "LAP " + currentLap + "/" + Track.RaceLaps, _hudStyle, Color.white);
            DrawLabel(new Rect(174f, 8f, 150f, 44f), "POS " + p.Position + "/" + _sim.Cars.Length, _hudStyle, Color.white);
            DrawLabel(new Rect(324f, 8f, 170f, 44f), "CP " + p.GatesCrossed + "/18", _hudStyle, Color.white);

            float lapTime = p.Finished ? p.LastLap : (_sim.RaceTicks - p.LapStartTick) * RaceSim.FixedDt;
            DrawLabel(new Rect(500f, 8f, 220f, 44f), FormatTime(lapTime), _hudStyle, Color.white);

            int speed = Mathf.RoundToInt(p.Speed);
            DrawLabel(new Rect(820f, 8f, 190f, 44f), "SPEED " + speed, _hudStyle, Color.white);

            DrawLabel(new Rect(1036f, 4f, 216f, 22f), "NITRO", _hudSmall, new Color(0.7f, 0.9f, 1f, 1f));
            Panel(new Rect(1036f, 28f, 216f, 16f), new Color(0f, 0f, 0f, 0.5f));
            float nitroWidth = 216f * Mathf.Clamp01(p.Nitro / 100f);
            Panel(new Rect(1036f, 28f, nitroWidth, 16f), new Color(0.25f, 0.8f, 1f, 0.95f));

            DrawLabel(new Rect(24f, 630f, 500f, 34f), "TOTAL " + FormatTime(_sim.RaceTicks * RaceSim.FixedDt), _hudSmall, Color.white);
            DrawLabel(new Rect(24f, 664f, 500f, 34f), "BEST  " + FormatTime(p.BestLap), _hudSmall, Color.white);

            if (_sim.PlayerAutopilotProfile >= 0)
            {
                DrawLabel(new Rect(1000f, 664f, 252f, 34f), "AUTO [F2]", _hudSmall, new Color(0.6f, 0.9f, 1f, 1f));
            }

            if (p.WrongWay)
            {
                DrawLabel(new Rect(0f, 120f, LogicalWidth, 70f), "WRONG WAY", _centerStyle, new Color(1f, 0.35f, 0.25f, 1f));
            }
            else if (p.OffTrack)
            {
                DrawLabel(new Rect(0f, 120f, LogicalWidth, 70f), "OFF TRACK", _centerStyle, new Color(1f, 0.95f, 0.4f, 1f));
            }
        }

        private void DrawStarterWatermark()
        {
            float alpha = 0.78f;
            Panel(new Rect(0f, LogicalHeight - 34f, LogicalWidth, 34f), new Color(0f, 0f, 0f, 0.72f));
            DrawLabel(new Rect(0f, LogicalHeight - 32f, LogicalWidth, 30f),
                "STARTER SHELL - CORE NOT IMPLEMENTED     F3: RUN STARTER SELF-CHECK",
                _centerSmall, new Color(1f, 0.85f, 0.35f, alpha));

            if (_selfCheck != null && Time.unscaledTime < _selfCheckUntil)
            {
                Panel(new Rect(230f, 180f, 820f, 330f), new Color(0f, 0f, 0f, 0.86f));
                DrawLabel(new Rect(250f, 190f, 780f, 42f),
                    "STARTER SELF-CHECK  " + _selfCheck.Passed + "/" + _selfCheck.Total + " passed",
                    _centerSmall, new Color(1f, 0.9f, 0.4f, 1f));
                int line = 0;
                for (int i = 0; i < _selfCheck.Checks.Count && line < 10; i++)
                {
                    StarterCheck c = _selfCheck.Checks[i];
                    if (c.Passed) continue;
                    DrawLabel(new Rect(250f, 238f + line * 26f, 780f, 24f),
                        c.Id + "  expected " + c.Expected + "   actual " + c.Actual,
                        _hudSmall, new Color(1f, 0.65f, 0.55f, 1f));
                    line++;
                }
                DrawLabel(new Rect(250f, 474f, 780f, 26f),
                    "Most checks must fail until Core is implemented.",
                    _hudSmall, new Color(0.85f, 0.9f, 1f, 1f));
            }
        }

        private void DrawOverlay()
        {
            if (_sim.State == RaceState.Menu)
            {
                Panel(new Rect(0f, 0f, LogicalWidth, LogicalHeight), new Color(0f, 0f, 0f, 0.58f));
                DrawLabel(new Rect(0f, 86f, LogicalWidth, 110f), "NIGHTBAY REDLINE", _titleStyle, Color.white);
                DrawLabel(new Rect(0f, 196f, LogicalWidth, 40f), "3 LAPS   /   4 CARS   /   18 CHECKPOINTS",
                    _centerSmall, new Color(0.75f, 0.9f, 1f, 1f));
                DrawLabel(new Rect(0f, 290f, LogicalWidth, 36f), "W / S : throttle, brake, reverse", _centerSmall, Color.white);
                DrawLabel(new Rect(0f, 334f, LogicalWidth, 36f), "A / D or arrows : steer", _centerSmall, Color.white);
                DrawLabel(new Rect(0f, 378f, LogicalWidth, 36f), "SPACE : handbrake      SHIFT : nitro", _centerSmall, Color.white);
                DrawLabel(new Rect(0f, 422f, LogicalWidth, 36f), "P / ESC : pause      R : restart", _centerSmall, Color.white);
                DrawLabel(new Rect(0f, 466f, LogicalWidth, 36f), "F2 : demo autopilot      M : mute", _centerSmall, Color.white);
                DrawLabel(new Rect(0f, 560f, LogicalWidth, 70f), "PRESS ENTER TO START", _centerStyle,
                    new Color(1f, 0.9f, 0.4f, 1f));
            }
            else if (_sim.State == RaceState.Countdown)
            {
                int n = Mathf.CeilToInt(_sim.CountdownTicks / 60f);
                DrawLabel(new Rect(0f, 210f, LogicalWidth, 180f), n.ToString(), _titleStyle, Color.white);
                DrawLabel(new Rect(0f, 550f, LogicalWidth, 44f), "GET READY", _centerSmall, Color.white);
            }
            else if (_sim.State == RaceState.Racing && _sim.RaceTicks < 45)
            {
                DrawLabel(new Rect(0f, 210f, LogicalWidth, 180f), "GO!", _titleStyle, new Color(0.6f, 1f, 0.6f, 1f));
            }
            else if (_sim.State == RaceState.Paused)
            {
                Panel(new Rect(0f, 0f, LogicalWidth, LogicalHeight), new Color(0f, 0f, 0f, 0.45f));
                DrawLabel(new Rect(0f, 230f, LogicalWidth, 110f), "PAUSED", _titleStyle, Color.white);
                DrawLabel(new Rect(0f, 360f, LogicalWidth, 44f), "P / ESC resume      R restart", _centerSmall, Color.white);
            }
            else if (_sim.State == RaceState.Finished)
            {
                Panel(new Rect(0f, 0f, LogicalWidth, LogicalHeight), new Color(0f, 0f, 0f, 0.62f));
                DrawLabel(new Rect(0f, 54f, LogicalWidth, 90f), "RACE COMPLETE", _titleStyle, Color.white);
                DrawLabel(new Rect(0f, 144f, LogicalWidth, 44f),
                    "POSITION " + _sim.Cars[0].Position + " / " + _sim.Cars.Length +
                    "      TOTAL " + FormatTime(_sim.Cars[0].FinishTime) +
                    "      BEST " + FormatTime(_sim.Cars[0].BestLap),
                    _centerSmall, Color.white);

                int[] order = new int[_sim.Cars.Length];
                for (int i = 0; i < order.Length; i++) order[i] = i;
                for (int i = 0; i < order.Length; i++)
                {
                    int best = i;
                    for (int j = i + 1; j < order.Length; j++)
                    {
                        if (_sim.Cars[order[j]].Position < _sim.Cars[order[best]].Position) best = j;
                    }
                    int tmp = order[i];
                    order[i] = order[best];
                    order[best] = tmp;
                }

                for (int i = 0; i < order.Length; i++)
                {
                    Car c = _sim.Cars[order[i]];
                    string timeText;
                    if (c.Finished)
                    {
                        timeText = FormatTime(c.FinishTime);
                    }
                    else
                    {
                        timeText = "LAP " + Math.Min(c.Lap + 1, Track.RaceLaps) + "/" + Track.RaceLaps +
                                   "  CP " + c.GatesCrossed + "/18";
                    }
                    string line = c.Position + ".   " + c.Name.PadRight(8) + "   " + timeText;
                    Color rowColor = i == 0 ? new Color(1f, 0.9f, 0.4f, 1f) : Color.white;
                    DrawLabel(new Rect(430f, 220f + i * 48f, 470f, 42f), line, _rowStyle, rowColor);
                }

                DrawLabel(new Rect(0f, 600f, LogicalWidth, 44f), "ENTER menu      R restart", _centerSmall, Color.white);
            }
        }
    }
}
