using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Zone32VisualEffects : MonoBehaviour
{
    private Material _material;
    [SerializeField] private Sprite _pixel;
    [SerializeField] private Sprite _leaf;
    [SerializeField] private Sprite _spark;
    [SerializeField] private Sprite _seal;
    private readonly Zone32TextureBindings _textureBindings = new Zone32TextureBindings();
    private readonly List<SpriteRenderer> _leaves = new List<SpriteRenderer>();
    private readonly List<SpriteRenderer> _fireflies = new List<SpriteRenderer>();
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

    private void Update()
    {
        if (!_initialized || Time.deltaTime <= 0f)
            return;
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
