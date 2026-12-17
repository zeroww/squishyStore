using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;

namespace SqueezeDemo
{
    public class SqueezeDemoController : MonoBehaviour
    {
        private enum Phase { Config, Squeezing, Result }
        private enum QteState { Waiting, Rising, Delay, Finished }

        private class DemoEvent
        {
            public string tag;
            public string displayName;
            public bool isBag;
            public float threshold;
            public bool triggered;
        }

        private class EventResult
        {
            public string displayName;
            public bool hit;
            public bool perfect;
            public int points;
        }

        private const float EventWidth = 16f;
        private const float RiseSpeed = 44f;
        private const float FallSpeed = 85f;

        private DemoConfig _config;
        private Recipe _recipe;
        private DemoUi _ui;

        private int _fillingIndex;
        private int _addonIndex;
        private int _decoIndex;
        private int _bagIndex;

        private Phase _phase = Phase.Config;

        private Transform _fxRoot;
        private GameObject _bun;
        private GameObject _shell;
        private SqueezeBody _body;
        private Material _bunMaterial;
        private Material _shellMaterial;
        private Material _dropletMaterial;
        private Material _crumbMaterial;
        private Material _sparkleMaterial;
        private Material _stretchMaterial;
        private MeshRenderer _shellRenderer;

        private Camera _camera;
        private Vector3 _cameraBasePosition;
        private float _shakeTime;
        private float _shakeDuration;
        private float _shakeMagnitude;

        private AudioSource _audioSource;
        private Dictionary<string, AudioClip[]> _audio;

        private readonly List<DemoEvent> _events = new List<DemoEvent>();
        private readonly List<EventResult> _results = new List<EventResult>();
        private readonly List<float> _eventCenters = new List<float>();

        private int _eventIndex;
        private QteState _qteState = QteState.Finished;
        private float _pressure;
        private bool _wasDown;
        private bool _requireRelease;
        private float _delayTimer;
        private int _eventScoreSum;
        private int _comboCount;
        private int _comboBonus;
        private float _runStartTime;

        private const float SqueezeSessionSeconds = 15f;
        private const int SqueezeLayer = 8;

        private bool _pressing;
        private float _squeezeAmount;
        private float _maxSqueeze;
        private Vector3 _hitPoint;
        private Vector3 _hitNormal;
        private GameObject _finger;
        private GameObject _hitbox;
        private AudioSource _bagLoopSource;
        private AudioSource _materialLoopSource;
        private Dictionary<string, AudioClip> _loops;
        private bool _loopsPlaying;

        private void Awake()
        {
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 1;

            _config = DemoCatalog.Load();
            SetDefaultRecipe();

            BuildScene();
            BuildAudio();
            BuildUi();

            RefreshRecipe();
            SetupVisualsForRecipe();
            _phase = Phase.Config;
            _qteState = QteState.Finished;
            _ui.ShowConfig();
        }

        private void SetDefaultRecipe()
        {
            if (_config.presets != null && _config.presets.Length > 0)
            {
                var preset = _config.presets[0];
                _fillingIndex = DemoCatalog.IndexOf(_config.fillings, preset.filling);
                _addonIndex = DemoCatalog.IndexOf(_config.addons, preset.addon);
                _decoIndex = DemoCatalog.IndexOf(_config.decos, preset.deco);
                _bagIndex = DemoCatalog.IndexOf(_config.bags, preset.bag);
            }
            else
            {
                _fillingIndex = Mathf.Min(1, _config.fillings.Length - 1);
                _addonIndex = 0;
                _decoIndex = Mathf.Min(1, _config.decos.Length - 1);
                _bagIndex = Mathf.Min(1, _config.bags.Length - 1);
            }
        }

        private void BuildScene()
        {
            foreach (var cam in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None))
            {
                cam.enabled = false;
            }
            foreach (var listener in Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None))
            {
                listener.enabled = false;
            }
            foreach (var light in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
            {
                light.enabled = false;
            }

            var cameraGo = new GameObject("DemoCamera", typeof(Camera), typeof(AudioListener));
            _camera = cameraGo.GetComponent<Camera>();
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = new Color(0.12f, 0.1f, 0.16f, 1f);
            _camera.fieldOfView = 30f;
            _camera.nearClipPlane = 0.1f;
            _camera.farClipPlane = 50f;
            cameraGo.transform.position = new Vector3(0f, 1.2f, -2.9f);
            cameraGo.transform.LookAt(new Vector3(0f, 0.6f, 0f));
            _cameraBasePosition = cameraGo.transform.position;

            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.34f, 0.3f, 0.4f, 1f);

            var keyLight = new GameObject("KeyLight", typeof(Light)).GetComponent<Light>();
            keyLight.type = LightType.Directional;
            keyLight.color = new Color(1f, 0.93f, 0.86f, 1f);
            keyLight.intensity = 1.25f;
            keyLight.transform.rotation = Quaternion.Euler(45f, -30f, 0f);

            var fillLight = new GameObject("FillLight", typeof(Light)).GetComponent<Light>();
            fillLight.type = LightType.Point;
            fillLight.color = new Color(1f, 0.78f, 0.9f, 1f);
            fillLight.intensity = 2.2f;
            fillLight.range = 6f;
            fillLight.transform.position = new Vector3(-1.8f, 2.4f, -2f);

            var table = GameObject.CreatePrimitive(PrimitiveType.Cube);
            table.name = "DemoTable";
            table.transform.position = new Vector3(0f, -0.07f, 0f);
            table.transform.localScale = new Vector3(6f, 0.12f, 6f);
            table.GetComponent<MeshRenderer>().sharedMaterial =
                CreateMaterial(new Color(0.36f, 0.28f, 0.38f, 1f), 0.1f);

            _bun = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            _bun.name = "SqueezeBun";
            _bun.transform.position = new Vector3(0f, 0.55f, 0f);
            _bun.transform.localScale = new Vector3(1.25f, 1.05f, 1.25f);
            _bun.GetComponent<MeshFilter>().sharedMesh = CreateBunMesh(48, 32, 0.5f);
            _bunMaterial = CreateMaterial(new Color(0.95f, 0.83f, 0.68f, 1f), 0.5f);
            _bun.GetComponent<MeshRenderer>().sharedMaterial = _bunMaterial;
            RemoveCollider(_bun);
            _body = _bun.AddComponent<SqueezeBody>();
            _body.Initialize();

            var hitboxGo = new GameObject("SqueezeHitbox");
            hitboxGo.layer = SqueezeLayer;
            hitboxGo.transform.SetParent(_bun.transform, false);
            var hitbox = hitboxGo.AddComponent<SphereCollider>();
            hitbox.center = Vector3.zero;
            hitbox.radius = 0.5f;
            hitbox.isTrigger = true;
            _hitbox = hitboxGo;

            _shell = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            _shell.name = "CrispShell";
            _shell.transform.SetParent(_bun.transform, false);
            _shell.transform.localPosition = Vector3.zero;
            _shell.transform.localScale = Vector3.one * 1.035f;
            _shellRenderer = _shell.GetComponent<MeshRenderer>();
            _shellMaterial = CreateMaterial(new Color(0.95f, 0.77f, 0.82f, 1f), 0.45f);
            _shellRenderer.sharedMaterial = _shellMaterial;
            RemoveCollider(_shell);
            _shell.SetActive(false);

            _finger = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            _finger.name = "PressFinger";
            _finger.transform.SetParent(transform, false);
            _finger.transform.localScale = new Vector3(0.075f, 0.18f, 0.075f);
            _finger.GetComponent<MeshRenderer>().sharedMaterial =
                CreateMaterial(new Color(0.95f, 0.72f, 0.6f, 1f), 0.35f);
            RemoveCollider(_finger);
            _finger.SetActive(false);

            _fxRoot = new GameObject("FxRoot").transform;

            _dropletMaterial = CreateMaterial(new Color(0.9f, 0.3f, 0.35f, 1f), 0.75f);
            _crumbMaterial = CreateMaterial(new Color(0.95f, 0.85f, 0.72f, 1f), 0.15f);
            _sparkleMaterial = CreateMaterial(new Color(1f, 0.9f, 0.4f, 1f), 0.6f);
            _stretchMaterial = CreateMaterial(new Color(0.95f, 0.85f, 0.68f, 1f), 0.5f);
        }

        private static Mesh CreateBunMesh(int longitudeSegments, int latitudeSegments, float radius)
        {
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var triangles = new List<int>();

            for (var y = 0; y <= latitudeSegments; y++)
            {
                var v = y / (float)latitudeSegments;
                var theta = v * Mathf.PI;
                var sinTheta = Mathf.Sin(theta);
                var cosTheta = Mathf.Cos(theta);

                for (var x = 0; x <= longitudeSegments; x++)
                {
                    var u = x / (float)longitudeSegments;
                    var phi = u * Mathf.PI * 2f;
                    var direction = new Vector3(
                        sinTheta * Mathf.Cos(phi),
                        cosTheta,
                        sinTheta * Mathf.Sin(phi));
                    vertices.Add(direction * radius);
                    normals.Add(direction);
                }
            }

            for (var y = 0; y < latitudeSegments; y++)
            {
                for (var x = 0; x < longitudeSegments; x++)
                {
                    var a = y * (longitudeSegments + 1) + x;
                    var b = a + 1;
                    var c = a + longitudeSegments + 1;
                    var d = c + 1;
                    triangles.Add(a);
                    triangles.Add(c);
                    triangles.Add(b);
                    triangles.Add(b);
                    triangles.Add(c);
                    triangles.Add(d);
                }
            }

            var mesh = new Mesh { name = "SqueezeBunMesh" };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        private static void RemoveCollider(GameObject go)
        {
            var collider = go.GetComponent<Collider>();
            if (collider != null) Destroy(collider);
        }

        private static Material CreateMaterial(Color color, float smoothness)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Universal Render Pipeline/Simple Lit");
            if (shader == null) shader = Shader.Find("Standard");

            var material = new Material(shader);
            material.color = color;
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", smoothness);
            else if (material.HasProperty("_Glossiness")) material.SetFloat("_Glossiness", smoothness);
            return material;
        }

        private static void SetMaterialColor(Material material, Color color)
        {
            material.color = color;
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
        }

        private void BuildAudio()
        {
            _audioSource = gameObject.AddComponent<AudioSource>();
            _audioSource.playOnAwake = false;
            _audioSource.spatialBlend = 0f;
            _audioSource.volume = 0.9f;
            _audio = DemoAudio.BuildLibrary();

            _loops = DemoAudio.BuildLoopLibrary();

            _bagLoopSource = gameObject.AddComponent<AudioSource>();
            _bagLoopSource.playOnAwake = false;
            _bagLoopSource.loop = true;
            _bagLoopSource.spatialBlend = 0f;
            _bagLoopSource.volume = 0f;

            _materialLoopSource = gameObject.AddComponent<AudioSource>();
            _materialLoopSource.playOnAwake = false;
            _materialLoopSource.loop = true;
            _materialLoopSource.spatialBlend = 0f;
            _materialLoopSource.volume = 0f;
        }

        private void BuildUi()
        {
            _ui = new DemoUi(
                _config,
                StartSqueeze,
                StartSqueeze,
                BackToConfig,
                ApplyPreset,
                dir => CycleFilling(dir),
                dir => CycleAddon(dir),
                dir => CycleDeco(dir),
                dir => CycleBag(dir));
        }

        private void ApplyPreset(int index)
        {
            if (_config.presets == null || index < 0 || index >= _config.presets.Length) return;
            var preset = _config.presets[index];
            _fillingIndex = DemoCatalog.IndexOf(_config.fillings, preset.filling);
            _addonIndex = DemoCatalog.IndexOf(_config.addons, preset.addon);
            _decoIndex = DemoCatalog.IndexOf(_config.decos, preset.deco);
            _bagIndex = DemoCatalog.IndexOf(_config.bags, preset.bag);
            RefreshRecipe();
            SetupVisualsForRecipe();
        }

        private static int Wrap(int value, int length)
        {
            if (length <= 0) return 0;
            return ((value % length) + length) % length;
        }

        private void CycleFilling(int direction)
        {
            _fillingIndex = Wrap(_fillingIndex + direction, _config.fillings.Length);
            RefreshRecipe();
            SetupVisualsForRecipe();
        }

        private void CycleAddon(int direction)
        {
            _addonIndex = Wrap(_addonIndex + direction, _config.addons.Length);
            RefreshRecipe();
            SetupVisualsForRecipe();
        }

        private void CycleDeco(int direction)
        {
            _decoIndex = Wrap(_decoIndex + direction, _config.decos.Length);
            RefreshRecipe();
            SetupVisualsForRecipe();
        }

        private void CycleBag(int direction)
        {
            _bagIndex = Wrap(_bagIndex + direction, _config.bags.Length);
            RefreshRecipe();
            SetupVisualsForRecipe();
        }

        private void RefreshRecipe()
        {
            _recipe = DemoCatalog.BuildRecipe(
                _config,
                _config.fillings[_fillingIndex],
                _config.addons[_addonIndex],
                _config.decos[_decoIndex],
                _config.bags[_bagIndex]);

            var eventNames = new List<string> { "袋响" };
            eventNames.AddRange(_recipe.sensoryTags);

            _ui.SetRecipeTexts(_recipe.filling.name, _recipe.addon.name, _recipe.deco.name, _recipe.bag.name);
            _ui.SetInfo(
                "基础价值 " + _recipe.baseValue + "    材料成本 " + _recipe.unitCost,
                "预计爽点：" + string.Join(" → ", eventNames.ToArray()));
        }

        private void SetupVisualsForRecipe()
        {
            StopAllCoroutines();
            StopLoops();
            _pressing = false;
            _squeezeAmount = 0f;
            _maxSqueeze = 0f;
            if (_finger != null) _finger.SetActive(false);
            ClearFx();
            ResetCameraShake();
            _body.ResetVisual();

            var fillingColor = DemoCatalog.ParseColor(_recipe.filling.color, new Color(0.95f, 0.8f, 0.6f, 1f));
            var addonColor = DemoCatalog.ParseColor(_recipe.addon.color, fillingColor);
            var decoColor = DemoCatalog.ParseColor(_recipe.deco.color, new Color(0.95f, 0.8f, 0.8f, 1f));

            SetMaterialColor(_dropletMaterial, fillingColor);
            SetMaterialColor(_stretchMaterial, fillingColor);
            SetMaterialColor(_sparkleMaterial, new Color(
                Mathf.Max(addonColor.r, 0.95f),
                Mathf.Max(addonColor.g, 0.82f),
                Mathf.Max(addonColor.b, 0.35f), 1f));
            SetMaterialColor(_crumbMaterial, _recipe.HasTag("脆") && _recipe.deco.tags != null && _recipe.deco.tags.Length > 0
                ? decoColor
                : new Color(0.95f, 0.85f, 0.72f, 1f));

            // P0：暂时不让第二层壳挡住本体，先保证所有配方都能直接看到捏痕。
            _shell.SetActive(false);

            var hasCrisp = _recipe.HasTag("脆");
            var bunColor = hasCrisp
                ? (_recipe.deco.tags != null && _recipe.deco.tags.Length > 0
                    ? decoColor
                    : new Color(0.97f, 0.85f, 0.78f, 1f))
                : new Color(0.95f, 0.83f, 0.68f, 1f);
            SetMaterialColor(_bunMaterial, bunColor);
            SetMaterialColor(_shellMaterial, bunColor);
        }

        private void ClearFx()
        {
            if (_fxRoot == null) return;
            for (var i = _fxRoot.childCount - 1; i >= 0; i--)
            {
                Destroy(_fxRoot.GetChild(i).gameObject);
            }
        }

        private void BuildEvents()
        {
            _events.Clear();
            _events.Add(new DemoEvent { tag = null, displayName = "袋响", isBag = true, threshold = 0.15f });
            foreach (var tag in _recipe.sensoryTags)
            {
                _events.Add(new DemoEvent { tag = tag, displayName = tag, isBag = false, threshold = GetThreshold(tag) });
            }

            _eventCenters.Clear();
            for (var i = 0; i < _events.Count; i++)
            {
                _eventCenters.Add(32f + i * 14f);
            }
        }

        private static float GetThreshold(string tag)
        {
            switch (tag)
            {
                case "脆": return 0.6f;
                case "爆浆": return 0.75f;
                case "拉丝": return 0.55f;
                case "软糯": return 0.35f;
                case "闪": return 0.45f;
                default: return 0.5f;
            }
        }

        private void StartSqueeze()
        {
            StopAllCoroutines();
            ClearFx();
            ResetCameraShake();
            _body.ResetVisual();
            SetupVisualsForRecipe();

            BuildEvents();
            _results.Clear();
            _eventIndex = 0;
            _eventScoreSum = 0;
            _comboCount = 0;
            _comboBonus = 0;
            _pressure = 0f;
            _pressing = false;
            _squeezeAmount = 0f;
            _maxSqueeze = 0f;
            _runStartTime = Time.time;
            _phase = Phase.Squeezing;

            _ui.ShowQte();
            _ui.SetGaugeVisible(false);
            _ui.SetHint("按住捏捏并拖动受力点；松手回弹，15 秒后自动评分");
            _ui.SetCombo(0, 0);
            _ui.SetFeedback(string.Empty, Color.white);
            _ui.SetEventName("自由试捏");
            _ui.SetRecTime(0f);
        }

        private void BackToConfig()
        {
            StopAllCoroutines();
            ClearFx();
            ResetCameraShake();
            _body.ResetVisual();
            SetupVisualsForRecipe();
            _phase = Phase.Config;
            _qteState = QteState.Finished;
            _pressure = 0f;
            _ui.ShowConfig();
        }

        private void BeginEvent()
        {
            _pressure = 0f;
            _requireRelease = true;
            _wasDown = Input.GetMouseButton(0) || Input.GetKey(KeyCode.Space);
            _qteState = QteState.Waiting;
            _ui.SetEventName(_events[_eventIndex].displayName);
            _ui.SetGauge(0f, GetLow(), GetHigh(), GetPerfectLow(), GetPerfectHigh());
        }

        private float GetCenter() => _eventCenters[_eventIndex];
        private float GetLow() => GetCenter() - EventWidth * 0.5f;
        private float GetHigh() => GetCenter() + EventWidth * 0.5f;
        private float GetPerfectLow() => GetCenter() - EventWidth * 0.25f;
        private float GetPerfectHigh() => GetCenter() + EventWidth * 0.25f;

        private void Update()
        {
            UpdateCameraShake();

            if (_phase == Phase.Squeezing)
            {
                UpdateFreeSqueeze();
                _ui.SetRecTime(Time.time - _runStartTime);
            }
            else
            {
                _body.SetPressure(0f);
            }
        }

        private void UpdateFreeSqueeze()
        {
            var down = Input.GetMouseButton(0);

            if (down)
            {
                RaycastHit hit;
                if (TryGetSqueezeHit(out hit))
                {
                    if (!_pressing)
                    {
                        _pressing = true;
                        StartLoops();
                    }

                    _hitPoint = hit.point;
                    _hitNormal = hit.normal;
                    _body.SetContactLocal(_bun.transform.InverseTransformPoint(hit.point));
                    UpdateFinger();
                }
            }
            else if (_pressing)
            {
                _pressing = false;
                _body.TriggerWobble(0.12f + 0.12f * _squeezeAmount);
                if (_finger != null) _finger.SetActive(false);
            }

            var target = _pressing ? 1f : 0f;
            var speed = _pressing ? 1.1f : 3.2f;
            _squeezeAmount = Mathf.MoveTowards(_squeezeAmount, target, Time.deltaTime * speed);
            _maxSqueeze = Mathf.Max(_maxSqueeze, _squeezeAmount);
            _body.SetPressure(_squeezeAmount);

            UpdateLoops();
            TriggerEvents();

            if (Time.time - _runStartTime >= SqueezeSessionSeconds)
            {
                FinishFreeSqueeze();
            }
        }

        private bool TryGetSqueezeHit(out RaycastHit hit)
        {
            var ray = _camera.ScreenPointToRay(Input.mousePosition);
            return Physics.Raycast(ray, out hit, 100f, 1 << SqueezeLayer, QueryTriggerInteraction.Collide);
        }

        private void UpdateFinger()
        {
            if (_finger == null) return;
            _finger.SetActive(true);
            var pressOffset = 0.18f - 0.06f * _squeezeAmount;
            _finger.transform.position = _hitPoint + _hitNormal * pressOffset;
            _finger.transform.rotation = Quaternion.FromToRotation(Vector3.up, _hitNormal);
        }

        private void TriggerEvents()
        {
            foreach (var evt in _events)
            {
                if (evt.triggered) continue;
                if (_squeezeAmount < evt.threshold) continue;

                evt.triggered = true;
                _results.Add(new EventResult
                {
                    displayName = evt.displayName,
                    hit = true,
                    perfect = false,
                    points = 18
                });
                _ui.SetFeedback(evt.displayName + "！", new Color(1f, 0.86f, 0.35f, 1f));
                PlayEvent(evt, true);
            }
        }

        private void FinishFreeSqueeze()
        {
            _phase = Phase.Result;
            _pressing = false;
            _body.SetPressure(0f);
            if (_finger != null) _finger.SetActive(false);
            StopLoops();

            var triggered = _results.Count;
            var score = Mathf.Min(100, 10 + triggered * 18 + Mathf.RoundToInt(Mathf.Clamp01(_maxSqueeze) * 18f));
            var grade = score >= 90 ? "S" : score >= 75 ? "A" : score >= 60 ? "B" : "C";
            var price = Mathf.RoundToInt(_recipe.baseValue * (0.8f + 0.005f * score));

            var names = new List<string>();
            foreach (var result in _results) names.Add(result.displayName);

            var details = new StringBuilder();
            details.AppendLine("最大挤压强度：" + Mathf.RoundToInt(_maxSqueeze * 100f) + "%");
            details.AppendLine("触发爽点：" + (names.Count > 0 ? string.Join("、", names.ToArray()) : "无"));
            details.AppendLine("试捏时长：" + Mathf.RoundToInt(Mathf.Min(SqueezeSessionSeconds, Time.time - _runStartTime)) + " 秒");
            details.AppendLine("配料：" + _recipe.filling.name + " / " + _recipe.addon.name + " / " + _recipe.deco.name + " / " + _recipe.bag.name);
            details.AppendLine("临时评分 = 10 + 18 × 触发爽点数 + 18 × 最大挤压强度");
            details.AppendLine("S = " + score);

            _ui.SetResult("试捏评分 " + score + " / 等级 " + grade, details.ToString(), "建议单价：" + price + " 金");
            _ui.ShowResult();
        }

        private void StartLoops()
        {
            if (_loops == null || _loopsPlaying) return;

            AudioClip bagClip;
            AudioClip materialClip;
            _loops.TryGetValue(_recipe.bag.bagSound == "muffled" ? "bag_muffled" : "bag_crisp", out bagClip);
            var materialKey = _recipe.sensoryTags.Count > 0 ? _recipe.sensoryTags[0] : "软糯";
            if (!_loops.TryGetValue(materialKey, out materialClip))
            {
                _loops.TryGetValue("软糯", out materialClip);
            }

            if (bagClip != null)
            {
                _bagLoopSource.clip = bagClip;
                _bagLoopSource.volume = 0f;
                _bagLoopSource.Play();
            }
            if (materialClip != null)
            {
                _materialLoopSource.clip = materialClip;
                _materialLoopSource.volume = 0f;
                _materialLoopSource.Play();
            }
            _loopsPlaying = true;
        }

        private void UpdateLoops()
        {
            if (!_loopsPlaying) return;
            _bagLoopSource.volume = _squeezeAmount * 0.22f;
            _materialLoopSource.volume = _squeezeAmount * 0.28f;
            _materialLoopSource.pitch = 0.85f + _squeezeAmount * 0.25f;

            if (!_pressing && _squeezeAmount < 0.01f)
            {
                StopLoops();
            }
        }

        private void StopLoops()
        {
            if (_bagLoopSource != null)
            {
                _bagLoopSource.volume = 0f;
                _bagLoopSource.Stop();
            }
            if (_materialLoopSource != null)
            {
                _materialLoopSource.volume = 0f;
                _materialLoopSource.Stop();
            }
            _loopsPlaying = false;
        }

        private void UpdateQte()
        {
            var down = Input.GetMouseButton(0) || Input.GetKey(KeyCode.Space);
            var dt = Time.deltaTime;

            switch (_qteState)
            {
                case QteState.Waiting:
                    _pressure = 0f;
                    if (_requireRelease)
                    {
                        if (!down) _requireRelease = false;
                    }
                    else if (down)
                    {
                        _qteState = QteState.Rising;
                        _pressure = 0f;
                    }
                    break;

                case QteState.Rising:
                    _pressure += (down ? RiseSpeed : -FallSpeed) * dt;
                    _pressure = Mathf.Clamp(_pressure, 0f, 100f);
                    if (_wasDown && !down)
                    {
                        JudgeRelease();
                    }
                    else if (_pressure > GetHigh())
                    {
                        Resolve(false, false);
                    }
                    break;

                case QteState.Delay:
                    _pressure = 0f;
                    _delayTimer -= dt;
                    if (_delayTimer <= 0f)
                    {
                        _eventIndex++;
                        if (_eventIndex >= _events.Count)
                        {
                            Finish();
                            _wasDown = down;
                            _body.SetPressure(0f);
                            return;
                        }
                        else
                        {
                            BeginEvent();
                        }
                    }
                    break;

                case QteState.Finished:
                    _pressure = 0f;
                    break;
            }

            _wasDown = down;
            _body.SetPressure(_pressure / 100f);
            _ui.SetGauge(_pressure, GetLow(), GetHigh(), GetPerfectLow(), GetPerfectHigh());
        }

        private void JudgeRelease()
        {
            var center = GetCenter();
            var half = EventWidth * 0.5f;
            if (_pressure < center - half || _pressure > center + half)
            {
                Resolve(false, false);
                return;
            }
            Resolve(true, Mathf.Abs(_pressure - center) <= EventWidth * 0.25f);
        }

        private void Resolve(bool hit, bool perfect)
        {
            var evt = _events[_eventIndex];
            var points = hit ? (perfect ? 18 : 10) : 0;
            _eventScoreSum += points;

            if (perfect)
            {
                _comboCount++;
                _comboBonus = Mathf.Min(18, _comboBonus + 6);
            }
            else
            {
                _comboCount = 0;
                _comboBonus = 0;
            }

            _results.Add(new EventResult
            {
                displayName = evt.displayName,
                hit = hit,
                perfect = perfect,
                points = points
            });

            if (hit)
            {
                _ui.SetFeedback(perfect ? "完美 +18" : "不错 +10",
                    perfect ? new Color(1f, 0.88f, 0.35f, 1f) : new Color(0.85f, 0.95f, 1f, 1f));
                PlayEvent(evt, perfect);
            }
            else
            {
                _ui.SetFeedback("失误", new Color(0.75f, 0.75f, 0.8f, 1f));
                PlaySound("miss", 0.45f);
            }

            _ui.SetCombo(_comboCount, _comboBonus);
            _qteState = QteState.Delay;
            _delayTimer = hit ? 0.78f : 0.55f;
            _pressure = 0f;
        }

        private void Finish()
        {
            _qteState = QteState.Finished;
            _phase = Phase.Result;
            _body.SetPressure(0f);
            _ui.SetGauge(0f, 0f, 0f, 0f, 0f);

            var score = Mathf.Min(100, 10 + _eventScoreSum + _comboBonus);
            var grade = score >= 90 ? "S" : score >= 75 ? "A" : score >= 60 ? "B" : "C";
            var price = Mathf.RoundToInt(_recipe.baseValue * (0.8f + 0.005f * score));

            var details = new StringBuilder();
            details.AppendLine("配料：" + _recipe.filling.name + " / " + _recipe.addon.name + " / " +
                                _recipe.deco.name + " / " + _recipe.bag.name);
            details.AppendLine("基础价值 " + _recipe.baseValue + "    材料成本 " + _recipe.unitCost);
            details.AppendLine("事件判定：");
            foreach (var result in _results)
            {
                var judge = result.hit ? (result.perfect ? "完美" : "普通") : "失误";
                details.AppendLine("  " + result.displayName + "：" + judge + "  +" + result.points);
            }
            details.AppendLine("连击加成 +" + _comboBonus);
            details.AppendLine("S = 10 + " + _eventScoreSum + " + " + _comboBonus + " = " + score);
            details.AppendLine("建议单价 = 基础价值 × (0.8 + 0.005 × S)");

            _ui.SetResult("试捏评分 " + score + " / 等级 " + grade, details.ToString(), "建议单价：" + price + " 金");
            _ui.ShowResult();
        }

        private void PlayEvent(DemoEvent evt, bool perfect)
        {
            if (evt.isBag)
            {
                PlaySound(_recipe.bag.bagSound == "muffled" ? "bag_muffled" : "bag_crisp", 0.85f);
                _body.TriggerWobble(0.08f);
                return;
            }

            switch (evt.tag)
            {
                case "脆":
                    PlaySound("脆", 0.95f);
                    BreakShell(perfect);
                    _body.TriggerWobble(0.18f);
                    break;
                case "爆浆":
                    PlaySound("爆浆", 0.95f);
                    SpawnDroplets(perfect ? 16 : 10);
                    _body.TriggerWobble(0.12f);
                    break;
                case "拉丝":
                    PlaySound("拉丝", 0.9f);
                    StartCoroutine(StretchRoutine(perfect));
                    _body.TriggerWobble(0.1f);
                    break;
                case "软糯":
                    PlaySound("软糯", 0.85f);
                    _body.TriggerWobble(0.22f);
                    break;
                case "闪":
                    PlaySound("闪", 0.8f);
                    SpawnSparkles(perfect ? 14 : 9);
                    break;
            }

            if (perfect) ShakeCamera(0.18f, 0.035f);
            else ShakeCamera(0.1f, 0.015f);
        }

        private void BreakShell(bool perfect)
        {
            if (_shell.activeSelf)
            {
                _shell.SetActive(false);
            }

            var count = perfect ? 14 : 9;
            for (var i = 0; i < count; i++)
            {
                var dir = Random.onUnitSphere;
                var shard = SpawnPrimitive(PrimitiveType.Cube,
                    _bun.transform.position + dir * 0.58f,
                    new Vector3(Random.Range(0.06f, 0.13f), Random.Range(0.025f, 0.05f), Random.Range(0.06f, 0.13f)),
                    _crumbMaterial);
                shard.transform.rotation = Random.rotation;
                var rigidbody = shard.AddComponent<Rigidbody>();
                rigidbody.mass = 0.01f;
                rigidbody.AddForce(dir * Random.Range(1.6f, 3.2f) + Vector3.up * Random.Range(1.2f, 2.4f),
                    ForceMode.VelocityChange);
                Destroy(shard, 2.6f);
            }
        }

        private void SpawnDroplets(int count)
        {
            for (var i = 0; i < count; i++)
            {
                var dir = Random.onUnitSphere;
                var droplet = SpawnPrimitive(PrimitiveType.Sphere,
                    _bun.transform.position + Vector3.up * 0.25f + dir * 0.18f,
                    Vector3.one * Random.Range(0.04f, 0.1f),
                    _dropletMaterial);
                var rigidbody = droplet.AddComponent<Rigidbody>();
                rigidbody.mass = 0.008f;
                rigidbody.AddForce(dir * Random.Range(1.5f, 3.1f) + Vector3.up * Random.Range(1.2f, 2.8f),
                    ForceMode.VelocityChange);
                Destroy(droplet, 2.4f);
            }
        }

        private void SpawnSparkles(int count)
        {
            for (var i = 0; i < count; i++)
            {
                var dir = Random.onUnitSphere;
                var sparkle = SpawnPrimitive(PrimitiveType.Sphere,
                    _bun.transform.position + dir * 0.4f,
                    Vector3.one * Random.Range(0.025f, 0.055f),
                    _sparkleMaterial);
                RemoveCollider(sparkle);
                var rigidbody = sparkle.AddComponent<Rigidbody>();
                rigidbody.useGravity = false;
                rigidbody.AddForce(dir * Random.Range(0.6f, 1.4f), ForceMode.VelocityChange);
                Destroy(sparkle, 1.2f);
            }
        }

        private IEnumerator StretchRoutine(bool perfect)
        {
            var stretch = SpawnPrimitive(PrimitiveType.Cylinder,
                _bun.transform.position + Vector3.up * 0.58f,
                new Vector3(0.025f, 0.2f, 0.025f),
                _stretchMaterial);
            RemoveCollider(stretch);
            var duration = perfect ? 0.65f : 0.45f;
            var t = 0f;
            while (t < duration && stretch != null)
            {
                t += Time.deltaTime;
                var k = Mathf.Clamp01(t / duration);
                stretch.transform.localScale = new Vector3(0.025f, 0.2f + 0.45f * k, 0.025f);
                stretch.transform.position = _bun.transform.position + Vector3.up * (0.58f + 0.22f + 0.22f * k);
                yield return null;
            }
            if (stretch != null) Destroy(stretch);
        }

        private GameObject SpawnPrimitive(PrimitiveType type, Vector3 position, Vector3 scale, Material material)
        {
            var go = GameObject.CreatePrimitive(type);
            go.transform.SetParent(_fxRoot, true);
            go.transform.position = position;
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
            return go;
        }

        private void PlaySound(string key, float volume)
        {
            if (_audio == null || _audioSource == null) return;
            AudioClip[] clips;
            if (!_audio.TryGetValue(key, out clips) || clips == null || clips.Length == 0) return;
            _audioSource.PlayOneShot(clips[Random.Range(0, clips.Length)], volume);
        }

        private void ShakeCamera(float duration, float magnitude)
        {
            _shakeDuration = duration;
            _shakeTime = duration;
            _shakeMagnitude = magnitude;
        }

        private void ResetCameraShake()
        {
            _shakeTime = 0f;
            if (_camera != null && _cameraBasePosition != Vector3.zero)
            {
                _camera.transform.position = _cameraBasePosition;
            }
        }

        private void UpdateCameraShake()
        {
            if (_shakeTime <= 0f || _camera == null) return;
            _shakeTime -= Time.deltaTime;
            var k = Mathf.Clamp01(_shakeTime / Mathf.Max(0.001f, _shakeDuration));
            _camera.transform.position = _cameraBasePosition + Random.insideUnitSphere * (_shakeMagnitude * k);
            if (_shakeTime <= 0f)
            {
                _camera.transform.position = _cameraBasePosition;
            }
        }
    }

    public static class SqueezeDemoBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Initialize()
        {
            if (Object.FindFirstObjectByType<SqueezeDemoController>() != null) return;
            var go = new GameObject("SqueezeDemoRoot");
            go.AddComponent<SqueezeDemoController>();
        }
    }
}
