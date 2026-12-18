using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

public class Zone32VisualEffects : MonoBehaviour
{
    private Material _material;
    [SerializeField] private Sprite _pixel;
    [SerializeField] private Sprite _leaf;
    [SerializeField] private Sprite _spark;
    [SerializeField] private Sprite _seal;
    [SerializeField] private Light2D _forestLight;
    [SerializeField] private Sprite _blessingWave;
    [SerializeField] private Sprite _sprout;
    [SerializeField] private Sprite _daisies;
    [SerializeField] private Sprite _bellflower;
    private Color _forestStartColor;
    private float _forestStartIntensity;
    private float _forestProgress;
    private float _forestTarget;
    private bool _restorationStarted;
    private readonly Zone32TextureBindings _textureBindings = new Zone32TextureBindings();
    private readonly List<SpriteRenderer> _leaves = new List<SpriteRenderer>();
    private readonly List<SpriteRenderer> _fireflies = new List<SpriteRenderer>();
    private readonly List<SpriteRenderer> _revivedTrees = new List<SpriteRenderer>();
    private readonly List<SpriteRenderer> _witheredTrees = new List<SpriteRenderer>();
    private readonly List<Vector3> _revivedTreeScales = new List<Vector3>();
    private readonly System.Random _random = new System.Random(154);
    private GameObject _charge;
    private SpriteRenderer _chargeRing;
    private SpriteRenderer[] _chargeMotes;
    private float _chargeAge;
    private GameObject _lane;
    private readonly List<SpriteRenderer> _laneParts = new List<SpriteRenderer>();
    private Vector2 _fireflyCenter;
    private int _interactiveLayer;
    private int _groundLayer;
    private bool _initialized;

    public Sprite Pixel => _pixel;
    public Material Material => _material;

    public void Initialize(SpriteRenderer reference)
    {
        if (_initialized || reference == null || _pixel == null || _leaf == null || _spark == null || _seal == null)
            return;
        _initialized = true;
        _material = reference.sharedMaterial;
        if (_forestLight != null)
        {
            _forestStartColor = _forestLight.color;
            _forestStartIntensity = _forestLight.intensity;
        }
        _interactiveLayer = SortingLayer.NameToID("Interactive");
        _groundLayer = SortingLayer.NameToID("GroundDecor");
        for (int i = 0; i < 15; i++)
        {
            SpriteRenderer leaf = NewVisual("Falling dry leaf " + i, _leaf, transform, _groundLayer, 60);
            leaf.transform.position = new Vector3(Range(-11.4f, 11.4f), Range(-6.4f, 6.9f), 0f);
            float size = Range(0.16f, 0.29f);
            leaf.transform.localScale = Vector3.one * size;
            leaf.color = new Color(0.9f, 0.84f, 0.72f, Range(0.48f, 0.85f));
            _leaves.Add(leaf);
        }
        BuildCharge();
    }

    public void AssignSprite(SpriteRenderer visual, Sprite sprite)
    {
        _textureBindings.Bind(visual, sprite, _material);
    }

    public void AssignTrail(TrailRenderer trail)
    {
        _textureBindings.BindTexture(trail, _pixel, _material);
    }

    public SpriteRenderer NewVisual(string name, Sprite sprite, Transform parent, int layer, int order)
    {
        GameObject obj = new GameObject(name, typeof(SpriteRenderer));
        obj.transform.SetParent(parent, false);
        SpriteRenderer visual = obj.GetComponent<SpriteRenderer>();
        AssignSprite(visual, sprite);
        visual.sortingLayerID = layer;
        visual.sortingOrder = order;
        return visual;
    }

    private SpriteRenderer MakeRect(string name, Transform parent, Vector2 position, Vector2 size, Color color, int order)
    {
        SpriteRenderer visual = NewVisual(name, _pixel, parent, _groundLayer, order);
        visual.transform.localPosition = position;
        visual.transform.localScale = new Vector3(size.x, size.y, 1f);
        visual.color = color;
        return visual;
    }

    public void ShowSafeLane(float center)
    {
        if (!_initialized)
            return;
        HideSafeLane();
        _lane = new GameObject("Dark wall - safe passage");
        _lane.transform.SetParent(transform, false);
        _lane.transform.position = Vector3.zero;
        float left = Mathf.Max(-8.15f, center - 2.27f);
        float right = Mathf.Min(8.15f, center + 2.27f);
        Color gold = new Color(0.88f, 0.79f, 0.48f, 0.52f);
        _laneParts.Add(MakeRect("Safe corridor", _lane.transform, new Vector2((left + right) * 0.5f, 0.2f), new Vector2(right - left, 10f), new Color(0.9f, 0.77f, 0.42f, 0.025f), 45));
        for (int i = 0; i < 10; i++)
        {
            float y = -4.4f + i;
            _laneParts.Add(MakeRect("Safe edge L", _lane.transform, new Vector2(left, y), new Vector2(0.045f, 0.50f), gold, 46));
            _laneParts.Add(MakeRect("Safe edge R", _lane.transform, new Vector2(right, y), new Vector2(0.045f, 0.50f), gold, 46));
        }
        for (int i = 0; i < 3; i++)
        {
            float y = -3.8f + i * 2.8f;
            _laneParts.Add(MakeRect("Safe arrow L", _lane.transform, new Vector2((left + right) * 0.5f - 0.13f, y), new Vector2(0.07f, 0.30f), gold, 47));
            _laneParts[_laneParts.Count - 1].transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            _laneParts.Add(MakeRect("Safe arrow R", _lane.transform, new Vector2((left + right) * 0.5f + 0.13f, y), new Vector2(0.07f, 0.30f), gold, 47));
            _laneParts[_laneParts.Count - 1].transform.localRotation = Quaternion.Euler(0f, 0f, -45f);
        }
    }

    public void HideSafeLane()
    {
        if (_lane != null)
        {
            _lane.SetActive(false);
            Destroy(_lane);
        }
        _lane = null;
        _laneParts.Clear();
    }

    private void BuildCharge()
    {
        _charge = new GameObject("Ivy attack preparation");
        _charge.transform.SetParent(transform, false);
        _chargeRing = NewVisual("Conjuration seal", _seal, _charge.transform, _interactiveLayer, 980);
        _chargeMotes = new SpriteRenderer[9];
        for (int i = 0; i < _chargeMotes.Length; i++)
            _chargeMotes[i] = NewVisual("Drawn corruption", _spark, _charge.transform, _interactiveLayer, 981);
        _charge.SetActive(false);
    }

    public void SetCharge(bool active, Vector3 center)
    {
        if (_charge == null)
            return;
        if (active)
        {
            _chargeAge = 0f;
            _charge.transform.position = center;
        }
        _charge.SetActive(active);
    }

    public void BeginFireflies(Vector2 center)
    {
        if (!_initialized || _fireflies.Count > 0)
            return;
        _fireflyCenter = center;
        for (int i = 0; i < 20; i++)
        {
            SpriteRenderer fly = NewVisual("Victory firefly " + i, _spark, transform, _groundLayer, 90);
            fly.transform.localScale = Vector3.one * Range(0.12f, 0.26f);
            fly.color = new Color(1f, 0.87f, 0.35f, 0f);
            _fireflies.Add(fly);
        }
    }

    public void BurstCorruption(SpriteRenderer source)
    {
        if (!_initialized || source == null)
            return;
        StartCoroutine(CorruptionBurst(source.bounds));
    }

    private IEnumerator CorruptionBurst(Bounds bounds)
    {
        const int count = 64;
        SpriteRenderer[] debris = new SpriteRenderer[count];
        Vector2[] positions = new Vector2[count];
        Vector2[] velocities = new Vector2[count];
        Color[] colors = new Color[count];
        for (int i = 0; i < count; i++)
        {
            float angle = Range(0f, Mathf.PI * 2f);
            float radius = Mathf.Sqrt(Range(0f, 1f));
            Vector2 direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            positions[i] = (Vector2)bounds.center + Vector2.Scale(direction * radius, new Vector2(bounds.extents.x * 0.9f, bounds.extents.y * 0.85f));
            velocities[i] = direction * Range(0.6f, 2.2f) + Vector2.up * Range(0.1f, 0.8f);
            float size = Range(0.07f, 0.20f);
            debris[i] = NewVisual("Purification fragment", i % 5 == 0 ? _spark : _pixel, transform, _interactiveLayer, 1020);
            debris[i].transform.position = positions[i];
            debris[i].transform.localScale = Vector3.one * size;
            colors[i] = i % 5 == 0 ? new Color(0.92f, 0.80f, 0.54f, 0.85f) : Color.Lerp(new Color(0.13f, 0.04f, 0.21f, 0.92f), new Color(0.53f, 0.21f, 0.68f, 0.88f), Range(0f, 1f));
            debris[i].color = colors[i];
        }
        float time = 0f;
        while (time < 1.25f)
        {
            time += Time.deltaTime;
            float t = Mathf.Clamp01(time / 1.25f);
            for (int i = 0; i < count; i++)
            {
                debris[i].transform.position = positions[i] + velocities[i] * time;
                debris[i].transform.Rotate(0f, 0f, (i % 2 == 0 ? 80f : -80f) * Time.deltaTime);
                Color c = colors[i];
                c.a *= 1f - t;
                debris[i].color = c;
            }
            yield return null;
        }
        foreach (SpriteRenderer piece in debris)
            if (piece != null)
                Destroy(piece.gameObject);
    }

    public void SetForestPurification(float percentage)
    {
        _forestTarget = Mathf.Clamp01(percentage / 100f) * 0.70f;
    }

    public void CollectLight(Vector3 from, Transform target)
    {
        if (_initialized && target != null)
            StartCoroutine(CollectLightRoutine(from, target));
    }

    private IEnumerator CollectLightRoutine(Vector3 from, Transform target)
    {
        const int count = 12;
        SpriteRenderer[] motes = new SpriteRenderer[count];
        Vector2[] offsets = new Vector2[count];
        for (int i = 0; i < count; i++)
        {
            float angle = i * Mathf.PI * 2f / count;
            offsets[i] = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * Range(0.35f, 0.85f);
            motes[i] = NewVisual("Collected light", _spark, transform, _interactiveLayer, 1010);
            motes[i].transform.position = from;
            motes[i].transform.localScale = Vector3.one * Range(0.12f, 0.25f);
            motes[i].color = new Color(1f, 0.79f, 0.29f, 0.9f);
        }
        float elapsed = 0f;
        while (elapsed < 0.65f && target != null)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / 0.65f);
            Vector3 goal = target.position + new Vector3(0.12f, 0.15f, 0f);
            for (int i = 0; i < count; i++)
            {
                float delayed = Mathf.Clamp01((t - i * 0.012f) / (1f - i * 0.012f));
                float ease = delayed * delayed;
                motes[i].transform.position = Vector3.Lerp(from, goal, ease) + (Vector3)(offsets[i] * Mathf.Sin(delayed * Mathf.PI));
                motes[i].color = new Color(1f, 0.85f, 0.40f, Mathf.Sin(delayed * Mathf.PI * 0.87f) * (1f - delayed * delayed));
            }
            yield return null;
        }
        foreach (SpriteRenderer mote in motes)
            if (mote != null)
                Destroy(mote.gameObject);
    }

    public void RestoreForest(Vector2 center)
    {
        if (!_initialized || _restorationStarted)
            return;
        _restorationStarted = true;
        _forestTarget = 1f;
        PrepareRevivedTrees();
        StartCoroutine(ForestRestoration(center));
    }


    private void PrepareRevivedTrees()
    {
        if (_revivedTrees.Count > 0)
            return;

        Sprite roundTree = Resources.Load<Sprite>("LWBF/Trees/RoundTree");
        Sprite paleTree = Resources.Load<Sprite>("LWBF/Trees/PaleTree");
        if (roundTree == null && paleTree == null)
            return;

        List<SpriteRenderer> found = new List<SpriteRenderer>();
        foreach (SpriteRenderer tree in FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
        {
            if (tree != null && tree.name.StartsWith("Zone3Tree"))
                found.Add(tree);
        }

        found.Sort((a, b) => b.transform.position.y.CompareTo(a.transform.position.y));

        for (int i = 0; i < found.Count; i++)
        {
            SpriteRenderer withered = found[i];
            Sprite sprite = i % 3 == 1 ? paleTree != null ? paleTree : roundTree : roundTree != null ? roundTree : paleTree;
            if (sprite == null)
                continue;

            SpriteRenderer revived = NewVisual("Revived " + withered.name, sprite, transform, _groundLayer, withered.sortingOrder + 1);
            revived.transform.position = withered.transform.position + new Vector3(0f, 0.02f, 0f);
            revived.transform.localScale = withered.transform.localScale * 0.84f;
            revived.color = new Color(1f, 1f, 1f, 0f);
            revived.flipX = withered.flipX;
            _revivedTrees.Add(revived);
            _witheredTrees.Add(withered);
            _revivedTreeScales.Add(withered.transform.localScale * 0.98f);
        }
    }

    private IEnumerator ForestRestoration(Vector2 center)
    {
        Vector2[] positions = {
            new Vector2(-8.0f, 4.8f), new Vector2(-6.5f, 5.1f), new Vector2(-4.4f, 5.5f),
            new Vector2(-2.55f, 5.0f), new Vector2(2.1f, 5.15f), new Vector2(4.4f, 5.45f),
            new Vector2(6.45f, 4.9f), new Vector2(8.35f, 4.85f), new Vector2(-8.7f, 2.75f),
            new Vector2(-9.25f, 1.2f), new Vector2(-8.7f, -0.45f), new Vector2(-9.2f, -2.5f),
            new Vector2(-8.3f, -4.2f), new Vector2(-6.8f, -5.25f), new Vector2(8.65f, 2.7f),
            new Vector2(9.2f, 1.4f), new Vector2(8.75f, -0.40f), new Vector2(9.15f, -2.55f),
            new Vector2(8.25f, -4.15f), new Vector2(6.75f, -5.25f), new Vector2(-3.0f, 3.7f),
            new Vector2(3.05f, 3.6f), new Vector2(-7.2f, -3.5f), new Vector2(7.2f, -3.4f)
        };
        SpriteRenderer wave = _blessingWave != null ? NewVisual("Purification wave", _blessingWave, transform, _groundLayer, 95) : null;
        if (wave != null)
        {
            wave.transform.position = center;
            wave.transform.localScale = Vector3.one * 0.5f;
            wave.color = Color.clear;
        }
        SpriteRenderer[] plants = new SpriteRenderer[positions.Length];
        float[] size = new float[positions.Length];
        for (int i = 0; i < positions.Length; i++)
        {
            Sprite sprite = i % 3 == 0 ? _daisies : i % 3 == 1 ? _bellflower : _sprout;
            if (sprite == null)
                continue;
            plants[i] = NewVisual("Forest renewed " + i, sprite, transform, _groundLayer, 24);
            plants[i].transform.position = positions[i];
            size[i] = sprite == _sprout ? Range(0.48f, 0.8f) : Range(0.21f, 0.33f);
            plants[i].transform.localScale = Vector3.zero;
            plants[i].color = Color.clear;
            plants[i].flipX = i % 2 == 0;
        }
        const float duration = 3.3f;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float radius = Mathf.Lerp(0.3f, 17f, Mathf.SmoothStep(0f, 1f, t));
            if (wave != null)
            {
                wave.transform.localScale = new Vector3(radius * 2.18f, radius * 2.18f, 1f);
                wave.color = new Color(1f, 0.94f, 0.68f, 0.7f * Mathf.Sin(t * Mathf.PI));
            }
            for (int i = 0; i < plants.Length; i++)
            {
                if (plants[i] == null)
                    continue;
                float growth = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((radius - Vector2.Distance(center, positions[i])) / 2.15f));
                plants[i].transform.localScale = Vector3.one * size[i] * growth;
                plants[i].color = new Color(0.87f, 0.92f, 0.81f, growth);
            }

            for (int i = 0; i < _revivedTrees.Count; i++)
            {
                SpriteRenderer revived = _revivedTrees[i];
                SpriteRenderer withered = i < _witheredTrees.Count ? _witheredTrees[i] : null;
                if (revived == null)
                    continue;
                float growth = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((radius - Vector2.Distance(center, revived.transform.position)) / 2.85f));
                revived.transform.localScale = Vector3.Lerp(_revivedTreeScales[i] * 0.84f, _revivedTreeScales[i], growth);
                revived.color = new Color(1f, 1f, 1f, growth);
                if (withered != null)
                {
                    Color dead = withered.color;
                    dead.a = 1f - growth;
                    withered.color = dead;
                }
            }
            yield return null;
        }
        if (wave != null)
            Destroy(wave.gameObject);
        for (int i = 0; i < plants.Length; i++)
        {
            if (plants[i] == null)
                continue;
            plants[i].transform.localScale = Vector3.one * size[i];
            plants[i].color = new Color(0.87f, 0.92f, 0.81f, 1f);
        }
        for (int i = 0; i < _revivedTrees.Count; i++)
        {
            if (_revivedTrees[i] != null)
            {
                _revivedTrees[i].transform.localScale = _revivedTreeScales[i];
                _revivedTrees[i].color = Color.white;
            }
            if (i < _witheredTrees.Count && _witheredTrees[i] != null)
                _witheredTrees[i].gameObject.SetActive(false);
        }
    }

    public void SoulMotes(Vector3 center)
    {
        if (_initialized)
            StartCoroutine(SoulMotesRoutine(center));
    }

    private IEnumerator SoulMotesRoutine(Vector3 center)
    {
        const int count = 32;
        SpriteRenderer[] stars = new SpriteRenderer[count];
        Vector2[] offsets = new Vector2[count];
        for (int i = 0; i < count; i++)
        {
            offsets[i] = new Vector2(Range(-0.7f, 0.7f), Range(-0.48f, 0.55f));
            stars[i] = NewVisual("Ivy ascending light", _spark, transform, _interactiveLayer, 1050);
            stars[i].transform.localScale = Vector3.one * Range(0.10f, 0.26f);
            stars[i].color = Color.clear;
        }
        float time = 0f;
        while (time < 3.5f)
        {
            time += Time.deltaTime;
            for (int i = 0; i < stars.Length; i++)
            {
                float t = Mathf.Clamp01((time - i * 0.035f) / 2.3f);
                stars[i].transform.position = center + (Vector3)offsets[i] * (1f - t * 0.6f) + new Vector3(Mathf.Sin(t * 7f + i) * 0.22f, t * 3.7f, 0f);
                stars[i].color = new Color(1f, 0.91f, 0.58f, Mathf.Sin(t * Mathf.PI) * 0.96f);
            }
            yield return null;
        }
        foreach (SpriteRenderer star in stars)
            if (star != null)
                Destroy(star.gameObject);
    }

    private void Update()
    {
        if (!_initialized || Time.deltaTime <= 0f)
            return;
        if (_forestLight != null)
        {
            _forestProgress = Mathf.MoveTowards(_forestProgress, _forestTarget, Time.deltaTime * 0.15f);
            _forestLight.color = Color.Lerp(_forestStartColor, new Color(1f, 0.94f, 0.77f), _forestProgress);
            _forestLight.intensity = Mathf.Lerp(_forestStartIntensity, 0.70f, _forestProgress);
        }
        float t = Time.time;
        for (int i = 0; i < _leaves.Count; i++)
        {
            SpriteRenderer leaf = _leaves[i];
            Vector3 p = leaf.transform.position;
            p.x += (0.43f + Mathf.Sin(t * 0.8f + i) * 0.34f) * Time.deltaTime;
            p.y -= (0.45f + i % 4 * 0.10f) * Time.deltaTime;
            if (p.y < -7.0f || p.x > 12f)
            {
                p.x = Range(-11.4f, 10.5f);
                p.y = Range(6.7f, 8.0f);
            }
            leaf.transform.position = p;
            leaf.transform.rotation = Quaternion.Euler(0f, 0f, (t * (36f + i % 4 * 13f) + i * 31f) % 360f);
            if (_restorationStarted)
                leaf.color = new Color(0.9f, 0.84f, 0.72f, Mathf.Lerp(0.65f, 0.12f, Mathf.InverseLerp(0.70f, 1f, _forestProgress)));
        }
        if (_charge != null && _charge.activeSelf)
        {
            _chargeAge += Time.deltaTime;
            float growth = Mathf.Clamp01(_chargeAge * 5f);
            _chargeRing.transform.localScale = Vector3.one * Mathf.Lerp(0.90f, 1.50f, growth);
            _chargeRing.transform.localRotation = Quaternion.Euler(0f, 0f, -_chargeAge * 140f);
            _chargeRing.color = new Color(0.72f, 0.30f, 0.93f, 0.65f + 0.25f * Mathf.Sin(_chargeAge * 16f));
            for (int i = 0; i < _chargeMotes.Length; i++)
            {
                float angle = i * Mathf.PI * 2f / _chargeMotes.Length + _chargeAge * 7f;
                float radius = Mathf.Lerp(0.95f, 0.18f, Mathf.Repeat(_chargeAge * 2.1f + i * 0.14f, 1f));
                _chargeMotes[i].transform.localPosition = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * radius;
                _chargeMotes[i].transform.localScale = Vector3.one * 0.17f;
                _chargeMotes[i].color = new Color(0.64f, 0.24f, 0.89f, 0.8f);
            }
        }
        for (int i = 0; i < _fireflies.Count; i++)
        {
            SpriteRenderer fly = _fireflies[i];
            float radius = 0.7f + i % 6 * 0.62f;
            float angle = t * (0.24f + i % 3 * 0.06f) + i * 2.39996f;
            fly.transform.position = _fireflyCenter + new Vector2(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius * 0.65f - 0.35f);
            float alpha = Mathf.Clamp01(0.25f + Mathf.Sin(t * 2f + i) * 0.45f);
            fly.color = new Color(1f, 0.89f, 0.40f, alpha);
        }
    }

    private float Range(float low, float high) => low + (float)_random.NextDouble() * (high - low);

    private void OnDestroy()
    {
        _textureBindings.Release();
    }
}
